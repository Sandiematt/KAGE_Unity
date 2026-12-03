namespace Kage
{
    /// <summary>
    /// Young Rem's fighting style in the Interlude spar (SAN-160, ADR-0012): the gifted, impulsive, competitive younger brother running the
    /// family form faster than Kage can. A light foe style on the shared AI: three rules and nothing else. The JS file (41-styles/young_rem.js)
    /// redesigned as situation → response; its habit-reading (<c>youngRemMash</c>) is not ported, because he is no sub-boss: he has no
    /// defensive read (<see cref="FoeStyle.ReadBlow"/> stays <see cref="BlowRead.Pass"/>) and no rule asks the Act II reader about Kage.
    /// <list type="bullet">
    /// <item>From a few steps away, with the family form in his legs: dash in, the rising cut (Iai Draw into Rising Moon), then up after it
    /// for the air cut. He comes down on the far side of Kage's guard and lands: that landing is the opening.</item>
    /// <item>Close in: two quick light cuts, the JS <c>weapon, weapon</c> string.</item>
    /// <item>Kage in the air: the rising cut straight at him.</item>
    /// <item>Now and then he skips back to see what Kage does: a bout, not a fight.</item>
    /// </list>
    /// The lesson the player reads: "Rem runs the family form faster than you. Block the rising cut, then punish his landing."
    /// </summary>
    public sealed class YoungRemStyle : FoeStyle
    {
        /// <summary>The tip the spar shows the player.</summary>
        public const string Tip = "Rem runs the family form faster than you. Block the rising cut, then punish his landing.";

        public const string FormRule = "the family form: dash in, the rising cut, then up for the air cut";
        public const string LightCutsRule = "close in: two quick light cuts";
        public const string AirborneRule = "Kage in the air: the rising cut at him";
        public const string SkipRule = "a bout, not a fight: skips back to see what Kage does";

        public YoungRemStyle()
        {
            Rule(AirborneRule, StyleResponse.Move(Btn.S))
                .Within(0f, 2.2f).KageAirborne().Chance(0.8f).Cooldown(60);

            Rule(FormRule, StyleResponse.String(
                    StyleStep.Dash(1),
                    StyleStep.Press(Btn.S), StyleStep.Wait(4), StyleStep.Press(Btn.S),
                    StyleStep.Press(Btn.None, fwd: 1, dy: 1),
                    StyleStep.Press(Btn.S)))
                .Within(1.4f, 3.2f).Chance(0.6f).Cooldown(150);

            Rule(LightCutsRule, StyleResponse.String(StyleStep.Press(Btn.P), StyleStep.Press(Btn.P)))
                .Within(0f, 1.5f).Chance(0.5f).Cooldown(45);

            Rule(SkipRule, StyleResponse.StepOut(18))
                .Within(0f, 2.2f).Chance(0.2f).Cooldown(90);
        }
    }
}
