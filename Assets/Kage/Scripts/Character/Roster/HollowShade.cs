namespace Kage
{
    /// <summary>
    /// The Hollow Shade (id "hollow_shade", JS ENEMIES entry): a memory echo that fights like the man it remembers. JS stats from
    /// the generated tables (160 health, defence 0.03, damage 0.85, the cutter blade), the regular AI profile. The katana family
    /// gives it its blade, grip and stance, but it fights with moves of its own (<see cref="HollowShadeMoves"/>), timed from its
    /// drawings. Its look is <see cref="HollowShadePartSet"/> in the shared
    /// <see cref="HollowPalette"/>.
    /// </summary>
    public static class HollowShade
    {
        public const string Id = "hollow_shade";

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.partSet = Id;
            d.colors = new FighterColors(HollowPalette.Glow, HollowPalette.Eye, HollowPalette.VioletDeep);
            d.family = "katana";
            d.moveSet = HollowShadeMoves.Build;
            // chest to chest, and out of it when he is crowded or has been pressed for long
            CloseString.Add(d, HollowShadeMoves.ColdHands, 2.8);
            CloseString.Add(d, HollowShadeMoves.BreathOnHim, 3.4);
            CloseString.AddShove(d, HollowShadeMoves.ShoveId);
            return d;
        }
    }
}
