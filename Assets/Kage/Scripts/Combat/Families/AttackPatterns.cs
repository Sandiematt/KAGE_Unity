using static Kage.Btn;
using static Kage.PatternGate;
using static Kage.PatternResult;

namespace Kage
{
    internal enum PatternResult { Always, Hit, Block, Whiff }
    internal enum PatternGate { Any, Guarding, GuardingLow, Airborne, Cornered, Down, PostureHigh, Recovering }

    internal readonly struct PatternStep
    {
        public readonly Btn button;
        public readonly int forward, vertical, wait;
        public readonly PatternResult after;
        public readonly PatternGate gate;
        public readonly bool link;

        public PatternStep(Btn button, int forward = 0, int vertical = 0, int wait = 0,
            PatternResult after = Always, PatternGate gate = Any, bool link = false)
        {
            this.button = button;
            this.forward = forward;
            this.vertical = vertical;
            this.wait = wait;
            this.after = after;
            this.gate = gate;
            this.link = link;
        }

        public MoveDef Resolve(Fighter self) => self.moves.Select(button, forward, vertical, !self.Grounded, self);
    }

    internal sealed class AttackPattern
    {
        public readonly string name;
        public readonly AiTuning.PatternBand band;
        public readonly PatternStep[] steps;

        public AttackPattern(string name, AiTuning.PatternBand band, params PatternStep[] steps)
        {
            this.name = name;
            this.band = band;
            this.steps = steps;
        }
    }

    internal static class AttackPatterns
    {
        /// <summary>A step that cancels the blow before it: its button must be one of that move's <see cref="MoveDef.chain"/> keys.</summary>
        public static PatternStep Link(Btn button, PatternResult after = Always, PatternGate gate = Any, int wait = 0) =>
            new(button, wait: wait, after: after, gate: gate, link: true);

        /// <summary>The book of the fighter's move set: a foe's own (<see cref="FoeMoves.Book(AiTuning,int)"/>), else his family's. Null = none, and the AI keeps its old table.</summary>
        public static AttackPattern[] For(Fighter self, AiTuning tuning)
        {
            var overhead = new PatternStep(P, -1);
            var rising = new PatternStep(S, vertical: 1, gate: Airborne);
            var sweep = new PatternStep(S, vertical: -1, wait: tuning.resetWait);
            var jump = new PatternStep(None, vertical: 1);
            var slash = new PatternStep(S);
            var jab = new PatternStep(P);
            var kick = new PatternStep(K);
            var thrust = new PatternStep(S, 1);
            var trap = self.moves switch
            {
                KatanaMoves or TwinMoves or ChainMoves => S,
                FistsMoves => K,
                _ => P,
            };

            AttackPattern[] Book(Btn start, Btn second, Btn finish, PatternStep opener, PatternStep high,
                PatternStep low, PatternStep punish, PatternStep meaty, params PatternStep[] antiAir)
            {
                var mix = high.button == None
                    ? new[] { opener, high, new PatternStep(K, wait: tuning.overheadTell) }
                    : new[] { opener, high };
                return new[]
                {
                    new AttackPattern("pressure", tuning.pressure, new PatternStep(start), Link(second, Block), Link(finish, gate: Cornered)),
                    new AttackPattern("trap", tuning.trap, jab, Link(trap, Block, wait: tuning.trapWait), Link(S, Hit)),
                    new AttackPattern("high", tuning.high, mix),
                    new AttackPattern("low", tuning.low, opener, low, new PatternStep(K, 1, wait: tuning.resetWait, after: Whiff)),
                    new AttackPattern("throw", tuning.grab, new PatternStep(P, gate: Guarding), new PatternStep(P, 1, wait: tuning.throwWait, after: Block)),
                    new AttackPattern("anti-air", tuning.antiAir, antiAir),
                    new AttackPattern("punish", tuning.opening, new PatternStep(punish.button, punish.forward, punish.vertical, gate: Recovering)),
                    new AttackPattern("wake", tuning.wake, new PatternStep(meaty.button, meaty.forward, meaty.vertical, gate: Down)),
                };
            }

            return self.moves switch
            {
                FoeMoves own => own.Book(tuning, self.Phases?.Index ?? 0),
                KatanaMoves => Book(P, P, S, slash, overhead, sweep, slash, kick, new PatternStep(S, gate: Airborne), Link(S)),
                TachiMoves => Book(S, S, P, kick, overhead, sweep, thrust, slash, new PatternStep(P, gate: Airborne), Link(P)),
                TwinMoves => Book(S, S, S, slash, jump, sweep, slash, sweep, new PatternStep(S, -1, gate: Airborne)),
                NichirinMoves => Book(S, S, S, slash, thrust, sweep, slash, sweep, rising),
                SpearMoves => Book(P, P, S, slash, jump, sweep, slash, slash, rising),
                YamigamaMoves => Book(S, S, S, slash, jump, sweep, thrust, sweep, rising),
                ChainMoves => Book(P, S, S, slash, jump, sweep, thrust, sweep, rising),
                CleaverMoves => Book(P, P, P, kick, slash, new PatternStep(P, vertical: -1, wait: tuning.resetWait), slash, kick, rising),
                HammerMoves => Book(S, S, S, kick, thrust, sweep, jab, sweep, rising),
                FistsMoves => Book(P, P, P, kick, new PatternStep(P, vertical: 1), new PatternStep(P, -1, -1, tuning.resetWait), slash, sweep, rising),
                _ => null,
            };
        }
    }
}
