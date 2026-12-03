using System.Linq;
using Kage.Rules;

namespace Kage
{
    /// <summary>Tsugumi, the Memory Courier (SAN-163), the first Act II sub-boss. She throws Courier Kunai and closes behind them.</summary>
    public static class Tsugumi
    {
        public const string Id = "tsugumi";

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.partSet = Id;
            d.family = WeaponFamilies.Twin;
            d.mass = 0.82f;
            d.postureMax = 80f / (float)JsTables.FightStyle(Id).Poise;
            d.colors = new FighterColors(TsugumiPalette.Accent, TsugumiPalette.Eye, TsugumiPalette.Ash);
            d.abilities.AddRange(TsugumiAbilities.ExtraIds);
            TsugumiAbilities.Register();
            // SAN-163 follow-up: apply Tsugumi's Act II ladder rung to the character and phases.
            return d;
        }

        /// <summary>Delivery and Return to Sender keep the JS threshold and berserk flag. Return to Sender opens with a lunge.</summary>
        public static BossDef Boss()
        {
            TsugumiAbilities.Register();
            var b = BossDef.FromJs(Id);
            foreach (var p in b.phases)
                p.abilities = p.abilities.Concat(TsugumiAbilities.ExtraIds).ToArray();
            b.phases[1].enterMove = AbilityCatalog.Get(TsugumiAbilities.LungeId).move;
            b.Validate();
            return b;
        }
    }
}
