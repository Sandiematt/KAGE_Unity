# Act II sub-bosses: VFX in each character's own colour

Each Act II sub-boss builds up to a different silhouette. Glass wings open behind Tsugumi, Sayo cuts an indigo moon in half, Utsushi raises a chorus of masks and Kasane drops chained weights around a giant coin. Akari keeps her petals, fan blooms and arena-scale effects.

## Current attack and phase effects

The sections below record the earlier passes. These changes supersede their limits on stroke width, size and duration for special attacks. The existing move clocks, warnings, collision shapes and damage are unchanged.

| Fighter | Windup and release | Phase change |
|---|---|---|
| Tsugumi | Courier’s Fan sends out three pink glass trails up to 0.92 m long. The low trail still marks the floor. Courier Step sends six bright splinters down the fracture lines. Return to Sender opens a mantle of glass and collapses it into the knife’s wake. Wine-coloured backing keeps the bevels visible against the sunset. | Two ranks of seven glass quills spread out, catch the light and shed their tips. The opening lunge shares this burst. |
| Sayo | An indigo moon hangs behind Slow Hand and Kaeshi, then shears in two along a silver edge. Half Fang alternates rising and falling strokes. Two crescents frame the live counter window. The overhead keeps its red warning. | A larger moon rises and splits across the moving kasumi bands. |
| Utsushi | A violet seam opens at departure and arrival. Suspended masks rise behind Stolen Fang. Each blade stroke repeats 0.08 s later. A heavy hit splits a mask with two curving seams. | Six masks rise in pairs, then their strings pull them away. Their eyes and cheek stripes echo the masks in the arena. |
| Kasane | The full weight cast winds a notched gold coin around the hand. Only a confirmed catch locks four chains onto the red stamp. They withdraw before the reap. The sickle throws off gold teeth and Ledger Step binds the page at each end of the vault. | Four weights fall on alternating chain links and rebound beside an oversized coin and the balance beam. |

The new pieces use the existing batched ribbons. `Vfx.ActTwoStrikes.cs` places each cut at the weapon on its first active frame and lets the stroke fade in world space. `Vfx.TsugumiWings.cs`, `Vfx.SayoMoon.cs`, `Vfx.UtsushiRift.cs` and `Vfx.KasaneChains.cs` contain each fighter’s geometry and timing. `ActTwoStrikeTests` checks cut timing, windup cancellation, confirmed catches, misses and phase cleanup.

Code: `Assets/Kage/Scripts/VFX/SubBoss/Vfx.ActTwoKit.cs` and `Vfx.ActTwoShapes.cs` (shared), `Vfx.Tsugumi.cs`, `Vfx.Sayo.cs`, `Vfx.Utsushi.cs`, `Vfx.Kasane.cs`, and the signature pass in `Vfx.TsugumiGlass.cs`, `Vfx.SayoKasumi.cs`, `Vfx.UtsushiMask.cs`, `Vfx.KasaneLedger.cs`. The cues are registered in each `*Abilities.cs`. Effects that ride a move follow the fighter's **move clock** (`Fighter.MoveTime`), so they hold through hit-stop, follow a sped-up phase, and stop when the move is cut short.

## Colour: from the costume, told apart by the second colour

Tsugumi, Sayo and Kasane wear the same Crimson Blossom court colours, so all three glow sakura pink where their costumes glow. Each one's effects pair that pink with a second colour from their own costume, and each uses a different shape. Utsushi is a Hollow, and its effects use its own echo lavender.

| Character | Main colour (costume source) | Second colour | Shape language |
|---|---|---|---|
| Tsugumi | Soul-vial pink `#EC2A6F` / `#F57DB0` (the glass vials on her hat) | Porcelain core `#FFE3F0`, rose-gold sparks `#D4A188`, wine-ash smoke `#7A4A5C` | Glass: streaks, small shards, smoke curls |
| Sayo | Kodachi edge pink `#EC2A6F` / `#F292B7` | Silver core `#EFF3EF` (her forelock and plates), coat indigo `#4A4570` | Thin, still lines; flat kasumi bands behind her |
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
| Contact | Hit | A pink glint, a thin nick across the blow and 3–5 rose-gold sparks. A heavy hit also breaks a vial (Vial Burst, below). |
| Guard | Block | A porcelain glint and three rose-gold sparks thrown back. |
| Presence | Return to Sender | Now and then, one pink mote rises off a vial on her hat. Nothing in Delivery. |
| Phase 2 entry | Return to Sender | One hexagonal pink glass ring under 1 m, a glint at the throwing hand, and both hat vials cracking (below). |

## Sayo, the Quiet Hand: a still edge in the haze

She was rebuilt from her teacher's memory and runs Akari's drills at half speed. Her mask is the kasumi (mist) mask. Her effects are quiet: hairlines, few sparks, and mist that stays low.

| Element | When | What |
|---|---|---|
| Held line | Slow Hand f4 to beat−4 | A thin pink line along the kodachi with a silver core, held through the windup. |
| Slow Hand arc | beat−4 to beat+2 | The blade's edge traces one arc (at most 110°). It fades over 0.12 s and outlasts an overhead that takes over on contact. |
| Half Fang glint | Five frames before the first cut | A silver glint on the low-drawn kodachi, as her tip describes, then one thin arc on each of the two cuts. |
| Cut arcs | Dash Cut, Pocket Cuts, Rising Cut, Low Return, Overhead | One thin pink arc per blow. |
| Counter Stance | While the counter is live (f5–30) | A silver hairline held on the raised kodachi, and two kasumi bands held behind her (below). All go out when the window closes. |
| Kaeshi | The counter's answer | Its arc, then a short silver needle crossing the cut. |
| Overhead warning | Overhead f1 to beat−4 | A red glint and a soft red glow on the raised hands (unguardable). |
| Contact | Hit | A thin pink needle along the cut, a small silver glint and 2–4 silver sparks. |
| Guard | Block | A silver glint and a short pink line across the guard. |
| Presence | Second Hand | Now and then, a small kasumi band drifting behind her knees with the breeze, or a pink hairline along the kodachi. Nothing in Quiet Hand. |
| Phase 2 entry | Second Hand | A pink-and-silver line along the kodachi, one thin ring and three kasumi bands sweeping across her. |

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
| Phase 2 entry | Borrowed Blade | A curtain drawn across it (below), a lavender ghost of its body set back 0.25 m, and one ring under 1 m followed by a fainter copy. |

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
| Phase 2 entry | Balanced Accounts | A glint on the weight, one rose-gold ring off his chest, and the balance (below). |

The weight's accent ends when the catch starts the reap, so attention moves to the stamp and then the sickle.

## Signature pass (2026-12-20): one set piece family each

The first pass gave each sub-boss hairlines, glints and a few sparks. That left the four fights reading alike and thin next to Act I. This pass gives each of them a **signature set-piece family drawn from their plot**. They fire on their specials, heavy contacts and phase entries. Frequent light hits stay small.

The families are chosen to share nothing with Act I. Act I owned these when this was written (its four sub-bosses have shown no effects of their own since SAN-173; Raikon still has his): lightning (Garan blue-white, Shiden purple-black, Raikon's lineage), ink and calligraphy seals (Kuroe), and water, droplets, ripples and sinking mist (Hisame). So none of the new pieces use a jagged bolt, a brush stroke or splat, a kanji seal, a droplet, a ripple or a mist puff. Sayo's floor ripple and low mist curls (water and mist, Hisame's) are replaced by kasumi bands.

| | Tsugumi: sealed glass | Sayo: the screen haze | Utsushi: the stolen role | Kasane: the ledger |
|---|---|---|---|---|
| **Plot** | Carries memories sealed in glass, has delivered ten thousand lives and kept none | Rebuilt from her teacher's memory, runs Akari's drills at half speed. "Quiet, now." | A Hollow that copied an operative from a stored memory and never gave the face back | Kept the ledger of every memory in the City. "Every life is entered in my ledger." "Balanced." |
| **Shape** | Facets: triangles, a diamond seal, a hex ring, a glass pane | Flat horizontal kasumi bands (the scalloped cloud bands of a painted screen); a comb of still blade lines; one long hairline | Hollow outlines: a theatre mask, threads, a light cone, curtain stripes | Grids and coins: ruled columns, mon coins with square holes, beads, rules, a balance beam |
| **Motion** | Cracks, shatters and tumbles under gravity; shards glint as they turn; memory light rises slowly | Slides in sideways, holds dead still, then is cut and parts | Peels off, splits in two and drifts apart; is pulled along threads | Falls heavily, bounces once and lies flat; counts; tips and settles level |
| **Rhythm** | Fast crack, 0.5 s of tumbling, 0.9 s of rising light | Slow in, long hold, one sharp late release | Held, then a sudden split | Weighted: a heavy spill, then a settled hold |
| **Material** | Pink glass: deep-pink facet, porcelain lit edge, wine backing, rose-gold frame | Indigo band body (Blend) with silver hairline rims and a pink cut edge | Dark plum mask face (Blend), lavender line, pearl eyes and motes | Rose-gold coin faces and rules, porcelain rim glint, wine coin hole, pale paper |

### Tsugumi

| Piece | When | What |
|---|---|---|
| Vial Burst | A heavy hit (Return to Sender, Rising Knife's launch, a crit) | A glass vial breaks on the target: a hexagonal glass ring pings out (gone by f14), 7 faceted shards burst along the blow and tumble down under gravity, glinting each time a face turns to the camera, over a wine backing. Then the stored memory escapes as a thin pink thread curling upward and four pink motes that rise for about a second. This replaces the two tiny chips. |
| Seal Flare | Each Courier's Fan release | A small rose-gold diamond, the glass letter's seal, pops at the throwing hand and breaks into two halves that slide apart. It marks the three throws apart. |
| Glass Pane | Courier Step, where she leaves and where she stops | A faint pink glass pane rises from the floor where she stands, with rose-gold case corners and a highlight sweeping across it. It cracks from one point as she sets off and she bursts through it: 9 shards fly along her step and fall. Where she stops, a pane flashes and shatters off her back. The smoke curls stay, since her tip names them. |
| Return to Sender | Its tell (f10) to the cut | Eight glass shards spiral in from a metre round her knife and fuse into a glowing vial outline on the blade by the cut. On the cut the vial is returned: one long thin pink line, 2.6 m long, races along the thrust, a hex ring pings at the knife and the seal breaks. |
| Phase 2 | Return to Sender begins | The ring is now a hexagonal glass ring. Both hat vials crack (a small star of cracks on each), and pink light and two pink chips leak from each. Between moves in phase 2, a cracked vial now and then catches the light. |

### Sayo

| Piece | When | What |
|---|---|---|
| Kasumi bands | Counter Stance, while the counter is live | Two flat kasumi bands slide in from behind her, one at the hips and one at the chest. Each has an indigo body, scalloped cloud ends and silver hairline rims. They hold still, breathing a few centimetres, and fade when the window closes. They replace the floor ripple. |
| Bands cut | Kaeshi, the counter's answer | On its cut, both bands are cut at the blade. The halves slide apart and fade, each cut edge lit pink. |
| Half-speed strobe | Half Fang's two cuts, Slow Hand's swing, Kaeshi | Her drill at half speed. Every frame of the swing (at most eight), a still silver hairline is stamped where the blade is, with a pink point at its tip. The stamps hold as a comb of separate positions, like a chronophotograph, and go out together, oldest first, six frames after the swing. Utsushi's trail is one continuous band that repeats. Sayo's are separate, still positions. |
| The late line | Slow Hand's beat, Kaeshi's cut | "Quiet, now." Four frames after the cut has passed, one long silver hairline (2.6 m) is drawn along the cut through the blade's position. It holds for eight frames, then opens in the middle and the two halves slide apart and fade. It is the cut arriving in the silence, after the fact. It deals no damage. |
| Phase 2 | Second Hand begins | Three kasumi bands sweep across her from back to front at knee, waist and shoulder height (0.5 s, staggered), with the existing kodachi line and ring. Between moves in phase 2, a small kasumi band now and then drifts behind her knees. These replace the mist curls. |

### Utsushi

| Piece | When | What |
|---|---|---|
| Shed Mask | Stolen Blink's vanish | The borrowed face is left behind. A theatre mask hangs where its head was: dark plum face, lavender outline, pearl smiling crescent eyes and mouth. It holds, then splits down the middle, and the halves drift apart, tilt and fade (0.7 s). With the existing ghost. |
| Stolen Threads | Borrowed Cut, the copy tell | Three lavender puppet threads reach from Kage's head, chest and sword hand to Utsushi's hands and mask, sagging, then pulled taut. Pearl motes run along them toward Utsushi as it takes the shape. The copy's own tell is only six frames, so the threads stay taut through the copied strike's windup and snap in the middle as its first blow opens; the ends whip back. With no strike to follow, they snap as the copy ends. |
| Spotlight | Stolen Fang's tell, to the first cut | The borrowed technique takes the stage. A faint lavender cone of light falls on it from above, with a pearl pool at its feet, behind its body. It goes out in three frames on the cut. |
| Mask crack | A heavy hit | A small mask flashes over the contact and splits at once. |
| Phase 2 | Borrowed Blade begins | A theatre curtain is drawn across it: six tall stripes (lavender, dark plum, pearl) sweep past its body inside a 2.4 m window, soft at the window's edges, with the existing ghost and echoed ring. Between moves in phase 2, a puppet thread now and then glints down to one of its hands. |

### Kasane

| Piece | When | What |
|---|---|---|
| Coin spill | The weight lands (Ledger Chain: 6 coins, Weight Flick: 4); a heavy or critical blow: 3 | Rose-gold mon coins with square holes burst off the contact. They spin as they fly (a coin narrows to its edge and glints face-on), fall, bounce once with a small tick and lie flat on the floor, then fade (1.5 s; from chest height every coin lies flat by about 1 s). The debt is paid. |
| Counting beads | Ledger Chain's full-cast circle | Five rose-gold beads click onto the weight's circle, one each fifth of the windup, so the count to five is the count to the release. |
| Ledger rules | Ledger Fang's cuts | An accountant's underline is ruled beneath each cut, single under the first and double under the second, the double rule of a total. |
| Ledger Page | Ledger Step, where he leaves and where he reappears | A tall pale ledger page with rose-gold ruled columns and short entry ticks stands behind him. Where he leaves, it turns face-on and rolls up. Where he reappears, it drops open, holds, and turns edge-on as he steps out of it. The smoke stays, since his tip names it. |
| Phase 2 | Balanced Accounts begins | A rose-gold balance beam hangs over his head, its two pans tipped. It rocks and settles level ("Balanced."), a glint marks the pivot as it levels, then it fades. |

### Key frames (60 FPS, from the trigger)

- **f0–4:** the contact or tell glint, the hex ring, the seal, a pane's rise, the bands' slide-in.
- **f4–20:** the body shape holds the read: shards in flight, the pane's crack, the bands' hold, the strobe comb, the mask, the coins' first arc.
- **f20–50:** the shape changes or parts: shards fall, the late line opens, the mask splits, the coins bounce and lie flat, the beam settles.
- **f50–60+:** residue only: rising memory light, coins on the floor, the last band fading.

### Budget

The signature pieces are bigger than the first pass and still under Akari. At most 18 effects and 40 particles are alive at once in any one sub-boss's busiest frame, against Akari's 60 particles per cue. The shapes are drawn as batched ribbons, not particles: shards, coins, bands and masks cost no particle budget. Every piece ends within about 1.5 s (the coins are the longest).

## Shared rules

- **Readability.** Small glints and sparks mark light contacts. The broader strokes begin on the hit frame and shed their trailing edge over 0.26–0.32 s. The largest silhouettes sit behind the fighter.
- **Presence.** Nothing in phase 1. In phase 2, an occasional faint mote, glint, band, thread or hairline.
- **Phase 2 entry.** One ring under 1 m and a glint (Utsushi: a ghost and an echoed ring), with each one's signature piece: cracked vials, a kasumi sweep, a curtain, a balance.
- **Brightness.** Bodies stay near or below 1.0 under bloom (threshold 0.92) so the hue survives. Only the cores go hot.
- **Budget.** At most 18 effects and 40 particles alive at once (8 and 24 before the signature pass). No petal system is ever made. Every effect has ended within about 1.5 s of its move.

## Verification

- `ActTwoSubBossVfxTests` plays each set on its real moves in a headless fight through `ActTwoMotifRun`. It checks the Courier's Fan glint heights and kunai trails, the knife arcs and Courier Step's two smoke curls; Slow Hand's held line, arc and overhead warning; Half Fang's glint and two arcs; the counter's stance lines going out with the window; Utsushi's echo trail (each stroke followed by a fainter copy set behind it), the blink mark on the landing spot and the ghost left at the vanish; Kasane's cast, stamp and sickle hand-over, and Ledger Fang's two glints before its cuts. For the signature pass it also checks Courier Step's two glass panes, Return to Sender's shards gathering on the knife and its long line on the cut, a heavy hit's vial (shards fall to the floor, the memory rises); the kasumi bands held while the counter is live, Kaeshi parting them, the late line coming only after the cut and the strobes on Slow Hand and Half Fang; the shed mask on Stolen Blink, Stolen Fang's spotlight going out on the cut and Borrowed Cut's threads running from Kage to Utsushi; the coin counts and the coins lying flat on the floor, Ledger Fang's two rules and Ledger Step's two pages; and each phase entry's set piece. It checks that each set's colours (the second colours too) sit on the character's own costume, the budget, no petals, and that nothing hangs.

  `ActTwoMotifRun` ticks both kinds of `Vfx` effect: whole objects and the batched dynamic ribbons (`DynFx`), finding each ribbon by the name it was made with and probing its bounds by building it alone.
- `ActTwoMotifReviewRender` (explicit) writes close and gameplay-distance sheets (orthographic size 2.6, half 1080p) to `Temp/act2-motifs`, or `KAGE_REVIEW_DIR`: Courier's Fan, Courier Step, Return to Sender, Slow Hand, Half Fang, Counter Stance, Kaeshi, Stolen Blink, Stolen Fang, Borrowed Cut, both of Kasane's casts, Ledger Fang and Ledger Step, plus one close sheet of each sub-boss's heavy contact and phase entry. The sheets have no bloom, so anything over 1 shows as flat white. The signature pass was rendered and judged by its author on 2026-12-20, two rounds. The pane was redrawn as edge-and-sheen glass, the bands as cloud heads with a gold-leaf edge, the mask enlarged with a glow, the curtain made a lingering sheet, and the memory given a light. It has not been independently reviewed, and the Play-mode-only bloom has not been seen on it.
