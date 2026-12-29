using UnityEngine;

namespace Kage
{
    /// <summary>
    /// More of the same for Act I's four (the owner's report of 2026-12-29: "they rarely fight at all ... add more close-range combat mechanics to the
    /// sub-bosses"). With two attacks each, a Kage who stood against them met the same two over and over. Each has three more strings now, in his own style and in both
    /// phases, and the ones who keep their weapon through both have a fourth, longer one that only the second phase knows. They mix high, low and overhead,
    /// hold one beat longer than the others, and run into each other (<see cref="SubBossTier.Chain"/>).
    /// <para>
    /// And each has an <b>answer</b> (<see cref="Answer"/>): when Kage's string is spent, on his guard or in the air, he takes the opening with a blow that light
    /// cuts don't stop. It is what gets him out from under a Kage who keeps swinging; the shove (<see cref="PushAway"/>) stays for one who crowds him for long.
    /// </para>
    /// <para>
    /// No new motion was rendered for them. They are cut together from drawings he has (SpriteSplices.ActOne.cs), blow by blow with the pose, the frames round it and
    /// the points that belong to the drawing. So change a blow here and its cut there together.
    /// </para>
    /// </summary>
    public static partial class CloseQuarters
    {
        public const string HookAndShove = "kuroe.hookAndShove", StrikeOut = "kuroe.strikeOut", FinalNotice = "kuroe.finalNotice", RedLine = "kuroe.redLine", TurnedPage = "kuroe.turnedPage";
        public const string TwinGates = "garan.twinGates", CollarTie = "garan.collarTie", Pestle = "garan.pestle", HornToll = "garan.hornToll";
        public const string ReapAndRam = "garan.reapAndRam", HiltStorm = "garan.hiltStorm", HornsAndGate = "garan.hornsAndGate", TollGate = "garan.tollGate";
        public const string GutterKnee = "hisame.gutterKnee", FlashFlood = "hisame.flashFlood", Eddy = "hisame.eddy", Cloudburst = "hisame.cloudburst", PassingShower = "hisame.passingShower";
        public const string Breach = "shiden.breach", FerruleReap = "shiden.ferruleReap", BootDrill = "shiden.bootDrill", LastDrill = "shiden.lastDrill", TurnedHaft = "shiden.turnedHaft";

        /// <summary>The answers, one for each way a sub-boss of Act I fights.</summary>
        public static readonly string[] Answers = { TurnedPage, HornToll, TollGate, PassingShower, TurnedHaft };

        /// <summary>Metres: an answer is begun no further from Kage than this. Frames: how long after a blow of Kage's was begun his string still counts as just over.</summary>
        public const float AnswerFar = 1.35f;
        const int JustOver = 42;

        /// <summary>A whole leg: at touching distance the knee meets him, a step away the boot.</summary>
        static readonly HitPoint[] Leg = { HitPoint.FootN, HitPoint.ShinN, HitPoint.KneeN };
        /// <summary>The shaft across both hands.</summary>
        static readonly HitPoint[] Haft = { HitPoint.Hilt, HitPoint.Fist };

        /// <summary>
        /// Registers an answer: asked on every free frame (<see cref="AbilityDef.reactive"/>), taken when Kage's string is <see cref="Spent"/>, never an opener.
        /// </summary>
        /// <param name="outOf">Blows in a row after which it is his way out of a combo as well (<see cref="Cornered"/>); 0: he has none.</param>
        static AbilityDef Answer(MoveDef move, double cooldown, float chance, int outOf = 0)
        {
            var a = BossAbility.Reg(move.id, move, cooldown, 0f, AnswerFar, chance, Spent);
            a.reactive = true;
            if (outOf > 0)
            {
                a.escapeAfterHits = 2;
                a.escapeIf = (self, _) => Cornered(self, outOf);
            }
            return a;
        }

        /// <summary>
        /// The two who are light enough to be held in place: a Kage who fought them kept them reeling for up to three and a half seconds (2026-12-29). After
        /// <paramref name="blows"/> in a row, or once he has been kept from striking for long, the answer comes out of the reel. It is no slower to see than otherwise, it
        /// costs him every blow he took, and it is spent for as long as it cools down.
        /// </summary>
        static bool Cornered(Fighter self, int blows) => AIInputSource.Of(self) is { PressesOn: true, passive: false } ai && self.Grounded && self.opponent is { Grounded: true } kage &&
            Mathf.Abs(kage.Pos.x - self.Pos.x) <= AnswerFar && (self.HitsTakenInARow >= blows || ai.PressedLong);

        /// <summary>
        /// Kage stands in front of him, has just swung, and nothing of his is still to come: he recovers from it, or his last blow was stopped a moment ago. A Kage
        /// who waits, reels, lies or gets up is left to the rest of the kit.
        /// </summary>
        public static bool Spent(Fighter self, Fighter kage)
        {
            if (self == null || kage == null || !kage.Grounded || kage.IsDown || (kage.Pos.x - self.Pos.x) * self.facing <= 0f) return false;
            if (kage.state is FState.Hitstun or FState.Launched or FState.Thrown) return false;
            if (kage.IsAttacking) return kage.move.hits.Count > 0 && kage.moveFrame > Fighter.LastActiveFrame(kage.move);
            return kage.LightAttacksWithin(JustOver) > 0;
        }

        /// <summary>
        /// The ink of Red Line. It is no fifth blow of the string: it lies where a Kage would step back to, not in front of her feet, and bursts when he has long been free
        /// again. Whoever goes in to punish her is out of it, whoever backs off has to see it.
        /// </summary>
        static readonly HazardDef RedInk = new()
        {
            id = "kuroe.redLine.ink", telegraphFrames = 48, strikeFrames = 5, size = new Vector2(1.3f, .55f),
            hit = new HitWindow { dmg = 4, level = HitLevel.Mid, kb = new Vector2(1.6f, 2.8f), stun = 22, hitstop = 6, shake = .18f },
            telegraphCue = KuroeAbilities.InkLineMarkCue, strikeCue = KuroeAbilities.InkLineStrikeCue,
        };

        // ---------------------------------------------------------------------------------------------- Kuroe
        /// <summary>The staff does the work the brush has no room for: its butt, a hook of the shaft behind the knee, a shove with it upright.</summary>
        static void StringsOfKuroe()
        {
            Pose Ready() => KuroeMoves.Guard();
            Pose Crossed() => P().Hip(-.05f, -.12f, -2f).Chest(9f).Head(-6f).Feet(.22f, -.30f);
            Pose Shoved(float x, float y, float blade) => Hold(P().Hip(.12f, -.18f, -10f).Chest(-20f).Head(11f).Feet(.46f, -.32f), x, y, blade);
            Pose Butt() => Hold(Coil(P()), -.16f, .90f, 148f);
            Pose Butted() => Hold(Reach(P()), .76f, .91f, 168f);
            Pose Hooked() => Hold(P().Hip(.10f, -.38f, -8f).Chest(-34f).Head(19f).Feet(.42f, -.32f), .53f, .69f, -17f);
            Pose Under(float drop) => Hold(P().Hip(-.04f, drop, 6f).Chest(-10f).Head(8f).Feet(.28f, -.32f), -.18f, 1.10f, -166f);
            Pose Leaning(float hip, float drop) => P().Hip(hip, drop, -12f).Chest(-22f).Head(12f).Feet(.42f, -.28f);

            // She steps in behind the butt, from as far off as her longer strokes leave him. The same turn of the staff takes it round behind his knee; and while he hops, the shaft stands up between them and throws him off.
            Reg(new MoveDef(HookAndShove, "Hook and Shove", 86)
                .Key(6, Butt(), Ease.OutQuad).Key(15, Butt()).Key(18, Butted(), Ease.OutQuad).Key(20, Hold(Reach(P()), .78f, .92f, 169f))
                .Key(27, Under(-.20f), Ease.InOutQuad).Key(34, Under(-.24f)).Key(37, Hooked(), Ease.OutExpo).Key(42, Hooked())
                .Key(50, Hold(Crossed(), .10f, 1.02f, 102f), Ease.InOutQuad).Key(56, Hold(Crossed(), .08f, 1.04f, 103f)).Key(58, Shoved(.66f, .98f, 83f), Ease.OutExpo).Key(62, Shoved(.70f, .94f, 81f))
                .Key(68, Shoved(.58f, .94f, 76f)).Key(86, Ready(), Ease.InOutQuad)
                .Travel(6, 15, .60f).Travel(27, 35, .14f).Travel(50, 57, .22f).Travel(68, 84, -.36f)
                .Strike(16, 20, Hilt, 3, HitLevel.Mid, StrikeVector.Thrust)
                .Strike(36, 40, Blade, 3, HitLevel.Low, StrikeVector.Low)
                .Finish(58, 61, Haft, 5, HitLevel.Mid, StrikeVector.Thrust)
                .Cue(4, KuroeAbilities.SealGlintCue).Cue(36, KuroeAbilities.InkSweepCue).Cue(58, KuroeAbilities.InkArcUpCue).Fx(58, 58, FxKind.Dust).Sword(), 2.6, 1.9f);

            // The shaft into his chest, and then she waits with the brush over her head for a beat longer than he likes.
            Reg(new MoveDef(StrikeOut, "Strike Out", 78)
                .Key(5, Hold(Crossed(), .24f, 1.02f, 84f), Ease.OutQuad).Key(9, Hold(Crossed(), .10f, 1.02f, 102f), Ease.OutQuad).Key(14, Hold(Crossed(), .08f, 1.04f, 103f)).Key(16, Shoved(.66f, .98f, 83f), Ease.OutExpo)
                .Key(20, Shoved(.70f, .94f, 81f)).Key(26, Shoved(.58f, .94f, 76f)).Key(34, KuroeMoves.Raised(), Ease.OutQuad).Key(42, KuroeMoves.Raised())
                .Key(45, KuroeMoves.Smashed(), Ease.InCubic).Key(46, KuroeMoves.Smashed()).Key(48, KuroeMoves.Pressed(), Ease.InCubic).Key(56, KuroeMoves.Pressed()).Key(78, Ready(), Ease.InOutQuad)
                .Travel(8, 15, .36f).Travel(35, 44, .16f).Travel(58, 72, -.34f)
                .Strike(16, 19, Haft, 3, HitLevel.Mid, StrikeVector.Thrust, .14f)
                .Finish(44, 48, Blade, 7, HitLevel.Overhead, StrikeVector.HighOverhead, .12f)
                .Cue(4, KuroeAbilities.SealGlintCue).Cue(30, KuroeAbilities.SealGlintCue).Cue(45, KuroeAbilities.InkSlamCue).Fx(30, 30, FxKind.Glint).Fx(45, 45, FxKind.Dust).Sword(), 2.8);

            // The seal under his chin, and her boot after it: he goes back to where the brush reaches.
            Reg(new MoveDef(FinalNotice, "Final Notice", 60)
                .Key(6, Away(Coil(P())).HandN(-.10f, 1.14f, 30f), Ease.OutQuad).Key(15, Away(Coil(P())).HandN(-.12f, 1.14f, 30f)).Key(18, Away(Reach(P())).HandN(.86f, 1.07f, 60f), Ease.OutQuad)
                .Key(20, Away(Reach(P())).HandN(.85f, 1.11f, 60f))
                .Key(30, P().Hip(.02f, -.07f, 10f).Chest(8f).Head(-4f).LegN(100f, -118f, 10f).FootF(-.18f, .13f).HandF(-.12f, 1.02f).Blade(92f).HandN(.14f, 1.24f, 10f), Ease.InOutQuad)
                .Key(34, P().Hip(.02f, -.07f, 10f).Chest(8f).Head(-4f).LegN(102f, -118f, 10f).FootF(-.18f, .13f).HandF(-.12f, 1.02f).Blade(92f).HandN(.14f, 1.24f, 10f))
                .Key(38, P().Hip(.42f, -.02f, 18f).Chest(18f).Head(-9f).LegN(110f, -2f, 14f).FootF(.06f, .13f).HandF(-.16f, 1.02f).Blade(96f).HandN(.10f, 1.26f, 10f), Ease.OutExpo)
                .Key(41, P().Hip(.42f, -.02f, 18f).Chest(18f).Head(-9f).LegN(98f, -2f, 14f).FootF(.06f, .13f).HandF(-.16f, 1.02f).Blade(96f).HandN(.10f, 1.26f, 10f))
                .Key(60, Ready(), Ease.InOutQuad)
                .Travel(8, 15, .40f).Travel(27, 35, .16f).Travel(43, 56, -.36f)
                .Strike(16, 20, Near, 3, HitLevel.High, StrikeVector.Thrust)
                .Finish(36, 39, Leg, 5, HitLevel.Mid, StrikeVector.Thrust)
                .Cue(4, KuroeAbilities.SealGlintCue), 2.6);

            // "Redacted" only: four strokes at four heights without a stop, and the last throws its ink on the deck behind him (RedInk).
            Reg(new MoveDef(RedLine, "Red Line", 104)
                .Key(6, Away(Coil(P())).HandN(-.10f, 1.10f, 40f), Ease.OutQuad).Key(14, Away(Coil(P())).HandN(-.12f, 1.10f, 40f)).Key(17, Away(Drive(P())).HandN(.47f, 1.06f, 120f), Ease.OutQuad)
                .Key(19, Away(Drive(P())).HandN(.48f, 1.03f, 120f)).Key(26, Butt(), Ease.InOutQuad).Key(29, Butt()).Key(32, Butted(), Ease.OutQuad).Key(34, Hold(Reach(P()), .78f, .92f, 169f))
                .Key(42, Away(HeelUp(P())).HandN(.30f, 1.16f, 40f), Ease.InOutQuad).Key(47, Away(HeelUp(P())).HandN(.30f, 1.17f, 40f)).Key(50, Away(HeelDown(P())).HandN(.26f, 1.12f, 40f), Ease.OutQuad)
                .Key(52, Away(HeelDown(P())).HandN(.25f, 1.11f, 40f)).Key(62, Hold(Leaning(.06f, -.14f), -.24f, .96f, -150f), Ease.InOutQuad).Key(67, Hold(Leaning(.06f, -.14f), -.26f, .96f, -154f))
                .Key(70, Hold(Leaning(.14f, -.12f), .05f, 1.04f, 11f), Ease.OutExpo).Key(71, Hold(Leaning(.14f, -.12f), .05f, 1.04f, 11f)).Key(73, Hold(Leaning(.10f, -.08f), .10f, 1.22f, 62f), Ease.InCubic)
                .Key(80, Hold(Leaning(.10f, -.08f), .08f, 1.26f, 72f)).Key(104, Ready(), Ease.InOutQuad)
                .Travel(9, 15, .30f).Travel(25, 30, .12f).Travel(42, 48, .16f).Travel(61, 68, .16f).Travel(82, 98, -.40f)
                .Strike(15, 19, Near, 2, HitLevel.High, StrikeVector.Mid)
                .Strike(30, 34, Hilt, 2, HitLevel.Mid, StrikeVector.Thrust)
                .Strike(48, 52, Heel, 3, HitLevel.Low, StrikeVector.Low)
                .Finish(69, 73, Blade, 5, HitLevel.Mid, StrikeVector.Upward, .13f)
                .HazardAlso(70, RedInk, 2.3f)
                .Cue(4, KuroeAbilities.SealGlintCue).Cue(60, KuroeAbilities.InkSoakCue).Cue(69, KuroeAbilities.InkArcUpCue).Fx(48, 48, FxKind.Dust).Sword(), 5.0, 1.5f);

            // One turn of the staff behind her shoulder, and its butt comes through whatever he has left open.
            Answer(new MoveDef(TurnedPage, "Turned Page", 44)
                .Key(6, Butt(), Ease.OutQuad).Key(14, Butt()).Key(17, Butted(), Ease.OutQuad).Key(19, Hold(Reach(P()), .78f, .92f, 169f)).Key(26, Hold(Reach(P()), .70f, .94f, 160f)).Key(44, Ready(), Ease.InOutQuad)
                .Travel(7, 14, .48f).Travel(26, 40, -.34f)
                .Armour(5, 19)
                .Finish(15, 19, Hilt, 4, HitLevel.Mid, StrikeVector.Thrust)
                .Cue(3, KuroeAbilities.SealGlintCue).Cue(15, KuroeAbilities.InkPunishCue).Fx(3, 3, FxKind.Glint).Fx(15, 15, FxKind.Dust), 3.4, .7f, outOf: 4);
        }

        // ---------------------------------------------------------------------------------------------- Garan
        /// <summary>Sumo and karate while his hands are empty: open palms into a shin kick, a hold on the collar, a hook that pulls him onto the knee.</summary>
        static void StringsOfGaran()
        {
            Pose Fists() => GaranMoves.Fists();
            Pose Guarded(Pose p) => p.HandF(.26f, 1.20f, 40f);
            Pose Butted(Pose p) => p.Hip(.04f, -.17f, -9f).Chest(-24f).Head(12f).Feet(.46f, -.33f);
            Pose Sunk() => P().Hip(0f, -.44f, 2f).Chest(-30f).Head(22f).Feet(.52f, -.34f).HandN(.44f, .46f, -80f).HandF(.36f, .44f, -80f);
            // The hand comes from his belt, so that the blow meets a Kage who touches him on its way out: at full stretch it is past him
            Pose Belted() => Sunk().HandN(.06f, 1.00f, -80f);
            Pose Palmed(bool near)
            {
                var p = P().Hip(.12f, -.2f, -10f).Chest(-22f).Head(10f).Feet(.44f, -.3f);
                return near ? p.HandN(.82f, .96f, 0f).HandF(.2f, 1.12f, 30f) : p.HandF(.69f, .88f, 0f).HandN(.24f, 1.2f, 30f);
            }
            Pose Between() => P().Hip(.06f, -.22f, -6f).Chest(-16f).Head(8f).Feet(.4f, -.3f).HandN(.4f, 1.24f, 60f).HandF(.34f, 1.18f, 60f);
            Pose LegUp() => P().Hip(.04f, -.18f, 8f).Chest(8f).Head(-4f).LegN(78f, -95f, 10f).FootF(-.18f, .14f).HandN(.34f, 1.2f, 40f).HandF(.24f, 1.14f, 40f);
            Pose LegOut(float thigh) => P().Hip(.24f, -.16f, 14f).Chest(14f).Head(-6f).LegN(thigh, -4f, 24f).FootF(-.16f, .14f).HandN(.26f, 1.18f, 35f).HandF(.2f, 1.12f, 35f);

            // Two open hands drive his guard up, and the shin goes in under it.
            Reg(new MoveDef(TwinGates, "Twin Gates", 77)
                .Key(8, Sunk(), Ease.OutQuad).Key(16, Belted()).Key(19, Palmed(true), Ease.OutQuad).Key(24, Between(), Ease.InOutQuad).Key(28, Between()).Key(32, Palmed(false), Ease.OutExpo).Key(37, Between(), Ease.InOutQuad)
                .Key(45, LegUp(), Ease.InOutQuad).Key(48, LegUp()).Key(52, LegOut(66f), Ease.OutExpo).Key(56, LegOut(64f)).Key(77, GaranMoves.Guard(), Ease.InOutQuad)
                .Travel(9, 16, .14f).Travel(23, 29, .20f).Travel(42, 50, .24f).Travel(60, 74, -.34f)
                .Strike(17, 20, Near, 4, HitLevel.Mid, StrikeVector.Thrust, .16f)
                .Strike(30, 33, FarHand, 4, HitLevel.High, StrikeVector.Thrust, .16f)
                .Finish(51, 55, Leg, 7, HitLevel.Low, StrikeVector.Low, .15f)
                .Cue(4, GaranAbilities.ScarChargeCue).Cue(18, GaranAbilities.PalmWaveCue).Cue(31, GaranAbilities.PalmWaveCue).Cue(51, GaranAbilities.GedanKickCue).Fx(17, 17, FxKind.Dust), 3.2, 1.2f);

            // An open hand takes hold of the collar, and whatever Kage does with his guard the throw is already coming: he steps out, jumps or strikes in the tell of it.
            var tie = new MoveDef(CollarTie, "Collar Tie", 48)
                .Key(8, Sunk(), Ease.OutQuad).Key(16, Belted()).Key(19, Palmed(true), Ease.OutQuad).Key(25, Between(), Ease.InOutQuad).Key(48, GaranMoves.Guard(), Ease.InOutQuad)
                .Travel(9, 16, .14f).Travel(28, 42, -.10f)
                .Strike(17, 20, Near, 3, HitLevel.Mid, StrikeVector.Thrust, .16f, stun: 12)
                .Impulse(17, new Vector2(2f, .4f))
                .Cue(4, GaranAbilities.ScarChargeCue).Cue(18, GaranAbilities.PalmWaveCue).Fx(4, 4, FxKind.Glint);
            tie.onContact = AbilityCatalog.Get(GaranAbilities.ClinchId).move;
            Reg(tie, 8.0, .8f);       // seldom: the throw behind it is his heaviest hit up close

            // The hook turns him, the knee is where he turns to, and the elbow comes down on whoever bends over it, late.
            Reg(new MoveDef(Pestle, "Pestle and Mortar", 86)
                .Key(6, Guarded(Coil(Fists())).HandN(-.20f, .96f, 20f), Ease.OutQuad).Key(15, Guarded(Coil(Fists())).HandN(-.20f, .96f, 20f)).Key(18, Guarded(Reach(Fists())).HandN(.80f, 1.055f), Ease.OutQuad)
                .Key(20, Guarded(Reach(Fists())).HandN(.82f, 1.075f)).Key(28, Tall(Fists()).HandN(.56f, 1.24f, 20f).HandF(.54f, 1.20f, 20f), Ease.InOutQuad).Key(33, Tall(Fists()).HandN(.58f, 1.24f, 20f).HandF(.56f, 1.20f, 20f))
                .Key(36, KneeUp(Fists(), 138f).Hip(.17f, .02f, 6f).HandN(.28f, .98f, 10f).HandF(.24f, .96f, 10f), Ease.OutQuad).Key(38, KneeUp(Fists(), 144f).Hip(.17f, .02f, 6f).HandN(.26f, .96f, 10f).HandF(.22f, .94f, 10f))
                .Key(48, Tall(Fists()).HandN(.06f, 1.74f, 110f).HandF(.28f, 1.16f, 30f), Ease.InOutQuad).Key(55, Tall(Fists()).HandN(.05f, 1.75f, 110f).HandF(.28f, 1.16f, 30f))
                .Key(58, Bowed(Fists()).HandN(.50f, 1.18f, 100f).HandF(.10f, .98f, 20f), Ease.OutQuad).Key(60, Bowed(Fists()).HandN(.52f, 1.08f, 100f).HandF(.08f, .96f, 20f)).Key(86, GaranMoves.Guard(), Ease.InOutQuad)
                .Travel(8, 15, .26f).Travel(26, 33, .24f).Travel(47, 55, .10f).Travel(66, 80, -.34f)
                .Strike(16, 20, Near, 4, HitLevel.High, StrikeVector.Mid, .23f)
                .Strike(34, 38, Knee, 4, HitLevel.Mid, StrikeVector.Upward, .17f)
                .Finish(56, 60, Near, 7, HitLevel.Overhead, StrikeVector.HighOverhead, .17f)
                .Cue(4, GaranAbilities.ScarChargeCue).Cue(16, GaranAbilities.SeikenCue).Fx(44, 44, FxKind.Glint).Fx(56, 56, FxKind.Dust), 3.2, 1.2f);

            // Whatever Kage hit him with, he comes through it with his forehead.
            Answer(new MoveDef(HornToll, "Horn Toll", 46)
                .Key(8, Tall(Fists()).HandN(.50f, 1.20f, 20f).HandF(.48f, 1.16f, 20f), Ease.OutQuad).Key(16, Tall(Fists()).HandN(.50f, 1.20f, 20f).HandF(.48f, 1.16f, 20f))
                .Key(19, Butted(Fists()).HandN(.24f, 1.02f, 20f).HandF(.22f, 1.00f, 20f), Ease.OutQuad).Key(22, Butted(Fists()).HandN(.22f, 1.00f, 20f).HandF(.20f, .98f, 20f)).Key(46, GaranMoves.Guard(), Ease.InOutQuad)
                .Travel(8, 16, .38f).Travel(28, 42, -.24f)
                .Armour(4, 22)
                .Finish(17, 22, Brow, 6, HitLevel.Mid, StrikeVector.Thrust, .18f)
                .Cue(3, GaranAbilities.ScarChargeCue).Fx(3, 3, FxKind.Glint).Fx(17, 17, FxKind.Dust), 3.4, .75f);

            // ---- the cleaver in his hands
            Pose Swung(float drop, float chest) => P().Hip(.10f, drop, -8f).Chest(chest).Head(12f).Feet(.42f, -.32f);
            Pose Low() => Hold(P().Hip(-.04f, -.34f, 4f).Chest(-12f).Head(8f).Feet(.34f, -.34f), -.16f, .66f, 212f);
            Pose Reaped(float x, float y, float blade) => Hold(P().Hip(.10f, -.36f, -8f).Chest(-30f).Head(12f).Feet(.42f, -.32f), x, y, blade);
            Pose Rammed(float hand, float blade) => Hold(P().Hip(.02f, -.27f, -10f).Chest(-27f).Head(8f).Feet(.48f, -.34f), -.16f, hand, blade);
            Pose Raised() => Hold(P().Hip(-.08f, -.06f, 8f).Chest(18f).Head(-10f).Feet(.30f, -.32f), -.06f, 1.72f, 150f);
            Pose Fallen(float hip, float drop, float chest, float x, float y, float blade) => Hold(P().Hip(hip, drop, -8f).Chest(chest).Head(12f).Feet(.42f, -.32f), x, y, blade);

            // The flat of the cleaver takes his shins, and his horns the rest of him.
            Reg(new MoveDef(ReapAndRam, "Reap and Ram", 74)
                .Key(9, Low(), Ease.OutQuad).Key(15, Low()).Key(17, Reaped(.40f, .54f, -10f), Ease.OutExpo).Key(19, Reaped(.40f, .54f, -10f)).Key(20, Reaped(.46f, .60f, -6f), Ease.InCubic)
                .Key(32, Hold(Tall(P()), -.12f, .96f, 150f), Ease.InOutQuad).Key(40, Hold(Tall(P()), -.14f, .96f, 150f)).Key(43, Rammed(.62f, 186f), Ease.OutQuad).Key(46, Rammed(.60f, 188f)).Key(74, GaranMoves.Armed(), Ease.InOutQuad)
                .Travel(9, 16, .34f).Travel(32, 41, .42f).Travel(54, 68, -.40f)
                .Armour(30, 46)
                .Strike(17, 21, Blade, 5, HitLevel.Low, StrikeVector.Low, .10f).Segment(.05f, 1f)
                .Finish(41, 46, Brow, 8, HitLevel.High, StrikeVector.Thrust, .18f)
                .Cue(4, GaranAbilities.ScarChargeCue).Cue(17, GaranAbilities.GedanKickCue).Fx(30, 30, FxKind.Glint).Fx(41, 41, FxKind.Dust).Sword(), 3.0, 1.2f);

            // The pommel under his chin, the blade back round at his ankles out of the same turn, and one more from over the shoulder.
            Reg(new MoveDef(HiltStorm, "Hilt and Storm", 96)
                .Key(7, Hold(Coil(P()), -.14f, 1.02f, 160f), Ease.OutQuad).Key(16, Hold(Coil(P()), -.16f, 1.02f, 160f)).Key(19, Hold(Reach(P()), .72f, 1.05f, 196f), Ease.OutQuad).Key(21, Hold(Reach(P()), .72f, 1.12f, 200f))
                .Key(30, Low(), Ease.InOutQuad).Key(35, Low()).Key(37, Reaped(.40f, .54f, -10f), Ease.OutExpo).Key(39, Reaped(.40f, .54f, -10f)).Key(40, Reaped(.46f, .60f, -6f), Ease.InCubic)
                .Key(54, Hold(Tall(P()), .02f, 1.52f, 128f), Ease.InOutQuad).Key(63, Hold(Tall(P()), .02f, 1.54f, 130f)).Key(66, Hold(Swung(-.16f, -20f), .28f, .88f, -3f), Ease.OutQuad)
                .Key(68, Hold(Swung(-.24f, -28f), .25f, .95f, -36f), Ease.InCubic).Key(96, GaranMoves.Armed(), Ease.InOutQuad)
                .Travel(10, 17, .36f).Travel(29, 36, .14f).Travel(55, 64, .18f).Travel(76, 90, -.40f)
                .Armour(10, 21)
                .Strike(17, 21, Hilt, 4, HitLevel.High, StrikeVector.Upward, .15f)
                .Strike(37, 41, Blade, 4, HitLevel.Low, StrikeVector.Low, .10f).Segment(.05f, 1f)
                // on 64, and not a little sooner: at his speed the picture skipped the first drawing of the cut, the one that is still high (FoeMoveSetChecks, Reach)
                .Finish(64, 68, Blade, 8, HitLevel.Mid, StrikeVector.Mid, .11f).Segment(.05f, 1f)
                .Cue(4, GaranAbilities.ScarChargeCue).Cue(37, GaranAbilities.GedanKickCue).Cue(64, GaranAbilities.HeavyPalmWaveCue).Gust(64, new Vector2(9f, -4f), .16f).Fx(64, 64, FxKind.Dust).Sword(), 3.2, 1.2f);

            // His horns lift Kage's head for the cleaver, which hangs over both of them before it falls.
            Reg(new MoveDef(HornsAndGate, "Horns and Gate", 88)
                .Key(7, Hold(Tall(P()), -.12f, .96f, 150f), Ease.OutQuad).Key(18, Hold(Tall(P()), -.14f, .96f, 150f)).Key(21, Rammed(.62f, 186f), Ease.OutQuad).Key(24, Rammed(.60f, 188f))
                .Key(36, Raised(), Ease.InOutQuad).Key(46, Raised()).Key(49, Fallen(.12f, -.24f, -24f, .40f, .76f, -1f), Ease.InCubic).Key(51, Fallen(.12f, -.24f, -24f, .40f, .76f, -1f))
                .Key(53, Fallen(.10f, -.32f, -34f, .02f, .70f, -23f), Ease.InCubic).Key(62, Fallen(.10f, -.32f, -34f, .02f, .70f, -23f)).Key(88, GaranMoves.Armed(), Ease.InOutQuad)
                .Travel(10, 18, .40f).Travel(37, 47, .16f).Travel(66, 82, -.36f)
                .Armour(8, 24)
                .Strike(19, 24, Brow, 5, HitLevel.High, StrikeVector.Thrust, .18f)
                .Finish(49, 53, Blade, 10, HitLevel.Overhead, StrikeVector.HighOverhead, .11f).Segment(.05f, 1f)
                .Cue(4, GaranAbilities.ScarChargeCue).Cue(34, GaranAbilities.ScarChargeCue).Cue(51, GaranAbilities.HeavyPalmWaveCue).Fx(34, 34, FxKind.Glint).Gust(49, new Vector2(5.5f, -11f), .2f).Fx(51, 51, FxKind.Dust).Sword(), 3.4);

            // The grip comes through first, armoured, and the blade follows it round.
            Answer(new MoveDef(TollGate, "Toll Gate", 72)
                .Key(7, Hold(Coil(P()), -.14f, 1.02f, 160f), Ease.OutQuad).Key(16, Hold(Coil(P()), -.16f, 1.02f, 160f)).Key(19, Hold(Reach(P()), .72f, 1.05f, 196f), Ease.OutQuad).Key(21, Hold(Reach(P()), .72f, 1.12f, 200f))
                .Key(31, Hold(Tall(P()), .02f, 1.52f, 128f), Ease.InOutQuad).Key(36, Hold(Tall(P()), .02f, 1.54f, 130f)).Key(39, Hold(Swung(-.16f, -20f), .28f, .88f, -3f), Ease.OutQuad)
                .Key(41, Hold(Swung(-.24f, -28f), .25f, .95f, -36f), Ease.InCubic).Key(72, GaranMoves.Armed(), Ease.InOutQuad)
                .Travel(9, 17, .50f).Travel(30, 37, .16f).Travel(50, 66, -.36f)
                .Armour(4, 21)
                .Strike(17, 21, Hilt, 4, HitLevel.Mid, StrikeVector.Upward, .15f)
                .Finish(37, 41, Blade, 6, HitLevel.Mid, StrikeVector.Mid, .11f).Segment(.05f, 1f)
                .Cue(3, GaranAbilities.ScarChargeCue).Cue(37, GaranAbilities.HeavyPalmWaveCue).Fx(3, 3, FxKind.Glint).Fx(37, 37, FxKind.Dust).Sword(), 3.4, .75f);
        }

        // ---------------------------------------------------------------------------------------------- Hisame
        /// <summary>Never two blows at one height, and never two from the same side: shins and knee, five touches in a second, a sweep that turns into an elbow.</summary>
        static void StringsOfHisame()
        {
            Pose T() => HisameMoves.T();
            Pose Rest() => HisameMoves.Rest();
            Pose Lean(float hip, float drop, float chest) => HisameMoves.Lean(hip, drop, chest);
            Pose LowFan() => Lean(.06f, -.30f, -18f).HandN(.52f, .76f).BladeN(-28f).HandF(.24f, .96f).Blade(70f);
            Pose Lifting() => T().Hip(.06f, -.10f, -4f).Chest(-10f).Head(6f).LegN(70f, -120f, 10f).FootF(-.26f, .15f, -20f).HandN(-.16f, .84f).BladeN(204f).HandF(.06f, 1.40f).Blade(100f);
            Pose Kneed(float thigh) => T().Hip(.16f, -.06f, 4f).Chest(6f).Head(-2f).LegN(thigh, -112f, 10f).FootF(-.10f, .15f, -26f).HandN(-.40f, .80f).BladeN(200f).HandF(-.12f, 1.62f).Blade(112f);
            Pose Turning() => Coil(T()).HandN(.02f, 1.14f).BladeN(100f).HandF(.08f, 1.10f).Blade(84f);

            // Under his guard at the shins, up through it with the knee, and she hangs there for a beat before the far fan falls.
            Reg(new MoveDef(GutterKnee, "Gutter and Eaves", 80)
                .Key(8, Rest().HandN(.18f, .94f).BladeN(118f), Ease.OutQuad).Key(13, Rest().HandN(.16f, .94f).BladeN(118f)).Key(16, LowFan(), Ease.OutExpo).Key(20, LowFan())
                .Key(27, Lifting(), Ease.InOutQuad).Key(31, Lifting()).Key(34, Kneed(84f), Ease.OutExpo).Key(36, Kneed(84f)).Key(38, Kneed(98f), Ease.InCubic)
                .Key(47, Lean(-.02f, -.16f, 8f).HandN(.14f, 1.02f).BladeN(110f).HandF(.04f, 1.66f).Blade(108f), Ease.InOutQuad).Key(53, Lean(-.02f, -.16f, 8f).HandN(.14f, 1.02f).BladeN(110f).HandF(.04f, 1.66f).Blade(108f))
                .Key(56, Lean(.08f, -.24f, -12f).HandN(.12f, 1.12f).BladeN(110f).HandF(.66f, .88f).Blade(-14f), Ease.InCubic).Key(57, Lean(.08f, -.24f, -12f).HandN(.12f, 1.12f).BladeN(110f).HandF(.66f, .88f).Blade(-14f))
                .Key(60, Lean(.08f, -.28f, -16f).HandN(.12f, 1.08f).BladeN(112f).HandF(.66f, .76f).Blade(-28f), Ease.InCubic).Key(80, Rest(), Ease.InOutQuad)
                .Travel(9, 16, .24f).Travel(24, 33, .42f).Travel(47, 55, .10f).Travel(63, 76, -.34f)
                .Strike(16, 20, NearFan, 3, HitLevel.Low, StrikeVector.Low, .12f)
                .Strike(34, 38, Knee, 4, HitLevel.Mid, StrikeVector.Upward, .14f)
                .Finish(56, 60, FarFan, 6, HitLevel.Overhead, StrikeVector.HighOverhead, .12f)
                .Cue(6, HisameAbilities.KochoGlintCue).Cue(17, HisameAbilities.FanSlashCue).Cue(46, HisameAbilities.CutGlintCue).Cue(57, HisameAbilities.StormFanSlashCue).Fx(46, 46, FxKind.Glint).Sword(), 3.2, 1.2f);

            // The rain of her Patter, only that the third drop is at his shins.
            Reg(new MoveDef(FlashFlood, "Flash Flood", 94)
                .Key(6, Coil(T()).HandN(-.12f, 1.02f).BladeN(16f).HandF(.24f, 1.20f).Blade(104f), Ease.OutQuad).Key(15, Coil(T()).HandN(-.14f, 1.02f).BladeN(16f).HandF(.24f, 1.20f).Blade(104f)).Key(18, Drive(T()).HandN(.65f, .95f).BladeN(0f).HandF(.12f, 1.08f).Blade(96f), Ease.OutQuad)
                .Key(19, Drive(T()).HandN(.67f, .96f).BladeN(2f).HandF(.12f, 1.08f).Blade(96f)).Key(25, Coil(T()).HandN(-.04f, 1.00f).BladeN(40f).HandF(.10f, .98f).Blade(16f), Ease.InOutQuad).Key(28, Coil(T()).HandN(-.04f, 1.00f).BladeN(40f).HandF(.10f, .98f).Blade(16f))
                .Key(31, Reach(T()).HandF(.75f, .90f).Blade(3f).HandN(-.12f, 1.00f).BladeN(42f), Ease.OutQuad).Key(32, Reach(T()).HandF(.75f, .92f).Blade(5f).HandN(-.12f, 1.00f).BladeN(44f))
                .Key(39, Rest().HandN(.18f, .94f).BladeN(118f), Ease.InOutQuad).Key(42, Rest().HandN(.16f, .94f).BladeN(118f)).Key(45, LowFan(), Ease.OutExpo).Key(49, LowFan())
                .Key(57, Tall(T()).HandN(.14f, 1.58f).BladeN(112f).HandF(.10f, 1.60f).Blade(108f), Ease.InOutQuad).Key(63, Tall(T()).HandN(.14f, 1.58f).BladeN(112f).HandF(.10f, 1.60f).Blade(108f))
                .Key(66, Bowed(T()).Hip(.18f, -.24f, -14f).HandN(.80f, .84f).BladeN(-21f).HandF(.80f, .84f).Blade(-16f), Ease.OutQuad).Key(67, Bowed(T()).Hip(.18f, -.24f, -14f).HandN(.80f, .76f).BladeN(-29f).HandF(.80f, .74f).Blade(-24f)).Key(94, Rest(), Ease.InOutQuad)
                .Travel(9, 16, .26f).Travel(24, 29, .08f).Travel(38, 44, .14f).Travel(57, 64, .10f).Travel(72, 88, -.36f)
                .Strike(16, 19, NearFan, 2, HitLevel.Mid, StrikeVector.Thrust, .11f)
                .Strike(29, 32, FarFan, 2, HitLevel.High, StrikeVector.Mid, .15f)
                .Strike(45, 49, NearFan, 3, HitLevel.Low, StrikeVector.Low, .12f)
                .Finish(64, 67, BothFans, 5, HitLevel.Mid, StrikeVector.HighOverhead, .11f)
                .Cue(4, HisameAbilities.KochoGlintCue).Cue(46, HisameAbilities.FanSlashCue).Cue(65, HisameAbilities.StormFanSlashCue).Sword(), 3.2, 1.2f);

            // Down on one hand with the heel along the deck, and the turn that carries her up again ends in his jaw.
            Reg(new MoveDef(Eddy, "Eddy", 68)
                .Key(8, T().Hip(0f, -.18f, -4f).Chest(-10f).Head(6f).Feet(.34f, -.34f).HandN(.20f, .86f).BladeN(60f).HandF(.24f, 1.04f).Blade(80f), Ease.OutQuad)
                .Key(13, T().Hip(0f, -.36f, 4f).Chest(-10f).Head(6f).LegN(70f, -70f, 20f).FootF(-.28f, .15f, -30f).HandN(-.20f, .90f).BladeN(130f).HandF(-.10f, 1.24f).Blade(110f), Ease.OutQuad)
                .Key(16, Skid(64f), Ease.OutExpo).Key(18, Skid(64f)).Key(21, Skid(56f), Ease.InCubic).Key(31, Turning(), Ease.InOutQuad).Key(38, Turning())
                .Key(41, Drive(T()).HandN(.42f, 1.10f, 120f).BladeN(140f).HandF(-.22f, .84f).Blade(206f), Ease.OutQuad).Key(43, Drive(T()).HandN(.42f, 1.12f, 120f).BladeN(150f).HandF(-.24f, .84f).Blade(208f)).Key(68, Rest(), Ease.InOutQuad)
                .Travel(4, 15, 1.00f).Travel(29, 38, .34f).Travel(48, 62, -.34f)
                .Strike(16, 21, Leg, 4, HitLevel.Low, StrikeVector.Low, .12f)
                .Finish(39, 43, Near, 6, HitLevel.High, StrikeVector.Mid, .16f)
                .Cue(4, HisameAbilities.KochoGlintCue).Cue(30, HisameAbilities.RainGhostCue).Cue(39, HisameAbilities.AtemiCue).Fx(13, 13, FxKind.Dust).Fx(28, 28, FxKind.Dust).Sword(), 3.0);

            // "Downpour" only: from overhead to his shins, the knee, and both fans scooped up out of the crouch she lands in.
            Reg(new MoveDef(Cloudburst, "Cloudburst", 106)
                .Key(9, Rest().HandF(.02f, 1.7f).Blade(104f).HandN(.02f, .86f).BladeN(148f), Ease.OutQuad).Key(14, Rest().HandF(0f, 1.7f).Blade(108f).HandN(.02f, .86f).BladeN(148f))
                .Key(17, Lean(.11f, -.20f, -12f).HandF(.72f, .99f).Blade(-18f).HandN(-.16f, .90f).BladeN(150f), Ease.InCubic).Key(18, Lean(.11f, -.20f, -12f).HandF(.72f, .99f).Blade(-18f).HandN(-.16f, .90f).BladeN(150f))
                .Key(20, Lean(.18f, -.24f, -12f).HandF(.73f, .85f).Blade(-30f).HandN(-.16f, .88f).BladeN(154f), Ease.InCubic)
                .Key(29, Rest().HandF(.16f, 1.30f).Blade(90f).HandN(0f, .78f).BladeN(166f), Ease.InOutQuad).Key(32, Rest().HandF(.16f, 1.30f).Blade(90f).HandN(0f, .78f).BladeN(166f))
                .Key(35, Lean(.11f, -.30f, -44f).HandN(.83f, .67f).BladeN(-26f).HandF(.20f, 1.16f).Blade(60f), Ease.OutExpo).Key(37, Lean(.11f, -.30f, -44f).HandN(.83f, .67f).BladeN(-26f).HandF(.20f, 1.16f).Blade(60f))
                .Key(39, Lean(.11f, -.32f, -44f).HandN(.81f, .62f).BladeN(-32f).HandF(.20f, 1.14f).Blade(64f), Ease.InCubic)
                .Key(46, Lifting(), Ease.InOutQuad).Key(50, Lifting()).Key(53, Kneed(84f), Ease.OutExpo).Key(55, Kneed(84f)).Key(57, Kneed(98f), Ease.InCubic)
                .Key(68, Rest().Hip(-.08f, -.36f, 6f).Chest(-26f).HandN(.22f, .62f).BladeN(-64f).HandF(.14f, .7f).Blade(-82f), Ease.InOutQuad).Key(73, Rest().Hip(-.08f, -.36f, 6f).Chest(-26f).HandN(.22f, .62f).BladeN(-64f).HandF(.14f, .7f).Blade(-82f))
                .Key(76, Lean(.14f, -.20f, -16f).HandN(.67f, 1.31f).BladeN(-4f).HandF(.60f, 1.16f).Blade(40f), Ease.OutExpo).Key(78, Lean(.14f, -.20f, -16f).HandN(.67f, 1.31f).BladeN(-4f).HandF(.60f, 1.16f).Blade(40f))
                .Key(81, Lean(.17f, -.20f, -16f).HandN(.68f, 1.32f).BladeN(12f).HandF(.58f, 1.24f).Blade(56f), Ease.InCubic).Key(106, Rest(), Ease.InOutQuad)
                .Travel(9, 16, .28f).Travel(28, 34, .14f).Travel(43, 52, .40f).Travel(67, 75, .22f).Travel(86, 100, -.40f)
                .Strike(17, 20, FarFan, 3, HitLevel.Overhead, StrikeVector.HighOverhead, .12f)
                .Strike(35, 39, NearFan, 3, HitLevel.Low, StrikeVector.Low, .12f)
                .Strike(53, 57, Knee, 3, HitLevel.Mid, StrikeVector.Upward, .14f)
                .Finish(76, 81, BothFans, 5, HitLevel.Mid, StrikeVector.Upward, .12f)
                .Cue(5, HisameAbilities.KochoGlintCue).Cue(18, HisameAbilities.StormFanSlashCue).Cue(36, HisameAbilities.FanSlashCue).Cue(66, HisameAbilities.CrackleCue).Cue(77, HisameAbilities.FanWheelCue).Fx(4, 4, FxKind.Glint).Sword(), 4.4, 2.2f);

            // She is past him in one turn, and he has a beat to turn after her before the near fan opens across his back.
            Answer(new MoveDef(PassingShower, "Passing Shower", 60)
                .Key(7, Coil(T()).HandN(.06f, 1.12f).BladeN(80f).HandF(.10f, 1.10f).Blade(84f), Ease.OutQuad).Key(19, Turning())
                .Key(27, Lean(.02f, -.18f, -4f).HandN(-.06f, 1.10f).BladeN(186f).HandF(.18f, 1.02f).Blade(60f), Ease.InOutQuad).Key(31, Lean(.02f, -.18f, -4f).HandN(-.06f, 1.10f).BladeN(186f).HandF(.18f, 1.02f).Blade(60f))
                .Key(34, Lean(.14f, -.20f, -12f).HandN(.62f, 1.03f).BladeN(2f).HandF(-.30f, .96f).Blade(150f), Ease.OutExpo).Key(35, Lean(.14f, -.20f, -12f).HandN(.62f, 1.03f).BladeN(2f).HandF(-.30f, .96f).Blade(150f))
                .Key(38, Lean(.11f, -.20f, -8f).HandN(.55f, 1.04f).BladeN(-6f).HandF(-.32f, .96f).Blade(160f), Ease.InCubic).Key(44, Lean(.11f, -.20f, -8f).HandN(.55f, 1.04f).BladeN(-6f).HandF(-.32f, .96f).Blade(160f)).Key(60, Rest(), Ease.InOutQuad)
                .Vault(7, 20, .95f, .12f, .7f, .3f).NoPush(5, 22)
                .Armour(4, 20)
                .Finish(34, 38, NearFan, 8, HitLevel.Mid, StrikeVector.Mid, .12f)
                .Cue(3, HisameAbilities.KochoGlintCue).Cue(8, HisameAbilities.RainGhostCue).Cue(22, HisameAbilities.KochoGlintCue).Cue(35, HisameAbilities.FanSlashCue).Fx(3, 3, FxKind.Glint).Fx(7, 20, FxKind.AfterImage).Fx(7, 7, FxKind.Dust).Sword(), 3.6, .7f, outOf: 3);
        }

        // ---------------------------------------------------------------------------------------------- Shiden
        /// <summary>The drill with a shortened grip: his shoulder behind the shaft, the butt, the boots, and always the point at the end of it.</summary>
        static void StringsOfShiden()
        {
            Pose Ready() => ShidenMoves.Ready();
            Pose Butt() => Hold(Coil(P()), -.18f, .92f, 134f);
            Pose Shoulder() => Hold(Tall(P()), .09f, 1.11f, 100f);
            Pose Rear() => Hold(P().Hip(-.10f, -.38f, 4f).Chest(-24f).Head(16f).FootN(.28f, .13f).FootF(-.32f, .15f, -25f), -.14f, .68f, 176f);
            Pose Torn(float x, float y, float blade) => Hold(P().Hip(.14f, -.08f, -4f).Chest(8f).Head(-8f).Feet(.44f, -.28f), x, y, blade);
            Pose Upright() => P().Hip(-.08f, -.22f, 2f).Chest(2f).Head(-4f).Feet(.26f, -.32f);

            // His shoulder behind the shaft, armour and all; the step that breaks Kage off him is the step the thrust needs.
            Reg(new MoveDef(Breach, "Breach", 76)
                .Key(7, Shoulder(), Ease.OutQuad).Key(16, Shoulder()).Key(19, Hold(Reach(P()), .75f, .96f, 84f), Ease.OutQuad).Key(21, Hold(Reach(P()), .76f, .96f, 82f))
                .Key(31, ShidenMoves.Coiled(), Ease.InOutQuad).Key(38, ShidenMoves.Coiled()).Key(41, ShidenMoves.Thrust(), Ease.OutExpo).Key(45, ShidenMoves.ThrustEnd()).Key(51, ShidenMoves.ThrustEnd()).Key(76, Ready(), Ease.InOutQuad)
                .Travel(8, 17, .50f).Travel(34, 41, .30f).Travel(54, 70, -.40f)
                .Armour(6, 21)
                .Strike(17, 21, Haft, 2, HitLevel.Mid, StrikeVector.Thrust, .15f)
                .Finish(41, 45, ShidenMoves.Weight, 4, HitLevel.Mid, StrikeVector.Thrust, .11f)
                .Cue(4, ShidenAbilities.ChargeGlintCue).Cue(30, ShidenAbilities.ChargeGlintCue).Cue(42, ShidenAbilities.SpearPierceCue).Fx(4, 4, FxKind.Glint).Fx(17, 17, FxKind.Dust).Fx(41, 41, FxKind.Dust).Sword(), 4.4);

            // The butt at his ribs, and the spear goes on turning: through the ankles, then up under his arms.
            Reg(new MoveDef(FerruleReap, "Ferrule and Reap", 82)
                .Key(7, Butt(), Ease.OutQuad).Key(16, Butt()).Key(19, Hold(Reach(P()), .74f, .95f, 160f), Ease.OutQuad).Key(21, Hold(Reach(P()), .76f, 1.01f, 164f))
                .Key(29, Rear(), Ease.InOutQuad).Key(35, Rear()).Key(38, Hold(ShidenMoves.Sunk(), .57f, .65f, -10f), Ease.OutExpo).Key(40, Hold(ShidenMoves.Sunk(), .57f, .65f, -10f)).Key(42, Hold(ShidenMoves.Sunk(), .70f, .66f, -14f), Ease.InCubic)
                .Key(50, Hold(P().Hip(.04f, -.26f, -2f).Chest(2f).Head(-4f).Feet(.26f, -.32f), .34f, .80f, 6f), Ease.InOutQuad).Key(54, Torn(.48f, 1.32f, 57f), Ease.OutExpo).Key(56, Torn(.48f, 1.32f, 57f))
                .Key(58, Torn(.27f, 1.26f, 66f), Ease.InCubic).Key(63, Torn(.27f, 1.26f, 66f)).Key(82, Ready(), Ease.InOutQuad)
                .Travel(10, 17, .30f).Travel(28, 36, .14f).Travel(47, 53, .20f).Travel(66, 80, -.36f)
                .Strike(17, 21, Hilt, 2, HitLevel.Mid, StrikeVector.Upward)
                .Strike(38, 42, Blade, 3, HitLevel.Low, StrikeVector.Low)
                .Finish(54, 58, Blade, 4, HitLevel.Mid, StrikeVector.Upward, .15f)
                .Cue(4, ShidenAbilities.ChargeGlintCue).Cue(39, ShidenAbilities.LowSweepCue).Cue(55, ShidenAbilities.RisingFangCue).Fx(54, 54, FxKind.Dust).Sword(), 3.4, 1.2f);

            // Nails on his foot, an elbow for his face, and the boot that puts him back where the point is.
            Reg(new MoveDef(BootDrill, "Boot Drill", 90)
                .Key(7, Away(HeelUp(P())).HandN(.30f, 1.16f, 40f), Ease.OutQuad).Key(17, Away(HeelUp(P())).HandN(.30f, 1.17f, 40f)).Key(20, Away(HeelDown(P())).HandN(.24f, 1.12f, 40f), Ease.OutQuad).Key(22, Away(HeelDown(P())).HandN(.22f, 1.10f, 40f))
                .Key(30, Away(Coil(P())).HandN(-.08f, 1.12f, 40f), Ease.InOutQuad).Key(33, Away(Coil(P())).HandN(-.08f, 1.12f, 40f)).Key(36, Away(Drive(P())).HandN(.48f, 1.02f, 120f), Ease.OutQuad).Key(38, Away(Drive(P())).HandN(.49f, 1.02f, 120f))
                .Key(48, ShidenMoves.Chambered(), Ease.InOutQuad).Key(55, ShidenMoves.Chambered()).Key(58, ShidenMoves.Kicked(104f), Ease.OutExpo).Key(61, ShidenMoves.Kicked(98f)).Key(90, Ready(), Ease.InOutQuad)
                .Travel(10, 18, .30f).Travel(29, 34, .14f).Travel(46, 54, .22f).Travel(66, 82, -.38f)
                .Strike(18, 22, Heel, 2, HitLevel.Low, StrikeVector.Low)
                .Strike(34, 38, Near, 3, HitLevel.High, StrikeVector.Mid)
                .Finish(56, 60, Leg, 4, HitLevel.Mid, StrikeVector.Thrust)
                .Cue(4, ShidenAbilities.ChargeGlintCue).Fx(18, 18, FxKind.Dust).Fx(48, 48, FxKind.Glint), 3.4, 1.1f);

            // "Hold the Line" only: the whole drill at arm's length. The banner over his crest hangs long enough to be seen, the point behind it hardly at all.
            Reg(new MoveDef(LastDrill, "Last Drill", 114)
                .Key(7, Butt(), Ease.OutQuad).Key(16, Butt()).Key(19, Hold(Reach(P()), .74f, .95f, 160f), Ease.OutQuad).Key(21, Hold(Reach(P()), .76f, 1.01f, 164f))
                .Key(30, Away(HeelUp(P())).HandN(.30f, 1.16f, 40f), Ease.InOutQuad).Key(36, Away(HeelUp(P())).HandN(.30f, 1.17f, 40f)).Key(39, Away(HeelDown(P())).HandN(.24f, 1.12f, 40f), Ease.OutQuad).Key(41, Away(HeelDown(P())).HandN(.22f, 1.10f, 40f))
                .Key(50, ShidenMoves.OverCrest(), Ease.InOutQuad).Key(59, ShidenMoves.OverCrest()).Key(62, ShidenMoves.Felled(), Ease.InCubic).Key(64, ShidenMoves.Felled()).Key(66, ShidenMoves.FelledEnd(), Ease.InCubic)
                .Key(75, Hold(Upright(), 0f, 1.0f, 3f), Ease.InOutQuad).Key(79, Hold(Upright(), 0f, 1.0f, 3f)).Key(82, Hold(ShidenMoves.Driven(), .80f, 1.0f, 1f), Ease.OutExpo).Key(86, Hold(ShidenMoves.Driven(), .85f, .97f, 0f))
                .Key(92, Hold(ShidenMoves.Driven(), .85f, .97f, 0f)).Key(114, Ready(), Ease.InOutQuad)
                .Travel(10, 17, .30f).Travel(29, 37, .16f).Travel(51, 60, .16f).Travel(74, 82, .30f).Travel(94, 108, -.42f)
                .Strike(17, 21, Hilt, 2, HitLevel.Mid, StrikeVector.Upward)
                .Strike(37, 41, Heel, 3, HitLevel.Low, StrikeVector.Low)
                .Strike(61, 66, Blade, 4, HitLevel.Overhead, StrikeVector.HighOverhead, .12f)
                .Finish(82, 86, ShidenMoves.Weight, 6, HitLevel.Mid, StrikeVector.Thrust, .10f)
                .Cue(4, ShidenAbilities.ChargeGlintCue).Cue(48, ShidenAbilities.CrackleCue).Cue(62, ShidenAbilities.MakiBeatCue).Cue(83, ShidenAbilities.StormPierceCue).Fx(37, 37, FxKind.Dust).Fx(48, 48, FxKind.Glint).Fx(62, 62, FxKind.Dust).Sword(), 5.0, 1.5f);

            // Under Kage's arm with the butt, and the shaft across his chest while he folds.
            Answer(new MoveDef(TurnedHaft, "Turned Haft", 62)
                .Key(7, Butt(), Ease.OutQuad).Key(14, Butt()).Key(18, Hold(Reach(P()), .74f, .95f, 160f), Ease.OutQuad).Key(20, Hold(Reach(P()), .76f, 1.01f, 164f))
                .Key(28, Shoulder(), Ease.InOutQuad).Key(32, Shoulder()).Key(35, Hold(Reach(P()), .75f, .96f, 84f), Ease.OutQuad).Key(37, Hold(Reach(P()), .76f, .96f, 82f)).Key(62, Ready(), Ease.InOutQuad)
                .Travel(8, 15, .46f).Travel(27, 33, .16f).Travel(43, 57, -.36f)
                .Armour(4, 20)
                .Strike(16, 20, Hilt, 3, HitLevel.Mid, StrikeVector.Upward)
                .Finish(33, 37, Haft, 3, HitLevel.Mid, StrikeVector.Thrust, .15f)
                .Cue(3, ShidenAbilities.ChargeGlintCue).Fx(3, 3, FxKind.Glint).Fx(33, 33, FxKind.Dust), 3.6, .75f);
        }

        /// <summary>Her leg along the deck: the picture of her Gutter Slide.</summary>
        static Pose Skid(float lift) => HisameMoves.T().Hip(.22f, -.46f, 6f).Chest(6f).Head(-2f).LegN(lift, -2f, 25f).FootF(-.28f, .15f, -30f)
            .HandN(-.30f, .92f).BladeN(160f).HandF(-.24f, 1.30f).Blade(130f);
    }
}
