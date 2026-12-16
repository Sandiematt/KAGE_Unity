namespace Kage
{
    /// <summary>
    /// The four Act II sub-boss rungs (SAN-162, docs/act1-subbosses-vfx.md §5). Skill is added to the Act II stage's 0.8,
    /// so Normal AI levels sit between Shiden (0.90) and Akari (1.20). Keep the move tells and the openings after a miss.
    /// </summary>
    public static class ActTwoSubBossLadder
    {
        public static readonly SubBossTier Tsugumi = new()
        {
            id = "tsugumi", rank = 1,
            groundSpeed = 1.56f, runInBeyond = 2.2f, skill = 0.20f,
            moveRate1 = 1.12f, moveRate2 = 1.17f, damage1 = 1.46f, damage2 = 1.56f, cooldown1 = 0.72f, cooldown2 = 0.62f, phase2Speed = 1.14f,
        };

        public static readonly SubBossTier Sayo = new()
        {
            id = "sayo", rank = 2,
            groundSpeed = 1.80f, runInBeyond = 2.1f, skill = 0.24f,
            moveRate1 = 1.14f, moveRate2 = 1.19f, damage1 = 1.48f, damage2 = 1.58f, cooldown1 = 0.68f, cooldown2 = 0.58f, phase2Speed = 1.16f,
        };

        public static readonly SubBossTier Utsushi = new()
        {
            id = "utsushi", rank = 3,
            groundSpeed = 1.82f, runInBeyond = 2.0f, skill = 0.28f,
            moveRate1 = 1.16f, moveRate2 = 1.21f, damage1 = 1.41f, damage2 = 1.50f, cooldown1 = 0.64f, cooldown2 = 0.54f, phase2Speed = 1.18f,
        };

        public static readonly SubBossTier Kasane = new()
        {
            id = "kasane", rank = 4,
            groundSpeed = 2.02f, runInBeyond = 1.9f, skill = 0.32f,
            moveRate1 = 1.18f, moveRate2 = 1.23f, damage1 = 1.86f, damage2 = 1.96f, cooldown1 = 0.60f, cooldown2 = 0.50f, phase2Speed = 1.20f,
        };

        /// <summary>The four rungs in Act II order.</summary>
        public static readonly SubBossTier[] Ladder = { Tsugumi, Sayo, Utsushi, Kasane };
    }
}
