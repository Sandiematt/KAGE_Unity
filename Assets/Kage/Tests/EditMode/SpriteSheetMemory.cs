using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kage.CombatLab;
using UnityEditor;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>Read the import dependencies without asking a sprite for its texture, which loads it in the Editor.</summary>
    static class SpriteSheetMemory
    {
        static readonly string Folder = AddressableSprites.Folder.TrimEnd('/');

        /// <summary>Every set of the game that draws a fighter, read from the project: not the clips that lie beside Kage's sets, which have no Idle.</summary>
        public static IEnumerable<SpriteFighterSet> Sets() => AssetDatabase.FindAssets("t:SpriteFighterSet", new[] { Folder }).Select(AssetDatabase.GUIDToAssetPath)
            .OrderBy(path => path, System.StringComparer.Ordinal).Select(AssetDatabase.LoadAssetAtPath<SpriteFighterSet>).Where(set => set.name != SpriteRoster.KageClimb);

        public static HashSet<string> Sheets(string id) =>
            AssetDatabase.GetDependencies($"{Folder}/{id}.asset", false)
                .Where(path => AssetDatabase.GetMainAssetTypeAtPath(path) == typeof(Texture2D)).ToHashSet();

        public static Dictionary<string, HashSet<string>> Roster() =>
            AssetDatabase.FindAssets("t:SpriteFighterSet", new[] { Folder })
                .Select(guid => Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(guid)))
                .ToDictionary(id => id, Sheets);

        public static Dictionary<string, Texture2D> Resident(IEnumerable<string> paths)
        {
            var wanted = paths.ToHashSet();
            var names = wanted.Select(path => Path.GetFileNameWithoutExtension(path)).ToHashSet();
            var loaded = new Dictionary<string, Texture2D>();
            foreach (var texture in Resources.FindObjectsOfTypeAll<Texture2D>())
            {
                if (!names.Contains(texture.name)) continue;
                // Idle.png, Walk.png and other names occur in more than one fighter's folder.
                string path = AssetDatabase.GetAssetPath(texture);
                if (wanted.Contains(path)) loaded[path] = texture;
            }
            return loaded;
        }
    }
}
