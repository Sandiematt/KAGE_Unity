using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Hall Breaker, heavy of the Lord's barracks: bare to the waist, quick for his size and careless of himself. No armour stops a light blow on him but in the
    /// windup of the chop and the leap. He breaks ledges out from under Kage (<see cref="LedgeWay.Breaks"/>).
    /// </summary>
    public static class OrderBreaker
    {
        public const string Id = "order_breaker";
        public const float BodyScale = 1.25f;
        /// <summary>Metres of the skeleton from the collar of the axe to the middle of its edge: 62.4 mm of the model at 49.24 to the metre.</summary>
        public const float Edge = 1.267f;

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.partSet = Id;
            d.bodyScale = BodyScale;
            d.family = WeaponFamilies.Cleaver;
            d.bladeLength = Edge;
            d.moveSet = family => new OrderBreakerMoves(family);
            d.colors = new FighterColors(OrderBreakerLook.Iron, OrderBreakerLook.Bone, OrderBreakerLook.Ink);
            d.flags &= ~CharacterFlags.Armour;      // the JS "heavy" is closed in plate; he wears none
            d.defense = .05f;
            d.speedMul = 1.04f;
            d.mass = 1.7f;
            d.ledgeWay = LedgeWay.Breaks;
            d.fightRange = 1.95f;
            d.runInBeyond = 2.9f;
            d.parryRate = .02f;
            d.evadeLimit = 1;
            d.mindsItsReach = true;
            d.oneButtonGuard = 1f;
            CloseString.Add(d, OrderBreakerMoves.Inside, 4);
            CloseString.AddShove(d, OrderBreakerMoves.KickId);
            return d;
        }
    }
}
