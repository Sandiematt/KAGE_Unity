using System.Collections.Generic;
using UnityEngine;
using Kage.Rules;

namespace Kage
{
    /// <summary>
    /// The road of a stretch, built in code (SAN-89): the floor Kage walks (a ground collider the length of the road and two walls
    /// that follow the fight's bounds, <see cref="StageBounds"/>), and for the screen the background of the stage's screenplay location
    /// (<see cref="LocationBackdrop"/>, SAN-138; the neutral fallback for a road with none, like the dev road) and a gate at each encounter
    /// that is shut while its encounter is on. Everything is meshes and colliders made in code; no imported art. <see cref="BuildPhysics"/>
    /// alone is the headless harness's floor.
    /// </summary>
    public sealed class StretchRoad
    {
        /// <summary>The wall's inner face stands this far past the bound: the push collider's half width, as in the dev arena (7.6 to 7.9 m).</summary>
        public const float WallGap = 0.3f;

        public readonly Transform Root;
        public readonly StretchData Data;
        readonly StageBounds _bounds;
        Transform _wallL, _wallR;
        readonly List<GameObject> _barriers = new();
        readonly List<GameObject> _beams = new();
        readonly List<ClueProp> _clues = new();

        /// <summary>The road's clue props (SAN-143), in road order: none on the headless floor (<see cref="BuildPhysics"/>).</summary>
        public IReadOnlyList<ClueProp> Clues => _clues;

        StretchRoad(Transform root, StretchData data, StageBounds bounds)
        {
            Root = root;
            Data = data;
            _bounds = bounds;
        }

        /// <summary>The floor only: ground along the road and the two walls at the fight's bounds. Follows <paramref name="bounds"/> as it changes.</summary>
        public static StretchRoad BuildPhysics(Transform parent, StretchData data, StageBounds bounds)
        {
            var root = new GameObject("Road").transform;
            root.SetParent(parent, false);
            var r = new StretchRoad(root, data, bounds);
            r.MakePhysics();
            return r;
        }

        /// <summary>The floor and everything on screen: the road for the dev arena and the campaign. <paramref name="cam"/> carries the parallax layers.</summary>
        public static StretchRoad Build(Transform parent, StretchData data, StageBounds bounds, CameraRig cam)
        {
            var r = BuildPhysics(parent, data, bounds);
            r.MakeScenery(cam);
            return r;
        }

        void MakeSolid(string name, Transform parent, Vector2 size, Vector2 offset)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.layer = KageGame.LayerGround;
            var b = go.AddComponent<BoxCollider2D>();
            b.size = size;
            b.offset = offset;
        }

        void MakePhysics()
        {
            float len = (float)Data.Length;
            var ground = new GameObject("Ground");
            ground.transform.SetParent(Root, false);
            ground.transform.localPosition = new Vector3(len * 0.5f, 0f, 0f);
            ground.layer = KageGame.LayerGround;
            var gb = ground.AddComponent<BoxCollider2D>();
            gb.size = new Vector2(len + 40f, 4f);
            gb.offset = new Vector2(0f, -2f);
            _wallL = Wall("WallL");
            _wallR = Wall("WallR");
            PlaceWalls();
            _bounds.Changed += PlaceWalls;
        }

        Transform Wall(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(Root, false);
            go.layer = KageGame.LayerGround;
            var b = go.AddComponent<BoxCollider2D>();
            b.size = new Vector2(2f, 30f);
            b.offset = new Vector2(0f, 12f);
            return go.transform;
        }

        void PlaceWalls()
        {
            if (_wallL == null || _wallR == null) return;
            _wallL.position = new Vector3(_bounds.Left - WallGap - 1f, 0f, 0f);
            _wallR.position = new Vector3(_bounds.Right + WallGap + 1f, 0f, 0f);
        }

        /// <summary>Removes the road's hooks (the walls stop following the bounds). The objects go with the road's parent.</summary>
        public void Dispose()
        {
            _bounds.Changed -= PlaceWalls;
        }

        // ---------------- gates ----------------

        /// <summary>Whether the gate of encounter <paramref name="i"/> is drawn shut. Bind it to <see cref="StretchSession.GateChanged"/>.</summary>
        public void SetGate(int i, bool closed)
        {
            if (i < 0 || i >= _barriers.Count) return;
            _barriers[i].SetActive(closed);
            _beams[i].SetActive(closed);
        }

        /// <summary>The gate is drawn from the session: shut while its encounter is on.</summary>
        public void Bind(StretchSession session)
        {
            session.GateChanged += SetGate;
            for (int i = 0; i < _barriers.Count; i++) SetGate(i, session.State == StretchState.Encounter && session.EncounterNumber == i + 1);
        }

        // ---------------- scenery ----------------

        void MakeScenery(CameraRig cam)
        {
            float len = (float)Data.Length;
            var scenery = new GameObject("Scenery").transform;
            scenery.SetParent(Root, false);

            // the location's background (SAN-138): one builder for roads and arenas, over the road's whole length
            Location? location = Screenplay.TryLocationOf(Data.Id, out var l) ? l : (Location?)null;
            LocationBackdrop.Build(scenery, cam, location, 0f, len);

            var floor = Group(scenery, "Gates");

            // gates: two posts and a shut barrier of red light, one for each encounter
            for (int i = 0; i < Data.Encounters.Length; i++)
            {
                var g = Group(floor, "Gate" + (i + 1));
                g.position = new Vector3((float)Data.Encounters[i].Gate + 0.45f, 0f, 0f);
                Poly(g, "PostNear", Post(-0.28f, 0f, 0.16f, 3.3f), KMath.Hex("#0C0507"), -1050);
                Poly(g, "PostFar", Post(0.28f, 0f, 0.16f, 3.3f), KMath.Hex("#0C0507"), -1050);
                Poly(g, "Lintel", new[] { new Vector2(-0.5f, 3.1f), new Vector2(0.5f, 3.1f), new Vector2(0.56f, 3.3f), new Vector2(-0.56f, 3.3f) }, KMath.Hex("#0C0507"), -1050);
                var barrier = new GameObject("Barrier");
                barrier.transform.SetParent(g, false);
                barrier.transform.localPosition = new Vector3(0f, 1.6f, 0f);
                MeshKit.MakeRenderer("Light", barrier.transform, MeshKit.Quad(0.5f, 3.2f, KMath.Hex("#E2603A").WithA(0.28f)), MeshKit.SoftAdditive, -1000);
                MeshKit.MakeRenderer("Core", barrier.transform, MeshKit.Quad(0.07f, 3.1f, KMath.Hex("#FF8A66").WithA(0.9f)), MeshKit.Additive, -999);
                var beam = new GameObject("Beams");
                beam.transform.SetParent(g, false);
                for (int b = 0; b < 3; b++)
                    MeshKit.MakeRenderer("Beam", beam.transform, MeshKit.Quad(0.62f, 0.05f, KMath.Hex("#D5444B").WithA(0.85f)), MeshKit.Additive, -998).transform.localPosition = new Vector3(0f, 0.6f + b * 1.0f, 0f);
                _barriers.Add(barrier);
                _beams.Add(beam);
                barrier.SetActive(false);
                beam.SetActive(false);
            }

            // the road's clues lie where the stage table puts them, each with a small glow (SAN-143)
            var props = Group(scenery, "Clues");
            foreach (var c in Data.Clues) _clues.Add(ClueProp.Build(props, c));
        }

        // ---------------- little shapes ----------------

        static Transform Group(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static MeshRenderer Poly(Transform parent, string name, IList<Vector2> pts, Color c, int order) =>
            MeshKit.MakeRenderer(name, parent, MeshKit.Poly(pts, c, name), MeshKit.Alpha, order);

        static Vector2[] Post(float cx, float y, float halfW, float h) =>
            new[] { new Vector2(cx - halfW, y), new Vector2(cx + halfW, y), new Vector2(cx + halfW, y + h), new Vector2(cx - halfW, y + h) };

    }
}
