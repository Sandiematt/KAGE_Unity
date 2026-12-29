using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The two Hollows that first walk Act II's roads (SAN-159): the Hollow Ward (a staff of the spear family, the defensive profile)
    /// and the Hollow Mimic (crescents of the twin family, the ranged profile, kunai). Each has moves of its own since SAN-214. Built like Act I's Hollows: a small character definition
    /// with converted JS stats in the shared Hollow look, registered by id so a stretch wave can spawn them. How they fight is in
    /// HollowWardMimicFightTests.
    /// </summary>
    public class HollowWardMimicTests
    {
        // the pacing multipliers of Tuning/health.json, typed here as literals so a silent edit of the file shows
        const float WardMul = 1.35f, MimicMul = 1.6f;

        [Test]
        public void TheWardIsACatalogEntryWithTheConvertedJsStats()
        {
            var d = CharacterCatalog.Get("hollow_ward");
            Assert.IsNotNull(d, "no catalog entry 'hollow_ward'");
            Assert.AreEqual("Hollow Ward", d.displayName);
            Assert.AreEqual("Memory echo", d.title);
            Assert.AreEqual(210f, d.jsHealth);
            Assert.AreEqual(WardMul, d.healthMul, 1e-6);
            Assert.AreEqual(210f * WardMul * 100f / 232f, d.MaxHealth(), 1e-3, "through the shared health scale");
            Assert.AreEqual(0.08f, d.defense, 1e-6);
            Assert.AreEqual(0.95f, d.damageMul, 1e-6);
            Assert.AreEqual(1.04f, d.bodyScale, 1e-6);
            Assert.IsFalse(d.IsPlayer);
        }

        [Test]
        public void TheWardFightsWithAStaffOfTheSpearFamilyAndTheDefensiveProfile()
        {
            var d = CharacterCatalog.Get("hollow_ward");
            Assert.AreEqual("temple_staff", d.weaponId);
            Assert.AreEqual(WeaponFamilies.Spear, d.family);
            Assert.AreEqual(WeaponFamilies.Spear, WeaponFamilies.FamilyIdOf(d.weaponId));
            Assert.AreEqual("defensive", d.aiProfile);
            Assert.AreEqual("defensive", AiProfiles.Get(d.aiProfile).id);
            Assert.AreEqual(1f, d.moveRate, 1e-6, "the set as authored");
            Assert.AreEqual(CharacterFlags.AshDissolve, d.flags, "no armour, no kunai: it only dissolves into ash");
        }

        [Test]
        public void TheMimicIsACatalogEntryWithTheConvertedJsStats()
        {
            var d = CharacterCatalog.Get("hollow_mimic");
            Assert.IsNotNull(d, "no catalog entry 'hollow_mimic'");
            Assert.AreEqual("Hollow Mimic", d.displayName);
            Assert.AreEqual("Memory echo", d.title);
            Assert.AreEqual(140f, d.jsHealth);
            Assert.AreEqual(MimicMul, d.healthMul, 1e-6);
            Assert.AreEqual(140f * MimicMul * 100f / 232f, d.MaxHealth(), 1e-3, "through the shared health scale");
            Assert.AreEqual(0.02f, d.defense, 1e-6);
            Assert.AreEqual(0.85f, d.damageMul, 1e-6);
            Assert.AreEqual(0.96f, d.bodyScale, 1e-6);
            Assert.IsFalse(d.IsPlayer);
        }

        [Test]
        public void TheMimicFightsWithCrescentsOfTheTwinFamilyKunaiAndTheRangedProfile()
        {
            var d = CharacterCatalog.Get("hollow_mimic");
            Assert.AreEqual("hollow_crescents", d.weaponId);
            Assert.AreEqual(WeaponFamilies.Twin, d.family);
            Assert.AreEqual(WeaponFamilies.Twin, WeaponFamilies.FamilyIdOf(d.weaponId));
            Assert.AreEqual("ranged", d.aiProfile);
            Assert.AreEqual("ranged", AiProfiles.Get(d.aiProfile).id);
            Assert.AreEqual(1f, d.moveRate, 1e-6, "the set as authored");
            Assert.AreEqual(CharacterFlags.CanThrowKunai | CharacterFlags.AshDissolve, d.flags, "it throws kunai and dissolves into ash");
        }

        [TestCase("hollow_ward")]
        [TestCase("hollow_mimic")]
        public void BothAreHollowsInTheSharedLookWithNoFoeStyleOrBossData(string id)
        {
            var d = CharacterCatalog.Get(id);
            var shade = CharacterCatalog.Get("hollow_shade");
            Assert.AreEqual("hollow", Rules.JsTables.Enemy(id).Family, "a Hollow in the JS table");
            Assert.AreEqual(shade.colors.main, d.colors.main, "the Hollow effect colours");
            Assert.AreEqual(shade.colors.dark, d.colors.dark);
            Assert.AreEqual(id, d.partSet);
            Assert.IsNull(d.bossId, "a road foe, not a boss");
            // chest to chest it has two strings of its own and a shove since the owner's order of 2026-12-29; still nothing a boss would have
            Assert.IsTrue(d.abilities.All(a => AbilityCatalog.Get(a) is { } b && (b.inside || b.pushAway)), "close-range attacks alone: " + string.Join(", ", d.abilities));
            Assert.AreEqual(CombatTier.Regular, Fighter.TierOf(d));
            Assert.AreEqual(60f, d.postureMax, "the regular posture bar");
            Assert.AreEqual(1f, d.mass, "no extra mass");
        }

        [TestCase("hollow_ward")]
        [TestCase("hollow_mimic")]
        public void TheirPartSetsAreRegisteredKeepKagesSkeletonAndAreDrawnApartFromTheShade(string id)
        {
            var d = CharacterCatalog.Get(id);
            var set = CharacterCatalog.PartSet(d.partSet);
            Assert.IsNotNull(set, "part set " + id);
            Assert.AreEqual(id, set.Id);
            var rig = set.Build(d);
            Assert.IsNotEmpty(rig.parts);
            Assert.IsFalse(rig.scarf);
            Assert.IsFalse(rig.softCoat);
            foreach (var p in rig.parts)
            {
                bool drawn = p.pts != null ? p.pts.Length >= 3 : p.polys != null && p.polys.Count > 0;
                Assert.IsTrue(drawn, "part " + p.name + " has no shape");
                if (p.pts != null) Assert.Greater(Mathf.Abs(MeshKit.SignedArea(p.pts)), 1e-6f, "part " + p.name + " is flat");
                Assert.AreNotEqual(Palette.Trim, p.color, p.name);
                Assert.AreNotEqual(Palette.TrimDeep, p.color, p.name);
            }
            Assert.AreEqual(rig.parts.Count, rig.parts.Select(p => p.name).Distinct().Count(), "part names are unique");

            var kage = KageModel.Build(KageModel.Look.Kage);
            for (int i = 0; i < (int)B.COUNT; i++)
            {
                Assert.AreEqual(kage.parent[i], rig.parent[i], "parent of " + (B)i);
                Assert.AreEqual(kage.pivot[i], rig.pivot[i], "pivot of " + (B)i);
            }
            Assert.AreEqual(kage.hurt.Count, rig.hurt.Count);

            Assert.AreEqual(HollowPalette.Rim, rig.rimColor, "the Hollow back-light");
            Assert.AreEqual(HollowPalette.Cloth, rig.bodyColor, "the Hollow cloth");
            Assert.IsTrue(rig.parts.Any(p => p.color == HollowPalette.Violet || (p.polys != null && p.polys.Any(q => q.col == HollowPalette.Violet))), "violet glow along the breaks");

            var shade = CharacterCatalog.Get("hollow_shade");
            var names = rig.parts.Select(p => p.name).ToHashSet();
            var snames = CharacterCatalog.PartSet(shade.partSet).Build(shade).parts.Select(p => p.name).ToHashSet();
            Assert.Less(names.Intersect(snames).Count(), snames.Count * 0.6, "well under 60% of the Shade's part names");
        }

        [Test]
        public void TheWardAndTheMimicAreDrawnApartFromEachOther()
        {
            var ward = CharacterCatalog.Get("hollow_ward");
            var mimic = CharacterCatalog.Get("hollow_mimic");
            var wn = CharacterCatalog.PartSet(ward.partSet).Build(ward).parts.Select(p => p.name).ToHashSet();
            var mn = CharacterCatalog.PartSet(mimic.partSet).Build(mimic).parts.Select(p => p.name).ToHashSet();
            Assert.IsTrue(wn.Contains("Hood") && mn.Contains("Hood"));
            Assert.Less(wn.Intersect(mn).Count(), wn.Count * 0.9, "each has its own head and dressing");
        }

        [Test]
        public void BothAreOfferedInTheDevArenaAndOnTheCatalogForAWaveToSpawnById()
        {
            var ids = KageGame.DevFoeIds();
            CollectionAssert.Contains(ids, "hollow_ward");
            CollectionAssert.Contains(ids, "hollow_mimic");
            CollectionAssert.Contains(CharacterCatalog.Ids.ToList(), "hollow_ward");
            CollectionAssert.Contains(CharacterCatalog.Ids.ToList(), "hollow_mimic");
        }

        [TestCase("hollow_ward", "temple_staff")]
        [TestCase("hollow_mimic", "hollow_crescents")]
        public void BothCanBeBuiltAsFightersWithTheirWeaponsAttached(string id, string weapon)
        {
            var root = new GameObject("WardMimicBuild");
            var simMode = Physics2D.simulationMode;
            try
            {
                var b = new FightBuilder(root.transform, 159, manualClock: true);
                b.AddGround();
                var f = b.Spawn(CharacterCatalog.Get(id), 1, new AIInputSource());
                b.Build();
                Assert.AreEqual(weapon, f.Character.weaponId);
                Assert.AreEqual(id, f.Character.id);
            }
            finally
            {
                Object.DestroyImmediate(root);
                GameFeel.ManualClock = null;
                Physics2D.simulationMode = simMode;
            }
        }
    }
}
