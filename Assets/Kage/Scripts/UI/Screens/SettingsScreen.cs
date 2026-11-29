using UnityEngine;
using UnityEngine.UI;
using Kage.Rules;

namespace Kage
{
    /// <summary>
    /// The settings screen, in the home screen's look: the home sky (the crimson gradient, the sun low on the right, the hills and the
    /// petals), the settings in a home panel on the left as name-and-toggle rows, and on the right a Continue-style card that opens the
    /// controls guide with a small card under it about the save. The challenge row (difficulty) is replaced by the dev-mode switch,
    /// because the Unity game is fixed to Normal. Turning dev mode off asks first (the flow's confirm overlay) because it replaces the
    /// save with a fresh one.
    /// </summary>
    public sealed class SettingsScreen : FlowPanel
    {
        public SettingsScreen(GameFlow flow, RectTransform stage) : base(flow, stage, "Settings") { }

        protected override string DefaultFocus { get { return "devmode:" + (C.Save.devMode ? 0 : 1); } }

        const float PanelX = 40f, PanelY = 112f, PanelW = 920f, Pad = 44f, RowH = 84f, SideX = 996f, SideW = 564f;

        protected override void Build()
        {
            var s = C.Save;
            HomeKit.Ambience(Root, Fresh, 1290f, 690f);

            // top bar, as on the Armory: the back diamond, the name with its kanji, the purse
            UiParts.Back(Root, Nav, () => C.Back(), 40, 19);
            var title = Ui.Label(Root, "SETTINGS", UiFont.Title, 36, Ui.Bone, 118, 24, 400, 48, TextAnchor.MiddleLeft);
            Ui.Label(Root, "設定", UiFont.Mincho, 22, Ui.Gold, 118 + UiParts.Width(title) + 18, 24, 100, 48, TextAnchor.MiddleLeft);
            UiParts.Pills(Root, s, 1560f);

            // the settings panel rises as one (JS .sg-panel: wRise .5 s); it is as tall as its two sections
            const int rows = 5;
            float ph = 30 + 26 + RowH + 26 + 26 + (rows - 1) * RowH + 22;
            var layer = Ui.Node(Root, "PanelLayer", 0, 0, 1600, 900);
            Enter(layer, UiAnims.WRise(.5f));
            var panel = HomeKit.Panel(layer, PanelX, PanelY, PanelW, ph, false, true, "Settings", moon: false);
            float w = PanelW - Pad * 2, y = 30;
            HomeKit.Section(panel, Pad, y, w, "Development");
            y += 26;
            HomeKit.SettingRow(panel, Nav, Pad, y, w, RowH, "Dev Mode", "On unlocks every stage and item and grants coins. Off starts the real economy afresh.",
                "devmode", new[] { "On", "Off" }, s.devMode ? 0 : 1, i => C.SetDevMode(i == 0), false);
            y += RowH + 26;
            HomeKit.Section(panel, Pad, y, w, "Feel & Sound");
            y += 26;
            HomeKit.SettingRow(panel, Nav, Pad, y, w, RowH, "Screen Shake", "Camera shake on heavy impacts", "shake", new[] { "Full", "Half", "Off" },
                IndexOf(new[] { "full", "half", "off" }, s.settings.shake), i => C.UpdateSettings(x => x.shake = new[] { "full", "half", "off" }[i]), true);
            y += RowH;
            HomeKit.SettingRow(panel, Nav, Pad, y, w, RowH, "Reduced Flashing", "Replaces inverted impact frames with a soft dim", "flash", new[] { "Off", "On" },
                s.settings.reduceFlash ? 1 : 0, i => C.UpdateSettings(x => x.reduceFlash = i == 1), true);
            y += RowH;
            HomeKit.SettingRow(panel, Nav, Pad, y, w, RowH, "Sound Effects", "", "sound", new[] { "On", "Off" },
                s.settings.sound ? 0 : 1, i => C.UpdateSettings(x => x.sound = i == 0), true);
            y += RowH;
            HomeKit.SettingRow(panel, Nav, Pad, y, w, RowH, "Music", "", "music", new[] { "On", "Off" },
                s.settings.music ? 0 : 1, i => C.UpdateSettings(x => x.music = i == 0), false);

            GuideCard();
            SaveCard();
            UiParts.Keys(Root, 40, 820, new[] { "ENTER", "Select" }, new[] { "ESC", "Back" }, new[] { "← / →", "Change" });
        }

        /// <summary>The controls guide as the home's Continue card: the moon, the hills, the petals, "Codex › Controls", the title and the play disc.</summary>
        void GuideCard()
        {
            const float h = 214f;
            var rt = HomeKit.Panel(Root, SideX, PanelY, SideW, h, false, true, "Guide");
            Enter(rt, UiAnims.WRise(.6f, .12f));
            HomeKit.Header(rt, 36, 26, "Codex", "Controls", "Controls Guide", 36, SideW - 140);
            Ui.Label(rt, "Every key and button: in a fight, in the menus and in the story.", UiFont.Body, 15, Ui.A(Ui.Bone, 0.86f), 36, 130, SideW - 150, 44, TextAnchor.UpperLeft, 0, true, 1.3f);
            // the play disc of the Continue card: a gold ring, the dark well and the arrow
            Ui.Disc(rt, SideW - 52, h - 52, 29, Ui.Gold);
            Ui.Disc(rt, SideW - 52, h - 52, 26.5f, Ui.Mix(Ui.Panel, Color.black, 0.92f));
            Ui.Shape(rt, 0, 0, SideW, h, new[] { new Vector2(SideW - 58, h - 64), new Vector2(SideW - 40, h - 52), new Vector2(SideW - 58, h - 40) }, Ui.Gold);
            var ring = Ui.Frame2(rt, SideW, h);
            var lift = UiFocusTween.On(rt, .2f, v =>
            {
                UiOffsets.Of(rt).SetFocus(new Vector2(0f, 3f * v));
                ring.color = Ui.A(Ui.Gold, 0.95f * v);
            });
            UiParts.Make(rt, Nav, "guide", () => flow.OpenControls(), f => lift.Set(f));
        }

        /// <summary>A small home tile under the guide card: how the menus are driven and where progress is kept.</summary>
        void SaveCard()
        {
            const float h = 150f;
            var rt = HomeKit.Tile(Root, SideX, PanelY + 214 + 22, SideW, h, false, "Data");
            Enter(rt, UiAnims.WRise(.6f, .2f));
            HomeKit.Section(rt, 28, 22, SideW - 56, "Help & Data");
            Ui.Label(rt, "Keyboard, gamepad and mouse all work in the menus: arrows or d-pad to move, Enter or A to choose, Esc or B to go back.", UiFont.Body, 14, Ui.A(Ui.Bone, 0.82f), 28, 56, SideW - 56, 44, TextAnchor.UpperLeft, 0, true, 1.35f);
            Ui.Label(rt, "Progress saves automatically to " + SaveStore.FileName + ".", UiFont.Body, 14, Ui.Muted, 28, 110, SideW - 56, 22, TextAnchor.UpperLeft);
        }

        static int IndexOf(string[] values, string v)
        {
            int i = System.Array.IndexOf(values, v);
            return i < 0 ? 0 : i;
        }
    }
}
