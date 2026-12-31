using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The spear Kage's impaling finisher leaves in a beaten foe (<see cref="CombatLab.SpriteClips.FinisherSpearImpale"/>): his own weapon, drawn
    /// part for part as his rig draws it (<see cref="SpearVisual.DrawFor"/>), driven point first through the foe into the deck and leaning back
    /// toward the side he came from. The foe it pins owns it, and a new round, a story kneel or the foe's removal takes it away
    /// (Fighter.Finisher.cs). A yari's stands upright in the deck while he fights from it (<see cref="Stand"/>): that one is his own, and
    /// goes as he takes hold of it again.
    /// </summary>
    public sealed class FinisherProp
    {
        /// <summary>Degrees from the deck the shaft stands at.</summary>
        public const float Lean = 78f;
        /// <summary>How deep the point is driven into the deck, metres.</summary>
        public const float Depth = .22f;
        /// <summary>Draw order above the pinned foe's own: the shaft runs through its body, and Kage is drawn in front of both.</summary>
        public const int AboveFoe = 400;

        /// <summary>Where the point goes into the deck, and where the far end of the shaft stands.</summary>
        public Vector2 Point { get; }
        public Vector2 Butt { get; }
        public string WeaponId { get; }
        /// <summary>The prop in the scene. Null once it is removed.</summary>
        public GameObject Root { get; private set; }
        public bool Planted => Root != null;
        /// <summary>The shaft's angle from the deck, degrees, toward the foe from Kage's side.</summary>
        public float Angle { get; }

        /// <summary>A piece of the weapon: its outline in the weapon's own frame, and the mesh above the head it runs through and the one below.</summary>
        sealed class Piece
        {
            public string name;
            public Vector2[] outline;
            public Color colour;
            public MeshFilter above, below;
        }

        readonly List<Piece> _pieces;
        readonly float _tip, _scale;
        Vector2 _hidden = new(-1f, -1f);        // metres up the shaft from the point: where it comes out of the head, and where it goes in
        /// <summary>Metres up the shaft from its point where it comes out of the head it was driven through, and where it goes in; negative: it goes through none.</summary>
        public Vector2 Inside => _hidden;

        /// <summary>World x of the shaft at the height <paramref name="y"/>.</summary>
        public float AlongX(float y) => Mathf.LerpUnclamped(Point.x, Butt.x, Mathf.Approximately(Point.y, Butt.y) ? 0f : (y - Point.y) / (Butt.y - Point.y));

        /// <summary>The blood of the foe it went through, gone with it; null for a weapon that stands in the deck alone.</summary>
        public FinisherBlood Blood { get; private set; }

        FinisherProp(GameObject root, string weapon, Vector2 point, Vector2 butt, float angle, List<Piece> pieces, float tip, float scale)
        {
            _pieces = pieces;
            _tip = tip;
            _scale = scale;
            Root = root;
            WeaponId = weapon;
            Point = point;
            Butt = butt;
            Angle = angle;
        }

        /// <summary>
        /// Plants <paramref name="weaponId"/> at <paramref name="feet"/>, the deck under the foe, its far end leaning toward <paramref name="from"/> (the
        /// side Kage drove it from, -1 or 1 along x), under <paramref name="parent"/> so it goes with the fight's scene.
        /// </summary>
        public static FinisherProp Plant(string weaponId, Transform parent, Vector2 feet, float from, int order)
        {
            float side = from < 0f ? -1f : 1f;
            // the shaft points from its far end down through the foe: away from Kage's side, steep
            return Drive(weaponId, parent, feet, side > 0f ? -(180f - Lean) : -Lean, side, Depth, order, 1f, 1f);
        }

        /// <summary>How deep the yari stands in the deck, metres: as deep as his drawings have it (slide in kage_yari.py).</summary>
        public const float StandDepth = .07f;
        /// <summary>How deep his last blow drives it, through the foe and all his weight behind it.</summary>
        public const float SlamDepth = .16f;
        /// <summary>The length of the yari from butt to point on his drawings, metres (kage_yari_parts.py), and how much thicker than the rig's it is there.</summary>
        const float DrawnLength = 2.2f, DrawnGirth = 1.35f;

        /// <summary>
        /// Stands <paramref name="weaponId"/> upright, point down, in the deck at <paramref name="at"/>, for a weapon he lets go of there: the size it
        /// has in his drawings with <paramref name="drawn"/>, else the size his rig holds.
        /// </summary>
        public static FinisherProp Stand(string weaponId, Transform parent, Vector2 at, float facing, bool drawn, int order, float depth = StandDepth)
        {
            float own = 0f, tip = SpearMoves.BladeLength + .08f;
            SpearVisual.DrawFor(weaponId, (name, pts, color, role, sub, rim, glow) => { foreach (var p in pts) own = Mathf.Max(own, tip - p.x); });
            return Drive(weaponId, parent, at, -90f, -facing, depth, order, drawn && own > 0f ? DrawnLength / own : 1f, drawn ? DrawnGirth : 1f);
        }

        static FinisherProp Drive(string weaponId, Transform parent, Vector2 feet, float angle, float side, float depth, int order, float scale, float girth)
        {
            var root = new GameObject("FinisherProp " + (weaponId ?? "spear"));
            root.transform.SetParent(parent, false);
            Vector2 down = KMath.Dir(angle);
            Vector2 point = new(feet.x, feet.y);
            float tip = SpearMoves.BladeLength + .08f;
            var shaft = new GameObject("Shaft");
            shaft.transform.SetParent(root.transform, false);
            root.transform.position = new Vector3(point.x, point.y - depth, 0f);
            root.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            // the weapon's own frame has its point at x = tip: put that on the deck, the edge up as it is in his hands
            shaft.transform.localPosition = new Vector3(-tip * scale, 0f, 0f);
            shaft.transform.localScale = new Vector3(scale, side > 0f ? -girth : girth, 1f);
            float length = tip;
            var block = new MaterialPropertyBlock();
            var pieces = new List<Piece>();
            // each piece twice: the length above a head it is driven through, and the length that has come out below it. Whole until there is one
            MeshRenderer Add(string name, Vector2[] outline, Color colour, int at)
            {
                var r = MeshKit.MakeRenderer(name, shaft.transform, MeshKit.Poly(outline, colour, name), MeshKit.Alpha, at);
                var out_ = MeshKit.MakeRenderer(name + "_Out", shaft.transform, new Mesh { name = name + "_Out" }, MeshKit.Alpha, at);
                pieces.Add(new Piece { name = name, outline = outline, colour = colour, above = r.GetComponent<MeshFilter>(), below = out_.GetComponent<MeshFilter>() });
                return r;
            }
            SpearVisual.DrawFor(weaponId, (name, pts, color, role, sub, rim, glow) =>
            {
                foreach (var p in pts) length = Mathf.Max(length, tip - p.x);
                int at = order + sub * 2 + 1;
                if (rim) Add(name + "_Rim", MeshKit.Grow(pts, .003f), KMath.Hex("#050304"), at - 1);
                var r = Add(name, pts, color, at);
                if (glow > 1.01f)
                {
                    block.Clear();
                    block.SetVector(MeshKit.PropColor, new Vector4(glow, glow, glow, 1f));
                    r.SetPropertyBlock(block);
                    pieces[^1].below.GetComponent<MeshRenderer>().SetPropertyBlock(block);
                }
            });
            Vector2 butt = point + Vector2.down * depth - down * (length * scale);
            return new FinisherProp(root, weaponId, point + Vector2.down * depth, butt, angle, pieces, tip, scale);
        }

        /// <summary>
        /// The shaft runs through a head: it goes in at the crown and comes out under the jaw, and what is inside the skull is not seen. Called again as the
        /// head sinks on it.
        /// </summary>
        internal void Through(Vector2 skull, Vector2 crown)
        {
            if (Root == null) return;
            Vector2 up = (Butt - Point).normalized, middle = (skull + crown) / 2f;
            float at = Vector2.Dot(middle - Point, up), half = Mathf.Max(.09f, Vector2.Distance(skull, crown) * HeadHalf);
            var hidden = new Vector2(at - half, at + half);
            if ((hidden - _hidden).sqrMagnitude < 1e-5f) return;
            _hidden = hidden;
            foreach (var p in _pieces)
            {
                Swap(p.above, Cut(p.outline, _tip - hidden.y / _scale, false), p);
                Swap(p.below, Cut(p.outline, _tip - hidden.x / _scale, true), p);
            }

            static void Swap(MeshFilter filter, Vector2[] outline, Piece p)
            {
                if (filter.sharedMesh != null) MeshKit.DestroySafe(filter.sharedMesh);
                filter.sharedMesh = outline.Length < 3 ? new Mesh { name = p.name } : MeshKit.Poly(outline, p.colour, p.name);
            }
        }

        /// <summary>How far the head hides the shaft to either side of its middle, against its height from the foot of the skull to the crown.</summary>
        const float HeadHalf = .56f;

        /// <summary>The part of an outline on one side of a line across the shaft: toward the point (x above <paramref name="x"/>) or toward the butt.</summary>
        static Vector2[] Cut(Vector2[] outline, float x, bool toward)
        {
            var kept = new List<Vector2>();
            bool In(Vector2 p) => toward ? p.x >= x : p.x <= x;
            for (int i = 0; i < outline.Length; i++)
            {
                Vector2 a = outline[i], b = outline[(i + 1) % outline.Length];
                if (In(a)) kept.Add(a);
                if (In(a) != In(b)) kept.Add(Vector2.Lerp(a, b, (x - a.x) / (b.x - a.x)));
            }
            return kept.ToArray();
        }

        /// <summary>
        /// Blood bursts from the foe where the shaft goes in, <paramref name="height"/> up, away from Kage (<paramref name="away"/>, -1 or 1 along x):
        /// on the deck (at the height <paramref name="deck"/>) under the foe drawn at <paramref name="body"/>, in the air in front of the weapon drawn at <paramref name="order"/>.
        /// </summary>
        internal void Bleed(float height, float away, int body, int order, float deck = 0f)
        {
            var wound = new Vector2(Mathf.LerpUnclamped(Point.x, Butt.x, Mathf.InverseLerp(Point.y, Butt.y, height)), height);
            Blood ??= new FinisherBlood(Root.transform.parent, wound, away, body - 60, order + 60, deck);
        }

        /// <summary>Takes it out of the scene and frees its meshes.</summary>
        public void Remove()
        {
            Blood?.Remove();
            Blood = null;
            if (Root == null) return;
            foreach (var mf in Root.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null) MeshKit.DestroySafe(mf.sharedMesh);
            Root.SetActive(false);
            MeshKit.DestroySafe(Root);
            Root = null;
        }
    }
}
