namespace Kage
{
    public static class Akari
    {
        public const string Id = "akari";

        public static CharacterDef Def() => new()
        {
            id = Id, partSet = Id, displayName = "Akari", title = "the Memory Blade",
            bodyScale = 1.16f,
            jsHealth = Rules.GameRules.PlayerMaxHp(Rules.GameRules.DefaultSave(false)), // reference health for a spawnable look-only fighter
        };
    }
}
