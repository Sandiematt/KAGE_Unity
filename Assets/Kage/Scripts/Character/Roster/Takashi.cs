using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Takashi, the Master's Flow (id "takashi"), boss of Act III: Kage's father. JS stats come from the tables (680 health, defence 0.14, damage 1.15). His fight is <see cref="TakashiMoves"/>,
    /// <see cref="TakashiAbilities"/> and <see cref="TakashiStyle"/>, its sheet docs/act3-sprite-moves/takashi.md, and how he looks docs/act3-takashi-design.md.
    /// </summary>
    public static class Takashi
    {
        public const string Id = "takashi";
        public const float BodyScale = 1.24f;
        /// <summary>Added to the stage's AI level: over Soma's .48, the last one before him.</summary>
        public const float AiSkill = .52f;
        /// <summary>Further off than this he runs in, in the phases in which he runs.</summary>
        public const float RunsInBeyond = 3.4f;
        /// <summary>By phase (the War Hero, the Master's Flow, the Susanoo, the Domain): how fast his moves play (SPEED in takashi_contract.py), what they cost, how soon they come again, how fast he walks.</summary>
        public static readonly float[] Rate = { 1.10f, 1.14f, 1.06f, 1.18f }, Damage = { 2.30f, 1.85f, 2.10f, 2.20f }, Cooldown = { .60f, .52f, .50f, .42f }, Speed = { 1.10f, 1.16f, 1.00f, 1.22f };

        public static Wind Breeze => Wind.Blowing(new Vector2(-.8f, .1f), .8f, 53, .5f);
        public static Wind Flow => Wind.Blowing(new Vector2(-1.6f, .2f), 1.5f, 53, .7f);
        public static Wind Dread => Wind.Blowing(new Vector2(-2.6f, .9f), 2.6f, 53, .9f);

        public static CharacterDef Def()
        {
            TakashiAbilities.Register();
            var d = CharacterDef.FromJs(Id);
            d.bodyScale = BodyScale;
            d.partSet = Id;
            d.family = WeaponFamilies.Katana;
            d.bladeLength = TakashiMoves.BladeLength;
            d.moveSet = TakashiMoves.Build;
            d.mass = 1.7f;
            d.postureMax = 120f;
            d.aiSkill = AiSkill;
            d.groundSpeedMul = 1.5f;
            d.runInBeyond = RunsInBeyond;
            d.fightRange = 1.7f;
            d.evadeLimit = 2;
            d.oneButtonGuard = 1f;
            d.colors = new FighterColors(TakashiPartSet.Gold, TakashiPartSet.Bone, TakashiPartSet.Ink);
            foreach (var id in TakashiAbilities.AllIds) if (!d.abilities.Contains(id)) d.abilities.Add(id);
            return d;
        }

        public static BossDef Boss()
        {
            TakashiAbilities.Register();
            var b = BossDef.FromJs(Id);
            string[] stances = { null, TakashiAbilities.DrawnStance, TakashiAbilities.SusanooStance, TakashiAbilities.DomainStance };
            MoveDef[] enter = { null, TakashiAbilities.UnsheatheMove, TakashiAbilities.AwakeningMove, TakashiAbilities.ExpansionMove };
            Wind[] winds = { Breeze, Flow, Dread, Wind.Calm };
            for (int i = 0; i < b.phases.Count; i++)
            {
                var p = b.phases[i];
                (p.stance, p.enterMove, p.abilities, p.onEnter) = (stances[i], enter[i], TakashiAbilities.Kit(i), Enter);
                (p.moveRateMul, p.damageMul, p.cooldownMul, p.speedMul) = (Rate[i], Damage[i], Cooldown[i], Speed[i]);
                (p.wind, p.windRampFrames, p.aggressive) = (winds[i], 54, i > 0);
            }
            b.phases[TakashiAbilities.MastersFlow].sameBar = true;
            b.phases[TakashiAbilities.InfiniteSilence].lastStand = TakashiAbilities.VerdictMove;
            b.phases[TakashiAbilities.InfiniteSilence].lastStandAt = TakashiAbilities.VerdictAt;
            return b;
        }

        /// <summary>A new round begins without the giant and under the Fortress's own sky.</summary>
        static void Enter(Fighter f, int phase)
        {
            if (f.ctx != null) TakashiVoid.Of(f);       // what counts his rage and the Silence Ring, from the first frame of the fight
            if (phase != TakashiAbilities.WarHero) return;
            TakashiSusanoo.Clear(f);
            TakashiDomain.Close(f, true);
        }
    }
}
