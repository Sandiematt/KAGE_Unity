namespace Kage.Rules
{
    public static partial class JsTables
    {
        // SAN-314. The progression plan §3.3 supplies the four original sub-bosses. The new road foes use
        // their stand-ins' numbers until their own fights are tuned.
        static readonly JsEnemy[] ActThreeEnemies =
        {
            SubBoss("gonryu", "Gonryu", "the Gate Warden", "heavy", 420, 0.12, 1.20, heavy: true, noGrab: true),
            SubBoss("shizune", "Shizune", "the First Disciple", "defensive", 440, 0.09, 1.32),
            SubBoss("moro", "Moro", "the Conduit Warden", "ranged", 450, 0.08, 1.55),
            SubBoss("nagi", "Nagi", "the Stilled Bell", "ranged", 480, 0.10, 1.35),
            SubBoss("soma", "Soma", "the Silent Blademaster", "boss", 520, 0.12, 1.36, noGrab: true),
            OrderFoe("order_halberdier", "Order Halberdier", "defensive", 210, 0.08, 0.95),
            OrderFoe("order_stalker", "Eaves Stalker", "agile", 140, 0.02, 0.80, 1.18),
            OrderFoe("order_powder", "Powder Bearer", "ranged", 150, 0.04, 0.85),
            OrderFoe("order_mute", "Mute Twin", "regular", 160, 0.03, 0.85),
            OrderFoe("order_mirror", "Mirror Guard", "defensive", 220, 0.12, 1),
            OrderFoe("order_lamp", "Lamp Caster", "ranged", 150, 0.04, 0.85),
            OrderFoe("order_dancer", "Vow Dancer", "agile", 140, 0.02, 0.80, 1.18),
            OrderFoe("order_breaker", "Hall Breaker", "heavy", 280, 0.14, 1.15, 0.90),
            OrderFoe("order_guard", "Fortress Guard", "regular", 170, 0.054, 0.90),
        };

        static JsEnemy SubBoss(string id, string name, string title, string ai, int hp, double def, double dmg, bool heavy = false, bool noGrab = false) =>
            new JsEnemy
            {
                Id = id, Name = name, Title = title, Type = "sub", Ai = ai, Hp = hp, Def = def, Dmg = dmg,
                HeavyArmor = heavy, NoGrab = noGrab, Defeat = "finisher",
                Phases = new[] { new JsPhase { Name = "I", At = 1 }, new JsPhase { Name = "II", At = 0.5, Aggressive = true } },
            };

        static JsEnemy OrderFoe(string id, string name, string unit, int hp, double def, double dmg, double speed = 1) =>
            new JsEnemy
            {
                Id = id, Name = name, Title = "Order of Silence", Type = "regular", Family = "order", Unit = unit,
                Ai = unit, Hp = hp, Def = def, Dmg = dmg, Speed = speed, HeavyArmor = unit == "heavy",
            };
    }
}
