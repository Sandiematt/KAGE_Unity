namespace Kage
{
    /// <summary>Keep the fight at the end of the weight. A failing guard or a repeated attack earns a deliberate answer.</summary>
    public sealed class KasaneStyle : FoeStyle
    {
        public override bool UsesDelayedReads => true;
        public override bool Familiar(StyleView v, MoveDef blow) => v.Mash >= ActTwoReader.NormalPlay || v.Reader.Repeats(blow.id, 2) > 0;

        public KasaneStyle()
        {
            var fullString = StyleResponse.String(StyleStep.Press(Btn.S), StyleStep.Press(Btn.S), StyleStep.Press(Btn.S));
            Rule("Rest the chain arm", StyleResponse.StepOut(24)).OwnPostureAtLeast(0.65f).Within(0f, 2.1f);
            Rule("Throw into the flurry", StyleResponse.Ability(KasaneAbilities.Flick)).KageMashing().Within(1.48f, 2.96f);
            Rule("Cover the pocket", StyleResponse.String(StyleStep.Guard(14), StyleStep.Press(Btn.S)))
                .KageMashing(4).Within(0f, 1.30f).Cooldown(54);
            Rule("Close the account", fullString).KagePostureAtLeast(0.60f).Within(0.92f, 1.65f);
            Rule("Catch the failing guard", StyleResponse.Ability(KasaneAbilities.Chain)).KagePostureAtLeast(0.6f).Within(1.65f, 2.87f);
            Rule("Hook the held guard", StyleResponse.Ability(KasaneAbilities.Hook)).KageGuarding().Within(0f, 1.52f);
            Rule("Wrap the guard", StyleResponse.Ability(KasaneAbilities.Chain)).KageGuarding().Within(1.3f, 3.04f);
            Rule("Catch the jump", StyleResponse.Move(Btn.S, dy: 1)).KageAirborne().Within(0f, 1.7f).EveryFrame();
            Rule("Give ground", StyleResponse.StepOut(18)).Within(0f, 0.83f).Cooldown(36);
            Rule("Cast across the approach", StyleResponse.Ability(KasaneAbilities.Chain))
                .Within(2.1f, 3.35f).When(v => v.KageApproaching).Chance(0.75f);
            Rule("Reap the approach", StyleResponse.Move(Btn.S))
                .Within(0.84f, 1.65f).When(v => v.KageApproaching).Chance(0.8f).Cooldown(42);
            // Let the sickle cut recover. A buffered S in its cancel window would link into the long lash.
            Rule("Cut inside the chain", StyleResponse.String(StyleStep.Press(Btn.S), StyleStep.Wait(1), StyleStep.Press(Btn.S, dy: 1),
                StyleStep.Walk(-1, 12))).Within(0f, 1.05f).Chance(0.35f);
            Rule("Sickle, chain, reap", fullString).Within(0.92f, 1.7f).Chance(0.32f);
            Rule("Hold the chain end", StyleResponse.Guard(20)).Within(1.7f, 2.7f).Chance(0.46f).Cooldown(44);
            Rule("Dash with the sickle", StyleResponse.String(StyleStep.Dash(1), StyleStep.Press(Btn.S)))
                .Within(2.96f, 4.52f).Chance(0.25f);
        }

        /// <summary>A familiar melee rhythm earns a timed sickle parry. The flying weight is answered with guard.</summary>
        public override BlowRead ReadBlow(StyleView v, MoveDef blow)
        {
            if (blow.isThrow || blow.hits.Count == 0) return BlowRead.Pass;
            var window = v.Reader.CurrentWindow ?? blow.hits[0];
            if (window.level == HitLevel.Unblockable) return BlowRead.Pass;
            if (blow.projectile != null || window.chainWhip) return BlowRead.Guard;
            bool read = Familiar(v, blow);
            return v.Chance(read ? 0.8f : 0.22f) ? BlowRead.Parry : BlowRead.Guard;
        }
    }
}
