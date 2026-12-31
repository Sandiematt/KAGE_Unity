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

            // the location's background (SAN-138): one builder for roads and arenas, over the road's whole length.
            Location? location = Screenplay.TryLocationOf(Data.Id, out var l) ? l : (Location?)null;
            StageBackdrop.Build(scenery, cam, Data.Id, location, 0f, len);

            var floor = Group(scenery, "Gates");

            // gates: two posts and a shut barrier of red light, one for each encounter
            for (int i = 0; i < Data.Encounters.Length; i++)
            {
                var g = Group(floor, "Gate" + (i + 1));
                g.position = new Vector3((float)Data.Encounters[i].Gate + 0.45f, 0f, 0f);
                DrawGateFrame(g);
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

            // the ledges and climbs of the arenas (SAN-315): plain boards and chains, until SAN-341 draws them in their place
            for (int i = 0; i < Data.Encounters.Length; i++)
                if (Data.Encounters[i].Arena is { Empty: false } arena) DrawArena(Group(scenery, "Arena" + (i + 1)), arena);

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

        /// <summary>A look to try an arena by, no more: each ledge a beam on two posts, each climb a hanging chain. The colliders are <see cref="ArenaFloors"/>'s.</summary>
        static void DrawArena(Transform parent, StretchArena arena)
        {
            Color wood = KMath.Hex("#604F58"), top = KMath.Hex("#877577"), post = KMath.Hex("#3B333B"), iron = KMath.Hex("#8C8A96");
            foreach (var l in arena.Ledges)
            {
                float a = (float)l.From, b = (float)l.To, y = (float)l.Top;
                var posts = new List<(Vector2[], Color)>();
                foreach (float x in new[] { a + 0.18f, b - 0.18f }) posts.Add((Silhouettes.Rect(x - 0.08f, 0f, x + 0.08f, y - 0.1f), post));
                MeshKit.MakeRenderer("Posts " + l.Id, parent, MeshKit.PolyMulti(SceneryInk.Draw(posts, 0.018f), Vector2.zero, "Posts"), MeshKit.Alpha, -1060);
                var beam = new List<(Vector2[], Color)> { (Silhouettes.Rect(a, y - 0.26f, b, y + 0.02f), wood), (Silhouettes.Rect(a, y - 0.05f, b, y + 0.05f), top) };
                MeshKit.MakeRenderer("Ledge " + l.Id, parent, MeshKit.PolyMulti(SceneryInk.Draw(beam, 0.018f), Vector2.zero, "Ledge"), MeshKit.Alpha, -940);
            }
            foreach (var c in arena.Climbs)
            {
                float x = (float)c.X, foot = (float)c.Foot, head = (float)c.Onto.Top;
                var links = new List<(Vector2[], Color)>();
                bool flat = false;
                for (float y = foot + 0.1f; y < head; y += 0.13f, flat = !flat)
                {
                    float half = flat ? 0.022f : 0.05f;
                    links.Add((Silhouettes.Rect(x - half, y, x + half, Mathf.Min(head, y + 0.16f)), iron));
                }
                if (links.Count > 0) MeshKit.MakeRenderer("Climb " + c.Look, parent, MeshKit.PolyMulti(SceneryInk.Draw(links, 0.012f), Vector2.zero, "Climb"), MeshKit.Alpha, -930);
            }
        }

        static void DrawGateFrame(Transform parent)
        {
            Color wood = KMath.Hex("#604F58"), endGrain = KMath.Hex("#877577"), iron = KMath.Hex("#403F4A");
            var frame = new List<(Vector2[], Color)>();
            foreach (float x in new[] { -0.32f, 0.32f })
            {
                frame.Add((Silhouettes.Rect(x - 0.075f, 0.10f, x + 0.075f, 3.22f), wood));
                frame.Add((Silhouettes.Rect(x - 0.07f, 0.12f, x - 0.041f, 3.22f), endGrain));
                frame.Add((Silhouettes.Rect(x - 0.14f, 0f, x + 0.14f, 0.22f), iron));
                foreach (float y in new[] { 0.76f, 2.75f, 3.01f })
                    frame.Add((Silhouettes.Rect(x - 0.09f, y, x + 0.09f, y + 0.055f), iron));
            }
            frame.Add((Silhouettes.Rect(-0.48f, 2.89f, 0.48f, 2.99f), wood));
            frame.Add((new Vector2[] { new(-0.61f, 3.3f), new(0f, 3.26f), new(0.61f, 3.3f),
                new(0.52f, 3.15f), new(-0.52f, 3.15f) }, endGrain));
            MeshKit.MakeRenderer("Gate frame", parent, MeshKit.PolyMulti(SceneryInk.Draw(frame, 0.018f),
                Vector2.zero, "Gate frame"), MeshKit.Alpha, -1050);
        }

    }
}
