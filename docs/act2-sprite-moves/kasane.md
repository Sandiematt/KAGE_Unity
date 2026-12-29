# Kasane, the Ledger Warden: the move sheet

The contract between his fight, his drawings and his effects. The fight is `Combat/Foes/KasaneMoves.cs` (normal moves and shared poses), `Boss/Abilities/KasaneAbilities.cs` (everything else) and `Combat/KasaneStyle.cs` (when he does what). The numbers below are taken from the code; if the two differ, the code is right and this page is old.

## Who he is in each phase

| | The Ledger | Balanced Accounts |
| --- | --- | --- |
| Clip | `Idle` | `Idle@balanced` |
| Stance | Squared up, weight between the feet. The sickle low in front of him, hook up, hand at the belt. The chain wound on the left forearm, fist at the breastbone, the weight hanging a hand's width under it. | The chain is let out. The left fist low and a little ahead, the weight turning slowly beside him on half a metre of chain. The sickle over the right shoulder, hook behind his head, elbow out. |
| Skeleton (metres) | left hand 0.12, 1.14; right hand 0.28, 0.90; sickle 46° | left hand 0.24, 0.94; right hand 0.04, 1.42; sickle 128° |
| How he fights | Keeps Kage at the end of the chain, 1.4 to 3 m. One entry, then he looks. Three casts at three heights, each with its own answer. Steps back from whoever gets inside, or meets him with a forearm. Turns a pressed blow aside on the taut chain. | Comes in and stays there. Sickle and weight by turns, never the same height twice. Goes over Kage's head, drags him in by the ankle, breaks the floor. Pressed, he hops away and makes it cost. |

**No attack belongs to both phases.** Every phase 2 clip has `stance='balanced'`: it begins and ends in `Idle@balanced`. 24 attack clips in all (12 a phase, the counter stance included), and `kasane.balance`, the phase change, which strikes nobody.

## How to read the numbers

- `attacks` and `arts` behind a clip are the files that draw it: `Tools/kage_combat/characters/kasane_attacks.py` and `kasane_arts.py`.
- **Metres are the game's**, from the middle of his feet at that moment, at his size (1.36). In a character file a game metre of his is **36.2 mm** (49.24 / 1.36). `land` and `kasane_reach.json` count the same metres. **The strike poses of Debit, Overhead Hook, Dead Weight and the last blows of Double Entry and Paid in Full were moved onto the drawn weapon on 2026-12-29**, by up to 0.4 m. For those, `Tools/kage_combat/kasane_reach.json` has where the blow lands now and the table where it was.
- **Frames are the move's**, 60 a second at speed 1. He plays phase 1 at 1.18 and phase 2 at 1.23, and the windup of the first blow 2 % faster still.
- An arrow in "Lands" is where the point is when the window opens and when it closes. Kage standing: the top of his head is at 1.64 with the katana and 1.56 with the cleaver, his chest at 1.19, his hips at 0.81. Crouched: the top of his head is at 1.40, in a low guard at 1.41.
- The exposures before the first strike share its windup evenly, so exposure *e* of *n* begins on frame `e × windup / n`. The recovery is shared the same way.
- Cues beginning with a dot are the move's id and that ending (`kasane.tally` + `.release`). `.windup` is the first frame of the tell, `.release` the frame it lets go, `.contact`, `.contact2`, `.contact3` the blows, `.fade` the frame after the last. Constants for the named ones are in `KasaneAbilities`.
- The sickle's hit line is straight, from the ring at its butt to 0.79 m ahead of the grip (0.58 m of skeleton), so whoever stands inside the hook is met by the haft. `whip=1` on the casts: there the weight strikes.
- Overhand casts turn **over the top away from Kage** (the angle falls all the way through the release). Scooped ones (`ledgerSweep`, `garnish`, the second of `closedAccount`, `strungUp`) come from behind him along the deck (the angle rises).
- No throw. He has no clip for one and no button that starts one.


## Phase 1: The Ledger

### The numbers

| Move | Clip, file | Frames | Blows: frames, level, damage | Strikes with | Lands (m ahead, m up) | Travel (m, frames) | Cues and their frames |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `kasane.tally`<br>Tally | `kasane.tally`, attacks | 49 | 19–24 Mid 6 | sickle point | 1.70, 1.27 → 1.51, 1.48 | +0.42 on 9–18, −0.10 on 32–44 | `.windup` 1, `.release` 16, `.contact` 19, `.fade` 25 |
| `kasane.upstroke`<br>Upstroke | `kasane.upstroke`, attacks | 57 | 19–25 Mid 8 | sickle point | 1.64, 1.41 → 0.69, 3.11 | +0.26 on 12–18, −0.16 on 36–50 | `.windup` 1, `.release` 16, `.contact` 19, `.fade` 26 |
| `kasaneChain`<br>Ledger Chain | `kasaneChain`, arts | 79 | 30–35 Mid 6 | the weight | 2.73, 0.71 | +0.10 on 26–30, −0.10 on 56–68 | `.windup` 1, `.release` 27, `.contact` 30, `.fade` 36, `.wrap` 50 |
| `kasane.weightFlick`<br>Weight Flick | `kasane.weightFlick`, arts | 51 | 19–23 High 4 | the weight | 2.38, 1.57 | +0.08 on 15–19, −0.08 on 32–42 | `.windup` 1, `.release` 16, `.contact` 19, `.fade` 24, `.wrap` 36 |
| `kasane.criticalReap`<br>Sickle Reap | `kasane.criticalReap`, arts | 59 | 22–27 Mid 8 | sickle point | 1.63, 1.04 → 0.97, 2.50 | +0.24 on 16–21, −0.14 on 36–46 | `.catch` 0, `.windup` 1, `.release` 19, `.contact` 22, `.fade` 28 |
| `kasane.flickReap`<br>Sickle Reap | `kasane.criticalReap`, arts | 53 | 22–27 Mid 5 | sickle point | 1.63, 1.04 → 0.97, 2.50 | +0.24 on 16–21, −0.14 on 36–46 | `.catch` 0, `.windup` 1, `.release` 19, `.contact` 22, `.fade` 28 |
| `kasane.overheadHook`<br>Overhead Hook | `kasane.overheadHook`, arts | 63 | 24–29 Overhead 7 | sickle point | 1.54, 1.14 → 1.34, 0.20 | +0.38 on 12–23, −0.12 on 42–54 | `.sickle` 1, `.windup` 1, `.release` 20, `.contact` 24, `.fade` 30 |
| `ledgerFang`<br>Ledger Fang | `ledgerFang`, arts | 79 | 30–34 Mid 5<br>46–50 Low 8 | sickle point | 1.70, 1.28 → 1.55, 1.43<br>1.65, 0.41 → 1.50, 0.44 | +0.62 on 18–29, +0.40 on 38–45, −0.14 on 60–72 | `.sickle` 1, `.windup` 1, `.release` 27, `.contact` 30, `.low` 37, `.contact2` 46, `.fade` 51 |
| `kasane.ledgerSweep`<br>Ledger Sweep | `kasane.ledgerSweep`, arts | 57 | 21–26 Low 6 | the weight | 2.39, 0.26 | – | `.windup` 1, `.release` 18, `.contact` 21, `.fade` 27, `.wrap` 40 |
| `kasane.finalNotice`<br>Final Notice | `kasane.finalNotice`, attacks | 57 | 19–25 Mid 6 | boot | 1.48, 1.07 | +0.20 on 10–18, −0.20 on 34–46 | `.windup` 1, `.contact` 19, `.release` 19, `.fade` 26 |
| `kasane.contraEntry`<br>Contra Entry | `kasane.contraEntry`, arts | 66 | – | no blow | – | – | `.windup` 1, `.open` 10, `.shut` 39 |
| `kasane.contraEntry.answer`<br>Contra Entry | `kasane.countersign`, attacks | 73 | 19–23 High 3<br>36–41 Mid 5 | left forearm, then the ring | 0.61, 1.42<br>1.12, 1.29 | +0.28 on 10–18, +0.14 on 28–35, −0.30 on 48–64 | `kasane.contraEntry.answer` 0, `.windup` 1, `.release` 16, `.contact` 19, `.contact2` 36, `.fade` 42 |
| `kasane.countersign`<br>Countersign | `kasane.countersign`, attacks | 73 | 19–23 High 3<br>36–41 Mid 5 | left forearm, then the ring | 0.61, 1.42<br>1.12, 1.29 | +0.28 on 10–18, +0.14 on 28–35, −0.30 on 48–64 | `.windup` 1, `.release` 16, `.contact` 19, `.contact2` 36, `.fade` 42 |
| `kasane.dottedLine`<br>Dotted Line | `kasane.dottedLine`, attacks | 81 | 19–23 Low 3<br>44–49 Overhead 6 | heel, then left elbow | 0.91, 0.05<br>0.64, 1.34 | +0.24 on 10–18, +0.18 on 32–43, −0.30 on 57–73 | `.windup` 1, `.release` 16, `.contact` 19, `.contact2` 44, `.fade` 50 |

### The drawings

| Move | Takes | Windup | Strike | Recovery | How he sees it coming | What he can do |
| --- | --- | --- | --- | --- | --- | --- |
| Tally<br>`kasane.tally` | Pro Melee Axe Pack/standing melee attack horizontal f9-45 | Sinks on the back foot, the left arm out ahead with the coil on it, the sickle drawn back past his hip, point behind him. | A step, and the hook comes round level at the belt with the hips in front of it. | The arm wraps round to the far side; he unwinds into the stance. | The sickle goes out of sight behind him. | Guard high or low, parry, or step back past 2.1 m. It comes too high to jump. |
| Upstroke<br>`kasane.upstroke` | Pro Melee Axe Pack/standing melee attack backhand f14-40; Pro Magic Pack/Standing 1H Magic Attack 03 f11-42 | Down over the back leg, the hook behind his knee with its edge up. A glint on frame 3. | He stands up through it: from the belt ahead of him to over his crest. | Stretched to his full height with the sickle in the sky, then slowly down. | The deep crouch and the glint. | Guard, parry, step out of 2.0 m. Don't jump at him from close by. Missed, he is open for half a second. |
| Ledger Chain<br>`kasaneChain` | Pro Magic Pack/Standing 1H Magic Attack 01 f13-45 (left arm); Pro Magic Pack/Standing 2H Magic Attack 03 f14-40 for the back | The left fist goes over his crest and the weight wheels round it once and a half, away from Kage over the top. | The whole back throws it: the arm out low, the chain taut at hip height, the weight 2.7 m away. | It drops, drags home and winds itself round his left forearm (cue on frame 50). He is bent over it, both hands picking it loose, until frame 68. | The slowest windup of the phase, over his head. | A full jump clears it, a tapped one does not. Parry it (he reels for 44 frames), or walk in under the wheel: nobody nearer than 1.0 m is hit. A guard holds, but takes a lot of posture. |
| Weight Flick<br>`kasane.weightFlick` | Pro Magic Pack/Standing 1H Magic Attack 02 f8-24 (left arm) | Half a turn of the weight by his ear, the elbow high. No wheel over the head. | The wrist snaps: the chain stands level at the height of a head. | The weight falls short of his hand and he gathers it in, stooped. | The left elbow comes up beside his head and the sickle stays down. | Duck, with the guard up or without: it passes 8 cm over him. Or guard, parry, or go in under it. |
| Sickle Reap<br>`kasane.criticalReap` | Pro Magic Pack/Standing 2H Magic Attack 05 f37-56 for the haul; Pro Melee Axe Pack/standing melee attack backhand f24-40 | The chain has bitten: he sets both feet, leans back and hauls hand over hand, the sickle low behind him. | Out of the haul, the hook up through the man who arrives, from the belt past the chin. | Held high for a moment, then down. | Only after a Ledger Chain that landed. | Nothing: it is what the catch costs. It was avoided at the cast. |
| Sickle Reap<br>`kasane.flickReap` | the same clip | The same. | The same, lighter. | Shorter by 6 frames. | Only after a Weight Flick that landed. | The same. |
| Overhead Hook<br>`kasane.overheadHook` | Pro Melee Axe Pack/standing melee attack downward f10-40; Great Sword Pack/great sword slash f12-27 | Drawn up to his full height, the sickle over his crest with the hook forward, the left hand out for balance. Glint on 6. He holds it. | A step, and it comes down in front of the leading foot. | The point stays in the deck until frame 38. He pulls it out. | Nothing else of the phase puts the sickle over his head. | Guard standing, parry, or step back past 1.9 m. A low guard is broken by it. |
| Ledger Fang<br>`ledgerFang` | Pro Melee Axe Pack/standing melee attack horizontal f9-33 for the first; Great Sword Pack/great sword slash (3) f14-40 for the second | The sickle up by his ear: it glints there on 20, and again before the cut. After the first cut it drops behind his knee and flashes (cue on 37). | One: level at the belt. Two: a long low step and the hook at the ankles. | Bent low over the front leg until 57. | Two glints, two cuts. Where the sickle waits is where the next one comes. | Guard high, then low. Or a full jump over the second. There are 12 frames between them, and a caught first cut doesn't hold him for the second. |
| Ledger Sweep<br>`kasane.ledgerSweep` | Pro Melee Axe Pack/standing melee attack 360 low f10-34 for the body; Pro Magic Pack/Standing Idle To Crouch f1-31 | Down on the back leg, the left hand behind his hip, the weight dragging on the deck behind him. | It scoops out along the deck, 2.4 m. | Dragged home; the chain takes two turns round his forearm as he gets up (cue on 40). | He is the only one who gets small, and the weight scrapes behind him. | Jump, or guard low. A standing guard doesn't stop it. |
| Final Notice<br>`kasane.finalNotice` | Pro Melee Axe Pack/standing melee attack kick ver. 1 f14-38 | The knee comes up to the belt and stays there. Glint on 3. Blows hurt him and don't stop him. | The heel straight out, the hips behind it. | The foot comes down where it was; he stands behind the coil again. | The knee is up for 11 frames. | Guard, parry, step back past 1.9 m. It hurts little and throws him 2 m. |
| Contra Entry<br>`kasane.contraEntry` | Pro Melee Axe Pack/standing block idle f1-20; Great Sword Pack/great sword crouching (4) f1-12 | Both fists come up and apart and the chain between them snaps straight from high left to low right. | No blow. From frame 10 to 38 a blow from the front is caught on it. | It goes slack on 39; he stoops to gather it. | The taut line in front of his face, and he stands still. | Stop hitting him. Wait it out and he is open for 28 frames. |
| Contra Entry<br>`kasane.contraEntry.answer` | the same clip | The same. | The same. | The same. | Only when he struck the taut chain. | He reels, so both land. The price of hitting into it. |
| Countersign<br>`kasane.countersign` | `closeup.py`, as `kuroe.shortStrokes`; Great Sword Pack/great sword attack f6-24 for the second | Coiled close, the left fist back at his ribs. | One: the forearm with the coil on it, folded, into the jaw. Two: the sickle turned over, its ring rammed into the ribs. | A step back into the stance. | The left elbow lifts; then the sickle goes back point first. | Either guard, parry each, or step out after the first. |
| Dotted Line<br>`kasane.dottedLine` | `closeup.py`, as `shiden.hobnail` | The knee up beside him, the heel ready. For the second he draws himself up with the elbow over his crest: glint on 26. | One: the heel on Kage's foot. Two: the elbow straight down. | Bowed over it, then back up. | Foot, then head: the glint says the second one. | Low guard or a hop for the heel, then a standing guard. 21 frames between them. |

### The chain

The left hand at the release, and every `.Chain` key of the move. Length in skeleton metres from the left fist to the weight; angle in degrees up from forward with the turns counted (`angleDeg + spinDeg`), so it never jumps; bow in skeleton metres.

| Move | Left hand when it leaves (m ahead, m up) | Keys: frame: length @ angle, bow, ease | The weight at those frames (m ahead, m up) |
| --- | --- | --- | --- |
| `kasaneChain` | 30: 0.62, 0.94 | 6: 0.46 @ -90°, 0.10, OutQuad<br>27: 0.50 @ -630°, 0.12, Linear<br>30: 1.52 @ -724°, 0.00, OutExpo<br>35: 1.52 @ -725°, 0.00, OutQuad<br>46: 0.95 @ -758°, -0.12, InQuad<br>56: 0.36 @ -780°, 0.00, OutQuad<br>79: 0.20 @ -810°, 0.00, OutQuad | 6: -0.09, 1.63<br>27: 0.01, 2.97<br>30: 2.73, 0.71<br>35: 2.72, 0.67<br>46: 1.56, 0.31<br>56: 0.59, 0.95<br>79: 0.22, 1.36 |
| `kasane.weightFlick` | 19: 0.79, 1.49 | 5: 0.30 @ -90°, 0.06, OutQuad<br>16: 0.34 @ -260°, 0.08, InQuad<br>19: 1.14 @ -360°, 0.00, OutExpo<br>24: 1.14 @ -360°, 0.00, OutQuad<br>32: 0.70 @ -394°, -0.08, InQuad<br>40: 0.30 @ -420°, 0.00, OutQuad<br>51: 0.20 @ -450°, 0.00, OutQuad | 5: -0.22, 1.37<br>16: -0.36, 2.25<br>19: 2.38, 1.57<br>24: 2.38, 1.57<br>32: 1.35, 0.92<br>40: 0.55, 1.03<br>51: 0.22, 1.36 |
| `kasane.ledgerSweep` | 21: 0.71, 0.73 | 6: 0.42 @ -100°, 0.10, OutQuad<br>18: 0.46 @ -150°, 0.12, OutQuad<br>21: 1.22 @ -14°, -0.05, OutExpo<br>26: 1.22 @ -14°, 0.00, OutQuad<br>38: 0.70 @ -32°, -0.06, InQuad<br>48: 0.32 @ -62°, 0.00, OutQuad<br>57: 0.20 @ -90°, 0.00, OutQuad | 6: -0.28, 0.42<br>18: -0.79, 0.61<br>21: 2.39, 0.26<br>26: 2.39, 0.26<br>38: 1.22, 0.78<br>48: 0.49, 1.08<br>57: 0.22, 1.36 |

## Phase 2: Balanced Accounts

### The numbers

| Move | Clip, file | Frames | Blows: frames, level, damage | Strikes with | Lands (m ahead, m up) | Travel (m, frames) | Cues and their frames |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `kasane.debit`<br>Debit | `kasane.debit`, attacks | 53 | 20–25 Mid 7 | sickle point | 1.67, 1.35 → 1.36, 0.27 | +0.56 on 8–19, −0.10 on 35–47 | `.windup` 1, `.release` 17, `.contact` 20, `.fade` 26 |
| `kasane.strungUp`<br>Strung Up | `kasane.strungUp`, attacks | 62 | 20–27 High 6 | the weight | 2.35, 1.57 → 1.14, 3.65 | – | `.windup` 1, `.release` 17, `.contact` 20, `.fade` 28 |
| `kasane.auditSlam`<br>Audit Slam | `kasane.auditSlam`, arts | 79 | 34–39 Overhead 8 | the weight | 1.92, 0.20 | – | `.windup` 1, `.release` 30, `.contact` 34, `.fade` 40 |
| `ledgerStep`<br>Ledger Step | `ledgerStep`, arts | 97 | 62–67 Mid 6 | sickle point | 1.70, 1.28 → 1.48, 1.51 | over Kage on 26–42, 1.2 m past him, 1.55 m high; +0.16 on 55–61 | `.windup` 1, `.release` 25, `.leave` 26, `.return` 42, `.contact` 62, `.fade` 68 |
| `kasane.garnish`<br>Garnishment | `kasane.garnish`, arts | 86 | 22–27 Low 4<br>48–53 Mid 8 | the weight, then the sickle point | 2.49, 0.27<br>1.66, 0.99 → 0.94, 2.83 | +0.16 on 44–47, −0.16 on 64–78 | `.windup` 1, `.release` 18, `.contact` 22, `.haul` 30, `.contact2` 48, `.fade` 54 |
| `kasane.doubleEntry`<br>Double Entry | `kasane.doubleEntry`, arts | 112 | 21–26 High 4<br>42–47 Low 5<br>70–76 Overhead 9 | the weight, then the sickle point twice | 2.28, 1.57<br>1.65, 0.41 → 1.47, 0.44<br>1.53, 1.06 → 1.32, 0.15 | +0.10 on 17–21, +0.42 on 33–41, +0.62 on 54–68, −0.16 on 90–104 | `.windup` 1, `.high` 3, `.release` 17, `.contact` 21, `.low` 31, `.contact2` 42, `.total` 49, `.contact3` 70, `.fade` 77 |
| `kasane.lateFee`<br>Late Fee | `kasane.lateFee`, arts | 81 | 41–46 Mid 7 | the weight | 2.51, 0.72 | −1.3 on 4–18, in the air | `.windup` 1, `.leave` 3, `.land` 22, `.release` 37, `.contact` 41, `.fade` 47 |
| `kasane.collateral`<br>Collateral | `kasane.collateral`, attacks | 68 | 20–24 Mid 4<br>39–45 High 7 | knee, then crest | 0.79, 1.09<br>1.13, 1.23 | +0.36 on 10–19, +0.16 on 32–39, −0.28 on 50–64 | `.windup` 1, `.release` 17, `.contact` 20, `.contact2` 39, `.fade` 46 |
| `kasane.deadWeight`<br>Dead Weight | `kasane.deadWeight`, attacks | 75 | 20–24 Mid 4<br>46–52 Overhead 7 | left fist, then both fists | 0.87, 1.10<br>0.87, 1.41 → 0.87, 0.96 | +0.34 on 10–19, +0.18 on 34–45, −0.28 on 57–71 | `.windup` 1, `.release` 17, `.contact` 20, `.lift` 26, `.contact2` 46, `.fade` 53 |
| `kasane.foreclosure`<br>Foreclosure | `kasane.foreclosure`, attacks | 59 | 20–26 Mid 6 | both fists with the chain between them | 1.10, 1.45 | +0.26 on 12–20, −0.24 on 34–48 | `.windup` 1, `.release` 19, `.contact` 20, `.fade` 27 |
| `kasane.closedAccount`<br>The Account Is Closed | `kasane.closedAccount`, arts | 228 | 46–51 High 5<br>74–79 Low 5<br>102–107 Mid 5 | the weight three times, then the seal | 2.87, 1.57<br>2.78, 0.28<br>2.78, 0.70 | +0.50 on 55–67, +0.50 on 82–94, −0.10 on 208–222 | `.windup` 1, `.wheel` 12, `.high` 30, `.release` 42, `.contact` 46, `.low` 58, `.contact2` 74, `.mid` 86, `.mark` 90, `.contact3` 102, `.fade` 108, `.wrap` 160 |
| `kasane.execution`<br>Paid in Full | `kasane.execution`, arts | 128 | 24–28 Mid 4<br>42–46 High 4<br>78–84 Overhead 10 | knee, left forearm, sickle point | 0.78, 1.12<br>0.64, 1.43<br>1.53, 1.06 → 1.32, 0.13 | +0.26 on 16–23, +0.12 on 36–43, +0.24 on 62–76, −0.24 on 104–120 | `.catch` 0, `.windup` 1, `.haul` 8, `.release` 20, `.contact` 24, `.contact2` 42, `.raise` 52, `.contact3` 78, `.seal` 82, `.fade` 85 |

### The drawings

| Move | Takes | Windup | Strike | Recovery | How he sees it coming | What he can do |
| --- | --- | --- | --- | --- | --- | --- |
| Debit<br>`kasane.debit` | Great Sword Pack/great sword slash f12-27; Pro Melee Axe Pack/standing melee attack downward f10-36 | The sickle goes further back over the shoulder, the weight still turning under the left hand. | A long step, and it falls from the shoulder across the chest to the knee. | Bent over the front leg; the weight swings on by itself. | The sickle leaves his shoulder backwards. | Guard, parry, or step back past 2.1 m. |
| Strung Up<br>`kasane.strungUp` | Pro Magic Pack/Standing 1H Magic Attack 03 f11-42 (left arm) | He sinks, the weight drops behind him to the deck. Glint on 3. | It comes out level at the height of a head and runs on up into the sky over seven frames. | The arm stays up while the chain comes down again. Long. | The crouch with the sickle still over his shoulder: nobody else of his crouches so. | Duck it: 8 cm over a crouch. Don't jump. Missed, he is open for 28 real frames. |
| Audit Slam<br>`kasane.auditSlam` | Great Sword Pack/great sword casting f15-110; Pro Magic Pack/Standing 2H Magic Area Attack 01 f26-50 | The weight wheels up over his crest, a turn and a half, while the deck in front of him is marked. Light blows don't stop him. | The whole man folds behind it: the weight on the deck 1.9 m away. The stone breaks four frames later. | On his front knee with the chain straight until 46, then he hauls it out. | The marked floor, from the first frame, and the wheel over his head. | Step off the mark, or guard standing and keep it up. A low guard is broken. |
| Ledger Step<br>`ledgerStep` | Agile/Flying Knee Punch Combo f10-36 for the leap; Pro Melee Axe Pack/standing jump f7-42; Pro Melee Axe Pack/standing melee attack horizontal f9-45 for the cut | He sinks into smoke until 26, leaps, turns over Kage's head with the mantle under him and lands behind him on 42. Then he draws the sickle back. | The level cut at the belt, facing the other way. | As Tally's. | He goes down into the smoke and the shadow passes overhead. | Turn round: there are 20 frames after he lands. Guard, parry, or be gone. |
| Garnishment<br>`kasane.garnish` | Pro Melee Axe Pack/standing melee attack 360 low f10-34; Pro Magic Pack/Standing 2H Magic Attack 05 f18-56 for the haul; Pro Melee Axe Pack/standing melee attack backhand f24-40 for the hook | The weight falls out of its turn and lies on the deck behind him. Later he hauls with both hands (cue on 30), the sickle low behind. | One: scooped out along the deck to an ankle, 2.5 m. Two: the hook up through whoever is at his feet. | The sickle over his crest, then a slow way down. | Low and long, and then a haul that lasts 18 frames. | Jump or guard low, and stay out of 2.1 m: the second blow comes whatever the first did. |
| Double Entry<br>`kasane.doubleEntry` | Pro Magic Pack/Standing 1H Magic Attack 02 f8-24 (left arm); Great Sword Pack/great sword slash (3) f14-34; Pro Melee Axe Pack/standing melee combo attack ver. 2 f62-95 | One: half a turn by his ear, glint on 3. Two: the sickle behind his knee. Three: both fists over his crest, held, glint on 49. | High: the weight level at a head. Low: the hook at the ankles. Then both hands from above. | The point in the deck and he behind it until 86. | Each height is shown before it comes, and named by a cue. | Duck or guard; guard low or a full jump; guard standing. Or step back after the first. |
| Late Fee<br>`kasane.lateFee` | Agile/Standing Dodge Backward f3-33 for the landing; Great Sword Pack/great sword jump (2) f1-18 for the hop; Pro Magic Pack/Standing 1H Magic Attack 01 f13-45 (left arm) | One long hop back over the blow, knees up (frames 4 to 22). Lands low, and the weight wheels up behind him. | It comes to where he stood: hip height, 2.5 m. | The chain drags home. | He only does it after two quick blows of Kage's, and the wheel comes after the landing. | Don't run after him in a straight line: a full jump, a guard or a parry. There are 19 frames between his landing and the blow. |
| Collateral<br>`kasane.collateral` | `closeup.py`, as `garan.grindstone`; Agile/Flying Knee Punch Combo f20-31 for the knee | The left hand takes hold; glint on 3. For the second his head goes back. | One: the knee under the ribs. Two: the horns and the sunburst, the whole back behind them. | He straightens and steps back. | The hand on the shoulder; then the horns go back. | Guard or parry each. After the knee there is time to step out. |
| Dead Weight<br>`kasane.deadWeight` | Unarmed/Uppercut f5-17; Pro Melee Axe Pack/standing melee combo attack ver. 1 f25-62 | The weight closed in the left fist, low behind him. Glint on 3. Then both hands go up over his crest and stay: glint on 26. | One: into the ribs. Two: dropped on the head with both hands. | Folded over it, then up. | Low fist, then two high ones. | Any guard, then a standing one. 22 frames between them. |
| Foreclosure<br>`kasane.foreclosure` | Great Sword Pack/great sword attack f6-24; Pro Magic Pack/Standing 2H Magic Attack 02 f14-50 | Both fists drawn to the chest, a hand of taut chain between them. Glint on 3. Blows don't stop him. | Thrown out from the back leg at the height of the breastbone. | He stands behind it, arms out, then settles. | He folds up over his own fists. | Guard, parry, step back past 1.6 m. It throws him 2 m. |
| The Account Is Closed<br>`kasane.closedAccount` | Pro Magic Pack/Standing 2H Magic Area Attack 01 f8-26 for the wheel; Pro Melee Axe Pack/standing melee attack 360 high f9-33; Pro Melee Axe Pack/standing melee attack 360 low f10-34; Pro Magic Pack/Standing 1H Magic Attack 01 f13-45 (left arm); Pro Melee Axe Pack/standing melee attack kick ver. 1 f14-19 for the raised heel | The wheel opens over his head until it is as wide as he is tall (cue on 12, glint on 6). Before each cast the weight waits where it will come from: up by the ear, behind him on the deck, over his head again. | High at 46, low at 74, hip high at 102, a stride forward before the second and the third. The seal opens under Kage on 90; the heel comes down on 144. | He has tied himself up. Bent over the chain, turning, pulling it off arm and helmet, until 208. | Three casts, three tells with a cue each, 28 frames apart. The seal is the only thing of his that is red. | Duck, jump, and a full jump for the third. Then leave the seal. A guard holds against the casts too (high, low, any). He is open for 78 frames. |
| Paid in Full<br>`kasane.execution` | Pro Magic Pack/Standing 2H Magic Attack 05 f37-56 for the haul; `closeup.py` for knee and elbow; Pro Melee Axe Pack/standing melee combo attack ver. 2 f62-95 | Hauls him in with both hands. Between the elbow and the end he stands up to his full height with everything over his head, and waits: cue on 52, glint on 54. | The knee as he arrives, the elbow across the jaw, and the sickle from above. | Driven into the deck, one hand on the haft, until 100. He gets up without hurry. | Only after a cast of the ultimate landed. | The first two follow. Before the third he has his guard back for 14 real frames: guard standing, parry, or roll. |

### The chain

The left hand at the release, and every `.Chain` key of the move. Length in skeleton metres from the left fist to the weight; angle in degrees up from forward with the turns counted (`angleDeg + spinDeg`), so it never jumps; bow in skeleton metres.

| Move | Left hand when it leaves (m ahead, m up) | Keys: frame: length @ angle, bow, ease | The weight at those frames (m ahead, m up) |
| --- | --- | --- | --- |
| `kasane.strungUp` | 20: 0.76, 1.49 | 5: 0.42 @ -90°, 0.10, OutQuad<br>17: 0.46 @ -150°, 0.12, OutQuad<br>20: 1.14 @ 0°, 0.00, OutExpo<br>22: 1.16 @ 8°, 0.00, OutQuad<br>27: 1.20 @ 62°, 0.00, Linear<br>40: 0.80 @ 20°, -0.12, OutQuad<br>54: 0.38 @ -70°, 0.00, OutQuad | 5: -0.11, 0.66<br>17: -0.80, 0.84<br>20: 2.35, 1.57<br>22: 2.36, 1.79<br>27: 1.14, 3.65<br>40: 1.39, 2.58<br>54: 0.58, 0.98 |
| `kasane.auditSlam` | 34: 0.63, 0.95 | 6: 0.44 @ -90°, 0.12, OutQuad<br>30: 0.56 @ -630°, 0.16, Linear<br>34: 1.04 @ -752°, 0.00, OutExpo<br>46: 1.04 @ -753°, 0.00, OutQuad<br>60: 0.70 @ -770°, -0.08, InQuad<br>79: 0.40 @ -810°, 0.00, OutQuad | 6: -0.00, 1.70<br>30: -0.01, 3.07<br>34: 1.92, 0.20<br>46: 1.91, 0.18<br>60: 1.23, 0.33<br>79: 0.32, 0.77 |
| `kasane.garnish` | 22: 0.69, 0.73 | 5: 0.44 @ -90°, 0.10, OutQuad<br>18: 0.50 @ -156°, 0.14, OutQuad<br>22: 1.30 @ -13°, -0.05, OutExpo<br>27: 1.30 @ -13°, 0.00, OutQuad<br>38: 0.56 @ -34°, 0.00, InOutQuad<br>45: 0.00 @ -60°, 0.00, OutQuad | 5: -0.08, 0.52<br>18: -0.89, 0.71<br>22: 2.49, 0.27<br>27: 2.49, 0.27<br>38: 0.43, 0.99<br>45: -0.27, 1.35 |
| `kasane.doubleEntry` | 21: 0.79, 1.49 | 5: 0.40 @ -90°, 0.10, OutQuad<br>17: 0.44 @ -270°, 0.12, InQuad<br>21: 1.06 @ -360°, 0.00, OutExpo<br>27: 1.06 @ -360°, 0.00, OutQuad<br>37: 0.34 @ -416°, 0.00, InOutQuad<br>112: 0.38 @ -450°, 0.00, OutQuad | 5: -0.25, 1.12<br>17: -0.35, 2.22<br>21: 2.28, 1.57<br>27: 2.28, 1.57<br>37: 0.75, 0.95<br>112: 0.32, 0.80 |
| `kasane.lateFee` | 41: 0.62, 0.94 | 18: 0.30 @ -90°, 0.08, OutQuad<br>37: 0.48 @ -630°, 0.12, InQuad<br>41: 1.36 @ -724°, 0.00, OutExpo<br>46: 1.36 @ -725°, 0.00, OutQuad<br>60: 0.80 @ -760°, -0.10, InQuad<br>81: 0.38 @ -810°, 0.00, OutQuad | 18: 0.27, 1.00<br>37: -0.15, 2.92<br>41: 2.51, 0.72<br>46: 2.51, 0.69<br>60: 1.44, 0.26<br>81: 0.32, 0.80 |
| `kasane.closedAccount` | 46: 0.79, 1.49<br>74: 0.71, 0.73<br>102: 0.62, 0.94 | 8: 0.46 @ -90°, 0.10, OutQuad<br>42: 0.86 @ -990°, 0.16, Linear<br>46: 1.50 @ -1080°, 0.00, OutExpo<br>52: 1.50 @ -1080°, 0.00, OutQuad<br>62: 0.60 @ -1190°, 0.10, InOutQuad<br>70: 0.52 @ -1236°, 0.12, OutQuad<br>74: 1.50 @ -1091°, -0.05, OutExpo<br>79: 1.50 @ -1091°, 0.00, OutQuad<br>88: 0.50 @ -1170°, 0.10, InOutQuad<br>98: 0.56 @ -1350°, 0.12, Linear<br>102: 1.56 @ -1444°, 0.00, OutExpo<br>107: 1.56 @ -1444°, 0.00, OutQuad<br>124: 0.80 @ -1484°, -0.10, InQuad<br>154: 0.36 @ -1520°, 0.00, OutQuad<br>228: 0.38 @ -1530°, 0.00, OutQuad | 8: 0.01, 1.45<br>42: -0.03, 3.49<br>46: 2.87, 1.57<br>52: 2.87, 1.57<br>62: -0.44, 0.27<br>70: -0.91, 0.70<br>74: 2.78, 0.28<br>79: 2.78, 0.28<br>88: -0.03, 1.26<br>98: -0.10, 3.06<br>102: 2.78, 0.70<br>107: 2.78, 0.70<br>124: 1.14, 0.78<br>154: 0.59, 0.64<br>228: 0.32, 0.80 |

## Beats that no blow marks

The clip's `strikes` are the hit windows only. These have to be drawn on their frame as well:

| Move | Frame | What is seen |
| --- | --- | --- |
| `kasaneChain` | 50 to 68 | The chain round his forearm (`coil` 0 to 1 by 56), both hands busy. This is the opening, make it look like one |
| `kasane.contraEntry` | 10 to 38 | `taut=1`. With 12 exposures of 5.5 frames: 1 is the snap, 2 to 6 the held line, 7 slack |
| `kasane.auditSlam` | 38 | The stone breaks (effect only, `kasane.auditSlam.shock`), 1.8 m wide round a point 1.95 m ahead. Its mark (`kasane.auditSlam.mark`) lies there from frame 1 |
| `ledgerStep` | 26, 42, 62 | Leaves the deck, lands, cuts. In the air `ground='body'`; the game carries him over and up, the drawing stays on its spot and turns with him at the landing |
| `kasane.lateFee` | 4, 22, 41 | Leaves the deck, lands, the weight lets go. In the air `ground='body'`, the game carries him back |
| `kasane.garnish` | 28 to 45 | The haul, hand over hand. The chain is home by 45, before the hook moves |
| `kasane.closedAccount` | 90, 126, 144 | The seal opens under Kage (`.mark` on the move; the ground itself is marked by the hazard's own `kasane.closedAccount.seal`, 1.7 m wide), the heel goes up, the heel comes down and the seal strikes (`.stamp`). The recovery runs from 108 to 228: with 20 exposures of 6 frames after the third cast, the heel is up on the third to the fifth and lands on the sixth |
| `kasane.closedAccount` | 160 to 208 | Tied up in his own chain |
| `kasane.criticalReap`, `kasane.execution` | 0 to 20 | Kage is pulled in from wherever he was caught to 0.9 m. Draw the chain between his own two fists only (`taut`); the length from his left fist to Kage is the effect's, because it is a different one each time |

## Strings

| Phase | String | Heights |
| --- | --- | --- |
| 1 | Tally, then (guarded or landed) Upstroke out of its cancel on 32 | belt, sky |
| 1 | Tally, then Ledger Sweep | belt, deck |
| 1 | Ledger Fang, his signature | belt, ankle |
| 1 | Countersign: forearm, ring. Dotted Line: heel, elbow | jaw, ribs; foot, head |
| 1 | A step out, a step in, then the Flick | the same cast on another beat |
| 2 | Debit, then Strung Up out of its cancel on 33 | chest, head and up |
| 2 | Debit, then Garnishment | chest, ankle, up |
| 2 | Double Entry, his signature | head, ankle, overhead |
| 2 | Collateral: knee, crest. Dead Weight: ribs, overhead | |
| 2 | Late Fee, then Garnishment or Ledger Step | hip, ankle or behind him |
| 2 | The Account Is Closed; Paid in Full when a cast of it lands | head, deck, hip, floor; knee, elbow, overhead |

After an ability that touched Kage he may go on with another of the same phase, 4 frames later in phase 1 and 2 in phase 2. After one that touched nothing he waits 16. Nothing follows the ultimate.

## What each phase has for each case

| Case | The Ledger | Balanced Accounts |
| --- | --- | --- |
| Kage stands against him | Countersign, Dotted Line | Collateral, Dead Weight |
| Kage crowds or repeats himself | Final Notice (shove) | Foreclosure (shove) |
| Kage presses | Contra Entry | Late Fee |
| Kage jumps | Upstroke | Strung Up |
| Kage guards standing | Ledger Sweep, Overhead Hook for the posture | Garnishment, Double Entry |
| Kage guards low | Overhead Hook | Audit Slam |
| Kage misses | Tally, Weight Flick | Debit, Garnishment |
| Kage is in the corner, or he is | Ledger Chain | Audit Slam; Ledger Step out |

The ultimate opens at 36 % of his health, from 1.3 to 3.2 m, and again after 24 seconds at the earliest.

## The phase change: `kasane.balance`, "Balanced Accounts"

108 frames, no blow, clip `kasane.balance` (`kasane_arts.py`) with `stance='balanced'`: it begins in `Idle` and ends in `Idle@balanced`. Nothing hurts him before frame 78. 18 exposures of 6 frames fit the shots. Takes: `Pro Melee Axe Pack/standing taunt battlecry` f5-34 for the back, `Pro Magic Pack/Standing 2H Magic Area Attack 02` f45-62 for the arms going out.

| Frames | Shot | Cue |
| --- | --- | --- |
| 0–12 | He looks down at the coil on his arm. The sickle sinks until it points at the deck. | `.drop` 12 |
| 12–26 | He shakes the arm out. Turn after turn falls off it and the weight hits the deck beside his foot. | |
| 26–40 | The fist goes up and the weight with it: one wide, slow turn over his crest, away from Kage over the top. The mantle lifts. | `.wheel` 30 |
| 40–56 | It comes to rest ahead of him as his arms go out level: the weight hanging from the left fist, the sickle lying across the right one. He is the beam of a scale. | `.scale` 56 |
| 56–78 | The two sides dip and rise once, less, and stand level. The head comes up, eyes wide. This is the picture to remember: hold it. | `.level` 72 |
| 78–92 | The sickle swings over the shoulder. The weight drops and begins to turn. | |
| 92–108 | `Idle@balanced`. | `.ready` 92 |

His wind and the first effect of the phase (`SubBossAura.EnterKasane`) come with the phase itself, before frame 0.

## The rules, against these frames

Real frames account for his speed at 60 frames per second.

| Rule | Shortest in phase 1 | Shortest in phase 2 |
| --- | --- | --- |
| First blow after 15 | 19 (15.8 real): Tally, Upstroke, Flick, Notice, Countersign, Dotted Line | 20 (15.9 real): Debit, Strung Up, Collateral, Dead Weight, Foreclosure |
| An overhead as first blow after 18, with a glint | 24 (19.9 real), glint on 6: Overhead Hook | 34 (27 real), glint on 6: Audit Slam |
| An overhead later in a string | 21 after the last blow ended (17.8 real), glint 18 before: Dotted Line | 22 (17.9 real), glint 20 before: Dead Weight |
| A blow no guard stops after 18, with a mark | none | 54 (44 real): the seal |
| Next blow 12 after the last | 16 from start to start (13.6 real): Ledger Fang | 18 (14.6 real): knee to elbow in Paid in Full, after a catch; 19 (15.4 real) in Collateral |
| 18 left at the end | 25 (21 real): Tally | 28 (22.8 real): Debit |
| 24 left after a heavy blow | 29 (24.6 real): Ledger Fang | 32 (26 real): Collateral, Dead Weight |
| More after the ultimate | | 78 after the seal (63 real) |

A guarded Ledger Chain holds Kage for about 24 real frames and leaves him 17 to use. A guarded third cast of the ultimate holds him for 9 and leaves him 21 before the seal strikes.


## What ducking and jumping clear

Heights in metres, from the poses, with the blow's own radius in them, over every live frame. A cast that is ducked **flies dead level with the middle of the chain and the weight at 1.57 m** from the hand to its end, for as long as it can hit. Strung Up starts there and then rises. Draw it there: a sagging chain promises a hit on a crouch that the game doesn't give.

| Ducked | Lower edge | Over a crouch | Over a low guard | Into a standing head: katana | walking | cleaver |
| --- | --- | --- | --- | --- | --- | --- |
| Weight Flick | 1.49 | 0.098 | 0.083 | 0.148 | 0.103 | 0.064 |
| Strung Up | 1.49 | 0.098 | 0.083 | 0.148 | 0.103 | 0.064 |
| Double Entry, first | 1.49 | 0.098 | 0.083 | 0.148 | 0.103 | 0.064 |
| The Account Is Closed, first | 1.49 | 0.098 | 0.083 | 0.148 | 0.103 | 0.064 |

The top of a crouch and the top of a standing head are only 0.15 to 0.23 m apart, so what these casts gain over the one they lose on the other. This height was chosen: about 8 cm of room for a man who ducks, about 6 cm of contact with one who stands in the lowest stance he has.

| Jumped | Upper edge | Room at the top of a full jump (1.18 m) | Of a tapped one (0.61 m) |
| --- | --- | --- | --- |
| Ledger Chain, the blow | 0.94 | 0.56 | -0.02 |
| Ledger Sweep, the blow | 0.67 | 0.82 | 0.24 |
| Ledger Fang, second | 0.87 | 0.62 | 0.05 |
| Dotted Line, first | 0.58 | 0.91 | 0.34 |
| Garnishment, first | 0.64 | 0.86 | 0.28 |
| Double Entry, second | 0.87 | 0.62 | 0.05 |
| Late Fee, the blow | 0.94 | 0.56 | -0.02 |
| The Account Is Closed, second | 0.68 | 0.82 | 0.24 |
| The Account Is Closed, third | 0.93 | 0.56 | -0.02 |

Where a tapped jump has less than 0.15, "What he can do" asks for a full one.

## Chest to chest: the strings of 2026-12-29

The owner: "they rarely fight at all; add more close-range combat mechanics to the sub-bosses". Three more in each phase for a Kage within 1.1 m, cut from blows of the moves above, poses, hit points and drawings alike, so they land where those do. `KasaneInside.cs`. Countersign, Wound Fist, Dotted Line and Stamped Twice go on into each other and end in Overdue, which puts Kage at the end of the chain. Collateral, Hauled In, Tripped Up and Dead Weight do the same and end in Compound Interest.

After a string of his that his guard has stopped he answers with Wound Fist (Hauled In). When Kage crowds him: Overdue, or Compound Interest. After 55 free frames (36) without a blow he strikes: up close, with the Tally (Debit), or with the chain. He gives ground less often than he did. Holes in the fight are measured by `FoePressureReport`; `ActTwoCloseQuartersTests` holds these rules.

### The Ledger

| Move | Frames | Blows: frames, level, damage | Strikes with | Travel (m, frames) | Cues and their frames | Drawn with (clip, exposures) | How it is beaten |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Wound Fist**<br>`kasane.woundFist` | 98, open 34 | 19–23 High 3<br>39–43 Low 3<br>59–64 Mid 6, heavy | left forearm, near heel, ring | +0.28 on 10–18, +0.24 on 30–38, +0.14 on 51–58, −0.30 on 74–90 | `.windup` 1, `.release` 16, `.contact` 19, `.contact2` 39, `.contact3` 59, `.fade` 65 | `countersign` 0–6, `dottedLine` 1–6, `countersign` 6–16 | Standing, low, standing. |
| **Overdue**<br>`kasane.overdue` | 86, open 38 | 19–23 Low 3<br>42–48 Mid 6, heavy | near heel, near boot | +0.24 on 10–18, +0.20 on 33–41, −0.45 on 56–72 | `.windup` 1, `.release` 16, `.contact` 19, `.contact2` 42, `.fade` 49 | `dottedLine` 0–6, `finalNotice` 0–12 | Low, then standing. 38 frames open behind the boot. |
| **Stamped Twice**<br>`kasane.stampedTwice` | 90, open 37 | 19–24 Mid 3<br>48–53 Overhead 6, heavy | ring, left elbow | +0.14 on 11–18, +0.18 on 36–47, −0.30 on 66–82 | `.windup` 1, `.release` 16, `.contact` 19, `.contact2` 48, `.fade` 54 | `countersign` 0–3, `countersign` 6–14, `dottedLine` 7–15 | Guard standing. The elbow glints at frame 31 and comes 17 frames later. |

### Balanced Accounts

| Move | Frames | Blows: frames, level, damage | Strikes with | Travel (m, frames) | Cues and their frames | Drawn with (clip, exposures) | How it is beaten |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Hauled In**<br>`kasane.hauledIn` | 74, open 23 | 24–28 Mid 5<br>45–51 High 10, heavy | near knee, crest | +0.26 on 16–23, +0.16 on 38–45, −0.28 on 56–69 | `.windup` 1, `kasane.garnish.haul` 8, `.release` 21, `.contact` 24, `.contact2` 45, `.fade` 52 | `execution` 0–7, `collateral` 7–16 | Guard standing, or duck under the horns. |
| **Tripped Up**<br>`kasane.trippedUp` | 84, open 24 | 22–27 Low 4<br>54–60 Overhead 10, heavy | weight along the deck, both fists | +0.29 on 42–53, −0.28 on 65–79 | `.windup` 1, `.release` 19, `.contact` 22, `kasane.deadWeight.lift` 34, `.contact2` 54, `.fade` 61 | `garnish` 0–9, `deadWeight` 6–17 | Low or jumped, then standing. The weight goes up at frame 34. |
| **Compound Interest**<br>`kasane.compoundInterest` | 96, open 23 | 20–24 Mid 4<br>43–49 High 5<br>67–73 Mid 9, heavy | left fist, crest, both fists | +0.34 on 10–19, +0.16 on 36–43, +0.26 on 59–67, −0.40 on 78–91 | `.windup` 1, `.release` 17, `.contact` 20, `.contact2` 43, `.contact3` 67, `.fade` 74 | `deadWeight` 0–7, `collateral` 7–13, `foreclosure` 3–12 | Guard standing. 23 frames open behind the chain. |
