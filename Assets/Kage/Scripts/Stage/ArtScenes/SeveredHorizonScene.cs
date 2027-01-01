using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The void Severed Horizon is fought in (docs/weapon-moves/tenkai.md), from its first landed blow to its last: nothing but two halves, parted along one slanting line. The
    /// half behind Kage is pearl, white mirror light in great facets, so that his black stands against it; the one behind the tear is matte obsidian, webbed with gold where
    /// it was broken and mended. Between them is a black seam, and mirror shards drift into it from both sides without a sound. The deck is a mirror of it all. The two halves
    /// come in from both sides like doors, and go as they came. In the art's silence everything here stands still.
    /// </summary>
    public sealed class SeveredHorizonScene : ArtScene
    {
        public override string WeaponId => "tenkai";
        protected override float OpenSeconds => .3f;
        // it holds while the tear shuts, and then the halves part
        protected override float CloseSeconds => 1.05f;
        const float Holds = .4f;

        static readonly Color Black = KMath.Hex("#050308"), Coal = KMath.Hex("#0d0a12"), Plate = KMath.Hex("#191420"), Sheen = KMath.Hex("#2b2534"), Amber = KMath.Hex("#8a5410"), Gold = KMath.Hex("#ffc63f"), Hot = KMath.Hex("#fff3c4"),
            White = KMath.Hex("#fbfaff"), Pearl = KMath.Hex("#e9e6f4"), Shade = KMath.Hex("#c9c5de"), Ice = KMath.Hex("#c8ecf8"), Rose = KMath.Hex("#f8dcec");

        const float Far = 26f, High = 14f, Lean = .6f, Slit = .15f;
        const int Motes = 30;

        readonly List<Mesh> _made = new();
        Transform _pearl, _stone, _light, _slit;
        Ribbon _shards;
        float _way = 1f, _drift, _closing;

        // =========================================================================================== built once
        protected override void Build()
        {
            float to = Foe.Pos.x - Kage.Pos.x;
            _way = Mathf.Abs(to) > .01f ? Mathf.Sign(to) : Kage.facing;
            // one depth for all of it, or the seam would come apart at the deck
            var hall = Layer("Void", .86f);
            _slit = Child(hall, "Seam");
            _pearl = Child(hall, "Pearl");
            _stone = Child(hall, "Obsidian");
            _light = Child(_stone, "Light");
            TheSeam();
            ThePearl();
            TheObsidian();
            _shards = new Ribbon("Shards", hall, MeshKit.Alpha, -912);
            _made.Add(_shards.mesh);
            Root.gameObject.AddComponent<Meshes>().made = _made;
        }

        // The meshes are made for this one art, and go with it.
        sealed class Meshes : MonoBehaviour
        {
            public List<Mesh> made;
            void OnDestroy() { if (made != null) foreach (var m in made) if (m != null) MeshKit.DestroySafe(m); }
        }

        static Transform Child(Transform under, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(under, false);
            return t;
        }

        Ribbon Drawn(string name, Transform under, int order, Material mat = null)
        {
            var rib = new Ribbon(name, under, mat != null ? mat : MeshKit.Alpha, order);
            _made.Add(rib.mesh);
            rib.Begin();
            return rib;
        }

        /// <summary>A place in the void: metres from its middle towards the obsidian, and up. The obsidian is always on the foe's side.</summary>
        Vector2 In(float u, float y) => new(u * _way, y);
        static float H(int i, float seed) => Vfx.Hash(i, seed);

        /// <summary>Where the halves part at a height, with the breaks of the stone in it. Under the deck the mirror has the same line.</summary>
        static float Seam(float y)
        {
            float up = Mathf.Abs(y), s = up / .55f;
            int k = Mathf.FloorToInt(s);
            return .35f + Lean * (up - 1.4f) + .34f * (Mathf.Lerp(H(k, 3.3f), H(k + 1, 3.3f), s - k) - .5f);
        }

        void TheSeam()
        {
            var rib = Drawn("Nothing", _slit, Back);
            for (float y = -6f; y <= High; y += .25f) rib.Add(In(Seam(y) - 1.2f, y), In(Seam(y) + 1.2f, y), Black, Black);
            rib.End();
        }

        // Mirror light: white, a little colder towards the viewer, in great facets that hardly differ, each in one of the colours white is made of.
        void ThePearl()
        {
            var rib = Drawn("Light", _pearl, -980);
            // no more than a soft grey where flashes are turned down
            float dim = GameFeel.reduceFlash ? .5f : 1f;
            for (int part = 0; part < 2; part++)
            {
                rib.Break();
                for (float y = part == 0 ? 0f : -6f; y <= (part == 0 ? High : 0f) + .01f; y += .25f)
                {
                    Color c = Dim(part == 0 ? Color.Lerp(Pearl, White, Mathf.Clamp01(y / 3f)) : Color.Lerp(Shade, KMath.Hex("#8f8aa8"), Mathf.Clamp01(-y / 3.5f)));
                    rib.Add(In(-Far, y), In(Seam(y) - Slit, y), c, c);
                }
            }
            for (int i = 0; i < 34; i++)
            {
                float y = High * .72f * H(i, 21f), u = Seam(y) - 1.3f - 11f * H(i, 22f) * H(i, 23f), size = .8f + 1.9f * H(i, 24f), turn = 360f * H(i, 25f);
                Vector2 a = Corner(0f), b = Corner(118f), c = Corner(233f);
                Color tone = Dim((i % 4) switch { 0 => Ice, 1 => Rose, 2 => Shade, _ => White }), clear = tone.WithA(.05f);
                float strong = i % 4 == 2 ? .5f : .7f;
                rib.AddTriangle(In(a.x, a.y), In(b.x, b.y), In(c.x, c.y), tone.WithA(strong), clear, tone.WithA(strong * .6f));
                // and again in the deck
                rib.AddTriangle(In(a.x, -a.y * .8f), In(b.x, -b.y * .8f), In(c.x, -c.y * .8f), tone.WithA(strong * .35f), clear, tone.WithA(strong * .2f));

                Vector2 Corner(float at)
                {
                    Vector2 p = new Vector2(u, y) + KMath.Dir(turn + at) * size;
                    p.y = Mathf.Max(.02f, p.y);
                    return new Vector2(Mathf.Min(p.x, Seam(p.y) - Slit - .06f), p.y);
                }
            }
            // the broken edge: a dark line, and the prism along it
            foreach (var (off, half, c) in new[] { (.02f, .035f, KMath.Hex("#6f6a8c")), (.1f, .02f, KMath.Hex("#8fd8ef")), (.16f, .014f, KMath.Hex("#f0a8d0")) })
            {
                rib.Break();
                for (float y = -6f; y <= High; y += .25f) rib.Add(In(Seam(y) - Slit - off - half, y), In(Seam(y) - Slit - off + half, y), Dim(c), Dim(c));
            }
            Deck(rib, -Far, -1f, Dim(KMath.Hex("#8a85a6")));
            rib.End();

            Color Dim(Color c) => new(c.r * dim, c.g * dim, c.b * dim, c.a);
        }

        // Matte stone in flat plates, and the gold that holds them together.
        void TheObsidian()
        {
            var rib = Drawn("Stone", _stone, -978);
            for (int part = 0; part < 2; part++)
            {
                rib.Break();
                for (float y = part == 0 ? 0f : -6f; y <= (part == 0 ? High : 0f) + .01f; y += .25f)
                {
                    Color c = part == 0 ? Color.Lerp(Plate, Coal, Mathf.Clamp01(y / 6f)) : Color.Lerp(Coal, Black, Mathf.Clamp01(-y / 2f));
                    rib.Add(In(Seam(y) + Slit, y), In(Far, y), c, c);
                }
            }
            for (int i = 0; i < 30; i++)
            {
                float y = High * .7f * H(i, 31f), u = Seam(y) + 1.5f + 11f * H(i, 32f) * H(i, 33f), size = .8f + 1.8f * H(i, 34f), turn = 360f * H(i, 35f);
                Vector2 a = Corner(0f), b = Corner(110f), c = Corner(240f);
                Color tone = (i % 3 == 0 ? Sheen : i % 3 == 1 ? Black : Plate).WithA(.75f);
                rib.AddTriangle(In(a.x, a.y), In(b.x, b.y), In(c.x, c.y), tone, tone.WithA(.2f), tone.WithA(.5f));

                Vector2 Corner(float at)
                {
                    Vector2 p = new Vector2(u, y) + KMath.Dir(turn + at) * size;
                    p.y = Mathf.Max(.02f, p.y);
                    return new Vector2(Mathf.Max(p.x, Seam(p.y) + Slit + .06f), p.y);
                }
            }
            var glow = Drawn("Glow", _light, -975, Vfx.I != null ? Vfx.I.AddHDR(1.3f) : MeshKit.Additive);
            // the edge of the break itself was mended first
            foreach (var (half, c) in new[] { (.05f, Amber), (.026f, Gold) })
            {
                rib.Break();
                for (float y = -6f; y <= High; y += .25f) rib.Add(In(Seam(y) + Slit, y), In(Seam(y) + Slit + half * 2f, y), c, c);
            }
            for (int i = 0; i < 15; i++)
            {
                float y = .15f + .62f * i + .3f * H(i, 41f);
                Vein(rib, glow, new Vector2(Seam(y) + Slit, y), -24f + 62f * H(i, 42f) - 3f * i, 3.4f + 5f * H(i, 43f), .034f, 50 + 20 * i, 0);
            }
            Deck(rib, 1f, Far, Amber);
            rib.End();
            glow.End();
        }

        /// <summary>A line of gold in the stone: it kinks as a crack does, forks twice at the most, and thins out. The deck has it again, faintly.</summary>
        void Vein(Ribbon rib, Ribbon glow, Vector2 from, float deg, float length, float half, int seed, int deep)
        {
            const int joints = 9;
            var way = new Vector2[joints + 1];
            way[0] = from;
            int last = 0;
            for (int i = 1; i <= joints; i++)
            {
                Vector2 p = way[i - 1] + KMath.Dir(deg + 74f * (H(seed + i, 51f) - .5f)) * (length / joints * (.6f + .8f * H(seed + i, 52f)));
                if (p.y < .05f || p.x < Seam(p.y) + Slit + .05f) break;
                way[last = i] = p;
            }
            if (last < 2) return;
            Line(rib, half * 1.9f, Amber, Amber, 1f);
            Line(rib, half, Gold, deep == 0 ? Hot : Gold, 1f);
            Line(rib, half * 1.4f, Amber.WithA(.3f), Amber.WithA(.12f), -.8f);
            Line(glow, half * 5f, Gold.WithA(0f), Gold.WithA(.16f), 1f);
            if (deep >= 2) return;
            for (int i = 2; i < last; i += 3)
                if (H(seed + i, 53f) < .72f) Vein(rib, glow, way[i], deg + (H(seed + i, 54f) < .5f ? -1f : 1f) * (34f + 30f * H(seed + i, 55f)), length * .52f, half * .68f, seed * 3 + i * 7, deep + 1);

            // from its edges to its middle in two strips, so that the glow is soft; a mirrored one has a height below 0
            void Line(Ribbon r, float w, Color edge, Color core, float up)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    r.Break();
                    for (int i = 0; i <= last; i++)
                    {
                        Vector2 d = way[Mathf.Min(i + 1, last)] - way[Mathf.Max(i - 1, 0)], n = new Vector2(-d.y, d.x).normalized * (w * (1f - .92f * i / last) * side);
                        Vector2 a = way[i], b = way[i] + n;
                        r.Add(In(a.x, a.y * up), In(b.x, b.y * up), core, edge);
                    }
                }
            }
        }

        // Where the mirror of the deck begins: one thin line, broken by the seam.
        void Deck(Ribbon rib, float from, float to, Color c)
        {
            float edge = Seam(0f);
            (from, to) = from < 0f ? (from, edge - Slit - .05f) : (edge + Slit + .05f, to);
            rib.Break();
            rib.Add(In(from, .012f), In(from, -.02f), c, c);
            rib.Add(In(to, .012f), In(to, -.02f), c, c);
            rib.Break();
        }

        // =========================================================================================== every frame
        protected override void Last() => _closing = 0f;

        protected override void Frame(float open, float dt)
        {
            bool still = Kage.Art is SeveredHorizonArt { Still: true };
            if (Closing) _closing += dt;
            if (!still) _drift += dt;
            float part = Closing ? KMath.Apply(Ease.InCubic, Mathf.Clamp01((_closing - Holds) / (CloseSeconds - Holds))) : 1f - KMath.Apply(Ease.OutExpo, open);
            float air = Closing ? Mathf.Clamp01(1.9f * (1f - part)) : Mathf.Clamp01(open * (GameFeel.reduceFlash ? 1f : 4f));
            // the doors go apart along the level cut, the stage stands between them
            _pearl.localPosition = new Vector3(-_way * 11f * part, 0f, 0f);
            _stone.localPosition = new Vector3(_way * 11f * part, 0f, 0f);
            Fade(_pearl, air);
            Fade(_slit, Mathf.Clamp01(1f - part * 3f) * air);
            Fade(_stone, air);
            Fade(_light, air * (GameFeel.reduceFlash ? .4f : .78f + .22f * Mathf.Sin(_drift * 1.7f)));
            Shards(Closing ? Mathf.Clamp01(1f - part * 2.4f) : Mathf.Clamp01(open * 2f - 1f));
        }

        /// <summary>Triangles of mirror on their way into the seam from both sides, each on a lane of its own, quicker the nearer they are, and gone where it takes them.</summary>
        void Shards(float air)
        {
            _shards.Begin();
            if (air > .02f)
                for (int i = 0; i < Motes; i++)
                {
                    float side = i % 2 == 0 ? -1f : 1f, t = Mathf.Repeat(H(i, 61f) + _drift * (.085f + .07f * H(i, 62f)), 1f);
                    float y = .35f + 5.4f * H(i, 63f) + .5f * (t - .5f) * (H(i, 64f) - .5f), from = 3.2f + 5.5f * H(i, 65f);
                    float u = Seam(y) + side * from * (1f - t * t), size = (.06f + .17f * H(i, 66f) * H(i, 67f)) * Mathf.Min(1f, t * 7f) * Mathf.Min(1f, (1f - t) * 5f);
                    // with the last cut all of them are let go
                    if (Closing) y = Mathf.Max(.04f, y - 5f * _closing * _closing);
                    Vfx.TenkaiMirror(_shards, In(u, y), size, _drift * (16f + 34f * H(i, 68f)) * side + 360f * H(i, 69f), _drift * (.5f + .9f * H(i, 70f)) + i * 1.9f, side < 0f && i % 4 == 0, air);
                }
            _shards.End();
        }
    }
}
