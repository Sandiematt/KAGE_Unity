namespace Kage.CombatLab
{
    /// <summary>What Takashi does that is cut from his own drawings (docs/act3-sprite-moves/takashi.md).</summary>
    public static partial class SpriteSplices
    {
        static partial void OfActThree(Table t)
        {
            t.For("Takashi");
            // the grip that closed on nothing: his hand shuts on the air, stays there a moment, and comes back the way it went
            t.Clip(TakashiAbilities.GripMissed).Cut(TakashiAbilities.Grip, 0, 7).Cut(TakashiAbilities.Grip, 7, 7).Cut(TakashiAbilities.Grip, 7, 7).Cut(TakashiAbilities.Grip, 7, 7).Cut(TakashiAbilities.Grip, 6, 6)
                .Cut(TakashiAbilities.Grip, 5, 5).Cut(TakashiAbilities.Grip, 4, 4).Cut(TakashiAbilities.Grip, 3, 3).Cut(TakashiAbilities.Grip, 2, 2).Cut(TakashiAbilities.Grip, 1, 1).Cut(TakashiAbilities.Grip, 0, 0)
                .Cut(TakashiAbilities.Grip, 0, 0);
            // the draw that erases: he goes low as for the step, waits there twice as long while the ring glints, and is through
            t.Clip(TakashiAbilities.Erasure).Cut(TakashiAbilities.FlashStep, 0, 9).Cut(TakashiAbilities.FlashStep, 5, 9).Cut(TakashiAbilities.FlashStep, 10, 14).Cut(TakashiAbilities.FlashStep, 15, 42).Strikes(20);
            // the elbow, held in Kage's guard, and then the fist that the giant's follows
            t.Clip(TakashiAbilities.ColossalTrap).Cut(TakashiAbilities.Collarbone, 0, 4).Cut(TakashiAbilities.Collarbone, 5, 5).Cut(TakashiAbilities.Collarbone, 5, 5).Cut(TakashiAbilities.Collarbone, 5, 5)
                .Cut(TakashiAbilities.Collarbone, 5, 5).Cut(TakashiAbilities.TitanGauntlet, 16, 54).Strikes(3).As("palm");
        }
    }
}
