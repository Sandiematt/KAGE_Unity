using System.Linq;
using NUnit.Framework;
using Kage.Rules;

namespace Kage.Tests
{
    // What the Armory shows (SAN-90): the listing, the selected item's tier, level, stats, perks and lock hint, the stat
    // preview of the next level and what the buttons say. Expected numbers are the ones the JS Armory shows for the same
    // saves (read off its screenshots in Screenshots/review/SAN-90/js), not recomputed from the rules.
    public class ArmoryViewTests
    {
        // the JS review save: 1500 coins, 30 gems, Kagetsu level 3, Tsubame, Kuro Zukin level 2, Ronin Armor
        static SaveData MidGame()
        {
            var s = GameRules.DefaultSave(false);
            s.coins = 1500;
            s.gems = 30;
            s.owned.weapons["kagetsu"] = 3;
            s.owned.weapons["tsubame"] = 1;
            s.owned.armors["ronin_yoroi"] = 1;
            s.equipped.weapon = "kagetsu";          // bought and worn (a new save starts with Mumei)
            return s;
        }

        static ArmoryView View(SaveData save, ArmoryTab tab, string id = null)
        {
            return ArmoryView.Build(save, tab, id);
        }

        // ---- the listing ----

        [Test]
        public void Weapons_are_listed_cheapest_tier_first_without_enemy_gear_fists_or_withheld_boss_weapons()
        {
            var v = View(MidGame(), ArmoryTab.Weapons);
            // the owner's tiers (docs/weapon-styles.md): one common, rare, epic, then the two legendary weapons last
            CollectionAssert.AreEqual(
                new[] { "mumei", "kagetsu", "tsubame", "shizuka", "onikiri", "mizuchi", "yamigama", "nichirin", "iwakudaki" },
                v.Tiles.Select(t => t.Id).ToArray());
        }

        [Test]
        public void The_armor_tab_is_one_list_ordered_by_five_tier_rarity_with_owned_trophies_before_legendary()
        {
            var save = MidGame();
            var v = View(save, ArmoryTab.Armor);
            Assert.AreEqual(8, v.Tiles.Length);
            Assert.AreEqual("tachibana_yoroi", v.Tiles[0].Id);
            Assert.AreEqual("mugen_yoroi", v.Tiles[7].Id);
            Assert.AreEqual("legendary", v.Tiles[6].TierId);
            Assert.AreEqual("legendary", v.Tiles[7].TierId);
            save.owned.armors["ikazuchi_do"] = 1;
            var withReward = View(save, ArmoryTab.Armor);
            Assert.AreEqual(9, withReward.Tiles.Length);
            Assert.AreEqual("ikazuchi_do", withReward.Tiles[6].Id);
            Assert.AreEqual("yurei_yoroi", withReward.Tiles[7].Id);
            Assert.AreEqual("mugen_yoroi", withReward.Tiles[8].Id);
        }

        [Test]
        public void The_armor_tab_opens_on_the_armour_worn_even_a_reward_armour()
        {
            var save = MidGame();
            save.owned.armors["ikazuchi_do"] = 1;
            save.equipped.armor = "ikazuchi_do";
            var v = View(save, ArmoryTab.Armor);
            Assert.AreEqual("ikazuchi_do", v.SelectedId);
            Assert.IsTrue(v.Tiles.Single(t => t.Id == "ikazuchi_do").Equipped);
        }

        [Test]
        public void The_selection_starts_on_what_is_equipped_and_falls_back_to_the_first_item()
        {
            var save = MidGame();
            save.equipped.weapon = "tsubame";
            Assert.AreEqual("tsubame", View(save, ArmoryTab.Weapons).SelectedId);
            Assert.AreEqual("messy_layers", View(save, ArmoryTab.Hairstyles, "messy_layers").SelectedId);
            // a worn armour the Armory does not list (a later-act one dev mode wore): the list's first item is selected
            save.equipped.armor = "shirabe_do";
            Assert.AreEqual("tachibana_yoroi", View(save, ArmoryTab.Armor).SelectedId);
            Assert.AreEqual("tsubame", View(save, ArmoryTab.Weapons, "no_such_weapon").SelectedId, "an id the row does not hold falls back to what is worn");
        }

        [Test]
        public void Tiles_say_what_is_owned_equipped_locked_and_what_the_rest_cost()
        {
            var v = View(MidGame(), ArmoryTab.Weapons, "onikiri");
            var mumei = v.Tiles[0];
            Assert.IsTrue(mumei.Owned, "the starter is owned");
            Assert.IsFalse(mumei.Equipped, "MidGame wears Kagetsu");
            var kagetsu = v.Tiles.Single(t => t.Id == "kagetsu");
            Assert.IsTrue(kagetsu.Owned);
            Assert.IsTrue(kagetsu.Equipped);
            var onikiri = v.Tiles.Single(t => t.Id == "onikiri");
            Assert.IsFalse(onikiri.Owned);
            Assert.IsTrue(onikiri.Selected);
            Assert.AreEqual(1400, onikiri.Coins);
            Assert.AreEqual(0, onikiri.Gems);
        }

        // ---- the selected weapon ----

        [Test]
        public void A_weapon_owned_at_level_3_shows_its_stats_and_what_the_next_level_adds()
        {
            var v = View(MidGame(), ArmoryTab.Weapons, "kagetsu");
            Assert.AreEqual("Rare · Katana", v.TierLine);
            Assert.AreEqual("rare", v.TierId);
            Assert.AreEqual("Kagetsu", v.Name);
            Assert.AreEqual(3, v.Level);
            Assert.AreEqual(8, v.MaxLevel);
            Assert.AreEqual("3 / 8", v.LevelText);
            Assert.IsTrue(v.Equipped);
            CollectionAssert.AreEqual(new[] { "Damage", "Speed", "Reach" }, v.Stats.Select(s => s.Label).ToArray());
            CollectionAssert.AreEqual(new[] { "70", "67", "60" }, v.Stats.Select(s => s.Value).ToArray());
            CollectionAssert.AreEqual(new[] { "+4", "+2", "+1" }, v.Stats.Select(s => s.Preview).ToArray());
            Assert.AreEqual(70 / 1.8, v.Stats[0].Pct, 0.05);
            Assert.AreEqual(4 / 1.8, v.Stats[0].PreviewPct, 0.05);
        }

        [Test]
        public void An_unowned_weapon_shows_level_one_stats_and_no_preview()
        {
            var v = View(MidGame(), ArmoryTab.Weapons, "onikiri");
            Assert.AreEqual("Epic · Cleaver", v.TierLine);
            Assert.AreEqual("Not owned", v.LevelText);
            CollectionAssert.AreEqual(new[] { "82", "38", "54" }, v.Stats.Select(s => s.Value).ToArray());
            Assert.IsTrue(v.Stats.All(s => string.IsNullOrEmpty(s.Preview)));
        }

        [Test]
        public void A_weapon_that_climbs_a_tier_with_levels_shows_the_tier_it_has_reached()
        {
            var save = MidGame();
            save.owned.weapons["mumei"] = 4;
            Assert.AreEqual("Rare · Katana", View(save, ArmoryTab.Weapons, "mumei").TierLine);
            save.owned.weapons["mumei"] = 7;
            Assert.AreEqual("Epic · Katana", View(save, ArmoryTab.Weapons, "mumei").TierLine);
        }

        [Test]
        public void No_weapon_describes_a_rage_art()
        {
            var save = MidGame();
            foreach (var w in JsTables.AllWeapons) save.owned.weapons[w.Id] = 1;        // the boss weapons too: their JS words named an art
            foreach (var w in JsTables.AllWeapons)
            {
                var v = View(save, ArmoryTab.Weapons, w.Id);
                Assert.IsFalse(v.Boxes.Any(b => !b.Warn), w.Id + " has no gold box");
                string desc = ArmoryText.Desc(w);
                StringAssert.DoesNotContain("rage art", (desc ?? "").ToLowerInvariant(), w.Id);
                if (!string.IsNullOrEmpty(desc)) StringAssert.EndsWith(".", desc, w.Id + " still ends on a whole sentence");
            }
            Assert.AreEqual("Takashi's odachi. Slow, broad father-style arcs that land like a cleaver.", ArmoryText.Desc(JsTables.Weapon("shinsen")));
        }

        // ---- the buttons ----

        [Test]
        public void An_unowned_item_offers_Buy_with_its_price_and_is_disabled_when_the_coins_are_short()
        {
            var save = MidGame();
            var v = View(save, ArmoryTab.Weapons, "onikiri");
            Assert.AreEqual(ArmoryAction.Buy, v.Primary.Action);
            Assert.AreEqual("Buy", v.Primary.Label);
            Assert.AreEqual(1400, v.Primary.Coins);
            Assert.IsTrue(v.Primary.Enabled);
            Assert.IsFalse(v.Equip.Enabled, "an item you don't own can't be equipped");
            save.coins = 1399;
            Assert.IsFalse(View(save, ArmoryTab.Weapons, "onikiri").Primary.Enabled);
        }

        [Test]
        public void A_gem_item_checks_the_gems_and_the_Mugen_Armor_needs_both()
        {
            var save = MidGame();
            save.coins = 4200; save.gems = 24;
            var mugen = View(save, ArmoryTab.Armor, "mugen_yoroi");
            Assert.AreEqual(4200, mugen.Primary.Coins);
            Assert.AreEqual(25, mugen.Primary.Gems);
            Assert.IsFalse(mugen.Primary.Enabled, "one gem short");
            save.gems = 25;
            Assert.IsTrue(View(save, ArmoryTab.Armor, "mugen_yoroi").Primary.Enabled);
        }

        [Test]
        public void An_owned_item_offers_Upgrade_at_the_JS_cost_and_Mastered_at_its_cap()
        {
            var save = MidGame();
            var v = View(save, ArmoryTab.Weapons, "kagetsu");
            Assert.AreEqual(ArmoryAction.Upgrade, v.Primary.Action);
            Assert.AreEqual(630, v.Primary.Coins);
            Assert.IsTrue(v.Primary.Enabled);
            save.coins = 629;
            Assert.IsFalse(View(save, ArmoryTab.Weapons, "kagetsu").Primary.Enabled);
            save.owned.weapons["kagetsu"] = 8;
            var m = View(save, ArmoryTab.Weapons, "kagetsu");
            Assert.AreEqual("Mastered", m.Primary.Label);
            Assert.AreEqual(ArmoryAction.None, m.Primary.Action);
            Assert.IsFalse(m.Primary.Enabled);
            Assert.IsTrue(m.Stats.All(s => string.IsNullOrEmpty(s.Preview)), "nothing left to preview at the cap");
        }

        [Test]
        public void Equip_is_offered_for_owned_gear_and_reads_Equipped_for_what_is_worn()
        {
            var save = MidGame();
            Assert.IsTrue(View(save, ArmoryTab.Weapons, "tsubame").Equip.Enabled);
            Assert.AreEqual("Equip", View(save, ArmoryTab.Weapons, "tsubame").Equip.Label);
            var worn = View(save, ArmoryTab.Weapons, "kagetsu");
            Assert.AreEqual("Equipped", worn.Equip.Label);
            Assert.IsFalse(worn.Equip.Enabled);
        }

        // ---- locked items ----

        [Test]
        public void AllStylesAreAvailableOnANewSave()
        {
            var view = View(GameRules.DefaultSave(false), ArmoryTab.Hairstyles);
            Assert.IsTrue(view.Tiles.All(t => t.Owned && !t.Locked && t.Coins == 0 && t.Gems == 0));
        }

        [Test]
        public void A_locked_item_that_the_save_owns_is_not_locked_any_more()
        {
            var save = MidGame();
            save.owned.armors["ikazuchi_do"] = 1;
            var v = View(save, ArmoryTab.Armor, "ikazuchi_do");
            Assert.IsFalse(v.Boxes.Any(b => b.Warn));
            Assert.AreEqual("Mastered", v.Primary.Label, "trophies stay at level 1");
            Assert.IsTrue(v.Equip.Enabled);
        }

        // ---- helmets and armour ----

        [Test]
        public void Armour_shows_defence_health_and_mobility_with_the_level_preview_and_its_perks()
        {
            var v = View(MidGame(), ArmoryTab.Armor, "ronin_yoroi");
            Assert.AreEqual("Common", v.TierLine);
            Assert.AreEqual("1 / 5", v.LevelText);
            CollectionAssert.AreEqual(new[] { "Defense", "Health", "Mobility" }, v.Stats.Select(s => s.Label).ToArray());
            CollectionAssert.AreEqual(new[] { "5%", "+15", "100" }, v.Stats.Select(s => s.Value).ToArray());
            CollectionAssert.AreEqual(new[] { "+1", "+2", "" }, v.Stats.Select(s => s.Preview ?? "").ToArray());
            var perks = v.Boxes.Single();
            Assert.AreEqual("PERKS", perks.Title);
            Assert.AreEqual("+10% dash", perks.Text);
            Assert.AreEqual(ArmoryAction.Upgrade, v.Primary.Action);
            Assert.AreEqual(260, v.Primary.Coins);
        }

        [Test]
        public void HairHasNoStatsOrPurchaseButton()
        {
            var v = View(MidGame(), ArmoryTab.Hairstyles, "undercut");
            Assert.IsEmpty(v.Stats);
            Assert.IsNull(v.Primary);
        }

        [Test]
        public void Perks_read_the_way_the_JS_Armory_words_them()
        {
            var save = GameRules.SetDevMode(GameRules.DefaultSave(false), true);
            Assert.AreEqual("20% stun resist · +4% damage", View(save, ArmoryTab.Armor, "ikazuchi_do").Boxes.Single().Text);
        }

        [Test]
        public void An_armour_without_perks_says_so_on_the_armor_tab_only()
        {
            var v = View(MidGame(), ArmoryTab.Armor, "tachibana_yoroi");
            Assert.AreEqual("None: the plain coat he left home in", v.Boxes.Single().Text);
            Assert.IsFalse(View(MidGame(), ArmoryTab.Hairstyles, "spike").Boxes.Any());
        }

        // ---- the Kage preview ----

        [Test]
        public void The_preview_loadout_is_the_equipped_gear_with_the_selection_swapped_in()
        {
            var save = MidGame();
            var w = ArmoryView.PreviewSave(save, ArmoryTab.Weapons, "tsubame");
            Assert.AreEqual("tsubame", w.equipped.weapon);
            Assert.AreEqual("spike", w.equipped.hairstyle);
            Assert.AreEqual("kagetsu", save.equipped.weapon, "the real save is not touched");
            var h = ArmoryView.PreviewSave(save, ArmoryTab.Hairstyles, "messy_layers");
            Assert.AreEqual("messy_layers", h.equipped.hairstyle);
            Assert.AreEqual("kagetsu", h.equipped.weapon);
            Assert.AreEqual("messy_layers", KageCharacter.Def(h).hairstyle);
            // the armour cards wear the Crimson Scarf and carry no weapon so only the armour is displayed
            var a = ArmoryView.PreviewSave(save, ArmoryTab.Armor, "ronin_yoroi");
            Assert.AreEqual("ronin_yoroi", KageCharacter.Def(a).armor);
            Assert.AreEqual(save.equipped.hairstyle, KageCharacter.Def(a).hairstyle);
            Assert.AreEqual("fists", a.equipped.weapon, "armour preview must be unarmed");
            Assert.AreEqual("fists", KageCharacter.Def(a).weaponId, "armour preview character must not carry a weapon");
        }

        [Test]
        public void Armor_preview_always_strips_any_equipped_weapon_so_only_armor_displays()
        {
            var save = MidGame();
            foreach (var weaponId in new[] { "mumei", "kagetsu", "onikiri", "mizuchi", "nichirin", "yamigama", "iwakudaki" })
            {
                save.equipped.weapon = weaponId;
                var a = ArmoryView.PreviewSave(save, ArmoryTab.Armor, "mugen_yoroi");
                Assert.AreEqual("fists", a.equipped.weapon, weaponId);
                Assert.AreEqual("fists", KageCharacter.Def(a).weaponId, weaponId);
                Assert.AreEqual(weaponId, save.equipped.weapon, "the real save's weapon must stay intact");
            }
        }

        [Test]
        public void An_unowned_weapon_previews_at_level_one_and_an_owned_one_at_its_level()
        {
            var save = MidGame();
            Assert.AreEqual(1, KageCharacter.Def(ArmoryView.PreviewSave(save, ArmoryTab.Weapons, "onikiri")).weaponLevel);
            Assert.AreEqual(3, KageCharacter.Def(ArmoryView.PreviewSave(save, ArmoryTab.Weapons, "kagetsu")).weaponLevel);
        }

        [Test]
        public void The_Weapons_tab_previews_live_Kage_with_the_weapon_illustration_while_keeping_equipped_gear()
        {
            // Owner order 2026-12-29: the Weapons tab shows the current sprite Kage holding the previewed weapon alongside the illustration.
            var save = MidGame();
            save.equipped.armor = "ronin_yoroi";
            save.equipped.hairstyle = "messy_layers";
            var v = View(save, ArmoryTab.Weapons, "tsubame");
            Assert.AreEqual(ArmoryPreview.LiveKage, v.Preview);
            Assert.AreEqual("big_w_tsubame", v.PreviewKey);
            var preview = ArmoryView.PreviewSave(save, ArmoryTab.Weapons, "tsubame");
            Assert.AreEqual("tsubame", preview.equipped.weapon);
            Assert.AreEqual("ronin_yoroi", preview.equipped.armor);
            Assert.AreEqual("messy_layers", preview.equipped.hairstyle);
        }
    }
}
