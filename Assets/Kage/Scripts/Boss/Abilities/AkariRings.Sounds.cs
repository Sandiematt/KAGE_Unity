using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Maps Akari's ring cues to the baked combat bank keys and plays Tenfold Judgment's rising bell cadence
    /// (pitch 0.90 + 0.045 per beat for rings 1..9, then the deep breaking bell on the tenth).
    /// </summary>
    public static partial class AkariRings
    {
        public const string RequiemBellKey = "boss_akari_requiem_bell";
        public const string RequiemLastBellKey = "boss_akari_requiem_last";

        public const string TailKey = "boss_akari_ring_tail";

        /// <summary>Pitch for zero-based beat <paramref name="beat"/> of Tenfold Judgment (0..8).</summary>
        public static float RequiemPitch(int beat) => 0.90f + 0.045f * Mathf.Clamp(beat, 0, 8);

        static AkariRings()
        {
            // Tells, by tone.
            Sounds[Cue(RingCue.Tell, RingTone.Gold)] = "boss_akari_tell_gold";
            Sounds[Cue(RingCue.Tell, RingTone.Crimson)] = "boss_akari_tell_crimson";
            Sounds[Cue(RingCue.Tell, RingTone.Pink)] = "boss_akari_tell_gold";
            Sounds[Cue(RingCue.Tell, RingTone.Purple)] = "boss_akari_purple_plant";

            // Strikes, snaps, flights and returns.
            foreach (RingTone tone in System.Enum.GetValues(typeof(RingTone)))
            {
                // A missed punch has a sleeve and bracelets, never the confirmed hit's clang.
                Sounds[Cue(RingCue.Strike, tone)] = "boss_akari_wrist";
                Sounds[Cue(RingCue.Snap, tone)] = "boss_akari_ring_whip";
                Sounds[Cue(RingCue.Flight, tone)] = "boss_akari_ring_whip";
                Sounds[Cue(RingCue.Turn, tone)] = "boss_akari_ring_clang_light";
                Sounds[Cue(RingCue.Catch, tone)] = "boss_akari_ring_return";
                Sounds[Cue(RingCue.Chain, tone)] = "boss_akari_ring_whip";
                Sounds[Cue(RingCue.Saw, tone)] = "boss_akari_ring_saw";
                Sounds[Cue(RingCue.Wave, tone)] = "boss_akari_ring_wave";
                Sounds[Cue(RingCue.Plant, tone)] = "boss_akari_purple_plant";
                Sounds[Cue(RingCue.Release, tone)] = "boss_akari_purple_close";
                Sounds[Cue(RingCue.Burst, tone)] = "boss_akari_ring_burst";
                Sounds[Cue(RingCue.Step, tone)] = "boss_akari_ring_step";
                Sounds[Cue(RingCue.Floor, tone)] = "boss_akari_ivory_floor";
                Sounds[Cue(RingCue.Guard, tone)] = "boss_akari_ring_clang_light";
                Sounds[Cue(RingCue.Parry, tone)] = "boss_akari_blade_catch";
            }

            Sounds[Cue(RingCue.Hit, RingTone.Gold)] = "boss_akari_ring_clang_mid";
            Sounds[Cue(RingCue.Hit, RingTone.Crimson)] = "boss_akari_ring_clang_heavy";
            Sounds[Cue(RingCue.Hit, RingTone.Pink)] = "boss_akari_ring_clang_light";
            Sounds[Cue(RingCue.Hit, RingTone.Purple)] = "boss_akari_ring_clang_mid";
            Sounds[Cue(RingCue.Mark, RingTone.Crimson)] = "boss_akari_tell_crimson";

            // Set pieces.
            Sounds[BridgeHold] = "boss_akari_ring_hold";
            Sounds[BridgeLock] = "boss_akari_blade_catch";
            Sounds[ReversalHold] = "boss_akari_ring_hold";
            Sounds[ReversalLock] = "boss_akari_blade_catch";
            Sounds[ReversalKick] = "boss_akari_ring_burst";
            Sounds[LockPour] = "boss_akari_ring_whip";
            Sounds[LockBreak] = "boss_akari_prison_shatter";
            Sounds[PrisonCast] = "boss_akari_purple_plant";
            Sounds[PrisonCage] = "boss_akari_prison_lock";
            Sounds[PrisonPulse] = "boss_akari_purple_close";
            Sounds[PrisonBreak] = "boss_akari_prison_shatter";
            Sounds[PrisonEnd] = "boss_akari_ring_return";
            Sounds[HeartGather] = "boss_akari_heart_gather";
            Sounds[HeartBlast] = "boss_akari_heart_open";
            Sounds[StarRise] = "boss_akari_ring_step";
            Sounds[StarFall] = "boss_akari_ring_burst";
            Sounds[BlitzPass] = "boss_akari_ring_whip";
            Sounds[Leap] = "boss_akari_wrist";
            Sounds[Land] = Sounds[Spent] = "boss_akari_ring_step";
            Sounds[OrbitRise] = "boss_akari_ring_hold";
            Sounds[OrbitWave] = "boss_akari_ring_burst";
            Sounds[MaskDim] = "boss_akari_heart_gather";
            Sounds[MaskOn] = "boss_akari_ring_clang_light";
            Sounds[MaskWave] = "boss_akari_ring_burst";
            Sounds[JudgmentRise] = "boss_akari_heart_gather";
            Sounds[JudgmentHalo] = "boss_akari_ring_hold";
            Sounds[JudgmentWave] = "boss_akari_ring_burst";
            Sounds[BeatMark] = "boss_akari_tell_gold";
            Sounds[BeatStrike] = RequiemBellKey;
            Sounds[LastGather] = "boss_akari_heart_gather";
            Sounds[LastBell] = RequiemLastBellKey;
            Sounds[Shatter] = "boss_akari_prison_shatter";

        }

        internal static void LockPass(Fighter owner, Vector2 at, float speed) =>
            owner.CombatAudio?.PlayAt(at, "boss_akari_ring_whip", intensity: .82f,
                pitch: Mathf.Lerp(.93f, 1.16f, Mathf.InverseLerp(5f, 26f, speed)));

        /// <summary>World metres from Kage. Keep warnings intelligible even across the arena.</summary>
        public static float DistanceGain(float metres, bool warning) =>
            Mathf.Lerp(1f, warning ? .86f : .48f, Mathf.InverseLerp(1.5f, 9f, metres));

        /// <summary>Dry in the duel. The orbit and the mask bring out a second, darker resonance.</summary>
        public static float TailGain(int phase, float force) =>
            Mathf.Clamp01(.33f * phase + .34f * force);

        // Runs inside the registered animation/contact cue, so the presentation, mute and
        // hit-stop rules are identical for picture and sound. No delayed gameplay callbacks.
        static void PlaySound(string id, Vector2 pos, in CueArgs args, RingCue? moment = null)
        {
            if (args.muteSound || !KageAudio.SfxOn || !Sounds.TryGetValue(id, out string key)) return;
            var owner = args.owner;
            var audio = owner != null ? owner.CombatAudio : KageGame.I?.Audio;
            if (audio == null) return;
            // Judgment spawns a stationary ring on BeatMark. Only the mark sounds until the toll.
            bool judgment = AkariFight.InRequiem(owner);
            if (judgment && moment == RingCue.Flight) return;

            var w = args.window;
            bool heavy = w != null && (w.heavy || w.knockdown || w.launch);
            if (moment == RingCue.Hit && heavy && !judgment) key = "boss_akari_ring_clang_heavy";
            var bus = AudioMix.CategoryOf(key);
            bool warning = bus == SfxCategory.Tell || id == BeatStrike || id == LastBell;
            var foe = owner != null ? owner.opponent : null;
            float distance = foe == null ? 0f : Vector2.Distance(pos, foe.Pos + Vector2.up);
            float gain = DistanceGain(distance, warning);
            var cam = Camera.main;
            float pan = cam == null ? 0f : KageAudio.Pan(cam.WorldToViewportPoint(pos).x);
            int phase = AkariFight.PhaseOf(owner);
            float pitch = id == BeatStrike ? RequiemPitch(BeatOf(args)) : 1f;
            float force = Mathf.InverseLerp(4f, 10f, w?.hitstop ?? 4);
            bool contact = moment == RingCue.Hit;
            if (contact)
            {
                // Leave space for the underlying combat hit and for each judgment bell.
                gain *= judgment ? .42f : Mathf.Lerp(.72f, .94f, force);
                pitch -= .07f * force;
            }
            if (moment is RingCue.Strike or RingCue.Snap or RingCue.Chain or RingCue.Flight)
            {
                float speed = owner != null ? owner.PlaybackRate : 1f;
                pitch *= Mathf.Clamp(speed / 1.12f, .92f, 1.16f) * (heavy ? .92f : 1f);
            }
            if (moment == RingCue.Strike) gain *= Mathf.Lerp(1f, .52f, phase * .5f);
            if (moment == RingCue.Parry) gain *= .52f; // glass rim above the player's steel
            if (moment == RingCue.Guard) { gain *= .46f; pitch *= .72f; }
            if (id == JudgmentRise) pitch = 1.65f; // the shorter lift before Judgment
            if (id is MaskWave or JudgmentWave or OrbitWave) audio.EndVacuum();
            if (id == BeatMark) gain *= .68f;
            audio.PlayKeyIn(key, bus, gain, pitch, pan);

            if (judgment || (!contact && bus != SfxCategory.RingImpact)) return;
            float tail = TailGain(phase, contact ? force : 1f);
            if (tail > 0f)
                audio.PlayKeyIn(TailKey, SfxCategory.RingTail, gain * tail, 1f - .09f * phase, pan);
        }
    }
}
