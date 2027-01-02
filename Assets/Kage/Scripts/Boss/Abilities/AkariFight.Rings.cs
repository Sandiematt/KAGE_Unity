using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Akari's rings once they have left her hands: Gold ones that fly, Pink ones that come back, Purple ones that hang and strike on a beat, the saw, the red wave, the contest, the cage and the
    /// ten of the judgment. All of them are <see cref="Projectile"/>s of hers, so they go through his whole defence, and all but the red ones can be parried
    /// (<see cref="ProjectileDef.parryable"/>). One that is parried is spent and costs her posture. Each knows the frame it means to strike on (<see cref="Flight.beat"/>), which is written in
    /// her director's book, so that no two of them ask for a parry at once (AkariFight.Fair.cs).
    /// </summary>
    public static partial class AkariFight
    {
        public static ProjectileDef VolleyMid, VolleyHigh, VolleyPink, OrbitMid, OrbitHigh, OrbitLow, CyclonePink, Wave, SnareRing, NodeRing, CrossRing, LockRing, Saw, PulseRing, TenthRing;
        public static readonly ProjectileDef[] BeatRings = new ProjectileDef[9];
        public static HazardDef ShiftWave, HeartBlast, StarBlast;

        /// <summary>The share of her posture bar one parried ring costs her. A melee parry inside a string costs her about twice as much.</summary>
        public const float PostureOfARing = 0.08f;

        // ---------------------------------------------------------------------------------------------- what they are
        static void BuildRings()
        {
            VolleyMid = Shot(BackflipVolleyId, HitLevel.Mid, 4, 0.5f, 14, 0.24f);
            VolleyHigh = Shot(BackflipVolleyId, HitLevel.High, 4, 0.5f, 14, 0.24f);
            VolleyPink = Shot(BackflipVolleyId, HitLevel.Mid, 5, 0.6f, 14, 0.26f);
            OrbitMid = Shot(ReturningOrbitId, HitLevel.Mid, 5, 0.6f, 14, 0.26f);
            OrbitHigh = Shot(ReturningOrbitId, HitLevel.High, 5, 0.6f, 14, 0.26f);
            OrbitLow = Shot(ReturningOrbitId, HitLevel.Low, 5, 0.6f, 14, 0.26f);
            CyclonePink = Shot(OrbitCycloneId, HitLevel.Mid, 4, 0.5f, 12, 0.26f);
            SnareRing = Shot(PurpleSnareId, HitLevel.Mid, 5, 0.7f, 14, 0.26f);
            NodeRing = Shot(RingNodeBlitzId, HitLevel.Mid, 5, 0.7f, 14, 0.26f);
            CrossRing = Shot(IndependentCrossId, HitLevel.Mid, 5, 0.7f, 14, 0.26f);
            PulseRing = Shot(HannyasPrisonId, HitLevel.Mid, 4, 0.2f, 9, 0.26f);
            LockRing = Shot(RingLockId, HitLevel.Mid, 4, 0.9f, 8, 0.24f);
            Saw = Shot(RingSawId, HitLevel.Low, 6, 0.8f, 16, 0.38f);

            // the red wave: 0.7 m high, 9 m a second, 6.5 m far. Nothing but a jump or a dash gets past it
            Wave = Shot(CrimsonWaveId, HitLevel.Unblockable, 9, 2.4f, 22, 0.18f);
            Wave.parryable = false;
            (Wave.hit.hitstop, Wave.hit.shake, Wave.hit.heavy) = (9, 0.26f, true);
            (Wave.speed, Wave.lifeFrames, Wave.groundWave) = (9f, Mathf.RoundToInt(6.5f / 9f * 60f), true);
            Wave.samples = new[] { new Vector2(0f, 0.18f), new Vector2(0f, 0.36f), new Vector2(0f, 0.52f) };

            // the ten: each leaves him on his feet, so that he is there for the next
            for (int n = 0; n < BeatRings.Length; n++)
            {
                BeatRings[n] = Shot(TenfoldJudgmentId, HitLevel.Mid, 4, 0.2f, 8, 0.30f);
                BeatRings[n].hit.keepsFeet = true;
            }
            TenthRing = Shot(TenfoldJudgmentId, HitLevel.Mid, 14, 3.0f, 26, 0.55f);
            (TenthRing.hit.heavy, TenthRing.hit.hitstop, TenthRing.hit.shake) = (true, 12, 0.5f);

            ShiftWave = Burst(P + "shift.wave", new Vector2(5.2f, 2.6f), 0, HitLevel.Unblockable, new Vector2(6.1f, 0.8f), 18, null);
            HeartBlast = Burst(HeartOfTenId, new Vector2(1f, 3.2f), 15, HitLevel.Unblockable, new Vector2(4.4f, 2.6f), 30, AkariRings.HeartBlast);
            (HeartBlast.hit.knockdown, HeartBlast.strikeFrames) = (true, 7);
            HeartBlast.canHit = (h, t) => t is not Fighter v || !OnIvory(h.Owner, v);
            HeartBlast.onHit = Struck;
            StarBlast = Burst(FallingStarId, StarBurst, 12, HitLevel.Unblockable, new Vector2(2.4f, 3.0f), 28, AkariRings.Cue(RingCue.Burst, RingTone.Crimson));
            StarBlast.onHit = Struck;
            // the mark goes with him from 24 to 40 of her move, which are twelve frames as she plays them, and lies still after that
            (StarBlast.hit.knockdown, StarBlast.endsWithMove, StarBlast.followFrames, StarBlast.telegraphCue) = (true, true, Mathf.RoundToInt((40 - 24) / PhaseRate[2]), AkariRings.Cue(RingCue.Mark, RingTone.Crimson));
        }

        /// <summary>A ring that flies. How fast and how far is up to its course (<see cref="Fly"/>).</summary>
        static ProjectileDef Shot(string id, HitLevel level, double js, float push, int stun, float radius) => new()
        {
            id = id,
            hit = new HitWindow
            {
                dmg = Dmg(js), level = level, kb = new Vector2(push, 0f), stun = stun, hitstop = 5, shake = 0.10f, fixedDamage = true,
                strikeVector = level switch { HitLevel.Low => StrikeVector.Low, HitLevel.High => StrikeVector.HighOverhead, _ => StrikeVector.Mid },
            },
            speed = 12f, radius = radius, lifeFrames = 600, maxHits = 99, ignoreBounds = true, parryable = true, steer = Fly, onHit = Met, canHit = MayStrike,
        };

        /// <summary>A burst has met him.</summary>
        static void Struck(Hazard h, IHittable t, HitResult r)
        {
            if (r == HitResult.Hit && t is Fighter v) Ring(h.Owner, RingCue.Hit, RingTone.Crimson, Chest(v), 0.3f, window: h.Def.hit);
        }

        /// <summary>A blow round a place, over in four frames.</summary>
        static HazardDef Burst(string id, Vector2 size, double js, HitLevel level, Vector2 kb, int stun, string cue) => new()
        {
            id = id, telegraphFrames = 0, strikeFrames = 4, size = size, telegraphCue = null, strikeCue = cue,
            hit = new HitWindow { dmg = js > 0 ? Dmg(js) : 0, level = level, kb = kb, stun = stun, hitstop = js > 0 ? 12 : 2, shake = js > 0 ? 0.5f : 0.12f, heavy = js > 0, fixedDamage = true },
        };

        // ---------------------------------------------------------------------------------------------- helpers
        /// <summary>Her target (Kage).</summary>
        static Fighter Foe(Fighter f) => f != null ? f.opponent : null;

        static float Roll(Fighter f) => f != null && f.ctx != null ? f.ctx.Random.Stream("boss/" + f.FighterId + "/akari").Value() : Random.value;

        /// <summary>The floor under her (the last height she stood at).</summary>
        static float Ground(Fighter f) => AkariDirector.Of(f)?.GroundY ?? 0f;

        static float ScaleOf(Fighter v) => v != null && v.Character != null ? Mathf.Max(0.6f, v.Character.bodyScale) : 1f;
        static Vector2 Chest(Fighter v) => v.Pos + Vector2.up * (1.05f * ScaleOf(v));
        static Vector2 Head(Fighter v) => v.Pos + Vector2.up * (1.5f * ScaleOf(v));
        /// <summary>A place given as the contract gives it: metres ahead of her feet, and up.</summary>
        static Vector2 At(Fighter f, Vector2 place) => f.Pos + new Vector2(f.facing * place.x, place.y);

        /// <summary>A moment of a ring, in the tone of what it does (<see cref="AkariRings"/>).</summary>
        static void Ring(Fighter f, RingCue cue, RingTone tone, Vector2 at, float seconds = 0f, Vector2 size = default, HitWindow window = null, Vector2 dir = default, Transform follow = null) =>
            EffectCues.Play(AkariRings.Cue(cue, tone), at, new CueArgs { owner = f, dir = dir == default ? new Vector2(f.facing, 0f) : dir, scale = 1f, seconds = seconds, follow = follow, size = size, window = window });

        /// <summary>One of the set pieces. <paramref name="beat"/>: the ring of the judgment it is about, whose colour goes with it.</summary>
        static void Piece(Fighter f, string piece, Vector2 at, float seconds = 0f, Vector2 size = default, Transform follow = null, HitWindow window = null, int beat = -1, Vector2 dir = default)
        {
            if (beat >= 0 && AkariDirector.Peek(f) is { } d) d.BeatNow = beat;
            EffectCues.Play(piece, at, new CueArgs
            {
                owner = f, dir = dir == default ? new Vector2(f.facing, 0f) : dir, scale = 1f, seconds = seconds, follow = follow, size = size, window = window,
                tint = beat >= 0 ? AkariRings.Body(BeatTones[beat]) : null,
            });
        }

        /// <summary>A ring gathers at the hand that will send it, until this frame of the move.</summary>
        static void Gather(Fighter f, RingTone tone, int until) => Ring(f, RingCue.Tell, tone, At(f, new Vector2(0.3f, 1.2f)), f.TicksUntil(until) / 60f, follow: f.transform);

        static void Float(Fighter f, string text, Color c, float scale) => KageGame.I?.Hud?.Float(f.Pos + Vector2.up * (2.4f * ScaleOf(f) / Akari.BodyScale + 0.2f), text, c, scale);

        /// <summary>Lays a burst on the floor at <paramref name="x"/>.</summary>
        static Hazard Lay(Fighter f, HazardDef d, float x, int telegraph = 0) => f == null || f.ctx == null ? null :
            Hazard.Spawn(f.ctx, f, d, new Vector2(Mathf.Clamp(x, f.StageLeft, f.StageRight), Ground(f)), telegraph);

        /// <summary>Which side he is on, +1 right.</summary>
        static float Toward(Fighter f) => Foe(f) == null || Foe(f).Pos.x == f.Pos.x ? f.facing : Mathf.Sign(Foe(f).Pos.x - f.Pos.x);

        /// <summary>Round him and behind his back, this far from him. With a wall there she is on his other side.</summary>
        static void TurnRoundHim(Fighter f, float dist)
        {
            var foe = Foe(f);
            if (foe != null) f.Warp(new Vector2(BehindHim(f, foe, dist), Ground(f)), foe.Pos.x);
        }

        /// <summary>On the way there: her steps carry her past him, so that nobody sees her vanish. She is there as frame <paramref name="until"/> begins.</summary>
        static void GoRoundHim(Fighter f, float dist, int until)
        {
            var foe = Foe(f);
            if (foe == null || f.rb == null) return;
            float ticks = Mathf.Max(1f, f.TicksUntil(until));
            f.rb.linearVelocity = new Vector2((BehindHim(f, foe, dist) - f.rb.position.x) / (ticks * Time.fixedDeltaTime), f.rb.linearVelocity.y);
        }

        const float WallMargin = 0.35f;

        /// <summary>Behind his back, or before him where a wall leaves no room there.</summary>
        static void ChooseSide(Fighter f, float dist)
        {
            var (d, foe) = (AkariDirector.Of(f), Foe(f));
            if (d == null || foe == null) return;
            float x = foe.Pos.x - foe.facing * dist;
            d.RoundSide = x < f.StageLeft + WallMargin || x > f.StageRight - WallMargin ? foe.facing : -foe.facing;
        }

        static float BehindHim(Fighter f, Fighter foe, float dist)
        {
            var d = AkariDirector.Of(f);
            float side = d != null && d.RoundSide != 0f ? d.RoundSide : -foe.facing;
            return Mathf.Clamp(foe.Pos.x + side * dist, f.StageLeft + WallMargin, f.StageRight - WallMargin);
        }

        // ---------------------------------------------------------------------------------------------- a ring in the air
        /// <summary>How a ring goes.</summary>
        public enum Course
        {
            /// <summary>Along the deck and on, whoever is there (the red wave).</summary>
            Runs,
            /// <summary>Through the place he stands, once (Gold).</summary>
            Straight,
            /// <summary>Past him, a moment's hang, and back through him to her wrist (Pink).</summary>
            Out, Hangs, Home,
            /// <summary>It circles her until it leaves.</summary>
            Circles,
            /// <summary>It hangs where it was left until its lock has closed, and then darts at him (Purple).</summary>
            Planted, Darts,
            /// <summary>Along the deck, on the spot, and back (the saw).</summary>
            Rolls, Grinds, RollsHome,
            /// <summary>Down the line of the contest, whatever he does, and there on its beat.</summary>
            Pours,
            /// <summary>One of the ten: it stands in the arch until it is time, and is on him on its beat.</summary>
            Beat,
        }

        /// <summary>What a ring in the air knows.</summary>
        public sealed class Flight
        {
            public RingTone tone;
            public Course course;
            /// <summary>How many of her ten it stands for.</summary>
            public int rings = 1;
            /// <summary>The frame of her time it means to strike on, and the one it leaves on. Below zero: none.</summary>
            public int beat = -1, leaves = -1;
            /// <summary>Which of the contest's five or of the judgment's ten.</summary>
            public int number;
            /// <summary>Where it turns round, or is over; which way it goes, +1 right; and how high it is to be when it is at him.</summary>
            public float turnsAt, side, height;
            /// <summary>Frames of the hang still to come, and frames since it went past him.</summary>
            public int hangs, past;
            /// <summary>Whom it has struck on the way out: on the way home it passes him.</summary>
            public IHittable struck;
            /// <summary>Where it stands on its circle round her, degrees.</summary>
            public float angle;
            /// <summary>It belongs to the cage.</summary>
            public bool caged;
        }

        /// <summary>Frames a ring takes to dart at him once its lock has closed: whoever raises his guard as the two rings meet has parried it.</summary>
        const int DartFrames = 4;
        /// <summary>Metres a Pink ring goes past him, the frames it hangs there, and from one pass through him to the next.</summary>
        const float PastHim = 1.6f;
        const int HangFrames = 12, ReturnsAfter = 30;
        /// <summary>The hand that waits for one coming home.</summary>
        static readonly Vector2 Wrist = new(0.55f, 1.35f);

        /// <summary>A ring leaves her: the picture rides it, and her director knows of it.</summary>
        static Projectile Launch(Fighter f, ProjectileDef d, Vector2 from, RingTone tone, RingCue look = RingCue.Flight, Vector2 size = default, bool home = false)
        {
            var director = AkariDirector.Of(f);
            if (director == null) return null;
            var p = Projectile.SpawnAimed(f.ctx, f, d, from, Vector2.zero);
            p.Tag = new Flight { tone = tone };
            director.Out.Add(p);
            // the lights of a planted one and of one that stands in the arch are asked for by whoever left it there
            if (look is not (RingCue.Plant or RingCue.Mark))
                Ring(f, look, tone, from, d.lifeFrames / 60f, size == default ? Vector2.one * (2f * d.radius) : size, d.hit, new Vector2(home ? Mathf.Sign(f.Pos.x - from.x) : Toward(f), 0f), p.transform);
            return p;
        }

        /// <summary>Every frame, before it moves: where its course takes it.</summary>
        static void Fly(Projectile p)
        {
            var f = p.Owner;
            var d = AkariDirector.Of(f);
            if (d == null || p.Tag is not Flight s || f.state == FState.KO) { p.Kill(); return; }
            var foe = Foe(f);
            float dt = Time.fixedDeltaTime;
            int left = s.beat - d.Now;
            switch (s.course)
            {
                case Course.Runs:
                    if ((p.Position.x - s.turnsAt) * s.side >= 0f || Gone(p)) Spend(p);
                    break;
                case Course.Straight:
                    if ((p.Position.x - s.turnsAt) * s.side >= 0f || Gone(p)) { Spend(p); break; }
                    Through(p, s, foe, left, 13f);
                    break;

                case Course.Out:
                    if ((p.Position.x - s.turnsAt) * s.side < 0f && !Gone(p)) { Through(p, s, foe, left, 13f); break; }
                    (s.course, s.hangs, p.Velocity, p.Harmless) = (Course.Hangs, HangFrames, Vector2.zero, true);
                    Ring(f, RingCue.Turn, s.tone, p.Position, HangFrames / 60f, Vector2.one * (2f * p.Def.radius), p.Def.hit, new Vector2(Mathf.Sign(f.Pos.x - p.Position.x), 0f), p.transform);
                    break;
                case Course.Hangs:
                    if (--s.hangs > 0) break;
                    // on its way home it is a new blow, and it means to be through him on a beat of its own
                    float way = foe != null ? Mathf.Abs(foe.Pos.x - p.Position.x) : 2f;
                    s.beat = d.Free(Mathf.Max(s.beat + ReturnsAfter, d.Now + Mathf.CeilToInt(way / 14f * 60f)));
                    d.Book(s.beat);
                    (s.side, s.height) = (Mathf.Sign(f.Pos.x - p.Position.x), p.Position.y);
                    var home = Launch(f, p.Def, p.Position, s.tone, home: true);
                    home.Tag = s;
                    (s.course, s.past) = (Course.Home, 0);
                    p.Kill();
                    break;
                case Course.Home:
                {
                    Vector2 hand = At(f, Wrist), to = hand - p.Position;
                    if (to.sqrMagnitude < 0.4f * 0.4f || ++s.past > 150)
                    {
                        Ring(f, RingCue.Catch, s.tone, hand, 0.25f, dir: new Vector2(-f.facing, 0f), follow: f.transform);
                        p.Kill();
                        break;
                    }
                    // level through him, if he still stands between it and her, and then up to her wrist
                    if (foe != null && Mathf.Abs(foe.Pos.x - p.Position.x) < Mathf.Abs(f.Pos.x - p.Position.x) && Through(p, s, foe, left, 14f)) break;
                    (p.Harmless, p.Velocity) = (false, to.normalized * 14f);
                    break;
                }

                case Course.Circles:
                    // it leaves from behind her, or it would be past him before it has begun
                    if (d.Now < s.leaves || (p.Position.x - f.Pos.x) * Toward(f) > 0.2f && d.Now < s.leaves + 40)
                    {
                        s.angle += 9f;
                        Vector2 round = f.Pos + new Vector2(Mathf.Cos(s.angle * Mathf.Deg2Rad) * 1.15f, 1.15f + Mathf.Sin(s.angle * Mathf.Deg2Rad) * 0.35f);
                        p.Velocity = (round - p.Position) / dt;
                        break;
                    }
                    SendPast(f, p, s);
                    break;

                case Course.Planted:
                    p.Velocity = Vector2.zero;
                    if (left > DartFrames) break;
                    if (foe == null || foe.state == FState.KO) { Spend(p); break; }
                    Vector2 at = Chest(foe) - p.Position;
                    s.course = Course.Darts;
                    p.Velocity = at.normalized * Mathf.Min(at.magnitude / ((Mathf.Max(0, left) + 1) * dt), 42f);
                    Ring(f, RingCue.Release, s.tone, p.Position, DartFrames / 60f, Vector2.one * (2f * p.Def.radius), p.Def.hit, p.Velocity.normalized, p.transform);
                    if (s.caged) Piece(f, AkariRings.PrisonPulse, p.Position, DartFrames / 60f, new Vector2(CageWidth, 2.4f), p.transform, p.Def.hit, dir: p.Velocity.normalized);
                    break;
                case Course.Darts:
                    p.Harmless = left > 0;          // not a frame before its beat
                    if (left < -5) Spend(p);
                    break;

                case Course.Rolls:
                    if ((p.Position.x - s.turnsAt) * s.side < 0f && !Gone(p)) { Through(p, s, foe, left, 7f); break; }
                    (s.course, s.hangs, p.Velocity) = (Course.Grinds, SawGrinds, Vector2.zero);
                    Ring(f, RingCue.Turn, s.tone, p.Position, SawGrinds / 60f, Vector2.one * (2f * p.Def.radius), p.Def.hit, follow: p.transform);
                    break;
                case Course.Grinds:
                    p.Harmless = !d.NoBeatNear(d.Now);          // who walks into it is struck, but not together with something else
                    if (--s.hangs > 0) break;
                    float back = foe != null ? Mathf.Abs(foe.Pos.x - p.Position.x) : 2f;
                    s.beat = d.Free(d.Now + Mathf.CeilToInt(back / 9f * 60f));
                    d.Book(s.beat);
                    (s.side, s.height) = (Mathf.Sign(f.Pos.x - p.Position.x), p.Position.y);
                    var wheel = Launch(f, p.Def, p.Position, s.tone, RingCue.Saw, home: true);
                    wheel.Tag = s;
                    (s.course, s.past) = (Course.RollsHome, 0);
                    p.Kill();
                    break;
                case Course.RollsHome:
                    float reach = f.Pos.x - p.Position.x;
                    if (Mathf.Abs(reach) < 0.6f || ++s.past > 150)
                    {
                        Ring(f, RingCue.Catch, s.tone, p.Position, 0.25f, follow: f.transform);
                        p.Kill();
                        break;
                    }
                    if (foe != null && Mathf.Abs(foe.Pos.x - p.Position.x) < Mathf.Abs(reach) && Through(p, s, foe, left, 9f)) break;
                    (p.Harmless, p.Velocity) = (false, new Vector2(Mathf.Sign(reach) * 9f, 0f));
                    break;

                case Course.Pours:
                    if (d.Now < s.leaves) { p.Velocity = Vector2.zero; break; }
                    p.Harmless = left > 0;
                    if (foe == null || left < -5 || Gone(p)) { Spend(p); break; }
                    // as he comes or goes it slows or quickens, so that it is there on its beat
                    if (left >= 0) p.Velocity = new Vector2(Mathf.Clamp((foe.Pos.x - p.Position.x) / ((left + 1) * dt), -26f, 26f), 0f);
                    // All five spawn together. Only the first pass sounds on spawn.
                    if (d.Now == s.leaves && s.number > 0 && f.PresentsCombat)
                        AkariRings.LockPass(f, p.Position, p.Velocity.magnitude);
                    break;

                case Course.Beat:
                    if (d.Now < s.leaves) { p.Velocity = Vector2.zero; break; }
                    // the clang, or the bell of the tenth, comes on the beat and not before
                    if (left == 0)
                        Piece(f, p.Def == TenthRing ? AkariRings.LastBell : AkariRings.BeatStrike, foe != null ? Chest(foe) : p.Position, 0.3f, Vector2.one * (2f * p.Def.radius), null, p.Def.hit, s.number,
                            p.Velocity.sqrMagnitude > 0.01f ? p.Velocity.normalized : Vector2.down);
                    if (foe == null || left < -3) { Spend(p); break; }
                    p.Harmless = left > 0;          // on its beat to the frame, whatever way it has come
                    if (left >= 0) p.Velocity = (Chest(foe) - p.Position) / ((left + 1) * dt);
                    break;
            }
        }

        /// <summary>
        /// On its way to him, at the height it was meant for. It is there on its beat and strikes on no frame before it, whether he stands, comes or goes: until it has to leave it hangs where it is, and
        /// then it is as quick as it must be. True while he is still before it; once it is past him it goes on as it was.
        /// </summary>
        static bool Through(Projectile p, Flight s, Fighter foe, int left, float pace)
        {
            float dt = Time.fixedDeltaTime, way = foe != null ? (foe.Pos.x - p.Position.x) * s.side : -1f;
            if (way <= 0f || left < 0)
            {
                (p.Harmless, p.Velocity) = (false, new Vector2(s.side * pace, 0f));
                return false;
            }
            p.Harmless = left > 1;
            p.Velocity = left > Mathf.CeilToInt(way / (pace * dt)) ? Vector2.zero : new Vector2(s.side * Mathf.Min(way / ((left + 1) * dt), 40f), (s.height - p.Position.y) / ((left + 1) * dt));
            return true;
        }

        /// <summary>Past the end of the road.</summary>
        static bool Gone(Projectile p) => p.Position.x > p.Ctx.Bounds.Right + 0.3f || p.Position.x < p.Ctx.Bounds.Left - 0.3f;

        /// <summary>It has missed him, and is gone.</summary>
        static void Spend(Projectile p)
        {
            if (p.Tag is Flight s) Ring(p.Owner, RingCue.End, s.tone, p.Position, 0.25f, dir: p.Velocity.sqrMagnitude > 0.01f ? p.Velocity.normalized : default);
            p.Kill();
        }

        /// <summary>Whether a ring may strike him now: not the one on its way home that he has met on its way out, not the tenth where the ground is Ivory, and none of the ten while he lies there.</summary>
        static bool MayStrike(Projectile p, IHittable t)
        {
            if (p.Tag is not Flight s) return true;
            if (s.course is Course.Home or Course.RollsHome && ReferenceEquals(s.struck, t)) return false;
            if (s.course == Course.Beat && t is Fighter v) return !(p.Def == TenthRing && OnIvory(p.Owner, v));
            return true;
        }

        /// <summary>
        /// A ring has met him. Turned aside it is spent, a Pink one before it can come back too, and it costs her posture. Whether he was hit or stopped it with his guard, one that goes by
        /// goes on.
        /// </summary>
        static void Met(Projectile p, IHittable t, HitResult r)
        {
            var f = p.Owner;
            if (f == null || p.Tag is not Flight s) return;
            var d = AkariDirector.Of(f);
            Ring(f, r switch { HitResult.Parried => RingCue.Parry, HitResult.Blocked => RingCue.Guard, _ => RingCue.Hit }, s.tone, p.Position, 0.3f, window: p.Def.hit, dir: p.Velocity.sqrMagnitude > 0.01f ? p.Velocity.normalized : default);
            if (r == HitResult.Parried)
            {
                if (s.course == Course.Beat) { BeatParried(f, s.number); return; }
                if (!InRequiem(f))
                {
                    f.AddPosture(f.PostureMax * PostureOfARing, t as Fighter, p.Def.id);
                    f.FlushGuardBreak();
                }
                if (s.course == Course.Pours) d.LockParried();
                if (s.caged) d.PulseParried();
                return;
            }
            if (r == HitResult.Hit) s.struck = t;
            // what does not come back is spent on him
            if (s.course is Course.Runs or Course.Straight or Course.Darts or Course.Pours or Course.Beat) p.Kill();
        }

        // ---------------------------------------------------------------------------------------------- Gold and Pink, thrown
        /// <summary>The frame of her time a ring thrown now would be on him at <paramref name="speed"/>, or the first after it that is free of other blows (<see cref="AkariDirector.Free"/>).</summary>
        static int Arrives(AkariDirector d, Vector2 from, float speed)
        {
            var foe = Foe(d.Akari);
            float way = foe != null ? Mathf.Max(0.3f, Mathf.Abs(foe.Pos.x - from.x)) : 3f;
            return d.Free(d.Now + Mathf.Max(5, Mathf.CeilToInt(way / speed * 60f)));
        }

        /// <summary>The height each ring is meant for.</summary>
        static float HeightOf(ProjectileDef ring) => ring.hit.level switch { HitLevel.High => 1.46f, HitLevel.Low => 0.34f, _ => 1.12f };

        static void ThrowGold(Fighter f, ProjectileDef def, Vector2 hand) => Send(f, def, At(f, hand), RingTone.Gold, Course.Straight);
        static void ThrowPink(Fighter f, ProjectileDef def, Vector2 hand) => Send(f, def, At(f, hand), RingTone.Pink, Course.Out);

        static void Send(Fighter f, ProjectileDef def, Vector2 from, RingTone tone, Course course)
        {
            var p = Launch(f, def, from, tone);
            if (p == null) return;
            var s = (Flight)p.Tag;
            s.course = course;
            Aim(f, p, s, course == Course.Out ? PastHim : 3.2f);
        }

        /// <summary>
        /// On its way through the place he stands, to be there on a free beat, and so many metres on. In a jump he is led: it goes as high as he will be.
        /// </summary>
        static void Aim(Fighter f, Projectile p, Flight s, float beyond)
        {
            var d = AkariDirector.Of(f);
            var foe = Foe(f);
            s.beat = Arrives(d, p.Position, 13f);
            d.Book(s.beat);
            float time = Mathf.Max(1, s.beat - d.Now) * Time.fixedDeltaTime;
            (s.side, s.height) = (Toward(f), Ground(f) + HeightOf(p.Def));
            if (foe != null && !foe.Grounded && foe.rb != null)
                s.height = Mathf.Max(s.height, foe.Pos.y + foe.rb.linearVelocity.y * time + 0.5f * foe.rb.gravityScale * time * time * Physics2D.gravity.y + 0.9f);
            s.turnsAt = Mathf.Clamp((foe != null ? foe.Pos.x : p.Position.x + s.side * 3f) + s.side * beyond, f.StageLeft - 0.2f, f.StageRight + 0.2f);
        }

        /// <summary>Orbiting Cyclone: a ring goes round her until this frame of the move, and then past him and home like the others.</summary>
        static void CircleHer(Fighter f, int until, float angle)
        {
            var p = Launch(f, CyclonePink, f.Pos + new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad) * 1.15f, 1.15f), RingTone.Pink);
            if (p == null) return;
            var s = (Flight)p.Tag;
            (s.course, s.angle, s.leaves, p.Harmless) = (Course.Circles, angle, AkariDirector.Of(f).Now + f.TicksUntil(until), true);
        }

        static void SendPast(Fighter f, Projectile p, Flight s)
        {
            (s.course, p.Harmless) = (Course.Out, false);
            Aim(f, p, s, PastHim);
        }

        // ---------------------------------------------------------------------------------------------- the red wave and the saw
        static void SendTheWave(Fighter f)
        {
            FaceHim(f);
            Vector2 from = new(f.Pos.x + f.facing * 1.0f, Ground(f));
            var d = AkariDirector.Of(f);
            if (d == null) return;
            var p = Launch(f, Wave, from, RingTone.Crimson, RingCue.Wave, new Vector2(0.9f, 0.7f));
            var s = (Flight)p.Tag;
            (s.course, s.rings, s.side, s.turnsAt) = (Course.Runs, 4, f.facing, from.x + f.facing * 6.5f);
            p.Velocity = new Vector2(f.facing * Wave.speed, 0f);
            d.RedUntil(d.Now + Wave.lifeFrames);
        }

        /// <summary>How long the saw grinds where it has stopped.</summary>
        const int SawGrinds = 22;

        static void BowlTheSaw(Fighter f)
        {
            FaceHim(f);
            var d = AkariDirector.Of(f);
            if (d == null) return;
            Vector2 from = new(f.Pos.x + f.facing * 0.9f, Ground(f) + Saw.radius);
            var p = Launch(f, Saw, from, RingTone.Pink, RingCue.Saw);
            var s = (Flight)p.Tag;
            (s.course, s.rings, s.beat) = (Course.Rolls, 5, Arrives(d, from, 7f));
            d.Book(s.beat);
            (s.side, s.height) = (f.facing, from.y);
            s.turnsAt = Mathf.Clamp(from.x + f.facing * 4.4f, f.StageLeft + 0.3f, f.StageRight - 0.3f);
            p.Velocity = new Vector2(f.facing * 7f, 0f);
        }

        // ---------------------------------------------------------------------------------------------- Purple: it hangs, and strikes on a beat
        /// <summary>Frames a Purple ring hangs before its lock has closed, and how many lie between two of one set.</summary>
        public const int LockCloses = 26, LockApart = 11;

        /// <summary>
        /// Leaves a ring in the air. Its lock closes on <paramref name="beat"/>, or on the first frame after it that no other blow of hers is near, and it is told so from the start: the lock
        /// that shrinks onto it is never wrong.
        /// </summary>
        static Projectile Plant(Fighter f, ProjectileDef def, Vector2 at, int beat, bool caged = false)
        {
            var d = AkariDirector.Of(f);
            if (d == null) return null;
            at.x = Mathf.Clamp(at.x, f.StageLeft - 0.1f, f.StageRight + 0.1f);
            var p = Launch(f, def, at, RingTone.Purple, RingCue.Plant);
            var s = (Flight)p.Tag;
            (s.course, s.beat, s.caged, p.Harmless) = (Course.Planted, d.Free(Mathf.Max(beat, d.Now + 20)), caged, true);
            d.Book(s.beat, caged);
            Ring(f, RingCue.Plant, RingTone.Purple, at, (s.beat - DartFrames - d.Now) / 60f, Vector2.one * (2f * def.radius), def.hit, new Vector2(Toward(f), 0f), p.transform);
            return p;
        }

        /// <summary>Suspended Snare: two rings on his way to her, 1.1 m apart, and three from the demon.</summary>
        static void PlantSnare(Fighter f)
        {
            var d = AkariDirector.Of(f);
            var foe = Foe(f);
            if (d == null || foe == null) return;
            int many = PhaseOf(f) >= 2 ? 3 : 2;
            float side = Toward(f), near = Mathf.Max(1.0f, Mathf.Abs(foe.Pos.x - f.Pos.x) - 0.7f - 1.1f * (many - 1));
            for (int i = 0; i < many; i++)          // the nearest to him first
                Plant(f, SnareRing, new Vector2(f.Pos.x + side * (near + 1.1f * (many - 1 - i)), Ground(f) + 1.15f + 0.35f * (i % 2)), d.Now + LockCloses + LockApart * i);
        }

        /// <summary>Ring-Node Blitz: one stays behind where a pass began. It strikes well after the pass is over.</summary>
        static void LeaveNode(Fighter f)
        {
            var d = AkariDirector.Of(f);
            if (d != null) Plant(f, NodeRing, f.Pos + new Vector2(-f.facing * 0.2f, 1.25f), d.Now + LockCloses + 8);
        }

        /// <summary>Independent Ring Cross: one on either side of him. They come after her two blows.</summary>
        static void PlantTheCross(Fighter f)
        {
            var d = AkariDirector.Of(f);
            var foe = Foe(f);
            if (d == null || foe == null) return;
            float side = Toward(f);
            Plant(f, CrossRing, new Vector2(foe.Pos.x + side * 1.3f, Ground(f) + 1.5f), d.Now + f.TicksUntil(44));
            Plant(f, CrossRing, new Vector2(foe.Pos.x - side * 1.3f, Ground(f) + 1.5f), d.Now + f.TicksUntil(56));
        }

        // ---------------------------------------------------------------------------------------------- the contest
        /// <summary>Ring Lock: five rings down one line at him. All are seen at once, and each leaves in time for its beat.</summary>
        static void PourTheLock(Fighter f)
        {
            var d = AkariDirector.Of(f);
            var foe = Foe(f);
            if (d == null || foe == null) return;
            FaceHim(f);
            d.BeginLock();
            int begun = d.Now - f.moveFrame;
            for (int i = 0; i < LockBeats.Length; i++)
            {
                var p = Launch(f, LockRing, At(f, new Vector2(1.02f + 0.06f * i, 1.20f)), RingTone.Gold);
                var s = (Flight)p.Tag;
                (s.course, s.number, s.beat, s.leaves, p.Harmless) = (Course.Pours, i, begun + LockBeats[i], begun + LockBeats[i] - 13, true);
                d.Book(s.beat);
            }
            Piece(f, AkariRings.LockPour, At(f, new Vector2(1.0f, 1.20f)), f.TicksUntil(LockBeats[LockBeats.Length - 1]) / 60f, new Vector2(Mathf.Abs(foe.Pos.x - f.Pos.x), 0.4f), f.transform, LockRing.hit);
        }

        // ---------------------------------------------------------------------------------------------- the cage
        /// <summary>Hannya's Prison: four rings lock round him where he stands. With a wall at his back it ends there.</summary>
        static void ShutHimIn(Fighter f)
        {
            var foe = Foe(f);
            if (foe == null || foe.state is FState.KO or FState.Ultimate) return;
            float half = CageWidth * 0.5f, left = f.StageLeft + half, right = f.StageRight - half;
            AkariDirector.Of(f)?.Shut(foe, left < right ? Mathf.Clamp(foe.Pos.x, left, right) : foe.Pos.x);
        }

        /// <summary>One ring of the cage lights its lock, and strikes inward on <paramref name="beat"/>. They take turns: high on one side, low on the other.</summary>
        internal static void Pulse(Fighter f, float centre, int n, int beat)
        {
            float side = n % 2 == 0 ? 1f : -1f;
            Plant(f, PulseRing, new Vector2(centre + side * CageWidth * 0.5f, Ground(f) + (n % 4 < 2 ? 1.55f : 0.95f)), beat, caged: true);
        }

        // ---------------------------------------------------------------------------------------------- the vault, the star, the heart
        /// <summary>Sky-Step Vault: where she begins and where she comes down, 2.6 m behind his back. Without the room there she comes down before him.</summary>
        static void PlanVault(Fighter f)
        {
            var d = AkariDirector.Of(f);
            var foe = Foe(f);
            if (d == null) return;
            FaceHim(f);
            float side = Toward(f), x = foe != null ? foe.Pos.x : f.Pos.x + side * 1.5f, to = Mathf.Clamp(x + side * 2.6f, f.StageLeft + 0.3f, f.StageRight - 0.3f);
            if (Mathf.Abs(to - x) < 1.0f) to = Mathf.Clamp(x - side * 2.6f, f.StageLeft + 0.3f, f.StageRight - 0.3f);
            (d.VaultFrom, d.VaultTo) = (f.Pos.x, to);
        }

        static void SkyStep(Fighter f, bool front)
        {
            if (!front) Piece(f, AkariRings.Leap, f.Pos, 0.3f);
            Ring(f, RingCue.Step, RingTone.Gold, f.Pos + new Vector2(f.facing * (front ? 0.25f : 0.05f), front ? 0f : 0.05f), 0.5f, new Vector2(0.7f, 0.2f));
        }

        /// <summary>Up two steps, down onto his head with the heel, and off it over him.</summary>
        static void FlyVault(Fighter f)
        {
            var d = AkariDirector.Of(f);
            if (d == null) return;
            var foe = Foe(f);
            float side = f.facing, him = foe != null ? foe.Pos.x : (d.VaultFrom + d.VaultTo) * 0.5f, t = f.MoveTime;
            // where the heel is when it is on his head: she hangs a step before him
            float over = him - side * 0.86f;
            if (t <= 20f) FlyTo(f, Mathf.Lerp(d.VaultFrom, him - side * 1.25f, Mathf.InverseLerp(9f, 20f, t)), Leap(0f, 1.9f, Mathf.InverseLerp(9f, 20f, t)));
            else if (t <= 28f) FlyTo(f, Mathf.Lerp(him - side * 1.25f, over, Mathf.InverseLerp(20f, 27f, t)), Mathf.Lerp(1.9f, 0.80f, Mathf.InverseLerp(20f, 28f, t)));
            else if (t <= 34f) FlyTo(f, Mathf.Lerp(over, Mathf.Lerp(over, d.VaultTo, 0.45f), Mathf.InverseLerp(28f, 34f, t)), Mathf.Lerp(0.80f, 1.70f, Mathf.Sin(Mathf.InverseLerp(28f, 34f, t) * Mathf.PI * 0.5f)));
            else FlyTo(f, Mathf.Lerp(Mathf.Lerp(over, d.VaultTo, 0.45f), d.VaultTo, Mathf.InverseLerp(34f, 42f, t)), Mathf.Lerp(1.70f, 0f, Mathf.Pow(Mathf.InverseLerp(34f, 42f, t), 1.6f)));
        }

        /// <summary>Falling Star: the place on the floor, red from the first frame. It goes with him, and then it lies still.</summary>
        static void MarkTheStar(Fighter f)
        {
            var d = AkariDirector.Of(f);
            if (d == null) return;
            d.Star = Lay(f, StarBlast, Foe(f) != null ? Foe(f).Pos.x : f.Pos.x, f.TicksUntil(54));
        }

        /// <summary>Up, over the mark, and down on it.</summary>
        static void FlyTheStar(Fighter f)
        {
            var d = AkariDirector.Of(f);
            // thrown up hard, over the top of it on 38, and down like a stone: she hangs there without ever standing still in the air
            float t = f.MoveTime, up = t <= 38f ? StarHeight * (1f - Mathf.Pow(1f - Mathf.InverseLerp(13f, 38f, t), 3f)) : StarHeight * (1f - Mathf.Pow(Mathf.InverseLerp(38f, 54f, t), 3.5f));
            if (d?.Star == null || t < 26f) { FlyTo(f, f.rb.position.x, up); return; }
            FlyTo(f, Mathf.MoveTowards(f.rb.position.x, d.Star.Centre.x, 0.28f), up);
        }

        /// <summary>Heart of Ten: the one floor that will be spared.</summary>
        static void OpenTheHeartsFloor(Fighter f) =>
            LayIvory(f, HeartSafeHalf, HeartSafeNear, HeartSafeFar, 60, HeartBlast.strikeFrames + 2);      // the blast goes by the fight's frames, however fast she plays the move

        /// <summary>
        /// Ivory ground: between <paramref name="near"/> and <paramref name="far"/> metres from him, clear of the walls and of her, until frame <paramref name="until"/> of the move
        /// and <paramref name="after"/> frames of the fight more.
        /// He gets there on foot.
        /// </summary>
        static void LayIvory(Fighter f, float half, float near, float far, int until, int after = 0)
        {
            var d = AkariDirector.Of(f);
            var foe = Foe(f);
            if (d == null || foe == null) return;
            float left = f.StageLeft + half + 0.1f, right = f.StageRight - half - 0.1f, off = Mathf.Lerp(near, far, Roll(f)), side = Roll(f) < 0.5f ? -1f : 1f;
            bool aloft = InRequiem(f);
            // how good a place is: as far from him as it should be, and on the ground no nearer to her than a step, for she stands there
            float Worth(float x) => Mathf.Min(Mathf.Abs(x - foe.Pos.x), near) + (aloft ? 0f : Mathf.Min(Mathf.Abs(x - f.Pos.x), half + 0.7f));
            float best = Mathf.Clamp(foe.Pos.x + side * off, left, right), other = Mathf.Clamp(foe.Pos.x - side * off, left, right);
            if (Worth(other) > Worth(best) + 0.05f) best = other;
            int lasts = f.TicksUntil(until) + after;
            (d.SafeX, d.SafeHalf, d.SafeUntil) = (best, half, d.Now + lasts);
            Ring(f, RingCue.Floor, RingTone.Ivory, new Vector2(best, Ground(f)), lasts / 60f, new Vector2(2f * half, 0.2f));
        }

        /// <summary>He stands on Ivory ground.</summary>
        public static bool OnIvory(Fighter f, Fighter v)
        {
            var d = AkariDirector.Peek(f);
            return d != null && v != null && d.Now <= d.SafeUntil && Mathf.Abs(v.Pos.x - d.SafeX) <= d.SafeHalf + 0.05f;
        }

        /// <summary>Everything ahead of her, from her hands to the end of the court.</summary>
        static void OpenTheHeart(Fighter f)
        {
            if (f.ctx == null) return;
            float from = f.Pos.x + f.facing * 0.3f, to = f.facing > 0f ? f.StageRight + 0.6f : f.StageLeft - 0.6f, width = Mathf.Abs(to - from);
            if (width < 0.2f) return;
            var blast = new HazardDef
            {
                id = HeartBlast.id, hit = HeartBlast.hit, strikeFrames = HeartBlast.strikeFrames, size = new Vector2(width, HeartBlast.size.y), telegraphCue = null, strikeCue = null, canHit = HeartBlast.canHit, onHit = Struck,
            };
            Hazard.Spawn(f.ctx, f, blast, new Vector2((from + to) * 0.5f, Ground(f)));
            Piece(f, AkariRings.HeartBlast, At(f, new Vector2(0.9f, 1.4f)), 0.7f, blast.size, null, blast.hit);
            GameFeel.Shake(0.5f);
        }
    }
}
