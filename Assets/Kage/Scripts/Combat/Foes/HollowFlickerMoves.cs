using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>The Flicker commits to the whole burst. A second glint warns that the low pause is a feint.</summary>
    public sealed class HollowFlickerMoves : FoeMoves
    {
        public readonly MoveDef pair, echo, stab, lunge, low, kick, step, rise;

        /// <summary>Chest to chest (<see cref="CloseString"/>): the point at his eyes, the other blade at his shins and the heel to finish; or the heel first and both blades behind it.</summary>
        public readonly MoveDef stitches, heelAndTwo;
        public const string Stitches = "flicker.stitches", HeelAndTwo = "flicker.heelAndTwo", ShoveId = "flicker.kick";

        static readonly HitPoint[] Near = { HitPoint.BladeN };
        static readonly HitPoint[] Far = { HitPoint.Blade };
        static readonly HitPoint[] Boot = { HitPoint.FootN };

        static Pose Watch() => new Pose().Dual().Hip(0f, -.16f, -8f).Chest(-17f).Head(12f).Feet(.34f, -.32f)
            .HandF(-.18f, .68f).Blade(202f).HandN(.44f, .91f).BladeN(8f);
        static Pose Wait() => Watch().HandF(-.22f, .78f).Blade(170f).HandN(.26f, 1.04f).BladeN(67f);
        static Pose Lead(float x, float y, float angle) => new Pose().Dual().Hip(.14f, -.12f, -12f).Chest(-26f).Head(14f).Feet(.38f, -.22f)
            .HandF(-.18f, .68f).Blade(169f).HandN(x, y).BladeN(angle);
        static Pose Cross(float x, float y, float angle) => new Pose().Dual().Hip(.12f, -.13f, -12f).Chest(-22f).Head(12f).Feet(.36f, -.24f)
            .HandF(x, y).Blade(angle).HandN(-.22f, .93f).BladeN(154f);
        static Pose Coil() => new Pose().Dual().Hip(-.04f, -.27f, -4f).Chest(-21f).Head(13f).Feet(.32f, -.28f)
            .HandF(-.12f, .68f).Blade(222f).HandN(.3f, .98f).BladeN(50f);
        static Pose Up(float x, float y, float angle) => new Pose().Dual().Hip(.12f, -.11f, -10f).Chest(-17f).Head(8f).Feet(.37f, -.26f)
            .HandF(x, y).Blade(angle).HandN(.04f, 1f).BladeN(150f);
        static Pose DrawBack() => Watch().Hip(-.06f, -.16f, -5f).HandF(.06f, 1.12f).Blade(86f).HandN(.27f, 1.02f).BladeN(105f);
        static Pose Point() => new Pose().Dual().Hip(.11f, -.16f, -10f).Chest(-18f).Head(14f).Feet(.42f, -.24f)
            .HandF(.56f, 1.02f).Blade(2f).HandN(-.22f, .84f).BladeN(169f);
        static Pose Slice() => new Pose().Dual().Hip(.1f, -.4f, -12f).Chest(-34f).Head(20f).Feet(.36f, -.29f)
            .HandF(-.2f, .73f).Blade(155f).HandN(.56f, .74f).BladeN(-19f);
        static Pose Push() => new Pose().Dual().Hip(.30f, -.04f, 12f).Chest(16f).Head(-8f).LegN(93f, -4f, 8f).FootF(-.08f, .13f)
            .HandF(-.15f, .93f).Blade(195f).HandN(.2f, 1.13f).BladeN(80f);

        // The twin family's first two Fangs, each with just the blade that comes through.
        static MoveDef Opening(MoveDef m, int a, int b) => m
            .Key(4, Wait()).Key(a - 2, Wait())
            .Key(a, Lead(.55f, 1f, 3f), Ease.OutExpo).Key(a + 2, Lead(.55f, 1f, 3f))
            .Key(a + 4, Lead(.54f, .92f, -13f), Ease.InCubic)
            .Key(b - 3, Watch().HandF(-.24f, 1.12f).Blade(145f).BladeN(81f), Ease.InOutQuad)
            .Key(b, Cross(.61f, .95f, 5f), Ease.OutExpo).Key(b + 2, Cross(.61f, .95f, 5f))
            .Key(b + 4, Cross(.44f, .93f, -15f), Ease.InCubic)
            .Travel(2, a, .25f).Travel(b - 3, b, .07f)
            .Hit(a, a + 4, Near, 4, HitLevel.Mid, new Vector2(.7f, 0f), stun: 12, hitstop: 3, shake: .04f, radius: .07f)
            .Hit(b, b + 4, Far, 4, HitLevel.Mid, new Vector2(.7f, 0f), stun: 12, hitstop: 3, shake: .04f, radius: .07f)
            .Fx(a - 1, a + 4, FxKind.TrailBladeN).Fx(b - 1, b + 4, FxKind.TrailBlade).Sword();

        public HollowFlickerMoves(MoveSet family) : base(family)
        {
            pair = Opening(new MoveDef("flicker.pair", "Split Second", 51), 15, 25)
                .Key(36, Cross(.44f, .93f, -15f)).Key(51, Watch(), Ease.InOutQuad)
                .Travel(39, 47, -.05f).Fx(4, 4, FxKind.Glint);

            echo = Opening(new MoveDef("flicker.echo", "Third Echo", 70), 15, 25)
                .Key(32, Coil(), Ease.InOutQuad).Key(40, Coil())
                .Key(43, Up(.61f, 1.13f, 22f), Ease.OutExpo).Key(45, Up(.61f, 1.13f, 22f))
                .Key(47, Up(.35f, 1.46f, 67f), Ease.InCubic).Key(54, Up(.35f, 1.46f, 67f))
                .Key(70, Watch(), Ease.InOutQuad)
                .Travel(40, 43, .37f).Travel(44, 47, .11f).Travel(54, 66, -.46f)
                .Hit(43, 47, Far, 4, HitLevel.Mid, new Vector2(.5f, 1.6f), stun: 14, hitstop: 3, shake: .05f, radius: .07f)
                .Vector(StrikeVector.Upward).Fx(6, 6, FxKind.Glint).Fx(35, 35, FxKind.Glint).Fx(42, 47, FxKind.TrailBlade);

            stab = new MoveDef("flicker.stab", "Pinprick", 29)
                .Key(7, DrawBack()).Key(12, DrawBack())
                .Key(15, Point(), Ease.OutExpo).Key(19, Point()).Key(29, Watch(), Ease.InOutQuad)
                .Travel(10, 15, .25f).Travel(22, 28, -.11f)
                .Hit(15, 19, Far, 6, HitLevel.High, new Vector2(1.1f, .2f), stun: 14, hitstop: 4, shake: .06f, radius: .07f)
                .Vector(StrikeVector.Thrust).Fx(14, 19, FxKind.TrailBlade).Sword();

            // Forward S uses the same point from further out. The glint marks the extra wait.
            lunge = new MoveDef("flicker.lunge", "Needle Rush", 34)
                .Key(6, DrawBack()).Key(12, DrawBack())
                .Key(15, Point(), Ease.OutExpo).Key(20, Point()).Key(34, Watch(), Ease.InOutQuad)
                .Travel(11, 15, .45f).Travel(23, 32, -.24f)
                .Hit(15, 20, Far, 7, HitLevel.Mid, new Vector2(.8f, .6f), stun: 18, hitstop: 4, shake: .08f, radius: .08f)
                .Vector(StrikeVector.Thrust).Fx(7, 7, FxKind.Glint).Fx(11, 15, FxKind.AfterImage)
                .Fx(14, 20, FxKind.TrailBlade).Sword();

            low = new MoveDef("flicker.low", "Sever", 32)
                .Key(10, Coil().HandF(-.23f, .74f).Blade(151f).HandN(.06f, .69f).BladeN(7f))
                .Key(15, Slice(), Ease.OutExpo).Key(19, Slice()).Key(32, Watch(), Ease.InOutQuad)
                .Travel(2, 15, .27f).Travel(16, 20, .08f).Travel(22, 30, -.42f)
                .Hit(15, 19, Near, 5, HitLevel.Low, new Vector2(.5f, 2.6f), stun: 18, hitstop: 4, shake: .08f, knockdown: true, otg: true, radius: .07f)
                .Vector(StrikeVector.Low).Fx(14, 19, FxKind.TrailBladeN).Sword();

            kick = new MoveDef("flicker.kick", "Hollow Heel", 31)
                .Key(10, Watch().Hip(0f, -.06f, 8f).Chest(8f).LegN(100f, -120f, 15f).FootF(-.2f, .13f)
                    .HandF(-.12f, .94f).Blade(174f).HandN(.22f, 1.12f).BladeN(46f))
                .Key(15, Push(), Ease.OutExpo).Key(19, Push()).Key(31, Watch(), Ease.InOutQuad)
                .Travel(1, 5, .19f).Travel(11, 15, .13f).Travel(21, 28, -.40f)
                .Hit(15, 19, Boot, 4, HitLevel.Mid, new Vector2(3.4f, .5f), stun: 14, hitstop: 4, shake: .08f, radius: .11f)
                .Vector(StrikeVector.Thrust).Fx(14, 19, FxKind.TrailFootN);

            // Only the retreat evades. It hangs back for a beat, then steps into the point.
            step = new MoveDef("flicker.step", "Flicker Step", 45)
                .Key(8, Watch().Hip(-.12f, -.21f, 5f).Chest(6f).Feet(.18f, -.38f).Blade(148f))
                .Key(19, DrawBack()).Key(24, DrawBack())
                .Key(27, Point(), Ease.OutExpo).Key(32, Point()).Key(45, Watch(), Ease.InOutQuad)
                .Travel(3, 8, -.45f).Travel(13, 18, .43f).Travel(22, 27, .23f).Travel(36, 43, -.12f)
                .Invuln(4, 7).Fx(4, 8, FxKind.AfterImage).Fx(19, 19, FxKind.Glint)
                .Hit(27, 32, Far, 6, HitLevel.Mid, new Vector2(.8f, .6f), stun: 18, hitstop: 4, shake: .08f, radius: .08f)
                .Vector(StrikeVector.Thrust).Fx(26, 32, FxKind.TrailBlade).Sword();

            rise = new MoveDef("flicker.rise", "Rising Splinter", 36)
                .Key(11, Coil()).Key(15, Up(.61f, 1.13f, 22f), Ease.OutExpo).Key(17, Up(.61f, 1.13f, 22f))
                .Key(20, Up(.35f, 1.46f, 67f), Ease.InCubic).Key(36, Watch(), Ease.InOutQuad)
                .Travel(11, 15, .37f).Travel(16, 19, .11f).Travel(20, 23, .22f).Travel(26, 34, -.66f)
                .Hit(15, 20, Far, 8, HitLevel.Mid, new Vector2(.5f, 5.2f), stun: 24, hitstop: 5, shake: .14f, launch: true, heavy: true, radius: .08f)
                .Vector(StrikeVector.Upward).Fx(14, 20, FxKind.TrailBlade).Sword();

            stitches = CloseString.Make(Stitches, "Stitches", 77, new(stab, 16, 2, .12f), new(low, 34, 2, .10f), new(kick, 54, 5, .14f));
            heelAndTwo = CloseString.Make(HeelAndTwo, "Heel and Two", 76, new(kick, 16, 2, .20f), new(pair, 35, 2, .12f), new(pair, 51, 5, .08f, window: 1));
        }

        public override MoveDef Ability(string abilityId) => abilityId == ShoveId ? kick : CloseString.Find(abilityId, stitches, heelAndTwo);

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (air) return null;
            switch (b)
            {
                case Btn.P: return dy < 0 || fwd > 0 ? low : stab;
                case Btn.K:
                    if (dy < 0) return fwd > 0 ? kick : low;
                    return fwd != 0 ? step : echo;
                case Btn.S:
                    if (dy > 0) return rise;
                    if (dy < 0) return low;
                    return fwd > 0 ? lunge : pair;
                default: return null;
            }
        }

        public override IEnumerable<MoveDef> Own => new[] { pair, echo, stab, lunge, low, kick, step, rise };

        internal override AttackPattern[] Book(AiTuning t) => new[]
        {
            new AttackPattern("pair", new AiTuning.PatternBand(4f, 1.43f, 69), new PatternStep(Btn.S)),
            new AttackPattern("echo", new AiTuning.PatternBand(4.5f, 1.45f, 95), new PatternStep(Btn.K)),
            new AttackPattern("pin", new AiTuning.PatternBand(2f, 1.35f, 60), new PatternStep(Btn.P)),
            new AttackPattern("rush", new AiTuning.PatternBand(2f, 1.75f, 80), new PatternStep(Btn.S, 1)),
            new AttackPattern("step", new AiTuning.PatternBand(3f, 1.45f, 90), new PatternStep(Btn.K, -1)),
            new AttackPattern("low", t.low, new PatternStep(Btn.S, vertical: -1)),
            new AttackPattern("heel", new AiTuning.PatternBand(6f, 1.3f, 75), new PatternStep(Btn.K, 1, -1, gate: PatternGate.Guarding)),
            // stabs that were guarded are followed by the heel, and so is anyone who stands right against it
            new AttackPattern("pair heel", new AiTuning.PatternBand(1.5f, 1.4f, 110), new PatternStep(Btn.S), new PatternStep(Btn.K, 1, -1, after: PatternResult.Block)),
            new AttackPattern("heel off", new AiTuning.PatternBand(1f, 1f, 130), new PatternStep(Btn.K, 1, -1)),
            new AttackPattern("rise", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
            new AttackPattern("punish pair", t.opening, new PatternStep(Btn.S, gate: PatternGate.Recovering)),
            new AttackPattern("punish echo", t.opening, new PatternStep(Btn.K, gate: PatternGate.Recovering)),
            new AttackPattern("wake step", t.wake, new PatternStep(Btn.K, -1, gate: PatternGate.Down)),
            new AttackPattern("wake pin", t.wake, new PatternStep(Btn.P, gate: PatternGate.Down)),
        };
    }
}
