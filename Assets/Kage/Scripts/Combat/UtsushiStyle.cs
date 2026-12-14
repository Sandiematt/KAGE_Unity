namespace Kage
{
    /// <summary>The borrowed face answers the latest cut in place, or steps into its reach.</summary>
    public sealed class UtsushiStyle : FoeStyle
    {
        public override bool UsesDelayedReads => true;

        public UtsushiStyle()
        {
            var t = BossTuning.Current;
            Rule("echo step", StyleResponse.Ability(UtsushiAbilities.Echo))
                .Within(t.echoNear, t.echoRange).Chance(t.echoChance);
            Rule("borrowed cut", StyleResponse.Ability(UtsushiAbilities.Copy))
                .Within(0f, t.copyRange).Chance(t.copyChance);
        }
    }
}
