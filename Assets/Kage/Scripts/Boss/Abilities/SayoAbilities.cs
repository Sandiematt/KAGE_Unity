using System.Collections.Generic;
using System.Linq;
using Kage.Rules;
using UnityEngine;
using static Kage.BossAbility;

namespace Kage
{
    /// <summary>
    /// Sayo's abilities (docs/act2-sprite-moves/sayo.md). Kodachijutsu: her pauses deceive, her sword doesn't. In "Quiet Hand" the cut lands
    /// <see cref="SayoMoves.Count"/> frames after the click of the guard; in "Second Hand" after the scabbard is tapped on the sword. What comes before the click can be
    /// any length, and what comes after it never is.
    /// <list type="bullet">
    /// <item><b>"Quiet Hand"</b>: Half Fang (<c>halfFang</c>), Slow Hand and the Overhead it turns into when it touches, Dash Cut, Pocket Cuts, Rising Cut, Mist Sweep, Hilt
    /// Check, and Kaeshi for a blow she has parried. Chest to chest: Grip Strike, Sheathed Lesson, Wrist Trap and Low Courtesy.</item>
    /// <item><b>"Second Hand"</b>: Whole Fang (<c>halfFang</c> again, now that she has a second hand to finish it with), Counter Stance and the Second Kaeshi in it, Quiet Pierce,
    /// Both Hands, Hook and Fall, Falling Moon, Moonrise, Scabbard Check, Under and Over, Turned Wrist, Long Knock and <b>Late Moon</b>, her ultimate.</item>
    /// </list>
    /// The two phases share no drawing: in the first the sword lives in its scabbard, in the second it never goes back but for Late Moon. Every move plays its own cue on its first frame,
    /// as it always has, and named ones on its beats (<see cref="Beats"/>). Vfx.Sayo.cs draws them all through <see cref="Vfx.SayoMoveCue"/>.
    /// </summary>
    public static class SayoAbilities
    {
        public const string Slow = "sayoSlowHand", Overhead = "sayo.overhead", Dash = "sayo.dashCut";
        public const string Pocket = "sayo.pocketCuts", Rising = "sayo.risingCut", Answer = "sayo.kaeshi";
        public const string MistSweep = "sayo.mistSweep", QuietPierce = "sayo.quietPierce";
        /// <summary>The two JS signature slots: Half Fang (her reduced Twin Fang) and Second Hand's Counter Stance.</summary>
        public const string Fang = "halfFang", Counter = "counterStance";
        /// <summary>Her shove (<see cref="PushAway"/>): the hilt of the kodachi, and in her second phase the end of the scabbard.</summary>
        public const string HiltCheck = "sayo.hiltCheck", ScabbardCheck = "sayo.scabbardCheck";
        /// <summary>Chest to chest in her first phase: the hilt, a silence, and the draw out of it. It is her own Grip Strike.</summary>
        public const string GripStrike = "sayo.gripStrike";
        /// <summary>Chest to chest, three more in each phase (<see cref="SayoInside"/>).</summary>
        public const string SheathedLesson = "sayo.sheathedLesson", WristTrap = "sayo.wristTrap", LowCourtesy = "sayo.lowCourtesy",
            UnderAndOver = "sayo.underAndOver", TurnedWrist = "sayo.turnedWrist", LongKnock = "sayo.longKnock";
        /// <summary>What her second hand adds.</summary>
        public const string BothHands = "sayo.bothHands", Hook = "sayo.hookAndFall", FallingMoon = "sayo.fallingMoon", Moonrise = "sayo.moonrise",
            SecondAnswer = "sayo.secondKaeshi", LateMoon = "sayo.lateMoon";
        /// <summary>The move <see cref="Fang"/> starts in her second phase, and the one that opens it.</summary>
        public const string WholeFang = "sayo.wholeFang", SecondHandDraw = "sayo.secondHand";

        /// <summary>What she may use while the sword lives in its scabbard, and once it is out for good.</summary>
        public static readonly string[] QuietHand = { Fang, Slow, Overhead, Dash, Pocket, Rising, Answer, MistSweep, HiltCheck, GripStrike, SheathedLesson, WristTrap, LowCourtesy };
        public static readonly string[] SecondHand = { Fang, Counter, QuietPierce, BothHands, Hook, FallingMoon, Moonrise, SecondAnswer, ScabbardCheck, LateMoon, UnderAndOver, TurnedWrist, LongKnock };
        /// <summary>Non-JS abilities of the first phase, and of the second.</summary>
        public static readonly string[] ExtraIds = QuietHand.Where(id => id != Fang).ToArray();
        public static readonly string[] PhaseTwoExtraIds = SecondHand.Where(id => id is not (Fang or Counter)).ToArray();
        /// <summary>All non-JS ability ids registered on Sayo's character definition.</summary>
        public static readonly string[] AllExtraIds = ExtraIds.Concat(PhaseTwoExtraIds).ToArray();

        // ---------------------------------------------------------------------------------------------- cues
        /// <summary>
        /// The beats a move of hers can have. The tell: <see cref="Click"/> or <see cref="Tap"/> (always <see cref="SayoMoves.Count"/> frames before a cut), <see cref="Danger"/> (no guard stops
        /// what comes), <see cref="Gather"/> (a body blow coils), <see cref="Dip"/> (the next blow of a string changes height), <see cref="Still"/> (everything stops). The release:
        /// <see cref="Draw"/>. The contact: <see cref="Cut"/> on the first live frame of every blow, <see cref="Grab"/>. The dissipation: <see cref="Home"/>.
        /// </summary>
        public const string Click = "click", Tap = "tap", Danger = "danger", Gather = "gather", Dip = "dip", Still = "still", Draw = "draw", Cut = "cut", Grab = "grab", Home = "home";
        /// <summary>Late Moon's lines: one hangs (the cue rides it and lasts until it falls), and it falls.</summary>
        public const string Line = "line", Fall = "fall";
        public static readonly string[] Beats = { Click, Tap, Danger, Gather, Dip, Still, Draw, Cut, Grab, Home, Line, Fall };

        /// <summary>Every move of hers that plays cues.</summary>
        static readonly string[] CueMoveIds =
        {
            Slow, Overhead, Dash, Pocket, Rising, Answer, Fang, Counter, "sayo.lowReturn", MistSweep, QuietPierce, HiltCheck,
            "sayo.firstDraw", GripStrike, "sayo.scabbardThrow", "sayo.secondCut", "sayo.buttStrike", BothHands, Hook, FallingMoon, Moonrise, SecondAnswer, ScabbardCheck, LateMoon,
            WholeFang, SecondHandDraw, SheathedLesson, WristTrap, LowCourtesy, UnderAndOver, TurnedWrist, LongKnock,
        };

        /// <summary>
        /// Late Moon's lines are marked with a plain strip at the height of the floor for as long as nothing better shows them. Vfx.Sayo.cs turns this off once it draws them itself: a line that
        /// hurts has to be seen.
        /// </summary>
        public static bool PlainLines = true;

        static string CueFor(string id) => "VFX_Kage_" + id.Replace(".", "_");
        /// <summary>The cue of a beat: "VFX_Kage_sayo_mistSweep_click". <see cref="Vfx.SayoMoveCue"/> is asked for it as "sayo.mistSweep:click".</summary>
        public static string CueFor(string id, string beat) => CueFor(id) + "_" + beat;

        /// <summary>Steel on the mouth of the scabbard, wood on the spine of the sword, and the warning every boss has for what no guard stops.</summary>
        static string SoundOf(string beat) => beat switch
        {
            Click => "boss_sayo_tell_click", Tap => "boss_sayo_tell_tap", Danger => "tell_danger",
            Draw => "boss_sayo_draw", Home => "boss_sayo_home",
            _ => null,
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void RegisterCues()
        {
            foreach (var id in CueMoveIds)
            {
                RegisterCue(CueFor(id), id, null);
                foreach (var beat in Beats) RegisterCue(CueFor(id, beat), id + ":" + beat, SoundOf(beat));
            }
            EffectCues.Register(CueFor(LateMoon, Line), "boss_sayo_line", (Vector2 pos, in CueArgs args) =>
            {
                Vfx.I?.SayoMoveCue(LateMoon + ":" + Line, pos, args);
                if (PlainLines) Hazard.PlayTelegraph(pos, Pale(args));
            });
            EffectCues.Register(CueFor(LateMoon, Fall), "boss_sayo_fall", (Vector2 pos, in CueArgs args) =>
            {
                Vfx.I?.SayoMoveCue(LateMoon + ":" + Fall, pos, args);
                if (PlainLines) Hazard.PlayStrike(pos, Pale(args));
            });
        }

        static void RegisterCue(string cue, string name, string sound)
        {
            CuePlayer play = (Vector2 pos, in CueArgs args) => Vfx.I?.SayoMoveCue(name, pos, args);
            if (sound == null) EffectCues.Register(cue, play);
            else EffectCues.Register(cue, sound, play);
        }

        static CueArgs Pale(CueArgs args) { args.tint = SayoPalette.Silver; return args; }

        // ---------------------------------------------------------------------------------------------- how a move is written
        /// <summary>A move with its own cue on its first frame.</summary>
        internal static MoveDef New(string id, string name, int total) => new MoveDef(id, name, total).Cue(0, CueFor(id), sound: false);
        internal static MoveDef Beat(this MoveDef m, int frame, string beat) => beat is Draw or Home
            ? m.Accent(frame, CueFor(m.id, beat))
            : m.Cue(frame, CueFor(m.id, beat), sound: SoundOf(beat) != null);
        /// <summary>The guard clicks open: <see cref="SayoMoves.Count"/> frames to the cut. The blade is out two frames before it lands.</summary>
        internal static MoveDef Clicks(this MoveDef m, int frame) => m.Beat(frame, Click).Beat(frame + SayoMoves.Count - 2, Draw);
        /// <summary>The scabbard is tapped on the spine of the sword: the same count.</summary>
        internal static MoveDef Taps(this MoveDef m, int frame) => m.Beat(frame, Tap).Beat(frame + SayoMoves.Count - 2, Draw);
        /// <summary>The last blow is the scabbard's: lacquered wood. It is no sword to the sounds, and it doesn't bite through a guard.</summary>
        internal static MoveDef Wood(this MoveDef m) { m.hits[m.hits.Count - 1].sword = false; return m; }

        // ---------------------------------------------------------------------------------------------- the moves
        /// <summary>What <see cref="SayoMoves.Select"/> plays by a button as well.</summary>
        public static MoveDef FangMove, SlowMove, OverheadMove, DashMove, PocketMove, RisingMove, AnswerMove, SweepMove, HiltCheckMove;
        public static MoveDef WholeFangMove, CounterMove, SecondAnswerMove, PierceMove, BothHandsMove, HookMove, FallingMoonMove, MoonriseMove, ScabbardCheckMove, LateMoonMove;

        static bool _registered;

        public static void Register()
        {
            RegisterCues();
            if (_registered) return;
            _registered = true;
            RegisterQuietHand();
            RegisterSecondHand();
            SayoInside.RegisterQuietHand();
            SayoInside.RegisterSecondHand();
            Strings();
        }

        static Pose P() => new Pose();
        static Pose Quiet() => SayoMoves.Quiet();
        static Pose Coil() => SayoMoves.Coil();
        static Pose Drawn(float x, float y, float blade, float lean = -16f, float drop = -0.17f, float hip = 0.09f) => SayoMoves.Drawn(x, y, blade, lean, drop, hip);
        static Pose Second() => SayoMoves.Second();
        static Pose Tapped() => SayoMoves.Tapped();
        static Pose Into(float lean = -16f, float drop = -0.17f, float hip = 0.10f) => SayoMoves.Into(lean, drop, hip);

        /// <summary>The sword over her head in both hands, the scabbard back in her sash: what the red warns of.</summary>
        static Pose High() => P().Hip(-0.05f, -0.07f, 6f).Chest(13f).Head(-8f).Feet(0.30f, -0.30f).HandF(0.02f, 1.66f).Blade(122f).Grip();
        /// <summary>The right hand open over the grip, not touching it: Slow Hand waits like this.</summary>
        static Pose Hovering() => P().Hip(-0.06f, -0.16f, 4f).Chest(-8f).Head(5f).Feet(0.30f, -0.33f).HandF(0.27f, 0.86f).Blade(-148f).HandN(0.08f, 0.78f);

        // ============================================================================================== Quiet Hand
        static void RegisterQuietHand()
        {
            // Raised out of the end of Slow Hand, or drawn straight up at a held guard. Nothing but a parry or a step stops it.
            OverheadMove = New(Overhead, "Overhead", 60)
                .Key(9, High(), Ease.OutQuad).Key(22, High())
                .Key(24, Drawn(0.58f, 0.90f, 3f, -20f, -0.19f, 0.10f).Grip(), Ease.InCubic).Key(25, Drawn(0.58f, 0.90f, 3f, -20f, -0.19f, 0.10f).Grip())
                .Key(28, Drawn(0.48f, 0.69f, -27f, -30f, -0.27f, 0.12f).Grip(), Ease.OutQuad).Key(38, Drawn(0.40f, 0.66f, -32f, -28f, -0.27f, 0.12f).Grip())
                .Key(49, SayoMoves.Homing(), Ease.InOutQuad).Key(60, Quiet(), Ease.InOutQuad)
                .Travel(16, 24, .30f).Travel(42, 56, -.24f)
                .Hit(24, 28, SayoMoves.Blade, 12, HitLevel.Overhead, new Vector2(1.8f, 0f), stun: 24, hitstop: 9, shake: 0.26f, heavy: true, radius: 0.12f).Vector(StrikeVector.HighOverhead).Unguardable()
                .Fx(6, 6, FxKind.Glint).Fx(26, 26, FxKind.Dust).Gust(24, new Vector2(4f, -8f), 0.18f)
                .Beat(6, Danger).Beat(22, Draw).Beat(24, Cut).Beat(54, Home).Sword();
            Reg(Overhead, OverheadMove, 5.0, 0f, 1.6f, 0.4f).when = (_, target) => target.IsGuarding;

            // The pause she is named for. The hand stays open over the grip: no cut can come from there. Then it closes, and the click.
            SlowMove = New(Slow, "Slow Hand", 72)
                .Key(6, Hovering(), Ease.OutQuad).Key(22, Hovering()).Key(26, Coil(), Ease.OutQuad).Key(40, Coil())
                .Key(42, Drawn(0.56f, 0.99f, -3f, -18f), Ease.OutExpo).Key(43, Drawn(0.56f, 1.00f, 0f, -18f)).Key(45, Drawn(0.58f, 1.01f, 3f, -21f), Ease.Linear).Key(52, SayoMoves.Spent(), Ease.OutQuad)
                .Key(62, SayoMoves.Homing(), Ease.InOutQuad).Key(72, Quiet(), Ease.InOutQuad)
                .Travel(35, 42, .34f).Travel(54, 68, -.28f)
                .Hit(42, 45, SayoMoves.Blade, 8, HitLevel.Mid, new Vector2(0.8f, 0f), stun: 16, hitstop: 7, shake: 0.14f, radius: 0.13f).Vector(StrikeVector.Mid)
                .Beat(6, Still).Clicks(24).Beat(42, Cut).Beat(66, Home).Sword();
            SlowMove.onContact = OverheadMove;
            Reg(Slow, SlowMove, 5.0, 0.34f, 1.7f, 0.5f);

            // Two cuts out of one draw: up from the low scabbard through his middle, and back down at his head.
            var fang = JsTables.BossAbility(Fang);
            const int first = 35, second = first + SayoMoves.Count;
            FangMove = New(Fang, "Half Fang", second + 31)
                .Key(7, SayoMoves.Sunk(), Ease.OutQuad).Key(first - 2, SayoMoves.Sunk())
                .Key(first, Drawn(0.59f, 0.70f, -21f, -22f, -0.22f), Ease.OutExpo).Key(first + 1, Drawn(0.59f, 1.21f, 17f, -22f, -0.22f)).Key(first + 3, Drawn(0.54f, 1.31f, 40f, -12f, -0.15f), Ease.InCubic)
                .Key(first + 9, Drawn(0.12f, 1.52f, 108f, 6f, -0.10f, 0.02f), Ease.OutQuad).Key(second - 3, Drawn(0.10f, 1.54f, 112f, 7f, -0.10f, 0.01f))
                .Key(second, Drawn(0.61f, 1.22f, 10f, -20f, -0.18f), Ease.InCubic).Key(second + 1, Drawn(0.61f, 1.22f, 10f, -20f, -0.18f)).Key(second + 3, Drawn(0.57f, 0.90f, -19f, -24f, -0.21f), Ease.OutQuad)
                .Key(second + 11, SayoMoves.Spent(), Ease.OutQuad).Key(second + 21, SayoMoves.Homing(), Ease.InOutQuad).Key(second + 31, Quiet(), Ease.InOutQuad)
                .Travel(first - 8, first, .95f).Travel(second - 6, second, .22f).Travel(second + 14, second + 27, -.20f)
                .Hit(first, first + 3, SayoMoves.Blade, Dmg(fang.DmgRange[0]), HitLevel.Mid, new Vector2(0.45f, 0f), stun: 17, radius: 0.14f).Vector(StrikeVector.Upward)
                .Hit(second, second + 3, SayoMoves.Blade, Dmg(fang.DmgRange[1]), HitLevel.High, new Vector2(1.6f, 0f), stun: 20, hitstop: 7, shake: 0.16f, radius: 0.14f).Vector(StrikeVector.HighOverhead)
                .Clicks(first - SayoMoves.Count).Beat(first, Cut).Beat(first + 6, Dip).Beat(second, Cut).Beat(second + 26, Home)
                .Fx(first - 8, first - 8, FxKind.Dust).Sword();
            FangMove.variantFor = f => SayoMoves.InSecond(f) ? WholeFangMove : null;
            AbilityCatalog.Register(Def(Fang, FangMove));

            // The feet go first and the sword follows: by the click she is already on her way.
            DashMove = New(Dash, "Dash Cut", 58)
                .Key(6, Coil(), Ease.OutQuad).Key(12, Coil())
                .Key(18, P().Hip(0.02f, -0.26f, -8f).Chest(-24f).Head(15f).Feet(0.46f, -0.44f).HandF(0.16f, 0.72f).Blade(-154f).HandN(0.05f, 0.72f), Ease.OutQuad).Key(24, P().Hip(0.02f, -0.26f, -8f).Chest(-24f).Head(15f).Feet(0.42f, -0.46f).HandF(0.16f, 0.72f).Blade(-154f).HandN(0.05f, 0.72f))
                .Key(26, Drawn(0.59f, 0.88f, -10f, -22f, -0.22f), Ease.OutExpo).Key(27, Drawn(0.59f, 0.92f, -1f, -22f, -0.22f)).Key(29, Drawn(0.61f, 0.97f, 4f, -24f, -0.22f), Ease.InCubic).Key(37, SayoMoves.Spent(), Ease.OutQuad)
                .Key(48, SayoMoves.Homing(), Ease.InOutQuad).Key(58, Quiet(), Ease.InOutQuad)
                .Travel(13, 26, 1.40f)
                .Hit(26, 29, SayoMoves.Blade, 9, HitLevel.Mid, new Vector2(1.4f, 0f), stun: 20, hitstop: 7, shake: 0.14f, radius: 0.13f).Vector(StrikeVector.Mid)
                .Clicks(8).Beat(26, Cut).Beat(53, Home)
                .Fx(13, 13, FxKind.Dust).Fx(16, 25, FxKind.AfterImage).Sword();
            Reg(Dash, DashMove, 4.8, 1.7f, 2.9f, 0.45f);

            // Against a jump: straight up out of the scabbard, over her own head.
            RisingMove = New(Rising, "Rising Cut", 56)
                .Key(4, SayoMoves.Sunk(), Ease.OutQuad).Key(18, SayoMoves.Sunk())
                .Key(20, Drawn(0.57f, 1.23f, 41f, -8f, -0.14f), Ease.OutExpo).Key(21, Drawn(0.57f, 1.23f, 41f, -8f, -0.14f)).Key(25, Drawn(0.13f, 2.30f, 86f, 4f, -0.06f), Ease.Linear).Key(33, Drawn(0.22f, 1.56f, 80f, 6f, -0.06f), Ease.OutQuad)
                .Key(45, SayoMoves.Homing(), Ease.InOutQuad).Key(56, Quiet(), Ease.InOutQuad)
                .Travel(14, 20, .22f).Travel(38, 52, -.22f)
                .Hit(20, 25, SayoMoves.Blade, 8, HitLevel.High, new Vector2(1.3f, 4.2f), stun: 22, hitstop: 7, shake: 0.18f, launch: true, radius: 0.14f).Vector(StrikeVector.Upward)
                .Clicks(2).Beat(20, Cut).Beat(50, Home).Sword();
            Reg(Rising, RisingMove, 3.5, 0f, 1.7f, 0.6f).when = (_, target) => !target.Grounded;

            // Chest to chest: the hilt under his chin, the shortest draw she has across his belly, and if he has let go of his guard by then, his shins.
            PocketMove = New(Pocket, "Pocket Cuts", 68)
                .Key(6, SayoMoves.Rammed(0.02f, 0.86f, 8f, -0.24f), Ease.OutQuad).Key(17, SayoMoves.Rammed(0.00f, 0.84f, 9f, -0.26f))
                .Key(19, P().Hip(0.10f, -0.13f, -4f).Chest(-10f).Head(6f).Feet(0.42f, -0.30f).HandF(0.47f, 1.09f).Blade(-134f).HandN(0.20f, 0.96f), Ease.OutExpo).Key(20, P().Hip(0.10f, -0.13f, -4f).Chest(-10f).Head(6f).Feet(0.42f, -0.30f).HandF(0.49f, 1.12f).Blade(-130f).HandN(0.22f, 0.98f))
                .Key(22, P().Hip(0.10f, -0.10f, -4f).Chest(-8f).Head(5f).Feet(0.42f, -0.30f).HandF(0.53f, 1.21f).Blade(-124f).HandN(0.26f, 1.04f), Ease.InCubic)
                .Key(29, Coil(), Ease.InOutQuad).Key(35, Coil())
                .Key(37, Drawn(0.27f, 0.89f, -15f, -14f, -0.19f, 0.04f), Ease.OutExpo).Key(38, Drawn(0.27f, 0.89f, -15f, -14f, -0.19f, 0.04f)).Key(40, Drawn(0.45f, 1.07f, 22f, -16f, -0.19f, 0.06f), Ease.Linear).Key(47, SayoMoves.Spent(), Ease.OutQuad)
                .Key(58, SayoMoves.Homing(), Ease.InOutQuad).Key(68, Quiet(), Ease.InOutQuad)
                .Travel(10, 18, .28f).Travel(30, 36, .10f).Travel(50, 64, -.24f)
                .Hit(19, 22, SayoMoves.Hilt, 4, HitLevel.High, new Vector2(0.4f, 0f), stun: 18, hitstop: 5, shake: 0.09f, radius: 0.15f).Vector(StrikeVector.Upward)
                .Hit(37, 40, SayoMoves.Blade, 6, HitLevel.Mid, new Vector2(0.9f, 0f), stun: 17, hitstop: 6, shake: 0.12f, radius: 0.13f).Vector(StrikeVector.Mid)
                .Beat(4, Gather).Beat(19, Cut).Clicks(19).Beat(37, Cut).Beat(63, Home).Sword()
                .Step(43, f => { if (f.opponent != null && !f.opponent.GuardHeld) f.StartMove(SayoMoves.LowReturn); });
            Inside(Pocket, PocketMove, 4.6, 1.2f);
            // The hilt, then nothing, then the click: the draw comes out of the end of it (its button plays the blow alone).
            Inside(GripStrike, SayoMoves.GripStrike, 6.0, 0.8f).followUp = _ => SayoMoves.FirstDraw;

            // Low draw out of a crouch, stepping under a standing guard. It floors him.
            SweepMove = New(MistSweep, "Mist Sweep", 56)
                .Key(4, SayoMoves.Sunk(), Ease.OutQuad).Key(20, SayoMoves.Sunk())
                .Key(22, Drawn(0.41f, 0.48f, -10f, -30f, -0.36f, 0.08f), Ease.OutExpo).Key(23, Drawn(0.41f, 0.48f, -10f, -30f, -0.36f, 0.08f)).Key(26, Drawn(0.49f, 0.50f, 4f, -32f, -0.37f, 0.12f), Ease.InCubic).Key(34, Drawn(0.42f, 0.46f, -14f, -28f, -0.34f, 0.10f), Ease.OutQuad)
                .Key(46, SayoMoves.Homing(), Ease.InOutQuad).Key(56, Quiet(), Ease.InOutQuad)
                .Travel(13, 22, .85f).Travel(38, 52, -.18f)
                .Hit(22, 26, SayoMoves.Blade, 8, HitLevel.Low, new Vector2(1.4f, 0.6f), stun: 18, hitstop: 6, shake: 0.14f, knockdown: true, radius: 0.14f).Vector(StrikeVector.Low)
                .Clicks(4).Beat(22, Cut).Beat(51, Home).Fx(13, 13, FxKind.Dust).Sword();
            Reg(MistSweep, SweepMove, 3.8, 0.4f, 2.0f, 0.5f);

            // The shove. No steel, no click: the glint every shove has.
            HiltCheckMove = PushAway.Blow(New(HiltCheck, "Hilt Check", 52)
                .Key(6, SayoMoves.Rammed(-0.05f, 0.94f, 10f, -0.22f), Ease.OutQuad).Key(18, SayoMoves.Rammed(-0.07f, 0.94f, 11f, -0.23f))
                .Key(20, SayoMoves.Rammed(0.40f, 1.00f, -18f, -0.18f).HandF(0.60f, 0.96f), Ease.OutExpo).Key(21, SayoMoves.Rammed(0.44f, 1.00f, -20f, -0.18f).HandF(0.64f, 0.96f)).Key(24, SayoMoves.Rammed(0.58f, 0.99f, -26f, -0.19f).HandF(0.67f, 0.98f), Ease.OutQuad).Key(30, SayoMoves.Rammed(0.54f, 0.98f, -20f, -0.18f))
                .Key(52, Quiet(), Ease.InOutQuad)
                .Travel(13, 20, .35f).Travel(33, 47, -.25f)
                .Beat(3, Gather).Beat(20, Cut).Beat(46, Home), 20, 24, SayoMoves.Hilt, 6);
            PushAway.Reg(HiltCheck, HiltCheckMove, 1.25f);

            // What a parry of hers is worth.
            AnswerMove = New(Answer, "Kaeshi", 54)
                .Key(4, Coil(), Ease.OutQuad).Key(18, Coil())
                .Key(20, Drawn(0.58f, 0.99f, 0f, -18f), Ease.OutExpo).Key(21, Drawn(0.58f, 0.99f, 0f, -18f)).Key(23, Drawn(0.58f, 1.06f, 9f, -20f), Ease.OutQuad).Key(33, Drawn(0.46f, 1.05f, 8f, -18f))
                .Key(44, SayoMoves.Homing(), Ease.InOutQuad).Key(54, Quiet(), Ease.InOutQuad)
                .Travel(13, 20, .45f).Travel(36, 50, -.28f)
                .Hit(20, 23, SayoMoves.Blade, 10, HitLevel.Mid, new Vector2(1.6f, 0f), stun: 22, hitstop: 9, shake: 0.2f, radius: 0.13f).Vector(StrikeVector.Mid).Crit()
                .Clicks(2).Beat(20, Cut).Beat(49, Home).Sword();
            Reg(Answer, AnswerMove, 0, 0f, 1.6f, 0f).when = (_, _) => false;       // only out of a parry (SayoStyle.AfterParry)
        }

        /// <summary>He is on his way to her.</summary>
        static bool Comes(Fighter target) => target.opponent != null && target.state is FState.Walk or FState.Run or FState.Dash &&
            target.LogicVelocity.x * (target.opponent.Pos.x - target.Pos.x) > 0f;

        /// <summary>A close-range attack (CloseQuarters.cs): the AI asks for it before anything else when Kage stands against her.</summary>
        static AbilityDef Inside(string id, MoveDef move, double cooldown, float weight = 1f)
        {
            var a = Reg(id, move, cooldown, 0f, CloseQuarters.Far, 1f);
            a.inside = true;
            a.weight = weight;
            return a;
        }

        // ============================================================================================== Second Hand
        static void RegisterSecondHand()
        {
            SecondAnswerMove = New(SecondAnswer, "Second Kaeshi", 56)
                .Key(4, P().Hip(-0.02f, -0.15f, 4f).Chest(4f).Head(-2f).Feet(0.34f, -0.34f).HandF(0.00f, 1.54f).Blade(118f).HandN(0.32f, 1.26f).BladeN(96f), Ease.OutQuad).Key(18, P().Hip(-0.03f, -0.16f, 5f).Chest(6f).Head(-3f).Feet(0.34f, -0.34f).HandF(-0.02f, 1.55f).Blade(121f).HandN(0.32f, 1.27f).BladeN(98f))
                .Key(20, Into(-18f).HandF(0.60f, 1.22f).Blade(23f).HandN(-0.08f, 1.10f).BladeN(78f), Ease.OutExpo).Key(21, Into(-18f).HandF(0.58f, 0.89f).Blade(2f).HandN(-0.08f, 1.10f).BladeN(78f)).Key(23, Into(-24f, -0.22f, 0.12f).HandF(0.56f, 0.83f).Blade(-17f).HandN(-0.12f, 1.06f).BladeN(80f), Ease.Linear).Key(34, Into(-22f, -0.22f, 0.12f).HandF(0.42f, 0.76f).Blade(-28f).HandN(-0.12f, 1.06f).BladeN(80f))
                .Key(56, Second(), Ease.InOutQuad)
                .Travel(13, 20, .40f).Travel(38, 52, -.28f)
                .Hit(20, 23, SayoMoves.Blade, 11, HitLevel.Mid, new Vector2(1.8f, 0f), stun: 22, hitstop: 10, shake: 0.24f, radius: 0.13f).Vector(StrikeVector.HighOverhead).Crit()
                .Taps(2).Beat(20, Cut).Beat(49, Home).Sword();
            Reg(SecondAnswer, SecondAnswerMove, 0, 0f, 1.6f, 0f).when = (_, _) => false;

            // The scabbard held out for him to strike at. It turns one blow from the front aside, and the sword answers. Wait, and she is open for the rest of it.
            Pose Offered(float x) => P().Hip(-0.05f, -0.17f, 5f).Chest(6f).Head(-3f).Feet(0.36f, -0.36f).HandF(-0.10f, 1.50f).Blade(150f).HandN(x, 1.10f).BladeN(84f);
            CounterMove = New(Counter, "Counter Stance", 68)
                .Key(8, Offered(0.38f), Ease.OutQuad).Key(42, Offered(0.40f)).Key(54, P().Hip(-0.02f, -0.16f, 2f).Chest(-6f).Head(5f).Feet(0.34f, -0.32f).HandF(0.10f, 1.02f).Blade(40f).HandN(0.24f, 0.90f).BladeN(20f), Ease.InOutQuad).Key(68, Second(), Ease.InOutQuad)
                .Beat(2, Gather).Beat(10, Still).Beat(42, Home).Sword();
            CounterMove.counterFrom = 10;
            CounterMove.counterTo = 42;
            CounterMove.counterFrontOnly = true;
            CounterMove.counterAnswer = SecondAnswerMove;
            var stance = Def(Counter, CounterMove);
            stance.when = (_, target) => target.InAttackMove || Comes(target);       // held out at somebody who does nothing it is only a pose
            AbilityCatalog.Register(stance);

            // From out of his reach to the far side of his guard. A guard stops it and pays for it.
            PierceMove = New(QuietPierce, "Quiet Pierce", 66)
                .Key(6, P().Hip(-0.12f, -0.21f, 8f).Chest(4f).Head(-2f).Feet(0.32f, -0.42f).HandF(-0.18f, 1.02f).Blade(4f).HandN(0.30f, 1.06f).BladeN(4f), Ease.OutQuad).Key(24, P().Hip(-0.14f, -0.23f, 9f).Chest(6f).Head(-3f).Feet(0.32f, -0.42f).HandF(-0.21f, 1.02f).Blade(4f).HandN(0.28f, 1.06f).BladeN(4f))
                .Key(26, Into(-22f, -0.21f, 0.14f).HandF(0.61f, 0.96f).Blade(-6f).HandN(-0.16f, 0.96f).BladeN(160f), Ease.OutExpo).Key(28, Into(-22f, -0.21f, 0.14f).HandF(0.63f, 0.96f).Blade(-5f).HandN(-0.16f, 0.96f).BladeN(160f)).Key(31, Into(-26f, -0.22f, 0.17f).HandF(0.65f, 0.94f).Blade(-6f).HandN(-0.18f, 0.96f).BladeN(164f), Ease.Linear).Key(39, Into(-24f, -0.21f, 0.15f).HandF(0.52f, 0.95f).Blade(-4f).HandN(-0.14f, 0.96f).BladeN(160f))
                .Key(66, Second(), Ease.InOutQuad)
                .Travel(17, 27, 1.35f).Travel(46, 60, -.20f)
                .Hit(26, 31, SayoMoves.Blade, 11, HitLevel.Mid, new Vector2(3.0f, 0.5f), stun: 20, hitstop: 8, shake: 0.2f, heavy: true, radius: 0.14f, postureMul: 1.8f).Vector(StrikeVector.Thrust)
                .Taps(8).Beat(26, Cut).Beat(58, Home).Fx(17, 17, FxKind.Dust).Gust(26, new Vector2(8f, 0f), 0.16f).Sword();
            Reg(QuietPierce, PierceMove, 4.2, 1.3f, 3.0f, 0.6f);

            // Chest to chest: the end of the scabbard in his ribs, the pommel at his jaw, and both hands crossing on the way out.
            BothHandsMove = New(BothHands, "Both Hands", 82)
                .Key(5, SayoMoves.Butted(-0.12f, 0.94f, 8f, -0.20f), Ease.OutQuad).Key(18, SayoMoves.Butted(-0.14f, 0.94f, 9f, -0.21f))
                .Key(20, SayoMoves.Butted(0.12f, 0.92f, -15f, -0.18f).HandN(0.38f, 0.96f).BladeN(8f), Ease.OutExpo).Key(21, SayoMoves.Butted(0.14f, 0.92f, -15f, -0.18f).HandN(0.39f, 0.96f).BladeN(7f)).Key(23, SayoMoves.Butted(0.24f, 0.92f, -18f, -0.18f).HandN(0.42f, 0.95f).BladeN(7f), Ease.OutQuad)
                .Key(30, P().Hip(-0.04f, -0.15f, 5f).Chest(8f).Head(-4f).Feet(0.40f, -0.30f).HandF(-0.12f, 1.28f).Blade(168f).HandN(0.20f, 0.98f).BladeN(50f), Ease.InOutQuad).Key(36, P().Hip(-0.05f, -0.15f, 6f).Chest(9f).Head(-5f).Feet(0.40f, -0.30f).HandF(-0.14f, 1.28f).Blade(168f).HandN(0.20f, 0.98f).BladeN(50f))
                .Key(38, Into(-14f, -0.14f, 0.09f).HandF(0.59f, 1.18f).Blade(166f).HandN(-0.02f, 0.96f).BladeN(56f), Ease.OutExpo).Key(39, Into(-14f, -0.14f, 0.09f).HandF(0.59f, 1.18f).Blade(166f).HandN(-0.02f, 0.96f).BladeN(56f)).Key(41, Into(-18f, -0.14f, 0.12f).HandF(0.65f, 1.19f).Blade(170f).HandN(-0.06f, 0.96f).BladeN(56f), Ease.OutQuad)
                .Key(49, P().Hip(-0.03f, -0.19f, 4f).Chest(4f).Head(-2f).Feet(0.42f, -0.32f).HandF(-0.06f, 1.20f).Blade(136f).HandN(-0.02f, 0.92f).BladeN(210f), Ease.InOutQuad).Key(54, P().Hip(-0.04f, -0.20f, 5f).Chest(5f).Head(-3f).Feet(0.42f, -0.32f).HandF(-0.08f, 1.20f).Blade(138f).HandN(-0.04f, 0.92f).BladeN(212f))
                .Key(56, Into(-18f, -0.20f, 0.08f).HandF(0.51f, 0.95f).Blade(-9f).HandN(0.26f, 0.88f).BladeN(18f), Ease.OutExpo).Key(57, Into(-18f, -0.20f, 0.08f).HandF(0.51f, 0.95f).Blade(-9f).HandN(0.26f, 0.88f).BladeN(18f)).Key(60, Into(-22f, -0.22f, 0.10f).HandF(0.37f, 0.77f).Blade(-28f).HandN(0.34f, 1.10f).BladeN(38f), Ease.Linear).Key(68, Into(-20f, -0.21f, 0.10f).HandF(0.36f, 0.78f).Blade(-20f).HandN(0.32f, 1.14f).BladeN(42f))
                .Key(82, Second(), Ease.InOutQuad)
                .Travel(10, 18, .22f).Travel(28, 36, .12f).Travel(48, 55, .14f).Travel(68, 79, -.30f)
                .Hit(20, 23, SayoMoves.Saya, 3, HitLevel.Mid, new Vector2(0.4f, 0f), stun: 21, hitstop: 5, shake: 0.09f, radius: 0.13f).Vector(StrikeVector.Thrust).Wood()
                .Hit(38, 41, SayoMoves.Hilt, 4, HitLevel.High, new Vector2(0.4f, 0f), stun: 18, hitstop: 5, shake: 0.10f, radius: 0.14f).Vector(StrikeVector.Mid)
                .Hit(56, 60, SayoMoves.Both, 7, HitLevel.Mid, new Vector2(2.4f, 0.3f), stun: 22, hitstop: 8, shake: 0.2f, heavy: true, radius: 0.13f, postureMul: 1.3f).Vector(StrikeVector.Mid)
                .Taps(2).Beat(20, Cut).Beat(38, Cut).Beat(56, Cut).Beat(76, Home).Sword();
            Inside(BothHands, BothHandsMove, 4.0, 1.2f);

            // The scabbard behind his knee, a breath, the tap, and the sword on a head that has come down to meet it.
            HookMove = New(Hook, "Hook and Fall", 72)
                .Key(4, Tapped().Hip(-0.08f, -0.26f, 6f), Ease.OutQuad).Key(11, P().Hip(-0.08f, -0.33f, 6f).Chest(-14f).Head(10f).Feet(0.34f, -0.38f).HandF(-0.10f, 1.10f).Blade(136f).HandN(0.06f, 0.54f).BladeN(-140f), Ease.OutQuad).Key(18, P().Hip(-0.08f, -0.34f, 6f).Chest(-15f).Head(11f).Feet(0.34f, -0.38f).HandF(-0.10f, 1.10f).Blade(136f).HandN(0.04f, 0.53f).BladeN(-142f))
                .Key(20, Into(-28f, -0.36f, 0.08f).HandF(-0.12f, 1.00f).Blade(134f).HandN(0.61f, 0.32f).BladeN(-31f), Ease.OutExpo).Key(21, Into(-28f, -0.36f, 0.08f).HandF(-0.12f, 1.00f).Blade(134f).HandN(0.46f, 0.44f).BladeN(-24f)).Key(23, Into(-24f, -0.34f, 0.04f).HandF(-0.12f, 1.06f).Blade(132f).HandN(0.44f, 0.40f).BladeN(-22f), Ease.OutQuad)
                .Key(33, P().Hip(-0.05f, -0.08f, 7f).Chest(12f).Head(-7f).Feet(0.38f, -0.32f).HandF(0.00f, 1.64f).Blade(120f).HandN(0.12f, 1.52f).BladeN(150f), Ease.OutQuad).Key(43, P().Hip(-0.06f, -0.07f, 8f).Chest(14f).Head(-8f).Feet(0.38f, -0.32f).HandF(-0.01f, 1.66f).Blade(123f).HandN(0.10f, 1.50f).BladeN(152f))
                .Key(45, Into(-20f, -0.19f, 0.10f).HandF(0.59f, 1.06f).Blade(9f).HandN(-0.10f, 1.02f).BladeN(70f), Ease.InCubic).Key(46, Into(-20f, -0.19f, 0.10f).HandF(0.59f, 0.93f).Blade(3f).HandN(-0.10f, 1.02f).BladeN(70f)).Key(49, Into(-29f, -0.27f, 0.12f).HandF(0.51f, 0.65f).Blade(-30f).HandN(-0.14f, 0.98f).BladeN(72f), Ease.OutQuad).Key(57, Into(-27f, -0.27f, 0.12f).HandF(0.40f, 0.68f).Blade(-29f).HandN(-0.14f, 0.98f).BladeN(72f))
                .Key(72, Second(), Ease.InOutQuad)
                .Travel(12, 20, .34f).Travel(36, 45, .18f).Travel(57, 69, -.28f)
                .Hit(20, 23, SayoMoves.Saya, 4, HitLevel.Low, new Vector2(-0.4f, 0f), stun: 20, hitstop: 5, shake: 0.10f, radius: 0.14f).Vector(StrikeVector.Low).Wood()
                .Hit(45, 49, SayoMoves.Blade, 8, HitLevel.Overhead, new Vector2(1.8f, 0f), stun: 24, hitstop: 9, shake: 0.26f, heavy: true, radius: 0.13f, postureMul: 1.2f).Vector(StrikeVector.HighOverhead)
                .Taps(2).Beat(20, Cut).Taps(27).Beat(45, Cut).Beat(66, Home).Fx(27, 27, FxKind.Glint).Fx(47, 47, FxKind.Dust).Sword();
            Inside(Hook, HookMove, 5.0, 1f);
            SayoMoves.SecondCut.chain[Btn.K] = HookMove;       // her strings run on from the cut into the hook: 21 frames of the fight from one blow to the next, 13 of them his to reel

            // Sword and scabbard laid together and raised as one. She holds them there for as long as she likes; then the tap. No guard holds what comes down.
            Pose Moon(float lift) => P().Hip(-0.07f, -0.05f + lift, 9f).Chest(16f).Head(-10f).Feet(0.34f, -0.34f).HandF(0.00f, 1.68f).Blade(112f).HandN(0.12f, 1.60f).BladeN(114f);
            FallingMoonMove = New(FallingMoon, "Falling Moon", 82)
                .Key(12, Moon(0f), Ease.OutQuad).Key(40, Moon(0.01f))
                .Key(42, Into(-22f, -0.20f, 0.11f).HandF(0.56f, 0.78f).Blade(8f).HandN(0.30f, 1.00f).BladeN(26f), Ease.InCubic).Key(43, Into(-22f, -0.20f, 0.11f).HandF(0.56f, 0.78f).Blade(8f).HandN(0.30f, 1.00f).BladeN(26f))
                .Key(46, Into(-34f, -0.33f, 0.13f).HandF(0.48f, 0.56f).Blade(-36f).HandN(0.28f, 0.62f).BladeN(-26f), Ease.OutQuad).Key(58, Into(-32f, -0.33f, 0.13f).HandF(0.40f, 0.60f).Blade(-31f).HandN(0.27f, 0.58f).BladeN(-29f))
                .Key(82, Second(), Ease.InOutQuad)
                .Travel(30, 42, .55f).Travel(62, 77, -.25f)
                .Armour(24, 46)
                .Hit(42, 46, SayoMoves.Both, 14, HitLevel.Overhead, new Vector2(2.0f, -2.6f), stun: 28, hitstop: 12, shake: 0.42f, knockdown: true, heavy: true, radius: 0.13f).Vector(StrikeVector.HighOverhead).Unguardable()
                .Fx(4, 4, FxKind.Glint).Fx(24, 24, FxKind.Glint).Fx(44, 44, FxKind.Dust).Gust(42, new Vector2(5f, -11f), 0.2f)
                .Beat(4, Danger).Beat(12, Still).Taps(24).Beat(42, Cut).Beat(73, Home).Sword();
            Reg(FallingMoon, FallingMoonMove, 6.5, 0f, 1.7f, 0.45f);

            // Against a jump: the scabbard lifts, the sword goes on past it.
            MoonriseMove = New(Moonrise, "Moonrise", 58)
                .Key(4, Tapped().Hip(-0.08f, -0.30f, 6f).Chest(-8f), Ease.OutQuad).Key(11, P().Hip(-0.08f, -0.33f, 6f).Chest(-14f).Head(12f).Feet(0.34f, -0.38f).HandF(0.02f, 0.62f).Blade(-120f).HandN(0.10f, 0.60f).BladeN(-70f), Ease.OutQuad).Key(18, P().Hip(-0.08f, -0.34f, 6f).Chest(-15f).Head(13f).Feet(0.34f, -0.38f).HandF(0.00f, 0.61f).Blade(-124f).HandN(0.10f, 0.59f).BladeN(-74f))
                .Key(20, Into(-8f, -0.15f, 0.09f).HandF(0.51f, 1.09f).Blade(25f).HandN(0.32f, 1.10f).BladeN(46f), Ease.OutExpo).Key(21, Into(-8f, -0.15f, 0.09f).HandF(0.57f, 1.27f).Blade(47f).HandN(0.32f, 1.10f).BladeN(46f)).Key(25, Into(6f, -0.05f, 0.05f).HandF(0.41f, 1.89f).Blade(71f).HandN(0.16f, 1.50f).BladeN(80f), Ease.Linear).Key(33, Into(8f, -0.05f, 0.04f).HandF(0.20f, 1.58f).Blade(82f).HandN(0.10f, 1.48f).BladeN(92f), Ease.OutQuad)
                .Key(58, Second(), Ease.InOutQuad)
                .Travel(13, 20, .24f).Travel(38, 52, -.24f)
                .Hit(20, 25, SayoMoves.Both, 9, HitLevel.High, new Vector2(1.3f, 4.4f), stun: 24, hitstop: 8, shake: 0.2f, launch: true, radius: 0.14f).Vector(StrikeVector.Upward)
                .Taps(2).Beat(20, Cut).Beat(50, Home).Sword();
            Reg(Moonrise, MoonriseMove, 3.5, 0f, 1.7f, 0f).when = (_, _) => false;       // her style sees the jump (SayoStyle)

            ScabbardCheckMove = PushAway.Blow(New(ScabbardCheck, "Scabbard Check", 54)
                .Key(6, SayoMoves.Butted(-0.14f, 1.02f, 10f, -0.21f), Ease.OutQuad).Key(18, SayoMoves.Butted(-0.16f, 1.02f, 11f, -0.22f))
                .Key(20, SayoMoves.Butted(0.12f, 1.00f, -18f, -0.18f).HandN(0.45f, 0.98f).BladeN(-3f), Ease.OutExpo).Key(21, SayoMoves.Butted(0.16f, 1.00f, -20f, -0.18f).HandN(0.45f, 0.97f).BladeN(-4f)).Key(24, SayoMoves.Butted(0.34f, 0.99f, -25f, -0.19f).HandN(0.48f, 0.96f).BladeN(-5f), Ease.OutQuad).Key(30, SayoMoves.Butted(0.30f, 0.99f, -20f, -0.18f))
                .Key(54, Second(), Ease.InOutQuad)
                .Travel(13, 20, .35f).Travel(33, 48, -.25f)
                .Beat(3, Gather).Beat(20, Cut).Beat(46, Home), 20, 24, SayoMoves.Saya, 6).Wood();
            PushAway.Reg(ScabbardCheck, ScabbardCheckMove, 1.25f);

            RegisterWholeFang();
            RegisterLateMoon();
        }

        /// <summary>
        /// Half Fang, whole: the other half was the second hand. Shins, belly, head, a count apart, one hand and then the other, and when his guard has gone up and down with them she holds
        /// the sword over him, taps it, and brings it down.
        /// </summary>
        static void RegisterWholeFang()
        {
            WholeFangMove = New(WholeFang, "Whole Fang", 124)
                .Key(4, Tapped(), Ease.OutQuad).Key(12, P().Hip(-0.08f, -0.32f, 6f).Chest(-10f).Head(8f).Feet(0.34f, -0.38f).HandF(-0.12f, 1.12f).Blade(140f).HandN(0.02f, 0.56f).BladeN(-150f), Ease.OutQuad).Key(20, P().Hip(-0.09f, -0.33f, 7f).Chest(-11f).Head(9f).Feet(0.34f, -0.38f).HandF(-0.13f, 1.12f).Blade(140f).HandN(0.00f, 0.55f).BladeN(-152f))
                .Key(22, Into(-28f, -0.35f, 0.08f).HandF(-0.12f, 1.02f).Blade(150f).HandN(0.70f, 0.33f).BladeN(-26f), Ease.OutExpo).Key(23, Into(-28f, -0.35f, 0.08f).HandF(-0.12f, 1.02f).Blade(150f).HandN(0.70f, 0.33f).BladeN(-26f)).Key(25, Into(-30f, -0.35f, 0.11f).HandF(-0.14f, 1.00f).Blade(156f).HandN(0.47f, 0.49f).BladeN(-15f), Ease.OutQuad)
                .Key(32, Into(-14f, -0.26f, 0.03f).HandF(-0.10f, 0.72f).Blade(206f).HandN(0.24f, 0.72f).BladeN(20f), Ease.InOutQuad).Key(38, Into(-13f, -0.26f, 0.02f).HandF(-0.12f, 0.72f).Blade(208f).HandN(0.22f, 0.74f).BladeN(24f))
                .Key(40, Into(-20f, -0.20f, 0.10f).HandF(0.52f, 0.87f).Blade(3f).HandN(-0.08f, 0.92f).BladeN(120f), Ease.OutExpo).Key(41, Into(-20f, -0.20f, 0.10f).HandF(0.52f, 0.87f).Blade(3f).HandN(-0.08f, 0.92f).BladeN(120f)).Key(43, Into(-12f, -0.15f, 0.10f).HandF(0.58f, 1.27f).Blade(40f).HandN(-0.12f, 0.96f).BladeN(130f), Ease.OutQuad)
                .Key(50, Into(-4f, -0.14f, 0.04f).HandF(0.16f, 1.34f).Blade(104f).HandN(-0.18f, 1.16f).BladeN(166f), Ease.InOutQuad).Key(56, Into(-3f, -0.14f, 0.03f).HandF(0.12f, 1.38f).Blade(112f).HandN(-0.20f, 1.18f).BladeN(168f))
                .Key(58, Into(-20f, -0.13f, 0.11f).HandF(-0.02f, 1.36f).Blade(126f).HandN(0.57f, 1.30f).BladeN(16f), Ease.OutExpo).Key(59, Into(-20f, -0.13f, 0.11f).HandF(-0.02f, 1.36f).Blade(126f).HandN(0.60f, 1.16f).BladeN(-8f)).Key(61, Into(-22f, -0.13f, 0.13f).HandF(-0.04f, 1.36f).Blade(128f).HandN(0.55f, 1.24f).BladeN(3f), Ease.OutQuad)
                .Key(71, P().Hip(-0.05f, -0.07f, 7f).Chest(12f).Head(-7f).Feet(0.38f, -0.32f).HandF(0.00f, 1.66f).Blade(118f).HandN(0.12f, 1.54f).BladeN(152f), Ease.OutQuad).Key(86, P().Hip(-0.06f, -0.06f, 8f).Chest(14f).Head(-8f).Feet(0.38f, -0.32f).HandF(-0.01f, 1.68f).Blade(121f).HandN(0.10f, 1.52f).BladeN(154f))
                .Key(88, Into(-20f, -0.19f, 0.10f).HandF(0.60f, 1.15f).Blade(14f).HandN(-0.10f, 1.02f).BladeN(70f), Ease.InCubic).Key(89, Into(-20f, -0.19f, 0.10f).HandF(0.59f, 0.93f).Blade(6f).HandN(-0.10f, 1.02f).BladeN(70f)).Key(92, Into(-30f, -0.29f, 0.12f).HandF(0.47f, 0.65f).Blade(-32f).HandN(-0.14f, 0.96f).BladeN(74f), Ease.Linear).Key(101, Into(-28f, -0.29f, 0.12f).HandF(0.40f, 0.66f).Blade(-31f).HandN(-0.14f, 0.96f).BladeN(74f))
                .Key(124, Second(), Ease.InOutQuad)
                .Travel(13, 22, .50f).Travel(32, 39, .16f).Travel(50, 57, .16f).Travel(78, 87, .26f).Travel(104, 119, -.30f)
                .Hit(22, 25, SayoMoves.Saya, 3, HitLevel.Low, new Vector2(0.4f, 0f), stun: 26, hitstop: 5, shake: 0.09f, radius: 0.14f).Vector(StrikeVector.Low).Wood()
                .Hit(40, 43, SayoMoves.Blade, 4, HitLevel.Mid, new Vector2(0.4f, 0f), stun: 23, hitstop: 5, shake: 0.11f, radius: 0.13f).Vector(StrikeVector.Upward)
                .Hit(58, 61, SayoMoves.Saya, 4, HitLevel.High, new Vector2(0.5f, 0f), stun: 20, hitstop: 6, shake: 0.12f, radius: 0.14f).Vector(StrikeVector.Mid).Wood()
                .Hit(88, 92, SayoMoves.Blade, 9, HitLevel.Overhead, new Vector2(2.4f, 0.2f), stun: 26, hitstop: 11, shake: 0.32f, heavy: true, radius: 0.13f, postureMul: 1.4f).Vector(StrikeVector.HighOverhead)
                .Taps(4).Beat(22, Cut).Beat(40, Cut).Beat(58, Cut).Taps(70).Beat(88, Cut).Beat(114, Home)
                .Fx(13, 13, FxKind.Dust).Fx(70, 70, FxKind.Glint).Fx(90, 90, FxKind.Dust).Sword();
        }

        // ---------------------------------------------------------------------------------------------- the ultimate
        /// <summary>Late Moon: how far she crosses, how far behind her back the nearest line hangs, and how wide the lines are, metres.</summary>
        public const float Crossing = 4.8f, Behind = 1.0f, LineWidth = 1.5f, LongLine = 4.4f;
        /// <summary>The frame the lines hang from: she has crossed and stands with her back to him.</summary>
        public const int LinesHang = 80;

        /// <summary>
        /// Late Moon. She puts the sword away. Everything stops. One click, and she is on the far side of him with her back turned, and nothing has happened: she has only drawn three lines in the
        /// air. Then the sword goes home a thumb's breadth at a time, and at each click the next line has <see cref="SayoMoves.Count"/> frames to live. The first falls where he stood, the second at his
        /// shins on the side towards her, the last along the whole way she came. Each can be guarded, parried or not be there for; parry the last and it turns her round. Whoever walks up behind her
        /// stands inside all three. Afterwards she stays as she is, long enough to be paid back.
        /// <para>The three blows are the move's own hit windows, live on the clicks of her thumb. The sword itself touches nobody then: its hit point is the hilt at her hip, as good as no size.
        /// The lines deliver them (<see cref="Falls"/>).</para>
        /// </summary>
        static void RegisterLateMoon()
        {
            Pose Sheathing(float x, float y, float blade) => P().Hip(-0.02f, -0.12f, 1f).Chest(-5f).Head(7f).Feet(0.28f, -0.28f).HandF(x, y).Blade(blade).HandN(0.10f, 0.80f);
            Pose Bowed(float grip) => P().Hip(-0.01f, -0.07f, 0f).Chest(-5f).Head(10f).Feet(0.22f, -0.22f).HandF(0.22f + grip, 0.82f + grip * .5f).Blade(-150f).HandN(0.10f, 0.78f);
            Pose Through() => P().Hip(0.10f, -0.30f, -10f).Chest(-30f).Head(20f).Feet(0.50f, -0.46f).HandF(0.52f, 0.92f).Blade(4f).HandN(-0.18f, 0.74f);
            const int release = 72, one = 108, two = one + 20, three = two + 20;
            LateMoonMove = New(LateMoon, "Late Moon", 238)
                .Key(14, Sheathing(0.42f, 0.98f, -166f), Ease.InOutQuad).Key(28, Sheathing(0.24f, 0.80f, -150f), Ease.InOutQuad)
                .Key(38, Coil(), Ease.OutQuad).Key(release - 2, Coil().Hip(-0.10f, -0.24f, 7f))
                .Key(release + 2, Through(), Ease.OutExpo).Key(82, Through())
                .Key(90, Bowed(0.16f), Ease.InOutQuad).Key(one - 2, Bowed(0.15f)).Key(one, Bowed(0.10f).HandF(0.42f, 1.28f), Ease.OutQuad).Key(two - 2, Bowed(0.09f).HandF(0.41f, 1.28f), Ease.Linear).Key(two, Bowed(0.05f).HandF(0.39f, 1.21f), Ease.OutQuad).Key(three - 2, Bowed(0.04f).HandF(0.39f, 1.21f), Ease.Linear).Key(three, Bowed(0f).HandF(0.35f, 1.13f), Ease.OutQuad)
                .Key(204, Bowed(0f).HandF(0.36f, 1.13f)).Key(222, P().Hip(-0.02f, -0.10f, 2f).Chest(0f).Feet(0.28f, -0.28f).HandF(0.14f, 1.10f).Blade(70f).HandN(0.22f, 0.90f).BladeN(20f), Ease.InOutQuad).Key(238, Second(), Ease.InOutQuad)
                .Travel(release, 79, Crossing).NoPush(release - 8, 84).Invuln(release - 2, 80).Armour(28, release)
                .Hit(one, one + 3, SayoMoves.Hilt, 7, HitLevel.Mid, new Vector2(0.6f, 0f), stun: 30, hitstop: 7, shake: 0.18f, radius: 0.01f).Vector(StrikeVector.HighOverhead)
                .Hit(two, two + 3, SayoMoves.Hilt, 6, HitLevel.Low, new Vector2(0.6f, 0f), stun: 30, hitstop: 7, shake: 0.18f, radius: 0.01f).Vector(StrikeVector.Low)
                .Hit(three, three + 4, SayoMoves.Hilt, 12, HitLevel.Mid, new Vector2(2.2f, 3.4f), stun: 34, hitstop: 14, shake: 0.5f, knockdown: true, heavy: true, radius: 0.01f).Vector(StrikeVector.Mid)
                .Step(LinesHang, HangLines)
                .Beat(2, Gather).Beat(28, Still).Clicks(release - SayoMoves.Count)
                .Beat(one - SayoMoves.Count, Click).Beat(two - SayoMoves.Count, Click).Beat(three - SayoMoves.Count, Click)
                .Beat(one, Cut).Beat(two, Cut).Beat(three, Cut).Beat(three + 6, Home)
                .Fx(28, 28, FxKind.Glint).Fx(release - SayoMoves.Count, release - SayoMoves.Count, FxKind.Glint).Fx(release, 79, FxKind.AfterImage).Fx(80, 80, FxKind.Dust).Sword();
            foreach (var w in LateMoonMove.hits) w.sword = true;        // the sword's, whatever delivers them

            Lines = new[] { Hanging(0, LineWidth, 2.2f), Hanging(1, LineWidth, 0.45f), Hanging(2, LongLine, 2.2f) };
            var a = Reg(LateMoon, LateMoonMove, 26.0, 1.6f, 3.4f, 0.4f, (self, target) => target.Grounded && !target.IsDown && !target.IsAttacking && self.FramesWithAbilities >= 300 && RoomToCross(self, target));
            a.weight = 1.5f;
        }

        /// <summary>There is street enough behind him for her to come out on, and for the lines to hang in. Against a wall she would only end up beside him.</summary>
        internal static bool RoomToCross(Fighter self, Fighter target)
        {
            if (self.ctx == null) return true;
            float wall = target.Pos.x >= self.Pos.x ? self.ctx.Bounds.Right : self.ctx.Bounds.Left;
            return Mathf.Abs(wall - target.Pos.x) >= Behind + LineWidth;
        }

        /// <summary>The three lines, in the order they fall.</summary>
        public static HazardDef[] Lines;

        static HazardDef Hanging(int line, float width, float height) => new()
        {
            id = LateMoon + ".line" + (line + 1),
            telegraphFrames = LateMoonMove.hits[line].from - LinesHang,
            endsWithMove = true,        // knock her out of it and they are only air
            strikeFrames = 4,
            size = new Vector2(width, height),
            hit = LateMoonMove.hits[line],
            noHit = true, touch = (hazard, target) => Falls(hazard, target, line),
            telegraphCue = CueFor(LateMoon, Line), strikeCue = CueFor(LateMoon, Fall),
        };

        /// <summary>Hangs the lines on the way she came: on him, beside him towards her, and along the whole of it but for the place behind her back.</summary>
        static void HangLines(Fighter self)
        {
            var target = self.opponent;
            if (self.ctx == null || target == null) return;
            float toward = self.facing >= 0f ? 1f : -1f, begin = self.Pos.x - toward * Behind, half = LineWidth * .5f;
            float Along(float x) => (begin - x) * toward;       // metres back from the nearest place a line may reach
            float him = Along(target.Pos.x) < half ? begin - toward * half : target.Pos.x;
            float beside = him + toward * LineWidth;
            if (Along(beside) < half) beside = him - toward * LineWidth;
            Hang(self, 0, him);
            Hang(self, 1, beside);
            Hang(self, 2, begin - toward * LongLine * .5f);
        }

        /// <summary>One line, falling with its own blow of the move: up to the first blow she plays at the speed of a windup, after it at her own.</summary>
        static void Hang(Fighter self, int line, float x)
        {
            int first = LateMoonMove.hits[0].from;
            int ticks = self.TicksUntil(first) + Mathf.CeilToInt((LateMoonMove.hits[line].from - first) / Mathf.Max(.1f, self.PlaybackRate));
            Hazard.Spawn(self.ctx, self, Lines[line], new Vector2(x, self.Pos.y), ticks);
        }

        /// <summary>
        /// A line falls on somebody: one blow of her sword, from where she stands. It goes through the same defence as any cut of hers, so it is guarded high or low, stepped through or parried, and a
        /// parry of the last one staggers her as if he had met the blade.
        /// </summary>
        static void Falls(Hazard line, Fighter target, int blow)
        {
            var self = line.Owner;
            if (line.Tag != null || self == null || !self.IsAttacking || self.move != LateMoonMove) return;
            var w = LateMoonMove.hits[blow];
            bool low = w.level == HitLevel.Low;
            float away = target.Pos.x >= self.Pos.x ? 1f : -1f;
            var info = new HitInfo
            {
                attacker = self, w = w, dmg = DamageCalc.For(self, target, w.dmg, false, w.sword), kb = new Vector2(w.kb.x * away, w.kb.y),
                zone = low ? HitZone.Legs : HitZone.Body, contact = target.Pos + Vector2.up * (low ? 0.35f : 1.15f),
                moveId = LateMoonMove.id, window = blow, origin = HitOrigin.Melee,
            };
            if (ExternalHit.Deliver(self, target, info, out _) != ExternalHit.Outcome.Missed) line.Tag = LateMoonMove;
        }

        // ---------------------------------------------------------------------------------------------- strings
        /// <summary>
        /// What goes into what, a beat after it ends (<see cref="ActTwoSubBossLadder.Sayo"/>). Half Fang, Whole Fang, Falling Moon and the counter lead nowhere: after them comes the pause that is
        /// his to use.
        /// </summary>
        static void Strings()
        {
            var t = ActTwoSubBossLadder.Sayo;
            t.Chain(Dash, Pocket, MistSweep, Slow);
            t.Chain(Pocket, LowCourtesy, Slow, Fang);
            t.Chain(SheathedLesson, WristTrap, MistSweep, Slow);
            t.Chain(WristTrap, Pocket, LowCourtesy, Fang);
            t.Chain(LowCourtesy, SheathedLesson, Slow, Fang);
            t.Chain(MistSweep, Slow, Dash);
            t.Chain(QuietPierce, BothHands, Fang, Hook);
            t.Chain(BothHands, TurnedWrist, FallingMoon, QuietPierce);
            t.Chain(Hook, UnderAndOver, BothHands, QuietPierce);
            t.Chain(UnderAndOver, TurnedWrist, LongKnock, FallingMoon);
            t.Chain(TurnedWrist, BothHands, LongKnock, Hook);
            t.Chain(LongKnock, QuietPierce, Fang);
        }

        // ---------------------------------------------------------------------------------------------- the phase change
        /// <summary>
        /// "Second Hand" opens (<see cref="PhaseDef.enterMove"/>): she stands up out of the crouch, one click, and the count later the sword is out over her head. It stays there. Then the left hand
        /// takes the scabbard from the sash, turns it over once and lays it on the sword: the tap she will count by from now on. It hurts nobody, and nothing hurts her until she has both hands full.
        /// </summary>
        public static readonly MoveDef SecondHandMove = New(SecondHandDraw, "Second Hand", 104)
            .Key(12, SayoMoves.Quiet().Hip(-0.02f, -0.05f, 1f).Chest(2f).Head(-2f), Ease.InOutQuad).Key(22, SayoMoves.Coil(), Ease.InOutQuad).Key(38, SayoMoves.Coil())
            .Key(40, SayoMoves.Drawn(0.40f, 1.24f, 48f, -4f, -0.10f, 0.05f), Ease.OutExpo).Key(48, new Pose().Hip(-0.02f, -0.03f, 4f).Chest(8f).Head(-8f).Feet(0.26f, -0.28f).HandF(0.10f, 1.76f).Blade(84f).HandN(0.06f, 0.80f), Ease.OutQuad).Key(58, new Pose().Hip(-0.02f, -0.03f, 4f).Chest(8f).Head(-8f).Feet(0.26f, -0.28f).HandF(0.09f, 1.77f).Blade(86f).HandN(0.06f, 0.80f))
            .Key(66, SayoMoves.Second().HandN(0.30f, 0.92f).BladeN(70f), Ease.InOutQuad).Key(72, SayoMoves.Second(), Ease.OutQuad)
            .Key(80, SayoMoves.Tapped(), Ease.OutQuad).Key(90, SayoMoves.Tapped()).Key(104, SayoMoves.Second(), Ease.InOutQuad)
            .Invuln(0, 90).Armour(0, 104)
            .Beat(4, Still).Beat(22, Click).Beat(38, Draw).Beat(40, Cut).Beat(66, Gather).Beat(80, Tap).Beat(98, Home)
            .Fx(22, 22, FxKind.Glint).Fx(40, 40, FxKind.Shockwave).Fx(40, 40, FxKind.Dust).Gust(40, new Vector2(3f, 9f), 0.25f).Impulse(40, new Vector2(1.5f, 3f)).Sword();
    }
}
