using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>How a chain of executions ended (<see cref="CombatEventType.ChainEnded"/>).</summary>
    public enum ChainEnd
    {
        /// <summary>Its window ran out with no button pressed or nobody left in reach: he finishes the recovery.</summary>
        Complete,
        /// <summary>He broke off into his guard, a dash or a dodge.</summary>
        Cancelled,
        /// <summary>He was struck out of it.</summary>
        Broken,
    }

    /// <summary>
    /// Kage's chained executions, frame by frame (<see cref="ChainExecutions"/>, docs/chain-executions.md). One is a knockout finisher like the others
    /// (Fighter.Finisher.cs starts it and lands its blows) with these differences, all by the marks on its <see cref="FinisherDef"/>:
    /// <list type="bullet">
    /// <item><b>The warp.</b> From <see cref="FinisherDef.warpStart"/> to <see cref="FinisherDef.warpEnd"/> he is carried, easing in and out and never in one
    /// frame, to <see cref="FinisherDef.syncGap"/> from the victim. After it the drawing's own steps carry him, or he goes through the victim. A victim that
    /// is not where the blows will be (Kage stood against a wall) is drawn there meanwhile.</item>
    /// <item><b>The link.</b> An attack button from <see cref="FinisherDef.chainInputFrom"/> to <see cref="FinisherDef.chainInputTo"/> is kept with the stick
    /// as it was. On <see cref="FinisherDef.chainTransitionFrame"/>, or as soon after as it comes, the next execution starts on the mini-boss that way
    /// (<see cref="ChainExecutions.Acquire"/>); the recovery is skipped. With none it plays out into his stance.</item>
    /// <item><b>The way out.</b> Guard, a dash or a dodge ends it on the frame it is pressed: during the warp, after the lethal frame, and on any frame while
    /// a blow is about to land on him (<see cref="Threatened"/>). A victim not yet killed is let go, reeling.</item>
    /// <item><b>He can be struck</b> on the way in and after the kill, not in between. That breaks the chain.</item>
    /// </list>
    /// </summary>
    public partial class Fighter
    {
        // On Kage.
        bool _chainOn, _chainPressed;
        int _chainDx;
        Fighter _chainTarget;
        float _executionAnchor, _victimAt, _pushedSoFar;
        // On the victim.
        bool _heldForChain, _heldControl;
        float _heldHealth;

        static ChainExecutionTuning ChainT => Tuning.Get<ChainExecutionTuning>();

        /// <summary>The last execution he started, kept across rounds: the next is another.</summary>
        internal string LastChainFinisher { get; private set; }
        /// <summary>A chain of executions is running: from the moment the first victim is held until its window closes, or he is out of it.</summary>
        public bool InChain => _chainOn;
        /// <summary>The links of the chain that is running, the one he is in counted; 0 when none is.</summary>
        public int ChainCount { get; private set; }
        /// <summary>Who the next link would go to if he pressed now, or has been pressed for. Null: nobody that way.</summary>
        public Fighter ChainTarget => _chainOn ? _chainTarget : null;
        /// <summary>The execution he is playing, its recovery included, or null.</summary>
        public FinisherDef Execution => state == FState.Attack && move != null && move == _finisherMove && _finisherShown is { Chained: true } def ? def : null;
        /// <summary>Held as the victim of a chained execution: only its blows touch it, nobody pushes it, and it has no place among the attackers.</summary>
        public bool HeldForChain => _heldForChain && Pinned;
        /// <summary>A foe may begin a blow at him now (<see cref="EngagementManager"/>): not in the frames before a kill, which it would land in or just after.</summary>
        internal bool ExecutionLetsIn => Execution is not { } def || moveFrame <= def.lethalFrame - ChainT.bystanderLead;

        /// <summary>On a mini-boss on the floor: Kage is in a chain and it could be his next, so it is up again sooner (<see cref="ChainExecutionTuning.fallenRiseSooner"/>).</summary>
        bool RisesForChain => opponent != null && opponent.InChain && ChainT.fallenRiseSooner && ChainExecutions.Follows(opponent, opponent._finisherFoe, this);

        // ---------------------------------------------------------------- it starts

        /// <summary>He takes on an execution (<see cref="TakeFinisher"/>): the first of a chain, or its next link.</summary>
        void TakeExecution(FinisherDef def, Fighter foe)
        {
            LastChainFinisher = def.id;
            _chainPressed = false;
            _chainTarget = null;
            _pushedSoFar = 0f;
            _presses.Clear();           // what was pressed for the string before it is not for the chain
            _bufferAge = 0;
            ChainCount = _chainOn ? ChainCount + 1 : 1;
            _chainOn = true;
            ctx?.Events.Publish(CombatEvent.ChainLink(ctx.Clock.Frame, this, foe, def.id, ChainCount));
            if (!PresentsCombat) return;
            GameFeel.Punch(.05f);
            int n = ChainCount;
            (ctx?.Hud ?? KageGame.I?.Hud)?.Float(foe.Pos + Vector2.up * 2.3f, n > 1 ? "CHAIN x" + n : "FINISH!",
                Color.Lerp(KMath.Hex("#FF4B4B"), KMath.Hex("#FFD27A"), Mathf.Clamp01((n - 1) / 4f)), 1.15f + .12f * Mathf.Min(n - 1, 4));
            if (n > 1) CombatAudio?.Play("off_combo_edge", SfxKind.Hit, Mathf.Clamp01(.45f + .15f * n), 1f + .06f * Mathf.Min(n, 6));
        }

        /// <summary>
        /// An execution that starts now (<see cref="StartMove"/>). One that waited for him to land or to end his blow was fitted to where he stood then: it is
        /// fitted again. Any other move is as it was.
        /// </summary>
        MoveDef ExecutionFromHere(MoveDef m)
        {
            if (_finisher is not { Chained: true } def || m != def.move || _finishing == null) return m;
            if (Finishers.WarpExtra(def, this, _finishing) == def.warpExtra) return m;
            var fitted = Finishers.Execution(def.id, this, _finishing, def.link);
            _finisher = _finisherShown = fitted;
            _finisherMove = fitted.move;
            return fitted.move;
        }

        /// <summary>Frames a foe reels that the blow which opened a chain has beaten too: about until its turn comes.</summary>
        const int ReelsForItsTurn = 45;

        /// <summary>
        /// One cut has taken the last health of two foes. The first is held, and Kage can hold no other: this one keeps a sliver and its feet, reeling, and is his next. It used to drop beside
        /// the kill, and a mini-boss went without its own because a footman had been struck a moment sooner. Should he not go on to it, the next blow ends it as any foe that far gone.
        /// </summary>
        bool WaitsForTheChain(Fighter kage)
        {
            if (kage == null || !kage._chainOn || kage._finisher == null || kage._finishing == this || Pinned || yields || !ChainExecutions.Follows(kage, kage._finishing, this, beaten: true)) return false;
            health = Mathf.Max(health, maxHealth * Finishers.Sliver);
            Stagger(ReelsForItsTurn);
            return true;
        }

        /// <summary>On the victim, as it is held: what it is given back should he let it go.</summary>
        void HoldForChain(FinisherDef def)
        {
            _heldForChain = def is { Chained: true };
            _heldControl = controlEnabled;
            _heldHealth = health;
        }

        // ---------------------------------------------------------------- the buttons

        /// <summary>
        /// Fighter.Buffer.cs: an attack button in an execution. In its window it asks for the next link, with the stick as it is now, and the last one pressed
        /// counts. Too early it does nothing. After the window it is an ordinary attack again, out of the recovery.
        /// </summary>
        bool ExecutionTakes(Btn button, in FrameInput inp)
        {
            if (!_chainOn || button is Btn.X or Btn.None || Execution is not { } def) return false;
            int frame = moveFrame + 1;          // the frame about to be played
            if (frame > def.chainInputTo) return false;
            if (frame >= def.chainInputFrom) (_chainPressed, _chainDx) = (true, inp.dx);
            return true;
        }

        /// <summary>
        /// Each frame of an execution before its blows (Fighter.Attack.cs). True when he has left it: into the next one, or out by a guard or a dodge.
        /// </summary>
        bool ExecutionStep(MoveDef m, in FrameInput inp, int fwd)
        {
            if (Execution is not { } def || m != def.move) return false;
            if (_moveTicks <= 1) _presses.Clear();
            int f = moveFrame;
            if (CancelExecution(def, inp, fwd, f)) return true;
            if (!_chainOn) return false;
            _chainTarget = ChainExecutions.Acquire(this, _chainPressed ? _chainDx : inp.dx, _finisherFoe);
            if (f >= def.chainInputFrom && f <= def.chainInputTo) ShowChainLock();
            if (_chainPressed && _chainTarget != null && _finisher == null && f >= def.chainTransitionFrame && NextLink(_chainTarget)) return true;
            if (f >= def.chainInputTo) EndChain(ChainEnd.Complete);
            return false;
        }

        /// <summary>The recovery is left where it is, and the next victim is held on this very frame.</summary>
        bool NextLink(Fighter foe)
        {
            var def = ChainExecutions.For(this, foe, ChainCount + 1);
            if (def == null) return false;
            foe.HoldFor(this, def);
            TakeFinisher(def, foe);
            StartMove(def.move);
            return true;
        }

        /// <summary>
        /// Guard, a dash or a dodge out of an execution, when it may be left (<see cref="FinisherDef.CanCancelAt"/>) or something is about to hit him. On the
        /// lethal frame the kill is made first. A guard held since before the kill counts once it is made, unless the next link has been asked for.
        /// </summary>
        bool CancelExecution(FinisherDef def, in FrameInput inp, int fwd, int f)
        {
            bool made = f >= def.lethalFrame;
            bool guard = _guardHeld && (_sinceGuardPress == 0 || (f > def.lethalFrame && !_chainPressed));
            bool ahead = facing > 0f ? inp.tapRight2 : inp.tapLeft2, back = facing > 0f ? inp.tapLeft2 : inp.tapRight2;
            if (!guard && !inp.dash && !ahead && !back) return false;
            if (!def.CanCancelAt(f) && !Threatened()) return false;

            if (_finisher != null)
            {
                if (made) EndFinisher(true);
                else
                {
                    var foe = _finishing;
                    _finisher = null;
                    _finishing = null;
                    if (foe != null && foe._finishedBy == this) foe.LetGoOfExecution();
                }
            }
            EndChain(ChainEnd.Cancelled);
            _dashBuf = 99;
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);       // the speed of a warp or a pass is the kill's, not his: a guard stands where it is raised
            int way = inp.dash ? fwd < 0 ? -1 : 1 : back ? -1 : 1;
            PlayCancel(way * facing);
            if (inp.dash) StartDash(way, false);
            else if (ahead) StartMove(moves.roll);
            else if (back) StartMove(moves.backflip);
            else SetState(FState.Idle);             // guarding at once (IsGuarding), and the press may parry; the stance takes over next frame
            return true;
        }

        /// <summary>
        /// A blow of a foe he does not hold is due on him within <see cref="ChainExecutionTuning.threatFrames"/>, or something thrown is that near.
        /// </summary>
        public bool Threatened()
        {
            var t = ChainT;
            foreach (var foe in Targets)
            {
                if (foe.Pinned || !foe.IsAttacking || Mathf.Abs(foe.Pos.x - Pos.x) > t.threatRange) continue;
                foreach (var w in foe.move.hits)
                    if (w.to >= foe.moveFrame && foe.TicksUntil(w.from) <= t.threatFrames) return true;
            }
            if (ctx != null)
                foreach (var shot in ctx.Projectiles)
                    if (shot != null && shot.Alive && shot.Owner != null && shot.Owner.team != team && Mathf.Abs(shot.Position.x - Pos.x) <= t.threatRange) return true;
            return false;
        }

        // ---------------------------------------------------------------- where he is

        /// <summary>
        /// Where the execution has him this frame, by a velocity that puts him there at the end of the physics step. Through the warp: on the way from where he
        /// began to <see cref="FinisherDef.syncGap"/> from the victim. After it: where the drawing's steps take him, or along his way through the victim.
        /// </summary>
        void CarryThroughExecution(FinisherDef def, Fighter foe)
        {
            float dt = Time.fixedDeltaTime, t = _moveTime, x;
            bool holds = foe != null && foe._finishedBy == this;
            if (_moveTicks <= 1)
            {
                _victimAt = foe != null ? foe.Pos.x : Pos.x + facing * def.syncGap;
                _executionAnchor = FinisherClamp(_victimAt - facing * def.syncGap);
            }
            if (t <= def.warpEnd)
            {
                x = Mathf.Lerp(_finisherFrom, _executionAnchor, KMath.Smooth01(Mathf.InverseLerp(def.warpStart, def.warpEnd, t)));
                WarpTrail(def);
            }
            else if (def.crosses) x = FinisherClamp(_victimAt - facing * FinisherDef.At(def.gaps, t).gap);
            else
            {
                x = _executionAnchor + facing * def.StepAt(t);
                // a lunge stops short of the victim, though it stands nearer than it should (his back was to a wall)
                if (holds) x = facing > 0f ? Mathf.Min(x, foe.Pos.x - ChainT.closeGap) : Mathf.Max(x, foe.Pos.x + ChainT.closeGap);
                x = FinisherClamp(x);
            }
            float most = Mathf.Max(1f, ChainT.maxWarpSpeed);
            rb.linearVelocity = new Vector2(Mathf.Clamp((x - Pos.x) / dt, -most, most), rb.linearVelocity.y);
            if (holds && t > def.warpEnd && moveFrame < def.lethalFrame) foe.DrawnToTheBlow(x + facing * (def.crosses
                ? FinisherDef.At(def.gaps, t).gap : def.syncGap - def.StepAt(t) + _pushedSoFar), facing);
            if (PresentsCombat && ctx?.Camera != null && _chainOn) ctx.Camera.FrameAttack(this, ChainT.cameraHeight, ChainT.cameraWidth);
        }

        /// <summary>The victim is eased to where the blow lands, inside the stage, when it is not there; a shove of the blow before has its own way.</summary>
        void DrawnToTheBlow(float x, float from)
        {
            if (_shoveFrame >= 0) return;
            x = Mathf.Clamp(x, StageMin, StageMax);
            if (Mathf.Abs(x - Pos.x) < .005f) return;
            float to = Mathf.MoveTowards(Pos.x, x, ChainT.magnetSpeed * Time.fixedDeltaTime);
            rb.position = new Vector2(to, rb.position.y);
            transform.position = new Vector3(to, transform.position.y, transform.position.z);
        }

        // ---------------------------------------------------------------- it ends

        /// <summary>At the top of his frames, with no victim held: a chain he is no longer playing is over (struck after the kill, a scene, a throw).</summary>
        void ExecutionWatch()
        {
            if (_chainOn && Execution == null) EndChain(ChainEnd.Broken);
        }

        void EndChain(ChainEnd how)
        {
            if (!_chainOn) return;
            int links = ChainCount;
            _chainOn = _chainPressed = false;
            _chainTarget = null;
            ChainCount = 0;
            ctx?.Events.Publish(CombatEvent.ChainEnded(ctx.Clock.Frame, this, _finisherFoe, _finisherShown?.id, links, how));
        }

        /// <summary>The victim of an execution that was not carried through: with the health it had, its own master, and reeling for a moment.</summary>
        void LetGoOfExecution()
        {
            _finishedBy = null;
            _heldForChain = false;
            _shoveFrame = -1;
            _heldAs = _roseFrom = FinisherReaction.Stagger;
            _heldFrames = 0;
            health = Mathf.Max(_heldHealth, maxHealth * Finishers.Sliver);
            controlEnabled = _heldControl;
            Stagger(Mathf.Max(1, ChainT.unpinStagger));
        }

        /// <summary>A new round (<see cref="ResetFinisher"/>): no chain and no victim of one.</summary>
        void ResetExecution()
        {
            _chainOn = _chainPressed = _heldForChain = false;
            _chainTarget = null;
            ChainCount = 0;
        }

        // ---------------------------------------------------------------- what is seen and heard

        /// <summary>His weapon goes into blow <paramref name="i"/>: the air it cuts, and its own stroke where that begins with a swing.</summary>
        void SwingExecution(FinisherDef def, int i)
        {
            if (i < def.blows.Length - 1) _pushedSoFar += def.Blow(i).push;
            if (!PresentsCombat || def.strokes == null || i >= def.strokes.Length) return;
            var w = def.strokes[i];
            if (SwingKey(w) is { } key) CombatAudio?.PlayAt(Pos, key, w.sword ? SfxKind.SwordWhoosh : SfxKind.Whoosh);
            if (Fx is { } fx && fx.TrySwingsExecutions()) fx.TrySwing(DrawnSwing(def.move, w, i, Vector2.zero, slides: false));
        }

        /// <summary>A long warp leaves the dash of the weapon in his hands behind it, or the shared after-images.</summary>
        void WarpTrail(FinisherDef def)
        {
            if (!PresentsCombat || Mathf.Abs(_executionAnchor - _finisherFrom) < ChainT.warpTrailFrom) return;
            int frame = moveFrame - def.warpStart - 1;
            if (frame < 0) return;
            float way = Mathf.Sign(_executionAnchor - _finisherFrom);
            if (frame == 0) CombatAudio?.PlayAt(Pos, "move_dash_ground", SfxKind.Whoosh);
            if (Fx is { } fx && fx.TryDash(frame, way, true)) return;
            if (frame == 0) Vfx.I?.Dust(Pos, .8f, -way);
            if (frame % 3 == 0) Vfx.I?.Ghost(rig, fxMain, .24f);
        }

        void ShowChainLock()
        {
            if (PresentsCombat && _chainTarget != null) Vfx.I?.ChainLock(this, _chainTarget, fxMain);
        }

        /// <summary>
        /// A blow of an execution on this victim: the contact of the weapon that deals it, as when it lands any other blow (<see cref="WeaponFx.Hit"/>), its
        /// sound, a short hit-stop, and more of all of it on the kill and with every link.
        /// </summary>
        void PresentExecution(Fighter by, FinisherDef def, int index, FinisherCue cues, Vector2 at, Vector2 away, bool last)
        {
            // two blows a kill and a kill twice a second: the flash is held back, or a streak would flicker
            rig?.Flash(Color.white, last ? .7f : .3f, 16f);
            JoltSoftParts(default, last ? 1.3f : .8f);
            if (!PresentsCombat || by == null) return;
            var t = ChainT;
            var blow = def.Blow(index);
            var w = def.strokes != null && index >= 0 && index < def.strokes.Length ? def.strokes[index] : null;
            GameFeel.Hitstop(last ? Mathf.Min(t.lethalHitstopMax, t.lethalHitstop + t.lethalHitstopPerLink * (def.link - 1)) : t.woundHitstop);
            GameFeel.Shake(last ? .16f : .06f);
            bool own = w != null && by.Fx is { } fx && fx.TryHit(new HitInfo { attacker = by, w = w, contact = at, moveId = def.id, window = index, kb = away * 2f }, at, away, last);
            if (!own && def.blade && by.Ink != null && SpriteRoster.KatanaInHand(by))
                own = by.InkExecution(at);
            if (!own) Vfx.I?.HitBurst(at, away, last ? 1.25f : .8f, def.blade, by.fxMain, by.fxCore, by.fxDark, last);
            string key = def.blade ? by.BladeHitKey(last) : blow.kick ? last ? "unarmed_kick_heavy" : "unarmed_kick_hit" : last ? "unarmed_punch_heavy" : "unarmed_punch_hit";
            CombatAudio?.PlayAt(at, key, def.blade ? SfxKind.Slash : last ? SfxKind.HitHeavy : SfxKind.Hit);
            by.PlayFinisherCues(cues, this, at, own);
        }

        /// <summary>A katana without effects of its own shows the ink's impact, as its other blows do.</summary>
        bool InkExecution(Vector2 at)
        {
            EffectCues.Play(KageInk.HitCue, at, new CueArgs { owner = this, dir = new Vector2(facing, 0f) });
            return true;
        }
    }
}
