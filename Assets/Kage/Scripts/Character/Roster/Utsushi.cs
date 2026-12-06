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
            return d;
        }

        public static BossDef Boss()
        {
            UtsushiAbilities.Register();
            var boss = BossDef.FromJs(Id);
            ActTwoSubBossLadder.Utsushi.Apply(boss);
            return boss;
        }
    }
}
