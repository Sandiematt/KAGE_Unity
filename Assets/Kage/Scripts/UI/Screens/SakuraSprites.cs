using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Kage
{
    /// <summary>
    /// The menus' cherry blossoms (the owner, 2026-12-29: "use tripo MCP to design the cherry blossom in the UI and place them there"): a flowering branch, single blossoms and a tumbling petal,
    /// modelled in Tripo and inked flat by Tools/tripo_ink (docs/raikon-sakura-tripo-ledger.md). They are textures under Content/CoreUI/UI/Sakura. Where one is missing the screen keeps what it drew before.
    /// Nothing here takes a click or the focus, and all of it is put on a screen behind its text and buttons.
    /// </summary>
    public static class SakuraSprites
    {
        /// <summary>The branch, its cut end at the left; the blossom from four sides in a row; the petal in <see cref="PetalFrames"/> steps of one turn, row by row from the top.</summary>
        public const string BranchArt = "sakura_branch", BlossomArt = "sakura_blossom", PetalArt = "sakura_petal";
        public const int BlossomSides = 4, PetalColumns = 6, PetalRows = 4, PetalFrames = PetalColumns * PetalRows;

        /// <summary>The middle of a small white square in the corner of the blossoms' picture, for a mesh that draws plain colours and blossoms in one go.</summary>
        public static readonly Vector2 White = new Vector2(8f / 1024f, 8f / 256f);

        // where the branch leaves its picture: the cut end, from the bottom left
        static readonly Vector2 CutEnd = new Vector2(0.045f, 0.35f);
        // its height for its width, as it was drawn: Unity may keep it squared until its import settings are set
        const float BranchTall = 966f / 1200f;

        static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();

        /// <summary>A picture under Content/CoreUI/UI/Sakura, or null while it is not there.</summary>
        public static Texture2D Tex(string name)
        {
            if (textures.TryGetValue(name, out var t) && t != null) return t;
            t = CoreContent.Load<Texture2D>("UI/Sakura/" + name);
            textures[name] = t;
            return t;
        }

        /// <summary>The whole stage as a window for branches that grow in from outside it: on a wider screen they end where the painted scene ends.</summary>
        public static RectTransform Window(Transform parent, float w = 1600f, float h = 900f)
        {
            var rt = Ui.Node(parent, "Sakura", 0, 0, w, h);
            rt.gameObject.AddComponent<RectMask2D>();
            return rt;
        }

        /// <summary>
        /// A branch rooted at (<paramref name="x"/>, <paramref name="y"/>) in its parent's px, <paramref name="width"/> long, reaching right, or left with <paramref name="flip"/>; <paramref name="tilt"/> lifts
        /// its tip, degrees. It stirs a little on the wind. Null without the picture.
        /// </summary>
        public static RawImage Branch(Transform parent, float x, float y, float width, bool flip, float tilt, Color tint, int seed = 1)
        {
            var tex = Tex(BranchArt);
            if (tex == null) return null;
            var rt = Ui.Node(parent, "SakuraBranch", x, y, width, width * BranchTall);
            rt.pivot = flip ? new Vector2(1f - CutEnd.x, CutEnd.y) : CutEnd;
            rt.anchoredPosition = new Vector2(x, -y);
            var img = rt.gameObject.AddComponent<RawImage>();
            img.texture = tex;
            img.color = tint;
            img.raycastTarget = false;
            if (flip) img.uvRect = new Rect(1f, 0f, -1f, 1f);
            rt.gameObject.AddComponent<SakuraSway>().Set(flip ? -tilt : tilt, seed);
            return img;
        }

        /// <summary>One blossom, its middle at (<paramref name="cx"/>, <paramref name="cy"/>), seen from one of its four sides and turned.</summary>
        public static RawImage Blossom(Transform parent, float cx, float cy, float size, int side, float turn, Color tint)
        {
            var tex = Tex(BlossomArt);
            if (tex == null) return null;
            var rt = Ui.Node(parent, "SakuraBlossom", cx, cy, size, size);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.localRotation = Quaternion.Euler(0f, 0f, turn);
            var img = rt.gameObject.AddComponent<RawImage>();
            img.texture = tex;
            img.color = tint;
            img.raycastTarget = false;
            img.uvRect = SideUv(side);
            return img;
        }

        /// <summary>The part of the blossoms' picture with one side.</summary>
        public static Rect SideUv(int side) { return new Rect((side & (BlossomSides - 1)) / (float)BlossomSides, 0f, 1f / BlossomSides, 1f); }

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

    /// <summary>Stirs a branch about its cut end: a degree or so, slowly, on a noise that never comes round. Still with reduced motion.</summary>
    [AddComponentMenu("")]
    public sealed class SakuraSway : MonoBehaviour
    {
        [SerializeField] float tilt;        // kept in the copy of the screen that the ink wipe takes away
        [SerializeField] int seed;

        public void Set(float degrees, int s) { tilt = degrees; seed = s; Tick(); }

        void Update() { Tick(); }

        void Tick()
        {
            float t = UiClock.Reduced || UiClock.Skip ? 0f : UiClock.Now;
            float bend = 1.5f * (Wind.Noise(seed * 13 + 3, t * 0.31f) - 0.5f) + 0.5f * (Wind.Noise(seed * 13 + 5, t * 1.07f) - 0.5f);
            transform.localRotation = Quaternion.Euler(0f, 0f, tilt + bend);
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
        SakuraDrift drift;
        bool still;

        public override Texture mainTexture { get { var t = SakuraSprites.Tex(SakuraSprites.PetalArt); return t != null ? t : base.mainTexture; } }

        public void Set(int n, Vector2 area, PetalField.Direction direction, float leaf, Color tint)
        {
            (count, box, way, size, color, drift) = (n, area, direction, leaf, tint, null);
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
                var p = drift.Sample(i, t);
                float half = size * p.Size * 0.5f;
                if (p.X < -half * 1.5f || p.Y < -half * 1.5f || p.X > drift.Width + half * 1.5f || p.Y > drift.Height + half * 1.5f) continue;
                int frame = (int)(p.Turn * SakuraSprites.PetalFrames) % SakuraSprites.PetalFrames;
                float du = 1f / SakuraSprites.PetalColumns, dv = 1f / SakuraSprites.PetalRows;
                float u = frame % SakuraSprites.PetalColumns * du, v = 1f - (frame / SakuraSprites.PetalColumns + 1) * dv;
                float a = p.Roll * Mathf.Deg2Rad;
                Vector2 x = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * half, y = new Vector2(-x.y, x.x), c = new Vector2(p.X, -p.Y);
                Color32 col = Ui.A(color, color.a * p.Alpha);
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
