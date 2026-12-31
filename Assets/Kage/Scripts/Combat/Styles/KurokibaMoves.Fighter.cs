using UnityEngine;

namespace Kage
{
    /// <summary>
    /// What becomes of a foe on Kurokiba's hook (<see cref="KurokibaMoves"/>). The pull itself is the style's (<see cref="HookPull"/>, <c>PullStep</c>): it stops at arm's length and at the
    /// edge of the stage. Here is what it must not or cannot do.
    /// </summary>
    public partial class Fighter
    {
        Fighter _hauledTo;

        /// <summary>The foe the hook is drawing in now, and the one the Step In takes him to. For the picture (KurokibaFx).</summary>
        internal Fighter HookedFoe => _pullLeft > 0 ? _pulled : null;
        internal Fighter HauledTo => move?.id == "kurokiba.haul" ? _hauledTo : null;

        /// <summary>
        /// Each frame after the beard has come round, before the frame's pull: a foe beyond a wall or on another floor is let go, and one too heavy to come, or whose armour
        /// took the blow, brings Kage to him.
        /// </summary>
        internal void FollowHook(HitWindow beard, MoveDef stepIn)
        {
            Fighter rooted = null;
            if (_pullLeft > 0 && _pulled != null)
            {
                var foe = _pulled;
                bool reached = SameFloor(foe) && foe.Pos.x >= StageMin && foe.Pos.x <= StageMax;
                if (reached && ReferenceMass / foe.rb.mass * foe.KnockbackTaken >= KurokibaMoves.MovedAtLeast) return;      // he comes
                (_pulled, _pullLeft) = (null, 0);
                if (reached && foe.health > 0f) rooted = foe;
            }
            else
                foreach (var (w, t) in _hitLog)
                    if (w == beard && t is Fighter foe && foe._absorbedHit && foe.health > 0f && SameFloor(foe) && foe.Retreats(this)) { rooted = foe; break; }
            if (rooted == null || !Grounded) return;
            if (RoomTo(rooted) < 0.1f) return;                          // he stands at arm's length already
            SetFacing(rooted.Pos.x - Pos.x, true);
            StartMove(stepIn);
            if (PresentsCombat) CombatAudio?.PlayAt(Pos, "wpn_kurokiba_step", SfxKind.Thud);
            _hauledTo = rooted;
        }

        /// <summary>
        /// Each frame of the way home until the inside of the beard has him: a foe who was backing away when the edge met him comes along with the axe. The edge reaches 0.4 m further
        /// than the beard, and at that distance the beard is behind him already. Without this it passed in front of him and dragged nobody.
        /// </summary>
        internal void BringAlong()
        {
            if (_fled == null || _pullLeft > 0 || ctx.Clock.Frame - _fledAt > 45 || _fled.state != FState.Hitstun || _fled.health <= 0f || !SameFloor(_fled)) return;
            float comes = ReferenceMass / _fled.rb.mass * _fled.KnockbackTaken;
            if (comes < KurokibaMoves.MovedAtLeast) return;
            // quick enough that he is where the beard bites (KurokibaMoves.BeardReach) while it is still there
            float gap = Mathf.Abs(_fled.Pos.x - Pos.x) - KurokibaMoves.BeardReach;
            float step = Mathf.Max(KurokibaMoves.PullMetres / KurokibaMoves.PullFrames, gap / Mathf.Max(1, KurokibaMoves.HookBack + 4 - moveFrame));
            DrawIn(_fled, step * Mathf.Min(1f, comes), KurokibaMoves.PullStop);
        }

        /// <summary>The beard is home. With nobody on it the weight drops: the sound of the opening he leaves (the picture is KurokibaFx's).</summary>
        internal void HookCameHome()
        {
            if (!moveHit && PresentsCombat) CombatAudio?.PlayAt(Pos, "wpn_kurokiba_slack", SfxKind.Thud);
        }

        /// <summary>One frame of the step in, after the move's own travel: no further than to arm's length from the foe he holds on to, however fast the move is played.</summary>
        internal void HaulStep()
        {
            if (_hauledTo == null) return;
            var v = rb.linearVelocity;
            float ahead = Mathf.Min(v.x * facing, Mathf.Max(0f, RoomTo(_hauledTo)) / Time.fixedDeltaTime);
            rb.linearVelocity = new Vector2(ahead * facing, v.y);
        }

        /// <summary>Metres between him and arm's length from <paramref name="foe"/>.</summary>
        float RoomTo(Fighter foe) => Mathf.Abs(foe.Pos.x - Pos.x) - KurokibaMoves.PullStop;
    }
}
