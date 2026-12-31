using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The foe between the horns of Ryūjin (<see cref="RyujinMoves.Fork"/>, <see cref="RyujinMoves.Claim"/>). The catch itself is the style's (<see cref="WeaponStyle.catchMoves"/>). Here he is
    /// held: his body goes with the fork, up on the catch and down before the thrust, so that the thrust finds him from however high or low he fell.
    /// </summary>
    public partial class Fighter
    {
        Fighter _onHorns;

        /// <summary>One frame of holding him, from the catch until the thrust goes in. It takes nobody but whom this fork has caught, and lets go of whoever is out of the fall.</summary>
        internal void HoldOnHorns()
        {
            if (move == RyujinMoves.Fork) _onHorns = CaughtFalling ? _onHorns ?? CaughtBy(move) : null;
            var foe = _onHorns;
            if (foe == null || !foe.isActiveAndEnabled || foe.state != FState.Launched || foe.health <= 0f) { _onHorns = null; return; }
            Vector2 horns = rig.World(B.Sword, Vector2.Lerp(def.bladeBaseLocal, StaticBladeTip, RyujinMoves.HornsMiddle));
            float s = Mathf.Abs(foe.transform.lossyScale.y);
            // his hips to the middle of the fork. He never touches the deck in it: that would end his fall
            var to = new Vector2(Mathf.Clamp(horns.x, StageMin, StageMax), Mathf.Max(horns.y - foe.def.pivot[(int)B.Hips].y * s, foe.Floor + 0.12f));
            float most = RyujinMoves.HornsSpeed * Mathf.Min(1f, ReferenceMass / foe.rb.mass * foe.KnockbackTaken);      // a heavy one comes along more slowly
            foe.rb.linearVelocity = Vector2.ClampMagnitude((to - foe.rb.position) / Time.fixedDeltaTime, most);
        }

        Fighter CaughtBy(MoveDef fork)
        {
            foreach (var (w, t) in _hitLog)
                if (fork.hits.Contains(w) && t is Fighter foe && foe.state == FState.Launched && !foe._absorbedHit) return foe;
            return null;
        }
    }
}
