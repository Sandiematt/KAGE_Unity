# KAGE foley

The game reads finished mono WAVs from `Assets/Kage/Resources/Audio/SFX`. The 13 files in `plates/` are original stereo Sound generations. All layers are edits of those takes.

## Reproduce the bank

Run from the repository root with Python, NumPy and SciPy. The checked-in renders used NumPy 2.5.3 and SciPy 1.18.1.

```powershell
python Tools/sfx/foley/bake.py --check
python Tools/sfx/foley/bake.py --out AudioReview/alternative
python Tools/sfx/foley/bake.py
python Tools/sfx/foley/preview.py
```

The check compares every render to disk, flags unmanaged WAVs and checks contact onsets. The default bake writes only changed files and preserves Unity GUIDs. Keep numbered variants contiguous, starting at `_01`. The previous scripts in `Tools/sfx/combat` and the legacy Arena editor bake target overlapping files and can overwrite the new bank.

## Edit a sound

Find the key in `bake.py`. Each cue has a folder, key, variant count, target sample peak in dBFS and a list of layers. The layer controls in order are the source cut, relative dB, playback rate, delay in ms, lower and upper filter frequencies in Hz, maximum length in ms and optional peak position in ms. Negative rates reverse the cut. `CUTS` holds the source windows in ms. Keep files mono so Unity can pan each event from its screen position.

- Weight and body come from filtered stomps at 45–150 Hz and close impacts at 200–600 Hz. The dry crack occupies 1.5–4 kHz. Chain and debris supply the 7.2–18 kHz air layer.
- Ordinary tells use the visual tell frame, with different ticks for light, heavy and unguardable attacks. Boss moves keep their authored cues. At 60 Hz the light and heavy air passes start two and four frames before the active window, adjusted for playback speed. The strike itself follows resolution, including armour, chip and posture breaks.
- The existing combo counter raises intensity and pitch through seven hits. Hits three and six can add an edge accent. Armour, criticals and counters take precedence.
- `AudioMix.asset` sets category levels, voice limits, priorities and cooldowns. `KageAudio` also suppresses the same key within 30 ms. Hit-stop dips movement, swings and ambience. The listener limiter links stereo channels with an instantaneous attack, 85 ms release and 0.84 sample ceiling.
- The old `amb_wind_taiko_loop` key now holds a crossfaded courtyard wind loop. The music and dialogue recordings are separate.

## Listen

`AudioReview/Kage-foley.wav` is a 15-second offline cue sequence with nominal gains and stereo positions. It includes a dash and chip block, parry, armour, guard break, six-hit string, chain clash, perfect deflect, unarmed attacks and a stomp. It excludes music, dialogue and random runtime variation. The Unity playback tests cover voice assignment, hit-stop, mute, priority and limiter installation.
