using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Ryūjin, the dragon trident (docs/weapon-moves/ryujin.md): the right fist on the butt, the left one sliding along the braid, and a fork as wide as a chest at the far end.
    /// It wins by catching a landing. Prong Sweep throws a foe up, Shaft Sweep pops one off his feet, a ledge drops one: whoever is on his way DOWN when
    /// <see cref="Fork"/> meets him is held between the horns, and Weapon opens <see cref="Claim"/>, the thrust that no other press gives (<see cref="RyujinStyle"/>).
    /// <para>
    /// The fork strikes with one window as wide as it is. Most blows have nothing else (<see cref="Horns"/>), the string has a length of shaft behind it: a foe inside that is untouched, and there this weapon loses. Shaft Check, Butt Strike
    /// and the boots are for him. The poses and the steps are taken from the drawings (Tools/kage_combat/characters/kage_ryujin.py), where the frames and windows
    /// stand once more: change both.
    /// </para>
    /// </summary>
    public sealed class RyujinMoves : StyledMoves
    {
        public const string ForkId = "ryujin.fork", ProngsId = "ryujin.prongs", SweepId = "ryujin.sweep";

        // the string, the Weapon button with a direction, the fork choked short (Punch) and the legs (Kick)
        public readonly MoveDef check, thrust, prongs;
        public readonly MoveDef impale, butt, sweep, plunge;
        public readonly MoveDef jab, rake, step, lowJab, pin, airJab;
        public readonly MoveDef kick, push, lowKick, airKick, turningKick;

        readonly SpearMoves _family;

        static readonly HitPoint[] Shaft = { HitPoint.Blade }, Gold = { HitPoint.Fist }, Boot = { HitPoint.FootF, HitPoint.ShinF };
        /// <summary>Where the horns begin between the guard point and the middle point, and half the width of the fork in metres: one contact across all of it.</summary>
        const float Horns = 0.62f, Wide = 0.17f;
        /// <summary>From here on the braid the string strikes too, for less (<see cref="WeaponStyle.innerZone"/>), so that it does not lose the foe its first blow has put before it.</summary>
        const float Braid = 0.3f;
        /// <summary>The middle of the fork on the same line, and the metres a second a caught foe is carried with it at most.</summary>
        public const float HornsMiddle = 0.8f, HornsSpeed = 14f;

        /// <summary>
        /// The height of the hips and the lean, the two feet, then the front fist and the way the fork points. slide: the shaft pushed on through that fist, so 0 is the front hand where the
        /// stance has it. ahead: how far the hips go out over the feet. The rear fist is always on the butt.
        /// </summary>
        static Pose P(float hip, float lean, float front, float back, float x, float y, float point, float slide = 0f, float ahead = 0f) =>
            new Pose().Hip(ahead, hip, lean * 0.3f).Chest(lean * 0.7f).Head(lean * -0.8f).Feet(front, back).HandF(x, y).Blade(point).Grip().GripSpan(-RyujinStyle.Butt, -RyujinStyle.Butt - 0.05f).ShaftSlide(slide);

        /// <summary>The stance: low and wide, the shaft nearly level, the fork at the height of a shoulder.</summary>
        static Pose Rest() => P(-0.08f, 10, 0.59f, -0.5f, 0.58f, 0.68f, 17, 0.03f);

        // ===================== THE CATCH, AND WHAT IT OPENS =====================
        /// <summary>
        /// The trait. Up off both legs with the horns to the sky: a foe on his way down is caught between them (<see cref="WeaponStyle.catchMoves"/>). One who stands is pushed off, one who
        /// still rises is only met.
        /// </summary>
        public static readonly MoveDef Fork = Held(12, 30, Way(new MoveDef(ForkId, "Fork Intercept", 42)
            .Key(5, P(-0.27f, -7, 0.67f, -0.42f, 0.62f, 0.38f, 2))
            .Key(9, P(-0.52f, -7, 0.71f, -0.38f, 0.67f, 0.05f, 4, 0.02f))
            .Key(11, P(-0.27f, -8, 0.61f, -0.48f, 0.76f, 0.49f, 20, 0.07f))
            .Key(12, P(-0.14f, -1, 0.49f, -0.6f, 0.46f, 0.99f, 40, 0.22f), Ease.OutQuad)
            .Key(13, P(-0.14f, -1, 0.49f, -0.6f, 0.46f, 0.99f, 40, 0.22f), Ease.Linear)
            .Key(15, P(-0.14f, 6, 0.45f, -0.65f, 0.4f, 1.03f, 47, 0.32f), Ease.Linear)
            .Key(18, P(-0.1f, 10, 0.44f, -0.66f, 0.39f, 1.13f, 50, 0.34f), Ease.Linear)
            .Key(23, P(-0.05f, 12, 0.44f, -0.65f, 0.36f, 1.24f, 53, 0.34f))
            .Key(31, P(0, 4, 0.52f, -0.57f, 0.4f, 1.13f, 38, 0.23f))
            .Key(42, Rest(), Ease.InOutQuad)
            .Hit(12, 18, Shaft, 7, HitLevel.Mid, new Vector2(2.2f, 1.6f), stun: 22, hitstop: 7, shake: 0.18f, radius: Wide, postureMul: 1.2f).Vector(StrikeVector.Upward).Segment(0.45f, 1f)
            .Gust(12, new Vector2(4f, 9f), 0.16f)
            .Fx(10, 19, FxKind.TrailBlade).Fx(11, 11, FxKind.Dust).Sword(), 0, -1, -3, -5, -7, -9, -9, -11, -11, -11, -1, 11, 11, 14, 16, 17, 17, 17, 17, 17, 16, 16, 16, 16, 15, 14, 14, 13, 11, 9, 8, 6, 6, 4, 2, 2, 1, 0, 0, 0, 1));

        /// <summary>The foe hangs between the horns. They are levered down before him and the fork goes through at the height of his chest. No button and no link plays it.</summary>
        public static readonly MoveDef Claim = Held(0, 8, Way(new MoveDef("ryujin.claim", "Dragon's Claim", 40)
            .Key(3, P(-0.09f, 13, 0.59f, -0.5f, 0.43f, 1.18f, 46))
            .Key(6, P(-0.12f, -1, 0.65f, -0.45f, 0.82f, 0.78f, 25, 0.02f))
            .Key(8, P(-0.16f, -27, 0.42f, -0.67f, 0.94f, 0.62f, 15, 0.36f))
            .Key(9, P(-0.33f, -32, 0.33f, -0.76f, 1.04f, 0.53f, 10, 0.36f, 0.12f), Ease.OutQuad)
            .Key(10, P(-0.32f, -32, 0.33f, -0.76f, 1.05f, 0.51f, 8, 0.36f, 0.12f), Ease.Linear)
            .Key(12, P(-0.32f, -32, 0.34f, -0.76f, 1.08f, 0.49f, 4, 0.36f, 0.12f), Ease.Linear)
            .Key(14, P(-0.3f, -31, 0.36f, -0.74f, 1.04f, 0.46f, -2, 0.36f, 0.11f), Ease.Linear)
            .Key(18, P(-0.21f, -27, 0.4f, -0.69f, 0.94f, 0.52f, -1, 0.36f))
            .Key(24, P(-0.1f, -13, 0.47f, -0.62f, 0.67f, 0.56f, 6, 0.33f))
            .Key(31, P(-0.07f, 11, 0.59f, -0.5f, 0.58f, 0.68f, 17, 0.04f))
            .Key(40, Rest(), Ease.InOutQuad)
            .Hit(9, 14, Shaft, 16, HitLevel.Mid, new Vector2(5.2f, 1.6f), stun: 32, hitstop: 12, shake: 0.36f, knockdown: true, heavy: true, otg: true, radius: Wide, postureMul: 1.5f).Vector(StrikeVector.Thrust).Segment(Braid, 1f)
            .Gust(9, new Vector2(12f, 0.6f), 0.18f)
            .Fx(7, 15, FxKind.TrailBlade).Fx(9, 9, FxKind.Dust).Sword().Normalize(), 0, -8, -16, -25, -33, -21, -11, 1, 10, 10, 10, 10, 9, 8, 6, 6, 5, 3, 3, 1, 0, -2, -2, -4, -6, -8, -10, -10, -13, -14, -16));

        public RyujinMoves(SpearMoves family) : base(family)
        {
            _family = family;

            // ===================== THE STRING (Weapon) =====================
            // 1: the shaft across him and out with both fists. All of it strikes, so it is the answer to a foe who has come inside. 11 / 4 / 16
            check = new MoveDef("ryujin.check", "Shaft Check", 31)
                .Key(4, P(-0.15f, 3, 0.66f, -0.43f, 0.39f, 1.07f, 43, 0.02f))
                .Key(7, P(-0.22f, 16, 0.73f, -0.37f, 0.19f, 1.14f, 66, 0.03f))
                .Key(9, P(-0.23f, 16, 0.74f, -0.36f, 0.19f, 1.14f, 66, 0.03f))
                .Key(11, P(-0.27f, -21, 0.38f, -0.71f, 0.6f, 0.9f, 56, 0.19f), Ease.OutQuad)
                .Key(12, P(-0.32f, -21, 0.36f, -0.73f, 0.6f, 0.83f, 55, 0.22f), Ease.Linear)
                .Key(14, P(-0.35f, -21, 0.34f, -0.75f, 0.59f, 0.76f, 52, 0.26f), Ease.Linear)
                .Key(17, P(-0.19f, -17, 0.42f, -0.68f, 0.57f, 0.93f, 43, 0.16f))
                .Key(22, P(-0.04f, -12, 0.52f, -0.57f, 0.54f, 1.05f, 27, 0.03f))
                .Key(31, Rest(), Ease.InOutQuad)
                .Hit(11, 14, Shaft, 6, HitLevel.Mid, new Vector2(2.6f, 0f), stun: 21, hitstop: 5, shake: 0.09f, radius: 0.1f, postureMul: 1.1f).Vector(StrikeVector.Mid)
                .Fx(9, 15, FxKind.TrailBlade).Sword().Cancel(17);

            // 2: the rear fist driven up to the front one
            thrust = new MoveDef("ryujin.thrust", "Straight Thrust", 38)
                .Key(5, P(-0.19f, 3, 0.69f, -0.4f, 0.72f, 0.64f, 10, -0.04f))
                .Key(9, P(-0.28f, 3, 0.75f, -0.35f, 0.73f, 0.6f, 7, -0.09f))
                .Key(11, P(-0.3f, 4, 0.76f, -0.34f, 0.73f, 0.59f, 7, -0.1f))
                .Key(13, P(-0.26f, 0, 0.39f, -0.71f, 0.76f, 0.56f, 8, 0.36f, 0.07f), Ease.OutQuad)
                .Key(14, P(-0.32f, 0, 0.35f, -0.74f, 0.8f, 0.53f, 8, 0.36f, 0.08f), Ease.Linear)
                .Key(15, P(-0.36f, -1, 0.33f, -0.77f, 0.8f, 0.52f, 8, 0.36f, 0.09f), Ease.Linear)
                .Key(17, P(-0.39f, -1, 0.31f, -0.78f, 0.81f, 0.5f, 8, 0.36f, 0.09f), Ease.Linear)
                .Key(21, P(-0.33f, -3, 0.35f, -0.75f, 0.84f, 0.49f, 9, 0.36f))
                .Key(27, P(-0.09f, -9, 0.47f, -0.63f, 0.58f, 0.56f, 13, 0.35f))
                .Key(38, Rest(), Ease.InOutQuad)
                .Hit(13, 17, Shaft, 9, HitLevel.Mid, new Vector2(1.4f, 0f), stun: 25, hitstop: 6, shake: 0.14f, radius: Wide).Vector(StrikeVector.Thrust).Segment(Braid, 1f)
                .Gust(13, new Vector2(9f, 0.4f), 0.14f)
                .Fx(11, 18, FxKind.TrailBlade).Fx(13, 13, FxKind.Dust).Sword().Cancel(20);

            // 3: round outside him, and the horns come up under the foe at the end of it. He is on his way down when the fork can be there
            prongs = new MoveDef(ProngsId, "Prong Sweep", 48)
                .Key(6, P(-0.17f, -8, 0.69f, -0.4f, 0.2f, 0.83f, -178, 0.34f))
                .Key(11, P(-0.33f, -4, 0.74f, -0.36f, -0.21f, 0.68f, -174, 0.34f))
                .Key(13, P(-0.13f, 1, 0.52f, -0.57f, -0.63f, 0.54f, -13, 0.27f))
                .Key(15, P(-0.37f, 10, 0.43f, -0.66f, 0.47f, 0.1f, 2, 0.36f, 0.29f), Ease.OutQuad)
                .Key(16, P(-0.38f, 13, 0.42f, -0.67f, 0.5f, 0.1f, 4, 0.36f, 0.33f), Ease.Linear)
                .Key(17, P(-0.39f, 16, 0.42f, -0.68f, 0.51f, 0.1f, 6, 0.36f, 0.35f), Ease.Linear)
                .Key(18, P(-0.41f, 21, 0.41f, -0.69f, 0.51f, 0.09f, 9, 0.36f, 0.36f), Ease.Linear)
                .Key(19, P(-0.44f, 33, 0.4f, -0.69f, 0.52f, 0.11f, 17, 0.36f, 0.32f), Ease.Linear)
                .Key(22, P(-0.46f, 40, 0.4f, -0.69f, 0.55f, 0.29f, 39, 0.36f))
                .Key(28, P(-0.31f, 31, 0.47f, -0.62f, 0.51f, 0.39f, 38, 0.36f))
                .Key(37, P(-0.04f, 12, 0.56f, -0.54f, 0.47f, 0.65f, 23, 0.2f))
                .Key(48, Rest(), Ease.InOutQuad)
                .Hit(15, 19, Shaft, 10, HitLevel.Mid, new Vector2(0.2f, 9f), stun: 30, hitstop: 8, shake: 0.24f, launch: true, knockdown: true, heavy: true, radius: Wide, postureMul: 1.3f).Vector(StrikeVector.Upward).Segment(Braid, 1f)
                .Gust(15, new Vector2(7f, 6f), 0.18f)
                .Fx(12, 21, FxKind.TrailBlade).Fx(14, 14, FxKind.Dust).Sword().Normalize();

            // ===================== WEAPON AND A DIRECTION =====================
            impale = new MoveDef("ryujin.impale", "Sliding Impale", 50)
                .Key(6, P(0.18f, -22, -0.12f, -0.04f, 0.81f, 0.79f, 6))
                .Key(11, P(0.16f, -22, -0.62f, 0.67f, 0.48f, 0.59f, 3, 0.23f))
                .Key(15, P(-0.02f, -33, -0.92f, 0.55f, 0.57f, 0.38f, 2, 0.33f))
                .Key(18, P(-0.02f, -51, -0.92f, 0.56f, 1.07f, 0.7f, 2, 0.36f), Ease.OutQuad)
                .Key(19, P(-0.01f, -51, -0.91f, 0.55f, 1.07f, 0.72f, 2, 0.36f), Ease.Linear)
                .Key(20, P(0, -51, -0.9f, 0.54f, 1.06f, 0.73f, 2, 0.36f), Ease.Linear)
                .Key(23, P(0.08f, -48, -0.73f, 0.4f, 0.78f, 1.04f, 3, 0.3f), Ease.Linear)
                .Key(27, P(0.13f, -42, -0.32f, 0.24f, 1.04f, 0.93f, 6, 0.22f).FootN(-0.32f, 0.27f, -20f))
                .Key(35, P(0.16f, -28, 0.22f, 0.08f, 0.87f, 0.92f, 13, 0.09f).FootN(0.22f, 0.29f, -20f))
                .Key(50, Rest(), Ease.InOutQuad)
                .Hit(18, 23, Shaft, 13, HitLevel.Mid, new Vector2(4.4f, 0.8f), stun: 28, hitstop: 9, shake: 0.28f, knockdown: true, heavy: true, radius: Wide, postureMul: 1.4f).Vector(StrikeVector.Thrust).Segment(Horns, 1f)
                .Gust(18, new Vector2(12f, 0.6f), 0.18f)
                .Fx(15, 24, FxKind.TrailBlade).Fx(18, 18, FxKind.Dust).Sword();

            // the way out for him: the fork goes back over his shoulder, and the butt puts the foe where the fork can reach him again
            butt = new MoveDef("ryujin.butt", "Butt Strike", 32)
                .Key(3, P(-0.13f, -3, 0.69f, -0.4f, 0.05f, 1.09f, 73, 0.14f))
                .Key(6, P(-0.39f, -4, 0.78f, -0.31f, -0.22f, 0.92f, 128, 0.15f))
                .Key(8, P(-0.47f, -4, 0.8f, -0.3f, -0.22f, 0.86f, 128, 0.15f))
                .Key(9, P(-0.15f, -4, 0.46f, -0.64f, -0.11f, 1.07f, 158, 0.1f), Ease.OutQuad)
                .Key(10, P(-0.2f, -9, 0.4f, -0.69f, -0.03f, 1.06f, 163, 0.1f), Ease.Linear)
                .Key(12, P(-0.27f, -15, 0.33f, -0.76f, 0.09f, 0.97f, 168, 0.09f), Ease.Linear)
                .Key(16, P(-0.22f, -16, 0.36f, -0.74f, 0.16f, 1.09f, 167, 0.12f))
                .Key(23, P(-0.07f, -16, 0.48f, -0.62f, 0.38f, 1.21f, 90, 0.14f))
                .Key(32, Rest(), Ease.InOutQuad)
                .Hit(9, 12, Gold, 7, HitLevel.Mid, new Vector2(4.6f, 0.4f), stun: 22, hitstop: 7, shake: 0.16f, radius: 0.13f, postureMul: 1.2f).Vector(StrikeVector.Mid)
                .Gust(9, new Vector2(8f, 1.5f), 0.14f)
                .Fx(8, 13, FxKind.TrailFist).Sword().Cancel(18);

            sweep = new MoveDef(SweepId, "Shaft Sweep", 42)
                .Key(5, P(-0.14f, -4, 0.64f, -0.46f, -0.93f, 1.44f, -48, 0.18f))
                .Key(9, P(-0.23f, -16, 0.67f, -0.43f, 0.05f, 0.81f, -160, 0.34f))
                .Key(11, P(-0.28f, -16, 0.68f, -0.42f, -0.07f, 0.75f, -163, 0.34f))
                .Key(13, P(-0.14f, -15, 0.56f, -0.53f, -0.22f, 1.19f, -40, 0.34f), Ease.OutQuad)
                .Key(14, P(-0.17f, -17, 0.53f, -0.57f, 0.08f, 0.81f, -24, 0.34f), Ease.Linear)
                .Key(15, P(-0.2f, -19, 0.49f, -0.6f, 0.58f, 0.39f, -19, 0.35f), Ease.Linear)
                .Key(16, P(-0.22f, -20, 0.47f, -0.62f, 0.7f, 0.34f, -17, 0.36f, 0.11f), Ease.Linear)
                .Key(17, P(-0.22f, -21, 0.47f, -0.62f, 0.71f, 0.32f, -17, 0.36f, 0.13f), Ease.Linear)
                .Key(21, P(-0.2f, -24, 0.48f, -0.61f, 0.79f, 0.3f, -16, 0.36f))
                .Key(30, P(-0.09f, -29, 0.54f, -0.55f, 0.58f, 0.42f, 2, 0.36f))
                .Key(42, Rest(), Ease.InOutQuad)
                .Hit(13, 17, Shaft, 7, HitLevel.Low, new Vector2(0.1f, 8.2f), stun: 24, hitstop: 6, shake: 0.16f, knockdown: true, otg: true, radius: 0.12f).Vector(StrikeVector.Low).Segment(0.2f, 1f)
                .Gust(13, new Vector2(9f, -2f), 0.16f)
                .Fx(10, 19, FxKind.TrailBlade).Fx(13, 13, FxKind.Dust).Sword().Normalize();

            plunge = new MoveDef("ryujin.plunge", "Angled Plunge", 40)
                .Key(4, P(0.08f, 11, 0.37f, -0.07f, 0.26f, 1.43f, -8, -0.07f))
                .Key(6, P(0.1f, 11, 0.37f, -0.06f, 0.21f, 1.39f, -20, -0.12f))
                .Key(8, P(0.09f, -5, 0.43f, -0.02f, 0.5f, 1.23f, -42, 0.33f), Ease.OutQuad)
                .Key(10, P(0.08f, -6, 0.44f, -0.01f, 0.51f, 1.22f, -42, 0.34f), Ease.Linear)
                .Key(14, P(0.08f, -9, 0.46f, -0.01f, 0.88f, 1.03f, -44, 0.36f), Ease.Linear)
                .Key(22, P(0.07f, -12, 0.51f, -0.01f, 0.79f, 1.06f, -45, 0.36f, 0.02f), Ease.Linear)
                .Key(30, P(0.08f, -14, 0.54f, -0.02f, 0.86f, 0.99f, -46, 0.36f, 0.03f), Ease.Linear)
                .Key(40, Rest(), Ease.InOutQuad)
                .Hit(8, 30, Shaft, 11, HitLevel.Overhead, new Vector2(1.8f, 0.6f), stun: 24, hitstop: 8, shake: 0.24f, knockdown: true, heavy: true, radius: 0.15f, postureMul: 1.3f).Vector(StrikeVector.Thrust).Segment(Horns, 1f)
                .Gust(8, new Vector2(6f, -8f), 0.18f)
                .Fx(6, 30, FxKind.TrailBlade).Sword().Air();

            // ===================== SHORT WORK (Punch) =====================
            jab = new MoveDef("ryujin.jab", "Fork Prod", 24)
                .Key(4, P(-0.16f, 1, 0.68f, -0.42f, 0.48f, 0.83f, 12, -0.04f))
                .Key(6, P(-0.08f, 4, 0.58f, -0.51f, 0.62f, 0.71f, 12, 0.04f))
                .Key(8, P(-0.16f, -14, 0.45f, -0.64f, 0.47f, 0.87f, 11, 0.28f), Ease.OutQuad)
                .Key(9, P(-0.16f, -16, 0.45f, -0.64f, 0.49f, 0.87f, 11, 0.28f), Ease.Linear)
                .Key(11, P(-0.13f, -21, 0.46f, -0.63f, 0.49f, 0.84f, 12, 0.3f), Ease.Linear)
                .Key(15, P(-0.04f, -12, 0.53f, -0.56f, 0.61f, 0.78f, 14, 0.18f))
                .Key(19, P(-0.03f, -5, 0.59f, -0.5f, 0.69f, 0.75f, 17, 0.05f))
                .Key(24, Rest(), Ease.InOutQuad)
                .Hit(8, 11, Shaft, 5, HitLevel.High, new Vector2(0.9f, 0f), stun: 16, hitstop: 4, shake: 0.06f, radius: 0.14f).Vector(StrikeVector.Thrust).Segment(Horns, 1f)
                .Fx(7, 12, FxKind.TrailBlade).Sword().Cancel(13);

            rake = new MoveDef("ryujin.rake", "Horn Rake", 30)
                .Key(4, P(-0.12f, 3, 0.68f, -0.42f, 0.3f, 1.23f, 60, 0.08f))
                .Key(7, P(-0.07f, -1, 0.64f, -0.46f, 0.33f, 1.31f, 66, 0.09f))
                .Key(9, P(-0.12f, -14, 0.48f, -0.61f, 0.44f, 0.94f, 32, 0.3f))
                .Key(10, P(-0.22f, -18, 0.41f, -0.68f, 0.74f, 0.48f, 12, 0.36f), Ease.OutQuad)
                .Key(11, P(-0.21f, -18, 0.42f, -0.68f, 0.73f, 0.47f, 11, 0.36f), Ease.Linear)
                .Key(12, P(-0.21f, -18, 0.42f, -0.67f, 0.72f, 0.47f, 9, 0.36f), Ease.Linear)
                .Key(13, P(-0.19f, -19, 0.43f, -0.66f, 0.7f, 0.49f, 8, 0.35f), Ease.Linear)
                .Key(18, P(-0.06f, -11, 0.51f, -0.58f, 0.54f, 0.8f, 9, 0.18f))
                .Key(24, P(-0.02f, -8, 0.59f, -0.51f, 0.5f, 0.96f, 16, 0.02f))
                .Key(30, Rest(), Ease.InOutQuad)
                .Hit(10, 13, Shaft, 6, HitLevel.Overhead, new Vector2(1.2f, 0f), stun: 19, hitstop: 5, shake: 0.1f, radius: 0.15f).Vector(StrikeVector.HighOverhead).Segment(0.5f, 1f)
                .Fx(8, 15, FxKind.TrailBlade).Sword().Cancel(16);

            step = new MoveDef("ryujin.step", "Stepping Prod", 32)
                .Key(4, P(-0.01f, -15, 0.59f, -0.54f, 0.61f, 0.95f, 12, -0.05f))
                .Key(8, P(-0.04f, -13, 0.6f, -0.59f, 0.78f, 0.72f, 9, 0.03f))
                .Key(11, P(-0.37f, -20, 0.74f, -0.75f, 0.85f, 0.46f, 8, 0.36f, 0.05f), Ease.OutQuad)
                .Key(12, P(-0.38f, -21, 0.74f, -0.76f, 0.83f, 0.48f, 8, 0.36f, 0.04f), Ease.Linear)
                .Key(15, P(-0.36f, -25, 0.74f, -0.76f, 0.93f, 0.47f, 8, 0.36f), Ease.Linear)
                .Key(19, P(-0.33f, -27, 0.74f, -0.77f, 0.85f, 0.41f, 9, 0.31f))
                .Key(25, P(-0.04f, -6, 0.65f, -0.6f, 0.61f, 0.63f, 13, 0.21f).FootN(0.65f, 0.26f, -20f))
                .Key(32, Rest(), Ease.InOutQuad)
                .Hit(11, 15, Shaft, 6, HitLevel.High, new Vector2(1.6f, 0.2f), stun: 19, hitstop: 5, shake: 0.1f, radius: 0.14f).Vector(StrikeVector.Thrust).Segment(Horns, 1f)
                .Fx(10, 16, FxKind.TrailBlade).Fx(9, 9, FxKind.Dust).Sword().Cancel(18);

            lowJab = new MoveDef("ryujin.lowJab", "Shin Prod", 26)
                .Key(4, P(-0.29f, -16, 0.66f, -0.44f, 0.71f, 0.3f, -8, 0.05f))
                .Key(6, P(-0.25f, -24, 0.55f, -0.55f, 0.6f, 0.26f, -12, 0.28f))
                .Key(8, P(-0.33f, -27, 0.47f, -0.62f, 0.67f, 0.2f, -15, 0.36f), Ease.OutQuad)
                .Key(9, P(-0.33f, -26, 0.47f, -0.62f, 0.66f, 0.2f, -15, 0.36f), Ease.Linear)
                .Key(11, P(-0.31f, -25, 0.48f, -0.61f, 0.62f, 0.22f, -13, 0.36f), Ease.Linear)
                .Key(15, P(-0.12f, -14, 0.53f, -0.56f, 0.59f, 0.45f, 0, 0.26f))
                .Key(20, P(-0.05f, -7, 0.6f, -0.5f, 0.75f, 0.74f, 17, 0.03f))
                .Key(26, Rest(), Ease.InOutQuad)
                .Hit(8, 11, Shaft, 4, HitLevel.Low, new Vector2(0.9f, 0f), stun: 14, hitstop: 4, shake: 0.05f, radius: 0.13f).Vector(StrikeVector.Thrust).Segment(Horns, 1f)
                .Fx(7, 12, FxKind.TrailBlade).Sword().Cancel(13);

            pin = new MoveDef("ryujin.pin", "Fork Pin", 36)
                .Key(5, P(-0.05f, -6, 0.64f, -0.46f, 0.28f, 1.25f, -22, 0.01f))
                .Key(9, P(-0.01f, -5, 0.59f, -0.51f, 0.09f, 1.33f, -46, -0.02f))
                .Key(12, P(-0.23f, -27, 0.45f, -0.64f, 0.51f, 1.1f, -42, 0.29f))
                .Key(14, P(-0.35f, -29, 0.41f, -0.68f, 0.58f, 0.71f, -35, 0.34f), Ease.OutQuad)
                .Key(15, P(-0.36f, -29, 0.41f, -0.68f, 0.59f, 0.7f, -34, 0.34f), Ease.Linear)
                .Key(16, P(-0.36f, -29, 0.41f, -0.68f, 0.59f, 0.68f, -33, 0.34f), Ease.Linear)
                .Key(18, P(-0.4f, -33, 0.42f, -0.68f, 0.63f, 0.6f, -26, 0.34f), Ease.Linear)
                .Key(23, P(-0.26f, -18, 0.49f, -0.6f, 0.8f, 0.23f, -16, 0.36f))
                .Key(29, P(-0.05f, -11, 0.58f, -0.52f, 0.72f, 0.65f, 11, 0.09f))
                .Key(36, Rest(), Ease.InOutQuad)
                .Hit(14, 18, Shaft, 7, HitLevel.Mid, new Vector2(0.3f, 0.8f), stun: 20, hitstop: 8, shake: 0.2f, otg: true, radius: 0.16f).Vector(StrikeVector.Thrust).Segment(Horns, 1f)
                .Fx(12, 19, FxKind.TrailBlade).Fx(15, 15, FxKind.Dust).Sword();

            airJab = new MoveDef("ryujin.airJab", "Falling Prod", 30)
                .Key(4, P(0.17f, 10, 0.01f, 0.16f, 0.67f, 1, -4, -0.05f).FootF(0.16f, 0.26f, -20f))
                .Key(6, P(0.17f, 3, 0.06f, 0.2f, 0.53f, 0.79f, -10, 0.29f))
                .Key(8, P(0.19f, -9, 0.16f, 0.2f, 0.77f, 0.81f, -14, 0.36f, 0.19f).FootF(0.2f, 0.29f, -20f), Ease.OutQuad)
                .Key(10, P(0.19f, -9, 0.17f, 0.2f, 0.76f, 0.8f, -14, 0.36f, 0.19f).FootF(0.2f, 0.29f, -20f), Ease.Linear)
                .Key(14, P(0.18f, -12, 0.24f, 0.2f, 0.73f, 0.76f, -13, 0.36f, 0.21f).FootF(0.2f, 0.29f, -20f), Ease.Linear)
                .Key(20, P(0.2f, -19, 0.23f, 0.24f, 0.77f, 0.77f, -12, 0.36f).FootF(0.24f, 0.34f, -20f))
                .Key(30, Rest(), Ease.InOutQuad)
                .Hit(8, 14, Shaft, 6, HitLevel.Overhead, new Vector2(1.4f, 0.4f), stun: 17, hitstop: 5, shake: 0.09f, radius: 0.14f).Vector(StrikeVector.Thrust).Segment(Horns, 1f)
                .Fx(7, 15, FxKind.TrailBlade).Sword().Air();

            // ===================== THE LEGS (Kick) =====================
            kick = Legs(family.kick, "ryujin.kick", "Front Kick");
            push = Legs(family.pushKick, "ryujin.push", "Push Kick");
            lowKick = Legs(family.lowKick, "ryujin.lowKick", "Low Kick");
            airKick = new MoveDef("ryujin.airKick", "Drop Kick", 34)
                .Key(3, P(-0.34f, 43, 0.15f, 0.4f, 0.46f, 0.51f, 48, 0.34f).FootF(0.4f, 0.48f, -20f))
                .Key(6, P(0.1f, 63, -0.21f, 0.73f, -0.29f, 1.04f, 60, 0.34f, 0.23f).FootF(1.13f, 0.66f, 100f), Ease.OutQuad)
                .Key(11, P(0.14f, 64, -0.25f, 0.75f, -0.31f, 1.08f, 60, 0.34f, 0.24f).FootF(1.16f, 0.75f, 100f), Ease.Linear)
                .Key(16, P(0.18f, 66, -0.3f, 0.77f, -0.32f, 1.12f, 60, 0.34f, 0.26f).FootF(1.15f, 0.84f, 100f), Ease.Linear)
                .Key(22, P(0.26f, 68, -0.37f, 0.79f, -0.36f, 1.18f, 58, 0.34f, 0.28f).FootF(1.16f, 1.02f, 100f), Ease.Linear)
                .Key(27, P(0.02f, 93, -0.19f, 0.54f, -0.41f, 0.59f, 48, 0.34f).FootF(0.54f, 0.52f, -20f))
                .Key(34, Rest(), Ease.InOutQuad)
                .Hit(6, 22, Boot, 5, HitLevel.Overhead, new Vector2(1.6f, 0.4f), stun: 17, hitstop: 5, shake: 0.09f, radius: 0.12f)
                .Fx(5, 22, FxKind.TrailFootF).Air();

            // ===================== THE STEPS =====================
            // the way of the hips in the drawings, so that a planted boot stands still
            Way(check, 0, -2, -4, -6, -8, -10, -12, -13, -13, 5, 22, 24, 27, 26, 21, 21, 19, 16, 14, 14, 11, 8, 5, 5, 2, 1, 0, 0, 0, 1);
            Way(thrust, 0, -3, -6, -9, -9, -12, -13, -14, -14, -15, -15, 3, 22, 25, 28, 29, 29, 29, 29, 28, 26, 23, 21, 21, 19, 16, 14, 11, 11, 8, 5, 2, 0);
            Way(prongs, 0, -2, -5, -7, -9, -9, -11, -13, -14, -14, -14, -4, 8, 13, 17, 17, 18, 19, 19, 21, 21, 19, 18, 18, 16, 14, 12, 12, 11, 10, 10, 9, 8, 6, 6, 5, 4, 2, 1, 1, 0);
            Way(impale, 0, 24, 37, 44, 52, 62, 62, 83, 100, 100, 112, 124, 132, 138, 142, 142, 145, 146, 147, 147, 148, 152, 161, 170, 170, 173, 177, 177, 180, 184, 184, 187, 190, 193, 193, 196, 200, 203, 206, 206, 208, 211, 216, 223, 223, 232, 240, 246, 250);
            Way(butt, 0, -6, -9, -13, -13, -19, -19, -20, 14, 20, 27, 26, 26, 26, 25, 24, 22, 21, 21, 18, 15, 15, 12, 9, 5, 5, 2, 0);
            Way(sweep, 0, -1, -3, -4, -4, -5, -6, -7, -7, -8, -8, -3, 4, 7, 10, 12, 12, 12, 12, 12, 11, 11, 11, 10, 10, 9, 8, 8, 7, 6, 6, 4, 3, 2, 1, 0);
            Way(jab, -1, -3, -3, -7, -3, 2, 2, 15, 15, 14, 14, 11, 11, 9, 7, 5, 4, 2, 1, 0);
            Way(rake, 0, -2, -5, -8, -10, -10, -4, 2, 12, 19, 18, 18, 17, 13, 13, 12, 10, 9, 9, 7, 5, 3, 3, 1, 0);
            Way(step, 0, 3, 4, 4, 4, 4, 4, 9, 15, 20, 25, 25, 25, 26, 26, 27, 27, 26, 26, 26, 26, 21, 15, 9, 9, 7, 5, 3, 3, 1, 0);
            Way(lowJab, -2, -3, -3, -6, 0, 5, 5, 12, 12, 12, 12, 10, 10, 9, 7, 4, 2, 1, 0);
            Way(pin, 0, -1, -2, -3, -4, -6, -8, -8, 1, 8, 12, 15, 17, 19, 19, 19, 18, 18, 17, 17, 14, 14, 10, 10, 7, 6, 4, 4, 2, 1, 0);
            Way(kick, 0, -2, 12, 25, 35, 38, 41, 52, 57, 58, 58, 58, 58, 43, 43, 38, 32, 25, 25, 19, 12, 7, 4, 0, -2);
            Way(push, 0, -2, 12, 25, 35, 38, 41, 52, 57, 58, 58, 58, 58, 43, 43, 38, 38, 32, 25, 25, 19, 12, 12, 7, 4, 0, -2);
            Way(lowKick, 0, 1, 2, 2, 2, 2, 1, 0, 1, -4, -1, 1, 0, 0, 1, 2, 3, 3, 3, 3, -1, -4, -3, -1);

            // ===================== THE LINKS =====================
            // Weapon x3. What comes after the sweeps is the style's: the fork, to be pressed when he comes down
            check.chain[Btn.S] = thrust;
            check.chain[Btn.K] = push;              // off him
            thrust.chain[Btn.S] = prongs;
            jab.chain[Btn.P] = rake;
            jab.chain[Btn.S] = thrust;
            jab.chain[Btn.K] = kick;
            rake.chain[Btn.S] = prongs;
            step.chain[Btn.S] = thrust;
            lowJab.chain[Btn.P] = rake;
            lowJab.chain[Btn.S] = sweep;
            butt.chain[Btn.S] = impale;             // after him, with the room it made
            kick.chain[Btn.S] = thrust;

            // Kage's own kicks lead on as they do with the family, but into this weapon's thrust and not into Mizuchi's
            if (family.arts?.turningKick is { } spin)
            {
                turningKick = Legs(spin, spin.id, spin.display);
                turningKick.chain[Btn.S] = impale;
                kick.chain[Btn.K] = turningKick;
            }
        }

        /// <summary>In these frames the foe he has caught hangs between the horns (RyujinMoves.Fighter.cs).</summary>
        static MoveDef Held(int from, int to, MoveDef m)
        {
            for (int f = from; f <= to; f++) m.Step(f, self => self.HoldOnHorns());
            return m;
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
                return b switch { Btn.P => airJab, Btn.K => airKick, Btn.S => plunge, _ => null };
            var foe = self != null ? self.opponent : null;
            float near = foe != null ? Mathf.Abs(foe.transform.position.x - self.transform.position.x) : 99f;
            bool dashing = self != null && self.IsForwardDash;
            switch (b)
            {
                case Btn.P:
                    if (dy < 0) return foe != null && foe.state == FState.Down && near < 1.7f ? pin : lowJab;
                    if (fwd > 0 || dashing) return near < 0.85f && foe.CanBeThrown ? throwGrab : step;
                    return jab;
                case Btn.K:
                    if (dy < 0) return lowKick;
                    if (fwd > 0) return push;
                    return fwd < 0 ? Fork : kick;           // Back + Kick is the family's anti-air as well
                case Btn.S:
                    if (dy < 0) return sweep;
                    if (dy > 0) return Fork;
                    if (fwd > 0 || dashing) return impale;
                    return fwd < 0 ? butt : check;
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
                    check, thrust, prongs, impale, butt, sweep, Fork, Claim, plunge, jab, rake, step, lowJab, pin, airJab, kick, push, lowKick, airKick,
                    throwGrab, throwWhiff, roll, backflip, getUp, getUpFront,
                }) yield return m;
                if (_family.arts != null)
                    foreach (var m in _family.arts.All) yield return m == _family.arts.turningKick ? turningKick : m;
            }
        }
    }
}
