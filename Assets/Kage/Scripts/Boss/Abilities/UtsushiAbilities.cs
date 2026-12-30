using System.Collections.Generic;
using Kage.Rules;
using UnityEngine;
using static Kage.BossAbility;

namespace Kage
{
    /// <summary>
    /// Utsushi's abilities (docs/act2-sprite-moves/utsushi.md). Its ordinary moves and the six techniques it borrows from Kage are in <see cref="UtsushiMoves"/>.
    /// <para>
    /// "Borrowed Face": it steals the last thing Kage did and does it (<see cref="Copy"/>), or is not where he struck and does it from there (<see cref="Echo"/>). It
    /// blinks to a violet mark, splits a guard and meets a jump with its crossing crescents, and close up it puts its smile into his face.
    /// </para>
    /// <para>
    /// "Borrowed Blade": nothing is copied any more, everything is turned round. The crescent falls first and rises after, the blink ends at Kage's back,
    /// the shove is a heel kicked out behind it, and blades crossed before the mask give back whatever strikes them. Last comes its play
    /// (<see cref="Masquerade"/>): three masks, and in each of them one of the techniques he has used, the latest one first.
    /// </para>
    /// Crescent and Blink are in both phases. The second plays another move under the same ability (<see cref="MoveDef.variantFor"/>), so that every drawing belongs to one stance.
    /// </summary>
    public static class UtsushiAbilities
    {
        public const string Blink = "stolenBlink", Fang = "stolenFang";
        public const string Crescent = "utsushi.mirrorCrescent", Counter = "utsushi.borrowedCounter";
        public const string CounterAnswer = "utsushi.reflectedCut";
        public const string Copy = "utsushi.borrowedCut", Echo = "utsushi.echoStep";
        /// <summary>What the second phase plays for an ability of both: "stolenBlink.borrowed", "utsushi.mirrorCrescent.borrowed".</summary>
        public const string Turned = ".borrowed";
        /// <summary>Its shoves (<see cref="PushAway"/>): an open palm behind the mask's stare, and a heel kicked out behind it.</summary>
        public const string Palm = "utsushi.emptyPalm", BackHeel = "utsushi.emptyHeel";
        /// <summary>Chest to chest (<see cref="AbilityDef.inside"/>), and the three each phase has besides (<see cref="UtsushiInside"/>).</summary>
        public const string FaceToFace = "utsushi.faceToFace", InsideOut = "utsushi.insideOut";
        public const string ShadowBoxing = "utsushi.shadowBoxing", LowMirror = "utsushi.lowMirror", HeldReflection = "utsushi.heldReflection",
            WrongWay = "utsushi.wrongWay", CutShort = "utsushi.cutShort", TwoFaces = "utsushi.twoFaces";
        /// <summary>His last blow close up, stolen and given back with one more: a hand, and what it plays for a leg, a blow at the ankles and one from above.</summary>
        public const string Taken = "utsushi.takenHand", TakenLeg = Taken + ".leg", TakenLow = Taken + ".low", TakenFall = Taken + ".fall";
        /// <summary>The ultimate, and how it ends.</summary>
        public const string Masquerade = "utsushi.masquerade", Unmasked = "utsushi.unmasked";
        /// <summary>How the second phase opens (<see cref="PhaseDef.enterMove"/>).</summary>
        public const string FaceTurned = "utsushi.faceTurned";

        public static readonly string[] Copies = { Copy, Echo };
        public static readonly string[] ExtraIds = { Crescent, Counter, Palm, BackHeel, FaceToFace, InsideOut, Masquerade,
            ShadowBoxing, LowMirror, HeldReflection, Taken, WrongWay, CutShort, TwoFaces };
        /// <summary>What each phase has of them for a Kage who stands against it.</summary>
        public static readonly string[] InsideFace = { FaceToFace, ShadowBoxing, LowMirror, HeldReflection, Taken }, InsideBlade = { InsideOut, WrongWay, CutShort, TwoFaces };

        // ---------------------------------------------------------------- cues (Vfx.UtsushiCue draws them all)
        /// <summary>The blink's floor mark, the ghost and the mask it leaves, its arrival, Stolen Fang's glint and spotlight, and the stolen threads of a copy.</summary>
        public const string BlinkMarkCue = "VFX_Kage_StolenBlinkMark", BlinkVanishCue = "VFX_Kage_StolenBlinkVanish";
        public const string BlinkArriveCue = "VFX_Kage_StolenBlinkArrive", FangTellCue = "VFX_Kage_StolenFangTell";
        /// <summary>The moments of every blow (<see cref="UtsushiStaging"/>). The heavy tell is for an overhead and for a throw.</summary>
        public const string TellCue = "VFX_Kage_UtsushiTell", HeavyTellCue = "VFX_Kage_UtsushiHeavyTell", ReleaseCue = "VFX_Kage_UtsushiRelease",
            ContactCue = "VFX_Kage_UtsushiContact", FadeCue = "VFX_Kage_UtsushiFade";
        public const string GrabCue = "VFX_Kage_UtsushiGrab", WalkBackCue = "VFX_Kage_UtsushiWalkBack";
        /// <summary>An echo hangs in the air, and strikes: level, along the floor, and from overhead.</summary>
        public const string EchoMarkCue = "VFX_Kage_UtsushiEchoMark", EchoStrikeCue = "VFX_Kage_UtsushiEchoStrike",
            EchoLowMarkCue = "VFX_Kage_UtsushiEchoLowMark", EchoLowStrikeCue = "VFX_Kage_UtsushiEchoLowStrike",
            EchoFallMarkCue = "VFX_Kage_UtsushiEchoFallMark", EchoFallStrikeCue = "VFX_Kage_UtsushiEchoFallStrike";
        /// <summary>The counter's window opens, and closes with nothing in it.</summary>
        public const string CounterOpenCue = "VFX_Kage_UtsushiCounterOpen", CounterShutCue = "VFX_Kage_UtsushiCounterShut";
        /// <summary>The play: a mask is hung, lights up, is stepped into, is worn. All of them break, the borrowed face cracks, and it kneels.</summary>
        public const string MaskHangCue = "VFX_Kage_UtsushiMaskHang", MaskLightCue = "VFX_Kage_UtsushiMaskLight", MaskStepCue = "VFX_Kage_UtsushiMaskStep",
            MaskWornCue = "VFX_Kage_UtsushiMaskWorn", MasksBreakCue = "VFX_Kage_UtsushiMasksBreak", FaceCrackCue = "VFX_Kage_UtsushiFaceCrack",
            KneelCue = "VFX_Kage_UtsushiKneel";
        /// <summary>The phase change: the strings are cut, the head goes round a jerk at a time, the body follows at once.</summary>
        public const string StringsCutCue = "VFX_Kage_UtsushiStringsCut", FaceTurnCue = "VFX_Kage_UtsushiFaceTurn", BodyTurnCue = "VFX_Kage_UtsushiBodyTurn";

        public static readonly string[] CueIds =
        {
            BlinkMarkCue, BlinkVanishCue, BlinkArriveCue, FangTellCue, TellCue, HeavyTellCue, ReleaseCue, ContactCue, FadeCue, GrabCue, WalkBackCue,
            EchoMarkCue, EchoStrikeCue, EchoLowMarkCue, EchoLowStrikeCue, EchoFallMarkCue, EchoFallStrikeCue, CounterOpenCue, CounterShutCue,
            MaskHangCue, MaskLightCue, MaskStepCue, MaskWornCue, MasksBreakCue, FaceCrackCue, KneelCue, StringsCutCue, FaceTurnCue, BodyTurnCue,
        };

        static string SoundOf(string cue) => cue switch
        {
            BlinkVanishCue or MaskStepCue => "boss_utsushi_blink_out",
            BlinkArriveCue or MaskWornCue or BodyTurnCue => "boss_utsushi_blink_in",
            ReleaseCue => "boss_utsushi_mirror",
            EchoStrikeCue or EchoLowStrikeCue or EchoFallStrikeCue => "boss_utsushi_echo",
            MaskHangCue or FaceTurnCue or CounterOpenCue => "boss_utsushi_mask",
            StringsCutCue or MaskLightCue => "boss_utsushi_strings",
            MasksBreakCue or FaceCrackCue => "boss_utsushi_fracture",
            _ => null,
        };

        static void RegisterCues()
        {
            foreach (string id in CueIds) EffectCues.Register(id, SoundOf(id), (Vector2 p, in CueArgs a) => Vfx.I?.UtsushiCue(id, a.owner, p));
            // the throw has no blow for Fighter.BlowTells to sound, and no guard stops it: its windup is heard here. Every other move mutes this cue
            EffectCues.Register(HeavyTellCue, "tell_danger", (Vector2 p, in CueArgs a) => Vfx.I?.UtsushiCue(HeavyTellCue, a.owner, p));
        }

        static readonly HitPoint[] Mask = { HitPoint.Head }, Knee = { HitPoint.KneeN }, Hand = { HitPoint.Fist }, Heel = { HitPoint.FootN, HitPoint.ShinN },
            Pommels = { HitPoint.Hilt, HitPoint.Fist };

        // ---------------------------------------------------------------- bodies
        static Pose T() => UtsushiMoves.T();
        static Pose Lean(float hip, float drop, float chest) => UtsushiMoves.Lean(hip, drop, chest);
        static Pose Face() => UtsushiMoves.Face();
        static Pose Worn() => UtsushiMoves.Worn();

        internal static Pose SleeveUp() => Lean(-.03f, -.18f, 6f).HandN(.24f, 1.26f).BladeN(96f).HandF(.04f, 1.02f).Blade(120f);
        static Pose SleeveSunk() => Lean(.00f, -.36f, -14f).HandN(.28f, 1.02f).BladeN(110f).HandF(.02f, .84f).Blade(130f);
        static Pose Shouldered() => Lean(-.06f, -.12f, 12f).HandF(-.04f, 1.48f).Blade(140f).HandN(.24f, .98f).BladeN(40f);
        static Pose Chopped() => Lean(.14f, -.24f, -24f).HandF(.70f, .90f).Blade(-8f).HandN(-.06f, .96f).BladeN(160f);
        static Pose ChoppedOut() => Lean(.12f, -.28f, -28f).HandF(.60f, .68f).Blade(-32f).HandN(-.08f, .90f).BladeN(164f);
        static Pose TurnedAway() => Lean(-.06f, -.18f, 10f).HandN(-.12f, 1.24f).BladeN(166f).HandF(.12f, 1.06f).Blade(120f);
        static Pose OverShoulder() => Lean(.14f, -.20f, -18f).HandN(.74f, .96f).BladeN(4f).HandF(-.04f, .94f).Blade(166f);
        static Pose OverShoulderOut() => Lean(.12f, -.24f, -22f).HandN(.68f, .80f).BladeN(-14f).HandF(-.06f, .92f).Blade(170f);

        static Pose FangRaised() => Lean(-.05f, -.16f, 8f).HandN(.08f, 1.46f).BladeN(118f).HandF(.18f, .92f).Blade(-150f);
        static Pose FangFirst() => Lean(.14f, -.22f, -20f).HandF(.70f, .90f).Blade(-4f).HandN(.00f, 1.34f).BladeN(130f);
        static Pose FangSecond() => Lean(.15f, -.16f, -20f).HandN(.72f, 1.14f).BladeN(4f).HandF(-.02f, .92f).Blade(166f);
        static Pose CrescentSunk() => Lean(-.02f, -.36f, -10f).HandF(.04f, .66f).Blade(-140f).HandN(.10f, .74f).BladeN(-124f).EdgeUp();
        static Pose CrescentRising() => Lean(.10f, -.18f, -14f).HandF(.66f, 1.06f).Blade(26f).HandN(.06f, 1.20f).BladeN(130f).EdgeUp();
        static Pose CrescentRisen() => Lean(.05f, -.10f, 6f).HandF(.36f, 1.54f).Blade(66f).HandN(.06f, 1.52f).BladeN(122f).EdgeUp();
        static Pose CrescentHigh() => Lean(-.03f, -.10f, 14f).HandN(.08f, 1.56f).BladeN(116f).HandF(.16f, 1.34f).Blade(110f);
        static Pose CrescentFalling() => Lean(.14f, -.26f, -26f).HandN(.76f, .88f).BladeN(-14f).HandF(.00f, .96f).Blade(160f);
        static Pose CrescentFallen() => Lean(.12f, -.32f, -30f).HandN(.66f, .66f).BladeN(-34f).HandF(-.02f, .92f).Blade(166f);

        static Pose Barred() => Lean(-.05f, -.16f, 6f).HandF(.28f, 1.34f).Blade(132f).HandN(.26f, 1.28f).BladeN(48f);
        static Pose Unbarred() => Lean(-.03f, -.10f, 4f).HandF(.12f, .90f).Blade(-40f).HandN(.08f, .86f).BladeN(-25f);
        static Pose Gathered() => Lean(-.06f, -.30f, 4f).HandF(.16f, 1.02f).Blade(160f).HandN(.12f, .96f).BladeN(176f);
        static Pose Reflected() => Lean(.15f, -.20f, -22f).HandF(.68f, 1.06f).Blade(14f).HandN(.74f, .88f).BladeN(-10f);

        static Pose HeelFolded() => T().Hip(.02f, -.07f, 12f).Chest(12f).Head(-8f).LegN(96f, -112f, 10f).FootF(-.18f, .13f).HandF(.10f, 1.06f).Blade(140f).HandN(.12f, 1.14f).BladeN(60f);
        static Pose HeelOut() => T().Hip(.42f, -.03f, 20f).Chest(18f).Head(-12f).LegN(100f, -3f, 14f).FootF(.04f, .13f).HandF(-.02f, 1.02f).Blade(150f).HandN(.02f, 1.10f).BladeN(70f);

        static Pose MaskDrawnBack() => T().Hip(-.06f, -.14f, 10f).Chest(14f).Head(-10f).Feet(.32f, -.34f).HandN(.34f, 1.10f).BladeN(120f).HandF(.28f, 1.06f).Blade(110f);
        static Pose MaskPressed() => T().Hip(.10f, -.22f, -11f).Chest(-24f).Head(8f).Feet(.46f, -.33f).HandN(.20f, .98f).BladeN(130f).HandF(.14f, .96f).Blade(120f);
        static Pose KneeDrawn() => T().Hip(-.04f, -.12f, 7f).Chest(8f).Head(-5f).Feet(.30f, -.34f).HandN(.44f, 1.16f).BladeN(110f).HandF(.40f, 1.12f).Blade(100f);
        static Pose KneeDriven() => T().Hip(.17f, -.03f, 6f).Chest(9f).Head(-5f).LegN(116f, -118f, 10f).FootF(-.08f, .14f, -18f).HandN(.18f, .96f).BladeN(130f).HandF(.14f, .94f).Blade(120f);
        static Pose ElbowLifted() => T().Hip(-.02f, -.09f, 7f).Chest(12f).Head(-7f).Feet(.32f, -.32f).HandN(.06f, 1.62f).BladeN(130f).HandF(.24f, 1.06f).Blade(110f);
        static Pose ElbowDropped() => T().Hip(.12f, -.24f, -13f).Chest(-30f).Head(16f).Feet(.46f, -.33f).HandN(.52f, 1.02f).BladeN(110f).HandF(.12f, .92f).Blade(130f);
        static Pose ElbowBack() => Lean(-.08f, -.18f, 8f).HandN(-.10f, 1.10f).BladeN(170f).HandF(.24f, 1.10f).Blade(130f);
        static Pose ElbowIn() => Lean(.12f, -.16f, -18f).HandN(.50f, 1.10f).BladeN(130f).HandF(.04f, .98f).Blade(140f);
        static Pose HeelLifted() => T().Hip(-.02f, -.06f, 9f).Chest(8f).Head(-4f).LegN(94f, -96f, 10f).FootF(-.14f, .13f).HandN(.28f, 1.12f).BladeN(110f).HandF(.22f, 1.08f).Blade(130f);
        static Pose HeelRaked() => T().Hip(.10f, -.20f, -7f).Chest(-15f).Head(8f).FootN(.55f, .13f).FootF(-.26f, .14f, -16f).HandN(.22f, 1.06f).BladeN(120f).HandF(.16f, 1.00f).Blade(140f);
        static Pose PommelsBack() => Lean(-.08f, -.20f, 9f).HandF(-.08f, .98f).Blade(170f).HandN(-.04f, 1.06f).BladeN(166f);
        static Pose PommelsIn() => Lean(.17f, -.20f, -26f).HandF(.72f, .98f).Blade(172f).HandN(.78f, .92f).BladeN(168f);

        static Pose Bowed() => T().Hip(-.08f, -.16f, -14f).Chest(-44f).Head(12f).Feet(.26f, -.26f).HandF(-.02f, .86f).Blade(196f).HandN(.42f, .66f).BladeN(-30f);
        static Pose Conducting() => T().Hip(.00f, -.10f, 6f).Chest(14f).Head(-14f).Feet(.26f, -.28f).HandF(.24f, 1.58f).Blade(108f).HandN(-.10f, 1.52f).BladeN(98f);
        static Pose Clutched() => Lean(-.02f, -.16f, -12f).HandF(.26f, 1.32f).Blade(150f).HandN(.30f, 1.26f).BladeN(40f);
        static Pose Knelt() => T().Hip(-.02f, -.44f, -8f).Chest(-26f).Head(20f).FootN(.34f, .13f).FootF(-.34f, .17f, -42f).HandF(.22f, .58f).Blade(-28f).HandN(.32f, .54f).BladeN(-34f);
        static Pose Limp() => T().Hip(.00f, -.10f, -4f).Chest(-20f).Head(22f).Feet(.28f, -.28f).HandF(.10f, .78f).Blade(-80f).HandN(.16f, .76f).BladeN(-74f);
        static Pose Wrung() => T().Hip(-.02f, -.08f, 6f).Chest(14f).Head(-16f).Feet(.28f, -.28f).HandF(.12f, .80f).Blade(-100f).HandN(.14f, .78f).BladeN(-90f);

        // ---------------------------------------------------------------- places
        const float Margin = .3f;
        static float Inside(Fighter f, float x) => Mathf.Clamp(x, f.StageLeft + Margin, f.StageRight - Margin);
        static float Toward(Fighter f) => f.opponent.Pos.x >= f.Pos.x ? 1f : -1f;

        /// <summary>
        /// Picks where it comes out (<see cref="Fighter.MarkedBlinkX"/>): <paramref name="away"/> metres past Kage. With no room there, on its own side of him.
        /// The place is fixed from that moment on.
        /// </summary>
        internal static void MarkAcross(Fighter f, float away)
        {
            if (f.opponent == null) { f.MarkedBlinkX = f.Pos.x; return; }
            float his = f.opponent.Pos.x, dir = Toward(f), x = Inside(f, his + dir * away);
            f.MarkedBlinkX = Mathf.Abs(x - his) < away * .7f ? Inside(f, his - dir * away) : x;
        }

        /// <summary>The same in front of Kage, or past him when it already stands about there.</summary>
        static void MarkBeside(Fighter f, float away)
        {
            if (f.opponent == null || Mathf.Abs(f.opponent.Pos.x - f.Pos.x) <= away + .1f) { MarkAcross(f, away); return; }
            f.MarkedBlinkX = Inside(f, f.opponent.Pos.x - Toward(f) * away);
        }

        /// <summary>Where Stolen Blink lands: from afar in front of Kage, from close by behind him. Its floor mark is the blink's mark cue, a frame later.</summary>
        static void MarkLanding(Fighter f, float distance)
        {
            if (f.opponent == null) { f.MarkedBlinkX = f.Pos.x; return; }
            float gap = Mathf.Abs(f.opponent.Pos.x - f.Pos.x);
            if (gap <= Metres(260)) { MarkAcross(f, Metres(120)); return; }
            f.MarkedBlinkX = Inside(f, f.Pos.x + Toward(f) * Mathf.Min(Mathf.Max(distance, Metres(360)), gap - Metres(155)));
        }

        internal static void StepToMark(Fighter f) => f.Warp(new Vector2(f.MarkedBlinkX, f.Pos.y), f.opponent?.Pos.x ?? float.NaN);

        // ---------------------------------------------------------------- both phases, each its own way
        /// <summary>Gone on this frame, back on <see cref="Lands"/>, and out in the open until the cut.</summary>
        const int Gone = 22;
        static readonly int Lands = Frames(JsTables.BossAbility(Blink).Windup);        // 28

        /// <summary>
        /// Stolen Blink. It hides behind its sleeve, a violet mark shows where it will come out, and there it stands with the blade over its shoulder for a
        /// beat too long before it cuts. "Turn to the mark and strike as it arrives."
        /// </summary>
        public static readonly MoveDef BlinkMove = new MoveDef(Blink, "Stolen Blink", Lands + 46)
            .Key(8, SleeveUp(), Ease.OutQuad).Key(12, SleeveUp()).Key(Gone, SleeveSunk(), Ease.InOutQuad).Key(Lands, SleeveSunk())
            .Key(Lands + 6, Shouldered(), Ease.OutQuad).Key(Lands + 16, Shouldered())
            .Key(Lands + 19, Chopped(), Ease.OutExpo).Key(Lands + 20, Chopped())
            .Key(Lands + 22, ChoppedOut(), Ease.InCubic).Key(Lands + 30, ChoppedOut())
            .Key(Lands + 46, Face(), Ease.InOutQuad)
            .Step(1, f => MarkLanding(f, Metres(JsTables.BossAbility(Blink).Dist)))
            .Vanish(Gone, Lands - 1).Step(Lands, StepToMark).Invuln(Gone, Lands + 3)
            .Travel(Lands + 13, Lands + 19, .24f).Travel(Lands + 32, Lands + 42, -.20f)
            .Hit(Lands + 19, Lands + 22, UtsushiMoves.Far, 4, HitLevel.Mid, new Vector2(1.6f, .3f), stun: 19, hitstop: 6, shake: .12f, radius: .10f).Vector(StrikeVector.Mid)
            .Fx(Lands + 16, Lands + 23, FxKind.TrailBlade)
            .Cue(2, BlinkMarkCue, sound: false).Accent(Gone - 1, BlinkVanishCue).Accent(Lands, BlinkArriveCue).Sword().Staged(Lands + 6);

        /// <summary>The same turned round: it always comes out at Kage's back with its own back to him, and cuts over its shoulder.</summary>
        public static readonly MoveDef BlinkBehind = new MoveDef(Blink + Turned, "Stolen Blink", Lands + 48)
            .Key(8, SleeveUp(), Ease.OutQuad).Key(12, SleeveUp()).Key(Gone, SleeveSunk(), Ease.InOutQuad).Key(Lands, SleeveSunk())
            .Key(Lands + 6, TurnedAway(), Ease.OutQuad).Key(Lands + 15, TurnedAway())
            .Key(Lands + 18, OverShoulder().HandN(.60f, 1.03f).BladeN(20f), Ease.OutExpo).Key(Lands + 20, OverShoulder().HandN(.57f, .97f).BladeN(9f))
            .Key(Lands + 22, OverShoulderOut().HandN(.59f, .86f).BladeN(-6f), Ease.OutQuad).Key(Lands + 30, OverShoulderOut())
            .Key(Lands + 48, Worn(), Ease.InOutQuad)
            .Step(1, f => MarkAcross(f, 1.25f))
            .Vanish(Gone, Lands - 1).Step(Lands, StepToMark).Invuln(Gone, Lands + 3)
            .Travel(Lands + 12, Lands + 18, .20f).Travel(Lands + 34, Lands + 44, -.16f)
            .Hit(Lands + 18, Lands + 22, UtsushiMoves.Near, 5, HitLevel.Mid, new Vector2(1.8f, .3f), stun: 19, hitstop: 6, shake: .13f, radius: .10f).Vector(StrikeVector.Mid)
            .Fx(Lands + 15, Lands + 23, FxKind.TrailBladeN)
            .Cue(2, BlinkMarkCue, sound: false).Accent(Gone - 1, BlinkVanishCue).Accent(Lands, BlinkArriveCue).Sword().Staged(Lands + 6);

        /// <summary>Mirror Crescent: the far blade torn up from the floor, into a jump or a chin, and then the near one from overhead on whoever still guards low.</summary>
        public static readonly MoveDef CrescentMove = new MoveDef(Crescent, "Mirror Crescent", 68)
            .Key(8, CrescentSunk(), Ease.OutQuad).Key(15, CrescentSunk())
            .Key(18, CrescentRising(), Ease.OutExpo).Key(21, CrescentRisen(), Ease.InCubic)
            .Key(27, CrescentHigh(), Ease.InOutQuad).Key(35, CrescentHigh())
            .Key(38, CrescentFalling(), Ease.InCubic).Key(39, CrescentFalling())
            .Key(42, CrescentFallen(), Ease.InCubic).Key(50, CrescentFallen())
            .Key(68, Face(), Ease.InOutQuad)
            .Travel(12, 18, .26f).Travel(31, 38, .18f).Travel(52, 64, -.26f)
            .Hit(18, 21, UtsushiMoves.Far, 4, HitLevel.Mid, new Vector2(.6f, 2.2f), stun: 18, hitstop: 5, shake: .10f, radius: .11f).Vector(StrikeVector.Upward)
            .Hit(38, 42, UtsushiMoves.Near, 6, HitLevel.Overhead, new Vector2(1.3f, .4f), stun: 22, hitstop: 7, shake: .20f, heavy: true, radius: .10f, postureMul: 1.35f).Vector(StrikeVector.HighOverhead)
            .Fx(24, 24, FxKind.Glint).Fx(15, 22, FxKind.TrailBlade).Fx(35, 43, FxKind.TrailBladeN)
            .Cue(1, FangTellCue, sound: false).Cue(24, HeavyTellCue, sound: false).Sword().Staged(4);

        /// <summary>The same two cuts run backwards: it falls first and rises after.</summary>
        public static readonly MoveDef CrescentBackwards = new MoveDef(Crescent + Turned, "Mirror Crescent", 72)
            .Key(9, CrescentHigh(), Ease.OutQuad).Key(19, CrescentHigh())
            .Key(22, CrescentFalling(), Ease.InCubic).Key(23, CrescentFalling())
            .Key(26, CrescentFallen(), Ease.InCubic)
            .Key(33, CrescentSunk(), Ease.InOutQuad).Key(39, CrescentSunk())
            .Key(42, CrescentRising(), Ease.OutExpo).Key(46, CrescentRisen(), Ease.InCubic).Key(54, CrescentRisen())
            .Key(72, Worn(), Ease.InOutQuad)
            .Travel(15, 22, .28f).Travel(36, 42, .16f).Travel(56, 68, -.26f)
            .Hit(22, 26, UtsushiMoves.Near, 6, HitLevel.Overhead, new Vector2(.6f, 0f), stun: 20, hitstop: 7, shake: .18f, heavy: true, radius: .10f, postureMul: 1.2f).Vector(StrikeVector.HighOverhead)
            .Hit(42, 46, UtsushiMoves.Far, 4, HitLevel.Mid, new Vector2(1.4f, 3.2f), stun: 22, hitstop: 6, shake: .16f, heavy: true, radius: .11f).Vector(StrikeVector.Upward)
            .Fx(4, 4, FxKind.Glint).Fx(19, 27, FxKind.TrailBladeN).Fx(39, 47, FxKind.TrailBlade)
            .Cue(1, FangTellCue, sound: false).Sword().Staged(4, heavy: true);

        // ---------------------------------------------------------------- "Borrowed Face"
        /// <summary>
        /// Borrowed Cut: its hand plucks a thread out of the air, the head tips over, and what follows is the last thing Kage did (<see cref="LastStrike"/>), as one of
        /// its own six techniques with the whole of its windup.
        /// </summary>
        public static readonly MoveDef CopyMove = new MoveDef(Copy, "Borrowed Cut", 14)
            .Key(5, SleeveUp(), Ease.OutQuad).Key(9, SleeveUp()).Key(14, Face(), Ease.InOutQuad)
            .Cue(0, FangTellCue, sound: false);

        /// <summary>Echo Step: the same gesture, but it is gone in the middle of it. A blow that comes for it goes through the ghost. Then the copy, from the mark.</summary>
        public static readonly MoveDef EchoMove = new MoveDef(Echo, "Echo Step", 26)
            .Key(6, SleeveUp(), Ease.OutQuad).Key(17, SleeveUp()).Key(26, Face(), Ease.InOutQuad)
            .Step(1, f => MarkBeside(f, 1.25f)).Step(12, StepToMark)
            .Vanish(7, 15).Invuln(4, 17).NoPush(7, 15)
            .Cue(2, BlinkMarkCue, sound: false).Accent(6, BlinkVanishCue).Accent(16, BlinkArriveCue);

        /// <summary>Its smile in his face, a knee under the ribs, and an elbow from above.</summary>
        public static readonly MoveDef FaceToFaceMove = new MoveDef(FaceToFace, "Face to Face", 84)
            .Key(7, MaskDrawnBack(), Ease.OutQuad).Key(16, MaskDrawnBack())
            .Key(19, MaskPressed(), Ease.OutQuad).Key(21, MaskPressed())
            .Key(29, KneeDrawn(), Ease.InOutQuad).Key(33, KneeDrawn())
            .Key(36, KneeDriven(), Ease.OutQuad).Key(38, KneeDriven())
            .Key(47, ElbowLifted(), Ease.InOutQuad).Key(54, ElbowLifted())
            .Key(57, ElbowDropped(), Ease.OutQuad).Key(59, ElbowDropped())
            .Key(84, Face(), Ease.InOutQuad)
            .Travel(9, 17, .16f).Travel(27, 34, .10f).Travel(46, 54, .08f).Travel(64, 80, -.32f)
            .Hit(17, 21, Mask, 3, HitLevel.High, new Vector2(.4f, 0f), stun: 19, hitstop: 5, shake: .10f, radius: .16f).Vector(StrikeVector.Thrust)
            .Hit(34, 38, Knee, 3, HitLevel.Mid, new Vector2(.4f, 0f), stun: 19, hitstop: 5, shake: .10f, radius: .16f).Vector(StrikeVector.Upward)
            .Hit(55, 59, Hand, 4, HitLevel.Overhead, new Vector2(2.6f, .3f), stun: 22, hitstop: 8, shake: .20f, heavy: true, radius: .16f, postureMul: 1.3f).Vector(StrikeVector.HighOverhead)
            .Fx(33, 39, FxKind.TrailFootN).Fx(41, 41, FxKind.Glint).Fx(54, 60, FxKind.TrailFist)
            .Cue(41, HeavyTellCue, sound: false).Staged(4);

        // ---------------------------------------------------------------- "Borrowed Blade"
        static readonly int FangFrom = Frames(JsTables.BossAbility(Fang).Windup);      // 31
        /// <summary>
        /// Stolen Fang, the signature of the second phase. The near blade glints behind its head, a spotlight falls on it, it comes in, and three cuts go
        /// down through him: the ribs, the head, and after a held breath the ankles.
        /// </summary>
        public static readonly MoveDef FangMove = new MoveDef(Fang, "Stolen Fang", FangFrom + 64)
            .Key(7, FangRaised(), Ease.OutQuad).Key(FangFrom - 3, FangRaised())
            .Key(FangFrom, FangFirst(), Ease.OutExpo).Key(FangFrom + 9, FangFirst())
            .Key(FangFrom + 12, FangSecond(), Ease.OutExpo).Key(FangFrom + 17, FangSecond())
            .Key(FangFrom + 26, UtsushiMoves.HemSunk(), Ease.InOutQuad).Key(FangFrom + 31, UtsushiMoves.HemSunk())
            .Key(FangFrom + 34, UtsushiMoves.HemCut(), Ease.OutExpo).Key(FangFrom + 46, UtsushiMoves.HemCut())
            .Key(FangFrom + 64, Worn(), Ease.InOutQuad)
            .Travel(FangFrom - 9, FangFrom, .70f).Travel(FangFrom + 6, FangFrom + 12, .14f).Travel(FangFrom + 28, FangFrom + 34, .14f).Travel(FangFrom + 48, FangFrom + 60, -.40f)
            .Hit(FangFrom, FangFrom + 3, UtsushiMoves.Far, 4, HitLevel.Mid, new Vector2(.5f, 0f), stun: 18, hitstop: 5, shake: .11f, radius: .10f).Vector(StrikeVector.Mid)
            .Hit(FangFrom + 12, FangFrom + 15, UtsushiMoves.Near, 5, HitLevel.High, new Vector2(.6f, 0f), stun: 19, hitstop: 6, shake: .13f, radius: .10f).Vector(StrikeVector.Mid)
            .Hit(FangFrom + 34, FangFrom + 38, UtsushiMoves.Both, 5, HitLevel.Low, new Vector2(1.8f, .4f), stun: 22, hitstop: 7, shake: .18f, heavy: true, radius: .10f).Vector(StrikeVector.Low)
            .Fx(FangFrom - 3, FangFrom + 4, FxKind.TrailBlade).Fx(FangFrom + 9, FangFrom + 16, FxKind.TrailBladeN)
            .Fx(FangFrom + 31, FangFrom + 39, FxKind.TrailBlade).Fx(FangFrom + 31, FangFrom + 39, FxKind.TrailBladeN).Fx(FangFrom + 34, FangFrom + 34, FxKind.Dust)
            .Cue(1, FangTellCue, sound: false).Sword().Staged(5);

        /// <summary>Reflected Cut: both blades torn out of the cross, a beat after they were struck.</summary>
        public static readonly MoveDef ReflectedMove = new MoveDef(CounterAnswer, "Reflected Cut", 60)
            .Key(7, Gathered(), Ease.OutQuad).Key(13, Gathered())
            .Key(16, Reflected(), Ease.OutExpo).Key(21, Reflected()).Key(34, Reflected())
            .Key(60, Worn(), Ease.InOutQuad)
            .Travel(9, 16, .34f).Travel(40, 54, -.24f)
            .Hit(16, 21, UtsushiMoves.Both, 8, HitLevel.Mid, new Vector2(2.1f, .5f), stun: 24, hitstop: 9, shake: .24f, knockdown: true, heavy: true, radius: .11f).Vector(StrikeVector.Mid).Crit()
            .Fx(13, 22, FxKind.TrailBlade).Fx(13, 22, FxKind.TrailBladeN)
            .Accent(0, BlinkArriveCue).Sword().Staged(3);

        /// <summary>Borrowed Counter: blades crossed before the mask. Whoever strikes into them gets Reflected Cut. Whoever waits, or takes hold of it, finds it open.</summary>
        public static readonly MoveDef CounterMove = Turning(new MoveDef(Counter, "Borrowed Counter", 56)
            .Key(5, Barred(), Ease.OutQuad).Key(32, Barred())
            .Key(40, Unbarred(), Ease.OutQuad).Key(46, Unbarred()).Key(56, Worn(), Ease.InOutQuad)
            .Cue(1, FangTellCue, sound: false).Accent(6, CounterOpenCue).Cue(33, CounterShutCue, sound: false).Sword());

        static MoveDef Turning(MoveDef stance)
        {
            stance.counterFrom = 6;
            stance.counterTo = 32;
            stance.counterFrontOnly = true;
            stance.counterAnswer = ReflectedMove;
            return stance;
        }

        /// <summary>The shove of the second phase: its back is turned, and the heel comes out behind.</summary>
        public static readonly MoveDef BackHeelMove = PushAway.Blow(new MoveDef(BackHeel, "Empty Heel", 48)
            .Key(7, HeelFolded(), Ease.OutQuad).Key(18, HeelFolded())
            .Key(21, HeelOut(), Ease.OutExpo).Key(24, HeelOut())
            .Key(48, Worn(), Ease.InOutQuad)
            .Travel(9, 17, .20f).Travel(29, 42, -.20f)
            .Fx(16, 23, FxKind.TrailFootN), 17, 23, UtsushiMoves.Leg, 8).Staged(3);

        /// <summary>Chest to chest with its back to him: an elbow, a heel down his shin, and both pommels.</summary>
        public static readonly MoveDef InsideOutMove = new MoveDef(InsideOut, "Inside Out", 80)
            .Key(7, ElbowBack(), Ease.OutQuad).Key(16, ElbowBack())
            .Key(19, ElbowIn(), Ease.OutQuad).Key(21, ElbowIn())
            .Key(29, HeelLifted(), Ease.InOutQuad).Key(33, HeelLifted())
            .Key(36, HeelRaked(), Ease.OutQuad).Key(38, HeelRaked())
            .Key(47, PommelsBack(), Ease.InOutQuad).Key(53, PommelsBack())
            .Key(56, PommelsIn(), Ease.OutQuad).Key(59, PommelsIn())
            .Key(80, Worn(), Ease.InOutQuad)
            .Travel(9, 17, .20f).Travel(27, 34, .10f).Travel(46, 54, .10f).Travel(62, 76, -.32f)
            .Hit(17, 21, Hand, 3, HitLevel.High, new Vector2(.4f, 0f), stun: 19, hitstop: 5, shake: .10f, radius: .15f).Vector(StrikeVector.Mid)
            .Hit(34, 38, Heel, 4, HitLevel.Low, new Vector2(.4f, 0f), stun: 19, hitstop: 5, shake: .10f, radius: .14f).Vector(StrikeVector.Low)
            .Hit(54, 58, Pommels, 7, HitLevel.Mid, new Vector2(2.6f, .3f), stun: 22, hitstop: 8, shake: .20f, heavy: true, radius: .15f, postureMul: 1.3f).Vector(StrikeVector.Thrust)
            .Fx(16, 22, FxKind.TrailFist).Fx(33, 39, FxKind.TrailFootN).Fx(36, 36, FxKind.Dust).Fx(53, 59, FxKind.TrailFist).Staged(4);

        // ---------------------------------------------------------------- the play
        /// <summary>How the play ends: every mask falls, the borrowed face cracks from the brow down, and it goes on one knee with nothing to say.</summary>
        public static readonly MoveDef UnmaskedMove = new MoveDef(Unmasked, "Unmasked", 124)
            .Key(8, Face()).Key(20, Clutched(), Ease.OutQuad).Key(36, Clutched())
            .Key(48, Knelt(), Ease.InCubic).Key(100, Knelt())
            .Key(124, Worn(), Ease.InOutQuad)
            .Fx(48, 48, FxKind.Dust)
            .Accent(2, MasksBreakCue).Accent(22, FaceCrackCue).Cue(48, KneelCue, sound: false).Cue(104, FadeCue, sound: false);

        /// <summary>Frames on which the opening hangs a mask in the air, the one that strikes first last.</summary>
        public static readonly int[] MasksHung = { 26, 36, 46 };

        /// <summary>
        /// Masquerade: a bow, then both arms go up like a conductor's and three masks rise on their strings. It is gone, the first one lights up, and the play
        /// follows (<see cref="Play"/>). It hurts nobody by itself, and until the last mask hangs a good blow stops it.
        /// </summary>
        public static readonly MoveDef MasqueradeMove = new MoveDef(Masquerade, "Masquerade", 72)
            .Key(8, Bowed(), Ease.InOutQuad).Key(16, Bowed())
            .Key(26, Conducting(), Ease.OutQuad).Key(64, Conducting()).Key(72, SleeveUp(), Ease.InOutQuad)
            .Armour(16, 46).Invuln(58, 71).Vanish(64, 71)
            .Fx(4, 4, FxKind.Glint)
            .Cue(4, HeavyTellCue, sound: false).Accent(MasksHung[0], MaskHangCue).Accent(MasksHung[1], MaskHangCue).Accent(MasksHung[2], MaskHangCue)
            .Accent(63, BlinkVanishCue).Then(UnmaskedMove);

        // ---------------------------------------------------------------- the phase change
        /// <summary>
        /// "Borrowed Blade" opens (<see cref="PhaseDef.enterMove"/>). It hangs there like a puppet whose strings were cut, the head goes round to the back in three jerks,
        /// and the body follows in one. Nothing stops it, and nothing hurts it until it stands. It hurts nobody.
        /// </summary>
        public static readonly MoveDef FaceTurnedMove = new MoveDef(FaceTurned, "Borrowed Blade", 88)
            .Key(10, Limp(), Ease.OutQuad).Key(18, Limp()).Key(42, Wrung(), Ease.InOutQuad).Key(48, Wrung())
            .Key(52, Worn(), Ease.OutExpo).Key(88, Worn())
            .Invuln(0, 60).Armour(0, 88)
            .Fx(52, 52, FxKind.Dust)
            .Accent(2, StringsCutCue).Accent(20, FaceTurnCue).Accent(28, FaceTurnCue).Accent(36, FaceTurnCue).Accent(52, BodyTurnCue)
            .Gust(52, new Vector2(4f, 3f), .25f).Sword();

        // ---------------------------------------------------------------- what Kage has shown it
        static ActTwoReader Reader(Fighter self) => AIInputSource.Of(self)?.Reader;

        /// <summary>Its own technique for the last thing Kage struck with. Null while it has seen nothing, or its blades are broken.</summary>
        internal static MoveDef LastStrike(Fighter self)
        {
            var his = Reader(self)?.LastAttack;
            return self.SwordBroken || his == null || (his.hits.Count == 0 && !his.HasProjectile && !his.isThrow) ? null : UtsushiMoves.Of(UtsushiMoves.KindOf(his));
        }

        static readonly Technique[] Rehearsed = { Technique.Cut, Technique.Heel, Technique.Fall };

        /// <summary>
        /// The play: the last three different techniques Kage has used, the latest first. Has he shown fewer, it fills up with its own favourites. A throw is kicked
        /// (<see cref="UtsushiMoves"/>), so it counts as a heel.
        /// </summary>
        internal static MoveDef Play(Fighter self)
        {
            var acts = new List<Technique>(3);
            void Add(Technique kind)
            {
                if (kind == Technique.Throw) kind = Technique.Heel;
                if (acts.Count < 3 && !acts.Contains(kind)) acts.Add(kind);
            }
            var seen = Reader(self)?.Recent;
            var his = self.opponent?.moves;
            if (seen != null && his != null)
                for (int i = seen.Count - 1; i >= 0 && acts.Count < 3; i--)
                    foreach (var move in his.All)
                        if (move != null && move.id == seen[i]) { Add(UtsushiMoves.KindOf(move)); break; }
            foreach (var kind in Rehearsed) Add(kind);
            return UtsushiMoves.PlayOf(acts[0], acts[1], acts[2]);
        }

        /// <summary>It gives its play late in the second phase, to a Kage who stands on his feet and is not already swinging.</summary>
        internal static bool MayPlay(Fighter self, Fighter kage) => UtsushiMoves.Reversed(self) && self.health <= .42f * self.maxHealth &&
            kage != null && kage.Grounded && !kage.IsDown && !kage.InAttackMove;

        static MoveDef WhenTurned(Fighter self, MoveDef turned) => UtsushiMoves.Reversed(self) ? turned : null;

        public static void Register()
        {
            RegisterCues();
            BlinkMove.variantFor = self => WhenTurned(self, BlinkBehind);
            CrescentMove.variantFor = self => WhenTurned(self, CrescentBackwards);
            AbilityCatalog.Register(Def(Blink, BlinkMove));
            AbilityCatalog.Register(Def(Fang, FangMove));
            Reg(Crescent, CrescentMove, 4.2, 0f, 1.95f, .55f);
            Reg(Counter, CounterMove, 5.8, 0f, 1.85f, .45f);
            PushAway.Reg(Palm, PalmMove, 1.25f);
            PushAway.Reg(BackHeel, BackHeelMove, 1.25f);
            // the AI asks these before anything else close up: every four seconds, by the phases' cooldowns. Three more in each phase share the time with them (UtsushiInside)
            Reg(FaceToFace, FaceToFaceMove, 7, 0f, CloseQuarters.Far, 1f).inside = true;
            // the longest cooldown of the second phase's strings, so it gets the most weight when it is ready: next to the three quicker ones it hardly ever came up
            var insideOut = Reg(InsideOut, InsideOutMove, 5, 0f, CloseQuarters.Far, 1f);
            (insideOut.inside, insideOut.weight) = (true, 2f);
            Reg(Masquerade, MasqueradeMove, 40, 1.4f, 6f, .5f, MayPlay).followUp = Play;

            var t = BossTuning.Current;
            CopySlot(CopyMove, t.copyCooldown, t.copyRange);
            CopySlot(EchoMove, t.echoCooldown, t.echoRange);

            var tier = ActTwoSubBossLadder.Utsushi;
            tier.Chain(Blink, Crescent, Fang);
            tier.Chain(Crescent, Fang, Blink);
            tier.Chain(Fang, Blink, Crescent);
            UtsushiInside.Register();
            // In the first phase nothing follows the crescent by itself, so that the Rehearsal can (UtsushiStyle). A miss still leaves it open
            AbilityCatalog.Get(Crescent).chainIf = ended => ended == CrescentBackwards;
            // Fang is where a string of the second phase ends, seven times in ten. The three used to lead into each other for as long as they touched him
            AbilityCatalog.Get(Fang).chainChance = _ => .3f;
        }

        static readonly MoveDef PalmMove = PushAway.Palm(Palm, "Empty Palm", Face, 9).Cue(1, FangTellCue, sound: false).Staged(3);

        static void CopySlot(MoveDef tell, int cooldown, float range)
        {
            AbilityCatalog.Register(new AbilityDef { id = tell.id, move = tell, cooldownFrames = cooldown,
                range = new Vector2(0f, range), followUp = LastStrike, when = (_, _) => false }); // style only
        }
    }
}
