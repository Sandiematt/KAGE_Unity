using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Corrupted Rem, Echo of a Brother (id "corrupted_rem"), boss of Act IV. JS stats come from the tables (720 health, defence 0.12, damage 1.20, speed 1.18). His fight is <see cref="CorruptedRemMoves"/>,
    /// <see cref="RemAbilities"/> and <see cref="CorruptedRemStyle"/>, its sheet docs/act4-sprite-moves/corrupted_rem.md, and who he is docs/act4-design.md.
    /// </summary>
    public static class CorruptedRem
    {
        public const string Id = "corrupted_rem";
        public const float BodyScale = 1.00f;
        /// <summary>Added to the stage's AI level: a little over Takashi's .52.</summary>
        public const float AiSkill = .55f;
        /// <summary>Further off than this he runs in.</summary>
        public const float RunsInBeyond = 3.2f;
        /// <summary>By phase (Half-Corrupted, Borrowed Scars, Singularity): what his moves cost, how soon they come again, how fast he walks, and how much his guard holds. All of them play at speed 1.</summary>
        public static readonly float[] Damage = { 2.20f, 2.20f, 2.30f }, Cooldown = { .62f, .56f, .50f }, Speed = { 1.00f, 1.05f, 1.10f }, GuardBar = { 110f, 130f, 150f };

        public static Wind Breeze => Wind.Blowing(new Vector2(-.7f, .1f), .8f, 71, .5f);
        public static Wind Scars => Wind.Blowing(new Vector2(-1.5f, .4f), 1.6f, 71, .8f);
        public static Wind Undertow => Wind.Blowing(new Vector2(-2.2f, 1.1f), 2.4f, 71, 1f);

        public static CharacterDef Def()
        {
            RemAbilities.Register();
            var d = CharacterDef.FromJs(Id);
            d.bodyScale = BodyScale;
            d.partSet = Id;
            d.family = WeaponFamilies.Katana;
            d.bladeLength = CorruptedRemMoves.BladeLength;
            d.moveSet = CorruptedRemMoves.Build;
            d.mass = 1.3f;
            d.postureMax = GuardBar[0];
            d.aiSkill = AiSkill;
            d.groundSpeedMul = 1.35f;
            d.runInBeyond = RunsInBeyond;
            d.fightRange = 1.55f;
            d.evadeLimit = 2;
            d.oneButtonGuard = 1f;
            d.colors = new FighterColors(CorruptedRemPartSet.Violet, CorruptedRemPartSet.Steel, CorruptedRemPartSet.Ink);
            foreach (var id in RemAbilities.AllIds) if (!d.abilities.Contains(id)) d.abilities.Add(id);
            return d;
        }

        public static BossDef Boss()
        {
            RemAbilities.Register();
            var b = BossDef.FromJs(Id);
            string[] stances = { null, RemAbilities.SiphonStance, RemAbilities.HollowStance };
            MoveDef[] enter = { null, RemAbilities.SiphonMove, RemAbilities.HollowMove };
            Wind[] winds = { Breeze, Scars, Undertow };
            for (int i = 0; i < b.phases.Count; i++)
            {
                var p = b.phases[i];
                (p.stance, p.enterMove, p.abilities, p.onEnter) = (stances[i], enter[i], RemAbilities.Kit(i), Enter);
                (p.moveRateMul, p.damageMul, p.cooldownMul, p.speedMul) = (1f, Damage[i], Cooldown[i], Speed[i]);
                (p.wind, p.windRampFrames, p.aggressive) = (winds[i], 54, i > 0);
                if (i > 0) p.addFlags |= CharacterFlags.NoGrab;        // in the first he can still be thrown, as a brother can
            }
            b.phases[RemAbilities.Singularity].lastStand = RemAbilities.ChorusMove;
            b.phases[RemAbilities.Singularity].lastStandAt = RemAbilities.ChorusAt;
            return b;
        }

        static void Enter(Fighter f, int phase)
        {
            f.PostureMax = GuardBar[Mathf.Clamp(phase, 0, GuardBar.Length - 1)];
            RemAbilities.Enters(f, phase);
        }
    }
}
