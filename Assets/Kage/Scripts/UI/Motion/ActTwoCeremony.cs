using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;
using Kage.Rules;

namespace Kage
{
    /// <summary>
    /// Act II is unlocked, once per save (<see cref="ActTwoUnlock"/> says when, and holds the times): a light wakes in the middle of Act I's night, the night tears open there and the rose dusk grows
    /// out of it to every side (<see cref="ActOpening"/>) with petals on the wind. The act's title comes up and flies to its place on the map, and the rail and the nodes come alive.
    /// <para>The map itself is there from the start, under this: only its parts wait, unseen. So a skip has nothing to build, and whatever happens the player ends on a working map.</para>
    /// </summary>
    [AddComponentMenu("")]
    public sealed class ActTwoCeremony : MonoBehaviour
    {
        static readonly Color Light = Ui.A(Ui.Hex("#ffa3bd"), 1f), Turn = Ui.A(Ui.Hex("#c84f78"), .95f);
        /// <summary>The title stands left of the middle: Act II's moon is on the right.</summary>
        const float TitleX = 676f;

        RectTransform screen, night, scene, title, word;
        MapParts map, old;
        CanvasGroup all, titleGroup, smallGroup;
        CanvasRenderer bloom, core, rays, petals;
        RectTransform light, raysAt, stroke;
        PetalRush rush;
        Text place;
        Vector2 wordFrom, wordTo;
        float wordScale;
        Func<bool> covered;
        bool landed, inked;
        UiSteadyTime time;
        float skippedAt = -1f, last = -1f, titleShown = 1f;

        /// <summary>The player's presses belong to the ceremony: until the map comes alive, or he skipped it.</summary>
        public bool HoldsInput { get { return !landed && gameObject.activeInHierarchy; } }

        float Time_ { get { return time.Seconds; } }

        /// <summary>
        /// Lays the ceremony over <paramref name="screen"/>, Act II's map as it was just built. <paramref name="going"/> is the map he came from, taken aside, or null when he came from another
        /// screen: then <paramref name="actOne"/> draws the night. It waits while <paramref name="covered"/> says that the ink is still over the screen.
        /// </summary>
        public static ActTwoCeremony Play(RectTransform screen, RectTransform going, Action<Transform> actOne, Func<bool> covered)
        {
            if (!UiClock.Animate) return null;
            var root = Ui.Fill(screen, "ActTwoCeremony");
            root.gameObject.AddComponent<Canvas>();
            var c = root.gameObject.AddComponent<ActTwoCeremony>();
            c.screen = screen;
            c.covered = covered;
            c.all = root.gameObject.AddComponent<CanvasGroup>();
            c.all.blocksRaycasts = c.all.interactable = false;
            c.Build(root, going, actOne);
            c.Show(0f);
            return c;
        }

        void Build(RectTransform root, RectTransform going, Action<Transform> actOne)
        {
            // the map waits
            map = new MapParts(screen);
            foreach (var part in map.All()) { MapChange.Settle(part); Alpha(part, 0f); }

            night = Ui.Fill(root, "Night");
            if (going != null)
            {
                going.SetParent(night, false);
                old = new MapParts(going);
                foreach (var part in old.All()) if (part.TryGetComponent<CanvasGroup>(out _) == false) part.gameObject.AddComponent<CanvasGroup>();
            }
            else actOne(night);
            inked = ActOpening.Wear(night);
            scene = Ui.Fill(root, "Scene");

            light = Ui.Node(scene, "Light", ActOpening.Centre.x, ActOpening.Centre.y, 0f, 0f);
            raysAt = Ui.Node(light, "Rays", 0f, 0f, 0f, 0f);
            var shafts = raysAt.gameObject.AddComponent<LightRays>();
            shafts.raycastTarget = false;
            shafts.color = Ui.A(Ui.Hex("#ffb3c6"), .8f);
            rays = shafts.canvasRenderer;
            bloom = Bare(Ui.Glow(light, 0f, 0f, 430f, Ui.Hex("#ff7fa3"), 1.9f));
            core = Bare(Ui.Glow(light, 0f, 0f, 210f, Ui.Hex("#fff4f0"), 1.8f));
            rush = PetalRush.Build(scene, PlatformQuality.Constrained ? 90 : 170, 2.3f);
            petals = rush.canvasRenderer;
            Title();
        }

        static CanvasRenderer Bare(Graphic g) { return g.canvasRenderer; }

        static CanvasGroup Group(Component c) { return c.TryGetComponent<CanvasGroup>(out var g) ? g : c.gameObject.AddComponent<CanvasGroup>(); }

        static void Alpha(RectTransform part, float a) { Group(part).alpha = a; }

        void Title()
        {
            var chapter = GameRules.Chapter(ActTwoUnlock.Chapter);
            title = Ui.Node(scene, "Title", 0f, 0f, 1600f, 900f);
            titleGroup = Group(title);
            Ui.Glow(title, TitleX, 430f, 720f, Ui.A(Ui.Hex("#260916"), .8f), 1.8f);
            var small = Ui.Node(title, "Small", 0f, 0f, 1600f, 900f);
            smallGroup = Group(small);
            Shade(Ui.Label(small, chapter.Name.ToUpperInvariant(), UiFont.Title, 34, Ui.Hex("#f2d28c"), TitleX - 400f, 306f, 800f, 44f, TextAnchor.MiddleCenter, 15f));
            stroke = Ui.Node(small, "Stroke", TitleX - 330f, 512f, 660f, 30f);
            SakuraArt.BrushStroke(stroke, 0f, 12f, 650f);

            word = Ui.Node(title, "Word", 0f, 0f, 10f, 10f);
            word.pivot = new Vector2(0f, .5f);
            var t = Ui.Label(word, chapter.Title, UiFont.Mincho, 92, Ui.Bone, 0f, -60f, 1000f, 130f, TextAnchor.MiddleLeft);
            Shade(t);
            wordFrom = new Vector2(TitleX - t.preferredWidth * .5f, 428f);
            // where the map writes it
            (wordTo, wordScale) = (new Vector2(429f, 205f), .5f);
            if (map.Map == null) return;
            foreach (Transform child in map.Map)
                if (child.TryGetComponent<Text>(out var label) && label.text == chapter.Title)
                {
                    place = label;
                    var rt = label.rectTransform;
                    wordTo = new Vector2(map.Map.anchoredPosition.x + rt.anchoredPosition.x, -map.Map.anchoredPosition.y - rt.anchoredPosition.y + rt.sizeDelta.y * .5f);
                    wordScale = label.fontSize / 92f;
                    break;
                }
        }

        static void Shade(Text t)
        {
            var shadow = t.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(.1f, .02f, .05f, .75f);
            shadow.effectDistance = new Vector2(0f, -3f);
        }

        // ---------------- time ----------------

        void Update()
        {
            if (!UiClock.Animate) { Land(); End(); return; }
            // under the ink the night waits: it starts when the stroke lets go of the screen, not in the long frame that built it
            if (!time.Started && covered != null && covered()) return;
            time.Step();
            if (skippedAt >= 0f)
            {
                float left = 1f - (Time_ - skippedAt) / ActTwoUnlock.SkipFade;
                if (left <= 0f) { End(); return; }
                all.alpha = left;
            }
            float t = Time_;
            Cues(t);
            Show(t);
            if (t >= ActTwoUnlock.LandAt) Land();
            if (t >= ActTwoUnlock.End) End();
        }

        /// <summary>A key, click or button while the ceremony has the input: after the first moment the map is his at once, and what is left fades.</summary>
        public void Press()
        {
            if (landed || !time.Started || Time_ < ActTwoUnlock.SkipFrom) return;
            skippedAt = Time_;
            titleShown = titleGroup.alpha;          // it does not come up any more
            Land();
        }

        /// <summary>Any key, click, touch or button, this frame.</summary>
        public static bool AnyPress()
        {
            if (Keyboard.current?.anyKey.wasPressedThisFrame ?? false) return true;
            if (Pointer.current?.press.wasPressedThisFrame ?? false) return true;
            var pad = Gamepad.current;
            if (pad == null) return false;
            foreach (var control in pad.allControls)
                if (control is ButtonControl button && button.wasPressedThisFrame) return true;
            return false;
        }

        /// <summary>The map comes alive: the rail row by row, the panel, then the nodes along the road.</summary>
        void Land()
        {
            if (landed) return;
            landed = true;
            bool flies = skippedAt < 0f && UiClock.Animate;
            foreach (var part in map.Bar) UiFx.In(part, UiAnims.WFade(.45f));
            if (map.Keys != null) UiFx.In(map.Keys, UiAnims.WFade(.45f, .2f));
            if (map.Card != null) Alpha(map.Card, 1f);
            for (int i = 0; i < map.Rows.Count; i++) UiFx.In(map.Rows[i], UiAnims.WRise(.5f, .05f * i));
            if (map.Map != null) UiFx.In(map.Map, UiAnims.WFade(.4f));
            for (int i = 0; i < map.Nodes.Count; i++) UiFx.In(map.Nodes[i], UiAnims.NodePop((flies ? .34f : .08f) + .05f * i));
            if (place != null) place.enabled = !flies;       // the flying one takes its place
            foreach (var row in map.Rows)
                if (row.name == "Chapter_" + ActTwoUnlock.Chapter && UiClock.Animate) ButtonSheen.Add(row, row.sizeDelta.x, row.sizeDelta.y).PlayAfter(.45f, .8f);
            if (UiClock.Animate) KageAudio.PlayUi("ui_map_chapter");
        }

        /// <summary>Takes it down at once: it is over, or he goes on to another chapter while its last petals fall.</summary>
        public void End()
        {
            if (place != null) place.enabled = true;
            HomeKit.Kill(gameObject);
        }

        /// <summary>The sounds of the moments between the last frame and this one: all from the bank.</summary>
        void Cues(float t)
        {
            if (skippedAt >= 0f) { last = t; return; }
            bool At(float when) { return last < when && t >= when; }
            if (At(ActTwoUnlock.WakeAt)) KageAudio.PlayUi("boss_akari_heart_gather");
            if (At(ActTwoUnlock.SpillAt)) KageAudio.PlayUi("ui_splash_reveal");
            last = t;
        }

        static float Ramp(float t, float from, float seconds) { return Mathf.Clamp01((t - from) / seconds); }

        /// <summary>Everything as it is <paramref name="t"/> seconds in.</summary>
        void Show(float t)
        {
            float since = t - ActTwoUnlock.SpillAt, wake = ActTwoUnlock.Wake(t), open = ActTwoUnlock.Opened(t);
            float calm = GameFeel.reduceFlash ? .4f : 1f;

            // the map he came from leaves the night
            if (old != null)
            {
                float a = 1f - Ramp(t, .1f, .5f);
                foreach (var part in old.Bar) Alpha(part, a);
                foreach (var part in old.Rows) Alpha(part, a);
                if (old.Keys != null) Alpha(old.Keys, a);
                if (old.Map != null) Alpha(old.Map, a);
                if (old.Card != null) Alpha(old.Card, a);
            }

            // Act II opens out of the middle
            if (night.gameObject.activeSelf)
            {
                if (inked) ActOpening.Set(screen, open, true, Light, Turn, .6f * wake);
                else Alpha(night, 1f - open);
                if (open >= 1f) night.gameObject.SetActive(false);
            }

            // the light in the middle gathers until the hole grows, then goes out into the sky
            bool over = since > 0f;
            bloom.SetAlpha((over ? .75f * Mathf.Exp(-1.3f * since) : .75f * wake) * calm);
            core.SetAlpha((over ? .6f * Mathf.Exp(-2.2f * since) : .6f * wake * wake) * calm);
            rays.SetAlpha(over ? .7f * (1f - Mathf.SmoothStep(0f, 1f, since / 2.5f)) : .7f * wake);
            raysAt.localRotation = Quaternion.Euler(0f, 0f, 5f * t);

            rush.At(t - ActTwoUnlock.TurnAt - .25f);
            petals.SetAlpha(Mathf.Clamp01((ActTwoUnlock.End - t) / .6f));

            // the title, then its flight to the map
            float up = Ramp(t, ActTwoUnlock.TitleAt, .5f), rise = UiEase.Ease.Evaluate(up), flight = UiEase.Wipe.Evaluate(Ramp(t, ActTwoUnlock.LandAt, ActTwoUnlock.TitleFlight));
            titleGroup.alpha = Mathf.Min(rise, titleShown);
            smallGroup.alpha = 1f - Ramp(t, ActTwoUnlock.LandAt - .1f, .25f);
            stroke.localScale = new Vector3(UiEase.Ease.Evaluate(Ramp(t, ActTwoUnlock.TitleAt + .2f, .5f)), 1f, 1f);
            Vector2 w = Vector2.Lerp(wordFrom, wordTo, flight);
            word.anchoredPosition = new Vector2(w.x, -w.y - 22f * (1f - rise));
            word.localScale = Vector3.one * Mathf.Lerp(1f, wordScale, flight);
        }
    }

    /// <summary>Shafts of light out of one point, each its own width and length, gone at the end and at the sides.</summary>
    [AddComponentMenu("")]
    public sealed class LightRays : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            const int n = 15;
            Color far = Ui.Hex("#6e1c3c");         // they end in a dark rose: over the night the last steps of a pale colour could be counted
            for (int i = 0; i < n; i++)
            {
                float a = (i + .7f * Wind.Hash(307, i)) / n * Mathf.PI * 2f, wide = .035f + .085f * Wind.Hash(311, i), len = 520f + 480f * Wind.Hash(313, i);
                int k = vh.currentVertCount;
                float strong = color.a * (.45f + .55f * Wind.Hash(317, i));
                for (int row = 0; row < 11; row++)
                {
                    // out of nothing in the middle, bright along its middle, nothing at its sides, less and less outward
                    float along = Mathf.Max(0, row - 1) / 9f, left = 1f - along, r = row == 0 ? 8f : 60f + len * along;
                    Color c = Color.Lerp(color, far, Mathf.Sqrt(along)), none = Ui.A(c, 0f);
                    c.a = row == 0 ? 0f : strong * left * left;
                    vh.AddVert(new Vector3(Mathf.Cos(a - wide), Mathf.Sin(a - wide)) * r, none, Vector2.zero);
                    vh.AddVert(new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * r, c, Vector2.zero);
                    vh.AddVert(new Vector3(Mathf.Cos(a + wide), Mathf.Sin(a + wide)) * r, none, Vector2.zero);
                    if (row == 0) continue;
                    int o = k + (row - 1) * 3;
                    vh.AddTriangle(o, o + 3, o + 4); vh.AddTriangle(o, o + 4, o + 1);
                    vh.AddTriangle(o + 1, o + 4, o + 5); vh.AddTriangle(o + 1, o + 5, o + 2);
                }
            }
        }
    }

    /// <summary>
    /// The petals that come out of the opening to every side and are taken by the wind: one mesh, each petal's place a function of the time since the first one left. The drawn petals of
    /// <see cref="SakuraSprites"/>; without their picture there is no rush.
    /// </summary>
    [AddComponentMenu("")]
    public sealed class PetalRush : MaskableGraphic
    {
        [SerializeField] int count;
        [SerializeField] float pour;            // seconds from the first petal to the last
        float since = -1f;
        UiSteadyTime looseTime;
        bool loose;

        public override Texture mainTexture { get { var t = SakuraSprites.Tex(SakuraSprites.PetalArt); return t != null ? t : base.mainTexture; } }

        public static PetalRush Build(Transform parent, int petals, float seconds)
        {
            var g = Ui.Node(parent, "Rush", ActOpening.Centre.x, ActOpening.Centre.y, 0f, 0f).gameObject.AddComponent<PetalRush>();
            g.pour = seconds;
            g.raycastTarget = false;
            g.count = SakuraSprites.Tex(SakuraSprites.PetalArt) != null ? petals : 0;
            return g;
        }

        /// <summary>A small rush on its own, from now, that goes when it has blown over (a change between the acts, <see cref="MapChange"/>).</summary>
        public static void Loose(Transform screen, int petals)
        {
            var g = Build(screen, petals, 1.1f);
            g.gameObject.AddComponent<Canvas>();
            g.loose = true;
        }

        void Update()
        {
            if (!loose) return;
            At(looseTime.Step());
            if (since > pour + 3f || !UiClock.Animate) HomeKit.Kill(gameObject);
        }

        public void At(float seconds)
        {
            if (seconds < 0f && since < 0f) return;
            since = seconds;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (since <= 0f) return;
            for (int i = 0; i < count; i++)
            {
                float near = Wind.Hash(401, i), t = since - pour * Wind.Hash(409, i), stay = 1.8f + 1.2f * Wind.Hash(421, i);
                if (t <= 0f || t >= stay) continue;
                float a = 2.39996f * i, drag = 1f + .6f * Wind.Hash(433, i);
                float b = 6.3f * Wind.Hash(419, i), off = 40f * Mathf.Sqrt(Wind.Hash(463, i));
                float far = (420f + 1500f * near) * (1f - Mathf.Exp(-drag * t)) / drag, sway = 24f * Mathf.Sin(t * 2.7f + i);
                float x = Mathf.Cos(b) * off + Mathf.Cos(a) * far - Mathf.Sin(a) * sway + 40f * t * t, y = Mathf.Sin(b) * off + Mathf.Sin(a) * far * .8f + Mathf.Cos(a) * sway - 26f * t * t;
                float half = (8f + 18f * near * near) * (.4f + .6f * Mathf.Clamp01(t * 2.5f)), alpha = Mathf.Clamp01(t * 4f) * Mathf.Clamp01((stay - t) / .5f);
                float turn = t * (1.1f + Wind.Hash(439, i)) + Wind.Hash(443, i), roll = 6.3f * Wind.Hash(449, i) + t * 5f * (Wind.Hash(457, i) - .5f);
                int frame = (int)(turn * SakuraSprites.PetalFrames) % SakuraSprites.PetalFrames;
                float du = 1f / SakuraSprites.PetalColumns, dv = 1f / SakuraSprites.PetalRows;
                float u = frame % SakuraSprites.PetalColumns * du, v = 1f - (frame / SakuraSprites.PetalColumns + 1) * dv;
                Vector2 ex = new Vector2(Mathf.Cos(roll), Mathf.Sin(roll)) * half, ey = new Vector2(-ex.y, ex.x), c = new Vector2(x, y);
                Color32 col = Ui.A(color, color.a * alpha);
                int k = vh.currentVertCount;
                vh.AddVert(c - ex - ey, col, new Vector2(u, v));
                vh.AddVert(c - ex + ey, col, new Vector2(u, v + dv));
                vh.AddVert(c + ex + ey, col, new Vector2(u + du, v + dv));
                vh.AddVert(c + ex - ey, col, new Vector2(u + du, v));
                vh.AddTriangle(k, k + 1, k + 2);
                vh.AddTriangle(k, k + 2, k + 3);
            }
        }
    }
}
