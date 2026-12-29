using UnityEngine;

namespace Kage
{
    /// <summary>
    /// What each of Act I's sub-bosses does to a Kage who stands against him (the owner's request, 2026-12-24): two or more attacks of his own with elbows,
    /// knees, heels, a brow and the short end of his weapon, one of them a string of two to four blows. A <see cref="PushAway"/> makes room; these keep the
    /// fight where it is. The AI's side is <see cref="AIInputSource"/>'s FightInside. Act II's have theirs, since 2026-12-25, in their own files. Three or four more strings for each and
    /// his answer to a spent string are in CloseQuarters.Strings.cs (2026-12-29).
    /// <para>
    /// The rules are the same for all of them. The first blow comes after at least <see cref="Windup"/> frames and every next one after <see cref="Beat"/>, so each can be
    /// guarded or parried by itself. A heel on the foot is a Low, an elbow from above an Overhead, the rest are stopped by either guard. Only the last blow is
    /// heavy, nothing in them can't be guarded or knocks Kage down, and after it he stands open for <see cref="Open"/> frames or more. CloseQuartersTests holds them to it.
    /// </para>
    /// <para>
    /// They are drawn (Tools/kage_combat/closeup.py), and timed and measured from the drawings. An elbow is the forearm folded back: the blow is the line
    /// from the elbow to the fist.
    /// </para>
    /// </summary>
    public static partial class CloseQuarters
    {
        /// <summary>Frames: the shortest first windup, the shortest time from one blow to the next, and what a miss leaves open after the last.</summary>
        public const int Windup = 15, Beat = 12, Open = 18;
        /// <summary>Metres: they are begun no further from Kage than this (<see cref="AiTuning.insideReach"/> is the AI's own limit).</summary>
        public const float Far = 1.1f;

        public const string StampSeal = "kuroe.stampSeal", ShortStrokes = "kuroe.shortStrokes";
        public const string Grindstone = "garan.grindstone", ThreshingKnee = "garan.threshingKnee", ButcherBlock = "garan.butcherBlock", HornRam = "garan.hornRam";
        public const string Patter = "hisame.patter", EavesElbow = "hisame.eavesElbow";
        public const string ShortDrill = "shiden.shortDrill", Hobnail = "shiden.hobnail";

        static readonly HitPoint[] Near = { HitPoint.Fist }, FarHand = { HitPoint.FistF }, Hilt = { HitPoint.Hilt }, Heel = { HitPoint.FootN, HitPoint.ShinN },
            Knee = { HitPoint.KneeN }, Brow = { HitPoint.Head }, Blade = { HitPoint.Blade }, NearFan = { HitPoint.BladeN, HitPoint.Fist }, FarFan = { HitPoint.Blade, HitPoint.FistF },
            BothFans = { HitPoint.BladeN, HitPoint.Blade, HitPoint.Fist, HitPoint.FistF };

        /// <summary>Registers a close-range attack: ready again after <paramref name="cooldown"/> seconds, asked only inside.</summary>
        static AbilityDef Reg(MoveDef move, double cooldown, float weight = 1f)
        {
            var a = BossAbility.Reg(move.id, move, cooldown, 0f, Far, 1f);
            a.inside = true;
            a.weight = weight;
            return a;
        }

        // ---------------------------------------------------------------------------------------------- blows
        static FxKind Trail(HitPoint[] with) => with == Knee || with == Heel || with == Leg ? FxKind.TrailFootN : with == Blade || with == ShidenMoves.Weight ? FxKind.TrailBlade : FxKind.TrailFist;

        /// <summary>A blow that goes on into the next one: it holds him there, and hardly moves him. A short stun has him upright again for a blow at his head.</summary>
        static MoveDef Strike(this MoveDef m, int from, int to, HitPoint[] with, int dmg, HitLevel level, StrikeVector way, float radius = .13f, int stun = 21) => m
            .Hit(from, to, with, dmg, level, new Vector2(.5f, 0f), stun: stun, hitstop: 5, shake: .10f, radius: radius).Vector(way)
            .Fx(from - 1, to + 1, Trail(with));

        /// <summary>The last blow, with his weight behind it. Kage reels a step back and stays on his feet.</summary>
        static MoveDef Finish(this MoveDef m, int from, int to, HitPoint[] with, int dmg, HitLevel level, StrikeVector way, float radius = .14f) => m
            .Hit(from, to, with, dmg, level, new Vector2(2.6f, .3f), stun: 22, hitstop: 8, shake: .20f, heavy: true, radius: radius, postureMul: 1.3f).Vector(way)
            .Impulse(from, new Vector2(2f, way == StrikeVector.HighOverhead ? -1.4f : way == StrikeVector.Upward ? 1.2f : .3f))
            .Fx(from - 1, to + 1, Trail(with));

        // ---------------------------------------------------------------------------------------------- the body, chest to chest
        static Pose Coil(Pose p) => p.Hip(-.08f, -.19f, 6f).Chest(9f).Head(-5f).Feet(.32f, -.34f);
        static Pose Drive(Pose p) => p.Hip(.12f, -.17f, -10f).Chest(-19f).Head(10f).Feet(.45f, -.32f);
        static Pose Tall(Pose p) => p.Hip(-.02f, -.08f, 7f).Chest(12f).Head(-7f).Feet(.32f, -.32f);
        static Pose Bowed(Pose p) => p.Hip(.12f, -.24f, -13f).Chest(-31f).Head(17f).Feet(.46f, -.33f);
        /// <summary>The knee up beside him with the heel ready, and the heel on the deck where Kage's foot is.</summary>
        static Pose HeelUp(Pose p) => p.Hip(-.02f, -.05f, 9f).Chest(8f).Head(-4f).LegN(94f, -96f, 10f).FootF(-.14f, .13f);
        static Pose HeelDown(Pose p) => p.Hip(.10f, -.20f, -7f).Chest(-15f).Head(8f).FootN(.55f, .13f).FootF(-.26f, .14f, -16f);
        static Pose KneeUp(Pose p, float thigh = 86f) => p.Hip(.17f, -.04f, 6f).Chest(9f).Head(-5f).LegN(thigh, -116f, 10f).FootF(-.08f, .14f, -18f);
        /// <summary>Behind a straight blow with everything he has, for a hand that lands far out.</summary>
        static Pose Reach(Pose p) => p.Hip(.17f, -.20f, -13f).Chest(-27f).Head(14f).Feet(.48f, -.33f);

        // ---------------------------------------------------------------------------------------------- the four
        static Pose P() => new();
        static Pose Hold(Pose p, float x, float y, float blade) => p.HandF(x, y).Blade(blade).Grip();
        /// <summary>A long shaft put back behind her in one hand.</summary>
        static Pose Away(Pose p) => p.HandF(-.20f, .94f).Blade(114f);

        /// <summary>Kuroe closes the ledger: a heel on his foot and the seal under his chin, or three short strokes with everything but the brush.</summary>
        public static void RegisterKuroe()
        {
            Pose Ready() => KuroeMoves.Guard();
            Reg(new MoveDef(StampSeal, "Stamp and Seal", 58)
                .Key(7, Away(HeelUp(P())).HandN(.30f, 1.16f, 40f), Ease.OutQuad).Key(15, Away(HeelUp(P())).HandN(.30f, 1.17f, 40f)).Key(18, Away(HeelDown(P())).HandN(.26f, 1.12f, 40f), Ease.OutQuad)
                .Key(20, Away(HeelDown(P())).HandN(.25f, 1.11f, 40f)).Key(27, Away(Coil(P())).HandN(-.10f, 1.14f, 30f), Ease.InOutQuad).Key(32, Away(Coil(P())).HandN(-.12f, 1.14f, 30f)).Key(35, Away(Reach(P())).HandN(.86f, 1.07f, 60f), Ease.OutQuad)
                .Key(37, Away(Reach(P())).HandN(.85f, 1.11f, 60f)).Key(58, Ready(), Ease.InOutQuad)
                .Travel(9, 16, .22f).Travel(27, 33, .18f).Travel(42, 54, -.30f)
                .Strike(16, 20, Heel, 3, HitLevel.Low, StrikeVector.Low)
                .Finish(33, 37, Near, 5, HitLevel.High, StrikeVector.Thrust)
                .Cue(4, KuroeAbilities.SealGlintCue).Fx(16, 16, FxKind.Dust), 2.6);

            Reg(new MoveDef(ShortStrokes, "Short Strokes", 74)
                .Key(6, Away(Coil(P())).HandN(-.10f, 1.10f, 40f), Ease.OutQuad).Key(14, Away(Coil(P())).HandN(-.12f, 1.10f, 40f)).Key(17, Away(Drive(P())).HandN(.47f, 1.06f, 120f), Ease.OutQuad)
                .Key(19, Away(Drive(P())).HandN(.48f, 1.03f, 120f)).Key(26, Hold(Coil(P()), -.16f, .90f, 148f), Ease.InOutQuad).Key(29, Hold(Coil(P()), -.16f, .90f, 148f)).Key(32, Hold(Reach(P()), .76f, .91f, 168f), Ease.OutQuad)
                .Key(34, Hold(Reach(P()), .78f, .92f, 169f)).Key(42, Away(HeelUp(P())).HandN(.42f, 1.26f, 30f), Ease.InOutQuad).Key(46, Away(HeelUp(P())).HandN(.42f, 1.26f, 30f)).Key(49, Away(KneeUp(P(), 114f)).HandN(.14f, .96f, 10f), Ease.OutQuad)
                .Key(51, Away(KneeUp(P(), 120f)).HandN(.12f, .94f, 10f)).Key(74, Ready(), Ease.InOutQuad)
                .Travel(9, 15, .30f).Travel(25, 30, .10f).Travel(41, 47, .20f).Travel(56, 70, -.36f)
                .Strike(15, 19, Near, 3, HitLevel.High, StrikeVector.Mid)
                .Strike(30, 34, Hilt, 3, HitLevel.Mid, StrikeVector.Thrust)
                .Finish(47, 51, Knee, 5, HitLevel.Mid, StrikeVector.Upward, .16f)
                .Cue(4, KuroeAbilities.SealGlintCue), 2.6);

            StringsOfKuroe();

            var t = SubBossTier.Kuroe;
            t.Chain(StampSeal, HookAndShove, FinalNotice, KuroeAbilities.QuillReversalId);
            t.Chain(ShortStrokes, StrikeOut, StampSeal, KuroeAbilities.SumiBaraiId);
            t.Chain(HookAndShove, FinalNotice, StrikeOut, KuroeAbilities.QuillReversalId);
            t.Chain(StrikeOut, RedLine, StampSeal, KuroeAbilities.SumiBaraiId);
            t.Chain(FinalNotice, KuroeAbilities.MarginStrokeId, KuroeAbilities.QuillReversalId, HookAndShove);      // the boot has put him where the brush reaches
            t.Chain(RedLine, HookAndShove, KuroeAbilities.QuillReversalId);
            t.Chain(TurnedPage, StrikeOut, HookAndShove, KuroeAbilities.SumiNidanId);
        }

        /// <summary>Garan bare-handed, and with the cleaver in his hands: a cut, the pommel and his horns are left to him then.</summary>
        public static void RegisterGaran()
        {
            Pose Fists() => GaranMoves.Fists();
            Pose Guarded(Pose p) => p.HandF(.26f, 1.20f, 40f);
            Pose Butted(Pose p) => p.Hip(.04f, -.17f, -9f).Chest(-24f).Head(12f).Feet(.46f, -.33f);
            Reg(new MoveDef(Grindstone, "Grindstone", 86)
                .Key(7, Coil(Fists()).HandF(-.12f, .92f, 10f).HandN(.28f, 1.24f, 40f), Ease.OutQuad).Key(16, Coil(Fists()).HandF(-.14f, .92f, 10f).HandN(.28f, 1.24f, 40f)).Key(19, Reach(Fists()).HandF(.83f, 1.03f).HandN(.24f, 1.24f, 40f), Ease.OutQuad)
                .Key(21, Reach(Fists()).HandF(.83f, 1.09f).HandN(.24f, 1.24f, 40f)).Key(30, Guarded(Coil(Fists())).HandN(-.20f, .96f, 20f), Ease.InOutQuad).Key(33, Guarded(Coil(Fists())).HandN(-.20f, .96f, 20f)).Key(36, Guarded(Reach(Fists())).HandN(.80f, 1.055f), Ease.OutQuad)
                .Key(38, Guarded(Reach(Fists())).HandN(.82f, 1.075f)).Key(48, Tall(Fists()).HandN(.50f, 1.20f, 20f).HandF(.48f, 1.16f, 20f), Ease.InOutQuad).Key(54, Tall(Fists()).HandN(.50f, 1.20f, 20f).HandF(.48f, 1.16f, 20f))
                .Key(57, Butted(Fists()).HandN(.24f, 1.02f, 20f).HandF(.22f, 1.00f, 20f), Ease.OutQuad)
                .Key(60, Butted(Fists()).HandN(.22f, 1.00f, 20f).HandF(.20f, .98f, 20f)).Key(86, GaranMoves.Guard(), Ease.InOutQuad)
                .Travel(10, 17, .14f).Travel(28, 34, .12f).Travel(48, 55, .22f).Travel(66, 80, -.30f)
                .Strike(17, 21, FarHand, 4, HitLevel.Mid, StrikeVector.Mid, stun: 13)
                .Strike(34, 38, Near, 5, HitLevel.High, StrikeVector.Mid, .23f)
                .Finish(55, 60, Brow, 8, HitLevel.High, StrikeVector.Thrust, .18f)
                .Cue(4, GaranAbilities.ScarChargeCue).Fx(55, 55, FxKind.Dust), 2.8, 1.2f);

            Reg(new MoveDef(ThreshingKnee, "Threshing Floor", 74)
                .Key(8, Tall(Fists()).HandN(.56f, 1.24f, 20f).HandF(.54f, 1.20f, 20f), Ease.OutQuad).Key(16, Tall(Fists()).HandN(.58f, 1.24f, 20f).HandF(.56f, 1.20f, 20f)).Key(19, KneeUp(Fists(), 138f).Hip(.17f, .02f, 6f).HandN(.28f, .98f, 10f).HandF(.24f, .96f, 10f), Ease.OutQuad)
                .Key(21, KneeUp(Fists(), 144f).Hip(.17f, .02f, 6f).HandN(.26f, .96f, 10f).HandF(.22f, .94f, 10f)).Key(32, Tall(Fists()).HandN(.06f, 1.74f, 110f).HandF(.28f, 1.16f, 30f), Ease.InOutQuad).Key(38, Tall(Fists()).HandN(.05f, 1.75f, 110f).HandF(.28f, 1.16f, 30f))
                .Key(41, Bowed(Fists()).HandN(.50f, 1.18f, 100f).HandF(.10f, .98f, 20f), Ease.OutQuad)
                .Key(43, Bowed(Fists()).HandN(.52f, 1.08f, 100f).HandF(.08f, .96f, 20f)).Key(74, GaranMoves.Guard(), Ease.InOutQuad)
                .Travel(9, 17, .34f).Travel(32, 39, .10f).Travel(52, 68, -.32f)
                .Strike(17, 21, Knee, 5, HitLevel.Mid, StrikeVector.Upward, .17f)
                .Finish(39, 43, Near, 7, HitLevel.Overhead, StrikeVector.HighOverhead, .17f)
                .Cue(4, GaranAbilities.ScarChargeCue).Fx(26, 26, FxKind.Glint).Fx(39, 39, FxKind.Dust), 2.8);

            Pose Armed(Pose p, float x, float y, float blade) => Hold(p, x, y, blade);
            Pose Cut(float drop, float chest) => P().Hip(.10f, drop, -8f).Chest(chest).Head(12f).Feet(.42f, -.32f);      // the cut of his Hew
            Reg(new MoveDef(ButcherBlock, "Butcher's Block", 90)
                .Key(7, Armed(Coil(P()), -.14f, 1.02f, 160f), Ease.OutQuad).Key(16, Armed(Coil(P()), -.16f, 1.02f, 160f)).Key(19, Armed(Reach(P()), .72f, 1.05f, 196f), Ease.OutQuad)
                .Key(21, Armed(Reach(P()), .72f, 1.12f, 200f)).Key(30, Armed(Tall(P()), .06f, 1.60f, 164f), Ease.InOutQuad).Key(33, Armed(Tall(P()), .06f, 1.60f, 164f)).Key(36, Armed(Bowed(P()), .74f, .74f, 142f), Ease.OutQuad)
                .Key(38, Armed(Bowed(P()), .73f, .66f, 138f)).Key(48, Armed(Tall(P()), .02f, 1.52f, 128f), Ease.InOutQuad).Key(54, Armed(Tall(P()), .02f, 1.54f, 130f)).Key(57, Armed(Cut(-.16f, -20f), .28f, .88f, -3f), Ease.OutQuad)
                .Key(57, Armed(Cut(-.16f, -20f), .28f, .88f, -3f))
                .Key(59, Armed(Cut(-.24f, -28f), .25f, .95f, -36f), Ease.InCubic).Key(90, GaranMoves.Armed(), Ease.InOutQuad)
                .Travel(10, 17, .36f).Travel(28, 34, .08f).Travel(48, 55, .14f).Travel(68, 84, -.36f)
                .Armour(10, 21)
                .Strike(17, 21, Hilt, 5, HitLevel.High, StrikeVector.Upward, .15f)
                .Strike(34, 38, Hilt, 5, HitLevel.Mid, StrikeVector.HighOverhead, .15f)
                .Finish(55, 59, Blade, 8, HitLevel.Mid, StrikeVector.Mid, .11f).Segment(.05f, 1f)
                .Cue(4, GaranAbilities.ScarChargeCue).Gust(55, new Vector2(9f, -4f), .16f).Fx(55, 55, FxKind.Dust).Sword(), 2.8, 1.2f);

            Pose Rammed() => P().Hip(.02f, -.27f, -10f).Chest(-27f).Head(8f).Feet(.48f, -.34f);
            Reg(new MoveDef(HornRam, "Horn Ram", 50)
                .Key(7, Armed(Tall(P()), -.12f, .96f, 150f), Ease.OutQuad).Key(18, Armed(Tall(P()), -.14f, .96f, 150f)).Key(21, Armed(Rammed(), -.16f, .62f, 186f), Ease.OutQuad)
                .Key(24, Armed(Rammed(), -.16f, .60f, 188f)).Key(50, GaranMoves.Armed(), Ease.InOutQuad)
                .Travel(12, 19, .46f).Travel(32, 46, -.34f)
                .Armour(8, 24)
                .Finish(19, 24, Brow, 9, HitLevel.High, StrikeVector.Thrust, .18f)
                .Cue(4, GaranAbilities.ScarChargeCue).Fx(4, 4, FxKind.Glint).Fx(19, 19, FxKind.Dust), 2.8);

            StringsOfGaran();

            var t = SubBossTier.Garan;
            t.Chain(Grindstone, CollarTie, ThreshingKnee, GaranAbilities.TsuppariId);
            t.Chain(ThreshingKnee, TwinGates, Grindstone, GaranAbilities.GateLiftId);
            t.Chain(TwinGates, CollarTie, Pestle, GaranAbilities.HammerDropId);
            t.Chain(Pestle, TwinGates, GaranAbilities.IronReapId, GaranAbilities.GateLiftId);
            t.Chain(CollarTie, Pestle, GaranAbilities.GedanComboId);        // he stepped out of the hold
            t.Chain(HornToll, TwinGates, Pestle, GaranAbilities.GateLiftId);
            t.Chain(ButcherBlock, ReapAndRam, HornRam, GaranAbilities.QuakeId);
            t.Chain(HornRam, HiltStorm, ButcherBlock, GaranAbilities.TempestId);
            t.Chain(ReapAndRam, HornsAndGate, HiltStorm, GaranAbilities.WalkingFaultsId);
            t.Chain(HiltStorm, HornsAndGate, ReapAndRam, GaranAbilities.TempestId);
            t.Chain(HornsAndGate, ReapAndRam, ButcherBlock, GaranAbilities.QuakeId);
            t.Chain(TollGate, HiltStorm, HornRam, GaranAbilities.TempestId);
        }

        /// <summary>Hisame folds both fans: four taps as quick as rain, or right round under his guard and an elbow out of the turn.</summary>
        public static void RegisterHisame()
        {
            Pose T() => HisameMoves.T();
            Reg(new MoveDef(Patter, "Patter", 80)
                .Key(6, Coil(T()).HandN(-.12f, 1.02f).BladeN(16f).HandF(.24f, 1.20f).Blade(104f), Ease.OutQuad).Key(15, Coil(T()).HandN(-.14f, 1.02f).BladeN(16f).HandF(.24f, 1.20f).Blade(104f)).Key(18, Drive(T()).HandN(.65f, .95f).BladeN(0f).HandF(.12f, 1.08f).Blade(96f), Ease.OutQuad)
                .Key(19, Drive(T()).HandN(.67f, .96f).BladeN(2f).HandF(.12f, 1.08f).Blade(96f)).Key(25, Coil(T()).HandN(-.04f, 1.00f).BladeN(40f).HandF(.10f, .98f).Blade(16f), Ease.InOutQuad).Key(28, Coil(T()).HandN(-.04f, 1.00f).BladeN(40f).HandF(.10f, .98f).Blade(16f))
                .Key(31, Reach(T()).HandF(.75f, .90f).Blade(3f).HandN(-.12f, 1.00f).BladeN(42f), Ease.OutQuad)
                .Key(32, Reach(T()).HandF(.75f, .92f).Blade(5f).HandN(-.12f, 1.00f).BladeN(44f)).Key(38, Coil(T()).HandN(.10f, 1.20f).BladeN(130f).HandF(.18f, 1.10f).Blade(60f), Ease.InOutQuad).Key(41, Coil(T()).HandN(.10f, 1.20f).BladeN(130f).HandF(.18f, 1.10f).Blade(60f))
                .Key(44, Drive(T()).HandN(.42f, 1.08f, 120f).BladeN(150f).HandF(.02f, .98f).Blade(60f), Ease.OutQuad)
                .Key(45, Drive(T()).HandN(.44f, 1.08f, 120f).BladeN(156f).HandF(.02f, .98f).Blade(58f)).Key(54, Tall(T()).HandN(.14f, 1.58f).BladeN(112f).HandF(.10f, 1.60f).Blade(108f), Ease.InOutQuad).Key(58, Tall(T()).HandN(.14f, 1.58f).BladeN(112f).HandF(.10f, 1.60f).Blade(108f))
                .Key(61, Bowed(T()).Hip(.18f, -.24f, -14f).HandN(.80f, .84f).BladeN(-21f).HandF(.80f, .84f).Blade(-16f), Ease.OutQuad)
                .Key(62, Bowed(T()).Hip(.18f, -.24f, -14f).HandN(.80f, .76f).BladeN(-29f).HandF(.80f, .74f).Blade(-24f)).Key(80, HisameMoves.Rest(), Ease.InOutQuad)
                .Travel(9, 16, .26f).Travel(24, 29, .08f).Travel(37, 42, .10f).Travel(53, 59, .06f).Travel(65, 76, -.32f)
                .Strike(16, 19, NearFan, 2, HitLevel.Mid, StrikeVector.Thrust, .11f)
                .Strike(29, 32, FarFan, 2, HitLevel.High, StrikeVector.Mid, .15f)
                .Strike(42, 45, Near, 3, HitLevel.High, StrikeVector.Mid)
                .Finish(59, 62, BothFans, 5, HitLevel.Mid, StrikeVector.HighOverhead, .11f)
                .Sword(), 3.0, 1.2f);

            Reg(new MoveDef(EavesElbow, "Under the Eaves", 52)
                .Key(6, Coil(T()).HandN(.06f, 1.12f).BladeN(80f).HandF(.10f, 1.10f).Blade(84f), Ease.OutQuad).Key(18, Coil(T()).HandN(.02f, 1.14f).BladeN(100f).HandF(.08f, 1.10f).Blade(84f)).Key(21, Drive(T()).HandN(.42f, 1.10f, 120f).BladeN(140f).HandF(-.22f, .84f).Blade(206f), Ease.OutQuad)
                .Key(23, Drive(T()).HandN(.42f, 1.12f, 120f).BladeN(150f).HandF(-.24f, .84f).Blade(208f)).Key(52, HisameMoves.Rest(), Ease.InOutQuad)
                .Travel(10, 19, .30f).Travel(32, 46, -.26f)
                .Finish(19, 23, Near, 6, HitLevel.High, StrikeVector.Mid, .16f)
                .Fx(3, 3, FxKind.Glint).Fx(8, 8, FxKind.Dust).Sword(), 2.6, 1.4f);

            StringsOfHisame();

            var t = SubBossTier.Hisame;
            t.Chain(Patter, Eddy, GutterKnee, HisameAbilities.PartingFanId);
            t.Chain(EavesElbow, FlashFlood, Patter, GutterKnee);
            t.Chain(GutterKnee, EavesElbow, FlashFlood, HisameAbilities.RainLiftId);
            t.Chain(FlashFlood, Cloudburst, Eddy, HisameAbilities.PartingFanId);
            t.Chain(Eddy, GutterKnee, Patter, HisameAbilities.RainLiftId);
            t.Chain(Cloudburst, EavesElbow, Eddy, HisameAbilities.InazumaStepId);
            t.Chain(PassingShower, Eddy, FlashFlood, HisameAbilities.RainLiftId);
        }

        /// <summary>Shiden's drill for a Kage inside the point: butt, elbow, shaft; or a boot on his foot and an elbow over the top while it is pinned.</summary>
        public static void RegisterShiden()
        {
            Pose Ready() => ShidenMoves.Ready();
            Reg(new MoveDef(ShortDrill, "Short Drill", 78)
                .Key(7, Hold(Coil(P()), -.16f, .92f, 134f), Ease.OutQuad).Key(16, Hold(Coil(P()), -.18f, .92f, 134f)).Key(19, Hold(Reach(P()), .74f, .95f, 160f), Ease.OutQuad)
                .Key(21, Hold(Reach(P()), .76f, 1.01f, 164f)).Key(29, Away(Coil(P())).HandN(-.08f, 1.12f, 40f), Ease.InOutQuad).Key(32, Away(Coil(P())).HandN(-.08f, 1.12f, 40f)).Key(35, Away(Drive(P())).HandN(.48f, 1.02f, 120f), Ease.OutQuad)
                .Key(37, Away(Drive(P())).HandN(.49f, 1.02f, 120f)).Key(47, Hold(Tall(P()), .10f, 1.10f, 100f), Ease.InOutQuad).Key(52, Hold(Tall(P()), .09f, 1.11f, 100f)).Key(55, Hold(Reach(P()), .75f, .96f, 84f), Ease.OutQuad)
                .Key(57, Hold(Reach(P()), .76f, .96f, 82f)).Key(78, Ready(), Ease.InOutQuad)
                .Travel(10, 17, .30f).Travel(28, 33, .10f).Travel(46, 53, .16f).Travel(62, 74, -.32f)
                .Strike(17, 21, Hilt, 3, HitLevel.Mid, StrikeVector.Upward)
                .Strike(33, 37, Near, 3, HitLevel.High, StrikeVector.Mid)
                .Finish(53, 57, new[] { HitPoint.Hilt, HitPoint.Fist }, 5, HitLevel.Mid, StrikeVector.Thrust, .15f), 3.2);

            Reg(new MoveDef(Hobnail, "Hobnail", 58)
                .Key(7, Away(HeelUp(P())).HandN(.30f, 1.16f, 40f), Ease.OutQuad).Key(17, Away(HeelUp(P())).HandN(.30f, 1.17f, 40f)).Key(20, Away(HeelDown(P())).HandN(.24f, 1.12f, 40f), Ease.OutQuad)
                .Key(22, Away(HeelDown(P())).HandN(.22f, 1.10f, 40f)).Key(31, Away(Tall(P())).HandN(.10f, 1.72f, 110f), Ease.InOutQuad).Key(36, Away(Tall(P())).HandN(.10f, 1.73f, 110f)).Key(39, Away(Bowed(P())).HandN(.52f, .98f, 110f), Ease.OutQuad)
                .Key(41, Away(Bowed(P())).HandN(.52f, .90f, 110f)).Key(58, Ready(), Ease.InOutQuad)
                .Travel(10, 18, .22f).Travel(31, 37, .16f).Travel(45, 56, -.28f)
                .Strike(18, 22, Heel, 3, HitLevel.Low, StrikeVector.Low)
                .Finish(37, 40, Near, 5, HitLevel.Overhead, StrikeVector.HighOverhead, .16f)
                .Fx(4, 4, FxKind.Glint).Fx(18, 18, FxKind.Dust), 3.0);

            StringsOfShiden();

            var t = SubBossTier.Shiden;
            t.Chain(ShortDrill, BootDrill, Hobnail, ShidenAbilities.YieldingPointId);
            t.Chain(Hobnail, Breach, FerruleReap, ShidenAbilities.MakiOtoshiId);
            t.Chain(Breach, ShidenAbilities.MakiOtoshiId, FerruleReap, ShidenAbilities.GateSplitterId);
            t.Chain(FerruleReap, LastDrill, BootDrill, ShidenAbilities.MakiOtoshiId);
            t.Chain(BootDrill, ShidenAbilities.YieldingPointId, ShidenAbilities.StormFurrowId, ShidenAbilities.GateSplitterId, Breach);     // his boot has put him back on the point
            t.Chain(LastDrill, FerruleReap, ShidenAbilities.ForkedBoltId, ShidenAbilities.SojutsuSweepId);
            t.Chain(TurnedHaft, Breach, FerruleReap, ShidenAbilities.SojutsuSweepId);
        }
    }
}
