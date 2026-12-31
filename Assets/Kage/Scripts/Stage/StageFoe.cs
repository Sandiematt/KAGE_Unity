using Kage.Rules;

namespace Kage
{
    /// <summary>The character a stage plays for a foe's id: the catalog's own copy, made milder on the prelude's road.</summary>
    static class StageFoe
    {
        public static CharacterDef Get(string chapter, string enemy)
        {
            var def = CharacterCatalog.Get(enemy);
            if (def != null && chapter == GameRules.Stage(GameRules.PreludeStageId).Chapter) Ease(def);
            return def;
        }

        /// <summary>The guards of the prelude meet a Kage who has just lost his weapons: they fall sooner and press him less than on the roads after it.</summary>
        static void Ease(CharacterDef def)
        {
            def.healthMul = 1.08f;       // set, not derived: on Act III's roads he has less (health.json), and that is no reason for him to fall sooner here
            def.attackRate *= .75f;
            def.aiSkill -= .15f;
        }
    }
}
