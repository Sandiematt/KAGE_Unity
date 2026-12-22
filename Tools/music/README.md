# Boss music

The adaptive scores for Raikon ("Echo of the Betrayed") and Akari ("Dance of the Crimson Blossoms"). The game side is
`Assets/Kage/Scripts/Core/Music/` (BossScore, MusicDirector, BossMusic); this folder makes the clips it plays.

## What is here

| Path | What |
| --- | --- |
| `prompts.md` | The exact ElevenLabs Music prompts and settings of the takes in use |
| `takes/` | The original takes, as downloaded (2:00, 48 kHz stereo, 192 kbps mp3) |
| `cuts.json` | Where each take is cut into the game's sections, in seconds |
| `finish.py` | Cuts, loops, levels and exports the sections; renders a full loop and a fight preview |
| `out/` | `<boss>_full_loop.ogg` (the whole piece as a loop), `<boss>_fight_preview.ogg` (a simulated fight), `<boss>_report.json` |
| `plans/` | The fuller plan: one ~5-minute composition per boss with seven sections. Not made yet; see below |

The game's clips land in `Assets/Kage/Resources/Audio/Music/<boss>/{intro,combat,intense,dialogue,defeat}.ogg`.

## How a take becomes the score

```
python -P Tools/music/finish.py            # both bosses
python -P Tools/music/finish.py akari      # one
```

1. Beat grid by librosa, seeded with the composed tempo (both takes held it: 92.21 and 108.17 BPM); downbeats are every fourth beat at
   the phase with the strongest low-end onsets.
2. Each cut in `cuts.json` snaps to the nearest downbeat (except in rubato quiet passages, and the dialogue spans, which are cut as written).
3. `combat` and `intense` become loops: the loop edges move only inward (at most two bars), the pair is chosen for alike spectra across the
   wrap and no bigger a level step than the music makes at its own downbeats, and a one-beat equal-power seam borrows the beat before the
   top or after the end, whichever matches the loop's level.
4. `dialogue` is the quiet close joined to the opening (the piece loops end to start), baked as a loop. `defeat` is the close played once.
5. One gain per boss puts the battle theme at -19 dBFS RMS; a look-ahead limiter holds peaks under -1 dBFS (Akari: at most 2.1 dB of
   reduction, Raikon: none).
6. Vorbis q7 for the game; Unity re-encodes at quality 0.8, stereo, compressed in memory (SfxImportSettings.Music).

Seam check used on 2026-12-21: each loop's wrap has the spectral change and level step of its own downbeats (scratch script, not kept).

## The two pieces and the game

Each piece is one 2-minute composition, so every section shares the key, tempo, players and motif. The fight uses five cuts of it:

| Game state | Section | Raikon | Akari |
| --- | --- | --- | --- |
| Title card, scene before the fight | intro (once) | 0:00-0:22 dark build | 0:00-0:36 petals, then the dance begins |
| First phase | combat (loop) | 0:23.5-1:02.6, 15 bars | 0:36.1-1:02.8, 12 bars |
| Later phases, ultimates, last phase | intense (loop; also final and ultimate) | 1:02.6-1:41.8, 15 bars | 1:05.0-1:45.0, 18 bars |
| Any scene once the fight is on | dialogue (loop) | close + opening, 25 s | close + opening, 21 s |
| Boss knocked out | defeat (once) | 1:44.4-2:00 | 1:45.0-2:00 |

## Credits and the fuller score

ElevenLabs Music v2.5 costs 7.5 credits a second (900 per 2-minute take). The Starter plan had ~3,400 left on 2026-12-21, so the owner
chose two 2-minute loopable pieces over the 5-minute plans. With more credits, `plans/<boss>.json` describe a ~5-minute composition per
boss with its own final, peak and lament sections; generate one, set `cuts.json` to its sections and drop the `clipOf` aliases in
BossScore.cs for the sections it adds.
