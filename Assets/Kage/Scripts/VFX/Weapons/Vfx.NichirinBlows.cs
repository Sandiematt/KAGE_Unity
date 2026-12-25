using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Yari's contacts, its Daybreak, its counter stance and its footwork. The number of spokes says how heavy a thing is: three for a light blow, seven,
    /// a half wheel, for a heavy one, twelve for the wheel itself (Vfx.NichirinHalo.cs).
    /// </summary>
    public partial class Vfx
    {
        // =====================================================================================
        //  CONTACTS
        // =====================================================================================
        /// <summary>
        /// A blow lands at <paramref name="at"/>: a piece of the rim opens round the point, and its spokes light one a frame, from the way of the blow outward.
        /// Nothing of it goes under the <paramref name="deck"/>. Runs through the hit-stop.
        /// </summary>
        public void NichirinHit(Vector2 at, Vector2 way, bool strong, float deck, float scale = 1f)
        {
            float face = way.x < 0f ? -1f : 1f, along = KMath.Ang(NichirinPen.In(way, face)), near = Mathf.Round(along / 30f) * 30f;
            Vector2 p = NichirinPen.In(at, face);
            float k = (strong ? 1.4f : 1f) * scale, life = strong ? 15f : 11f, seed = Random.value * 10f;
            int side = strong ? 3 : 1;
            NichirinShot("Nichirin hit", NichirinFront + 1, false, strong ? 36f : 23f, true, face, (pen, frame) =>
            {
                float u = frame / life, radius = (strong ? .27f : .25f) * k * (.8f + .45f * NichirinOpen(u * 1.6f));
                if (u < 1f)
                {
                    float half = (strong ? 104f : 46f) * NichirinOpen((frame + 1.5f) / 4f);
                    NichirinPath.Rim(p, radius, radius, near + half, near - half, deck + .03f);
                    float length = NichirinPath.Length;
                    var off = new Vector3(KMath.Smooth01((u - .28f) / .5f), KMath.Smooth01((u - .39f) / .5f), KMath.Smooth01((u - .50f) / .5f)) * (.5f * length);
                    NichirinCord(pen, .024f * k, .0155f * k, Vector3.one * length - off, off, .7f * KMath.Smooth01((u - .3f) / .7f), -.3f * frame, .25f * k, .10f, .10f);
                    for (int i = -side; i <= side; i++)
                    {
                        float v = (frame - .9f * Mathf.Abs(i)) / (life - 2f);
                        if (v < 0f || v >= 1f) continue;
                        Vector2 d = KMath.Dir(near + 30f * i);
                        float g = NichirinOpen(v * 2.4f);
                        NichirinRay(pen, p + d * (radius + .03f * k + .12f * g * v * k), d, (i == 0 ? .46f : .30f) * k * g * (1f - .45f * v * v), .047f * k * (1f - v * v), v < .4f, deck);
                    }
                }
                NichirinFlash(pen, false, p, (strong ? .46f : .27f) * scale, strong ? 12 : 8, along, frame, strong ? 5f : 3f);
                NichirinEmbers(pen, seed, p, along, strong ? 13 : 6, 4.2f * k, frame, strong ? .6f : .38f, strong ? 65f : 38f);
            });
            NichirinShot("Nichirin hit light", NichirinGlow, true, strong ? 5f : 3f, true, face, (pen, frame) =>
                NichirinFlash(pen, true, p, (strong ? .46f : .27f) * scale, strong ? 12 : 8, along, frame, strong ? 5f : 3f));
        }

        /// <summary>A guard holds the blow: the rim is pressed flat against it, and three short spokes break back towards him.</summary>
        public void NichirinGuard(Vector2 at, Vector2 way, bool strong)
        {
            float face = way.x < 0f ? -1f : 1f, along = KMath.Ang(NichirinPen.In(way, face)), k = strong ? 1.3f : 1f, seed = Random.value * 10f;
            Vector2 p = NichirinPen.In(at, face), d = KMath.Dir(along), n = new(-d.y, d.x);
            const float Life = 12f;
            NichirinShot("Nichirin guard", NichirinFront + 1, false, 18f, true, face, (pen, frame) =>
            {
                float u = frame / Life, open = NichirinOpen((frame + 1f) / 4f);
                if (u < 1f)
                {
                    for (int i = 0; i < NichirinPath.N; i++)
                    {
                        float x = 2f * i / (NichirinPath.N - 1f) - 1f;
                        NichirinPath.At[i] = p + (n * (x * .36f * open) - d * (.02f + .16f * x * x * (1f + .6f * u))) * k;
                    }
                    NichirinPath.Measure();
                    float length = NichirinPath.Length, off = .5f * length * KMath.Smooth01((u - .3f) / .6f);
                    NichirinCord(pen, .026f * k, .017f * k, Vector3.one * (length - off), Vector3.one * off, .7f * u, -.25f * frame, .27f * k, .16f, .16f);
                }
                for (int i = -1; i <= 1; i++)
                {
                    float v = (frame - Mathf.Abs(i)) / 9f;
                    if (v < 0f || v >= 1f) continue;
                    Vector2 back = -KMath.Dir(along - 34f * i);
                    NichirinRay(pen, p + (n * (.24f * i * open) - d * .10f + back * (.16f * NichirinOpen(v))) * k, back, .17f * k * (1f - v * v), .045f * k * (1f - v * v), false);
                }
                NichirinFlash(pen, false, p, .20f * k, 4, along + 45f, frame, 3f);
                NichirinEmbers(pen, seed, p, along + 180f, 5, 3.2f, frame, .3f, 45f, 1.2f, .024f);
            });
            NichirinShot("Nichirin guard light", NichirinGlow, true, 3f, true, face, (pen, frame) =>
                NichirinFlash(pen, true, p, .20f * k, 4, along + 45f, frame, 3f));
        }

        // =====================================================================================
        //  DAYBREAK
        // =====================================================================================
        /// <summary>
        /// Daybreak meets the deck at <paramref name="at"/>: it splits, forward further than back, and half a wheel comes up out of the crack, its spokes lighting
        /// from the level up. The upright one is a thin pillar of light. It stands a third of a second and is drawn up out of the deck.
        /// </summary>
        public void NichirinDaybreak(Fighter f, Vector2 at, float face, bool landed)
        {
            float deck = f.rig.groundY, k = landed ? 1f : .72f, seed = Random.value * 10f, high = 2.9f * k;
            Vector2 p = new(NichirinPen.In(at, face).x, deck + .03f);
            WeaponAccents.Play("VFX_Kage_Nichirin_Daybreak", new Vector2(at.x, deck), k, face);
            NichirinShot("Nichirin daybreak", NichirinBehind(f), false, 28f, false, face, (pen, frame) =>
            {
                for (int i = 0; i < 3; i++)
                    for (int side = 0; side < 2; side++)
                    {
                        float u = (frame - 1.2f * i) / 12f;
                        if (u < 0f || u >= 1f) continue;
                        float g = NichirinOpen(u * 2.4f);
                        Vector2 d = KMath.Dir(side == 0 ? 30f * i : 180f - 30f * i);
                        NichirinRay(pen, p + d * ((.30f + .35f * g * u) * k), d, (.46f + .10f * i) * k * g * (1f - .5f * u * u), .075f * k * (1f - u * u), u < .4f);
                    }
                float v = frame / 14f;
                if (v < 1f)
                {
                    float radius = .30f * k * (1f + .5f * NichirinOpen(v)), open = KMath.Smooth01((v - .35f) / .65f);
                    NichirinPath.Rim(p, radius, radius, 180f, 0f, deck + .03f);
                    float length = NichirinPath.Length, off = .5f * length * open;
                    NichirinCord(pen, .032f * k, .02f * k, Vector3.one * (length - off), Vector3.one * off, open * .6f, .2f * frame, .32f * k, .12f, .12f);
                }
                NichirinPillar(pen, NichirinStroke.Layer.Behind, p.x, deck, frame, high, .062f, 20f);
            });
            NichirinShot("Nichirin daybreak crack", NichirinFront, false, 45f, false, face, (pen, frame) =>
            {
                NichirinFissure(pen, p.x, deck, 1.7f * k, .65f * k, frame, 20f, seed);
                NichirinPillar(pen, NichirinStroke.Layer.Front, p.x, deck, frame, high, .062f, 20f);
                NichirinFlash(pen, false, p, .55f * k, 12, 0f, frame, 5f);
                NichirinEmbers(pen, seed, p, 90f, 14, 5.2f * k, frame, .75f, 62f, .4f, .034f);
            });
            NichirinShot("Nichirin daybreak light", NichirinGlow, true, 28f, false, face, (pen, frame) =>
            {
                NichirinPillar(pen, NichirinStroke.Layer.Light, p.x, deck, frame, high, .062f, 20f);
                NichirinFlash(pen, true, p, .55f * k, 12, 0f, frame, 5f);
            });
        }

        /// <summary>
        /// A crooked black gap in the deck with a lit throat, <paramref name="ahead"/> metres forward and <paramref name="back"/> behind. It opens in five frames
        /// and closes from its ends after <paramref name="stands"/>.
        /// </summary>
        static void NichirinFissure(in NichirinPen pen, float x, float deck, float ahead, float back, float frame, float stands, float seed)
        {
            const int Steps = 9;
            float open = NichirinOpen((frame + 1f) / 5f) * (1f - KMath.Smooth01((frame - stands) / 12f));
            if (open <= .02f) return;
            for (int side = 0; side < 2; side++)
            {
                float length = side == 0 ? ahead : -back;
                for (int layer = 0; layer < 3; layer++)
                {
                    float wide = layer == 0 ? .034f : layer == 1 ? .018f : .008f;
                    int to = layer == 0 ? Steps : layer == 1 ? 7 : 5;
                    pen.Break();
                    for (int i = 0; i <= to; i++)
                    {
                        float t = i / (float)Steps, jag = i == 0 ? 0f : (Hash(i + 20 * side, seed) - .5f) * .04f, h = wide * Mathf.Pow(1f - t, .6f) * (.4f + .6f * open);
                        Vector2 p = new(x + length * t * open, deck + .02f + jag);
                        pen.Add(p + Vector2.up * h, p - Vector2.up * h, layer == 0 ? NichirinInk : layer == 1 ? NichirinGold : NichirinHot);
                    }
                    pen.Break();
                }
            }
        }

        /// <summary>
        /// The upright spoke: a thin pillar with a white core that stands <paramref name="stands"/> frames, one strand of the cord turning up round it, and is then
        /// drawn up from its foot. The strand's far turns are the layer behind.
        /// </summary>
        static void NichirinPillar(in NichirinPen pen, NichirinStroke.Layer layer, float x, float deck, float frame, float high, float wide, float stands)
        {
            float gone = KMath.Smooth01((frame - stands) / 6f);
            if (gone >= 1f) return;
            float lo = high * .98f * gone, hi = high * NichirinOpen((frame + 1f) / 3f);
            if (hi - lo < .05f) return;
            float w = wide * (1f + .5f * Mathf.Max(0f, 1f - frame / 3f)) * (1f - .45f * gone) * (1f + .06f * Mathf.Sin(frame * 1.9f)), top = hi * .86f * KMath.Smooth01((frame - 1f) / 5f);
            if (layer == NichirinStroke.Layer.Behind) { NichirinTwine(pen, x, deck, lo, top, w * 2.2f, high, frame, false); return; }
            if (layer == NichirinStroke.Layer.Light)
            {
                float glow = (.34f + .6f * Mathf.Max(0f, 1f - frame / 4f)) * NichirinLight;
                Column(pen, 3.4f, 0f, 1f, NichirinGold.WithA(.5f * glow), NichirinGold.WithA(0f));
                Column(pen, .55f, 0f, .95f, NichirinHot.WithA(glow), NichirinHot.WithA(.3f * glow));
                return;
            }
            Column(pen, 1f, 1.15f * NichirinLine, 1f, NichirinInk, NichirinInk);
            Column(pen, 1f, 0f, 1f, NichirinGold, NichirinGold);
            Column(pen, .6f, 0f, .93f, NichirinHot, NichirinHot);
            NichirinTwine(pen, x, deck, lo, top, w * 2.2f, high, frame, true);

            void Column(in NichirinPen p, float share, float line, float upTo, Color middle, Color edge)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    p.Break();
                    for (int i = 0; i <= 24; i++)
                    {
                        float t = i / 24f * upTo, half = w * Mathf.Pow(1f - t, .62f) * (gone > 0f ? KMath.Smooth01(t * 4f) : 1f) * share + line;
                        Vector2 at = new(x, deck + Mathf.Lerp(lo, hi, t));
                        p.Add(at + new Vector2(side * half, 0f), at, edge, middle);
                    }
                    p.Break();
                }
            }
        }

        // One strand up round a post. All of it goes behind, then once more in front the turns on this side.
        static void NichirinTwine(in NichirinPen pen, float x, float deck, float lo, float top, float radius, float high, float frame, bool front)
        {
            const int Steps = 80;
            const float Turns = 7.6f;
            if (top - lo < .1f) return;
            for (int layer = 0; layer < (front ? 3 : 2); layer++)
            {
                pen.Break();
                for (int i = 0; i <= Steps; i++)
                {
                    float y = Mathf.Lerp(lo, top, i / (float)Steps), a = y * Turns - frame * .42f, r = radius * (1f - .55f * y / high) + .02f, near = Mathf.Cos(a);
                    float half = .022f * KMath.Smooth01((top - y) / .3f) * KMath.Smooth01((y - lo) / .12f + .3f);
                    if (half < .003f || (front && near < (layer == 2 ? .35f : -.05f))) { pen.Break(); continue; }
                    Vector2 p = new(x + Mathf.Sin(a) * r, deck + y), way = new Vector2(near * r * Turns, 1f).normalized, n = new(-way.y, way.x);
                    if (layer == 0) pen.Add(p + n * (half + NichirinLine), p - n * (half + NichirinLine), NichirinInk);
                    else if (layer == 1) pen.Add(p + n * half, p - n * half, front ? NichirinGold : NichirinShade);
                    else pen.Add(p + n * (half * .7f), p + n * (half * .1f), NichirinHot);
                }
                pen.Break();
            }
        }

        // =====================================================================================
        //  THE COUNTER STANCE
        // =====================================================================================
        /// <summary>
        /// He waits for the blow: a small wheel stands on the shaft at his hands, and its spokes go out one by one as the time for the catch runs out.
        /// </summary>
        internal void NichirinStance(Fighter f, MoveDef m)
        {
            float face = f.rig.facing, life = (m.total + 10) / 60f / Mathf.Clamp(f.PlaybackRate, .4f, 1f), ended = -1f, left = 12f;
            int entry = f.StateEntries;
            Vector2 at = default;
            Track("Nichirin stance", MeshKit.Alpha, NichirinBehind(f), life, (rib, u) =>
            {
                float now = u * life;
                bool on = f != null && f.rig != null && f.IsAttacking && f.move == m && f.StateEntries == entry;
                if (on)
                {
                    at = NichirinPen.In(f.SeenWeapon(.18f), face);
                    left = 12f * (1f - Mathf.InverseLerp(m.counterFrom, m.counterTo, f.MoveTime));
                }
                else if (ended < 0f) ended = now;
                // caught or left, it is let go of at once
                float going = ended < 0f ? 0f : (now - ended) * 60f / 6f, shown = left * (1f - going);
                if (shown <= .05f || going >= 1f) return on && f.MoveTime < m.counterTo;
                var pen = new NichirinPen(rib, face);
                float frame = now * 60f, radius = .40f * (.8f + .2f * NichirinOpen((frame + 1f) / 4f));
                NichirinPath.Rim(at, radius, radius, 90f, -270f);
                float length = NichirinPath.Length;
                NichirinCord(pen, .018f, .0125f, Vector3.one * length, Vector3.one * (length * (12f - shown) / 12f), 0f, -.12f * frame, .21f, .12f, .02f);
                for (int k = Mathf.FloorToInt(12f - shown); k < 12; k++)
                {
                    Vector2 d = KMath.Dir(75f - 30f * k);
                    float out_ = Mathf.Clamp01(k + 1f - (12f - shown));
                    NichirinRay(pen, at + d * (radius + .04f), d, .11f * out_, .026f * out_, false);
                    NichirinNeedle(pen, at + d * .1f, at + d * (radius - .03f), .007f * out_);
                }
                return true;
            });
        }

        // =====================================================================================
        //  FOOTWORK
        // =====================================================================================
        /// <summary>The thread of one dash and the beads on it. Kept by <see cref="NichirinFx"/>.</summary>
        internal sealed class NichirinThread
        {
            internal const int Most = 9;
            internal readonly Vector2[] at = new Vector2[Most];
            internal readonly float[] born = new float[Most];
            internal int count, generation;

            internal void Bead(Vector2 place)
            {
                if (count == Most) return;
                (at[count], born[count]) = (place, -1f);
                count++;
            }
        }

        /// <summary>
        /// A dash: beads of gold on one golden thread, each a step higher than the last, from his heel up. They hang where they were left and go out in the order
        /// they were born.
        /// </summary>
        internal void NichirinDash(NichirinThread thread, Fighter f, float face)
        {
            const float Life = 1.1f, Hang = 22f;
            int generation = ++thread.generation;
            thread.count = 0;
            Track("Nichirin dash", MeshKit.Alpha, NichirinBehind(f), Life, (rib, u) =>
            {
                if (thread.generation != generation) return false;
                float now = u * Life;
                int n = thread.count;
                for (int i = 0; i < n; i++) if (thread.born[i] < 0f) thread.born[i] = now;
                if (n == 0) return now < .1f;
                if ((now - thread.born[n - 1]) * 60f > Hang) return false;
                var pen = new NichirinPen(rib, face);
                int steps = (n - 1) * 6;
                for (int layer = 0; layer < 2 && n > 1; layer++)
                {
                    Vector2 last = default;
                    pen.Break();
                    for (int i = 0; i <= steps + 1; i++)
                    {
                        // one step behind, so that each piece knows the way it goes
                        int s = Mathf.Min(i, steps), j = Mathf.Min(n - 2, s / 6);
                        float t = s / 6f - j, age = (now - Mathf.Lerp(thread.born[j], thread.born[j + 1], t)) * 60f;
                        Vector2 p = Vector2.Lerp(thread.at[j], thread.at[j + 1], t) + new Vector2(0f, .025f * Mathf.Sin(s * 1.1f - age * .3f));
                        if (i > 0)
                        {
                            float half = .0125f * (1f - KMath.Smooth01(age / (Hang * .62f))) * KMath.Smooth01((steps - s) / 3f + .35f);
                            Vector2 way = (p - last).normalized, side = new(-way.y, way.x);
                            if (half < .002f || s == steps) pen.Break();
                            else
                            {
                                half += layer == 0 ? .009f : 0f;
                                pen.Add(last + side * half, last - side * half, layer == 0 ? NichirinInk : NichirinGold);
                            }
                        }
                        last = p;
                    }
                    pen.Break();
                }
                for (int i = 0; i < n; i++)
                {
                    float age = (now - thread.born[i]) * 60f, v = age / Hang;
                    if (v >= 1f) continue;
                    float size = .062f * (NichirinOpen(v * 6f) + .35f * Mathf.Max(0f, 1f - v * 5f)) * (1f - v * v);
                    NichirinBead(pen, thread.at[i] + new Vector2(0f, .10f * v * v), Vector2.up, size * 1.25f, size * .55f * (.35f + .65f * Mathf.Abs(Mathf.Cos(age * .22f + i))),
                        v < .3f ? NichirinHot : NichirinGold, .0095f);
                }
                return true;
            });
        }

        /// <summary>A foot comes down: two short spokes behind the heel. A landing is the half wheel, flat on the deck, larger the harder he lands.</summary>
        public void NichirinStep(Vector2 at, float weight, float face)
        {
            bool lands = weight >= .5f;
            Vector2 p = NichirinPen.In(at, face) + new Vector2(0f, .015f);
            NichirinShot("Nichirin step", lands ? NichirinFront : FightBuilder.FoeSortOrder - 26, false, 7f + 6f * weight, false, face, (pen, frame) =>
            {
                for (int i = 0; i < (lands ? 7 : 2); i++)
                {
                    float a = lands ? 30f * i : 150f - 30f * i, u = (frame - (lands ? Mathf.Abs(a - 90f) / 60f : 0f)) / (lands ? 7f + 5f * weight : 8f);
                    if (u < 0f || u >= 1f) continue;
                    Vector2 d = KMath.Dir(a);
                    float open = NichirinOpen(u * 2.5f) * (1f - .5f * u * u);
                    if (lands)
                    {
                        d.y *= .75f;
                        NichirinRay(pen, p + d * (.10f + .10f * weight + .12f * u), d.normalized, (.08f + .20f * weight) * open, (.018f + .014f * weight) * (1f - u * u), u < .4f);
                    }
                    else NichirinRay(pen, p + d * (.05f + .12f * u), d, (.06f + .12f * weight) * open, .022f * (1f - u * u), u < .4f);
                }
            });
        }

        /// <summary>Round the glaive standing in the deck he flies: a ring of the cord lies round the shaft at his height and is wound off it.</summary>
        public void NichirinRound(Fighter f, Vector2 at, float face)
        {
            Vector2 p = NichirinPen.In(at, face);
            const float Life = 18f;
            void Half(string name, int order, float side) => NichirinShot(name, order, false, Life, false, face, (pen, frame) =>
            {
                float u = frame / Life, open = NichirinOpen((frame + 2f) / 6f), radius = .95f * open;
                NichirinPath.Rim(p, radius, radius * .24f * side, 180f, 360f);
                float length = NichirinPath.Length, gone = KMath.Smooth01((u - .35f) / .65f);
                NichirinCord(pen, .036f, .021f, Vector3.one * length, new Vector3(gone, KMath.Smooth01((u - .30f) / .65f), KMath.Smooth01((u - .25f) / .65f)) * length, gone * .7f,
                    -.35f * frame, .36f, .16f, .10f);
                for (int i = side > 0f ? 0 : 1; i <= (side > 0f ? 6 : 5); i++)
                {
                    Vector2 d = KMath.Dir(180f + 30f * i), flat = new(d.x, d.y * .24f * side);
                    float shown = flat.magnitude, v = KMath.Smooth01((frame - 3f - i) / 9f);
                    NichirinRay(pen, p + flat * (radius + .07f), flat / shown, .20f * shown * open * (1f - v), .036f * (1f - v), v < .1f);
                }
            });
            Half("Nichirin round, near", NichirinFront, 1f);
            Half("Nichirin round, far", NichirinBehind(f), -1f);
        }
    }
}
