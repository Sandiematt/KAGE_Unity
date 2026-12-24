using Kage.Rules;
using UnityEngine;

namespace Kage
{
    public static class Utsushi
    {
        public const string Id = "utsushi";
        public static readonly Color Echo = KMath.Hex("#C9BDFF");

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.partSet = Id;
            d.family = WeaponFamilies.Twin;
            d.bodyScale = 1.32f;
            d.postureMax = 80f / (float)JsTables.FightStyle(Id).Poise;
            d.flags |= CharacterFlags.AshDissolve;
            d.colors = new FighterColors(Echo, Color.white, KMath.Hex("#161222"));
            d.oneButtonGuard = 0.9f;
            ActTwoSubBossLadder.Utsushi.Apply(d);
            UtsushiAbilities.Register();
            d.abilities.AddRange(UtsushiAbilities.ExtraIds);
            if (BossTuning.Current.borrowedFace) d.abilities.AddRange(UtsushiAbilities.Copies);
            return d;
        }

        public static BossDef Boss()
        {
            UtsushiAbilities.Register();
            var boss = BossDef.FromJs(Id);
            for (int i = 0; i < boss.phases.Count; i++)
            {
                var phase = boss.phases[i];
                phase.onEnter = SubBossAura.EnterUtsushi;   // its echoes (docs/act2-subbosses-vfx.md)
                var slots = new System.Collections.Generic.List<string>(phase.abilities) { UtsushiAbilities.Crescent, UtsushiAbilities.Palm };
                if (i >= 1) slots.Add(UtsushiAbilities.Counter);
                if (BossTuning.Current.borrowedFace) slots.AddRange(UtsushiAbilities.Copies);
                phase.abilities = slots.ToArray();
            }
            ActTwoSubBossLadder.Utsushi.Apply(boss);
            return boss;
        }
    }
}
