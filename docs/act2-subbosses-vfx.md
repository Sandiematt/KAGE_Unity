# Act II's effects: each in its own shape and colour

Each Act II sub-boss builds up to a different silhouette. Wings of cut glass open behind Tsugumi, Sayo's moon falls in two, Utsushi hangs masks over the fight and Kasane stands as the beam of a scale. The Hollows of the roads have effects of their own too. Akari keeps her petals, fan blooms and arena-scale effects.

## The effects now (2026-12-25)

SAN-214 drew all of them again, for fighters who are sprites ([ADR-0015](adr/0015-sprite-fighters-over-the-gameplay-skeleton.md#amendment-2026-12-25-act-iis-own-fighters)) and fight with new moves. Which cue plays on which frame is in the move sheets, `docs/act2-sprite-moves/<game id>.md`. The code is in `Assets/Kage/Scripts/VFX/SubBoss`.

| Fighter | The idea | What warns | A blow | The change of phase, and the ultimate | Files |
| --- | --- | --- | --- | --- | --- |
| Tsugumi | Sealed glass. What gathers is glass, what cuts is a razor with teeth, what is hit breaks | A glint of glass on the throwing hand, on the knife or in her eye. A black-edged mark flat on the deck under a dive. The knife itself while it hangs behind him | A porcelain edge with pink saw teeth on its inner side, which break off and drop. A heavy hit breaks a vial, and the memory in it rises as light. Copies of her in a fast step crack and fall apart | The light runs out of her vials into her, tips of glass gather at her mantle, and the thrust that follows bursts them into wings. **Dead Letters**: a handful of glass where she was, three marks, and with each dive that lands the wings and glass that stands up out of the deck | `Vfx.Tsugumi*.cs` |
| Sayo | The count, and a cut that arrives late | The click: a sliver of steel at the scabbard's mouth. The tap: the same on the sword's spine. A needle of light for one quick cut, a small lune beside the blade for a heavy one or a series | A silver flash, a hair, and then the cut opens with indigo night in it. Where Slow Hand, a Kaeshi or Falling Moon **lands**, a moon stands behind the two of them through the hit-stop and falls in two along the cut | She draws straight up through a small moon on the point of her sword, and its halves sink to her hands. **Late Moon**: three thin lines hang in the air she came through, two lights run together along each, and where they meet it opens. The last one brings the largest moon if it lands | `Vfx.Sayo*.cs` |
| Utsushi | Everything happens twice, the second time as an outline | A string from above draws taut on the limb that will strike, and a bead slides down it. In the second phase a loose string winds itself onto that limb. A mask no larger than its head opens its eyes | A pearl edge on a lavender body whose tail comes apart into threads, then its outline again. The echoes of the second phase hang where the blade was. A knockdown or a critical that lands tears the air behind the one it hits | Its strings are cut, and the face goes round. **Masquerade**: three small masks hang over the fight, and the one that strikes next opens its eyes and comes down where it will strike. **Unmasked** ends it: the face bursts, and the stolen role is reeled up out of the body | `Vfx.Utsushi*.cs` |
| Kasane | Weight, metal and paper | The wheel the weight draws while it gathers. A light on whatever strikes next, hook or weight. Marks on the deck: gold for what a guard stops, red for the seal | The way the iron went, teeth off the hook, coins that fall and lie flat. A catch presses a seal on Kage and holds him in four lengths of chain | The coil falls off him, two pans hang from his iron until they are level, and four weights come down as they are. **The Account Is Closed**: a page of the ledger is struck out and falls for each cast that lands, and the seal comes down on the floor | `Vfx.Kasane*.cs` |
| Hollow Ward | The wards of a lock: notched, concentric bars, cut square at every end | Bars along the staff. A small latch on the set staff while it stays shut | Bars that follow the staff, a paling that jumps out of the deck. The whole door is only there for the moment it catches a blow | none | `Vfx.HollowWard*.cs` |
| Hollow Mimic | A cracked mirror. Slats that slide **together** mean a blow is coming, slats **apart** that it is over | A picture of the crescent closing along the cracks, no larger than the crescent. The lie is one that never closes, in ash | Cuts and contacts in slats that slide apart. Kage's own shape for a quarter of a second where his blow is caught, and again as it is given back. The knife and the crescent have bodies that read across the arena | none | `Vfx.HollowMimic*.cs` |
| Hollow Shade, on Act II's roads | Hollow: two edges with nothing between them | An empty diamond closes on the raised blade before its heaviest blow. A lit edge: strike now and it answers | Its stance stays standing where it was while it strikes | none | `Vfx.EchoShade.cs` |
| Hollow Flicker, on Act II's roads | What is left where it was | Light fills the blade while three marks climb the way the blow will go. A hairline to the place it will come out at | A short torn smear, slivers, a cut that is gone in eight frames | none | `Vfx.EchoFlicker.cs` |
| Hollow Husk, on Act II's roads | The deck breaks under it | Broken rings close on the raised fist, stones lift off the boards. Red only round the fists of Grave Clutch | Three furrows behind the knuckles, cracks with violet light in them, slabs that heave up | none | `Vfx.EchoHusk.cs` |

### What they hang on

- **The drawing.** The hidden skeleton is not where the picture is, so every place is asked of the drawing on show: blade, hands, eyes, feet and chest through `fighter.Sprites` (`Weapon`, `OffWeapon`, `Point` with a `SpritePoint`, `Contact`). Each sub-boss has one class that does it (`TsugumiPlaces`, `SayoAnchors`, `UtsushiSeen`, `KasaneAnchors`) and falls back to the rig when there is no set. The parts of the cut-out are not drawn any more, so nothing copies them: a ghost is a copy of the drawing.
- **The way of the weapon.** The cut of a blade is painted along the places its point went through between the drawings. For the sub-bosses it needs no cue: it reads the hit windows of whatever move is on. So a retimed move keeps its cut.
- **The move's clock** (`Fighter.MoveTime`). An effect that belongs to a move holds in hit-stop, keeps pace with a faster phase, and goes when the move is cut short. What has struck the deck or left the hand lives on and dies by itself.
- **One door for the cues.** All cues of a sub-boss are registered to one method, `Vfx.TsugumiCue`, `Vfx.SayoMoveCue`, `Vfx.UtsushiCue` or `Vfx.KasaneCue`, which picks the picture by the id. The Ward's and the Mimic's are registered in their own effect files. The three returning Hollows play nothing unless Act II's style is in charge of them ([ADR-0012](adr/0012-foe-style-layer-and-act-two-reader.md#the-roads)).
- **The strings of 2026-12-29** (chest to chest, three or more in each phase) have no pictures of their own. They play the beats above on their own frames: Tsugumi `ColdCallTell`, `ExpressTell` and the cut of each blow, Sayo her click, tap and cut under each move's own name, Utsushi the four moments of every blow (Taken Hand first plucks the stolen threads of Borrowed Cut), Kasane `.windup`, `.release`, `.contact` and `.fade`. Small Print ends in Wingbeat's wings.
- **The flash before a blow** (`Fighter.BlowTells`) stays on the drawn blade for these six while the windup carries it round (`Vfx.Glint` with a fighter). For everybody else the star stands where it lit. The cues of a sub-boss mostly only draw, so the tell is heard unless one of the move's own cues has a sound.
- **Contacts and guards** come from the fight and not from a frame: `CombatLook.Hit` and `CombatLook.Block`, by the table in `CombatLook.cs`.
- **The chain is in Kasane's drawing.** `ChainLine` shows nothing for a sprite fighter, and where it last was means nothing. The one length an effect draws is the one from his fist to a caught Kage.

### Rules they share

- **The scene stays as it is** (the owner, 2026-12-25). No effect dresses, covers or darkens the street while an attack is being prepared. A piece as large as scenery, over about a metre and standing still, appears only at the moment a blow lands and is gone within about half a second. Warnings are small: on the weapon, near the fighter, or flat on the floor. Tsugumi's wings of glass follow it too: before a blow only short tips show from behind her drawn mantle, and the full wings burst out when one lands and are gone in 0.45 s. The first versions had a dusk, a moon that filled, a curtain, standing ledger pages and standing wings, and lost them to this rule.
- **The picture's light belongs to the hit.** `GameFeel.Punch`, `GameFeel.Kick` and `GameFeel.ImpactFrame` tint the whole screen (vignette, bloom, colour fringes). They are for a blow that has hit, a catch, or a blow of Kage's that was caught. A swing, a miss and a change of phase have `GameFeel.Shake` alone.
- **Broken off is over.** What a move has put into the air is gone 8 frames after somebody breaks the move off, but for a spark or two.
- **Behind both.** A large piece stands behind both fighters, a warning in front of them (`BehindBoth`).
- **Flat, like the drawings**: hard edges, three values and a dark outline. A piece opens in two or three frames and then gets narrower, breaks, or is eaten. It never fades to grey.
- **Laid over the street, not added to it.** Act II's sky is bright pink, where added light turns white. Bodies are alpha, and only the hot middle is additive.
- **Red (`#FF2D55`) only for what no guard stops**: Sayo's Overhead, Scabbard Throw and Falling Moon, Utsushi's Mirrored Throw, the seal of Kasane's ultimate, the Husk's Grave Clutch. Kasane's seal red (`#B8123B`) is the colour of his stamp and a darker one.
- **Budget**: at most 18 effects and 40 particles alive in a sub-boss's busiest frame. A foe of the roads comes in groups, so one of them has six effects and 12 particles at most (the Shade five of each, the Husk ten particles). Ribbons before particles. Everything a move leaves is gone about 1.5 s after it.
- The colour table below still holds, and so does the shape language of each sub-boss.

### What the sections below no longer describe

They are the record of the passes of December before the sprites, and they stay for the ideas in them.

- Every place "on the rig", every cut with a fixed angle and radius, and `BladeImprints` for these four. The cuts are painted from the drawings now.
- The tables of moves. Most of the moves in them have other frames, and more than half of today's moves are not in them.
- Everything as large as scenery that shows while a blow is prepared or a phase opens: Sayo's kasumi bands and her moon, Utsushi's spotlight, curtain and chorus of masks, Kasane's standing page and his balance beam. The rule above took them out or moved them to the hit.
- Where they give another picture for the same moment: Tsugumi's kunai trail and knife arc, Sayo's half-speed strobe and red hands, Utsushi's trail band, Kasane's circle and beads.
- The Verification section. `ActTwoSubBossVfxTests` and `ActTwoStrikeTests` were edited for the new effects, and ran on them for the first time on 2026-12-29 ([the commands](act2-character-design.md#what-was-tested)). `ActTwoMotifReviewRender` is the older picture tool. They were looked at in pictures painted from the C# over the drawings, and in the game's own strips (`ActTwoGalleryRender`, [the command](act2-character-design.md#pictures)). The bloom of Play mode has not been seen on them.

## The passes before the sprites

### Attack and phase effects (2026-12-20)

This pass made the special attacks larger than the ones below it allow. The move clocks, warnings, collision shapes and damage stayed as they were.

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

The families are chosen to share nothing with Act I. Act I owned these when this was written (its four sub-bosses lost theirs in SAN-173 and got new ones on 2026-12-30, [act1-subbosses-vfx.md](act1-subbosses-vfx.md#3-what-a-player-sees); Raikon still has his): lightning (Garan blue-white, Shiden purple-black, Raikon's lineage), ink and calligraphy seals (Kuroe), and water, droplets, ripples and sinking mist (Hisame). So none of the new pieces use a jagged bolt, a brush stroke or splat, a kanji seal, a droplet, a ripple or a mist puff. Sayo's floor ripple and low mist curls (water and mist, Hisame's) are replaced by kasumi bands.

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
