using System;

namespace Kage
{
    /// <summary>
    /// How Sayo fights (docs/act2-sprite-moves/sayo.md). She watches his last two cuts, meets a familiar one with a parry and answers it on a beat that is never the same twice running.
    /// <para>
    /// "Quiet Hand": she comes up to him at a walk with her hand over the grip and makes him guess when. The same stillness ends in the quick First Draw, in Slow Hand or in the low sweep, so he has
    /// to listen for the click. She steps out of reach to have him strike the air, and cuts into what is left of it.
    /// </para>
    /// <para>
    /// "Second Hand": she no longer waits to be struck at. Her strings go from one hand to the other and from one height to the next; against a flurry she holds the scabbard out
    /// (<see cref="SayoAbilities.Counter"/>), and given room and a Kage who stands still, she sheathes the sword for Late Moon.
    /// </para>
    /// Every rule but the reactions is asked where she decides. What none of them takes goes to the shared AI: her close-range attacks, her abilities, the strings of
    /// <see cref="SayoMoves"/>, a blow at a Kage who recovers or gets up. She never stands and holds her range: the last rule of either phase walks her in.
    /// </summary>
    public sealed class SayoStyle : FoeStyle
    {
        public override bool UsesDelayedReads => true;
        /// <summary>Her draws are long to begin. Against a player she has read she lets him come instead of beginning one he would cut into.</summary>
        public override bool PicksItsMoment => true;
        public override bool ReactDuringFootwork => true;

        int previousBeat;
        ActTwoTempo _tempo;
        bool Late(StyleView v, int frames) => ActTwoTempo.Late(ref _tempo, v, frames);

        public SayoStyle()
        {
            // ---------------------------------------------------------------- reactions, on every free frame
            First("rise under the jump", Art(SayoAbilities.Rising), anyState: true).Within(0f, 1.7f).KageAirborne().EveryFrame();
            Then("moonrise under the jump", Art(SayoAbilities.Moonrise), anyState: true).Within(0f, 1.7f).KageAirborne().EveryFrame();
            // the roll is made on every free frame: a flurry finds the scabbard held out about every other time
            Then("counter stance into a flurry", Art(SayoAbilities.Counter)).Within(0.4f, 2.2f).KageMashing(4).Chance(0.05f).Cooldown(240).EveryFrame();
            // he has missed her and still stands in it. The roll is made on each of those frames, so a long recovery is seen more often than a short one
            First("dash into the miss", Art(SayoAbilities.Dash), Missed).Within(1.5f, 2.9f).Chance(0.12f).Cooldown(90).EveryFrame();
            Then("pierce the miss", Art(SayoAbilities.QuietPierce), Missed).Within(1.4f, 3.0f).Chance(0.14f).Cooldown(90).EveryFrame();

            // ---------------------------------------------------------------- chest to chest (SayoInside), and never a hole in it
            First("his string is spent: his wrist", Art(SayoAbilities.WristTrap), ActTwoTempo.Guarded).Within(0f, 1.15f).Chance(0.2f).Cooldown(90).EveryFrame();
            First("crowded: the grip, and out", StyleResponse.String(StyleStep.Press(Btn.P), StyleStep.Press(Btn.K, -1)), ActTwoTempo.Crowds).AtOwnRisk()
                .Within(0f, 1.05f).OwnCornered(false).Chance(0.06f).Cooldown(220).EveryFrame();
            First("too long: a low courtesy", Art(SayoAbilities.LowCourtesy), v => Late(v, 65)).AtOwnRisk().Within(0f, 1.1f).Chance(0.35f).Cooldown(60).EveryFrame();
            First("too long: his wrist", Art(SayoAbilities.WristTrap), v => Late(v, 65)).AtOwnRisk().Within(0f, 1.1f).Chance(0.5f).Cooldown(60).EveryFrame();
            First("too long: the lesson", Art(SayoAbilities.SheathedLesson), v => Late(v, 65)).AtOwnRisk().Within(0f, 1.1f).Cooldown(60).EveryFrame();
            First("too long: a draw", StyleResponse.String(StyleStep.Press(Btn.S), StyleStep.Press(Btn.S)), v => Late(v, 72)).AtOwnRisk().Within(0f, 1.4f).Cooldown(60).EveryFrame();
            First("too long: up to him and the draw", StyleResponse.String(StyleStep.Walk(1, 8), StyleStep.Press(Btn.S, 1)), v => Late(v, 65)).AtOwnRisk().Within(1.4f, 3.0f).Cooldown(60).EveryFrame();

            Then("his string is spent: turned wrist", Art(SayoAbilities.TurnedWrist), ActTwoTempo.Guarded).Within(0f, 1.15f).Chance(0.25f).Cooldown(80).EveryFrame();
            Then("crowded: the long knock", Art(SayoAbilities.LongKnock), ActTwoTempo.Crowds).AtOwnRisk().Within(0f, 1.05f).Chance(0.07f).Cooldown(180).EveryFrame();
            Then("too long: under and over", Art(SayoAbilities.UnderAndOver), v => Late(v, 42)).AtOwnRisk().Within(0f, 1.1f).Chance(0.5f).Cooldown(50).EveryFrame();
            Then("too long: turned wrist", Art(SayoAbilities.TurnedWrist), v => Late(v, 42)).AtOwnRisk().Within(0f, 1.1f).Cooldown(50).EveryFrame();
            Then("too long: cut and hook", StyleResponse.String(StyleStep.Press(Btn.S), StyleStep.Press(Btn.K)), v => Late(v, 48)).AtOwnRisk().Within(0f, 1.4f).Cooldown(50).EveryFrame();
            Then("too long: the pierce", StyleResponse.Move(Btn.S, fwd: 1), v => Late(v, 42)).AtOwnRisk().Within(1.2f, 3.0f).Cooldown(50).EveryFrame();

            // ---------------------------------------------------------------- either phase
            Rule("give ground", StyleResponse.StepOut(24)).Within(0f, 1.55f).OwnPostureAtLeast(0.65f).When(Up).Chance(0.5f).Cooldown(120);

            QuietHand();
            SecondHand();
        }

        void QuietHand()
        {
            // a held guard: under it, round it, or through it
            First("clinch", StyleResponse.Move(Btn.P, fwd: 1), v => v.Kage.CanBeThrown).Within(0f, 0.84f).KageGuarding().Chance(0.6f).Cooldown(130);
            // the grip in his ribs brings his guard down to it, and the scabbard goes round his neck
            First("the grip, and round his neck", StyleResponse.String(StyleStep.Press(Btn.P), StyleStep.Press(Btn.P, 1)), v => v.Kage.CanBeThrown).Within(0f, 0.84f).KageGuarding().Chance(0.4f).Cooldown(210);
            First("overhead", Art(SayoAbilities.Overhead)).Within(0f, 1.6f).KageGuarding().Chance(0.5f);
            First("mist sweep at the guard", Art(SayoAbilities.MistSweep)).Within(0.4f, 2.0f).KageGuarding().Chance(0.6f).Cooldown(95);
            First("slow hand bait", Art(SayoAbilities.Slow)).Within(0.4f, 1.65f).KageGuarding().Chance(0.55f).Cooldown(110);
            First("press the posture", Art(SayoAbilities.Pocket)).Within(0f, 1.2f).KagePostureAtLeast(0.60f).Chance(0.55f);
            First("sweep the cornered", Art(SayoAbilities.MistSweep)).Within(0.5f, 1.9f).KageCornered().KageAirborne(false).Chance(0.55f).Cooldown(100);

            // a flurry: hold the scabbard up for it and draw behind its last blow, or not be there
            First("brace for the next cut", StyleResponse.String(StyleStep.Guard(16), StyleStep.Press(Btn.S))).Within(0f, 1.5f).KageMashing(4).Chance(0.4f).Cooldown(130);
            First("fade and dash back", StyleResponse.String(StyleStep.Press(Btn.K, -1), StyleStep.Ability(SayoAbilities.Dash)), v => !v.OwnCornered && v.Kage.InAttackMove)
                .Within(0f, 1.35f).Chance(0.45f).Cooldown(170);

            // on his way in she meets him, and at three distances she comes to him
            First("half fang on the approach", Art(SayoAbilities.Fang)).Within(1.2f, 2.1f).When(One(v => v.KageApproaching)).Chance(0.4f).Cooldown(120);
            First("meet the approach", Art(SayoAbilities.Dash)).Within(1.7f, 2.9f).When(One(v => v.KageApproaching)).Chance(0.45f);
            First("dash from afar", Art(SayoAbilities.Dash)).Within(1.8f, 2.9f).Chance(0.3f).Cooldown(130);
            First("half fang from a step away", Art(SayoAbilities.Fang)).Within(1.35f, 2.2f).Chance(0.35f).Cooldown(170);
            First("walk up and go still", StyleResponse.String(StyleStep.Walk(1, 9), StyleStep.Ability(SayoAbilities.Slow))).Within(1.3f, 1.95f).Chance(0.35f).Cooldown(150);
            First("walk in low", StyleResponse.String(StyleStep.Walk(1, 6), StyleStep.Ability(SayoAbilities.MistSweep))).Within(1.4f, 2.1f).Chance(0.3f).Cooldown(140);
            First("close in", StyleResponse.StepIn(14)).Within(1.3f, 2.1f);

            // in reach, and he does nothing: a draw, a slower one, a low one, two, the hilt before the draw, or a step out that asks him to follow. About one decision in five is left to the shared
            // AI while none of them rests, one in two when the first two do: her abilities, her strings, and now and then a raised guard.
            First("first draw and low", StyleResponse.String(StyleStep.Press(Btn.S), StyleStep.Press(Btn.S))).Within(0f, 1.35f).Chance(0.38f).Cooldown(80);
            First("slow hand", Art(SayoAbilities.Slow)).Within(0.4f, 1.4f).Chance(0.3f).Cooldown(160);
            First("grip and draw", StyleResponse.String(StyleStep.Press(Btn.P), StyleStep.Press(Btn.S))).Within(0f, 1.2f).Chance(0.3f).Cooldown(95);
            First("walk up, and the lesson", StyleResponse.String(StyleStep.Walk(1, 7), StyleStep.Ability(SayoAbilities.SheathedLesson))).Within(1.1f, 1.6f).Chance(0.3f).Cooldown(170);
            First("low out of the pause", Art(SayoAbilities.MistSweep)).Within(0.8f, 1.35f).Chance(0.25f).Cooldown(170);
            First("half fang in reach", Art(SayoAbilities.Fang)).Within(0.9f, 1.35f).Chance(0.2f).Cooldown(230);
            First("a step to draw him", StyleResponse.String(StyleStep.Walk(-1, 14), StyleStep.Ability(SayoAbilities.Fang)), v => !v.OwnCornered).Within(0f, 1.3f).Chance(0.22f).Cooldown(190);
        }

        void SecondHand()
        {
            // room, and a Kage who stands on his feet in the middle of it
            Then("late moon", Art(SayoAbilities.LateMoon), v => !v.Kage.InAttackMove && v.Self.FramesWithAbilities >= 300 && SayoAbilities.RoomToCross(v.Self, v.Kage)).Within(1.6f, 3.3f).Chance(0.45f).Cooldown(420);

            Then("hook the guard", StyleResponse.Move(Btn.K)).Within(0f, 1.35f).KageGuarding().Chance(0.5f).Cooldown(110);
            Then("falling moon on the guard", Art(SayoAbilities.FallingMoon)).Within(0f, 1.6f).KageGuarding().Chance(0.5f).Cooldown(170);
            Then("press the posture with both hands", Art(SayoAbilities.BothHands)).Within(0f, 1.15f).KagePostureAtLeast(0.60f).Chance(0.6f);
            Then("quiet pierce in Second Hand", Art(SayoAbilities.QuietPierce)).Within(1.3f, 3.0f).Chance(0.5f).Cooldown(110);
            Then("whole fang on the approach", Art(SayoAbilities.Fang)).Within(1.0f, 2.1f).When(Two(v => v.KageApproaching)).Chance(0.4f).Cooldown(150);
            Then("hold the scabbard out", Art(SayoAbilities.Counter)).Within(0.7f, 2.2f).When(Two(v => v.KageApproaching)).Chance(0.3f).Cooldown(210);
            Then("whole fang", Art(SayoAbilities.Fang)).Within(0.5f, 1.8f).Chance(0.3f).Cooldown(260);
            Then("close in with both hands", StyleResponse.StepIn(12)).Within(1.35f, 2.1f);

            Then("cut and hook", StyleResponse.String(StyleStep.Press(Btn.S), StyleStep.Press(Btn.K))).Within(0f, 1.35f).Chance(0.38f).Cooldown(90);
            Then("butt, cut and hook", StyleResponse.String(StyleStep.Press(Btn.P), StyleStep.Press(Btn.S), StyleStep.Press(Btn.K))).Within(0f, 1.35f).Chance(0.35f).Cooldown(130);
            Then("hook out of the stance", StyleResponse.Move(Btn.K)).Within(0.5f, 1.35f).Chance(0.25f).Cooldown(160);
            Then("raise the moon", Art(SayoAbilities.FallingMoon)).Within(0.3f, 1.5f).Chance(0.16f).Cooldown(250);
            Then("step out and pierce", StyleResponse.String(StyleStep.Walk(-1, 14), StyleStep.Ability(SayoAbilities.QuietPierce)), v => !v.OwnCornered).Within(0f, 1.3f).Chance(0.22f).Cooldown(190);
        }

        // ---------------------------------------------------------------------------------------------- how a rule is written
        static StyleResponse Art(string id) => StyleResponse.Ability(id);
        /// <summary>A rule of her first phase, and one of her second. Not at a Kage who lies or is getting up: that is the shared AI's, with the strings for it.</summary>
        StyleRule First(string name, StyleResponse response, Func<StyleView, bool> also = null, bool anyState = false) => Rule(name, response).When(One(also, anyState));
        StyleRule Then(string name, StyleResponse response, Func<StyleView, bool> also = null, bool anyState = false) => Rule(name, response).When(Two(also, anyState));
        static Func<StyleView, bool> One(Func<StyleView, bool> also, bool anyState = false) => v => v.Phase == 0 && (anyState || Up(v)) && (also == null || also(v));
        static Func<StyleView, bool> Two(Func<StyleView, bool> also, bool anyState = false) => v => v.Phase >= 1 && v.Self.Phases?.InStance != false && (anyState || Up(v)) && (also == null || also(v));

        static bool Up(StyleView v) => !v.Kage.IsDown && v.Kage.state is not (FState.Launched or FState.Thrown) &&
            !(v.Kage.IsAttacking && (v.Kage.move == v.Kage.moves.getUp || v.Kage.move == v.Kage.moves.getUpFront));

        /// <summary>His blow is spent on nothing, and he has a while yet to stand there.</summary>
        static bool Missed(StyleView v) => v.Kage.Grounded && v.Kage.IsAttacking && v.Kage.move.hits.Count > 0 && !v.Kage.MoveConnected &&
            v.Kage.moveFrame > Fighter.LastActiveFrame(v.Kage.move) + 3 && v.Kage.TicksUntil(v.Kage.move.total) >= 10;

        // ---------------------------------------------------------------------------------------------- reading him
        public override BlowRead ReadBlow(StyleView v, MoveDef blow)
        {
            if (blow.isThrow || AIInputSource.ReadsProjectile(blow) || blow.hits.Count == 0 ||
                (v.Reader.CurrentWindow ?? blow.hits[0]).level == HitLevel.Unblockable) return BlowRead.Pass;
            bool familiar = v.Reader.Repeats(blow.id, 2) > 0 || v.Mash >= ActTwoReader.NormalPlay;
            return v.Chance(familiar ? 0.92f : 0.50f) ? BlowRead.Parry : BlowRead.Pass;
        }

        /// <summary>The answer to a blow she has turned aside. It is always the same cut of its phase, and never on the same beat: ten frames, eighteen, or a little more than either.</summary>
        public override StyleResponse AfterParry(StyleView v)
        {
            int beat = v.Chance(0.55f) ? 10 : 18;
            if (v.Chance(0.5f)) beat += 4;
            if (beat == previousBeat) beat++;
            previousBeat = beat;
            return StyleResponse.String(StyleStep.Wait(beat), StyleStep.Ability(v.Phase >= 1 ? SayoAbilities.SecondAnswer : SayoAbilities.Answer));
        }
    }
}
