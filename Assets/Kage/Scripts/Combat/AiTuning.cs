namespace Kage
{
    /// <summary>
    /// The numbers the AI profiles (<see cref="AiProfile"/>, SAN-95) need that are not in the JS archetype table:
    /// Resources/Tuning/ai.json. The profile numbers themselves (rates, ranges, reaction, combo length) come from the
    /// generated JS table and are never here. Distances are metres, times frames (60 a second). The JS game's pixels are
    /// converted at 115 a metre (ADR-0010); where a number is the JS one the comment says which.
    /// </summary>
    [System.Serializable, TuningFile("ai")]
    public class AiTuning
    {
        // ---- stage level ----
        /// <summary>
        /// <see cref="AIInputSource.level"/> (0 easy to 1 hard, the stage's difficulty) scales the profile's aggression, guard, parry and
        /// punish by <c>levelBase + levelSlope x level</c> and its reaction time by the inverse (JS Logic.aiTuning's stage curve). At
        /// the default level 0.6 it is exactly 1, so the profile's own numbers are what the foe does.
        /// </summary>
        public float levelBase = 0.7f, levelSlope = 0.5f;
        /// <summary>No profile rate goes above this after the level scale (JS <c>cap</c>).</summary>
        public float rateCap = 0.95f;

        // ---- reaction ----
        /// <summary>
        /// The profile's reaction frames (JS seconds x 60) are multiplied by this: Unity's moves start up in 6 to 20 frames where the JS
        /// game's take a quarter of a second, so at 1 a foe would never guard a jab. At 0.5 the delay still decides jabs and the
        /// quick kicks and lets a slow iai be guarded.
        /// </summary>
        public float reactionScale = 0.5f;

        // Range bands, approach margins and the distance to leave a downed opponent.
        public float downReach = 1f, downApproach = 1.3f, legacyShotRange = 2f, legacyFarRange = 2.2f;
        public float tradeMargin = 0.1f, pursueMeleeMargin = 0.3f, pursuePreferredMargin = 0.15f;
        public float approachMargin = 0.05f, stepInMargin = 0.12f;

        public int reactiveRetryFrames = 20, defaultChainBeat = 8;
        public float chainRangeSlack = 0.6f, defaultChainChance = 0.6f;

        // The Act II reader counts starts in a rolling window and keeps recent move ids separately.
        public int mashWindowFrames = 240, normalPlay = 6, mashing = 9, recentKept = 8;
        public int guardLead = 10, dodgeLead = 6;

        // One button over and over (CharacterDef.oneButtonGuard): blows in a row from one button, the longest wait between two of them, how close he
        // has to be, and the frames before the guard may go up for it again.
        public int oneButtonBlows = 4, oneButtonGap = 75, oneButtonRest = 50;
        public float oneButtonReach = 1.9f;

        // The same for one string over and over: his last few presses in the same order for the nth time, within so many blows and with no longer pause than the gap. Then how far
        // the answer goes (AIInputSource.SpamStage): blows thrown since he was read before the raised guard parries, and before he is shoved out. Both
        // come sooner on a harder stage. One is forgotten every spamFade frames he throws nothing. spamRest is the time between two raised guards then, spamAnswer the time he keeps free for his answer, and spamOpening the frames a spammer needs before his next blow is out.
        public int stringLength = 4, stringTimes = 3, stringMemory = 18, stringGap = 160;
        public int spamParry = 3, spamShove = 6, spamFade = 75, spamRest = 14, spamAnswer = 45, spamOpening = 3;
        /// <summary>For a style that picks its moment (<see cref="FoeStyle.PicksItsMoment"/>): how near he begins his string, metres, and how fast he comes in at the least, metres a second.</summary>
        public float spamNear = 1.15f, spamWalk = 3f;
        /// <summary>For one that steps aside (<see cref="FoeStyle.StepsAside"/>): it goes when he is this near, metres.</summary>
        public float spamSlip = 1.6f;
        /// <summary>While he is read, the least chance that a blow is guarded, and from the parrying stage on that it is parried (by tier), times <see cref="CharacterDef.oneButtonGuard"/>.</summary>
        public float spamGuard = 0.8f, spamParryElite = 0.4f, spamParrySub = 0.6f, spamParryBoss = 0.7f;

        /// <summary>What a read player's blow weighs on a raised guard, against 1 for anyone else's: hammering at it is no way through it.</summary>
        public float spamPosture = 0.45f;

        // Making room (AbilityDef.pushAway): how near is too near for a foe with a range of his own (this much inside it) and for the others, the frames Kage
        // has to have stood there and the blows he has to have thrown in crowdWindow frames, and the frames between two shoves whatever their cooldowns.
        public float crowdInside = 0.5f, crowdReach = 1.05f;
        public int crowdFrames = 80, crowdBlows = 5, crowdWindow = 240, shoveRest = 270;
        /// <summary>Hits in a row a read player lands before the shove comes straight out of the stun; one is enough once he is parried (stage 2).</summary>
        public int shoveAfterHits = 2;

        public bool attackPatterns = true;
        public float patternPosture = 0.8f, cornerWeight = 2f, postureWeight = 2f, guardReadWeight = 1.8f;
        public int trapWait = 4, resetWait = 9, throwWait = 6, overheadTell = 14, patternTimeout = 100;
        public int jumpNear = 14, jumpFar = 21, approachFrames = 8;
        public PatternBand pressure = new(3f, 1.35f, 55);
        public PatternBand trap = new(2f, 1.2f, 72, 0.25f);
        public PatternBand high = new(2f, 1.35f, 90);
        public PatternBand low = new(2f, 1.35f, 78);
        public PatternBand grab = new(1.5f, 1.05f, 115, 0.15f);
        public PatternBand antiAir = new(1f, 2.2f, 36);
        public PatternBand opening = new(1f, 4f, 30);
        public PatternBand wake = new(1f, 2f, 60);

        [System.Serializable]
        public class PatternBand
        {
            public float weight, near, far, minLevel, maxLevel;
            public int cooldown;

            public PatternBand(float weight, float far, int cooldown, float minLevel = 0f)
            {
                this.weight = weight;
                this.far = far;
                this.cooldown = cooldown;
                this.minLevel = minLevel;
                maxLevel = 1f;
            }
        }

        // Pressing on (AIInputSource.Pressure.cs). A foe other than a boss lets so many free frames pass without a blow, by the stage's level, and a heavy one
        // that much longer. Then how near he fights inside, how often he does when he decides there, and how the same attack twice running weighs.
        public bool pressOn = true;
        public int patienceEasy = 46, patienceHard = 24;
        public float heavyPatience = 1.15f;
        /// <summary>A foe without a distance of his own runs from this far, metres.</summary>
        public float runInFrom = 2.8f;
        /// <summary>Kage has struck at him within so many frames: a guard held for its own sake is as long and as likely as ever. Else it is short, and this likely.</summary>
        public int threatFrames = 100;
        public float calmGuard = 0.3f;
        /// <summary>Where he used to stand he shifts his feet, and stands this often after all, for fewer than <see cref="standMax"/> frames.</summary>
        public float standChance = 0.2f;
        public int standMax = 14;
        /// <summary>While another foe has the turn he stays this much outside the distance he fights at, metres.</summary>
        public float prowlOutside = 0.45f;
        /// <summary>One without a place in the fight paces this often instead of holding still (<see cref="EngagementTuning.circleChance"/> for the others).</summary>
        public float waitCircle = 0.8f;
        public float insideReach = 1.12f, insideChance = 0.7f, insideAggressive = 0.12f, insideRepeat = 0.3f;

        // Under pressure (2026-12-29). A foe whom Kage has kept from striking for so many frames, by the stage's level, with so many blows taken or stopped, strikes his
        // way out. The chance that a string which met his guard is answered. And how long one who fights from further off stays away before he comes in, and has for it.
        public int breakAfterEasy = 120, breakAfterHard = 70, breakBlows = 3;
        public float guardAnswer = 0.7f;
        public int comeInAfter = 200, throwerComesInAfter = 320, comeInFrames = 150;
        // The mini-bosses of the roads come in for a close-range string of theirs: the first after so many frames of having the turn, the next so many after the last.
        public int artsFirst = 45, artsAfter = 170;
        // A fellow in his way for so many frames, with Kage no further than this (metres): he slides past, and not again for so long.
        public int blockedFrames = 10, slipPastRest = 150;
        public float slipPast = 3.2f;

        // Defence and punish switches. The Ronin keeps the original decisions and random draws.
        public bool defendPerWindow = true;
        public bool readThrows = true;
        public bool useMoveReach = true;
        public bool readProjectiles = true;
        public bool keepCharacterParryRate = true;
        /// <summary>Minimum guard time after the expected impact. Longer windows stay covered to their end.</summary>
        public int guardTailFrames = 10;
        public float projectileReach = 9f;
        /// <summary>Fixed distances used only for replay compatibility or with move reach disabled.</summary>
        public float legacyBladeReach = 1.6f, legacyBodyReach = 1.15f;
        public float legacyPunchReach = 0.85f, legacyWeaponReach = 1.3f;

        // ---- ranges ----
        /// <summary>The reach of the sword family's strikes: where the AI's close band ends (the legacy bands' 0.82 and 1.25).</summary>
        public float closeReach = 0.82f, meleeReach = 1.25f;
        /// <summary>
        /// It attacks from this much beyond <see cref="meleeReach"/>. The JS game adds 30 px (0.26 m); Unity's strikes close the gap quicker, and a
        /// smaller margin keeps a foe whose preferred range lies beyond it (the agile profile's 1.39 m) outside its own range, where it dashes in.
        /// </summary>
        public float attackRangeMargin = 0.08f;
        /// <summary>A ranged foe backs off when nearer than its preferred range minus this (JS 120 px).</summary>
        public float rangedBackOff = 1.04f;
        /// <summary>A ranged foe shoots from beyond this (JS 220 px); any foe with a Special shot throws it from beyond <see cref="specialFar"/> (JS 300 px).</summary>
        public float shotRange = 1.9f, specialFar = 2.6f;
        /// <summary>A dash-in (JS 420 px) and a jump-in (JS 380 px) start from no further than this.</summary>
        public float dashInRange = 3.65f, jumpInRange = 3.3f;
        /// <summary>A throw is tried from this close (JS 90 px).</summary>
        public float grabRange = 0.78f;
        /// <summary>The Special (the ranged shot) needs this much Shadow, as in the legacy AI.</summary>
        public float specialMeter = 35f;

        // ---- lunging ----
        /// <summary>
        /// Out of attack range but nearer than <see cref="lungeRange"/>, a foe that would attack (aggression) throws the shadow step, the
        /// weapon's lunge, with this share of that chance: it closes the gap with a blow rather than only walking (the legacy AI did so from
        /// 1.25 to 2.2 m). It is what lets a foe pressed behind another in a group fight still attack.
        /// </summary>
        public float lungeRange = 2.0f, lungeShare = 0.35f;

        // ---- spacing ----
        /// <summary>
        /// A foe in range that did not attack and stands nearer than its preferred range minus <see cref="spacingBand"/> backs off a step with chance
        /// <see cref="spacingChance"/> per decision, so the preferred range holds from both sides (the JS game only walks in to it).
        /// </summary>
        public float spacingBand = 0.2f, spacingChance = 0.6f;

        // ---- decisions ----
        /// <summary>Chance per decision, once in range and not attacking, that it side-steps (strafes); and that it holds its guard up for a moment (JS 0.35, 0.2).</summary>
        public float strafeChance = 0.35f, holdGuardChance = 0.2f;
        /// <summary>A voluntary guard lasts this many frames (JS 0.3 to 0.7 s).</summary>
        public int holdGuardMin = 18, holdGuardMax = 42;
        /// <summary>After a hit, the chance it chains the next attack of the string while its combo has attacks left.</summary>
        public float comboFollow = 0.85f;
        /// <summary>Below this share of its health the AI changes aggression: by <see cref="lowHealthRashness"/> (JS +0.15), or minus <see cref="lowHealthBoldness"/> (JS 0.1) for a cautious profile.</summary>
        public float lowHealthFraction = 0.35f, lowHealthRashness = 0.15f, lowHealthBoldness = 0.1f;
        /// <summary>A boss phase's <c>aggressive</c> flag adds this to aggression (JS 0.2) and multiplies ability chances by <see cref="aggressiveAbilityMul"/> (JS 1.3). SAN-102 sets <see cref="AIInputSource.aggressive"/>.</summary>
        public float aggressiveBonus = 0.2f, aggressiveAbilityMul = 1.3f;
        /// <summary>
        /// A phase that shows its whole kit (<see cref="PhaseDef.showWholeKit"/>, Raikon): an ability not yet played this phase is picked this many
        /// times as often as one already played, and is never passed over on the chance roll.
        /// </summary>
        public float kitUnseenWeight = 6f;
        /// <summary>
        /// Frames a whole-kit phase runs before an unplayed reaction (Iron Guard, Sky-Splitter) or escape (Afterimage Feint) is also thrown on its
        /// own, without the spam, jump or combo it normally answers: 6 s, time enough for the reaction to come up the usual way.
        /// </summary>
        public int kitGraceFrames = 360;
        /// <summary>
        /// After <see cref="kitGraceFrames"/>, a whole-kit phase throws an ability it has not played from as near as this (metres), whatever the near end
        /// of its band: a foe who stays in close still sees the iaijutsu, the thrown anchor and the sky bolts.
        /// </summary>
        public float kitNearFloor = 0.6f;
        /// <summary>A heavy profile's decision gaps are this much longer (JS 1.3).</summary>
        public float heavyThinkMul = 1.3f;
        /// <summary>The chance that an unanswered attack (no parry, guard or dodge rolled) is traded with a quick punch, times aggression (JS 0.4).</summary>
        public float tradeChance = 0.4f;
        /// <summary>An attack that cannot be guarded (Unblockable, a grab) is never guarded, and the dodge chance is higher by this (JS 0.3).</summary>
        public float unblockableDodgeBonus = 0.3f;

        // ---- reading the opponent, and parrying it (docs/combat-flow.md) ----
        /// <summary>A profiled foe remembers the opponent's last <see cref="readHistory"/> attack starts, each for <see cref="readWindowFrames"/> (4 s).</summary>
        public int readWindowFrames = 240;
        public int readHistory = 6;
        /// <summary>Each earlier start of the same attack in that memory adds this to its parry chance (a repeated button or string is predictable), up to <see cref="readMax"/>; times the tier's skill.</summary>
        public float readPerRepeat = 0.12f;
        public float readMax = 0.36f;
        /// <summary>An attack that runs into a foe's held guard (its defensive stance) adds this to its parry chance, times the tier's skill.</summary>
        public float stanceParry = 0.3f;
        /// <summary>The tier's skill at the read and the stance: a regular foe barely, an elite foe some, a sub-boss and a boss fully.</summary>
        public float parrySkillRegular = 0.25f, parrySkillElite = 0.6f, parrySkillSub = 0.9f, parrySkillBoss = 1.1f;
        /// <summary>The read and the stance never lift a parry chance above this (a profile whose own rate is higher keeps it).</summary>
        public float parryCap = 0.55f;
        /// <summary>The chance a profiled foe answers its own parry (after the tier's delay, <see cref="ParryTuning.AnswerDelayFor"/>).</summary>
        public float answerChance = 0.85f;

        /// <summary>The least chance that a player read as repeating himself is parried.</summary>
        public float SpamParryFor(CombatTier tier) => tier switch
        {
            CombatTier.Boss => spamParryBoss, CombatTier.Sub => spamParrySub, _ => spamParryElite,
        };

        /// <summary>The tier's skill at reading and stance parries.</summary>
        public float ParrySkillFor(CombatTier tier) => tier switch
        {
            CombatTier.Elite => parrySkillElite, CombatTier.Sub => parrySkillSub, CombatTier.Boss => parrySkillBoss, _ => parrySkillRegular,
        };
    }
}
