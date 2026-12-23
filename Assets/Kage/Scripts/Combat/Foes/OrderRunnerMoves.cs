using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>The Runner leads with one dagger, then crosses back with the other. Only his retreat evades.</summary>
    public sealed class OrderRunnerMoves : FoeMoves
    {
        public readonly MoveDef cut, burst, stab, low, rise, slip, kick, guard;

        static readonly HitPoint[] Far = { HitPoint.Blade };
        static readonly HitPoint[] Near = { HitPoint.BladeN };
        static readonly HitPoint[] Boot = { HitPoint.FootN };

        static Pose Ready() => new Pose().Dual().Hip(0f, -.1f, -5f).Chest(-9f).Head(7f).Feet(.31f, -.28f)
            .HandF(-.18f, .86f).Blade(164f).HandN(.42f, .83f).BladeN(28f);
        static Pose Wind() => new Pose().Dual().Hip(-.04f, -.12f, 3f).Chest(9f).Head(-6f).Feet(.28f, -.28f)
            .HandF(-.29f, 1.18f).Blade(178f).HandN(.28f, 1.05f).BladeN(69f);
        static Pose Across(float x, float y, float angle) => new Pose().Dual().Hip(.10f, -.13f, -12f).Chest(-20f).Head(12f).Feet(.36f, -.24f)
            .HandF(x, y).Blade(angle).HandN(-.22f, .93f).BladeN(144f);
        static Pose Lead(float x, float y, float angle) => new Pose().Dual().Hip(.14f, -.12f, -12f).Chest(-26f).Head(14f).Feet(.38f, -.22f)
            .HandF(-.18f, .68f).Blade(184f).HandN(x, y).BladeN(angle);
        static Pose DrawBack() => new Pose().Dual().Hip(-.06f, -.16f, -5f).Chest(-10f).Head(7f).Feet(.28f, -.32f)
            .HandF(.06f, 1.12f).Blade(86f).HandN(.27f, 1.02f).BladeN(105f);
        static Pose Point() => new Pose().Dual().Hip(.11f, -.16f, -10f).Chest(-18f).Head(14f).Feet(.42f, -.24f)
            .HandF(.55f, 1.02f).Blade(2f).HandN(-.22f, .84f).BladeN(169f);
        static Pose Slice() => new Pose().Dual().Hip(.1f, -.4f, -12f).Chest(-34f).Head(20f).Feet(.36f, -.29f)
            .HandF(-.2f, .73f).Blade(155f).HandN(.56f, .74f).BladeN(-19f);
        static Pose Up(float x, float y, float angle) => new Pose().Dual().Hip(.11f, -.11f, -10f).Chest(-16f).Head(8f).Feet(.37f, -.26f)
            .HandF(x, y).Blade(angle).HandN(.04f, 1f).BladeN(150f);
        static Pose Push() => new Pose().Dual().Hip(.30f, -.04f, 12f).Chest(16f).Head(-8f).LegN(93f, -4f, 8f).FootF(-.08f, .13f)
            .HandF(-.15f, .93f).Blade(195f).HandN(.2f, 1.13f).BladeN(80f);
        static Pose Crossed() => new Pose().Dual().Hip(-.04f, -.16f, 3f).Chest(-5f).Head(2f).Feet(.28f, -.32f)
            .HandF(.27f, 1.05f).Blade(48f).HandN(.47f, 1.01f).BladeN(124f);

        public OrderRunnerMoves(MoveSet family) : base(family)
        {
            // The same right-hand cut finishes the burst. Only the leading dagger has a live line.
            cut = new MoveDef("runner.cut", "Passing Cut", 28)
                .Key(7, Wind(), Ease.OutQuad).Key(12, Wind())
                .Key(15, Across(.59f, .945f, 5f), Ease.OutExpo).Key(17, Across(.59f, .945f, 5f))
                .Key(19, Across(.42f, .93f, -15f), Ease.InCubic).Key(28, Ready(), Ease.InOutQuad)
                .Travel(12, 15, .07f).Travel(22, 26, -.05f)
                .Hit(15, 19, Far, 3, HitLevel.Mid, new Vector2(.7f, 0f), stun: 12, hitstop: 3, shake: .04f, radius: .07f)
                .Fx(14, 19, FxKind.TrailBlade).Sword().Cancel(20);

            burst = new MoveDef("runner.burst", "Crossing Fangs", 37)
                .Key(10, Ready().HandN(.34f, 1.1f).BladeN(58f), Ease.OutQuad)
                .Key(15, Lead(.54f, 1f, 3f), Ease.OutExpo).Key(17, Lead(.54f, 1f, 3f))
                .Key(19, Lead(.53f, .92f, -13f), Ease.InCubic)
                .Key(22, Wind(), Ease.InOutQuad)
                .Key(25, Across(.59f, .945f, 5f), Ease.OutExpo).Key(27, Across(.59f, .945f, 5f))
                .Key(29, Across(.42f, .93f, -15f), Ease.InCubic).Key(37, Ready(), Ease.InOutQuad)
                .Travel(2, 15, .25f).Travel(22, 25, .07f).Travel(31, 36, -.04f)
                .Hit(15, 19, Near, 3, HitLevel.Mid, new Vector2(.7f, 0f), stun: 12, hitstop: 3, shake: .04f, radius: .07f)
                .Hit(25, 29, Far, 3, HitLevel.Mid, new Vector2(.7f, 0f), stun: 12, hitstop: 3, shake: .04f, radius: .07f)
                .Fx(14, 19, FxKind.TrailBladeN).Fx(24, 29, FxKind.TrailBlade).Sword();

            stab = new MoveDef("runner.stab", "Needle Thrust", 29)
                .Key(6, DrawBack(), Ease.OutQuad).Key(11, DrawBack())
                .Key(15, Point(), Ease.OutExpo).Key(19, Point()).Key(29, Ready(), Ease.InOutQuad)
                .Travel(9, 15, .28f).Travel(22, 28, -.13f)
                .Hit(15, 19, Far, 4, HitLevel.High, new Vector2(1.1f, .2f), stun: 14, hitstop: 4, shake: .06f, radius: .07f)
                .Vector(StrikeVector.Thrust).Fx(14, 19, FxKind.TrailBlade).Sword().Cancel(20);

            low = new MoveDef("runner.low", "Ankle Cut", 32)
                .Key(10, new Pose().Dual().Hip(-.04f, -.30f, -8f).Chest(-22f).Head(14f).Feet(.31f, -.27f)
                    .HandF(-.23f, .74f).Blade(151f).HandN(.06f, .69f).BladeN(7f), Ease.OutQuad)
                .Key(15, Slice(), Ease.OutExpo).Key(19, Slice()).Key(32, Ready(), Ease.InOutQuad)
                .Travel(2, 15, .28f).Travel(16, 20, .08f).Travel(22, 30, -.43f)
                .Hit(15, 19, Near, 4, HitLevel.Low, new Vector2(.5f, 2.6f), stun: 18, hitstop: 4, shake: .08f, knockdown: true, otg: true, radius: .07f)
                .Vector(StrikeVector.Low).Fx(14, 19, FxKind.TrailBladeN).Sword();

            rise = new MoveDef("runner.rise", "Sky Hook", 35)
                .Key(10, new Pose().Dual().Hip(-.04f, -.27f, -4f).Chest(-21f).Head(13f).Feet(.32f, -.28f)
                    .HandF(-.12f, .68f).Blade(222f).HandN(.3f, .98f).BladeN(50f), Ease.OutQuad)
                .Key(15, Up(.59f, 1.13f, 22f), Ease.OutExpo).Key(17, Up(.59f, 1.13f, 22f))
                .Key(20, Up(.35f, 1.46f, 67f), Ease.InCubic).Key(35, Ready(), Ease.InOutQuad)
                .Travel(11, 15, .39f).Travel(16, 19, .12f).Travel(20, 23, .23f).Travel(25, 33, -.70f)
                .Hit(15, 20, Far, 6, HitLevel.Mid, new Vector2(.5f, 5.2f), stun: 24, hitstop: 5, shake: .14f, launch: true, heavy: true, radius: .08f)
                .Vector(StrikeVector.Upward).Fx(14, 20, FxKind.TrailBlade).Sword();

            // He can be caught on the way in and throughout recovery, even at the wall.
            slip = new MoveDef("runner.slip", "Return Step", 44)
                .Key(8, new Pose().Dual().Hip(-.12f, -.21f, 5f).Chest(6f).Head(-6f).Feet(.18f, -.38f)
                    .HandF(-.24f, .84f).Blade(148f).HandN(.37f, .9f).BladeN(8f), Ease.OutQuad)
                .Key(18, DrawBack()).Key(23, DrawBack())
                .Key(27, Point(), Ease.OutExpo).Key(32, Point()).Key(44, Ready(), Ease.InOutQuad)
                .Travel(3, 8, -.47f).Travel(10, 16, .45f).Travel(22, 27, .22f).Travel(35, 42, -.11f)
                .Invuln(4, 7)
                .Hit(27, 32, Far, 4, HitLevel.Mid, new Vector2(.8f, .6f), stun: 18, hitstop: 4, shake: .08f, radius: .08f)
                .Vector(StrikeVector.Thrust).Fx(4, 8, FxKind.AfterImage).Fx(26, 32, FxKind.TrailBlade).Sword();

            kick = new MoveDef("runner.kick", "Gate Kick", 31)
                .Key(10, new Pose().Dual().Hip(0f, -.06f, 8f).Chest(8f).LegN(100f, -120f, 15f).FootF(-.2f, .13f)
                    .HandF(-.12f, .94f).Blade(174f).HandN(.22f, 1.12f).BladeN(46f))
                .Key(15, Push(), Ease.OutExpo).Key(19, Push()).Key(31, Ready(), Ease.InOutQuad)
                .Travel(1, 5, .20f).Travel(11, 15, .13f).Travel(21, 28, -.41f)
                .Hit(15, 19, Boot, 3, HitLevel.Mid, new Vector2(3.4f, .5f), stun: 14, hitstop: 4, shake: .08f, radius: .11f)
                .Vector(StrikeVector.Thrust).Fx(14, 19, FxKind.TrailFootN);

            guard = new MoveDef("runner.guard", "Crossed Steel", 28)
                .Key(10, Crossed()).Key(20, Crossed()).Key(28, Ready(), Ease.InOutQuad)
                .Fx(7, 7, FxKind.Glint).Sword();
            guard.counterFrom = 11;
            guard.counterTo = 19;
            guard.counterFrontOnly = guard.counterLightOnly = true;
            guard.counterAnswer = stab;
            cut.chain[Btn.K] = burst;
            stab.chain[Btn.S] = cut;
        }

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (air) return null;
            switch (b)
            {
                case Btn.P: return dy < 0 || fwd > 0 ? low : stab;
                case Btn.K: return fwd > 0 && dy < 0 ? kick : fwd < 0 ? slip : burst;
                case Btn.S:
                    if (dy > 0) return rise;
                    if (dy < 0) return low;
                    return fwd > 0 ? stab : fwd < 0 ? guard : cut;
                default: return null;
            }
        }

        public override IEnumerable<MoveDef> Own => new[] { cut, burst, stab, low, rise, slip, kick, guard };

        internal override AttackPattern[] Book(AiTuning t) => new[]
        {
            new AttackPattern("cross", new AiTuning.PatternBand(4f, 1.4f, 48), new PatternStep(Btn.K)),
            new AttackPattern("cut", new AiTuning.PatternBand(3f, 1.35f, 40), new PatternStep(Btn.S), AttackPatterns.Link(Btn.K, PatternResult.Hit)),
            new AttackPattern("needle", new AiTuning.PatternBand(2.5f, 1.75f, 62), new PatternStep(Btn.P), AttackPatterns.Link(Btn.S, PatternResult.Hit)),
            new AttackPattern("return", new AiTuning.PatternBand(3f, 1.45f, 105), new PatternStep(Btn.K, -1)),
            new AttackPattern("low", t.low, new PatternStep(Btn.S, vertical: -1)),
            new AttackPattern("boot", new AiTuning.PatternBand(6f, 1.25f, 85), new PatternStep(Btn.K, 1, -1, gate: PatternGate.Guarding)),
            // a guarded cut is followed by the boot, and so is anyone who stands right against him
            new AttackPattern("cut boot", new AiTuning.PatternBand(1.5f, 1.35f, 110), new PatternStep(Btn.S), new PatternStep(Btn.K, 1, -1, after: PatternResult.Block)),
            new AttackPattern("boot off", new AiTuning.PatternBand(1.2f, 1.1f, 120), new PatternStep(Btn.K, 1, -1)),
            new AttackPattern("guard", new AiTuning.PatternBand(1.5f, 1.35f, 125), new PatternStep(Btn.S, -1)),
            new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
            new AttackPattern("punish", t.opening, new PatternStep(Btn.K, gate: PatternGate.Recovering)),
            new AttackPattern("punish cut", t.opening, new PatternStep(Btn.S, gate: PatternGate.Recovering)),
            new AttackPattern("wake", t.wake, new PatternStep(Btn.P, gate: PatternGate.Down)),
            new AttackPattern("wake cross", t.wake, new PatternStep(Btn.K, gate: PatternGate.Down)),
        };
    }
}
