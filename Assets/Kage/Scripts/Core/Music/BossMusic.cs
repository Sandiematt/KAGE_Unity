using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Plays a boss's adaptive score (<see cref="BossScore"/>) through its fight: one stereo source per section, a section chosen each frame
    /// by <see cref="MusicDirector"/> from the stage's state and the fight's events, and every change landed on the playing section's next beat
    /// or bar with equal-power fades. A combat loop that gives way to a scene or an ultimate is paused, not stopped, so when the fight comes
    /// back it picks up the phrase where it left off and rebuilds rather than starting over.
    /// <para>
    /// The music keeps out of the fight's way: it drops by half under a spoken line (<see cref="StoryVoice.Speaking"/>), dips for a moment on a
    /// parry, clash, counter, guard break or perfect dodge, lowers under the pause menu, and turns the stage's wind-and-taiko ambience down while
    /// it plays (<see cref="KageAudio.MusicBed"/>), so two drum patterns never fight. A section whose clip isn't there yet is silent.
    /// Everything runs on the audio clock, so hit-stop and slow motion never stretch a fade.
    /// </para>
    /// </summary>
    public sealed class BossMusic : MonoBehaviour
    {
        /// <summary>The Music setting as a source volume (<see cref="GameFlow.Loudness"/>), 0 = off.</summary>
        public static float Volume = 1f;
        /// <summary>The score's level at full Music, as the menu theme's.</summary>
        public const float BaseLevel = 0.55f;
        /// <summary>The level under the pause menu.</summary>
        public const float PausedLevel = 0.35f;
        /// <summary>The stage ambience's level while the score plays.</summary>
        public const float AmbienceUnderMusic = 0.25f;

        sealed class Track
        {
            public MusicSection section;
            public AudioSource source;
            public bool hasClip, started, paused;
            /// <summary>The dsp time the track started or was resumed (a one-shot has ended once it isn't playing after this).</summary>
            public double startedAt;
            public float level, levelFrom, levelTo;
            public double fadeAt;
            public float fadeLen;
            public bool stopWhenSilent;
        }

        BossScore _score;
        Fighter _boss, _player;
        CombatEvents _events;
        KageAudio _audio;
        readonly Dictionary<MusicSection, Track> _tracks = new();

        MusicState _state;
        double _surgeUntil = -1, _hitAt = -10;
        float _voice = 1f, _pause = 1f, _bed = 1f;
        bool _paused;

        /// <summary>The section playing (or fading in) now.</summary>
        public MusicSection Current { get; private set; } = MusicSection.None;
        /// <summary>A change waiting for its beat or bar: its section, and when it lands (dsp time).</summary>
        public MusicSection Pending { get; private set; } = MusicSection.None;
        bool _hasPending;
        double _pendingAt, _changedAt;
        MusicTransition _pendingPlan;
        /// <summary>The section the stage asked for, before <see cref="BossScore.Resolve"/>: how a change is timed (an ultimate bursts in on the beat).</summary>
        MusicSection _asked = MusicSection.None, _pendingAsked = MusicSection.None;

        /// <summary>The score being played.</summary>
        public BossScore Score => _score;
        /// <summary>What the music reads off the stage, as it stands.</summary>
        public MusicState State => _state;

        static double Now => AudioSettings.dspTime;

        public static BossMusic Create(Transform parent, BossScore score, CombatEvents events, Fighter boss, Fighter player, KageAudio audio)
        {
            var go = new GameObject("BossMusic");
            go.transform.SetParent(parent, false);
            var m = go.AddComponent<BossMusic>();
            m._score = score;
            m._boss = boss;
            m._player = player;
            m._audio = audio;
            m._events = events;
            if (events != null) events.Published += m.OnEvent;
            if (score != null) foreach (var s in score.ClipSections) m.TrackOf(s);
            return m;
        }

        Track TrackOf(MusicSection s)
        {
            if (_tracks.TryGetValue(s, out var t)) return t;
            var go = new GameObject(s.ToString());
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = BossScore.Loops(s);
            src.spatialBlend = 0f;
            src.priority = 0;                   // the score is never the voice a burst of effects takes
            src.ignoreListenerPause = true;
            src.bypassReverbZones = true;
            src.volume = 0f;
            src.clip = _score != null ? Resources.Load<AudioClip>(_score.ClipPath(s)) : null;
            t = new Track { section = s, source = src, hasClip = src.clip != null };
            _tracks[s] = t;
            return t;
        }

        /// <summary>The stage's side of the state, each frame (<see cref="StageWorld"/>).</summary>
        public void SetStage(bool begun, bool fightBegun, bool sceneRunning, bool paused)
        {
            _state.begun = begun;
            _state.fightBegun = fightBegun;
            _state.sceneRunning = sceneRunning;
            _paused = paused;
        }

        /// <summary>Reads the fight's events: the boss's phase, its ultimates, the knock-outs and the blade-on-blade moments the music dips for.</summary>
        public void OnEvent(CombatEvent e)
        {
            switch (e.Type)
            {
                case CombatEventType.BossPhaseChanged:
                    if (_boss != null && e.Target == _boss) _state.phase = e.Index;
                    break;
                case CombatEventType.MoveStarted:
                    if (_boss != null && e.Source == _boss && _score != null && _score.IsSurge(e.MoveId)) _surgeUntil = Now + _score.surgeHold;
                    break;
                case CombatEventType.KnockedOut:
                    if (e.Target == null) break;
                    if (e.Target == _boss) _state.bossDown = true;
                    else if (e.Target == _player) _state.playerDown = true;
                    break;
                case CombatEventType.Parried:
                case CombatEventType.GuardBroken:
                    if (_audio == null) _hitAt = Now;
                    break;
                case CombatEventType.Clashed:
                case CombatEventType.Countered:
                case CombatEventType.PerfectDodged:
                    _hitAt = Now;
                    break;
            }
        }

        void Update()
        {
            if (_score == null) return;
            double now = Now;
            _state.surging = now < _surgeUntil;
            _state.introEnded = Ended(MusicSection.Intro);
            _state.defeatEnded = Ended(MusicSection.Defeat);

            var asked = MusicDirector.Choose(_score, _state);
            var want = _score.Resolve(asked);
            if (_hasPending && want == Pending) { /* already on its way */ }
            else if (_hasPending && want == Current) { CancelPending(); _asked = asked; }
            else if (want == Current) _asked = asked;                                  // e.g. the final phase on the climax that is playing
            else
            {
                if (_hasPending) CancelPending();
                if (MusicDirector.MayLeave(Current, want, (float)(now - _changedAt))) Schedule(asked, want, now);
            }
            if (_hasPending && now >= _pendingAt) Land(now);

            Mix(now);
        }

        /// <summary>True once a one-shot that was started has played to its end (or has no clip to play).</summary>
        bool Ended(MusicSection s)
        {
            if (!_tracks.TryGetValue(_score.Resolve(s), out var t) || !t.started) return false;
            if (!t.hasClip) return true;
            return !t.paused && !t.source.isPlaying && Now > t.startedAt + 0.1;
        }

        void Schedule(MusicSection asked, MusicSection to, double now)
        {
            var from = Current;
            var plan = MusicDirector.Plan(_asked, asked, _score.BarSeconds(from));
            double at = now;
            var playing = from != MusicSection.None ? _tracks[from] : null;
            if (plan.at != MusicQuantize.Now && playing != null && playing.hasClip && playing.source.isPlaying)
            {
                var clip = playing.source.clip;
                float pos = clip.frequency > 0 ? playing.source.timeSamples / (float)clip.frequency : playing.source.time;
                float step = plan.at == MusicQuantize.Bar ? _score.BarSeconds(from) : _score.BeatSeconds(from);
                at = now + MusicDirector.UntilNext(pos, step, _score.DownbeatOf(from));
            }
            Pending = to;
            _pendingAsked = asked;
            _pendingAt = at;
            _pendingPlan = plan;
            _hasPending = true;
            // a fresh start is sample-exact on the grid; a paused loop resumes in Land, within a frame of it
            if (to != MusicSection.None)
            {
                var t = _tracks[to];
                if (t.hasClip && !t.paused && !t.source.isPlaying && !(t.started && !BossScore.Loops(to)))
                {
                    t.source.timeSamples = 0;
                    t.source.PlayScheduled(System.Math.Max(now + 0.02, at - _score.DownbeatOf(to)));
                    t.started = true;
                    t.startedAt = at;
                }
            }
        }

        void CancelPending()
        {
            if (!_hasPending) return;
            _hasPending = false;
            var t = _tracks.TryGetValue(Pending, out var p) ? p : null;
            if (t != null && t.level <= 0f && !t.paused && Pending != Current)
            {
                t.source.Stop();                // a scheduled start that never got its moment
                t.started = false;
            }
            Pending = MusicSection.None;
        }

        void Land(double now)
        {
            _hasPending = false;
            var to = Pending;
            var plan = _pendingPlan;
            Pending = MusicSection.None;
            bool reset = to == MusicSection.Defeat || to == MusicSection.None;
            foreach (var t in _tracks.Values)
            {
                if (t.section == to) continue;
                // a combat loop or the dialogue loop pauses where it is (it resumes mid-phrase); one-shots, and everything once the fight is over, stop
                FadeTo(t, 0f, plan.fadeOut, now, stop: reset || !BossScore.Loops(t.section));
            }
            if (to != MusicSection.None)
            {
                var t = _tracks[to];
                if (t.paused) { t.source.UnPause(); t.paused = false; t.startedAt = now; }
                else if (t.hasClip && !t.source.isPlaying && !t.started)
                {
                    t.source.Play();
                    t.started = true;
                    t.startedAt = now;
                }
                if (!t.started) { t.started = true; t.startedAt = now; }      // no clip: it counts as played (a one-shot then ends at once)
                FadeTo(t, 1f, plan.fadeIn, now, stop: false);
            }
            Current = to;
            _asked = _pendingAsked;
            _changedAt = now;
        }

        static void FadeTo(Track t, float level, float seconds, double now, bool stop)
        {
            t.levelFrom = t.level;
            t.levelTo = level;
            t.fadeAt = now;
            t.fadeLen = Mathf.Max(0f, seconds);
            t.stopWhenSilent = level <= 0f && stop;
        }

        void Mix(double now)
        {
            float dt = Time.unscaledDeltaTime;
            bool speaking = StoryVoice.Speaking;
            _voice = Approach(_voice, MusicDirector.VoiceDuck(Current, speaking), speaking ? 0.12f : 0.7f, dt);
            _pause = Approach(_pause, _paused ? PausedLevel : 1f, 0.25f, dt);
            float hit = MusicDirector.HitDuck((float)(now - _hitAt));
            if (_audio != null) hit = Mathf.Min(hit, Mathf.Min(_audio.ContactDuck, _audio.HushMusic));
            float master = Volume * BaseLevel * _voice * _pause * hit;

            bool audible = false;
            foreach (var t in _tracks.Values)
            {
                float u = t.fadeLen <= 0f ? 1f : Mathf.Clamp01((float)((now - t.fadeAt) / t.fadeLen));
                t.level = Mathf.Lerp(t.levelFrom, t.levelTo, u);
                if (u >= 1f && t.levelTo <= 0f && (t.source.isPlaying || t.paused))
                {
                    if (t.stopWhenSilent)
                    {
                        t.source.Stop();
                        t.paused = false;
                        if (BossScore.Loops(t.section)) t.started = false;          // a stopped loop starts from its top next time; a one-shot stays played
                    }
                    else if (!t.paused && t.source.isPlaying) { t.source.Pause(); t.paused = true; }
                }
                t.source.volume = master * _score.GainOf(t.section) * MusicDirector.FadeGain(t.level);
                if (t.hasClip && t.level > 0.05f) audible = true;
            }

            // the stage's wind and taiko step back while the score plays
            _bed = Approach(_bed, audible && Volume > 0f ? AmbienceUnderMusic : 1f, 1.2f, dt);
            if (_audio != null) _audio.MusicBed = _bed;
        }

        /// <summary>Moves <paramref name="v"/> toward <paramref name="target"/>, about 63 % of the way each <paramref name="tau"/> seconds.</summary>
        static float Approach(float v, float target, float tau, float dt) =>
            tau <= 0f ? target : Mathf.Lerp(v, target, 1f - Mathf.Exp(-dt / tau));

        void OnDestroy()
        {
            if (_events != null) _events.Published -= OnEvent;
            if (_audio != null) _audio.MusicBed = 1f;
        }
    }
}
