using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    public partial class AIInputSource
    {
        internal bool UsesPatterns => Profiled && !LegacyReplay && T.attackPatterns;
        public string LastPattern { get; private set; }
        public int PatternsStarted { get; private set; }
        public int BlockContinuations { get; private set; }

        MoveSet _bookMoves;
        int _bookPhase;
        FightRandom _patternRng;
        AiTuning _bookTuning;
        AttackPattern[] _book;
        readonly Dictionary<AttackPattern, int> _readyAt = new();
        AttackPattern _pattern;
        Fighter _patternTarget;
        int _step, _pressedAt, _due, _freeAt;
        MoveDef _previous;
        PatternResult _result;

        bool HasBook(Fighter self)
        {
            if (!UsesPatterns) return false;
            // only a set of his own has strings for each phase: a boss on a shared book keeps it, and its cooldowns, through all of them
            int phase = self.moves is FoeMoves ? self.Phases?.Index ?? 0 : 0;
            if (_bookMoves != self.moves || _bookTuning != T || _bookPhase != phase)
            {
                _bookMoves = self.moves;
                _bookPhase = phase;
                _bookTuning = T;
                _book = AttackPatterns.For(self, T);
                _readyAt.Clear();
            }
            return _book != null;
        }

        static bool Rising(Fighter target) => target.IsAttacking &&
            (target.move == target.moves.getUp || target.move == target.moves.getUpFront);

        bool Gate(PatternGate gate, StyleView view) => gate switch
        {
            PatternGate.Guarding => view.KageGuarding,
            PatternGate.GuardingLow => view.KageGuarding && view.Kage.LowGuard,
            PatternGate.Airborne => CanAntiAir(view.Kage) && view.KageAirborne && view.Kage.state is FState.Air or FState.Attack,
            PatternGate.Cornered => view.KageCornered,
            PatternGate.Down => view.Kage.state == FState.Down || Rising(view.Kage),
            PatternGate.PostureHigh => view.KagePosture >= T.patternPosture,
            PatternGate.Recovering => view.Kage.IsAttacking && view.Kage.move.hits.Count > 0 &&
                !view.Kage.MoveConnected && view.Kage.moveFrame > Fighter.LastActiveFrame(view.Kage.move),
            _ => true,
        };

        float Weight(AttackPattern pattern, StyleView view, PatternGate situation)
        {
            var band = pattern.band;
            var first = pattern.steps[0];
            var category = first.gate == PatternGate.Guarding ? PatternGate.Any : first.gate;
            if (category != situation || band.weight <= 0f || view.Distance < band.near || view.Distance > band.far ||
                Mathf.Clamp01(Level) < band.minLevel || Mathf.Clamp01(Level) > band.maxLevel || !Gate(first.gate, view) ||
                (_readyAt.TryGetValue(pattern, out int ready) && _polls < ready)) return 0f;
            if (situation == PatternGate.Recovering && !view.Self.CanPoke(first.Resolve(view.Self), view.Kage, view.Distance)) return 0f;
            if (WouldBeCut(view.Self, view.Kage, view.Distance, first.Resolve(view.Self), first.wait) || GoesOver(view.Self, view.Kage, view.Distance, first.Resolve(view.Self), first.wait) ||
                (_mindsReach && TooSlow(view.Self, view.Kage, view.Distance, first.Resolve(view.Self)))) return 0f;       // a player it knows would be first (AIInputSource.Defence.cs)
            float weight = band.weight;
            if (band == T.pressure && Gate(PatternGate.Cornered, view)) weight *= T.cornerWeight;
            if (band == T.pressure && Gate(PatternGate.PostureHigh, view)) weight *= T.postureWeight;
            if (band == T.high && Gate(PatternGate.GuardingLow, view)) weight *= T.guardReadWeight;
            if (band == T.low && view.KageGuarding && !view.Kage.LowGuard) weight *= T.guardReadWeight;
            return weight;
        }

        bool PickPattern(Fighter self, float distance, PatternGate situation)
        {
            if (!HasBook(self) || !self.Grounded || self.IsForwardDash) return false;
            var view = View(self, self.opponent, distance);
            float total = 0f;
            foreach (var option in _book) total += Weight(option, view, situation);
            if (total <= 0f) return false;
            _patternRng ??= (self.ctx?.Random ?? _rng).Stream("pattern/" + self.FighterId);
            float roll = _patternRng.Value() * total;
            foreach (var option in _book)
            {
                float weight = Weight(option, view, situation);
                if (weight <= 0f) continue;
                if (roll > weight) { roll -= weight; continue; }
                if (situation == PatternGate.Airborne) _airSpent = true;
                _pattern = option;
                _patternTarget = self.opponent;
                _step = _comboLeft = 0;
                _previous = null;
                _pressedAt = _polls;
                _freeAt = _polls;
                _due = _polls + option.steps[0].wait;
                return true;
            }
            return false;
        }

        void DropPattern()
        {
            _pattern = null;
            _patternTarget = null;
            _previous = null;
        }

        void CheckPattern(Fighter self, bool waiting)
        {
            if (_pattern == null) return;
            if (!UsesPatterns || passive || waiting || self.opponent != _patternTarget || self.moves != _bookMoves ||
                _plan.Count != 0 || _guardFrames > 0 || _polls - _pressedAt > T.patternTimeout ||
                self.state is FState.Down or FState.Hitstun or FState.Blockstun or FState.Launched or FState.Thrown or FState.KO or FState.Ultimate)
                DropPattern();
        }

        bool FollowPattern(Fighter self, float distance, ref FrameInput input)
        {
            var step = _pattern.steps[_step];
            var target = self.opponent;
            if (_step > 0 && _due < 0)
            {
                if (!self.IsAttacking || (_previous != null && self.move != _previous)) { DropPattern(); return false; }
                _previous = self.move;
                if (!self.MoveConnected && self.moveFrame <= Fighter.LastActiveFrame(self.move)) return true;
                _result = self.moveHit ? PatternResult.Hit : self.MoveConnected ? PatternResult.Block : PatternResult.Whiff;
                if (step.after != PatternResult.Always && step.after != _result)
                {
                    DropPattern();
                    return false;
                }
                int floor = Mathf.Max(ReactionFloor, Mathf.CeilToInt(profile.reactMinFrames * ReactionScale));
                _due = _polls + floor;
            }
            if (step.link)
            {
                if (!self.IsAttacking || self.move != _previous || !self.move.chain.ContainsKey(step.button)) { DropPattern(); return false; }
                if (self.TicksUntil(self.move.cancelFrom) > 1) return true;
            }
            else if (self.Busy) return true;
            if (_freeAt < 0) _freeAt = _polls;
            if (_polls < _due || _polls - _freeAt < step.wait) return true;

            if (!Gate(step.gate, View(self, target, distance))) { DropPattern(); return false; }
            if (step.gate == PatternGate.Down)
            {
                if (distance > T.closeReach) { input.dx = (int)self.facing; return true; }
                if (!Rising(target)) return true;
                var attack = step.Resolve(self);
                int startup = Mathf.CeilToInt(attack.hits[0].from / self.PlaybackRate);
                if (target.TicksUntil(target.move.total) > startup) return true;
            }
            if (_pattern.band == T.grab && _step > 0)
            {
                if (distance > T.grabRange) { input.dx = (int)self.facing; return true; }
                if (!target.CanBeThrown || step.Resolve(self)?.isThrow != true) { DropPattern(); return false; }
                self.AttackTell();
            }
            if (step.button != Btn.None && GoesOver(self, target, distance, step.link ? self.move.chain[step.button] : step.Resolve(self))) { DropPattern(); return false; }
            if (_step == 0)
            {
                _readyAt[_pattern] = _polls + _pattern.band.cooldown;
                LastPattern = _pattern.name;
                PatternsStarted++;
            }
            else if (_result == PatternResult.Block && step.button != Btn.None) BlockContinuations++;
            input.dx = step.forward * (int)self.facing;
            input.dy = step.vertical;
            Press(ref input, step.button);
            _previous = null;
            _pressedAt = _polls;
            if (++_step == _pattern.steps.Length) DropPattern();
            else
            {
                _freeAt = step.button == Btn.None ? _polls : -1;
                _due = _freeAt;
            }
            return true;
        }
    }
}
