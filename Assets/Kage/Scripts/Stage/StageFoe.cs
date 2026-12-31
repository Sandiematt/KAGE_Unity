using Kage.Rules;

namespace Kage
{
    // SAN-314: a stand-in keeps its character id, sprite set, moves and phase controller. Only the
    // private copy from the catalog gets the campaign foe's name and numbers.
    static class StageFoe
    {
        public static CharacterDef Get(string chapter, string enemy)
        {
            string id = GameRules.StageCharacterId(chapter, enemy);
            var def = CharacterCatalog.Get(id);
            if (def == null) return null;
            if (chapter == GameRules.Stage(GameRules.PreludeStageId).Chapter) Ease(def);
            if (id == enemy) return def;

            var row = JsTables.Enemy(enemy);
            def.displayName = row.Name;
            def.title = row.Title;
            def.jsHealth = row.Hp;
            def.defense = (float)row.Def;
            def.damageMul = (float)row.Dmg;
            def.flags &= ~(CharacterFlags.Armour | CharacterFlags.NoGrab);
            if (row.HeavyArmor) def.flags |= CharacterFlags.Armour;
            if (row.NoGrab) def.flags |= CharacterFlags.NoGrab;
            return def;
        }

        /// <summary>The guards of the prelude meet a Kage who has just lost his weapons: they fall sooner and press him less than on the roads after it.</summary>
        static void Ease(CharacterDef def)
        {
            def.healthMul *= .6f;
            def.attackRate *= .75f;
            def.aiSkill -= .15f;
        }

        public static BossDef Bar(CampaignStage stage, CharacterDef foe)
        {
            var boss = BossCatalog.Get(foe.bossId);
            if (stage.Enemy == foe.id) return boss;
            return new BossDef { id = stage.Enemy, name = stage.Foe, title = stage.FoeTitle, phases = boss.phases };
        }
    }
}
