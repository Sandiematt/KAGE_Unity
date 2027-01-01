# Yamaneko, the wildcat claws: the move sheet

Made again on 2027-01-01 after [the overhaul of Act III's weapons](../act3-weapon-overhaul.md); what it was before is in git. The fight is `Combat/Styles/YamanekoMoves.cs`, `YamanekoStyle.cs` and `Combat/Fighter.Yamaneko.cs`, the drawings are `Tools/kage_combat/characters/kage_yamaneko.py`, the model is `kage_yamaneko_parts.py`, the sheets are in `Assets/Kage/Art/Sprites/KageYamaneko`, the effects are [their own page](../weapon-vfx/yamaneko.md). Where this page and the code differ, the code is right.

**How it wins:** he never lets go. Every blow steps in, one foot after the other, no two in a row from the same side. Any button follows any blow that landed. Whoever goes up is followed.

## In the hand

- A black gauntlet on each forearm with three silver claws. The renderer lays it along the forearm of every drawing, so a clip only moves the arms. `roll` and `off_roll` turn the claws over, so that they hook up in a blow from below.
- **Reach:** the points are 0.28 m from the middle of the fist. A glove is one line of 0.20 m (`BladeLength`) along the middle claw. The left hand is the lead (`BladeN`, `Off_*`), the right one the rear (`Blade`).
- **Stance:** a cat before it jumps. The back knee is near the deck, the trunk is out over the front one, a glove at his cheek and one by his belt. He walks in a crouch and runs in a flat sprint.

## The moves

Frames are the game's, 60 a second. *Links* is the first frame the next blow may start on. *Step* is how far he has come by the first live frame of the blow.

| Press | Move | Id | Startup / live / total | Links | Level, damage | With | Step |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Weapon | **Lead Rake** | `rake` | 6 / 6-7 / 20 | 9 | High 4 | left claws | .42 |
| ... Weapon | **Body Cross** | `cross` | 6 / 6-7 / 22 | 9 | Mid 5 | right claws | .45 |
| ... ... Weapon | **Scissoring Rip** | `rip` | 9 / 9-11 / 30 | 14 | Mid 9, knocks down | both | .55 |
| Forward + Weapon, or Weapon out of a dash | **Low Pounce** | `pounce` | 9 / 9-11 / 30 | 13 | Mid 6 | both | 1.3 |
| ... Weapon, with Forward or without | **Savage Rake** | `savage` | 9 / 9-11 / 30 | 14 | Overhead 9, into the deck | both | .5 |
| Back + Weapon | **Whirling Rake** | `whirl` | 9 / 9-11 / 28 | 13 | Mid 7, untouchable 2 to 6 | right claws | .4 |
| Down + Weapon | **Gut Hooks** | `gut` | 8 / 8-9 / 24 | 12 | Low 5, drags him in up to .55 m | both | .4 |
| Up + Weapon | **Rising Rake** | `rise` | 8 / 8-10 / 30 | 12, leap or jump | Mid 7, launches | left claws | .35 |
| Special, 25 Rage | **Nine Lives** | `frenzy` | 7 / 7-8, 15-16, 23-24 / 44 | 28, leap or jump | Mid 4 + 5 + 9, launches | right, left, right | .45 + .6 + .35 |
| in the rave, 1st | **Chasing Rake** | `chase` | 5 / 5-7 / 22 | 9 | Mid 5, keeps him up | left claws | flies to him |
| 2nd | **Mauling Rake** | `maul` | 5 / 5-7 / 22 | 9 | Mid 5, keeps him up | right claws | flies to him |
| 3rd, or Weapon in any jump | **Claw Dive** | `dive` | 8 / 8-20 / 36 | – | Overhead 8, slams | both | falls |
| Kick at any time in the rave | **Wall Hurl** | `hurl` | 8 / 8-10 / 28 | – | Mid 8, at the wall | right boot | flies to him |
| Punch in the air | **Air Swat** | `swat` | 5 / 5-7 / 16 | 9 | Overhead 4 | right claws | |
| Kick in the air | **Swoop Kick** | `airKick` | 6 / 6-15 / 26 | 10 | Overhead 4 | boot | |
| Punch | **Claw Jab** | `jab` | 5 / 5-6 / 15 | 8 | High 3 | left claws | .3 |
| ... Punch | **Rear Stab** | `hook` | 6 / 6-7 / 18 | 9 | High 4 | right claws | .42 |
| Down + Punch | **Low Claw** | `duck` | 6 / 6-7 / 16 | 9 | Mid 3 | right claws | .32 |
| Down + Punch, foe on the floor | **Pinning Claws** | `pin` | 8 / 8-10 / 24 | 13 | Mid 5 | both | .5 |
| Forward + Punch | **Reaching Stab** | `stab` | 7 / 7-8 / 22 | 10 | Mid 5 | right claws | .5 |
| Kick | **Hammer Kick** | `snap` | 6 / 6-7 / 20 | 9 | Mid 3 | left boot | .32 |
| ... Kick | **Compass Kick** | `turn` | 7 / 7-8 / 23 | 10 | Mid 4 | right boot | .36 |
| Forward + Kick | **Shove Kick** | `shove` | 6 / 6-8 / 20 | 10 | Mid 3 | left boot | .3 |
| Back + Kick | **Backflip Kick** | `flip` | 8 / 8-10 / 30 | 20 | Mid 5, knocks down, untouchable 4 to 9 | right boot | .2, then .8 back |
| Down + Kick | **Low Sweep** | `sweep` | 7 / 7-8 / 22 | 10 | Low 3, trips | right boot | .25 |

The ids are written without their `yamaneko.`. The throw, the roll, the back step, the kunai and Kage's three great kicks are as with every weapon; the kicks have links of this one.

### What follows what

| After | Weapon | Punch | Kick |
| --- | --- | --- | --- |
| Lead Rake | Body Cross | Rear Stab | Hammer Kick |
| Body Cross | Scissoring Rip | Claw Jab | Hammer Kick |
| Scissoring Rip | Low Pounce | Pinning Claws | Compass Kick |
| Low Pounce | Savage Rake | Rear Stab | Compass Kick |
| Savage Rake | Rising Rake | Pinning Claws | Compass Kick |
| Whirling Rake | Body Cross | Claw Jab | Hammer Kick |
| Gut Hooks | Rising Rake | Rear Stab | Low Sweep |
| Rising Rake, Nine Lives | leap: Chasing Rake | leap: Air Swat | leap: Wall Hurl |
| Claw Jab | Body Cross | Rear Stab | Hammer Kick |
| Rear Stab | Lead Rake | Reaching Stab | Compass Kick |
| Low Claw | Rising Rake | Rear Stab | Low Sweep |
| Reaching Stab | Body Cross | Claw Jab | Hammer Kick |
| Pinning Claws | Rising Rake | Rear Stab | Low Sweep |
| Hammer Kick | Body Cross | Rear Stab | Compass Kick |
| Compass Kick | Lead Rake | Reaching Stab | Turning Side Kick |
| Shove Kick | Low Pounce | Reaching Stab | Compass Kick |
| Backflip Kick | Low Pounce | Reaching Stab | Shove Kick |
| Low Sweep | Rising Rake | Pinning Claws | Compass Kick |

With a direction held the next blow is that direction's own, as with every weapon. A direction that would begin the same blow over again gives its Weapon, Punch or Kick link instead, so Forward + Weapon twice is the pounce and the Savage Rake. Special goes out of any blow that landed, dash out of any claw blow that landed. The stun a foe takes gets shorter with every hit of a combo, so the circles in this table end by themselves.

## The trait: the air rave

| | |
| --- | --- |
| **Opens it** | Rising Rake or the last blow of Nine Lives lands clean and throws the foe up |
| **The sign** | The eyes on both gauntlets light up, and go smaller with every strike he spends |
| **Into the air** | Weapon, Punch or Kick: he leaps after him with that strike. Or Up held, or a jump, and the strike from there |
| **In the air** | Three strikes at most (`MostStrikes`). He flies to where the foe will be, no faster than 7.5 m/s (`Fighter.Stalk`). Weapon or Punch: Chasing Rake (or Swat), Mauling Rake, Claw Dive |
| **How it ends** | The Claw Dive slams him into the deck. Kick at any moment is the Wall Hurl: he flies up to 4 m, and a wall on the way gives him back once |
| **A dash** | Out of a strike that landed: he keeps the strikes he has not used |
| **When it is gone** | After the third strike, or as soon as he stands on the deck |
| **When it does not open** | The launcher is guarded, held by armour, or misses. Then there is no leap either |

In code: `YamanekoMoves.Opens` notes the launch and starts the leap, `Strikes` counts and steers, `InAir` picks the strike, `Fighter.Yamaneko.cs` has the leap, the flight, the dash and the wall. `WeaponStyle.airStrikeAfter` lets a strike that missed be followed by another.

## Drawings and takes

No `planted`, no hips held still: the takes' own feet, hips and shoulders carry him. No two blows show the same stretch of a take.

| Clip | Take, source frames | What is done to it |
| --- | --- | --- |
| `rake` | `Bosses/Mutant Swiping` 31 to 48 | left arm wound further back, trunk thrown over it |
| `cross` | `sword and shield attack (3)` 12 to 29 | right arm lifted from the thigh to the ribs |
| `rip` | `Standing 2H Magic Attack 02` 18 to 66 | trunk 18° further back and 26° further on, the arms cross |
| `pounce` | `Bosses/Flip Kick(1)` 10 to 20, `Flying Knee Punch Combo` 45 to 76 | the whole body tipped forward 62° for the flight |
| `savage` | `Standing 2H Magic Area Attack 01` 24 to 67 | |
| `whirl` | `standing melee attack 360 low` 10 to 46 | right arm lifted |
| `gut` | `Standing 2H Magic Attack 05` 10 to 42 | trunk and arms reach further |
| `rise` | `Unarmed/Uppercut` 7 to 31 | deeper before, off the deck after |
| `frenzy` | `Back Flip To Uppercut` 83 to 128, its three uppercuts | the arms a little further ahead |
| `chase`, `dive`, `flip` | `Bosses/Flip Kick` 10 to 23, 30 to 43, 14 to 52 | the chase tipped into the foe |
| `maul`, `pin`, `duck` | `Flying Knee Punch Combo` 27 to 43, 34 to 75, 62 to 81 | |
| `hurl` | `Bosses/Flip Kick(1)` 28 to 48 | |
| `jab`, `hook` | `Agile/Thrust Slash` 4 to 17, 17 to 36 | |
| `stab` | `Unarmed/Cross Punch` 18 to 50 | a hop into a deeper lunge, trunk over the front knee |
| `snap`, `turn`, `sweep` | `Capoeira/martelo 2`, `meia lua de compasso`, `rasteira 2` | |
| `swat`, `shove`, `airKick` | his approved kicks and air punch | gloves up |
| `Run` | `Pro Magic Pack/Standing Sprint Forward` | trunk further over |

`BackStep`, `Death`, `Launched`, `GetUp`, `Kunai`, the three great kicks and the rest are the takes every weapon of his has. The clips also carry the twin family's move names, because the game's set test plays the family's moves on every set of the family; with Yamaneko in hand no button plays one of them.

The poses of the C# are solved from the finished drawings, so hit and picture agree: 0.06 m apart on average, 0.32 m at the most.

**Feet.** The steps in the C# (`Way`) follow the foot that stands, frame by frame, on the pictures the game shows. In the world it moves 14 cm at most while he winds up, all frames together, and 5 cm at most from the first live frame until he starts back into his stance. Where a take begins on the other foot he springs into it: both boots are 6 cm off the deck while they change places (`ground` 2.5 in the clip). Then he goes back into his stance: where his feet have to change places for it, they pass under him in one low hop (`steps` in the clip: Body Cross, Whirling Rake, Nine Lives, Claw Jab, Rear Stab, Pinning Claws, Hammer Kick, Low Sweep), and after the Hammer Kick and the Pinning Claws his hips go forward over the foot that stands. The standing foot moves 22 cm at most there, 12 or less in those eight. Change a drawing or a frame, and the steps have to be worked out again.

## The rage art

**Night Prowl** 夜狩, word `FERAL`: 240 frames, 36 damage. `Combat/RageArts/NightProwlArt.cs` with its `NightProwlTint`, effects in `VFX/Weapons/Vfx.YamanekoArt.cs`. It has no sheet of its own; the clips are the ones above, and the third drawing of each, the one that strikes, is up on the frame of its blow.

| Frame | Kage | What is seen | Blow |
| --- | --- | --- | --- |
| 0 | `rise`, its crouch: from frame 8 to 20 he slides in to 0.75 m from the foe | A foe in the air is drawn down, one at a wall is drawn off it | |
| 24 | `rise` strikes | Three claws go up through the foe; it flies to 1.65 m and hangs there, 1.75 m or more from a wall | 5 |
| 36 | Gone | The stage goes almost black in three frames. Two golden eyes flare where his face was | |
| 48 | | The eyes dart up to the far corner | |
| 64 | `chase` from beyond the foe, seen for 4 frames (62 to 65) | Three marks stay open in the air | 4 |
| 76, 92 | `chase` from his own side (90 to 93) | The eyes dart low and near; three more marks, behind the foe | 4 |
| 102, 116 | `rip` from beyond it (114 to 117) | The eyes dart low and far; the last three, level. Nine in all: a cage | 5 |
| 139 | | Eyes as wide as the cage open over it. At 149 their pupils narrow | |
| 156 | `dive` out of the eyes, which close | | |
| 163 | `dive` strikes and takes the foe down with him | The cage hangs empty | |
| 170 | `pin` strikes, on the deck | The light comes back, all nine marks shut like zips in a sixth of a second, and the deck keeps three scores | 18, throws (2.8, 4.2) |
| 212 | `Idle` | | |

**Darkness.** The first blow opens the backdrop as in every art. `NightProwlTint` keeps it out of sight until the art says `LightsOut`, so the hit-stop cannot move the moment.

**Sounds** (`art_yamaneko_...`): `creep` 4, `launch` 24, `dark` 36, `dart` 48, 76 and 102, `rip` 64, 92 and 116, `gaze` 139 (a purr), `plunge` 156, `slam` and `shut` 170.
