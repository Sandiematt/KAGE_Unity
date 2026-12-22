using NUnit.Framework;
using UnityEngine;

namespace Kage.CombatLab.Editor
{
    /// <summary>
    /// Rebuilds the sprite sets after new sheets were exported, without opening the Editor or the Prototype scene:
    /// <c>python Tools/kage_test.py . SpriteSetBuilder build</c>. Then commit the sheets' .meta files and the set assets.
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
            Assert.AreEqual(set.Library.clips.Length, set.Clips.Count);
        }
    }
}
