using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The wind of Raikon's fight made visible (the owner, 2026-12-29: "raikon wind physics feels like a loop, make it flowyyy"): thin ribbons of air and torn leaves, all carried by the one wind
    /// of the stage (<see cref="StageWind"/>) and by nothing else. None of them has a path or a lifetime of its own. A ribbon is where its head has been: it bows where the eddies bow, winds itself
    /// into a curl when a gust catches it, and leaves by the far side; only when the last of it is out of sight does it come in again on the near side, at another height and after a wait of its
    /// own. A leaf falls, slides along the wet deck in a lull and is picked up by the next gust. More of both, and harder driven, each phase.
    /// <para>Steps of a sixtieth, so it is the same on every screen. Its own random numbers, one mesh, nothing made after the start. Behind the fighters and the rain, in front of the parapet, and thin: nothing of the fight
    /// can be taken for it. Nothing headless.</para>
    /// </summary>
    [DefaultExecutionOrder(262)]
    public sealed class StormGusts : MonoBehaviour
    {
        /// <summary>Over the backdrop's floor and parapet (-1150), under the aura's glow on the floor (<see cref="RaikonAura.FloorOrder"/>) and the rain.</summary>
        public const int Order = -1103;

        const int MostRibbons = 9, MostLeaves = 34, Trail = 52;
        const float Step = 1f / 60f, Deck = 0.05f;
        static readonly int[] RibbonsOf = { 2, 4, 7, 9 }, LeavesOf = { 7, 14, 24, 34 };
        static readonly Color Air = new(1f, 0.8f, 0.78f, 1f), Ink = new(0.13f, 0.04f, 0.09f, 1f);
        static readonly Color[] LeafOf = { new(0.78f, 0.12f, 0.16f, 1f), new(0.5f, 0.06f, 0.13f, 1f), new(0.93f, 0.3f, 0.22f, 1f), new(0.16f, 0.07f, 0.12f, 1f) };

        sealed class Gale
        {
            public readonly Vector2[] at = new Vector2[Trail];
            public int first, count;        // the ring's newest place, and how many it has
            public float wait, speed, width, curl, turned, round, ease;
            public bool blowing;
        }

        struct Leaf { public Vector2 at, v; public float angle, spin, flip, size, weight; public int colour; public bool live; }

        Fighter _f;
        int _phase;
        uint _seed = 2463534242;
        float _owed;
        bool _begun;
        Ribbon _air;
        readonly Gale[] _gales = new Gale[MostRibbons];
        readonly Leaf[] _leaves = new Leaf[MostLeaves];

        public static StormGusts Attach(Fighter f, int phase)
        {
            if (f == null) return null;
            var g = f.GetComponent<StormGusts>();
            if (g == null) g = f.gameObject.AddComponent<StormGusts>();
            g._f = f;
            g._phase = Mathf.Clamp(phase, 0, 3);
            return g;
        }

        float Rand(float lo, float hi)
        {
            _seed ^= _seed << 13; _seed ^= _seed >> 17; _seed ^= _seed << 5;
            return Mathf.Lerp(lo, hi, (_seed & 0xFFFFFF) / (float)0x1000000);
        }

        void LateUpdate() => Draw(Time.deltaTime);

        void Draw(float dt)
        {
            var v = Vfx.I;
            if (v == null || _f == null) return;
            using var voice = Vfx.As(_f);
            if (_air == null || _air.renderer == null)
            {
                if (_air != null && _air.mesh != null) MeshKit.DestroySafe(_air.mesh);
                _air = new Ribbon("StormGusts", v.transform, MeshKit.Alpha, Order);
            }
            var view = Vfx.ViewRect(Vfx.ViewCam(_f));
            if (!_begun) Begin(view);
            _owed = Mathf.Min(_owed + dt, 0.1f);
            for (; _owed >= Step; _owed -= Step)
            {
                for (int i = 0; i < MostRibbons; i++) Blow(_gales[i], view, i < RibbonsOf[_phase]);
                for (int i = 0; i < MostLeaves; i++) Carry(ref _leaves[i], view, i < LeavesOf[_phase]);
            }
            _air.Begin();
            foreach (var g in _gales) Show(g);
            foreach (var l in _leaves) if (l.live) Show(l);
            _air.End();
        }

        void Begin(Rect view)
        {
            _begun = true;
            for (int i = 0; i < MostRibbons; i++) _gales[i] = new Gale { wait = Rand(0.2f, 3f) };
            for (int i = 0; i < MostLeaves; i++) Enter(ref _leaves[i], view, true);
        }

        // ------------------------------------------------------------------------------------------------ the ribbons
        void Blow(Gale g, Rect view, bool wanted)
        {
            if (!g.blowing)
            {
                if (!wanted || (g.wait -= Step) > 0f) return;
                // in on the near side, sooner in a gust than in a lull
                float near = view.xMin - 0.4f;
                if (Rand(0f, 1f) > 0.04f + 0.1f * StageWind.Gust(near)) return;
                g.blowing = true;
                (g.first, g.count, g.curl, g.turned, g.ease) = (0, 1, 0f, 0f, 0f);
                g.at[0] = new Vector2(near, Rand(0.35f, Mathf.Max(1.2f, view.height * 0.72f)));
                g.speed = Rand(0.75f, 1.25f);
                g.width = Rand(0.009f, 0.017f);
                return;
            }
            Vector2 head = g.at[g.first], air = StageWind.At(head) * g.speed;
            air.x = Mathf.Max(air.x, 0.7f);                                 // it may dawdle in an eddy, but it never waits there
            // a curl: it goes round once while the wind carries it on. Only from a gust, and not twice running
            if (g.curl == 0f)
            {
                g.turned += Step;
                if (g.turned > 0.5f && Rand(0f, 1f) < 0.022f * StageWind.Gust(head.x)) (g.curl, g.turned, g.round) = (Rand(0f, 1f) < 0.7f ? 1f : -1f, 0f, Rand(0.16f, 0.3f));
            }
            else
            {
                const float round = Mathf.PI * 2f;
                float full = air.magnitude;
                g.turned += Step * full / (g.round * (1.25f - 0.5f * g.turned / round));        // it draws in as it goes round
                if (g.turned >= round) (g.curl, g.turned) = (0f, 0f);
                else
                {
                    float turn = g.curl * Mathf.SmoothStep(0f, 1f, g.turned / round) * round;
                    (float sin, float cos) = (Mathf.Sin(turn), Mathf.Cos(turn));
                    // carried on all the while, so it is a loop in the ribbon and never a ring
                    air = new Vector2(air.x * cos - air.y * sin, air.x * sin + air.y * cos) * 0.85f + air * 0.42f;
                }
            }
            Vector2 to = head + air * Step;
            if (to.y < Deck + 0.06f) to.y = Mathf.Lerp(to.y, Deck + 0.06f, 0.5f);       // it runs along the deck, not through it
            g.ease = Mathf.MoveTowards(g.ease, wanted ? 1f : 0f, Step * 1.5f);
            g.first = (g.first + Trail - 1) % Trail;
            g.at[g.first] = to;
            g.count = Mathf.Min(g.count + 1, Trail);
            // gone once all of it is past the far side, or the camera has left it behind
            Vector2 tail = g.at[(g.first + g.count - 1) % Trail];
            if (tail.x > view.xMax + 0.3f && to.x > view.xMax + 0.3f || to.x < view.xMin - 3f || g.ease <= 0f && !wanted)
                (g.blowing, g.wait) = (false, Rand(0.2f, 2.8f) * (1.6f - StageWind.Level));
        }

        void Show(Gale g)
        {
            if (!g.blowing || g.count < 4) return;
            float strong = g.ease * Mathf.Lerp(0.3f, 0.62f, StageWind.Gust(g.at[g.first].x));
            for (int layer = 0; layer < 2; layer++)
            {
                _air.Break();
                Vector2 from = default;
                for (int i = 0; i < g.count; i++)
                {
                    Vector2 p = g.at[(g.first + i) % Trail], next = g.at[(g.first + Mathf.Min(i + 1, g.count - 1)) % Trail];
                    Vector2 way = i + 1 < g.count ? p - next : from - p;
                    from = p;
                    way = way.sqrMagnitude > 1e-9f ? way.normalized : Vector2.right;
                    float u = i / (float)(g.count - 1), body = Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.62f));       // a brush stroke: full near its head, drawn out behind
                    Vector2 side = new Vector2(-way.y, way.x) * (body * g.width * (layer == 0 ? 1.9f : 1f));
                    Color c = (layer == 0 ? Ink : Air).WithA(strong * (layer == 0 ? 0.5f : 1f));
                    _air.Add(p + side, p - side, c, c);
                }
            }
        }

        // ------------------------------------------------------------------------------------------------ the leaves
        void Enter(ref Leaf l, Rect view, bool anywhere)
        {
            l = new Leaf
            {
                live = true, at = new Vector2(anywhere ? Rand(view.xMin, view.xMax) : view.xMin - Rand(0.2f, 1.6f), Rand(0.3f, Mathf.Max(1.5f, view.height * 0.95f))),
                angle = Rand(0f, 6.28f), flip = Rand(0f, 6.28f), size = Rand(0.03f, 0.055f), weight = Rand(0.45f, 0.95f), colour = (int)Rand(0f, LeafOf.Length - 0.01f),
            };
            l.v = StageWind.At(l.at) * 0.6f;
        }

        void Carry(ref Leaf l, Rect view, bool wanted)
        {
            if (!l.live) { if (wanted) Enter(ref l, view, false); return; }
            Vector2 air = StageWind.At(l.at), past = air - l.v;
            bool down = l.at.y <= Deck + 0.001f;
            // the air takes a leaf with it, a flat one more than one edge on; the rest is its weight
            float flat = 0.35f + 0.65f * Mathf.Abs(Mathf.Cos(l.flip));
            l.v += past * (Step * 3.4f * flat);
            l.v.y -= l.weight * 2.4f * Step;
            if (down)
            {
                l.v.x *= 1f - 2.6f * Step;                                              // wet stone holds it
                float gust = StageWind.Gust(l.at.x);
                if (gust > 0.62f && Rand(0f, 1f) < 0.05f * StageWind.Level + 0.008f) l.v.y = Rand(0.5f, 1.5f) * (0.5f + StageWind.Level);       // until a gust has it
                else if (l.v.y < 0f) l.v.y = 0f;
            }
            l.at += l.v * Step;
            if (l.at.y < Deck) l.at.y = Deck;
            float loose = down ? 0.15f : 1f;
            l.spin = Mathf.Lerp(l.spin, (past.x * 0.9f - past.y * 1.6f) * loose, 2.5f * Step);       // it tumbles by the air that slips past it
            l.angle += l.spin * Step;
            l.flip += (1.2f + 1.1f * past.magnitude) * loose * Step;
            if (l.at.x > view.xMax + 0.5f || l.at.x < view.xMin - 3f)
            {
                l.live = false;
                if (wanted) Enter(ref l, view, false);
            }
        }

        void Show(in Leaf l)
        {
            Vector2 along = new Vector2(Mathf.Cos(l.angle), Mathf.Sin(l.angle)) * l.size, side = new Vector2(-along.y, along.x) * 0.52f;
            float turn = Mathf.Cos(l.flip);
            side *= Mathf.Abs(turn) < 0.12f ? 0.12f * Mathf.Sign(turn == 0f ? 1f : turn) : turn;
            Color face = LeafOf[l.colour], back = Color.Lerp(face, Ink, 0.5f);
            Vector2 tip = l.at + along, stem = l.at - along * 1.1f, a = l.at + side, b = l.at - side;
            _air.AddTriangle(stem, a, tip, face, face, face);
            _air.AddTriangle(stem, tip, b, back, back, back);
        }

        void OnDestroy()
        {
            if (_air == null) return;
            if (_air.renderer != null) MeshKit.DestroySafe(_air.renderer.gameObject);
            MeshKit.DestroySafe(_air.mesh);
        }
    }
}
