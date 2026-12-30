using UnityEngine;

namespace Kage
{
    // Akari's rings once they have left her: what flies, what is strung together, what hangs and waits, and what lies on the deck. The door and the blows are in Vfx.AkariRing.cs.
    public partial class Vfx
    {
        static float AkariGround(RingFx x) => x.f != null && x.f.rig != null ? AkariBody.Floor(x.f) : x.follow != null ? x.at.y : x.from.y;

        /// <summary>What lies round Pink on a court that is as pink as it is.</summary>
        static readonly Color AkariWine_ = KMath.Hex("#3A0620");
        static readonly Color PetalLit = KMath.Hex("#FFC2E0"), PetalDeep = KMath.Hex("#C23A7E");
        static readonly Color AkariWine = KMath.Hex("#8E1530"), AkariSand = KMath.Hex("#C9A98A"), AkariBlood = KMath.Hex("#FF1540"), AkariCrimson = KMath.Hex("#FF2E5E"), AkariBlush = KMath.Hex("#FF7C98"), AkariSakura = KMath.Hex("#FF8CC4");

        // ================================================================================================ in the air

        static readonly AkariPainter PaintFlight = (s, x) =>
        {
            Vector2 before = x.beads[0].at;
            x.beads[0].Follow(x.at, 1.5f, x.dt);
            Vector2 at = x.beads[0].at, way = at - before;
            if (x.dt > 0f || x.wasCount == 0) x.Remember(at);
            float speed = x.dt > 0f ? way.magnitude / x.dt : x.a;
            x.a = Mathf.Lerp(x.a, speed, x.begun ? 0.3f : 1f);
            Vector2 to = way.sqrMagnitude > 1e-6f ? way.normalized : x.dir;
            float born = KMath.Apply(Ease.OutBack, Mathf.Clamp01(x.F / 5f)), turn = x.t * 9f + x.seed, r = AkariRingSize * x.c * (0.55f + 0.45f * born) * (x.tone == RingTone.Crimson ? 1.12f : 1f) * (0.4f + 0.6f * x.on);
            // it tumbles as a coin does, never quite edge on. While it waits it stands in line with the others
            float fast = Mathf.Clamp01(x.a / 5f);
            Vector3 axis = AkariAlong(KMath.Rot(to, 22f * fast * Mathf.Sin(turn)), Mathf.Lerp(0.45f, 0.7f + 0.4f * Mathf.Sin(turn * 0.7f), fast));
            var p = new RingPose(at, r, axis, x.t * 540f * x.Side, x.tone, 0.95f + 0.25f * Mathf.Sin(x.t * 30f), x.on);
            if (x.tone == RingTone.Pink) AkariPetalTail(s, x, r, fast);
            else if (x.wasCount > 2)
            {
                int n = Mathf.Min(x.wasCount, x.tone == RingTone.Gold ? 10 : 13);
                for (int i = 0; i < n; i++) (AkariDraw.P[i], AkariDraw.Z[i]) = (x.was[n - 1 - i], 1f);
                Color body = AkariDraw.Body(x.tone);
                AkariDraw.Hard(s.front.under, AkariDraw.P, 0, n - 1, 0.002f, r * 0.2f, AkariDraw.Deep(x.tone).WithA(0f), body.WithA(0.75f * fast * x.on));
                AkariDraw.Soft(s.front.glow, AkariDraw.P, 0, n - 1, r * 0.1f, r * 1.1f, body.WithA(0f), body.WithA(0.45f * fast * x.on));
                // three lines cut into the air by its rim
                for (int line = -1; line <= 1; line++)
                {
                    Vector2 off = new Vector2(-to.y, to.x) * (line * r * 0.82f);
                    AkariDraw.Needle(s.front.light, at + off, at + off * 0.55f - to * Mathf.Min(0.9f, x.a * (line == 0 ? 0.06f : 0.016f)), 0.011f, AkariDraw.Lit(x.tone).WithA(0.8f * fast * x.on), 0.12f);
                }
            }
            s.Ring(p, s.front, s.front, 0.7f);
            AkariDress(s, p, s.front, s.front, x.t, x.seed, x.on);
            // the tenth is gold and crimson together
            if (x.c > 1.6f && x.tone == RingTone.Gold) AkariDraw.Torn(s.front, s.front, new RingPose(at, r * 1.04f, axis, 0f, RingTone.Crimson, 0f, x.on), r * 0.55f, x.t, x.seed, 0f);
            AkariDraw.DeckGlow(s.deck, new Vector2(at.x, AkariGround(x) + 0.02f), 0.65f, AkariDraw.Body(x.tone), 0.4f * x.on);
        };

        /// <summary>Pink's shape: the way it came, as a long curved ribbon that breaks up into petals.</summary>
        static void AkariPetalTail(AkariStage s, RingFx x, float r, float fast)
        {
            int n = x.wasCount;
            if (n < 3) return;
            for (int i = 0; i < n; i++)
            {
                // it swings out from the way the ring took, more the older it is
                float age = i / (float)(RingFx.Kept - 1);
                Vector2 d = x.was[Mathf.Max(0, i - 1)] - x.was[Mathf.Min(n - 1, i + 1)], side = d.sqrMagnitude > 1e-8f ? new Vector2(-d.y, d.x).normalized : Vector2.up;
                AkariDraw.P[i] = x.was[i] + side * (0.34f * Mathf.Sin(age * 6.4f - x.t * 9f + x.seed) * Mathf.Sqrt(age));
            }
            Color body = AkariDraw.Body(x.tone), lit = AkariDraw.Lit(x.tone);
            AkariDraw.Hard(s.front.under, AkariDraw.P, 0, n - 1, r * 0.3f + 0.026f, 0.012f, AkariWine_.WithA(x.on), AkariWine_.WithA(0.45f * x.on), 0.5f);
            AkariDraw.Hard(s.front.under, AkariDraw.P, 0, n - 1, r * 0.3f, 0.003f, body.WithA(x.on), PetalDeep.WithA(0.7f * x.on), 0.5f);
            AkariDraw.Hard(s.front.light, AkariDraw.P, 0, n * 2 / 3, r * 0.07f, 0.002f, lit.WithA(0.8f * x.on), lit.WithA(0f));
            for (int i = 1; i < n; i += 2)
            {
                float age = i / (float)(RingFx.Kept - 1), wing = i % 4 == 1 ? 1f : -1f;
                Vector2 d = x.was[Mathf.Max(0, i - 1)] - x.was[Mathf.Min(n - 1, i + 1)], side = d.sqrMagnitude > 1e-8f ? new Vector2(-d.y, d.x).normalized : Vector2.up;
                AkariDraw.Petal(s.front, AkariDraw.P[i] + side * (wing * r * (0.5f + 0.7f * age)), KMath.Ang(d) + wing * (24f + 50f * age), r * Mathf.Lerp(0.95f, 0.5f, age), x.t * 7f + i, PetalLit, PetalDeep, x.on * (0.35f + 0.65f * fast + 0.2f));
            }
        }

        /// <summary>It hangs: turns over once, a blossom of five petals opens round it and closes, and it goes back.</summary>
        static readonly AkariPainter PaintTurn = (s, x) =>
        {
            float u = x.U, open = Mathf.Sin(u * Mathf.PI);
            for (int i = 0; i < 5; i++)
            {
                float a = 72f * i + x.Side * 260f * u;
                AkariDraw.Petal(s.front, x.at + KMath.Dir(a) * (0.3f + 0.2f * open), a, 0.2f * open, 0.4f, PetalLit, PetalDeep);
            }
            AkariDraw.Circle(s.front, s.front, x.at, new Vector3(0.2f, 0.2f, 1f), Mathf.Lerp(0.28f, 0.72f, KMath.Apply(Ease.OutQuad, u)), 0.016f * (1f - u) + 0.002f, x.tone, 1f - u);
            // the way it will go
            for (int i = 0; i < 3; i++)
            {
                Vector2 tip = x.at + x.dir * (0.42f + 0.16f * i + 0.12f * u);
                AkariDraw.Needle(s.front.light, tip - x.dir * 0.1f + new Vector2(-x.dir.y, x.dir.x) * 0.07f, tip, 0.016f, AkariDraw.Lit(x.tone).WithA(open), 0.2f);
                AkariDraw.Needle(s.front.light, tip - x.dir * 0.1f - new Vector2(-x.dir.y, x.dir.x) * 0.07f, tip, 0.016f, AkariDraw.Lit(x.tone).WithA(open), 0.2f);
            }
        };

        static readonly AkariPainter PaintCatch = (s, x) =>
        {
            Vector2 hand = x.f != null ? s.Hands(x.f).Now(x.limb) : x.at, way = x.f != null ? s.Hands(x.f).Along(x.limb) : x.dir;
            // the ring itself is on her arm again in the drawing, or goes on round her
            AkariHome(s, hand, way, x.U, x.tone, 1f);
            AkariHome(s, hand - way * 0.12f, way, Mathf.Clamp01(x.U * 1.5f), x.tone, 0.7f);
        };

        /// <summary>Spent: it loses its light, drops turning over, and is gone before it would lie still.</summary>
        static readonly AkariPainter PaintEnd = (s, x) =>
        {
            float u = x.U, floor = AkariGround(x) + 0.1f;
            Vector2 at = x.from + new Vector2(x.dir.x * 0.5f * u, 0.12f * Mathf.Sin(u * 3.4f) - 1.15f * u * u);
            if (at.y < floor) at.y = floor + Mathf.Abs(Mathf.Sin((floor - at.y) * 9f)) * 0.06f;
            var p = new RingPose(at, AkariRingSize * x.c * (1f - 0.35f * u), new Vector3(Mathf.Sin(u * 7f), Mathf.Cos(u * 7f), 0.5f), 300f * u, x.tone, 0.7f * (1f - u), 1f - KMath.Apply(Ease.InCubic, u));
            s.Ring(p, s.front, s.front, 0.5f * (1f - u));
            Color body = AkariDraw.Body(x.tone);
            for (int i = 0; i < 5; i++)
            {
                Vector2 d = KMath.Dir(72f * i + 60f * x.seed), q = x.from + d * (0.2f + 0.45f * KMath.Apply(Ease.OutExpo, u)) + Vector2.down * (0.4f * u * u);
                if (x.tone == RingTone.Pink) AkariDraw.Petal(s.front, q, 72f * i + 200f * u, 0.12f * (1f - u), 6f * u + i, PetalLit, PetalDeep);
                else AkariDraw.Needle(s.front.under, q, q + d * (0.16f * (1f - u)), 0.016f * (1f - u), body, 0.3f);
            }
        };

        // ================================================================================================ strung together

        /// <summary>
        /// Rings strung like beads that follow her hand. While it winds up they go once round her body, a few frames late; as the blow opens they run out along it one after the other, swing a little too far, stand, and
        /// come home. The last of them carries the weight and a flash.
        /// </summary>
        static readonly AkariPainter PaintChain = (s, x) =>
        {
            // it swings from the angle it begins at to the one it ends in, as its blow does
            float ends = Mathf.Asin(Mathf.Clamp(x.dir.y, -1f, 1f)) * Mathf.Rad2Deg, angle = Mathf.Lerp(x.b, ends, KMath.Apply(Ease.OutQuad, Mathf.Clamp01(x.F / 5f)));
            Vector2 way_ = new(Mathf.Cos(angle * Mathf.Deg2Rad) * x.Side, Mathf.Sin(angle * Mathf.Deg2Rad)), hand = x.f != null ? s.Hands(x.f).Now(x.limb) : x.from, up = new(-way_.y, way_.x);
            if (up.y < 0f) up = -up;
            int n = x.n;
            float f = x.F, longest = 0f;
            // the lash comes from behind her head for a blow from above, from the floor for a low one
            float bow = (x.b > 20f ? 1f : -0.6f) * 0.55f;
            AkariDraw.P[0] = hand;
            AkariDraw.Z[0] = 1f;
            for (int i = 0; i < n; i++)
            {
                float share = (i + 1f) / n, k = AkariBeads.Lash(n - 1 - i, n, f + 2.5f, 5f, x.a, 8f), out_ = share * k;
                Vector2 goal = hand + way_ * (out_ * x.size.x) + up * (bow * Mathf.Sin(share * Mathf.PI) * (1.15f - k) + 0.09f * Mathf.Sin(share * 7f - x.t * 26f) * (1f - 0.55f * k));
                if (!x.begun && !x.heavy) x.beads[i].Put(hand - x.dir * (0.3f * share) + up * (bow * share));
                x.beads[i].Follow(goal, 1.2f + 0.25f * i, x.dt);
                AkariDraw.P[i + 1] = x.beads[i].at;
                AkariDraw.Z[i + 1] = 1f;
                longest = Mathf.Max(longest, k);
            }
            // when it is home the beads stay behind her hand, if the move goes on
            bool stays = s.Find(PaintString, x.f) != null;
            float there = x.on * (stays ? 1f : Mathf.Clamp01(1f - (x.U - 0.86f) / 0.14f));
            AkariDraw.Energy(s.front, null, n + 1, x.tone, 0.036f, there, s.time, x.seed, 0.7f);
            for (int i = 0; i < n; i++)
            {
                Vector2 at = x.beads[i].at, way = x.beads[i].way;
                float fast = Mathf.Clamp01(way.magnitude / 14f), last = i == n - 1 ? 1f : 0f;
                Vector2 along = i + 1 < n ? x.beads[i + 1].at - at : at - (n > 1 ? x.beads[i - 1].at : hand);
                along = along.sqrMagnitude > 1e-6f ? along.normalized : x.dir;
                var p = new RingPose(at, AkariRingSize * x.c * (0.82f + 0.2f * last), AkariAlong(along, 0.6f + 0.3f * Mathf.Sin(x.t * 14f + i)), (x.t * 700f + i * 50f) * x.Side, x.tone, 0.5f + 0.6f * fast, there);
                AkariDraw.Wake(s.front, at, at - way * 0.03f, p.r * 0.7f, AkariDraw.Body(x.tone), fast * there);
                s.Ring(p, s.front, s.front, 0.75f + 0.25f * last);
                if (last > 0f) AkariDress(s, p, s.front, s.front, x.t, x.seed, there);
            }
            Vector2 tip = x.beads[n - 1].at;
            float peak = 1f - Mathf.Abs(f - 6f) / 4f;
            if (peak > 0f)
            {
                AkariDraw.Glint(s.front, tip + way_ * 0.1f, 0.75f * peak, KMath.Ang(way_), x.tone, x.on);
                AkariDraw.Core(s.front, tip, 0.16f * peak, AkariDraw.Body(x.tone), peak);
            }
            Vector2 floor = new((hand.x + tip.x) * 0.5f, AkariGround(x) + 0.02f);
            AkariDraw.DeckGlow(s.deck, floor, 0.4f + Mathf.Abs(tip.x - hand.x) * 0.5f, AkariDraw.Body(x.tone), 0.55f * longest * there, 0.09f);
        };

        /// <summary>
        /// Between two lashes the rings stay with her: beads on a string that is some frames behind her hand. They swing once round the whole of her, behind her back and before her again, and are at her fist
        /// when the next blow opens. That circle is what tells him how long he has.
        /// </summary>
        static readonly AkariPainter PaintString = (s, x) =>
        {
            var chain = s.Find(PaintChain, x.f);
            int n = x.n;
            if (chain != null && chain.begun && chain.U < 0.97f)
            {
                for (int i = 0; i < n; i++) x.beads[i] = chain.beads[Mathf.Min(i, chain.n - 1)];
                x.a = -1f;
                return;
            }
            var next = AkariBody.Next(x.f);
            if (next != null && AkariBody.Strikes(next, out var limb, out _)) x.limb = limb;
            float now = x.f.MoveTime, side = AkariBody.Facing(x.f);
            if (x.a < 0f || !x.begun) (x.a, x.b) = (now, next != null ? next.from : now + 14f);
            float u = Mathf.Clamp01((now - x.a) / Mathf.Max(1f, x.b - x.a)), left = next != null ? 1f : 1f - u;
            Vector2 hand = s.Hands(x.f).Now(x.limb), middle = Vector2.Lerp(AkariBody.Chest(x.f), AkariBody.Hips(x.f), 0.35f);
            float tilt = side * (next != null && next.level == HitLevel.Low ? 9f : -16f), open = Mathf.Sin(Mathf.Clamp01(u * 1.08f) * Mathf.PI);
            AkariDraw.P[0] = hand;
            AkariDraw.Z[0] = 1f;
            for (int i = 0; i < n; i++)
            {
                // the string is drawn out as it comes round, and is short again at her fist
                float deg = (side > 0f ? 0f : 180f) - side * (360f * KMath.Smooth01(u) - (24f + 10f * open) * (i + 1f));
                Vector3 round = AkariBeads.Round(middle, deg, 1.12f, tilt, 0.34f);
                Vector2 goal = Vector2.Lerp(hand - s.Hands(x.f).Along(x.limb) * (0.13f * (i + 1f)), round, Mathf.Clamp01(open * 1.6f));
                if (!x.begun && !x.spare) x.beads[i].Put(goal);
                x.beads[i].Follow(goal, AkariBeads.Lag(i, n) * 0.6f, x.dt);
                AkariDraw.P[i + 1] = x.beads[i].at;
                AkariDraw.Z[i + 1] = open > 0.35f ? round.z : 1f;
            }
            float there = x.on * left;
            if (there <= 0.01f) { x.life = 0f; return; }
            for (int i = 0; i < n; i++)
            {
                Vector2 at = AkariDraw.P[i + 1], to = at - AkariDraw.P[i];
                var layer = AkariDraw.Z[i + 1] < 0f ? s.behind : s.front;
                to = to.sqrMagnitude > 1e-6f ? to.normalized : x.dir;
                s.Ring(new RingPose(at, AkariRingSize * (0.8f + 0.05f * i), AkariAlong(to, 0.7f + 0.25f * Mathf.Sin(x.t * 9f + i)), x.t * 420f * side + 50f * i, x.tone, 0.45f + 0.5f * u, there), layer, layer, 0.6f);
            }
            AkariDraw.Energy(s.behind, s.front, n + 1, x.tone, 0.028f, there, s.time, x.seed, 0.7f);
        };

        /// <summary>Her aura asks for them on the frame a move takes them from it.</summary>
        internal void AkariStrung(Fighter f, int rings, float seconds)
        {
            var s = AkariStage.Of(this);
            if (s.Find(PaintString, f) != null) return;
            var x = s.Add(PaintString, f, AkariBody.Chest(f), seconds, AkariHold.Move);
            (x.n, x.tone, x.a) = (Mathf.Clamp(rings, 1, 5), RingTone.Gold, -1f);
        }

        /// <summary>Five rings closed edge to edge into a wheel. It rolls with the way it makes, and where it grinds on the spot it throws light off the deck.</summary>
        static readonly AkariPainter PaintSaw = (s, x) =>
        {
            float floor = AkariGround(x), size = x.size.y > 0.2f ? Mathf.Clamp(x.size.y * 0.5f, 0.3f, 0.6f) : 0.42f;
            Vector2 at = new(x.at.x, floor + size);
            float move = x.begun ? at.x - x.from.x : 0f;
            x.from = at;
            float speed = x.dt > 0f ? move / x.dt : x.a;
            x.a = Mathf.Lerp(x.a, speed, 0.4f);
            bool grinds = Mathf.Abs(x.a) < 1.5f;
            x.b -= x.dt * (grinds ? 1500f * x.Side : x.a / size * Mathf.Rad2Deg * 1.4f);
            float there = KMath.Apply(Ease.OutBack, Mathf.Clamp01(x.F / 6f)) * x.on, small = size * 0.46f;
            // torn air where it has been
            if (!grinds)
                for (int i = 0; i < 3; i++)
                {
                    float y = floor + size * (0.25f + 0.75f * i);
                    AkariDraw.Needle(s.front.light, new Vector2(at.x, y), new Vector2(at.x - x.a * 0.11f, y - 0.03f), 0.018f, AkariDraw.Lit(x.tone).WithA(0.7f * there), 0.1f);
                }
            AkariDraw.Disc(s.front.under, at, size * 1.1f * there, size * 1.1f * there, AkariWine_.WithA(0.8f * there), AkariWine_.WithA(0.92f * there));
            AkariDraw.Core(s.front, at, size * 0.36f * there, AkariDraw.Body(x.tone), 0.5f * there);
            for (int i = 0; i < 5; i++)
            {
                Vector2 d = KMath.Dir(x.b + 72f * i);
                var p = new RingPose(at + d * ((size - small) * there), small, new Vector3(d.x * 0.34f, d.y * 0.34f, 1f), x.b * 2f + 72f * i, x.tone, 1.1f, there) { band = 0.55f };
                s.Ring(p, s.front, s.front, 0.3f);
            }
            // the rim of light that cuts, with teeth that lean the way it turns
            float r = size * (1.04f + 0.03f * Mathf.Sin(x.t * 60f)) * there;
            AkariDraw.Circle(s.front, s.front, at, Vector3.forward, r, 0.016f, x.tone, there);
            float turn = x.a > 0f || grinds && x.Side > 0f ? -1f : 1f;
            for (int i = 0; i < 10; i++)
            {
                float a = x.b * 1.0f + 36f * i;
                Vector2 d = KMath.Dir(a), way = KMath.Dir(a + 90f * turn);
                AkariDraw.Needle(s.front.under, at + d * r - way * 0.05f, at + d * (r + 0.14f) + way * 0.17f, 0.055f, AkariWine_.WithA(there), 0.1f);
                AkariDraw.Needle(s.front.under, at + d * r - way * 0.02f, at + d * (r + 0.11f) + way * 0.13f, 0.03f, AkariDraw.Body(x.tone).WithA(there), 0.1f);
                AkariDraw.Needle(s.front.light, at + d * r, at + d * (r + 0.09f) + way * 0.11f, 0.014f, AkariDraw.Lit(x.tone).WithA(there), 0.1f);
            }
            for (int i = 0; i < (grinds ? 8 : 4); i++)
            {
                float q = Mathf.Repeat(x.t * 4.5f + i * 0.37f, 1f), back = grinds ? (i % 2 == 0 ? 1f : -1f) : -Mathf.Sign(x.a);
                Vector2 d = KMath.Dir(90f - back * (38f + 34f * AkariDraw.Hash(i, x.seed))), p = new Vector2(at.x, floor + 0.03f) + d * (0.75f * q) + Vector2.down * (0.5f * q * q);
                AkariDraw.Needle(s.front.light, p, p + d * (0.17f * (1f - q)), 0.014f * (1f - q), AkariDraw.Lit(x.tone).WithA(there), 0.7f);
            }
            AkariDraw.DeckGlow(s.deck, new Vector2(at.x, floor + 0.02f), grinds ? 1.2f : 0.85f, AkariDraw.Body(x.tone), (grinds ? 0.8f : 0.5f) * there);
            if (grinds) AkariDraw.DeckRing(s.deck, new Vector2(at.x, floor + 0.02f), 0.35f + 0.5f * Mathf.Repeat(x.t * 4f, 1f), 0.05f * (1f - Mathf.Repeat(x.t * 4f, 1f)), AkariDraw.Body(x.tone), there * (1f - Mathf.Repeat(x.t * 4f, 1f)));
        };

        /// <summary>A wave of rings along the deck: they stand up out of it one after the other, the first the highest, torn and black inside, and sink again behind.</summary>
        static readonly AkariPainter PaintWave = (s, x) =>
        {
            float floor = AkariGround(x) + 0.02f, high = x.size.y > 0.2f ? x.size.y : 0.7f, there = Mathf.Clamp01(x.F / 5f) * x.on;
            if (!x.begun) x.b = x.at.x;
            float gone = Mathf.Abs(x.at.x - x.b);
            Color body = AkariDraw.Body(x.tone), lit = AkariDraw.Lit(x.tone);
            float back = Mathf.Min(gone, 2.2f);
            // the cut it leaves in the deck
            for (int i = 0; i < 8; i++) AkariDraw.P[i] = new Vector2(x.at.x - x.Side * back * (i / 7f), floor + 0.012f * Mathf.Sin(i * 2.1f + x.t * 20f));
            AkariDraw.Hard(s.deck.under, AkariDraw.P, 0, 7, 0.06f, 0.01f, AkariDraw.Ink.WithA(0.8f * there), AkariDraw.Ink.WithA(0f));
            AkariDraw.Hard(s.deck.light, AkariDraw.P, 0, 7, 0.028f, 0.004f, lit.WithA(there), body.WithA(0f));
            AkariDraw.Soft(s.deck.glow, AkariDraw.P, 0, 7, 0.24f, 0.1f, body.WithA(0.7f * there), body.WithA(0f));
            for (int i = 4; i >= 0; i--)
            {
                float behind = i * 0.38f;
                if (behind > gone + 0.2f) continue;
                float rise = Mathf.Sin(Mathf.Clamp01(1f - i / 5f) * Mathf.PI * 0.5f) * (0.93f + 0.07f * Mathf.Sin(x.t * 34f + i * 2f)), r = high * 0.56f * rise;
                Vector2 at = new(x.at.x - x.Side * behind, floor + r * 0.72f);
                var p = new RingPose(at, r, new Vector3(x.Side, 0.12f, 0.62f), x.t * 500f * x.Side + i * 30f, x.tone, i == 0 ? 1.7f : 1.1f, there * (1f - 0.12f * i));
                AkariDraw.Torn(s.front, s.front, p, high * (i == 0 ? 0.5f : 0.26f) * rise, s.time + i * 0.03f, x.seed + i, i == 0 ? 0.96f : 0.8f);
                s.Ring(p, s.front, s.front, i == 0 ? 0.9f : 0.4f);
            }
            // blades of light thrown up ahead of it
            for (int i = 0; i < 5; i++)
            {
                float a = 90f - x.Side * (26f + 12f * i), tall = high * (0.8f - 0.12f * i) * (0.75f + 0.25f * AkariDraw.Hash(i, Mathf.Floor(x.t * 18f)));
                Vector2 foot = new(x.at.x + x.Side * (0.1f + 0.07f * i), floor);
                AkariDraw.Needle(s.front.under, foot, foot + KMath.Dir(a) * tall, 0.06f, body.WithA(there), 0.16f);
                AkariDraw.Needle(s.front.light, foot, foot + KMath.Dir(a) * (tall * 0.8f), 0.022f, lit.WithA(there), 0.16f);
            }
        };

        // ================================================================================================ what waits

        /// <summary>It hangs by itself and breathes. A thin second ring shrinks onto it at an even pace, so that one can count: it knocks at each third of the way, and when the two meet, it strikes.</summary>
        static readonly AkariPainter PaintPlant = (s, x) =>
        {
            float u = x.U, born = KMath.Apply(Ease.OutBack, Mathf.Clamp01(x.F / 7f)), r = AkariRingSize * 1.05f * x.c * born;
            Vector2 at = x.at + new Vector2(0f, 0.035f * Mathf.Sin(x.t * 7f + x.seed)) - x.dir * (0.13f * KMath.Apply(Ease.InQuad, Mathf.Clamp01((u - 0.72f) / 0.28f)));
            float knock = Mathf.Max(0f, 1f - Mathf.Repeat(u * 3f, 1f) * 4f) * (u > 0.3f ? 1f : 0f), tremble = u > 0.8f ? 0.014f * Mathf.Sin(x.t * 130f) : 0f;
            at.x += tremble;
            var p = new RingPose(at, r, AkariAlong(KMath.Rot(x.dir, 14f * Mathf.Sin(x.t * 3f + x.seed)), 1.15f), x.t * (160f + 900f * u * u), x.tone, 0.45f + 1.1f * u * u + 0.5f * knock, x.on);
            s.Ring(p, s.front, s.front, 0.5f + 0.4f * u);
            float open = Mathf.Lerp(3f, 1.06f, u);
            AkariDraw.Lock(s.front, s.front, p, open, 0.75f + 0.25f * u, 0.013f + 0.008f * knock + 0.006f * u);
            // where it will go
            Vector2 side = new(-x.dir.y, x.dir.x);
            for (int i = 0; i < 2; i++)
            {
                Vector2 tip = at + x.dir * (r + 0.24f + 0.13f * i);
                AkariDraw.Needle(s.front.light, tip - x.dir * 0.09f + side * 0.08f, tip, 0.014f, AkariDraw.Lit(x.tone).WithA(0.75f * born * x.on), 0.15f);
                AkariDraw.Needle(s.front.light, tip - x.dir * 0.09f - side * 0.08f, tip, 0.014f, AkariDraw.Lit(x.tone).WithA(0.75f * born * x.on), 0.15f);
            }
            AkariDraw.DeckGlow(s.deck, new Vector2(at.x, AkariGround(x) + 0.02f), 0.55f, AkariDraw.Body(x.tone), (0.3f + 0.4f * u) * x.on);
        };

        /// <summary>The lock has closed: a flash round the ring, and a thrust of light the way it strikes.</summary>
        static readonly AkariPainter PaintRelease = (s, x) =>
        {
            float u = Mathf.Clamp01(x.F / 13f), go = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u * 1.6f)), tail = KMath.Apply(Ease.InQuad, u), far = x.size.x;
            Color body = AkariDraw.Body(x.tone), lit = AkariDraw.Lit(x.tone);
            Vector2 a = x.from + x.dir * (far * tail), b = x.from + x.dir * (far * go);
            AkariDraw.Needle(s.front.under, a, b, 0.13f * (1f - u) + 0.012f, AkariDraw.Ink.WithA(0.7f), 0.7f);
            AkariDraw.Needle(s.front.under, a, b, 0.11f * (1f - u), body, 0.7f);
            AkariDraw.Needle(s.front.light, a, b, 0.05f * (1f - u), lit, 0.7f);
            AkariDraw.Circle(s.front, s.front, x.from, AkariAlong(x.dir, 0.7f), Mathf.Lerp(0.26f, 0.62f, go), 0.022f * (1f - u) + 0.001f, x.tone, 1f - u);
            AkariDraw.Core(s.front, x.from, 0.2f * (1f - Mathf.Clamp01(u * 2.4f)), body, 1f - Mathf.Clamp01(u * 2.4f));
            if (x.follow != null)
            {
                // the ring itself is on its way to him
                Vector2 now = x.at;
                AkariDraw.Wake(s.front, now, x.from, 0.17f, body, x.on * (1f - u));
                var flies = new RingPose(now, AkariRingSize * 1.05f * x.c, AkariAlong(x.dir, 0.6f), x.t * 1100f, x.tone, 1.3f, x.on);
                s.Ring(flies, s.front, s.front, 0.9f);
                AkariDress(s, flies, s.front, s.front, x.t, x.seed, x.on);
                return;
            }
            var p = new RingPose(b, AkariRingSize * x.c, AkariAlong(x.dir, 0.65f), u * 900f, x.tone, 1.6f * (1f - u), 1f - KMath.Apply(Ease.InCubic, u));
            s.Ring(p, s.front, s.front, 0.9f * (1f - u));
        };

        /// <summary>A shock ring at a palm, a heel or a fist: it opens at once to its full width in the way of the blow, a second one after it, and thins out.</summary>
        static readonly AkariPainter PaintBurst = (s, x) =>
        {
            float u = x.U, f = x.F;
            bool red = x.tone == RingTone.Crimson;
            for (int k = 2; k >= 0; k--)
            {
                float q = Mathf.Clamp01((f - 2.2f * k) / (x.life * 60f - 5f)), open = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(q * 1.25f));
                if (q <= 0f) continue;
                float r = x.size.x * 0.5f * open * (1f - 0.24f * k);
                var p = new RingPose(x.from + x.dir * (x.size.x * (0.16f + 0.3f * k) * open), r, AkariAlong(x.dir, 0.42f), 200f * q, x.tone, 1.9f * (1f - q), 1f - KMath.Apply(Ease.InCubic, q)) { band = Mathf.Lerp(0.6f, 0.1f, open) };
                if (red) AkariDraw.Torn(s.front, s.front, p, x.size.x * (0.26f - 0.05f * k) * (1f - 0.6f * q), s.time, x.seed + k, k == 0 ? 0.8f * (1f - q) : 0f);
                s.Shock(p, s.front, s.front, 0.9f * (1f - q));
            }
            float flash = Mathf.Clamp01(1f - f / 5f);
            AkariDraw.Core(s.front, x.from, x.size.x * 0.24f * flash, AkariDraw.Body(x.tone), flash);
            for (int i = 0; i < 8; i++)
            {
                float a = KMath.Ang(x.dir) + (i - 3.5f) * 15f + 8f * AkariDraw.Hash(i, x.seed), go = KMath.Apply(Ease.OutExpo, u), len = x.size.x * 0.5f * (1f - u) * (0.6f + 0.6f * AkariDraw.Hash(i + 5, x.seed));
                Vector2 d = KMath.Dir(a), p = x.from + d * (x.size.x * 0.62f * go);
                AkariDraw.Needle(s.front.under, p - d * len, p, 0.026f * (1f - u), AkariDraw.Body(x.tone), 0.85f);
                AkariDraw.Needle(s.front.light, p - d * (len * 0.7f), p, 0.012f * (1f - u), AkariDraw.Lit(x.tone), 0.85f);
            }
            Vector2 floor = new(x.from.x, AkariGround(x) + 0.02f);
            AkariDraw.DeckRing(s.deck, floor, x.size.x * 0.7f * KMath.Apply(Ease.OutExpo, u), 0.09f * (1f - u), AkariDraw.Body(x.tone), 0.8f * (1f - u));
            AkariDraw.DeckGlow(s.deck, floor, x.size.x * 0.9f, AkariDraw.Body(x.tone), 0.6f * (1f - u));
        };

        // ================================================================================================ under a boot and on the deck

        /// <summary>A ring lies flat in the air under her boot, gives way, throws her on and goes home.</summary>
        static readonly AkariPainter PaintStep = (s, x) =>
        {
            float f = x.F, u = x.U, dip = f < 9f ? -0.1f * Mathf.Sin(f / 9f * Mathf.PI * 1.35f) : 0f, there = KMath.Apply(Ease.OutBack, Mathf.Clamp01((f + 3f) / 5f)) * (1f - KMath.Apply(Ease.InCubic, Mathf.Clamp01((u - 0.55f) / 0.45f)));
            Vector2 at = x.from + new Vector2(0f, dip - 0.05f);
            var p = new RingPose(at, 0.33f * x.c, new Vector3(0.14f * x.Side, 1f, 0.42f), f * 26f, x.tone, 1.4f * (1f - u), there) { band = 0.3f };
            s.Ring(p, s.about, s.front, 0.8f);
            float go = KMath.Apply(Ease.OutExpo, u);
            AkariDraw.Circle(s.about, s.front, at, new Vector3(0f, 1f, 0.4f), Mathf.Lerp(0.3f, 0.85f, go), 0.018f * (1f - u) + 0.001f, x.tone, 1f - u);
            AkariDraw.Core(s.front, at, 0.16f * Mathf.Clamp01(1f - f / 5f), AkariDraw.Body(x.tone), Mathf.Clamp01(1f - f / 5f));
            for (int i = 0; i < 6; i++)
            {
                Vector2 d = KMath.Dir(200f + 28f * i), q = at + d * (0.2f + 0.5f * go);
                AkariDraw.Needle(s.front.light, q, q + d * (0.2f * (1f - u)), 0.013f * (1f - u), AkariDraw.Lit(x.tone), 0.2f);
            }
        };

        /// <summary>A place on the deck that will be struck: its rim runs inward until it is full. Crimson's is toothed. It is exactly as wide as what it warns of.</summary>
        static readonly AkariPainter PaintMark = (s, x) =>
        {
            float u = x.U, rx = x.size.x * 0.5f, there = Mathf.Clamp01(x.F / 5f) * x.on, beat = 0.5f + 0.5f * Mathf.Sin(x.t * Mathf.Lerp(12f, 40f, u * u));
            Vector2 at = new(x.at.x, AkariGround(x) + 0.02f);
            Color body = AkariDraw.Body(x.tone), lit = AkariDraw.Lit(x.tone);
            AkariDraw.Disc(s.deck.under, at, rx, rx * 0.17f, AkariDraw.Ink.WithA(0.5f * there), AkariDraw.Deep(x.tone).WithA(0.6f * there));
            AkariDraw.Disc(s.deck.under, at, rx * u, rx * 0.17f * u, body.WithA(0.2f * there), body.WithA((0.35f + 0.3f * beat) * there));
            AkariDraw.DeckRing(s.deck, at, rx, 0.045f + 0.02f * beat * u, body, there);
            AkariDraw.DeckRing(s.deck, at, rx * Mathf.Max(0.05f, u), 0.022f, lit, 0.8f * there, ink: 0f);
            for (int i = 0; i < 16; i++)
            {
                float a = Mathf.PI * 2f * (i + 0.5f) / 16f + x.t * 0.6f;
                Vector2 d = new(Mathf.Cos(a), Mathf.Sin(a) * 0.17f), foot = at + d * rx, tip = at + d * (rx * (x.tone == RingTone.Crimson ? 0.76f : 0.88f)), wide = new Vector2(-Mathf.Sin(a), Mathf.Cos(a) * 0.17f) * (rx * 0.09f);
                s.deck.under.AddTriangle(foot - wide, foot + wide, tip, body.WithA(there), body.WithA(there), lit.WithA(there));
            }
            // it is seen past somebody's legs too: light stands up from its two ends
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 foot = at + new Vector2(side * rx, 0f);
                AkariDraw.Needle(s.front.under, foot, foot + Vector2.up * (0.3f + 0.25f * u), 0.024f, body.WithA(there), 0.1f);
                AkariDraw.Needle(s.front.light, foot, foot + Vector2.up * (0.24f + 0.22f * u), 0.011f, lit.WithA(there), 0.1f);
            }
        };

        /// <summary>Safe ground, the one thing of hers that is calm: a floor of ivory light with an even edge, a low wall of it, and petals that fall slowly.</summary>
        static readonly AkariPainter PaintFloor = (s, x) =>
        {
            float u = x.U, left = x.life - x.t, there = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(x.F / 14f)) * Mathf.Clamp01(left / 0.2f) * x.on, rx = x.size.x * 0.5f * Mathf.Lerp(0.5f, 1f, there);
            Vector2 at = new(x.at.x, AkariGround(x) + 0.02f);
            Color ivory = AkariRings.Body(RingTone.Ivory), warm = KMath.Mul(ivory, 0.86f);
            AkariDraw.Disc(s.deck.under, at, rx, rx * 0.19f, ivory.WithA(0.95f * there), warm.WithA(0.8f * there));
            AkariDraw.DeckRing(s.deck, at, rx, 0.05f, ivory, there, 0.19f, 0.8f);
            AkariDraw.DeckRing(s.deck, at, rx * 0.72f, 0.018f, ivory, 0.5f * there, 0.19f, 0f);
            AkariDraw.DeckGlow(s.deck, at, rx * 1.35f, ivory, 0.35f * there, 0.24f);
            // the wall: light that stands on the edge, brighter where the edge turns away from us
            float tall = 1.5f * there;
            for (int half = 0; half < 2; half++)
            {
                var rib = (half == 0 ? s.behind : s.front).glow;
                rib.Break();
                for (int i = 0; i <= 14; i++)
                {
                    float a = Mathf.PI * i / 14f, c = Mathf.Cos(a), y = Mathf.Sin(a) * rx * 0.19f * (half == 0 ? 1f : -1f), edge = 0.1f + 0.5f * c * c;
                    Vector2 foot = at + new Vector2(c * rx, y);
                    rib.Add(foot + Vector2.up * (tall * (0.8f + 0.12f * Mathf.Sin(i * 1.7f + x.t * 2f))), foot, ivory.WithA(0f), ivory.WithA(edge * 0.62f * there));
                }
                rib.Break();
            }
            for (int side = -1; side <= 1; side += 2)
                AkariDraw.Needle(s.front.under, at + new Vector2(side * rx, -0.01f), at + new Vector2(side * rx, tall * 0.8f), 0.014f, ivory.WithA(0.7f * there), 0.05f);
            for (int i = 0; i < 6; i++)
            {
                float q = Mathf.Repeat(x.t * 0.38f + i * 0.171f + x.seed, 1f), px = (AkariDraw.Hash(i, x.seed) * 1.7f - 0.85f) * rx;
                Vector2 p = at + new Vector2(px + 0.09f * Mathf.Sin(q * 7f + i), Mathf.Lerp(1.35f, 0.03f, q));
                AkariDraw.Petal(i % 2 == 0 ? s.front : s.behind, p, 40f * Mathf.Sin(q * 5f + i) - 60f, 0.1f, q * 7f + i, ivory, AkariSand, there * Mathf.Min(1f, Mathf.Min(q, 1f - q) * 8f), 0.1f);
            }
        };
    }
}
