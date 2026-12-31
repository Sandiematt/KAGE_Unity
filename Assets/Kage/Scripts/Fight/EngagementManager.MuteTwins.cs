using UnityEngine;

namespace Kage
{
    public sealed partial class EngagementManager
    {
        Fighter _scissorsA, _scissorsB;

        // Valid only during this frame's input and move selection. Never a second independent token.
        internal bool Crossing(Fighter f) => _scissorsA != null && (f == _scissorsA || f == _scissorsB);

        static bool FreeTwin(Fighter f) => f.controlEnabled && f.Grounded && !f.PendingBlow && !f.IsBound &&
            !f.Pinned && !f.HeldForChain && !f.SwordBroken && f.Thing == null &&
            f.state is FState.Idle or FState.Walk or FState.Run or FState.Crouch;

        // After seating and before either input is polled. No part of a crossing can be queued for later.
        void ArrangeTwins()
        {
            _scissorsA = _scissorsB = null;
            if (!Coordinated || _token != null) return;
            // Advance may just have released the lead's turn after an interruption. The other
            // blade still owns that turn, even if a third foe has taken the lead's place.
            foreach (var f in _engaged)
                if (f.IsAttacking && f.move.id == OrderMuteMoves.Cross && f.PendingBlow)
                {
                    _token = f;
                    return;
                }
            if (_answer != null) return;
            Fighter a = null;
            foreach (var b in _engaged)
            {
                if (b.CharacterId != OrderMute.Id || !Shares(b) || !FreeTwin(b) || !b.ctx.Clock.Advances(b)) continue;
                if (a == null) { a = b; continue; }
                var kage = a.opponent;
                if (a.team != b.team || b.opponent != kage || !kage.Grounded || kage.IsDown || kage.InChain ||
                    kage.Art != null || kage.state is FState.Thrown or FState.Launched or FState.Hitstun ||
                    !a.SameFloor(kage) || !b.SameFloor(kage) || !Opposite(a, b, kage) ||
                    Distance(a) > 1.44f || Distance(b) > 1.44f) continue;
                var first = AIInputSource.Of(a);
                var second = AIInputSource.Of(b);
                if (!first.CrossReady || !second.CrossReady) continue;
                Fighter lead = MayAttack(a) ? a : b;
                if (!TryAttack(lead)) return;
                _scissorsA = lead;
                _scissorsB = lead == a ? b : a;
                _since[_scissorsB] = 0;
                return;
            }
        }
    }

    public partial class AIInputSource
    {
        Fighter _twin;
        bool _paired, _loneTwin;
        int _vaultRest, _crossRest, _open, _lastStroke;
        internal bool Vaults { get; private set; }
        internal bool CrossReady { get; private set; }

        static bool Partner(Fighter f, Fighter self) => f != null && f != self && f.team == self.team &&
            f.CharacterId == OrderMute.Id && f.isActiveAndEnabled && f.state != FState.KO && f.health > 0;

        void ClearTwinPlan()
        {
            DropPattern();
            DropChain();
            DropGuard();
            _plan.Clear();
            _curLeft = _comboLeft = _think = 0;
        }

        // A special press is reserved for a manoeuvre. All damaging presses still pass HoldBackIfWaiting.
        bool TwinInput(Fighter self, out FrameInput o)
        {
            o = default;
            Vaults = false;
            var kage = self.opponent;
            if (passive || LegacyReplay || self.ctx == null || kage == null || !Eager) return false;
            var group = self.ctx.Engagement;
            if (!_paired)
                foreach (var f in self.ctx.Fighters)
                    if (Partner(f, self)) { _twin = f; _paired = true; break; }
            if (_paired && _loneTwin && Partner(_twin, self))
            {
                _loneTwin = CrossReady = false;
                _open = _crossRest = _vaultRest = 0;
                attackRate = self.Character.attackRate;
            }
            if (_paired && !_loneTwin && !Partner(_twin, self))
            {
                _loneTwin = true;
                CrossReady = false;
                attackRate = 1f;
                ClearTwinPlan();
            }
            if (_vaultRest > 0) _vaultRest--;
            if (_crossRest > 0) _crossRest--;
            if (group.Crossing(self))
            {
                ClearTwinPlan();
                CrossReady = false;
                _crossRest = 210;
                o.x = true;
                return true;
            }
            // Never queue a second cut during recovery. A survivor commits sooner but leaves his guard
            // down for eight extra frames after the last live frame has passed and recovery has finished.
            if (self.IsAttacking && self.move.id.StartsWith("mute.", System.StringComparison.Ordinal))
            {
                if (_lastStroke != self.StateEntries)
                {
                    _lastStroke = self.StateEntries;
                    ClearTwinPlan();
                }
                if (self.InAttackMove && self.moveFrame > Fighter.LastActiveFrame(self.move))
                {
                    if (_loneTwin) _open = 8;
                    else if (self.move.id != OrderMuteMoves.Cross && _crossRest <= 0) CrossReady = true;
                }
                return true;
            }
            if (self.Busy) { _open = 0; return false; }
            if (_open > 0) { _open--; return true; }
            if (!_paired || _loneTwin || !group.Coordinated || !group.IsEngaged(self) ||
                !group.IsEngaged(_twin) || _twin.opponent != kage || !self.SameFloor(kage) ||
                !_twin.SameFloor(kage) || !self.Grounded || !kage.Grounded || kage.IsDown ||
                kage.InChain || kage.Art != null || self.Thing != null || self.CommittedToAttack ||
                self.state is not (FState.Idle or FState.Walk or FState.Run or FState.Crouch)) return false;

            float dx = kage.Pos.x - self.Pos.x, dist = Mathf.Abs(dx);
            int toward = dx > 0 ? 1 : -1;
            bool together = (kage.Pos.x - _twin.Pos.x) * toward > 0;
            float room = toward > 0 ? self.StandMax - kage.Pos.x : kage.Pos.x - self.StandMin;
            if (together && dist < EngagementManager.Distance(_twin) && dist <= 2.15f && room >= 1.38f &&
                _vaultRest <= 0 && _twin.Grounded && !_twin.IsAttacking && !kage.IsAttacking &&
                group.MayAttack(self) && !group.ShouldAnswer(self))
            {
                ClearTwinPlan();
                Vaults = true;
                _vaultRest = 130;
                o.x = true;
                return true;
            }
            if (together || kage.IsAttacking || group.ShouldAnswer(self)) return false;

            // Keep the free flank in range. Once both blades have had a turn, let the slower one
            // finish recovery so there is a frame in which both can start Scissors.
            bool join = CrossReady && Of(_twin) is { CrossReady: true, PressesOn: true, passive: false } &&
                _twin.InAttackMove && _twin.moveFrame > Fighter.LastActiveFrame(_twin.move) &&
                EngagementManager.Distance(_twin) <= 1.44f;
            if (!join && group.MayAttack(self)) return false;
            if (dist > 1.22f) o.dx = toward;
            else if (dist < .98f && (toward > 0 ? self.Pos.x - self.StandMin : self.StandMax - self.Pos.x) > .45f)
                o.dx = -toward;
            return true;
        }
    }
}
