using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The world gone quiet (SAN-345: Nagi's hush). It is done here, in the mix, on the volume of every voice that sounds: whoever plays a sound plays it as ever.
    /// <para>
    /// Nothing has to end it. Whoever wants quiet asks for it again on every frame (<see cref="Hush"/>); a moment after the last time everything is back. So it can't outlive a retry, a pause, the
    /// results, a change of phase or the way out to the menu.
    /// </para>
    /// </summary>
    public partial class KageAudio
    {
        float _vacuumUntil = -1f;

        // Called on the animation beat preceding a phase drop. The deadline
        // also releases a cancelled transition, independently of story hush.
        internal void Vacuum()
        {
            if (SfxOn && SfxVolume > 0f) _vacuumUntil = Time.unscaledTime + .14f;
        }

        internal void EndVacuum() => _vacuumUntil = -1f;
        float VacuumGain => Time.unscaledTime < _vacuumUntil && !GameFeel.paused && !GameFeel.storyPaused ? .035f : 1f;

        /// <summary>Seconds it holds after it was last asked for: longer than the longest hit-stop, in which nobody asks.</summary>
        const float HushHolds = 0.4f;

        float _hushSound = 1f, _hushMusic = 1f, _soundTo = 1f, _musicTo = 1f, _hushUntil = -1f;

        /// <summary>Turns the fight's sounds and the music down to these shares until a moment from now. Not the menus, nor the HUD, nor a voice of the story.</summary>
        public void Hush(float sound, float music)
        {
            (_soundTo, _musicTo) = (Mathf.Clamp01(sound), Mathf.Clamp01(music));
            _hushUntil = Time.unscaledTime + HushHolds;
        }

        /// <summary>Everything is back at once: a ring that rings aloud in the quiet.</summary>
        public void BreakHush() => (_hushSound, _hushMusic, _hushUntil) = (1f, 1f, -1f);

        /// <summary>The music's share (<see cref="BossMusic"/>).</summary>
        public float HushMusic => Mathf.Min(_hushMusic, VacuumGain);

        float HushOf(SfxCategory of) => of is SfxCategory.Hud or SfxCategory.Ui or SfxCategory.Splash ? 1f : Mathf.Min(_hushSound, VacuumGain);

        void TickHush()
        {
            bool quiet = Time.unscaledTime < _hushUntil && !GameFeel.paused && !GameFeel.storyPaused;
            float dt = Time.unscaledDeltaTime;
            _hushSound = Mathf.MoveTowards(_hushSound, quiet ? _soundTo : 1f, dt * 3.5f);
            _hushMusic = Mathf.MoveTowards(_hushMusic, quiet ? _musicTo : 1f, dt * 1.6f);
        }
    }
}
