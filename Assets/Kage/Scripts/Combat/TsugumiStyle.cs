using UnityEngine;

namespace Kage
{
    /// <summary>Tsugumi fights at throwing distance, closes behind the fan, and reads the beat of a committed attack.</summary>
    public sealed class TsugumiStyle : FoeStyle
    {
        public override bool UsesDelayedReads => true;
        public override bool Familiar(StyleView v, MoveDef blow) => v.Reader.Mash >= ActTwoReader.NormalPlay || v.Reader.Repeats(blow.id, 4) > 0;

        const float ThrowingDistance = 2.75f, FanReach = 4.85f;

        public override bool ReactDuringFootwork => true;

        public TsugumiStyle()
        {
            Rule("corner escape", StyleResponse.Ability(TsugumiAbilities.StepId)).Within(0f, 1.75f).OwnCornered().EveryFrame();
            Rule("rising knife", StyleResponse.Ability(TsugumiAbilities.RisingKnifeId))
                .Within(0f, 1.55f).KageAirborne().When(v => CommittedJump(v.Kage))
                .Chance(BossTuning.Current.risingKnifeGate ? BossTuning.Current.risingKnifeChance : 1f).EveryFrame();
            Rule("catch the retreat", StyleResponse.Ability(TsugumiAbilities.StepId))
                .Within(1.25f, 4.4f).When(v => Withdrawing(v.Self, v.Kage)).EveryFrame();
            Rule("cut into a dash", StyleResponse.Ability(TsugumiAbilities.DashCutId))
                .Within(1.3f, 3.65f).When(v => v.Kage.state == FState.Dash).EveryFrame();
            Rule("steel into a jump or dash", StyleResponse.Ability(TsugumiAbilities.FanId))
                .Within(1.55f, FanReach).AlsoAntiAir().When(v => CommittedJump(v.Kage) || v.Kage.state == FState.Dash).EveryFrame();
            Rule("full knife string under pressure", StyleResponse.String(
                StyleStep.Press(Btn.S), StyleStep.Press(Btn.S), StyleStep.Press(Btn.S)))
                .Within(0f, 1.35f).KageAirborne(false)
                .When(v => (v.KagePosture >= 0.75f || v.Kage.GuardBroken) && !v.Reader.OwnsCurrentAttack)
                .Cooldown(85).EveryFrame();
            Rule("grab a held guard", StyleResponse.Move(Btn.P, fwd: 1))
                .Within(0f, 0.84f).KageGuarding().When(v => v.Kage.CanBeThrown).EveryFrame();

            Rule("hold for the beat", StyleResponse.String(StyleStep.Wait(1)))
                .Within(0f, 1.55f).When(v => v.Reader.OwnsCurrentAttack && v.Kage.IsAttacking);
            Rule("Courier's Fan at throwing distance", StyleResponse.Ability(TsugumiAbilities.FanId)).Within(ThrowingDistance, FanReach);
            Rule("Return to Sender at range", StyleResponse.Ability(TsugumiAbilities.LungeId))
                .Within(1.8f, 4.5f).When(v => v.Phase >= 1).Chance(0.65f).Cooldown(120);
            Rule("glass scissor in Return to Sender", StyleResponse.Ability(TsugumiAbilities.GlassScissorId))
                .Within(0.4f, 2.2f).KageAirborne(false).When(v => v.Phase >= 1).Chance(0.65f).Cooldown(110);
            // While the fan cools, contest the approach instead of backing up all the way to the wall.
            Rule("dash in behind the fan", StyleResponse.Ability(TsugumiAbilities.DashCutId))
                .Within(1.65f, 3.3f).When(v => v.Self.AbilitySeen(TsugumiAbilities.FanId)).Chance(0.6f);
            Rule("backstep toss under pressure", StyleResponse.Ability(TsugumiAbilities.BackstepTossId))
                .Within(0f, 1.9f).OwnCornered(false).When(v => v.OwnPosture >= 0.45f || v.KageApproaching).Chance(0.65f).Cooldown(90);
            Rule("lift the approach", StyleResponse.Move(Btn.S, fwd: -1))
                .Within(0f, 1.45f).When(v => v.KageApproaching).Chance(0.45f).Cooldown(100);
            Rule("two cuts on the way out", StyleResponse.String(StyleStep.Press(Btn.S), StyleStep.Press(Btn.S), StyleStep.Walk(-1, 12)))
                .Within(0f, 1.5f).KageAirborne(false).Chance(0.65f).Cooldown(60);
            Rule("wait at throwing distance", StyleResponse.String(StyleStep.Wait(10))).Within(ThrowingDistance, FanReach).Cooldown(20);
            Rule("make room to throw", StyleResponse.StepOut(12)).Within(0f, ThrowingDistance).Cooldown(32);
        }

        /// <summary>Reads a flurry or a recently repeated cut. Unparryable attacks and unfamiliar cuts get the timed step.</summary>
        public override BlowRead ReadBlow(StyleView v, MoveDef blow)
        {
            if (blow.hits.Count == 0) return BlowRead.Pass;
            bool habit = Familiar(v, blow);
            var window = v.Reader.CurrentWindow;
            bool parryable = window != null ? window.level != HitLevel.Unblockable : blow.hits.Exists(h => h.level != HitLevel.Unblockable);
            return habit && parryable ? BlowRead.Parry : BlowRead.Dodge;
        }

        static bool CommittedJump(Fighter target) => !target.Grounded && target.state is FState.Air or FState.Attack;

        /// <summary>A grounded Kage moving away from Tsugumi has committed to giving her the lane.</summary>
        internal static bool Withdrawing(Fighter self, Fighter target) =>
            target.Grounded && target.state is FState.Walk or FState.Run or FState.Skid or FState.Dash
            && target.LogicVelocity.x * Mathf.Sign(target.Pos.x - self.Pos.x) > 0.9f;
    }
}
