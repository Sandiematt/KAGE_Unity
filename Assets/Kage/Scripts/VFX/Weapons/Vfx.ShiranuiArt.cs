using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The twelve ghost lanterns of <see cref="HundredLanternsArt"/>: each leaves the end of the staff that struck, finds its place in a ring round the foe and goes round with it. Later they
    /// lean in, wind inwards and go off. They are numbered from the oldest.
    /// </summary>
    internal sealed class ShiranuiHalo
    {
        internal const int Count = 12;
        internal struct Lamp { public bool lit, rear, seen; public float born, burst; public Vector2 from, at; }

        internal readonly Lamp[] all = new Lamp[Count];
        internal readonly float seed = Random.value * 30f;
        internal Fighter kage;
        /// <summary>The middle of the ring and its two radii, metres.</summary>
        internal Vector2 centre, seenCentre;
        internal float wide, high;
        /// <summary>The way it goes round, 1 or -1; how fast it should and how fast it does, degrees a second; how far it has come.</summary>
        internal float way = 1f, wants = 50f, speed = 50f, turned;
        internal bool gone;
        internal float now, leans = -1f, winds = -1f, takes = 1f, left = -1f;

        internal void Light(int i, bool rear) => all[i] = new Lamp { lit = true, rear = rear, born = now, burst = -1f };
        internal void Lean() { if (leans < 0f) leans = now; }
        /// <summary>They wind inwards, for this many seconds.</summary>
        internal void Wind(float seconds) { if (winds < 0f) (winds, takes, wants) = (now, seconds, 430f); }
        internal void Burst(int i) { if (all[i].lit && all[i].burst < 0f) all[i].burst = now; }
        internal void Leave() { if (left < 0f) left = now; }
        /// <summary>None of it is there in the next picture.</summary>
        internal void Vanish() => gone = true;

        internal void Advance(float to)
        {
            float dt = to - now;
            if (dt <= 0f) return;
            now = to;
            speed = KMath.Damp(speed, wants, 7f, dt);
            turned += speed * dt;
            seenCentre = KMath.Damp(seenCentre, centre, 10f, dt);
        }

        internal float Leaned => leans < 0f ? 0f : KMath.Smooth01((now - leans) * 60f / 12f);
        internal float Angle(int i) => 90f + way * (turned - 30f * i);
        internal Vector2 Slot(int i)
        {
            float far = 1f - .13f * Leaned;
            if (winds >= 0f) { float k = Mathf.Clamp01((now - winds) / takes); far *= Mathf.Lerp(1f, .16f, k * k); }
            Vector2 d = KMath.Dir(Angle(i));
            return seenCentre + new Vector2(d.x * wide, d.y * high) * far;
        }
    }

    /// <summary>The fire on the staff while it is held: a dart runs down the shaft, and a crown with two horns stands on the end that will strike.</summary>
    internal sealed class ShiranuiCrown
    {
        internal const float Runs = 5f / 60f;
        internal Fighter kage;
        internal bool gone;
        internal float now, dart = -1f, crosses = -1f, left = -1f, size = 1f;
        internal void Dart() => dart = now;
        /// <summary>It runs over to the front end, which strikes next.</summary>
        internal void Cross() { if (crosses < 0f) crosses = now; }
        internal void Leave() { if (left < 0f) left = now; }
        internal void Vanish() => gone = true;
    }

    /// <summary>The way both ends of the staff really go, as crescents of flame.</summary>
    internal sealed class ShiranuiWheel
    {
        internal const int Most = 20;
        internal readonly Vector2[] front = new Vector2[Most], rear = new Vector2[Most];
        internal readonly float[] at = new float[Most];
        internal Fighter kage;
        internal int n;
        /// <summary>How deep the crescents are, 0 for none, and whose turn it is: the other end's is thinner.</summary>
        internal float heat;
        internal bool rearStrikes;
        internal float now, left = -1f;
        internal void Leave() { if (left < 0f) left = now; }
    }

    /// <summary>
    /// Hundred Lanterns in pictures (docs/weapon-vfx/shiranui.md): every one of them is a tongue of flame that curls over at its tip, dark at the heart, jade in the body, pale along the outside
    /// of the curl. Nothing in it is a ball of light. What blooms at the end is in Vfx.ShiranuiArtLotus.cs.
    /// </summary>
    public partial class Vfx
    {
        static readonly Color ShiranuiHeart = KMath.Hex("#031917"), ShiranuiBody = KMath.Hex("#1FAE94"), ShiranuiJade = KMath.Hex("#5CE2BE"), ShiranuiRim = KMath.Hex("#C8FFD9");
        /// <summary>The pale edge; greener for who has asked for fewer flashes.</summary>
        static Color ShiranuiHot => GameFeel.reduceFlash ? Color.Lerp(ShiranuiJade, ShiranuiRim, .35f) : ShiranuiRim;
        static float ShiranuiGlow => GameFeel.reduceFlash ? .35f : 1f;
        static float ShiranuiOut(float u) => KMath.Apply(Ease.OutQuad, u);

        // =====================================================================================
        //  ONE TONGUE OF FLAME
        // =====================================================================================
        const int ShiranuiBits = 12;
        static readonly Vector2[] ShiranuiS = new Vector2[ShiranuiBits + 1], ShiranuiN = new Vector2[ShiranuiBits + 1];

        // The middle line of a flame: it sets out a little against its curl, and the tip rolls over. hook: -1 to 1, to the left is positive.
        static void ShiranuiSpine(Vector2 root, float angle, float length, float hook)
        {
            Vector2 p = root;
            for (int i = 0; i <= ShiranuiBits; i++)
            {
                float s = i / (float)ShiranuiBits;
                Vector2 d = KMath.Dir(angle + hook * (138f * Mathf.Pow(s, 2.4f) - 24f * (1f - s)));
                (ShiranuiS[i], ShiranuiN[i]) = (p, new Vector2(-d.y, d.x));
                p += d * (length / ShiranuiBits);
            }
        }

        // One layer of it along that line, from s0 to s1. bias: metres off the line where the flame is broadest. broad: a petal, and not a flame.
        static void ShiranuiShell(Ribbon rib, float half, float more, float s0, float s1, float bias, bool broad, Color root, Color tip)
        {
            float Full(float s) => broad ? Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Pow(s, .74f))), .85f)
                : s < .2f ? Mathf.Sqrt(Mathf.Sin(s * 2.5f * Mathf.PI)) : Mathf.Pow(Mathf.Max(0f, 1f - (s - .2f) / .8f), 1.2f);
            rib.Break();
            for (int i = 0; i <= ShiranuiBits; i++)
            {
                float u = i / (float)ShiranuiBits, s = Mathf.Lerp(s0, s1, u), x = s * ShiranuiBits;
                int j = Mathf.Min((int)x, ShiranuiBits - 1);
                Vector2 n = Vector2.Lerp(ShiranuiN[j], ShiranuiN[j + 1], x - j), p = Vector2.Lerp(ShiranuiS[j], ShiranuiS[j + 1], x - j) + n * (bias * Full(s));
                float full = Full(u), w = half * full + more * Mathf.Min(1f, full * 3f);
                Color c = Color.Lerp(root, tip, u);
                rib.Add(p + n * w, p - n * w, c, c);
            }
            rib.Break();
        }

        /// <summary>A flame <paramref name="length"/> metres long that stands on <paramref name="root"/>, <paramref name="half"/> metres to either side at its broadest.</summary>
        static void ShiranuiTongue(Ribbon rib, Vector2 root, float angle, float length, float half, float hook)
        {
            if (length < .03f || half < .004f) return;
            ShiranuiSpine(root, angle, length, hook);
            float outside = hook >= 0f ? -half : half;
            ShiranuiShell(rib, half, .011f, 0f, 1f, 0f, false, ShiranuiHeart, ShiranuiHeart);
            ShiranuiShell(rib, half * .84f, 0f, .02f, .97f, 0f, false, ShiranuiBody, ShiranuiBody);
            ShiranuiShell(rib, half * .34f, 0f, .08f, .95f, outside * .40f, false, ShiranuiJade, ShiranuiJade);
            ShiranuiShell(rib, half * .15f, 0f, .05f, .97f, outside * .66f, false, ShiranuiHot, ShiranuiHot);
            ShiranuiShell(rib, half * .36f, 0f, .07f, .52f, outside * -.16f, false, ShiranuiHeart, ShiranuiHeart);
        }

        static void ShiranuiTaper(Ribbon rib, Vector2 a, Vector2 b, float bow, float half, Color c, int segs = 10)
        {
            Vector2 d = b - a;
            if (d.sqrMagnitude < 1e-5f || half < .001f || c.a <= .01f) return;
            Vector2 n = new Vector2(-d.y, d.x).normalized;
            rib.Break();
            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs, hill = Mathf.Sin(t * Mathf.PI);
                Vector2 p = Vector2.Lerp(a, b, t) + n * (hill * bow);
                rib.Add(p + n * (half * hill), p - n * (half * hill), c, c);
            }
            rib.Break();
        }

        /// <summary>The drawn points of both ends. False when the picture on show has no staff in it.</summary>
        static bool ShiranuiEnds(Fighter f, out Vector2 front, out Vector2 rear)
        {
            front = rear = default;
            if (f == null || f.rig == null || f.Sprites == null || !f.Sprites.OffWeapon(1f, out rear)) return false;
            front = f.SeenWeapon(1f);
            return true;
        }

        // =====================================================================================
        //  THE RING OF LANTERNS
        // =====================================================================================
        /// <summary>The ring, with nothing in it yet. It goes round behind both fighters; what flies to it and what winds inwards is in front of them.</summary>
        internal ShiranuiHalo ShiranuiRing(Fighter f, Vector2 centre, float wide, float high, float way)
        {
            const float Most = 9f;
            var halo = new ShiranuiHalo { kage = f, centre = centre, seenCentre = centre, wide = wide, high = high, way = way };
            OwnedByNobody(() =>
            {
                Track("ShiranuiRing", MeshKit.Alpha, BehindBoth(f, 30), Most, (rib, u) => { halo.Advance(u * Most); return ShiranuiLamps(rib, halo, false); });
                Track("ShiranuiRingNear", MeshKit.Alpha, Order + 36, Most, (rib, u) => { halo.Advance(u * Most); return ShiranuiLamps(rib, halo, true); });
            });
            return halo;
        }

        static bool ShiranuiLamps(Ribbon rib, ShiranuiHalo h, bool near)
        {
            const float Pops = 11f;
            if (h.gone || h.left >= 0f && (h.now - h.left) * 60f > 7.5f) return false;
            for (int i = 0; i < ShiranuiHalo.Count; i++)
            {
                ref var l = ref h.all[i];
                if (!l.lit) continue;
                float keep = h.left < 0f ? 1f : 1f - Mathf.Clamp01(((h.now - h.left) * 60f - .28f * i) / 4f);          // the oldest goes out first
                if (keep <= .02f) continue;
                Vector2 slot = h.Slot(i);
                if (!l.seen)
                {
                    l.seen = true;
                    l.from = ShiranuiEnds(h.kage, out var front, out var rear) ? l.rear ? rear : front : slot;
                    l.at = l.from;
                }
                if (l.burst >= 0f)
                {
                    if (near) ShiranuiPop(rib, h, i, (h.now - l.burst) * 60f / Pops, keep);
                    continue;
                }
                float flown = ShiranuiOut((h.now - l.born) * 60f / 15f);
                Vector2 way = slot - l.from, p = l.from + way * flown + new Vector2(way.y, -way.x) * (h.way * .26f * Mathf.Sin(Mathf.PI * flown));
                l.at = p;
                if ((h.winds >= 0f || flown < .7f) != near) continue;
                // it stands up, blown back from the way it goes; then it leans in on the foe
                Vector2 blown = KMath.Dir(h.Angle(i) - h.way * 90f) * Mathf.Min(1.1f, h.speed / 210f), up = Vector2.up + blown - way.normalized * (2.2f * (1f - flown));
                up = Vector2.Lerp(up.normalized, (h.seenCentre - p).normalized, h.Leaned * .85f);
                float size = (.5f + .5f * flown) * (1f + .22f * h.Leaned) * keep, beat = 1f + .09f * Mathf.Sin(h.now * 13f + i * 2.1f + h.seed);
                float angle = KMath.Ang(up) + 5f * Mathf.Sin(h.now * 7f + i * 1.7f), hook = h.way * -.9f, length = .47f * size * beat;
                Vector2 root = p - KMath.Dir(angle) * (length * .34f);
                ShiranuiTongue(rib, root + KMath.Dir(angle) * (.05f * size), angle + hook * 148f, length * .46f, .046f * size, -hook);       // the curl under it
                ShiranuiTongue(rib, root, angle, length, .088f * size, hook);
            }
            return true;
        }

        // One goes off: a thread of it is drawn to the middle, and five small flames turn outwards and are gone. u: 0 to 1.
        static void ShiranuiPop(Ribbon rib, ShiranuiHalo h, int i, float u, float keep)
        {
            if (u >= 1f) return;
            Vector2 at = h.all[i].at;
            float size = (.82f + .035f * i) * keep, open = ShiranuiOut(.25f + u * 1.5f), shut = 1f - Ramp(.3f, 1f, u);
            if (u < .6f)
            {
                float v = u / .6f;
                Vector2 a = Vector2.Lerp(at, h.seenCentre, ShiranuiOut(v)), b = Vector2.Lerp(at, h.seenCentre, v * v);
                ShiranuiTaper(rib, a, b, .07f * h.way, .030f * keep, ShiranuiHeart);
                ShiranuiTaper(rib, a, b, .07f * h.way, .016f * keep, ShiranuiHot);
            }
            for (int k = 0; k < 5; k++)
            {
                float angle = 72f * k + 41f * i + h.way * 70f * u;
                ShiranuiTongue(rib, at + KMath.Dir(angle) * ((.03f + .15f * open) * size), angle, .40f * size * open * (.35f + .65f * shut), .066f * size * shut, h.way * .8f);
            }
        }

        // =====================================================================================
        //  THE CROWN ON THE STAFF
        // =====================================================================================
        internal ShiranuiCrown ShiranuiCrowned(Fighter f)
        {
            const float Most = 6f;
            var crown = new ShiranuiCrown { kage = f };
            OwnedByNobody(() =>
            {
                Track("ShiranuiCrown", MeshKit.Alpha, Order + 46, Most, (rib, u) => { crown.now = u * Most; return ShiranuiCrownDraw(rib, crown, false); });
                Track("ShiranuiCrownLight", AddHDR(1.4f), Order + 47, Most, (rib, u) => ShiranuiCrownDraw(rib, crown, true));
            });
            return crown;
        }

        static bool ShiranuiCrownDraw(Ribbon rib, ShiranuiCrown c, bool light)
        {
            float keep = c.left < 0f ? 1f : 1f - (c.now - c.left) * 60f / 7f;
            if (c.gone || keep <= 0f) return false;
            if (c.dart < 0f || !ShiranuiEnds(c.kage, out var front, out var rear)) return true;
            float t = c.now - c.dart;
            if (t < ShiranuiCrown.Runs + .05f) Run(front, rear, t);
            float over = c.crosses < 0f ? -1f : c.now - c.crosses;
            if (over >= 0f && over < ShiranuiCrown.Runs + .05f) Run(rear, front, over);
            float lit = t - ShiranuiCrown.Runs;
            if (lit < 0f) return true;
            bool ahead = over >= ShiranuiCrown.Runs * .6f;
            if (ahead) lit = over - ShiranuiCrown.Runs * .6f;
            else if (over >= 0f) keep *= 1f - over / (ShiranuiCrown.Runs * .6f);

            Vector2 tip = ahead ? front : rear, d = (tip - (ahead ? rear : front)).normalized;
            float grown = KMath.Apply(Ease.OutBack, .25f + lit * 60f / 11f), size = c.size * grown * keep * (1f + .05f * Mathf.Sin(c.now * 15f));
            float rise = KMath.Ang(new Vector2(d.x * .32f, 1f)), sway = 4f * Mathf.Sin(c.now * 9f);
            Vector2 root = tip - d * .05f;
            for (int side = -1; side <= 1; side += 2)
            {
                float angle = rise + side * 23f + sway, length = .92f * size;
                if (light)
                {
                    ShiranuiSpine(root, angle, length, side * .95f);
                    ShiranuiShell(rib, .034f * size, 0f, .04f, .95f, side * -.085f * size, false, ShiranuiHot.WithA(.5f * ShiranuiGlow * keep), ShiranuiBody.WithA(.2f * ShiranuiGlow * keep));
                    continue;
                }
                ShiranuiTongue(rib, root, rise + side * 62f - sway, .44f * size, .066f * size, side * .9f);
                ShiranuiTongue(rib, root, angle, length, .135f * size, side * .95f);
            }
            if (!light) ShiranuiTongue(rib, root, rise - sway, .54f * size, .085f * size, .25f);
            return true;

            void Run(Vector2 from, Vector2 to, float seconds)
            {
                float head = ShiranuiOut(seconds / ShiranuiCrown.Runs), tail = Mathf.Clamp01((seconds - .03f) / (ShiranuiCrown.Runs + .02f));
                Vector2 a = Vector2.Lerp(from, to, tail), b = Vector2.Lerp(from, to, head);
                if (light) { ShiranuiTaper(rib, a, b, 0f, .05f, ShiranuiHot.WithA(.55f * ShiranuiGlow)); return; }
                ShiranuiTaper(rib, a, b, .03f, .062f, ShiranuiHeart);
                ShiranuiTaper(rib, a, b, .03f, .044f, ShiranuiBody);
                ShiranuiTaper(rib, Vector2.Lerp(a, b, .2f), b, .03f, .022f, ShiranuiHot);
                ShiranuiTongue(rib, b, KMath.Ang(from - to) + 16f, .30f * (1f - tail), .05f, .8f);
            }
        }

        // =====================================================================================
        //  THE WHEEL
        // =====================================================================================
        static readonly Vector2[] ShiranuiArc = new Vector2[ShiranuiWheel.Most * 5];
        static readonly float[] ShiranuiRun = new float[ShiranuiWheel.Most * 5];

        internal ShiranuiWheel ShiranuiWheeling(Fighter f)
        {
            const float Most = 9f;
            var wheel = new ShiranuiWheel { kage = f };
            OwnedByNobody(() => Track("ShiranuiWheel", MeshKit.Alpha, Order + 40, Most, (rib, u) =>
            {
                wheel.now = u * Most;
                float keep = wheel.left < 0f ? 1f : 1f - (wheel.now - wheel.left) * 60f / 6f;
                if (keep <= 0f) return false;
                if (!ShiranuiEnds(f, out var front, out var rear)) { wheel.n = 0; return true; }
                if (wheel.n == 0 || (wheel.front[0] - front).sqrMagnitude + (wheel.rear[0] - rear).sqrMagnitude > .0006f)
                {
                    wheel.n = Mathf.Min(wheel.n + 1, ShiranuiWheel.Most);
                    for (int i = wheel.n - 1; i > 0; i--) (wheel.front[i], wheel.rear[i], wheel.at[i]) = (wheel.front[i - 1], wheel.rear[i - 1], wheel.at[i - 1]);
                    (wheel.front[0], wheel.rear[0], wheel.at[0]) = (front, rear, wheel.now);
                }
                if (wheel.heat * keep < .05f) return true;
                ShiranuiCrescent(rib, wheel, !wheel.rearStrikes, .58f * keep);
                ShiranuiCrescent(rib, wheel, wheel.rearStrikes, keep);
                return true;
            }));
            return wheel;
        }

        // The staff turns about its middle, so between two drawings its ends go round that.
        static void ShiranuiCrescent(Ribbon rib, ShiranuiWheel w, bool rear, float share)
        {
            const float Lasts = 8f / 60f;
            const int Steps = 4;
            int n = 0;
            for (int i = 0; i < w.n && w.now - w.at[i] < Lasts; i++)
            {
                Vector2 hub = (w.front[i] + w.rear[i]) * .5f, end = rear ? w.rear[i] : w.front[i];
                if (i == 0) { ShiranuiArc[n++] = end; continue; }
                Vector2 wasHub = (w.front[i - 1] + w.rear[i - 1]) * .5f, a = (rear ? w.rear[i - 1] : w.front[i - 1]) - wasHub, b = end - hub;
                float turn = Vector2.SignedAngle(a, b);
                if (Mathf.Abs(turn) > 150f || (hub - wasHub).sqrMagnitude > .5f) break;             // he turned round, or was carried off: no way at all
                for (int k = 1; k <= Steps; k++)
                    ShiranuiArc[n++] = Vector2.Lerp(wasHub, hub, k / (float)Steps) + KMath.Rot(a.normalized, turn * k / Steps) * Mathf.Lerp(a.magnitude, b.magnitude, k / (float)Steps);
            }
            if (n < 4) return;
            for (int pass = 0; pass < 8; pass++)
                for (int i = 1; i < n - 1; i++) ShiranuiArc[i] = (ShiranuiArc[i - 1] + 2f * ShiranuiArc[i] + ShiranuiArc[i + 1]) * .25f;
            // not over his face
            if (w.kage.Sprites.Point(SpritePoint.Eyes, out var eyes, out _))
                for (int i = 0; i < n; i++)
                    if ((ShiranuiArc[i] - eyes).sqrMagnitude < .24f * .24f) { n = i; break; }
            if (n < 4) return;
            ShiranuiRun[0] = 0f;
            for (int i = 1; i < n; i++) ShiranuiRun[i] = ShiranuiRun[i - 1] + (ShiranuiArc[i] - ShiranuiArc[i - 1]).magnitude;
            float way = ShiranuiRun[n - 1], depth = .36f * w.heat * share * Mathf.Clamp01(way / .9f);
            if (way < .12f || depth < .012f) return;
            Vector2 middle = (w.front[0] + w.rear[0]) * .5f;

            Vector2 Inward(int i, out Vector2 on)
            {
                on = (ShiranuiArc[Mathf.Max(0, i - 1)] - ShiranuiArc[Mathf.Min(n - 1, i + 1)]).normalized;
                Vector2 side = new(-on.y, on.x);
                return Vector2.Dot(side, middle - ShiranuiArc[i]) < 0f ? -side : side;
            }
            // flames stream back off the edge, and the band lies over their roots
            for (int k = 0; k < 3; k++)
            {
                int i = 1;
                while (i < n - 2 && ShiranuiRun[i] < (.16f + .24f * k) * way) i++;
                Vector2 side = Inward(i, out var on), back = -on - side * .35f;
                float s = Mathf.Clamp01(way / .9f) * share * w.heat * (1f - .22f * k);
                ShiranuiTongue(rib, ShiranuiArc[i] + side * (depth * .12f), KMath.Ang(back), .40f * s, .046f * s, Vector2.SignedAngle(back, side) > 0f ? .6f : -.6f);
            }
            void Lane(float to, float rim, float reach, Color outer, Color inner)
            {
                rib.Break();
                for (int i = 0; i < n; i++)
                {
                    float u = ShiranuiRun[i] / (way * reach);
                    if (u > 1f) break;
                    float horn = Mathf.Min(1f, .2f + u * 6f) * Mathf.Pow(1f - u, .9f);
                    Vector2 side = Inward(i, out _), p = ShiranuiArc[i];
                    rib.Add(p - side * (rim * horn), p + side * (depth * to * horn), outer, inner);
                }
                rib.Break();
            }
            Lane(.55f, .022f, 1f, ShiranuiHeart, ShiranuiHeart.WithA(.2f));
            Lane(1f, 0f, .98f, ShiranuiBody, ShiranuiBody.WithA(.03f));
            Lane(.42f, 0f, .9f, ShiranuiJade, ShiranuiBody.WithA(.2f));
            Lane(.15f, 0f, .82f, ShiranuiHot, ShiranuiHot);
        }

        /// <summary>A blow of an end goes through the foe: one narrow cut along <paramref name="dir"/>, and three flames torn off it.</summary>
        internal void ShiranuiThrough(Vector2 at, Vector2 dir, float size)
        {
            Vector2 d = dir.normalized;
            float angle = KMath.Ang(d);
            Dyn("ShiranuiThrough", MeshKit.Alpha, Order + 54, 10f / 60f, true, (rib, u) =>
            {
                float open = ShiranuiOut(.3f + u * 3f), shut = 1f - Ramp(.35f, 1f, u);
                for (int k = -1; k <= 1; k++)
                    ShiranuiTongue(rib, at + KMath.Dir(angle + 34f * k) * (size * (.16f + .42f * ShiranuiOut(u))), angle + 34f * k, .42f * size * shut, .05f * size * shut, k < 0 ? -.8f : .8f);
                Vector2 a = at - d * (.58f * size * open), b = at + d * (.78f * size * open);
                ShiranuiTaper(rib, a, b, .06f * size, (.072f * size + .012f) * shut, ShiranuiHeart, 14);
                ShiranuiTaper(rib, a, b, .06f * size, .060f * size * shut, ShiranuiBody, 14);
                ShiranuiTaper(rib, Vector2.Lerp(a, b, .05f), Vector2.Lerp(a, b, .96f), .06f * size, .034f * size * shut, ShiranuiHot, 14);
            });
        }
    }
}
