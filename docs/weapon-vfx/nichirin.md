# Yari (nichirin): the wheel of the sun

Legendary glaive (Epic until 2026-12-29), style Sun Wheel. Code: `Assets/Kage/Scripts/VFX/Weapons/NichirinFx.cs` (the hooks), `Vfx.Nichirin*.cs` beside it (the shapes), `Resources/Kage/Weapons/YariThread.fbx` and `YariSilk.shader` (the halo's rim).

**One idea.** Every cut draws a piece of one twelve-spoked solar wheel. The hub is his hands, the rim is a braided golden silk cord through the drawn point of the glaive, and a spoke lights each time the blade passes a multiple of 30 degrees. Ceremonial and even: every beat falls on a spoke, and **the number of spokes says how heavy the beat is**: 3 light, 7 (half a wheel) heavy, 12 the wheel itself.

## Three key frames

1. **Earliest readable** (Dawn Arc, frame 10): a short braided arc over his head with two spokes on it, ending in the glaive's point.
2. **Body takes over** (Sun Wheel, second hit + 6): the closed halo stands behind the foe, turning, twelve short flames and a hub on it; the white of the contact is gone.
3. **Last residue** (hit + 24): three or four loose flames flying outward and a few beads of gold. No smoke, no smear.

## Shapes

| Piece | What it is | How it changes |
| --- | --- | --- |
| Cord | three strands with a real over and under, ink contour | the strands enter one after another behind the blade; when it stops, the plait loosens and they run off one after another |
| Halo | the Tripo braid bent into a rim, 6 lengths, joins behind the spokes | closes white-hot, turns, burns away from the top round |
| Spoke | a needle inside the rim, a two-sided flame outside | shoots out, slides off along its own line, thins |
| Hub | the disc of the glaive's own head | goes out last |
| Bead | a gold diamond | turns, hangs, goes out in the order it was born |

**Palette, three values**: core `#fff7ca`, body `#ffac19` (its shaded side `#b4500e`), ink `#190e0b` in alpha blend. Additive light only on the contact star, the edge the blade has just left, and the pillar. **The Legendary's prism** is an accent on what lands and never a colour of the wheel: 2 sparks on a light blow, 5 on a heavy one, 7 on a critical, 10 as the wheel closes, 6 on a perfect parry, 16 on a knock-out.

**Order**: cuts, contacts and the near half of a thrust's ring over the fighters; every whole wheel behind both.

## Beats, in frames (60 a second)

| Beat | Frames |
| --- | --- |
| Windup | the disc on the glaive lights spoke by spoke, one a frame: 3 for a light blow, 6 for Sun Wheel, up to 12 for a heavy one. They draw in 2 frames ahead of the blow |
| Dawn Arc | the first quarter, 90 to 0 degrees. Contact 11, the strands run off from 15, gone by 27 |
| Returning Light | the second quarter, upward. Straight out of Dawn Arc the first one shows again behind them for 10 frames: half a wheel |
| Sun Wheel | first hit: the third quarter, with the others behind. The cord follows the blade right round him. Second hit: the halo closes where the point is, turns once in 17 frames, and from + 6 flares off a spoke every 1.35 frames. Gone at + 32. A miss leaves only the cord, which runs off |
| Horizon Sweep | the wheel lies level round him: the cord passes in front of his shins |
| Sunrise | a heavy rising arc |
| Sunbeam, pokes, Tide Riposte | a thrust is one spoke: a long flame off the point and the wheel seen from its edge, a ring that runs back over the shaft. The riposte sends two |
| Daybreak | a heavy arc over his head; at 19 the deck splits, half a wheel comes up out of the crack from the level up, and its upright spoke is a thin **pillar of light** that stands 20 frames with one strand winding up it, then is drawn up out of the deck. A miss: 0.72 as large |
| Contact, light | star 3 frames, a piece of rim and 3 spokes 11, beads to 23 |
| Contact, heavy | star 5 frames, half a rim and 7 spokes 15, beads to 36 |
| Guarded | the rim pressed flat, 3 blunt spokes breaking back towards him, 12 |
| Parry | the whole wheel for 3 frames, then it turns 90 degrees, the side towards the foe going up, and throws its spokes off that way. Gone at 21. Perfect: half as large again, 150 degrees, 16 beads |
| Counter stance | a small wheel on the shaft whose spokes go out one by one as the time for the catch runs out |
| Dash | beads on a thread, each a step higher than the last, one every second frame; each hangs 22 |
| Footfall, landing | two short spokes behind the heel, 9; half a wheel on the deck, 10 to 13 |
| Finisher | the wheel behind the foe counts the blows clockwise from the top, 20 to 30 frames each. The last one: noon. Rim 1.9 m, one turn, a pillar where the glaive went in, the deck split both ways. Gone at 42 |

Contacts, the halo and the parry run on real time, through the hit-stop. Swings, Daybreak and footwork run on fight time. A move broken off lets go of its own within 8 frames. Reduced Flashing takes the additive light to 0.4.

## Heavenly Wheel, the rage art

Beats and frames: [legendary-arts.md](../legendary-arts.md#yari). Code: `HeavenlyWheelArt`, `Vfx.NichirinArt.cs` (the wheel, the cords, the turns), `Vfx.NichirinArtSlam.cs` (the slam and the eclipse), `Stage/ArtScenes/HeavenlyWheelScene.cs`. The one time the whole wheel is built spoke by spoke before the player: 3 at the launch, two more with each pass, 12 at the zenith, its rim the braid, the foe bound in the middle of it by turns of cord that pass before and behind. Driven into the deck it stands there as half a sun with a pillar through its hub. The scene is a sanctuary of sun wheels on posts under a warm sky, dark at the edges; its wheels break and fall with the last blow. A knock-out puts the sky out behind a black sun, which bursts.

## What it must never look like

- A smear of light, a glowing ribbon, or a yellow recolour of a katana's slash.
- A clean magic circle: the rim is rope, and it frays.
- Mizuchi (water, thrust length) or Iwakudaki (gold, but broken stone and square). In black silhouette it is a toothed wheel.
- Lens flare, god rays, or anything over the stage while he winds up.
- Loose confetti: every flame is on a spoke.
