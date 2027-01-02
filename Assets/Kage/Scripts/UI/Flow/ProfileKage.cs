using Kage.CombatLab;
using Kage.Rules;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Kage
{
    /// <summary>Cached loadout, opponent and location snapshots. Redraw only when the
    /// framing, location or dressed Idle changes. Each fighter owns one preview handle.
    /// Once its picture is taken a studio sleeps: no fight steps, no weather falls and no camera draws in it. A card that closes leaves it
    /// asleep (<see cref="Rest"/>), so the next card takes the same camera and the same card again takes the same picture.
    /// A location and a fighter take long enough to build that a card stopped halfway up as it opened: in the game they are built once it has risen, a piece a frame, and
    /// <see cref="ProfilePicture"/> has a loading bar in the picture's place until then.</summary>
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
        public RenderTexture Texture { get; private set; }

        /// <summary>Bind shared art before any studio, preview load or camera is created.</summary>
        internal static bool ShowCard(UnityEngine.UI.RawImage image, CharacterDef character, ProfileKage studio, bool mirror = false)
        {
            var art = PortraitCards.Find(character);
            if (art == null) return false;
            if (studio != null) studio.Rest();
            PortraitCards.Bind(image, art, mirror);
            return true;
        }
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
        StudioSprites sheets;
        (string sig, CharacterDef def, float face, float minHalf)? waiting;
        bool dirty, asleep, resting;
        // the card's rise, and what is to be built after it
        const float CardRises = 0.26f;
        float buildAt;
        bool backdropDue, taken;

        /// <summary>How far the picture is, 0 to 1: the place, then who stands in it, then the taking.</summary>
        public float Progress => Ready ? 1f : backdropDue ? 0.15f : waiting != null ? 0.45f : 0.8f;

        /// <summary>The picture shows what was last asked for.</summary>
        public bool Ready => taken && !dirty && !backdropDue && waiting == null;
        // Frames drawn for one picture: petals, rain and the light of an armour appear with their first updates.
        const int Shots = 3;
        const float LightAt = 1.4f;         // seconds into the light of a Legendary armour that are shown, as in the story portraits
        int shots;
        const float Room = 0.07f;
        const float RoadShift = 6f;         // a road's first houses stand a few metres in: a card shows them, not the bare start
        // the location painted behind (null: the red sun), and what the painted backdrop was built for
        Location? place;
        string placeStage;
        bool hideForeground;
        string builtBackdrop;


        /// <summary>
        /// The Kage for <paramref name="save"/>, drawn for a box of <paramref name="w"/> x <paramref name="h"/> stage px, kept while
        /// <paramref name="ownerRoot"/> is on show; the same loadout keeps the fighter he is.
        /// </summary>
        public static ProfileKage Ensure(ref ProfileKage existing, Transform parent, RectTransform ownerRoot, SaveData save, float w, float h)
        {
            if (existing == null) existing = Create(parent, "ProfileKage", StudioX);
            existing.owner = ownerRoot;
            existing.stageW = w; existing.stageH = h;
            existing.resting = false;
            existing.Resize();
            existing.Show(save);
            existing.FrameHim();
            existing.AfterTheRise();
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
            existing.resting = false;
            (existing.place, existing.placeStage) = (location, stageId);
            existing.hideForeground = true;     // the location's front occluders would cover his feet in a frame this tight
            float s = Mathf.Max(1f, def.bodyScale);
            float minHalf = HalfHeight * s;
            // the one who stands there already keeps the frame he was fitted in, and with it his picture
            if (existing.Fighter == null || existing.Signature != "foe:" + enemyId) existing.Frame(minHalf, CentreY * s);
            existing.Resize();
            existing.BuildBackdrop();
            existing.ShowFoe(enemyId, def, stageId, minHalf);
            existing.AfterTheRise();
            return existing;
        }

        /// <summary>
        /// <paramref name="location"/> as the stage <paramref name="stageId"/> shows it (<see cref="StageBackdrop"/>: the same painter, layers and weather), framed like
        /// the fight camera frames the floor, drawn for a box of <paramref name="w"/> x <paramref name="h"/> stage px while
        /// <paramref name="ownerRoot"/> is on show. Nobody stands in it.
        /// </summary>
        public static ProfileKage EnsurePlace(ref ProfileKage existing, Transform parent, RectTransform ownerRoot, Location location, string stageId, float w, float h)
        {
            if (existing == null) existing = Create(parent, "PlacePortrait", PlaceStudioX);
            existing.owner = ownerRoot;
            existing.stageW = w; existing.stageH = h;
            existing.resting = false;
            (existing.place, existing.placeStage) = (location, stageId);
            existing.hideForeground = false;
            // the fight camera's framing (CameraRig: centre at 0.64 of the size above the floor), wide enough for about 8 m of the road
            float aspect = Mathf.Max(0.3f, w / Mathf.Max(1f, h));
            float size = Mathf.Clamp(4.2f / aspect, 2.4f, 4.2f);
            existing.Frame(size, size * 0.64f);
            existing.Resize();
            existing.BuildBackdrop();
            existing.AfterTheRise();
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

        void AfterTheRise()
        {
            if (Application.isPlaying && UiClock.Animate && !Ready) buildAt = Time.unscaledTime + CardRises;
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
            cam.enabled = cam.allowMSAA = cam.allowHDR = false;
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null)
            {
                data.renderPostProcessing = false;
                data.antialiasing = AntialiasingMode.None;
                data.renderShadows = false;
            }
        }

        void Resize()
        {
            float scale = Mathf.Min(512f / Mathf.Max(1f, stageW, stageH),
                Mathf.Max(0.25f, Mathf.Min(Screen.width / 1600f, Screen.height / 900f)));
            int w = Mathf.Max(1, Mathf.RoundToInt(stageW * scale)), h = Mathf.Max(1, Mathf.RoundToInt(stageH * scale));
            if (Texture != null && Texture.width == w && Texture.height == h) return;
            if (Texture != null) { cam.targetTexture = null; Texture.Release(); Destroy(Texture); }
            // no alpha where the card can have it so: nothing writes a solid one without post-processing, and the card would show through every soft edge
            var format = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RGB111110Float) ? RenderTextureFormat.RGB111110Float : RenderTextureFormat.ARGB32;
            Texture = new RenderTexture(w, h, 24, format) { name = "ProfileKage", antiAliasing = 1, filterMode = FilterMode.Bilinear };
            Texture.Create();
            dirty = true;
            cam.targetTexture = Texture;
            cam.aspect = w / (float)h;
            BuildBackdrop();
        }

        /// <summary>The red sun behind him and the dark ground under him (or the stage's location), in the studio, sized to the frame.</summary>
        void BuildBackdrop()
        {
            if (Texture == null) return;
            if (Application.isPlaying) { if (BackdropSignature != builtBackdrop || backdrop == null) backdropDue = true; }
            else PaintBackdrop();
        }

        string BackdropSignature => (place.HasValue ? place.Value + ":" + placeStage : "sun") + "|" + halfHeight + "|" + centreY + "|" + cam.aspect + "|" + hideForeground;

        void PaintBackdrop()
        {
            backdropDue = false;
            string sig = BackdropSignature;
            if (sig == builtBackdrop && backdrop != null) return;
            builtBackdrop = sig;
            dirty = true;
            if (backdrop != null) Destroy(backdrop);
            if (place.HasValue) { backdrop = BuildPlace(place.Value); return; }
            backdrop = new GameObject("ProfileBackdrop");
            backdrop.transform.SetParent(transform, false);
            backdrop.transform.position = new Vector3(studioX, 0f, 0f);
            float hw = halfHeight * cam.aspect + 0.2f + Mathf.Abs(cam.transform.position.x - studioX);
            float y0 = centreY - halfHeight - 0.2f, y1 = centreY + halfHeight + 0.2f;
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
            var top = StageBackdrop.Build(holder.transform, null, placeStage, location, -half, half, RoadShift);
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
            var def = KageCharacter.Def(save);
            ShowIdle(KageCharacter.LoadoutKey(save), def, SpriteRoster.KageSet(def.weaponId) ?? SpriteRoster.KageBare, 1f, HalfHeight);
        }

        void ShowFoe(string enemyId, CharacterDef def, string stageId, float minHalf) =>
            ShowIdle("foe:" + enemyId, def, SpriteRoster.SetId(enemyId), -1f, minHalf);

        void ShowIdle(string sig, CharacterDef def, string id, float face, float minHalf)
        {
            if (sig == Signature && Fighter != null) { FrameHim(minHalf); return; }
            if (waiting?.sig == sig) return;
            Clear();
            if (sheets?.SetId != id)
            {
                sheets?.Close();
                sheets = id == null ? null : new StudioSprites();
                sheets?.Begin(id);
            }
            waiting = (sig, def, face, minHalf);
            if (!Application.isPlaying) TrySpawn();
        }

        void TrySpawn()
        {
            if (waiting is not { } w || (sheets != null && !sheets.Ready)) return;
            Spawn(w.sig, w.def, w.face, sheets != null, sheets?.Held);
            FrameHim(w.minHalf);
            dirty = true;
        }

        /// <summary>Match the story bust for custom gear. Keep the full Idle framing for an unillustrated foe.</summary>
        void FrameHim(float minHalf = HalfHeight)
        {
            if (Fighter != null && Fighter.CharacterId == KageCharacter.Id && Fighter.Sprites != null)
            {
                Fighter.Sprites.Draw(0f);
                var at = StoryPortraits.FrameBust(Fighter, cam.aspect, out float bustHalf);
                Frame(bustHalf, at.y);
                cam.transform.position = new Vector3(at.x, at.y, -10f);
                return;
            }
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
            float back = def.id == KageCharacter.Id ? 0f : Fighter.Sprites != null ? (ahead - behind) * 0.5f : longBlade ? 0.3f : 0.12f;
            Fighter.ResetForRound(studioX - face * back, face);
            Fighter.BeginFight();
            if (Fighter.rig != null)
            {
                if (def.id == KageCharacter.Id) Fighter.rig.wind = ArmoryWorld.Draught(101);
            }
            shadow = new GameObject("KageShadow").transform;
            shadow.SetParent(studio.transform, false);
            MeshKit.MakeRenderer("Contact", shadow, MeshKit.Disc(Vector2.zero, 0.55f, new Color(0f, 0f, 0f, 0.75f), new Color(0f, 0f, 0f, 0f), 32, 1f, 0.12f), MeshKit.Alpha, -900);
            Signature = sig;
        }

        /// <summary>His card is gone but the screen is not: he sleeps until a card wants him, or another, in this studio.</summary>
        public void Rest()
        {
            resting = true;
            shots = 0;
            dirty |= waiting != null || !asleep;        // the picture was not finished
            cam.enabled = false;
            Sleep(true);
        }

        void Sleep(bool on)
        {
            asleep = on;
            if (studio != null) studio.SetActive(!on);
            if (backdrop != null) backdrop.SetActive(!on);
        }

        void LateUpdate()
        {
            // the card was closed (or rebuilt without him): put the studio away
            if (owner == null || !owner.gameObject.activeInHierarchy) { Destroy(gameObject); return; }
            if (resting || Time.unscaledTime < buildAt) return;
            if (backdropDue) { PaintBackdrop(); return; }
            bool came = waiting != null;
            TrySpawn();
            if (backdropDue || came && waiting == null) return;         // he was built in this frame, and may want a wider view
            if (!Texture.IsCreated()) { Texture.Create(); dirty = true; }
            if (dirty)
            {
                dirty = taken = false;
                shots = Shots;
                Sleep(false);
            }
            cam.enabled = shots > 0;
            if (shots == 0)
            {
                if (!asleep) Sleep(true);           // drawn for the last time in the frame before
                taken = waiting == null;
                return;
            }
            shots--;
            if (Fighter == null) return;
            if (shadow != null) shadow.position = new Vector3(Fighter.SeenHips.x, 0.01f, 0f);
            if (Fighter.Sprites == null || Fighter.CharacterId != KageCharacter.Id) return;
            if (Fighter.TryGetComponent<ArmorAura>(out var light) && light.Kind != ArmorAuraKind.None) light.Still(LightAt);
            LegendaryHelmetFire.Still(Fighter);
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
            if (cam != null) cam.targetTexture = null;
            if (Texture != null) { Texture.Release(); Destroy(Texture); Texture = null; }
        }
    }

    /// <summary>A studio's picture in a card: a loading bar in its place until it is taken, and then it fades in.</summary>
    [AddComponentMenu("")]
    public sealed class ProfilePicture : MonoBehaviour
    {
        const float FadeSeconds = 0.16f;
        ProfileKage from;
        UnityEngine.UI.RawImage image;
        Color tint;
        float alpha;

        /// <summary>Shows <paramref name="from"/>'s picture in <paramref name="image"/>, a box <paramref name="w"/> x <paramref name="h"/> px large, in the colour the image has.</summary>
        public static void Show(UnityEngine.UI.RawImage image, ProfileKage from, float w, float h)
        {
            image.texture = from.Texture;
            if (!Application.isPlaying || from.Ready) return;
            var p = image.gameObject.AddComponent<ProfilePicture>();
            (p.from, p.image, p.tint) = (from, image, image.color);
            image.color = Color.clear;
            LoadingBar.Build(image.transform, w * 0.2f, h * 0.5f, w * 0.6f).Follow(() => from == null || from.Ready ? 1f : from.Progress);
        }

        void LateUpdate()
        {
            if (from != null)
            {
                image.texture = from.Texture;           // a window of another size has a new one
                if (!from.Ready && alpha <= 0f) return;
            }
            alpha = Mathf.MoveTowards(alpha, 1f, Time.unscaledDeltaTime / FadeSeconds);
            image.color = new Color(tint.r, tint.g, tint.b, tint.a * alpha);
            if (alpha >= 1f) Destroy(this);
        }
    }
}
