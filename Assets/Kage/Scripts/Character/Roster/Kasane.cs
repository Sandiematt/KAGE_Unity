using Kage.Rules;
using UnityEngine;

namespace Kage
{
    /// <summary>The Ledger Warden keeps Akari's last street in the City of Echoes.</summary>
    public static class Kasane
    {
        public const string Id = "kasane";
        public const float BodyScale = 1.36f;
        public const string WeaponId = "ledger_kusari";
        public static Wind ShrineDraft => Wind.Blowing(new Vector2(-2.2f, 0.25f), 2.3f, 43, 0.7f);
        public const int WindRampFrames = 55;

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.bodyScale = BodyScale;
            d.partSet = Id;
            d.family = WeaponFamilies.Chain;
            d.postureMax = 80f / (float)JsTables.FightStyle(Id).Poise;
            d.colors = new FighterColors(KasanePartSet.Accent, KasanePartSet.Eye, KasanePartSet.InkCloth);
            d.abilities.AddRange(new[] { KasaneAbilities.Chain, KasaneAbilities.Flick, KasaneAbilities.Hook, KasaneAbilities.Sweep, KasaneAbilities.Dun, KasaneAbilities.Slam });
            KasaneAbilities.Register();
            d.oneButtonGuard = 1f;
            ActTwoSubBossLadder.Kasane.Apply(d);
            return d;
        }

        public static BossDef Boss()
        {
            KasaneAbilities.Register();
            var b = BossDef.FromJs(Id);
            for (int i = 0; i < b.phases.Count; i++)
            {
                var phase = b.phases[i];
                var slots = new System.Collections.Generic.List<string>(phase.abilities)
                    { KasaneAbilities.Chain, KasaneAbilities.Flick, KasaneAbilities.Hook, KasaneAbilities.Sweep, KasaneAbilities.Dun };
                if (i >= 1) slots.Add(KasaneAbilities.Slam);
                phase.abilities = slots.ToArray();
                phase.onEnter = SubBossAura.EnterKasane;
            }
            b.phases[0].wind = Wind.Calm;
            b.phases[1].wind = ShrineDraft;
            b.phases[1].windRampFrames = WindRampFrames;
            ActTwoSubBossLadder.Kasane.Apply(b);
            return b;
        }
    }
}
