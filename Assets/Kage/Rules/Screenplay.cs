using System;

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
        /// <summary>Act II: the district rebuilt from stored memories — violet-sepia skyline, ghost buildings and memory tiles.</summary>
        CityOfEchoes,
        /// <summary>The Interlude spar (SAN-158): Takashi's training yard as the brothers remember it, drawn as a memory.</summary>
        TrainingYard,
        /// <summary>Act III, from the outer gate to Takashi.</summary>
        Fortress,
        HollowPoint,
    }

    /// <summary>
    /// The screenplay's places and names (SAN-134, ADR-0011), read from the stage table (<see cref="StageTable"/>, SAN-137), which holds each
    /// stage's location and name and each chapter's title. A sub-boss stage is named after its foe ("Kuroe, the Ink Censor", never "Sub-boss I").
    /// </summary>
    public static class Screenplay
    {
        /// <summary>The screen name of a location.</summary>
        public static string NameOf(Location l) => l switch
        {
            Location.Hoshimura => "Hoshimura",
            Location.OuterDistricts => "The Outer Districts",
            Location.CheckpointRow => "Checkpoint Row",
            Location.ArchiveOutskirts => "The Archive Outskirts",
            Location.MilitaryArchive => "The Ruined Military Archive",
            Location.GateBridge => "The Gate Bridge",
            Location.CityOfEchoes => "The City of Echoes",
            Location.TrainingYard => "The Training Yard",
            Location.Fortress => "The Fortress of Silence",
            Location.HollowPoint => "Hollow Point",
            _ => l.ToString(),
        };

        /// <summary>True when the stage is in the stage table (every Prologue and Act I stage has a location).</summary>
        public static bool TryLocationOf(string stageId, out Location location)
        {
            var st = GameRules.Stage(stageId);
            location = st != null ? st.Location : default;
            return st != null;
        }

        /// <summary>The location of a stage. Throws for a stage the stage table doesn't have.</summary>
        public static Location LocationOf(string stageId)
        {
            if (TryLocationOf(stageId, out var l)) return l;
            throw new ArgumentException("the screenplay places no stage " + stageId, nameof(stageId));
        }

        /// <summary>The screenplay's title of a chapter, or null for a chapter the stage table doesn't have.</summary>
        public static string ChapterTitle(string chapterId) => GameRules.Chapter(chapterId)?.Title;
    }
}
