namespace Kage
{
    /// <summary>
    /// The Powder Bearer (id "order_powder", SAN-351), Act III's sapper of the conduits: a stout carrier with a rack of powder kegs on his back and a slow match
    /// in his teeth. He has no weapon but the arena's own keg (<see cref="ArenaThings"/>), and never runs out of them. Between all of his kind no more than two burn at
    /// once (<see cref="ArenaThings.MayLight"/>). Struck hard enough on the rack, he goes up with it. docs/act3-sprite-moves/order_powder.md.
    /// </summary>
    public static class OrderPowder
    {
        public const string Id = "order_powder";

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.partSet = Id;
            d.family = WeaponFamilies.Fists;
            d.moveSet = family => new OrderPowderMoves(family);
            d.colors = new FighterColors(OrderPowderLook.Iron, OrderPowderLook.Bone, OrderPowderLook.Ink);
            d.ledgeWay = LedgeWay.Throws;
            d.ownThing = Rules.RoadThing.Keg;
            d.ownThrow = OrderPowderMoves.Lob;
            d.fightRange = 3f;              // from where a keg still has a way to go; his profile brings him in for his fists now and then
            d.runInBeyond = 6f;
            d.attackRate = .78f;
            d.parryRate = .02f;
            d.evadeLimit = 1;
            d.mindsItsReach = true;
            d.oneButtonGuard = .9f;
            Keg(d, OrderPowderMoves.Lob, 4.6, 2.7f, 7.5f, .75f);
            Keg(d, OrderPowderMoves.Roll, 5.4, 2.1f, 5.2f, .7f);
            Keg(d, OrderPowderMoves.Leave, 7.5, 0f, 1.9f, .5f);
            CloseString.Add(d, OrderPowderMoves.Inside, 5);
            CloseString.AddShove(d, OrderPowderMoves.Kick);
            return d;
        }

        /// <summary>A keg of his own: only in a fight that has things, and only while fewer than two burn, whoever asks for it.</summary>
        static void Keg(CharacterDef d, string id, double cooldown, float near, float far, float chance)
        {
            var a = BossAbility.Reg(id, null, cooldown, near, far, chance);
            a.mayStart = f => f.ctx?.Things?.MayLight(f) == true;
            a.landsLater = true;            // it bursts when his hands are long empty, and he does not wait for that
            d.abilities.Add(id);
        }
    }
}
