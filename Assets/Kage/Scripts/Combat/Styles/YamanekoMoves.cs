using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Yamaneko, the wildcat claws (docs/weapon-moves/yamaneko.md): a clawed gauntlet on each forearm, the shortest reach he has, and he is never out of it. Every blow carries him on, one
    /// foot after the other, no two in a row come from the same side, and whatever button follows a blow that landed goes on to another.
    /// <list type="bullet">
    /// <item><b>The string</b> (Weapon three times): left claws and left foot, right claws and right foot, both claws off both feet.</item>
    /// <item><b>The pounce</b> (Forward + Weapon) covers two metres and leads into anything; Weapon again is <see cref="savage"/>, both claws from over his head. <b>The whirl</b> (Back) goes
    /// once round, <b>the gut hooks</b> (Down) drag the foe in, and <b>Special</b> is three blows running, the last of which throws him up.</item>
    /// <item><b>The air rave</b>: whoever is thrown up by <see cref="rise"/> or <see cref="frenzy"/> can be followed, by a jump or by the next blow at once, and struck up to
    /// <see cref="MostStrikes"/> times before he comes down. He finds him by himself (<see cref="Fighter.Stalk"/>). The last strike is the <see cref="dive"/>, which slams him into the deck, or
    /// the <see cref="hurl"/> (Kick), which sends him at the wall. Out of a guarded launcher there is no leap.</item>
    /// <item><b>Dash</b> out of any claw blow that landed, on the ground (<see cref="WeaponStyle.dashCancelOnHit"/>) and in the air.</item>
    /// </list>
    /// <para>
    /// The poses are taken from the drawings (Tools/kage_combat/characters/kage_yamaneko.py), where the frames and windows stand once more: change both. <c>BladeN</c> is the glove of the lead
    /// hand, <c>Blade</c> that of the rear one: one short line each, along the middle claw, for all three.
    /// </para>
    /// </summary>
    public sealed class YamanekoMoves : StyledMoves
    {
        public const string RiseId = "yamaneko.rise", FrenzyId = "yamaneko.frenzy", ChaseId = "yamaneko.chase", MaulId = "yamaneko.maul", HurlId = "yamaneko.hurl", DiveId = "yamaneko.dive",
            SwatId = "yamaneko.swat", AirKickId = "yamaneko.airKick";

        /// <summary>From the sockets to the points, metres. A line starts 0.08 m from the middle of the fist, so the points are 0.28 m from it and 0.24 m past the knuckles.</summary>
        public const float BladeLength = 0.2f;
        /// <summary>Strikes in the air after a launcher, the slam or the hurl with them.</summary>
        public const int MostStrikes = 3;
        /// <summary>Rage the Special costs.</summary>
        public const int FrenzyCost = 25;
        /// <summary>Frames after a launcher in which the first strike must have begun.</summary>
        const int RaveOpens = 60;

        // the string, Weapon with a direction, the Special, the air, the stabs (Punch) and the legs (Kick)
        public readonly MoveDef rake, cross, rip;
        public readonly MoveDef pounce, savage, whirl, gut, rise, frenzy;
        public readonly MoveDef chase, maul, hurl, dive, swat, airKick;
        public readonly MoveDef jab, hook, duck, stab, pin;
        public readonly MoveDef snap, turn, shove, flip, sweep, turningKick, compassHeel, returningHeel;

        readonly TwinMoves _family;
        int _thrown = -1;       // the fight's frame a launcher of his threw the foe up; -1 once he stands again
        int _struck;            // strikes in the air since then

        static readonly HitPoint[] Rear = { HitPoint.Blade }, Lead = { HitPoint.BladeN }, Both = { HitPoint.Blade, HitPoint.BladeN };
        static readonly HitPoint[] NearFoot = { HitPoint.FootN, HitPoint.ShinN, HitPoint.KneeN }, FarFoot = { HitPoint.FootF, HitPoint.ShinF };

        /// <summary>The height of the hips and the lean, the two feet, then the lead hand with the angle of its claws and the rear hand with its own. ahead: how far the hips go out over the feet.</summary>
        static Pose P(float hip, float lean, float front, float back, float nx, float ny, float bladeN, float fx, float fy, float blade, float ahead = 0f) =>
            new Pose().Dual().Hip(ahead, hip, lean * 0.3f).Chest(lean * 0.7f).Head(lean * -0.8f).Feet(front, back).HandN(nx, ny).BladeN(bladeN).HandF(fx, fy).Blade(blade);

        /// <summary>The stance: a cat before it jumps, the back knee near the deck, one glove at his cheek and the other by his belt.</summary>
        static Pose Rest() => P(-0.08f, -34, 0.66f, -0.5f, 0.84f, 0.93f, 35, 0.19f, 0.84f, -21);

        public YamanekoMoves(TwinMoves family) : base(family)
        {
            _family = family;

            // ===================== THE STRING (Weapon) =====================
            // 1: the left claws from over his head, and the left foot comes down with them
            rake = new MoveDef("yamaneko.rake", "Lead Rake", 20)
                .Key(3, P(0.26f, 6, -0.52f, 0.01f, -0.76f, 1.39f, 169, 0.32f, 1.49f, 33).FootN(-0.52f, 0.27f, -20f))
                .Key(6, P(0.11f, -25, 0.49f, -0.65f, 0.89f, 1, -17, -0.65f, 1.3f, 176, 0.24f), Ease.OutQuad)
                .Key(7, P(-0.01f, -37, 0.46f, -0.73f, 0.51f, 0.37f, -80, -0.54f, 1.4f, 163, 0.38f), Ease.Linear)
                .Key(8, P(-0.06f, -43, 0.45f, -0.74f, -0.18f, 0.56f, -169, -0.45f, 1.43f, 144))
                .Key(12, P(-0.06f, -41, 0.46f, -0.71f, -0.19f, 0.58f, -174, -0.43f, 1.46f, 143))
                .Key(20, Rest(), Ease.InOutQuad)
                .Hit(6, 7, Lead, 4, HitLevel.High, new Vector2(0.3f, 0f), stun: 18, hitstop: 4, shake: 0.06f, radius: 0.1f)
                .Fx(4, 9, FxKind.TrailBladeN).Sword().Cancel(9);
            Way(rake, 0, 0, 1, 7, 20, 43, 50, 51, 51, 50, 49, 49, 48);

            // 2: both arms wound up behind him, and the right claws through the ribs with the right foot thrown far ahead
            cross = new MoveDef("yamaneko.cross", "Body Cross", 22)
                .Key(3, P(0.1f, 16, -0.55f, 0.38f, -0.5f, 1.21f, 122, -0.43f, 1.35f, 152).FootF(0.38f, 0.28f, -20f))
                .Key(6, P(-0.08f, -32, -0.63f, 0.74f, -0.39f, 0.62f, -132, 0.64f, 0.97f, 1), Ease.OutQuad)
                .Key(7, P(-0.06f, -41, -0.43f, 0.61f, -0.49f, 0.82f, -157, 0.62f, 0.85f, -15), Ease.Linear)
                .Key(8, P(-0.1f, -44, -0.18f, 0.48f, -0.47f, 0.89f, -172, 0.26f, 0.7f, -74))
                .Key(13, P(-0.11f, -44, -0.07f, 0.42f, -0.45f, 0.9f, -176, 0.09f, 0.74f, -123))
                .Key(22, Rest(), Ease.InOutQuad)
                .Hit(6, 7, Rear, 5, HitLevel.Mid, new Vector2(0.4f, 0f), stun: 20, hitstop: 4, shake: 0.08f, radius: 0.1f)
                .Vector(StrikeVector.Mid).Fx(4, 9, FxKind.TrailBlade).Sword().Cancel(9);
            Way(cross, 4, 11, 19, 28, 37, 44, 47, 47, 47, 49, 51, 51, 51, 54);

            // 3: bent back like a bow, and all of it forward at once
            rip = new MoveDef("yamaneko.rip", "Scissoring Rip", 30)
                .Key(4, P(0.13f, 29, 0.4f, -0.6f, -0.46f, 1.18f, 149, -0.84f, 1.12f, 168))
                .Key(6, P(0.09f, 26, 0.32f, -0.57f, -0.49f, 1.35f, 148, -0.72f, 0.78f, -160))
                .Key(9, P(0.18f, -36, 0.41f, -0.46f, 0.55f, 0.59f, -70, 0.52f, 1.41f, 32, 0.41f), Ease.OutQuad)
                .Key(10, P(0.17f, -48, 0.38f, -0.47f, 0.84f, 0.73f, -35, 0.7f, 0.99f, -36, 0.44f), Ease.Linear)
                .Key(11, P(0.15f, -52, 0.33f, -0.49f, 1, 0.93f, -8, 0.62f, 0.53f, -67, 0.2f), Ease.Linear)
                .Key(14, P(0.14f, -45, 0.33f, -0.5f, 0.97f, 0.89f, -20, 0.74f, 0.67f, -49))
                .Key(21, P(0.15f, -30, 0.42f, -0.47f, 0.72f, 0.77f, -35, 0.3f, 1.08f, -11))
                .Key(30, Rest(), Ease.InOutQuad)
                .Hit(9, 11, Both, 9, HitLevel.Mid, new Vector2(2.2f, 3.0f), stun: 24, hitstop: 6, shake: 0.2f, knockdown: true, heavy: true, radius: 0.11f, postureMul: 1.2f)
                .Fx(7, 13, FxKind.TrailBlade).Fx(7, 13, FxKind.TrailBladeN).Fx(9, 9, FxKind.Dust).Sword().Cancel(14);
            Way(rip, 1, 12, 27, 30, 36, 38, 38, 38, 54, 64, 69, 70, 70, 70, 71, 71, 71, 70, 68, 67);

            // ===================== WEAPON AND A DIRECTION =====================
            // forward: off all fours, level over the deck, and down on him with both
            pounce = new MoveDef("yamaneko.pounce", "Low Pounce", 30)
                .Key(4, P(0.36f, -37, 0.03f, -0.12f, 0.59f, 1.56f, 22, 0.57f, 1.41f, 14))
                .Key(7, P(0.28f, -59, -0.85f, -0.88f, 0.85f, 1, -25, 0.76f, 1.18f, -11).FootN(-0.85f, 0.3f, -20f).FootF(-0.88f, 0.35f, -20f))
                .Key(9, P(0.12f, -72, -1.04f, -1.05f, 0.84f, 0.74f, -24, 0.8f, 0.96f, -9, 0.02f).FootN(-1.04f, 0.38f, -20f).FootF(-1.05f, 0.43f, -20f), Ease.OutQuad)
                .Key(10, P(0.15f, -77, -0.99f, -0.97f, 0.61f, 0.55f, -52, 0.76f, 0.82f, -31, 0.13f).FootN(-0.99f, 0.34f, -20f).FootF(-0.97f, 0.37f, -20f), Ease.Linear)
                .Key(11, P(0.27f, -77, -0.88f, -0.8f, 0.53f, 0.55f, -72, 0.65f, 0.92f, -40, 0.16f).FootN(-0.88f, 0.31f, -20f).FootF(-0.8f, 0.38f, -20f), Ease.Linear)
                .Key(14, P(0.44f, -68, -0.55f, -0.39f, 0.59f, 0.62f, -76, 0.24f, 1.27f, -65).FootF(-0.39f, 0.54f, -20f))
                .Key(20, P(-0.07f, -60, -0.03f, -0.14f, 0.62f, 0.15f, -71, 0.37f, 0.29f, -73))
                .Key(30, Rest(), Ease.InOutQuad)
                .Hit(9, 11, Both, 6, HitLevel.Mid, new Vector2(0.5f, 0f), stun: 26, hitstop: 5, shake: 0.14f, heavy: true, radius: 0.12f, postureMul: 1.15f)
                .Fx(5, 9, FxKind.AfterImage).Fx(8, 13, FxKind.TrailBlade).Fx(8, 13, FxKind.TrailBladeN).Fx(4, 4, FxKind.Dust).Fx(13, 13, FxKind.Dust).Sword().Cancel(13);
            Way(pounce, 0, 7, 19, 35, 54, 74, 93, 110, 123, 131, 135, 135, 135, 135, 135, 135, 135, 128, 128, 128, 134, 134, 144);

            // forward, and again: both claws over his head, and the whole back throws them into the deck
            savage = new MoveDef("yamaneko.savage", "Savage Rake", 30)
                .Key(4, P(0.26f, 12, 0.46f, -0.38f, -0.08f, 1.61f, 133, -0.5f, 1.69f, 115))
                .Key(6, P(0.28f, 12, 0.51f, -0.37f, 0.06f, 1.78f, 101, -0.37f, 1.77f, 74))
                .Key(9, P(0.02f, -29, 0.58f, -0.37f, 0.64f, 0.78f, -22, 0.43f, 1.04f, 5, 0.09f), Ease.OutQuad)
                .Key(10, P(-0.09f, -38, 0.57f, -0.39f, 0.3f, 0.31f, -82, 0.23f, 0.25f, -92, 0.17f), Ease.Linear)
                .Key(11, P(-0.16f, -43, 0.55f, -0.4f, 0.06f, 0.17f, -102, 0.14f, 0.12f, -101), Ease.Linear)
                .Key(14, P(-0.02f, -35, 0.55f, -0.41f, 0.31f, 0.33f, -82, 0.34f, 0.31f, -86))
                .Key(22, P(0.23f, -14, 0.31f, -0.49f, 0.33f, 0.66f, -78, 0.15f, 0.74f, -65))
                .Key(30, Rest(), Ease.InOutQuad)
                .Hit(9, 11, Both, 9, HitLevel.Overhead, new Vector2(0.6f, -4f), stun: 26, hitstop: 6, shake: 0.22f, knockdown: true, heavy: true, radius: 0.12f, postureMul: 1.3f)
                .Vector(StrikeVector.HighOverhead).Fx(7, 13, FxKind.TrailBlade).Fx(7, 13, FxKind.TrailBladeN).Fx(11, 11, FxKind.Dust).Sword().Cancel(14);
            Way(savage, 0, 0, 5, 13, 23, 33, 42, 48, 49, 51, 52, 51, 51, 53, 52, 53, 53, 53, 53, 57, 60);

            // back: once right round, out of the way of what was coming, and the right claws come out of it
            whirl = new MoveDef("yamaneko.whirl", "Whirling Rake", 28)
                .Key(3, P(0.24f, -17, -0.22f, -0.97f, -0.4f, 1.19f, 166, 0.02f, 1.58f, 4).FootF(-0.97f, 0.56f, -20f))
                .Key(6, P(0.25f, -20, -0.24f, 0, 0.07f, 1.41f, -37, -0.03f, 1.72f, 113).FootF(0, 0.44f, -20f))
                .Key(9, P(0.1f, -23, -0.57f, 0.4f, -0.32f, 0.72f, -119, 0.46f, 1.06f, -25), Ease.OutQuad)
                .Key(10, P(0.08f, -37, -0.55f, 0.45f, -0.53f, 0.9f, -151, 0.78f, 0.64f, -40, 0.15f), Ease.Linear)
                .Key(11, P(0.1f, -54, -0.57f, 0.44f, -0.5f, 1.18f, 177, 0.25f, 0.97f, -87), Ease.Linear)
                .Key(14, P(0.19f, -37, -0.35f, 0.41f, -0.27f, 0.95f, -146, -0.07f, 1.44f, 155))
                .Key(20, P(0.21f, -30, 0.11f, 0.38f, 0.34f, 0.76f, -68, -0.1f, 1.41f, 165))
                .Key(28, Rest(), Ease.InOutQuad)
                .Hit(9, 11, Rear, 7, HitLevel.Mid, new Vector2(0.9f, 0f), stun: 24, hitstop: 5, shake: 0.14f, heavy: true, radius: 0.12f)
                .Invuln(2, 6).Fx(3, 8, FxKind.AfterImage).Fx(4, 13, FxKind.TrailBlade).Sword().Cancel(13);
            Way(whirl, 0, 1, 21, 21, 21, 24, 39, 39, 39, 38, 39, 39, 39, 42, 42, 41, 41, 41, 30);

            // down: on one knee with both hooked into his legs, and up again with him in them
            gut = new MoveDef("yamaneko.gut", "Gut Hooks", 24)
                .Key(4, P(0.2f, -24, 0.52f, -0.38f, 0.27f, 1.45f, 22, -0.46f, 1.12f, 157))
                .Key(8, P(-0.2f, -52, 0.62f, -0.26f, 0.61f, 0.29f, -52, 0.6f, 0.52f, -39, 0.3f), Ease.OutQuad)
                .Key(9, P(-0.24f, -54, 0.63f, -0.25f, 0.58f, 0.17f, -60, 0.62f, 0.19f, -48, 0.3f), Ease.Linear)
                .Key(10, P(-0.13f, -24, 0.63f, -0.26f, 0.45f, 0.44f, -60, 0.35f, 0.34f, -79))
                .Key(15, P(-0.02f, -11, 0.62f, -0.27f, 0.57f, 0.81f, -43, 0.29f, 0.92f, -53))
                .Key(24, Rest(), Ease.InOutQuad)
                .Hit(8, 9, Both, 5, HitLevel.Low, new Vector2(0.1f, 0f), stun: 24, hitstop: 4, shake: 0.1f, otg: true, radius: 0.13f)
                .Vector(StrikeVector.Low).Fx(6, 12, FxKind.TrailBlade).Fx(6, 12, FxKind.TrailBladeN).Sword().Cancel(12);
            Way(gut, 0, 7, 7, 16, 29, 39, 39, 39, 38, 39, 39, 40, 40, 40, 41, 40);

            // up: from the deck past his own head, and he goes up with it. Clean, it opens the rave
            rise = new MoveDef(RiseId, "Rising Rake", 30)
                .Key(4, P(0.11f, -44, 0.47f, -0.44f, -0.44f, 0.95f, -154, -0.01f, 0.55f, -105))
                .Key(8, P(0.19f, -1, 0.29f, -0.53f, 0.75f, 1.2f, 19, -0.06f, 1.21f, 3, 0.17f), Ease.OutQuad)
                .Key(9, P(0.3f, 6, 0.25f, -0.57f, 0.28f, 1.73f, 76, -0.42f, 0.9f, -143), Ease.Linear)
                .Key(10, P(0.32f, 4, 0.22f, -0.62f, -0.13f, 1.72f, 149, -0.45f, 0.77f, -130).FootN(0.22f, 0.27f, -20f).FootF(-0.62f, 0.26f, -20f), Ease.Linear)
                .Key(11, P(0.29f, 1, 0.21f, -0.67f, -0.25f, 1.29f, -140, -0.21f, 0.73f, -118))
                .Key(16, P(0.26f, -4, 0.29f, -0.58f, -0.01f, 1.42f, 160, -0.43f, 0.77f, -125))
                .Key(30, Rest(), Ease.InOutQuad)
                .Hit(8, 10, Lead, 7, HitLevel.Mid, new Vector2(0.5f, 7.2f), stun: 26, hitstop: 5, shake: 0.18f, launch: true, heavy: true, radius: 0.13f)
                .Vector(StrikeVector.Upward).Fx(6, 13, FxKind.TrailBladeN).Fx(8, 8, FxKind.Dust).Sword().Cancel(12).JumpCancel(12);
            Way(rise, 0, 0, 0, 0, 0, 1, 16, 34, 46, 52, 52, 52, 52, 52, 52, 52, 52, 52, 52, 50);
            Opens(rise, 9, 12);

            // Special: right, left, right, each from under the last and a stride further; the third takes him off the deck
            frenzy = new MoveDef(FrenzyId, "Nine Lives", 44) { meterCost = FrenzyCost }
                .Key(3, P(0.19f, -36, -0.17f, -0.18f, 0.46f, 1.26f, -31, -0.14f, 0.64f, -114))
                .Key(7, P(0.02f, -18, 0.43f, -0.62f, -0.01f, 1.1f, -34, 0.84f, 0.85f, -4, 0.1f), Ease.OutQuad)
                .Key(8, P(-0.02f, -13, 0.51f, -0.78f, -0.33f, 0.79f, -160, 0.3f, 1.46f, 102), Ease.Linear)
                .Key(9, P(0.1f, -28, -0.19f, 0.36f, -0.35f, 0.87f, -152, 0.25f, 0.94f, -40))
                .Key(12, P(0.03f, -11, -0.49f, 0.78f, 0.5f, 0.56f, -51, -0.05f, 1.02f, -49))
                .Key(15, P(-0.03f, -4, -0.64f, 0.8f, 0.49f, 1.19f, 41, -0.53f, 0.8f, -119, 0.02f), Ease.OutQuad)
                .Key(16, P(-0.05f, 2, -0.65f, 0.65f, 0.14f, 1.15f, 102, -0.61f, 0.58f, -131), Ease.Linear)
                .Key(17, P(0.1f, -34, -0.64f, 0.48f, 0.32f, 0.66f, -79, -0.56f, 0.96f, -165))
                .Key(20, P(0.17f, -14, -0.59f, 0.35f, 0.1f, 1.34f, -26, 0.15f, 0.48f, -92))
                .Key(23, P(0.17f, -3, -0.59f, 0.26f, -0.17f, 1.41f, 31, 0.8f, 1.19f, 9, 0.06f), Ease.OutQuad)
                .Key(24, P(0.13f, -3, -0.6f, 0.28f, -0.26f, 1.25f, 72, 0.24f, 1.69f, 91), Ease.Linear)
                .Key(25, P(0.09f, -15, -0.64f, 0.26f, -0.1f, 1.14f, 109, -0.26f, 1.17f, -146))
                .Key(26, P(0.09f, -15, -0.64f, 0.26f, -0.1f, 1.14f, 109, -0.26f, 1.17f, -146))
                .Key(30, P(0.08f, -16, -0.67f, 0.25f, -0.04f, 1.09f, 123, -0.44f, 0.81f, -135))
                .Key(38, P(0.03f, -23, -0.25f, 0.02f, 0.18f, 1.03f, 112, -0.18f, 0.6f, -98))
                .Key(44, Rest(), Ease.InOutQuad)
                .Hit(7, 8, Rear, 4, HitLevel.Mid, new Vector2(1.6f, 0f), stun: 26, hitstop: 4, shake: 0.1f, radius: 0.14f).Vector(StrikeVector.Upward)
                .Hit(15, 16, Lead, 5, HitLevel.Mid, new Vector2(1.6f, 0f), stun: 28, hitstop: 5, shake: 0.14f, radius: 0.14f).Vector(StrikeVector.Upward)
                .Hit(23, 24, Rear, 9, HitLevel.Mid, new Vector2(0.7f, 7.6f), stun: 28, hitstop: 6, shake: 0.26f, launch: true, heavy: true, radius: 0.15f, postureMul: 1.3f).Vector(StrikeVector.Upward)
                .Fx(5, 10, FxKind.TrailBlade).Fx(13, 18, FxKind.TrailBladeN).Fx(21, 28, FxKind.TrailBlade).Fx(9, 14, FxKind.AfterImage).Fx(7, 7, FxKind.Dust).Fx(15, 15, FxKind.Dust).Fx(23, 23, FxKind.Dust)
                .Sword().Cancel(28).JumpCancel(28);
            Way(frenzy, 0, 1, 4, 10, 19, 31, 46, 59, 67, 67, 82, 96, 96, 105, 110, 111, 111, 111, 117, 125, 125, 132, 135, 133, 135, 135, 136, 137, 137, 137, 138);
            Opens(frenzy, 24, 28);

            // ===================== IN THE AIR =====================
            // 1: the left claws up under him, off one knee
            chase = new MoveDef(ChaseId, "Chasing Rake", 22)
                .Key(3, P(0.2f, -34, -0.16f, 0.73f, -0.23f, 0.94f, -138, 0.64f, 0.7f, -54).FootF(0.73f, 0.8f, -20f))
                .Key(5, P(0.29f, -27, -0.22f, 0.44f, 0.33f, 1.3f, -45, 0.4f, 0.79f, -41).FootF(0.44f, 0.55f, -20f), Ease.OutQuad)
                .Key(6, P(0.21f, -10, -0.08f, 0.44f, 0.34f, 1.52f, -5, 0.41f, 0.76f, -42).FootF(0.44f, 0.45f, -20f), Ease.Linear)
                .Key(7, P(0.12f, 8, 0.02f, 0.45f, 0.14f, 1.6f, 18, 0.4f, 0.67f, -50).FootF(0.45f, 0.33f, -20f), Ease.Linear)
                .Key(8, P(0.03f, 25, 0.11f, 0.45f, -0.11f, 1.53f, 38, 0.39f, 0.62f, -44))
                .Key(14, P(0, 31, 0.14f, 0.43f, -0.18f, 1.47f, 44, 0.4f, 0.64f, -35))
                .Key(22, Rest(), Ease.InOutQuad)
                .Hit(5, 7, Lead, 5, HitLevel.Mid, new Vector2(0.7f, 5.2f), stun: 24, hitstop: 5, shake: 0.12f, launch: true, radius: 0.16f)
                .Vector(StrikeVector.Upward).Fx(3, 9, FxKind.TrailBladeN).Sword().Air().Hang(6, 14);
            Strikes(chase, 5, 0.75f, -0.3f);

            // 2: the right ones down across him, and he hangs there
            maul = new MoveDef(MaulId, "Mauling Rake", 22)
                .Key(3, P(0.34f, 0, -0.41f, -0.02f, -0.28f, 1.37f, -117, 0.23f, 1.44f, 27).FootF(-0.02f, 0.66f, -20f))
                .Key(5, P(-0.02f, -34, -0.56f, -0.64f, -0.13f, 1.38f, 134, 0.77f, 0.69f, -13).FootF(-0.64f, 0.34f, -20f), Ease.OutQuad)
                .Key(6, P(-0.08f, -38, -0.67f, -0.66f, 0.27f, 1.26f, -28, 0.56f, 0.37f, -46, 0.11f), Ease.Linear)
                .Key(7, P(0.26f, -43, -0.79f, -0.1f, 0.72f, 0.8f, -60, 0.11f, 1.08f, -62).FootN(-0.79f, 0.5f, -20f), Ease.Linear)
                .Key(8, P(0.27f, -58, -0.56f, 0.08f, 0.42f, 0.48f, -89, 0.03f, 1.25f, -104).FootF(0.08f, 0.3f, -20f))
                .Key(14, P(0.32f, -58, -0.49f, 0.02f, 0.41f, 0.52f, -90, 0.02f, 1.31f, -108).FootF(0.02f, 0.38f, -20f))
                .Key(22, Rest(), Ease.InOutQuad)
                .Hit(5, 7, Rear, 5, HitLevel.Mid, new Vector2(0.8f, 6.4f), stun: 24, hitstop: 5, shake: 0.12f, launch: true, radius: 0.16f)
                .Fx(3, 9, FxKind.TrailBlade).Sword().Air().Hang(6, 14);
            Strikes(maul, 5, 0.76f, 0.2f);

            // 3: over backwards and head first into the deck with him
            dive = new MoveDef(DiveId, "Claw Dive", 36)
                .Key(4, P(-0.18f, -169, -0.99f, 0.11f, -0.62f, 0.46f, 170, -0.17f, 0.53f, 160).FootN(-0.99f, 1.11f, -20f).FootF(0.11f, 1.53f, -20f))
                .Key(8, P(0.39f, -95, -0.21f, -0.91f, 0.58f, 0.5f, -75, 0.55f, 0.55f, -69, 0.17f).FootF(-0.91f, 1.42f, -20f), Ease.OutQuad)
                .Key(14, P(0.4f, -87, -0.15f, -0.94f, 0.6f, 0.58f, -73, 0.6f, 0.63f, -58, 0.21f).FootF(-0.94f, 1.3f, -20f), Ease.Linear)
                .Key(20, P(0.41f, -67, -0.01f, -0.9f, 0.6f, 0.79f, -70, 0.66f, 1.12f, -31, 0.26f).FootF(-0.9f, 0.86f, -20f), Ease.Linear)
                .Key(21, P(0.41f, -66, 0, -0.89f, 0.68f, 0.83f, -62, 0.65f, 1.13f, -29).FootF(-0.89f, 0.82f, -20f))
                .Key(36, Rest(), Ease.InOutQuad)
                .Hit(8, 20, Both, 8, HitLevel.Overhead, new Vector2(1.0f, -9f), stun: 24, hitstop: 7, shake: 0.26f, knockdown: true, heavy: true, radius: 0.15f)
                .Vector(StrikeVector.HighOverhead).Fx(6, 20, FxKind.TrailBlade).Fx(6, 20, FxKind.TrailBladeN).Fx(3, 7, FxKind.AfterImage).Sword().Air();
            dive.Move(1, 3, 1.0f, 1.6f, true).Move(8, 8, 2.2f, -11f, true);
            Strikes(dive, 7, 0.76f, 0.35f, ender: true);

            // or, with Kick: heels over head, and the boot sends him at the wall
            hurl = new MoveDef(HurlId, "Wall Hurl", 28)
                .Key(4, P(-0.48f, 98, 0.39f, 0.29f, 0.19f, 0.07f, 14, -0.46f, 0.52f, 99).FootN(0.39f, 0.64f, -20f).FootF(0.29f, 0.95f, -20f))
                .Key(8, P(-0.2f, 44, 0.41f, 0.97f, -0.61f, 0.18f, -118, 0.02f, 1.18f, 47, 0.54f).FootF(1.26f, 0.01f, 100f), Ease.OutQuad)
                .Key(9, P(-0.03f, 33, 0.18f, 1, -0.7f, 0.47f, -131, 0.18f, 1.22f, 5, 0.6f).FootF(1.26f, 0.09f, 100f), Ease.Linear)
                .Key(10, P(0.32f, 34, -0.28f, 0.77f, -0.62f, 0.83f, -122, 0.15f, 1.37f, -13, 0.35f).FootF(1.05f, 0.51f, 100f), Ease.Linear)
                .Key(11, P(0.14f, 37, -0.48f, 0.52f, -0.35f, 0.45f, -95, 0.12f, 1.14f, -42).FootF(0.52f, 0.47f, -20f))
                .Key(18, P(0.12f, 36, -0.5f, 0.47f, -0.32f, 0.44f, -93, 0.05f, 1.1f, -101).FootF(0.47f, 0.39f, -20f))
                .Key(28, Rest(), Ease.InOutQuad)
                .Hit(8, 10, FarFoot, 8, HitLevel.Mid, new Vector2(9.5f, 5.4f), stun: 26, hitstop: 7, shake: 0.26f, knockdown: true, heavy: true, radius: 0.17f, postureMul: 1.2f)
                .Fx(6, 12, FxKind.TrailFootF).Fx(3, 7, FxKind.AfterImage).Air().Hang(6, 13);
            Strikes(hurl, 8, 0.9f, 0.45f, ender: true);
            for (int f = 9; f <= 14; f++) hurl.Step(f, self => self.NoteHurled());

            swat = new MoveDef(SwatId, "Air Swat", 16)
                .Key(2, P(0.19f, 7, 0.31f, 0.32f, 0.66f, 1.55f, 34, 0.15f, 1.41f, 46))
                .Key(5, P(0.23f, -8, -0.04f, 0.3f, 0.22f, 1.52f, 52, 0.75f, 1.34f, -16, 0.03f).FootF(0.3f, 0.38f, -20f), Ease.OutQuad)
                .Key(6, P(0.22f, -8, -0.04f, 0.32f, 0.22f, 1.49f, 49, 0.78f, 1.08f, -35, 0.09f).FootF(0.32f, 0.37f, -20f), Ease.Linear)
                .Key(7, P(0.24f, -10, -0.01f, 0.33f, 0.23f, 1.49f, 48, 0.72f, 0.97f, -44, 0.14f).FootF(0.33f, 0.38f, -20f), Ease.Linear)
                .Key(8, P(0.28f, -14, 0.03f, 0.34f, 0.24f, 1.52f, 48, 0.74f, 0.96f, -47).FootF(0.34f, 0.38f, -20f))
                .Key(11, P(0.3f, -23, 0.14f, 0.27f, 0.31f, 1.58f, 43, 0.76f, 0.9f, -39))
                .Key(16, Rest(), Ease.InOutQuad)
                .Hit(5, 7, Rear, 4, HitLevel.Overhead, new Vector2(0.7f, 4.4f), stun: 18, hitstop: 4, shake: 0.07f, radius: 0.12f)
                .Fx(3, 9, FxKind.TrailBlade).Sword().Air();
            Strikes(swat, 5, 0.76f, -0.15f);

            airKick = Legs(family.airKick, AirKickId, "Swoop Kick", 26, 6, 15);
            Strikes(airKick, 6, 0.76f, 0f);

            // ===================== THE STABS (Punch) =====================
            jab = new MoveDef("yamaneko.jab", "Claw Jab", 15)
                .Key(2, P(0.09f, -26, 0.54f, -0.6f, -0.15f, 0.64f, -137, -0.43f, 0.89f, -122))
                .Key(5, P(0.17f, -16, 0.11f, -0.51f, 0.84f, 1.08f, -19, -0.58f, 1.04f, -144, 0.26f), Ease.OutQuad)
                .Key(6, P(0.19f, -18, -0.01f, -0.17f, 0.83f, 1.11f, -17, -0.61f, 1.1f, -150, 0.22f), Ease.Linear)
                .Key(7, P(0.19f, -18, -0.05f, 0.03f, 0.83f, 1.12f, -19, -0.61f, 1.08f, -146))
                .Key(10, P(0.18f, -16, -0.08f, 0.15f, 0.82f, 1.14f, -18, -0.61f, 1.06f, -145))
                .Key(15, Rest(), Ease.InOutQuad)
                .Hit(5, 6, Lead, 3, HitLevel.High, new Vector2(0.3f, 0f), stun: 16, hitstop: 4, shake: 0.05f, radius: 0.09f)
                .Vector(StrikeVector.Thrust).Fx(4, 8, FxKind.TrailBladeN).Sword().Cancel(8);
            Way(jab, 0, 5, 11, 16, 31, 42, 47);

            hook = new MoveDef("yamaneko.hook", "Rear Stab", 18)
                .Key(3, P(0.2f, -4, -0.35f, 0.71f, 0.73f, 1.28f, -10, -0.31f, 0.74f, -114))
                .Key(6, P(0.04f, -17, -0.62f, 0.68f, 0.29f, 1.11f, -34, 0.84f, 0.97f, -4, 0.03f), Ease.OutQuad)
                .Key(7, P(0.05f, -24, -0.67f, 0.6f, -0.11f, 0.66f, -93, 0.82f, 0.79f, -15, 0.09f), Ease.Linear)
                .Key(8, P(0.08f, -20, -0.69f, 0.58f, 0.21f, 1.03f, -66, 0.47f, 0.6f, -56))
                .Key(12, P(0.09f, -19, -0.67f, 0.56f, 0.52f, 0.94f, -37, -0.02f, 0.64f, -158))
                .Key(18, Rest(), Ease.InOutQuad)
                .Hit(6, 7, Rear, 4, HitLevel.High, new Vector2(0.4f, 0f), stun: 18, hitstop: 4, shake: 0.07f, radius: 0.1f)
                .Vector(StrikeVector.Thrust).Fx(5, 9, FxKind.TrailBlade).Sword().Cancel(9);
            Way(hook, 3, 9, 17, 26, 34, 41, 45, 48, 48, 47);

            // from all fours, up into the thigh
            duck = new MoveDef("yamaneko.duck", "Low Claw", 16)
                .Key(3, P(-0.19f, -68, -0.13f, -0.29f, 0.49f, 0.05f, -75, 0.46f, 0.04f, -76))
                .Key(6, P(0.1f, -56, 0.16f, -0.71f, -0.06f, 0.61f, -117, 0.6f, 0.48f, -57, 0.04f).FootN(0.16f, 0.43f, -20f), Ease.OutQuad)
                .Key(7, P(0.16f, -55, 0.31f, -0.73f, -0.25f, 0.83f, -134, 0.61f, 0.85f, -19).FootN(0.31f, 0.42f, -20f), Ease.Linear)
                .Key(8, P(0.16f, -54, 0.33f, -0.72f, -0.27f, 0.85f, -141, 0.56f, 0.91f, -19).FootN(0.33f, 0.4f, -20f))
                .Key(12, P(0.06f, -43, 0.53f, -0.59f, 0.17f, 1.13f, 107, 0.33f, 0.93f, -19))
                .Key(16, Rest(), Ease.InOutQuad)
                .Hit(6, 7, Rear, 3, HitLevel.Mid, new Vector2(0.3f, 0f), stun: 18, hitstop: 4, shake: 0.05f, radius: 0.1f)
                .Vector(StrikeVector.Thrust).Fx(4, 9, FxKind.TrailBlade).Sword().Cancel(9);
            Way(duck, 3, 3, -11, -11, 5, 31, 33);

            stab = new MoveDef("yamaneko.stab", "Reaching Stab", 22)
                .Key(3, P(0.14f, 7, 0.42f, -0.61f, 0.64f, 1.02f, -21, -0.26f, 1.27f, 21))
                .Key(7, P(0.06f, -33, 0.64f, -0.71f, 0.3f, 1.08f, 13, 0.79f, 0.8f, -35), Ease.OutQuad)
                .Key(8, P(0.05f, -35, 0.62f, -0.71f, 0.3f, 1.03f, -1, 0.81f, 0.69f, -36, 0.1f), Ease.Linear)
                .Key(9, P(0.12f, -31, 0.51f, -0.66f, 0.47f, 0.82f, 6, 0.32f, 1.08f, -17))
                .Key(14, P(0.17f, -25, 0.44f, -0.54f, 0.57f, 0.85f, -20, 0.18f, 1.24f, 13))
                .Key(22, Rest(), Ease.InOutQuad)
                .Hit(7, 8, Rear, 5, HitLevel.Mid, new Vector2(0.7f, 0f), stun: 20, hitstop: 4, shake: 0.08f, radius: 0.11f)
                .Vector(StrikeVector.Thrust).Fx(5, 11, FxKind.TrailBlade).Sword().Cancel(10);
            Way(stab, 0, 5, 13, 23, 33, 42, 49, 51, 62, 62, 65, 65, 68, 68, 69);

            // off his feet and down on the man on the floor with both
            pin = new MoveDef("yamaneko.pin", "Pinning Claws", 24)
                .Key(4, P(0.36f, -16, -0.55f, 0.36f, 0.79f, 1.18f, -38, -0.03f, 1.28f, -48).FootN(-0.55f, 0.32f, -20f).FootF(0.36f, 0.36f, -20f))
                .Key(8, P(-0.01f, -52, 0.07f, -0.03f, 0.58f, 0.25f, -81, 0.33f, 0.52f, -45, 0.36f), Ease.OutQuad)
                .Key(9, P(-0.13f, -61, -0.06f, -0.14f, 0.63f, 0.14f, -76, 0.54f, 0.29f, -49, 0.35f), Ease.Linear)
                .Key(10, P(-0.26f, -75, -0.38f, -0.22f, 0.6f, 0.05f, -68, 0.59f, 0.35f, -47, 0.23f), Ease.Linear)
                .Key(14, P(-0.28f, -75, -0.3f, -0.29f, 0.57f, -0.02f, -66, 0.56f, -0.03f, -60))
                .Key(24, Rest(), Ease.InOutQuad)
                .Hit(8, 10, Both, 5, HitLevel.Mid, new Vector2(0.3f, 0.6f), stun: 18, hitstop: 5, shake: 0.14f, otg: true, radius: 0.14f)
                .Fx(6, 12, FxKind.TrailBlade).Fx(6, 12, FxKind.TrailBladeN).Fx(9, 9, FxKind.Dust).Sword().Cancel(13);
            Way(pin, 0, 2, 5, 10, 17, 26, 37, 49, 62, 69, 70, 70, 70, 75, 67, 67, 72, 77, 81, 84, 86, 88, 89);

            // ===================== THE LEGS (Kick) =====================
            snap = new MoveDef("yamaneko.snap", "Hammer Kick", 20)
                .Key(3, P(0.23f, 18, 0.03f, 0.14f, 0.66f, 1.57f, 9, -0.54f, 0.73f, -123).FootN(0.03f, 0.35f, -20f))
                .Key(6, P(0.38f, 48, 0.78f, -0.14f, 0.08f, 1.53f, 0, -0.14f, 1.46f, 39, 0.17f).FootN(1.18f, 1.23f, 100f), Ease.OutQuad)
                .Key(7, P(0.39f, 60, 0.94f, -0.17f, -0.09f, 1.32f, -67, -0.03f, 1.5f, 44, 0.5f).FootN(1.28f, 1.89f, 100f), Ease.Linear)
                .Key(8, P(0.37f, 73, 0.78f, -0.26f, -0.13f, 1.37f, -29, -0.05f, 1.37f, 64).FootN(0.78f, 1.78f, -20f))
                .Key(13, P(0.33f, 58, 0.67f, -0.24f, 0.37f, 1.58f, 13, 0.05f, 0.91f, 6).FootN(0.67f, 1.09f, -20f))
                .Key(20, Rest(), Ease.InOutQuad)
                .Hit(6, 7, NearFoot, 3, HitLevel.Mid, new Vector2(0.5f, 0f), stun: 18, hitstop: 4, shake: 0.08f, radius: 0.13f)
                .Fx(4, 9, FxKind.TrailFootN).Cancel(9);
            Way(snap, 0, 1, 7, 7, 21, 33, 37, 46, 46, 46, 46, 43, 43, 40, 35, 37, 42, 52, 61);

            turn = new MoveDef("yamaneko.turn", "Compass Kick", 23)
                .Key(4, P(0.08f, 48, 0.32f, -0.72f, -0.13f, 0.54f, -104, -0.71f, 0.6f, -134))
                .Key(7, P(0.1f, 139, 0.23f, 1.02f, -0.56f, 0.16f, -129, 0.32f, 1.12f, 25, 0.53f).FootF(1.45f, 1.21f, 100f), Ease.OutQuad)
                .Key(8, P(0.09f, -170, 0.24f, 0.59f, -0.56f, 0.29f, -146, 0.44f, 1.03f, 10, 0.22f).FootF(1, 1.42f, 100f), Ease.Linear)
                .Key(9, P(0.05f, -107, 0.24f, -0.58f, -0.41f, 0.28f, -134, 0.58f, 0.77f, -20).FootF(-0.58f, 0.52f, -20f))
                .Key(14, P(-0.02f, -61, 0.39f, -0.8f, -0.17f, 0.3f, -118, 0.67f, 0.77f, -41))
                .Key(23, Rest(), Ease.InOutQuad)
                .Hit(7, 8, FarFoot, 4, HitLevel.Mid, new Vector2(0.6f, 0f), stun: 20, hitstop: 4, shake: 0.1f, radius: 0.13f)
                .Fx(5, 11, FxKind.TrailFootF).Cancel(10);
            Way(turn, 0, 2, 9, 22, 25, 35, 35, 35, 34, 34, 30, 30, 26, 26, 26, 20, 20, 17);

            // back: over backwards, a boot under his chin on the way, and out of reach
            flip = new MoveDef("yamaneko.flip", "Backflip Kick", 30)
                .Key(4, P(0.12f, 14, 0.2f, 0.59f, 0, 1.62f, 35, 0.45f, 0.79f, -27).FootF(0.59f, 0.52f, -20f))
                .Key(8, P(-0.07f, 137, 0.18f, 0.88f, -0.64f, 0.76f, 116, 0.09f, 0.81f, 85, 0.36f).FootN(0.18f, 1.68f, -20f).FootF(1.32f, 0.92f, 100f), Ease.OutQuad)
                .Key(9, P(0.09f, 162, -0.12f, 0.76f, -0.51f, 1.01f, 136, 0.01f, 1.03f, 108, 0.6f).FootN(-0.12f, 1.84f, -20f).FootF(0.91f, 1.96f, 100f), Ease.Linear)
                .Key(10, P(0.13f, -177, -0.78f, 0.31f, -0.59f, 0.92f, 163, -0.39f, 0.96f, 153, 0.32f).FootN(-0.78f, 1.66f, -20f).FootF(0.41f, 2.16f, 100f), Ease.Linear)
                .Key(11, P(0.07f, -143, -0.99f, -0.42f, -0.44f, 0.21f, -148, -0.25f, 0.29f, -146).FootN(-0.99f, 0.38f, -20f).FootF(-0.42f, 1.59f, -20f))
                .Key(16, P(0.53f, -78, -0.09f, -0.94f, 0.58f, 0.75f, -73, 0.71f, 0.85f, -51).FootF(-0.94f, 1.27f, -20f))
                .Key(22, P(0.03f, -27, 0.22f, -0.41f, 0.18f, 1.21f, -30, 0.44f, 1.22f, 50))
                .Key(30, Rest(), Ease.InOutQuad)
                .Hit(8, 10, FarFoot, 5, HitLevel.Mid, new Vector2(2.2f, 3.4f), stun: 20, hitstop: 5, shake: 0.14f, knockdown: true, radius: 0.15f)
                .Invuln(4, 9).Fx(5, 14, FxKind.AfterImage).Fx(6, 13, FxKind.TrailFootF).Fx(5, 5, FxKind.Dust).Cancel(20);
            Way(flip, 0, 17, 19, 19, 19, 19, 19, 19, 19, 19, 17, 13, 8, 2, -5, -12, -20, -28, -35, -41, -46, -50, -53, -53, -55);

            sweep = new MoveDef("yamaneko.sweep", "Low Sweep", 22)
                .Key(4, P(0.13f, -15, -0.75f, 0.65f, -0.61f, 0.91f, -147, 0.47f, 1.15f, -4))
                .Key(7, P(-0.03f, 11, -0.66f, 0.82f, -0.65f, 0.85f, -156, 0.11f, 1.25f, 127, 0.6f).FootF(0.99f, -0.3f, 100f), Ease.OutQuad)
                .Key(8, P(-0.13f, 19, -0.59f, 0.87f, -0.52f, 0.67f, -147, -0.35f, 0.86f, 169, 0.6f).FootF(1.07f, -0.28f, 100f), Ease.Linear)
                .Key(9, P(-0.15f, 16, -0.57f, 0.88f, -0.36f, 0.49f, -130, -0.14f, 0.82f, 173))
                .Key(14, P(-0.15f, 5, -0.57f, 0.89f, -0.48f, 0.43f, -126, 0.09f, 0.77f, -155))
                .Key(22, Rest(), Ease.InOutQuad)
                .Hit(7, 8, FarFoot, 3, HitLevel.Low, new Vector2(0.5f, 3.0f), stun: 18, hitstop: 4, shake: 0.1f, knockdown: true, otg: true, radius: 0.13f)
                .Fx(5, 11, FxKind.TrailFootF).Fx(7, 7, FxKind.Dust).Cancel(10);
            Way(sweep, 3, 8, 13, 18, 22, 24, 24, 19, 18);

            shove = Legs(family.pushKick, "yamaneko.shove", "Shove Kick", 20, 6, 8).Cancel(10);
            Way(shove, 2, 7, 16, 16, 31, 31, 30, 29, 26, 26, 22, 22, 17, 8, 8, -4);

            // ===================== THE LINKS =====================
            // the three buttons weave: after any blow that landed each of them has something, and the claws are never far
            Links(rake, s: cross, p: hook, k: snap);
            Links(cross, s: rip, p: jab, k: snap);
            Links(rip, s: pounce, p: pin, k: turn);
            Links(pounce, s: savage, p: hook, k: turn);
            Links(savage, s: rise, p: pin, k: turn);
            Links(whirl, s: cross, p: jab, k: snap);
            Links(gut, s: rise, p: hook, k: sweep);
            Links(jab, s: cross, p: hook, k: snap);
            Links(hook, s: rake, p: stab, k: turn);
            Links(duck, s: rise, p: hook, k: sweep);
            Links(stab, s: cross, p: jab, k: snap);
            Links(pin, s: rise, p: hook, k: sweep);
            Links(snap, s: cross, p: hook, k: turn);
            Links(turn, s: rake, p: stab, k: flip);
            Links(shove, s: pounce, p: stab, k: turn);
            Links(flip, s: pounce, p: stab, k: shove);
            Links(sweep, s: rise, p: pin, k: turn);
            // out of the launchers Weapon, Punch and Kick are a leap after him (Opens); the Special goes on the ground
            rise.chain[Btn.X] = frenzy;
            frenzy.chain[Btn.X] = frenzy;

            // Kage's own three kicks lead into this weapon's blows
            if (family.arts is { } arts)
            {
                compassHeel = Own(arts.compassHeel);
                returningHeel = Own(arts.returningHeel)?.Cancel(26);
                turningKick = Own(arts.turningKick);
                if (compassHeel != null) Links(compassHeel, s: cross, p: hook, k: returningHeel);
                if (returningHeel != null) Links(returningHeel, s: pounce, p: pin, k: shove);
                if (turningKick != null)
                {
                    Links(turningKick, s: pounce, p: stab, k: shove);
                    turn.chain[Btn.K] = turningKick;
                }
            }
        }

        // =====================================================================================
        //  THE AIR RAVE
        // =====================================================================================
        /// <summary>A launcher: from <paramref name="seen"/> on it is known that he has thrown the foe up, and from <paramref name="from"/> on a press takes him after him.</summary>
        void Opens(MoveDef launcher, int seen, int from)
        {
            for (int f = seen; f < launcher.total; f++)
            {
                bool leaps = f >= from;
                launcher.Step(f, self =>
                {
                    if (_thrown < 0 && self.moveHit && self.opponent != null && self.opponent.state == FState.Launched) (_thrown, _struck) = (Frame(self), 0);
                    if (leaps && _thrown >= 0) self.LeapAfter(this);
                });
            }
        }

        /// <summary>
        /// A strike in the air: it is counted as it begins, in the rave he goes to where the foe will be on frame <paramref name="at"/> (how far short of him, how far over him), and once it has
        /// landed a dash takes him out of it. <paramref name="ender"/>: nothing follows it.
        /// </summary>
        void Strikes(MoveDef m, int at, float ahead, float over, bool ender = false)
        {
            m.Step(0, _ => _struck = ender ? MostStrikes : _struck + 1);
            for (int f = 0; f < at; f++)
            {
                int left = at - f;
                m.Step(f, self => { if (Raving) self.Stalk(ahead, over, left); });
            }
            if (!ender) for (int f = at + 1; f < m.total; f++) m.Step(f, self => self.DashOutOfAir(StrikesLeft > 0));
        }

        static int Frame(Fighter self) => self.ctx != null ? self.ctx.Clock.Frame : 0;

        bool Raving => _thrown >= 0;
        /// <summary>Strikes he still has in the air; 0 when no launcher of his has thrown anybody up.</summary>
        public int StrikesLeft => Raving ? Mathf.Max(0, MostStrikes - _struck) : 0;
        /// <summary>He has thrown the foe up and has not struck him in the air yet.</summary>
        public bool ChaseReady => Raving && _struck == 0;

        /// <summary>One frame of the fight: he stands on the deck again, or has let the foe come down, and the rave is over.</summary>
        internal void Watch(Fighter self)
        {
            if (_thrown < 0) return;
            bool up = self.state is FState.Air or FState.Dash || (self.IsAttacking && (self.move.airborne || self.move == rise || self.move == frenzy));      // the first frame of a jump is still on the deck
            if (self.Grounded && !up || _struck == 0 && Frame(self) - _thrown > RaveOpens) _thrown = -1;
        }

        /// <summary>What a button is in the air: in the rave the next strike of it, else as from any jump.</summary>
        MoveDef InAir(Btn b, int dy, Fighter self)
        {
            if (Raving)
            {
                if (StrikesLeft <= 0) return null;
                if (b is Btn.K or Btn.X) return hurl;
                if (b is not (Btn.S or Btn.P)) return null;
                return dy < 0 || _struck >= MostStrikes - 1 ? dive : _struck == 0 ? b == Btn.P ? swat : chase : maul;
            }
            bool again = self != null && self.IsAttacking && self.move.airborne;        // out of a strike that landed: once
            if (again && self.move != swat && self.move != airKick) return null;
            return b switch { Btn.P => again ? maul : swat, Btn.K => airKick, Btn.S => dive, _ => null };
        }

        // =====================================================================================
        /// <summary>
        /// Carries him as the standing foot of the drawings asks: where he is at the end of each frame from the first on, in centimetres ahead of where he began. The feet stay where they were
        /// set down, and whatever way is left is gone while both are off the deck.
        /// </summary>
        static MoveDef Way(MoveDef m, params int[] cm)
        {
            for (int i = 0; i < cm.Length; i++) m.Move(i + 1, i + 1, (cm[i] - (i > 0 ? cm[i - 1] : 0)) * 0.6f);
            return m.Move(cm.Length + 1, cm.Length + 1, 0f);
        }

        static void Links(MoveDef m, MoveDef s, MoveDef p, MoveDef k)
        {
            m.chain[Btn.S] = s;
            m.chain[Btn.P] = p;
            m.chain[Btn.K] = k;
        }

        /// <summary>A kick of the family's, its poses as they are, under times, links and steps of its own.</summary>
        static MoveDef Legs(MoveDef from, string id, string display, int total, int first, int last)
        {
            var m = new MoveDef(id, display, total) { airborne = from.airborne, endsOnLanding = from.endsOnLanding };
            m.keys.AddRange(from.keys);
            foreach (var h in from.hits)
            {
                var own = h.Copy();
                (own.from, own.to) = (first, last);
                m.hits.Add(own);
            }
            foreach (var e in from.fx) m.Fx(first - 1, last + 1, e.kind);
            return m;
        }

        /// <summary>One of Kage's own kicks as it is, to be given links of this weapon.</summary>
        static MoveDef Own(MoveDef from)
        {
            if (from == null) return null;
            var m = new MoveDef(from.id, from.display, from.total) { cancelFrom = from.cancelFrom, profiledOnly = from.profiledOnly };
            m.keys.AddRange(from.keys);
            m.hits.AddRange(from.hits);
            m.motions.AddRange(from.motions);
            m.fx.AddRange(from.fx);
            return m;
        }

        /// <summary>Picks a technique from button + direction (relative to facing) + context.</summary>
        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (air) return InAir(b, dy, self);
            // out of a launcher that has thrown him up every blow is one in the air: the leap takes it there (Opens)
            if (Raving && b != Btn.X && self != null && self.IsAttacking && (self.move == rise || self.move == frenzy)) return InAir(b, dy, self);
            var m = OnDeck(b, fwd, dy, self);
            // the same press again, out of the very blow it began, is that blow's own link
            if (m != null && self != null && self.IsAttacking && self.move == m && m.chain.TryGetValue(b, out var next)) return next;
            return m;
        }

        MoveDef OnDeck(Btn b, int fwd, int dy, Fighter self)
        {
            if (Taught(b, fwd, dy, false, self) is { } taught) return taught;
            var foe = self != null ? self.opponent : null;
            float near = foe != null ? Mathf.Abs(foe.transform.position.x - self.transform.position.x) : 99f;
            switch (b)
            {
                case Btn.P:
                    if (dy < 0) return foe != null && foe.state == FState.Down && near < 1.6f ? pin : duck;
                    if (fwd > 0) return near < 0.85f && foe.CanBeThrown ? throwGrab : stab;
                    return jab;
                case Btn.K:
                    if (dy < 0) return sweep;
                    if (fwd > 0) return shove;
                    return fwd < 0 ? flip : snap;
                case Btn.S:
                    if (dy < 0) return gut;
                    if (dy > 0) return rise;
                    if (fwd < 0) return whirl;
                    return fwd > 0 || (self != null && self.IsForwardDash) ? pounce : rake;
                case Btn.X:
                    return frenzy;
            }
            return null;
        }

        /// <summary>His own techniques, as the family has them (<see cref="KageArts"/>). Null for the family's set of a foe.</summary>
        new MoveDef Taught(Btn b, int fwd, int dy, bool air, Fighter self) => Mine(_family.arts?.Select(b, fwd, dy, air, self));

        MoveDef Mine(MoveDef m) => m == null ? null : m.id == turningKick?.id ? turningKick : m.id == compassHeel?.id ? compassHeel : m.id == returningHeel?.id ? returningHeel : m;

        public override IEnumerable<MoveDef> All
        {
            get
            {
                foreach (var m in new[]
                {
                    rake, cross, rip, pounce, savage, whirl, gut, rise, frenzy, chase, maul, hurl, dive, swat, airKick, jab, hook, duck, stab, pin, snap, turn, shove, flip, sweep,
                    throwGrab, throwWhiff, roll, backflip, getUp, getUpFront,
                }) yield return m;
                if (_family.arts != null)
                    foreach (var m in _family.arts.All) yield return Mine(m);
            }
        }
    }
}
