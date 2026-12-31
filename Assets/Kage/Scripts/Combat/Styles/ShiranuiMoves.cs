using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Shiranui, the twinblade staff (docs/weapon-moves/shiranui.md): a green flame at each end of one shaft, held on either side of its middle and turned about it. The
    /// live end changes from window to window: what the front blade began the rear one ends. A front cut that lands can be cut short into <see cref="Quick"/>, a reverse with no windup
    /// (<see cref="ShiranuiStyle"/>); any other time the same press is the slow reverse, which a guard can punish.
    /// <para>
    /// The poses and the steps are taken from the drawings (Tools/kage_combat/characters/kage_shiranui.py), where the frames and windows stand once more: change both.
    /// <c>Blade</c> is the front end, <c>BladeN</c> the rear one (<see cref="WeaponStyle.rearTo"/>). A window has one of them and the other hits nothing. Kicks are the spear
    /// family's under this weapon's links, but for the one in the air.
    /// </para>
    /// </summary>
    public sealed class ShiranuiMoves : StyledMoves
    {
        public const string CutId = "shiranui.cut";

        // the string, the Weapon button with a direction, the middle of the staff (Punch) and the legs (Kick)
        public readonly MoveDef cut, reverse;
        public readonly MoveDef lunge, retreat, sweep, rise, wheel;
        public readonly MoveDef jab, hook, shove, lowJab, pin, airJab;
        public readonly MoveDef kick, push, lowKick, airKick, turningKick;

        readonly SpearMoves _family;

        static readonly HitPoint[] Front = { HitPoint.Blade }, Rear = { HitPoint.BladeN }, Wrap = { HitPoint.FistF, HitPoint.Fist }, Boot = { HitPoint.FootF, HitPoint.ShinF };
        /// <summary>Where the front blade begins between the guard point and its tip: the lily. The shaft strikes nothing.</summary>
        const float Lily = 0.28f;

        /// <summary>
        /// The height of the hips and the lean, the two feet, then the fist nearer to the front blade and the way that blade points. slide: the shaft pushed on through his hands.
        /// ahead: how far the hips go out over the feet. The angle runs on through a turn of the staff and is never wrapped.
        /// </summary>
        static Pose P(float hip, float lean, float front, float back, float x, float y, float blade, float slide = 0f, float ahead = 0f) =>
            new Pose().Hip(ahead, hip, lean * 0.3f).Chest(lean * 0.7f).Head(lean * -0.8f).Feet(front, back).HandF(x, y).Blade(blade).Grip().GripSpan(-0.326f, -0.5f).ShaftSlide(slide);

        /// <summary>The stance: the front blade low before him, the rear one behind his shoulder. turns: whole turns the staff has made on the way there.</summary>
        static Pose Rest(int turns = 0) => P(-0.08f, -12, 0.49f, -0.44f, 0.47f, 0.49f, -38 + 360 * turns, 0.04f);

        // ===================== WHAT A LANDED CUT OPENS =====================
        /// <summary>The end of the string, out of either reverse: he goes round with the staff level about him, the front blade out of the turn and the rear one after it as he sinks.</summary>
        public static readonly MoveDef Turn = Way(new MoveDef("shiranui.turn", "Marsh-Fire Turn", 50)
            .Key(5, P(-0.08f, 2, -0.15f, -0.63f, 0.21f, 0.91f, -5))
            .Key(9, P(-0.08f, 3, -0.39f, 0.05f, -0.23f, 1.03f, -177))
            .Key(12, P(-0.05f, 7, -0.43f, 0.55f, -0.01f, 0.96f, -159))
            .Key(14, P(-0.13f, 1, -0.4f, 0.56f, 0.99f, 0.95f, -3, 0.18f), Ease.OutQuad)
            .Key(15, P(-0.14f, 1, -0.39f, 0.57f, 0.98f, 0.95f, -3, 0.18f), Ease.Linear)
            .Key(16, P(-0.16f, 2, -0.38f, 0.57f, 0.96f, 0.93f, -3, 0.16f), Ease.Linear)
            .Key(17, P(-0.17f, 2, -0.36f, 0.56f, 0.92f, 0.9f, -4, 0.13f), Ease.Linear)
            .Key(19, P(-0.18f, -4, -0.39f, 0.52f, 0.19f, 0.93f, -171))
            .Key(22, P(-0.16f, -19, -0.45f, 0.5f, 0.13f, 1.02f, -177), Ease.OutQuad)
            .Key(23, P(-0.16f, -20, -0.45f, 0.49f, 0.13f, 1.01f, -177), Ease.Linear)
            .Key(24, P(-0.16f, -22, -0.47f, 0.49f, 0.13f, 1, -176), Ease.Linear)
            .Key(25, P(-0.18f, -21, -0.51f, 0.47f, 0.1f, 0.94f, -173), Ease.Linear)
            .Key(27, P(-0.11f, 4, -0.21f, 0.48f, 0.15f, 0.83f, -55))
            .Key(33, P(-0.02f, 5, -0.14f, 0.16f, 0.2f, 0.92f, -29))
            .Key(40, P(0.02f, 1, -0.05f, -0.12f, 0.31f, 0.6f, -37, 0.02f))
            .Key(50, Rest(), Ease.InOutQuad)
            .Hit(14, 17, Front, 4, HitLevel.Mid, new Vector2(0.5f, 0f), stun: 22, hitstop: 4, shake: 0.08f, radius: 0.09f).Vector(StrikeVector.Mid).Segment(Lily, 1f)
            .Hit(22, 25, Rear, 9, HitLevel.Mid, new Vector2(3.2f, 1.4f), stun: 26, hitstop: 8, shake: 0.22f, knockdown: true, heavy: true, radius: 0.09f, postureMul: 1.3f).Vector(StrikeVector.Mid)
            .Fx(11, 18, FxKind.TrailBlade).Fx(19, 27, FxKind.TrailBladeN).Fx(14, 14, FxKind.Dust).Sword().Normalize(), 0, 4, 10, 10, 20, 28, 34, 37, 38, 39, 39, 42, 47, 37, 37, 36, 37, 41, 41, 42, 43, 44, 44, 45, 47, 36, 36, 37, 37, 35, 32, 29, 29, 27, 26, 24, 24, 22, 21, 21, 19, 19, 18, 18, 18, 12, -2, -18, -29);

        /// <summary>
        /// The faster reverse a front cut that landed is cut short into, with the other end (<see cref="ShiranuiStyle"/>). No button plays it: guarded or missed, the cut leads
        /// only to <see cref="reverse"/>, which lands five frames later.
        /// </summary>
        public static readonly MoveDef Quick = Way(new MoveDef("shiranui.quick", "Answering Flame", 33)
            .Key(2, P(-0.21f, 7, 0.35f, -0.58f, 0.06f, 0.73f, -62))
            .Key(4, P(-0.2f, 9, 0.35f, -0.58f, -0.27f, 1.26f, -118))
            .Key(6, P(-0.56f, 1, 0.23f, -0.7f, 0.09f, 0.64f, -181), Ease.OutQuad)
            .Key(7, P(-0.57f, 1, 0.23f, -0.7f, 0.09f, 0.64f, -184), Ease.Linear)
            .Key(8, P(-0.58f, 2, 0.24f, -0.7f, 0.09f, 0.64f, -191), Ease.Linear)
            .Key(9, P(-0.56f, 1, 0.24f, -0.69f, 0.11f, 0.69f, -199), Ease.Linear)
            .Key(10, P(-0.44f, -28, 0.27f, -0.66f, 0.34f, 0.92f, -228))
            .Key(13, P(-0.39f, -31, 0.3f, -0.63f, 0.43f, 0.97f, -261))
            .Key(18, P(-0.36f, -27, 0.34f, -0.59f, 0.54f, 0.89f, -315))
            .Key(24, P(-0.2f, -15, 0.42f, -0.51f, 0.62f, 0.54f, -380))
            .Key(28, P(-0.07f, -7, 0.49f, -0.44f, 0.43f, 0.5f, -398, 0.04f))
            .Key(33, Rest(-1), Ease.InOutQuad)
            .Hit(6, 9, Rear, 8, HitLevel.Mid, new Vector2(0.9f, 0f), stun: 24, hitstop: 6, shake: 0.12f, heavy: true, radius: 0.09f).Vector(StrikeVector.HighOverhead)
            .Fx(3, 11, FxKind.TrailBladeN).Sword().Cancel(13).Normalize(), 0, 0, 0, 0, 8, 12, 12, 12, 11, 8, 8, 7, 5, 5, 4, 2, 1, 1, 0, -1, -3, -4, -7, -7, -10, -13, -13, -14);

        static ShiranuiMoves() => Quick.chain[Btn.S] = Turn;

        public ShiranuiMoves(SpearMoves family) : base(family)
        {
            _family = family;

            // ===================== THE STRING (Weapon) =====================
            // 1: the front blade over and down through him, both feet where they stand. 10 / 4 / 15
            cut = new MoveDef(CutId, "Lantern Cut", 29)
                .Key(4, P(-0.19f, -4, 0.57f, -0.36f, 0.17f, 1.36f, 66))
                .Key(7, P(-0.21f, -5, 0.59f, -0.34f, 0.04f, 1.44f, 84))
                .Key(9, P(-0.13f, -7, 0.48f, -0.45f, 0.31f, 1.31f, 50))
                .Key(10, P(-0.26f, -13, 0.35f, -0.58f, 0.93f, 0.82f, 8, 0.03f), Ease.OutQuad)
                .Key(11, P(-0.28f, -15, 0.34f, -0.59f, 0.94f, 0.69f, -1, 0.06f), Ease.Linear)
                .Key(12, P(-0.3f, -18, 0.32f, -0.61f, 0.92f, 0.54f, -12, 0.09f), Ease.Linear)
                .Key(13, P(-0.3f, -19, 0.32f, -0.61f, 0.91f, 0.52f, -13, 0.09f), Ease.Linear)
                .Key(14, P(-0.29f, -20, 0.32f, -0.62f, 0.91f, 0.48f, -16, 0.1f))
                .Key(18, P(-0.25f, -23, 0.35f, -0.58f, 0.82f, 0.26f, -26, 0.19f))
                .Key(23, P(-0.11f, -20, 0.45f, -0.48f, 0.66f, 0.47f, -34, 0.08f))
                .Key(29, Rest(), Ease.InOutQuad)
                .Hit(10, 13, Front, 7, HitLevel.Mid, new Vector2(0.4f, 0f), stun: 21, hitstop: 5, shake: 0.08f, radius: 0.09f).Vector(StrikeVector.HighOverhead).Segment(Lily, 1f)
                .Fx(8, 15, FxKind.TrailBlade).Sword().Cancel(16);

            // 2: the staff goes on round and the rear blade comes over his head. Guarded, it leaves him 19 frames to answer for
            reverse = new MoveDef("shiranui.reverse", "Reverse Flame", 34)
                .Key(3, P(-0.19f, 15, 0.54f, -0.39f, -0.01f, 0.75f, -62))
                .Key(6, P(-0.12f, 9, 0.5f, -0.43f, -0.32f, 1.28f, -112))
                .Key(8, P(-0.16f, 6, 0.4f, -0.53f, -0.08f, 1.38f, -145))
                .Key(10, P(-0.3f, 3, 0.33f, -0.61f, 0.08f, 0.93f, -170))
                .Key(11, P(-0.41f, 2, 0.29f, -0.64f, 0.05f, 0.77f, -180), Ease.OutQuad)
                .Key(12, P(-0.41f, 2, 0.29f, -0.64f, 0.05f, 0.78f, -183), Ease.Linear)
                .Key(13, P(-0.4f, 2, 0.3f, -0.64f, 0.05f, 0.8f, -190), Ease.Linear)
                .Key(14, P(-0.4f, 2, 0.3f, -0.63f, 0.06f, 0.82f, -198), Ease.Linear)
                .Key(15, P(-0.34f, -27, 0.33f, -0.6f, 0.28f, 1.04f, -226))
                .Key(19, P(-0.32f, -30, 0.36f, -0.57f, 0.46f, 1.03f, -274))
                .Key(24, P(-0.27f, -22, 0.41f, -0.53f, 0.54f, 0.8f, -357))
                .Key(29, P(-0.1f, -7, 0.48f, -0.45f, 0.46f, 0.49f, -395, 0.04f))
                .Key(34, Rest(-1), Ease.InOutQuad)
                .Hit(11, 14, Rear, 8, HitLevel.Mid, new Vector2(0.9f, 0f), stun: 22, hitstop: 6, shake: 0.1f, radius: 0.09f).Vector(StrikeVector.HighOverhead)
                .Fx(8, 16, FxKind.TrailBladeN).Sword().Cancel(18).Normalize();

            // ===================== WEAPON AND A DIRECTION =====================
            // forward: the lead foot goes out along the deck and the front blade with it
            lunge = new MoveDef("shiranui.lunge", "Wandering Light", 38)
                .Key(4, P(-0.11f, -15, 0.5f, -0.47f, 0.24f, 0.95f, -14))
                .Key(8, P(-0.09f, -15, 0.52f, -0.44f, 0.2f, 1.07f, -3))
                .Key(10, P(-0.22f, -12, 0.65f, -0.58f, 0.54f, 0.88f, -2).FootN(0.65f, 0.26f, -20f))
                .Key(12, P(-0.48f, -18, 0.7f, -0.73f, 1.23f, 0.66f, -1, 0.27f), Ease.OutQuad)
                .Key(13, P(-0.49f, -19, 0.7f, -0.74f, 1.24f, 0.66f, -1, 0.27f), Ease.Linear)
                .Key(14, P(-0.48f, -20, 0.7f, -0.74f, 1.24f, 0.66f, -1, 0.27f), Ease.Linear)
                .Key(16, P(-0.47f, -23, 0.7f, -0.74f, 1.25f, 0.67f, -1, 0.26f), Ease.Linear)
                .Key(17, P(-0.46f, -26, 0.69f, -0.75f, 1.25f, 0.65f, -2, 0.24f))
                .Key(22, P(-0.36f, -23, 0.64f, -0.7f, 1.01f, 0.54f, -9, 0.11f).FootN(0.64f, 0.27f, -20f))
                .Key(28, P(-0.11f, -5, 0.51f, -0.51f, 0.62f, 0.55f, -24, 0.07f))
                .Key(33, P(-0.15f, -4, 0.49f, -0.48f, 0.4f, 0.39f, -38, 0.06f))
                .Key(38, Rest(), Ease.InOutQuad)
                .Hit(12, 16, Front, 9, HitLevel.Mid, new Vector2(2.2f, 0.2f), stun: 22, hitstop: 6, shake: 0.14f, heavy: true, radius: 0.08f, postureMul: 1.15f).Vector(StrikeVector.Thrust).Segment(Lily, 1f)
                .Fx(10, 17, FxKind.TrailBlade).Fx(12, 12, FxKind.Dust).Sword();

            // back: off both feet and away, and the rear blade comes down where he stood
            retreat = new MoveDef("shiranui.retreat", "Parting Flame", 38)
                .Key(3, P(-0.05f, -9, 0.49f, -0.55f, 0.08f, 0.95f, -66))
                .Key(6, P(0.16f, -9, 0.37f, -0.28f, -0.28f, 1.55f, -116))
                .Key(8, P(0.24f, -20, 0.08f, -0.07f, 0, 1.83f, -149).FootN(0.08f, 0.33f, -20f))
                .Key(10, P(0.29f, -25, 0.05f, -0.22f, 0.24f, 1.63f, -172))
                .Key(11, P(0.29f, -26, 0.07f, -0.29f, 0.28f, 1.5f, -180).FootF(-0.29f, 0.25f, -20f), Ease.OutQuad)
                .Key(12, P(0.28f, -26, 0.08f, -0.32f, 0.24f, 1.57f, -184).FootF(-0.32f, 0.26f, -20f), Ease.Linear)
                .Key(13, P(0.27f, -26, 0.12f, -0.37f, 0.22f, 1.57f, -192, -0.09f).FootF(-0.37f, 0.25f, -20f), Ease.Linear)
                .Key(14, P(0.23f, -26, 0.21f, -0.43f, 0.23f, 1.53f, -200, 0.01f).FootF(-0.43f, 0.27f, -20f), Ease.Linear)
                .Key(15, P(-0.01f, -32, 0.44f, -0.57f, 0.36f, 1.34f, -226))
                .Key(20, P(-0.08f, -34, 0.44f, -0.5f, 0.51f, 1.26f, -281))
                .Key(26, P(-0.03f, -21, 0.44f, -0.5f, 0.52f, 1.03f, -360))
                .Key(32, P(0.01f, -13, 0.44f, -0.5f, 0.36f, 0.83f, -395))
                .Key(38, Rest(-1), Ease.InOutQuad)
                .Hit(11, 14, Rear, 7, HitLevel.Mid, new Vector2(2.0f, 0f), stun: 20, hitstop: 5, shake: 0.1f, radius: 0.09f).Vector(StrikeVector.HighOverhead)
                .Fx(4, 4, FxKind.Dust).Fx(8, 16, FxKind.TrailBladeN).Fx(16, 16, FxKind.Dust).Sword().Normalize();

            // down: out of a squat the front blade goes round outside him at the shins. The rear one stays by his shoulder
            sweep = new MoveDef("shiranui.sweep", "Reed Sweep", 36)
                .Key(4, P(-0.33f, -13, 0.54f, -0.39f, -0.26f, 0.27f, -127, 0.04f))
                .Key(7, P(-0.31f, -3, 0.43f, -0.5f, 0.2f, 0.15f, -65, 0.1f))
                .Key(9, P(-0.42f, -7, 0.35f, -0.58f, 0.69f, 0.21f, -23, 0.11f))
                .Key(11, P(-0.52f, -10, 0.29f, -0.64f, 0.9f, 0.22f, -21, 0.18f), Ease.OutQuad)
                .Key(12, P(-0.52f, -11, 0.29f, -0.64f, 0.9f, 0.22f, -21, 0.18f), Ease.Linear)
                .Key(13, P(-0.52f, -12, 0.29f, -0.64f, 0.9f, 0.21f, -21, 0.17f), Ease.Linear)
                .Key(14, P(-0.52f, -14, 0.3f, -0.63f, 0.89f, 0.21f, -22, 0.16f), Ease.Linear)
                .Key(15, P(-0.48f, -25, 0.31f, -0.62f, 0.84f, 0.18f, -28, 0.09f))
                .Key(20, P(-0.34f, -28, 0.36f, -0.58f, 0.71f, 0.26f, -32, 0.04f))
                .Key(26, P(-0.15f, -22, 0.43f, -0.5f, 0.53f, 0.42f, -35, 0.01f))
                .Key(31, P(-0.11f, -17, 0.49f, -0.44f, 0.4f, 0.56f, -38))
                .Key(36, Rest(), Ease.InOutQuad)
                .Hit(11, 14, Front, 6, HitLevel.Low, new Vector2(0.8f, 2.6f), stun: 20, hitstop: 5, shake: 0.12f, knockdown: true, otg: true, radius: 0.09f).Vector(StrikeVector.Low).Segment(Lily, 1f)
                .Fx(8, 16, FxKind.TrailBlade).Fx(11, 11, FxKind.Dust).Sword();

            // up: from the knees. The front blade lifts his guard, goes on over, and the rear one takes him off the ground
            rise = new MoveDef("shiranui.rise", "Rising Wheel", 46)
                .Key(4, P(-0.41f, -21, 0.54f, -0.4f, 0.47f, 0.23f, -32))
                .Key(7, P(-0.53f, -26, 0.55f, -0.38f, 0.39f, 0.36f, -21))
                .Key(9, P(-0.19f, -21, 0.37f, -0.56f, 1.02f, 0.84f, -8, 0.09f), Ease.OutQuad)
                .Key(10, P(-0.19f, -19, 0.37f, -0.56f, 1.04f, 0.96f, 0, 0.08f), Ease.Linear)
                .Key(11, P(-0.18f, -15, 0.36f, -0.57f, 1.02f, 1.21f, 18, 0.06f), Ease.Linear)
                .Key(12, P(-0.17f, -9, 0.36f, -0.57f, 0.91f, 1.42f, 38, 0.03f), Ease.Linear)
                .Key(14, P(-0.14f, 11, 0.34f, -0.59f, 0.26f, 1.5f, 90))
                .Key(16, P(-0.14f, 27, 0.32f, -0.6f, 0.05f, 1.18f, 146))
                .Key(18, P(-0.15f, 25, 0.31f, -0.61f, 0, 1.15f, 166), Ease.OutQuad)
                .Key(19, P(-0.15f, 24, 0.31f, -0.61f, -0.01f, 1.15f, 176), Ease.Linear)
                .Key(20, P(-0.15f, 23, 0.31f, -0.61f, 0, 1.16f, 190), Ease.Linear)
                .Key(21, P(-0.16f, 21, 0.31f, -0.61f, -0.07f, 1.18f, 206), Ease.Linear)
                .Key(22, P(-0.14f, 19, 0.33f, -0.59f, -0.01f, 0.99f, 229), Ease.Linear)
                .Key(24, P(-0.1f, 8, 0.39f, -0.53f, 0.42f, 0.56f, 280, 0.03f))
                .Key(31, P(-0.03f, -10, 0.47f, -0.45f, 0.5f, 0.55f, 315, 0.05f))
                .Key(39, P(-0.04f, -12, 0.49f, -0.44f, 0.47f, 0.53f, 322, 0.04f))
                .Key(46, Rest(1), Ease.InOutQuad)
                .Hit(9, 12, Front, 4, HitLevel.Mid, new Vector2(0.2f, 0f), stun: 24, hitstop: 4, shake: 0.08f, radius: 0.09f).Vector(StrikeVector.Upward).Segment(Lily, 1f)
                .Hit(18, 22, Rear, 6, HitLevel.Mid, new Vector2(0.8f, 6.4f), stun: 28, hitstop: 6, shake: 0.16f, launch: true, heavy: true, radius: 0.1f).Vector(StrikeVector.Upward)
                .Fx(7, 14, FxKind.TrailBlade).Fx(15, 24, FxKind.TrailBladeN).Sword().JumpCancel(24).Normalize();

            // in the air: one turn before him, one blade after the other
            wheel = new MoveDef("shiranui.wheel", "Falling Wheel", 38)
                .Key(3, P(-0.01f, 19, 0.24f, 0.04f, 0.23f, 1.47f, 50))
                .Key(6, P(0.05f, 13, 0.23f, 0.09f, 0.05f, 1.81f, 98).FootF(0.09f, 0.34f, -20f))
                .Key(8, P(0.04f, -25, 0.14f, 0.29f, 0.99f, 1.12f, 4, 0.01f).FootF(0.29f, 0.39f, -20f), Ease.OutQuad)
                .Key(9, P(0.04f, -27, 0.13f, 0.3f, 0.75f, 1.15f, -4).FootF(0.3f, 0.38f, -20f), Ease.Linear)
                .Key(10, P(0.03f, -29, 0.12f, 0.32f, 0.63f, 1.1f, -24).FootF(0.32f, 0.36f, -20f), Ease.Linear)
                .Key(11, P(0.03f, -31, 0.11f, 0.33f, 0.6f, 1.01f, -53).FootF(0.33f, 0.35f, -20f), Ease.Linear)
                .Key(13, P(0.01f, -33, 0.09f, 0.36f, 0.38f, 0.98f, -128).FootF(0.36f, 0.31f, -20f))
                .Key(15, P(0.01f, -34, 0.08f, 0.37f, 0.27f, 1.03f, -162).FootF(0.37f, 0.27f, -20f))
                .Key(16, P(0, -34, 0.07f, 0.37f, 0.25f, 1.07f, -174).FootF(0.37f, 0.26f, -20f), Ease.OutQuad)
                .Key(17, P(0, -35, 0.07f, 0.36f, 0.25f, 1.08f, -182), Ease.Linear)
                .Key(18, P(0, -35, 0.06f, 0.34f, 0.26f, 1.1f, -196), Ease.Linear)
                .Key(19, P(0, -34, 0.06f, 0.33f, 0.28f, 1.12f, -216), Ease.Linear)
                .Key(21, P(-0.01f, -32, 0.04f, 0.31f, 0.45f, 1.14f, -280))
                .Key(27, P(-0.02f, -27, 0.01f, 0.32f, 0.75f, 0.58f, -367, 0.05f))
                .Key(33, P(-0.02f, -25, -0.01f, 0.34f, 0.67f, 0.47f, -382, 0.1f))
                .Key(38, Rest(-1), Ease.InOutQuad)
                .Hit(8, 11, Front, 5, HitLevel.Overhead, new Vector2(0.5f, 0.8f), stun: 18, hitstop: 4, shake: 0.08f, radius: 0.09f).Vector(StrikeVector.HighOverhead).Segment(Lily, 1f)
                .Hit(16, 19, Rear, 6, HitLevel.Overhead, new Vector2(1.6f, -1.2f), stun: 22, hitstop: 6, shake: 0.14f, knockdown: true, radius: 0.09f).Vector(StrikeVector.HighOverhead)
                .Fx(6, 13, FxKind.TrailBlade).Fx(14, 21, FxKind.TrailBladeN).Sword().Air().Normalize();

            // ===================== THE MIDDLE OF THE STAFF (Punch) =====================
            jab = new MoveDef("shiranui.jab", "Ember Prod", 22)
                .Key(3, P(-0.2f, 9, 0.56f, -0.37f, 0.11f, 0.85f, -15))
                .Key(5, P(-0.22f, 13, 0.57f, -0.36f, 0.08f, 0.84f, -10))
                .Key(7, P(-0.2f, -12, 0.35f, -0.58f, 0.96f, 0.86f, 2, 0.07f), Ease.OutQuad)
                .Key(8, P(-0.19f, -14, 0.35f, -0.58f, 0.97f, 0.86f, 1, 0.07f), Ease.Linear)
                .Key(9, P(-0.18f, -19, 0.36f, -0.57f, 0.98f, 0.82f, -3, 0.06f), Ease.Linear)
                .Key(10, P(-0.19f, -11, 0.37f, -0.56f, 0.78f, 0.64f, -14, 0.03f))
                .Key(14, P(-0.13f, -7, 0.44f, -0.5f, 0.55f, 0.51f, -34, 0.04f))
                .Key(18, P(-0.08f, -12, 0.49f, -0.44f, 0.47f, 0.48f, -38, 0.04f))
                .Key(22, Rest(), Ease.InOutQuad)
                .Hit(7, 9, Front, 4, HitLevel.High, new Vector2(0.6f, 0f), stun: 16, hitstop: 4, shake: 0.05f, radius: 0.08f).Vector(StrikeVector.Thrust).Segment(Lily, 1f)
                .Fx(6, 10, FxKind.TrailBlade).Sword().Cancel(11);

            hook = new MoveDef("shiranui.hook", "Under Flame", 27)
                .Key(2, P(-0.16f, -4, 0.53f, -0.4f, 0.37f, 1.01f, 14))
                .Key(5, P(-0.23f, 6, 0.55f, -0.38f, 0.23f, 1.15f, 66))
                .Key(7, P(-0.16f, 6, 0.43f, -0.5f, 0.13f, 1.24f, 130))
                .Key(9, P(-0.21f, -14, 0.31f, -0.62f, 0.18f, 1.01f, 172), Ease.OutQuad)
                .Key(10, P(-0.21f, -14, 0.31f, -0.62f, 0.16f, 1, 178), Ease.Linear)
                .Key(11, P(-0.21f, -15, 0.32f, -0.62f, 0.16f, 0.99f, 190), Ease.Linear)
                .Key(12, P(-0.21f, -13, 0.32f, -0.61f, 0.13f, 0.94f, 199), Ease.Linear)
                .Key(13, P(-0.2f, -3, 0.35f, -0.58f, 0.12f, 0.8f, 226))
                .Key(18, P(-0.13f, -6, 0.43f, -0.5f, 0.6f, 0.59f, 300, 0.01f))
                .Key(23, P(-0.08f, -12, 0.49f, -0.44f, 0.47f, 0.48f, 322, 0.04f))
                .Key(27, Rest(1), Ease.InOutQuad)
                .Hit(9, 12, Rear, 5, HitLevel.High, new Vector2(0.9f, 0.4f), stun: 18, hitstop: 5, shake: 0.08f, radius: 0.09f).Vector(StrikeVector.Upward)
                .Fx(7, 13, FxKind.TrailBladeN).Sword().Cancel(14).Normalize();

            // the wrap itself, both fists behind it: it hardly hurts and makes room
            shove = new MoveDef("shiranui.shove", "Wrap Shove", 30)
                .Key(4, P(-0.24f, 12, 0.59f, -0.34f, 0.14f, 1.24f, 62))
                .Key(7, P(-0.13f, -1, 0.43f, -0.51f, 0.27f, 1.31f, 85))
                .Key(9, P(-0.3f, -20, 0.25f, -0.68f, 0.5f, 1.13f, 86), Ease.OutQuad)
                .Key(10, P(-0.3f, -21, 0.25f, -0.68f, 0.5f, 1.13f, 86), Ease.Linear)
                .Key(11, P(-0.29f, -21, 0.26f, -0.68f, 0.51f, 1.13f, 84), Ease.Linear)
                .Key(12, P(-0.28f, -20, 0.27f, -0.66f, 0.5f, 1.14f, 82), Ease.Linear)
                .Key(13, P(-0.25f, -8, 0.31f, -0.62f, 0.42f, 1.16f, 70))
                .Key(18, P(-0.17f, -6, 0.39f, -0.55f, 0.48f, 1, 17))
                .Key(24, P(-0.08f, -12, 0.49f, -0.44f, 0.49f, 0.5f, -36, 0.03f))
                .Key(30, Rest(), Ease.InOutQuad)
                .Hit(9, 12, Wrap, 3, HitLevel.Mid, new Vector2(4.2f, 0.4f), stun: 20, hitstop: 5, shake: 0.1f, radius: 0.13f, postureMul: 1.3f).Vector(StrikeVector.Thrust)
                .Fx(9, 9, FxKind.Dust).Cancel(17);

            lowJab = new MoveDef("shiranui.lowJab", "Shin Prod", 23)
                .Key(3, P(-0.41f, -17, 0.54f, -0.39f, 0.27f, 0.58f, -21))
                .Key(5, P(-0.44f, -18, 0.55f, -0.38f, 0.25f, 0.58f, -18))
                .Key(7, P(-0.65f, -30, 0.33f, -0.6f, 1.01f, 0.13f, -14, 0.12f), Ease.OutQuad)
                .Key(8, P(-0.63f, -29, 0.33f, -0.6f, 1, 0.14f, -14, 0.12f), Ease.Linear)
                .Key(9, P(-0.61f, -29, 0.34f, -0.59f, 0.98f, 0.15f, -15, 0.11f), Ease.Linear)
                .Key(10, P(-0.58f, -27, 0.34f, -0.59f, 0.95f, 0.17f, -16, 0.1f), Ease.Linear)
                .Key(11, P(-0.44f, -20, 0.37f, -0.56f, 0.8f, 0.25f, -20, 0.07f))
                .Key(16, P(-0.11f, -10, 0.48f, -0.45f, 0.49f, 0.47f, -36, 0.04f))
                .Key(23, Rest(), Ease.InOutQuad)
                .Hit(7, 10, Front, 4, HitLevel.Low, new Vector2(0.7f, 0f), stun: 14, hitstop: 4, shake: 0.05f, radius: 0.08f).Vector(StrikeVector.Thrust).Segment(Lily, 1f)
                .Fx(6, 11, FxKind.TrailBlade).Sword().Cancel(12);

            pin = new MoveDef("shiranui.pin", "Grave Light", 32)
                .Key(5, P(-0.1f, 10, 0.56f, -0.37f, 0.22f, 1.06f, -62))
                .Key(8, P(-0.1f, 6, 0.57f, -0.36f, 0.24f, 1.17f, -62))
                .Key(10, P(-0.23f, -9, 0.4f, -0.53f, 0.82f, 0.64f, -58, 0.05f))
                .Key(12, P(-0.48f, -21, 0.27f, -0.66f, 0.88f, 0.18f, -26, 0.15f), Ease.OutQuad)
                .Key(13, P(-0.47f, -23, 0.27f, -0.66f, 0.89f, 0.17f, -26, 0.15f), Ease.Linear)
                .Key(14, P(-0.46f, -23, 0.27f, -0.66f, 0.89f, 0.17f, -26, 0.15f), Ease.Linear)
                .Key(16, P(-0.42f, -25, 0.28f, -0.65f, 0.88f, 0.15f, -24, 0.18f), Ease.Linear)
                .Key(17, P(-0.36f, -27, 0.31f, -0.62f, 0.78f, 0.16f, -28, 0.14f))
                .Key(22, P(-0.16f, -8, 0.41f, -0.52f, 0.53f, 0.41f, -41, 0.08f))
                .Key(27, P(-0.1f, -4, 0.49f, -0.44f, 0.45f, 0.49f, -38, 0.05f))
                .Key(32, Rest(), Ease.InOutQuad)
                .Hit(12, 16, Front, 6, HitLevel.Mid, new Vector2(0.4f, 0.8f), stun: 18, hitstop: 7, shake: 0.16f, otg: true, radius: 0.1f).Vector(StrikeVector.Thrust).Segment(Lily, 1f)
                .Fx(10, 17, FxKind.TrailBlade).Fx(12, 12, FxKind.Dust).Sword();

            airJab = new MoveDef("shiranui.airJab", "Falling Prod", 28)
                .Key(3, P(-0.07f, 24, 0.17f, -0.08f, 0.09f, 0.98f, -18))
                .Key(6, P(0.09f, -8, 0.18f, 0.17f, 0.73f, 0.91f, -25, 0.02f).FootF(0.17f, 0.43f, -20f))
                .Key(8, P(0.04f, -27, 0.14f, 0.29f, 0.99f, 0.7f, -30, 0.2f).FootF(0.29f, 0.39f, -20f), Ease.OutQuad)
                .Key(10, P(0.04f, -29, 0.13f, 0.31f, 0.98f, 0.66f, -32, 0.2f).FootF(0.31f, 0.37f, -20f), Ease.Linear)
                .Key(13, P(0, -31, 0.07f, 0.37f, 0.93f, 0.52f, -33, 0.22f).FootF(0.37f, 0.26f, -20f), Ease.Linear)
                .Key(14, P(-0.01f, -30, 0.04f, 0.31f, 0.88f, 0.44f, -33, 0.24f))
                .Key(20, P(-0.02f, -4, -0.16f, 0.34f, 0.68f, 0.39f, -34, 0.29f))
                .Key(28, Rest(), Ease.InOutQuad)
                .Hit(8, 13, Front, 5, HitLevel.Overhead, new Vector2(1.2f, 0.4f), stun: 16, hitstop: 5, shake: 0.08f, radius: 0.08f).Vector(StrikeVector.Thrust).Segment(Lily, 1f)
                .Fx(7, 14, FxKind.TrailBlade).Sword().Air();

            // ===================== THE LEGS (Kick) =====================
            kick = Legs(family.kick, "shiranui.kick", "Front Kick");
            push = Legs(family.pushKick, "shiranui.push", "Push Kick");
            lowKick = Legs(family.lowKick, "shiranui.lowKick", "Low Kick");
            airKick = new MoveDef("shiranui.airKick", "Swoop Kick", 31)
                .Key(3, P(-0.49f, 43, 0.15f, 0.4f, 0.53f, 0.47f, 4, 0.04f).FootF(0.4f, 0.48f, -20f))
                .Key(6, P(-0.04f, 63, -0.21f, 0.73f, -0.23f, 0.95f, 16, 0, 0.23f).FootF(1.13f, 0.76f, 100f), Ease.OutQuad)
                .Key(11, P(0, 64, -0.25f, 0.75f, -0.25f, 1, 16, 0, 0.25f).FootF(1.19f, 0.85f, 100f), Ease.Linear)
                .Key(16, P(0.04f, 66, -0.3f, 0.77f, -0.26f, 1.05f, 16, 0, 0.28f).FootF(1.21f, 0.96f, 100f), Ease.Linear)
                .Key(21, P(0.11f, 68, -0.37f, 0.79f, -0.3f, 1.11f, 16, 0, 0.3f).FootF(1.22f, 1.14f, 100f), Ease.Linear)
                .Key(22, P(0.13f, 69, -0.39f, 0.79f, -0.35f, 1.06f, 16).FootF(0.79f, 1.19f, -20f))
                .Key(26, P(-0.38f, -68, 0.59f, -0.69f, 0.08f, 0.43f, -1))
                .Key(31, Rest(), Ease.InOutQuad)
                .Hit(6, 21, Boot, 4, HitLevel.Overhead, new Vector2(1.4f, 0.4f), stun: 16, hitstop: 5, shake: 0.08f, radius: 0.12f)
                .Fx(5, 21, FxKind.TrailFootF).Air();

            // ===================== THE STEPS =====================
            // the way of the hips in the drawings, so that a planted boot stands still
            Way(cut, 0, -3, -6, -8, -9, -9, -10, -10, 1, 14, 15, 17, 17, 18, 18, 17, 16, 14, 12, 12, 10, 8, 5, 1, 1, 0);
            Way(reverse, 0, -2, -5, -7, -8, -1, 5, 9, 12, 16, 20, 20, 20, 19, 16, 16, 15, 15, 13, 12, 11, 11, 10, 8, 7, 5, 3, 3, 1, 0);
            Way(lunge, 0, 3, 3, 2, 1, 0, 0, -1, 6, 13, 22, 29, 29, 29, 29, 30, 30, 30, 28, 28, 25, 25, 22, 18, 14, 14, 10, 6, 5, 5, 4, 4, 3, 2, 1, 0, -1);
            Way(retreat, 0, 4, 5, -1, -7, -17, -28, -39, -49, -60, -70, -81, -91, -102, -112, -112, -112, -112, -112, -113, -113, -113, -113, -113, -113, -113, -113, -113, -113, -113, -113, -113, -113, -115, -117, -118, -119);
            Way(sweep, 0, -2, -3, -5, -6, 1, 6, 11, 14, 18, 20, 20, 20, 20, 18, 18, 17, 16, 14, 14, 12, 11, 9, 9, 8, 6, 4, 4, 2, 1, 0);
            Way(rise, 0, -2, -3, -4, -5, -6, -6, 3, 12, 12, 13, 13, 15, 15, 16, 17, 18, 18, 18, 18, 18, 16, 10, 10, 9, 8, 6, 6, 5, 3, 2, 1, 1, 0);
            Way(jab, 0, -5, -7, -8, -8, 9, 14, 14, 14, 12, 12, 10, 8, 6, 6, 3, 1, 0);
            Way(hook, 0, -3, -5, -6, -6, 2, 6, 10, 18, 18, 18, 17, 14, 14, 12, 10, 8, 7, 7, 4, 1, 1, 0);
            Way(shove, 0, -6, -8, -10, -10, -8, 7, 18, 24, 24, 24, 22, 18, 18, 16, 13, 13, 11, 8, 6, 4, 4, 2, 1, 0);
            Way(lowJab, 0, -4, -5, -6, -6, 7, 16, 16, 16, 15, 12, 12, 9, 5, 5, 1, 0);
            Way(pin, 0, -2, -4, -6, -7, -8, -8, -8, 0, 9, 17, 22, 22, 22, 22, 21, 18, 18, 15, 15, 12, 8, 8, 6, 3, 1, 0);
            Way(kick, 0, 14, 21, 22, 22, 23, 23, 35, 44, 44, 43, 43, 42, 39, 38, 35, 32, 32, 26, 14, 3, -5, -9, -11);
            Way(push, 0, 14, 21, 22, 22, 23, 23, 35, 44, 44, 43, 43, 42, 39, 39, 38, 35, 32, 32, 26, 14, 14, 3, -5, -9, -11);
            Way(lowKick, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 3, 4);

            // ===================== THE LINKS =====================
            // Weapon x3. Out of a cut that landed the style takes the press first, for the faster reverse
            cut.chain[Btn.S] = reverse;
            reverse.chain[Btn.S] = Turn;
            jab.chain[Btn.P] = hook;
            jab.chain[Btn.S] = cut;
            jab.chain[Btn.K] = kick;
            hook.chain[Btn.S] = cut;                // the rear blade has struck: the front one is next
            lowJab.chain[Btn.P] = hook;
            lowJab.chain[Btn.S] = cut;
            shove.chain[Btn.S] = lunge;             // after him, into the room it made
            kick.chain[Btn.S] = cut;

            // Kage's own kicks lead on as they do with the family, but into this weapon's thrust and not into Mizuchi's
            if (family.arts?.turningKick is { } spin)
            {
                turningKick = Legs(spin, spin.id, spin.display);
                turningKick.chain[Btn.S] = lunge;
                kick.chain[Btn.K] = turningKick;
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
                return b switch { Btn.P => airJab, Btn.K => airKick, Btn.S => wheel, _ => null };
            var foe = self != null ? self.opponent : null;
            float near = foe != null ? Mathf.Abs(foe.transform.position.x - self.transform.position.x) : 99f;
            bool dashing = self != null && self.IsForwardDash;
            switch (b)
            {
                case Btn.P:
                    if (dy < 0) return foe != null && foe.state == FState.Down && near < 1.5f ? pin : lowJab;
                    if (fwd > 0 || dashing) return near < 0.85f && foe.CanBeThrown ? throwGrab : shove;
                    return jab;
                case Btn.K:
                    if (dy < 0) return lowKick;
                    if (fwd > 0) return push;
                    return fwd < 0 ? rise : kick;           // Back + Kick is the family's anti-air as well
                case Btn.S:
                    if (dy < 0) return sweep;
                    if (dy > 0) return rise;
                    if (fwd > 0 || dashing) return lunge;
                    return fwd < 0 ? retreat : cut;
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
                    cut, reverse, Quick, Turn, lunge, retreat, sweep, rise, wheel, jab, hook, shove, lowJab, pin, airJab, kick, push, lowKick, airKick,
                    throwGrab, throwWhiff, roll, backflip, getUp, getUpFront,
                }) yield return m;
                if (_family.arts != null)
                    foreach (var m in _family.arts.All) yield return m == _family.arts.turningKick ? turningKick : m;
            }
        }
    }
}
