namespace Kage.Rules
{
    // SAN-314. StageTable lists these two chapters immediately after Akari.
    static class ActThreeStages
    {
        public static readonly CampaignChapter Prelude = new CampaignChapter
        {
            Id = "interlude2", Name = "Interlude", Title = "The Disarming", Place = "The fortress toll", Diff = 2,
            Stages = new[]
            {
                new CampaignStage
                {
                    Id = GameRules.PreludeStageId, Kind = StageKind.Stretch, Name = "Empty Hands", Location = Location.CheckpointRow,
                    Enemy = "order_guard",
                    // The toll, the guards and the stall stand apart, so the fight clears neither of the two people while they are in the picture (PreludeStaging).
                    Road = new StageRoad
                    {
                        Length = 2800, Start = 160,
                        Encounters = new[] { new RoadEncounter { X = 1400, Gate = 1900, Waves = new[] { W("order_guard"), W("order_guard") } } },
                    },
                },
            },
        };

        public static readonly CampaignChapter Fortress = new CampaignChapter
        {
            Id = "act3", Name = "Act III", Title = "The Fortress of Silence", Place = "The Order's stronghold", Diff = 3,
            Stages = new[]
            {
                Road("act3.stretch1", "The Outer Gate",
                    W("order_halberdier", "order_guard"), W("order_mirror", "order_guard"), W("order_halberdier", "order_mirror")),
                Road("act3.stretch2", "The Barbican Stairs",
                    W("order_stalker", "order_guard"), W("order_halberdier", "order_guard"), W("order_stalker", "order_halberdier")),
                Duel("act3.sub1", "gonryu"),
                Road("act3.stretch3", "The Hall of Records",
                    W("order_mute", "order_mute"), W("order_lamp", "order_guard"), W("order_mute", "order_mute", "order_lamp")),
                Duel("act3.sub2", "shizune"),
                Road("act3.stretch4", "The Conduit Galleries",
                    W("order_powder", "order_guard"), W("order_breaker", "order_guard"), W("order_breaker", "order_powder")),
                Road("act3.stretch5", "The Pump House",
                    W("order_powder", "order_dancer"), W("order_breaker", "order_dancer"), W("order_breaker", "order_powder", "order_dancer")),
                Duel("act3.sub3", "moro"),
                Road("act3.stretch6", "The Silent Belfry",
                    W("order_mute", "order_mute"), W("order_lamp", "order_stalker"), W("order_mute", "order_mute", "order_lamp")),
                Duel("act3.sub4", "nagi"),
                Road("act3.stretch7", "The Lord's Barracks",
                    W("order_halberdier", "order_mirror"), W("order_dancer", "order_mirror"), W("order_halberdier", "order_dancer", "order_mirror")),
                Road("act3.stretch8", "The Last Stair",
                    W("order_stalker", "order_halberdier"), W("order_breaker", "order_stalker"), W("order_breaker", "order_halberdier", "order_stalker")),
                Duel("act3.sub5", "soma"),
                new CampaignStage
                {
                    Id = "act3.boss", Kind = StageKind.Boss, Name = "Takashi, the Master's Flow", Location = Location.Fortress,
                    Enemy = "takashi", Foe = "Takashi", FoeTitle = "the Master's Flow", Kanji = "父", ComingSoon = true,
                },
            },
        };

        static CampaignStage Duel(string id, string enemy)
        {
            var foe = JsTables.Enemy(enemy);
            return new CampaignStage
            {
                Id = id, Kind = StageKind.SubBoss, Name = foe.Name + ", " + foe.Title, Location = Location.Fortress,
                Enemy = enemy, Foe = foe.Name, FoeTitle = foe.Title,
            };
        }

        // Provisional waves until SAN-356. Each encounter keeps one wave and the road uses at most three foe sets.
        static string[] W(params string[] foes) => foes;

        static CampaignStage Road(string id, string name, string[] first, string[] second, string[] third) =>
            new CampaignStage
            {
                Id = id, Kind = StageKind.Stretch, Name = name, Location = Location.Fortress, Enemy = first[0],
                Road = new StageRoad
                {
                    Length = 6000, Start = 160,
                    Encounters = new[]
                    {
                        new RoadEncounter { X = 1000, Gate = 1650, Waves = new[] { first } },
                        new RoadEncounter { X = 2600, Gate = 3300, Waves = new[] { second } },
                        new RoadEncounter { X = 4200, Gate = 5000, Waves = new[] { third } },
                    },
                },
            };
    }
}
