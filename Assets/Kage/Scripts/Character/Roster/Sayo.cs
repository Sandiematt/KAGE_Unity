using Kage.Rules;

namespace Kage
{
    /// <summary>The intelligence corps' counterfighter waits in the pocket with a short kodachi.</summary>
    public static class Sayo
    {
        public const string Id = "sayo";
        public const float BodyScale = 1.29f;

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.bodyScale = BodyScale;
            d.family = WeaponFamilies.Katana;
            d.partSet = Id;
            d.bladeLength = KatanaVisual.KodachiLength;
            d.postureMax = 80f / (float)JsTables.FightStyle(Id).Poise;
            d.colors = new FighterColors(SayoPalette.Mist, SayoPalette.Silver, SayoPalette.Hood);
            d.abilities.AddRange(SayoAbilities.ExtraIds);
            ActTwoSubBossLadder.Sayo.Apply(d);
            SayoAbilities.Register();
            return d;
        }

        public static BossDef Boss()
        {
            SayoAbilities.Register();
            var b = BossDef.FromJs(Id);
            foreach (var phase in b.phases)
            {
                var ids = new System.Collections.Generic.List<string>(phase.abilities);
                ids.AddRange(SayoAbilities.ExtraIds);
                phase.abilities = ids.ToArray();
            }
            ActTwoSubBossLadder.Sayo.Apply(b);
            b.Validate();
            return b;
        }
    }
}
