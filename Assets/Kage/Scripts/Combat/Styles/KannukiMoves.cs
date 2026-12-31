using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Kannuki, the gatebolt tonfa (docs/weapon-moves/kannuki.md): two short iron bars that lie along the forearms. He fights at arm's length with short ends and
    /// elbows, and turns one bar out at a time. Everything is short; what pays is the blow after a block at the last moment, when the first hit of the string opens
    /// into a kick (<see cref="KannukiStyle"/>). The two spins reach furthest and cost the most when they miss: a blow that touched somebody can be guarded or
    /// dashed out of as always, and one that touched nobody leaves him with the arm out to its last frame.
    /// <para>
    /// The poses and the steps are taken from the drawings (Tools/kage_combat/characters/kage_kannuki.py), where the frames and windows stand once more: change both.
    /// <c>Blade</c> is the bar in the rear hand, <c>BladeN</c> the one in the lead hand. A folded bar runs back along its forearm, so in an elbow blow it is the end
    /// past the elbow that lands. The six plain kicks are the twin family's legs with links and steps of this weapon.
    /// </para>
    /// </summary>
    public sealed class KannukiMoves : StyledMoves
    {
        public const string JabId = "kannuki.jab";

        // the string, the Weapon button with a direction, the short ends (Punch) and the legs (Kick)
        public readonly MoveDef jab, elbow, swing;
        public readonly MoveDef step, guard, answer, low, lift, drop;
        public readonly MoveDef check, hook, duck, drive, pound, airCheck;
        public readonly MoveDef snap, turn, shove, heel, sweep, airKick, turningKick;

        readonly TwinMoves _family;

        static readonly HitPoint[] LeadFist = { HitPoint.Fist }, RearFist = { HitPoint.FistF }, BothFists = { HitPoint.Fist, HitPoint.FistF };
        static readonly HitPoint[] RearBar = { HitPoint.Blade }, LeadBar = { HitPoint.BladeN }, BothBars = { HitPoint.Blade, HitPoint.BladeN };
        static readonly HitPoint[] Boot = { HitPoint.FootF, HitPoint.ShinF };

        /// <summary>The height of the hips and the lean, the two feet, then the lead hand with the angle of its bar and the rear hand with its own. ahead: how far the hips go out over the feet.</summary>
        static Pose P(float hip, float lean, float front, float back, float nx, float ny, float bladeN, float fx, float fy, float blade, float ahead = 0f) =>
            new Pose().Dual().Hip(ahead, hip, lean * 0.3f).Chest(lean * 0.7f).Head(lean * -0.8f).Feet(front, back).HandN(nx, ny).BladeN(bladeN).HandF(fx, fy).Blade(blade);

        /// <summary>The stance: the lead forearm upright, the rear fist before the breast, both bars folded.</summary>
        static Pose Rest() => P(-0.08f, -9, 0.43f, -0.44f, 0.63f, 1.6f, -80, 0.09f, 1.27f, -120);

        // ===================== THE OPENED GATE =====================
        /// <summary>
        /// The kick a last-moment block earns, out of the jab that landed (<see cref="KannukiStyle"/>): the rear foot straight through the opening. No button plays it.
        /// </summary>
        public static readonly MoveDef OpenedGate = Way(new MoveDef("kannuki.kick", "Opened Gate", 32)
            .Key(4, P(0.02f, 13, 0.22f, 0.54f, 0.33f, 1.67f, -93, 0.11f, 1.26f, -126).FootF(0.54f, 0.99f, -20f))
            .Key(7, P(0.03f, 39, -0.16f, 1.03f, 0.1f, 1.4f, -108, 0, 1.27f, -149, 0.6f).FootF(1.37f, 1.63f, 100f), Ease.OutCubic)
            .Key(9, P(0.03f, 40, -0.18f, 1.05f, 0.1f, 1.39f, -109, -0.01f, 1.25f, -150, 0.6f).FootF(1.42f, 1.51f, 100f), Ease.Linear)
            .Key(11, P(0.02f, 38, -0.15f, 1.07f, 0.12f, 1.4f, -108, -0.01f, 1.24f, -149, 0.6f).FootF(1.46f, 1.35f, 100f), Ease.Linear)
            .Key(12, P(0.01f, 30, -0.05f, 1.05f, 0.29f, 1.48f, -104, -0.07f, 1.16f, -147).FootF(1.05f, 1.1f, -20f))
            .Key(17, P(0.01f, 21, 0.09f, 0.95f, 0.35f, 1.6f, -92, -0.02f, 1.21f, -133).FootF(0.95f, 0.85f, -20f))
            .Key(22, P(0.01f, 15, 0.17f, 0.69f, 0.41f, 1.72f, -83, 0.02f, 1.24f, -127).FootF(0.69f, 0.62f, -20f))
            .Key(27, P(0.02f, 10, 0.22f, 0.27f, 0.45f, 1.74f, -81, 0.04f, 1.25f, -127).FootF(0.27f, 0.41f, -20f))
            .Key(32, Rest(), Ease.InOutQuad)
            .Hit(7, 11, Boot, 14, HitLevel.Mid, new Vector2(4.4f, 1.5f), stun: 28, hitstop: 9, shake: 0.24f, knockdown: true, heavy: true, radius: 0.12f, postureMul: 1.8f)
            .Fx(6, 12, FxKind.TrailFootF).Fx(7, 7, FxKind.Dust), 0, 11, 25, 32, 32, 56, 70, 72, 71, 71, 69, 59, 59, 53, 49, 45, 45, 43, 41, 39, 39, 37, 36, 34, 34, 33, 32, 27);

        public KannukiMoves(TwinMoves family) : base(family)
        {
            _family = family;

            // ===================== THE STRING (Weapon) =====================
            // 1: the short end of the lead bar, straight from the shoulder. 7 / 3 / 12
            jab = new MoveDef(JabId, "Bolt Jab", 22)
                .Key(3, P(-0.09f, -10, 0.48f, -0.39f, 0.56f, 1.56f, -80, 0.1f, 1.26f, -134))
                .Key(7, P(-0.2f, -10, 0.29f, -0.58f, 0.7f, 1.14f, 65, 0.08f, 1.19f, -135, 0.17f), Ease.OutQuad)
                .Key(9, P(-0.23f, -11, 0.27f, -0.6f, 0.71f, 1.11f, 65, 0.09f, 1.16f, -134, 0.17f), Ease.Linear)
                .Key(10, P(-0.23f, -11, 0.27f, -0.6f, 0.89f, 1.1f, -129, 0.09f, 1.1f, -132))
                .Key(14, P(-0.13f, -11, 0.37f, -0.5f, 0.78f, 1.44f, -97, 0.11f, 1.22f, -127))
                .Key(18, P(-0.1f, -10, 0.43f, -0.44f, 0.61f, 1.6f, -82, 0.11f, 1.26f, -124))
                .Key(22, Rest(), Ease.InOutQuad)
                .Hit(7, 9, LeadFist, 4, HitLevel.High, new Vector2(0.3f, 0f), stun: 15, hitstop: 4, shake: 0.05f, radius: 0.1f)
                .Fx(6, 10, FxKind.TrailFist).Cancel(10);

            // 2: the rear elbow over the top of it, the end of the folded bar first
            elbow = new MoveDef("kannuki.elbow", "Rear Elbow", 24)
                .Key(3, P(-0.12f, 0, 0.48f, -0.39f, 0.61f, 1.54f, -77, -0.06f, 1.19f, -133))
                .Key(7, P(-0.29f, 1, 0.23f, -0.64f, 0.21f, 0.94f, -146, 0, 1.21f, 3), Ease.OutQuad)
                .Key(9, P(-0.32f, -1, 0.2f, -0.67f, 0.19f, 0.9f, -149, 0, 1.16f, 6), Ease.Linear)
                .Key(11, P(-0.33f, -2, 0.19f, -0.68f, 0.18f, 0.89f, -149, -0.01f, 1.12f, 6), Ease.Linear)
                .Key(12, P(-0.33f, -3, 0.19f, -0.68f, 0.19f, 0.9f, -148, 0.01f, 1.06f, 3))
                .Key(17, P(-0.22f, -3, 0.33f, -0.54f, 0.56f, 1.24f, -110, 0.16f, 1.26f, -75))
                .Key(24, Rest(), Ease.InOutQuad)
                .Hit(7, 11, RearBar, 5, HitLevel.High, new Vector2(0.6f, 0f), stun: 17, hitstop: 5, shake: 0.08f, radius: 0.14f).Segment(0.3f, 1f)
                .Fx(6, 12, FxKind.TrailBlade).Sword().Cancel(12);

            // 3: the lead arm opens and the long bar goes round its handle. Missed, that side stays open for 25 frames
            swing = new MoveDef("kannuki.swing", "Gate Swing", 40)
                .Key(4, P(-0.16f, 3, 0.53f, -0.34f, 0.08f, 1.56f, -66, 0.24f, 1.15f, -129))
                .Key(8, P(-0.12f, 3, 0.44f, -0.43f, 0.42f, 1.68f, -85, 0.15f, 1.11f, -144))
                .Key(10, P(-0.26f, -3, 0.27f, -0.6f, 0.79f, 1.26f, 1, 0.08f, 0.95f, -150), Ease.OutQuad)
                .Key(12, P(-0.33f, -5, 0.23f, -0.65f, 0.84f, 1.12f, -2, 0.07f, 0.9f, -151), Ease.Linear)
                .Key(14, P(-0.36f, -6, 0.2f, -0.67f, 0.85f, 1.05f, -3, 0.07f, 0.86f, -152), Ease.Linear)
                .Key(15, P(-0.38f, -5, 0.19f, -0.68f, 0.84f, 1.01f, -5, 0.07f, 0.85f, -151))
                .Key(20, P(-0.33f, -3, 0.21f, -0.66f, 0.79f, 0.95f, -15, 0.09f, 0.9f, -148))
                .Key(26, P(-0.18f, 1, 0.31f, -0.56f, 0.65f, 1.01f, -128, 0.11f, 1.06f, -135))
                .Key(32, P(-0.1f, 1, 0.41f, -0.46f, 0.6f, 1.49f, -97, 0.07f, 1.26f, -126))
                .Key(40, Rest(), Ease.InOutQuad)
                .Hit(10, 14, LeadBar, 9, HitLevel.Mid, new Vector2(2.6f, 0.6f), stun: 22, hitstop: 7, shake: 0.16f, knockdown: true, heavy: true, radius: 0.09f, postureMul: 1.2f)
                .Fx(8, 18, FxKind.TrailBladeN).Sword();

            // ===================== WEAPON AND A DIRECTION =====================
            // forward: in behind both bars, which hold a light blow, and the wall of them goes into him
            step = new MoveDef("kannuki.step", "Gate Step", 40)
                .Key(4, P(0, -11, 0.26f, -0.28f, 0.54f, 1.66f, -85, 0.23f, 1.4f, -106))
                .Key(8, P(0.05f, -15, -0.1f, 0.29f, 0.43f, 1.62f, -82, 0.23f, 1.51f, -90))
                .Key(12, P(-0.06f, -14, -0.44f, 0.54f, 0.34f, 1.46f, -76, 0.14f, 1.42f, -87))
                .Key(16, P(0.04f, -19, 0.34f, -0.04f, 0.46f, 1.55f, 65, 0.45f, 1.43f, -124), Ease.OutQuad)
                .Key(18, P(0.01f, -19, 0.46f, -0.13f, 0.47f, 1.51f, 65, 0.45f, 1.4f, -126), Ease.Linear)
                .Key(20, P(-0.01f, -19, 0.5f, -0.19f, 0.47f, 1.49f, 65, 0.45f, 1.37f, -125), Ease.Linear)
                .Key(21, P(-0.02f, -18, 0.5f, -0.23f, 0.73f, 1.54f, -106, 0.43f, 1.36f, -124))
                .Key(26, P(-0.03f, -15, 0.51f, -0.28f, 0.66f, 1.59f, -97, 0.36f, 1.32f, -118))
                .Key(32, P(-0.03f, -10, 0.45f, -0.32f, 0.58f, 1.65f, -88, 0.24f, 1.28f, -121))
                .Key(40, Rest(), Ease.InOutQuad)
                .Hit(16, 20, BothFists, 7, HitLevel.Mid, new Vector2(2.4f, 0f), stun: 22, hitstop: 6, shake: 0.12f, radius: 0.13f, postureMul: 1.3f)
                .Armour(3, 15)
                .Fx(3, 3, FxKind.Dust).Fx(16, 16, FxKind.Dust).Fx(15, 20, FxKind.TrailFist).Cancel(26);

            // back: the cross guard. A blow from the front that is not low is stopped on it, and the elbow answers at once
            answer = new MoveDef("kannuki.answer", "Crossbar Elbow", 28)
                .Key(2, P(-0.17f, 6, 0.38f, -0.49f, 0.17f, 1.3f, -87, 0.06f, 1.34f, -65))
                .Key(4, P(-0.33f, 4, 0.21f, -0.66f, 0.18f, 0.89f, -146, -0.05f, 1.15f, 19), Ease.OutQuad)
                .Key(6, P(-0.38f, 4, 0.17f, -0.7f, 0.16f, 0.83f, -149, -0.05f, 1.08f, 23), Ease.Linear)
                .Key(8, P(-0.42f, 3, 0.14f, -0.73f, 0.15f, 0.8f, -150, -0.05f, 1.03f, 25), Ease.Linear)
                .Key(9, P(-0.44f, 1, 0.13f, -0.74f, 0.15f, 0.77f, -150, -0.05f, 0.99f, 25))
                .Key(14, P(-0.35f, 0, 0.19f, -0.68f, 0.2f, 0.9f, -142, 0.03f, 1.14f, -1))
                .Key(20, P(-0.22f, -2, 0.33f, -0.54f, 0.55f, 1.23f, -110, 0.15f, 1.26f, -75))
                .Key(28, Rest(), Ease.InOutQuad)
                .Hit(4, 8, RearBar, 9, HitLevel.High, new Vector2(1.8f, 0.4f), stun: 24, hitstop: 7, shake: 0.16f, heavy: true, radius: 0.14f, postureMul: 1.4f).Segment(0.3f, 1f)
                .Fx(3, 9, FxKind.TrailBlade).Sword().Cancel(13);
            guard = new MoveDef("kannuki.guard", "Cross Guard", 32)
                .Key(4, P(-0.1f, -6, 0.45f, -0.42f, 0.33f, 1.49f, -71, 0.1f, 1.25f, -119))
                .Key(8, P(-0.11f, -8, 0.47f, -0.4f, 0.22f, 1.42f, -53, 0.18f, 1.32f, -114))
                .Key(14, P(-0.12f, -7, 0.47f, -0.4f, 0.22f, 1.41f, -53, 0.16f, 1.33f, -115))
                .Key(18, P(-0.12f, -3, 0.47f, -0.4f, 0.23f, 1.41f, -58, 0.09f, 1.29f, -117))
                .Key(24, P(-0.11f, -3, 0.43f, -0.44f, 0.55f, 1.57f, -76, 0.09f, 1.23f, -113))
                .Key(32, Rest(), Ease.InOutQuad)
                .Fx(4, 4, FxKind.Glint).Sword();
            (guard.counterFrom, guard.counterTo, guard.counterFrontOnly, guard.counterAnswer) = (3, 18, true, answer);
            guard.counterWhen = blow => blow.w.level != HitLevel.Low;

            // down: out of a squat the rear bar goes round outside, at the shins
            low = new MoveDef("kannuki.low", "Threshold Spin", 36)
                .Key(4, P(-0.39f, -23, 0.51f, -0.36f, 0.84f, 1.09f, -96, -0.04f, 0.67f, 129))
                .Key(7, P(-0.37f, -18, 0.4f, -0.47f, 0.47f, 0.55f, 173, 0.12f, 0.51f, 120))
                .Key(9, P(-0.42f, -15, 0.23f, -0.64f, -0.56f, 0.56f, 73, 0.51f, 0.6f, -39), Ease.OutQuad)
                .Key(11, P(-0.43f, -14, 0.2f, -0.67f, -0.61f, 0.58f, 68, 0.57f, 0.59f, -35), Ease.Linear)
                .Key(13, P(-0.45f, -13, 0.18f, -0.69f, -0.65f, 0.59f, 65, 0.64f, 0.55f, -33), Ease.Linear)
                .Key(14, P(-0.45f, -12, 0.17f, -0.7f, -0.66f, 0.59f, 63, 0.64f, 0.56f, -33))
                .Key(19, P(-0.42f, -21, 0.21f, -0.67f, -0.39f, 0.36f, 97, 0.5f, 0.58f, -51))
                .Key(25, P(-0.29f, -27, 0.33f, -0.54f, 0.74f, 0.87f, -142, 0.31f, 0.77f, -162))
                .Key(31, P(-0.13f, -22, 0.41f, -0.46f, 0.72f, 1.45f, -93, 0.25f, 1.09f, -139))
                .Key(36, Rest(), Ease.InOutQuad)
                .Hit(9, 13, RearBar, 6, HitLevel.Low, new Vector2(0.7f, 2.4f), stun: 18, hitstop: 5, shake: 0.1f, knockdown: true, otg: true, radius: 0.09f)
                .Fx(7, 17, FxKind.TrailBlade).Fx(9, 9, FxKind.Dust).Sword();

            // up: from the knees, the bar whipped from behind his hip to over his head
            lift = new MoveDef("kannuki.lift", "Rising Bolt", 32)
                .Key(4, P(-0.18f, -19, 0.48f, -0.39f, 0.72f, 1.32f, -90, 0.1f, 0.82f, -128))
                .Key(6, P(-0.22f, -14, 0.47f, -0.4f, 0.65f, 1.34f, -93, 0.09f, 0.73f, -70))
                .Key(8, P(-0.17f, 10, 0.29f, -0.58f, 0.19f, 1.18f, -130, 0.42f, 1.13f, 16), Ease.OutQuad)
                .Key(10, P(-0.19f, 10, 0.26f, -0.61f, 0.11f, 1.11f, -137, 0.41f, 1.27f, 47), Ease.Linear)
                .Key(12, P(-0.22f, 9, 0.25f, -0.62f, 0.08f, 1.06f, -140, 0.39f, 1.33f, 63), Ease.Linear)
                .Key(13, P(-0.24f, 9, 0.25f, -0.62f, 0.06f, 1.02f, -143, 0.37f, 1.36f, 73))
                .Key(18, P(-0.23f, 9, 0.29f, -0.58f, 0.1f, 1.08f, -133, 0.35f, 1.36f, 87))
                .Key(24, P(-0.06f, 3, 0.39f, -0.48f, 0.48f, 1.55f, -99, 0.23f, 1.29f, -131))
                .Key(32, Rest(), Ease.InOutQuad)
                .Hit(8, 12, RearBar, 8, HitLevel.Mid, new Vector2(0.6f, 5.4f), stun: 24, hitstop: 6, shake: 0.15f, launch: true, heavy: true, radius: 0.1f).Vector(StrikeVector.Upward)
                .Fx(6, 14, FxKind.TrailBlade).Sword().JumpCancel(14);

            // in the air: both bars from over his head to under his knees
            drop = new MoveDef("kannuki.drop", "Double Drop", 30)
                .Key(4, P(-0.34f, -11, 0.14f, 0.2f, -0.02f, 1.4f, 158, -0.08f, 1.41f, 150))
                .Key(7, P(-0.28f, -36, 0.25f, 0.12f, 0.89f, 1.13f, 23, 0.63f, 0.99f, 15), Ease.OutQuad)
                .Key(9, P(-0.25f, -39, 0.27f, 0.11f, 0.92f, 0.98f, 3, 0.63f, 0.9f, -6), Ease.Linear)
                .Key(11, P(-0.21f, -44, 0.3f, 0.1f, 0.89f, 0.75f, -22, 0.57f, 0.78f, -32), Ease.Linear)
                .Key(13, P(-0.17f, -44, 0.31f, 0.09f, 0.88f, 0.74f, -29, 0.56f, 0.8f, -40), Ease.Linear)
                .Key(14, P(-0.15f, -44, 0.32f, 0.09f, 0.87f, 0.74f, -32, 0.55f, 0.81f, -44).FootN(0.32f, 0.25f, -20f))
                .Key(20, P(0.05f, -29, 0.24f, 0.07f, 0.82f, 1.42f, -85, 0.44f, 1.18f, -118))
                .Key(30, Rest(), Ease.InOutQuad)
                .Hit(7, 13, BothBars, 8, HitLevel.Overhead, new Vector2(1.0f, -2.0f), stun: 20, hitstop: 6, shake: 0.14f, knockdown: true, heavy: true, radius: 0.09f)
                .Fx(6, 14, FxKind.TrailBlade).Fx(6, 14, FxKind.TrailBladeN).Sword().Air();

            // ===================== THE SHORT ENDS (Punch) =====================
            check = new MoveDef("kannuki.check", "Short End", 18)
                .Key(2, P(-0.08f, -7, 0.46f, -0.42f, 0.55f, 1.58f, -84, 0.11f, 1.26f, -123))
                .Key(5, P(-0.25f, -8, 0.27f, -0.6f, 0.2f, 1.27f, -86, 0.86f, 1.05f, -166), Ease.OutQuad)
                .Key(7, P(-0.27f, -9, 0.25f, -0.62f, 0.2f, 1.24f, -86, 0.68f, 1.03f, -168, 0.02f), Ease.Linear)
                .Key(8, P(-0.27f, -9, 0.26f, -0.62f, 0.2f, 1.25f, -86, 0.67f, 1.04f, -168, 0.02f), Ease.Linear)
                .Key(9, P(-0.25f, -8, 0.27f, -0.6f, 0.21f, 1.26f, -86, 0.86f, 1.04f, -166))
                .Key(13, P(-0.15f, -6, 0.35f, -0.52f, 0.36f, 1.42f, -92, 0.35f, 1.11f, -130))
                .Key(18, Rest(), Ease.InOutQuad)
                .Hit(5, 8, RearFist, 3, HitLevel.High, new Vector2(0.7f, 0f), stun: 12, hitstop: 3, shake: 0.04f, radius: 0.09f)
                .Cancel(9);

            hook = new MoveDef("kannuki.hook", "Folded Hook", 22)
                .Key(4, P(-0.13f, 6, 0.49f, -0.38f, 0.58f, 1.26f, -127, 0.16f, 1.14f, -130))
                .Key(8, P(-0.22f, -3, 0.29f, -0.58f, 0.77f, 1.35f, 65, 0.06f, 1.12f, -136, 0.12f), Ease.OutQuad)
                .Key(10, P(-0.24f, -3, 0.26f, -0.61f, 0.78f, 1.32f, 65, 0.06f, 1.1f, -137, 0.13f), Ease.Linear)
                .Key(12, P(-0.25f, -3, 0.25f, -0.62f, 0.77f, 1.3f, 65, 0.06f, 1.09f, -137, 0.13f), Ease.Linear)
                .Key(13, P(-0.25f, -2, 0.25f, -0.62f, 0.77f, 1.26f, -108, 0.13f, 1.01f, -136))
                .Key(17, P(-0.13f, 1, 0.35f, -0.52f, 0.53f, 1.51f, -99, 0.13f, 1.12f, -128))
                .Key(22, Rest(), Ease.InOutQuad)
                .Hit(8, 12, LeadFist, 4, HitLevel.High, new Vector2(1.0f, 0f), stun: 14, hitstop: 4, shake: 0.06f, radius: 0.1f)
                .Fx(7, 12, FxKind.TrailFist).Cancel(13);

            duck = new MoveDef("kannuki.duck", "Low Short End", 17)
                .Key(2, P(-0.21f, 5, 0.46f, -0.42f, 0.27f, 1.39f, -90, 0.07f, 1.03f, -130))
                .Key(5, P(-0.46f, 5, 0.29f, -0.58f, 0.08f, 1.06f, -85, 0.63f, 0.81f, -171, 0.04f), Ease.OutQuad)
                .Key(7, P(-0.48f, 4, 0.28f, -0.6f, 0.08f, 1.04f, -85, 0.63f, 0.8f, -171, 0.04f), Ease.Linear)
                .Key(9, P(-0.48f, 3, 0.27f, -0.6f, 0.09f, 1.03f, -85, 0.62f, 0.8f, -170, 0.04f), Ease.Linear)
                .Key(10, P(-0.48f, 2, 0.28f, -0.6f, 0.1f, 1.04f, -86, 0.8f, 0.78f, -168))
                .Key(13, P(-0.19f, -5, 0.37f, -0.5f, 0.37f, 1.36f, -94, 0.33f, 1.07f, -139))
                .Key(17, Rest(), Ease.InOutQuad)
                .Hit(5, 9, RearFist, 3, HitLevel.Mid, new Vector2(0.6f, 0f), stun: 13, hitstop: 3, shake: 0.03f, radius: 0.09f)
                .Cancel(9);

            // the one long poke: the rear bar turned out along a straight arm
            drive = new MoveDef("kannuki.drive", "Long Bolt", 26)
                .Key(4, P(-0.13f, 4, 0.51f, -0.36f, 0.57f, 1.59f, -76, -0.11f, 1.25f, -128))
                .Key(7, P(-0.13f, 16, 0.39f, -0.48f, 0.2f, 1.42f, -100, 0.21f, 0.97f, -70))
                .Key(9, P(-0.28f, 15, 0.23f, -0.64f, 0.14f, 1.14f, -110, 0.42f, 1.04f, -5), Ease.OutQuad)
                .Key(11, P(-0.3f, 13, 0.22f, -0.65f, 0.14f, 1.12f, -111, 0.64f, 1.03f, -5), Ease.Linear)
                .Key(13, P(-0.32f, 9, 0.21f, -0.66f, 0.16f, 1.11f, -111, 0.54f, 1.02f, -5), Ease.Linear)
                .Key(14, P(-0.31f, 8, 0.21f, -0.66f, 0.17f, 1.13f, -110, 0.46f, 1.01f, -7))
                .Key(19, P(-0.17f, 6, 0.35f, -0.52f, 0.44f, 1.5f, -88, 0.21f, 1.03f, -129))
                .Key(26, Rest(), Ease.InOutQuad)
                .Hit(9, 13, RearBar, 5, HitLevel.Mid, new Vector2(1.5f, 0f), stun: 15, hitstop: 4, shake: 0.07f, radius: 0.08f).Vector(StrikeVector.Thrust)
                .Fx(8, 14, FxKind.TrailBlade).Fx(3, 3, FxKind.Dust).Sword().Cancel(15);

            pound = new MoveDef("kannuki.pound", "Double Pound", 22)
                .Key(3, P(-0.15f, 8, 0.49f, -0.38f, 0.15f, 1.81f, -54, -0.06f, 1.62f, -61))
                .Key(5, P(-0.12f, -2, 0.48f, -0.39f, 0.17f, 1.89f, -50, -0.24f, 1.93f, -55))
                .Key(8, P(-0.52f, -32, 0.19f, -0.68f, 0.58f, 0.2f, 65, 0.43f, 0.35f, 133, 0.05f), Ease.OutQuad)
                .Key(10, P(-0.54f, -34, 0.18f, -0.7f, 0.54f, 0.14f, 65, 0.42f, 0.31f, 129, 0.05f), Ease.Linear)
                .Key(13, P(-0.53f, -34, 0.17f, -0.7f, 0.52f, 0.13f, 65, 0.41f, 0.31f, 126, 0.04f), Ease.Linear)
                .Key(14, P(-0.52f, -33, 0.17f, -0.7f, 0.56f, 0.16f, 149, 0.41f, 0.33f, 125))
                .Key(18, P(-0.15f, 1, 0.36f, -0.51f, 0.66f, 1.42f, -84, 0.08f, 1.06f, -140))
                .Key(22, Rest(), Ease.InOutQuad)
                .Hit(8, 13, BothFists, 5, HitLevel.Mid, new Vector2(0.3f, 0.6f), stun: 16, hitstop: 5, shake: 0.12f, otg: true, radius: 0.12f)
                .Fx(8, 8, FxKind.Dust);

            airCheck = new MoveDef("kannuki.airCheck", "Air Short End", 16)
                .Key(2, P(-0.03f, 9, 0.31f, 0.32f, 0.5f, 1.73f, -68, -0.2f, 1.74f, -52))
                .Key(5, P(0, -8, -0.04f, 0.3f, 0.3f, 1.51f, -102, 0.57f, 1.28f, 173).FootF(0.3f, 0.38f, -20f), Ease.OutQuad)
                .Key(7, P(0, -8, -0.04f, 0.32f, 0.3f, 1.48f, -105, 0.56f, 1.19f, 165).FootF(0.32f, 0.37f, -20f), Ease.Linear)
                .Key(9, P(0.01f, -10, -0.01f, 0.33f, 0.3f, 1.47f, -107, 0.54f, 1.15f, 160).FootF(0.33f, 0.38f, -20f), Ease.Linear)
                .Key(12, P(0.07f, -23, 0.14f, 0.27f, 0.36f, 1.6f, -104, 0.59f, 1.12f, -179))
                .Key(16, Rest(), Ease.InOutQuad)
                .Hit(5, 9, RearFist, 3, HitLevel.Overhead, new Vector2(1.0f, 0.4f), stun: 12, hitstop: 3, shake: 0.05f, radius: 0.1f)
                .Air();

            // ===================== THE LEGS (Kick) =====================
            snap = Legs(family.kick1, "kannuki.snap", "Snap Kick");
            turn = Legs(family.kick2, "kannuki.turn", "Turning Kick");
            shove = Legs(family.pushKick, "kannuki.shove", "Shove Kick");
            // the turn of the kick above, with all of him behind it: it fells the foe, leads nowhere and takes longer to stand from
            heel = Legs(family.kick2, "kannuki.heel", "Heel Kick");
            (heel.total, heel.cancelFrom) = (26, 999);
            heel.hits.Clear();
            heel.Hit(8, 12, Boot, 5, HitLevel.Mid, new Vector2(2.4f, 0.4f), stun: 16, hitstop: 5, shake: 0.1f, knockdown: true, radius: 0.1f);
            sweep = Legs(family.sweep, "kannuki.sweep", "Low Sweep");
            airKick = Legs(family.airKick, "kannuki.airKick", "Swoop Kick");

            // ===================== THE STEPS =====================
            // the way of the hips in the drawings, so that a planted boot stands still. A snap kick that is not linked on springs back out
            Way(jab, 0, -2, -5, -8, -8, 4, 14, 16, 16, 16, 16, 11, 11, 6, 4, 2, 1, 0, 0, 1, 0);
            Way(elbow, 0, -2, -5, -8, -8, 8, 20, 22, 23, 24, 24, 24, 24, 21, 15, 10, 10, 6, 2, 0);
            Way(swing, 0, -2, -6, -10, -10, -10, -10, -1, 9, 16, 19, 21, 22, 23, 24, 24, 24, 24, 24, 22, 21, 19, 16, 14, 12, 12, 10, 8, 6, 6, 4, 2, 2, 1, 0);
            Way(step, 0, 7, 7, 20, 28, 35, 43, 56, 56, 70, 82, 89, 104, 104, 128, 147, 153, 157, 160, 163, 167, 167, 169, 170, 171, 171, 173, 173, 174, 175, 175, 176, 177, 177, 178, 178, 178, 177, 178);
            Way(guard, 0, 0, -1, -2, -2, -3, -3, -4, -4, -4, -4, -4, -4, -4, -4, -4, -4, -3, -2, -2, -2, -1, -1, 0);
            Way(answer, 0, 10, 19, 26, 29, 31, 32, 33, 34, 34, 33, 33, 31, 28, 26, 26, 22, 18, 14, 14, 10, 6, 6, 4);
            Way(low, 0, -4, -8, -8, -7, -6, 4, 14, 21, 22, 24, 25, 25, 27, 27, 26, 26, 25, 23, 23, 21, 19, 16, 13, 11, 11, 7, 7, 5, 3, 3, 1, 0);
            Way(lift, 0, -3, -6, -5, -5, -4, 6, 14, 16, 17, 19, 19, 19, 19, 18, 16, 14, 14, 12, 12, 8, 7, 7, 5, 2, 2, 1, 1, 0);
            Way(check, 0, -3, -6, 6, 16, 17, 18, 17, 16, 16, 13, 8, 8, 3, 0, -1, 0);
            Way(hook, 0, -1, -4, -6, -6, 2, 9, 15, 16, 17, 19, 19, 19, 19, 15, 8, 8, 3, 0);
            Way(duck, 0, 1, 4, 11, 18, 19, 20, 20, 20, 20, 20, 15, 10, 6, 4);
            Way(drive, 0, -4, -8, -8, -6, -4, 4, 13, 20, 21, 21, 22, 22, 22, 22, 18, 13, 8, 8, 3, 3, 0);
            Way(pound, 0, -3, -6, -5, -5, -4, 13, 25, 25, 26, 27, 27, 27, 27, 27, 21, 12, 8, 3, 0);
            Way(snap, 0, 4, 4, 4, 6, 8, 11, 16, 16, 16, 16, 16, 12, -7, -50, -50, -69);
            Way(turn, 0, -6, -29, -35, -35, -24, 16, 42, 44, 46, 49, 52, 35, 30, 23, 17, 10, 1, 0, -1);
            Way(shove, 0, 1, 7, 7, 23, 19, 19, 18, 18, 17, 14, 14, 10, 6, -3, -15, -20, -20, -19);
            Way(heel, 0, -6, -29, -35, -35, -24, 16, 42, 44, 46, 49, 52, 35, 35, 30, 23, 23, 17, 10, 10, 1, -2, -3, -4, -5);
            Way(sweep, 0, 2, 2, 2, 1, 0, 1, -4, -1, 1, 0, 0, 1, 2, 2, 3, 3, -1, -1, -3, -4);

            // ===================== THE LINKS =====================
            // Weapon x3. The jab has no link on Kick: only a last-moment block opens it (KannukiStyle)
            jab.chain[Btn.S] = elbow;
            elbow.chain[Btn.S] = swing;
            step.chain[Btn.S] = elbow;
            answer.chain[Btn.S] = swing;
            // the short ends lead into the string at its first hit
            check.chain[Btn.P] = hook;
            check.chain[Btn.S] = jab;
            duck.chain[Btn.P] = hook;
            duck.chain[Btn.S] = jab;
            hook.chain[Btn.S] = elbow;
            drive.chain[Btn.S] = elbow;
            check.chain[Btn.K] = snap;
            hook.chain[Btn.K] = turn;
            snap.chain[Btn.K] = turn;
            snap.chain[Btn.S] = jab;
            turn.chain[Btn.S] = elbow;

            // Kage's own kicks lead on as they do with the family, but into this weapon's step and not into Tsubame's
            if (family.arts?.turningKick is { } spin)
            {
                turningKick = Legs(spin, spin.id, spin.display);
                turningKick.chain[Btn.S] = step;
                turn.chain[Btn.K] = turningKick;
            }
        }

        /// <summary>Carries him as the drawing's hips go: where they are at the end of each frame from the first on, in centimetres ahead of where he began.</summary>
        static MoveDef Way(MoveDef m, params int[] cm)
        {
            m.motions.Clear();
            for (int i = 0; i < cm.Length; i++) m.Move(i + 1, i + 1, (cm[i] - (i > 0 ? cm[i - 1] : 0)) * 0.6f);
            return m.Move(cm.Length + 1, cm.Length + 1, 0f);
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
                    return fwd < 0 ? heel : snap;
                case Btn.S:
                    if (dy < 0) return low;
                    if (dy > 0) return lift;
                    if (fwd > 0) return step;
                    return fwd < 0 ? guard : jab;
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
                    jab, elbow, swing, OpenedGate, step, guard, answer, low, lift, drop, check, hook, duck, drive, pound, airCheck, snap, turn, shove, heel, sweep, airKick,
                    throwGrab, throwWhiff, roll, backflip, getUp, getUpFront,
                }) yield return m;
                if (_family.arts != null)
                    foreach (var m in _family.arts.All) yield return m == _family.arts.turningKick ? turningKick : m;
            }
        }
    }
}
