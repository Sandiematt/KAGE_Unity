using UnityEngine;

namespace Kage
{
    /// <summary>
    /// What Tenkai's rift asks of the fighter (<see cref="TenkaiMoves"/>). The rift is the style's place (<see cref="StylePlace"/>, <c>TryPlaceAnswer</c>): it opens where the Overhead
    /// Breach lands, there is only ever one, and an answer uses it up. Here is what the shared hook does not do: a leap that ends at a ledge's end as well as at a foe, a gate and the
    /// arena's edge, and a rift that goes when he falls.
    /// </summary>
    public partial class Fighter
    {
        /// <summary>He turns to the rift he answers, wherever the foe has gone. Out of his stance the Closing Cut begins with the sword wound up, not down in the breach.</summary>
        internal void TurnToRift()
        {
            if (_answerMove != move) return;
            float to = _answerAt.x - Pos.x;
            if (Mathf.Abs(to) > 0.1f) SetFacing(to, true);
            if (move == TenkaiMoves.Close && _stateEntries != _riftFrom + 1) _moveTime = moveFrame = TenkaiMoves.CloseWound;
        }

        int _riftFrom = -9;         // the breach he is in with the sword still in the ground, by its state entry

        /// <summary>From here on in the breach the sword is in the ground (<paramref name="down"/>), or it is on its way back up: an answer that starts now goes on from there.</summary>
        internal void NoteBreach(bool down) => _riftFrom = down ? _stateEntries : -9;

        /// <summary>
        /// One frame of the leap into the rift, with <paramref name="left"/> frames of it to go, this one too. Where it ends is looked up anew each frame, so a foe who steps in the way or is
        /// knocked back moves the end with him.
        /// </summary>
        internal void LeapIntoRift(int left)
        {
            if (_answerMove != move) return;
            float go = (LeapEnd() - Pos.x) / Mathf.Max(1, left);
            rb.linearVelocity = new Vector2(go / Time.fixedDeltaTime, rb.linearVelocity.y);
        }

        /// <summary>His feet are down: he stands where he came to and does not coast on.</summary>
        internal void LandFromRift() => rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

        /// <summary>
        /// Where the leap ends: a little short of the rift, never behind him, and no further than to whoever stands in the way, the gate or the edge of the arena, and the end of the ledge
        /// he is on.
        /// </summary>
        float LeapEnd()
        {
            float far = Mathf.Max(0f, (_answerAt.x - Pos.x) * facing - TenkaiMoves.LeapShort);
            if (ctx != null)
                foreach (var foe in ctx.Fighters)
                {
                    if (foe == null || foe == this || foe.team == team || !foe.isActiveAndEnabled || foe.PassesThrough || Mathf.Abs(foe.Pos.y - Pos.y) >= PushClearance) continue;
                    float ahead = (foe.Pos.x - Pos.x) * facing;
                    if (ahead > 0f) far = Mathf.Min(far, Mathf.Max(0f, ahead - PushDistance(this, foe)));
                }
            return Mathf.Clamp(Pos.x + facing * far, StandMin, StandMax);
        }

        /// <summary>
        /// Once a frame, after the hits. He is off his feet, thrown, beaten or taken out of the fight's hands: his rift closes unused. The blow that tears it goes from over the foe's head to
        /// the floor, and first touches a near one high up and a far one low: the rift stays where it landed along the floor, and stands at the height both answers cut at.
        /// </summary>
        internal void KeepRift()
        {
            if (_placeLeft > 0) _place.y = FloorAt(_place.x, _place.y) + TenkaiMoves.RiftHigh;
            if (state is FState.Launched or FState.Down or FState.Thrown or FState.KO or FState.Ultimate or FState.Victory) _placeLeft = 0;
        }

        /// <summary>
        /// The rift as it is to be seen: where, and how much of its time is left (1 to 0). An answered one stays whole until the sword goes through it. False when there is none.
        /// </summary>
        internal bool RiftSeen(out Vector2 at, out float left)
        {
            (at, left) = (_place, 0f);
            if (_answerMove != null && move == _answerMove && state == FState.Attack && _stateEntries == _answerEntry)
            {
                (at, left) = (_answerAt, 1f);
                return moveFrame < (move == TenkaiMoves.Close ? TenkaiMoves.CloseCuts : TenkaiMoves.LeapTo);
            }
            if (_placeLeft <= 0 || Style?.placeMarks == null) return false;
            left = _placeLeft / (float)Style.placeFrames;
            return true;
        }
    }
}
