# Shizuka (静, epic katana, Iaijutsu): its effects

**Silence, then one line.** Nobody sees the draw. A line stands in the air from end to end, and only afterwards does what it crossed come open. Its rhythm is waiting: everything it leaves arrives at once, stands still, and lets go late.

Code: `VFX/Weapons/ShizukaFx.cs` (which beat, when), `VFX/Weapons/Vfx.Shizuka.cs` (the shapes). The swings of each move are one table, `ShizukaFx.Cuts`: the lean of the line and how far it reaches behind and beyond the drawn point.

## Three key frames

1. **The line** (Noto, frame 6). A level violet hair, 4.8 m long and 6 cm at its thickest, lies along the drawn blade, through the foe and out behind it. Nothing else is in the air.
2. **The stillness** (Noto, frames 30 to 48). The blade is home. Seven petals hang round him and between him and the foe, and nothing moves.
3. **The cuts open** (18 frames after the click). Three lenses snap open across the foe, one after another: ink first, light a frame later. Then the petals drop.

## Shapes

| Shape | What it is | What it does |
| --- | --- | --- |
| **Hair** | a needle over forty times as long as it is wide, straight | whole on its first frame, held 3 frames, then thins away **from where it began**; its ink outlives the light |
| **Lens** | a slit pointed at both ends | ink with a violet lip on its first frame, violet and white from the next; it narrows to a hair and shuts |
| **Petal** | a notched violet petal, one half pale, one half deep, inked | comes to rest or is there at once, hangs without moving, then drops, sways and lies on the deck |
| **Sliver** | a short needle of light | jumps out of a contact, stops dead, thins where it hangs. No gravity |
| **Hush** | one round stroke of ink, heavy where it was set down and open where it was lifted, a violet hair inside it | runs out in 10 frames; what it passes stops and goes dark; it goes from where it began |

## Three values

Core `#f0e6ff`, body `#a46bff`, ink `#12052a` in alpha blend (`#5b2fa8` between them for residue and shadow sides). Light goes on top for 3 or 4 frames only; the violet is painted, not added, so it stays violet on a red stage.

## Beats (frames at 60)

| Beat | Frames |
| --- | --- |
| **Windup** | out of the scabbard: a needle across its mouth, 4 frames. Blade already out: a hair lies on the edge from the first frame, thins toward the point and is gone as the blow starts. A long windup makes it wait longer |
| **Light** | f0 the hair (2.5 to 3 m) · f0 to f6 a needle across it where it met the foe, four slivers · f3 after the hit-stop a small lens opens there · f12 the light is gone, f20 the ink |
| **Heavy** | the same with a longer hair (4 to 5.6 m), a tall needle, two lenses 3 frames apart, nine slivers, three petals that hang half a second and drop |
| **Guarded** | the hair is cut off at the guard, a short bar stands across it, five slivers jump back at him |
| **Fist, boot** | a short dark hair along the limb; a needle and slivers; a heavy one sends out a small hush |
| **Parry** | f0 a vertical hair, 2.3 m · f0 sparks · f4 the hush overtakes them: they stop and go out · f16 gone. **Perfect**: 3.3 m, a wider hush, three petals, and 8 frames later a level hair through both of them |
| **Answer open** | after a guard or a parry, a hair on the edge of the blade as long as the time that is left |
| **Dash, slides, Shadow Step** | an after-image that does not move for 10 frames, then folds into a single upright hair; one petal, which drops as it folds |
| **Footfall, landing** | a hair on the deck, no dust. A blow into the deck: a wide one, and slivers that jump up and stop |
| **Mirror Guard** | a hair along the blade that does not thin while the stance catches, three petals; the answer's hair, and they drop |
| **Iai Counter** | five petals hang at once · f2 the longest hair of his moves · f14 click · f32 two small lenses, and the petals drop. Missed: they fold up at the click |
| **Noto** | f6 the hair · f11 to f28 petals come loose from it and stop · f30 click: an upright needle at the scabbard's mouth, 5 frames · stillness · f48 three lenses, 3 frames apart: shoulder, hip, and one level through both. Petals |
| **Finisher** (Still Water, Drawn Moon) | fists and boots as above · f176 the last kick throws thirteen petals up, and by f202, his thumb on the guard, they hang · f216 a hair 7 m long through the foe; its ink stays · f276 click: five lenses, 3 frames apart, the ink goes, the petals drop and the foe goes over |

What a broken-off move has in the air is gone 8 frames later. Petals that wait for a silent cut stay until it opens, for the cut still comes.

No Effekseer accent: more light over the stillness would break it, and the cuts are whole without one.

## Silent Moon, the rage art

Beats and frames: [weapon-styles.md](../weapon-styles.md#silent-moon). Code: `SilentMoonArt`, `Vfx.ShizukaArt.cs`. The arena goes dark with the first click (`SilentMoonTint`), twelve petals come to rest and hang until the release. The draw is one hair, over 8 m long and 7 cm thick. Eight cuts lie one over another down the foe's body, two ways in turn, so they never make a star: ink for two frames, then violet, then a hair that stays, and all of them open on one frame. Its knock-out has no star of light and no rings.

## What it must never look like

- An arc, a smear, a crescent or a trail that follows the blade. A spinning cut leaves a straight line too.
- Kagetsu's or Mumei's cut in violet. In a black silhouette this weapon is a line right across the picture, slits and still petals.
- Sayo's late cuts: those are silver, open on night and slide apart. These stay thin and shut again.
- Akari's petals: those stream and swarm. These are few, and they do not move until they are let go.
- Anything drifting, twinkling or breathing during the stillness.
- A star or a pentagram out of the late cuts: they lie apart on the body, two one way, two the other, and one level.
- A white blob. The widest white here is a finger wide.
