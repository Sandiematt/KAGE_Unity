namespace Kage.CombatLab
{
    /// <summary>
    /// The close-range strings and answers of Act I's sub-bosses (CloseQuarters.Strings.cs), cut together from the drawings of the blows they are made of. A cut runs from the
    /// windup of a blow to where the next one takes the weapon over: the butt of a staff that has just struck is where the hook behind the knee begins. Each needs as many
    /// exposures as its frames ask for (about one to four frames), or SubBossDrawingRateTests finds it slower than 45 drawings a second.
    /// </summary>
    public static partial class SpriteSplices
    {
        static partial void OfActOne(Table t)
        {
            QuickFinishers(t);          // SpriteSplices.Finishers.cs
            Deflects(t);

            t.For("Kuroe");
            t.Clip(CloseQuarters.HookAndShove).Cut("kuroe.shortStrokes", 0, 2).Cut("kuroe.shortStrokes", 7, 9).Cut("kuroe.sumiBarai", 2, 8).Cut("kuroe.haftShove", 1, 9).Strikes(4, 10, 16).As("palm");
            t.Clip(CloseQuarters.StrikeOut).Cut("kuroe.haftShove", 0, 7).Cut("kuroe.shomenDrop", 2, 11).Strikes(4, 11).As("palm");
            t.Clip(CloseQuarters.FinalNotice).Cut("kuroe.shortStrokes", 0, 3).Cut("kuroe.stampSeal", 10, 12).Cut("spear.kick", 1, 8).Strikes(4, 9).As("palm");
            t.Clip(CloseQuarters.RedLine).Cut("kuroe.shortStrokes", 0, 9).Cut("kuroe.stampSeal", 1, 8).Cut("kuroe.sumiNidan", 7, 14).Strikes(4, 8, 14, 20).As("palm");
            t.Clip(CloseQuarters.TurnedPage).Cut("kuroe.shortStrokes", 0, 2).Cut("kuroe.shortStrokes", 7, 10).Cut("kuroe.haftShove", 7, 9).Strikes(4).As("palm");

            t.For("Garan");
            t.Clip(CloseQuarters.TwinGates).Cut("garan.tsuppari", 0, 0).Cut("garan.tsuppari", 4, 12).Cut("garan.gedanCombo", 9, 17).Strikes(4, 7, 12);
            t.Clip(CloseQuarters.CollarTie).Cut("garan.tsuppari", 0, 0).Cut("garan.tsuppari", 4, 9).Cut("garan.tsuppari", 21, 24).Strikes(4);
            t.Clip(CloseQuarters.Pestle).Cut("garan.grindstone", 0, 0).Cut("garan.grindstone", 7, 10).Cut("garan.threshingKnee", 1, 15).Strikes(3, 9, 15);
            t.Clip(CloseQuarters.HornToll).Cut("garan.grindstone", 0, 0).Cut("garan.grindstone", 7, 8).Cut("garan.grindstone", 12, 18).Strikes(5);
            t.Clip(CloseQuarters.ReapAndRam).Cut("cleaver.lowHack", 0, 6).Cut("garan.hornRam", 1, 10).Strikes(4, 12).As("palm");
            t.Clip(CloseQuarters.HiltStorm).Cut("garan.butcherBlock", 0, 7).Cut("cleaver.lowHack", 1, 6).Cut("garan.butcherBlock", 12, 19).Strikes(5, 11, 17);
            t.Clip(CloseQuarters.HornsAndGate).Cut("garan.hornRam", 0, 8).Cut("garan.storm", 7, 18).Strikes(6, 13);
            t.Clip(CloseQuarters.TollGate).Cut("garan.butcherBlock", 0, 6).Cut("garan.butcherBlock", 12, 19).Strikes(5, 10);

            t.For("Hisame");
            t.Clip(CloseQuarters.GutterKnee).Cut("hisame.partingFan", 0, 5).Cut("twin.kick1", 1, 5).Cut("hisame.thunderFold", 6, 13).Strikes(3, 8, 13).As("palm");
            t.Clip(CloseQuarters.FlashFlood).Cut("hisame.patter", 0, 8).Cut("hisame.partingFan", 1, 5).Cut("hisame.patter", 12, 19).Strikes(4, 7, 11, 17);
            t.Clip(CloseQuarters.Eddy).Cut("twin.sweep", 0, 5).Cut("hisame.eavesElbow", 3, 11).Strikes(3, 9);
            t.Clip(CloseQuarters.Cloudburst).Cut("hisame.rainScissors", 0, 10).Cut("twin.kick1", 1, 5).Cut("hisame.rainLift", 1, 11).Strikes(4, 8, 13, 19).As("palm");
            t.Clip(CloseQuarters.PassingShower).Cut("hisame.eavesElbow", 0, 5).Cut("twin.fang2", 0, 7).Strikes(9).As("slash");

            t.For("Shiden");
            t.Clip(CloseQuarters.Breach).Cut("shiden.shortDrill", 0, 0).Cut("shiden.shortDrill", 11, 16).Cut("shiden.yieldingPoint", 2, 12).Strikes(4, 11);
            t.Clip(CloseQuarters.FerruleReap).Cut("shiden.shortDrill", 0, 5).Cut("shiden.sojutsuSweep", 1, 13).Strikes(4, 10, 14);
            t.Clip(CloseQuarters.BootDrill).Cut("shiden.hobnail", 0, 7).Cut("shiden.shortDrill", 7, 11).Cut("shiden.kneeCheck", 1, 10).Strikes(5, 10, 16);
            t.Clip(CloseQuarters.LastDrill).Cut("shiden.shortDrill", 0, 5).Cut("shiden.hobnail", 1, 6).Cut("shiden.gateSplitter", 2, 9).Cut("shiden.makiOtoshi", 10, 17).Strikes(4, 10, 16, 22);
            t.Clip(CloseQuarters.TurnedHaft).Cut("shiden.shortDrill", 0, 5).Cut("shiden.shortDrill", 11, 18).Strikes(4, 9);
        }

        /// <summary>
        /// Their parries (the owner, 2026-12-29: "the sub bosses are not even deflecting our attacks"). They had none: a blow turned aside looked like one stopped by the guard. The first
        /// picture is the guard that catches it, the next beat his blade away, and they come back into their stance. Garan has two, one with his gauntlets and one with the cleaver in
        /// his hands (the stance "storm").
        /// </summary>
        static void Deflects(Table t)
        {
            t.For("Kuroe").Clip("Parry").Cut("Block", 4, 4).Cut("kuroe.haftShove", 5, 8).As("none");               // the haft driven forward against his blade
            t.For("Hisame").Clip("Parry").Cut("Block", 4, 4).Cut("hisame.rainGust", 4, 6).Cut("hisame.rainGust", 8, 9).As("none");        // both fans flung open
            t.For("Garan").Clip("Parry").Cut("Block", 3, 3).Cut("garan.gateLift", 9, 12).As("none");              // the forearm turns the blade over his brow
            t.Clip("Parry@storm").Cut("Block@storm", 3, 3).Cut("cleaver.hack2", 5, 8).As("none");                 // the cleaver sweeps it down and away
            t.For("Shiden").Clip("Parry").Cut("Block", 3, 3).Cut("shiden.makiOtoshi", 4, 5).Cut("spear.poke2", 4, 5).As("none");         // the shaft wound over it and down
        }
    }
}
