using UnityEngine;

namespace Kage
{
    /// <summary>
    /// What Yamaneko's air rave needs of a fighter's body (docs/weapon-moves/yamaneko.md): off the deck after a foe he has just thrown up, at him and level with him for every strike, a dash
    /// out of a strike that landed, and the wall that gives back whoever he hurls at it. <see cref="YamanekoMoves"/> asks for each of them on the frames of its own moves; nobody else does.
    /// </summary>
    public partial class Fighter
    {
        const float RaveSpeed = 7.5f, RaveRise = 7f, RaveSink = 5f;
        /// <summary>Frames a hurled foe is watched for, and the speed the wall gives him back at.</summary>
        const int HurledFrames = 45;
        static readonly Vector2 OffWall = new(2.6f, 4.8f);

        Fighter _hurled;
        int _hurledLeft;

        /// <summary>A foe in the air by his launcher, in front of him or over him.</summary>
        internal bool HasRavePrey => opponent != null && opponent.state == FState.Launched && opponent.health > 0f && !JuggleSpentOn(opponent);

        static bool JuggleSpentOn(Fighter foe) => foe.JuggleFull;

        /// <summary>
        /// A launcher has landed and a blow is waiting: he leaps after the foe with it, whatever he plays in the air. True when he is on his way. <paramref name="set"/> picks the strike.
        /// </summary>
        internal bool LeapAfter(YamanekoMoves set)
        {
            if (!moveHit || !Grounded || !HasRavePrey || _buffer is Btn.None or Btn.X || _bufferAge > FairT.chainBuffer) return false;
            var strike = Armed(set.Select(_buffer, 0, Mathf.Min(0, _bufferDy), true, this));
            if (strike == null || !strike.airborne) return false;
            ConsumeBuffer();
            FaceTargetForAttack();
            _airJumpUsed = _airDashUsed = _jumpCut = false;
            _jumpBuf = 99;
            rb.linearVelocity = new Vector2(facing * 1.6f, RaveRise);
            rig.Squash(-0.1f);
            if (!OwnsTrait("leap", Pos, new Vector2(facing, 1f).normalized, 1f)) Vfx.I?.Dust(Pos, 0.7f, -facing);
            if (PresentsCombat) CombatAudio?.PlayAt(Pos, "move_jump");
            StartMove(strike);
            _airAttackUsed = _fromJump = true;
            return true;
        }

        /// <summary>
        /// One frame on the way to a strike in the air, <paramref name="left"/> frames before it lands: he goes to where the thrown foe will be, <paramref name="ahead"/> metres short of him
        /// and <paramref name="over"/> metres above. No faster than a dash, and only at a foe who is in the air.
        /// </summary>
        internal void Stalk(float ahead, float over, int left)
        {
            if (Grounded && moveFrame > 1 || !HasRavePrey) return;
            float t = Mathf.Max(1, left) / 60f;
            Vector2 v = opponent.LogicVelocity;
            float fall = Physics2D.gravity.y * opponent.rb.gravityScale;
            float x = Mathf.Clamp(opponent.Pos.x + v.x * t, StageMin, StageMax) - facing * ahead;
            float y = Mathf.Max(Floor + 0.12f, Mathf.Max(Floor, opponent.Pos.y + v.y * t + 0.5f * fall * t * t) + over);
            rb.linearVelocity = new Vector2(Mathf.Clamp((x - Pos.x) / t, -RaveSpeed, RaveSpeed), Mathf.Clamp((y - Pos.y) / t, -RaveSink, RaveRise));
        }

        /// <summary>A strike in the air has landed and a dash is waiting: it takes him on, and leaves him the strikes he has not used. True when he is gone.</summary>
        internal bool DashOutOfAir(bool more)
        {
            if (!moveHit || Grounded || _airDashUsed || !TakeDash(1, out int dir, air: true)) return false;
            PlayCancel(dir * facing);
            StartDash(dir, true);
            if (more) _airAttackUsed = false;
            return true;
        }

        /// <summary>The foe he has just struck is on his way to the wall.</summary>
        internal void NoteHurled()
        {
            if (!moveHit || opponent == null || opponent.state != FState.Launched || _hurled == opponent) return;
            (_hurled, _hurledLeft) = (opponent, HurledFrames);
        }

        /// <summary>One frame of the weapon's own clocks (Fighter.Style.Hooks.cs): the rave ends as he stands again, and the wall gives back whom he hurled at it, once.</summary>
        void WildcatStep()
        {
            if (moves is not YamanekoMoves set) return;
            set.Watch(this);
            if (_hurled == null) return;
            var foe = _hurled;
            if (--_hurledLeft <= 0 || !foe.isActiveAndEnabled || foe.state != FState.Launched || foe.health <= 0f) { _hurled = null; return; }
            int wall = foe.WallSide;
            if (wall == 0 || foe.LogicVelocity.x * wall < -0.1f) return;
            _hurled = null;
            foe.rb.linearVelocity = new Vector2(-wall * OffWall.x, OffWall.y);
            foe._lastVy = OffWall.y;
            foe.stateFrame = 0;                          // he has only just been thrown: the deck does not take him yet
            foe.rig?.Squash(0.16f);
            Vector2 at = foe.Pos + new Vector2(wall * 0.2f, 0.9f);
            if (!OwnsTrait("wall", at, new Vector2(-wall, 0f), 1f)) Vfx.I?.Dust(at, 1.2f, -wall);
            GameFeel.Shake(0.22f);
            GameFeel.Hitstop(5);
            if (PresentsCombat) CombatAudio?.PlayAt(at, "body_bounce", SfxKind.Thud);
        }
    }
}
