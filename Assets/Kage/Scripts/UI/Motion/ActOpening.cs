using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Kage
{
    /// <summary>
    /// The way a chapter opens on the campaign map: a hole with a ragged, lit edge grows out of the middle of the screen that goes, or closes into it on the way back, and what comes lies under it. One look for the
    /// unlock (<see cref="ActCeremony"/>) and for every change after it (<see cref="MapChange"/>). The parts that go wear one material (Kage/ActOpening); a step of the opening is five shader
    /// numbers, so nothing is drawn anew for it. Px of the 1600 x 900 stage, y down.
    /// </summary>
    public static class ActOpening
    {
        /// <summary>How far the ink of the edge runs ahead and stays behind.</summary>
        const float Ragged = 150f;

        /// <summary>The middle of the stage: what the opening comes out of.</summary>
        public static readonly Vector2 Centre = new Vector2(800f, 450f);

        static readonly int AtId = Shader.PropertyToID("_ActOpenAt"), HowId = Shader.PropertyToID("_ActOpenHow"), LightId = Shader.PropertyToID("_ActOpenLight"),
            TurnId = Shader.PropertyToID("_ActOpenTurn"), NoiseId = Shader.PropertyToID("_ActOpenNoise");

        static Material material;
        static Texture2D noise;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { (material, noise) = (null, null); }

        static Material Ink
        {
            get
            {
                if (material != null) return material;
                var shader = Resources.Load<Shader>("Kage/ActOpening");
                if (shader == null || !shader.isSupported) return null;
                noise = Clouds();
                return material = new Material(shader) { name = "ActOpening", hideFlags = HideFlags.HideAndDontSave };
            }
        }

        /// <summary>Gives everything drawn under <paramref name="going"/> the edge. False without the shader: then it can only fade.</summary>
        public static bool Wear(Transform going)
        {
            var ink = Ink;
            if (ink == null) return false;
            foreach (var g in going.GetComponentsInChildren<Graphic>(true))
                if (g.material == g.defaultMaterial) g.material = ink;
            return true;
        }

        /// <summary>The radius at which the opening has passed everything on the stage.</summary>
        static readonly float Reach = Centre.magnitude + Ragged * .55f;

        /// <summary>The radius of an opening that is <paramref name="open"/> wide, 0 to 1: at 0 nothing of it is seen and at 1 it has passed every corner.</summary>
        public static float Radius(float open) { return Mathf.Lerp(-Ragged * .55f, Reach, open); }

        /// <summary>The arriving landscape lights the moving edge. The one-time ceremony has its own brighter flash.</summary>
        public static void Set(RectTransform stage, float open, bool outside, ActLook look)
        {
            // A long wash of the next sky bleaches the outgoing chapter before the cut reaches it.
            Set(stage, open, outside, look.Light, Ui.A(look.Turn, .14f));
        }

        /// <summary>
        /// Puts the opening at <paramref name="open"/>, 0 to 1. <paramref name="outside"/>: what goes lies around it (Act II opens); else it lies in it (Act II closes). The colours of what goes turn as the opening starts, or before
        /// that by <paramref name="early"/>, 0 to 1.
        /// </summary>
        public static void Set(RectTransform stage, float open, bool outside, Color light, Color turn, float early = 0f)
        {
            Vector2 half = ((RectTransform)stage.GetComponentInParent<Canvas>().rootCanvas.transform).rect.size * .5f;       // the screen in px of the stage, which stands in its middle
            Shader.SetGlobalVector(AtId, new Vector4(half.x, half.y, 0f, Radius(open)));
            Shader.SetGlobalVector(HowId, new Vector4(outside ? 1f : -1f, Ragged, 96f, outside ? 7f : 6f));
            Shader.SetGlobalVector(LightId, Shown(light));
            Shader.SetGlobalVector(TurnId, Shown(Ui.A(turn, turn.a * Mathf.Clamp01((outside ? open : 1f - open) * 9f + early))));
            Shader.SetGlobalTexture(NoiseId, noise);
        }

        /// <summary>A colour as the shader counts with it: a global one is handed over as it is.</summary>
        static Vector4 Shown(Color c) { return QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c; }

        /// <summary>Soft clouds that repeat without a seam: what makes the edge ragged.</summary>
        static Texture2D Clouds()
        {
            const int N = 128;
            var random = new System.Random(29);
            var sum = new float[N * N];
            foreach (var (cells, share) in new[] { (4, .5f), (8, .28f), (16, .15f), (32, .07f) })
            {
                var grid = new float[cells * cells];
                for (int i = 0; i < grid.Length; i++) grid[i] = (float)random.NextDouble();
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float u = x * cells / (float)N, v = y * cells / (float)N;
                        int i = (int)u, j = (int)v, i1 = (i + 1) % cells, j1 = (j + 1) % cells;
                        float a = Mathf.SmoothStep(0f, 1f, u - i), b = Mathf.SmoothStep(0f, 1f, v - j);
                        sum[y * N + x] += share * Mathf.Lerp(Mathf.Lerp(grid[j * cells + i], grid[j * cells + i1], a), Mathf.Lerp(grid[j1 * cells + i], grid[j1 * cells + i1], a), b);
                    }
            }
            var px = new Color32[N * N];
            for (int i = 0; i < px.Length; i++)
            {
                byte b = (byte)(255f * Mathf.Clamp01((sum[i] - .5f) * 1.7f + .5f));
                px[i] = new Color32(b, b, b, 255);
            }
            var t = new Texture2D(N, N, TextureFormat.RGBA32, true, true) { name = "ActOpeningClouds", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }
    }

    /// <summary>What stands on a campaign map, found by the names <see cref="CampaignScreen"/> gives: the parts of the top bar in their order, the chapter rows, the panel with its nodes.</summary>
    public sealed class MapParts
    {
        public readonly List<RectTransform> Bar = new List<RectTransform>(), Rows = new List<RectTransform>(), Nodes = new List<RectTransform>();
        public RectTransform Keys, Map, Card;

        public MapParts(Transform screen)
        {
            bool bar = false;
            foreach (Transform t in screen)
            {
                if (!t.gameObject.activeSelf || !(t is RectTransform rt)) continue;     // what was taken down goes only at the frame's end
                string name = t.name;
                if (name == "Back") bar = true;
                if (name.StartsWith("Chapter_", StringComparison.Ordinal)) { bar = false; Rows.Add(rt); }
                else if (name == "KeyHints") { bar = false; Keys = rt; }
                else if (name == "Map") Map = rt;
                else if (name == "CardColumn") Card = rt;
                else if (bar) Bar.Add(rt);
            }
            if (Map == null) return;
            foreach (Transform t in Map)
                if (t.gameObject.activeSelf && t.name.StartsWith("Node_", StringComparison.Ordinal)) Nodes.Add((RectTransform)t);
        }

        /// <summary>Everything but the backdrop and the front petals, the panel's nodes left out: they lie on the panel.</summary>
        public IEnumerable<RectTransform> All()
        {
            foreach (var b in Bar) yield return b;
            foreach (var r in Rows) yield return r;
            if (Keys != null) yield return Keys;
            if (Map != null) yield return Map;
            if (Card != null) yield return Card;
        }
    }

    /// <summary>
    /// The change between landscapes on the map: the new chapter opens out of the middle of the screen, or closes into it again, a little quicker. The map that goes is not drawn a second
    /// time: its own parts are taken aside before the screen is built again (<see cref="Leave"/>) and laid over the new ones (<see cref="Arrive"/>), which take input from the first moment.
    /// The parts both maps have stand in the same places the whole time and move from one act's to the other's, so nothing jumps.
    /// <para>All of it is a function of the opening's radius, so a press in the middle turns it round where it is.</para>
    /// </summary>
    [AddComponentMenu("")]
    public sealed class MapChange : MonoBehaviour
    {
        public const float OpenSeconds = 1.6f, CloseSeconds = 1.3f;

        // nearly even: the edge can be followed all the way over the screen, its second half as well as its first
        static readonly CubicBezier Eased = new CubicBezier(.4f, .15f, .75f, .8f);
        ActLook leaving, arriving;

        /// <summary>A part both maps have: where each has it, and how large.</summary>
        struct Shared
        {
            public RectTransform goes, comes;
            public UiOffsets goesAt, comesAt;
            public Vector2 goesHome, comesHome, goesSize, comesSize;
        }

        readonly List<Shared> shared = new List<Shared>();
        RectTransform stage;
        CanvasGroup group;
        RectTransform stroke;
        readonly List<(CanvasGroup group, float far)> going = new List<(CanvasGroup, float)>();      // the nodes of the map that goes, and how far each is from the centre
        bool opening, arrived, inked;
        float open, from, seconds;
        UiSteadyTime time;

        /// <summary>How far the landscape is open, 0 to 1.</summary>
        public float Open { get { return open; } }

        /// <summary>Taken aside, and its new map not built yet. One that is on the screen goes with it when the screen is built again for some other reason.</summary>
        public bool Waiting { get { return !arrived; } }

        /// <summary>How long a change takes that starts at <paramref name="from"/>: what is left of it, but never a flicker.</summary>
        public static float SecondsFrom(float from, bool opening) { return opening ? Mathf.Max(.3f, OpenSeconds * (1f - from)) : Mathf.Max(.25f, CloseSeconds * from); }

        /// <summary>How far the landscape is open <paramref name="t"/> seconds after a change that started at <paramref name="from"/>.</summary>
        public static float OpenAt(float t, float from, bool opening)
        {
            return Mathf.Lerp(from, opening ? 1f : 0f, Eased.Evaluate(t / SecondsFrom(from, opening)));
        }

        /// <summary>
        /// Call before the screen is built again for another chapter: takes what is on it aside. <paramref name="running"/> is the change under way, if any: it is turned round, or carried on when the
        /// new chapter has the look that is coming already. Null when there is nothing to change or motion is off.
        /// </summary>
        public static MapChange Leave(RectTransform screen, MapChange running, ActLook fromLook, ActLook toLook)
        {
            bool under = running != null && running.arrived;
            if (!UiClock.Animate) { if (under) HomeKit.Kill(running.gameObject); return null; }
            if (under) running.Rest();
            if (fromLook == toLook)
            {
                if (!under) return null;
                running.arrived = false;
                running.transform.SetParent(screen.parent, false);
                return running;
            }
            // Keep the edge in place on an immediate reversal. A third landscape starts its own opening.
            bool reverse = under && running.leaving == toLook;
            bool outward = reverse ? !running.opening : toLook != ActLook.Night;
            float at = reverse ? running.open : outward ? 0f : 1f;
            if (under) HomeKit.Kill(running.gameObject);
            var node = Ui.Fill(screen.parent, "Leaving");
            for (int i = 0, n = screen.childCount; i < n; i++)
            {
                var child = screen.GetChild(0);
                child.SetParent(node, false);
            }
            var change = node.gameObject.AddComponent<MapChange>();
            change.leaving = fromLook;
            change.arriving = toLook;
            change.opening = outward;
            change.open = change.from = at;
            return change;
        }

        /// <summary>The new map is built: the old one lies over it and goes.</summary>
        public void Arrive(RectTransform screen)
        {
            transform.SetParent(screen, false);
            transform.SetAsLastSibling();
            stage = screen;
            bool first = !time.Started && group == null;
            if (first)
            {
                // its own canvas: what moves on it must not make the new map batch again
                gameObject.AddComponent<Canvas>();
                group = gameObject.AddComponent<CanvasGroup>();
                group.blocksRaycasts = group.interactable = false;
                inked = ActOpening.Wear(transform);
                seconds = SecondsFrom(from, opening);
            }
            arrived = true;
            var old = new MapParts(transform);
            var now = new MapParts(screen);
            Pair(old, now);

            // the new panel lies whole under the old one: its own fade would show the hills through both
            if (now.Map != null) Settle(now.Map);
            float past = time.Seconds;        // carried on: part of the way is behind it
            for (int i = 0; i < now.Nodes.Count; i++) UiFx.In(now.Nodes[i], UiAnims.NodePop(Mathf.Max(0f, Reached(now, now.Nodes[i]) - .06f - past)));
            if (first)
            {
                foreach (var node in old.Nodes)
                {
                    Settle(node);
                    going.Add((node.TryGetComponent<CanvasGroup>(out var g) ? g : node.gameObject.AddComponent<CanvasGroup>(), Far(old, node)));
                }
                if (old.Card != null && old.Card.childCount > 0) UiFx.In(old.Card, new UiAnim("cardOut", .18f).Eased(UiEase.EaseIn).FromTo(UiProp.Alpha, 1f, 0f));
            }
            if (first && opening && arriving.PetalLight.a > 0f)
            {
                var rush = PetalRush.Loose(screen, PlatformQuality.Constrained ? 26 : 44, arriving);
                if (now.Bar.Count > 0) rush.transform.SetSiblingIndex(now.Bar[0].GetSiblingIndex());
            }
            Step(open);
        }

        /// <summary>Ends the entrances of a part at once.</summary>
        internal static void Settle(RectTransform part)
        {
            foreach (var a in part.GetComponents<UiAnimator>()) a.Cancel();
        }

        /// <summary>How far the middle of a node is from the centre of the opening.</summary>
        static float Far(MapParts map, RectTransform node)
        {
            Vector2 at = map.Map.anchoredPosition + node.anchoredPosition + new Vector2(node.sizeDelta.x, -node.sizeDelta.y) * .5f;
            return Vector2.Distance(new Vector2(at.x, -at.y), ActOpening.Centre);
        }

        /// <summary>When the opening's edge comes to a node, seconds from the start.</summary>
        float Reached(MapParts map, RectTransform node)
        {
            float far = Far(map, node);
            for (float t = 0f; t < seconds; t += .02f)
            {
                float r = ActOpening.Radius(OpenAt(t, from, opening));
                if (opening ? r >= far : r <= far) return t;
            }
            return seconds;
        }

        // ---------------- the parts both have ----------------

        void Pair(MapParts old, MapParts now)
        {
            shared.Clear();
            stroke = null;
            var taken = new HashSet<RectTransform>();
            foreach (var b in now.Bar)
            {
                var a = Same(b, old.Bar, taken);
                if (a != null) { taken.Add(a); Add(a, b, a.anchoredPosition, b.anchoredPosition); }
                else if (b.name == "Brush") stroke = b;
            }
            for (int i = 0; i < Mathf.Min(old.Rows.Count, now.Rows.Count); i++) Add(old.Rows[i], now.Rows[i], old.Rows[i].anchoredPosition, now.Rows[i].anchoredPosition);
            if (old.Map != null && now.Map != null) Add(old.Map, now.Map, old.Map.anchoredPosition, now.Map.anchoredPosition);
            // the hints stand somewhere else in their holder, which fills the screen
            if (old.Keys != null && now.Keys != null && old.Keys.childCount > 0 && now.Keys.childCount > 0)
                Add(old.Keys, now.Keys, ((RectTransform)old.Keys.GetChild(0)).anchoredPosition, ((RectTransform)now.Keys.GetChild(now.Keys.childCount - 1)).anchoredPosition);
        }

        static RectTransform Same(RectTransform of, List<RectTransform> among, HashSet<RectTransform> taken)
        {
            string text = of.TryGetComponent<Text>(out var t) ? t.text : null;
            foreach (var a in among)
                if (a.name == of.name && !taken.Contains(a) && (text == null || (a.TryGetComponent<Text>(out var other) && other.text == text))) return a;
            return null;
        }

        void Add(RectTransform goes, RectTransform comes, Vector2 goesHome, Vector2 comesHome)
        {
            shared.Add(new Shared
            {
                goes = goes, comes = comes, goesAt = UiOffsets.Of(goes), comesAt = UiOffsets.Of(comes),
                goesHome = goesHome, comesHome = comesHome, goesSize = goes.sizeDelta, comesSize = comes.sizeDelta,
            });
        }

        void Step(float share)
        {
            open = share;
            if (inked) ActOpening.Set(stage, open, opening, arriving);
            else group.alpha = opening ? 1f - open : open;
            // the nodes that go fade just ahead of the edge
            float edge = ActOpening.Radius(open);
            foreach (var (node, far) in going)
                if (node != null) node.alpha = Mathf.SmoothStep(0f, 1f, ((opening ? far - edge : edge - far) - 60f) / 170f);
            float done = opening ? open : 1f - open;
            for (int i = 0; i < shared.Count; i++)
            {
                var s = shared[i];
                Vector2 at = Vector2.Lerp(s.goesHome, s.comesHome, done);
                Vector2 size = Vector2.Lerp(s.goesSize, s.comesSize, done);
                if (s.goes != null) Put(s.goes, s.goesAt, at - s.goesHome, size, s.goesSize);
                if (s.comes != null) Put(s.comes, s.comesAt, at - s.comesHome, size, s.comesSize);
            }
            if (stroke != null) stroke.localScale = new Vector3(Mathf.Clamp01(done * 1.6f), 1f, 1f);
        }

        static void Put(RectTransform part, UiOffsets offsets, Vector2 off, Vector2 size, Vector2 own)
        {
            offsets.SetAnim(off);
            if ((size - own).sqrMagnitude > 1e-4f) part.localScale = new Vector3(own.x > 0f ? size.x / own.x : 1f, own.y > 0f ? size.y / own.y : 1f, 1f);
        }

        /// <summary>Everything stands where its own map has it.</summary>
        void Rest()
        {
            for (int i = 0; i < shared.Count; i++)
            {
                var s = shared[i];
                if (s.goes != null) Home(s.goes, s.goesAt, s.goesSize, s.comesSize);
                if (s.comes != null) Home(s.comes, s.comesAt, s.comesSize, s.goesSize);
            }
            if (stroke != null) stroke.localScale = Vector3.one;
            shared.Clear();
        }

        static void Home(RectTransform part, UiOffsets offsets, Vector2 own, Vector2 other)
        {
            offsets.SetAnim(Vector2.zero);
            if (own != other) part.localScale = Vector3.one;
        }

        void Update()
        {
            if (!arrived) return;
            if (!UiClock.Animate) { End(); return; }
            // the frame that built the new map was a long one: the change starts after it
            float t = time.Step();
            if (t >= seconds) { End(); return; }
            Step(OpenAt(t, from, opening));
        }

        void End()
        {
            Rest();
            HomeKit.Kill(gameObject);
        }
    }
}
