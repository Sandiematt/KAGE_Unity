# Ryūjin, the dragon trident: the move sheet

The contract between Ryūjin's fight, its drawings and its effects (SAN-325). The fight is `Combat/Styles/RyujinMoves.cs`, `RyujinMoves.Fighter.cs` and `RyujinStyle.cs`; the drawings are `Tools/kage_combat/characters/kage_ryujin.py`, the model `kage_ryujin_parts.py`, the sheets `Assets/Kage/Art/Sprites/KageRyujin`. The effects are `VFX/Weapons/RyujinFx.cs` ([brief](../weapon-vfx/ryujin.md)); the frames they were made to are under [Cues](#cues-for-the-effects). Where this page and the code differ, the code is right.

**How it wins:** by catching a landing. The sweeps throw a foe up, a ledge drops one, a jump brings one down. Whoever is falling when the fork goes up is held between the horns, and only then is the big thrust there.

## The weapon in the hand

- **The model**, after `docs/reference/final-act-weapons/08-ryujin.png`: a shaft in violet braid from a gold butt to a gold collar, a white dragon's head with gold antlers, whiskers and a violet eye, a straight point of gold and ivory, and a violet horn on either side of it. The lightning of the picture is not on the model. It belongs to a blow that landed.
- **Grip:** the right fist never leaves the butt. The left one slides along the braid: 0.51 m ahead of it in the stance, 0.69 m in a windup, 0.22 m in a thrust. Mizuchi does the opposite: there the shaft runs through the right hand.
- **Stance:** low and wide, the shaft nearly level (17 degrees), the fork at the height of the foe's lead shoulder.
- **Guard:** the shaft goes across him from the hip to the fork over his brow. A parry turns the blow down between the horns.
- **Reach:** 1.40 m from the right fist to the middle point. The horns begin 0.95 m out.
- **What strikes:** the fork, in one window 0.34 m wide (`Wide`): the three points are one contact, and a foe takes one hit from them. Sliding Impale, Angled Plunge, the prods and Fork Pin have nothing else. In Straight Thrust, Prong Sweep, Shaft Sweep, Fork Intercept and Dragon's Claim a length of shaft behind it strikes too, and in Shaft Check all of it.
- He wears his sheathed sword at the hip, as with every other weapon.

## How to read the numbers

- **Frames** are the game's, 60 a second. Startup is the frame the blow can first land on.
- **Ahead, up** are metres from his feet at that moment to the furthest point of the blow, without its radius. **Moved** is how far he has come by then, so it lands at *ahead + moved* from where he stood.
- **Gap** is how far the skeleton's hit point lies beyond the drawn one, as `SpriteBridge.Gap` counts it. A minus means that the drawing reaches further. **Apart** is the largest distance between the two on any frame of the window, in both directions together. The limit is 0.45 m.

## The moves

| Press | Move | Id | Startup / active / recovery (all) | Hits on | Level, damage | Ahead, up (moved) | Gap | Apart, at most |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Weapon | **Shaft Check** | `ryujin.check` | 11 / 4 / 16 (31) | 11-14 | Mid 6 | 1.33, 1.69 (+0.22) | +0.01 | 0.07 |
| ... Weapon | **Straight Thrust** | `ryujin.thrust` | 13 / 5 / 20 (38) | 13-17 | Mid 9 | 1.83, 0.87 (+0.22) | -0.01 | 0.02 |
| ... ... Weapon | **Prong Sweep** | `ryujin.prongs` | 15 / 5 / 28 (48) | 15-19 | Mid 10 | 1.67, 0.60 (+0.17) | +0.01 | 0.09 |
| Forward + Weapon, or Weapon out of a dash | **Sliding Impale** | `ryujin.impale` | 18 / 6 / 26 (50) | 18-23 | Mid 13 | 2.06, 0.97 (+1.46) | -0.01 | 0.04 |
| Back + Weapon | **Butt Strike** | `ryujin.butt` | 9 / 4 / 19 (32) | 9-12 | Mid 7 | 0.53, 0.93 (+0.14) | -0.05 | 0.09 |
| Down + Weapon | **Shaft Sweep** | `ryujin.sweep` | 13 / 5 / 24 (42) | 13-17 | Low 7 | 1.80, 0.38 (+0.04) | +0.03 | 0.14 |
| Up + Weapon, Back + Kick, or Weapon after a sweep that landed | **Fork Intercept** | `ryujin.fork` | 12 / 7 / 23 (42) | 12-18 | Mid 7 | 1.35, 1.72 (+0.11) | +0.01 | 0.03 |
| ... Weapon, once the fork has caught him | **Dragon's Claim** | `ryujin.claim` | 9 / 6 / 25 (40) | 9-14 | Mid 16 | 2.08, 0.79 (+0.10) | -0.01 | 0.03 |
| Weapon in the air | **Angled Plunge** | `ryujin.plunge` | 8 / 23 / 9 (40) | 8-30 | Overhead 11 | 1.54, 0.30 (+0.00) | -0.01 | 0.02 |
| Punch | **Fork Prod** | `ryujin.jab` | 8 / 4 / 12 (24) | 8-11 | High 5 | 1.70, 1.10 (+0.15) | -0.01 | 0.02 |
| ... Punch | **Horn Rake** | `ryujin.rake` | 10 / 4 / 16 (30) | 10-13 | Overhead 6 | 1.76, 0.93 (+0.19) | -0.00 | 0.05 |
| Forward + Punch, or Punch out of a dash | **Stepping Prod** | `ryujin.step` | 11 / 5 / 16 (32) | 11-15 | High 6 | 1.90, 0.86 (+0.25) | -0.01 | 0.03 |
| Down + Punch | **Shin Prod** | `ryujin.lowJab` | 8 / 4 / 14 (26) | 8-11 | Low 4 | 1.75, 0.39 (+0.12) | +0.02 | 0.23 |
| Down + Punch, foe on the floor | **Fork Pin** | `ryujin.pin` | 14 / 5 / 17 (36) | 14-18 | Mid 7 | 1.81, 0.08 (+0.19) | +0.09 | 0.09 |
| Punch in the air | **Falling Prod** | `ryujin.airJab` | 8 / 7 / 15 (30) | 8-14 | Overhead 6 | 1.82, 0.81 (+0.00) | -0.01 | 0.04 |
| Kick | **Front Kick** | `ryujin.kick` | 9 / 5 / 12 (26) | 9-13 | Mid 5 | 1.08, 1.04 (+0.57) | +0.01 | 0.28 |
| Forward + Kick | **Push Kick** | `ryujin.push` | 9 / 5 / 14 (28) | 9-13 | Mid 5 | 1.07, 1.04 (+0.57) | -0.00 | 0.28 |
| Down + Kick | **Low Kick** | `ryujin.lowKick` | 8 / 5 / 12 (25) | 8-12 | Low 4 | 0.94, 0.05 (+0.00) | +0.16 | 0.22 |
| Kick in the air | **Drop Kick** | `ryujin.airKick` | 6 / 17 / 11 (34) | 6-22 | Overhead 5 | 0.92, 0.94 (+0.00) | +0.07 | 0.19 |

**Damage** is at level 1. Front Kick, Push Kick and Low Kick have the spear family's frames and numbers, with links of their own. The throw, the roll, the back step, the kunai and Kage's three great kicks are as with every weapon. There is no rage art and no finisher.

### Links

| After | Press | Comes |
| --- | --- | --- |
| Shaft Check | Weapon / Kick | Straight Thrust / Push Kick |
| Straight Thrust | Weapon | Prong Sweep |
| Prong Sweep, Shaft Sweep, **landed** | Weapon, any direction | Fork Intercept: see the trait |
| Fork Intercept, **caught** | Weapon | Dragon's Claim |
| Butt Strike | Weapon | Sliding Impale, after him |
| Fork Prod | Punch / Weapon / Kick | Horn Rake / Straight Thrust / Front Kick |
| Horn Rake | Weapon | Prong Sweep |
| Stepping Prod, Front Kick | Weapon | Straight Thrust |
| Shin Prod | Punch / Weapon | Horn Rake / Shaft Sweep |
| Turning Side Kick | Weapon | Sliding Impale |

## The trait: Dragon Fork

1. **Something brings the foe down.** Prong Sweep throws him 1.3 m up, Shaft Sweep 1.1 m. He may also have jumped, or be dropping off a ledge.
2. **Fork Intercept meets him.** It asks one thing when it lands: is he in the air and on his way down (`Fighter.IsFalling`, faster than 0.5 m/s)?
   - **Falling:** he is caught. He hangs between the horns, goes with the fork, and until frame 30 Weapon opens the thrust with him still there.
   - **Rising:** he is only met: 7 damage and a small push.
   - **Standing:** the same, and he keeps his feet.
3. **Dragon's Claim** follows from frame 15 of the fork. The horns are levered down before Kage with the foe in them, and the thrust goes through at the height of his chest. No button and no other link plays it.

**The timing.** Out of a sweep that landed, the fork can start from frame 19 (Prong Sweep) or 17 (Shaft Sweep). Whoever mashes gets it there, and it meets the foe while he still rises. Pressed 3 to 13 frames after that (Prong Sweep), or 1 to 9 (Shaft Sweep), it catches. Later he has landed. These figures come from the fight's own formulas for a foe of Kage's mass who was hit on the first frame. A heavier foe flies lower and is back sooner.

**A flat thrust never catches.** Only `ryujin.fork` is in the style's `catchMoves`.

**What beats it:** a foe inside the fork. Most thrusts pass him by: only the last 0.3 m of the weapon strikes. Where the shaft does land, its inner 45 % (from the front hand) does 0.7 of the damage. He has Shaft Check, Butt Strike (4.6 m/s of push) and the boots against that, and all of them are slower than a quick jab.

In code: `catchMoves`, `catchKb` and three `cancels` in `RyujinStyle`; the hooks are `StyleHooksShape` and `StyleCancelStep` (`Fighter.Style.Hooks.cs`); `HoldOnHorns` (`RyujinMoves.Fighter.cs`) carries the foe with the fork on frames 12 to 30 of the intercept and 0 to 8 of the claim. It lets go of anybody who is no longer falling.

## Cues for the effects

Violet `#9A3DF0` for the body of a stroke, ivory `#FFF0C4` for its heart, `#2A1044` for its rim (`WeaponLook`). `Blade_Hilt` in the manifest is where the horns begin, `Blade_Tip` the middle point; both are on every drawing.

**Lightning only follows a contact that landed.** So nothing of it is on a frame of a move: hang it on the hit, and on the trait's own cue `"catch"`, which comes with a clean catch alone. A miss and a guarded blow stay dark.

| Move | Frame | What happens |
| --- | --- | --- |
| Shaft Check | 7 / 11 | drawn in upright / both fists out, the shaft before his face |
| Straight Thrust | 9 / 13 / 17 | furthest back / the fork arrives / fully out |
| Prong Sweep | 11 / 13 / 15 / 19 | wound behind him / passes the camera / through the ribs / the horns come up under the foe |
| Sliding Impale | 4 to 17 / 18 / 23 | the long step / the lead foot lands, contact / he stops |
| Butt Strike | 6 / 9 | the fork over his shoulder / the gold end lands |
| Shaft Sweep | 9 / 13 to 17 | wound behind him / the fork at shin height, dust along it |
| Fork Intercept | 9 / 12 / 18 | lowest / contact / the end of the blow: 2.1 m up |
| a catch | with the hit | trait `"catch"`: a bolt from horn to horn over the foe. It may stand while he hangs there |
| Dragon's Claim | 0 to 8 / 9 / 14 | the foe is levered down in the horns / the thrust: the one big discharge of the weapon / fully out |
| Angled Plunge | 6 / 8 / landing | the butt over his shoulder / the fork comes down / he lands on it |
| Horn Rake | 7 / 10 | the horns highest / down over the guard |
| Fork Pin | 9 / 14 | the butt high / the points in the deck, 1.8 m ahead |

## Where the motion comes from

All of it is real motion from the Combat Library. The trunk is the take's, the rear arm and the shaft are aimed over it, and the front hand finds the braid. "Planted" means that both feet stand where the stance has them and only the hips move. The steps in the C# (`Way`) are the way of the drawn feet, frame by frame.

| Clip | Take, source frames | What is done to it |
| --- | --- | --- |
| `ryujin.check` | `Standing 2H Magic Attack 04` 1, 18 to 33, 97 | planted |
| `ryujin.thrust` | `Standing 1H Magic Attack 01` 1 to 70 | planted; the front hand slides from 32 to 11 mm |
| `ryujin.prongs` | `standing melee attack horizontal` 1 to 36, then the idle | planted; the shaft goes round outside him and comes up |
| `ryujin.impale` | `great sword slash (2)` 25 to 62 | its own long passing step, and the step back into the stance |
| `ryujin.butt` | `Hook Punch` 1 to 66 | planted; the right hook carries the butt |
| `ryujin.sweep` | `great sword slash` 1 to 39 | planted, low |
| `ryujin.fork` | `Standing 2H Cast Spell 01` 1 to 66 | planted; out of a deep crouch |
| `ryujin.claim` | the end of the fork, then `Standing 2H Magic Attack 02` 30 to 58 | planted; begins in the fork's last pose (`enter=False`) |
| `ryujin.plunge`, `airJab` | `sword and shield attack` 19 to 38, its leap | legs tucked |
| `ryujin.jab` | `Cross Punch` 1 to 61 | planted |
| `ryujin.rake` | `sword and shield attack (4)` 1 to 31 | planted |
| `ryujin.step` | `Bayonet Stab` 10 to 65 | the back foot planted, the lead one steps out and back |
| `ryujin.lowJab` | `crouch to standing idle` | planted, low |
| `ryujin.pin` | `sword and shield casting` 1 to 90 | planted |
| `ryujin.kick` (`push` too) | `standing melee attack kick ver. 2` 8 to 40 | the shaft in his right fist |
| `ryujin.lowKick`, `airKick`, the three techniques, the falls | his approved clips | the same |
| `Idle`, `Kunai` | `great sword idle (3)` 34 to 64 | planted |
| `Walk` / `Run` / `Crouch` / `Jump` | `great sword walk` / `great sword run (2)` / axe `crouch idle` / axe `standing jump` | in the run the dragon's head is behind his shoulder |
| `Block`, `Parry`, `HitRecoil`, `BackStep` | axe `block idle`, `block react large`, `react large gut`, `Standing Dodge Backward` | the first three planted |

`Throw`, `Grab`, `Roll` and the four unarmed finishers are borrowed from `KageCombat`. There is no `IronGuard`: Back + Weapon is no counter stance here. The clips also carry the spear family's move names, so that the family's own moves would find a picture on this set. With Ryūjin in hand no button plays one of them.

## Feet

Measured on the finished drawings with the move's own steps: how far a foot that lies on the deck moves over it, the longest single time it is down.

| | Longest slide |
| --- | --- |
| The moves of its own: string, impale, butt, sweep, fork, claim, prods, rake, pin | 0.8 to 1.8 cm |
| Front Kick, Push Kick | 7 cm, the kicking foot as it comes back. Mizuchi has 25 to 27, Tetsugan 19, Onikiri 52 |
| Low Kick | 14 cm. Mizuchi has 19, Tetsugan 25, Onikiri 22 |

Compass Heel, Returning Heel and Turning Side Kick are the same drawings of his legs and the same steps as with every other weapon.

## Changing something

- **Frames:** the windows and lengths stand in `RyujinMoves.cs` and in the table `MOVES` of `kage_ryujin.py`. Change both and draw the clip again: a clip gets its drawings where the time goes. Once `played_kage.json` has an entry `KageRyujin`, that is used instead of the table.
- **Poses and steps** in the C# were solved from the drawings. A clip that is drawn again needs its lines solved again.
- **Sheets** are stored at half scale with every drawing kept (45 a second). `optimize_sheets.py` as it stands would thin them.
