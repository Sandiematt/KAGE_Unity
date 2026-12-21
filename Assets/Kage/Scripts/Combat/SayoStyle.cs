namespace Kage
{
    /// <summary>Sayo watches the last two cuts, gives ground as her posture fills, and clinches a held guard.</summary>
    public sealed class SayoStyle : FoeStyle
    {
        public override bool UsesDelayedReads => true;

        int previousBeat;

        public SayoStyle()
        {
            Rule("give ground", StyleResponse.StepOut(24)).Within(0f, 1.55f).OwnPostureAtLeast(0.65f).Chance(0.5f);
            Rule("clinch", StyleResponse.Move(Btn.P, fwd: 1)).Within(0f, 0.84f).KageGuarding()
                .When(v => v.Kage.CanBeThrown).Chance(0.6f);
            Rule("overhead", StyleResponse.Ability(SayoAbilities.Overhead)).Within(0f, 1.6f).KageGuarding();
            Rule("mist sweep at the guard", StyleResponse.Ability(SayoAbilities.MistSweep)).Within(0.4f, 2.0f).KageGuarding().Chance(0.6f).Cooldown(95);
            Rule("slow hand bait", StyleResponse.Ability(SayoAbilities.Slow)).Within(0.4f, 1.65f).KageGuarding().Chance(0.55f).Cooldown(110);
            Rule("press the posture", StyleResponse.Ability(SayoAbilities.Pocket)).Within(0f, 1.6f)
                .KagePostureAtLeast(0.60f).Chance(0.55f);
            Rule("rise under the jump", StyleResponse.Ability(SayoAbilities.Rising)).Within(0f, 1.7f).KageAirborne().EveryFrame();
            Rule("counter stance into a flurry", StyleResponse.Ability(SayoAbilities.Counter))
                .Within(0.4f, 2.2f).KageMashing(3).When(v => v.Phase >= 1).Chance(0.8f).Cooldown(120).EveryFrame();
            Rule("brace for the next cut", StyleResponse.String(StyleStep.Guard(16), StyleStep.Press(Btn.S)))
                .Within(0f, 1.5f).KageMashing(3).Cooldown(60);
            Rule("sweep the cornered", StyleResponse.Ability(SayoAbilities.MistSweep))
                .Within(0.5f, 1.9f).KageCornered().KageAirborne(false).Chance(0.55f).Cooldown(100);
            Rule("quiet pierce in Second Hand", StyleResponse.Ability(SayoAbilities.QuietPierce))
                .Within(1.3f, 3.0f).When(v => v.Phase >= 1).Chance(0.65f).Cooldown(100);
            Rule("half fang on the approach", StyleResponse.Ability(SayoAbilities.Fang))
                .Within(1.2f, 2.1f).When(v => v.KageApproaching || v.Phase >= 1).Chance(0.6f).Cooldown(95);
            Rule("meet the approach", StyleResponse.Ability(SayoAbilities.Dash))
                .Within(1.7f, 2.9f).When(v => v.KageApproaching).Chance(0.65f);
            Rule("wait for the approach", StyleResponse.String(StyleStep.Wait(19))).Within(1.65f, 99f)
                .When(v => v.Phase == 0).Chance(0.83f);
        }

        public override BlowRead ReadBlow(StyleView v, MoveDef blow)
        {
            if (blow.isThrow || AIInputSource.ReadsProjectile(blow) || blow.hits.Count == 0 ||
                (v.Reader.CurrentWindow ?? blow.hits[0]).level == HitLevel.Unblockable) return BlowRead.Pass;
            bool familiar = v.Reader.Repeats(blow.id, 2) > 0 || v.Mash >= ActTwoReader.NormalPlay;
            return v.Chance(familiar ? 0.92f : 0.50f) ? BlowRead.Parry : BlowRead.Pass;
        }

        public override StyleResponse AfterParry(StyleView v)
        {
            int beat = v.Chance(0.55f) ? 10 : 18;
            if (v.Chance(0.5f)) beat += 4;
            if (beat == previousBeat) beat++;
            previousBeat = beat;
            return StyleResponse.String(StyleStep.Wait(beat), StyleStep.Ability(SayoAbilities.Answer));
        }
    }
}
