using Kage.CombatLab;
using UnityEngine;
using static Kage.ActOnePlaces;
using static Kage.AkariInk;

namespace Kage
{
    // What his iron does: the wake of the bar, the blow, the deck under it, the toll and the shadow of the gate. Dark iron with one lip of brass, an ink edge round everything, and nothing that stands up in
    // the air by itself.
    public partial class Vfx
    {
        internal static readonly Color GateInk = KMath.Hex("#171114"), GateIron = KMath.Hex("#3A3239"), GateSteel = KMath.Hex("#6A5D61"), GateBrass = KMath.Hex("#D79B39");
        static readonly Color GateGold = KMath.Hex("#FFE9AE"), GateEarth = KMath.Hex("#956437"), GateWood = KMath.Hex("#7E5B34"), GateBark = KMath.Hex("#4B3420"), GateDustLit = KMath.Hex("#C79A57");

        static Color Thin(Color c, float a) { c.a *= a; return c; }

        // ---------------------------------------------------------------- the tell: a glint of brass along the bar to its shoe
        /// <summary><paramref name="u"/> 0 at the grip, 1 at the shoe. A short light with a tail, no wider than the bar it lies on.</summary>
        static void GateGlide(Ribbon r, Vector2 grip, Vector2 shoe, float u, float size)
        {
            float run = Vector2.Distance(grip, shoe);
            if (run < .1f || u <= 0f) return;
            float head = Mathf.Lerp(.12f, 1f, u), tail = Mathf.Max(.05f, head - .72f / run);
            Vector2 a = Vector2.Lerp(grip, shoe, tail), b = Vector2.Lerp(grip, shoe, head);
            WardenInk.Start();
            for (int i = 0; i <= 6; i++)
            {
                float t = i / 6f, w = size * Mathf.Pow(t, .7f) * (i == 6 ? .72f : 1f);
                WardenInk.To(Vector2.Lerp(a, b, t), w * .72f, w * .42f);
            }
            WardenInk.Lay(r, -1, 1, .021f, GateInk, GateInk);
            WardenInk.Lay(r, -1, 1, 0, GateBrass, GateBrass);
            WardenInk.Lay(r, -.62f, .3f, 0, GateGold, GateGold);
        }

        // ---------------------------------------------------------------- iron on a body
        /// <summary>The mark of a dull weight: a flat lens of brass across the way of the blow, and three chips of iron driven on by it.</summary>
        internal void GateClash(Vector2 p, Vector2 d, float size)
        {
            d = d.sqrMagnitude > .001f ? d.normalized : Vector2.right;
            Vector2 n = new(-d.y, d.x);
            if (n.y < 0) n = -n;
            Dyn("GonryuIron", MeshKit.Alpha, Order + 52, .2f, false, (r, u) =>
            {
                float open = Mathf.Min(1f, u * 5f + .55f), e = 1f - u, go = 1f - e * e;
                // a dent, not an arc: short, thick in the middle, blunt at its corners
                if (u < .55f)
                {
                    WardenInk.Start();
                    for (int i = 0; i <= 6; i++)
                    {
                        float t = i / 3f - 1f, w = size * .3f * (i is 0 or 6 ? .1f : i is 1 or 5 ? .62f : 1f) * (1f - u * 1.7f);
                        WardenInk.To(p + n * (t * size * .66f * open) + d * (size * (.1f + .16f * go) * (1f - .7f * t * t)), w * .7f, w * .9f);
                    }
                    WardenInk.Lay(r, -1, 1, .034f, GateInk, GateInk);
                    WardenInk.Lay(r, -1, 1, 0, GateBrass, GateBrass);
                    WardenInk.Lay(r, -.6f, .6f, 0, GateGold, GateGold);
                }
                for (int i = -1; i <= 1; i++)
                {
                    Vector2 way = KMath.Rot(d, i * 37f + 9f), side = new(-way.y, way.x);
                    Vector2 at = p + way * (size * (.42f + go * (.85f + .35f * Hash(i + 3, 2)))) + Vector2.down * (.3f * u * u);
                    float l = size * (.36f + .12f * Hash(i + 2, 5)) * Mathf.Sqrt(e), w = l * .42f;
                    WardenInk.Plate(r, at - way * l - side * w * .5f, at + way * l * 1.12f - side * w * 1.1f, at + way * l * .95f + side * w * 1.16f, at - way * l + side * w * .5f, GateInk, GateInk);
                    WardenInk.Plate(r, at - way * l * .76f - side * w * .26f, at + way * l * .82f - side * w * .74f, at + way * l * .72f + side * w * .1f, at - way * l * .76f, GateSteel, GateSteel);
                    WardenInk.Plate(r, at - way * l * .76f + side * w * .1f, at + way * l * .72f + side * w * .2f, at + way * l * .7f + side * w * .76f, at - way * l * .76f + side * w * .26f, GateBrass, GateBrass);
                }
            });
        }

        // ---------------------------------------------------------------- gold studs, from his boards
        static void GateStud(Ribbon r, Vector2 p, float size, float turn)
        {
            float w = size * (.32f + .68f * Mathf.Abs(Mathf.Cos(turn)));
            Disc(r, p, w, size, GateInk, GateInk, 8);
            Disc(r, p, w * .76f, size * .76f, GateBrass, GateEarth, 8);
            Disc(r, p + new Vector2(-w * .18f, size * .25f), w * .48f, size * .29f, GateGold, GateBrass, 6);
        }

        void GateStuds(Vector2 at, float floor, int count, float strength)
        {
            Dyn("GonryuRivets", MeshKit.Alpha, Order + 39, 1.12f, false, (r, u) =>
            {
                float t = u * 1.12f;
                for (int i = 0; i < count; i++)
                {
                    float v = strength * (2.3f + 2.7f * Hash(i, 7)), h = Mathf.Max(.06f, at.y - floor);
                    float hit = (v + Mathf.Sqrt(v * v + 44 * h)) / 22;
                    float y = h + t * (v - 11 * t), run = t;
                    if (t > hit)
                    {
                        float b = t - hit;
                        y = Mathf.Max(0, b * (.31f * (22 * hit - v) - 11 * b));
                        run = hit + .39f * Mathf.Min(b, .28f);
                    }
                    float x = (i % 2 == 0 ? 1 : -1) * (.08f + strength * run * (1.3f + 2.5f * Hash(i, 9)));
                    GateStud(r, new Vector2(at.x + x, floor + .048f + y), .068f * Mathf.Clamp01((1 - u) * 5), run * (13 + i));
                }
            });
        }

        // ---------------------------------------------------------------- the deck
        /// <summary>Dust that stays on the floor: one long low back of it each way, lumpy, thin at the far end.</summary>
        void GateDust(Fighter f, Vector2 p, float size)
        {
            Dyn("GonryuDust", MeshKit.Alpha, BehindBoth(f, 5), .42f, false, (r, u) =>
            {
                float go = 1f - Mathf.Pow(1f - u, 3f), sink = 1f - u * u, shown = Mathf.Clamp01(2.2f * (1f - u));
                for (int s = -1; s <= 1; s += 2)
                {
                    float from = size * (.06f + .5f * go * go), to = size * (.34f + 1.2f * go) * (s < 0 ? 1f : .9f);
                    WardenInk.Start();
                    for (int i = 0; i <= 14; i++)
                    {
                        float t = i / 14f, lump = .74f + .26f * Mathf.Abs(Mathf.Sin(t * 5.3f + s * 1.3f + go * 1.6f)) * (1f - .5f * t);
                        float h = size * .13f * sink * lump * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(t, .5f)), .75f);
                        WardenInk.To(new Vector2(p.x + s * Mathf.Lerp(from, to, t), p.y + .012f), s > 0 ? h : 0, s > 0 ? 0 : h, shown);
                    }
                    bool left = s > 0;
                    WardenInk.Lay(r, -1, 1, .02f, GateBark, GateBark, p.y);
                    WardenInk.Lay(r, -1, 1, 0, left ? GateDustLit : GateEarth, left ? GateEarth : GateDustLit, p.y);
                }
            });
        }

        /// <summary>The boards jump where the bar meets the deck: four of them, flat and wide, each up at the end nearer the blow with the dark under it, and down again.</summary>
        void GateBoards(Fighter f, Vector2 p, float size)
        {
            Dyn("GonryuBoardsJump", MeshKit.Alpha, BehindBoth(f, 3), .42f, false, (r, u) =>
            {
                for (int i = 0; i < 4; i++)
                {
                    int s = i % 2 == 0 ? 1 : -1;
                    float late = i / 2 * .1f, t = Mathf.Clamp01((u - late) / (1f - late));
                    if (u < late) continue;
                    // up in three frames, back in ten, one small bounce
                    float up = t < .14f ? t / .14f : t < .72f ? 1f - Mathf.Pow((t - .14f) / .58f, 2f) : .16f * Mathf.Sin((t - .72f) / .28f * Mathf.PI);
                    float near = size * (.05f + i / 2 * .52f), l = size * (.5f - i / 2 * .06f), high = size * (.25f - i / 2 * .11f) * up;
                    if (high < .004f) continue;
                    Vector2 hinge = p + new Vector2(s * (near + l), 0), lip = p + new Vector2(s * (near + .05f * high), high);
                    Vector2 along = (lip - hinge).normalized, n = new(along.y * -s, along.x * s);
                    if (n.y < 0) n = -n;
                    float thick = size * .055f;
                    r.Break();
                    r.AddTriangle(hinge - along * .02f, p + new Vector2(s * (near - .035f), -.012f), lip, GateInk, GateInk, GateInk);
                    WardenInk.Plate(r, hinge - along * .02f - n * .014f, lip + along * .022f - n * .014f, lip + along * .022f + n * (thick + .02f), hinge - along * .02f + n * (thick + .02f), GateInk, GateInk);
                    WardenInk.Plate(r, hinge, lip, lip + n * thick * .5f, hinge + n * thick * .5f, GateBark, GateBark);
                    WardenInk.Plate(r, hinge + n * thick * .5f, lip + n * thick * .5f, lip + n * thick, hinge + n * thick, GateWood, GateWood);
                }
            });
        }

        // ---------------------------------------------------------------- Toll Bar: shut above, open below
        /// <summary>
        /// Where the end of the bar will be stands on the deck from the first frame: two feet with the way open between them. While the road is shut the same bracket stands at the height of a head, closed.
        /// </summary>
        void GateToll(Fighter f)
        {
            float reach = f.StrikeExtent(f.move, f.move.hits[0]);
            WardenRide("GonryuToll", f, GonryuTollBar.To + 1, (r, _) =>
            {
                float s = f.facing, floor = Floor(f), t = f.MoveTime, x = f.Pos.x + s * reach;
                float grown = Mathf.Clamp01((t - 1f) / 14f), shut = Mathf.Clamp01((t - GonryuTollBar.From + 2f) / 3f), opens = Mathf.Clamp01((GonryuTollBar.To + 1f - t) / 4f);
                float dark = Mathf.Lerp(.5f + .3f * grown, 1f, shut) * opens;
                // on the deck: the corners of an open way, low enough to go over
                for (int i = -1; i <= 1; i += 2)
                    GateCorner(r, new Vector2(x + i * .5f, floor + .02f), -i, 1, .27f * grown, .17f * grown + .05f * shut, .05f, dark);
                if (shut <= 0f) return;
                Vector2 end = Weapon(f, 1f);
                float half = .43f * (1.25f - .25f * shut), c = end.x + s * .1f;
                // at the height of a head: one upright with both its ends turned to him, and the way through it barred
                GateCorner(r, new Vector2(c, end.y + half), -s, -1, .25f, half + .03f, .062f, opens * shut);
                GateCorner(r, new Vector2(c, end.y - half), -s, 1, .25f, half + .03f, .062f, opens * shut);
            });
        }

        /// <summary>A plain corner of ink with a lip of brass along its inside: <paramref name="across"/> metres one way and <paramref name="up"/> the other.</summary>
        static void GateCorner(Ribbon r, Vector2 p, float sx, float sy, float across, float up, float w, float shown)
        {
            if (across < .02f || shown <= 0f) return;
            Vector2 x = Vector2.right * sx, y = Vector2.up * sy;
            for (int layer = 0; layer < 2; layer++)
            {
                Color c = Thin(layer == 0 ? GateInk : GateBrass, shown);
                float a = layer == 0 ? 0f : w * .56f, b = layer == 0 ? w : w * .8f, cut = layer == 0 ? 0f : .03f;
                WardenInk.Plate(r, p + x * a + y * a, p + x * (across - cut) + y * a, p + x * (across - cut * 1.6f) + y * b, p + x * a + y * b, c, c);
                WardenInk.Plate(r, p + x * a + y * a, p + y * (up - cut) + x * a, p + y * (up - cut * 1.6f) + x * b, p + y * a + x * b, c, c);
            }
        }

        // ---------------------------------------------------------------- The Gate Falls: its shadow, flat on the deck
        const float GateNear = -.33f, GateFar = .32f;

        /// <summary>A place on the gate as it lies: <paramref name="x"/> -1 to 1 from post to post, <paramref name="z"/> 0 at its feet, nearest to us, to 1 at its beam.</summary>
        static Vector2 GateLies(Vector2 p, float half, float x, float z) => p + new Vector2(x * half * Mathf.Lerp(1.04f, .8f, z), Mathf.Lerp(GateNear, GateFar, Mathf.Pow(z, .86f)));

        static void GatePiece(Ribbon r, Vector2 p, float half, float x0, float x1, float z0, float z1, Color c, float swell = 0f)
        {
            r.Break();
            const int cuts = 4;
            bool lies = x1 - x0 > .5f;
            for (int i = 0; i <= cuts; i++)
            {
                float t = i / (float)cuts;
                if (lies)
                {
                    // a beam: its ends turn up a little, as those of a gate do
                    float x = Mathf.Lerp(x0, x1, t), lift = swell * (2f * t - 1f) * (2f * t - 1f);
                    r.Add(GateLies(p, half, x, z0 + lift * .5f), GateLies(p, half, x, z1 + lift), c, c);
                }
                else r.Add(GateLies(p, half, x0, Mathf.Lerp(z0, z1, t)), GateLies(p, half, x1, Mathf.Lerp(z0, z1, t)), c, c);
            }
            r.Break();
        }

        /// <summary>Two posts, the beam over them and the one under it, five bars between.</summary>
        static void GateShape(Ribbon r, Vector2 p, float half, Color c, float lit)
        {
            // what lies on a dark deck is seen by its edges: the sun catches the near side of each beam
            if (lit > 0f)
            {
                Color e = Thin(GateBrass, lit);
                for (int s = -1; s <= 1; s += 2)
                {
                    GatePiece(r, p, half, s > 0 ? .98f : -1f, s > 0 ? 1f : -.98f, -.03f, .78f, e);
                    GatePiece(r, p, half, s > 0 ? .79f : -.99f, s > 0 ? .99f : -.79f, -.035f, 0f, e);
                }
                GatePiece(r, p, half, -1.17f, 1.17f, .755f, .79f, e, .1f);
            }
            for (int s = -1; s <= 1; s += 2) GatePiece(r, p, half, s > 0 ? .8f : -.98f, s > 0 ? .98f : -.8f, 0, .8f, c);
            for (int i = -2; i <= 2; i++) GatePiece(r, p, half, i * .27f - .042f, i * .27f + .042f, .06f, .6f, c);
            GatePiece(r, p, half, -.9f, .9f, .56f, .67f, c);
            GatePiece(r, p, half, -1.17f, 1.17f, .79f, .97f, c, .1f);
        }

        void GateFloor(Vector2 pos, in CueArgs a)
        {
            var h = a.follow != null ? a.follow.GetComponent<Hazard>() : null;
            float half = a.size.x * .5f;
            Track("GonryuGateShadow", MeshKit.Alpha, BehindBoth(a.owner, 8), a.seconds + 1f, (r, _) =>
            {
                if (h == null || !h.Alive || h.Struck) return false;
                float u = Mathf.Clamp01(h.Age / (float)Mathf.Max(1, h.TelegraphFrames));
                // it comes down out of the air: wider and thin at first, then dark and to its size
                float dark = .38f + .3f * u + .32f * u * u * u, wide = half * (1f + .1f * (1f - u));
                GatePiece(r, pos, wide, -.98f, .98f, 0, .9f, Thin(GateInk, .1f + .3f * u));
                GateShape(r, pos, wide, Thin(GateInk, dark), .12f + .5f * u);
                return true;
            });
        }

        /// <summary>The gate has fallen: the deck is split along its bars. The boards between them are thrown up, flat, and lie back over the dark.</summary>
        void GateSplit(Fighter f, Vector2 p, float span)
        {
            float half = span * .5f;
            GateDust(f, p + Vector2.right * (half * .8f), 1.1f);
            GateDust(f, p - Vector2.right * (half * .8f), 1.1f);
            Dyn("GonryuSplit", MeshKit.Alpha, BehindBoth(f, 8), .8f, false, (r, u) =>
            {
                float t = u * .8f, shown = Mathf.Clamp01((1f - u) * 3.2f);
                GateShape(r, p, half, Thin(GateInk, shown), .6f * shown);
                GatePiece(r, p, half, -.98f, .98f, 0, .62f, Thin(GateInk, shown));
                for (int i = 0; i < 6; i++)
                {
                    float x0 = i == 0 ? -.8f : (i - 3) * .27f + .042f, x1 = i == 5 ? .8f : (i - 2) * .27f - .042f;
                    float peak = .13f + .12f * Hash(i, 12), on = Mathf.Clamp01(t / .05f), down = Mathf.Clamp01((t - .07f - .05f * Hash(i, 3)) / .24f);
                    float up = peak * on * (1f - down * down) + .012f, lean = (Hash(i, 8) - .5f) * .8f * up;
                    Vector2 a = GateLies(p, half, x0, .02f), b = GateLies(p, half, x1, .02f), c = GateLies(p, half, x1, .56f), d = GateLies(p, half, x0, .56f);
                    a.y += up + lean; d.y += up + lean; b.y += up - lean; c.y += up - lean;
                    Vector2 deep = Vector2.down * Mathf.Min(.06f, up + .02f);
                    WardenInk.Plate(r, a + deep + new Vector2(-.014f, -.014f), b + deep + new Vector2(.014f, -.014f), c + new Vector2(.014f, .016f), d + new Vector2(-.014f, .016f), Thin(GateInk, shown), Thin(GateInk, shown));
                    WardenInk.Plate(r, a + deep, b + deep, b, a, Thin(GateBark, shown), Thin(GateBark, shown));
                    WardenInk.Plate(r, a, b, c, d, Thin(GateWood, shown), Thin(GateEarth, shown));
                }
            });
        }
    }
}
