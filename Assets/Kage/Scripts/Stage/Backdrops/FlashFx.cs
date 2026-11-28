using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Distant flashes in a background (SAN-146: red lightning low on the archive outskirts' horizon, the storm ahead): every few seconds a
    /// flash rises fast and fades, sometimes twice, lighting a set of glows and, fainter, things that catch it (puddles). Cosmetic only: it
    /// owns its own clock and a fixed seed, and never touches the fight clock, hitstop, time scale or camera. <see cref="Tick"/> advances it
    /// (Update calls it; tests and edit-mode renders call it directly).
    /// </summary>
    public sealed class FlashFx : MonoBehaviour
    {
        readonly List<(MeshRenderer r, float strength)> _targets = new();
        float _t, _next, _gapMin = 3f, _gapMax = 7f;
        float _age = 99f, _second = -1f;
        uint _seed;
        static MaterialPropertyBlock _mpb;

        /// <summary>The current flash brightness, 0..1.</summary>
        public float Level { get; private set; }

        /// <summary>How many flashes have started.</summary>
        public int Flashes { get; private set; }

        /// <summary>
        /// Flashes on its own every <paramref name="gapMin"/>..<paramref name="gapMax"/> seconds; with a gap of 0 or less it never flashes on its own,
        /// only on <see cref="Trigger"/> or, with <paramref name="followBackdrop"/>, on every environment flash of a strike (<see cref="Vfx.BackdropFlashed"/>).
        /// </summary>
        public static FlashFx Make(Transform parent, int seed, float gapMin, float gapMax, bool followBackdrop = false)
        {
            var go = new GameObject("Flashes");
            go.transform.SetParent(parent, false);
            var f = go.AddComponent<FlashFx>();
            f._seed = (uint)(seed * 2654435761u + 1u);
            f._gapMin = gapMin;
            f._gapMax = gapMax;
            f._next = gapMin > 0f ? f.Rand(0.5f, gapMin) : float.PositiveInfinity;
            f._follow = followBackdrop;
            if (followBackdrop) Vfx.BackdropFlashed += f.OnBackdropFlash;
            f.Apply();
            return f;
        }

        bool _follow;
        float _amp = 1f;

        /// <summary>Starts a flash now at <paramref name="amp"/> (0..1) of full brightness.</summary>
        public void Trigger(float amp = 1f)
        {
            _age = 0f;
            _amp = Mathf.Clamp01(amp);
            _second = -1f;
            Flashes++;
        }

        void OnBackdropFlash(float peak, float life) => Trigger(Mathf.Clamp01(peak * 4f));

        void OnDestroy()
        {
            if (_follow) Vfx.BackdropFlashed -= OnBackdropFlash;
        }

        /// <summary>Adds a renderer that lights with the flash: its alpha is the flash level times <paramref name="strength"/>.</summary>
        public void Add(MeshRenderer r, float strength)
        {
            if (r == null) return;
            _targets.Add((r, strength));
            Apply();
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            _t += dt;
            _age += dt;
            if (_t >= _next)
            {
                _age = 0f;
                _amp = 1f;
                Flashes++;
                _second = Rand(0f, 1f) < 0.45f ? Rand(0.12f, 0.22f) : -1f;      // sometimes a second flicker
                _next = _t + Rand(_gapMin, _gapMax);
            }
            float a = Pulse(_age);
            if (_second > 0f) a = Mathf.Max(a, 0.7f * Pulse(_age - _second));
            Level = Mathf.Clamp01(a * _amp);
            Apply();
        }

        /// <summary>A flash's shape: up in 0.05 s, down over 0.45 s.</summary>
        static float Pulse(float age) => age < 0f ? 0f : age < 0.05f ? age / 0.05f : Mathf.Max(0f, 1f - (age - 0.05f) / 0.45f);

        void Apply()
        {
            _mpb ??= new MaterialPropertyBlock();
            foreach (var (r, s) in _targets)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor("_Color", new Color(1f, 1f, 1f, Mathf.Clamp01(Level * s)));
                r.SetPropertyBlock(_mpb);
            }
        }

        float Rand(float lo, float hi)
        {
            _seed ^= _seed << 13; _seed ^= _seed >> 17; _seed ^= _seed << 5;
            return Mathf.Lerp(lo, hi, (_seed & 0xFFFFFF) / (float)0x1000000);
        }
    }
}
