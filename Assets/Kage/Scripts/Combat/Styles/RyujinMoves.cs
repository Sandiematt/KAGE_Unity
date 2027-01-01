using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Ryūjin, the dragon trident (docs/weapon-moves/ryujin.md): the right fist on the butt, the left one sliding along the braid or off it, and a fork as wide as a chest at the far end. A storm lancer:
    /// every blow of it is hauled up, held and sent, and the sky is his.
    /// <list type="bullet">
    /// <item><b>All of the shaft strikes at full damage</b>, so nobody is safe inside the fork; <b>the points</b> do more (<see cref="WeaponStyle.tipZone"/>), with lightning.</item>
    /// <item><b>The string</b> (Weapon three times): the fork down from his shoulder, a passing thrust, and once round and up under the foe, who flies.</item>
    /// <item><b>Fork Intercept</b> (Up + Weapon, or Weapon out of anything that has thrown the foe up): it draws whoever is in the air before him onto the horns and holds him there, and goes straight on
    /// into <see cref="claim"/>, the impale (RyujinMoves.Fighter.cs). One who stands it throws up.</item>
    /// <item><b>The throw</b> (<see cref="harpoon"/>, Forward or Back + Weapon held): the trident itself goes across the stage, through whoever is there, and stands in the deck with lightning round it. Weapon
    /// calls it back through them into his hand and on into the fork; Forward + Weapon or Special puts him there with both fists on it, and it comes up out of the ground (RyujinMoves.Trident.cs).</item>
    /// <item><b>Special</b> is a leap that comes down with the storm in the points, and throws him up for the fork.</item>
    /// </list>
    /// <para>
    /// The poses and the steps are taken from the drawings (Tools/kage_combat/characters/kage_ryujin.py), where the frames and windows stand once more: change both.
    /// </para>
    /// </summary>
    public sealed partial class RyujinMoves : StyledMoves
    {
        public const string ForkId = "ryujin.fork", ProngsId = "ryujin.prongs", SweepId = "ryujin.sweep", ClaimId = "ryujin.claim", StormId = "ryujin.storm", ButtId = "ryujin.butt";

        // the string, Weapon with a direction, the catch and what it goes on into, the Special, the fork choked short (Punch) and the legs (Kick)
        public readonly MoveDef check, thrust, prongs;
        public readonly MoveDef impale, butt, sweep, plunge;
        public readonly MoveDef fork, claim, storm;
        public readonly MoveDef harpoon, recall, blink;
        public readonly MoveDef jab, rake, step, lowJab, pin, airJab;
        public readonly MoveDef kick, push, vault, lowKick, airKick, turningKick;

        readonly SpearMoves _family;

        static readonly HitPoint[] Shaft = { HitPoint.Blade }, Gold = { HitPoint.Fist };
        static readonly HitPoint[] RearBoot = { HitPoint.FootF, HitPoint.ShinF }, LeadBoot = { HitPoint.FootN, HitPoint.ShinN };
        /// <summary>Where the horns begin between the guard point and the middle point, and half the width of the fork in metres.</summary>
        public const float Horns = 0.62f;
        const float Wide = 0.16f;
        /// <summary>The middle of the fork on the same line, and the metres a second a caught foe is carried with it at most.</summary>
        public const float HornsMiddle = 0.8f, HornsSpeed = 14f;
        /// <summary>Where the impale goes through him: metres ahead of Kage's feet and over the deck.</summary>
        public const float ClaimAhead = 1.4f, ClaimHeight = 0.95f;
        /// <summary>The first frame of the fork that can catch, the frames he is held on it before the impale begins by itself, and the fewest when Weapon is pressed.</summary>
        public const int Catches = 12, Holds = 6, HoldsPressed = 4;
        /// <summary>Rage the Special costs.</summary>
        public const int StormCost = 25;

        /// <summary>
        /// The height of the hips and the lean, the two feet, then the front fist and the way the fork points. slide: the shaft pushed on through that fist, so 0 is the front hand where the
        /// stance has it. ahead: how far the hips go out over the feet. The rear fist is always on the butt.
        /// </summary>
        static Pose P(float hip, float lean, float front, float back, float x, float y, float point, float slide = 0f, float ahead = 0f) =>
            new Pose().Hip(ahead, hip, lean * 0.3f).Chest(lean * 0.7f).Head(lean * -0.8f).Feet(front, back).HandF(x, y).Blade(point).Grip().GripSpan(-RyujinStyle.Butt, -RyujinStyle.Butt - 0.05f).ShaftSlide(slide);

        /// <summary>The stance: low and wide, his weight behind a shaft that lies nearly level, the fork at the height of a breast.</summary>
        static Pose Rest() => P(-0.08f, 5, 0.59f, -0.5f, 0.33f, 0.64f, 14, 0.18f);

        public RyujinMoves(SpearMoves family) : base(family)
        {
            _family = family;
            _bare = FistsMoves.Build(KatanaMoves.Build());

            // ===================== THE STRING (Weapon) =====================
            // 1: the fork from over his right shoulder down across him, and the lead foot stamps in under it
            check = new MoveDef("ryujin.check", "Shaft Check", 36)
                .Key(2, P(0.17f, -2, 0.3f, -0.27f, 0.16f, 1.31f, 65, 0.03f).FootN(0.3f, 0.3f, -20f))
                .Key(5, P(0.19f, -1, 0.35f, -0.39f, -0.25f, 1.44f, 115, 0.34f))
                .Key(8, P(0.19f, 2, 0.36f, -0.41f, -0.29f, 1.51f, 126, 0.34f))
                .Key(9, P(0.19f, 2, 0.37f, -0.42f, -0.3f, 1.52f, 128, 0.34f))
                .Key(11, P(0.08f, -4, 0.32f, -0.5f, 0.06f, 1.65f, 77, 0.34f))
                .Key(12, P(-0.09f, -14, 0.24f, -0.56f, 0.73f, 1.1f, 12, 0.34f, 0.05f), Ease.OutQuad)
                .Key(13, P(-0.15f, -23, 0.19f, -0.62f, 0.61f, 0.53f, -20, 0.36f, 0.23f), Ease.Linear)
                .Key(14, P(-0.17f, -28, 0.17f, -0.65f, 0.39f, 0.41f, -13, 0.36f, 0.04f), Ease.Linear)
                .Key(16, P(-0.17f, -30, 0.17f, -0.66f, 0.24f, 0.35f, -14, 0.36f))
                .Key(20, P(-0.17f, -33, 0.18f, -0.66f, 0.08f, 0.48f, -19, 0.36f))
                .Key(25, P(-0.17f, -34, 0.21f, -0.63f, 0.05f, 0.56f, -24, 0.31f))
                .Key(30, P(0.19f, -1, 0.35f, -0.16f, 0.28f, 0.62f, -2, 0.36f))
                .Key(33, P(0.11f, 6, 0.45f, -0.27f, 0.15f, 0.63f, 5, 0.36f))
                .Key(36, Rest(), Ease.InOutQuad)
                .Hit(12, 14, Shaft, 13, HitLevel.Mid, new Vector2(0.6f, 0f), stun: 29, hitstop: 9, shake: 0.18f, radius: 0.13f, postureMul: 1.4f).Vector(StrikeVector.Mid)
                .Fx(9, 17, FxKind.TrailBlade).Fx(12, 12, FxKind.Dust).Sword().Cancel(25).CancelOnHit(22);

            // 2: the rear foot passes, and the shaft goes through with the whole right side behind it
            thrust = new MoveDef("ryujin.thrust", "Straight Thrust", 38)
                .Key(3, P(0.15f, 1, 0.14f, -0.48f, 0.34f, 0.88f, 6, -0.16f))
                .Key(5, P(0.19f, 8, 0.02f, -0.01f, 0.26f, 0.75f, 7, -0.1f))
                .Key(9, P(0.18f, 12, -0.03f, 0.25f, 0.14f, 0.66f, 8))
                .Key(10, P(0.17f, 12, -0.03f, 0.29f, 0.16f, 0.6f, 8))
                .Key(12, P(0.04f, -3, -0.44f, 0.62f, 0.07f, 0.4f, 5, 0.27f))
                .Key(13, P(-0.03f, -25, -0.87f, 0.4f, 0.97f, 0.43f, 2, 0.34f, 0.36f).FootN(-0.87f, 0.37f, -20f), Ease.OutQuad)
                .Key(14, P(-0.06f, -28, -0.92f, 0.32f, 0.93f, 0.34f, 2, 0.34f, 0.37f).FootN(-0.92f, 0.36f, -20f), Ease.Linear)
                .Key(15, P(-0.05f, -29, -0.94f, 0.3f, 0.88f, 0.34f, 2, 0.34f, 0.34f).FootN(-0.94f, 0.35f, -20f), Ease.Linear)
                .Key(17, P(-0.03f, -27, -0.94f, 0.31f, 0.92f, 0.39f, 3, 0.36f).FootN(-0.94f, 0.33f, -20f))
                .Key(21, P(-0.01f, -25, -0.92f, 0.33f, 0.64f, 0.38f, 4, 0.36f).FootN(-0.92f, 0.3f, -20f))
                .Key(27, P(0.06f, -22, -0.86f, 0.38f, 0.33f, 0.59f, 6, 0.31f).FootN(-0.86f, 0.3f, -20f))
                .Key(32, P(0.19f, 6, 0.36f, -0.06f, 0.34f, 0.67f, 14, 0.36f))
                .Key(35, P(0.07f, 8, 0.48f, -0.32f, 0.25f, 0.75f, 14, 0.27f))
                .Key(38, Rest(), Ease.InOutQuad)
                .Hit(13, 15, Shaft, 16, HitLevel.Mid, new Vector2(0.7f, 0f), stun: 33, hitstop: 10, shake: 0.24f, heavy: true, radius: 0.13f, postureMul: 1.3f).Vector(StrikeVector.Thrust)
                .Gust(13, new Vector2(9f, 0.4f), 0.16f)
                .Fx(11, 18, FxKind.TrailBlade).Fx(13, 13, FxKind.Dust).Sword().Cancel(27).CancelOnHit(24);

            // 3: once round with the fork trailing behind him, sunk to the deck, and up under the foe with it
            prongs = new MoveDef(ProngsId, "Prong Sweep", 46)
                .Key(3, P(0.2f, 2, -0.22f, 0.59f, -0.07f, 1.18f, 11, -0.1f))
                .Key(7, P(0.34f, -10, 0.05f, -0.14f, 0.5f, 2.08f, -158, 0.34f))
                .Key(11, P(-0.05f, -26, 0.56f, -0.35f, -0.22f, 0.37f, -19, -0.1f))
                .Key(13, P(-0.09f, -30, 0.51f, -0.3f, -0.08f, 0.36f, -19, -0.05f))
                .Key(15, P(-0.09f, -21, 0.34f, -0.27f, 0.14f, 0.2f, -6, 0.36f))
                .Key(16, P(-0.12f, -8, 0.3f, -0.56f, 0.99f, 0.59f, 18, 0.18f, 0.49f), Ease.OutQuad)
                .Key(17, P(-0.09f, -1, 0.29f, -0.58f, 0.8f, 1.03f, 31, 0.34f, 0.24f), Ease.Linear)
                .Key(18, P(-0.03f, 9, 0.27f, -0.58f, 0.62f, 1.69f, 52, 0.34f, 0.05f), Ease.Linear)
                .Key(19, P(-0.01f, 10, 0.26f, -0.57f, 0.32f, 1.68f, 55, 0.34f), Ease.Linear)
                .Key(21, P(0, 15, 0.26f, -0.56f, 0.18f, 1.71f, 58, 0.34f))
                .Key(27, P(0.02f, 9, 0.29f, -0.53f, 0.58f, 1.85f, 49, 0.36f))
                .Key(33, P(0.14f, 4, 0.39f, -0.4f, 0.7f, 1.47f, 40, 0.36f))
                .Key(38, P(0.19f, 8, 0.38f, -0.2f, 0.46f, 0.86f, 19, 0.36f))
                .Key(43, P(0.07f, 8, 0.48f, -0.32f, 0.25f, 0.75f, 14, 0.27f))
                .Key(46, Rest(), Ease.InOutQuad)
                .Hit(16, 19, Shaft, 20, HitLevel.Mid, new Vector2(0.3f, 9.8f), stun: 38, hitstop: 12, shake: 0.36f, launch: true, knockdown: true, heavy: true, radius: Wide, postureMul: 1.7f).Vector(StrikeVector.Upward)
                .Gust(16, new Vector2(7f, 8f), 0.2f)
                .Fx(5, 10, FxKind.AfterImage).Fx(12, 22, FxKind.TrailBlade).Fx(12, 12, FxKind.Dust).Sword().Cancel(30).CancelOnHit(26).JumpCancel(26).Normalize();

            // ===================== WEAPON AND A DIRECTION =====================
            // forward: on both knees under whatever comes, and up onto one foot with all of it
            impale = new MoveDef("ryujin.impale", "Tidal Surge", 44)
                .Key(3, P(-0.06f, -7, 0.45f, -0.55f, 0.8f, 0.98f, 8, 0.34f))
                .Key(7, P(-0.32f, 29, -0.13f, -0.34f, 0.2f, 0.76f, 2, 0.34f).FootF(-0.34f, 0.33f, -20f))
                .Key(11, P(-0.17f, -4, -0.14f, 0.68f, 0.42f, 0.73f, 4, 0.08f).FootF(0.68f, 0.32f, -20f))
                .Key(13, P(-0.15f, -6, -0.16f, 0.74f, 0.5f, 0.7f, 4, 0.04f).FootF(0.74f, 0.33f, -20f))
                .Key(15, P(-0.05f, -24, -0.37f, 0.71f, 0.52f, 0.91f, 4, 0.06f).FootF(0.71f, 0.26f, -20f))
                .Key(16, P(-0.04f, -32, -0.32f, 0.53f, 0.74f, 0.59f, 4, 0.36f, 0.13f), Ease.OutQuad)
                .Key(17, P(-0.03f, -30, -0.32f, 0.49f, 0.81f, 0.35f, 4, 0.34f, 0.25f), Ease.Linear)
                .Key(18, P(0.01f, -30, -0.35f, 0.4f, 0.66f, 0.32f, 5, 0.34f, 0.23f), Ease.Linear)
                .Key(19, P(0.02f, -29, -0.38f, 0.37f, 0.6f, 0.35f, 6, 0.34f, 0.19f), Ease.Linear)
                .Key(21, P(0.06f, -28, -0.43f, 0.3f, 0.48f, 0.43f, 8, 0.36f))
                .Key(26, P(0.06f, -27, -0.48f, 0.22f, 0.35f, 0.91f, 9, 0.23f))
                .Key(31, P(0.09f, -19, -0.04f, 0.16f, 0.36f, 1, 11, 0.29f))
                .Key(37, P(0.19f, 10, 0.38f, -0.17f, 0.18f, 0.9f, 14, 0.34f))
                .Key(41, P(0.02f, 7, 0.52f, -0.39f, 0.27f, 0.76f, 14, 0.22f))
                .Key(44, Rest(), Ease.InOutQuad)
                .Armour(4, 19)
                .Hit(16, 19, Shaft, 22, HitLevel.Mid, new Vector2(0.9f, 0f), stun: 40, hitstop: 12, shake: 0.36f, heavy: true, radius: 0.15f, postureMul: 1.8f).Vector(StrikeVector.Thrust)
                .Gust(16, new Vector2(12f, 0.6f), 0.2f)
                .Fx(5, 13, FxKind.AfterImage).Fx(13, 22, FxKind.TrailBlade).Fx(4, 4, FxKind.Dust).Fx(16, 16, FxKind.Dust).Sword().Cancel(32).CancelOnHit(28);

            // back: the fork goes over his shoulder, and the gold end puts the foe where the points can reach him again
            butt = new MoveDef(ButtId, "Butt Strike", 34)
                .Key(2, P(0.1f, 7, 0.47f, -0.41f, -0.03f, 1.25f, 78, 0.26f))
                .Key(5, P(0.15f, 16, 0.46f, -0.4f, -0.35f, 1.46f, 120, 0.34f))
                .Key(8, P(0.17f, 19, 0.46f, -0.39f, -0.44f, 1.5f, 128, 0.34f))
                .Key(9, P(0.18f, 20, 0.46f, -0.39f, -0.47f, 1.5f, 130, 0.34f))
                .Key(11, P(0.05f, 13, 0.39f, -0.54f, -0.3f, 1.3f, 157, 0.34f))
                .Key(12, P(-0.1f, -3, 0.32f, -0.72f, 0.54f, 0.41f, -176, 0.36f, 0.26f), Ease.OutQuad)
                .Key(13, P(-0.16f, -7, 0.31f, -0.71f, 0.58f, 0.23f, -172, 0.36f, 0.32f), Ease.Linear)
                .Key(15, P(-0.16f, -2, 0.34f, -0.67f, 0.06f, 0.52f, -173, 0.06f))
                .Key(19, P(-0.15f, 0, 0.36f, -0.63f, -0.03f, 0.53f, -173, 0.01f))
                .Key(23, P(-0.1f, 2, 0.38f, -0.6f, -0.03f, 0.78f, -174, 0.02f))
                .Key(28, P(0.16f, 11, 0.37f, -0.22f, 0.23f, 1.29f, 56, 0.02f))
                .Key(31, P(0.07f, 9, 0.48f, -0.32f, 0.33f, 1.09f, 25))
                .Key(34, Rest(), Ease.InOutQuad)
                .Hit(12, 13, Gold, 12, HitLevel.Mid, new Vector2(4.4f, 0.4f), stun: 32, hitstop: 9, shake: 0.24f, heavy: true, radius: 0.15f, postureMul: 1.5f).Vector(StrikeVector.Mid)
                .Gust(12, new Vector2(8f, 1.5f), 0.16f)
                .Fx(10, 15, FxKind.TrailFist).Sword().Cancel(23).CancelOnHit(20);

            // down: on his haunches, and the whole shaft round before him a hand over the deck
            sweep = new MoveDef(SweepId, "Shaft Sweep", 40)
                .Key(3, P(-0.31f, -21, 0.63f, -0.46f, -0.22f, 0.96f, -18, -0.1f))
                .Key(6, P(-0.27f, -22, 0.59f, -0.5f, 0.34f, 0.85f, -165, -0.1f))
                .Key(9, P(-0.22f, -21, 0.57f, -0.48f, 0.47f, 0.93f, -167, 0.34f))
                .Key(11, P(-0.22f, -20, 0.57f, -0.48f, 0.39f, 0.9f, -167, 0.31f))
                .Key(13, P(-0.21f, -27, 0.47f, -0.14f, -0.06f, 0.98f, -27, 0.34f))
                .Key(14, P(-0.25f, -32, 0.41f, 0.23f, 0.58f, 0.39f, -15, 0.36f, 0.06f), Ease.OutQuad)
                .Key(15, P(-0.28f, -33, 0.36f, 0.48f, 0.64f, 0.36f, -14, 0.36f, 0.15f), Ease.Linear)
                .Key(16, P(-0.31f, -36, 0.25f, 0.74f, 0.24f, 0.56f, -19, 0.34f), Ease.Linear)
                .Key(17, P(-0.32f, -35, 0.21f, 0.73f, 0.22f, 0.56f, -19, 0.34f), Ease.Linear)
                .Key(19, P(-0.34f, -34, 0.15f, 0.69f, 0.15f, 0.57f, -19, 0.34f))
                .Key(23, P(-0.34f, -32, -0.03f, 0.64f, 0.07f, 0.62f, -19, 0.34f))
                .Key(29, P(-0.36f, -32, -0.02f, 0.65f, -0.06f, 0.75f, -19, 0.34f))
                .Key(34, P(0.19f, 6, 0.37f, -0.09f, 0.32f, 0.72f, 13, 0.36f))
                .Key(37, P(0.11f, 9, 0.45f, -0.27f, 0.35f, 0.68f, 14, 0.24f))
                .Key(40, Rest(), Ease.InOutQuad)
                .Hit(14, 17, Shaft, 14, HitLevel.Low, new Vector2(0.2f, 9.4f), stun: 32, hitstop: 10, shake: 0.26f, launch: true, knockdown: true, otg: true, heavy: true, radius: 0.15f, postureMul: 1.3f).Vector(StrikeVector.Low)
                .Gust(14, new Vector2(9f, -2f), 0.18f)
                .Fx(11, 20, FxKind.TrailBlade).Fx(14, 14, FxKind.Dust).Sword().Cancel(28).CancelOnHit(24).JumpCancel(24).Normalize();

            // up: the trait. From the deck up off both legs, the horns open to the sky
            fork = new MoveDef(ForkId, "Fork Intercept", 42)
                .Key(2, P(-0.03f, -15, 0.47f, -0.4f, 0.23f, 0.85f, 3, 0.34f))
                .Key(5, P(-0.09f, -24, 0.47f, -0.37f, 0.49f, 0.25f, -4, 0.36f))
                .Key(8, P(-0.09f, -26, 0.47f, -0.37f, 0.49f, 0.25f, -6, 0.36f))
                .Key(9, P(-0.09f, -26, 0.47f, -0.37f, 0.48f, 0.27f, -6, 0.36f))
                .Key(11, P(-0.13f, -21, 0.42f, -0.44f, 0.48f, 0.34f, 16, 0.34f))
                .Key(12, P(-0.1f, 1, 0.28f, -0.61f, 0.35f, 1.16f, 46, 0.34f), Ease.OutQuad)
                .Key(13, P(0, 6, 0.26f, -0.62f, 0.3f, 1.47f, 55, 0.34f), Ease.Linear)
                .Key(14, P(0.06f, 9, 0.25f, -0.62f, 0.15f, 1.68f, 63, 0.34f), Ease.Linear)
                .Key(15, P(0.1f, 11, 0.24f, -0.62f, 0.05f, 1.77f, 66, 0.34f), Ease.Linear)
                .Key(16, P(0.11f, 12, 0.24f, -0.62f, 0.04f, 1.79f, 66, 0.34f), Ease.Linear)
                .Key(17, P(0.12f, 12, 0.25f, -0.62f, 0.02f, 1.81f, 66, 0.34f), Ease.Linear)
                .Key(19, P(0.12f, 12, 0.25f, -0.61f, 0.01f, 1.82f, 67, 0.34f))
                .Key(24, P(0.14f, 14, 0.26f, -0.6f, -0.02f, 1.83f, 67, 0.34f))
                .Key(29, P(0.14f, 15, 0.26f, -0.59f, -0.02f, 1.83f, 68, 0.34f))
                .Key(35, P(0.22f, 11, 0.36f, -0.17f, 0.15f, 1.15f, 25, 0.34f))
                .Key(39, P(0.07f, 8, 0.48f, -0.32f, 0.46f, 0.79f, 19, 0.12f))
                .Key(42, Rest(), Ease.InOutQuad)
                .Hit(12, 17, Shaft, 10, HitLevel.Mid, new Vector2(0.3f, 9.2f), stun: 32, hitstop: 9, shake: 0.26f, launch: true, heavy: true, radius: 0.2f, postureMul: 1.5f).Vector(StrikeVector.Upward)
                .Gust(12, new Vector2(4f, 9f), 0.18f)
                .Fx(9, 18, FxKind.TrailBlade).Fx(11, 11, FxKind.Dust).Sword().Cancel(29).CancelOnHit(26).JumpCancel(25);       // the catch on the last live frame goes into the impale before a link can

            // the foe hangs between the horns: levered down before him, the shaft drawn back past his ear, and all of it through him with one arm. No button plays it
            claim = new MoveDef(ClaimId, "Dragon's Claim", 42)
                .Key(3, P(0.16f, 12, 0.34f, -0.54f, -0.06f, 1.36f, 47, 0.34f))
                .Key(6, P(0.13f, 17, 0.36f, -0.45f, 0.17f, 1.24f, 15, -0.09f))
                .Key(9, P(0.14f, 19, 0.44f, -0.44f, 0.13f, 1.21f, 5, -0.02f))
                .Key(11, P(0.13f, 19, 0.45f, -0.43f, 0.1f, 1.2f, 4, 0.04f))
                .Key(13, P(-0.14f, -15, 0.4f, -0.67f, 0.58f, 1.04f, 3, 0.34f))
                .Key(14, P(-0.24f, -34, 0.34f, -0.78f, 0.96f, 0.8f, 3, 0.34f, 0.19f), Ease.OutQuad)
                .Key(15, P(-0.27f, -36, 0.33f, -0.8f, 0.99f, 0.73f, 3, 0.34f, 0.2f), Ease.Linear)
                .Key(16, P(-0.3f, -41, 0.31f, -0.82f, 1.01f, 0.67f, 2, 0.34f, 0.2f), Ease.Linear)
                .Key(17, P(-0.29f, -41, 0.32f, -0.8f, 1.01f, 0.69f, 2, 0.34f, 0.2f), Ease.Linear)
                .Key(19, P(-0.26f, -38, 0.33f, -0.78f, 1.33f, 0.6f, 3, 0.36f))
                .Key(24, P(-0.21f, -34, 0.35f, -0.72f, 1.3f, 0.69f, 4, 0.36f))
                .Key(29, P(0, -19, 0.35f, -0.63f, 0.99f, 0.77f, 10, 0.36f))
                .Key(35, P(0.14f, -8, 0.41f, -0.48f, 0.08f, 1.28f, 14, 0.34f))
                .Key(39, P(0.04f, -1, 0.51f, -0.47f, 0.26f, 1.04f, 14, 0.16f))
                .Key(42, Rest(), Ease.InOutQuad)
                .Hit(14, 17, Shaft, 32, HitLevel.Mid, new Vector2(4.6f, 2.2f), stun: 42, hitstop: 13, shake: 0.5f, knockdown: true, heavy: true, otg: true, radius: 0.2f, postureMul: 2.2f).Vector(StrikeVector.Thrust)
                .Gust(14, new Vector2(14f, 0.6f), 0.2f)
                .Fx(12, 21, FxKind.TrailBlade).Fx(14, 14, FxKind.Dust).Fx(15, 15, FxKind.Shockwave).Sword().Cancel(30).CancelOnHit(27).Normalize();

            // Special: off both feet with the fork behind his head, and down out of the leap with the storm in it
            storm = new MoveDef(StormId, "Stormfall", 46) { meterCost = StormCost }
                .Key(4, P(0.25f, 5, -0.63f, 0.15f, -0.05f, 1.44f, 59, 0.05f).FootN(-0.63f, 0.26f, -20f))
                .Key(8, P(0.45f, 9, -0.56f, 0.03f, -0.26f, 1.92f, 75, 0.09f).FootN(-0.56f, 0.67f, -20f).FootF(0.03f, 0.31f, -20f))
                .Key(12, P(1.02f, 32, 0.54f, -0.16f, -0.53f, 2.51f, 136, 0.34f).FootN(0.54f, 1.03f, -20f).FootF(-0.16f, 0.97f, -20f))
                .Key(15, P(1.07f, 26, 0.29f, -0.16f, -0.15f, 2.69f, 110, 0.34f).FootN(0.29f, 0.87f, -20f).FootF(-0.16f, 1.33f, -20f))
                .Key(17, P(0.5f, -5, 0.04f, 0.57f, 0.44f, 1.93f, 18, 0.34f).FootN(0.04f, 0.88f, -20f).FootF(0.57f, 0.65f, -20f))
                .Key(18, P(0.34f, -33, -1.05f, 0.63f, 0.65f, 1.41f, -46, 0.33f).FootN(-1.05f, 1.25f, -20f).FootF(0.63f, 0.45f, -20f), Ease.OutQuad)
                .Key(19, P(0.22f, -35, -1.06f, 0.49f, 0.76f, 1.1f, -43, 0.34f).FootN(-1.06f, 0.8f, -20f).FootF(0.49f, 0.32f, -20f), Ease.Linear)
                .Key(20, P(-0.03f, -38, -0.78f, 0.26f, 0.56f, 0.73f, -33, 0.34f), Ease.Linear)
                .Key(21, P(-0.03f, -38, -0.75f, 0.25f, 0.54f, 0.72f, -33, 0.34f), Ease.Linear)
                .Key(23, P(-0.01f, -37, -0.71f, 0.24f, 0.46f, 0.81f, -33, 0.34f))
                .Key(28, P(0, -37, -0.67f, 0.22f, 0.42f, 0.82f, -32, 0.34f))
                .Key(33, P(0.05f, -21, -0.12f, 0.22f, 0.31f, 0.91f, -22, 0.34f))
                .Key(39, P(0.19f, 10, 0.38f, -0.17f, 0.18f, 0.89f, 14, 0.34f))
                .Key(43, P(0.02f, 7, 0.52f, -0.39f, 0.27f, 0.76f, 14, 0.22f))
                .Key(46, Rest(), Ease.InOutQuad)
                .Hit(18, 21, Shaft, 36, HitLevel.Overhead, new Vector2(0.4f, 9.8f), stun: 40, hitstop: 13, shake: 0.56f, launch: true, heavy: true, otg: true, radius: 0.22f, postureMul: 2.4f).Vector(StrikeVector.HighOverhead)
                .Gust(18, new Vector2(8f, -10f), 0.24f).Armour(0, 4).Unflinching(5, 20)
                .Fx(6, 14, FxKind.AfterImage).Fx(5, 5, FxKind.Dust).Fx(15, 24, FxKind.TrailBlade).Fx(19, 19, FxKind.Shockwave).Sword().Cancel(33).CancelOnHit(29).JumpCancel(29).Normalize();

            // ===================== THE TRIDENT OUT OF HIS HANDS (RyujinMoves.Trident.cs) =====================
            // past his ear and away with one arm, and all of him after it. What it does is its own, not the move's: he has no blow here
            harpoon = new MoveDef(HarpoonId, "Tidal Harpoon", 44)
                .Key(4, P(0.11f, 9, 0.37f, -0.52f, 0.07f, 1.11f, 8, 0.11f))
                .Key(8, P(0.1f, 14, 0.33f, -0.55f, 0.25f, 1.11f, 4, -0.19f))
                .Key(12, P(-0.03f, -3, 0.36f, -0.58f, 0.36f, 1.11f, 2, 0.34f))
                .Key(15, P(-0.12f, -13, 0.33f, -0.61f, 1.15f, 0.73f, 2, 0.36f))
                .Key(17, P(-0.18f, -17, 0.33f, -0.61f, 1.19f, 0.57f, 2, 0.36f))
                .Key(18, P(-0.22f, -19, 0.33f, -0.61f, 1.19f, 0.49f, 2, 0.36f))
                .Key(22, P(-0.25f, -25, 0.3f, -0.63f, 1.2f, 0.37f, 2, 0.36f))
                .Key(28, P(-0.22f, -24, 0.31f, -0.6f, 1.2f, 0.41f, 2, 0.36f))
                .Key(34, P(-0.01f, -12, 0.34f, -0.55f, 0.87f, 0.66f, 8, 0.36f))
                .Key(39, P(0.19f, 11, 0.37f, -0.17f, 0.26f, 0.81f, 14, 0.34f))
                .Key(44, Rest(), Ease.InOutQuad)
                .Armour(4, LetsFly)
                .Gust(LetsFly, new Vector2(14f, 0.8f), 0.2f)
                .Fx(13, 17, FxKind.AfterImage).Fx(LetsFly, LetsFly, FxKind.Dust).Sword().Step(LetsFly, self => self.LetTridentFly());

            // the empty hand out after it, a jerk back to his ear, and it is there
            recall = new MoveDef(RecallId, "Lightning Recall", 34)
                .Key(3, P(-0.05f, -10, 0.41f, -0.55f, 1, 0.63f, 14, 0.36f))
                .Key(7, P(-0.08f, -12, 0.37f, -0.57f, 0.99f, 0.86f, 14, 0.36f))
                .Key(12, P(-0.05f, 2, 0.38f, -0.52f, 0.31f, 1.17f, 14))
                .Key(17, P(-0.06f, 12, 0.3f, -0.59f, 0.17f, 1.12f, 26, -0.19f))
                .Key(20, P(-0.08f, 16, 0.29f, -0.6f, 0.13f, 1.17f, 38, -0.19f))
                .Key(24, P(-0.05f, 10, 0.31f, -0.58f, 0.1f, 1.11f, 28, -0.07f))
                .Key(29, P(0.19f, 10, 0.37f, -0.18f, 0.11f, 0.96f, 14, 0.34f))
                .Key(34, Rest(), Ease.InOutQuad)
                .Armour(0, RecallHas)
                .Fx(RecallHas, RecallHas, FxKind.Dust).Sword().Step(2, self => self.CallTrident());

            // gone, and there, with both fists on the shaft; and it comes up out of the ground through whoever is at it
            blink = new MoveDef(BlinkId, "Storm Blink", 48)
                .Key(3, P(-0.23f, -12, 0.51f, -0.28f, 0.53f, 0.6f, -24, 0.36f))
                .Key(6, P(-0.26f, -12, 0.52f, -0.26f, 0.55f, 0.57f, -22, 0.36f))
                .Key(9, P(-0.27f, -9, 0.53f, -0.25f, 0.56f, 0.59f, -23, 0.36f))
                .Key(11, P(-0.26f, -7, 0.53f, -0.25f, 0.56f, 0.62f, -25, 0.36f))
                .Key(13, P(-0.21f, -2, 0.52f, -0.27f, 0.54f, 0.75f, -34, 0.36f))
                .Key(14, P(-0.16f, 2, 0.5f, -0.29f, 0.59f, 0.86f, -12, 0.34f, 0.03f), Ease.OutQuad)
                .Key(15, P(-0.03f, 5, 0.49f, -0.33f, 0.45f, 1.15f, 12, 0.34f), Ease.Linear)
                .Key(16, P(0.1f, 8, 0.47f, -0.36f, 0.38f, 1.33f, 37, 0.34f), Ease.Linear)
                .Key(17, P(0.24f, 12, 0.43f, -0.4f, 0.38f, 1.52f, 56, 0.34f), Ease.Linear)
                .Key(18, P(0.29f, 13, 0.38f, -0.41f, 0.12f, 1.51f, 68, 0.34f), Ease.Linear)
                .Key(20, P(0.28f, 17, 0.34f, -0.41f, -0.33f, 1.57f, 82, 0.33f))
                .Key(26, P(0.22f, 16, 0.35f, -0.41f, -0.27f, 1.51f, 84, 0.33f))
                .Key(33, P(0.18f, 11, 0.37f, -0.39f, 0.23f, 1.38f, 64, 0.34f))
                .Key(40, P(0.21f, 10, 0.37f, -0.16f, 0.2f, 0.92f, 14, 0.34f))
                .Key(44, P(0.1f, 9, 0.46f, -0.29f, 0.26f, 0.77f, 14, 0.27f))
                .Key(48, Rest(), Ease.InOutQuad)
                .Invuln(0, 12).Unflinching(13, 19).Vanish(0, BlinkThere - 1)
                .Hit(14, 18, Shaft, 36, HitLevel.Mid, new Vector2(0.8f, 9.6f), stun: 42, hitstop: 13, shake: 0.56f, launch: true, knockdown: true, heavy: true, otg: true, radius: 0.24f, postureMul: 2.6f).Vector(StrikeVector.Upward)
                .Gust(14, new Vector2(5f, 12f), 0.24f)
                .Fx(12, 22, FxKind.TrailBlade).Fx(14, 14, FxKind.Shockwave).Sword().Step(BlinkThere, self => self.BlinkToTrident()).Cancel(34).CancelOnHit(30).JumpCancel(28);

            // ===================== IN THE AIR =====================
            plunge = new MoveDef("ryujin.plunge", "Angled Plunge", 40)
                .Key(3, P(0.14f, 15, -0.22f, -0.41f, 0.15f, 1.76f, 58, 0.34f))
                .Key(6, P(-0.13f, 30, -0.5f, -0.65f, -0.2f, 1.54f, 82, 0.34f))
                .Key(8, P(-0.11f, -3, -0.33f, -0.76f, 0.32f, 1.44f, 20, 0.34f).FootF(-0.76f, 0.53f, -20f))
                .Key(10, P(0.19f, -29, -0.02f, -0.72f, 0.6f, 1.26f, -46, 0.34f).FootF(-0.72f, 0.74f, -20f), Ease.OutQuad)
                .Key(12, P(0.23f, -31, 0.02f, -0.71f, 0.62f, 1.27f, -48, 0.34f).FootF(-0.71f, 0.74f, -20f), Ease.Linear)
                .Key(16, P(0.29f, -35, 0.12f, -0.69f, 0.87f, 1.02f, -52, 0.34f, 0.03f).FootF(-0.69f, 0.71f, -20f), Ease.Linear)
                .Key(22, P(0.31f, -36, 0.24f, -0.61f, 0.83f, 0.68f, -54, 0.36f, 0.19f).FootF(-0.61f, 0.57f, -20f), Ease.Linear)
                .Key(28, P(0.24f, -30, 0.46f, -0.33f, 0.61f, 0.51f, -50, 0.36f, 0.24f).FootF(-0.33f, 0.25f, -20f), Ease.Linear)
                .Key(33, P(0.23f, -31, 0.49f, -0.25f, 0.67f, 0.42f, -50, 0.36f))
                .Key(40, Rest(), Ease.InOutQuad)
                .Hit(10, 28, Shaft, 17, HitLevel.Overhead, new Vector2(0.8f, -5f), stun: 30, hitstop: 11, shake: 0.34f, knockdown: true, heavy: true, radius: 0.15f, postureMul: 1.6f).Vector(StrikeVector.HighOverhead)
                .Gust(10, new Vector2(6f, -8f), 0.18f)
                .Fx(8, 28, FxKind.TrailBlade).Sword().Air();
            plunge.Move(10, 10, 2.4f, -8f, true);

            airJab = new MoveDef("ryujin.airJab", "Falling Prod", 28)
                .Key(3, P(0.18f, -2, 0.15f, 0.36f, -0.06f, 1.43f, 8, 0.24f).FootF(0.36f, 0.27f, -20f))
                .Key(6, P(0.17f, -3, 0.11f, 0.36f, 0.12f, 1.4f, -3, 0.33f).FootF(0.36f, 0.26f, -20f))
                .Key(8, P(0.15f, -8, 0.11f, 0.37f, 0.77f, 1.15f, -12, 0.34f).FootF(0.37f, 0.26f, -20f), Ease.OutQuad)
                .Key(10, P(0.14f, -9, 0.13f, 0.35f, 0.71f, 1.13f, -13, 0.34f, 0.04f), Ease.Linear)
                .Key(14, P(0.14f, -9, 0.24f, 0.26f, 0.63f, 0.83f, -10, 0.36f, 0.15f), Ease.Linear)
                .Key(20, P(0.14f, -11, 0.27f, 0.21f, 0.64f, 0.65f, -8, 0.36f))
                .Key(28, Rest(), Ease.InOutQuad)
                .Hit(8, 14, Shaft, 9, HitLevel.Overhead, new Vector2(0.8f, 2.4f), stun: 22, hitstop: 7, shake: 0.14f, radius: 0.13f).Vector(StrikeVector.Thrust)
                .Fx(7, 15, FxKind.TrailBlade).Sword().Air();

            // ===================== SHORT WORK (Punch) =====================
            jab = new MoveDef("ryujin.jab", "Fork Prod", 28)
                .Key(4, P(0.12f, 19, 0.25f, -0.28f, 0.3f, 1.22f, 16, 0.01f))
                .Key(7, P(0.1f, 12, 0.26f, -0.43f, 0.31f, 1.2f, 14, 0.1f))
                .Key(9, P(-0.01f, -18, 0.32f, -0.62f, 0.73f, 1.04f, 8, 0.34f))
                .Key(10, P(-0.05f, -24, 0.33f, -0.68f, 0.75f, 1, 6, 0.34f, 0.03f), Ease.OutQuad)
                .Key(11, P(-0.08f, -25, 0.29f, -0.71f, 0.66f, 0.96f, 6, 0.34f), Ease.Linear)
                .Key(14, P(0.01f, -5, 0.22f, -0.49f, 0.35f, 1, 12, 0.26f))
                .Key(18, P(0.19f, 8, 0.32f, -0.17f, 0.41f, 0.99f, 14, 0.09f))
                .Key(23, P(0.1f, 9, 0.46f, -0.29f, 0.31f, 0.78f, 14, 0.18f))
                .Key(28, Rest(), Ease.InOutQuad)
                .Hit(10, 11, Shaft, 8, HitLevel.High, new Vector2(0.5f, 0f), stun: 25, hitstop: 7, shake: 0.1f, radius: 0.13f).Vector(StrikeVector.Thrust)
                .Fx(9, 13, FxKind.TrailBlade).Sword().Cancel(19).CancelOnHit(17);

            // bent back with the horns behind his head, and the whole back throws them down over a guard
            rake = new MoveDef("ryujin.rake", "Horn Rake", 36)
                .Key(3, P(0.1f, 17, 0.44f, -0.54f, -0.45f, 1.57f, 89, 0.34f))
                .Key(5, P(0.1f, 26, 0.38f, -0.59f, -0.58f, 1.53f, 122, 0.34f))
                .Key(9, P(0.1f, 28, 0.35f, -0.59f, -0.94f, 1.36f, 137, 0.34f))
                .Key(10, P(0.1f, 28, 0.34f, -0.59f, -0.92f, 1.32f, 138, 0.36f))
                .Key(12, P(-0.03f, 16, 0.29f, -0.58f, -0.29f, 1.37f, 77, 0.14f))
                .Key(13, P(-0.08f, -26, 0.33f, -0.54f, 0.57f, 0.95f, 2, 0.34f), Ease.OutQuad)
                .Key(14, P(-0.09f, -44, 0.25f, -0.58f, 0.91f, 0.62f, -27, 0.34f, 0.22f), Ease.Linear)
                .Key(15, P(-0.1f, -46, 0.21f, -0.61f, 0.87f, 0.66f, -28, 0.36f, 0.17f), Ease.Linear)
                .Key(17, P(-0.1f, -45, 0.2f, -0.6f, 0.87f, 0.68f, -30, 0.36f))
                .Key(21, P(-0.09f, -42, 0.2f, -0.6f, 0.92f, 0.66f, -29, 0.36f))
                .Key(25, P(-0.08f, -40, 0.21f, -0.6f, 0.97f, 0.65f, -29, 0.36f))
                .Key(30, P(0.2f, 1, 0.35f, -0.16f, 0.32f, 0.66f, 2, 0.36f))
                .Key(33, P(0.11f, 7, 0.45f, -0.27f, 0.14f, 0.72f, 8, 0.36f))
                .Key(36, Rest(), Ease.InOutQuad)
                .Hit(13, 15, Shaft, 13, HitLevel.Overhead, new Vector2(0.5f, 0f), stun: 31, hitstop: 9, shake: 0.2f, radius: 0.15f, postureMul: 1.2f).Vector(StrikeVector.HighOverhead)
                .Fx(10, 18, FxKind.TrailBlade).Sword().Cancel(25).CancelOnHit(22);

            step = new MoveDef("ryujin.step", "Stepping Prod", 36)
                .Key(3, P(0.15f, -7, 0.37f, -0.11f, 0.3f, 1.08f, 11, -0.1f))
                .Key(5, P(0.14f, -7, 0.38f, -0.1f, 0.25f, 1.09f, 9, -0.14f))
                .Key(9, P(0.13f, -3, 0.37f, -0.1f, 0.26f, 1.07f, 8, -0.17f))
                .Key(10, P(0.12f, -3, 0.37f, -0.1f, 0.26f, 1.07f, 8, -0.17f))
                .Key(12, P(0.04f, -16, 0.38f, -0.4f, 0.36f, 0.75f, 4, 0.18f))
                .Key(13, P(-0.06f, -32, 0.52f, -0.79f, 0.58f, 0.97f, 0, 0.34f).FootF(-0.79f, 0.33f, -20f), Ease.OutQuad)
                .Key(14, P(-0.11f, -39, 0.47f, -0.83f, 0.62f, 0.91f, 0, 0.34f).FootF(-0.83f, 0.32f, -20f), Ease.Linear)
                .Key(15, P(-0.13f, -40, 0.45f, -0.84f, 0.63f, 0.87f, 0, 0.34f).FootF(-0.84f, 0.3f, -20f), Ease.Linear)
                .Key(17, P(-0.15f, -40, 0.46f, -0.84f, 0.63f, 0.86f, 2, 0.34f).FootF(-0.84f, 0.27f, -20f))
                .Key(21, P(-0.15f, -38, 0.48f, -0.82f, 0.61f, 0.86f, 4, 0.34f))
                .Key(25, P(-0.1f, -35, 0.5f, -0.81f, 0.56f, 0.88f, 5, 0.34f).FootF(-0.81f, 0.25f, -20f))
                .Key(30, P(0.19f, 5, 0.39f, -0.16f, 0.38f, 1.07f, 14, 0.08f))
                .Key(33, P(0.11f, 10, 0.45f, -0.27f, 0.28f, 0.85f, 14, 0.18f))
                .Key(36, Rest(), Ease.InOutQuad)
                .Hit(13, 15, Shaft, 13, HitLevel.High, new Vector2(0.9f, 0f), stun: 30, hitstop: 9, shake: 0.18f, radius: 0.13f, postureMul: 1.1f).Vector(StrikeVector.Thrust)
                .Fx(11, 17, FxKind.TrailBlade).Fx(12, 12, FxKind.Dust).Sword().Cancel(25).CancelOnHit(22);

            lowJab = new MoveDef("ryujin.lowJab", "Shin Prod", 28)
                .Key(4, P(0.21f, -3, 0.52f, -0.39f, 0.12f, 1.36f, 5, -0.14f))
                .Key(7, P(0.02f, -11, 0.58f, -0.3f, 0.14f, 0.42f, -3))
                .Key(9, P(-0.18f, -31, 0.61f, -0.27f, 0.44f, 0.41f, -12, 0.36f))
                .Key(10, P(-0.24f, -34, 0.62f, -0.26f, 0.62f, 0.29f, -10, 0.36f, 0.23f), Ease.OutQuad)
                .Key(11, P(-0.25f, -34, 0.63f, -0.25f, 0.66f, 0.29f, -10, 0.36f, 0.26f), Ease.Linear)
                .Key(14, P(-0.17f, -11, 0.64f, -0.24f, 0.47f, 0.24f, -7, 0.36f))
                .Key(19, P(0.21f, 10, 0.38f, -0.16f, 0.14f, 0.86f, 8, 0.27f))
                .Key(24, P(0.04f, 8, 0.51f, -0.36f, 0.19f, 0.75f, 12, 0.27f))
                .Key(28, Rest(), Ease.InOutQuad)
                .Hit(10, 11, Shaft, 8, HitLevel.Low, new Vector2(0.5f, 0f), stun: 25, hitstop: 6, shake: 0.08f, radius: 0.13f).Vector(StrikeVector.Thrust)
                .Fx(9, 13, FxKind.TrailBlade).Sword().Cancel(19).CancelOnHit(17);

            pin = new MoveDef("ryujin.pin", "Fork Pin", 38)
                .Key(3, P(0.17f, -1, 0.45f, -0.39f, 0.08f, 1.75f, 13, 0.09f))
                .Key(6, P(0.24f, 2, 0.46f, -0.37f, 0.18f, 1.69f, -8, 0.03f))
                .Key(9, P(0.28f, 3, 0.48f, -0.38f, 0.19f, 1.62f, -18, 0.02f))
                .Key(11, P(0.28f, 3, 0.49f, -0.38f, 0.19f, 1.6f, -20, 0.02f))
                .Key(13, P(0.15f, -10, 0.55f, -0.37f, 0.2f, 1.34f, -43, 0.32f))
                .Key(14, P(0, -21, 0.58f, -0.37f, 0.53f, 0.89f, -45, 0.36f), Ease.OutQuad)
                .Key(15, P(-0.07f, -26, 0.57f, -0.38f, 0.48f, 0.55f, -21, 0.36f, 0.12f), Ease.Linear)
                .Key(16, P(-0.15f, -32, 0.56f, -0.4f, 0.38f, 0.38f, -10, 0.36f, 0.04f), Ease.Linear)
                .Key(17, P(-0.17f, -34, 0.56f, -0.4f, 0.38f, 0.35f, -9, 0.36f, 0.04f), Ease.Linear)
                .Key(19, P(-0.18f, -35, 0.55f, -0.4f, 0.4f, 0.35f, -8, 0.36f))
                .Key(23, P(-0.14f, -34, 0.55f, -0.4f, 0.44f, 0.39f, -11, 0.36f))
                .Key(27, P(-0.06f, -32, 0.55f, -0.41f, 0.47f, 0.47f, -16, 0.36f))
                .Key(32, P(0.21f, 7, 0.4f, -0.16f, 0.3f, 0.63f, 7, 0.36f))
                .Key(35, P(0.11f, 11, 0.45f, -0.27f, 0.16f, 0.73f, 11, 0.36f))
                .Key(38, Rest(), Ease.InOutQuad)
                .Hit(14, 17, Shaft, 14, HitLevel.Mid, new Vector2(0.3f, 0.8f), stun: 26, hitstop: 10, shake: 0.28f, otg: true, heavy: true, radius: 0.18f).Vector(StrikeVector.HighOverhead)
                .Fx(11, 19, FxKind.TrailBlade).Fx(15, 15, FxKind.Dust).Sword().Cancel(27).CancelOnHit(24);

            // ===================== THE LEGS (Kick): the shaft in his right fist =====================
            kick = new MoveDef("ryujin.kick", "Front Kick", 27)
                .Key(4, P(0.16f, 10, 0.28f, -0.09f, 0.27f, 1.17f, 45, 0.08f).FootF(-0.09f, 0.42f, -20f))
                .Key(6, P(0.14f, 15, 0.21f, 0.56f, 0.25f, 1.29f, 55, -0.12f).FootF(0.56f, 0.79f, -20f))
                .Key(8, P(0.07f, 23, 0.05f, 0.84f, 0.06f, 1.21f, 59, -0.11f).FootF(0.84f, 1.42f, -20f))
                .Key(9, P(0.05f, 27, 0.03f, 0.78f, 0.06f, 1.25f, 60, -0.06f, 0.5f).FootF(1.05f, 1.73f, 100f), Ease.OutQuad)
                .Key(10, P(0.04f, 30, 0.02f, 0.89f, -0.01f, 1.17f, 58, 0.08f, 0.5f).FootF(1.23f, 1.56f, 100f), Ease.Linear)
                .Key(13, P(0.16f, 12, 0.2f, 0.64f, 0.14f, 1.18f, 42, 0.14f).FootF(0.64f, 0.54f, -20f))
                .Key(19, P(0.19f, 10, 0.38f, -0.17f, 0.2f, 0.84f, 14, 0.34f))
                .Key(27, Rest(), Ease.InOutQuad)
                .Hit(9, 10, RearBoot, 7, HitLevel.Mid, new Vector2(0.6f, 0f), stun: 27, hitstop: 6, shake: 0.1f, radius: 0.14f)
                .Fx(7, 12, FxKind.TrailFootF).Cancel(18).CancelOnHit(16);

            push = new MoveDef("ryujin.push", "Push Kick", 30)
                .Key(4, P(0.14f, 12, 0.2f, -0.4f, 0.23f, 1.2f, 51, 0.34f))
                .Key(7, P(0.12f, 33, 0.14f, -0.09f, 0.11f, 1.2f, 68, 0.34f))
                .Key(9, P(0.09f, 59, 0.58f, -0.2f, -0.21f, 1.02f, 83, 0.34f).FootN(0.58f, 0.61f, -20f))
                .Key(10, P(0.12f, 67, 0.74f, -0.22f, -0.28f, 0.98f, 86, 0.34f, 0.12f).FootN(1.13f, 0.69f, 100f), Ease.OutQuad)
                .Key(11, P(0.12f, 71, 0.93f, -0.2f, -0.19f, 0.96f, 88, 0.34f, 0.4f).FootN(1.34f, 1.45f, 100f), Ease.Linear)
                .Key(12, P(0.11f, 73, 0.87f, -0.19f, -0.07f, 0.93f, 86, 0.34f, 0.4f).FootN(1.23f, 1.57f, 100f), Ease.Linear)
                .Key(15, P(0.13f, 52, 0.62f, -0.22f, 0.25f, 1.32f, 69, -0.1f).FootN(0.62f, 0.61f, -20f))
                .Key(21, P(0.21f, 14, 0.37f, -0.16f, 0.24f, 0.69f, 14, 0.36f))
                .Key(30, Rest(), Ease.InOutQuad)
                .Hit(10, 12, LeadBoot, 8, HitLevel.Mid, new Vector2(3.6f, 0f), stun: 30, hitstop: 7, shake: 0.16f, radius: 0.14f, postureMul: 1.3f).Vector(StrikeVector.Thrust)
                .Fx(8, 14, FxKind.TrailFootN).Cancel(20).CancelOnHit(18);

            // head over heels along the planted shaft, and the heels come down first
            vault = new MoveDef("ryujin.vault", "Dragon Vault", 38)
                .Key(3, P(0.44f, -30, -0.14f, -0.13f, 0.89f, 1.04f, -50, 0.36f))
                .Key(6, P(0.4f, -97, -0.53f, -0.54f, -0.04f, 0.97f, -76, 0.36f).FootN(-0.53f, 0.39f, -20f).FootF(-0.54f, 0.71f, -20f))
                .Key(9, P(0.1f, 174, -0.64f, -0.73f, -0.28f, 0.26f, -104, -0.1f).FootN(-0.64f, 1.02f, -20f).FootF(-0.73f, 1.21f, -20f))
                .Key(11, P(-0.07f, 131, -0.18f, -0.31f, -0.5f, 0.28f, -121, 0.04f).FootN(-0.18f, 1.3f, -20f).FootF(-0.31f, 1.53f, -20f))
                .Key(13, P(-0.17f, 70, 0.65f, 0.7f, -0.51f, 1.13f, -166, 0.34f).FootN(0.65f, 0.47f, -20f).FootF(0.7f, 0.77f, -20f))
                .Key(14, P(0.03f, 48, 0.46f, 0.93f, -0.25f, 1.44f, 170, 0.26f, 0.47f).FootN(0.46f, 0.42f, -20f).FootF(1.26f, 0.33f, 100f), Ease.OutQuad)
                .Key(15, P(0.14f, 33, 0.2f, 1, -0.09f, 1.58f, 151, 0.14f, 0.5f).FootN(0.2f, 0.34f, -20f).FootF(1.32f, 0.33f, 100f), Ease.Linear)
                .Key(16, P(0.39f, 33, -0.19f, 0.83f, 0.09f, 1.63f, 117, 0.34f, 0.42f).FootF(1.11f, 0.57f, 100f), Ease.Linear)
                .Key(21, P(0.16f, 29, 0.13f, 0.63f, 0.55f, 1.07f, 36, 0.34f).FootF(0.63f, 0.43f, -20f))
                .Key(29, P(0.18f, 13, 0.39f, -0.19f, 0.22f, 0.79f, 14, 0.34f))
                .Key(38, Rest(), Ease.InOutQuad)
                .Hit(14, 16, RearBoot, 13, HitLevel.Overhead, new Vector2(0.7f, 0f), stun: 34, hitstop: 9, shake: 0.26f, heavy: true, radius: 0.17f, postureMul: 1.5f)
                .Fx(4, 12, FxKind.AfterImage).Fx(12, 18, FxKind.TrailFootF).Fx(3, 3, FxKind.Dust).Fx(16, 16, FxKind.Dust).Cancel(26).CancelOnHit(23);

            lowKick = new MoveDef("ryujin.lowKick", "Low Kick", 27)
                .Key(4, P(0.15f, -8, 0.39f, -0.18f, -0.09f, 1.52f, 42, -0.04f))
                .Key(6, P(0.06f, 4, 0.57f, -0.19f, -0.26f, 1.32f, 55, 0.3f))
                .Key(8, P(-0.06f, 22, 0.65f, -0.37f, -0.2f, 1.17f, 64, 0.34f))
                .Key(9, P(-0.1f, 26, 0.65f, -0.41f, -0.09f, 1.2f, 66, 0.34f, 0.39f).FootN(0.78f, -0.3f, 100f), Ease.OutQuad)
                .Key(10, P(-0.1f, 28, 0.64f, -0.42f, -0.1f, 1.13f, 68, 0.34f, 0.37f).FootN(0.77f, -0.3f, 100f), Ease.Linear)
                .Key(13, P(0.02f, 6, 0.55f, -0.27f, -0.01f, 1.1f, 51))
                .Key(19, P(0.19f, 13, 0.38f, -0.17f, 0.23f, 0.78f, 14, 0.34f))
                .Key(27, Rest(), Ease.InOutQuad)
                .Hit(9, 10, LeadBoot, 7, HitLevel.Low, new Vector2(0.4f, 0f), stun: 26, hitstop: 6, shake: 0.09f, radius: 0.14f)
                .Fx(7, 12, FxKind.TrailFootN).Cancel(18).CancelOnHit(16);

            airKick = new MoveDef("ryujin.airKick", "Drop Kick", 28)
                .Key(3, P(-0.3f, 43, 0.15f, 0.4f, 0.37f, 0.52f, 48, 0.36f).FootF(0.4f, 0.48f, -20f))
                .Key(6, P(0.14f, 63, -0.21f, 0.73f, -0.29f, 1.04f, 60, 0.34f, 0.23f).FootF(1.12f, 0.64f, 100f), Ease.OutQuad)
                .Key(9, P(0.18f, 64, -0.25f, 0.75f, -0.3f, 1.08f, 60, 0.34f, 0.24f).FootF(1.15f, 0.72f, 100f), Ease.Linear)
                .Key(12, P(0.21f, 65, -0.28f, 0.77f, -0.32f, 1.11f, 60, 0.34f, 0.26f).FootF(1.17f, 0.79f, 100f), Ease.Linear)
                .Key(15, P(0.28f, 67, -0.35f, 0.78f, -0.35f, 1.17f, 59, 0.34f, 0.27f).FootF(1.18f, 0.94f, 100f), Ease.Linear)
                .Key(20, P(0.05f, 93, -0.19f, 0.54f, -0.38f, 0.51f, 48, 0.34f).FootF(0.54f, 0.52f, -20f))
                .Key(28, Rest(), Ease.InOutQuad)
                .Hit(6, 15, RearBoot, 5, HitLevel.Overhead, new Vector2(1.4f, 2f), stun: 19, hitstop: 5, shake: 0.09f, radius: 0.13f)
                .Fx(5, 15, FxKind.TrailFootF).Air();

            // ===================== THE STEPS =====================
            // The foot that bears him stands still and he goes on over it; while neither is on the deck he is carried on to where the blow lands. Taken from the drawings
            Way(check, 0, -2, 0.6f, 3.8f, 6.6f, 10, 14.6f, 19.8f, 25, 29.5f, 33, 36.3f, 39.8f, 42.8f, 44.1f, 44.5f, 44.6f, 44.6f, 44.5f, 44.3f, 43.9f, 43.5f, 43, 42.5f, 41.7f, 40.9f, 40.3f, 40, 39.4f, 38.6f, 38, 37.9f);
            Way(thrust, 0, 1, 3.6f, 8.7f, 16.5f, 26.1f, 36.9f, 48.1f, 58.9f, 68.5f, 76.3f, 81.8f, 86.4f, 93.7f, 95.9f, 95.3f, 95.3f, 95.3f, 94.4f, 93.7f, 92.8f);
            Way(prongs, 1.1f, 5, 10, 16.2f, 23.6f, 31.9f, 40.8f, 50, 59.2f, 68.1f, 76.4f, 83.8f, 90, 94.8f, 98.1f, 100.1f, 102.3f, 102, 102.7f, 102.9f, 102.9f, 102.8f, 102.8f, 102.1f, 102.1f, 101.2f, 99.6f, 97.9f);
            Way(impale, 0, 1.1f, 4.1f, 10.3f, 19.7f, 31.7f, 45.9f, 61.3f, 77.5f, 93.7f, 109.1f, 123.3f, 135.3f, 144.7f, 150.9f, 153.9f, 154.9f, 155, 155, 155, 155, 155, 155, 155, 155, 155.2f, 156.1f, 157.4f, 158.2f, 158.4f, 158.4f, 158.1f, 157.1f, 155.1f, 153, 151.6f, 151, 150.9f);
            Way(butt, 0, 0.1f, 0.4f, 1.1f, 3.2f, 7.1f, 12.7f, 19.2f, 25.7f, 31.2f, 35.2f, 37.3f, 37.7f, 37, 36.1f, 35.5f, 34.9f, 34.3f, 33.8f, 33.5f, 33.3f, 33.2f, 33.1f, 33.1f, 33.1f, 33.1f, 33.1f, 32.8f, 32.3f, 32, 31.9f);
            Way(sweep, 0, -4.8f, -1.6f, 1.3f, 3.5f, 6.6f, 11.4f, 17.6f, 24.4f, 31.5f, 38.4f, 44.5f, 49.4f, 52.7f, 52.7f, 52.7f, 56.4f, 59.5f, 59.5f, 65.8f, 72.1f, 72.1f, 80.8f, 81.7f, 81.7f, 81.7f, 81.2f, 80.5f, 79.2f, 79.2f, 72.5f, 72.5f, 72.5f, 71.6f);
            Way(fork, 0, 0.4f, 1.5f, 3.7f, 6.8f, 10.7f, 15, 19.3f, 23.2f, 26.3f, 28.6f, 30.3f, 31.7f, 32.9f, 33.5f, 33.5f, 33.4f, 33.3f, 33.2f, 33.1f, 32.9f, 32.7f, 32.5f, 32.4f, 32.3f, 32.2f, 32.1f, 32, 32, 31.9f, 31.7f, 31.2f, 30.5f, 29.4f, 27.8f, 26.2f, 25.5f, 25.3f);
            Way(claim, 0, -0.1f, 0, 0.2f, 0.9f, 2.7f, 6.1f, 11.2f, 17.2f, 23.5f, 29.5f, 34.8f, 39.6f, 43.6f, 44.9f, 46.6f, 46.2f, 45.1f, 45.1f, 45.1f, 44.4f, 44, 43.6f, 43.6f, 43.6f, 42.4f, 42.2f, 42.2f, 43.1f, 44, 44, 43.6f, 43.6f, 38.3f, 36.7f, 35.6f, 35.6f, 35.6f, 35.6f, 35.6f, 36.8f);
            Way(storm, 3, 13, 27, 42, 56, 69, 81, 92, 102, 111, 119, 126, 132, 137, 141, 144.5f, 147, 148.5f, 149.1f, 150, 150.8f, 151.6f, 152.1f, 152.3f, 152.6f, 152.8f, 153, 153.3f, 153.6f, 153.9f, 153.9f, 153.9f, 154.4f, 155.4f, 156, 155.4f, 153.9f, 152.6f, 151.9f, 151.8f);
            Way(harpoon, 0, -0.4f, 3.4f, 5.9f, 7.5f, 8.8f, 10.4f, 12.9f, 16.7f, 21.4f, 26.6f, 32.1f, 37.3f, 42, 45.7f, 48.3f, 49.6f, 50.2f, 50.5f, 51.2f, 52, 52.6f, 52.9f, 52.9f, 52.8f, 52.6f, 52.2f, 51.5f, 50.7f, 50, 49.4f, 49.1f, 48.9f, 48.9f, 48.8f, 48.5f, 47.7f, 46.8f, 46.2f, 46);
            Way(blink, 0, -0.4f, -0.8f, -1.2f, -1.6f, -2.1f, -2.6f, -2.9f, -3.1f, -3.2f, -3, -2.2f, -1.1f, 0, 0.5f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.6f, 0.5f, 0.2f, -0.2f, -0.5f, -0.7f, -0.9f, -1.1f, -1.4f, -2.5f, -5.1f, -8.4f, -11.7f, -16.2f, -20.6f, -22.7f, -23, -22.8f, -22.7f);
            Way(jab, 0, 0.7f, 2.4f, 5.8f, 10.5f, 16, 21.5f, 26.2f, 29.3f, 31.4f, 34.6f, 42, 42, 41.8f, 41.6f, 38.9f, 38.9f, 38.9f, 36.8f);
            Way(rake, 0, 3.5f, 9.2f, 12.7f, 14.8f, 17.3f, 20.6f, 24.6f, 28.8f, 32.8f, 36.1f, 38.7f, 41.5f, 45, 47.9f, 49.2f, 49.5f, 49.6f, 49.6f, 49.6f, 49.7f, 49.6f, 49.5f, 49.3f, 49.1f, 49, 48.9f, 48.7f, 48.1f, 47.3f, 46.8f, 46.7f);
            Way(step, 0, 0.7f, 2.5f, 6.2f, 11.6f, 18.4f, 26.1f, 33.9f, 41.6f, 48.4f, 53.8f, 57.8f, 61.2f, 67, 68.8f, 68, 68, 67.5f, 67.5f, 66.3f, 65.6f);
            Way(lowJab, 0, 0.6f, 2.1f, 5, 9.2f, 14, 18.8f, 23, 25.8f, 27.1f, 25.6f, 27.2f, 27.2f, 25, 19.9f, 17.1f, 17.1f, 17.1f, 16.5f);
            Way(pin, 0, -8.2f, -8.6f, -8.2f, -7.3f, -4.8f, -0.6f, 4.5f, 10.2f, 15.8f, 20.9f, 25.2f, 28.1f, 30, 31.4f, 32.5f, 33, 33.1f, 33, 32.8f, 32.5f, 32.3f, 32.4f, 32.5f);
            Way(kick, 0, 2.4f, 5.9f, 10.8f, 16.4f, 22.1f, 27, 30.8f, 33.1f, 34.1f, 34.3f, 34.4f, 34.4f, 34.4f, 34.4f, 34.4f, 34.3f, 34, 33.5f, 33.2f, 33.2f);
            Way(push, 0, 2.5f, 6.4f, 11.8f, 18.3f, 25.1f, 31.6f, 37.1f, 40.9f, 42.5f, 40.5f, 39.8f, 41.9f, 41.9f, 42.9f, 43.4f, 43.2f, 40.6f, 40.6f, 38.3f);
            Way(vault, 0, 3.7f, 9.5f, 18.1f, 29.1f, 41.8f, 55.5f, 69.5f, 83.2f, 95.9f, 106.9f, 115.5f, 121.2f, 124, 124.9f, 125, 125, 125, 125, 125, 125, 125, 124.9f, 124.3f, 123.4f, 122.5f, 121.8f, 121.3f, 121, 121);
            Way(lowKick, 0, 2.3f, 5.7f, 10.4f, 15.8f, 21.3f, 25.9f, 28.9f, 30.6f, 33.2f, 38.6f, 40.2f, 40.7f, 41.7f, 43, 43.5f, 43, 42.6f, 42.8f, 43.1f, 43.2f);

            // ===================== THE CATCH =====================
            for (int f = 1; f < Catches; f++)
            {
                int left = Catches - f;
                fork.Step(f, self => self.DrawToHorns(left));
            }
            for (int f = Catches; f < fork.total; f++) fork.Step(f, self => { self.HoldOnHorns(true); self.ClaimCaught(claim); });
            for (int f = 0; f < 14; f++) claim.Step(f, self => self.HoldOnHorns(false));

            // ===================== THE LINKS =====================
            // the three buttons weave: after any blow that landed each of them has something, and a kick leads back into the fork
            Links(check, s: thrust, p: rake, k: kick);
            Links(thrust, s: prongs, p: rake, k: push);
            Links(prongs, s: fork, p: rake, k: vault);
            Links(impale, s: prongs, p: rake, k: vault);
            Links(butt, s: impale, p: step, k: push);
            Links(sweep, s: fork, p: rake, k: vault);
            Links(fork, s: prongs, p: rake, k: vault);
            Links(claim, s: impale, p: pin, k: push);
            Links(storm, s: fork, p: rake, k: vault);
            Links(blink, s: fork, p: rake, k: vault);
            Links(jab, s: thrust, p: rake, k: kick);
            Links(rake, s: prongs, p: step, k: push);
            Links(step, s: thrust, p: rake, k: vault);
            Links(lowJab, s: sweep, p: rake, k: lowKick);
            Links(pin, s: sweep, p: lowJab, k: lowKick);
            Links(kick, s: thrust, p: step, k: vault);
            Links(push, s: impale, p: step, k: vault);
            Links(lowKick, s: sweep, p: rake, k: kick);

            // Kage's own three kicks lead into this weapon's blows
            if (family.arts?.turningKick is { } spin)
            {
                turningKick = Own(spin);
                Links(turningKick, s: impale, p: step, k: push);
            }
            Links(vault, s: prongs, p: rake, k: turningKick ?? push);
        }

        static void Links(MoveDef m, MoveDef s, MoveDef p, MoveDef k)
        {
            m.chain[Btn.S] = s;
            m.chain[Btn.P] = p;
            m.chain[Btn.K] = k;
        }

        /// <summary>Carries him as the drawing's feet want it: where his hips are at the end of each frame from the first on, in centimetres ahead of where he began.</summary>
        static MoveDef Way(MoveDef m, params float[] cm)
        {
            m.motions.Clear();
            for (int i = 0; i < cm.Length; i++) m.Move(i + 1, i + 1, (cm[i] - (i > 0 ? cm[i - 1] : 0f)) * 0.6f);
            return m.Move(cm.Length + 1, cm.Length + 1, 0f);
        }

        /// <summary>One of Kage's own kicks as it is, to be given links of this weapon.</summary>
        static MoveDef Own(MoveDef from)
        {
            var m = new MoveDef(from.id, from.display, from.total) { cancelFrom = from.cancelFrom, profiledOnly = from.profiledOnly };
            m.keys.AddRange(from.keys);
            m.hits.AddRange(from.hits);
            m.motions.AddRange(from.motions);
            m.fx.AddRange(from.fx);
            return m;
        }

        /// <summary>He has just thrown the foe up: whatever way the stick is held, Weapon is the fork now.</summary>
        bool Threw(Fighter self) => self != null && self.IsAttacking && self.moveHit && (self.move == prongs || self.move == sweep || self.move == storm || self.move == blink);

        /// <summary>Picks a technique from button + direction (relative to facing) + context.</summary>
        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (self != null && self.TridentAway) return Without(b, fwd, dy, air, self);
            if (air) return b switch { Btn.P => airJab, Btn.K => airKick, Btn.S => plunge, _ => null };
            if (b == Btn.S && Threw(self)) return fork;
            var m = OnDeck(b, fwd, dy, self);
            // the same press again, out of the very blow it began, is that blow's own link
            return m != null && self != null && self.IsAttacking && self.move == m && m.chain.TryGetValue(b, out var next) ? next : m;
        }

        MoveDef OnDeck(Btn b, int fwd, int dy, Fighter self)
        {
            if (b != Btn.S && Taught(b, fwd, dy, false, self) is { } taught) return taught;     // Weapon is the trident's own, up and out of a dash too
            var foe = self != null ? self.opponent : null;
            float near = foe != null ? Mathf.Abs(foe.transform.position.x - self.transform.position.x) : 99f;
            bool dashing = self != null && self.IsForwardDash;
            switch (b)
            {
                case Btn.P:
                    if (dy < 0) return foe != null && foe.state == FState.Down && near < 1.9f ? pin : lowJab;
                    if (fwd > 0 || dashing) return near < 0.85f && foe.CanBeThrown ? throwGrab : step;
                    return jab;
                case Btn.K:
                    if (dy < 0) return lowKick;
                    if (fwd > 0) return push;
                    return fwd < 0 ? fork : kick;           // Back + Kick is the family's anti-air as well
                case Btn.S:
                    if (dy < 0) return sweep;
                    if (dy > 0) return fork;
                    if (fwd > 0 || dashing) return impale;
                    return fwd < 0 ? butt : check;
                case Btn.X:
                    return storm;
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
                    check, thrust, prongs, impale, butt, sweep, fork, claim, storm, harpoon, recall, blink, plunge, airJab, jab, rake, step, lowJab, pin, kick, push, vault, lowKick, airKick,
                    throwGrab, throwWhiff, roll, backflip, getUp, getUpFront,
                }) yield return m;
                if (_family.arts != null)
                    foreach (var m in _family.arts.All) yield return m == _family.arts.turningKick ? turningKick : m;
            }
        }
    }
}
