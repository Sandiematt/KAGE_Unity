using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Eaves Stalker (id "order_stalker", SAN-350), Act III's hunter of the roofs: iron claws on hands and feet, bent double under a cape of tiles. It looks for height
    /// (<see cref="LedgeWay.Hunts"/>), leaves it to strike, and goes back up. On a flat road it leaps, and comes off the walls. docs/act3-sprite-moves/order_stalker.md.
    /// </summary>
    public static class OrderStalker
    {
        public const string Id = "order_stalker";
        /// <summary>A claw from the knuckles to its point.</summary>
        public const float Claw = .27f;
        /// <summary>Metres it hops back to a wall from, and how far off Kage may be for the kick that comes of it.</summary>
        const float ToWall = 1.3f, FromWall = 1.7f, OverRoad = 4.3f;

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.partSet = Id;
            d.family = WeaponFamilies.Twin;
            d.bladeLength = Claw;
            d.moveSet = family => new OrderStalkerMoves(family);
            d.colors = new FighterColors(OrderStalkerLook.Iron, OrderStalkerLook.Bone, OrderStalkerLook.Ink);
            d.ledgeWay = LedgeWay.Hunts;
            d.fightRange = 1.12f;
            d.runInBeyond = 2.5f;
            d.attackRate = .85f;
            d.parryRate = .03f;
            d.evadeLimit = 1;
            d.mindsItsReach = true;
            d.oneButtonGuard = .9f;
            CloseString.Add(d, OrderStalkerMoves.Inside, 5);
            BossAbility.Reg(OrderStalkerMoves.Wall, null, 6, FromWall, OverRoad, .8f, (self, foe) => WallAt(self, foe) != null);
            d.abilities.Add(OrderStalkerMoves.Wall);
            return d;
        }

        /// <summary>The end of the stage close behind it, or null. A ledge's end is no wall to cling to.</summary>
        internal static float? WallAt(Fighter self, Fighter foe)
        {
            if (self == null || foe == null || self.FloorLedge != null) return null;
            bool right = foe.Pos.x < self.Pos.x;
            float wall = right ? self.StageRight : self.StageLeft;
            return Mathf.Abs(wall - self.Pos.x) <= ToWall ? wall : null;
        }
    }
}
