using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Nisshoku, the eclipse crescents (docs/weapon-moves/nisshoku.md): a crescent round each fist, the silver moon in the lead hand and the golden sun in the rear one. Every blow runs
    /// along an arc, and one hand answers the other.
    /// <list type="bullet">
    /// <item><b>The moon</b> (<see cref="Moon"/>): a blow of it that lands stores the charge. There is never more than one.</item>
    /// <item><b>The sun</b> (<see cref="NisshokuStyle"/>): the next blow of it that lands spends the charge, and the foe is thrown up and bounces off the deck when it comes down.</item>
    /// <item><b>Keeping it</b>: Back + Weapon is the moon again (<see cref="retreat"/>), out of the string too, because a held direction branches a link. It carries him out of reach
    /// with the charge in hand.</item>
    /// <item><b>Both at once</b> (<see cref="eclipse"/>, <see cref="dive"/>, <see cref="pin"/>) neither store nor spend.</item>
    /// </list>
    /// The fighter keeps the count and clears it (Fighter.Style.Hooks.cs). This set shows it: <see cref="NisshokuCharge"/>.
    /// <para>
    /// The poses and the steps are taken from the drawings (Tools/kage_combat/characters/kage_nisshoku.py), where the frames and windows stand once more: change both. <c>BladeN</c> is
    /// always the moon and <c>Blade</c> always the sun, whichever way he faces: one short line each, from the bar out through the arc. The plain kicks are the twin family's legs with
    /// links and steps of this weapon.
    /// </para>
    /// </summary>
    public sealed class NisshokuMoves : StyledMoves
    {
        public const string HookId = "nisshoku.hook", UpperId = "nisshoku.upper", ShoulderId = "nisshoku.shoulder", RetreatId = "nisshoku.retreat", AnkleId = "nisshoku.ankle",
            LaunchId = "nisshoku.launch", TapId = "nisshoku.tap", FlareId = "nisshoku.flare", DipId = "nisshoku.dip", PressId = "nisshoku.press", SwatId = "nisshoku.swat";

        /// <summary>The moves of the moon alone: they store the charge.</summary>
        public static readonly string[] Moon = { HookId, RetreatId, AnkleId, TapId, DipId, SwatId };

        /// <summary>From the knuckles' side of the bar to the arc, metres. A line starts 0.08 m from the middle of the fist, so the arc is 0.29 m from it and 0.25 m past the knuckles.</summary>
        public const float BladeLength = 0.21f;

        // the string, the Weapon button with a direction and in the air, the small arcs (Punch) and the legs (Kick)
        public readonly MoveDef hook, upper, eclipse;
        public readonly MoveDef shoulder, retreat, ankle, launch, dive;
        public readonly MoveDef tap, flare, dip, press, pin, swat;
        public readonly MoveDef snap, turn, shove, heel, sweep, airKick, turningKick;

        readonly TwinMoves _family;

        static readonly HitPoint[] Sun = { HitPoint.Blade }, MoonEdge = { HitPoint.BladeN }, Both = { HitPoint.Blade, HitPoint.BladeN };
        static readonly HitPoint[] NearFoot = { HitPoint.FootN, HitPoint.ShinN };

        /// <summary>The height of the hips and the lean, the two feet, then the moon's hand with the angle of its line and the sun's with its own. ahead: how far the hips go out over the feet.</summary>
        static Pose P(float hip, float lean, float front, float back, float nx, float ny, float bladeN, float fx, float fy, float blade, float ahead = 0f) =>
            new Pose().Dual().Hip(ahead, hip, lean * 0.3f).Chest(lean * 0.7f).Head(lean * -0.8f).Feet(front, back).HandN(nx, ny).BladeN(bladeN).HandF(fx, fy).Blade(blade);

        /// <summary>The stance: upright and open, the moon out before his chest and the sun by his rear ribs.</summary>
        static Pose Rest() => P(-0.08f, -7, 0.55f, -0.54f, 0.77f, 1.24f, 11, -0.06f, 1.13f, -4);

        public NisshokuMoves(TwinMoves family) : base(family)
        {
            _family = family;

            // ===================== THE STRING (Weapon) =====================
            // 1: the moon round from behind his shoulder. 8 / 3 / 12
            hook = new MoveDef(HookId, "Moon Hook", 23)
                .Key(3, P(-0.25f, 3, 0.68f, -0.42f, -0.32f, 1.11f, 161, -0.01f, 0.93f, 31))
                .Key(6, P(-0.28f, 5, 0.68f, -0.42f, -0.27f, 1.21f, 168, 0.06f, 0.87f, 52))
                .Key(8, P(-0.29f, -15, 0.41f, -0.68f, 0.66f, 1.07f, 22, 0, 0.89f, -42, 0.18f), Ease.OutQuad)
                .Key(10, P(-0.39f, -27, 0.39f, -0.7f, 0.94f, 0.55f, -68, 0.11f, 0.76f, -54, 0.34f), Ease.Linear)
                .Key(11, P(-0.32f, -24, 0.45f, -0.64f, 0.91f, 0.64f, -42, 0.03f, 0.89f, -28))
                .Key(16, P(-0.15f, -8, 0.55f, -0.55f, 0.77f, 1.16f, 6, -0.03f, 1.02f, -4))
                .Key(23, Rest(), Ease.InOutQuad)
                .Hit(8, 10, MoonEdge, 5, HitLevel.High, new Vector2(0.3f, 0f), stun: 18, hitstop: 4, shake: 0.06f, radius: 0.08f)
                .Vector(StrikeVector.Mid).Fx(6, 12, FxKind.TrailBladeN).Sword().Cancel(11);

            // 2: the sun from under his bent knee to over his head
            upper = new MoveDef(UpperId, "Sun Uppercut", 29)
                .Key(4, P(-0.38f, -13, 0.64f, -0.46f, 0.83f, 1.03f, 23, -0.59f, 0.5f, -134))
                .Key(7, P(-0.34f, -10, 0.56f, -0.54f, 0.81f, 1.05f, 13, 0.03f, 0.19f, -74))
                .Key(9, P(-0.42f, 5, 0.37f, -0.72f, 0.34f, 0.92f, -2, 0.38f, 0.74f, 17), Ease.OutQuad)
                .Key(11, P(-0.42f, 11, 0.33f, -0.76f, 0.14f, 0.79f, -32, 0.36f, 1.06f, 74), Ease.Linear)
                .Key(12, P(-0.37f, 12, 0.35f, -0.75f, 0.12f, 0.81f, -35, 0.32f, 1.18f, 89), Ease.Linear)
                .Key(13, P(-0.29f, 14, 0.39f, -0.7f, 0.05f, 0.84f, -47, 0.18f, 1.44f, 128))
                .Key(18, P(-0.22f, 10, 0.45f, -0.64f, 0.23f, 0.97f, -26, 0.31f, 1.25f, 81))
                .Key(23, P(-0.1f, 0, 0.55f, -0.55f, 0.71f, 1.24f, 7, -0.04f, 1.05f, 4))
                .Key(29, Rest(), Ease.InOutQuad)
                .Hit(9, 12, Sun, 6, HitLevel.Mid, new Vector2(0.4f, 0f), stun: 22, hitstop: 5, shake: 0.09f, radius: 0.09f)
                .Vector(StrikeVector.Upward).Fx(7, 14, FxKind.TrailBlade).Sword().Cancel(14);

            // 3: once round, and both close on him one over the other. One blow, whichever crescent meets him
            eclipse = new MoveDef("nisshoku.eclipse", "Crossing Eclipse", 40)
                .Key(3, P(-0.03f, 3, -0.23f, -0.78f, 0.76f, 1.03f, -23, -0.7f, 0.89f, -152))
                .Key(6, P(-0.04f, 7, -0.38f, -0.23f, 0.51f, 0.91f, -56, -0.45f, 1.22f, -178))
                .Key(8, P(-0.02f, 9, -0.42f, 0.58f, 0.22f, 0.72f, -73, -0.43f, 1.36f, 164))
                .Key(11, P(-0.07f, 4, -0.44f, 0.52f, -0.01f, 0.55f, -90, 0.25f, 1.56f, 105))
                .Key(13, P(-0.15f, -8, -0.37f, 0.54f, 0.53f, 1.22f, 3, 0.54f, 1.07f, 10, 0.04f), Ease.OutQuad)
                .Key(15, P(-0.14f, -19, -0.39f, 0.52f, 0.57f, 1.25f, 27, 0.53f, 0.98f, -30, 0.02f), Ease.Linear)
                .Key(17, P(-0.12f, -24, -0.34f, 0.52f, 0.61f, 1.28f, 49, 0.43f, 0.93f, -61, 0.06f), Ease.Linear)
                .Key(18, P(-0.08f, -10, -0.21f, 0.48f, 0.86f, 1.37f, 39, 0.26f, 0.95f, -66))
                .Key(23, P(0.03f, -1, -0.12f, -0.04f, 0.8f, 1.44f, 23, 0.05f, 1.03f, -38))
                .Key(30, P(0.07f, -3, 0.1f, -0.53f, 0.77f, 1.4f, 9, -0.08f, 1.26f, -4))
                .Key(40, Rest(), Ease.InOutQuad)
                .Hit(13, 17, Both, 10, HitLevel.Mid, new Vector2(2.6f, 1.0f), stun: 24, hitstop: 7, shake: 0.18f, knockdown: true, heavy: true, radius: 0.1f, postureMul: 1.2f)
                .Fx(5, 12, FxKind.AfterImage).Fx(11, 19, FxKind.TrailBlade).Fx(11, 19, FxKind.TrailBladeN).Fx(13, 13, FxKind.Dust).Sword();

            // ===================== WEAPON AND A DIRECTION =====================
            // forward: a long step in under the wheel of the sun, and back over the foot that never moved
            shoulder = new MoveDef(ShoulderId, "Sun Shoulder Cut", 42)
                .Key(4, P(-0.05f, -6, 0.37f, -0.71f, 0.85f, 1.3f, 7, -0.75f, 1.03f, -160))
                .Key(7, P(0.01f, 3, 0.05f, -0.35f, 0.8f, 1.39f, 8, -0.81f, 1.49f, 156))
                .Key(11, P(0, 7, -0.21f, 0.55f, 0.72f, 1.26f, -3, -0.24f, 1.72f, 143))
                .Key(14, P(-0.08f, -6, -0.58f, 0.73f, 0.22f, 0.99f, -52, 0.53f, 1.19f, 16), Ease.OutQuad)
                .Key(16, P(-0.13f, -11, -0.66f, 0.62f, 0.1f, 0.86f, -71, 0.72f, 0.66f, -68, 0.07f), Ease.Linear)
                .Key(17, P(-0.12f, -13, -0.67f, 0.6f, 0.11f, 0.89f, -68, 0.7f, 0.63f, -73, 0.07f), Ease.Linear)
                .Key(18, P(-0.08f, -12, -0.69f, 0.58f, 0.11f, 0.97f, -61, 0.65f, 0.62f, -80))
                .Key(24, P(-0.03f, -3, -0.46f, 0.74f, 0.31f, 1.21f, -7, 0.26f, 0.91f, -43))
                .Key(30, P(0.02f, -4, -0.04f, -0.01f, 0.75f, 1.31f, 5, -0.03f, 1.11f, -14))
                .Key(36, P(-0.07f, -9, 0.57f, -0.62f, 0.78f, 1.19f, 7, -0.05f, 1.15f, -2))
                .Key(42, Rest(), Ease.InOutQuad)
                .Hit(14, 17, Sun, 8, HitLevel.High, new Vector2(1.2f, 0f), stun: 22, hitstop: 6, shake: 0.13f, heavy: true, radius: 0.1f, postureMul: 1.15f)
                .Fx(10, 19, FxKind.TrailBlade).Fx(12, 12, FxKind.Dust).Sword().Cancel(20);

            // back: the moon opens across whoever is there, and he is gone behind it. It keeps a charge he holds
            retreat = new MoveDef(RetreatId, "Moon Retreat", 40)
                .Key(3, P(-0.01f, -13, 0.49f, -0.57f, 0.15f, 1.21f, -176, 0, 1.23f, 32))
                .Key(6, P(-0.01f, -13, 0.5f, -0.56f, 0.05f, 1.15f, -127, 0.01f, 1.22f, 42))
                .Key(9, P(-0.01f, -14, 0.5f, -0.56f, 0.53f, 1.35f, 36, 0, 1.13f, -28, 0.06f), Ease.OutQuad)
                .Key(11, P(-0.02f, -12, 0.5f, -0.55f, 0.76f, 1.28f, -48, -0.02f, 1.08f, -59, 0.11f), Ease.Linear)
                .Key(12, P(-0.03f, -13, 0.52f, -0.55f, 0.66f, 1.27f, -55, -0.01f, 1.06f, -59, 0.13f), Ease.Linear)
                .Key(13, P(-0.06f, -15, 0.59f, -0.48f, 0.77f, 1.15f, -49, -0.03f, 1.01f, -59))
                .Key(18, P(0.05f, -18, 0.55f, 0.13f, 0.79f, 1.38f, -23, -0.01f, 1.11f, -39))
                .Key(24, P(0.08f, -18, -0.2f, -0.28f, 0.75f, 1.53f, 11, 0.02f, 1.23f, -13))
                .Key(31, P(-0.05f, -30, 0.33f, -0.77f, 0.59f, 1.23f, 15, 0.1f, 1.17f, -1))
                .Key(40, Rest(), Ease.InOutQuad)
                .Hit(9, 12, MoonEdge, 5, HitLevel.High, new Vector2(1.6f, 0f), stun: 20, hitstop: 4, shake: 0.07f, radius: 0.09f)
                .Invuln(14, 24).Fx(7, 14, FxKind.TrailBladeN).Fx(14, 24, FxKind.AfterImage).Fx(15, 15, FxKind.Dust).Sword();

            // down: sunk on the back knee, and the moon goes round flat over the deck
            ankle = new MoveDef(AnkleId, "Moon Ankle Cut", 29)
                .Key(4, P(-0.26f, -17, 0.62f, -0.48f, -0.03f, 0.33f, -66, 0.12f, 0.92f, -13))
                .Key(7, P(-0.37f, -20, 0.6f, -0.49f, 0.04f, 0.22f, -60, -0.1f, 0.59f, -75))
                .Key(9, P(-0.42f, -6, 0.53f, -0.56f, 0.58f, 0.37f, -26, -0.73f, 0.86f, -177, 0.19f), Ease.OutQuad)
                .Key(11, P(-0.49f, 8, 0.51f, -0.58f, 0.68f, 0.53f, -48, -0.71f, 0.93f, 174, 0.24f), Ease.Linear)
                .Key(12, P(-0.49f, 11, 0.51f, -0.58f, 0.67f, 0.55f, -50, -0.73f, 0.92f, 175, 0.25f), Ease.Linear)
                .Key(13, P(-0.49f, 14, 0.51f, -0.58f, 0.67f, 0.57f, -34, -0.52f, 0.9f, 176))
                .Key(18, P(-0.33f, 2, 0.53f, -0.57f, 0.74f, 0.85f, -15, -0.34f, 0.47f, -81))
                .Key(23, P(-0.09f, -11, 0.55f, -0.54f, 0.79f, 1.17f, 6, -0.01f, 1.13f, -8))
                .Key(29, Rest(), Ease.InOutQuad)
                .Hit(9, 12, MoonEdge, 5, HitLevel.Low, new Vector2(0.4f, 0f), stun: 20, hitstop: 4, shake: 0.08f, otg: true, radius: 0.1f)
                .Vector(StrikeVector.Low).Fx(7, 14, FxKind.TrailBladeN).Sword().Cancel(14);

            // up: out of a coil, the sun over his head and the moon behind him. It throws up by itself; a charge throws higher and makes the bounce sure
            launch = new MoveDef(LaunchId, "Sun Launcher", 36)
                .Key(4, P(-0.06f, -19, 0.38f, -0.67f, 0.5f, 1.35f, 36, 0.13f, 0.79f, -70))
                .Key(7, P(-0.01f, -23, 0.2f, 0.26f, 0.33f, 1.41f, 62, 0.35f, 0.53f, -87))
                .Key(10, P(0.04f, 6, 0, 0.34f, -0.45f, 0.66f, -126, 0.44f, 1.2f, -15), Ease.OutQuad)
                .Key(12, P(0.05f, 8, -0.01f, 0.34f, -0.58f, 0.79f, -150, 0.42f, 1.46f, 41), Ease.Linear)
                .Key(14, P(0.06f, 8, -0.01f, 0.36f, -0.61f, 0.89f, -167, 0.32f, 1.67f, 85), Ease.Linear)
                .Key(15, P(0.07f, 5, 0.01f, 0.35f, -0.59f, 0.97f, -178, 0.13f, 1.85f, 128))
                .Key(20, P(0.08f, -1, 0.15f, -0.03f, -0.16f, 0.78f, -128, 0.18f, 1.84f, 109))
                .Key(26, P(-0.06f, -7, 0.49f, -0.77f, 0.77f, 1.09f, -7, 0.07f, 1.12f, 22))
                .Key(31, P(-0.05f, -8, 0.57f, -0.69f, 0.78f, 1.27f, 11, -0.05f, 1.18f, -2))
                .Key(36, Rest(), Ease.InOutQuad)
                .Hit(10, 14, Sun, 7, HitLevel.Mid, new Vector2(0.6f, 6.2f), stun: 26, hitstop: 6, shake: 0.15f, launch: true, heavy: true, radius: 0.1f)
                .Vector(StrikeVector.Upward).Fx(8, 17, FxKind.TrailBlade).Fx(10, 10, FxKind.Dust).Sword().JumpCancel(17);

            // ===================== IN THE AIR =====================
            // over the top of his jump, and down behind both
            dive = new MoveDef("nisshoku.dive", "Overlapping Dive", 37)
                .Key(3, P(0.22f, 2, -0.08f, -0.52f, 0.69f, 1.58f, 24, -0.44f, 1.61f, 173).FootF(-0.52f, 1.24f, -20f))
                .Key(5, P(0.2f, 4, -0.35f, 0.19f, 0.08f, 1.85f, 88, -0.21f, 1.94f, 153).FootF(0.19f, 1.11f, -20f))
                .Key(8, P(0.09f, 3, -0.61f, 0.72f, -0.21f, 1.69f, 151, -0.01f, 1.86f, 155).FootF(0.72f, 0.65f, -20f))
                .Key(10, P(0.02f, -14, -0.16f, -0.6f, 0.4f, 1.2f, -42, 0.85f, 1, -13, 0.04f).FootF(-0.6f, 0.25f, -20f), Ease.OutQuad)
                .Key(15, P(-0.05f, -19, -0.1f, -0.73f, 0.42f, 1.08f, -60, 0.82f, 0.76f, -35, 0.09f).FootF(-0.73f, 0.26f, -20f), Ease.Linear)
                .Key(20, P(-0.11f, -25, 0.01f, -0.84f, 0.47f, 0.97f, -77, 0.72f, 0.54f, -56, 0.11f).FootF(-0.84f, 0.31f, -20f), Ease.Linear)
                .Key(25, P(-0.12f, -28, 0.09f, -0.87f, 0.61f, 0.83f, -85, 0.65f, 0.48f, -62, 0.06f).FootF(-0.87f, 0.32f, -20f), Ease.Linear)
                .Key(26, P(-0.13f, -29, 0.12f, -0.89f, 0.65f, 0.78f, -79, 0.63f, 0.48f, -64).FootF(-0.89f, 0.32f, -20f))
                .Key(37, Rest(), Ease.InOutQuad)
                .Move(2, 6, 1.0f).Move(7, 7, 2.2f, -9f, true)
                .Hit(10, 25, Both, 8, HitLevel.Overhead, new Vector2(1.0f, -3.2f), stun: 22, hitstop: 7, shake: 0.18f, knockdown: true, heavy: true, radius: 0.11f)
                .Vector(StrikeVector.HighOverhead).Fx(3, 9, FxKind.AfterImage).Fx(8, 25, FxKind.TrailBlade).Fx(8, 25, FxKind.TrailBladeN).Sword().Air();

            swat = new MoveDef(SwatId, "Moon Swat", 18)
                .Key(3, P(0.06f, 9, 0.09f, 0.26f, 0.07f, 1.59f, 179, -0.15f, 1.27f, -5).FootF(0.26f, 0.32f, -20f))
                .Key(6, P(0.06f, -8, -0.04f, 0.3f, 0.37f, 1.46f, 33, 0.09f, 1.16f, -33).FootF(0.3f, 0.38f, -20f), Ease.OutQuad)
                .Key(8, P(0.05f, -9, -0.04f, 0.32f, 0.61f, 1.16f, -51, 0.07f, 1.13f, -44, 0.04f).FootF(0.32f, 0.37f, -20f), Ease.Linear)
                .Key(9, P(0.07f, -10, -0.01f, 0.33f, 0.61f, 1.14f, -56, 0.07f, 1.14f, -45, 0.04f).FootF(0.33f, 0.38f, -20f), Ease.Linear)
                .Key(13, P(0.13f, -23, 0.14f, 0.27f, 0.48f, 1.36f, -36, 0.22f, 1.13f, -22))
                .Key(18, Rest(), Ease.InOutQuad)
                .Hit(6, 9, MoonEdge, 4, HitLevel.Overhead, new Vector2(0.8f, 2.2f), stun: 16, hitstop: 3, shake: 0.05f, radius: 0.1f)
                .Fx(5, 10, FxKind.TrailBladeN).Sword().Air();

            // ===================== THE SMALL ARCS (Punch) =====================
            tap = new MoveDef(TapId, "Moon Tap", 18)
                .Key(3, P(-0.15f, 0, 0.62f, -0.48f, 0.13f, 1.14f, 176, -0.1f, 1.08f, 5))
                .Key(6, P(-0.21f, 0, 0.43f, -0.66f, 0.49f, 1.18f, 26, -0.05f, 1, -13, 0.11f), Ease.OutQuad)
                .Key(8, P(-0.23f, 4, 0.41f, -0.68f, 0.7f, 1.13f, -32, -0.07f, 0.97f, -16, 0.15f), Ease.Linear)
                .Key(9, P(-0.22f, 6, 0.41f, -0.68f, 0.7f, 1.1f, -21, -0.1f, 0.94f, -13))
                .Key(13, P(-0.14f, 3, 0.49f, -0.6f, 0.7f, 1.25f, 2, -0.09f, 1.06f, -2))
                .Key(18, Rest(), Ease.InOutQuad)
                .Hit(6, 8, MoonEdge, 3, HitLevel.High, new Vector2(0.4f, 0f), stun: 13, hitstop: 3, shake: 0.04f, radius: 0.07f)
                .Fx(5, 9, FxKind.TrailBladeN).Sword().Cancel(9);

            flare = new MoveDef(FlareId, "Sun Flare", 23)
                .Key(3, P(-0.21f, 5, 0.66f, -0.44f, 0.76f, 1.26f, 18, -0.83f, 0.84f, -145))
                .Key(6, P(-0.21f, 6, 0.66f, -0.44f, 0.78f, 1.24f, 16, -0.85f, 1.29f, -174))
                .Key(8, P(-0.22f, 1, 0.41f, -0.68f, 0.22f, 1.04f, -7, 0.5f, 1.14f, 33), Ease.OutQuad)
                .Key(10, P(-0.29f, 2, 0.37f, -0.72f, 0.15f, 0.9f, -28, 0.65f, 0.88f, -49, 0.02f), Ease.Linear)
                .Key(11, P(-0.26f, 3, 0.39f, -0.7f, 0.18f, 0.94f, -22, 0.53f, 0.89f, -50), Ease.Linear)
                .Key(12, P(-0.18f, -1, 0.45f, -0.64f, 0.33f, 1.09f, -7, 0.38f, 0.88f, -53))
                .Key(17, P(-0.1f, -1, 0.54f, -0.55f, 0.69f, 1.23f, 10, -0.03f, 1.06f, -8))
                .Key(23, Rest(), Ease.InOutQuad)
                .Hit(8, 11, Sun, 4, HitLevel.High, new Vector2(0.7f, 0f), stun: 16, hitstop: 4, shake: 0.06f, radius: 0.08f)
                .Fx(6, 12, FxKind.TrailBlade).Sword().Cancel(12);

            dip = new MoveDef(DipId, "Moon Dip", 18)
                .Key(3, P(-0.29f, -12, 0.59f, -0.5f, 0.19f, 0.7f, -82, 0.07f, 0.88f, 1))
                .Key(6, P(-0.42f, -16, 0.45f, -0.64f, 0.85f, 0.66f, -6, 0.03f, 0.82f, -14, 0.16f), Ease.OutQuad)
                .Key(8, P(-0.44f, -17, 0.43f, -0.66f, 0.75f, 0.72f, 38, 0.02f, 0.78f, -17, 0.14f), Ease.Linear)
                .Key(9, P(-0.42f, -16, 0.43f, -0.66f, 0.87f, 0.71f, 23, -0.02f, 0.78f, -14))
                .Key(13, P(-0.24f, -8, 0.49f, -0.6f, 0.77f, 1.06f, 21, -0.02f, 0.94f, -2))
                .Key(18, Rest(), Ease.InOutQuad)
                .Hit(6, 8, MoonEdge, 3, HitLevel.Mid, new Vector2(0.4f, 0f), stun: 13, hitstop: 3, shake: 0.03f, radius: 0.07f)
                .Fx(5, 9, FxKind.TrailBladeN).Sword().Cancel(9);

            press = new MoveDef(PressId, "Sun Press", 26)
                .Key(4, P(-0.2f, 2, 0.64f, -0.46f, 0.79f, 1.22f, 13, -0.15f, 0.94f, 1))
                .Key(7, P(-0.13f, 4, 0.55f, -0.55f, 0.73f, 1.17f, 2, -0.01f, 0.9f, 21))
                .Key(9, P(-0.4f, -1, 0.33f, -0.76f, 0.22f, 0.86f, -21, 0.45f, 0.78f, 12), Ease.OutQuad)
                .Key(11, P(-0.52f, 5, 0.29f, -0.8f, 0.13f, 0.66f, -46, 0.44f, 0.69f, -11), Ease.Linear)
                .Key(12, P(-0.51f, 7, 0.3f, -0.8f, 0.12f, 0.67f, -43, 0.43f, 0.69f, -13), Ease.Linear)
                .Key(13, P(-0.47f, 11, 0.31f, -0.78f, 0.12f, 0.72f, -37, 0.41f, 0.7f, -20))
                .Key(19, P(-0.17f, 14, 0.5f, -0.6f, 0.56f, 1.16f, 5, -0.02f, 0.84f, -4))
                .Key(26, Rest(), Ease.InOutQuad)
                .Hit(9, 12, Sun, 5, HitLevel.Mid, new Vector2(1.2f, 0f), stun: 16, hitstop: 4, shake: 0.07f, radius: 0.08f)
                .Vector(StrikeVector.Thrust).Fx(8, 13, FxKind.TrailBlade).Sword().Cancel(14);

            pin = new MoveDef("nisshoku.pin", "Fallen Eclipse", 26)
                .Key(4, P(-0.23f, -5, 0.59f, -0.5f, 0.34f, 1.35f, 82, -0.76f, 1.31f, 156))
                .Key(7, P(-0.27f, 8, 0.62f, -0.48f, -0.02f, 1.45f, 121, -0.67f, 1.52f, 154))
                .Key(10, P(-0.34f, -25, 0.45f, -0.64f, 0.78f, 0.41f, -52, 0.42f, 0.61f, -30, 0.33f), Ease.OutQuad)
                .Key(12, P(-0.37f, -40, 0.44f, -0.66f, 0.8f, 0.29f, -56, 0.48f, 0.56f, -39, 0.37f), Ease.Linear)
                .Key(14, P(-0.37f, -52, 0.43f, -0.66f, 0.88f, 0.25f, -55, 0.59f, 0.51f, -42, 0.37f), Ease.Linear)
                .Key(15, P(-0.4f, -55, 0.43f, -0.66f, 0.95f, 0.25f, -46, 0.57f, 0.42f, -42))
                .Key(20, P(-0.17f, -27, 0.52f, -0.58f, 0.9f, 0.92f, -7, 0.13f, 0.86f, -19))
                .Key(26, Rest(), Ease.InOutQuad)
                .Hit(10, 14, Both, 5, HitLevel.Mid, new Vector2(0.3f, 0.6f), stun: 16, hitstop: 5, shake: 0.12f, otg: true, radius: 0.11f)
                .Fx(8, 15, FxKind.TrailBlade).Fx(8, 15, FxKind.TrailBladeN).Fx(11, 11, FxKind.Dust).Sword();

            // ===================== THE LEGS (Kick) =====================
            snap = new MoveDef("nisshoku.snap", "Snap Kick", 19)
                .Key(3, P(0.22f, 49, 0.8f, -0.14f, 0.21f, 1.49f, 7, -0.24f, 1.2f, -3, 0.33f).FootN(1.17f, 1.65f, 100f))
                .Key(6, P(0.22f, 65, 0.84f, -0.18f, 0.15f, 1.45f, 8, -0.39f, 0.91f, -14, 0.6f).FootN(0.99f, 2.15f, 100f), Ease.OutQuad)
                .Key(8, P(0.21f, 73, 0.79f, -0.26f, 0.13f, 1.41f, 7, -0.38f, 0.86f, -7, 0.6f).FootN(0.91f, 2.09f, 100f), Ease.Linear)
                .Key(10, P(0.19f, 70, 0.74f, -0.27f, 0.15f, 1.42f, 7, -0.25f, 1.06f, -4, 0.33f).FootN(1.04f, 1.77f, 100f), Ease.Linear)
                .Key(11, P(0.19f, 68, 0.7f, -0.27f, 0.16f, 1.42f, 6, -0.28f, 1.05f, -4, 0.18f).FootN(1.1f, 1.52f, 100f))
                .Key(15, P(0.03f, -1, 0.24f, 0.21f, 0.74f, 1.39f, 9, -0.08f, 1.2f, -1).FootN(0.24f, 0.33f, -20f))
                .Key(19, Rest(), Ease.InOutQuad)
                .Hit(6, 10, NearFoot, 3, HitLevel.High, new Vector2(1.0f, 0.2f), stun: 12, hitstop: 3, shake: 0.06f, radius: 0.1f)
                .Fx(5, 11, FxKind.TrailFootN).Cancel(10);
            // the same leg with all of him behind it: it fells the foe and leads nowhere
            heel = new MoveDef("nisshoku.heel", "Heel Kick", 24)
                .Key(4, P(0.22f, 49, 0.8f, -0.14f, 0.21f, 1.49f, 7, -0.24f, 1.2f, -3, 0.33f).FootN(1.17f, 1.65f, 100f))
                .Key(7, P(0.22f, 65, 0.84f, -0.18f, 0.15f, 1.45f, 8, -0.39f, 0.91f, -14, 0.6f).FootN(0.99f, 2.15f, 100f), Ease.OutQuad)
                .Key(9, P(0.21f, 73, 0.79f, -0.26f, 0.13f, 1.41f, 7, -0.38f, 0.86f, -7, 0.6f).FootN(0.91f, 2.09f, 100f), Ease.Linear)
                .Key(11, P(0.19f, 70, 0.74f, -0.27f, 0.15f, 1.42f, 7, -0.25f, 1.06f, -4, 0.33f).FootN(1.04f, 1.77f, 100f), Ease.Linear)
                .Key(12, P(0.19f, 68, 0.7f, -0.27f, 0.16f, 1.42f, 6, -0.28f, 1.05f, -4, 0.18f).FootN(1.1f, 1.52f, 100f))
                .Key(17, P(0.11f, 27, 0.57f, -0.04f, 0.55f, 1.46f, 11, -0.23f, 1.16f, -1).FootN(0.57f, 0.64f, -20f))
                .Key(24, Rest(), Ease.InOutQuad)
                .Hit(7, 11, NearFoot, 4, HitLevel.Mid, new Vector2(2.4f, 0.4f), stun: 16, hitstop: 4, shake: 0.1f, knockdown: true, radius: 0.1f)
                .Fx(6, 12, FxKind.TrailFootN);
            turn = Legs(family.kick2, "nisshoku.turn", "Turning Kick");
            shove = Legs(family.pushKick, "nisshoku.shove", "Shove Kick");
            sweep = Legs(family.sweep, "nisshoku.sweep", "Low Sweep");
            airKick = Legs(family.airKick, "nisshoku.airKick", "Swoop Kick");

            // ===================== THE SIGN =====================
            // on every frame the charge can come in: a quick hand skips some
            foreach (var m in new[] { hook, retreat, ankle, tap, dip, swat })
                for (int f = m.hits[0].from; f <= m.hits[0].to + 2; f++) m.Step(f, NisshokuCharge.Show);

            // ===================== THE STEPS =====================
            // the way of the hips in the drawings, so that a planted boot stands still
            Way(hook, 0, -5, -12, -12, -12, -12, 2, 15, 17, 16, 11, 11, 8, 6, 3, 1, 0);
            Way(upper, 0, -4, -8, -8, -9, -10, 0, 11, 18, 20, 23, 21, 16, 16, 15, 13, 11, 11, 8, 6, 3, 3, 1, 0, 1, 1, 1, 0);
            Way(eclipse, 0, 1, 6, 18, 18, 21, 22, 25, 25, 26, 21, 16, 19, 20, 21, 22, 21, 7, 7, 7, 7, 3, -1, -1, -5, -10, -14, -18, -23, -23, -31, -31, -45, -47, -47, -45, -40, -34, -28);
            Way(shoulder, 0, 3, 8, 16, 16, 33, 49, 49, 57, 65, 74, 74, 92, 111, 115, 119, 120, 123, 123, 121, 121, 117, 111, 99, 99, 88, 77, 68, 68, 57, 45, 45, 29, 29, 20, 20, 20, 20, 18, 15, 13);
            Way(retreat, 0, 2, 2, 2, 2, 2, 1, 1, 1, 1, 0, 0, -7, -7, -16, -39, -39, -68, -90, -90, -110, -130, -130, -146, -161, -161, -172, -190, -190, -209, -223, -223, -226, -230, -233, -237, -242, -242, -245);
            Way(ankle, 0, -3, -6, -6, -7, -8, -5, -1, 2, 3, 4, 4, 4, 4, 4, 3, 3, 3, 2, 2, 1, 1, 0);
            Way(launch, 0, 12, 21, 29, 39, 39, 47, 58, 66, 67, 68, 68, 68, 68, 66, 66, 60, 60, 52, 52, 43, 37, 31, 31, 24, 18, 16, 16, 13, 12, 9, 9, 4, -1, -4);
            Way(tap, 0, -3, -6, -6, 3, 12, 14, 14, 14, 14, 11, 6, 6, 2, 0);
            Way(flare, 0, -5, -10, -10, -10, -10, 1, 14, 15, 18, 16, 10, 10, 7, 4, 4, 1, 0);
            Way(dip, 0, -2, -4, -4, 4, 10, 12, 12, 12, 12, 10, 6, 6, 3, 0);
            Way(press, 0, -4, -8, -8, -9, -10, 1, 12, 22, 24, 26, 26, 24, 24, 21, 15, 15, 10, 6, 6, 2, 0);
            Way(pin, 0, -1, -2, -4, -5, -5, -6, 0, 6, 10, 11, 12, 12, 12, 12, 12, 9, 9, 6, 4, 4, 1, 0);
            Way(snap, 3, 5, 5, 5, 8, 9, 12, 17, 17, 18, 18, 16, 11, -5, -31, -58, -65);
            Way(turn, 0, -1, -24, -30, -30, -19, 21, 47, 50, 52, 54, 57, 40, 40, 32, 22, 10, 10, 1);
            Way(shove, 0, 1, 8, 8, 25, 21, 20, 20, 19, 18, 16, 16, 12, 7, -2, -13, -22, -22, -21);
            Way(heel, 0, 3, 5, 5, 5, 8, 9, 12, 17, 17, 18, 18, 18, 16, 11, -5, -5, -31, -58, -65);
            Way(sweep, 0, 2, 2, 2, 1, 0, 1, -4, -1, 1, 0, 0, 1, 2, 2, 3, 3, -1, -1, -2, 1);

            // ===================== THE LINKS =====================
            // Weapon always goes on with the other hand. With a direction held a link branches to that direction's move: Back is the retreat that keeps the charge
            hook.chain[Btn.S] = upper;
            upper.chain[Btn.S] = eclipse;
            ankle.chain[Btn.S] = launch;                // Down + S, S: the moon low, the sun high
            shoulder.chain[Btn.S] = hook;               // the sun, then round again
            tap.chain[Btn.P] = flare;
            tap.chain[Btn.S] = upper;
            dip.chain[Btn.P] = flare;
            dip.chain[Btn.S] = launch;
            flare.chain[Btn.P] = tap;                   // moon and sun for as long as they land
            flare.chain[Btn.S] = hook;
            press.chain[Btn.S] = hook;
            hook.chain[Btn.K] = snap;
            tap.chain[Btn.K] = snap;
            flare.chain[Btn.K] = turn;
            snap.chain[Btn.K] = turn;
            snap.chain[Btn.S] = upper;
            turn.chain[Btn.S] = eclipse;

            // Kage's own kicks lead on as they do with the family, but into this weapon's step and not into Tsubame's
            if (family.arts?.turningKick is { } spin)
            {
                turningKick = Legs(spin, spin.id, spin.display);
                turningKick.chain[Btn.S] = shoulder;
                turn.chain[Btn.K] = turningKick;
            }
        }

        // =====================================================================================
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
                return b switch { Btn.P => swat, Btn.K => airKick, Btn.S => dive, _ => null };
            var foe = self != null ? self.opponent : null;
            float near = foe != null ? Mathf.Abs(foe.transform.position.x - self.transform.position.x) : 99f;
            switch (b)
            {
                case Btn.P:
                    if (dy < 0) return foe != null && foe.state == FState.Down && near < 1.1f ? pin : dip;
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
                    hook, upper, eclipse, shoulder, retreat, ankle, launch, dive, tap, flare, dip, press, pin, swat, snap, turn, shove, heel, sweep, airKick,
                    throwGrab, throwWhiff, roll, backflip, getUp, getUpFront,
                }) yield return m;
                if (_family.arts != null)
                    foreach (var m in _family.arts.All) yield return m == _family.arts.turningKick ? turningKick : m;
            }
        }
    }
}
