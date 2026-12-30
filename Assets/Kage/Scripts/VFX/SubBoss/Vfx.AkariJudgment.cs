using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Akari's two changes and Tenfold Judgment (docs/act2-sprite-moves/akari.md, "The shifts, and Tenfold Judgment"). The arch itself, which goes up and becomes the ten, is her aura's (<see cref="AkariAura"/>);
    /// a ring that has been called rides its projectile (<see cref="RingCue.Flight"/>). Here is what is about them: the dark over the court, the lock that closes on the next, the bell.
    /// </summary>
    public partial class Vfx
    {
        void AkariJudgmentPiece(AkariStage s, string id, Vector2 at, in CueArgs a)
        {
            var f = a.owner;
            var args = a;
            var tone = a.tint is { } tint ? AkariToned(tint) : RingTone.Gold;
            RingFx Put(AkariPainter painter, float seconds, RingTone of, AkariHold hold = AkariHold.None)
            {
                var x = Toned(s.Add(painter, f, at, seconds, hold), of, args, args.scale > 0f ? args.scale : 1f);
                x.id = id;
                return x;
            }
            float seconds = a.seconds > 0f ? a.seconds : 0.5f;
            switch (id)
            {
                case AkariRings.OrbitRise: Put(PaintLoosen, seconds, RingTone.Pink, AkariHold.Move); return;
                case AkariRings.MaskDim:
                    Put(PaintDark, 20f, RingTone.Crimson).a = 0.8f;
                    // until they have left her: then her hand goes to her face, and nothing may shine there
                    Put(PaintLoosen, seconds * 34f / 72f, RingTone.Crimson, AkariHold.Move);
                    return;
                case AkariRings.MaskOn: Put(PaintMask, seconds + 4f / 60f, RingTone.Crimson, AkariHold.Move); return;
                case AkariRings.OrbitWave:
                case AkariRings.MaskWave:
                case AkariRings.JudgmentWave: Put(PaintPush, 34f / 60f, RingTone.Crimson).n = id == AkariRings.OrbitWave ? 1 : 2; return;

                case AkariRings.JudgmentRise:
                    Put(PaintDark, 20f, RingTone.Crimson).a = 0.95f;
                    Put(PaintRise, 34f / 60f, RingTone.Gold);
                    return;
                case AkariRings.JudgmentHalo:
                    if (s.Find(PaintDark, f) == null) Put(PaintDark, 20f, RingTone.Crimson).a = 0.95f;
                    Put(PaintCrown, seconds, RingTone.Gold, AkariHold.Move); return;
                case AkariRings.BeatMark: Put(PaintCalled, seconds, tone, AkariHold.Follow).c = Ringed(a.size.x); return;
                case AkariRings.BeatStrike: Put(PaintBeat, 22f / 60f, tone).real = true; return;
                case AkariRings.LastGather: Put(PaintGathers, seconds, RingTone.Gold, AkariHold.Move); return;
                case AkariRings.LastBell: Put(PaintBell, 66f / 60f, RingTone.Gold).real = true; return;
                case AkariRings.Shatter:
                    // the bell of the tenth goes on; what is left of the beats before it does not
                    s.End(PaintBeat, f);
                    s.End(PaintCalled, f);
                    Put(PaintShatter, 66f / 60f, RingTone.Gold); return;
                case AkariRings.Spent: Put(PaintSpent, Mathf.Max(0.8f, seconds), RingTone.Gold); return;
            }
        }

        /// <summary>The tone a colour stands for.</summary>
        static RingTone AkariToned(Color c)
        {
            int best = 0;
            float least = float.MaxValue;
            for (int i = 0; i < 5; i++)
            {
                Color k = AkariRings.Body((RingTone)i) - c;
                float d = k.r * k.r + k.g * k.g + k.b * k.b;
                if (d < least) (least, best) = (d, i);
            }
            return (RingTone)best;
        }

        static readonly Color Dread = KMath.Hex("#12030C"), Rose = KMath.Hex("#FF4C78"), RoseLit = KMath.Hex("#FFC0CE"), Bone = KMath.Hex("#FFEFDC"), AkariPetal = KMath.Hex("#FF9DB6");

        /// <summary>The court goes dark but for the two who fight, for as long as the change or the Judgment lasts.</summary>
        static readonly AkariPainter PaintDark = (s, x) =>
        {
            var aura = AkariAura.Of(x.f);
            bool stays = x.f != null && (x.id == AkariRings.MaskDim ? AkariBody.Playing(x.f, x.move) && x.f.MoveTime < 84f : AkariBody.Playing(x.f, x.move) || aura != null && aura.InRequiem);
            x.b = Mathf.MoveTowards(x.b, stays ? 1f : 0f, x.dt / (stays ? 0.32f : 0.45f));
            if (!stays && x.b <= 0f && x.t > 0.2f) { x.life = 0f; return; }
            var foe = x.f != null ? x.f.opponent : null;
            Vector2 c = AkariBody.Chest(x.f);
            if (foe != null) c = Vector2.Lerp(c, foe.Pos + Vector2.up * 1.2f, 0.5f);
            float dark = x.a * KMath.Smooth01(x.b);
            // half of it lies everywhere, the rest leaves them a pool of light
            s.dread.Add(new Vector2(c.x - 60f, c.y + 40f), new Vector2(c.x - 60f, c.y - 40f), Dread.WithA(dark * 0.6f), Dread.WithA(dark * 0.6f));
            s.dread.Add(new Vector2(c.x + 60f, c.y + 40f), new Vector2(c.x + 60f, c.y - 40f), Dread.WithA(dark * 0.6f), Dread.WithA(dark * 0.6f));
            AkariInk.Veil(s.dread, c, 1.15f, Dread.WithA(dark * 0.8f));
        };

        /// <summary>Her rings are about to leave her: circles close on both her wrists, faster and faster, and petals are drawn up round her.</summary>
        static readonly AkariPainter PaintLoosen = (s, x) =>
        {
            float u = x.U;
            var hands = x.f != null ? s.Hands(x.f) : null;
            if (hands == null) return;
            float run = u * u * 9f + u * 3f;
            for (int k = 0; k < 2; k++)
            {
                var limb = k == 0 ? AkariLimb.FrontFist : AkariLimb.RearFist;
                Vector2 at = hands.Now(limb) - hands.Along(limb) * 0.18f, along = hands.Along(limb);
                float q = Mathf.Repeat(run + 0.5f * k, 1f);
                AkariDraw.Circle(s.about, s.front, at, AkariAlong(along, 0.6f), Mathf.Lerp(0.62f, 0.15f, KMath.Apply(Ease.InQuad, q)), 0.008f + 0.014f * q, x.tone, q * x.on);
                AkariDraw.Core(s.front, at, 0.13f * u * u, Rose, u * x.on * 0.8f);
                if (u > 0.5f) AkariDraw.Bolt(s.behind, at, at + KMath.Dir(AkariDraw.Hash(k, Mathf.Floor(x.t * 18f)) * 360f) * (0.55f * u), 0.009f, 0.09f, Rose, Color.white, (u - 0.4f) * x.on, x.t, k, 18f, 1);
            }
            Vector2 feet = AkariBody.Deck(x.f);
            for (int i = 0; i < 12; i++)
            {
                float q = Mathf.Repeat(x.t * 0.9f + i / 12f, 1f), deg = 30f * i + x.t * 260f;
                Vector3 p = AkariBeads.Round(feet + Vector2.up * (2.5f * q), deg, Mathf.Lerp(1.4f, 0.55f, q), 0f, 0.22f);
                AkariDraw.Petal(p.z < 0f ? s.behind : s.front, p, deg + 90f, 0.14f, x.t * 8f + i, PetalLit, x.tone == RingTone.Crimson ? AkariWine : PetalDeep, Mathf.Sin(q * Mathf.PI) * Mathf.Clamp01(u * 4f) * x.on);
            }
        };

        /// <summary>A hand has passed over her face and the mask is there: light stands up behind her head in two great horns, and the slits of its eyes burn. Nothing lies on the mask itself.</summary>
        static readonly AkariPainter PaintMask = (s, x) =>
        {
            Vector2 eyes = x.f != null ? AkariBody.Eyes(x.f) : x.at;
            float side = x.f != null ? AkariBody.Facing(x.f) : x.Side, f = x.F, grow = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(f / 9f)), go = KMath.Apply(Ease.InQuad, Mathf.Clamp01((x.U - 0.45f) / 0.55f)), there = (1f - go) * x.on, flash = Mathf.Clamp01(1f - f / 5f);
            Vector2 brow = eyes + new Vector2(-side * 0.02f, 0.13f);
            for (int horn = 0; horn < 2; horn++)
            {
                const int N = 12;
                float back = horn == 0 ? 0.1f : -0.26f, tall = horn == 0 ? 1.05f : 0.92f;
                int n = Mathf.Max(2, Mathf.CeilToInt(N * grow));
                for (int i = 0; i <= n; i++)
                {
                    float q = i / (float)N;
                    AkariDraw.P[i] = brow + new Vector2(side * (back + 0.24f * Mathf.Sin(q * 2.5f) * (horn == 0 ? 1f : -0.75f)), tall * q);
                }
                AkariDraw.Hard(s.behind.under, AkariDraw.P, 0, n, 0.085f, 0.004f, AkariDraw.Ink.WithA(there), AkariDraw.Ink.WithA(there));
                AkariDraw.Hard(s.behind.under, AkariDraw.P, 0, n, 0.066f, 0.002f, Rose.WithA(there), Bone.WithA(there));
                AkariDraw.Hard(s.behind.light, AkariDraw.P, 0, n, 0.026f, 0.002f, Bone.WithA(there), Color.white.WithA(there));
                AkariDraw.Soft(s.behind.glow, AkariDraw.P, 0, n, 0.3f, 0.12f, Rose.WithA(0.7f * there), Rose.WithA(0.4f * there));
            }
            for (int eye = 0; eye < 2; eye++)
            {
                Vector2 c = eyes + new Vector2(side * (0.03f - 0.1f * eye), 0f);
                if (x.F > 4f) AkariDraw.Needle(s.front.light, c + new Vector2(side * 0.03f, -0.012f), c + new Vector2(-side * (0.12f + 0.3f * grow), 0.07f + 0.08f * grow), 0.009f, RoseLit.WithA(0.8f * there), 0.2f);
            }
            AkariDraw.Blob(s.behind.glow, eyes, 1.5f, 1.5f, Rose.WithA(0.9f * Mathf.Max(flash, 0.45f * there)));
            AkariDraw.Core(s.behind, eyes + new Vector2(-side * 0.05f, 0.05f), 0.36f * flash, Rose, flash);
            AkariDraw.Circle(s.behind, s.behind, eyes, Vector3.forward, 0.2f + 0.9f * grow, 0.02f * (1f - x.U), RingTone.Crimson, there);
        };

        /// <summary>He is carried off without being hurt: two smooth rings open round her at the height of her hips, light runs out over the deck. Nothing in it is torn, for nothing in it wounds.</summary>
        static readonly AkariPainter PaintPush = (s, x) =>
        {
            float u = x.U, half = (x.size.x > 0f ? x.size.x : 5.2f) * 0.5f, floor = AkariFloorAt(x) + 0.02f, flash = Mathf.Clamp01(1f - x.F / 7f);
            Vector2 c = new(x.from.x, floor);
            for (int k = 0; k < 2; k++)
            {
                float q = Mathf.Clamp01((x.F - 4f * k) / (x.life * 60f - 4f)), go = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(q * 1.2f));
                if (q <= 0f) continue;
                var p = new RingPose(c + Vector2.up * (0.95f - 0.45f * k), half * Mathf.Lerp(0.12f, 1f - 0.14f * k, go), new Vector3(0.05f * x.Side, 1f, 0.24f), 160f * q, RingTone.Crimson, 0.75f * (1f - q), Mathf.Clamp01((1f - q) * 3.5f)) { metal = k == 0 ? AkariPetal : Rose, band = Mathf.Lerp(0.3f, 0.11f, go) * Mathf.Clamp01((1f - q) * 3f) };
                s.Ring(p, s.behind, s.front, 0.9f * (1f - q));
                AkariDraw.DeckRing(s.deck, c, half * go * 1.05f, 0.1f * (1f - q) + 0.005f, Rose, 1f - q);
            }
            for (int i = 0; i < 16; i++)
            {
                float a = 22.5f * i, go = KMath.Apply(Ease.OutExpo, u);
                Vector3 p = AkariBeads.Round(c + Vector2.up * 0.8f, a, half * 0.85f * go, 0f, 0.24f);
                AkariDraw.Petal(p.z < 0f ? s.behind : s.front, (Vector2)p + Vector2.up * (0.5f * AkariDraw.Hash(i, x.seed) - 0.4f * u * u), a + 300f * u, 0.17f * (1f - u * u), 9f * u + i, x.n == 1 ? PetalLit : RoseLit, x.n == 1 ? PetalDeep : AkariWine);
            }
            if (x.n == 2)
                for (int i = 0; i < 4; i++)
                    AkariDraw.Bolt(s.behind, c + Vector2.up * 1.3f, c + new Vector2((i - 1.5f) * half * 0.55f, i % 2 == 0 ? 0.05f : 2.4f), 0.016f, 0.22f, Rose, Color.white, Mathf.Clamp01(1f - u * 1.7f), x.t, i, 20f, 2);
            // the burst is behind her: she stands before it as a dark shape, and a thin ring runs out from her
            Vector2 heart = x.f != null ? AkariBody.Chest(x.f) : c + Vector2.up * 1.3f;
            AkariDraw.Blob(s.behind.glow, heart, 2.3f, 2.3f, Rose.WithA(0.9f * flash));
            AkariDraw.Core(s.behind, heart, 0.62f * flash, Rose, 0.85f * flash);
            for (int i = 0; i < 12; i++)
            {
                Vector2 d = KMath.Dir(30f * i + 11f);
                float run = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(x.F / 12f)), tail = KMath.Apply(Ease.InQuad, Mathf.Clamp01(x.F / 16f)), len = i % 2 == 0 ? 2.5f : 1.7f;
                AkariDraw.Needle(s.behind.light, heart + d * (0.5f + len * tail), heart + d * (0.5f + len * run), 0.022f * (1f - tail), RoseLit, 0.3f);
                AkariDraw.Needle(s.behind.under, heart + d * (0.5f + len * tail), heart + d * (0.55f + len * run), 0.055f * (1f - tail), Rose, 0.3f);
            }
            AkariDraw.Circle(s.behind, s.behind, heart, Vector3.forward, 0.4f + 2f * KMath.Apply(Ease.OutExpo, u), 0.022f * (1f - u), RingTone.Crimson, 1f - u);
            AkariDraw.DeckGlow(s.deck, c, half * 1.2f, Rose, 1f - u);
        };

        // ================================================================================================ the ten

        /// <summary>While the ten stand over the court a great thin circle turns behind them, with a tick for each, and a shaft of light falls through its middle onto her.</summary>
        static readonly AkariPainter PaintCrown = (s, x) =>
        {
            float born = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(x.F / 24f)), left = Mathf.Clamp01((x.life - x.t) / 0.3f) * x.on, there = born * left, r = 2.12f * Mathf.Lerp(0.7f, 1f, born);
            Vector2 c = (x.f != null ? x.f.Pos : x.at) + Vector2.up * 1.2f;
            AkariDraw.Circle(s.behind, s.behind, c, Vector3.forward, r, 0.008f, RingTone.Gold, 0.55f * there, 0.8f);
            for (int i = 0; i < 40; i++)
            {
                Vector2 d = KMath.Dir(9f * i + x.t * 7f);
                AkariDraw.Needle(s.behind.light, c + d * r, c + d * (r + (i % 4 == 0 ? 0.2f : 0.08f)), 0.011f, RoseLit.WithA((i % 4 == 0 ? 0.8f : 0.4f) * there), 0.1f);
            }
            float floor = AkariFloorAt(x);
            for (int side = -1; side <= 1; side += 2)
            {
                s.behind.glow.Break();
                s.behind.glow.Add(new Vector2(c.x, c.y + 2.4f), new Vector2(c.x + side * 0.5f, c.y + 2.4f), Rose.WithA(0f), Rose.WithA(0f));
                s.behind.glow.Add(new Vector2(c.x, c.y), new Vector2(c.x + side * 0.7f, c.y), Rose.WithA(0.2f * there), Rose.WithA(0f));
                s.behind.glow.Add(new Vector2(c.x, floor), new Vector2(c.x + side * 1.15f, floor), Rose.WithA(0.08f * there), Rose.WithA(0f));
                s.behind.glow.Break();
            }
        };

        /// <summary>The ring that comes next: a lock closes on it for as long as it waits, and a line shows the way it will take. Nothing on the screen is brighter.</summary>
        static readonly AkariPainter PaintCalled = (s, x) =>
        {
            float u = x.U, r = AkariRingSize * x.c;
            Vector2 at = x.at, him = AkariFoe(x, 2f), way = him - at;
            float gone = Mathf.Clamp01((at - x.from).magnitude / 0.4f), there = x.on * (1f - gone);
            if (there <= 0.01f) return;
            AkariDraw.Lock(s.front, s.front, new RingPose(at, r, new Vector3(way.x, way.y, 2.2f), x.t * 200f, x.tone), Mathf.Lerp(3.2f, 1.1f, KMath.Apply(Ease.OutQuad, u)), there, 0.017f);
            AkariDraw.Core(s.front, at, r * (0.7f + 0.35f * u), AkariDraw.Body(x.tone), 0.75f * there);
            AkariDraw.Glint(s.front, at, (0.65f + 0.45f * u) * x.c * KMath.Apply(Ease.OutBack, Mathf.Clamp01(x.F / 6f)), 90f, x.tone, there);
            float len = way.magnitude;
            if (len < 0.5f) return;
            way /= len;
            for (int i = 0; i < 6; i++)
            {
                float q = Mathf.Repeat(i / 6f + x.t * 2.2f, 1f);
                Vector2 a = at + way * Mathf.Lerp(r * 1.6f, len - 0.35f, q);
                AkariDraw.Needle(s.front.light, a, a + way * 0.24f, 0.014f, AkariDraw.Lit(x.tone).WithA(there * u * Mathf.Sin(q * Mathf.PI)), 0.75f);
            }
        };

        /// <summary>A ring of the ten has struck, as a bell is struck: two circles hum out from the place, and the light of it lies on the deck.</summary>
        static readonly AkariPainter PaintBeat = (s, x) =>
        {
            float u = x.U, go = KMath.Apply(Ease.OutExpo, u), flash = Mathf.Clamp01(1f - x.F / 5f);
            for (int k = 0; k < 2; k++) AkariDraw.Circle(s.front, s.front, x.from, AkariAlong(x.dir, 1.3f), (0.35f + (0.95f - 0.4f * k) * go) * x.c, 0.026f * (1f - u) + 0.001f, x.tone, (1f - u) * (1f - 0.3f * k));
            AkariDraw.Needle(s.front.light, x.from - x.dir * (1.5f * (1f - u)), x.from + x.dir * 0.4f * go, 0.05f * (1f - u), AkariDraw.Lit(x.tone), 0.8f);
            AkariDraw.Core(s.front, x.from, 0.3f * flash, AkariDraw.Body(x.tone), flash);
            Vector2 floor = new(x.from.x, AkariFloorAt(x) + 0.02f);
            AkariDraw.DeckRing(s.deck, floor, 1.5f * go, 0.08f * (1f - u), AkariDraw.Body(x.tone), 1f - u);
            AkariDraw.DeckGlow(s.deck, floor, 1.5f, AkariDraw.Body(x.tone), 0.9f * (1f - u));
        };

        /// <summary>The tenth takes the other nine in: they come back out of the dark in narrowing turns, one after the other, and it swells with each until it is as tall as he is, gold and torn red together.</summary>
        static readonly AkariPainter PaintGathers = (s, x) =>
        {
            Vector2 c = x.at;
            float u = x.U, f = x.F, all = x.life * 60f;
            for (int i = 0; i < 9; i++)
            {
                float from = all * 0.075f * i, q = Mathf.Clamp01((f - from) / (all * 0.34f));
                if (q <= 0f || q >= 1f) continue;
                Vector2 at = AkariBeads.Gather(c + KMath.Dir(40f * i + 15f) * 2.3f, c, 240f * x.Side, q), before = AkariBeads.Gather(c + KMath.Dir(40f * i + 15f) * 2.3f, c, 240f * x.Side, Mathf.Max(0f, q - 0.1f));
                AkariDraw.Wake(s.front, at, before, 0.13f, AkariDraw.Body(RingTone.Gold), x.on);
                s.Ring(new RingPose(at, AkariRingSize * (1f - 0.3f * q), new Vector3(Mathf.Cos(q * 9f), Mathf.Sin(q * 9f), 0.6f), 500f * q, i % 3 == 2 ? RingTone.Crimson : RingTone.Gold, 0.7f + q, x.on * Mathf.Clamp01(q * 5f)), s.front, s.front, 0.6f);
            }
            float grown = KMath.Apply(Ease.InOutQuad, u), beat = 0.5f + 0.5f * Mathf.Sin(f * 0.9f), r = Mathf.Lerp(0.3f, 0.92f, grown) * (1f + 0.03f * beat);
            Vector2 shake = new Vector2(Mathf.Sin(f * 2.7f), Mathf.Cos(f * 3.1f)) * (0.03f * Mathf.Max(0f, u - 0.6f));
            var big = new RingPose(c + shake, r, new Vector3(x.dir.x * 0.5f, -0.45f, 1f), x.t * 260f, RingTone.Gold, 0.6f + 0.9f * u, x.on * Mathf.Clamp01((all - f) / 3f)) { band = 0.36f };
            AkariDraw.Torn(s.behind, s.front, new RingPose(big.at, r * 1.03f, big.axis, 0f, RingTone.Crimson, 0f, big.alpha), 0.5f * grown, s.time, x.seed, 0f);
            s.Ring(big, s.front, s.front, 0.9f);
            AkariDraw.Core(s.front, c + shake, r * 0.55f * u, AkariDraw.Body(RingTone.Gold), u * u * x.on);
            for (int i = 0; i < 3; i++) if (u > 0.4f) AkariDraw.Bolt(s.front, c + KMath.Dir(120f * i + 90f * x.t) * r, c + KMath.Dir(120f * i + 90f * x.t + 25f) * (r + 0.8f * u), 0.013f, 0.14f, Rose, Color.white, u * x.on, x.t, i, 18f, 2);
        };

        /// <summary>
        /// The bell. One white stroke; the great ring hangs in the air for four frames and cracks from top to bottom; then it comes apart in bows while four circles hum out over the whole court, each fainter and
        /// later than the last.
        /// </summary>
        static readonly AkariPainter PaintBell = (s, x) =>
        {
            float u = x.U, f = x.F, flash = Mathf.Clamp01(1f - (f - 2f) / 8f), broken = Mathf.Clamp01((f - 5f) / 45f), go = KMath.Apply(Ease.OutExpo, broken), t = Mathf.Max(0f, x.t - 5f / 60f), floor = AkariFloorAt(x) + 0.02f;
            Color gold = AkariDraw.Body(RingTone.Gold), red = AkariDraw.Body(RingTone.Crimson);
            var h = new Hoop(new Vector3(x.dir.x * 0.4f, -0.3f, 1f));
            const float R = 1.15f;
            for (int k = 0; k < 4; k++)
            {
                float q = Mathf.Clamp01((f - 6f * k) / 38f);
                if (q <= 0f || q >= 1f) continue;
                AkariDraw.Circle(s.front, s.front, x.from, new Vector3(0f, 0f, 1f), Mathf.Lerp(0.6f, 4.6f, KMath.Apply(Ease.OutCubic, q)), (0.045f - 0.008f * k) * (1f - q) + 0.002f, k % 2 == 0 ? RingTone.Gold : RingTone.Crimson, (1f - q) * (1f - 0.18f * k), k == 0 ? 1.4f : 0f);
                AkariDraw.DeckRing(s.deck, new Vector2(x.from.x, floor), 4.4f * KMath.Apply(Ease.OutCubic, q), 0.16f * (1f - q), k % 2 == 0 ? gold : red, (1f - q) * 0.9f);
            }
            if (f < 5f)
            {
                s.Ring(new RingPose(x.from, R, h.n, 30f * f, RingTone.Gold, 2f, 1f) { band = 0.3f }, s.front, s.front, 1f);
                // the cracks run out from where it was struck
                for (int i = 0; i < 6; i++) AkariDraw.Bolt(s.front, x.from + h.On(i * 1.05f) * (R * 0.8f), x.from + h.On(i * 1.05f + 0.12f) * (R * 1.14f), 0.014f, 0.06f, AkariDraw.Ink, Color.white, 1f, 0f, i, 1f, 1);
            }
            else
                for (int k = 0; k < 11; k++)
                {
                    float a0 = Mathf.PI * 2f * k / 11f, wide = Mathf.PI * 2f / 11f * 0.82f;
                    Vector2 away = h.On(a0 + wide * 0.5f).normalized;
                    AkariBow(s.front, x.from, h, R, a0, wide, away * ((0.7f + 1.5f * AkariDraw.Hash(k, x.seed)) * go) + Vector2.down * (2.6f * t * t), 700f * t * (AkariDraw.Hash(k + 20, x.seed) - 0.5f), 0.12f * (1f - KMath.Apply(Ease.InQuad, u)), k % 3 == 0 ? red : gold, Color.white.WithA(1f - u));
                }
            for (int i = 0; i < 10; i++)
            {
                Vector2 d = KMath.Dir(36f * i + 9f);
                float run = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(f / 18f)), tail = KMath.Apply(Ease.InQuad, Mathf.Clamp01(f / 24f)), len = i % 2 == 0 ? 3.2f : 1.9f;
                AkariDraw.Needle(s.front.under, x.from + d * (len * tail), x.from + d * (len * run), 0.09f * (1f - tail), i % 2 == 0 ? gold : red, 0.4f);
                AkariDraw.Needle(s.front.light, x.from + d * (len * tail), x.from + d * (len * run), 0.04f * (1f - tail), Color.white.WithA(AkariDraw.Flash), 0.4f);
            }
            AkariDraw.Core(s.front, x.from, 0.85f * flash, gold, flash);
            AkariDraw.DeckGlow(s.deck, new Vector2(x.from.x, floor), 4f, Color.Lerp(gold, red, u), 1f - u);
        };

        /// <summary>All ten turned aside: every ring of the arch bursts where it stands, from the first to the last within a few frames, and gold rains on the court.</summary>
        static readonly AkariPainter PaintShatter = (s, x) =>
        {
            float t = x.t, f = x.F, floor = AkariFloorAt(x) + 0.03f, flash = Mathf.Clamp01(1f - f / 9f);
            Color gold = AkariDraw.Body(RingTone.Gold), lit = AkariDraw.Lit(RingTone.Gold);
            for (int i = 0; i < 10; i++)
            {
                float late = f - 1.4f * i;
                Vector2 c = x.from + new Vector2(0f, -0.2f) + KMath.Dir(Mathf.Lerp(12f, 168f, i / 9f)) * 1.7f;
                var h = new Hoop(new Vector3((c - x.from).x, (c - x.from).y, 1f));
                if (late <= 0f) { s.Ring(new RingPose(c, 0.3f, h.n, 0f, RingTone.Gold, 2f), s.front, s.front, 1f); continue; }
                float q = Mathf.Clamp01(late / 46f), go = KMath.Apply(Ease.OutExpo, q), pop = Mathf.Clamp01(1f - late / 6f), lt = late / 60f;
                AkariDraw.Core(s.front, c, 0.3f * pop, gold, pop);
                AkariDraw.Circle(s.front, s.front, c, h.n, 0.3f + 0.55f * go, 0.02f * (1f - q), RingTone.Gold, 1f - q, 0f);
                for (int k = 0; k < 3; k++)
                {
                    float a0 = Mathf.PI * 2f / 3f * k + i;
                    Vector2 shift = KMath.Dir(a0 * Mathf.Rad2Deg) * ((0.4f + 0.7f * AkariDraw.Hash(k + 5 * i, x.seed)) * go) + Vector2.down * (3.4f * lt * lt);
                    if (c.y + shift.y < floor) shift.y = floor - c.y;
                    AkariBow(s.front, c, h, 0.29f, a0, 1.6f, shift, 900f * lt * (AkariDraw.Hash(k + 7 * i, x.seed) - 0.5f), 0.045f * (1f - KMath.Apply(Ease.InCubic, q)), gold, lit.WithA(1f - q));
                }
            }
            AkariDraw.Core(s.behind, x.from, 0.7f * flash, gold, flash);
            for (int i = 0; i < 14; i++)
            {
                float q = Mathf.Clamp01(t * 1.1f - 0.02f * i);
                Vector2 p = x.from + new Vector2((AkariDraw.Hash(i, x.seed) - 0.5f) * 4.6f, Mathf.Lerp(1.3f, floor - x.from.y, q * q));
                AkariDraw.Needle(s.front.light, p, p + Vector2.up * (0.3f * (1f - q)), 0.012f, lit.WithA(Mathf.Clamp01(q * 8f) * (1f - q)), 0.2f);
            }
            float wave = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(f / 34f));
            AkariDraw.DeckRing(s.deck, new Vector2(x.from.x, floor), 3.4f * wave, 0.14f * (1f - wave), gold, 1f - wave);
            AkariDraw.DeckGlow(s.deck, new Vector2(x.from.x, floor), 3f, gold, 1f - x.U);
        };

        /// <summary>It is over and he stands: her rings fall about her one by one, without light, ring on the deck once, lie there and go out.</summary>
        static readonly AkariPainter PaintSpent = (s, x) =>
        {
            float floor = AkariFloorAt(x) + 0.05f, t = x.t, out_ = Mathf.Clamp01((x.life - x.t) / 0.3f);
            for (int i = 0; i < 10; i++)
            {
                float late = t - 0.035f * i, px = x.from.x + (i - 4.5f) * 0.36f + 0.15f * (AkariDraw.Hash(i, x.seed) - 0.5f), high = 2.3f + 0.5f * Mathf.Sin(i / 9f * Mathf.PI);
                if (late <= 0f) continue;
                float fall = Mathf.Sqrt(2f * high / 16f), y = high - 8f * late * late, lies = Mathf.Clamp01((late - fall) / 0.3f);
                if (late > fall) y = 0.32f * Mathf.Abs(Mathf.Sin((late - fall) * 9f)) * (1f - lies) * (1f - lies);
                float roll = late * 11f + i;
                Vector3 axis = Vector3.Slerp(new Vector3(Mathf.Sin(roll), Mathf.Cos(roll), 0.5f), new Vector3(0.05f, 1f, 0.3f), lies);
                s.Ring(new RingPose(new Vector2(px, floor + y), 0.23f, axis, 40f * i, RingTone.Gold, 0.25f * (1f - lies), out_), i % 2 == 0 ? s.behind : s.front, i % 2 == 0 ? s.behind : s.front, 0f);
                float ring = late - fall;
                if (ring > 0f && ring < 0.3f) AkariDraw.DeckRing(s.deck, new Vector2(px, floor - 0.03f), 0.2f + 1.6f * ring, 0.03f * (1f - ring / 0.3f), AkariDraw.Body(RingTone.Gold), 0.8f * (1f - ring / 0.3f));
            }
        };
    }
}
