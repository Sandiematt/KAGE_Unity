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

        static int _requiemBeat;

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
            Sounds[Cue(RingCue.Strike, RingTone.Gold)] = "boss_akari_ring_clang_mid";
            Sounds[Cue(RingCue.Strike, RingTone.Crimson)] = "boss_akari_ring_clang_heavy";
            Sounds[Cue(RingCue.Strike, RingTone.Pink)] = "boss_akari_ring_whip";
            Sounds[Cue(RingCue.Strike, RingTone.Purple)] = "boss_akari_purple_close";

            Sounds[Cue(RingCue.Snap, RingTone.Gold)] = "boss_akari_ring_clang_light";
            Sounds[Cue(RingCue.Snap, RingTone.Crimson)] = "boss_akari_ring_clang_heavy";
            Sounds[Cue(RingCue.Snap, RingTone.Pink)] = "boss_akari_ring_whip";
            Sounds[Cue(RingCue.Snap, RingTone.Purple)] = "boss_akari_purple_close";

            foreach (RingTone tone in System.Enum.GetValues(typeof(RingTone)))
            {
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
            Sounds[OrbitRise] = "boss_akari_ring_hold";
            Sounds[OrbitWave] = "boss_akari_ring_burst";
            Sounds[MaskDim] = "boss_akari_heart_gather";
            Sounds[MaskOn] = "boss_akari_ring_clang_light";
            Sounds[MaskWave] = "boss_akari_ring_burst";
            Sounds[JudgmentRise] = "boss_akari_heart_gather";
            Sounds[JudgmentHalo] = "boss_akari_ring_hold";
            Sounds[JudgmentWave] = "boss_akari_ring_burst";
            Sounds[BeatMark] = "boss_akari_tell_gold";
            Sounds[LastGather] = "boss_akari_heart_gather";
            Sounds[LastBell] = RequiemLastBellKey;
            Sounds[Shatter] = "boss_akari_prison_shatter";

            // BeatStrike plays with rising pitch across beats 1..9 instead of a fixed bank entry.
            EffectCues.Played += OnCuePlayed;
        }

        static void OnCuePlayed(string cueId, Vector2 pos, in CueArgs args)
        {
            if (cueId == JudgmentRise || cueId == JudgmentHalo || cueId == Spent || cueId == Shatter)
            {
                _requiemBeat = 0;
                return;
            }
            if (cueId != BeatStrike || args.muteSound || !Application.isPlaying || Vfx.I == null) return;
            if (args.owner != null && !args.owner.PresentsCombat) return;
            var audio = args.owner != null ? args.owner.CombatAudio : KageGame.I?.Audio;
            if (audio == null) return;
            int beat = AkariDirector.Peek(args.owner) is { } dir && dir.BeatNow >= 0 ? dir.BeatNow : _requiemBeat++;
            var cam = Camera.main;
            float pan = cam == null ? 0f : KageAudio.Pan(cam.WorldToViewportPoint(pos).x);
            if (beat < 9)
                audio.PlayKeyIn(RequiemBellKey, SfxCategory.Hud, 1f, RequiemPitch(beat), pan);
            else
                audio.PlayKeyIn(RequiemLastBellKey, SfxCategory.Hud, 1f, 1f, pan);
        }
    }
}
