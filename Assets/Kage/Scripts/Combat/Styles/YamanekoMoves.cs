using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Yamaneko, the wildcat claws (docs/weapon-moves/yamaneko.md): a clawed gauntlet on each forearm, the shortest reach he has, thrown out of a crouch. The pounce and the slip get him
    /// in, the string is quick and close, and what it is all for is the rake that goes up.
    /// <list type="bullet">
    /// <item><b>The rising rake</b> (<see cref="rise"/>, Up + Weapon): landed clean it throws the foe up, a jump follows it, and he may strike once more than usual before he lands
    /// (<see cref="WeaponStyle.airStrikeAfter"/>, <see cref="YamanekoStyle"/>). Guarded, it leads nowhere: no jump out of it, and he stands close.</item>
    /// <item><b>The chase</b> (<see cref="chase"/>): the first Weapon press after that jump is one more rake upwards, which keeps the foe in the air for the dive. It is one of
    /// his strikes, not one on top of them: the fighter counts them, this set only chooses the picture.</item>
    /// <item><b>The count</b>: with every weapon Punch in the air leads on into Weapon, two strikes in one string, and nothing counts that link. After a clean rake the extra strike could
    /// be such a string again. It is not: <see cref="MostStrikes"/> in that jump and the link is shut.</item>
    /// </list>
    /// <para>
    /// The poses and the steps are taken from the drawings (Tools/kage_combat/characters/kage_yamaneko.py), where the frames and windows stand once more: change both. <c>BladeN</c> is
    /// the glove of the lead hand, <c>Blade</c> that of the rear one: one short line each, along the middle claw, for all three. The plain kicks are the twin family's legs with links and
    /// steps of this weapon.
    /// </para>
    /// </summary>
    public sealed class YamanekoMoves : StyledMoves
    {
        public const string RiseId = "yamaneko.rise", ChaseId = "yamaneko.chase", DiveId = "yamaneko.dive", SwatId = "yamaneko.swat", AirKickId = "yamaneko.airKick";

        /// <summary>From the sockets to the points, metres. A line starts 0.08 m from the middle of the fist, so the points are 0.28 m from it and 0.24 m past the knuckles.</summary>
        public const float BladeLength = 0.2f;

        /// <summary>Frames after a clean rising rake in which Weapon in the air is the chase and not the dive.</summary>
        const int ChaseFrames = 50;
        /// <summary>Strikes in the jump after a clean rake: the two any jump allows (Punch, then Weapon out of it) and the one it bought.</summary>
        public const int MostStrikes = 3;
        /// <summary>Frames that jump lasts at most, counted from the rake.</summary>
        const int LeapFrames = 70;

        // the string, the Weapon button with a direction and in the air, the stabs (Punch) and the legs (Kick)
        public readonly MoveDef rake, cross, rip;
        public readonly MoveDef pounce, slip, gut, rise, chase, dive;
        public readonly MoveDef jab, hook, duck, stab, pin, swat;
        public readonly MoveDef snap, turn, shove, heel, sweep, airKick, turningKick;

        readonly TwinMoves _family;
        int _raked = -1;            // the fight's frame a rising rake landed clean, until a strike in the air has answered it
        int _leapt = -1, _struck;   // the same frame for the whole of that jump, and the strikes in it

        static readonly HitPoint[] Rear = { HitPoint.Blade }, Lead = { HitPoint.BladeN }, Both = { HitPoint.Blade, HitPoint.BladeN };
        static readonly HitPoint[] NearFoot = { HitPoint.FootN, HitPoint.ShinN };

        /// <summary>The height of the hips and the lean, the two feet, then the lead hand with the angle of its claws and the rear hand with its own. ahead: how far the hips go out over the feet.</summary>
        static Pose P(float hip, float lean, float front, float back, float nx, float ny, float bladeN, float fx, float fy, float blade, float ahead = 0f) =>
            new Pose().Dual().Hip(ahead, hip, lean * 0.3f).Chest(lean * 0.7f).Head(lean * -0.8f).Feet(front, back).HandN(nx, ny).BladeN(bladeN).HandF(fx, fy).Blade(blade);

        /// <summary>The stance: low over the front knee, one glove at his cheek and the other by his belt.</summary>
        static Pose Rest() => P(-0.08f, -29, 0.62f, -0.48f, 0.85f, 1.07f, 33, 0.14f, 0.91f, -27);

        public YamanekoMoves(TwinMoves family) : base(family)
        {
            _family = family;

            // ===================== THE STRING (Weapon) =====================
            // 1: the lead glove over the top of a guard and down. 6 / 3 / 11
            rake = new MoveDef("yamaneko.rake", "Lead Rake", 20)
                .Key(3, P(-0.27f, -22, 0.72f, -0.38f, 0.13f, 1.2f, 102, 0.07f, 0.72f, -31))
                .Key(6, P(-0.1f, -19, 0.49f, -0.6f, 0.7f, 1.32f, 12, 0.09f, 0.78f, -36, 0.1f), Ease.OutQuad)
                .Key(8, P(-0.3f, -34, 0.46f, -0.64f, 0.8f, 0.38f, -27, -0.02f, 0.48f, -51, 0.34f), Ease.Linear)
                .Key(9, P(-0.33f, -35, 0.47f, -0.62f, 0.8f, 0.29f, -39, 0.12f, 0.63f, -38))
                .Key(14, P(-0.17f, -36, 0.57f, -0.53f, 0.89f, 0.79f, 6, 0.16f, 0.8f, -28))
                .Key(20, Rest(), Ease.InOutQuad)
                .Hit(6, 8, Lead, 4, HitLevel.High, new Vector2(0.3f, 0f), stun: 15, hitstop: 3, shake: 0.05f, radius: 0.08f)
                .Fx(5, 10, FxKind.TrailBladeN).Sword().Cancel(9);

            // 2: the rear one from behind his hip, across the ribs
            cross = new MoveDef("yamaneko.cross", "Body Cross", 23)
                .Key(4, P(-0.33f, -27, 0.72f, -0.38f, 0.56f, 1, 54, -0.49f, 0.48f, -137))
                .Key(7, P(-0.16f, -30, 0.43f, -0.66f, 0.42f, 0.89f, -6, 0.51f, 0.83f, -17), Ease.OutQuad)
                .Key(10, P(-0.2f, -33, 0.39f, -0.7f, 0.3f, 0.77f, -34, 0.61f, 0.87f, 1), Ease.Linear)
                .Key(11, P(-0.21f, -33, 0.39f, -0.7f, 0.29f, 0.78f, -32, 0.63f, 0.84f, 0))
                .Key(16, P(-0.09f, -34, 0.49f, -0.6f, 0.45f, 1, 14, 0.42f, 0.83f, -17))
                .Key(23, Rest(), Ease.InOutQuad)
                .Hit(7, 10, Rear, 5, HitLevel.Mid, new Vector2(0.4f, 0f), stun: 17, hitstop: 4, shake: 0.07f, radius: 0.08f)
                .Vector(StrikeVector.Mid).Fx(5, 11, FxKind.TrailBlade).Sword().Cancel(11);

            // 3: both close on him, one from above and one from below, and rip through each other. One blow, whichever glove meets him
            rip = new MoveDef("yamaneko.rip", "Scissoring Rip", 36)
                .Key(4, P(-0.11f, 0, 0.64f, -0.46f, 0.16f, 1.52f, 90, -0.32f, 0.54f, -84))
                .Key(7, P(-0.1f, 6, 0.64f, -0.46f, -0.09f, 1.49f, 120, -0.62f, 0.59f, -123))
                .Key(10, P(-0.17f, -21, 0.45f, -0.64f, 0.64f, 1.12f, -11, 0.45f, 0.89f, -15, 0.05f), Ease.OutQuad)
                .Key(12, P(-0.2f, -21, 0.41f, -0.69f, 0.74f, 0.87f, -30, 0.59f, 1.01f, 6, 0.05f), Ease.Linear)
                .Key(14, P(-0.22f, -22, 0.38f, -0.71f, 0.65f, 0.66f, -46, 0.62f, 1.1f, 22, 0.1f), Ease.Linear)
                .Key(15, P(-0.23f, -22, 0.37f, -0.72f, 0.55f, 0.5f, -57, 0.58f, 1.17f, 35))
                .Key(20, P(-0.22f, -23, 0.38f, -0.71f, 0.59f, 0.5f, -50, 0.59f, 1.14f, 26))
                .Key(28, P(-0.08f, -25, 0.53f, -0.57f, 0.85f, 1.02f, 12, 0.27f, 0.92f, -12))
                .Key(36, Rest(), Ease.InOutQuad)
                .Hit(10, 14, Both, 9, HitLevel.Mid, new Vector2(2.4f, 0.8f), stun: 24, hitstop: 7, shake: 0.18f, knockdown: true, heavy: true, radius: 0.09f, postureMul: 1.2f)
                .Fx(8, 16, FxKind.TrailBlade).Fx(8, 16, FxKind.TrailBladeN).Fx(10, 10, FxKind.Dust).Sword();

            // ===================== WEAPON AND A DIRECTION =====================
            // forward: off both feet and flat along the deck, and the claws are on him before his feet are down
            pounce = new MoveDef("yamaneko.pounce", "Low Pounce", 42)
                .Key(4, P(-0.19f, -29, 0.6f, -0.44f, 0.02f, 0.32f, -88, -0.18f, 0.37f, -103))
                .Key(8, P(0.08f, -25, -0.77f, -0.73f, 0.47f, 1.32f, 3, 0.39f, 0.64f, -50).FootF(-0.73f, 0.28f, -20f))
                .Key(11, P(-0.13f, -45, -1.06f, -0.92f, 0.57f, 1.41f, 32, 0.62f, 0.99f, 10).FootN(-1.06f, 0.35f, -20f).FootF(-0.92f, 0.44f, -20f))
                .Key(14, P(0.33f, -42, -0.32f, -0.94f, 0.88f, 1.57f, -11, 0.58f, 1.4f, -21, 0.09f).FootN(-0.32f, 0.26f, -20f).FootF(-0.94f, 0.78f, -20f), Ease.OutQuad)
                .Key(16, P(0.16f, -46, 0.28f, -0.69f, 1, 0.98f, -31, 0.56f, 1.18f, -33, 0.25f).FootF(-0.69f, 0.39f, -20f), Ease.Linear)
                .Key(18, P(-0.1f, -51, 0.49f, -0.56f, 0.91f, 0.5f, -39, 0.57f, 0.89f, -41, 0.41f), Ease.Linear)
                .Key(19, P(-0.16f, -52, 0.45f, -0.61f, 0.97f, 0.5f, -33, 0.53f, 0.7f, -42))
                .Key(26, P(-0.1f, -42, 0.48f, -0.57f, 0.96f, 0.82f, -4, 0.38f, 0.76f, -36))
                .Key(34, P(-0.05f, -34, 0.6f, -0.43f, 0.88f, 1.07f, 27, 0.22f, 0.9f, -29))
                .Key(42, Rest(), Ease.InOutQuad)
                .Hit(14, 18, Both, 7, HitLevel.Mid, new Vector2(1.2f, 0f), stun: 22, hitstop: 6, shake: 0.14f, heavy: true, radius: 0.1f, postureMul: 1.15f)
                .Fx(7, 14, FxKind.AfterImage).Fx(12, 19, FxKind.TrailBlade).Fx(12, 19, FxKind.TrailBladeN).Fx(6, 6, FxKind.Dust).Fx(17, 17, FxKind.Dust).Sword().Cancel(20);

            // back: a hop out of it with both bracers up, and the rear glove from over his head at whoever came after him
            slip = new MoveDef("yamaneko.slip", "Slip and Rake", 34)
                .Key(3, P(0.02f, -12, 0.53f, -0.4f, 0.31f, 1.4f, 70, 0.22f, 1.19f, 44))
                .Key(6, P(-0.09f, -19, 0.49f, -0.4f, 0.26f, 1.36f, 87, 0.2f, 1.05f, 64))
                .Key(9, P(-0.38f, -16, 0.64f, -0.46f, 0.32f, 1.05f, 87, 0.06f, 0.86f, 75))
                .Key(12, P(-0.22f, -16, 0.64f, -0.46f, 0.35f, 1.2f, 79, -0.18f, 1.4f, 135))
                .Key(14, P(-0.2f, -34, 0.43f, -0.66f, 0.4f, 0.85f, -6, 0.63f, 0.99f, -6), Ease.OutQuad)
                .Key(17, P(-0.33f, -38, 0.37f, -0.72f, 0.32f, 0.64f, -33, 0.66f, 0.65f, -35), Ease.Linear)
                .Key(18, P(-0.36f, -37, 0.37f, -0.72f, 0.31f, 0.62f, -30, 0.76f, 0.46f, -43))
                .Key(24, P(-0.16f, -36, 0.49f, -0.6f, 0.48f, 0.95f, 18, 0.42f, 0.72f, -27))
                .Key(34, Rest(), Ease.InOutQuad)
                .Hit(14, 17, Rear, 7, HitLevel.High, new Vector2(1.4f, 0f), stun: 22, hitstop: 5, shake: 0.12f, heavy: true, radius: 0.09f)
                .Invuln(2, 9).Fx(2, 8, FxKind.AfterImage).Fx(9, 9, FxKind.Dust).Fx(12, 18, FxKind.TrailBlade).Sword().Cancel(19);

            // down: under a high blow and level through the belly. It leads up into the rising rake
            gut = new MoveDef("yamaneko.gut", "Gut Slash", 27)
                .Key(4, P(-0.27f, -36, 0.66f, -0.44f, 0.53f, 1.07f, 61, -0.47f, 0.52f, -143))
                .Key(6, P(-0.32f, -33, 0.66f, -0.44f, 0.43f, 1.09f, 65, -0.51f, 0.51f, -154))
                .Key(8, P(-0.3f, -24, 0.49f, -0.6f, 0.29f, 0.86f, 5, 0.73f, 0.4f, -25, 0.06f), Ease.OutQuad)
                .Key(11, P(-0.4f, -23, 0.45f, -0.64f, 0.19f, 0.66f, -15, 0.85f, 0.52f, 0), Ease.Linear)
                .Key(12, P(-0.39f, -31, 0.45f, -0.64f, 0.25f, 0.64f, -13, 0.65f, 0.7f, 9))
                .Key(18, P(-0.18f, -44, 0.53f, -0.56f, 0.55f, 0.93f, 25, 0.43f, 0.7f, -23))
                .Key(27, Rest(), Ease.InOutQuad)
                .Hit(8, 11, Rear, 5, HitLevel.Low, new Vector2(0.4f, 0f), stun: 20, hitstop: 4, shake: 0.08f, otg: true, radius: 0.09f)
                .Vector(StrikeVector.Low).Fx(6, 13, FxKind.TrailBlade).Sword().Cancel(13);

            // up: from the deck past his own head. Clean, it opens the chase (see above)
            rise = new MoveDef(RiseId, "Rising Rake", 34)
                .Key(4, P(-0.24f, -35, 0.64f, -0.46f, 0.1f, 0.21f, -88, 0.32f, 0.58f, -36))
                .Key(7, P(-0.21f, -25, 0.6f, -0.49f, 0.34f, 0.26f, -65, 0.21f, 0.65f, -45))
                .Key(9, P(-0.09f, -1, 0.53f, -0.56f, 0.53f, 1.17f, 18, -0.36f, 0.53f, -102, 0.15f), Ease.OutQuad)
                .Key(11, P(-0.06f, 3, 0.53f, -0.56f, 0.66f, 1.54f, 47, -0.47f, 0.53f, -112, 0.09f), Ease.Linear)
                .Key(13, P(-0.05f, 3, 0.54f, -0.55f, 0.52f, 1.73f, 65, -0.5f, 0.53f, -115, 0.03f), Ease.Linear)
                .Key(14, P(-0.06f, 1, 0.55f, -0.54f, 0.23f, 1.66f, 78, -0.48f, 0.52f, -117))
                .Key(19, P(-0.08f, -5, 0.57f, -0.52f, 0.14f, 1.63f, 84, -0.27f, 0.49f, -103))
                .Key(26, P(-0.07f, -11, 0.6f, -0.49f, 0.75f, 1.34f, 46, 0.01f, 0.88f, -39))
                .Key(34, Rest(), Ease.InOutQuad)
                .Hit(9, 13, Lead, 7, HitLevel.Mid, new Vector2(0.5f, 6.4f), stun: 26, hitstop: 6, shake: 0.16f, launch: true, heavy: true, radius: 0.1f)
                .Vector(StrikeVector.Upward).Fx(7, 16, FxKind.TrailBladeN).Fx(9, 9, FxKind.Dust).Sword().JumpCancel(15);
            for (int f = 10; f <= 14; f++) rise.Step(f, NoteRake);          // on more than one: a quick hand skips frames

            // ===================== IN THE AIR =====================
            chase = new MoveDef(ChaseId, "Chasing Rake", 22)
                .Key(3, P(-0.01f, -19, 0.27f, 0.25f, 0.38f, 1.44f, 52, -0.35f, 0.65f, -119))
                .Key(6, P(0.03f, -14, 0.14f, -0.06f, 0.2f, 1.04f, -36, 0.44f, 1.24f, 12), Ease.OutQuad)
                .Key(8, P(0.07f, -11, 0.01f, -0.22f, 0.08f, 1.02f, -56, 0.41f, 1.46f, 35), Ease.Linear)
                .Key(10, P(0.09f, -9, -0.06f, -0.31f, 0.02f, 0.88f, -68, 0.35f, 1.58f, 54), Ease.Linear)
                .Key(11, P(0.1f, -7, -0.11f, -0.38f, -0.04f, 1.04f, -71, 0.33f, 1.61f, 66))
                .Key(16, P(0.21f, -16, -0.01f, -0.18f, 0.65f, 1.21f, -3, 0.43f, 1.46f, 28))
                .Key(22, Rest(), Ease.InOutQuad)
                .Step(0, Answered)
                .Hit(6, 10, Rear, 6, HitLevel.Mid, new Vector2(0.7f, 4.6f), stun: 24, hitstop: 5, shake: 0.1f, launch: true, radius: 0.12f)
                .Vector(StrikeVector.Upward).Fx(5, 12, FxKind.TrailBlade).Sword().Air();

            // head first and down on him, both gloves ahead
            dive = new MoveDef(DiveId, "Claw Dive", 36)
                .Key(4, P(0.09f, -3, -0.16f, 0.2f, -0.07f, 1.79f, 95, -0.08f, 1.74f, 116).FootF(0.2f, 0.31f, -20f))
                .Key(7, P(0.1f, -16, -0.32f, -0.07f, 0.17f, 1.84f, 65, 0.35f, 1.6f, 68))
                .Key(9, P(-0.04f, -29, -0.69f, -0.78f, 0.84f, 0.94f, -45, 0.45f, 0.84f, -55, 0.15f).FootF(-0.78f, 0.26f, -20f), Ease.OutQuad)
                .Key(14, P(-0.06f, -41, -0.74f, -0.88f, 0.87f, 0.64f, -52, 0.46f, 0.85f, -58, 0.33f).FootF(-0.88f, 0.35f, -20f), Ease.Linear)
                .Key(24, P(-0.05f, -57, -0.74f, -1, 0.77f, 0.38f, -68, 0.56f, 0.84f, -64, 0.48f).FootF(-1, 0.54f, -20f), Ease.Linear)
                .Key(25, P(-0.05f, -57, -0.74f, -1, 0.88f, 0.43f, -53, 0.5f, 0.79f, -65).FootF(-1, 0.55f, -20f))
                .Key(36, Rest(), Ease.InOutQuad)
                .Step(0, Answered)
                .Move(2, 5, 1.2f).Move(6, 6, 2.6f, -9f, true)
                .Hit(9, 24, Both, 8, HitLevel.Overhead, new Vector2(1.0f, -3.2f), stun: 22, hitstop: 7, shake: 0.18f, knockdown: true, heavy: true, radius: 0.1f)
                .Vector(StrikeVector.HighOverhead).Fx(7, 24, FxKind.TrailBlade).Fx(7, 24, FxKind.TrailBladeN).Sword().Air();

            swat = new MoveDef(SwatId, "Air Swat", 17)
                .Key(2, P(0.1f, 7, 0.31f, 0.32f, 0.66f, 1.57f, 33, 0.18f, 1.39f, 43))
                .Key(5, P(0.14f, -8, -0.04f, 0.3f, 0.22f, 1.52f, 52, 0.84f, 1.34f, -15).FootF(0.3f, 0.38f, -20f), Ease.OutQuad)
                .Key(7, P(0.13f, -8, -0.04f, 0.32f, 0.22f, 1.49f, 49, 0.8f, 1.11f, -34, 0.04f).FootF(0.32f, 0.37f, -20f), Ease.Linear)
                .Key(9, P(0.15f, -10, -0.01f, 0.33f, 0.23f, 1.49f, 48, 0.75f, 1, -44, 0.06f).FootF(0.33f, 0.38f, -20f), Ease.Linear)
                .Key(12, P(0.21f, -23, 0.14f, 0.27f, 0.31f, 1.58f, 43, 0.77f, 0.91f, -36))
                .Key(17, Rest(), Ease.InOutQuad)
                .Step(0, Answered)
                .Hit(5, 9, Rear, 4, HitLevel.Overhead, new Vector2(0.8f, 2.2f), stun: 16, hitstop: 3, shake: 0.05f, radius: 0.1f)
                .Fx(4, 10, FxKind.TrailBlade).Sword().Air();

            // ===================== THE STABS (Punch) =====================
            jab = new MoveDef("yamaneko.jab", "Claw Jab", 16)
                .Key(2, P(-0.14f, -18, 0.65f, -0.44f, 0.4f, 1.14f, 44, 0.12f, 0.83f, -29))
                .Key(5, P(-0.13f, -19, 0.47f, -0.62f, 0.77f, 1.05f, 7, 0.09f, 0.87f, -37, 0.17f), Ease.OutQuad)
                .Key(7, P(-0.15f, -21, 0.45f, -0.64f, 0.85f, 0.99f, 6, 0.1f, 0.85f, -37, 0.18f), Ease.Linear)
                .Key(8, P(-0.15f, -19, 0.45f, -0.64f, 0.87f, 0.98f, 2, 0.08f, 0.83f, -36))
                .Key(12, P(-0.08f, -20, 0.58f, -0.51f, 0.84f, 1.13f, 23, 0.14f, 0.88f, -28))
                .Key(16, Rest(), Ease.InOutQuad)
                .Hit(5, 7, Lead, 3, HitLevel.High, new Vector2(0.4f, 0f), stun: 12, hitstop: 3, shake: 0.04f, radius: 0.07f)
                .Vector(StrikeVector.Thrust).Fx(4, 8, FxKind.TrailBladeN).Sword().Cancel(8);

            hook = new MoveDef("yamaneko.hook", "Claw Hook", 20)
                .Key(3, P(-0.19f, -24, 0.67f, -0.43f, 0.84f, 1.06f, 45, 0.03f, 0.76f, -50))
                .Key(7, P(-0.13f, -31, 0.45f, -0.64f, 0.43f, 0.91f, -6, 0.53f, 1.04f, 22), Ease.OutQuad)
                .Key(10, P(-0.17f, -34, 0.41f, -0.68f, 0.32f, 0.8f, -32, 0.6f, 1.01f, 25), Ease.Linear)
                .Key(11, P(-0.18f, -35, 0.41f, -0.68f, 0.31f, 0.82f, -30, 0.62f, 1, 26))
                .Key(15, P(-0.04f, -36, 0.56f, -0.54f, 0.53f, 1.1f, 24, 0.37f, 0.89f, -15))
                .Key(20, Rest(), Ease.InOutQuad)
                .Hit(7, 10, Rear, 4, HitLevel.High, new Vector2(0.7f, 0f), stun: 14, hitstop: 4, shake: 0.06f, radius: 0.08f)
                .Fx(5, 11, FxKind.TrailBlade).Sword().Cancel(11);

            duck = new MoveDef("yamaneko.duck", "Low Claw", 16)
                .Key(2, P(-0.18f, -21, 0.64f, -0.46f, 0.4f, 1.08f, 35, 0.18f, 0.76f, -28))
                .Key(5, P(-0.21f, -26, 0.51f, -0.58f, 0.85f, 0.73f, -12, 0.15f, 0.78f, -32, 0.18f), Ease.OutQuad)
                .Key(8, P(-0.25f, -27, 0.49f, -0.6f, 0.87f, 0.67f, -11, 0.16f, 0.76f, -32, 0.2f), Ease.Linear)
                .Key(9, P(-0.25f, -25, 0.49f, -0.6f, 0.83f, 0.69f, -14, 0.14f, 0.74f, -32))
                .Key(12, P(-0.13f, -22, 0.55f, -0.54f, 0.43f, 1.13f, 24, 0.22f, 0.82f, -31))
                .Key(16, Rest(), Ease.InOutQuad)
                .Hit(5, 8, Lead, 3, HitLevel.Mid, new Vector2(0.4f, 0f), stun: 13, hitstop: 3, shake: 0.03f, radius: 0.07f)
                .Vector(StrikeVector.Thrust).Sword().Cancel(9);

            stab = new MoveDef("yamaneko.stab", "Reaching Stab", 24)
                .Key(3, P(-0.22f, -17, 0.68f, -0.42f, 0.35f, 1.16f, 58, 0.11f, 0.73f, -36))
                .Key(6, P(-0.21f, -18, 0.66f, -0.44f, 0.3f, 1.17f, 54, 0.24f, 0.75f, -16))
                .Key(8, P(-0.31f, -24, 0.37f, -0.72f, 0.28f, 0.74f, -13, 0.92f, 0.74f, -8), Ease.OutQuad)
                .Key(11, P(-0.36f, -24, 0.33f, -0.76f, 0.22f, 0.61f, -35, 0.7f, 0.77f, -7), Ease.Linear)
                .Key(12, P(-0.35f, -23, 0.33f, -0.76f, 0.23f, 0.61f, -33, 0.61f, 0.77f, -6))
                .Key(17, P(-0.13f, -22, 0.47f, -0.62f, 0.39f, 0.99f, 16, 0.45f, 0.81f, -17))
                .Key(24, Rest(), Ease.InOutQuad)
                .Hit(8, 11, Rear, 5, HitLevel.Mid, new Vector2(1.1f, 0f), stun: 15, hitstop: 4, shake: 0.07f, radius: 0.08f)
                .Vector(StrikeVector.Thrust).Fx(7, 12, FxKind.TrailBlade).Sword().Cancel(13);

            pin = new MoveDef("yamaneko.pin", "Pinning Claws", 24)
                .Key(4, P(-0.19f, -16, 0.64f, -0.46f, 0.18f, 1.29f, 94, -0.05f, 1.48f, 115))
                .Key(7, P(-0.06f, -17, 0.59f, -0.5f, 0.43f, 1.47f, 55, 0.28f, 1.47f, 66))
                .Key(9, P(-0.2f, -40, 0.51f, -0.58f, 0.69f, 0.32f, -55, 0.46f, 0.71f, -49, 0.46f), Ease.OutQuad)
                .Key(11, P(-0.28f, -41, 0.5f, -0.59f, 0.66f, 0.21f, -58, 0.47f, 0.62f, -52, 0.44f), Ease.Linear)
                .Key(13, P(-0.35f, -44, 0.49f, -0.6f, 0.65f, 0.13f, -60, 0.48f, 0.56f, -54, 0.43f), Ease.Linear)
                .Key(14, P(-0.4f, -45, 0.49f, -0.6f, 0.75f, 0.12f, -49, 0.44f, 0.47f, -53))
                .Key(19, P(-0.13f, -37, 0.58f, -0.51f, 0.9f, 0.86f, 12, 0.22f, 0.8f, -29))
                .Key(24, Rest(), Ease.InOutQuad)
                .Hit(9, 13, Both, 5, HitLevel.Mid, new Vector2(0.3f, 0.6f), stun: 16, hitstop: 5, shake: 0.12f, otg: true, radius: 0.11f)
                .Fx(7, 14, FxKind.TrailBlade).Fx(7, 14, FxKind.TrailBladeN).Fx(10, 10, FxKind.Dust).Sword();

            // ===================== THE LEGS (Kick) =====================
            snap = new MoveDef("yamaneko.snap", "Snap Kick", 19)
                .Key(3, P(0.29f, 49, 0.8f, -0.14f, 0.18f, 1.55f, 30, -0.23f, 0.77f, -42, 0.27f).FootN(1.21f, 1.57f, 100f))
                .Key(6, P(0.3f, 65, 0.84f, -0.18f, 0.12f, 1.5f, 31, -0.26f, 0.7f, -66, 0.6f).FootN(1, 2.15f, 100f), Ease.OutQuad)
                .Key(8, P(0.29f, 73, 0.79f, -0.26f, 0.09f, 1.47f, 31, -0.24f, 0.66f, -56, 0.57f).FootN(0.93f, 2.09f, 100f), Ease.Linear)
                .Key(10, P(0.27f, 70, 0.74f, -0.27f, 0.11f, 1.48f, 30, -0.17f, 0.65f, -38, 0.26f).FootN(1.11f, 1.7f, 100f), Ease.Linear)
                .Key(11, P(0.26f, 68, 0.7f, -0.27f, 0.12f, 1.48f, 30, -0.13f, 0.65f, -37, 0.12f).FootN(1.12f, 1.45f, 100f))
                .Key(15, P(0.11f, -1, 0.24f, 0.21f, 0.72f, 1.45f, 26, -0.01f, 1.05f, -27).FootN(0.24f, 0.33f, -20f))
                .Key(19, Rest(), Ease.InOutQuad)
                .Hit(6, 10, NearFoot, 3, HitLevel.High, new Vector2(1.0f, 0.2f), stun: 12, hitstop: 3, shake: 0.06f, radius: 0.1f)
                .Fx(5, 11, FxKind.TrailFootN).Cancel(10);
            // the same leg with all of him behind it: it fells the foe and leads nowhere
            heel = new MoveDef("yamaneko.heel", "Heel Kick", 24)
                .Key(4, P(0.29f, 49, 0.8f, -0.14f, 0.18f, 1.55f, 30, -0.23f, 0.77f, -42, 0.27f).FootN(1.21f, 1.57f, 100f))
                .Key(7, P(0.3f, 65, 0.84f, -0.18f, 0.12f, 1.5f, 31, -0.26f, 0.7f, -66, 0.6f).FootN(1, 2.15f, 100f), Ease.OutQuad)
                .Key(9, P(0.29f, 73, 0.79f, -0.26f, 0.09f, 1.47f, 31, -0.24f, 0.66f, -56, 0.57f).FootN(0.93f, 2.09f, 100f), Ease.Linear)
                .Key(11, P(0.27f, 70, 0.74f, -0.27f, 0.11f, 1.48f, 30, -0.17f, 0.65f, -38, 0.26f).FootN(1.11f, 1.7f, 100f), Ease.Linear)
                .Key(12, P(0.26f, 68, 0.7f, -0.27f, 0.12f, 1.48f, 30, -0.13f, 0.65f, -37, 0.12f).FootN(1.12f, 1.45f, 100f))
                .Key(17, P(0.19f, 27, 0.57f, -0.04f, 0.54f, 1.53f, 27, -0.11f, 0.77f, -29).FootN(0.57f, 0.64f, -20f))
                .Key(24, Rest(), Ease.InOutQuad)
                .Hit(7, 11, NearFoot, 4, HitLevel.Mid, new Vector2(2.4f, 0.4f), stun: 16, hitstop: 4, shake: 0.1f, knockdown: true, radius: 0.1f)
                .Fx(6, 12, FxKind.TrailFootN);
            turn = Legs(family.kick2, "yamaneko.turn", "Turning Kick");
            shove = Legs(family.pushKick, "yamaneko.shove", "Shove Kick");
            sweep = Legs(family.sweep, "yamaneko.sweep", "Low Sweep");
            airKick = Legs(family.airKick, AirKickId, "Swoop Kick").Step(0, Answered);

            // ===================== THE STEPS =====================
            // the way of the hips in the drawings, so that a planted boot stands still
            Way(rake, 0, -5, -10, -10, 2, 12, 15, 16, 14, 14, 12, 12, 8, 5, 5, 2, 0);
            Way(cross, 0, -3, -6, -10, -10, 6, 19, 20, 23, 23, 23, 23, 20, 16, 13, 13, 8, 3, 0);
            Way(rip, 0, -1, -1, -2, -2, -2, -2, 5, 11, 16, 19, 21, 22, 23, 24, 24, 24, 24, 23, 23, 22, 21, 18, 18, 15, 12, 9, 9, 5, 1, 0);
            Way(pounce, 0, 0, 3, 8, 8, 31, 52, 52, 82, 112, 143, 143, 155, 167, 177, 186, 197, 199, 203, 203, 203, 202, 201, 201, 200, 200, 198, 196, 196, 194, 192, 190, 190, 188, 186, 186, 185, 185, 185, 186);
            Way(slip, 0, 0, -5, -10, -15, -20, -25, -30, -31, -31, -31, -31, -20, -11, -9, -5, -5, -5, -5, -6, -8, -11, -14, -17, -17, -22, -27, -27, -29);
            Way(gut, 0, -2, -4, -4, -4, -4, 5, 13, 14, 17, 17, 17, 17, 15, 13, 11, 9, 9, 5, 5, 2, 0);
            Way(rise, 0, -1, -2, -2, -2, -2, 2, 6, 9, 9, 9, 9, 8, 7, 7, 6, 6, 5, 5, 5, 4, 4, 3, 3, 3, 2, 1, 1, 0);
            Way(jab, 0, -4, -8, 5, 14, 16, 16, 16, 16, 13, 8, 3, 3, 0);
            Way(hook, 0, -2, -4, -7, -7, 5, 17, 19, 21, 21, 21, 21, 17, 11, 7, 3, 1);
            Way(duck, 0, -2, -4, 4, 11, 11, 13, 13, 13, 13, 10, 7, 3, 0);
            Way(stab, 0, -3, -6, -5, -5, -4, 12, 24, 26, 28, 28, 28, 28, 24, 19, 14, 14, 9, 3, 0);
            Way(pin, 0, -1, -2, -2, -2, -2, 2, 6, 10, 11, 12, 12, 12, 12, 12, 10, 10, 8, 3, 3, 0);
            Way(snap, 3, 5, 5, 5, 8, 9, 12, 17, 17, 18, 18, 16, 11, -5, -31, -58, -64);
            Way(turn, 0, -1, -24, -30, -30, -19, 21, 47, 50, 52, 54, 57, 40, 40, 32, 22, 10, 10, 0);
            Way(shove, 0, 1, 9, 9, 26, 22, 21, 21, 20, 19, 17, 17, 13, 8, -1, -12, -23, -23, -24);
            Way(heel, 0, 3, 5, 5, 5, 8, 9, 12, 17, 17, 18, 18, 18, 16, 11, -5, -5, -31, -58, -64);
            Way(sweep, 0, 2, 2, 2, 1, 0, 1, -4, -1, 1, 0, 0, 1, 2, 2, 3, 3, -1, -1, -2, -1);

            // ===================== THE LINKS =====================
            rake.chain[Btn.S] = cross;
            cross.chain[Btn.S] = rip;
            gut.chain[Btn.S] = rise;                    // Down + S, S: through the belly and up
            pounce.chain[Btn.S] = cross;                // in, and on with the string
            slip.chain[Btn.S] = cross;
            // the stabs lead into the string at its second blow
            jab.chain[Btn.P] = hook;
            jab.chain[Btn.S] = cross;
            duck.chain[Btn.P] = hook;
            duck.chain[Btn.S] = rise;
            hook.chain[Btn.S] = rip;
            stab.chain[Btn.S] = cross;
            jab.chain[Btn.K] = snap;
            hook.chain[Btn.K] = turn;
            rake.chain[Btn.K] = snap;
            snap.chain[Btn.K] = turn;
            snap.chain[Btn.S] = cross;
            turn.chain[Btn.S] = rip;

            // Kage's own kicks lead on as they do with the family, but into this weapon's leap and not into Tsubame's
            if (family.arts?.turningKick is { } spin)
            {
                turningKick = Legs(spin, spin.id, spin.display);
                turningKick.chain[Btn.S] = pounce;
                turn.chain[Btn.K] = turningKick;
            }
        }

        // =====================================================================================
        //  THE CHASE
        // =====================================================================================
        /// <summary>The rising rake has thrown his foe up: the next Weapon press in the air goes after him.</summary>
        void NoteRake(Fighter self)
        {
            if (self.moveHit && self.opponent != null && self.opponent.state == FState.Launched) (_raked, _leapt, _struck) = (Frame(self), Frame(self), 0);
        }

        /// <summary>A strike in the air has begun: it is counted, and Weapon is the dive from here on.</summary>
        void Answered(Fighter self)
        {
            _raked = -1;
            _struck++;
        }

        /// <summary>He has struck as often as the jump after a clean rake allows: the swat he is in leads into nothing.</summary>
        bool Spent(Fighter self) => _leapt >= 0 && _struck >= MostStrikes && self != null && self.move == swat && Frame(self) - _leapt is >= 0 and <= LeapFrames;

        static int Frame(Fighter self) => self.ctx != null ? self.ctx.Clock.Frame : 0;

        /// <summary>He has just thrown the foe up and has not struck in the air since.</summary>
        public bool ChaseReady(Fighter self) => _raked >= 0 && self != null && Frame(self) - _raked is >= 0 and <= ChaseFrames;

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
                return b switch { Btn.P => Spent(self) ? null : swat, Btn.K => airKick, Btn.S => ChaseReady(self) ? chase : dive, _ => null };
            var foe = self != null ? self.opponent : null;
            float near = foe != null ? Mathf.Abs(foe.transform.position.x - self.transform.position.x) : 99f;
            switch (b)
            {
                case Btn.P:
                    if (dy < 0) return foe != null && foe.state == FState.Down && near < 1.1f ? pin : duck;
                    if (fwd > 0) return near < 0.85f && foe.CanBeThrown ? throwGrab : stab;
                    return jab;
                case Btn.K:
                    if (dy < 0) return sweep;
                    if (fwd > 0) return shove;
                    return fwd < 0 ? heel : snap;
                case Btn.S:
                    if (dy < 0) return gut;
                    if (dy > 0) return rise;
                    if (fwd < 0) return slip;
                    return fwd > 0 || (self != null && self.IsForwardDash) ? pounce : rake;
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
                    rake, cross, rip, pounce, slip, gut, rise, chase, dive, jab, hook, duck, stab, pin, swat, snap, turn, shove, heel, sweep, airKick,
                    throwGrab, throwWhiff, roll, backflip, getUp, getUpFront,
                }) yield return m;
                if (_family.arts != null)
                    foreach (var m in _family.arts.All) yield return m == _family.arts.turningKick ? turningKick : m;
            }
        }
    }
}
