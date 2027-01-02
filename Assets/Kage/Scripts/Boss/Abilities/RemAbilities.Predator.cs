using UnityEngine;
using static Kage.CorruptedRemMoves;

namespace Kage
{
    /// <summary>
    /// Phase I, The Hollow Predator: fists, elbows, knees and heels, all of them close, and a left hand that reaches further than an arm does. Nearly all of it is pale and can be parried, blow by blow. Who waits
    /// behind his guard is taken by the throat (<see cref="ChokeSlam"/>) or by the legs (<see cref="Takedown"/>): those two are magenta, and broken like any throw. Who mashes strikes at where he was
    /// (<see cref="BackflipUpper"/>, <see cref="PhantomStep"/>).
    /// </summary>
    public static partial class RemAbilities
    {
        static Pose Rests => Stands();

        // ================================================================ the claw
        /// <summary>Void Claw Rend: across him from behind, and back down. What he begins most of his strings with.</summary>
        static MoveDef Rends() => new MoveDef(ClawRend, "Void Claw Rend", 56)
            .Key(8, Hands(Coiled(), -.46f, 1.10f, .10f, .92f), Ease.OutQuad).Key(11, Hands(Coiled(), -.50f, 1.12f, .10f, .92f))
            .Key(13, Claw(Driven(), .66f, 1.25f), Ease.OutExpo).Key(18, Claw(Driven().Chest(-30f), .50f, .86f)).Key(25, Hands(Tall(), .10f, 1.84f, -.14f, .96f), Ease.InOutQuad)
            .Key(28, Claw(Driven(), .66f, 1.05f), Ease.OutExpo).Key(33, Claw(Deep(), .56f, .56f)).Key(44, Claw(Deep(), .52f, .56f)).Key(56, Rests, Ease.InOutQuad)
            .Travel(6, 13, .35f).Travel(20, 28, .40f)
            .Rend(13, 16, HitLevel.Mid, 7, 1.55f, 1.25f, last: false, stun: 16).Rend(28, 32, HitLevel.Mid, 8, 1.75f, 1.05f, RemWay.Down, posture: 1.4f)
            .Gust(13, new Vector2(8f, 1f), .16f).Gust(28, new Vector2(7f, -5f), .2f);

        /// <summary>Predator Quad Flurry: three with the fists, and then he stands dead still with the claw behind him. The fourth comes when one has stopped waiting for it.</summary>
        static MoveDef FourOfThem() => new MoveDef(QuadFlurry, "Predator Quad Flurry", 88)
            .Key(6, Hands(Coiled(), -.10f, 1.24f, -.16f, 1.22f), Ease.OutQuad).Key(10, Fist(Driven(), .72f, 1.35f), Ease.OutExpo).Key(15, Hands(Driven(), -.06f, 1.22f, .10f, 1.24f))
            .Key(19, Hands(Driven().Chest(-6f), .62f, 1.20f, -.10f, 1.18f), Ease.OutExpo).Key(24, Hands(Coiled(), .04f, 1.22f, -.16f, 1.24f)).Key(28, Fist(Driven().Head(4f), .72f, 1.50f), Ease.OutExpo)
            .Key(36, Hands(Deep().Chest(12f), -.50f, 1.06f, .20f, .90f), Ease.OutQuad).Key(47, Hands(Deep().Chest(14f), -.54f, 1.08f, .20f, .90f))
            .Key(50, Claw(Driven(), .66f, 1.20f), Ease.OutExpo).Key(56, Claw(Driven().Chest(-28f), .60f, 1.00f)).Key(72, Claw(Deep(), .48f, .70f), Ease.InOutQuad).Key(88, Rests, Ease.InOutQuad)
            .Travel(4, 10, .25f).Travel(13, 19, .15f).Travel(22, 28, .15f).Travel(40, 50, .45f)
            .Blow(10, 12, HitLevel.Mid, 4, .90f, 1.35f, RemWay.Thrust, last: false, push: .3f).Blow(19, 21, HitLevel.Mid, 4, .80f, 1.24f, RemWay.Thrust, last: false, push: .3f).Blow(28, 30, HitLevel.High, 4, .80f, 1.44f, RemWay.Thrust, last: false, push: .4f, stun: 14)
            .Rend(50, 54, HitLevel.Mid, 10, 1.80f, 1.20f, posture: 1.6f, push: 3.2f)
            .Gust(50, new Vector2(10f, 1f), .2f);

        // ================================================================ against his guard, and inside it
        /// <summary>Bone-Break Elbow Rush: two elbows and a fist from below. Guarded, it costs more guard than anything of his that can be.</summary>
        static MoveDef Elbows() => new MoveDef(ElbowRush, "Bone-Break Elbow Rush", 78)
            .Key(8, Hands(Coiled(), .10f, 1.20f, -.30f, 1.30f), Ease.OutQuad).Key(12, Hands(Driven().Chest(-28f), -.04f, 1.10f, .44f, 1.34f), Ease.OutExpo).Key(18, Hands(Coiled(), -.24f, 1.34f, .20f, 1.18f))
            .Key(25, Hands(Driven().Chest(-16f), .44f, 1.48f, -.10f, 1.16f), Ease.OutExpo).Key(31, Hands(Coiled(), .20f, 1.30f, -.14f, 1.04f)).Key(39, Hands(Deep().Chest(-34f), .16f, 1.06f, -.20f, .56f), Ease.InOutQuad)
            .Key(44, Fist(Tall().Chest(12f).Head(-12f), .60f, 1.70f), Ease.OutExpo).Key(52, Fist(Tall().Chest(14f).Head(-12f), .50f, 1.80f)).Key(78, Rests, Ease.InOutQuad)
            .Travel(4, 12, .65f).Travel(17, 25, .35f).Travel(35, 44, .35f).NoNearer(4, 44, .50f)
            .Blow(12, 15, HitLevel.Mid, 6, .58f, 1.18f, last: false, posture: 1.9f, push: .4f, radius: .16f).Blow(25, 28, HitLevel.High, 6, .58f, 1.38f, RemWay.Down, last: false, posture: 1.9f, push: .3f, radius: .16f, stun: 13)
            .Blow(44, 48, HitLevel.High, 11, .58f, 1.52f, RemWay.Up, launch: true, posture: 2.0f, push: 1.2f, radius: .16f)
            .Gust(44, new Vector2(2f, 10f), .2f);

        /// <summary>Knee and Jaw Execution: a fist in the ribs, a knee where that has bent him, and he sinks under him and comes up through his jaw.</summary>
        static MoveDef KneeAndJaw() => new MoveDef(KneeExecution, "Knee and Jaw Execution", 82)
            .Key(5, Hands(Coiled(), .06f, 1.20f, -.18f, 1.10f), Ease.OutQuad).Key(9, Fist(Driven(), .72f, 1.15f), Ease.OutExpo).Key(16, Hands(Coiled(), .34f, 1.34f, .36f, 1.34f))
            .Key(24, Hands(Tall().Hip(.14f, .04f, 8f), .20f, 1.10f, .22f, 1.12f).LegN(106f, -118f, 12f), Ease.OutExpo).Key(29, Hands(Tall().Hip(.14f, .04f, 8f), .20f, 1.10f, .22f, 1.12f).LegN(100f, -116f, 12f))
            .Key(36, Hands(Deep().Hip(.06f, -.50f, -8f), .16f, .90f, -.10f, .46f), Ease.OutQuad).Key(42, Hands(Deep().Hip(.06f, -.52f, -8f), .16f, .90f, -.12f, .44f))
            .Key(46, Fist(Tall().Chest(14f).Head(-14f), .58f, 1.80f), Ease.OutExpo).Key(56, Fist(Tall().Chest(15f).Head(-14f), .46f, 1.86f)).Key(82, Rests, Ease.InOutQuad)
            .Travel(3, 9, .25f).Travel(16, 24, .30f).Travel(38, 46, .20f).NoNearer(3, 46, .45f)
            .Blow(9, 12, HitLevel.Mid, 5, .85f, 1.15f, RemWay.Thrust, last: false, push: .2f).Blow(24, 27, HitLevel.Mid, 7, .62f, 1.05f, RemWay.Up, last: false, posture: 1.4f, push: .3f, radius: .17f, stun: 14)
            .Blow(46, 50, HitLevel.High, 11, .60f, 1.56f, RemWay.Up, launch: true, posture: 1.6f, push: 1.0f, radius: .17f)
            .Gust(46, new Vector2(1f, 11f), .2f);

        /// <summary>Skull-Crack: his forehead. Light blows do not stop him on the way to it, and it throws Kage off him.</summary>
        static MoveDef Skull() => new MoveDef(Headbutt, "Skull-Crack", 46)
            .Key(5, Hands(Coiled().Head(-22f), .30f, 1.30f, .30f, 1.28f), Ease.OutQuad).Key(9, Hands(Coiled().Head(-26f), .26f, 1.30f, .26f, 1.28f))
            .Key(11, Hands(Driven().Chest(-34f).Head(30f), -.20f, 1.06f, -.22f, 1.04f), Ease.OutExpo).Key(20, Hands(Driven().Chest(-32f).Head(26f), -.20f, 1.06f, -.22f, 1.04f)).Key(46, Rests, Ease.InOutQuad)
            .Travel(4, 11, .30f).Armour(3, 10)
            .Blow(11, 14, HitLevel.High, 5, .48f, 1.42f, RemWay.Thrust, posture: 2.0f, push: PushAway.Shove, radius: .18f, stun: PushAway.Stun)
            .Gust(11, new Vector2(9f, 0f), .16f);

        // ================================================================ the legs
        /// <summary>Predatory Flying Knee: out of four metres, and a fist as he lands.</summary>
        static MoveDef KneeFromFarOff() => new MoveDef(FlyingKnee, "Predatory Flying Knee", 74)
            .Key(7, Hands(Fours(), .30f, .30f, .10f, .30f), Ease.OutQuad).Key(9, Hands(Fours(), .30f, .28f, .10f, .28f))
            .Key(18, Hands(P().Hip(.16f, .10f, -8f).Chest(-6f).Head(4f), -.10f, 1.24f, .30f, 1.30f).LegN(98f, -118f, 10f).LegF(-20f, -40f), Ease.OutQuad).Key(25, Hands(P().Hip(.16f, .08f, -8f).Chest(-6f).Head(4f), -.10f, 1.24f, .30f, 1.30f).LegN(96f, -118f, 10f).LegF(-20f, -40f))
            .Key(33, Hands(Deep(), .04f, 1.00f, -.26f, 1.06f), Ease.InQuad).Key(42, Fist(Driven(), .72f, 1.45f), Ease.OutExpo).Key(50, Fist(Driven(), .68f, 1.40f)).Key(74, Rests, Ease.InOutQuad)
            .Floats((9, 0f), (16, .40f), (26, 0f)).Travel(9, 20, 2.50f).NoNearer(9, 26, .55f).Travel(34, 42, .35f)
            .Blow(20, 25, HitLevel.Mid, 9, .62f, 1.20f, RemWay.Thrust, last: false, posture: 1.5f, push: 1.2f, radius: .18f, stun: 14).Blow(42, 45, HitLevel.High, 7, .75f, 1.38f, RemWay.Thrust, posture: 1.2f)
            .Fx(9, 9, FxKind.Dust).Gust(10, new Vector2(12f, 2f), .24f);

        /// <summary>Spider Sweep: down on one hand, and the leg goes round along the deck: a guard held high does not see it. Then over his hands, and the other heel comes from above his own head.</summary>
        static MoveDef Spider() => new MoveDef(SpiderSweep, "Spider Sweep", 76)
            .Key(8, Hands(Fours(), .20f, .16f, -.20f, .30f), Ease.OutQuad).Key(13, Hands(Fours(), .22f, .14f, -.20f, .28f))
            .Key(16, Hands(Fours().FootN(.90f, .10f), .16f, .14f, -.30f, .40f), Ease.OutExpo).Key(23, Hands(Fours().FootN(.70f, .12f), .16f, .14f, -.30f, .40f))
            .Key(34, Hands(P().Hip(-.04f, -.10f, 96f).Chest(40f).Head(-20f), .10f, .12f, -.10f, .12f).LegN(60f, -40f).LegF(20f, -60f), Ease.InOutQuad)
            .Key(42, Hands(P().Hip(.02f, -.06f, 60f).Chest(30f).Head(-16f), .04f, .30f, -.20f, .30f).LegN(150f, -8f, 20f).LegF(30f, -70f), Ease.OutExpo).Key(50, Hands(Deep(), .10f, .60f, -.20f, .60f)).Key(76, Rests, Ease.InOutQuad)
            .Travel(8, 16, .45f).Travel(30, 42, .35f)
            .Blow(16, 20, HitLevel.Low, 7, 1.06f, .18f, last: false, push: .5f, radius: .13f, stun: 17).Blow(42, 47, HitLevel.High, 10, .96f, 1.58f, RemWay.Down, down: true, posture: 1.5f, radius: .17f)
            .Fx(8, 8, FxKind.Dust).Fx(16, 16, FxKind.Dust).Gust(42, new Vector2(5f, -7f), .2f);

        /// <summary>Crescent Whip Chain: shin, body, head, body, and then he stands on one leg and looks at him. The last is the one that hurts.</summary>
        static MoveDef FiveKicks()
        {
            Pose Leg(float thigh, float shin) => Hands(Leaning(), -.10f, 1.20f, .16f, 1.24f).LegN(thigh, shin, 24f);
            return new MoveDef(MmaChain, "Crescent Whip Chain", 112)
                .Key(7, Hands(Coiled(), -.06f, 1.20f, .14f, 1.20f), Ease.OutQuad).Key(12, Leg(44f, -14f), Ease.OutExpo).Key(18, Hands(Coiled(), .04f, 1.20f, .10f, 1.22f))
                .Key(25, Leg(82f, -8f), Ease.OutExpo).Key(31, Hands(Coiled(), .10f, 1.22f, .00f, 1.20f)).Key(39, Leg(118f, -6f), Ease.OutExpo).Key(46, Hands(Coiled(), -.04f, 1.22f, .12f, 1.20f))
                .Key(55, Leg(90f, -2f), Ease.OutExpo).Key(64, Hands(Tall(), -.20f, 1.06f, .20f, 1.06f).LegN(88f, -112f, 10f), Ease.OutQuad).Key(74, Hands(Tall(), -.22f, 1.06f, .20f, 1.06f).LegN(90f, -114f, 10f))
                .Key(78, Leg(116f, -4f), Ease.OutExpo).Key(86, Leg(104f, -12f)).Key(112, Rests, Ease.InOutQuad)
                .Travel(5, 12, .30f).Travel(17, 25, .25f).Travel(31, 39, .25f).Travel(47, 55, .35f).Travel(68, 78, .40f)
                .Blow(12, 14, HitLevel.Low, 4, .95f, .40f, last: false, push: .2f).Blow(25, 27, HitLevel.Mid, 5, 1.00f, 1.00f, last: false, push: .3f, stun: 16).Blow(39, 42, HitLevel.High, 6, 1.00f, 1.60f, last: false, push: .3f, radius: .15f, stun: 17)
                .Blow(55, 58, HitLevel.Mid, 6, 1.00f, 1.16f, RemWay.Thrust, last: false, push: .6f, radius: .15f, stun: 14).Blow(78, 83, HitLevel.High, 10, 1.05f, 1.50f, down: true, posture: 1.6f, push: 3.4f, radius: .17f)
                .Gust(39, new Vector2(4f, 5f), .16f).Gust(78, new Vector2(9f, 2f), .22f);
        }

        /// <summary>Feral Flip Crush: over himself, and the heel comes down on whatever he guards with. It breaks the deck.</summary>
        static MoveDef HeelFromAbove() => new MoveDef(FlipCrush, "Feral Flip Crush", 70)
            .Key(10, Hands(Fours(), .24f, .36f, .06f, .36f), Ease.OutQuad).Key(12, Hands(Fours(), .24f, .34f, .06f, .34f))
            .Key(22, Hands(P().Hip(0f, .20f, 150f).Chest(20f).Head(-10f), .20f, 1.20f, -.20f, 1.20f).LegN(70f, -60f).LegF(30f, -80f), Ease.OutQuad)
            .Key(32, Hands(Leaning().Hip(0f, .06f, 20f), -.20f, 1.30f, -.30f, 1.20f).LegN(108f, -6f, 30f), Ease.InCubic).Key(37, Hands(Deep().FootN(.90f, .06f), -.20f, 1.00f, -.30f, 1.00f), Ease.OutExpo).Key(54, Hands(Deep().FootN(.88f, .06f), -.20f, .96f, -.30f, .96f)).Key(70, Rests, Ease.InOutQuad)
            .Floats((12, 0f), (23, 1.15f), (32, 0f)).Travel(12, 30, 1.80f).NoNearer(14, 32, .70f).NoPush(12, 36)
            .Blow(32, 37, HitLevel.Overhead, 13, .95f, .55f, RemWay.Down, down: true, posture: 2.6f, push: 2.2f, radius: .20f)
            .Mark(34, RemCues.CrushDeck).Fx(12, 12, FxKind.Dust).Gust(32, new Vector2(2f, -12f), .22f);

        // ================================================================ where he was
        /// <summary>Uncanny Backflip Upper: under the blow and away over his hands, down on all fours, and up again through Kage's jaw before that one's flurry has ended.</summary>
        static MoveDef AwayAndBack() => new MoveDef(BackflipUpper, "Uncanny Backflip Upper", 86)
            .Key(4, Hands(Deep().Chest(20f), -.10f, .60f, -.20f, .50f), Ease.OutExpo).Key(12, Hands(P().Hip(-.06f, .20f, 170f).Chest(20f).Head(-20f), -.20f, 1.60f, .10f, 1.60f).LegN(60f, -40f).LegF(50f, -50f), Ease.Linear)
            .Key(22, Hands(Fours(), .30f, .12f, .10f, .12f), Ease.InQuad).Key(44, Hands(Fours().Hip(-.14f, -.56f, -34f), .26f, .12f, .06f, .12f), Ease.InOutQuad)
            .Key(48, Hands(Tall().Hip(.14f, .06f, -4f).Chest(12f).Head(-16f), .56f, 1.86f, -.16f, .90f), Ease.OutExpo).Key(58, Hands(Tall().Chest(15f).Head(-16f), .44f, 1.90f, -.16f, .90f)).Key(86, Rests, Ease.InOutQuad)
            .Floats((4, 0f), (12, .80f), (20, 0f)).Travel(4, 20, -1.40f).Travel(38, 48, 2.00f).NoNearer(38, 48, .60f)
            .Invuln(2, 22).NoPush(2, 24).Armour(38, 47)
            .Rend(48, 52, HitLevel.High, 12, 1.25f, 1.75f, RemWay.Up, launch: true, posture: 1.6f, push: 1.0f, radius: .18f)
            .Mark(3, RemCues.FlipsAway).Fx(22, 22, FxKind.Dust).Gust(48, new Vector2(3f, 11f), .22f);

        /// <summary>
        /// Stalking Phantom Step: he tips over as if somebody had let go of him, and it is dead quiet. Then he is through Kage and crouches behind him, and his head comes up before the rest. A guard that turns is in
        /// time, and so is a parry: the star stands for ten frames.
        /// </summary>
        static MoveDef ThroughHim() => new MoveDef(PhantomStep, "Stalking Phantom Step", 76)
            .Key(6, Hands(Leaning().Hip(-.04f, -.20f, 34f).Chest(24f).Head(30f), -.30f, .80f, -.34f, .76f), Ease.OutExpo).Key(10, Hands(Fours(), .20f, .30f, -.10f, .30f), Ease.InQuad)
            .Key(26, Hands(Fours().Hip(-.06f, -.58f, -20f), .20f, .16f, -.10f, .16f)).Key(34, Hands(Fours().Hip(-.06f, -.58f, -20f).Head(60f), .20f, .16f, -.14f, .16f), Ease.OutExpo).Key(41, Hands(Deep().Chest(10f), -.48f, .90f, .06f, .70f), Ease.InOutQuad)
            .Key(44, Claw(Driven(), .66f, 1.20f), Ease.OutExpo).Key(52, Claw(Driven().Chest(-28f), .58f, 1.00f)).Key(76, Rests, Ease.InOutQuad)
            .Vault(10, 26, 1.05f, .04f, .75f, .45f).Invuln(8, 26).NoPush(8, 28).Silence(6, 34)
            .Rend(44, 48, HitLevel.Mid, 10, 1.55f, 1.20f, posture: 1.3f)
            .Step(30, TurnsToHim).Mark(6, RemCues.PhantomQuiet).Mark(28, RemCues.PhantomBehind).Gust(44, new Vector2(9f, 1f), .2f);

        // ================================================================ what takes hold of him
        /// <summary>He has whoever can be thrown, stands on the same floor and is this near before him: <paramref name="into"/> goes on from there.</summary>
        static bool Takes(Fighter f, MoveDef into, float near)
        {
            var kage = f.opponent;
            if (kage == null || !kage.CanBeThrown || kage.Has(CharacterFlags.NoGrab) || Mathf.Abs(kage.Floor - f.Floor) > .2f) return false;
            float ahead = (kage.Pos.x - f.Pos.x) * f.facing;
            if (ahead < 0f || ahead > near) return false;
            f.StartMove(into);
            return true;
        }

        /// <summary>Throat Grasp: the left hand, open and low behind him, and out at a throat. A step back, a jump or a roll, and it closes on nothing for half a second.</summary>
        static MoveDef Reaches()
        {
            var m = new MoveDef(ChokeSlam, "Throat Grasp", 66)
                .Key(6, Hands(Deep().Chest(10f), -.50f, .56f, .20f, 1.00f), Ease.OutQuad).Key(22, Hands(Deep().Chest(13f), -.54f, .50f, .22f, 1.00f), Ease.InOutQuad)
                .Key(26, Hands(Driven(), .66f, 1.42f, -.24f, 1.00f), Ease.OutExpo).Key(44, Hands(Driven(), .62f, 1.38f, -.24f, 1.00f)).Key(66, Rests, Ease.InOutQuad)
                .Travel(18, 26, 1.10f).NoNearer(18, 30, .70f).Mark(6, RemCues.DoomTell).Gust(24, new Vector2(8f, 1f), .16f);
            for (int i = 26; i <= 31; i++) m.Step(i, f => Takes(f, _holds, 1.15f));
            return m;
        }
        static MoveDef _holds, _carries;

        /// <summary>What the hand holds: off the deck at arm's length, and looked at. Something violet goes through Kage, twice. Then over his head, and the deck.</summary>
        static MoveDef HoldsHim()
        {
            var m = new MoveDef(ChokeHold, "Throat Grasp", 100)
                .Key(14, Hands(Tall(), .62f, 1.72f, -.20f, .94f), Ease.OutQuad).Key(50, Hands(Tall().Head(-14f), .62f, 1.74f, -.20f, .94f)).Key(58, Hands(Tall().Chest(18f), .30f, 2.00f, -.24f, .94f), Ease.OutQuad)
                .Key(66, Hands(Deep().Chest(-44f), .60f, .30f, -.24f, .90f), Ease.InCubic).Key(82, Hands(Deep().Chest(-42f), .58f, .32f, -.24f, .90f)).Key(100, Rests, Ease.InOutQuad)
                .Invuln(0, 66).NoPush(0, 72).Mark(1, RemCues.ChokeTakes).Mark(30, RemCues.ChokeFissures).Mark(46, RemCues.ChokeFissures).Mark(66, RemCues.ChokeDeck).Fx(66, 66, FxKind.Shockwave).Gust(60, new Vector2(3f, -12f), .24f);
            (m.isThrow, m.grabFrame, m.releaseFrame, m.grabRange, m.throwDmg) = (true, 0, 66, 2.2f, 15);
            (m.carryFrom, m.carryTo, m.throwKb) = (.90f, .90f, new Vector2(1.4f, -5f));
            // up as his arm goes up, still, over his head, and down faster than it went
            m.carryPath = t => t < 14f ? (Vector2.Lerp(new Vector2(.80f, 0f), new Vector2(.58f, .36f), KMath.Apply(Ease.OutQuad, t / 14f)), 0f) : t < 50f ? (new Vector2(.58f, .36f + .015f * Mathf.Sin(t * .9f)), 4f)
                : t < 58f ? (Vector2.Lerp(new Vector2(.58f, .36f), new Vector2(.46f, 1.00f), KMath.Apply(Ease.OutQuad, (t - 50f) / 8f)), 30f) : (Vector2.Lerp(new Vector2(.46f, 1.00f), new Vector2(.72f, .02f), KMath.Apply(Ease.InQuad, (t - 58f) / 8f)), 80f);
            m.whiff = Lets(ChokeSlam, 34);
            return m;
        }

        /// <summary>Pounce: down on all fours, and then flat over the deck, from three metres off. He has him by the legs or he has nothing and lies there.</summary>
        static MoveDef Pounces()
        {
            var m = new MoveDef(Takedown, "Pounce", 70)
                .Key(6, Hands(Fours(), .30f, .14f, .10f, .14f), Ease.OutQuad).Key(13, Hands(Fours().Hip(-.16f, -.56f, -34f), .24f, .12f, .04f, .12f), Ease.InOutQuad)
                .Key(20, Hands(P().Hip(.10f, -.30f, -60f).Chest(-20f).Head(50f), .66f, .70f, .62f, .66f).LegN(-30f, -20f).LegF(-40f, -20f), Ease.OutExpo).Key(28, Hands(Fours(), .60f, .50f, .56f, .46f), Ease.InQuad)
                .Key(50, Hands(Fours(), .40f, .12f, .16f, .12f)).Key(70, Rests, Ease.InOutQuad)
                .Floats((14, 0f), (20, .35f), (26, 0f)).Travel(14, 26, 2.30f).NoNearer(14, 28, .45f).Mark(4, RemCues.DoomTell).Fx(14, 14, FxKind.Dust).Gust(14, new Vector2(12f, 1f), .24f);
            for (int i = 22; i <= 30; i++) m.Step(i, f => Takes(f, _carries, .95f));
            return m;
        }

        /// <summary>Over his shoulder, a step, and the deck. And he stays crouched over him with his head on one side.</summary>
        static MoveDef CarriesHim()
        {
            var m = new MoveDef(TakedownSlam, "Pounce", 76)
                .Key(8, Hands(Deep(), .40f, .60f, .36f, .56f), Ease.OutQuad).Key(18, Hands(Tall(), .10f, 1.60f, .06f, 1.56f), Ease.OutQuad).Key(28, Hands(Tall().Chest(14f), .06f, 1.66f, .02f, 1.62f))
                .Key(36, Hands(Deep().Chest(-46f), .66f, .24f, .60f, .20f), Ease.InCubic).Key(58, Hands(Deep().Chest(-40f).Head(44f), .60f, .24f, .52f, .20f)).Key(76, Rests, Ease.InOutQuad)
                .Invuln(0, 36).NoPush(0, 44).Mark(1, RemCues.TakedownTakes).Mark(36, RemCues.TakedownDeck).Fx(36, 36, FxKind.Shockwave).Travel(20, 34, .35f).Gust(30, new Vector2(4f, -12f), .24f);
            (m.isThrow, m.grabFrame, m.releaseFrame, m.grabRange, m.throwDmg) = (true, 0, 36, 2.0f, 13);
            (m.carryFrom, m.carryTo, m.throwKb) = (.50f, 1.00f, new Vector2(1.6f, -5f));
            m.carryPath = t => t < 18f ? (Vector2.Lerp(new Vector2(.50f, 0f), new Vector2(-.05f, 1.25f), KMath.Apply(Ease.OutQuad, t / 18f)), 85f * t / 18f) : t < 28f ? (new Vector2(-.05f, 1.25f), 85f)
                : (Vector2.Lerp(new Vector2(-.05f, 1.25f), new Vector2(1.00f, .02f), KMath.Apply(Ease.InQuad, (t - 28f) / 8f)), 88f);
            m.whiff = Lets(Takedown, 34);
            return m;
        }

        /// <summary>Nothing came of it: he stands there with what he began, open for so many frames. Under the id of the move whose drawing it is.</summary>
        static MoveDef Lets(string id, int frames) => new MoveDef(id, "Nothing", frames).Key(frames, Rests, Ease.InOutQuad);

        // ================================================================ his kit
        static partial void RegisterPredator()
        {
            const int k = Predator;
            static bool OnTheDeck(Fighter f, Fighter kage) => kage != null && kage.Grounded && !kage.IsDown;
            _holds = GonryuCues.Beats(HoldsHim(), 14);
            _carries = GonryuCues.Beats(CarriesHim(), 18);
            Art(k, Rends(), 11, 1.5, .2f, 1.9f, .7f).weight = 1.4f;
            Art(k, FourOfThem(), 8, 3.2, .1f, 1.35f, .65f).weight = 1.2f;
            Art(k, Elbows(), 10, 3.4, .2f, 1.6f, .65f);
            Art(k, KneeAndJaw(), 7, 4.2, 0f, 1.15f, .6f);
            Art(k, Reaches(), 24, 7.0, .5f, 2.1f, .5f, OnTheDeck);
            Art(k, Pounces(), 14, 9.0, 1.7f, 3.2f, .5f, OnTheDeck);
            Art(k, KneeFromFarOff(), 9, 4.6, 1.6f, 3.9f, .65f).weight = 1.2f;
            Art(k, Spider(), 13, 3.4, .2f, 1.6f, .6f);
            Art(k, FiveKicks(), 9, 5.6, .3f, 1.6f, .6f);
            Art(k, HeelFromAbove(), 12, 5.4, 1.0f, 2.9f, .5f, OnTheDeck);
            Art(k, ThroughHim(), 8, 6.5, .5f, 2.4f, .5f, OnTheDeck);
            Shove(k, Skull(), 9, 1.15f);
            // His way out of a flurry. His style asks for it as well, for one button pressed over and over (CorruptedRemStyle)
            var away = Art(k, AwayAndBack(), 44, 6.5, 0f, 1.7f, 1f, (_, _) => false);
            away.reactive = true;
            away.escapeAfterHits = 3;
        }
    }
}
