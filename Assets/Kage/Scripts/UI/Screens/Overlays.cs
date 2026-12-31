using System.Collections.Generic;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine;
using Kage.Rules;

namespace Kage
{
    /// <summary>The overlay card: a home panel (<see cref="HomeKit.Panel"/>) over the dimmed screen.</summary>
    static class OverlayKit
    {
        /// <summary>The card of an overlay; when the overlay is opening (<paramref name="enter"/>) it pops in like the JS <c>cardIn2</c> (.45 s, up and in with the pop curve).</summary>
        public static RectTransform Card(Transform root, float x, float y, float w, float h, bool enter = false, bool art = true)
        {
            HomeKit.Dim(root);
            return HomeKit.Panel(root, x, y, w, h, enter, art, "Card");
        }

        /// <summary>The card of an overlay, centred on the 1600 x 900 stage; it never comes closer than <see cref="Margin"/> to the top or bottom.</summary>
        public static RectTransform Centered(Transform root, float w, float h, bool enter = false, bool art = true)
        {
            h = Mathf.Min(h, 900f - Margin * 2f);
            return Card(root, Mathf.Round((1600f - w) / 2f), Mathf.Round((900f - h) / 2f), w, h, enter, art);
        }

        /// <summary>The space every overlay card keeps from the top and bottom of the screen (clear of the coin and gem pills).</summary>
        public const float Margin = 70f;

        /// <summary>The overlay's way out: a home row (後, "back") along the card's foot.</summary>
        public static NavItem CloseRow(Transform card, NavGroup nav, float x, float y, string label, System.Action onSubmit)
        {
            return HomeKit.Row(card, nav, "close", x, y, HomeKit.CompactWidth(card, label) + 40f, "後", label, onSubmit, compact: true);
        }
    }

    /// <summary>
    /// The pause menu (JS openPause), laid out like the home screen: on the darkened left the foe's name and the menu rows (Resume,
    /// Retry, Controls, Quit to map) with their kanji diamonds and crimson pennant; on the right a home panel with the game's feel and
    /// sound settings. It is the same menu in any fight; the fight is stopped (the stage world's pause) while it is open.
    /// </summary>
    public sealed class PauseOverlay : FlowPanel
    {
        public PauseOverlay(GameFlow flow, RectTransform stage) : base(flow, stage, "Pause") { }

        protected override string DefaultFocus { get { return "resume"; } }

        public override bool Handle(MenuCommand cmd)
        {
            if (cmd == MenuCommand.Back || cmd == MenuCommand.Pause) { C.Resume(); return true; }
            return base.Handle(cmd);
        }

        const float CardX = 964f, CardW = 592f, CardPad = 36f, RowH = 68f;

        protected override void Build()
        {
            var stage = GameRules.Stage(C.StageId);
            bool foe = stage != null && (stage.Kind == "boss" || stage.Kind == "subboss") && !string.IsNullOrEmpty(stage.Foe);
            string name = stage == null ? "Paused" : foe ? stage.Foe : stage.Name;
            string place = stage == null ? "" : GameRules.ChapterOf(stage.Id).Name + " · " + CampaignView.KindName(stage.Kind);

            HomeKit.Dim(Root, 0.6f);
            HomeKit.SideShade(Root, 720f, 0.95f);

            // the left: where the fight stands, then the menu (the home's rows, 82 px apart)
            var head = Ui.Node(Root, "Head", 64, 150, 560, 150);
            Enter(head, UiAnims.WRise(.5f));
            HomeKit.Crumb(head, 0, 0, 560, "Paused", place);
            var nm = Ui.Label(head, name, UiFont.Mincho, 60, Ui.Bone, -2, 26, 600, 80, TextAnchor.MiddleLeft);
            var sh = nm.gameObject.AddComponent<UnityEngine.UI.Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.85f);
            sh.effectDistance = new Vector2(0f, -2.5f);
            if (foe && !string.IsNullOrEmpty(stage.FoeTitle)) Ui.Label(head, stage.FoeTitle.ToUpperInvariant(), UiFont.Title, 15, Ui.Muted, 0, 108, 560, 22, TextAnchor.MiddleLeft, 3f);

            float ry = 330f;
            HomeKit.Row(Root, Nav, "resume", 40, ry, 380, "戦", "Resume", () => C.Resume(), enter: Fresh, delay: 0f);
            HomeKit.Row(Root, Nav, "retry", 40, ry + 82, 380, "昇", "Retry", () => C.Retry(), enter: Fresh, delay: .05f);
            // the JS pause menu has a Controls button between Restart and Quit
            HomeKit.Row(Root, Nav, "controls", 40, ry + 164, 380, "武", "Controls", () => flow.OpenControls(), enter: Fresh, delay: .1f);
            HomeKit.Row(Root, Nav, "quit", 40, ry + 246, 380, "後", "Quit to map", () => C.QuitToMap(), enter: Fresh, delay: .15f);
            UiParts.Keys(Root, 64, 806, new[] { "ENTER", "Select" }, new[] { "ESC", "Resume" }, new[] { "← / →", "Change" });

            // the right: the settings in a home panel, where the home has its Continue card
            const float top = 132f;
            const float h = top + (SettingsRows.AudioCount + SettingsRows.ComfortCount) * RowH + 26f;
            var card = HomeKit.Panel(Root, CardX, 450f - h / 2f + 20f, CardW, h, Fresh);
            HomeKit.Header(card, CardPad, 30, "Settings", "In battle", "Sound & Comfort", 34, CardW - CardPad * 2);
            const float w = CardW - CardPad * 2;
            float y = SettingsRows.Audio(card, Nav, C, CardPad, top, w, RowH, true, lastRule: true);
            SettingsRows.Comfort(card, Nav, C, CardPad, y, w, RowH, true);
        }
    }

    /// <summary>The questions before turning off dev mode or leaving the merchant empty-handed.</summary>
    public sealed class ConfirmOverlay : FlowPanel
    {
        public ConfirmOverlay(GameFlow flow, RectTransform stage) : base(flow, stage, "Confirm") { }

        protected override string DefaultFocus { get { return "cancel"; } }

        protected override void Build()
        {
            const float w = 700, h = 336, pad = 44;
            var card = OverlayKit.Centered(Root, w, h, Fresh);
            bool merchant = C.LeaveMerchantPending;
            string yes = merchant ? "Leave" : "Yes, start fresh";
            string cancel = merchant ? "Keep looking" : "Cancel";
            string question = merchant ? "Leave without a weapon?" : "Turn dev mode off?";
            string body = merchant ? "You can afford a weapon. If you leave now, you'll start Act III bare-handed."
                : "The real economy starts from a fresh save: the dev save's progress, coins and unlocked items are lost. Your settings stay.";
            float y = HomeKit.Header(card, pad, 34, "Confirm", merchant ? "Merchant" : "Dev mode", question, 36, w - pad * 2);
            Ui.Box(card, pad, y + 22, 3, 54, Ui.Acc);
            Ui.Label(card, body, UiFont.Body, 17, Ui.Bone, pad + 18, y + 20, w - pad * 2 - 30, 70, TextAnchor.UpperLeft, 0, true, 1.35f);
            float by = h - 40 - 52;
            HomeKit.Row(card, Nav, "yes", pad - 6, by, HomeKit.CompactWidth(card, yes) + 40f, merchant ? "後" : "設", yes, merchant ? C.ConfirmLeaveMerchant : C.ConfirmDevOff, compact: true);
            HomeKit.Row(card, Nav, "cancel", w / 2f + 20, by, HomeKit.CompactWidth(card, cancel) + 60f, merchant ? "武" : "後", cancel, C.Back, compact: true);
        }
    }

    /// <summary>
    /// The controls guide (JS openHelp): what each key and gamepad button does in a fight, in the menus and in a story scene. The fight
    /// rows are read from <see cref="KeyBindings"/>, the table the fight itself reads, so the guide cannot drift from the real controls.
    /// </summary>
    public sealed class ControlsOverlay : FlowPanel
    {
        public ControlsOverlay(GameFlow flow, RectTransform stage) : base(flow, stage, "Controls") { }

        protected override bool Keeps { get { return true; } }

        protected override string DefaultFocus { get { return "close"; } }

        public override bool Handle(MenuCommand cmd)
        {
            if (cmd == MenuCommand.Back) { flow.CloseControls(); return true; }
            return base.Handle(cmd);
        }

        // a home panel 1360 wide: three columns (keyboard and gamepad in a fight; the menus and story scenes), the way out along the foot.
        // Sized to fit all 15 fight rows (including climb, drop through, pick up and throw) inside OverlayKit.Centered's 760 px height limit.
        const float W = 1360f, Pad = 48f, ColGap = 40f, LabelW = 116f, Pitch = 24f, HeadH = 28f, SectionGap = 14f;
        const float TopY = 120f;

        static string Join(List<string> parts) { return string.Join("  ·  ", parts.ToArray()); }

        /// <summary>The keyboard keys of an action as the guide shows them ("J  ·  Z"; both Shift keys are one "Shift").</summary>
        public static string Keys(GameAction a)
        {
            var parts = new List<string>();
            foreach (var k in KeyBindings.Label(a, InputDeviceKind.Keyboard).Split(new[] { " / " }, System.StringSplitOptions.RemoveEmptyEntries))
            {
                string name = k == "Right Shift" ? "Shift" : k == "Num Enter" ? "Enter" : k;
                if (!parts.Contains(name)) parts.Add(name);
            }
            return Join(parts);
        }

        /// <summary>The gamepad buttons of an action by their Xbox names ("RB  ·  RT"); the PlayStation symbols are not in the guide's font.</summary>
        public static string Buttons(GameAction a)
        {
            var parts = new List<string>();
            foreach (var b in KeyBindings.ButtonsOf(a))
            {
                string name;
                switch (b)
                {
                    case GamepadButton.West: name = "X"; break;
                    case GamepadButton.South: name = "A"; break;
                    case GamepadButton.North: name = "Y"; break;
                    case GamepadButton.East: name = "B"; break;
                    case GamepadButton.RightShoulder: name = "RB"; break;
                    case GamepadButton.RightTrigger: name = "RT"; break;
                    case GamepadButton.LeftShoulder: name = "LB"; break;
                    case GamepadButton.LeftTrigger: name = "LT"; break;
                    case GamepadButton.Select: name = "View"; break;
                    case GamepadButton.Start: name = "Start"; break;
                    case GamepadButton.RightStick: name = "R3"; break;
                    default: name = b.ToString(); break;
                }
                if (!parts.Contains(name)) parts.Add(name);
            }
            return Join(parts);
        }

        /// <summary>The keyboard rows of a fight, in the order the guide lists them.</summary>
        public static string[][] KeyboardRows()
        {
            string art = KeyBindings.ShortLabel(GameAction.Special, InputDeviceKind.Keyboard);
            return new[]
            {
                new[] { "Move", "A  D  ·  ←  →" },
                new[] { "Jump", Keys(GameAction.Jump) },
                new[] { "Crouch", Keys(GameAction.Down) },
                new[] { ArenaControls.ClimbName, ArenaControls.ClimbGuideValue(InputDeviceKind.Keyboard) },
                new[] { ArenaControls.DropThroughName, ArenaControls.DropThroughGuideValue(InputDeviceKind.Keyboard) },
                new[] { "Punch", Keys(GameAction.Punch) },
                new[] { "Kick", Keys(GameAction.Kick) },
                new[] { "Katana", Keys(GameAction.Weapon) },
                new[] { "Shadow art", Keys(GameAction.Special) + "     kunai: ↓ + " + art },
                new[] { "Rage art", Keys(GameAction.RageArt) + "     at a full Rage bar" },
                new[] { "Guard", Keys(GameAction.Guard) + "     low: ↓ + guard" },
                new[] { "Dash", Keys(GameAction.Dash) },
                new[] { ArenaControls.PickUpName, ArenaControls.PickUpGuideValue(InputDeviceKind.Keyboard) },
                new[] { ArenaControls.ThrowName, ArenaControls.ThrowGuideValue(InputDeviceKind.Keyboard) },
                new[] { "Pause", "Esc  ·  P" },
            };
        }

        /// <summary>The gamepad rows of a fight, in the keyboard's order.</summary>
        public static string[][] GamepadRows()
        {
            string art = Buttons(GameAction.Special);
            return new[]
            {
                new[] { "Move", "Stick  ·  D-pad" },
                new[] { "Jump", "Stick ↑  ·  D-pad ↑" },
                new[] { "Crouch", "Stick ↓  ·  D-pad ↓" },
                new[] { ArenaControls.ClimbName, ArenaControls.ClimbGuideValue(InputDeviceKind.Gamepad) },
                new[] { ArenaControls.DropThroughName, ArenaControls.DropThroughGuideValue(InputDeviceKind.Gamepad) },
                new[] { "Punch", Buttons(GameAction.Punch) },
                new[] { "Kick", Buttons(GameAction.Kick) },
                new[] { "Katana", Buttons(GameAction.Weapon) },
                new[] { "Shadow art", art + "     kunai: ↓ + " + art },
                new[] { "Rage art", Buttons(GameAction.RageArt) + "     at a full Rage bar" },
                new[] { "Guard", Buttons(GameAction.Guard) + "     low: ↓ + guard" },
                new[] { "Dash", Buttons(GameAction.Dash) },
                new[] { ArenaControls.PickUpName, ArenaControls.PickUpGuideValue(InputDeviceKind.Gamepad) },
                new[] { ArenaControls.ThrowName, ArenaControls.ThrowGuideValue(InputDeviceKind.Gamepad) },
                new[] { "Pause", "Start" },
            };
        }

        /// <summary>
        /// Kage's own techniques (KageArts.cs), a column for every weapon, for the katana and bare hands, and for the katana alone: the name, the keys, and
        /// the gamepad's after them.
        /// </summary>
        public static string[][][] TechniqueRows()
        {
            string Of(string before, GameAction a, string after = "") =>
                before + KeyBindings.ShortLabel(a, InputDeviceKind.Keyboard) + after + "     " + before + Buttons(a) + after;
            string Then(GameAction a, GameAction b) =>
                KeyBindings.ShortLabel(a, InputDeviceKind.Keyboard) + ", " + KeyBindings.ShortLabel(b, InputDeviceKind.Keyboard) + "     " + Buttons(a) + ", " + Buttons(b);
            const string up = "↑ + ", dash = "dash, ";
            return new[]
            {
                new[]
                {
                    new[] { "Compass Heel", Of(up, GameAction.Kick) },
                    new[] { "Returning Heel", NoteMark + "Kick again" },
                    new[] { "Turning Side Kick", Of(dash, GameAction.Kick) },
                },
                new[]
                {
                    new[] { "Four Gates", Of(dash, GameAction.Punch) },
                    new[] { "Rising Knee", Of(up, GameAction.Punch) },
                    new[] { "Crescent Hook", Then(GameAction.Kick, GameAction.Punch) },
                    new[] { "Bear Claw", NoteMark + "Punch again" },
                },
                new[]
                {
                    new[] { "Swallow Run", Of(dash, GameAction.Weapon) },
                    new[] { "Leaping Wheel", Of(up, GameAction.Weapon) },
                    new[] { "Crossing Cuts", NoteMark + "Katana after → + Punch or Four Gates" },
                    new[] { "Falling Star", NoteMark + "Katana after the Turning Side Kick" },
                },
            };
        }

        protected override void Build()
        {
            var kb = KeyboardRows();
            var gp = GamepadRows();
            var menus = new[]
            {
                new[] { "Move", "Arrows  ·  WASD  ·  D-pad  ·  Stick" },
                new[] { "Choose", "Enter  ·  Space  ·  J  ·  A" },
                new[] { "Back", "Esc  ·  Backspace  ·  K  ·  B" },
                new[] { "Chapter / Tab", "Q  E  ·  LB  RB" },
                new[] { "Mouse", NoteMark + "Hover to focus, click to choose" },
            };
            var story = new[]
            {
                new[] { "Next line", Keys(GameAction.Confirm) + "  ·  " + Buttons(GameAction.Confirm) },
                new[] { "Or", NoteMark + "Any attack finishes the line" },
                new[] { "Skip scene", Keys(GameAction.SkipScene) + "  ·  " + Buttons(GameAction.SkipScene) },
            };
            int fightRows = Mathf.Max(kb.Length, gp.Length);
            float colH = HeadH + fightRows * Pitch;
            float storyY = TopY + HeadH + menus.Length * Pitch + SectionGap;
            float moreY = TopY + Mathf.Max(colH, storyY - TopY + HeadH + story.Length * Pitch) + SectionGap;
            var techniques = TechniqueRows();
            int most = 0;
            foreach (var rows in techniques) most = Mathf.Max(most, rows.Length);
            float btnY = moreY + HeadH + most * Pitch + 16f;
            float h = btnY + 52f + 24f;

            var card = OverlayKit.Centered(Root, W, h, Fresh);
            HomeKit.Header(card, Pad, 30, "Codex", "Controls", "Every move in one place", 36, 800f);
            float colW = (W - Pad * 2 - ColGap * 2) / 3f;
            float x1 = Pad, x2 = Pad + colW + ColGap, x3 = Pad + (colW + ColGap) * 2;
            // faint rules down the two gutters
            Ui.Box(card, x2 - ColGap / 2f, TopY + 2, 1, btnY - TopY - 26f, Ui.A(HomeKit.Edge, 0.22f));
            Ui.Box(card, x3 - ColGap / 2f, TopY + 2, 1, btnY - TopY - 26f, Ui.A(HomeKit.Edge, 0.22f));

            Column(card, x1, TopY, colW, "Keyboard · fight", kb);
            Column(card, x2, TopY, colW, "Gamepad · fight", gp);
            Column(card, x3, TopY, colW, "Menus", menus);
            Column(card, x3, storyY, colW, "Story scenes", story);
            Column(card, x1, moreY, colW, "Any weapon", techniques[0], 138f);
            Column(card, x2, moreY, colW, "Katana and bare hands", techniques[1], 138f);
            Column(card, x3, moreY, colW, "Katana", techniques[2], 138f);
            OverlayKit.CloseRow(card, Nav, Pad - 6, btnY, "Got it", () => flow.CloseControls());
        }

        /// <summary>A row value that starts with this is a plain note, not keys.</summary>
        const string NoteMark = "~";

        static void Column(Transform card, float x, float y, float width, string head, string[][] rows, float labelW = LabelW)
        {
            HomeKit.Section(card, x, y, width, head);
            float ry = y + HeadH;
            for (int i = 0; i < rows.Length; i++)
            {
                var r = rows[i];
                Ui.Label(card, r[0], UiFont.Body, 15, Ui.Muted, x, ry, labelW, Pitch - 4, TextAnchor.MiddleLeft);
                // the keys as caps, then any note after them ("kunai: ↓ + I") in muted text
                string value = r[1], note = null;
                if (value.StartsWith(NoteMark)) { note = value.Substring(NoteMark.Length); value = ""; }
                else
                {
                    int cut = value.IndexOf("     ", System.StringComparison.Ordinal);
                    if (cut >= 0) { note = value.Substring(cut).Trim(); value = value.Substring(0, cut); }
                }
                float cx = x + labelW;
                foreach (var key in value.Split(new[] { "  ·  " }, System.StringSplitOptions.RemoveEmptyEntries))
                    cx += Cap(card, cx, ry + 1, key.Trim()) + 6f;
                if (note != null) Ui.Label(card, note, UiFont.Body, 14, Ui.A(Ui.Bone, note.Length > 24 ? 0.82f : 0.6f), cx + (value.Length > 0 ? 6f : 0f), ry, x + width - cx, Pitch - 4, TextAnchor.MiddleLeft);
                if (i + 1 < rows.Length) Ui.Grad(card, x, ry + Pitch - 2, width, 1, Ui.A(Ui.GoldDim, 0.35f), Ui.A(Ui.GoldDim, 0.04f), true);
                ry += Pitch;
            }
        }

        /// <summary>One key as a cap (the home's key hints): a dark box, a warm frame and a gold foot. Returns its width.</summary>
        static float Cap(Transform card, float x, float y, string key)
        {
            var t = Ui.Label(card, key, UiFont.Cond, 15, Ui.Bone, x + 9, y, 200, CapH, TextAnchor.MiddleLeft, 1f);
            float w = Mathf.Max(CapH, UiParts.Width(t, 1f) + 18f);
            t.rectTransform.sizeDelta = new Vector2(w - 18f, CapH);
            if (w == CapH) { t.alignment = TextAnchor.MiddleCenter; t.rectTransform.anchoredPosition = new Vector2(x, -y); t.rectTransform.sizeDelta = new Vector2(w, CapH); }
            var bg = Ui.Box(card, x, y, w, CapH, Ui.PanelA(0.9f));
            bg.transform.SetSiblingIndex(t.transform.GetSiblingIndex());
            Ui.Box(card, x, y + CapH - 2, w, 2, Ui.A(Ui.Gold, 0.6f));
            Ui.Frame(card, x, y, w, CapH, 1, Ui.A(HomeKit.Edge, 0.55f));
            return w;
        }

        const float CapH = 20f;
    }
}
