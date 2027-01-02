using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Corrupted Rem, Echo of a Brother (id "corrupted_rem"), boss of Act IV. JS stats come from the tables (720 health, defence 0.12, damage 1.20, speed 1.18). He has no sword. His fight is
    /// <see cref="CorruptedRemMoves"/>, <see cref="RemAbilities"/> and <see cref="CorruptedRemStyle"/>, its sheet docs/act4-sprite-moves/corrupted_rem.md, and who he is docs/act4-design.md.
    /// </summary>
    public static class CorruptedRem
    {
        public const string Id = "corrupted_rem";
        public const float BodyScale = 1.00f;
        /// <summary>Added to the stage's AI level: a little over Takashi's .52.</summary>
        public const float AiSkill = .56f;
        /// <summary>Further off than this he runs in, unless he stalks.</summary>
        public const float RunsInBeyond = 3.4f;
        /// <summary>By phase (the Hollow Predator, Arise, Hollow Eclipse): what his moves cost, how fast they are played, how soon they come again, how fast he walks, and how much his guard holds.</summary>
        public static readonly float[] Damage = { 2.20f, 2.20f, 2.30f }, Rate = { 1.00f, 1.08f, 1.00f }, Cooldown = { .58f, .54f, .50f }, Speed = { 1.05f, 1.12f, 1.15f }, GuardBar = { 110f, 130f, 150f };

        public static Wind Breath => Wind.Blowing(new Vector2(-.6f, .1f), .7f, 71, .5f);
        public static Wind Graves => Wind.Blowing(new Vector2(-1.2f, 1.1f), 1.7f, 71, .8f);
        public static Wind Undertow => Wind.Blowing(new Vector2(-2.2f, 1.4f), 2.6f, 71, 1f);

        public static CharacterDef Def()
        {
            RemAbilities.Register();
            var d = CharacterDef.FromJs(Id);
            d.bodyScale = BodyScale;
            d.partSet = Id;
            d.family = WeaponFamilies.Fists;
            d.bladeLength = 0f;
            d.moveSet = CorruptedRemMoves.Build;
            d.mass = 1.3f;
            d.postureMax = GuardBar[0];
            d.aiSkill = AiSkill;
            d.groundSpeedMul = 1.35f;
            d.runInBeyond = RunsInBeyond;
            d.fightRange = 1.35f;
            d.evadeLimit = 2;
            d.oneButtonGuard = 1f;
            d.colors = new FighterColors(CorruptedRemPartSet.Amethyst, CorruptedRemPartSet.Pale, CorruptedRemPartSet.Abyss);
            foreach (var id in RemAbilities.AllIds) if (!d.abilities.Contains(id)) d.abilities.Add(id);
            return d;
        }

        public static BossDef Boss()
        {
            RemAbilities.Register();
            var b = BossDef.FromJs(Id);
            string[] stances = { null, RemAbilities.AriseStance, RemAbilities.EclipseStance };
            MoveDef[] enter = { null, RemAbilities.AriseMove, RemAbilities.EclipseMove };
            Wind[] winds = { Breath, Graves, Undertow };
            for (int i = 0; i < b.phases.Count; i++)
            {
                var p = b.phases[i];
                (p.stance, p.enterMove, p.abilities, p.onEnter) = (stances[i], enter[i], RemAbilities.Kit(i), Enter);
                (p.moveRateMul, p.damageMul, p.cooldownMul, p.speedMul) = (Rate[i], Damage[i], Cooldown[i], Speed[i]);
                (p.wind, p.windRampFrames, p.aggressive, p.showWholeKit) = (winds[i], 54, true, true);
                if (i > 0) p.addFlags |= CharacterFlags.NoGrab;        // in the first he can still be thrown, as a brother can
            }
            b.phases[RemAbilities.Eclipse].lastStand = RemAbilities.TenfoldMove;
            b.phases[RemAbilities.Eclipse].lastStandAt = RemAbilities.TenfoldAt;
            return b;
        }

        static void Enter(Fighter f, int phase)
        {
            f.PostureMax = GuardBar[Mathf.Clamp(phase, 0, GuardBar.Length - 1)];
            RemAbilities.Enters(f, phase);
        }
    }
}
