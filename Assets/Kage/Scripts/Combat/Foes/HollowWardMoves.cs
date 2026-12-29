using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Hollow Ward's moves: a staff master who guards a door that is long gone (docs/act2-sprite-moves/hollow_ward.md has every number).
    /// It holds a line. The point of the staff keeps Kage out at its length, whoever gets past it is thrown back out, and what he does twice is
    /// turned aside and answered. Every blow has a windup of its own, one that no other move shares, and a long stand after it.
    /// <list type="table">
    /// <item><term>P</term><description>Knock: a short thrust at the face, over a Kage who ducks. Chest to chest it is the Lifted Latch.</description></item>
    /// <item><term>P or S, chest to chest; K + down</term><description>Lifted Latch: the butt into his ribs, then the long end turned over onto his head.</description></item>
    /// <item><term>S</term><description>Drawn Bolt: the staff drawn back at the hip and shot through the hands. S after it sweeps.</description></item>
    /// <item><term>S + forward</term><description>Far Threshold: the same line from a crouch, a metre further. For a Kage who backs away.</description></item>
    /// <item><term>S or P + down</term><description>Door Sill: round at the ankles. It takes the legs.</description></item>
    /// <item><term>K</term><description>Swinging Hinge: down from the shoulder, a long hang with the staff carried on behind it, back at the ankles.</description></item>
    /// <item><term>K or P + forward</term><description>Crossbar: the shaft in both hands, shoved into his chest. It wears a guard down and makes room.</description></item>
    /// <item><term>S + up</term><description>Lintel: from the haunches up over its head, against a jump. It passes over a Kage who stays on the ground. For one who will be down before it is up, the same button plays the Drawn Bolt, or the latch chest to chest, and Stay Shut if either would come before he can guard.</description></item>
    /// <item><term>S + back</term><description>Stay Shut: the staff set across. A light blow into it is answered with Turned Away.</description></item>
    /// <item><term>K + back</term><description>Turned Away: the staff rolls under and comes round level. It answers a blow that came to nothing, turned aside or gone past.</description></item>
    /// <item><term>P + back</term><description>Falling Gate: raised to its full height, held, and dropped. An overhead, its heaviest blow and its longest stand.</description></item>
    /// <item><term>P + up</term><description>Turning Gate, its signature: the staff whirls into a wall that turns light blows aside, swings shut and is bolted.</description></item>
    /// </list>
    /// It has no throw and nothing in the air: it never lets go of the staff, and a door does not jump.
    /// </summary>
    public sealed class HollowWardMoves : FoeMoves
    {
        public readonly MoveDef knock, bolt, reach, sill, hinge, latch, crossbar, lintel, shut, refuse, gate, wheel;

        /// <summary>Chest to chest (<see cref="CloseString"/>): the shaft shoved into his chest and the sill under him; or the short end, the shaft, and the long end from above.</summary>
        public readonly MoveDef threshold, doorJamb;
        public const string Threshold = "ward.threshold", DoorJamb = "ward.doorJamb", ShoveId = "ward.crossbar";

        /// <summary>Metres: nearer than this the point is past him, and P and S play the Lifted Latch.</summary>
        public const float Inside = 0.95f;

        // The whole line, from the short end behind the leading hand to the point: whoever stands inside the point is against the shaft.
        static readonly HitPoint[] Staff = { HitPoint.Blade };
        static readonly HitPoint[] Butt = { HitPoint.Hilt };
        static readonly HitPoint[] Hands = { HitPoint.Hilt, HitPoint.Fist };

        // ---------------------------------------------------------------- the body
        static Pose Hold(Pose p, float x, float y, float blade) => p.HandF(x, y).Blade(blade).Grip();
        /// <summary>The spear family's stance, in which it stands between moves (Fighter.WeaponStance).</summary>
        static Pose Guard() => Hold(new Pose().Hip(0.02f, -0.12f, -4f).Chest(-10f).Head(8f).Feet(0.34f, -0.32f), 0.32f, 1.00f, 18f);
        /// <summary>Upright over the rear leg.</summary>
        static Pose Back() => new Pose().Hip(-0.08f, -0.13f, 5f).Chest(5f).Head(-4f).Feet(0.30f, -0.34f);
        /// <summary>At its full height.</summary>
        static Pose Tall() => new Pose().Hip(-0.03f, -0.05f, 5f).Chest(10f).Head(-7f).Feet(0.28f, -0.30f);
        /// <summary>Down on its haunches.</summary>
        static Pose Low() => new Pose().Hip(-0.08f, -0.34f, 0f).Chest(-16f).Head(11f).Feet(0.32f, -0.38f);
        /// <summary>Behind the point with its whole weight.</summary>
        static Pose Driven() => new Pose().Hip(0.18f, -0.22f, -13f).Chest(-25f).Head(13f).Feet(0.52f, -0.34f);
        /// <summary>Sunk over the leading leg, for a staff that goes low.</summary>
        static Pose Sunk() => new Pose().Hip(0.12f, -0.38f, -10f).Chest(-32f).Head(18f).Feet(0.48f, -0.34f);
        /// <summary>Square and heavy, both feet planted.</summary>
        static Pose Planted() => new Pose().Hip(-0.04f, -0.20f, 1f).Chest(-3f).Head(1f).Feet(0.34f, -0.36f);

        /// <summary>The builder it names (<see cref="CharacterDef.moveSet"/>).</summary>
        public static MoveSet Build(MoveSet family) => new HollowWardMoves(family);

        public HollowWardMoves(MoveSet family) : base(family)
        {
            // The first of two blows in a move holds Kage more briefly than the pause after it, so he can always raise the other guard in time.
            // ---------------------------------------------------------------- the point
            // Dead level and thin, so that it clears a Kage who ducks by 10 cm along its whole length and still meets the face of one who stands.
            knock = new MoveDef("ward.knock", "Knock", 44)
                .Key(7, Hold(Back(), -0.10f, 1.36f, 2f)).Key(13, Hold(Back(), -0.13f, 1.37f, 2f))
                .Key(16, Hold(Driven().Hip(0.12f, -0.13f, -9f).Chest(-17f).Head(8f), 0.62f, 1.435f, 0f), Ease.OutExpo)
                .Key(18, Hold(Driven().Hip(0.12f, -0.13f, -9f).Chest(-17f).Head(8f), 0.64f, 1.435f, 0f))
                .Key(23, Hold(Driven().Hip(0.12f, -0.13f, -9f).Chest(-17f).Head(8f), 0.63f, 1.435f, 0f))
                .Key(44, Guard(), Ease.InOutQuad)
                .Travel(12, 16, 0.16f).Travel(26, 38, -0.16f)
                .Hit(16, 19, Staff, 5, HitLevel.High, new Vector2(1.2f, 0f), stun: 16, hitstop: 4, shake: 0.07f, radius: 0.04f)
                .Vector(StrikeVector.Thrust)
                .Beats("Knock", 3, 14, 16).Fx(15, 20, FxKind.TrailBlade).Sword().Cancel(22);

            bolt = new MoveDef("ward.bolt", "Drawn Bolt", 50)
                .Key(8, Hold(Back().Hip(-0.12f, -0.20f, 8f), -0.10f, 0.96f, 2f)).Key(15, Hold(Back().Hip(-0.13f, -0.21f, 8f), -0.13f, 0.96f, 2f))
                .Key(18, Hold(Driven(), 0.74f, 1.04f, 0f), Ease.OutExpo)
                .Key(20, Hold(Driven(), 0.78f, 1.02f, 0f))
                .Key(27, Hold(Driven(), 0.77f, 1.00f, 0f))
                .Key(50, Guard(), Ease.InOutQuad)
                .Travel(13, 18, 0.28f).Travel(30, 44, -0.28f)
                .Hit(18, 22, Staff, 9, HitLevel.Mid, new Vector2(2.4f, 0.3f), stun: 20, hitstop: 6, shake: 0.14f, radius: 0.09f)
                .Vector(StrikeVector.Thrust)
                .Beats("Bolt", 4, 16, 18).Fx(17, 23, FxKind.TrailBlade).Fx(16, 16, FxKind.Dust).Sword().Cancel(26);

            reach = new MoveDef("ward.reach", "Far Threshold", 66)
                .Key(9, Hold(Low().Hip(-0.14f, -0.34f, 4f), -0.12f, 0.86f, -12f)).Key(22, Hold(Low().Hip(-0.16f, -0.36f, 4f), -0.15f, 0.86f, -12f))
                .Key(25, Hold(Driven().Hip(0.20f, -0.28f, -15f), 0.76f, 0.94f, 1f), Ease.OutExpo)
                .Key(27, Hold(Driven().Hip(0.20f, -0.28f, -15f), 0.80f, 0.93f, 1f))
                .Key(36, Hold(Driven().Hip(0.20f, -0.28f, -15f), 0.79f, 0.92f, 1f))
                .Key(66, Guard(), Ease.InOutQuad)
                .Travel(19, 25, 1.00f).Travel(42, 58, -0.36f)
                .Hit(25, 30, Staff, 11, HitLevel.Mid, new Vector2(3.4f, 0.6f), stun: 24, hitstop: 8, shake: 0.22f, heavy: true, radius: 0.10f, postureMul: 1.3f)
                .Vector(StrikeVector.Thrust)
                .Beats("Reach", 5, 21, 25).Fx(24, 31, FxKind.TrailBlade).Fx(20, 20, FxKind.Dust).Sword();

            // ---------------------------------------------------------------- the edge of the door
            sill = new MoveDef("ward.sill", "Door Sill", 60)
                .Key(9, Hold(Low(), 0.02f, 0.78f, 166f)).Key(16, Hold(Low(), 0.00f, 0.77f, 168f))
                .Key(19, Hold(Sunk(), 0.58f, 0.56f, -8f), Ease.OutExpo).Key(21, Hold(Sunk(), 0.58f, 0.55f, -10f))
                .Key(23, Hold(Sunk(), 0.48f, 0.52f, -12f), Ease.InCubic).Key(33, Hold(Sunk(), 0.46f, 0.52f, -12f))
                .Key(60, Guard(), Ease.InOutQuad)
                .Travel(12, 19, 0.26f).Travel(38, 52, -0.26f)
                .Hit(19, 23, Staff, 8, HitLevel.Low, new Vector2(1.2f, 2.4f), stun: 22, hitstop: 6, shake: 0.16f, knockdown: true, otg: true, radius: 0.10f)
                .Vector(StrikeVector.Low)
                .Beats("Sill", 4, 17, 19).Fx(17, 24, FxKind.TrailBlade).Fx(19, 19, FxKind.Dust).Sword();

            hinge = new MoveDef("ward.hinge", "Swinging Hinge", 78)
                .Key(8, Hold(Tall(), -0.24f, 1.46f, 174f)).Key(15, Hold(Tall(), -0.26f, 1.46f, 176f))
                .Key(18, Hold(Driven().Hip(0.10f, -0.11f, -7f).Chest(-14f).Head(8f), 0.38f, 1.48f, 48f), Ease.OutQuad)
                .Key(20, Hold(Driven().Hip(0.12f, -0.14f, -9f).Chest(-19f).Head(10f), 0.56f, 1.22f, 12f), Ease.Linear)
                .Key(22, Hold(Driven().Hip(0.12f, -0.17f, -11f).Chest(-23f).Head(12f), 0.52f, 0.98f, -8f), Ease.Linear)
                // the hang: the door stands open, the staff carried on round behind it
                .Key(31, Hold(Back().Hip(-0.06f, -0.22f, 4f), -0.24f, 0.94f, 186f), Ease.InOutQuad).Key(38, Hold(Low(), -0.18f, 0.80f, 174f), Ease.InOutQuad)
                .Key(41, Hold(Sunk(), 0.58f, 0.56f, -8f), Ease.OutExpo).Key(43, Hold(Sunk(), 0.58f, 0.55f, -10f))
                .Key(45, Hold(Sunk(), 0.48f, 0.52f, -12f), Ease.InCubic).Key(53, Hold(Sunk(), 0.46f, 0.52f, -12f))
                .Key(78, Guard(), Ease.InOutQuad)
                .Travel(12, 18, 0.18f).Travel(33, 41, 0.14f).Travel(56, 70, -0.32f)
                .Hit(18, 22, Staff, 5, HitLevel.Overhead, new Vector2(0.8f, 0f), stun: 12, hitstop: 5, shake: 0.10f, radius: 0.10f)
                .Vector(StrikeVector.HighOverhead)
                .Hit(41, 45, Staff, 6, HitLevel.Low, new Vector2(1.8f, 0.2f), stun: 22, hitstop: 6, shake: 0.14f, radius: 0.10f, postureMul: 1.2f)
                .Vector(StrikeVector.Low)
                .Beats("HingeOpen", 4, 16, 18).Beats("HingeShut", 27, 39, 41).Fx(16, 23, FxKind.TrailBlade).Fx(39, 46, FxKind.TrailBlade).Fx(41, 41, FxKind.Dust).Sword();

            // ---------------------------------------------------------------- inside the point
            latch = new MoveDef("ward.latch", "Lifted Latch", 70)
                .Key(7, Hold(Back().Hip(-0.10f, -0.20f, 7f).Chest(8f), -0.14f, 0.96f, 146f)).Key(14, Hold(Back().Hip(-0.10f, -0.20f, 7f).Chest(8f), -0.16f, 0.95f, 146f))
                .Key(17, Hold(Driven(), 0.76f, 1.00f, 162f)).Key(20, Hold(Driven(), 0.77f, 1.06f, 164f))
                .Key(29, Hold(Tall(), 0.08f, 1.52f, 142f), Ease.InOutQuad).Key(35, Hold(Tall(), 0.06f, 1.54f, 140f))
                .Key(38, Hold(Driven().Hip(0.08f, -0.12f, -6f).Chest(-10f).Head(6f), 0.32f, 1.50f, 58f), Ease.OutQuad).Key(42, Hold(Driven().Hip(0.16f, -0.26f, -13f).Chest(-28f), 0.50f, 0.94f, -4f), Ease.Linear)
                .Key(50, Hold(Driven().Hip(0.16f, -0.26f, -13f).Chest(-28f), 0.49f, 0.92f, -5f))
                .Key(70, Guard(), Ease.InOutQuad)
                .Travel(9, 16, 0.20f).Travel(52, 64, -0.20f)
                .Hit(16, 20, Butt, 3, HitLevel.Mid, new Vector2(0.5f, 0f), stun: 12, hitstop: 5, shake: 0.10f, radius: 0.15f)
                .Vector(StrikeVector.Upward)
                .Hit(38, 42, Staff, 6, HitLevel.Overhead, new Vector2(2.2f, 0.2f), stun: 22, hitstop: 7, shake: 0.18f, heavy: true, radius: 0.10f, postureMul: 1.2f)
                .Vector(StrikeVector.HighOverhead)
                .Beats("LatchLift", 3, 14, 16).Beats("LatchDrop", 24, 36, 38).Fx(15, 21, FxKind.TrailFist).Fx(36, 43, FxKind.TrailBlade).Sword();

            crossbar = new MoveDef("ward.crossbar", "Crossbar", 52)
                .Key(7, Hold(Planted().Hip(-0.10f, -0.16f, 6f).Chest(8f).Head(-5f), 0.08f, 1.10f, 96f)).Key(15, Hold(Planted().Hip(-0.12f, -0.17f, 7f).Chest(9f).Head(-5f), 0.05f, 1.11f, 98f))
                .Key(18, Hold(Driven(), 0.72f, 1.08f, 88f), Ease.OutExpo).Key(21, Hold(Driven(), 0.75f, 1.06f, 87f))
                .Key(29, Hold(Driven(), 0.68f, 1.04f, 86f))
                .Key(52, Guard(), Ease.InOutQuad)
                .Travel(10, 18, 0.32f).Travel(32, 46, -0.32f)
                .Hit(17, 21, Hands, 4, HitLevel.Mid, new Vector2(5.6f, 0.6f), stun: 20, hitstop: 7, shake: 0.18f, radius: 0.15f, postureMul: 2.2f)
                .Vector(StrikeVector.Thrust)
                .Beats("Crossbar", 4, 15, 17).Fx(16, 22, FxKind.TrailFist).Fx(17, 17, FxKind.Dust).Sword();

            // ---------------------------------------------------------------- over the door
            lintel = new MoveDef("ward.lintel", "Lintel", 56)
                .Key(7, Hold(Low(), 0.12f, 0.88f, 34f)).Key(13, Hold(Low().Hip(-0.08f, -0.37f, 0f), 0.10f, 0.86f, 34f))
                .Key(16, Hold(Tall().Hip(0.08f, -0.06f, -1f).Chest(1f).Feet(0.36f, -0.28f), 0.46f, 1.56f, 48f), Ease.OutExpo)
                .Key(21, Hold(Tall().Hip(0.08f, -0.03f, 1f).Chest(7f).Feet(0.36f, -0.28f), 0.36f, 1.76f, 70f))
                .Key(30, Hold(Tall().Hip(0.08f, -0.03f, 1f).Chest(8f).Feet(0.36f, -0.28f), 0.34f, 1.76f, 73f))
                .Key(56, Guard(), Ease.InOutQuad)
                .Travel(10, 16, 0.24f).Travel(34, 48, -0.24f)
                .Hit(16, 21, Staff, 8, HitLevel.Mid, new Vector2(1.2f, 6.0f), stun: 28, hitstop: 7, shake: 0.20f, launch: true, heavy: true, radius: 0.11f)
                .Vector(StrikeVector.Upward).Segment(0.35f, 1f)       // from well past the hands: it clears the head of a Kage who stands against it
                .Beats("Lintel", 3, 14, 16).Fx(14, 22, FxKind.TrailBlade).Fx(14, 14, FxKind.Dust).Sword();

            // ---------------------------------------------------------------- the door
            shut = new MoveDef("ward.shut", "Stay Shut", 52)
                .Key(7, Hold(Planted(), 0.36f, 1.08f, 62f)).Key(31, Hold(Planted().Hip(-0.05f, -0.22f, 1f), 0.36f, 1.06f, 62f))
                .Key(52, Guard(), Ease.InOutQuad)
                .Fx(3, 3, FxKind.Glint).Cue(3, HollowWardCues.ShutTell).Cue(8, HollowWardCues.ShutUp).Cue(31, HollowWardCues.ShutDown).Sword();

            refuse = new MoveDef("ward.refuse", "Turned Away", 58)
                .Key(6, Hold(Planted().Chest(4f), 0.24f, 1.12f, 128f)).Key(12, Hold(Back().Hip(-0.10f, -0.22f, 6f), -0.20f, 1.06f, 190f), Ease.InOutQuad).Key(16, Hold(Back().Hip(-0.10f, -0.22f, 6f), -0.22f, 1.06f, 192f))
                .Key(19, Hold(Driven().Hip(0.14f, -0.18f, -10f).Chest(-20f), 0.60f, 1.12f, 5f), Ease.OutExpo)
                .Key(21, Hold(Driven().Hip(0.14f, -0.18f, -10f).Chest(-20f), 0.60f, 1.10f, 3f))
                .Key(23, Hold(Driven().Hip(0.14f, -0.19f, -11f).Chest(-22f), 0.46f, 1.08f, -5f), Ease.InCubic).Key(32, Hold(Driven().Hip(0.14f, -0.19f, -11f).Chest(-22f), 0.44f, 1.07f, -6f))
                .Key(58, Guard(), Ease.InOutQuad)
                .Travel(13, 19, 0.24f).Travel(38, 52, -0.24f)
                .Hit(19, 23, Staff, 10, HitLevel.Mid, new Vector2(3.6f, 0.6f), stun: 24, hitstop: 8, shake: 0.22f, heavy: true, radius: 0.10f, postureMul: 1.3f)
                .Vector(StrikeVector.Mid)
                .Beats("Refuse", 3, 17, 19).Fx(17, 24, FxKind.TrailBlade).Fx(18, 18, FxKind.Dust).Sword();

            gate = new MoveDef("ward.gate", "Falling Gate", 88)
                .Key(12, Hold(Tall(), 0.06f, 1.78f, 100f)).Key(26, Hold(Tall().Hip(-0.05f, -0.03f, 6f).Chest(12f), 0.04f, 1.82f, 106f))
                .Key(29, Hold(Driven().Hip(0.10f, -0.14f, -8f).Chest(-16f).Head(9f), 0.42f, 1.44f, 46f), Ease.InCubic).Key(31, Hold(Sunk(), 0.56f, 0.64f, -8f), Ease.Linear)
                .Key(33, Hold(Sunk().Hip(0.12f, -0.42f, -11f).Chest(-34f), 0.52f, 0.52f, -14f)).Key(52, Hold(Sunk().Hip(0.12f, -0.42f, -11f).Chest(-34f), 0.51f, 0.52f, -14f))
                .Key(88, Guard(), Ease.InOutQuad)
                .Travel(21, 29, 0.36f).Travel(60, 78, -0.36f)
                .Armour(14, 28)
                .Hit(29, 33, Staff, 13, HitLevel.Overhead, new Vector2(2.2f, 1.6f), stun: 26, hitstop: 10, shake: 0.34f, knockdown: true, heavy: true, radius: 0.11f, postureMul: 1.6f)
                .Vector(StrikeVector.HighOverhead)
                .Beats("Gate", 6, 26, 29).Cue(31, HollowWardCues.GateDeck).Fx(27, 34, FxKind.TrailBlade).Fx(31, 31, FxKind.Dust).Sword();

            wheel = new MoveDef("ward.wheel", "Turning Gate", 108)
                // Two turns of the staff before it. The turning is the drawing's: here the shaft stands across the line of attack all the while.
                .Key(9, Hold(Planted(), 0.36f, 1.14f, 84f)).Key(20, Hold(Planted().Hip(-0.02f, -0.18f, 0f), 0.40f, 1.16f, 92f)).Key(31, Hold(Planted().Hip(0.00f, -0.18f, 0f), 0.40f, 1.16f, 92f))
                .Key(35, Hold(Back().Hip(-0.06f, -0.18f, 6f), -0.22f, 1.16f, 176f), Ease.InOutQuad)
                .Key(38, Hold(Driven().Hip(0.14f, -0.17f, -10f).Chest(-19f), 0.60f, 1.14f, 5f), Ease.OutExpo).Key(40, Hold(Driven().Hip(0.14f, -0.17f, -10f).Chest(-19f), 0.60f, 1.12f, 3f))
                .Key(42, Hold(Driven().Hip(0.14f, -0.18f, -11f).Chest(-21f), 0.44f, 1.10f, -5f), Ease.InCubic)
                .Key(52, Hold(Back().Hip(-0.12f, -0.18f, 8f), -0.10f, 1.18f, 4f), Ease.InOutQuad).Key(59, Hold(Back().Hip(-0.13f, -0.19f, 8f), -0.13f, 1.18f, 4f))
                .Key(62, Hold(Driven(), 0.72f, 1.22f, 3f), Ease.OutExpo).Key(64, Hold(Driven(), 0.76f, 1.20f, 3f))
                .Key(75, Hold(Driven(), 0.75f, 1.18f, 3f))
                .Key(108, Guard(), Ease.InOutQuad)
                .Travel(13, 30, 0.36f).Travel(34, 38, 0.10f).Travel(56, 62, 0.44f).Travel(80, 98, -0.50f)
                .Hit(38, 42, Staff, 6, HitLevel.Mid, new Vector2(0.9f, 0f), stun: 13, hitstop: 6, shake: 0.14f, radius: 0.10f)
                .Vector(StrikeVector.Mid)
                .Hit(62, 66, Staff, 9, HitLevel.Mid, new Vector2(3.8f, 1.4f), stun: 26, hitstop: 10, shake: 0.28f, knockdown: true, heavy: true, radius: 0.10f, postureMul: 1.4f)
                .Vector(StrikeVector.Thrust)
                .Cue(4, HollowWardCues.WheelTell).Cue(12, HollowWardCues.WheelUp).Cue(30, HollowWardCues.WheelDown)
                .Beats("WheelSwing", 32, 36, 38).Beats("WheelBolt", 47, 60, 62).Fx(4, 4, FxKind.Glint)
                .Fx(36, 43, FxKind.TrailBlade).Fx(61, 67, FxKind.TrailBlade).Fx(60, 60, FxKind.Dust).Sword();

            // What meets the set staff or the turning one is turned aside, if it is a light blow from in front. A heavy one goes through both.
            shut.counterFrom = 8; shut.counterTo = 31;
            wheel.counterFrom = 12; wheel.counterTo = 30;
            shut.counterFrontOnly = shut.counterLightOnly = wheel.counterFrontOnly = wheel.counterLightOnly = true;
            shut.counterAnswer = wheel.counterAnswer = refuse;

            knock.chain[Btn.S] = bolt;
            bolt.chain[Btn.S] = sill;

            threshold = CloseString.Make(Threshold, "Over the Threshold", 86, new(crossbar, 18, 3, .22f), new(sill, 42, 7, .14f));
            doorJamb = CloseString.Make(DoorJamb, "Door Jamb", 100, new(latch, 17, 3, .18f), new(crossbar, 38, 3, .16f), new(latch, 67, 7, .06f, window: 1));
        }

        public override MoveDef Ability(string abilityId) => abilityId == ShoveId ? crossbar : CloseString.Find(abilityId, threshold, doorJamb);

        /// <summary>Kage is on the ground and past the point.</summary>
        static bool PastThePoint(Fighter self)
        {
            var foe = self != null ? self.opponent : null;
            return foe != null && foe.Grounded && Mathf.Abs(foe.Pos.x - self.Pos.x) < Inside;
        }

        /// <summary>Metres: nearer to the floor than this the Lintel's line is over him. And the pull on a jump over its whole arc, metres a second squared.</summary>
        const float LintelHeight = 0.5f, JumpPull = 32f;

        /// <summary>Kage, in the air, will still be high enough for the Lintel when it goes live, at this foe's own speed. True for a Kage on the ground, whom nothing asks about.</summary>
        internal bool Catches(Fighter self)
        {
            var foe = self != null ? self.opponent : null;
            if (foe == null || foe.Grounded) return true;
            float slower = AIInputSource.Of(self)?.WindupScale(lintel) ?? 1f;
            float t = (lintel.hits[0].from + 1) * slower / (60f * Mathf.Max(0.1f, self.PlaybackRate));
            return foe.Pos.y + foe.LogicVelocity.y * t - 0.5f * JumpPull * t * t > LintelHeight;
        }

        /// <summary>Frames Kage has on his feet, able to guard, before a blow that waited for his landing goes live.</summary>
        const int LandingGrace = 6;

        /// <summary>
        /// <paramref name="blow"/>, begun now, goes live at this foe's own speed at least <see cref="LandingGrace"/> frames after Kage can guard. That is the frame he
        /// touches down (<see cref="Fighter.IsGuarding"/> holds in <see cref="FState.Land"/>); in the air nothing guards. His fall is stepped by the numbers of
        /// locomotion.json, and wherever it is in doubt the later landing counts.
        /// </summary>
        internal bool LeavesTimeToGuard(Fighter self, MoveDef blow)
        {
            var foe = self != null ? self.opponent : null;
            if (foe == null) return false;
            float slower = AIInputSource.Of(self)?.WindupScale(blow) ?? 1f;
            int live = Mathf.FloorToInt(blow.hits[0].from * slower / Mathf.Max(0.1f, self.PlaybackRate));
            if (foe.Grounded) return foe.state != FState.Attack && live >= LandingGrace;
            bool striking = foe.state == FState.Attack && foe.move != null;
            // a dive plays on along the floor, and a blow that hangs in the air comes down when it likes
            if (foe.state != FState.Air && !(striking && foe.move.endsOnLanding && foe.move.gravityOffFrom < 0)) return false;
            var t = Tuning.Get<LocomotionTuning>();
            float dt = Time.fixedDeltaTime, pull = -Physics2D.gravity.y, y = foe.Pos.y, v = foe.LogicVelocity.y;
            int feet = 1;                   // he lands on the tick after the step that brings him down
            while (y >= t.groundHeight)
            {
                if (feet > live - LandingGrace) return false;
                float g = striking ? Mathf.Min(t.gravity, t.fallGravity) : Mathf.Abs(v) < t.apexSpeed ? t.apexGravity : v < 0f ? t.fallGravity : t.riseGravity;
                v = Mathf.Max(v - g * pull * dt, -t.maxFall);
                y += v * dt;
                feet++;
            }
            return feet <= live - LandingGrace;
        }

        /// <summary>He is nearer than the point, on the ground or above it.</summary>
        static bool Beside(Fighter self) => Mathf.Abs(self.opponent.Pos.x - self.Pos.x) < Inside;

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (air) return null;
            switch (b)
            {
                case Btn.P:
                    if (dy > 0) return wheel;
                    if (dy < 0) return sill;
                    if (fwd != 0) return fwd > 0 ? crossbar : gate;
                    return PastThePoint(self) ? latch : knock;
                case Btn.K:
                    if (dy < 0) return latch;
                    return fwd > 0 ? crossbar : fwd < 0 ? refuse : hinge;
                case Btn.S:
                    if (dy > 0)
                    {
                        if (Catches(self)) return lintel;
                        var waits = Beside(self) ? latch : bolt;
                        return LeavesTimeToGuard(self, waits) ? waits : shut;       // too soon for him to guard: it only sets the staff
                    }
                    if (dy < 0) return sill;
                    if (fwd != 0) return fwd > 0 ? reach : shut;
                    return PastThePoint(self) ? latch : bolt;
                default: return null;
            }
        }

        public override IEnumerable<MoveDef> Own => new[] { knock, bolt, reach, sill, hinge, latch, crossbar, lintel, shut, refuse, gate, wheel };

        // One line at a time. A second move follows only to answer what the first one met, and the long ones come round seldom: three others may be waiting.
        internal override AttackPattern[] Book(AiTuning t) => new[]
        {
            new AttackPattern("knock", Knock, new PatternStep(Btn.P), AttackPatterns.Link(Btn.S, PatternResult.Hit)),
            // a bolt that is guarded high is followed by the sill under it
            new AttackPattern("bolt", Bolt, new PatternStep(Btn.S), AttackPatterns.Link(Btn.S, PatternResult.Block)),
            new AttackPattern("hinge", Hinge, new PatternStep(Btn.K)),
            new AttackPattern("sill", Sill, new PatternStep(Btn.S, vertical: -1)),
            new AttackPattern("reach", Reach, new PatternStep(Btn.S, 1)),
            new AttackPattern("gate", Gate, new PatternStep(Btn.P, -1)),
            new AttackPattern("wheel", Wheel, new PatternStep(Btn.P, vertical: 1)),
            new AttackPattern("shut", Shut, new PatternStep(Btn.S, -1)),
            // past the point: the short end, or out with him
            new AttackPattern("latch", Latch, new PatternStep(Btn.K, vertical: -1)),
            new AttackPattern("crossbar", Crossbar, new PatternStep(Btn.K, 1)),
            // a held guard
            new AttackPattern("pry", Pry, new PatternStep(Btn.K, 1, gate: PatternGate.Guarding)),
            new AttackPattern("under", Under, new PatternStep(Btn.S, vertical: -1, gate: PatternGate.Guarding)),
            // answers
            // the lintel, or what the set has for one who will be down by then (Select)
            new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
            new AttackPattern("punish", t.opening, new PatternStep(Btn.S, gate: PatternGate.Recovering)),
            new AttackPattern("punish refuse", OpeningTurn, new PatternStep(Btn.K, -1, gate: PatternGate.Recovering)),
            new AttackPattern("punish far", OpeningFar, new PatternStep(Btn.S, 1, gate: PatternGate.Recovering)),
            new AttackPattern("wake", Wake, new PatternStep(Btn.P, gate: PatternGate.Down)),
        };

        // weight, furthest distance in metres, cooldown in frames, lowest AI level
        static readonly AiTuning.PatternBand Knock = new(3f, 2.1f, 50) { near = Inside }, Bolt = new(3f, 2.3f, 70) { near = Inside }, Hinge = new(3f, 1.85f, 95) { near = 0.8f },
            Sill = new(1.2f, 1.8f, 140) { near = 0.8f }, Reach = new(1.5f, 3f, 130) { near = 1.6f }, Gate = new(1.4f, 1.9f, 200) { near = 0.8f }, Wheel = new(1.6f, 2.3f, 300, 0.1f) { near = 1.1f },
            Shut = new(0.4f, 2f, 240),      // seldom: while it stands there nobody else of its side may strike
            Latch = new(6f, 1f, 80), Crossbar = new(4f, 1.05f, 120), Pry = new(4f, 1.1f, 100), Under = new(2f, 1.8f, 130) { near = 0.8f },
            OpeningTurn = new(0.6f, 1.9f, 60) { near = 0.8f }, OpeningFar = new(1f, 3.1f, 60) { near = 2.1f }, Wake = new(1f, 1.6f, 240);
    }

    /// <summary>
    /// The names of the Ward's effects. Every blow plays three: a tell as its windup begins, a release as the staff comes away, a contact on the first
    /// live frame. They play whether or not the blow meets anything. Vfx.HollowWard registers what each of them draws.
    /// </summary>
    public static class HollowWardCues
    {
        const string Prefix = "VFX_Kage_Ward";
        public const string ShutTell = "VFX_Kage_WardShutTell", ShutUp = "VFX_Kage_WardShutUp", ShutDown = "VFX_Kage_WardShutDown";
        public const string WheelTell = "VFX_Kage_WardWheelTell", WheelUp = "VFX_Kage_WardWheelUp", WheelDown = "VFX_Kage_WardWheelDown";
        /// <summary>The Falling Gate meets the deck, two frames after its contact.</summary>
        public const string GateDeck = "VFX_Kage_WardGateDeck";

        /// <summary>The blows with three beats each. A move with two blows has a name for each.</summary>
        public static readonly string[] Blows =
        {
            "Knock", "Bolt", "Reach", "Sill", "HingeOpen", "HingeShut", "LatchLift", "LatchDrop", "Crossbar", "Lintel", "Refuse", "Gate", "WheelSwing", "WheelBolt",
        };

        public static string Tell(string blow) => Prefix + blow + "Tell";
        public static string Release(string blow) => Prefix + blow + "Release";
        public static string Contact(string blow) => Prefix + blow + "Contact";

        internal static MoveDef Beats(this MoveDef m, string blow, int tell, int release, int contact) =>
            m.Cue(tell, Tell(blow)).Cue(release, Release(blow)).Cue(contact, Contact(blow));
    }
}
