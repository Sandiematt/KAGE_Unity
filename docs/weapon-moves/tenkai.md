# Tenkai, the rift greatblade: the move sheet

The contract between Tenkai's fight, its drawings and its effects (SAN-326). The fight is `Combat/Styles/TenkaiMoves.cs`, `TenkaiMoves.Fighter.cs`, `TenkaiRift.cs` and `TenkaiStyle.cs`; the drawings are `Tools/kage_combat/characters/kage_tenkai.py`, the model `kage_tenkai_parts.py`, the sheets `Assets/Kage/Art/Sprites/KageTenkai`. The effects (`VFX/Weapons/TenkaiFx.cs`) are another ticket: what they need is under [Cues](#cues-for-the-effects). Where this page and the code differ, the code is right.

**How it wins:** by choosing the second strike. His third blow tears the air where it lands, and for one second he can cut that place again or go into it. A foe who backs off is met by the step, one who comes back in is met by the cut. He has one of the two, once.

## The sword in his hands

- **The model**, after `docs/reference/final-act-weapons/09-tenkai.png`: one straight greatsword split down its length into a black rail and a white one, with an open gap between them that the background shows through. Gold in the cracks, a gold guard and pommel.
- **Grip:** the right hand tight behind the guard, the left by the pommel. The right is the lead hand: 1.30 m from it to the points.
- **Stance:** the lead fist by his rear shoulder, the sword high behind his head (122 degrees).
- **Guard:** the sword hangs, points down before him, its flat across his whole body (-64 degrees). Raiko no Tachi points at the foe, Onikiri is dragged and Tetsugan lies across the chest.
- **What strikes:** both rails, as one edge. A swing has one hit window and so strikes a foe once.

## How to read the numbers

- **Frames** are the game's, 60 a second. "16 / 5 / 24 (45)" is startup, active, recovery and the whole; the first active frame has the startup's number.
- **Lands** is in metres from the middle of his feet at that moment, straight ahead and up, where the skeleton's hit point reaches furthest, without the radius of the blow.
- **Gap** is how far the skeleton's hit point lies beyond the drawn one (`SpriteBridge.Gap`); a minus means that the drawing reaches further. "At most" is the largest distance on any single frame of the window. The limit is 0.45 m.
- **Steps** is how far he has been carried when the blow opens, and at the end of the move.

## The blows

| Press | Move | Frames | Hits | Level | Damage | Lands (ahead, up) | Gap, at most | Steps |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Weapon | `tenkai.check`<br>Flat Check | 16 / 5 / 24 (45) | 16–20 | Mid | 10 | 1.82, 1.37 | +0.03, 0.09 | planted |
| Weapon x2 | `tenkai.split`<br>Rising Split | 14 / 5 / 26 (45) | 14–18 | Mid, heavy | 13 | 1.61, 0.83 | 0.00, 0.07 | planted |
| Weapon x3 | `tenkai.breach`<br>Overhead Breach | 22 / 5 / 33 (60) | 22–26 | Overhead, heavy | 21 | 1.86, 0.46 | +0.09, 0.11 | +0.21, +0.05 |
| Forward + Weapon, a dash + Weapon | `tenkai.lunge`<br>Long Thrust | 17 / 5 / 28 (50) | 17–21 | Mid, heavy | 15 | 1.96, 0.77 | +0.01, 0.07 | +0.19, +0.00 |
| Forward + Weapon, a rift open | `tenkai.step`<br>Rift Step | 14 / 6 / 26 (46) | 14–19 | Mid, knocks down | 17 | 2.12, 1.22 | 0.00, 0.07 | the leap, 0 to 1.85 |
| Back + Weapon | `tenkai.retreat`<br>Hanging Retreat | 42 | none | – | – | – | – | -2.43 in all |
| Back + Weapon, a rift open | `tenkai.close`<br>Closing Cut | 44 | the rift, on 23 | Mid, knocks down | 14 | at the rift, 0.55 round it | see the trait | planted |
| Down + Weapon | `tenkai.draw`<br>Low Draw | 15 / 5 / 26 (46) | 15–19 | Low, knocks down, hits a lying foe | 11 | 1.91, 0.29 | +0.05, 0.13 | planted |
| Up + Weapon | `tenkai.rise`<br>Vertical Split | 16 / 6 / 28 (50) | 16–21 | Mid, launches | 15 | 1.63, 1.44 | +0.05, 0.11 | +0.02, +0.01 |
| Weapon in the air | `tenkai.cleave`<br>Falling Cleave | 11 / 18 / 15 (44) | 11–28 | Overhead, knocks down | 16 | 1.82, 0.93 | +0.19, 0.26 | his jump's |

Armour (he keeps going through a blow): breach 10–26, retreat 6–28. A next move may cut in from: check 24, split 23, draw 28, retreat 28; the Vertical Split can be followed by a jump from 26. The breach has no such frame unless it left a rift: then the two answers cut in from 34.

The breach does not knock down. The foe is stunned for 36 frames and stays on his feet, so that there is a second strike to choose.

### Hilt and boots

His own copies of the tachi family's moves, so that Raiko no Tachi's stay as they are.

| Press | Move | Hits / length | Level | Damage | Lands | Gap, at most |
| --- | --- | --- | --- | --- | --- | --- |
| Punch, Back + Punch | `tachi.pommel` | 10–14 / 29 | High | 6 | 0.59, 1.28 | 0.00, 0.06 |
| Punch x2 | `tachi.hiltRise` | 10–15 / 34 | Mid | 7 | 0.37, 0.80 | -0.03, 0.21 |
| Forward + Punch | `tachi.stepPommel` | 10–14 / 30 | High | 7 | 0.59, 1.28 | 0.00, 0.07 |
| Down + Punch | `tachi.lowPommel` | 7–11 / 25 | Mid | 5 | 0.34, 0.50 | -0.01, 0.16 |
| Down + Punch at a foe on the deck | `tachi.groundStab` | 14–21 / 36 | Mid | 10 | 1.77, 0.21 | +0.12, 0.16 |
| Kick | `tachi.kick` | 10–14 / 28 | Mid | 5 | 1.08, 0.92 | -0.03, 0.13 |
| Forward + Kick | `tachi.pushKick` | 10–14 / 30 | Mid | 5 | 1.08, 0.92 | -0.03, 0.13 |
| Down + Kick | `tachi.lowKick` | 8–12 / 26 | Low | 4 | 0.84, 0.05 | +0.06, 0.21 |
| Back + Kick | `tachi.heelDrop` | 10–14 / 35 | Overhead | 9 | 0.83, 1.22 | -0.02, 0.35 |
| Punch in the air | `tachi.airHilt` | 10–16 / 35 | Overhead | 6 | 0.48, 1.20 | 0.00, 0.21 |
| Kick in the air | `tachi.airKick` | 6–32 / 42 | Overhead | 8 | 0.70, 1.04 | -0.15, 0.22 |

Thunder Poise (Back + Punch on Raiko no Tachi) is that sword's own: here the press gives the pommel. His own three kicks (Compass Heel, Returning Heel, Turning Side Kick) are drawn with the sword in his right hand.

### Links

| After | Press | Comes |
| --- | --- | --- |
| check | Weapon / Kick | split / push kick |
| split | Weapon | breach |
| breach, landed | Back + Weapon / Forward + Weapon | Closing Cut / Rift Step |
| retreat | Weapon | lunge: out of reach, and in again behind the point |
| draw | Weapon | rise: from the floor straight up |
| pommel, step pommel, kick | Weapon | split |
| second hilt blow | Weapon | breach |
| low kick / Turning Side Kick | Weapon | draw / lunge |

## The trait: the rift

1. **The breach tears it.** Where the Overhead Breach touches a foe, guarded or not, the place stays open. It keeps its spot along the floor and stands 1.1 m over it, the height both answers cut at. A breach that touches nobody leaves none.
2. **It lives 60 frames** (`TenkaiMoves.RiftFrames`), counted from the blow. There is only ever one: a new breach moves it.
3. **An answer uses it up.** From breach frame 34, or later from any stance on the floor, as long as he is within 2.4 m of it. A second press gets the plain move of that direction.
   - **Back + Weapon: the Closing Cut.** He stands where he is, turns to the rift and cuts it level. On frame 23 the blow opens at the rift and nowhere else, 0.55 m round it. It can be guarded or left; a parry does not reel him. Out of the breach it takes the sword from the ground (from frame 0); out of the stance it starts wound up (from frame 12), so it comes 11 frames later instead of 23.
   - **Forward + Weapon: the Rift Step.** One leap, frames 3 to 19, and the points are through the place before his foot is down. He comes to 0.55 m short of the rift, so that the blade is in it.
4. **Where the leap stops.** `LeapEnd` looks it up anew every frame: at the rift, at the nearest foe ahead (by the two bodies' own width), at a gate or the edge of the arena, and at the end of the ledge he stands on (`StandMin`, `StandMax`, which ask `ArenaFloors`). He never goes backwards.
5. **What wastes it.** Time; his own jump or retreat, which take that time and the reach; the foe's, who is then somewhere else. It closes at once when he is launched, floored, thrown or beaten, and in a finisher or a win (`KeepRift`). A new round, a stage change and taking the sword off clear it with the rest of the style's state (`ResetStyleHooks`).

In code: the mark, the count and the press are the shared hooks (`Fighter.Style.Hooks.cs`, `placeMarks` and `placeAnswers`), set in `TenkaiStyle`. The leap, the turn and the closing are in `TenkaiMoves.Fighter.cs`. The shared hook's own step (`stepFrom`, `stepTo`) is not used, because it does not know the ends of a ledge.

**The sign in the game** (`TenkaiRift.cs`): a black tear with a gold and a white edge, and a gold line on the floor under it, as wide as the Closing Cut strikes. Both narrow as the time runs out and blink in the last 18 frames. An answered rift stays whole until the sword goes through it. It is drawn by code and plain on purpose. When `TenkaiFx` draws the rift itself, the drawing in `LateUpdate` can go; `LateTick` has to stay, because it is what closes the rift.

## Cues for the effects

| Move | Frame | What happens |
| --- | --- | --- |
| `tenkai.check` | 13 / 16 / 20 | off the shoulder / the flat meets him / arms full out |
| `tenkai.split` | 9 / 14 / 18 | lowest, behind him / contact / past his face |
| `tenkai.breach` | 9–18 / 22 / 26 / 44 | the sword hangs behind his back, the knee up / the blow opens / the points are in the ground (shockwave) / it comes out again |
| the rift | landing / 42 frames later / 60 | opens (`"place"`) / begins to blink / gone. Read `StylePlace` and `StylePlaceLeft` |
| `tenkai.step` | 3 / 14 / 19 | leaves the deck / the points arrive / his foot is down and the rift is spent |
| `tenkai.close` | 12 / 20 / 23 | wound up behind his far shoulder / it comes round / through the rift (`"placeCut"`) |
| `tenkai.lunge` | 12 / 17 / 21 | level by his cheek / contact / fully out |
| `tenkai.retreat` | 3 / 7 | pushes off / the sword hangs before him |
| `tenkai.draw` | 12 / 15–19 | level behind his rear shoulder / low across the floor in front |
| `tenkai.rise` | 14 / 16 / 21 | on one knee over it / contact / over his head |
| `tenkai.cleave` | 9 / 11 / landing | highest / it comes down / he lands on it |

The manifest gives `Blade_Hilt` (by the guard) and `Blade_Tip` (the points) for every drawing.

## Where the motion comes from

All of it is real motion from the Combat Library. GREAT is `Great Sword Pack/great sword …`, AXE is `Pro Melee Axe Pack/standing …`, MAGIC is `Pro Magic Pack/Standing …`, SHIELD is the sword and shield pack. "Stood" means that both feet were put on fixed places for the whole clip, so nothing under him can slide.

| Clip | Takes (source frames) | What was changed |
| --- | --- | --- |
| `Idle`, `Walk`, `Crouch`, `Jump` | GREAT idle, walk, crouching (3), jump (2) | arms aimed to the high carry; Idle stood |
| `Run` | MAGIC Run Forward | a spear thrower's run: the fist by his ear |
| `Block` / `Parry` / `HitRecoil` | GREAT blocking (2) / impact / impact (3) | stood; the sword hung |
| `tenkai.check` | GREAT attack 1–36 | stood |
| `tenkai.split` | GREAT slash (4) 18–46 | stood; goes round behind him past the camera |
| `tenkai.breach` | MAGIC Idle 04, 108–186 | its raised knee and long step, the arms its own |
| `tenkai.lunge` | GREAT idle 1–10, then Bayonet Stab 31–43 | the feet given step by step, the front one lifted into the lunge and back |
| `tenkai.step` | MAGIC Idle 04, 160; GREAT jump 6–12; Bayonet Stab 31–57 | out of the breach's last pose, one leap |
| `IronGuard`, which shows `tenkai.retreat` | Standing Dodge Backward 6–46 | the sword hung before him |
| `tenkai.close` | AXE melee combo attack ver. 1, 60–89 | stood; starts out of the breach |
| `tenkai.draw` | AXE melee attack 360 low 17–34 | stood low |
| `tenkai.rise` | MAGIC 2H Cast Spell 01, 18–64 | |
| `tenkai.cleave` | SHIELD attack 12–46 | |
| the hilt blows | the tachi family's (`kage_tachi.py`) | out of this carry and back into it; pommel and stab stood |
| Falls, kicks, back step, kunai, his three techniques | Kage's approved clips | the sword goes along in his right hand |

Clips that show no weapon are borrowed from KageCombat, by the same list as Onikiri and Iwakudaki (`BORROWS`).

The retreat's clip is called `IronGuard` because only a clip with one of the contract's fixed names may have no blow. `SpriteBridge` also plays a set's `IronGuard` when Kage has won.

## Known seams

- **Closing Cut and Rift Step begin low.** Both are drawn out of the breach, with the sword in the ground, because that is where they are nearly always pressed. The cut skips to its wound-up pose when it starts from the stance. The step does not: from the stance its first drawing is a jump from the high carry to a low point.
- **Kicks taken over slide as they do with his other weapons.** They are Kage's approved clips. The numbers are in the ticket's report.

## Changing something

- **Sheets:** stored at half scale like every set in the game, with every drawing kept (45 a second). `pack.py --export` writes them at full size, and `optimize_sheets.py` as it stands would thin them: halve them with its `select` replaced by one that keeps all.
- **Frames:** the hit windows and lengths stand in `TenkaiMoves.cs` and in the table `MOVES` of `kage_tenkai.py`. Change both and draw the clip again: a clip gets its drawings where the time goes. `played_kage.json` has no `KageTenkai` yet; once Unity's exporter writes one, that is used instead of the table.
- **Poses and steps:** every `P(…)` and `Way(…)` was solved from the drawings, so that the rails lie on the drawn sword and the foot he stands on stays still. A new drawing of a clip needs new ones for its move.
