using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The effects of Earthsplitter (docs/legendary-arts.md), asked for by name from the art (<see cref="IwakudakiCues"/>): slabs of the deck that lift and hang over the
    /// light they leave, the first slam and its gold web, the two walls of stone that run out along the deck, the second slam and the columns it brings up. The ground
    /// of another world behind them is <see cref="EarthsplitterScene"/>.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>One Earthsplitter: what it has in the air, and the slabs that wait for the first slam.</summary>
        sealed class IwaArt
        {
            public readonly IwaAir air = new();
            public readonly List<IwaSlab> slabs = new();
            public float web;                          // the seed of its web, which the second slam lights again
            public Vector2 centre;
        }

        /// <summary>A block of the deck with the heads of the columns under it still on, hanging in the air.</summary>
        sealed class IwaSlab
        {
            public Vector2 from, at, thrown;
            public float wide, high, seed, clock, flung = -1f, angle, spin;
        }

        IwaArt _iwaArt;

        IwaArt Art(bool begin = false)
        {
            if (_iwaArt == null || _iwaArt.air.cut || begin) _iwaArt = new IwaArt { web = Random.value * 50f };
            return _iwaArt;
        }

        /// <summary>The head thuds down before him: the art begins.</summary>
        internal void EarthsplitterWake(Vector2 at, float dir)
        {
            var art = Art(true);
            at.y = 0f;
            IwakudakiRipple(at, 2.6f, 0.13f, art.air);
            IwakudakiStep(at, 1f);
            IwaPrismRing(at + new Vector2(0f, -0.05f), 1.5f, 0.1f, 18, Random.value, 0.5f, IwaTilt);
        }

        /// <summary>
        /// A block <paramref name="wide"/> metres across tears out of the deck at <paramref name="at"/>, rises shaking, and hangs until the slam throws it or
        /// <paramref name="seconds"/> have gone by twice over. Light stands up out of the hole it leaves.
        /// </summary>
        internal void EarthsplitterSlab(Vector2 at, float wide, float seconds)
        {
            var art = Art();
            at.y = 0f;
            wide = Mathf.Clamp(wide, 0.35f, 1.3f);
            var slab = new IwaSlab { from = at, at = at, wide = wide, seed = Random.value * 50f, high = 0.75f + 1.15f * Random.value + 0.25f * wide };
            art.slabs.Add(slab);
            float life = Mathf.Max(1f, seconds) * 2f, before = 0f;
            IwaDustDome(at + new Vector2(0f, -0.03f), wide * 1.1f, 0.2f, 0.5f, 0f, art.air, IwaBack - 2);
            IwaStones(at + new Vector2(0f, 0.1f), Vector2.up, 30f, 2, 2.6f, 0.05f, IwaBack + 4, art.air);
            DynFx fx = null;
            fx = Dyn("EarthsplitterSlab", MeshKit.Alpha, IwaBack, life, true, (rib, u) =>
            {
                float t = u * life, dt = t - before, k = IwaLeft(art.air);
                before = t;
                if (k <= 0f || (slab.flung >= 0f && slab.clock - slab.flung > 1.4f)) { if (fx != null) fx.life = Mathf.Min(fx.life, fx.t); return; }
                slab.clock += dt;
                IwaSlabStep(slab, dt);
                float hung = slab.flung < 0f ? 1f : 1f - Mathf.Clamp01((slab.clock - slab.flung) / 0.25f), lit = Mathf.Clamp01(slab.clock * 5f) * hung * k;
                IwaHole(rib, slab.from + new Vector2(0f, 0.015f), slab.wide * 0.58f, Mathf.Clamp01(slab.clock * 12f) * k * (slab.flung < 0f ? 1f : 1f - Mathf.Clamp01((slab.clock - slab.flung - 0.6f) / 0.6f)), 0.8f * hung, slab.seed);
                IwaShaft(rib, slab.from, slab.wide * 0.4f, Mathf.Max(0.3f, slab.at.y - slab.from.y), 0.42f * lit * (0.85f + 0.15f * Mathf.Sin(slab.clock * 9f + slab.seed)));
                float size = k * (slab.flung < 0f ? 1f : 1f - Mathf.Clamp01((slab.clock - slab.flung - 0.95f) / 0.35f));
                IwaBlock(rib, slab.at, slab.wide * size, slab.angle, slab.seed, Mathf.Clamp01(1f - slab.clock * 0.35f + (slab.flung < 0f ? 0f : 0.4f)), IwaBasalt, 1f);
                // crumbs fall back out of it while it hangs
                if (slab.flung >= 0f) return;
                for (int i = 0; i < 4; i++)
                {
                    float s = Mathf.Repeat(slab.clock * 0.9f + Hash(i, slab.seed), 1f), r = 0.028f * (1f - s * 0.5f) * k, y = slab.at.y - slab.wide * 0.3f - 2.4f * s * s;
                    if (y < 0.02f) continue;
                    Vector2 p = new(slab.at.x + slab.wide * 0.7f * (Hash(i + 9, slab.seed) - 0.5f), y);
                    rib.AddTriangle(p + new Vector2(0f, r * 1.3f), p + new Vector2(-r, -r * 0.6f), p + new Vector2(r, -r), IwaBasalt.face, IwaBasalt.face, IwaBasalt.lit);
                }
            });
        }

        static void IwaSlabStep(IwaSlab s, float dt)
        {
            if (s.flung < 0f)
            {
                // it comes unwillingly: a jerk, a slow climb that shakes, then it hangs and turns a little
                float up = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(s.clock / 1.5f)), shake = 0.018f * (1f - Mathf.Clamp01(s.clock / 1.2f));
                s.at = s.from + new Vector2(shake * Mathf.Sin(s.clock * 71f + s.seed), s.high * up + 0.045f * Mathf.Sin(s.clock * 1.9f + s.seed) * up + shake * Mathf.Sin(s.clock * 53f));
                s.angle = (Hash(3, s.seed) - 0.5f) * 34f * up + 3f * Mathf.Sin(s.clock * 1.3f + s.seed * 2f);
                return;
            }
            float floor = s.wide * 0.2f;
            s.thrown.y -= 15f * dt;
            s.at += s.thrown * dt;
            s.angle += s.spin * dt;
            if (s.at.y > floor || s.thrown.y > 0f) return;
            s.at.y = floor;
            s.thrown = new Vector2(s.thrown.x * 0.45f, -s.thrown.y * 0.28f);
            s.spin *= 0.5f;
        }

        /// <summary>Light that stands up out of a hole: a pane, brightest at the deck and gone at its top. It has no glow of its own beside it.</summary>
        internal static void IwaShaft(Ribbon rib, Vector2 foot, float half, float tall, float a)
        {
            if (a <= 0.01f) return;
            Color low = IwaGold.WithA(a), high = IwaGold.WithA(0f), core = IwaHot.WithA(a);
            rib.Break();
            rib.Add(foot + new Vector2(-half, 0f), foot + new Vector2(half, 0f), low, low);
            rib.Add(foot + new Vector2(-half * 1.25f, tall), foot + new Vector2(half * 1.25f, tall), high, high);
            rib.Break();
            rib.Add(foot + new Vector2(-half * 0.45f, 0f), foot + new Vector2(half * 0.3f, 0f), core, core);
            rib.Add(foot + new Vector2(-half * 0.55f, tall * 0.7f), foot + new Vector2(half * 0.35f, tall * 0.7f), high, high);
            rib.Break();
        }

        /// <summary>
        /// A block torn out of the ground, <paramref name="wide"/> metres across its flat top at <paramref name="at"/>, turned <paramref name="angle"/> degrees: the heads of
        /// three to six columns side by side, broken off at unlike depths below. The scene's hanging monoliths are the same block, larger.
        /// </summary>
        internal static void IwaBlock(Ribbon rib, Vector2 at, float wide, float angle, float seed, float heat, in IwaRock k, float light, float deep = 1f)
        {
            if (wide < 0.04f) return;
            int n = Mathf.Clamp(Mathf.RoundToInt(3f + 2.4f * Hash(1, seed)), 3, 6);
            float half = wide * 0.62f / n;
            Vector2 up = KMath.Dir(90f + angle), right = new(up.y, -up.x);
            // from both ends to the middle, so the longest stands in front
            for (int step = 0; step < n; step++)
            {
                int i = step % 2 == 0 ? step / 2 : n - 1 - step / 2;
                float s = n == 1 ? 0f : 2f * i / (n - 1f) - 1f, len = wide * deep * (0.34f + 0.42f * (1f - s * s) + 0.24f * Hash(i + 5, seed));
                Vector2 top = at + right * (s * (wide * 0.5f - half * 0.6f)) + up * (wide * 0.03f * (Hash(i + 9, seed) - 0.5f));
                IwaPrism(rib, top - up * len, up, half * (0.95f + 0.2f * Hash(i + 14, seed)), len, 14f + 9f * i, seed + i, k, light, 0.45f, 0.36f);
                if (heat > 0.04f && step >= n - 2) IwaVein(rib, top - up * (len * 0.96f), up, half, len * 0.8f, heat, seed + i);
            }
        }

        /// <summary>He pushes off: the deck under him gives.</summary>
        internal void EarthsplitterLeap(Vector2 at, float dir)
        {
            var art = Art();
            at.y = 0f;
            IwakudakiRipple(at, 2.2f, 0.16f, art.air);
            IwaDustDome(at + new Vector2(0f, -0.06f), 1.4f, 0.3f, 0.6f, 0f, art.air);
            IwaDeckWeb(at + new Vector2(0f, -0.07f), 0.8f, 7, 0.9f, art.air, 0.08f);
        }

        /// <summary>
        /// The first slam: the web of light runs out over the whole deck and stays, a crown of stone breaks up behind the foe, and every slab that hung is thrown away
        /// from <paramref name="at"/>.
        /// </summary>
        internal void EarthsplitterSlam(Vector2 at, float dir, float radius)
        {
            var art = Art();
            at.y = 0f;
            art.centre = at;
            foreach (var s in art.slabs)
            {
                if (s.flung >= 0f) continue;
                float side = s.at.x >= at.x ? 1f : -1f, near = 1f - Mathf.Clamp01(Mathf.Abs(s.at.x - at.x) / 5f);
                s.flung = s.clock;
                s.thrown = new Vector2(side * (3.2f + 3.4f * near + Random.value), 2.2f + 3f * near + 1.4f * Random.value);
                s.spin = -side * Random.Range(160f, 330f);
            }
            art.slabs.Clear();
            IwaFootprint(at, 0.85f);
            IwaArtWeb(art, at, 3.3f, 1f, 2.1f);
            IwaDentStand(at + new Vector2(0f, -0.11f), 0.95f, 1.9f, art.air);
            IwaRing("EarthsplitterSlam", at, 1.35f, 7, 4, 1.5f, 0.34f, 30f, 0.26f, dir, art.air);
            IwaDustDome(at + new Vector2(0f, -0.1f), 2.7f, 0.5f, 0.85f, 0f, art.air);
            IwaStones(at + new Vector2(0f, 0.2f), Vector2.up, 55f, 8, 6.4f, 0.105f, IwaNear + 2, art.air);
        }

        // The web of the art. The second slam draws the same one again, further out and white-hot.
        void IwaArtWeb(IwaArt art, Vector2 at, float radius, float heat, float life)
        {
            float seed = art.web;
            IwaDraw("EarthsplitterWeb", IwaFloor, life, art.air, (rib, t) =>
            {
                float shut = Mathf.Clamp01((t - life * 0.72f) / (life * 0.28f));
                IwaWeb(rib, at + new Vector2(0f, -0.11f), radius, 11, KMath.Apply(Ease.OutExpo, Mathf.Clamp01(t / 0.2f)), (0.4f + 0.6f * Mathf.Clamp01(t / 0.14f)) * (1f - KMath.Apply(Ease.InQuad, shut)) * IwaLeft(art.air),
                    Mathf.Clamp01(heat * (1.15f - 0.75f * t / life)), seed, 0.125f);
            });
            // and light stands in it for a moment
            IwaDraw("EarthsplitterShafts", IwaBack - 6, 0.75f, art.air, (rib, t) =>
            {
                float u = t / 0.75f, a = Mathf.Clamp01(t / 0.06f) * (1f - KMath.Apply(Ease.OutQuad, u)) * IwaLeft(art.air);
                for (int i = 0; i < 8; i++)
                {
                    float x = radius * 0.86f * ((i + 0.5f * Hash(i, seed)) / 7.5f * 2f - 1f);
                    IwaShaft(rib, new Vector2(at.x + x, 0f), 0.05f + 0.1f * Hash(i + 4, seed), (1.3f + 1.5f * Hash(i + 8, seed)) * (0.6f + 0.6f * u), 0.5f * a);
                }
            });
        }

        /// <summary>
        /// A wave along the deck both ways from <paramref name="at"/>, <paramref name="reach"/> metres: a wall of short columns that stands up where it passes and goes down
        /// again behind it, the crack that drives it, the stones it throws and the dust it rolls before it.
        /// </summary>
        internal void EarthsplitterWave(Vector2 at, float reach)
        {
            var art = Art();
            at.y = 0f;
            const float pitch = 0.33f, stand = 0.34f, WavePace = EarthsplitterArt.WavePace * 60f;
            float run = reach / WavePace, tall = 0.55f + 0.05f * reach, seed = Random.value * 50f;
            int n = Mathf.Clamp(Mathf.RoundToInt(reach / pitch), 4, 24);
            System.Action<Ribbon, float, bool> wall = (rib, t, near) =>
            {
                float k = IwaLeft(art.air);
                for (int i = n - 1; i >= 0; i--)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        // the wall stands up where the art's front strikes, on the frame it does
                        float s = (i + 0.8f) / n, when = run * s, u = (t - when) / stand;
                        if (u <= 0f || u >= 1f) continue;
                        int id = i * 4 + (side > 0 ? 1 : 0) + (near ? 2 : 0);
                        float h = tall * (near ? 0.34f : 1f) * (0.65f + 0.6f * Hash(id, seed)) * (1f - 0.4f * s) * k, up = u < 0.28f ? KMath.Apply(Ease.OutBack, u / 0.28f) : 1f - KMath.Apply(Ease.InQuad, (u - 0.28f) / 0.72f);
                        var c = new IwaColumn
                        {
                            foot = new Vector2(at.x + side * reach * s, near ? -0.13f : 0.05f), lean = side * (16f + 12f * Hash(id + 7, seed)), half = pitch * (0.4f + 0.12f * Hash(id + 3, seed)), len = h,
                            turn = 10f + 40f * Hash(id + 5, seed), seed = seed + id, drums = 2,
                        };
                        IwaHole(rib, c.foot, c.half * 1.3f, Mathf.Clamp01(u * 8f) * Mathf.Clamp01((1f - u) * 4f), 1f - u * 1.3f, c.seed);
                        IwaPillar(rib, c, up, -1f, Mathf.Clamp01(1.15f - u * 1.3f), IwaBasalt, side);
                    }
            };
            float life = run + stand + 0.05f;
            IwaDraw("EarthsplitterWave", IwaBack + 2, life, art.air, (rib, t) => wall(rib, t, false));
            IwaDraw("EarthsplitterWaveNear", IwaNear - 1, life, art.air, (rib, t) => wall(rib, t, true));
            IwaDraw("EarthsplitterBand", IwaFloor + 6, life + 0.35f, art.air, (rib, t) =>
            {
                // the crack that runs under it: open where the wall is, closed behind
                float head = Mathf.Clamp01(t / run), tail = Mathf.Clamp01(head - 0.5f + Mathf.Clamp01((t - run) / 0.4f) * 0.5f);
                for (int side = -1; side <= 1; side += 2)
                    IwaFissure(rib, at + new Vector2(0f, -0.05f), side > 0 ? 0f : 180f, reach * 1.02f, 0.2f, head, IwaLeft(art.air) * (1f - Mathf.Clamp01((t - run - stand) / 0.35f)), 0.95f, seed + side, tail);
            });
            for (int side = -1; side <= 1; side += 2)
            {
                IwaDustRoll(at, side, reach, run, art.air);
                IwaStones(at + new Vector2(side * reach * 0.45f, 0.15f), new Vector2(side * 0.5f, 1f), 26f, 3, 4.6f, 0.085f, IwaNear + 2, art.air);
            }
        }

        /// <summary>The roll of dust in front of a wave: it runs with it, and lies down where it ends.</summary>
        void IwaDustRoll(Vector2 at, float side, float reach, float run, IwaAir air)
        {
            float seed = Random.value * 50f, life = run + 0.42f;
            IwaDraw("EarthsplitterDust", IwaNear + 4, life, air, (rib, t) =>
            {
                float s = Mathf.Clamp01(t / run), x = s, after = Mathf.Clamp01((t - run) / 0.42f), k = IwaLeft(air) * (1f - KMath.Apply(Ease.InQuad, after));
                for (int pass = 0; pass < 3; pass++)
                    for (int i = 0; i < 6; i++)
                    {
                        float r = (0.2f - 0.024f * i) * (0.75f + 0.5f * Hash(i, seed)) * Mathf.Min(1f, 0.3f + s * 2f) * k;
                        if (r < 0.012f) continue;
                        Vector2 c = new(at.x + side * (reach * x + 0.2f - 0.19f * i * (0.4f + x)), -0.1f + r * (0.55f + 0.25f * Mathf.Sin(t * 26f - i * 1.4f)));
                        if (pass == 0) IwaLobe(rib, c, r, -0.12f, IwaDustDeep);
                        else if (pass == 1) IwaLobe(rib, c + new Vector2(side * r * 0.03f, r * 0.02f), r * 0.9f, -0.12f, IwaDustLit);
                        else IwaLobe(rib, c + new Vector2(-side * r * 0.09f, -r * 0.13f), r * 0.84f, -0.12f, IwaDust);
                    }
            });
        }

        /// <summary>
        /// The second slam: columns twice his height march out from <paramref name="at"/> both ways, the web is white again, the ring of the Legendary tier runs out along the
        /// deck. They stand a moment and all come down.
        /// </summary>
        internal void EarthsplitterFinal(Vector2 at, float dir)
        {
            var art = Art();
            at.y = 0f;
            IwaFootprint(at, 1.15f);
            IwaArtWeb(art, at, 4.6f, 1.15f, 1.7f);
            IwaDentStand(at + new Vector2(0f, -0.12f), 1.25f, 1.6f, art.air);
            const int each = 5;
            var cols = new IwaColumn[each * 2 + 1];
            int n = 0;
            // the far ends first, so the tallest stand in front of them
            for (int i = each; i >= 1; i--)
                for (int side = -1; side <= 1; side += 2)
                    cols[n++] = new IwaColumn
                    {
                        foot = at + new Vector2(side * (0.28f + 0.72f * i), 0.05f + 0.05f * (i % 2)), lean = side * (7f + 5.5f * i), half = (0.33f - 0.03f * i) * Random.Range(0.92f, 1.1f),
                        len = (3.3f - 0.46f * i) * Random.Range(0.9f, 1.1f), turn = Random.Range(8f, 52f), seed = Random.value * 50f, delay = 0.012f + 0.038f * i, drums = 6 - i / 2,
                    };
            cols[n] = new IwaColumn { foot = at + new Vector2(-dir * 0.1f, 0.14f), lean = -dir * 3f, half = 0.36f, len = 3.2f, turn = 24f, seed = Random.value * 50f, delay = 0f, drums = 6 };
            IwaColumns("EarthsplitterFinal", cols, IwaBack, 0.42f, dir, art.air);
            IwaRing("EarthsplitterFinalNear", at, 2f, 0, 6, 0f, 0.36f, 30f, 0.3f, dir, art.air);
            IwaDustDome(at + new Vector2(0f, -0.1f), 3.8f, 0.62f, 1f, 0f, art.air);
            IwaDustRoll(at, 1f, 5.5f, 0.6f, art.air);
            IwaDustRoll(at, -1f, 5.5f, 0.6f, art.air);
            IwaStones(at + new Vector2(0f, 0.3f), Vector2.up, 62f, 11, 7.6f, 0.12f, IwaNear + 2, art.air);
            float hue = Random.value;
            IwaPrismRing(at + new Vector2(0f, -0.08f), 5.2f, 0.17f, 34, hue, 0.62f, IwaTilt * 0.8f);
            IwaPrismRing(at + new Vector2(0f, 1f), 1.35f, 0.085f, 16, hue, 0.46f, 1f);
        }

        /// <summary>The art is over (<paramref name="cut"/>: broken off, and all it has in the air goes within eight frames).</summary>
        internal void EarthsplitterClear(bool cut)
        {
            if (_iwaArt == null) return;
            if (cut) _iwaArt.air.cut = true;
            else
                foreach (var s in _iwaArt.slabs)
                    if (s.flung < 0f) { s.flung = s.clock; s.thrown = Vector2.zero; s.spin = 0f; }        // no slam came: what still hangs falls
            _iwaArt.slabs.Clear();
            if (cut) IwaDraw("EarthsplitterGone", IwaFloor, 0.14f, null, IwaFade(_iwaArt.air));
            else _iwaArt = null;
        }

        // Runs the air of a broken-off art out, on the clock of the effects themselves.
        static System.Action<Ribbon, float> IwaFade(IwaAir air)
        {
            float last = 0f;
            return (rib, t) => { air.Tick(t - last); last = t; };
        }
    }
}
