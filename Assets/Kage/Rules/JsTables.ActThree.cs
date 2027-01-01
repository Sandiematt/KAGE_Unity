namespace Kage.Rules
{
    public static partial class JsTables
    {
        // SAN-314. The progression plan §3.3 supplies the four original sub-bosses. The new road foes began
        // with their stand-ins' numbers; what a blow of theirs costs was measured against Act II's Ward (SAN-358).
        static readonly JsEnemy[] ActThreeEnemies =
        {
            SubBoss("gonryu", "Gonryu", "the Gate Warden", "heavy", 420, 0.12, 1.20,
                "I am the bar across this gate. Push if you like; nothing passes until it breaks.",
                "The Shut Gate", "The Broken Gate", heavy: true, noGrab: true),
            SubBoss("shizune", "Shizune", "the First Disciple", "defensive", 440, 0.09, 1.32,
                "I held the master's stance before you could lift wood. Show me a line I do not know.",
                "The Lesson", "The Examination"),
            SubBoss("moro", "Moro", "the Conduit Warden", "ranged", 450, 0.08, 1.55,
                "Watch your footing down here. Every line in this hall is live, and I hold the switch.",
                "Live Line", "Short Circuit", heavy: true, noGrab: true),
            SubBoss("nagi", "Nagi", "the Stilled Bell", "ranged", 480, 0.10, 1.35,
                "The bronze has no tongue left, yet the hall still answers. Listen, while you still can.",
                "The Toll", "The Hush"),
            SubBoss("soma", "Soma", "the Silent Blademaster", "boss", 520, 0.12, 1.36,
                "No guard has heard him speak. Answer the first draw cleanly — few get a second breath.",
                "One Cut", "Two Breaths", noGrab: true),
            // The boss. Of his four phases the bar shows three: he draws his sword in the middle of the first.
            new JsEnemy
            {
                Id = "takashi", Name = "Takashi", Title = "the Master's Flow", Type = "boss", Ai = "boss", Hp = 680, Def = 0.14, Dmg = 1.15, NoGrab = true, Defeat = "finisher", Accent = "#DFAC4F",
                Taunt = "You came all this way with my stance under your feet. Show me what is yours.",
                Phases = new[]
                {
                    new JsPhase { Name = "The Silent War Hero", At = 1 }, new JsPhase { Name = "The Master's Flow", At = 0.80, Aggressive = true },
                    new JsPhase { Name = "The Echo Susanoo", At = 0.66, Aggressive = true }, new JsPhase { Name = "Infinite Silence", At = 0.33, Aggressive = true },
                },
            },
            OrderFoe("order_halberdier", "Order Halberdier", "Archive Pike", "defensive", 210, 0.08, 1.00),
            OrderFoe("order_stalker", "Eaves Stalker", "Rafter Scout", "agile", 140, 0.02, 1.10, 1.18),
            OrderFoe("order_powder", "Powder Bearer", "Conduit Sapper", "ranged", 150, 0.04, 1.30),
            OrderFoe("order_mute", "Mute Twin", "Vowed Pair", "regular", 160, 0.03, 1.00),
            OrderFoe("order_mirror", "Mirror Guard", "Bronze Shield", "defensive", 175, 0.04, 1.15),
            OrderFoe("order_lamp", "Lamp Caster", "Gallery Torch", "ranged", 150, 0.04, 0.85),
            OrderFoe("order_dancer", "Vow Dancer", "Silent Step", "agile", 140, 0.02, 1.35, 1.18),
            OrderFoe("order_breaker", "Hall Breaker", "Plank Splitter", "heavy", 280, 0.14, 1.25, 0.90),
            OrderFoe("order_guard", "Fortress Guard", "Outer Gate Watch", "regular", 170, 0.054, 0.90),
        };

        static JsEnemy SubBoss(string id, string name, string title, string ai, int hp, double def, double dmg,
            string taunt, string phase1, string phase2, bool heavy = false, bool noGrab = false) =>
            new JsEnemy
            {
                Id = id, Name = name, Title = title, Type = "sub", Ai = ai, Hp = hp, Def = def, Dmg = dmg,
                Taunt = taunt, HeavyArmor = heavy, NoGrab = noGrab, Defeat = "finisher",
                Phases = new[] { new JsPhase { Name = phase1, At = 1 }, new JsPhase { Name = phase2, At = 0.5, Aggressive = true } },
            };

        static JsEnemy OrderFoe(string id, string name, string title, string unit, int hp, double def, double dmg, double speed = 1) =>
            new JsEnemy
            {
                Id = id, Name = name, Title = title, Type = "regular", Family = "order", Unit = unit,
                Ai = unit, Hp = hp, Def = def, Dmg = dmg, Speed = speed, HeavyArmor = unit == "heavy",
            };
    }
}
