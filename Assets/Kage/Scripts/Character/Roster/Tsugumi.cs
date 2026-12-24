using System.Linq;
using Kage.Rules;
using UnityEngine;

namespace Kage
{
    /// <summary>Tsugumi, the Memory Courier (SAN-163), the first Act II sub-boss. She throws Courier Kunai and closes behind them.</summary>
    public static class Tsugumi
    {
        public const string Id = "tsugumi";
        public const float BodyScale = 1.26f;
        public static Wind BlossomBreeze => Wind.Blowing(new Vector2(-1.8f, 0.22f), 2.0f, 51, 0.65f);
        public const int WindRampFrames = 55;

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.bodyScale = BodyScale;
            d.partSet = Id;
            d.family = WeaponFamilies.Twin;
            d.mass = 0.82f;
            d.postureMax = 80f / (float)JsTables.FightStyle(Id).Poise;
            d.colors = new FighterColors(TsugumiPalette.Accent, TsugumiPalette.Eye, TsugumiPalette.Ash);
            d.abilities.AddRange(TsugumiAbilities.AllExtraIds);
            TsugumiAbilities.Register();
            d.oneButtonGuard = 0.9f;
            ActTwoSubBossLadder.Tsugumi.Apply(d);       // sub-boss rank on the Act II ladder: walk speed, run-in, AI skill
            return d;
        }

        /// <summary>
        /// Delivery and Return to Sender keep the JS threshold and berserk flag. Return to Sender opens with a lunge. Rung one of the Act II
        /// ladder (<see cref="ActTwoSubBossLadder.Tsugumi"/>) sets each phase's attack speed, damage and cooldowns, as the Act I rungs do.
        /// </summary>
        public static BossDef Boss()
        {
            TsugumiAbilities.Register();
            var b = BossDef.FromJs(Id);
            for (int i = 0; i < b.phases.Count; i++)
            {
                var p = b.phases[i];
                var extra = i >= 1 ? TsugumiAbilities.AllExtraIds : TsugumiAbilities.ExtraIds;
                p.abilities = p.abilities.Concat(extra).ToArray();
                p.onEnter = SubBossAura.EnterTsugumi;
            }
            b.phases[0].wind = Wind.Calm;
            b.phases[1].wind = BlossomBreeze;
            b.phases[1].windRampFrames = WindRampFrames;
            b.phases[1].enterMove = AbilityCatalog.Get(TsugumiAbilities.LungeId).move;
            ActTwoSubBossLadder.Tsugumi.Apply(b);       // attack speed, damage, cooldowns per phase, Phase 2 speed-up
            b.Validate();
            return b;
        }
    }
}
