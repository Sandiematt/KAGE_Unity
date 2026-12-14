using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The settings screen, in the home screen's look: the home sky (the crimson gradient, the sun low on the right, the hills and the
    /// petals), the settings in a home panel on the left (Audio, Comfort, then Development at the foot), and on the right a Continue-style
    /// card that opens the controls guide, a small card about the menus and the save, and Restore defaults. Difficulty takes effect next fight. Turning dev mode off asks first (the flow's confirm
    /// overlay) because it replaces the save with a fresh one, so that switch alone is pressed, never changed by left and right.
    /// </summary>
    public sealed class SettingsScreen : FlowPanel
    {
        public SettingsScreen(GameFlow flow, RectTransform stage) : base(flow, stage, "Settings") { }

        protected override string DefaultFocus { get { return SettingsRows.FirstKey; } }

        const float PanelX = 40f, PanelY = 112f, PanelW = 920f, Pad = 44f, RowH = 64f, SideX = 996f, SideW = 564f;
        const float Top = 28f, HeadH = 32f, Gap = 22f, Foot = 18f, SideGap = 22f, GuideH = 214f;

        /// <summary>As tall as its three sections; the cards on the right end level with it.</summary>
        const float PanelH = Top + HeadH * 3 + Gap * 2 + RowH * (SettingsRows.AudioCount + SettingsRows.ComfortCount + 2) + Foot;

        protected override void Build()
        {
            var s = C.Save;
            HomeKit.Ambience(Root, Fresh, 1290f, 690f);

            // top bar, as on the Armory: the back diamond and the name with its kanji (no purse: nothing here is bought)
            UiParts.Back(Root, Nav, () => C.Back(), 40, 19);
            var title = Ui.Label(Root, "SETTINGS", UiFont.Title, 36, Ui.Bone, 118, 24, 400, 48, TextAnchor.MiddleLeft);
            Ui.Label(Root, "設定", UiFont.Mincho, 22, Ui.Gold, 118 + UiParts.Width(title) + 18, 24, 100, 48, TextAnchor.MiddleLeft);

            // the settings panel rises as one (JS .sg-panel: wRise .5 s)
            var layer = Ui.Node(Root, "PanelLayer", 0, 0, 1600, 900);
            Enter(layer, UiAnims.WRise(.5f));
            var panel = HomeKit.Panel(layer, PanelX, PanelY, PanelW, PanelH, false, true, "Settings", moon: false, petals: false);
            float w = PanelW - Pad * 2, y = Top;
            HomeKit.Section(panel, Pad, y, w, "Audio");
            y = SettingsRows.Audio(panel, Nav, C, Pad, y + HeadH, w, RowH, false) + Gap;
            HomeKit.Section(panel, Pad, y, w, "Comfort");
            y = SettingsRows.Comfort(panel, Nav, C, Pad, y + HeadH, w, RowH, false) + Gap;
            var modes = Rules.JsTables.Difficulties;
            var labels = System.Array.ConvertAll(modes, mode => char.ToUpperInvariant(mode.Id[0]) + mode.Id.Substring(1));
            HomeKit.Section(panel, Pad, y, w, "Game");
            HomeKit.SettingRow(panel, Nav, Pad, y + HeadH, w, RowH, "Difficulty", "Applies from the next fight.",
                "difficulty", labels, System.Array.FindIndex(modes, mode => mode.Id == Rules.GameRules.Difficulty(s.difficulty).Id),
                i => C.SetDifficulty(modes[i].Id), false, true);
            y += RowH;
            HomeKit.SettingRow(panel, Nav, Pad, y + HeadH, w, RowH, "Dev Mode", "On unlocks every stage and item and grants coins. Off starts a fresh save.",
                "devmode", new[] { "On", "Off" }, s.devMode ? 0 : 1, i => C.SetDevMode(i == 0), false, instant: false);

            GuideCard();
            float rest = (PanelH - GuideH - SideGap * 2) / 2f;
            HelpCard(PanelY + GuideH + SideGap, rest);
            DefaultsCard(PanelY + GuideH + SideGap + rest + SideGap, rest);
            UiParts.Keys(Root, 40, 820, new[] { "↑ / ↓", "Move" }, new[] { "← / →", "Change" }, new[] { "ENTER", "Select" }, new[] { "ESC", "Back" });
        }

        /// <summary>The controls guide as the home's Continue card: the moon, the hills, the petals, "Codex › Controls", the title and the play disc.</summary>
        void GuideCard()
        {
            const float h = GuideH;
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

        /// <summary>A small home tile: how the menus are driven and how progress is kept.</summary>
        void HelpCard(float y, float h)
        {
            var rt = HomeKit.Tile(Root, SideX, y, SideW, h, false, "Data");
            Enter(rt, UiAnims.WRise(.6f, .2f));
            HomeKit.Section(rt, 28, 24, SideW - 56, "Help & Data");
            Ui.Label(rt, "Keyboard, gamepad and mouse all work in the menus: arrows or d-pad to move, Enter or A to choose, Esc or B to go back.", UiFont.Body, 15, Ui.A(Ui.Bone, 0.86f), 28, 62, SideW - 56, 48, TextAnchor.UpperLeft, 0, true, 1.3f);
            Ui.Label(rt, "Progress and settings save by themselves after every change.", UiFont.Body, 15, Ui.Muted, 28, 122, SideW - 56, 24, TextAnchor.UpperLeft);
        }

        /// <summary>The way back to the settings of a fresh game.</summary>
        void DefaultsCard(float y, float h)
        {
            var rt = HomeKit.Tile(Root, SideX, y, SideW, h, false, "Defaults");
            Enter(rt, UiAnims.WRise(.6f, .26f));
            HomeKit.Section(rt, 28, 24, SideW - 56, "Defaults");
            Ui.Label(rt, "Puts Audio and Comfort back as they were. Your progress is not touched.", UiFont.Body, 15, Ui.A(Ui.Bone, 0.86f), 28, 62, SideW - 56, 24, TextAnchor.UpperLeft);
            HomeKit.Row(rt, Nav, "reset", 22, h - 24 - 52, HomeKit.CompactWidth(rt, "Restore defaults") + 40f, "定", "Restore defaults", () => C.ResetSettings(), compact: true);
        }
    }
}
