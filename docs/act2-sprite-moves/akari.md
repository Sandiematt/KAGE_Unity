# Akari, the Memory Blade: the ring kit

The contract between her fight, her drawings and her effects. It carries out [akari-ten-rings-redesign.md](../akari-ten-rings-redesign.md) (the owner's order of 2026-12-30) and replaces the war fans. The fight is `Boss/Abilities/AkariFight*.cs` and `Character/Roster/AkariStyle.cs`, the drawings are `Tools/kage_combat/characters/akari_*.py`, the effects `VFX/SubBoss/*Akari*`, and what all three share is in `Boss/Abilities/AkariRings.cs`. Where a number had to change in the making, the code is right and this page was changed after it.

**Her body, head, hair, bodice, pauldron, obi, skirt and boots are final.** New are the ten rings, the mask she wears in III, the aura, and how she fights.

Since 2026-12-31 her head, hair, bodice, collar and pauldron are the owner's newer painting (`output/akari/sprite-study/Akari-Ink-Black.png`): a woman's calm profile in ink black, hair swept back from a parting with a loose fringe ahead of her face, a crimson bodice wrapped right over left with gold lapels and a blossom, and a stand collar open at the throat. Her eye is plain white with a glow and has no iris, lashes or lids: the owner's order. From the obi down, and in the rings, nothing changed, and neither did a move, a frame or a hit.

## Who she is in each phase

| | I, The Iron-Ring Duelist | II, The Crimson Orbit | III, Hannya, the Demon Unbound |
| --- | --- | --- | --- |
| Health | 100–80 % | 80–40 % | 40–0 %, Tenfold Judgment once at 15 % |
| Stance, clip | plain | `crimson` | `demon` |
| Rings on her forearms | 5 and 5 | 3 and 3 | none, and the mask on her face |
| Rings in the air | none | 4 in orbit round her | 10 in an arch behind her |
| How she fights | Close, 1.0 to 2.2 m, fast hands | Keeps him out, 2.6 to 5.2 m. Whoever comes inside 2.1 m is answered at once | All over him, while the rings strike by themselves |
| What it teaches | Her rhythm, and that red means move | Height, returning rings, and how to come in | Two rhythms at once |
| Speed / cooldowns / damage | 1.12 / 0.52 / 1.36 | 1.24 / 0.44 / 1.48 | 1.36 / 0.36 / 1.6 |
| Rate of her moves | 1.12 | 1.20 | 1.28 |

## What the film taught

The owner's reference is the duel of father and son in *Shang-Chi* (contact sheets of it are in `output/akari/rings/ref`, for looking only). We take how rings **move and are used**, never a design, a name or a picture from it. Our rings are dark lacquer and engraved gold, our light is sakura and crimson.

| Seen there | What it means | Here |
| --- | --- | --- |
| Five rings follow each hand as beads on an invisible string, a breath late, through whole circles of the body | The rings lag, swing past and settle. They are never glued to a hand and never fly dead straight | Every chain and every orbit: 5 to 7 frames behind the hand, 1.5 of overshoot. `chainOfFive`, `goldWhip` |
| Strings lash into each other. Each meeting is one white flash that lights the floor | A clash is a white core, a ring of light on the deck and nothing else | `Parry` and `Guard` contacts |
| Both sink into wide bow stances and push five rings against five, one line of light between them, until it bursts | A contest of rhythm | `ringLock` |
| Forearms full of rings against open hands: a trap, a turn, an elbow over the top | Short hands, no wind-up from the hip | `trappingHands`, `elbowSky`, `independentCross` |
| The forearm held up, a blow stopped on the rings, light crawling between them | The rings are armour | `ironBridge`, `sakuraReversal` |
| Leaps off a blast at the feet, rings as steps under the boots | Rings carry weight | `skyStepVault`, `fallingStar` |
| The dive with the palm first, a crater of light | A mark on the floor, and be gone | `fallingStar` |
| Rings stacked into a spinning saw | One heavy thing instead of five light ones | `ringSaw` |
| Rings pressed together between the palms, a core turning inside a shell | Power gathers for a long time and shows it | `heartOfTen` |
| All ten round one body, slow, then still | Calm before the end | the aura of III, the Requiem |

## Two layers, never mixed

**Her body and aura** go sakura pink, then deep crimson, then blood wine. **A ring that attacks** has one of five colours, and a shape of its own so that nobody has to tell pink from red:

| Ring | Colours | What it does | Its shape | What he does |
| --- | --- | --- | --- | --- |
| Gold | `#F6C674`, `#FFE8A3` | A blow that can be parried and guarded | A clean engraved ring, a hard four-point glint | Parry, or guard |
| Crimson | `#FF2438`, `#8E1530` | No guard and no parry stops it | A torn, jagged rim round a black heart | Dodge or jump |
| Pink | `#FF85C0`, `#FFC2E0` | Goes past him and comes back | A long curved tail of petals | Parry or dodge, twice |
| Ivory | `#FFF6E8` | Safe ground | A calm floor of light, petals falling slowly | Stand in it |
| Purple | `#A855F7`, `#D8B4FE` | Hangs by itself, then strikes on a beat | A thin second ring that shrinks onto it. When they meet, it strikes | Watch it and parry its beat |

## How to read the numbers

- **Metres are the game's**, at her size (1.40), from the middle of her feet at that moment. In a character file one of them is **35.17 mm**. Two who touch stand 0.9 apart. Kage standing: head 1.53, chest 1.2, hips 0.82, shins 0.2 to 0.5.
- **Frames are the move's**, 60 a second at rate 1. Her rate makes them shorter in the game.
- **Front is her left, ahead of her and further from us. Rear is her right, nearer to us.** Code: `FistF`, `FootF`, `ShinF` and `Fist`, `FootN`, `ShinN`, `KneeN`. Clips: `off_rings`, `LeftArm`, and `rings`, `RightArm`. In the game: `SpritePoint.HandL`, `ElbowL`, and `HandR`, `ElbowR`.
- An elbow strikes with the folded arm's fist point, as Hisame's does.
- A blow is drawn within 0.45 m of its hit point, better 0.15. The table gives the fist or the heel. **What a ring reaches beyond it is drawn by the game and struck by the ring**, not by the picture.
- **A snap** ("snaps a Gold ring 1.8 m") leaves the fist on the first frame of the blow, is at 1.8 m four frames later and home six after that. Fist and rings are one window (`HitWindow.line`), so they strike, are guarded and are parried once. Snap, whip and chain are measured from her feet.
- A parry ends a Pink ring or the saw, on either pass.
- Damage is in the JS numbers, through `AkariFight.Dmg`, and is fixed on every window.
- Takes: `akari:` is a file of `Combat Library/Akari`, any other name a path under `Combat Library`. Both kinds are turned rightly by `render.py` (measured 2026-12-30: all of `Unarmed`, `Bosses`, `Agile` and `Capoeira` have one skeleton). Strips of all of them are in `output/akari/takes`, by folder, with the frame numbers a clip table counts in. The frames named here are a start, not a law.

## Phase I: The Iron-Ring Duelist

| Move | Frames | Blows: frames, level, damage | Strikes with | Lands (m ahead, m up) | Ring | Travel (m, frames) | What else | Takes |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `akari.ironSnap`<br>Iron Snap | 32 | 12–14 Mid 5, light | rear fist | 1.22, 1.36 | Gold | +0.25 on 5-12 | Opens every string and answers a miss | `Unarmed/Cross Punch` f22-46 (fist furthest f34) |
| `akari.quadFlurry`<br>Quad Ring Flurry | 66 | 13–15 Mid 4, light<br>23–25 Mid 4, light<br>34–38 High 5, cut<br>47–51 Mid 8, heavy | front fist<br>rear fist<br>front fist<br>rear fist | 1.05, 1.40<br>1.08, 1.38<br>1.08, 1.44<br>1.16, 1.34 | Gold<br>Gold<br>Gold<br>Gold | +0.22 on 8-13, +0.18 on 18-23, +0.15 on 29-34, +0.25 on 41-47 | Blows 3 and 4 snap a Gold ring 1.8 m off the fist. `off_rings` 5>4 on 34-44, `rings` 5>4 on 47-58 | `Unarmed/Quad Punch` f1-66 |
| `akari.elbowSky`<br>Elbow to the Sky | 48 | 13–15 Mid 5, light<br>25–29 High 9, launches | front fist<br>rear fist | 0.80, 1.38<br>0.92, 1.62 | Gold<br>Gold | +0.35 on 5-13, +0.20 on 19-25 | – | `Unarmed/Elbow Uppercut Combo` f8-56 |
| `akari.flyingKnee`<br>Flying Knee Blitz | 52 | 15–19 Mid 7, cut<br>27–31 Mid 8, heavy | rear knee<br>rear fist | 0.78, 1.10<br>1.20, 1.30 | Gold<br>Gold | +1.70 on 5-18, 0.35 off the deck | Blow 2 snaps a Gold ring 1.8 m. Her gap closer from 1.8 to 3.4 m | `Unarmed/Flying Knee Punch Combo` f1-60 |
| `akari.ankleSweep`<br>Ankle Sweep | 40 | 16–20 Low 6, trips | front heel | 1.24, 0.12 | Gold | +0.30 on 7-16 | Opens a standing guard | `Capoeira/rasteira 1` f6-33 |
| `akari.axeHeel`<br>Axe Heel | 48 | 22–26 Overhead 10, floors | front heel | 1.30, 1.10 | Gold | +0.30 on 8-18 | Opens a low guard. The boot is over his head from 14 | `Capoeira/martelo 3` f16-43 |
| `akari.crimsonPalm`<br>Crimson Palm Blast | 54 | 25–30 Unblockable 11, throws 2.4 m | rear fist | 1.16, 1.24 | Crimson | +0.25 on 16-25 | A shock ring 1.3 m wide at the palm. The first thing of hers no guard stops: step back or dodge | `Unarmed/Punching` f1-27, open palm (`palm`) |
| `akari.weaveSnap`<br>Weave and Snap | 42 | 14–17 Mid 8, heavy | front fist | 1.06, 1.38 | Gold | -0.20 on 2-8, +0.50 on 9-14 | Nothing touches her from 3 to 10. Her way out of a beating in I: the 4th blow in a row meets it | `Capoeira/esquiva 2` for the slip, `Unarmed/Hook Punch` f38-56 for the hook |
| `akari.trappingHands`<br>Trapping Hands | 58 | 11–13 Mid 3, light<br>21–23 Mid 4, light<br>33–37 Mid 8, throws 1.4 m | rear fist<br>front fist<br>both fists | 1.00, 1.36<br>0.80, 1.36<br>1.12, 1.22 | Gold<br>Gold<br>Gold | +0.30 on 4-11, +0.25 on 27-33 | **New.** Her ringed forearm knocks his guard aside, the other elbow comes in over it, and both palms push. Where blow 1 touches him he is drawn 0.25 m in | `Unarmed/Elbow Punching` f10-45, `Unarmed/Punch Combo` for the palms |
| `akari.ironBridge`<br>Iron Bridge | 50 | none | – | – | – | - | **New.** Both forearms crossed before her, ten rings ringing. From 6 to 28 a blow from the front is stopped on the rings and sets off the answer. Left alone she is open for 22 | `Unarmed/Punch Combo` guard, arms by `point` |
| `akari.ironBridge.answer`<br>Iron Bridge, turned | 44 | 14–16 Mid 5, light<br>26–30 Mid 8, heavy | front fist<br>rear fist | 0.80, 1.36<br>1.18, 1.32 | Gold<br>Gold | +0.48 on 6-14, +0.20 on 20-26 | The lock holds 10 frames, she turns his weapon aside and steps in. Blow 2 snaps a Gold ring 1.8 m. He can guard from his 10th frame | `Unarmed/Elbow Uppercut Combo` f8-22, `Unarmed/Cross Punch` f26-46 |

## Phase II: The Crimson Orbit

| Move | Frames | Blows: frames, level, damage | Strikes with | Lands (m ahead, m up) | Ring | Travel (m, frames) | What else | Takes |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `akari.sakuraReversal`<br>Sakura Reversal | 60 | none | – | – | – | - | **Signature.** Two Gold rings spin in front of her hands. From 6 to 36 a blow from the front is caught between them. Left alone she is open for 24 | `Capoeira/esquiva 1` (low, both hands ahead) |
| `akari.sakuraReversal.answer`<br>Sakura Reversal, the heel | 46 | 18–23 Unblockable 13, throws 4.0 m | front heel | 1.30, 1.12 | Crimson | round him on 2-8 | His blade is held for 10 frames of stop, she turns round him and kicks from behind. Red from frame 0, and he is free again on 10 | `Capoeira/chapa-giratoria` f44-80 |
| `akari.ringRepulse`<br>Ring Repulse | 44 | 16–20 Unblockable 7, throws 3.0 m | rear heel | 1.24, 1.04 | Crimson | +0.18 on 9-16, -0.30 on 26-38 | Armoured from 0 to 16. A shock ring 1.4 m wide. Played at one frame a sixtieth in every phase, so that he has all 16 to see it. Her way out of a beating in II | `Capoeira/bencao` f8-31 |
| `akari.backflipVolley`<br>Backflip Ring Volley | 66 | none | – | – | – | -2.80 on 5-33 | Nothing touches her from 6 to 34. She is 0.95 m up on 19 and down on 34. Rings leave on 38 (Gold, Mid 4), 44 (Gold, High 4) and 50 (Pink, Mid 5, comes home) | `akari:Backflip` f27-72, then `Unarmed/Hook Punch` f24-54 for the throws |
| `akari.goldWhip`<br>Gold Ring Whip | 50 | 16–19 Mid 6, cut<br>28–32 High 8, heavy | front fist<br>rear fist | 1.10, 1.34<br>1.14, 1.42 | Gold<br>Gold | +0.20 on 9-16, +0.15 on 22-28 | The table gives the fist. The four orbiting rings lash out from it as one chain to **3.8 m** and are back within 10 frames. Level, then slanting down | `Unarmed/Combo Punch` f36-84 |
| `akari.returningOrbit`<br>Returning Orbit | 46 | none | – | – | – | - | Pink rings leave on 18 (Mid 5) and 28 (High 5), in III a third on 36 (Low 5). Each flies 1.6 m past him, hangs 12 frames and comes back through him to her wrist. **She does not wait for them** | `Unarmed/Hook Punch` f24-60, second throw mirrored |
| `akari.crimsonWave`<br>Crimson Sweep Wave | 50 | none | – | – | – | +0.20 on 12-22 | On 22 a wave of rings runs along the deck: Unblockable 9, 0.7 m high, 9 m/s, 6.5 m far. Jump it or dash through | `Unarmed/Roundhouse Kick` f18-48 |
| `akari.purpleSnare`<br>Suspended Snare | 38 | none | – | – | – | - | On 18 two Purple rings (three in III) stay in the air on the way to her, 1.1 m apart. Each closes a shrinking lock and strikes 26 frames later, 9 frames after the one before: Mid 5 | `akari:Standing 1H Magic Attack 01` f10-34 |
| `akari.skyStepVault`<br>Sky-Step Vault | 48 | 24–30 Overhead 8, cut | front heel | 0.95, 0.70 | Gold | over him, to 2.6 m behind his back, 1.9 m up on 20 | Two rings are the steps she runs up: under her rear boot on 10, her front one on 16. The heel comes down on his head, and off it she goes over him | `akari:Flying Kick` f1-40 |
| `akari.chainOfFive`<br>Chain of Five | 84 | 22–26 High 5, cut<br>40–44 Low 6, cut<br>62–67 Overhead 10, floors | front fist<br>rear fist<br>both fists | 1.02, 1.50<br>0.95, 0.50<br>1.05, 1.00 | Gold<br>Gold<br>Gold | +0.30 on 12-22, +0.25 on 30-40, +0.30 on 52-62 | **New.** Five rings strung like beads follow her hands a breath late: once round over her head and across at his face, once round low at his shins, and down from above. Reach **3.4 m**. Always the same count of three | `akari:Standing 2H Magic Attack 04` f14-79 for the turn, wide low stances |
| `akari.ringLock`<br>Ring Lock | 118 | none | – | – | – | - | **New signature.** A deep bow stance, both palms out, and five Gold rings run down one line at him, each Mid 4: they reach him 26, 40, 52, 63 and 73 frames in, a little faster each time, in true sixtieths of a second. Light blows do not stop her. **Four of the five parried: the lock breaks**, the rings burst back and she reels 50 frames. Otherwise she is open from 76 | `akari:Standing 2H Magic Attack 01` f11-58, stance as low as the skirt allows |
| `akari.ringSaw`<br>Ring Saw | 44 | none | – | – | – | - | **New.** On 20 five rings close edge to edge into a wheel. It rolls along the deck (Pink, Low 6, 7 m/s, 4.4 m), grinds on the spot for 22 frames, and rolls home at 9 m/s: jump it twice, or parry it on the way back | `akari:Standing 1H Magic Attack 03` f12-47, an underarm bowl |

## Phase III: Hannya, the Demon Unbound

| Move | Frames | Blows: frames, level, damage | Strikes with | Lands (m ahead, m up) | Ring | Travel (m, frames) | What else | Takes |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `akari.hannyasPrison`<br>Hannya's Prison | 26 | none | – | – | – | - | **Signature.** On 16 four rings lock round him: a cage 2.6 m wide for 180 frames. He can walk, guard, parry, dodge and strike in it, not leave it. The first of its rings strikes inward 47 frames after it has shut, then one every 32 (Purple, Mid 4). **Two of those parried: it shatters, and she reels 40.** She goes straight into the flurry | `akari:Standing 2H Magic Attack 01` f28-50, fast |
| `akari.hannyasPrison.flurry`<br>Hannya's Prison, the flurry | 130 | 14–16 Mid 3, light<br>24–26 Mid 3, light<br>35–37 High 4, light<br>63–66 Mid 5, cut<br>74–78 High 7, cut<br>104–109 Overhead 11, floors | front fist<br>rear fist<br>front fist<br>rear fist<br>rear heel<br>front heel | 1.05, 1.40<br>1.08, 1.38<br>1.08, 1.44<br>1.16, 1.34<br>1.16, 1.62<br>1.20, 1.00 | Gold<br>Gold<br>Gold<br>Gold<br>Gold<br>Gold | up to him, never through the cage: +0.80 on 2-12, then as he stands | No blow of hers within 10 frames of a pulse of the cage | `Unarmed/Quad Punch`, `Bosses/Mma Kick(1)` f12-36, `Bosses/Flip Kick` f1-45 |
| `akari.ringNodeBlitz`<br>Ring-Node Blitz | 96 | 18–24 Mid 5, cut<br>44–50 Mid 5, cut<br>70–76 High 8, heavy | front fist<br>rear fist<br>front heel | 1.05, 1.30<br>1.05, 1.25<br>1.20, 1.45 | Gold<br>Gold<br>Gold | through him, 3.4 m each: 14-26, 40-52, 66-78 | She leaves a Purple ring where each pass began. It strikes on the first beat that is free, about 34 frames after it was left | `Unarmed/Flying Knee Punch Combo` f1-30, `akari:Run Forward`, `Bosses/Flip Kick(1)` f4-46 |
| `akari.orbitCyclone`<br>Orbiting Cyclone | 68 | 18–21 Mid 4, light<br>30–33 Mid 4, light<br>42–47 High 8, heavy | front heel<br>front heel<br>front heel | 1.36, 1.12<br>1.36, 1.12<br>1.36, 1.48 | Gold<br>Gold<br>Gold | +2.20 on 12-46, 0.20 off the deck | Two Pink rings go round her, leave on 24 and 36 and come home (Mid 4) | `akari:Hurricane Kick` f1-40 |
| `akari.demonUpper`<br>Demon Backflip Upper | 52 | 16–21 Unblockable 10, launches | rear fist | 0.90, 1.70 | Crimson | -0.60 on 1-9, +0.90 on 10-16 | Nothing touches her from 0 to 11. A shock ring 1.2 m wide at the fist. Played at one frame a sixtieth in every phase, so that he has all 16 to see it. Her way out of a beating in III | `Unarmed/Back Flip To Uppercut` f44-66, f78-104 |
| `akari.independentCross`<br>Independent Ring Cross | 60 | 18–21 Mid 5, light<br>30–34 Mid 7, heavy | front fist<br>rear fist | 0.80, 1.36<br>1.12, 1.32 | Gold<br>Gold | +0.90 on 8-18, +0.25 on 24-30 | On 10 a Purple ring is planted on either side of him. They strike on 44 and 56 (Mid 5) | `Unarmed/Punch To Elbow Combo` f8-80 |
| `akari.fallingStar`<br>Falling Star | 92 | none | – | – | – | up 2.4 m, on top of it on 38, over his place, down on 54 | **New.** The rings throw her up. The place is marked in red on 24 and fixed on 40. She falls palm first: on 54 a burst on the deck, 3.0 m wide, Unblockable 12, floors him. Be out of it or in the air. She is open for 34 | `akari:Jump` f3-20, `Unarmed/Punching` f8-12, `akari:Female Crouch Pose` to land. Boots and palm land together |
| `akari.heartOfTen`<br>Heart of Ten | 140 | none | – | – | – | - | **New.** All ten rings gather between her palms, a core turning one way in a shell turning the other. An Ivory floor 1.8 m wide opens on 14, 1.6 to 2.4 m from him. On 60 the heart opens: everything ahead of her but that floor, Unblockable 15. The floor lasts two frames longer than the blast. Light blows do not stop her before that. She is open from 76, the longest opening of the fight | `akari:Standing 2H Magic Attack 03` f12-100, `akari:Standing 2H Magic Attack 01` f36-58 for the blast |

III has these again, drawn with bare wrists and the mask, as moves of their own with `.demon` after the name: `ankleSweep`, `sakuraReversal`, `sakuraReversal.answer`, `returningOrbit`, `crimsonWave`, `flyingKnee`. Same frames, same numbers.

## The shifts, and Tenfold Judgment

| Move | Frames | Blows: frames, level, damage | Strikes with | Lands (m ahead, m up) | Ring | Travel (m, frames) | What else | Takes |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `akari.shiftOrbit`<br>The Crimson Orbit | 108 | none | – | – | – | - | Nothing hurts her until 90. On 54 four rings leave her wrists (`rings`, `off_rings` 5>3) and he is pushed away without damage | `akari:Standing 2H Magic Area Attack 02` f9-77 |
| `akari.shiftHannya`<br>Hannya | 126 | none | – | – | – | - | Nothing hurts her until 108. All rings leave her (3>0 on 40), a hand passes over her face and the mask is there (`mask` on 62). The push on 78 | `akari:Female Crouch Pose`, `akari:Standing 2H Cast Spell 01` f18-50, `akari:Female Action Pose` |
| `akari.requiem`<br>Tenfold Judgment | 90 | none | – | – | – | up 2.6 m by 30 | Out of reach from 24. He is pushed away on 36 without damage | `akari:jump` f8-25, `akari:Female Dynamic Pose` |
| `akari.requiem.judgment`<br>Tenfold Judgment, the ten | 250 | none | – | – | – | hangs | Ten rings, one after the other. See the table | a held pose in the air. On each beat an arm falls as a conductor's does. `Unarmed/Punching`, `akari:Standing 1H Magic Attack 02` |
| `akari.requiem.spent`<br>Tenfold Judgment, spent | 130 | none | – | – | – | down by 14 | On one knee and open until 64, untouchable from 65, then up | `akari:Standing 2H Magic Area Attack 01` f27-52, `akari:idle` |

**The ten.** The first ring strikes on frame 40 of the judgment. These are true sixtieths of a second, whatever her rate.

| Ring | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| After the first | 0 | 28 | 54 | 78 | 90 | 112 | 123 | 134 | 154 | 188 |
| Colour | Gold | Gold | Gold | Gold | Gold | Purple | Purple | Purple | Pink | Gold and Crimson together |
| Damage | Mid 4 | 4 | 4 | 4 | 4 | 4 | 4 | 4 | 4 | Mid 14, heavy |

- A ring is seen for at least 18 frames before it strikes, and comes at him from the front or from above, never from behind. The next one is always the brightest. A blow of the ten doesn't throw him out of the count: short reel, no knockdown before the tenth.
- An Ivory floor 2.2 m wide opens on 150, not more than 2.6 m from him. In it the tenth passes over him.
- **Ten of ten parried**: the rings shatter, she falls to one knee, her guard is broken (`AddPosture(PostureMax)`, `FlushGuardBreak`) and a critical blow is his.
- Otherwise she comes down spent and is open for 50 frames. Nothing of his but a rage art ends it before that.
- The clang goes up with each ring (`0.90 + 0.045 × n`), and the tenth is a deep bell that breaks.

## How she strings and thinks

- **Chains** (`BossTuning`, id `akari`: chance 0.72, 0.88, 0.96, beat 8, 5, 2):
  - I: `ironSnap` → `quadFlurry`, `ankleSweep`, `axeHeel`, `trappingHands`. `flyingKnee` → `elbowSky`, `crimsonPalm`. `ankleSweep` → `axeHeel`, `weaveSnap`. `trappingHands` → `ironBridge`, `crimsonPalm`. `weaveSnap` → `trappingHands`, `ankleSweep`.
  - II: `returningOrbit` → `goldWhip`, `purpleSnare`, `crimsonWave`. `goldWhip` → `crimsonWave`, `ringSaw`. `purpleSnare` → `crimsonWave`, `chainOfFive`, `returningOrbit`. `crimsonWave` → `returningOrbit`, `ringLock`. `ringSaw` → `goldWhip`, `purpleSnare`. `backflipVolley` → `returningOrbit`, `ringLock`. `skyStepVault` → `goldWhip`, `purpleSnare`.
  - III: `independentCross` → `hannyasPrison`, `demonUpper`, `ankleSweep` (→ `demonUpper`). `ringNodeBlitz` → `orbitCyclone`, `crimsonWave`. `orbitCyclone` → `demonUpper`, `independentCross`, `ankleSweep`. `flyingKnee` → `independentCross`, `orbitCyclone`. `returningOrbit` → `ringNodeBlitz`, `flyingKnee`. `crimsonWave` → `fallingStar`, `flyingKnee`. `demonUpper` → `fallingStar`.
- **Fair, however fast.** At most 3 links in a chain in I, 4 in II and III (the prison counts as two), and then a breath of 24, 24 and 27 frames, which begins 10 frames after her last ring or Crimson blow has struck, and only when he is on his feet. After a blow that trips, floors or launches him no ring of hers lands for 24 frames. No Crimson within 40 frames of another. No two things that ask for a parry within 10 frames of each other. `ringLock`, `hannyasPrison`, `heartOfTen` and `fallingStar` begin only when nothing of hers is in the air. Not twice the same signature in a row.
- **I** stays at 1.0 to 2.2 m and runs in from beyond 2.4. **III** the same. No waiting, no poses, no catwalk, no teleport for its own sake.
- **II** wants 2.6 to 5.2 m. Inside 2.1 m she answers on her first free frame: `sakuraReversal` when he swings or dashes, `ringRepulse`, `backflipVolley` with room behind her, `skyStepVault` with a wall behind her. She rolls between them by weight, and never gives the same one three times. Between 2.1 and 6.5 m the pressure doesn't stop, and with nothing to press she closes to 3.8 m.
- A held guard is opened by height or by Crimson, a jump is met, a miss is punished. In III the low one is `ankleSweep.demon`, after a standing guard has been held for half a second.
- **How much he gets** (her real AI stepped outside Unity against a Kage who never strikes, 12 fights of 20 seconds each): openings of 24 frames and more, in 20 seconds, for one who guards and steps out of red: 6.0, 4.9 and 5.8 in the three phases; for one who never lowers his guard: 4.2, 4.6 and 2.5. III is meant to be answered by moving. If it proves too hard in play, shorten its chains first.
- **Out of a beating**: after the third blow in a row lands on her: `weaveSnap`, `ringRepulse`, `demonUpper`. The first two also clear a Kage who crowds her, as `crimsonPalm` does; the demon wants him close. One who presses the same thing over and over meets her guard and her parry. (`StepsAside`, which she had with her fans, was tried again: without her guard she took a third more from a string.) After her parry in I comes `trappingHands` or `quadFlurry`, and only when neither is ready the lone `ironSnap`. There is no substitution any more.

## Her aura

**Calm between her blows, fierce in them.** The owner, 2026-12-30: the first aura, with everything burning all the time, was too much to look at. With all of it taken away the attacks had no force. So the big things are still there, but only while she attacks.

- **Standing, all phases**: Raikon's aura (`RaikonAura.Sakura`) in pink: a line all round her and a glow outside it, small flames, embers, a light at her feet. As strong as his first phase in I, a step stronger in II and again in III. No arcs.
- **Attacking** (`AkariAura.Fury.cs`): tall flames rise behind her with the windup and leap as the blow lands, three rings of light go out from the fist or heel that struck, wider for a heavy blow, and lightning jumps between her rings in II and from the arch to the deck in III. All of it is gone 0.4 s after her last blow. The rings of a blow are solid and engraved, not circles of light.
- **The line lights up with her attacks**: a brighter pink as a blow opens and as a ring leaves her or comes home. White-hot is kept for what cannot be blocked, from its warning until it lands. A change of phase makes it surge for a second.
- **II**: four engraved rings go slowly round her, once in ten seconds, always behind her. Those that are away in an attack are missing.
- **III**: ten rings stand in an upright arch behind her head and shoulders. Those that are away are missing from it.
- **Launched, thrown, on the deck or beaten**: it goes out in a tenth of a second, all of it, and is lit again round her when she is on her feet.
- In the Requiem the court dims, the arch goes up and becomes the ten.

## How she moves

- A leap is fastest off the deck and slowest at its top, and falls faster and faster (`AkariFight.HeightAt`). A flip needs four tenths of a second in the air.
- Off the deck a clip says how high her lowest point is (`ground`, in mm), so that her hips go in one arc whatever her legs do.
- She does not vanish from one place to be in another. Orbiting Cyclone and Demon Backflip Upper are faster than a body could be, on purpose: plainer ones were tried and the owner missed them (2026-12-30).

**Budget**, for a phone: at most 18 effects and 40 particles alive in a hit, 60 in a set piece, no mesh over 1500 triangles, no allocation per frame, everything a move leaves gone 1.5 s after it.

## The drawings

- `rings` and `off_rings` (0 to 5, one value or one for each exposure) and `mask` (0 or 1) are fields of a clip. By stance they are 5 and 5; 3 and 3 with `crimson`; 0 and 0 with the mask for `demon`. The ring nearest the fist leaves first.
- Between the blows, plain: `Idle` `Walk` `WalkBack` `Run` `Crouch` `Jump` `Roll` `BackStep` `Block` `Parry` `HitRecoil` `Launched` `GetUp`. `@crimson`: `Idle` `Walk` `WalkBack` `Run` `Jump` `BackStep` `Block` `HitRecoil`. `@demon`: all thirteen.
- Only at the end, so drawn once, with bare wrists and the mask: `Death` `KnockOutLoser` `Impaled`. `Kneel` is for after the fight: no mask, one ring left on her front wrist, which she gives him in the story.
- Her stance in all three phases is the painting's ([akari_ten_rings_weapon.png](../reference/akari_ten_rings_weapon.png)): feet wide, both hands fists, the front one raised ahead of her, the rear one low by the hip.
- Everything is drawn in the paints of phase I. `AkariPaint` repaints it for II and III.
- 384 px a cell after `optimize_sheets.py`, 30 drawings a second between the blows and 34 in them, no sheet over 4096. The stage with Kage stays under 256 MiB on a phone: her whole set may take 175 MiB.
