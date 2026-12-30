using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;
using Kage.Rules;

namespace Kage
{
    /// <summary>
    /// Act II is unlocked, once per save (<see cref="ActTwoUnlock"/> says when, and holds the times): Act I's night stands chained behind a seal, the seal strains, cracks and bursts, light and
    /// petals rush out, the night opens on the rose dusk (<see cref="ActOpening"/>), the act's title comes up in it and flies to its place on the map, and the rail and the nodes come alive.
    /// <para>The map itself is there from the start, under this: only its parts wait, unseen. So a skip has nothing to build, and whatever happens the player ends on a working map.</para>
    /// </summary>
    [AddComponentMenu("")]
    public sealed class ActTwoCeremony : MonoBehaviour
    {
        static readonly Vector2 Centre = new Vector2(800f, 428f);
        static readonly Color Light = Ui.A(Ui.Hex("#ffa3bd"), 1f), Turn = Ui.A(Ui.Hex("#c84f78"), .95f);
        static readonly Color Iron = Ui.Hex("#1f1113"), IronLit = Ui.Hex("#c98f62"), Wax = Ui.Hex("#6d1420"), WaxDark = Ui.Hex("#330a12"), WaxEdge = Ui.Hex("#d9b36a");
        const float SealHalf = 122f;
        /// <summary>The title stands left of the middle: Act II's moon is on the right.</summary>
        const float TitleX = 676f;

        RectTransform screen, night, scene, seal, title, word;
        MapParts map, old;
        Vector2 sealFrom;
        CanvasGroup all, oldParts, sealGroup, titleGroup, smallGroup;
        RectTransform[] chains, shards;
        Vector2[] chainWay, shardWay;
        CanvasGroup[] chainGroups, shardGroups;
        CanvasRenderer[] cracks;
        CanvasRenderer behind, flare, core, rays, shade;
        RectTransform raysAt, flareAt, stroke;
        PetalRush rush;
        Text place;
        Vector2 wordFrom, wordTo;
        float wordScale;
        Func<bool> covered;
        bool started, landed, inked;
        float startedAt, skippedAt = -1f, last = -1f, titleShown = 1f;

        /// <summary>The player's presses belong to the ceremony: until the map comes alive, or he skipped it.</summary>
        public bool HoldsInput { get { return !landed && gameObject.activeInHierarchy; } }

        float Time_ { get { return started ? UiClock.Now - startedAt : 0f; } }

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
            sealFrom = Centre;
            if (going != null)
            {
                going.SetParent(night, false);
                old = new MapParts(going);
                sealFrom = old.RowCentre(ActTwoUnlock.Chapter);
                foreach (var part in old.All()) if (part.TryGetComponent<CanvasGroup>(out _) == false) part.gameObject.AddComponent<CanvasGroup>();
            }
            else actOne(night);
            inked = ActOpening.Wear(night);
            scene = Ui.Fill(root, "Scene");

            // the seal's surroundings sink into the dark
            shade = Bare(Ui.Glow(scene, Centre.x, Centre.y, 760f, Ui.A(Ui.Hex("#050203"), .85f), 1.2f));
            behind = Bare(Ui.Glow(scene, Centre.x, Centre.y, 470f, Ui.A(Ui.Hex("#ff6f95"), .95f), 2.3f));
            Rays();
            Chains();
            Flare();
            Seal();
            rush = PetalRush.Build(scene, Centre, PlatformQuality.Constrained ? 70 : 130);
            Title();
        }

        static CanvasRenderer Bare(Graphic g) { return g.canvasRenderer; }

        static CanvasGroup Group(Component c) { return c.TryGetComponent<CanvasGroup>(out var g) ? g : c.gameObject.AddComponent<CanvasGroup>(); }

        static void Alpha(RectTransform part, float a) { Group(part).alpha = a; }

        void Rays()
        {
            raysAt = Ui.Node(scene, "Rays", Centre.x, Centre.y, 0f, 0f);
            raysAt.pivot = new Vector2(.5f, .5f);
            var g = raysAt.gameObject.AddComponent<LightRays>();
            g.raycastTarget = false;
            g.color = Ui.A(Ui.Hex("#ffb3c6"), .8f);
            rays = g.canvasRenderer;
        }

        void Flare()
        {
            flareAt = Ui.Node(scene, "Flare", Centre.x, Centre.y, 0f, 0f);
            flare = Bare(Ui.Glow(flareAt, 0f, 0f, 430f, Ui.Hex("#ff7fa3"), 1.9f));
            core = Bare(Ui.Glow(flareAt, 0f, 0f, 190f, Ui.Hex("#fff4f0"), 1.8f));
        }

        /// <summary>Four chains from beyond the corners of the screen to the seal.</summary>
        void Chains()
        {
            var ends = new[] { new Vector2(-60f, -70f), new Vector2(1660f, -70f), new Vector2(1660f, 930f), new Vector2(-60f, 930f) };
            chains = new RectTransform[4]; chainWay = new Vector2[4]; chainGroups = new CanvasGroup[4];
            for (int i = 0; i < 4; i++)
            {
                Vector2 way = ends[i] - Centre;
                float len = way.magnitude;
                way /= len;
                var rt = Ui.Node(scene, "Chain", Centre.x, Centre.y, len, 54f);
                rt.pivot = new Vector2(0f, .5f);
                rt.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
                var g = rt.gameObject.AddComponent<ChainGraphic>();
                g.raycastTarget = false;
                g.Set(96f, Iron, IronLit);
                (chains[i], chainWay[i], chainGroups[i]) = (rt, new Vector2(way.x, -way.y), Group(rt));
            }
        }

        // the seal's outline and where its cracks end, px from its middle: a diamond in nine pieces
        static readonly Vector2[] Rim =
        {
            new Vector2(0f, -1f), new Vector2(.34f, -.66f), new Vector2(.78f, -.22f), new Vector2(1f, 0f), new Vector2(.6f, .4f),
            new Vector2(0f, 1f), new Vector2(-.28f, .72f), new Vector2(-1f, 0f), new Vector2(-.52f, -.48f),
        };
        static readonly Vector2 Heart = new Vector2(9f, -6f);

        void Seal()
        {
            seal = Ui.Node(scene, "Seal", 0f, 0f, 0f, 0f);
            seal.pivot = new Vector2(.5f, .5f);
            sealGroup = Group(seal);
            const float side = SealHalf * 1.41421f;
            Ui.Diamond(seal, 0f, 0f, side * 1.3f, Ui.A(Ui.Hex("#0c0506"), .82f), Ui.A(WaxEdge, .55f), 1.5f, true);
            Ui.Diamond(seal, 0f, 0f, side, WaxDark, WaxEdge, 3.5f, true);
            Ui.Diamond(seal, 0f, 0f, side * .88f, Wax, Ui.A(WaxEdge, .5f), 1.2f, true);
            foreach (var at in new[] { new Vector2(0f, -1f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(-1f, 0f) })
                Ui.Diamond(seal, at.x * SealHalf * 1.3f, at.y * SealHalf * 1.3f, 15f, Ui.Hex("#1a0c0d"), WaxEdge, 2f, true);
            // the chain's own word
            Ui.Label(seal, "鎖", UiFont.Kanji, 108, Ui.Hex("#f3dcae"), -100f, -102f, 200f, 200f, TextAnchor.MiddleCenter);

            // the cracks, in three goes
            cracks = new CanvasRenderer[ActTwoUnlock.CrackAt.Length];
            var order = new[] { new[] { 1, 6, 8 }, new[] { 2, 5 }, new[] { 0, 4, 7, 3 } };
            for (int k = 0; k < cracks.Length; k++)
            {
                var g = Ui.Node(seal, "Crack", 0f, 0f, 0f, 0f).gameObject.AddComponent<CrackGraphic>();
                g.raycastTarget = false;
                g.color = Ui.Hex("#ffe3e8");
                var lines = new Vector2[order[k].Length * 4];
                for (int i = 0; i < order[k].Length; i++)
                {
                    Vector2 end = Rim[order[k][i]] * SealHalf, across = new Vector2(-(end - Heart).y, (end - Heart).x) * .07f;
                    lines[i * 4] = Heart; lines[i * 4 + 1] = Vector2.Lerp(Heart, end, .34f) + across; lines[i * 4 + 2] = Vector2.Lerp(Heart, end, .66f) - across; lines[i * 4 + 3] = end;
                }
                g.Set(lines, 5.5f);
                cracks[k] = g.canvasRenderer;
            }

            shards = new RectTransform[Rim.Length]; shardWay = new Vector2[Rim.Length]; shardGroups = new CanvasGroup[Rim.Length];
            for (int i = 0; i < Rim.Length; i++)
            {
                Vector2 a = Rim[i] * SealHalf, b = Rim[(i + 1) % Rim.Length] * SealHalf, mid = (Heart + a + b) / 3f;
                var rt = Ui.Node(scene, "Shard", Centre.x + mid.x, Centre.y + mid.y, 0f, 0f);
                rt.pivot = new Vector2(.5f, .5f);
                var pts = new[] { Heart - mid, a - mid, b - mid };
                Ui.Shape(rt, 0f, 0f, 0f, 0f, pts, Ui.Mix(Wax, WaxEdge, .84f), WaxDark, null, false, "Wax");
                Ui.Line(rt, new[] { a - mid, b - mid }, 3.5f, WaxEdge);
                Ui.Line(rt, new[] { b - mid, Heart - mid, a - mid }, 1.6f, Ui.Hex("#ffc9d2"));
                (shards[i], shardWay[i], shardGroups[i]) = (rt, mid.normalized * (720f + 520f * Wind.Hash(211, i)), Group(rt));
                shardGroups[i].alpha = 0f;
            }
        }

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
            if (!started)
            {
                if (covered != null && covered()) return;
                started = true;
                startedAt = UiClock.Now;
            }
            if (skippedAt >= 0f)
            {
                float left = 1f - (UiClock.Now - skippedAt) / ActTwoUnlock.SkipFade;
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
            if (landed || !started || Time_ < ActTwoUnlock.SkipFrom) return;
            skippedAt = UiClock.Now;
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
            if (At(.02f)) KageAudio.PlayUi("hud_gate_close");
            for (int i = 0; i < ActTwoUnlock.CrackAt.Length; i++) if (At(ActTwoUnlock.CrackAt[i])) KageAudio.PlayUi("def_chip");
            if (At(ActTwoUnlock.BreakAt)) { KageAudio.PlayUi("boss_akari_prison_shatter"); KageAudio.PlayUi("ui_splash_reveal"); }
            last = t;
        }

        static float Ramp(float t, float from, float seconds) { return Mathf.Clamp01((t - from) / seconds); }

        /// <summary>Everything as it is <paramref name="t"/> seconds in.</summary>
        void Show(float t)
        {
            const float Break = ActTwoUnlock.BreakAt;
            float since = t - Break, strain = ActTwoUnlock.Strain(t), burst = Mathf.Clamp01(since / .16f), open = ActTwoUnlock.Opened(t);
            bool broken = since >= 0f;
            float calm = GameFeel.reduceFlash ? .4f : 1f;

            // the map he came from leaves the night
            if (old != null)
            {
                float a = 1f - Ramp(t, .05f, .4f);
                foreach (var part in old.Bar) Alpha(part, a);
                foreach (var part in old.Rows) Alpha(part, a);
                if (old.Keys != null) Alpha(old.Keys, a);
                if (old.Map != null) Alpha(old.Map, a);
                if (old.Card != null) Alpha(old.Card, a);
            }

            float come = old == null ? 1f : UiEase.Ease.Evaluate(Ramp(t, .05f, .42f));
            shade.SetAlpha(come * (1f - burst));
            behind.SetAlpha(broken ? 0f : (.10f + .9f * strain) * come);

            // the night opens
            if (night.gameObject.activeSelf)
            {
                if (inked) ActOpening.Set(screen, Centre, open, true, Light, Turn, .75f * strain);
                else Alpha(night, 1f - open);
                if (open >= 1f) night.gameObject.SetActive(false);
            }

            // the seal: it strains, then it is gone and its pieces fly
            float shake = broken ? 0f : strain * 6f;
            Vector2 tremble = new Vector2(Wind.Noise(61, t * 34f) - .5f, Wind.Noise(67, t * 31f) - .5f) * 2f * shake;
            Vector2 at = Vector2.Lerp(sealFrom, Centre, come);
            seal.anchoredPosition = new Vector2(at.x, -at.y) + tremble;
            seal.localScale = Vector3.one * Mathf.Lerp(.12f, 1f + .045f * strain, come);
            sealGroup.alpha = broken ? 0f : Mathf.Clamp01(come * 3f);
            for (int i = 0; i < cracks.Length; i++) cracks[i].SetAlpha(UiEase.OutCubic(Ramp(t, ActTwoUnlock.CrackAt[i], .14f)));
            for (int i = 0; i < shards.Length; i++)
            {
                float gone = Ramp(since, .3f, .55f);
                shardGroups[i].alpha = broken ? 1f - gone : 0f;
                if (!broken || gone >= 1f) continue;
                float far = (1f - Mathf.Exp(-2.6f * since)) / 2.6f;
                Vector2 mid = (Heart + Rim[i] * SealHalf + Rim[(i + 1) % Rim.Length] * SealHalf) / 3f, p = Centre + mid + shardWay[i] * far + new Vector2(0f, 420f * since * since);
                shards[i].anchoredPosition = new Vector2(p.x, -p.y);
                shards[i].localRotation = Quaternion.Euler(0f, 0f, (Wind.Hash(223, i) - .5f) * 900f * far);
                shards[i].localScale = Vector3.one * (1f + .8f * far);
            }

            // the chains: drawn in tight, they shiver with the seal and whip back into the corners
            for (int i = 0; i < chains.Length; i++)
            {
                float inTo = old == null ? 1f : UiEase.Ease.Evaluate(Ramp(t, .1f + .04f * i, .36f)), back = broken ? since * since * 5200f + since * 700f : 0f;
                float quiver = (Wind.Noise(71 + i, t * 40f) - .5f) * shake * 1.6f;
                Vector2 off = chainWay[i] * ((1f - inTo) * 900f + back) + new Vector2(-chainWay[i].y, chainWay[i].x) * quiver;
                chains[i].anchoredPosition = new Vector2(Centre.x, -Centre.y) + off;
                chainGroups[i].alpha = broken ? 1f - Ramp(since, .12f, .3f) : 1f;
            }

            // the light
            float fall = broken ? Mathf.Exp(-3.4f * since) : 0f;
            flare.SetAlpha(broken ? Mathf.Clamp01(burst * fall * 1.25f) * calm : .5f * strain * strain * calm);
            core.SetAlpha(broken ? Mathf.Clamp01(burst * Mathf.Exp(-5f * since) * 1.6f) * calm : .8f * strain * strain * calm);
            flareAt.localScale = Vector3.one * (broken ? 1f + 2.1f * UiEase.OutCubic(since / .5f) : .3f + .25f * strain);
            rays.SetAlpha(broken ? Mathf.Clamp01(1f - since / 1.1f) * Mathf.Max(.4f, calm) : .55f * strain);
            raysAt.localRotation = Quaternion.Euler(0f, 0f, 7f * t);
            raysAt.localScale = Vector3.one * (broken ? 1f + .5f * UiEase.OutCubic(since / .8f) : .22f + .3f * strain);

            rush.At(since);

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

    /// <summary>A chain drawn along its node from the left: flat links and links on edge, dark iron with a line of light.</summary>
    [AddComponentMenu("")]
    public sealed class ChainGraphic : MaskableGraphic
    {
        [SerializeField] float from;
        [SerializeField] Color iron, lit;

        public void Set(float start, Color dark, Color light) { (from, iron, lit) = (start, dark, light); SetVerticesDirty(); }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            float mid = r.center.y;
            const float step = 47f;
            // the flat ones first: those on edge go through them
            for (float x = from; x < r.width; x += step * 2f)
            {
                Link(vh, r.xMin + x, mid, 35f, 21f, 11f, iron);
                Link(vh, r.xMin + x, mid + 1.8f, 32f, 18f, 2.2f, lit);
            }
            for (float x = from + step; x < r.width; x += step * 2f)
            {
                Bar(vh, r.xMin + x - 32f, mid, 64f, 14f, iron);
                Bar(vh, r.xMin + x - 26f, mid + 2.8f, 52f, 2.8f, lit);
            }
        }

        static void Link(VertexHelper vh, float cx, float cy, float rx, float ry, float thick, Color c)
        {
            const int n = 14;
            int k = vh.currentVertCount;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f, cos = Mathf.Cos(a), sin = Mathf.Sin(a);
                vh.AddVert(new Vector3(cx + cos * rx, cy + sin * ry), c, Vector2.zero);
                vh.AddVert(new Vector3(cx + cos * (rx - thick), cy + sin * Mathf.Max(.5f, ry - thick)), c, Vector2.zero);
            }
            for (int i = 0; i < n; i++)
            {
                int a = k + i * 2, b = k + (i + 1) % n * 2;
                vh.AddTriangle(a, b, b + 1);
                vh.AddTriangle(a, b + 1, a + 1);
            }
        }

        static void Bar(VertexHelper vh, float x, float cy, float w, float h, Color c)
        {
            int k = vh.currentVertCount;
            float e = h * .5f;
            vh.AddVert(new Vector3(x, cy), c, Vector2.zero);
            vh.AddVert(new Vector3(x + e, cy + e), c, Vector2.zero);
            vh.AddVert(new Vector3(x + w - e, cy + e), c, Vector2.zero);
            vh.AddVert(new Vector3(x + w, cy), c, Vector2.zero);
            vh.AddVert(new Vector3(x + w - e, cy - e), c, Vector2.zero);
            vh.AddVert(new Vector3(x + e, cy - e), c, Vector2.zero);
            for (int i = 1; i < 5; i++) vh.AddTriangle(k, k + i, k + i + 1);
        }
    }

    /// <summary>Cracks of four points each, wide at the first and drawn out to nothing at the last. Px from the node, y down.</summary>
    [AddComponentMenu("")]
    public sealed class CrackGraphic : MaskableGraphic
    {
        [SerializeField] Vector2[] points = new Vector2[0];
        [SerializeField] float width;

        public void Set(Vector2[] fours, float wide) { (points, width) = (fours, wide); SetVerticesDirty(); }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            for (int c = 0; c + 3 < points.Length; c += 4)
            {
                int k = vh.currentVertCount;
                Vector2 way = (points[c + 3] - points[c]).normalized, across = new Vector2(-way.y, way.x);
                for (int i = 0; i < 4; i++)
                {
                    Vector2 half = across * (width * .5f * (1f - i * .3f));
                    Vector2 a = points[c + i] + half, b = points[c + i] - half;
                    vh.AddVert(new Vector3(a.x, -a.y), color, Vector2.zero);
                    vh.AddVert(new Vector3(b.x, -b.y), color, Vector2.zero);
                }
                for (int i = 0; i < 3; i++)
                {
                    vh.AddTriangle(k + i * 2, k + i * 2 + 1, k + i * 2 + 3);
                    vh.AddTriangle(k + i * 2, k + i * 2 + 3, k + i * 2 + 2);
                }
            }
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
            Color none = Ui.A(color, 0f);
            for (int i = 0; i < n; i++)
            {
                float a = (i + .7f * Wind.Hash(307, i)) / n * Mathf.PI * 2f, wide = .035f + .085f * Wind.Hash(311, i), len = 620f + 620f * Wind.Hash(313, i);
                int k = vh.currentVertCount;
                float strong = color.a * (.45f + .55f * Wind.Hash(317, i));
                for (int row = 0; row < 9; row++)
                {
                    // bright along its middle, nothing at its sides, less and less outward
                    float r = len * row / 8f + 8f, left = 1f - row / 8f;
                    vh.AddVert(new Vector3(Mathf.Cos(a - wide), Mathf.Sin(a - wide)) * r, none, Vector2.zero);
                    vh.AddVert(new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * r, Ui.A(color, strong * left * left), Vector2.zero);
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
    /// The petals that burst out of the broken seal and are taken by the wind: one mesh, each petal's place a function of the time since the seal broke. The drawn petals of
    /// <see cref="SakuraSprites"/>; without their picture there is no rush.
    /// </summary>
    [AddComponentMenu("")]
    public sealed class PetalRush : MaskableGraphic
    {
        [SerializeField] int count;
        float since = -1f, looseAt = -1f;
        bool loose;

        public override Texture mainTexture { get { var t = SakuraSprites.Tex(SakuraSprites.PetalArt); return t != null ? t : base.mainTexture; } }

        public static PetalRush Build(Transform parent, Vector2 centre, int petals)
        {
            var g = Ui.Node(parent, "Rush", centre.x, centre.y, 0f, 0f).gameObject.AddComponent<PetalRush>();
            g.raycastTarget = false;
            g.count = SakuraSprites.Tex(SakuraSprites.PetalArt) != null ? petals : 0;
            return g;
        }

        /// <summary>A small rush on its own, from now, that goes when it has blown over (a change between the acts, <see cref="MapChange"/>).</summary>
        public static void Loose(Transform screen, Vector2 centre, int petals)
        {
            var g = Build(screen, centre, petals);
            g.gameObject.AddComponent<Canvas>();
            g.loose = true;
        }

        void Update()
        {
            if (!loose) return;
            if (looseAt < 0f) looseAt = UiClock.Now;
            At(UiClock.Now - looseAt);
            if (since > 2.5f || !UiClock.Animate) HomeKit.Kill(gameObject);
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
                float near = Wind.Hash(401, i), t = since - .45f * Wind.Hash(409, i) * Wind.Hash(419, i), stay = 1.3f + 1.1f * Wind.Hash(421, i);
                if (t <= 0f || t >= stay) continue;
                float a = (i + Wind.Hash(431, i)) / count * Mathf.PI * 2f, drag = 1.9f + .8f * Wind.Hash(433, i);
                float far = (900f + 1900f * near) * (1f - Mathf.Exp(-drag * t)) / drag;
                float x = Mathf.Cos(a) * far + 95f * t * t, y = Mathf.Sin(a) * far * .72f - 52f * t * t + 26f * Mathf.Sin(t * 5f + i);
                float half = (9f + 19f * near * near) * (.55f + .45f * Mathf.Clamp01(t * 5f)), alpha = Mathf.Clamp01(t * 9f) * Mathf.Clamp01((stay - t) / .45f);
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
