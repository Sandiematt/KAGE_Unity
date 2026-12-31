using UnityEngine;
using static Kage.BossAbility;
using static Kage.NagiMoves;

namespace Kage
{
    /// <summary>
    /// Nagi carries the bell whose tongue the Fortress tore out, and strikes it by hand. The move sheet, with every blow in metres, is docs/act3-sprite-moves/nagi.md. The two phases share no attack.
    /// <list type="bullet">
    /// <item><b>The Toll</b> (this file): Nagi waits at 2.4 to 4.5 m and lets the rings come to him (<see cref="NagiRings"/>). How high the bell hangs says which ring it is.</item>
    /// <item><b>The Hush</b> (NagiAbilities.Hush.cs): nothing is heard, and Nagi strikes at the last noise (<see cref="NagiHush"/>).</item>
    /// <item><b>The One Note</b> (NagiAbilities.OneNote.cs), once, for the last quarter.</item>
    /// </list>
    /// Close up: NagiInside.cs. Frames are the move's own: they play 1.06 times as fast in the first phase and 1.18 in the second (<see cref="ActThreeSubBossLadder.Nagi"/>).
    /// </summary>
    public static partial class NagiAbilities
    {
        // ---------------------------------------------------------------- ids. Clips, cues and sounds go by them.
        /// <summary>The normal moves (<see cref="NagiMoves"/>).</summary>
        public const string TheWeight = "nagi.weight", Threshold = "nagi.threshold", Swallows = "nagi.swallow", SlackWater = "nagi.slackWater", Undertow = "nagi.undertow", Updraught = "nagi.updraught";
        public const string TollLow = "nagi.tollLow", TollMid = "nagi.toll", TollHigh = "nagi.tollHigh", TwoTolls = "nagi.twoTolls", Nightfall = "nagi.nightfall", EveningBell = "nagi.eveningBell",
            Answer = "nagi.answer";
        /// <summary>Chest to chest (<see cref="NagiInside"/>), and the shove of each phase (<see cref="PushAway"/>).</summary>
        public const string ColdRim = "nagi.coldRim", ByTheEar = "nagi.byTheEar", MakeRoom = "nagi.makeRoom", TheTongue = "nagi.tongue", LowTide = "nagi.lowTide", BeStill = "nagi.beStill";
        public const string DeadCalm = "nagi.deadCalm", Plummet = "nagi.plummet", LongBreath = "nagi.longBreath", WhereYouStood = "nagi.whereYouStood", UnheardLow = "nagi.unheardLow",
            Unheard = "nagi.unheard", Listen = "nagi.listen", ListenUp = "nagi.listen.up",
            FoundId = "nagi.found", LostId = "nagi.lost";
        /// <summary>The phase change; the ultimate, drawn in five clips because its rings come in any order; and Nagi on the knees after it was sent back.</summary>
        public const string TheVow = "nagi.vow", OneNote = "nagi.oneNote", OneNoteLow = "nagi.oneNote.low", OneNoteMid = "nagi.oneNote.mid", OneNoteHigh = "nagi.oneNote.high", OneNoteLast = "nagi.oneNote.note",
            SilencedId = "nagi.silenced";

        /// <summary>The stance of the second phase (<see cref="PhaseDef.stance"/>).</summary>
        public const string Hush = "hush";

        /// <summary>What Nagi may do in "The Toll", and in "The Hush".</summary>
        public static readonly string[] TollKit = { TollLow, TollMid, TollHigh, TwoTolls, Nightfall, EveningBell, ColdRim, ByTheEar, MakeRoom };
        public static readonly string[] HushKit = { DeadCalm, Plummet, LongBreath, WhereYouStood, UnheardLow, Unheard, Listen, TheTongue, LowTide, BeStill };

        internal static readonly HitPoint[] Palm = { HitPoint.Fist }, BellInHand = { HitPoint.Blade, HitPoint.Hilt }, BothPalms = { HitPoint.Fist, HitPoint.FistF, HitPoint.Ring }, Heel = { HitPoint.FootN, HitPoint.ShinN },
            Shoulder = { HitPoint.Fist, HitPoint.Head, HitPoint.KneeN };

        static NagiTuning T => Tuning.Get<NagiTuning>();

        /// <summary>
        /// One of the arts: its beats, when Nagi may want it, and that it never arrives so soon after a ring that he has no answer left (<see cref="NagiRings.Fair"/>). <paramref name="first"/> is the frame its
        /// first blow or ring is there.
        /// </summary>
        static AbilityDef Art(MoveDef move, int release, int first, double cd, float near, float far, float chance, System.Func<Fighter, Fighter, bool> when = null)
        {
            var a = Reg(GonryuCues.Beats(move, release).id, move, cd, near, far, chance, when);
            a.mayStart = f => NagiRings.Fair(f, first);
            a.landsLater = move.hits.Count == 0;       // the ring strikes after the palm is home again
            return a;
        }

        /// <summary>One ring of the bell on a frame of the move.</summary>
        static MoveDef Tolls(this MoveDef m, int frame, NagiRings.Height at, int dmg, System.Func<float> speed, float ahead = NagiRings.Born, bool silent = false) =>
            m.Step(frame, f => NagiRings.Of(f)?.Send(at, dmg, speed(), ahead, silent: silent)).Mark(frame, silent ? NagiCues.PalmUnheard : NagiCues.PalmStrikes);

        // ================================================================ The Toll
        /// <summary>The bell at the shins, and Nagi bent down to it: a ring along the deck.</summary>
        static MoveDef Low() => new MoveDef(TollLow, "Low Toll", 78)
            .Hold(12, Hands(Bent(), 0.40f, 0.72f, -90f, -0.06f, 0.70f))
            .Hold(26, Hands(Bent(), 0.40f, 0.70f, -90f, -0.20f, 0.74f))
            .Hold(30, Hands(Bent(), 0.40f, 0.70f, -86f, 0.28f, 0.42f), Ease.OutExpo)
            .Hold(48, Hands(Bent(), 0.40f, 0.72f, -88f, 0.26f, 0.46f))
            .Home(78, Stilled())
            .Tolls(30, NagiRings.Height.Low, 6, () => T.lowSpeed)
            .Fx(8, 8, FxKind.Glint).Fx(30, 30, FxKind.Dust).Sword();

        /// <summary>The bell stays at the breast and the whole back turns away with the palm.</summary>
        static MoveDef Mid() => new MoveDef(TollMid, "Toll", 76)
            .Hold(12, Hands(Turned(), 0.38f, 1.28f, -90f, -0.20f, 1.06f))
            .Hold(26, Hands(Turned(), 0.38f, 1.28f, -90f, -0.36f, 1.08f))
            .Hold(30, Hands(Leaning(), 0.48f, 1.28f, -84f, 0.44f, 1.02f), Ease.OutExpo)
            .Hold(46, Hands(Leaning(), 0.46f, 1.28f, -88f, 0.42f, 1.02f))
            .Home(76, Stilled())
            .Tolls(30, NagiRings.Height.Mid, 6, () => T.midSpeed)
            .Fx(8, 8, FxKind.Glint).Sword();

        /// <summary>The bell before the brow, both sleeves falling open.</summary>
        static MoveDef High() => new MoveDef(TollHigh, "High Toll", 76)
            .Hold(12, Hands(Tall(), 0.40f, 1.60f, -90f, 0.04f, 1.40f))
            .Hold(26, Hands(Tall(), 0.40f, 1.64f, -90f, -0.14f, 1.46f))
            .Hold(30, Hands(Tall().Chest(-2f), 0.42f, 1.64f, -84f, 0.36f, 1.36f), Ease.OutExpo)
            .Hold(46, Hands(Tall().Chest(-2f), 0.42f, 1.62f, -88f, 0.34f, 1.36f))
            .Home(76, Stilled())
            .Tolls(30, NagiRings.Height.High, 6, () => T.highSpeed)
            .Fx(8, 8, FxKind.Glint).Sword();

        /// <summary>Low, and then the bell doesn't come to rest: it climbs to the brow.</summary>
        static MoveDef Both() => new MoveDef(TwoTolls, "Two Tolls", 122)
            .Hold(12, Hands(Bent(), 0.40f, 0.72f, -90f, -0.06f, 0.70f))
            .Hold(26, Hands(Bent(), 0.40f, 0.70f, -90f, -0.20f, 0.74f))
            .Hold(30, Hands(Bent(), 0.40f, 0.70f, -86f, 0.28f, 0.42f), Ease.OutExpo)
            .Hold(56, Hands(Tall(), 0.40f, 1.58f, -90f, 0.06f, 1.40f), Ease.InOutQuad)
            .Hold(70, Hands(Tall(), 0.40f, 1.64f, -90f, -0.14f, 1.46f))
            .Hold(74, Hands(Tall().Chest(-2f), 0.42f, 1.64f, -84f, 0.36f, 1.36f), Ease.OutExpo)
            .Hold(90, Hands(Tall().Chest(-2f), 0.42f, 1.62f, -88f, 0.34f, 1.36f))
            .Home(122, Stilled())
            .Tolls(30, NagiRings.Height.Low, 5, () => T.lowSpeed).Tolls(74, NagiRings.Height.High, 5, () => T.highSpeed)
            .Fx(8, 8, FxKind.Glint).Fx(30, 30, FxKind.Dust).Fx(56, 56, FxKind.Glint).Sword();

        /// <summary>The bell as high as both arms reach, held there, and down with its mouth on the deck. A small ring runs out from under it to both sides.</summary>
        static MoveDef Fall() => new MoveDef(Nightfall, "Nightfall", 92)
            .Hold(14, Hands(Tall(), 0.20f, 1.70f, 60f, 0.10f, 1.66f))
            .Hold(31, Hands(Tall().Chest(14f), 0.12f, 1.74f, 80f, 0.02f, 1.70f))
            .Swing(34, Leaning(), 0.56f, 1.28f, 1.46f, 1.60f, 0.52f, 1.22f, Ease.InCubic)
            .Swing(39, Kneeling(), 0.60f, 0.56f, 1.42f, 0.10f, 0.62f, 0.52f, Ease.Linear)
            .Swing(72, Kneeling(), 0.58f, 0.56f, 1.42f, 0.08f, 0.60f, 0.54f)
            .Home(92, Stilled())
            .Travel(20, 33, 0.16f).Travel(74, 88, -0.12f)
            .Armour(16, 36)
            .Hit(34, 39, BellInHand, 9, HitLevel.Overhead, new Vector2(2.4f, 1.2f), stun: 28, hitstop: 11, shake: 0.40f, knockdown: true, heavy: true, radius: 0.20f, postureMul: 1.7f)
            .Vector(StrikeVector.HighOverhead)
            .Step(40, f =>
            {
                NagiRings.Of(f)?.Send(NagiRings.Height.Low, 3, T.lowSpeed, 1.7f, 1, 1.6f);
                NagiRings.Of(f)?.Send(NagiRings.Height.Low, 3, T.lowSpeed, 1.1f, -1, 1.6f);
            })
            .Mark(40, NagiCues.BellOnStone)
            .Gust(34, new Vector2(3f, -12f), 0.22f).Fx(10, 10, FxKind.Glint).Fx(32, 40, FxKind.TrailBlade).Fx(39, 39, FxKind.Dust).Sword();

        /// <summary>
        /// Evening Bell, the signature: one turn with the bell at the full length of the cord, over a man who ducks. It comes home to the brow and is struck, sinks to the breast and is struck, sinks to the shins
        /// and is struck. Always in that order and at one speed, so what he jumps comes last.
        /// </summary>
        static MoveDef Evening() => new MoveDef(EveningBell, "Evening Bell", 190)
            .Hold(12, Hands(Upright(), 0.30f, 1.20f, -90f, 0.20f, 1.10f))
            .Swing(28, Turned(), 0.10f, 1.10f, -1.20f, 0.40f, 0.34f, 1.10f, Ease.InOutQuad)
            .Swing(41, Turned(), 0.00f, 1.20f, -2.40f, 1.00f, 0.38f, 1.12f)
            .Swing(44, Upright(), 0.52f, 1.22f, 2.40f, 1.58f, -0.20f, 1.14f, Ease.OutExpo)
            .Swing(48, Upright(), 0.54f, 1.22f, 2.89f, 1.58f, -0.28f, 1.14f, Ease.Linear)
            .Swing(52, Upright(), 0.48f, 1.22f, 2.80f, 1.58f, -0.30f, 1.14f, Ease.Linear)
            .Swing(66, Upright(), 0.10f, 1.30f, -1.40f, 1.40f, 0.20f, 1.16f, Ease.InOutQuad)
            .Hold(82, Hands(Tall(), 0.40f, 1.64f, -90f, -0.12f, 1.46f), Ease.InOutQuad)
            .Hold(92, Hands(Tall().Chest(-2f), 0.42f, 1.64f, -84f, 0.36f, 1.36f), Ease.OutExpo)
            .Hold(112, Hands(Turned(), 0.38f, 1.28f, -90f, -0.34f, 1.08f), Ease.InOutQuad)
            .Hold(120, Hands(Leaning(), 0.48f, 1.28f, -84f, 0.44f, 1.02f), Ease.OutExpo)
            .Hold(140, Hands(Bent(), 0.40f, 0.70f, -90f, -0.20f, 0.74f), Ease.InOutQuad)
            .Hold(148, Hands(Bent(), 0.40f, 0.70f, -86f, 0.28f, 0.42f), Ease.OutExpo)
            .Hold(170, Hands(Bent(), 0.40f, 0.72f, -88f, 0.26f, 0.46f))
            .Home(190, Stilled())
            .Armour(20, 52)
            .Hit(44, 52, Bell, 9, HitLevel.High, new Vector2(3.0f, 0.6f), stun: 30, hitstop: 11, shake: 0.36f, heavy: true, radius: 0.10f, postureMul: 1.6f)
            .Vector(StrikeVector.Mid).Segment(0.55f, 1f)
            .Tolls(92, NagiRings.Height.High, 5, () => T.bellSpeed).Tolls(120, NagiRings.Height.Mid, 5, () => T.bellSpeed).Tolls(148, NagiRings.Height.Low, 5, () => T.bellSpeed)
            .Mark(12, NagiCues.EveningOpens).Mark(66, NagiCues.EveningHome)
            .Gust(44, new Vector2(11f, 1f), 0.30f).Fx(14, 14, FxKind.Glint).Fx(42, 53, FxKind.TrailBlade).Fx(44, 44, FxKind.Dust).Fx(82, 82, FxKind.Glint).Sword();

        /// <summary>The frame of <see cref="TheAnswer"/> on which the palm meets the ring that came back.</summary>
        internal const int AnswerAt = 20;

        /// <summary>The ring he sent back is on its way, and the palm is lifted already. <see cref="NagiRings"/> starts it; Nagi never chooses it.</summary>
        public static readonly MoveDef TheAnswer = GonryuCues.Beats(new MoveDef(Answer, "The Answer", 48)
            .Hold(7, Hands(Turned(), 0.38f, 1.28f, -90f, -0.32f, 1.14f))
            .Hold(16, Hands(Turned(), 0.38f, 1.28f, -90f, -0.38f, 1.16f))
            .Hold(20, Hands(Leaning(), 0.48f, 1.28f, -84f, 0.50f, 1.10f), Ease.OutExpo)
            .Hold(30, Hands(Leaning(), 0.46f, 1.28f, -88f, 0.46f, 1.08f))
            .Home(48, Stilled())
            .Step(AnswerAt, f => NagiRings.Of(f)?.Meet()).Mark(AnswerAt, NagiCues.PalmStrikes)
            .Fx(3, 3, FxKind.Glint).Sword(), 16);

        // ================================================================ the kit
        /// <summary>Registers everything Nagi has beside the normal moves, and the strings of <see cref="ActThreeSubBossLadder.Nagi"/>: each phase only among its own.</summary>
        public static void Register()
        {
            NagiCues.Register();

            Toll(Art(Low(), 26, 30, 2.4, 1.9f, 6.5f, 0.6f), NagiRings.Height.Low);
            Toll(Art(Mid(), 26, 30, 2.4, 1.9f, 6.5f, 0.6f), NagiRings.Height.Mid);
            Toll(Art(High(), 26, 30, 2.4, 1.9f, 6.5f, 0.6f), NagiRings.Height.High);
            Toll(Art(Both(), 26, 30, 6.5, 3.0f, 6.5f, 0.45f), NagiRings.Height.Low);
            Art(Fall(), 31, 34, 7.0, 0.7f, 1.9f, 0.45f);
            Art(Evening(), 41, 44, 16, 1.5f, 4.2f, 0.45f).weight = 1.4f;

            RegisterHush();
            RegisterOneNote();
            NagiInside.Register();

            var rung = ActThreeSubBossLadder.Nagi;
            rung.Chain(EveningBell);            // nothing follows it: Nagi stands open
            rung.Chain(Nightfall);
            rung.Chain(TollLow, TollHigh, TollMid);
            rung.Chain(TollMid, TollLow, TwoTolls);
            rung.Chain(TollHigh, TollLow, TollMid);
            rung.Chain(MakeRoom, TollMid, TollLow, TollHigh);
            StringsOfHush(rung);
            NagiInside.Strings(rung);
        }

        static void Toll(AbilityDef a, NagiRings.Height at)
        {
            var fair = a.mayStart;
            a.mayStart = f => fair(f) && NagiRings.MayToll(f, at);
        }
    }
}
