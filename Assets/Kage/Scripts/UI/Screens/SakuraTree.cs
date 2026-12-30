using UnityEngine;
using UnityEngine.UI;

namespace Kage
{
    /// <summary>
    /// The old cherry tree of the Act II map (the owner, 2026-12-29: "redesign the act 2 tree in the UI completely, use tripo MCP"): one picture, modelled in Tripo and inked flat by
    /// Tools/tripo_ink (docs/raikon-sakura-tripo-ledger.md) after the owner's reference: a twisted trunk on a rock ledge, and single blossoms on fine twigs. It stands on the near hill at the right,
    /// its long bough out over the moon. It lives on the wind: the crown leans from the roots, the long bough dips and lifts, the blossom stirs, and the twig that hangs before the moon swings by
    /// itself. All of it is one grid bent on a canvas of its own, so nothing else is drawn anew for it.
    /// No screen puts it up now: the map's right side is the moon and the torii (<see cref="SakuraArt"/>).
    /// </summary>
    [AddComponentMenu("")]
    public sealed class SakuraTree : MaskableGraphic
    {
        public const string Art = "sakura_tree";

        // where the picture lies on the 1600 x 900 screen, px, y down: its crown clear of the purse, the foot of its rock under the near hill's edge
        const float Left = 872f, Top = 67f, Width = 792f, Height = 737f;
        const int Cols = 56, Rows = 40;
        // the twig that hangs clear: its middle, its top and its foot, shares of the picture
        static readonly Vector3 Hanging = new Vector3(0.56f, 0.518f, 0.618f);

        /// <summary>How far each wind moves a corner of the grid.</summary>
        struct Loose
        {
            public float u, v, lean, dip, stir, swing;
        }

        static Loose[] _loose;
        bool _still;

        public override Texture mainTexture { get { var t = SakuraSprites.Tex(Art); return t != null ? t : base.mainTexture; } }

        /// <summary>Puts the tree on a 1600 x 900 screen. Nothing without its picture.</summary>
        public static void Build(Transform screen)
        {
            if (SakuraSprites.Tex(Art) == null) return;
            var window = Ui.Node(screen, "SakuraTree", 0, 0, 1600, 900);        // on a wider screen it ends where the painted sky ends
            window.gameObject.AddComponent<Canvas>();
            window.gameObject.AddComponent<RectMask2D>();
            var tree = Ui.Node(window, "Tree", Left, Top, Width, Height).gameObject.AddComponent<SakuraTree>();
            tree.raycastTarget = false;
        }

        static float Rise(float from, float to, float x) { return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, x)); }

        static Loose[] Weigh()
        {
            var all = new Loose[(Cols + 1) * (Rows + 1)];
            for (int i = 0; i < all.Length; i++)
            {
                float u = i % (Cols + 1) / (float)Cols, v = i / (Cols + 1) / (float)Rows;
                var l = new Loose { u = u, v = v };
                float up = Rise(0.79f, 0f, v), off = Rise(0.97f, 0.87f, v);         // the rock and the roots stand
                l.lean = up * up;
                l.dip = Mathf.Pow(Rise(0.55f, 0.02f, u), 1.3f) * off;
                l.stir = Mathf.Max(Rise(0.46f, 0.38f, v), Rise(0.46f, 0.36f, u)) * off;
                float down = (v - Hanging.y) / (Hanging.z - Hanging.y);
                if (down > 0f && down < 1.4f) l.swing = down * Rise(0.078f, 0.058f, Mathf.Abs(u - Hanging.x));
                all[i] = l;
            }
            return all;
        }

        void Update()
        {
            bool held = !UiClock.Animate;
            if (held && _still) return;
            _still = held;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var loose = _loose ??= Weigh();
            float t = UiClock.Animate ? UiClock.Now : 0f, blows = UiClock.Animate ? 1f : 0f;
            // slow noises that never come round, so the tree is never seen to repeat itself
            float gust = Wind.Noise(711, t * 0.23f), lean = blows * (5.5f * (Wind.Noise(713, t * 0.17f) - 0.5f) + 3f * (gust - 0.5f));
            float dip = blows * (7f * (Wind.Noise(719, t * 0.21f) - 0.5f) + 1.2f * Mathf.Sin(t * 0.9f)), stir = blows * (0.5f + 0.9f * gust);
            Color32 tint = color;
            var corner = UIVertex.simpleVert;
            corner.color = tint;
            for (int i = 0; i < loose.Length; i++)
            {
                ref readonly var l = ref loose[i];
                float x = lean * l.lean, y = dip * l.dip;
                if (l.stir > 0f)
                {
                    x += stir * l.stir * Mathf.Sin(l.u * 23f + l.v * 11f - t * 1.6f);
                    y += stir * l.stir * 0.8f * Mathf.Sin(l.u * 17f - l.v * 19f - t * 1.25f);
                }
                x += blows * l.swing * (3.6f * Mathf.Sin(t * 1.25f) + 5f * (gust - 0.5f));
                corner.position = new Vector3(l.u * Width + x, -(l.v * Height + y), 0f);
                corner.uv0 = new Vector2(l.u, 1f - l.v);
                vh.AddVert(corner);
            }
            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Cols; c++)
                {
                    int a = r * (Cols + 1) + c, b = a + Cols + 1;
                    vh.AddTriangle(a, a + 1, b + 1);
                    vh.AddTriangle(a, b + 1, b);
                }
        }
    }
}
