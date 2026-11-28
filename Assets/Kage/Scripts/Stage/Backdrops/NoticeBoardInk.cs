using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Kuroe's notice board in her arena (SAN-142): a fresh notice pinned on the board, and the wet red stroke of her brush going across the
    /// name on it. A stage prop, "board": "clean" (the notice not yet struck out), "inking" (the stroke drawn across it over
    /// <see cref="InkSeconds"/>, as she brushes in her before-scene), "inked" (struck out). Cosmetic; <see cref="Tick"/> advances it.
    /// </summary>
    public sealed class NoticeBoardInk : StageProp
    {
        public const string PropId = "board", Clean = "clean", Inking = "inking", Inked = "inked";

        /// <summary>How long her brush takes across the name (seconds).</summary>
        public const float InkSeconds = 1.6f;

        static readonly Color Paper = KMath.Hex("#E4DCC6"), PaperEdge = KMath.Hex("#B9AE92"), Name = KMath.Hex("#2A2622"), Wet = KMath.Hex("#C3242B");

        Transform _stroke;
        string _state = Clean;
        float _t;

        public override string Id => PropId;
        public override string State => _state;

        /// <summary>How much of the name is struck out, 0..1.</summary>
        public float Progress { get; private set; }

        /// <summary>
        /// The board's fresh notice and stroke in <paramref name="layer"/>, on the board whose left post stands at <paramref name="x"/>,
        /// <paramref name="h"/> tall and <paramref name="w"/> wide (as the Outer Districts paint it), drawn at <paramref name="order"/>.
        /// </summary>
        public static NoticeBoardInk Build(Transform layer, float x, float h, float w, int order)
        {
            var go = new GameObject("KuroeNoticeBoard");
            go.transform.SetParent(layer, false);
            var p = go.AddComponent<NoticeBoardInk>();
            float l = x + w * 0.24f, r = x + w * 0.78f, b = h * 0.74f, t = h * 0.97f;
            var paper = new List<(Vector2[], Color)>
            {
                (Silhouettes.Rect(l - 0.015f, b - 0.015f, r + 0.015f, t + 0.015f), PaperEdge),
                (Silhouettes.Rect(l, b, r, t), Paper),
            };
            // a name in three brushed characters, and a line of small print under it
            for (int i = 0; i < 3; i++)
            {
                float cx = l + 0.1f + i * (r - l - 0.2f) / 2f;
                paper.Add((Silhouettes.Rect(cx - 0.05f, b + (t - b) * 0.5f, cx + 0.05f, b + (t - b) * 0.54f), Name));
                paper.Add((Silhouettes.Rect(cx - 0.012f, b + (t - b) * 0.36f, cx + 0.012f, b + (t - b) * 0.78f), Name));
            }
            paper.Add((Silhouettes.Rect(l + 0.06f, b + 0.04f, r - 0.06f, b + 0.055f), Name.WithA(0.6f)));
            MeshKit.MakeRenderer("Notice", go.transform, MeshKit.PolyMulti(paper, Vector2.zero, "Notice"), MeshKit.Alpha, order);
            // the stroke: from its left end, scaled out along x as the brush goes
            var strokeGo = new GameObject("Stroke");
            strokeGo.transform.SetParent(go.transform, false);
            float sy = b + (t - b) * 0.55f, len = r - l + 0.06f;
            strokeGo.transform.localPosition = new Vector3(l - 0.03f, sy, 0f);
            strokeGo.transform.localRotation = Quaternion.Euler(0f, 0f, 8f);
            var stroke = new[] { new Vector2(0f, -0.022f), new Vector2(len * 0.5f, -0.03f), new Vector2(len, -0.016f), new Vector2(len, 0.014f), new Vector2(len * 0.5f, 0.03f), new Vector2(0f, 0.02f) };
            MeshKit.MakeRenderer("Ink", strokeGo.transform, MeshKit.Poly(stroke, Wet, "WetInk"), MeshKit.Alpha, order + 1);
            p._stroke = strokeGo.transform;
            p.Apply();
            return p;
        }

        public override void SetState(string state, bool instant)
        {
            if (state != Clean && state != Inking && state != Inked) return;
            _state = state;
            _t = 0f;
            if (state == Clean) Progress = 0f;
            else if (state == Inked || instant) { Progress = 1f; if (state == Inking) _state = Inked; }
            Apply();
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float dt)
        {
            if (_state != Inking || dt <= 0f) return;
            _t += dt;
            Progress = Mathf.Clamp01(_t / InkSeconds);
            if (Progress >= 1f) _state = Inked;
            Apply();
        }

        void Apply()
        {
            if (_stroke == null) return;
            float u = KMath.Apply(Ease.InOutQuad, Progress);
            _stroke.localScale = new Vector3(Mathf.Max(0.0001f, u), 1f, 1f);
            _stroke.gameObject.SetActive(Progress > 0f);
        }
    }
}
