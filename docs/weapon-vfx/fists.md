# Bare hands: air, bone and dust

Effects of Kage's empty hands (and of a weapon that is broken or left in a foe). Code: `VFX/Weapons/FistsFx.cs` (when), `VFX/Weapons/Vfx.Fists.cs` (what). No blade, no element, no colour. Pressure is always **a bowed plate seen from its edge**; what tells a jab from a kick from a clap is how many plates there are, which way they bow and when they flatten. Rhythm: short, dry, close. Everything is over in 9 frames after a light blow, 17 after a heavy one.

## Three key frames (heavy blow, frames of 1/60 s)

1. **-3, the draw**: four hard points have closed on the fist; three arcs of a ring snap shut round it, behind him. Nothing larger than his head.
2. **+2, the body takes over**: the knuckle star is a hairline and going; a cone of three stout plates stands along the blow, small at the knuckles, wide in the foe, clear air between them; one jagged crack runs from the contact; behind both fighters stands the far half of a broken ring.
3. **+13, the residue**: the plates have lost their bow and run into the first one, eaten from their ends; the dust has lain down into streaks on the floor.

## Shapes

| Shape | Drawn | Used by |
| --- | --- | --- |
| Cone | 3 plates (a heavy blow's 1.35 times as thick, with a line to match), the widest first; they flatten as they go, the last run into the first | every fist and palm. A palm: 2 broad flat plates that go twice as far |
| Vacuum ring | 3 arcs that shut on the limb in 3 frames before contact, behind both fighters | every blow, light and heavy |
| Cracked ring | 6 angular splinters round the contact, near half in front of the fighters, far half (grey) behind; outwards after contact. A heavy blow has only the far half | a blow that lands |
| Knuckle star | 4 hard points, the long one along the blow, 3 frames, each narrower than the last | contact on flesh. Never on a guard |
| Shin crescent | 1 crescent, heavy at the boot, a horn trailing behind it, a smaller one after it; eaten from the horn | every kick |
| Air crack | jagged line, root to point in 2 frames; its root then runs after its point | heavy contact: 1; critical, perfect parry, last finisher blow: 2 |
| Dust | flat lobes in one outline; they run along the floor and lie down into streaks | feet: back under a step, forward under a lunge, both ways under a stomp |
| Clap | before his hands: a small plate that stays at his palm and a large one that goes on to the attacker (perfect: a third after it), 2 points forward off the rim. Nothing of it goes back over Kage | parry |
| Chips | 2 to 6 splinters of bone thrown along the blow from its 4th frame, slowing and falling | contact |

## Palette: three values and an ink rim, all in alpha blend

Core `#ffffff` (a thin front edge, 60 % of the life) / body `#d8d1c3` (`#f4efe4` as it dies) / shade `#a89f92` on the back of every plate / ink `#17120f` (.013 to .025 m, stouter round a stout plate, so it stands on a foe that flashes white). Only the star and a perfect parry's edge get a small additive bone glow for 3 frames, none with flashes reduced.

## Beats (frame 0 is contact)

| Beat | Before | 0 to 3 | Body | Residue |
| --- | --- | --- | --- | --- |
| Light (jab, cross, low jab) | vacuum -3 | star .30 m, near ring | cone .72 m, 9 f | 2 chips, gone at 15 |
| Heavy (haymaker, claw, uppercut) | points from the first frame, rear foot's dust, vacuum -4 | star .42 m, 1 crack | cone 1.2 m, ring 1 m, 17 f, through the hit-stop | dust forward, streaks to 20 |
| Kick | vacuum -3 | star | crescent .85 to 1.15 m, 11 to 15 f | dust under the standing foot |
| Stomp (Quake Fist, Ground Strike, the Rising Knee's landing) | points | star upright on the boards, a disc lying on them lifts | dust both ways behind the two; 2 cracks up | streaks to 22 |
| On a guard | vacuum | no star: the plate splits on the guard, its halves slide up and down it and curl back at him | 9 f; heavy 13 and 1 crack | none |
| Palm (Shadow Palm, Rising Palm, Push Kick, Turning Side Kick) | Shadow Palm: the ring shuts on his hand 4 times | a small star, 1 crack | 2 broad plates, 1.35 times as wide, 13 or 18 f | as the blow |
| Parry / perfect | none | clap 1.0 m / 1.3 m, .62 m before him | plates part, 12 / 16 f | dust under the rear foot / 2 cracks at the attacker |
| Dash | dust kicked back at 0 | plates left standing behind him at 1, 4, 7, each smaller | 9 f each | none |
| Footfall / landing | | 3 small lobes back / both ways, from .75 a disc on the floor | 12 to 18 f | streaks |
| Iron Guard | none | a tall plate and a shorter one behind it stand up before the forearms as the arms lock (frame 5) | 13 f | dust at both feet |
| Hundred Fists | vacuum before each | blows 1 to 4: cones .85, .92, 1.0, 1.08 m, alternating lean | last: cone upwards 1.55 m, 2 cracks, ring .95 m, a great plate in shade behind the two that lifts off the floor | dust both ways, all gone in 30 f |
| Four Winds Heel | vacuum | crescent low, cone up off the knee, crescent high | last: crescent 1.5 m down, stomp, great plate | the same |

## Must never look like

A sword's slash or a moon (long thin horns); a fan or petals; an explosion of white; a wire ring that only grows; a comic-book balloon. No red, no gold, no smoke that hangs. Nothing on the floor before a blow lands but the dust of his own feet.

## Kept from the shared effects

The after-image of the slide and the back step (it says he can't be hit), the dust of a jump and a skid, and everything that is not drawn: sounds, hit-stop, shake, flash, numbers. A kunai keeps its own burst.

## Effekseer accents (Play mode only, `vfx/src/VFX_Kage_Fists_*.py`)

- `VFX_Kage_Fists_Crack`: bone needles along a heavy blow, a hard-edged breath of dust and grit after them. Turned to the blow, size .85, 1.2 on a finisher's last.
- `VFX_Kage_Fists_Upheave`: the last blow of a finisher: splinters of the boards stand up between two banks of dust.
