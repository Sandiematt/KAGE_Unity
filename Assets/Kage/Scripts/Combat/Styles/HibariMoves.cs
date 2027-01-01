using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Hibari, the jitte (docs/weapon-moves/hibari.md): a constable who fences, the forked rod out ahead of him in his right hand and the left palm free. In, tap, out, and past you: every blow
    /// comes in on a step, whatever button follows one that landed goes on to another, and out of any of them the fork is up again.
    /// <list type="bullet">
    /// <item><b>The string</b> (Weapon three times): Wrist Check, Rib Thrust, Backhand. <b>The lunge</b> (Forward) covers a metre, and Weapon again brings the rod down on him like a gavel.</item>
    /// <item><b>Fork Catch</b> (Back + Weapon, <see cref="fork"/>): the fork takes any blow from the front but a low one or a grab (<see cref="Takes"/>). The bind hurts him at once
    /// (<see cref="Fighter.BindBlow"/>) and holds him, and for <see cref="SwitchFrames"/> the next Weapon, Forward + Weapon or Special is the Side Switch. Back + Weapon also cuts any blow
    /// short that has met somebody (<see cref="Flows"/>).</item>
    /// <item><b>The Side Switch</b> (<see cref="turn"/>): under his arm, round to face him, and the thrust from there. With a wall at the foe's back he comes down on the side he started from
    /// (<see cref="MoveDef.vaultRoom"/>), and always inside the stage (<see cref="MoveDef.vaultMargin"/>).</item>
    /// <item><b>Skylark</b> (Special, <see cref="SkylarkCost"/> Rage): his heel takes the foe off the deck, and the rod puts him back into it, so that he bounces.</item>
    /// </list>
    /// <para>
    /// The poses are taken from the drawings (Tools/kage_combat/characters/kage_hibari.py), where the frames and windows stand once more: change both. So are the steps (<see cref="Way"/>): the
    /// foot that bears him stands, and he goes on over it.
    /// </para>
    /// </summary>
    public sealed class HibariMoves : StyledMoves
    {
        public const string BindId = "hibari.bind", TurnId = "hibari.turn", CatchId = "hibari.catch", SkylarkId = "hibari.lark";

        /// <summary>From the collar to the cap, metres: the cap is 0.64 m from his fist and 0.50 m from the bottom of the fork.</summary>
        public const float BladeLength = 0.56f;
        /// <summary>The part of that line which strikes: from the bottom of the fork on.</summary>
        const float Fork = 0.107f;
        /// <summary>Rage the Special costs.</summary>
        public const int SkylarkCost = 25;
        /// <summary>Frames after a catch in which the next thrust is the Side Switch.</summary>
        public const int SwitchFrames = 75;
        /// <summary>Metres to the foe up to which it can. Further off the press is what it always is.</summary>
        const float SwitchReach = 2.6f;
        /// <summary>The frame of the Side Switch on which he is past the foe and turns to him.</summary>
        public const int TurnFrame = 6;

        // the string, Weapon with a direction, the catch, the Special, the air, the hands (Punch) and the legs (Kick)
        public readonly MoveDef check, thrust, backhand;
        public readonly MoveDef lunge, gavel, tap, scoop, fork, bind, turn, skylark;
        public readonly MoveDef drop, swat, airKick;
        public readonly MoveDef palm, butt, bar, low;
        public readonly MoveDef shin, temple, shove, part, reap, turningKick, compassHeel, returningHeel;

        static readonly HitPoint[] Rod = { HitPoint.Blade }, Butt = { HitPoint.Hilt }, Palm = { HitPoint.Fist }, Boot = { HitPoint.FootF, HitPoint.ShinF }, LeadBoot = { HitPoint.FootN, HitPoint.ShinN };

        readonly KageArts _arts;
        readonly HitWindow _bound;  // what the bind does to him, the moment the fork has his weapon

        Fighter _caught;            // whose blow the fork took
        int _caughtAt = -1;         // the fight's frame it did
        Fighter _passing;           // whom the Side Switch goes past

        /// <summary>The height of the hips and the lean, the two feet, the open left hand, then the right one with the angle of the rod. ahead: how far the hips go out over the feet.</summary>
        static Pose P(float hip, float lean, float front, float back, float nx, float ny, float fx, float fy, float blade, float ahead = 0f) =>
            new Pose().Hip(ahead, hip, lean * 0.3f).Chest(lean * 0.7f).Head(lean * -0.8f).Feet(front, back).HandN(nx, ny, 40f).HandF(fx, fy).Blade(blade);

        /// <summary>The stance: on the balls of his feet, the rod out at the foe's eyes, the open hand by his breastbone.</summary>
        static Pose Rest() => P(-0.08f, -15, 0.57f, -0.5f, 0.25f, 1.08f, 0.3f, 1.03f, 23);

        public HibariMoves(KatanaMoves family) : base(family)
        {
            _arts = family.arts;
            counterSlash = null;        // a catch here is answered by the bind

            // ===================== THE STRING (Weapon) =====================
            // 1: from behind his ear down on the wrist, the front foot under it
            check = new MoveDef("hibari.check", "Wrist Check", 19)
                .Key(3, P(0.05f, 8, 0.79f, -0.62f, 0.35f, 0.86f, -0.22f, 1.46f, 143))
                .Key(5, P(-0.09f, -6, 0.68f, -0.72f, 0.22f, 0.92f, 0.29f, 1.38f, 76))
                .Key(6, P(-0.19f, -19, 0.59f, -0.77f, 0.3f, 0.83f, 0.86f, 0.88f, -2), Ease.OutQuad)
                .Key(7, P(-0.19f, -23, 0.58f, -0.8f, 0.38f, 0.83f, 0.48f, 0.79f, -23), Ease.Linear)
                .Key(8, P(-0.11f, -21, 0.58f, -0.83f, 0.4f, 0.97f, 0.34f, 1.15f, -6))
                .Key(12, P(-0.02f, -16, 0.59f, -0.76f, 0.52f, 0.8f, -0.04f, 1.24f, 10))
                .Key(19, Rest(), Ease.InOutQuad)
                .Hit(6, 7, Rod, 4, HitLevel.Mid, new Vector2(0.4f, 0f), stun: 18, hitstop: 4, shake: 0.06f, radius: 0.1f)
                .Vector(StrikeVector.Mid).Segment(Fork, 1f).Fx(4, 9, FxKind.TrailBlade).Sword().CancelOnHit(9).Cancel(11);

            // 2: the back foot goes past the front one, and the rod straight out from under his arm
            thrust = new MoveDef("hibari.thrust", "Rib Thrust", 21)
                .Key(3, P(0.11f, 9, -0.21f, 0.55f, 0.68f, 1.44f, -0.49f, 0.75f, 6).FootF(0.55f, 0.26f, -20f))
                .Key(5, P(-0.04f, -1, -0.61f, 0.68f, 0.32f, 1.13f, 0.33f, 0.96f, 7))
                .Key(6, P(-0.19f, -6, -0.76f, 0.53f, 0.05f, 0.84f, 0.73f, 0.92f, 1, 0.03f), Ease.OutQuad)
                .Key(7, P(-0.18f, -11, -0.78f, 0.49f, -0.08f, 0.78f, 0.8f, 0.73f, -1, 0.05f), Ease.Linear)
                .Key(8, P(-0.08f, -12, -0.76f, 0.51f, 0.09f, 0.93f, 0.44f, 0.78f, 8))
                .Key(13, P(-0.03f, -11, -0.69f, 0.57f, 0.22f, 1.01f, 0.18f, 0.87f, 21))
                .Key(21, Rest(), Ease.InOutQuad)
                .Hit(6, 7, Rod, 6, HitLevel.Mid, new Vector2(0.5f, 0f), stun: 20, hitstop: 4, shake: 0.08f, radius: 0.1f)
                .Vector(StrikeVector.Thrust).Segment(Fork, 1f).Fx(4, 9, FxKind.TrailBlade).Sword().CancelOnHit(9).Cancel(11);

            // 3: round on that foot, and all of his back opens behind the rod
            backhand = new MoveDef("hibari.backhand", "Backhand", 30)
                .Key(4, P(0.11f, -15, 0.18f, -0.51f, 0.48f, 1.41f, -0.74f, 1.27f, 152))
                .Key(7, P(-0.02f, -8, -0.07f, 0.09f, -0.67f, 0.96f, 0.19f, 0.44f, 84))
                .Key(9, P(-0.18f, 0, -0.32f, 0.36f, -0.6f, 0.66f, 0.81f, 1.15f, -2), Ease.OutQuad)
                .Key(10, P(-0.19f, 4, -0.43f, 0.44f, -0.59f, 0.64f, 0.37f, 1.38f, 14), Ease.Linear)
                .Key(11, P(-0.15f, 5, -0.53f, 0.44f, -0.59f, 0.62f, 0.09f, 1.55f, 56), Ease.Linear)
                .Key(12, P(-0.05f, 10, -0.66f, 0.39f, -0.44f, 0.56f, -0.37f, 1.54f, 111))
                .Key(17, P(0.02f, 15, -0.74f, 0.32f, 0.16f, 0.59f, -0.74f, 1.04f, 109))
                .Key(23, P(0.06f, 12, -0.55f, 0.17f, 0.49f, 0.85f, -0.45f, 0.69f, 94))
                .Key(30, Rest(), Ease.InOutQuad)
                .Hit(9, 11, Rod, 10, HitLevel.Mid, new Vector2(2.4f, 0.4f), stun: 28, hitstop: 6, shake: 0.2f, heavy: true, radius: 0.12f, postureMul: 1.25f)
                .Vector(StrikeVector.Mid).Segment(Fork, 1f).Fx(7, 13, FxKind.TrailBlade).Fx(9, 9, FxKind.Dust).Sword().CancelOnHit(14).Cancel(17);

            // ===================== WEAPON AND A DIRECTION =====================
            // forward: two strides in one, and the arm is straight as the second lands
            lunge = new MoveDef("hibari.lunge", "Long Step Thrust", 30)
                .Key(3, P(0.16f, 6, 0.12f, -0.28f, -0.17f, 1.22f, -0.28f, 1.23f, 15).FootF(-0.28f, 0.25f, -20f))
                .Key(6, P(0.06f, 0, -0.42f, 0.4f, -0.4f, 1.2f, -0.31f, 1.31f, 7).FootF(0.4f, 0.29f, -20f))
                .Key(8, P(-0.13f, -10, -0.76f, 0.51f, -0.61f, 0.67f, 0.32f, 1.1f, -2))
                .Key(9, P(-0.24f, -14, -0.85f, 0.48f, -0.59f, 0.59f, 0.54f, 0.92f, 1), Ease.OutQuad)
                .Key(10, P(-0.22f, -19, -0.9f, 0.37f, -0.49f, 0.6f, 0.8f, 0.63f, -3, 0.03f).FootN(-0.9f, 0.31f, -20f), Ease.Linear)
                .Key(11, P(-0.16f, -20, -0.86f, 0.3f, -0.46f, 0.64f, 0.49f, 0.81f, 2).FootN(-0.86f, 0.33f, -20f))
                .Key(15, P(-0.13f, -20, -0.83f, 0.29f, -0.44f, 0.66f, 0.42f, 0.83f, 6).FootN(-0.83f, 0.34f, -20f))
                .Key(21, P(-0.09f, -19, -0.73f, 0.25f, -0.42f, 0.7f, 0.31f, 0.87f, 14).FootN(-0.73f, 0.35f, -20f))
                .Key(30, Rest(), Ease.InOutQuad)
                .Hit(9, 10, Rod, 8, HitLevel.Mid, new Vector2(0.9f, 0f), stun: 26, hitstop: 5, shake: 0.14f, heavy: true, radius: 0.11f, postureMul: 1.15f)
                .Vector(StrikeVector.Thrust).Segment(Fork, 1f).Fx(3, 8, FxKind.AfterImage).Fx(7, 13, FxKind.TrailBlade).Fx(4, 4, FxKind.Dust).Fx(9, 9, FxKind.Dust).Sword().CancelOnHit(12).Cancel(15);

            // forward, and again: as high as he can reach, and down on one knee with it
            gavel = new MoveDef("hibari.gavel", "Gavel", 30)
                .Key(4, P(0.06f, 6, 0.62f, -0.61f, 0.18f, 0.9f, -0.02f, 1.75f, 121))
                .Key(7, P(-0.15f, -13, 0.6f, -0.54f, 0.45f, 0.85f, 0.33f, 1.48f, 80))
                .Key(9, P(-0.37f, -31, 0.55f, -0.59f, 0.26f, 0.66f, 0.59f, 0.79f, 4), Ease.OutQuad)
                .Key(10, P(-0.43f, -35, 0.63f, -0.51f, -0.05f, 1.14f, 0.53f, 0.04f, -23, 0.07f), Ease.Linear)
                .Key(11, P(-0.43f, -42, 0.69f, -0.43f, -0.31f, 1.32f, 0.36f, -0.07f, -20), Ease.Linear)
                .Key(14, P(-0.41f, -38, 0.72f, -0.39f, -0.08f, 1.25f, 0.4f, -0.05f, -22))
                .Key(22, P(-0.11f, -17, 0.69f, -0.59f, 0.37f, 0.95f, 0, 0.84f, 7))
                .Key(30, Rest(), Ease.InOutQuad)
                .Hit(9, 11, Rod, 9, HitLevel.Overhead, new Vector2(0.6f, -4f), stun: 26, hitstop: 6, shake: 0.22f, knockdown: true, heavy: true, radius: 0.13f, postureMul: 1.3f)
                .Vector(StrikeVector.HighOverhead).Segment(Fork, 1f).Fx(7, 13, FxKind.TrailBlade).Fx(11, 11, FxKind.Dust).Sword().CancelOnHit(14).Cancel(17);

            // down: a knee on the deck, and the end of the rod across his ankles
            tap = new MoveDef("hibari.tap", "Ankle Tap", 23)
                .Key(3, P(-0.28f, -21, 0.51f, -0.37f, 0.66f, 0.52f, -0.22f, 0.89f, 99))
                .Key(6, P(-0.24f, -22, 0.7f, -0.49f, -0.01f, 0.73f, 0.15f, 0.96f, 85))
                .Key(8, P(-0.32f, -25, 0.67f, -0.59f, -0.49f, 0.57f, 0.66f, 0.32f, -26, 0.05f), Ease.OutQuad)
                .Key(9, P(-0.35f, -25, 0.61f, -0.63f, -0.54f, 0.55f, 0.24f, 0.52f, -37), Ease.Linear)
                .Key(10, P(-0.37f, -33, 0.63f, -0.67f, -0.37f, 0.4f, 0.15f, 0.6f, -18))
                .Key(16, P(-0.4f, -32, 0.73f, -0.58f, 0.38f, 0.25f, 0.15f, 0.52f, 18))
                .Key(23, Rest(), Ease.InOutQuad)
                .Hit(8, 9, Rod, 5, HitLevel.Low, new Vector2(0.3f, 0f), stun: 22, hitstop: 4, shake: 0.08f, otg: true, radius: 0.12f)
                .Vector(StrikeVector.Low).Segment(Fork, 1f).Fx(6, 11, FxKind.TrailBlade).Fx(8, 8, FxKind.Dust).Sword().CancelOnHit(11).Cancel(13);

            // up: from behind his knee, under the guard and past his own head
            scoop = new MoveDef("hibari.scoop", "Scoop Under the Guard", 29)
                .Key(3, P(-0.17f, -21, 0.51f, -0.3f, 0.5f, 0.62f, -0.38f, 0.53f, -58))
                .Key(6, P(-0.15f, -16, 0.44f, -0.36f, 0.08f, 0.8f, 0.18f, 0.34f, -54))
                .Key(8, P(-0.18f, 0, 0.25f, -0.62f, -0.49f, 0.61f, 0.83f, 0.89f, 11, 0.08f), Ease.OutQuad)
                .Key(9, P(-0.08f, 5, 0.26f, -0.57f, -0.67f, 0.72f, 0.43f, 1.47f, 51), Ease.Linear)
                .Key(10, P(-0.04f, 9, 0.28f, -0.54f, -0.75f, 0.79f, 0.23f, 1.63f, 74), Ease.Linear)
                .Key(13, P(-0.02f, 10, 0.32f, -0.5f, -0.8f, 0.87f, 0.2f, 1.67f, 81))
                .Key(21, P(0.03f, -9, 0.47f, -0.33f, -0.14f, 0.76f, 0.22f, 1.15f, 22))
                .Key(29, Rest(), Ease.InOutQuad)
                .Hit(8, 10, Rod, 8, HitLevel.Mid, new Vector2(0.6f, 6.6f), stun: 28, hitstop: 6, shake: 0.2f, launch: true, otg: true, heavy: true, radius: 0.12f, postureMul: 1.2f)
                .Vector(StrikeVector.Upward).Segment(Fork, 1f).Fx(6, 12, FxKind.TrailBlade).Fx(8, 8, FxKind.Dust).Sword().CancelOnHit(13).Cancel(16).JumpCancel(12);

            // ===================== THE CATCH =====================
            // back: out of it with his trunk, and the open fork where the blow is coming
            fork = new MoveDef(CatchId, "Fork Catch", 32)
                .Key(2, P(-0.15f, 1, 0.56f, 0.07f, -0.32f, 1.05f, 0.22f, 0.9f, 51))
                .Key(5, P(-0.12f, 19, 0.53f, 0.38f, -0.48f, 0.93f, 0.26f, 1.07f, 80))
                .Key(10, P(-0.08f, 23, 0.47f, 0.4f, -0.48f, 0.99f, 0.28f, 1.16f, 81))
                .Key(16, P(-0.04f, 25, 0.41f, 0.43f, -0.47f, 1.07f, 0.29f, 1.25f, 80))
                .Key(22, P(0.01f, 27, 0.35f, 0.45f, -0.37f, 1.2f, 0.29f, 1.32f, 79))
                .Key(32, Rest(), Ease.InOutQuad)
                .Fx(2, 2, FxKind.Glint).Sword().Cancel(21);
            (fork.counterFrom, fork.counterTo, fork.counterFrontOnly) = (2, 20, true);
            fork.counterWhen = Takes;

            // what the fork has, he wrenches over and down
            _bound = new HitWindow
            {
                points = Rod, dmg = 6, level = HitLevel.Mid, kb = new Vector2(0.01f, 0f), stun = 34, hitstop = 7, shake = 0.2f, heavy = true, sword = true, radius = 0.12f, postureMul = 1.5f, unguardable = true,
                bladeFrom = Fork, strikeVector = StrikeVector.Mid,
            };
            bind = new MoveDef(BindId, "Fork Bind", 20)
                .Key(2, P(-0.05f, 26, 0.42f, 0.42f, -0.47f, 1.05f, 0.28f, 1.24f, 79))
                .Key(5, P(-0.1f, 5, 0.41f, 0.4f, -0.24f, 0.91f, 0.71f, 0.92f, 51))
                .Key(8, P(-0.23f, -26, 0.39f, -0.82f, -0.32f, 0.5f, 0.32f, 0.6f, -3))
                .Key(12, P(-0.21f, -34, 0.34f, -0.85f, -0.43f, 0.57f, 0.07f, 0.63f, -32))
                .Key(20, Rest(), Ease.InOutQuad)
                .Step(1, Bite)
                .Invuln(0, 8).Sword().Cancel(5);
            fork.counterAnswer = bind;

            // under his arm, round to face him, and the thrust that was waiting
            turn = new MoveDef(TurnId, "Side Switch", 30)
                .Key(2, P(0.05f, -40, 0.53f, -0.44f, -0.15f, 1.17f, 0.37f, 1.12f, 8))
                .Key(5, P(0.02f, -39, 0.41f, -0.23f, 0.38f, 0.59f, 0.23f, 1.07f, 7))
                .Key(6, P(0.02f, -39, 0.41f, -0.23f, 0.38f, 0.59f, 0.23f, 1.07f, 7))
                .Key(8, P(-0.04f, -14, 0.39f, -0.6f, 0.28f, 1.1f, 0.22f, 1.17f, 14))
                .Key(10, P(-0.16f, -18, 0.28f, -0.69f, 0.25f, 0.94f, 0.57f, 0.92f, 2), Ease.OutQuad)
                .Key(11, P(-0.16f, -19, 0.28f, -0.69f, 0.25f, 0.92f, 0.6f, 0.93f, 0), Ease.Linear)
                .Key(12, P(-0.13f, -20, 0.29f, -0.67f, 0.26f, 0.94f, 0.6f, 0.97f, 0), Ease.Linear)
                .Key(18, P(0.05f, -17, 0.36f, -0.56f, 0.38f, 1.05f, 0.19f, 1.21f, 14))
                .Key(30, Rest(), Ease.InOutQuad)
                .Step(0, Spend)
                .Vault(1, TurnFrame, past: 0.95f, height: 0f, room: 0.75f, margin: 0.5f)
                .Step(1, f => _passing = f.opponent)
                .Step(TurnFrame, FacePassed)
                .Hit(10, 12, Rod, 11, HitLevel.Mid, new Vector2(2f, 0.4f), stun: 30, hitstop: 7, shake: 0.24f, heavy: true, radius: 0.13f, postureMul: 1.4f)
                .Vector(StrikeVector.Thrust).Segment(Fork, 1f)
                .Invuln(1, 9).NoPush(1, 9)
                .Fx(1, 6, FxKind.AfterImage).Fx(1, 1, FxKind.Dust).Fx(7, 7, FxKind.Dust).Fx(8, 14, FxKind.TrailBlade).Sword().CancelOnHit(14).Cancel(18);

            // ===================== THE SPECIAL =====================
            // once round and off the deck: the heel takes him up, and the rod comes down on him from over both their heads
            skylark = new MoveDef(SkylarkId, "Skylark", 38) { meterCost = SkylarkCost }
                .Key(4, P(0.37f, 12, -0.27f, -0.48f, 0.01f, 0.95f, -0.36f, 1.71f, 58).FootF(-0.48f, 1.18f, -20f))
                .Key(6, P(0.43f, 9, -0.39f, 0.29f, 0.03f, 1.04f, -0.33f, 1.81f, 83).FootN(-0.39f, 0.29f, -20f).FootF(0.29f, 1.39f, -20f))
                .Key(8, P(0.39f, 9, -0.59f, 1, -0.1f, 1.07f, -0.52f, 1.77f, 141, 0.53f).FootN(-0.59f, 0.41f, -20f).FootF(1.36f, 0.82f, 100f), Ease.OutQuad)
                .Key(9, P(0.36f, 9, -0.62f, 1, -0.14f, 1.02f, -0.5f, 1.76f, 144, 0.59f).FootN(-0.62f, 0.45f, -20f).FootF(1.29f, 0.57f, 100f), Ease.Linear)
                .Key(10, P(0.31f, 11, -0.55f, 0.8f, -0.33f, 0.92f, -0.45f, 1.76f, 141, 0.6f).FootN(-0.55f, 0.53f, -20f).FootF(0.96f, 0.19f, 100f), Ease.Linear)
                .Key(13, P(0.6f, 14, 0.15f, -0.08f, -0.47f, 1.69f, 0.09f, 2.08f, 117).FootN(0.15f, 0.82f, -20f).FootF(-0.08f, 0.55f, -20f))
                .Key(16, P(0.32f, 11, 0.43f, -0.14f, -0.1f, 1.5f, 0.27f, 1.55f, 112).FootN(0.43f, 0.52f, -20f).FootF(-0.14f, 0.54f, -20f))
                .Key(18, P(0.07f, -5, 0.38f, -0.18f, 0.27f, 1.33f, 0.34f, 1.03f, 51).FootN(0.38f, 0.38f, -20f).FootF(-0.18f, 0.42f, -20f))
                .Key(19, P(-0.05f, -13, 0.35f, -0.21f, 0.4f, 1.15f, 0.39f, 0.55f, 14).FootN(0.35f, 0.32f, -20f).FootF(-0.21f, 0.37f, -20f), Ease.OutQuad)
                .Key(20, P(-0.3f, -17, 0.33f, -0.29f, 0.7f, 0.66f, 0.23f, 0.21f, -31).FootF(-0.29f, 0.29f, -20f), Ease.Linear)
                .Key(21, P(-0.41f, -25, 0.33f, -0.32f, 0.57f, 0.33f, 0.13f, 0.06f, -28), Ease.Linear)
                .Key(22, P(-0.4f, -26, 0.31f, -0.33f, 0.54f, 0.34f, 0.12f, 0.06f, -28))
                .Key(26, P(-0.33f, -18, 0.29f, -0.36f, 0.44f, 0.32f, 0.12f, 0.16f, -37))
                .Key(31, P(0.04f, -12, 0.45f, -0.6f, 0.23f, 0.69f, -0.08f, 0.8f, 15))
                .Key(38, Rest(), Ease.InOutQuad)
                .Hit(8, 10, Boot, 7, HitLevel.Mid, new Vector2(0.5f, 5.2f), stun: 30, hitstop: 6, shake: 0.18f, launch: true, heavy: true, radius: 0.16f)
                .Hit(19, 21, Rod, 13, HitLevel.Overhead, new Vector2(2.6f, -8f), stun: 28, hitstop: 8, shake: 0.34f, knockdown: true, heavy: true, otg: true, radius: 0.17f, postureMul: 1.5f)
                .Vector(StrikeVector.HighOverhead).Segment(Fork, 1f)
                .Invuln(3, 9)
                .Fx(3, 9, FxKind.AfterImage).Fx(12, 18, FxKind.AfterImage).Fx(6, 12, FxKind.TrailFootF).Fx(16, 24, FxKind.TrailBlade).Fx(4, 4, FxKind.Dust).Fx(20, 20, FxKind.Shockwave).Sword()
                .CancelOnHit(24).Cancel(28);
            skylark.hits[1].bounce = true;

            // ===================== IN THE AIR =====================
            // the fist from behind his ear like a hammer, the butt of the rod first
            drop = new MoveDef("hibari.drop", "Descending Butt Strike", 30)
                .Key(4, P(-0.21f, 23, -0.57f, -0.71f, -0.14f, 1.51f, -0.2f, 1.45f, 151).FootF(-0.71f, 0.31f, -20f))
                .Key(7, P(0.04f, -5, 0.16f, -0.64f, 0.41f, 1.49f, 0.33f, 1.55f, 161).FootF(-0.64f, 0.54f, -20f))
                .Key(8, P(0.05f, -13, 0.53f, -0.44f, 0.75f, 1.07f, 0.51f, 1.28f, 161).FootF(-0.44f, 0.3f, -20f), Ease.OutQuad)
                .Key(12, P(0.03f, -16, 0.64f, -0.25f, 0.61f, 0.83f, 0.51f, 1.07f, 157), Ease.Linear)
                .Key(18, P(0.05f, -24, 0.73f, 0.02f, 0.43f, 0.67f, 0.51f, 0.64f, 137), Ease.Linear)
                .Key(19, P(0.04f, -26, 0.74f, 0.06f, 0.41f, 0.65f, 0.46f, 0.61f, 131))
                .Key(30, Rest(), Ease.InOutQuad)
                .Hit(8, 18, Butt, 9, HitLevel.Overhead, new Vector2(1f, -2.4f), stun: 24, hitstop: 6, shake: 0.18f, heavy: true, radius: 0.15f)
                .Vector(StrikeVector.HighOverhead).Fx(6, 18, FxKind.TrailFist).Sword().Air();
            swat = new MoveDef("hibari.swat", "Hammer Fist", 18)
                .Key(2, P(0.11f, 8, 0.31f, 0.2f, 0.22f, 1.3f, 0.17f, 1.6f, 90))
                .Key(4, P(0.13f, 0, 0, 0.26f, 0.14f, 1.27f, 0.34f, 1.74f, 90).FootF(0.26f, 0.35f, -20f))
                .Key(5, P(0.12f, -8, -0.04f, 0.3f, 0.1f, 1.27f, 0.84f, 1.35f, 60).FootF(0.3f, 0.38f, -20f), Ease.OutQuad)
                .Key(7, P(0.12f, -8, -0.05f, 0.31f, 0.08f, 1.28f, 0.72f, 1.25f, 45, 0.03f).FootF(0.31f, 0.37f, -20f), Ease.Linear)
                .Key(9, P(0.12f, -8, -0.04f, 0.32f, 0.07f, 1.28f, 0.81f, 1.12f, 29, 0.03f).FootF(0.32f, 0.37f, -20f), Ease.Linear)
                .Key(12, P(0.14f, -10, -0.01f, 0.33f, 0.05f, 1.3f, 0.75f, 1.01f, 14, 0.04f).FootF(0.33f, 0.38f, -20f), Ease.Linear)
                .Key(14, P(0.15f, -11, 0.01f, 0.33f, 0.05f, 1.32f, 0.74f, 0.99f, 11, 0.06f).FootF(0.33f, 0.38f, -20f), Ease.Linear)
                .Key(15, P(0.17f, -14, 0.03f, 0.34f, 0.07f, 1.33f, 0.75f, 0.98f, 6).FootF(0.34f, 0.38f, -20f))
                .Key(18, Rest(), Ease.InOutQuad)
                .Hit(5, 14, Butt, 4, HitLevel.Overhead, new Vector2(0.7f, 0f), stun: 18, hitstop: 4, shake: 0.07f, radius: 0.15f)
                .Fx(3, 15, FxKind.TrailFist).Sword().Air();
            airKick = new MoveDef("hibari.airKick", "Flying Kick", 26)
                .Key(3, P(-0.39f, 43, 0.15f, 0.4f, -0.28f, 0.59f, 0.53f, 0.61f, 94).FootF(0.4f, 0.48f, -20f))
                .Key(5, P(-0.39f, 49, 0.21f, 0.32f, -0.29f, 0.57f, 0.5f, 0.6f, 95).FootF(0.32f, 0.41f, -20f))
                .Key(6, P(0.05f, 63, -0.21f, 0.73f, -0.3f, 1.04f, 0.11f, 1.03f, 128, 0.23f).FootF(1.13f, 0.69f, 100f), Ease.OutQuad)
                .Key(8, P(0.08f, 64, -0.23f, 0.75f, -0.31f, 1.07f, 0.11f, 1.05f, 128, 0.24f).FootF(1.13f, 0.75f, 100f), Ease.Linear)
                .Key(11, P(0.12f, 65, -0.28f, 0.77f, -0.31f, 1.12f, 0.09f, 1.09f, 127, 0.26f).FootF(1.14f, 0.84f, 100f), Ease.Linear)
                .Key(15, P(0.2f, 68, -0.36f, 0.78f, -0.31f, 1.18f, 0.06f, 1.16f, 124, 0.28f).FootF(1.21f, 1.03f, 100f), Ease.Linear)
                .Key(16, P(0.23f, 69, -0.39f, 0.79f, -0.23f, 1.13f, 0.04f, 1.21f, 121).FootF(0.79f, 1.19f, -20f))
                .Key(20, P(-0.28f, -68, 0.59f, -0.69f, 0.32f, 0.69f, 0.43f, 0.61f, 71))
                .Key(26, Rest(), Ease.InOutQuad)
                .Hit(6, 15, Boot, 5, HitLevel.Overhead, new Vector2(1f, 0f), stun: 20, hitstop: 5, shake: 0.1f, radius: 0.14f)
                .Fx(4, 16, FxKind.TrailFootF).Air();

            // ===================== THE HANDS (Punch) =====================
            // the open left hand in his face
            palm = new MoveDef("hibari.palm", "Palm Check", 15)
                .Key(2, P(0.09f, -8, 0.57f, -0.56f, 0.43f, 0.92f, -0.08f, 1.07f, 19))
                .Key(4, P(-0.03f, -9, 0.48f, -0.69f, 0.65f, 0.77f, -0.24f, 1, 12))
                .Key(5, P(-0.16f, -16, 0.36f, -0.81f, 0.83f, 0.83f, -0.54f, 0.81f, 0, 0.2f), Ease.OutQuad)
                .Key(6, P(-0.18f, -17, 0.34f, -0.83f, 0.84f, 0.82f, -0.55f, 0.78f, -4, 0.21f), Ease.Linear)
                .Key(7, P(-0.1f, -14, 0.44f, -0.74f, 0.85f, 0.87f, -0.54f, 0.78f, 10))
                .Key(10, P(-0.02f, -13, 0.5f, -0.67f, 0.85f, 0.98f, -0.41f, 0.79f, 19))
                .Key(15, Rest(), Ease.InOutQuad)
                .Hit(5, 6, Palm, 3, HitLevel.High, new Vector2(0.3f, 0f), stun: 16, hitstop: 4, shake: 0.05f, radius: 0.11f)
                .Vector(StrikeVector.Thrust).Fx(4, 8, FxKind.TrailFist).CancelOnHit(8).Cancel(9);

            // the rod turned back along his arm, and its butt between the eyes
            butt = new MoveDef("hibari.butt", "Butt Strike", 18)
                .Key(3, P(0.11f, 9, 0.32f, -0.48f, 0.52f, 1.18f, -0.25f, 1.55f, 153))
                .Key(5, P(-0.08f, 6, 0.25f, -0.55f, -0.12f, 0.97f, 0.09f, 1.06f, 173))
                .Key(6, P(-0.22f, -1, 0.22f, -0.58f, -0.39f, 0.92f, 0.66f, 1.01f, -179, 0.03f), Ease.OutQuad)
                .Key(7, P(-0.23f, -6, 0.22f, -0.58f, -0.68f, 0.86f, 0.78f, 0.97f, -177), Ease.Linear)
                .Key(8, P(-0.2f, -9, 0.24f, -0.56f, -0.37f, 0.96f, -0.11f, 1.1f, 119))
                .Key(12, P(0.05f, -12, 0.31f, -0.49f, 0, 1.01f, 0.29f, 1.15f, 34))
                .Key(18, Rest(), Ease.InOutQuad)
                .Hit(6, 7, Butt, 4, HitLevel.High, new Vector2(0.4f, 0f), stun: 18, hitstop: 4, shake: 0.08f, radius: 0.14f)
                .Vector(StrikeVector.Thrust).Fx(4, 9, FxKind.TrailFist).Sword().CancelOnHit(9).Cancel(11);

            // forward: both hands on the rod, upright, and all of his weight behind it
            bar = new MoveDef("hibari.bar", "Bar Shove", 22)
                .Key(3, P(0.12f, 25, 0.52f, -0.38f, -0.3f, 1.69f, -0.36f, 1.68f, 84))
                .Key(5, P(0.1f, 32, 0.53f, -0.35f, -0.41f, 1.63f, -0.49f, 1.59f, 94))
                .Key(7, P(-0.15f, -28, 0.42f, -0.43f, 0.78f, 0.85f, 0.6f, 0.92f, 89), Ease.OutQuad)
                .Key(8, P(-0.15f, -39, 0.33f, -0.55f, 0.88f, 0.8f, 0.68f, 0.89f, 87), Ease.Linear)
                .Key(9, P(-0.09f, -32, 0.4f, -0.5f, 0.82f, 0.87f, 0.65f, 1, 61))
                .Key(14, P(-0.01f, -16, 0.38f, -0.52f, 0.63f, 0.81f, 0.18f, 1.01f, 33))
                .Key(22, Rest(), Ease.InOutQuad)
                .Hit(7, 8, Butt, 5, HitLevel.Mid, new Vector2(1f, 0f), stun: 22, hitstop: 5, shake: 0.12f, radius: 0.16f, postureMul: 1.3f)
                .Vector(StrikeVector.Thrust).Fx(5, 10, FxKind.TrailFist).Sword().CancelOnHit(10).Cancel(12);

            // down: the same hand from under his guard, off a deep knee
            low = new MoveDef("hibari.low", "Low Palm", 16)
                .Key(3, P(-0.1f, -27, 0.47f, -0.44f, -0.5f, 0.8f, -0.06f, 0.73f, 11))
                .Key(5, P(-0.17f, -20, 0.3f, -0.55f, -0.03f, 0.32f, -0.06f, 0.85f, 8))
                .Key(6, P(-0.23f, -17, 0.14f, -0.68f, 0.51f, 0.35f, -0.3f, 0.8f, 5, 0.24f), Ease.OutQuad)
                .Key(7, P(-0.21f, -17, 0.11f, -0.71f, 0.73f, 0.68f, -0.39f, 0.91f, 5, 0.18f), Ease.Linear)
                .Key(8, P(-0.07f, -19, 0.15f, -0.73f, -0.23f, 1.27f, -0.51f, 0.75f, 9))
                .Key(11, P(0.12f, -9, 0.37f, -0.47f, 0.64f, 0.94f, -0.52f, 0.86f, 16))
                .Key(16, Rest(), Ease.InOutQuad)
                .Hit(6, 7, Palm, 3, HitLevel.Mid, new Vector2(0.3f, 0f), stun: 18, hitstop: 4, shake: 0.05f, radius: 0.13f)
                .Vector(StrikeVector.Thrust).Fx(4, 9, FxKind.TrailFist).CancelOnHit(9).Cancel(10);

            // ===================== THE LEGS (Kick) =====================
            shin = new MoveDef("hibari.shin", "Shin Kick", 19)
                .Key(3, P(0.15f, 19, 0.14f, -0.34f, -0.06f, 1.09f, 0.65f, 1.23f, 37).FootF(-0.34f, 0.59f, -20f))
                .Key(5, P(0.1f, 24, 0.02f, 0.46f, 0.15f, 1.06f, 0.44f, 1.12f, 53).FootF(0.46f, 0.81f, -20f))
                .Key(6, P(0, 29, -0.07f, 0.98f, 0.07f, 1, 0.1f, 1.1f, 63, 0.51f).FootF(1.33f, 0.38f, 100f), Ease.OutQuad)
                .Key(7, P(-0.01f, 36, -0.09f, 0.98f, 0, 0.93f, 0.04f, 1.12f, 63, 0.51f).FootF(1.32f, 0.35f, 100f), Ease.Linear)
                .Key(8, P(0.07f, 28, 0.06f, 0.35f, 0.23f, 0.86f, 0.4f, 1.26f, 40).FootF(0.35f, 0.4f, -20f))
                .Key(12, P(0.05f, 5, 0.26f, -0.17f, 0.13f, 1.08f, 0.26f, 1.17f, 29))
                .Key(19, Rest(), Ease.InOutQuad)
                .Hit(6, 7, Boot, 3, HitLevel.Mid, new Vector2(0.4f, 0f), stun: 18, hitstop: 4, shake: 0.08f, radius: 0.14f)
                .Fx(4, 9, FxKind.TrailFootF).CancelOnHit(9).Cancel(11);

            temple = new MoveDef("hibari.temple", "Temple Kick", 23)
                .Key(3, P(0.17f, 2, 0.29f, -0.27f, 0.59f, 0.96f, -0.07f, 1.15f, 14))
                .Key(5, P(0.17f, 13, 0.3f, -0.23f, 0.42f, 1.02f, -0.15f, 1.19f, 10).FootN(0.3f, 0.26f, -20f))
                .Key(7, P(0.1f, 53, 0.82f, -0.4f, 0.28f, 1.25f, -0.4f, 0.68f, -3, 0.44f).FootN(1.1f, 1.71f, 100f), Ease.OutQuad)
                .Key(8, P(0.1f, 57, 0.91f, -0.42f, 0.27f, 1.37f, -0.42f, 0.69f, -7, 0.58f).FootN(1.14f, 1.78f, 100f), Ease.Linear)
                .Key(9, P(0.14f, 48, 0.43f, -0.33f, 0.42f, 1.09f, -0.21f, 1.01f, 14).FootN(0.43f, 0.81f, -20f))
                .Key(14, P(0.12f, -7, 0.24f, -0.34f, 0.19f, 1.22f, 0.06f, 1.24f, 20))
                .Key(23, Rest(), Ease.InOutQuad)
                .Hit(7, 8, LeadBoot, 5, HitLevel.High, new Vector2(1.1f, 0f), stun: 22, hitstop: 5, shake: 0.12f, radius: 0.14f)
                .Fx(5, 10, FxKind.TrailFootN).CancelOnHit(10).Cancel(12);

            shove = new MoveDef("hibari.shove", "Shove Kick", 22)
                .Key(4, P(0.22f, 25, 0.29f, 0.56f, 0.09f, 1.29f, 0.02f, 1.14f, 32).FootF(0.56f, 0.94f, -20f))
                .Key(7, P(-0.02f, 37, 0.16f, 0.9f, 0.04f, 1.14f, -0.12f, 0.66f, 41, 0.6f).FootF(1.17f, 1.72f, 100f), Ease.OutQuad)
                .Key(8, P(-0.02f, 37, 0.15f, 0.99f, 0.04f, 1.09f, -0.12f, 0.65f, 40, 0.6f).FootF(1.34f, 1.49f, 100f), Ease.Linear)
                .Key(9, P(0.07f, 27, 0.19f, 0.33f, 0.05f, 1.05f, 0.18f, 0.73f, 30))
                .Key(14, P(0.13f, 10, 0.33f, -0.47f, 0.49f, 1.02f, 0.16f, 1.17f, 24))
                .Key(22, Rest(), Ease.InOutQuad)
                .Hit(7, 8, Boot, 4, HitLevel.Mid, new Vector2(1.6f, 0f), stun: 20, hitstop: 5, shake: 0.12f, radius: 0.14f)
                .Fx(5, 10, FxKind.TrailFootF).CancelOnHit(10).Cancel(13);

            // back: his boot in the foe's ribs, and he is gone
            part = new MoveDef("hibari.part", "Parting Kick", 30)
                .Key(4, P(-0.06f, 12, 0.55f, 0.37f, -0.42f, 0.94f, 0.21f, 1.02f, 30))
                .Key(6, P(0.06f, 25, 0.39f, 0.43f, -0.43f, 1.15f, 0.29f, 1.35f, 34))
                .Key(8, P(0.1f, 33, -0.08f, 0.88f, -0.08f, 1.45f, 0.24f, 1.56f, 39, 0.6f).FootF(1.08f, 0.05f, 100f), Ease.OutQuad)
                .Key(9, P(0.1f, 31, -0.06f, 0.97f, -0.12f, 1.42f, 0.21f, 1.5f, 40, 0.57f).FootF(1.24f, 0.25f, 100f), Ease.Linear)
                .Key(10, P(0.09f, 26, 0.04f, 0.94f, -0.55f, 1.27f, 0.17f, 1.34f, 39, 0.49f).FootF(1.25f, 0.35f, 100f), Ease.Linear)
                .Key(14, P(0.12f, 9, 0.43f, -0.06f, -0.85f, 1.21f, 0.41f, 1.29f, 26).FootF(-0.06f, 0.31f, -20f))
                .Key(19, P(0.05f, -20, -0.04f, 0.05f, -0.12f, 0.73f, 0.27f, 0.66f, 22))
                .Key(25, P(0.08f, -14, 0.11f, -0.13f, -0.16f, 0.8f, 0.2f, 0.99f, 23))
                .Key(30, Rest(), Ease.InOutQuad)
                .Hit(8, 10, Boot, 4, HitLevel.Mid, new Vector2(0.8f, 0f), stun: 20, hitstop: 5, shake: 0.12f, radius: 0.15f)
                .Invuln(11, 18).Fx(6, 12, FxKind.TrailFootF).Fx(11, 18, FxKind.AfterImage).Fx(11, 11, FxKind.Dust).Cancel(20);

            reap = new MoveDef("hibari.reap", "Low Reap", 23)
                .Key(4, P(0.12f, -7, 0.4f, -0.16f, 0.51f, 0.86f, -0.73f, 1.15f, 43))
                .Key(6, P(0.06f, 0, 0.52f, -0.15f, 0.03f, 1.12f, -0.66f, 1.11f, 46))
                .Key(8, P(-0.08f, 20, 0.65f, -0.35f, -0.42f, 0.9f, -0.5f, 1.07f, 62, 0.41f).FootN(0.77f, -0.31f, 100f), Ease.OutQuad)
                .Key(9, P(-0.1f, 27, 0.65f, -0.41f, -0.41f, 0.71f, -0.36f, 1, 57, 0.4f).FootN(0.77f, -0.3f, 100f), Ease.Linear)
                .Key(10, P(-0.02f, 8, 0.55f, -0.29f, 0.42f, 0.66f, -0.46f, 0.63f, 37))
                .Key(15, P(0.07f, -19, 0.28f, -0.3f, 0.55f, 0.79f, 0.23f, 1.14f, 24))
                .Key(23, Rest(), Ease.InOutQuad)
                .Hit(8, 9, LeadBoot, 3, HitLevel.Low, new Vector2(0.4f, 3f), stun: 20, hitstop: 4, shake: 0.1f, knockdown: true, otg: true, radius: 0.14f)
                .Fx(6, 11, FxKind.TrailFootN).Fx(8, 8, FxKind.Dust).CancelOnHit(11).Cancel(13);

            // ===================== THE STEPS =====================
            Way(check, 2.4f, 8.3f, 16, 23.7f, 29.6f, 32, 33.4f, 33.4f, 33.4f, 33.5f, 26.8f, 26.8f, 20.1f, 16.8f, 12.7f, 7.7f, 3.5f, 1);
            Way(thrust, 3.3f, 11.7f, 22.5f, 33.3f, 41.7f, 45, 47.6f, 44.8f, 44.8f, 42.6f, 40.5f, 38.6f, 38.6f, 37.3f);
            Way(backhand, 1.5f, 5.7f, 11.7f, 18.8f, 26.2f, 33.3f, 39.3f, 43.5f, 45, 55.3f, 55, 59.7f, 59.7f, 62.5f, 65.5f, 67.3f, 67.3f, 68.7f, 69.7f, 70.2f);
            Way(lunge, 3.8f, 13.9f, 28.5f, 45.9f, 64.1f, 81.5f, 96.1f, 106.2f, 110, 110, 116.4f, 116.4f, 116.9f, 116.9f, 117.4f, 117.9f, 117.9f, 118.4f, 118.7f);
            Way(gavel, 1.2f, 4.4f, 9.1f, 14.6f, 20.4f, 25.9f, 30.6f, 33.8f, 35, 27, 19.7f, 16.5f, 16.5f, 15.6f, 15, 15.4f, 21.7f, 25.9f, 25.9f, 32.2f, 35.4f, 35.4f, 36.4f, 35.9f, 35.9f, 33.6f, 30.8f, 28.3f, 26.8f);
            Way(tap, 1.6f, 5.9f, 12, 19, 26, 32.1f, 36.4f, 38, 38, 38, 38, 38, 38, 38, 33.3f, 33.3f, 29.6f, 28.6f, 27.2f, 26, 25.3f);
            Way(scoop, 1.5f, 5.5f, 11.1f, 17.5f, 23.9f, 29.5f, 33.5f, 35, 35, 33.3f, 28.6f, 28.6f, 28.7f, 28.3f, 25, 25, 19.8f, 13.8f, 12.1f, 12.8f, 12.8f, 11.5f, 9.6f, 7.5f, 7.5f, 5.5f, 3.8f, 2.6f);
            Way(turn, 0, 0, 0, 0, 0, 0, 1.9f, 6, 10.1f, 12, 12.6f, 11, 5.3f, 5.3f, 5.3f, 5.5f, 5.5f, 4.7f, 2.9f, 2.9f, 0.4f, -0.8f, -1.2f, -1.8f, -1.8f, -2.2f, -2.3f, -2, -1.5f);
            Way(skylark, 0, 1.7f, 4.5f, 8, 12.3f, 17.3f, 22.6f, 28.3f, 34.2f, 40.2f, 46.1f, 51.8f, 57.1f, 62, 66.4f, 69.9f, 72.7f, 74.4f, 75, 75, 75, 75, 75, 75, 75, 75.5f, 77.6f, 80.1f, 80.1f, 74.8f, 59.4f, 59.4f, 62.1f, 59, 55.1f, 51.8f, 50);
            Way(palm, 3.3f, 11.3f, 20.7f, 28.7f, 32, 33.8f, 25.5f, 25.5f, 18.4f, 18.4f, 9.1f, 6.1f, 3.1f, 1.5f);
            Way(butt, 2.6f, 9.1f, 17.5f, 25.9f, 32.4f, 35, 34.5f, 33, 33, 30.3f, 24.1f, 25.4f, 26.1f, 26.1f, 25.9f, 25.9f, 26.3f);
            Way(bar, 2.5f, 8.9f, 17.7f, 27.3f, 36.1f, 42.5f, 45, 57.2f, 52, 52, 53.7f, 55, 54.7f, 54.7f, 53.9f, 53.1f, 52.3f, 52.3f, 51.6f, 51.5f, 51.9f);
            Way(low, 2.2f, 7.8f, 15, 22.2f, 27.8f, 30, 33.5f, 35.6f, 35.6f, 22.7f, 9.5f, 6.6f);
            Way(shin, 2.4f, 8.3f, 16, 23.7f, 29.6f, 32, 33.3f, 18.6f, 18.6f, 5.8f, -0.8f, -0.8f, -6.7f, -11.6f, -11.6f, -11.6f, -11.6f, -11.4f);
            Way(temple, 2.2f, 7.9f, 15.7f, 24.3f, 32.1f, 37.8f, 40, 42.3f, 33.2f, 33.2f, 29.5f, 22.3f, 22.3f, 15.8f, 7.9f, 3.3f, 3.3f, 0.1f, -2.9f, -5.9f, -8.2f, -9.4f);
            Way(shove, 1.8f, 6.3f, 12.6f, 19.4f, 25.7f, 30.2f, 32, 33.3f, 28.6f, 28.6f, 25.2f, 19.2f, 14.3f, 14.3f, 14.3f, 13.5f, 13.3f, 13.3f, 13.4f, 14.2f, 15.4f);
            Way(part, 0, 1.8f, 3.4f, 0.9f, 0.9f, -5.3f, 9.4f, 15, 15, 4.8f, -18.8f, -18.8f, -25.5f, -33.8f, -41.7f, -41.7f, -41.7f, -52.3f, -73.3f, -73.3f, -93.9f, -108.5f, -115.3f, -115.3f, -122.4f);
            Way(reap, 1.3f, 4.7f, 9.5f, 15, 20.5f, 25.3f, 28.7f, 30, 30.3f, 39.9f, 39.9f, 51.5f, 51.5f, 68.3f, 67.2f, 67.2f, 62.6f);

            // ===================== THE LINKS =====================
            // the three buttons weave: after any blow that met somebody each of them has something, and the rod is never far
            Links(check, s: thrust, p: butt, k: shin);
            Links(thrust, s: backhand, p: palm, k: temple);
            Links(backhand, s: lunge, p: bar, k: shove);
            Links(lunge, s: gavel, p: butt, k: shin);
            Links(gavel, s: tap, p: tap, k: reap);           // he lies there, and only what goes along the deck reaches him
            Links(tap, s: scoop, p: butt, k: reap);
            Links(scoop, s: backhand, p: bar, k: temple);
            Links(skylark, s: tap, p: tap, k: reap);
            Links(turn, s: backhand, p: butt, k: shove);
            Links(palm, s: thrust, p: butt, k: shin);
            Links(butt, s: check, p: bar, k: temple);
            Links(bar, s: thrust, p: palm, k: shin);
            Links(low, s: scoop, p: butt, k: reap);
            Links(shin, s: check, p: butt, k: temple);
            Links(temple, s: lunge, p: bar, k: shove);
            Links(shove, s: lunge, p: bar, k: temple);
            Links(part, s: lunge, p: bar, k: shove);
            Links(reap, s: tap, p: tap, k: gavel);
            // the catch: a stance that met nothing is over early, and what follows the bind is there at once
            Links(fork, s: thrust, p: palm, k: shin);
            Links(bind, s: turn, p: butt, k: shove);
            bind.chain[Btn.X] = turn;

            // Kage's own three kicks lead into this weapon's blows
            if (_arts != null)
            {
                compassHeel = Own(_arts.compassHeel);
                returningHeel = Own(_arts.returningHeel);
                turningKick = Own(_arts.turningKick);
                if (compassHeel != null) Links(compassHeel, s: thrust, p: butt, k: returningHeel);
                if (returningHeel != null) Links(returningHeel, s: lunge, p: bar, k: shove);
                if (turningKick != null)
                {
                    Links(turningKick, s: lunge, p: bar, k: shove);
                    temple.chain[Btn.K] = turningKick;
                }
            }
            foreach (var m in new[] { check, thrust, backhand, lunge, gavel, tap, scoop, skylark, turn, palm, butt, bar, low, shin, temple, shove, reap }) Flows(m);
        }

        // =====================================================================================
        //  THE CATCH AND THE SWITCH
        // =====================================================================================
        /// <summary>What the fork takes: any blow in reach of it but a low one. A grab never asks, and a thing thrown is no blow (<see cref="MoveDef.counterFrontOnly"/> sees to that).</summary>
        public static bool Taken(in HitInfo info) => info.origin == HitOrigin.Melee && info.w != null && info.w.level is not (HitLevel.Low or HitLevel.Unblockable);

        bool Takes(HitInfo info)
        {
            if (!Taken(info)) return false;
            _caught = info.attacker;
            return true;
        }

        /// <summary>From the frame a blow of his may be followed, met or guarded, Back + Weapon has the fork up again: the lunge and the catch are one rhythm (<see cref="Fighter.IntoFork"/>).</summary>
        void Flows(MoveDef m)
        {
            int from = m.cancelOnHitFrom >= 0 ? m.cancelOnHitFrom : m.cancelFrom;
            for (int f = from; f < m.total; f++) m.Step(f, self => self.IntoFork(fork));
        }

        /// <summary>The bind begins: his weapon is in the fork. It bites at once, and the next thrust is the Side Switch.</summary>
        void Bite(Fighter self)
        {
            _caughtAt = Frame(self);
            self.BindBlow(_caught, _bound);
        }

        /// <summary>The Side Switch begins: the catch is spent, and it goes past the foe whose weapon it was.</summary>
        void Spend(Fighter self)
        {
            _caughtAt = -1;
            if (_caught != null && _caught.state != FState.KO) self.opponent = _caught;
        }

        /// <summary>Past him, or back on his own side at a wall: he faces the foe he went round, whoever else has come nearer meanwhile.</summary>
        void FacePassed(Fighter self)
        {
            if (_passing == null) return;
            float to = _passing.Pos.x - self.Pos.x;
            if (Mathf.Abs(to) > 0.001f && Mathf.Sign(to) != self.facing) self.SetFacing(Mathf.Sign(to), true);
            self.opponent = _passing;
        }

        static int Frame(Fighter self) => self.ctx != null ? self.ctx.Clock.Frame : 0;

        /// <summary>The fork has just held this foe's weapon and he is still near: the next thrust is the Side Switch.</summary>
        public bool SwitchReady(Fighter self)
        {
            if (_caughtAt < 0 || self == null || _caught == null || self.opponent != _caught || _caught.state is FState.KO or FState.Launched or FState.Down) return false;
            int since = Frame(self) - _caughtAt;
            return since >= 0 && since <= SwitchFrames && (_caught.Pos.x - self.Pos.x) * self.facing > 0f && Mathf.Abs(_caught.Pos.x - self.Pos.x) <= SwitchReach;
        }

        // =====================================================================================
        //  THE PARTS OF A MOVE
        // =====================================================================================
        /// <summary>Carries him as the drawing's feet want it: where his hips are at the end of each frame from the first on, in centimetres ahead of where he began.</summary>
        static void Way(MoveDef m, params float[] cm)
        {
            for (int i = 0; i < cm.Length; i++) m.Move(i + 1, i + 1, (cm[i] - (i > 0 ? cm[i - 1] : 0f)) * 0.6f);
            m.Move(cm.Length + 1, cm.Length + 1, 0f);
        }

        static void Links(MoveDef m, MoveDef s, MoveDef p, MoveDef k)
        {
            m.chain[Btn.S] = s;
            m.chain[Btn.P] = p;
            m.chain[Btn.K] = k;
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

        // =====================================================================================
        //  THE BUTTONS
        // =====================================================================================
        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (air) return b switch { Btn.P => swat, Btn.K => airKick, Btn.S => drop, _ => null };
            var m = OnDeck(b, fwd, dy, self);
            // the same press again, out of the very blow it began, is that blow's own link
            if (m != null && self != null && self.IsAttacking && self.move == m && m.chain.TryGetValue(b, out var next)) return next;
            return m;
        }

        MoveDef OnDeck(Btn b, int fwd, int dy, Fighter self)
        {
            bool waits = SwitchReady(self);
            if (Taught(b, fwd, dy, self) is { } taught) return taught;
            switch (b)
            {
                case Btn.P:
                    if (dy < 0) return Lies(self) ? tap : low;
                    if (fwd <= 0) return palm;
                    var foe = self != null ? self.opponent : null;
                    return foe != null && Mathf.Abs(foe.Pos.x - self.Pos.x) < 0.85f && foe.CanBeThrown ? throwGrab : bar;
                case Btn.K:
                    if (dy < 0) return reap;
                    return fwd > 0 ? shove : fwd < 0 ? part : shin;
                case Btn.X:
                    return waits ? turn : skylark;
                case Btn.S:
                    if (dy < 0) return tap;
                    if (waits && self.move == bind) return turn;        // Back may still be held from the catch
                    if (dy > 0) return scoop;
                    if (fwd < 0) return fork;
                    if (waits) return turn;
                    return fwd > 0 || (self != null && self.IsForwardDash) ? lunge : check;
            }
            return null;
        }

        /// <summary>The foe is on the floor in front of him, in reach.</summary>
        static bool Lies(Fighter self) => self != null && self.opponent is { state: FState.Down } foe && Mathf.Abs(foe.Pos.x - self.Pos.x) < 1.6f;

        /// <summary>His own three kicks, out of a dash and with Up. The rest of what a katana is taught is not for this hand.</summary>
        MoveDef Taught(Btn b, int fwd, int dy, Fighter self) => b != Btn.K ? null : _arts?.Select(b, fwd, dy, false, self) is not { } m ? null
            : m.id == turningKick?.id ? turningKick : m.id == compassHeel?.id ? compassHeel : m.id == returningHeel?.id ? returningHeel : m;

        public override MoveDef Ability(string abilityId) => null;

        /// <summary>With the rod broken: his hands do what it did.</summary>
        public override MoveDef BareHanded(MoveDef m) => m == null || !m.swordFront ? null : m == fork || m == bind ? null : m == lunge || m == turn ? temple : m == tap ? reap : m == scoop || m == skylark ? shove : palm;

        public override IEnumerable<MoveDef> All
        {
            get
            {
                foreach (var m in new[]
                {
                    check, thrust, backhand, lunge, gavel, tap, scoop, fork, bind, turn, skylark, drop, swat, airKick, palm, butt, bar, low, shin, temple, shove, part, reap,
                    throwGrab, throwWhiff, roll, backflip, getUp, getUpFront,
                }) yield return m;
                foreach (var m in new[] { compassHeel, returningHeel, turningKick }) if (m != null) yield return m;
            }
        }
    }
}
