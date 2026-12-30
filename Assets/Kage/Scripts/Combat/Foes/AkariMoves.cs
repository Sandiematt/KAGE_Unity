using System.Collections.Generic;

namespace Kage
{
    /// <summary>
    /// Akari's buttons (docs/act2-sprite-moves/akari.md, docs/foe-move-sets.md). Every move of hers is an ability in <see cref="AkariFight"/> that her style presses (<see cref="AkariStyle"/>), and the
    /// buttons give the same moves by phase, so whoever presses one gets a drawing of hers and never a blow of the twin family's.
    /// <list type="table">
    /// <item><term>P</term><description>Iron Snap; Gold Ring Whip; Independent Ring Cross.</description></item>
    /// <item><term>P + back, or P + down</term><description>An overhead: Axe Heel; Chain of Five; Independent Ring Cross.</description></item>
    /// <item><term>P + forward</term><description>At a held guard: from above over a low one, and under a high one Ankle Sweep; in the second phase the red heel no guard stops.</description></item>
    /// <item><term>K</term><description>Ankle Sweep; Ring Repulse; Orbiting Cyclone. With down always the low one, but for the second phase, which has none for a button.</description></item>
    /// <item><term>S</term><description>Quad Ring Flurry; Gold Ring Whip; Ring-Node Blitz.</description></item>
    /// <item><term>S or K + forward</term><description>The lunge: Flying Knee Blitz; Sky-Step Vault; Flying Knee Blitz as the demon.</description></item>
    /// <item><term>S + up</term><description>Against a jump: Elbow to the Sky; Gold Ring Whip; Demon Backflip Upper.</description></item>
    /// </list>
    /// In the air she has no blow, and she throws nobody.
    /// </summary>
    public sealed class AkariMoves : FoeMoves
    {
        /// <summary>The builder she names (<see cref="CharacterDef.moveSet"/>).</summary>
        public static MoveSet Build(MoveSet family) => new AkariMoves(family);

        AkariMoves(MoveSet family) : base(family) => AkariFight.Register();

        /// <summary>The phase whose stance she is in: until a shift begins to show it, she has the last one's moves.</summary>
        static int PhaseOf(Fighter self) => self?.Phases?.Worn ?? 0;

        /// <summary>He holds his guard low: it opens from above.</summary>
        static bool GuardsLow(Fighter self) => self?.opponent != null && self.opponent.IsGuarding && self.opponent.LowGuard;

        /// <summary>A button is held to the rules of a fair fight too: while its move is not fair it gives none.</summary>
        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            var move = Given(b, fwd, dy, air, self);
            return move != null && self != null && self.ctx != null && !AkariFight.Fair(self, AkariFight.AbilityOf(move)) ? null : move;
        }

        static MoveDef Given(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (air || b is not (Btn.P or Btn.K or Btn.S)) return null;
            int phase = PhaseOf(self);
            MoveDef Of(MoveDef duelist, MoveDef orbit, MoveDef demon) => phase <= 0 ? duelist : phase == 1 ? orbit : demon;
            MoveDef over = Of(AkariFight.AxeHeel, AkariFight.ChainOfFive, AkariFight.IndependentCross), low = Of(AkariFight.AnkleSweep, AkariFight.RingRepulse, AkariFight.AnkleSweepDemon),
                lunge = Of(AkariFight.FlyingKnee, AkariFight.SkyStepVault, AkariFight.FlyingKneeDemon);
            return b switch
            {
                Btn.P when dy < 0 || fwd < 0 => over,
                Btn.P when fwd > 0 => GuardsLow(self) ? over : low,
                Btn.P => Of(AkariFight.IronSnap, AkariFight.GoldWhip, AkariFight.IndependentCross),
                _ when dy < 0 => low,
                Btn.S when dy > 0 => Of(AkariFight.ElbowSky, AkariFight.GoldWhip, AkariFight.DemonUpper),
                _ when fwd > 0 => lunge,
                Btn.K => Of(AkariFight.AnkleSweep, AkariFight.RingRepulse, AkariFight.OrbitCyclone),
                _ => Of(AkariFight.QuadFlurry, AkariFight.GoldWhip, AkariFight.RingNodeBlitz),
            };
        }

        public override IEnumerable<MoveDef> Own => new[]
        {
            AkariFight.IronSnap, AkariFight.QuadFlurry, AkariFight.ElbowSky, AkariFight.FlyingKnee, AkariFight.AnkleSweep, AkariFight.AxeHeel,
            AkariFight.RingRepulse, AkariFight.GoldWhip, AkariFight.SkyStepVault, AkariFight.ChainOfFive,
            AkariFight.RingNodeBlitz, AkariFight.OrbitCyclone, AkariFight.DemonUpper, AkariFight.IndependentCross, AkariFight.FlyingKneeDemon, AkariFight.AnkleSweepDemon,
        };

        /// <summary>One blow for each occasion, for an AI without her style. With it none of these comes up: every decision ends in a rule of hers.</summary>
        internal override AttackPattern[] Book(AiTuning t) => new[]
        {
            new AttackPattern("a snap", Touch, new PatternStep(Btn.P)),
            new AttackPattern("open the guard", Guards, new PatternStep(Btn.P, 1, gate: PatternGate.Guarding)),
            new AttackPattern("in on her knee", Lunge, new PatternStep(Btn.S, 1)),
            new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
            new AttackPattern("punish", t.opening, new PatternStep(Btn.P, gate: PatternGate.Recovering)),
            new AttackPattern("wake", t.wake, new PatternStep(Btn.K, vertical: -1, gate: PatternGate.Down)),
        };

        // weight, furthest distance in metres, cooldown in frames
        static readonly AiTuning.PatternBand Touch = new(3f, 1.75f, 45), Guards = new(3f, 1.55f, 70), Lunge = new(2f, 3.2f, 100);
    }
}
