using System.Collections.Generic;
using System.Linq;
using Kage.CombatLab;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>What a phone or a browser gets less of (<see cref="PlatformQuality"/>), and what a sprite fighter's rig leaves out everywhere.</summary>
    public class PlatformQualityTests
    {
        bool? _was;
        GameObject _root;

        [SetUp]
        public void SetUp()
        {
            _was = PlatformQuality.Override;
            _root = new GameObject("Platform quality");
        }

        [TearDown]
        public void TearDown()
        {
            PlatformQuality.Override = _was;
            Object.DestroyImmediate(_root);
        }

        [Test]
        public void The_limits_follow_the_override()
        {
            PlatformQuality.Override = false;
            Assert.AreEqual((120, true, 2, 2), (PlatformQuality.TargetFrameRate, PlatformQuality.FilmGrain, PlatformQuality.GearSamples, PlatformQuality.MostGearDensity));
            Assert.AreEqual(1650L << 20, StageSprites.DefaultBudgetBytes);
            PlatformQuality.Override = true;
            Assert.AreEqual((60, false, 1, 1), (PlatformQuality.TargetFrameRate, PlatformQuality.FilmGrain, PlatformQuality.GearSamples, PlatformQuality.MostGearDensity));
            Assert.AreEqual(256L << 20, StageSprites.DefaultBudgetBytes);
        }

        [Test]
        public void A_phones_splash_builds_no_worlds()
        {
            var save = GameRules.DefaultSave(false);
            PlatformQuality.Override = true;
            CollectionAssert.AreEqual(new[] { "pictures", "sounds", "voices", "effects" }, GamePreload.Plan(_root.transform, save).Select(s => s.Name));
            CollectionAssert.AreEqual(new[] { KageCharacter.Id, SpriteRoster.KageBare }, GamePreload.StartupSets(save), "what ships with the game, and his weapon's");
        }

        [Test]
        public void A_set_too_large_for_the_budget_pushes_nothing_out()
        {
            var sets = new List<SpriteFighterSet>();
            var loads = new List<string>();
            SpriteFighterSet Load(string id)
            {
                loads.Add(id);
                var set = ScriptableObject.CreateInstance<SpriteFighterSet>();
                set.name = id;
                set.sprites = new Sprite[0];
                set.timing = new TextAsset(@"{""clips"":[]}");
                sets.Add(set);
                return set;
            }
            try
            {
                var sprites = new StageSprites(Load, budgetBytes: 250) { EstimateBytesOverride = id => id == "raikon" ? 900 : 100 };
                sprites.SetTargets(new[] { "raikon", "kuroe" });
                for (int i = 0; i < 20 && sprites.TickBackground(1.0); i++) { }
                Assert.IsNotNull(sprites.Peek("kuroe"));
                Assert.IsNull(sprites.Peek("raikon"));
                CollectionAssert.AreEqual(new[] { "kuroe" }, loads, "read once, not dropped and read again for ever");
            }
            finally
            {
                foreach (var set in sets) { Object.DestroyImmediate(set.timing); Object.DestroyImmediate(set); }
            }
        }

        [Test]
        public void A_sprite_fighters_rig_has_its_bones_and_builds_its_parts_only_when_they_are_seen()
        {
            Fighter Spawn(bool sprites)
            {
                var root = new GameObject("Fight");
                root.transform.SetParent(_root.transform, false);
                var b = new FightBuilder(root.transform, 170, manualClock: true);
                b.Context.SpriteFighters = sprites;
                return b.Spawn(CharacterCatalog.Get(OrderIronclad.Id), 1, 2f, -1f, new ScriptedInput());
            }
            var plain = Spawn(false);
            var drawn = Spawn(true);
            Assert.IsNotNull(drawn.Sprites);
            Assert.IsTrue(drawn.rig.PartsDeferred);
            Assert.IsEmpty(drawn.rig.Renderers, "nothing hidden is built");
            Assert.IsNotEmpty(plain.rig.Renderers);
            CollectionAssert.AreEqual(plain.rig.bones.Select(b => b.name), drawn.rig.bones.Select(b => b.name));
            for (int i = 0; i < plain.rig.bones.Length; i++)
                Assert.Less(Vector3.Distance(plain.rig.bones[i].position, drawn.rig.bones[i].position), 1e-5f, plain.rig.bones[i].name);
            Assert.AreEqual(plain.GetComponentsInChildren<Collider2D>(true).Length, drawn.GetComponentsInChildren<Collider2D>(true).Length, "hurtboxes and push body");
            Assert.AreEqual(plain.BladeTipLocal, drawn.BladeTipLocal);

            drawn.DrawFrom(null);
            Assert.IsFalse(drawn.rig.PartsDeferred);
            CollectionAssert.AreEquivalent(plain.rig.Renderers.Select(r => r.name), drawn.rig.Renderers.Select(r => r.name), "his part set, whole");
            Assert.IsTrue(drawn.rig.Renderers.All(r => !r.forceRenderingOff));
        }
    }
}
