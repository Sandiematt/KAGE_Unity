using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The systems under Akari's moves (spec §6): petal darts and poison, the Returning Bloom's wind blade, the lotus seal and its bind, the Petal
    /// Burst's volley, storms, traps, mist and the tornado, blinks and warps, the False Opening's husk and the Mirror of Petals' copies. Every thing
    /// she lays or throws is hers (owner = Akari), so it never touches her team; <see cref="AkariDirector"/> clears it when she falls, a phase changes
    /// or the move that owns it is cut short.
    /// </summary>
    public static partial class AkariFight
    {
        /// <summary>Lotus Prison's hold (2.4 s).</summary>
        public static readonly int BindFrames = F(2.4);
        /// <summary>Poison takes 2.2 JS health every .25 s (Fighter.Status.cs ticks it).</summary>
        public static float PoisonPerTick => Hp(2.2);

        public static ProjectileDef PoisonDart, FlipDart, RainDart, SkyDart, RequiemDart, Bloom, BloomReturn, Seal, BurstSeal, BurstPetal;
        public static HazardDef Storm, StormMist, RequiemStorm, Mist, TrapMist, Trap, Tornado, DiveRing, LotusFinish, LotusCollapse, HomeBurst, ShiftPush, CloneCut;

        static readonly HitWindow Probe = new() { level = HitLevel.Unblockable };
        public static HazardDef SkyCut;

        // ---------------------------------------------------------------------------------------------- defs
        static void BuildSystems()
        {
            // petal darts: radius 10 px (tuned out to the visible petal), life 1.2 s, gravity 120 px/s², 1150 px/s; guarded darts do not poison
            PoisonDart = DartDef(PoisonKunaiId, 5, F(1.6));
            FlipDart = DartDef(ShadowFlipId, 4, F(1.2));
            RainDart = DartDef(KunaiFanId, 4, F(1.2));
            SkyDart = DartDef(SkyPetalsId, 4, F(1.0));
            RequiemDart = DartDef(RequiemId + ".rain", 4, F(1.4));

            Bloom = new ProjectileDef
            {
                id = ReturningBloomId,
                hit = new HitWindow { dmg = Dmg(11), level = HitLevel.Mid, kb = new Vector2(1.6f, 0.4f), stun = 22, hitstop = 6, shake = 0.12f, fixedDamage = true },
                speed = M(1700), radius = 0.3f, lifeFrames = 300, maxHits = 99, ignoreBounds = true,
                flightCue = BloomFlightCue, endCue = BloomEndCue,
                steer = SteerBloom,
                canHit = (p, t) => p.Tag is BloomState s && !s.back,
                onHit = (p, t, r) => { if (p.Tag is BloomState s) { s.back = true; s.struck = t; } },
            };
            // from phase II the blade on its way home is a second blade in its place: it cuts what it passes, once, and never the one it has just hit
            BloomReturn = new ProjectileDef
            {
                id = ReturningBloomId + ".home",
                hit = new HitWindow { dmg = Dmg(6), level = HitLevel.Mid, kb = new Vector2(1.0f, 0.3f), stun = 16, hitstop = 4, shake = 0.08f, fixedDamage = true },
                speed = M(1500), radius = 0.3f, lifeFrames = 300, maxHits = 99, ignoreBounds = true,
                flightCue = BloomFlightCue, endCue = BloomEndCue,
                steer = SteerBloomHome,
                canHit = (p, t) => p.Tag is BloomState s && s.struck != t,
            };

            Seal = new ProjectileDef
            {
                id = LotusBindId,
                hit = new HitWindow { dmg = Dmg(4), level = HitLevel.Unblockable, kb = new Vector2(0.2f, 0f), stun = 10, hitstop = 5, shake = 0.08f, fixedDamage = true },
                speed = M(1800), radius = 0.24f, lifeFrames = Mathf.CeilToInt(M(900) / M(1800) * 60f), maxHits = 1,
                flightCue = SealFlightCue, endCue = SealEndCue,
                canHit = (p, t) => t is not Fighter v || v.Grounded,           // an airborne target evades the seal, momentum and all
                onHit = (p, t, r) => { if (r == HitResult.Hit && t is Fighter v) Bind(p.Owner, v, BindFrames, false); },
            };
            // the Petal Burst's embedded seal: no contact damage, so it carries no hit of its own; it binds by touch (SteerBurstSeal)
            BurstSeal = new ProjectileDef
            {
                id = PetalBurstId + ".seal",
                hit = new HitWindow { dmg = 1, level = HitLevel.Unblockable },
                speed = M(1800), radius = 0.24f, lifeFrames = Mathf.CeilToInt(M(900) / M(1800) * 60f), maxHits = 1,
                flightCue = SealFlightCue, endCue = SealEndCue,
                steer = SteerBurstSeal,
            };

            BurstPetal = new ProjectileDef
            {
                id = PetalBurstId + ".petal",
                hit = new HitWindow { dmg = Dmg(4), level = HitLevel.Mid, kb = new Vector2(0.5f, 0.4f), stun = 14, hitstop = 3, shake = 0.04f, fixedDamage = true },
                speed = 0f, radius = 0.2f, lifeFrames = 900, maxHits = 99, ignoreBounds = true,
                flightCue = PetalFlightCue,
                steer = SteerPetal,
                canHit = PetalCanHit,
                onHit = (p, t, r) => { var d = AkariDirector.Of(p.Owner); if (d != null) d.PetalHitAt[t] = d.Now; },
            };

            SkyCut = new HazardDef
            {
                id = FoldingSkyId, telegraphFrames = 36, strikeFrames = 7, size = new Vector2(1.56f, 2.3f),
                hit = new HitWindow { dmg = Dmg(8), level = HitLevel.Mid, kb = new Vector2(1.35f, .45f),
                    stun = 12, hitstop = 4, shake = .12f, fixedDamage = true },
                telegraphCue = SkyMarkCue, strikeCue = SkyCutCue, strikeFollows = true,
            };
            Storm = StormDef(PetalStormId, F(0.75), F(1.4), null);
            StormMist = StormDef(PetalStormId + ".mist", F(0.75), F(1.4), h => SpawnMist(h.Owner, Mist, h.Centre.x));
            RequiemStorm = StormDef(RequiemId + ".storm", F(0.85), F(1.6), null);
            Mist = MistDef(PetalStormId + ".mistPool", M(108), F(3));
            TrapMist = MistDef(PoisonTrapId + ".mistPool", M(70.4), F(2.2));

            Trap = new HazardDef
            {
                id = PoisonTrapId, telegraphFrames = F(0.5), triggerHalfWidth = M(44), waitFrames = F(7) - F(0.5), strikeFrames = 8,
                size = new Vector2(2f * M(44) + 0.3f, M(160)),
                hit = new HitWindow { dmg = Dmg(4), level = HitLevel.Mid, kb = new Vector2(0.6f, 2.2f), stun = 18, hitstop = 4, shake = 0.08f, fixedDamage = true },
                telegraphCue = TrapSealCue, strikeCue = TrapSpringCue,
                onHit = (h, t, r) => { if (r == HitResult.Hit && t is Fighter v) v.Poison(F(2.4), PoisonPerTick, h.Owner); },
                onEnd = h => { if (h.Struck) SpawnMist(h.Owner, TrapMist, h.Centre.x); },      // the mist even when the thorns were guarded
            };

            Tornado = new HazardDef
            {
                id = PetalTornadoId, telegraphFrames = 6, strikeFrames = F(3.2), tickFrames = F(0.22), size = new Vector2(2f * M(80), M(440)),
                drift = new Vector2(M(260), 0f), wallSlack = M(60),
                hit = new HitWindow { dmg = Dmg(3), level = HitLevel.Unblockable, kb = new Vector2(0.9f, 0.8f), stun = 9, hitstop = 2, shake = 0.04f, fixedDamage = true },
                telegraphCue = NoneCue, strikeCue = TornadoCue, strikeFollows = true,
            };

            DiveRing = Blast(AerialDiveId + ".ring", 2f * M(150), M(220), Dmg(16), HitLevel.Mid, new Vector2(2.6f, 1.6f), 28, knockdown: true);
            LotusFinish = Blast(LotusBindId + ".finish", 1.4f, 2.4f, Dmg(36), HitLevel.Unblockable, new Vector2(2.2f, 2.0f), 30, knockdown: true);
            LotusCollapse = Blast(PetalBurstId + ".lotus", 1.4f, 2.4f, Dmg(40), HitLevel.Unblockable, new Vector2(2.2f, 2.4f), 30, knockdown: true);
            HomeBurst = Blast(PetalBurstId + ".home", 2f * M(240), M(280), Dmg(10), HitLevel.Mid, new Vector2(2.4f, 1.2f), 22, knockdown: false);
            ShiftPush = Blast(P + "shift.push", 2f * M(300), 2.6f, 0, HitLevel.Unblockable, new Vector2(M(700), 0.8f), F(0.3), knockdown: false);
            CloneCut = Blast(MirrorClonesId + ".cut", 1.3f, 1.8f, Mathf.Max(1, Mathf.RoundToInt(Dmg(5) * 0.6f)), HitLevel.Mid, new Vector2(0.9f, 0f), 16,
                knockdown: false);
        }

        static ProjectileDef DartDef(string id, double js, int poisonFrames) => new()
        {
            id = id,
            hit = new HitWindow { dmg = Dmg(js), level = HitLevel.Mid, kb = new Vector2(0.5f, 0f), stun = 14, hitstop = 3, shake = 0.04f, fixedDamage = true },
            speed = M(1150), gravityScale = GravityScale(M(120)), radius = 0.12f, lifeFrames = F(1.2), maxHits = 1,
            flightCue = DartFlightCue, hitCue = DartHitCue, endCue = DartEndCue,
            onHit = (p, t, r) => { if (r == HitResult.Hit && t is Fighter v) v.Poison(poisonFrames, PoisonPerTick, p.Owner); },
        };

        static HazardDef StormDef(string id, int warn, int strike, System.Action<Hazard> onEnd) => new()
        {
            id = id, telegraphFrames = warn, strikeFrames = strike, tickFrames = F(0.25), size = new Vector2(2f * M(120), M(300)),
            hit = new HitWindow { dmg = Dmg(3), level = HitLevel.Unblockable, kb = new Vector2(1.1f, 0.6f), stun = 8, hitstop = 2, shake = 0.04f, fixedDamage = true },
            telegraphCue = StormMarkCue, strikeCue = StormColumnCue, strikeFollows = true, onEnd = onEnd,
        };

        static HazardDef MistDef(string id, float radius, int frames) => new()
        {
            id = id, telegraphFrames = 0, strikeFrames = frames, size = new Vector2(2f * radius, 1.1f), noHit = true, touch = MistTouch,
            telegraphCue = NoneCue, strikeCue = MistCue, strikeFollows = true,
        };

        static HazardDef Blast(string id, float width, float height, int dmg, HitLevel level, Vector2 kb, int stun, bool knockdown) => new()
        {
            id = id, telegraphFrames = 0, strikeFrames = 4, size = new Vector2(width, height),
            hit = new HitWindow
            {
                dmg = dmg, level = level, kb = kb, stun = stun, hitstop = dmg > 0 ? 7 : 2, shake = dmg > 0 ? 0.18f : 0.1f, knockdown = knockdown, heavy = dmg > 0,
                fixedDamage = true,
            },
            telegraphCue = NoneCue, strikeCue = NoneCue,
        };

        /// <summary>A projectile gravity scale for a pull of <paramref name="metresPerS2"/>.</summary>
        static float GravityScale(float metresPerS2) => metresPerS2 / Mathf.Max(0.01f, Mathf.Abs(Physics2D.gravity.y));

        // ---------------------------------------------------------------------------------------------- helpers
        /// <summary>Her target (Kage).</summary>
        static Fighter Foe(Fighter f) => f != null ? f.opponent : null;

        static float Roll(Fighter f) => f != null && f.ctx != null ? f.ctx.Random.Stream("boss/" + f.FighterId + "/akari").Value() : Random.value;

        /// <summary>The floor under her (the last height she stood at).</summary>
        static float Ground(Fighter f) { var d = AkariDirector.Of(f); return d != null ? d.GroundY : 0f; }

        static Vector2 Chest(Fighter v) => v.Pos + Vector2.up * (0.95f * BodyScaleOf(v));
        static float BodyScaleOf(Fighter v) => v != null && v.Character != null ? Mathf.Max(0.6f, v.Character.bodyScale) : 1f;

        /// <summary>A fan's tip (its glowing rim), from the painting when it is posed; else a point ahead of her chest.</summary>
        public static Vector2 FanTip(Fighter f, bool near)
        {
            var m = f != null && f.rig != null ? f.rig.Painting as IAkariFanPainting : null;
            if (m != null && m.FanLine(near, out _, out var outer)) return outer;
            return f != null ? f.Pos + new Vector2(f.facing * 0.6f, 1.1f) : Vector2.zero;
        }

        /// <summary>A fan's grip (where a returning blade or a petal goes home to).</summary>
        public static Vector2 FanGrip(Fighter f, bool near = false)
        {
            var m = f != null && f.rig != null ? f.rig.Painting as IAkariFanPainting : null;
            if (m != null && m.FanLine(near, out var inner, out _)) return inner;
            return f != null ? f.Pos + new Vector2(f.facing * 0.35f, 1.05f) : Vector2.zero;
        }

        static CueArgs Args(Fighter f, Vector2 dir = default, float seconds = 0f, Transform follow = null) =>
            new() { owner = f, dir = dir, scale = 1f, seconds = seconds, follow = follow };

        static void Play(string cue, Vector2 at, Fighter f, Vector2 dir = default, float seconds = 0f, Transform follow = null) =>
            EffectCues.Play(cue, at, Args(f, dir, seconds, follow));

        static void Float(Fighter f, string text, Color c, float scale = 0.9f)
        {
            if (f == null) return;
            KageGame.I?.Hud?.Float(f.Pos + Vector2.up * (2.4f * BodyScaleOf(f) / 1.4f + 0.2f), text, c, scale);
        }

        /// <summary>
        /// A point <paramref name="dist"/> from Kage on his rear (behind his back) or front, inside the stage; a wall there puts it on the other side.
        /// </summary>
        static Vector2 BesideFoe(Fighter f, bool rear, float dist)
        {
            var foe = Foe(f);
            if (foe == null) return f.Pos;
            float back = -foe.facing;
            float s = rear ? back : -back;
            float x = foe.Pos.x + s * dist;
            const float margin = 0.35f;
            if (x < f.StageLeft + margin || x > f.StageRight - margin) x = foe.Pos.x - s * dist;
            return new Vector2(Mathf.Clamp(x, f.StageLeft + margin, f.StageRight - margin), Ground(f));
        }

        /// <summary>Puts her at <paramref name="at"/> facing Kage: the trail and the soft-body history restart there (no smear across the stage).</summary>
        static void WarpTo(Fighter f, Vector2 at)
        {
            var foe = Foe(f);
            f.Warp(at, foe != null ? foe.Pos.x : float.NaN);
        }

        static void Spawn(Fighter f, ProjectileDef d, Vector2 from, Vector2 vel, bool requiem = false)
        {
            if (f == null || f.ctx == null) return;
            var p = Projectile.SpawnAimed(f.ctx, f, d, from, vel);
            if (requiem) AkariDirector.Of(f)?.RequiemSpawns.Add(p);
        }

        static Hazard Lay(Fighter f, HazardDef d, float x, float? y = null, int telegraph = -1, float dir = 1f)
        {
            if (f == null || f.ctx == null) return null;
            x = Mathf.Clamp(x, f.StageLeft, f.StageRight);
            return Hazard.Spawn(f.ctx, f, d, new Vector2(x, y ?? Ground(f)), telegraph >= 0 ? telegraph : d.telegraphFrames, dir);
        }

        /// <summary>The direction from <paramref name="from"/> at Kage's chest, turned by <paramref name="rad"/> (positive = up as she faces).</summary>
        static Vector2 Aim(Fighter f, Vector2 from, float rad = 0f, Vector2? at = null)
        {
            var foe = Foe(f);
            Vector2 target = at ?? (foe != null ? Chest(foe) : from + Vector2.right * f.facing);
            Vector2 d = target - from;
            if (d.sqrMagnitude < 1e-4f) d = Vector2.right * f.facing;
            d.Normalize();
            float side = d.x >= 0f ? 1f : -1f;
            return KMath.Rot(d, rad * Mathf.Rad2Deg * side);
        }

        // ---------------------------------------------------------------------------------------------- petal darts
        /// <summary>Poison Petals: three darts from the open rim, with jitter in the low, middle and high lanes.</summary>
        static void PetalVolley(Fighter f, bool second)
        {
            Vector2 from = FanTip(f, second);
            var foe = Foe(f);
            float dir = foe != null ? Mathf.Sign(foe.Pos.x - f.Pos.x) : f.facing;
            if (dir == 0f) dir = f.facing;
            foreach (float vy in new[] { -150f, 0f, 150f })
                Spawn(f, PoisonDart, from, new Vector2(dir * M(1150), M(vy + (Roll(f) - .5f) * 130f)));
            Play(PetalFlickCue, from, f, new Vector2(dir, 0f));
        }

        /// <summary>Shadow Flip: a pair of darts at Kage, ±.08 rad.</summary>
        static void FlipDarts(Fighter f)
        {
            Vector2 from = FanTip(f, false);
            foreach (float a in new[] { -0.08f, 0.08f }) Spawn(f, FlipDart, from, Aim(f, from, a) * M(1150));
            Play(PetalFlickCue, from, f, Aim(f, from));
        }

        /// <summary>Petal Rain: five darts across .9 rad, a downward fan aimed at Kage from the hang.</summary>
        static void PetalRain(Fighter f)
        {
            Vector2 from = (FanTip(f, false) + FanTip(f, true)) * 0.5f;
            for (int i = 0; i < 5; i++) Spawn(f, RainDart, from, Aim(f, from, -0.45f + 0.225f * i + (Roll(f) - .5f) * .16f) * M(1150));
            Play(PetalFlickCue, from, f, Aim(f, from));
        }

        /// <summary>Sky Petals: two darts at where Kage will be in the air (his flight projected over the darts' time), ±.07 rad.</summary>
        static void SkyDarts(Fighter f)
        {
            var foe = Foe(f);
            Vector2 from = FanTip(f, false);
            Vector2 at = foe != null ? Chest(foe) : from + Vector2.right * f.facing;
            if (foe != null && foe.rb != null)
            {
                float t = Vector2.Distance(from, at) / M(1150);
                Vector2 v = foe.rb.linearVelocity;
                at += v * t + (foe.Grounded ? Vector2.zero : 0.5f * Physics2D.gravity * (foe.rb.gravityScale * t * t));
            }
            foreach (float a in new[] { -0.07f, 0.07f }) Spawn(f, SkyDart, from, Aim(f, from, a, at) * M(1150));
            Play(PetalFlickCue, from, f, Aim(f, from, 0f, at));
        }

        /// <summary>The Requiem's aerial rain: eight darts .16 rad apart, 1.4 s poison.</summary>
        static void RequiemRain(Fighter f)
        {
            Vector2 from = (FanTip(f, false) + FanTip(f, true)) * 0.5f;
            for (int i = 0; i < 8; i++) Spawn(f, RequiemDart, from, Aim(f, from, (i - 3.5f) * 0.16f + (Roll(f) - .5f) * .11f) * M(1150), requiem: true);
            Play(PetalFlickCue, from, f, Aim(f, from));
        }

        // ---------------------------------------------------------------------------------------------- Returning Bloom
        sealed class BloomState { public Vector2 start; public bool back; public float reach = M(900); public IHittable struck; }

        /// <summary>The wind blade leaves the far fan at Kage, its aim clamped to ±.52 rad of level; one at a time.</summary>
        static void LaunchBloom(Fighter f)
        {
            if (f == null || f.ctx == null) return;
            var d = AkariDirector.Of(f);
            d?.KillBloom();
            Vector2 from = FanTip(f, false);
            Vector2 aim = Aim(f, from);
            float ang = Mathf.Clamp(Mathf.Atan2(aim.y, Mathf.Abs(aim.x)), -0.52f, 0.52f);
            float dir = aim.x >= 0f ? 1f : -1f;
            var p = Projectile.SpawnAimed(f.ctx, f, Bloom, from, new Vector2(dir * Mathf.Cos(ang), Mathf.Sin(ang)) * M(1700));
            // the Demon's blade turns at four fifths of its reach, on the beat she blinks behind him (ReturningBloomDemon)
            p.Tag = new BloomState { start = from, reach = M(900) * (Tier(f) >= 2 ? BloomDemonReach : 1f) };
            if (d != null) d.Bloom = p;
        }

        /// <summary>
        /// Out until 900 px, a hit, a wall or the floor; then home to her moving fan grip at 1500 px/s: harmless in phase I, still cutting from phase
        /// II (<see cref="BloomReturn"/>).
        /// </summary>
        static void SteerBloom(Projectile p)
        {
            var f = p.Owner;
            if (p.Tag is not BloomState s || f == null || f.state == FState.KO) { p.Kill(); return; }
            if (!s.back)
            {
                var b = p.Ctx.Bounds;
                bool far = (p.Position - s.start).sqrMagnitude >= s.reach * s.reach;
                bool wall = p.Position.x > b.Right + 0.3f || p.Position.x < b.Left - 0.3f;
                bool floor = p.Position.y < Ground(f) + 0.12f;
                if (far || wall || floor) s.back = true;
                if (!s.back) return;
            }
            if (Tier(f) >= 1)
            {
                var d = AkariDirector.Of(f);
                Vector2 way = FanGrip(f) - p.Position;
                var home = Projectile.SpawnAimed(p.Ctx, f, BloomReturn, p.Position, (way.sqrMagnitude > 1e-4f ? way.normalized : Vector2.right * -f.facing) * M(1500));
                home.Tag = s;
                if (d != null) d.Bloom = home;
                p.Kill();
                return;
            }
            p.Harmless = true;
            FlyHome(p, f);
        }

        static void SteerBloomHome(Projectile p)
        {
            if (p.Owner == null || p.Owner.state == FState.KO) { p.Kill(); return; }
            FlyHome(p, p.Owner);
        }

        static void FlyHome(Projectile p, Fighter f)
        {
            Vector2 grip = FanGrip(f);
            Vector2 to = grip - p.Position;
            if (to.sqrMagnitude < 0.45f * 0.45f)
            {
                Play(BloomCatchCue, grip, f);
                p.Kill();
                return;
            }
            p.Velocity = to.normalized * M(1500);
        }

        // ---------------------------------------------------------------------------------------------- the lotus seal and bind
        /// <summary>
        /// The seal at Kage at 1800 px/s (900 px reach). <paramref name="burst"/>: the Petal Burst's embedded one (no contact damage) whose hold is
        /// <paramref name="hold"/>.
        /// </summary>
        static void LaunchSeal(Fighter f, int hold, bool burst)
        {
            if (f == null || f.ctx == null) return;
            Vector2 from = (FanTip(f, false) + FanTip(f, true)) * 0.5f;
            var foe = Foe(f);
            float dir = foe != null ? Mathf.Sign(foe.Pos.x - f.Pos.x) : f.facing;
            if (dir == 0f) dir = f.facing;
            // level at chest height: a jump clears it
            Vector2 at = new(from.x, Ground(f) + 1.0f * BodyScaleOf(foe));
            var p = Projectile.SpawnAimed(f.ctx, f, burst ? BurstSeal : Seal, at, new Vector2(dir * M(1800), 0f));
            p.Tag = hold;
            var d = AkariDirector.Of(f);
            if (burst && d != null) d.BurstSpawns.Add(p);
        }

        /// <summary>The burst's seal binds by touch: a grounded, hittable Kage inside its circle.</summary>
        static void SteerBurstSeal(Projectile p)
        {
            var f = p.Owner;
            var foe = Foe(f);
            if (f == null || foe == null) return;
            p.Harmless = true;
            if (!foe.Grounded || !foe.HittableBy(Probe)) return;
            Vector2 c = Chest(foe);
            if (Mathf.Abs(c.x - p.Position.x) > p.Def.radius + 0.3f || Mathf.Abs(c.y - p.Position.y) > 0.9f) return;
            int hold = p.Tag is int h ? h : BindFrames;
            Bind(f, foe, hold, true);
            p.Kill();
        }

        /// <summary>Kage bound: the cage closes round him; how it ends is told to <see cref="BindEnded"/>.</summary>
        static void Bind(Fighter f, Fighter v, int frames, bool burst)
        {
            if (f == null || v == null || f.state == FState.KO) return;
            if (!v.TryBind(f, frames, (who, how) => BindEnded(f, who, how))) return;
            var d = AkariDirector.Of(f);
            if (d != null) { d.Bound = v; d.BoundFromBurst = burst; }
            Play(LotusCageCue, Chest(v), f, default, frames / 60f, v.transform);
            Float(v, "LOTUS PRISON", new Color(1f, 0.4f, 0.62f), 0.8f);
        }

        static void BindEnded(Fighter f, Fighter v, BindEnd how)
        {
            var d = AkariDirector.Of(f);
            bool burst = d != null && d.BoundFromBurst;
            if (d != null && d.Bound == v) d.Bound = null;
            switch (how)
            {
                case BindEnd.Expired:
                    // the petals contract and converge on him: the 36 knockdown where he stands (the burst's lotus collapses instead)
                    if (!burst)
                    {
                        Lay(f, LotusFinish, v.Pos.x, v.Pos.y);
                        Play(LotusConvergeCue, Chest(v), f);
                    }
                    break;
                case BindEnd.Broken:
                    Play(LotusScatterCue, Chest(v), f);
                    if (burst && d != null)
                    {
                        d.KillBurst(false);
                        if (f.state != FState.KO) f.Stagger(F(1.4));             // the burst's lotus broken: she reels 1.4 s
                    }
                    break;
                default:
                    Play(LotusScatterCue, Chest(v), f);
                    break;
            }
        }

        // ---------------------------------------------------------------------------------------------- Petal Burst
        // Each blade sweeps a succession of quadratic curves across the cast area. All
        // waypoints use the fight RNG and stay fixed for the duration of their pass.
        sealed class PetalState
        {
            public int index, recallAt, home, passStart, passFrames;
            public Vector2 start, control, end, recallFrom;
            public bool outbound = true, recalled;
        }

        static void BeginBurst(Fighter f, int first, int gap, int recall, int home)
        {
            var d = AkariDirector.Of(f);
            if (d == null) return;
            d.KillBurst(false);
            d.BurstActive = true;
            d.BurstLotusDone = false;
            d.BurstOriginX = f.Pos.x;
            d.BurstTargetX = Foe(f)?.Pos.x ?? f.Pos.x + f.facing * 2f;
            d.BurstFirst = first;
            d.BurstGap = gap;
            d.BurstRecall = recall;
            d.BurstHome = home;
        }

        static void StartPetalPass(Fighter f, AkariDirector d, PetalState s, Vector2 from, int now)
        {
            float direction = d.BurstTargetX >= d.BurstOriginX ? 1f : -1f;
            float x = s.outbound ? d.BurstTargetX : d.BurstOriginX;
            x += (s.outbound ? direction : -direction) * Mathf.Lerp(.35f, 1.55f, Roll(f));
            s.start = from;
            s.end = new Vector2(Mathf.Clamp(x, f.StageLeft, f.StageRight), d.GroundY + Mathf.Lerp(.35f, 2.2f, Roll(f)));
            s.control = new Vector2(Mathf.Lerp(from.x, s.end.x, Mathf.Lerp(.2f, .8f, Roll(f))),
                d.GroundY + Mathf.Lerp(.25f, 3.4f, Roll(f)));
            s.passStart = now;
            s.passFrames = Mathf.RoundToInt(Mathf.Lerp(38f, 67f, Roll(f)));
            s.outbound = !s.outbound;
        }

        static void LaunchPetal(Fighter f, int k)
        {
            var d = AkariDirector.Of(f);
            if (d == null || !d.BurstActive || f.ctx == null) return;
            Vector2 from = FanTip(f, k % 2 != 0);
            int moveFrame = d.BurstFirst + d.BurstGap * k;
            var state = new PetalState { index = k, recallAt = d.Now + d.BurstRecall - moveFrame, home = d.BurstHome };
            StartPetalPass(f, d, state, from, d.Now);
            var p = Projectile.SpawnAimed(f.ctx, f, BurstPetal, from, Vector2.zero);
            p.Tag = state;
            d.BurstSpawns.Add(p);
            Play(PetalLaunchCue, from, f, (state.control - from).normalized);
        }

        static void SteerPetal(Projectile p)
        {
            var f = p.Owner;
            if (p.Tag is not PetalState s || f == null || f.state == FState.KO) { p.Kill(); return; }
            var d = AkariDirector.Of(f);
            if (d == null || !d.BurstActive) { p.Kill(); return; }
            int now = d.Now;
            Vector2 target;
            if (now < s.recallAt)
            {
                if (now - s.passStart >= s.passFrames) StartPetalPass(f, d, s, p.Position, now);
                float u = Mathf.Clamp01((now - s.passStart + 1f) / s.passFrames);
                target = Vector2.Lerp(Vector2.Lerp(s.start, s.control, u), Vector2.Lerp(s.control, s.end, u), u);
            }
            else
            {
                if (!s.recalled) { s.recalled = true; s.recallFrom = p.Position; p.Harmless = true; }
                float t = Mathf.Clamp01((now - s.recallAt + 1) / (float)Mathf.Max(1, s.home));
                Vector2 grip = s.index % 2 == 0 ? FanGrip(f) : FanGrip(f, true);
                target = Vector2.Lerp(s.recallFrom, grip, KMath.Apply(Ease.InOutQuad, t));
                if (t >= 1f) { p.Kill(); return; }
            }
            float dt = Time.fixedDeltaTime * Mathf.Max(0.0001f, p.Ctx.Clock.ScaleFor(f));
            p.Velocity = (target - p.Position) / dt;
        }

        /// <summary>Each blade petal hits once, with a .28 s lockout shared by the whole volley.</summary>
        static bool PetalCanHit(Projectile p, IHittable t)
        {
            var d = AkariDirector.Of(p.Owner);
            if (d == null) return true;
            return !d.PetalHitAt.TryGetValue(t, out int at) || d.Now - at >= F(0.28);
        }

        /// <summary>The lotus 300 px over a bound Kage, collapsing after <paramref name="frames"/> for 40, unguardable, knockdown.</summary>
        static void FormLotus(Fighter f, int frames)
        {
            var d = AkariDirector.Of(f);
            var v = d?.Bound;
            if (d == null || v == null || !d.BoundFromBurst || !v.IsBound) return;
            d.LotusCollapseAt = d.Now + frames;
            Play(LotusFormCue, v.Pos + Vector2.up * M(300) * BodyScaleOf(f), f, default, frames / 60f, v.transform);
        }

        /// <summary>The home burst: all petals home and no bind left (the lotus did not collapse): a floral ring, 10 within 240 px.</summary>
        static void BurstHome(Fighter f)
        {
            var d = AkariDirector.Of(f);
            if (d == null) return;
            bool lotus = d.BurstLotusDone;
            d.KillBurst(true);
            if (lotus || d.Bound != null) return;
            Lay(f, HomeBurst, f.Pos.x);
            Play(BurstHomeCue, f.Pos, f);
        }

        /// <summary>The opening after a burst or the Requiem: the HUD says so and the fans drop.</summary>
        static void Opening(Fighter f)
        {
            Float(f, "OPENING", new Color(1f, 0.92f, 0.96f), 0.85f);
            Play(OpeningCue, f.Pos, f);
        }

        // ---------------------------------------------------------------------------------------------- storms, traps, mist, the tornado
        /// <summary>Petal Storm: a marked centre lane and staggered side lanes, with underground spikes in the last phases.</summary>
        static void LayStorms(Fighter f, int count, bool mist)
        {
            var foe = Foe(f);
            float x0 = foe != null ? foe.Pos.x : f.Pos.x + f.facing * 2f;
            int phase = PhaseOf(f);
            float side = Roll(f) < .5f ? -1f : 1f;
            for (int i = 0; i < count; i++)
            {
                float x = x0;
                if (i > 0) x += (i == 1 ? side : -side) * M(Mathf.Lerp(270f, 345f, Roll(f)));
                if (i > 0 && (x < f.StageLeft || x > f.StageRight)) continue;
                bool spike = phase >= 3 || (phase == 2 && i == 0);
                var column = spike ? RequiemStorm : mist ? StormMist : Storm;
                Lay(f, column, x, telegraph: column.telegraphFrames + 7 * i);
            }
        }

        /// <summary>Withered Bloom: three seals 110 px apart round Kage (±20 px), armed in .5 s; the old set withers first.</summary>
        static void LayTraps(Fighter f)
        {
            var d = AkariDirector.Of(f);
            d?.KillTraps();
            var foe = Foe(f);
            float x0 = foe != null ? foe.Pos.x : f.Pos.x + f.facing * 2f;
            for (int i = -1; i <= 1; i++)
            {
                float jitter = (Roll(f) * 2f - 1f) * M(20);
                var h = Lay(f, Trap, x0 + i * M(110) + jitter);
                if (h != null && d != null) d.Traps.Add(h);
            }
        }

        static void SpawnMist(Fighter f, HazardDef def, float x)
        {
            if (f == null || f.state == FState.KO) return;
            Lay(f, def, x);
        }

        /// <summary>Mist: a grounded, hittable fighter inside it has his poison refreshed to at least 1.2 s every .4 s he stays.</summary>
        static void MistTouch(Hazard h, Fighter v)
        {
            if (v == null || !v.Grounded || !v.HittableBy(Probe)) return;
            if (h.Tag is not Dictionary<Fighter, int> inside) h.Tag = inside = new Dictionary<Fighter, int>();
            inside.TryGetValue(v, out int n);
            inside[v] = ++n;
            if (n % F(0.4) == 1) v.Poison(F(1.2), PoisonPerTick, h.Owner);
        }

        /// <summary>Petal Tornado: one vortex at a time, released toward Kage.</summary>
        static void ReleaseTornado(Fighter f)
        {
            var d = AkariDirector.Of(f);
            if (d != null && d.Tornado != null && d.Tornado.Alive) d.Tornado.Kill();
            var foe = Foe(f);
            float dir = foe != null ? Mathf.Sign(foe.Pos.x - f.Pos.x) : f.facing;
            if (dir == 0f) dir = f.facing;
            var h = Lay(f, Tornado, f.Pos.x + dir * 0.7f, null, -1, dir);
            if (d != null) d.Tornado = h;
        }

        // ---------------------------------------------------------------------------------------------- the dive
        static void LockDive(Fighter f)
        {
            var d = AkariDirector.Of(f);
            var foe = Foe(f);
            if (d == null) return;
            d.DiveX = foe != null ? foe.Pos.x : f.Pos.x + f.facing * 2f;
            Play(DiveMarkCue, new Vector2(d.DiveX, Ground(f)), f, default, F(0.38) / 60f);
        }

        /// <summary>The dive: a controlled fall onto the locked x; the landing frame plays the landing move.</summary>
        static void DiveStep(Fighter f)
        {
            var d = AkariDirector.Of(f);
            if (d == null || f.rb == null) return;
            if (f.Grounded && f.moveFrame > 0) { f.StartMove(AerialDiveLand); return; }
            float vx = Mathf.Clamp((d.DiveX - f.Pos.x) * 7f, -7f, 7f);
            f.rb.linearVelocity = new Vector2(vx, -13f);
        }

        static void DiveLanding(Fighter f)
        {
            Lay(f, DiveRing, f.Pos.x, f.Pos.y);
            Play(DiveLandCue, f.Pos, f);
            GameFeel.Shake(0.22f);
        }

        // ---------------------------------------------------------------------------------------------- blinks and warps
        /// <summary>Marks blink <paramref name="k"/>'s destination (rear: behind Kage's back) with a petal imprint before she goes.</summary>
        static void MarkBlink(Fighter f, int k, bool rear)
        {
            var d = AkariDirector.Of(f);
            if (d == null) return;
            Vector2 at = BesideFoe(f, rear, M(120) * BodyScaleOf(f));
            d.Dest[Mathf.Clamp(k, 0, d.Dest.Length - 1)] = at;
            Play(ImprintCue, at, f, default, 0.6f);
        }

        // Cross over from her current side even when Kage turns between the two marks.
        static void MarkCrossover(Fighter f, int k)
        {
            var foe = Foe(f);
            MarkBlink(f, k, foe == null || (f.Pos.x - foe.Pos.x) * foe.facing >= 0f);
        }

        /// <summary>Blink <paramref name="k"/>: a thin silhouette smear where she was, and she is at its marked destination.</summary>
        static void BlinkHop(Fighter f, int k)
        {
            var d = AkariDirector.Of(f);
            Vector2 at = d != null ? d.Dest[Mathf.Clamp(k, 0, d.Dest.Length - 1)] : BesideFoe(f, k % 2 == 0, M(120));
            Play(VanishCue, f.Pos, f);
            WarpTo(f, at);
            Play(ArriveCue, at, f);
        }

        static void VanishHere(Fighter f) => Play(VanishCue, f.Pos, f);

        /// <summary>Smoke Step's exit: 150 px from Kage, behind him on a .55 roll; the exit glint.</summary>
        static void SmokeExit(Fighter f, int glint)
        {
            bool rear = Roll(f) < 0.55f;
            WarpTo(f, BesideFoe(f, rear, M(150)));
            Play(ArriveCue, f.Pos, f);
            Play(GlintCue, f.Pos, f, default, glint / 60f);
        }

        /// <summary>Utsusemi's pass: to 95 scaled px past Kage; with a wall there she retreats without the cut.</summary>
        static void UtsusemiPass(Fighter f, int frames)
        {
            var d = AkariDirector.Of(f);
            var foe = Foe(f);
            if (d == null || foe == null) return;
            float dir = Mathf.Sign(foe.Pos.x - f.Pos.x);
            if (dir == 0f) dir = f.facing;
            float x = foe.Pos.x + dir * M(95) * BodyScaleOf(f);
            if (x < f.StageLeft + 0.3f || x > f.StageRight - 0.3f)
            {
                f.StartMove(UtsusemiRetreat);
                return;
            }
            d.Dest[0] = new Vector2(x, Ground(f));
            d.GlideLeft = frames;
            Play(VanishCue, f.Pos, f);
        }

        static void UtsusemiGlide(Fighter f)
        {
            var d = AkariDirector.Of(f);
            if (d == null || f.rb == null || d.GlideLeft <= 0) return;
            f.rb.linearVelocity = new Vector2((d.Dest[0].x - f.Pos.x) * 60f / d.GlideLeft, f.rb.linearVelocity.y);
            d.GlideLeft--;
            Play(WakeCue, f.Pos, f);
        }

        static void UtsusemiArrive(Fighter f)
        {
            var d = AkariDirector.Of(f);
            if (d == null) return;
            WarpTo(f, d.Dest[0]);
        }

        /// <summary>Kawarimi: a hollow fan-shaped petal husk where she was.</summary>
        static void KawarimiHusk(Fighter f)
        {
            AkariShade.Make(f, AkariShade.Kind.Husk, f.Pos, f.facing, F(0.6), 0.45f);
            Play(VanishCue, f.Pos, f);
        }

        static void KawarimiReturn(Fighter f)
        {
            WarpTo(f, BesideFoe(f, true, M(110) * BodyScaleOf(f)));
            Play(ArriveCue, f.Pos, f);
        }

        /// <summary>Phantom Dash <paramref name="k"/>: the warning line from her through Kage to 170 px past him.</summary>
        static void MarkDash(Fighter f, int k)
        {
            var d = AkariDirector.Of(f);
            var foe = Foe(f);
            if (d == null || foe == null) return;
            float dir = Mathf.Sign(foe.Pos.x - f.Pos.x);
            if (dir == 0f) dir = f.facing;
            float to = Mathf.Clamp(foe.Pos.x + dir * M(170), f.StageLeft + 0.3f, f.StageRight - 0.3f);
            if (Mathf.Abs(to - foe.Pos.x) < 0.5f) to = Mathf.Clamp(foe.Pos.x - dir * M(170), f.StageLeft + 0.3f, f.StageRight - 0.3f);    // a wall: back the other way
            d.DashFrom[k % 3] = f.Pos.x;
            d.Dest[k % 3] = new Vector2(to, Ground(f));
            var mid = new Vector2((f.Pos.x + to) * 0.5f, Ground(f));
            EffectCues.Play(DashMarkCue, mid, new CueArgs { owner = f, scale = 1f, size = new Vector2(Mathf.Abs(to - f.Pos.x), M(210)), seconds = F(0.22) / 60f });
        }

        /// <summary>The dash: the marked path struck at once (210 px high, 7), her silhouette fading along it, and she is at its end.</summary>
        static void PhantomStrike(Fighter f, int k)
        {
            var d = AkariDirector.Of(f);
            if (d == null || f.ctx == null) return;
            float from = d.DashFrom[k % 3];
            Vector2 to = d.Dest[k % 3];
            float width = Mathf.Abs(to.x - from) + 0.6f;
            var def = new HazardDef
            {
                id = PhantomDashId, telegraphFrames = 0, strikeFrames = 3, size = new Vector2(width, M(210)),
                hit = new HitWindow { dmg = Dmg(7), level = HitLevel.Mid, kb = new Vector2(1.2f, 0.4f), stun = 20, hitstop = 6, shake = 0.12f, fixedDamage = true },
                telegraphCue = NoneCue, strikeCue = NoneCue,
            };
            Hazard.Spawn(f.ctx, f, def, new Vector2((from + to.x) * 0.5f, Ground(f)), 0);
            EffectCues.Play(DashTrailCue, new Vector2((from + to.x) * 0.5f, Ground(f)),
                new CueArgs { owner = f, scale = 1f, dir = new Vector2(Mathf.Sign(to.x - from), 0f), size = new Vector2(width, M(210)), seconds = 0.4f });
            Play(VanishCue, f.Pos, f);
            WarpTo(f, to);
        }

        // ---------------------------------------------------------------------------------------------- the husk and the copies
        static void SpawnDecoy(Fighter f, int life)
        {
            var d = AkariDirector.Of(f);
            if (d == null) return;
            d.KillDecoy();
            d.Decoy = AkariShade.Make(f, AkariShade.Kind.Decoy, f.Pos, f.facing, life, 0.5f);
            Play(VanishCue, f.Pos, f);
        }

        static bool DecoyBroken(Fighter f)
        {
            var d = AkariDirector.Of(f);
            return d == null || d.Decoy == null || d.Decoy.Broken;
        }

        /// <summary>False Opening's return: 120 px behind Kage (in front of him if a wall is there), facing him; the husk crumbles.</summary>
        static void FalseOpeningReturn(Fighter f)
        {
            var d = AkariDirector.Of(f);
            d?.KillDecoy();
            WarpTo(f, BesideFoe(f, true, M(120)));
            Play(ArriveCue, f.Pos, f);
        }

        /// <summary>Mirror of Petals: copies at -190 and +230 px from Kage (by his facing; a wall puts one on the other side), and she within 320.</summary>
        static void SpawnClones(Fighter f)
        {
            var d = AkariDirector.Of(f);
            var foe = Foe(f);
            if (d == null || foe == null) return;
            d.KillClones();
            int copies = PhaseOf(f) >= 3 ? 3 : 2;
            for (int i = 0; i < copies; i++)
            {
                Vector2 at = BesideFoe(f, i != 1, M(i == 0 ? 190 : i == 1 ? 230 : 310));
                var c = SplitCopy(f, d, at, F(7));
                c.Delay = 12 + 18 * i;
            }
            if (Mathf.Abs(f.Pos.x - foe.Pos.x) > M(320))
            {
                float side = Mathf.Sign(f.Pos.x - foe.Pos.x);
                WarpTo(f, new Vector2(Mathf.Clamp(foe.Pos.x + side * M(300), f.StageLeft + 0.3f, f.StageRight - 0.3f), Ground(f)));
            }
        }

        static AkariShade SplitCopy(Fighter f, AkariDirector d, Vector2 at, int life)
        {
            var c = AkariShade.Make(f, AkariShade.Kind.Clone, at, Mathf.Sign(Foe(f).Pos.x - at.x), life, 1f);
            d.Clones.Add(c);
            Play(CloneSplitCue, at, f);
            return c;
        }

        // A mirror answers each blink from the opposite flank. It gets one cut, then
        // retreats. All three dissolve before the aerial rain and safe-ground field.
        static void RequiemMirror(Fighter f)
        {
            var d = AkariDirector.Of(f);
            var foe = Foe(f);
            if (d == null || foe == null) return;
            bool akariInFront = (f.Pos.x - foe.Pos.x) * foe.facing > 0f;
            Vector2 at = BesideFoe(f, akariInFront, M(108));
            var c = SplitCopy(f, d, at, RequiemLeap - f.moveFrame);
            c.PrepareRequiemCut();
        }

        // ---------------------------------------------------------------------------------------------- the phase shifts and the Requiem
        static void ShiftBegin(Fighter f)
        {
            int p = PhaseOf(f);
            Float(f, PhaseNames[Mathf.Clamp(p, 0, PhaseNames.Length - 1)].ToUpperInvariant(), PhaseHigh[Mathf.Clamp(p, 0, 3)], 1.05f);
        }

        /// <summary>The shift's push: no damage, 700 px/s away within 300 px, .3 s of hit-stun (blocking or not).</summary>
        static void ShiftPushNow(Fighter f)
        {
            Lay(f, ShiftPush, f.Pos.x, f.Pos.y);
            Play(ShiftWaveCue, f.Pos, f);
            GameFeel.Shake(0.3f);
        }

        static void RequiemBegin(Fighter f)
        {
            var d = AkariDirector.Of(f);
            if (d != null) { d.KillRequiem(); d.RequiemActive = true; }
            if (f.move == Requiem)
            {
                Foe(f)?.PushFromPetalRain(f);
                if (f.ctx.Camera != null) f.ctx.Camera.FrameCrossing(f, RainSever + 40);
            }
            else Float(f, "THOUSAND PETAL REQUIEM", PhaseBase[3], 1.15f);
        }

        /// <summary>
        /// The storm field: a pale safe mark near Kage (±260 px, at least 200 px from a wall), radius-120 storms on a 216 px grid, none within 220 px
        /// of the mark; the gap is checked to stay open after the walls clamp the grid.
        /// </summary>
        static void RequiemField(Fighter f)
        {
            var d = AkariDirector.Of(f);
            var foe = Foe(f);
            if (d == null || f.ctx == null) return;
            float left = f.StageLeft, right = f.StageRight;
            float kx = foe != null ? foe.Pos.x : f.Pos.x;
            float safe = Mathf.Clamp(kx + (Roll(f) * 2f - 1f) * M(260), left + M(200), right - M(200));
            d.RequiemSafeX = safe;
            float r = M(120), grid = M(216), keep = M(220);
            int warn = RequiemStorm.telegraphFrames, strike = RequiemStorm.strikeFrames;
            for (float x = left + r; x <= right - r + 1e-3f; x += grid)
            {
                if (Mathf.Abs(x - safe) < keep) continue;
                var h = Lay(f, RequiemStorm, x);
                if (h != null) d.RequiemSpawns.Add(h);
            }
            EffectCues.Play(SafeMarkCue, new Vector2(safe, Ground(f)),
                new CueArgs { owner = f, scale = 1f, size = new Vector2(2f * (keep - r), 0.2f), seconds = (warn + strike) / 60f });
        }

        static void RequiemDone(Fighter f)
        {
            var d = AkariDirector.Of(f);
            if (d == null) return;
            d.ClearBloodSun();
            d.RequiemActive = false;
        }

        /// <summary>A phase opened (or the fight reset): everything she left out is cleared.</summary>
        public static void EnterPhase(Fighter f, int index)
        {
            var d = AkariDirector.Of(f);
            d?.Cleanup(index);
            if (f == null) return;
            int p = Mathf.Clamp(index, 0, 3);
            f.fxMain = PhaseBase[p];
            f.fxCore = PhaseHigh[p];
            f.fxDark = PhaseDark[p];
            if (f.rig != null && f.rig.Painting is AkariPsbMotion paint) paint.DressForPhase(p);
            // her standing aura (drawing only, so only where the fight is shown): the phase's silhouette; a shift's move draws the transition
            if (f.PresentsCombat) AkariAura.Attach(f, p);
        }
    }

    /// <summary>
    /// Akari's fight-time bookkeeping (one per Akari, in her fight's late tick): the one-at-a-time rules (one returning blade, one trap set, one
    /// tornado), the petal volley and the lotus, the husk and the copies, the Requiem's spawns, and the cleanup when she falls, a phase opens or the
    /// move that owns something is cut short.
    /// </summary>
    public sealed class AkariDirector : ILateTick
    {
        static readonly Dictionary<Fighter, AkariDirector> All = new();

        public readonly Fighter Akari;
        readonly FightContext _ctx;

        /// <summary>The fight frame now.</summary>
        public int Now => _ctx != null ? _ctx.Clock.Frame : 0;
        /// <summary>The floor she last stood on.</summary>
        public float GroundY;

        // blinks, warps, the dash and the glide
        public readonly Vector2[] Dest = new Vector2[4];
        public readonly float[] DashFrom = new float[3];
        public int GlideLeft;
        public float DiveX;

        // one at a time
        public Projectile Bloom;
        public Hazard Tornado;
        public readonly List<Hazard> Traps = new();
        public readonly List<Hazard> SkyCuts = new();

        // the bind and the petal burst
        public Fighter Bound;
        public bool BoundFromBurst;
        public bool BurstActive, BurstLotusDone;
        public float BurstOriginX, BurstTargetX;
        public int BurstFirst, BurstGap, BurstRecall, BurstHome;
        public int LotusCollapseAt = -1;
        public readonly List<Projectile> BurstSpawns = new();
        public readonly Dictionary<IHittable, int> PetalHitAt = new();

        // the husk and the copies
        public AkariShade Decoy;
        public readonly List<AkariShade> Clones = new();
        /// <summary>Every shade of hers still standing (husks, the decoy, copies): ticked here, dismissed in the cleanup.</summary>
        public readonly List<AkariShade> Shades = new();

        // the Requiem
        public bool RequiemActive;
        internal readonly Vector2?[] RainLocks = new Vector2?[AkariFight.RainBeats.Length];
        internal AkariFight.RainPass RainPath;
        internal Fighter RainVictim;
        internal int RainContact;
        internal System.Action StopBloodSun;
        public float RequiemSafeX;
        public readonly List<Object> RequiemSpawns = new();

        /// <summary>Counts her cleanups (a phase opened, she fell): an effect bound to her ends when it changes (Vfx.AkariOwned).</summary>
        public int Epoch { get; private set; }

        // the strike cues' read of her move (WindupCue, ReleaseCue)
        MoveDef _strikeMove;
        int _strikeFrame = -1;

        AkariDirector(Fighter akari, FightContext ctx)
        {
            Akari = akari;
            _ctx = ctx;
            GroundY = akari != null ? akari.Pos.y : 0f;
            if (ctx != null) ctx.Events.Published += OnEvent;
        }

        /// <summary>The director of <paramref name="f"/>'s fight if there is one; never makes one (drawing code asks this).</summary>
        public static AkariDirector Peek(Fighter f)
        {
            if (f == null || f.ctx == null) return null;
            return All.TryGetValue(f, out var d) && d._ctx == f.ctx ? d : null;
        }

        /// <summary>A parry with her, either way round: the crisp spark at the clash.</summary>
        void OnEvent(CombatEvent e)
        {
            if (e.Type != CombatEventType.Parried || Akari == null) return;
            if (e.Source != Akari && e.Target != Akari) return;
            float away = e.Source == Akari ? Akari.facing : -Akari.facing;
            EffectCues.Play(AkariFight.ParryCue, e.Contact, new CueArgs { owner = Akari, scale = 1f, dir = new Vector2(away, 0.2f) });
        }

        /// <summary>The director of <paramref name="f"/>'s fight (made on first use, in its fight's late tick); null without a fight.</summary>
        public static AkariDirector Of(Fighter f)
        {
            if (f == null || f.ctx == null) return null;
            if (All.TryGetValue(f, out var d) && d._ctx == f.ctx) return d;
            Prune();
            d = new AkariDirector(f, f.ctx);
            All[f] = d;
            f.ctx.LateTicks.Add(d);
            return d;
        }

        static readonly List<Fighter> Dead = new();
        static void Prune()
        {
            Dead.Clear();
            foreach (var kv in All) if (kv.Key == null) Dead.Add(kv.Key);
            foreach (var k in Dead) All.Remove(k);
        }

        public void LateTick()
        {
            var f = Akari;
            if (f == null) return;
            if (f.Grounded && !(RequiemActive && f.move == AkariFight.Requiem)) GroundY = f.Pos.y;
            if (f.state == FState.KO || f.health <= 0f) { Cleanup(-1); return; }
            DriveStrikes(f);

            // the move that owns it was cut short (an interruption, a parry): the blade, the volley, the Requiem's storms and darts go with it
            string id = f.IsAttacking ? f.move.id : null;
            if (Bloom != null && (id != AkariFight.ReturningBloomId || !Bloom.Alive)) KillBloom();
            if (BurstActive && id != AkariFight.PetalBurstId) KillBurst(false);
            if (RequiemActive && id != AkariFight.RequiemId) KillRequiem();
            if (RequiemActive && f.move == AkariFight.Requiem) AkariFight.FlyRain(f, this);
            if (RainVictim != null && (!RequiemActive || RainVictim.state is not (FState.Hitstun or FState.Idle) || RainVictim.IsGuarding))
                RainVictim = null;
            if (id != AkariFight.FoldingSkyId && SkyCuts.Count > 0)
            {
                foreach (var h in SkyCuts) if (h != null && h.Alive) h.Kill();
                SkyCuts.Clear();
            }

            // the burst's lotus collapses on a still-bound Kage
            if (LotusCollapseAt >= 0 && Now >= LotusCollapseAt)
            {
                LotusCollapseAt = -1;
                var v = Bound;
                if (v != null && v.IsBound && BoundFromBurst)
                {
                    v.ReleaseBind(BindEnd.Cancelled);
                    BurstLotusDone = true;
                    if (_ctx != null) Hazard.Spawn(_ctx, f, AkariFight.LotusCollapse, new Vector2(v.Pos.x, v.Pos.y), 0);
                    EffectCues.Play(AkariFight.LotusCollapseCue, v.Pos + Vector2.up * 1.2f, new CueArgs { owner = f, scale = 1f });
                }
            }

            // the husks and the copies (each counts its own life in fight frames)
            for (int i = Shades.Count - 1; i >= 0; i--)
            {
                var s = Shades[i];
                if (s == null || s.Gone) { if (s != null) s.Release(); Shades.RemoveAt(i); continue; }
                s.Tick();
            }
            if (Decoy != null && Decoy.Gone && !Decoy.Broken) Decoy = null;
            Clones.RemoveAll(c => c == null || c.Gone);
            Traps.RemoveAll(h => h == null || !h.Alive);
            BurstSpawns.RemoveAll(o => o == null || !o.Alive);
            RequiemSpawns.RemoveAll(o => o == null);
        }

        /// <summary>
        /// The strike's beats from the move's authored hit windows, once each in fight frames (hit-stop holds the frame, a new move starts over):
        /// the wind-up glint at the pivot of each fan a window strikes with, <see cref="AkariFight.WindupLead"/> frames before it (fewer when the
        /// window follows another closely, none under 3: Thousand Cuts' later cuts get no glint), and the release flash at each fan's edge on the
        /// window's first frame. Each cue carries its window, so its player knows the hand and the weight.
        /// </summary>
        void DriveStrikes(Fighter f)
        {
            if (!f.IsAttacking || f.move.hits.Count == 0) { _strikeMove = null; _strikeFrame = -1; return; }
            var m = f.move;
            int fr = f.moveFrame;
            int prev = m == _strikeMove ? _strikeFrame : -1;
            _strikeMove = m;
            _strikeFrame = fr;
            if (fr <= prev) return;
            foreach (var w in m.hits)
            {
                int before = 0;
                foreach (var o in m.hits) if (o != w && o.to < w.from) before = Mathf.Max(before, o.to);
                int lead = Mathf.Min(AkariFight.WindupLead, w.from - before - 2);
                bool windup = lead >= 3 && w.from - lead > prev && w.from - lead <= fr;
                bool release = w.from > prev && w.from <= fr;
                if (!windup && !release) continue;
                // One phase flourish per heavy window, including when both fans swing together.
                if (release && (w.heavy || w.knockdown))
                {
                    bool wheel = m.id is AkariFight.DemonReelId or AkariFight.NightParadeId;
                    EffectCues.Play(wheel ? AkariFight.HellwheelCue : AkariFight.PhaseCutCue,
                        f.Pos + new Vector2(f.facing * 1.16f, 1.18f),
                        new CueArgs { owner = f, dir = Vector2.right * f.facing, scale = 1f, window = w });
                }
                Vfx.AkariHands(w, out bool far, out bool near);
                // the hanafubuki pass: one blossom storm per window, at the edge of the fan that strikes (the far one when both do)
                if (release)
                    EffectCues.Play(AkariFight.HanafubukiCue, AkariFight.FanTip(f, !far && near),
                        new CueArgs { owner = f, dir = Vector2.right * f.facing, scale = 1f, window = w });
                for (int hand = 0; hand < 2; hand++)
                {
                    bool n = hand == 1;
                    if (n ? !near : !far) continue;
                    Vector2 grip = AkariFight.FanGrip(f, n), tip = AkariFight.FanTip(f, n);
                    var args = new CueArgs { owner = f, scale = 1f, window = w, dir = tip - grip, seconds = Mathf.Max(lead, 1) / 60f };
                    if (windup) EffectCues.Play(AkariFight.WindupCue, grip, args);
                    if (release) EffectCues.Play(AkariFight.ReleaseCue, tip, args);
                }
            }
        }

        // ---- the clearing
        public void KillBloom()
        {
            if (Bloom != null && Bloom.Alive) Bloom.Kill();
            Bloom = null;
        }

        public void KillTraps()
        {
            foreach (var h in Traps) if (h != null && h.Alive) h.Kill();
            Traps.Clear();
        }

        public void KillDecoy()
        {
            if (Decoy != null) Decoy.Dismiss(false);
            Decoy = null;
        }

        public void KillClones()
        {
            foreach (var c in Clones) if (c != null) c.Dismiss(false);
            Clones.Clear();
        }

        /// <summary>Ends the volley: <paramref name="homed"/> when it ended as designed (the home burst), else a cancel that also lets a burst bind go.</summary>
        public void KillBurst(bool homed)
        {
            foreach (var p in BurstSpawns) if (p != null && p.Alive) p.Kill();
            BurstSpawns.Clear();
            PetalHitAt.Clear();
            BurstActive = false;
            LotusCollapseAt = -1;
            if (!homed && Bound != null && BoundFromBurst && Bound.IsBound) Bound.ReleaseBind(BindEnd.Cancelled);
        }

        internal void ClearBloodSun()
        {
            StopBloodSun?.Invoke();
            StopBloodSun = null;
        }

        public void KillRequiem()
        {
            RainPath = default;
            System.Array.Clear(RainLocks, 0, RainLocks.Length);
            RainVictim = null;
            ClearBloodSun();
            if (RequiemActive) KillClones();
            foreach (var o in RequiemSpawns)
            {
                if (o is Hazard h && h != null && h.Alive) h.Kill();
                else if (o is Projectile p && p != null && p.Alive) p.Kill();
            }
            RequiemSpawns.Clear();
            RequiemActive = false;
        }

        /// <summary>
        /// Clears everything she owns: projectiles, hazards, the bind, the husk and the copies. <paramref name="phase"/> ≥ 0: a phase opened. -1: she fell.
        /// </summary>
        public void Cleanup(int phase)
        {
            RainVictim = null;
            ClearBloodSun();
            var f = Akari;
            if (_ctx != null)
            {
                foreach (var p in new List<Projectile>(_ctx.Projectiles)) if (p != null && p.Owner == f) p.Kill();
                foreach (var h in new List<Hazard>(_ctx.Hazards)) if (h != null && h.Owner == f) h.Kill();
                foreach (var v in _ctx.Fighters) if (v != null && v.IsBound && v.BoundBy == f) v.ReleaseBind(BindEnd.Cancelled);
            }
            Bloom = null; Tornado = null;
            SkyCuts.Clear();
            Traps.Clear(); BurstSpawns.Clear(); RequiemSpawns.Clear(); PetalHitAt.Clear();
            BurstActive = false; RequiemActive = false; LotusCollapseAt = -1; Bound = null;
            KillDecoy();
            KillClones();
            foreach (var s in Shades) if (s != null) { s.Dismiss(false); s.Release(); }
            Shades.Clear();
            Epoch++;
            _strikeMove = null;
            _strikeFrame = -1;
        }
    }
}
