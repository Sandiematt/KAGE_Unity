namespace Kage
{
    /// <summary>
    /// The Hollow Mimic (id "hollow_mimic", JS ENEMIES entry, SAN-159): the memory of Kage's own throw, first met on Act II's roads. JS stats
    /// come from the generated tables (140 health, defence 0.02, damage 0.85, the ranged AI profile, build scale 0.96). It carries the twin
    /// family's <c>hollow_crescents</c> (ADR-0006) and fights with moves of its own (<see cref="HollowMimicMoves"/>). It keeps to the ranged
    /// profile's distance and throws kunai from it (<see cref="CharacterFlags.CanThrowKunai"/>: five a fight, for its own throw and for the same
    /// quick one as Kage's, which the AI presses as Special + Down). Its Act II road style is <see cref="EchoMimicStyle"/>
    /// (<see cref="ActTwoRoadStyles"/>). <see cref="CharacterFlags.AshDissolve"/>: a knocked-out Hollow dissolves into violet ash. Its look is
    /// <see cref="HollowMimicPartSet"/> in the shared <see cref="HollowPalette"/>.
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
            d.moveSet = HollowMimicMoves.Build;
            d.flags |= CharacterFlags.CanThrowKunai | CharacterFlags.AshDissolve;
            // chest to chest, and out of it when he is crowded or has been pressed for long
            CloseString.Add(d, HollowMimicMoves.RingAndAnkle, 2.6);
            CloseString.Add(d, HollowMimicMoves.NoRoom, 3.8);
            CloseString.AddShove(d, HollowMimicMoves.ShoveId);
            return d;
        }
    }
}
