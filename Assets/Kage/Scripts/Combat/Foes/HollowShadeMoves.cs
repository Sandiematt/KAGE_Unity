using System.Collections.Generic;
using UnityEngine;
using static Kage.PoseLib;

namespace Kage
{
    /// <summary>
    /// The Hollow Shade's moves (SAN-188), shared by the tutorial Hollow: Kage's cuts, thrust and block as an echo remembers them, timed and
    /// measured from its drawings (docs/foe-move-sets.md). Its rhythm is the unsettling part: it stands frozen before a cut that then comes at
    /// once, and hangs its blade behind it before a second blow. Both waits are long, still pictures with a glint before the blow lands.
    /// <list type="table">
    /// <item><term>P</term><description>Grave Touch: the sword is gone and an open hand reaches out. The quick opener.</description></item>
    /// <item><term>S</term><description>Still Draw: the blade held back, no movement, then the cut. The tutorial Hollow practises this one.</description></item>
    /// <item><term>P + back</term><description>Held Breath: the blade raised behind its head and held there, then brought down. An overhead, its heaviest blow.</description></item>
    /// <item><term>S + down</term><description>Echo Cut: a low reap, the blade drawn back and hung there, then a level cut.</description></item>
    /// <item><term>K + forward, or P + forward</term><description>Hollow Thrust (P + forward throws a Kage who can be thrown).</description></item>
    /// <item><term>S + forward</term><description>Slip Step: passes through Kage behind a level cut. The lunge.</description></item>
    /// <item><term>K</term><description>Cold Boot: shoves a guard back.</description></item>
    /// <item><term>K + down, or P + down</term><description>Grave Reap: a low cut that takes the legs, and reaches a Kage on the floor.</description></item>
    /// <item><term>S + up</term><description>Moon Backhand: a rising cut against a jump.</description></item>
    /// <item><term>S + back</term><description>Still Guard: a light blow it catches is answered with the Hollow Thrust.</description></item>
    /// <item><term>P, K or S in the air</term><description>Falling Shadow.</description></item>
    /// </list>
    /// The body moves and the throw are the family's. It has no projectile: the katana's Crimson Crescent is Kage's.
    /// </summary>
    public class HollowShadeMoves : FoeMoves
    {
        public readonly MoveDef palm, draw, moon, breath, echo, thrust, slip, kick, reap, guard, air;

        /// <summary>Chest to chest (<see cref="CloseString"/>): a cold hand on his face, the boot, and the reap at his ankles; or the boot, and the blade held up over him for as long as a breath.</summary>
        public readonly MoveDef coldHands, breathOnHim;
        public const string ColdHands = "shade.coldHands", BreathOnHim = "shade.breathOnHim", ShoveId = "shade.kick";

        static readonly HitPoint[] Blade = { HitPoint.Blade };
        static readonly HitPoint[] Palm = { HitPoint.Fist };
        static readonly HitPoint[] Boot = { HitPoint.FootN };

        static Pose P() => new Pose();

        /// <summary>The builder both Hollows name (<see cref="CharacterDef.moveSet"/>), so a fight builds their set once.</summary>
        public static MoveSet Build(MoveSet family) => new HollowShadeMoves(family);

        public HollowShadeMoves(MoveSet family) : base(family)
        {
            palm = new MoveDef("shade.palm", "Grave Touch", 27)
                .Key(8, P().Hip(-0.02f, -0.10f, -2f).Chest(-6f).Head(4f).Feet(0.26f, -0.26f).HandN(-0.04f, 1.10f).HandF(0.02f, 0.96f).Blade(-170f))
                .Key(12, P().Hip(-0.02f, -0.10f, -2f).Chest(-6f).Head(4f).Feet(0.26f, -0.26f).HandN(-0.08f, 1.10f).HandF(0.02f, 0.96f).Blade(-170f))
                .Key(15, P().Hip(0.08f, -0.10f, -7f).Chest(-22f).Head(12f).Feet(0.34f, -0.24f).HandN(0.58f, 1.10f).HandF(0.10f, 0.90f).Blade(-168f), Ease.OutExpo)
                .Key(19, P().Hip(0.08f, -0.10f, -7f).Chest(-22f).Head(12f).Feet(0.34f, -0.24f).HandN(0.57f, 1.10f).HandF(0.10f, 0.90f).Blade(-168f))
                .Key(27, Stance(), Ease.InOutQuad)
                .Hit(15, 18, Palm, 4, HitLevel.High, new Vector2(1.0f, 0f), stun: 14, hitstop: 4, shake: 0.06f)
                .Fx(14, 19, FxKind.TrailFist).Cancel(18);

            draw = new MoveDef("shade.draw", "Still Draw", 33)
                .Key(5, Waki(P().Hip(-0.04f, -0.14f, -2f).Chest(6f).Head(2f).Feet(0.22f, -0.27f)).HandF(-0.26f, 1.02f).Blade(-172f).EdgeUp(), Ease.OutQuad)
                .Key(13, Waki(P().Hip(-0.04f, -0.14f, -2f).Chest(6f).Head(2f).Feet(0.22f, -0.27f)).HandF(-0.26f, 1.02f).Blade(-172f).EdgeUp())
                .Key(15, P().Hip(0.03f, -0.13f, -7f).Chest(-8f).Head(6f).Feet(0.30f, -0.26f).Grip().HandF(0.24f, 0.86f).Blade(-60f).EdgeUp(), Ease.InQuad)
                .Key(17, P().Hip(0.08f, -0.11f, -10f).Chest(-16f).Head(10f).Feet(0.34f, -0.24f).Grip().HandF(0.62f, 1.00f).Blade(9f).EdgeUp(), Ease.OutExpo)
                .Key(21, P().Hip(0.08f, -0.12f, -9f).Chest(-18f).Head(11f).Feet(0.34f, -0.22f).Grip().HandF(0.48f, 0.96f).Blade(-14f), Ease.OutQuad)
                .Key(25, P().Hip(0.06f, -0.12f, -8f).Chest(-14f).Head(8f).Feet(0.30f, -0.22f).Grip().HandF(0.42f, 0.96f).Blade(-12f))
                .Key(33, Stance(), Ease.InOutQuad)
                .Travel(12, 15, .12f)
                .Hit(15, 19, Blade, 9, HitLevel.Mid, new Vector2(1.8f, 0.3f), stun: 18, hitstop: 6, shake: 0.12f, radius: 0.07f)
                .Fx(8, 8, FxKind.Glint).Fx(13, 21, FxKind.TrailBlade).Sword().Cancel(19);

            moon = new MoveDef("shade.moon", "Moon Backhand", 39)
                .Key(6, P().Hip(-0.02f, -0.24f, -4f).Chest(-22f).Head(14f).Feet(0.28f, -0.24f).Grip().HandF(-0.30f, 1.04f).Blade(-160f).EdgeUp(), Ease.OutQuad)
                .Key(12, P().Hip(-0.02f, -0.26f, -4f).Chest(-24f).Head(15f).Feet(0.28f, -0.24f).Grip().HandF(-0.32f, 1.02f).Blade(-162f).EdgeUp())
                .Key(15, P().Hip(0.10f, -0.10f, 0f).Chest(-6f).Head(2f).FootN(0.36f, 0.13f).FootF(-0.15f, 0.15f, -20f).Grip().HandF(0.58f, 1.22f).Blade(28f).EdgeUp(), Ease.OutQuad)
                .Key(17, P().Hip(0.10f, -0.07f, 1f).Chest(2f).Head(-2f).FootN(0.35f, 0.13f).FootF(-0.16f, 0.15f, -20f).Grip().HandF(0.56f, 1.30f).Blade(40f).EdgeUp())
                .Key(20, P().Hip(0.10f, -0.04f, 2f).Chest(10f).Head(-6f).FootN(0.34f, 0.13f).FootF(-0.17f, 0.15f, -20f).Grip().HandF(0.30f, 1.56f).Blade(84f).EdgeUp(), Ease.OutQuad)
                .Key(27, P().Hip(0.10f, -0.04f, 2f).Chest(10f).Head(-6f).FootN(0.34f, 0.13f).FootF(-0.17f, 0.15f, -20f).Grip().HandF(0.28f, 1.57f).Blade(88f).EdgeUp())
                .Key(39, Stance(), Ease.InOutQuad)
                .Travel(10, 15, .38f).Travel(29, 36, -.30f)
                .Hit(15, 20, Blade, 8, HitLevel.Mid, new Vector2(0.4f, 7.2f), stun: 30, hitstop: 7, shake: 0.2f, launch: true, heavy: true, radius: 0.09f)
                .Vector(StrikeVector.Upward)
                .Fx(14, 21, FxKind.TrailBlade).Sword().Cancel(21);

            breath = new MoveDef("shade.breath", "Held Breath", 58)
                .Key(6, P().Hip(-0.02f, -0.12f, -2f).Chest(-4f).Head(3f).Feet(0.22f, -0.28f).Grip().HandF(0.14f, 0.96f).Blade(12f), Ease.InOutQuad)
                .Key(14, P().Hip(-0.04f, -0.10f, 2f).Chest(8f).Head(-5f).Feet(0.24f, -0.28f).Grip().HandF(-0.36f, 1.42f).Blade(148f), Ease.InOutQuad)
                .Key(20, P().Hip(-0.06f, -0.08f, 6f).Chest(12f).Head(-8f).Feet(0.24f, -0.30f).Grip().HandF(-0.38f, 1.58f).Blade(170f), Ease.OutQuad)
                .Key(31, P().Hip(-0.06f, -0.08f, 6f).Chest(12f).Head(-8f).Feet(0.24f, -0.30f).Grip().HandF(-0.38f, 1.58f).Blade(170f))
                .Key(34, P().Hip(0.08f, -0.14f, -10f).Chest(-24f).Head(12f).Feet(0.38f, -0.24f).Grip().HandF(0.64f, 1.22f).Blade(14f), Ease.InCubic)
                .Key(39, P().Hip(0.08f, -0.14f, -9f).Chest(-22f).Head(11f).Feet(0.38f, -0.24f).Grip().HandF(0.62f, 1.20f).Blade(14f))
                .Key(44, P().Hip(0.06f, -0.14f, -7f).Chest(-18f).Head(10f).Feet(0.34f, -0.25f).Grip().HandF(0.36f, 0.82f).Blade(26f), Ease.InOutQuad)
                .Key(58, Stance(), Ease.InOutQuad)
                .Travel(31, 34, .16f)
                .Hit(34, 38, Blade, 12, HitLevel.Overhead, new Vector2(1.8f, 0.2f), stun: 28, hitstop: 10, shake: 0.36f, heavy: true, radius: 0.09f, postureMul: 1.45f)
                .Vector(StrikeVector.HighOverhead)
                .Fx(26, 26, FxKind.Glint).Fx(32, 39, FxKind.TrailBlade).Fx(34, 34, FxKind.Dust).Sword();

            echo = new MoveDef("shade.echo", "Echo Cut", 63)
                .Key(6, P().Hip(-0.03f, -0.32f, 0f).Chest(-24f).Head(15f).FootN(0.25f, 0.13f).FootF(-0.28f, 0.15f, -22f).Grip().HandF(-0.06f, 1.02f).Blade(-154f).EdgeUp(), Ease.OutQuad)
                .Key(11, P().Hip(-0.03f, -0.36f, 0f).Chest(-26f).Head(16f).FootN(0.26f, 0.13f).FootF(-0.28f, 0.15f, -28f).Grip().HandF(-0.08f, 1.00f).Blade(-156f).EdgeUp())
                .Key(15, P().Hip(0.06f, -0.42f, -6f).Chest(-36f).Head(20f).FootN(0.32f, 0.13f).FootF(-0.28f, 0.15f, -30f).Grip().HandF(0.56f, 0.58f).Blade(-13f).EdgeUp(), Ease.OutExpo)
                .Key(19, P().Hip(0.06f, -0.42f, -6f).Chest(-36f).Head(20f).FootN(0.32f, 0.13f).FootF(-0.27f, 0.15f, -30f).Grip().HandF(0.56f, 0.58f).Blade(-8f).EdgeUp())
                // the hang: the blade stays drawn back behind it until the second blow
                .Key(26, P().Hip(-0.05f, -0.14f, 6f).Chest(12f).Head(-6f).Feet(0.26f, -0.30f).Grip().HandF(-0.44f, 1.14f).Blade(150f), Ease.InOutQuad)
                .Key(36, P().Hip(-0.05f, -0.14f, 6f).Chest(12f).Head(-6f).Feet(0.26f, -0.30f).Grip().HandF(-0.46f, 1.15f).Blade(152f))
                .Key(39, P().Hip(0.10f, -0.14f, -10f).Chest(-26f).Head(13f).Feet(0.40f, -0.24f).Grip().HandF(0.64f, 0.98f).Blade(13f), Ease.InCubic)
                .Key(43, P().Hip(0.10f, -0.14f, -10f).Chest(-26f).Head(13f).Feet(0.40f, -0.24f).Grip().HandF(0.56f, 0.99f).Blade(6f))
                .Key(51, P().Hip(0.05f, -0.12f, -8f).Chest(-16f).Head(9f).Feet(0.32f, -0.25f).Grip().HandF(0.36f, 0.98f).Blade(24f), Ease.InOutQuad)
                .Key(63, Stance(), Ease.InOutQuad)
                .Hit(15, 19, Blade, 6, HitLevel.Low, new Vector2(0.6f, 0f), stun: 22, hitstop: 5, shake: 0.1f, radius: 0.08f)
                .Vector(StrikeVector.Low)
                .Hit(39, 43, Blade, 9, HitLevel.Mid, new Vector2(2.2f, 0.4f), stun: 24, hitstop: 8, shake: 0.22f, heavy: true, radius: 0.09f, postureMul: 1.25f)
                .Vector(StrikeVector.Mid)
                .Fx(12, 20, FxKind.TrailBlade).Fx(31, 31, FxKind.Glint).Fx(37, 44, FxKind.TrailBlade).Fx(15, 15, FxKind.Dust).Sword();

            thrust = new MoveDef("shade.thrust", "Hollow Thrust", 34)
                .Key(5, P().Hip(-0.05f, -0.16f, -3f).Chest(-8f).Head(7f).Feet(0.28f, -0.30f).Grip().HandF(-0.28f, 0.76f).Blade(9f), Ease.OutQuad)
                .Key(12, P().Hip(-0.06f, -0.16f, -3f).Chest(-8f).Head(7f).Feet(0.28f, -0.30f).Grip().HandF(-0.30f, 0.76f).Blade(9f))
                .Key(15, P().Hip(0.10f, -0.16f, -7f).Chest(-14f).Head(9f).Feet(0.42f, -0.28f).Grip().HandF(0.62f, 0.88f).Blade(0f), Ease.OutExpo)
                .Key(20, P().Hip(0.10f, -0.16f, -7f).Chest(-14f).Head(9f).Feet(0.42f, -0.28f).Grip().HandF(0.56f, 0.82f).Blade(-4f))
                .Key(24, P().Hip(0.06f, -0.15f, -6f).Chest(-12f).Head(8f).Feet(0.36f, -0.28f).Grip().HandF(0.36f, 0.80f).Blade(-2f))
                .Key(34, Stance(), Ease.InOutQuad)
                .Travel(11, 15, .42f).Travel(24, 32, -.35f)
                .Hit(15, 19, Blade, 8, HitLevel.Mid, new Vector2(1.8f, 0.2f), stun: 18, hitstop: 6, shake: 0.12f, radius: 0.07f)
                .Vector(StrikeVector.Thrust)
                .Fx(14, 19, FxKind.TrailBlade).Sword().Cancel(18);

            slip = new MoveDef("shade.slip", "Slip Step", 41)
                .Key(5, Waki(P().Hip(-0.02f, -0.24f, -6f).Chest(-22f).Head(14f).Feet(0.26f, -0.27f)).HandF(-0.04f, 0.68f).Blade(175f).EdgeUp(), Ease.OutQuad)
                .Key(12, P().Hip(0.02f, -0.24f, -10f).Chest(-28f).Head(17f).Feet(0.32f, -0.28f).Grip().HandF(-0.08f, 0.68f).Blade(176f).EdgeUp())
                .Key(15, P().Hip(0.12f, -0.22f, -18f).Chest(-38f).Head(22f).Feet(0.40f, -0.30f).Grip().HandF(0.54f, 0.76f).Blade(7f).EdgeUp(), Ease.OutExpo)
                .Key(21, P().Hip(0.10f, -0.22f, -16f).Chest(-34f).Head(20f).Feet(0.38f, -0.26f).Grip().HandF(0.42f, 0.68f).Blade(20f).EdgeUp())
                .Key(29, P().Hip(0.04f, -0.14f, -8f).Chest(-16f).Head(9f).Feet(0.30f, -0.25f).Grip().HandF(0.34f, 0.94f).Blade(30f), Ease.InOutQuad)
                .Key(41, Stance(), Ease.InOutQuad)
                .Travel(11, 15, .80f).Travel(16, 25, .65f)
                .Hit(15, 21, Blade, 10, HitLevel.Mid, new Vector2(0.6f, 0.6f), stun: 26, hitstop: 8, shake: 0.25f, heavy: true, radius: 0.09f)
                .Invuln(11, 21).NoPush(10, 27)
                .Fx(11, 21, FxKind.AfterImage).Fx(13, 21, FxKind.TrailBlade).Fx(17, 17, FxKind.SlashLine).Fx(11, 11, FxKind.Dust).Sword();

            kick = new MoveDef("shade.kick", "Cold Boot", 32)
                .Key(8, P().Hip(0f, -0.06f, 8f).Chest(8f).LegN(100f, -120f, 15f).FootF(-0.20f, 0.13f).HandF(-0.30f, 0.86f).Blade(-164f).HandN(0.15f, 1.20f))
                .Key(15, P().Hip(0.29f, 0.02f, 16f).Chest(16f).Head(-8f).LegN(96f, -2f, 14f).FootF(-0.06f, 0.13f).HandF(-0.30f, 0.86f).Blade(-164f).HandN(0.08f, 1.22f), Ease.OutExpo)
                .Key(20, P().Hip(0.29f, 0.02f, 16f).Chest(16f).Head(-8f).LegN(96f, -3f, 14f).FootF(-0.06f, 0.13f).HandF(-0.30f, 0.86f).Blade(-164f).HandN(0.08f, 1.22f))
                .Key(32, Stance(), Ease.InOutQuad)
                .Travel(11, 15, .14f).Travel(22, 30, -.14f)
                .Hit(15, 19, Boot, 6, HitLevel.Mid, new Vector2(4.0f, 0.6f), stun: 20, hitstop: 6, shake: 0.15f, radius: 0.11f)
                .Vector(StrikeVector.Thrust)
                .Fx(14, 19, FxKind.TrailFootN).Cancel(18);

            reap = new MoveDef("shade.reap", "Grave Reap", 35)
                .Key(5, P().Hip(-0.03f, -0.36f, 0f).Chest(-24f).Head(15f).FootN(0.24f, 0.13f).FootF(-0.28f, 0.15f, -26f).Grip().HandF(-0.06f, 1.14f).Blade(-150f).EdgeUp(), Ease.OutQuad)
                .Key(12, P().Hip(-0.03f, -0.40f, 0f).Chest(-26f).Head(16f).FootN(0.24f, 0.13f).FootF(-0.28f, 0.15f, -30f).Grip().HandF(-0.08f, 1.14f).Blade(-152f).EdgeUp())
                .Key(15, P().Hip(0.06f, -0.42f, -6f).Chest(-38f).Head(20f).FootN(0.32f, 0.13f).FootF(-0.28f, 0.15f, -30f).Grip().HandF(0.56f, 0.58f).Blade(-13f).EdgeUp(), Ease.OutExpo)
                .Key(21, P().Hip(0.06f, -0.42f, -6f).Chest(-38f).Head(20f).FootN(0.32f, 0.13f).FootF(-0.26f, 0.15f, -30f).Grip().HandF(0.56f, 0.56f).Blade(-19f).EdgeUp())
                .Key(26, P().Hip(0.04f, -0.36f, -4f).Chest(-30f).Head(16f).FootN(0.30f, 0.13f).FootF(-0.26f, 0.15f, -25f).Grip().HandF(0.32f, 0.62f).Blade(-14f), Ease.InOutQuad)
                .Key(35, Stance(), Ease.InOutQuad)
                .Hit(15, 19, Blade, 9, HitLevel.Low, new Vector2(0.5f, 3.0f), stun: 20, hitstop: 6, shake: 0.15f, knockdown: true, otg: true, radius: 0.08f)
                .Vector(StrikeVector.Low)
                .Fx(13, 20, FxKind.TrailBlade).Fx(15, 15, FxKind.Dust).Sword();

            guard = new MoveDef("shade.guard", "Still Guard", 38)
                .Key(6, P().Hip(-0.04f, -0.16f, -2f).Chest(0f).Head(0f).Feet(0.28f, -0.30f).Grip().HandF(0.28f, 0.94f).Blade(66f))
                .Key(30, P().Hip(-0.04f, -0.17f, -2f).Chest(0f).Head(0f).Feet(0.28f, -0.30f).Grip().HandF(0.28f, 0.93f).Blade(66f))
                .Key(38, Stance(), Ease.InOutQuad)
                .Fx(4, 4, FxKind.Glint).Sword();

            air = new MoveDef("shade.air", "Falling Shadow", 40)
                .Key(6, P().Hip(0f, 0f, 0f).Chest(18f).Head(-10f).LegN(70f, -100f).LegF(40f, -90f).Grip().HandF(-0.36f, 1.52f).Blade(168f), Ease.OutQuad)
                .Key(11, P().Hip(0f, 0f, 2f).Chest(19f).Head(-10f).LegN(72f, -102f).LegF(42f, -92f).Grip().HandF(-0.37f, 1.52f).Blade(170f))
                .Key(14, P().Hip(0.04f, 0f, -10f).Chest(-28f).Head(14f).LegN(60f, -70f).LegF(30f, -60f).Grip().HandF(0.60f, 0.88f).Blade(-16f), Ease.InCubic)
                .Key(18, P().Hip(0.04f, 0f, -8f).Chest(-31f).Head(15f).LegN(50f, -50f).LegF(22f, -50f).Grip().HandF(0.52f, 0.72f).Blade(-35f), Ease.OutQuad)
                .Key(40, P().Hip(0.03f, 0f, -6f).Chest(-28f).Head(14f).LegN(40f, -40f).LegF(18f, -42f).Grip().HandF(0.52f, 0.74f).Blade(-32f), Ease.InOutQuad)
                .Hit(14, 20, Blade, 9, HitLevel.Overhead, new Vector2(1.6f, -2.0f), stun: 22, hitstop: 7, shake: 0.2f, knockdown: true, radius: 0.08f)
                .Vector(StrikeVector.HighOverhead)
                .Fx(12, 21, FxKind.TrailBlade).Sword().Air();

            guard.counterFrom = 6;
            guard.counterTo = 28;
            guard.counterFrontOnly = guard.counterLightOnly = true;
            guard.counterAnswer = thrust;

            palm.chain[Btn.K] = kick;
            palm.chain[Btn.S] = draw;
            draw.chain[Btn.S] = moon;
            draw.chain[Btn.P] = echo;
            moon.chain[Btn.P] = breath;
            kick.chain[Btn.S] = draw;
            thrust.chain[Btn.S] = moon;

            coldHands = CloseString.Make(ColdHands, "Cold Hands", 84, new(palm, 16, 3, .28f), new(kick, 34, 3, .10f), new(reap, 57, 6, .06f));
            breathOnHim = CloseString.Make(BreathOnHim, "Breath on Him", 78, new(kick, 16, 3, .14f), new(breath, 48, 8, .14f));
        }

        public override MoveDef Ability(string abilityId) => abilityId == ShoveId ? kick : CloseString.Find(abilityId, coldHands, breathOnHim);

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (air) return b is Btn.P or Btn.K or Btn.S ? this.air : null;
            var foe = self.opponent;
            switch (b)
            {
                case Btn.P:
                    if (dy < 0) return reap;
                    if (fwd > 0) return foe != null && Mathf.Abs(foe.transform.position.x - self.transform.position.x) < 0.85f && foe.CanBeThrown ? throwGrab : thrust;
                    return fwd < 0 ? breath : palm;
                case Btn.K:
                    if (dy < 0) return reap;
                    return fwd > 0 ? thrust : kick;
                case Btn.S:
                    if (dy > 0) return moon;
                    if (dy < 0) return echo;
                    return fwd > 0 ? slip : fwd < 0 ? guard : draw;
                default: return null;
            }
        }

        public override IEnumerable<MoveDef> Own => new[] { palm, draw, moon, breath, echo, thrust, slip, kick, reap, guard, air, throwGrab };

        internal override AttackPattern[] Book(AiTuning t) => new[]
        {
            new AttackPattern("touch", Touch, new PatternStep(Btn.P), AttackPatterns.Link(Btn.S, PatternResult.Hit)),
            // a guarded touch is followed by the boot; cornered, by the draw
            new AttackPattern("pressure", t.pressure, new PatternStep(Btn.P), AttackPatterns.Link(Btn.K, PatternResult.Block), AttackPatterns.Link(Btn.S, gate: PatternGate.Cornered)),
            new AttackPattern("trap", t.trap, new PatternStep(Btn.P), AttackPatterns.Link(Btn.S, PatternResult.Block, wait: t.trapWait), AttackPatterns.Link(Btn.S, PatternResult.Hit)),
            // the two waits: the draw and then the held breath, and the echo on its own
            new AttackPattern("high", t.high, new PatternStep(Btn.S), new PatternStep(Btn.P, -1)),
            new AttackPattern("low", t.low, new PatternStep(Btn.S), new PatternStep(Btn.S, vertical: -1, wait: t.resetWait)),
            new AttackPattern("echo", Echo, new PatternStep(Btn.S, vertical: -1)),
            new AttackPattern("breath", Breath, new PatternStep(Btn.P, -1)),
            new AttackPattern("thrust", Thrust, new PatternStep(Btn.K, 1)),
            new AttackPattern("reap", Reap, new PatternStep(Btn.K, vertical: -1)),
            new AttackPattern("throw", t.grab, new PatternStep(Btn.P, gate: PatternGate.Guarding), new PatternStep(Btn.P, 1, wait: t.throwWait, after: PatternResult.Block)),
            // close on a held guard it may simply take hold
            new AttackPattern("seize", Seize, new PatternStep(Btn.P, 1, gate: PatternGate.Guarding)),
            new AttackPattern("guard", Guard, new PatternStep(Btn.S, -1)),
            // answers to what Kage is doing
            new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
            new AttackPattern("punish", t.opening, new PatternStep(Btn.S, gate: PatternGate.Recovering), AttackPatterns.Link(Btn.S, PatternResult.Hit)),
            // neither wake blow floors a rising Kage again
            new AttackPattern("wake", t.wake, new PatternStep(Btn.K, gate: PatternGate.Down)),
            new AttackPattern("wake echo", t.wake, new PatternStep(Btn.S, vertical: -1, gate: PatternGate.Down)),
        };

        // weight, furthest distance in metres, cooldown in frames, lowest AI level
        static readonly AiTuning.PatternBand Touch = new(2.5f, 1.05f, 30), Seize = new(3f, .82f, 100, 0.15f), Echo = new(1f, 1.35f, 130), Breath = new(1f, 1.45f, 140), Thrust = new(1.5f, 1.5f, 70),
            Reap = new(1f, 1.35f, 120), Guard = new(0.7f, 1.35f, 220, 0.15f);
    }
}
