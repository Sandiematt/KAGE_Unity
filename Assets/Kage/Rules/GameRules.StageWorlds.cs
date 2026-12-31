using System;
using System.Collections.Generic;

namespace Kage.Rules
{
    /// <summary>The kind of world a campaign stage is played in (SAN-109): a road with a session, or a boss fight in an arena.</summary>
    public enum StageWorldKind
    {
        /// <summary>A stretch stage (the Prologue and the four Act I stretches): the road, its gates and its waves.</summary>
        Road,
        /// <summary>A sub-boss stage (Kuroe, Garan, Hisame, Shiden): one boss fight in the boss format, in the sub-boss's arena.</summary>
        SubBoss,
        /// <summary>The Act I boss stage (Raikon): the same, in the boss's own arena.</summary>
        Boss,
        /// <summary>The Interlude spar (SAN-158): one round with no clock, no knock-out and no boss bar, young Kage against Young Rem.</summary>
        Spar,
    }

    public static partial class GameRules
    {
        /// <summary>
        /// What the world of a stage is built as, from the stage's kind in the stage table (stretch is a road, subboss and boss
        /// are fights). Throws for a stage the campaign doesn't have or a kind this scope doesn't play (scene, echo).
        /// </summary>
        public static StageWorldKind WorldKindOf(string stageId)
        {
            var st = Stage(stageId);
            if (st == null) throw new ArgumentException("unknown stage: " + stageId, "stageId");
            if (st.ComingSoon) throw new ArgumentException("stage " + stageId + " is coming soon and cannot be played", "stageId");
            switch (st.Kind)
            {
                case "stretch": return StageWorldKind.Road;
                case "subboss": return StageWorldKind.SubBoss;
                case "boss": return StageWorldKind.Boss;
                case "spar": return StageWorldKind.Spar;
                default: throw new ArgumentException("stage " + stageId + " is a '" + st.Kind + "' stage, which this scope doesn't play", "stageId");
            }
        }

        /// <summary>
        /// The screenplay location a stage is set in (SAN-134, ADR-0011): a road and the sub-boss at its end share one; Raikon fights on the
        /// Gate Bridge, as the stage table says. Throws for a stage the table doesn't have.
        /// </summary>
        public static Location LocationOf(string stageId) => Screenplay.LocationOf(stageId);

        /// <summary>The character to spawn and preload. Remove one line as each Act III fighter joins the catalog (SAN-314).</summary>
        public static string StageCharacterId(string chapter, string foe) => chapter != "act3" && chapter != "interlude2" ? foe : foe switch
        {
            "gonryu" => "garan",
            "shizune" => "shiden",
            "moro" => "kasane",
            "nagi" => "tsugumi",
            "soma" => "sayo",
            "order_halberdier" => "hollow_ward",
            "order_stalker" => "hollow_flicker",
            "order_powder" => "order_chainthrower",
            "order_mute" => "hollow_shade",
            "order_mirror" => "order_shieldbearer",
            "order_lamp" => "order_chainthrower",
            "order_dancer" => "hollow_flicker",
            "order_breaker" => "order_ironclad",
            "order_guard" => "order_footman",
            _ => foe,
        };

        /// <summary>
        /// Every character id a stage plays, in the order they first appear: a road's waves (with the Prologue's practice
        /// partner, <see cref="StretchData.FromId"/>), or the boss. Each must be a character of the catalog (SAN-109 test).
        /// </summary>
        public static IReadOnlyList<string> StageFoeIds(string stageId)
        {
            var ids = new List<string>();
            var st = Stage(stageId);
            if (st != null && st.ComingSoon) return ids;
            void Add(string foe)
            {
                var id = StageCharacterId(st.Chapter, foe);
                if (!string.IsNullOrEmpty(id) && !ids.Contains(id)) ids.Add(id);
            }
            switch (WorldKindOf(stageId))
            {
                case StageWorldKind.Road:
                    var road = StretchData.FromId(stageId);
                    foreach (var e in road.Encounters) foreach (var w in e.Waves) foreach (var id in w) Add(id);
                    foreach (var p in road.Prompts) Add(p.Partner);
                    break;
                default:
                    Add(st.Enemy);
                    break;
            }
            return ids;
        }
    }
}
