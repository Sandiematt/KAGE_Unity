using UnityEngine;

namespace Kage
{
    /// <summary>
    /// A fighter and the things of the arena (SAN-339, docs/things-to-throw.md). Beside one the Punch button picks it up instead of striking. With it in his hands he walks and jumps,
    /// every attack button throws it where the stick points, Guard puts it down, and he neither dashes nor climbs. It is quick (the owner, 2027-01-02: "like Brawlhalla"): it is in his hands two frames after the
    /// press, a throw that is pressed while he takes it goes off at once, and he runs with it. Whatever else happens to him makes him drop it
    /// (<see cref="MayHold"/>), which <see cref="ArenaThings"/> looks after on every frame.
    /// <para><b>The hard rule.</b> <see cref="ThingStep"/> is only called when the fight has things (<see cref="FightContext.Things"/>). Without them no press is looked at here.</para>
    /// </summary>
    public partial class Fighter
    {
        /// <summary>The thing in his hands, or null.</summary>
        public ArenaThing Thing { get; internal set; }

        /// <summary>What he would pick up by pressing Punch now, or null: for the prompt, and the same test the press goes by.</summary>
        public ArenaThing ThingInReach => ctx?.Things is { } things && Thing == null && Grounded && ThingStance && !FoeBefore() ? things.Beside(this) : null;

        /// <summary>A foe picks things up when his mind says so, and not by a punch thrown beside one.</summary>
        [System.NonSerialized] internal bool wantsThing;
        /// <summary>The velocity a foe's mind has worked out for the throw he is about to begin; without it the throw goes as Kage's does.</summary>
        [System.NonSerialized] internal Vector2? throwAim;

        ArenaThing _reaching;
        bool _throwsNext;           // he has asked for the throw while he was still taking it up

        bool ThingStance => state is FState.Idle or FState.Walk or FState.Run or FState.Crouch or FState.Skid || (state == FState.Land && stateFrame >= _landingLock);

        /// <summary>He is in a state that a thing stays in his hands in.</summary>
        internal bool MayHold => isActiveAndEnabled && !HeldForChain && (state is FState.Idle or FState.Walk or FState.Run or FState.Crouch or FState.Skid or FState.Air or FState.Land ||
            (state == FState.Attack && (Things.Is(move) || OrderPowderMoves.Throws(move))));

        /// <summary>Somebody to strike stands right before him.</summary>
        bool FoeBefore()
        {
            float near = Tuning.Get<ThingTuning>().foeNear;
            foreach (var foe in Targets)
            {
                float ahead = (foe.Pos.x - Pos.x) * facing;
                if (foe.state != FState.KO && ahead > -.2f && ahead < near && Mathf.Abs(foe.Pos.y - Pos.y) < 1.2f) return true;
            }
            return false;
        }

        /// <summary>Before his presses are taken, in a fight with things: what they mean beside one, and with one in his hands.</summary>
        void ThingStep(ref FrameInput inp)
        {
            if (Thing == null)
            {
                if (_reaching != null)
                {
                    if (IsAttacking && Things.Is(move))
                    {
                        StepsToThing();
                        if (isPlayer) _throwsNext |= inp.p || inp.k || inp.s;
                        inp.p = inp.k = inp.s = inp.x = false;      // or a press made on the way would strike with his hands full
                    }
                    else _reaching = null;      // he was struck out of it
                }
                if (!inp.p || !(isPlayer || wantsThing) || ThingInReach is not { } thing) return;
                inp.p = false;
                _reaching = thing;
                _throwsNext = false;
                if (Mathf.Abs(thing.Feet.x - Pos.x) > .1f) SetFacing(thing.Feet.x - Pos.x);
                _presses.Clear();
                StartMove(Things.For(this).pickUp);
                return;
            }
            // his hands are full
            bool throws = inp.p || inp.k || inp.s || _throwsNext;
            inp.p = inp.k = inp.s = inp.x = inp.dash = inp.tapLeft2 = inp.tapRight2 = false;
            inp.ability = 0;
            if (!isPlayer) { inp.dashHeld = false; _walkHeld = 0f; }
            // out of the taking straight into the throw
            bool still = state == FState.Attack && isPlayer && Things.Picks(move);
            if (state == FState.Attack && !(still && throws)) return;
            _throwsNext = false;
            if (inp.guard) { ctx.Things.PutDown(this); return; }
            bool air = state == FState.Air;
            if (!throws || (air ? _airAttackUsed : !Grounded || !ThingStance && !still)) return;
            if (!air)
            {
                if (inp.dx != 0) SetFacing(inp.dx);
                else FaceTargetForAttack();
            }
            // up and ahead at once: on a slant
            if (isPlayer && inp.dy > 0 && inp.dx != 0) throwAim = new Vector2(.74f * facing, .80f) * (Thing.Numbers.speed * Tuning.Get<ThingTuning>().slantFaster);
            else if (isPlayer) throwAim = null;
            var m = Things.For(this);
            StartMove(inp.dy > 0 ? air ? m.airUp : m.up : inp.dy < 0 ? air ? m.airDown : m.down : air ? m.airAhead : m.ahead);
            if (air) _airAttackUsed = _fromJump = true;
        }

        /// <summary>He stays this far from the end of a ledge as he steps to a thing, metres: a throw gives him a small push back.</summary>
        const float OffTheEdge = .3f;

        /// <summary>Until his hands are on it he steps in or back to where the clip takes hold from, and never off his ledge for it.</summary>
        void StepsToThing()
        {
            int left = Things.For(this).lifts - moveFrame;
            if (left <= 0) return;
            float to = Mathf.Clamp(_reaching.Feet.x - Things.TakenFrom * facing, StandMin + OffTheEdge, StandMax - OffTheEdge) - Pos.x;
            // the pick-up has no travel of its own, so AttackUpdate takes 16 m/s2 off this again
            float speed = to / (left * Time.fixedDeltaTime);
            rb.linearVelocity = new Vector2(Mathf.Clamp(speed + Mathf.Sign(speed) * Mathf.Min(16f * Time.fixedDeltaTime, Mathf.Abs(speed)), isPlayer ? -11f : -6f, isPlayer ? 11f : 6f), rb.linearVelocity.y);
        }

        /// <summary>The frame of the pick-up at which it leaves the floor: his, if it still lies there.</summary>
        internal void LiftsThing()
        {
            var thing = _reaching;
            _reaching = null;
            if (thing != null && Thing == null && ctx?.Things is { } things && things.Reaches(this, thing)) things.Take(this, thing);
        }

        /// <summary>The frame a throw lets go on. True when <paramref name="m"/> is such a throw, so no shot of any other kind comes of it.</summary>
        bool ReleasesThing(MoveDef m)
        {
            if (OrderPowderMoves.Throws(m)) { ctx.Things?.LetsGo(this, m.id); return true; }        // his own keg (ArenaThings.Powder.cs)
            if (OrderLampMoves.Casts(m)) { LampFires.Cast(this, m); return true; }                  // fire (LampFires.cs)
            if (!Things.Is(m)) return false;
            if (Thing != null) ctx.Things?.Throw(this, m.id, throwAim);
            throwAim = null;
            return true;
        }
    }
}
