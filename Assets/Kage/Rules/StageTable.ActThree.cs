namespace Kage.Rules
{
    // SAN-314. StageTable lists these two chapters immediately after Akari.
    static partial class ActThreeStages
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
            Id = "act3", Name = "Act III", Title = "The Fortress of Silence", Place = "The Order's stronghold", Diff = 3, BossArt = "takashi",
            Stages = new[]
            {
                // Numbers. The Mirror Guard alone, then with one guard: somebody with bare hands can come through. After that he comes with more and more of them. The arena's
                // ledge, chain, crate and jar lie before the place where its fight begins, so that they are learned in peace.
                Road("act3.stretch1", "The Outer Gate",
                    Flat(W("order_mirror"), W("order_mirror", "order_guard"), W("order_guard", "order_mirror", "order_guard")),
                    In(TollYard, 800, W("order_mirror", "order_guard", "order_guard"), W("order_mirror", "order_guard", "order_mirror"), W("order_guard", "order_mirror", "order_guard")),
                    Flat(W("order_mirror", "order_guard", "order_mirror"), W("order_guard", "order_mirror", "order_mirror", "order_guard"))),
                // Climbing. The Eaves Stalker fights from the road first, and has the perch over the stairs in the last fight.
                Road("act3.stretch2", "The Barbican Stairs",
                    Flat(W("order_stalker"), W("order_guard", "order_stalker")),
                    Flat(W("order_mirror", "order_guard"), W("order_guard", "order_stalker", "order_guard"), W("order_mirror", "order_stalker")),
                    In(BarbicanSteps, W("order_stalker", "order_guard"), W("order_stalker", "order_mirror", "order_guard"), W("order_guard", "order_stalker", "order_guard"),
                        W("order_stalker", "order_mirror", "order_stalker", "order_guard"))),
                Duel("act3.sub1", "gonryu"),
                // Reach. The Halberdier holds the long aisle and hooks up through the shelves over it; get inside his point.
                Road("act3.stretch3", "The Hall of Records",
                    Flat(W("order_halberdier"), W("order_halberdier", "order_guard"), W("order_mirror", "order_guard", "order_halberdier")),
                    In(RecordShelves, W("order_halberdier", "order_guard"), W("order_stalker", "order_halberdier", "order_guard"), W("order_halberdier", "order_guard", "order_halberdier")),
                    Flat(W("order_stalker", "order_mirror", "order_guard"), W("order_halberdier", "order_mirror", "order_guard"),
                        W("order_halberdier", "order_stalker", "order_guard", "order_halberdier"))),
                Duel("act3.sub2", "shizune"),
                // Numbers. Fire on the floor while a crowd presses: the Lamp Caster behind them is the one to go for. Never two of them in a wave.
                Road("act3.stretch4", "The Conduit Galleries",
                    Flat(W("order_lamp"), W("order_guard", "order_lamp", "order_guard"), W("order_halberdier", "order_guard", "order_mirror", "order_guard")),
                    In(ConduitPipes, W("order_lamp", "order_guard"), W("order_mirror", "order_lamp", "order_guard"), W("order_guard", "order_lamp", "order_guard", "order_stalker")),
                    Flat(W("order_halberdier", "order_lamp", "order_guard"), W("order_mirror", "order_guard", "order_stalker", "order_guard"),
                        W("order_halberdier", "order_lamp", "order_halberdier", "order_guard"))),
                // Climbing. Kegs against high ground: his come up to Kage, and Kage's go down on him. Never two Powder Bearers with a Stalker.
                Road("act3.stretch5", "The Pump House",
                    Flat(W("order_powder"), W("order_powder", "order_guard")),
                    In(PumpTowers, W("order_guard", "order_powder", "order_guard"), W("order_powder", "order_mirror", "order_guard"), W("order_stalker", "order_guard", "order_stalker", "order_guard")),
                    Flat(W("order_halberdier", "order_lamp", "order_guard"), W("order_powder", "order_guard", "order_powder")),
                    In(Sump, W("order_powder", "order_lamp", "order_guard"), W("order_guard", "order_stalker", "order_powder"),
                        W("order_powder", "order_halberdier", "order_powder", "order_guard"))),
                Duel("act3.sub3", "moro"),
                // Rhythm. The Vow Dancer's kicks out of the sway, on beams where a sweep or a cartwheel changes who stands higher.
                Road("act3.stretch6", "The Silent Belfry",
                    Flat(W("order_dancer"), W("order_guard", "order_dancer")),
                    In(BellFrame, W("order_dancer", "order_stalker", "order_guard"), W("order_lamp", "order_dancer", "order_guard"), W("order_dancer", "order_guard", "order_dancer")),
                    Flat(W("order_mirror", "order_guard", "order_dancer", "order_guard"), W("order_powder", "order_guard", "order_powder")),
                    In(BellLoft, W("order_stalker", "order_guard", "order_stalker", "order_guard"), W("order_dancer", "order_lamp", "order_guard"),
                        W("order_dancer", "order_stalker", "order_dancer", "order_guard"))),
                Duel("act3.sub4", "nagi"),
                // Numbers. The whole barracks turns out behind the Hall Breaker, and he takes the planks from under Kage's feet.
                Road("act3.stretch7", "The Lord's Barracks",
                    Flat(W("order_breaker"), W("order_guard", "order_breaker", "order_guard"), W("order_mirror", "order_guard", "order_halberdier", "order_guard")),
                    In(Bunks, W("order_breaker", "order_guard"), W("order_breaker", "order_dancer", "order_guard")),
                    In(WeaponRacks, W("order_powder", "order_breaker", "order_guard"), W("order_halberdier", "order_breaker", "order_guard")),
                    Flat(W("order_mirror", "order_guard", "order_dancer", "order_guard"), W("order_breaker", "order_guard", "order_breaker"),
                        W("order_breaker", "order_mirror", "order_halberdier", "order_guard"))),
                // Climbing. The Mute Twins, then everybody met on the way up here, mostly mini-bosses among themselves, and the stair itself for the end.
                Road("act3.stretch8", "The Last Stair",
                    Flat(W("order_mute", "order_mute"), W("order_mute", "order_mute", "order_guard")),
                    In(TwoLandings, W("order_mirror", "order_stalker", "order_guard"), W("order_lamp", "order_halberdier", "order_guard"), W("order_mute", "order_dancer", "order_mute")),
                    Flat(W("order_halberdier", "order_breaker"), W("order_mute", "order_guard", "order_mute")),
                    In(FoldingStair, W("order_stalker", "order_dancer", "order_lamp"), W("order_breaker", "order_powder", "order_guard"),
                        W("order_mute", "order_breaker", "order_stalker", "order_mute"))),
                Duel("act3.sub5", "soma"),
                new CampaignStage
                {
                    Id = "act3.boss", Kind = StageKind.Boss, Name = "Takashi, the Master's Flow", Location = Location.Fortress,
                    Enemy = "takashi", Foe = "Takashi", FoeTitle = "the Master's Flow", Kanji = "父",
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

        static string[] W(params string[] foes) => foes;

        // The eight roads (SAN-356, docs/act3-design.md). Each is about one mini-boss, who comes alone in its first wave. Of two roads before
        // one sub-boss one is of numbers and ends on the open road, and one is of climbing and ends in its arena. Tools/kage_roads.py checks all of it.

        /// <summary>One fight of a road: its waves, and what it is fought on.</summary>
        sealed class Stand
        {
            public string[][] Waves;
            public System.Func<double, RoadArena> Arena = _ => new RoadArena();
            /// <summary>From the arena's left end to where the fight begins.</summary>
            public double Enter;
        }

        static Stand Flat(params string[][] waves) => new Stand { Waves = waves, Enter = 700 };

        /// <summary>In a climbing arena (StageTable.ActThree.Arenas.cs), made for its place on the road.</summary>
        static Stand In(System.Func<double, RoadArena> arena, params string[][] waves) => In(arena, 320, waves);

        static Stand In(System.Func<double, RoadArena> arena, double enter, params string[][] waves) => new Stand { Waves = waves, Arena = arena, Enter = enter };

        /// <summary>
        /// Lays the fights out along the road: each has the 1500 px that a gate shuts (<see cref="StretchData.ArenaWidth"/>), and <see cref="Breath"/> of empty road lies before it.
        /// </summary>
        static CampaignStage Road(string id, string name, params Stand[] fights)
        {
            var encounters = new RoadEncounter[fights.Length];
            double left = Breath;
            for (int i = 0; i < fights.Length; i++, left += Wide + Breath)
                encounters[i] = new RoadEncounter { X = left + fights[i].Enter, Gate = left + Wide, Waves = fights[i].Waves, Arena = fights[i].Arena(left) };
            return new CampaignStage
            {
                Id = id, Kind = StageKind.Stretch, Name = name, Location = Location.Fortress, Enemy = fights[0].Waves[0][0],
                Road = new StageRoad { Length = left + 100, Start = 160, Encounters = encounters },
            };
        }

        const double Wide = 1500, Breath = 500;
    }
}
