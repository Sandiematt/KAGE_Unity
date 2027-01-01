# Tenkai, the split heaven: the move sheet

The contract between Tenkai's fight, its drawings and its effects (SAN-326, made again for Act III's combat overhaul: [the contract](../act3-weapon-overhaul.md)). The fight is `Combat/Styles/TenkaiMoves.cs`, `TenkaiMoves.Fighter.cs`, `TenkaiRift.cs` and `TenkaiStyle.cs`; the drawings are `Tools/kage_combat/characters/kage_tenkai.py`, the models `kage_tenkai_parts.py`, the sheets `Assets/Kage/Art/Sprites/KageTenkai`. The effects are `VFX/Weapons/TenkaiFx.cs` ([brief](../weapon-vfx/tenkai.md)). Where this page and the code differ, the code is right.

**How it wins:** by writing the fight in two colours. **Weapon is Kuro, the black one; Punch is Shiro, the white one.** Both are slow, and every order of three ends in an ender of its own. The great ones tear the air where they land, two places at the most, and those are not slow at all: he goes through one behind both points, shuts both swords on one from right across the stage, or severs them all with one draw.

## The swords in his hands

One weapon in the shop, two in his hands. The greatblade of `docs/reference/final-act-weapons/09-tenkai.png` came apart along its gap.

- **Kuro**, right hand: obsidian black and broad, a stepped back, a clipped point, gold in the cracks and along the edge. A thin lit rim on its back keeps it off a night sky.
- **Shiro**, left hand: pearl white, narrow and straight to a needle point, prismatic along its middle.
- Each has about 1.05 m of blade and one half of the old gold guard, Kuro's horn up and Shiro's down, with a red wrapped grip and ribbon.
- **Stance:** one line through him. Kuro up behind his rear shoulder (128 degrees), Shiro down before his front knee (-48).
- **Guard:** both crossed before him.
- **What strikes:** in the moves `Blade` is Kuro and `BladeN` is Shiro. A blow of both has one hit window and so strikes a foe once.

## How to read the numbers

- **Frames** are the game's, 60 a second. "10 / 3 / 17 (30)" is startup, live, recovery and the whole; the first live frame has the startup's number.
- **Lands** is in metres from the middle of his feet at that moment, straight ahead, where the skeleton's hit point reaches furthest, without the radius of the blow.
- **Gap** is how far the skeleton's hit point lies beyond the drawn one. The limit is 0.45 m.
- **Steps** is how far his hips have carried him when the blow opens, and at the end of the move. A foe in the way stops him.

## The blows

Frames are the game's, 60 a second. *Links* is the first frame the next blow may start on after a hit, in brackets after a guarded one; a blow that met nobody is carried through to the end. *Stop* is the hit-stop. *Step* is how far the move carries him before it lands, in metres, when nobody is in the way. *Drawings* are those of the windup and those of the follow-through; between them lies contact. *Armour* holds against light blows, *nothing stops it* against all of them: they still hurt.

| Press | Move | Id | Startup / live / total | Links | Level, damage | Stop | Step | Drawings | |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Weapon | **Black Cut** | `tenkai.check` | 15 / 15-17 / 42 | 26 (30) | Mid 16 | 11 | +0.72 | 4 + 5 | armour 6 to 17 |
| Weapon, second | **Nightfall** | `tenkai.night` | 18 / 18-21 / 48 | 31 (35) | Mid 25 | 13 | +0.56 | 4 + 5 | armour 5 to 21 |
| an ender: S S S, S P S, P S S, P P S | **Overhead Breach** | `tenkai.breach` | 19 / 19-22 / 52 | 38 (44) | Overhead 34 | 15 | +0.93 | 5 + 5 | nothing stops it 8 to 23, armour 0 to 7 |
| Punch | **White Draw** | `tenkai.white` | 14 / 14-17 / 40 | 24 (28) | High 14 | 9 | +0.70 | 4 + 5 | – |
| Punch, second; Up + Punch | **Rising Split** | `tenkai.split` | 16 / 16-18 / 44 | 27 (31) | Mid 19 | 11 | +0.80 | 4 + 5 | – |
| an ender: P P P, S P P | **White Horizon** | `tenkai.horizon` | 19 / 19-22 / 52 | 34 (38) | Mid 27 | 13 | +0.62 | 4 + 5 | armour 6 to 22 |
| an ender: S S P, P S P | **Crossed Heavens** | `tenkai.cross` | 18 / 18-21 / 50 | 36 (40) | Mid 32 | 15 | +0.40 | 4 + 5 | knocks down, armour 5 to 21 |
| Forward + Weapon, a dash + Weapon | **Long Thrust** | `tenkai.lunge` | 17 / 17-19 / 46 | 29 (33) | Mid 23 | 12 | +0.70 | 4 + 5 | armour 6 to 19 |
| Forward + Punch, a dash + Punch | **White Reach** | `tenkai.reach` | 16 / 16-18 / 44 | 27 (31) | High 18 | 10 | +0.82 | 4 + 5 | – |
| Down + Weapon | **Low Draw** | `tenkai.draw` | 16 / 16-19 / 46 | 28 (32) | Low 17 | 11 | +0.64 | 4 + 5 | hits a lying foe |
| Down + Punch | **Pearl Reaping** | `tenkai.pearl` | 15 / 15-18 / 42 | 26 (30) | Low 13 | 9 | +0.45 | 4 + 5 | hits a lying foe |
| Up + Weapon | **Vertical Split** | `tenkai.rise` | 17 / 17-20 / 50 | – | Mid 24 | 13 | +0.45 | 4 + 5 | launches, armour 5 to 20 |
| Back + Weapon | **Hanging Retreat** | `tenkai.retreat` | -- / 36 | 20 | – | – | -2.30 | 9 | cannot be hit 6 to 16 |
| Back + Punch | **Parting Pearl** | `tenkai.fade` | 14 / 14-16 / 42 | 25 (29) | Mid 13 | 9 | -0.42 | 4 + 5 | – |
| Weapon in the air | **Falling Cleave** | `tenkai.cleave` | 12 / 12-26 / 42 | – | Overhead 25 | 13 | – | 3 + 4 | knocks down |
| **Special**, 35 Rage | **Tearing Sky** | `tenkai.sky` | 20 / 20-23 / 54 | – | Mid 44 | 15 | +0.84 | 5 + 5 | launches, nothing stops it 5 to 24, armour 0 to 4 |
| Forward + Weapon, a rift open | **Rift Step** | `tenkai.step` | 9 / 9-13 / 34 | – | Mid 27 | 14 | – | 3 + 4 | knocks down |
| Back + Weapon, a rift open | **Closing Cut** | `tenkai.close` | -- / 44 | – | – | – | +0.48 | 4 + 5 | – |
| Weapon held, a rift open | **Dual-Horizon Sever** | `tenkai.sever` | 32 / 32-35 / 62 | 50 (54) | Mid 30 | 16 | +1.05 | 4 + 4 | knocks down, nothing stops it 4 to 36 |

- **Which sword.** Kuro: Black Cut, Nightfall, Long Thrust, Low Draw. Shiro: White Draw, Rising Split, White Horizon, White Reach, Pearl Reaping, Parting Pearl. Both: everything else. Shiro is a little quicker and lighter, Kuro heavier and armoured.
- The **Closing Cut** lands on frame 18 at the rift, the **Hanging Retreat** on 9 at the place he left.
- The Breach does not knock down. The foe is stunned on his feet, so that there is a second strike to choose.
- **Levels** make both heavier and hardly quicker (`levelSpeed` .2). He walks at .88 and dashes at .90 of the common speed. A dash or the guard opens with the next blow and not before (`committed`); the rifts are the quicker way out.

### Three in a row

Each press of either button goes on in its own colour, and the third depends on the two before it.

| | then Weapon | then Punch |
| --- | --- | --- |
| **Weapon, Weapon** | Overhead Breach: both swords down into the deck. Tears a rift | Crossed Heavens: both across each other, and the foe is off his feet |
| **Weapon, Punch** | Overhead Breach | White Horizon: one long level cut, the widest single blow he has |
| **Punch, Weapon** | Overhead Breach | Crossed Heavens |
| **Punch, Punch** | Overhead Breach | White Horizon |

### Held back

| Blow | Button | Waits on frame | At most | Full charge |
| --- | --- | --- | --- | --- |
| Overhead Breach | Weapon | 11 | 34 | damage x 1.5, posture x 1.6 |
| White Horizon | Punch | 14 | 28 | damage x 1.45, posture x 1.5, **and it tears a rift, whether it meets anybody or not** |
| Black Cut, a rift open | Weapon | 9 | 4 | goes over into the Dual-Horizon Sever |

### Links

After a blow that landed. With a direction held it is that direction's own.

| After | Weapon | Punch | Kick |
| --- | --- | --- | --- |
| Black Cut | Nightfall | Rising Split | kick |
| Nightfall | Overhead Breach | Crossed Heavens | push kick |
| Overhead Breach | Black Cut | White Draw | heel drop |
| Long Thrust | Overhead Breach | Rising Split | push kick |
| Rift Step | Nightfall | Rising Split | push kick |
| Low Draw | Vertical Split | Rising Split | kick |
| White Draw | Nightfall | Rising Split | kick |
| Rising Split | Overhead Breach | White Horizon | heel drop |
| White Horizon | Long Thrust | White Reach | push kick |
| White Reach | Nightfall | White Horizon | push kick |
| Pearl Reaping | Vertical Split | Rising Split | low kick |
| Parting Pearl | Long Thrust | White Reach | – |
| Crossed Heavens | Long Thrust | White Reach | push kick |
| Dual-Horizon Sever | Long Thrust | White Reach | – |

The **Special** comes out of every landed blow on the floor, out of the Breach from frame 30 and out of the Vertical Split from 28. After the Hanging Retreat Weapon is the Long Thrust, back in behind the point. The boots are his own copies of the tachi family's, as they were: Kick 10 of 28, Forward + Kick 10 of 30, Down + Kick 8 of 26, Back + Kick 10 of 35.

## The trait: the rift

1. **Three things tear one.** The Breach and Tearing Sky where they touch a foe, guarded or not; and a White Horizon held back to the full, always. Each has its own height: the Breach 1.1 m, the Horizon 0.8 m, Tearing Sky 1.9 m over the deck. The tear itself goes from the deck to 2.4 m.
2. **Two may stand at once** (`RiftMost`), each where it was torn. A third takes the place of the oldest. Each lives 300 frames (`RiftFrames`), five seconds.
3. **Three answers**, from frame 30 of the blow that tore it (`Opens`), or later from any stance on the floor.
   - **Forward + Weapon: the Rift Step**, into the nearest within 5 m. A blink, frames 2 to 8, in which nothing touches him, and he comes out behind both points 0.55 m short of it. It is the one quick blow he has: 9 of 34.
   - **Back + Weapon: the Closing Cut**, at any distance. He stands where he is, turns to the rift and shuts the two like shears, Kuro from above and Shiro from below. On frame 18 the blow opens at the rift and nowhere else, 0.75 m round it. It can be guarded or left; a parry does not reel him.
   - **Weapon held: the Dual-Horizon Sever.** Both swords are drawn back for 32 frames, nothing stops him, and one cut goes through **every** rift that stands: 1.15 m round each, and the line of his own two swords before him. With two rifts it takes half the stage.
   Each uses up what it cuts. An answer goes before presses that were still waiting (`AnswerFirst`).
4. **Where the step stops.** `LeapEnd` looks it up anew every frame: at the rift, at the nearest foe ahead (by the two bodies' own width), at a gate or the edge of the arena, and at the end of the ledge he stands on (`StandMin`, `StandMax`). He never goes backwards.
5. **What wastes it.** Time, or the reach. They close at once when he is launched, floored, thrown or beaten, and in a finisher or a win (`KeepRift`). A new round, a stage change and taking the swords off clear them with the rest of the style's state (`ResetStyleHooks`).

**The Hanging Retreat** is Back + Weapon while no rift stands: he is out of reach, untouchable on frames 6 to 16, and on frame 9 a cut opens where he was (`LeaveCut`, `CutLeft`; 9 damage, 0.55 m round a place 0.95 m ahead of where he stood). It stops whoever follows him.

In code: the marks, their number, height and time and the presses are the shared hooks (`Fighter.Style.Hooks.cs`, `placeMarks`, `placeMax` and `placeAnswers`), and the holds are `Fighter.HeldBlows.cs`, all set in `TenkaiStyle`. `Fighter.OpenRift` tears one for a check or a picture. The leap, the turn, the hanging cut and the closing are in `TenkaiMoves.Fighter.cs`. The shared hook's own step (`stepFrom`, `stepTo`) is not used, because it does not know the ends of a ledge.

## The rage art

**Severed Horizon** (天開断), `TENKAI`: 372 frames (6.2 s), 44 damage. `Combat/RageArts/SeveredHorizonArt.cs`; its effects are `VFX/Weapons/Vfx.TenkaiArt.cs` and `Vfx.TenkaiArtCuts.cs`, its void `Stage/ArtScenes/SeveredHorizonScene.cs`, its knock-out `UI/Hud.ScreenCleave.cs`. It has no clip of its own yet: it is made of the clips below, each with its striking exposure on the frame of its blow.

Every cut in it is **two parallel rails**, gold-cracked obsidian over prismatic pearl, and between them nothing at all.

| Frame | What Kage does | What is seen | Blow |
| --- | --- | --- | --- |
| 0–33 | `tenkai.breach`, and a low spring up to the foe from 12 | Two hairs of light climb from the deck where the air will tear. A foe too near an end of the stage is drawn in to it (8–28) | |
| 34 | Both swords into the deck | The air tears from the deck to the sky behind the foe, gold on his side and white on the far one. The void opens: a pearl half behind him, an obsidian one behind the tear, mirror shards drifting into the seam between them | 6, stop 7 |
| 82–96 | `tenkai.step` through the foe into the tear, and he is gone on 96 | The tear opens wider, the foe is lifted before it, and shards begin to go round it | 4 on 86, stop 5 |
| 126 | `tenkai.split`, low on his own side, seen 124–128 | Two rails through the whole picture, rising. The tear becomes a black hole | 5, stop 4 |
| 158 | `tenkai.rise`, in the air behind the foe, seen 156–160 | Two rails, steep. The hole grows | 5, stop 4 |
| 186 | `tenkai.cleave`, over the foe, seen 184–188 | Two rails, falling. The hole is 1.3 m in radius | 6, stop 6 |
| 221–244 | Nobody is there | **Silence.** Nothing moves, in the void either | |
| 245–255 | `tenkai.step` out of the tear, past the foe to where he struck first | The foe comes down, the tear draws itself together | |
| 256–267 | He turns, `tenkai.close` | | |
| 268 | Both swords shut on the horizon | Two level rails from end to end. The tear is shorn in two and its halves slip past each other | **Finisher** 18, throws (4.0, 2.2), stop 12; 12 to everybody else within 3.2 m |
| 275–282 | | Both halves run into one white point, and it bursts into mirror shards. The halves of the void part | |
| 318–372 | `Idle` | | |

For each of the three cuts he comes out of a rift of the fight's own kind (`Vfx.RiftFx`), eight frames before. 6 + 4 + 5 + 5 + 6 + 18 = 44.

**The knock-out** (`Hud.CleaveScreen`, .2 s after the finisher, in real time): the whole frame is cut by the two rails into three strips. The middle one slides 95 units along the cut and the two others give way by 30, and under them is black with mirror shards in it. It stands dead still for .45 s, snaps shut on a white hairline, and that goes out as the tear's two ends meet.

Sounds, all `art_tenkai_…`: `raise` 8, `breach` and `tear` 34, `lunge` 82, `pierce` 86, `swallow` 96, `orbit` 105, `rails` and `widen` 126, 158 and 186, none from 187 to 244, `return` 245, `shears` 256, `sever` 268, `point` 282; a knock-out adds `cleft` on 268.

## Where the motion comes from

All of it is real motion from the Combat Library for the trunk and the arms. The feet follow one plan of his steps, which writes both the drawings' feet and hips (`kage_tenkai_feet.json`, `planted` in `render.py`) and the travel in `TenkaiMoves.cs`: in the windup he skips in or steps, from the first live frame the foot he stands on stays where it is, and home into the stance he goes in one low hop. The Breach springs off the deck and comes down over the front leg; Tearing Sky goes from a coil over the rear leg through a deep lunge up off the deck. GREAT is `Great Sword Pack/great sword …`, MAGIC is `Pro Magic Pack/Standing …`, SHIELD is `Pro Sword and Shield Pack/sword and shield …`.

| Clip | Take (source frames) |
| --- | --- |
| `tenkai.check` | SHIELD attack (2) 11–21 |
| `tenkai.split` | SHIELD attack (3) 27–51 |
| `tenkai.breach` | GREAT high spin attack 17–55 |
| `tenkai.lunge` | SHIELD attack (3) 14–27 |
| `tenkai.draw` | GREAT slide attack 25–56 |
| `tenkai.rise` | GREAT slash (4) 13–50 |
| `tenkai.cleave` | GREAT jump attack 18–44 |
| `tenkai.sky` | GREAT slash (2) 60–106 |
| `tenkai.step` | Agile Thrust Slash 11–28 |
| `tenkai.close` | GREAT slash 8–38 |
| `IronGuard`, which shows `tenkai.retreat` | Standing Dodge Backward 5–38 |
| `tachi.pommel`, `tachi.hiltRise` | Unarmed Combo Punch |
| `tachi.stepPommel` | SHIELD attack (2) 11–20 |
| `tachi.groundStab` | MAGIC 2H Magic Area Attack 01 |

The retreat's clip is called `IronGuard` because only a clip with one of the contract's fixed names may have no blow. `SpriteBridge` also plays a set's `IronGuard` when Kage has won.

`tenkai.night`, `white`, `horizon`, `reach`, `pearl`, `fade`, `cross` and `sever` are new, each from a stretch of a take no other clip shows; `kage_tenkai.py` has them. Every blow has four or five drawings of windup and as many after contact, and both swords end crossed or open, never side by side.

## Proof in the fight

`Kage.Tests.WeaponFeelReport`, with hit-stop: press to first contact 15 f, then a blow every 37.6 f (longest wait 48), 0 of 68 presses met nobody, longest helpless 49 f. In the first pass: first contact 10, a blow every 22.2. `WeaponTrickCheck`: 23 of 23 hold. No EditMode or PlayMode test was run, and nobody has played it by hand.

## Changing something

- **Frames:** the hit windows and lengths stand in `TenkaiMoves.cs` and in the table `MOVES` of `kage_tenkai.py`. Change both and draw the clip again: a clip gets its drawings where the time goes.
- **Poses and steps:** every `P(…)` and `Way(…)` was solved from the drawings, so that the hit points lie on the drawn swords. A new drawing of a clip needs new ones for its move.
- **Feet:** `kage_tenkai_feet.json` has a row for every drawing and is made for the clip's frames, exposures and windows. When one of them changes, plan the clip's steps again together with its `Way(…)`, or the foot slides. `Way(…)` follows the drawings that are left in the sheets after `optimize_sheets.py`, so it is solved after them (`source` in `plant_feet.py`). `Kage.Tests.WeaponFeetReport` measures the slides in the game.
- **Sheets:** stored at half scale like every set in the game.
