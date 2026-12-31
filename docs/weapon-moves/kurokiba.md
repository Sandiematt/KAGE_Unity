# Kurokiba, the bearded masakari: the move sheet

The contract between Kurokiba's fight, its drawings and its effects (SAN-323). The fight is `Combat/Styles/KurokibaMoves.cs`, `KurokibaMoves.Fighter.cs`, `KurokibaMoves.Poses.cs` and `KurokibaStyle.cs`; the drawings are `Tools/kage_combat/characters/kage_kurokiba.py`, the model `kage_kurokiba_parts.py`, the sheets `Assets/Kage/Art/Sprites/KageKurokiba`. The effects are `VFX/Weapons/KurokibaFx.cs` and `KurokibaFx.Drawing.cs`: the frames they go by are under [Cues](#cues-for-the-effects). Where this page and the code differ, the code is right.

**How it wins:** he breaks a retreat. The axe goes out over the foe as far as he can lean and comes home with the hook of its beard behind him. Who backs away is brought into reach of his fists; who stands or guards is not, and a hook that catches nobody leaves him open for more than half a second.

**The edge and the beard work together.** The edge reaches 1.82 m, the inside of the beard only 1.17 m. A foe who is backing away when the edge meets him is not knocked on: it stops him, he comes along with the axe on its way home (`Fighter.BringAlong`), and the beard bites him at about 1.1 m and draws him to 0.92 m. Played by buttons alone: `Kage.Tests.WeaponTrickCheck`.

## The axe in his hands

- **The model**, after `docs/reference/final-act-weapons/06-kurokiba.png`: a dark haft in two orange wraps, gold collars and butt, a square iron poll behind and a broad black blade in front with a bright edge. The lower end of the blade runs down into the beard, whose inside is lined with gold. A gold boar looks out of each cheek over an ivory tusk.
- **Grip:** the right hand low on the haft, by the butt; the left guides the head from the upper wrap. The left is the lead hand: 0.85 m from it to the front of the edge.
- **Stance:** low and wide, the poll by his rear shoulder (124 degrees), the edge to the front. He runs with the head level before him, like a boar.
- **Guard:** braced across the haft, fists wide apart, the head up before him.
- **What strikes** is a different part of the axe from blow to blow:

| Part | On the line from the lead hand | Moves |
| --- | --- | --- |
| The head, edge first | 0.42 to 1 | chop, hew, reap, rise, wedge, the family's cuts |
| The outer edge alone | 0.94 to 1 | the hook on its way out |
| The inside of the beard | 0.30 to 0.49 | the hook on its way home |
| The poll | 0.50 to 0.74 | poll strike, the second punch |
| The haft, at his fists | – | haft check, step in |

## How to read the numbers

- **Frames** are the game's, 60 a second. "15 / 4 / 23" is startup, active and recovery: such a move is live on frames 15 to 18, counted from 0.
- **Lands** is metres from the middle of his feet at that moment, straight ahead and up, on the skeleton, without the radius of the blow.
- **Gap** is how far the skeleton's hit point lies beyond the drawn one (`SpriteBridge.Gap`), then the largest distance, either way, on any single frame of the window. The limit is 0.45 m.
- **Exposure** is one of the clip's key drawings, counted from 0. Between them he is drawn 45 times a second.

## The blows

| Press | Move | Frames | Hits | Level | Damage | Lands (ahead, up) | Gap, at most | Steps |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Weapon | `kurokiba.chop`<br>Short Chop | 15 / 4 / 23 (42) | 15–18 | Mid | 9 | 1.65, 1.00 | -0.01, 0.01 | planted |
| Weapon x2 | `kurokiba.poll`<br>Poll Strike | 12 / 4 / 22 (38) | 12–15 | High, heavy | 10 | 1.06, 1.42 | +0.02, 0.03 | planted |
| Weapon x3 | `kurokiba.hew`<br>Diagonal Hew | 22 / 6 / 32 (60) | 22–27 | Mid, heavy, knocks down | 21 | 1.73, 0.29 | +0.07, 0.02 | planted |
| Forward + Weapon, a dash + Weapon or Punch | `kurokiba.hook`<br>Overreaching Hook | 17 / 3 + 9 / 37 (66) | 17–19<br>20–28 | edge: Mid<br>beard: Mid, heavy, pulls | 7<br>8 | 1.82, 0.53<br>1.17, 0.60 | +0.01, 0.01<br>0.00, 0.01 | his hips go out and back over still feet |
| Back + Weapon | `kurokiba.check`<br>Haft Check | 9 / 4 / 20 (33) | 9–12 | Mid, pushes off | 6 | 0.70, 0.98 | 0.00, 0.00 | planted |
| a hook in somebody too heavy | `kurokiba.haul`<br>Step In | 12 / 4 / 20 (36) | 12–15 | Mid, heavy | 6 | 0.62, 0.99 | 0.00, 0.00 | one short step, +0.38 before it lands |
| Down + Weapon | `kurokiba.reap`<br>Ankle Reap | 14 / 5 / 27 (46) | 14–18 | Low, knocks down, hits a lying foe | 10 | 1.79, 0.28 | +0.03, 0.04 | planted |
| Up + Weapon | `kurokiba.rise`<br>Rising Edge | 15 / 6 / 28 (49) | 15–20 | Mid, launches | 15 | 1.65, 0.88 | -0.01, 0.04 | planted |
| Weapon in the air | `kurokiba.wedge`<br>Falling Wedge | 11 / 22 / 13 (46) | 11–32 | Overhead, knocks down | 16 | 1.68, 0.87 | -0.01, 0.03 | his jump's |

Armour (he keeps going through a light blow): hew 10–27, check 4–12, rise 6–18, step in 0–15. The rise can be followed by a jump from 25.

### Hands and boots

His own copies of the cleaver family's moves, so that Onikiri's stay as they are.

| Press | Move | Hits / length | Level | Damage | Lands | Gap, at most |
| --- | --- | --- | --- | --- | --- | --- |
| Punch | `cleaver.hack` | 10–15 / 28 | High | 9 | 1.65, 0.32 | +0.01, 0.02 |
| Forward + Punch | `cleaver.stepHack` | 10–15 / 33 | High | 9 | 1.65, 1.30 | -0.03, 0.05 |
| Punch x2 | `cleaver.hack2` (the poll) | 10–16 / 31 | Mid | 10 | 1.33, 0.93 | -0.01, 0.02 |
| Down + Punch | `cleaver.lowHack` | 10–15 / 28 | Low | 8 | 1.74, 0.37 | +0.02, 0.02 |
| Down + Punch at a foe on the deck | `cleaver.hew` (drawn by the hew's clip) | 18–25 / 44 | Mid | 14 | 1.73, 0.29 | +0.07, 0.02 |
| Kick | `cleaver.kick` | 10–15 / 30 | Mid | 8 | 1.08, 0.92 | -0.03, 0.06 |
| Forward + Kick | `cleaver.pushKick` | 10–15 / 32 | Mid | 7 | 1.08, 0.92 | -0.03, 0.06 |
| Down + Kick | `cleaver.lowKick` | 11–16 / 35 | Low | 7 | 0.84, 0.05 | +0.07, 0.05 |
| Kick in the air | `cleaver.airKick` | 6–34 / 44 | Overhead | 9 | 0.70, 1.03 | -0.15, 0.18 |
| Punch in the air | `cleaver.airChop` | 10–17 / 36 | Overhead | 10 | 1.66, 1.11 | -0.02, 0.07 |

His own three kicks (Compass Heel, Returning Heel, Turning Side Kick) are drawn with the axe in his right hand.

### Links

| After | Press | Comes | From frame |
| --- | --- | --- | --- |
| chop | Weapon / Kick | poll strike / push kick | 20 |
| poll strike | Weapon / Kick | hew / push kick | 19 |
| haft check | Weapon / Punch | hook / punch | 17 |
| **a hook that landed** | Punch / Weapon / Kick | what the button has | 32 |
| step in | Weapon / Punch / Kick | chop / punch / kick | 19 |
| ankle reap | Weapon | rising edge | 27 |
| punch, step punch | Weapon | poll strike | 15 |
| second punch | Punch or Weapon | hew | 17 |
| low punch | Weapon | rising edge | 15 |
| kick / Turning Side Kick | Weapon | hew / hook | 15 / its own |

## The trait: the Bearded Hook

`kurokiba.hook`, on Forward + Weapon, and on Weapon or Punch out of a dash.

1. **Out, frames 17–19.** Only the front of the edge is live, 1.8 m ahead. It chops: 7 damage, and the foe is pushed off. Whoever is hit by it is reeling when the beard comes, and is not hooked.
2. **Home, frames 20–28.** Now only the inside of the beard is live, and it comes in from 1.2 m to 0.6 m. Anybody it meets takes 8 damage. **A foe that is backing away** at that moment (a step or a dash back, a run or an attack that carries him off: `Fighter.Retreats`) is pulled as well: up to 0.6 m in 8 frames, and no nearer than 0.92 m. That is where the punch button reaches him, and he reels for 32 frames.
3. **Landed**, the hook opens to Punch, Weapon and Kick from frame 32.
4. **Missed** or guarded, it has no link: 37 frames until he stands again.

| What the pull never does | How |
| --- | --- |
| Take a foe past the edge of the stage or a cage | `DrawIn` keeps every step inside both; a foe who is outside already is let go (`Fighter.FollowHook`) |
| Take him off a ledge he shares no floor with | `FollowHook` lets go unless both have the same floor (`SameFloor`) |
| Take him through Kage | It stops 0.92 m from him; bodies are kept 0.72 m apart in any case |
| Drag a foe who is guarding, standing, lying or thrown | Not a clean hit on a retreating foe |

**Too heavy to come.** A foe that knockback moves less than 0.6 times as far as Kage (`MovedAtLeast`: Garan, Raikon, the Ironclad, the Husk), or whose armour took the blow while he backed off, stays where he is. Kage goes to him: the hook turns into `kurokiba.haul`, the Step In. He hauls himself along the haft, one short step of up to 0.47 m that ends at arm's length, and drives the haft into the foe's chest. If the foe is at arm's length already, nothing happens and the hook goes on.

In code: the `HookPull` and the three `StyleCancel`s are in `KurokibaStyle`; `PullStep` (`Fighter.Style.Hooks.cs`) moves the foe; `FollowHook` and `HaulStep` are in `KurokibaMoves.Fighter.cs`.

## Cues for the effects

`KurokibaFx` draws them, as described in [its brief](../weapon-vfx/kurokiba.md). These are the frames it goes by:

| Move | Frame | What happens |
| --- | --- | --- |
| `kurokiba.chop` | 12 / 15 / 18 | at the top / the edge passes his chest / low before him |
| `kurokiba.poll` | 9 / 12 / 15 | the head by his front knee / the poll comes up / at chin height. Iron, not steel: no cutting streak |
| `kurokiba.hew` | 5–15 / 19 / 22 / 25 | the circle over his head / hangs behind him / the edge comes through / the head stops just over the deck |
| `kurokiba.hook` | 14 / 17 / 20 / 20–28 | rises over / the edge lands far out / he begins to haul / the beard comes home. A line along the beard, pointing at Kage, would tell the two halves apart |
| the pull | the hit | trait cue `pull`, at the contact, pointing back at Kage. Without it the foe's feet raise dust |
| `kurokiba.haul` | 0 / 5 / 12 | the haft goes taut / his front foot comes down / the haft lands |
| `kurokiba.check` | 9 | the haft lands, at his fists |
| `kurokiba.reap` | 11 / 14–18 | round behind him, low / through the ankles |
| `kurokiba.rise` | 12 / 15 / 20 | lowest / the turned edge comes up / over his head |
| `kurokiba.wedge` | 8 / 11 / landing | highest / the edge comes down / he lands on it |

The manifest gives two points for every drawing: `Blade_Hilt` is the top of his left hand's place on the haft, and `Blade_Tip` is **the part that lands in this drawing** (the clip field `lead`): the front of the edge, the inside of the beard, the poll, or the middle of the haft. So a trail between the two always follows the part that strikes, and in the hook it changes from the edge to the beard at exposure 6.

## Where the motion comes from

All of it is real motion from the Combat Library. GREAT is `Great Sword Pack/great sword …`, AXE is `Pro Melee Axe Pack/standing …`, SHIELD is `Pro Sword and Shield Pack/sword and shield …`, MAGIC is `Pro Magic Pack/Standing …`. "Stood" means that both feet keep the places they have in his stance for the whole clip.

| Clip | Takes (source frames) | What was changed |
| --- | --- | --- |
| `Idle`, `Walk`, `Jump` | AXE idle, walk forward, jump | arms aimed to the low carry; Idle stood |
| `Run` | GREAT run (2) | the axe level ahead, back bent |
| `Block` / `Parry` / `HitRecoil` | GREAT blocking (2) / AXE block react large / GREAT impact (2) | stood |
| `kurokiba.chop` | SHIELD slash 1–40 | stood; chest turned so that both hands stay on the haft |
| `kurokiba.poll` | AXE melee combo attack ver. 3, 1, 36–50, then idle | stood |
| `kurokiba.hew` | AXE melee combo attack ver. 1, 18–60, then idle | stood, and sunk into the blow |
| `kurokiba.hook` | `Polearm/Bayonet Stab` 1–38 out, MAGIC 2H Magic Attack 02, 21–28 home, then AXE idle | his hips go 8 cm out and 6 cm back over still feet |
| `kurokiba.haul` | SHIELD slash 2–26, then AXE idle | its own short step; the rear foot lifted as it follows |
| `kurokiba.check` | MAGIC 2H Magic Attack 04, 1–101 | stood |
| `kurokiba.reap` | MAGIC 2H Magic Attack 01, 1–82 | stood low; the axe goes round past the camera |
| `kurokiba.rise` | MAGIC 2H Cast Spell 01, 1–66 | stood; the edge turned up |
| `kurokiba.wedge` | SHIELD attack 20–60 | |
| `cleaver.hack` / `hack2` | AXE melee combo attack ver. 3, 1–82 / ver. 2, 36–62 | stood |
| `cleaver.stepHack` / `lowHack` / `airChop` | GREAT slash (2) 7–31 / SHIELD slash (5) 1–41 / GREAT jump attack 17–57 | the second stood low |
| `Crouch` | the crouch of Kage's other axes | arms aimed to the low carry |
| Falls, kicks, back step, kunai, his three techniques | Kage's approved clips | the axe goes along in his right hand |

Clips that show no weapon are borrowed from KageCombat, by the same list as Onikiri and Iwakudaki (`BORROWS`).

## The feet

Metres that a foot slides in all while it is flat on the deck, rear / front, over the whole move, with the travel of the move added. Measured on the sheets, frame by frame.

| His own moves | Rear / front |
| --- | --- |
| Short Chop | 0.01 / 0.00 |
| Poll Strike | 0.00 / 0.00 |
| Diagonal Hew | 0.00 / 0.00 |
| Overreaching Hook | 0.13 / 0.10 |
| Haft Check | 0.01 / 0.02 |
| Step In | 0.17 / 0.05 |
| Ankle Reap | 0.03 / 0.03 |
| Rising Edge | 0.02 / 0.01 |

| Punches and kicks taken over | Kurokiba | Onikiri | Iwakudaki | Tetsugan |
| --- | --- | --- | --- | --- |
| `cleaver.hack` | 0.00 / 0.00 | 0.23 / 0.16 | 0.69 / 0.01 | 0.02 / 0.03 |
| `cleaver.stepHack` | 0.02 / 0.07 | 0.23 / 0.22 | 0.71 / 0.01 | 0.08 / 0.18 |
| `cleaver.hack2` | 0.02 / 0.05 | 0.29 / 0.89 | 0.12 / 1.13 | 0.03 / 0.05 |
| `cleaver.lowHack` | 0.02 / 0.01 | 0.92 / 0.67 | 0.63 / 0.47 | 2.70 / 2.76 |
| `cleaver.kick` | 0.01 / 0.21 | 0.02 / 1.07 | 0.12 / 0.77 | 0.08 / 0.21 |
| `cleaver.pushKick` | 0.00 / 0.21 | 0.03 / 1.09 | 0.11 / 0.78 | 0.07 / 0.25 |
| `cleaver.lowKick` | 0.15 / 0.33 | 0.26 / 0.32 | 0.41 / 0.31 | 0.12 / 0.33 |

## Changing something

- **Poses:** `KurokibaMoves.Poses.cs` was solved from the drawings, frame by frame, so that the lead hand and the part that lands are where the picture has them. A clip that is drawn again needs its keys and its line in `TakeSteps` solved again.
- **Frames:** the hit windows and lengths stand in `KurokibaMoves.cs` and in the table `MOVES` of `kage_kurokiba.py`. Change both and draw the clip again: a clip gets its drawings where the time goes. `played_kage.json` has no `KageKurokiba` yet; once Unity's exporter writes one, that is used instead of the table.
- **A clip that carries the head round behind him** (`weapon_yaw` from 180) starts with `roll` 180. Without it the axe head is the wrong way round against his stance.
- **Sheets:** stored at half scale like every set in the game, with every drawing kept (45 a second). `optimize_sheets.py` as it stands would thin them.
