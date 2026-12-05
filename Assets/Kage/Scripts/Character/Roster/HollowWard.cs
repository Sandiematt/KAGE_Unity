namespace Kage
{
    /// <summary>
    /// The Hollow Ward (id "hollow_ward", JS ENEMIES entry, SAN-159): the memory of a door that stays shut, first met on Act II's roads. JS
    /// stats come from the generated tables (210 health, defence 0.08, damage 0.95, the defensive AI profile, build scale 1.04). It fights with
    /// the spear family's move set and the <c>temple_staff</c> (ADR-0006) with no move set of its own; the defensive profile guards often, so
    /// the road asks for a throw or a guard-break. Its Act II road style is <see cref="EchoWardStyle"/> (<see cref="ActTwoRoadStyles"/>). <see cref="CharacterFlags.AshDissolve"/>: a knocked-out Hollow dissolves into
    /// violet ash. Its look is <see cref="HollowWardPartSet"/> in the shared <see cref="HollowPalette"/>.
    /// </summary>
    public static class HollowWard
    {
        public const string Id = "hollow_ward";

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.partSet = Id;
            d.colors = new FighterColors(HollowPalette.Glow, HollowPalette.Eye, HollowPalette.VioletDeep);
            d.family = WeaponFamilies.Spear;
            d.flags |= CharacterFlags.AshDissolve;
            return d;
        }
    }
}
