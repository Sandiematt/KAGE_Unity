using System.Linq;
using KageEditor;
using Kage.Rules;
using NUnit.Framework;

namespace Kage.Tests
{
    /// <summary>Which Addressables group each sprite set goes in (ADR-0017).</summary>
    public class ContentGroupsTests
    {
        [TestCase("kage", "KageCore")]
        [TestCase("kage_bare", "KageCore")]
        [TestCase("kage_lent", "KageCore")]
        [TestCase("kage_tachi", "Weapon_raiko_no_tachi")]
        [TestCase("kage_tsubame", "Weapon_tsubame")]
        [TestCase("raikon", "Boss_raikon")]
        [TestCase("kuroe", "Boss_kuroe")]
        [TestCase("hollow_shade", "Stage_prologue")]
        [TestCase("order_footman", "Stage_act1")]
        [TestCase("hollow_ward", "Stage_act2")]
        [TestCase("young_rem", "Stage_interlude")]
        public void A_set_goes_where_the_player_first_needs_it(string id, string group) => Assert.AreEqual(group, ContentGroups.GroupOf(id));

        [Test]
        public void Every_set_and_preview_has_a_group_and_only_the_core_ships()
        {
            var places = ContentGroups.Places();
            foreach (var stage in GameRules.Stages)
                foreach (string id in StageSprites.FoeSetsOf(stage.Id))
                    Assert.IsTrue(places.ContainsKey(AddressableSprites.Folder + id + ".asset"), $"{stage.Id} brings {id}");
            var ships = places.Where(p => ContentGroups.ShipsWithTheGame(p.Value) && p.Key.StartsWith(AddressableSprites.Folder)).Select(p => p.Key[AddressableSprites.Folder.Length..]);
            CollectionAssert.AreEquivalent(new[] { "kage.asset", "kage_bare.asset", "kage_lent.asset" }, ships);
        }
    }
}
