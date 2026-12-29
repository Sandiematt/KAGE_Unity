using System;
using UnityEngine;
using UnityEngine.UI;

namespace Kage
{
    /// <summary>
    /// The game's loading bar, drawn as the opening splash draws its own: a hairline between two gold diamonds, and a blade of crimson drawn out along it. It eases up to
    /// what it is told and never goes back. <see cref="LoadingScreen"/> shows it over the ink; a part of a screen that is still being built shows one in its place (<see cref="Follow"/>).
    /// </summary>
    [AddComponentMenu("")]
    public sealed class LoadingBar : MonoBehaviour
    {
        /// <summary>A bar that follows something stays out of sight this long: what is done by then needs none.</summary>
        const float Patience = 0.1f;
        const float FadeSeconds = 0.12f, Line = 9f;

        RectTransform fill, tip;
        CanvasGroup group;
        Func<float> source;
        float width, want, age;

        /// <summary>The share drawn now, 0 to 1.</summary>
        public float Shown { get; private set; }

        public bool Full => Shown >= 0.999f;

        /// <summary>A bar <paramref name="w"/> px long whose line starts at (<paramref name="x"/>, <paramref name="y"/>).</summary>
        public static LoadingBar Build(Transform parent, float x, float y, float w)
        {
            var rt = Ui.Node(parent, "LoadingBar", x, y - Line, w, Line * 2f);
            // its own canvas: it moves every frame, and the screen it stands in must not batch again for that
            rt.gameObject.AddComponent<Canvas>();
            var bar = rt.gameObject.AddComponent<LoadingBar>();
            bar.width = w;
            bar.group = rt.gameObject.AddComponent<CanvasGroup>();
            bar.group.blocksRaycasts = bar.group.interactable = false;
            Ui.Box(rt, 0, Line - 1f, w, 2f, Ui.A(Ui.Bone, 0.18f), "Track");
            Ui.Diamond(rt, -9f, Line, 8f, Ui.A(Ui.GoldDim, 0.9f), Ui.Gold, 1f);
            Ui.Diamond(rt, w + 9f, Line, 8f, Ui.A(Ui.GoldDim, 0.9f), Ui.Gold, 1f);
            bar.fill = Ui.Grad(rt, 0, Line - 2.5f, 0f, 5f, Ui.Deep, Ui.Hot, true, Ui.Acc).rectTransform;
            bar.tip = Ui.Diamond(rt, 0, Line, 10f, Ui.Bone, Ui.Hot, 1.5f, centerPivot: true).rectTransform;
            bar.Place();
            return bar;
        }

        /// <summary>How much is done, 0 to 1.</summary>
        public void Set(float share) => want = Mathf.Max(want, Mathf.Clamp01(share));

        /// <summary>Back to nothing, for the next load.</summary>
        public void Restart()
        {
            want = Shown = 0f;
            Place();
        }

        /// <summary>Asks <paramref name="progress"/> every frame, and is gone once that says 1. What is done in a moment never shows a bar at all.</summary>
        public LoadingBar Follow(Func<float> progress)
        {
            source = progress;
            group.alpha = 0f;
            return this;
        }

        void Update() => Tick(Time.unscaledDeltaTime);

        /// <summary>One frame of <paramref name="dt"/> seconds.</summary>
        public void Tick(float dt)
        {
            if (source != null)
            {
                float done = source();
                Set(done);
                age += dt;
                if (done >= 1f && (group.alpha <= 0f || Full)) { Destroy(gameObject); return; }
                group.alpha = Mathf.Clamp01((age - Patience) / FadeSeconds);
            }
            if (Shown == want) return;
            // the long frames it stands in front of must not make it leap
            float step = Mathf.Min(dt, 1f / 30f);
            Shown = UiClock.Animate ? Mathf.MoveTowards(Mathf.Lerp(Shown, want, 1f - Mathf.Exp(-14f * step)), want, 0.7f * step) : want;
            Place();
        }

        void Place()
        {
            fill.sizeDelta = new Vector2(width * Shown, fill.sizeDelta.y);
            tip.anchoredPosition = new Vector2(width * Shown, tip.anchoredPosition.y);
        }
    }

    /// <summary>
    /// What stands on the ink while a world is read and built under it (the owner, 2026-12-29: "replace the lag with a loading bar"): where the player is going, the bar, and what is left to
    /// download. <see cref="GameFlow"/> shows it once the stroke covers the screen, and it leaves with the stroke. It takes no input.
    /// </summary>
    [AddComponentMenu("")]
    public sealed class LoadingScreen : MonoBehaviour
    {
        const float BarWidth = 560f, FadeSeconds = 0.12f;
        const double Mega = 1024.0 * 1024.0;

        CanvasGroup group;
        Text above, title, note;
        LoadingBar bar;

        /// <summary>It is up; on its way out it no longer is.</summary>
        public bool Visible { get; private set; }

        /// <summary>The bar has been drawn to its end.</summary>
        public bool Full => !Visible || bar.Full;

        /// <summary>Under <paramref name="canvasRoot"/>, over whatever is there now: the ink wipe.</summary>
        public static LoadingScreen Create(RectTransform canvasRoot)
        {
            var go = new GameObject("Loading", typeof(RectTransform)) { layer = 5 };
            var rt = (RectTransform)go.transform;
            rt.SetParent(canvasRoot, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(1600f, 900f);
            go.AddComponent<Canvas>();
            var s = go.AddComponent<LoadingScreen>();
            s.group = go.AddComponent<CanvasGroup>();
            s.group.blocksRaycasts = s.group.interactable = false;
            s.above = Ui.Label(rt, "", UiFont.Title, 15, Ui.Gold, 300, 372, 1000, 24, TextAnchor.MiddleCenter, 5.2f);
            s.title = Ui.Label(rt, "", UiFont.Mincho, 46, Ui.Bone, 200, 402, 1200, 64, TextAnchor.MiddleCenter);
            s.bar = LoadingBar.Build(rt, 800f - BarWidth / 2f, 500f, BarWidth);
            s.note = Ui.Label(rt, "", UiFont.Cond, 17, Ui.A(Ui.Bone, 0.75f), 400, 522, 800, 26, TextAnchor.MiddleCenter, 1.6f);
            go.SetActive(false);
            return s;
        }

        /// <summary>Puts it up with an empty bar.</summary>
        public void Show(string small, string large)
        {
            Visible = true;
            gameObject.SetActive(true);
            above.text = (small ?? "").ToUpperInvariant();
            title.text = large ?? "";
            note.text = "LOADING";
            bar.Restart();
            group.alpha = UiClock.Animate ? 0f : 1f;
        }

        /// <summary>How much of the load is done, 0 to 1.</summary>
        public void Set(float share) { if (Visible) bar.Set(share); }

        /// <summary>What has come over the network, for a stage that has to be fetched first.</summary>
        public void Downloading((long have, long all) bytes)
        {
            if (!Visible) return;
            string line = bytes.all > bytes.have ? $"DOWNLOADING  {bytes.have / Mega:0} / {Math.Max(1.0, Math.Ceiling(bytes.all / Mega)):0} MB" : "LOADING";
            if (note.text != line) note.text = line;
        }

        /// <summary>It fades as the stroke leaves.</summary>
        public void Hide()
        {
            Visible = false;
            if (!UiClock.Animate) gameObject.SetActive(false);
        }

        void Update()
        {
            group.alpha = Mathf.MoveTowards(group.alpha, Visible ? 1f : 0f, Mathf.Min(Time.unscaledDeltaTime, 1f / 30f) / FadeSeconds);
            if (!Visible && group.alpha <= 0f) gameObject.SetActive(false);
        }
    }
}
