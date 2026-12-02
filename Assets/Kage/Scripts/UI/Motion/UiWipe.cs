using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Kage
{
    /// <summary>
    /// The timeline of the JS ink wipe (UIManager.go, styles.css <c>#wipe</c>) as plain data: the brush stroke slides in from the left in
    /// .225 s, the screen changes behind it 235 ms after the start, then it slides off to the right in .225 s. Positions are shares of the
    /// stroke's own width, the way the CSS <c>translateX(%)</c> gives them: -1.2 off the left edge, 0 covering the screen, +1.2 off the right.
    /// </summary>
    public static class UiWipe
    {
        public const float SlideSeconds = .225f;
        /// <summary>The moment the screen changes under the stroke (the JS setTimeout of 235 ms).</summary>
        public const float RevealAt = .235f;
        /// <summary>When the stroke has left the screen.</summary>
        public const float Total = RevealAt + SlideSeconds + .015f;

        public static float CurtainShare(float time)
        {
            if (time <= 0f) return -1.2f;
            if (time < SlideSeconds) return -1.2f + 1.2f * UiEase.Wipe.Evaluate(time / SlideSeconds);
            if (time < RevealAt) return 0f;
            float k = Math.Min(1f, (time - RevealAt) / SlideSeconds);
            return 1.2f * UiEase.Wipe.Evaluate(k);
        }

        public static bool Covering(float time) { return time >= SlideSeconds && time < RevealAt + 0.02f; }

        public static bool Finished(float time) { return time >= Total; }
    }

    /// <summary>
    /// The ink wipe over the whole screen: the black ragged brush stroke of the JS <c>#wipe</c> (a polygon with a red and an ash line), sliding
    /// across on <see cref="UiWipe"/>'s timeline. While it covers the screen the caller swaps what is under it (<see cref="Begin"/>'s callback).
    /// It never takes input: the player can already press things on the new screen.
    /// </summary>
    public sealed class ScreenWipe : MonoBehaviour
    {
        // the SVG's polygon (1700 x 900 viewBox, preserveAspectRatio none)
        static readonly float[] Stroke =
        {
            150, 0, 1560, 0, 1548, 60, 1590, 120, 1556, 210, 1600, 300, 1562, 380, 1610, 470, 1566, 560, 1604, 650, 1560, 740, 1596, 820, 1550, 900,
            120, 900, 150, 830, 96, 760, 140, 680, 100, 590, 146, 500, 92, 420, 138, 330, 100, 250, 150, 160, 104, 80,
        };

        RectTransform canvasRoot, node, art, mark;
        float startedAt;
        bool running, revealed, holding;
        Action onCovered;

        // the loading card on a held stroke (BuildMark)
        const float BarX = 110f, BarY = 214f, BarW = 580f;
        Text kicker, title, sub, caption, percent;
        RectTransform fill, sheen, head, headGlow;
        float target, shown, lastTick;

        public bool Running { get { return running; } }

        /// <summary>A held wipe (<see cref="BeginHold"/>) is waiting for <see cref="Release"/>.</summary>
        public bool Holding { get { return running && holding; } }

        /// <summary>The stroke covers the whole screen: what is under it can change unseen.</summary>
        public bool Covered { get { return running && (!UiClock.Animate || UiWipe.Covering(UiClock.Now - startedAt) || (holding && UiClock.Now - startedAt >= UiWipe.SlideSeconds)); } }

        public static ScreenWipe Create(RectTransform canvasRoot)
        {
            var go = new GameObject("Wipe", typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(canvasRoot, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            var w = go.AddComponent<ScreenWipe>();
            w.canvasRoot = canvasRoot;
            w.node = rt;
            var art = Ui.Node(rt, "Art", 0, 0, 1700, 900);
            art.anchorMin = art.anchorMax = new Vector2(0.5f, 0.5f);
            art.pivot = new Vector2(0.5f, 0.5f);
            art.anchoredPosition = Vector2.zero;
            var pts = new List<Vector2>();
            for (int i = 0; i < Stroke.Length; i += 2) pts.Add(new Vector2(Stroke[i], Stroke[i + 1]));
            Ui.Shape(art, 0, 0, 1700, 900, pts.ToArray(), Ui.Hex("#030303"), null, null, false, "Ink");
            var red = Ui.Line(art, new[] { new Vector2(150, 60), new Vector2(1540, 40) }, 6f, Ui.A(Ui.Hex("#a3302a"), 0.55f));
            red.rectTransform.sizeDelta = new Vector2(1700, 900);
            var ash = Ui.Line(art, new[] { new Vector2(120, 860), new Vector2(1500, 880) }, 10f, Ui.A(Ui.Hex("#3a342b"), 0.7f));
            ash.rectTransform.sizeDelta = new Vector2(1700, 900);
            w.art = art;
            // its own canvas: the stroke moves every frame of a wipe, and that must not make the screens under it batch again
            go.AddComponent<Canvas>();
            w.BuildMark();
            go.SetActive(false);
            return w;
        }

        /// <summary>
        /// The loading card a held stroke carries in its middle: the brush 影 faint behind, where the load is going (the act and place,
        /// the foe or the stage in large type, a line under it), and the progress bar, a crimson blade drawn out along a hairline
        /// between two gold guards with a glowing head at its tip, the step being built under its left end and the share done under
        /// its right. It rides on the stroke (it slides in and off with it), so it is never seen without the ink under it.
        /// </summary>
        void BuildMark()
        {
            var go = new GameObject("Loading", typeof(RectTransform));
            go.layer = 5;
            mark = (RectTransform)go.transform;
            mark.SetParent(node, false);
            mark.anchorMin = mark.anchorMax = mark.pivot = new Vector2(0.5f, 0.5f);
            mark.sizeDelta = new Vector2(800, 300);
            mark.anchoredPosition = Vector2.zero;
            Ui.Label(mark, "影", UiFont.Brush, 300, Ui.A(Ui.Acc, 0.065f), 0, -30, 800, 340, TextAnchor.MiddleCenter);
            kicker = Ui.Label(mark, "", UiFont.Cond, 15, Ui.Gold, 0, 30, 800, 22, TextAnchor.MiddleCenter, 6f);
            title = Ui.Label(mark, "", UiFont.TitleHeavy, 56, Ui.Bone, 0, 58, 800, 76, TextAnchor.MiddleCenter, 10f);
            sub = Ui.Label(mark, "", UiFont.Mincho, 20, Ui.Muted, 0, 140, 800, 30, TextAnchor.MiddleCenter, 1f);

            // the bar: the hairline, its guards, the drawn blade, the light running down it and the tip
            Ui.Box(mark, BarX, BarY, BarW, 1.5f, Ui.A(Ui.Bone, 0.16f), "Track");
            Ui.Diamond(mark, BarX - 8f, BarY + 0.75f, 7f, Ui.A(Ui.GoldDim, 0.9f), Ui.Gold, 1f);
            Ui.Diamond(mark, BarX + BarW + 8f, BarY + 0.75f, 7f, Ui.A(Ui.GoldDim, 0.9f), Ui.Gold, 1f);
            fill = Ui.Grad(mark, BarX, BarY - 1.5f, 0f, 4.5f, Ui.Deep, Ui.Hot, true, Ui.Acc).rectTransform;
            fill.name = "Fill";
            sheen = Ui.Grad(fill, 0f, 0f, 70f, 4.5f, Ui.A(Ui.Bone, 0f), Ui.A(Ui.Bone, 0f), true, Ui.A(Ui.Bone, 0.7f)).rectTransform;
            fill.gameObject.AddComponent<RectMask2D>();     // the light runs inside the drawn blade only
            headGlow = Ui.Glow(mark, BarX, BarY + 0.75f, 26f, Ui.A(Ui.Hot, 0.55f)).rectTransform;
            headGlow.pivot = new Vector2(0.5f, 0.5f);
            head = Ui.Diamond(mark, BarX, BarY + 0.75f, 9f, Ui.Bone, Ui.Hot, 1.5f, centerPivot: true).rectTransform;
            caption = Ui.Label(mark, "", UiFont.Cond, 14, Ui.Muted, BarX, BarY + 16f, BarW - 90f, 20, TextAnchor.MiddleLeft, 3f);
            percent = Ui.Label(mark, "", UiFont.Title, 15, Ui.Gold, BarX + BarW - 90f, BarY + 16f, 90f, 20, TextAnchor.MiddleRight, 2f);
            go.SetActive(false);
        }

        /// <summary>
        /// Starts a held wipe: the stroke slides in like a plain one but stays over the screen, with the loading card, until
        /// <see cref="Release"/>. Long work (building a fight or the Armory) runs once <see cref="Covered"/> reads true. The card says
        /// where the load is going (<paramref name="kickerText"/> small over <paramref name="titleText"/>, <paramref name="subText"/>
        /// under it; empty lines show nothing) and its bar fills as <see cref="SetProgress"/> is told.
        /// </summary>
        public void BeginHold(string kickerText = "", string titleText = "", string subText = "")
        {
            Begin(null);
            holding = true;
            kicker.text = (kickerText ?? "").ToUpperInvariant();
            title.text = (titleText ?? "").ToUpperInvariant();
            sub.text = subText ?? "";
            caption.text = "";
            target = shown = 0f;
            lastTick = UiClock.Now;
            mark.gameObject.SetActive(true);
            DrawBar(0f);
            if (!UiClock.Animate) Place(0f);
        }

        /// <summary>
        /// How much of the load is done, 0 to 1, and the step under way (shown under the bar; null keeps the last). The bar never
        /// goes back; it eases up to the share given, and with motion off it is there at once.
        /// </summary>
        public void SetProgress(float done, string step = null)
        {
            target = Mathf.Max(target, Mathf.Clamp01(done));
            if (step != null) caption.text = step.ToUpperInvariant();
            if (!UiClock.Animate) { shown = target; DrawBar(0f); }
        }

        /// <summary>The share the bar shows now (it eases toward <see cref="SetProgress"/>'s).</summary>
        public float ShownProgress { get { return shown; } }

        /// <summary>The step under way, as the card shows it under the bar.</summary>
        public string StepText { get { return caption.text; } }

        /// <summary>The bar has caught up with the share it was given: a load at 1 can let the stroke go.</summary>
        public bool ProgressSettled { get { return shown >= target - 0.002f; } }

        /// <summary>Lets a held stroke go: it slides off the screen from where it waits (at once with motion off).</summary>
        public void Release()
        {
            if (!running || !holding) return;
            holding = false;
            revealed = true;
            if (!UiClock.Animate) { Finish(false); return; }
            startedAt = UiClock.Now - UiWipe.RevealAt;
        }

        /// <summary>
        /// The bar at the share it shows: the blade's length, the light running down it, the tip and its glow breathing, the share
        /// done. <paramref name="t"/> is the time since the hold began (the light and the breath run on it; still with motion off).
        /// </summary>
        void DrawBar(float t)
        {
            float w = BarW * shown;
            fill.sizeDelta = new Vector2(w, fill.sizeDelta.y);
            bool anim = UiClock.Animate;
            // a short light runs down the drawn blade every 1.1 s, so the bar reads as alive while one step takes its time
            float run = anim ? Mathf.Repeat(t / 1.1f, 1f) : 0.5f;
            sheen.gameObject.SetActive(anim && w > 24f);
            sheen.anchoredPosition = new Vector2(Mathf.Lerp(-70f, w, run), 0f);
            float breath = anim ? 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2f / 0.9f) : 0.5f;
            var tip = new Vector2(BarX + w, -(BarY + 0.75f));
            head.anchoredPosition = tip;
            head.localScale = Vector3.one * (0.9f + 0.25f * breath);
            headGlow.anchoredPosition = tip;
            headGlow.localScale = Vector3.one * (0.8f + 0.4f * breath);
            percent.text = Mathf.FloorToInt(shown * 100f + 0.001f).ToString(System.Globalization.CultureInfo.InvariantCulture) + "%";
        }

        /// <summary>Starts a wipe; <paramref name="covered"/> runs when the stroke covers the screen (the screen change goes there).</summary>
        public void Begin(Action covered)
        {
            if (running) Finish(true);
            onCovered = covered;
            startedAt = UiClock.Now;
            running = true;
            revealed = false;
            holding = false;
            mark.gameObject.SetActive(false);
            gameObject.SetActive(true);
            Place(UiWipe.CurtainShare(0f));
        }

        /// <summary>Ends the wipe at once (a new one starts, or the flow is torn down). The cover callback runs if it has not yet.</summary>
        public void Finish(bool runCallback)
        {
            if (!running) return;
            running = false;
            holding = false;
            gameObject.SetActive(false);
            if (!revealed && runCallback) { revealed = true; var cb = onCovered; onCovered = null; if (cb != null) cb(); }
        }

        void Update()
        {
            if (!running) return;
            float t = UiClock.Now - startedAt;
            if (holding)
            {
                // the bar eases up to its share: most of the way in a few frames, the last of it at a steady 0.6 a second, so it
                // lands on 1 a moment after the load does. A long frame of loading moves it a quarter second's worth, not to the end.
                float dt = Mathf.Clamp(UiClock.Now - lastTick, 0f, 0.25f);
                lastTick = UiClock.Now;
                if (!UiClock.Animate) shown = target;
                else shown = Mathf.MoveTowards(shown, target, Mathf.Max((target - shown) * (1f - Mathf.Exp(-8f * dt)), 0.6f * dt));
                DrawBar(t);
                // the stroke waits over the screen: a long frame of loading must not carry it past the cover
                if (!UiClock.Animate) return;
                Place(UiWipe.CurtainShare(Mathf.Min(t, UiWipe.SlideSeconds)));
                return;
            }
            if (!revealed && t >= UiWipe.RevealAt - 0.005f)
            {
                revealed = true;
                var cb = onCovered; onCovered = null;
                if (cb != null) cb();
            }
            if (UiWipe.Finished(t)) { Finish(true); return; }
            Place(UiWipe.CurtainShare(t));
        }

        void Place(float share)
        {
            Rect r = canvasRoot.rect;
            float w = r.width * 1.2f, h = r.height * 1.04f;
            node.sizeDelta = new Vector2(w, h);
            node.anchoredPosition = new Vector2(share * w, 0f);
            art.localScale = new Vector3(w / 1700f, h / 900f, 1f);
        }
    }
}
