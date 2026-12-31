using UnityEngine;

namespace Kage
{
    /// <summary>The Fortress Guard. One uniform and sabre drill serve both watches on a road.</summary>
    public static class OrderGuard
    {
        public const string Id = "order_guard";
        public const float Edge = .58f; // 28.4 mm from the guard to the point in the Blender model

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.partSet = Id;
            d.family = WeaponFamilies.Katana;
            d.weaponId = "cutter_blade";
            d.bladeLength = Edge;
            d.colors = new FighterColors(Color.white, Color.white, OrderPalette.SilverDark);
            d.moveSet = family => new OrderGuardMoves(family);
            d.runInBeyond = 2.2f;
            d.evadeLimit = 1;
            d.mindsItsReach = true;
            d.oneButtonGuard = .6f;
            d.ledgeWay = LedgeWay.Climbs;
            CloseString.Add(d, OrderGuardMoves.Inside, 3.2);
            return d;
        }

        /// <summary>Every second guard on a road waits for an opening. Change only the private spawn copy.</summary>
        internal static void Wait(CharacterDef d)
        {
            d.aiProfile = "defensive";
            d.attackRate = .72f;
            d.runInBeyond = 0f;
            d.oneButtonGuard = .65f;
        }
    }
}
