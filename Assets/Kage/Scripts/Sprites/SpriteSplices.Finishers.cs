using System.Linq;

namespace Kage.CombatLab
{
    public static partial class SpriteSplices
    {
        /// <summary>
        /// The sets of the second phase's weapons. None of them has a finisher of its own: he kills with his hands and feet (<see cref="Finishers.WeaponOf(string, string)"/>,
        /// <see cref="ChainExecutions.FamilyOf"/>), and they borrow the drawings those are cut from.
        /// </summary>
        static readonly string[] SecondPhase =
        {
            "KageKannuki", "KageHibari", "KageTetsugan", "KageYamaneko", "KageShiranui", "KageKurokiba", "KageNisshoku", "KageRyujin", "KageTenkai",
        };

        /// <summary>
        /// The quick finishers of a sub-boss (Finishers.Thunderclap, Hailfall, BrokenGate), out of the drawings the mini-bosses' longer ones are cut from. One exposure is four frames and has
        /// three drawings, as in the sources: what is faster is that only the last of each windup and the first of each recoil are left.
        /// </summary>
        static void QuickFinishers(Table t)
        {
            const string fists = SpriteClips.FinisherPunchBarrage, legs = SpriteClips.FinisherLegCombo, cross = SpriteClips.FinisherKnockoutBlow;
            foreach (string set in new[] { "Kage", "KageKagetsu", "KageShizuka", "KageBare", "KageTsubame", "KageOnikiri",
                         "KageMizuchi", "KageNichirin", "KageYamigama", "KageIwakudaki", "KageTachi", "KageYari" }.Concat(SecondPhase))
            {
                t.For(set).Clip(Finishers.Thunderclap).Cut(fists, 1, 5).Cut(legs, 8, 11).Cut(legs, 15, 17).Cut(legs, 21, 32).Strikes(3, 7, 10, 16).As("unarmed");
                t.Clip(Finishers.Hailfall).Cut(fists, 1, 5).Cut(fists, 8, 9).Cut(fists, 13, 14).Cut(fists, 18, 19).Cut(fists, 22, 29).Cut(fists, 33, 36)
                    .Strikes(3, 6, 8, 10, 15).As("unarmed");
                t.Clip(Finishers.BrokenGate).Cut(legs, 1, 5).Cut(legs, 8, 11).Cut(fists, 13, 14).Cut(cross, 3, 13).Strikes(3, 7, 10, 14).As("unarmed");
            }
        }

        /// <summary>
        /// The kills of a chained execution (Finishers.Chain.cs), out of the drawings of each weapon's own blows. Each begins wound up or already on his way, since the one before it
        /// goes straight over into it, lands its first blow on the fourth exposure at the earliest (he is carried to the victim until then) and keeps three exposures or more after
        /// the last. Every strike is one of its source, so the picture that lands is the one drawn to. No sheet is added: 37 drawings a second at the least, most of them 45 and over.
        /// </summary>
        static void Takedowns(Table t)
        {
            foreach (string set in new[] { "Kage", "KageKagetsu", "KageShizuka" })
            {
                t.For(set).Clip(Finishers.PassingMoon).Cut("SwallowRun", 0, 1).Cut("SlideSlash", 1, 5).Cut("Noto", 5, 8).Strikes(4).EachAsDrawn();
                t.Clip(Finishers.StillHeart).Cut("SwallowRun", 0, 1).Cut("StormWheel", 1, 3).Cut("Thrust", 2, 7).Strikes(3, 6).EachAsDrawn();
                t.Clip(Finishers.CrossedRain).Cut("CrossCut", 0, 4).Cut("HeavyOverhead", 1, 1).Cut("HeavyOverhead", 3, 7).Strikes(3, 6).EachAsDrawn();
                t.Clip(Finishers.ReedCutter).Cut("LowSweepSpin", 0, 4).Cut("SpinSlashHigh", 3, 7).Strikes(3, 6).EachAsDrawn();
            }

            t.For("KageTsubame").Clip(Finishers.SwallowsWake).Cut("twin.fang1", 0, 0).Cut("twin.lowSlice", 1, 4).Cut("twin.dashThrough", 2, 7).Strikes(3, 6).EachAsDrawn();
            t.Clip(Finishers.FallingScissors).Cut("twin.dashThrough", 0, 2).Cut("twin.fang3", 2, 3).Cut("twin.fang4", 1, 7).Strikes(3, 7).EachAsDrawn();
            t.Clip(Finishers.TwoHearts).Cut("twin.dashThrough", 0, 1).Cut("twin.fang4", 1, 4).Cut("twin.lunge", 2, 7).Strikes(4, 7).EachAsDrawn();

            foreach (string set in new[] { "KageMizuchi", "KageYari" })
            {
                t.For(set).Clip(Finishers.RiverStake).Cut("spear.sweep", 1, 5).Cut("spear.skewer", 4, 9).Strikes(3, 6).EachAsDrawn();
                t.Clip(Finishers.RunThrough).Cut("spear.lunge", 1, 10).Strikes(4).EachAsDrawn();
                t.Clip(Finishers.CrescentFall).Cut("spear.dashSkewer", 1, 1).Cut("spear.vault", 1, 4).Cut("spear.crescentCleave", 4, 9).Strikes(3, 6).EachAsDrawn();
            }
            // the golden Yari cuts where the others thrust, and has its own drawings of the same three
            t.For("KageNichirin").Clip(Finishers.RiverStake).Cut("nichirin.orbit", 1, 5).Cut("spear.skewer", 4, 9).Strikes(3, 6).EachAsDrawn();
            t.Clip(Finishers.RunThrough).Cut("spear.jab", 0, 0).Cut("nichirin.rush", 0, 6).Cut("nichirin.cut", 8, 9).Strikes(4).EachAsDrawn();
            t.Clip(Finishers.CrescentFall).Cut("nichirin.rush", 1, 1).Cut("nichirin.rise", 2, 5).Cut("nichirin.fall", 5, 10).Strikes(3, 6).EachAsDrawn();

            t.For("KageYamigama").Clip(Finishers.ReeledMoon).Cut("chain.pull", 1, 11).Strikes(3, 7).EachAsDrawn();
            t.Clip(Finishers.HookAndHarvest).Cut("chain.dashHook", 1, 5).Cut("chain.reapUp", 3, 8).Strikes(3, 6).EachAsDrawn();
            t.Clip(Finishers.TurningSickle).Cut("chain.crescentLift", 1, 5).Cut("chain.counterReap", 1, 6).Strikes(3, 5).EachAsDrawn();

            t.For("KageOnikiri").Clip(Finishers.SkyAndEarth).Cut("cleaver.sweep", 1, 5).Cut("cleaver.overhead", 6, 11).Strikes(3, 6).EachAsDrawn();
            t.Clip(Finishers.HalvingStroke).Cut("cleaver.charge", 1, 5).Cut("cleaver.hack", 1, 6).Strikes(3, 6).EachAsDrawn();
            t.Clip(Finishers.OniRising).Cut("cleaver.slam", 2, 12).Strikes(4).EachAsDrawn();
            // the hammer fights in the cleaver's family, with drawings of its own
            t.For("KageIwakudaki").Clip(Finishers.SkyAndEarth).Cut("iwakudaki.shinBreaker", 1, 5).Cut("iwakudaki.smash", 6, 11).Strikes(3, 6).EachAsDrawn();
            t.Clip(Finishers.HalvingStroke).Cut("iwakudaki.ironRam", 1, 5).Cut("cleaver.hack", 1, 6).Strikes(3, 7).EachAsDrawn();
            t.Clip(Finishers.OniRising).Cut("iwakudaki.break", 1, 11).Strikes(4).EachAsDrawn();

            t.For("KageTachi").Clip(Finishers.Moonfall).Cut("tachi.sweep", 2, 6).Cut("tachi.overhead", 5, 10).Strikes(3, 6).EachAsDrawn();
            t.Clip(Finishers.ThunderNeedle).Cut("tachi.cut1", 2, 6).Cut("tachi.thrust", 3, 8).Strikes(3, 6).EachAsDrawn();
            t.Clip(Finishers.ThunderPass).Cut("tachi.sweep", 0, 9).Strikes(5).EachAsDrawn();

            // his empty-handed set borrows these from his katana's, which therefore has them too
            foreach (string set in new[] { "Kage", "KageBare" })
            {
                const string fists = SpriteClips.FinisherPunchBarrage, legs = SpriteClips.FinisherLegCombo, cross = SpriteClips.FinisherKnockoutBlow;
                t.For(set).Clip(Finishers.BrokenReed).Cut("Grab", 1, 2).Cut("Uppercut", 1, 3).Cut("PalmStrike2", 1, 6).Strikes(3, 6).As("unarmed");
                t.Clip(Finishers.KneeGate).Cut(fists, 1, 4).Cut(legs, 8, 14).Strikes(3, 6).As("unarmed");
                t.Clip(Finishers.HeelGate).Cut(legs, 1, 5).Cut("SpinKick", 1, 7).Strikes(3, 7).As("unarmed");
                t.Clip(Finishers.IronCross).Cut(fists, 1, 4).Cut(cross, 5, 11).Strikes(3, 5).As("unarmed");
            }
            // the two of them that need no drawing but the finishers' own, which every set of the second phase borrows
            foreach (string set in SecondPhase)
            {
                const string fists = SpriteClips.FinisherPunchBarrage, legs = SpriteClips.FinisherLegCombo, cross = SpriteClips.FinisherKnockoutBlow;
                t.For(set).Clip(Finishers.KneeGate).Cut(fists, 1, 4).Cut(legs, 8, 14).Strikes(3, 6).As("unarmed");
                t.Clip(Finishers.IronCross).Cut(fists, 1, 4).Cut(cross, 5, 11).Strikes(3, 5).As("unarmed");
            }
        }
    }
}
