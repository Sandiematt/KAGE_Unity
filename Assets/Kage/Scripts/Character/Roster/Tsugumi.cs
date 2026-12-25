using Kage.Rules;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Tsugumi, the Memory Courier (SAN-163), the first Act II sub-boss: she throws Courier Kunai and closes behind them, and past half her health she stops
    /// going away (<see cref="TsugumiMoves"/>, <see cref="TsugumiAbilities"/>, <see cref="TsugumiStyle"/>).
    /// </summary>
    public static class Tsugumi
    {
        public const string Id = "tsugumi";
        public const float BodyScale = 1.26f;
        /// <summary>Her stance clips of the second phase ("Idle@sender"): low, both knives turned back along her forearms.</summary>
        public const string SenderStance = "sender";
        public static Wind BlossomBreeze => Wind.Blowing(new Vector2(-1.8f, 0.22f), 2.0f, 51, 0.65f);
        public const int WindRampFrames = 55;

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.bodyScale = BodyScale;
            d.partSet = Id;
            d.family = WeaponFamilies.Twin;
            d.moveSet = TsugumiMoves.Build;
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
        /// Delivery and Return to Sender keep the JS threshold and berserk flag. The two are two ways to fight and share no attack but the answer to a jump, which is
        /// another move in each. Return to Sender opens with the change itself, and the lunge it is named for follows. Rung one of the Act II ladder
        /// (<see cref="ActTwoSubBossLadder.Tsugumi"/>) sets each phase's attack speed, damage and cooldowns, as the Act I rungs do.
        /// </summary>
        public static BossDef Boss()
        {
            TsugumiAbilities.Register();
            var b = BossDef.FromJs(Id);
            b.phases[0].abilities = (string[])TsugumiAbilities.DeliveryIds.Clone();
            b.phases[0].wind = Wind.Calm;
            b.phases[0].onEnter = SubBossAura.EnterTsugumi;

            b.phases[1].abilities = (string[])TsugumiAbilities.SenderIds.Clone();
            b.phases[1].stance = SenderStance;
            b.phases[1].enterMove = TsugumiAbilities.Unsealed;
            b.phases[1].wind = BlossomBreeze;
            b.phases[1].windRampFrames = WindRampFrames;
            b.phases[1].onEnter = SubBossAura.EnterTsugumi;
            ActTwoSubBossLadder.Tsugumi.Apply(b);       // attack speed, damage, cooldowns per phase, Phase 2 speed-up
            b.Validate();
            return b;
        }
    }
}
