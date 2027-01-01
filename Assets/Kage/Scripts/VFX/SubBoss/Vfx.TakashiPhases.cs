using Kage.CombatLab;
using UnityEngine;
using static Kage.ActOnePlaces;

namespace Kage
{
    /// <summary>
    /// What is seen and heard of Takashi's last phase, the verdict and the catch of his rage art: the cues of TakashiCues.Domain.cs, with what each shows and plays. Flat shapes with hard edges in five
    /// colours: the void, two golds, fire and white. Crimson only where no guard helps. The scene, the fire on the sword and plain hits are not here (TakashiDomain, Vfx.Takashi.cs).
    /// </summary>
    internal static class TakashiPhaseCues
    {
        const string S = "boss_takashi_domain_", R = "boss_takashi_rage_";

        internal static void Register()
        {
            void On(string cue, string sound, System.Action<Vfx, Fighter, Vector2, CueArgs> show)
            {
                void Play(Vector2 at, in CueArgs a)
                {
                    if (a.owner == null || a.owner.rig == null) return;
                    if (sound != null) a.owner.CombatAudio?.PlayAt(at, sound);
                    if (Vfx.I != null) show?.Invoke(Vfx.I, a.owner, at, a);
                }
                EffectCues.Register(cue, Play);
            }

            On(TakashiCues.GiantFalls, null, null);                     // the giant's own sound and picture
            On(TakashiCues.Seal, S + "seal", (v, f, _, _) => v.TakashiSeal(f));
            On(TakashiCues.SkyBreaks, S + "breaks", (v, f, _, _) => v.TakashiOpens(f));
            On(TakashiCues.StandsInIt, S + "stands", (v, f, _, _) => { v.TakashiDeckRing(f, f.Pos.x, 1.9f, .5f); v.TakashiSpark(Weapon(f, .8f), .8f, 20f, false); });
            On(TakashiCues.LinesHang, null, (v, f, _, _) => v.TakashiSpark(Hand(f), .42f, 24f, false));
            On(TakashiCues.HorizonLifts, null, (v, f, _, _) => v.TakashiGathers(f, new Vector2(f.Pos.x + f.facing * .35f, Floor(f) + .05f), 12f, .8f));
            On(TakashiCues.HorizonFoot, S + "foot", (v, f, _, _) => { v.TakashiDeckRing(f, f.Pos.x + f.facing * .5f, 1.3f, .34f); v.TakashiFlames(f, f.Pos.x + f.facing * .5f, .7f, .45f, 7); });
            On(TakashiCues.HorizonRuns, null, (v, f, at, a) => v.TakashiCracks(f, a.follow != null ? a.follow.GetComponent<Hazard>() : null));
            On(TakashiCues.HorizonBreaks, S + "deck", (v, f, at, a) => v.TakashiDeckBreaks(f, at, a.size.x));
            On(TakashiCues.StepLow, null, (v, f, _, _) => v.TakashiGathers(f, Hips(f), 8f, .9f));
            On(TakashiCues.StepGone, S + "gone", (v, f, _, _) => v.TakashiGone(f, f.MarkedBlinkX, TakashiAbilities.BackAt));
            On(TakashiCues.StepThere, S + "there", (v, f, _, _) => v.TakashiDeckRing(f, f.Pos.x, 1.2f, .3f));
            On(TakashiCues.SunLeaps, S + "leap", (v, f, _, _) => { v.TakashiDeckRing(f, f.Pos.x, 1.4f, .4f); v.TakashiFallMark(f, 48f); });
            On(TakashiCues.SunLands, S + "sunfall", (v, f, _, _) => { float x = f.Pos.x + f.facing * 1.75f; v.TakashiDeckRing(f, x, 2.1f, .5f); v.TakashiFlames(f, x, 1.5f, 1.1f, 11); GameFeel.Shake(.3f); f.ArtHud?.NegativeFrames(2); });
            On(TakashiCues.HeelTurns, S + "heel", (v, f, _, _) => v.TakashiCrescent(f, new Vector2(.35f, 1.35f), .95f, 200f, 358f, .22f, .22f));
            On(TakashiCues.PalmPushes, S + "palm", (v, f, _, _) => v.TakashiPush(f));
            On(TakashiCues.KneelLifts, S + "kneel", (v, f, _, _) => v.TakashiGathers(f, f.Pos + Vector2.up * 2.5f, 17f, 1.5f));
            On(TakashiCues.KneelWarns, null, (v, f, at, a) => v.TakashiRingWarns(f, a.follow != null ? a.follow.GetComponent<Hazard>() : null));
            On(TakashiCues.KneelBursts, S + "burst", (v, f, at, a) => { v.TakashiBurst(f, at, a.size.x * .5f); GameFeel.Shake(.4f); });
            On(TakashiCues.LastHome, S + "home", (v, f, _, _) => v.TakashiSpark(Hips(f) + new Vector2(f.facing * .15f, .05f), .30f, 12f, false));
            On(TakashiCues.LastClicks, S + "click", (v, f, _, _) => { v.TakashiRound(Hips(f) + new Vector2(f.facing * .15f, .05f), .08f, .62f, .028f, .22f); f.ArtHud?.NegativeFrames(2); });
            On(TakashiCues.VerdictFalls, S + "verdict", (v, f, _, _) => v.TakashiDeckRing(f, f.Pos.x, 3.2f, .9f));
            On(TakashiCues.VerdictRises, S + "rises", (v, f, _, _) => v.TakashiHoverRings(f));
            On(TakashiCues.VerdictPoints, S + "points", (v, f, _, _) => { v.TakashiSpark(Hand(f), .9f, 26f, false); v.TakashiRound(Hand(f), .1f, 1.1f, .022f, .5f); });
            On(TakashiCues.ErasureLands, S + "lands", (v, f, _, _) => v.TakashiDeckRing(f, f.Pos.x, 1.6f, .4f));
            On(TakashiCues.ErasureGlints, null, (v, f, _, _) => { v.TakashiSpark(Hips(f) + new Vector2(f.facing * .2f, .05f), 1.15f, 18f, true); v.TakashiRound(Hips(f) + new Vector2(f.facing * .2f, .05f), .7f, .12f, .05f, 20f / 60f, true); });
            On(TakashiCues.ErasureGone, S + "gone", (v, f, _, _) => v.TakashiGone(f, float.NaN, 0f));
            On(TakashiCues.ErasureDraws, S + "draw", null);              // the line itself is the lane's (TakashiSeamTears)
            On(TakashiCues.BrokenKneels, S + "kneels", (v, f, _, _) => { v.TakashiDeckRing(f, f.Pos.x + f.facing * .5f, 1.5f, .5f); v.TakashiDeckStar(f, f.Pos.x + f.facing * .55f, 1.3f, 1.5f); });
            On(TakashiCues.BrokenRises, null, (v, f, _, _) => v.TakashiDeckRing(f, f.Pos.x, 1.0f, .3f));
            On(TakashiCues.RageCoils, R + "coil", (v, f, _, _) => v.TakashiRageRing(f));
            On(TakashiCues.RageRuns, R + "run", (v, f, _, _) => { v.TakashiRush(f); v.TakashiFlames(f, f.Pos.x, .8f, .6f, 7); });
            On(TakashiCues.RageSpent, null, (v, f, _, _) => v.TakashiDeckRing(f, f.Pos.x, .9f, .3f));
        }

        /// <summary>The hand he points with.</summary>
        static Vector2 Hand(Fighter f) => f.Sprites != null ? Point(f, SpritePoint.HandL, f.Pos + new Vector2(f.facing * .95f, 1.65f)) : f.rig.World(B.HandN, Vector2.zero);
    }

    public partial class Vfx
    {
        internal static readonly Color TkVoid = KMath.Hex("#050408"), TkSun = KMath.Hex("#FFB82E"), TkHot = KMath.Hex("#FFF6CC"), TkFire = KMath.Hex("#FF6E1A"), TkCrimson = KMath.Hex("#D0253A");

        // =====================================================================================  the shapes
        static float TkDie(int n) => Brush.Dice(n);

        /// <summary>A rent in the air from <paramref name="a"/> to <paramref name="b"/>: pointed at both ends, torn along both sides, in one flat colour.</summary>
        static void TkGash(Ribbon r, Vector2 a, Vector2 b, float half, float bow, int seed, float torn, Color c)
        {
            Vector2 span = b - a;
            if (half < .002f || c.a <= .02f || span.sqrMagnitude < 1e-4f) return;
            Vector2 n = new Vector2(-span.y, span.x).normalized;
            const int k = 24;
            r.Break();
            for (int i = 0; i <= k; i++)
            {
                float t = i / (float)k, w = half * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(t, .001f, .999f)), .62f);
                Vector2 p = a + span * t + n * (4f * bow * t * (1f - t));
                r.Add(p + n * (w * (1f + torn * (TkDie(seed + i * 3) * 2f - 1f))), p - n * (w * (1f + torn * (TkDie(seed + i * 3 + 97) * 2f - 1f))), c, c);
            }
            r.Break();
        }

        /// <summary>A line of even width, cut off square.</summary>
        static void TkBar(Ribbon r, Vector2 a, Vector2 b, float half, Color c)
        {
            Vector2 d = b - a;
            if (half < .001f || d.sqrMagnitude < 1e-6f) return;
            Vector2 n = new Vector2(-d.y, d.x).normalized * half;
            r.Break();
            r.Add(a + n, a - n, c, c);
            r.Add(b + n, b - n, c, c);
            r.Break();
        }

        /// <summary>A ring lying on the deck, or with <paramref name="flat"/> 1 standing in the air.</summary>
        static void TkHoop(Ribbon r, Vector2 c, float radius, float half, Color col, float flat = .15f, float from = 0f, float to = 360f)
        {
            if (radius < .01f || half < .001f) return;
            int seg = Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(to - from) / 9f), 6, 48);
            r.Break();
            for (int i = 0; i <= seg; i++)
            {
                Vector2 d = KMath.Dir(Mathf.Lerp(from, to, i / (float)seg));
                d.y *= flat;
                // the near side of a ring on the deck is the broader one
                float w = half * (flat < .9f ? 1f - .45f * d.y / flat : 1f);
                r.Add(c + d * (radius + w), c + d * Mathf.Max(0f, radius - w), col, col);
            }
            r.Break();
        }

        static float TkQuick(float t) => Brush.Out(Mathf.Clamp01(t));

        // =====================================================================================  the hanging lines
        /// <summary>
        /// A line that hangs. Three things say when it opens: it grows thicker, its light goes from gold to white, and a mark on either side closes on the place where it will be worst. A judgment goes
        /// through the whole picture, and the lane of the last draw is crimson with gold in it.
        /// </summary>
        internal void TakashiSeamHangs(Fighter f, TakashiSeam s)
        {
            bool lane = s.kind == TakashiSeam.Kind.Lane, judged = s.kind == TakashiSeam.Kind.Judgment;
            Track("TakashiSeam", MeshKit.Alpha, Order + 46, 6f, (r, _) =>
            {
                if (s.gone || s.Open || f == null) return false;
                float grown = TkQuick(s.near * (lane ? 3f : 4.5f)), near = s.near, half = s.half * grown;
                Vector2 d = s.Way, n = new(-d.y, d.x), a = s.at - d * half, b = s.at + d * half;
                float w = lane ? Mathf.Lerp(.010f, .034f, near * near) : judged ? Mathf.Lerp(.0045f, .0125f, near * near) : Mathf.Lerp(.008f, .019f, near * near);
                Brush.Splinter(r, a, b, 0f, w + .016f, .5f, TkVoid);
                if (lane) Brush.Splinter(r, a, b, 0f, w + .006f, .5f, TkCrimson);
                Brush.Splinter(r, a, b, 0f, lane ? w * .55f : w, .5f, Color.Lerp(TkSun, TkHot, near));
                // the two marks that close on it
                float apart = (lane ? 2.2f : judged ? 1.35f : .62f) * (1f - near) + .05f, tall = lane ? .26f : judged ? .17f : .11f;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2 p = s.at + d * (side * apart);
                    Brush.Splinter(r, p - n * (tall + .02f), p + n * (tall + .02f), 0f, .026f, .5f, TkVoid);
                    Brush.Splinter(r, p - n * tall, p + n * tall, 0f, .013f, .5f, lane ? TkCrimson : TkSun);
                }
                if (judged || lane) Brush.Spark(r, s.at, s.angle + 90f * near, (judged ? .20f : .30f) * (.55f + .6f * near), TkVoid, lane ? TkCrimson : TkHot);
                return true;
            });
        }

        /// <summary>It tears open: black, with the sun on its two edges, and shards of the air that was there. Then it is a thread again, and nothing.</summary>
        internal void TakashiSeamTears(Fighter f, TakashiSeam s)
        {
            bool lane = s.kind == TakashiSeam.Kind.Lane, judged = s.kind == TakashiSeam.Kind.Judgment;
            float half = lane ? 14f : judged ? 5.2f : s.half * 1.12f, wide = lane ? .30f : judged ? .15f : .115f, life = lane ? .62f : judged ? .36f : .30f;
            Vector2 at = s.at, d = s.Way;
            int seed = Mathf.RoundToInt(s.angle * 3f) + s.number * 17 + s.laid;
            Dyn("TakashiTear", MeshKit.Alpha, Order + 50, life, lane, (r, u) =>
            {
                float open = u < .12f ? TkQuick(u / .12f) : 1f - Brush.Smooth(.30f, 1f, u), along = half * (.72f + .28f * TkQuick(u * 5f));
                Vector2 a = at - d * along, b = at + d * along;
                float w = wide * open;
                if (lane) TkGash(r, a, b, w * 1.9f, 0f, seed + 5, .24f, TkCrimson);
                TkGash(r, a, b, w * 1.42f + .012f * open, 0f, seed, .30f, u < .5f ? TkSun : TkFire);
                TkGash(r, a, b, w, 0f, seed + 41, .36f, TkVoid);
                // on its first two frames it is all light
                if (u < .11f) Brush.Splinter(r, a, b, 0f, wide * .8f, .5f, Color.white);
                else if (open > .6f) Brush.Splinter(r, a, b, 0f, .008f * open, .5f, TkHot);
            });
            TakashiFlecks(at, d, lane ? 16 : judged ? 10 : 7, lane ? 2.4f : judged ? 1.3f : .75f, seed);
        }

        /// <summary>Flat shards, black with a lit edge, thrown off both sides of a line.</summary>
        void TakashiFlecks(Vector2 at, Vector2 along, int count, float spread, int seed, float size = .075f, float force = 1f)
        {
            Vector2 n = new(-along.y, along.x);
            Dyn("TakashiFlecks", MeshKit.Alpha, Order + 52, .46f, false, (r, u) =>
            {
                float t = u * .46f, left = 1f - u * u;
                for (int i = 0; i < count; i++)
                {
                    float side = i % 2 == 0 ? 1f : -1f, k = TkDie(seed + i * 7);
                    Vector2 p = at + along * ((TkDie(seed + i) * 2f - 1f) * spread) + n * (side * (.05f + (1.2f + 2.6f * k) * force * t)) + Vector2.down * (3.4f * t * t) + along * ((k - .5f) * 1.6f * t);
                    Vector2 e = KMath.Dir(seed * 11f + i * 73f + side * 420f * t) * (size * (.5f + k) * left), q = new(-e.y * .55f, e.x * .55f);
                    // a long splinter of black glass, lit along its upper edge alone; every fourth is all light
                    e *= 1f + .9f * TkDie(seed + i * 13);
                    Color lit = i % 3 == 0 ? TkHot : TkSun, glass = i % 4 == 3 ? TkSun : TkVoid;
                    Vector2 up = Vector2.up * ((.012f + size * .10f) * left);
                    r.AddTriangle(p + e + up, p + q * .55f - e * .1f + up, p - q * .4f - e + up, lit, lit, lit);
                    r.AddTriangle(p + e, p + q * .55f - e * .1f, p - q * .4f - e, glass, glass, glass);
                }
            });
        }

        // =====================================================================================  on the mirror
        int UnderThem(Fighter f, int under) => BehindBoth(f, under);

        internal void TakashiDeckRing(Fighter f, float x, float radius, float seconds)
        {
            Vector2 c = new(x, Floor(f) + .015f);
            Dyn("TakashiDeckRing", MeshKit.Alpha, UnderThem(f, 8), seconds, false, (r, u) =>
            {
                float go = TkQuick(u * 1.15f), w = .034f * (1f - u);
                TkHoop(r, c, radius * go, w + .012f * (1f - u), TkVoid);
                TkHoop(r, c, radius * go, w, u < .35f ? TkHot : TkSun);
                TkHoop(r, c, radius * .58f * go, w * .55f, TkSun);
            });
        }

        /// <summary>Flat tongues of fire that stand up off the deck and are gone: the tall ones in the middle.</summary>
        internal void TakashiFlames(Fighter f, float x, float half, float height, int count)
        {
            float floor = Floor(f);
            int seed = Mathf.RoundToInt(x * 37f) + count;
            Dyn("TakashiFlames", MeshKit.Alpha, Order + 30, .42f, false, (r, u) =>
            {
                for (int pass = 0; pass < 3; pass++)
                    for (int i = 0; i < count; i++)
                    {
                        float s = count > 1 ? i / (count - 1f) * 2f - 1f : 0f, k = TkDie(seed + i), late = Mathf.Clamp01((u - .12f * Mathf.Abs(s)) / (1f - .12f * Mathf.Abs(s)));
                        float h = height * (1f - .55f * Mathf.Abs(s)) * (.6f + .6f * k) * TkQuick(late * 4f) * (1f - Brush.Smooth(.35f, 1f, late)), w = .085f * (.7f + .6f * k) * (1f - late);
                        if (h < .03f) continue;
                        float big = pass == 0 ? 1.18f : pass == 1 ? 1f : .55f;
                        Vector2 foot = new(x + s * half * (1f + .18f * late), floor + .01f), top = foot + new Vector2(s * .35f * height + .1f * (k - .5f), h * big);
                        Brush.Splinter(r, foot, top, .05f * (k - .5f), w * (pass == 0 ? 1.5f : pass == 1 ? 1f : .45f), .22f, pass == 0 ? TkVoid : pass == 1 ? TkFire : TkHot);
                    }
            });
        }

        /// <summary>A crack along the deck as it goes from one place to another: the same crooked way every time it is asked for.</summary>
        static Vector2 TkCrackAt(Vector2 a, Vector2 b, int seed, float t)
        {
            float s = t * 11f;
            int k = (int)s;
            float off = Mathf.Lerp(TkDie(seed + k), TkDie(seed + k + 1), s - k) - .5f;
            Vector2 p = Vector2.Lerp(a, b, t);
            return p + new Vector2(0f, off * .17f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * .9f + .05f)));
        }

        static void TkCrackLine(Ribbon r, Vector2 a, Vector2 b, int seed, float to, float half, Color c)
        {
            if (to <= .01f) return;
            r.Break();
            const int n = 30;
            for (int i = 0; i <= n; i++)
            {
                float t = to * i / n, w = half * Mathf.Clamp01((to - t) * 7f + .12f) * (.7f + .6f * TkDie(seed + i));
                Vector2 p = TkCrackAt(a, b, seed, t);
                r.Add(p + Vector2.up * w, p - Vector2.up * w, c, c);
            }
            r.Break();
        }

        /// <summary>The cracks run along the mirror to where Kage stood, and go round that place in a ring that fills up with them until it breaks.</summary>
        internal void TakashiCracks(Fighter f, Hazard h)
        {
            if (h == null) return;
            Vector2 from = new(f.Pos.x + f.facing * .45f, Floor(f) + .02f), to = new(h.Centre.x, Floor(f) + .02f);
            float half = h.Def.size.x * .5f;
            int seed = Mathf.RoundToInt(from.x * 91f);
            Track("TakashiCracks", MeshKit.Alpha, UnderThem(f, 7), 4f, (r, _) =>
            {
                if (h == null || !h.Alive || h.Phase != HazardPhase.Telegraph) return false;
                float u = Mathf.Clamp01(h.Age / (float)Mathf.Max(1, h.TelegraphFrames)), run = TkQuick(u * 1.9f), fill = Mathf.Clamp01((u - .38f) / .62f);
                for (int pass = 0; pass < 2; pass++)
                {
                    Color c = pass == 0 ? TkVoid : Color.Lerp(TkSun, TkHot, u);
                    float w = pass == 0 ? .030f : .012f;
                    for (int i = 0; i < 3; i++) TkCrackLine(r, from, to + new Vector2((i - 1) * half * .55f, (i - 1) * .035f), seed + i * 50, run, w * (i == 1 ? 1.25f : .8f), c);
                    // how wide it will be: two ends, and a ring that closes from both of them
                    TkHoop(r, to, half, pass == 0 ? .022f : .011f, c, .13f, 180f - 180f * fill, 180f + 180f * fill);
                    for (int side = -1; side <= 1; side += 2) TkBar(r, to + new Vector2(side * half, -.05f), to + new Vector2(side * half, .10f + .22f * u), pass == 0 ? .030f : .014f, c);
                    for (int i = 0; i < 9; i++)
                    {
                        if (fill * 9f < i) break;
                        Vector2 d = KMath.Dir(i * 137f + seed);
                        d.y *= .13f;
                        TkCrackLine(r, to, to + d * (half * .95f), seed + i * 13, Mathf.Clamp01(fill * 9f - i), w * .7f, c);
                    }
                }
                return true;
            });
        }

        /// <summary>The deck breaks up: plates of black glass stand up out of it, lit from under, and go over.</summary>
        internal void TakashiDeckBreaks(Fighter f, Vector2 at, float width)
        {
            float floor = Floor(f), half = width * .5f;
            int seed = Mathf.RoundToInt(at.x * 53f);
            Dyn("TakashiPlates", MeshKit.Alpha, Order + 31, .60f, false, (r, u) =>
            {
                float up = TkQuick(u * 4.2f), left = 1f - Brush.Smooth(.45f, 1f, u);
                const int n = 9;
                for (int pass = 0; pass < 2; pass++)
                    for (int i = 0; i < n; i++)
                    {
                        float s = i / (n - 1f) * 2f - 1f, k = TkDie(seed + i * 5), h = (1.25f - .72f * Mathf.Abs(s)) * (.65f + .55f * k) * up * left, w = (.17f + .09f * k) * left, grow = pass == 0 ? .030f * left : 0f;
                        if (h < .04f) continue;
                        Vector2 foot = new(at.x + s * half, floor), top = foot + new Vector2(s * (.30f + .5f * u) + .18f * (k - .5f), h);
                        Color c = pass == 0 ? (i % 3 == 1 ? TkHot : TkSun) : TkVoid;
                        // a slab: broad at the foot, broken off slanting
                        r.Break();
                        r.Add(foot + new Vector2(-w - grow, -.01f), foot + new Vector2(w + grow, -.01f), c, c);
                        r.Add(Vector2.Lerp(foot, top, .7f) + new Vector2(-w * .82f - grow, 0f), Vector2.Lerp(foot, top, .8f) + new Vector2(w * .66f + grow, 0f), c, c);
                        r.Add(top + new Vector2(-w * .1f - grow * .4f, grow * 1.4f), top + new Vector2(w * .04f, grow * 1.4f), c, c);
                        r.Break();
                    }
                TkHoop(r, new Vector2(at.x, floor + .015f), half * (1f + .35f * TkQuick(u * 2f)), .030f * (1f - u), TkSun, .13f);
            });
            TakashiFlecks(new Vector2(at.x, floor + .35f), Vector2.right, 14, half * .9f, seed, .10f, 1.5f);
        }

        /// <summary>The reach of the burst round him: a ring on the deck that stands from the start, and another that runs in from it and is at the blade as it comes.</summary>
        internal void TakashiRingWarns(Fighter f, Hazard h)
        {
            if (h == null) return;
            float half = h.Def.size.x * .5f;
            Track("TakashiRingWarns", MeshKit.Alpha, UnderThem(f, 7), 4f, (r, _) =>
            {
                if (h == null || !h.Alive || h.Phase != HazardPhase.Telegraph) return false;
                float u = Mathf.Clamp01(h.Age / (float)Mathf.Max(1, h.TelegraphFrames)), came = TkQuick(u * 4f);
                Vector2 c = new(h.Centre.x, Floor(f) + .02f);
                for (int pass = 0; pass < 2; pass++)
                {
                    Color col = pass == 0 ? TkVoid : Color.Lerp(TkSun, TkHot, u);
                    float w = pass == 0 ? .034f : .016f;
                    TkHoop(r, c, half * came, w, col);
                    TkHoop(r, c, half * (1f - u * u), w * .8f, col);
                    for (int side = -1; side <= 1; side += 2) TkBar(r, c + new Vector2(side * half * came, -.05f), c + new Vector2(side * half * came, .12f + .30f * u), pass == 0 ? .032f : .015f, col);
                }
                return true;
            });
        }

        /// <summary>The kneeling sun goes off: a wheel of flat rays out of the blade, and fire along the whole ring.</summary>
        internal void TakashiBurst(Fighter f, Vector2 at, float radius)
        {
            float floor = Floor(f);
            int seed = Mathf.RoundToInt(at.x * 29f);
            Vector2 c = new(at.x + f.facing * .4f, floor + .05f);
            Dyn("TakashiBurst", MeshKit.Alpha, Order + 29, .46f, false, (r, u) =>
            {
                float go = TkQuick(u * 2.6f), left = 1f - Brush.Smooth(.35f, 1f, u);
                for (int pass = 0; pass < 3; pass++)
                    for (int i = 0; i < 17; i++)
                    {
                        // rays over the deck only, a long one and a short one in turn
                        float angle = 4f + 172f * i / 16f, k = TkDie(seed + i), far = radius * (i % 2 == 0 ? 1f : .68f) * (.82f + .28f * k) * go;
                        Vector2 d = KMath.Dir(angle);
                        d.y *= .74f;
                        float w = (i % 2 == 0 ? .135f : .085f) * left;
                        Brush.Splinter(r, c + d * (far * .55f * TkQuick(u * 1.4f)), c + d * (far * (pass == 0 ? 1.05f : 1f)), 0f, w * (pass == 0 ? 1.45f : pass == 1 ? 1f : .42f), .28f, pass == 0 ? TkVoid : pass == 1 ? (i % 3 == 0 ? TkFire : TkSun) : TkHot);
                    }
                TkHoop(r, new Vector2(at.x, floor + .02f), radius * go, .055f * left, TkVoid);
                TkHoop(r, new Vector2(at.x, floor + .02f), radius * go, .034f * left, TkHot);
            });
            TakashiFlames(f, at.x - radius * .8f, .35f, .8f, 4);
            TakashiFlames(f, at.x + radius * .8f, .35f, .8f, 4);
        }

        /// <summary>Cracks round a point of the deck that stay a while: where the sword stands in it.</summary>
        internal void TakashiDeckStar(Fighter f, float x, float radius, float seconds)
        {
            Vector2 c = new(x, Floor(f) + .02f);
            int seed = Mathf.RoundToInt(x * 71f);
            Dyn("TakashiDeckStar", MeshKit.Alpha, UnderThem(f, 7), seconds, false, (r, u) =>
            {
                float go = TkQuick(u * 7f), left = 1f - Brush.Smooth(.7f, 1f, u);
                for (int pass = 0; pass < 2; pass++)
                    for (int i = 0; i < 9; i++)
                    {
                        Vector2 d = KMath.Dir(i * 40f + 30f * TkDie(seed + i));
                        d.y *= .14f;
                        TkCrackLine(r, c, c + d * (radius * (.6f + .5f * TkDie(seed + i * 3))), seed + i * 19, go, (pass == 0 ? .026f : .010f) * left, pass == 0 ? TkVoid : TkSun);
                    }
            });
        }

        // =====================================================================================  in the air
        internal void TakashiSpark(Vector2 at, float size, float frames, bool danger)
        {
            Dyn("TakashiSpark", MeshKit.Alpha, Order + 54, frames / 60f, false, (r, u) =>
            {
                float s = size * (u < .18f ? TkQuick(u / .18f) : 1f - Brush.Smooth(.18f, 1f, u));
                if (danger) Brush.Spark(r, at, 0f, s * 1.25f, TkVoid, TkCrimson);
                Brush.Spark(r, at, 0f, danger ? s * .78f : s, danger ? TkCrimson : TkVoid, TkHot);
            });
        }

        /// <summary>A ring in the air that opens, or closes, in even steps of light.</summary>
        internal void TakashiRound(Vector2 at, float from, float to, float half, float seconds, bool danger = false)
        {
            Dyn("TakashiRound", MeshKit.Alpha, Order + 48, seconds, false, (r, u) =>
            {
                float rad = Mathf.Lerp(from, to, to > from ? TkQuick(u) : u * u), w = half * (to > from ? 1f - u : .5f + .5f * u);
                TkHoop(r, at, rad, w + .014f, TkVoid, 1f);
                TkHoop(r, at, rad, w, danger ? TkCrimson : TkSun, 1f);
                if (danger) TkHoop(r, at, rad, w * .38f, TkHot, 1f);
            });
        }

        /// <summary>Light drawn in to a place, in short straight lines.</summary>
        internal void TakashiGathers(Fighter f, Vector2 at, float frames, float from)
        {
            int seed = Mathf.RoundToInt(at.x * 43f);
            Dyn("TakashiGathers", MeshKit.Alpha, Order + 42, frames / 60f, false, (r, u) =>
            {
                for (int i = 0; i < 10; i++)
                {
                    float t = Mathf.Clamp01(u * 1.35f - .35f * TkDie(seed + i)), near = 1f - t * t;
                    if (t <= 0f || near < .06f) continue;
                    Vector2 d = KMath.Dir(i * 36f + 20f * TkDie(seed + i * 5));
                    Vector2 a = at + d * (from * near), b = at + d * (from * Mathf.Min(1.1f, near + .30f * near + .05f));
                    Brush.Splinter(r, a, b, 0f, .020f, .2f, TkVoid);
                    Brush.Splinter(r, a, b, 0f, .010f, .2f, TkSun);
                }
            });
        }

        /// <summary>A crescent in the air before him: black, the outer edge gold. Angles and place in his own frame, in metres.</summary>
        internal void TakashiCrescent(Fighter f, Vector2 at, float radius, float from, float to, float width, float seconds)
        {
            Vector2 c = f.Pos + new Vector2(at.x * f.facing, at.y);
            float face = f.facing;
            Dyn("TakashiCrescent", MeshKit.Alpha, Order + 40, seconds, false, (r, u) =>
            {
                float head = TkQuick(u * 3f), tail = Brush.Smooth(.25f, 1f, u);
                for (int pass = 0; pass < 3; pass++)
                {
                    r.Break();
                    for (int i = 0; i <= 26; i++)
                    {
                        float t = Mathf.Lerp(tail, head, i / 26f), w = width * Mathf.Sin(Mathf.PI * Mathf.Clamp01(i / 26f)) * (pass == 0 ? 1.15f : pass == 1 ? 1f : .22f);
                        Vector2 d = KMath.Dir(Mathf.Lerp(from, to, t));
                        d.x *= face;
                        d.y *= .55f;
                        float outer = radius + (pass == 0 ? .03f : 0f);
                        Color col = pass == 0 ? TkSun : pass == 1 ? TkVoid : TkHot;
                        r.Add(c + d * outer, c + d * (outer - w), col, col);
                    }
                    r.Break();
                }
            });
        }

        /// <summary>The palm: two bent walls of air, one after the other.</summary>
        internal void TakashiPush(Fighter f)
        {
            Vector2 at = f.Pos + new Vector2(f.facing * .95f, 1.3f);
            float face = f.facing;
            Dyn("TakashiPush", MeshKit.Alpha, Order + 38, .30f, false, (r, u) =>
            {
                for (int i = 0; i < 2; i++)
                {
                    float t = Mathf.Clamp01(u * 1.3f - .28f * i);
                    if (t <= 0f) continue;
                    Vector2 c = at + new Vector2(face * (1.15f * TkQuick(t) - .55f), 0f);
                    float mid = face > 0f ? 0f : 180f, w = (.07f - .025f * i) * (1f - t);
                    TkHoop(r, c, .62f - .12f * i, w + .018f * (1f - t), TkVoid, 1f, mid - 62f, mid + 62f);
                    TkHoop(r, c, .62f - .12f * i, w, i == 0 ? TkHot : TkSun, 1f, mid - 62f, mid + 62f);
                }
            });
        }

        /// <summary>Gone: his outline in black for a blink, cut from top to bottom by a thread of gold. Where he will stand a ring closes on the mirror, and a thread stands over it until he is there.</summary>
        internal void TakashiGone(Fighter f, float thereX, float until)
        {
            Ghost(f.rig, TkVoid, .16f);
            TakashiEcho(f, f.Sprites?.Clip?.id, -1, f.Pos, f.facing, .16f, true);
            Vector2 was = f.Pos;
            Dyn("TakashiGone", MeshKit.Alpha, Order + 44, .20f, false, (r, u) => TkSlit(r, was + Vector2.up * 1.15f, 1.35f * (1f - u * u), .05f * (1f - u)));
            if (float.IsNaN(thereX)) return;
            var m = f.move;
            float start = f.MoveTime;
            Vector2 c = new(thereX, Floor(f) + .02f);
            Track("TakashiWillStand", MeshKit.Alpha, Order + 43, 1.5f, (r, _) =>
            {
                if (!Playing(f, m) || f.MoveTime >= until) return false;
                float u = Mathf.Clamp01((f.MoveTime - start) / Mathf.Max(1f, until - start));
                TkHoop(r, c, Mathf.Lerp(1.15f, .34f, u), .030f, TkVoid);
                TkHoop(r, c, Mathf.Lerp(1.15f, .34f, u), .016f, TkSun);
                TkSlit(r, c + Vector2.up * 1.1f, 1.15f * TkQuick(u * 2f), .012f + .03f * u * u);
                return true;
            });
        }

        static void TkSlit(Ribbon r, Vector2 c, float half, float w)
        {
            if (half < .02f || w < .002f) return;
            Brush.Splinter(r, c - Vector2.up * half, c + Vector2.up * half, 0f, w + .02f, .5f, TkVoid);
            Brush.Splinter(r, c - Vector2.up * half, c + Vector2.up * half, 0f, w, .5f, TkSun);
            Brush.Splinter(r, c - Vector2.up * (half * .8f), c + Vector2.up * (half * .8f), 0f, w * .4f, .5f, TkHot);
        }

        /// <summary>Where Sunfall comes down: a ring that goes with him over the deck and closes as he falls.</summary>
        internal void TakashiFallMark(Fighter f, float until)
        {
            var m = f.move;
            float start = f.MoveTime;
            Track("TakashiFallMark", MeshKit.Alpha, UnderThem(f, 7), 2f, (r, _) =>
            {
                if (!Playing(f, m) || f.MoveTime >= until) return false;
                float u = Mathf.Clamp01((f.MoveTime - start) / (until - start));
                Vector2 c = new(f.Pos.x + f.facing * Mathf.Lerp(2.6f, 1.75f, u), Floor(f) + .02f);
                for (int pass = 0; pass < 2; pass++)
                {
                    Color col = pass == 0 ? TkVoid : Color.Lerp(TkSun, TkHot, u);
                    TkHoop(r, c, .95f, pass == 0 ? .030f : .014f, col);
                    TkHoop(r, c, Mathf.Lerp(2.4f, .95f, u), pass == 0 ? .026f : .012f, col);
                }
                return true;
            });
        }

        // =====================================================================================  the entry, the verdict
        /// <summary>The seal: three rings close on his palms, one on each beat of the heart, and a hair of light stands through him from the deck up.</summary>
        internal void TakashiSeal(Fighter f)
        {
            var m = f.move;
            float start = f.MoveTime;
            Track("TakashiSeal", MeshKit.Alpha, UnderThem(f, 6), 2f, (r, _) =>
            {
                float t = f == null ? 0f : f.MoveTime - start, whole = TakashiAbilities.SealTo - TakashiAbilities.SealAt;
                if (!Playing(f, m) || t >= whole) return false;
                Vector2 c = Chest(f) + new Vector2(f.facing * .18f, .02f);
                for (int i = 0; i < 3; i++)
                {
                    float u = (t - 14f * i) / 15f;
                    if (u <= 0f) continue;
                    float rad = Mathf.Lerp(1.9f - .2f * i, .42f + .20f * i, TkQuick(u)), w = .010f + .012f * (1f - Mathf.Clamp01(u));
                    TkHoop(r, c, rad, w + .010f, TkVoid, 1f);
                    TkHoop(r, c, rad, w, TkSun, 1f);
                    // what is written on it: short strokes across it, each ring turned the other way
                    int marks = 12 + 6 * i;
                    for (int k = 0; k < marks; k++)
                    {
                        Vector2 d = KMath.Dir(k * 360f / marks + (i % 2 == 0 ? t : -t) * .8f);
                        TkBar(r, c + d * (rad + .025f), c + d * (rad + .075f + .05f * (k % 3 == 0 ? 1f : 0f)), .006f, TkSun);
                    }
                }
                TkSlit(r, c, 2.2f * TkQuick(t / 30f), .006f + .008f * t / whole);
                return true;
            });
        }

        /// <summary>The sky breaks: cracks from his breast through the whole picture, and the air goes out in flat shards.</summary>
        internal void TakashiOpens(Fighter f)
        {
            Vector2 c = Chest(f);
            TakashiGlass(c, 7.5f, .40f, 11, 611);
            TakashiFlecks(c, Vector2.right, 22, .9f, 77, .12f, 3.2f);
            TakashiDeckRing(f, f.Pos.x, 4.5f, .9f);
        }

        /// <summary>Glass that gives way round a point: crooked rays, and two rings of cracks across them.</summary>
        void TakashiGlass(Vector2 c, float radius, float seconds, int rays, int seed)
        {
            Dyn("TakashiGlass", MeshKit.Alpha, Order + 56, seconds, true, (r, u) =>
            {
                float go = TkQuick(u * 6f), left = 1f - Brush.Smooth(.4f, 1f, u);
                for (int pass = 0; pass < 2; pass++)
                {
                    Color col = pass == 0 ? TkVoid : u < .2f ? Color.white : TkHot;
                    float grow = pass == 0 ? .020f * left : 0f;
                    for (int i = 0; i < rays; i++)
                    {
                        float far = radius * (.55f + .45f * TkDie(seed + i)) * go, turn = i * 360f / rays + 14f * TkDie(seed + i * 3);
                        Vector2 d = KMath.Dir(turn), n = new(-d.y, d.x);
                        // one crooked line that runs out to nothing
                        r.Break();
                        for (int k = 0; k <= 6; k++)
                        {
                            float w = .022f * (1f - k / 6f) * left + (k < 6 ? grow * (1f - k / 7f) : 0f);
                            Vector2 p = c + KMath.Dir(turn + 11f * (TkDie(seed + i * 7 + k) - .5f) * Mathf.Clamp01(k * .5f)) * (far * k / 6f);
                            r.Add(p + n * w, p - n * w, col, col);
                        }
                        r.Break();
                        if (i % 2 == 1) continue;
                        // across to the next ray but one
                        Vector2 e = KMath.Dir((i + 2) * 360f / rays + 14f * TkDie(seed + i * 3 + 6));
                        float at = far * (.30f + .22f * TkDie(seed + i * 11));
                        Brush.Splinter(r, c + d * at, c + e * (at * 1.08f), 0f, .010f * left + grow, .5f, col);
                    }
                }
            });
        }

        /// <summary>He hangs: a ring goes out on the mirror under him every half second, as long as he is up there.</summary>
        internal void TakashiHoverRings(Fighter f)
        {
            float since = 0f;
            Track("TakashiHovers", MeshKit.Alpha, UnderThem(f, 7), 8f, (r, u) =>
            {
                since = u * 8f;
                if (f == null || f.rig == null || !TakashiAbilities.InVerdict(f) || f.Pos.y - Floor(f) < .05f && since > .5f) return false;
                Vector2 c = new(f.Pos.x, Floor(f) + .02f);
                for (int i = 0; i < 2; i++)
                {
                    float t = Mathf.Repeat(since * .9f + i * .5f, 1f), w = .018f * (1f - t);
                    TkHoop(r, c, .3f + 1.7f * t, w + .008f * (1f - t), TkVoid);
                    TkHoop(r, c, .3f + 1.7f * t, w, TkHot);
                }
                return true;
            });
        }

        /// <summary>The verdict is broken: the air round the place where it was met comes apart like a pane.</summary>
        internal void TakashiShatters(Fighter f, Vector2 at)
        {
            TakashiGlass(at, 5.5f, .70f, 13, 313);
            TakashiFlecks(at, Vector2.right, 30, 1.4f, 41, .17f, 2.6f);
            TakashiSpark(at, 1.5f, 22f, false);
            TakashiRound(at, .2f, 2.6f, .05f, .4f);
        }

        // =====================================================================================  the catch
        /// <summary>
        /// He coils: the ring of his guard burns, hollow and hard, with teeth of fire that turn. It closes for the 20 frames until he runs. On the deck before him lies how far he will come.
        /// </summary>
        internal void TakashiRageRing(Fighter f)
        {
            var m = f.move;
            float start = f.MoveTime, face = f.facing, reach = 4.4f;
            Track("TakashiRageRing", MeshKit.Alpha, Order + 41, 1.5f, (r, _) =>
            {
                if (!Playing(f, m) || f.MoveTime >= TakashiAbilities.RageRuns + 2) return false;
                float u = Mathf.Clamp01((f.MoveTime - start) / (TakashiAbilities.RageRuns - start)), came = TkQuick(u * 5f);
                Vector2 c = Weapon(f, .04f);
                float rad = Mathf.Lerp(.92f, .40f, u * u) * came;
                // drawn on threes, as fire is
                int tick = (int)((f.MoveTime - start) / 3f);
                for (int pass = 0; pass < 3; pass++)
                    for (int i = 0; i < 17; i++)
                    {
                        // tongues that lie along the ring and lick off it, a long one among short ones
                        float a = i * 360f / 17f + tick * 9f + 8f * TkDie(i * 7), k = TkDie(i + tick * 31), lick = (i + tick) % 4 == 0 ? .62f : .26f;
                        Vector2 d = KMath.Dir(a), w = KMath.Dir(a + 66f);
                        float h = (lick + .16f * k) * came * (pass == 0 ? 1.10f : pass == 1 ? 1f : .58f);
                        Brush.Splinter(r, c + d * (rad * .97f), c + d * rad + w * h, -.16f * h, (pass == 0 ? .082f : pass == 1 ? .058f : .026f) * came * (.6f + lick), .18f, pass == 0 ? TkVoid : pass == 1 ? TkCrimson : TkSun);
                    }
                TkHoop(r, c, rad, .060f * came, TkVoid, 1f);
                TkHoop(r, c, rad, .042f * came, TkSun, 1f);
                TkHoop(r, c, rad, .016f * came, TkHot, 1f);
                // the lane on the deck
                Vector2 foot = new(f.Pos.x + face * .4f, Floor(f) + .02f);
                float far = reach * TkQuick(u * 2.2f);
                for (int pass = 0; pass < 2; pass++)
                {
                    Color col = pass == 0 ? TkVoid : TkCrimson;
                    float w = pass == 0 ? .030f : .014f;
                    TkBar(r, foot + Vector2.up * .05f, foot + new Vector2(face * far, .05f), w, col);
                    TkBar(r, foot - Vector2.up * .07f, foot + new Vector2(face * far, -.07f), w, col);
                    for (int i = 0; i < 4; i++)
                    {
                        float x = far * Mathf.Repeat(i * .25f + u * .9f, 1f);
                        Vector2 p = foot + new Vector2(face * x, -.01f);
                        TkBar(r, p + new Vector2(-face * .10f, .05f), p, w, pass == 0 ? TkVoid : TkSun);
                        TkBar(r, p + new Vector2(-face * .10f, -.05f), p, w, pass == 0 ? TkVoid : TkSun);
                    }
                }
                return true;
            });
        }

        /// <summary>He runs: three long wedges that lie behind him, black and fire.</summary>
        internal void TakashiRush(Fighter f)
        {
            var m = f.move;
            float from = f.Pos.x, face = f.facing;
            Track("TakashiRush", MeshKit.Alpha, UnderThem(f, 5), 1.2f, (r, u) =>
            {
                if (!Playing(f, m) && f.Art == null || u > .5f) return false;
                float left = 1f - u * 2f, x = f.Art != null ? from + face * 3.8f : f.Pos.x;
                for (int pass = 0; pass < 3; pass++)
                    for (int i = 0; i < 3; i++)
                    {
                        Vector2 a = new(x + face * .1f, Floor(f) + .55f + .48f * i), b = new(Mathf.Lerp(x, from, .55f + .2f * i % .45f + .25f), a.y + .05f * (i - 1));
                        Brush.Splinter(r, a, b, .04f * (i - 1), (pass == 0 ? .12f : pass == 1 ? .08f : .030f) * left, .14f, pass == 0 ? TkVoid : pass == 1 ? TkFire : TkHot);
                    }
                return true;
            });
        }
    }
}
