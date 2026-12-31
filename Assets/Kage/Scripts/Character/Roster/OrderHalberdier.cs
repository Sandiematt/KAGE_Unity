using UnityEngine;

namespace Kage
{
    /// <summary>The Archive Pike. He can lose his turn to a light hit even in the windup of the overhead.</summary>
    public static class OrderHalberdier
    {
        public const string Id = "order_halberdier";
        public const float Edge = 2.01f; // 99 mm of the model from collar to spike

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.partSet = Id;
            d.bodyScale = 1.12f;
            d.family = WeaponFamilies.Spear;
            d.bladeLength = Edge;
            d.moveSet = family => new OrderHalberdierMoves(family);
            d.colors = new FighterColors(OrderHalberdierLook.Iron, OrderHalberdierLook.Bone, OrderHalberdierLook.Ink);
            d.ledgeWay = LedgeWay.Knocks;
            d.fightRange = 2.48f;
            d.runInBeyond = 3.65f;
            d.parryRate = .04f;
            d.evadeLimit = 1;
            d.mindsItsReach = true;
            d.oneButtonGuard = 1f;
            CloseString.Add(d, OrderHalberdierMoves.Inside, 4.2);
            CloseString.AddShove(d, OrderHalberdierMoves.Butt);
            return d;
        }
    }
}
