# Act II sub-bosses: VFX in each character's own colour

Akari is Act II's visual ceiling. Her fan blooms, petal bursts and arena-scale effects stay hers for the finale. The four sub-bosses (Tsugumi, Sayo, Utsushi and Kasane) each get a small set of effects built from **one idea from their story**, drawn in **the colours of their own costume**. The effects stay thin, short and few. They use no petals, no fan blooms, no Effekseer gusts or fractures, and no arena rings.

Code: `Assets/Kage/Scripts/VFX/SubBoss/Vfx.ActTwoKit.cs` (shared), `Vfx.Tsugumi.cs`, `Vfx.Sayo.cs`, `Vfx.Utsushi.cs`, `Vfx.Kasane.cs`. The cues are registered in each `*Abilities.cs`. Effects that ride a move follow the fighter's **move clock** (`Fighter.MoveTime`), so they hold through hit-stop, follow a sped-up phase, and stop when the move is cut short.

## Colour: from the costume, told apart by the second colour

Tsugumi, Sayo and Kasane wear the same Crimson Blossom court colours, so all three glow sakura pink where their costumes glow. Each one's effects pair that pink with a second colour from their own costume, and each uses a different shape. Utsushi is a Hollow, and its effects use its own echo lavender.

| Character | Main colour (costume source) | Second colour | Shape language |
|---|---|---|---|
| Tsugumi | Soul-vial pink `#EC2A6F` / `#F57DB0` (the glass vials on her hat) | Porcelain core `#FFE3F0`, rose-gold sparks `#D4A188`, wine-ash smoke `#7A4A5C` | Glass: streaks, small shards, smoke curls |
| Sayo | Kodachi edge pink `#EC2A6F` / `#F292B7` | Silver core `#EFF3EF` (her forelock and plates), indigo mist `#5B5680` | Thin, still lines; mist low at her feet |
| Utsushi | Echo lavender `#C9BDFF` (its accent, the Hollow colour), drawn `#8B78E6` where it is added | Pearl core `#FFF1D8` (its mask sleeve) | Everything happens twice: a faint copy follows each cut |
| Kasane | Rose-gold weight `#C98E6E` (his crown and trim), sickle pink `#F08AB0` | Seal red `#B8123B` (the ledger stamp only), ink smoke `#6E5E78` | Square seal, ledger rules, ink smoke |

Pale colours (the lavender accent, rose-gold, silver) burn to white when they are added at HDR strength, so every additive body uses a mid-value, saturated version of the same hue, and only the cores and sparks' hot centres are pale. Smoke is mid-value so it reads on dark and light stages alike.

The red of an unguardable tell (`#FF2D55`, the three-colour rule) is a gameplay signal, not decoration, so it stays on Sayo's overhead.

## Tsugumi, the Memory Courier: sealed glass

She carries stored memories sealed in glass. Her light is the light of the vials on her hat.

| Element | When | What |
|---|---|---|
| Hand glint | Courier's Fan, from the tell (f9) to each release | A small pink four-point glint with a porcelain core rides the throwing hand. It builds into each release and goes out on the release frame. Its height is the throw's height. |
| Kunai trail | While each kunai flies | A 0.42 m tapered pink streak with a porcelain core behind the grip. The low kunai also draws a faint pink line on the floor under it. |
| Knife arc | Courier Step, Dash Cut, Rising Knife, Return to Sender | One thin pink arc (at most 100°) along the knife as each cut opens, gone 0.12 s after the swing. |
| Smoke curls | Courier Step | A small curl of wine-coloured smoke at her feet on the tell, and a second curl where she stops. This is the "second puff" her tip tells the player to watch for. |
| Knife glint | The tell of each knife move | The same pink glint, once, riding the knife for up to nine frames and out before the cut. |
| Contact | Hit | A pink glint, a thin nick across the blow and 3–5 rose-gold sparks. A heavy hit also drops two tiny pink glass chips: a vial cracking. |
| Guard | Block | A porcelain glint and three rose-gold sparks thrown back. |
| Presence | Return to Sender | Now and then, one pink mote rises off a vial on her hat. Nothing in Delivery. |
| Phase 2 entry | Return to Sender | One pink ring under 1 m, a glint at the throwing hand, and a mote from each vial. |

## Sayo, the Quiet Hand: a still edge in mist

She was rebuilt from her teacher's memory and runs Akari's drills at half speed. Her mask is the kasumi (mist) mask. Her effects are quiet: hairlines, few sparks, and mist that stays low.

| Element | When | What |
|---|---|---|
| Held line | Slow Hand f4 to beat−4 | A thin pink line along the kodachi with a silver core, held through the windup. |
| Slow Hand arc | beat−4 to beat+2 | The blade's edge traces one arc (at most 110°). It fades over 0.12 s and outlasts an overhead that takes over on contact. |
| Half Fang glint | Five frames before the first cut | A silver glint on the low-drawn kodachi, as her tip describes, then one thin arc on each of the two cuts. |
| Cut arcs | Dash Cut, Pocket Cuts, Rising Cut, Low Return, Overhead | One thin pink arc per blow. |
| Counter Stance | While the counter is live (f5–30) | A silver hairline held on the raised kodachi and a faint, flat silver ripple on the floor at her feet, breathing slowly: water left still. Both go out when the window closes. |
| Kaeshi | The counter's answer | Its arc, then a short silver needle crossing the cut. |
| Overhead warning | Overhead f1 to beat−4 | A red glint and a soft red glow on the raised hands (unguardable). |
| Contact | Hit | A thin pink needle along the cut, a small silver glint and 2–4 silver sparks. |
| Guard | Block | A silver glint and a short pink line across the guard. |
| Presence | Second Hand | Now and then, a faint indigo-silver mist curl at her feet, carried by the breeze, or a pink hairline along the kodachi. Nothing in Quiet Hand. |
| Phase 2 entry | Second Hand | A pink-and-silver line along the kodachi, one thin ring and three low mist curls. |

## Utsushi, the Borrowed Face: echoes

A Hollow that copied an operative out of a stored memory. It has her stance, her mask and her blink, and none of her name. Its effects show the copying: each cut leaves a lavender trace, and a fainter copy of that trace follows it a few frames later.

| Element | When | What |
|---|---|---|
| Echo trail | Every blade trail window (both blades) | A thin lavender band along the blade's path with a pearl hairline at the edge, 0.2 s long. A second copy of the stroke follows 0.08 s behind, set back 0.1 m and at a third of the brightness. Stolen Blink's and Stolen Fang's trail windows open 3 frames before each blow, where the blade starts to turn. |
| Blink mark | Stolen Blink, from the mark to the arrival | A flat lavender ellipse on the floor where it will land, with a small glint over it. It brightens until the arrival. The tip calls this the violet mark. |
| Left-behind shape | Stolen Blink's vanish | A lavender ghost of its body where it stood, fading over 0.3 s. |
| Arrival | Stolen Blink's landing | A small pearl glint at its feet. |
| Stolen Fang glint | The raised near blade (f5) | One small lavender glint on the blade. |
| Contact | Hit | A small lavender crescent nick and a pearl glint, then a fainter copy of the nick 0.08 s later, a little behind. |
| Guard | Block | A pearl glint and a short lavender line across the guard. |
| Presence | Borrowed Blade | Now and then, a faint lavender crescent drifts off the mask. Nothing in Borrowed Face. |
| Phase 2 entry | Borrowed Blade | A lavender ghost of its body set back 0.25 m, and one ring under 1 m followed by a fainter copy. |

## Kasane, the Ledger Warden: ledger and seal

He kept the ledger of every memory stored in the City of Echoes. The weight carries his rose-gold, the sickle his pink. Seal red appears only on the stamp.

| Element | When | What |
|---|---|---|
| Weight accent | Cast windup (cue f1) to the chain's return | A rose-gold point with a porcelain-pink core on the weight, a warm glow and a streak along its path, capped at 0.6 m (0.45 m for the flick). This is the brightest thing in his fight. |
| Full cast | Windup | The turn overhead traces a faint rose-gold circle round the hand. The circle closes 3 frames before the release, then the point pulses. |
| Quick flick | Windup | No circle. A small point and a short pulse. |
| Ledger stamp | Reap f0 (a confirmed catch) | One small (0.24 m) seal-red square seal on the caught fighter's chest. It is gone by the reap's frame cut−6. |
| Sickle | Reap f3 to the cut | A thin pink line held on the sickle, then one short arc over the reap. The line excludes the chain extension. |
| Ledger Fang | Its two tells and two cuts | The sickle glints twice before the cuts, as his tip describes (at cut−10 and cut−4), then one thin pink arc on each cut. |
| Overhead Hook | Its cut | One thin pink arc. |
| Ledger Step | Balanced Accounts | A small ink-smoke curl with one rose-gold ember where he leaves, a second where he reappears, then a pink arc on the cut. |
| Contact | Hit | A small rose-gold glint and 4–6 rose-gold iron sparks. |
| Guard | Block | A pale glint and four rose-gold sparks thrown back. |
| Presence | Balanced Accounts | Now and then, one faint rose-gold glint rises off the hanging weight. Nothing in The Ledger. |
| Phase 2 entry | Balanced Accounts | A glint on the weight and one rose-gold ring off his chest. |

The weight's accent ends when the catch starts the reap, so attention moves to the stamp and then the sickle.

## Shared rules

- **Restraint.** Lines are hairlines to 5 cm wide. Arcs are at most 110° and gone 0.16 s after the swing. Contacts are a glint, a nick and 2–6 sparks.
- **Presence.** Nothing in phase 1. In phase 2, an occasional faint mote, curl or hairline.
- **Phase 2 entry.** One ring under 1 m and a glint (Utsushi: a ghost and an echoed ring).
- **Brightness.** Bodies stay near or below 1.0 under bloom (threshold 0.92) so the hue survives. Only the cores go hot.
- **Budget.** At most 8 effects and 24 particles alive at once. No petal system is ever made. Every effect has ended within a second of its move.

## Verification

- `ActTwoSubBossVfxTests` plays each set on its real moves in a headless fight through `ActTwoMotifRun`. It checks the Courier's Fan glint heights and kunai trails, the knife arcs and Courier Step's two smoke curls; Slow Hand's held line, arc and overhead warning; Half Fang's glint and two arcs; the counter's stance lines going out with the window; Utsushi's echo trail (each stroke followed by a fainter copy set behind it), the blink mark on the landing spot and the ghost left at the vanish; Kasane's cast, stamp and sickle hand-over, and Ledger Fang's two glints before its cuts. It checks that each set's main colours sit near the character's own colour, the budget, no petals, and that nothing hangs.
- `ActTwoMotifReviewRender` (explicit) writes close and gameplay-distance sheets (orthographic size 2.6, half 1080p) to `Temp/act2-motifs`, or `KAGE_REVIEW_DIR`. The sheets have no bloom, so anything over 1 shows as flat white.
