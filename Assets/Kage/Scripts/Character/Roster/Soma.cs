using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Soma, the Silent Blademaster (id "soma", SAN-346), fifth and last sub-boss of Act III: Takashi's last student, in plain old gold cloth, with an odachi nearly as long as he is tall. JS stats come
    /// from the tables (520 health, defence 0.12, damage 1.36). His fight is <see cref="SomaMoves"/>, <see cref="SomaAbilities"/>, <see cref="SomaLastStair"/> and <see cref="SomaStyle"/>, and its
    /// sheet docs/act3-sprite-moves/soma.md.
    /// </summary>
    public static class Soma
    {
        public const string Id = "soma";
        public const float BodyScale = 1.24f;
        /// <summary>What takes hold of his hair and the ends of the cord once they are loose. Before that nothing on him moves.</summary>
        public static Wind LooseEnds => Wind.Blowing(new Vector2(-2.2f, 0.3f), 2.2f, 53, 0.65f);
        public const int WindRampFrames = 50;

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.bodyScale = BodyScale;
            d.partSet = Id;
            d.family = WeaponFamilies.Katana;
            d.bladeLength = SomaMoves.BladeLength;
            d.moveSet = SomaMoves.Build;
            d.postureMax = 90f;
            d.fightRange = 2.1f;            // where the odachi works and Kage's blade doesn't
            d.evadeLimit = 1;
            d.oneButtonGuard = 1f;
            d.colors = new FighterColors(SomaPartSet.Lemon, SomaPartSet.Pale, SomaPartSet.Soot);
            SomaAbilities.Register();
            foreach (var id in SomaAbilities.OneKit) if (!d.abilities.Contains(id)) d.abilities.Add(id);
            foreach (var id in SomaAbilities.TwoKit) if (!d.abilities.Contains(id)) d.abilities.Add(id);
            ActThreeSubBossLadder.Soma.Apply(d);
            return d;
        }

        public static BossDef Boss()
        {
            SomaAbilities.Register();
            var b = BossDef.FromJs(Id);
            // Two ways to fight: neither phase has an attack of the other's.
            b.phases[0].abilities = (string[])SomaAbilities.OneKit.Clone();
            b.phases[1].abilities = (string[])SomaAbilities.TwoKit.Clone();
            foreach (var phase in b.phases) phase.onEnter = Enter;
            b.phases[0].wind = Wind.Calm;
            b.phases[1].wind = LooseEnds;
            b.phases[1].windRampFrames = WindRampFrames;
            b.phases[1].enterMove = SomaAbilities.Entry;
            b.phases[1].stance = SomaAbilities.TwoStance;
            b.phases[1].lastStand = SomaLastStair.First;
            b.phases[1].lastStandAt = SomaLastStair.At;
            ActThreeSubBossLadder.Soma.Apply(b);
            return b;
        }

        /// <summary>He never jumps in, and the scabbard he threw away is on his back again when the fight begins again. The profile is this AI's own copy.</summary>
        static void Enter(Fighter f, int phase)
        {
            if (phase == 0) SomaScabbard.Clear(f);
            if (AIInputSource.Of(f)?.profile is { } profile) profile.jumpRate = 0f;
        }
    }
}
