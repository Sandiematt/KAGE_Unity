namespace Kage
{
    /// <summary>
    /// Akari's small attack pattern (ADR-0012 foe style): the scythe only, never a kick, a punch, a throw or a ninja step. Her full fight
    /// (docs/akari.md) is not built; this is the pattern her painted look fights with until it is.
    /// <list type="bullet">
    /// <item>Too close for the long staff: she steps back out to scythe range.</item>
    /// <item>At scythe range she now and then holds, the blade low, and lets Kage choose.</item>
    /// <item>At scythe range: the reaping sweep into the rising cut (Iai Draw into Rising Moon), or the reaping sweep alone.</item>
    /// <item>Further off she walks in.</item>
    /// </list>
    /// The step-back, the reaping sweep and the walk fire whenever their range holds, so the shared AI never picks an attack for her: it
    /// keeps only her guard and parry, and its own follow-ups after a hit are off (<see cref="SharedFollowUps"/>). The two cuts carry the plain blade trail every sword cut has and nothing more.
    /// </summary>
    public sealed class AkariStyle : FoeStyle
    {
        /// <summary>Metres between the fighters: inside <see cref="Near"/> the staff is too long to cut with; out to <see cref="Far"/> the scythe reaches.</summary>
        public const float Near = .9f, Far = 1.9f;

        public const string StepBackRule = "too close for the staff: steps back to scythe range";
        public const string HoldRule = "at scythe range: holds, the blade low";
        public const string ReapRiseRule = "at scythe range: the reaping sweep into the rising cut";
        public const string ReapRule = "at scythe range: the reaping sweep";
        public const string ApproachRule = "out of reach: walks in";

        /// <summary>The only moves her pattern plays: Iai Draw (the reaping sweep) and Rising Moon (the rising cut).</summary>
        public static readonly string[] Moves = { "iai", "risingMoon" };

        public AkariStyle()
        {
            Rule(StepBackRule, StyleResponse.StepOut(14))
                .Within(0f, Near);

            Rule(HoldRule, StyleResponse.String(StyleStep.Wait(24)))
                .Within(Near, Far).Chance(.25f).Cooldown(100);

            Rule(ReapRiseRule, StyleResponse.String(StyleStep.Press(Btn.S), StyleStep.Press(Btn.S)))
                .Within(Near, Far).Chance(.45f).Cooldown(70);

            Rule(ReapRule, StyleResponse.Move(Btn.S))
                .Within(Near, Far);

            Rule(ApproachRule, StyleResponse.StepIn(10))
                .Within(Far, 99f);
        }

        /// <summary>No jump after the rising cut into an air cut, and no chain into Kage Cleave (its shockwave): her strings are the presses above.</summary>
        public override bool SharedFollowUps => false;
    }
}
