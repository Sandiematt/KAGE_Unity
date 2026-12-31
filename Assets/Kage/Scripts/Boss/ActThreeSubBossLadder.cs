namespace Kage
{
    /// <summary>
    /// The Act III sub-boss rungs (SAN-342; docs/act3-design.md), as <see cref="ActTwoSubBossLadder"/> is Act II's. What a rung means is in <see cref="SubBossTier"/>. The first one stands
    /// a little over Kasane, and each after it asks more than the one before. Every rung needs a row of the same id in the string table of <see cref="BossTuning"/> and in Tuning/boss.json.
    /// <para>A new one: its static below, in its place, and its name in <see cref="Ladder"/>.</para>
    /// </summary>
    public static class ActThreeSubBossLadder
    {
        /// <summary>
        /// The gate comes slowly and hits hard: his blows play at their written pace, slower than anyone's of Act II, and every one of them has a longer windup than theirs. He is over
        /// Kasane in what a blow costs and in what he takes, not in speed.
        /// </summary>
        public static readonly SubBossTier Gonryu = new()
        {
            id = "gonryu", rank = 1,
            groundSpeed = 1.42f, runInBeyond = 3.7f, skill = 0.34f,
            moveRate1 = 0.98f, moveRate2 = 1.12f, damage1 = 1.78f, damage2 = 1.80f, cooldown1 = 0.62f, cooldown2 = 0.50f, phase2Speed = 1.20f,
        };

        // ---- 2: Shizune (SAN-343)
        /// <summary>
        /// She waits, and then she doesn't: a slow first phase of single blows, and a second in which she is quicker than Gonryu ever is and goes from one string into the next. Over him in how well
        /// she reads and how fast she moves, and with lighter blows than his, which this rung has to make up for: what one of them costs comes out about the same.
        /// </summary>
        public static readonly SubBossTier Shizune = new()
        {
            id = "shizune", rank = 2,
            groundSpeed = 1.62f, runInBeyond = 3.4f, skill = 0.38f,
            moveRate1 = 1.06f, moveRate2 = 1.18f, damage1 = 1.80f, damage2 = 2.05f, cooldown1 = 0.62f, cooldown2 = 0.48f, phase2Speed = 1.22f,
        };

        // ---- 3: Moro (SAN-344)
        /// <summary>
        /// Slow on his feet and slow to strike, in both phases slower than Shizune: the deck is what makes him hard, and the ground he has charged costs whoever forgets it. Over her in what a blow costs and
        /// in how well he reads.
        /// </summary>
        public static readonly SubBossTier Moro = new()
        {
            id = "moro", rank = 3,
            groundSpeed = 1.40f, runInBeyond = 3.9f, skill = 0.42f,
            moveRate1 = 1.02f, moveRate2 = 1.15f, damage1 = 1.58f, damage2 = 1.76f, cooldown1 = 0.62f, cooldown2 = 0.48f, phase2Speed = 1.24f,
        };

        // ---- 4: Nagi (SAN-345)
        /// <summary>
        /// Stands still and lets the rings do the walking, and in the second phase comes on. Over Moro in how well he is read and in what a blow of the second phase costs. The JS damage under it is lower than
        /// Moro's, because rings meet him more often than blows.
        /// </summary>
        public static readonly SubBossTier Nagi = new()
        {
            id = "nagi", rank = 4,
            groundSpeed = 1.45f, runInBeyond = 5.2f, skill = 0.45f,
            moveRate1 = 1.06f, moveRate2 = 1.18f, damage1 = 1.62f, damage2 = 1.80f, cooldown1 = 0.60f, cooldown2 = 0.46f, phase2Speed = 1.26f,
        };

        // ---- 5: Soma (SAN-346)
        /// <summary>
        /// The last one before Takashi. He does less than any of them and each thing he does costs more: slower on his feet than Nagi, his moves at their written pace, the longest pauses of the act. In the
        /// second phase two cuts come where one did. Over Nagi in how well he reads and in what a blow costs, and with more health than anybody but Takashi.
        /// </summary>
        public static readonly SubBossTier Soma = new()
        {
            id = "soma", rank = 5,
            groundSpeed = 1.44f, runInBeyond = 3.8f, skill = 0.48f,
            moveRate1 = 1.00f, moveRate2 = 1.16f, damage1 = 1.66f, damage2 = 1.84f, cooldown1 = 0.72f, cooldown2 = 0.50f, phase2Speed = 1.28f,
        };

        /// <summary>The rungs there are, in Act III order.</summary>
        public static readonly SubBossTier[] Ladder = { Gonryu, Shizune, Moro, Nagi, Soma };
    }
}
