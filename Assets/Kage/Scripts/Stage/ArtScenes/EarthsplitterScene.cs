using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The ground Earthsplitter is fought on (docs/weapon-vfx/iwakudaki.md), from its first landed blow to its last. The stage's horizon falls away and a field of
    /// basalt columns stands up in its place, in three depths, under a storm of dust; great blocks hang over it with the heads of their columns still on, and stones
    /// drift upwards between them. The light comes from below, low behind the fighters, so that Kage's black and the foe stand against it. With the last slam everything
    /// that hangs comes down. Flat faces from the same shapes as the weapon's effects (Vfx.IwakudakiShapes.cs), each row one mesh for a few columns.
    /// </summary>
    public sealed class EarthsplitterScene : ArtScene
    {
        public override string WeaponId => "iwakudaki";
        protected override float OpenSeconds => .5f;
        protected override float CloseSeconds => .85f;

        static readonly Color Low = KMath.Hex("#B07A38"), Haze = KMath.Hex("#86592F"), Dusk = KMath.Hex("#553A31"), High = KMath.Hex("#2B2029"), Top = KMath.Hex("#120D16"),
            Joint = KMath.Hex("#6B430F"), Deck = KMath.Hex("#332A30");

        /// <summary>A few columns or one hanging block: where it rests, how far below it waits, and when it comes.</summary>
        sealed class Piece
        {
            public Transform at;
            public Vector2 rest;
            public float below, delay, sway, hertz, phase, spin;
        }

        readonly List<Piece> _field = new(), _hung = new();
        readonly List<(Transform t, float x, float speed)> _banks = new();
        readonly List<Mesh> _made = new();
        Transform _sky, _storm, _panes, _ground;
        Ribbon _stones;
        float _closing, _drift, _blow;

        // =========================================================================================== built once
        protected override void Build()
        {
            _sky = Layer("Sky", 1f, 1f);
            _storm = Layer("Storm", .93f, .8f);
            var distance = Layer("Distance", .84f, .45f);
            _panes = Layer("Light", .7f, .2f);
            var hung = Layer("Hanging", .6f, .25f);
            var middle = Layer("Middle", .5f, .12f);
            var close = Layer("Close", .18f);
            _ground = Layer("Ground", 0f);

            Sky();
            Storm();
            var far = Vfx.IwaBasalt.Far(Haze, .8f, .008f);
            Blocks(distance, far, -948, 9, 9.5f, .5f, 1.15f, 1.7f, 4.4f, .84f, 3f);
            Field(distance, far, -944, 10.5f, -.5f, .13f, 7, 2.2f, x => .75f + .55f * Lump(x * .55f, 3f) + .9f * Peak(x, 5.3f, 1.4f) + .7f * Peak(x, -4.4f, 1.1f), 11f);
            Panes();
            Blocks(hung, Vfx.IwaBasalt.Far(Dusk, .5f, .011f), -936, 5, 8.6f, 1.5f, 2.7f, 2.5f, 4.6f, .55f, 17f);
            // low behind the fighters, so what stands behind them is the lit dust; it climbs towards both sides
            Field(middle, Vfx.IwaBasalt.Far(Dusk, .62f, .011f), -930, 12.5f, -.42f, .2f, 5, 3f, x => .62f + .4f * Lump(x * .8f, 8f) + 1.5f * Peak(x, 5.6f, 1.6f) + 2.1f * Peak(x, -6f, 1.5f) + 1.2f * Peak(x, 9.6f, 1.2f), 29f);
            Field(close, Vfx.IwaBasalt.Far(Top, .66f, .014f), -920, 14.5f, -.3f, .27f, 4, 2.4f, x => .34f + .2f * Lump(x * 1.1f, 21f) + 1.7f * Peak(x, 7.6f, 1.1f) + 1.5f * Peak(x, -7.9f, 1f), 47f);
            Ground();
            _stones = new Ribbon("Drifting stones", Layer("Drift", .35f, .2f), MeshKit.Alpha, -912);
            Root.gameObject.AddComponent<Meshes>().made = _made;
            _made.Add(_stones.mesh);
        }

        // The meshes are made for this one art, and go with it.
        sealed class Meshes : MonoBehaviour
        {
            public List<Mesh> made;
            void OnDestroy() { if (made != null) foreach (var m in made) if (m != null) MeshKit.DestroySafe(m); }
        }

        Ribbon Drawn(string name, Transform under, int order)
        {
            var rib = new Ribbon(name, under, MeshKit.Alpha, order);
            _made.Add(rib.mesh);
            rib.Begin();
            return rib;
        }

        static float Lump(float x, float seed) => Mathf.PerlinNoise(x + 40f, seed);
        static float Peak(float x, float at, float wide) => Mathf.Exp(-(x - at) * (x - at) / (wide * wide));

        // Lit dust low, the dark of the storm above it.
        void Sky()
        {
            var rib = Drawn("Air", _sky, Back);
            foreach (var (y, c) in new[] { (-6f, Low), (-.6f, Low), (.7f, Haze), (2.3f, Dusk), (4.2f, High), (7.5f, Top), (12f, Top) })
                rib.Add(new Vector2(-24f, y), new Vector2(24f, y), c, c);
            rib.End();
        }

        // Long torn banks one over the other, lit along their undersides, driven past.
        void Storm()
        {
            for (int i = 0; i < 9; i++)
            {
                float high = 1.9f + .56f * i + .3f * Vfx.Hash(i, 2f), wide = 3.6f + 3.4f * Vfx.Hash(i, 3f), thick = .24f + .09f * i, s = i / 8f;
                var hold = new GameObject("Bank").transform;
                hold.SetParent(_storm, false);
                var rib = Drawn("Dust", hold, -982 + i);
                Color body = Color.Lerp(KMath.Hex("#5B4033"), KMath.Hex("#1A131B"), Mathf.Sqrt(s)), lit = Color.Lerp(KMath.Hex("#9A6C3E"), KMath.Hex("#46322F"), s);
                for (int layer = 0; layer < 2; layer++)
                {
                    rib.Break();
                    const int seg = 34;
                    for (int k = 0; k <= seg; k++)
                    {
                        float u = k / (float)seg, taper = Mathf.Sqrt(Mathf.Sin(Mathf.PI * Mathf.Clamp(u, .0005f, .9995f)));
                        float up = thick * taper * (.35f + 1.5f * Lump(u * 5.5f + i * 3.1f, i + .3f)), down = thick * taper * (.2f + .75f * Lump(u * 8f, i + 7.7f));
                        var c = new Vector2((u * 2f - 1f) * wide, high + .22f * wide * (u - .5f) * .3f);
                        if (layer == 0) rib.Add(c + new Vector2(0f, up * .4f), c - new Vector2(0f, down + .045f * taper), lit, lit);
                        else rib.Add(c + new Vector2(0f, up), c - new Vector2(0f, down), body, body);
                    }
                }
                rib.End();
                _banks.Add((hold, 26f * Vfx.Hash(i, 5f), (.5f + .16f * i) * (i % 3 == 0 ? 1.5f : 1f)));
            }
        }

        // Panes of light that stand up out of the field.
        void Panes()
        {
            var rib = Drawn("Panes", _panes, -940);
            foreach (var (x, half, tall, a) in new[] { (-6.6f, .55f, 4.6f, .2f), (-3.1f, .24f, 3.1f, .24f), (-.7f, .42f, 3.9f, .16f), (2.5f, .2f, 2.9f, .24f), (4.6f, .6f, 5f, .18f), (8f, .34f, 3.8f, .22f) })
                Vfx.IwaShaft(rib, new Vector2(x, -.7f), half, tall, a);
            rib.End();
        }

        /// <summary>
        /// A row of columns from -<paramref name="span"/> to <paramref name="span"/> on <paramref name="foot"/>, as tall as <paramref name="height"/> says, <paramref name="per"/> to a
        /// piece. They wait <paramref name="below"/> metres down, and those in the middle come first.
        /// </summary>
        void Field(Transform layer, in Vfx.IwaRock rock, int order, float span, float foot, float half, int per, float below, System.Func<float, float> height, float seed)
        {
            float pitch = half * 1.62f;
            int count = Mathf.CeilToInt(2f * span / (pitch * per)), id = 0;
            for (int p = 0; p < count; p++)
            {
                float from = -span + p * pitch * per;
                var hold = new GameObject("Columns").transform;
                hold.SetParent(layer, false);
                var rib = Drawn("Stone", hold, order + (p & 1));
                // the far rank of the piece first, half a step across from the near one
                for (int rank = 0; rank < 2; rank++)
                    for (int i = 0; i < per; i++, id++)
                    {
                        float x = from + (i + .5f * rank) * pitch, tall = height(x) * (.8f + .42f * Vfx.Hash(id, seed)) * (rank == 0 ? 1.14f : .86f);
                        Vfx.IwaPrism(rib, new Vector2(x, foot - .06f * rank), new Vector2(0f, 1f), half * (.92f + .16f * Vfx.Hash(id + 5, seed)), Mathf.Max(half, tall - foot), 12f + 36f * Vfx.Hash(id + 9, seed), seed + id,
                            rock, x < 0f ? 1f : -1f, .55f, .34f);
                    }
                rib.End();
                float middle = from + pitch * per * .5f;
                Put(_field, new Piece { at = hold, below = below, delay = .035f * Mathf.Abs(middle), phase = id });
            }
        }

        /// <summary>Great blocks torn out of the ground, hanging. None hangs low over the middle, where the fighters are.</summary>
        void Blocks(Transform layer, in Vfx.IwaRock rock, int order, int count, float span, float small, float large, float low, float high, float deep, float seed)
        {
            for (int i = 0; i < count; i++)
            {
                float x = span * (2f * (i + .5f + .5f * (Vfx.Hash(i, seed) - .5f)) / count - 1f), side = Mathf.Clamp01(Mathf.Abs(x) / 3.4f);
                float wide = Mathf.Lerp(small, large, Vfx.Hash(i + 4, seed)), y = Mathf.Lerp(Mathf.Lerp(low + .9f, low, side), high, Vfx.Hash(i + 8, seed));
                var hold = new GameObject("Block").transform;
                hold.SetParent(layer, false);
                var rib = Drawn("Stone", hold, order);
                Vfx.IwaBlock(rib, new Vector2(0f, wide * .2f), wide, 16f * (Vfx.Hash(i + 12, seed) - .5f), seed + 3.7f * i, .52f, rock, x < 0f ? 1f : -1f, .95f + deep);
                rib.End();
                Put(_hung, new Piece { at = hold, rest = new Vector2(x, y), below = y + 3.4f, delay = .05f + .3f * Vfx.Hash(i + 16, seed), sway = .035f + .05f * wide, hertz = .16f + .12f * Vfx.Hash(i + 20, seed), phase = 6f * Vfx.Hash(i + 24, seed), spin = 60f * (Vfx.Hash(i + 28, seed) - .5f) });
            }
        }

        static void Put(List<Piece> all, Piece p)
        {
            p.at.localPosition = new Vector3(p.rest.x, p.rest.y - p.below, 0f);
            all.Add(p);
        }

        // The heads of the columns he stands on, from the deck line towards the viewer: dark stone, and in the joints the light they stand over.
        void Ground()
        {
            var rib = Drawn("Heads", _ground, -916);
            rib.Add(new Vector2(-18f, 0f), new Vector2(18f, 0f), Joint, Joint);
            rib.Add(new Vector2(-18f, -4.5f), new Vector2(18f, -4.5f), Top, Top);
            rib.Break();
            float y = -.02f;
            for (int row = 0; row < 12; row++)
            {
                float rx = .27f * (1f + .17f * row), ry = rx * .3f;
                int n = Mathf.CeilToInt(16f / (rx * 1.76f));
                for (int i = -n; i <= n; i++)
                {
                    float x = (i + .5f * (row & 1)) * rx * 1.76f;
                    int id = row * 97 + i;
                    float tone = Vfx.Hash(id, 6f), sink = .05f * ry * Vfx.Hash(id + 3, 6f);
                    // darker towards the viewer, so the light stays at their feet
                    Color head = Color.Lerp(Color.Lerp(Deck, KMath.Hex("#4B3C3B"), tone * tone), Top, Mathf.Clamp01(row / 13f)), rim = Color.Lerp(head, KMath.Hex("#A47A4C"), .42f * (1f - row / 12f));
                    Vector2 c = new(x, y - ry - sink);
                    Head(rib, c + new Vector2(0f, .012f), rx * .93f, ry * .93f, rim);
                    Head(rib, c, rx * .92f, ry * .9f, head);
                }
                y -= ry * 1.5f;
            }
            rib.End();
        }

        static void Head(Ribbon rib, Vector2 c, float rx, float ry, Color col)
        {
            Vector2 last = c + new Vector2(0f, ry);
            for (int i = 1; i <= 6; i++)
            {
                float a = (90f + 60f * i) * Mathf.Deg2Rad;
                Vector2 p = c + new Vector2(Mathf.Cos(a) * rx * 1.02f, Mathf.Sin(a) * ry);
                rib.AddTriangle(c, last, p, col, col, col);
                last = p;
            }
        }

        // =========================================================================================== every frame
        protected override void Last() => _closing = 0f;

        protected override void Frame(float open, float dt)
        {
            if (Closing) _closing += dt;
            // the stage goes at once and comes back at leisure
            float air = Closing ? Mathf.SmoothStep(0f, 1f, open * 1.25f) : Mathf.Clamp01(open * 3.2f);
            Fade(_sky, air);
            Fade(_storm, air);
            Fade(_ground, air);
            Fade(_panes, air * (.82f + .18f * Mathf.Sin(Age * 3.1f)) * (Closing ? open : Mathf.Clamp01(open * 1.6f - .5f)));

            // the storm drives past, wrapped far outside the view
            _blow += dt;
            foreach (var (t, x, speed) in _banks) t.localPosition = new Vector3(Mathf.Repeat(x - _blow * speed, 26f) - 13f, 0f, 0f);

            foreach (var p in _field)
            {
                float up = KMath.Apply(Ease.OutBack, Mathf.Clamp01((Age - p.delay) / .42f)), down = Closing ? KMath.Apply(Ease.InQuad, Mathf.Clamp01((_closing - .16f - .4f * p.delay) / .5f)) : 0f;
                p.at.localPosition = new Vector3(0f, -p.below * (1f - up) - (p.below + 1.4f) * down, 0f);
            }
            foreach (var p in _hung)
            {
                float t = Age - p.delay, up = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(t / .8f)), wave = Mathf.Sin((Age * p.hertz + p.phase) * Mathf.PI * 2f);
                float fell = Closing ? Mathf.Max(0f, _closing - .1f * Mathf.Repeat(p.phase, 1f)) : 0f;
                p.at.localPosition = new Vector3(p.rest.x, p.rest.y - p.below * (1f - up) + p.sway * wave - 9f * fell * fell, 0f);
                p.at.localRotation = Quaternion.Euler(0f, 0f, 1.6f * wave + p.spin * fell);
            }
            Stones(dt, air);
        }

        // Splinters of the ground on their way up, slower the smaller they are; with the last slam they turn and fall.
        void Stones(float dt, float air)
        {
            _drift += dt * (Closing ? -9f * Mathf.Min(1f, _closing * 3f) : 1f);
            const float wide = 17f, high = 7f;
            _stones.Begin();
            for (int i = 0; i < 38; i++)
            {
                float size = .022f + .075f * Vfx.Hash(i, 31f) * Vfx.Hash(i + 50, 31f), speed = .25f + 5f * size;
                float x = wide * (Vfx.Hash(i + 9, 31f) - .5f) + .12f * Mathf.Sin(Age * .7f + i), y = Mathf.Repeat(high * Vfx.Hash(i + 17, 31f) + _drift * speed, high) - .4f;
                float a = air * Mathf.Clamp01(y * 3f + .6f) * Mathf.Clamp01((high - .4f - y) * 1.2f);
                if (a <= .02f) continue;
                Vector2 c = new(x, y), d = KMath.Dir(i * 47f + Age * (24f + 60f * Vfx.Hash(i + 3, 31f)) * (i % 2 == 0 ? 1f : -1f)) * size, n = new(-d.y * .62f, d.x * .62f);
                Color dark = KMath.Hex("#1D161C").WithA(a), lit = KMath.Hex("#8E6239").WithA(a);
                // the side turned down is the lit one here
                bool turned = n.y > 0f;
                _stones.AddTriangle(c + d, c - d * .8f, c + n, turned ? dark : lit, turned ? dark : lit, turned ? dark : lit);
                _stones.AddTriangle(c + d, c - d * .8f, c - n * .8f, turned ? lit : dark, turned ? lit : dark, turned ? lit : dark);
            }
            _stones.End();
        }
    }
}
