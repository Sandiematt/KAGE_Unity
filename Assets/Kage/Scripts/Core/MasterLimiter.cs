using System;
using UnityEngine;

namespace Kage
{
    /// <summary>Last filter on the listener. Linked channels preserve the stereo image.
    /// Zero lookahead keeps the contact transient on the same DSP buffer.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(AudioListener))]
    public sealed class MasterLimiter : MonoBehaviour
    {
        public const float Ceiling = .84f; // -1.51 dBFS sample peak
        float _gain = 1f;
        volatile float _release;

        internal static void Install()
        {
            var listener = FindAnyObjectByType<AudioListener>();
            if (listener && !listener.TryGetComponent<MasterLimiter>(out _))
                listener.gameObject.AddComponent<MasterLimiter>();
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
            _gain = Process(data, channels, _gain, _release);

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
