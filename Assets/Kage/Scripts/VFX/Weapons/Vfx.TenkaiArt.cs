using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The effects of Severed Horizon (docs/weapon-moves/tenkai.md), in the black, the gold and the pearl of both swords (docs/weapon-vfx/tenkai.md): the tear behind the foe from
    /// the deck to the sky, gold on the side he struck it from and white on the other, as his rift is in a fight (<see cref="RiftFx"/>); the black hole it opens into; and how it
    /// is shorn in two and shuts. The cuts of two rails and the mirror shards are in Vfx.TenkaiArtCuts.cs, the void behind it all is <see cref="SeveredHorizonScene"/>.
    /// </summary>
    public partial class Vfx
    {
        static readonly Color TenkaiInk = KMath.Hex("#07040b"), TenkaiSlate = KMath.Hex("#2b2534"), TenkaiGold = KMath.Hex("#ffc63f"), TenkaiAmber = KMath.Hex("#c47a12"), TenkaiHot = KMath.Hex("#fff3c4"),
            TenkaiWhite = KMath.Hex("#fdfcff"), TenkaiShade = KMath.Hex("#b9b6d6"), TenkaiLilac = KMath.Hex("#8f86b8"), TenkaiIce = KMath.Hex("#9fe6ff"), TenkaiRose = KMath.Hex("#ffb4dc");

        /// <summary>
        /// One Severed Horizon, told by the art what it is at (<see cref="SeveredHorizonArt"/>); the layers only read it. Everything in it goes by the art's own frames, so that
        /// hit-stop holds it and slow motion stretches it.
        /// </summary>
        internal sealed class TenkaiCast
        {
            public float side = 1f, deck, x;
            /// <summary>The frame of the art, with its fraction, and the seconds the shards have been on their way.</summary>
            public float frame, drift;
            /// <summary>The frames it was torn and shorn on, below 0 until then.</summary>
            public float torn = -1f, shorn = -1f;
            /// <summary>Half the width of the tear, the radius of the black hole in it and the height of its middle: as they are, and as they will be.</summary>
            public float half, hole, high = 1.75f, toHalf, toHole, toHigh = 1.75f;
            public readonly TenkaiRail[] rails = new TenkaiRail[6];
            public readonly TenkaiSpray[] sprays = new TenkaiSpray[8];
            public int railed, sprayed;
            public bool cut, over;
            /// <summary>What is left of it, 1 to 0: an art broken off is out of the air in six frames.</summary>
            public float Left { get; private set; } = 1f;

            public Vector2 Heart => new(x, deck + high);

            internal void Run(float dt) { if (cut) Left = Mathf.Max(0f, Left - dt * 10f); }

            /// <summary>One drawn frame, <paramref name="dt"/> 0 while nothing may move.</summary>
            public void Go(float dt)
            {
                drift += dt;
                float near = 1f - Mathf.Exp(-dt * 9f);
                half = Mathf.Lerp(half, toHalf, near);
                hole = Mathf.Lerp(hole, toHole, near);
                high = Mathf.Lerp(high, toHigh, near);
            }
        }

        /// <summary>How high the tear goes: past the top of the picture.</summary>
        const float TenkaiSky = 7.6f;
        /// <summary>Frames after the last cut until the halves begin to run together, and until they are one point.</summary>
        const float TenkaiParts = 7f, TenkaiMeets = SeveredHorizonArt.Point - SeveredHorizonArt.Close;

        static float TenkaiLight => GameFeel.reduceFlash ? .4f : 1f;
        static float TenkaiOut(float t) => KMath.Apply(Ease.OutExpo, Mathf.Clamp01(t));

        // =====================================================================================
        //  WHAT THE ART CALLS
        // =====================================================================================
        /// <summary>The effects of one art. They draw themselves until the art says it is over, or for as long as they are left of when it is cut.</summary>
        internal TenkaiCast TenkaiArtBegin(Fighter f, float side, float x)
        {
            var c = new TenkaiCast { side = side, x = x, deck = f.rig.groundY };
            int behind = BehindBoth(f, 30);
            void Layer(string name, Material mat, int order, System.Action<Ribbon, TenkaiCast> draw) => Track(name, mat, order, 60f, (rib, u) =>
            {
                if (c.over || c.Left <= 0f) return false;
                draw(rib, c);
                return true;
            });
            Layer("Tenkai art, light", AddHDR(1.6f), behind - 2, TenkaiHalo);
            // the first of the dark layers keeps the time of a cut
            Layer("Tenkai art, tear", MeshKit.Alpha, behind, (rib, cast) =>
            {
                cast.Run(Mathf.Clamp(Time.unscaledDeltaTime, 1f / 240f, .05f));
                TenkaiOrbit(rib, cast, false);
                TenkaiTower(rib, cast);
                TenkaiOrbit(rib, cast, true);
            });
            Layer("Tenkai art, near shards", MeshKit.Alpha, Order + 36, (rib, cast) => TenkaiRound(rib, cast, true));
            Layer("Tenkai art, rails", MeshKit.Alpha, Order + 52, (rib, cast) =>
            {
                TenkaiRails(rib, cast);
                TenkaiSprays(rib, cast);
                TenkaiOnePoint(rib, cast);
            });
            return c;
        }

        /// <summary>Both swords are in the deck, and the air behind the foe tears from there up.</summary>
        internal void TenkaiArtTear(TenkaiCast c)
        {
            if (c == null) return;
            c.torn = c.frame = Mathf.Max(c.frame, SeveredHorizonArt.Breach);
            c.half = .1f;
            c.toHalf = .36f;
            TenkaiArtSpray(c, new Vector2(c.x - c.side * SeveredHorizonArt.Behind, c.deck + .05f), 90f, 62f, 13, 2.7f, .12f, 30f);
        }

        internal void TenkaiArtWiden(TenkaiCast c, float half, float hole)
        {
            if (c != null) (c.toHalf, c.toHole) = (half, hole);
        }

        /// <summary>He has come out of it: it draws itself together at the height of the last cut.</summary>
        internal void TenkaiArtGather(TenkaiCast c)
        {
            if (c != null) (c.toHalf, c.toHole, c.toHigh) = (.46f, .82f, 1.12f);
        }

        /// <summary>The last cut, level through everything: the tear is in two halves that slip past each other and run into one point, and that bursts.</summary>
        internal void TenkaiArtSever(TenkaiCast c, Vector2 at)
        {
            if (c == null) return;
            c.shorn = SeveredHorizonArt.Close;
            c.high = c.toHigh = at.y - c.deck;
            TenkaiArtRails(c, at, c.side > 0f ? 0f : 180f, .15f, .36f, 14f);
            TenkaiArtSpray(c, c.Heart, 90f, 180f, 30, 3.9f, .15f, 34f, TenkaiMeets);
            TenkaiArtSpray(c, at, c.side > 0f ? 0f : 180f, 40f, 12, 3.2f, .1f, 24f);
        }

        internal void TenkaiArtEnd(TenkaiCast c, bool cut)
        {
            if (c == null) return;
            if (cut) c.cut = true;
            else c.over = true;
        }

        // =====================================================================================
        //  THE TEAR
        // =====================================================================================
        /// <summary>Half the width of the tear at a height, on one side of it: wide about its middle, drawn out above, in teeth that are not the same on both sides.</summary>
        static float TenkaiEdge(TenkaiCast c, float y, float side)
        {
            float up = y - c.deck, s = up / .21f, off = (up - c.high) / 1.9f, seed = side < 0f ? 3.7f : 8.3f;
            int k = Mathf.FloorToInt(s);
            float tooth = Mathf.Lerp(Hash(k, seed), Hash(k + 1, seed), s - k) * 2f - 1f;
            return c.half * c.Left * (.4f + .6f * Mathf.Exp(-off * off)) * Mathf.Lerp(.55f, 1f, Mathf.Clamp01(up / .5f)) * Mathf.Clamp01((TenkaiSky - up) / 1.8f) * (1f + .4f * tooth);
        }

        /// <summary>
        /// The whole tear in four passes, the widest first. Above and below its middle it is two pieces: until the last cut they stand on each other, after it each slips its own
        /// way, and then both run in.
        /// </summary>
        static void TenkaiTower(Ribbon r, TenkaiCast c)
        {
            TenkaiRound(r, c, false);
            if (c.torn < 0f) { TenkaiOmen(r, c); return; }
            float age = c.frame - c.torn, since = c.shorn < 0f ? -1f : c.frame - c.shorn;
            if (since >= TenkaiMeets) return;
            float grown = TenkaiOut((age + 1.5f) / 10f), top = c.deck + TenkaiSky * grown, heart = c.deck + c.high;
            float run = since < 0f ? 0f : KMath.Apply(Ease.InCubic, Mathf.Clamp01((since - TenkaiParts) / (TenkaiMeets - TenkaiParts)));
            float slip = since < 0f ? 0f : .44f * TenkaiOut((since + 1f) / 5f) * (1f - run), gap = since < 0f ? 0f : (.07f + .1f * TenkaiOut(since / 5f)) * (1f - run);
            float burns = .012f * Mathf.Sin(c.drift * 4.2f) + .05f * Mathf.Max(0f, 1f - age / 12f);
            Color near = TenkaiGold, far = TenkaiWhite;
            TenkaiSplitDeck(r, c, grown * (1f - run));
            if (since < 0f) TenkaiCracks(r, c, grown);
            Pass(-1f, 1f, .085f + burns, TenkaiInk);
            Pass(-1f, 0f, .055f + burns, near);
            Pass(0f, 1f, .055f + burns, far);
            Pass(-1f, 0f, .02f, TenkaiHot);
            Pass(0f, 1f, .02f, TenkaiIce);
            Pass(-1f, 1f, 0f, TenkaiInk);

            // from the one lip (-1) to the other (1); near is always his side
            void Pass(float a, float b, float rim, Color col)
            {
                rim *= (1f - .5f * run) * c.Left;
                Half(Mathf.Lerp(c.deck, heart, run), Mathf.Min(heart, top), -1f);
                if (top > heart) Half(heart, Mathf.Lerp(top, heart, run), 1f);

                void Half(float lo, float hi, float up)
                {
                    Vector2 off = new(c.side * slip * up, gap * up);
                    if (hi - lo > .03f)
                    {
                        int n = Mathf.Clamp(Mathf.CeilToInt((hi - lo) / .16f), 2, 46);
                        r.Break();
                        for (int i = 0; i <= n; i++)
                        {
                            float y = Mathf.Lerp(lo, hi, i / (float)n), thin = 1f - .55f * run;
                            float l = a < 0f ? -TenkaiEdge(c, y, -1f) * thin - rim : 0f, h = b > 0f ? TenkaiEdge(c, y, 1f) * thin + rim : 0f;
                            r.Add(new Vector2(c.x + c.side * l, y) + off, new Vector2(c.x + c.side * h, y) + off, col, col);
                        }
                    }
                    float radius = c.hole * (1f - run) * grown * c.Left;
                    if (radius < .05f) return;
                    radius += rim * 1.25f;
                    const int seg = 18;
                    r.Break();
                    for (int i = 0; i <= seg; i++)
                    {
                        // even steps round the rim, not across it
                        float turn = Mathf.Lerp(a < 0f ? 180f : 90f, b > 0f ? 0f : 90f, i / (float)seg) * Mathf.Deg2Rad;
                        Vector2 p = new Vector2(c.x + c.side * Mathf.Cos(turn) * radius, heart) + off;
                        r.Add(p, p + new Vector2(0f, up * Mathf.Sin(turn) * radius), col, col);
                    }
                }
            }
        }

        /// <summary>Before it tears: two hairs of light side by side, from the deck up, where it will be.</summary>
        static void TenkaiOmen(Ribbon r, TenkaiCast c)
        {
            float t = Mathf.Clamp01((c.frame - SeveredHorizonArt.Rear) / (SeveredHorizonArt.Breach - SeveredHorizonArt.Rear));
            if (t <= 0f) return;
            float top = c.deck + 3.4f * t * t;
            for (int s = -1; s <= 1; s += 2)
            {
                float x = c.x + c.side * s * Mathf.Lerp(.09f, .035f, t), w = .012f * t * c.Left;
                Vector2 a = new(x, c.deck), b = new(x, top);
                TenkaiLens(r, a, b, w + .01f, TenkaiInk);
                TenkaiLens(r, a, b, w, s < 0 ? TenkaiGold : TenkaiWhite);
            }
        }

        /// <summary>The deck at its foot is parted both ways: gold to his side, white to the other.</summary>
        static void TenkaiSplitDeck(Ribbon r, TenkaiCast c, float open)
        {
            float w = .05f * open * c.Left;
            if (w < .004f) return;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector2 a = new(c.x - c.side * s * .25f, c.deck + .03f), b = new(c.x + c.side * s * (s < 0 ? 2.1f : 1.5f) * open, c.deck + .03f);
                TenkaiLens(r, a, b, w + .02f, s < 0 ? TenkaiGold : TenkaiWhite);
                TenkaiLens(r, a, b, w, TenkaiInk);
            }
        }

        /// <summary>The cracks that run out of it into the air, gold before it and pale behind it.</summary>
        static void TenkaiCracks(Ribbon r, TenkaiCast c, float grown)
        {
            for (int i = 0; i < 12; i++)
            {
                float up = .35f + .52f * i + .2f * Hash(i, 2.1f), side = i % 2 == 0 ? -1f : 1f, y = c.deck + up;
                float open = Mathf.Clamp01(grown * 1.6f - up / TenkaiSky) * c.Left;
                if (open <= .05f) continue;
                float off = y - c.Heart.y, round = c.hole * c.hole - off * off, edge = Mathf.Max(TenkaiEdge(c, y, side), round > 0f ? Mathf.Sqrt(round) : 0f);
                Vector2 a = new(c.x + c.side * side * edge * .96f, y), b = a + new Vector2(c.side * side * (.34f + .6f * Hash(i, 5.3f)), .5f * (Hash(i, 7.9f) - .25f)) * open;
                TenkaiJag(r, a, b, i, 5, .07f, .034f * open, TenkaiInk);
                TenkaiJag(r, a, b, i, 5, .07f, .017f * open, side < 0f ? TenkaiGold : TenkaiWhite);
            }
        }

        // =====================================================================================
        //  THE BLACK HOLE
        // =====================================================================================
        /// <summary>What goes round it: two rails again, the black one with its gold and the white one, and nothing between them. The far side is drawn before the hole, the near one after it.</summary>
        static void TenkaiOrbit(Ribbon r, TenkaiCast c, bool near)
        {
            float open = Mathf.Clamp01(c.hole / .5f) * c.Left * (c.shorn < 0f ? 1f : 1f - Mathf.Clamp01((c.frame - c.shorn) / 4f));
            if (open <= .04f) return;
            for (int rail = 0; rail < 2; rail++)
            {
                float rx = (c.hole * 1.62f + .1f) * (rail == 0 ? 1f : 1.24f), half = (.03f + .026f * c.hole) * open;
                Arc(half + .014f, rail == 0 ? TenkaiLilac : TenkaiInk, 0f);
                Arc(half, rail == 0 ? TenkaiInk : TenkaiWhite, 0f);
                Arc(half * .3f, rail == 0 ? TenkaiGold : TenkaiRose, rail == 0 ? 0f : half * .45f);

                void Arc(float w, Color col, float shift)
                {
                    const int seg = 30;
                    r.Break();
                    for (int i = 0; i <= seg; i++)
                    {
                        float a = (near ? 180f : 0f) + 180f * i / seg;
                        // thickest where it comes round before the hole, thin at both sides
                        float full = w * (.35f + .65f * Mathf.Sin(Mathf.PI * i / seg)) * (near ? 1.15f : .8f);
                        Vector2 d = KMath.Dir(a), p = new(d.x * (rx + shift), d.y * (rx + shift) * .24f), n = new Vector2(d.x * .24f, d.y).normalized;
                        r.Add(c.Heart + Lean(p - n * full), c.Heart + Lean(p + n * full), col, col);
                    }
                }
            }
            Vector2 Lean(Vector2 v) => KMath.Rot(v, 15f * c.side);
        }

        /// <summary>The mirror shards on their way round it, slowly inwards. They come one after the other, and with the last cut all of them are drawn in.</summary>
        static void TenkaiRound(Ribbon r, TenkaiCast c, bool near)
        {
            const int count = 18;
            float since = c.shorn < 0f ? 0f : c.frame - c.shorn;
            if (c.torn < 0f || since >= TenkaiMeets) return;
            float drawn = 1f - KMath.Apply(Ease.InCubic, Mathf.Clamp01(since / TenkaiMeets));
            for (int i = 0; i < count; i++)
            {
                float come = Mathf.Clamp01((c.frame - SeveredHorizonArt.Gone - 4f - 4.5f * i) / 14f);
                if (come <= 0f) break;
                float turn = 360f * Hash(i, 11.3f) + c.drift * (58f + 50f * Hash(i, 12.7f)), way = Mathf.Repeat(Hash(i, 13.1f) + c.drift * .09f, 1f);
                Vector2 d = KMath.Dir(turn);
                if (d.y < 0f != near) continue;
                float far = (Mathf.Max(.35f, c.hole) * (1.35f + 1.35f * (1f - way)) + .3f) * drawn;
                float size = (.07f + .11f * Hash(i, 14.9f)) * come * Mathf.Sin(Mathf.PI * Mathf.Clamp(way, .06f, .94f)) * (near ? 1.15f : .85f) * c.Left * Mathf.Min(1f, .3f + drawn);
                Vector2 p = c.Heart + KMath.Rot(new Vector2(d.x * far, d.y * far * .36f + .5f * (Hash(i, 15.3f) - .5f) * drawn), 15f * c.side);
                TenkaiMirror(r, p, size, turn * 1.7f, c.drift * (1.3f + Hash(i, 16.1f)) + i, i % 4 == 3, 1f);
            }
        }

        /// <summary>The light along both lips and round the hole.</summary>
        static void TenkaiHalo(Ribbon r, TenkaiCast c)
        {
            if (c.torn < 0f || c.shorn >= 0f) return;
            float age = c.frame - c.torn, a = (.2f + .5f * Mathf.Max(0f, 1f - age / 10f)) * TenkaiLight * c.Left, top = TenkaiSky * TenkaiOut((age + 1.5f) / 10f);
            for (int s = -1; s <= 1; s += 2)
            {
                Color lit = s < 0 ? TenkaiGold : TenkaiWhite;
                r.Break();
                for (int i = 0; i <= 20; i++)
                {
                    float y = c.deck + top * i / 20f, edge = TenkaiEdge(c, y, s), fade = a * Mathf.Min(1f, (20 - i) / 5f);
                    r.Add(new Vector2(c.x + c.side * s * edge, y), new Vector2(c.x + c.side * s * (edge + .42f), y), lit.WithA(fade), lit.WithA(0f));
                }
                if (c.hole < .08f) continue;
                r.Break();
                for (int i = 0; i <= 20; i++)
                {
                    Vector2 d = KMath.Dir(-90f + 180f * i / 20f);
                    d.x *= s * c.side;
                    r.Add(c.Heart + d * (c.hole * .96f), c.Heart + d * (c.hole * 1.4f + .12f), lit.WithA(a * 1.2f), lit.WithA(0f));
                }
            }
        }
    }
}
