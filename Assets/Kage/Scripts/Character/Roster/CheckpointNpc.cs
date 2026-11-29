using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    public enum NpcHeadgear { Kasa, Shawl, Bandana, Hood, Topknot, Bare }

    /// <summary>Palette and silhouette recipe for an optional checkpoint bystander (<see cref="CheckpointNpc"/>).</summary>
    public sealed class CheckpointNpcSpec
    {
        public string Id, Name, Title;
        public NpcHeadgear Headgear;
        public Color Coat, CoatDeep, Under, Trousers, Trim, Skin, Hair, Rim;
        public float BodyScale = 1f;
    }

    /// <summary>
    /// Optional roadside / checkpoint NPCs across Act I: displaced townsfolk, porters, clerks and deserters resting, lying down or tending
    /// their gear along the safe stretches between Order patrols. Non-fighters (<see cref="CharacterFlags.NonFighter"/>), never in the fight
    /// catalog, never targeted. Each warns Kage about the Order Footmen and local squads ahead if he chooses to talk to them.
    /// </summary>
    public static class CheckpointNpc
    {
        public const string Peddler = "npc_peddler";
        public const string Watcher = "npc_watcher";
        public const string Porter = "npc_porter";
        public const string Deserter = "npc_deserter";
        public const string Clerk = "npc_clerk";
        public const string Scavenger = "npc_scavenger";
        public const string Archivist = "npc_archivist";

        public static readonly CheckpointNpcSpec[] All =
        {
            new CheckpointNpcSpec
            {
                Id = Peddler, Name = "Taro", Title = "Street Peddler", Headgear = NpcHeadgear.Kasa,
                Coat = KMath.Hex("#7D5A3B"), CoatDeep = KMath.Hex("#4A3422"), Under = KMath.Hex("#B8A482"),
                Trousers = KMath.Hex("#3D3730"), Trim = KMath.Hex("#C9A05B"), Skin = KMath.Hex("#D4B08C"),
                Hair = KMath.Hex("#4D443B"), Rim = KMath.Hex("#E3C288"), BodyScale = 0.96f,
            },
            new CheckpointNpcSpec
            {
                Id = Watcher, Name = "Sana", Title = "Gate Watcher", Headgear = NpcHeadgear.Shawl,
                Coat = KMath.Hex("#47526B"), CoatDeep = KMath.Hex("#282F40"), Under = KMath.Hex("#9EA6B5"),
                Trousers = KMath.Hex("#2C303A"), Trim = KMath.Hex("#8B9BB8"), Skin = KMath.Hex("#DEC0A8"),
                Hair = KMath.Hex("#2A262B"), Rim = KMath.Hex("#BAC6DB"), BodyScale = 0.94f,
            },
            new CheckpointNpcSpec
            {
                Id = Porter, Name = "Kenji", Title = "Wounded Porter", Headgear = NpcHeadgear.Bandana,
                Coat = KMath.Hex("#6B6052"), CoatDeep = KMath.Hex("#3E372F"), Under = KMath.Hex("#CFC5B4"),
                Trousers = KMath.Hex("#383430"), Trim = KMath.Hex("#B84A39"), Skin = KMath.Hex("#CCA582"),
                Hair = KMath.Hex("#292420"), Rim = KMath.Hex("#DFC8A6"), BodyScale = 1.04f,
            },
            new CheckpointNpcSpec
            {
                Id = Deserter, Name = "Goro", Title = "Broken Sentry", Headgear = NpcHeadgear.Bare,
                Coat = KMath.Hex("#444954"), CoatDeep = KMath.Hex("#262930"), Under = KMath.Hex("#7A7F8A"),
                Trousers = KMath.Hex("#2B2E36"), Trim = KMath.Hex("#753232"), Skin = KMath.Hex("#C9A589"),
                Hair = KMath.Hex("#383432"), Rim = KMath.Hex("#A8B0BF"), BodyScale = 1.0f,
            },
            new CheckpointNpcSpec
            {
                Id = Clerk, Name = "Fumi", Title = "Registry Clerk", Headgear = NpcHeadgear.Topknot,
                Coat = KMath.Hex("#5E4554"), CoatDeep = KMath.Hex("#34252E"), Under = KMath.Hex("#BDB0A4"),
                Trousers = KMath.Hex("#2E282E"), Trim = KMath.Hex("#A8867A"), Skin = KMath.Hex("#DFC4AE"),
                Hair = KMath.Hex("#241E22"), Rim = KMath.Hex("#CFAFB8"), BodyScale = 0.93f,
            },
            new CheckpointNpcSpec
            {
                Id = Scavenger, Name = "Hideo", Title = "Ash Scavenger", Headgear = NpcHeadgear.Hood,
                Coat = KMath.Hex("#505749"), CoatDeep = KMath.Hex("#2E332A"), Under = KMath.Hex("#8E8C7D"),
                Trousers = KMath.Hex("#2E302B"), Trim = KMath.Hex("#9EA388"), Skin = KMath.Hex("#C5A488"),
                Hair = KMath.Hex("#45423D"), Rim = KMath.Hex("#BFC4AE"), BodyScale = 0.98f,
            },
            new CheckpointNpcSpec
            {
                Id = Archivist, Name = "Mitsu", Title = "Trapped Archivist", Headgear = NpcHeadgear.Shawl,
                Coat = KMath.Hex("#4F525C"), CoatDeep = KMath.Hex("#292B33"), Under = KMath.Hex("#C8BFA8"),
                Trousers = KMath.Hex("#2B2C33"), Trim = KMath.Hex("#C9A45C"), Skin = KMath.Hex("#D8C0A8"),
                Hair = KMath.Hex("#787470"), Rim = KMath.Hex("#DDD2BA"), BodyScale = 0.95f,
            },
        };

        static Dictionary<string, CheckpointNpcSpec> _byId;

        static Dictionary<string, CheckpointNpcSpec> Map()
        {
            if (_byId != null) return _byId;
            _byId = new Dictionary<string, CheckpointNpcSpec>();
            foreach (var s in All) _byId[s.Id] = s;
            return _byId;
        }

        /// <summary>Returns the non-fighter <see cref="CharacterDef"/> for <paramref name="id"/>, or null if not a checkpoint NPC.</summary>
        public static CharacterDef TryDef(string id)
        {
            if (string.IsNullOrEmpty(id) || !Map().TryGetValue(id, out var s)) return null;
            return new CharacterDef
            {
                id = s.Id,
                displayName = s.Name,
                title = s.Title,
                partSet = s.Id,
                bodyScale = s.BodyScale,
                flags = CharacterFlags.NonFighter,
                colors = new FighterColors(s.Trim, Color.white, s.CoatDeep),
                hurt = new List<HurtDef>(),
                aiProfile = "none",
            };
        }

        /// <summary>One part set per checkpoint NPC, for <see cref="CharacterCatalog"/>.</summary>
        public static IEnumerable<IPartSet> PartSets()
        {
            foreach (var s in All) yield return new CheckpointNpcPartSet(s);
        }
    }
}
