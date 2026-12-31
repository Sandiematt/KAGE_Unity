namespace Kage
{
    /// <summary>
    /// The Lamp Caster (id "order_lamp", SAN-361), Act III's keeper of the galleries' lamps: a tall hooded figure with an iron lamp on a crook, and the one foe of the roads who fights
    /// from afar with fire. The fire lies on the floor for a moment and moves Kage from one level to another (<see cref="LampFires"/>, which never shuts the last way). Close by there is
    /// the iron foot of the pole. The keeper can't climb and casts upwards. docs/act3-sprite-moves/order_lamp.md.
    /// </summary>
    public static class OrderLamp
    {
        public const string Id = "order_lamp";
        /// <summary>From the upper fist to the lamp, and as far to the iron foot, before the body's scale.</summary>
        public const float Pole = 1.07f;
        public const float BodyScale = 1.12f;

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.partSet = Id;
            d.bodyScale = BodyScale;
            d.family = WeaponFamilies.Spear;
            d.bladeLength = Pole;
            d.moveSet = family => new OrderLampMoves(family);
            d.colors = new FighterColors(OrderLampLook.Iron, OrderLampLook.Bone, OrderLampLook.Ink);
            d.ledgeWay = LedgeWay.Throws;
            d.ownThrow = OrderLampMoves.Lob;
            d.runInBeyond = 6.2f;
            d.attackRate = .85f;
            d.parryRate = .03f;
            d.evadeLimit = 1;
            d.mindsItsReach = true;
            Cast(d, OrderLampMoves.Tongue, 4.4, 2.2f, 5.4f, .8f);
            Cast(d, OrderLampMoves.Lob, 5.2, 2.6f, 7.5f, .75f);
            // Close up there are three quick answers: the foot of the pole when Kage's string is spent, the string of it when he stays, and the ring that throws him out.
            var butt = BossAbility.Reg(OrderLampMoves.Butt, null, 2.4, 0f, CloseQuarters.AnswerFar, .8f, CloseQuarters.Spent);
            butt.reactive = true;
            d.abilities.Add(OrderLampMoves.Butt);
            CloseString.Add(d, OrderLampMoves.Inside, 4.6);
            CloseString.AddShove(d, OrderLampMoves.Ring);
            d.oneButtonGuard = .9f;        // one button over and over is met with the guard up, then parried, then thrown out
            return d;
        }

        /// <summary>A cast: only while fewer than <see cref="LampFires.Most"/> of all the keepers' fires burn.</summary>
        static void Cast(CharacterDef d, string id, double cooldown, float near, float far, float chance)
        {
            var a = BossAbility.Reg(id, null, cooldown, near, far, chance);
            a.mayStart = f => LampFires.MayCast(f);
            a.landsLater = true;            // the fire strikes when the lamp is long home again
            d.abilities.Add(id);
        }
    }
}
