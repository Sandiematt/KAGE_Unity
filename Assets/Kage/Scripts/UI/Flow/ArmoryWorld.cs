using System.Collections.Generic;
using Kage.CombatLab;
using Kage.Rules;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Kage
{
    /// <summary>
    /// The live Kages in the Armory galleries (weapons, hairstyles, helmets and armor): built as a stage builds him and drawn from his sprites in his
    /// gear, so what the player buys is what he fights in. The hairstyle, helmet and armor tabs share his empty-handed set (<see cref="SpriteRoster.KageBare"/>)
    /// so no arm or blade crosses the breastplate. The Weapons tab shows him holding the previewed weapon from that weapon's own sprite set in Idle.
    /// The previous preview stays visible until the next Idle arrives. Closing the Armory releases both handles.
    /// The screen's backdrop is a camera-space canvas (<see cref="BackRoot"/>) that sorts behind the fighters; the foreground
    /// panels are the flow's overlay canvas, so the fighters stand between the two.
    /// </summary>
    public sealed class ArmoryWorld : MonoBehaviour
    {
        /// <summary>Where a fighter stands on the stage, in 1600 x 900 stage px (feet), for the framing of each tab.</summary>
        public struct Frame
        {
            public float size, cx, cy;
        }

        public RectTransform BackRoot { get; private set; }

        /// <summary>The fighters on show (one, or one per armour card), in card order. Null entries are never kept.</summary>
        public IReadOnlyList<Fighter> Fighters { get { return fighters; } }

        /// <summary>What the fighters were built from; changes when a rebuild is due.</summary>
        public string Signature { get; private set; }

        /// <summary>How much of what the screen last asked for stands, 0 to 1, and whether all of it does: for its loading bar.</summary>
        public float Progress { get; private set; } = 1f;
        public bool Settled { get { return waiting == null; } }

        /// <summary>Times fighters were built, for tests.</summary>
        public int Builds { get; private set; }

        Camera cam;
        CameraRig rig;
        bool rigWas;
        GameObject studio;
        readonly List<Fighter> fighters = new List<Fighter>();
        readonly List<Transform> shadows = new List<Transform>();
        // a whole framing from the start: a load draws a frame before the screen picks its own, and a camera of size 0 has no view
        // (Unity then logs "Screen position out of view frustum" for the mouse)
        Frame frame = BodyFrame, target = BodyFrame;
        float aspectOverride;
        bool snap = true;
        // which of the row's fighters stand inside the cards' window (null: all of them); the others are hidden
        List<bool> rowShown;
        StudioSprites displayed;
        StudioSprites sheets;
        // what is to stand on the stage once his sheets are read, and how solid those who came late are by now
        IEnumerator<float> waiting;
        System.Action whenUp;
        string waitingFor;
        bool aRow;
        double swapStart;
        float solid = 1f;
        Wind hairWind;

        public static ArmoryWorld Create(Transform parent)
        {
            var go = new GameObject("ArmoryWorld");
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<ArmoryWorld>();
            w.Build();
            return w;
        }

        void Build()
        {
            Time.timeScale = 1f;
            transform.position = Vector3.zero;
            BuildCamera();

            var vfxGo = new GameObject("VFX");
            vfxGo.transform.SetParent(transform, false);
            vfxGo.AddComponent<Vfx>();

            // the backdrop: a canvas the camera draws behind every fighter and shadow
            var cgo = new GameObject("Backdrop", typeof(RectTransform));
            cgo.transform.SetParent(transform, false);
            var canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 20f;
            canvas.sortingOrder = -5000;
            var scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var stage = new GameObject("Stage", typeof(RectTransform));
            BackRoot = (RectTransform)stage.transform;
            BackRoot.SetParent(cgo.transform, false);
            BackRoot.anchorMin = BackRoot.anchorMax = new Vector2(0.5f, 0.5f);
            BackRoot.pivot = new Vector2(0.5f, 0.5f);
            BackRoot.sizeDelta = new Vector2(1600, 900);
            BackRoot.anchoredPosition = Vector2.zero;
            foreach (var t in cgo.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 0;
        }

        void BuildCamera()
        {
            cam = Camera.main;
            if (cam == null)
            {
                var cgo = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = cgo.AddComponent<Camera>();
                cgo.AddComponent<AudioListener>();
            }
            cam.orthographic = true;
            cam.orthographicSize = 2.3f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Ui.Sky3;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            cam.cullingMask = ~(1 << 5);
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null)
            {
                data.renderPostProcessing = false;
                PlatformQuality.ApplyAntialiasing(data);
            }
            // a stage world left its follow camera on the camera: it must not move it while this screen frames the fighters
            rig = cam.GetComponent<CameraRig>();
            if (rig != null) { rigWas = rig.enabled; rig.enabled = false; }
            cam.transform.rotation = Quaternion.identity;
        }

        // ---------------- what stands on the stage ----------------

        /// <summary>Nothing stands on the stage and any held studio set is released.</summary>
        public void ShowNone()
        {
            rowShown = null;
            EnsureSet(null);
            SetFrame(BodyFrame);
        }

        /// <summary>
        /// Shows the live sprite Kage holding the previewed weapon in his equipped armor and headwear (Weapons tab, 2026-12-29).
        /// Swaps the displayed preview once this weapon's Idle is ready.
        /// </summary>
        public void ShowWeapon(SaveData save)
        {
            rowShown = null;
            string key = "weapon|" + KageCharacter.LoadoutKey(save);
            string wantSet = SpriteRoster.KageSet(GameRules.HeldWeapon(save)) ?? SpriteRoster.KageBare;
            EnsureSet(wantSet);
            if (Signature != key) SetFrame(WeaponFrame(null));
            Stand(key, () => Raise(new List<SaveData> { save }, new List<float> { 0f }, key, density: 1, unarmed: false), () =>
            {
                SetFrame(WeaponFrame(fighters.Count > 0 ? fighters[0] : null));
                snap = true;
            });
        }

        /// <summary>
        /// Puts a row of Kages on the stage, one per save, their pictures centred at the given stage px (their feet on the card baseline) and as large
        /// as a card of <paramref name="cardPx"/> holds him whole, scarf and all.
        /// <paramref name="shown"/> says which of them stand in a card inside the row's window: the fighters are in the world, not
        /// in the clipped card row, so one whose card is scrolled out of the window is hidden rather than left standing past its edge.
        /// </summary>
        public void ShowRow(IList<SaveData> saves, IList<float> stageX, string key, float panPx = 0f, IList<bool> shown = null, float cardPx = 240f)
        {
            rowShown = shown != null ? new List<bool>(shown) : null;
            EnsureSet(SpriteRoster.KageBare);
            string sig = "row|" + key;
            // a scrolled row: the camera pans along it by as many stage px as the cards moved
            var frameRow = RowFrame(cardPx);
            frameRow.cx += panPx * K(frameRow);
            SetFrame(frameRow);
            snap = true;
            var list = new List<SaveData>(saves);
            var xs = new List<float>();
            foreach (float px in stageX) xs.Add((px - 800f) * K(frameRow) + (Behind - Ahead) * 0.5f);
            Stand(sig, () => Raise(list, xs, sig), row: true);
        }

        public void ShowHairstyle(SaveData save, Wind previewWind)
        {
            rowShown = null;
            EnsureSet(SpriteRoster.KageBare);
            string key = "hairstyle|" + KageCharacter.LoadoutKey(save);
            hairWind = previewWind;
            SetFrame(HairFrame);
            Stand(key, () => Raise(new List<SaveData> { save }, new List<float> { 0f }, key, density: 2), () =>
            {
                snap = true;
                fighters[0].rig.wind = hairWind;
            });
            if (Signature == key) fighters[0].rig.wind = previewWind;
        }

        // Keep the displayed handle alive until the replacement has been drawn.
        void EnsureSet(string want)
        {
            if (sheets?.SetId == want && want != null) return;
            DropWaiting();
            if (sheets != displayed) sheets?.Close();
            sheets = null;
            if (string.IsNullOrEmpty(want))
            {
                Clear();
                displayed?.Close();
                displayed = null;
                return;
            }
            sheets = displayed?.SetId == want ? displayed : new StudioSprites();
            sheets.Begin(want);
        }

        static bool SamePreviewKind(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return false;
            int ia = a.IndexOf('|'), ib = b.IndexOf('|');
            return ia > 0 && ia == ib && string.CompareOrdinal(a, 0, b, 0, ia) == 0;
        }

        void DropWaiting()
        {
            waiting = null;
            waitingFor = null;
            whenUp = null;
        }

        /// <summary>
        /// Builds what the signature names, now or as soon as his Idle sheet is read; <paramref name="up"/> once it stands. The same again changes nothing. One Kage is built at once. A row
        /// of them takes a fifth of a second, so in the game it is stood up a Kage a frame, unseen until the last one is there, and the screen shows a loading bar meanwhile.
        /// </summary>
        void Stand(string sig, System.Func<IEnumerator<float>> raise, System.Action up = null, bool row = false)
        {
            if (sig == Signature) { DropWaiting(); return; }
            if (sig == waitingFor) return;
            swapStart = TransitionTiming.Now;
            // Keep the old weapon Kage standing during a weapon->weapon switch so there is no blank gap;
            // clear only when switching between different tab layouts (e.g. 10-card armor row -> weapon preview).
            bool ready = sheets == null || sheets.Ready;
            if (Signature != null && !ready && !SamePreviewKind(Signature, sig)) Clear();
            DropWaiting();
            waitingFor = sig;
            whenUp = up;
            waiting = raise();
            aRow = row && Application.isPlaying;
            Progress = 0f;
            if (!ready) return;
            solid = aRow ? 0f : 1f;
            Advance("resident");
        }

        void Update()
        {
            if (waiting == null || (sheets != null && !sheets.Ready)) return;
            // If an old weapon Kage stayed on screen while Idle streamed in, swap crisply without dipping to alpha 0.
            if (Progress <= 0f) solid = fighters.Count > 0 && !aRow ? 1f : 0f;
            Advance("async Idle");
        }

        /// <summary>One more Kage of what is being stood up, or all of them outside the game.</summary>
        void Advance(string how)
        {
            while (waiting.MoveNext())
            {
                Progress = waiting.Current;
                if (aRow && Progress < 1f) return;
            }
            var up = whenUp;
            DropWaiting();
            Progress = 1f;
            up?.Invoke();
            TransitionTiming.Log($"Armory preview ({how})", swapStart, sheets?.SetId ?? Signature);
        }

        /// <summary>Kage in what the save has him wear, his sword in its scabbard: the one set of drawings every gallery shares.</summary>
        internal static CharacterDef Unarmed(SaveData save)
        {
            var e = save.equipped;
            return KageCharacter.Def(new SaveData
            {
                level = save.level,
                owned = save.owned,
                equipped = new Equipped { weapon = "fists", hairstyle = e.hairstyle, armor = e.armor },
            });
        }

        /// <summary>The air of a studio, for the cloth and the locks: his scarf streams back in every drawing, so they stir the same way.</summary>
        internal static Wind Draught(int seed) => Wind.Blowing(new Vector2(-0.14f, 0.04f), gust: 0.22f, seed: seed, gustRate: 0.35f);

        /// <param name="density">2 draws his gear twice as fine as his sheets, for the one gallery that shows him larger than a fight does.</param>
        /// <remarks>A phone or a browser draws it at 1 all the same (<see cref="PlatformQuality.MostGearDensity"/>).</remarks>
        /// <returns>The share of them that stands, after each one.</returns>
        IEnumerator<float> Raise(List<SaveData> saves, List<float> xs, string sig, int density = 1, bool unarmed = true)
        {
            Clear();
            if (displayed != sheets) displayed?.Close();
            displayed = sheets;
            studio = new GameObject("Studio");
            studio.transform.SetParent(transform, false);
            var fight = new FightBuilder(studio.transform, 7, manualClock: false);
            fight.Context.SpriteFighters = true;
            fight.Context.StageSprites = sheets?.Held;
            // Cards can extend well past the combat arena. Give the mannequins a continuous
            // studio floor and matching movement limits across the entire scrollable row.
            float left = 0f, right = 0f;
            foreach (float x in xs)
            {
                left = Mathf.Min(left, x);
                right = Mathf.Max(right, x);
            }
            left -= 1f;
            right += 1f;
            fight.Context.Bounds.Set(left, right);
            var floor = new GameObject("StudioFloor") { layer = KageGame.LayerGround };
            floor.transform.SetParent(studio.transform, false);
            var collider = floor.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(right - left, 2f);
            collider.offset = new Vector2((left + right) * 0.5f, -1f);
            // the fight begins empty and each one joins it, as a wave joins a road
            fight.Build().Begin();
            for (int i = 0; i < saves.Count; i++)
            {
                var f = fight.Spawn(unarmed ? Unarmed(saves[i]) : KageCharacter.Def(saves[i]), 0, new ScriptedInput());
                if (f.TryGetComponent<ArmorAura>(out var aura)) aura.PreviewInput = true;
                fighters.Add(f);
                fighters[i].ResetForRound(xs[i], 1f);
                fighters[i].BeginFight();
                if (fighters[i].rig != null)
                {
                    if (unarmed) fighters[i].rig.SetSwordVisible(false);
                    fighters[i].rig.wind = Draught(101 + i * 17);
                    fighters[i].rig.SetAlpha(solid);
                    if (fighters[i].rig.scarf != null) fighters[i].rig.scarf.wind = 1.6f;
                }
                if (fighters[i].Sprites is { } drawn)
                {
                    drawn.Density = density;
                    drawn.Draw(i * 0.41f);                  // a row that breathes in step looks like one Kage copied
                }
                shadows.Add(MakeShadow(studio.transform));
                if (i == saves.Count - 1) { Signature = sig; Builds++; }
                yield return (i + 1f) / saves.Count;
            }
        }

        /// <summary>True when the fighter at this index is on show (a row fighter whose card is outside the window is not).</summary>
        public bool IsShown(int i) { return rowShown == null || i >= rowShown.Count || rowShown[i]; }

        Transform MakeShadow(Transform parent, float radius = 0.55f)
        {
            var t = new GameObject("KageShadow").transform;
            t.SetParent(parent, false);
            MeshKit.MakeRenderer("Contact", t, MeshKit.Disc(Vector2.zero, radius, new Color(0f, 0f, 0f, 0.72f), new Color(0f, 0f, 0f, 0f), 32, 1f, 0.12f), MeshKit.Alpha, -900);
            return t;
        }

        void Clear()
        {
            fighters.Clear();
            shadows.Clear();
            Signature = null;
            // immediately: the next studio's physics must never see this one's bodies
            if (studio != null) DestroyImmediate(studio);
            studio = null;
        }

        // ---------------- framing ----------------
        // The camera maps the 1600 x 900 stage to the world: k metres per stage px, the stage point (px, py) is the world point
        // ((px - 800) k + cx, (450 - py) k + cy) with k = 2 size / 900.

        // How far his Idle reaches from the point his feet are measured at, metres: the scarf's tails behind, the leading boot ahead (all thirty
        // drawings of kage_bare). He is 1.99 m tall to the tips of his own hair, and up to 2.3 with a crest or a halo.
        const float Behind = 1.18f, Ahead = 0.75f;
        // Fallback camera view before a tab chooses its own framing.
        static readonly Frame BodyFrame = new Frame { size = 1.55f, cx = 1.343f, cy = 0.964f };
        // Head, scarf and chest left of the style panel (stage px 0 to 884) and over the caption (from about 650): the scarf's tips 14 px from the
        // screen's edge, the head before the moon, 2.3 m just under the header.
        static readonly Frame HairFrame = new Frame { size = 1.1025f, cx = 0.75f, cy = 1.49f };
        // Weapons tab preview area (left of the detail panel and above the weapon tiles): Kage stands in front of the sun holding the selected weapon.
        const float WeaponFootY = 696f, WeaponTopY = 122f, WeaponLeftX = 50f, WeaponRightX = 950f, WeaponMidX = 480f;

        /// <summary>
        /// Frames the live sprite Kage holding the previewed weapon so scarf, weapon tip and headwear stay inside the Weapons preview area.
        /// </summary>
        static Frame WeaponFrame(Fighter him)
        {
            float behind = Behind, ahead = 0.95f, up = 2.35f;
            var drawn = him != null ? him.Sprites : null;
            if (drawn != null && drawn.Set.Clips.TryGetValue(SpriteClips.Idle, out var idle))
            {
                foreach (var picture in idle.sprites)
                {
                    if (picture == null) continue;
                    var b = picture.bounds;
                    behind = Mathf.Max(behind, -b.min.x * drawn.Scale);
                    ahead = Mathf.Max(ahead, b.max.x * drawn.Scale);
                    up = Mathf.Max(up, b.max.y * drawn.Scale);
                }
            }
            float k = Mathf.Max((up + 0.14f) / (WeaponFootY - WeaponTopY), (behind + ahead + 0.16f) / (WeaponRightX - WeaponLeftX));
            float cx = (ahead - behind) * 0.5f + (800f - WeaponMidX) * k;
            float cy = (WeaponFootY - 450f) * k;
            return new Frame { size = k * 450f, cx = cx, cy = cy };
        }

        /// <summary>
        /// The row's framing: he fills a card of this width to 5 cm a side inside its 5 px border, and his feet stand 20 px over the rarity label,
        /// where the Legendary two's rings lie.
        /// </summary>
        static Frame RowFrame(float cardPx)
        {
            float k = (Behind + Ahead + 0.1f) / (cardPx - 10f);
            return new Frame { size = k * 450f, cx = 0f, cy = 2f * k };
        }

        float K(Frame f) { return 2f * f.size / 900f; }

        void SetFrame(Frame f)
        {
            if (target.size == f.size && target.cx == f.cx && target.cy == f.cy) return;
            // only a pan (a scrolled row) follows at once, so the fighters stay in their cards while the cards move
            bool onlyPan = target.size > 0f && Mathf.Approximately(target.size, f.size) && Mathf.Approximately(target.cy, f.cy);
            target = f;
            if (Signature == null || onlyPan) snap = true;
        }

        void Apply(Frame f)
        {
            // the stage is 1600 x 900 inside whatever the screen is: a narrower screen shrinks it to the width, so the world follows
            float aspect = aspectOverride > 0f ? aspectOverride : cam.aspect;
            float widen = Mathf.Max(1f, (16f / 9f) / Mathf.Max(0.3f, aspect));
            cam.orthographicSize = f.size * widen;
            // a taller screen shows more above and below: keep the stage's centre where it is
            cam.transform.position = new Vector3(f.cx, f.cy, -10f);
        }

        /// <summary>Frames the stage as if the screen had this aspect ratio (review screenshots render 16:9 whatever the window is).</summary>
        public void Reframe(float aspect)
        {
            aspectOverride = aspect;
            if (cam != null) Apply(frame.size > 0f ? frame : target);
        }

        const float FadeIn = 0.18f;                 // seconds, for a Kage whose sheets came after his card

        void LateUpdate()
        {
            if (cam == null) return;
            float dt = Time.unscaledDeltaTime;
            if (snap || frame.size <= 0f) { frame = target; snap = false; }
            else
            {
                frame.size = KMath.Damp(frame.size, target.size, 10f, dt);
                frame.cx = KMath.Damp(frame.cx, target.cx, 10f, dt);
                frame.cy = KMath.Damp(frame.cy, target.cy, 10f, dt);
            }
            Apply(frame);
            bool fading = solid < 1f && fighters.Count > 0;
            if (fading && Progress >= 1f) solid = Mathf.MoveTowards(solid, 1f, dt / FadeIn);
            for (int i = 0; i < fighters.Count && i < shadows.Count; i++)
            {
                if (fighters[i] == null || shadows[i] == null) continue;
                bool shown = IsShown(i);
                if (shadows[i].gameObject.activeSelf != shown)
                {
                    shadows[i].gameObject.SetActive(shown);
                    fighters[i].rig.SetVisible(shown);
                }
                if (fading) fighters[i].rig.SetAlpha(solid);
                shadows[i].position = new Vector3(fighters[i].SeenHips.x, 0.01f, 0f);
                shadows[i].localScale = new Vector3(solid, solid, 1f);
            }
        }

        RenderTexture merchantPortrait;

        // One still per visit, shared by every selection. The story studio puts its camera away after the shot.
        public Texture MerchantPortrait()
        {
            if (merchantPortrait == null)
                merchantPortrait = new RenderTexture(160, 190, 16, RenderTextureFormat.ARGB32) { name = "MerchantPortrait", antiAliasing = 1 };
            if (!merchantPortrait.IsCreated())
            {
                merchantPortrait.Create();
                StoryPortraits.Shoot(Merchant.Def(), 1f, merchantPortrait, default);
            }
            return merchantPortrait;
        }

        void OnDestroy()
        {
            if (merchantPortrait != null)
            {
                merchantPortrait.Release();
                DestroyImmediate(merchantPortrait);
            }
            DropWaiting();
            Clear();
            if (displayed != sheets) displayed?.Close();
            sheets?.Close();
            if (rig != null) rig.enabled = rigWas;
        }
    }

    /// <summary>
    /// The sheets of a menu's studio (the Armory, the Profile card): one set of Kage's, read in the background so no screen stands still for it, and
    /// let go with the studio. What a stage or another studio still shows of it stays in memory.
    /// </summary>
    internal sealed class StudioSprites
    {
        SpriteLoad load;
        SpriteFighterSet preview;
        bool ready;
        public string SetId { get; private set; }
        public StageSprites Held { get; }

        // A studio never falls through to the loader of the whole sets.
        public StudioSprites() => Held = new StageSprites(id => id == SetId ? preview : null);

        public void Begin(string set)
        {
            if (string.IsNullOrEmpty(set) || set == SetId) return;
            SetId = set;
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                preview = UnityEditor.AssetDatabase.LoadAssetAtPath<SpriteFighterSet>(SpriteFighterSet.PreviewFolder + set + ".asset");
                return;
            }
#endif
            load = new SpriteLoad(set, preview: true);
        }

        /// <summary>
        /// The preview is in, or there is none and he is drawn by his parts. While it can't be fetched this stays false, and it is asked for again now and then.
        /// </summary>
        public bool Ready
        {
            get
            {
                if (ready) return true;
                if (load != null)
                {
                    if (!load.IsDone) return false;
                    preview = load.Asset;
                }
                if (preview == null || !preview.idleOnly)
                {
                    Debug.LogError($"Missing Idle preview for {SetId}. Rebuild the sprite roster (Kage/Sprites/Build Roster).");
                    preview = null;
                }
                Held.EnsureLoaded(SetId);
                return ready = true;
            }
        }

        public void Close()
        {
            Held.Clear();
            load?.Release();
            load = null;
            preview = null;
        }
    }
}
