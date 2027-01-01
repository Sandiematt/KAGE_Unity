using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Tenkai, the split heaven (docs/weapon-moves/tenkai.md): a black long sword in his rear hand and a white one in his lead hand, each as long and as slow as a great sword. What is quick about him is
    /// the rift, and nothing else.
    /// <list type="bullet">
    /// <item><b>Two swords, two buttons</b>: Weapon is Kuro, from above and from behind, heavy on a guard; Punch is Shiro, level and far, and his feet go with it. Three of the one end in its own, and
    /// where the two are played in turn they end together: <see cref="breach"/>, <see cref="horizon"/>, <see cref="cross"/>.</item>
    /// <item><b>The rifts</b>: where the breach and the Special land, and where a horizon goes that was held back to the full, the air stays torn for <see cref="RiftFrames"/>, two at once
    /// (<see cref="TenkaiStyle"/>, <see cref="Fighter.StylePlace"/>), each at its own height. Forward + Weapon is through the one nearest the foe and out behind both points (<see cref="Step"/>); Back +
    /// Weapon shuts both swords on it from wherever he stands (<see cref="Close"/>); and Weapon held with one open gathers him behind the crossed swords for the <see cref="sever"/>, which closes all of
    /// them and cuts whoever is near.</item>
    /// <item><b>Hanging Retreat</b>: he is gone, and a cut opens where he was (<see cref="Fighter.CutLeft"/>).</item>
    /// </list>
    /// Frames are authored at 60 a second. The poses and the steps are taken from the drawings (Tools/kage_combat/characters/kage_tenkai.py), where the frames and windows stand once more:
    /// change both. <c>Blade</c> is always the black one and <c>BladeN</c> the white one; a blow of both strikes a foe once.
    /// </summary>
    public sealed class TenkaiMoves : StyledMoves
    {
        /// <summary>Metres from the guard to the point, of either sword.</summary>
        public const float BladeLength = 1.05f;
        public const string CheckId = "tenkai.check", BreachId = "tenkai.breach", HorizonId = "tenkai.horizon", CrossId = "tenkai.cross", SeverId = "tenkai.sever", SkyId = "tenkai.sky", RiseId = "tenkai.rise", LungeId = "tenkai.lunge", DrawId = "tenkai.draw";
        /// <summary>Spirit the Special costs.</summary>
        public const int SkyCost = 35;

        /// <summary>How long a rift stays open, how many may, and from which frame of the breach and of the Special on an answer cuts the rest short.</summary>
        public const int RiftFrames = 300, RiftMost = 2, Opens = 30;
        /// <summary>The frame of the breach on which the swords come up out of the ground.</summary>
        const int BreachLifts = 40;
        /// <summary>Metres along the floor at which he still steps through a rift. The other two answers have no limit.</summary>
        public const float RiftReach = 5f;
        /// <summary>How high over the deck the middle of a rift is: the breach's at the height of a breast, the horizon's at the belt, the sky's over a man's head, where whoever it threw up comes down.</summary>
        public const float RiftHigh = 1.1f, HorizonHigh = 0.8f, SkyHigh = 1.9f;
        /// <summary>The frame on which the Closing Cut goes through the rift, how wide the rift opens then, and the frame its drawing has the swords wound up.</summary>
        public const int CloseCuts = 18, CloseWound = 6;
        public const float CloseWide = 0.75f;
        /// <summary>The frame on which the Sever goes through every rift there is, and how wide each bursts.</summary>
        public const int SeverCuts = 32;
        public const float SeverWide = 1.15f;
        /// <summary>The frame of the Black Cut that asks whether the button is still down with a rift open, and for how long it has to be.</summary>
        public const int SeverAsks = 9, SeverHeld = 4;
        /// <summary>The frames of the Rift Step in which he is on his way and nothing touches him, and how far short of the rift he comes out.</summary>
        public const int LeapFrom = 2, LeapTo = 8;
        public const float LeapShort = 0.55f;
        /// <summary>The frame of the Hanging Retreat on which the cut opens where he was.</summary>
        public const int LeftCuts = 9;
        /// <summary>How far ahead of where he stood it hangs, metres.</summary>
        public const float CutAhead = 0.95f;

        public readonly MoveDef check, night, breach, lunge, retreat, draw, rise, cleave, sky;
        public readonly MoveDef white, split, horizon, reach, pearl, fade, cross, sever;

        static readonly HitPoint[] Kuro = { HitPoint.Blade }, Shiro = { HitPoint.BladeN }, Both = { HitPoint.Blade, HitPoint.BladeN };
        static readonly HitPoint[] LeadFist = { HitPoint.Fist }, RearFist = { HitPoint.FistF };

        // His own copy of the family's moves, so that their links can lead to these swords without changing them for Raiko no Tachi.
        readonly TachiMoves _t;

        /// <summary>
        /// The height of the hips and the lean, the two feet, then the white hand with the way its sword looks and the black hand with its own. ahead: how far the hips go out over the feet.
        /// The angles run on through a swing that goes round behind him and are never wrapped.
        /// </summary>
        static Pose P(float hip, float lean, float front, float back, float nx, float ny, float white, float fx, float fy, float black, float ahead = 0f) =>
            new Pose().Dual().Hip(ahead, hip, lean * 0.3f).Chest(lean * 0.7f).Head(lean * -0.8f).Feet(front, back).HandN(nx, ny).BladeN(white).HandF(fx, fy).Blade(black);

        /// <summary>The stance: one line through him, the black one up behind his shoulder and the white one down before his knee. white, black: whole turns each has made on the way there.</summary>
        static Pose Rest(int white = 0, int black = 0) => P(-0.08f, -11, 0.55f, -0.56f, 0.79f, 0.89f, -44 + 360f * white, -0.15f, 1.39f, 128 + 360f * black);

        // ===================== WHAT ANSWERS THE RIFT =====================
        /// <summary>
        /// Forward: a blink, and he comes out behind both points. No motion is authored: how far he goes is where the rift is (<see cref="Fighter.LeapIntoRift"/>), and he stops at whoever
        /// stands in the way, at a gate, at the end of the arena and at the end of a ledge.
        /// </summary>
        public static readonly MoveDef Step = Leap(new MoveDef("tenkai.step", "Rift Step", 34)
            .Key(2, P(-0.02f, -2, 0.22f, -0.68f, 0.8f, 1.19f, -22, -0.55f, 0.76f, -21))
            .Key(5, P(0.21f, -1, -0.07f, -0.13f, 0.75f, 1.58f, 0, -0.6f, 1.01f, -5))
            .Key(8, P(0.04f, 3, -0.46f, 0.65f, 0.73f, 1.35f, 5, -0.47f, 0.72f, -1))
            .Key(9, P(-0.01f, 2, -0.53f, 0.69f, 0.48f, 1.34f, 5, -0.31f, 0.61f, -2, 0.09f), Ease.OutQuad)
            .Key(11, P(0, 1, -0.53f, 0.69f, 0.31f, 1.29f, 4, 0.35f, 1.01f, -1), Ease.Linear)
            .Key(13, P(-0.05f, 1, -0.53f, 0.69f, 0.16f, 1.21f, -3, 0.77f, 0.97f, -4, 0.05f), Ease.Linear)
            .Key(18, P(-0.01f, 0, -0.53f, 0.69f, 0.36f, 0.81f, -44, 0.37f, 1.05f, 18))
            .Key(24, P(-0.12f, -2, -0.53f, 0.69f, 0.68f, 0.87f, -49, -0.16f, 1.29f, 100))
            .Key(34, Rest(), Ease.InOutQuad)
            .Hit(9, 13, Both, 27, HitLevel.Mid, new Vector2(4.2f, 0.8f), stun: 32, hitstop: 14, shake: 0.44f, knockdown: true, heavy: true, radius: 0.12f, postureMul: 2.2f)
            .Vector(StrikeVector.Thrust).Invuln(LeapFrom, LeapTo)
            .Fx(2, 12, FxKind.AfterImage).Fx(8, 14, FxKind.TrailBlade).Fx(8, 14, FxKind.TrailBladeN).Fx(2, 2, FxKind.Dust).Fx(9, 9, FxKind.Dust).Sword());

        /// <summary>
        /// Back: the two shut like shears, the black one from above and the white one from under his knee. The blow opens at the rift and nowhere else (<see cref="ClosingCut"/>, set in
        /// <see cref="TenkaiStyle"/>), so the move has no window of its own.
        /// </summary>
        public static readonly MoveDef Close = new MoveDef("tenkai.close", "Closing Cut", 44)
            .Key(4, P(0.17f, -7, 0.28f, -0.27f, 0, 1.24f, -74, -0.1f, 1.08f, 31))
            .Key(8, P(0.2f, -9, 0.38f, -0.21f, -0.02f, 1.52f, -118, -0.18f, 1.49f, 126))
            .Key(12, P(0.14f, -8, 0.41f, -0.19f, -0.04f, 1.44f, -138, -0.14f, 1.54f, 168))
            .Key(14, P(0.11f, -7, 0.42f, -0.25f, -0.02f, 1.54f, -148, -0.13f, 1.55f, 173))
            .Key(16, P(0.08f, -4, 0.42f, -0.36f, 0.15f, 1.58f, -113, 0, 1.62f, 130))
            .Key(18, P(0.02f, 0, 0.37f, -0.45f, 0.57f, 1.62f, -61, 0.27f, 1.51f, 66))
            .Key(20, P(-0.01f, 0, 0.35f, -0.47f, 0.73f, 1.42f, -30, 0.41f, 1.38f, 36))
            .Key(24, P(-0.06f, -3, 0.32f, -0.5f, 0.5f, 0.79f, 19, 0.61f, 0.75f, -14))
            .Key(30, P(-0.08f, -13, 0.3f, -0.52f, -0.1f, 0.87f, 28, -0.03f, 0.76f, -19))
            .Key(37, P(-0.03f, -21, 0.29f, -0.53f, 0.7f, 0.89f, -32, 0.22f, 1.16f, 89))
            .Key(44, Rest(), Ease.InOutQuad)
            .Step(0, self => self.TurnToRift())
            .Fx(15, 23, FxKind.TrailBlade).Fx(15, 23, FxKind.TrailBladeN).Fx(17, 17, FxKind.Dust).Sword();

        /// <summary>What opens at the rift on <see cref="CloseCuts"/>. It can be guarded or left, and a parry does not reel him: he is not in it.</summary>
        public static readonly HitWindow ClosingCut = new()
        {
            points = Both, radius = CloseWide, dmg = 24, level = HitLevel.Mid, kb = new Vector2(1.6f, 4.6f), stun = 34, hitstop = 13, shake = 0.44f,
            knockdown = true, heavy = true, sword = true, postureMul = 2.4f, strikeVector = StrikeVector.Mid,
        };

        /// <summary>What bursts out of every rift on <see cref="SeverCuts"/> of the sever.</summary>
        public static readonly HitWindow SeverCut = new()
        {
            points = Both, radius = SeverWide, dmg = 38, level = HitLevel.Mid, kb = new Vector2(2.2f, 7.2f), stun = 40, hitstop = 16, shake = 0.7f,
            launch = true, bounce = true, heavy = true, sword = true, postureMul = 3f, strikeVector = StrikeVector.Upward,
        };

        /// <summary>What opens where he was on <see cref="LeftCuts"/> of the Hanging Retreat.</summary>
        public static readonly HitWindow HangingCut = new()
        {
            points = Both, radius = 0.55f, dmg = 13, level = HitLevel.Mid, kb = new Vector2(1.0f, 0f), stun = 24, hitstop = 7, shake = 0.16f,
            sword = true, postureMul = 1.5f, strikeVector = StrikeVector.Mid,
        };

        static MoveDef Leap(MoveDef m)
        {
            m.Step(0, self => self.TurnToRift());
            for (int f = LeapFrom; f <= LeapTo; f++) { int left = LeapTo + 1 - f; m.Step(f, self => self.LeapIntoRift(left)); }
            return m.Step(LeapTo + 1, self => self.LandFromRift());
        }

        public TenkaiMoves(TachiMoves family) : base(family)
        {
            _t = TachiMoves.Build(KatanaMoves.Build());
            Guards();
            if (family.arts != null) KageArts.Teach(_t);
            ShareBodyMoves(_t);

            // ===================== WEAPON: THE BLACK ONE =====================
            // 1: the rear foot comes through, and the black one from behind his shoulder. Held with a rift open he does not strike: he gathers for the sever (TenkaiStyle, holds)
            check = new MoveDef(CheckId, "Black Cut", 42)
                .Key(3, P(0.07f, 3, 0.52f, -0.29f, -0.1f, 1.24f, -63, -0.43f, 1.32f, 148))
                .Key(6, P(0.2f, 1, 0.23f, -0.08f, -0.3f, 1.32f, -81, -0.34f, 1.46f, 174))
                .Key(10, P(0.13f, 1, -0.39f, 0.32f, -0.5f, 0.93f, -116, -0.2f, 1.41f, 204))
                .Key(12, P(0.05f, 1, -0.48f, 0.45f, -0.51f, 0.8f, -124, -0.16f, 1.33f, 207))
                .Key(14, P(-0.07f, -1, -0.63f, 0.58f, -0.48f, 0.55f, -144, 0.38f, 1.16f, 106))
                .Key(15, P(-0.05f, -2, -0.73f, 0.51f, -0.44f, 0.58f, -152, 0.64f, 1.1f, 52, 0.02f), Ease.OutQuad)
                .Key(16, P(-0.03f, -5, -0.75f, 0.47f, -0.35f, 0.61f, -159, 0.75f, 0.97f, 10, 0.02f), Ease.Linear)
                .Key(17, P(-0.01f, -8, -0.77f, 0.44f, -0.29f, 0.64f, -160, 0.4f, 1.03f, -17).FootN(-0.77f, 0.26f, -20f), Ease.Linear)
                .Key(19, P(0.01f, -10, -0.79f, 0.43f, -0.26f, 0.65f, -159, 0.24f, 1.02f, -34).FootN(-0.79f, 0.3f, -20f))
                .Key(24, P(0.03f, -13, -0.58f, 0.4f, -0.23f, 0.68f, -152, -0.01f, 1.1f, -41).FootN(-0.58f, 0.25f, -20f))
                .Key(29, P(0.09f, -11, -0.5f, 0.39f, 0.39f, 0.79f, -117, -0.2f, 1.25f, 16))
                .Key(35, P(-0.1f, -5, -0.51f, 0.39f, 0.75f, 0.9f, -47, -0.18f, 1.35f, 122))
                .Key(39, P(-0.08f, -7, 0.02f, -0.09f, 0.77f, 0.9f, -43, -0.17f, 1.38f, 128))
                .Key(42, Rest(), Ease.InOutQuad)
                .Armour(6, 17)
                .Hit(15, 17, Kuro, 16, HitLevel.Mid, new Vector2(0.6f, 0.1f), stun: 34, hitstop: 11, shake: 0.24f, heavy: true, radius: 0.1f, postureMul: 2f).Vector(StrikeVector.Mid)
                .Step(0, self => TenkaiRift.Watch(self))
                .Fx(12, 19, FxKind.TrailBlade).Fx(14, 14, FxKind.Dust).Sword().Cancel(30).CancelOnHit(26);

            // 2: to the full length of his arm behind him, and all of it through the foe
            night = new MoveDef("tenkai.night", "Nightfall", 48)
                .Key(4, P(0.02f, 0, 0.54f, -0.43f, 0.68f, 0.83f, -50, -0.7f, 0.95f, 156))
                .Key(8, P(0.02f, 6, 0.47f, -0.16f, 0.76f, 1.02f, -56, -0.84f, 1.1f, 195))
                .Key(12, P(0, 7, 0.43f, -0.09f, 0.76f, 1.08f, -61, -0.86f, 1.06f, 206))
                .Key(15, P(-0.04f, 1, 0.52f, -0.24f, 0.64f, 1.04f, -65, -0.81f, 1.03f, 186))
                .Key(17, P(-0.12f, -6, 0.51f, -0.39f, -0.31f, 1.03f, -133, -0.12f, 0.85f, 72))
                .Key(18, P(-0.17f, -9, 0.47f, -0.45f, -0.68f, 0.89f, -149, 0.49f, 0.62f, 35), Ease.OutQuad)
                .Key(19, P(-0.18f, -11, 0.44f, -0.48f, -0.74f, 0.93f, -159, 0.7f, 0.53f, 11, 0.14f), Ease.Linear)
                .Key(20, P(-0.19f, -18, 0.41f, -0.51f, -0.72f, 0.93f, -169, 0.71f, 0.54f, -16, 0.06f), Ease.Linear)
                .Key(21, P(-0.2f, -19, 0.4f, -0.52f, -0.7f, 0.91f, -170, 0.44f, 0.78f, -25), Ease.Linear)
                .Key(23, P(-0.2f, -22, 0.39f, -0.53f, -0.66f, 0.89f, -171, 0.08f, 0.94f, -35))
                .Key(29, P(-0.18f, -23, 0.37f, -0.55f, -0.49f, 0.76f, -164, -0.08f, 1.09f, -38))
                .Key(35, P(-0.2f, -13, 0.35f, -0.57f, 0.35f, 0.56f, -137, -0.1f, 1.18f, 19))
                .Key(40, P(-0.08f, -3, 0.35f, -0.57f, 0.51f, 0.91f, -57, -0.12f, 1.28f, 98))
                .Key(45, P(-0.06f, -6, 0.45f, -0.57f, 0.73f, 0.95f, -44, -0.12f, 1.38f, 128))
                .Key(48, Rest(), Ease.InOutQuad)
                .Armour(5, 21)
                .Hit(18, 21, Kuro, 25, HitLevel.Mid, new Vector2(0.7f, -0.6f), stun: 40, hitstop: 13, shake: 0.34f, heavy: true, radius: 0.11f, postureMul: 2.5f).Vector(StrikeVector.HighOverhead)
                .Fx(15, 23, FxKind.TrailBlade).Fx(17, 17, FxKind.Dust).Sword().Cancel(35).CancelOnHit(31);

            // 3: bent back with the two behind his head, off both feet, and down over a long lunge. It leaves a rift, and does not throw the foe down: he may still choose where to be
            breach = new MoveDef(BreachId, "Overhead Breach", 52)
                .Key(4, P(-0.1f, 8, 0.51f, -0.51f, -0.52f, 1.07f, 117, -0.44f, 1.23f, 191))
                .Key(8, P(-0.12f, 17, 0.5f, -0.52f, -0.56f, 1.12f, 173, -0.39f, 1.35f, 205))
                .Key(13, P(-0.14f, 24, 0.48f, -0.54f, -0.55f, 1.19f, 191, -0.39f, 1.39f, 212))
                .Key(16, P(0.33f, 38, 0.38f, -0.71f, -0.51f, 1.66f, 193, -0.55f, 1.71f, 208).FootN(0.38f, 0.58f, -20f).FootF(-0.71f, 0.44f, -20f))
                .Key(18, P(0.12f, 14, 0.55f, -0.62f, -0.19f, 1.61f, 107, -0.16f, 1.66f, 120))
                .Key(19, P(-0.14f, 0, 0.56f, -0.64f, 0.1f, 1.35f, 57, 0.16f, 1.3f, 69), Ease.OutQuad)
                .Key(20, P(-0.23f, -15, 0.52f, -0.68f, 0.44f, 0.96f, 26, 0.38f, 0.91f, 35), Ease.Linear)
                .Key(21, P(-0.29f, -61, 0.48f, -0.72f, 0.24f, 0.16f, -22, 0.27f, 0.03f, -14), Ease.Linear)
                .Key(22, P(-0.3f, -69, 0.47f, -0.73f, 0.06f, 0.22f, -22, 0.05f, 0.07f, -14), Ease.Linear)
                .Key(24, P(-0.3f, -79, 0.46f, -0.74f, -0.18f, 0.39f, -26, -0.23f, 0.29f, -22))
                .Key(30, P(-0.32f, -81, 0.43f, -0.77f, -0.25f, 0.53f, -31, -0.3f, 0.48f, -29))
                .Key(37, P(-0.43f, -57, 0.43f, -0.77f, 0.31f, 0.42f, -17, 0.07f, 0.4f, -16))
                .Key(44, P(-0.31f, -25, 0.45f, -0.75f, 0.73f, 0.59f, -35, 0.08f, 1.08f, 119))
                .Key(48, P(-0.19f, -17, 0.5f, -0.66f, 0.77f, 0.75f, -42, -0.05f, 1.27f, 128))
                .Key(52, Rest(), Ease.InOutQuad)
                .Armour(0, 7).Unflinching(8, 23)
                .Hit(19, 22, Both, 34, HitLevel.Overhead, new Vector2(1.4f, -2.4f), stun: 46, hitstop: 15, shake: 0.6f, heavy: true, radius: 0.12f, postureMul: 3f).Vector(StrikeVector.HighOverhead)
                .Step(0, self => TenkaiRift.Watch(self)).Step(22, self => self.TearTheAir(1.3f, RiftHigh)).Step(Opens - 1, self => self.NoteBreach(true)).Step(BreachLifts, self => self.NoteBreach(false))
                .Fx(16, 24, FxKind.TrailBlade).Fx(16, 24, FxKind.TrailBladeN).Fx(21, 21, FxKind.Shockwave).Fx(21, 21, FxKind.Dust).Sword().Cancel(44).CancelOnHit(38);

            // ===================== WEAPON AND A DIRECTION =====================
            // forward, with no rift to go to: over a deep lunge, the black one first and the white one flung back
            lunge = new MoveDef(LungeId, "Long Thrust", 46)
                .Key(3, P(0.02f, 6, -0.06f, -0.34f, -0.22f, 1.42f, -74, -0.32f, 1.47f, 85))
                .Key(7, P(0.07f, 5, -0.2f, -0.06f, -0.31f, 1.45f, -105, -0.33f, 1.5f, 43))
                .Key(11, P(-0.03f, -3, -0.27f, 0.53f, -0.14f, 1.2f, -137, -0.25f, 1.29f, 12))
                .Key(14, P(-0.09f, -6, -0.34f, 0.65f, -0.03f, 1.09f, -144, -0.2f, 1.2f, 9))
                .Key(16, P(-0.15f, -16, -0.52f, 0.71f, -0.11f, 0.54f, -161, 0.06f, 0.91f, 3))
                .Key(17, P(-0.19f, -20, -0.59f, 0.65f, -0.28f, 0.5f, -166, 0.38f, 0.74f, 1), Ease.OutQuad)
                .Key(18, P(-0.17f, -24, -0.63f, 0.61f, -0.44f, 0.6f, -169, 0.75f, 0.52f, -6, 0.1f), Ease.Linear)
                .Key(19, P(-0.15f, -26, -0.66f, 0.58f, -0.49f, 0.67f, -170, 0.74f, 0.52f, -7, 0.09f), Ease.Linear)
                .Key(21, P(-0.15f, -27, -0.67f, 0.57f, -0.5f, 0.68f, -170, 0.68f, 0.53f, -7))
                .Key(27, P(-0.18f, -27, -0.68f, 0.55f, -0.52f, 0.7f, -165, 0.35f, 0.72f, -3))
                .Key(33, P(-0.02f, -15, -0.49f, 0.55f, 0.2f, 0.66f, -128, -0.08f, 1.19f, 49))
                .Key(38, P(-0.05f, -7, -0.47f, 0.55f, 0.72f, 0.96f, -57, -0.16f, 1.38f, 107))
                .Key(43, P(-0.06f, -7, 0.04f, -0.01f, 0.77f, 0.93f, -43, -0.17f, 1.4f, 128))
                .Key(46, Rest(), Ease.InOutQuad)
                .Armour(6, 19)
                .Hit(17, 19, Kuro, 23, HitLevel.Mid, new Vector2(1.3f, 0.2f), stun: 38, hitstop: 12, shake: 0.34f, heavy: true, radius: 0.1f, postureMul: 2.2f).Vector(StrikeVector.Thrust)
                .Fx(14, 21, FxKind.TrailBlade).Fx(16, 16, FxKind.Dust).Sword().Cancel(33).CancelOnHit(29);

            // back, with no rift to close: he is out of it, and a cut opens where he was
            retreat = new MoveDef("tenkai.retreat", "Hanging Retreat", 36)
                .Key(3, P(0.04f, -7, 0.6f, -0.44f, 0.62f, 0.81f, 3, 0.14f, 1.08f, 92))
                .Key(6, P(0.09f, -8, 0.69f, -0.29f, 0.58f, 0.84f, 72, 0.32f, 1.13f, 24))
                .Key(8, P(0.24f, -10, 0.68f, -0.1f, 0.58f, 1, 157, 0.32f, 1.26f, -40).FootN(0.68f, 0.3f, -20f))
                .Key(11, P(0.35f, -11, 0.65f, 0.03f, 0.6f, 1.1f, 201, 0.32f, 1.41f, -61).FootN(0.65f, 0.39f, -20f).FootF(0.03f, 0.29f, -20f))
                .Key(15, P(0.37f, -12, 0.59f, -0.24f, 0.6f, 1.08f, 214, 0.31f, 1.45f, -65).FootN(0.59f, 0.35f, -20f))
                .Key(20, P(0, -14, 0.39f, -0.67f, 0.56f, 0.67f, 204, 0.22f, 1.1f, -61))
                .Key(25, P(0.06f, -22, 0.47f, -0.59f, 0.46f, 0.63f, 162, 0.06f, 1.34f, -31))
                .Key(31, P(0.06f, -12, 0.51f, -0.55f, 0.56f, 0.75f, -38, -0.15f, 1.52f, 117))
                .Key(36, Rest(), Ease.InOutQuad)
                .Step(1, self => self.LeaveCut()).Step(LeftCuts, self => self.CutLeft())
                .Invuln(6, 16).Fx(3, 9, FxKind.TrailBlade).Fx(3, 9, FxKind.TrailBladeN).Fx(5, 16, FxKind.AfterImage).Fx(5, 5, FxKind.Dust).Sword().Cancel(20);

            // down: he slides in on his knee, and the black one goes round him just over the deck. The foe keeps its feet, so that the launcher follows
            draw = new MoveDef(DrawId, "Low Draw", 46)
                .Key(3, P(-0.18f, -7, 0.11f, -0.14f, 0.13f, 0.94f, -40, -0.05f, 0.92f, 149))
                .Key(7, P(-0.02f, -15, -0.07f, 0.35f, 0.02f, 1.18f, -26, -0.03f, 1.03f, 174))
                .Key(11, P(-0.11f, -17, -0.17f, 0.66f, 0.09f, 1.13f, -18, 0.05f, 0.95f, 186))
                .Key(13, P(-0.13f, -17, -0.24f, 0.67f, 0.13f, 1.11f, -17, 0.08f, 0.93f, 188))
                .Key(15, P(-0.12f, -14, -0.34f, 0.57f, 0.66f, 1.04f, -62, 0.32f, 0.92f, 331))
                .Key(16, P(-0.12f, -12, -0.37f, 0.55f, 0.7f, 0.94f, -114, 0.41f, 0.91f, 346), Ease.OutQuad)
                .Key(17, P(-0.11f, -9, -0.38f, 0.54f, 0.68f, 0.92f, -114, 0.44f, 0.9f, 347), Ease.Linear)
                .Key(18, P(-0.07f, -8, -0.41f, 0.51f, 0.45f, 0.82f, -146, 0.55f, 0.66f, 352), Ease.Linear)
                .Key(19, P(-0.05f, -8, -0.41f, 0.5f, 0.35f, 0.79f, -153, 0.38f, 0.79f, 355), Ease.Linear)
                .Key(21, P(0, -10, -0.43f, 0.49f, 0.22f, 0.77f, -160, 0.12f, 0.92f, 357))
                .Key(27, P(0.01f, -11, -0.45f, 0.47f, 0.03f, 0.68f, -160, -0.13f, 1.05f, 366))
                .Key(33, P(0.05f, 3, -0.46f, 0.45f, 0.21f, 0.65f, -124, -0.27f, 1.4f, 429))
                .Key(38, P(-0.04f, -2, -0.47f, 0.45f, 0.69f, 0.77f, -45, -0.17f, 1.35f, 474))
                .Key(43, P(-0.07f, -8, 0.04f, -0.06f, 0.76f, 0.87f, -44, -0.15f, 1.38f, 488))
                .Key(46, Rest(0, 1), Ease.InOutQuad)
                .Hit(16, 19, Kuro, 17, HitLevel.Low, new Vector2(0.5f, 0f), stun: 38, hitstop: 11, shake: 0.26f, otg: true, heavy: true, radius: 0.1f, postureMul: 1.9f).Vector(StrikeVector.Low)
                .Fx(13, 21, FxKind.TrailBlade).Fx(15, 15, FxKind.Dust).Sword().Cancel(32).CancelOnHit(28);

            // up: both from behind his heels, straight up through him
            rise = new MoveDef(RiseId, "Vertical Split", 50)
                .Key(3, P(-0.04f, 16, 0.48f, -0.44f, -0.32f, 1.19f, -72, -0.35f, 1.32f, 162))
                .Key(7, P(-0.04f, 16, 0.17f, 0.02f, -0.21f, 1.05f, -118, -0.32f, 1.19f, 201))
                .Key(11, P(-0.01f, 14, -0.27f, 0.47f, -0.01f, 0.92f, -127, -0.19f, 1.09f, 244))
                .Key(14, P(-0.07f, 14, -0.35f, 0.51f, 0.13f, 0.71f, -131, -0.13f, 0.99f, 235))
                .Key(16, P(-0.07f, 20, -0.47f, 0.39f, 0.28f, 0.9f, -54, 0.06f, 0.96f, 313))
                .Key(17, P(-0.05f, 25, -0.52f, 0.34f, 0.34f, 0.97f, -45, 0.17f, 1.03f, 347), Ease.OutQuad)
                .Key(18, P(-0.03f, 28, -0.54f, 0.32f, 0.13f, 1.15f, -13, 0.2f, 1.15f, 377), Ease.Linear)
                .Key(19, P(0, 19, -0.54f, 0.28f, 0.07f, 1.29f, 51, 0.14f, 1.33f, 430), Ease.Linear)
                .Key(20, P(0.03f, 11, -0.52f, 0.26f, 0.06f, 1.4f, 69, 0.12f, 1.43f, 445), Ease.Linear)
                .Key(22, P(0.07f, 10, -0.47f, 0.24f, -0.02f, 1.62f, 90, 0.01f, 1.6f, 464))
                .Key(28, P(0.08f, 5, -0.46f, 0.22f, 0, 1.66f, 89, 0.03f, 1.64f, 474))
                .Key(35, P(-0.03f, -8, -0.47f, 0.21f, 0.74f, 1.1f, 32, 0.25f, 1.2f, 486))
                .Key(42, P(-0.02f, -14, -0.47f, 0.21f, 0.72f, 0.92f, -41, 0.01f, 1.41f, 489))
                .Key(46, P(-0.03f, -13, -0.07f, -0.09f, 0.75f, 0.92f, -45, -0.07f, 1.43f, 489))
                .Key(50, Rest(0, 1), Ease.InOutQuad)
                .Armour(5, 20)
                .Hit(17, 20, Both, 24, HitLevel.Mid, new Vector2(0.8f, 7.6f), stun: 38, hitstop: 13, shake: 0.42f, launch: true, knockdown: true, heavy: true, radius: 0.11f, postureMul: 2.2f)
                .Vector(StrikeVector.Upward)
                .Fx(14, 23, FxKind.TrailBlade).Fx(14, 23, FxKind.TrailBladeN).Fx(16, 16, FxKind.Dust).Sword().JumpCancel(27);

            // in the air: both from behind his back, and they stay out before him until he lands on them
            cleave = new MoveDef("tenkai.cleave", "Falling Cleave", 42)
                .Key(2, P(0.25f, 0, -0.09f, -0.15f, -0.22f, 1.81f, 15, -0.25f, 1.75f, 148).FootN(-0.09f, 0.69f, -20f))
                .Key(5, P(0.25f, -2, 0.25f, -0.28f, -0.11f, 1.73f, 120, -0.1f, 1.84f, 177).FootN(0.25f, 0.55f, -20f))
                .Key(8, P(0.22f, 2, 0.33f, -0.36f, 0.14f, 1.82f, 207, -0.02f, 1.85f, 227).FootF(-0.36f, 0.35f, -20f))
                .Key(9, P(0.22f, 2, 0.33f, -0.36f, 0.14f, 1.82f, 207, -0.02f, 1.85f, 227).FootF(-0.36f, 0.35f, -20f))
                .Key(11, P(0.26f, 4, 0.19f, -0.24f, 0.13f, 1.81f, 112, 0.12f, 1.83f, 139).FootF(-0.24f, 0.6f, -20f))
                .Key(12, P(0.21f, 3, 0.16f, -0.11f, 0.22f, 1.76f, 55, 0.23f, 1.7f, 84).FootF(-0.11f, 0.59f, -20f), Ease.OutQuad)
                .Key(13, P(0.21f, 3, 0.16f, -0.11f, 0.22f, 1.76f, 55, 0.23f, 1.7f, 84).FootF(-0.11f, 0.59f, -20f), Ease.Linear)
                .Key(14, P(0.19f, 2, 0.15f, -0.02f, 0.29f, 1.71f, 37, 0.28f, 1.63f, 64).FootF(-0.02f, 0.54f, -20f), Ease.Linear)
                .Key(15, P(0.16f, 0, 0.14f, 0.06f, 0.34f, 1.65f, 19, 0.32f, 1.56f, 45).FootF(0.06f, 0.5f, -20f), Ease.Linear)
                .Key(16, P(0.15f, -1, 0.13f, 0.15f, 0.37f, 1.59f, 2, 0.36f, 1.5f, 26).FootF(0.15f, 0.44f, -20f), Ease.Linear)
                .Key(17, P(0.13f, -3, 0.11f, 0.24f, 0.39f, 1.52f, -13, 0.4f, 1.43f, 10).FootF(0.24f, 0.39f, -20f), Ease.Linear)
                .Key(18, P(0.13f, -3, 0.11f, 0.24f, 0.39f, 1.52f, -13, 0.4f, 1.43f, 10).FootF(0.24f, 0.39f, -20f), Ease.Linear)
                .Key(19, P(0.13f, -4, 0.09f, 0.33f, 0.61f, 1.43f, -25, 0.43f, 1.36f, -4).FootF(0.33f, 0.33f, -20f), Ease.Linear)
                .Key(20, P(0.12f, -6, 0.07f, 0.41f, 0.45f, 1.37f, -35, 0.46f, 1.28f, -15, 0.02f).FootF(0.41f, 0.29f, -20f), Ease.Linear)
                .Key(22, P(0.11f, -8, 0.04f, 0.49f, 0.54f, 1.23f, -44, 0.48f, 1.19f, -26, 0.04f), Ease.Linear)
                .Key(26, P(0.1f, -12, -0.11f, 0.52f, 0.38f, 0.77f, -57, 0.44f, 0.69f, -51, 0.2f), Ease.Linear)
                .Key(28, P(0.1f, -13, -0.17f, 0.5f, 0.33f, 0.71f, -52, 0.37f, 0.64f, -51))
                .Key(30, P(0.09f, -11, -0.34f, 0.38f, 0.19f, 0.66f, -50, -0.04f, 0.61f, -50))
                .Key(34, P(0.07f, 2, -0.62f, 0.03f, 0.06f, 0.64f, -49, -0.35f, 1.16f, -38))
                .Key(38, P(-0.01f, 5, -0.17f, -0.29f, 0.35f, 0.71f, -47, -0.35f, 1.36f, 30))
                .Key(40, P(-0.13f, 0, 0.56f, -0.63f, 0.73f, 0.81f, -43, -0.28f, 1.32f, 90))
                .Key(42, Rest(), Ease.InOutQuad)
                .Hit(12, 26, Both, 25, HitLevel.Overhead, new Vector2(1.8f, -1.4f), stun: 34, hitstop: 13, shake: 0.42f, knockdown: true, heavy: true, radius: 0.11f, postureMul: 2.3f)
                .Vector(StrikeVector.HighOverhead)
                .Fx(9, 26, FxKind.TrailBlade).Fx(9, 26, FxKind.TrailBladeN).Sword().Air();

            // ===================== PUNCH: THE WHITE ONE =====================
            // level and far, and his feet with it: in, through, out
            white = new MoveDef("tenkai.white", "White Draw", 40)
                .Key(3, P(-0.01f, 7, 0.05f, -0.34f, 0.28f, 1.24f, -83, 0.2f, 1.33f, 136))
                .Key(6, P(-0.03f, 9, -0.07f, 0.21f, -0.11f, 1.28f, -125, -0.17f, 1.4f, 144))
                .Key(9, P(0.02f, 21, -0.24f, 0.32f, -0.38f, 1.02f, -155, -0.38f, 1.27f, 150))
                .Key(11, P(-0.02f, 26, -0.41f, 0.43f, -0.38f, 0.89f, -165, -0.39f, 1.14f, 152))
                .Key(13, P(-0.09f, 14, -0.55f, 0.49f, 0.28f, 0.58f, -117, -0.04f, 0.9f, 155))
                .Key(14, P(-0.18f, -14, -0.67f, 0.43f, 0.36f, 0.48f, 0, 0.48f, 0.42f, 161, 0.08f), Ease.OutQuad)
                .Key(15, P(-0.19f, -20, -0.7f, 0.4f, 0.41f, 0.47f, -2, 0.36f, 0.68f, 162, 0.08f), Ease.Linear)
                .Key(16, P(-0.2f, -25, -0.74f, 0.36f, 0.44f, 0.52f, -5, 0.25f, 0.72f, 166), Ease.Linear)
                .Key(17, P(-0.2f, -25, -0.75f, 0.35f, 0.31f, 0.8f, -7, 0.21f, 0.74f, 166), Ease.Linear)
                .Key(19, P(-0.19f, -26, -0.76f, 0.34f, 0.27f, 0.86f, -10, 0.16f, 0.79f, 166))
                .Key(23, P(-0.21f, -24, -0.77f, 0.33f, 0.2f, 0.91f, -8, 0.11f, 0.82f, 162))
                .Key(29, P(-0.54f, -15, -0.79f, 0.31f, 0.7f, 0.51f, -24, 0.02f, 0.87f, 141))
                .Key(34, P(-0.66f, -15, -0.79f, 0.31f, 0.79f, 0.28f, -18, 0.04f, 0.74f, 130))
                .Key(37, P(-0.16f, -13, -0.32f, 0, 0.79f, 0.81f, -44, -0.05f, 1.3f, 129).FootN(-0.32f, 0.45f, -20f).FootF(0, 0.45f, -20f))
                .Key(40, Rest(), Ease.InOutQuad)
                .Hit(14, 17, Shiro, 14, HitLevel.High, new Vector2(0.5f, 0f), stun: 31, hitstop: 9, shake: 0.18f, radius: 0.12f, postureMul: 1.2f).Vector(StrikeVector.Mid)
                .Fx(11, 19, FxKind.TrailBladeN).Fx(13, 13, FxKind.Dust).Sword().Cancel(28).CancelOnHit(24);

            split = new MoveDef("tenkai.split", "Rising Split", 44)
                .Key(3, P(-0.2f, -28, -0.24f, 0.51f, -0.52f, 0.76f, -144, 0.11f, 0.76f, -40))
                .Key(7, P(-0.17f, -28, 0.29f, 0.32f, -0.15f, 0.89f, -127, -0.14f, 0.91f, -134))
                .Key(11, P(-0.15f, -27, 0.64f, 0.06f, 0, 0.82f, -131, -0.2f, 0.93f, -131))
                .Key(13, P(-0.16f, -27, 0.73f, -0.03f, 0.01f, 0.88f, -44, -0.45f, 0.81f, -131))
                .Key(15, P(-0.2f, -25, 0.86f, -0.2f, 0.27f, 0.78f, -18, -0.55f, 0.78f, -153))
                .Key(16, P(-0.19f, -24, 0.79f, -0.27f, 0.51f, 0.55f, 16, -0.58f, 0.77f, -165, 0.02f), Ease.OutQuad)
                .Key(17, P(-0.2f, -22, 0.75f, -0.31f, 0.57f, 0.53f, 52, -0.58f, 0.7f, -173, 0.12f), Ease.Linear)
                .Key(18, P(-0.19f, -20, 0.72f, -0.34f, 0.58f, 0.55f, 70, -0.53f, 0.64f, -178, 0.16f), Ease.Linear)
                .Key(20, P(-0.17f, -19, 0.71f, -0.35f, 0.68f, 0.62f, 72, -0.45f, 0.58f, -187))
                .Key(25, P(-0.14f, -18, 0.68f, -0.38f, 0.7f, 0.71f, 75, -0.37f, 0.57f, -196))
                .Key(31, P(-0.08f, -15, 0.67f, -0.4f, 0.75f, 0.93f, 32, -0.12f, 1.1f, -216))
                .Key(37, P(0, -15, 0.66f, -0.4f, 0.81f, 1, -37, -0.13f, 1.45f, -230))
                .Key(41, P(-0.04f, -13, 0.61f, -0.48f, 0.8f, 0.95f, -44, -0.14f, 1.42f, -232))
                .Key(44, Rest(0, -1), Ease.InOutQuad)
                .Hit(16, 18, Shiro, 19, HitLevel.Mid, new Vector2(0.7f, 0.3f), stun: 38, hitstop: 11, shake: 0.28f, heavy: true, radius: 0.11f, postureMul: 1.5f).Vector(StrikeVector.Upward)
                .Fx(13, 20, FxKind.TrailBladeN).Fx(15, 15, FxKind.Dust).Sword().Cancel(31).CancelOnHit(27);

            // once right round. Held back to the full, the air is torn where the point went, whoever was there
            horizon = new MoveDef(HorizonId, "White Horizon", 52)
                .Key(4, P(-0.05f, 8, -0.25f, -0.79f, 0.46f, 0.75f, -82, -0.24f, 0.98f, 62))
                .Key(8, P(0.11f, 9, -0.35f, 0.1f, 0.22f, 0.86f, -164, -0.39f, 1.21f, 7))
                .Key(13, P(0.18f, 10, -0.31f, 0.42f, 0.13f, 0.89f, -165, -0.4f, 1.29f, 6))
                .Key(16, P(-0.02f, 14, -0.28f, 0.7f, -0.08f, 0.54f, -155, -0.42f, 1.12f, 9))
                .Key(18, P(0.06f, 1, -0.31f, 0.62f, -0.54f, 0.78f, -8, 0.4f, 1.24f, 169))
                .Key(19, P(-0.08f, -22, -0.39f, 0.54f, -0.27f, 1.19f, 4, 0.05f, 1.07f, 170), Ease.OutQuad)
                .Key(20, P(-0.07f, -31, -0.42f, 0.51f, -0.12f, 1.25f, 5, -0.14f, 1.15f, 171), Ease.Linear)
                .Key(21, P(-0.05f, -39, -0.46f, 0.47f, 0.08f, 1.3f, 6, -0.54f, 1.1f, 171), Ease.Linear)
                .Key(22, P(-0.05f, -41, -0.47f, 0.46f, 0.21f, 1.28f, 6, -0.57f, 1.09f, 171), Ease.Linear)
                .Key(24, P(-0.05f, -40, -0.47f, 0.45f, 0.24f, 1.28f, 8, -0.58f, 1.06f, 170))
                .Key(30, P(-0.07f, -30, -0.49f, 0.43f, 0.37f, 1.01f, 8, -0.52f, 0.92f, 162))
                .Key(37, P(-0.08f, -10, -0.51f, 0.42f, 0.74f, 0.74f, -18, -0.62f, 0.88f, 146))
                .Key(44, P(-0.13f, 3, -0.51f, 0.42f, 0.75f, 0.86f, -42, -0.26f, 1.31f, 129))
                .Key(48, P(-0.1f, -4, 0.02f, -0.07f, 0.77f, 0.89f, -43, -0.21f, 1.36f, 90))
                .Key(52, Rest(), Ease.InOutQuad)
                .Armour(6, 22)
                .Hit(19, 22, Shiro, 27, HitLevel.Mid, new Vector2(2.6f, 0.6f), stun: 42, hitstop: 13, shake: 0.42f, heavy: true, radius: 0.13f, postureMul: 1.8f).Vector(StrikeVector.Mid)
                .Step(0, self => TenkaiRift.Watch(self)).Step(22, self => self.TearTheAir(1.5f, HorizonHigh))
                .Fx(16, 24, FxKind.TrailBladeN).Fx(18, 18, FxKind.Dust).Sword().Cancel(38).CancelOnHit(34);

            // forward: one straight line from his rear heel to the point, the furthest he reaches
            reach = new MoveDef("tenkai.reach", "White Reach", 44)
                .Key(3, P(-0.05f, 9, 0.55f, -0.46f, 0.12f, 1.08f, -36, -0.05f, 1.07f, 138))
                .Key(7, P(-0.03f, 24, 0.46f, -0.19f, -0.14f, 1.2f, -13, -0.22f, 1.1f, 152))
                .Key(11, P(-0.02f, 25, 0.46f, -0.28f, -0.21f, 1.27f, -5, -0.22f, 1.11f, 157))
                .Key(13, P(-0.02f, 25, 0.5f, -0.41f, -0.2f, 1.26f, -4, -0.21f, 1.11f, 159))
                .Key(15, P(-0.08f, -11, 0.6f, -0.67f, 0.69f, 1.13f, -2, 0.31f, 1.03f, 167))
                .Key(16, P(-0.21f, -26, 0.57f, -0.77f, 0.73f, 0.77f, 0, 0.43f, 0.8f, 170, 0.1f), Ease.OutQuad)
                .Key(17, P(-0.32f, -30, 0.52f, -0.82f, 0.71f, 0.55f, 0, 0.38f, 0.65f, 175, 0.03f), Ease.Linear)
                .Key(18, P(-0.41f, -30, 0.5f, -0.84f, 0.44f, 0.65f, -1, 0.3f, 0.57f, 176), Ease.Linear)
                .Key(20, P(-0.44f, -28, 0.49f, -0.85f, 0.37f, 0.65f, -3, 0.24f, 0.55f, 176))
                .Key(25, P(-0.5f, -22, 0.47f, -0.87f, 0.26f, 0.51f, -1, 0.19f, 0.53f, 172))
                .Key(31, P(-0.5f, -8, 0.47f, -0.87f, 0.56f, 0.36f, -25, 0.07f, 0.63f, 151))
                .Key(37, P(-0.7f, -13, 0.47f, -0.87f, 0.71f, 0.24f, -16, -0.01f, 0.73f, 131))
                .Key(41, P(-0.35f, -12, 0.51f, -0.71f, 0.76f, 0.61f, -33, -0.09f, 1.12f, 128))
                .Key(44, Rest(), Ease.InOutQuad)
                .Hit(16, 18, Shiro, 18, HitLevel.High, new Vector2(1.1f, 0f), stun: 36, hitstop: 10, shake: 0.24f, heavy: true, radius: 0.1f, postureMul: 1.3f).Vector(StrikeVector.Thrust)
                .Fx(13, 20, FxKind.TrailBladeN).Fx(15, 15, FxKind.Dust).Sword().Cancel(31).CancelOnHit(27);

            pearl = new MoveDef("tenkai.pearl", "Pearl Reaping", 42)
                .Key(3, P(-0.38f, -22, 0.59f, -0.53f, 0.61f, 0.62f, -141, 0.25f, 0.78f, 135))
                .Key(6, P(-0.32f, -23, 0.54f, -0.53f, 0.43f, 0.83f, -135, 0.31f, 0.8f, 142))
                .Key(10, P(-0.3f, -20, 0.43f, -0.16f, 0.64f, 0.71f, -154, 0.38f, 0.75f, 151))
                .Key(12, P(-0.34f, -20, 0.35f, 0.04f, 0.68f, 0.65f, -156, 0.4f, 0.69f, 152))
                .Key(14, P(-0.39f, -20, 0.21f, 0.7f, 0.73f, 0.71f, -34, 0.46f, 0.64f, 158))
                .Key(15, P(-0.39f, -20, 0.16f, 0.7f, 0.62f, 0.79f, -15, 0.47f, 0.66f, 161), Ease.OutQuad)
                .Key(16, P(-0.41f, -19, 0.14f, 0.68f, 0.46f, 0.81f, -14, 0.47f, 0.65f, 164), Ease.Linear)
                .Key(17, P(-0.42f, -18, 0.11f, 0.65f, 0.37f, 0.76f, -13, 0.43f, 0.63f, 167), Ease.Linear)
                .Key(18, P(-0.43f, -18, 0.1f, 0.64f, 0.35f, 0.75f, -13, 0.43f, 0.62f, 167), Ease.Linear)
                .Key(20, P(-0.44f, -19, 0.09f, 0.63f, 0.33f, 0.74f, -14, 0.41f, 0.62f, 167))
                .Key(25, P(-0.44f, -19, 0.07f, 0.61f, 0.32f, 0.76f, -16, 0.39f, 0.67f, 160))
                .Key(30, P(-0.41f, -16, 0.07f, 0.61f, 0.41f, 0.79f, -27, 0.35f, 0.76f, 146))
                .Key(35, P(-0.2f, -22, 0.07f, 0.61f, 0.87f, 0.72f, -40, 0.16f, 1.26f, 130))
                .Key(39, P(-0.14f, -18, 0.31f, 0.02f, 0.86f, 0.8f, -43, -0.02f, 1.35f, 128))
                .Key(42, Rest(), Ease.InOutQuad)
                .Hit(15, 18, Shiro, 13, HitLevel.Low, new Vector2(0.4f, 0f), stun: 35, hitstop: 9, shake: 0.18f, otg: true, radius: 0.11f, postureMul: 1.2f).Vector(StrikeVector.Low)
                .Fx(12, 20, FxKind.TrailBladeN).Sword().Cancel(30).CancelOnHit(26);

            // back: on his way out already, and it is what he leaves them with
            fade = new MoveDef("tenkai.fade", "Parting Pearl", 42)
                .Key(3, P(-0.06f, 3, 0.33f, -0.49f, -0.03f, 0.47f, -136, 0.65f, 0.86f, 143))
                .Key(6, P(-0.03f, 5, 0.37f, -0.45f, -0.13f, 0.48f, -135, 0.37f, 1.34f, 161))
                .Key(9, P(0, 4, 0.39f, -0.43f, -0.05f, 0.54f, -152, 0.21f, 1.48f, 170))
                .Key(11, P(0.07f, 4, 0.45f, -0.38f, 0.01f, 0.66f, -160, 0.13f, 1.61f, 172))
                .Key(13, P(0.11f, 1, 0.58f, -0.24f, 0.29f, 0.9f, -156, -0.11f, 1.72f, 175))
                .Key(14, P(0.21f, -2, 0.57f, -0.35f, 0.5f, 1.48f, 0, -0.22f, 1.8f, 177, 0.07f), Ease.OutQuad)
                .Key(15, P(0.01f, -3, 0.57f, -0.61f, 0.53f, 1.33f, 2, -0.17f, 1.57f, 178, 0.11f), Ease.Linear)
                .Key(16, P(-0.08f, -3, 0.47f, -0.69f, 0.54f, 1.22f, 2, -0.1f, 1.44f, 176, 0.11f), Ease.Linear)
                .Key(18, P(0.01f, -4, 0.36f, -0.61f, 0.73f, 1.22f, 2, -0.07f, 1.48f, 171))
                .Key(23, P(0.03f, -5, 0.37f, -0.45f, 0.7f, 1.13f, -3, -0.1f, 1.34f, 164))
                .Key(29, P(0.02f, -6, 0.53f, -0.57f, 0.69f, 0.99f, -22, -0.14f, 1.27f, 145))
                .Key(35, P(0.03f, -4, 0.53f, -0.57f, 0.75f, 1.03f, -42, -0.18f, 1.48f, 129))
                .Key(39, P(-0.03f, -7, 0.54f, -0.57f, 0.77f, 0.96f, -43, -0.17f, 1.44f, 128))
                .Key(42, Rest(), Ease.InOutQuad)
                .Hit(14, 16, Shiro, 13, HitLevel.Mid, new Vector2(0.9f, 0f), stun: 34, hitstop: 9, shake: 0.18f, radius: 0.13f, postureMul: 1.1f).Vector(StrikeVector.Mid)
                .Fx(11, 18, FxKind.TrailBladeN).Fx(13, 13, FxKind.Dust).Fx(12, 18, FxKind.AfterImage).Sword().Cancel(29).CancelOnHit(25);

            // ===================== BOTH, WHERE THE TWO ARE PLAYED IN TURN =====================
            cross = new MoveDef(CrossId, "Crossed Heavens", 50)
                .Key(4, P(0.17f, -7, 0.28f, -0.27f, 0, 1.24f, -74, -0.1f, 1.08f, 31))
                .Key(8, P(0.2f, -9, 0.38f, -0.21f, -0.02f, 1.52f, -118, -0.18f, 1.49f, 126))
                .Key(12, P(0.14f, -8, 0.41f, -0.19f, -0.04f, 1.44f, -138, -0.14f, 1.54f, 168))
                .Key(15, P(0.1f, -6, 0.42f, -0.3f, 0.02f, 1.52f, -137, -0.08f, 1.59f, 160))
                .Key(17, P(0.05f, -2, 0.41f, -0.41f, 0.28f, 1.61f, -87, 0.13f, 1.59f, 95))
                .Key(18, P(0.02f, 0, 0.37f, -0.45f, 0.56f, 1.63f, -64, 0.28f, 1.52f, 66, 0.07f), Ease.OutQuad)
                .Key(19, P(-0.01f, 0, 0.35f, -0.47f, 0.71f, 1.46f, -35, 0.45f, 1.37f, 36, 0.17f), Ease.Linear)
                .Key(20, P(-0.05f, -2, 0.33f, -0.5f, 0.61f, 0.94f, 12, 0.46f, 1.04f, -7, 0.05f), Ease.Linear)
                .Key(21, P(-0.06f, -3, 0.32f, -0.5f, 0.49f, 0.79f, 20, 0.52f, 0.83f, -13, 0.02f), Ease.Linear)
                .Key(23, P(-0.07f, -7, 0.31f, -0.51f, 0.28f, 0.65f, 28, 0.36f, 0.53f, -21))
                .Key(29, P(-0.09f, -15, 0.3f, -0.53f, -0.25f, 0.7f, 27, -0.07f, 0.82f, -19))
                .Key(35, P(-0.07f, -19, 0.29f, -0.53f, 0.29f, 0.94f, -9, 0.06f, 1.07f, 35))
                .Key(42, P(-0.01f, -17, 0.29f, -0.53f, 0.72f, 0.94f, -44, 0.06f, 1.41f, 123))
                .Key(47, P(-0.05f, -13, 0.45f, -0.55f, 0.77f, 0.91f, -44, -0.09f, 1.42f, 129))
                .Key(50, Rest(), Ease.InOutQuad)
                .Armour(5, 21)
                .Hit(18, 21, Both, 32, HitLevel.Mid, new Vector2(2.4f, 3.8f), stun: 42, hitstop: 15, shake: 0.54f, knockdown: true, heavy: true, radius: 0.13f, postureMul: 2.6f).Vector(StrikeVector.Mid)
                .Fx(15, 24, FxKind.TrailBlade).Fx(15, 24, FxKind.TrailBladeN).Fx(17, 17, FxKind.Dust).Fx(18, 18, FxKind.Shockwave).Sword().Cancel(40).CancelOnHit(36);

            // the two crossed before him and all of him gathered behind them; then they are flung apart, and every rift there is goes with them
            sever = new MoveDef(SeverId, "Dual-Horizon Sever", 62)
                .Key(4, P(-0.16f, -15, 0.56f, -0.63f, 0.84f, 0.83f, 17, -0.01f, 1.13f, 104))
                .Key(6, P(-0.19f, -18, 0.54f, -0.71f, 0.84f, 0.8f, 46, 0.12f, 0.95f, 92))
                .Key(10, P(-0.25f, -22, 0.53f, -0.71f, 0.8f, 0.72f, 88, 0.37f, 0.88f, 74))
                .Key(13, P(-0.26f, -24, 0.53f, -0.71f, 0.8f, 0.68f, 99, 0.39f, 0.86f, 69))
                .Key(20, P(-0.28f, -29, 0.53f, -0.71f, 0.81f, 0.61f, 113, 0.41f, 0.83f, 63))
                .Key(21, P(-0.28f, -29, 0.53f, -0.71f, 0.81f, 0.61f, 113, 0.41f, 0.83f, 63))
                .Key(27, P(-0.2f, -20, 0.35f, -0.37f, 0.47f, 0.41f, 146, 0.44f, 0.91f, 41))
                .Key(29, P(-0.18f, -14, 0.18f, -0.01f, 0.07f, 0.37f, 169, 0.48f, 0.94f, 23))
                .Key(31, P(-0.24f, -3, -0.32f, 0.5f, -0.6f, 0.58f, 195, 0.79f, 0.82f, -9))
                .Key(32, P(-0.28f, 0, -0.52f, 0.48f, -0.75f, 0.73f, 199, 0.8f, 0.81f, -15, 0.06f), Ease.OutQuad)
                .Key(33, P(-0.29f, -2, -0.58f, 0.42f, -0.71f, 0.71f, 201, 0.7f, 0.82f, -18, 0.03f), Ease.Linear)
                .Key(34, P(-0.3f, -7, -0.62f, 0.38f, -0.66f, 0.7f, 203, 0.49f, 0.84f, -21), Ease.Linear)
                .Key(35, P(-0.31f, -9, -0.63f, 0.37f, -0.63f, 0.7f, 204, 0.47f, 0.83f, -21), Ease.Linear)
                .Key(37, P(-0.32f, -10, -0.63f, 0.37f, -0.59f, 0.69f, 204, 0.43f, 0.81f, -21))
                .Key(43, P(-0.3f, -12, -0.66f, 0.34f, -0.38f, 0.43f, 212, 0.36f, 0.78f, -16))
                .Key(49, P(-0.33f, -8, -0.67f, 0.33f, 0.32f, 0.24f, 215, 0.04f, 0.84f, 47))
                .Key(54, P(-0.19f, -6, -0.62f, 0.29f, 0.77f, 0.8f, 317, -0.18f, 1.27f, 128).FootN(-0.62f, 0.27f, -20f).FootF(0.29f, 0.27f, -20f))
                .Key(59, P(-0.16f, -9, 0.17f, -0.28f, 0.78f, 0.82f, 317, -0.16f, 1.31f, 128))
                .Key(62, Rest(1, 0), Ease.InOutQuad)
                .Unflinching(4, 36)
                .Hit(32, 35, Both, 30, HitLevel.Mid, new Vector2(3.4f, 4.6f), stun: 44, hitstop: 16, shake: 0.7f, knockdown: true, heavy: true, radius: 0.16f, postureMul: 3f).Vector(StrikeVector.Mid)
                .Step(0, self => TenkaiRift.Watch(self)).Step(SeverCuts, self => self.SeverRifts())
                .Fx(6, 30, FxKind.ChargeDark).Fx(28, 34, FxKind.AfterImage).Fx(30, 38, FxKind.TrailBlade).Fx(30, 38, FxKind.TrailBladeN).Fx(32, 32, FxKind.Shockwave).Fx(31, 31, FxKind.Dust).Sword().Cancel(54).CancelOnHit(50);

            // ===================== THE SPECIAL =====================
            // coiled low over the rear leg with both flung out behind him, and up through the foe into the sky, which tears
            sky = new MoveDef(SkyId, "Tearing Sky", 54)
                .Key(4, P(-0.16f, -33, 0.54f, -0.56f, 0.39f, 0.33f, -140, -0.14f, 1.15f, 166))
                .Key(8, P(-0.27f, -9, 0.57f, -0.53f, -0.51f, 0.35f, -146, -0.49f, 0.57f, 193))
                .Key(13, P(-0.33f, -38, 0.59f, -0.51f, -0.51f, 0.34f, -150, -0.38f, 0.43f, 208))
                .Key(17, P(-0.25f, -40, 0.66f, -0.78f, -0.2f, 0.45f, -122, -0.23f, 0.38f, 225))
                .Key(19, P(-0.23f, -35, 0.55f, -0.83f, 0.84f, 0.55f, -1, 0.77f, 0.41f, 376))
                .Key(20, P(-0.16f, -28, 0.37f, -0.78f, 0.9f, 0.87f, 22, 0.55f, 0.99f, 398, 0.2f).FootF(-0.78f, 0.31f, -20f), Ease.OutQuad)
                .Key(21, P(0.06f, -16, 0.3f, -0.68f, 0.8f, 1.16f, 35, 0.46f, 1.36f, 411, 0.08f).FootF(-0.68f, 0.43f, -20f), Ease.Linear)
                .Key(22, P(0.36f, 25, -0.21f, -0.19f, 0.09f, 1.89f, 58, 0.02f, 1.87f, 432).FootN(-0.21f, 0.3f, -20f).FootF(-0.19f, 0.64f, -20f), Ease.Linear)
                .Key(23, P(0.44f, 28, -0.23f, -0.07f, -0.08f, 1.99f, 67, -0.11f, 2, 440).FootN(-0.23f, 0.33f, -20f).FootF(-0.07f, 0.7f, -20f), Ease.Linear)
                .Key(25, P(0.48f, 30, -0.23f, 0.15f, -0.29f, 1.97f, 79, -0.32f, 2.04f, 453).FootN(-0.23f, 0.39f, -20f).FootF(0.15f, 0.75f, -20f))
                .Key(32, P(0.34f, 22, 0.3f, -0.05f, 0.03f, 1.95f, 75, -0.24f, 1.99f, 460).FootN(0.3f, 0.31f, -20f).FootF(-0.05f, 0.67f, -20f))
                .Key(39, P(-0.1f, -1, 0.53f, -0.57f, 0.71f, 1.1f, 47, 0.22f, 1.23f, 477))
                .Key(45, P(-0.06f, -14, 0.53f, -0.57f, 0.78f, 0.92f, -25, -0.07f, 1.37f, 487))
                .Key(50, P(-0.07f, -14, 0.54f, -0.57f, 0.8f, 0.9f, -44, -0.1f, 1.39f, 488))
                .Key(54, Rest(0, 1), Ease.InOutQuad)
                .Armour(0, 4).Unflinching(5, 24)
                .Hit(20, 23, Both, 44, HitLevel.Mid, new Vector2(1.3f, 8.2f), stun: 44, hitstop: 15, shake: 0.66f, launch: true, knockdown: true, heavy: true, radius: 0.13f, postureMul: 3.2f)
                .Vector(StrikeVector.Upward)
                .Step(0, self => TenkaiRift.Watch(self))
                .Fx(8, 18, FxKind.AfterImage).Fx(17, 27, FxKind.TrailBlade).Fx(17, 27, FxKind.TrailBladeN).Fx(20, 20, FxKind.Shockwave).Fx(4, 4, FxKind.Dust).Fx(20, 20, FxKind.Dust).Sword();
            sky.meterCost = SkyCost;

            // ===================== THE STEPS =====================
            // one plan for the drawings' feet and for how far he is carried: forward with the blow, and in the recovery he stands. Fist and boot come in on a skip
            Way(check, 0, -2, 12, 44, 94, 150, 210, 274, 340, 408, 475, 492, 573, 665, 720, 762, 785, 793, 793, 806, 814, 814, 820, 825, 825, 830, 830, 830, 836, 838, 838, 839, 839, 840);
            Way(night, 0, 3, 14, 14, 14, 50, 68, 88, 88, 88, 164, 200, 200, 278, 352, 429, 429, 560, 586, 620, 630, 640, 640, 646, 646, 656, 656, 660, 663, 663, 663, 669, 672, 674, 675, 675, 677, 678, 678, 678, 679);
            Way(split, 0, 0, 21, 61, 61, 128, 206, 288, 288, 288, 466, 555, 555, 642, 642, 800, 842, 866, 878, 878, 886, 886, 900, 905, 905, 910, 910, 919, 922, 922, 925, 927, 927, 929, 929, 929, 930);
            Way(white, 0, 15, 40, 74, 112, 155, 204, 260, 271, 271, 441, 441, 581, 700, 733, 769, 778, 786, 786, 793, 799, 799, 799, 808, 811, 811, 814, 816, 816, 816, 819, 820);
            Way(horizon, 0, 0, 8, 19, 35, 35, 68, 111, 111, 111, 218, 258, 300, 347, 402, 459, 517, 540, 620, 648, 687, 698, 701, 701, 709, 713, 717, 721, 721, 724, 724, 730, 730, 732, 732, 732, 736, 737, 738, 739, 739, 739);
            Way(reach, 0, 1, 1, 30, 30, 59, 93, 144, 144, 144, 332, 457, 457, 589, 589, 820, 871, 893, 900, 900, 905, 910, 910, 916, 916, 918, 919, 919, 921, 921, 921, 921, 921, 921, 921);
            Way(pearl, 0, 6, 22, 22, 70, 70, 96, 96, 96, 179, 179, 257, 326, 395, 450, 472, 501, 510, 516, 516, 525, 528, 532, 534, 534, 534, 538, 539, 539, 540);
            Way(fade, 0, -8, -24, -24, -24, -60, -66, -66, -77, -77, -143, -143, -269, -420, -515, -618, -663, -663, -796, -796, -883, -960, -960, -1024, -1065, -1093, -1093, -1093, -1117, -1120);
            Way(cross, 0, 1, 1, 1, 20, 30, 42, 55, 71, 89, 112, 140, 140, 198, 251, 251, 358, 400, 419, 444, 452, 460, 460, 460, 467, 467, 470, 473, 475, 475, 475, 477, 478, 479, 479, 480);
            Way(Close, 1, 1, 1, 20, 30, 42, 55, 71, 89, 112, 140, 140, 198, 251, 251, 358, 400, 419, 419, 444, 444, 444, 452, 452, 460, 460, 460, 467, 470, 473, 475, 475, 478, 479, 480, 480, 480, 480, 480, 480, 480, 480, 480);
            Way(sever, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 183, 350, 350, 581, 850, 1050, 1105, 1152, 1158, 1158, 1158, 1168, 1176, 1176, 1176, 1186, 1186, 1190, 1193, 1196, 1196, 1197, 1197, 1199, 1200);
            Way(breach, 0, 2, 2, 15, 15, 24, 32, 28, 28, 28, 28, 54, 54, 280, 418, 550, 685, 824, 930, 972, 1010, 1017, 1029, 1029, 1029, 1046, 1051, 1055, 1055, 1055, 1059, 1060, 1060, 1060, 1060, 1060, 1056, 1053, 1051, 1048, 1048, 1046, 1046, 1042, 1040);
            Way(lunge, 0, -3, -3, -3, 28, 67, 113, 166, 222, 282, 344, 388, 455, 455, 543, 543, 700, 740, 765, 778, 778, 784, 784, 793, 793, 796, 798, 800, 800, 800, 800, 801);
            Way(retreat, 0, 0, 0, -147, -147, -383, -532, -690, -849, -1000, -1148, -1297, -1446, -1589, -1725, -1850, -1963, -2060, -2114, -2114, -2114, -2214, -2241, -2261, -2261, -2261, -2287, -2294, -2294, -2294, -2300);
            Way(draw, 0, 1, 1, 58, 106, 160, 218, 278, 339, 400, 441, 514, 514, 577, 577, 640, 653, 675, 685, 698, 698, 704, 704, 713, 713, 717, 721, 724, 724, 728, 728, 733, 735, 735, 736, 738, 738, 738, 740);
            Way(rise, 0, 2, 2, 2, 38, 59, 84, 113, 145, 179, 202, 239, 239, 239, 337, 398, 450, 471, 509, 526, 547, 547, 555, 555, 555, 566, 570, 570, 570, 575, 577, 578, 578, 579, 580, 580, 580);
            Way(sky, 0, -5, -5, -33, -33, -46, -56, -64, -64, -64, -78, -80, -80, -28, 109, 109, 109, 464, 664, 840, 953, 1044, 1100, 1130, 1154, 1173, 1187, 1198, 1206, 1213, 1219, 1225, 1230, 1234, 1237, 1239, 1239, 1241);
            Way(_t.kick, 0, 59, 102, 145, 188, 229, 267, 284, 284, 338, 345, 349, 351, 354, 357, 357, 359, 360, 360, 360, 361, 361, 361, 361, 361, 360);
            Way(_t.pushKick, 0, 59, 102, 145, 188, 229, 267, 284, 284, 338, 345, 349, 351, 354, 357, 357, 359, 360, 360, 360, 361, 361, 361, 361, 361, 360);
            Way(_t.lowKick, 0, 28, 47, 66, 85, 103, 115, 134, 143, 149, 151, 153, 155, 155, 157, 157, 157, 159);
            Way(_t.heelDrop, 0, 28, 47, 67, 87, 106, 124, 140, 151, 167, 174, 179, 181, 183, 186, 186, 189, 189, 189, 193, 193, 195, 196, 196, 197, 197, 198, 198, 199);

            // a boot is short beside the swords: it steps up to a foe who stands just out of their reach. Where each one still lands, and the frame on which the skip comes down: he is carried
            // further only while both feet are off the deck
            foreach (var (m, reach, down) in new[] { (_t.kick, 1.2f, 7), (_t.pushKick, 1.2f, 7), (_t.lowKick, 0.98f, 6), (_t.heelDrop, 1f, 7) })
            {
                int until = m.hits[0].from;
                float own = 0f;
                foreach (var e in m.motions) for (int f = e.from; f <= e.to && f <= until; f++) own += e.vel.x / 60f;
                float ends = own;
                for (int f = 2; f < down; f++) { int left = down - f; m.Step(f, self => self.StepUp(reach, ends, left)); }
            }

            // ===================== THE LINKS =====================
            // Weapon is the black one and Punch the white one wherever he is in a string, and what ends it is what came before: three of the one sword are its own, and in turn the two end together
            Links(check, 0, night, split, _t.kick);
            Links(night, 0, breach, cross, _t.pushKick);
            Links(white, 0, night, split, _t.kick);
            Links(split, 0, breach, horizon, _t.heelDrop);
            Links(breach, 0, check, white, _t.heelDrop);
            Links(horizon, 0, lunge, reach, _t.pushKick);
            Links(cross, 0, lunge, reach, _t.pushKick);
            Links(sever, 0, lunge, reach, null);
            Links(lunge, 0, breach, split, _t.pushKick);
            Links(reach, 0, night, horizon, _t.pushKick);
            Links(draw, 0, rise, split, _t.kick);
            Links(pearl, 0, rise, split, _t.lowKick);
            Links(fade, 0, lunge, reach, null);
            Links(Step, 22, night, split, _t.pushKick);
            Links(_t.kick, 16, night, split, _t.lowKick);
            Links(_t.lowKick, 14, draw, pearl, _t.pushKick);
            if (_t.arts != null)
            {
                Links(_t.arts.turningKick, 0, lunge, reach, null);       // after the foe it sent away
                Links(_t.arts.compassHeel, 0, lunge, reach, null);
            }
            Links(retreat, 0, lunge, reach, null);           // back out of reach, and in again behind the point
        }

        /// <summary>The guards of the two: a short blow with the white one's, then the black one's, and both points into a foe on the floor. They take the places of the family's hilt blows.</summary>
        void Guards()
        {
            _t.pommel = new MoveDef("tachi.pommel", "White Guard", 22)
                .Key(3, P(0.02f, 3, 0.56f, -0.63f, 0.3f, 1.36f, 71, 0.14f, 1.24f, 132))
                .Key(6, P(-0.06f, 3, 0.58f, -0.54f, 0.69f, 1.31f, 102, 0.14f, 1.17f, 135))
                .Key(8, P(-0.25f, 5, 0.56f, -0.59f, 0.6f, 1.12f, 113, 0.11f, 0.98f, 139, 0.1f), Ease.OutQuad)
                .Key(10, P(-0.18f, 8, 0.55f, -0.59f, 0.27f, 1.2f, 105, 0.11f, 1.05f, 138), Ease.Linear)
                .Key(14, P(-0.03f, 5, 0.55f, -0.59f, 0.65f, 1.46f, -2, 0.1f, 1.2f, 131))
                .Key(18, P(-0.04f, 1, 0.55f, -0.58f, 0.63f, 1.27f, -46, 0.12f, 1.23f, 129))
                .Key(22, Rest(), Ease.InOutQuad)
                .Hit(8, 10, LeadFist, 6, HitLevel.High, new Vector2(0.5f, 0f), stun: 20, hitstop: 5, shake: 0.09f, radius: 0.12f, postureMul: 1.2f).Vector(StrikeVector.Mid).Sword();
            _t.hiltRise = new MoveDef("tachi.hiltRise", "Black Guard", 24)
                .Key(3, P(-0.01f, 6, 0.56f, -0.65f, 0.32f, 1.35f, 72, 0.12f, 1.23f, 115))
                .Key(6, P(-0.15f, 6, 0.58f, -0.54f, 0.2f, 1.16f, 43, 0.24f, 1.17f, 100))
                .Key(8, P(-0.43f, 5, 0.56f, -0.59f, 0.18f, 0.87f, 9, 0.39f, 0.94f, 75), Ease.OutQuad)
                .Key(10, P(-0.35f, 7, 0.55f, -0.59f, 0.2f, 0.92f, -21, 0.36f, 0.99f, 77), Ease.Linear)
                .Key(14, P(-0.13f, 3, 0.55f, -0.59f, 0.23f, 1.16f, -46, 0.44f, 1.25f, 112))
                .Key(19, P(-0.06f, -1, 0.55f, -0.58f, 0.55f, 1.09f, -49, 0.18f, 1.18f, 129))
                .Key(24, Rest(), Ease.InOutQuad)
                .Hit(8, 10, RearFist, 7, HitLevel.Mid, new Vector2(0.6f, 0.2f), stun: 24, hitstop: 6, shake: 0.14f, radius: 0.28f, postureMul: 1.3f).Vector(StrikeVector.Mid).Sword();
            _t.stepPommel = new MoveDef("tachi.stepPommel", "Guard Rush", 26)
                .Key(3, P(0.22f, 1, 0.2f, 0.37f, -0.34f, 1.28f, -87, -0.24f, 1.49f, 146))
                .Key(6, P(0.09f, 1, -0.46f, 0.5f, -0.51f, 0.72f, -127, 0.07f, 1.32f, 140))
                .Key(9, P(-0.15f, -2, -0.68f, 0.43f, -0.44f, 0.48f, -152, 0.64f, 1.01f, 105, 0.02f), Ease.OutQuad)
                .Key(11, P(0.03f, -9, -0.59f, 0.37f, -0.05f, 0.64f, -149, 0.21f, 1.05f, 95), Ease.Linear)
                .Key(15, P(-0.06f, -6, -0.5f, 0.35f, 0.64f, 0.86f, -52, -0.15f, 1.32f, 116))
                .Key(20, P(-0.1f, -5, -0.45f, 0.3f, 0.76f, 0.91f, -43, -0.18f, 1.36f, 128))
                .Key(26, Rest(), Ease.InOutQuad)
                .Hit(9, 11, RearFist, 7, HitLevel.High, new Vector2(0.6f, 0.1f), stun: 23, hitstop: 6, shake: 0.12f, radius: 0.13f, postureMul: 1.3f).Vector(StrikeVector.Mid)
                .Fx(5, 5, FxKind.Dust).Sword();
            _t.lowPommel = new MoveDef("tachi.lowPommel", "Low Guard", 22)
                .Key(3, P(-0.24f, 6, 0.52f, -0.6f, 0.56f, 0.8f, -30, -0.11f, 0.97f, 150))
                .Key(5, P(-0.24f, 7, 0.53f, -0.6f, 0.52f, 0.81f, -29, 0.04f, 0.89f, 152))
                .Key(7, P(-0.47f, 5, 0.51f, -0.62f, 0.25f, 0.63f, -20, 0.73f, 0.68f, 71, 0.06f), Ease.OutQuad)
                .Key(9, P(-0.49f, 3, 0.5f, -0.63f, 0.25f, 0.6f, -20, 0.6f, 0.71f, 65, 0.02f), Ease.Linear)
                .Key(13, P(-0.49f, -3, 0.5f, -0.63f, 0.31f, 0.61f, -27, -0.15f, 0.78f, 89))
                .Key(17, P(-0.05f, -7, 0.5f, -0.63f, 0.77f, 0.9f, -43, -0.07f, 1.3f, 129))
                .Key(22, Rest(), Ease.InOutQuad)
                .Hit(7, 9, RearFist, 5, HitLevel.Mid, new Vector2(0.4f, 0f), stun: 20, hitstop: 5, shake: 0.06f, radius: 0.12f).Vector(StrikeVector.Mid).Sword();
            _t.groundStab = new MoveDef("tachi.groundStab", "Pinned Sky", 34)
                .Key(4, P(0.09f, -2, 0.55f, -0.51f, -0.13f, 1.54f, -19, -0.35f, 1.69f, 146))
                .Key(9, P(0.05f, -1, 0.55f, -0.51f, 0.53f, 1.69f, -51, -0.09f, 1.71f, -61))
                .Key(11, P(0.02f, -10, 0.55f, -0.51f, 0.63f, 1.42f, -63, 0.18f, 1.52f, -73))
                .Key(13, P(-0.07f, -21, 0.55f, -0.51f, 0.61f, 0.85f, -53, 0.38f, 0.99f, -63, 0.07f), Ease.OutQuad)
                .Key(14, P(-0.15f, -27, 0.55f, -0.51f, 0.39f, 0.45f, -36, 0.31f, 0.36f, -33, 0.16f), Ease.Linear)
                .Key(16, P(-0.25f, -35, 0.55f, -0.51f, 0.12f, 0.19f, -28, 0.25f, 0.16f, -23), Ease.Linear)
                .Key(20, P(-0.07f, -26, 0.55f, -0.51f, 0.5f, 0.48f, -38, 0.4f, 0.41f, -37))
                .Key(27, P(0.1f, 5, 0.55f, -0.51f, 0.72f, 1.06f, -44, -0.23f, 1.51f, 111))
                .Key(34, Rest(), Ease.InOutQuad)
                .Hit(13, 16, Both, 11, HitLevel.Mid, new Vector2(0.4f, 1.0f), stun: 20, hitstop: 9, shake: 0.24f, otg: true, heavy: true, radius: 0.1f, postureMul: 1.6f).Vector(StrikeVector.HighOverhead)
                .Fx(10, 17, FxKind.TrailBlade).Fx(10, 17, FxKind.TrailBladeN).Fx(14, 14, FxKind.Dust).Sword();
            _t.airHilt = new MoveDef("tachi.airHilt", "Falling Guard", 32)
                .Key(3, P(0.12f, 9, 0.25f, 0.31f, 0.58f, 1.09f, -37, -0.37f, 1.77f, 127))
                .Key(6, P(0.14f, 6, 0.05f, 0.26f, 0.3f, 0.92f, -27, 0.09f, 1.84f, 117).FootF(0.26f, 0.34f, -20f))
                .Key(9, P(0.13f, -8, -0.04f, 0.3f, -0.23f, 0.76f, -24, 0.66f, 0.92f, 80, 0.05f).FootF(0.3f, 0.38f, -20f), Ease.OutQuad)
                .Key(12, P(0.13f, -8, -0.04f, 0.32f, -0.35f, 0.77f, -26, 0.51f, 0.78f, 63, 0.07f).FootF(0.32f, 0.37f, -20f), Ease.Linear)
                .Key(15, P(0.16f, -11, 0.01f, 0.33f, -0.47f, 0.85f, -29, 0.43f, 0.73f, 59, 0.09f).FootF(0.33f, 0.38f, -20f), Ease.Linear)
                .Key(20, P(0.2f, -23, 0.14f, 0.27f, -0.56f, 1.12f, -34, 0.5f, 0.7f, 89))
                .Key(26, P(0.03f, -14, 0.52f, -0.53f, -0.49f, 0.72f, -52, 0.16f, 0.91f, 123))
                .Key(32, Rest(), Ease.InOutQuad)
                .Hit(9, 15, RearFist, 7, HitLevel.Overhead, new Vector2(1.4f, 0.5f), stun: 18, hitstop: 6, shake: 0.1f, radius: 0.13f).Sword().Air();
            Way(_t.pommel, 0, 2, 6, 12, 19, 26, 31, 33);
            Way(_t.hiltRise, 0, 2, 6, 12, 19, 26, 31, 33);
            Way(_t.lowPommel, 0, 2, 6, 11, 16, 20, 22);
            Way(_t.stepPommel, 0, 116, 207, 302, 397, 491, 581, 665, 740, 785, 797, 800, 800, 809, 809, 809, 818, 819, 820);
        }

        /// <summary>Where each button goes on to out of a blow that landed. open: the frame from which it may; 0 = as the move has it.</summary>
        static void Links(MoveDef from, int open, MoveDef weapon, MoveDef punch, MoveDef kick)
        {
            if (open > 0) from.Cancel(open);
            from.chain[Btn.S] = weapon;
            if (punch != null) from.chain[Btn.P] = punch;
            if (kick != null) from.chain[Btn.K] = kick;
        }

        /// <summary>Carries him as the drawing's hips go: where they are at the end of each frame from the first on, in millimetres ahead of where he began. The drawings hold his feet by the same plan, so a foot he stands on stays where it is.</summary>
        static MoveDef Way(MoveDef m, params int[] mm)
        {
            m.motions.Clear();
            for (int i = 0; i < mm.Length; i++) m.Move(i + 1, i + 1, (mm[i] - (i > 0 ? mm[i - 1] : 0)) * 0.06f);
            return m.Move(mm.Length + 1, mm.Length + 1, 0f);
        }

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (b == Btn.X) return air || dy != 0 ? null : sky;
            if (b != Btn.S)
            {
                // the Punch button is the white sword: the family's hilt blows give their places up to it. A throw, a foe on the floor, the boots and his own techniques stay
                var m = _t.Select(b, fwd, dy, air, self);
                if (air || b != Btn.P) return m;
                if (m == _t.lowPommel) return pearl;
                if (m == _t.stepPommel) return reach;
                if (m == _t.tameCut) return fade;           // Thunder Poise is Raiko no Tachi's own
                return m == _t.pommel ? fwd < 0 ? fade : dy > 0 ? split : self != null && self.IsForwardDash ? reach : white : m;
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
                    check, night, breach, lunge, Step, retreat, Close, draw, rise, cleave, white, split, horizon, reach, pearl, fade, cross, sever, sky,
                    _t.groundStab, _t.kick, _t.pushKick, _t.lowKick, _t.heelDrop, _t.airHilt, _t.airKick,
                    throwGrab, throwWhiff, roll, backflip, getUp, getUpFront,
                }) yield return m;
                if (_t.arts != null) foreach (var m in _t.arts.All) yield return m;
            }
        }
    }
}
