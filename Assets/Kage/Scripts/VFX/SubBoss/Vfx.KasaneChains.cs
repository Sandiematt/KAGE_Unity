using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Kasane's blows, before and as they land: the wheel the weight draws while it gathers, the light on whatever strikes next, the snap at the end of a cast with the pull running back
    /// up the chain, the teeth that come off the hook, and the catch: a seal pressed on Kage, four lengths of chain round him, and the haul.
    /// </summary>
    public partial class Vfx
    {
        // Used within one call, on the main thread.
        static readonly KasaneSwing KasaneTrace = new();

        /// <summary>The way his iron went in the move from frame <paramref name="from"/> to <paramref name="to"/>, as he stands now, laid into <see cref="KasaneSwing.At"/>.</summary>
        static bool KasaneTraced(Fighter f, KasaneAnchors.Part part, float from, float to, float length)
        {
            KasaneTrace.Clear();
            for (float at = from; ; at = Mathf.Min(at + 0.8f, to))
            {
                if (KasaneAnchors.On(f, part, at, out var hold, out var end)) KasaneTrace.Add(hold, end, at / 60f, true);
                if (at >= to) break;
            }
            return KasaneTrace.Even(length, KasaneAnchors.Ground(f) + 0.04f);
        }

        /// <summary>The blow of his move that comes next, or the one that is live. Null when there is none.</summary>
        static HitWindow KasaneNext(Fighter f)
        {
            HitWindow next = null;
            if (f != null && f.move != null)
                foreach (var w in f.move.hits)
                    if (w.to >= f.MoveTime && (next == null || w.from < next.from)) next = w;
            return next;
        }

        static bool KasaneBlade(HitWindow w) => System.Array.IndexOf(w.points, HitPoint.Blade) >= 0;

        /// <summary>Where the part a blow lands with is now: the weight, the point of the sickle, a fist, a boot, a knee, his brow.</summary>
        static Vector2 KasanePart(Fighter f, HitWindow w)
        {
            if (w.chainWhip) return KasaneAnchors.Weight(f, out _, out var weight) ? weight : KasaneAnchors.ChainFist(f);
            if (KasaneBlade(w)) return KasaneAnchors.Sickle(f, out _, out var tip) ? tip : KasaneAnchors.SickleFist(f);
            KasaneAnchors.Limb(f, w, out _, out var end);
            return end;
        }

        // =========================================================================================== the windup

        /// <summary>
        /// A cast, from its windup: the weight draws the wheel it turns in, a thin gold line that is heaviest behind it. The full Ledger Chain is counted: five mon click onto the wheel, one
        /// each fifth of the windup, so the count to five is the count to the throw. A heavy cast draws gold ticks into the weight. A point of light on the weight pulses as it is let go.
        /// </summary>
        public void KasaneWeightAccent(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (m == null || !m.HasChainArc) return;
            foreach (var w in m.hits)
                if (w.chainWhip)
                {
                    bool full = m.id == KasaneAbilities.Chain;
                    KasaneWheel(f, m.chainArc[0].frame, w.from, full ? 5 : 0, full || w.heavy ? 1f : 0.6f);
                    return;
                }
        }

        /// <summary>The wheel between two frames of the move. <paramref name="count"/> mon are set on it one after another. <paramref name="size"/> under 0.8 is a small one, without the pull.</summary>
        void KasaneWheel(Fighter f, float from, float release, int count, float size)
        {
            float closes = release - 3f;
            KasaneRide("KasaneWeightAccent", MeshKit.Alpha, Order + 57, f, from, release + 0.5f, (rib, t) =>
            {
                float wind = Mathf.Clamp01((t - from) / Mathf.Max(1f, closes - from));
                if (KasaneTraced(f, KasaneAnchors.Part.Weight, Mathf.Max(from, t - (size < 0.8f ? 9f : 20f)), t, size < 0.8f ? 1.1f : size > 1.2f ? 6.4f : 4.4f)) KasaneWheelArt(rib, 0.009f + 0.006f * wind, 0.045f * size * (0.35f + 0.65f * wind));
                for (int b = 0; b < count; b++)
                {
                    float at = from + (b + 1f) / count * (closes - from);
                    if (t < at || !KasaneAnchors.On(f, KasaneAnchors.Part.Weight, at, out _, out var place)) break;
                    float pop = Mathf.Clamp01((t - at) / 5f);
                    KasaneMon(rib, place, 0.075f * (1f + 0.8f * Mathf.Sin(pop * Mathf.PI)), (1f - pop) * 4f, b * 20f, 1f, false);
                }
                if (size >= 0.8f && KasaneAnchors.Weight(f, out _, out var weight)) KasanePullArt(rib, weight, wind, 0.62f, KasaneCoinRim);
            });
            KasaneRide("KasaneWeightHot", AddHDR(1.9f), Order + 60, f, from, release + 0.5f, (rib, t) =>
            {
                if (!KasaneAnchors.Weight(f, out _, out var weight)) return;
                float wind = Mathf.Clamp01((t - from) / Mathf.Max(1f, closes - from)), pulse = t >= closes ? Mathf.Sin(Mathf.Clamp01((t - closes) / 3.5f) * Mathf.PI) : 0f;
                float r = (0.07f + 0.05f * wind + 0.05f * pulse) * Mathf.Lerp(0.8f, 1.15f, size);
                SoftBlob(rib, weight, r * 1.35f, r * 1.35f, KasaneWeightGlow.WithA(0.22f + 0.16f * wind), 0.4f, 16);
                KasaneGlintArt(rib, weight, 0.34f * size * pulse, 20f, KasaneWeightCore, true);
            });
        }

        // The line of KasaneSwing.At, thin all along, with the weight's own smear at its end.
        static void KasaneWheelArt(Ribbon rib, float line, float head)
        {
            Vector2[] at = KasaneSwing.At;
            int n = at.Length;
            for (int layer = 0; layer < 2; layer++)
            {
                rib.Break();
                for (int i = 0; i < n; i++)
                {
                    float u = i / (n - 1f);
                    Vector2 way = (at[Mathf.Min(n - 1, i + 1)] - at[Mathf.Max(0, i - 1)]).normalized, side = new Vector2(-way.y, way.x);
                    float w = line * KMath.Smooth01(u / 0.3f) + head * KMath.Smooth01((u - 0.82f) / 0.18f);
                    w += layer == 0 ? Mathf.Min(0.013f, w) : 0f;
                    Color c = layer == 0 ? KasaneInk : KasaneCoinRim;
                    rib.Add(at[i] + side * w, at[i] - side * w, c, c);
                }
                rib.Break();
            }
        }

        // Short hard ticks that run in towards a place, one after another: weight gathering.
        static void KasanePullArt(Ribbon rib, Vector2 c, float wind, float reach, Color col)
        {
            for (int i = 0; i < 6; i++)
            {
                float q = Mathf.Repeat(wind * 2.6f + i * 0.37f, 1f), ang = i * 60f + 25f + 30f * wind;
                float r = Mathf.Lerp(reach, 0.15f, q * q), len = 0.26f * Mathf.Sin(q * Mathf.PI) * (0.5f + 0.5f * wind);
                if (len < 0.02f) continue;
                Vector2 d = KMath.Dir(ang);
                Kite(rib, c, d, r, r + len, 0.021f, KasaneInk, 0.012f, 0.25f);
                Kite(rib, c, d, r, r + len, 0.021f, col, 0f, 0.25f);
            }
        }

        /// <summary>The light on what strikes next, now: pink on the sickle, gold on the weight or a limb, red on a blow no guard stops. It rides that part and is gone before the blow.</summary>
        public void KasaneTell(Fighter f)
        {
            var w = KasaneNext(f);
            if (w == null || f.rig == null) return;
            KasaneGlint(f, w, f.MoveTime, Mathf.Min(f.MoveTime + 13f, w.from - 0.5f), 0.36f);
        }

        void KasaneGlint(Fighter f, HitWindow w, float from, float to, float size, string name = "KasaneTell", SpritePoint? limb = null)
        {
            if (to - from < 2f) return;
            Vector2 At() => limb is { } point ? KasaneAnchors.Body(f, point, B.ArmNL) : KasanePart(f, w);
            Color body = w.level == HitLevel.Unblockable ? UnguardableRed : KasaneBlade(w) && !w.chainWhip ? KasaneSickle : KasaneCoinRim;
            float Pop(float t)
            {
                float q = Mathf.Clamp01((t - from) / (to - from));
                return q < 0.25f ? KMath.Apply(Ease.OutExpo, q / 0.25f) : 1f - KMath.Apply(Ease.InQuad, (q - 0.25f) / 0.75f);
            }
            KasaneRide(name, MeshKit.Alpha, Order + 63, f, from, to, (rib, t) => KasaneGlintArt(rib, At(), size * Pop(t), 16f + 3f * (t - from), body, false));
            KasaneRide(name + "Hot", AddHDR(2.1f), Order + 64, f, from, to, (rib, t) => KasaneGlintArt(rib, At(), size * Pop(t), 16f + 3f * (t - from), body, true));
        }

        /// <summary>
        /// The sickle drawn back: before a heavy cut pink ticks run in to its point while it waits, and before any cut it catches the light, going out four frames ahead of the blow.
        /// </summary>
        void KasaneSickleTell(Fighter f, HitWindow w, float from, string glint = "KasaneSickleGlint")
        {
            if (w == null) return;
            bool heavy = w.heavy || w.knockdown;
            if (heavy)
                KasaneRide("KasaneSickleGather", MeshKit.Alpha, Order + 57, f, from + 3f, w.from - 3f, (rib, t) =>
                {
                    if (KasaneAnchors.Sickle(f, out _, out var tip)) KasanePullArt(rib, tip, (t - from) / Mathf.Max(1f, w.from - 3f - from), 0.5f, KasaneSickle);
                });
            KasaneGlint(f, w, Mathf.Max(from + 1f, w.from - 13f), w.from - 3f, heavy ? 0.34f : 0.24f, glint);
        }

        /// <summary>He pushes off into a heavy blow: dust thrown back from under him.</summary>
        void KasanePush(Fighter f, float size)
        {
            Vector2 feet = KasaneAnchors.Feet(f);
            KasaneWisps("KasaneDust", f, feet - new Vector2(f.facing * 0.3f, 0f), size, -f.facing, 4, KasaneDust, 0.22f);
        }

        // =========================================================================================== the blow

        /// <summary>A window of his opens, whether or not it lands: the end of a cast, a cut, a fist, a boot, his horns.</summary>
        public void KasaneStrike(Fighter f, HitWindow w)
        {
            if (f == null || f.rig == null || w == null || f.move == null) return;
            bool heavy = w.heavy || w.knockdown || w.launch;
            // his two great pictures, the struck page and the split coin, come only when the blow lands: KasaneLook.Hit
            if (w.chainWhip) KasaneSnap(f, w, heavy || f.move.id is KasaneAbilities.Chain or KasaneAbilities.Closed);
            else if (KasaneBlade(w)) KasaneTeeth(f, w, heavy ? 9 : 5);
            else KasaneBodyBlow(f, w, heavy);
        }

        /// <summary>
        /// The chain comes to its end: a blunt gold bow jumps off the weight, and the jerk runs back up the chain to his fist, pair after pair of short ticks on either side of the links he is drawn
        /// with. Along the deck the weight tears sparks and dust out of it.
        /// </summary>
        void KasaneSnap(Fighter f, HitWindow w, bool big)
        {
            float size = big ? 1.25f : 0.85f, start = w.from;
            KasaneRide("KasaneChainSnap", MeshKit.Alpha, Order + 56, f, f.MoveTime, start + 9f, (rib, t) =>
            {
                if (!KasaneAnchors.Weight(f, out var fist, out var weight)) return;
                float u = Mathf.Clamp01((t - start) / 9f);
                Vector2 d = (weight - fist).normalized;
                // into the deck it can't go: what it pushes runs out along it
                float ground = KasaneAnchors.Ground(f);
                if (d.y < -0.15f && weight.y < ground + 0.6f) d = new Vector2(Mathf.Sign(d.x), 0.12f).normalized;
                KasaneBowArt(rib, weight + d * 0.1f, d, 0.42f * size, u, ground);
                KasaneTicksArt(rib, weight, fist, u, big ? 5 : 3, 0.115f * size, KasaneCoinRim);
            });
            KasaneRide("KasaneChainSnapHot", AddHDR(2.2f), Order + 61, f, f.MoveTime, start + 4f, (rib, t) =>
            {
                if (KasaneAnchors.Weight(f, out _, out var weight)) KasaneGlintArt(rib, weight, 0.4f * size * (1f - Mathf.Clamp01((t - start) / 4f)), 45f, KasaneWeightCore, true);
            });
            float deck = KasaneAnchors.Ground(f);
            if (!KasaneAnchors.On(f, KasaneAnchors.Part.Weight, start + 1f, out _, out var lands) || lands.y > deck + 0.5f) return;
            var at = new Vector2(lands.x, deck);
            CelDust(at, f.facing, 0.8f * size, 4);
            for (int i = 0; i < 6; i++)
                Spark(at + new Vector2(0f, 0.05f), new Vector2(f.facing * Random.Range(1.5f, 5f), Random.Range(1f, 4f)), i % 3 == 0 ? KasaneWeightCore : KasaneWeightGlow, 0.026f, Random.Range(0.18f, 0.32f));
        }

        // The push off something blunt: a plate of air with cut-off ends, thinning as it runs ahead.
        static void KasaneBowArt(Ribbon rib, Vector2 c, Vector2 d, float size, float u, float floor = -99f)
        {
            float go = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.2f + u)), thick = size * 0.2f * (1f - u) * (1f - u * 0.4f);
            if (thick < 0.006f) return;
            Vector2 n = new Vector2(-d.y, d.x), at = c + d * (size * 0.55f * go);
            float span = Mathf.Lerp(62f, 44f, u), r = size * Mathf.Lerp(0.55f, 1.05f, go);
            for (int layer = 0; layer < 3; layer++)
            {
                float e = layer == 0 ? 0.015f : 0f;
                Color col = layer == 0 ? KasaneInk : layer == 1 ? KasaneWeightGlow : KasaneCoinRim;
                rib.Break();
                for (int i = 0; i <= 12; i++)
                {
                    float s = i / 6f - 1f, th = s * span * Mathf.Deg2Rad;
                    Vector2 o = d * (Mathf.Cos(th) * 0.7f - 0.7f) + n * Mathf.Sin(th);
                    float w = thick * (1f - 0.55f * s * s);
                    // it comes apart in three as it goes
                    if (u > 0.35f && (i == 4 || i == 8)) { rib.Break(); continue; }
                    Vector2 outer = at + o * r + d * (w + e), inner = at + o * r - d * (layer == 2 ? -w * 0.25f : w + e);
                    outer.y = Mathf.Max(floor, outer.y);
                    inner.y = Mathf.Max(floor, inner.y);
                    rib.Add(outer, inner, col, col);
                }
                rib.Break();
            }
        }

        // Pairs of ticks on either side of a chain, running from a to b as u goes from 0 to 1.
        static void KasaneTicksArt(Ribbon rib, Vector2 a, Vector2 b, float u, int pairs, float size, Color col)
        {
            Vector2 span = b - a;
            if (span.magnitude < 0.3f) return;
            Vector2 d = span.normalized, n = new Vector2(-d.y, d.x);
            for (int k = 0; k < pairs; k++)
            {
                float s = u * 1.35f - k * 0.11f;
                if (s <= 0f || s >= 0.95f) continue;
                Vector2 p = a + span * s;
                float len = size * (1f - 0.5f * s) * (1f - 0.09f * k), lean = 0.35f * len;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2 r0 = p + n * (side * 0.075f), r1 = p + n * (side * (0.075f + len)) - d * lean;
                    KasaneBar(rib, r0, r1, 0.026f, KasaneInk);
                    KasaneBar(rib, r0, r1, 0.014f, col);
                }
            }
        }

        /// <summary>
        /// A cut with the sickle: teeth of gold break off the back of the hook along the way it has just come and fall. The crescent itself is <see cref="KasaneBladeTrail"/>'s.
        /// </summary>
        void KasaneTeeth(Fighter f, HitWindow w, int count)
        {
            if (!KasaneAnchors.Sickle(f, out var grip, out var tip)) return;
            var from = new Vector2[count];
            var fly = new Vector2[count];
            // spread over the way the point has come since the hook began to move, however few drawings that was
            bool swept = KasaneTraced(f, KasaneAnchors.Part.Sickle, Mathf.Max(0f, w.from - 5f), f.MoveTime, 2.3f);
            Vector2[] at = KasaneSwing.At, hand = KasaneSwing.Hand;
            for (int i = 0; i < count; i++)
            {
                int k = Mathf.Clamp(at.Length - 2 - i * (at.Length - 6) / count + Random.Range(-2, 3), 1, at.Length - 2);
                Vector2 p = swept ? at[k] : tip - new Vector2(f.facing * 0.2f * i, 0f), way = swept ? (at[k + 1] - at[k - 1]).normalized : new Vector2(f.facing, 0f);
                from[i] = p;
                fly[i] = (p - (swept ? hand[k] : grip)).normalized * Random.Range(0.7f, 3.3f) + way * Random.Range(0.8f, 3.6f);
            }
            float seed = Random.value, ground = KasaneAnchors.Ground(f) + 0.02f;
            const float Life = 0.36f;
            Dyn("KasaneGoldenReap", MeshKit.Alpha, Order + 53, Life, false, (rib, u) =>
            {
                for (int i = 0; i < count; i++)
                {
                    float q = Mathf.Clamp01(u * 1.15f - 0.02f * i);
                    Vector2 p = Thrown(from[i], fly[i], q * Life, 4f, 9f, ground);
                    float s = (0.05f + 0.05f * Hash(i, seed)) * (1f - q * q), rot = KMath.Ang(fly[i]) + 260f * q * (Hash(i + 9, seed) - 0.5f);
                    if (s < 0.012f) continue;
                    Kite(rib, p, KMath.Dir(rot), -s, s * 1.5f, s * 0.42f, KasaneInk, 0.012f, 0.25f);
                    Kite(rib, p, KMath.Dir(rot), -s, s * 1.5f, s * 0.42f, KasaneCoinRim, 0f, 0.25f);
                }
            });
        }

        /// <summary>A blow of his body: a bow of force off the fist, knee, boot or horns, and what the floor says to a heel or a drop.</summary>
        void KasaneBodyBlow(Fighter f, HitWindow w, bool heavy)
        {
            KasaneAnchors.Limb(f, w, out _, out var end);
            float face = f.facing;
            bool low = w.level == HitLevel.Low;
            Vector2 floor = new Vector2(end.x, KasaneAnchors.Ground(f));
            Vector2 d = low ? new Vector2(face * 0.5f, -1f)
                : w.strikeVector == StrikeVector.HighOverhead ? new Vector2(face * 0.45f, -1f)
                : w.strikeVector == StrikeVector.Upward ? new Vector2(face * 0.45f, 1f) : new Vector2(face, 0.05f);
            float size = f.move.id == KasaneAbilities.Foreclosure ? 1.15f : heavy ? 0.85f : 0.55f;
            d = d.normalized;
            // behind both of them: at this distance it would lie over his face and all of Kage
            Dyn("KasaneBlow", MeshKit.Alpha, KasaneFloorOrder + 7, (heavy ? 10f : 7f) / 60f, false, (rib, u) =>
            {
                KasaneBowArt(rib, end, d, 0.6f * size, u, floor.y);
                // the air torn on either side of the limb, its tails running after it
                Vector2 n = new Vector2(-d.y, d.x);
                float head = 0.1f + 0.2f * KMath.Apply(Ease.OutExpo, u), tail = -0.95f * size * (1f - KMath.Apply(Ease.InQuad, u));
                for (int s = -1; s <= 1; s++)
                {
                    float half = (s == 0 ? 0.011f : 0.024f) * size * (1f - u), at = s * 0.24f * size;
                    Kite(rib, end + n * at, d, tail * (s == 0 ? 0.6f : 1f), head, half, KasaneInk, 0.011f, 0.85f);
                    Kite(rib, end + n * at, d, tail * (s == 0 ? 0.6f : 1f), head, half, KasaneCoinRim, 0f, 0.85f);
                }
            });
            // a light on the limb, on real time so that it does not stand there through the hit-stop. Never on his own head
            if (heavy && w.points.Length > 0 && w.points[0] != HitPoint.Head) Dyn("KasaneBlowHot", AddHDR(2.1f), Order + 61, 5f / 60f, true, (rib, u) => KasaneGlintArt(rib, end, 0.32f * size * (1f - u), 45f, KasaneWeightCore, true));
            if (f.move.id == KasaneAbilities.Foreclosure)
            {
                // the taut chain between his fists gives the whole width of it
                Vector2 a = KasaneAnchors.ChainFist(f), b = KasaneAnchors.SickleFist(f);
                Dyn("KasaneBlowTicks", MeshKit.Alpha, Order + 21, 9f / 60f, false, (rib, u) => KasaneTicksArt(rib, a, b, u, 3, 0.1f, KasaneCoinRim));
            }
            if (low) KasaneDent(floor, face, 0.5f);
            else if (heavy) KasanePush(f, 0.6f);
        }

        // =========================================================================================== the catch

        /// <summary>
        /// A confirmed catch, the first frame of what follows it: his seal is pressed on Kage, four lengths of gold chain close round him, and his own chain, which the drawing leaves out because it is as
        /// long as the catch was far, runs from his fist to Kage until he is in.
        /// </summary>
        public void KasaneCatch(Fighter f, Vector2 pos)
        {
            var m = f != null ? f.move : null;
            int cut = m != null && m.hits.Count > 0 ? m.hits[0].from : 20;
            KasaneLedgerStamp(f != null ? f.opponent : null, pos, f, m, cut - 6);
            if (m == null || f.rig == null) return;
            KasaneChainLock(f, cut);
            KasaneHaul(f, 0f, m.pullTo >= 0 ? m.pullTo : cut - 3);
            GameFeel.Kick(new Vector2(-f.facing, 0.1f), 0.07f);
        }

        /// <summary>His chain from the left fist to the caught Kage, drawn tight in three frames, the pull running along it towards him, while Kage's heels scrape.</summary>
        void KasaneHaul(Fighter f, float from, float to)
        {
            var target = f.opponent;
            if (target == null || target.rig == null) return;
            KasaneRide("KasaneHaul", MeshKit.Alpha, Order + 50, f, from, to, (rib, t) =>
            {
                if (target == null || target.rig == null) return;
                Vector2 fist = KasaneAnchors.ChainFist(f), held = KasaneAnchors.Held(target) - Vector2.up * 0.1f;
                if ((held - fist).magnitude < 0.35f) return;
                KasaneLinks(rib, fist, held, 0.102f, 0.16f * (1f - KMath.Smooth01((t - from) / 3f)) + 0.012f * Mathf.Sin(t * 2.4f), 1f, true);
                KasaneTicksArt(rib, held, fist, Mathf.Repeat((t - from) / 7f, 1f), 3, 0.105f, KasaneCoinRim);
            });
            Dyn("KasaneHeels", MeshKit.Alpha, Order - 16, (to - from) / 60f, false, (rib, u) =>
            {
                if (target == null || target.rig == null || !f.IsAttacking) return;
                // two scores in the deck behind his heels, as long as he is dragged
                float ground = target.rig.groundY + 0.02f, way = Mathf.Sign(target.Pos.x - f.Pos.x), long_ = 0.5f * Mathf.Sin(u * Mathf.PI);
                for (int i = 0; i < 2; i++)
                    Kite(rib, new Vector2(target.Pos.x + 0.14f * (i * 2 - 1), ground + 0.03f * i), new Vector2(way, 0f), 0f, long_, 0.014f, KasaneInk, 0f, 0.1f);
            });
        }

        /// <summary>
        /// The ledger stamp: his square seal in seal-red ink, riding <paramref name="target"/>'s chest (or <paramref name="at"/>). It is pressed on over three frames with its ink edge under it,
        /// holds, and is gone by frame <paramref name="goneBy"/> of <paramref name="owner"/>'s <paramref name="move"/> (the reap), so it never shares the screen with the cut, whatever the reap's
        /// playback rate. With no move it runs <paramref name="goneBy"/> frames of its own.
        /// </summary>
        public void KasaneLedgerStamp(Fighter target, Vector2 at, Fighter owner = null, MoveDef move = null, float goneBy = 14f)
        {
            float life = Mathf.Max(4f, goneBy) / 60f, aged = 0f;
            Vector2 Where() => target != null && target.rig != null ? KasaneAnchors.Held(target) + new Vector2(0f, 0.04f) : at;
            Track("KasaneStampInk", MeshKit.Alpha, Order + 60, life * 2f, (rib, u) =>
            {
                if (owner != null && move != null && (owner.state != FState.Attack || owner.move != move)) return false;
                aged = Mathf.Max(aged, owner != null && move != null ? Mathf.Clamp01(owner.MoveTime / goneBy) : Mathf.Clamp01(u * 2f));
                if (aged >= 1f) return false;
                KasaneStampArt(rib, Where(), 0.15f, aged * life * 60f, 1f - KMath.Smooth01((aged - 0.72f) / 0.28f));
                return true;
            });
            Dyn("KasaneStampEdge", AddHDR(1.7f), Order + 61, 5f / 60f, false, (rib, u) => PolyOutline(rib, Where(), 0.24f + 0.16f * u, 4, 38f, 0.05f * (1f - u), KasaneLedgerEdge));
        }

        // A seal frame frames after it touched, half metres to a side; left narrows it away again.
        static void KasaneStampArt(Ribbon rib, Vector2 c, float half, float frame, float left, float rot = -7f, float squash = 1f)
        {
            float press = Mathf.Clamp01((frame + 0.6f) / 3f), s = half * Mathf.Lerp(1.3f, 1f, KMath.Apply(Ease.OutCubic, press)) * Mathf.Lerp(0.55f, 1f, left);
            if (left <= 0.02f) return;
            KasaneSeal(rib, c, s, rot, KasaneInk, 0.016f, squash);
            KasaneSeal(rib, c, s, rot, KasaneLedgerRed, 0f, squash);
        }

        /// <summary>
        /// The last entry of the ultimate has landed: the account is stamped. His seal, large and red, lies flat on the deck on Kage's far side, a step past where the sickle goes in: behind both of them, on
        /// neither. It stands through the freeze and is gone 17 frames of the move after it, before Kage has come to rest.
        /// </summary>
        public void KasanePaid(Fighter target, Vector2 p)
        {
            var f = target != null ? target.opponent : null;
            if (f == null || f.rig == null || f.move == null) return;
            float from = f.MoveTime, to = from + 17f;
            float x = KasaneAnchors.On(f, KasaneAnchors.Part.Sickle, from + 5f, out _, out var tip) ? tip.x : p.x + f.facing * 0.3f;
            var at = new Vector2(x + f.facing * 0.5f, KasaneAnchors.Ground(f) + 0.03f);
            KasaneRide("KasanePaid", MeshKit.Alpha, KasaneFloorOrder + 3, f, from, to, (rib, t) =>
            {
                float press = KMath.Apply(Ease.OutCubic, Mathf.Clamp01((t - from + 1f) / 3f)), left = 1f - KMath.Smooth01((t - to + 6f) / 6f), half = 0.52f * Mathf.Lerp(1.25f, 1f, press) * (0.5f + 0.5f * left);
                if (left <= 0.03f) return;
                KasaneSeal(rib, at, half, 0f, KasaneInk, 0.016f, 0.15f);
                KasaneSeal(rib, at, half, 0f, KasaneLedgerRed, 0f, 0.15f);
            });
        }

        // Four lengths of gold chain close round the caught fighter with a shackle between them, and spring off before the sickle comes up.
        void KasaneChainLock(Fighter f, int cut)
        {
            var target = f.opponent;
            if (target == null || target.rig == null) return;
            KasaneRide("KasaneChainLock", MeshKit.Alpha, Order + 58, f, 0f, cut - 6, (rib, t) =>
            {
                if (target == null || target.rig == null) return;
                float u = t / Mathf.Max(1, cut - 6);
                Vector2 c = KasaneAnchors.Held(target) + Vector2.up * 0.04f;
                float clamp = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u * 2.6f)), off = KMath.Apply(Ease.InCubic, Mathf.Clamp01((u - 0.66f) / 0.34f));
                float r = 0.62f - 0.3f * clamp + 0.34f * off, turn = 60f * (1f - clamp) - 34f * off;
                for (int i = 0; i < 4; i++)
                {
                    Vector2 d = KMath.Dir(45f + i * 90f + turn);
                    KasaneLinks(rib, c + d * r, c + d * (r + 0.62f * clamp * (1f - off)), 0.11f);
                    KasaneRimPiece(rib, c, r, i * 90f + turn, 66f * (1f - 0.6f * off), 0.085f * (1f - off));
                }
            });
        }
    }
}
