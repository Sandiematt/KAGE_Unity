using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Who may attack (SAN-83): at most <see cref="EngagementTuning.maxAttackers"/> foes are <b>engaged</b> at once; the
    /// others wait at a distance and circle (<see cref="AIInputSource"/>). Foes are the fighters not on Kage's team (team 0);
    /// Kage's side is never limited. One per fight (<see cref="FightContext.Engagement"/>), updated by the fight loop at the
    /// start of every frame, after targets are picked and before input (ADR-0002).
    /// <para>The rules, in order, each frame:</para>
    /// <list type="number">
    /// <item>An engaged foe that is knocked out, gone (inactive) or has no target leaves its place.</item>
    /// <item>Free places go to the waiting foes nearest to their targets, a mini-boss counted <see cref="EngagementTuning.miniBossLead"/> nearer (ties: fighter order). So when an engaged foe is
    /// defeated, the nearest waiting foe takes its place on the next frame.</item>
    /// <item>The engaged foe farthest from its target gives its place to the nearest waiting foe when that one is
    /// <see cref="EngagementTuning.swapMargin"/> nearer, but only while it is not committed to an attack
    /// (<see cref="Fighter.CommittedToAttack"/>).</item>
    /// <item>A foe who has waited too long takes the place of the one who has had his the longest (<see cref="EngagementTuning.waitLimit"/>).</item>
    /// </list>
    /// A foe that isn't engaged can't attack: its attack buttons are dropped at the input phase
    /// (<see cref="Fighter.PollInput"/>), whatever drives it. Together with rule 3 this means every foe in an attack move is
    /// engaged, so no more than maxAttackers foes are ever <see cref="Fighter.InAttackMove"/> on the same frame.
    /// With one foe it is always engaged and nothing changes.
    /// </summary>
    public sealed class EngagementManager
    {
        readonly List<Fighter> _engaged = new();
        Fighter _token, _answer, _opener, _target, _last;
        int _gap, _answerLeft, _turn;
        bool _pincerFinish;
        internal bool Coordinated { get; private set; }

        /// <summary>The engaged foes, in the order they took their places.</summary>
        public IReadOnlyList<Fighter> Engaged => _engaged;

        public int MaxAttackers => Mathf.Max(0, Tuning.Get<EngagementTuning>().maxAttackers);

        /// <summary>True for a fighter whose attacks the manager limits: a foe (any team but Kage's).</summary>
        public static bool Limits(Fighter f) => f != null && f.team != 0;

        public bool IsEngaged(Fighter f) => _engaged.Contains(f);

        /// <summary>True when <paramref name="f"/> may attack this frame: Kage's side always, a foe only when engaged.</summary>
        public bool MayAttack(Fighter f)
        {
            if (!Limits(f)) return true;
            if (!IsEngaged(f)) return false;
            if (!Coordinated) return true;
            if (_answer != null && IsEngaged(_answer) && _answer.input is AIInputSource { passive: false } && f != _answer) return false;
            return _token == null ? !LeavesTheTurn(f) : _token == f;
        }

        /// <summary>The rules for turns and places hold among foes who press on (AIInputSource.Pressure.cs): not in Act II, and not for a foe driven some other way.</summary>
        static bool Shares(Fighter f) => f != null && f.input is AIInputSource { passive: false, PressesOn: true };
        static bool MiniBoss(Fighter f) => Shares(f) && Finishers.TierOf(f) == FinisherTier.MiniBoss;

        /// <summary><paramref name="f"/> struck last, and a partner beside Kage is free to go now (<see cref="EngagementTuning.turnFrames"/>). A mini-boss yields only to another.</summary>
        bool LeavesTheTurn(Fighter f)
        {
            if (f != _last || _turn <= 0 || !Shares(f)) return false;
            float reach = Tuning.Get<EngagementTuning>().turnReach;
            foreach (var partner in _engaged)
                if (partner != f && (MiniBoss(partner) || !MiniBoss(f)) && !partner.Busy && partner.Grounded && partner.opponent == f.opponent && Distance(partner) <= reach && Shares(partner)) return true;
            return false;
        }

        internal bool TryAttack(Fighter fighter)
        {
            if (!MayAttack(fighter)) return false;
            if (!Coordinated || !Limits(fighter)) return true;
            _token = fighter;
            _gap = Tuning.Get<EngagementTuning>().attackGapFrames;
            _pincerFinish = fighter == _answer && _opener != null;
            if (fighter == _answer) ClearAnswer();
            return true;
        }

        internal bool ShouldAnswer(Fighter fighter) => fighter == _answer && MayAttack(fighter);

        void ClearAnswer()
        {
            _answer = _opener = _target = null;
            _answerLeft = 0;
        }

        internal void ResetCoordination()
        {
            Coordinated = _pincerFinish = false;
            _token = _last = null;
            _gap = _turn = 0;
            _here.Clear();
            ClearAnswer();
        }

        static bool Opposite(Fighter first, Fighter second, Fighter target) =>
            (first.Pos.x - target.Pos.x) * (second.Pos.x - target.Pos.x) < 0f;

        internal void Contact(Fighter source, Fighter target, HitResult result)
        {
            if (!Coordinated || source == null) return;
            var tuning = Tuning.Get<EngagementTuning>();
            if (Limits(target))
            {
                if (result != HitResult.Hit || Limits(source)) return;
                if (_opener != null && (_opener == target || _answer == target)) ClearAnswer();
                if (!InFight(target) || IsEngaged(target)) return;
                _answer = target;
                _target = source;
                _opener = null;
                _answerLeft = tuning.answerFrames;
                return;
            }
            if (!IsEngaged(source)) return;
            if (result is HitResult.Hit or HitResult.Blocked)
            {
                _token = source;
                _gap = tuning.attackGapFrames;
            }
            if (source == _opener && result != HitResult.Blocked) ClearAnswer();
            if (result != HitResult.Blocked || _answer != null || _pincerFinish || source.opponent != target) return;
            foreach (var partner in _engaged)
            {
                if (partner == source || partner.opponent != target || partner.CommittedToAttack ||
                    partner.input is not AIInputSource { passive: false } || !Opposite(source, partner, target)) continue;
                _opener = source;
                _answer = partner;
                _target = target;
                _answerLeft = tuning.pincerFrames;
                break;
            }
        }

        static bool GroupFight(List<Fighter> fighters)
        {
            if (fighters.Count <= 2) return false;
            int foes = 0;
            foreach (var fighter in fighters)
            {
                if (!InFight(fighter)) continue;
                if (fighter.input is AIInputSource { LegacyReplay: true }) return false;
                if (Limits(fighter)) foes++;
            }
            return foes > 1;
        }

        static bool Outstanding(Fighter owner)
        {
            if (owner.PendingBlow) return true;
            foreach (var shot in owner.ctx.Projectiles)
                if (shot != null && shot.Owner == owner && shot.Alive) return true;
            foreach (var hazard in owner.ctx.Hazards)
                if (hazard != null && hazard.Owner == owner && hazard.Alive && !hazard.Armed) return true;
            return false;
        }

        bool AnswerValid(List<Fighter> fighters)
        {
            if (!fighters.Contains(_answer) || !InFight(_answer) || _answer.opponent != _target ||
                _target == null || _target.state == FState.KO) return false;
            return _opener == null || (IsEngaged(_opener) && IsEngaged(_answer) && _opener.opponent == _target &&
                                       Opposite(_opener, _answer, _target));
        }

        void Advance(List<Fighter> fighters)
        {
            var tuning = Tuning.Get<EngagementTuning>();
            if (!tuning.groupCoordination || !GroupFight(fighters))
            {
                if (Coordinated) ResetCoordination();
                return;
            }
            Coordinated = true;
            if (_answer != null && (--_answerLeft < 0 || !AnswerValid(fighters))) ClearAnswer();
            if (_token == null)
                foreach (var fighter in _engaged)
                    if (fighter.PendingBlow) { _token = fighter; break; }
            if (_token == null) { if (_turn > 0) _turn--; return; }
            if (_gap > 0) _gap--;
            if (_gap <= 0 && (!InFight(_token) || !fighters.Contains(_token) || !Outstanding(_token)))
            {
                _last = _token;
                _turn = tuning.turnFrames;
                _token = null;
                _pincerFinish = false;
            }
        }

        /// <summary>The foes waiting their turn: in the fight, not engaged.</summary>
        public void Waiting(List<Fighter> fighters, List<Fighter> into)
        {
            into.Clear();
            foreach (var f in fighters) if (Limits(f) && InFight(f) && !_engaged.Contains(f)) into.Add(f);
        }

        /// <summary>The fight loop, each frame: applies the three rules above to <paramref name="fighters"/> (tick order).</summary>
        public void Update(List<Fighter> fighters)
        {
            for (int i = _engaged.Count - 1; i >= 0; i--)
                if (!InFight(_engaged[i]) || !fighters.Contains(_engaged[i])) _engaged.RemoveAt(i);

            int max = MaxAttackers;
            while (_engaged.Count > max) _engaged.RemoveAt(_engaged.Count - 1);
            Advance(fighters);
            while (_engaged.Count < max)
            {
                var w = _answer != null && !IsEngaged(_answer) ? _answer : NearestWaiting(fighters);
                if (w == null) break;
                _engaged.Add(w);
            }

            bool promote = _answer != null && !IsEngaged(_answer);
            var near = promote ? _answer : NearestWaiting(fighters);
            if (near == null || _engaged.Count == 0) return;
            int far = -1;
            float farDist = float.MinValue;
            for (int i = 0; i < _engaged.Count; i++)
            {
                var e = _engaged[i];
                if (e.CommittedToAttack || e == _answer || e == _opener || (Coordinated && e.PendingBlow)) continue;
                float d = Rank(e);
                if (d > farDist) { farDist = d; far = i; }
            }
            if (far >= 0 && (promote || farDist - Rank(near) > Tuning.Get<EngagementTuning>().swapMargin)) _engaged[far] = near;
            Rotate(fighters);
        }

        readonly Dictionary<Fighter, int> _here = new();      // frames he has had his place, or, below zero, waited for one

        /// <summary>
        /// Everyone gets his turn: who has waited <see cref="EngagementTuning.waitLimit"/> frames takes the place of the foe who has had his the longest, unless
        /// that one is in the middle of something. A mini-boss gives his up only to another.
        /// </summary>
        void Rotate(List<Fighter> fighters)
        {
            var t = Tuning.Get<EngagementTuning>();
            if (!Coordinated || t.waitLimit <= 0) { _here.Clear(); return; }
            Fighter waits = null, had = null;
            int longest = -t.waitLimit, most = t.placeFrames;
            foreach (var f in fighters)
            {
                if (!Limits(f) || !InFight(f) || !Shares(f)) continue;
                _here.TryGetValue(f, out int n);
                n = IsEngaged(f) ? Mathf.Max(n, 0) + 1 : Mathf.Min(n, 0) - 1;
                _here[f] = n;
                if (n <= longest) { longest = n; waits = f; }
            }
            if (waits == null) return;
            foreach (var f in _engaged)
                if (_here.TryGetValue(f, out int n) && n >= most && (MiniBoss(waits) || !MiniBoss(f)) && f != _answer && f != _opener && !f.CommittedToAttack && !f.PendingBlow) { most = n; had = f; }
            if (had != null) _engaged[_engaged.IndexOf(had)] = waits;
        }

        Fighter NearestWaiting(List<Fighter> fighters)
        {
            Fighter best = null;
            float bestDist = float.MaxValue;
            foreach (var f in fighters)
            {
                if (!Limits(f) || !InFight(f) || _engaged.Contains(f)) continue;
                float d = Rank(f);
                if (d < bestDist) { bestDist = d; best = f; }
            }
            return best;
        }

        /// <summary>Taking part: built, active, not knocked out, with a target.</summary>
        static bool InFight(Fighter f) => f != null && f.isActiveAndEnabled && f.rb != null && f.state != FState.KO && f.opponent != null;

        /// <summary>His distance as places are given out: a mini-boss counts nearer than he is (<see cref="EngagementTuning.miniBossLead"/>).</summary>
        static float Rank(Fighter f) => Distance(f) - (MiniBoss(f) ? Tuning.Get<EngagementTuning>().miniBossLead : 0f);

        /// <summary>Horizontal distance from a foe to its target.</summary>
        public static float Distance(Fighter f) => Mathf.Abs(f.opponent.Pos.x - f.Pos.x);
    }
}
