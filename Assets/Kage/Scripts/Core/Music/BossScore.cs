using System.Collections.Generic;

namespace Kage
{
    /// <summary>
    /// The sections of a boss's score (<see cref="BossScore"/>). Each is one clip under Resources/Audio/Music/&lt;boss&gt;/, named by the
    /// section in lower case. All the sections of a boss come from one composition (Tools/music), so they share its key, tempo and players.
    /// </summary>
    public enum MusicSection
    {
        /// <summary>Nothing plays (before the stage begins, after the player falls, once the defeat cue has ended with no scene left).</summary>
        None,
        /// <summary>The way in: the title card and the scene before the fight. One-shot: it builds, and the dialogue loop carries on if it ends first.</summary>
        Intro,
        /// <summary>The first phase's combat loop: the boss's motif stated plainly.</summary>
        Combat,
        /// <summary>The middle phases' loop: the same motif with more percussion and orchestra.</summary>
        Intense,
        /// <summary>The last phase before the peak: the motif desperate and driving.</summary>
        Final,
        /// <summary>The peak: an ultimate attack while it lasts, and the whole of the boss's last phase.</summary>
        Ultimate,
        /// <summary>A story scene inside the fight: the motif slow, quiet and bare, under the voices.</summary>
        Dialogue,
        /// <summary>The boss is beaten. One-shot: the motif's lament.</summary>
        Defeat,
    }

    /// <summary>
    /// One boss's adaptive score: where its clips live, its tempo grid (sections change on its beats and bars), which section each of its
    /// phases plays, and which of its moves are ultimates that lift the music to <see cref="MusicSection.Ultimate"/> while they run.
    /// Played by <see cref="BossMusic"/>, chosen by <see cref="MusicDirector"/>.
    /// </summary>
    public sealed class BossScore
    {
        /// <summary>The boss's <see cref="BossDef.id"/> ("raikon", "akari").</summary>
        public string bossId;
        /// <summary>Resources folder of the clips ("Audio/Music/raikon").</summary>
        public string folder;
        /// <summary>The composition's tempo and metre: a transition waits for the next beat or bar of the section that is playing.</summary>
        public float bpm = 90f;
        public int beatsPerBar = 4;
        /// <summary>A section's own tempo, where the clip's grid differs from <see cref="bpm"/> (measured by Tools/music/finish.py).</summary>
        public Dictionary<MusicSection, float> sectionBpm = new();
        /// <summary>Seconds from a clip's start to its first downbeat, where it isn't 0.</summary>
        public Dictionary<MusicSection, float> downbeat = new();
        /// <summary>The section each boss phase plays, by phase index; a later phase than the table has plays the last entry.</summary>
        public MusicSection[] phaseSections = { MusicSection.Combat };
        /// <summary>Move ids (matched as a case-insensitive part of the boss's started move) that lift the music to the peak.</summary>
        public string[] surgeMoves = new string[0];
        /// <summary>How long the peak lasts after an ultimate starts, in seconds (it is held while another one starts).</summary>
        public float surgeHold = 10f;
        /// <summary>Each section's level against the score (the dialogue arrangement sits well under the voices).</summary>
        public Dictionary<MusicSection, float> gain = new();
        /// <summary>
        /// Sections that play another section's clip (2026-12-21: each boss has one 2-minute composition, so its climax serves the final phase and
        /// the peak as well as the middle phases). The music treats them as that section: going between two that share a clip changes nothing.
        /// </summary>
        public Dictionary<MusicSection, MusicSection> clipOf = new();

        /// <summary>The section whose clip <paramref name="s"/> plays (itself unless <see cref="clipOf"/> names another).</summary>
        public MusicSection Resolve(MusicSection s) => clipOf.TryGetValue(s, out var c) ? c : s;

        /// <summary>The sections with a clip of their own, one audio source each.</summary>
        public IEnumerable<MusicSection> ClipSections
        {
            get { foreach (var s in All) if (Resolve(s) == s) yield return s; }
        }

        public float BpmOf(MusicSection s) => sectionBpm.TryGetValue(s, out var b) && b > 0f ? b : bpm;
        public float BeatSeconds(MusicSection s) => 60f / UnityEngine.Mathf.Max(1f, BpmOf(s));
        public float BarSeconds(MusicSection s) => BeatSeconds(s) * UnityEngine.Mathf.Max(1, beatsPerBar);
        public float DownbeatOf(MusicSection s) => downbeat.TryGetValue(s, out var d) ? d : 0f;
        public float GainOf(MusicSection s) => gain.TryGetValue(s, out var g) ? g : 1f;

        /// <summary>The clip's Resources path: the folder and the section's name in lower case.</summary>
        public string ClipPath(MusicSection s) => folder + "/" + s.ToString().ToLowerInvariant();

        /// <summary>Combat, peak and dialogue sections loop; the intro and the defeat play once.</summary>
        public static bool Loops(MusicSection s) =>
            s == MusicSection.Combat || s == MusicSection.Intense || s == MusicSection.Final || s == MusicSection.Ultimate || s == MusicSection.Dialogue;

        /// <summary>The section phase <paramref name="phase"/> plays.</summary>
        public MusicSection PhaseSection(int phase)
        {
            if (phaseSections == null || phaseSections.Length == 0) return MusicSection.Combat;
            return phaseSections[UnityEngine.Mathf.Clamp(phase, 0, phaseSections.Length - 1)];
        }

        /// <summary>True when the boss starting <paramref name="moveId"/> lifts the music to the peak.</summary>
        public bool IsSurge(string moveId)
        {
            if (string.IsNullOrEmpty(moveId) || surgeMoves == null) return false;
            foreach (var key in surgeMoves)
                if (!string.IsNullOrEmpty(key) && moveId.IndexOf(key, System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        /// <summary>The sections a score is made of, in the order Tools/music composes them.</summary>
        public static readonly MusicSection[] All =
        {
            MusicSection.Intro, MusicSection.Combat, MusicSection.Intense, MusicSection.Final, MusicSection.Ultimate, MusicSection.Dialogue, MusicSection.Defeat,
        };
    }

    /// <summary>The bosses that have a score of their own. A boss without one fights to the stage's ambience, as before.</summary>
    public static class BossScores
    {
        static Dictionary<string, BossScore> _all;

        /// <summary>The score for <paramref name="bossId"/>, or null.</summary>
        public static BossScore For(string bossId)
        {
            if (string.IsNullOrEmpty(bossId)) return null;
            _all ??= Build();
            return _all.TryGetValue(HollowEchoes.Original(bossId), out var s) ? s : null;
        }

        public static IEnumerable<BossScore> Every
        {
            get { _all ??= Build(); return _all.Values; }
        }

        static Dictionary<string, BossScore> Build()
        {
            var d = new Dictionary<string, BossScore>();
            foreach (var s in new[] { Raikon(), Akari() }) d[s.bossId] = s;
            return d;
        }

        /// <summary>
        /// "Echo of the Betrayed": taiko, dark strings, cello, shakuhachi, temple metal and deep bass, in D minor at 92.2 BPM (measured), one 2-minute
        /// ElevenLabs Music composition (Tools/music/prompts.md) cut by Tools/music/finish.py: a 22 s dark build, a 15-bar battle loop, a 15-bar
        /// thunderous climax loop, a 25 s quiet loop of the close and the opening, and the close as the lament.
        /// Pure Samurai states his motif; Storm Blade (80 %) brings the storm in; Lightning Ascendant (45 %) is the desperate drive; Final Overload
        /// (15 %) holds the thunderous peak to the end. His great storm strikes lift any earlier phase to the peak while they run; the phase-entry
        /// moves (Storm Kindling, Ascension) don't, so the music rebuilds into the new phase after its dialogue rather than jumping past it.
        /// </summary>
        static BossScore Raikon() => new()
        {
            bossId = "raikon",
            folder = "Audio/Music/raikon",
            bpm = 92.21f,
            phaseSections = new[] { MusicSection.Combat, MusicSection.Intense, MusicSection.Final, MusicSection.Ultimate },
            surgeMoves = new[] { "heavensVerdict", "zenithGuillotine", "thunderProcession", "tempestCage" },
            surgeHold = 10f,
            gain = new() { [MusicSection.Dialogue] = 0.8f, [MusicSection.Intro] = 0.9f },
            clipOf = OneComposition,
        };

        /// <summary>
        /// "Dance of the Crimson Blossoms": koto, shamisen, shakuhachi, solo violin, strings and taiko, in E minor at 108.2 BPM (measured), one 2-minute
        /// composition cut the same way: a 36 s intro in which the falling-petal koto turns into the dance, a 12-bar dance loop, an 18-bar petal-storm
        /// loop, a 21 s quiet koto loop, and the storm stilling as the lament.
        /// The Iron-Ring Duelist fights to her motif; the Crimson Orbit (80 %) quickens it; Hannya (40 %) turns it fierce. Tenfold Judgment (15 %) is the petal
        /// storm for as long as it runs, each part of it holding the peak, and so are the demon's cage and the heart of ten (her phase shifts are not: the new
        /// phase's own section rebuilds after its dialogue).
        /// </summary>
        static BossScore Akari() => new()
        {
            bossId = "akari",
            folder = "Audio/Music/akari",
            bpm = 108.17f,
            downbeat = new() { [MusicSection.Intro] = 0.565f },
            phaseSections = new[] { MusicSection.Combat, MusicSection.Intense, MusicSection.Final },
            surgeMoves = new[] { AkariFight.RequiemId, AkariFight.TenfoldJudgmentId, AkariFight.HannyasPrisonId, AkariFight.HeartOfTenId },
            surgeHold = 9f,
            gain = new() { [MusicSection.Dialogue] = 0.8f, [MusicSection.Intro] = 0.9f },
            clipOf = OneComposition,
        };

        /// <summary>
        /// A 2-minute composition cut four ways (Tools/music/finish.py): its opening (intro), its battle theme (combat), its climax (intense, also
        /// the final phase and the peak) and its quiet close, which leads back into the opening (dialogue loop; the lament is the close played once).
        /// </summary>
        static Dictionary<MusicSection, MusicSection> OneComposition => new()
        {
            [MusicSection.Final] = MusicSection.Intense,
            [MusicSection.Ultimate] = MusicSection.Intense,
        };
    }
}
