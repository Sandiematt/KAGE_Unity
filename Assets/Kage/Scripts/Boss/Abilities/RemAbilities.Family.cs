using UnityEngine;
using static Kage.CorruptedRemMoves;

namespace Kage
{
    /// <summary>
    /// Phase I, Half-Corrupted: what their father taught them both, and the claw. The sword is steel and can be guarded and parried from the first cut to the last. The left hand can be neither, and always goes back
    /// before it comes: <see cref="SplitDiscipline"/> ends in it, <see cref="HollowSnare"/> is nothing else, and <see cref="ClawRiposte"/> puts Kage off him.
    /// </summary>
    public static partial class RemAbilities
    {
        static Pose Stands => Family();

        // ================================================================ the sword
        /// <summary>Swallow Rush: one, two, and the third held back. Whoever has taken the second is on his feet again before the third.</summary>
        static MoveDef ThreeCuts() => new MoveDef(SwallowRush, "Swallow Rush", 80)
            .Key(7, One(Coiled(), -.10f, 1.34f, 148f), Ease.OutQuad).Key(11, One(Coiled(), -.14f, 1.36f, 152f))
            .Key(14, Point(Driven(), 1.80f, 1.20f, 4f), Ease.OutExpo).Key(19, Point(Driven(), 1.66f, 1.00f, -10f)).Key(25, One(Coiled().Chest(-22f), .06f, 1.02f, 202f), Ease.InOutQuad)
            .Key(28, Point(Driven().Chest(-6f), 1.80f, 1.10f, 2f), Ease.OutExpo).Key(33, Point(Driven().Chest(-2f), 1.64f, 1.30f, 14f)).Key(40, One(Tall(), -.12f, 1.52f, 128f), Ease.InOutQuad).Key(47, One(Tall().Chest(12f), -.16f, 1.56f, 132f))
            .Key(50, Point(Driven(), 1.85f, 1.45f, 8f), Ease.OutExpo).Key(56, Point(Driven(), 1.72f, 1.10f, -8f)).Key(68, Point(Driven(), 1.66f, 1.06f, -10f)).Key(80, Stands, Ease.InOutQuad)
            .Travel(6, 14, .40f).Travel(20, 28, .40f).Travel(38, 50, .55f)
            .Cut(14, 17, HitLevel.Mid, 7, 1.80f, 1.20f, sweep: 35f, last: false, stun: 18).Cut(28, 31, HitLevel.Mid, 7, 1.80f, 1.10f, sweep: -35f, last: false, stun: 15)
            .Cut(50, 53, HitLevel.High, 9, 1.85f, 1.45f, sweep: 30f, posture: 1.5f)
            .Shines(14, 17).Shines(28, 31).Shines(50, 53).Gust(50, new Vector2(8f, 1f), .18f).Sword();

        /// <summary>Split Discipline: two cuts of the right hand, and while they are looked at the left has gone back. Its tear along the deck is jumped.</summary>
        static MoveDef TwoAndTheClaw() => new MoveDef(SplitDiscipline, "Split Discipline", 88)
            .Key(6, One(Coiled(), -.12f, 1.20f, 168f), Ease.OutQuad).Key(9, One(Coiled(), -.16f, 1.20f, 172f))
            .Key(12, Point(Driven(), 1.80f, 1.25f, 4f), Ease.OutExpo).Key(17, Point(Driven(), 1.66f, 1.06f, -8f)).Key(23, One(Coiled().Chest(-20f), .02f, 1.20f, 198f), Ease.InOutQuad)
            .Key(26, Point(Driven().Chest(-8f), 1.80f, 1.50f, 12f), Ease.OutExpo).Key(31, One(Wide(), -.10f, 1.10f, 192f, -.20f, 1.06f)).Key(40, One(Deep().Chest(10f), -.20f, 1.06f, 196f, -.44f, 1.00f), Ease.InOutQuad).Key(49, One(Deep().Chest(13f), -.22f, 1.06f, 197f, -.48f, .98f))
            .Key(52, Hand(Deep(), .66f, .45f), Ease.OutExpo).Key(58, Hand(Deep(), .62f, .45f)).Key(72, Hand(Deep(), .50f, .50f), Ease.InOutQuad).Key(88, Stands, Ease.InOutQuad)
            .Travel(5, 12, .30f).Travel(18, 26, .25f).Travel(40, 52, .30f)
            .Cut(12, 15, HitLevel.Mid, 6, 1.80f, 1.25f, sweep: 35f, last: false, stun: 18).Cut(26, 29, HitLevel.High, 6, 1.80f, 1.50f, sweep: -30f, last: false, stun: 15)
            .Claw(52, 56, HitLevel.Low, 11, 1.75f, .20f, down: true, push: 1.6f, warns: 18)
            .Shines(12, 15).Shines(26, 29).Fx(52, 52, FxKind.Dust).Gust(52, new Vector2(9f, -1f), .2f).Sword();

        /// <summary>Crescent Vault: over Kage's head, out of reach while he is there, and down behind him with the edge before him. A guard held against it turns by itself.</summary>
        static MoveDef OverHim() => new MoveDef(CrescentVault, "Crescent Vault", 56)
            .Key(6, One(Deep(), -.16f, 1.06f, 160f), Ease.OutQuad).Key(8, One(Deep(), -.18f, 1.04f, 162f))
            .Key(14, One(P().Hip(0f, .30f, -40f).Chest(-24f).Head(-10f), -.06f, 1.60f, 130f).LegN(74f, -80f).LegF(46f, -70f), Ease.Linear).Key(21, One(Tall(), -.12f, 1.68f, 122f).LegN(40f, -60f).LegF(8f, -50f), Ease.Linear)
            .Key(24, Point(Driven(), 1.50f, 1.40f, 16f), Ease.InCubic).Key(28, Point(Deep(), 1.60f, .70f, -18f), Ease.Linear).Key(42, Point(Deep(), 1.56f, .68f, -19f)).Key(56, Stands, Ease.InOutQuad)
            .Vault(8, 22, 1.25f, 1.55f, .75f, .45f).Invuln(10, 18).NoPush(8, 23)
            .Cut(24, 28, HitLevel.Overhead, 12, 1.60f, .70f, sweep: 70f, down: true, posture: 1.8f, push: 2.2f, radius: .12f)
            .Mark(10, RemCues.VaultOver).Fx(8, 8, FxKind.Dust).Shines(24, 28).Fx(27, 27, FxKind.Dust).Gust(24, new Vector2(3f, -10f), .2f).Sword();

        /// <summary>Family Wheel: the sweep of the spar in the yard, and out of it the blade upward. The first is jumped, the second parried.</summary>
        static MoveDef SweepAndRise() => new MoveDef(ArmadaSweep, "Family Wheel", 64)
            .Key(8, One(Deep(), -.20f, .96f, 168f), Ease.OutQuad).Key(11, One(Deep().Hip(.02f, -.42f, 2f), -.22f, .92f, 170f))
            .Key(14, One(Deep().Hip(.02f, -.46f, 6f).FootN(.72f, .14f), -.18f, .92f, 176f), Ease.OutExpo).Key(20, One(Deep().Hip(.02f, -.46f, 6f).FootN(.68f, .14f), -.18f, .92f, 176f)).Key(31, One(Deep(), .04f, .80f, 222f), Ease.InOutQuad)
            .Key(34, Point(Tall(), 1.70f, 1.20f, 24f), Ease.OutExpo).Key(39, Point(Tall().Head(-12f), 1.55f, 1.90f, 46f)).Key(48, Point(Tall().Head(-10f), 1.48f, 1.94f, 50f)).Key(64, Stands, Ease.InOutQuad)
            .Travel(6, 14, .30f).Travel(24, 34, .35f)
            .Blow(14, 18, HitLevel.Low, 6, 1.05f, .20f, last: false, push: .6f, radius: .12f, stun: 16).Cut(34, 39, HitLevel.Mid, 10, 1.55f, 1.90f, RemWay.Up, sweep: -75f, launch: true, posture: 1.4f, push: 1.4f, radius: .13f)
            .Fx(13, 19, FxKind.TrailFootN).Fx(14, 14, FxKind.Dust).Shines(34, 39).Gust(34, new Vector2(3f, 9f), .2f).Sword();

        // ================================================================ where they touch
        /// <summary>Hilt Check: the end of the grip against his ribs, and the knee after it.</summary>
        static MoveDef HiltAndKnee() => new MoveDef(HiltCheck, "Hilt Check", 46)
            .Key(5, One(Coiled(), -.02f, 1.18f, 92f, .06f, 1.06f), Ease.OutQuad).Key(8, One(Coiled(), -.06f, 1.18f, 94f, .04f, 1.06f))
            .Key(11, One(Driven(), .56f, 1.16f, 84f, .40f, 1.04f), Ease.OutExpo).Key(16, One(Driven(), .54f, 1.14f, 84f, .38f, 1.02f)).Key(21, One(Coiled(), .10f, 1.24f, 88f, .16f, 1.10f).LegN(40f, -70f), Ease.InOutQuad)
            .Key(24, One(Tall().Hip(.14f, .02f, 8f), .12f, 1.20f, 92f, .18f, 1.06f).LegN(104f, -116f, 12f), Ease.OutExpo).Key(29, One(Tall().Hip(.14f, .02f, 8f), .12f, 1.20f, 92f, .18f, 1.06f).LegN(100f, -114f, 12f)).Key(46, Stands, Ease.InOutQuad)
            .Travel(4, 11, .25f).Travel(17, 24, .30f)
            .Blow(11, 14, HitLevel.Mid, 4, .80f, 1.25f, RemWay.Thrust, last: false, posture: 1.3f, push: .4f, radius: .14f, stun: 15).Blow(24, 27, HitLevel.Mid, 6, .60f, 1.10f, RemWay.Up, posture: 1.4f, push: 3.4f, radius: .15f)
            .Gust(24, new Vector2(6f, 2f), .16f).Sword();

        /// <summary>Claw Riposte: the left hand across before him, and Kage stands two metres off. Blows do not stop it on its way.</summary>
        static MoveDef ClawAside() => new MoveDef(ClawRiposte, "Claw Riposte", 44)
            .Key(6, One(Coiled().Chest(16f), -.18f, 1.04f, 194f, -.34f, 1.20f), Ease.OutQuad).Key(11, One(Coiled().Chest(18f), -.20f, 1.04f, 196f, -.38f, 1.22f))
            .Key(14, Hand(Driven(), .64f, 1.15f), Ease.OutExpo).Key(20, Hand(Driven().Chest(-28f), .56f, 1.02f)).Key(44, Stands, Ease.InOutQuad)
            .Travel(6, 14, .15f).Armour(4, 13)
            .Claw(14, 18, HitLevel.Mid, 4, 1.30f, 1.15f, push: PushAway.Shove + .8f, radius: .16f, stun: PushAway.Stun)
            .Gust(14, new Vector2(8f, 0f), .18f).Sword();

        // ================================================================ the claw along the deck
        /// <summary>How far ahead the claw closes, metres.</summary>
        public const float SnareReach = 2.40f;

        /// <summary>Hollow Snare: the left hand in the deck, and out of it 2.4 m ahead. It has whoever stands on that line. In the air, in a roll or behind him there is nobody, and then he is open.</summary>
        static MoveDef Snares()
        {
            var m = new MoveDef(HollowSnare, "Hollow Snare", 66)
                .Key(8, One(Coiled(), -.18f, 1.06f, 192f, -.30f, 1.16f), Ease.OutQuad).Key(20, One(Deep().Chest(-10f), -.22f, 1.02f, 196f, -.10f, .70f), Ease.InOutQuad).Key(24, One(Deep(), -.22f, 1.02f, 196f, .10f, .52f))
                .Key(26, Hand(Deep().Hip(.12f, -.42f, -12f), .66f, .45f), Ease.OutExpo).Key(46, Hand(Deep().Hip(.12f, -.42f, -12f), .64f, .45f)).Key(66, Stands, Ease.InOutQuad)
                .Mark(8, RemCues.ClawWarns).Mark(24, RemCues.SnareExtend).Mark(31, RemCues.SnareEmpty).Fx(24, 24, FxKind.Dust).Gust(24, new Vector2(8f, -2f), .2f).Sword();
            for (int i = 26; i <= 30; i++) m.Step(i, Closes);
            return m;
        }

        /// <summary>The claw closes: whoever is on its line and can be thrown at all is on his way to him.</summary>
        static void Closes(Fighter f)
        {
            var kage = f.opponent;
            if (kage == null || !kage.CanBeThrown || kage.Has(CharacterFlags.NoGrab) || Mathf.Abs(kage.Floor - f.Floor) > .2f) return;
            float ahead = (kage.Pos.x - f.Pos.x) * f.facing;
            if (ahead < 0f || ahead > SnareReach + .25f) return;
            // from where he stands: the same throw with this one's distance in it
            var throws = _overHim.WithFollowUp(null);
            throws.carryFrom = Mathf.Max(.5f, ahead);
            throws.grabRange = ahead + .8f;
            f.StartMove(throws);
        }
        static MoveDef _overHim;

        /// <summary>What the claw has: along the deck to his feet, over his head, and the deck again behind him. Kage can break it as he breaks any throw.</summary>
        static MoveDef ThrowsOver()
        {
            var m = new MoveDef(SnareThrow, "Hollow Snare", 56)
                .Key(6, Hand(Coiled(), .50f, .60f), Ease.OutQuad).Key(20, Hand(Tall().Chest(14f), .06f, 1.60f), Ease.InOutQuad).Key(32, One(Deep().Chest(24f), .10f, .96f, 30f, -.60f, .60f), Ease.InCubic)
                .Key(42, One(Deep().Chest(22f), .12f, .96f, 30f, -.56f, .62f)).Key(56, Stands, Ease.InOutQuad)
                .Mark(2, RemCues.SnareHolds).Mark(20, RemCues.SnareOver).Mark(32, RemCues.SnareSlams).Fx(32, 32, FxKind.Shockwave).Gust(20, new Vector2(-4f, 9f), .3f).Sword();
            (m.isThrow, m.grabFrame, m.releaseFrame, m.grabRange, m.throwDmg) = (true, 0, 32, SnareReach + 1f, 12);
            (m.carryFrom, m.carryTo, m.carryHeight, m.throwKb) = (SnareReach, -1.20f, 1.9f, new Vector2(-1.0f, -5f));
            // he slipped out of it between two frames
            m.whiff = Let(HollowSnare, 40);
            return m;
        }

        /// <summary>Nothing came of it: he stands there with what he began, open for so many frames. Under the id of the move whose drawing it is.</summary>
        static MoveDef Let(string id, int frames) => new MoveDef(id, "Nothing", frames).Key(frames, Stands, Ease.InOutQuad).Sword();

        // ================================================================ the family's guard
        /// <summary>Brother's Counter: the blade level at his eyes. What strikes at him from before him in the next twenty frames is answered. Whoever waits has him open.</summary>
        static MoveDef Kasumi()
        {
            var m = new MoveDef(BrothersCounter, "Brother's Counter", 54)
                .Key(4, One(Coiled(), .04f, 1.48f, 8f, .22f, 1.40f), Ease.OutQuad).Key(24, One(Coiled(), .04f, 1.48f, 7f, .22f, 1.40f)).Key(32, One(Wide(), .22f, 1.04f, -14f), Ease.InOutQuad).Key(44, One(Wide(), .22f, 1.00f, -16f)).Key(54, Stands, Ease.InOutQuad)
                .Mark(3, RemCues.KasumiGuard).Sword();
            (m.counterFrom, m.counterTo, m.counterFrontOnly, m.counterAnswer) = (4, 24, true, Stab());
            return m;
        }

        static MoveDef Stab() => GonryuCues.Beats(new MoveDef(CounterStab, "Brother's Answer", 40)
            .Key(5, One(Coiled(), -.30f, 1.26f, 4f, .30f, 1.20f), Ease.OutQuad).Key(7, One(Coiled(), -.34f, 1.26f, 3f, .32f, 1.20f))
            .Key(10, Point(Driven(), 1.95f, 1.20f, 0f), Ease.OutExpo).Key(22, Point(Driven(), 1.90f, 1.20f, -1f)).Key(40, Stands, Ease.InOutQuad)
            .Travel(4, 10, .45f)
            .Cut(10, 13, HitLevel.Mid, 11, 1.95f, 1.20f, RemWay.Thrust, down: true, posture: 1.6f, push: 3.0f, inside: .10f)
            .Shines(10, 13).Gust(10, new Vector2(11f, 0f), .18f).Sword(), 8);

        // ================================================================ his kit
        static partial void RegisterFamily()
        {
            _overHim = GonryuCues.Beats(ThrowsOver(), 20);
            Art(Half, ThreeCuts(), 12, 1.6, .2f, 2.1f, .7f).weight = 1.5f;
            Art(Half, TwoAndTheClaw(), 10, 4.0, .3f, 2.0f, .6f);
            Art(Half, OverHim(), 8, 5.5, .9f, 2.9f, .5f, (_, kage) => kage != null && kage.Grounded);
            Art(Half, Snares(), 24, 6.5, 1.1f, 2.5f, .5f, (_, kage) => kage != null && kage.Grounded);
            Art(Half, SweepAndRise(), 12, 3.2, .1f, 1.3f, .6f);
            Art(Half, HiltAndKnee(), 9, 2.6, 0f, 1.05f, .8f).weight = 1.3f;
            Art(Half, Kasumi(), 4, 8.0, 0f, 2.2f, .3f).weight = .6f;
            Shove(Half, ClawAside(), 12, 1.35f);
        }
    }
}
