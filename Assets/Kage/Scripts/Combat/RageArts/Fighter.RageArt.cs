using System;
using System.Collections.Generic;
using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The core of the rage arts (<see cref="RageArt"/>): what starts one, what holds the fight while it plays, and what gives everything back.
    /// <list type="bullet">
    /// <item><b>The trigger</b> (<see cref="TryRagePress"/>): the Rage Art button, on the ground with a full Rage bar, a weapon that has an art whole in
    /// Kage's hands and a foe that stands in the fight. Without one of these the press does nothing. The plain starter and bare hands have no art.</item>
    /// <item><b>The bosses read it</b> (<see cref="OpenToRageArt"/>): a sub-boss or a boss turns the art aside unless it is reeling, thrown up, on the
    /// floor or committed to an attack as Kage starts. Then the Rage is spent and no art begins (<see cref="RageArtTurnedAside"/>).</item>
    /// <item><b>The held world</b>: <see cref="FightClock.SlowWorld"/> at 0 with Kage exempt (ADR-0002), until the finisher. A foe he strikes meanwhile is
    /// still seen to reel (<see cref="ArtLate"/>).</item>
    /// <item><b>A boss's phase</b> its health falls into meanwhile waits until the art is over: its scene, its wind and its entry move.</item>
    /// <item><b>The end</b> (<see cref="EndArt"/>): once, whatever ended it. Any other state than <see cref="FState.Ultimate"/> ends it
    /// (<see cref="SetState"/>), a story scene does (<see cref="FightContext.FightPaused"/>), and so does his removal (<see cref="ArtWatch"/>).</item>
    /// </list>
    /// </summary>
    public partial class Fighter
    {
        /// <summary>Frames a foe still reels when the world runs again and the finisher did not throw it.</summary>
        const int LetGoStun = 40;

        RageArt _art;
        ArtWatch _artWatch;
        bool _artWorld;                                     // this art holds the world
        CameraRig _artCamera;
        readonly List<Fighter> _artHeld = new();            // foes it has caught: they reel while the world stands still
        readonly List<(Fighter boss, Func<int, bool> was)> _artPhases = new();

        /// <summary>The rage art Kage is in, or null.</summary>
        public RageArt Art => _art;

        internal bool ArtShown => PresentsCombat;
        internal Hud ArtHud
        {
            get
            {
                if (!PresentsCombat) return null;
                if (ctx != null && ctx.Hud != null) return ctx.Hud;
                var hud = KageGame.I != null ? KageGame.I.Hud : null;
                return hud != null ? hud : null;                // never one that is destroyed but not yet null
            }
        }

        /// <summary>A fighter that can be struck by an art: in the fight, on its feet or not, and not knocked out.</summary>
        internal static bool ArtLive(Fighter f) => f != null && f.isActiveAndEnabled && f.state != FState.KO && f.health > 0f;

        /// <summary>He holds a weapon that has a rage art, whole and in his hands.</summary>
        public bool HasRageArt => isPlayer && CharacterId == KageCharacter.Id && !SwordBroken && !WeaponLeft && RageArt.Has(WeaponId);

        /// <summary>The Rage Art button would start his rage art now, or have it turned aside.</summary>
        public bool RageArtReady => HasRageArt && !TakashiAbilities.InVerdict(opponent) && meter >= 100f && Grounded && state is FState.Idle or FState.Walk or FState.Run or FState.Crouch && ArtTarget(opponent) && ArtHasTheFloor(opponent);

        /// <summary>
        /// The arts are staged on the stage's own floor, with him and his foe on it. On a stage with ledges neither may be on one: the bar stays full until both are down
        /// (ADR-0018). Always true on a stage without.
        /// </summary>
        bool ArtHasTheFloor(Fighter foe) => FloorLedge == null && SameFloor(foe);

        static bool ArtTarget(Fighter foe) => ArtLive(foe) && !foe.Pinned && foe.state is not (FState.Thrown or FState.Intro or FState.Victory);

        // =====================================================================================
        //  THE TRIGGER
        // =====================================================================================
        /// <summary>
        /// The Rage Art button, wherever a buffered press may play (<see cref="TryBuffered"/>): pressed at the end of a move or a landing it still counts for as long as
        /// any other press does. True when it is spent; one that finds nothing to start runs out by itself.
        /// </summary>
        bool TryRagePress()
        {
            if (_rageBuf > FairT.attackBuffer || !TryRageArt()) return false;
            _rageBuf = 99;
            return true;
        }

        /// <summary>Starts the art of the weapon in his hands if he may. True when the press is spent.</summary>
        bool TryRageArt()
        {
            if (_art != null || ctx == null || !Grounded || IsBound || !HasRageArt || meter < 100f || TakashiAbilities.InVerdict(opponent) || !ArtTarget(opponent) || !ArtHasTheFloor(opponent)) return false;
            var art = RageArt.For(WeaponId);
            if (art == null) return false;
            if (opponent.WouldTurnAside(this)) RageArtTurnedAside(opponent, art.Id);
            else StartArt(art, opponent);
            return true;
        }

        /// <summary>
        /// A boss begins an art of his own on a Kage he has caught (Takashi's Sovereign Eclipse). Everything round it is as in Kage's: the world is held but for him, and whatever ends it gives all of it back.
        /// False when it may not begin.
        /// </summary>
        internal bool CastArt(RageArt art, Fighter victim)
        {
            if (art == null || _art != null || ctx == null || ctx.FightPaused || state == FState.KO || !ArtTarget(victim) || !ArtHasTheFloor(victim)) return false;
            StartArt(art, victim);
            return true;
        }

        void StartArt(RageArt art, Fighter foe)
        {
            meter = 0f;
            _presses.Clear();
            SetState(FState.Ultimate);
            rig.SetSwordFront(true);
            rb.linearVelocity = Vector2.zero;
            if (Mathf.Abs(foe.Pos.x - Pos.x) > .01f) SetFacing(foe.Pos.x - Pos.x, true);
            _art = art;
            if (_artWatch == null) _artWatch = gameObject.AddComponent<ArtWatch>();
            _artWatch.of = this;
            HoldPhases();
            ctx.Clock.SlowWorld(0f, art.Total + 60, this);      // it runs out by itself, should nothing ever end the art
            _artWorld = true;
            if (!art.OwnTitles)
            {
                Guarded(() => { if (ArtHud is { } hud) hud.ArtBegins(art); });
                ArtSfx("art_cutin_freeze", SfxKind.Ultimate);
            }
            try { art.Start(this, foe); }
            catch (Exception e) { Debug.LogException(e, this); LeaveArt(true); }
        }

        /// <summary>One frame of the art (<see cref="Tick"/>).</summary>
        void ArtUpdate()
        {
            var art = _art;
            if (art == null) { SetState(FState.Idle); return; }
            foreach (var f in _artHeld)
                if (f != null && f.state == FState.Hitstun) f.stateFrame++;     // its pose goes on into the reel, though its world stands
            try
            {
                art.Step();
                if (_art != art) return;                                        // something in it has ended it
                if (art.Over) { LeaveArt(false); return; }
                // no gravity: this step takes him to where the art has him
                rb.gravityScale = 0f;
                rb.linearVelocity = (art.Feet() - rb.position) / Time.fixedDeltaTime;
            }
            catch (Exception e) { Debug.LogException(e, this); if (_art == art) LeaveArt(true); }
        }

        /// <summary>Ends the art and puts him back into the fight.</summary>
        void LeaveArt(bool cut)
        {
            EndArt(cut, true);
            bool deck = rb.position.y - Floor < .1f;
            rb.gravityScale = MotionT.gravity;
            rb.linearVelocity = Vector2.zero;
            if (state == FState.Ultimate) SetState(deck ? FState.Idle : FState.Air);
        }

        /// <summary>
        /// The art is over: the world, the camera, the HUD, the scene, the foe and his picture are given back. Safe to call at any time, and when there is
        /// none. <paramref name="fightGoesOn"/> false (a new round, his removal): a phase that waited is not played.
        /// </summary>
        void EndArt(bool cut, bool fightGoesOn)
        {
            var art = _art;
            if (art == null) return;
            _art = null;
            // First what the fight cannot go on without, and none of it can fail. Then the rest, each on its own: a fault in one keeps nothing else back.
            ArtWorldRuns();
            if (_artCamera != null) _artCamera.Give(this);
            _artCamera = null;
            Guarded(() => art.Stop(cut));
            if (!art.OwnTitles) Guarded(() => { if (ArtHud is { } hud) hud.ArtEnds(cut); });
            Guarded(() => ReleasePhases(fightGoesOn));
        }

        internal void Guarded(Action what)
        {
            try { what(); }
            catch (Exception e) { Debug.LogException(e, this); }
        }

        /// <summary>
        /// Every drawn frame, once everybody is drawn: a foe he has caught is seen to reel and to lose the white of the blow, though its world stands still.
        /// </summary>
        internal void ArtLate(float dt, float real)
        {
            if (_art == null) return;
            if (ctx != null && ctx.FightPaused) { LeaveArt(true); return; }      // a story scene has stopped the fight
            if (_artWorld)
                foreach (var f in _artHeld)
                {
                    if (f == null || f.state != FState.Hitstun || f.rig == null) continue;
                    if (f.BareRig) f.rig.SecondaryHeadless(dt);
                    else f.rig.Secondary(dt, Vector2.zero);
                    f.DrawSprites(dt, real);
                }
            try { _art.Drawn(dt, real); }
            catch (Exception e) { Debug.LogException(e, this); LeaveArt(true); }
        }

        /// <summary>The clip and exposure the art shows him in (<see cref="SpriteBridge"/>), or null.</summary>
        internal (SpriteClip, float)? ArtPicture(SpriteFighterSet set) => state == FState.Ultimate && _art != null ? _art.Picture(set) : null;

        internal void ArtCamera(float size, float x, float y, float pace)
        {
            var camera = PresentsCombat && ctx != null ? ctx.Camera : null;
            if (camera == null || camera.cam == null) return;
            _artCamera = camera;
            camera.Take(this, new Vector2(camera.ClampX(x, size * CameraRig.PullBack * Mathf.Max(.5f, camera.cam.aspect)), y), size, pace);
        }

        /// <summary>The world runs again, if this art holds it.</summary>
        internal void ArtWorldRuns()
        {
            if (!_artWorld) return;
            _artWorld = false;
            foreach (var f in _artHeld)
                if (f != null && f.state == FState.Hitstun) f._stun = Mathf.Min(f._stun, LetGoStun);
            _artHeld.Clear();
            if (ctx != null && ReferenceEquals(ctx.Clock.WorldExempt, this) && ctx.Clock.WorldScale < 1f) ctx.Clock.ResumeWorld();
        }

        // =====================================================================================
        //  WHAT AN ART DOES TO A FOE
        // =====================================================================================
        void ArtHolds(Fighter foe) { if (_artWorld && !_artHeld.Contains(foe)) _artHeld.Add(foe); }

        /// <summary>Out of any move, fall or hold of its own: it stands and reels, turned to Kage, for <paramref name="frames"/> frames.</summary>
        internal void ArtBind(Fighter foe, int frames)
        {
            foe.ReleaseBind(BindEnd.Cancelled);
            foe.Stagger(frames);
            float dx = Pos.x - foe.Pos.x;
            if (Mathf.Abs(dx) > .01f) foe.SetFacing(dx, true);
            ArtHolds(foe);
        }

        /// <summary>Puts a caught foe at a place while its world stands still.</summary>
        internal void ArtCarry(Fighter foe, Vector2 at)
        {
            foe.rb.position = at;
            foe.transform.position = new Vector3(at.x, at.y, foe.transform.position.z);
            foe.rb.linearVelocity = Vector2.zero;
        }

        HitInfo ArtHit(RageArt art, Fighter foe, int dmg, Vector2 kb, bool launch, Vector2 at, int stun) => new()
        {
            attacker = this, dmg = art.Weigh(this, foe, dmg), kb = kb, zone = HitZone.Body, contact = at, moveId = art.Id, window = -1,
            // heavy: no armour takes its reel away. The hold and the shake are the art's own.
            w = new HitWindow { dmg = dmg, level = HitLevel.Unblockable, kb = kb, stun = stun, knockdown = launch, heavy = true, sword = true, hitstop = 0, shake = 0f, radius = .12f },
        };

        void ArtTell(Fighter foe, in HitInfo info, HitResult result)
        {
            comboCount++;
            PublishHit(foe, info, result);
            foe.FlushGuardBreak();
            FlushGuardBreak();
            onHit?.Invoke(this, foe, info, result);
        }

        /// <summary>
        /// One blow of the art, straight to <see cref="ReceiveHit"/>: no guard, parry, counter or dodge, and no scaling by the combo, for the art is paid
        /// for. Before the finisher it leaves the last point. False when it did not touch.
        /// </summary>
        internal bool ArtBlow(RageArt art, Fighter foe, int dmg, Vector2 kb, bool launch, Vector2 at, int stun)
        {
            if (!ArtTarget(foe)) return false;
            bool spare = !art.Finished;
            var info = ArtHit(art, foe, dmg, kb, launch, at, stun);
            float floor = foe.healthFloor;
            foe._comboHits = foe._juggle = 0;
            foe.HitsTakenInARow = 0;                        // a boss's way out of a long combo is not a way out of an art
            if (spare) foe.healthFloor = Mathf.Max(floor, Mathf.Min(1f, foe.health));
            HitResult result;
            try { result = foe.ReceiveHit(info); }
            finally { foe.healthFloor = floor; }
            if (result == HitResult.Whiff) return false;
            if (spare && floor <= 0f && foe.health <= 1f && !art.spared.Contains(foe)) art.spared.Add(foe);
            if (_artWorld && !launch)
            {
                if (foe.state == FState.Hitstun) foe._stun = stun;
                if (foe.rb.bodyType == RigidbodyType2D.Dynamic) foe.rb.linearVelocity = Vector2.zero;
                ArtHolds(foe);
            }
            ArtTell(foe, info, result);
            return true;
        }

        /// <summary>The finisher on its foe: thrown by <paramref name="push"/> (away from Kage and up), or knocked out where it stands. True for a knock-out.</summary>
        internal bool ArtFinish(RageArt art, Fighter foe, int dmg, Vector2 push, Vector2 at)
        {
            if (!ArtTarget(foe)) return false;
            float away = Mathf.Abs(foe.Pos.x - Pos.x) > .01f ? Mathf.Sign(foe.Pos.x - Pos.x) : facing;
            var info = ArtHit(art, foe, dmg, new Vector2(push.x * away, push.y), false, at, 40);
            // It is taken as a stagger that cannot fell it. What is left then says whether it falls or flies.
            float floor = foe.healthFloor, last = Mathf.Min(.5f, foe.health * .5f);
            foe._comboHits = foe._juggle = 0;
            foe.HitsTakenInARow = 0;
            foe.healthFloor = Mathf.Max(floor, last);
            HitResult result;
            try { result = foe.ReceiveHit(info); }
            finally { foe.healthFloor = floor; }
            bool killed = floor <= 0f && foe.health <= last + .001f;
            if (killed) foe.health = 0f;
            ArtTell(foe, info, result);
            if (killed) { ArtKnockOut(foe, info); return true; }
            info.w.knockdown = true;
            foe.Grounded = foe.Pos.y - foe.Floor < .1f;
            foe.Launch(info);
            return false;
        }

        /// <summary>Those his earlier blows left at the last point go down with the finisher.</summary>
        internal void ArtFellSpared(RageArt art)
        {
            foreach (var foe in art.spared)
                if (ArtTarget(foe) && foe.health <= 1f)
                {
                    foe.health = 0f;
                    ArtKnockOut(foe, ArtHit(art, foe, 1, Vector2.zero, false, foe.Pos + Vector2.up, 1));
                }
            art.spared.Clear();
        }

        /// <summary>It falls where it stands, and not away from the blow; out of the air it drops.</summary>
        void ArtKnockOut(Fighter foe, HitInfo info)
        {
            info.kb = new Vector2((foe.Pos.x >= Pos.x ? 1f : -1f) * .01f, 0f);
            foe.Topples = foe.Pos.y - foe.Floor < .3f;
            foe.KnockOutAs(info, false);
            foe.FinisherKO = true;
        }

        // =====================================================================================
        //  A BOSS'S PHASES WAIT
        // =====================================================================================
        void HoldPhases()
        {
            foreach (var f in ctx.Fighters)
            {
                if (f == null || f.team == team || f.Phases is not { HasDeferredEntry: false } phases) continue;
                _artPhases.Add((f, phases.OnPhaseDeferred));
                phases.OnPhaseDeferred = _ => true;             // it opens, and its scene and its entry wait
            }
        }

        void ReleasePhases(bool play)
        {
            for (int i = 0; i < _artPhases.Count; i++)
            {
                var (boss, was) = _artPhases[i];
                if (boss == null || boss.Phases is not { } phases) continue;
                phases.OnPhaseDeferred = was;
                if (!play || !phases.HasDeferredEntry || !ArtLive(boss)) continue;
                if (was == null || !was(phases.Index)) phases.PlayDeferredEntry();      // with a scene, the entry follows the scene
            }
            _artPhases.Clear();
        }

        // =====================================================================================
        //  THE BOSSES READ IT
        // =====================================================================================
        static RageArtCounterTuning RageCounterT => Tuning.Get<RageArtCounterTuning>();

        /// <summary>
        /// A rage art <paramref name="by"/> started now would take hold of this fighter: it is reeling, thrown up by a blow, on the floor, or committed to
        /// an attack, from its wind-up to the end of its recovery, outside its invulnerable frames and any counter stance that would catch him.
        /// </summary>
        public bool OpenToRageArt(Fighter by)
        {
            if (CastingRequiem) return true;                    // the one thing that ends it, wherever she is on her way through it
            if (Vanished) return false;
            return state switch
            {
                FState.Hitstun or FState.Launched or FState.Down or FState.Thrown or FState.KO => true,
                FState.Attack => InAttackMove && !MoveInvulnerable() && !CatchesArt(by),
                _ => false,
            };
        }

        /// <summary>A sub-boss or a boss that is not open turns a rage art aside. Every other foe takes it wherever it stands.</summary>
        public bool WouldTurnAside(Fighter by) =>
            by != null && RageCounterT.enabled && Tier is CombatTier.Sub or CombatTier.Boss && health > 0f && !OpenToRageArt(by);

        /// <summary>A counter stance is up that catches <paramref name="by"/> from where he stands. One that only catches light blows lets the art through.</summary>
        bool CatchesArt(Fighter by) =>
            state == FState.Attack && move != null && move.counterFrom >= 0 && moveFrame >= move.counterFrom && moveFrame <= move.counterTo
            && !move.counterLightOnly && (!move.counterFrontOnly || (by != null && Mathf.Sign(by.Pos.x - Pos.x) == facing));

        /// <summary>
        /// The art read by <paramref name="boss"/>: the Rage is spent and nothing is held. Kage lunges in to where the art would have struck from and the
        /// boss turns him away, by its stance's own answer or as it turns a parried blow. He reels, with no early way out.
        /// </summary>
        void RageArtTurnedAside(Fighter boss, string art)
        {
            var t = RageCounterT;
            meter = 0f;
            _presses.Clear();
            var answer = boss.CatchesArt(this) ? boss.move.counterAnswer : null;
            float side = Mathf.Abs(Pos.x - boss.Pos.x) > .01f ? Mathf.Sign(Pos.x - boss.Pos.x) : -boss.facing;
            float stop = t.lungeStop * Mathf.Max(1f, boss.Character != null ? boss.Character.bodyScale : 1f);
            if (Mathf.Abs(Pos.x - boss.Pos.x) > stop)
            {
                if (PresentsCombat) Vfx.I?.Ghost(rig, fxMain, .3f);
                Warp(new Vector2(boss.Pos.x + side * stop, Pos.y));
            }
            rb.linearVelocity = Vector2.zero;
            SetFacing(-side, true);
            Vector2 contact = new((Pos.x + boss.Pos.x) * .5f, Pos.y + 1.1f);

            if (answer != null) boss.AnswersArt(this, answer, contact);
            else boss.ParriesArt(this);
            ReelFromArt(boss, art, contact);
            ctx.Events.Publish(CombatEvent.HitResolved(ctx.Clock.Frame, CombatEventType.Countered, this, boss, boss.FighterId, art, -1, 0f, false,
                HitLevel.Unblockable, HitZone.Body, contact, Vector2.zero));
            FlushGuardBreak();                              // a guard this broke is told after what broke it

            GameFeel.Hitstop(t.hitstopFrames);
            EffectCues.Play(FoeParryCue, contact, new CueArgs { owner = boss, dir = new Vector2(side, .25f).normalized, scale = 1.3f });
            if (!PresentsCombat) return;
            GameFeel.Shake(t.shake);
            GameFeel.Flash(t.flashTint, t.flashSeconds);
            GameFeel.Punch(.1f);
        }

        void AnswersArt(Fighter kage, MoveDef answer, Vector2 contact)
        {
            SetFacing(kage.Pos.x - Pos.x, true);
            if (PresentsCombat)
            {
                Vfx.I?.Glint(contact, fxCore);
                rig.Flash(fxMain, .4f, 10f);
            }
            StartMove(answer);
            CombatAudio?.Play("def_rage_countered", SfxKind.Counter);
        }

        void ParriesArt(Fighter kage)
        {
            if (state != FState.Attack)
            {
                if (state == FState.Blockstun) SetState(FState.Idle);
                TurnAfterParry(kage);
            }
            ParriesMade++;                                  // its AI answers this as it answers a parry
            _answerTellLeft = ParryT.answerTellWindow;
            if (PresentsCombat) rig.Flash(ParryT.foeParryTint, .45f, 10f);
        }

        void ReelFromArt(Fighter by, string art, Vector2 contact)
        {
            var t = RageCounterT;
            if (_victim != null) ReleaseVictim(false);
            SetState(FState.Hitstun);
            _hurt = _hurtBody;
            int stun = _stun = ScaleStun(Mathf.Max(1, t.staggerFrames), ParryT.stunResistFactor);
            float away = Mathf.Abs(Pos.x - by.Pos.x) > .01f ? Mathf.Sign(Pos.x - by.Pos.x) : -facing;
            Knock(new Vector2(KnockVelocity(new Vector2(away * t.pushback, 0f)).x, rb.linearVelocity.y));
            rig.Squash(.06f);
            rig.Flash(Color.white, .5f, 10f);
            AddPosture(PostureMax * t.postureShare, true, new HitInfo { attacker = by, moveId = art, window = -1, contact = contact });
            _stun = Mathf.Max(_stun, stun);
        }

        /// <summary>
        /// Watches over a fighter's rage art from outside his own code: it draws the art after everybody else is drawn, and ends it when he is switched off
        /// or destroyed.
        /// </summary>
        [DefaultExecutionOrder(5)]
        internal sealed class ArtWatch : MonoBehaviour
        {
            internal Fighter of;

            void LateUpdate()
            {
                if (of == null || of._art == null || of.Headless) return;
                Tick(Time.deltaTime, GameFeel.paused ? 0f : Time.captureDeltaTime > 0f ? Time.captureDeltaTime : Time.unscaledDeltaTime);
            }

            /// <summary>One drawn frame by hand (a gallery in the editor).</summary>
            public void Tick(float dt) => Tick(dt, dt);

            void Tick(float dt, float real) { if (of != null) of.ArtLate(dt, real); }

            void OnDisable() { if (of != null) of.EndArt(true, false); }
        }
    }

    /// <summary>
    /// How a sub-boss or a boss reads a rage art (Resources/Tuning/rageArtCounter.json, <see cref="Fighter.WouldTurnAside"/>). Times are in frames, 60 a
    /// second.
    /// </summary>
    [Serializable, TuningFile("rageArtCounter")]
    public class RageArtCounterTuning
    {
        /// <summary>False: every foe takes the art wherever it stands.</summary>
        public bool enabled = true;
        /// <summary>Frames Kage reels after his art is turned aside, with no early way out: the answer is meant to land.</summary>
        public int staggerFrames = 48;
        /// <summary>The share of his posture bar it costs him (a parried blow: .3).</summary>
        public float postureShare = .3f;
        /// <summary>Metres a second he is pushed back (a parried blow: 2.4).</summary>
        public float pushback = 3.2f;
        /// <summary>His lunge stops this far from the boss, times its body scale.</summary>
        public float lungeStop = 1.1f;
        public int hitstopFrames = 12;
        public float shake = .45f;
        /// <summary>The flash as it is turned aside: the dark crimson of a foe's parry.</summary>
        public Color flashTint = new(.75f, .08f, .1f, .3f);
        public float flashSeconds = .2f;
    }
}
