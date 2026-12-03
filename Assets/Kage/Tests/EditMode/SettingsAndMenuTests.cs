using Kage.Rules;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Kage.Tests
{
    /// <summary>
    /// The settings do what they say (shake, flashing, the three volumes, the defaults), and the menu parts that had gone wrong: the letter
    /// spacing of words, presses on cards hidden by a mask, and where the focus lands on a choice.
    /// </summary>
    public class SettingsAndMenuTests
    {
        GameObject root;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Root", typeof(RectTransform));
            var rt = (RectTransform)root.transform;
            rt.sizeDelta = new Vector2(1600, 900);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
            GameFeel.reduceFlash = false;
            GameFeel.shakeScale = 1f;
            GameFeel.flashAmount = 0f;
            GameFeel.bloomPulse = GameFeel.vignettePulse = 0f;
            UiClock.Reset();
        }

        // ---- settings ----

        [Test]
        public void Screen_shake_scales_the_camera()
        {
            Assert.AreEqual(1f, GameFlow.ShakeScale("full"));
            Assert.AreEqual(0.5f, GameFlow.ShakeScale("half"));
            Assert.AreEqual(0f, GameFlow.ShakeScale("off"));
            Assert.AreEqual(1f, GameFlow.ShakeScale("something a later version wrote"));
        }

        [Test]
        public void Reduced_flashing_turns_a_bright_flash_into_a_soft_dim()
        {
            GameFeel.Flash(new Color(1f, 1f, 1f, 0.65f), 0.1f);
            Assert.AreEqual(0.65f, GameFeel.flashAmount, 1e-4f, "off: the flash is as it was");

            GameFeel.reduceFlash = true;
            GameFeel.Flash(new Color(1f, 1f, 1f, 0.65f), 0.1f);
            Assert.Less(GameFeel.flashColor.maxColorComponent, 0.1f, "dark, not white");
            Assert.LessOrEqual(GameFeel.flashAmount, 0.25f);

            GameFeel.Flash(new Color(1f, 0.5f, 0.5f, 0.1f), 0.1f);
            Assert.AreEqual(0.1f, GameFeel.flashAmount, 1e-4f, "never stronger than the flash it stands for");

            GameFeel.ImpactFrame(Color.white, 0.05f);
            Assert.IsFalse(GameFeel.ImpactVisible, "no inverted impact frame");
        }

        [Test]
        public void A_volume_of_zero_switches_it_off_and_keeps_the_last_volume()
        {
            var s = new SaveSettings();
            Assert.AreEqual(100, s.SoundLevel());
            s.SetSoundLevel(40);
            s.SetSoundLevel(0);
            Assert.IsFalse(s.sound);
            Assert.AreEqual(0, s.SoundLevel());
            s.sound = true;
            Assert.AreEqual(40, s.SoundLevel(), "switched on again at the volume it had");
            Assert.AreEqual(100, s.MusicLevel(), "the others are their own");
            Assert.AreEqual(100, s.VoiceLevel());
        }

        [Test]
        public void Volumes_are_saved_and_an_older_save_gets_full_volumes()
        {
            var save = GameRules.DefaultSave(false);
            save.settings.SetMusicLevel(30);
            save.settings.SetVoiceLevel(0);
            var back = Read(SaveSerializer.Serialize(save));
            Assert.AreEqual(30, back.settings.MusicLevel());
            Assert.AreEqual(0, back.settings.VoiceLevel());

            var old = Read("{\"v\":2,\"settings\":{\"shake\":\"half\",\"sound\":true,\"music\":false}}");
            Assert.AreEqual("half", old.settings.shake);
            Assert.AreEqual(100, old.settings.SoundLevel());
            Assert.AreEqual(0, old.settings.MusicLevel());
            Assert.AreEqual(100, old.settings.VoiceLevel());
        }

        [Test]
        public void Loudness_runs_from_silence_to_full()
        {
            Assert.AreEqual(0f, GameFlow.Loudness(0));
            Assert.AreEqual(1f, GameFlow.Loudness(100));
            Assert.Less(GameFlow.Loudness(50), 0.5f);
            Assert.Greater(GameFlow.Loudness(50), GameFlow.Loudness(40));
        }

        [Test]
        public void Restore_defaults_touches_the_settings_and_not_the_progress()
        {
            SaveData written = null;
            var save = GameRules.DefaultSave(false);
            save.coins = 777;
            save.settings.shake = "off";
            save.settings.reduceFlash = true;
            save.settings.SetSoundLevel(0);
            var c = new FlowController(save, s => written = s);
            string toast = null;
            c.Toasted += (e, t, red) => toast = t;
            c.OpenSettings();
            c.ResetSettings();
            Assert.AreEqual("full", c.Save.settings.shake);
            Assert.IsFalse(c.Save.settings.reduceFlash);
            Assert.AreEqual(100, c.Save.settings.SoundLevel());
            Assert.AreEqual(777, c.Save.coins);
            Assert.AreSame(c.Save, written, "saved at once");
            Assert.IsNotNull(toast);
        }

        [Test]
        public void Turning_dev_mode_off_keeps_the_players_settings()
        {
            var save = GameRules.SetDevMode(GameRules.DefaultSave(false), true);
            save.settings.shake = "off";
            save.settings.SetMusicLevel(20);
            var c = new FlowController(save, _ => { });
            c.OpenSettings();
            c.SetDevMode(false);
            c.ConfirmDevOff();
            Assert.IsFalse(c.Save.devMode);
            Assert.AreEqual(250, c.Save.coins, "a fresh save");
            Assert.AreEqual("off", c.Save.settings.shake);
            Assert.AreEqual(20, c.Save.settings.MusicLevel());
        }

        static SaveData Read(string json)
        {
            Assert.IsTrue(SaveSerializer.TryDeserialize(json, out var s, out var error), error);
            return s;
        }

        // ---- the rows ----

        RectTransform Rt { get { return (RectTransform)root.transform; } }

        [Test]
        public void Left_and_right_step_a_volume_and_enter_mutes_it()
        {
            UiClock.Skip = true;
            var nav = new NavGroup(Rt);
            int set = -1, muted = 0;
            HomeKit.SliderRow(Rt, nav, 100, 100, 800, 74, "Music", "", "music", 50, v => set = v, () => muted++, false, false);
            nav.SetFocus("music");
            nav.Handle(MenuCommand.Right);
            Assert.AreEqual(60, set);
            nav.Handle(MenuCommand.Left);
            Assert.AreEqual(40, set, "from the value the row shows, until the screen is built again");
            nav.Handle(MenuCommand.Submit);
            Assert.AreEqual(1, muted);
            nav.Focus.onDrag(0f);
            Assert.AreEqual(0, set);
            nav.Focus.onDrag(1f);
            Assert.AreEqual(100, set);
        }

        [Test]
        public void Left_and_right_change_a_choice_at_once_but_the_dev_switch_waits_for_enter()
        {
            UiClock.Skip = true;
            var nav = new NavGroup(Rt);
            int picked = -1, dev = -1;
            HomeKit.SettingRow(Rt, nav, 100, 100, 800, 74, "Shake", "", "shake", new[] { "Full", "Half", "Off" }, 0, i => picked = i, false);
            HomeKit.SettingRow(Rt, nav, 100, 200, 800, 74, "Dev", "", "devmode", new[] { "On", "Off" }, 0, i => dev = i, false, instant: false);
            nav.SetFocus("shake:0");
            nav.Handle(MenuCommand.Right);
            Assert.AreEqual(1, picked);
            Assert.AreEqual("shake:1", nav.Focus.key);

            nav.SetFocus("devmode:0");
            nav.Handle(MenuCommand.Right);
            Assert.AreEqual("devmode:1", nav.Focus.key);
            Assert.AreEqual(-1, dev, "not yet");
            nav.Handle(MenuCommand.Submit);
            Assert.AreEqual(1, dev);
        }

        [Test]
        public void Focus_moved_to_a_choice_lands_on_its_chosen_option()
        {
            UiClock.Skip = true;
            var nav = new NavGroup(Rt);
            HomeKit.SettingRow(Rt, nav, 100, 100, 800, 74, "A", "", "a", new[] { "Full", "Half", "Off" }, 0, i => { }, false);
            HomeKit.SettingRow(Rt, nav, 100, 200, 800, 74, "B", "", "b", new[] { "On", "Off" }, 0, i => { }, false);
            nav.SetFocus("a:2");
            nav.Handle(MenuCommand.Down);
            Assert.AreEqual("b:0", nav.Focus.key, "the Off under it is nearer, On is what is chosen");
        }

        // ---- the mouse and masks ----

        [Test]
        public void A_card_scrolled_out_of_its_row_takes_no_press()
        {
            var nav = new NavGroup(Rt);
            var view = Ui.Node(Rt, "View", 0, 0, 200, 80);
            view.gameObject.AddComponent<RectMask2D>();
            UiParts.Make(Ui.Node(view, "In", 10, 0, 100, 80), nav, "in", null);
            UiParts.Make(Ui.Node(view, "Out", 190, 0, 100, 80), nav, "out", null);
            Assert.AreEqual("in", nav.ItemAt(World(view, 50, 40), null).key);
            Assert.AreEqual("out", nav.ItemAt(World(view, 195, 40), null).key, "the part that shows");
            Assert.IsNull(nav.ItemAt(World(view, 250, 40), null), "the part the mask hides");
        }

        static Vector2 World(RectTransform node, float x, float y)
        {
            return node.TransformPoint(new Vector3(x, -y, 0f));
        }

        // ---- letter spacing ----

        [Test]
        public void Letter_spacing_counts_the_spaces_between_words()
        {
            const float px = 6f;
            var plain = Glyphs("WIN RATE", 0f);
            var spaced = Glyphs("WIN RATE", px);
            Assert.AreEqual(plain.Length, spaced.Length);
            Assert.AreEqual(7, plain.Length, "a space draws nothing");
            Assert.AreEqual(2 * px, spaced[2] - plain[2], 0.05f, "N, the third letter");
            Assert.AreEqual(4 * px, spaced[3] - plain[3], 0.05f, "R, after the space: the fifth character");
        }

        float[] Glyphs(string text, float tracking)
        {
            var t = Ui.Label(root.transform, text, UiFont.Title, 20, Color.white, 0, 0, 600, 40, TextAnchor.MiddleLeft, tracking);
            var gen = new TextGenerator();
            gen.Populate(text, t.GetGenerationSettings(new Vector2(600, 40)));
            using var vh = new VertexHelper();
            var quad = new UIVertex[4];
            for (int i = 0; i + 3 < gen.vertexCount; i += 4)
            {
                if ((gen.verts[i].position - gen.verts[i + 2].position).sqrMagnitude < 1e-4f) continue;      // the generator's empty end quad
                for (int k = 0; k < 4; k++) quad[k] = gen.verts[i + k];
                vh.AddUIVertexQuad(quad);
            }
            var tr = t.GetComponent<Tracking>();
            if (tr != null) tr.ModifyMesh(vh);
            var x = new float[vh.currentVertCount / 4];
            var v = new UIVertex();
            for (int i = 0; i < x.Length; i++) { vh.PopulateUIVertex(ref v, i * 4); x[i] = v.position.x; }
            return x;
        }
    }
}
