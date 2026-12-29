using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The slab of <see cref="HellSplitterArt"/>: molten iron as long as two men that gathers round the lifted blade, comes down with it, lies in the deck for as long as the blow is held,
    /// and breaks into the blocks it was made of. They turn, cool to coal and fall.
    /// </summary>
    internal sealed class HellSlab
    {
        internal const int Long = 7, Broad = 2, Cells = Long * Broad;
        internal Fighter kage;
        internal float facing = 1f, deck;
        /// <summary>Metres long and broad when it is whole.</summary>
        internal float length = 2.55f, wide = .92f;
        internal float now, born, swings = -1f, takes = 1f, lands = 4f, broken = -1f, left = -1f;
        internal float angle = 120f, from;          // degrees up from the way he faces
        internal Vector2 grip;
        internal readonly float seed = Random.value * 30f;

        /// <summary>It comes down in this many seconds.</summary>
        internal void Swing(float seconds) => (swings, takes, from) = (now, seconds, angle);
        internal void Shatter() { if (broken < 0f) broken = now; }
        internal void Leave() { if (left < 0f) left = now; }
    }

    /// <summary>How hot the iron of the blade is while the art gathers it (<see cref="Vfx.HellForge"/>).</summary>
    internal sealed class HellHeat
    {
        internal float heat;
        internal bool over;
    }

    /// <summary>
    /// Hell Splitter in pictures (docs/weapon-vfx/onikiri.md): blocks, never lines and never clouds. Iron that runs hot, a slab that breaks, a deck that splits, and columns of magma that
    /// stand up out of it in stacked blocks, crust over and fall apart.
    /// </summary>
    public partial class Vfx
    {
        static readonly Vector2[] HellQ = new Vector2[8];

        // =====================================================================================
        //  THE IRON
        // =====================================================================================
        /// <summary>The fuller of the drawn blade fills from the guard to the point and goes white; past half its heat slag drips off the point.</summary>
        internal HellHeat HellForge(Fighter f, float deck)
        {
            const float Most = 8f;
            var forge = new HellHeat();
            float seed = Random.value * 9f;
            OwnedByNobody(() => Track("HellForge", MeshKit.Alpha, Order + 16, Most, (rib, u) =>
            {
                if (forge.over || f == null || f.rig == null) return false;
                if (forge.heat <= .02f) return true;
                Vector2 grip = f.SeenWeapon(0f), tip = f.SeenWeapon(1f), way = tip - grip;
                float length = way.magnitude, t = u * Most;
                if (length < .3f) return true;
                Vector2 d = way / length, n = new(-d.y, d.x);
                float along = Mathf.Lerp(.16f, .94f, Mathf.Clamp01(forge.heat * 1.4f));
                void Bar(float off, float a, float b, float half, Color c)
                {
                    rib.Break();
                    rib.Add(grip + d * (length * a) + n * (off + half * .7f), grip + d * (length * a) + n * (off - half * .7f), c, c);
                    rib.Add(grip + d * (length * b) + n * (off + half), grip + d * (length * b) + n * (off - half), c, c);
                    rib.Break();
                }
                Bar(0f, .14f, along, .046f, OnikiriDeep);
                Bar(0f, .14f, along, .032f, OnikiriBody);
                Bar(0f, .15f, along * .99f, .016f, OnikiriCool(.55f + .5f * forge.heat));
                for (int i = 0; i < 4 && forge.heat > .5f; i++)
                {
                    float s = Mathf.Repeat(t * 1.5f + Hash(i, seed), 1f), r = .024f * (1f - .4f * s);
                    Vector2 p = Vector2.Lerp(grip, tip, .55f + .42f * Hash(i + 4, seed)) + Vector2.down * (2.4f * s * s);
                    if (p.y < deck + .02f) continue;
                    (OnikiriP[0], OnikiriP[1], OnikiriP[2], OnikiriP[3]) = (p + new Vector2(0f, r * 2.2f), p + new Vector2(r, 0f), p + new Vector2(0f, -r * 1.2f), p + new Vector2(-r, 0f));
                    OnikiriFill(rib, 4, p, OnikiriChar, .012f);
                    OnikiriFill(rib, 4, p, OnikiriCool(.85f - .5f * s));
                }
                return true;
            }));
            return forge;
        }

        /// <summary>Molten iron gathers round the lifted blade. It goes where the blade goes until <see cref="HellSlab.Swing"/>.</summary>
        internal HellSlab HellIron(Fighter f, float deck)
        {
            const float Most = 5f;
            var slab = new HellSlab { kage = f, facing = f.facing >= 0f ? 1f : -1f, deck = deck, grip = f.SeenWeapon(0f) };
            OwnedByNobody(() =>
            {
                Track("HellSlab", MeshKit.Alpha, Order + 24, Most, (rib, u) => { slab.now = u * Most; return HellSlabDraw(rib, slab, false); });
                Track("HellSlabGlow", AddHDR(1.3f), Order + 25, Most, (rib, u) => HellSlabDraw(rib, slab, true));
            });
            return slab;
        }

        static bool HellSlabDraw(Ribbon rib, HellSlab s, bool glow)
        {
            float t = s.now, gone = s.left < 0f ? 0f : (t - s.left) / OnikiriGone;
            if (gone >= 1f || s.kage == null || s.kage.rig == null) return false;
            float since = s.broken < 0f ? -1f : t - s.broken;
            if (since > 1.25f) return false;
            if (since < 0f && !glow)
            {
                // where it is: on the drawn grip, turned as the blade is, or as it falls
                s.grip = s.kage.SeenWeapon(0f);
                if (s.swings >= 0f) s.grip.y = Mathf.Max(s.grip.y, s.deck + s.wide * .5f);       // it lies on the deck, not in it
                Vector2 way = s.kage.SeenWeapon(1f) - s.grip;
                if (s.swings < 0f)
                {
                    if (way.magnitude > .4f) s.angle = Mathf.LerpAngle(s.angle, KMath.Ang(new Vector2(way.x * s.facing, way.y)), .5f);
                }
                else
                {
                    float k = Mathf.Clamp01((t - s.swings) / s.takes);
                    s.angle = Mathf.Lerp(Mathf.Repeat(s.from + 90f, 360f) - 90f, s.lands, k * k * (1.6f - .6f * k));
                }
            }
            float grown = OnikiriOut((t + .02f) / .3f), size = 1f - Mathf.Clamp01(gone), down = s.swings < 0f ? 0f : Mathf.Clamp01((t - s.swings) / s.takes);
            // behind it while it falls, two flat shadows of itself: weight, not an arc of light
            if (!glow && since < 0f && down > .08f && down < 1f)
                for (int i = 2; i >= 1; i--) HellSlabWake(rib, s, s.angle + (5f + 13f * down) * i, grown, i);
            for (int pass = glow ? 3 : 0; pass < 4; pass++)
                for (int c = 0; c < HellSlab.Cells; c++) HellBlock(rib, s, c, pass, grown, size, since, glow);
            return true;
        }

        // A corner of its blocks, in metres along the blade and across it. Neighbours share them, so it is one piece until it breaks.
        static Vector2 HellCorner(HellSlab s, int i, int j, float grown)
        {
            float u = i / (float)HellSlab.Long, v = j / (float)HellSlab.Broad;
            float along = .34f + (s.length - .34f) * (u + (i is > 0 and < HellSlab.Long ? (Hash(i * 5 + j, s.seed) - .5f) * .085f : 0f)) * Mathf.Lerp(.35f, 1f, grown);
            // broader toward its end, cut off at a slant there as the cleaver is, torn along the edge that strikes
            float half = s.wide * .5f * Mathf.Lerp(.42f, 1f, Mathf.Pow(u, .55f)) * grown, across = Mathf.Lerp(half, -half, v);
            if (j == HellSlab.Broad) { across -= .20f * Mathf.Pow(Hash(i + 71, s.seed), 1.6f) * s.wide * grown; if (i == HellSlab.Long) along += .06f; }
            else if (j == 0 && i == HellSlab.Long) along -= .26f * grown;
            else if (j > 0) across += (Hash(i + 31, s.seed) - .5f) * .16f * s.wide * grown;
            return new Vector2(along, across);
        }

        static Vector2 HellPlace(HellSlab s, Vector2 local, float angle)
        {
            Vector2 d = KMath.Dir(angle), p = d * local.x + new Vector2(-d.y, d.x) * local.y;
            return new Vector2(s.grip.x + p.x * s.facing, Mathf.Max(s.deck - .04f, s.grip.y + p.y));
        }

        static void HellSlabWake(Ribbon rib, HellSlab s, float angle, float grown, int i)
        {
            Color c = i == 1 ? OnikiriDeep : OnikiriChar;
            rib.Break();
            for (int k = 1 + i * 2; k <= HellSlab.Long; k++)                       // its far end only: that is where it is quick
                rib.Add(HellPlace(s, HellCorner(s, k, 0, grown), angle), HellPlace(s, HellCorner(s, k, HellSlab.Broad, grown), angle), c, c);
            rib.Break();
        }

        static void HellBlock(Ribbon rib, HellSlab s, int c, int pass, float grown, float size, float since, bool glow)
        {
            int i = c / HellSlab.Broad, j = c % HellSlab.Broad;
            (HellQ[0], HellQ[1], HellQ[2], HellQ[3]) = (HellPlace(s, HellCorner(s, i, j, grown), s.angle), HellPlace(s, HellCorner(s, i + 1, j, grown), s.angle),
                HellPlace(s, HellCorner(s, i + 1, j + 1, grown), s.angle), HellPlace(s, HellCorner(s, i, j + 1, grown), s.angle));
            Vector2 m = (HellQ[0] + HellQ[1] + HellQ[2] + HellQ[3]) * .25f;
            float k = 0f;
            if (since >= 0f)
            {
                // it flies off the blow, turning, and falls like a stone
                float mine = .8f + .4f * Hash(c + 3, s.seed), turn = (Hash(c + 8, s.seed) - .5f) * 620f, vx = s.facing * ((i - 2.2f) * .85f + (Hash(c, s.seed) - .5f) * 1.6f), vy = 2.1f + 3.6f * Hash(c + 5, s.seed) + (j == 0 ? 1.1f : 0f);
                k = since / mine;
                if (k >= 1f) return;
                const float Fall = 14f;
                float floor = s.deck + .10f, y = m.y + vy * since - .5f * Fall * since * since, x = m.x + vx * since;
                if (y < floor)
                {
                    float hit = Mathf.Sqrt(Mathf.Max(0f, vy * vy + 2f * Fall * Mathf.Max(0f, m.y - floor))), landed = (vy + hit) / Fall, after = Mathf.Max(0f, since - landed);
                    y = Mathf.Max(floor, floor + .24f * hit * after - .5f * Fall * after * after);
                    x = m.x + vx * (landed + .35f * after);
                    turn *= (landed + .3f * after) / Mathf.Max(.01f, since);
                }
                Vector2 at = new(x, y);
                size *= 1f - Ramp(.72f, 1f, k);
                for (int q = 0; q < 4; q++) HellQ[q] = at + KMath.Rot(HellQ[q] - m, turn * since) * (.94f * size);
                m = at;
            }
            else if (size < 1f) for (int q = 0; q < 4; q++) HellQ[q] = m + (HellQ[q] - m) * size;
            if (size <= .02f) return;
            float heat = since < 0f ? 1f : 1f - Ramp(.04f, .62f, k);
            switch (pass)
            {
                case 0: Fill(1f, .034f, OnikiriChar); break;
                case 1: Fill(1f, 0f, OnikiriCool((j == 0 ? .52f : .74f) * heat + .04f)); break;                    // the light in its seams
                case 2:                                                                                           // the block itself: crust along the back, iron along the edge
                    Fill(Hash(c + 52, s.seed) > .5f || since >= 0f ? .955f : 1f, 0f, j == 0 ? Color.Lerp(OnikiriCoal, OnikiriDeep, .12f + .22f * Hash(c + 19, s.seed)) : OnikiriCool((.30f + .10f * Hash(c + 19, s.seed)) * heat));
                    // a chip knocked out of some of them, down to the fire
                    if (heat > .15f && Hash(c + 40, s.seed) > .80f)
                        OnikiriTri(rib, OnikiriP[1], Vector2.Lerp(OnikiriP[1], OnikiriP[2], .55f), Vector2.Lerp(OnikiriP[1], OnikiriP[0], .38f), OnikiriCool(.70f * heat));
                    break;
                default:                                                                                          // the edge that strikes is white
                    if (j != HellSlab.Broad - 1) return;
                    Color hot = glow ? OnikiriBody.WithA((GameFeel.reduceFlash ? .10f : .30f) * heat) : OnikiriCool(.55f + .42f * heat);
                    Vector2 a = HellQ[3], b = HellQ[2], inA = Vector2.Lerp(a, HellQ[0], .34f + .16f * Hash(i + 60, s.seed)), inB = Vector2.Lerp(b, HellQ[1], .34f + .16f * Hash(i + 61, s.seed));
                    if (heat < .12f) return;
                    OnikiriTri(rib, a, b, inB, hot);
                    OnikiriTri(rib, a, inB, inA, hot);
                    break;
            }

            void Fill(float share, float edge, Color col)
            {
                for (int q = 0; q < 4; q++) OnikiriP[q] = m + (HellQ[q] - m) * share;
                OnikiriFill(rib, 4, m, col, edge);
            }
        }

        // =====================================================================================
        //  THE DECK
        // =====================================================================================
        /// <summary>
        /// The deck splits both ways from <paramref name="x"/>, one length of it after another, <paramref name="reach"/> metres: molten, deepest where the slab went in, boards standing on edge
        /// beside it. It stays open for <paramref name="life"/> seconds.
        /// </summary>
        internal void HellRift(float x, float deck, float reach, float life, float facing)
        {
            OnikiriCracks(new Vector2(x, deck), 1.35f, .62f, life, facing, .42f);
            const float Step = 1.05f;
            for (int i = 1; i * Step <= reach; i++)
                for (int side = -1; side <= 1; side += 2)
                    OnikiriCracks(new Vector2(x + side * i * Step, deck), .74f, .40f - .04f * i, life - .06f * i, side, i % 2 == 0 ? .24f : 0f, i * 3.2f / 60f);
        }

        /// <summary>
        /// A column of magma stands up out of the deck in stacked blocks, white at its heart, crusts over from the top and comes apart: the blocks fall to both sides.
        /// <paramref name="behind"/> puts it behind both fighters; <paramref name="real"/>: it stands up through the hit-stop.
        /// </summary>
        internal void HellColumn(Fighter f, Vector2 foot, float high, float wide, float hold, bool behind, bool real)
        {
            float seed = Random.value * 30f, life = hold + .75f;
            int n = Mathf.Clamp(Mathf.RoundToInt(high / (wide * .46f)), 3, 9), order = behind ? BehindBoth(f, 30) : Order + 12;
            Dyn("HellColumn", MeshKit.Alpha, order, life, real, (rib, u) => HellStack(rib, foot, u * life, high, wide, hold, n, seed));
            float shine = hold * .7f;
            Dyn("HellColumnGlow", AddHDR(1.4f), order + 1, shine, real, (rib, u) =>
                rib.AddSoftBlob(foot + new Vector2(0f, .10f), wide * 1.5f, wide * .5f, OnikiriBody.WithA((GameFeel.reduceFlash ? .10f : .30f) * (1f - u)), .2f, 18));
            OnikiriShards(foot + new Vector2(0f, .2f), Mathf.RoundToInt(5f + high * 3f), .055f + .02f * wide, new Vector2(0f, 3.2f + high), 2.2f, 2.4f, foot.y, .8f, new Vector2(wide * .4f, .1f), null, real);
            OnikiriThud(foot, .8f + wide, real: real);
        }

        static void HellStack(Ribbon rib, Vector2 foot, float t, float high, float wide, float hold, int n, float seed)
        {
            float rise = OnikiriOut(t / .16f) * (1f + .05f * Mathf.Sin(Mathf.Clamp01(t / .3f) * Mathf.PI)), sunk = (1f - rise) * (high + .3f), step = high / n, apart = t - hold;
            // the heart of it, seen between the blocks for as long as it stands
            if (apart < .10f)
                for (int pass = 0; pass < 2; pass++)
                {
                    Color c = pass == 0 ? OnikiriChar : OnikiriCool(1f - .55f * t / hold);
                    rib.Break();
                    for (int i = 0; i <= n; i++)
                    {
                        float s = i / (float)n, w = wide * .40f * (1f - .72f * s) + (pass == 0 ? .05f : 0f), y = Mathf.Max(foot.y - .02f, foot.y + high * .96f * s - sunk);
                        float x = foot.x + HellLean(Mathf.Min(i, n - 1), wide, seed);
                        rib.Add(new Vector2(x - w, y), new Vector2(x + w, y), c, c);
                    }
                    rib.Break();
                }
            for (int pass = 0; pass < 4; pass++)
                for (int i = 0; i < n; i++)
                {
                    float s = (i + .5f) / n, w = wide * .5f * (1.22f - .82f * Mathf.Pow(s, 1.3f)) * (i % 2 == 0 ? 1.10f : .84f) * (.88f + .24f * Hash(i, seed)), h = step * .66f;
                    Vector2 c = foot + new Vector2(HellLean(i, wide, seed), high * s - sunk);
                    float turn = (Hash(i + 7, seed) - .5f) * 20f, size = 1f, side = i % 2 == 0 ? 1f : -1f;
                    if (apart > 0f)
                    {
                        // the top goes first
                        float a = Mathf.Max(0f, apart - .035f * (n - 1 - i)), k = a / .5f;
                        c += new Vector2(side * (.5f + 1.1f * Hash(i + 12, seed)) * a, -6.5f * a * a);
                        turn += side * 260f * a;
                        size = 1f - Ramp(.35f, 1f, k);
                    }
                    if (size <= .03f || c.y + h < foot.y) continue;
                    float cool = Ramp(.14f + .16f * (1f - s), hold * (1.75f - .45f * s), t);
                    // a block with its corners knocked off, broader below
                    const int Corners = 6;
                    for (int q = 0; q < Corners; q++)
                    {
                        Vector2 p = q switch { 0 => new(-.92f, -.80f), 1 => new(-1.12f, .28f), 2 => new(-.52f, 1.05f), 3 => new(.86f, .70f), 4 => new(1.16f, -.10f), _ => new(.80f, -.92f) };
                        p += new Vector2(Hash(i * 7 + q, seed) - .5f, Hash(i * 11 + q, seed + 2f) - .5f) * .26f;
                        HellQ[q] = KMath.Rot(new Vector2(p.x * side * w, p.y * h), turn) * size;
                    }
                    for (int q = 0; q < Corners; q++) OnikiriP[q] = Low(c + HellQ[q]);
                    Vector2 mid = Low(c);
                    switch (pass)
                    {
                        case 0: OnikiriFill(rib, Corners, mid, OnikiriChar, .032f * size); break;
                        case 1: OnikiriFill(rib, Corners, mid, OnikiriCool(.66f - .5f * cool)); break;
                        case 2:                                                            // the crust, thicker as it cools and thickest on top
                            float low = Mathf.Lerp(.10f, -.78f, cool) + .3f * (Hash(i + 23, seed) - .5f);         // how far down its face it has come: the fire is under each block
                            for (int q = 0; q < Corners; q++)
                            {
                                Vector2 p = KMath.Rot(HellQ[q], -turn);
                                p.y = Mathf.Max(p.y, low * h * size + (q % 2 == 0 ? .10f * h : 0f));
                                OnikiriP[q] = Low(c + KMath.Rot(p * .985f, turn));
                            }
                            OnikiriFill(rib, Corners, Low(c + KMath.Rot(new Vector2(0f, .45f * h * size), turn)), Color.Lerp(Color.Lerp(OnikiriChar, OnikiriDeep, .45f), OnikiriCoal, cool));
                            break;
                        default:                                                           // one hot face, toward the heart
                            float lit = 1f - 1.1f * cool;
                            if (lit <= .1f) break;
                            Vector2 a = Low(c + HellQ[0]), b = Low(c + HellQ[1]);
                            OnikiriTri(rib, a, b, Vector2.Lerp(b, mid, .42f), OnikiriCool(.55f + .45f * lit));
                            OnikiriTri(rib, a, Vector2.Lerp(b, mid, .42f), Vector2.Lerp(a, mid, .36f), OnikiriCool(.55f + .45f * lit));
                            break;
                    }
                }

            Vector2 Low(Vector2 p) => new(p.x, Mathf.Max(foot.y - .02f, p.y));
        }

        static float HellLean(int i, float wide, float seed) => (Hash(i + 3, seed) - .5f) * .30f * wide;
    }
}
