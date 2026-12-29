namespace Kage
{
    /// <summary>
    /// Rem takes the initiative at measure, tries to turn Kage's blade aside when pressed,
    /// and disengages before his own guard breaks. Every response uses the same buttons as Kage.
    /// Once the bokken are down (<see cref="SparHands"/>) he never stands still: he comes in behind a
    /// tumbling heel, hits in quick strings, goes under a guard and cartwheels out of trouble.
    /// </summary>
    public sealed class YoungRemStyle : FoeStyle
    {
        public const string Tip = "Rem runs the family form faster than you. Block the rising cut, then punish his landing.";
        public const string FormRule = "dash, rising cut and airborne finish";
        public const string LightCutsRule = "wrist and turning cut";
        public const string AirborneRule = "rising draw against a jump";
        public const string SkipRule = "skip back to reset";
        public const string HikiRule = "cut away under pressure";
        public const string SplitRule = "sweep under a guard, then cut overhead";
        public const string ThrustRule = "step to the body, then cut away";
        public const string DoubleRule = "crossing cuts with a delayed return";
        public const string RushRule = "wrist, return, thrust";
        public const string FeintRule = "short retreat, pause, lunge";
        public const string ReceiveRule = "invite a close cut and turn it back";
        public const string DiveRule = "jump into a descending cut";
        public const string HandsRiseRule = "hands: under the jump, the fist and the heel";
        public const string HandsAwayRule = "hands: a cartwheel out of the crowd";
        public const string HandsSweepRule = "hands: the leg from under a guard";
        public const string HandsStringRule = "hands: dash into three quick fists";
        public const string HandsLeapRule = "hands: the tumbling heel from afar";
        public const string HandsKicksRule = "hands: hammer kick into the armada";
        public const string HandsMoonRule = "hands: the half moon";
        public const string HandsPushRule = "hands: a sole to make room";
        public const string HandsJabRule = "hands: two quick hands";
        public const string HandsCrossRule = "hands: hand, hand, kick";

        // The shared combo picker must not spend the next input of a planned string.
        public override bool SharedFollowUps => false;

        public YoungRemStyle()
        {
            Rule(AirborneRule, StyleResponse.Move(Btn.S))
                .Within(0f, 2.2f).KageAirborne().Chance(.8f).Cooldown(60);

            Rule(HikiRule, StyleResponse.Move(Btn.P, fwd:-1))
                .Within(0f, 1.17f).OwnPostureAtLeast(.55f).OwnCornered(false).Cooldown(115);

            Rule(SplitRule, StyleResponse.String(StyleStep.Press(Btn.S, dy:-1), StyleStep.Press(Btn.S)))
                .Within(0f, 1.32f).KageGuarding().Chance(.86f).Cooldown(115);

            Rule(FormRule, StyleResponse.String(
                    StyleStep.Dash(1),
                    StyleStep.Press(Btn.S), StyleStep.Wait(4), StyleStep.Press(Btn.S),
                    StyleStep.Press(Btn.None, fwd:1, dy:1), StyleStep.Press(Btn.S)))
                .Within(1.4f, 3.2f).Chance(.6f).Cooldown(185);

            Rule(LightCutsRule, StyleResponse.String(StyleStep.Press(Btn.P), StyleStep.Press(Btn.P)))
                .Within(0f, 1.25f).Chance(.5f).Cooldown(90);

            Rule(SkipRule, StyleResponse.StepOut(18))
                .Within(0f, 2.2f).Chance(.2f).Cooldown(110);

            Rule(DiveRule, StyleResponse.String(StyleStep.Press(Btn.None, fwd:1, dy:1),
                    StyleStep.Walk(1, 12), StyleStep.Press(Btn.S, dy:-1)))
                .Within(1.65f, 2.95f).KageAirborne(false).Chance(.36f).Cooldown(235);

            Rule(ThrustRule, StyleResponse.String(StyleStep.Press(Btn.S, fwd:1), StyleStep.Press(Btn.P)))
                .Within(1.02f, 1.74f).Chance(.72f).Cooldown(108);

            Rule(ReceiveRule, StyleResponse.Move(Btn.S, fwd:-1))
                .Within(.56f, 1.16f).KageGuarding(false).Chance(.28f).Cooldown(175);

            Rule(DoubleRule, StyleResponse.Move(Btn.X))
                .Within(.45f, 1.3f).Chance(.55f).Cooldown(135);

            Rule(RushRule, StyleResponse.String(StyleStep.Press(Btn.P), StyleStep.Press(Btn.P), StyleStep.Press(Btn.S)))
                .Within(0f, 1.18f).Chance(.58f).Cooldown(135);

            Rule(FeintRule, StyleResponse.String(StyleStep.Walk(-1, 6), StyleStep.Wait(6), StyleStep.Press(Btn.S, fwd:1)))
                .Within(.65f, 1.32f).Chance(.65f).Cooldown(155);

            // all of the above are cuts
            foreach (var rule in Rules)
            {
                var also = rule.when;
                rule.when = v => !v.Self.HandsOnly && (also == null || also(v));
            }

            Hands(HandsRiseRule, StyleResponse.Move(Btn.X)).Within(0f, 1.7f).KageAirborne().Chance(.7f).Cooldown(90);
            Hands(HandsAwayRule, StyleResponse.Move(Btn.S, fwd: -1)).Within(0f, 1.05f).OwnPostureAtLeast(.5f).OwnCornered(false).Chance(.6f).Cooldown(210);
            Hands(HandsSweepRule, StyleResponse.String(StyleStep.Press(Btn.K, dy: -1), StyleStep.Press(Btn.K))).Within(0f, 1.2f).KageGuarding().Chance(.8f).Cooldown(120);
            Hands(HandsStringRule, StyleResponse.String(StyleStep.Dash(1), StyleStep.Press(Btn.P), StyleStep.Press(Btn.P), StyleStep.Press(Btn.P)))
                .Within(1.35f, 3.1f).Chance(.55f).Cooldown(150);
            Hands(HandsLeapRule, StyleResponse.Move(Btn.S, fwd: 1)).Within(1.45f, 2.3f).KageAirborne(false).Chance(.5f).Cooldown(220);
            Hands(HandsKicksRule, StyleResponse.String(StyleStep.Press(Btn.K), StyleStep.Press(Btn.K))).Within(.6f, 1.3f).Chance(.55f).Cooldown(135);
            Hands(HandsMoonRule, StyleResponse.Move(Btn.S)).Within(.6f, 1.3f).KageGuarding(false).Chance(.4f).Cooldown(180);
            Hands(HandsPushRule, StyleResponse.Move(Btn.K, fwd: 1)).Within(.7f, 1.35f).Chance(.4f).Cooldown(140);
            Hands(HandsCrossRule, StyleResponse.String(StyleStep.Press(Btn.P), StyleStep.Press(Btn.P), StyleStep.Press(Btn.K))).Within(0f, 1.05f).Chance(.5f).Cooldown(130);
            Hands(HandsJabRule, StyleResponse.String(StyleStep.Press(Btn.P), StyleStep.Press(Btn.P))).Within(0f, 1.05f).Chance(.6f).Cooldown(85);
        }

        StyleRule Hands(string name, StyleResponse response) => Rule(name, response).When(v => v.Self.HandsOnly);

        // Read the incoming blade, never the player's button history. The shared profile
        // handles unarmed blows and the landing after Rem's jumping finish stays vulnerable.
        public override BlowRead ReadBlow(StyleView v, MoveDef blow)
        {
            if (v.Self != null && v.Self.HandsOnly)
            {
                // without a sword he would rather not be there than stop it
                if (!v.Self.Grounded || v.Self.state == FState.Land || v.Distance > 1.7f || blow == null || blow.hits.Count == 0) return BlowRead.Pass;
                if (!v.OwnCornered && v.Chance((v.OwnPosture > .6f ? .5f : .3f) * v.Edge)) return BlowRead.Dodge;
                if (v.Chance(.3f * v.Edge)) return BlowRead.Parry;
                return v.Chance(.42f) ? BlowRead.Guard : BlowRead.Pass;
            }
            if (v.Self == null || !v.Self.Grounded || v.Self.state == FState.Land ||
                v.Distance > 1.8f || blow == null || blow.hits.Count == 0 || !blow.hits[0].sword) return BlowRead.Pass;
            if (v.OwnPosture > .7f && !v.OwnCornered && v.Chance(.55f)) return BlowRead.Dodge;
            if (v.Chance(.58f * v.Edge)) return BlowRead.Parry;
            return v.Chance(.48f) ? BlowRead.Guard : BlowRead.Pass;
        }

        public override StyleResponse AfterParry(StyleView v)
        {
            if (v.Self != null && v.Self.HandsOnly)
                return v.Distance > 1.1f ? StyleResponse.String(StyleStep.Wait(8), StyleStep.Press(Btn.K, fwd: 1))
                    : v.Chance(.5f) ? StyleResponse.String(StyleStep.Wait(9), StyleStep.Press(Btn.K), StyleStep.Press(Btn.K))
                    : StyleResponse.String(StyleStep.Wait(9), StyleStep.Press(Btn.P), StyleStep.Press(Btn.P), StyleStep.Press(Btn.P));
            // Leave a beat for Kage to recover into Guard, then answer at the new distance.
            if (v.Distance > 1.04f)
                return StyleResponse.String(StyleStep.Wait(10), StyleStep.Press(Btn.S, fwd:1));
            if (v.Chance(.5f))
                return StyleResponse.String(StyleStep.Wait(13), StyleStep.Press(Btn.P), StyleStep.Press(Btn.S));
            return StyleResponse.String(StyleStep.Wait(10), StyleStep.Press(Btn.S, dy:-1), StyleStep.Press(Btn.P));
        }
    }
}
