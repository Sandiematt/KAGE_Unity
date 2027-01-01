using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Nisshoku, the eclipse crescents (docs/weapon-moves/nisshoku.md): a dancer of capoeira with a crescent round each fist, the silver moon in the lead hand and the golden sun in the rear one.
    /// Every blow is a turn or a step through, and the next one comes out of it. The two do not go at one pace.
    /// <list type="bullet">
    /// <item><b>The moon</b> (<see cref="Moon"/>) is quick, low and never where it was: contact after 5 to 8 frames, and he goes under the foe's blow on his way. Each blow of it that lands stores a
    /// charge, two at the most.</item>
    /// <item><b>The sun</b> (<see cref="NisshokuStyle"/>) is hauled up, held, and let fall: contact after 12 to 17 frames, hard, and out of reach of the next blow for a moment when it meets nobody. Each
    /// that lands spends a charge, and the foe is thrown up and bounces off the deck when it comes down.</item>
    /// <item><b>Both together</b> (<see cref="Together"/>): with two charges the blow is a <b>Total Eclipse</b>, and a wave goes out from it (Fighter.Nisshoku.cs). Weapon after a second moon goes
    /// straight to the Crossing Eclipse (<see cref="CancelWhen.FullCharge"/>). With fewer they neither store nor spend.</item>
    /// <item><b>Keeping them</b>: Back + Weapon is the moon again (<see cref="retreat"/>), out of the string too, because a held direction branches a link. It carries him out of reach, and Weapon after
    /// it brings him back in behind the sun.</item>
    /// <item><b>The moon out of his hand</b> (NisshokuMoves.Moon.cs): Weapon held, or Forward + Weapon held, sends it out to wheel where it stops, and he fights on with the sun and his legs. Weapon or
    /// Special then shuts the two on whatever is between them (<see cref="implode"/>); Back + Weapon calls it home (<see cref="home"/>).</item>
    /// </list>
    /// <para>
    /// The poses are taken from the drawings (Tools/kage_combat/characters/kage_nisshoku.py), where the frames and windows stand once more: change both. <c>BladeN</c> is always the moon and
    /// <c>Blade</c> always the sun, whichever way he faces: one short line each, from the bar out through the arc.
    /// </para>
    /// </summary>
    public sealed partial class NisshokuMoves : StyledMoves
    {
        public const string HookId = "nisshoku.hook", UpperId = "nisshoku.upper", EclipseId = "nisshoku.eclipse", ShoulderId = "nisshoku.shoulder", RetreatId = "nisshoku.retreat",
            AnkleId = "nisshoku.ankle", LaunchId = "nisshoku.launch", DiveId = "nisshoku.dive", TapId = "nisshoku.tap", FlareId = "nisshoku.flare", DipId = "nisshoku.dip", PressId = "nisshoku.press",
            PinId = "nisshoku.pin", AuId = "nisshoku.au", SwatId = "nisshoku.swat", CoronaId = "nisshoku.corona";

        /// <summary>The moves of the moon alone: they store a charge.</summary>
        public static readonly string[] Moon = { HookId, RetreatId, AnkleId, TapId, DipId, AuId, SwatId };
        /// <summary>The moves of both crescents: at two charges a Total Eclipse. The last one shuts them from across the stage and has a rule of its own.</summary>
        public static readonly string[] Together = { EclipseId, DiveId, PinId, CoronaId, ImplodeId };

        /// <summary>From the knuckles' side of the bar to the arc, metres. A line starts 0.08 m from the middle of the fist, so the arc is 0.29 m from it and 0.25 m past the knuckles.</summary>
        public const float BladeLength = 0.21f;
        /// <summary>Rage the Special costs.</summary>
        public const int CoronaCost = 25;

        // the string, the Weapon button with a direction and in the air, the small arcs (Punch), the Special and the legs (Kick)
        public readonly MoveDef hook, upper, eclipse;
        public readonly MoveDef shoulder, retreat, ankle, launch, dive;
        public readonly MoveDef tap, flare, dip, au, press, pin, swat, corona;
        public readonly MoveDef orbit, implode, home;
        public readonly MoveDef snap, turn, shove, heel, sweep, airKick, turningKick;

        readonly TwinMoves _family;

        static readonly HitPoint[] Sun = { HitPoint.Blade }, MoonEdge = { HitPoint.BladeN }, Both = { HitPoint.Blade, HitPoint.BladeN };
        /// <summary>Corona: every limb of his is a ray of it, the knee he drives at the foe as well.</summary>
        static readonly HitPoint[] Rays = { HitPoint.Blade, HitPoint.BladeN, HitPoint.FootN, HitPoint.ShinN, HitPoint.KneeN, HitPoint.FootF, HitPoint.ShinF };
        static readonly HitPoint[] Left = { HitPoint.FootN, HitPoint.ShinN }, Right = { HitPoint.FootF, HitPoint.ShinF };

        /// <summary>The height of the hips and the lean, the two feet, then the moon's hand with the angle of its line and the sun's with its own. ahead: how far the hips go out over the feet.</summary>
        static Pose P(float hip, float lean, float front, float back, float nx, float ny, float bladeN, float fx, float fy, float blade, float ahead = 0f) =>
            new Pose().Dual().Hip(ahead, hip, lean * 0.3f).Chest(lean * 0.7f).Head(lean * -0.8f).Feet(front, back).HandN(nx, ny).BladeN(bladeN).HandF(fx, fy).Blade(blade);

        /// <summary>The stance: low and open, the moon before his face and the sun trailing behind his hip.</summary>
        static Pose Rest() => P(-0.08f, -12, 0.62f, -0.6f, 0.75f, 1.23f, 32, -0.52f, 0.6f, -121);

        public NisshokuMoves(TwinMoves family) : base(family)
        {
            _family = family;

            // ===================== THE STRING (Weapon) =====================
            // 1: he steps through, and his whole left side brings the moon round. Held, the moon goes out of his hand instead (NisshokuStyle.holds)
            hook = new MoveDef(HookId, "Moon Hook", 20)
                .Key(3, P(0.17f, -35, 0.2f, -0.31f, -0.37f, 0.97f, -99, 0.29f, 1.16f, -49))
                .Key(5, P(0.09f, -29, 0.03f, 0.32f, 0.28f, 1.18f, -13, -0.21f, 1.2f, -174))
                .Key(6, P(0.01f, -15, -0.14f, 0.48f, 0.61f, 1.35f, 0, -0.67f, 1.02f, -170, 0.07f), Ease.OutQuad)
                .Key(7, P(0, -3, -0.27f, 0.38f, 0.61f, 1.52f, -19, -0.76f, 0.96f, -171, 0.1f), Ease.Linear)
                .Key(8, P(0.05f, 9, -0.18f, 0.28f, 0.59f, 1.51f, 4, -0.76f, 0.84f, -151))
                .Key(12, P(0.08f, 18, 0, 0.22f, 0.57f, 1.48f, 6, -0.7f, 0.75f, -136).FootN(0, 0.39f, -20f))
                .Key(16, P(0.06f, 14, 0.27f, -0.01f, 0.61f, 1.45f, 16, -0.62f, 0.68f, -123).FootN(0.27f, 0.46f, -20f))
                .Key(20, Rest(), Ease.InOutQuad)
                .Hit(6, 7, MoonEdge, 5, HitLevel.High, new Vector2(0.3f, 0f), stun: 27, hitstop: 4, shake: 0.07f, radius: 0.1f)
                .Vector(StrikeVector.Mid).Fx(5, 9, FxKind.TrailBladeN).Sword().Cancel(9);

            // 2: out of that step he sinks and hauls the sun down behind his knee, and it comes up through the foe
            upper = new MoveDef(UpperId, "Sun Uppercut", 38)
                .Key(4, P(-0.1f, -38, -0.42f, 0.48f, 0.65f, 0.52f, -59, -0.44f, 0.66f, -158))
                .Key(7, P(-0.02f, -38, -0.44f, 0.49f, 0.71f, 0.69f, -49, -0.36f, 0.64f, -155))
                .Key(11, P(-0.03f, -37, -0.44f, 0.5f, 0.72f, 0.7f, -48, -0.34f, 0.63f, -154))
                .Key(13, P(-0.08f, -29, -0.53f, 0.55f, 0.48f, 1.1f, -32, 0.12f, 0.39f, -98))
                .Key(14, P(-0.16f, -18, 0.62f, -0.64f, 0.1f, 1.01f, -38, 0.8f, 0.67f, -17, 0.06f), Ease.OutQuad)
                .Key(16, P(-0.24f, -15, 0.66f, -0.68f, -0.01f, 0.88f, -56, 0.57f, 1.08f, 82), Ease.Linear)
                .Key(17, P(-0.25f, -15, 0.66f, -0.68f, -0.04f, 0.85f, -60, 0.52f, 1.14f, 98))
                .Key(24, P(-0.25f, -14, 0.66f, -0.67f, -0.1f, 0.78f, -101, 0.36f, 1.25f, 130))
                .Key(31, P(-0.19f, -12, 0.63f, -0.63f, -0.36f, 0.64f, -165, -0.03f, 1.26f, 161))
                .Key(38, Rest(), Ease.InOutQuad)
                .Hit(14, 16, Sun, 14, HitLevel.Mid, new Vector2(0.4f, 0f), stun: 36, hitstop: 9, shake: 0.22f, heavy: true, radius: 0.13f, postureMul: 1.3f)
                .Vector(StrikeVector.Upward).Gust(14, new Vector2(4f, 9f), 0.16f).Fx(11, 18, FxKind.TrailBlade).Fx(14, 14, FxKind.Dust).Sword().Cancel(28).CancelOnHit(24).JumpCancel(25);

            // 3: once round on the deck with both arms over him, and both come down through the same place
            eclipse = new MoveDef(EclipseId, "Crossing Eclipse", 46)
                .Key(4, P(0.24f, 6, -0.01f, -0.75f, 0.79f, 1.24f, -14, -0.62f, 0.96f, -121).FootF(-0.75f, 0.26f, -20f))
                .Key(9, P(0.24f, 13, -0.6f, 1.02f, 0.15f, 0.83f, -31, -0.34f, 1.59f, -104).FootF(1.02f, 0.85f, -20f))
                .Key(13, P(0.2f, 14, -0.62f, 1.01f, 0.13f, 0.78f, -30, -0.34f, 1.56f, -102).FootF(1.01f, 0.74f, -20f))
                .Key(16, P(0.23f, -2, 0.12f, -0.07f, -0.49f, 1.19f, 172, 0.24f, 1.6f, 134).FootN(0.12f, 0.42f, -20f))
                .Key(17, P(-0.08f, -15, 0.41f, -0.16f, 0.14f, 1.21f, 4, 0.37f, 0.87f, 14), Ease.OutQuad)
                .Key(20, P(-0.27f, -20, 0.32f, -0.26f, 0.71f, 0.78f, -47, 0.2f, 0.18f, -77, 0.12f), Ease.Linear)
                .Key(21, P(-0.29f, -24, 0.33f, -0.3f, 0.72f, 0.52f, -51, 0.14f, 0.13f, -83).FootF(-0.3f, 0.27f, -20f))
                .Key(29, P(-0.28f, -29, 0.31f, -0.33f, 0.61f, 0.43f, -63, 0.1f, 0.13f, -88).FootF(-0.33f, 0.26f, -20f))
                .Key(38, P(0.12f, -5, 0.57f, -0.67f, 0.43f, 0.87f, -76, -0.05f, 1.01f, -44))
                .Key(46, Rest(), Ease.InOutQuad)
                .Hit(17, 20, Both, 21, HitLevel.Mid, new Vector2(2.4f, 1.4f), stun: 30, hitstop: 12, shake: 0.38f, knockdown: true, heavy: true, radius: 0.14f, postureMul: 1.7f)
                .Gust(17, new Vector2(6f, -8f), 0.2f).Fx(6, 11, FxKind.AfterImage).Fx(13, 22, FxKind.TrailBlade).Fx(13, 22, FxKind.TrailBladeN).Fx(18, 18, FxKind.Dust).Sword().Cancel(35).CancelOnHit(31)
                .Step(17, Total);

            // ===================== WEAPON AND A DIRECTION =====================
            // forward: a long step with the sun drawn up behind him, and then over his shoulder like a wheel. Held, the moon goes out instead
            shoulder = new MoveDef(ShoulderId, "Sun Wheel", 42)
                .Key(4, P(0.26f, 6, 0.24f, -0.49f, 0, 1.22f, -174, -0.2f, 1.31f, -12).FootF(-0.49f, 0.27f, -20f))
                .Key(8, P(0.25f, 5, -0.17f, 0.14f, -0.24f, 1.25f, 145, -0.71f, 1.29f, -116).FootF(0.14f, 0.3f, -20f))
                .Key(12, P(0.25f, 4, -0.22f, 0.21f, -0.28f, 1.25f, 139, -0.69f, 1.31f, -116).FootF(0.21f, 0.3f, -20f))
                .Key(15, P(0.11f, 1, -0.53f, 0.58f, -0.51f, 0.77f, -135, -0.12f, 1.35f, -151).FootF(0.58f, 0.26f, -20f))
                .Key(16, P(0.03f, -1, -0.69f, 0.62f, -0.48f, 0.61f, -129, 0.38f, 1.22f, 36), Ease.OutQuad)
                .Key(19, P(0.02f, -6, -0.78f, 0.47f, -0.34f, 0.61f, -123, 0.74f, 0.93f, -46, 0.03f).FootN(-0.78f, 0.32f, -20f), Ease.Linear)
                .Key(20, P(0.02f, -7, -0.77f, 0.44f, -0.32f, 0.62f, -120, 0.71f, 0.91f, -46).FootN(-0.77f, 0.32f, -20f))
                .Key(27, P(0.03f, -8, -0.75f, 0.36f, -0.28f, 0.64f, -116, 0.39f, 1.03f, -49).FootN(-0.75f, 0.34f, -20f))
                .Key(35, P(0.06f, -12, -0.68f, 0.23f, -0.23f, 0.67f, -112, 0.11f, 1.06f, -67).FootN(-0.68f, 0.33f, -20f))
                .Key(42, Rest(), Ease.InOutQuad)
                .Hit(16, 19, Sun, 17, HitLevel.High, new Vector2(1.0f, 0f), stun: 32, hitstop: 10, shake: 0.28f, heavy: true, radius: 0.14f, postureMul: 1.5f)
                .Gust(16, new Vector2(8f, -4f), 0.18f).Fx(6, 11, FxKind.AfterImage).Fx(13, 21, FxKind.TrailBlade).Fx(15, 15, FxKind.Dust).Sword().Cancel(31).CancelOnHit(27);

            // back: the arms that throw him into the back flip cut the foe first. He is gone with the charge
            retreat = new MoveDef(RetreatId, "Moon Retreat", 33)
                .Key(4, P(-0.15f, -40, 0.49f, -0.36f, -0.18f, 1.09f, -161, -0.44f, 1.29f, 150).FootN(0.49f, 0.29f, -20f))
                .Key(7, P(-0.16f, 4, 0.48f, -0.35f, 0.51f, 0.58f, -30, 0.5f, 0.58f, -30))
                .Key(8, P(-0.14f, 17, 0.48f, -0.37f, 0.36f, 1.23f, 18, 0.29f, 1.1f, 16, 0.06f), Ease.OutQuad)
                .Key(9, P(0.15f, 37, 0.41f, -0.43f, -0.4f, 1.79f, 69, -0.34f, 1.79f, 123), Ease.Linear)
                .Key(11, P(0.11f, 67, 0.37f, 0.26f, -0.37f, 1.5f, 58, -0.35f, 1.54f, 111).FootN(0.37f, 0.61f, -20f).FootF(0.26f, 0.76f, -20f))
                .Key(14, P(0.22f, 75, 0.22f, -0.05f, -0.1f, 1.3f, 57, -0.18f, 1.29f, 83).FootN(0.22f, 1.69f, -20f).FootF(-0.05f, 1.69f, -20f))
                .Key(18, P(0.1f, -75, -0.47f, -0.79f, -0.21f, 0.63f, -158, -0.46f, 0.76f, -170).FootN(-0.47f, 0.96f, -20f).FootF(-0.79f, 0.98f, -20f))
                .Key(22, P(0.11f, -67, 0.44f, -0.56f, 0.32f, 0.45f, -85, -0.12f, 0.58f, -115).FootN(0.44f, 0.29f, -20f))
                .Key(27, P(0.1f, -19, 0.51f, -0.38f, 0.15f, 0.67f, -87, -0.06f, 0.68f, -72))
                .Key(33, Rest(), Ease.InOutQuad)
                .Hit(8, 9, MoonEdge, 5, HitLevel.Mid, new Vector2(0.4f, 0f), stun: 24, hitstop: 4, shake: 0.08f, radius: 0.11f)
                .Vector(StrikeVector.Upward).Invuln(10, 24).Fx(6, 11, FxKind.TrailBladeN).Fx(12, 16, FxKind.AfterImage).Fx(10, 10, FxKind.Dust).Sword().Cancel(26);

            // down: he drops onto one hand, under whatever is coming, and turns below it, the moon a hand over the deck
            ankle = new MoveDef(AnkleId, "Moon Ankle Cut", 23)
                .Key(4, P(0.09f, -73, -0.12f, 0.35f, -0.4f, 0.88f, -123, 0.59f, 0.8f, -12))
                .Key(7, P(0.02f, -75, -0.84f, 0.37f, 0.7f, 0.37f, -50, 0.42f, 0.65f, -28))
                .Key(8, P(-0.09f, -75, -0.89f, 0.4f, 1, 0.51f, -28, 0.4f, 0.59f, -23, 0.18f), Ease.OutQuad)
                .Key(9, P(-0.17f, -72, -0.87f, 0.43f, 1.11f, 0.66f, -52, 0.4f, 0.51f, -23, 0.17f), Ease.Linear)
                .Key(10, P(-0.3f, -65, -0.88f, 0.45f, 1.1f, 0.64f, -28, 0.37f, 0.4f, -21))
                .Key(14, P(-0.31f, -63, -0.87f, 0.45f, 1.09f, 0.64f, -23, 0.37f, 0.38f, -21))
                .Key(19, P(-0.08f, -42, -0.29f, 0.04f, 0.97f, 1.06f, 1, 0.07f, 0.38f, -65).FootF(0.04f, 0.35f, -20f))
                .Key(23, Rest(), Ease.InOutQuad)
                .Hit(8, 9, MoonEdge, 5, HitLevel.Low, new Vector2(0.3f, 0f), stun: 29, hitstop: 4, shake: 0.08f, otg: true, radius: 0.12f)
                .Vector(StrikeVector.Low).Invuln(3, 7).Fx(6, 11, FxKind.TrailBladeN).Sword().Cancel(11);

            // up: down into a crouch, and off the deck out of it, the sun right over his head. It throws up by itself; a charge throws higher and makes the bounce sure
            launch = new MoveDef(LaunchId, "Sun Launcher", 42)
                .Key(4, P(-0.11f, 5, -0.65f, 0.65f, 0.08f, 1.18f, 133, -0.6f, 0.55f, -135))
                .Key(8, P(-0.02f, -4, -0.65f, 0.55f, 0.67f, 0.84f, -34, -0.35f, 0.48f, -134))
                .Key(12, P(-0.01f, -5, -0.65f, 0.54f, 0.65f, 0.82f, -35, -0.31f, 0.48f, -134))
                .Key(14, P(0.13f, -1, -0.6f, 0.39f, 0.08f, 1.33f, -28, 0.31f, 0.58f, -81))
                .Key(15, P(0.16f, 1, -0.58f, 0.27f, -0.14f, 1.46f, 11, 0.76f, 1.08f, -14, 0.12f), Ease.OutQuad)
                .Key(17, P(0.28f, -8, -0.6f, 0.28f, -0.22f, 1.53f, 40, 0.28f, 1.86f, 126).FootN(-0.6f, 0.32f, -20f).FootF(0.28f, 0.29f, -20f), Ease.Linear)
                .Key(18, P(0.27f, -11, -0.6f, 0.28f, -0.2f, 1.49f, 52, 0.12f, 1.91f, 141).FootN(-0.6f, 0.31f, -20f).FootF(0.28f, 0.29f, -20f))
                .Key(26, P(0.17f, -12, -0.65f, 0.26f, -0.1f, 1.27f, 107, -0.49f, 1.07f, -112))
                .Key(35, P(0.15f, 9, 0.36f, -0.37f, 0.25f, 1.47f, 48, 0.07f, 1.36f, 55))
                .Key(42, Rest(), Ease.InOutQuad)
                .Hit(15, 17, Sun, 15, HitLevel.Mid, new Vector2(0.6f, 7f), stun: 34, hitstop: 10, shake: 0.28f, launch: true, heavy: true, radius: 0.14f, postureMul: 1.3f)
                .Vector(StrikeVector.Upward).Gust(15, new Vector2(2f, 11f), 0.18f).Fx(12, 20, FxKind.TrailBlade).Fx(15, 15, FxKind.Dust).Sword().Cancel(31).CancelOnHit(26).JumpCancel(25);

            // ===================== IN THE AIR =====================
            // both arms over his head at the top of his jump, and down behind the two
            dive = new MoveDef(DiveId, "Overlapping Dive", 38)
                .Key(2, P(-0.18f, -12, 0.38f, 0.22f, 0.32f, 1.31f, 50, 0.26f, 0.89f, 16))
                .Key(5, P(0.09f, 31, 0.5f, 0.22f, -0.43f, 1.47f, 129, -0.44f, 1.59f, 152).FootN(0.5f, 0.29f, -20f))
                .Key(8, P(0.15f, 6, 0.36f, -0.21f, -0.18f, 1.62f, 87, -0.17f, 1.67f, 100).FootN(0.36f, 0.31f, -20f))
                .Key(9, P(0.11f, -20, 0.28f, -0.44f, 0.34f, 1.39f, 21, 0.3f, 1.27f, 20))
                .Key(10, P(0.05f, -39, 0.23f, -0.58f, 0.71f, 0.78f, -34, 0.52f, 0.91f, -34, 0.13f), Ease.OutQuad)
                .Key(15, P(0.03f, -51, 0.21f, -0.66f, 0.72f, 0.61f, -55, 0.61f, 0.79f, -54, 0.28f), Ease.Linear)
                .Key(21, P(0.04f, -60, 0.2f, -0.71f, 0.71f, 0.53f, -69, 0.65f, 0.74f, -61, 0.36f), Ease.Linear)
                .Key(26, P(0.07f, -61, 0.22f, -0.71f, 0.75f, 0.57f, -64, 0.67f, 0.78f, -55, 0.37f), Ease.Linear)
                .Key(27, P(0.07f, -61, 0.22f, -0.7f, 0.85f, 0.63f, -54, 0.81f, 0.57f, -54))
                .Key(30, P(0.11f, -55, 0.25f, -0.53f, 0.88f, 0.76f, -44, 0.86f, 0.71f, -37))
                .Key(34, P(0.13f, -52, 0.26f, -0.43f, 0.89f, 0.84f, -38, 0.83f, 0.85f, -28))
                .Key(38, Rest(), Ease.InOutQuad)
                .Move(2, 7, 1.2f).Move(8, 8, 2.6f, -10f, true)
                .Hit(10, 26, Both, 14, HitLevel.Overhead, new Vector2(1.0f, -3.2f), stun: 26, hitstop: 10, shake: 0.28f, knockdown: true, heavy: true, radius: 0.13f, postureMul: 1.3f)
                .Vector(StrikeVector.HighOverhead).Fx(4, 9, FxKind.AfterImage).Fx(9, 26, FxKind.TrailBlade).Fx(9, 26, FxKind.TrailBladeN).Sword().Air();

            swat = new MoveDef(SwatId, "Moon Swat", 19)
                .Key(2, P(0.17f, -55, -0.19f, 0.14f, -0.36f, 1.31f, 175, 0.83f, 0.73f, -19))
                .Key(4, P(0.11f, -61, -0.46f, -0.02f, 0.13f, 1.2f, 171, -0.04f, 0.58f, -109))
                .Key(5, P(0.1f, -60, -0.49f, -0.02f, 0.5f, 1.07f, -31, -0.42f, 0.96f, -162), Ease.OutQuad)
                .Key(9, P(0.1f, -49, -0.48f, 0.02f, 0.65f, 0.7f, -69, -0.51f, 1.11f, -171, 0.24f), Ease.Linear)
                .Key(10, P(0.08f, -39, -0.46f, 0.05f, 0.64f, 0.8f, -47, -0.53f, 1.02f, -162))
                .Key(13, P(0.14f, -25, -0.47f, 0.18f, 0.29f, 1.22f, 7, -0.49f, 0.9f, -144))
                .Key(16, P(0.15f, -21, -0.47f, 0.22f, 0.21f, 1.25f, 31, -0.46f, 0.87f, -138))
                .Key(19, Rest(), Ease.InOutQuad)
                .Hit(5, 9, MoonEdge, 4, HitLevel.Overhead, new Vector2(0.6f, 2.4f), stun: 16, hitstop: 3, shake: 0.05f, radius: 0.11f)
                .Fx(4, 9, FxKind.TrailBladeN).Sword().Air();

            // ===================== THE DANCE (Punch) =====================
            // three steps of it, and the moon is somewhere else in each: over, under, and round
            tap = new MoveDef(TapId, "Moon Tap", 16)
                .Key(2, P(0.01f, 10, 0.58f, -0.69f, -0.34f, 0.81f, 155, -0.19f, 0.92f, -97))
                .Key(4, P(0.01f, -4, 0.54f, -0.82f, -0.06f, 1.24f, 119, -0.65f, 0.96f, -166))
                .Key(5, P(-0.02f, -4, 0.5f, -0.77f, 0.8f, 1.06f, 11, -0.62f, 1.4f, 141, 0.19f), Ease.OutQuad)
                .Key(6, P(-0.02f, -1, 0.52f, -0.78f, 0.69f, 1.02f, -32, -0.17f, 1.44f, 85, 0.21f), Ease.Linear)
                .Key(7, P(-0.04f, -4, 0.53f, -0.82f, 0, 1.2f, 114, -0.68f, 0.95f, -169))
                .Key(10, P(-0.07f, 6, 0.56f, -0.77f, -0.39f, 1.01f, 137, -0.2f, 0.9f, -118))
                .Key(13, P(-0.08f, -5, 0.61f, -0.67f, 0.03f, 1.11f, 97, -0.56f, 0.7f, -131))
                .Key(16, Rest(), Ease.InOutQuad)
                .Hit(5, 6, MoonEdge, 3, HitLevel.High, new Vector2(0.3f, 0f), stun: 24, hitstop: 3, shake: 0.05f, radius: 0.1f)
                .Fx(3, 8, FxKind.TrailBladeN).Sword().Cancel(8);

            // he ducks the answer and is at the foe's hip
            dip = new MoveDef(DipId, "Moon Dip", 17)
                .Key(3, P(0.15f, -51, -0.33f, 0.51f, -0.12f, 1.28f, -122, 0.72f, 0.63f, -45))
                .Key(5, P(0.11f, -46, -0.79f, 0.51f, 0.26f, 1.11f, -62, 0.27f, 0.88f, -73))
                .Key(6, P(0.03f, -50, -0.66f, 0.51f, 0.66f, 0.66f, -27, -0.05f, 0.89f, -134, 0.09f), Ease.OutQuad)
                .Key(7, P(-0.01f, -42, -0.49f, 0.51f, 0.73f, 0.81f, -43, -0.07f, 1.01f, -150, 0.03f), Ease.Linear)
                .Key(8, P(0.05f, -46, -0.82f, 0.51f, 0.31f, 1.04f, -63, 0.23f, 0.84f, -79))
                .Key(11, P(0.04f, -41, 0.13f, 0.38f, -0.02f, 0.68f, -102, 0.6f, 0.92f, -29))
                .Key(14, P(-0.01f, -31, 0.33f, 0, 0.48f, 0.64f, -62, 0.16f, 0.95f, -99))
                .Key(17, Rest(), Ease.InOutQuad)
                .Hit(6, 7, MoonEdge, 3, HitLevel.Mid, new Vector2(0.3f, 0f), stun: 26, hitstop: 3, shake: 0.04f, radius: 0.1f)
                .Invuln(1, 5).Fx(4, 9, FxKind.TrailBladeN).Sword().Cancel(9);

            // au: over both hands with the two crescents on the deck, through whatever is coming, and the moon goes round level as he comes up
            au = new MoveDef(AuId, "Moon Cartwheel", 28)
                .Key(3, P(0.02f, -42, 0.17f, -0.17f, 0.17f, 0.55f, -44, 0.64f, 1.19f, -7))
                .Key(7, P(0.28f, 75, -0.05f, 0.39f, 0.44f, 0.45f, -33, 0.38f, 0.42f, -42).FootF(0.39f, 2, -20f))
                .Key(10, P(0.03f, 75, 0.46f, 0.15f, 0.48f, 0.17f, -37, 0.41f, 0.22f, -38).FootN(0.46f, 1.68f, -20f).FootF(0.15f, 0.27f, -20f))
                .Key(12, P(0.06f, -75, 0.65f, 0.03f, 0.25f, 0.52f, -81, 0.09f, 0.3f, -49).FootN(0.65f, 0.88f, -20f))
                .Key(13, P(-0.08f, -50, 0.72f, -0.01f, 0.47f, 1.08f, -31, 0.18f, 0.2f, -60).FootN(0.72f, 0.37f, -20f), Ease.OutQuad)
                .Key(15, P(-0.17f, -33, 0.82f, -0.03f, 0.49f, 1.05f, -20, -0.04f, 0.19f, -95), Ease.Linear)
                .Key(16, P(-0.23f, -26, 0.89f, -0.13f, 0.45f, 0.88f, -27, -0.07f, 0.35f, -97))
                .Key(20, P(-0.3f, -21, 0.96f, -0.21f, 0.26f, 0.22f, -80, 0.1f, 0.83f, -3))
                .Key(24, P(-0.26f, -18, 0.89f, -0.36f, 0.46f, 0.27f, -63, 0.04f, 0.95f, 4).FootN(0.89f, 0.28f, -20f))
                .Key(28, Rest(), Ease.InOutQuad)
                .Hit(13, 15, MoonEdge, 6, HitLevel.Mid, new Vector2(0.5f, 0f), stun: 28, hitstop: 5, shake: 0.1f, radius: 0.13f)
                .Invuln(2, 10).Fx(3, 9, FxKind.AfterImage).Fx(11, 17, FxKind.TrailBladeN).Fx(4, 4, FxKind.Dust).Sword().Cancel(18);

            flare = new MoveDef(FlareId, "Sun Flare", 32)
                .Key(3, P(0.06f, -1, 0.31f, -0.76f, 0.78f, 1.12f, -25, -0.26f, 1.58f, 104).FootN(0.31f, 0.32f, -20f))
                .Key(6, P(0.11f, -1, 0.53f, -0.77f, 0.3f, 1.33f, -45, -0.25f, 1.67f, 119).FootN(0.53f, 0.29f, -20f))
                .Key(9, P(0.1f, -1, 0.55f, -0.77f, 0.25f, 1.32f, -53, -0.25f, 1.67f, 119).FootN(0.55f, 0.28f, -20f))
                .Key(11, P(0.04f, -3, 0.62f, -0.7f, -0.21f, 1.16f, 169, -0.04f, 1.59f, 96))
                .Key(12, P(-0.03f, -8, 0.54f, -0.55f, -0.13f, 1.28f, 16, 0.52f, 1.21f, 39), Ease.OutQuad)
                .Key(14, P(-0.02f, -10, 0.47f, -0.49f, -0.25f, 1.22f, 35, 0.66f, 0.69f, -65, 0.1f), Ease.Linear)
                .Key(15, P(-0.02f, -11, 0.46f, -0.49f, -0.28f, 1.21f, 43, 0.63f, 0.66f, -68))
                .Key(20, P(-0.03f, -11, 0.44f, -0.5f, -0.42f, 0.93f, 89, 0.54f, 0.6f, -77))
                .Key(27, P(-0.06f, -12, 0.4f, -0.56f, -0.47f, 0.89f, 172, 0.27f, 0.5f, -94))
                .Key(32, Rest(), Ease.InOutQuad)
                .Hit(12, 14, Sun, 9, HitLevel.High, new Vector2(0.4f, 0f), stun: 32, hitstop: 8, shake: 0.16f, radius: 0.12f, postureMul: 1.2f)
                .Gust(12, new Vector2(7f, -2f), 0.15f).Fx(9, 16, FxKind.TrailBlade).Sword().Cancel(24).CancelOnHit(21);

            press = new MoveDef(PressId, "Sun Press", 38)
                .Key(4, P(0.16f, 4, -0.05f, -0.61f, -0.25f, 1.34f, 110, -0.14f, 1.43f, 39).FootF(-0.61f, 0.27f, -20f))
                .Key(7, P(0.12f, 6, -0.42f, 0.17f, -0.4f, 1.42f, 97, -0.34f, 1.53f, -168).FootF(0.17f, 0.29f, -20f))
                .Key(11, P(0.11f, 6, -0.46f, 0.24f, -0.42f, 1.42f, 96, -0.34f, 1.52f, -164).FootF(0.24f, 0.3f, -20f))
                .Key(13, P(-0.01f, -7, -0.69f, 0.79f, -0.12f, 1.18f, 28, -0.18f, 1.22f, -158))
                .Key(14, P(-0.14f, -23, -0.63f, 0.74f, -0.39f, 0.56f, -133, 0.7f, 0.52f, -27, 0.1f), Ease.OutQuad)
                .Key(16, P(-0.11f, -27, -0.41f, 0.6f, -0.5f, 0.69f, -150, 0.64f, 0.52f, -59, 0.02f), Ease.Linear)
                .Key(17, P(-0.11f, -27, -0.39f, 0.59f, -0.5f, 0.69f, -151, 0.61f, 0.52f, -59))
                .Key(24, P(-0.13f, -27, -0.33f, 0.56f, -0.51f, 0.7f, -154, 0.41f, 0.73f, -59))
                .Key(31, P(-0.16f, -28, -0.23f, 0.51f, -0.51f, 0.72f, -159, 0.25f, 0.73f, -63))
                .Key(38, Rest(), Ease.InOutQuad)
                .Hit(14, 16, Sun, 12, HitLevel.Mid, new Vector2(0.9f, 0f), stun: 30, hitstop: 9, shake: 0.2f, heavy: true, radius: 0.13f, postureMul: 1.4f)
                .Vector(StrikeVector.HighOverhead).Gust(14, new Vector2(5f, -8f), 0.16f).Fx(11, 18, FxKind.TrailBlade).Fx(15, 15, FxKind.Dust).Sword().Cancel(28).CancelOnHit(24);

            pin = new MoveDef(PinId, "Fallen Eclipse", 36)
                .Key(4, P(0.08f, 22, 0.42f, -0.57f, -0.3f, 0.93f, -172, -0.52f, 1.47f, 154))
                .Key(7, P(0.16f, 28, 0.37f, -0.59f, -0.45f, 1.22f, -169, -0.56f, 1.49f, 170))
                .Key(11, P(0.16f, 28, 0.37f, -0.59f, -0.46f, 1.24f, -167, -0.57f, 1.46f, 174))
                .Key(13, P(0.07f, 1, 0.33f, -0.54f, -0.22f, 1.32f, 167, -0.38f, 1.29f, 156))
                .Key(14, P(0.09f, -64, 0.4f, -0.46f, 0.59f, 0.35f, -79, 0.62f, 0.76f, -40, 0.3f), Ease.OutQuad)
                .Key(17, P(0.1f, -74, 0.34f, -0.49f, 0.54f, 0.28f, -90, 0.59f, 0.36f, -79, 0.21f), Ease.Linear)
                .Key(18, P(0.1f, -71, 0.32f, -0.49f, 0.65f, 0.33f, -75, 0.7f, 0.41f, -69))
                .Key(24, P(0.09f, -59, 0.31f, -0.5f, 0.8f, 0.49f, -57, 0.81f, 0.59f, -48))
                .Key(30, P(0.14f, -13, 0.43f, -0.43f, 0.66f, 0.85f, -44, 0.09f, 1.2f, 3))
                .Key(36, Rest(), Ease.InOutQuad)
                .Hit(14, 17, Both, 11, HitLevel.Mid, new Vector2(0.3f, 0.6f), stun: 22, hitstop: 9, shake: 0.24f, otg: true, radius: 0.14f)
                .Fx(11, 18, FxKind.TrailBlade).Fx(11, 18, FxKind.TrailBladeN).Fx(15, 15, FxKind.Dust).Sword().Cancel(27).CancelOnHit(24)
                .Step(14, Total);

            // the Special: down on one knee over the two of them, a light blow does not get him out of it, and then he opens them, turned to the light
            corona = new MoveDef(CoronaId, "Corona", 48) { meterCost = CoronaCost }
                .Key(4, P(-0.25f, -30, 0.62f, -0.27f, 0.41f, 0.21f, -72, -0.14f, 0.17f, -112))
                .Key(9, P(-0.29f, -36, 0.63f, -0.25f, -0.23f, 0.21f, -108, -0.03f, 0.14f, -134))
                .Key(14, P(-0.29f, -35, 0.63f, -0.25f, -0.3f, 0.26f, -112, -0.04f, 0.15f, -137))
                .Key(17, P(0.37f, -2, 0.69f, -0.26f, 0.69f, 1.15f, -33, -0.72f, 1.4f, -169).FootN(0.69f, 0.53f, -20f))
                .Key(18, P(0.11f, 5, 0.51f, -0.78f, 0.68f, 1.33f, 1, -0.86f, 1.36f, 180, 0.25f).FootN(0.51f, 0.3f, -20f).FootF(-0.78f, 0.26f, -20f), Ease.OutQuad)
                .Key(21, P(0.17f, 4, 0.57f, -0.95f, 0.67f, 1.74f, 16, -0.82f, 1.7f, 164, 0.2f).FootN(0.57f, 0.51f, -20f).FootF(-0.95f, 0.57f, -20f), Ease.Linear)
                .Key(22, P(0.29f, 5, 0.51f, -0.92f, 0.74f, 1.84f, 20, -0.81f, 1.84f, 157).FootN(0.51f, 0.54f, -20f).FootF(-0.92f, 0.64f, -20f))
                .Key(30, P(0.38f, 7, 0.37f, -0.75f, 0.71f, 1.93f, 23, -0.84f, 1.9f, 159).FootN(0.37f, 0.46f, -20f).FootF(-0.75f, 0.51f, -20f))
                .Key(40, P(-0.13f, -27, 0.67f, -0.1f, 0.84f, 0.92f, 0, -0.41f, 0.49f, -127))
                .Key(48, Rest(), Ease.InOutQuad)
                .Armour(4, 17)
                .Hit(18, 21, Rays, 30, HitLevel.Mid, new Vector2(1.0f, 9.4f), stun: 36, hitstop: 13, shake: 0.5f, launch: true, heavy: true, radius: 0.18f, postureMul: 2f)
                .Gust(18, new Vector2(6f, 9f), 0.22f).Fx(14, 23, FxKind.TrailBlade).Fx(14, 23, FxKind.TrailBladeN).Fx(12, 17, FxKind.AfterImage).Fx(18, 18, FxKind.Dust).Sword().Cancel(36).CancelOnHit(32).JumpCancel(30)
                .Step(18, Total);
            corona.hits[0].bounce = true;

            // ===================== THE MOON OUT OF HIS HAND (NisshokuMoves.Moon.cs) =====================
            // bent back, and it goes off level from his open hand
            orbit = new MoveDef(OrbitId, "Orbiting Crescent", 26)
                .Key(3, P(0.09f, 23, 0.37f, -0.57f, -0.38f, 1.28f, 171, -0.84f, 1.23f, 179))
                .Key(6, P(0.09f, -3, 0.39f, -0.5f, 0.1f, 1.19f, 172, -0.02f, 1.23f, 49))
                .Key(9, P(0.09f, -28, 0.41f, -0.46f, 0.85f, 1.02f, -3, 0.39f, 1.15f, 19))
                .Key(10, P(0.09f, -32, 0.41f, -0.46f, 0.88f, 0.9f, -14, 0.51f, 1.12f, 11))
                .Key(13, P(0.1f, -37, 0.34f, -0.48f, 0.94f, 0.91f, -16, 0.69f, 1.14f, -7))
                .Key(17, P(0.09f, -32, 0.31f, -0.5f, 0.95f, 1.03f, -13, 0.66f, 1.19f, -3))
                .Key(21, P(0.09f, -17, 0.4f, -0.48f, 0.79f, 1.05f, 1, 0.35f, 1.15f, 17))
                .Key(26, Rest(), Ease.InOutQuad)
                .Fx(7, 11, FxKind.TrailBladeN).Sword().Cancel(17)
                .Step(LetsGo, f => f.LetMoonGo());

            // his arms as wide as they go, everything between the two drawn to the middle, and clapped shut. His own two arcs are in it for whoever stands at his chest
            implode = new MoveDef(ImplodeId, "Total Eclipse", 46)
                .Key(4, P(-0.08f, 13, 0.62f, -0.68f, 0.7f, 1.21f, 8, -0.8f, 0.76f, -158))
                .Key(9, P(-0.18f, 33, 0.65f, -0.73f, 0.51f, 1.24f, 5, -0.99f, 1.01f, 141))
                .Key(13, P(-0.36f, 39, 0.66f, -0.71f, 0.45f, 1.01f, 4, -0.67f, 0.88f, 125))
                .Key(16, P(-0.43f, -9, 0.66f, -0.71f, 0.81f, 0.7f, 8, 0.52f, 0.16f, -60))
                .Key(17, P(-0.39f, -37, 0.66f, -0.72f, 0.95f, 0.49f, -9, 0.7f, 0.57f, -9, 0.2f), Ease.OutQuad)
                .Key(19, P(-0.36f, -46, 0.65f, -0.72f, 0.96f, 0.47f, -3, 0.75f, 0.58f, -5, 0.18f), Ease.Linear)
                .Key(20, P(-0.31f, -41, 0.64f, -0.7f, 0.97f, 0.56f, -13, 0.72f, 0.7f, -5))
                .Key(28, P(-0.22f, -33, 0.61f, -0.68f, 0.97f, 0.81f, -2, 0.78f, 0.42f, -44))
                .Key(38, P(-0.01f, 1, 0.61f, -0.69f, 0.71f, 1.31f, 24, -0.53f, 0.59f, -117))
                .Key(46, Rest(), Ease.InOutQuad)
                .Armour(4, 17)
                .Hit(17, 19, Both, 8, HitLevel.Mid, new Vector2(1.2f, 8.2f), stun: 40, hitstop: 12, shake: 0.5f, launch: true, heavy: true, radius: 0.16f, postureMul: 1.2f)
                .Gust(16, new Vector2(-9f, 2f), 0.2f).Fx(17, 17, FxKind.Dust).Sword().Cancel(33).CancelOnHit(29).JumpCancel(28)
                .Step(1, f => f.StopMoon());
            for (int f = DrawsIn; f < Shuts; f++) implode.Step(f, him => him.DrawBetween());
            implode.Step(Shuts, f => f.ShutTheTwo());

            // the back flip of the Moon Retreat with an empty hand, and the moon is in it again when he comes down
            home = new MoveDef(HomeId, "Moon Comes Home", 33)
                .Key(4, P(-0.15f, -40, 0.49f, -0.36f, -0.43f, 1.18f, 21, -0.44f, 1.29f, 150).FootN(0.49f, 0.29f, -20f))
                .Key(7, P(-0.14f, 17, 0.48f, -0.37f, 0.57f, 1.2f, 41, 0.29f, 1.11f, 16))
                .Key(9, P(0.02f, 30, 0.44f, -0.42f, -0.11f, 1.73f, 3, -0.1f, 1.65f, 98))
                .Key(11, P(0.35f, 45, 0.33f, -0.3f, -0.47f, 1.97f, -48, -0.48f, 1.93f, 132).FootN(0.33f, 0.33f, -20f).FootF(-0.3f, 0.43f, -20f))
                .Key(14, P(0.11f, 67, 0.37f, 0.26f, -0.33f, 1.55f, 1, -0.35f, 1.54f, 111).FootN(0.37f, 0.61f, -20f).FootF(0.26f, 0.76f, -20f))
                .Key(18, P(0.26f, 75, -0.08f, -0.39f, -0.11f, 1.31f, -27, -0.24f, 1.23f, 108).FootN(-0.08f, 1.69f, -20f).FootF(-0.39f, 1.67f, -20f))
                .Key(22, P(0.08f, -75, -0.19f, -0.86f, -0.04f, 0.46f, -42, -0.3f, 0.57f, -141).FootN(-0.19f, 0.35f, -20f).FootF(-0.86f, 0.34f, -20f))
                .Key(27, P(0.11f, -44, 0.56f, -0.36f, 0.15f, 0.61f, -95, 0.15f, 0.6f, -72))
                .Key(33, Rest(), Ease.InOutQuad)
                .Invuln(10, 24).Fx(12, 16, FxKind.AfterImage).Fx(10, 10, FxKind.Dust).Sword().Cancel(26)
                .Step(CallsHome, f => f.CallMoon());

            // ===================== THE LEGS (Kick) =====================
            // meia lua de frente: the left leg goes up and over before him
            snap = new MoveDef("nisshoku.snap", "Half Moon Kick", 20)
                .Key(3, P(0.18f, 22, -0.04f, 0.23f, 0.51f, 1.66f, 17, -0.69f, 0.79f, -129).FootN(-0.04f, 0.46f, -20f))
                .Key(5, P(0.17f, 31, 0.56f, 0.14f, 0.53f, 1.45f, 2, -0.22f, 0.73f, -70).FootN(0.58f, 0.83f, 100f))
                .Key(6, P(0.16f, 31, 0.9f, 0.06f, 0.17f, 1.22f, -39, 0.14f, 1.26f, 17, 0.57f).FootN(1.15f, 1.81f, 100f), Ease.OutQuad)
                .Key(7, P(0.18f, 35, 0.72f, -0.04f, -0.32f, 0.81f, -117, 0.17f, 1.45f, 41, 0.54f).FootN(0.84f, 2.04f, 100f), Ease.Linear)
                .Key(8, P(0.17f, 36, 0.13f, -0.1f, -0.55f, 0.69f, -130, 0.06f, 1.25f, 36).FootN(0.15f, 1, 100f))
                .Key(12, P(0.17f, 9, 0.49f, -0.02f, 0.52f, 1.16f, -23, 0.24f, 1.26f, 9).FootN(0.49f, 0.41f, -20f))
                .Key(16, P(0.13f, -11, 0.3f, 0, 0.76f, 1.25f, -7, -0.2f, 0.77f, -88))
                .Key(20, Rest(), Ease.InOutQuad)
                .Hit(6, 7, Left, 3, HitLevel.High, new Vector2(0.5f, 0.2f), stun: 26, hitstop: 3, shake: 0.06f, radius: 0.12f)
                .Fx(5, 9, FxKind.TrailFootN).Cancel(9);
            // the head goes down under the answer, and the right leg comes over it
            turn = new MoveDef("nisshoku.turn", "Falling Hammer Kick", 28)
                .Key(2, P(0.02f, -18, 0.61f, -0.15f, 0.85f, 1.19f, -1, -0.43f, 0.69f, -119))
                .Key(5, P(0.03f, -9, 0.45f, -0.25f, -0.46f, 0.71f, -143, 0.49f, 1.37f, 21).FootN(0.45f, 0.31f, -20f))
                .Key(8, P(0, 68, 0.17f, -0.26f, -0.12f, 0.47f, -98, 0.48f, 0.84f, -27).FootF(-0.26f, 0.59f, -20f))
                .Key(9, P(0.05f, 75, 0.08f, 0.19f, 0.03f, 0.53f, -70, 0.42f, 0.97f, -3).FootF(0.19f, 1.18f, -20f))
                .Key(10, P(0.06f, 75, 0.06f, 0.62f, -0.24f, 0.33f, -99, 0.13f, 1.08f, 26, 0.47f).FootF(0.82f, 1.76f, 100f), Ease.OutQuad)
                .Key(12, P(0.06f, 75, 0.14f, 0.31f, -0.42f, 0.15f, -115, -0.11f, 1.18f, 63).FootF(0.33f, 0.71f, 100f), Ease.Linear)
                .Key(13, P(0.03f, 75, 0.25f, -0.69f, -0.15f, 0.15f, -106, -0.18f, 1.14f, 83))
                .Key(18, P(0.04f, -8, 0.48f, -0.69f, 0.77f, 0.97f, -29, -0.5f, 0.55f, -123))
                .Key(23, P(0.04f, -18, 0.55f, -0.64f, 0.3f, 1.39f, -3, 0.15f, 0.54f, -43))
                .Key(28, Rest(), Ease.InOutQuad)
                .Hit(10, 12, Right, 8, HitLevel.Mid, new Vector2(0.8f, 0.3f), stun: 30, hitstop: 7, shake: 0.16f, radius: 0.14f, postureMul: 1.2f)
                .Invuln(4, 8).Fx(7, 14, FxKind.TrailFootF).Cancel(20).CancelOnHit(17);
            // armada into esquiva: it fells the foe, and he goes down under whatever comes back
            heel = new MoveDef("nisshoku.heel", "Armada", 30)
                .Key(4, P(0.2f, 6, -0.42f, 0.41f, 0.12f, 1.42f, -39, -0.5f, 0.93f, -148))
                .Key(7, P(0.32f, 32, 0.25f, 0.26f, 0.62f, 1.19f, -17, -0.39f, 0.81f, 167).FootN(0.27f, 1.24f, 100f))
                .Key(8, P(0.3f, 36, 0.65f, 0.19f, 0.32f, 1.33f, -9, -0.35f, 1.05f, 69, 0.42f).FootN(0.8f, 2.08f, 100f), Ease.OutQuad)
                .Key(9, P(0.27f, 38, 0.78f, 0.2f, 0.14f, 1.33f, 1, -0.09f, 1.34f, 63, 0.4f).FootN(1.06f, 1.86f, 100f), Ease.Linear)
                .Key(10, P(-0.06f, 49, 0.35f, 0.27f, -0.33f, 0.49f, -117, -0.11f, 1.32f, 127))
                .Key(16, P(-0.14f, 56, 0.04f, 0.4f, 0.04f, 0.21f, -57, -0.58f, 1.22f, -167))
                .Key(24, P(-0.07f, -32, 0.65f, -0.83f, 0.36f, 1.12f, -19, 0.05f, 0.33f, -73))
                .Key(30, Rest(), Ease.InOutQuad)
                .Hit(8, 9, Left, 6, HitLevel.High, new Vector2(2.0f, 1.2f), stun: 18, hitstop: 6, shake: 0.14f, knockdown: true, radius: 0.12f)
                .Invuln(12, 20).Fx(6, 11, FxKind.TrailFootN).Cancel(14);
            shove = new MoveDef("nisshoku.shove", "Shove Kick", 22)
                .Key(4, P(0.23f, 3, 0.22f, 0.35f, 0.45f, 0.96f, -36, -0.33f, 1.32f, -142).FootF(0.35f, 0.53f, -20f))
                .Key(6, P(0.16f, 16, 0.17f, 0.7f, 0.52f, 1.1f, -14, -0.65f, 0.92f, -137).FootF(0.7f, 0.71f, -20f))
                .Key(7, P(0.11f, 26, 0.03f, 1, 0.02f, 1.24f, 72, -0.75f, 0.83f, -147, 0.6f).FootF(1.37f, 1.52f, 100f), Ease.OutQuad)
                .Key(8, P(0.11f, 33, -0.04f, 1.01f, 0.06f, 1.27f, 46, -0.63f, 0.63f, -131, 0.6f).FootF(1.42f, 1.36f, 100f), Ease.Linear)
                .Key(9, P(0.09f, 8, 0.17f, 0.65f, 0.47f, 0.81f, -35, -0.01f, 0.68f, -62).FootF(0.65f, 0.61f, -20f))
                .Key(13, P(0.1f, -13, 0.27f, 0.05f, 0.04f, 0.65f, -88, 0.42f, 1.09f, -12).FootF(0.05f, 0.3f, -20f))
                .Key(18, P(0.06f, -17, 0.38f, -0.28f, 0.3f, 0.66f, -69, 0.3f, 1.01f, -24))
                .Key(22, Rest(), Ease.InOutQuad)
                .Hit(7, 8, Right, 3, HitLevel.Mid, new Vector2(2.4f, 0.4f), stun: 24, hitstop: 4, shake: 0.08f, radius: 0.12f)
                .Fx(5, 10, FxKind.TrailFootF).Cancel(11);
            // chapéu de couro: he sits down behind the leg and it goes along the deck
            sweep = new MoveDef("nisshoku.sweep", "Low Sweep", 24)
                .Key(4, P(-0.01f, -8, -0.2f, 0.25f, -0.41f, 0.66f, -135, 0.49f, 1.09f, -3).FootN(-0.2f, 0.27f, -20f))
                .Key(6, P(-0.17f, 12, -0.33f, 0.66f, -0.06f, 0.34f, -80, 0.37f, 1.06f, 38))
                .Key(7, P(-0.31f, 26, -0.45f, 0.88f, -0.04f, 0.24f, -58, 0.02f, 0.92f, -145, 0.54f).FootF(1.11f, -0.25f, 100f), Ease.OutQuad)
                .Key(8, P(-0.41f, 36, -0.5f, 0.99f, -0.01f, 0.11f, -50, 0.07f, 0.93f, -161, 0.58f).FootF(1.28f, -0.23f, 100f), Ease.Linear)
                .Key(9, P(-0.47f, 29, -0.48f, 1.02f, 0.2f, 0.1f, -42, 0.25f, 0.99f, 46))
                .Key(14, P(-0.5f, 25, -0.48f, 1.02f, 0.05f, -0.08f, -69, 0.3f, 0.95f, 39))
                .Key(19, P(-0.33f, 6, -0.03f, 0.39f, 0.39f, 0.31f, -43, 0.13f, 0.8f, -3))
                .Key(24, Rest(), Ease.InOutQuad)
                .Hit(7, 8, Right, 3, HitLevel.Low, new Vector2(0.4f, 2.6f), stun: 16, hitstop: 4, shake: 0.08f, knockdown: true, otg: true, radius: 0.12f)
                .Fx(5, 10, FxKind.TrailFootF).Fx(7, 7, FxKind.Dust).Cancel(12);
            // twice round over the foe
            airKick = new MoveDef("nisshoku.airKick", "Orbit Kick", 30)
                .Key(2, P(-0.19f, -6, -0.97f, 0.31f, -0.08f, 0.82f, 170, -0.18f, 0.94f, -177).FootN(-1.24f, 0.72f, 100f))
                .Key(4, P(-0.2f, 3, 0.01f, -0.21f, 0.55f, 0.77f, -43, -0.07f, 0.94f, 18).FootN(0.03f, 0.67f, 100f))
                .Key(5, P(-0.2f, 4, 0.79f, -0.39f, 0.24f, 0.92f, -34, 0.09f, 0.95f, 21, 0.21f).FootN(1.23f, 0.84f, 100f), Ease.OutQuad)
                .Key(6, P(-0.2f, 4, 0.97f, -0.41f, 0.14f, 0.92f, -33, 0.18f, 0.98f, 27, 0.4f).FootN(1.41f, 0.84f, 100f), Ease.Linear)
                .Key(7, P(-0.2f, 2, 1, -0.37f, -0.24f, 0.78f, -38, 0.2f, 1.02f, 90, 0.43f).FootN(1.44f, 0.84f, 100f), Ease.Linear)
                .Key(8, P(-0.2f, 0, 0.64f, -0.22f, -0.18f, 0.9f, -49, 0.07f, 0.93f, 167, 0.07f).FootN(1.08f, 0.84f, 100f), Ease.Linear)
                .Key(9, P(-0.2f, -4, -1.01f, 0.21f, -0.18f, 0.78f, 175, -0.18f, 0.98f, 172).FootN(-1.27f, 0.84f, 100f))
                .Key(12, P(-0.2f, 4, 0.57f, -0.34f, 0.48f, 0.79f, -35, 0.03f, 0.91f, 18).FootN(0.59f, 0.67f, 100f))
                .Key(13, P(-0.2f, 4, 0.87f, -0.4f, 0.2f, 0.92f, -33, 0.12f, 0.96f, 22, 0.28f).FootN(1.31f, 0.84f, 100f), Ease.OutQuad)
                .Key(16, P(-0.2f, 2, 0.97f, -0.35f, -0.27f, 0.78f, -39, 0.17f, 1.02f, 115, 0.4f).FootN(1.41f, 0.84f, 100f), Ease.Linear)
                .Key(17, P(-0.2f, 0, 0.68f, -0.24f, -0.17f, 0.9f, -47, 0.08f, 0.94f, 165, 0.11f).FootN(1.12f, 0.84f, 100f))
                .Key(21, P(-0.2f, -4, -0.34f, 0.07f, -0.42f, 0.65f, -169, -0.06f, 0.95f, 175).FootN(-0.32f, 0.67f, 100f))
                .Key(26, P(-0.2f, -4, -0.84f, 0.18f, -0.25f, 0.76f, 176, -0.14f, 0.97f, 174).FootN(-1.1f, 0.84f, 100f))
                .Key(30, Rest(), Ease.InOutQuad)
                .Hit(5, 8, Left, 2, HitLevel.Overhead, new Vector2(0.6f, 1.6f), stun: 14, hitstop: 3, shake: 0.06f, radius: 0.12f)
                .Hit(13, 16, Left, 3, HitLevel.Overhead, new Vector2(2.0f, 1.2f), stun: 18, hitstop: 4, shake: 0.1f, knockdown: true, radius: 0.12f)
                .Fx(3, 17, FxKind.TrailFootN).Air();

            // ===================== THE STEPS =====================
            // one smooth way forward that is over as the blow lands, then as the foot that stands in the drawing carries him
            Way(hook, 3, 12, 22, 33, 42, 45, 55, 65, 65, 68, 71, 71, 72, 79);
            Way(upper, 0, -1, -1, -2, -2, 0, 5, 11, 20, 28, 37, 43, 48, 50, 53, 54, 53, 53, 53, 53, 53, 53, 53, 53, 52, 52, 52, 52, 51, 51, 49, 47, 46);
            Way(eclipse, 1, 2, 5, 9, 13, 18, 23, 28, 34, 39, 44, 49, 53, 57, 60, 61, 62, 62, 62, 62, 62, 62, 62, 62, 62, 62, 62, 62, 62, 62, 62, 62, 62, 62, 59, 44, 44, 44, 46, 45, 43, 43, 40, 38, 37);
            Way(shoulder, 0, 1, 5, 11, 18, 26, 36, 46, 56, 66, 76, 84, 91, 97, 101, 102, 102, 102, 104, 107, 107, 108, 110, 110, 112, 113, 113, 113, 116, 117, 117, 117, 122, 128, 128, 132);
            Way(retreat, 0, 0, 0, 0, 0, 1, -1, 1, 1, -1, -6, -13, -22, -33, -44, -55, -67, -77, -86, -94, -98, -100, -108, -108, -115, -120, -118, -116, -116, -112);
            Way(ankle, 2, 7, 15, 24, 24, 23, 28, 30, 30, 30, 30, 30, 30, 30, 29);
            Way(launch, 1, 4, 8, 14, 20, 28, 31, 33, 33, 34, 34, 34, 38, 41, 42, 42, 42, 42, 42, 42, 42, 42, 42, 42, 42, 42, 42, 42, 42, 42, 42, 25, 15, 3, -1);
            Way(tap, 4, 13, 23, 32, 36, 34, 32, 32, 31, 30, 30, 28, 25, 25, 24);
            Way(flare, 0, 11, 17, 17, 18, 22, 26, 31, 36, 41, 44, 45, 45, 44, 44, 44, 44, 45, 45, 46, 46, 47, 47, 48, 49, 49, 51, 53);
            Way(dip, 2, 7, 13, 19, 24, 26, 25, 26);
            Way(au, 0, 14, 16, 16, 16, 29, 43, 57, 71, 85, 99, 112, 116, 118, 118, 128, 128, 128, 136, 136, 141);
            Way(press, 0, 1, 5, 10, 17, 25, 33, 42, 50, 58, 65, 70, 74, 75, 75, 75, 75, 75, 75, 75, 75, 75, 75, 75, 75, 75, 75, 75, 72, 72, 68, 65);
            Way(pin, 0, 5, 5, 19, 19, 20, 20, 20, 20, 20, 20, 20, 20, 20, 22, 25, 26, 26, 26, 26, 26, 26, 26, 26, 26, 23, 23, 23, 18, 15, 15);
            Way(corona, 0, 0, -11, -11, -11, -12, -13, -13, -13, -13, -13, -13, -13, -13, 4, 21, 38, 55, 55, 55, 55, 55, 55, 55, 55, 55, 55, 55, 55, 55, 55, 55, 55, 55, 55, 55, 59, 65, 65, 65, 74, 78);
            Way(orbit, 0, 1, 5, 10, 15, 19, 20, 20, 21, 21, 22, 25, 28, 28, 31, 31, 31, 29, 27, 22, 22, 19, 15, 8, 3);
            Way(implode, 0, 3, 7, 7, 8, 10, 10, 11, 12, 12, 12, 12, 11, 11, 10, 10, 11, 11, 11, 9, 9, 9, 9, 8, 8, 8, 7, 7, 7, 6, 6, 6, 6, 6, 10, 8, 8, 8, 8, 7, 5, 5, 2, 0, -1);
            Way(home, 0, 0, 0, 0, 1, -1, 1, 1, 1, -1, -4, -10, -17, -25, -35, -45, -55, -65, -74, -82, -90, -95, -99, -100, -108, -115, -120, -120, -117, -112);
            Way(snap, 3, 9, 17, 25, 31, 34, 44, 50, 50, 50, 47, 42, 42, 37, 31);
            Way(turn, 1, 4, 9, 14, 20, 26, 31, 36, 39, 40, 39, 32, 21, 21, 21, 21, 21, 10, 10, 8, 8, 6, 6, 6, 4, 4, 1);
            Way(shove, 2, 6, 11, 17, 22, 26, 28, 36, 14, 14, 10, 6, 4, 4, 2);
            Way(heel, 2, 7, 13, 21, 29, 35, 40, 42, 42, 34, 34, 34, 34, 31, 21, 21, 21, 21, 24, 38, 38, 38, 37, 38, 39, 39, 39, 40, 41);
            Way(sweep, 2, 7, 14, 22, 29, 34, 36);

            // ===================== THE LINKS =====================
            // Every blow that lands leads on. Weapon goes to the other hand; Punch is the dance, moon after moon, until the sun breaks it off; Kick goes round over his hands and comes back to them. With a
            // direction held a link branches to that direction's move. While the moon is out there each goes to what he has without it (WithoutMoon)
            Link(hook, s: upper, p: dip, k: snap);
            Link(upper, s: eclipse, p: dip, k: turn);
            Link(eclipse, s: shoulder, p: pin, k: heel);
            Link(shoulder, s: hook, p: au, k: turn);
            Link(retreat, s: shoulder, p: press, k: shove);
            Link(ankle, s: launch, p: au, k: sweep);       // the moon low, the sun high
            Link(launch, s: eclipse, p: tap, k: turn);
            Link(tap, s: upper, p: dip, k: snap);
            Link(dip, s: launch, p: au, k: sweep);
            Link(au, s: shoulder, p: flare, k: turn);
            Link(flare, s: eclipse, p: press, k: turn);
            Link(press, s: hook, p: tap, k: turn);
            Link(pin, s: hook, p: dip, k: snap);
            Link(corona, s: eclipse, p: tap, k: turn);
            Link(orbit, s: shoulder, p: flare, k: snap);
            Link(implode, s: shoulder, p: tap, k: turn);
            Link(home, s: shoulder, p: press, k: shove);
            Link(snap, s: upper, p: au, k: turn);
            Link(turn, s: eclipse, p: dip, k: heel);
            Link(heel, s: shoulder, p: au, k: sweep);
            Link(shove, s: shoulder, p: press, k: turn);
            Link(sweep, s: launch, p: pin, k: turn);

            // Kage's own kicks lead on as they do with the family, but into this weapon's step and not into Tsubame's
            if (family.arts?.turningKick is { } spin)
            {
                turningKick = Legs(spin, spin.id, spin.display);
                turningKick.chain[Btn.S] = shoulder;
                turningKick.chain[Btn.P] = press;
            }
        }

        // =====================================================================================
        /// <summary>Both crescents, on the first frame of their blow: with two charges a Total Eclipse.</summary>
        static void Total(Fighter f) => f.TotalEclipse();

        static void Link(MoveDef from, MoveDef s, MoveDef p, MoveDef k)
        {
            from.chain[Btn.S] = s;
            from.chain[Btn.P] = p;
            if (k != null) from.chain[Btn.K] = k;
        }

        /// <summary>Carries him: how far he is at the end of each frame from the first on, in centimetres ahead of where he began.</summary>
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
            if (self != null && self.MoonAway && !air && (b == Btn.X || b == Btn.S && dy == 0))
            {
                // the moon wheels out there: Weapon and Special shut the two, Back + Weapon calls it, and forward there is still the sun
                if (b == Btn.X || fwd == 0 && !self.IsForwardDash) return implode;
                return fwd < 0 ? home : shoulder;
            }
            if (Taught(b, fwd, dy, air, self) is { } taught) return taught;
            if (air)
                return b switch { Btn.P => swat, Btn.K => airKick, Btn.S => dive, _ => null };
            var foe = self != null ? self.opponent : null;
            float near = foe != null ? Mathf.Abs(foe.transform.position.x - self.transform.position.x) : 99f;
            switch (b)
            {
                case Btn.P:
                    if (dy < 0) return foe != null && foe.state == FState.Down && near < 1.3f ? pin : dip;
                    if (fwd > 0) return near < 0.85f && foe.CanBeThrown ? throwGrab : press;
                    return tap;
                case Btn.K:
                    if (dy < 0) return sweep;
                    if (fwd > 0) return shove;
                    return fwd < 0 ? heel : snap;
                case Btn.S:
                    if (dy < 0) return ankle;
                    if (dy > 0) return launch;
                    if (fwd < 0) return retreat;
                    return fwd > 0 || (self != null && self.IsForwardDash) ? shoulder : hook;
                case Btn.X:
                    return corona;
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
                    hook, upper, eclipse, shoulder, retreat, ankle, launch, dive, tap, flare, dip, au, press, pin, swat, corona, orbit, implode, home, snap, turn, shove, heel, sweep, airKick,
                    throwGrab, throwWhiff, roll, backflip, getUp, getUpFront,
                }) yield return m;
                if (_family.arts != null)
                    foreach (var m in _family.arts.All) yield return m == _family.arts.turningKick ? turningKick : m;
            }
        }
    }
}
