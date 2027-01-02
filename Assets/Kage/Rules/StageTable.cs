using System.Collections.Generic;

namespace Kage.Rules
{
    // The stage table (SAN-137, ADR-0011): the Prologue and Act I as Unity's own data. It replaced the JS export's campaign table with the
    // same values (the parity test, StageTableParityTests), apart from what the screenplay rewrote: stage names, chapter titles, locations
    // and clue positions. Road positions are JS pixels, as the JS game authored them; StretchData turns them into metres (JsUnits, ADR-0010).
    // Edit the values here. Readers go through GameRules (Chapters, Stages, Stage, Chapter) and StretchData.FromStage, never this class.

    /// <summary>The kinds of stage in this scope. <see cref="Spar"/> is the Interlude's (SAN-158): one round that nobody wins.</summary>
    public static class StageKind
    {
        public const string Stretch = "stretch", SubBoss = "subboss", Boss = "boss", Spar = "spar";
    }

    /// <summary>What a clue's document is drawn as (SAN-133: one kind of document per clue type).</summary>
    public enum ClueKind
    {
        /// <summary>A recording machine with its waveform (violet for the broken recording, gold for Takashi's).</summary>
        Recording,
        /// <summary>A photograph (the scratched photograph of the three brothers).</summary>
        Photograph,
        /// <summary>A handwritten letter on aged paper (Takashi's torn note).</summary>
        Letter,
        /// <summary>A close-up of the cut stone pillar with its two crossed cuts.</summary>
        SwordMarks,
        /// <summary>A charred report with blacked-out lines.</summary>
        Report,
    }

    /// <summary>Gear a stage grants the first time it is cleared (helmets are kept in the data; <see cref="GameRules.GrantStageReward"/> grants weapons and armour).</summary>
    public sealed class StageReward
    {
        public string[] Weapons = new string[0], Helmets = new string[0], Armors = new string[0];
    }

    /// <summary>An encounter on a road. Positions are JS pixels.</summary>
    public sealed class RoadEncounter
    {
        /// <summary>Road position (px) where the encounter starts (its trigger).</summary>
        public double X;
        /// <summary>Road position (px) of the gate that holds Kage until the encounter is cleared.</summary>
        public double Gate;
        /// <summary>Foe ids, one list per wave, in the order the waves arrive.</summary>
        public string[][] Waves = new string[0][];
        /// <summary>The ledges and climbs it is fought on (RoadArena.cs, ADR-0018). Empty: a flat floor.</summary>
        public RoadArena Arena = new RoadArena();
    }

    /// <summary>A tutorial prompt on a road (GLOSSARY: tutorial prompt). <see cref="Step"/> is a <see cref="PromptStep"/> id.</summary>
    public sealed class RoadPrompt
    {
        public string Step;
        /// <summary>Road position (px) that shows the prompt.</summary>
        public double At;
        public string Hint;
        /// <summary>The practice partner's character id for a step practised against a slow foe, else null.</summary>
        public string Partner;
    }

    /// <summary>A clue lying on a road (GLOSSARY: clue). Its story scene is a road scene of the story script that opens its document.</summary>
    public sealed class RoadClue
    {
        public string Id, Label;
        public ClueKind Kind;
        /// <summary>Road position (px).</summary>
        public double X;
        /// <summary>The colour of the prop's glow as hex, or null for the kind's own (Takashi's recording glows gold where the broken recording glows violet).</summary>
        public string Tint;
    }

    /// <summary>A road prop placed on a stretch road (JS pixels; SAN-161). Pure data: the road builder turns it into scene props.</summary>
    public sealed class RoadProp
    {
        public string Type;
        /// <summary>Road position (px).</summary>
        public double X;
        public bool Alt;
        public bool Unfinished;
        public string Text;
    }

    /// <summary>The road of a stretch stage. Positions are JS pixels.</summary>
    public sealed class StageRoad
    {
        public double Length, Start;
        /// <summary>After this many gates, replace the first group of foes with the last. The next encounter belongs to both groups so loading can overlap play. Zero loads the road together.</summary>
        public int SwapAfterGate;
        public RoadEncounter[] Encounters = new RoadEncounter[0];
        public RoadPrompt[] Prompts = new RoadPrompt[0];
        public RoadClue[] Clues = new RoadClue[0];
        public RoadProp[] Props = new RoadProp[0];
    }

    /// <summary>One stage of the campaign map.</summary>
    public sealed class CampaignStage
    {
        public string Id, Kind, Name;
        /// <summary>Map recommendation, zero when there is none.</summary>
        public int RecommendedPower;
        /// <summary>The id of the chapter it belongs to (filled from the table).</summary>
        public string Chapter;
        public Location Location;
        /// <summary>The foe a boss stage fights; on a road, its headline foe (the campaign card and the results read its type).</summary>
        public string Enemy;
        /// <summary>A boss stage's foe name and title (null on a road).</summary>
        public string Foe, FoeTitle;
        /// <summary>The foe's kanji for her/his record on the campaign card (e.g. "霧" for Akari), or null.</summary>
        public string Kanji;
        public StageReward Reward;
        /// <summary>The story scene ids that open and close the stage (scenes of the story script, <c>&lt;stage&gt;.before</c> and <c>&lt;stage&gt;.after</c>); null when it has none.</summary>
        public string SceneBefore, SceneAfter;
        /// <summary>The road of a stretch stage; null on a boss stage.</summary>
        public StageRoad Road;
        /// <summary>True when the stage sits on the map as a preview only ("Coming soon"): never playable, reachable or clearable (SAN-161).</summary>
        public bool ComingSoon;
    }

    /// <summary>A chapter of the campaign, including interludes and previews.</summary>
    public sealed class CampaignChapter
    {
        public string Id, Name, Title, Place;
        /// <summary>Chapter difficulty tier: scales coins and XP.</summary>
        public int Diff;
        /// <summary>The act boss's art key ("raikon", "akari") for the campaign card, or null when the chapter has no act boss.</summary>
        public string BossArt;
        public CampaignStage[] Stages = new CampaignStage[0];
    }

    public static class StageTable
    {
        const string Tutorial = "hollow_tutorial";

        static string[] W(params string[] foes) => foes;

        static RoadProp[] RepeatBlock(double from, double period, int count, params (string type, double dx, bool alt, bool unfinished, string text)[] block)
        {
            var list = new List<RoadProp>(count * block.Length);
            for (int i = 0; i < count; i++)
            {
                double x0 = from + i * period;
                foreach (var b in block)
                    list.Add(new RoadProp { Type = b.type, X = x0 + b.dx, Alt = b.alt, Unfinished = b.unfinished, Text = b.text });
            }
            return list.ToArray();
        }

        /// <summary>The chapters in story order, each with its stages in play order.</summary>
        public static readonly CampaignChapter[] Chapters =
        {
            new CampaignChapter
            {
                Id = "prologue", Name = "Prologue", Title = "The Man With No Past", Place = "The abandoned village", Diff = 1,
                Stages = new[]
                {
                    new CampaignStage
                    {
                        Id = "prologue.1", Kind = StageKind.Stretch, Name = "The Ruined Village", Location = Location.Hoshimura, Enemy = "hollow_shade",
                        SceneBefore = "prologue.1.before", SceneAfter = "prologue.1.after",
                        Road = new StageRoad
                        {
                            Length = 4200, Start = 160,
                            Encounters = new[]
                            {
                                new RoadEncounter { X = 2600, Gate = 3200, Waves = new[] { W(Tutorial) } },            // the tutorial Hollow
                                new RoadEncounter { X = 3450, Gate = 4050, Waves = new[] { W("hollow_shade") } },      // the Hollow Shade
                            },
                            Prompts = new[]
                            {
                                new RoadPrompt { Step = PromptStep.Move, At = 0, Hint = "Walk down the road" },
                                new RoadPrompt { Step = PromptStep.Jump, At = 520, Hint = "Leap the fallen beam" },
                                new RoadPrompt { Step = PromptStep.Attack, At = 1000, Hint = "Your hands remember the sword" },
                                new RoadPrompt { Step = PromptStep.Guard, At = 1420, Hint = "Hold Guard as the blow lands", Partner = Tutorial },
                                new RoadPrompt { Step = PromptStep.Parry, At = 1600, Hint = "Press Guard just before the blow lands", Partner = Tutorial },
                                new RoadPrompt { Step = PromptStep.Dodge, At = 1780, Hint = "Dash just before the blow lands: a perfect dodge", Partner = Tutorial },
                            },
                            // all three in the first ruined house (the Hoshimura backdrop's clue house, 483 to 989 px), before the tutorial Hollow
                            Clues = new[]
                            {
                                new RoadClue { Id = "recording", Kind = ClueKind.Recording, Label = "A broken recording", X = 560 },
                                new RoadClue { Id = "photograph", Kind = ClueKind.Photograph, Label = "A scratched photograph", X = 720 },
                                new RoadClue { Id = "note", Kind = ClueKind.Letter, Label = "Takashi's torn note", X = 880 },
                            },
                        },
                    },
                },
            },
            new CampaignChapter
            {
                Id = "act1", Name = "Act I", Title = "The Missing Brother", Place = "Order territory", Diff = 1, BossArt = "raikon",
                Stages = new[]
                {
                    new CampaignStage
                    {
                        Id = "act1.stretch1", Kind = StageKind.Stretch, Name = "The Outer Districts", Location = Location.OuterDistricts, Enemy = "order_footman",
                        SceneBefore = "act1.stretch1.before",
                        Road = new StageRoad
                        {
                            Length = 4400, Start = 160,
                            Encounters = new[]
                            {
                                new RoadEncounter { X = 1100, Gate = 1750, Waves = new[] { W("order_footman", "order_footman"), W("order_footman", "order_runner") } },
                                new RoadEncounter { X = 2900, Gate = 3600, Waves = new[] { W("order_runner", "order_footman"), W("order_footman", "order_footman", "hollow_shade") } },
                            },
                        },
                    },
                    new CampaignStage
                    {
                        Id = "act1.sub1", Kind = StageKind.SubBoss, Name = "Kuroe, the Ink Censor", Location = Location.OuterDistricts,
                        Enemy = "kuroe", Foe = "Kuroe", FoeTitle = "the Ink Censor",
                        Reward = new StageReward { Helmets = new[] { "sumi_eboshi" } },
                        SceneBefore = "act1.sub1.before", SceneAfter = "act1.sub1.after",
                    },
                    new CampaignStage
                    {
                        Id = "act1.stretch2", Kind = StageKind.Stretch, Name = "Checkpoint Row", Location = Location.CheckpointRow, Enemy = "order_chainthrower",
                        SceneBefore = "act1.stretch2.before",
                        Road = new StageRoad
                        {
                            Length = 4900, Start = 160,
                            Encounters = new[]
                            {
                                new RoadEncounter { X = 1000, Gate = 1650, Waves = new[] { W("order_footman", "order_chainthrower"), W("order_footman", "order_footman") } },
                                new RoadEncounter { X = 2300, Gate = 2950, Waves = new[] { W("order_runner", "order_runner"), W("order_chainthrower", "order_footman", "order_runner") } },
                                new RoadEncounter { X = 3600, Gate = 4300, Waves = new[] { W("order_footman", "order_chainthrower", "order_footman") } },
                            },
                        },
                    },
                    new CampaignStage
                    {
                        Id = "act1.sub2", Kind = StageKind.SubBoss, Name = "Garan, the Stormbroken", Location = Location.CheckpointRow,
                        Enemy = "garan", Foe = "Garan", FoeTitle = "the Stormbroken",
                        Reward = new StageReward { Armors = new[] { "ikazuchi_do" } },
                        SceneBefore = "act1.sub2.before", SceneAfter = "act1.sub2.after",
                    },
                    new CampaignStage
                    {
                        Id = "act1.stretch3", Kind = StageKind.Stretch, Name = "The Burned Registry", Location = Location.ArchiveOutskirts, Enemy = "order_shieldbearer",
                        SceneBefore = "act1.stretch3.before",
                        Road = new StageRoad
                        {
                            Length = 5200, Start = 160,
                            Encounters = new[]
                            {
                                new RoadEncounter { X = 1100, Gate = 1750, Waves = new[] { W("order_shieldbearer", "order_footman"), W("order_runner", "hollow_flicker") } },
                                new RoadEncounter { X = 2500, Gate = 3150, Waves = new[] { W("order_footman", "order_shieldbearer", "order_chainthrower"), W("hollow_shade", "hollow_flicker") } },
                                new RoadEncounter { X = 3900, Gate = 4600, Waves = new[] { W("order_shieldbearer", "order_runner"), W("order_footman", "order_chainthrower", "order_runner", "hollow_shade") } },
                            },
                        },
                    },
                    new CampaignStage
                    {
                        Id = "act1.sub3", Kind = StageKind.SubBoss, Name = "Hisame, the Rain Courier", Location = Location.ArchiveOutskirts,
                        Enemy = "hisame", Foe = "Hisame", FoeTitle = "the Rain Courier",
                        Reward = new StageReward { Helmets = new[] { "hisame_zukin" } },
                        SceneBefore = "act1.sub3.before", SceneAfter = "act1.sub3.after",
                    },
                    new CampaignStage
                    {
                        Id = "act1.stretch4", Kind = StageKind.Stretch, Name = "The Ruined Military Archive", Location = Location.MilitaryArchive, Enemy = "order_shieldbearer",
                        SceneBefore = "act1.stretch4.before",
                        Road = new StageRoad
                        {
                            Length = 5600, Start = 160,
                            Encounters = new[]
                            {
                                new RoadEncounter { X = 1000, Gate = 1650, Waves = new[] { W("order_footman", "order_shieldbearer", "order_footman"), W("order_chainthrower", "order_runner") } },
                                new RoadEncounter { X = 2400, Gate = 3050, Waves = new[] { W("order_ironclad"), W("order_shieldbearer", "order_chainthrower", "order_footman") } },
                                new RoadEncounter { X = 3800, Gate = 4600, Waves = new[] { W("order_ironclad", "order_runner", "order_footman"), W("order_shieldbearer", "order_footman", "order_chainthrower", "hollow_husk") } },
                            },
                            // the archive's evidence, in the screenplay's order, past the last gate (outside every encounter's arena)
                            Clues = new[]
                            {
                                new RoadClue { Id = "marks", Kind = ClueKind.SwordMarks, Label = "Crossed sword marks", X = 4750 },
                                new RoadClue { Id = "report", Kind = ClueKind.Report, Label = "A burnt mission report", X = 4950 },
                                new RoadClue { Id = "recording", Kind = ClueKind.Recording, Label = "Takashi's recording", X = 5150, Tint = "#c9a45c" },
                            },
                        },
                    },
                    new CampaignStage
                    {
                        Id = "act1.sub4", Kind = StageKind.SubBoss, Name = "Shiden, the Last Lieutenant", Location = Location.MilitaryArchive,
                        Enemy = "shiden", Foe = "Shiden", FoeTitle = "the Last Lieutenant",
                        Reward = new StageReward { Armors = new[] { "shiden_yoroi" } },
                        SceneBefore = "act1.sub4.before", SceneAfter = "act1.sub4.after",
                    },
                    new CampaignStage
                    {
                        Id = "act1.boss", Kind = StageKind.Boss, Name = "Raikon — The Gate Bridge", Location = Location.GateBridge,
                        Enemy = "raikon", Foe = "Raikon", FoeTitle = "the Lightning Ascendant", Kanji = "雷",
                        Reward = new StageReward { Weapons = new[] { "raiko_no_tachi" }, Helmets = new[] { "raijin_kabuto" } },
                        SceneBefore = "act1.boss.before", SceneAfter = "act1.boss.after",
                    },
                },
            },
            // the Interlude (SAN-158): a memory of the brothers' spar in Takashi's yard (JS 10-data.js, the interlude chapter). Its JS
            // scenes (interlude.spar.before / .after) are out of this scope, and it gives no reward.
            new CampaignChapter
            {
                Id = "interlude", Name = "Interlude", Title = "Brothers", Place = "A memory of the training yard", Diff = 1,
                Stages = new[]
                {
                    new CampaignStage
                    {
                        Id = "interlude.spar", Kind = StageKind.Spar, Name = "The Spar", Location = Location.TrainingYard,
                        Enemy = "young_rem", Foe = "Rem", FoeTitle = "Young Rem",
                    },
                },
            },
            // Act II (SAN-161): four stretches in the City of Echoes matching JS 10-data.js (lengths, encounter positions, gates, waves and
            // prop layouts without the looping-street seam glitch or the teacups clue), the sub-bosses between them in JS order, and Akari,
            // the Act II boss, once a "Coming soon" slot and now a small fight (Akari.Def: her painted look and a short scythe pattern).
            new CampaignChapter
            {
                Id = "act2", Name = "Act II", Title = "The City of Echoes", Place = "Where the Hollows gather", Diff = 2, BossArt = "akari",
                Stages = new[]
                {
                    new CampaignStage
                    {
                        Id = "act2.stretch1", Kind = StageKind.Stretch, Name = "The Repeating Street", Location = Location.CityOfEchoes, Enemy = "hollow_shade",
                        Road = new StageRoad
                        {
                            Length = 5200, Start = 160,
                            Encounters = new[]
                            {
                                new RoadEncounter { X = 1100, Gate = 1750, Waves = new[] { W("hollow_shade", "hollow_shade"), W("hollow_shade", "hollow_flicker") } },
                                new RoadEncounter { X = 3000, Gate = 3700, Waves = new[] { W("hollow_flicker", "hollow_shade"), W("hollow_shade", "hollow_flicker", "hollow_shade", "order_runner") } },
                            },
                            Props = RepeatBlock(400, 1600, 3,
                                ("echo_house", 0, false, false, null),
                                ("sign", 300, false, false, "TACHIBANA TEA HOUSE"),
                                ("lantern_post", 620, false, false, null),
                                ("echo_house", 1000, true, false, null),
                                ("lantern_post", 1300, false, false, null)),
                        },
                    },
                    new CampaignStage
                    {
                        Id = "act2.sub1", Kind = StageKind.SubBoss, Name = "Tsugumi, the Memory Courier", Location = Location.CityOfEchoes,
                        Enemy = "tsugumi", Foe = "Tsugumi", FoeTitle = "the Memory Courier",
                    },
                    new CampaignStage
                    {
                        Id = "act2.stretch2", Kind = StageKind.Stretch, Name = "Lantern Row", Location = Location.CityOfEchoes, Enemy = "hollow_mimic",
                        Road = new StageRoad
                        {
                            Length = 5400, Start = 160,
                            Encounters = new[]
                            {
                                new RoadEncounter { X = 1000, Gate = 1650, Waves = new[] { W("hollow_shade", "hollow_mimic"), W("hollow_flicker", "hollow_shade") } },
                                new RoadEncounter { X = 2400, Gate = 3050, Waves = new[] { W("hollow_ward", "hollow_shade"), W("hollow_mimic", "hollow_flicker") } },
                                new RoadEncounter { X = 3800, Gate = 4500, Waves = new[] { W("hollow_shade", "hollow_ward", "hollow_flicker", "hollow_mimic") } },
                            },
                            Props = RepeatBlock(350, 1600, 3,
                                ("lantern_post", 0, false, false, null),
                                ("echo_house", 260, true, false, null),
                                ("sign", 560, false, false, "LANTERNS \u00b7 REPAIRED"),
                                ("lantern_post", 800, false, false, null),
                                ("echo_house", 1150, false, false, null)),
                        },
                    },
                    new CampaignStage
                    {
                        Id = "act2.sub2", Kind = StageKind.SubBoss, Name = "Sayo, the Quiet Hand", Location = Location.CityOfEchoes,
                        Enemy = "sayo", Foe = "Sayo", FoeTitle = "the Quiet Hand",
                    },
                    new CampaignStage
                    {
                        Id = "act2.stretch3", Kind = StageKind.Stretch, Name = "The Two-Ended Bridge", Location = Location.CityOfEchoes, Enemy = "hollow_flicker",
                        Road = new StageRoad
                        {
                            Length = 5700, Start = 160,
                            Encounters = new[]
                            {
                                new RoadEncounter { X = 1100, Gate = 1750, Waves = new[] { W("hollow_flicker", "hollow_flicker"), W("hollow_shade", "hollow_mimic", "hollow_shade") } },
                                new RoadEncounter { X = 2600, Gate = 3250, Waves = new[] { W("hollow_ward", "hollow_mimic"), W("hollow_shade", "hollow_flicker", "order_runner") } },
                                new RoadEncounter { X = 4100, Gate = 4800, Waves = new[] { W("hollow_husk"), W("hollow_shade", "hollow_ward", "hollow_mimic", "hollow_flicker") } },
                            },
                            Props = RepeatBlock(400, 1700, 3,
                                ("echo_house", 0, true, false, null),
                                ("lantern_post", 330, false, false, null),
                                ("sign", 640, false, false, "HASHI BRIDGE \u2192 HOSHIMURA"),
                                ("shrine", 980, false, false, null),
                                ("echo_house", 1300, false, false, null)),
                        },
                    },
                    new CampaignStage
                    {
                        Id = "act2.sub3", Kind = StageKind.SubBoss, Name = "Utsushi, the Borrowed Face", Location = Location.CityOfEchoes,
                        Enemy = "utsushi", Foe = "Utsushi", FoeTitle = "the Borrowed Face",
                        Reward = new StageReward { Helmets = new[] { "utsushi_men" } },
                    },
                    new CampaignStage
                    {
                        Id = "act2.stretch4", Kind = StageKind.Stretch, Name = "The Unfinished Ward", Location = Location.CityOfEchoes, Enemy = "hollow_ward",
                        Road = new StageRoad
                        {
                            Length = 6000, Start = 160,
                            Encounters = new[]
                            {
                                new RoadEncounter { X = 1000, Gate = 1650, Waves = new[] { W("hollow_shade", "hollow_mimic", "hollow_flicker"), W("hollow_ward", "hollow_shade") } },
                                new RoadEncounter { X = 2600, Gate = 3300, Waves = new[] { W("hollow_husk", "hollow_shade"), W("hollow_mimic", "hollow_flicker", "hollow_ward") } },
                                new RoadEncounter { X = 4200, Gate = 5000, Waves = new[] { W("hollow_husk", "hollow_ward", "hollow_shade"), W("hollow_mimic", "hollow_flicker", "hollow_shade", "hollow_husk") } },
                            },
                            Props = RepeatBlock(300, 1800, 3,
                                ("echo_house", 0, false, false, null),
                                ("lantern_post", 380, false, false, null),
                                ("echo_house", 700, true, true, null),
                                ("sign", 1050, false, false, "WARD 9 \u00b7 RESIDENTS ONLY"),
                                ("lantern_post", 1400, false, false, null)),
                        },
                    },
                    new CampaignStage
                    {
                        Id = "act2.sub4", Kind = StageKind.SubBoss, Name = "Kasane, the Ledger Warden", Location = Location.CityOfEchoes,
                        Enemy = "kasane", Foe = "Kasane", FoeTitle = "the Ledger Warden",
                    },
                    new CampaignStage
                    {
                        Id = "act2.boss", Kind = StageKind.Boss, Name = "Akari", Location = Location.CityOfEchoes,
                        Enemy = "akari", Foe = "Akari", FoeTitle = "the Memory Blade", Kanji = "霧",
                    },
                },
            },
            ActThreeStages.Prelude, ActThreeStages.Fortress,
            ActFourStages.HollowPoint, ActFourStages.Witness,
        };

        static StageTable()
        {
            foreach (var ch in Chapters)
                foreach (var st in ch.Stages) st.Chapter = ch.Id;
        }
    }
}
