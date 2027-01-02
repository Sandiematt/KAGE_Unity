using System.Collections.Generic;
using System.Linq;
using Kage.CombatLab;
using Kage.Rules;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Kage.Tests
{
    public class StageSpritesTests
    {
        readonly List<Object> _made = new();
        readonly List<string> _loads = new();

        /// <summary>
        /// What other fixtures drew stays in memory after them: a fighter's set, the idle preview of one, the sets they put together themselves. Each points at the sheets these tests ask about, and any
        /// of them brings a sheet back. Here every one of those sheets starts on the disk.
        /// </summary>
        [SetUp]
        public void StartCold()
        {
            var wanted = new[] { OrderIronclad.Id, OrderShieldbearer.Id, Shiden.Id, KageCharacter.Id }.SelectMany(SpriteSheetMemory.Sheets).ToHashSet();
            var resident = SpriteSheetMemory.Resident(wanted).Values;
            if (resident.Count == 0) return;
            var sets = Resources.FindObjectsOfTypeAll<SpriteFighterSet>();
            var slices = Resources.FindObjectsOfTypeAll<Sprite>().Where(s => wanted.Contains(AssetDatabase.GetAssetPath(s))).ToArray();
            // the sheets, their slices and the sets go together, as StageSprites lets them go: a slice without its sheet stays empty
            foreach (var set in sets) set.Forget();
            foreach (var sheet in resident) Resources.UnloadAsset(sheet);
            foreach (var slice in slices) Resources.UnloadAsset(slice);
            foreach (var set in sets)
                if (AssetDatabase.Contains(set)) Resources.UnloadAsset(set);
                else Object.DestroyImmediate(set);
        }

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
                ["act1.boss"] = "kage raikon",
                ["interlude.spar"] = "young_kage young_rem",
                ["act2.stretch1"] = "kage hollow_shade hollow_flicker order_runner",
                ["act2.sub1"] = "kage tsugumi",
                ["act2.stretch2"] = "kage hollow_shade hollow_mimic hollow_flicker hollow_ward",
                ["act2.sub2"] = "kage sayo",
                ["act2.stretch3"] = "kage hollow_flicker hollow_shade hollow_mimic hollow_ward order_runner hollow_husk",
                ["act2.sub3"] = "kage utsushi",
                ["act2.stretch4"] = "kage hollow_shade hollow_mimic hollow_flicker hollow_ward hollow_husk",
                ["act2.sub4"] = "kage kasane",
                ["act2.boss"] = "kage akari",
                ["interlude2.road"] = "kage kage_bare order_guard",      // he loses his weapon there
                ["act3.stretch1"] = "kage kage_climb order_mirror order_guard",
                ["act3.stretch2"] = "kage kage_climb order_stalker order_guard order_mirror",
                ["act3.sub1"] = "kage gonryu",
                ["act3.stretch3"] = "kage kage_climb order_halberdier order_guard order_mirror order_stalker",
                ["act3.sub2"] = "kage shizune",
                ["act3.stretch4"] = "kage kage_climb order_lamp order_guard order_halberdier order_mirror order_stalker",
                ["act3.stretch5"] = "kage kage_climb order_powder order_guard order_mirror order_stalker order_halberdier order_lamp",
                ["act3.sub3"] = "kage moro",
                ["act3.stretch6"] = "kage kage_climb order_dancer order_guard order_stalker order_lamp order_mirror order_powder",
                ["act3.sub4"] = "kage nagi",
                ["act3.stretch7"] = "kage kage_climb order_breaker order_guard order_mirror order_halberdier order_dancer order_powder",
                ["act3.stretch8"] = "kage kage_climb order_mute order_guard order_mirror order_stalker order_lamp order_halberdier order_dancer order_breaker order_powder",
                ["act3.sub5"] = "kage soma",
                ["act3.boss"] = "kage takashi",
                // the echoes bring the sets of those they repeat, and none of their own
                ["act4.stretch1"] = "kage hollow_shade hollow_husk",
                ["act4.stretch2"] = "kage kage_climb order_stalker hollow_flicker hollow_ward",
                ["act4.sub1"] = "kage raikon",
                ["act4.stretch3"] = "kage hollow_mimic hollow_shade hollow_ward",
                ["act4.stretch4"] = "kage kage_climb order_dancer hollow_mimic hollow_flicker",
                ["act4.sub2"] = "kage akari",
                ["act4.stretch5"] = "kage order_halberdier hollow_ward hollow_husk",
                ["act4.stretch6"] = "kage kage_climb order_mute hollow_husk hollow_mimic",
                ["act4.sub3"] = "kage takashi",
                ["act4.stretch7"] = "kage order_breaker hollow_shade hollow_flicker hollow_husk hollow_ward hollow_mimic",
                ["act4.stretch8"] = "kage kage_climb hollow_ward hollow_flicker hollow_shade hollow_husk order_stalker hollow_mimic order_halberdier order_breaker order_dancer order_mute",
                ["act4.boss"] = "kage " + (System.IO.File.Exists(AddressableSprites.Folder + CorruptedRem.Id + ".asset") ? CorruptedRem.Id : YoungRem.Id),       // the boy he was, until his own drawings are there
                ["act5.witness"] = "",        // coming soon: a name on the map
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

        /// <summary>One of Kage's weapons at a time: the sheets of the others stay on the disk.</summary>
        [Test]
        public void Only_the_equipped_weapons_set_is_held()
        {
            var his = new[] { KageCharacter.Id, SpriteRoster.KageBare }.Concat(SpriteRoster.KageSets).ToArray();
            var save = GameRules.DefaultSave(false);
            var sprites = new StageSprites(Load);
            foreach (string weapon in WeaponFamilies.PlayableWeapons())
            {
                save.equipped.weapon = weapon;
                sprites.Prepare("act1.sub1", save);
                string set = SpriteRoster.KageWeapons.ContainsKey(weapon) ? SpriteRoster.KageSet(weapon) : weapon == "fists" ? SpriteRoster.KageBare :
                    weapon == "kagehira_yurei" ? null : SpriteRoster.KageKatanas[weapon];      // withheld from the player, and drawn by no set yet
                // a spear can stay in the sub-boss he finishes with it: his empty hands come along (Finishers.LeavesWeapon)
                var held = set == null ? new string[0] : Finishers.LeavesWeapon(weapon) ? new[] { set, SpriteRoster.KageBare } : new[] { set };
                CollectionAssert.AreEquivalent(held, his.Where(h => sprites.Get(h) != null).ToArray(), weapon);
                sprites.AnyHands = true;
                Assert.AreEqual("kage_tsubame", sprites.Get("kage_tsubame").name, "a dev road reads what F8 takes up");
                sprites.AnyHands = false;
            }
            save.equipped.weapon = "mizuchi";
            sprites.Prepare("act1.stretch1", save);
            CollectionAssert.AreEqual(new[] { "kage_mizuchi" }, his.Where(h => sprites.Get(h) != null), "no sub-boss on a road to leave it in");
            save.equipped.weapon = "onikiri";
            StageSprites.SwordBreakers.Add("act1.sub1");
            try { sprites.Prepare("act1.sub1", save); }
            finally { StageSprites.SwordBreakers.Remove("act1.sub1"); }
            CollectionAssert.AreEquivalent(new[] { "kage_onikiri", SpriteRoster.KageBare }, his.Where(h => sprites.Get(h) != null), "one that can break");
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
        public void Prepare_brings_in_every_sheet_before_anyone_draws()
        {
            var sheets = SpriteSheetMemory.Sheets(OrderIronclad.Id);
            var kage = SpriteSheetMemory.Sheets(KageCharacter.Id);
            Assert.IsNotEmpty(sheets);
            Assert.IsNotEmpty(kage);
            sheets.UnionWith(kage);
            var sprites = new StageSprites();
            try
            {
                sprites.Prepare("act1.stretch4");
                sprites.Prepare(null);
                Assert.IsEmpty(SpriteSheetMemory.Resident(sheets), "start cold");
                sprites.Prepare("act1.stretch4");
                CollectionAssert.AreEquivalent(sheets, SpriteSheetMemory.Resident(sheets).Keys);
            }
            finally { sprites.Prepare(null); }
        }

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator Prepare_finishes_a_partly_prefetched_set()
        {
            var sheets = SpriteSheetMemory.Sheets(OrderIronclad.Id);
            var sprites = new StageSprites();
            try
            {
                sprites.Prepare("act1.stretch4");
                sprites.Prepare("act1.sub4");
                var reads = sprites.Prefetch("act1.stretch4");
                while (reads.MoveNext() && SpriteSheetMemory.Resident(sheets).Count == 0) yield return null;
                int before = SpriteSheetMemory.Resident(sheets).Count;
                Assert.Greater(before, 0);
                Assert.Less(before, sheets.Count, "the read spans more than one frame");
                sprites.Prepare("act1.stretch4");
                CollectionAssert.AreEquivalent(sheets, SpriteSheetMemory.Resident(sheets).Keys);
            }
            finally { sprites.Prepare(null); }
        }

        [Test]
        public void Leaving_the_archive_unloads_its_sheets_and_keeps_Kages_drawing()
        {
            var sprites = new StageSprites();
            try
            {
                sprites.Prepare("act1.stretch4");
                var ironclad = sprites.Get(OrderIronclad.Id);
                var sheets = SpriteSheetMemory.Sheets(OrderIronclad.Id);
                var kage = sprites.Get(KageCharacter.Id);
                var idle = kage.Clips[SpriteClips.Idle];
                var shared = SpriteSheetMemory.Sheets(KageCharacter.Id);
                Assert.IsNotEmpty(sheets);
                CollectionAssert.AreEquivalent(sheets, SpriteSheetMemory.Resident(sheets).Keys);
                sprites.Prepare("act1.sub4");
                Assert.IsEmpty(SpriteSheetMemory.Resident(sheets), "every departing texture was unloaded");
                Assert.IsTrue(ironclad == null, "the old set was unloaded");
                Assert.AreSame(kage, sprites.Get(KageCharacter.Id));
                Assert.AreSame(idle, kage.Clips[SpriteClips.Idle]);
                CollectionAssert.AreEquivalent(shared, SpriteSheetMemory.Resident(shared).Keys);
            }
            finally { sprites.Prepare(null); }
        }

        [Test]
        public void From_the_map_the_last_stage_goes_before_the_next_one_is_read()
        {
            var sprites = new StageSprites();
            var road = SpriteSheetMemory.Sheets(OrderIronclad.Id);
            road.UnionWith(SpriteSheetMemory.Sheets(OrderShieldbearer.Id));
            var kages = SpriteSheetMemory.Sheets(KageCharacter.Id);
            var next = SpriteSheetMemory.Sheets(Shiden.Id);
            try
            {
                sprites.Prepare("act1.stretch4");
                var kage = sprites.Get(KageCharacter.Id);
                Assert.IsTrue(sprites.ReleaseOthers("act1.sub4"));
                Assert.IsEmpty(SpriteSheetMemory.Resident(road), "gone before a sheet of the next stage is in");
                Assert.IsEmpty(SpriteSheetMemory.Resident(next));
                Assert.AreSame(kage, sprites.Get(KageCharacter.Id));
                CollectionAssert.AreEquivalent(kages, SpriteSheetMemory.Resident(kages).Keys, "Kage stays");
                sprites.Prepare("act1.sub4");
                CollectionAssert.AreEquivalent(next, SpriteSheetMemory.Resident(next).Keys);
                Assert.AreSame(kage, sprites.Get(KageCharacter.Id));
                // the same stage again keeps everything
                Assert.IsFalse(sprites.ReleaseOthers("act1.sub4"));
                CollectionAssert.AreEquivalent(next, SpriteSheetMemory.Resident(next).Keys);
            }
            finally { sprites.Prepare(null); }
        }

        [Test]
        public void A_sheet_used_by_a_different_held_set_survives_the_release()
        {
            var sprites = new StageSprites();
            sprites.Prepare("act1.stretch4");
            var source = sprites.Get(OrderIronclad.Id);
            var slice = source.Clips[SpriteClips.Idle].sprites[0];
            string sheet = AssetDatabase.GetAssetPath(slice);
            var sheets = SpriteSheetMemory.Sheets(OrderIronclad.Id);
            var shade = Load(HollowShade.Id);
            shade.sprites[0] = slice;
            var other = new StageSprites(id => id == HollowShade.Id ? shade : null);
            try
            {
                other.Prepare("prologue.1");
                sprites.Prepare("act1.sub4");
                CollectionAssert.AreEquivalent(new[] { sheet }, SpriteSheetMemory.Resident(sheets).Keys);
                Assert.AreSame(shade, other.Get(HollowTutorial.Id));
            }
            finally
            {
                other.Prepare(null);
                // Return ownership of the borrowed sheet to the real set for cleanup.
                sprites.Prepare("act1.stretch4");
                sprites.Prepare(null);
            }
        }

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator Returning_to_the_archive_rebuilds_every_clip_and_draws_again()
        {
            var sprites = new StageSprites();
            var root = new GameObject("Reloaded picture");
            try
            {
                sprites.Prepare("act1.stretch4");
                var first = sprites.Get(OrderIronclad.Id);
                var oldIdle = first.Clips[SpriteClips.Idle];
                var sheets = SpriteSheetMemory.Sheets(OrderIronclad.Id);
                sprites.Prepare("act1.sub4");
                Assert.IsEmpty(SpriteSheetMemory.Resident(sheets));
                var reads = sprites.Prefetch("act1.stretch4");
                while (reads.MoveNext()) yield return null;
                CollectionAssert.AreEquivalent(sheets, SpriteSheetMemory.Resident(sheets).Keys, "prefetch alone finished the sheets");
                sprites.Prepare("act1.stretch4");
                var set = sprites.Get(OrderIronclad.Id);
                Assert.AreNotSame(oldIdle, set.Clips[SpriteClips.Idle]);
                var view = root.AddComponent<SpriteFighterView>();
                view.set = set;
                view.body = root.AddComponent<SpriteRenderer>();
                foreach (var clip in set.Clips.Values)
                {
                    Assert.IsTrue(clip.sprites.All(s => s != null && s.texture != null), clip.id);
                    view.Show(clip, 0f, Vector2.zero, 1f);
                    Assert.IsTrue(view.body.sprite != null && view.body.sprite.texture != null, clip.id);
                }
            }
            finally { Object.DestroyImmediate(root); sprites.Prepare(null); }
        }

        [Test]
        public void A_live_fighter_then_its_last_afterimage_keep_the_sheet_until_both_are_gone()
        {
            var sprites = new StageSprites();
            sprites.Prepare("act1.stretch4");
            var root = new GameObject("Still drawing");
            GameObject ghost = null;
            var mode = Physics2D.simulationMode;
            try
            {
                var fight = new FightBuilder(root.transform, 182, manualClock: true);
                fight.Context.SpriteFighters = true;
                fight.Context.StageSprites = sprites;
                var foe = fight.Spawn(CharacterCatalog.Get(OrderIronclad.Id), 1, new ScriptedInput());
                var sheet = new[] { AssetDatabase.GetAssetPath(foe.Sprites.Body.sprite) };
                sprites.Prepare("act1.sub4");
                Assert.AreEqual(1, SpriteSheetMemory.Resident(sheet).Count);
                ghost = foe.rig.Snapshot(Color.red, 40, silhouette: true);
                Object.DestroyImmediate(root);
                sprites.ReleaseUnused();
                Assert.AreEqual(1, SpriteSheetMemory.Resident(sheet).Count, "the afterimage outlives the fighter");
                Object.DestroyImmediate(ghost);
                sprites.ReleaseUnused();
                Assert.IsEmpty(SpriteSheetMemory.Resident(sheet), "released without another stage change");
            }
            finally
            {
                if (ghost != null) Object.DestroyImmediate(ghost);
                if (root != null) Object.DestroyImmediate(root);
                sprites.Prepare(null);
                GameFeel.ManualClock = null;
                Physics2D.simulationMode = mode;
            }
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

        SpriteFighterSet LoadWithTwoClips(string id)
        {
            _loads.Add(id);
            var set = ScriptableObject.CreateInstance<SpriteFighterSet>();
            set.name = id;
            var idleTex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var atkTex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var depthTex = new Texture2D(4, 4, TextureFormat.R8, false) { name = "Idle" };
            var idle = Sprite.Create(idleTex, new Rect(0, 0, 4, 4), Vector2.zero);
            idle.name = "Idle_00";
            var atk = Sprite.Create(atkTex, new Rect(0, 0, 4, 4), Vector2.zero);
            atk.name = "Slash_00";
            set.sprites = new[] { atk, idle };
            set.depths = new[] { depthTex };
            set.timing = new TextAsset(@"{""clips"":[{""id"":""Slash"",""frameCount"":1,""fps"":1,""loop"":false,""images"":[{}],""drawings"":[0]},{""id"":""Idle"",""frameCount"":1,""fps"":1,""loop"":true,""images"":[{}],""drawings"":[0]}]}");
            _made.Add(idleTex);
            _made.Add(atkTex);
            _made.Add(depthTex);
            _made.Add(idle);
            _made.Add(atk);
            _made.Add(set.timing);
            _made.Add(set);
            return set;
        }

        [Test]
        public void Idle_colour_and_depth_sheets_read_before_attack_sheets()
        {
            var set = LoadWithTwoClips("kage_test");
            Assert.IsFalse(set.IdleSheetsRead);
            Assert.IsFalse(set.AllSheetsRead);
            while (set.ReadNextIdleSheet()) { }
            Assert.IsTrue(set.IdleSheetsRead, "Idle colour and depth are ready first");
            Assert.IsFalse(set.AllSheetsRead, "attack sheet has not been read yet");
            while (set.ReadNextSheet()) { }
            Assert.IsTrue(set.AllSheetsRead);
        }

        [Test]
        public void Budgeted_cache_keeps_recent_stages_and_evicts_least_recently_used_unpinned_sets()
        {
            const long Unit = 100;
            var sprites = new StageSprites(Load, budgetBytes: 3 * Unit) { EstimateBytesOverride = _ => Unit };
            sprites.Prepare("prologue.1"); // kage + hollow_shade (200 / 300)
            var shade = sprites.Get("hollow_shade");
            Assert.IsNotNull(shade);

            sprites.Prepare("act1.sub1"); // kage + kuroe -> shade stays warm (300 / 300)
            Assert.AreSame(shade, sprites.Peek("hollow_shade"), "fits in budget so it stays resident");
            Assert.AreEqual(300, sprites.ResidentBytes);

            // Touching shade above made kuroe pinned; now move to act1.sub2 (kage + garan = 200, plus shade/kuroe would be 400 > 300).
            // kuroe was used BEFORE we peeked shade, so kuroe is the least-recently-used unpinned set and evicts first.
            sprites.Prepare("act1.sub2");
            Assert.IsNotNull(sprites.Peek("garan"));
            Assert.IsNotNull(sprites.Peek("kage"));
            Assert.IsNotNull(sprites.Peek("hollow_shade"), "more recently used set stays");
            Assert.IsNull(sprites.Peek("kuroe"), "least recently used unpinned set was evicted");
            Assert.LessOrEqual(sprites.ResidentBytes, sprites.BudgetBytes);
        }

        [Test]
        public void Budgeted_cache_never_evicts_a_set_still_being_drawn()
        {
            const long Unit = 100;
            var sprites = new StageSprites(Load, budgetBytes: 2 * Unit) { EstimateBytesOverride = _ => Unit };
            sprites.Prepare("act1.sub1"); // kage + kuroe
            var kuroe = sprites.Get("kuroe");
            var go = new GameObject("DrawnKuroe");
            try
            {
                var view = go.AddComponent<SpriteFighterView>();
                view.set = kuroe;
                view.body = go.AddComponent<SpriteRenderer>();
                view.Show(kuroe.Clips[SpriteClips.Idle], 0f, Vector2.zero, 1f);
                sprites.Prepare("act1.sub2"); // kage + garan: over budget, but kuroe is still drawn!
                Assert.AreSame(kuroe, sprites.Peek("kuroe"), "drawn set cannot be evicted while its renderer lives");
                Object.DestroyImmediate(go);
                go = null;
                sprites.Prepare("act1.sub3"); // now kuroe has no live renderer and can be evicted
                Assert.IsNull(sprites.Peek("kuroe"));
            }
            finally
            {
                if (go != null) Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void The_loading_bars_share_grows_with_every_set_that_is_in()
        {
            var sprites = new StageSprites(Load, budgetBytes: 1000) { EstimateBytesOverride = id => id == "raikon" ? 300 : 100 };
            float before = sprites.StageProgress("act1.boss");
            Assert.AreEqual(0f, before);
            sprites.RequestAsync("raikon");
            while (!sprites.StepAll("raikon", 1.0)) { }
            float his = sprites.StageProgress("act1.boss");
            Assert.That(his, Is.InRange(0.5f, 0.95f), "the largest set is most of the way");
            var reads = sprites.Prefetch("act1.boss");
            while (reads.MoveNext()) { }
            Assert.AreEqual(1f, sprites.StageProgress("act1.boss"), 1e-4f);
        }

        [Test]
        public void Background_preloader_respects_priority_budget_and_reprioritisation()
        {
            const long Unit = 100;
            var sprites = new StageSprites(Load, budgetBytes: 2 * Unit) { EstimateBytesOverride = _ => Unit };
            sprites.SetTargets(new[] { "kage", "kuroe", "garan" }, new[] { "kage" });
            while (sprites.TickBackground(0.05)) { }
            Assert.IsNotNull(sprites.Peek("kage"));
            Assert.IsNotNull(sprites.Peek("kuroe"));
            Assert.IsNull(sprites.Peek("garan"), "third set skipped because budget is 200 and kage+kuroe are higher priority");

            // Reprioritise to hisame: kuroe is no longer in targets and unpinned, so it evicts for hisame.
            sprites.SetTargets(new[] { "kage", "hisame" }, new[] { "kage" });
            while (sprites.TickBackground(0.05)) { }
            Assert.IsNotNull(sprites.Peek("hisame"));
            Assert.IsNull(sprites.Peek("kuroe"));
        }
    }
}
