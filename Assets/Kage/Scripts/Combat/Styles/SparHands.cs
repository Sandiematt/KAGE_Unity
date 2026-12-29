using System.Collections.Generic;
using UnityEngine;
using static Kage.PoseLib;

namespace Kage
{
    /// <summary>
    /// The second half of the brothers' spar (the owner, 2026-12-29: "at midway the weapon should go down and both do martial arts combat with hand and
    /// legs only"): what each brother fights with once his bokken lies on the floor. Kage, the elder, stands planted and hits straight and hard: fists,
    /// elbow, knee, a roundhouse with the hip in it. Rem never stands still: quick hands, and kicks that come round, from below and over the top.
    /// The buttons mean the same for both, so a player who has learnt one half of the spar can read his brother in the other.
    /// <para>Fists are short, so every blow of the hands steps in: it lands on a brother who stands a metre and more away, where the two of them stand off.</para>
    /// <para>Every id is the name of the clip that draws it (Tools/kage_combat/characters/young_kage.py and young_rem.py). Nothing here launches or knocks
    /// down but Rem's sweep of the legs is felt: it is a lesson between brothers, and nobody is beaten in it.</para>
    /// </summary>
    public sealed class SparHands : MoveSet
    {
        public static readonly WeaponStyle Elder = new() { weaponId = "spar_hands_kage", buildMoves = k => new SparHands((KatanaMoves)k, false) };
        public static readonly WeaponStyle Younger = new() { weaponId = "spar_hands_rem", buildMoves = k => new SparHands((KatanaMoves)k, true) };

        static readonly HitPoint[] Fist = { HitPoint.Fist };
        static readonly HitPoint[] FistF = { HitPoint.FistF };
        static readonly HitPoint[] FootN = { HitPoint.FootN, HitPoint.ShinN };
        static readonly HitPoint[] FootF = { HitPoint.FootF, HitPoint.ShinF };
        /// <summary>A push with the sole, and the leg behind it: at full stretch the boot alone goes past whoever stands against him.</summary>
        static readonly HitPoint[] Leg = { HitPoint.FootN, HitPoint.ShinN, HitPoint.KneeN };
        static readonly HitPoint[] Knee = { HitPoint.KneeN };

        /// <summary>The presses: Punch and what follows it, Punch forward and down, Kick, Kick forward and down, Weapon, Weapon forward and back, Special, and the two in the air.</summary>
        public readonly MoveDef jab, cross, third, step, low, kick, kick2, push, sweep, round, leap, away, combo, airKick, airPunch;
        readonly MoveDef[] _all;

        static Pose P() => new Pose();
        static Pose Up() => FistGuard(Stance());
        static Pose Coil(float back = -.03f) => FistGuard(P().Hip(back, -.18f, 3f).Chest(6f).Head(-2f).Feet(.3f, -.3f));
        static Pose NearFist(float x, float y, float chest = -25f, float hand = 0f) =>
            P().Hip(.11f, -.13f, -8f).Chest(chest).Head(13f).Feet(.37f, -.31f).HandN(x, y, hand).HandF(.2f, 1.08f, 10f);
        static Pose FarFist(float x, float y, float chest = -40f) =>
            P().Hip(.2f, -.16f, -8f).Chest(chest).Head(14f).Feet(.36f, -.28f).HandN(.15f, 1.14f, 10f).HandF(x, y);
        /// <summary>Standing on the far foot, the near one out at a place.</summary>
        static Pose NearFoot(float x, float y, float lean = 38f) =>
            P().Hip(.2f, .02f, lean).Chest(24f).Head(-15f).FootF(0f, .13f).FootN(x, y, 28f).HandN(.04f, 1.14f).HandF(-.18f, .96f);
        static Pose FarFoot(float x, float y, float lean = 38f) =>
            P().Hip(.24f, .02f, lean).Chest(28f).Head(-16f).FootN(.05f, .13f).FootF(x, y, 28f).HandN(-.08f, 1.1f).HandF(-.24f, .9f);
        static Pose Chamber() =>
            P().Hip(.03f, -.08f, 12f).Chest(10f).Head(-4f).FootF(-.06f, .13f).LegN(96f, -120f, 14f).HandN(.2f, 1.2f, 10f).HandF(.08f, 1.02f);
        /// <summary>Low and turned away, a hand on its way to the floor: out of it a kick comes round.</summary>
        static Pose Turned() =>
            P().Hip(.04f, -.22f, 2f).Chest(-54f).Head(28f).FootF(.08f, .13f).FootN(-.3f, .24f, -35f).HandN(.12f, .42f).HandF(-.16f, .8f);

        /// <summary>One blow: wound up by <paramref name="wind"/>, out on the first live frame, held through the last, and back to the fists.</summary>
        static MoveDef Blow(string id, string name, int total, int from, int to, Pose wind, Pose hit, HitPoint[] points, int dmg, HitLevel level, Vector2 kb,
            int stun, int hitstop, float shake, float step, FxKind trail, bool heavy = false, float radius = .11f, float posture = 1f)
        {
            var m = new MoveDef(id, name, total)
                .Key(Mathf.Max(2, from - 3), wind, Ease.InOutQuad)
                .Key(from, hit, Ease.OutExpo)
                .Key(to + 1, hit.Clone(), Ease.Linear)
                .Key(total, Up(), Ease.InOutQuad)
                .Hit(from, to, points, dmg, level, kb, stun, hitstop, shake, heavy: heavy, radius: radius, postureMul: posture)
                .Fx(from - 1, to + 1, trail)
                .Cancel(to + 3);
            if (step != 0f) m.Travel(2, from, step);
            return m;
        }

        SparHands(KatanaMoves katana, bool rem)
        {
            ShareBodyMoves(katana);
            if (rem)
            {
                jab = Blow("rspar.jab", "Quick Hand", 16, 4, 7, Coil(0f), NearFist(.58f, 1.2f), Fist, 3, HitLevel.High, new Vector2(.6f, 0f), 13, 3, .05f, .38f, FxKind.TrailFist);
                cross = Blow("rspar.cross", "Second Hand", 18, 5, 8, Coil(0f), FarFist(.57f, 1.14f, -36f), FistF, 4, HitLevel.High, new Vector2(.7f, 0f), 14, 3, .06f, .38f, FxKind.TrailFist, radius: .14f);
                third = step = Flurry();
                low = jab;
                kick = Blow("rspar.martelo", "Hammer Kick", 30, 11, 15, Chamber(), NearFoot(.84f, 1.32f), FootN, 8, HitLevel.High, new Vector2(1.5f, .2f), 19, 6, .13f, .32f, FxKind.TrailFootN);
                kick2 = Blow("rspar.armada", "Armada", 38, 15, 21, Turned(), FarFoot(.86f, 1.28f), FootF, 9, HitLevel.High, new Vector2(2f, .3f), 21, 7, .16f, .42f, FxKind.TrailFootF, heavy: true, posture: 1.1f);
                push = Blow("rspar.bencao", "Blessing", 28, 10, 14, Chamber(), NearFoot(.8f, 1f, 34f), Leg, 7, HitLevel.Mid, new Vector2(3.2f, .2f), 17, 5, .12f, .34f, FxKind.TrailFootN);
                sweep = Blow("rspar.rasteira", "Sweeping Leg", 32, 10, 16, Turned(), P().Hip(-.02f, -.46f, 4f).Chest(-30f).Head(20f).FootF(-.1f, .14f).FootN(.72f, .16f).HandN(-.2f, .16f).HandF(.1f, .74f),
                    FootN, 5, HitLevel.Low, new Vector2(.8f, 0f), 20, 5, .1f, .34f, FxKind.TrailFootN);
                round = Blow("rspar.meiaLua", "Compass Half Moon", 42, 17, 23, Turned(), P().Hip(.26f, 0f, 44f).Chest(44f).Head(-24f).FootF(.02f, .13f).FootN(.9f, 1.36f, 34f).HandN(-.4f, .6f).HandF(-.28f, .8f),
                    FootN, 11, HitLevel.High, new Vector2(2.4f, .4f), 23, 8, .2f, .42f, FxKind.TrailFootN, heavy: true, posture: 1.25f).Fx(15, 15, FxKind.Dust);
                leap = Blow("rspar.flipKick", "Tumbling Heel", 46, 17, 24, P().Hip(0f, -.3f, -10f).Chest(-30f).Head(18f).Feet(.24f, -.24f).HandN(.3f, .7f).HandF(.14f, .7f),
                    P().Hip(.2f, .1f, 30f).Chest(20f).Head(-10f).FootN(.72f, 1.06f, 10f).FootF(.3f, .7f).HandN(-.2f, .9f).HandF(-.24f, .84f), FootN, 10, HitLevel.Overhead, new Vector2(1.8f, 0f), 22, 8, .2f, 1.2f, FxKind.TrailFootN,
                    heavy: true, posture: 1.2f).Fx(3, 3, FxKind.Dust).Fx(24, 24, FxKind.Dust);
                combo = Rise();
                away = Cartwheel();
                airKick = Air("rspar.airKick", "Turning Heel", 26, 7, 14, FootN, new Vector2(1.6f, .4f), 8, FxKind.TrailFootN);
                airPunch = Air("rspar.airPunch", "Slap Down", 22, 5, 10, Fist, new Vector2(1f, 0f), 5, FxKind.TrailFist);

                Link(jab, Btn.P, cross); Link(jab, Btn.K, kick);
                Link(cross, Btn.P, third); Link(cross, Btn.K, kick);
                Link(kick, Btn.K, kick2); Link(kick, Btn.S, round);
                Link(push, Btn.K, kick2); Link(sweep, Btn.K, kick); Link(sweep, Btn.S, round);
            }
            else
            {
                jab = Blow("kspar.jab", "Straight Lead", 18, 5, 8, Coil(), NearFist(.58f, 1.2f), Fist, 4, HitLevel.High, new Vector2(.7f, 0f), 14, 4, .06f, .4f, FxKind.TrailFist);
                cross = Blow("kspar.cross", "Rear Straight", 22, 7, 10, Coil(), FarFist(.58f, 1.13f), FistF, 6, HitLevel.High, new Vector2(1.1f, 0f), 16, 5, .09f, .42f, FxKind.TrailFist, radius: .14f);
                third = Blow("kspar.hook", "Short Hook", 28, 9, 13, P().Hip(-.02f, -.2f, 6f).Chest(12f).Head(-2f).Feet(.32f, -.32f).HandN(-.22f, .98f, 30f).HandF(.24f, 1.18f, 10f), NearFist(.54f, 1.16f, -30f, 10f),
                    Fist, 8, HitLevel.High, new Vector2(1.6f, .1f), 20, 6, .14f, .42f, FxKind.TrailFist, heavy: true, posture: 1.15f);
                step = Blow("kspar.elbow", "Stepping Elbow", 26, 8, 12, Coil(-.06f), NearFist(.5f, 1.16f, -34f), Fist, 7, HitLevel.Mid, new Vector2(1.3f, 0f), 18, 6, .13f, .72f, FxKind.TrailFist, radius: .16f, posture: 1.1f)
                    .Fx(2, 2, FxKind.Dust);
                low = Blow("kspar.uppercut", "Rising Fist", 32, 9, 13, P().Hip(.02f, -.34f, -6f).Chest(-28f).Head(16f).Feet(.3f, -.26f).HandN(.16f, .74f, 30f).HandF(.14f, .94f, 10f),
                    P().Hip(.13f, -.02f, 2f).Chest(6f).Head(-5f).FootN(.36f, .13f).FootF(-.13f, .16f, -25f).HandN(.46f, 1.44f, 70f).HandF(.06f, 1.04f), Fist, 9, HitLevel.Mid, new Vector2(1.1f, 1.4f), 23, 7, .18f, .42f, FxKind.TrailFist,
                    heavy: true, radius: .13f, posture: 1.2f);
                kick = Blow("kspar.frontKick", "Snap Kick", 28, 9, 13, Chamber(), NearFoot(.8f, .98f, 30f), Leg, 7, HitLevel.Mid, new Vector2(1.9f, .1f), 17, 5, .12f, .3f, FxKind.TrailFootN);
                kick2 = round = Blow("kspar.roundhouse", "Roundhouse", 36, 13, 17, Chamber(), FarFoot(.88f, 1.3f, 42f), FootF, 10, HitLevel.High, new Vector2(2.4f, .3f), 22, 8, .2f, .34f, FxKind.TrailFootF, heavy: true, posture: 1.25f)
                    .Fx(12, 12, FxKind.Dust);
                push = Blow("kspar.sideKick", "Side Kick", 36, 13, 17, Chamber(), NearFoot(.88f, 1.04f, 44f), Leg, 10, HitLevel.Mid, new Vector2(4.2f, .5f), 22, 8, .22f, .4f, FxKind.TrailFootN, heavy: true, posture: 1.2f);
                sweep = Blow("kspar.lowKick", "Shin to Thigh", 24, 8, 11, Coil(), P().Hip(.14f, -.08f, 22f).Chest(12f).Head(-6f).FootN(.04f, .13f).FootF(.74f, .46f, 12f).HandN(.18f, 1.18f, 10f).HandF(-.06f, .98f),
                    FootF, 5, HitLevel.Low, new Vector2(.7f, 0f), 17, 5, .1f, .3f, FxKind.TrailFootF);
                leap = Blow("kspar.knee", "Leaping Knee", 40, 15, 20, P().Hip(0f, -.32f, -8f).Chest(-26f).Head(16f).Feet(.24f, -.26f).HandN(.32f, 1.02f, 10f).HandF(.2f, .98f, 10f),
                    P().Hip(.2f, .1f, 12f).Chest(6f).Head(-5f).LegN(116f, -116f, 10f).LegF(-14f, -58f, -30f).HandN(.12f, 1.22f).HandF(-.06f, 1.02f), Knee, 11, HitLevel.Mid, new Vector2(2.6f, .8f), 23, 8, .22f, 1.2f, FxKind.TrailFootN,
                    heavy: true, radius: .18f, posture: 1.25f).Fx(3, 3, FxKind.Dust).Fx(21, 21, FxKind.Dust);
                combo = Elbows();
                away = new MoveDef("kspar.turnAside", "Turn Aside", 30)
                    .Key(4, P().Hip(-.05f, -.14f, 4f).Chest(6f).Head(-2f).Feet(.26f, -.3f).HandN(.34f, 1.34f, 50f).HandF(.2f, 1.06f, 10f))
                    .Key(13, P().Hip(-.08f, -.16f, 5f).Chest(8f).Head(-3f).Feet(.26f, -.3f).HandN(.4f, 1.24f, 60f).HandF(.2f, 1.06f, 10f))
                    .Key(30, Up(), Ease.InOutQuad);
                (away.counterFrom, away.counterTo, away.counterFrontOnly, away.counterAnswer) = (4, 13, true, cross);
                airKick = Air("kspar.airKick", "Dropping Kick", 26, 7, 14, FootN, new Vector2(2f, .4f), 8, FxKind.TrailFootN);
                airPunch = Air("kspar.airPunch", "Hammer Fist", 24, 6, 11, Fist, new Vector2(1.2f, 0f), 6, FxKind.TrailFist);

                Link(jab, Btn.P, cross); Link(jab, Btn.K, kick);
                Link(cross, Btn.P, third); Link(cross, Btn.K, sweep);
                Link(third, Btn.K, round); Link(step, Btn.P, low); Link(step, Btn.K, sweep);
                Link(kick, Btn.K, round); Link(kick, Btn.P, cross);
                Link(sweep, Btn.K, round); Link(sweep, Btn.P, cross);
            }
            _all = new[] { jab, cross, third, step, low, kick, kick2, push, sweep, round, leap, away, combo, airKick, airPunch };
        }

        static void Link(MoveDef from, Btn b, MoveDef to) => from.chain[b] = to;

        /// <summary>Four quick fists, far and near, the last from the hip.</summary>
        static MoveDef Flurry()
        {
            var back = Coil(.04f);
            return new MoveDef("rspar.flurry", "Four Hands", 44)
                .Key(3, back).Key(6, NearFist(.55f, 1.2f), Ease.OutExpo).Key(9, NearFist(.55f, 1.2f), Ease.Linear)
                .Key(11, back.Clone()).Key(13, FarFist(.52f, 1.12f, -32f), Ease.OutExpo).Key(16, FarFist(.52f, 1.12f, -32f), Ease.Linear)
                .Key(18, back.Clone()).Key(20, NearFist(.55f, 1.14f), Ease.OutExpo).Key(23, NearFist(.55f, 1.14f), Ease.Linear)
                .Key(25, Coil(-.02f)).Key(28, FarFist(.57f, 1.06f, -42f), Ease.OutExpo).Key(32, FarFist(.57f, 1.06f, -42f), Ease.Linear)
                .Key(44, Up(), Ease.InOutQuad)
                .Travel(2, 6, .4f).Travel(10, 13, .1f).Travel(17, 20, .1f).Travel(24, 28, .22f)
                .Hit(6, 8, Fist, 2, HitLevel.High, new Vector2(.3f, 0f), 14, 2, .04f)
                .Hit(13, 15, FistF, 2, HitLevel.High, new Vector2(.3f, 0f), 14, 2, .04f)
                .Hit(20, 22, Fist, 2, HitLevel.High, new Vector2(.3f, 0f), 15, 3, .05f)
                .Hit(28, 31, FistF, 5, HitLevel.High, new Vector2(1.7f, .1f), 18, 6, .13f, postureMul: 1.15f)
                .Fx(5, 32, FxKind.TrailFist).Cancel(34);
        }

        /// <summary>Elbow, elbow and up from under.</summary>
        static MoveDef Elbows() => new MoveDef("kspar.combo", "Three Gates", 56)
            .Key(6, Coil(-.04f)).Key(9, NearFist(.5f, 1.18f, -34f), Ease.OutExpo).Key(13, NearFist(.5f, 1.18f, -34f), Ease.Linear)
            .Key(18, Coil()).Key(21, FarFist(.52f, 1.1f, -44f), Ease.OutExpo).Key(25, FarFist(.52f, 1.1f, -44f), Ease.Linear)
            .Key(32, P().Hip(.02f, -.36f, -6f).Chest(-28f).Head(16f).Feet(.32f, -.28f).HandN(.16f, .72f, 30f).HandF(.14f, .94f, 10f), Ease.InOutQuad)
            .Key(35, P().Hip(.14f, -.02f, 2f).Chest(6f).Head(-5f).FootN(.36f, .13f).FootF(-.13f, .16f, -25f).HandN(.46f, 1.46f, 70f).HandF(.06f, 1.04f), Ease.OutExpo)
            .Key(40, P().Hip(.12f, 0f, 2f).Chest(9f).Head(-8f).FootN(.34f, .13f).FootF(-.15f, .17f, -28f).HandN(.38f, 1.6f, 80f).HandF(.04f, 1.04f))
            .Key(56, Up(), Ease.InOutQuad)
            .Travel(2, 9, .66f).Travel(15, 21, .3f).Travel(28, 35, .3f)
            .Hit(9, 12, Fist, 4, HitLevel.High, new Vector2(.5f, 0f), 20, 4, .08f, radius: .16f)
            .Hit(21, 24, FistF, 4, HitLevel.Mid, new Vector2(.5f, 0f), 22, 4, .09f, radius: .16f)
            .Hit(35, 39, Fist, 9, HitLevel.High, new Vector2(2f, 1.6f), 24, 9, .22f, heavy: true, radius: .13f, postureMul: 1.3f)
            .Fx(8, 13, FxKind.TrailFist).Fx(20, 25, FxKind.TrailFist).Fx(33, 40, FxKind.TrailFist).Fx(3, 3, FxKind.Dust);

        /// <summary>He ducks under what is thrown at his head, comes up with the fist, and the heel follows it round.</summary>
        static MoveDef Rise() => new MoveDef("rspar.rise", "Under and Over", 52)
            .Key(5, P().Hip(-.04f, -.46f, 4f).Chest(-34f).Head(20f).Feet(.32f, -.34f).HandN(.12f, .6f, 20f).HandF(.18f, .82f, 10f), Ease.OutQuad)
            .Key(8, P().Hip(0f, -.4f, 0f).Chest(-30f).Head(18f).Feet(.32f, -.32f).HandN(.16f, .64f, 30f).HandF(.16f, .84f, 10f))
            .Key(10, P().Hip(.12f, -.04f, 2f).Chest(4f).Head(-4f).FootN(.34f, .13f).FootF(-.14f, .16f, -25f).HandN(.46f, 1.4f, 70f).HandF(.04f, 1f), Ease.OutExpo)
            .Key(15, P().Hip(.1f, 0f, 2f).Chest(8f).Head(-6f).FootN(.32f, .13f).FootF(-.16f, .17f, -28f).HandN(.38f, 1.54f, 80f).HandF(.02f, 1f))
            .Key(20, Turned(), Ease.InOutQuad)
            .Key(24, FarFoot(.86f, 1.3f), Ease.OutExpo).Key(29, FarFoot(.84f, 1.4f), Ease.Linear)
            .Key(52, Up(), Ease.InOutQuad)
            .Travel(3, 10, .5f).Travel(18, 24, .3f)
            .Hit(10, 14, Fist, 4, HitLevel.Mid, new Vector2(.4f, .6f), 24, 5, .1f, radius: .13f)
            .Hit(24, 28, FootF, 8, HitLevel.High, new Vector2(2.2f, .3f), 22, 8, .18f, heavy: true, postureMul: 1.2f)
            .Fx(9, 15, FxKind.TrailFist).Fx(22, 29, FxKind.TrailFootF);

        /// <summary>A cartwheel out of it, a metre and a half back. No blow, and nothing touches him while his feet are over his head.</summary>
        static MoveDef Cartwheel() => new MoveDef("rspar.au", "Cartwheel", 34)
            .Key(6, P().Hip(-.1f, -.3f, 20f).Chest(30f).Head(-10f).FootN(.16f, .13f).FootF(-.3f, .2f).HandN(-.4f, .7f).HandF(-.5f, .5f))
            .Key(12, P().Hip(-.1f, -.1f, 50f).Chest(40f).Head(-20f).LegN(120f, -20f).LegF(80f, -20f).HandN(-.4f, .3f).HandF(-.6f, .3f))
            .Key(20, P().Hip(-.04f, -.24f, 6f).Chest(8f).Head(-2f).Feet(.28f, -.32f).HandN(.1f, .9f).HandF(0f, .8f))
            .Key(34, Up(), Ease.InOutQuad)
            .Travel(4, 20, -1.5f).Invuln(4, 16).Fx(4, 4, FxKind.Dust).Fx(20, 20, FxKind.Dust);

        static MoveDef Air(string id, string name, int total, int from, int to, HitPoint[] points, Vector2 kb, int dmg, FxKind trail)
        {
            bool foot = points == FootN;
            var hit = foot
                ? P().Hip(.05f, .04f, -2f).Chest(18f).Head(-8f).LegN(84f, -8f, 10f).LegF(95f, -135f).HandN(-.05f, 1.3f).HandF(-.15f, 1.1f)
                : P().Hip(0f, 0f, 0f).Chest(-20f).Head(10f).LegN(60f, -90f).LegF(40f, -100f).HandN(.5f, 1.05f, -20f).HandF(-.05f, 1f);
            var wind = foot
                ? P().Hip(0f, 0f, 6f).Chest(12f).Head(-4f).LegN(96f, -120f).LegF(80f, -120f).HandN(.1f, 1.24f).HandF(-.05f, 1.06f)
                : P().Hip(0f, 0f, 0f).Chest(8f).LegN(60f, -90f).LegF(40f, -100f).HandN(.15f, 1.7f, 60f).HandF(-.05f, 1f);
            return new MoveDef(id, name, total)
                .Key(Mathf.Max(2, from - 3), wind).Key(from, hit, Ease.OutExpo).Key(to + 2, hit.Clone(), Ease.Linear).Key(total, wind.Clone(), Ease.InOutQuad)
                .Hit(from, to, points, dmg, HitLevel.Overhead, kb, 18, 6, .13f, radius: .11f).Fx(from - 1, to, trail).Air();
        }

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (air) return b == Btn.P ? airPunch : b is Btn.K or Btn.S ? airKick : null;
            return b switch
            {
                Btn.P => dy < 0 ? low : fwd > 0 ? step : jab,
                Btn.K => dy < 0 ? sweep : fwd > 0 ? push : kick,
                Btn.S => dy < 0 ? sweep : fwd > 0 ? leap : fwd < 0 ? away : round,
                Btn.X => combo,
                _ => null,
            };
        }

        public override IEnumerable<MoveDef> All => System.Linq.Enumerable.Distinct(_all);

        // ===================== THE SWORDS GO DOWN =====================
        /// <summary>The frame of <see cref="Drop"/> on which the two bokken spring out of their hands.</summary>
        public const int SwordsFly = 12;

        /// <summary>
        /// Blades locked, a shove, and both bokken are gone. Each shakes out his wrist, looks at his empty hands, then at his brother, and puts his fists up.
        /// Its clip has its name. Nothing can touch either while it plays.
        /// </summary>
        public static readonly MoveDef Drop = MakeDrop();

        static MoveDef MakeDrop()
        {
            Pose Lock() => P().Hip(.08f, -.2f, -8f).Chest(-22f).Head(12f).Feet(.36f, -.34f).Grip().HandF(.42f, 1.16f).Blade(72f);
            var m = new MoveDef("DropWeapon", "Swords Down", 54)
                .Key(6, Lock(), Ease.OutQuad).Key(SwordsFly - 1, Lock())
                .Key(16, P().Hip(-.1f, -.1f, 6f).Chest(16f).Head(-8f).Feet(.22f, -.36f).HandN(-.1f, 1.4f, 30f).HandF(-.24f, 1.3f, 30f), Ease.OutExpo)
                .Key(30, P().Hip(-.04f, -.08f, 0f).Chest(-6f).Head(18f).Feet(.2f, -.28f).HandN(.24f, .98f, 20f).HandF(.12f, .92f, 20f), Ease.InOutQuad)
                .Key(40, P().Hip(-.02f, -.08f, 0f).Chest(-4f).Head(4f).Feet(.22f, -.28f).HandN(.22f, 1.06f, 20f).HandF(.12f, 1f, 20f), Ease.InOutQuad)
                .Key(54, Up(), Ease.InOutQuad)
                .Invuln(0, 53);
            for (int i = 1; i < SwordsFly; i++) { int left = SwordsFly - i; m.Step(i, f => f.SparClose(left)); }
            return m.Step(SwordsFly, f => f.LoseBokken());
        }
    }
}
