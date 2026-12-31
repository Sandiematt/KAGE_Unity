using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Shizune, the First Disciple (id "shizune", SAN-343), second sub-boss of Act III: Takashi's first pupil, long before the brothers, in a teacher's straw gold coat with a naginata. JS stats
    /// come from the tables (440 health, defence 0.09, damage 1.32). Her fight is <see cref="ShizuneMoves"/>, <see cref="ShizuneAbilities"/>, <see cref="ShizuneMemory"/> and
    /// <see cref="ShizuneStyle"/>, and its sheet docs/act3-sprite-moves/shizune.md.
    /// </summary>
    public static class Shizune
    {
        public const string Id = "shizune";
        public const float BodyScale = 1.27f;
        /// <summary>The draught that has taken hold of her coat.</summary>
        public static Wind OpenCoat => Wind.Blowing(new Vector2(-2.6f, 0.4f), 2.4f, 31, 0.7f);
        public const int WindRampFrames = 50;

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.bodyScale = BodyScale;
            d.partSet = Id;
            d.family = WeaponFamilies.Spear;
            d.bladeLength = ShizuneMoves.BladeLength;
            d.moveSet = ShizuneMoves.Build;
            d.postureMax = 84f;
            d.fightRange = 2.05f;           // where the blade works and Kage's doesn't
            d.oneButtonGuard = 1f;
            d.colors = new FighterColors(ShizunePartSet.Straw, ShizunePartSet.Pale, ShizunePartSet.Umber);
            ShizuneAbilities.Register();
            foreach (var id in ShizuneAbilities.LessonKit) if (!d.abilities.Contains(id)) d.abilities.Add(id);
            foreach (var id in ShizuneAbilities.ExamKit) if (!d.abilities.Contains(id)) d.abilities.Add(id);
            ActThreeSubBossLadder.Shizune.Apply(d);
            return d;
        }

        public static BossDef Boss()
        {
            ShizuneAbilities.Register();
            var b = BossDef.FromJs(Id);
            // Two ways to fight: neither phase has an attack of the other's.
            b.phases[0].abilities = (string[])ShizuneAbilities.LessonKit.Clone();
            b.phases[1].abilities = (string[])ShizuneAbilities.ExamKit.Clone();
            foreach (var phase in b.phases) phase.onEnter = Enter;
            b.phases[0].wind = Wind.Calm;
            b.phases[1].wind = OpenCoat;
            b.phases[1].windRampFrames = WindRampFrames;
            b.phases[1].enterMove = ShizuneAbilities.Entry;
            b.phases[1].stance = ShizuneAbilities.ExamStance;
            ActThreeSubBossLadder.Shizune.Apply(b);
            return b;
        }

        /// <summary>She never jumps in: her two leaps are blows. The profile is this AI's own copy.</summary>
        static void Enter(Fighter f, int phase)
        {
            if (AIInputSource.Of(f)?.profile is { } profile) profile.jumpRate = 0f;
        }
    }
}
