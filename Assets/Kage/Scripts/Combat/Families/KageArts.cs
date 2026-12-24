using System.Collections.Generic;
using UnityEngine;
using static Kage.PoseLib;

namespace Kage
{
    /// <summary>
    /// Kage's own techniques (2026-12-24, docs/combat-flow.md "Kage's own techniques"): what he does with a weapon family that no foe of the family
    /// does. They are taught to his own copy of the family's set (<see cref="MoveSets.Kage"/>), so the set a foe fights with has none of these moves
    /// and none of these links. Every one is timed, posed and stepped from its drawing (Tools/kage_combat/moves_unarmed.py and moves_sword.py).
    /// <list type="bullet">
    /// <item><b>Every weapon</b>: the two heels of the Compass (Up + Kick, Kick) and the Turning Side Kick (Dash + Kick), which sends the foe flying
    /// and leads into the weapon's own way of going after it.</item>
    /// <item><b>Katana and bare hands</b>: Four Gates (Dash + Punch), the Crescent Hook and the Bear Claw at the end of the strings, and the Rising
    /// Knee, up after a launched foe.</item>
    /// <item><b>Katana</b>: Swallow Run (Dash + Weapon), Leaping Wheel (Up + Weapon), Crossing Cuts, Deep Lunge, Storm Wheel and Falling Star.</item>
    /// </list>
    /// No link leads back into the move it came from, and the strongest blow of each string is on another button than its first.
    /// </summary>
    public sealed class KageArts
    {
        public MoveDef compassHeel, returningHeel, turningKick;
        public MoveDef quadFist, hookPunch, bearClaw, risingKnee;
        public MoveDef swallowRun, leapingWheel, crossCut, deepLunge, stormWheel, fallingStar;

        static readonly HitPoint[] Fist = { HitPoint.Fist };
        static readonly HitPoint[] FistF = { HitPoint.FistF };
        static readonly HitPoint[] FootN = { HitPoint.FootN, HitPoint.ShinN };
        static readonly HitPoint[] FootF = { HitPoint.FootF, HitPoint.ShinF };
        static readonly HitPoint[] Knee = { HitPoint.KneeN };
        static readonly HitPoint[] Blade = { HitPoint.Blade };

        static Pose P() => new Pose();

        /// <summary>Teaches <paramref name="set"/>, a family's set built for Kage alone, what he adds to it.</summary>
        internal static void Teach(MoveSet set)
        {
            switch (set)
            {
                case KatanaMoves k: { var a = set.arts = new KageArts(); a.Kicks(); a.Fists(); a.Cuts(); a.Link(k); break; }
                case SpearMoves s: After(set, s.kick, s.lunge); break;
                case CleaverMoves c: After(set, c.kick, c.charge); break;
                case TachiMoves t: After(set, t.kick, t.thrust); break;
                case TwinMoves w: After(set, w.kick2, w.dashThrough); break;
                case ChainMoves h: After(set, h.kick2, h.lash); break;
                // the fists have the katana's by reference (FistsMoves.Select, All)
            }
        }

        /// <summary>The three kicks: the last of them ends the family's own kick string (Kick), and leads into the weapon's own blow that goes after the foe it sends flying (Weapon).</summary>
        static void After(MoveSet set, MoveDef lastKick, MoveDef chase)
        {
            var a = set.arts = new KageArts();
            a.Kicks();
            To(lastKick, Btn.K, a.turningKick);
            To(a.turningKick, Btn.S, chase);
        }

        /// <summary>His technique for a press, or null where the family's own stands. Up is Up alone: with a direction the press is the family's.</summary>
        internal MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (air || self == null || self.OldRules) return null;       // a match against the legacy AI replays as it always did
            if (dy == 0 && fwd >= 0 && self.IsForwardDash)
            {
                if (b == Btn.K) return turningKick;
                if (b == Btn.S) return swallowRun;
                if (b == Btn.P && !(fwd > 0 && Throwable(self))) return quadFist;       // close and forward it is still the throw
            }
            if (dy > 0 && fwd == 0)
            {
                if (b == Btn.K) return compassHeel;
                if (b == Btn.S) return leapingWheel;
                if (b == Btn.P) return risingKnee;
            }
            return null;
        }

        static bool Throwable(Fighter self)
        {
            var opp = self.opponent;
            return opp != null && Mathf.Abs(opp.transform.position.x - self.transform.position.x) < 0.85f && opp.CanBeThrown;
        }

        /// <summary>What a link into a cut becomes with no blade: the blow of the hands that does its work. Null: nothing does.</summary>
        internal MoveDef BareHanded(MoveDef m) =>
            m == null ? null : m == crossCut ? quadFist : m == deepLunge || m == stormWheel ? bearClaw : m == fallingStar ? risingKnee : null;

        /// <summary>The techniques that need no blade.</summary>
        internal IEnumerable<MoveDef> Bare
        {
            get
            {
                foreach (var m in new[] { compassHeel, returningHeel, turningKick, quadFist, hookPunch, bearClaw, risingKnee })
                    if (m != null) yield return m;
            }
        }

        public IEnumerable<MoveDef> All
        {
            get
            {
                foreach (var m in Bare) yield return m;
                foreach (var m in new[] { swallowRun, leapingWheel, crossCut, deepLunge, stormWheel, fallingStar })
                    if (m != null) yield return m;
            }
        }

        // ===================== THE LINKS =====================
        /// <summary>A link of his. It is marked, so a match against the legacy AI leaves it out (<see cref="Fighter.OldRules"/>).</summary>
        static void To(MoveDef from, Btn b, MoveDef next)
        {
            from.chain[b] = next;
            (from.taught ??= new HashSet<Btn>()).Add(b);
        }

        void Link(KatanaMoves k)
        {
            // the kicks end in the hands, and the hands in a kick or the blade
            To(k.kick1, Btn.P, hookPunch);                               // K, P
            To(k.kick2, Btn.P, hookPunch);                               // K, K, P
            To(hookPunch, Btn.P, bearClaw);                              // ... P
            To(hookPunch, Btn.S, deepLunge);                             // ... S
            To(quadFist, Btn.P, bearClaw);                               // Dash + P, P
            To(quadFist, Btn.K, turningKick);                            // Dash + P, K
            To(quadFist, Btn.S, crossCut);                               // Dash + P, S
            To(compassHeel, Btn.P, hookPunch);                           // Up + K, P
            To(compassHeel, Btn.S, deepLunge);                           // Up + K, S

            // up after a launched foe, and down on a floored one
            To(k.uppercut.Cancel(16), Btn.K, risingKnee);                // P, P, P, K
            To(k.risingMoon, Btn.K, risingKnee);                         // S, S, K
            To(k.axeKick.Cancel(24), Btn.P, k.groundPound);              // K, K, K, P: the fist into the foe the heel put down

            // the blade
            To(k.lunge, Btn.S, crossCut);                                // Forward + P, S
            To(k.crouchPunch, Btn.S, crossCut);                          // Down + P, S
            To(crossCut, Btn.S, deepLunge);
            To(crossCut, Btn.P, stormWheel);
            To(crossCut, Btn.K, turningKick);
            To(k.iai, Btn.K, turningKick);                               // S, K
            To(k.crownWheel, Btn.P, stormWheel);                         // S, P, P
            To(swallowRun, Btn.S, leapingWheel);                         // Dash + S, S
            To(swallowRun, Btn.K, compassHeel);                          // Dash + S, K
            To(turningKick, Btn.S, fallingStar);                         // Dash + K, S
        }

        // ===================== THE KICKS (every weapon) =====================
        void Kicks()
        {
            // Compass Heel (meia lua de compasso): a hand to the deck, and the near heel comes round over his back at head height. His head and
            // chest are down at the knee all through the turn, so a high blow passes over him.
            compassHeel = new MoveDef("kage.compassHeel", "Compass Heel", 42)
                .Key(5, P().Hip(0.02f, -0.24f, -8f).Chest(-40f).Head(24f).Feet(0.34f, -0.34f).HandN(0.16f, 0.62f).HandF(-0.18f, 0.84f).Blade(-160f))
                .Key(11, P().Hip(0.06f, -0.2f, 6f).Chest(-64f).Head(30f).FootF(0.1f, 0.13f).FootN(-0.3f, 0.3f, -40f).HandN(0.1f, 0.3f).HandF(-0.16f, 0.8f).Blade(-160f), Ease.InOutQuad)
                .Key(16, P().Hip(0.28f, -0.02f, 44f).Chest(44f).Head(-24f).FootF(0.02f, 0.13f).FootN(0.96f, 1.26f, 30f).HandN(-0.42f, 0.62f).HandF(-0.28f, 0.8f).Blade(-165f), Ease.InQuad)
                .Key(20, P().Hip(0.28f, 0.02f, 44f).Chest(46f).Head(-24f).FootF(0.02f, 0.13f).FootN(0.86f, 1.46f, 40f).HandN(-0.42f, 0.6f).HandF(-0.28f, 0.8f).Blade(-165f), Ease.Linear)
                .Key(27, P().Hip(0f, -0.3f, -6f).Chest(-46f).Head(30f).FootF(0.24f, 0.13f).FootN(-0.36f, 0.2f, -30f).HandN(0.44f, 0.6f).HandF(0.1f, 0.6f).Blade(-60f), Ease.InOutQuad)
                .Key(42, Stance(), Ease.InOutQuad)
                .Travel(3, 13, 0.3f)
                .Hit(16, 20, FootN, 9, HitLevel.High, new Vector2(1.4f, 0.4f), stun: 26, hitstop: 7, shake: 0.18f, radius: 0.11f, postureMul: 1.15f)
                .Fx(12, 21, FxKind.TrailFootN).Fx(12, 12, FxKind.Dust).Cancel(25).ProfiledOnly();

            // Returning Heel: out of the low end of the first, back the other way round on the hand, and the far heel takes the foe off its feet
            returningHeel = new MoveDef("kage.returningHeel", "Returning Heel", 46)
                .Key(5, P().Hip(0f, -0.28f, -8f).Chest(-44f).Head(26f).FootF(-0.34f, 0.13f).FootN(0.28f, 0.13f).HandN(0.4f, 0.8f).HandF(-0.1f, 0.7f).Blade(-150f))
                .Key(10, P().Hip(0.04f, -0.14f, 8f).Chest(-66f).Head(30f).FootN(0.14f, 0.13f).FootF(-0.26f, 0.32f, -40f).HandN(-0.12f, 0.3f).HandF(-0.2f, 0.62f).Blade(-160f), Ease.InOutQuad)
                .Key(15, P().Hip(0.3f, 0f, 40f).Chest(42f).Head(-22f).FootN(0.06f, 0.13f).FootF(0.98f, 1.02f, 20f).HandN(-0.36f, 0.5f).HandF(-0.3f, 0.7f).Blade(-165f), Ease.InQuad)
                .Key(19, P().Hip(0.3f, 0.06f, 44f).Chest(44f).Head(-22f).FootN(0.06f, 0.13f).FootF(0.92f, 1.44f, 36f).HandN(-0.36f, 0.48f).HandF(-0.3f, 0.7f).Blade(-165f), Ease.Linear)
                .Key(27, P().Hip(0f, -0.26f, -10f).Chest(-50f).Head(30f).FootN(0.22f, 0.13f).FootF(-0.4f, 0.26f, -30f).HandN(0.06f, 0.46f).HandF(0.1f, 0.6f).Blade(-60f), Ease.InOutQuad)
                .Key(46, Stance(), Ease.InOutQuad)
                .Travel(2, 12, 0.35f)
                .Hit(15, 19, FootF, 11, HitLevel.High, new Vector2(3.4f, 2.4f), stun: 28, hitstop: 9, shake: 0.28f, knockdown: true, heavy: true, radius: 0.11f, postureMul: 1.3f)
                .Fx(11, 20, FxKind.TrailFootF).Fx(11, 11, FxKind.Dust).ProfiledOnly();

            // Turning Side Kick (chapa giratoria): out of the dash right round on the far foot, and the near one driven out level through the foe. It
            // is thrown back across the stage: into a wall, or as far as the weapon's own chase goes (S).
            turningKick = new MoveDef("kage.turningKick", "Turning Side Kick", 41)
                .Key(4, P().Hip(0.02f, -0.18f, -8f).Chest(-26f).Head(16f).Feet(0.34f, -0.34f).HandN(0.2f, 1.0f).HandF(-0.1f, 0.92f).Blade(-150f))
                .Key(9, P().Hip(0.04f, -0.06f, 12f).Chest(8f).Head(-4f).FootF(0.02f, 0.13f).LegN(100f, -125f, 20f).HandN(0.26f, 1.2f).HandF(0f, 1.0f).Blade(-150f), Ease.InOutQuad)
                .Key(12, P().Hip(0.2f, 0.02f, 40f).Chest(26f).Head(-16f).FootF(0f, 0.13f).FootN(0.82f, 1.08f, 30f).HandN(0.02f, 1.12f).HandF(-0.2f, 0.92f).Blade(-160f), Ease.OutExpo)
                .Key(16, P().Hip(0.22f, 0.02f, 42f).Chest(28f).Head(-18f).FootF(0f, 0.13f).FootN(0.88f, 1.3f, 34f).HandN(0f, 1.1f).HandF(-0.2f, 0.92f).Blade(-160f), Ease.Linear)
                .Key(24, P().Hip(0.02f, -0.08f, 10f).Chest(-6f).Head(4f).FootF(0.02f, 0.13f).LegN(70f, -110f).HandN(0.16f, 1.1f).HandF(0.06f, 0.92f).Blade(-100f), Ease.InOutQuad)
                .Key(41, Stance(), Ease.InOutQuad)
                .Move(1, 9, 3.6f).Move(10, 12, 1.6f)
                .Hit(12, 16, FootN, 10, HitLevel.Mid, new Vector2(7.2f, 3.4f), stun: 28, hitstop: 9, shake: 0.32f, knockdown: true, heavy: true, radius: 0.12f, postureMul: 1.25f)
                .Fx(9, 17, FxKind.TrailFootN).Fx(2, 2, FxKind.Dust).Fx(12, 12, FxKind.Shockwave).Cancel(24).ProfiledOnly();

            To(compassHeel, Btn.K, returningHeel);                          // Up + K, K
        }

        // ===================== THE HANDS (katana and bare hands) =====================
        void Fists()
        {
            // Four Gates: four straight fists out of the dash, far, near, far, near, each on the beat of the last. The fourth has the hips in it.
            var out1 = P().Hip(0.1f, -0.14f, -8f).Chest(-26f).Head(14f).Feet(0.36f, -0.34f).HandN(0.22f, 1.14f, 10f).HandF(0.56f, 1.06f).Blade(176f);
            var out2 = P().Hip(0.08f, -0.12f, -6f).Chest(-24f).Head(12f).Feet(0.36f, -0.34f).HandN(0.54f, 1.14f).HandF(0.2f, 1.0f).Blade(-60f);
            var in1 = P().Hip(0.05f, -0.13f, -6f).Chest(-12f).Head(8f).Feet(0.36f, -0.34f).HandN(0.24f, 1.18f, 10f).HandF(0.2f, 1.02f).Blade(-60f);
            quadFist = new MoveDef("kage.quadFist", "Four Gates", 62)
                .Key(3, in1.Clone())
                .Key(6, out1.Clone(), Ease.OutExpo).Key(10, out1.Clone(), Ease.Linear).Key(12, in1.Clone())
                .Key(15, out2.Clone(), Ease.OutExpo).Key(19, out2.Clone(), Ease.Linear).Key(21, in1.Clone())
                .Key(24, out1.Clone(), Ease.OutExpo).Key(28, out1.Clone(), Ease.Linear).Key(31, in1.Clone())
                .Key(34, P().Hip(0.14f, -0.15f, -10f).Chest(-32f).Head(16f).Feet(0.4f, -0.34f).HandN(0.58f, 1.12f).HandF(0.12f, 1.0f).Blade(-60f), Ease.OutExpo)
                .Key(39, P().Hip(0.14f, -0.15f, -10f).Chest(-32f).Head(16f).Feet(0.4f, -0.34f).HandN(0.57f, 1.11f).HandF(0.12f, 1.0f).Blade(-60f), Ease.Linear)
                .Key(62, Stance(), Ease.InOutQuad)
                .Travel(1, 6, 0.5f).Travel(11, 15, 0.1f).Travel(20, 24, 0.1f).Travel(29, 34, 0.2f)
                .Hit(6, 10, FistF, 3, HitLevel.High, new Vector2(0.5f, 0f), stun: 18, hitstop: 3, shake: 0.05f, radius: 0.1f)
                .Hit(15, 19, Fist, 3, HitLevel.High, new Vector2(0.5f, 0f), stun: 18, hitstop: 3, shake: 0.05f, radius: 0.1f)
                .Hit(24, 28, FistF, 3, HitLevel.High, new Vector2(0.5f, 0f), stun: 20, hitstop: 3, shake: 0.06f, radius: 0.1f)
                .Hit(34, 39, Fist, 7, HitLevel.Mid, new Vector2(2.6f, 0.3f), stun: 24, hitstop: 8, shake: 0.2f, heavy: true, radius: 0.12f, postureMul: 1.3f)
                .Fx(5, 11, FxKind.TrailFist).Fx(14, 20, FxKind.TrailFist).Fx(23, 29, FxKind.TrailFist).Fx(33, 40, FxKind.TrailFist).Fx(2, 2, FxKind.Dust)
                .Cancel(41).ProfiledOnly();

            // Crescent Hook: off the back foot, the near fist round from the hip into the side of the head
            hookPunch = new MoveDef("kage.hookPunch", "Crescent Hook", 33)
                .Key(5, P().Hip(-0.02f, -0.2f, 6f).Chest(10f).Head(-2f).Feet(0.32f, -0.32f).HandN(-0.3f, 0.86f, 30f).HandF(0.24f, 1.18f, 10f).Blade(-60f))
                .Key(9, P().Hip(0.12f, -0.1f, -8f).Chest(-26f).Head(12f).FootN(0.34f, 0.13f).FootF(-0.34f, 0.18f, -28f).HandN(0.6f, 1.12f, 10f).HandF(0.16f, 1.08f, 10f).Blade(-60f), Ease.OutExpo)
                .Key(13, P().Hip(0.12f, -0.1f, -8f).Chest(-28f).Head(12f).FootN(0.34f, 0.13f).FootF(-0.34f, 0.18f, -28f).HandN(0.6f, 1.1f, 10f).HandF(0.16f, 1.08f, 10f).Blade(-60f), Ease.Linear)
                .Key(20, P().Hip(0.06f, -0.12f, -6f).Chest(-16f).Head(8f).Feet(0.32f, -0.3f).HandN(0.44f, 1.2f, 10f).HandF(0.2f, 1.04f, 10f).Blade(-40f))
                .Key(33, Stance(), Ease.InOutQuad)
                .Travel(2, 9, 0.5f)
                .Hit(9, 13, Fist, 8, HitLevel.High, new Vector2(1.2f, 0.2f), stun: 26, hitstop: 7, shake: 0.18f, radius: 0.12f, postureMul: 1.2f)
                .Fx(7, 14, FxKind.TrailFist).Cancel(15).ProfiledOnly();

            // Bear Claw: a long step in under the arm, which comes over the top with all of him behind it and ends at the knee
            bearClaw = new MoveDef("kage.bearClaw", "Bear Claw", 50)
                .Key(6, P().Hip(-0.06f, -0.28f, 6f).Chest(8f).Head(-2f).Feet(0.3f, -0.36f).HandN(-0.42f, 0.96f, 40f).HandF(0.42f, 1.14f).Blade(-60f))
                .Key(13, P().Hip(0.02f, -0.04f, 6f).Chest(12f).Head(-8f).Feet(0.3f, -0.36f).HandN(0f, 1.78f, 60f).HandF(0.2f, 1.1f).Blade(-120f), Ease.InOutQuad)
                .Key(16, P().Hip(0.14f, -0.24f, -12f).Chest(-34f).Head(16f).Feet(0.46f, -0.5f).HandN(0.62f, 0.78f, -30f).HandF(-0.36f, 1.16f).Blade(-170f), Ease.InCubic)
                .Key(21, P().Hip(0.12f, -0.32f, -14f).Chest(-40f).Head(18f).Feet(0.46f, -0.5f).HandN(0.46f, 0.56f, -40f).HandF(-0.36f, 1.2f).Blade(-170f), Ease.OutQuad)
                .Key(30, P().Hip(0.06f, -0.34f, -10f).Chest(-34f).Head(16f).Feet(0.44f, -0.46f).HandN(0.2f, 0.6f, -30f).HandF(-0.3f, 1.12f).Blade(-160f))
                .Key(50, Stance(), Ease.InOutQuad)
                .Travel(5, 15, 0.8f)
                .Hit(16, 21, Fist, 13, HitLevel.Overhead, new Vector2(1.6f, -2.4f), stun: 30, hitstop: 11, shake: 0.4f, knockdown: true, heavy: true, radius: 0.15f, postureMul: 1.45f)
                .Fx(13, 22, FxKind.TrailFist).Fx(16, 16, FxKind.Dust).ProfiledOnly();

            // Rising Knee: off both feet with the knee up through the foe, and down again with the fist into the deck. It meets a foe in the air, and
            // its feet clear a low blow.
            risingKnee = new MoveDef("kage.risingKnee", "Rising Knee", 60)
                .Key(4, P().Hip(0f, -0.34f, -6f).Chest(-26f).Head(16f).Feet(0.22f, -0.22f).HandN(0.3f, 0.76f).HandF(0.16f, 0.72f).Blade(-120f))
                .Key(8, P().Hip(0.16f, 0f, 10f).Chest(6f).Head(-4f).LegN(112f, -112f, 10f).LegF(-6f, -60f, -30f).HandN(0.06f, 1.24f).HandF(-0.1f, 1.0f).Blade(-150f), Ease.OutQuad)
                .Key(13, P().Hip(0.18f, 0.02f, 12f).Chest(8f).Head(-6f).LegN(120f, -116f, 10f).LegF(-10f, -64f, -30f).HandN(0f, 1.26f).HandF(-0.12f, 1.0f).Blade(-150f), Ease.Linear)
                .Key(22, P().Hip(0.02f, 0f, 4f).Chest(6f).Head(-2f).LegN(80f, -110f).LegF(40f, -100f).HandN(0.1f, 1.76f, 60f).HandF(0.2f, 1.1f).Blade(-140f), Ease.InOutQuad)
                .Key(31, P().Hip(0.06f, -0.5f, -4f).Chest(-62f).Head(22f).FootN(0.24f, 0.13f).FootF(-0.24f, 0.16f, -25f).HandN(0.44f, 0.24f, -40f).HandF(0.02f, 0.62f).Blade(-120f), Ease.InCubic)
                .Key(37, P().Hip(0.06f, -0.6f, 0f).Chest(-70f).Head(20f).FootN(0.26f, 0.13f).FootF(-0.24f, 0.16f, -25f).HandN(0.44f, 0.13f, -40f).HandF(0f, 0.6f).Blade(-120f), Ease.OutQuad)
                .Key(44, P().Hip(0.05f, -0.58f, 0f).Chest(-66f).Head(20f).FootN(0.26f, 0.13f).FootF(-0.24f, 0.16f, -25f).HandN(0.42f, 0.16f, -40f).HandF(0f, 0.6f).Blade(-110f))
                .Key(60, Stance(), Ease.InOutQuad)
                .Move(5, 5, 2.6f, 6.2f, true)
                .Hit(8, 13, Knee, 6, HitLevel.Mid, new Vector2(1.0f, 3.2f), stun: 32, hitstop: 7, shake: 0.2f, heavy: true, radius: 0.17f)
                .Hit(31, 37, Fist, 8, HitLevel.Mid, new Vector2(1.2f, 3.0f), stun: 28, hitstop: 9, shake: 0.32f, knockdown: true, otg: true, heavy: true, radius: 0.28f, postureMul: 1.2f)
                .Fx(6, 14, FxKind.TrailFootN).Fx(5, 5, FxKind.Dust).Fx(28, 34, FxKind.TrailFist).Fx(32, 32, FxKind.Dust).Fx(32, 32, FxKind.Shockwave).ProfiledOnly();
        }

        /// <summary>Falling Star's leap comes down on the foe he is after, lying where the kick left it or still on its way: 18 frames from here to the cut.</summary>
        static void LeapAfter(Fighter self)
        {
            const float Flight = 18f / 60f, Reach = 1.05f, Farthest = 7.4f;
            var foe = self.opponent;
            if (foe == null) return;
            float away = (foe.Pos.x + foe.rb.linearVelocity.x * Flight * 0.5f - self.Pos.x) * self.facing;
            if (away < 0f) return;
            self.rb.linearVelocity = new Vector2(Mathf.Clamp((away - Reach) / Flight, 0.6f, Farthest) * self.facing, self.rb.linearVelocity.y);
        }

        // ===================== THE BLADE (katana) =====================
        void Cuts()
        {
            // Swallow Run: the blade comes up out of the dash in the first stride, is carried over the shoulder through the second, and falls
            // through the foe from the far side
            swallowRun = new MoveDef("kage.swallowRun", "Swallow Run", 51)
                .Key(3, Waki(P().Hip(0f, -0.2f, -8f).Chest(-18f).Head(12f).Feet(0.24f, -0.34f)).HandF(0.3f, 0.76f).Blade(-120f).EdgeUp(), Ease.OutQuad)
                .Key(6, P().Hip(0.08f, -0.2f, -8f).Chest(-20f).Head(12f).Feet(0.42f, -0.36f).Grip().HandF(0.5f, 0.88f).Blade(-6f).EdgeUp(), Ease.OutQuad)
                .Key(10, P().Hip(0.08f, -0.2f, -6f).Chest(-14f).Head(10f).Feet(0.42f, -0.38f).Grip().HandF(0.34f, 0.98f).Blade(38f).EdgeUp(), Ease.Linear)
                .Key(16, P().Hip(0f, -0.22f, 0f).Chest(4f).Head(-2f).Feet(0.06f, -0.12f).Grip().HandF(-0.3f, 1.2f).Blade(134f), Ease.InOutQuad)
                .Key(20, P().Hip(0f, -0.3f, -2f).Chest(0f).Head(2f).Feet(0.44f, -0.36f).Grip().HandF(-0.04f, 1.2f).Blade(132f), Ease.InOutQuad)
                .Key(23, P().Hip(0.12f, -0.38f, -10f).Chest(-28f).Head(16f).Feet(0.56f, -0.52f).HandF(0.6f, 0.52f).Blade(4f).HandN(-0.24f, 0.8f), Ease.InQuad)
                .Key(28, P().Hip(0.14f, -0.42f, -12f).Chest(-34f).Head(18f).Feet(0.56f, -0.54f).HandF(0.62f, 0.44f).Blade(-28f).HandN(-0.26f, 0.8f), Ease.OutQuad)
                .Key(38, P().Hip(0.04f, -0.34f, -8f).Chest(-26f).Head(14f).Feet(0.4f, -0.4f).HandF(0.1f, 0.62f).Blade(-30f).HandN(0.2f, 0.8f), Ease.InOutQuad)
                .Key(51, Stance(), Ease.InOutQuad)
                .Travel(1, 6, 0.42f).Travel(9, 23, 1.2f).Travel(26, 36, 0.4f)
                .Hit(6, 10, Blade, 5, HitLevel.Mid, new Vector2(1.2f, 0.4f), stun: 26, hitstop: 4, shake: 0.1f, radius: 0.08f)
                .Hit(23, 28, Blade, 10, HitLevel.Mid, new Vector2(2.4f, 0.3f), stun: 26, hitstop: 8, shake: 0.24f, heavy: true, radius: 0.09f, postureMul: 1.25f)
                .Fx(4, 12, FxKind.TrailBlade).Fx(20, 29, FxKind.TrailBlade).Fx(1, 1, FxKind.Dust).Fx(12, 12, FxKind.Dust).Sword().Cancel(33).ProfiledOnly();

            // Leaping Wheel: off the far foot with the blade carried once right round him, and down onto one knee with it. He is off the deck from
            // the spring to the cut, over a low blow, and stays down on the knee if it misses.
            leapingWheel = new MoveDef("kage.leapingWheel", "Leaping Wheel", 56)
                .Key(5, P().Hip(0f, -0.22f, -6f).Chest(-20f).Head(12f).Feet(0.2f, -0.3f).HandF(0.02f, 0.62f).Blade(-60f).HandN(0.2f, 1.1f).EdgeUp())
                .Key(9, P().Hip(0.04f, -0.06f, -2f).Chest(-6f).Head(6f).FootF(0.02f, 0.13f).LegN(70f, -100f).HandF(-0.44f, 1.02f).Blade(-150f).HandN(0.4f, 1.16f).EdgeUp(), Ease.InOutQuad)
                .Key(15, P().Hip(0f, 0f, 0f).Chest(8f).Head(-6f).LegN(80f, -80f).LegF(-20f, -40f).HandF(-0.24f, 1.6f).Blade(-228f).HandN(0f, 1.1f), Ease.InOutQuad)
                .Key(20, P().Hip(0f, 0f, 2f).Chest(12f).Head(-8f).LegN(70f, -80f).LegF(10f, -60f).HandF(0f, 1.62f).Blade(-250f).HandN(-0.3f, 1.06f), Ease.InOutQuad)
                .Key(23, P().Hip(0.08f, -0.2f, -6f).Chest(-18f).Head(10f).FootN(0.32f, 0.16f).FootF(-0.22f, 0.2f, -30f).HandF(0.52f, 1.02f).Blade(-334f).HandN(0f, 1.0f), Ease.InQuad)
                .Key(28, P().Hip(0.08f, -0.44f, -8f).Chest(-34f).Head(18f).FootN(0.36f, 0.13f).FootF(-0.3f, 0.16f, -35f).HandF(0.46f, 0.46f).Blade(-372f).HandN(0.2f, 0.8f), Ease.OutQuad)
                .Key(38, P().Hip(0.02f, -0.5f, -4f).Chest(-30f).Head(18f).FootN(0.34f, 0.13f).FootF(-0.28f, 0.16f, -35f).HandF(0.28f, 0.32f).Blade(-358f).HandN(0.28f, 0.6f))
                .Key(56, Stance().Blade(ChudanBlade - 360f), Ease.InOutQuad)
                .Travel(4, 8, 0.25f).Move(9, 9, 2.6f, 4.6f, true)
                .Hit(23, 28, Blade, 14, HitLevel.Overhead, new Vector2(1.8f, -2.6f), stun: 30, hitstop: 10, shake: 0.4f, knockdown: true, heavy: true, radius: 0.09f, postureMul: 1.35f)
                .Fx(6, 29, FxKind.TrailBlade).Fx(9, 9, FxKind.Dust).Fx(27, 27, FxKind.Dust).Sword().ProfiledOnly();

            // Crossing Cuts: one cut down across the foe, and the same line back up through it
            crossCut = new MoveDef("kage.crossCut", "Crossing Cuts", 45)
                .Key(6, P().Hip(-0.03f, -0.16f, 2f).Chest(6f).Head(0f).Feet(0.34f, -0.32f).HandF(-0.36f, 1.12f).Blade(150f).HandN(0.2f, 1.1f), Ease.OutQuad)
                .Key(9, P().Hip(0.08f, -0.18f, -8f).Chest(-24f).Head(12f).Feet(0.36f, -0.32f).HandF(0.54f, 0.8f).Blade(8f).HandN(-0.2f, 0.92f), Ease.InQuad)
                .Key(13, P().Hip(0.08f, -0.2f, -8f).Chest(-28f).Head(14f).Feet(0.36f, -0.32f).HandF(0.52f, 0.78f).Blade(-26f).HandN(-0.22f, 0.92f), Ease.Linear)
                .Key(17, P().Hip(0f, -0.26f, -4f).Chest(-20f).Head(12f).Feet(0.36f, -0.32f).HandF(-0.16f, 0.72f).Blade(-150f).HandN(-0.1f, 1.0f).EdgeUp(), Ease.InOutQuad)
                .Key(20, P().Hip(0.08f, -0.22f, -8f).Chest(-24f).Head(14f).Feet(0.36f, -0.32f).HandF(0.3f, 0.8f).Blade(-22f).HandN(0f, 1.0f).EdgeUp(), Ease.InQuad)
                .Key(24, P().Hip(0.08f, -0.18f, -6f).Chest(-16f).Head(10f).Feet(0.36f, -0.32f).HandF(0.38f, 0.94f).Blade(24f).HandN(0f, 1.06f).EdgeUp(), Ease.Linear)
                .Key(31, P().Hip(0.04f, -0.16f, -4f).Chest(-10f).Head(6f).Feet(0.34f, -0.32f).HandF(0.16f, 1.02f).Blade(70f).HandN(0.1f, 1.0f))
                .Key(45, Stance(), Ease.InOutQuad)
                .Travel(5, 10, 0.18f).Travel(15, 21, 0.18f)
                .Hit(9, 13, Blade, 5, HitLevel.Mid, new Vector2(0.6f, 0f), stun: 22, hitstop: 4, shake: 0.09f, radius: 0.08f)
                .Hit(20, 24, Blade, 7, HitLevel.Mid, new Vector2(1.4f, 0.6f), stun: 24, hitstop: 6, shake: 0.16f, radius: 0.08f)
                .Fx(7, 14, FxKind.TrailBlade).Fx(18, 26, FxKind.TrailBlade).Sword().Cancel(29).ProfiledOnly();

            // Deep Lunge: sunk over the front knee with the point drawn back, then one long arm of it. The longest reach he has with a katana.
            deepLunge = new MoveDef("kage.deepLunge", "Deep Lunge", 41)
                .Key(6, P().Hip(-0.06f, -0.48f, 0f).Chest(-10f).Head(10f).FootN(0.4f, 0.13f).FootF(-0.44f, 0.16f, -30f).HandF(-0.2f, 0.62f).Blade(4f).HandN(0.36f, 0.86f), Ease.OutQuad)
                .Key(9, P().Hip(-0.06f, -0.5f, 0f).Chest(-10f).Head(10f).FootN(0.42f, 0.13f).FootF(-0.44f, 0.16f, -30f).HandF(-0.22f, 0.62f).Blade(3f).HandN(0.38f, 0.86f))
                .Key(12, P().Hip(0.22f, -0.48f, -10f).Chest(-28f).Head(16f).FootN(0.6f, 0.13f).FootF(-0.6f, 0.17f, -45f).HandF(0.7f, 0.68f).Blade(1f).HandN(-0.3f, 0.7f), Ease.OutExpo)
                .Key(16, P().Hip(0.22f, -0.5f, -10f).Chest(-30f).Head(16f).FootN(0.6f, 0.13f).FootF(-0.6f, 0.17f, -45f).HandF(0.69f, 0.62f).Blade(-2f).HandN(-0.32f, 0.7f), Ease.Linear)
                .Key(26, P().Hip(0.06f, -0.44f, -6f).Chest(-20f).Head(12f).FootN(0.44f, 0.13f).FootF(-0.44f, 0.16f, -30f).HandF(0.36f, 0.56f).Blade(12f).HandN(0.1f, 0.8f), Ease.InOutQuad)
                .Key(41, Stance(), Ease.InOutQuad)
                .Travel(7, 12, 0.65f)
                .Hit(12, 16, Blade, 12, HitLevel.Mid, new Vector2(3.8f, 0.4f), stun: 26, hitstop: 9, shake: 0.28f, heavy: true, radius: 0.08f, postureMul: 1.3f)
                .Vector(StrikeVector.Thrust)
                .Fx(9, 17, FxKind.TrailBlade).Fx(12, 12, FxKind.Dust).Sword().ProfiledOnly();

            // Storm Wheel: up, level across as he steps through behind it, and up again backhanded with the whole turn in the last
            stormWheel = new MoveDef("kage.stormWheel", "Storm Wheel", 67)
                .Key(4, P().Hip(0f, -0.14f, -4f).Chest(-18f).Head(10f).Feet(0.32f, -0.32f).Grip().HandF(0.24f, 0.74f).Blade(-46f).EdgeUp(), Ease.OutQuad)
                .Key(7, P().Hip(0.06f, -0.1f, -6f).Chest(-16f).Head(8f).Feet(0.36f, -0.32f).Grip().HandF(0.5f, 0.98f).Blade(8f).EdgeUp(), Ease.InQuad)
                .Key(11, P().Hip(0.06f, -0.08f, -2f).Chest(-6f).Head(2f).Feet(0.36f, -0.32f).Grip().HandF(0.46f, 1.24f).Blade(52f).EdgeUp(), Ease.Linear)
                .Key(17, P().Hip(-0.02f, -0.12f, 6f).Chest(14f).Head(-8f).Feet(0.36f, -0.34f).Grip().HandF(-0.3f, 1.5f).Blade(146f), Ease.InOutQuad)
                .Key(20, P().Hip(0f, -0.16f, 0f).Chest(2f).Head(0f).Feet(0.34f, -0.3f).Grip().HandF(-0.2f, 1.1f).Blade(168f), Ease.InOutQuad)
                .Key(23, P().Hip(0.08f, -0.2f, -8f).Chest(-24f).Head(12f).FootN(0.32f, 0.13f).FootF(-0.26f, 0.2f, -30f).Grip().HandF(0.5f, 0.86f).Blade(6f), Ease.InQuad)
                .Key(27, P().Hip(0.1f, -0.16f, -8f).Chest(-28f).Head(14f).FootN(0.3f, 0.13f).FootF(-0.2f, 0.24f, -30f).Grip().HandF(0.58f, 0.86f).Blade(-20f), Ease.Linear)
                .Key(34, P().Hip(0f, -0.2f, -4f).Chest(-18f).Head(10f).Feet(0.34f, -0.36f).HandF(-0.18f, 0.76f).Blade(-154f).HandN(0f, 0.9f).EdgeUp(), Ease.InOutQuad)
                .Key(38, P().Hip(0.08f, -0.18f, -8f).Chest(-22f).Head(12f).Feet(0.36f, -0.34f).HandF(0.4f, 0.92f).Blade(-18f).HandN(0f, 0.96f).EdgeUp(), Ease.InQuad)
                .Key(42, P().Hip(0.08f, -0.14f, -4f).Chest(-10f).Head(6f).Feet(0.36f, -0.34f).HandF(0.44f, 1.2f).Blade(38f).HandN(0.06f, 1.0f).EdgeUp(), Ease.Linear)
                .Key(48, P().Hip(0.02f, -0.08f, 2f).Chest(6f).Head(-4f).Feet(0.32f, -0.3f).HandF(-0.3f, 1.5f).Blade(108f).HandN(0.3f, 1.1f), Ease.OutQuad)
                .Key(67, Stance(), Ease.InOutQuad)
                .Travel(2, 8, 0.12f).Travel(15, 23, 0.25f).Travel(27, 37, 0.65f)
                .Hit(7, 11, Blade, 5, HitLevel.Mid, new Vector2(0.6f, 0.2f), stun: 26, hitstop: 4, shake: 0.1f, radius: 0.08f)
                .Hit(23, 27, Blade, 5, HitLevel.Mid, new Vector2(1.2f, 0f), stun: 26, hitstop: 5, shake: 0.12f, radius: 0.08f)
                .Hit(38, 42, Blade, 9, HitLevel.Mid, new Vector2(2.4f, 4.2f), stun: 30, hitstop: 10, shake: 0.36f, knockdown: true, heavy: true, radius: 0.09f, postureMul: 1.3f)
                .Fx(5, 13, FxKind.TrailBlade).Fx(21, 29, FxKind.TrailBlade).Fx(35, 46, FxKind.TrailBlade).Fx(20, 20, FxKind.Dust).Fx(34, 34, FxKind.Dust)
                .Sword().ProfiledOnly();

            // Falling Star: two strides after a foe that is on its way back, a leap, and both hands bring the blade down into the deck where it lands
            fallingStar = new MoveDef("kage.fallingStar", "Falling Star", 58)
                .Key(4, P().Hip(0.04f, -0.26f, -10f).Chest(-24f).Head(16f).Feet(0.3f, -0.42f).HandF(-0.4f, 0.76f).Blade(-152f).HandN(0.2f, 1.0f), Ease.OutQuad)
                .Key(8, P().Hip(0.02f, -0.36f, -8f).Chest(-26f).Head(16f).Feet(0.34f, -0.34f).HandF(0f, 0.66f).Blade(-168f).HandN(0.3f, 0.9f))
                .Key(14, P().Hip(0f, 0f, 4f).Chest(14f).Head(-8f).LegN(50f, -110f).LegF(20f, -100f).HandF(-0.5f, 1.32f).Blade(-214f).HandN(0.2f, 1.6f), Ease.OutQuad)
                .Key(22, P().Hip(0f, 0f, 6f).Chest(18f).Head(-10f).LegN(56f, -90f).LegF(30f, -80f).Grip().HandF(-0.14f, 1.76f).Blade(-240f), Ease.InOutQuad)
                .Key(26, P().Hip(0.08f, -0.2f, -8f).Chest(-20f).Head(10f).FootN(0.26f, 0.13f).FootF(-0.2f, 0.16f, -20f).Grip().HandF(0.56f, 1.16f).Blade(-330f), Ease.InCubic)
                .Key(31, P().Hip(0.12f, -0.5f, -12f).Chest(-50f).Head(24f).FootN(0.3f, 0.13f).FootF(-0.24f, 0.16f, -25f).Grip().HandF(0.64f, 0.38f).Blade(-374f), Ease.OutQuad)
                .Key(42, P().Hip(0.08f, -0.44f, -10f).Chest(-44f).Head(22f).FootN(0.3f, 0.13f).FootF(-0.24f, 0.16f, -25f).Grip().HandF(0.56f, 0.44f).Blade(-372f))
                .Key(58, Stance().Blade(ChudanBlade - 360f), Ease.InOutQuad)
                .Travel(1, 7, 0.5f).Move(8, 8, 2.4f, 5f, true).Step(8, LeapAfter)
                .Hit(26, 31, Blade, 14, HitLevel.Overhead, new Vector2(2.0f, 2.6f), stun: 30, hitstop: 11, shake: 0.44f, knockdown: true, otg: true, heavy: true, radius: 0.11f, postureMul: 1.4f)
                .Vector(StrikeVector.HighOverhead)
                .Fx(12, 32, FxKind.TrailBlade).Fx(8, 8, FxKind.Dust).Fx(28, 28, FxKind.Dust).Fx(28, 28, FxKind.Shockwave).Sword().ProfiledOnly();
        }
    }
}
