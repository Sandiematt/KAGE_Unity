using UnityEngine;

namespace Kage
{
    /// <summary>What the boss music knows about the stage this frame (fed by <see cref="StageWorld"/> and the fight's events).</summary>
    public struct MusicState
    {
        /// <summary>The stage has begun (past the loadout's tableau, where the menu theme plays).</summary>
        public bool begun;
        /// <summary>"FIGHT!" has been called (the scene before the fight, if any, is over).</summary>
        public bool fightBegun;
        /// <summary>A story scene is up: before the fight, a phase's dialogue, or the scene after the win.</summary>
        public bool sceneRunning;
        /// <summary>The boss has been knocked out / the player has.</summary>
        public bool bossDown, playerDown;
        /// <summary>The one-shot intro / defeat cue has played to its end.</summary>
        public bool introEnded, defeatEnded;
        /// <summary>The boss's phase index (<see cref="PhaseController.Index"/>).</summary>
        public int phase;
        /// <summary>One of the boss's ultimates (<see cref="BossScore.surgeMoves"/>) is still within its hold.</summary>
        public bool surging;
    }

    /// <summary>Where a section change lands: at once, on the playing section's next beat, or on its next bar.</summary>
    public enum MusicQuantize { Now, Beat, Bar }

    /// <summary>How one section hands over to the next: when, how long the old one takes to fade out and the new one to fade in.</summary>
    public struct MusicTransition
    {
        public MusicQuantize at;
        public float fadeOut, fadeIn;

        public MusicTransition(MusicQuantize at, float fadeOut, float fadeIn) { this.at = at; this.fadeOut = fadeOut; this.fadeIn = fadeIn; }
    }

    /// <summary>
    /// The adaptive score's rules, apart from any audio (<see cref="BossMusic"/> plays them): which section the stage calls for now
    /// (<see cref="Choose"/>), whether the music may move yet (<see cref="MayLeave"/>), and how it moves (<see cref="Plan"/>).
    /// <para>
    /// The fight's own state decides, never a timestamp: the intro under the title card and the scene before the fight, the phase's section
    /// once "FIGHT!" is called (<see cref="BossScore.phaseSections"/>, opened by the boss's health thresholds), the peak while an ultimate runs,
    /// the dialogue arrangement whenever a scene is up (the phase dialogues included), the lament once the boss falls, and silence when the
    /// player does.
    /// </para>
    /// </summary>
    public static class MusicDirector
    {
        /// <summary>Seconds a combat section plays before another combat section may take over (no flicker between phase and peak).</summary>
        public const float MinDwell = 4f;

        /// <summary>The section the stage calls for.</summary>
        public static MusicSection Choose(BossScore score, in MusicState s)
        {
            if (score == null || !s.begun || s.playerDown) return MusicSection.None;
            if (s.bossDown)
            {
                if (!s.defeatEnded) return MusicSection.Defeat;
                return s.sceneRunning ? MusicSection.Dialogue : MusicSection.None;
            }
            if (!s.fightBegun) return s.introEnded ? MusicSection.Dialogue : MusicSection.Intro;
            if (s.sceneRunning) return MusicSection.Dialogue;
            var phase = score.PhaseSection(s.phase);
            return s.surging && phase != MusicSection.Ultimate ? MusicSection.Ultimate : phase;
        }

        /// <summary>The combat loops: the phases' sections and the peak.</summary>
        public static bool IsCombat(MusicSection s) =>
            s == MusicSection.Combat || s == MusicSection.Intense || s == MusicSection.Final || s == MusicSection.Ultimate;

        /// <summary>
        /// Whether the music may go from <paramref name="from"/> to <paramref name="to"/> after <paramref name="sinceChange"/> seconds in
        /// <paramref name="from"/>: a combat section holds for <see cref="MinDwell"/> before another combat section takes over; a scene, the
        /// boss's fall, the player's fall and the way out of the intro or a scene are never held.
        /// </summary>
        public static bool MayLeave(MusicSection from, MusicSection to, float sinceChange)
        {
            if (from == to) return false;
            if (IsCombat(from) && IsCombat(to)) return sinceChange >= MinDwell;
            return true;
        }

        /// <summary>
        /// How the music moves from <paramref name="from"/> to <paramref name="to"/>. Equal-power fades throughout (<see cref="FadeGain"/>);
        /// <paramref name="bar"/> is the playing section's bar in seconds, so a phase change crossfades over about a bar.
        /// </summary>
        public static MusicTransition Plan(MusicSection from, MusicSection to, float bar)
        {
            if (to == MusicSection.None) return new MusicTransition(MusicQuantize.Now, 2.5f, 0f);
            if (to == MusicSection.Defeat) return new MusicTransition(MusicQuantize.Now, 1.2f, 0.25f);
            if (from == MusicSection.None) return new MusicTransition(MusicQuantize.Now, 0f, to == MusicSection.Intro ? 2f : 1.5f);
            if (to == MusicSection.Dialogue)
            {
                // into a scene: off the beat, the combat ebbing out under the first words while the bare theme comes up;
                // after the intro or the lament has run out, the dialogue loop simply rises
                if (from == MusicSection.Intro || from == MusicSection.Defeat) return new MusicTransition(MusicQuantize.Now, 0.8f, 2.4f);
                return new MusicTransition(MusicQuantize.Beat, 2.2f, 1.6f);
            }
            if (from == MusicSection.Dialogue) return new MusicTransition(MusicQuantize.Beat, 1.8f, 3f);     // the scene is over: the fight rebuilds
            if (from == MusicSection.Intro) return new MusicTransition(MusicQuantize.Bar, 1.5f, 1f);         // "FIGHT!": the motif lands on a downbeat
            if (to == MusicSection.Ultimate) return new MusicTransition(MusicQuantize.Beat, 0.5f, 0.4f);     // an ultimate bursts in on the beat
            if (from == MusicSection.Ultimate) return new MusicTransition(MusicQuantize.Bar, 2f, 1.5f);      // and settles back on a bar line
            float x = Mathf.Clamp(bar, 1.2f, 2.6f);
            return new MusicTransition(MusicQuantize.Bar, x, x);                                              // a phase change: a bar's crossfade
        }

        /// <summary>
        /// Seconds from clip position <paramref name="position"/> to the next grid line <paramref name="step"/> apart (a beat or a bar) whose
        /// first line is at <paramref name="downbeat"/>; at least <paramref name="lead"/> ahead (a line closer than that is skipped).
        /// </summary>
        public static float UntilNext(float position, float step, float downbeat, float lead = 0.06f)
        {
            if (step <= 0f) return lead;
            float t = position - downbeat;
            float k = Mathf.Ceil(t / step - 1e-4f);
            float wait = k * step - t;
            while (wait < lead) wait += step;
            return wait;
        }

        /// <summary>A fade's level (0..1) as gain: equal power, so a crossfade never dips or swells in loudness.</summary>
        public static float FadeGain(float level) => Mathf.Sin(Mathf.Clamp01(level) * Mathf.PI * 0.5f);

        /// <summary>
        /// The dip a parry or clash puts in the music, <paramref name="t"/> seconds after it: down by <paramref name="depth"/> in 20 ms,
        /// held 0.1 s, back over 0.45 s. The blades cut through; the music never pumps for long.
        /// </summary>
        public static float HitDuck(float t, float depth = 0.32f)
        {
            if (t < 0f) return 1f;
            float floor = 1f - depth;
            if (t < 0.02f) return Mathf.Lerp(1f, floor, t / 0.02f);
            t -= 0.12f;
            if (t < 0f) return floor;
            if (t < 0.45f) return Mathf.Lerp(floor, 1f, Mathf.SmoothStep(0f, 1f, t / 0.45f));
            return 1f;
        }

        /// <summary>The music's level under a voice: a fight's bark drops it by half (-6 dB); the dialogue arrangement, already quiet, by a third.</summary>
        public static float VoiceDuck(MusicSection s, bool speaking) => !speaking ? 1f : s == MusicSection.Dialogue ? 0.68f : 0.5f;
    }
}
