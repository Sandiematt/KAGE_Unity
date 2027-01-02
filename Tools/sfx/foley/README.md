# KAGE foley

The game reads finished PCM WAVs from `Assets/Kage/Resources/Audio/SFX`. The 15 files in `plates/` are original stereo Sound generations. The rage arts add seeded NumPy and SciPy layers to edits of those takes. The 11 separately restored 44.1 kHz masters are validated in place. Six received gain-only peak trims. The baker never resynthesizes them.

## Reproduce the bank

Run from the repository root with Python, NumPy and SciPy. The checked-in renders used NumPy 2.5.3 and SciPy 1.18.1.

```powershell
python Tools/sfx/foley/bake.py --check
python Tools/sfx/foley/bake.py --out AudioReview/alternative
python Tools/sfx/foley/bake.py
python Tools/sfx/foley/preview.py
```

The check compares every render to disk, flags unmanaged WAVs and checks contact onsets. The default bake writes only changed files and preserves Unity GUIDs. Keep numbered variants contiguous, starting at `_01`. The previous scripts in `Tools/sfx/combat` and the legacy Arena editor bake target overlapping files and can overwrite the new bank.

## Akari and Takashi

Run `python Tools/sfx/combat/generate_all.py --polish` for the focused bake and append `--check` to compare. The full Foley bake applies the same pass. The original steel plate is still the source of the parry. `boss_mix.py` layers the contact and shapes each take before encoding. Perfect chimes, guard breaks and Susanoo impacts carry a short stereo side signal. The existing unsuffixed sword dive is take one of a three-clip pool.

Run `python Tools/sfx/combat/audit_mix.py` with FFmpeg on PATH. It scans both banks with 4x interpolation, checks full-clip crest and time to 75% peak on the contact set, and mixes four six-second sequences using the category levels and pool sizes in the shipped asset. These are nominal centre-panned estimates. They omit hitstop gaps, unrelated voices, device codecs and runtime scheduling. The Takashi scenes have no score in the current catalog. An optional `--limiter` command can process raw stereo float blocks at 48 kHz for normal and 3x overload checks.

## Corrupted Rem

`corrupted_rem.py` holds all of his `boss_rem_*` keys. `python Tools/sfx/foley/bake.py --rem` bakes only them, in about 13 seconds, and `--rem --check` compares them and flags WAVs of his that have no recipe. Steel has a second, thin ring at 46 ms. The claw and its warning have no pitch. What he has borrowed is made of its first owner's material.

- `boss_rem_blink_freeze` is the chime of Blink Cancel, which the player parries by. It is one take, in `KageAudio`'s `Steady` set, with strokes at 2093 and 3139.5 Hz. `boss_rem_steel` leaves those two bands out. Keep them free in whatever else can sound on frames 14 to 24 of that move.
- `boss_rem_scar_shard` is one take too. The game plays it at 1, 1.2 and 1.5 (`RemAbilities.ShardNote`).
- Where two of his cues fall on one frame, `Vfx.RmHushed` says which is quiet. A cue that never sounds has `null` for a sound where it is registered.

## Edit a sound

Find the key in `bake.py`. Each cue has a folder, key, variant count, target sample peak in dBFS and a list of layers. The layer controls in order are the source cut, relative dB, playback rate, delay in ms, lower and upper filter frequencies in Hz, maximum length in ms and optional peak position in ms. Negative rates reverse the cut. `CUTS` holds the source windows in ms. Use mono for positioned spots and preserve the short stereo exceptions in SfxImportSettings.

- Weight and body come from filtered stomps at 45–150 Hz and close impacts at 200–600 Hz. The dry crack occupies 1.5–4 kHz. Chain and debris supply the 7.2–18 kHz air layer.
- Ordinary tells use the visual tell frame, with different ticks for light, heavy and unguardable attacks. Boss moves keep their authored cues. At 60 Hz the light and heavy air passes start two and four frames before the active window, adjusted for playback speed. The strike itself follows resolution, including armour, chip and posture breaks.
- The existing combo counter raises intensity and pitch through seven hits. Hits three and six can add an edge accent. Armour, criticals and counters take precedence.
- `AudioMix.asset` sets category levels, voice limits, priorities and cooldowns. `KageAudio` also suppresses the same key within 30 ms. Hit-stop dips movement, swings and ambience. The listener limiter links stereo channels with an instantaneous attack, 85 ms release and 0.84 sample ceiling.
- The old `amb_wind_taiko_loop` key now holds a crossfaded courtyard wind loop. The music and dialogue recordings are separate.

## Boss and feedback cues

- Raikon's first phase uses dry steel, air, grit and stone. The scabbard click, high blade ring and sustained grind come from `tachi.wav`. The low aura warning and the vacuum before Final Overload use `voltage.wav`. The blockable steel glint rings near 1.8 kHz, the unguardable eye near 4.6 kHz and the unblockable aura near 106 Hz.
- A visible storm blade replaces the normal swing on its lead frame. The whistle, wheel, vacuum blade and Overload pull carry their own passes. The first drag cue at frame 18 covers the scrape through frame 35. The decoy pops at its hazard position. Gale Sever's residue sounds once when laid.
- Raikon's bolt uses a dry snap at the flash, a filtered storm front and a receding roll. Tempest Cage uses one paired crack at the centre. Ascension has four branches at frames 8, 12, 16 and 20 after the burst. Final Overload has five at frames 11, 15, 19, 23 and 27 after release. Keep both sequences at unity pitch to match `StormFall`.
- Use `MoveDef.Accent` for an Act II effect that should sound alongside normal attack warnings. Use `Cue` for a move with its own warning, and `Cue(..., sound: false)` for a silent visual beat. A hazard or projectile plays its own sound at its position.
- Tsugumi?s vials and glass quills give way to a wider wing burst. Sayo?s steel click and wood tap keep her count. Utsushi?s second gesture trails the first by about 80 ms. Kasane?s chain locks on a confirmed catch and falls slack on the wrap.
- A rising steel accent marks a successful action. The lower descending pair signals a refusal, a counter against the player or a broken player guard. Menu hover remains silent.

## Listen

### Rage arts

```powershell
python Tools/sfx/foley/bake.py --rage-arts
python Tools/sfx/foley/bake.py --rage-arts --check
python Tools/sfx/foley/preview.py --rage-arts
python Tools/sfx/foley/preview.py --rage-arts --kill
```

The scoped bake writes the 180 keys in `rage_arts.py` (226 mono 48 kHz clips), 107 of them (124 clips) for the nine arts of Act III's weapons. It leaves the original masters and the two older Requiem recipes alone. A temporary file ending in `~` is closed before the baker replaces a WAV, so the editor can import complete files as they appear. Use the full `--check` above to include the rest of the bank.

Each preview goes to `AudioReview/RageArts-<Name>.wav`. The knockout pass adds `-Kill` before the extension. The reels play the common freeze at frame 0, the art's centred Attack voices and, for a kill, the game's KO cue. They cycle variants in order, use the authored intensities, pitches and trims at full SFX volume, and apply the listener limiter. Hit-stop and slow motion delay subsequent triggers while the playing clips run at normal speed. The Earthsplitter waves assume a foe close to the impact. These are isolated effects without stage ambience, music or other fighters. Update the event lists in `preview.py` alongside changes to the art classes.

The table gives new key suffixes and fight frames at 60 Hz. For example, `line` under `art_shizuka_` means `art_shizuka_line`. The file names use the first column.

| Name | Prefix | New cues and trigger frames |
| --- | --- | --- |
| SilentMoon | `art_shizuka_` | hush 22, line 88, cut 104/111/117/122/127/131/135/139, flick 148, slide 158, click 196, release 202 |
| HellSplitter | `art_onikiri_` | furnace 6, jolt 12/28/44, leap 60, molten 76, plunge 93, split 104, slag 106, columns 118/130/142, wrench 156, burst 168, crust 202 |
| RisingWaterDragon | `art_mizuchi_` | surge 4, wind 10, roar 60, bite 64, coil 76/87/98/108/117, climb 122, dive 155, crash 166, drain 190 |
| ReapersRequiem | `art_requiem_` | rise 31/38/45, bind 81/86/91, taut 96, ash 120/140/161, gather 168, leap 182, scythes 192, eclipse 209 |
| Earthsplitter | `art_earth_` | thud 8, strain 16, slab 28/44/60/76, leap 108, plunge 142, wrench 188, whirl 216, columns and depth 271 |
| CrimsonMoon | `art_kagetsu_` | guard 14, draw 21, stroke 27/44, slide 54, click 68/150, breath 74, lunge 90, moon 96 |
| ThousandSwallows | `art_tsubame_` | ground 4/13/22, arc 6/12/16/20/24/28, strike 32/41/50/59/68/77, static 99, cross 104 |
| HeavenlyWheel | `art_nichirin_` | plant 16, spokes 20, rip 48, launch 68, braid 90/110/126/140, pass and turn 96/116/132/146, zenith 168, vault 216, breath 242, dive 255, hub 263, slam and pillar 267, eclipse 267 on a kill, sunset 293 |
| IronGate | `art_kannuki_` | plant 7, shut 18, jab 46, elbow 62, drive 78, spring 94, break 104 |
| LarksTurn | `art_hibari_` | step 6, bite 18, pass 29/50/65, first 42, second 58, third 72, taut 89, bell 102 |
| OniBulwark | `art_tetsugan_` | plant 6, clamp 18, shove 44, drive 58, wall 74, wind 98, break 108, rubble 132 |
| NightProwl | `art_yamaneko_` | creep 4, launch 24, dark 36, dart 48/76/102, rip 64/92/116, gaze 139, plunge 156, slam 170, shut 170 |
| HundredLanterns | `art_shiranui_` | kindle 5, whirl 17/39/61/83, strike 26/48/70/92/102, lantern 26/48/70/92/102, hush 109, dart 122, crown 127, surge 145, pin 156, domino 160, lotus 178, snuff 192, spark 220 |
| BoarsSnare | `art_kurokiba_` | rouse 13, lash 22, trap 28, drag 50, haul 74, rise 98, leap 117, wedge 142, deck 148, wake 164, tusk 180, cool 212 |
| TotalEclipse | `art_nisshoku_` | raise 6, hook 30, haul 46, flare 58, launch 86, bounce 112, wane 126, flip 130, wheel 144, wax 154, leap 179, dive 206, deck 212, click 222/229/236, turn 238, totality 252, corona 252, shutter 252 on a kill |
| StormSovereign | `art_ryujin_` | slide 3, haul 26, prongs 32, under 62, fork 84, catch 88, rain 88, awake 107, jaws 124, rungs 124/150/176, lever 214, floor 226, back 228, part 240, drive 252, claim 258, pillars 258, split 258 on a kill |
| SeveredHorizon | `art_tenkai_` | raise 8, breach 34, tear 34, lunge 82, pierce 86, swallow 96, orbit 105, rails 126/158/186, widen 126/158/186, return 245, shears 256, sever 268, cleft 268 on a kill, point 282 |

- The Requiem retains dark at 0, chains at 75, clone cuts at 110/130/151 and the finisher at 209. The eclipse folds inward over the first 17.5 real frames after the guillotine.
- Earthsplitter plays the 66-frame rise once at 16. The four short slab cracks clear the hold at 88. The original smash and screen crack land at 159, waves at 172/188, then the smash again at 271 with screen shatter on a kill.
- The wheel lights twelve bronze modes two frames apart from 20 through 42. One uninterrupted wind-up avoids the same-key guard. The zenith includes nine frames of hit-stop before the wheel stops at 196. The knockout eclipse is a second tail triggered on the slam, with its burst exactly 58 real frames later. Keep the pitch of these cues at unity.

### Bosses and combat

Run `python Tools/sfx/foley/preview.py --raikon` for `AudioReview/Raikon.wav`. Add `--before AudioReview/Raikon-source` to use a local snapshot of the previous `boss_raikon_*.wav` files and write `AudioReview/Raikon-before-after.wav`. The second pass starts at 20 seconds. Each pass uses the same selected beats, nominal levels and fixed stereo positions.

| Seconds into each pass | Sounds |
| --- | --- |
| 0–2.8 | Both steel variants, eye, aura |
| 2.8–5.7 | Kesa-Giri and Sheathe Cross |
| 5.7–9.1 | Storm Kindling and Thunder Step |
| 9.1–12.7 | Ascension, Gale Sever and the Ascendant Rush kick |
| 12.7–16.1 | Fulmination Drag, Afterimage Feint and Zenith Guillotine |
| 16.1–20 | Final Overload pull, release and finisher |

`AudioReview/Kage-foley.wav` is a 15-second offline cue sequence with nominal gains and stereo positions. It includes a dash and chip block, parry, armour, guard break, six-hit string, chain clash, perfect deflect, unarmed attacks and a stomp. It excludes music, dialogue and random runtime variation. The Unity playback tests cover voice assignment, hit-stop, mute, priority and limiter installation.

`AudioReview/Kage-storm-and-Act-II.wav` is the 24-second boss and feedback preview. It starts with Raikon, then Tsugumi at 9 s, Sayo at 11.4 s, Utsushi at 13.7 s, Kasane at 16.2 s and action feedback at 19.3 s. Both previews use the game clips at fixed example positions and gains.

`arena_gadgets.py` holds the bomb and the flamethrower of the arenas: `arena_bomb_arm`, `arena_bomb_tick`, `arena_bomb_blast`, `arena_flame_spark` and `arena_flame_jet`. The tick is played faster and higher as the clock runs down (`ArenaThings.Gadgets.cs`), so there is one of it.
