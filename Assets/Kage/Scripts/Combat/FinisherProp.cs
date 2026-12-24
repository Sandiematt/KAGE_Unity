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

        /// <summary>The blood of the foe it went through, gone with it; null for a weapon that stands in the deck alone.</summary>
        public FinisherBlood Blood { get; private set; }

        FinisherProp(GameObject root, string weapon, Vector2 point, Vector2 butt, float angle)
        {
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
            SpearVisual.DrawFor(weaponId, (name, pts, color, role, sub, rim, glow) =>
            {
                foreach (var p in pts) length = Mathf.Max(length, tip - p.x);
                int at = order + sub * 2 + 1;
                if (rim) MeshKit.MakeRenderer(name + "_Rim", shaft.transform, MeshKit.Poly(MeshKit.Grow(pts, .003f), KMath.Hex("#050304"), name + "_Rim"), MeshKit.Alpha, at - 1);
                var r = MeshKit.MakeRenderer(name, shaft.transform, MeshKit.Poly(pts, color, name), MeshKit.Alpha, at);
                if (glow > 1.01f)
                {
                    block.Clear();
                    block.SetVector(MeshKit.PropColor, new Vector4(glow, glow, glow, 1f));
                    r.SetPropertyBlock(block);
                }
            });
            Vector2 butt = point + Vector2.down * depth - down * (length * scale);
            return new FinisherProp(root, weaponId, point, butt, angle);
        }

        /// <summary>
        /// Blood bursts from the foe where the shaft goes in, <paramref name="height"/> up, away from Kage (<paramref name="away"/>, -1 or 1 along x):
        /// on the deck under the foe drawn at <paramref name="body"/>, in the air in front of the weapon drawn at <paramref name="order"/>.
        /// </summary>
        internal void Bleed(float height, float away, int body, int order)
        {
            var wound = new Vector2(Mathf.LerpUnclamped(Point.x, Butt.x, Mathf.InverseLerp(Point.y, Butt.y, height)), height);
            Blood ??= new FinisherBlood(Root.transform.parent, wound, away, body - 60, order + 60);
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
