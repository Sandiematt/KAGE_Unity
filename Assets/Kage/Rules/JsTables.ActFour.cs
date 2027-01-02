namespace Kage.Rules
{
    public static partial class JsTables
    {
        // Act IV, Hollow Point (docs/act4-design.md). The three echoes keep the numbers of the bosses they repeat, and Tuning/health.json raises their health for
        // this act. Their fights are those bosses' own (HollowEchoes.cs). The Witness is a name on the map and nothing else.
        static readonly JsEnemy[] ActFourEnemies =
        {
            Echo("hollow_raikon", "Hollow Raikon", "Echo of the Lightning Ascendant", 640, 0.16, 1.30, 0.90, "The storm remembers you. It does not remember why it stopped."),
            Echo("hollow_akari", "Hollow Akari", "Echo of the Memory Blade", 600, 0.20, 1.55, 1.12, "Ten rings. Count them with me, as you did the last time."),
            Echo("hollow_takashi", "Hollow Takashi", "Echo of the Master's Flow", 680, 0.14, 1.30, 1.00, "You have beaten this stance once. I only know the part before that."),
            new JsEnemy
            {
                Id = "corrupted_rem", Name = "Corrupted Rem", Title = "Echo of a Brother", Type = "boss", Ai = "boss", Hp = 720, Def = 0.12, Dmg = 1.20, Speed = 1.18, Defeat = "finisher", Accent = "#C79BFF",
                Tip = "Parry the pale stars. Jump or roll from magenta. Strike his goblins back at him.",
                Taunt = "I left the sword with the boy you knew, brother. These hands are not mine. They remember you.",
                Phases = new[]
                {
                    new JsPhase { Name = "The Hollow Predator", At = 1, Aggressive = true }, new JsPhase { Name = "Arise", At = 0.65, Aggressive = true },
                    new JsPhase { Name = "Hollow Eclipse", At = 0.30, Aggressive = true },
                },
            },
            new JsEnemy { Id = "witness", Name = "The Witness", Title = "Architect of Echoes", Type = "boss", Ai = "boss", Hp = 1, Accent = "#C79BFF" },
            // Act III's mini-bosses as Hollows, with the numbers of the order_... fighters they repeat (HollowEchoes.cs).
            HollowFoe("hollow_stalker", "Hollow Stalker", "Echo of the Eaves", "agile", 140, 0.02, 1.10, 1.18),
            HollowFoe("hollow_dancer", "Hollow Dancer", "Echo of the Silent Step", "agile", 140, 0.02, 1.35, 1.18),
            HollowFoe("hollow_halberdier", "Hollow Halberdier", "Echo of the Archive Pike", "defensive", 210, 0.08, 1.00),
            HollowFoe("hollow_mute", "Hollow Mute", "Echo of the Vowed Pair", "regular", 160, 0.03, 1.00),
            HollowFoe("hollow_breaker", "Hollow Breaker", "Echo of the Plank Splitter", "heavy", 280, 0.14, 1.25, 0.90),
        };

        static JsEnemy HollowFoe(string id, string name, string title, string unit, int hp, double def, double dmg, double speed = 1)
        {
            var foe = OrderFoe(id, name, title, unit, hp, def, dmg, speed);
            foe.Family = "hollow";
            foe.Tip = id switch
            {
                "hollow_stalker" => "When the Stalker climbs, move out from under the ledge.",
                "hollow_dancer" => "Watch the Dancer's feet. Guard the kick at the end of the sway.",
                "hollow_halberdier" => "Close the gap. The hook reaches above the ledge.",
                "hollow_mute" => "The pair strike in turns. Save your counter for the second blow.",
                _ => "Step past the axe as it falls. A plank won't stop the Breaker.",
            };
            return foe;
        }

        static JsEnemy Echo(string id, string name, string title, int hp, double def, double dmg, double speed, string taunt) =>
            new JsEnemy
            {
                Tip = id switch
                {
                    "hollow_raikon" => "Move out of the lightning, then close in before he raises his blade.",
                    "hollow_akari" => "Stand on ivory. Parry the pale rings and dodge the magenta ones.",
                    _ => "Wait for the Master's last stroke before you answer.",
                },
                Id = id, Name = name, Title = title, Type = "sub", Ai = "boss", Hp = hp, Def = def, Dmg = dmg, Speed = speed, NoGrab = true, Taunt = taunt, Defeat = "finisher", Accent = "#9A6BFF",
            };
    }
}
