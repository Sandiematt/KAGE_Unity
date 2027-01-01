# Ryūjin, the dragon trident: the move sheet

Made again on 2027-01-01 after [the overhaul of Act III's weapons](../act3-weapon-overhaul.md), and made slower on the same day ([Pacing](../act3-weapon-overhaul.md#pacing), Heavy); what it was before is in git. The fight is `Combat/Styles/RyujinMoves.cs`, `RyujinMoves.Fighter.cs` and `RyujinStyle.cs`, the drawings are `Tools/kage_combat/characters/kage_ryujin.py`, the model is `kage_ryujin_parts.py`, the sheets are in `Assets/Kage/Art/Sprites/KageRyujin`, the effects are [their own page](../weapon-vfx/ryujin.md). Where this page and the code differ, the code is right.

**How it wins:** a storm lancer. Wide measured sweeps hold the space with the longest reach there is, the points strike hardest, and whoever leaves the ground is his. And the fork does not stay in his hands: thrown, it stands in the deck with the storm round it, and he calls it back through the foe or goes to it in one blink.

## In the hand

- **The model**, after `docs/reference/final-act-weapons/08-ryujin.png`: a shaft in violet braid from a gold butt to a gold collar, a white dragon's head, a straight point of gold and ivory and a violet horn on either side of it.
- **Grip:** the right fist never leaves the butt. The left one slides along the braid: 0.51 m ahead in the stance, 0.7 m in a windup, 0.25 m in a thrust. In Dragon's Claim it lets go, and all of it goes through with one arm.
- **Reach:** 1.40 m from the right fist to the middle point. The horns begin 0.95 m out.
- **Stance:** low and wide, his trunk over the front knee behind a shaft that lies nearly level (14°).

## The moves

Frames are the game's, 60 a second. *Links* is the first frame the next blow may start on after a hit, in brackets after a guarded one; a blow that met nobody is carried through to the end. *Stop* is the hit-stop. *Step* is how far the move carries him before it lands, in metres, when nobody is in the way. *Drawings* are those of the windup and those of the follow-through; between them lies contact. *Armour* holds against light blows, *nothing stops it* against all of them: they still hurt.

| Press | Move | Id | Startup / live / total | Links | Level, damage | Stop | Step | Drawings | |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Weapon | **Shaft Check** | `ryujin.check` | 12 / 12-14 / 36 | 22 (25) | Mid 13 | 9 | +0.36 | 4 + 5 | – |
| ... Weapon | **Straight Thrust** | `ryujin.thrust` | 13 / 13-15 / 38 | 24 (27) | Mid 16 | 10 | +0.86 | 4 + 5 | – |
| ... ... Weapon | **Prong Sweep** | `ryujin.prongs` | 16 / 16-19 / 46 | 26 (30) | Mid 20 | 12 | +1.00 | 5 + 5 | launches |
| Forward + Weapon, or Weapon out of a dash | **Tidal Surge** | `ryujin.impale` | 16 / 16-19 / 44 | 28 (32) | Mid 22 | 12 | +1.54 | 5 + 4 | armour 4 to 19 |
| Back + Weapon | **Butt Strike** | `ryujin.butt` | 12 / 12-13 / 34 | 20 (23) | Mid 12 | 9 | +0.37 | 4 + 5 | – |
| Forward or Back + Weapon, **held** | **Tidal Harpoon** | `ryujin.harpoon` | -- / 44 | – | – | – | +0.46 | 3 + 6 | – |
| Weapon, the trident out there | **Lightning Recall** | `ryujin.recall` | -- / 34 | – | – | – | – | 4 + 2 | – |
| Forward + Weapon or Special, the trident standing | **Storm Blink** | `ryujin.blink` | 14 / 14-18 / 48 | 30 (34) | Mid 36 | 13 | +0.00 | 4 + 5 | launches, hits a lying foe, nothing stops it 13 to 19, cannot be hit 0 to 12 |
| Down + Weapon | **Shaft Sweep** | `ryujin.sweep` | 14 / 14-17 / 40 | 24 (28) | Low 14 | 10 | +0.53 | 4 + 5 | launches, hits a lying foe |
| Up + Weapon, Back + Kick, or Weapon after a launch | **Fork Intercept** | `ryujin.fork` | 12 / 12-17 / 42 | 26 (29) | Mid 10 | 9 | +0.30 | 4 + 5 | launches |
| by itself, when the fork has caught somebody | **Dragon's Claim** | `ryujin.claim` | 14 / 14-17 / 42 | 27 (30) | Mid 32 | 13 | +0.44 | 4 + 5 | knocks down, hits a lying foe |
| **Special**, 25 Rage | **Stormfall** | `ryujin.storm` | 18 / 18-21 / 46 | 29 (33) | Overhead 36 | 13 | +1.49 | 6 + 4 | launches, hits a lying foe, nothing stops it 5 to 20, armour 0 to 4 |
| Weapon in the air | **Angled Plunge** | `ryujin.plunge` | 10 / 10-28 / 40 | – | Overhead 17 | 11 | – | 2 + 2 | knocks down |
| Punch | **Fork Prod** | `ryujin.jab` | 10 / 10-11 / 28 | 17 (19) | High 8 | 7 | +0.31 | 2 + 3 | – |
| ... Punch | **Horn Rake** | `ryujin.rake` | 13 / 13-15 / 36 | 22 (25) | Overhead 13 | 9 | +0.41 | 4 + 5 | – |
| Forward + Punch | **Stepping Prod** | `ryujin.step` | 13 / 13-15 / 36 | 22 (25) | High 13 | 9 | +0.61 | 4 + 5 | – |
| Down + Punch | **Shin Prod** | `ryujin.lowJab` | 10 / 10-11 / 28 | 17 (19) | Low 8 | 6 | +0.27 | 2 + 3 | – |
| Down + Punch, foe on the floor | **Fork Pin** | `ryujin.pin` | 14 / 14-17 / 38 | 24 (27) | Mid 14 | 10 | +0.30 | 4 + 5 | hits a lying foe |
| Punch in the air | **Falling Prod** | `ryujin.airJab` | 8 / 8-14 / 28 | – | Overhead 9 | 7 | – | 2 + 2 | – |
| Kick | **Front Kick** | `ryujin.kick` | 9 / 9-10 / 27 | 16 (18) | Mid 7 | 6 | +0.33 | 2 + 3 | – |
| ... Kick | **Dragon Vault** | `ryujin.vault` | 14 / 14-16 / 38 | 23 (26) | Overhead 13 | 9 | +1.24 | 5 + 3 | – |
| Forward + Kick | **Push Kick** | `ryujin.push` | 10 / 10-12 / 30 | 18 (20) | Mid 8 | 7 | +0.42 | 2 + 3 | – |
| Down + Kick | **Low Kick** | `ryujin.lowKick` | 9 / 9-10 / 27 | 16 (18) | Low 7 | 6 | +0.31 | 2 + 3 | – |
| Kick in the air | **Drop Kick** | `ryujin.airKick` | 6 / 6-15 / 28 | – | Overhead 5 | 5 | – | 3 + 5 | – |

The throw, the roll, the back step, the kunai and Kage's own great kicks are as with every weapon; the Turning Side Kick has links of this one. Damage is at level 1 and with the shaft. **Levels** make it heavier more than quicker (`levelSpeed` .3); he walks at .92 of the common speed.

### What follows what

| After | Weapon | Punch | Kick |
| --- | --- | --- | --- |
| Shaft Check | Straight Thrust | Horn Rake | Front Kick |
| Straight Thrust | Prong Sweep | Horn Rake | Push Kick |
| Prong Sweep | Fork Intercept | Horn Rake | Dragon Vault |
| Tidal Surge | Prong Sweep | Horn Rake | Dragon Vault |
| Butt Strike | Tidal Surge | Stepping Prod | Push Kick |
| Shaft Sweep | Fork Intercept | Horn Rake | Dragon Vault |
| Fork Intercept | Prong Sweep | Horn Rake | Dragon Vault |
| Dragon's Claim | Tidal Surge | Fork Pin | Push Kick |
| Stormfall | Fork Intercept | Horn Rake | Dragon Vault |
| Storm Blink | Fork Intercept | Horn Rake | Dragon Vault |
| Fork Prod | Straight Thrust | Horn Rake | Front Kick |
| Horn Rake | Prong Sweep | Stepping Prod | Push Kick |
| Stepping Prod | Straight Thrust | Horn Rake | Dragon Vault |
| Shin Prod | Shaft Sweep | Horn Rake | Low Kick |
| Fork Pin | Shaft Sweep | Shin Prod | Low Kick |
| Front Kick | Straight Thrust | Stepping Prod | Dragon Vault |
| Push Kick | Tidal Surge | Stepping Prod | Dragon Vault |
| Dragon Vault | Prong Sweep | Horn Rake | Turning Side Kick |
| Low Kick | Shaft Sweep | Horn Rake | Front Kick |

With a direction held the next blow is that direction's own, as with every weapon. But out of a blow that has thrown the foe up (Prong Sweep, Shaft Sweep, Stormfall) Weapon is the fork whatever way the stick is held. A direction that would begin the same blow over again gives its link instead. The Special goes out of any blow that landed, a jump out of every launcher, a dash or the guard with the next blow and not before (`committed`).

## Shaft and points

- **All of the shaft strikes, at full damage.** A foe who gets inside the fork is hit like any other. (Before, the inner part did 0.7.)
- **The points**, the outer 38 % of the line from the front hand, do **1.3 times** as much, with lightning in the gaps. That is a foe about 1.6 m away or more. It is `tipZone` and `tipDamage` in `RyujinStyle`.
- **Butt Strike** puts whoever is too near back out there: 4.2 m/s of push, and Weapon after it is the Tidal Surge.

## The trait: Fork Intercept and Dragon's Claim

| | |
| --- | --- |
| **The press** | Up + Weapon, Back + Kick, or Weapon out of anything that has thrown the foe up |
| **The sign** | While somebody in the air is within its reach, a spark runs from horn to horn of the fork |
| **It draws in** | From its first frame on whoever is in the air up to 2.8 m ahead and 3.6 m up comes to the horns, at 8 m/s at most; a heavy foe more slowly |
| **It catches** | Anybody off the ground: launched, falling, jumping, dashing. He hangs between the horns |
| **It goes on** | Into **Dragon's Claim** by itself after 4 frames, or after 3 with any blow pressed. He is levered down before him and the fork goes through |
| **Instead** | The first frame the catch allows it, a dash or the guard takes him out of it as out of any blow that landed |
| **One who stands** | is thrown up by it. Weapon again is the Prong Sweep under him, and Weapon again the catch |
| **What stops it** | A guard, armour that holds, a foe who has been struck 5 times in the air in this combo |

In code: `catchMoves`, `catchAnyAir` and `catchKb` in the style; `DrawToHorns`, `HoldOnHorns` and `ClaimCaught` in `RyujinMoves.Fighter.cs`, asked for by the frames of the two moves; `Fighter.InTheAir` says who counts. `Fighter.SkyPrey` is the sign.

**Ways there:** Weapon four times. Down + Weapon, Weapon. Up + Weapon, Weapon, Weapon. Special, Weapon. Or a foe who jumps.

## The trident out of his hands

`RyujinMoves.Trident.cs`. Forward + Weapon and Back + Weapon both begin with the fork drawn back. With the button still down there (frame 8 of the surge, 7 of the butt, and 5 frames more) it is neither of them but the **Tidal Harpoon**.

| | |
| --- | --- |
| **The throw** | 44 frames, out of his hand on 18, 18 m a second, level at 1.05 m. 26 damage, a heavy blow on posture |
| **Through him** | It goes through the first foe it meets and stands in the deck behind him, and he is **held to it** while he reels (62 frames). Guarded, it drops in front of the guard. Meeting nobody it stands after 6.2 m, or at the edge of the stage |
| **The storm conduit** | Where it stands lightning strikes round it: first after 34 frames, then every 52. 7 damage, 1.45 m to both sides, and a reel of 20 frames. Two lines run out along the deck before each. It stands 330 frames at the most, then it comes home by itself |
| **Meanwhile** | He has his fists (the bare-hand set and its drawings): Punch and Kick are quick, short and light, and they work under the lightning |
| **Weapon: Lightning Recall** | He puts out his hand and it comes back to him at 25 m a second, butt first, **through whoever is between**: 17 damage, and the foe comes along off his feet. If it has brought somebody, he goes straight on into the **Fork Intercept**, and the horns have him |
| **Forward + Weapon, or Special: Storm Blink** | He is gone from the first frame, out of reach until 12, and there on 8 with both fists on the shaft, 0.85 m short of it. On 14 it comes up out of the deck in a **Dragon's Claim from below**: 36 damage, launches. It costs no Rage |
| **Lost** | Launched or floored, he keeps it out there and takes it when he stands. A new round puts it in his hands |

In code: `HoldBlow.into` (`Fighter.HeldBlows.cs`) for the press, `Fighter.Trident` and `TridentAge` for where it is, `WeaponLeft` for the empty hands, `Vfx.ThrownFx` for its picture out there.

## The Special: Stormfall

25 Rage. He leaps with the fork behind his head, and nothing stops him from frame 5 to 20, and is still in the air, stretched out behind the shaft, as the points go through the foe; then he drops into the widest lunge he has. It is the largest picture of the set and the most any single blow of this weapon does. It throws the foe up, and Weapon catches him.

## The rage art

**Storm Sovereign** (龍神降臨), 360 frames, 42 damage before his weapon and gear. `RageArts/StormSovereignArt.cs` has the beats and the places; the effects are `Vfx.RyujinArt.cs`, `Vfx.RyujinArtDragon.cs` and `Vfx.RyujinArtShapes.cs`, the backdrop is `StormSovereignScene.cs` and the knock-out `Hud.StormSplit.cs`. It has no clip of its own: the moves' clips stand in. Dark and dry until the catch, as with every blow of this weapon; the storm is what the catch sets free. The dragon is a head from the front, and it has no body: nothing coils or dives.

| Frame | Kage | Seen | Blow |
| --- | --- | --- | --- |
| 3 to 31 | The Tidal Surge's slide in (`ryujin.impale`) where there is way to go, then the spin of the Prong Sweep. With a wall close behind him he goes through to the foe's other side | The stage as it was | – |
| 32 | `ryujin.prongs`, its strike; he stands 1.55 m off | Three dry lanes. The backdrop opens: a great gate in black surf, cliffs, a low ceiling of cloud. The foe flies to 2.25 m | 5 |
| 56 to 87 | In under it, on the deck; `ryujin.fork` held low | The foe falls | – |
| 88 | `ryujin.fork`, its strike; the next drawing is held | The horns have it at 1.25 m. The first bolt, straight down into the fork; the sky goes off and it rains | 5 |
| 107 | Holds | A dragon's head, as high as the gate, comes out of the cloud; its jaws fall open | – |
| 124, 150, 176 | The fork sinks for 7 frames (the first drawings of `ryujin.claim`) and is thrown up again | The jaws shut. Five rungs run up each gap of a great fork; bolts go out from the four long fangs, each side the mirror of the other | 4, 4, 4 |
| 214 to 226 | Levers it down: the windup of `ryujin.claim` | The head draws back into the cloud | – |
| 228 to 239 | Slides back on his knees to 1.75 m (`ryujin.impale`) | – | – |
| 240 to 251 | Waits, 12 frames | The clouds part over the foe and the rain stops | – |
| 258 | `ryujin.claim`, its strike | Three ruled pillars, 0.84 m apart: an ivory lance, and two frames later a violet horn on either side. RYUJIN | 20; 12 on everybody else on the deck within 3.2 m |
| 306 to 360 | Comes up, `Idle` | The pillars have thinned away in 46 real frames | – |

**A knock-out** takes the frame 0.20 s after the last blow. Two seams run down it in ink and violet, the middle is thrown down 70 and the sides up 45, lightning goes across the two gaps for 0.45 s, and it runs down the screen as rain: 1.2 s in all. With flashes reduced the glow and the flashes are at 0.4 or less and the bolts hardly jump.

**Sounds** (`art_ryujin_...`): `slide` 3, `haul` 26, `prongs` 32, `under` 62, `fork` 84, `catch` and `rain` 88, `awake` 107, `jaws` 124, `rungs` 124, 150 and 176, `lever` 214, `floor` 226, `back` 228, `part` 240, `drive` 252, `claim` and `pillars` 258, and with a knock-out `split` 258, which waits for the screen by itself.

## Drawings and takes

No `planted`, no hips held still: the takes' own feet, hips and shoulders carry him. No two blows show the same stretch of a take.

- **The feet.** The foot that bears him stands still: `Way` in the C# is worked out from it, frame by frame, and no foot that is down moves more than 6 cm. Where the take stands on the spot he skips in, 5 cm off the deck (`HOP`), and where the feet have changed places he hops back into the stance. The Tidal Surge is a slide on his knees. Stormfall begins with one long stride between two drawings, which `WeaponFeetReport` counts as a slide.
- **The weight.** At contact his hips are as low as in the stance or lower and over the front foot (`sink`). Kicks stand on a bent leg; the vault and Stormfall are in the air.

`harpoon`, `recall` and `blink` are new, and every blow of the Weapon button has four or five drawings of windup, lifted, drawn back, held and sent (`hauled` in `kage_hauled.py`). The source frames below are the stretch each is cut from.

| Clip | Take, source frames |
| --- | --- |
| `check` | `Great Sword Pack/great sword slash` 7 to 26 |
| `thrust` | `Agile/Thrust Slash` 11 to 35 |
| `prongs` | `Great Sword Pack/great sword high spin attack` 11 to 22, then `Pro Magic Pack/Standing 1H Magic Attack 03` 19 to 46 |
| `impale` | `Great Sword Pack/great sword slide attack` 4 to 43 |
| `butt` | `Agile/Stabbing` 12 to 36 |
| `sweep` | `Great Sword Pack/great sword slash (5)` 2 to 20 |
| `fork` | `Pro Magic Pack/Standing 2H Cast Spell 01` 17 to 46 |
| `claim` | `Pro Magic Pack/Standing 2H Cast Spell 01` 44 to 44, then `Pro Magic Pack/Standing 1H Magic Attack 01` 12 to 59 |
| `storm` | `Great Sword Pack/great sword jump attack` 7 to 29, then `Great Sword Pack/great sword slash (2)` 54 to 57 |
| `plunge` | `Pro Sword and Shield Pack/sword and shield attack` 20 to 36 |
| `airJab` | `Agile/Thrust Slash` 51 to 69 |
| `jab` | `Great Sword Pack/great sword attack` 6 to 24 |
| `rake` | `Pro Magic Pack/Standing 2H Magic Attack 02` 13 to 53 |
| `step` | `Polearm/Bayonet Stab` 13 to 43 |
| `lowJab` | `Pro Magic Pack/Standing 2H Magic Attack 05` 12 to 33 |
| `pin` | `Pro Magic Pack/Standing 2H Magic Area Attack 01` 24 to 48 |
| `kick` | `Pro Melee Axe Pack/standing melee attack kick ver. 1` 11 to 28 |
| `push` | `Great Sword Pack/great sword kick (2)` 8 to 31 |
| `vault` | `Bosses/Flip Kick(1)` 16 to 47 |
| `lowKick` | `Capoeira/rasteira 1` 7 to 28 |
| `airKick` | `Drop Kick` 28 to 85 |

`Idle` is `great sword idle (3)` with his trunk further over the front knee, `Walk` `great sword walk`. `Run`, `Crouch`, `Jump`, `Block`, `Parry`, `HitRecoil` and `BackStep` are the takes they were, drawn from the lower stance. `Throw`, `Grab`, `Roll` and the four unarmed finishers are borrowed from `KageCombat`. The clips also carry the spear family's move names, because the game's set test plays the family's moves on every set of the family; with Ryūjin in hand no button plays one of them.

## Hit and picture

The poses of the C# are solved from the finished drawings, and the steps (`Way`) from the sheets as they lie in the project (`D:/kage_renders/act3-pacing/shipfix.py`), so the foot he stands on stays where it is.

## Proof in the fight

`Kage.Tests.WeaponFeelReport`, with hit-stop: press to first contact 12 f, then a blow every 32.3 f (longest wait 42), 1 of 68 presses met nobody, longest helpless 44 f. In the first pass: first contact 8, a blow every 17.8. `WeaponTrickCheck`: 19 of 19 hold. No EditMode or PlayMode test was run, and nobody has played it by hand.

## Changing something

- **Frames:** the windows and lengths stand in `RyujinMoves.cs` and in the table `MOVES` of `kage_ryujin.py`. Change both and draw the clip again.
- **Poses** in the C# were solved from the drawings. A clip that is drawn again needs its lines solved again.
- **Sheets** are at half scale and thinned to 30 and 34 drawings a second; a strike and the five drawings before it are whole.
