namespace Kage
{
    /// <summary>
    /// The four Act II sub-boss rungs (SAN-162, docs/act1-subbosses-vfx.md §5). Skill is added to the Act II stage's 0.8,
    /// so effective AI level climbs from Shiden's 0.90 to 0.92–0.98. Health is tuned by id in Tuning/health.json as in Act I.
    /// </summary>
    public static class ActTwoSubBossLadder
    {
        public static readonly SubBossTier Tsugumi = new()
        {
            id = "tsugumi", rank = 1,
            groundSpeed = 1.56f, runInBeyond = 2.2f, skill = 0.12f,
            moveRate1 = 1.12f, moveRate2 = 1.17f, damage1 = 1.31f, damage2 = 1.40f, cooldown1 = 0.78f, cooldown2 = 0.68f, phase2Speed = 1.14f,
            chain1 = 0.76f, chain2 = 0.90f, beat1 = 7, beat2 = 5,
        };

        public static readonly SubBossTier Sayo = new()
        {
            id = "sayo", rank = 2,
            groundSpeed = 1.80f, runInBeyond = 2.1f, skill = 0.14f,
            moveRate1 = 1.14f, moveRate2 = 1.19f, damage1 = 1.34f, damage2 = 1.43f, cooldown1 = 0.75f, cooldown2 = 0.65f, phase2Speed = 1.16f,
            chain1 = 0.80f, chain2 = 0.92f, beat1 = 6, beat2 = 4,
        };

        public static readonly SubBossTier Utsushi = new()
        {
            id = "utsushi", rank = 3,
            groundSpeed = 1.82f, runInBeyond = 2.0f, skill = 0.16f,
            moveRate1 = 1.16f, moveRate2 = 1.21f, damage1 = 1.37f, damage2 = 1.46f, cooldown1 = 0.72f, cooldown2 = 0.62f, phase2Speed = 1.18f,
            chain1 = 0.84f, chain2 = 0.94f, beat1 = 5, beat2 = 3,
        };

        public static readonly SubBossTier Kasane = new()
        {
            id = "kasane", rank = 4,
            groundSpeed = 2.02f, runInBeyond = 1.9f, skill = 0.18f,
            moveRate1 = 1.18f, moveRate2 = 1.23f, damage1 = 1.75f, damage2 = 1.85f, cooldown1 = 0.69f, cooldown2 = 0.59f, phase2Speed = 1.20f,
            chain1 = 0.88f, chain2 = 0.96f, beat1 = 4, beat2 = 2,
        };

        /// <summary>The four rungs in Act II order.</summary>
        public static readonly SubBossTier[] Ladder = { Tsugumi, Sayo, Utsushi, Kasane };
    }
}
