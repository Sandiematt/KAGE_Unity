using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>Neutral, walk, run, dash, skid, jump, air, land, gravity, gait and stage clamp. Facing is Fighter.Facing.cs.</summary>
    public partial class Fighter
    {
        static LocomotionTuning MotionT => Tuning.Get<LocomotionTuning>();

        /// <summary>The dev arena's half width: fighters stay within it unless the fight sets other bounds (<see cref="FightContext.Bounds"/>, a stretch's road).</summary>
        public const float DefaultStageHalf = StageBounds.DefaultHalf;
        /// <summary>The left and right limit of this fight's floor (SAN-89: a road, and an encounter's arena, move them).</summary>
        float StageMin => Caged ? Mathf.Max(RoadMin, _cageLeft) : RoadMin;
        float StageMax => Caged ? Mathf.Min(RoadMax, _cageRight) : RoadMax;
        float RoadMin => ctx != null ? ctx.Bounds.Left : -DefaultStageHalf;
        float RoadMax => ctx != null ? ctx.Bounds.Right : DefaultStageHalf;

        /// <summary>
        /// Jump arcs use asymmetric gravity: a lighter rise, a brief hang at the apex and a heavier fall,
        /// so jumps read as snappy instead of floaty. Hit reactions keep the base gravity so juggles
        /// stay as tuned. Fall speed is capped everywhere.
        /// </summary>
        void UpdateGravity()
        {
            var t = MotionT;
            if (rb.bodyType != RigidbodyType2D.Dynamic || !rb.simulated) return;
            if (state == FState.Climb) { rb.gravityScale = 0f; return; }        // Fighter.Floors.cs
            Vector2 v = rb.linearVelocity;
            if (state == FState.Attack && move != null && move.Hanging(moveFrame))
            {
                // an authored hang (MoveDef.Hang): no pull, the rise or fall eased out; released with the range or the move
                rb.gravityScale = 0f;
                rb.linearVelocity = new Vector2(v.x, Mathf.MoveTowards(v.y, 0f, t.hangDecel * Time.fixedDeltaTime));
                return;
            }
            float g = t.gravity;
            bool jumpArc = state == FState.Air || (state == FState.Attack && move != null && move.endsOnLanding && _fromJump);
            if (state == FState.Dash && _dashAir) g = _dashFrame < _dashTotal - t.airDashFallFrames ? 0f : t.gravity * t.airDashGravity;
            else if (jumpArc)
            {
                if (Mathf.Abs(v.y) < t.apexSpeed) g = t.apexGravity;
                else g = v.y < 0f ? t.fallGravity : t.riseGravity;
            }
            rb.gravityScale = g;
            // a finisher's flight (Fighter.Finisher.cs) dives faster than anything falls: it has its own path. So has a fall from a ledge onto somebody (MoveDef.vaultOnto)
            if (v.y < -t.maxFall && !FinisherFlying && !FallsOntoFloor) rb.linearVelocity = new Vector2(v.x, -t.maxFall);
        }

        /// <summary>Advances the walk/run cycle by distance covered, so planted feet match the ground speed.</summary>
        void UpdateGait()
        {
            var t = MotionT;
            float dt = Time.fixedDeltaTime;
            float vl = rb.linearVelocity.x * facing;
            float runT = state == FState.Run ? KMath.Smooth01(Mathf.InverseLerp(t.walkFwd * GroundSpeedMul, t.runSpeed * t.runBlendSpeed * GroundSpeedMul, vl)) : 0f;
            _runBlend = Mathf.MoveTowards(_runBlend, runT, t.runBlendRate * dt);
            if (Mathf.Abs(vl) > t.gaitThreshold) _gaitDir = Mathf.Sign(vl);
            _gaitRate = PoseLib.GaitRate(Mathf.Abs(vl), _runBlend);
            float before = _gaitPhase;
            _gaitPhase = Mathf.Repeat(before + _gaitRate * dt, 1f);
            if (PresentsCombat && Grounded && (state is FState.Walk or FState.Run) &&
                Mathf.Abs(vl) > t.gaitThreshold && FeelT.footsteps && PoseLib.GaitPlant(before, _gaitPhase) is B foot)
            {
                PlayFootstep(foot);
                FxFootfall();                     // and what his weapon makes of it (Fighter.Weapon.cs)
            }
        }
        void ClampStage()
        {
            var p = rb.position;
            float lo = StageMin, hi = StageMax;
            if (p.x < lo || p.x > hi)
            {
                p.x = Mathf.Clamp(p.x, lo, hi);
                rb.position = p;
            }
            // no further than the wall in the physics step to come either. A back step along it, whose speed is set anew every frame, went 9 cm past it and was
            // put back on the next frame, over and over
            if (rb.bodyType != RigidbodyType2D.Dynamic) return;
            var v = rb.linearVelocity;
            float dt = Time.fixedDeltaTime, x = Mathf.Clamp(v.x, (lo - p.x) / dt, (hi - p.x) / dt);
            if (x != v.x) rb.linearVelocity = new Vector2(x, v.y);
        }

        public bool AtWall => rb.position.x <= StageMin + MotionT.wallTolerance || rb.position.x >= StageMax - MotionT.wallTolerance;

        /// <summary>Which wall this fighter is at: -1 left, +1 right, 0 none. On a road the sign of x says nothing about it.</summary>
        public int WallSide => rb.position.x <= StageMin + MotionT.wallTolerance ? -1 : rb.position.x >= StageMax - MotionT.wallTolerance ? 1 : 0;

        /// <summary>
        /// Set on Kage by a stretch session (SAN-89): with no foe standing, he turns to where he walks, as in the JS stretch, instead of
        /// walking backwards or turning back to a fallen foe. With a foe standing nothing changes.
        /// </summary>
        public bool turnToWalk;

        /// <summary>True when the walk-turn rule took over from <see cref="FaceOpponent"/> this frame.</summary>
        bool TurnToWalk(FrameInput inp)
        {
            if (!walksHisWay && (!turnToWalk || (opponent != null && opponent.state != FState.KO))) return false;      // walksHisWay: a foe on his way to another floor
            if (inp.dx != 0 && Mathf.Sign(inp.dx) != facing) SetFacing(Mathf.Sign(inp.dx));
            return true;
        }

        // FaceOpponent (the neutral turn, with its dead zone and hold) is in Fighter.Facing.cs.

        // =====================================================================================
        void Neutral(FrameInput inp, int fwd)
        {
            var t = MotionT;
            if (!TurnToWalk(inp)) FaceOpponent();
            fwd = inp.dx == 0 ? 0 : (int)Mathf.Sign(inp.dx * facing);
            if (TryBuffered(inp, fwd)) return;
            if (TryAbility(inp)) return;          // an ability slot (SAN-95, Fighter.Abilities.cs)

            bool rollF = facing > 0 ? inp.tapRight2 : inp.tapLeft2;
            bool rollB = facing > 0 ? inp.tapLeft2 : inp.tapRight2;
            if (TryDash(fwd, inp.dy)) return;
            if (rollF && inp.dy >= 0) { StartMove(moves.roll); return; }
            if (rollB && inp.dy >= 0) { StartMove(moves.backflip); return; }
            if ((inp.dy > 0 || _jumpBuf <= FairT.jumpBuffer) && Grounded) { Jump(fwd); return; }
            if (GuardStance(inp)) return;         // Guard held: stand (or crouch) in guard; walking backward doesn't guard

            float dt = Time.fixedDeltaTime;
            Vector2 v = rb.linearVelocity;
            float vl = v.x * facing;                     // ground speed along facing
            if (inp.dy < 0)
            {
                _walkHeld = 0f;
                if (state != FState.Crouch) SetState(FState.Crouch);
                vl = Mathf.MoveTowards(vl, 0f, t.groundDecel * dt);
            }
            else if (fwd > 0)
            {
                _walkHeld += dt;
                float ahead = opponent != null ? (opponent.Pos.x - Pos.x) * facing : 0f;
                bool crowded = ahead > 0f && ahead < t.crowdRange && !opponent.IsDown && SameFloor(opponent);
                bool run = !crowded && (state == FState.Run || _walkHeld >= t.runAfter && !walksSoftly || inp.dashHeld);
                if (run)
                {
                    if (state != FState.Run) SetState(FState.Run);
                    float runV = t.runSpeed * GroundSpeedMul;
                    vl = Mathf.MoveTowards(vl, runV, (vl > runV ? t.groundDecel : t.runAccel) * dt);
                }
                else
                {
                    if (state != FState.Walk) SetState(FState.Walk);
                    float walkV = t.walkFwd * GroundSpeedMul;
                    vl = Mathf.MoveTowards(vl, walkV, (vl > walkV ? t.groundDecel : t.groundAccel) * dt);
                }
            }
            else
            {
                _walkHeld = 0f;
                // letting go of (or reversing out of) a full run plants the feet in a skid
                if (state == FState.Run && vl > t.runSpeed * t.skidThreshold * GroundSpeedMul) { StartSkid(); return; }
                if (fwd < 0)
                {
                    if (state != FState.Walk) SetState(FState.Walk);
                    vl = Mathf.MoveTowards(vl, -t.walkBack * GroundSpeedMul, (vl > 0f ? t.groundDecel * t.reverseBraking : t.groundAccel) * dt);
                }
                else
                {
                    vl = Mathf.MoveTowards(vl, 0f, t.groundDecel * dt);
                    // keep stepping while still drifting so the feet don't skate to a stop
                    if (Mathf.Abs(vl) > t.walkThreshold && state is FState.Walk or FState.Run) { if (state == FState.Run) SetState(FState.Walk); }
                    else if (state != FState.Idle) SetState(FState.Idle);
                }
            }
            v.x = vl * facing;
            rb.linearVelocity = v;
        }

        bool TryDash(int fwd, int dy)
        {
            if (dy < 0 || !TakeDash(fwd, out int dir)) return false;
            StartDash(dir, !Grounded);
            return true;
        }

        void StartDash(int dir, bool air)
        {
            var t = MotionT;
            _dashDir = dir;
            _dashAir = air;
            _dashFrame = 0;
            _dashTotal = air ? t.airDashFrames : (dir > 0 ? t.dashFrames : t.backDashFrames);
            _dashCool = DashCooldownFrames(t.dashCooldown + _dashTotal);
            if (air) _airDashUsed = true;
            _walkHeld = 0f;
            SetState(FState.Dash);
            rig.SnapFacing();
            rig.Squash(-0.08f);
            rig.Impulse(new Vector2(-dir * facing * (air ? 5.5f : 7.0f), air ? 1.2f : 1.7f), 1.15f);
            float sp = (air ? t.airDashSpeed : (dir > 0 ? t.dashSpeed : t.backDashSpeed)) * DashSpeedMul;
            rb.linearVelocity = new Vector2(dir * sp * facing, air ? 0f : Mathf.Min(0f, rb.linearVelocity.y));
            if (!OwnsDash(0))                     // the weapon in his hands may draw the dash itself (Fighter.Weapon.cs)
            {
                Vfx.I?.Dust(Pos + (air ? Vector2.up * 0.6f : Vector2.zero), air ? 0.5f : 0.9f, -dir * facing);
                Vfx.I?.Ghost(rig, fxMain, 0.3f);
            }
            CombatAudio?.PlayAt(Pos, air ? "move_dash_air" : "move_dash_ground", SfxKind.Whoosh);
        }

        void DashUpdate(FrameInput inp, int fwd)
        {
            var t = MotionT;
            _dashFrame++;
            int f = _dashFrame;
            float u = f / (float)_dashTotal;
            float sp0 = (_dashAir ? t.airDashSpeed : (_dashDir > 0 ? t.dashSpeed : t.backDashSpeed)) * DashSpeedMul;
            float spEnd = _dashAir ? t.airDashExit : (_dashDir > 0 ? (fwd > 0 ? t.runSpeed * GroundSpeedMul : t.dashExit) : t.backDashExit);
            // burst, hold, then bleed off (InQuad keeps the speed up early)
            float sp = Mathf.Lerp(sp0, spEnd, KMath.Apply(Ease.InQuad, u));
            Vector2 v = rb.linearVelocity;
            v.x = _dashDir * sp * facing;
            if (_dashAir && f < _dashTotal - t.airDashFallFrames) v.y = 0f;
            rb.linearVelocity = v;
            if (!OwnsDash(f))
            {
                if (f % 3 == 0 && f < _dashTotal - 2) Vfx.I?.Ghost(rig, fxMain, 0.22f);
                StyleFootwork(f);                 // the weapon's trail: lightning, violet, flame, water, shadow (Fighter.Style.cs)
            }

            // cancels: attacks out of the dash, dash-jump keeps the momentum
            if (f >= t.dashAttackFrame)
            {
                if (_dashAir)
                {
                    if (!_airAttackUsed && _bufferAge <= FairT.airBuffer && _buffer != Btn.None && _buffer != Btn.X)
                    {
                        var m = moves.Select(_buffer, 0, _bufferDy, true, this);     // Down + weapon in the air picks the dive (twin, chain)
                        if (m != null) { ConsumeBuffer(); _airAttackUsed = true; StartMove(m); _fromJump = true; return; }
                    }
                }
                else if (TryBuffered(inp, fwd)) return;
            }
            if (!_dashAir && f >= t.dashJumpFrame && _jumpBuf <= FairT.quickJumpBuffer && Grounded) { Jump(fwd); return; }
            if (_dashAir && f >= t.airDashLandFrame && Grounded) { Landed(); return; }

            if (f >= _dashTotal)
            {
                if (_dashAir || !Grounded) { _airFrame = t.dashExitAirFrame; _jumpDir = 0; SetState(FState.Air); }
                else if (_dashDir > 0 && fwd > 0) { _walkHeld = t.runAfter; SetState(FState.Run); }
                else SetState(FState.Idle);
            }
        }

        void StartSkid()
        {
            SetState(FState.Skid);
            rig.Squash(0.05f);
            rig.Impulse(new Vector2(facing * 4.4f, 1.2f), 1.1f);
            Vfx.I?.Dust(Pos + Vector2.right * facing * 0.3f, 0.7f, facing);
            CombatAudio?.PlayAt(Pos, "move_skid");
        }

        void SkidUpdate(FrameInput inp, int fwd)
        {
            var t = MotionT;
            if (TryBuffered(inp, fwd)) return;
            if (stateFrame >= t.skidDashFrame && TryDash(fwd, inp.dy)) return;
            if (_jumpBuf <= FairT.jumpBuffer && Grounded) { Jump(fwd); return; }
            Vector2 v = rb.linearVelocity;
            v.x = Mathf.MoveTowards(v.x, 0f, t.skidDecel * Time.fixedDeltaTime);
            rb.linearVelocity = v;
            if (stateFrame % 4 == 1) Vfx.I?.Dust(Pos + Vector2.right * facing * 0.35f, 0.4f, facing);
            if (Mathf.Abs(v.x) < t.skidEndSpeed || stateFrame > t.skidLimit) SetState(FState.Idle);
        }

        void Jump(int fwd)
        {
            var t = MotionT;
            _jumpDir = fwd;
            _jumpBuf = 99;
            // a running (or dashing) take-off keeps its momentum for a long jump
            float carry = rb.linearVelocity.x * facing;
            float vx = carry > (t.walkFwd + t.jumpCarryMargin) * SpeedMul && fwd >= 0 ? Mathf.Clamp(carry, t.jumpX * SpeedMul, t.runSpeed * t.jumpCarryLimit * SpeedMul) : fwd * t.jumpX * SpeedMul;
            rb.linearVelocity = new Vector2(vx * facing, t.jumpV);
            _airFrame = 0;
            _airJumpFrame = 99;
            _airAttackUsed = _airJumpUsed = _airDashUsed = _jumpCut = false;
            _walkHeld = 0f;
            SetState(FState.Air);
            rig.Squash(-0.1f);
            rig.Impulse(new Vector2(-facing * fwd * 2.0f, -3.2f), 1.2f);
            Vfx.I?.Dust(Pos, 0.6f, -Mathf.Sign(vx) * facing);
            CombatAudio?.PlayAt(Pos, "move_jump");
        }

        /// <summary>Second jump in the air: straight up-kick with a tuck, no somersault.</summary>
        void AirJump(int dirIn)
        {
            var t = MotionT;
            _airJumpUsed = true;
            _jumpCut = false;
            _jumpBuf = 99;
            _airJumpFrame = 0;
            if (dirIn != 0) _jumpDir = dirIn;
            float vxl = rb.linearVelocity.x * facing;
            if (dirIn != 0) vxl = dirIn * Mathf.Max(t.jumpX * t.airJumpRedirect * SpeedMul, dirIn * vxl);   // redirect, never slower than a jump
            else vxl *= t.airJumpCarry;
            rb.linearVelocity = new Vector2(vxl * facing, t.airJumpV);
            rig.Squash(-0.09f);
            rig.Impulse(new Vector2(-facing * dirIn * 2.4f, -3.0f), 1.2f);
            Vfx.I?.Dust(Pos + Vector2.up * 0.05f, 0.45f, 0f);
            CombatAudio?.PlayAt(Pos, "move_air_jump", SfxKind.Whoosh);
        }

        void AirUpdate(FrameInput inp)
        {
            var t = MotionT;
            _airFrame++;
            _airJumpFrame++;
            int dirIn = inp.dx == 0 ? 0 : (int)Mathf.Sign(inp.dx * facing);
            if (!_airAttackUsed && _bufferAge <= FairT.airBuffer && _buffer != Btn.None && _buffer != Btn.X)
            {
                var m = moves.Select(_buffer, 0, _bufferDy, true, this);     // Down + weapon in the air picks the dive (twin, chain)
                if (m != null) { ConsumeBuffer(); _airAttackUsed = true; StartMove(m); _fromJump = true; return; }
            }
            if (!_airDashUsed && _airFrame >= t.airActionFrame && TakeDash(dirIn, out int dir, air: true))
            {
                StartDash(dir, true);
                return;
            }
            if (!_airJumpUsed && _airFrame >= t.airActionFrame && _jumpBuf <= FairT.quickJumpBuffer) { AirJump(dirIn); return; }

            float dt = Time.fixedDeltaTime;
            Vector2 v = rb.linearVelocity;
            // variable height: releasing jump while still rising cuts the arc (player only; the AI taps up)
            if (isPlayer && !_jumpCut && inp.dy <= 0 && v.y > t.jumpCutMinSpeed && _airFrame >= t.airActionFrame)
            {
                _jumpCut = true;
                v.y *= t.jumpCut;
            }
            // air control: steer towards the held direction, never faster than the take-off momentum
            float vxl = v.x * facing;
            if (dirIn != 0)
            {
                float cap = Mathf.Max(t.airMaxX * SpeedMul, dirIn * vxl > 0f ? Mathf.Abs(vxl) : 0f);
                vxl = Mathf.MoveTowards(vxl, dirIn * cap, t.airAccel * dt);
            }
            else vxl = Mathf.MoveTowards(vxl, 0f, t.airDrag * dt);
            v.x = vxl * facing;
            rb.linearVelocity = v;

            if (stateFrame >= t.airLandFrame && Grounded) Landed();
        }

        int _pendingLanding, _landingLock;

        void Landed()
        {
            var t = MotionT;
            float impact = Mathf.Abs(_lastVy);
            _landHard = Mathf.InverseLerp(t.softImpact, t.hardImpact, impact);
            _landFrames = Mathf.RoundToInt(Mathf.Lerp(t.softLandFrames, t.hardLandFrames, _landHard));
            float vl = rb.linearVelocity.x * facing;
            _landRun = vl > (t.walkFwd + t.runLandMargin) * GroundSpeedMul;
            _landingLock = _pendingLanding;
            _landFrames = Mathf.Max(_landFrames, _landingLock);
            SetState(FState.Land);
            // keep some momentum: a running landing rolls on, a standing one sticks
            rb.linearVelocity = new Vector2(rb.linearVelocity.x * (_landRun ? t.runLandCarry : t.landCarry), 0f);
            _airJumpUsed = _airDashUsed = false;
            rig.Squash(Mathf.Lerp(0.08f, 0.17f, _landHard));
            LandSoftParts(impact, Mathf.Lerp(0.6f, 1.2f, _landHard));
            if (!OwnsSteps) Vfx.I?.Dust(Pos, Mathf.Lerp(0.6f, 1.1f, _landHard), 0f);
            if (_landHard > 0.5f) GameFeel.Shake(0.04f * _landHard);
            StyleLanded(_landHard);               // a heavy weapon lands with a thud (Fighter.Style.cs)
            CombatAudio?.PlayAt(Pos, _landHard > 0.5f || (Style != null && Style.heavyStep) ? "move_land_heavy" : "move_land_light", SfxKind.Land, Mathf.Lerp(0.55f, 1f, _landHard));      // intensity: how hard he came down
        }

        void LandUpdate(FrameInput inp, int fwd)
        {
            var t = MotionT;
            Vector2 v = rb.linearVelocity;
            float decel = (_landRun && fwd > 0 ? t.runLandDecel : t.groundDecel) * Time.fixedDeltaTime;
            rb.linearVelocity = new Vector2(Mathf.MoveTowards(v.x, 0f, decel), v.y);
            if (stateFrame < _landingLock) return;
            if (TryBuffered(inp, fwd)) return;
            if (stateFrame >= t.landCancelFrame)
            {
                if (TryDash(fwd, inp.dy)) return;
                if (_jumpBuf <= FairT.jumpBuffer && Grounded) { Jump(fwd); return; }
            }
            if (stateFrame >= _landFrames)
            {
                if (_landRun && fwd > 0) { _walkHeld = t.runAfter; SetState(FState.Run); }
                else SetState(FState.Idle);
            }
        }
    }
}
