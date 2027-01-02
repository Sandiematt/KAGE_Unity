using System;

namespace Kage.Rules
{
    /// <summary>One encounter on a road (SAN-89): where it starts, where its gate is, and its waves. Distances are metres.</summary>
    public sealed class StretchEncounter
    {
        /// <summary>Road position that starts the encounter (JS encounter x).</summary>
        public double X;
        /// <summary>Road position of the gate: Kage cannot go past it until the encounter is cleared.</summary>
        public double Gate;
        /// <summary>Foe ids, one list per wave, in the order the waves arrive.</summary>
        public string[][] Waves = new string[0][];
        /// <summary>Its ledges and climbs (RoadArena.cs, ADR-0018). Empty: a flat floor. They stand on the road all the time, not only while the encounter is on.</summary>
        public StretchArena Arena = new StretchArena();
    }

    /// <summary>
    /// The ids of the tutorial steps (SAN-96), in the glossary's words: move, jump, attack, guard, parry, dodge (the perfect dodge).
    /// (The JS game called the attack and the guard slash and block, and had no parry step.)
    /// </summary>
    public static class PromptStep
    {
        public const string Move = "move", Jump = "jump", Attack = "attack", Guard = "guard", Parry = "parry", Dodge = "dodge";

        /// <summary>The prompt's verb as the glossary says it: Move, Jump, Attack, Guard, Parry, Dodge.</summary>
        public static string Verb(string step) => string.IsNullOrEmpty(step) ? "" : char.ToUpperInvariant(step[0]) + step.Substring(1);
    }

    /// <summary>
    /// A tutorial prompt on a road (SAN-96): it shows once every earlier prompt is done and Kage has reached <see cref="At"/>, and is
    /// done when he performs <see cref="Step"/>. <see cref="Partner"/> is a character id when the step is practised against a foe that
    /// attacks slowly (guard, parry, dodge), null otherwise.
    /// </summary>
    public sealed class StretchPrompt
    {
        public string Step;
        /// <summary>Road position that shows the prompt, in metres.</summary>
        public double At;
        public string Verb, Hint, Partner;
    }

    /// <summary>A clue lying on a road (GLOSSARY: clue): what its document is drawn as, the label of its prompt, and where it lies.</summary>
    public sealed class StretchClue
    {
        public string Id, Label;
        public ClueKind Kind;
        /// <summary>Road position in metres.</summary>
        public double X;
        /// <summary>The prop's glow colour as hex, or null for the kind's own.</summary>
        public string Tint;
    }

    /// <summary>A road prop placed along a stretch, in metres (SAN-161).</summary>
    public sealed class StretchProp
    {
        public string Type;
        /// <summary>Road position in metres.</summary>
        public double X;
        public bool Alt;
        public bool Unfinished;
        public string Text;
    }

    /// <summary>
    /// The road of a stretch stage in metres (ADR-0010: JS pixels / 115), and the JS rules for it (Logic.encounterAt, stretchLimit,
    /// isStretchComplete). Read from the stage table (<see cref="StageTable"/>, SAN-137) with <see cref="FromStage"/>; <see cref="FromId"/>
    /// also knows the dev test stretch of Footmen. Pure data and arithmetic: the session that plays it is <c>StretchSession</c>.
    /// </summary>
    public sealed class StretchData
    {
        /// <summary>The id of the test stretch of Footmen (not a campaign stage).</summary>
        public const string DevFootmenId = "dev.footmen";
        /// <summary>The id of the sample arena with two ledges and a climb (not a campaign stage, SAN-315).</summary>
        public const string DevArenaId = "dev.arena";
        const string Steps = "dev.steps", Hoist = "dev.hoist", Crossing = "dev.crossing";
        static readonly string[] Arenas = { DevArenaId, Steps, Hoist, Crossing };

        /// <summary>Ctrl+F10 starts with the original arena and cycles through the four layouts.</summary>
        public static string NextDevArena(string id) => Arenas[(Array.IndexOf(Arenas, id) + 1) % Arenas.Length];

        public static bool IsDevArena(string id) => Array.IndexOf(Arenas, id) >= 0;

        /// <summary>JS STRETCH.arena: the width of a locked encounter arena, ending at its gate (1500 px).</summary>
        public static readonly double ArenaWidth = JsUnits.PxToMetres(1500);

        /// <summary>Kage is at the end of the road when this close to it (the JS isStretchComplete default, 60 px).</summary>
        public static readonly double EndReach = JsUnits.PxToMetres(60);

        public string Id, Name;
        /// <summary>The chapter's id and display name (the title card's kicker); null on the dev road.</summary>
        public string Chapter, ChapterName;
        /// <summary>The stage's story scene ids (the story script's before and after scenes), or null.</summary>
        public string SceneBefore, SceneAfter;
        /// <summary>Length of the road and where Kage starts on it (metres from its left end).</summary>
        public double Length, Start;
        public StretchEncounter[] Encounters = new StretchEncounter[0];
        /// <summary>Tutorial prompts in road order (SAN-96); empty when the road teaches nothing.</summary>
        public StretchPrompt[] Prompts = new StretchPrompt[0];
        /// <summary>Clues in road order.</summary>
        public StretchClue[] Clues = new StretchClue[0];
        /// <summary>Road props in road order (metres; SAN-161).</summary>
        public StretchProp[] Props = new StretchProp[0];

        /// <summary>The road of a stretch stage of the campaign, or null when the stage doesn't exist or isn't a stretch.</summary>
        public static StretchData FromStage(string stageId)
        {
            var st = GameRules.Stage(stageId);
            if (st == null || st.Kind != StageKind.Stretch || st.Road == null) return null;
            var r = st.Road;
            var d = new StretchData
            {
                Id = st.Id,
                Name = st.Name,
                Chapter = st.Chapter,
                ChapterName = GameRules.ChapterOf(st.Id)?.Name,
                SceneBefore = st.SceneBefore,
                SceneAfter = st.SceneAfter,
                Length = JsUnits.PxToMetres(r.Length),
                Start = JsUnits.PxToMetres(r.Start),
                Encounters = new StretchEncounter[r.Encounters.Length],
                Prompts = new StretchPrompt[r.Prompts.Length],
                Clues = new StretchClue[r.Clues.Length],
                Props = new StretchProp[r.Props.Length],
            };
            for (int i = 0; i < r.Encounters.Length; i++)
            {
                var e = r.Encounters[i];
                var waves = new string[e.Waves.Length][];
                for (int w = 0; w < waves.Length; w++) waves[w] = (string[])e.Waves[w].Clone();
                d.Encounters[i] = new StretchEncounter { X = JsUnits.PxToMetres(e.X), Gate = JsUnits.PxToMetres(e.Gate), Waves = waves, Arena = StretchArena.From(e.Arena, st.Id + ".e" + (i + 1)) };
            }
            for (int i = 0; i < r.Prompts.Length; i++)
            {
                var p = r.Prompts[i];
                d.Prompts[i] = new StretchPrompt { Step = p.Step, At = JsUnits.PxToMetres(p.At), Verb = PromptStep.Verb(p.Step), Hint = p.Hint ?? "", Partner = p.Partner };
            }
            for (int i = 0; i < r.Clues.Length; i++)
            {
                var c = r.Clues[i];
                d.Clues[i] = new StretchClue { Id = c.Id, Label = c.Label, Kind = c.Kind, X = JsUnits.PxToMetres(c.X), Tint = c.Tint };
            }
            for (int i = 0; i < r.Props.Length; i++)
            {
                var p = r.Props[i];
                d.Props[i] = new StretchProp { Type = p.Type, X = JsUnits.PxToMetres(p.X), Alt = p.Alt, Unfinished = p.Unfinished, Text = p.Text };
            }
            return d;
        }

        /// <summary>The road to play: a campaign stretch stage, the dev test stretch or one of the sample arenas. Null for anything else.</summary>
        public static StretchData FromId(string id) => Dev(id) ?? FromStage(id);

        /// <summary>A road that is no campaign stage, or null.</summary>
        public static StretchData Dev(string id) => id == DevFootmenId ? DevFootmen() : IsDevArena(id) ? DevArena(id) : null;

        /// <summary>
        /// The test stretch of Footmen: a 3000 px road with two encounters (a pair, then three; a pair, then four), for the dev arena
        /// and the fight-harness tests. Not JS data; it exists to be played with the one foe that is built.
        /// </summary>
        public static StretchData DevFootmen()
        {
            string[] f2 = { "order_footman", "order_footman" };
            string[] f3 = { "order_footman", "order_footman", "order_footman" };
            string[] f4 = { "order_footman", "order_footman", "order_footman", "order_footman" };
            return new StretchData
            {
                Id = DevFootmenId,
                Name = "Footmen Road",
                Length = JsUnits.PxToMetres(3000),
                Start = JsUnits.PxToMetres(160),
                Encounters = new[]
                {
                    new StretchEncounter { X = JsUnits.PxToMetres(900), Gate = JsUnits.PxToMetres(1550), Waves = new[] { (string[])f2.Clone(), (string[])f3.Clone() } },
                    new StretchEncounter { X = JsUnits.PxToMetres(1900), Gate = JsUnits.PxToMetres(2550), Waves = new[] { (string[])f2.Clone(), (string[])f4.Clone() } },
                },
            };
        }

        /// <summary>
        /// The sample arena (SAN-315): a short road whose one encounter has a ledge that a second jump reaches, a higher one that only its chain leads to, one
        /// foe and then two. To try ledges and climbing by hand; not JS data.
        /// </summary>
        public static StretchData DevArena() => DevArena(DevArenaId);

        static StretchData DevArena(string id)
        {
            var (name, arena) = id switch
            {
                Steps => ("Stone Steps", new RoadArena
                {
                    Ledges = new[]
                    {
                        new RoadLedge { Id = "step", Look = "stone", From = 380, To = 780, Top = 185 },
                        new RoadLedge { Id = "wall", Look = "stone", From = 920, To = 1540, Top = 360 },
                    },
                    Climbs = new[] { new RoadClimb { X = 880, Onto = "wall", Look = "studs" } },
                    Things = new[]
                    {
                        new RoadThing { X = 460, Kind = "crate|keg", On = "step" }, new RoadThing { X = 1040, Kind = "jar" }, new RoadThing { X = 1300, Kind = "lantern|keg", On = "wall", Again = 15 },
                        new RoadThing { X = 1560, Kind = "crate" },
                    },
                }),
                Hoist => ("The Hoist", new RoadArena
                {
                    Ledges = new[]
                    {
                        new RoadLedge { Id = "work", Look = "scaffold", From = 460, To = 980, Top = 205 },
                        new RoadLedge { Id = "lift", Look = "hanging", From = 810, To = 1520, Top = 505 },
                    },
                    Climbs = new[] { new RoadClimb { X = 920, Foot = 205, Onto = "lift" } },
                    Things = new[]
                    {
                        new RoadThing { X = 540, Kind = "crate", On = "work" }, new RoadThing { X = 1080, Kind = "jar|crate" }, new RoadThing { X = 1380, Kind = "keg|lantern", On = "lift", Again = 15 },
                        new RoadThing { X = 1560, Kind = "keg" },
                    },
                }),
                Crossing => ("High Crossing", new RoadArena
                {
                    Ledges = new[]
                    {
                        new RoadLedge { Id = "left", Look = "scaffold", From = 320, To = 705, Top = 265 },
                        new RoadLedge { Id = "span", Look = "hanging", From = 660, To = 1230, Top = 530 },
                        new RoadLedge { Id = "right", Look = "stone", From = 1200, To = 1580, Top = 300 },
                        new RoadLedge { Id = "short", Look = "plank", From = 805, To = 1080, Top = 175 },
                    },
                    Climbs = new[]
                    {
                        new RoadClimb { X = 480, Onto = "left", Look = "studs" },
                        new RoadClimb { X = 640, Foot = 265, Onto = "span" },
                        new RoadClimb { X = 1420, Onto = "right" },
                    },
                    Things = new[]
                    {
                        new RoadThing { X = 380, Kind = "lantern|jar", On = "left" }, new RoadThing { X = 950, Kind = "keg", On = "span", Again = 15 }, new RoadThing { X = 1500, Kind = "crate|jar", On = "right" },
                        new RoadThing { X = 760, Kind = "crate" }, new RoadThing { X = 1150, Kind = "jar" },
                    },
                }),
                _ => ("Sample Arena", new RoadArena
                {
                    Ledges = new[]
                    {
                        new RoadLedge { Id = "low", From = 620, To = 1040, Top = 195 },
                        new RoadLedge { Id = "high", From = 1130, To = 1480, Top = 450 },
                    },
                    Climbs = new[] { new RoadClimb { X = 1300, Onto = "high" } },
                    // one of each, so that this arena shows them all
                    Things = new[]
                    {
                        new RoadThing { X = 460, Kind = "crate" }, new RoadThing { X = 900, Kind = "jar", On = "low" }, new RoadThing { X = 1100, Kind = "keg" },
                        new RoadThing { X = 1400, Kind = "lantern", On = "high" }, new RoadThing { X = 1290, Kind = "bomb" }, new RoadThing { X = 740, Kind = "flamer", On = "low" },
                    },
                    MostThings = 6,
                    Spouts = new[] { new RoadSpout { X = 1600, Way = -1, Every = 6, First = 3 } },
                }),
            };
            return new StretchData
            {
                Id = id,
                Name = name,
                Length = JsUnits.PxToMetres(2100),
                Start = JsUnits.PxToMetres(300),
                Encounters = new[]
                {
                    new StretchEncounter
                    {
                        X = JsUnits.PxToMetres(520), Gate = JsUnits.PxToMetres(1700), Arena = StretchArena.From(arena, id),
                        Waves = id == DevArenaId ? new[] { new[] { "order_guard" }, new[] { "order_guard", "order_guard" } }
                            : new[] { new[] { "order_guard", "order_guard", "order_guard", "order_guard" } },
                    },
                },
            };
        }

        /// <summary>The furthest Kage may walk: the gate of the first uncleared encounter, else the end of the road (JS stretchLimit).</summary>
        public double Limit(int cleared) => cleared >= 0 && cleared < Encounters.Length ? Math.Min(Encounters[cleared].Gate, Length) : Length;

        /// <summary>The index of the encounter Kage starts by standing at <paramref name="x"/>, or -1: the next uncleared one once he crosses its trigger (JS encounterAt).</summary>
        public int EncounterAt(int cleared, double x) => cleared >= 0 && cleared < Encounters.Length && x >= Encounters[cleared].X ? cleared : -1;

        /// <summary>Every encounter is cleared and Kage is within <paramref name="reach"/> of the end (default <see cref="EndReach"/>; JS isStretchComplete).</summary>
        public bool IsComplete(int cleared, double x, double? reach = null) => cleared >= Encounters.Length && x >= Length - (reach ?? EndReach);

        /// <summary>Left edge of the arena that locks when encounter <paramref name="encounter"/> starts: its gate less <see cref="ArenaWidth"/>, never before the road's left end.</summary>
        public double ArenaLeft(int encounter) => Math.Max(0, Encounters[encounter].Gate - ArenaWidth);

        /// <summary>Some encounter of the road has a ledge. Without one the fight has a single floor, at height 0 (ADR-0018).</summary>
        public bool HasLedges => Array.Exists(Encounters, e => e.Arena != null && !e.Arena.Empty);

        /// <summary>Things to pick up and throw lie in some arena of the road (SAN-339).</summary>
        public bool HasThings => Array.Exists(Encounters, e => e.Arena != null && (e.Arena.Things.Length > 0 || e.Arena.Spouts.Length > 0));

        /// <summary>Waves in the whole road.</summary>
        public int TotalWaves
        {
            get
            {
                int n = 0;
                foreach (var e in Encounters) n += e.Waves.Length;
                return n;
            }
        }
    }
}
