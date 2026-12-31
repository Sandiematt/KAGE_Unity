# Hibari, the jitte: the move sheet

The contract between its fight, its drawings and its effects (SAN-319). The fight is `Combat/Styles/HibariMoves.cs` and `HibariStyle.cs`, the drawings are `Tools/kage_combat/characters/kage_hibari.py` and `kage_hibari_parts.py`, the sheets `Art/Sprites/KageHibari`. If the numbers here and the code differ, the code is right.

## Who he is with it

Upright and close. The right fist is just behind the fork before his ribs, the rod rises ahead of him at 26 degrees with the prong up, and the left hand is open ahead of his chin. He gives no ground: in every blow but two his feet do not move. Nothing is a two-handed cut. The rod taps, pokes, hooks and hammers, and the free palm does as much of the work.

He wins by waiting for a high blow. The fork takes it, turns it down, and the next thrust comes from the other side.

## How to read the numbers

- Frames are the move's, 60 a second. "9 / 3 / 14" is startup, active and recovery.
- Metres are the game's, from the middle of his feet at that moment. Reach is where the end of the rod is when it lands, without the radius of the blow. It strikes from the bottom of the fork to the cap, which is 0.50 m.
- Every clip is drawn 45 times a second as the game plays it at its slowest. The sheets are stored at half scale (384 px a cell) as his other sets are, with no drawing left out.
- "Gap" is the hit point less the drawn one, as `SpriteBridge.Gap` counts it. The limit is 0.45 m.

## The blows

| Press | Move | Clip | Frames | Hits | Level | Damage | Lands (ahead, up) | Gap | Steps |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Weapon | `hibari.check`<br>Wrist Check | same | 9 / 3 / 14 | 9–11 | Mid | 5 | 1.22, 1.22 | -0.03 | – |
| Weapon x2 | `hibari.thrust`<br>Rib Thrust | same | 8 / 3 / 17 | 8–10 | Mid | 7 | 1.11, 1.04 | +0.02 | – |
| Weapon x3 | `hibari.backhand`<br>Backhand | same | 11 / 4 / 21 | 11–14 | Mid, heavy | 10 | 1.26, 1.02 | +0.00 | hips +0.16 on 9–11, back on 16–25, over standing feet |
| Forward + Weapon, or Weapon out of a dash | `hibari.lunge`<br>Long Step Thrust | same | 13 / 4 / 24 | 13–16 | Mid, heavy | 9 | 1.25, 0.98 | -0.03 | +0.25 on 1–6, +0.35 on 7–13, +0.10 on 21–31 |
| Down + Weapon | `hibari.tap`<br>Ankle Tap | same | 10 / 3 / 17 | 10–12 | Low, hits a lying foe | 5 | 1.08, 0.20 | +0.02 | – |
| Up + Weapon | `hibari.scoop`<br>Scoop Under the Guard | same | 11 / 5 / 25 | 11–15 | Mid, launches | 9 | 1.18, 1.32 | +0.01 | – |
| Weapon in the air | `hibari.drop`<br>Descending Butt Strike | same | 9 / 7 / 18 | 9–15 | Overhead, heavy | 10 | 0.61, 1.01 | -0.08 | the jump's |
| Back + Weapon | `hibari.catch`<br>Fork Catch | `IronGuard` | open 4–22 of 36 | none | – | – | – | – | – |
| the catch, by itself | `hibari.bind`<br>Fork Bind | `Parry` | 24, a press from 5 | none | – | – | – | – | – |
| Weapon or Forward + Weapon after a catch | `hibari.turn`<br>Side Switch | same | 20 / 4 / 20 | 20–23 | Mid, heavy | 12 | 1.10, 1.11 | -0.00 | past the foe on 2–10, then 0.42 back into the stance on 11–18 |

The opener's 9 / 3 / 14 is the owner's target as it stands. Its reach from the fork is his 0.50 m.

**Links.** Wrist Check, Rib Thrust, Backhand (from frame 12 of the first two). Ankle Tap, then Weapon: Scoop, low and then up. Scoop landed: jump from 17. After Wrist Check, Kick is the Turning Side Kick; after Rib Thrust, Punch is the Rising Fist. The hands and kicks are the katana's own (Kage's techniques too), and wherever one of them led into a cut it leads to the rod: Punch, Weapon to Wrist Check; Punch, Punch, Weapon and Forward + Punch, Weapon to Rib Thrust; Down + Punch, Weapon to Ankle Tap; Kick, Kick, Weapon and Four Gates, Weapon to Backhand; Crescent Hook, Compass Heel and Turning Side Kick, Weapon to Long Step Thrust. Back + Punch is the butt of the rod (`cross`). There is no Crescent (Special) and no rage art.

## The catch and the Side Switch

1. **Fork Catch.** From frame 4 to 22 the fork takes a blow from the front if it is a **weapon's** and its level is **High or Overhead**, or **Mid and it comes in 0.95 m above the floor or higher**, at the ribs (`HibariMoves.High`, asked by `MoveDef.counterWhen`). Everything else lands as if he stood there: lower Mid cuts and Low ones, kicks, fists, knees, thrown things, unblockable blows, and a blow from behind. A grab beats it as it beats every counter stance. Missed, he is open for 14 frames.
2. **Fork Bind.** The foe reels as from a parry and loses posture by its role. A foe whose string would go on, or who reels for less, is held for 34 frames. The bind has no blow of its own, so the opening (the counter hit, half as much damage again) is spent on the thrust.
3. **Side Switch.** For 75 frames from the catch the next thrust, on Weapon alone or with Forward, is the Side Switch, if that foe is still before him within 2.2 m. In the bind Back may still be held. Pressed at once it lands while the foe still reels. Pressed later it meets him as he is then. One catch, one switch.
4. **Where he ends.** He goes past the foe to 0.62 m behind it, turns to it on frame 10, steps back into his stance and thrusts. With less than 0.60 m between that place and the edge of the stage he comes down on the side he started from, 0.62 m from the foe, still facing it. He stops 0.50 m inside the edge and his steps back take 0.42 of them, so he is never outside. He faces the foe he went past, whoever else has come nearer.
5. He cannot be hit on 1–13 of the Side Switch and passes through bodies on 1–15.

## The drawings

All takes are from the Combat Library. `sword and shield` is the Pro Sword and Shield Pack. Arms and rod are aimed over each take, and where the feet stand still they are planted where `Idle` has them.

| Clip | Takes | What is seen |
| --- | --- | --- |
| `Idle` | Agile/Stabbing f1–7 | Upright, the rod before his ribs, the open palm ahead |
| `hibari.check` | sword and shield attack (4) f1–31 | The rod goes up beside his cheek and drops on the wrist; the palm draws back past it |
| `hibari.thrust` | Agile/Stabbing f14–78 | The palm out, the rod back at the ribs, then the right side goes through |
| `hibari.backhand` | Agile/Stabbing f3, sword and shield slash f26–46 | He coils with the rod behind his far shoulder and his back half turned; it opens level |
| `hibari.lunge` | Agile/Thrust Slash f5–15, Polearm/Bayonet Stab f22–33, Thrust Slash f10–14, Stabbing f78 | The back foot comes up, the front one goes out, the arm is straight as it lands; the back foot follows him in |
| `hibari.tap` | sword and shield slash (5) f8–41 | Down over both knees, the end of the rod at the ankle |
| `hibari.scoop` | Pro Melee Axe Pack/crouch to standing idle f12–3 and up again f3–14 | From between his knees up past his head, both legs under it |
| `hibari.drop` | Great Sword Pack/great sword jump attack f17–41 | The fist behind his ear, then down, the butt first and the rod over his shoulder |
| `IronGuard` | sword and shield block (2) f12–20 | The fork high ahead of his brow, the prong turned to the foe |
| `Parry` | sword and shield impact f1–24 | The rod turned over and down |
| `hibari.turn` | Agile/Thrust Slash f8–17 and f71–78, Agile/Stabbing f22–78 | A low spring past, feet together, the rod upright before his chest as he turns through the camera; the right foot goes back, the arm goes out |
| `PalmCheck`, `LowPalm` | sword and shield casting (2) f1–31 | The open left hand (`jab`, `crouchPunch`) |
| `StepPalm` | Polearm/Bayonet Stab f22–31, Agile/Thrust Slash f10–14 | The same with a step (`lunge`). His copy of that move travels 0.17 m on 1–8 and 0.04 m on 14–23, where the katana's glides |
| `ButtStrike` | Pro Magic Pack/Standing 1H Magic Attack 02 f9–46 | The rod turned back along his arm, the butt in the face (`cross`) |

`Walk`, `Run`, `Crouch`, `Jump`, `Block`, `HitRecoil`, `BackStep`, `Death`, `Launched`, `GetUp`, `Kunai` and his other kicks and punches are drawn with the rod in his right hand. `Throw`, `Grab`, `Roll` and the four unarmed finishers are borrowed from `KageCombat`.

**The mirrored exit.** The game turns him on frame 10 of the Side Switch, and the picture is mirrored there. On that drawing his feet are together, his chest is to the camera and the rod stands upright before it, so its mirror picture nearly is the same.

## Cues for the effects

`HibariFx` hears each move by its id (`MoveStart`, `Swing`, `Hit`, `Trait`). The moments, by frame:

| Move | Windup | Release | Contact | Fade | What it wants |
| --- | --- | --- | --- | --- | --- |
| `hibari.check` | 1, cocked on 5–7 | 8 | 9 | 12 | A short tick of blue steel, down over a quarter turn. No crescent |
| `hibari.thrust` | 1, drawn back on 4 | 6 | 8 | 11 | A straight line out of the cap, no wider than the rod |
| `hibari.backhand` | 1, coiled on 7 | 9 | 11 | 16 | The one broad stroke of the string, level at the chest |
| `hibari.lunge` | 1, feet together on 6 | 9 | 13 | 17 | A long thin line; dust on 3 and 13 |
| `hibari.tap` | 1, raised on 6 | 8 | 10 | 13 | A small spark at the deck, dust on 11 |
| `hibari.scoop` | 1, lowest on 7 | 9 | 11 | 17 | A rising hook, prong side first |
| `hibari.drop` | 1, highest on 5 | 7 | 9 | 16 | A blunt ring at the butt, not at the cap |
| `hibari.catch` | 1 | 4: the fork is open (glint) | – | 23: it is shut | The fork glints while it is open, and stops when it shuts |
| `hibari.bind` | – | 0: steel in the fork | 4–9: turned down | 14 | The biggest spark of the weapon, in the fork (the `guard` point, `Blade_Hilt`). While the switch is ready (`HibariMoves.SwitchReady`) a small light stays there |
| `hibari.turn` | 0 | 2: he springs | 10: he turns, 20: the thrust | 24 | A thin arc round the foe from side to side, then a brighter thrust than the plain one |

Colours: `#5f86c9`, core `#e6f1ff`, dark `#10142c` (`HibariStyle.look`). `Blade_Hilt` is the bottom of the fork and `Blade_Tip` the cap, so a trail between them follows the part that strikes.
