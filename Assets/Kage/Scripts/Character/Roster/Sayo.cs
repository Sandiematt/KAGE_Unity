using Kage.Rules;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Sayo, the Quiet Hand, the second Act II sub-boss: the intelligence corps' counterfighter. She fights with her sword in its scabbard until half her health is gone
    /// ("Quiet Hand": one draw at a time, and silence round it), then with the sword in one hand and the scabbard in the other ("Second Hand": strings that change height, and hand).
    /// Her buttons are <see cref="SayoMoves"/>, her abilities <see cref="SayoAbilities"/>, her choices <see cref="SayoStyle"/>; docs/act2-sprite-moves/sayo.md has every frame.
    /// </summary>
    public static class Sayo
    {
        public const string Id = "sayo";
        public const float BodyScale = 1.29f;
        /// <summary>Her second phase's clips: the sword drawn and high, the scabbard in her left hand ("Idle@second").</summary>
        public const string SecondStance = "second";
        public static Wind MistBreeze => Wind.Blowing(new Vector2(-2.0f, 0.16f), 2.1f, 47, 0.65f);
        public const int WindRampFrames = 55;

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.bodyScale = BodyScale;
            d.family = WeaponFamilies.Katana;
            d.moveSet = SayoMoves.Build;
            d.partSet = Id;
            d.bladeLength = KatanaVisual.KodachiLength;
            d.armStrikes = true;            // at full stretch her blade begins behind a Kage who touches her: the arm that draws it meets him there
            d.postureMax = 80f / (float)JsTables.FightStyle(Id).Poise;
            d.colors = new FighterColors(SayoPalette.Mist, SayoPalette.Silver, SayoPalette.Hood);
            d.abilities.AddRange(SayoAbilities.AllExtraIds);
            d.oneButtonGuard = 0.9f;
            ActTwoSubBossLadder.Sayo.Apply(d);
            SayoAbilities.Register();
            return d;
        }

        /// <summary>
        /// "Quiet Hand", and from half her health "Second Hand", which <see cref="SayoAbilities.SecondHandMove"/> opens. The two kits share nothing but the JS slot of Half Fang,
        /// which her second hand makes whole.
        /// </summary>
        public static BossDef Boss()
        {
            SayoAbilities.Register();
            var b = BossDef.FromJs(Id);
            b.phases[0].abilities = (string[])SayoAbilities.QuietHand.Clone();
            b.phases[0].onEnter = Enter;
            b.phases[0].wind = Wind.Calm;

            b.phases[1].abilities = (string[])SayoAbilities.SecondHand.Clone();
            b.phases[1].stance = SecondStance;
            b.phases[1].enterMove = SayoAbilities.SecondHandMove;
            b.phases[1].onEnter = Enter;
            b.phases[1].wind = MistBreeze;
            b.phases[1].windRampFrames = WindRampFrames;
            ActTwoSubBossLadder.Sayo.Apply(b);
            b.Validate();
            return b;
        }

        /// <summary>
        /// The look of a phase, and two habits of the defensive profile that are not hers. She has nothing to strike with in the air, so she doesn't jump in. And she stands behind a raised guard
        /// about half as often as the profile would have her: what she does with a pause is in <see cref="SayoStyle"/>. The profile is this AI's own copy.
        /// </summary>
        static void Enter(Fighter f, int phase)
        {
            SubBossAura.EnterSayo(f, phase);
            if (AIInputSource.Of(f)?.profile is not { } own) return;
            own.jumpRate = 0f;
            own.guardRate = 0.32f;
        }
    }
}
