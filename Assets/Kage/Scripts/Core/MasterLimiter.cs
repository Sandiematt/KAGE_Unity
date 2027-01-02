using System;
using UnityEngine;

namespace Kage
{
    /// <summary>Last filter on the listener. Linked channels preserve the stereo image.
    /// Eleven samples of lookahead keep contact latency below 0.3 ms at 44.1 kHz.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(AudioListener))]
    public sealed class MasterLimiter : MonoBehaviour
    {
        public const float Ceiling = .78f; // leave margin for filter and DAC reconstruction differences
        readonly PeakDetector _detector = new();
        volatile float _release;

        internal static void Install()
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            var listener = FindAnyObjectByType<AudioListener>();
            if (listener && !listener.TryGetComponent<MasterLimiter>(out _))
                listener.gameObject.AddComponent<MasterLimiter>();
#endif
        }

        void OnEnable()
        {
            UpdateRate(false);
            AudioSettings.OnAudioConfigurationChanged += UpdateRate;
        }

        void OnDisable() => AudioSettings.OnAudioConfigurationChanged -= UpdateRate;

        void UpdateRate(bool deviceChanged) =>
            _release = 1f - Mathf.Exp(-1f / (.085f * Mathf.Max(1, AudioSettings.outputSampleRate)));

        void OnAudioFilterRead(float[] data, int channels) =>
            _detector.Apply(data, channels, _release);

        // 4x polyphase Lanczos interpolation. The 3/4 phase mirrors 1/4.
        // Duplicate the history so the inner loop is contiguous across callbacks.
        internal sealed class PeakDetector
        {
            const int Taps = 12, MaxChannels = 8;
            static readonly float[] Quarter = {
                -.00596609f, .01887372f, -.04033392f, .07841857f, -.16741552f, .89740040f,
                .29233831f, -.11131640f, .05633415f, -.02823068f, .01159387f, -.00169641f };
            static readonly float[] Half = {
                -.00519764f, .02121266f, -.04790081f, .09388558f, -.19091393f, .62891413f,
                .62891413f, -.19091393f, .09388558f, -.04790081f, .02121266f, -.00519764f };
            readonly float[] _delay = new float[MaxChannels * 2 * Taps];
            int _cursor, _hold;
            float _gain = 1f;

            internal void Apply(float[] data, int channels, float release)
            {
                if (channels > MaxChannels)
                {
                    _gain = Process(data, channels, _gain, release);
                    return;
                }
                for (int i = 0; i < data.Length; i += channels)
                {
                    float peak = 0f;
                    for (int c = 0; c < channels; c++)
                    {
                        int end = c * 2 * Taps + _cursor + Taps;
                        _delay[end] = _delay[end - Taps] = data[i + c];
                        peak = Math.Max(peak, Math.Abs(data[i + c]));
                        int first = end - Taps + 1;
                        data[i + c] = _delay[first];
                        float a = 0, b = 0, d = 0;
                        for (int j = 0; j < Taps; j++)
                        {
                            float sample = _delay[first + j];
                            a += sample * Quarter[j];
                            b += sample * Half[j];
                            d += sample * Quarter[Taps - 1 - j];
                        }
                        peak = Math.Max(peak, Math.Max(Math.Abs(a), Math.Max(Math.Abs(b), Math.Abs(d))));
                    }
                    if (++_cursor == Taps) _cursor = 0;
                    if (_hold > 0) _hold--;
                    else _gain += (1f - _gain) * release;
                    if (peak * _gain > Ceiling)
                    {
                        _gain = Ceiling / peak;
                        _hold = Taps;
                    }
                    for (int c = 0; c < channels; c++) data[i + c] *= _gain;
                }
            }
        }

        // Audio thread only. No locks, allocations or Unity API calls.
        public static float Process(float[] data, int channels, float gain, float release)
        {
            for (int i = 0; i < data.Length; i += channels)
            {
                float peak = 0f;
                for (int c = 0; c < channels; c++)
                    peak = Math.Max(peak, Math.Abs(data[i + c]));
                gain += (1f - gain) * release;
                if (peak * gain > Ceiling) gain = Ceiling / peak;
                for (int c = 0; c < channels; c++) data[i + c] *= gain;
            }
            return gain;
        }
    }
}
