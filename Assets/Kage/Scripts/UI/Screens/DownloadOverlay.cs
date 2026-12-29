using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Kage
{
    /// <summary>
    /// Shown when the fighters of a stage could not be fetched from the store or the CDN: try again, or go back to the map. The stage stays unbuilt until the
    /// player has said which.
    /// </summary>
    public sealed class DownloadOverlay : FlowPanel
    {
        public DownloadOverlay(GameFlow flow, RectTransform stage) : base(flow, stage, "Download") { }

        /// <summary>What the player chose: true to try again, false for the map, null while the question stands.</summary>
        public bool? Again { get; private set; }

        protected override string DefaultFocus { get { return "retry"; } }

        public void Ask()
        {
            Again = null;
            Root.SetAsLastSibling();
            Show();
        }

        void Answer(bool again)
        {
            Again = again;
            Hide();
        }

        public override bool Handle(MenuCommand cmd)
        {
            if (cmd == MenuCommand.Back) { Answer(false); return true; }
            return base.Handle(cmd);
        }

        protected override void Build()
        {
            const float w = 700, h = 336, pad = 44;
            var card = OverlayKit.Centered(Root, w, h, Fresh);
            float y = HomeKit.Header(card, pad, 34, "Download", "Stage", "The fighters didn't arrive", 36, w - pad * 2);
            Ui.Box(card, pad, y + 22, 3, 54, Ui.Acc);
            Ui.Label(card, "The download stopped. Check your connection and try again. Nothing you have earned is lost.", UiFont.Body, 17, Ui.Bone,
                pad + 18, y + 20, w - pad * 2 - 30, 70, TextAnchor.UpperLeft, 0, true, 1.35f);
            float by = h - 40 - 52;
            HomeKit.Row(card, Nav, "retry", pad - 6, by, HomeKit.CompactWidth(card, "Try again") + 40f, "再", "Try again", () => Answer(true), compact: true);
            HomeKit.Row(card, Nav, "back", w / 2f + 20, by, HomeKit.CompactWidth(card, "Back to the map") + 40f, "後", "Back to the map", () => Answer(false), compact: true);
        }
    }

    /// <summary>A line at the foot of the screen while a stage or a weapon is fetched: how much of it has come. Gone when there is nothing to fetch.</summary>
    public sealed class DownloadLine
    {
        const double Mega = 1024.0 * 1024.0;
        readonly Text text;

        public DownloadLine(RectTransform stage)
        {
            text = Ui.Label(stage, "", UiFont.Cond, 17, Ui.Bone, 400, 856, 800, 26, TextAnchor.MiddleCenter, 1.6f);
            text.name = "DownloadLine";
            text.raycastTarget = false;
            text.gameObject.SetActive(false);
        }

        public void Show((long have, long all) bytes, bool waiting = false)
        {
            bool on = waiting || bytes.all > bytes.have;
            if (text.gameObject.activeSelf != on) { text.gameObject.SetActive(on); if (on) text.transform.SetAsLastSibling(); }
            if (!on) return;
            string line = waiting ? "NO CONNECTION  ·  TRYING AGAIN" : $"DOWNLOADING  {bytes.have / Mega:0} / {Math.Max(1.0, Math.Ceiling(bytes.all / Mega)):0} MB";
            if (text.text != line) text.text = line;
        }
    }

    /// <summary>
    /// The screen before there is a screen: on Android and WebGL the menus' own fonts and pictures (<see cref="CoreContent"/>) take a moment to come in. Drawn
    /// with nothing but Unity's built-in font. When they don't come it says so, and a press asks again.
    /// </summary>
    public sealed class BootNotice : MonoBehaviour
    {
        Text text;

        public static BootNotice Create(Transform parent)
        {
            var go = new GameObject("BootNotice", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 300;
            var label = new GameObject("Text", typeof(RectTransform));
            label.transform.SetParent(go.transform, false);
            var rt = (RectTransform)label.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var notice = go.AddComponent<BootNotice>();
            notice.text = label.AddComponent<Text>();
            notice.text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            notice.text.fontSize = Mathf.Max(16, Screen.height / 36);
            notice.text.alignment = TextAnchor.MiddleCenter;
            notice.text.color = new Color(0.93f, 0.89f, 0.82f);
            return notice;
        }

        void Update()
        {
            if (!CoreContent.Failed)
            {
                text.text = $"LOADING  {Mathf.RoundToInt(CoreContent.Progress * 100f)}%";
                return;
            }
            text.text = "The game could not be downloaded.\nCheck your connection, then press to try again.";
            bool pressed = (Keyboard.current?.anyKey.wasPressedThisFrame ?? false) || (Pointer.current?.press.wasPressedThisFrame ?? false)
                || (Gamepad.current?.buttonSouth.wasPressedThisFrame ?? false);
            if (pressed) CoreContent.Retry();
        }
    }
}
