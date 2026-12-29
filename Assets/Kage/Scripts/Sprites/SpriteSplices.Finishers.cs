namespace Kage.CombatLab
{
    public static partial class SpriteSplices
    {
        /// <summary>
        /// The quick finishers of a sub-boss (Finishers.Thunderclap, Hailfall, BrokenGate), out of the drawings the mini-bosses' longer ones are cut from. One exposure is four frames and has
        /// three drawings, as in the sources: what is faster is that only the last of each windup and the first of each recoil are left.
        /// </summary>
        static void QuickFinishers(Table t)
        {
            const string fists = SpriteClips.FinisherPunchBarrage, legs = SpriteClips.FinisherLegCombo, cross = SpriteClips.FinisherKnockoutBlow;
            foreach (string set in new[] { "Kage", "KageKagetsu", "KageShizuka", "KageBare", "KageTsubame", "KageOnikiri",
                         "KageMizuchi", "KageNichirin", "KageYamigama", "KageIwakudaki", "KageTachi", "KageYari" })
            {
                t.For(set).Clip(Finishers.Thunderclap).Cut(fists, 1, 5).Cut(legs, 8, 11).Cut(legs, 15, 17).Cut(legs, 21, 32).Strikes(3, 7, 10, 16).As("unarmed");
                t.Clip(Finishers.Hailfall).Cut(fists, 1, 5).Cut(fists, 8, 9).Cut(fists, 13, 14).Cut(fists, 18, 19).Cut(fists, 22, 29).Cut(fists, 33, 36)
                    .Strikes(3, 6, 8, 10, 15).As("unarmed");
                t.Clip(Finishers.BrokenGate).Cut(legs, 1, 5).Cut(legs, 8, 11).Cut(fists, 13, 14).Cut(cross, 3, 13).Strikes(3, 7, 10, 14).As("unarmed");
            }
        }
    }
}
