namespace Kage
{
    /// <summary>
    /// The Hollow Ward (id "hollow_ward", JS ENEMIES entry, SAN-159): the memory of a door that stays shut, first met on Act II's roads. JS
    /// stats come from the generated tables (210 health, defence 0.08, damage 0.95, the defensive AI profile, build scale 1.04). It holds the
    /// <c>temple_staff</c> of the spear family (ADR-0006) and fights with moves of its own, <see cref="HollowWardMoves"/>
    /// (docs/act2-sprite-moves/hollow_ward.md): a staff master who keeps Kage at the point, throws out whoever gets past it, and answers what it
    /// has turned aside. The defensive profile guards often, so the road asks for a throw, a heavy blow or a guard-break. Its Act II road style is
    /// <see cref="EchoWardStyle"/> (<see cref="ActTwoRoadStyles"/>). <see cref="CharacterFlags.AshDissolve"/>: a knocked-out Hollow dissolves into
    /// violet ash. Its look is <see cref="HollowWardPartSet"/> in the shared <see cref="HollowPalette"/>.
    /// </summary>
    public static class HollowWard
    {
        public const string Id = "hollow_ward";
        /// <summary>Metres: where it stands and strikes from. The point of its Drawn Bolt lands well past this.</summary>
        public const float FightRange = 1.75f;

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.partSet = Id;
            d.colors = new FighterColors(HollowPalette.Glow, HollowPalette.Eye, HollowPalette.VioletDeep);
            d.family = WeaponFamilies.Spear;
            d.moveSet = HollowWardMoves.Build;
            d.fightRange = FightRange;
            d.flags |= CharacterFlags.AshDissolve;
            // chest to chest, and out of it when he is crowded or has been pressed for long
            CloseString.Add(d, HollowWardMoves.Threshold, 2.8);
            CloseString.Add(d, HollowWardMoves.DoorJamb, 3.8);
            CloseString.AddShove(d, HollowWardMoves.ShoveId);
            return d;
        }
    }
}
