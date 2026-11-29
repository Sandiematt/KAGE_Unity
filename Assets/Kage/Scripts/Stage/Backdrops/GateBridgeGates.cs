using System.Collections.Generic;
using UnityEngine;
using static Kage.Silhouettes;

namespace Kage
{
    /// <summary>
    /// The huge iron gates at the end of the Gate Bridge (SAN-148; screenplay: "Huge iron gates block the path forward"): two riveted iron leaves
    /// between stone gate towers, shut through Raikon's fight. Story staging opens them after his last scene (the prop cue "gate" → "open",
    /// SAN-152): the leaves swing back on their hinges over <see cref="OpenSeconds"/> and the road beyond shows, faintly lit. A skipped scene
    /// (<c>instant</c>) leaves them open at once. Cosmetic: no collider; the arena's wall is what holds the fight.
    /// </summary>
    public sealed class GateBridgeGates : StageProp
    {
        public const string PropId = "gate", Closed = "closed", Open = "open";

        /// <summary>Seconds the leaves take to swing open.</summary>
        public const float OpenSeconds = 2.4f;

        /// <summary>The gate's width and height (metres).</summary>
        public const float Width = 3.2f, Height = 5.4f;

        public override string Id => PropId;
        public override string State => _target >= 1f ? Open : Closed;

        /// <summary>How open the leaves are, 0 shut to 1 swung right back.</summary>
        public float Openness { get; private set; }

        Transform _left, _right;
        float _target;

        static readonly Color Iron = KMath.Hex("#371622"), IronLit = KMath.Hex("#652736"), IronEdge = KMath.Hex("#A4525E"), Rivet = KMath.Hex("#9E505D"),
            Tower = KMath.Hex("#481C2C"), TowerLit = KMath.Hex("#783948"), Beyond = KMath.Hex("#2A2436"), BeyondGlow = KMath.Hex("#7A62A8");

        /// <summary>Builds the gates, shut, with their middle at <paramref name="x"/> on the deck, drawn at <paramref name="order"/>.</summary>
        public static GateBridgeGates Build(Transform parent, float x, int order)
        {
            var go = new GameObject("IronGates");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, 0f, 0f);
            var g = go.AddComponent<GateBridgeGates>();
            g.Draw(order);
            g.Apply();
            return g;
        }

        void Draw(int order)
        {
            float hw = Width * 0.5f;
            // the road beyond, seen once the leaves swing back: dark, a faint violet light far down it (the City of Echoes is Act II)
            MeshKit.MakeRenderer("Beyond", transform, MeshKit.Poly(Rect(-hw, 0f, hw, Height), Beyond), MeshKit.Alpha, order);
            MeshKit.MakeRenderer("BeyondGlow", transform, MeshKit.Disc(new Vector2(0f, 1.1f), 1.4f, BeyondGlow.WithA(0.35f), BeyondGlow.WithA(0f), 24, 1f, 1.3f), MeshKit.Additive, order + 1);

            // the leaves, each on its hinge at the tower's edge
            _left = Leaf("LeafLeft", -hw, 1f, order + 2);
            _right = Leaf("LeafRight", hw, -1f, order + 2);

            // the gate towers and the lintel over the arch
            var stone = new List<(Vector2[], Color)>
            {
                (Rect(-hw - 1.1f, 0f, -hw, Height + 1.2f), Tower),
                (Rect(hw, 0f, hw + 1.1f, Height + 1.2f), Tower),
                (Rect(-hw - 1.1f, Height, hw + 1.1f, Height + 0.9f), Tower),
                (Rect(-hw - 1.25f, Height + 0.9f, hw + 1.25f, Height + 1.25f), TowerLit),
                (Rect(-hw - 1.1f, 0f, -hw - 0.95f, Height + 1.2f), TowerLit),
            };
            for (float y = 0.6f; y < Height; y += 0.6f) { stone.Add((Rect(-hw - 1.1f, y, -hw, y + 0.03f), TowerLit)); stone.Add((Rect(hw, y, hw + 1.1f, y + 0.03f), TowerLit)); }
            // the Order's barred circle over the arch
            stone.Add((Ellipse(new Vector2(0f, Height + 0.45f), 0.34f, 0.34f, 24), IronEdge));
            stone.Add((Ellipse(new Vector2(0f, Height + 0.45f), 0.27f, 0.27f, 24), Iron));
            stone.Add((Rect(-0.3f, Height + 0.42f, 0.3f, Height + 0.48f), IronEdge));
            for (int course = 0; course < 9; course++)
            {
                float y = course * 0.60f, inset = course % 2 == 0 ? 0.30f : 0.74f;
                foreach (float jamb in new[] { -hw - 1.1f, hw })
                    stone.Add((Rect(jamb + inset, y + 0.03f, jamb + inset + 0.025f, y + 0.60f), Iron));
            }
            MeshKit.MakeRenderer("Towers", transform, MeshKit.PolyMulti(SceneryInk.Draw(stone, 0.025f), Vector2.zero, "GateTowers"), MeshKit.Alpha, order + 4);
        }

        Transform Leaf(string name, float hingeX, float dir, int order)
        {
            var hinge = new GameObject(name).transform;
            hinge.SetParent(transform, false);
            hinge.localPosition = new Vector3(hingeX, 0f, 0f);
            float w = Width * 0.5f;
            var parts = new List<(Vector2[], Color)> { (Rect(0f, 0f, w * dir, Height), Iron) };
            parts[0] = (Order(parts[0].Item1), Iron);
            for (float y = 0.5f; y < Height - 0.2f; y += 0.9f) parts.Add((Order(Rect(0f, y, w * dir, y + 0.12f)), IronLit));     // cross bands
            parts.Add((Order(Rect(w * dir - 0.06f * dir, 0f, w * dir, Height)), IronEdge));                                    // the meeting edge
            for (float y = 0.56f; y < Height - 0.2f; y += 0.9f)
                for (float x = 0.15f; x < w - 0.1f; x += 0.3f) parts.Add((Ellipse(new Vector2(x * dir, y + 0.06f), 0.03f, 0.03f, 8), Rivet));
            for (int i = 1; i < 6; i++) parts.Add((Order(Rect(i * w / 6f * dir, 0f, i * w / 6f * dir + 0.025f * dir, Height)), IronLit));    // planks
            MeshKit.MakeRenderer("Iron", hinge, MeshKit.PolyMulti(SceneryInk.Draw(parts, 0.018f), Vector2.zero, name), MeshKit.Alpha, order);
            return hinge;
        }

        /// <summary>A rectangle's corners counter-clockwise whichever way it was spanned.</summary>
        static Vector2[] Order(Vector2[] r)
        {
            float x0 = Mathf.Min(r[0].x, r[1].x), x1 = Mathf.Max(r[0].x, r[1].x), y0 = Mathf.Min(r[0].y, r[2].y), y1 = Mathf.Max(r[0].y, r[2].y);
            return Rect(x0, y0, x1, y1);
        }

        public override void SetState(string state, bool instant)
        {
            _target = state == Open ? 1f : 0f;
            if (instant) { Openness = _target; Apply(); }
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float dt)
        {
            if (dt <= 0f || Openness == _target) return;
            Openness = Mathf.MoveTowards(Openness, _target, dt / OpenSeconds);
            Apply();
        }

        /// <summary>The leaves swing back on their hinges: seen edge-on they narrow toward the towers.</summary>
        void Apply()
        {
            float e = KMath.Smooth01(Openness);
            float sx = Mathf.Lerp(1f, 0.1f, e);
            if (_left != null) _left.localScale = new Vector3(sx, 1f, 1f);
            if (_right != null) _right.localScale = new Vector3(sx, 1f, 1f);
        }
    }
}
