using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The blood of a foe Kage's weapon is driven through and left in (<see cref="FinisherProp"/>), in flat ink shapes: a splatter where it goes in,
    /// a spray of drops thrown away from him with a few back up the shaft, each a splash on the deck where it lands, a thread down the shaft and a
    /// pool that spreads under the foe. The drops dry up in the air, the deck keeps its stain for as long as the weapon stands there. It draws
    /// itself from its own clock (<see cref="Tick"/>) and its own numbers, so a replayed fight is not changed by it.
    /// </summary>
    public sealed class FinisherBlood
    {
        /// <summary>The first picture of it, held through the hit-stop, is already a burst.</summary>
        const float Head = .045f;
        /// <summary>Seconds until nothing of it moves any more.</summary>
        public const float Settled = 2.6f;
        const float Gravity = 15f, BurstLife = .42f, PoolSeconds = 2.2f, PoolRadius = .62f, Flat = .1f;
        const int Drops = 46, Streaks = 15;

        static readonly Color Deep = KMath.Hex("#4d0711"), Body = KMath.Hex("#8f0e1f"), Wet = KMath.Hex("#c81a30");

        struct Drop
        {
            public Vector2 from, speed;
            public float size, lands;
            /// <summary>Metres off the line of the deck its splash lies: nearer to the eye or further.</summary>
            public float depth;
        }

        readonly Drop[] _drops = new Drop[Drops];
        /// <summary>The splatter's arms: angle, length against its reach, and the size of the drop at the end.</summary>
        readonly Vector3[] _arms = new Vector3[Streaks];
        readonly GameObject _root;
        readonly Mesh _air, _deck;
        readonly List<Vector3> _v = new();
        readonly List<Color> _c = new();
        readonly List<int> _t = new();
        readonly float _away, _floor;
        /// <summary>The wound over the deck: everything below is drawn from there.</summary>
        readonly Vector2 _wound;

        /// <summary>Where the weapon went in, and seconds since.</summary>
        public Vector2 Wound => _wound + Vector2.up * _floor;
        public float Age { get; private set; } = Head;
        public bool Shown => _root != null && _root.activeInHierarchy;
        /// <summary>How many drops are in the air, and how many have splashed on the deck.</summary>
        public int Flying { get; private set; }
        public int Splashes => Drops - Flying;
        /// <summary>The drops' mean sideways throw, metres a second, along <c>away</c>.</summary>
        public float Throw { get; }

        internal FinisherBlood(Transform parent, Vector2 wound, float away, int deckOrder, int airOrder, float deck = 0f)
        {
            _floor = deck;
            wound.y -= deck;
            _wound = wound;
            _away = away < 0f ? -1f : 1f;
            var random = new System.Random(20261224);
            float Range(float a, float b) => a + (float)random.NextDouble() * (b - a);
            for (int i = 0; i < Drops; i++)
            {
                // three in four with the blow and up, the rest back along the shaft toward him
                bool back = i % 4 == 3;
                float angle = back ? Range(98f, 150f) : Range(6f, 78f), fast = back ? Range(1.6f, 3.6f) : Range(2.2f, 7.2f);
                Vector2 dir = KMath.Dir(angle);
                var d = new Drop
                {
                    from = wound + new Vector2(Range(-.07f, .07f), Range(-.09f, .09f)),
                    speed = new Vector2(dir.x * _away, dir.y) * fast,
                    size = Range(.016f, .036f) * (i % 9 == 0 ? 1.7f : 1f),
                    depth = Range(-.055f, .035f),
                };
                // when it comes down to the deck
                float vy = d.speed.y, h = Mathf.Max(.02f, d.from.y - d.depth);
                d.lands = (vy + Mathf.Sqrt(vy * vy + 2f * Gravity * h)) / Gravity;
                Throw += d.speed.x * _away / Drops;
                _drops[i] = d;
            }
            // most of its arms go up and away from him, no two alike
            for (int i = 0; i < Streaks; i++)
            {
                float angle = i < 10 ? Range(-12f, 96f) : Range(96f, 348f);
                _arms[i] = new Vector3(_away > 0f ? angle : 180f - angle, i < 10 ? Range(.55f, 1.3f) : Range(.3f, .62f), Range(.02f, .05f));
            }

            _root = new GameObject("FinisherBlood");
            _root.transform.SetParent(parent, false);
            _root.transform.position = new Vector3(0f, deck, 0f);
            _deck = new Mesh { name = "BloodDeck" };
            _air = new Mesh { name = "BloodAir" };
            MeshKit.MakeRenderer("BloodDeck", _root.transform, _deck, MeshKit.Alpha, deckOrder);
            MeshKit.MakeRenderer("BloodAir", _root.transform, _air, MeshKit.Alpha, airOrder);
            Build();
        }

        /// <summary><paramref name="dt"/> seconds of the foe's own time later: it stands still through a hit-stop and slows with the fight.</summary>
        internal void Tick(float dt)
        {
            if (dt <= 0f || _root == null || Age >= Settled) return;
            Age += dt;
            Build();
        }

        void Build()
        {
            // ---- in the air ----
            _v.Clear(); _c.Clear(); _t.Clear();
            Burst();
            Thread();
            Flying = 0;
            foreach (var d in _drops)
            {
                if (Age >= d.lands) continue;
                Flying++;
                Vector2 at = d.from + d.speed * Age + Vector2.down * (.5f * Gravity * Age * Age);
                Vector2 v = d.speed + Vector2.down * (Gravity * Age);
                Tear(at, v, d.size * 1.3f, Deep);
                Tear(at, v, d.size, Body);
            }
            Fill(_air);

            // ---- on the deck ----
            _v.Clear(); _c.Clear(); _t.Clear();
            float grown = KMath.Apply(Ease.OutCubic, Mathf.Clamp01((Age - .18f) / PoolSeconds)), r = PoolRadius * grown;
            if (r > .01f)
            {
                Vector2 middle = new(_wound.x + _away * .08f, -.012f);
                Pool(middle, r * 1.07f, Deep);
                Pool(middle, r, Body);
                Pool(middle + new Vector2(-_away * r * .2f, .008f), r * .42f, Wet);
            }
            foreach (var d in _drops)
            {
                if (Age < d.lands) continue;
                float spread = KMath.Apply(Ease.OutExpo, Mathf.Clamp01((Age - d.lands) / .1f));
                Vector2 at = new(d.from.x + d.speed.x * d.lands, d.depth);
                // smeared the way it was going
                float width = d.size * (1.5f + Mathf.Abs(d.speed.x) * .28f) * spread;
                Oval(at, width * 1.25f, d.size * .62f * spread, Deep);
                Oval(at, width, d.size * .45f * spread, Body);
            }
            Fill(_deck);
        }

        /// <summary>The splatter at the wound: out in a tenth of a second, thrown the way the drops go, and gone into them.</summary>
        void Burst()
        {
            float u = Age / BurstLife;
            if (u >= 1f) return;
            float reach = .52f * KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u / .35f)), left = 1f - KMath.Apply(Ease.InQuad, u);
            Vector2 middle = _wound + new Vector2(_away * .1f, .05f) * (1f + u);
            Splat(middle, reach * left * 1.13f, Deep);
            Splat(middle, reach * left, Body);
            Oval(middle, reach * left * .2f, reach * left * .16f, Wet);
        }

        void Splat(Vector2 middle, float reach, Color c)
        {
            Oval(middle, reach * .36f, reach * .3f, c);
            float fat = c == Deep ? .008f : 0f;
            foreach (var arm in _arms)
            {
                Vector2 dir = KMath.Dir(arm.x), off = new(-dir.y, dir.x), end = middle + dir * (reach * arm.y);
                float foot = reach * .13f, neck = arm.z * .4f + fat, head = Mathf.Min(arm.z, reach * .2f) + fat;
                int first = _v.Count;
                // wide at the body, thin at the neck, a round drop at the end
                Add(middle - off * foot, c); Add(middle + off * foot, c); Add(end + off * neck, c); Add(end - off * neck, c);
                Face(first, first + 1, first + 2); Face(first, first + 2, first + 3);
                Oval(end, head, head, c);
            }
        }

        /// <summary>It runs from the wound down to the deck, a thread that thins out again once the pool is there.</summary>
        void Thread()
        {
            float down = KMath.Apply(Ease.InQuad, Mathf.Clamp01((Age - .08f) / .4f)), thin = 1f - Mathf.Clamp01((Age - 1.5f) / 1f);
            if (down <= 0f || thin <= 0f) return;
            float end = Mathf.Lerp(_wound.y, 0f, down);
            for (int side = -1; side <= 1; side++)
            {
                float x = _wound.x + side * .035f, w = (side == 0 ? .017f : .009f) * thin, to = side == 0 ? end : Mathf.Lerp(_wound.y, end, side < 0 ? .72f : .5f);
                int first = _v.Count;
                Add(new Vector2(x - w, _wound.y), Body); Add(new Vector2(x + w, _wound.y), Body);
                Add(new Vector2(x + w * .8f, to), Body); Add(new Vector2(x - w * .8f, to), Body);
                Face(first, first + 1, first + 2); Face(first, first + 2, first + 3);
                Oval(new Vector2(x, to), w * 1.5f, w * 2f, Body);
            }
        }

        /// <summary>A drop in flight: round at the head, drawn out to a point behind it the faster it goes.</summary>
        void Tear(Vector2 at, Vector2 v, float size, Color c)
        {
            Vector2 on = v.sqrMagnitude > 1e-4f ? v.normalized : Vector2.down, off = new(-on.y, on.x);
            float tail = size * Mathf.Min(1.5f + v.magnitude * .28f, 3.4f);
            int first = _v.Count;
            Add(at - on * tail, c);
            for (int i = 0; i <= 6; i++)
            {
                float a = (i * 30f - 90f) * Mathf.Deg2Rad;
                Add(at + (on * Mathf.Cos(a) + off * Mathf.Sin(a)) * size, c);
            }
            for (int i = 1; i <= 6; i++) Face(first, first + i, first + i + 1);
        }

        /// <summary>The pool: flat on the deck, its edge uneven.</summary>
        void Pool(Vector2 middle, float r, Color c)
        {
            const int n = 28;
            int first = _v.Count;
            Add(middle, c);
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n, edge = 1f + .1f * Mathf.Sin(a * 3f + .7f) + .06f * Mathf.Sin(a * 7f);
                Add(middle + new Vector2(Mathf.Cos(a) * r * edge, Mathf.Sin(a) * r * Flat * edge), c);
            }
            for (int i = 0; i < n; i++) Face(first, first + 1 + i, first + 1 + (i + 1) % n);
        }

        void Oval(Vector2 middle, float rx, float ry, Color c)
        {
            const int n = 10;
            int first = _v.Count;
            Add(middle, c);
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                Add(middle + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry), c);
            }
            for (int i = 0; i < n; i++) Face(first, first + 1 + i, first + 1 + (i + 1) % n);
        }

        void Add(Vector2 p, Color c)
        {
            _v.Add(p);
            _c.Add(MeshKit.L(c));
        }

        void Face(int a, int b, int c)
        {
            _t.Add(a); _t.Add(b); _t.Add(c);
        }

        void Fill(Mesh mesh)
        {
            mesh.Clear();
            mesh.SetVertices(_v);
            mesh.SetColors(_c);
            mesh.SetTriangles(_t, 0);
            mesh.RecalculateBounds();
        }

        internal void Remove()
        {
            if (_root == null) return;
            MeshKit.DestroySafe(_air);
            MeshKit.DestroySafe(_deck);
            _root.SetActive(false);
            MeshKit.DestroySafe(_root);
        }
    }
}
