using System;
using System.Collections.Generic;

namespace Kage.Rules
{
    /// <summary>
    /// A place of the screenplay that a stage is set in and whose background it shows (ADR-0011, GLOSSARY "Location"). A closed set:
    /// several stages share one (a road and the sub-boss fought at its end).
    /// </summary>
    public enum Location
    {
        /// <summary>The ruined village of the Prologue: grey dawn, violet ash.</summary>
        Hoshimura,
        /// <summary>Road 1 and Kuroe: the Survivor's fire, notice boards with names struck out.</summary>
        OuterDistricts,
        /// <summary>Road 2 and Garan: rusted checkpoints and shattered war banners.</summary>
        CheckpointRow,
        /// <summary>Road 3 (the Burned Registry) and Hisame: the edge of town, the archive ahead.</summary>
        ArchiveOutskirts,
        /// <summary>Road 4 and Shiden: inside the Ruined Military Archive.</summary>
        MilitaryArchive,
        /// <summary>Raikon: the stone bridge in the rain before the iron gates.</summary>
        GateBridge,
    }

    /// <summary>
    /// The screenplay's names on top of the generated JS campaign (SAN-134, ADR-0011): each stage's location, the chapter titles and the stage
    /// names. A Unity-side layer: the generated table is never edited (ADR-0010); <see cref="GameRules.Stages"/> and <see cref="GameRules.Chapters"/>
    /// hand out copies with these names. The Unity-owned stage table (SAN-137) folds this in.
    /// </summary>
    public static class Screenplay
    {
        static readonly Dictionary<string, Location> LocationByStage = new()
        {
            { "prologue.1", Location.Hoshimura },
            { "act1.stretch1", Location.OuterDistricts }, { "act1.sub1", Location.OuterDistricts },
            { "act1.stretch2", Location.CheckpointRow }, { "act1.sub2", Location.CheckpointRow },
            { "act1.stretch3", Location.ArchiveOutskirts }, { "act1.sub3", Location.ArchiveOutskirts },
            { "act1.stretch4", Location.MilitaryArchive }, { "act1.sub4", Location.MilitaryArchive },
            { "act1.boss", Location.GateBridge },
        };

        static readonly Dictionary<string, string> ChapterTitles = new()
        {
            { "prologue", "The Man With No Past" },
            { "act1", "The Missing Brother" },
        };

        /// <summary>Names of the stages that are not sub-boss stages (a sub-boss stage is named after its foe: <see cref="StageName"/>).</summary>
        static readonly Dictionary<string, string> StageNames = new()
        {
            { "prologue.1", "The Ruined Village" },
            { "act1.stretch1", "The Outer Districts" },
            { "act1.stretch2", "Checkpoint Row" },
            { "act1.stretch3", "The Burned Registry" },
            { "act1.stretch4", "The Ruined Military Archive" },
            { "act1.boss", "Raikon — The Gate Bridge" },
        };

        /// <summary>The screen name of a location.</summary>
        public static string NameOf(Location l) => l switch
        {
            Location.Hoshimura => "Hoshimura",
            Location.OuterDistricts => "The Outer Districts",
            Location.CheckpointRow => "Checkpoint Row",
            Location.ArchiveOutskirts => "The Archive Outskirts",
            Location.MilitaryArchive => "The Ruined Military Archive",
            Location.GateBridge => "The Gate Bridge",
            _ => l.ToString(),
        };

        /// <summary>True when the stage has a location (every Prologue and Act I stage).</summary>
        public static bool TryLocationOf(string stageId, out Location location) =>
            LocationByStage.TryGetValue(stageId ?? "", out location);

        /// <summary>The location of a stage. Throws for a stage the screenplay doesn't place.</summary>
        public static Location LocationOf(string stageId)
        {
            if (TryLocationOf(stageId, out var l)) return l;
            throw new ArgumentException("the screenplay places no stage " + stageId, nameof(stageId));
        }

        /// <summary>The screenplay's title of a chapter, or null for a chapter it doesn't title.</summary>
        public static string ChapterTitle(string chapterId) =>
            ChapterTitles.TryGetValue(chapterId ?? "", out var t) ? t : null;

        /// <summary>
        /// The screenplay's name of a stage: a sub-boss stage is its foe's name and title ("Kuroe, the Ink Censor", never "Sub-boss I"); the
        /// others are named after their place. Null for a stage it doesn't name.
        /// </summary>
        public static string StageName(JsStage st)
        {
            if (st == null) return null;
            if (st.Kind == "subboss" && !string.IsNullOrEmpty(st.Foe))
                return string.IsNullOrEmpty(st.FoeTitle) ? st.Foe : st.Foe + ", " + st.FoeTitle;
            return StageNames.TryGetValue(st.Id, out var n) ? n : null;
        }

        /// <summary>A copy of a generated stage with the screenplay's name (the generated row is left as it is).</summary>
        public static JsStage Apply(JsStage st)
        {
            if (st == null) return null;
            var c = st.Copy();
            c.Name = StageName(st) ?? st.Name;
            return c;
        }

        /// <summary>A copy of a generated chapter with the screenplay's title and its stages' names.</summary>
        public static JsChapter Apply(JsChapter ch, Func<string, JsStage> stageById)
        {
            if (ch == null) return null;
            var c = ch.Copy();
            c.Title = ChapterTitle(ch.Id) ?? ch.Title;
            c.Stages = Array.ConvertAll(ch.Stages, s => stageById(s.Id) ?? Apply(s));
            return c;
        }
    }
}
