# Nisshoku, the eclipse crescents: the move sheet

The contract between Nisshoku's fight, its drawings and its effects, made again on 2027-01-01 ([the overhaul](../act3-weapon-overhaul.md)), and given two paces on the same day ([Pacing](../act3-weapon-overhaul.md#pacing)). The fight is `Combat/Styles/NisshokuMoves.cs`, `NisshokuMoves.Moon.cs`, `NisshokuStyle.cs` and `Combat/Fighter.Nisshoku.cs`, the drawings are `Tools/kage_combat/characters/kage_nisshoku.py`, the model is `kage_nisshoku_parts.py`, the sheets are in `Assets/Kage/Art/Sprites/KageNisshoku`. The effects are `VFX/Weapons/NisshokuFx.cs` ([brief](../weapon-vfx/nisshoku.md)). Where this page and the code differ, the code is right.

**What he is:** a dancer of sun and moon. Capoeira legs, a crescent round each fist, and never a straight line: every blow is a turn or a step through, and the next one comes out of it.

**Two paces.** The **moon** is quick and low and never where it was: contact after 5 to 8 frames, and on the way he goes under the answer. It hardly hurts, and it stores. The **sun** is hauled up, held, and let fall: 12 to 17 frames, a hit-stop of 8 to 13, two or three times the damage, and it spends. Quick, quick, and then one slow thing that counts.

## The weapon in the hand

Two crescents with a fist inside each, on a wrapped bar across the open side. The **moon** is silver with a night sky in it, the **sun** black iron and gold with feathers of fire, and each has the black disc of the eclipse in the middle of its arc.

- **Hands:** the moon is in the left, the lead hand (`BladeN`, `Off_*` in the manifest), the sun in the right, the rear one (`Blade`, `Blade_*`). When he turns round the picture is mirrored and the two points with it, so the moon leads and the sun stays behind whichever way he faces.
- **Reach:** the arc is 0.29 m from the middle of the fist, 0.25 m past the knuckles. In the game a crescent is one line of 0.21 m that starts 0.08 m from the middle of the fist (`NisshokuMoves.BladeLength`). The horns are drawn and do not strike. Moves that use both hands are one hit, whichever meets the foe.
- **It wheels.** A crescent lies along the forearm of every drawing, in kicks and falls as well, and `wrist` and `off_wrist` turn it in the fist through a blow.
- **Stance:** low and open, the weight going forward and back over both feet as in a ginga that has not begun, the moon before his face, the sun trailing behind his hip.
- His sheathed sword stays at his hip, as in every other set of his.

## The trait: Eclipse

| | |
| --- | --- |
| **Stores a charge** | Each moon blow that lands: Moon Hook, Moon Retreat, Moon Ankle Cut, Moon Tap, Moon Dip, Moon Cartwheel, Moon Swat, and every cut of the moon while it wheels out there. Two at the most |
| **Spends one** | Each sun blow that lands: Sun Uppercut, Sun Launcher, Sun Wheel, Sun Flare, Sun Press. It does 1.5 times its damage and throws the foe up, whatever it does without a charge |
| **The bounce** | Sure, once in a combo |
| **Total Eclipse** | A blow of both crescents (Crossing Eclipse, Corona, Fallen Eclipse, Overlapping Dive) with **two** charges. It uses both up, and 5 frames after it a wave goes out: 14 damage, 1.9 m round the place, up and away with a bounce. On the ground it goes whether the blow meets anybody or not, from its first live frame. The dive lets it go where it lands or is guarded |
| **The way there** | With two charges, Weapon with no direction after a moon blow that landed is the Crossing Eclipse and not the sun. So **Weapon, Punch, Weapon** and **Punch, Punch, Weapon** end in a Total Eclipse |
| **Dash** | Out of a blow of the **moon** that landed, from the frame after the hit (`dashCancelMoves`). Out of the sun it opens with the next blow (`committed`) |
| **Keeps them** | Back + Weapon, also out of a string. Kicks, throws and a blow of both hands with fewer than two leave them alone |
| **Spends nothing** | A sun blow that misses or is guarded |
| **Loses them** | A clean hit taken, a throw taken, a new round. A blow he guards does not |
| **How one sees it** | One: a rim of moonlight on the sun crescent. Two: a whole ring of light round both, with rays |

In code: `chargeMoves`, `chargeMax` 2 and `chargeSpends` of `WeaponStyle`, counted by Fighter.Style.Hooks.cs; `CancelWhen.FullCharge` for the way there; `Fighter.TotalEclipse`, called by the moves on their first live frame. What a charge throws, metres a second away and up: Uppercut 0.7, 7.4; Launcher 0.6, 8; Wheel 1.6, 6.4; Flare 0.6, 7.2; Press 1.4, 6.2. That is high enough for the next slow blow to meet him on his way down.

## The moon in the air

`NisshokuMoves.Moon.cs`. **Weapon held**, or **Forward + Weapon held**: at the top of the hook's windup (frame 4, and 7 more) or the wheel's (7, and 5 more) it is not that blow but the **Orbiting Crescent**.

| | |
| --- | --- |
| **The throw** | 26 frames, out of his hand on 10, 13 m a second at 1 m over the deck. It goes 2.9 m, or stops 0.3 m past the first it meets |
| **It wheels** | In its place, for 240 frames. Every 20 frames it cuts whoever is within 0.66 m: 4 damage, a reel of 17, and **each cut stores a charge**. So whoever stands there fills both by himself |
| **Meanwhile** | He fights on **one-handed, with the sun and his legs**, in a set of drawings of his own (`Idle@sun` and 19 more). What needs the moon becomes what does not (`WithoutMoon`): Punch is the Sun Flare, Down + Punch and Down + Weapon the Sun Press, in the air the Orbit Kick. Forward + Weapon and Up + Weapon are the sun's anyway. A cut out there counts as a blow that landed, so the sun's links are open |
| **Weapon, or Special: Total Eclipse** | Out of his hands. He opens his arms as wide as they go; from frame 7 on **everything between him and the moon is drawn to the middle**, and on 17 the two are clapped shut: 36 damage, and an eighth more for each charge in hand, posture x 2.8, 0.95 m round the middle and along the moon's way, up and away with a bounce. Light blows do not get him out of it. It costs no Rage |
| **Back + Weapon: Moon Comes Home** | The back flip of the Moon Retreat with an empty hand. The moon comes home through whoever is between, and the charges stay |
| **By itself** | It comes home after its time, or when he is more than 7 m away. Launched, floored or thrown he simply has it again |
| **How one sees it** | The crescent itself wheels there with two thin arcs behind its horns and a ring as wide as it cuts. Gold on its edge says: shut it now |

In code: `HoldBlow.into` for the press, `Fighter.MoonAway`, `MoonStays` and `EclipseReady` for where it is, `SpriteRoster.SunAlone` for the drawings, `Vfx.ThrownFx` for its picture.

## The moves

Frames are the game's, 60 a second. *Links* is the first frame the next blow may start on after a hit, in brackets after a guarded one; a blow that met nobody is carried through to the end. *Stop* is the hit-stop. *Step* is how far the move carries him before it lands, in metres, when nobody is in the way. *Drawings* are those of the windup and those of the follow-through; between them lies contact. *Armour* holds against light blows, *nothing stops it* against all of them: they still hurt.

| Press | Move | Id | Startup / live / total | Links | Level, damage | Stop | Step | Drawings | |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Weapon | **Moon Hook** | `nisshoku.hook` | 6 / 6-7 / 20 | 9 | High 5 | 4 | +0.45 | 2 + 3 | – |
| ... Weapon | **Sun Uppercut** | `nisshoku.upper` | 14 / 14-16 / 38 | 24 (28) | Mid 14 | 9 | +0.50 | 4 + 5 | – |
| ... ... Weapon | **Crossing Eclipse** | `nisshoku.eclipse` | 17 / 17-20 / 46 | 31 (35) | Mid 21 | 12 | +0.62 | 4 + 5 | knocks down |
| Forward + Weapon, or Weapon out of a dash | **Sun Wheel** | `nisshoku.shoulder` | 16 / 16-19 / 42 | 27 (31) | High 17 | 10 | +1.02 | 4 + 5 | – |
| Back + Weapon | **Moon Retreat** | `nisshoku.retreat` | 8 / 8-9 / 33 | 26 | Mid 5 | 4 | +0.01 | 2 + 7 | cannot be hit 10 to 24 |
| Down + Weapon | **Moon Ankle Cut** | `nisshoku.ankle` | 8 / 8-9 / 23 | 11 | Low 5 | 4 | +0.30 | 2 + 3 | hits a lying foe, cannot be hit 3 to 7 |
| Up + Weapon | **Sun Launcher** | `nisshoku.launch` | 15 / 15-17 / 42 | 26 (31) | Mid 15 | 10 | +0.42 | 4 + 5 | launches |
| Weapon in the air | **Overlapping Dive** | `nisshoku.dive` | 10 / 10-26 / 38 | – | Overhead 14 | 10 | – | 2 + 3 | knocks down |
| **Special**, 25 Rage | **Corona** | `nisshoku.corona` | 18 / 18-21 / 48 | 32 (36) | Mid 30 | 13 | +0.55 | 4 + 5 | launches, armour 4 to 17 |
| Weapon, or Forward + Weapon, **held** | **Orbiting Crescent** | `nisshoku.orbit` | -- / 26 | 17 | – | – | +0.03 | 2 + 5 | – |
| Weapon or Special, the moon out there | **Total Eclipse** | `nisshoku.implode` | 17 / 17-19 / 46 | 29 (33) | Mid 8 | 12 | +0.11 | 4 + 5 | launches, armour 4 to 17 |
| Back + Weapon, the moon out there | **Moon Comes Home** | `nisshoku.home` | -- / 33 | 26 | – | – | -1.12 | 2 + 7 | cannot be hit 10 to 24 |
| Punch | **Moon Tap** | `nisshoku.tap` | 5 / 5-6 / 16 | 8 | High 3 | 3 | +0.36 | 2 + 3 | – |
| ... Punch, or Down + Punch | **Moon Dip** | `nisshoku.dip` | 6 / 6-7 / 17 | 9 | Mid 3 | 3 | +0.26 | 2 + 3 | cannot be hit 1 to 5 |
| ... ... Punch | **Moon Cartwheel** | `nisshoku.au` | 13 / 13-15 / 28 | 18 | Mid 6 | 5 | +1.16 | 5 + 3 | cannot be hit 2 to 10 |
| ... ... ... Punch | **Sun Flare** | `nisshoku.flare` | 12 / 12-14 / 32 | 21 (24) | High 9 | 8 | +0.45 | 4 + 5 | – |
| Forward + Punch | **Sun Press** | `nisshoku.press` | 14 / 14-16 / 38 | 24 (28) | Mid 12 | 9 | +0.75 | 4 + 5 | – |
| Down + Punch, foe on the floor | **Fallen Eclipse** | `nisshoku.pin` | 14 / 14-17 / 36 | 24 (27) | Mid 11 | 9 | +0.20 | 4 + 5 | hits a lying foe |
| Punch in the air | **Moon Swat** | `nisshoku.swat` | 5 / 5-9 / 19 | – | Overhead 4 | 3 | – | 2 + 3 | – |
| Kick | **Half Moon Kick** | `nisshoku.snap` | 6 / 6-7 / 20 | 9 | High 3 | 3 | +0.34 | 2 + 4 | – |
| ... Kick | **Falling Hammer Kick** | `nisshoku.turn` | 10 / 10-12 / 28 | 17 (20) | Mid 8 | 7 | +0.40 | 2 + 4 | cannot be hit 4 to 8 |
| ... ... Kick, or Back + Kick | **Armada** | `nisshoku.heel` | 8 / 8-9 / 30 | 14 | High 6 | 6 | +0.42 | 2 + 4 | knocks down, cannot be hit 12 to 20 |
| Forward + Kick | **Shove Kick** | `nisshoku.shove` | 7 / 7-8 / 22 | 11 | Mid 3 | 4 | +0.28 | 2 + 3 | – |
| Down + Kick | **Low Sweep** | `nisshoku.sweep` | 7 / 7-8 / 24 | 12 | Low 3 | 4 | +0.36 | 2 + 3 | knocks down, hits a lying foe |
| Kick in the air | **Orbit Kick** | `nisshoku.airKick` | 5 / 5-8, 13-16 / 30 | – | Overhead 2 + 3 | 3/4 | – | 2 + 3 | knocks down |

**Damage** is at level 1, without a charge. The Crossing Eclipse, the Overlapping Dive, the Armada, the Low Sweep and the second turn of the Orbit Kick knock down, the Sun Launcher and Corona throw up. The Total Eclipse's own 8 are for whoever stands at his chest; the 36 are what shuts. Corona costs 25 rage. **Levels** make him heavier and quicker in like parts (`levelSpeed` .6). The throw, the roll, the back step, the kunai and Kage's three great kicks (Up + Kick, Kick again, Dash + Kick) are as with every weapon. There is no finisher of its own. [The rage art](#the-rage-art) is below.

### Links

After a blow that landed. A held direction branches a link to that direction's move, Special is Corona out of anything, and with two charges Weapon after a moon is the Crossing Eclipse.

| After | Weapon | Punch | Kick |
| --- | --- | --- | --- |
| Moon Hook | Sun Uppercut | Moon Dip | Half Moon Kick |
| Sun Uppercut | Crossing Eclipse | Moon Dip | Falling Hammer Kick |
| Crossing Eclipse | Sun Wheel | Fallen Eclipse | Armada |
| Sun Wheel | Moon Hook | Moon Cartwheel | Falling Hammer Kick |
| Moon Retreat | Sun Wheel | Sun Press | Shove Kick |
| Moon Ankle Cut | Sun Launcher | Moon Cartwheel | Low Sweep |
| Sun Launcher | Crossing Eclipse | Moon Tap | Falling Hammer Kick |
| Moon Tap | Sun Uppercut | Moon Dip | Half Moon Kick |
| Sun Flare | Crossing Eclipse | Sun Press | Falling Hammer Kick |
| Moon Dip | Sun Launcher | Moon Cartwheel | Low Sweep |
| Moon Cartwheel | Sun Wheel | Sun Flare | Falling Hammer Kick |
| Sun Press | Moon Hook | Moon Tap | Falling Hammer Kick |
| Fallen Eclipse | Moon Hook | Moon Dip | Half Moon Kick |
| Corona | Crossing Eclipse | Moon Tap | Falling Hammer Kick |
| Total Eclipse | Sun Wheel | Moon Tap | Falling Hammer Kick |
| Half Moon Kick | Sun Uppercut | Moon Cartwheel | Falling Hammer Kick |
| Falling Hammer Kick | Crossing Eclipse | Moon Dip | Armada |
| Shove Kick | Sun Wheel | Sun Press | Falling Hammer Kick |
| Armada | Sun Wheel | Moon Cartwheel | Low Sweep |
| Low Sweep | Sun Launcher | Fallen Eclipse | Falling Hammer Kick |

- Sun Uppercut, Sun Launcher, Corona and the Total Eclipse let him jump after the foe from frames 25, 25, 30 and 28. In the air Punch goes on into Weapon or Kick, and Kick into Weapon.
- Moon Retreat strikes on 8, is out of reach on 10 to 24 and 1.1 m further back by 24. From 26 Weapon brings him a metre back in behind the Sun Wheel.

### Strings to know

- **Weapon x3:** Moon Hook, Sun Uppercut (it spends the hook's charge, and he goes up), Crossing Eclipse on his way down.
- **Weapon, Punch, Weapon:** hook, under his arm, and both: Total Eclipse.
- **Punch x3:** the dance. Over (Moon Tap), under (Moon Dip), round (Moon Cartwheel, through whatever he answers with); both charges are in hand, and a fourth Punch is the Sun Flare that spends one, Weapon the eclipse that spends both.
- **Kick x3:** half moon, falling hammer, armada, and flat under the answer. Punch out of any of them is a moon again.
- **Down + Weapon, Weapon, Weapon:** the moon low, the sun high, and both on his way down.
- **Weapon held, Forward + Weapon, Weapon:** the moon out behind him, the sun from in front, and shut.
- **Weapon, Back + Weapon, Weapon:** in, out over his own back, and in again with both charges in hand.

## The rage art

**Total Eclipse, 皆既日蝕** (Legendary; the word is ECLIPSE). 348 frames, 5.8 seconds, 42 damage. Not to be confused with the Total Eclipse of his two charges, which is the wave of a move. The code is `Combat/RageArts/TotalEclipseArt.cs`, the effects `VFX/Weapons/Vfx.NisshokuArt.cs`, `Vfx.NisshokuArtBlows.cs` and `Vfx.NisshokuArtShapes.cs`, the sky `Stage/ArtScenes/TotalEclipseScene.cs`, the knock-out `UI/Hud.CrescentShutter.cs`. It has no clip of its own yet: it is played in the clips named below, each timed so that its striking drawing is on screen on the frame of the blow.

| Frame | What Kage does | What is seen | Blow |
| --- | --- | --- | --- |
| 1 to 13 | Lifts the moon to the sky (`launch`) | A glint on both crescents | |
| 14 to 29 | Skips in (`hook`) | | |
| **30** | Moon Hook. He draws the foe along with him | The sky opens: indigo night with the silver crescent to the left, burnt amber with the feathered one to the right, a seam of twilight between. A silver crescent begins to run round the foe | 4 |
| **58** | Sun Uppercut (`upper`) | A feathered arc of gold, and a golden crescent runs round the foe against the silver one | 5 |
| **86** | Sun Launcher (`launch`) | The foe goes up 1.55 m | 5 |
| 112 | | It meets the deck and bounces. Two crescents skate out over the deck, silver to the left and gold to the right | |
| **126** | Moon Retreat (`retreat`) takes it out of the bounce, and carries him off | Splinters of every colour. The rings are drawn in | 4 |
| **154** | Sun Wheel (`shoulder`), a leap back in | The foe goes up and hangs at 1.35 m | 5 |
| 179 | Leaps over it (`dive`) | The camera goes up with him | |
| **206** | Overlapping Dive, both crescents | Silver and gold arcs side by side | 4 |
| 212 | Lands in a low lunge | The foe is on the deck. The two rings stand up round it as the halves of one | |
| 222, 229, 236 | Stands still, and so does everything else | The sky shuts by three notches and the rings with it, a light where the horns meet | |
| 238 | Turns once round himself (`eclipse`) | Silver and gold run round him | |
| **252** | Crossing Eclipse | Both arcs shut into a black disc with a corona as thin as a hair, overhead and behind the foe. A sunset stands all along the horizon. A crescent runs 2.8 m along the deck each way. The foe flies | 15, and 10 to everybody else within 2.8 m |
| 252 to 317 | Holds the end of the blow and comes up | The disc stands for half a second, parts along the seam into two thin crescents, and is gone | |
| 318 to 348 | His stance (`Idle`) | | |

**How near the sky is** goes by the blows, 0 to 1: .13, .27, .41, .54, .67, .79, then .86, .93 and .985 in the stillness, and 1 (`TotalEclipseArt.Progress`).

**Knock-out.** 0.2 seconds after the last blow the whole frame is cut along an S of two crescents through the place of the blow. The left half is cold, the right half warm. Each turns 24 degrees against the other, with the dark between them and a rim of every colour. They hang for a third of a second, swing home and fade: 1 second in all.

**Walls.** The foe is pulled in far enough that Kage has room behind him for the back flip: he stays 1.25 m from the end of the stage, and the foe 1.6 m from the other end from the bounce on.

**Sound** (`art_nisshoku_*`, recipes in `Tools/sfx/foley/rage_arts.py`): `raise` 6, `hook` 30, `haul` 46, `flare` 58, `launch` 86, `bounce` 112, `wane` 126, `flip` 130, `wheel` 144, `wax` 154, `leap` 179, `dive` 206, `deck` 212, `click` 222, 229 and 236, each higher, `turn` 238, `totality` and `corona` 252, and `shutter` 252 with a knock-out only.

Nobody has seen it running yet.

## Drawings and takes

The take moves him: its own footwork, hips and shoulders. `bend` leans the trunk further into some blows, `stand` sinks Sun Uppercut and Moon Tap into a lunge, and limbs are aimed in two: the low arm of Moon Ankle Cut, and Corona, whose star is the blow.

**He never slides.** Into a blow of the moon he hops, 10 cm off the deck (`HOP`); into one of the sun he steps with the lift, and leaves the deck only for the way down. He lands with the contact, and from then on the foot that stands stays where it came down and carries him. Back into his stance he changes feet in one low hop (`steps` in render.py).

The moon has two exposures of windup, the coil held for one. The sun's blows and those of both hands have four, lifted, drawn back, held and sent, and five after contact (`hauled` in `kage_hauled.py`, over the same stretch of the take). The frames of a drawing are spread by the time it is on show (`MOVES` in the character file).

| Clip | Take, source frames | Strike | What one sees |
| --- | --- | --- | --- |
| `nisshoku.hook` | `Capoeira/meia lua de frente` 5 to 24 | 2 | he skips in, the left side whips round from behind his hip |
| `nisshoku.upper` | `Unarmed/Back Flip To Uppercut` 78 to 96 | 2 | down into a lunge over the front knee, the sun from behind him up through the foe |
| `nisshoku.eclipse` | `sword and shield slash (2)` 47 to 103 | 3 | a turning leap, both arms over him, down onto one knee |
| `nisshoku.shoulder` | `sword and shield attack (2)` 5 to 21 | 2 | a running leap, the sun like a wheel over the shoulder |
| `nisshoku.retreat` | `akari:Standing Backflip` 3 to 64 | 2 | the arms that throw him into the flip cut first |
| `nisshoku.ankle` | `Capoeira/troca 1` 13 to 42 | 2 | flat out over the deck on one hand, the moon from behind him past the foe's shins |
| `nisshoku.launch` | `Unarmed/Back Flip To Uppercut` 106 to 158 | 2 | off the deck, the sun right over his head |
| `nisshoku.corona` | `Pro Magic Pack/Standing 2H Magic Attack 05` 20 to 27, then `sword and shield attack` 17 to 40 | 2 | down on one knee, both crescents crossed behind his hip; then up in a star, one knee driven at the foe, the other leg straight behind, moon before him and sun flung out |
| `nisshoku.orbit` | `Pro Magic Pack/Standing 2H Magic Attack 02` 22 to 78 | 2 | bent back, and the moon goes off level from his open hand |
| `nisshoku.implode` | `Pro Magic Pack/Standing 2H Magic Attack 03` 7 to 118 | 4 | his arms as wide as they go, and clapped shut before his chest |
| `nisshoku.home` | `akari:Standing Backflip` 3 to 64 | 2 | the flip with an empty hand |
| `nisshoku.au` | `Capoeira/au to role` 17 to 74 | 5 | over both hands, legs in the air, and the moon round level as he comes up |
| `nisshoku.dive` | `Pro Magic Pack/Standing 2H Magic Attack 01` 20 to 44 | 2 | both over his head and down |
| `nisshoku.swat` | `Capoeira/ginga variation 2` 35 to 54 | 2 | legs tucked, the moon from behind him down onto the head below |
| `nisshoku.tap` | `Capoeira/queshada 2` 28 to 40 | 2 | a short lunge with both arms open |
| `nisshoku.flare` | `sword and shield slash (2)` 8 to 26 | 2 | from over the shoulder, forward and down |
| `nisshoku.dip` | `Capoeira/meia lua de compasso back` 14 to 31 | 2 | deep over the front knee |
| `nisshoku.press` | `sword and shield attack (3)` 9 to 28 | 2 | a long leap into a deep knee, the sun down to the foe's hip |
| `nisshoku.pin` | `Pro Magic Pack/Standing 2H Magic Attack 02` 15 to 76 | 2 | both down into a man on the floor |
| `nisshoku.snap` | `Capoeira/meia lua de frente` 18 to 47 | 2 | the left leg up and over before him |
| `nisshoku.turn` | `Capoeira/martelo do chau sem mao` 22 to 53 | 2 | head down, the right leg over it |
| `nisshoku.heel` | `Capoeira/armada to esquiva` 24 to 90 | 2 | a full turn, the left leg high, then flat under the answer |
| `nisshoku.shove` | `Capoeira/pontera` 9 to 29 | 2 | the right sole straight out |
| `nisshoku.sweep` | `Capoeira/chapaeu de couro` 11 to 31 | 2 | he sits down behind the leg |
| `nisshoku.airKick` | `akari:Hurricane Kick` 4 to 33 | 2, 6 | twice round over the foe |
| `Idle`, `Walk`, `Run`, `Crouch`, `Jump`, `Block`, `Parry`, `HitRecoil` | `sword and shield` idle, walk, run, crouch idle, jump, block idle, block, impact (3) | | the arms of his own stance |

The 20 clips that end in `@sun` are those above with the left hand empty (`off_carry`), drawn again: Idle, Walk, Run, Crouch, Jump, Block, Parry, HitRecoil, BackStep, and the blows he has without the moon.

`BackStep`, `Death`, `Launched`, `GetUp`, `Kunai`, `CompassHeel`, `ReturningHeel` and `TurningSideKick` are the takes every weapon of his has. `Throw`, `Grab`, `Roll` and the four unarmed finishers are borrowed from `KageCombat`. The clips also carry the twin family's move names, because the game's set test plays the family's moves on every set of the family.

**Steps** (`Way` in the C#): one smooth curve forward while he is off the deck, over by contact, and then exactly as the standing foot of the drawing has it.

### Feet

How far the standing foot slides, in centimetres, where the game draws his boots (`WeaponFeetReport`, which has the limits: 15, 6 and 25; those under 3 are left out). The steps are taken from the drawings `optimize_sheets.py` has left in the set, frame by frame: he moves when the picture does. Thin or draw a clip again, and its `Way` has to be taken again too (`D:/kage_renders/act3-pacing/shipfix.py`).

| Move | Windup | After contact | Settling |
| --- | --- | --- | --- |
| Shove Kick | 0.0 | 12.8 | 0.0 |
| Sun Flare | 1.7 | 11.4 | 3.1 |
| Sun Wheel | 0.0 | 6.6 | 1.9 |
| Armada | 0.0 | 5.2 | 3.7 |
| Half Moon Kick | 0.0 | 4.9 | 0.8 |
| Moon Hook | 0.0 | 4.2 | 0.0 |
| Moon Cartwheel | 2.3 | 4.0 | 0.0 |
| Moon Retreat | 0.8 | 0.0 | 15.0 |
| Sun Launcher | 8.2 | 0.0 | 11.2 |
| Crossing Eclipse | 0.0 | 0.0 | 11.8 |

## Proof in the fight

`Kage.Tests.WeaponFeelReport`, with hit-stop: press to first contact 6 f, then a blow every 22.3 f (longest wait 38), 0 of 68 presses met nobody, longest helpless 44 f. In the first pass: first contact 6, a blow every 13.8. `WeaponTrickCheck`: 26 of 26 hold. No EditMode or PlayMode test was run, and nobody has played it by hand.
