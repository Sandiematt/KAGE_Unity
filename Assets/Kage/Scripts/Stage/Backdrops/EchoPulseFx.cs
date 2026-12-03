using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Gentle ambient pulsing and blinking in the City of Echoes (SAN-156): ghost building outlines breathing in and out, memory tiles
    /// lighting up along the road as if still being written, and the roadside shrine's red recorder light blinking. Cosmetic only: owns its
    /// own clock and never touches the fight clock, hitstop, time scale or camera. <see cref="Tick"/> advances it (Update calls it; tests and
    /// edit-mode renders call it directly).
    /// </summary>
    public sealed class EchoPulseFx : MonoBehaviour
    {
        struct Entry
        {
            public MeshRenderer Renderer;
            public float MinAlpha, MaxAlpha, Speed, Phase;
            public bool Blink;
        }

        readonly List<Entry> _entries = new();
        float _t;
        static MaterialPropertyBlock _mpb;

        /// <summary>The normalized 0..1 brightness of the last entry evaluated, for tests.</summary>
        public float LastLevel { get; private set; }

        public static EchoPulseFx Make(Transform parent, string name = "EchoPulse")
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.AddComponent<EchoPulseFx>();
        }

        /// <summary>Smoothly pulses <paramref name="r"/>'s alpha between <paramref name="minAlpha"/> and <paramref name="maxAlpha"/>.</summary>
        public void AddWave(MeshRenderer r, float minAlpha, float maxAlpha, float speed, float phase)
        {
            if (r == null) return;
            _entries.Add(new Entry { Renderer = r, MinAlpha = minAlpha, MaxAlpha = maxAlpha, Speed = speed, Phase = phase, Blink = false });
            Apply();
        }

        /// <summary>Blinks <paramref name="r"/>'s alpha between <paramref name="offAlpha"/> and <paramref name="onAlpha"/> on a square wave.</summary>
        public void AddBlink(MeshRenderer r, float offAlpha, float onAlpha, float speed, float phase)
        {
            if (r == null) return;
            _entries.Add(new Entry { Renderer = r, MinAlpha = offAlpha, MaxAlpha = onAlpha, Speed = speed, Phase = phase, Blink = true });
            Apply();
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            _t += dt;
            Apply();
        }

        void Apply()
        {
            _mpb ??= new MaterialPropertyBlock();
            for (int i = 0; i < _entries.Count; i++)
            {
                var e = _entries[i];
                if (e.Renderer == null) continue;
                float s = Mathf.Sin(_t * e.Speed + e.Phase);
                float level = e.Blink ? (s >= 0f ? 1f : 0f) : Mathf.Max(0f, s);
                LastLevel = level;
                float a = Mathf.Lerp(e.MinAlpha, e.MaxAlpha, level);
                e.Renderer.GetPropertyBlock(_mpb);
                _mpb.SetColor("_Color", new Color(1f, 1f, 1f, Mathf.Clamp01(a)));
                e.Renderer.SetPropertyBlock(_mpb);
            }
        }
    }
}
