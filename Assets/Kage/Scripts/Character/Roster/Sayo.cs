using Kage.Rules;
using UnityEngine;

namespace Kage
{
    /// <summary>The intelligence corps' counterfighter waits in the pocket with a short kodachi.</summary>
    public static class Sayo
    {
        public const string Id = "sayo";
        public const float BodyScale = 1.29f;
        public static Wind MistBreeze => Wind.Blowing(new Vector2(-2.0f, 0.16f), 2.1f, 47, 0.65f);
        public const int WindRampFrames = 55;

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.bodyScale = BodyScale;
            d.family = WeaponFamilies.Katana;
            d.partSet = Id;
            d.bladeLength = KatanaVisual.KodachiLength;
            d.postureMax = 80f / (float)JsTables.FightStyle(Id).Poise;
            d.colors = new FighterColors(SayoPalette.Mist, SayoPalette.Silver, SayoPalette.Hood);
            d.abilities.AddRange(SayoAbilities.AllExtraIds);
            d.oneButtonGuard = 0.9f;
            ActTwoSubBossLadder.Sayo.Apply(d);
            SayoAbilities.Register();
            return d;
        }

        public static BossDef Boss()
        {
            SayoAbilities.Register();
            var b = BossDef.FromJs(Id);
            for (int i = 0; i < b.phases.Count; i++)
            {
                var phase = b.phases[i];
                var ids = new System.Collections.Generic.List<string>(phase.abilities);
                ids.AddRange(i >= 1 ? SayoAbilities.AllExtraIds : SayoAbilities.ExtraIds);
                phase.abilities = ids.ToArray();
                phase.onEnter = SubBossAura.EnterSayo;
            }
            b.phases[0].wind = Wind.Calm;
            b.phases[1].wind = MistBreeze;
            b.phases[1].windRampFrames = WindRampFrames;
            ActTwoSubBossLadder.Sayo.Apply(b);
            b.Validate();
            return b;
        }
    }
}
