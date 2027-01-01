using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// What Tenkai's rifts ask of the fighter (<see cref="TenkaiMoves"/>). A rift is the style's place (<see cref="StylePlace"/>, <c>TryPlaceAnswer</c>): one opens where the Overhead Breach or the
    /// Special lands, one where a White Horizon goes that was held back to the full, and a breach held back tears the air whether it meets anybody or not. Two may stand at once, each at a height of
    /// its own. An answer uses one up, the Dual-Horizon Sever all of them. Here is what the shared hook does not do: a step that ends at a ledge's end as well as at a foe, a gate and the arena's
    /// edge, rifts that go when he falls, the sever, and the cut a Hanging Retreat leaves behind.
    /// </summary>
    public partial class Fighter
    {
        /// <summary>He turns to the rift he answers, wherever the foe has gone. Out of his stance the Closing Cut begins with the swords wound up, not down in the breach.</summary>
        internal void TurnToRift()
        {
            if (_answerMove != move) return;
            float to = _answerAt.x - Pos.x;
            if (Mathf.Abs(to) > 0.1f) SetFacing(to, true);
            if (move == TenkaiMoves.Close && _stateEntries != _riftFrom + 1) _moveTime = moveFrame = TenkaiMoves.CloseWound;
        }

        int _riftFrom = -9;         // the breach he is in with the swords still in the ground, by its state entry

        /// <summary>From here on in the breach the swords are in the ground (<paramref name="down"/>), or they are on their way back up: an answer that starts now goes on from there.</summary>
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
        internal void LandFromRift()
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            if (_answerMove == move) RiftShuts(_answerAt);
        }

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

        /// <summary>Metres a short blow may step on top of its own way, and how fast.</summary>
        const float StepsUp = 0.6f, StepUpSpeed = 8f;

        /// <summary>
        /// One frame of a fist's or a boot's way in: a foe who would stand just out of its <paramref name="reach"/> is stepped up to, over the <paramref name="left"/> frames until his skip comes down.
        /// <paramref name="own"/>: how far the move carries him by itself. One who is further off is none of its business: it misses.
        /// </summary>
        internal void StepUp(float reach, float own, int left)
        {
            if (!Grounded || opponent == null || opponent.state is FState.Down or FState.KO) return;
            float done = 0f;
            foreach (var e in move.motions) for (int f = e.from; f <= e.to && f <= moveFrame; f++) done += e.vel.x / 60f;
            float lack = (opponent.Pos.x - Pos.x) * facing - (own - done) - reach;
            if (lack <= 0.02f || lack > StepsUp) return;
            rb.linearVelocity += new Vector2(facing * Mathf.Min(StepUpSpeed, lack / left * 60f), 0f);
        }

        Vector2 _leftAt;            // where the Hanging Retreat began: what he cuts is what stands before that spot

        /// <summary>He leaves a cut hanging where he stands, an arm and half a sword ahead of him.</summary>
        internal void LeaveCut() => _leftAt = new Vector2(Pos.x + facing * TenkaiMoves.CutAhead, FloorAt(Pos.x, Pos.y) + TenkaiMoves.RiftHigh);

        /// <summary>Where it hangs, for its picture.</summary>
        internal Vector2 LeftAt => _leftAt;

        /// <summary>It opens, whether he is still near or not.</summary>
        internal void CutLeft() => CutPlace(_leftAt, TenkaiMoves.HangingCut, move.id + ".place");

        /// <summary>He has torn the air himself, and nobody had to be there: a blow held back to the full, and on its last live frame it has met nobody.</summary>
        internal void TearTheAir(float ahead, float high)
        {
            if (HoldPower < 1f || moveHit) return;
            LeavePlace(new Vector2(Mathf.Clamp(Pos.x + facing * ahead, StageMin, StageMax), Floor + high), high);
        }

        /// <summary>A rift <paramref name="ahead"/> metres in front of him, for a check or a picture.</summary>
        public void OpenRift(float ahead, float high = TenkaiMoves.RiftHigh)
        {
            TenkaiRift.Watch(this);
            LeavePlace(new Vector2(Pos.x + facing * ahead, Floor + high), high);
        }

        /// <summary>There is a rift to answer.</summary>
        internal bool RiftOpen => _places.Count > 0;

        /// <summary>He stands with the two crossed and is about to close every rift at once: none of them runs out on him.</summary>
        bool Gathering => state == FState.Attack && move != null && move.id == TenkaiMoves.SeverId && moveFrame <= TenkaiMoves.SeverCuts;

        static readonly List<(Vector2 from, Vector2 to)> SeverLines = new();

        /// <summary>
        /// The swords are flung apart and every rift goes with them, wherever it stands: each bursts, and with two open the line from the one to the other is cut through as well. Whoever is in the way of any
        /// of it is struck once.
        /// </summary>
        internal void SeverRifts()
        {
            if (_places.Count == 0) return;
            SeverLines.Clear();
            foreach (var p in _places)
            {
                SeverLines.Add((p.at, p.at));
                SeverLines.Add((p.at + Vector2.down * 0.5f, p.at + Vector2.up * 0.5f));
                if (!OwnsTrait("sever", p.at, new Vector2(facing, 0f), TenkaiMoves.SeverWide)) Vfx.I?.CrossedSteel(p.at, Vector2.right, fxMain, fxCore, 0.8f);
            }
            if (_places.Count > 1)
            {
                SeverLines.Add((_places[0].at, _places[1].at));
                OwnsTrait("horizon", _places[0].at, _places[1].at - _places[0].at, 1f);
            }
            if (PresentsCombat)
            {
                GameFeel.Shake(0.6f);
                foreach (var p in _places) CombatAudio?.PlayAt(p.at, "wpn_tenkai_close", SfxKind.Counter);
            }
            _places.Clear();
            if (ctx == null) return;
            var w = TenkaiMoves.SeverCut;
            foreach (var foe in ctx.Fighters.ToArray())
            {
                if (foe == null || foe == this || !foe.isActiveAndEnabled || foe.health <= 0f || !ExternalHit.CanTarget(this, foe)) continue;
                if (!ExternalHit.FindContact(ctx.Physics, foe, SeverLines, w.radius, out var zone, out var contact)) continue;
                float away = foe.Pos.x >= Pos.x ? 1f : -1f;
                ExternalHit.Deliver(this, foe, new HitInfo
                {
                    attacker = this, w = w, dmg = StyleScale(DamageCalc.For(this, foe, w.dmg, false, !w.fixedDamage), Style.damageMul), kb = new Vector2(w.kb.x * away, w.kb.y),
                    posture = Style.postureMul * _levelPosture, zone = zone, contact = contact, moveId = TenkaiMoves.SeverId + ".rift", window = -1, origin = HitOrigin.Projectile, strikeVector = w.strikeVector,
                }, out _);
            }
        }

        /// <summary>
        /// Once a frame, after the hits. He is off his feet, thrown, beaten or taken out of the fight's hands: his rifts close unused. Each keeps its height over the deck it stands on.
        /// </summary>
        internal void KeepRift()
        {
            if (_places.Count == 0) return;
            if (state is FState.Launched or FState.Down or FState.Thrown or FState.KO or FState.Ultimate or FState.Victory) { _places.Clear(); return; }
            for (int i = 0; i < _places.Count; i++)
            {
                var p = _places[i];
                p.at.y = FloorAt(p.at.x, p.at.y) + (p.high > 0f ? p.high : TenkaiMoves.RiftHigh);
                _places[i] = p;
            }
        }

        /// <summary>The most rifts there can be to see: two that stand, and one that is being answered.</summary>
        internal const int RiftsSeen = 3;

        /// <summary>
        /// The rifts as they are to be seen, 0 to <see cref="RiftsSeen"/> - 1: which one it is (a number of its own, as long as it lives), where, and how much of its time is left (1 to 0). An answered one
        /// stays whole until the swords go through it. False when there is none at that index.
        /// </summary>
        internal bool RiftSeen(int index, out int id, out Vector2 at, out float left)
        {
            (id, at, left) = (0, default, 0f);
            if (Style?.placeMarks == null) return false;
            if (index < _places.Count)
            {
                var p = _places[index];
                (id, at, left) = (p.id, p.at, Gathering ? 1f : p.left / (float)Style.placeFrames);
                return true;
            }
            if (index > _places.Count || _answerMove == null || move != _answerMove || state != FState.Attack || _stateEntries != _answerEntry) return false;
            (id, at, left) = (_answerId, _answerAt, 1f);
            return moveFrame < (move == TenkaiMoves.Close ? TenkaiMoves.CloseCuts : TenkaiMoves.LeapTo);
        }
    }
}
