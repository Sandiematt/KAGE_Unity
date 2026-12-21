namespace Kage
{
    /// <summary>
    /// The Hollow Mimic (id "hollow_mimic", JS ENEMIES entry, SAN-159): the memory of Kage's own throw, first met on Act II's roads. JS stats
    /// come from the generated tables (140 health, defence 0.02, damage 0.85, the ranged AI profile, build scale 0.96). It fights with the twin
    /// family's move set and the <c>hollow_crescents</c> (ADR-0006) with no move set of its own, keeps to the ranged profile's distance and
    /// throws kunai from it (<see cref="CharacterFlags.CanThrowKunai"/>: the same knife as Kage's, from a per-fight count of five, thrown by
    /// the AI as Special + Down). Its Act II road style is <see cref="EchoMimicStyle"/> (<see cref="ActTwoRoadStyles"/>). <see cref="CharacterFlags.AshDissolve"/>: a knocked-out Hollow dissolves into violet ash. Its
    /// look is <see cref="HollowMimicPartSet"/> in the shared <see cref="HollowPalette"/>.
    /// </summary>
    public static class HollowMimic
    {
        public const string Id = "hollow_mimic";

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.partSet = Id;
            d.colors = new FighterColors(HollowPalette.Glow, HollowPalette.Eye, HollowPalette.VioletDeep);
            d.family = WeaponFamilies.Twin;
            d.flags |= CharacterFlags.CanThrowKunai | CharacterFlags.AshDissolve;
            return d;
        }
    }
}
