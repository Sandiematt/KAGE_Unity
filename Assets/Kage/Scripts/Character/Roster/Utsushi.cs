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
            ActTwoSubBossLadder.Utsushi.Apply(d);
            UtsushiAbilities.Register();
            if (BossTuning.Current.borrowedFace) d.abilities.AddRange(UtsushiAbilities.Copies);
            return d;
        }

        public static BossDef Boss()
        {
            UtsushiAbilities.Register();
            var boss = BossDef.FromJs(Id);
            foreach (var phase in boss.phases) phase.onEnter = SubBossAura.EnterUtsushi;   // its echoes (docs/act2-subbosses-vfx.md)
            if (BossTuning.Current.borrowedFace)
            {
                foreach (var phase in boss.phases)
                {
                    var slots = new System.Collections.Generic.List<string>(phase.abilities);
                    slots.AddRange(UtsushiAbilities.Copies);
                    phase.abilities = slots.ToArray();
                }
            }
            ActTwoSubBossLadder.Utsushi.Apply(boss);
            return boss;
        }
    }
}
