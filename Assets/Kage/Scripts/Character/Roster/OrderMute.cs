namespace Kage
{
    /// <summary>Both guards use the same drawing. Their sleeve knots follow different elbows.</summary>
    public static class OrderMute
    {
        public const string Id = "order_mute";
        public const float Edge = .658f;

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.partSet = Id;
            d.family = WeaponFamilies.Katana;
            d.weaponId = "cutter_blade";
            d.bladeLength = Edge;
            d.moveSet = family => new OrderMuteMoves(family);
            d.colors = new FighterColors(OrderMuteLook.Iron, OrderMuteLook.Bone, OrderMuteLook.Ink);
            d.ledgeWay = LedgeWay.Leaps;
            d.fightRange = 1.18f;
            d.runInBeyond = 2.35f;
            d.attackRate = .84f;
            d.parryRate = .05f;
            d.evadeLimit = 1;
            d.mindsItsReach = true;
            d.oneButtonGuard = 1f;
            d.armStrikes = true;            // the edge begins past a Kage who touches him: the arm behind it meets him there
            CloseString.Add(d, OrderMuteMoves.Inside, 4.6);
            return d;
        }
    }
}
