# Yamigama, the reaper chain: effects

Void. The black is the body and the light only its rim, and **everything moves inwards**. No ring runs out, no star bursts: a cut opens an eye on the foe for two frames, the eye turns black, and hooks shut on it. Nothing else in the game draws in, so the weapon is known by its motion with the colours taken away.

| Role | Colour | Where |
| --- | --- | --- |
| Core | orchid white `#f0c8ff`, pearl `#fff6ff` in the slit | the concave edge of every crescent (the side a scythe cuts with), the slit of a contact, the runes as they are lit |
| Body | void `#06020c`, alpha blend | crescents, hooks, tears, pools, the clones. Never additive: black adds nothing |
| Rim | violet `#9a3cff` | the outer line of the black, cooled runes, the lip of each tear |
| Accent | the hue wheel | the Legendary's prism: a few sparks on a landed blow of the weapon, more on a kill. They start out and fall into the black |

## The code

| File | What is in it |
| --- | --- |
| `Scripts/VFX/Weapons/YamigamaFx.cs` | The hooks (`WeaponFx`): which move draws what |
| `Vfx.Yamigama.cs` | `Vfx.Reap`: the pen (`Ink`, `InkLayer`) and the shapes: `Crescent`, `SwingShape`, `Hook`, `Seal`, `Sun`, `Slit`, `Tears`, `PrismFall`, `Rune`, `Runes`, `Links`, `Claws` |
| `Vfx.YamigamaBlows.cs` | Swings, casts, contacts, the sign, the parry, the new moves |
| `Vfx.YamigamaShade.cs` | Kage's own picture in ink (`InkPicture`): the dash, the shadow-step, pools, ash |
| `Vfx.YamigamaRequiem.cs` | The rage art's effects, called by `ReaperRequiemArt` |
| `Scripts/Stage/ArtScenes/RequiemScene.cs` | The rage art's scene |
| `Resources/Kage/Weapons/YamigamaInk.shader`, `YamigamaScene.shader` | His picture in ink; the scene seen through an eye |

**The pen.** An effect is one `Ink`, drawn whole once a frame into as many layers (order, light) as it needs. A layer is an ordinary `Dyn` effect, so hit-stop, a broken-off move (`Vfx.LetGo`) and the picture tool treat it like any other. `ink.f` counts 60ths of a second. Swings, casts and the art run on the fighter's own time; contacts, the parry, the reap and the last blow of the Requiem on real time.

## What each thing looks like

Frames are 60ths of a second from its start.

| When | What | Frames |
| --- | --- | --- |
| **A blow of the sickle** | A black crescent on the circle the drawn point runs round his chest, its beak a little ahead of the point. It opens from the heel in 3 frames, hangs while the blow is live, then the radius draws in, the heel runs after the beak and three slivers are sucked to the middle. Light blow 122 degrees and thin, heavy 158 and thick | 15, heavy 20 |
| **A cast of the chain** | Black tags with violet signs light one after another from the hand to the weight, hold, and run home along the chain, the far ones first. Two claws, open in flight, shut on the weight. The cyclone, the pull and the air reap also leave a thin crescent on the weight's way | about 20 |
| **Before a heavy blow** | Black tears curl into the weapon and a small black sun swells on it, for the last 4 to 12 frames of the windup | 12 |
| **A hit** | f0-1 a slit of light along the cut; from f2 a black sun with an uneven rim in its place, going out; two hooks (heavy: three) shut on it; tears; 4 to 8 prism sparks | 16, heavy 21 |
| **A guard** | The hooks shut half way, stop on a short arc of steel and crumble; three tears run back to his blade | 15 |
| **Hooked** | The **left half** of a black sun with one hook round it shuts on the foe's chest and hangs there for as long as the mark lasts, thinner in its last third of a second | the mark's 90 |
| **Reap** | The **right half** comes home from beyond the foe in 3 frames. For a moment the sun is whole; three hooks shut, it goes out inwards, and three tears run to Kage: he hauls the foe in. The ordinary hit keeps only its slit | 23 |
| **Parry** | The chain snaps taut across the blow, trembles, its runes light from the ends to the middle, and both ends are drawn in to where it met. Perfect: the seal shuts on the blow as well | 18, perfect 20 |
| **Dash, hook lunge** | His edges dissolve into ink that streams off behind him; he himself stays clear. As he stops it runs back in and closes on him | the dash + 7 |
| **Landing** | A small pool opens under him and closes | 17 |
| **Reaper's Lasso** | Three black blades with tags chase one another on a flat ring round his fist, the first on the drawn weight, the far half behind him. The ring is drawn in as the weight is thrown | the move's 4-24 |
| **Tether Wheel** | The bite: cracks run through the deck **to** the weight, two jaws come up out of it and shut. They hold until the weight is torn out. The wheel: two crescents back to back round his body, the heavier on the drawn blade. The cut: a heavy crescent | 12-30, 32-38, 39 |
| **Shadow Reap** | A pool under him, one behind the foe. He sinks as an ink picture, stands up covered in ink that falls off from the edges in. Two crescents shut through the foe like shears; the second blow is the same two the other way | 6, 9, 10, 18, 27, 36 |
| **The chain finisher** | Each strike of the clip draws its crescent or cast from the pictures; heavy hits; the knock-out is the Requiem's last blow with the prism | |

His kicks and fists keep the game's shared ink stroke and get a small slit and sun on contact.

## Reaper's Requiem

Beats and frames: [legendary-arts.md](../legendary-arts.md).

- **The pools** open like an eye, with rings that run inwards. The dark under Kage travels with him.
- **The clones** are his own picture as he is dressed at that moment (`FighterRig.Snapshot`): black, a violet line, the scythe lit, the eyes last. A chain in the picture is cut off at the fist: theirs is drawn by `RequiemChain`. The first goes through level, the second rises, the third comes down from above. They fall to ash from the top.
- **The chains** reach the foe in 5 frames and are taut in 12. Kage's own is in the clip: only its runes and claws are drawn (`drawn: true`).
- **The crescents** cut through the foe, then slide out and hang round it: the three are the hooks of one great seal, and the foe stands free in the middle of it.
- **The guillotine**: two scythes with hafts stand open to the left and the right, trembling. They cross in the foe as a cross of light; crescents, scythes and shadows fall into one black sun, which goes out. On a kill the prism bursts from it.
- **The scene** opens like an eye with the binding cast and shuts the same way after the blow: a field of leaning grave tablets and five-stone graves in three depths under a black sun with a violet corona, hanging chains that drop with the last blow, ink mist, ash that drifts up and in to the sun. The brightest part is behind the fighters' heads, the edges are dark.

## Rules kept

- Nothing covers the stage before a blow lands. Only the finisher and the rage art go over about a third of the screen.
- The foe stays readable: the sign on it is .3 m, the great seal hangs round it and not over it.
- `GameFeel.reduceFlash` takes the slits to two fifths of their light.
- What a broken-off move has in the air is gone within 8 frames.
- No Effekseer is needed for any of it.
