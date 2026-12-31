using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Nagi when nobody is heard (<see cref="NagiHush.Lost"/>). The shared AI sees Kage, so it is not asked then: Nagi goes softly to a good distance from the last noise and strikes at it, a few times at
    /// most, and then listens. No guard, no parry and no step back either: what is not heard can't be read. That is what he gets for his quiet feet.
    /// </summary>
    public partial class AIInputSource
    {
        bool _blind;
        int _blindWait, _blindBlows, _blindSlot;

        bool HushInput(Fighter self, out FrameInput o)
        {
            o = default;
            if (passive || LegacyReplay || self.ctx == null || self.opponent == null || self.Phases == null || self.Phases.Index == 0) { _blind = false; return false; }
            var hush = NagiHush.Of(self);
            if (hush == null) return false;
            var t = Tuning.Get<NagiTuning>();
            if (!hush.Lost)
            {
                if (_blind) { _blind = false; ForgetPlans(); }
                // the head comes round first
                return !self.Busy && hush.FoundFor < t.foundWait;
            }
            _rng ??= self.ctx.Random.Stream("ai/" + self.FighterId);
            if (!_blind)
            {
                _blind = true;
                ForgetPlans();
                (_blindWait, _blindBlows, _blindSlot) = (Mathf.Max(0, t.lostWaitFrom - 18), 0, 0);      // the turn of the head was the first of it
            }
            if (self.Busy || self.Phases.HasDeferredEntry) return true;

            float way = hush.Mark - self.Pos.x, far = Mathf.Abs(way);
            if (_blindWait > 0)
            {
                _blindWait--;
                // softly to where the bell reaches the mark
                if (far > 3.0f) o.dx = way > 0f ? 1 : -1;
                else if (far < 1.5f && _blindWait > 8) o.dx = way > 0f ? -1 : 1;
                return true;
            }
            int slot = 0;
            if (_blindBlows >= t.lostBlows)
            {
                slot = SlotOf(self, NagiAbilities.Listen);
                if (slot == 0 || !self.AbilityReady(slot)) slot = 0;
                _blindBlows = 0;
            }
            else
            {
                // the signature when it is ready and he is where it lands; else one of the others, never the same twice
                float sum = 0f;
                foreach (var id in NagiAbilities.Blind)
                {
                    int s = SlotOf(self, id);
                    if (s == 0 || s == _blindSlot || !self.AbilityReady(s)) continue;
                    var a = AbilityCatalog.Get(id);
                    if (a == null || far < a.range.x - 0.2f || far > a.range.y) continue;
                    float w = id == NagiAbilities.DeadCalm ? 2.5f : 1f;
                    sum += w;
                    if (R() * sum < w) slot = s;
                }
                if (slot > 0) { _blindBlows++; _blindSlot = slot; }
            }
            _blindWait = t.lostWaitFrom + N(Mathf.Max(1, t.lostWaitTo - t.lostWaitFrom + 1));
            if (slot > 0) o.ability = slot;
            else if (far > 2.6f) o.dx = way > 0f ? 1 : -1;
            return true;
        }

        /// <summary>Whatever was planned with open eyes is dropped.</summary>
        void ForgetPlans()
        {
            DropPattern();
            DropChain();
            DropGuard();
            _plan.Clear();
            _curLeft = _comboLeft = _think = 0;
        }
    }
}
