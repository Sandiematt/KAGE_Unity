using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The coast Storm Sovereign is fought on (docs/weapon-moves/ryujin.md), from its first landed blow to its last: a great gate that stands in the surf, cliffs to either side of it, a flat black sea and
    /// a ceiling of cloud. Until the fork has caught the foe it is dark and dry, in five or six values of one violet black. Then the sky goes off behind the clouds, white and violet, every edge that looks
    /// up is lit for a moment, and it rains. Before the last blow the clouds draw apart over the place, straight up, and the light of what is above them stands in the gap.
    /// The dragon that looks out of it is not the scene's but the art's own (Vfx.RyujinArtDragon.cs). Flat shapes, each made once; only the rain and the far bolts are drawn anew.
    /// </summary>
    public sealed class StormSovereignScene : ArtScene
    {
        public override string WeaponId => "ryujin";
        protected override float OpenSeconds => .4f;
        protected override float CloseSeconds => _kill ? 1.5f : .9f;

        static readonly Color Top = KMath.Hex("#06040c"), High = KMath.Hex("#0e0a1b"), Mid = KMath.Hex("#1a132c"), Low = KMath.Hex("#2b2143"), Sea = KMath.Hex("#0d0a18"), SeaFar = KMath.Hex("#1c1530"),
            Cloud = KMath.Hex("#120d20"), CloudNear = KMath.Hex("#0a0713"), Rock = KMath.Hex("#0c0916"), Gate = KMath.Hex("#090610"), Edge = KMath.Hex("#3a2e57"), Violet = KMath.Hex("#8f35ea"),
            Lilac = KMath.Hex("#d3a4ff"), White = KMath.Hex("#f6efff");
        /// <summary>The gate: half the way between its posts, its height, and how much of the camera's way it goes along with.</summary>
        const float GateHalf = 2.5f, GateHigh = 4.35f, GateFollow = .6f, Horizon = .62f, SkyFollow = .95f;

        readonly List<Mesh> _made = new();
        StormSovereignArt _art;
        Transform _sky, _skyLit, _rift, _farCloud, _left, _right, _leftLit, _rightLit, _sea, _seaLit, _cliffs, _cliffsLit, _gateAt, _gate, _gateLit, _close, _ground, _wet;
        Ribbon _rain, _bolts;
        float _clock, _flash, _since = 9f, _parted, _closing, _wetness;
        int _seen;
        bool _kill;

        // =========================================================================================== built once
        protected override void Build()
        {
            _art = Kage.Art as StormSovereignArt;
            var sky = Layer("Sky", SkyFollow, .95f);
            _sky = Under(sky, "Air");
            _skyLit = Under(sky, "Air, lit");
            _rift = Under(sky, "Rift");
            _farCloud = Under(sky, "Far cloud");
            var ceiling = Layer("Ceiling", .88f, .8f);
            _left = Under(ceiling, "Left");
            _leftLit = Under(_left, "Lit");
            _right = Under(ceiling, "Right");
            _rightLit = Under(_right, "Lit");
            var water = Layer("Sea", .82f, .4f);
            _sea = Under(water, "Water");
            _seaLit = Under(water, "Water, lit");
            var cliffs = Layer("Cliffs", .74f, .3f);
            _cliffs = Under(cliffs, "Rock");
            _cliffsLit = Under(cliffs, "Rock, lit");
            _gateAt = Under(Layer("Gate", GateFollow, .2f), "Gate");
            _gate = Under(_gateAt, "Wood");
            _gateLit = Under(_gateAt, "Wood, lit");
            _close = Under(Layer("Close", .2f), "Rocks");
            var deck = Layer("Ground", 0f);
            _ground = Under(deck, "Shelf");
            _wet = Under(deck, "Shelf, wet");

            Air();
            Ceiling();
            Water();
            Cliffs();
            TheGate();
            Rocks();
            Shelf();
            _bolts = new Ribbon("Far bolts", ceiling, MeshKit.Alpha, -968);
            _rain = new Ribbon("Rain", Layer("Rain", .5f, .5f), MeshKit.Alpha, -908);
            _made.Add(_bolts.mesh);
            _made.Add(_rain.mesh);
            Root.gameObject.AddComponent<Meshes>().made = _made;
        }

        // The meshes are made for this one art, and go with it.
        sealed class Meshes : MonoBehaviour
        {
            public List<Mesh> made;
            void OnDestroy() { if (made != null) foreach (var m in made) if (m != null) MeshKit.DestroySafe(m); }
        }

        static Transform Under(Transform layer, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(layer, false);
            return t;
        }

        Ribbon Drawn(string name, Transform under, int order)
        {
            var rib = new Ribbon(name, under, MeshKit.Alpha, order);
            _made.Add(rib.mesh);
            rib.Begin();
            return rib;
        }

        static float H(int i, float seed) => Vfx.Hash(i, seed);
        static Vector2 At(float x, float y) => new(x, y);

        // Black above, and a low strip of violet grey over the sea, so that black figures stand against it.
        void Air()
        {
            var rib = Drawn("Air", _sky, Back);
            foreach (var (y, c) in new[] { (-6f, Low), (.3f, Low), (1.5f, KMath.Hex("#251c3c")), (2.8f, Mid), (4.4f, High), (7f, Top), (14f, Top) }) rib.Add(At(-24f, y), At(24f, y), c, c);
            rib.End();
            // the same air as the lightning has it: from above, through the cloud
            var lit = Drawn("Air, lit", _skyLit, Back + 1);
            foreach (var (y, c) in new[] { (-6f, KMath.Hex("#7d5cb8")), (.5f, KMath.Hex("#8f6ccc")), (2.4f, KMath.Hex("#a886e6")), (4.6f, KMath.Hex("#cdb2fa")), (7.5f, KMath.Hex("#8a55d8")), (14f, KMath.Hex("#4a1590")) }) lit.Add(At(-24f, y), At(24f, y), c, c);
            lit.End();
            // what is over the clouds: straight sides, three panes one in the other
            var rift = Drawn("Rift", _rift, Back + 2);
            foreach (var (half, c) in new[] { (2.3f, KMath.Hex("#3a1c70")), (1.55f, KMath.Hex("#7440c4")), (.75f, KMath.Hex("#cfb0ff")) })
            {
                rift.Break();
                rift.Add(At(-half * 1.2f, 14f), At(half * 1.2f, 14f), c, c);
                rift.Add(At(-half, 2.9f), At(half, 2.9f), c, c);
                rift.Add(At(-half * .9f, .4f), At(half * .9f, .4f), c.WithA(0f), c.WithA(0f));
            }
            rift.End();
            var far = Drawn("Far cloud", _farCloud, -976);
            for (int i = 0; i < 9; i++) Slab(far, -12f + 3f * i + 1.3f * (H(i, 2f) - .5f), 3f + .8f * H(i, 4f), 2.4f + 1.5f * H(i, 6f), .2f + .16f * H(i, 8f), i, KMath.Hex("#191229"), 0f);
            far.End();
        }

        /// <summary>A flat slab of cloud: level below, heaped up above. <paramref name="rim"/> above 0 draws only its lower lip, that high.</summary>
        static void Slab(Ribbon rib, float x, float y, float half, float high, int seed, Color c, float rim)
        {
            const int n = 22;
            rib.Break();
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n, e = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(u, .002f, .998f)), .55f), heap = high * e * (1f + .55f * Mathf.Abs(Mathf.Sin(u * 9f + seed * 1.7f)) + .3f * Mathf.Abs(Mathf.Sin(u * 21f + seed)));
                float low = y - .1f * high * e * Mathf.Sin(u * 15f + seed * 2.3f) - .22f * high * e;
                Vector2 under = At(x + (2f * u - 1f) * half, low);
                rib.Add(under + new Vector2(0f, rim > 0f ? rim * e : heap + .22f * high), under, c, rim > 0f ? c : c);
            }
        }

        // The ceiling is two halves that meet over the gate, so that it can be drawn apart. Each slab has a lip that is dark until the sky goes off.
        void Ceiling()
        {
            for (int way = -1; way <= 1; way += 2)
            {
                Transform half = way < 0 ? _left : _right, lit = way < 0 ? _leftLit : _rightLit;
                for (int row = 0; row < 4; row++)
                {
                    // the lowest row comes last and hangs furthest out
                    float y = 5.55f - .78f * row;
                    var rib = Drawn("Cloud", half, -966 + 2 * row);
                    var lip = Drawn("Lip", lit, -965 + 2 * row);
                    for (int i = 0; i < 5; i++)
                    {
                        int seed = 40 * row + 7 * i + (way > 0 ? 3 : 0);
                        float wide = 1.7f + 1.1f * H(seed, 12f), x = way * (wide * .55f + .3f * row * (i == 0 ? .5f : 0f) + 3f * i), high = .8f + .35f * H(seed, 14f), at = y + .42f * (H(seed, 16f) - .5f) + .1f * i;
                        Slab(rib, x, at, wide, high, seed, Color.Lerp(Cloud, CloudNear, row / 3f), 0f);
                        Slab(rib, x, at, wide, high, seed, Color.Lerp(Edge, Cloud, .55f), .035f);
                        Slab(lip, x, at, wide, high, seed, Color.Lerp(Violet, Lilac, .25f + .2f * row), .16f);
                        Slab(lip, x, at, wide, high, seed, White, .05f);
                    }
                    rib.End();
                    lip.End();
                }
            }
        }

        // Flat and black, with a few ruled lines of surf; no wave stands up out of it.
        void Water()
        {
            var rib = Drawn("Sea", _sea, -950);
            foreach (var (y, c) in new[] { (Horizon, SeaFar), (.3f, KMath.Hex("#151026")), (-.4f, Sea), (-7f, Sea) }) rib.Add(At(-24f, y), At(24f, y), c, c);
            rib.Break();
            rib.Add(At(-24f, Horizon + .012f), At(24f, Horizon + .012f), Edge, Edge);
            rib.Add(At(-24f, Horizon - .012f), At(24f, Horizon - .012f), Edge, Edge);
            var lit = Drawn("Sea, lit", _seaLit, -949);
            lit.Add(At(-24f, Horizon + .02f), At(24f, Horizon + .02f), Lilac, Lilac);
            lit.Add(At(-24f, Horizon - .03f), At(24f, Horizon - .03f), Violet, Violet);
            lit.Add(At(-24f, -.3f), At(24f, -.3f), Violet.WithA(0f), Violet.WithA(0f));
            for (int i = 0; i < 46; i++)
            {
                float deep = H(i, 21f), y = Horizon - .05f - .75f * deep * deep, x = 26f * (H(i, 23f) - .5f), half = .3f + 1.3f * H(i, 25f), thick = .006f + .017f * deep;
                Line(rib, x, y, half, thick, Edge.WithA(.75f));
                Line(lit, x, y, half * 1.1f, thick * 1.3f, White.WithA(.85f));
            }
            rib.End();
            lit.End();
        }

        static void Line(Ribbon rib, float x, float y, float half, float thick, Color c)
        {
            rib.Break();
            rib.Add(At(x - half, y), At(x - half, y), c, c);
            rib.Add(At(x - half * .5f, y + thick), At(x - half * .5f, y - thick), c, c);
            rib.Add(At(x + half * .6f, y + thick), At(x + half * .6f, y - thick), c, c);
            rib.Add(At(x + half, y), At(x + half, y), c, c);
        }

        // Two headlands in straight broken faces, each in two depths, higher the further out.
        void Cliffs()
        {
            var rib = Drawn("Cliffs", _cliffs, -944);
            var lit = Drawn("Cliffs, lit", _cliffsLit, -943);
            for (int way = -1; way <= 1; way += 2)
                for (int depth = 0; depth < 2; depth++)
                {
                    // (from the middle of the picture, height)
                    Vector2[] face = depth == 0
                        ? new[] { At(3.5f, .4f), At(3.9f, 1.15f), At(4.5f, 1.3f), At(4.8f, 2f), At(5.9f, 2.25f), At(6.5f, 3f), At(8.2f, 3.3f), At(12f, 3.9f), At(20f, 4.2f) }
                        : new[] { At(5f, .2f), At(5.3f, .95f), At(6.1f, 1.1f), At(6.5f, 2.35f), At(7.3f, 2.5f), At(7.7f, 3.7f), At(9.4f, 4f), At(13f, 4.6f), At(20f, 4.9f) };
                    Color c = depth == 0 ? KMath.Hex("#171127") : Rock;
                    float shift = way > 0 ? .5f : 0f;
                    rib.Break();
                    foreach (var p in face) rib.Add(At(way * (p.x + shift), p.y), At(way * (p.x + shift), -4f), c, c);
                    // what looks up and towards the gate takes the light
                    for (int i = 1; i < face.Length; i++)
                    {
                        Vector2 a = face[i - 1], b = face[i];
                        bool ledge = b.y - a.y < (b.x - a.x) * .5f;
                        a = At(way * (a.x + shift), a.y);
                        b = At(way * (b.x + shift), b.y);
                        float w = ledge ? .05f : .03f;
                        Edged(rib, a, b, .016f, Edge.WithA(.8f));
                        Edged(lit, a, b, w, ledge ? White : Lilac);
                    }
                    // cracks straight down the faces
                    for (int i = 2; i < 7; i++)
                    {
                        Vector2 p = face[i];
                        float x = way * (p.x + shift + .28f), tall = .7f + .8f * H(i + 10 * depth, 31f);
                        foreach (var to in new[] { rib, lit })
                        {
                            Color k = to == rib ? Edge.WithA(.35f) : Violet.WithA(.7f);
                            to.AddTriangle(At(x, p.y - .14f), At(x + .05f * way, p.y - .1f), At(x + .09f * way, p.y - tall), k, k, k.WithA(0f));
                        }
                    }
                }
            rib.End();
            lit.End();
        }

        static void Edged(Ribbon rib, Vector2 a, Vector2 b, float w, Color c)
        {
            rib.Break();
            rib.Add(a, a - new Vector2(0f, w), c, c);
            rib.Add(b, b - new Vector2(0f, w), c, c);
        }

        // The gate: two leaning posts, a tie through them, and a long lintel that sweeps up at its ends. A rope hangs from it, and the surf lies round its feet.
        void TheGate()
        {
            var rib = Drawn("Gate", _gate, -934);
            var lit = Drawn("Gate, lit", _gateLit, -933);
            Color wood = Gate;
            for (int s = -1; s <= 1; s += 2)
            {
                Post(rib, s, .23f, .29f, wood);
                // the edge towards the sea, and the one that the light comes round
                Bar(rib, At(s * (GateHalf - .5f), GateHigh), At(s * (GateHalf - .29f), -.6f), .014f, Edge);
                Bar(lit, At(s * (GateHalf - .52f), GateHigh), At(s * (GateHalf - .28f), -.5f), .045f, Lilac);
                Bar(lit, At(s * (GateHalf - .5f), GateHigh), At(s * (GateHalf - .25f), -.5f), .018f, White);
                Bar(rib, At(s * (GateHalf - .36f), .28f), At(s * (GateHalf + .46f), .28f), .2f, wood);
                Bar(lit, At(s * (GateHalf - .36f), .47f), At(s * (GateHalf + .46f), .47f), .018f, Lilac);
            }
            Bar(rib, At(-GateHalf - .75f, GateHigh - .86f), At(GateHalf + .75f, GateHigh - .86f), .15f, wood);
            Bar(rib, At(-GateHalf - .75f, GateHigh - .715f), At(GateHalf + .75f, GateHigh - .715f), .012f, Edge);
            Bar(lit, At(-GateHalf - .75f, GateHigh - .72f), At(GateHalf + .75f, GateHigh - .72f), .028f, White);
            Bar(rib, At(0f, GateHigh), At(0f, GateHigh - .75f), .2f, wood);
            Lintel(rib, -.02f, .24f, wood);
            Lintel(rib, .3f, .2f, KMath.Hex("#0d0917"));
            Lintel(rib, .41f, .012f, Edge);
            Lintel(lit, .42f, .034f, White);
            Lintel(lit, .1f, .016f, Violet);
            // the rope, and its paper
            for (int pass = 0; pass < 2; pass++)
            {
                rib.Break();
                for (int i = 0; i <= 24; i++)
                {
                    float u = i / 24f, w = (pass == 0 ? .07f : .012f) * (.55f + .45f * Mathf.Sin(Mathf.PI * u));
                    Vector2 p = Rope(u) + new Vector2(0f, pass == 0 ? 0f : .05f);
                    rib.Add(p + new Vector2(0f, w), p - new Vector2(0f, w), pass == 0 ? wood : Edge, pass == 0 ? wood : Edge);
                }
            }
            for (int i = 1; i < 5; i++)
                for (int z = 0; z < 3; z++)
                {
                    Vector2 q = Rope(i / 5f) + new Vector2(z % 2 == 0 ? -.045f : .045f, -.05f - .15f * z);
                    rib.AddTriangle(q + new Vector2(-.07f, 0f), q + new Vector2(.07f, 0f), q + new Vector2(.02f, -.2f), Edge, Edge, Edge);
                    lit.AddTriangle(q + new Vector2(-.07f, 0f), q + new Vector2(.07f, 0f), q + new Vector2(.02f, -.2f), White, White, Lilac);
                }
            rib.End();
            lit.End();

            static Vector2 Rope(float u) => At(Mathf.Lerp(-GateHalf + .5f, GateHalf - .5f, u), GateHigh - 1.02f - .42f * 4f * u * (1f - u));

            static void Post(Ribbon to, int s, float high, float low, Color c)
            {
                to.Break();
                to.Add(At(s * (GateHalf - .28f) - high, GateHigh), At(s * (GateHalf - .28f) + high, GateHigh), c, c);
                to.Add(At(s * GateHalf - low, -1.2f), At(s * GateHalf + low, -1.2f), c, c);
            }

            static void Lintel(Ribbon to, float up, float half, Color c)
            {
                const int n = 20;
                to.Break();
                for (int i = 0; i <= n; i++)
                {
                    float x = (i / (float)n * 2f - 1f) * (GateHalf + 1.35f), lift = .36f * Mathf.Pow(Mathf.Abs(x) / (GateHalf + 1.35f), 2.6f);
                    to.Add(At(x, GateHigh + up + lift + half), At(x, GateHigh + up + lift - half), c, c);
                }
            }
        }

        static void Bar(Ribbon rib, Vector2 a, Vector2 b, float half, Color c)
        {
            Vector2 d = (b - a).normalized, n = new Vector2(-d.y, d.x) * half;
            rib.Break();
            rib.Add(a + n, a - n, c, c);
            rib.Add(b + n, b - n, c, c);
        }

        // Broken stacks at both sides, out of the fighters' way.
        void Rocks()
        {
            var rib = Drawn("Rocks", _close, -924);
            for (int i = 0; i < 8; i++)
            {
                float way = i % 2 == 0 ? -1f : 1f, x = way * (6.1f + 1.15f * (i / 2) + .5f * H(i, 41f)), tall = .55f + .5f * (i / 2) + .4f * H(i, 43f), half = .42f + .3f * H(i, 45f);
                rib.Break();
                rib.Add(At(x - half * 1.3f, -1f), At(x + half * 1.3f, -1f), CloudNear, CloudNear);
                rib.Add(At(x - half, tall * .55f), At(x + half * 1.05f, tall * .5f), CloudNear, CloudNear);
                rib.Add(At(x - half * .55f, tall), At(x + half * .35f, tall * .86f), CloudNear, CloudNear);
                rib.Break();
                rib.Add(At(x - half * .55f, tall), At(x - half * .55f, tall - .03f), Edge, Edge);
                rib.Add(At(x + half * .35f, tall * .86f), At(x + half * .35f, tall * .86f - .03f), Edge, Edge);
            }
            rib.End();
        }

        // A level shelf of black rock. The water that lies on it once it rains gives back what light there is in ruled slivers.
        void Shelf()
        {
            var rib = Drawn("Shelf", _ground, -916);
            Color near = KMath.Hex("#171126"), deep = KMath.Hex("#08060e");
            rib.Add(At(-18f, 0f), At(18f, 0f), Edge, Edge);
            rib.Add(At(-18f, -.03f), At(18f, -.03f), Edge, Edge);
            rib.Break();
            foreach (var (y, c) in new[] { (-.03f, near), (-.5f, KMath.Hex("#110c1d")), (-1.5f, deep), (-7f, deep) }) rib.Add(At(-18f, y), At(18f, y), c, c);
            for (int i = 0; i < 60; i++)
            {
                float y = -.09f - 1.25f * H(i, 51f) * H(i, 53f);
                Line(rib, 34f * (H(i, 55f) - .5f), y, .25f + .7f * H(i, 57f), .004f - .007f * y, Edge.WithA(.32f));
            }
            rib.End();
            var wet = Drawn("Shelf, wet", _wet, -915);
            wet.Add(At(-18f, 0f), At(18f, 0f), White, White);
            wet.Add(At(-18f, -.022f), At(18f, -.022f), Lilac, Lilac);
            wet.Add(At(-18f, -.5f), At(18f, -.5f), Violet.WithA(0f), Violet.WithA(0f));
            for (int i = 0; i < 84; i++)
            {
                float y = -.06f - 1.35f * H(i, 61f) * H(i, 63f);
                Line(wet, 34f * (H(i, 65f) - .5f), y, .2f + .9f * H(i, 67f), .005f - .011f * y, (i % 3 == 0 ? White : Lilac).WithA(.7f));
            }
            wet.End();
        }

        // =========================================================================================== every frame
        protected override void Last() => _kill = !Fighter.ArtLive(Foe);

        protected override void Frame(float open, float dt)
        {
            _clock += dt;
            if (Closing) _closing += dt;
            bool soft = GameFeel.reduceFlash;
            if (_art != null && _art.Strikes != _seen)
            {
                _seen = _art.Strikes;
                _since = 0f;
                _flash = _art.Force * (soft ? .32f : 1f);
            }
            else _since += dt;
            // it goes off, falls dark for an instant and goes off again, as lightning does; softly it only dies away
            float flash = _flash * Mathf.Exp(-_since * (soft ? 3f : 5.2f)) * (!soft && _since > .07f && _since < .115f ? .3f : 1f);
            bool storm = _art != null && _art.Storm;
            _wetness = Mathf.MoveTowards(_wetness, storm ? 1f : 0f, dt * 1.4f);
            _parted = Mathf.MoveTowards(_parted, _art != null && _art.Parted ? 1f : 0f, dt / .42f);
            // between two shocks the storm is never quite dark
            float glow = storm ? (soft ? .03f : .035f + .015f * Mathf.Sin(_clock * 3.1f)) : 0f;

            float air = Closing ? Mathf.SmoothStep(0f, 1f, open * 1.2f) : Mathf.Clamp01(open * 2.6f);
            float lit = Mathf.Clamp01(flash + glow) * air, part = KMath.Apply(Ease.InOutCubic, _parted);
            Fade(_sky, air);
            Fade(_skyLit, lit * .62f);
            Fade(_farCloud, air * (1f - .8f * part));
            Fade(_rift, part * air * (soft ? .6f : 1f));
            // the edges hold the light longer than the air does
            float edge = Mathf.Clamp01(Mathf.Sqrt(lit) * .95f + (storm ? .1f : 0f) * air) * (1f - .25f * part);
            Pull(_left, _leftLit, -1f);
            Pull(_right, _rightLit, 1f);
            Fade(_sea, air);
            Fade(_seaLit, lit * .65f);
            Fade(_cliffs, air);
            Fade(_cliffsLit, edge * .8f);
            Fade(_gate, air);
            Fade(_gateLit, edge);
            Fade(_close, air);
            Fade(_ground, air);
            Fade(_wet, Mathf.Clamp01(.16f + .84f * lit + .3f * part) * _wetness * air);
            // the gate stands over the place it all comes down on, once the camera looks there; the gap in the clouds too
            float where = _art != null ? Root.InverseTransformPoint(new Vector3(_art.Where, 0f, 0f)).x : 0f;
            _gateAt.localPosition = new Vector3(where * (1f - GateFollow), 0f, 0f);
            _rift.localPosition = new Vector3(where * (1f - SkyFollow), 0f, 0f);
            _rift.localScale = new Vector3(Mathf.Max(.02f, part), 1f, 1f);
            Bolts(air);
            Rain(storm ? air * _wetness * (1f - .9f * part) : 0f);

            void Pull(Transform half, Transform lip, float way)
            {
                // it comes down a little as the stage goes dark, drifts, and is then drawn aside
                float come = Closing ? 1f : KMath.Apply(Ease.OutCubic, Mathf.Clamp01(Age / .7f));
                half.localPosition = new Vector3(way * (3.4f * part + .12f * Mathf.Sin(_clock * .35f)), 1.3f * (1f - come) + .5f * part, 0f);
                Fade(half, air);
                Fade(lip, edge);            // it hangs under the other, and has the last word on its own
            }
        }

        // One bolt far out over the sea to either side as the sky goes off, and never where the fighters are.
        void Bolts(float air)
        {
            _bolts.Begin();
            if (_seen > 0 && _since < .24f && air > .1f && !(Closing && _closing > .3f))
            {
                float u = _since / .24f, a = air * (1f - u * u) * (GameFeel.reduceFlash ? .4f : 1f);
                for (int s = -1; s <= 1; s += 2)
                {
                    if (_seen % 3 == (s < 0 ? 1 : 2)) continue;
                    Vector2 p = At(s * (4.1f + 1.7f * H(_seen, 71f + s)), 5.6f);
                    for (int i = 0; i < 9; i++)
                    {
                        Vector2 q = p + At((H(_seen * 20 + i, 73f + s) - .5f) * .95f, -.56f);
                        float w = .05f * (1f - .07f * i) * (1f - .5f * u);
                        Bar(_bolts, p, q, w, Violet.WithA(a));
                        Bar(_bolts, p, q, w * .45f, White.WithA(a));
                        if (i == 4) Bar(_bolts, q, q + At(s * .7f, -.62f), w * .4f, Lilac.WithA(a));
                        p = q;
                    }
                }
            }
            _bolts.End();
        }

        // Behind the fighters: many, thin and slanting one way.
        void Rain(float much)
        {
            _rain.Begin();
            if (much > .02f)
            {
                const float Wide = 19f, High = 9f;
                float way = Kage != null ? Kage.facing : 1f, across = View.center.x * .5f;
                for (int i = 0; i < 110; i++)
                {
                    float deep = H(i, 81f), quick = 9f + 7f * deep, tall = .3f + .5f * deep, y = High - Mathf.Repeat(_clock * quick + High * H(i, 83f), High) - 1f, x = across + Wide * (H(i, 85f) - .5f) - .1f * y;
                    Color c = Color.Lerp(Edge, Lilac, .3f + .5f * deep).WithA(much * (.25f + .35f * deep));
                    Vector2 low = At(x, y), high = low + new Vector2(.1f * tall, tall);
                    float w = .006f + .007f * deep;
                    _rain.AddTriangle(high, low + new Vector2(w, 0f), low - new Vector2(w, 0f), c.WithA(0f), c, c);
                }
            }
            _rain.End();
        }
    }
}
