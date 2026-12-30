using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Akari's set pieces (docs/act2-sprite-moves/akari.md): what is caught and held, the contest of the five rings, the cage, the heart, the fall. The ten of her Judgment are in Vfx.AkariJudgment.cs. They are asked for by
    /// their names in <see cref="AkariRings"/>; a place is where the thing happens, <see cref="CueArgs.seconds"/> how long it is there, <see cref="CueArgs.size"/>.x how wide it is, and what is left out is taken from
    /// the two who fight.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>One of her set pieces, by its name in <see cref="AkariRings"/>.</summary>
        public void AkariSetPiece(string id, Vector2 at, in CueArgs a)
        {
            var s = AkariStage.Of(this);
            var f = a.owner;
            var args = a;
            if (id != AkariRings.Fade && id != AkariRings.Spent && id != AkariRings.Shatter && id != AkariRings.PrisonEnd) AkariAura.Light(f, 0.4f);
            float S(float frames) => args.seconds > 0f ? args.seconds : frames / 60f;
            RingFx Put(AkariPainter painter, float seconds, RingTone tone, AkariHold hold = AkariHold.None, bool real = false)
            {
                var x = s.Add(painter, f, at, seconds, hold, real);
                Toned(x, tone, args, args.scale > 0f ? args.scale : 1f);
                x.id = id;
                return x;
            }
            switch (id)
            {
                case AkariRings.BridgeHold: Put(PaintBridge, S(22), RingTone.Gold, AkariHold.Move); return;
                case AkariRings.ReversalHold: Put(PaintReversal, S(30), RingTone.Gold, AkariHold.Move); return;
                case AkariRings.BridgeLock:
                case AkariRings.ReversalLock:
                    AkariClash(at, a.dir, 1.15f, f, RingTone.Gold);
                    {
                        var x = Put(PaintHeld, 24f / 60f, RingTone.Gold, real: true);
                        (x.heavy, x.follow) = (id == AkariRings.ReversalLock, null);
                    }
                    return;
                case AkariRings.ReversalKick: Put(PaintKick, 24f / 60f, RingTone.Crimson); return;

                case AkariRings.LockPour: Put(PaintPour, S(76), RingTone.Gold, AkariHold.Move); return;
                case AkariRings.LockBreak:
                    s.End(PaintPour, f);
                    AkariClash(at, a.dir, 1.7f, f, RingTone.Gold);
                    Put(PaintScatter, 44f / 60f, RingTone.Gold).n = 5;
                    return;

                case AkariRings.PrisonCast: Put(PaintCast, S(16), RingTone.Purple, AkariHold.Move); return;
                case AkariRings.PrisonCage:
                {
                    var x = Put(PaintCage, S(180), RingTone.Purple);
                    if (x.size.x <= 0f) x.size.x = 2.6f;
                    x.n = -1;
                    return;
                }
                case AkariRings.PrisonPulse: Put(PaintPulse, 16f / 60f, RingTone.Purple).follow = null; return;
                case AkariRings.PrisonBreak:
                case AkariRings.PrisonEnd:
                {
                    var cage = s.Find(PaintCage, f);
                    var x = Put(id == AkariRings.PrisonBreak ? PaintCageBreaks : PaintCageLifts, (id == AkariRings.PrisonBreak ? 40f : 26f) / 60f, RingTone.Purple);
                    if (x.size.x <= 0f) x.size.x = 2.6f;
                    if (cage != null) cage.life = 0f;
                    if (id == AkariRings.PrisonBreak) AkariClash(x.from + Vector2.up * 1.2f, a.dir, 1.9f, f, RingTone.Purple);
                    return;
                }

                case AkariRings.HeartGather: Put(PaintHeart, S(60), RingTone.Gold, AkariHold.Move); return;
                case AkariRings.HeartBlast:
                    s.End(PaintHeart, f);
                    if (f != null && f.Sprites != null) at = (AkariBody.At(f, AkariLimb.FrontFist) + AkariBody.At(f, AkariLimb.RearFist)) * 0.5f;
                    Put(PaintBlast, 34f / 60f, RingTone.Crimson).size.x = a.size.x > 0f ? a.size.x : 9f;
                    return;

                case AkariRings.StarRise: Put(PaintRise, 30f / 60f, RingTone.Gold); return;
                case AkariRings.StarFall: Put(PaintDive, S(8) + 2f / 60f, RingTone.Crimson, AkariHold.Move); return;
                case AkariRings.BlitzPass: Put(PaintPass, S(12) + 8f / 60f, RingTone.Gold).size.x = a.size.x > 0f ? a.size.x : 3.4f; return;

                case AkariRings.Leap: Put(PaintLand, 16f / 60f, RingTone.Pink).c = 0.6f; return;
                case AkariRings.Land: Put(PaintLand, 20f / 60f, RingTone.Pink).c = 1f; return;
                case AkariRings.Fade: return;            // a ring lets go of its light by itself

                default: AkariJudgmentPiece(s, id, at, a); return;
            }
        }

        static float AkariFloorAt(RingFx x) => x.f != null && x.f.rig != null ? AkariBody.Floor(x.f) : x.from.y;

        /// <summary>The middle of her two fists, or where it was asked for.</summary>
        static Vector2 AkariPalms(AkariStage s, RingFx x)
        {
            if (x.f == null || x.f.rig == null) return x.at;
            var h = s.Hands(x.f);
            return (h.Now(AkariLimb.FrontFist) + h.Now(AkariLimb.RearFist)) * 0.5f;
        }

        /// <summary>The chest of whoever she fights, or <paramref name="far"/> metres ahead of her.</summary>
        static Vector2 AkariFoe(RingFx x, float far)
        {
            var foe = x.f != null ? x.f.opponent : null;
            return foe != null && foe.rig != null ? foe.rig.World(B.Chest, Vector2.zero) : x.at + x.dir * far;
        }

        // ================================================================================================ what is caught

        /// <summary>Iron Bridge: both forearms crossed, five rings stand before them one behind the other, turning against each other, and light crawls from one to the next.</summary>
        static readonly AkariPainter PaintBridge = (s, x) =>
        {
            Vector2 c = x.at;
            float born = Mathf.Clamp01(x.F / 6f), left = Mathf.Clamp01((x.life - x.t) * 60f / 6f) * x.on;
            for (int i = 0; i < 5; i++)
            {
                float q = KMath.Apply(Ease.OutBack, Mathf.Clamp01(born * 1.6f - 0.15f * i)), wave = Mathf.Sin(x.t * 11f - i * 0.9f), r = (0.19f + 0.065f * i) * q;
                if (q <= 0f) continue;
                Vector2 at = c + x.dir * (0.03f + 0.085f * i + 0.012f * wave);
                var p = new RingPose(at, r, AkariAlong(KMath.Rot(x.dir, 5f * wave), 0.42f), x.t * (i % 2 == 0 ? 420f : -420f), x.tone, 0.45f + 0.35f * wave, left);
                s.Shock(p, s.about, s.front, -0.22f);
                if (i == 4) AkariDress(s, p, s.about, s.front, x.t, x.seed, left);
                if (i > 0 && (Mathf.FloorToInt(x.t * 13f) + i) % 3 == 0)
                {
                    float a = AkariDraw.Hash(i, Mathf.Floor(x.t * 13f)) * Mathf.PI;
                    AkariDraw.Bolt(s.front, at + new Hoop(p.axis).On(a) * r, at - x.dir * 0.085f + new Hoop(p.axis).On(a + 0.5f) * (r - 0.06f), 0.008f, 0.05f, AkariDraw.Body(x.tone), Color.white, left, x.t, i, 24f, 0);
                }
            }
            float beat = Mathf.Repeat(x.t * 3f, 1f);
            AkariDraw.Circle(s.front, s.front, c + x.dir * 0.4f, AkariAlong(x.dir, 0.42f), 0.45f + 0.28f * beat, 0.012f * (1f - beat), x.tone, left * (1f - beat));
        };

        /// <summary>Sakura Reversal: a ring turns before each hand like a spun coin, one against the other, and a thread of light holds the two together. It waits for a blade.</summary>
        static readonly AkariPainter PaintReversal = (s, x) =>
        {
            float born = KMath.Apply(Ease.OutBack, Mathf.Clamp01(x.F / 7f)), left = Mathf.Clamp01((x.life - x.t) * 60f / 6f) * x.on, spin = x.t * 11f;
            // one before each palm as it is drawn, never less than a hand's breadth between them, and never over her face
            var hands = x.f != null && x.f.Sprites != null ? s.Hands(x.f) : null;
            Vector2 high = hands != null ? hands.Now(AkariLimb.FrontFist) : x.at + Vector2.up * 0.3f, low = hands != null ? hands.Now(AkariLimb.RearFist) : x.at - Vector2.up * 0.3f;
            if (high.y < low.y) (high, low) = (low, high);
            (high, low) = (high + x.dir * 0.17f, low + x.dir * 0.17f);
            Vector2 apart = high - low;
            if (apart.magnitude < 0.52f) { Vector2 mid = (high + low) * 0.5f, way = (apart.sqrMagnitude > 1e-3f ? apart.normalized : Vector2.up) * 0.26f; (high, low) = (mid + way, mid - way); }
            if (x.f != null) { Vector2 eyes = AkariBody.Eyes(x.f); float clear = 0.46f - (high - eyes).magnitude; if (clear > 0f) high += (x.dir * 0.75f + Vector2.down * 0.65f).normalized * clear; }
            Vector2 m = (high + low) * 0.5f, off = high - m;
            (AkariDraw.P[0], AkariDraw.P[1], AkariDraw.P[2]) = (m + off, m + x.dir * (0.09f * Mathf.Sin(x.t * 16f)), m - off);
            (AkariDraw.Z[0], AkariDraw.Z[1], AkariDraw.Z[2]) = (1f, 1f, 1f);
            AkariDraw.Energy(s.front, null, 3, x.tone, 0.02f, left * born, s.time, x.seed);
            for (int i = 0; i < 2; i++)
            {
                float turn = spin * (i == 0 ? 1f : -1f);
                var p = new RingPose(m + off * (i == 0 ? 1f : -1f), 0.25f * born, new Vector3(Mathf.Sin(turn), 0.16f, Mathf.Cos(turn)), turn * 40f, x.tone, 0.7f, left);
                s.Ring(p, s.about, s.front, 0.65f);
                // the ghost of its spin
                AkariDraw.Circle(s.about, s.front, p.at, new Vector3(0f, 1f, 0.3f), p.r * 1.06f, 0.008f, x.tone, 0.6f * left);
                AkariDress(s, p, s.about, s.front, x.t, x.seed + i, left);
            }
            // sakura for whoever looks closely: five petals ride round the gap
            for (int i = 0; i < 5; i++)
            {
                float q = 72f * i + x.t * 210f;
                AkariDraw.Petal(s.front, m + KMath.Dir(q) * new Vector2(0.2f, off.magnitude + 0.24f), q + 90f, 0.11f * born, x.t * 6f + i, PetalLit, PetalDeep, left);
            }
        };

        /// <summary>
        /// A blow is held. Two rings slip over the weapon from both sides, cross, and close on it with a jerk; light runs along it for as long as the fight stands still. The Reversal then turns the two over and
        /// lets go; the Bridge pushes off.
        /// </summary>
        static readonly AkariPainter PaintHeld = (s, x) =>
        {
            float f = x.F, shut = KMath.Apply(Ease.OutBack, Mathf.Clamp01(f / 4f)), wrench = KMath.Apply(Ease.InOutCubic, Mathf.Clamp01((f - 11f) / 6f)), go = KMath.Apply(Ease.InQuad, Mathf.Clamp01((f - 16f) / 8f));
            Vector2 blade = KMath.Rot(x.dir, 24f - 110f * wrench * (x.heavy ? 1f : 0.4f) * x.Side), shake = f < 11f ? new Vector2(Mathf.Sin(f * 2.9f), Mathf.Cos(f * 3.7f)) * (0.016f * (1f - f / 11f)) : default, c = x.from + shake;
            float there = 1f - go;
            // the weapon between them, white hot
            AkariDraw.Needle(s.front.under, c - blade * 0.75f, c + blade * 0.75f, 0.045f * there, AkariDraw.Body(x.tone).WithA(there), 0.5f);
            AkariDraw.Needle(s.front.light, c - blade * 0.7f, c + blade * 0.7f, 0.024f * there, Color.white.WithA(there * AkariDraw.Flash), 0.5f);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? 1f : -1f;
                Vector2 at = c + blade * (side * Mathf.Lerp(0.62f, 0.12f, shut)) + blade * (side * 0.7f * go);
                Vector2 lean = KMath.Rot(blade, side * Mathf.Lerp(8f, 33f, shut));
                var p = new RingPose(at, Mathf.Lerp(0.44f, x.heavy ? 0.29f : 0.33f, shut), AkariAlong(lean, 0.5f), side * (f * 30f + 160f * wrench), x.tone, 1.1f - 0.6f * go, there);
                if (x.heavy) s.Ring(p, s.front, s.front, 0.8f * there); else s.Shock(p, s.front, s.front, -0.1f);
            }
            if (f < 17f)
                for (int i = 0; i < 3; i++)
                {
                    float a = (120f * i + 47f * Mathf.Floor(f / 3f)) * Mathf.Deg2Rad, r = 0.34f + 0.2f * AkariDraw.Hash(i, Mathf.Floor(f / 3f));
                    AkariDraw.Bolt(s.front, c, c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r, 0.009f, 0.07f, AkariDraw.Body(x.tone), Color.white, there, x.t, i, 20f, 1);
                }
        };

        /// <summary>The heel out of the Reversal: three torn rings go off it one after the other down the line of the kick, each wider than the last, and petals are torn along.</summary>
        static readonly AkariPainter PaintKick = (s, x) =>
        {
            float f = x.F, u = x.U, flash = Mathf.Clamp01(1f - f / 6f);
            for (int k = 2; k >= 0; k--)
            {
                float q = Mathf.Clamp01((f - 1.6f * k) / 18f), open = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(q * 1.2f));
                if (q <= 0f) continue;
                var p = new RingPose(x.from + x.dir * ((0.25f + 0.62f * k) * open), (0.34f + 0.17f * k) * open, AkariAlong(x.dir, 0.38f), 300f * q, x.tone, 1.6f * (1f - q), 1f - KMath.Apply(Ease.InCubic, q)) { band = Mathf.Lerp(0.6f, 0.14f, open) };
                AkariDraw.Torn(s.front, s.front, p, 0.36f * (1f - 0.5f * q), s.time, x.seed + k, k == 0 ? 0.96f * (1f - q) : 0f);
                s.Shock(p, s.front, s.front, 0.9f * (1f - q));
            }
            float go = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u * 1.3f)), tail = KMath.Apply(Ease.InQuad, u);
            for (int i = -2; i <= 2; i++)
            {
                Vector2 d = KMath.Rot(x.dir, i * 9f), a = x.from + d * (1.9f * tail), b = x.from + d * (2.3f - 0.25f * Mathf.Abs(i)) * go;
                AkariDraw.Needle(s.front.under, a, b, (0.085f - 0.018f * Mathf.Abs(i)) * (1f - u), AkariDraw.Body(x.tone), 0.6f);
                AkariDraw.Needle(s.front.light, a, b, (0.034f - 0.008f * Mathf.Abs(i)) * (1f - u), AkariDraw.Lit(x.tone), 0.6f);
            }
            AkariDraw.Core(s.front, x.from, 0.36f * flash, AkariDraw.Body(x.tone), flash);
            for (int i = 0; i < 8; i++)
            {
                Vector2 d = KMath.Rot(x.dir, (AkariDraw.Hash(i, x.seed) - 0.5f) * 80f);
                AkariDraw.Petal(s.front, x.from + d * ((0.6f + 1.3f * AkariDraw.Hash(i + 9, x.seed)) * go) + Vector2.down * (0.5f * u * u), 200f * u + i * 50f, 0.15f * (1f - tail), 9f * u + i, PetalLit, PetalDeep);
            }
            AkariDraw.DeckRing(s.deck, new Vector2(x.from.x, AkariFloorAt(x) + 0.02f), 1.7f * go, 0.09f * (1f - u), AkariDraw.Body(x.tone), 1f - u);
        };

        // ================================================================================================ ringLock

        /// <summary>
        /// The contest. One line of light runs from her palms to him, and both push against it: where the two lights meet there is a white star, and it wanders. The rings themselves stand in the line behind each other and
        /// leave one by one (<see cref="RingCue.Flight"/>).
        /// </summary>
        static readonly AkariPainter PaintPour = (s, x) =>
        {
            Vector2 a = x.at + x.dir * 0.3f, b = AkariFoe(x, 3.4f) - x.dir * 0.35f;
            b.y = Mathf.Lerp(a.y, b.y, 0.5f);
            float f = x.F, born = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(f / 14f)), left = Mathf.Clamp01((x.life - x.t) * 60f / 8f) * x.on, push = Mathf.Clamp01(f / 70f);
            float meet = Mathf.Lerp(0.42f, 0.7f, push) + 0.045f * Mathf.Sin(x.t * 7f) + 0.02f * Mathf.Sin(x.t * 31f), beat = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(x.t * Mathf.Lerp(14f, 34f, push)), 3f);
            Vector2 star = Vector2.Lerp(a, b, meet);
            float strong = born * left;
            // her half gold, his half pale
            for (int half = 0; half < 2; half++)
            {
                Vector2 from = half == 0 ? a : b;
                const int N = 7;
                for (int i = 0; i < N; i++)
                {
                    float q = i / (N - 1f);
                    AkariDraw.P[i] = Vector2.Lerp(from, star, half == 0 ? q * born : Mathf.Lerp(1f - born, 1f, q)) + Vector2.up * (0.03f * Mathf.Sin(q * 12f - x.t * 34f) * Mathf.Sin(q * Mathf.PI));
                    AkariDraw.Z[i] = 1f;
                }
                AkariDraw.Energy(s.front, null, N, half == 0 ? RingTone.Gold : RingTone.Ivory, (half == 0 ? 0.062f : 0.042f) * (1f + 0.35f * beat), strong, s.time, x.seed + half, 0.8f);
            }
            // where they meet
            AkariDraw.Core(s.front, star, (0.17f + 0.1f * beat) * strong, AkariDraw.Body(x.tone), strong);
            AkariDraw.Glint(s.front, star, (0.55f + 0.25f * beat) * strong, 90f + 8f * Mathf.Sin(x.t * 23f), x.tone, strong * 0.9f);
            for (int k = 0; k < 2; k++)
            {
                float q = Mathf.Repeat(x.t * 3.4f + k * 0.5f, 1f);
                AkariDraw.Circle(s.front, s.front, star, AkariAlong(x.dir, 0.35f), Mathf.Lerp(0.1f, 0.52f, q), 0.018f * (1f - q), x.tone, strong * (1f - q));
            }
            for (int i = 0; i < 3; i++) AkariDraw.Bolt(s.front, star, star + KMath.Dir(AkariDraw.Hash(i, Mathf.Floor(x.t * 16f)) * 360f) * 0.45f, 0.008f, 0.09f, AkariDraw.Body(x.tone), Color.white, strong * 0.9f, x.t, i, 16f, 1);
            // and the light of it on the deck
            float floor = AkariFloorAt(x) + 0.02f;
            AkariDraw.DeckGlow(s.deck, new Vector2((a.x + b.x) * 0.5f, floor), Mathf.Abs(b.x - a.x) * 0.62f, AkariDraw.Body(x.tone), 0.4f * strong, 0.08f);
            AkariDraw.DeckGlow(s.deck, new Vector2(star.x, floor), 1f + 0.3f * beat, Color.Lerp(AkariDraw.Body(x.tone), Color.white, 0.5f), 0.9f * strong);
        };

        /// <summary>The line bursts and the rings are thrown back the way they came: they turn over, bounce off the deck once and lose their light.</summary>
        static readonly AkariPainter PaintScatter = (s, x) =>
        {
            float u = x.U, t = x.t, floor = AkariFloorAt(x) + 0.12f;
            for (int i = 0; i < x.n; i++)
            {
                float h = AkariDraw.Hash(i, x.seed), k = AkariDraw.Hash(i + 11, x.seed);
                Vector2 v = new(-x.dir.x * (2.4f + 3.2f * h), 2.4f + 2.6f * k), at = x.from + v * (t * (1f - 0.25f * u)) + Vector2.down * (4.9f * 1.15f * t * t);
                if (at.y < floor) at.y = floor + Mathf.Abs(Mathf.Sin((floor - at.y) * 2.4f)) * 0.28f * (1f - u);
                float roll = t * (13f + 9f * k) + i;
                var p = new RingPose(at, AkariRingSize * (1f - 0.15f * u), new Vector3(Mathf.Sin(roll), Mathf.Cos(roll), 0.55f), roll * 50f, x.tone, 1.3f * (1f - u) * (1f - u), 1f - KMath.Apply(Ease.InCubic, u));
                AkariDraw.Wake(s.front, at, at - (v + Vector2.down * (9.8f * 1.15f * t)) * 0.05f, 0.13f, AkariDraw.Body(x.tone), (1f - u) * (1f - u));
                s.Ring(p, s.front, s.front, 0.7f * (1f - u));
            }
            float go = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u * 1.5f));
            for (int i = 0; i < 12; i++)
            {
                Vector2 d = KMath.Dir(30f * i + 20f * AkariDraw.Hash(i + 30, x.seed)), p = x.from + d * ((0.7f + 0.9f * AkariDraw.Hash(i + 40, x.seed)) * go);
                AkariDraw.Needle(s.front.under, p - d * (0.6f * (1f - u)), p, 0.03f * (1f - u), AkariDraw.Body(x.tone), 0.85f);
                AkariDraw.Needle(s.front.light, p - d * (0.4f * (1f - u)), p, 0.014f * (1f - u), AkariDraw.Lit(x.tone), 0.85f);
            }
        };

        // ================================================================================================ hannyasPrison

        /// <summary>Four rings leave her palms and swing wide round him, each to the side of the cage it will be. On the last frame they lock.</summary>
        static readonly AkariPainter PaintCast = (s, x) =>
        {
            Vector2 from = AkariPalms(s, x) + x.dir * 0.15f, feet = new(x.at.x, AkariFloorAt(x));
            if (x.size.x <= 0f) x.size.x = 2.6f;
            float u = x.U;
            for (int i = 0; i < 4; i++)
            {
                float q = KMath.Apply(Ease.InOutCubic, Mathf.Clamp01(u * 1.25f - 0.08f * i));
                Vector2 to = CagePlace(feet, x.size.x * 0.5f, i, out var lies, out float r), middle = feet + Vector2.up * 1.1f;
                to = middle + (to - middle) * 1.35f;
                Vector2 bow = new Vector2(0f, i == 3 ? -0.3f : 0.9f - 0.35f * i) * Mathf.Sin(q * Mathf.PI), at = Vector2.Lerp(from, to, q) + bow;
                var p = new RingPose(at, Mathf.Lerp(0.2f, Mathf.Min(0.6f, r * 0.55f), q * q), Vector3.Slerp(AkariAlong(x.dir, 0.5f), lies, q), x.t * 700f, x.tone, 0.5f + 0.6f * u, x.on * Mathf.Clamp01(q * 8f));
                AkariDraw.Wake(s.front, at, Vector2.Lerp(from, at, 0.55f), p.r * 0.5f, AkariDraw.Body(x.tone), 0.7f * x.on * Mathf.Sin(q * Mathf.PI));
                s.Ring(p, s.front, s.front, 0.7f);
            }
            AkariDraw.DeckRing(s.deck, feet + Vector2.up * 0.02f, x.size.x * 0.5f * Mathf.Lerp(1.5f, 1f, u), 0.03f, AkariDraw.Body(x.tone), u * x.on);
        };

        /// <summary>A ring of the cage: 0 and 1 stand at its two ends, 2 lies over his head, 3 on the deck. All of them are as large as what they hold.</summary>
        static Vector2 CageRing(RingFx x, int i, out Vector3 axis, out float r) => CagePlace(x.at, x.size.x * 0.5f, i, out axis, out r);

        static Vector2 CagePlace(Vector2 c, float half, int i, out Vector3 axis, out float r)
        {
            switch (i)
            {
                case 0: axis = new Vector3(1f, 0f, 0.36f); r = 1.02f; return c + new Vector2(-half, 1.08f);
                case 1: axis = new Vector3(-1f, 0f, 0.36f); r = 1.02f; return c + new Vector2(half, 1.08f);
                case 2: axis = new Vector3(0f, 1f, 0.2f); r = half; return c + new Vector2(0f, 2.12f);
                default: axis = new Vector3(0f, 1f, 0.2f); r = half; return c + new Vector2(0f, 0.05f);
            }
        }

        /// <summary>
        /// Four rings lock round him: one at each end, one over him, one under him, with bars of light between the two that lie. He stands in it, the further half of every ring behind him and the nearer one before.
        /// The one that strikes next has burned brighter for a while.
        /// </summary>
        static readonly AkariPainter PaintCage = (s, x) =>
        {
            x.at = new Vector2(x.from.x, AkariFloorAt(x));
            float f = x.F, left = Mathf.Clamp01((x.life - x.t) * 60f / 14f) * x.on, half = x.size.x * 0.5f, warn = 1f - 0.4f * Mathf.Clamp01((x.life - x.t) / 0.5f);
            Color body = AkariDraw.Body(x.tone), lit = AkariDraw.Lit(x.tone);
            for (int i = 3; i >= 0; i--)
            {
                float shut = KMath.Apply(Ease.OutBack, Mathf.Clamp01((f - 1.5f * i) / 9f));
                Vector2 at = CageRing(x, i, out var axis, out float r), middle = x.at + Vector2.up * 1.1f;
                at = middle + (at - middle) * Mathf.LerpUnclamped(1.9f, 1f, shut);
                bool next = i == x.n && x.a > 0f;
                float hot = next ? 0.8f + 0.5f * Mathf.Sin(x.t * 40f) : 0.28f + 0.1f * Mathf.Sin(x.t * 5f + i * 1.7f);
                var p = new RingPose(at, r * Mathf.Lerp(1.3f, 1f, shut), axis, x.t * (i % 2 == 0 ? 55f : -55f), x.tone, hot, left * Mathf.Clamp01(shut * 2f)) { band = 0.17f };
                AkariDraw.Halo(s.behind, s.front, p, 0.14f, (next ? 1f : 0.45f) * left);
                s.behind.rings.Half(p, false);
                s.front.rings.Half(p, true);
            }
            if (x.a > 0f && (x.a -= x.dt) <= 0f) x.n = -1;
            // the bars
            float bars = Mathf.Clamp01((f - 8f) / 8f) * left;
            for (int i = 0; i < 10; i++)
            {
                float a = 36f * i + x.t * 14f, c = Mathf.Cos(a * Mathf.Deg2Rad), z = -Mathf.Sin(a * Mathf.Deg2Rad);
                var to = z > 0f ? s.front : s.behind;
                Vector2 foot = x.at + new Vector2(c * half * 0.97f, 0.05f - z * half * 0.19f), head = foot + Vector2.up * 2.07f;
                float glow = 0.35f + 0.3f * Mathf.Sin(x.t * 7f + i * 2f);
                AkariDraw.Needle(to.under, foot, Vector2.Lerp(foot, head, bars), 0.014f, body.WithA(0.75f * left), 0.5f);
                AkariDraw.Needle(to.light, foot, Vector2.Lerp(foot, head, bars), 0.007f, lit.WithA(glow * left * warn), 0.5f);
            }
            AkariDraw.DeckGlow(s.deck, x.at, half * 1.25f, body, 0.55f * left);
        };

        /// <summary>An end of the cage has struck: it jerks inward after the ring it threw, and light runs up and down it.</summary>
        static readonly AkariPainter PaintPulse = (s, x) =>
        {
            float u = x.U, go = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u * 1.4f)), side = Mathf.Sign(x.dir.x == 0f ? 1f : x.dir.x), floor = AkariFloorAt(x);
            Vector2 c = new(x.from.x + side * 0.16f * Mathf.Sin(Mathf.Clamp01(u * 1.5f) * Mathf.PI), floor + 1.08f);
            AkariDraw.Circle(s.behind, s.front, c, new Vector3(side, 0f, 0.36f), 1.02f + 0.16f * go, 0.03f * (1f - u) + 0.002f, x.tone, 1f - u, 1.6f);
            for (int i = 0; i < 5; i++)
            {
                Vector2 a = x.from + new Vector2(0f, (i - 2) * 0.13f), b = a + x.dir * (1.1f * go);
                AkariDraw.Needle(s.front.light, a + x.dir * (0.9f * u), b, 0.02f * (1f - u), AkariDraw.Lit(x.tone), 0.7f);
            }
        };

        /// <summary>A bow of a ring that has broken: <paramref name="wide"/> radians of it, thrown by <paramref name="shift"/> and turned by <paramref name="spin"/> degrees about its own middle.</summary>
        static void AkariBow(AkariLayer to, Vector2 c, in Hoop h, float r, float from, float wide, Vector2 shift, float spin, float half, Color body, Color lit)
        {
            if (half <= 0.002f) return;
            Vector2 m = h.On(from + wide * 0.5f) * r;
            for (int q = 0; q < 5; q++) AkariDraw.P[q] = c + m + shift + KMath.Rot(h.On(from + wide * q / 4f) * r - m, spin);
            AkariDraw.Hard(to.under, AkariDraw.P, 0, 4, half + 0.014f, half + 0.014f, AkariDraw.Ink, AkariDraw.Ink);
            AkariDraw.Hard(to.under, AkariDraw.P, 0, 4, half, half, body, body);
            AkariDraw.Hard(to.light, AkariDraw.P, 0, 4, half * 0.35f, half * 0.35f, lit, lit);
        }

        /// <summary>The cage shatters: each ring bursts into bows of itself that are flung outward and turn over.</summary>
        static readonly AkariPainter PaintCageBreaks = (s, x) =>
        {
            float u = x.U, go = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u * 1.2f)), t = x.t;
            x.at = x.from;
            Color body = AkariDraw.Body(x.tone), lit = AkariDraw.Lit(x.tone);
            for (int i = 0; i < 4; i++)
            {
                Vector2 c = CageRing(x, i, out var axis, out float r);
                var h = new Hoop(axis);
                for (int k = 0; k < 7; k++)
                {
                    // a bow of the ring, seven to each
                    float a0 = Mathf.PI * 2f * k / 7f + i, wide = Mathf.PI * 2f / 7f * 0.8f;
                    Vector2 away = (c + h.On(a0 + wide * 0.5f) * r - (x.from + Vector2.up * 1.1f)).normalized;
                    AkariBow(s.front, c, h, r, a0, wide, away * ((0.5f + 1.1f * AkariDraw.Hash(k + i * 9, x.seed)) * go) + Vector2.down * (2.2f * t * t),
                        t * 760f * (AkariDraw.Hash(k + i * 7, x.seed) - 0.5f), 0.06f * (1f - KMath.Apply(Ease.InQuad, u)), body, lit.WithA(1f - u));
                }
            }
            AkariDraw.DeckRing(s.deck, x.from + Vector2.up * 0.02f, x.size.x * (0.4f + 0.9f * go), 0.12f * (1f - u), lit, 1f - u);
        };

        /// <summary>Its time is over: the four lose their light, open and rise.</summary>
        static readonly AkariPainter PaintCageLifts = (s, x) =>
        {
            float u = x.U, go = KMath.Apply(Ease.InQuad, u);
            x.at = x.from;
            for (int i = 3; i >= 0; i--)
            {
                Vector2 at = CageRing(x, i, out var axis, out float r) + Vector2.up * (0.7f * go);
                var p = new RingPose(at, r * (1f + 0.25f * go), axis, 60f * u, x.tone, 0.2f * (1f - u), 1f - u) { band = 0.17f * (1f - 0.7f * u) };
                s.behind.rings.Half(p, false);
                s.front.rings.Half(p, true);
            }
        };

        // ================================================================================================ heartOfTen

        /// <summary>
        /// All ten are pressed together between her palms: four make a core that turns one way, six a shell about it that turns the other, each on a line of its own, so that it is a ball and not a stack. They come in one
        /// after the other in narrowing turns; it shrinks, whitens and shakes before it opens.
        /// </summary>
        static readonly AkariPainter PaintHeart = (s, x) =>
        {
            // between her palms, wherever the drawing has them
            Vector2 c = x.f != null && x.f.Sprites != null ? x.from = Vector2.Lerp(x.begun ? x.from : AkariPalms(s, x), AkariPalms(s, x), 0.45f) : x.at;
            float u = x.U, f = x.F, press = KMath.Apply(Ease.InOutCubic, Mathf.Clamp01((u - 0.45f) / 0.45f)), shake = u > 0.72f ? (u - 0.72f) * 0.1f : 0f;
            c += new Vector2(Mathf.Sin(f * 2.7f), Mathf.Cos(f * 3.3f)) * shake;
            float whole = Mathf.Lerp(0.5f, 0.36f, press) + 0.02f * Mathf.Sin(x.t * 18f);
            // light is drawn in from all sides, over the deck too
            for (int i = 0; i < 9; i++)
            {
                float q = Mathf.Repeat(x.t * 1.9f + i * 0.111f, 1f), r = Mathf.Lerp(1.9f, whole, KMath.Apply(Ease.InQuad, q)), a = 40f * i + 90f * q;
                Vector2 d = KMath.Dir(a);
                AkariDraw.Needle(s.front.light, c + d * (r + 0.4f * q), c + d * r, 0.013f * q, Color.Lerp(AkariDraw.Body(x.tone), Color.white, q).WithA(0.8f * q * x.on), 0.7f);
            }
            AkariDraw.Core(s.front, c, whole * Mathf.Lerp(0.3f, 0.85f, u), Color.Lerp(AkariDraw.Body(RingTone.Gold), AkariDraw.Body(RingTone.Crimson), press), (0.4f + 0.6f * u) * x.on);
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < 10; i++)
                {
                    bool core = i < 4;
                    float q = Mathf.Clamp01((f - 2.4f * i) / 16f);
                    if (q <= 0f) continue;
                    float turn = x.t * (core ? 7.5f : -4.2f) * (1f + 1.5f * press) + i * (core ? 0.785f : 0.524f), tip = core ? 0.35f + 0.3f * i : -0.5f + 0.32f * (i - 4);
                    Vector3 axis = new(Mathf.Sin(turn) * Mathf.Cos(tip), Mathf.Sin(tip) + 0.35f * Mathf.Cos(turn * 0.6f), Mathf.Cos(turn) * Mathf.Cos(tip));
                    Vector2 from = x.f != null ? AkariBody.Chest(x.f) + KMath.Dir(36f * i) * 1.25f : c + KMath.Dir(36f * i) * 1.25f, at = AkariBeads.Gather(from, c, 200f * x.Side, q);
                    float r = Mathf.Lerp(AkariRingSize, whole * (core ? 0.56f : 1f), q);
                    var p = new RingPose(at, r, axis, turn * 60f, RingTone.Gold, 0.4f + 0.9f * u, x.on) { band = core ? 0.34f : 0.2f };
                    // every far half first, then every near one, so that the core lies inside its shell
                    if (pass == 0) { AkariDraw.Halo(s.about, s.front, p, 0.1f, 0.25f); s.front.rings.Half(p, false); }
                    else s.front.rings.Half(p, true);
                }
            if (u > 0.35f)
                for (int i = 0; i < 3; i++) AkariDraw.Bolt(s.front, c + KMath.Dir(120f * i + 200f * x.t) * whole, c + KMath.Dir(120f * i + 200f * x.t + 30f) * (whole + 0.5f * u), 0.01f, 0.1f, AkariDraw.Body(RingTone.Crimson), Color.white, u * x.on, x.t, i, 18f, 1);
            Vector2 floor = new(c.x, AkariFloorAt(x) + 0.02f);
            AkariDraw.DeckGlow(s.deck, floor, 0.8f + 1.3f * u, AkariDraw.Body(RingTone.Gold), 0.9f * u * x.on);
            float wave = Mathf.Repeat(x.t * 1.8f, 1f);
            AkariDraw.DeckRing(s.deck, floor, 1.9f * (1f - wave) + 0.1f, 0.04f * wave, AkariDraw.Body(RingTone.Gold), wave * (1f - wave) * 3f * x.on, ink: 0f);
        };

        /// <summary>The heart opens: a front of torn rings runs over the whole stage before her, a beam behind it, everything red but the floor she has left him.</summary>
        static readonly AkariPainter PaintBlast = (s, x) =>
        {
            float u = x.U, f = x.F, go = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(f / 16f)), fade = 1f - KMath.Apply(Ease.InQuad, Mathf.Clamp01((u - 0.4f) / 0.6f)), far = x.size.x, flash = Mathf.Clamp01(1f - f / 8f);
            Color body = AkariDraw.Body(x.tone), lit = AkariDraw.Lit(x.tone);
            Vector2 up = Vector2.up, a = x.from, b = a + x.dir * (far * go);
            float floor = AkariFloorAt(x), h0 = 0.3f * fade, h1 = Mathf.Lerp(0.5f, 1.35f, go) * fade;
            // the beam, wider the further it is
            const int N = 12;
            for (int i = 0; i <= N; i++) AkariDraw.P[i] = Vector2.Lerp(a, b, i / (float)N) + up * (0.05f * Mathf.Sin(i * 1.9f + x.t * 50f) * fade);
                        AkariDraw.Hard(s.front.under, AkariDraw.P, 0, N, h0 * 0.25f, h1, body.WithA(0.85f * fade), body.WithA(0.1f * fade), 0.5f);
            AkariDraw.Soft(s.front.light, AkariDraw.P, 0, N, h0 * 0.9f, h1 * 0.7f, Color.white.WithA(fade * AkariDraw.Flash), lit.WithA(0.2f * fade));
            for (int i = 0; i < 5; i++)
            {
                float q = Mathf.Clamp01((f - 1.7f * i) / 18f), run = KMath.Apply(Ease.OutCubic, q);
                if (q <= 0f || q >= 1f) continue;
                var p = new RingPose(a + x.dir * (far * run * (1f - 0.1f * i)), Mathf.Lerp(0.35f, 1.3f - 0.1f * i, run), AkariAlong(x.dir, 0.3f), 200f * q, x.tone, 1.8f * (1f - q), 1f - KMath.Apply(Ease.InCubic, q)) { band = Mathf.Lerp(0.5f, 0.12f, run) };
                AkariDraw.Torn(s.front, s.front, p, 0.42f * (1f - 0.4f * q), s.time, x.seed + i, 0f);
                s.Shock(p, s.front, s.front, 0.8f * (1f - q));
            }
            // strokes along the line, some of them over the deck
            for (int i = 0; i < 9; i++)
            {
                float y = Mathf.Lerp(floor + 0.08f, a.y + 1.3f, AkariDraw.Hash(i, x.seed)), start = far * KMath.Apply(Ease.InQuad, u) * (0.5f + 0.5f * AkariDraw.Hash(i + 9, x.seed)), end = far * go * (0.75f + 0.25f * AkariDraw.Hash(i + 20, x.seed));
                Vector2 p = new(a.x + x.dir.x * start, Mathf.Lerp(a.y, y, 0.4f)), q = new(a.x + x.dir.x * end, y);
                AkariDraw.Needle(s.front.under, p, q, 0.045f * fade, body, 0.7f);
                AkariDraw.Needle(s.front.light, p, q, 0.018f * fade, lit, 0.7f);
            }
            // it stays bright where it comes from, and round
            AkariDraw.Core(s.front, a, h0 * 1.25f, body, fade);
            AkariDraw.Core(s.front, a + x.dir * 0.3f, 0.55f * flash, body, flash);
            AkariDraw.DeckGlow(s.deck, new Vector2(a.x + x.dir.x * far * 0.5f * go, floor + 0.02f), far * 0.55f * go + 0.4f, body, 1f * fade, 0.05f);
        };

        // ================================================================================================ fallingStar

        /// <summary>Five rings lie over each other under her boots and go off one after the other: that throws her up.</summary>
        static readonly AkariPainter PaintRise = (s, x) =>
        {
            float u = x.U, f = x.F, floor = AkariFloorAt(x) + 0.04f;
            for (int i = 0; i < 5; i++)
            {
                float q = Mathf.Clamp01((f - 2f * i) / 16f), go = KMath.Apply(Ease.OutExpo, q);
                if (q <= 0f) continue;
                var p = new RingPose(new Vector2(x.from.x, floor + (0.15f + 0.5f * i) * go), Mathf.Lerp(0.3f, 0.62f - 0.07f * i, go), new Vector3(0f, 1f, 0.36f), q * 420f, x.tone, 1.5f * (1f - q), 1f - KMath.Apply(Ease.InCubic, q)) { band = 0.26f };
                if (x.id == AkariRings.StarRise) s.Ring(p, s.behind, s.front, 0.8f * (1f - q)); else s.Shock(p, s.behind, s.front, 1f - q);
            }
            for (int i = 0; i < 7; i++)
            {
                float px = x.from.x + (i - 3) * 0.13f, go = KMath.Apply(Ease.OutExpo, u), tail = KMath.Apply(Ease.InQuad, u), tall = 2.5f - 0.3f * Mathf.Abs(i - 3);
                AkariDraw.Needle(s.behind.under, new Vector2(px, floor + tall * tail), new Vector2(px, floor + tall * go), 0.04f * (1f - u), AkariDraw.Body(x.tone), 0.7f);
                AkariDraw.Needle(s.behind.light, new Vector2(px, floor + tall * tail), new Vector2(px, floor + tall * go), 0.018f * (1f - u), AkariDraw.Lit(x.tone), 0.7f);
            }
            AkariDraw.DeckRing(s.deck, new Vector2(x.from.x, floor), 1.3f * KMath.Apply(Ease.OutExpo, u), 0.09f * (1f - u), AkariDraw.Body(x.tone), 1f - u);
        };

        /// <summary>She falls: a torn ring before her palm, the others strung out above her in the way she comes, lines of air at both sides.</summary>
        static readonly AkariPainter PaintDive = (s, x) =>
        {
            // from the palm that leads to the boot that comes last: that line is the way she falls
            Vector2 palm = x.at + new Vector2(x.dir.x * 0.25f, 0.25f), boot = palm + new Vector2(-x.dir.x * 0.5f, 1.6f);
            if (x.f != null && x.f.Sprites != null)
            {
                Vector2 one = AkariBody.At(x.f, AkariLimb.FrontFist), two = AkariBody.At(x.f, AkariLimb.RearFist);
                (palm, boot) = (one.y < two.y ? one : two, AkariBody.At(x.f, AkariLimb.RearHeel));
                if (boot.y < palm.y + 0.4f) { x.life = 0f; return; }           // the drawing has her down already
            }
            Vector2 back = (boot - palm).normalized, side_ = new(-back.y, back.x), at = palm - back * 0.12f, down = -back;
            float u = x.U, there = Mathf.Clamp01(x.F / 2f) * x.on, len = (boot - palm).magnitude;
            for (int i = 4; i >= 0; i--)
            {
                float up = (0.02f + 0.27f * i) * len * Mathf.Clamp01(0.5f + u);
                var p = new RingPose(at + back * up, 0.4f - 0.03f * i, new Vector3(back.x, back.y, 0.42f), x.t * 900f + 40f * i, i == 0 ? x.tone : RingTone.Gold, 0.8f, there * (1f - 0.1f * i)) { band = 0.28f };
                if (i == 0) AkariDraw.Torn(s.about, s.front, p, 0.36f, s.time, x.seed, 0f);
                s.Ring(p, s.behind, s.front, 0.7f);
            }
            for (int i = 0; i < 7; i++)
            {
                Vector2 a = at + side_ * ((i - 3) * 0.15f) + back * (0.12f * Mathf.Abs(i - 3));
                float tall = len + 1.5f - 0.35f * Mathf.Abs(i - 3);
                AkariDraw.Needle(s.behind.under, a, a + back * tall, 0.05f, AkariDraw.Body(x.tone).WithA(there), 0.08f);
                AkariDraw.Needle(s.behind.light, a, a + back * (tall * 0.8f), 0.02f, AkariDraw.Lit(x.tone).WithA(there), 0.08f);
            }
            AkariDraw.Core(s.front, at + down * 0.05f, 0.2f, AkariDraw.Body(x.tone), there);
        };

        /// <summary>
        /// She comes down palm first. The deck breaks in a star of light exactly as wide as the blow reaches, a torn ring lies on it and opens, a pillar of light stands where she fell and is gone at once; the
        /// cracks glow on for a moment.
        /// </summary>
        static readonly AkariPainter PaintFall = (s, x) =>
        {
            if (!x.begun && s.Find(PaintDive, x.f) is { } dive) dive.life = 0f;         // she is down
            float u = x.U, f = x.F, go = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(f / 14f)), half = x.size.x * 0.5f, floor = AkariFloorAt(x) + 0.03f, flash = Mathf.Clamp01(1f - f / 7f), cool = 1f - KMath.Apply(Ease.InQuad, u);
            Color body = AkariDraw.Body(x.tone), lit = AkariDraw.Lit(x.tone);
            Vector2 c = new(x.from.x, floor);
            // the crater
            AkariDraw.Disc(s.deck.under, c, half * go, half * 0.18f * go, Color.black.WithA(0.85f * cool), AkariDraw.Deep(x.tone).WithA(0.5f * cool));
            for (int i = 0; i < 11; i++)
            {
                float a = Mathf.PI * 2f * (i + 0.6f * AkariDraw.Hash(i, x.seed)) / 11f, len = half * (0.65f + 0.35f * AkariDraw.Hash(i + 9, x.seed)) * go;
                Vector2 d = new(Mathf.Cos(a), Mathf.Sin(a) * 0.18f), elbow = c + d * (len * 0.55f) + new Vector2(-d.y, d.x) * (0.3f * (AkariDraw.Hash(i + 20, x.seed) - 0.5f)), tip = c + d * len;
                AkariDraw.Needle(s.deck.under, c, elbow, 0.05f, body.WithA(cool), 0.1f);
                AkariDraw.Needle(s.deck.under, elbow, tip, 0.035f, body.WithA(cool), 0.05f);
                AkariDraw.Needle(s.deck.light, c, elbow, 0.026f * cool, lit, 0.1f);
                AkariDraw.Needle(s.deck.light, elbow, tip, 0.016f * cool, lit, 0.05f);
            }
            AkariDraw.DeckRing(s.deck, c, half * go, 0.13f * (1f - u) + 0.01f, body, cool, 0.18f);
            // the ring that lies on it, torn
            if (u < 0.6f)
            {
                float q = u / 0.6f;
                var p = new RingPose(c + Vector2.up * 0.1f, half * 0.96f * go, new Vector3(0f, 1f, 0.19f), 120f * q, x.tone, 1.8f * (1f - q), 1f - KMath.Apply(Ease.InCubic, q)) { band = Mathf.Lerp(0.3f, 0.08f, go) };
                AkariDraw.Torn(s.behind, s.front, p, 0.5f * (1f - q), s.time, x.seed, 0f);
                s.Shock(p, s.behind, s.front, 0.9f * (1f - q));
            }
            // shards of the deck and a wall of light
            for (int i = 0; i < 10; i++)
            {
                float side = (i - 4.5f) / 4.5f, high = (1.5f - 0.8f * Mathf.Abs(side)) * (0.7f + 0.5f * AkariDraw.Hash(i, x.seed)), rise = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(f / 10f)), drop = KMath.Apply(Ease.InQuad, Mathf.Clamp01((f - 5f) / 18f));
                Vector2 foot = c + new Vector2(side * half * 0.85f * go, 0f), d = new Vector2(side * 0.55f, 1f).normalized;
                AkariDraw.Needle(s.front.under, foot + d * (high * drop), foot + d * (high * rise), 0.07f * (1f - drop), body, 0.25f);
                AkariDraw.Needle(s.front.light, foot + d * (high * drop), foot + d * (high * rise), 0.028f * (1f - drop), lit, 0.25f);
            }
            if (flash > 0f)
            {
                AkariDraw.Needle(s.front.light, c, c + Vector2.up * 3.6f, 0.13f * flash, Color.white.WithA(flash * AkariDraw.Flash), 0.06f);
                AkariDraw.Core(s.front, c + Vector2.up * 0.15f, 0.6f * flash, body, flash);
            }
            AkariDraw.DeckGlow(s.deck, c, half * 1.5f, body, cool * 0.9f);
        };

        // ================================================================================================ the rest of her ways

        /// <summary>She has gone through him: a straight cut of light from where she began to where she is, and three rings strung on it that are left behind.</summary>
        static readonly AkariPainter PaintPass = (s, x) =>
        {
            float u = x.U, tail = KMath.Apply(Ease.InQuad, u);
            Vector2 b = x.f != null && !x.spent ? x.c_ = new Vector2(AkariBody.Hips(x.f).x, x.from.y) : x.c_, a = Vector2.Lerp(x.from, b, tail);
            float far = (b - x.from).magnitude;
            if (far < 0.8f) return;
            AkariDraw.Needle(s.behind.under, a, b, 0.2f * (1f - u) + 0.01f, AkariDraw.Ink.WithA(0.75f * (1f - u)), 0.7f);
            AkariDraw.Needle(s.front.under, a, b, 0.06f * (1f - u), AkariDraw.Body(x.tone), 0.7f);
            AkariDraw.Needle(s.front.light, a, b, 0.032f * (1f - u), AkariDraw.Lit(x.tone), 0.7f);
            for (int i = 0; i < 3; i++)
            {
                var p = new RingPose(Vector2.Lerp(a, b, 0.18f + 0.28f * i), 0.42f - 0.06f * i, AkariAlong(x.dir, 0.4f), 500f * u, x.tone, 1.3f * (1f - u), 1f - KMath.Apply(Ease.InCubic, Mathf.Clamp01(u * (1f + 0.25f * i)))) { band = Mathf.Lerp(0.4f, 0.12f, u) };
                s.Shock(p, s.behind, s.front, 0.7f * (1f - u));
            }
        };

        /// <summary>She leaves the deck or comes down on it.</summary>
        static readonly AkariPainter PaintLand = (s, x) =>
        {
            float u = x.U, go = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u * 1.2f));
            Vector2 c = new(x.from.x, AkariFloorAt(x) + 0.02f);
            int phase = x.f != null && x.f.Phases != null ? Mathf.Clamp(x.f.Phases.Worn, 0, 2) : 0;
            Color k = phase == 0 ? AkariSakura : phase == 1 ? AkariCrimson : AkariBlood;
            AkariDraw.DeckRing(s.deck, c, x.c * Mathf.Lerp(0.2f, 0.85f, go), 0.06f * (1f - u) + 0.004f, k, 1f - u);
            for (int i = 0; i < 6; i++)
            {
                Vector2 d = KMath.Dir(20f + 28f * i), p = c + d * new Vector2(0.85f, 0.4f) * (x.c * go);
                AkariDraw.Needle(s.front.under, p, p + d * (0.2f * x.c * (1f - u)), 0.02f * (1f - u), k, 0.3f);
            }
        };
    }
}
