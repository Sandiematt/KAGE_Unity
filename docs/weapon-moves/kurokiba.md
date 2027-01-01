# Kurokiba, the bearded masakari: the move sheet

Made again on 2027-01-01 after [the overhaul of Act III's weapons](../act3-weapon-overhaul.md), and made slow on the same day ([Pacing](../act3-weapon-overhaul.md#pacing), Colossal); what it was before is in git. The fight is `Combat/Styles/KurokibaMoves.cs`, `KurokibaMoves.Fighter.cs`, `KurokibaMoves.Poses.cs` and `KurokibaStyle.cs`, the drawings are `Tools/kage_combat/characters/kage_kurokiba.py`, the model is `kage_kurokiba_parts.py`, the sheets are in `Assets/Kage/Art/Sprites/KageKurokiba`, the effects are [their own page](../weapon-vfx/kurokiba.md). Where this page and the code differ, the code is right.

**How it wins:** an executioner who comes and gets you. A wide windup, a chop that bites, a moment in which the axe is simply *in* there, and then he hauls: the foe to him, or himself to the foe. At arm's length the slowest and hardest blow he has is sure to land. Backing off does not help, and neither does standing.

## In the hand

- A great axe, after `docs/reference/final-act-weapons/06-kurokiba.png`: a dark haft in two orange wraps, a square iron poll behind, a broad black blade in front, and the lower end of the blade drawn down into the beard. A gold boar on each cheek.
- **Weapon** is two-handed, both fists on the haft. The head is what weighs: it stays behind when he begins to turn, and he goes after it when it has struck. **Punch** is the same axe choked up in the right hand alone: shorter, quicker, the free arm swinging against it. **Kick** is the boot, the axe over his shoulder.
- **Reach:** the line of the axe runs 0.85 m from the lead hand to the front of the edge. On it the haft ends at 0.20 (`Socket`), the beard lies from 0.30 to 0.49 and the head from 0.42 to 1. The edge strikes with everything from the socket out, so a foe pressed close is hit as well.
- **Stance:** low and wide, bent over the axe, the poll by his rear shoulder. He runs with the head level before him, like a boar.

## The moves

Frames are the game's, 60 a second. *Links* is the first frame the next blow may start on after a hit, in brackets after a guarded one; a blow that met nobody is carried through to the end. *Stop* is the hit-stop. *Step* is how far the move carries him before it lands, in metres, when nobody is in the way. *Drawings* are those of the windup and those of the follow-through; between them lies contact. *Armour* holds against light blows, *nothing stops it* against all of them: they still hurt.

| Press | Move | Id | Startup / live / total | Links | Level, damage | Stop | Step | Drawings | |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Weapon | **Short Chop** | `kurokiba.chop` | 15 / 15-17 / 44 | 27 (31) | Mid 15 | 11 | +0.40 | 4 + 5 | armour 6 to 17 |
| ... Weapon | **Poll Strike** | `kurokiba.poll` | 16 / 16-18 / 46 | 28 (33) | Mid 17 | 12 | +0.38 | 4 + 5 | armour 6 to 18 |
| ... ... Weapon | **Diagonal Hew** | `kurokiba.hew` | 21 / 21-25 / 56 | 39 (44) | Mid 36 | 15 | +0.56 | 4 + 5 | knocks down, nothing stops it 8 to 26, armour 0 to 7 |
| Forward + Weapon, or Weapon or Punch out of a dash | **Overreaching Hook** | `kurokiba.hook` | 18 / 18-20, 28-34 / 56 | 36 | Mid 11 + 14 | 11/12 | +0.30 | 4 + 3 | armour 4 to 20 |
| Weapon out of a hook that holds, or out of the Step In | **Execution** | `kurokiba.cleave` | 20 / 20-24 / 56 | 39 (44) | Overhead 44 | 15 | +0.42 | 4 + 5 | knocks down, nothing stops it 5 to 25, armour 0 to 4 |
| a hook in one who will not come | **Step In** | `kurokiba.haul` | 12 / 12-15 / 42 | 20 | Mid 12 | 12 | – | 4 + 4 | nothing stops it 0 to 20 |
| Back + Weapon | **Haft Check** | `kurokiba.check` | 12 / 12-15 / 38 | 24 (28) | Mid 9 | 11 | +0.38 | 3 + 4 | armour 3 to 15 |
| Down + Weapon | **Ankle Reap** | `kurokiba.reap` | 17 / 17-20 / 48 | 29 (34) | Low 16 | 12 | +0.84 | 4 + 5 | knocks down, hits a lying foe |
| Up + Weapon | **Rising Edge** | `kurokiba.rise` | 17 / 17-21 / 50 | 32 (37) | Mid 24 | 14 | +0.38 | 4 + 5 | launches, nothing stops it 7 to 21, armour 0 to 6 |
| **Special**, 25 Rage | **Executioner's Drop** | `kurokiba.drop` | 22 / 22-26 / 56 | 39 (44) | Overhead 46 | 15 | +1.50 | 5 + 5 | launches, hits a lying foe, nothing stops it 6 to 27, armour 0 to 5 |
| Weapon in the air | **Falling Wedge** | `kurokiba.wedge` | 12 / 12-28 / 44 | – | Overhead 24 | 14 | – | 3 + 3 | knocks down |
| Punch | **Short Hack** | `cleaver.hack` | 12 / 12-14 / 36 | 22 (26) | High 11 | 8 | +0.39 | 3 + 4 | – |
| ... Punch | **Poll Return** | `cleaver.hack2` | 14 / 14-16 / 40 | 25 (29) | Mid 13 | 10 | +0.38 | 3 + 4 | – |
| Forward + Punch | **Striding Hack** | `cleaver.stepHack` | 17 / 17-19 / 46 | 28 (33) | Mid 16 | 11 | +1.08 | 4 + 5 | armour 4 to 19 |
| Down + Punch | **Knee Hack** | `cleaver.lowHack` | 13 / 13-15 / 40 | 24 (28) | Low 12 | 10 | +0.38 | 3 + 4 | – |
| Down + Punch, foe on the floor | **Crushing Hew** | `cleaver.hew` | 21 / 21-25 / 54 | 38 (43) | Mid 22 | 13 | +0.56 | 4 + 5 | hits a lying foe, armour 4 to 26 |
| Punch in the air | **Diving Chop** | `cleaver.airChop` | 10 / 10-16 / 36 | – | Overhead 13 | 9 | – | 3 + 3 | – |
| Kick | **Boot** | `cleaver.kick` | 12 / 12-14 / 35 | 21 (25) | Mid 9 | 8 | +0.51 | 3 + 4 | – |
| ... Kick, or Forward + Kick | **Shove Kick** | `cleaver.pushKick` | 13 / 13-15 / 40 | 23 (27) | Mid 10 | 9 | +0.59 | 3 + 4 | – |

Down + Kick is the family's low sweep (11 / 11-16 / 35), which here picks up a foe on the floor and links from 20. Kick in the air, the throw, the roll, the back step and the kunai are as with every weapon. Kage's three great kicks have links of this weapon.

**His distance.** The steps take him up to the foe and not into him: every frame of a blow, `Fighter.KeepAtAxe` stops him 1.0 m from the foe with the axe and 0.85 m with the boot, where the head or the sole meets the body.

**No mashing.** The next blow starts when the head is out of the foe, 8 to 15 frames after the last live one, and only if it was in him.

**Levels** make the axe heavier and hardly quicker (`levelSpeed` .2). He walks at .84 and dashes at .86 of the common speed.

**Held back.** The Diagonal Hew waits at the top on frame 15 for 34 frames at most (damage x 1.5, posture x 1.7 at the full), the Execution on 14 for 20 (x 1.35, x 1.5). Nothing stops either while he holds it.

### What follows what

| After | Weapon | Punch | Kick |
| --- | --- | --- | --- |
| Short Chop | Poll Strike | Poll Return | Boot |
| Poll Strike | Diagonal Hew | Haft Check | Shove Kick |
| Overreaching Hook, landed | **Execution** | what the button has | what the button has |
| Diagonal Hew | Ankle Reap | Ankle Reap | Low Sweep |
| Execution | Ankle Reap | Ankle Reap | Low Sweep |
| Haft Check | Overreaching Hook | Short Hack | Shove Kick |
| Ankle Reap | Rising Edge | Short Hack | Boot |
| Rising Edge | Diagonal Hew | Poll Return | Shove Kick |
| Executioner's Drop | Poll Strike | Short Hack | Boot |
| Step In | Execution | Short Hack | Boot |
| Short Hack | Poll Strike | Poll Return | Boot |
| Striding Hack | Poll Strike | Poll Return | Boot |
| Poll Return | Diagonal Hew | Diagonal Hew | Shove Kick |
| Knee Hack | Rising Edge | Poll Return | Shove Kick |
| Crushing Hew | Ankle Reap | Ankle Reap | Low Sweep |
| Boot | Poll Strike | Poll Return | Shove Kick |
| Low Sweep | Rising Edge | Knee Hack | Boot |
| Shove Kick | Overreaching Hook | Striding Hack | Turning Side Kick |
| Turning Side Kick | Overreaching Hook | Striding Hack | Low Sweep |
| Compass Heel | Diagonal Hew | Short Hack | Returning Heel |
| Returning Heel | Overreaching Hook | Striding Hack | Low Sweep |

With a direction held the next blow is that direction's own. The Special goes out of any blow that landed; a jump goes out of the Rising Edge. The stun a foe takes gets shorter with every hit of a combo, so the circles in this table end by themselves.

## The trait: the Bearded Hook

| | |
| --- | --- |
| **The sign** | While a foe stands where the edge would meet him (0.9 to 2.35 m), an ember breathes along the blade |
| **Lifted, 0-17** | Bent back like a bow with the axe behind him: four drawings, and light blows do not get him out of it |
| **Out, 18-20** | The head, thrown over him as far as he can lean. It chops, and it bites |
| **The bite, 21-27** | It is in there. He takes the haft again and sets his feet; the foe can do nothing |
| **Home, 28-34** | Whoever the head met, standing or running, comes along with the axe (`Fighter.BringAlong`), and the inside of the beard drags him up to 1.2 m, to 0.92 m from Kage |
| **Then** | From frame 36 Weapon is the **Execution** (`kurokiba.cleave`), from over his head with both hands, 20 frames of windup in which the foe is still on his knees. Punch, Kick, the Special and a direction with Weapon open on the same frame, and all of them reach him |
| **Too heavy, or armoured** | A foe that a blow moves less than 0.6 times as far as it moves Kage (Garan, Raikon, the Ironclad, the Husk), or whose armour took the blow, stays. Kage goes to him: the hook turns into the **Step In**: haft first, and nothing stops him on the way. Any press follows it from frame 20, and Weapon is the Execution there as well. At arm's length already, the hook just goes on |
| **Guarded** | It drags nobody, and nothing links |
| **Missed** | The ember goes out and he drags the axe home |

It never takes a foe past the edge of the stage or a cage, off his floor, or through Kage (`Fighter.FollowHook`, `DrawIn`). In code the `HookPull` and the four `StyleCancel`s are in `KurokibaStyle`. Played by buttons alone in `Kage.Tests.WeaponTrickCheck`.

**The Special, the Executioner's Drop:** off both feet from wherever the axe can be thrown and down on him, armoured on the way. The foe bounces off the deck, so a blow may follow; it also strikes a foe who lies there.

## Drawings and takes

The takes' own hips and shoulders carry him; his feet stand where the plan below puts them. No two blows show the same stretch of a take. AXE is `Pro Melee Axe Pack/standing …`, SHIELD is `Pro Sword and Shield Pack/sword and shield …`, GREAT is `Great Sword Pack/great sword …`, MAGIC is `Pro Magic Pack/Standing …`.

| Clip | Take, source frames | |
| --- | --- | --- |
| `kurokiba.chop` | AXE melee combo attack ver. 1, 38 to 59 | he steps in under it |
| `kurokiba.poll` | AXE melee attack backhand, 27 to 50 | from where the chop ended |
| `kurokiba.hew`, `cleaver.hew` | AXE backhand 44, SHIELD slash (4) 30, AXE melee combo attack ver. 2, 80 to 89 | the knee comes up and the foot comes down with the edge |
| `kurokiba.hook` | MAGIC 2H Magic Attack 02, 20 to 46 and back again | bent back like a bow, thrown out, and hauled home |
| `kurokiba.cleave` | its own in `kage_kurokiba.py` | both hands over his head, his back bent under it, and down on one knee |
| `kurokiba.haul` | GREAT slide attack, 1 to 12 | |
| `kurokiba.check` | MAGIC 2H Magic Attack 04, 18 to 60 | |
| `kurokiba.reap` | AXE melee attack 360 low, 9 to 52 | once right round |
| `kurokiba.rise` | MAGIC 2H Magic Attack 05, 15 to 80 | the edge turned up |
| `kurokiba.drop` | AXE melee run jump attack, 25 to 84 | up to 0.35 m off the deck |
| `kurokiba.wedge` | GREAT jump attack, 22 to 57 | |
| `cleaver.hack`, `hack2`, `stepHack`, `lowHack`, `airChop` | SHIELD slash, slash (3), attack (3), slash (5), attack | right hand alone, choked up 18 |
| `cleaver.kick`, `pushKick` | AXE melee attack kick ver. 2, GREAT kick (2) | |
| the rest | Kage's approved clips and those of his other axes | the axe goes along |

**The feet.** Every blow on the deck has a plan of where each foot stands and when it is lifted (`Tools/kage_combat/characters/kage_kurokiba_feet.json`, made by `Tools/kage_combat/plant_feet.py`). `planted` in `Tools/kage_combat/render.py` puts the drawn feet there, and `Way` in `KurokibaMoves.Poses.cs` carries him by the same plan, frame by frame, so the standing foot stays on its plank: under 1 cm from the first live frame until he goes back into his stance (the limit is 6), and at most 14 in a wind-up (the limit is 15; only the Shove Kick needs it). `steps=True` (`stepping`) lifts the feet on the way out of the stance and back into it.

## Proof in the fight

`Kage.Tests.WeaponFeelReport`, with hit-stop: press to first contact 15 f, then a blow every 38.9 f (longest wait 61), 0 of 68 presses met nobody, longest helpless 51 f. In the first pass: first contact 10, a blow every 22.9. `WeaponTrickCheck`: 10 of 10 hold. No EditMode or PlayMode test was run, and nobody has played it by hand.

## Changing something

- **Frames:** the hit windows and lengths stand in `KurokibaMoves.cs` and in the table `MOVES` of `kage_kurokiba.py`. Change both and draw the clip again: a clip gets its drawings where the time goes.
- **Poses and steps:** `KurokibaMoves.Poses.cs` was solved from the drawings, so that the lead hand and the part that lands are where the picture has them, and he steps as far as his feet do. A clip that is drawn again needs its lines solved again, and a step that is changed in only one of the two places slides. Take `Way` from the set as it lies in the project (`shipped` in `plant_feet.plant`): `optimize_sheets.py` leaves drawings out, and a step that goes on while a drawing is held slides too.
- **Contact:** the first live frame shows a drawing just after the strike exposure. Pick that exposure while the axe is still in front of him; two source frames later a rising blow is over his head and meets nobody. The wind-up exposure before it holds the axe behind him: a rising blow whose axe already lies at the foe's feet hits before it is seen to swing.
- **Sheets** are thinned and halved by `optimize_sheets.py` as every set of the game.

## The rage art

**Boar's Snare** (黒牙罠), `Combat/RageArts/BoarsSnareArt.cs`, its pictures `VFX/Weapons/Vfx.KurokibaArt.cs`. 264 frames (4.4 s) without the hit-stops, 37 damage, word `BLACK FANG`. The trait, told once more and larger: the hook bites, the foe is hauled in, and the slowest blow he has is sure to land. It has no clip of its own: these are his moves, each with the drawing that strikes on the frame of its blow. The clips' travel does not move him, the art does.

| Frame | Kage | What is seen | Blow |
| --- | --- | --- | --- |
| 0–21 | From 6 into the windup of `kurokiba.hook`, and to 2.0 m before the foe by 18 | From 13 the stage goes forge-charcoal with 16 sparks, and two tusks grow out of the deck on either side of the foe, open. The ember wakes along the blade | |
| 22–27 | The hook, .25 m in, to 1.75 m | The jaws shut from 25 on | |
| 28 | `kurokiba.hook`, the head over the foe | The points cross behind its head, as tall as the foe and more. One tusk lies along the way the edge came | 4, bound |
| 50–65 | The same clip, home: he leans back .25 m | The near jaw goes back into the deck. The far one pushes the foe .8 m across the deck, to .95 m from where he stands. A blazing tusk lies under its heels, its bow wave curls up before them, splinters of the same shape stand up behind. The groove is dark by 90 and gone by 106 | |
| 66–73 | `kurokiba.haul`, back in those .25 m | Two tusks over and under the haft close on its chest | |
| 74 | The haft lands | They come out behind it | 5 |
| 86–97 | `kurokiba.rise`, down to the deck | The ember wakes again | |
| 98 | The edge comes up | One tusk from his boots up through the foe, 2.9 m. It is thrown to 1.75 m and back to where the snare was, by 114 | 5 |
| 117–141 | One arched leap after it, `kurokiba.wedge` lifted | Two after-images | |
| 142 | The edge comes down on it in the air | A tusk in over the shoulder and out into the deck, as fast as both fall | 6 |
| 148 | Down, 1.25 m short of it | Two low slivers torn out of the deck | |
| 160–179 | `kurokiba.hew`, lifted, and .2 m in | The ember runs up to white | |
| 180 | The hew, both feet on the deck | One tusk of ivory and ember, 3.75 m tall, out of the deck before his boots and through the foe: its root lies over it, the rest behind it. Whole in four frames of real time, through the hit-stop. BLACK FANG | 17, thrown (7.0, 4.8); 8 on everybody else within 2.2 m |
| 212–238 | Out of the hew, and from 230 the stance | The ember goes out, and the tusk goes from the root up, its point last | |

**At the end of the stage** the snare is laid at least 1.5 m from it, and he stands at least 1.1 m from it: the foe is carried in over frames 6 to 21. Where that would be more than .9 m and the other side is nearer, he goes past the foe and throws from there.

Cut short, everything is gone within eight frames. With fewer flashes the edge keeps its orange and has no pale core, and the added light is at .35.

| Sound | Frames |
| --- | --- |
| `art_kurokiba_rouse`, `art_kurokiba_lash` | 13, 22 |
| `art_kurokiba_trap` | 28 |
| `art_kurokiba_drag` | 50 |
| `art_kurokiba_haul`, `art_kurokiba_rise` | 74, 98 |
| `art_kurokiba_leap`, `art_kurokiba_wedge`, `art_kurokiba_deck` | 117, 142, 148 |
| `art_kurokiba_wake` | 164: two strokes of a bellows, shut off on 180 |
| `art_kurokiba_tusk` | 180 |
| `art_kurokiba_cool` | 212 |
