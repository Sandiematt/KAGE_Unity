using System.Linq;

namespace Kage.CombatLab
{
    public static partial class SpriteSplices
    {
        static partial void OfKage(Table t)
        {
            Takedowns(t);               // SpriteSplices.Finishers.cs

            // The old katana guard caught the blow with an empty fist. Brace the sword in both hands, tip it up
            // into the blow, hold it overhead, then roll the edge out and settle behind the same guard.
            foreach (string set in new[] { "Kage", "KageKagetsu", "KageShizuka" })
            {
                // Three pictures lie in that exposure, a hand's breadth apart at the point: he breathes behind the blade, as he did behind the fist.
                t.For(set).Clip("Block").Hold("StormWheel", 3, 0, 5).Hold("StormWheel", 3, 1, 4).Hold("StormWheel", 3, 2, 5).Hold("StormWheel", 3, 1, 4).As("none").Loops();
                t.Clip("Parry").Cut("StormWheel", 3, 4).Cut("LightCut3", 3, 3)
                    .Cut("SwordFlurry", 7, 7).Cut("AirDiveSlash", 6, 6).Cut("StormWheel", 3, 3).As("none");
            }

            // Catch on the crossed steel, the cleaver's flat or the hammer haft before giving under the blow.
            // The three longer weapons used to end by lowering the weapon to idle even with Guard still down.
            foreach (string set in new[] { "KageTsubame", "KageOnikiri", "KageIwakudaki" })
                t.For(set).Clip("Parry").Cut("Block", 3, 3).Cut("Parry", 0, 4);
            t.For("KageMizuchi").Clip("Parry").Cut("Block", 3, 3).Cut("Parry", 0, 3).Cut("Block", 3, 3);
            t.For("KageNichirin").Clip("Parry").Cut("Parry", 0, 3).Cut("Block", 2, 3);
            t.For("KageYamigama").Clip("Parry").Cut("Block", 3, 3).Cut("Parry", 0, 3).Cut("Block", 3, 3);

            // These drawings keep both hands free on every set, including the old painted-hair loans to Tachi
            // and Yari. His ordinary kicks would put the equipped weapon back into his hand between punches.
            foreach (string set in new[] { "Kage", "KageKagetsu", "KageShizuka", "KageBare", "KageTsubame", "KageOnikiri",
                         "KageMizuchi", "KageNichirin", "KageYamigama", "KageIwakudaki", "KageTachi", "KageYari" }.Concat(SecondPhase))
            {
                const string fists = SpriteClips.FinisherPunchBarrage, legs = SpriteClips.FinisherLegCombo, cross = SpriteClips.FinisherKnockoutBlow;
                t.For(set).Clip(Finishers.BreakingWave).Cut(fists, 0, 11).Cut(legs, 2, 32)
                    .Strikes(4, 9, 14, 20, 26, 35).As("unarmed");
                t.Clip(Finishers.RisingReed).Cut(legs, 0, 12).Cut(fists, 0, 36)
                    .Strikes(4, 10, 17, 22, 27, 32, 39).As("unarmed");
                t.Clip(Finishers.IronGate).Cut("Grab", 0, 5).Cut(fists, 0, 16).Cut(legs, 2, 12).Cut(cross, 0, 13)
                    .Strikes(10, 15, 20, 25, 31, 40).As("unarmed");
                t.Clip(Finishers.TurningSky).Cut(cross, 0, 12).Cut(fists, 12, 21).Cut("Throw", 2, 9)
                    .Cut(legs, 7, 19).Cut("Grab", 5, 7).Strikes(6, 15, 20, 23, 34, 40).As("unarmed");
            }
        }
    }
}
