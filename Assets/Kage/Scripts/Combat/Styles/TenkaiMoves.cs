using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Tenkai, the rift greatblade (docs/weapon-moves/tenkai.md): it wins by choosing the second strike. Every Weapon press is its own; the hilt and the boots are the tachi family's,
    /// and their links into a cut lead to this sword's.
    /// <list type="bullet">
    /// <item><b>The string</b>: Flat Check, Rising Split, Overhead Breach.</item>
    /// <item><b>The rift</b>: where the breach lands, the place stays torn for <see cref="RiftFrames"/> (<see cref="TenkaiStyle"/>, <see cref="Fighter.StylePlace"/>). Back + Weapon cuts
    /// that place again from where he stands (<see cref="Close"/>), Forward + Weapon leaps into it behind the point (<see cref="Step"/>). One rift, one answer: which of the two is right
    /// depends on where the foe has gone. A jump or a retreat, his or the foe's, can waste it.</item>
    /// </list>
    /// Frames are authored at 60 a second. The poses and the steps are taken from the drawings (Tools/kage_combat/characters/kage_tenkai.py), where the frames and windows stand once more:
    /// change both. Both rails are one edge: a window has one hit log, so a swing strikes a foe once.
    /// </summary>
    public sealed class TenkaiMoves : StyledMoves
    {
        /// <summary>Metres from the guard to the points.</summary>
        public const float BladeLength = 1.3f;
        public const string BreachId = "tenkai.breach";

        /// <summary>How long a rift stays open, and from which frame of the breach on an answer cuts its recovery short.</summary>
        public const int RiftFrames = 60, BreachOpens = 34;
        /// <summary>The frame of the breach on which the sword comes up out of the ground.</summary>
        const int BreachLifts = 44;
        /// <summary>Metres along the floor at which he still reaches his rift.</summary>
        public const float RiftReach = 2.4f;
        /// <summary>How high over the floor the middle of the rift is.</summary>
        public const float RiftHigh = 1.1f;
        /// <summary>The frame on which the Closing Cut goes through the rift, how wide the rift opens then, and the frame its drawing has the sword wound up behind him.</summary>
        public const int CloseCuts = 23, CloseWound = 12;
        public const float CloseWide = 0.55f;
        /// <summary>The frames of the Rift Step in which his feet are off the deck, and how far short of the rift he comes down.</summary>
        public const int LeapFrom = 3, LeapTo = 19;
        public const float LeapShort = 0.55f;

        public readonly MoveDef check, split, breach, lunge, retreat, draw, rise, cleave;

        static readonly HitPoint[] Rails = { HitPoint.Blade };

        // His own copy of the family's moves, so that their links can lead to this sword without changing them for Raiko no Tachi.
        readonly TachiMoves _t;

        /// <summary>
        /// The height of the hips and the lean, the two feet, then the hand behind the guard and the way the points look. ahead: how far the hips go out over the feet. The angle
        /// runs on through a swing that goes round behind him and is never wrapped.
        /// </summary>
        static Pose P(float hip, float lean, float front, float back, float x, float y, float blade, float ahead = 0f) =>
            new Pose().Hip(ahead, hip, lean * 0.3f).Chest(lean * 0.7f).Head(lean * -0.8f).Feet(front, back).HandF(x, y).Blade(blade).Grip();

        /// <summary>The stance: his lead fist by the rear shoulder, the sword high behind his head. turns: whole turns it has made on the way there.</summary>
        static Pose Rest(int turns = 0) => P(-0.08f, -7, 0.49f, -0.5f, -0.06f, 1.38f, 122f + 360f * turns);

        // ===================== WHAT ANSWERS THE RIFT =====================
        /// <summary>
        /// Forward: one leap, and the sword is through the place before his feet are down. No motion is authored: how far he goes is where the rift is
        /// (<see cref="Fighter.LeapIntoRift"/>), and he stops at whoever stands in the way, at a gate, at the end of the arena and at the end of a ledge.
        /// </summary>
        public static readonly MoveDef Step = Leap(new MoveDef("tenkai.step", "Rift Step", 46)
            .Key(4, P(0.08f, -15, 0.52f, -0.4f, 0.37f, 1.23f, -22).FootN(0.52f, 0.52f, -20f))
            .Key(7, P(0.1f, -12, 0.46f, 0.06f, 0.41f, 1.23f, 2).FootN(0.46f, 0.7f, -20f))
            .Key(10, P(-0.11f, -25, 0.24f, 0.26f, 0.52f, 1.03f, 7).FootN(0.24f, 0.47f, -20f).FootF(0.26f, 0.27f, -20f))
            .Key(12, P(-0.2f, -33, 0.15f, 0.4f, 0.58f, 0.93f, 8).FootN(0.15f, 0.37f, -20f).FootF(0.4f, 0.29f, -20f))
            .Key(14, P(-0.09f, -45, 0.12f, 0.79f, 0.7f, 1.03f, 4).FootN(0.12f, 0.3f, -20f).FootF(0.79f, 0.59f, -20f), Ease.OutQuad)
            .Key(15, P(-0.07f, -40, 0.19f, 0.66f, 0.66f, 1.09f, 3).FootN(0.19f, 0.26f, -20f).FootF(0.66f, 0.38f, -20f), Ease.Linear)
            .Key(16, P(-0.02f, -34, 0.28f, 0.47f, 0.62f, 1.15f, 1).FootN(0.28f, 0.26f, -20f), Ease.Linear)
            .Key(17, P(0.06f, -29, 0.38f, 0.21f, 0.58f, 1.25f, 0).FootN(0.38f, 0.31f, -20f), Ease.Linear)
            .Key(18, P(0.05f, -24, 0.49f, -0.05f, 0.54f, 1.25f, -1).FootN(0.49f, 0.29f, -20f), Ease.Linear)
            .Key(19, P(-0.03f, -19, 0.59f, -0.32f, 0.5f, 1.18f, -1), Ease.Linear)
            .Key(22, P(-0.23f, -16, 0.7f, -0.64f, 0.47f, 1, -2))
            .Key(28, P(-0.23f, -23, 0.62f, -0.67f, 0.48f, 0.98f, -1))
            .Key(36, P(-0.06f, -2, 0.57f, -0.49f, 0.03f, 0.97f, 56))
            .Key(46, Rest(), Ease.InOutQuad)
            .Hit(14, 19, Rails, 17, HitLevel.Mid, new Vector2(4.2f, 0.8f), stun: 28, hitstop: 11, shake: 0.36f, knockdown: true, heavy: true, radius: 0.1f, postureMul: 2.0f)
            .Vector(StrikeVector.Thrust)
            .Fx(7, 19, FxKind.AfterImage).Fx(12, 20, FxKind.TrailBlade).Fx(7, 7, FxKind.Dust).Fx(20, 20, FxKind.Dust).Sword());

        /// <summary>
        /// Back: out of the breach the sword goes back over his far shoulder and level through the same place. The blow opens at the rift and nowhere else (<see cref="ClosingCut"/>,
        /// set in <see cref="TenkaiStyle"/>), so the move has no window of its own.
        /// </summary>
        public static readonly MoveDef Close = new MoveDef("tenkai.close", "Closing Cut", 44)
            .Key(1, P(-0.2f, -14, 0.53f, -0.54f, 0.54f, 0.93f, -34))
            .Key(5, P(-0.27f, -6, -0.54f, 0.54f, -0.26f, 0.85f, 19))
            .Key(9, P(-0.44f, 11, -0.54f, 0.54f, -0.3f, 0.62f, 140))
            .Key(13, P(-0.41f, 8, -0.54f, 0.54f, -0.29f, 0.66f, 145))
            .Key(17, P(-0.3f, -3, -0.54f, 0.54f, -0.22f, 0.81f, 161))
            .Key(20, P(-0.24f, -7, -0.54f, 0.54f, -0.01f, 0.82f, 153))
            .Key(22, P(-0.2f, -4, -0.54f, 0.54f, 0.2f, 0.88f, 2))
            .Key(23, P(-0.2f, -4, -0.54f, 0.54f, 0.2f, 0.88f, 2))
            .Key(25, P(-0.19f, 1, -0.54f, 0.54f, 0.33f, 0.95f, 1))
            .Key(27, P(-0.18f, 4, -0.54f, 0.54f, 0.4f, 1.02f, 0))
            .Key(30, P(-0.17f, 8, -0.54f, 0.54f, 0.37f, 1.09f, 2))
            .Key(36, P(-0.15f, -3, -0.54f, 0.54f, 0.27f, 0.92f, 62))
            .Key(44, Rest(), Ease.InOutQuad)
            .Step(0, self => self.TurnToRift()).Step(18, self => self.SwingAtRift())
            .Fx(20, 29, FxKind.TrailBlade).Fx(22, 22, FxKind.Dust).Sword();

        /// <summary>What opens at the rift on <see cref="CloseCuts"/>. It can be guarded or left, and a parry does not reel him: he is not in it.</summary>
        public static readonly HitWindow ClosingCut = new()
        {
            points = Rails, radius = CloseWide, dmg = 14, level = HitLevel.Mid, kb = new Vector2(2.6f, 3.4f), stun = 30, hitstop = 10, shake = 0.34f,
            knockdown = true, heavy = true, sword = true, postureMul = 2.2f, strikeVector = StrikeVector.Mid,
        };

        static MoveDef Leap(MoveDef m)
        {
            Way(m, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 2, 3, 4, 4, 5, 6, 6, 6, 5, 5, 3, -1, -1, -6, -13, -22, -22, -30, -35, -35, -35, -29, -21, -14);        // once he is down, his hips go on over the foot that stands
            m.Step(0, self => self.TurnToRift());
            for (int f = LeapFrom; f <= LeapTo; f++) { int left = LeapTo + 1 - f; m.Step(f, self => self.LeapIntoRift(left)); }
            return m.Step(LeapTo + 1, self => self.LandFromRift());
        }

        public TenkaiMoves(TachiMoves family) : base(family)
        {
            _t = TachiMoves.Build(KatanaMoves.Build());
            if (family.arts != null) KageArts.Teach(_t);
            ShareBodyMoves(_t);

            // ===================== THE STRING (Weapon) =====================
            // 1: off the shoulder, and the flat of both rails out into him behind both fists. 16 / 5 / 24
            check = new MoveDef("tenkai.check", "Flat Check", 45)
                .Key(5, P(-0.15f, 3, 0.49f, -0.5f, -0.13f, 1.31f, 128))
                .Key(10, P(-0.19f, 20, 0.49f, -0.5f, -0.27f, 1.15f, 133))
                .Key(13, P(-0.17f, 16, 0.49f, -0.5f, -0.22f, 1.15f, 126))
                .Key(15, P(-0.15f, 3, 0.49f, -0.5f, -0.01f, 1.08f, 70))
                .Key(16, P(-0.14f, -4, 0.49f, -0.5f, 0.14f, 1.06f, 44), Ease.OutQuad)
                .Key(17, P(-0.13f, -10, 0.49f, -0.5f, 0.24f, 1.05f, 31), Ease.Linear)
                .Key(18, P(-0.12f, -15, 0.49f, -0.5f, 0.33f, 1.03f, 22), Ease.Linear)
                .Key(19, P(-0.12f, -20, 0.49f, -0.5f, 0.4f, 1, 16), Ease.Linear)
                .Key(20, P(-0.12f, -22, 0.49f, -0.5f, 0.43f, 0.98f, 13), Ease.Linear)
                .Key(21, P(-0.13f, -24, 0.49f, -0.5f, 0.41f, 0.96f, 10))
                .Key(26, P(-0.14f, -18, 0.49f, -0.5f, 0.27f, 0.97f, 17))
                .Key(34, P(-0.15f, -3, 0.49f, -0.5f, -0.03f, 1.29f, 94))
                .Key(45, Rest(), Ease.InOutQuad)
                .Hit(16, 20, Rails, 10, HitLevel.Mid, new Vector2(1.6f, 0.2f), stun: 27, hitstop: 7, shake: 0.18f, radius: 0.1f, postureMul: 1.7f).Vector(StrikeVector.Mid)
                .Fx(13, 21, FxKind.TrailBlade).Fx(15, 15, FxKind.Dust).Sword().Cancel(24);

            // 2: let fall behind him and brought up through him, back edge foremost
            split = new MoveDef("tenkai.split", "Rising Split", 45)
                .Key(3, P(-0.18f, 14, -0.54f, 0.54f, -0.19f, 1, 147))
                .Key(6, P(-0.19f, 15, -0.54f, 0.54f, -0.09f, 0.93f, 179))
                .Key(9, P(-0.19f, 18, -0.54f, 0.54f, 0, 0.9f, 206))
                .Key(11, P(-0.2f, 21, -0.54f, 0.54f, 0.06f, 0.9f, 218))
                .Key(13, P(-0.2f, 23, -0.54f, 0.54f, 0.12f, 0.94f, 270))
                .Key(14, P(-0.21f, 25, -0.54f, 0.54f, 0.16f, 0.93f, 324), Ease.OutQuad)
                .Key(15, P(-0.21f, 26, -0.54f, 0.54f, 0.18f, 0.96f, 332), Ease.Linear)
                .Key(16, P(-0.21f, 27, -0.54f, 0.54f, 0.19f, 0.98f, 350), Ease.Linear)
                .Key(17, P(-0.21f, 28, -0.54f, 0.54f, 0.2f, 1.01f, 368), Ease.Linear)
                .Key(18, P(-0.21f, 28, -0.54f, 0.54f, 0.21f, 1.07f, 385), Ease.Linear)
                .Key(20, P(-0.2f, 25, -0.54f, 0.54f, 0.17f, 1.17f, 418))
                .Key(25, P(-0.18f, 12, -0.54f, 0.54f, 0.13f, 1.29f, 452))
                .Key(34, P(-0.17f, -4, -0.54f, 0.54f, 0.2f, 1.38f, 485))
                .Key(45, Rest(1), Ease.InOutQuad)
                .Hit(14, 18, Rails, 13, HitLevel.Mid, new Vector2(1.2f, 0.6f), stun: 31, hitstop: 9, shake: 0.26f, heavy: true, radius: 0.1f, postureMul: 2.0f).Vector(StrikeVector.Upward)
                .Fx(10, 21, FxKind.TrailBlade).Fx(13, 13, FxKind.Dust).Sword().Cancel(23);

            // 3: the knee, the long step, and all of it into the ground. It leaves the rift, and does not throw the foe down: he may still choose where to be
            breach = new MoveDef(BreachId, "Overhead Breach", 60)
                .Key(4, P(0.09f, 5, -0.47f, -0.49f, -0.27f, 1.51f, 128).FootN(-0.47f, 0.77f, -20f))
                .Key(9, P(0.09f, 8, -0.61f, -0.5f, -0.32f, 1.57f, 145).FootN(-0.61f, 0.96f, -20f))
                .Key(14, P(0.06f, 13, 0.13f, -0.6f, -0.4f, 1.48f, 149).FootN(0.13f, 0.48f, -20f))
                .Key(18, P(-0.02f, 8, 0.61f, -0.68f, -0.45f, 1.42f, 139))
                .Key(20, P(-0.06f, 3, 0.63f, -0.69f, -0.41f, 1.45f, 126))
                .Key(21, P(-0.1f, 0, 0.62f, -0.7f, -0.3f, 1.45f, 76))
                .Key(22, P(-0.12f, -4, 0.6f, -0.69f, -0.08f, 1.42f, 18), Ease.OutQuad)
                .Key(23, P(-0.15f, -6, 0.6f, -0.71f, 0.2f, 1.31f, -2), Ease.Linear)
                .Key(24, P(-0.2f, -8, 0.61f, -0.73f, 0.36f, 1.21f, -17), Ease.Linear)
                .Key(25, P(-0.23f, -9, 0.6f, -0.74f, 0.5f, 1.15f, -26), Ease.Linear)
                .Key(26, P(-0.24f, -10, 0.59f, -0.74f, 0.58f, 1.08f, -30), Ease.Linear)
                .Key(28, P(-0.24f, -13, 0.57f, -0.75f, 0.55f, 0.89f, -34))
                .Key(34, P(-0.26f, -15, 0.55f, -0.75f, 0.05f, 0.79f, -31))
                .Key(42, P(-0.23f, -15, 0.58f, -0.73f, 0.14f, 0.81f, -21))
                .Key(51, P(0, 3, 0.69f, -0.51f, -0.1f, 1.38f, 104))
                .Key(60, Rest(), Ease.InOutQuad)
                .Armour(10, 26)
                .Hit(22, 26, Rails, 21, HitLevel.Overhead, new Vector2(2.2f, -2.4f), stun: 36, hitstop: 13, shake: 0.5f, heavy: true, radius: 0.11f, postureMul: 2.7f).Vector(StrikeVector.HighOverhead)
                .Step(0, self => TenkaiRift.Watch(self)).Step(BreachOpens - 1, self => self.NoteBreach(true)).Step(BreachLifts, self => self.NoteBreach(false))
                .Fx(20, 28, FxKind.TrailBlade).Fx(26, 26, FxKind.Shockwave).Fx(26, 26, FxKind.Dust).Sword();

            // ===================== WEAPON AND A DIRECTION =====================
            // forward, with no rift to go to: over a deep lunge, both feet on the deck
            lunge = new MoveDef("tenkai.lunge", "Long Thrust", 50)
                .Key(4, P(-0.15f, -12, 0.49f, -0.53f, 0.16f, 1.19f, 66))
                .Key(8, P(-0.19f, -10, 0.53f, -0.55f, 0.17f, 0.95f, 13))
                .Key(12, P(-0.3f, -17, 0.64f, -0.61f, 0.33f, 0.8f, 5))
                .Key(15, P(-0.39f, -21, 0.72f, -0.66f, 0.47f, 0.75f, 3))
                .Key(17, P(-0.49f, -23, 0.76f, -0.69f, 0.51f, 0.7f, 2), Ease.OutQuad)
                .Key(18, P(-0.53f, -23, 0.76f, -0.69f, 0.51f, 0.67f, 2), Ease.Linear)
                .Key(19, P(-0.55f, -24, 0.76f, -0.69f, 0.51f, 0.64f, 1), Ease.Linear)
                .Key(20, P(-0.56f, -25, 0.76f, -0.7f, 0.53f, 0.64f, 1), Ease.Linear)
                .Key(21, P(-0.56f, -27, 0.76f, -0.7f, 0.54f, 0.64f, 1), Ease.Linear)
                .Key(23, P(-0.54f, -30, 0.76f, -0.71f, 0.56f, 0.65f, 0))
                .Key(30, P(-0.52f, -29, 0.76f, -0.71f, 0.54f, 0.67f, 6))
                .Key(40, P(-0.2f, -17, 0.56f, -0.57f, 0.27f, 1.08f, 84))
                .Key(50, Rest(), Ease.InOutQuad)
                .Hit(17, 21, Rails, 15, HitLevel.Mid, new Vector2(3.4f, 0.4f), stun: 26, hitstop: 10, shake: 0.3f, heavy: true, radius: 0.09f, postureMul: 2.0f).Vector(StrikeVector.Thrust)
                .Fx(15, 22, FxKind.TrailBlade).Fx(16, 16, FxKind.Dust).Sword();

            // back, with no rift to close: off the front foot and away behind the hanging sword. It strikes nothing
            retreat = new MoveDef("tenkai.retreat", "Hanging Retreat", 42)
                .Key(4, P(0.01f, -9, 0.61f, -0.11f, 0.22f, 1.25f, 30))
                .Key(7, P(0.04f, -10, 0.49f, 0.14f, 0.33f, 1.34f, -22))
                .Key(11, P(0.11f, -12, 0.19f, 0.24f, 0.36f, 1.46f, -60).FootN(0.19f, 0.29f, -20f))
                .Key(16, P(0.08f, -13, -0.27f, -0.38f, 0.37f, 1.45f, -64))
                .Key(22, P(0.03f, -22, 0.03f, -0.84f, 0.43f, 1.42f, -64))
                .Key(27, P(-0.07f, -23, 0.36f, -0.73f, 0.43f, 1.33f, -64))
                .Key(31, P(-0.03f, -15, 0.44f, -0.64f, 0.36f, 1.33f, -50))
                .Key(36, P(0.03f, -10, 0.48f, -0.55f, -0.01f, 1.46f, 65))
                .Key(42, Rest(), Ease.InOutQuad)
                .Armour(6, 28)
                .Fx(3, 3, FxKind.Dust).Fx(7, 7, FxKind.Glint).Sword().Cancel(28);

            // down: across the floor, all of him over his front knee
            draw = new MoveDef("tenkai.draw", "Low Draw", 46)
                .Key(3, P(-0.31f, -19, 0.51f, -0.52f, 0, 1.27f, 156))
                .Key(6, P(-0.23f, -20, -0.52f, 0.52f, -0.02f, 1.35f, 188))
                .Key(9, P(-0.2f, -20, -0.52f, 0.52f, -0.01f, 1.32f, 202))
                .Key(12, P(-0.23f, -14, -0.52f, 0.52f, 0.02f, 1.07f, 207))
                .Key(14, P(-0.25f, -12, -0.52f, 0.52f, 0.15f, 0.93f, 277))
                .Key(15, P(-0.28f, -14, -0.52f, 0.52f, 0.3f, 0.78f, 338), Ease.OutQuad)
                .Key(16, P(-0.29f, -17, -0.52f, 0.52f, 0.41f, 0.69f, 340), Ease.Linear)
                .Key(17, P(-0.3f, -21, -0.52f, 0.52f, 0.54f, 0.59f, 341), Ease.Linear)
                .Key(18, P(-0.31f, -24, -0.52f, 0.52f, 0.7f, 0.4f, 342), Ease.Linear)
                .Key(19, P(-0.3f, -29, -0.52f, 0.52f, 0.47f, 0.63f, 342), Ease.Linear)
                .Key(21, P(-0.29f, -37, -0.52f, 0.52f, 0.29f, 0.73f, 343))
                .Key(27, P(-0.24f, -36, -0.52f, 0.52f, 0.14f, 0.88f, 354))
                .Key(36, P(-0.21f, -21, 0.51f, -0.52f, 0.27f, 1, 447))
                .Key(46, Rest(1), Ease.InOutQuad)
                .Hit(15, 19, Rails, 11, HitLevel.Low, new Vector2(0.8f, 2.8f), stun: 24, hitstop: 8, shake: 0.2f, knockdown: true, otg: true, radius: 0.1f, postureMul: 1.7f).Vector(StrikeVector.Low)
                .Fx(12, 21, FxKind.TrailBlade).Fx(15, 15, FxKind.Dust).Sword().Cancel(28);

            // up: down on one knee over it, and straight up
            rise = new MoveDef("tenkai.rise", "Vertical Split", 50)
                .Key(4, P(-0.25f, -7, 0.46f, -0.4f, 0.13f, 0.71f, 40))
                .Key(8, P(-0.3f, -10, 0.47f, -0.37f, 0.25f, 0.69f, -28))
                .Key(12, P(-0.23f, -10, 0.46f, -0.41f, 0.2f, 0.75f, -30))
                .Key(14, P(-0.19f, -5, 0.44f, -0.45f, 0.2f, 0.82f, -34))
                .Key(16, P(-0.09f, 4, 0.39f, -0.5f, 0.22f, 1.18f, -14), Ease.OutQuad)
                .Key(17, P(-0.07f, 5, 0.38f, -0.51f, 0.25f, 1.28f, 2), Ease.Linear)
                .Key(18, P(-0.04f, 5, 0.37f, -0.52f, 0.26f, 1.38f, 20), Ease.Linear)
                .Key(19, P(-0.02f, 5, 0.36f, -0.52f, 0.23f, 1.5f, 36), Ease.Linear)
                .Key(20, P(0, 5, 0.34f, -0.53f, 0.18f, 1.61f, 50), Ease.Linear)
                .Key(21, P(0.02f, 5, 0.33f, -0.54f, 0.12f, 1.69f, 62), Ease.Linear)
                .Key(23, P(0.04f, 5, 0.33f, -0.54f, 0.06f, 1.75f, 72))
                .Key(30, P(0.07f, 8, 0.32f, -0.52f, 0.01f, 1.8f, 94))
                .Key(40, P(-0.01f, 0, 0.39f, -0.5f, -0.09f, 1.47f, 116))
                .Key(50, Rest(), Ease.InOutQuad)
                .Hit(16, 21, Rails, 15, HitLevel.Mid, new Vector2(1.0f, 6.6f), stun: 30, hitstop: 10, shake: 0.34f, launch: true, knockdown: true, heavy: true, radius: 0.1f, postureMul: 1.9f)
                .Vector(StrikeVector.Upward)
                .Fx(14, 24, FxKind.TrailBlade).Fx(15, 15, FxKind.Dust).Sword().JumpCancel(26);

            // in the air: from behind his back, and it stays out before him until he lands on it
            cleave = new MoveDef("tenkai.cleave", "Falling Cleave", 44)
                .Key(3, P(0.15f, 6, -0.07f, -0.44f, 0.27f, 1.71f, 132))
                .Key(6, P(0.07f, 14, -0.4f, -0.58f, 0.04f, 1.77f, 150).FootF(-0.58f, 0.27f, -20f))
                .Key(9, P(-0.22f, 15, -0.55f, -0.65f, -0.03f, 1.49f, 146))
                .Key(10, P(-0.32f, 14, -0.57f, -0.69f, 0.11f, 1.38f, 97))
                .Key(11, P(-0.39f, 13, -0.57f, -0.71f, 0.3f, 1.21f, 30), Ease.OutQuad)
                .Key(12, P(-0.39f, 13, -0.57f, -0.71f, 0.3f, 1.21f, 30), Ease.Linear)
                .Key(14, P(-0.4f, 12, -0.55f, -0.73f, 0.38f, 1.1f, 6), Ease.Linear)
                .Key(17, P(-0.41f, 10, -0.52f, -0.74f, 0.41f, 0.99f, -15).FootF(-0.74f, 0.27f, -20f), Ease.Linear)
                .Key(20, P(-0.42f, 9, -0.48f, -0.76f, 0.43f, 0.85f, -34).FootF(-0.76f, 0.32f, -20f), Ease.Linear)
                .Key(24, P(-0.31f, 6, -0.36f, -0.75f, 0.45f, 0.96f, -42).FootF(-0.75f, 0.44f, -20f), Ease.Linear)
                .Key(28, P(-0.2f, 3, -0.18f, -0.73f, 0.49f, 1.06f, -46).FootF(-0.73f, 0.54f, -20f), Ease.Linear)
                .Key(33, P(-0.02f, -5, 0.53f, -0.44f, 0.53f, 1.17f, -46).FootF(-0.44f, 0.3f, -20f))
                .Key(44, Rest(), Ease.InOutQuad)
                .Hit(11, 28, Rails, 16, HitLevel.Overhead, new Vector2(1.8f, -1.4f), stun: 27, hitstop: 11, shake: 0.34f, knockdown: true, heavy: true, radius: 0.1f, postureMul: 2.0f)
                .Vector(StrikeVector.HighOverhead)
                .Fx(9, 28, FxKind.TrailBlade).Sword().Air();

            // ===================== THE STEPS =====================
            // the way of the hips in the drawings, so that a planted boot stands still. Check, split, draw and the Closing Cut are stood: both boots stay where they are
            Way(breach, 0, 0, 0, 1, 1, 1, 2, 3, 3, 5, 8, 8, 11, 12, 15, 18, 18, 20, 21, 21, 22, 21, 23, 25, 26, 27, 29, 29, 30, 31, 31, 31, 31, 31, 31, 31, 30, 30, 30, 29, 29, 28, 27, 25, 22, 22, 20, 16, 11, 11, 7, 5, 5, 5, 4, 4, 4, 5);
            Way(lunge, 0, 1, 3, 3, 3, 3, 3, 5, 5, 6, 8, 11, 11, 14, 16, 17, 19, 19, 19, 19, 19, 20, 20, 20, 20, 20, 20, 20, 20, 20, 19, 17, 17, 15, 13, 11, 11, 9, 7, 7, 5, 3, 3, 3, 2, 1, 1, 0);
            Way(retreat, 0, -5, -15, -30, -30, -44, -55, -67, -79, -79, -91, -104, -104, -123, -123, -141, -153, -157, -157, -166, -176, -188, -200, -200, -213, -219, -221, -224, -224, -227, -229, -230, -230, -232, -232, -238, -242, -242, -244, -244, -243);
            Way(rise, 0, -6, -6, -9, -10, -11, -11, -11, -11, -11, -10, -7, -3, -3, 0, 2, 3, 3, 4, 5, 5, 5, 5, 5, 5, 5, 5, 4, 4, 4, 4, 4, 4, 5, 6, 4, 4, 2, 2, 2, 2, 2, 2, 2, 2, 1, 0, 1);

            // the hilt and the boots: the family's steps were taken from other drawings, and on his copy they are these
            Way(_t.pommel, 0);
            Way(_t.hiltRise, 0, -7, -10, -9, -5, -5, 0, 1, 2, 3, 2, 1, 1, 1, 2, 3, 3, 3, 4, 4, 4, 5, 5, 5, 6, 6, 6, 5, 5, 3, 10, 18, 16);
            Way(_t.lowPommel, 0, 0, -2, -4, -4, -4, -4, -4, -4, -4, -4, -4, -4, -4, -5, -5, -1, 1, 1, 5, 5, 12, 21, 28);
            Way(_t.groundStab, 0, 2, 2, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 4, 4, 2);
            Way(_t.kick, 0, 1, 1, 10, 13, 13, 22, 29, 28, 25, 24, 24, 24, 23, 20, 20, 18, 15, 15, 12, 6, -3, -11, -14, -15, -16);
            Way(_t.pushKick, 0, 1, 1, 10, 13, 13, 22, 29, 28, 25, 24, 24, 24, 23, 20, 20, 18, 18, 15, 12, 12, 6, -3, -11, -14, -14, -15, -16);
            Way(_t.lowKick, 0, 1, 2, 2, 2, 2, 1, 0, 1, -4, -1, 1, 8, 8, 9, 9, 10, 10, 11, 11, 11, 7, 4, 5, 7);
            Way(_t.heelDrop, 0, 5, 8, 1, 0, 0, 1, 5, 9, 10, 10, 7, 4, 3, 1, 1, -3, -3, -11, -19, -19, -24, -36, -36, -53, -67, -73, -73, -78);
            _t.stepPommel.motions.Clear();
            _t.stepPommel.Travel(4, 10, 0.3f).Travel(11, 14, 0.1f);

            // ===================== THE LINKS =====================
            check.chain[Btn.S] = split;
            check.chain[Btn.K] = _t.pushKick;       // off him, when he has guarded the flat
            split.chain[Btn.S] = breach;
            retreat.chain[Btn.S] = lunge;           // back out of reach, and in again behind the point
            draw.chain[Btn.S] = rise;               // from the floor straight up

            // the hilt and the boots
            _t.pommel.chain[Btn.S] = split;
            _t.stepPommel.chain[Btn.S] = split;
            _t.hiltRise.chain[Btn.S] = breach;
            _t.kick.chain[Btn.S] = split;
            _t.lowKick.chain[Btn.S] = draw;
            if (_t.arts != null) _t.arts.turningKick.chain[Btn.S] = lunge;      // after the foe it sent away
        }

        /// <summary>Carries him as the drawing's hips go: where they are at the end of each frame from the first on, in centimetres ahead of where he began.</summary>
        static MoveDef Way(MoveDef m, params int[] cm)
        {
            m.motions.Clear();
            for (int i = 0; i < cm.Length; i++) m.Move(i + 1, i + 1, (cm[i] - (i > 0 ? cm[i - 1] : 0)) * 0.6f);
            return m.Move(cm.Length + 1, cm.Length + 1, 0f);
        }

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (b == Btn.X) return null;
            if (b != Btn.S)
            {
                var m = _t.Select(b, fwd, dy, air, self);
                return m == _t.tameCut ? _t.pommel : m;     // Back + Punch: Thunder Poise is Raiko no Tachi's own
            }
            if (air) return cleave;
            if (dy > 0) return rise;
            if (dy < 0) return draw;
            if (fwd > 0 || (self != null && self.IsForwardDash)) return lunge;
            return fwd < 0 ? retreat : check;
        }

        public override MoveDef Ability(string abilityId) => null;
        public override MoveDef BareHanded(MoveDef m) => _t.BareHanded(m);

        public override IEnumerable<MoveDef> All
        {
            get
            {
                foreach (var m in new[]
                {
                    check, split, breach, lunge, Step, retreat, Close, draw, rise, cleave,
                    _t.pommel, _t.hiltRise, _t.stepPommel, _t.lowPommel, _t.groundStab, _t.kick, _t.pushKick, _t.lowKick, _t.heelDrop, _t.airHilt, _t.airKick,
                    throwGrab, throwWhiff, roll, backflip, getUp, getUpFront,
                }) yield return m;
                if (_t.arts != null) foreach (var m in _t.arts.All) yield return m;
            }
        }
    }
}
