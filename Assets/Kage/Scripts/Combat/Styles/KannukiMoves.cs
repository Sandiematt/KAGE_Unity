using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Kannuki, the gatebolt tonfa (docs/weapon-moves/kannuki.md): two iron bars that lie along the forearms, and a man who walks in behind them. Wing Chun and Muay Thai at arm's length: every blow is
    /// short, comes with a step, and leads into the next on whatever button is pressed. The Weapon button turns a bar out, Punch strikes with the short ends, Kick with shin, sole and knee.
    /// <para>
    /// Gate Lock: a guard, a parry, or the three blows of the string landed one after the other open <see cref="OpenedGate"/> for <see cref="KannukiStyle.GateFrames"/> frames. The next Kick or Special
    /// on the ground is that kick, out of a blow that landed as well (Fighter.Kannuki.cs keeps the window).
    /// </para>
    /// <para>
    /// The poses are taken from the drawings (Tools/kage_combat/characters/kage_kannuki.py), where the frames and windows stand once more: change both. <c>Blade</c> is the bar in the rear hand,
    /// <c>BladeN</c> the one in the lead hand. The steps (<see cref="Way"/>) are over as the blow lands, and then follow the standing foot.
    /// </para>
    /// </summary>
    public sealed class KannukiMoves : StyledMoves
    {
        public const string JabId = "kannuki.jab", ElbowId = "kannuki.elbow", SwingId = "kannuki.swing";

        // the string, the Weapon button with a direction, the Special, the short ends (Punch) and the legs (Kick)
        public readonly MoveDef jab, elbow, swing;
        public readonly MoveDef step, guard, answer, low, lift, drop, breaker;
        public readonly MoveDef check, hook, duck, drive, pound, airCheck;
        public readonly MoveDef snap, turn, shove, knee, sweep, airKick, turningKick;

        readonly TwinMoves _family;

        static readonly HitPoint[] LeadFist = { HitPoint.Fist }, RearFist = { HitPoint.FistF }, BothFists = { HitPoint.Fist, HitPoint.FistF };
        static readonly HitPoint[] RearBar = { HitPoint.Blade }, LeadBar = { HitPoint.BladeN }, BothBars = { HitPoint.Blade, HitPoint.BladeN };
        static readonly HitPoint[] Boot = { HitPoint.FootF, HitPoint.ShinF }, Knee = { HitPoint.ShinF };

        /// <summary>The height of the hips and the lean, the two feet, then the lead hand with the angle of its bar and the rear hand with its own. ahead: how far the hips go out over the feet.</summary>
        static Pose P(float hip, float lean, float front, float back, float nx, float ny, float bladeN, float fx, float fy, float blade, float ahead = 0f) =>
            new Pose().Dual().Hip(ahead, hip, lean * 0.3f).Chest(lean * 0.7f).Head(lean * -0.8f).Feet(front, back).HandN(nx, ny).BladeN(bladeN).HandF(fx, fy).Blade(blade);

        /// <summary>The stance: low and forward, the lead forearm upright, the rear fist before the breast, both bars folded.</summary>
        static Pose Rest() => P(-0.08f, -14, 0.43f, -0.44f, 0.66f, 1.57f, -83, 0.14f, 1.26f, -122);

        // ===================== THE OPENED GATE =====================
        /// <summary>What the lock opens: the sole of the rear foot with all of him behind it. A light blow does not stop it and a guard does not hold it. No button plays it unless the lock is primed. It takes a foe in the air as well.</summary>
        public static readonly MoveDef OpenedGate = Way(new MoveDef("kannuki.kick", "Opened Gate", 30)
            .Key(4, P(-0.03f, 13, 0.41f, 0.61f, 0.49f, 1.36f, -132, 0.36f, 1.16f, -151).FootF(0.61f, 1.03f, -20f))
            .Key(8, P(-0.05f, 54, -0.05f, 1.03f, -0.12f, 1.11f, 159, -0.53f, 0.63f, -146, 0.6f).FootF(1.37f, 1.54f, 100f), Ease.OutCubic)
            .Key(9, P(-0.02f, 67, -0.15f, 1.04f, -0.18f, 1.15f, 159, -0.67f, 0.61f, -148, 0.6f).FootF(1.39f, 1.5f, 100f), Ease.Linear)
            .Key(10, P(-0.01f, 73, -0.2f, 1.04f, -0.47f, 1.22f, 157, -0.81f, 0.68f, -151, 0.6f).FootF(1.42f, 1.4f, 100f), Ease.Linear)
            .Key(13, P(-0.01f, 71, -0.1f, 0.99f, -0.17f, 1.44f, 174, -0.54f, 0.94f, -141).FootF(0.99f, 1.19f, -20f))
            .Key(17, P(-0.05f, 45, 0.15f, 0.74f, 0.33f, 1.36f, -133, 0.14f, 1.34f, -127).FootF(0.74f, 1, -20f))
            .Key(22, P(0.02f, -10, 0.39f, 0, -0.41f, 0.86f, 42, 0.39f, 1.51f, -115))
            .Key(30, Rest(), Ease.InOutQuad)
            .Hit(8, 10, Boot, 14, HitLevel.Mid, new Vector2(4.8f, 1.7f), stun: 28, hitstop: 9, shake: 0.26f, knockdown: true, heavy: true, radius: 0.3f, postureMul: 2f).Unguardable()
            .Armour(1, 10).Fx(7, 11, FxKind.TrailFootF).Fx(8, 8, FxKind.Dust).Cancel(14).Step(0, f => f.SpendGate()), 45, 104, 184, 275, 366, 446, 505, 550, 649, 699, 697);

        public KannukiMoves(TwinMoves family) : base(family)
        {
            _family = family;

            // ===================== THE STRING (Weapon) =====================
            // 1: the lead bar flicked out along the arm. 5 / 2 / 11
            jab = Way(new MoveDef(JabId, "Bolt Jab", 17)
                .Key(3, P(-0.02f, 7, 0.48f, -0.53f, 0.28f, 1.32f, -129, 0.2f, 1.34f, -105))
                .Key(5, P(-0.07f, -12, 0.42f, -0.59f, 0.81f, 1.27f, -2, 0.22f, 1.15f, -155), Ease.OutCubic)
                .Key(6, P(-0.07f, -14, 0.42f, -0.59f, 0.84f, 1.25f, -4, 0.21f, 1.13f, -163), Ease.Linear)
                .Key(7, P(-0.08f, -10, 0.42f, -0.6f, 0.73f, 1.23f, -10, 0.24f, 1.14f, -166))
                .Key(11, P(-0.02f, -8, 0.49f, -0.63f, 0.54f, 1.04f, -128, 0.29f, 1.19f, -170))
                .Key(17, Rest(), Ease.InOutQuad)
                .Hit(5, 6, LeadBar, 4, HitLevel.High, new Vector2(0.7f, 0f), stun: 16, hitstop: 4, shake: 0.05f, radius: 0.09f).Vector(StrikeVector.Thrust)
                .Fx(4, 7, FxKind.TrailBladeN).Sword().Cancel(8), 59, 131, 209, 281, 340, 348, 357);

            // 2: the rear foot comes through and the elbow rises over it, the end of the folded bar first
            elbow = Way(new MoveDef(ElbowId, "Rear Elbow", 21)
                .Key(3, P(-0.3f, -1, -0.59f, 0.88f, 0.25f, 0.93f, -170, 0.3f, 1.14f, -77))
                .Key(6, P(-0.32f, 6, -0.31f, 0.62f, 0.08f, 0.82f, -169, 0.04f, 1.22f, 15), Ease.OutCubic)
                .Key(7, P(-0.31f, 9, -0.35f, 0.6f, 0.08f, 0.84f, -162, 0.01f, 1.21f, 16), Ease.Linear)
                .Key(10, P(-0.26f, 4, -0.27f, 0.48f, 0.14f, 0.84f, -173, 0.01f, 1.08f, 30))
                .Key(16, P(-0.09f, -8, 0.55f, -0.58f, 0.49f, 0.85f, 172, -0.17f, 0.96f, 105))
                .Key(21, Rest(), Ease.InOutQuad)
                .Hit(6, 7, RearBar, 5, HitLevel.High, new Vector2(0.8f, 0f), stun: 18, hitstop: 4, shake: 0.08f, radius: 0.17f).Segment(0.3f, 1f)
                .Fx(5, 8, FxKind.TrailBlade).Sword().Cancel(9), 71, 166, 226, 237, 284, 500, 524, 559);

            // 3: a whole stride behind the rear bar, which goes round its handle and lands with the foot. The foe stays on his feet: this is what the lock is for
            swing = Way(new MoveDef(SwingId, "Gate Swing", 30)
                .Key(4, P(-0.01f, 7, -0.2f, 0.18f, -0.22f, 1.31f, -64, -0.46f, 1.26f, 134))
                .Key(7, P(-0.09f, -1, -0.52f, 0.57f, -0.62f, 0.88f, 44, -0.1f, 1.33f, -28))
                .Key(9, P(-0.15f, -9, -0.69f, 0.62f, -0.61f, 0.77f, 65, 0.44f, 1.13f, -10), Ease.OutCubic)
                .Key(10, P(-0.18f, -11, -0.73f, 0.6f, -0.59f, 0.76f, 63, 0.53f, 1.03f, -9), Ease.Linear)
                .Key(11, P(-0.18f, -13, -0.77f, 0.57f, -0.57f, 0.77f, 63, 0.57f, 0.97f, -17), Ease.Linear)
                .Key(14, P(-0.12f, -16, -0.72f, 0.46f, -0.42f, 0.75f, 86, 0.51f, 0.95f, -100).FootN(-0.72f, 0.28f, -20f))
                .Key(19, P(0.09f, -10, -0.17f, 0.05f, 0.15f, 0.81f, 133, 0.17f, 1.18f, -169))
                .Key(24, P(-0.1f, -9, 0.59f, -0.66f, 0.57f, 0.93f, -167, -0.14f, 1.03f, 136))
                .Key(30, Rest(), Ease.InOutQuad)
                .Hit(9, 11, RearBar, 9, HitLevel.Mid, new Vector2(1.5f, 0f), stun: 30, hitstop: 6, shake: 0.16f, heavy: true, radius: 0.1f, postureMul: 1.3f)
                .Fx(7, 14, FxKind.TrailBlade).Fx(9, 9, FxKind.Dust).Sword().Cancel(13), 44, 103, 183, 279, 381, 477, 557, 616, 660);

            // ===================== WEAPON AND A DIRECTION =====================
            // forward: the long low lunge, and the elbow the rear foot brings with it
            step = Way(new MoveDef("kannuki.step", "Gate Step", 25)
                .Key(4, P(-0.13f, -7, 0.69f, -0.68f, 0.61f, 0.85f, -139, 0.16f, 1.02f, -161).FootN(0.69f, 0.25f, -20f))
                .Key(7, P(-0.21f, -17, 0.57f, -0.86f, 0.76f, 0.77f, -37, 0.3f, 0.98f, -158))
                .Key(9, P(-0.19f, -22, 0.4f, -0.86f, 0.73f, 0.74f, -17, 0.27f, 0.89f, 174), Ease.OutCubic)
                .Key(10, P(-0.17f, -24, 0.33f, -0.81f, 0.72f, 0.76f, -17, 0.23f, 0.86f, 161), Ease.Linear)
                .Key(14, P(-0.12f, -19, 0.26f, -0.68f, 0.71f, 0.87f, -21, 0.11f, 0.9f, 147))
                .Key(19, P(-0.08f, -11, 0.56f, -0.67f, 0.52f, 0.82f, 171, -0.14f, 1.04f, 130))
                .Key(25, Rest(), Ease.InOutQuad)
                .Hit(9, 10, LeadBar, 7, HitLevel.Mid, new Vector2(1.1f, 0f), stun: 22, hitstop: 5, shake: 0.12f, radius: 0.1f, postureMul: 1.3f).Vector(StrikeVector.Thrust)
                .Armour(3, 8).Fx(2, 2, FxKind.Dust).Fx(8, 12, FxKind.TrailBladeN).Fx(4, 8, FxKind.AfterImage).Sword().Cancel(12), 49, 117, 208, 317, 433, 542, 633, 701, 750, 813, 882);

            // back: the cross guard. Any blow from the front that a guard could hold is stopped on it, and elbow and bar answer at once
            answer = Way(new MoveDef("kannuki.answer", "Crossbar Elbow", 29)
                .Key(2, P(-0.14f, -2, -0.66f, 0.42f, 0.33f, 1.27f, -156, -0.04f, 0.43f, 108))
                .Key(4, P(-0.11f, -1, -0.65f, 0.33f, 0.1f, 1.11f, -150, 0.51f, 1.36f, -126), Ease.OutCubic)
                .Key(5, P(-0.09f, -2, -0.66f, 0.32f, 0.01f, 1.1f, -130, 0.25f, 1.61f, -63), Ease.Linear)
                .Key(8, P(-0.15f, -5, -0.71f, 0.31f, -0.22f, 0.97f, 4, 0.06f, 1.38f, -71))
                .Key(11, P(-0.14f, -12, -0.54f, 0.5f, 0.02f, 1.05f, 174, 0.27f, 1.05f, -11), Ease.OutCubic)
                .Key(13, P(-0.14f, -13, -0.47f, 0.46f, 0.31f, 1.07f, 154, 0.21f, 1.03f, -20), Ease.Linear)
                .Key(17, P(-0.04f, -9, -0.16f, 0.15f, 0.27f, 1.13f, 99, 0.09f, 1.14f, 130))
                .Key(22, P(-0.04f, -9, 0.44f, -0.49f, 0.5f, 0.93f, 158, -0.09f, 1.1f, 163))
                .Key(29, Rest(), Ease.InOutQuad)
                .Hit(4, 5, RearBar, 4, HitLevel.High, new Vector2(0.2f, 0f), stun: 20, hitstop: 5, shake: 0.12f, heavy: true, radius: 0.15f, postureMul: 1.4f).Segment(0.3f, 1f)
                .Hit(11, 13, RearBar, 6, HitLevel.Mid, new Vector2(1.2f, 0f), stun: 26, hitstop: 6, shake: 0.16f, heavy: true, radius: 0.1f, postureMul: 1.4f)
                .Fx(3, 6, FxKind.TrailBlade).Fx(9, 14, FxKind.TrailBlade).Sword().Cancel(15).Step(0, f => f.PrimeGate()), 19, 47, 88, 140, 140, 158, 202, 260, 318, 362, 380, 369, 424, 515);
            guard = new MoveDef("kannuki.guard", "Cross Guard", 28)
                .Key(3, P(0.03f, 3, 0.24f, -0.26f, 0.51f, 1.6f, -93, 0.06f, 1.53f, -90))
                .Key(7, P(-0.12f, -12, 0.27f, 0.07f, 0.41f, 1.35f, -114, 0.01f, 1.29f, -48))
                .Key(12, P(-0.16f, -15, 0.28f, 0.07f, 0.44f, 1.3f, -116, 0.03f, 1.24f, -46))
                .Key(18, P(-0.08f, -13, 0.24f, 0.03f, 0.61f, 1.47f, -103, 0.11f, 1.38f, -76))
                .Key(23, P(0.05f, -1, 0.19f, -0.31f, 0.53f, 1.71f, -86, 0.07f, 1.42f, -122))
                .Key(28, Rest(), Ease.InOutQuad)
                .Fx(3, 3, FxKind.Glint).Sword();
            (guard.counterFrom, guard.counterTo, guard.counterFrontOnly, guard.counterAnswer) = (2, 18, true, answer);
            guard.counterWhen = blow => !blow.w.unguardable;

            // down: round on the front foot, and the rear bar goes through at the shins
            low = Way(new MoveDef("kannuki.low", "Threshold Spin", 29)
                .Key(4, P(0.05f, -19, -0.28f, 0.03f, 0.13f, 1.25f, 167, -0.05f, 1.67f, -122).FootF(0.03f, 0.46f, -20f))
                .Key(7, P(-0.09f, -22, -0.57f, 0.39f, -0.36f, 0.81f, 89, 0.26f, 0.95f, -40))
                .Key(9, P(-0.15f, -41, -0.55f, 0.45f, -0.56f, 1.04f, 49, 0.48f, 0.65f, -31), Ease.OutCubic)
                .Key(10, P(-0.14f, -51, -0.56f, 0.45f, -0.55f, 1.23f, 26, 0.43f, 0.65f, -34), Ease.Linear)
                .Key(13, P(-0.09f, -49, -0.56f, 0.44f, -0.52f, 1.34f, 9, 0.1f, 1.22f, -71))
                .Key(18, P(0.01f, -28, -0.38f, 0.41f, -0.41f, 1.11f, 46, -0.11f, 1.44f, -116))
                .Key(23, P(0.04f, -11, 0.16f, 0.11f, 0.51f, 0.94f, 167, -0.13f, 1.29f, 116))
                .Key(29, Rest(), Ease.InOutQuad)
                .Hit(9, 10, RearBar, 6, HitLevel.Low, new Vector2(0.3f, 4.6f), stun: 20, hitstop: 5, shake: 0.1f, knockdown: true, otg: true, radius: 0.11f)
                .Fx(7, 14, FxKind.TrailBlade).Fx(9, 9, FxKind.Dust).Sword().Cancel(12), 22, 53, 94, 144, 196, 246, 287, 318, 340, 347);

            // up: the rear bar from under his hip to over his head
            lift = Way(new MoveDef("kannuki.lift", "Rising Bolt", 29)
                .Key(4, P(0.03f, -17, 0.07f, -0.11f, -0.53f, 1.69f, 0, -0.47f, 0.85f, -112))
                .Key(6, P(0.03f, -12, 0.02f, 0.07f, -0.68f, 1.31f, 37, -0.06f, 0.63f, -85))
                .Key(8, P(-0.01f, -1, -0.09f, 0.39f, -0.61f, 0.93f, 59, 0.79f, 1.05f, -16), Ease.OutCubic)
                .Key(9, P(-0.03f, 4, -0.16f, 0.46f, -0.6f, 0.89f, 54, 0.8f, 1.42f, 6), Ease.Linear)
                .Key(10, P(-0.07f, 10, -0.31f, 0.53f, -0.6f, 0.85f, 37, 0.39f, 1.76f, 40), Ease.Linear)
                .Key(11, P(-0.08f, 10, -0.38f, 0.52f, -0.59f, 0.83f, 37, 0.17f, 1.7f, 52), Ease.Linear)
                .Key(15, P(-0.06f, 19, -0.68f, 0.37f, -0.29f, 0.58f, 68, -0.51f, 1.46f, 88))
                .Key(20, P(-0.03f, 10, -0.24f, -0.14f, 0.16f, 0.7f, 84, -0.74f, 1.03f, 128))
                .Key(29, Rest(), Ease.InOutQuad)
                .Hit(8, 11, RearBar, 8, HitLevel.Mid, new Vector2(0.5f, 7.6f), stun: 24, hitstop: 6, shake: 0.15f, launch: true, heavy: true, radius: 0.12f).Vector(StrikeVector.Upward)
                .Fx(6, 13, FxKind.TrailBlade).Sword().JumpCancel(13).Cancel(13), 29, 68, 120, 180, 240, 292, 331, 360, 430, 565, 574, 613, 613, 613, 728, 728, 762);

            // in the air: both bars from over his head to under his knees
            drop = new MoveDef("kannuki.drop", "Double Drop", 26)
                .Key(4, P(-0.34f, -11, 0.14f, 0.2f, -0.02f, 1.4f, 158, -0.08f, 1.41f, 150))
                .Key(7, P(-0.28f, -36, 0.25f, 0.12f, 0.89f, 1.13f, 23, 0.63f, 0.99f, 15), Ease.OutCubic)
                .Key(8, P(-0.25f, -39, 0.27f, 0.11f, 0.92f, 0.98f, 3, 0.63f, 0.9f, -6), Ease.Linear)
                .Key(10, P(-0.21f, -44, 0.3f, 0.1f, 0.89f, 0.75f, -22, 0.57f, 0.78f, -32), Ease.Linear)
                .Key(11, P(-0.19f, -44, 0.31f, 0.09f, 0.89f, 0.75f, -26, 0.57f, 0.79f, -37), Ease.Linear)
                .Key(13, P(-0.15f, -44, 0.32f, 0.09f, 0.87f, 0.74f, -32, 0.55f, 0.81f, -44).FootN(0.32f, 0.25f, -20f))
                .Key(18, P(0.05f, -29, 0.24f, 0.07f, 0.82f, 1.42f, -85, 0.44f, 1.18f, -118))
                .Key(26, Rest(), Ease.InOutQuad)
                .Hit(7, 11, BothBars, 8, HitLevel.Overhead, new Vector2(1.0f, -2.0f), stun: 20, hitstop: 6, shake: 0.14f, knockdown: true, heavy: true, radius: 0.16f)
                .Fx(6, 13, FxKind.TrailBlade).Fx(6, 13, FxKind.TrailBladeN).Sword().Air();

            // the Special: a knee that throws the foe up, and both bars down on him
            breaker = Way(new MoveDef("kannuki.breaker", "Falling Bolts", 34)
                .Key(3, P(0.12f, 8, -0.02f, 0.03f, 0.3f, 1.48f, -141, 0.39f, 1.5f, -145))
                .Key(6, P(0.22f, 9, -0.3f, -0.05f, 0.27f, 1.48f, -162, 0.36f, 1.66f, -149))
                .Key(8, P(0.23f, 3, -0.52f, 0.23f, 0.07f, 1.33f, 161, -0.01f, 1.35f, 116, 0.26f).FootN(-0.52f, 0.31f, -20f).LegF(128, -90), Ease.OutCubic)
                .Key(9, P(0.27f, -2, -0.48f, 0.33f, -0.21f, 1.28f, 137, -0.45f, 1.13f, 119, 0.37f).FootN(-0.48f, 0.37f, -20f).LegF(140, -90), Ease.Linear)
                .Key(12, P(0.43f, -30, 0.06f, 0, 0.66f, 1.14f, 49, -0.07f, 1.61f, 81).FootN(0.06f, 0.35f, -20f).FootF(0, 0.87f, -20f))
                .Key(16, P(-0.06f, -46, 0.12f, 0.02f, 0.63f, 0.47f, -29, 0.13f, 0.94f, -5))
                .Key(18, P(-0.23f, -52, 0.07f, -0.03f, 0.58f, 0.24f, -49, 0.19f, 0.67f, -33), Ease.OutCubic)
                .Key(19, P(-0.27f, -56, 0.04f, -0.07f, 0.53f, 0.16f, -53, 0.21f, 0.59f, -37), Ease.Linear)
                .Key(20, P(-0.23f, -52, 0.07f, -0.16f, 0.51f, 0.23f, -46, 0.19f, 0.65f, -30), Ease.Linear)
                .Key(24, P(-0.08f, -21, 0.42f, -0.55f, 0.53f, 0.71f, -169, -0.05f, 1.01f, 168))
                .Key(29, P(-0.09f, -10, 0.56f, -0.61f, 0.66f, 1.11f, -134, -0.06f, 1.07f, 169))
                .Key(34, Rest(), Ease.InOutQuad)
                .Hit(8, 9, Knee, 5, HitLevel.Mid, new Vector2(0.9f, 5.6f), stun: 26, hitstop: 5, shake: 0.14f, launch: true, heavy: true, radius: 0.17f).Vector(StrikeVector.Upward)
                .Hit(18, 20, BothBars, 12, HitLevel.Overhead, new Vector2(2.2f, -5f), stun: 28, hitstop: 8, shake: 0.26f, knockdown: true, otg: true, heavy: true, radius: 0.15f, postureMul: 1.6f)
                .Armour(3, 9).Fx(2, 2, FxKind.Dust).Fx(4, 8, FxKind.AfterImage).Fx(16, 21, FxKind.TrailBlade).Fx(16, 21, FxKind.TrailBladeN).Fx(18, 18, FxKind.Dust).Sword().Cancel(23), 50, 118, 207, 310, 413, 502, 570, 620, 620, 634, 673, 729, 795, 865, 931, 987, 1026, 1040, 1075);
            breaker.meterCost = SpecialCost;

            // ===================== THE SHORT ENDS (Punch) =====================
            check = Way(new MoveDef("kannuki.check", "Short End", 15)
                .Key(3, P(-0.01f, 1, 0.38f, -0.31f, 0.25f, 1.47f, -98, 0.25f, 1.22f, -133))
                .Key(5, P(-0.1f, -13, 0.36f, -0.26f, 0.25f, 1.31f, -131, 0.85f, 1.08f, -171), Ease.OutCubic)
                .Key(6, P(-0.1f, -14, 0.36f, -0.26f, 0.26f, 1.3f, -132, 0.87f, 1.05f, -174), Ease.Linear)
                .Key(7, P(-0.09f, -11, 0.35f, -0.26f, 0.25f, 1.32f, -127, 0.82f, 1.01f, -179))
                .Key(10, P(-0.01f, -7, 0.36f, -0.3f, 0.29f, 1.42f, -112, 0.36f, 1.12f, -160))
                .Key(15, Rest(), Ease.InOutQuad)
                .Hit(5, 6, RearFist, 3, HitLevel.High, new Vector2(0.6f, 0f), stun: 15, hitstop: 4, shake: 0.04f, radius: 0.1f)
                .Fx(4, 7, FxKind.TrailFist).Cancel(8), 63, 138, 222, 297, 360, 359, 366);

            // up under the chin with the lead one
            hook = Way(new MoveDef("kannuki.hook", "Rising Short End", 19)
                .Key(3, P(-0.06f, -8, 0.4f, -0.45f, 0.06f, 0.58f, 140, 0.1f, 1.05f, 168))
                .Key(6, P(-0.09f, 2, 0.27f, -0.55f, 0.6f, 1.37f, 65, -0.15f, 1.11f, -156, 0.1f), Ease.OutCubic)
                .Key(7, P(-0.08f, 0, 0.24f, -0.59f, 0.26f, 1.73f, 65, -0.55f, 0.77f, 38), Ease.Linear)
                .Key(10, P(-0.03f, -5, 0.26f, -0.68f, -0.24f, 1.63f, -5, -0.49f, 0.77f, 47))
                .Key(15, P(-0.08f, -8, 0.57f, -0.69f, 0.57f, 1.08f, -128, -0.24f, 1.05f, 96))
                .Key(19, Rest(), Ease.InOutQuad)
                .Hit(6, 7, LeadFist, 4, HitLevel.High, new Vector2(0.8f, 0f), stun: 18, hitstop: 4, shake: 0.07f, radius: 0.13f).Vector(StrikeVector.Upward)
                .Fx(5, 8, FxKind.TrailFist).Cancel(9), 47, 107, 180, 253, 313, 360, 388, 415);

            // out of a squat under a high blow
            duck = Way(new MoveDef("kannuki.duck", "Low Short End", 16)
                .Key(3, P(-0.41f, -8, 0.04f, 0.13f, 0.13f, 1.06f, -9, -0.17f, 0.07f, 107).FootF(0.13f, 0.26f, -20f))
                .Key(5, P(-0.29f, -26, 0.08f, 0.19f, 0.66f, 1.05f, 65, -0.29f, 0.39f, 83, 0.02f), Ease.OutCubic)
                .Key(6, P(-0.26f, -26, 0.11f, 0.17f, 0.67f, 1.08f, 65, -0.33f, 0.49f, 79, 0.02f), Ease.Linear)
                .Key(7, P(-0.2f, -26, 0.17f, 0.03f, 0.86f, 1.12f, -148, -0.42f, 0.68f, 58))
                .Key(11, P(-0.03f, -27, 0.27f, -0.33f, 0.71f, 1.06f, -175, -0.05f, 1.08f, 85))
                .Key(16, Rest(), Ease.InOutQuad)
                .Hit(5, 6, LeadFist, 3, HitLevel.Mid, new Vector2(0.6f, 0f), stun: 15, hitstop: 4, shake: 0.03f, radius: 0.11f)
                .Fx(4, 7, FxKind.TrailFist).Cancel(8), 52, 115, 185, 248, 300, 273, 206);

            // the longest line he has: rear foot, back, shoulder and bar
            drive = Way(new MoveDef("kannuki.drive", "Long Bolt", 22)
                .Key(3, P(-0.06f, 6, 0.33f, -0.59f, 0.64f, 1.12f, -145, -0.25f, 1.29f, -149))
                .Key(6, P(-0.05f, -11, 0.43f, -0.56f, 0.41f, 1.28f, -109, 0.1f, 1.43f, -143))
                .Key(8, P(-0.06f, -18, 0.45f, -0.53f, 0.35f, 1.2f, -138, 0.57f, 1.12f, -10), Ease.OutCubic)
                .Key(9, P(-0.06f, -18, 0.44f, -0.53f, 0.35f, 1.17f, -142, 0.59f, 1.13f, -11), Ease.Linear)
                .Key(10, P(-0.07f, -18, 0.43f, -0.53f, 0.36f, 1.16f, -141, 0.6f, 1.16f, -14), Ease.Linear)
                .Key(13, P(-0.04f, -16, 0.4f, -0.55f, 0.42f, 1.17f, -137, 0.36f, 1.18f, -32))
                .Key(17, P(-0.01f, -14, 0.4f, -0.52f, 0.61f, 1.08f, -145, 0.26f, 1.33f, -127))
                .Key(22, Rest(), Ease.InOutQuad)
                .Hit(8, 10, RearBar, 5, HitLevel.Mid, new Vector2(1.2f, 0f), stun: 19, hitstop: 5, shake: 0.08f, radius: 0.09f).Vector(StrikeVector.Thrust)
                .Fx(6, 11, FxKind.TrailBlade).Fx(3, 3, FxKind.Dust).Sword().Cancel(12), 36, 85, 150, 225, 300, 365, 414, 450, 456, 468, 476);

            pound = Way(new MoveDef("kannuki.pound", "Double Pound", 20)
                .Key(4, P(0.07f, 7, 0.47f, -0.37f, 0.33f, 1.94f, -54, -0.52f, 2, -79))
                .Key(6, P(0.01f, -12, 0.53f, -0.37f, 0.57f, 1.72f, -90, 0.01f, 1.74f, -113))
                .Key(8, P(-0.38f, -67, 0.55f, -0.41f, 0.24f, 0.08f, 65, 0.41f, 0.31f, 130), Ease.OutCubic)
                .Key(10, P(-0.36f, -67, 0.55f, -0.39f, 0.24f, 0.09f, 65, 0.43f, 0.34f, 132), Ease.Linear)
                .Key(12, P(-0.29f, -58, 0.55f, -0.41f, 0.35f, 0.19f, 144, 0.43f, 0.44f, 129))
                .Key(15, P(0.04f, -13, 0.36f, -0.46f, 0.38f, 0.72f, 131, 0.22f, 0.99f, 142))
                .Key(20, Rest(), Ease.InOutQuad)
                .Hit(8, 10, BothFists, 5, HitLevel.Mid, new Vector2(0.3f, 0.6f), stun: 18, hitstop: 5, shake: 0.12f, otg: true, radius: 0.16f)
                .Fx(8, 8, FxKind.Dust).Cancel(12), 28, 66, 117, 175, 233, 284, 322, 350, 346, 337, 356);

            airCheck = new MoveDef("kannuki.airCheck", "Air Short End", 16)
                .Key(2, P(-0.03f, 9, 0.31f, 0.32f, 0.5f, 1.73f, -68, -0.2f, 1.74f, -52))
                .Key(5, P(0, -8, -0.04f, 0.3f, 0.3f, 1.51f, -102, 0.57f, 1.28f, 173).FootF(0.3f, 0.38f, -20f), Ease.OutCubic)
                .Key(7, P(0, -8, -0.04f, 0.32f, 0.3f, 1.48f, -105, 0.56f, 1.19f, 165).FootF(0.32f, 0.37f, -20f), Ease.Linear)
                .Key(9, P(0.01f, -10, -0.01f, 0.33f, 0.3f, 1.47f, -107, 0.54f, 1.15f, 160).FootF(0.33f, 0.38f, -20f), Ease.Linear)
                .Key(12, P(0.07f, -23, 0.14f, 0.27f, 0.36f, 1.6f, -104, 0.59f, 1.12f, -179))
                .Key(16, Rest(), Ease.InOutQuad)
                .Hit(5, 9, RearFist, 3, HitLevel.Overhead, new Vector2(1.0f, 0.4f), stun: 14, hitstop: 4, shake: 0.05f, radius: 0.11f)
                .Air();

            // ===================== THE LEGS (Kick) =====================
            // the shin into the thigh. The leg is thicker than it is drawn: at full stretch the boot is past whoever stands against him
            snap = Way(new MoveDef("kannuki.snap", "Gate Post", 18)
                .Key(3, P(0.08f, 20, 0.12f, -0.22f, 0.07f, 1.1f, 172, 0.66f, 1.3f, 179).FootF(-0.22f, 0.63f, -20f))
                .Key(6, P(0.05f, 28, -0.06f, 0.92f, 0.21f, 1.1f, -158, 0.13f, 1.26f, 144, 0.46f).FootF(1.26f, 0.38f, 100f), Ease.OutCubic)
                .Key(7, P(0.03f, 32, -0.11f, 1.01f, 0.15f, 1.05f, -151, 0.05f, 1.25f, 129, 0.55f).FootF(1.34f, 0.34f, 100f), Ease.Linear)
                .Key(9, P(0.04f, 39, -0.07f, 0.88f, 0.21f, 0.88f, -153, 0.09f, 1.24f, 162).FootF(0.88f, 0.63f, -20f))
                .Key(13, P(0.04f, 15, 0.23f, 0.03f, 0.21f, 1.17f, -155, 0.24f, 1.33f, -134).FootF(0.03f, 0.32f, -20f))
                .Key(18, Rest(), Ease.InOutQuad)
                .Hit(6, 7, Boot, 3, HitLevel.Mid, new Vector2(0.6f, 0f), stun: 17, hitstop: 4, shake: 0.06f, radius: 0.18f)
                .Fx(5, 8, FxKind.TrailFootF).Cancel(9), 42, 95, 160, 225, 278, 320, 374, 333);

            // and over the shoulder
            turn = Way(new MoveDef("kannuki.turn", "Over the Lintel", 21)
                .Key(3, P(0.06f, 24, 0.14f, -0.18f, -0.42f, 1.02f, 93, 0.31f, 1.57f, -146).FootF(-0.18f, 0.47f, -20f))
                .Key(5, P(0.11f, 34, 0.05f, 0.07f, -0.19f, 1.02f, 167, 0.52f, 1.77f, -143).FootF(0.07f, 0.75f, -20f))
                .Key(7, P(0.12f, 49, -0.14f, 0.98f, 0.21f, 1.11f, -156, 0.13f, 1.56f, -157, 0.6f).FootF(1.32f, 1.65f, 100f), Ease.OutCubic)
                .Key(8, P(0.12f, 59, -0.2f, 1, 0.16f, 1.15f, -135, 0.02f, 1.44f, 171, 0.6f).FootF(1.34f, 1.64f, 100f), Ease.Linear)
                .Key(10, P(0.11f, 72, -0.22f, 0.97f, 0.22f, 0.84f, -143, 0.31f, 1.56f, -165).FootF(0.97f, 1.39f, -20f))
                .Key(15, P(0.1f, 32, -0.03f, 0.15f, 0.09f, 1.17f, -145, 0.11f, 1.25f, 142).FootF(0.15f, 0.47f, -20f))
                .Key(21, Rest(), Ease.InOutQuad)
                .Hit(7, 8, Boot, 4, HitLevel.High, new Vector2(0.9f, 0.2f), stun: 19, hitstop: 5, shake: 0.08f, radius: 0.19f)
                .Fx(6, 9, FxKind.TrailFootF).Cancel(10), 35, 80, 138, 202, 260, 305, 340, 393, 419);

            shove = Way(new MoveDef("kannuki.shove", "Shove Kick", 21)
                .Key(3, P(0.1f, 17, 0.16f, -0.19f, 0.09f, 1.04f, 165, 0.37f, 1.37f, -169).FootF(-0.19f, 0.43f, -20f))
                .Key(5, P(0.16f, 22, 0.05f, 0.09f, 0.31f, 1.12f, -171, 0.32f, 1.34f, 174).FootF(0.09f, 0.66f, -20f))
                .Key(7, P(0.12f, 33, -0.24f, 1.09f, 0.33f, 1.39f, -120, -0.25f, 1.07f, 126, 0.6f).FootF(1.51f, 1.36f, 100f), Ease.OutCubic)
                .Key(9, P(0.11f, 41, -0.25f, 1.08f, 0.22f, 1.21f, -134, -0.02f, 1.22f, 133, 0.6f).FootF(1.5f, 1.36f, 100f), Ease.Linear)
                .Key(11, P(0.1f, 45, -0.21f, 0.92f, 0.32f, 1.01f, -135, 0.04f, 1.2f, 159).FootF(0.92f, 1.13f, -20f))
                .Key(15, P(0.04f, 32, 0.02f, -0.03f, 0.21f, 0.99f, -154, 0.23f, 1.25f, -176).FootF(-0.03f, 0.28f, -20f))
                .Key(21, Rest(), Ease.InOutQuad)
                .Hit(7, 9, Boot, 3, HitLevel.Mid, new Vector2(2.4f, 0.2f), stun: 20, hitstop: 5, shake: 0.09f, radius: 0.22f).Vector(StrikeVector.Thrust)
                .Fx(6, 10, FxKind.TrailFootF).Cancel(12), 43, 99, 171, 249, 321, 377, 420, 444, 432, 388);

            // back: up on his toes and the knee through the middle. It folds the foe over, and he falls
            knee = Way(new MoveDef("kannuki.knee", "Gate Knee", 24)
                .Key(3, P(0.01f, -6, 0.38f, -0.31f, 0.14f, 0.75f, 145, 0.19f, 1.01f, 149))
                .Key(6, P(0.03f, 3, 0.24f, 0.33f, 0.6f, 1.24f, -158, -0.27f, 1.1f, 88).FootF(0.33f, 0.4f, -20f))
                .Key(8, P(0.16f, 8, 0.06f, 0.62f, 0.3f, 1.77f, -87, -0.67f, 1.21f, 92, 0.27f).LegF(140, -90), Ease.OutCubic)
                .Key(10, P(0.19f, 14, 0, 0.65f, 0.41f, 1.62f, -129, -0.59f, 1.11f, 98, 0.25f).LegF(140, -90), Ease.Linear)
                .Key(13, P(0.11f, 11, 0.13f, 0.57f, 0.61f, 1.33f, -144, -0.32f, 1.16f, 90).FootF(0.57f, 0.65f, -20f))
                .Key(18, P(0.01f, -6, 0.46f, -0.26f, 0.56f, 0.99f, -177, -0.22f, 1.11f, 107))
                .Key(24, Rest(), Ease.InOutQuad)
                .Hit(8, 10, Knee, 6, HitLevel.Mid, new Vector2(1.0f, 2.2f), stun: 20, hitstop: 6, shake: 0.13f, knockdown: true, heavy: true, radius: 0.17f, postureMul: 1.3f)
                .Fx(8, 8, FxKind.Dust).Cancel(12), 39, 91, 160, 240, 320, 389, 441, 480);

            sweep = Way(new MoveDef("kannuki.sweep", "Low Sweep", 21)
                .Key(3, P(-0.32f, -16, 0.31f, 0.36f, 0.36f, 0.99f, -121, 0.27f, 0.8f, -159))
                .Key(6, P(-0.45f, -38, 0.44f, 0.68f, 0.53f, 0.74f, -128, 0.36f, 0.68f, -162, 0.21f).FootF(1.05f, 0.01f, 100f), Ease.OutCubic)
                .Key(8, P(-0.45f, -42, 0.59f, 0.64f, 0.73f, 0.73f, -132, 0.29f, 0.69f, -162, 0.17f).FootF(1.01f, 0.03f, 100f), Ease.Linear)
                .Key(9, P(-0.44f, -40, 0.56f, 0.59f, 0.71f, 0.75f, -131, 0.25f, 0.71f, -162, 0.12f).FootF(0.95f, 0.01f, 100f), Ease.Linear)
                .Key(12, P(-0.33f, -31, 0.54f, 0.46f, 0.81f, 0.89f, -119, 0.19f, 0.79f, -162))
                .Key(16, P(-0.09f, -13, 0.6f, -0.52f, 0.77f, 1.25f, -113, 0.19f, 1.04f, -162).FootN(0.6f, 0.29f, -20f))
                .Key(21, Rest(), Ease.InOutQuad)
                .Hit(6, 9, Boot, 3, HitLevel.Low, new Vector2(0.4f, 3.0f), stun: 16, hitstop: 4, shake: 0.08f, knockdown: true, otg: true, radius: 0.13f)
                .Fx(5, 10, FxKind.TrailFootF).Fx(6, 6, FxKind.Dust).Cancel(11), 34, 78, 130, 182, 226, 260, 130, 114, 137, 201);
            airKick = Legs(family.airKick, "kannuki.airKick", "Swoop Kick");

            // ===================== THE LINKS =====================
            // every blow goes on, on every button. The other hand or the other end of him answers, and no link leads back to its own move
            Link(jab, p: hook, k: snap, s: elbow);
            Link(elbow, p: hook, k: turn, s: swing);
            Link(swing, p: hook, k: shove, s: low);
            Link(step, p: hook, k: knee, s: elbow);
            Link(low, p: hook, k: turn, s: lift);
            Link(lift, p: hook, k: turn, s: swing);
            Link(answer, p: hook, k: shove, s: swing);
            Link(check, p: hook, k: snap, s: jab);
            Link(hook, p: drive, k: turn, s: swing);
            Link(duck, p: hook, k: snap, s: lift);
            Link(drive, p: hook, k: knee, s: jab);
            Link(snap, p: check, k: turn, s: jab);
            Link(turn, p: hook, k: shove, s: elbow);
            Link(shove, p: drive, k: knee, s: step);
            // what lies on the floor
            Link(knee, p: pound, k: sweep, s: low);
            Link(sweep, p: pound, k: turn, s: lift);
            Link(pound, p: null, k: sweep, s: low);
            // after the gate, or after both bolts, he goes after what flies off
            Link(OpenedGate, p: drive, k: shove, s: step);
            Link(breaker, p: pound, k: sweep, s: low);

            // Kage's own kick ends his three as with the family, but leads into this weapon's step and not into Tsubame's
            if (family.arts?.turningKick is { } spin)
            {
                turningKick = Legs(spin, spin.id, spin.display);
                turningKick.chain[Btn.S] = step;
                turn.chain[Btn.K] = turningKick;
            }
        }

        /// <summary>What the Special takes of the Rage. The Opened Gate in its place costs nothing.</summary>
        public const int SpecialCost = 25;

        static void Link(MoveDef from, MoveDef p, MoveDef k, MoveDef s)
        {
            if (p != null) from.chain[Btn.P] = p;
            if (k != null) from.chain[Btn.K] = k;
            if (s != null) from.chain[Btn.S] = s;
        }

        /// <summary>
        /// Carries him as his standing foot asks: how far he has come by the end of each frame from the first on, in millimetres. In the windup that is one smooth skip, over as the blow lands;
        /// from then on he goes where the drawn foot under him stays where it is (D:/kage_renders/act3-overhaul/kannuki/feet.py works it out from the drawings).
        /// </summary>
        static MoveDef Way(MoveDef m, params int[] mm)
        {
            for (int i = 0; i < mm.Length; i++) m.Move(i + 1, i + 1, (mm[i] - (i > 0 ? mm[i - 1] : 0)) * .06f);
            return m.Move(mm.Length + 1, mm.Length + 1, 0f);
        }

        /// <summary>A kick of the family's, its keys and windows as they are, under links of its own.</summary>
        static MoveDef Legs(MoveDef from, string id, string display)
        {
            var m = new MoveDef(id, display, from.total) { cancelFrom = from.cancelFrom, airborne = from.airborne, endsOnLanding = from.endsOnLanding };
            m.keys.AddRange(from.keys);
            m.hits.AddRange(from.hits);
            m.motions.AddRange(from.motions);
            m.fx.AddRange(from.fx);
            return m;
        }

        /// <summary>Picks a technique from button + direction (relative to facing) + context.</summary>
        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (!air && b is Btn.K or Btn.X && self != null && self.GateOpeningLeft > 0) return OpenedGate;
            if (Taught(b, fwd, dy, air, self) is { } taught) return taught;
            if (air)
                return b switch { Btn.P => airCheck, Btn.K => airKick, Btn.S => drop, _ => null };
            var foe = self != null ? self.opponent : null;
            float near = foe != null ? Mathf.Abs(foe.transform.position.x - self.transform.position.x) : 99f;
            switch (b)
            {
                case Btn.P:
                    if (dy < 0) return foe != null && foe.state == FState.Down && near < 1.1f ? pound : duck;
                    if (fwd > 0) return near < 0.85f && foe.CanBeThrown ? throwGrab : drive;
                    return check;
                case Btn.K:
                    if (dy < 0) return sweep;
                    if (fwd > 0) return shove;
                    return fwd < 0 ? knee : snap;
                case Btn.S:
                    if (dy < 0) return low;
                    if (dy > 0) return lift;
                    if (fwd > 0) return step;
                    return fwd < 0 ? guard : jab;
                case Btn.X: return breaker;
            }
            return null;
        }

        /// <summary>His own techniques, as the family has them (<see cref="KageArts"/>). Null for the family's set of a foe.</summary>
        new MoveDef Taught(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            var arts = _family.arts;
            var m = arts?.Select(b, fwd, dy, air, self);
            return m != null && m == arts.turningKick ? turningKick : m;
        }

        public override IEnumerable<MoveDef> All
        {
            get
            {
                foreach (var m in new[]
                {
                    jab, elbow, swing, OpenedGate, step, guard, answer, low, lift, drop, breaker, check, hook, duck, drive, pound, airCheck, snap, turn, shove, knee, sweep, airKick,
                    throwGrab, throwWhiff, roll, backflip, getUp, getUpFront,
                }) yield return m;
                if (_family.arts != null)
                    foreach (var m in _family.arts.All) yield return m == _family.arts.turningKick ? turningKick : m;
            }
        }
    }
}
