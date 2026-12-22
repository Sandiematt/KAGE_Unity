using System.Collections.Generic;
using System.Linq;
using Kage.CombatLab;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    public class StageSpritesTests
    {
        readonly List<Object> _made = new();
        readonly List<string> _loads = new();

        [TearDown]
        public void TearDown()
        {
            for (int i = _made.Count - 1; i >= 0; i--) Object.DestroyImmediate(_made[i]);
            _made.Clear();
            _loads.Clear();
        }

        SpriteFighterSet Load(string id)
        {
            _loads.Add(id);
            var set = ScriptableObject.CreateInstance<SpriteFighterSet>();
            set.name = id;
            var idle = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.zero);
            idle.name = "Idle_00";
            set.sprites = new[] { idle };
            set.timing = new TextAsset(@"{""clips"":[{""id"":""Idle"",""frameCount"":1,""fps"":1,""loop"":true,""images"":[{}],""drawings"":[0]}]}");
            _made.Add(idle);
            _made.Add(set.timing);
            _made.Add(set);
            return set;
        }

        [Test]
        public void Every_stage_prepares_just_its_sprite_fighters()
        {
            var expected = new Dictionary<string, string>
            {
                ["prologue.1"] = "kage hollow_shade",
                ["act1.stretch1"] = "kage order_footman order_runner hollow_shade",
                ["act1.sub1"] = "kage kuroe",
                ["act1.stretch2"] = "kage order_footman order_chainthrower order_runner",
                ["act1.sub2"] = "kage garan",
                ["act1.stretch3"] = "kage order_shieldbearer order_footman order_runner hollow_flicker order_chainthrower hollow_shade",
                ["act1.sub3"] = "kage hisame",
                ["act1.stretch4"] = "kage order_footman order_shieldbearer order_chainthrower order_runner order_ironclad hollow_husk",
                ["act1.sub4"] = "kage shiden",
                ["act1.boss"] = "kage",
                ["interlude.spar"] = "",
                ["act2.stretch1"] = "kage hollow_shade hollow_flicker order_runner",
                ["act2.sub1"] = "kage",
                ["act2.stretch2"] = "kage hollow_shade hollow_flicker",
                ["act2.sub2"] = "kage",
                ["act2.stretch3"] = "kage hollow_shade hollow_flicker order_runner hollow_husk",
                ["act2.sub3"] = "kage",
                ["act2.stretch4"] = "kage hollow_husk hollow_flicker hollow_shade",
                ["act2.sub4"] = "kage",
                ["act2.boss"] = "kage",
            };
            CollectionAssert.AreEquivalent(GameRules.Stages.Select(s => s.Id), expected.Keys);
            foreach (var stage in GameRules.Stages)
            {
                _loads.Clear();
                var sprites = new StageSprites(Load);
                sprites.Prepare(stage.Id);
                var ids = expected[stage.Id].Split(' ', System.StringSplitOptions.RemoveEmptyEntries);
                CollectionAssert.AreEquivalent(ids, _loads, stage.Id);
                foreach (var id in ids) Assert.AreEqual(id, sprites.Get(id).name, stage.Id);
            }
        }

        [Test]
        public void Changing_stage_releases_only_departing_sets_and_the_two_Hollows_share_one()
        {
            var sprites = new StageSprites(Load);
            sprites.Prepare("act1.stretch1");
            var kage = sprites.Get("kage");
            var shade = sprites.Get("hollow_shade");
            _loads.Clear();
            Assert.IsTrue(sprites.Prepare("prologue.1"));
            Assert.IsNull(sprites.Get("order_footman"));
            Assert.IsNull(sprites.Get("order_runner"));
            Assert.AreSame(kage, sprites.Get("kage"));
            Assert.AreSame(shade, sprites.Get("hollow_shade"));
            Assert.AreSame(shade, sprites.Get("hollow_tutorial"));
            Assert.IsEmpty(_loads);
            Assert.IsTrue(sprites.Prepare("interlude.spar"));
            Assert.IsNull(sprites.Get("kage"));
            Assert.IsNull(sprites.Get("hollow_tutorial"));
        }

        [Test]
        public void Prefetch_keeps_the_outgoing_stage_until_its_world_is_put_away()
        {
            var sprites = new StageSprites(Load);
            sprites.Prepare("act1.sub1");
            var outgoing = sprites.Get("kuroe");
            _loads.Clear();
            var reads = sprites.Prefetch("act1.stretch2");
            while (reads.MoveNext()) { }
            CollectionAssert.AreEquivalent(new[] { "order_footman", "order_chainthrower", "order_runner" }, _loads);
            Assert.AreSame(outgoing, sprites.Get("kuroe"));
            var incoming = sprites.Get("order_chainthrower");
            Assert.IsNotNull(incoming);
            _loads.Clear();
            Assert.IsTrue(sprites.Prepare("act1.stretch2"));
            Assert.IsNull(sprites.Get("kuroe"));
            Assert.AreSame(incoming, sprites.Get("order_chainthrower"));
            Assert.IsEmpty(_loads);
        }

        [Test]
        public void A_retry_reuses_even_the_answer_that_a_set_is_missing()
        {
            var sprites = new StageSprites(id =>
            {
                if (id == "kage") return Load(id);
                _loads.Add(id);
                return null;
            });
            sprites.Prepare("act1.sub2");
            var kage = sprites.Get("kage");
            CollectionAssert.AreEquivalent(new[] { "kage", "garan" }, _loads);
            _loads.Clear();
            Assert.IsFalse(sprites.Prepare("act1.sub2"));
            Assert.IsFalse(sprites.Prefetch("act1.sub2").MoveNext());
            Assert.AreSame(kage, sprites.Get("kage"));
            Assert.IsNull(sprites.Get("garan"));
            Assert.IsEmpty(_loads);
        }

        [Test]
        public void A_later_wave_draws_from_the_set_ready_before_the_road_began()
        {
            var data = StretchData.FromId("act1.stretch1");
            var sprites = new StageSprites(Load);
            sprites.Prepare(data.Id);
            var runner = sprites.Get(OrderRunner.Id);
            Assert.IsNotNull(runner);
            _loads.Clear();
            var root = new GameObject("Road");
            var mode = Physics2D.simulationMode;
            try
            {
                var fight = new FightBuilder(root.transform, 182, manualClock: true);
                fight.Context.SpriteFighters = true;
                fight.Context.StageSprites = sprites;
                var kage = fight.Spawn(KageCharacter.Def(GameRules.DefaultSave(false)), 0, new ScriptedInput());
                var ctx = fight.Build();
                ctx.Begin();
                using var road = new StretchSession(ctx, fight, data, kage);
                road.Begin();
                kage.ResetForRound((float)data.Encounters[0].X + .1f, 1f);
                for (int i = 0; i < 60 && road.StretchWave < 1; i++) road.LateTick();
                Assert.AreEqual(1, road.StretchWave);
                foreach (var foe in road.Foes) foe.state = FState.KO;
                for (int i = 0; i < 60 && road.StretchWave < 2; i++) road.LateTick();
                Assert.AreEqual(2, road.StretchWave);
                var arrived = road.Foes.Single(f => f.CharacterId == OrderRunner.Id);
                Assert.AreSame(runner, arrived.Sprites.Set);
                Assert.IsEmpty(_loads);
            }
            finally
            {
                Object.DestroyImmediate(root);
                GameFeel.ManualClock = null;
                Physics2D.simulationMode = mode;
            }
        }
    }
}
