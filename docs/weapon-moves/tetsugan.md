# Tetsugan, the basalt kanabo: the move sheet

The contract between Tetsugan's fight, its drawings and its effects (SAN-320). The fight is `Combat/Styles/TetsuganMoves.cs`, `TetsuganMoves.Fighter.cs` and `TetsuganStyle.cs`; the drawings are `Tools/kage_combat/characters/kage_tetsugan.py`, the model `kage_tetsugan_parts.py`, the sheets `Assets/Kage/Art/Sprites/KageTetsugan`. The effects (`VFX/Weapons/TetsuganFx.cs`) are another ticket: what they need is under [Cues](#cues-for-the-effects). Where this page and the code differ, the code is right.

**How it wins:** he checks a rush. His feet stay where they are, his first two swings stop with the stone across him, and whoever runs into it is thrown back out. The one blow that covers ground is the Shoulder Drive.

## The club in his hands

- **The model**, after `docs/reference/final-act-weapons/03-tetsugan.png`: an eight-sided club of basalt, widening to a flat cap, with lava in its cracks; two red lacquer bands with eight gold pyramids each; a gold collar and butt; crossed red braid on the grip; the face of an oni cut into the cap. The face shows when the cap turns to the camera, and that is what the brace does.
- **Grip:** the right hand by the butt, the left at the top of the wrap. The left is the lead hand: 0.90 m from it to the flat of the cap.
- **Stance:** upright and planted, the stone on his rear shoulder (127 degrees). It never touches the deck between blows. Onikiri is dragged and Iwakudaki hangs; this one is carried.
- **Guard:** across the chest, slanted up before his face.
- **What strikes:** the stone, from the collar (0.13 of the line) to the cap. On the Shoulder Drive only the cap (0.82 to 1). The short grip never hits, so the family's pommel blow is not his: Back + Kick is the boot instead.

## How to read the numbers

- **Frames** are the game's, 60 a second. "14 / 4 / 21" is startup, active and recovery; the first active frame has the startup's number.
- **Metres** are from the middle of his feet at that moment, straight ahead and up, on the skeleton, without the radius of the blow.
- **Gap** is how far the skeleton's hit point lies beyond the drawn one (`SpriteBridge.Gap`); a minus means that the drawing reaches further. "At most" is the largest distance, either way, on any single frame of the window. The limit is 0.45 m.
- **Exposure** is one of the clip's key drawings, counted from 0. Between them he is drawn 45 times a second.

## The blows

| Press | Move | Frames | Hits | Level | Damage | Lands (ahead, up) | Gap, at most | Steps |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Weapon | `tetsugan.check`<br>Butt Check | 14 / 4 / 21 (39) | 14–17 | Mid | 9 | 1.53, 1.57 | -0.01, 0.16 | planted |
| Weapon x2 | `tetsugan.sweep`<br>Rib Sweep | 13 / 5 / 25 (43) | 13–17 | Mid, heavy | 13 | 1.70, 1.00 | +0.06, 0.07 | planted |
| Weapon x3 | `tetsugan.drop`<br>Overhead Drop | 22 / 6 / 34 (62) | 22–27 | Overhead, knocks down | 22 | 1.73, 0.18 | 0.00, 0.04 | front foot steps, +0.07 in all |
| Forward + Weapon, a dash + Weapon or Punch | `tetsugan.drive`<br>Shoulder Drive | 16 / 6 / 24 (46) | 16–21 | Mid, knocks down | 15 | 1.78, 0.80 | +0.10, 0.15 | one long step through: +1.39 before it lands, +2.46 in all |
| Back + Weapon | `tetsugan.brace`<br>Stone Brace | 62, see the trait | none | – | – | – | – | planted |
| a rush into the brace | `tetsugan.shove`<br>Stone Shove | 5 / 4 / 24 (33) | 5–8 | Mid, heavy | 10 | 1.79, 1.37 | +0.04, 0.08 | planted |
| Down + Weapon | `tetsugan.barrel`<br>Low Barrel Roll | 14 / 5 / 26 (45) | 14–18 | Low, knocks down, hits a lying foe | 11 | 1.48, 0.13 | 0.00, 0.07 | planted |
| Up + Weapon | `tetsugan.heave`<br>Underhand Heave | 15 / 6 / 27 (48) | 15–20 | Mid, launches | 16 | 1.49, 1.24 | +0.03, 0.09 | leans back and in, -0.07 in all |
| Weapon in the air | `tetsugan.airDrop`<br>Two-Hand Drop | 11 / 22 / 13 (46) | 11–32 | Overhead, knocks down | 17 | 1.67, 0.62 | -0.07, 0.09 | his jump's |

Armour (he keeps going through a blow): drop 8–27, drive 6–21, brace 6–43, heave 6–18. The shove cannot be hit on frames 0–8. A next move may cut in from: check 20, sweep 24, shove 20; the heave can be followed by a jump from 24.

### Hands and boots

His own copies of the cleaver family's moves, so that Onikiri's stay as they are.

| Press | Move | Hits / length | Level | Damage | Lands | Gap, at most |
| --- | --- | --- | --- | --- | --- | --- |
| Punch | `cleaver.hack` | 10–15 / 28 | High | 9 | 1.60, 0.81 | -0.05, 0.17 |
| Forward + Punch | `cleaver.stepHack` | 10–15 / 33 | High | 9 | 1.61, 0.81 | -0.02, 0.26 |
| Punch x2 | `cleaver.hack2` | 10–16 / 31 | Mid | 10 | 1.53, 1.13 | +0.01, 0.40 |
| Down + Punch | `cleaver.lowHack` | 10–15 / 28 | Low | 8 | 1.42, 0.46 | -0.16, 0.17 |
| Down + Punch at a foe on the deck | `cleaver.hew` (drawn by the drop's clip) | 18–25 / 44 | Mid | 14 | 1.61, 0.21 | -0.13, 0.30 |
| Kick, Forward + Kick | `cleaver.kick`, `cleaver.pushKick` | 10–15 / 30, 32 | Mid | 8, 7 | 1.08, 0.92 | -0.03, 0.06 |
| Down + Kick | `cleaver.lowKick` | 11–16 / 35 | Low | 7 | 0.84, 0.05 | +0.07, 0.05 |
| Kick in the air | `cleaver.airKick` | 6–34 / 44 | Overhead | 9 | 0.70, 1.03 | -0.15, 0.18 |
| Punch in the air | `cleaver.airChop` | 10–17 / 36 | Overhead | 10 | 1.49, 1.06 | -0.18, 0.18 |

His own three kicks (Compass Heel, Returning Heel, Turning Side Kick) are drawn with the club in his right hand.

### Links

| After | Press | Comes |
| --- | --- | --- |
| check | Weapon / Kick | sweep / push kick |
| sweep | Weapon / Kick | drop / push kick |
| barrel | Weapon | heave: out from under him, then up |
| shove | Weapon | drive: after the foe it threw back |
| punch, step punch | Weapon | sweep |
| second punch | Punch or Weapon | drop |
| low punch | Weapon | heave |
| kick / Turning Side Kick | Weapon | drop / drive |

## The trait: Stone Brace

1. **A pause is a brace.** After the hit both of the first two swings bring the club level across him: check frames 21–32, sweep frames 25–36. That is in the swing itself. He need only stop pressing.
2. **Hold Weapon and he stays in it.** On check frame 25 or sweep frame 29 a held button takes him into `tetsugan.brace` at its frame 9, already level. Back + Weapon goes there directly.
3. **The brace** is set from frame 6. The left hand lets go of the haft and calls the foe on, three times. He holds it for as long as the button is down: until frame 26 at least, 43 at most.
4. **A rush earns the shove.** In those frames a foe who comes within 1.7 m sets off `tetsugan.shove` if he is dashing in, or running or striking his way in at 2.4 m/s or more (`Fighter.Rushes`). The shove is out in 5 frames, cannot be hit, and throws him 7.5 m/s back with 30 frames of stun.
5. **A foe who waits gets his opening.** Standing, walking slowly, blocking and striking on the spot set off nothing. The brace then ends in frames 44–62: 18 frames with no armour that nothing cuts short, not even his guard. Letting the button go early jumps to frame 44, so there is no way round them.

In code: the three `RushBrace` entries are in `TetsuganStyle`; `StyleBraceStep` (`Fighter.Style.Hooks.cs`) reads them each frame before any link. `StayBraced` and `LetBraceDown` are in `TetsuganMoves.Fighter.cs`.

## Cues for the effects

Nothing of its own is drawn yet: the shared trail, dust, shockwave and gust are on these frames. For `TetsuganFx`:

| Move | Frame | What happens |
| --- | --- | --- |
| `tetsugan.check` | 9 / 14 / 21 | butt foremost off the shoulder / the stone tips over his fists onto the foe / the club is level, the oni to the camera |
| `tetsugan.sweep` | 8 / 13 / 25 | wound right behind him / through the ribs / level again |
| `tetsugan.drop` | 11–18 / 22 / 25 | hangs over his head / passes the foe's head / the cap meets the deck 1.7 m ahead (shockwave) |
| `tetsugan.drive` | 1–12 / 16 / 21 | the long step / the cap arrives / his weight stops |
| `tetsugan.brace` | 6 / 12–40 / 44 | set / the hand calls / he lets it down and is open. The lava could glow while it is set and go dull at 44 |
| `tetsugan.shove` | 0 / 5 / 8 | the trait's own cue (`"brace"`) / contact / fully out |
| `tetsugan.barrel` | 12 / 14–18 / 26 | the stone touches the deck / rolls through the shins, turning about itself / leaves the deck |
| `tetsugan.heave` | 10 / 15 / 20 | lowest, behind him / contact / past his face |
| `tetsugan.airDrop` | 7 / 11 / landing | highest / the cap comes down / he lands on it |

The manifest gives `Blade_Hilt` (14 mm up the haft, by the lead hand) and `Blade_Tip` (the cap) for every drawing. The stone's glowing cracks are part of the drawings.

## Where the motion comes from

All of it is real motion from the Combat Library. GREAT is `Great Sword Pack/great sword …`, AXE is `Pro Melee Axe Pack`, MAGIC is `Pro Magic Pack/Standing …`. "Stood" means that both feet were put on fixed places for the whole clip, so nothing under him can slide.

| Clip | Takes (source frames) | What was changed |
| --- | --- | --- |
| `Idle`, `Walk`, `Jump` | AXE idle, walk forward, jump | arms aimed to the shoulder carry; Idle stood |
| `Run` | GREAT run (2) | the club upright before his chest |
| `Block` / `Parry` / `HitRecoil` | GREAT blocking (2) / AXE block react large / GREAT impact (2) | stood |
| `tetsugan.check` | GREAT attack 1–35 | stood; ends in the brace |
| `tetsugan.sweep` | GREAT slash (2) 25, 45–57, then idle 8–19 | stood; goes round past the camera; ends in the brace |
| `tetsugan.drop` | GREAT casting 6–118 | the club hung over his head, then on one knee |
| `tetsugan.drive` | GREAT slash (2) 25–58, then idle 8–18 | its long passing step; arms couched, back bent behind the cap |
| `IronGuard`, which shows `tetsugan.brace` | MAGIC Block Idle 1–29 | stood; the left hand calls three times |
| `tetsugan.shove` | MAGIC 2H Magic Attack 03, 22–56 | stood; starts out of the brace, not out of the stance |
| `tetsugan.barrel` | GREAT slash (3) 8–53 | stood low; the club turns twice about itself |
| `tetsugan.heave` | MAGIC 2H Magic Attack 05, 4–70 | |
| `tetsugan.airDrop` | AXE melee run jump attack 40–97 | |
| `cleaver.hack` / `stepHack` / `hack2` | GREAT slash 3–38 / slash (2) 7–31 / AXE combo attack ver. 2, 36–62 | the first and third stood |
| `cleaver.lowHack` / `airChop` | GREAT slash (5) 1–41 / jump attack 17–57 | the first stood low |
| `Crouch` | the crouch of Kage's other axes (`kage_heavy.py`) | arms aimed to the shoulder carry |
| Falls, kicks, back step, kunai, his three techniques | Kage's approved clips | the club goes along in his right hand |

Clips that show no weapon are borrowed from KageCombat, by the same list as Onikiri and Iwakudaki (`BORROWS`).

The brace's clip is called `IronGuard` because only a clip with one of the contract's fixed names may have no blow. `SpriteBridge` also plays a set's `IronGuard` when Kage has won, so with this weapon he ends a fight braced, calling for the next one.

## Changing something

- **Sheets:** stored at half scale like every set in the game, with every drawing kept (45 a second). `pack.py --export` writes them at full size, and `optimize_sheets.py` as it stands would thin them to 30 to 34 a second: halve them with its `select` replaced by one that keeps all.
- **Frames:** the hit windows and lengths stand in `TetsuganMoves.cs` and in the table `MOVES` of `kage_tetsugan.py`. Change both and draw the clip again: a clip gets its drawings where the time goes. `played_kage.json` has no `KageTetsugan` yet; once Unity's exporter writes one, that is used instead of the table.
- **Steps:** `TakeSteps()` holds how far he is carried on each frame. It was solved from the drawings, so that the foot he stands on stays still. A clip that is stood must have no travel at all.
