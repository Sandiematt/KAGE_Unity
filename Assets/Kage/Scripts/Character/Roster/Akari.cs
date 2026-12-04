namespace Kage
{
    /// <summary>
    /// Akari, the Memory Blade (id "akari"), the Act II boss: the owner's painting cut into a rig (<see cref="AkariPartSet"/>) and a
    /// small fight. Her numbers are the JS row (10-data.js <c>akari</c>: health 600, defence 0.1, damage ×1.05, speed ×1.12, build 1.16,
    /// no grab), typed here because the SAN-154 export left her out of the generated tables. She plays the katana family's strikes,
    /// which her painted scythe draws as its sweep, chop, rising cut and thrust (<see cref="AkariScythe"/>), under the heavy profile:
    /// strings of one or two cuts at scythe range, no throws and no thrown kunai. Her full fight (docs/akari.md: three phases, chain
    /// binds, poison, storms, petal clones and the finale) is not built, so she has no boss phases and no abilities.
    /// </summary>
    public static class Akari
    {
        public const string Id = "akari";

        public static CharacterDef Def() => new()
        {
            id = Id, partSet = Id, displayName = "Akari", title = "the Memory Blade",
            bodyScale = 1.16f,
            jsHealth = 600,
            healthMul = HealthTuning.MulOf(Id),     // Tuning/health.json, as every foe's (SAN-110)
            defense = .1f,
            damageMul = 1.05f,
            speedMul = 1.12f,
            flags = CharacterFlags.NoGrab,
            family = WeaponFamilies.Katana, // the katana family's visual draws nothing on her: her scythe is painted
            bladeLength = 1.2f,             // her hit line reaches along the scythe, past a katana's 0.72 m
            aiProfile = "heavy",
            colors = new FighterColors(KMath.Hex("#FF66B2"), KMath.Hex("#FFB3D9"), KMath.Hex("#1D1A22")),
        };
    }
}
