using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Kage
{
    /// <summary>
    /// The pictures of the menus' cherry blossom (the owner, 2026-12-29), modelled in Tripo and inked flat by Tools/tripo_ink
    /// (docs/raikon-sakura-tripo-ledger.md): textures under Content/CoreUI/UI/Sakura. The one in use is the 24 turns of a falling petal,
    /// drifting over Act II's map in its own pink and over the home screen in red. Without it the plain petals fall. Nothing here takes a
    /// click or the focus.
    /// </summary>
    public static class SakuraSprites
    {
        /// <summary>The petal in <see cref="PetalFrames"/> steps of one turn, row by row from the top.</summary>
        public const string PetalArt = "sakura_petal";
        public const int PetalColumns = 6, PetalRows = 4, PetalFrames = PetalColumns * PetalRows;

        static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();

        /// <summary>A picture under Content/CoreUI/UI/Sakura, or null while it is not there.</summary>
        public static Texture2D Tex(string name)
        {
            if (textures.TryGetValue(name, out var t) && t != null) return t;
            t = CoreContent.Load<Texture2D>("UI/Sakura/" + name);
            textures[name] = t;
            return t;
        }

        /// <summary>
        /// Petals on the wind over a w x h box: the new ones (<see cref="SakuraDrift"/>), or without their picture the plain ones the box had (<see cref="UiPetalView"/>), as many and in the same colours.
        /// </summary>
        public static RectTransform Petals(Transform parent, string name, float w, float h, int count, PetalField.Direction way, float leafW, float leafH, Color hot, Color maple, Color tint)
        {
            if (Tex(PetalArt) == null) return UiPetalView.Build(parent, name, 0, 0, w, h, new PetalField(count, w, h, way), leafW, leafH, hot, maple).transform as RectTransform;
            var rt = Ui.Node(parent, name, 0, 0, w, h);
            rt.gameObject.AddComponent<RectMask2D>();
            var leaves = Ui.Node(rt, "Leaves", 0, 0, w, h).gameObject.AddComponent<SakuraPetals>();
            leaves.raycastTarget = false;
            leaves.Set(count, new Vector2(w, h), way, leafW * 1.75f, tint);
            return rt;
        }
    }

    /// <summary>All the petals of a <see cref="SakuraDrift"/> as one mesh: no object for each petal, and one draw call.</summary>
    [AddComponentMenu("")]
    public sealed class SakuraPetals : MaskableGraphic
    {
        [SerializeField] int count;         // what makes the drift again in the copy of the screen that the ink wipe takes away
        [SerializeField] Vector2 box;
        [SerializeField] PetalField.Direction way;
        [SerializeField] float size;
        [SerializeField] Color[] reds;      // each petal one of these in turn, rather than the one colour of the drift
        [SerializeField] int every;         // two drifts at two depths share one wind: petals are dealt out, every so many to the near one
        [SerializeField] bool near;
        [SerializeField] Vector3 clear;     // a circle no petal crosses (a face): x and y of its middle, its radius; none while the radius is 0
        SakuraDrift drift;
        bool still;

        public override Texture mainTexture { get { var t = SakuraSprites.Tex(SakuraSprites.PetalArt); return t != null ? t : base.mainTexture; } }

        public void Set(int n, Vector2 area, PetalField.Direction direction, float leaf, Color tint)
        {
            (count, box, way, size, color, drift) = (n, area, direction, leaf, tint, null);
            SetVerticesDirty();
        }

        /// <summary>Colours the petals in turn from <paramref name="colours"/>. With <paramref name="deal"/> above 1 this is one of two layers of one drift: the near one
        /// (<paramref name="front"/>) takes every <paramref name="deal"/>th petal, the far one the rest. Petals fade out before the circle <paramref name="keepClear"/>.</summary>
        public void Dress(Color[] colours, int deal = 0, bool front = false, Vector3 keepClear = default)
        {
            (reds, every, near, clear) = (colours, deal, front, keepClear);
            SetVerticesDirty();
        }

        void Update()
        {
            bool held = UiClock.Reduced || UiClock.Skip;
            if (held && still) return;
            still = held;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (count <= 0) return;
            drift ??= new SakuraDrift(count, box.x, box.y, way);
            float t = UiClock.Reduced || UiClock.Skip ? 0f : UiClock.Now;
            for (int i = 0; i < drift.Count; i++)
            {
                if (every > 1 && (i % every == 0) != near) continue;
                var p = drift.Sample(i, t);
                float half = size * p.Size * 0.5f;
                if (p.X < -half * 1.5f || p.Y < -half * 1.5f || p.X > drift.Width + half * 1.5f || p.Y > drift.Height + half * 1.5f) continue;
                int frame = (int)(p.Turn * SakuraSprites.PetalFrames) % SakuraSprites.PetalFrames;
                float du = 1f / SakuraSprites.PetalColumns, dv = 1f / SakuraSprites.PetalRows;
                float u = frame % SakuraSprites.PetalColumns * du, v = 1f - (frame / SakuraSprites.PetalColumns + 1) * dv;
                float a = p.Roll * Mathf.Deg2Rad;
                Vector2 x = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * half, y = new Vector2(-x.y, x.x), c = new Vector2(p.X, -p.Y);
                Color hue = reds != null && reds.Length > 0 ? reds[i / Mathf.Max(1, every) % reds.Length] : color;
                float alpha = color.a * p.Alpha;
                if (clear.z > 0f) alpha *= Mathf.Clamp01((Vector2.Distance(new Vector2(p.X, p.Y), new Vector2(clear.x, clear.y)) - half - clear.z) / 45f);
                Color32 col = Ui.A(hue, alpha);
                int k = vh.currentVertCount;
                vh.AddVert(c - x - y, col, new Vector2(u, v));
                vh.AddVert(c - x + y, col, new Vector2(u, v + dv));
                vh.AddVert(c + x + y, col, new Vector2(u + du, v + dv));
                vh.AddVert(c + x - y, col, new Vector2(u + du, v));
                vh.AddTriangle(k, k + 1, k + 2);
                vh.AddTriangle(k, k + 2, k + 3);
            }
        }
    }
}
