using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Shiranui, the twinblade staff (docs/weapon-moves/shiranui.md): a green flame at each end of one shaft that never stops turning. Front blade, rear blade, front blade: a blow that lands
    /// goes on at once into a quick one from the other end, whatever button was before it.
    /// <list type="bullet">
    /// <item><b>The string</b>, Weapon four times or held: <see cref="cut"/>, <see cref="quick"/>, <see cref="reverse"/>, <see cref="turn"/>. Three cuts of one run and a whole turn.</item>
    /// <item><b>Spin flow</b> (<see cref="ShiranuiStyle"/>, Fighter.Shiranui.cs): every blow that lands and every blow of the wheel that follows another turns the staff faster and wider.</item>
    /// <item><b>Parting Flame</b> goes out of reach and from there back in with <see cref="lunge"/>, whether it met anybody or not.</item>
    /// </list>
    /// The poses are taken from the drawings (Tools/kage_combat/characters/kage_shiranui.py), where the frames and windows stand once more: change both. <c>Blade</c> is the front end,
    /// <c>BladeN</c> the rear one (<see cref="WeaponStyle.rearTo"/>). A window has one of them and the other hits nothing. The steps are the take's own (<see cref="Way"/>).
    /// </summary>
    public sealed class ShiranuiMoves : StyledMoves
    {
        public const string CutId = "shiranui.cut", QuickId = "shiranui.quick";
        /// <summary>What the Special takes of the Rage.</summary>
        public const int SpecialCost = 25;

        // the string, the Weapon button with a direction, the Special, the middle of the staff (Punch) and the legs (Kick)
        public readonly MoveDef cut, quick, reverse, turn;
        public readonly MoveDef lunge, retreat, sweep, rise, wheel, sea;
        public readonly MoveDef jab, hook, shove, lowJab, pin, airJab;
        public readonly MoveDef kick, heel, push, gyre, lowKick, airKick, turningKick;

        readonly SpearMoves _family;

        static readonly HitPoint[] Front = { HitPoint.Blade }, Rear = { HitPoint.BladeN }, Wrap = { HitPoint.FistF, HitPoint.Fist };
        static readonly HitPoint[] RightBoot = { HitPoint.FootF, HitPoint.ShinF }, LeftBoot = { HitPoint.FootN, HitPoint.ShinN };
        /// <summary>Where the front half of the staff begins to strike between the guard point and its tip: at his lead hand, so that nobody is too near for it.</summary>
        const float Hand = 0f;

        /// <summary>
        /// The height of the hips and the lean, the two feet, then the fist nearer to the front blade and the way that blade points. slide: the shaft pushed on through his hands.
        /// ahead: how far the hips go out over the feet. The angle runs on through a turn of the staff and is never wrapped.
        /// </summary>
        static Pose P(float hip, float lean, float front, float back, float x, float y, float blade, float slide = 0f, float ahead = 0f) =>
            new Pose().Hip(ahead, hip, lean * 0.3f).Chest(lean * 0.7f).Head(lean * -0.8f).Feet(front, back).HandF(x, y).Blade(blade).Grip().GripSpan(-0.326f, -0.5f).ShaftSlide(slide);

        /// <summary>The stance: the front blade low before him, the rear one behind his shoulder. turns: whole turns the staff has made on the way there.</summary>
        static Pose Rest(int turns = 0) => P(-0.24f, -19, 0.62f, -0.52f, 0.5f, 0.3f, -38 + 360 * turns, 0.04f);

        public ShiranuiMoves(SpearMoves family) : base(family)
        {
            _family = family;

            // ===================== THE STRING (Weapon) =====================
            // 1: from behind his back over the shoulder and down through him, the rear foot behind it. The front blade
            cut = Way(new MoveDef(CutId, "Lantern Cut", 22)
                .Key(4, P(-0.06f, 17, 0.51f, -0.46f, -0.94f, 1.55f, 132, 0.1f))
                .Key(6, P(-0.13f, 7, 0.38f, -0.59f, -0.63f, 1.9f, 105, 0.11f))
                .Key(8, P(-0.28f, -17, 0.21f, -0.8f, 1.04f, 1.2f, 10, 0.09f), Ease.OutQuad)
                .Key(9, P(-0.28f, -29, 0.12f, -0.83f, 0.87f, 0.27f, -36, 0.17f), Ease.Linear)
                .Key(11, P(-0.11f, -24, 0.05f, -0.58f, 0.38f, 0.22f, -43, 0.15f))
                .Key(14, P(0.08f, -26, 0.24f, -0.35f, 0.56f, 0.45f, -52, 0.19f))
                .Key(18, P(0.02f, -21, 0.37f, -0.23f, 0.65f, 0.51f, -42, 0.14f))
                .Key(22, Rest(), Ease.InOutQuad)
                .Hit(8, 9, Front, 7, HitLevel.Mid, new Vector2(0.6f, 0f), stun: 24, hitstop: 5, shake: 0.09f, radius: 0.1f).Vector(StrikeVector.HighOverhead).Segment(Hand, 1f)
                .Fx(6, 12, FxKind.TrailBlade).Sword().CancelOnHit(11).Cancel(14).Normalize(), 0, 2, 5, 7, 13, 22, 36, 45, 56, 61);

            // 2: he runs through under the wheel, and the rear blade comes down where the front one was. This is the quick one after any blow of the front end
            quick = Way(new MoveDef(QuickId, "Answering Flame", 22)
                .Key(3, P(-0.14f, 29, -0.81f, 0.64f, -0.63f, 0.44f, -91, 0.08f))
                .Key(5, P(-0.2f, 26, -0.86f, 0.59f, -0.77f, 0.4f, -114, 0.17f))
                .Key(7, P(-0.28f, -22, -0.95f, 0.48f, 0.22f, 0.74f, -184), Ease.OutQuad)
                .Key(8, P(-0.2f, -37, -0.81f, 0.36f, 0.38f, 0.92f, -218), Ease.Linear)
                .Key(10, P(-0.03f, -37, -0.41f, 0.21f, 0.1f, 1.38f, -244).FootN(-0.41f, 0.31f, -20f))
                .Key(13, P(0.06f, -28, -0.19f, 0.13f, 0.39f, 1.37f, -286))
                .Key(18, P(0.02f, -20, 0.37f, -0.23f, 0.75f, 0.64f, -382, 0.09f))
                .Key(22, Rest(-1), Ease.InOutQuad)
                .Hit(7, 8, Rear, 7, HitLevel.Mid, new Vector2(0.6f, 0f), stun: 24, hitstop: 5, shake: 0.1f, radius: 0.1f).Vector(StrikeVector.HighOverhead)
                .Fx(4, 11, FxKind.TrailBladeN).Sword().CancelOnHit(10).Cancel(13).Normalize(), 0, 6, 13, 17, 24, 33, 45, 62, 75);

            // 3: back the other way, the front blade from the deck behind him up through the foe. The quick one after any blow of the rear end
            reverse = Way(new MoveDef("shiranui.reverse", "Reverse Flame", 25)
                .Key(3, P(-0.13f, 34, -0.22f, 0.16f, -1.2f, 1.32f, -174, 0.21f))
                .Key(6, P(-0.18f, 28, -0.41f, 0.27f, -0.71f, 0.43f, -115, 0.12f))
                .Key(8, P(-0.19f, 20, -0.55f, 0.12f, 0.76f, 0.66f, -8, 0.18f), Ease.OutQuad)
                .Key(9, P(-0.07f, 25, -0.49f, 0.03f, 0.55f, 1.78f, 34, 0.05f), Ease.Linear)
                .Key(11, P(0.11f, 21, -0.35f, 0.01f, -0.2f, 2.33f, 66, 0.07f))
                .Key(15, P(0.13f, -1, 0.15f, -0.09f, 0.31f, 1.5f, 20))
                .Key(20, P(0.03f, -20, 0.36f, -0.22f, 0.74f, 0.62f, -25, 0.1f))
                .Key(25, Rest(), Ease.InOutQuad)
                .Hit(8, 9, Front, 7, HitLevel.Mid, new Vector2(0.7f, 0f), stun: 26, hitstop: 6, shake: 0.12f, heavy: true, radius: 0.1f).Vector(StrikeVector.Upward).Segment(Hand, 1f)
                .Fx(6, 12, FxKind.TrailBlade).Sword().CancelOnHit(11).Cancel(14).Normalize(), 0, 8, 15, 19, 26, 34, 45, 56, 67, 70);

            // 4: right round with the staff level about him, the front blade out of the turn; and the rear one over his head, into the deck through whoever is there
            turn = Way(new MoveDef("shiranui.turn", "Marsh-Fire Turn", 38)
                .Key(4, P(-0.14f, 7, -0.38f, -0.31f, -0.13f, 1, -16))
                .Key(8, P(-0.14f, 8, -0.48f, 0.51f, -0.98f, 0.99f, -173, 0.19f))
                .Key(12, P(-0.29f, -2, -0.57f, 0.36f, 1.01f, 0.92f, -4, 0.16f), Ease.OutQuad)
                .Key(13, P(-0.28f, -6, -0.57f, 0.34f, 0.91f, 0.69f, -32, 0.11f), Ease.Linear)
                .Key(15, P(-0.06f, -9, -0.28f, 0.34f, 0.35f, 1.45f, -108).FootF(0.34f, 0.26f, -20f))
                .Key(17, P(-0.25f, -36, -0.49f, 0.34f, 0.48f, 0.72f, -169))
                .Key(18, P(-0.31f, -49, -0.59f, 0.25f, 0.31f, 0.46f, -190), Ease.OutQuad)
                .Key(19, P(-0.31f, -58, -0.66f, 0.17f, 0.22f, 0.42f, -197), Ease.Linear)
                .Key(20, P(-0.26f, -56, -0.68f, 0.15f, 0.18f, 0.5f, -202), Ease.Linear)
                .Key(23, P(-0.15f, -45, -0.49f, 0.15f, 0.19f, 0.8f, -231))
                .Key(28, P(0, -34, 0.03f, 0.06f, 0.89f, 0.71f, -349, 0.02f))
                .Key(33, P(-0.06f, -30, 0.28f, -0.14f, 0.78f, 0.52f, -379, 0.08f))
                .Key(38, Rest(-1), Ease.InOutQuad)
                .Hit(12, 13, Front, 4, HitLevel.Mid, new Vector2(0.4f, 0f), stun: 24, hitstop: 4, shake: 0.08f, radius: 0.11f).Vector(StrikeVector.Mid).Segment(Hand, 1f)
                .Hit(18, 20, Rear, 9, HitLevel.Mid, new Vector2(2.4f, 2.2f), stun: 28, hitstop: 9, shake: 0.26f, knockdown: true, heavy: true, radius: 0.12f, postureMul: 1.3f).Vector(StrikeVector.HighOverhead)
                .Fx(9, 14, FxKind.TrailBlade).Fx(15, 22, FxKind.TrailBladeN).Fx(4, 8, FxKind.AfterImage).Fx(18, 18, FxKind.Dust).Sword().CancelOnHit(23).Cancel(26).Normalize(), 0, 5, 8, 10, 11, 12, 16, 25, 33, 40, 43, 48, 51, 51, 51, 53, 57, 64, 70, 73, 74);

            // ===================== WEAPON AND A DIRECTION =====================
            // forward: round on the front foot and out of it with one arm, the front blade at the end of it
            lunge = Way(new MoveDef("shiranui.lunge", "Wandering Light", 32)
                .Key(4, P(-0.1f, 2, 0.25f, -0.11f, -0.45f, 0.5f, -96, 0.09f))
                .Key(8, P(-0.12f, -5, -0.47f, 0.44f, -0.24f, 0.96f, -99).FootF(0.44f, 0.26f, -20f))
                .Key(11, P(-0.26f, -15, -0.81f, 0.49f, 1.13f, 0.86f, -4, 0.21f), Ease.OutQuad)
                .Key(12, P(-0.31f, -18, -0.9f, 0.44f, 1.27f, 0.64f, -2, 0.34f), Ease.Linear)
                .Key(13, P(-0.27f, -22, -0.91f, 0.35f, 1.22f, 0.57f, -3, 0.3f).FootN(-0.91f, 0.33f, -20f), Ease.Linear)
                .Key(16, P(-0.13f, -27, -0.67f, 0.04f, 0.27f, 1, -9).FootN(-0.67f, 0.34f, -20f))
                .Key(21, P(0.04f, -22, -0.22f, -0.03f, 0.3f, 0.93f, -24))
                .Key(26, P(0.03f, -21, 0.36f, -0.22f, 0.67f, 0.54f, -38, 0.13f))
                .Key(32, Rest(), Ease.InOutQuad)
                .Hit(11, 13, Front, 9, HitLevel.Mid, new Vector2(1.6f, 0.2f), stun: 26, hitstop: 7, shake: 0.16f, heavy: true, radius: 0.1f, postureMul: 1.15f).Vector(StrikeVector.Thrust).Segment(Hand, 1f)
                .Fx(9, 15, FxKind.TrailBlade).Fx(5, 10, FxKind.AfterImage).Fx(11, 11, FxKind.Dust).Sword().CancelOnHit(15).Cancel(18).Normalize(), 0, 10, 16, 23, 30, 42, 55, 70, 85, 97, 106, 120, 135, 155);

            // back: away from him on one leg, and the rear blade goes round where he stood. From there straight back in
            retreat = Way(new MoveDef("shiranui.retreat", "Parting Flame", 30)
                .Key(4, P(-0.22f, -11, 0.49f, 0.32f, -0.24f, 0.25f, -131, 0.14f))
                .Key(7, P(-0.28f, 8, 0.55f, 0.36f, -0.06f, 0.73f, -156))
                .Key(9, P(-0.21f, 20, 0.49f, 0.4f, 0.13f, 1.06f, -184), Ease.OutQuad)
                .Key(10, P(-0.06f, 29, 0.24f, 0.52f, 0.15f, 1.43f, -211), Ease.Linear)
                .Key(11, P(0.01f, 32, -0.07f, 0.86f, 0.16f, 1.63f, -258).FootF(0.86f, 0.44f, -20f), Ease.Linear)
                .Key(14, P(0.03f, 18, 0.23f, 0.64f, 0.76f, 1.27f, -345, 0.05f).FootF(0.64f, 0.57f, -20f))
                .Key(18, P(0.02f, -3, 0.51f, -0.26f, 1.04f, 1.04f, -390, 0.23f))
                .Key(24, P(-0.07f, -34, -0.11f, 0.2f, 0.38f, 0.36f, -398, 0.03f))
                .Key(30, Rest(-1), Ease.InOutQuad)
                .Hit(9, 11, Rear, 7, HitLevel.Mid, new Vector2(0.9f, 0f), stun: 24, hitstop: 5, shake: 0.1f, radius: 0.12f).Vector(StrikeVector.HighOverhead)
                .Fx(3, 3, FxKind.Dust).Fx(6, 14, FxKind.TrailBladeN).Fx(4, 8, FxKind.AfterImage).Sword().CancelOnHit(13).Cancel(15).Normalize(), 0, -4, -7, -9, -11, -13, -16, -19, -22, -31, -49, -84, -87, -94, -103, -112, -122, -131, -135);

            // down: once round over the front knee, and the front blade goes through at the shins
            sweep = Way(new MoveDef("shiranui.sweep", "Reed Sweep", 30)
                .Key(4, P(0.05f, -18, -0.19f, -0.47f, -0.18f, 1.44f, -132).FootF(-0.47f, 0.57f, -20f))
                .Key(7, P(-0.06f, -24, -0.36f, 0.12f, -0.22f, 1.36f, -152).FootF(0.12f, 0.4f, -20f))
                .Key(10, P(-0.32f, -40, -0.63f, 0.37f, 0.93f, 0.17f, -20, 0.16f), Ease.OutQuad)
                .Key(11, P(-0.32f, -51, -0.67f, 0.34f, 0.41f, 0.68f, -24), Ease.Linear)
                .Key(13, P(-0.11f, -31, -0.51f, 0.36f, -0.61f, 1.06f, -155, 0.06f))
                .Key(17, P(0.01f, -25, -0.25f, 0.29f, -0.1f, 1.02f, -130))
                .Key(24, P(0.05f, -22, 0.19f, -0.03f, 0.66f, 0.54f, -38, 0.13f))
                .Key(30, Rest(), Ease.InOutQuad)
                .Hit(10, 11, Front, 6, HitLevel.Low, new Vector2(0.3f, 4.6f), stun: 22, hitstop: 5, shake: 0.12f, knockdown: true, otg: true, radius: 0.12f).Vector(StrikeVector.Low).Segment(Hand, 1f)
                .Fx(8, 14, FxKind.TrailBlade).Fx(10, 10, FxKind.Dust).Sword().CancelOnHit(13).Cancel(17).Normalize(), 1, 7, 11, 14, 18, 22, 30, 37, 45, 48, 53);

            // up: the front blade lifts his guard, goes on over, and the rear one takes him off the ground
            rise = Way(new MoveDef("shiranui.rise", "Rising Wheel", 34)
                .Key(4, P(-0.17f, 10, -0.39f, -0.65f, -0.82f, 0.96f, -141, 0.02f))
                .Key(7, P(-0.19f, 5, -0.56f, 0.24f, -0.21f, 0.8f, -96))
                .Key(9, P(-0.23f, 4, -0.69f, 0.39f, 0.32f, 0.83f, -12), Ease.OutQuad)
                .Key(10, P(-0.15f, 22, -0.68f, 0.41f, 0.71f, 1.35f, 46, 0.03f), Ease.Linear)
                .Key(12, P(-0.05f, 22, -0.62f, 0.38f, 0.02f, 1.52f, 142))
                .Key(14, P(-0.05f, 22, -0.62f, 0.38f, 0.02f, 1.52f, 142))
                .Key(15, P(-0.02f, 18, -0.59f, 0.36f, -0.01f, 1.53f, 166), Ease.OutQuad)
                .Key(16, P(0.01f, 17, -0.57f, 0.29f, -0.1f, 1.55f, 193), Ease.Linear)
                .Key(17, P(0.04f, 18, -0.54f, 0.2f, -0.19f, 1.52f, 223), Ease.Linear)
                .Key(20, P(0.08f, 7, -0.3f, 0.13f, 0.03f, 1.27f, 273))
                .Key(26, P(0.03f, -20, 0.35f, -0.21f, 0.69f, 0.56f, 322, 0.14f))
                .Key(34, Rest(1), Ease.InOutQuad)
                .Hit(9, 10, Front, 4, HitLevel.Mid, new Vector2(0.2f, 0f), stun: 24, hitstop: 4, shake: 0.08f, radius: 0.1f).Vector(StrikeVector.Upward).Segment(Hand, 1f)
                .Hit(15, 17, Rear, 6, HitLevel.Mid, new Vector2(0.5f, 7.4f), stun: 28, hitstop: 7, shake: 0.18f, launch: true, heavy: true, radius: 0.12f).Vector(StrikeVector.Upward)
                .Fx(7, 12, FxKind.TrailBlade).Fx(13, 20, FxKind.TrailBladeN).Sword().JumpCancel(19).CancelOnHit(19).Cancel(22).Normalize(), 0, 7, 12, 16, 20, 26, 35, 44, 51, 56, 59, 60, 60, 61, 64, 70, 75, 78);

            // in the air: one turn before him, one blade after the other
            wheel = new MoveDef("shiranui.wheel", "Falling Wheel", 30)
                .Key(3, P(0.04f, 6, 0.37f, -0.36f, -0.28f, 2.28f, 99, 0.13f))
                .Key(5, P(0.16f, 13, 0.27f, -0.35f, -0.43f, 2.35f, 116, 0.12f).FootF(-0.35f, 0.47f, -20f))
                .Key(7, P(0.04f, -9, 0.13f, 0.14f, 1.01f, 1.54f, 6, 0.11f).FootF(0.14f, 0.45f, -20f), Ease.OutQuad)
                .Key(8, P(0.01f, -20, 0.04f, 0.48f, 0.57f, 0.99f, -50, 0.21f, 0.02f), Ease.Linear)
                .Key(10, P(0, -27, -0.15f, 0.51f, 0.29f, 0.45f, -148, 0.03f))
                .Key(12, P(0, -27, -0.15f, 0.51f, 0.29f, 0.45f, -148, 0.03f))
                .Key(13, P(-0.01f, -27, -0.23f, 0.46f, 0.24f, 0.8f, -172), Ease.OutQuad)
                .Key(14, P(-0.03f, -24, -0.39f, 0.34f, -0.06f, 0.53f, -199), Ease.Linear)
                .Key(15, P(-0.03f, -11, -0.6f, 0.09f, -0.31f, 1.14f, -253), Ease.Linear)
                .Key(18, P(-0.04f, -2, -0.55f, -0.13f, -0.16f, 1.37f, -330))
                .Key(24, P(-0.05f, -2, -0.49f, -0.17f, -0.15f, 1.39f, -330))
                .Key(30, Rest(-1), Ease.InOutQuad)
                .Hit(7, 8, Front, 5, HitLevel.Overhead, new Vector2(0.5f, 0.8f), stun: 20, hitstop: 4, shake: 0.08f, radius: 0.12f).Vector(StrikeVector.HighOverhead).Segment(Hand, 1f)
                .Hit(13, 15, Rear, 6, HitLevel.Overhead, new Vector2(1.4f, -2.4f), stun: 24, hitstop: 6, shake: 0.16f, knockdown: true, heavy: true, radius: 0.12f).Vector(StrikeVector.HighOverhead)
                .Fx(5, 10, FxKind.TrailBlade).Fx(11, 18, FxKind.TrailBladeN).Sword().Air().Normalize();

            // the Special: twice round on the run, front and rear, then off both feet, and all of him down behind the front blade
            sea = Way(new MoveDef("shiranui.sea", "Sea of Lanterns", 44)
                .Key(3, P(0, -11, 0.45f, -0.31f, 0.33f, 1.14f, -108).FootN(0.45f, 0.28f, -20f))
                .Key(6, P(-0.09f, -3, 0.41f, -0.43f, 0.29f, 1.13f, -106))
                .Key(9, P(-0.2f, -8, 0.09f, -0.26f, 1.06f, 1.09f, -4, 0.17f), Ease.OutQuad)
                .Key(10, P(-0.06f, -2, -0.1f, 0.4f, 1.02f, 1.22f, -5, 0.17f), Ease.Linear)
                .Key(13, P(-0.13f, 9, -0.67f, 0.35f, -0.07f, 1.04f, -176))
                .Key(17, P(-0.14f, 9, -0.77f, 0.25f, -0.1f, 1.05f, -176), Ease.OutQuad)
                .Key(18, P(0.05f, 1, -0.25f, 0, -0.42f, 1.47f, -180), Ease.Linear)
                .Key(21, P(0.13f, 24, -0.47f, -0.76f, -0.53f, 2.39f, -246, 0.21f).FootN(-0.47f, 0.68f, -20f).FootF(-0.76f, 0.9f, -20f))
                .Key(25, P(0.24f, 6, -0.16f, -0.44f, 0.01f, 2.5f, -244, 0.09f).FootN(-0.16f, 0.51f, -20f).FootF(-0.44f, 0.72f, -20f))
                .Key(28, P(-0.4f, 0, -0.85f, 0.11f, 1.08f, 0.52f, -356, 0.29f), Ease.OutQuad)
                .Key(29, P(-0.46f, -13, -0.82f, 0.15f, 0.99f, 0.04f, -378, 0.34f, 0.12f), Ease.Linear)
                .Key(30, P(-0.42f, -20, -0.78f, 0.18f, 1.09f, 0.15f, -382, 0.34f), Ease.Linear)
                .Key(33, P(-0.2f, -23, -0.53f, 0.29f, 0.81f, 0.37f, -395, 0.17f))
                .Key(38, P(0.03f, -22, 0.05f, 0.16f, 0.75f, 0.59f, -398, 0.14f))
                .Key(44, Rest(-1), Ease.InOutQuad)
                .Hit(9, 10, Front, 4, HitLevel.Mid, new Vector2(2.0f, 0f), stun: 26, hitstop: 4, shake: 0.1f, radius: 0.13f).Vector(StrikeVector.Mid).Segment(Hand, 1f)
                .Hit(17, 18, Rear, 5, HitLevel.Mid, new Vector2(2.2f, 0f), stun: 28, hitstop: 5, shake: 0.12f, radius: 0.16f).Vector(StrikeVector.Mid)
                .Hit(28, 30, Front, 11, HitLevel.Overhead, new Vector2(3.0f, 3.4f), stun: 30, hitstop: 10, shake: 0.3f, knockdown: true, heavy: true, radius: 0.14f, postureMul: 1.6f).Vector(StrikeVector.HighOverhead).Segment(Hand, 1f)
                .Armour(3, 10).Fx(2, 2, FxKind.Dust).Fx(6, 11, FxKind.TrailBlade).Fx(14, 20, FxKind.TrailBladeN).Fx(25, 33, FxKind.TrailBlade).Fx(11, 24, FxKind.AfterImage).Fx(28, 28, FxKind.Dust)
                .Sword().CancelOnHit(33).Cancel(36).Normalize(), 0, 8, 14, 20, 28, 40, 54, 67, 80, 103, 122, 137, 137, 137, 137, 139, 147, 159, 168, 175, 182, 190, 197, 201, 207, 210, 212, 213, 214);
            sea.meterCost = SpecialCost;

            // ===================== THE MIDDLE OF THE STAFF (Punch) =====================
            // the front blade put straight into him with the lead foot
            jab = Way(new MoveDef("shiranui.jab", "Ember Prod", 18)
                .Key(3, P(-0.08f, -21, 0.38f, -0.11f, 0.03f, 0.93f, -15))
                .Key(5, P(-0.11f, -18, 0.37f, -0.12f, 0, 0.92f, -8))
                .Key(7, P(-0.29f, -19, 0.59f, -0.71f, 0.87f, 0.93f, 2), Ease.OutQuad)
                .Key(8, P(-0.34f, -27, 0.54f, -0.76f, 1.05f, 0.91f, 0, 0.03f), Ease.Linear)
                .Key(10, P(-0.28f, -30, 0.54f, -0.75f, 0.72f, 0.93f, -8))
                .Key(14, P(0.05f, -22, 0.37f, -0.24f, 0.72f, 0.59f, -35, 0.13f))
                .Key(18, Rest(), Ease.InOutQuad)
                .Hit(7, 8, Front, 4, HitLevel.High, new Vector2(0.6f, 0f), stun: 19, hitstop: 4, shake: 0.05f, radius: 0.1f).Vector(StrikeVector.Thrust).Segment(Hand, 1f)
                .Fx(6, 9, FxKind.TrailBlade).Sword().CancelOnHit(10).Cancel(12), 0, 0, 0, 0, 8, 24, 49, 56);

            // out of a long low step the rear blade up from under
            hook = Way(new MoveDef("shiranui.hook", "Under Flame", 22)
                .Key(3, P(-0.2f, 1, -0.59f, 0.51f, -0.11f, 1.52f, 61))
                .Key(6, P(-0.28f, -15, -0.75f, 0.76f, -0.1f, 1.27f, 114))
                .Key(8, P(-0.32f, -26, -0.75f, 0.61f, 0.18f, 0.68f, 172), Ease.OutQuad)
                .Key(9, P(-0.29f, -24, -0.49f, 0.46f, 0.15f, 0.61f, 206), Ease.Linear)
                .Key(11, P(-0.26f, -23, -0.1f, 0.34f, -0.28f, 0.34f, 236, 0.06f))
                .Key(14, P(0.01f, -21, 0.29f, 0.12f, 0.33f, 0.38f, 290, 0.16f))
                .Key(18, P(0.02f, -19, 0.37f, -0.23f, 0.68f, 0.55f, 322, 0.14f))
                .Key(22, Rest(1), Ease.InOutQuad)
                .Hit(8, 9, Rear, 5, HitLevel.Mid, new Vector2(0.7f, 0f), stun: 23, hitstop: 5, shake: 0.09f, radius: 0.11f).Vector(StrikeVector.Upward)
                .Fx(6, 12, FxKind.TrailBladeN).Sword().CancelOnHit(11).Cancel(14).Normalize(), 0, 11, 23, 30, 39, 50, 65, 78, 95, 106);

            // the wrap itself, both fists behind it: it hardly hurts and makes room
            shove = Way(new MoveDef("shiranui.shove", "Wrap Shove", 24)
                .Key(3, P(-0.05f, 23, 0.58f, -0.31f, -0.19f, 2.09f, 52))
                .Key(6, P(-0.14f, 9, 0.55f, -0.3f, -0.06f, 1.64f, 78))
                .Key(8, P(-0.25f, -24, 0.33f, -0.51f, 0.59f, 1.21f, 86), Ease.OutQuad)
                .Key(9, P(-0.25f, -35, 0.25f, -0.62f, 0.69f, 1.19f, 86), Ease.Linear)
                .Key(10, P(-0.22f, -36, 0.22f, -0.67f, 0.71f, 1.25f, 84), Ease.Linear)
                .Key(13, P(-0.14f, -34, 0.33f, -0.56f, 1.14f, 1.42f, 55, 0.1f))
                .Key(18, P(0.01f, -27, 0.39f, -0.34f, 1.08f, 0.84f, -10, 0.17f))
                .Key(24, Rest(), Ease.InOutQuad)
                .Hit(8, 10, Wrap, 3, HitLevel.Mid, new Vector2(3.4f, 0.3f), stun: 24, hitstop: 6, shake: 0.12f, radius: 0.16f, postureMul: 1.4f).Vector(StrikeVector.Thrust)
                .Fx(8, 8, FxKind.Dust).CancelOnHit(12).Cancel(15), 2, 2, 2, 4, 11, 25, 43, 57, 66, 68);

            // down on his heels, the front blade at the shins
            lowJab = Way(new MoveDef("shiranui.lowJab", "Shin Prod", 19)
                .Key(3, P(-0.39f, -18, 0.49f, -0.38f, 0.01f, 0.78f, -25))
                .Key(5, P(-0.36f, -15, 0.57f, -0.44f, 0.1f, 0.84f, -22))
                .Key(7, P(-0.41f, -25, 0.67f, -0.59f, 1.17f, 0.45f, -14, 0.34f, 0.04f), Ease.OutQuad)
                .Key(8, P(-0.45f, -23, 0.6f, -0.64f, 0.97f, 0.36f, -14, 0.11f), Ease.Linear)
                .Key(10, P(-0.42f, -30, 0.59f, -0.68f, 0.51f, 0.56f, -18).FootN(0.59f, 0.26f, -20f))
                .Key(14, P(-0.01f, -23, 0.53f, -0.4f, 0.76f, 0.59f, -34, 0.1f))
                .Key(19, Rest(), Ease.InOutQuad)
                .Hit(7, 8, Front, 4, HitLevel.Low, new Vector2(0.5f, 0f), stun: 19, hitstop: 4, shake: 0.05f, otg: true, radius: 0.1f).Vector(StrikeVector.Thrust).Segment(Hand, 1f)
                .Fx(6, 9, FxKind.TrailBlade).Sword().CancelOnHit(10).Cancel(12), 0, 5, 10, 14, 20, 28, 37, 43, 44);

            // off his feet and down on the man on the floor
            pin = Way(new MoveDef("shiranui.pin", "Grave Light", 26)
                .Key(4, P(-0.06f, 3, -0.54f, 0.66f, -0.08f, 1.18f, -71).FootN(-0.54f, 0.28f, -20f))
                .Key(7, P(0.01f, 1, -0.17f, 0.29f, 0.17f, 1.25f, -71).FootN(-0.17f, 0.32f, -20f))
                .Key(10, P(-0.22f, -16, 0.3f, -0.05f, 0.81f, 0.39f, -50, 0.18f), Ease.OutQuad)
                .Key(11, P(-0.31f, -17, 0.26f, -0.08f, 0.72f, 0.17f, -30, 0.2f), Ease.Linear)
                .Key(12, P(-0.36f, -17, 0.25f, -0.13f, 0.65f, 0.09f, -22, 0.15f), Ease.Linear)
                .Key(15, P(-0.39f, -26, 0.27f, -0.21f, 0.51f, 0.03f, -16, 0.07f).FootF(-0.21f, 0.33f, -20f))
                .Key(20, P(-0.06f, -26, 0.33f, -0.11f, 0.58f, 0.34f, -39, 0.15f))
                .Key(26, Rest(), Ease.InOutQuad)
                .Hit(10, 12, Front, 6, HitLevel.Mid, new Vector2(0.4f, 0.8f), stun: 20, hitstop: 7, shake: 0.18f, otg: true, radius: 0.13f).Vector(StrikeVector.Thrust).Segment(Hand, 1f)
                .Fx(8, 13, FxKind.TrailBlade).Fx(10, 10, FxKind.Dust).Sword().CancelOnHit(14).Cancel(17), 0, 2, 5, 8, 10, 12, 15, 18, 21, 23, 25, 27, 31);

            airJab = new MoveDef("shiranui.airJab", "Falling Prod", 22)
                .Key(3, P(-0.28f, 8, -0.33f, -0.76f, 0.21f, 1.47f, -2).FootF(-0.76f, 0.46f, -20f))
                .Key(5, P(-0.21f, 8, -0.11f, -0.72f, 0.24f, 1.47f, -6).FootF(-0.72f, 0.56f, -20f))
                .Key(7, P(-0.05f, -16, 0.53f, -0.44f, 0.73f, 1.18f, -30, 0.26f, 0.03f).FootF(-0.44f, 0.3f, -20f), Ease.OutQuad)
                .Key(9, P(-0.07f, -17, 0.65f, -0.23f, 1.14f, 0.65f, -33, 0.34f), Ease.Linear)
                .Key(11, P(-0.06f, -20, 0.74f, 0.05f, 0.94f, 0.44f, -35, 0.32f), Ease.Linear)
                .Key(14, P(-0.23f, -28, 0.7f, -0.06f, 0.66f, 0.19f, -36, 0.16f))
                .Key(22, Rest(), Ease.InOutQuad)
                .Hit(7, 11, Front, 5, HitLevel.Overhead, new Vector2(1.0f, 0.4f), stun: 18, hitstop: 4, shake: 0.08f, radius: 0.1f).Vector(StrikeVector.Thrust).Segment(Hand, 1f)
                .Fx(6, 12, FxKind.TrailBlade).Sword().Air();

            // ===================== THE LEGS (Kick) =====================
            // the lead foot off the floor and into his ribs
            kick = Way(new MoveDef("shiranui.kick", "Reed Kick", 20)
                .Key(3, P(0.01f, 2, 0.29f, -0.28f, -0.12f, 0.52f, -96, 0.06f))
                .Key(6, P(0.03f, 28, 0.39f, -0.31f, -0.41f, 0.98f, -137).FootN(0.39f, 0.57f, -20f))
                .Key(8, P(0.12f, 49, 0.68f, -0.43f, -0.53f, 0.55f, -160, 0.16f, 0.18f).FootN(1.06f, 1.5f, 100f), Ease.OutQuad)
                .Key(9, P(0.12f, 59, 0.88f, -0.48f, -0.51f, 0.58f, -170, 0.34f, 0.54f).FootN(1.13f, 1.77f, 100f), Ease.Linear)
                .Key(11, P(0.08f, 60, 0.64f, -0.38f, -0.42f, 0.86f, -150).FootN(0.64f, 1.27f, -20f))
                .Key(15, P(0.12f, 6, 0.46f, -0.28f, 0.37f, 0.56f, -68, 0.2f).FootN(0.46f, 0.47f, -20f))
                .Key(20, Rest(), Ease.InOutQuad)
                .Hit(8, 9, LeftBoot, 4, HitLevel.Mid, new Vector2(0.9f, 0f), stun: 20, hitstop: 4, shake: 0.07f, radius: 0.18f)
                .Fx(7, 10, FxKind.TrailFootN).CancelOnHit(11).Cancel(13), 1, 7, 14, 20, 27, 34, 41, 46, 51);

            // round with his back to him, and the heel comes over
            heel = Way(new MoveDef("shiranui.heel", "Turning Heel", 25)
                .Key(3, P(-0.2f, 18, 0.18f, -0.75f, -0.32f, 0.78f, -115))
                .Key(6, P(-0.06f, 52, 0.03f, -0.42f, -0.04f, 1.11f, -157))
                .Key(9, P(0.08f, 70, 0.02f, 0.86f, -0.07f, 1.11f, -200, 0, 0.4f).FootF(1.3f, 1.16f, 100f), Ease.OutQuad)
                .Key(10, P(0.07f, 84, 0.05f, 0.76f, -0.11f, 0.96f, -230, 0, 0.6f).FootF(0.93f, 2.03f, 100f), Ease.Linear)
                .Key(12, P(0.03f, 64, 0.12f, -0.16f, -0.13f, 0.99f, -290).FootF(-0.16f, 1.3f, -20f))
                .Key(15, P(0.09f, -16, 0.21f, -0.41f, 0.2f, 1.14f, -331).FootF(-0.41f, 0.72f, -20f))
                .Key(20, P(0.07f, -19, 0.31f, -0.29f, 0.69f, 0.66f, -393, 0.09f))
                .Key(25, Rest(-1), Ease.InOutQuad)
                .Hit(9, 10, RightBoot, 6, HitLevel.High, new Vector2(1.6f, 0f), stun: 25, hitstop: 6, shake: 0.12f, heavy: true, radius: 0.19f)
                .Fx(7, 11, FxKind.TrailFootF).CancelOnHit(12).Cancel(15).Normalize(), 1, 8, 14, 20, 27, 35, 41, 44, 47, 50);

            push = Way(new MoveDef("shiranui.push", "Push Kick", 24)
                .Key(3, P(-0.03f, -4, 0.44f, 0.42f, 1.05f, 1.1f, -18, 0.21f).FootF(0.42f, 0.6f, -20f))
                .Key(6, P(-0.15f, 28, 0.29f, 0.69f, 0.67f, 0.76f, -2, 0.11f).FootF(0.69f, 1.28f, -20f))
                .Key(9, P(-0.02f, 62, -0.18f, 0.83f, 0, 0.81f, 20, 0.01f, 0.6f).FootF(1.02f, 1.96f, 100f), Ease.OutQuad)
                .Key(10, P(-0.01f, 72, -0.26f, 0.87f, -0.22f, 0.72f, 23, -0.06f, 0.6f).FootF(1.09f, 1.9f, 100f), Ease.Linear)
                .Key(11, P(0.02f, 73, -0.21f, 0.92f, -0.19f, 0.95f, 22, 0, 0.6f).FootF(1.18f, 1.8f, 100f), Ease.Linear)
                .Key(14, P(-0.04f, 59, 0.02f, 0.86f, 0.48f, 1.22f, 4, 0.01f).FootF(0.86f, 1.28f, -20f))
                .Key(19, P(0.03f, 2, 0.27f, 0.28f, 0.8f, 0.73f, -32, 0.21f))
                .Key(24, Rest(), Ease.InOutQuad)
                .Hit(9, 11, RightBoot, 5, HitLevel.Mid, new Vector2(2.6f, 0.2f), stun: 24, hitstop: 6, shake: 0.12f, radius: 0.2f).Vector(StrikeVector.Thrust)
                .Fx(8, 12, FxKind.TrailFootF).CancelOnHit(13).Cancel(16), 0, 1, 1, 1, 4, 12, 24, 38, 45, 48);

            // back: two steps, round, and the left foot comes out of the turn. It fells him
            gyre = Way(new MoveDef("shiranui.gyre", "Marsh Gyre", 30)
                .Key(4, P(-0.11f, 11, -0.22f, 0.35f, -0.2f, 0.97f, -126))
                .Key(7, P(-0.15f, 16, -0.65f, 0.34f, -0.87f, 0.67f, -170, 0.15f))
                .Key(10, P(-0.05f, 28, 0.58f, 0.16f, -0.13f, 1.2f, -220, 0, 0.44f).FootN(0.68f, 2.01f, 100f), Ease.OutQuad)
                .Key(11, P(-0.06f, 25, 0.68f, 0.18f, -0.04f, 1.19f, -239, 0, 0.54f).FootN(0.77f, 2.05f, 100f), Ease.Linear)
                .Key(12, P(-0.08f, 18, 0.55f, 0.24f, -0.03f, 1.12f, -267, 0, 0.16f).FootN(0.86f, 1.47f, 100f), Ease.Linear)
                .Key(15, P(-0.11f, 2, -0.01f, 0.31f, 0.15f, 1.02f, -323).FootN(-0.01f, 0.35f, -20f))
                .Key(20, P(0.07f, -7, 0.19f, 0.08f, 0.72f, 0.78f, -369, 0.07f))
                .Key(30, Rest(-1), Ease.InOutQuad)
                .Hit(10, 12, LeftBoot, 7, HitLevel.High, new Vector2(1.6f, 2.4f), stun: 26, hitstop: 7, shake: 0.18f, knockdown: true, heavy: true, radius: 0.19f, postureMul: 1.2f)
                .Fx(8, 13, FxKind.TrailFootN).Fx(5, 9, FxKind.AfterImage).CancelOnHit(14).Cancel(18).Normalize(), 0, 9, 17, 24, 29, 33, 37, 45, 54, 60, 63);

            lowKick = Way(new MoveDef("shiranui.lowKick", "Low Kick", 22)
                .Key(3, P(-0.02f, -7, 0.42f, -0.14f, -0.23f, 1.2f, -2))
                .Key(6, P(-0.1f, 7, 0.6f, -0.23f, -0.17f, 1.3f, 22))
                .Key(8, P(-0.1f, 26, 0.66f, -0.4f, -0.04f, 1.29f, 40, 0, 0.41f).FootN(0.78f, -0.3f, 100f), Ease.OutQuad)
                .Key(9, P(-0.1f, 27, 0.64f, -0.41f, -0.05f, 1.24f, 43, 0, 0.4f).FootN(0.77f, -0.3f, 100f), Ease.Linear)
                .Key(10, P(-0.09f, 28, 0.63f, -0.42f, -0.05f, 1.21f, 42, 0, 0.38f).FootN(0.76f, -0.29f, 100f), Ease.Linear)
                .Key(13, P(-0.05f, 4, 0.56f, -0.34f, 0.41f, 1.22f, 17))
                .Key(17, P(0.07f, -16, 0.44f, -0.23f, 1.03f, 1.02f, -15, 0.16f))
                .Key(22, Rest(), Ease.InOutQuad)
                .Hit(8, 10, LeftBoot, 4, HitLevel.Low, new Vector2(0.3f, 3.2f), stun: 18, hitstop: 4, shake: 0.08f, knockdown: true, otg: true, radius: 0.15f)
                .Fx(7, 11, FxKind.TrailFootN).Fx(8, 8, FxKind.Dust).CancelOnHit(12).Cancel(15), 1, 6, 11, 16, 22, 27, 34, 39, 39, 39, 40);

            // in the air: twice round on one leg
            airKick = new MoveDef("shiranui.airKick", "Twin Swoop", 28)
                .Key(3, P(-0.35f, 1, -0.6f, -0.03f, -0.01f, 1.14f, 60).FootN(-0.6f, 0.86f, -20f))
                .Key(6, P(-0.25f, 4, 1.01f, -0.41f, 0.1f, 1.12f, 120, 0, 0.46f).FootN(1.44f, 0.88f, 100f), Ease.OutQuad)
                .Key(7, P(-0.25f, -2, 0.36f, -0.13f, -0.13f, 0.94f, 180).FootN(0.38f, 0.67f, 100f), Ease.Linear)
                .Key(10, P(-0.35f, 0, -0.79f, 0.03f, -0.12f, 0.76f, 290).FootN(-0.79f, 0.86f, -20f))
                .Key(14, P(-0.25f, 4, 0.87f, -0.4f, 0.27f, 0.86f, 340, 0, 0.32f).FootN(1.3f, 0.88f, 100f), Ease.OutQuad)
                .Key(15, P(-0.25f, 0, 0.68f, -0.24f, 0.31f, 0.94f, 380, 0, 0.12f).FootN(1.11f, 0.89f, 100f), Ease.Linear)
                .Key(20, P(-0.35f, -2, 0.2f, -0.08f, 0.26f, 0.92f, 380).FootN(0.2f, 0.86f, -20f))
                .Key(24, P(-0.35f, -2, 0.2f, -0.08f, 0.26f, 0.92f, 380).FootN(0.2f, 0.86f, -20f))
                .Key(28, Rest(1), Ease.InOutQuad)
                .Hit(6, 7, LeftBoot, 3, HitLevel.Overhead, new Vector2(0.4f, 1.2f), stun: 20, hitstop: 4, shake: 0.06f, radius: 0.17f)
                .Hit(14, 15, LeftBoot, 4, HitLevel.Overhead, new Vector2(1.6f, 0.4f), stun: 20, hitstop: 5, shake: 0.1f, radius: 0.17f)
                .Fx(5, 9, FxKind.TrailFootN).Fx(13, 17, FxKind.TrailFootN).Air().Normalize();

            // ===================== THE LINKS =====================
            // every blow goes on, on every button. Weapon is always the other end of the staff: what the front one began the rear one ends
            Link(cut, p: hook, k: kick, s: quick);
            Link(quick, p: jab, k: heel, s: reverse);
            Link(reverse, p: hook, k: push, s: turn);
            Link(lunge, p: hook, k: heel, s: quick);
            Link(retreat, p: lunge, k: push, s: lunge);
            Link(sweep, p: hook, k: heel, s: quick);
            Link(rise, p: jab, k: heel, s: reverse);
            Link(jab, p: hook, k: kick, s: quick);
            Link(hook, p: shove, k: heel, s: reverse);
            Link(shove, p: jab, k: push, s: lunge);
            Link(lowJab, p: hook, k: lowKick, s: quick);
            Link(kick, p: jab, k: heel, s: cut);
            Link(heel, p: hook, k: gyre, s: quick);
            Link(push, p: jab, k: gyre, s: lunge);
            // what lies on the floor
            Link(turn, p: pin, k: lowKick, s: sweep);
            Link(sea, p: pin, k: lowKick, s: sweep);
            Link(gyre, p: pin, k: lowKick, s: sweep);
            Link(pin, p: lowJab, k: lowKick, s: sweep);
            Link(lowKick, p: hook, k: heel, s: quick);

            // Kage's own kick ends his as with the family, but leads into this weapon's thrust and not into Mizuchi's
            if (family.arts?.turningKick is { } spin)
            {
                turningKick = Legs(spin, spin.id, spin.display);
                turningKick.chain[Btn.S] = lunge;
            }
        }

        /// <summary>The next blow on Weapon is one of the wheel: whoever holds the button goes on into it by himself (Fighter.Shiranui.cs).</summary>
        internal bool GoesRound(MoveDef m) => m.chain.TryGetValue(Btn.S, out var next) && Wheels(next);

        /// <summary>The blows that come out of another without a pause.</summary>
        internal bool Wheels(MoveDef m) => m == quick || m == reverse || m == turn;

        static void Link(MoveDef from, MoveDef p, MoveDef k, MoveDef s)
        {
            from.chain[Btn.P] = p;
            from.chain[Btn.K] = k;
            from.chain[Btn.S] = s;
        }

        /// <summary>
        /// Carries him as the take goes: where his hips are at the end of each frame from the first on, in centimetres ahead of where he began. The foot that bears him stands still so.
        /// Where a take strikes on the spot he skips in with it, both feet just off the deck.
        /// </summary>
        static MoveDef Way(MoveDef m, params int[] cm)
        {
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
                return b switch { Btn.P => airJab, Btn.K => airKick, Btn.S => wheel, _ => null };
            var foe = self != null ? self.opponent : null;
            float near = foe != null ? Mathf.Abs(foe.transform.position.x - self.transform.position.x) : 99f;
            bool dashing = self != null && self.IsForwardDash;
            switch (b)
            {
                case Btn.P:
                    if (dy < 0) return foe != null && foe.state == FState.Down && near < 1.6f ? pin : lowJab;
                    if (fwd > 0 || dashing) return near < 0.85f && foe.CanBeThrown ? throwGrab : shove;
                    return jab;
                case Btn.K:
                    if (dy < 0) return lowKick;
                    if (fwd > 0) return push;
                    return fwd < 0 ? gyre : kick;
                case Btn.S:
                    if (dy < 0) return sweep;
                    if (dy > 0) return rise;
                    if (fwd > 0 || dashing) return lunge;
                    return fwd < 0 ? retreat : cut;
                case Btn.X: return sea;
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
                    cut, quick, reverse, turn, lunge, retreat, sweep, rise, wheel, sea, jab, hook, shove, lowJab, pin, airJab, kick, heel, push, gyre, lowKick, airKick,
                    throwGrab, throwWhiff, roll, backflip, getUp, getUpFront,
                }) yield return m;
                if (_family.arts != null)
                    foreach (var m in _family.arts.All) yield return m == _family.arts.turningKick ? turningKick : m;
            }
        }
    }
}
