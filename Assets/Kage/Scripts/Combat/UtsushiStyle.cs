namespace Kage
{
    /// <summary>The borrowed face answers the latest cut in place, or steps into its reach.</summary>
    public sealed class UtsushiStyle : FoeStyle
    {
        public override bool UsesDelayedReads => true;

        public UtsushiStyle()
        {
            var t = BossTuning.Current;
            Rule("sweep the flurry", StyleResponse.Move(Btn.S, dy: -1))
                .Within(0f, 1.5f).KageAirborne(false).KageMashing(3).When(v => !v.Kage.IsDown).Cooldown(80).EveryFrame();
            // Leave room for Echo Step and save the copied blow until Kage can be hit again.
            Rule("make room for echo step", StyleResponse.StepOut(10)).Within(0f, t.echoNear).When(v => v.Kage.IsDown);
            Rule("wait for the rise", StyleResponse.String(StyleStep.Wait(6))).When(v => v.Kage.IsDown);
            Rule("cover the repeat", StyleResponse.String(StyleStep.Guard(14), StyleStep.Press(Btn.S), StyleStep.Press(Btn.S)))
                .Within(0f, 1.45f).KageMashing(4).Cooldown(60);
            Rule("echo step", StyleResponse.Ability(UtsushiAbilities.Echo))
                .Within(t.echoNear, t.echoRange).Chance(t.echoChance);
            Rule("borrowed cut", StyleResponse.Ability(UtsushiAbilities.Copy))
                .Within(0f, t.copyRange).Chance(t.copyChance);
        }
    }
}
