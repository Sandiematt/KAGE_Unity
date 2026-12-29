using System.Linq;
using Kage.CombatLab;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// An armour on the sprite Kage is a whole outfit (ADR-0016). The owner's order of 2026-12-29: "The armour is displayed on top of the existing Kage sprite
    /// design; I do not want that. Instead each armour should replace the current Kage design dress." So every armour the player can get takes the gi, the
    /// hakama, the red obi and the laces off his drawings, and dresses all of him itself.
    /// </summary>
    public class GearOutfitTests
    {
        static string[] Worn => JsTables.Armors.Where(a => !a.Retired && ArmoryListing.Classify(GearKind.Armors, a.Id) == ArmoryClass.Implemented).Select(a => a.Id).ToArray();

        [Test]
        public void EveryArmourThePlayerCanGetTakesTheOldDressOff()
        {
            Assert.GreaterOrEqual(Worn.Length, 10, "the eight of the shop and the two rewards of Act I");
            foreach (string id in Worn)
            {
                var model = GearModel.Armor(id);
                Assert.IsNotNull(model, $"{id} has no gear file");
                Assert.IsNotNull(model.Dress, $"{id} lies on top of his old clothes");
                if (model.Dress.Scarf != null) Assert.AreEqual(4, model.Dress.Scarf.Length, id);
                Assert.IsNotNull(model.Dress.Boots, $"{id} leaves his old boots on him");
            }
        }

        [Test]
        public void EveryArmourDressesTrunkArmsAndLegs()
        {
            // what the old dress covered and the armour doesn't is a hole in him
            var limbs = new[]
            {
                GearBone.Hips, GearBone.Spine1, GearBone.Spine2, GearBone.ArmR, GearBone.ForeArmR, GearBone.ArmL, GearBone.ForeArmL,
                GearBone.UpLegR, GearBone.LegR, GearBone.UpLegL, GearBone.LegL,
            };
            foreach (string id in Worn)
            {
                var held = GearModel.Armor(id).Mesh;
                Assert.IsNotNull(held, id);
                var dressed = GearModel.Armor(id).Holds;
                foreach (var bone in limbs) Assert.IsTrue(dressed[(int)bone], $"{id} leaves {bone} bare");
            }
        }

        [Test]
        public void TheLegendaryArmoursKeepTheMantleTheirLightRunsOn()
        {
            foreach (string id in GameRules.LegendaryArmors)
            {
                var mantle = GearModel.Armor(id).Cloths.SingleOrDefault(c => c.name == "Mantle");
                Assert.IsNotNull(mantle, $"{id} has no cloth called Mantle (ArmorAura)");
                Assert.AreEqual(4, mantle.chains.Length, $"{id}: ArmorAura asks for the lines 0 to 3");
            }
        }

        [Test]
        public void AHeadPieceLeavesHisClothesAlone() => Assert.IsNull(GearModel.Head("spike").Dress);

        // The numbers are those of Tools/armor_art/gear/undress.py for the same joints: the proof pictures and the game must leave out the same pixels.
        [Test]
        public void TheVolumesOfTheOldDressAreThoseOfTheProofPictures()
        {
            var places = new[]
            {
                new Vector3(0f, 0f, 50f), new Vector3(0f, 0.774f, 54.425f), new Vector3(0f, 1.677f, 59.587f), new Vector3(0f, 2.709f, 65.486f), new Vector3(0f, 3.869f, 72.123f),
                new Vector3(0f, 4.108f, 78.528f), new Vector3(-6.814f, 3.869f, 66.23f), new Vector3(-13.151f, 3.948f, 57.737f), new Vector3(-20.322f, 3.563f, 49.195f),
                new Vector3(6.814f, 3.869f, 66.23f), new Vector3(13.151f, 3.948f, 57.737f), new Vector3(20.322f, 3.563f, 49.195f), new Vector3(0.3f, 0f, 48.2f),
                new Vector3(0.3f, 0f, 20.8f), new Vector3(0f, 0f, 2.1f), new Vector3(2f, 0f, 48.2f), new Vector3(0f, 0f, 20.8f), new Vector3(0f, 0f, 2.1f),
            };
            var turns = Enumerable.Repeat(Quaternion.identity, GearSpace.Bones).ToArray();
            float U(float y) => 0.5f - y / GearSpace.CellMm;
            float V(float z) => 0.15f + z / GearSpace.CellMm;
            var drawing = new SpriteDrawing
            {
                hands = new[] { 0f, 0f, 0f, 0f, 0f, 1f }, Blade_Hilt = new[] { U(-5f), V(40f) }, Blade_Tip = new[] { U(-30f), V(60f) },
            };
            var found = new KageUndress();
            found.Find(places, turns, drawing);

            void Row(Vector4[] rows, int row, string what, params float[] expected)
            {
                Vector4 a = rows[row * 2], b = rows[row * 2 + 1];
                var actual = new[] { a.x, a.y, a.z, a.w, b.x, b.y, b.z };
                for (int i = 0; i < 7; i++) Assert.AreEqual(expected[i], actual[i], 0.02f, $"{what}, number {i}");
            }
            Row(found.Cloth, 0, "right shin", 0f, 11.824f, 0f, 2.1f, 4.6f, -3.7f, -0.5f);
            Row(found.Cloth, 4, "right thigh", 0f, 48.2f, 0f, 20.8f, 14f, -4.8f, -0.8f);
            Row(found.Cloth, 8, "right sleeve", 3.869f, 66.23f, 3.909f, 56.883f, 5.9f, -18.351f, -1.814f);
            Row(found.Cloth, 12, "trunk", 0f, 47.5f, 3.753f, 71.459f, 9.4f, -6.6f, 7f);
            Row(found.Keep, 0, "right boot", 1.2f, 0.5f, -7.6f, -1.1f, 4.1f, -5.5f, 5.5f);
            Row(found.Keep, 2, "right glove", 3.536f, 48.596f, 3.446f, 46.598f, 5.6f, -23.822f, -22.072f);
            Row(found.Keep, 4, "head", 2.908f, 80.028f, 5.308f, 78.028f, 10.5f, -8.2f, -5.2f);
            Row(found.Keep, 6, "grip", -5f, 40f, 14.131f, 24.695f, 2.5f, -21.922f, -19.572f);
            Row(found.Keep, 7, "blade", -5f, 40f, -30f, 60f, 2.6f, -22.722f, -19.572f);
            Assert.Greater(found.Keep[7].y, found.Keep[7].z, "a hidden glove keeps nothing");
            Assert.AreEqual(-5.8f, found.Neck.z, 0.01f, "the obi");
            Assert.AreEqual(-6.1f, found.Neck.w, 0.01f, "its tails");
            Assert.AreEqual(-7.6f, found.Lacquer, 0.01f, "the scabbard");
        }
    }
}
