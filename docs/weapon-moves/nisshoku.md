# Nisshoku, the eclipse crescents: the move sheet

The contract between Nisshoku's fight, its drawings and its effects (SAN-324). The fight is `Combat/Styles/NisshokuMoves.cs` and `NisshokuStyle.cs`, the sign of the charge is `NisshokuCharge.cs`, the drawings are `Tools/kage_combat/characters/kage_nisshoku.py`, the model is `kage_nisshoku_parts.py`, the sheets are in `Assets/Kage/Art/Sprites/KageNisshoku`. The effects (`VFX/Weapons/NisshokuFx.cs`) are another ticket: what they need is under [Cues](#cues-for-the-effects). Where this page and the code differ, the code is right.

**How it wins:** he strikes with the moon, then with the sun. The moon stores, the sun spends, and what it spends throws the foe up and off the deck again.

## The weapon in the hand

Two crescents with a fist inside each, on a wrapped bar across the open side. The **moon** is silver with a night sky in it, the **sun** black iron and gold with feathers of fire, and each has the black disc of the eclipse in the middle of its arc.

- **Hands:** the moon is in the left, the lead hand (`BladeN`, `Off_*` in the manifest), the sun in the right, the rear one (`Blade`, `Blade_*`). When he turns round the picture is mirrored and the two points with it, so the moon leads and the sun stays behind whichever way he faces.
- **Reach:** the arc is 0.29 m from the middle of the fist, 0.25 m past the knuckles. In the game a crescent is one line of 0.21 m that starts 0.08 m from the middle of the fist (`NisshokuMoves.BladeLength`): a short forward arc for each hand. The horns are drawn and do not strike. Moves that use both hands are one hit, whichever meets the foe.
- **It wheels.** A crescent lies along the forearm of every drawing, in kicks and falls as well, and `wrist` and `off_wrist` turn it in the fist through a blow.
- **Stance:** upright and open, the moon out before his chest, the sun by his rear ribs with the elbow drawn back.
- **Guard:** the two arcs one over the other and staggered, the horns of the one past the horns of the other.
- His sheathed sword stays at his hip, as in every other set of his.

## How to read the numbers

- **Frames** are the game's, 60 a second, at rate 1. *Startup* is the frame the blow can first land on.
- **Metres** are from his feet, straight ahead and up, on the skeleton, without the radius of the blow. *Moved* is how far he has come by the first frame of the blow, so it lands at *ahead + moved* from where he stood. In the air it is the jump that moves him.
- **Gap** is how far the skeleton's hit point lies beyond the drawn one: a minus means that the drawing reaches further. The limit is 0.45 m.
- *Exposure* is one of the clip's key drawings, counted from 0, four frames each at the clip's own rate.

## The trait

| | |
| --- | --- |
| **Stores it** | A moon blow that lands: Moon Hook, Moon Retreat, Moon Ankle Cut, Moon Tap, Moon Dip, Moon Swat. One charge at most |
| **Spends it** | The next sun blow that lands: Sun Uppercut, Sun Launcher, Sun Shoulder Cut, Sun Flare, Sun Press |
| **What it buys** | That blow does 1.25 times its damage and throws the foe up, whatever it does without a charge, and the foe is sure to bounce when it comes down |
| **The bounce** | Once in a combo. A second charge in the same combo throws up again, without a sure bounce |
| **Keeps it** | Back + Weapon, also out of a string: the Moon Retreat strikes and carries him off. Kicks, throws and the blows of both hands (Crossing Eclipse, Overlapping Dive, Fallen Eclipse) leave it alone as well |
| **Spends nothing** | A sun blow that misses or is guarded |
| **Loses it** | A clean hit taken, a throw taken, a new round. A blow he guards does not |
| **How one sees it** | A small eclipse over his head, a black disc in a silver sickle, for as long as he holds it |

In code: `WeaponStyle.chargeMoves`, `chargeMax` and `chargeSpends`, which the fighter counts (Fighter.Style.Hooks.cs), and `ChargeSpend` for each sun blow with its own throw. `NisshokuCharge.Show` is a step of every moon blow: it hangs the sign up when `Fighter.StyleCharge` is above 0, and the sign takes itself down.

What a charge throws, metres a second away and up:

| Sun blow | Without | With a charge |
| --- | --- | --- |
| Sun Uppercut | stays on its feet | 0.7, 6.6 |
| Sun Launcher | 0.6, 6.2 | 0.6, 7.4 |
| Sun Shoulder Cut | stays on its feet | 2.0, 5.6 |
| Sun Flare | stays on its feet | 0.8, 5.6 |
| Sun Press | stays on its feet | 1.8, 5.2 |

## The moves

| Press | Move | Id | Startup / active / recovery | Level, damage | Lands with | Ahead, up (moved) | Gap |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Weapon | **Moon Hook** | `nisshoku.hook` | 8 / 3 / 12 | High 5 | moon | 0.99, 0.66 (0.15) | +0.03 |
| ... Weapon | **Sun Uppercut** | `nisshoku.upper` | 9 / 4 / 16 | Mid 6 | sun | 0.72, 0.85 (0.18) | +0.02 |
| ... ... Weapon | **Crossing Eclipse** | `nisshoku.eclipse` | 13 / 5 / 22 | Mid 10 | sun and moon | 0.88, 1.16 (0.19) | +0.02 |
| Forward + Weapon, or Weapon out of a dash | **Sun Shoulder Cut** | `nisshoku.shoulder` | 14 / 4 / 24 | High 8 | sun | 0.87, 0.83 (1.11) | +0.01 |
| Back + Weapon | **Moon Retreat** | `nisshoku.retreat` | 9 / 4 / 27 | High 5 | moon | 0.84, 1.23 (0.01) | +0.02 |
| Down + Weapon | **Moon Ankle Cut** | `nisshoku.ankle` | 9 / 4 / 16 | Low 5 | moon | 0.66, 0.38 (0.02) | -0.02 |
| Up + Weapon | **Sun Launcher** | `nisshoku.launch` | 10 / 5 / 21 | Mid 7 | sun | 0.78, 1.12 (0.67) | +0.02 |
| Weapon in the air | **Overlapping Dive** | `nisshoku.dive` | 10 / 16 / 11 | Overhead 8 | sun and moon | 0.95, 1.05 (0.12) | +0.00 |
| Punch | **Moon Tap** | `nisshoku.tap` | 6 / 3 / 9 | High 3 | moon | 0.78, 1.07 (0.12) | -0.01 |
| ... Punch | **Sun Flare** | `nisshoku.flare` | 8 / 4 / 11 | High 4 | sun | 0.87, 0.98 (0.14) | +0.09 |
| Down + Punch | **Moon Dip** | `nisshoku.dip` | 6 / 3 / 9 | Mid 3 | moon | 0.91, 0.79 (0.10) | -0.02 |
| Forward + Punch | **Sun Press** | `nisshoku.press` | 9 / 4 / 13 | Mid 5 | sun | 0.80, 0.76 (0.22) | +0.02 |
| Down + Punch, foe on the floor | **Fallen Eclipse** | `nisshoku.pin` | 10 / 5 / 11 | Mid 5 | sun and moon | 0.92, 0.22 (0.10) | +0.03 |
| Punch in the air | **Moon Swat** | `nisshoku.swat` | 6 / 4 / 8 | Overhead 4 | moon | 0.72, 1.21 (0.00) | +0.06 |
| Kick | **Snap Kick** | `nisshoku.snap` | 6 / 5 / 8 | High 3 | boot | 0.89, 1.59 (0.09) | -0.04 |
| ... Kick | **Turning Kick** | `nisshoku.turn` | 8 / 5 / 8 | Mid 3 | boot | 1.04, 0.90 (0.47) | -0.07 |
| Forward + Kick | **Shove Kick** | `nisshoku.shove` | 6 / 5 / 9 | Mid 3 | boot | 1.03, 1.09 (0.21) | -0.07 |
| Back + Kick | **Heel Kick** | `nisshoku.heel` | 7 / 5 / 12 | Mid 4 | boot | 0.89, 1.59 (0.09) | -0.04 |
| Down + Kick | **Low Sweep** | `nisshoku.sweep` | 6 / 5 / 11 | Low 3 | boot | 0.79, 0.22 (0.00) | +0.02 |
| Kick in the air | **Swoop Kick** | `nisshoku.airKick` | 6 / 16 / 9 | Overhead 4 | boot | 0.70, 1.04 (0.00) | -0.15 |

**Damage** is at level 1, without a charge. The Crossing Eclipse, the Overlapping Dive and the Heel Kick knock down, the Sun Launcher throws up. *Heavy* are the Eclipse, the Shoulder Cut, the Launcher and the Dive. The plain kicks are the twin family's legs and numbers under this weapon's links, and their steps follow the drawings. The throw, the roll, the back step, the kunai and Kage's three great kicks (Up + Kick, Kick again, Dash + Kick) are as with every weapon. There is no rage art and no finisher of its own.

The opener's 8 / 3 / 12 and the 0.25 m are the owner's targets as they stand.

### Links

- **Weapon x3:** Moon Hook → Sun Uppercut → Crossing Eclipse. The hook has just stored a charge, so the uppercut throws the foe up, and the eclipse is there when he comes down.
- **Down + Weapon, Weapon:** Moon Ankle Cut → Sun Launcher. So does Moon Dip, then Weapon.
- **Punch, over and over:** Moon Tap → Sun Flare → Moon Tap. Weapon after the Tap is the Sun Uppercut, after the Flare the Moon Hook.
- **Sun first:** Weapon after the Sun Shoulder Cut or the Sun Press is the Moon Hook.
- **Kick x3:** Snap Kick → Turning Kick → Turning Side Kick, and Weapon after that is the Sun Shoulder Cut. Weapon after a Snap Kick is the Sun Uppercut, after a Turning Kick the Crossing Eclipse.
- **A held direction branches a link** to that direction's move, as with every weapon. Back is the Moon Retreat.
- **Sun Launcher**, landed: jump from frame 17.

### What each is for

| Move | Use it | Beaten by |
| --- | --- | --- |
| Moon Hook | the opener, and the charge | ducking: it is High |
| Sun Uppercut | right after a moon blow. Alone it lifts nobody | a guard: the charge stays, the turn is gone |
| Crossing Eclipse | the end of the string, under a foe that comes down | a guard, then 22 open frames; a quick blow into his turn |
| Sun Shoulder Cut | the long arm: the step carries him 1.1 m in and takes him home again | ducking, or stepping back out of it |
| Moon Retreat | out, with the charge in hand. Nothing touches him on 14 to 24, and he ends 2.4 m further back | patience: he strikes on 9 and is no safer than anybody else until 13 |
| Moon Ankle Cut | under a man who guards high, and the way to the launcher | a low guard |
| Sun Launcher | the highest throw, and the way into the air | any guard: he stands tall and open |
| Overlapping Dive | out of a jump. It neither stores nor spends | a high guard |

## Drawings and takes

Every blow of the hand on the ground but the eclipse, the shoulder cut, the retreat and the launcher stands on both planted feet, and the hips go over them (`planted`). In those four he steps as the take steps. The steps in the C# (`Way`) are the hips of the drawings, frame by frame, held to the foot that stands. In all of them the chest turns through the blow: `chest_yaw` in the planted ones, the take's own turn in the others.

| Clip | Take, source frames | Strike exposure | What is done to it |
| --- | --- | --- | --- |
| `nisshoku.hook` | `Unarmed/Elbow Uppercut Combo` 7 to 33, its left elbow | 3 | the left arm comes from behind his shoulder; the crescent wheels 120 degrees |
| `nisshoku.upper` | `Pro Magic Pack/Standing 1H Magic Attack 03` 6 to 52, its scoop | 3 | from the bent back knee to over his head |
| `nisshoku.eclipse` | `Pro Melee Axe Pack/standing melee attack 360 high` 7 to 78 | 5 | the take's whole turn on its own feet, both arms wide, then one over the other. Its step out leaves him 0.3 m further back |
| `nisshoku.shoulder` | `Agile/Thrust Slash` 3 to 32, and back again | 4 | the thrust becomes a wheel over his head; the way home is the way in, played backwards |
| `nisshoku.retreat` | `Agile/Standing Dodge Backward` 2 to 33 | 3 | the feet are held through the blow, and the moon opens outward before the first of them leaves the deck |
| `nisshoku.ankle` | `Pro Magic Pack/Standing 1H Magic Attack 02` 4 to 56 | 3 | sunk on the back knee, the left arm round low, the sun flung up behind |
| `nisshoku.launch` | `sword and shield slash (3)` 3 to 46 | 4 | the backhand that opens over his head; the moon sinks behind him |
| `nisshoku.dive` | `sword and shield slash (4)` 21 to 45, its turning leap | 4 | both arms over each other, one leg tucked and one trailing on the way down |
| `nisshoku.tap`, `flare`, `dip` | `Unarmed/Combo Punch` 2 to 24, 20 to 45, 44 to 64 | 2, 3, 2 | from the elbow, wheeling |
| `nisshoku.press` | `Agile/Stabbing` 10 to 58 | 3 | |
| `nisshoku.pin` | `Pro Magic Pack/Standing 2H Magic Attack 02` 6 to 70 | 3 | both arms, down |
| `nisshoku.swat` | his approved `AirPunch` | 2 | left arm aimed |
| `nisshoku.snap`, `turn`, `shove`, `sweep`, `airKick` | his approved kicks | 2, 3, 2, 2, 3 | crescents kept up. `snap` shows the Heel Kick too |
| `Idle`, `Walk`, `Run`, `Crouch`, `Jump`, `Block`, `Parry`, `HitRecoil` | `sword and shield` idle, walk, run, crouch idle, jump, block idle, block, impact (3) | | the arms of his own stance |

`BackStep`, `Death`, `Launched`, `GetUp`, `Kunai`, `CompassHeel`, `ReturningHeel` and `TurningSideKick` are the takes every weapon of his has. `Throw`, `Grab`, `Roll` and the four unarmed finishers are borrowed from `KageCombat`.

The clips also carry the twin family's move names, because the game's set test plays the family's moves on every set of the family. With Nisshoku in hand no button plays one of them.

## Cues for the effects

Frames are of the move. *Moon* is `OffWeapon(along)`, *sun* is `Weapon(along)`, both 0 at the bar's side and 1 at the arc. A stroke is a short piece of a round, silver or gold. The two never have the same shape at once.

| Move | Windup | Release | Contact | Fade | What it wants |
| --- | --- | --- | --- | --- | --- |
| Moon Hook | 1, furthest back on 5 | 7 | 8 to 10 | 13 | moon: a thin sickle from over his shoulder, forward and down |
| Sun Uppercut | 1, lowest on 7 | 8 | 9 to 12 | 16 | sun: from the deck to over his head, a rising flare. With a charge the brightest of the string |
| Crossing Eclipse | 1, he turns on 3 to 11 | 12 | 13 to 17 | 21 | silver and gold round him while he turns, then both close on 13 into one black disc with a lit rim. Dust on 13 |
| Sun Shoulder Cut | 1, behind him on 7, over his head on 11 | 12 | 14 to 17 | 20 | sun: three quarters of a wheel. Dust under the front foot on 12 |
| Moon Retreat | 1, folded on 6 | 8 | 9 to 12 | 14 | moon: opens outward. A thin after-image on 14 to 24, dust on 15 |
| Moon Ankle Cut | 1, behind him on 7 | 8 | 9 to 12 | 15 | moon: flat and low over the deck |
| Sun Launcher | 1, coiled on 8 | 9 | 10 to 14 | 18 | sun straight up; the moon a fainter stroke down behind him |
| Overlapping Dive | 1, both raised on 8 | 9: he drops | 10 to 25 | the landing | the two laid over each other as one ring behind the arcs |
| Moon Tap, Moon Dip, Moon Swat | 1 | 5 | 6 to 8, 6 to 8, 6 to 9 | 10 | moon: a hand's breadth of a sickle |
| Sun Flare, Sun Press | 1 | 7, 8 | 8 to 11, 9 to 12 | 13, 14 | sun: the same in gold |
| Fallen Eclipse | 1, raised on 7 | 9 | 10 to 14 | 16 | both, into the deck; dust on 11 |

- **The charge** has traits of its own (`WeaponFx.Trait`): `charge` when it is stored, `spend` when the sun uses it, `chargeLost`. Until the weapon draws them the first two show the shared glint, and the sign over his head (`NisshokuCharge`) is there in between. When the effects show a held charge on the moon itself, take the sign out: its steps are one loop in `NisshokuMoves`.
- **Colours:** gold `#F6A22C` for the body of a stroke, pale `#F3F7FF` for its core and for the moon, night `#14122A` for its rim (`NisshokuStyle`).

## Checked, and not checked

- The gaps, the steps and the drawing rates here were worked out outside Unity, with the game's own `MoveDef`, `Pose` and `PoseFK` and the finished drawings.
- Drawing and hit are never more than 0.24 m apart in any frame of any hit window, ahead and up together, and 0.16 m or less in every move made for this weapon.
- No picture stays longer than two frames of 60, which is the 45 drawings a second. The sheets are stored at half scale, as every set in the game is, with every drawing kept.
- **Feet.** Furthest a foot slides that stands on the deck: 2.2 cm or less in the nine blows over planted feet. In the four with steps it is 5.8 cm (Crossing Eclipse), 5.4 (Moon Retreat), 5.2 (Sun Launcher) and 4.7 (Sun Shoulder Cut), mostly while the stance and the take change over. In the kicks he shares it is less than with Tsubame, measured the same way: Snap Kick 17 cm (56), Heel Kick 17 (58), Turning Kick 3 (26), Shove Kick 20 (43), Low Sweep 14 (18).
- **The string after a charge** is worked out by hand from the speeds: 18 frames after the uppercut a foe of ordinary weight is about 0.6 m up and falling when the eclipse closes at chest height. A heavier one is lower, and nobody has seen either.
- Nothing has been played. No test has been run, and the set asset is not built. The sign over his head has been compiled and not seen.
