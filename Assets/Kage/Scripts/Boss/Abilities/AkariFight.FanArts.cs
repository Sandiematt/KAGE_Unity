using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Akari's fan arts (the 2026-12-21 combat pass): four war-fan moves laid between her fan normals and her signatures. Each has a wind-up she
    /// cannot hide (a pose and a cue of its own, then the director's wind-up glint on every window), a recovery he can punish, and a place in her
    /// phases; her style presses each one (<see cref="AkariStyle"/>), never the shared AI.
    /// <list type="bullet">
    /// <item><b>Skyward Bloom</b> (phase I on), the anti-air: the far fan swung low behind her, then a fan-shaped wind blade thrown up at a Kage
    /// in the air, out to 560 px and home to her fan (harmless home). She waits, open, until it is back.</item>
    /// <item><b>Spring Gale</b> (phase I on), the petal pressure: arms flung wide, then both fans clapped forward in a gust that reaches 320 px,
    /// pushes him out and bites his guard (posture × 2.4); long recovery on a whiff.</item>
    /// <item><b>Hazy Moon</b> (phase II on), the high/low mix-up: the same gathered-fan feint, then either the moon (both fans raised over her
    /// head, an overhead chop) or the root (she drops to the floor, a low skim). Each ending shows its own silhouette sixteen frames before it cuts.</item>
    /// <item><b>Peony Wheel</b> (phase III), the close pressure: two wheeling mid cuts, then a delayed low that knocks down, its own drop and fan
    /// glint before it; the longest recovery of the four.</item>
    /// </list>
    /// Their hit windows carry the hanafubuki pass like every blow of hers (the director's per-window cue), so they add petals, never replace them.
    /// </summary>
    public static partial class AkariFight
    {
        // ---------------------------------------------------------------------------------------------- ids
        public const string SkywardBloomId = P + "skywardBloom", SpringGaleId = P + "springGale", HazyMoonId = P + "hazyMoon", PeonyWheelId = P + "peonyWheel";
        /// <summary>The Hazy Moon's two endings (parts of its move, never abilities of their own): the overhead moon and the low root.</summary>
        public const string HazyMoonHighId = HazyMoonId + ".moon", HazyMoonLowId = HazyMoonId + ".root";

        /// <summary>The fan arts each phase adds (the pools are cumulative): I the anti-air and the gale, II the mix-up, III the wheel.</summary>
        /// <summary>Her shove (<see cref="PushAway"/>): Spring Gale's clap, thrown at arm's length and all in the push.</summary>
        public const string GaleCheckId = P + "galeCheck";
        public static MoveDef GaleCheck;
        public static readonly string[] FanArtsI = { SkywardBloomId, SpringGaleId };
        public static readonly string[] FanArtsII = { HazyMoonId };
        public static readonly string[] FanArtsIII = { PeonyWheelId };

        /// <summary>Every fan art, in slot order.</summary>
        public static IEnumerable<string> FanArtIds
        {
            get
            {
                foreach (var id in FanArtsI) yield return id;
                foreach (var id in FanArtsII) yield return id;
                foreach (var id in FanArtsIII) yield return id;
            }
        }

        public static MoveDef SkywardBloom, SpringGale, HazyMoon, HazyMoonHigh, HazyMoonLow, PeonyWheel;
        /// <summary>Skyward Bloom's wind blade.</summary>
        public static ProjectileDef Kite;

        /// <summary>The Skyward Bloom's wind-up (the throw's frame), the blade's speed and reach, and its climb: never flatter or steeper than these.</summary>
        public const int SkywardWindup = 16;
        public static float KiteSpeed => M(1500);
        public static float KiteReach => M(560);
        const float KiteMinAngle = 0.42f, KiteMaxAngle = 1.3f;

        /// <summary>The frame each ending of the Hazy Moon cuts on (from its own start), after the feint's <see cref="HazyMoonFeint"/> frames.</summary>
        public const int HazyMoonFeint = 14, HazyMoonCut = 16;

        /// <summary>Registers the four fan arts (cooldown in seconds before the phase's factor, band in JS px).</summary>
        static void RegisterFanArts()
        {
            Reg(SkywardBloomId, SkywardBloom, 3.6f, 150, 560);
            Reg(SpringGaleId, SpringGale, 4.0f, 60, 320);
            // seldom: her own way out of a crowding Kage is behind him, and out of a stun she always slips
            PushAway.Reg(GaleCheckId, GaleCheck, 1.5f, cooldown: 9.0).escapeAfterHits = 0;
            Reg(HazyMoonId, HazyMoon, 3.6f, 0, 190);
            Reg(PeonyWheelId, PeonyWheel, 4.4f, 0, 200);
        }

        static void BuildFanArts()
        {
            Kite = new ProjectileDef
            {
                id = SkywardBloomId,
                hit = new HitWindow
                {
                    dmg = Dmg(8), level = HitLevel.Mid, kb = new Vector2(0.8f, 3.8f), stun = 22, hitstop = 6, shake = 0.12f, launch = true, fixedDamage = true,
                },
                speed = KiteSpeed, radius = 0.3f, lifeFrames = 240, maxHits = 99, ignoreBounds = true,
                flightCue = BloomFlightCue, endCue = BloomEndCue,
                steer = SteerKite,
                canHit = (p, t) => p.Tag is BloomState s && !s.back,
                onHit = (p, t, r) => { if (p.Tag is BloomState s) { s.back = true; s.struck = t; } },
            };

            // SKYWARD BLOOM: the far fan swung low behind her and a gem glint (16 frames), then the wind blade thrown up at him; she holds the
            // follow-through, open, until the blade is home (out and back at 1500 px/s), so a Kage who lands short of her has her recovery.
            int w = SkywardWindup, flight = Mathf.CeilToInt(KiteReach / KiteSpeed * 60f), end = w + 2 * flight + 20;
            SkywardBloom = Keep(new MoveDef(SkywardBloomId, "Skyward Bloom", end)
                .Key(5, Crouch(0.04f).Fans2(0.22f, 0.74f, -30f, -0.16f, 0.66f, 196f), Ease.OutQuad)
                .Key(w - 2, Crouch(0.12f).Fans2(0.16f, 0.68f, -44f, -0.24f, 0.56f, 204f), Ease.InOutQuad)
                .Key(w + 4, Body(0.04f, -0.04f, -6f, 10f, -14f, 0.32f, -0.26f).Fans2(0.3f, 1.2f, 60f, 0.46f, 1.62f, 74f), Ease.OutExpo)
                .Key(w + 12, Body(0.02f, -0.06f, -4f, 8f, -10f, 0.3f, -0.26f).Fans2(0.28f, 1.16f, 56f, 0.4f, 1.6f, 84f))
                .Key(end - 14, Spread(Body(0f, -0.1f, 0f, 2f, -4f, 0.3f, -0.28f), 0.18f), Ease.InOutQuad)
                .Key(end, Ready(), Ease.InOutQuad)
                .Step(w, f => LaunchKite(f))
                .Cue(2, GemCue).Cue(w, BloomCastCue)
                .Fx(w - 2, w + 6, FxKind.TrailBlade)
                .Sword());

            // SPRING GALE: arms flung wide with a gem glint (18 frames), then both fans clapped forward: a petal gust 320 px long that shoves him
            // out and bites his guard; 28 frames of recovery after it.
            w = 18;
            int gw = 5, gEnd = w + gw + 28;
            float reach = M(320) - 1.15f * Akari.BodyScale;
            SpringGale = Keep(new MoveDef(SpringGaleId, "Spring Gale", gEnd)
                .Key(6, Spread(Body(-0.04f, -0.1f, 6f, 10f, -6f, 0.28f, -0.3f), 0.2f), Ease.OutQuad)
                .Key(w - 1, Spread(Coil(0.04f), 0.3f), Ease.InOutQuad)
                .Key(w + 3, Lunge(1.1f).Fans2(0.7f, 1.12f, 4f, 0.66f, 1.0f, -8f), Ease.OutExpo)
                .Key(w + gw + 4, Lunge(1.0f).Fans2(0.62f, 1.06f, -6f, 0.6f, 0.96f, -16f))
                .Key(gEnd, Ready(), Ease.InOutQuad)
                .Move(w - 2, w + 2, 1.6f)
                .Extend(w - 1, 0f).Extend(w + 2, reach, Ease.OutExpo).Extend(w + gw, reach).Extend(w + gw + 3, 0f)
                .Hit(w, w + gw, Fans, Dmg(6), HitLevel.Mid, new Vector2(2.6f, 0.3f), stun: 18, hitstop: 5, shake: 0.12f, radius: HeavyR, postureMul: 2.4f)
                .Cue(2, GemCue).Cue(w, WindCutCue)
                .Fx(w, w + gw + 2, FxKind.TrailBlade).Fx(w, w + gw + 2, FxKind.TrailBladeN)
                .Sword().Fixed());

            // GALE CHECK: the same clap with him on top of her. Nothing leaves the fans; her arms and the fans themselves shove him out.
            GaleCheck = Keep(PushAway.Blow(new MoveDef(GaleCheckId, "Gale Check", 46)
                .Key(6, Spread(Body(-0.04f, -0.1f, 6f, 10f, -6f, 0.28f, -0.3f), 0.2f), Ease.OutQuad)
                .Key(16, Spread(Coil(0.04f), 0.3f), Ease.InOutQuad)
                .Key(20, Lunge(1.1f).Fans2(0.7f, 1.12f, 4f, 0.66f, 1.0f, -8f), Ease.OutExpo)
                .Key(25, Lunge(1.0f).Fans2(0.62f, 1.06f, -6f, 0.6f, 0.96f, -16f))
                .Key(46, Ready(), Ease.InOutQuad)
                .Cue(2, GemCue).Cue(18, WindCutCue)
                .Fx(18, 24, FxKind.TrailBlade).Fx(18, 24, FxKind.TrailBladeN), 18, 22, Fans, 6, radius: HeavyR).Sword().Fixed());

            // HAZY MOON: the feint (both fans gathered at the chest, a gem glint, a half step in), then one of two endings by a roll that leans
            // against the guard he is holding as the feint ends.
            HazyMoonHigh = Keep(MoonEnding());
            HazyMoonLow = Keep(RootEnding());
            HazyMoon = Keep(new MoveDef(HazyMoonId, "Hazy Moon", HazyMoonFeint)
                .Key(6, Body(-0.02f, -0.12f, 4f, 4f, -2f, 0.26f, -0.28f).Fans2(0.3f, 1.18f, 96f, 0.24f, 1.12f, 84f), Ease.OutQuad)
                .Key(HazyMoonFeint, Body(0f, -0.14f, 2f, 6f, -4f, 0.28f, -0.28f).Fans2(0.28f, 1.12f, 100f, 0.2f, 1.08f, 90f), Ease.InOutQuad)
                .Move(3, 11, 1.2f)
                .Cue(1, GemCue)
                .Step(HazyMoonFeint - 1, f => f.StartMove(HazyMoonEnding(f)))
                .Sword());

            // PEONY WHEEL: gathered and crossed (20 frames), two wheeling mid cuts, then she drops and a near-fan glint warns of the delayed low
            // (13 frames after the second cut), a knockdown; 34 frames of recovery.
            w = 20;
            int c2 = w + 9, low = c2 + 13, pEnd = low + 34;
            PeonyWheel = Keep(new MoveDef(PeonyWheelId, "Peony Wheel", pEnd)
                .Key(6, Crossed(Coil(0.04f)), Ease.OutQuad)
                .Key(w - 1, Spread(Coil(0.08f), 0.1f), Ease.InOutQuad)
                .Key(w + 3, Lunge(1.1f).Fans2(0.2f, 1.0f, 150f, 0.72f, 1.06f, -6f), Ease.OutExpo)
                .Key(c2 - 1, Lunge(1.0f).Fans2(0.1f, 1.2f, 140f, 0.4f, 1.1f, 40f), Ease.InOutQuad)
                .Key(c2 + 3, Lunge(1.2f).Fans2(0.72f, 1.0f, -10f, 0.2f, 1.0f, 50f), Ease.OutExpo)
                .Key(low - 4, Crouch(0.1f).Fans2(0.18f, 0.5f, 150f, 0.1f, 0.86f, 120f), Ease.InOutQuad)
                .Key(low + 3, Body(0.08f, -0.52f, -6f, -30f, 16f, 0.56f, -0.36f).Fans2(0.7f, 0.22f, -6f, 0.04f, 0.9f, 110f), Ease.OutExpo)
                .Key(low + 9, Body(0.08f, -0.5f, -6f, -30f, 16f, 0.56f, -0.36f).Fans2(0.64f, 0.24f, -14f, 0.04f, 0.9f, 110f))
                .Key(pEnd, Ready(), Ease.InOutQuad)
                .Move(w - 2, w + 4, 2.0f).Move(c2 - 2, c2 + 4, 1.8f).Move(low - 3, low + 3, 2.0f)
                .Hit(w, w + 4, Far, Dmg(5), HitLevel.Mid, new Vector2(0.5f, 0f), stun: 18, hitstop: 4, shake: 0.07f, radius: HeavyR)
                .Hit(c2, c2 + 4, Near, Dmg(5), HitLevel.Mid, new Vector2(0.5f, 0f), stun: 20, hitstop: 4, shake: 0.08f, radius: HeavyR)
                .Hit(low, low + 5, Near, Dmg(9), HitLevel.Low, new Vector2(1.4f, 0.4f), stun: 26, hitstop: 7, shake: 0.16f, knockdown: true, heavy: true,
                    radius: HeavyR)
                .Cue(3, GemCue).Cue(w, CutCue).Cue(c2, CutCue, sound: false).Cue(low - 8, GemNearCue).Cue(low, SweepLowCue)
                .Fx(w, w + 6, FxKind.TrailBlade).Fx(c2, c2 + 6, FxKind.TrailBladeN).Fx(low, low + 7, FxKind.TrailBladeN)
                .Sword().Fixed());
        }

        /// <summary>The moon: both fans raised over her head from the fifth frame (an arc of light above her), then the overhead chop. 24 frames after it.</summary>
        static MoveDef MoonEnding()
        {
            int w = HazyMoonCut, end = w + 30;
            return new MoveDef(HazyMoonHighId, "Hazy Moon", end)
                .Key(5, CrossedHigh(Body(-0.04f, 0.02f, 4f, 10f, -10f, 0.26f, -0.26f)), Ease.OutQuad)
                .Key(w - 1, Body(-0.04f, -0.02f, 6f, 12f, -8f, 0.26f, -0.28f).Fans2(0.1f, 1.62f, 130f, 0.04f, 1.66f, 150f), Ease.InOutQuad)
                .Key(w + 3, Lunge(1.22f).Fans2(0.66f, 0.92f, -42f, 0.7f, 1.02f, -37f), Ease.OutExpo)
                .Key(w + 9, Crouch(-0.08f).Fans2(0.56f, 0.51f, -64f, 0.44f, 0.58f, -120f))
                .Key(end, Ready(), Ease.InOutQuad)
                .Move(w - 3, w + 4, 2.4f)
                .Hit(w, w + 5, Fans, Dmg(9), HitLevel.Overhead, new Vector2(2.2f, -0.6f), stun: 24, hitstop: 8, shake: 0.18f, heavy: true, radius: HeavyR)
                .Cue(4, ArcHighCue).Cue(w, FallCutCue)
                .Fx(w, w + 7, FxKind.TrailBlade).Fx(w, w + 7, FxKind.TrailBladeN)
                .Sword().Fixed();
        }

        /// <summary>The root: she drops to the floor from the fifth frame, the near fan drawn back at her ankle, then the low skim. 24 frames after it.</summary>
        static MoveDef RootEnding()
        {
            int w = HazyMoonCut, end = w + 30;
            return new MoveDef(HazyMoonLowId, "Hazy Moon", end)
                .Key(5, Crouch(0.1f).Fans2(0.26f, 0.44f, -20f, 0.1f, 0.84f, 120f), Ease.OutQuad)
                .Key(w - 1, Crouch(0.12f).Fans2(0.14f, 0.36f, 160f, 0.06f, 0.86f, 118f), Ease.InOutQuad)
                .Key(w + 3, Body(0.08f, -0.52f, -6f, -30f, 16f, 0.56f, -0.36f).Fans2(0.7f, 0.22f, -6f, 0.04f, 0.9f, 110f), Ease.OutExpo)
                .Key(w + 9, Body(0.08f, -0.5f, -6f, -30f, 16f, 0.56f, -0.36f).Fans2(0.64f, 0.24f, -14f, 0.04f, 0.9f, 110f))
                .Key(end, LowGuard(), Ease.InOutQuad)
                .Move(w - 3, w + 4, 2.4f)
                .Hit(w, w + 5, Near, Dmg(7), HitLevel.Low, new Vector2(0.9f, 0.2f), stun: 22, hitstop: 5, shake: 0.08f, radius: HeavyR, postureMul: 1.4f)
                .Cue(4, GemNearCue).Cue(w, ArcLowCue)
                .Fx(w, w + 7, FxKind.TrailBladeN)
                .Sword().Fixed();
        }

        /// <summary>
        /// The Hazy Moon's ending: even odds, leaning (70 / 30) against the guard he holds as the feint ends: low under a standing guard, the moon over a
        /// crouching one. Both endings read sixteen frames before their cut.
        /// </summary>
        static MoveDef HazyMoonEnding(Fighter f)
        {
            var foe = Foe(f);
            float low = 0.5f;
            if (foe != null && foe.IsGuarding) low = foe.LowGuard ? 0.3f : 0.7f;
            return Roll(f) < low ? HazyMoonLow : HazyMoonHigh;
        }

        /// <summary>
        /// The Skyward Bloom's blade leaves the far fan at where Kage will be (his flight projected over the blade's time), climbing at least 24° and
        /// at most 74°: it goes over a Kage who stands, so it is the air's answer only.
        /// </summary>
        static void LaunchKite(Fighter f)
        {
            if (f == null || f.ctx == null) return;
            var foe = Foe(f);
            Vector2 from = FanTip(f, false);
            Vector2 at = foe != null ? Chest(foe) : from + new Vector2(f.facing, 1f);
            if (foe != null && foe.rb != null && !foe.Grounded)
            {
                float t = Vector2.Distance(from, at) / KiteSpeed;
                at += foe.rb.linearVelocity * t + 0.5f * Physics2D.gravity * (foe.rb.gravityScale * t * t);
            }
            Vector2 d = at - from;
            float dir = Mathf.Abs(d.x) > 1e-3f ? Mathf.Sign(d.x) : f.facing;
            float ang = Mathf.Clamp(Mathf.Atan2(d.y, Mathf.Abs(d.x)), KiteMinAngle, KiteMaxAngle);
            var p = Projectile.SpawnAimed(f.ctx, f, Kite, from, new Vector2(dir * Mathf.Cos(ang), Mathf.Sin(ang)) * KiteSpeed);
            p.Tag = new BloomState { start = from, reach = KiteReach };
        }

        /// <summary>Out to its reach, a hit or a wall, then home to her fan grip, harmless; gone with her move (an interruption takes it).</summary>
        static void SteerKite(Projectile p)
        {
            var f = p.Owner;
            if (p.Tag is not BloomState s || f == null || f.state == FState.KO || !f.IsAttacking || f.move != SkywardBloom) { p.Kill(); return; }
            if (!s.back)
            {
                var b = p.Ctx.Bounds;
                bool far = (p.Position - s.start).sqrMagnitude >= s.reach * s.reach;
                bool wall = p.Position.x > b.Right + 0.3f || p.Position.x < b.Left - 0.3f;
                if (far || wall) s.back = true;
                if (!s.back) return;
            }
            p.Harmless = true;
            FlyHome(p, f);
        }
    }
}
