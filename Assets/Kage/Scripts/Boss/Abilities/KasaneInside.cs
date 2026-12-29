using static Kage.KasaneAbilities;

namespace Kage
{
    /// <summary>
    /// Kasane chest to chest, three strings in each phase besides Countersign, Dotted Line, Collateral and Dead Weight (the owner, 2026-12-29; docs/act2-sprite-moves/kasane.md). In "The
    /// Ledger" the chain is wound round his fist and he strikes with that, his heel and the sickle's ring. In "Balanced Accounts" he hauls Kage onto his knee, takes his feet away
    /// with the weight, and settles from above. How they are written: <see cref="BlowString"/>.
    /// </summary>
    static class KasaneInside
    {
        /// <summary>Its beats (<see cref="KasaneAbilities.Beats"/>), let go three frames before the first blow.</summary>
        static MoveDef Told(this MoveDef m) => Beats(m, m.hits[0].from - 3);

        internal static void Register()
        {
            MoveDef sign = Signed(new MoveDef(Countersign, "Countersign", 73)), line = SignHere(), boot = FinalNotice();
            MoveDef horns = CollateralBlows(), weight = DeadWeightBlows(), chain = ForeclosureShove(), scoop = Garnishment(), haul = ExecutionString();

            // ---------------------------------------------------------------- The Ledger
            // The fist with the chain on it, the heel on his foot, and the ring of the sickle in his ribs.
            BlowString.Inside(new MoveDef(WoundFist, "Wound Fist", 98)
                .Take(sign, 0, 25, 0).Light(3, .4f, 20)
                .Take(line, 7, 25, 27).Light(3, .3f, 20)
                .Take(sign, 26, 44, 49).Last(6)
                .Key(98, KasaneMoves.Ledger(), Ease.InOutQuad).Travel(74, 90, -.30f).Told().Sword(), 3.4, 1.2f);

            // His way out with a blow: the foot is pinned, he looks down, and the boot sends him to the end of the chain.
            BlowString.Inside(new MoveDef(Overdue, "Overdue", 86)
                .Take(line, 0, 25, 0).Light(3, .2f, 20)
                .Take(boot, 7, 29, 30).Last(6, 4.4f)
                .Key(86, KasaneMoves.Ledger(), Ease.InOutQuad).Travel(56, 72, -.45f).Told(), 4.6, .9f).WayOut();

            // The ring first, and then the elbow from above, later than he thinks.
            BlowString.Inside(new MoveDef(StampedTwice, "Stamped Twice", 90)
                .Take(sign, 26, 44, 9).Light(3, .4f, 20)
                .Take(line, 27, 50, 31).Last(6)
                .Key(90, KasaneMoves.Ledger(), Ease.InOutQuad).Travel(66, 82, -.30f).Told().Fx(31, 31, FxKind.Glint).Sword(), 3.8);

            // ---------------------------------------------------------------- Balanced Accounts
            // A yank on the chain, onto the knee, and his horns.
            BlowString.Inside(new MoveDef(HauledIn, "Hauled In", 74)
                .Take(haul, 0, 29, 0).Light(5, .2f, 20)
                .Take(horns, 26, 46, 32).Last(10, 2.6f)
                .Key(74, KasaneMoves.Balance(), Ease.InOutQuad).Travel(56, 69, -.28f).Told().Accent(8, GarnishHaulCue), 3.4, 1.2f);

            // The weight along the deck behind his ankles, and while he finds his feet it goes up over his head.
            BlowString.Inside(new MoveDef(TrippedUp, "Tripped Up", 84)
                .Take(scoop, 0, 30, 0).Light(4, -.4f, 22).Reach(0f)
                .Chain(42, .38f, -90f).Extend(0, 0f)
                .Take(weight, 27, 53, 35, 1.6f).Last(10)
                .Key(84, KasaneMoves.Balance(), Ease.InOutQuad).Travel(65, 79, -.28f).Told().Accent(34, DeadLiftCue).Sword(), 4.0);

            // The iron in his fist, his horns, and the taut chain that throws him off: his way out with a blow.
            BlowString.Inside(new MoveDef(CompoundInterest, "Compound Interest", 96)
                .Take(weight, 0, 25, 0).Light(4, .4f, 20)
                .Take(horns, 27, 46, 31).Light(5, .3f, 20)
                .Take(chain, 7, 29, 54).Last(9, 4.4f)
                .Key(96, KasaneMoves.Balance(), Ease.InOutQuad).Travel(78, 91, -.40f).Told().Sword(), 4.8, .9f).WayOut();
        }

        /// <summary>From how far along the chain it strikes: from his fist, for whoever stands inside it.</summary>
        static MoveDef Reach(this MoveDef m, float from) { m.hits[m.hits.Count - 1].bladeFrom = from; return m; }

        internal static void Strings()
        {
            var t = ActTwoSubBossLadder.Kasane;
            t.Chain(Countersign, WoundFist, Hook, DottedLine, Flick);
            t.Chain(DottedLine, StampedTwice, Countersign, Flick);
            t.Chain(WoundFist, StampedTwice, Hook, Flick);
            t.Chain(StampedTwice, Overdue, Countersign, Sweep);
            t.Chain(Overdue, Flick, Sweep, Chain);
            t.Chain(Collateral, TrippedUp, DeadWeight, DoubleEntry);
            t.Chain(DeadWeight, HauledIn, Collateral, Garnish);
            t.Chain(HauledIn, DoubleEntry, TrippedUp, CompoundInterest);
            t.Chain(TrippedUp, HauledIn, CompoundInterest, Garnish);
            t.Chain(CompoundInterest, Garnish, Slam, Step);
        }
    }
}
