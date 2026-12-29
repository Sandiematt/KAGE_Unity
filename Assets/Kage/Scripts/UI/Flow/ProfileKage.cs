using System.Collections;
using Kage.CombatLab;
using Kage.Rules;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Kage
{
    /// <summary>
    /// The Kage in the Profile card (JS openLoadout draws him in a canvas there): the same Kage the pre-fight screen shows, built the
    /// same way (<see cref="FightBuilder"/> from <see cref="KageCharacter.Def(SaveData)"/>, so he wears exactly what the fights put on
    /// him, and holds what he fights with) and drawn the same way: his sprites in his gear, read in the background while the card opens
    /// (<see cref="StudioSprites"/>) and let go with it, and a camera like the stage world's (SMAA, post-processing with the stage's bloom, vignette, contrast
    /// and grain), at the card's own size in screen pixels, so his edges are as clean as on the pre-fight screen. He stands in a studio
    /// far off the stage (nothing else is ever there) in front of the red sun, which is drawn in the studio too: the post-processing
    /// writes no alpha, so the picture is opaque. It lives while the card's root is on show and puts itself away after.
    /// The campaign map's sub-boss card draws its foe the same way (<see cref="EnsureFoe"/>), in a studio of its own, standing in his stage's
    /// location; the stage card draws the location alone (<see cref="EnsurePlace"/>): the same backdrop the stage is fought in.
    /// </summary>
    public sealed class ProfileKage : MonoBehaviour
    {
        /// <summary>Where the studio stands: far off every stage and the Armory, so no other camera sees him and no other body touches him.</summary>
        public const float StudioX = 5000f;
        /// <summary>The foe studio (<see cref="EnsureFoe"/>): further along, so a foe and Kage never share a frame or a body.</summary>
        public const float FoeStudioX = 5400f;
        /// <summary>The place studio (<see cref="EnsurePlace"/>): past the story portraits' studio, so its wide sky never reaches another camera.</summary>
        public const float PlaceStudioX = 7000f;
        /// <summary>
        /// Half the framed height, metres, and the framed centre's height: Kage whole, feet near the bottom, blade in frame. A weapon that reaches
        /// further is framed wider (<see cref="FrameHim"/>).
        /// </summary>
        public const float HalfHeight = 1.45f, CentreY = 1.1f;
        /// <summary>The layer of the studio's post-processing volume: only this camera reads it, the main camera never does.</summary>
        public const int VolumeLayer = 30;

        public RenderTexture Texture { get; private set; }
        public Fighter Fighter { get; private set; }
        public string Signature { get; private set; }

        Camera cam;
        GameObject studio, backdrop;
        Transform shadow;
        RectTransform owner;
        float stageW, stageH;
        // where this studio stands and what its camera frames (a bigger foe is framed wider)
        float studioX = StudioX, halfHeight = HalfHeight, centreY = CentreY;
        bool framed;
        // his sheets, the fighter who waits for them, and how solid he is drawn by now
        StudioSprites sheets;
        (string sig, CharacterDef def, string setId)? waiting;
        // a foe portrait's own sheets (when standalone; under GameFlow, shares its session cache)
        static readonly SaveData FoeOnlySave = new() { equipped = new Equipped { weapon = "" } };
        StageSprites foeSheets;
        IEnumerator foePrefetch;
        string foeLoadedStage;
        (string sig, CharacterDef def, float minHalf, string setId)? waitingFoe;
        float solid = 1f;
        const float FadeIn = 0.18f, Room = 0.07f;       // seconds, and metres between his picture and the frame
        // the location painted behind (null: the red sun), and what the painted backdrop was built for
        Location? place;
        bool hideForeground;
        string builtBackdrop;

        StageSprites SharedSprites => GetComponentInParent<GameFlow>()?.Sprites;

        /// <summary>
        /// The Kage for <paramref name="save"/>, drawn for a box of <paramref name="w"/> x <paramref name="h"/> stage px, kept while
        /// <paramref name="ownerRoot"/> is on show; the same loadout keeps the fighter he is.
        /// </summary>
        public static ProfileKage Ensure(ref ProfileKage existing, Transform parent, RectTransform ownerRoot, SaveData save, float w, float h)
        {
            if (existing == null) existing = Create(parent, "ProfileKage", StudioX);
            existing.owner = ownerRoot;
            existing.stageW = w; existing.stageH = h;
            existing.Resize();
            existing.Show(save);
            existing.FrameHim();
            return existing;
        }

        /// <summary>
        /// The foe of a stage (<paramref name="enemyId"/>, a <see cref="CharacterCatalog"/> id) standing at ease and facing left, drawn
        /// for a box of <paramref name="w"/> x <paramref name="h"/> stage px while <paramref name="ownerRoot"/> is on show; null when the
        /// id is not a character. A sprite fighter is shown on its current sprite set (read in the background in Play mode and released
        /// with the portrait); a bigger foe is framed wider so he stands whole in the box.
        /// </summary>
        public static ProfileKage EnsureFoe(ref ProfileKage existing, Transform parent, RectTransform ownerRoot, string enemyId, float w, float h, Location? location = null, string stageId = null)
        {
            var def = CharacterCatalog.Get(enemyId);
            if (def == null) return null;
            if (existing == null) existing = Create(parent, "FoePortrait", FoeStudioX);
            existing.owner = ownerRoot;
            existing.stageW = w; existing.stageH = h;
            existing.place = location;
            existing.hideForeground = true;     // the location's front occluders would cover his feet in a frame this tight
            float s = Mathf.Max(1f, def.bodyScale);
            float minHalf = HalfHeight * s;
            existing.Frame(minHalf, CentreY * s);
            existing.Resize();
            existing.BuildBackdrop();
            existing.ShowFoe(enemyId, def, stageId, minHalf);
            return existing;
        }

        /// <summary>
        /// <paramref name="location"/> as its stage shows it (<see cref="LocationBackdrop"/>: the same painter, layers and weather), framed like
        /// the fight camera frames the floor, drawn for a box of <paramref name="w"/> x <paramref name="h"/> stage px while
        /// <paramref name="ownerRoot"/> is on show. Nobody stands in it.
        /// </summary>
        public static ProfileKage EnsurePlace(ref ProfileKage existing, Transform parent, RectTransform ownerRoot, Location location, float w, float h)
        {
            if (existing == null) existing = Create(parent, "PlacePortrait", PlaceStudioX);
            existing.owner = ownerRoot;
            existing.stageW = w; existing.stageH = h;
            existing.place = location;
            existing.hideForeground = false;
            // the fight camera's framing (CameraRig: centre at 0.64 of the size above the floor), wide enough for about 8 m of the road
            float aspect = Mathf.Max(0.3f, w / Mathf.Max(1f, h));
            float size = Mathf.Clamp(4.2f / aspect, 2.4f, 4.2f);
            existing.Frame(size, size * 0.64f);
            existing.Resize();
            existing.BuildBackdrop();
            return existing;
        }

        static ProfileKage Create(Transform parent, string name, float x)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var k = go.AddComponent<ProfileKage>();
            k.studioX = x;
            k.Init();
            return k;
        }

        /// <summary>Points the camera at the studio; a new framing redraws the backdrop to fit it.</summary>
        void Frame(float half, float centre)
        {
            if (framed && Mathf.Approximately(half, halfHeight) && Mathf.Approximately(centre, centreY)) return;
            framed = true;
            halfHeight = half; centreY = centre;
            cam.orthographicSize = halfHeight;
            cam.transform.position = new Vector3(studioX, centreY, -10f);
            if (Texture != null) BuildBackdrop();
        }

        void Init()
        {
            var cgo = new GameObject("ProfileKageCamera");
            cgo.transform.SetParent(transform, false);
            cam = cgo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = halfHeight;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Ui.Sky3;
            cam.cullingMask = ~(1 << 5);
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;
            cam.transform.position = new Vector3(studioX, centreY, -10f);
            // the stage world's camera: post-processing and SMAA (StageWorld.Begin)
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null)
            {
                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                data.antialiasingQuality = AntialiasingQuality.High;
                data.renderShadows = false;
                data.volumeLayerMask = 1 << VolumeLayer;
                data.volumeTrigger = cam.transform;
            }
            BuildVolume();
        }

        /// <summary>The stage world's look (StageWorld.BuildVolume), on a layer only this camera reads.</summary>
        void BuildVolume()
        {
            var go = new GameObject("ProfilePostFX") { layer = VolumeLayer };
            go.transform.SetParent(transform, false);
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = p.Add<Bloom>(true);
            bloom.threshold.Override(0.92f);
            bloom.intensity.Override(1.15f);
            bloom.scatter.Override(0.68f);
            bloom.tint.Override(new Color(1f, 0.86f, 0.82f));
            var vig = p.Add<Vignette>(true);
            vig.intensity.Override(0.3f);
            vig.smoothness.Override(0.45f);
            vig.color.Override(Color.black);
            var ca = p.Add<ColorAdjustments>(true);
            ca.contrast.Override(14f);
            ca.saturation.Override(6f);
            var grain = p.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.22f);
            vol.sharedProfile = p;
        }

        /// <summary>The picture is as many pixels as the box covers on screen (the canvas scales the 1600 x 900 stage to fit): no resampling, no jagged edges.</summary>
        void Resize()
        {
            float scale = Mathf.Max(0.25f, Mathf.Min(Screen.width / 1600f, Screen.height / 900f));
            int w = Mathf.Clamp(Mathf.RoundToInt(stageW * scale), 16, 2048), h = Mathf.Clamp(Mathf.RoundToInt(stageH * scale), 16, 2048);
            if (Texture != null && Texture.width == w && Texture.height == h) return;
            if (Texture != null) { cam.targetTexture = null; Texture.Release(); Destroy(Texture); }
            Texture = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { name = "ProfileKage", antiAliasing = 4, filterMode = FilterMode.Bilinear };
            Texture.Create();
            cam.targetTexture = Texture;
            cam.aspect = w / (float)h;
            BuildBackdrop();
        }

        /// <summary>The red sun behind him and the dark ground under him (or the stage's location), in the studio, sized to the frame.</summary>
        void BuildBackdrop()
        {
            if (Texture == null) return;
            string sig = (place.HasValue ? place.Value.ToString() : "sun") + "|" + halfHeight + "|" + centreY + "|" + cam.aspect + "|" + hideForeground;
            if (sig == builtBackdrop && backdrop != null) return;
            builtBackdrop = sig;
            if (backdrop != null) Destroy(backdrop);
            if (place.HasValue) { backdrop = BuildPlace(place.Value); return; }
            backdrop = new GameObject("ProfileBackdrop");
            backdrop.transform.SetParent(transform, false);
            backdrop.transform.position = new Vector3(studioX, 0f, 0f);
            float hw = halfHeight * cam.aspect + 0.2f, y0 = centreY - halfHeight - 0.2f, y1 = centreY + halfHeight + 0.2f;
            var sky = new[] { new Vector2(-hw, 0f), new Vector2(hw, 0f), new Vector2(hw, y1), new Vector2(-hw, y1) };
            MeshKit.MakeRenderer("Sky", backdrop.transform, MeshKit.PolyGradient(sky, Ui.Mix(Ui.Sun2, Ui.Sky3, 0.35f), Ui.Mix(Ui.Sun2, Ui.Sky3, 0.55f)), MeshKit.Alpha, -3000);
            var sun = MeshKit.MakeRenderer("Sun", backdrop.transform, MeshKit.Disc(Vector2.zero, 1.35f * halfHeight / HalfHeight, Ui.A(Ui.Acc, 0.62f), Ui.A(Ui.Acc, 0f), 48), MeshKit.Alpha, -2990);
            sun.transform.localPosition = new Vector3(0f, centreY + 0.12f, 0f);
            var ground = new[] { new Vector2(-hw, y0), new Vector2(hw, y0), new Vector2(hw, 0f), new Vector2(-hw, 0f) };
            MeshKit.MakeRenderer("Ground", backdrop.transform, MeshKit.PolyGradient(ground, Ui.Void, Ui.Ground), MeshKit.Alpha, -2980);
            var line = new[] { new Vector2(-hw, -0.006f), new Vector2(hw, -0.006f), new Vector2(hw, 0.006f), new Vector2(-hw, 0.006f) };
            MeshKit.MakeRenderer("Horizon", backdrop.transform, MeshKit.Poly(line, Ui.A(Ui.Gold, 0.22f)), MeshKit.Alpha, -2970);
        }

        /// <summary>
        /// The location's backdrop, built as a stage builds it (at the origin, with no camera rig, so every layer sits where a camera at
        /// the start of the road would see it), then moved into the studio with each layer's parallax for this camera's height applied.
        /// Its storm is silent: the map never hears the thunder of a stage it is not in.
        /// </summary>
        GameObject BuildPlace(Location location)
        {
            var holder = new GameObject("PlaceBackdrop");
            holder.transform.position = Vector3.zero;
            float half = BackdropCanvas.ViewHalf;
            var top = LocationBackdrop.Build(holder.transform, null, location, -half, half);
            foreach (Transform layer in top)
            {
                int cut = layer.name.IndexOf('_');
                if (cut < 0 || !System.Enum.TryParse(layer.name.Substring(cut + 1), out BackdropLayer l)) continue;
                if (l == BackdropLayer.Foreground && hideForeground) { layer.gameObject.SetActive(false); continue; }
                var p = layer.localPosition;
                p.y += (centreY - 1.4f) * BackdropCanvas.YFactorOf(l);
                layer.localPosition = p;
            }
            foreach (var t in holder.GetComponentsInChildren<ThunderFx>(true)) t.Silent = true;
            holder.transform.SetParent(transform, true);
            holder.transform.position = new Vector3(studioX, 0f, 0f);
            return holder;
        }

        void Show(SaveData save)
        {
            string sig = KageCharacter.LoadoutKey(save);
            if (sig == Signature && Fighter != null) { waiting = null; return; }
            if (waiting?.sig == sig) return;
            var def = KageCharacter.Def(save);
            string wantSet = SpriteRoster.KageSet(def.weaponId) ?? SpriteRoster.KageBare;
            if (SharedSprites is { } shared)
            {
                if (shared.StepIdle(wantSet, 0.008))
                {
                    solid = 1f;
                    Spawn(sig, def, 1f, useSprites: true, spriteBank: shared);
                }
                else
                {
                    shared.RequestAsync(wantSet, priority: true);
                    waiting = (sig, def, wantSet);
                }
                return;
            }
            if (sheets == null || sheets.SetId != wantSet)
            {
                Clear();
                sheets?.Close();
                sheets = new StudioSprites();
                sheets.Begin(wantSet);
            }
            if (sheets.Ready) { solid = 1f; Spawn(sig, def, 1f, useSprites: true, spriteBank: sheets.Held); }
            else waiting = (sig, def, wantSet);
        }

        void ShowFoe(string enemyId, CharacterDef def, string stageId, float minHalf)
        {
            string sig = "foe:" + enemyId;
            if (sig == Signature && Fighter != null) { waitingFoe = null; return; }
            if (waitingFoe?.sig == sig) return;
            string setId = SpriteRoster.SetId(enemyId);
            if (setId == null)
            {
                CloseFoeSprites();
                solid = 1f;
                Spawn(sig, def, -1f, useSprites: false, spriteBank: null);
                return;
            }
            if (!Application.isPlaying)
            {
                solid = 1f;
                Spawn(sig, def, -1f, useSprites: true, spriteBank: null);
                FrameHim(minHalf);
                return;
            }
            // Under GameFlow, share the session LRU cache and show the portrait as soon as Idle is ready (leaving the set warm for Fight).
            if (SharedSprites is { } shared)
            {
                if (shared.StepIdle(setId, 0.008))
                {
                    solid = 1f;
                    Spawn(sig, def, -1f, useSprites: true, spriteBank: shared);
                    FrameHim(minHalf);
                }
                else
                {
                    shared.RequestAsync(setId, priority: true);
                    waitingFoe = (sig, def, minHalf, setId);
                }
                return;
            }
            string foeStage = stageId ?? FindFoeStage(enemyId);
            if (foeStage != null)
            {
                if (foeSheets == null || foeLoadedStage != foeStage)
                {
                    Clear();
                    CloseFoeSprites();
                    foeSheets = new StageSprites();
                    foeLoadedStage = foeStage;
                    foePrefetch = foeSheets.Prefetch(foeStage, FoeOnlySave);
                }
                if (foePrefetch != null && foePrefetch.MoveNext())
                {
                    waitingFoe = (sig, def, minHalf, setId);
                    return;
                }
                foePrefetch = null;
                solid = 1f;
                Spawn(sig, def, -1f, useSprites: true, spriteBank: foeSheets);
                FrameHim(minHalf);
                return;
            }
            solid = 1f;
            Spawn(sig, def, -1f, useSprites: true, spriteBank: null);
            FrameHim(minHalf);
        }

        static string FindFoeStage(string enemyId)
        {
            foreach (var st in GameRules.Stages)
                if (!st.ComingSoon && st.Kind != StageKind.Stretch && st.Kind != StageKind.Spar && st.Enemy == enemyId)
                    return st.Id;
            return null;
        }

        void CloseFoeSprites()
        {
            waitingFoe = null;
            foePrefetch = null;
            foeLoadedStage = null;
            foeSheets?.Prepare(null);
            foeSheets = null;
        }

        /// <summary>Frames the fighter by its drawings: scarf, blade and all are in the picture whatever it carries. At least <paramref name="minHalf"/>.</summary>
        void FrameHim(float minHalf = HalfHeight)
        {
            var (behind, ahead, up) = Reach();
            // his feet stand at the same share of the picture, however wide it is
            float half = Mathf.Max(minHalf, ((behind + ahead) * 0.5f + Room) / Mathf.Max(0.3f, cam.aspect), (up + Room) / (1f + CentreY / HalfHeight));
            Frame(half, CentreY * half / HalfHeight);
        }

        /// <summary>How far his standing pictures reach behind his feet, ahead of them and up, metres; nothing for a fighter drawn by his part set, or not here yet.</summary>
        (float behind, float ahead, float up) Reach()
        {
            float behind = 0f, ahead = 0f, up = 0f;
            var him = Fighter != null ? Fighter.Sprites : null;
            if (him == null || !him.Set.Clips.TryGetValue(SpriteClips.Idle, out var idle)) return (behind, ahead, up);
            foreach (var picture in idle.sprites)
            {
                if (picture == null) continue;
                var b = picture.bounds;
                behind = Mathf.Max(behind, -b.min.x * him.Scale);
                ahead = Mathf.Max(ahead, b.max.x * him.Scale);
                up = Mathf.Max(up, b.max.y * him.Scale);
            }
            return (behind, ahead, up);
        }

        /// <summary>Puts <paramref name="def"/> in the studio facing <paramref name="face"/> (1 right, -1 left); the same signature keeps him.</summary>
        void Spawn(string sig, CharacterDef def, float face, bool useSprites, StageSprites spriteBank)
        {
            if (sig == Signature && Fighter != null) return;
            Clear();
            waiting = null;
            waitingFoe = null;
            studio = new GameObject("ProfileStudio");
            studio.transform.SetParent(transform, false);
            studio.transform.position = new Vector3(studioX, 0f, 0f);
            var fight = new FightBuilder(studio.transform, 7, manualClock: false);
            fight.Context.SpriteFighters = useSprites;
            if (useSprites && spriteBank != null) fight.Context.StageSprites = spriteBank;
            fight.AddGround();
            // the fight's bounds stand around the studio, not the stage's origin: otherwise he is clamped back to x = 7.6, off his ground
            fight.Context.Bounds.Set(studioX - StageBounds.DefaultHalf, studioX + StageBounds.DefaultHalf);
            Fighter = fight.Spawn(def, 0, new ScriptedInput());
            fight.Build().Begin();
            // a touch behind centre, so his scarf and cape fit behind him and his blade in front; a long blade (the cleaver, the
            // spear) needs more room ahead of him
            bool longBlade = def.family == WeaponFamilies.Cleaver || def.family == WeaponFamilies.Spear;
            // on his sprites his picture stands in the middle, from the scarf's tips to the end of the blade
            var (behind, ahead, _) = Reach();
            float back = Fighter.Sprites != null ? (ahead - behind) * 0.5f : longBlade ? 0.3f : 0.12f;
            Fighter.ResetForRound(studioX - face * back, face);
            Fighter.BeginFight();
            if (Fighter.rig != null)
            {
                if (def.id == KageCharacter.Id) Fighter.rig.wind = ArmoryWorld.Draught(101);
                if (useSprites) Fighter.rig.SetAlpha(solid);
            }
            shadow = new GameObject("KageShadow").transform;
            shadow.SetParent(studio.transform, false);
            MeshKit.MakeRenderer("Contact", shadow, MeshKit.Disc(Vector2.zero, 0.55f, new Color(0f, 0f, 0f, 0.75f), new Color(0f, 0f, 0f, 0f), 32, 1f, 0.12f), MeshKit.Alpha, -900);
            Signature = sig;
        }

        void LateUpdate()
        {
            // the card was closed (or rebuilt without him): put the studio away
            if (owner == null || !owner.gameObject.activeInHierarchy) { Destroy(gameObject); return; }
            var shared = SharedSprites;
            if (waiting is { } him)
            {
                if (shared != null && shared.StepIdle(him.setId, 0.010))
                {
                    solid = 0f;
                    Spawn(him.sig, him.def, 1f, useSprites: true, spriteBank: shared);
                    FrameHim();
                }
                else if (shared == null && sheets != null && sheets.Ready)
                {
                    solid = 0f;                         // the card has been open without him: he fades in
                    Spawn(him.sig, him.def, 1f, useSprites: true, spriteBank: sheets.Held);
                    FrameHim();
                }
            }
            if (waitingFoe is { } wf)
            {
                if (shared != null && shared.StepIdle(wf.setId, 0.012))
                {
                    solid = 0f;
                    Spawn(wf.sig, wf.def, -1f, useSprites: true, spriteBank: shared);
                    FrameHim(wf.minHalf);
                }
                else if (shared == null && foePrefetch != null && !foePrefetch.MoveNext())
                {
                    foePrefetch = null;
                    solid = 0f;
                    Spawn(wf.sig, wf.def, -1f, useSprites: true, spriteBank: foeSheets);
                    FrameHim(wf.minHalf);
                }
            }
            if (Fighter == null || Fighter.rig == null || shadow == null) return;
            if (solid < 1f)
            {
                solid = Mathf.MoveTowards(solid, 1f, Time.unscaledDeltaTime / FadeIn);
                Fighter.rig.SetAlpha(solid);
                shadow.localScale = new Vector3(solid, solid, 1f);
            }
            shadow.position = new Vector3(Fighter.SeenHips.x, 0.01f, 0f);
        }

        void Clear()
        {
            Fighter = null;
            Signature = null;
            shadow = null;
            // immediately: the next studio's physics must never see this one's bodies
            if (studio != null) DestroyImmediate(studio);
            studio = null;
        }

        void OnDestroy()
        {
            waiting = null;
            Clear();
            sheets?.Close();
            CloseFoeSprites();
            if (cam != null) cam.targetTexture = null;
            if (Texture != null) { Texture.Release(); Destroy(Texture); Texture = null; }
        }
    }
}
