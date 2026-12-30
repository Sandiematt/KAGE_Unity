using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Kage.Rules;

namespace Kage.Tests
{
    /// <summary>
    /// The Armory in play (SAN-90): reached from the title and the loadout and the results, driven by the same menu commands the
    /// keyboard and gamepad produce, with a live Kage wearing what is selected, and every purchase saved to the file. (The name sorts
    /// after the character screenshots on purpose: it runs fights.)
    /// </summary>
    public class GearArmoryFlowTests : InputTestFixture
    {
        string dir;
        GameFlow flow;

        public override void Setup()
        {
            base.Setup();
            dir = Path.Combine(Path.GetTempPath(), "kage_armory_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
        }

        public override void TearDown()
        {
            if (flow != null) Object.DestroyImmediate(flow.gameObject);
            foreach (var cam in Object.FindObjectsByType<Camera>()) Object.DestroyImmediate(cam.gameObject);
            Time.timeScale = 1f;
            GameFeel.paused = false;
            try { Directory.Delete(dir, true); } catch { }
            base.TearDown();
        }

        GameFlow StartFlow(bool dev, System.Action<SaveData> tweak = null)
        {
            var save = dev ? GameRules.SetDevMode(GameRules.DefaultSave(false), true) : GameRules.DefaultSave(false);
            // Menu navigation starts on Kagetsu with Tsubame immediately to its right.
            save.owned.weapons["kagetsu"] = 1;
            save.equipped.weapon = "kagetsu";
            if (tweak != null) tweak(save);
            new SaveStore(dir).Save(save);
            flow = GameFlow.Create(dir);
            return flow;
        }

        string Focus { get { return flow.Active.Nav.Focus != null ? flow.Active.Nav.Focus.key : null; } }

        ArmoryController Armory { get { return flow.Controller.Armory; } }

        IEnumerator Until(System.Func<bool> cond, float seconds, string what)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!cond())
            {
                StoryScenes.Skip(flow);
                if (Time.realtimeSinceStartup > end) Assert.Fail("timed out waiting for " + what);
                yield return null;
            }
        }

        Fighter Preview { get { return flow.ArmoryWorld.Fighters.Count > 0 ? flow.ArmoryWorld.Fighters[0] : null; } }

        // ---- the way in and out ----

        [UnityTest]
        public IEnumerator The_title_menu_opens_the_Armory_with_the_blade_on_show_and_Back_returns()
        {
            StartFlow(false);
            yield return null;
            flow.Active.Nav.SetFocus("campaign");
            flow.Send(MenuCommand.Down);
            Assert.AreEqual("armory", Focus, "the Armory row is a real menu row now");
            flow.Send(MenuCommand.Submit);
            Assert.AreEqual(FlowScreen.Armory, flow.Controller.Screen);
            Assert.IsTrue(flow.Panel(FlowScreen.Armory).Visible);
            Assert.IsFalse(flow.Panel(FlowScreen.Title).Visible);
            Assert.IsNotNull(flow.ArmoryWorld);
            // Owner order 2026-12-29: the Weapons tab shows the live sprite Kage holding the selected weapon alongside the new illustration
            yield return Until(() => flow.ArmoryWorld.Fighters.Count == 1, 10f, "the weapon preview Kage");
            Assert.AreEqual(ArmoryPreview.LiveKage, Armory.View.Preview);
            Assert.AreEqual("kagetsu", Preview.Character.weaponId);
            Assert.IsNotNull(Preview.Sprites, "shown on the weapon's current sprite set");
            Assert.AreEqual("big_w_kagetsu", Armory.View.PreviewKey);
            Assert.AreEqual("tile:kagetsu", Focus, "the worn weapon has the focus");

            flow.Send(MenuCommand.Back);
            Assert.AreEqual(FlowScreen.Title, flow.Controller.Screen);
            Assert.IsNull(flow.ArmoryWorld, "the Armory's world is put away");
        }

        [UnityTest]
        public IEnumerator The_title_s_Armory_tile_opens_it_too()
        {
            StartFlow(false);
            yield return null;
            flow.Active.Nav.SetFocus("armory-tile");
            flow.Send(MenuCommand.Submit);
            Assert.AreEqual(FlowScreen.Armory, flow.Controller.Screen);
        }

        // ---- browsing ----

        [UnityTest]
        public IEnumerator Moving_across_the_tiles_only_highlights_and_confirm_selects_the_item_and_shows_its_blade()
        {
            StartFlow(false, s => { s.owned.weapons["tsubame"] = 1; });
            yield return null;
            flow.Controller.OpenArmory();
            yield return null;
            Assert.AreEqual("tile:kagetsu", Focus);
            flow.Send(MenuCommand.Right);
            Assert.AreEqual("tile:tsubame", Focus);
            // SAN-108: focus (arrows, stick, hover) only highlights; the selection changes on click or confirm
            Assert.AreEqual("kagetsu", Armory.SelectedId, "moving the focus selects nothing");
            Assert.AreEqual("big_w_kagetsu", Armory.View.PreviewKey, "the preview still shows the selected blade");
            flow.Send(MenuCommand.Submit);
            Assert.AreEqual("tsubame", Armory.SelectedId, "confirm selects the focused tile");
            Assert.AreEqual("big_w_tsubame", Armory.View.PreviewKey, "the preview shows the selected blade");
            Assert.IsNotNull(Ui.Tex(Armory.View.PreviewKey));
            yield return Until(() => flow.ArmoryWorld.Fighters.Count == 1 && Preview.Character.weaponId == "tsubame", 10f, "Kage holding Tsubame");
            Assert.IsNotNull(Preview.Sprites, "switched to Tsubame's sprite set");
            Assert.AreEqual("kagetsu", flow.Controller.Save.equipped.weapon, "only equipping changes the save");
        }

        [UnityTest]
        public IEnumerator Every_weapon_has_its_illustration_on_the_preview()
        {
            StartFlow(true);
            yield return null;
            flow.Controller.OpenArmory();
            yield return null;
            foreach (var id in new[] { "kagetsu", "tsubame", "shizuka", "onikiri", "mizuchi", "nichirin", "yamigama" })
            {
                Armory.Select(id);
                Assert.AreEqual("big_w_" + id, Armory.View.PreviewKey, id);
                Assert.IsNotNull(Ui.Tex(Armory.View.PreviewKey), id);
                yield return null;
            }
        }

        [Category("Hairstyles"), UnityTest]
        public IEnumerator HeadwearCardsControlOneLivePreviewAndItsWind()
        {
            StartFlow(false);
            yield return null;
            flow.Controller.OpenArmory();
            flow.Send(MenuCommand.Next);
            yield return Until(() => flow.ArmoryWorld.Fighters.Count == 1, 10f, "the hairstyle preview");       // his sheets are read in the background
            Assert.AreEqual(5, Armory.View.Tiles.Length);
            Assert.AreEqual("tile:spike", Focus);
            flow.Send(MenuCommand.Right);
            Assert.AreEqual("spike", flow.Controller.Save.equipped.hairstyle);
            flow.Send(MenuCommand.Submit);
            Assert.AreEqual("messy_layers", new SaveStore(dir).Load().equipped.hairstyle);

            var live = Preview;
            flow.Active.Nav.SetFocus("wind:2");
            flow.Send(MenuCommand.Submit);
            Assert.AreSame(live, Preview);
            Assert.Greater(Preview.rig.wind.gust, 3f);
            flow.Active.Nav.SetFocus("wind:0");
            flow.Send(MenuCommand.Submit);
            Assert.IsTrue(Preview.rig.wind.IsCalm);
            Armory.SelectTab(ArmoryTab.Helmets);
            Assert.AreEqual("messy_layers", new SaveStore(dir).Load().equipped.hairstyle);
            Assert.AreEqual("rain_bell", Preview.Character.hairstyle);
            Assert.IsFalse(Armory.View.Equipped);
            foreach (var tile in Armory.View.Tiles)
            {
                flow.Active.Nav.SetFocus("tile:" + tile.Id);
                flow.Send(MenuCommand.Submit);
                Assert.AreEqual(tile.Id, Preview.Character.hairstyle);
                Assert.AreEqual(tile.Id, Preview.Sprites?.HeadPiece?.Id, "on his sprites, as he fights in it");
            }
            // helmets have a price since 2026-12-29: one he does not own is only tried on, and goes on as he buys it
            Assert.AreEqual("messy_layers", new SaveStore(dir).Load().equipped.hairstyle);
            flow.Active.Nav.SetFocus("primary");
            flow.Send(MenuCommand.Submit);
            Assert.IsFalse(GameRules.Owns(flow.Controller.Save, GearKind.Hairstyles, "ash_dragon"), "not with the coins he starts with");
            flow.Controller.Save.coins = Hairstyles.Price("ash_dragon");
            Armory.Select("ash_dragon");
            flow.Active.Nav.SetFocus("primary");
            flow.Send(MenuCommand.Submit);
            Assert.AreEqual(0, new SaveStore(dir).Load().coins);
            Assert.AreEqual("ash_dragon", new SaveStore(dir).Load().equipped.hairstyle);
            flow.Send(MenuCommand.Back);
            flow.Controller.OpenCampaign();
            Assert.IsTrue(flow.Controller.BeginLoadout());
            Assert.IsTrue(flow.Controller.StartStage());
            yield return Until(() => flow.World.phase != StageWorld.Phase.Intro, 8f, "the title card to finish");
            if (flow.World.Story.SceneRunning) flow.World.Story.Skip();
            yield return Until(() => flow.World.phase == StageWorld.Phase.Fight, 6f, "the helmet in combat");
            Assert.AreEqual("ash_dragon", flow.World.Player.Sprites?.HeadPiece?.Id);
        }

        [UnityTest]
        public IEnumerator The_Armor_tab_stands_one_Kage_in_each_armour_of_the_row()
        {
            StartFlow(true);
            yield return null;
            flow.Controller.OpenArmory();
            yield return null;
            flow.Send(MenuCommand.Next);
            flow.Send(MenuCommand.Next);
            Assert.AreEqual(ArmoryTab.Armor, Armory.Tab);
            var ids = Armory.View.Tiles.Select(t => t.Id).ToArray();
            Assert.AreEqual(10, ids.Length);
            yield return Until(() => flow.ArmoryWorld.Fighters.Count == ids.Length, 10f, "the full armour row");
            for (int i = 0; i < ids.Length; i++)
            {
                Assert.AreEqual(ids[i], flow.ArmoryWorld.Fighters[i].Character.armor, "card " + i);
                Assert.AreEqual("spike", flow.ArmoryWorld.Fighters[i].Character.hairstyle);
                Assert.AreEqual("fists", flow.ArmoryWorld.Fighters[i].Character.weaponId, "armor card " + i + " must not equip a weapon");
                Assert.IsFalse(flow.ArmoryWorld.Fighters[i].rig.SwordVisible, "armor card " + i + " must hide any weapon mesh");
                Assert.AreEqual(i < 6, flow.ArmoryWorld.IsShown(i), "the first page holds six cards: card " + i);
            }
            // picking another card keeps the same fighters
            int builds = flow.ArmoryWorld.Builds;
            Armory.Select("ronin_yoroi");
            yield return null;
            Assert.AreEqual(builds, flow.ArmoryWorld.Builds);
            // five-tier rarity progression: Trophy rewards precede the two Legendary armours, which carry ArmorAura
            Assert.AreEqual("ikazuchi_do", flow.ArmoryWorld.Fighters[6].Character.armor);
            Assert.AreEqual("shiden_yoroi", flow.ArmoryWorld.Fighters[7].Character.armor);
            CollectionAssert.AreEqual(new[] { "yurei_yoroi", "mugen_yoroi" }, ids.Skip(ids.Length - 2));

            Armory.Select("mugen_yoroi");
            for (int tick = 0; tick < 6; tick++) yield return new WaitForFixedUpdate();
            yield return null;
            Assert.IsFalse(flow.ArmoryWorld.IsShown(0), "the row has turned its page");
            for (int index = ids.Length - 2; index < ids.Length; index++)
            {
                Assert.IsTrue(flow.ArmoryWorld.IsShown(index), ids[index]);
                Assert.IsNotNull(flow.ArmoryWorld.Fighters[index].GetComponent<ArmorAura>());
                var card = flow.Active.Nav.Items.Single(item => item.key == "tile:" + ids[index]).Rt;
                var feet = Camera.main.WorldToScreenPoint(flow.ArmoryWorld.Fighters[index].Pos);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(card, feet, null, out var local);
                Assert.That(local.x, Is.EqualTo(card.rect.center.x).Within(card.rect.width * 0.10f),
                    $"{ids[index]} drifted from the center of its card after scrolling");
            }
        }

        // ---- buying, upgrading, equipping ----

        [UnityTest]
        public IEnumerator Buy_spends_the_coins_and_the_save_file_has_the_new_weapon()
        {
            StartFlow(false, s => s.coins = 1500);
            yield return null;
            flow.Controller.OpenArmory();
            yield return null;
            Armory.Select("onikiri");
            flow.Active.Nav.SetFocus("primary");
            Assert.AreEqual("primary", Focus);
            flow.Send(MenuCommand.Submit);
            Assert.AreEqual(100, flow.Controller.Save.coins);
            Assert.AreEqual(1, flow.Controller.Save.owned.weapons["onikiri"]);
            var onDisk = new SaveStore(dir).Load();
            Assert.AreEqual(100, onDisk.coins);
            Assert.IsTrue(onDisk.owned.weapons.ContainsKey("onikiri"));
            Assert.AreEqual("Upgrade", Armory.View.Primary.Label);
        }

        [UnityTest]
        public IEnumerator A_button_that_cannot_be_afforded_cannot_be_pressed()
        {
            StartFlow(false);   // 250 coins
            yield return null;
            flow.Controller.OpenArmory();
            yield return null;
            Armory.Select("onikiri");
            var primary = flow.Active.Nav.Items.First(i => i.key == "primary");
            Assert.IsFalse(primary.interactable);
            flow.Active.Nav.FocusOn(primary);
            flow.Send(MenuCommand.Submit);
            Assert.AreEqual(250, flow.Controller.Save.coins);
        }

        [Category("Hairstyles"), UnityTest]
        public IEnumerator SelectedHairReachesTheStageFighter()
        {
            StartFlow(false);
            yield return null;
            flow.Controller.OpenArmory();
            flow.Send(MenuCommand.Next);
            Armory.Select("long_flowing");
            flow.Send(MenuCommand.Back);
            flow.Controller.OpenCampaign();
            flow.Controller.BeginLoadout();
            yield return null;
            Assert.AreEqual("long_flowing", flow.World.Player.Character.hairstyle);
            Assert.AreEqual("long_flowing", flow.World.Player.Sprites?.HeadPiece?.Id);
        }

        // ---- the other ways in ----

        [UnityTest]
        public IEnumerator Change_gear_on_the_loadout_opens_the_Armory_and_the_fight_is_built_from_the_new_gear()
        {
            StartFlow(false, s => { s.coins = 2000; });
            yield return null;
            flow.Controller.OpenCampaign();
            flow.Controller.BeginLoadout();
            yield return null;
            Assert.AreEqual("kagetsu", flow.World.Player.Character.weaponId);
            flow.Active.Nav.SetFocus("gear");
            flow.Send(MenuCommand.Submit);
            Assert.AreEqual(FlowScreen.Armory, flow.Controller.Screen);
            Assert.IsNull(flow.World, "the tableau is put away while the Armory is open");
            Armory.Select("tsubame");
            Assert.IsTrue(Armory.Buy());
            Assert.IsTrue(Armory.Equip());
            flow.Send(MenuCommand.Back);
            Assert.AreEqual(FlowScreen.Loadout, flow.Controller.Screen);
            Assert.IsNotNull(flow.World);
            Assert.AreEqual("tsubame", flow.World.Player.Character.weaponId, "the tableau is built again from the new loadout");
            flow.Controller.StartStage();
            yield return Until(() => flow.World.phase == StageWorld.Phase.Fight, 6f, "the fight to begin");
            Assert.AreEqual("tsubame", flow.World.Player.Character.weaponId);
        }

        [UnityTest]
        public IEnumerator Upgrade_on_the_defeat_results_opens_the_Armory_and_Back_returns_to_the_results()
        {
            StartFlow(false);
            yield return null;
            flow.Controller.OpenCampaign();
            flow.Controller.BeginLoadout();
            flow.Controller.StartStage();
            yield return Until(() => flow.World.phase == StageWorld.Phase.Fight, 6f, "the fight to begin");
            flow.World.ForceKnockOut(foeLoses: false);
            yield return Until(() => flow.Controller.Screen == FlowScreen.Results, 8f, "the results");
            flow.Send(MenuCommand.Right);
            Assert.AreEqual("armory", Focus);
            flow.Send(MenuCommand.Submit);
            Assert.AreEqual(FlowScreen.Armory, flow.Controller.Screen);
            flow.Send(MenuCommand.Back);
            Assert.AreEqual(FlowScreen.Results, flow.Controller.Screen);
            Assert.IsTrue(flow.Panel(FlowScreen.Results).Visible);
            Assert.IsNotNull(flow.World, "the results have fighters behind them again");
        }

        // ---- the gamepad ----

        [UnityTest]
        public IEnumerator The_gamepad_turns_tabs_moves_and_goes_back()
        {
            var pad = InputSystem.AddDevice<Gamepad>();
            StartFlow(false, s => s.owned.weapons["tsubame"] = 1);
            yield return null;
            flow.Controller.OpenArmory();
            yield return null;

            Press(pad.rightShoulder);
            yield return null;
            Release(pad.rightShoulder);
            yield return null;
            Assert.AreEqual(ArmoryTab.Hairstyles, Armory.Tab, "the right shoulder button turns to the next tab");

            Press(pad.leftShoulder);
            yield return null;
            Release(pad.leftShoulder);
            yield return null;
            Assert.AreEqual(ArmoryTab.Weapons, Armory.Tab);

            Press(pad.dpad.right);
            yield return null;
            Release(pad.dpad.right);
            yield return null;
            Assert.AreEqual("tile:tsubame", Focus, "the d-pad moves the focus across the tiles");
            Assert.AreEqual("kagetsu", Armory.SelectedId, "without selecting");
            Press(pad.buttonSouth);
            yield return null;
            Release(pad.buttonSouth);
            yield return null;
            Assert.AreEqual("tsubame", Armory.SelectedId, "A selects the focused tile");

            Press(pad.buttonEast);
            yield return null;
            Release(pad.buttonEast);
            yield return null;
            Assert.AreEqual(FlowScreen.Title, flow.Controller.Screen, "East goes back");
        }
    }
}
