using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.CombatLab.Editor
{
    /// <summary>
    /// Rebuilds the sprite sets after new sheets were exported, without opening the Editor or the Prototype scene:
    /// <c>python Tools/kage_test.py . SpriteSetBuilder build</c>. Then commit the sheets' .meta files and the set assets.
    /// Without the test runner, for the sets named alone: <see cref="SpriteSheetImport.BuildSome"/>.
    /// </summary>
    [Explicit("rewrites assets")]
    public sealed class SpriteSetBuilder
    {
        [Test]
        public void EveryGameSet_AndTheSandboxIronclad()
        {
            SpriteSheetImport.BuildRoster();
            var set = SpriteSheetImport.Build(SpriteSheetImport.Roster + "OrderIronclad/", "Assets/Kage/CombatLab/OrderIronclad.asset");
            Debug.Log($"OrderIronclad: {set.Clips.Count} clips, {set.sprites.Length} sprites");
            CollectionAssert.IsSubsetOf(set.Library.clips.Select(c => c.id), set.Clips.Keys);        // and the splices beside them
        }

        /// <summary>
        /// Only the four sub-bosses of Act I: <c>python Tools/kage_test.py . SpriteSetBuilder.SubBossSets build</c>.
        /// </summary>
        [Test]
        public void SubBossSets()
        {
            foreach (string name in new[] { "Kuroe", "Garan", "Hisame", "Shiden" })
            {
                var set = SpriteSheetImport.Build(SpriteSheetImport.Roster + name + "/", "Assets/Kage/Resources/" + SpriteRoster.Folder + name.ToLowerInvariant() + ".asset");
                Debug.Log($"{name}: {set.Clips.Count} clips, {set.sprites.Length} sprites");
                CollectionAssert.IsSubsetOf(set.Library.clips.Select(c => c.id), set.Clips.Keys);        // and the splices beside them
            }
        }

        /// <summary>Only Raikon's, the boss of Act I: <c>python Tools/kage_test.py . SpriteSetBuilder.RaikonSet build</c>.</summary>
        [Test]
        public void RaikonSet()
        {
            var set = SpriteSheetImport.Build(SpriteSheetImport.Roster + "Raikon/", "Assets/Kage/Resources/" + SpriteRoster.Folder + Raikon.Id + ".asset");
            Debug.Log($"Raikon: {set.Clips.Count} clips, {set.sprites.Length} sprites");
            CollectionAssert.IsSubsetOf(set.Library.clips.Select(c => c.id), set.Clips.Keys);        // and the splices beside them
        }

        /// <summary>
        /// Only Kage's sets, the game's and the sandbox's: <c>python Tools/kage_test.py . SpriteSetBuilder.KageSets build</c>.
        /// </summary>
        [Test]
        public void KageSets()
        {
            const string game = "Assets/Kage/Resources/" + SpriteRoster.Folder;
            foreach (var (folder, path) in new[]
            {
                (SpriteSheetImport.KageSheets, game + KageCharacter.Id + ".asset"),
                (SpriteSheetImport.KageSheets, "Assets/Kage/CombatLab/KageCombat.asset"),
                (SpriteSheetImport.KageBareSheets, game + SpriteRoster.KageBare + ".asset"),
            }.Concat(SpriteSheetImport.KageWeaponSheets.Select(s => (s.folder, game + s.id + ".asset"))))
            {
                var set = SpriteSheetImport.Build(folder, path);
                Debug.Log($"{path}: {set.Clips.Count} clips, {set.sprites.Length} sprites");
                CollectionAssert.IsSubsetOf(set.Library.clips.Select(c => c.id), set.Clips.Keys);        // and the splices beside them
            }
        }
    }
}
