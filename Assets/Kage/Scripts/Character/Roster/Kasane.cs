using Kage.Rules;

namespace Kage
{
    /// <summary>The Ledger Warden keeps Akari's last street in the City of Echoes.</summary>
    public static class Kasane
    {
        public const string Id = "kasane";
        public const float BodyScale = 1.36f;
        public const string WeaponId = "ledger_kusari";

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.bodyScale = BodyScale;
            d.partSet = Id;
            d.family = WeaponFamilies.Chain;
            d.postureMax = 80f / (float)JsTables.FightStyle(Id).Poise;
            d.colors = new FighterColors(KasanePartSet.Accent, KasanePartSet.Eye, KasanePartSet.InkCloth);
            d.abilities.AddRange(new[] { KasaneAbilities.Chain, KasaneAbilities.Flick, KasaneAbilities.Hook });
            KasaneAbilities.Register();
            ActTwoSubBossLadder.Kasane.Apply(d);
            return d;
        }

        public static BossDef Boss()
        {
            KasaneAbilities.Register();
            var b = BossDef.FromJs(Id);
            foreach (var phase in b.phases)
            {
                var slots = new System.Collections.Generic.List<string>(phase.abilities)
                    { KasaneAbilities.Chain, KasaneAbilities.Flick, KasaneAbilities.Hook };
                phase.abilities = slots.ToArray();
            }
            ActTwoSubBossLadder.Kasane.Apply(b);
            return b;
        }
    }
}
