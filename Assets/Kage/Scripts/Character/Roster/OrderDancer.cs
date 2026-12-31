using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Vow Dancer (id "order_dancer", SAN-362), a barefoot fighter of the belfry who laid down every weapon with the vow. It fights with the legs alone, out of a
    /// sway that never stops, and the hand that goes to the boards tells which kick comes. docs/act3-sprite-moves/order_dancer.md.
    /// </summary>
    public static class OrderDancer
    {
        public const string Id = "order_dancer";
        /// <summary>Blows of Kage's in a row after which it goes under the next one, and frames he has had to be seen in a blow before it does so unasked.</summary>
        const int TakesThree = 3, Sees = 9;

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.partSet = Id;
            d.family = WeaponFamilies.Fists;
            d.moveSet = family => new OrderDancerMoves(family);
            d.colors = new FighterColors(OrderDancerLook.Iron, OrderDancerLook.Bone, OrderDancerLook.Ink);
            d.ledgeWay = LedgeWay.Climbs;
            d.fightRange = 1.16f;
            d.runInBeyond = 2.6f;
            d.attackRate = .85f;
            d.parryRate = .02f;
            d.evadeLimit = 1;
            d.mindsItsReach = true;
            d.oneButtonGuard = 1f;
            CloseString.Add(d, OrderDancerMoves.Inside, 3.6);
            CloseString.AddShove(d, OrderDancerMoves.Push);
            // Under a high or level blow with one hand down, and the heel answers it. A low blow is the answer to that.
            var slip = BossAbility.Reg(OrderDancerMoves.Slip, null, 5, 0f, 1.5f, .5f, Under);
            slip.reactive = true;
            slip.escapeAfterHits = TakesThree;
            slip.escapeIf = (self, _) => AIInputSource.Of(self) is { PressesOn: true, passive: false } && self.Grounded && self.opponent is { Grounded: true } kage &&
                Mathf.Abs(kage.Pos.x - self.Pos.x) <= 1.5f;
            d.abilities.Add(OrderDancerMoves.Slip);
            return d;
        }

        /// <summary>Kage is in front of it in a blow that has been seen, that will land soon, and that passes over somebody low.</summary>
        static bool Under(Fighter self, Fighter kage)
        {
            if (self == null || kage == null || !self.Grounded || !kage.Grounded || !kage.IsAttacking || kage.move == null || kage.move.isThrow || kage.moveFrame < Sees) return false;
            if ((kage.Pos.x - self.Pos.x) * self.facing <= 0f) return false;
            foreach (var w in kage.move.hits)
                if (w.from > kage.moveFrame) return w.level is not (HitLevel.Low or HitLevel.Unblockable) && w.from - kage.moveFrame >= 3 && w.to - kage.moveFrame <= OrderDancerMoves.UnderTo;
            return false;
        }
    }
}
