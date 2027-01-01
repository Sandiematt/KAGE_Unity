# Hibari, the jitte: the move sheet

Made again on 2027-01-01 after [the overhaul of Act III's weapons](../act3-weapon-overhaul.md); what it was before is in git. The fight is `Combat/Styles/HibariMoves.cs`, `HibariStyle.cs` and `Combat/Fighter.Hibari.cs`, the drawings are `Tools/kage_combat/characters/kage_hibari.py`, the model is `kage_hibari_parts.py`, the sheets are in `Assets/Kage/Art/Sprites/KageHibari`, the effects are [their own page](../weapon-vfx/hibari.md). Where this page and the code differ, the code is right.

**How it wins:** he fences. In on a step, a tap, and out, or past you. Any button follows any blow that landed. Whatever you answer with, the fork is up again before it comes, and what the fork takes he goes round.

## In the hand

- A forked iron rod, 0.50 m from the bottom of the fork to the cap, in his right hand. The left palm is open and works as hard as the rod.
- **Reach:** the cap is 0.67 m from the middle of his fist. It strikes from the bottom of the fork to the cap.
- **Stance:** low on both knees, the rod out at the foe's eyes, the open hand by his breastbone. The cap draws a small circle.

## The moves

Frames are the game's, 60 a second. *Links* is the first frame the next blow may start on once this one has landed; on a guard, or when it met nobody, it is one to three later. *Ahead, up* is where the drawn blow lands, metres from where his hips are then. *Step* is how far he has come by the first live frame, and where he is when it is all over.

| Press | Move | Id | Startup / live / total | Links | Level, damage | Ahead, up | Step |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Weapon | **Wrist Check** | `check` | 6 / 6-7 / 19 | 9 | Mid 4 | 1.33, 0.95 | +0.32, then +0.01 |
| ... Weapon | **Rib Thrust** | `thrust` | 6 / 6-7 / 21 | 9 | Mid 6 | 1.27, 1.00 | +0.45, then +0.37 |
| ... ... Weapon | **Backhand** | `backhand` | 9 / 9-11 / 30 | 14 | Mid 10 | 1.23, 1.17 | +0.45, then +0.70 |
| Forward + Weapon, or Weapon out of a dash | **Long Step Thrust** | `lunge` | 9 / 9-10 / 30 | 12 | Mid 8 | 1.28, 0.76 | +1.10, then +1.19 |
| ... Weapon, with Forward or without | **Gavel** | `gavel` | 9 / 9-11 / 30 | 14 | Overhead 9, into the deck | 1.28, 0.90 | +0.35, then +0.27 |
| Down + Weapon | **Ankle Tap** | `tap` | 8 / 8-9 / 23 | 11 | Low 5, hits a man on the floor too | 1.13, 0.26 | +0.38, then +0.25 |
| Up + Weapon, or Weapon after the Ankle Tap | **Scoop Under the Guard** | `scoop` | 8 / 8-10 / 29 | 13 | Mid 8, launches | 1.26, 1.12 | +0.35, then +0.03 |
| Back + Weapon | **Fork Catch** | `catch` | – / 2-20 / 32 | 21 |  | | |
| by itself, when the fork has caught a blow | **Fork Bind** | `bind` | – / 1 / 20 | 5 | 6 | | |
| Weapon, Forward + Weapon or Special after a catch | **Side Switch** | `turn` | 10 / 10-12 / 30 | 14 | Mid 11, from behind him | 1.30, 0.98 | +0.12, then -0.01 |
| Special, 25 Rage | **Skylark** | `lark` | 8 / 8-10, 19-21 / 38 | 24 | Mid 7 + 13, launches, then slams him into a bounce | 1.09, 1.04 and 0.93, 0.95 | +0.28, then +0.50 |
| Weapon in the air | **Descending Butt Strike** | `drop` | 8 / 8-18 / 30 | – | Overhead 9 | 0.56, 1.18 |  |
| Punch in the air | **Hammer Fist** | `swat` | 5 / 5-14 / 18 | – | Overhead 4 | 0.63, 1.33 |  |
| Kick in the air | **Flying Kick** | `airKick` | 6 / 6-15 / 26 | – | Overhead 5 | 0.87, 1.09 |  |
| Punch | **Palm Check** | `palm` | 5 / 5-6 / 15 | 8 | High 3 | 0.71, 0.98 | +0.32, then +0.01 |
| ... Punch | **Butt Strike** | `butt` | 6 / 6-7 / 18 | 9 | High 4 | 0.61, 1.01 | +0.35, then +0.26 |
| Forward + Punch | **Bar Shove** | `bar` | 7 / 7-8 / 22 | 10 | Mid 5 | 0.73, 0.89 | +0.45, then +0.52 |
| Down + Punch | **Low Palm** | `low` | 6 / 6-7 / 16 | 9 | Mid 3 | 0.63, 0.87 | +0.30, then +0.07 |
| Kick | **Shin Kick** | `shin` | 6 / 6-7 / 19 | 9 | Mid 3 | 1.07, 0.62 | +0.32, then -0.11 |
| ... Kick | **Temple Kick** | `temple` | 7 / 7-8 / 23 | 10 | High 5 | 0.98, 1.43 | +0.40, then -0.09 |
| Forward + Kick | **Shove Kick** | `shove` | 7 / 7-8 / 22 | 10 | Mid 4, pushes off | 1.01, 1.19 | +0.32, then +0.15 |
| Back + Kick | **Parting Kick** | `part` | 8 / 8-10 / 30 | 20 | Mid 4, and he is out of reach | 1.05, 0.57 | +0.15, then -1.22 |
| Down + Kick | **Low Reap** | `reap` | 8 / 8-9 / 23 | 11 | Low 3, trips | 0.72, 0.20 | +0.30, then +0.63 |

The ids are written without their `hibari.`. The throw, the roll, the back step, the kunai (Down + Special) and Kage's three great kicks are as with every weapon; the kicks have links of this one.

### What follows what

| After | Weapon | Punch | Kick |
| --- | --- | --- | --- |
| Wrist Check | Rib Thrust | Butt Strike | Shin Kick |
| Rib Thrust | Backhand | Palm Check | Temple Kick |
| Backhand | Long Step Thrust | Bar Shove | Shove Kick |
| Long Step Thrust | Gavel | Butt Strike | Shin Kick |
| Gavel | Ankle Tap | Ankle Tap | Low Reap |
| Ankle Tap | Scoop Under the Guard | Butt Strike | Low Reap |
| Scoop Under the Guard | Backhand | Bar Shove | Temple Kick |
| Fork Catch | Rib Thrust | Palm Check | Shin Kick |
| Fork Bind | Side Switch | Butt Strike | Shove Kick |
| Side Switch | Backhand | Butt Strike | Shove Kick |
| Skylark | Ankle Tap | Ankle Tap | Low Reap |
| Palm Check | Rib Thrust | Butt Strike | Shin Kick |
| Butt Strike | Wrist Check | Bar Shove | Temple Kick |
| Bar Shove | Rib Thrust | Palm Check | Shin Kick |
| Low Palm | Scoop Under the Guard | Butt Strike | Low Reap |
| Shin Kick | Wrist Check | Butt Strike | Temple Kick |
| Temple Kick | Long Step Thrust | Bar Shove | Turning Side Kick |
| Shove Kick | Long Step Thrust | Bar Shove | Temple Kick |
| Parting Kick | Long Step Thrust | Bar Shove | Shove Kick |
| Low Reap | Ankle Tap | Ankle Tap | Gavel |

With a direction held the next blow is that direction's own, as with every weapon. A direction that would begin the same blow over again gives its Weapon, Punch or Kick link instead, so Forward + Weapon twice is the lunge and the Gavel. Special goes out of any blow that landed, a dash out of any rod blow that landed, a jump out of the Scoop.

## The trait: Fork Catch and Side Switch

| | |
| --- | --- |
| **The catch** | Back + Weapon. The fork is open on frames 2 to 20: any melee blow from in front of him, a weapon's or the body's, at any height but Low |
| **What beats it** | A Low blow, a grab, a blow that cannot be blocked, a thing thrown, a blow from behind |
| **Missed** | From frame 21 any button goes on out of it; by itself it is over at 32 |
| **Out of a blow** | Back + Weapon also cuts short any blow of his that has met somebody, landed or guarded, from the frame it links on. Lunge, fork, lunge is one rhythm |
| **The bind** | At once: the foe reels and loses posture as from a parry, takes 6 (half as much again, because it is a counter hit) and posture × 1.5, and is held for 34 frames. It needs no reach: he holds the other end of what is in the fork |
| **The sign** | A gold eye opens in the fork, and stays for as long as the switch is his |
| **The Side Switch** | Within 75 frames, up to 2.6 m off: Weapon, Forward + Weapon or Special (it costs no Rage), in the bind with Back still held as well. Under the foe's arm, untouchable on 1 to 9, 0.95 m past him, round on frame 6, and the thrust lands on 10 |
| **At a wall** | With less than 0.75 m behind the foe he comes down on the side he started from, and thrusts from there |
| **Used up** | One catch, one switch |

In code: `HibariMoves.Takes` says what the fork takes, `Bite` is the bind's blow (`Fighter.BindBlow`), `SwitchReady` is the window, `Flows` with `Fighter.IntoFork` brings the fork up out of a blow.

## Drawings and takes

The takes' own feet, hips and shoulders carry him. No two blows show the same stretch of a take. He hops into a blow (`ground`), the foot he lands on stands and bears him, one that has to change its place is lifted there (`steps`), and at the contact his hips sink over the front knee (`sink`). `Way` in the C# is worked out from the foot that bears him, so it does not slide.

| Clip | Take, source frames |
| --- | --- |
| `check` | `Pro Sword and Shield Pack/sword and shield attack (4)` 7 to 31 |
| `thrust` | `Agile/Thrust Slash` 14 to 34 |
| `backhand` | `Pro Melee Axe Pack/standing melee attack backhand` 20 to 46 |
| `lunge` | `Pro Sword and Shield Pack/sword and shield attack (2)` 4 to 20 |
| `gavel` | `Pro Sword and Shield Pack/sword and shield casting` 36 to 86 |
| `tap` | `Pro Sword and Shield Pack/sword and shield slash (5)` 6 to 35 |
| `scoop` | `Pro Magic Pack/Standing 1H Magic Attack 03` 13 to 50 |
| `catch` | `Agile/Dodging Back` 19 to 43 |
| `bind` | `Agile/Dodging Back` 22 to 23, then `Pro Sword and Shield Pack/sword and shield slash` 19 to 46 |
| `turn` | `Capoeira/troca 1` 3 to 15, then `Unarmed/Cross Punch` 24 to 47 |
| `lark` | `Pro Sword and Shield Pack/sword and shield slash (2)` 50 to 99 |
| `drop` | `Pro Sword and Shield Pack/sword and shield attack` 19 to 38 |
| `palm` | `Pro Sword and Shield Pack/sword and shield casting (2)` 1 to 31 |
| `butt` | `Pro Magic Pack/Standing 1H Magic Attack 02` 7 to 45 |
| `bar` | `Pro Magic Pack/Standing 2H Magic Attack 01` 24 to 62 |
| `low` | `Unarmed/Uppercut` 5 to 34 |
| `shin` | `Bosses/Mma Kick(2)` 8 to 38 |
| `temple` | `Bosses/Mma Kick(4)` 6 to 38 |
| `shove` | `Unarmed/Kicking` 15 to 50 |
| `part` | `Agile/Dodging Back` 14 to 57 |
| `reap` | `Capoeira/rasteira 1` 5 to 38 |

`swat` and `airKick` are his approved Hammer Fist and Flying Kick with the rod in his hand. `BackStep`, `Death`, `Launched`, `GetUp`, `Kunai`, the three great kicks and the rest are the takes every weapon of his has. The clips also carry the names of the katana's moves, because the game's set test plays the family's moves on every set of the family; with Hibari in hand no button plays one of them.

**The mirrored exit.** The game turns him on frame 6 of the Side Switch, and the picture is mirrored there: he is low, his feet pass each other and an afterimage stands where he was.

The poses of the C# are solved from the finished drawings, so hit and picture agree:

| Move | Apart on average | At most |
| --- | --- | --- |
| Wrist Check | 0.03 | 0.03 |
| Rib Thrust | 0.03 | 0.04 |
| Backhand | 0.03 | 0.03 |
| Long Step Thrust | 0.03 | 0.03 |
| Gavel | 0.05 | 0.06 |
| Ankle Tap | 0.03 | 0.05 |
| Scoop Under the Guard | 0.03 | 0.04 |
| Side Switch | 0.02 | 0.02 |
| Skylark (1) | 0.03 | 0.08 |
| Skylark (2) | 0.04 | 0.06 |
| Descending Butt Strike | 0.10 | 0.13 |
| Hammer Fist | 0.10 | 0.12 |
| Flying Kick | 0.02 | 0.04 |
| Palm Check | 0.01 | 0.02 |
| Butt Strike | 0.09 | 0.09 |
| Bar Shove | 0.09 | 0.09 |
| Low Palm | 0.08 | 0.14 |
| Shin Kick | 0.01 | 0.01 |
| Temple Kick | 0.03 | 0.04 |
| Shove Kick | 0.14 | 0.18 |
| Parting Kick | 0.03 | 0.06 |
| Low Reap | 0.16 | 0.17 |

## The rage art

**Lark's Turn · 雲雀返 · VERDICT** is Hibari's Rare art. It takes 156 fight frames (2.6 seconds before hit-stop and slow motion) and deals 30 damage to one foe. At a wall he brings the foe inward to leave room for all three passes.

| Frame | What Kage does | What is seen | Blow |
| --- | --- | --- | --- |
| 0–17 | Closes in behind Fork Catch (`IronGuard`), then takes the bind at 12 | Two blue steel eyelids open around the foe | — |
| 18–28 | Bites down with `hibari.bind` | The eye snaps shut and the lids ring out on either side of the seam. The arena dims | Bind, 3 at 18 |
| 29–49 | Slips past and turns back to strike (`hibari.turn`) | A fine line of steel edged in ink runs from above the foe to the far foot | 4 at 42 |
| 50–64 | Switches back | The line bends sharply and runs low across the deck | 4 at 58 |
| 65–81 | Passes a third time, faster again | The line turns up and meets its start. All three sides tremble | 4 at 72 |
| 82–100 | Draws back into `hibari.lunge` and holds still for 12 frames from 89 | The triangle tightens around the closed eye | — |
| 101–126 | Drives the point straight through the middle and recovers | The three hinges part together. The sides spring away as VERDICT lands | 15 at 102, push 3.2 m/s away and 1.8 up |
| 127–156 | Settles into `Idle` | The last of the steel disappears | — |

The shared `art_cutin_freeze` plays at 0. Then come `art_hibari_step` at 6, the ringing grind of `art_hibari_bite` at 18 and `art_hibari_pass` at 29, 50 and 65, higher each time. The hinges strike with `art_hibari_first` at 42, `art_hibari_second` at 58 and `art_hibari_third` at 72. The steel draws tight with `art_hibari_taut` at 89 and breaks on `art_hibari_bell` at 102.

## Checked

- **Feel** (`WeaponFeelReport`, real time with hit-stop): first contact on 6, then a blow every 13.9 frames (longest wait 17), none of 68 presses met nobody, 27 frames helpless at the longest. Before: 9, 20.7 (50), 18 of 68, 62. Every string lands whole from 0.9 and from 1.25 m.
- **Trait** (`WeaponTrickCheck`): all eighteen hold: a cut, a lunge and a kick are caught and hurt at once; Weapon, Forward + Weapon, Special without Rage and Back + Weapon still held are each the Side Switch, which lands from his other side, or from his own with a wall behind the foe; one catch gives one; a low cut goes under the fork; a stance that met nothing goes on into a blow; the fork comes up out of a lunge that landed and out of one that was guarded; a dash goes out of a blow that landed; after Skylark, the Gavel and the Low Reap the next press finds the man on the floor. That a grab beats the catch is the game's rule for every counter stance and was not played here
- **Drawing and hit** are as far apart as the table above says; in no frame of a hit window more than 0.18 m.
- **Feet.** The foot that bears him does not slide in a blow (0 cm on the way in, 1 cm at the most after it; of two feet on the deck the one that moves less). In the Side Switch he is carried past the foe in five frames and no foot could keep up.
- **Hips at contact** are at 64 to 91 % of the stance's height in every blow with the rod or the hand but the Special, which is a leap; a kick stands on one bent leg.
- The sheets keep every drawing on the way into a strike and 30 to 34 a second elsewhere, half scale, 3512 px at the most: 38 MB as BC7.
- No EditMode or PlayMode test has been run.
