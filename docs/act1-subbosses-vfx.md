# Act I Sub-Bosses — Martial Arts Movesets, Raikon Lineage & Effects

This document covers the martial-arts movesets, weapon redesign, difficulty ladder and attack strings of the four Act I sub-bosses (**Kuroe**, **Garan**, **Hisame**, **Shiden**).

Their effects were drawn anew on 2026-12-30, for sprite fighters. §3 says what a player sees.

---

## 1. Storyline Thread: Trained by Raikon, the Lightning Ascendant

Each Act I sub-boss studied under or served **Raikon** and carries a distinct **apprentice echo** of his Lightning Ascendant kit, scaled down to sub-boss level (blockable mid-level hazards and waves):

| Sub-Boss | Martial Art Discipline | Raikon Lineage Pattern |
|---|---|---|
| **Kuroe, the Ink Censor** | Bōjutsu · Shodō Calligraphy | **Sumi Nidan (P2)** lays a delayed floor line (*Kesa-Giri* echo); **Thunder Redaction** lays a tracking seal that strikes (*Heavens' Verdict* / *Skyfall* echo) |
| **Garan, the Storm Bearer** (Phase 2: *Stormbroken*) | Kyokushin Karate · Sumō, then the great cleaver | **Shiko Raijin Stomp** sends a short delayed floor line; **Broken Static Palm** is a heavy lunging palm (*Static Palm* echo); **Stormfall Quake (P2)** breaks the whole deck round his fists (*Storm Break* echo) |
| **Hisame, the Rain Courier** | Tessenjutsu (Iron War Fans) | **Lightning Cut** (*Thunder Swing* first stroke); **Kasumi Fan Dance** goes right round on one foot (*Tempest Wheel* echo); **Inazuma Mist Step (P2)** dashes through Kage leaving a delayed slash (*Blink Flurry* echo) |
| **Shiden, the Last Lieutenant** | Hōzōin-ryū Sōjutsu | **Suriage · Ō-Nagi** low sweep into a rising fang (*Low Sweep → Rising Cut* / *Sky-Splitter* echo); **Vanguard Raijin Arc (P2)** launches a ground-skimming wave (*Raijin Arc* echo) |

---

## 2. Kuroe's Weapon on her part set (`SpearVisual.cs`)

In a fight all four are drawn from sprite sets ([ADR-0015](adr/0015-sprite-fighters-over-the-gameplay-skeleton.md)), and her brush-staff is part of the drawings. This section is the staff of her part set, which the menus and portraits still show. `temple_staff` renders there as `Head.InkBrush` — an *Ichimonji*-style giant calligraphy ink brush-pen (`fude` + fountain nib collar) aligned to `SpearMoves.BladeLength`:
- **Barrel**: Dark ebony lacquer (`#1E1714`) with censor-gold rings (`#C9A45C`), weighted iron/gold end-cap with hanging cord loop, and a wrapped censor paper slip bearing two black redaction bars.
- **Ferrule & Nib Collar**: Stepped dark iron ferrule (`Spear_PenFerrule`), gold collars, and a split golden fountain-pen nib (`Spear_PenNib` + `Spear_PenSlit`).
- **Ink-Soaked Brush (`hosaki`)**: Swelling calligraphy belly tapering to a sharp writing point (`Spear_Blade`), saturated front four-fifths in void-black sumi ink (`Spear_BrushInk`, `#050507`), glossy wet sheen (`Spear_BrushSheen`), and a paper-ivory tip glint.

---

## 3. What a player sees

Since 2026-12-30 each of the four has effects of his own again (the old ones were taken out in SAN-173). They are drawn for sprite fighters and follow Act II's rules ([act2-subbosses-vfx.md](act2-subbosses-vfx.md#rules-they-share)): small warnings, large pieces only where a blow lands, flat shapes with a dark outline, and `#FF2D55` only for what no guard stops. The code is in `Assets/Kage/Scripts/VFX/SubBoss`.

| Boss | The idea | Colours | Raikon's echo | Files |
|---|---|---|---|---|
| Kuroe | Sumi strokes and the censor's square seal. What she cuts is written, what she hits is struck out | Void black `#060607` on an edge of paper `#ECE5D3`, a line of nib gold `#C9A45C` | Skyfall as a stamp that comes down with one jagged stroke of ink | `Vfx.Kuroe*.cs` |
| Garan | Weight and broken ground. Bare hands press the air, the cleaver burns along its edge | Iron `#0D0E10`, ember `#FF6A52`, bone-white heat | Static Palm in Broken Palm, Storm Break in the quake | `Vfx.Garan*.cs` |
| Hisame | Steel rain. Thin blades of water off both fans, fan ribs, low mist | Rain blue `#7FB8FF`, deep blue `#3E6A9E`, a pale edge, outlined in `#07090C` | Thunder Swing in the thunder-fan, Blink Flurry in the late cut | `Vfx.Hisame*.cs` |
| Shiden | Drill. Straight lines and right angles, never a wild bolt | Violet `#B07CFF` on violet-black `#0B0812`, a silver core `#E6E9EE` | Raijin Arc, squared off | `Vfx.Shiden*.cs` |

### What they hang on

- **Places** come from the drawing on show, with the rig as fallback: `ActOnePlaces` (weapon, second weapon, contact, hands, eyes, feet, floor).
- **Cuts** need no cue. `DrawnCutTrail` opens with the hit windows of the move that is on, so a retimed move keeps its cut. With `Turns` it swings the weapon round the hand between two drawings, and lays a flattened ring where he spins.
- **Cues** of a boss all go to one method: `Vfx.KuroeCue`, `Vfx.GaranCue`, `Vfx.HisameCue`, `Vfx.ShidenCue`. Ids and sounds are the ones from before.
- **Looks** (`CombatLook.cs`): `KuroeLook`, `GaranLook`, `HisameLook`, `ShidenLook` draw the trail, the blow that lands and the guard. Two hooks are new and off for everybody else: `Telegraph` draws the mark of a hazard that has no telegraph cue of its own, and `Charge` takes the place of the shared dark charge (three particles a frame, which put Storm Fist over the budget).
- **Phases**: `SubBossAura` asks for the motif between moves and for the burst as phase two begins. No blow lands there, so a burst stays under about a metre and is gone in half a second.

### Kuroe

| Moment | What it shows |
|---|---|
| A blow with the brush | A stroke along the drawn point: a wet round head, a dry tail, gold on its outer edge. Boot, palm and the butt of the staff write nothing |
| Seal glint · ink soak | Gold corners close on the nib · beads of ink run up into the brush |
| Arc down, arc up, sweep · punish · slam | Drops flicked off the brush · a split gold nib · a crown of ink on the deck |
| `censure` | An open seal before her palm, whose border runs out with the counter window. A blow into it shuts it black and it is struck out. Broken, it is gone at once |
| `kuroe.inkWave` | A bowed stroke with a gold front and a dry tail, and one blot where it ends |
| `InkSparkLine` (Sumi Nidan and Blot Out in P2, Ink Undertow, Red Line) | Gold brackets as wide as the box, ink welling up between them. Then leaning tongues of ink with a gold thread of lightning |
| `RedactionSeal` (Thunder Redaction, Crossed Seal) | Gold corners follow Kage for 12 frames, then the seal assembles on the deck. One jagged stroke brings the stamp down |
| Hit · guard | A blot struck through, and a seal behind both for a heavy one · a bar that breaks in two |
| Phase two | Three lines struck out at her back and her seal. Between moves a drip off the brush and short bars |

### Garan

| Moment | What it shows |
|---|---|
| Gathering | Embers and a bow of air close on the fist, the shin or the cleaver that will strike |
| Fist, palm, shin | A blunt front of pressed air at the drawn contact. Broken Palm cracks like thunder when it lands |
| `charge` | Air folds before the horns and the deck flies up behind him, for as long as he runs |
| `garan.clinch` | Red round both hands while the grab is live, since no guard stops it. The deck breaks only under a Kage he has caught |
| Marks | A thin fault as wide as the box. It rises in slabs, tallest at the fist (from the middle out for the quake), for as long as it hurts: `stormFist`, `ShikoSparkLine`, `QuakeShock`, `Faultline` |
| `garan.draw` | His scar breaks open. Fire runs up the cleaver from the hand to its nose, and embers fly with the roar |
| The cleaver | A broad arc of chipped iron with an ember lip, then a gust of embers. No cleaver effect shows while it hangs on his back |
| Hit · guard | A burst of iron and heat, with a piece of its own for Storm Fist, the quake, Falling Gate, Broken Palm and the clinch slam · a bow thrown back |
| Phase two | A coal now and then off the cleaver |

### Hisame

| Moment | What it shows |
|---|---|
| A cut with a fan | A thin blade of water along the rim of the fan that strikes, breaking into drops. Both fans leave two |
| Glint · crackle · atemi | A bead runs up the fan that strikes next · static on a fan · thin bows of air |
| `lightningCut` | The thunder-fan: ribs of light opened by the cut |
| `hisame.kasumiMai` | The fan is followed through its turn as a hair of water, from 9 frames before the cut |
| `hisame.rainGust`, and the gust of `partingFan` on f37 | A notched, bowed blade that drags rain and breaks once |
| `smokeBomb` | A corded bomb with a spitting fuse. Its cloud stands behind both for half a second, with only low puffs in front |
| `hisameKocho`, `hisame.inazumaStep` | Low mist where she leaves and where she comes out |
| `InazumaDelayedSlash` | A line of water as wide as the box. Then one blade from corner to corner, whose edge shows in front of whoever it hits, and which falls as rain |
| Hit · guard | A crossing blade and splinters, and a thunder-fan behind both for a heavy one · the blade splits in two |
| Phase two | A small fan of rain opens over her hood and falls. Between moves thin rain and a little mist |

In her drawings the near fan is `Weapon`, on the rig it is the second one. `HisameFans.At` knows both.

### Shiden

| Moment | What it shows |
|---|---|
| Tip glint · crackle | A three-pointed glint on the point · one stepped bolt along the last of the shaft |
| `shidenBrace` · `vanguardGuard` | Barbs closed on the set point · two rails either side of the upright shaft. Each shows for exactly the frames in which it catches |
| A thrust | A needle of silver light along the shaft and past the point. A heavy one that lands drives one long stepped stroke through the target |
| `greatWheel` | Two flattened rings, the first at chest height, the second low |
| Turns: beat, reap, rising fang | A ribbon along the point's path and short strokes the way it went |
| `vanguardBreak`, `shiden.skyfall` | A measure on the deck as wide as the box, whose two points run together until it strikes. Then squared bolts to both sides and a spike in the middle |
| `shiden.raijinWave` (Raijin Arc, Storm Furrow) | A cross-bladed spearhead that skims the deck with a stepped wake. Two rails snap apart where it ends |
| Hit · guard | Points and stepped bolts across the blow · the same in silver, thrown back |
| Phase two | Two rails run up the spear and end in one point of light. Between moves a little static |

**Skyfall Smash's shock lies in the wrong place, and did before.** `Fighter.SpawnMoveHazard` lays it on f24, when he is four frames into his leap, from where he is in the air. So its box, and the mark and shock drawn on it, hang short of where the spear comes down. That is gameplay and waits for the owner.

A shock that is a blow meeting the ground (`HazardDef.endsWithMove`: all of Garan's and Shiden's) never comes when its owner is knocked out of the move first, and its mark goes with it.

**No clips yet:** `boss_garan_charge_rush`, `boss_garan_clinch_slam` and `boss_hisame_smoke_lob` are asked for but have no file under `Resources/Audio/SFX`, so those three cues are silent (as they were before).

### Tests and pictures

- `ActOneSubBossVfxTests`: what all four share. Every cue is registered and keeps its sound, every look draws its own hits and guards, no plain disc or plain mark is left, at most 18 effects and 40 particles in any move, nothing left 1.5 s after it, and nothing left 8 frames after a windup is broken off.
- `KuroeVfxTests`, `GaranVfxTests`, `HisameVfxTests`, `ShidenVfxTests`: each boss's own pieces, on the drawn weapon, as wide as what hurts, and for as long.
- **None of these five has been run yet** (2026-12-30). They compile. The effects were judged in pictures from the game:

```
py Tools/kage_unity.py act1 -executeMethod Kage.Tests.ActTwoGalleryRender.CommandLine -quit -who kuroe,garan,hisame,shiden -what strips,phases
```

They land in `Screenshots/review/act1-sprites`. Each strip's heading says how many effects and particles its busiest frame had: over 129 moves, answers and variants of the four, never more than 13 effects and 28 particles. Moves without a cue are left out of the strips unless `-moves` names them.

---

## 4. Martial Arts Move Tables (60 FPS Frames)

### Kuroe, the Ink Censor (`KuroeAbilities.cs`, `Combat/Foes/KuroeMoves.cs`)

Timed and measured from her drawings ([foe-move-sets.md](foe-move-sets.md), SAN-183). She stands about 1.75 m away (`CharacterDef.fightRange`), where the brush reaches Kage and most of his blows don't reach her.

- **Phase 1, The Black Line (100 %)**: `censure`, `kuroe.sumiNidan`, `kuroe.sumiBarai`, `kuroe.bokuseki`, `kuroe.quillReversal`, `kuroe.marginStroke` (calm wind). Single measured strokes, each followed by a pause.
- **Phase 2, Redacted (50 %, aggressive)**: `kuroe.thunderRedaction`, `kuroe.crossedSeal` and `kuroe.inkUndertow` in place of `kuroe.marginStroke`. `sumiNidan` and her overhead leave a floor line that bursts after 22 frames (`InkBreeze` wind). Her strokes run into each other and change height.

| Ability | Martial origin | Live | Total | Notes |
|---|---|---|---|---|
| `kuroe.censure` | Bōjutsu Cross Guard | Counter f14–55, answer f11–15 | 70 / 46 | The staff planted, a palm held out. The answer is a level cut with a step in, a knockdown |
| `kuroe.sumiNidan` | Bōjutsu *Kesa-Uchi → Gyaku-Kesa* | f19–23 across, f35–39 rising | 62 | Phase 2 lays `InkSparkLine` on f36 |
| `kuroe.sumiBarai` | Bōjutsu *Ashibarai → Shōmen-Uchi* | f20–24 low, on contact `shomenDrop` f16–20 overhead | 50 / 46 | Teaches low guard |
| `kuroe.bokuseki` | Calligraphy slash wave | f24–28 cut, `kuroe.inkWave` on f26 | 64 | One full turn, and the ink leaves the brush as it comes round |
| `kuroe.quillReversal` | Bōjutsu thrust and return | f16–19 thrust, f33–37 low | 60 | Her answer to a Kage who comes close |
| `kuroe.marginStroke` | Bōjutsu *Tsuki* | f22–26 thrust | 58 | Phase 1. Reaches 2.7 m |
| `kuroe.thunderRedaction` | Raikon's *Skyfall* lineage | `RedactionSeal` f17, bursts with the slam on f52 | 78 | Phase 2. Follows for 12 frames, then stands for 22 |
| `kuroe.crossedSeal` | The same, crossed with the wave | Seal f18, `kuroe.inkWave` f49 | 82 | Phase 2. The wave covers the way out |
| `kuroe.inkUndertow` | Sumi-e floor line | Lines f14 (3.9 m) and f37 (1.7 m), each bursts 22 frames later | 86 | Phase 2. Neither mark follows him |

| Normal move | Button | Live | Total | Notes |
|---|---|---|---|---|
| `kuroe.nib` Nib Check | P | f11–14 high | 32 | Quick thrust at the face |
| `kuroe.strike` Strike Through | S | f16–20 mid | 46 | Level cut from far behind her |
| `kuroe.dots` Two Dots | S or K + down | f13–16 low, f26–30 high | 52 | Shins, a beat, throat |
| `kuroe.blot` Blot Out | P + back or down | f26–30 overhead | 64 | Phase 2: `kuroe.blot.wet`, whose ink runs on along the floor |
| `kuroe.wheel` Clean Margin | K + forward | f20–24 mid | 58 | One full turn that throws Kage back |
| `kuroe.line` Long Line | S + forward | f19–23 mid | 52 | The lunge |
| `kuroe.boot` Dismissal | K, or P + forward | f12–15 mid | 36 | Shoves a guard |
| `kuroe.flourish` Flourish | S + up | f15–20, launches | 48 | Against a jump |

### Garan, the Stormbroken (`GaranAbilities.cs`, `Combat/Foes/GaranMoves.cs`)

Timed and measured from his drawings ([foe-move-sets.md](foe-move-sets.md), SAN-184). His fists reach 1.1 m, his shins 1.3 m and the cleaver 2.3 to 2.5 m.

- **Phase 1, Thunderstruck (100 %)**: bare hands. The cleaver hangs on his back and stays there. Karate strings, kicks, palms, stomps, the clinch and the charge (calm wind).
- **The turn (50 %)**: `garan.draw`, 84 frames. His hand goes over his shoulder, he swings the cleaver round in front of him and roars. Nothing hurts him until f60 and nothing stops him. It hurts nobody. He plays nothing between the blow that breaks him and this.
- **Phase 2, Stormbroken**: the cleaver stays in his hands, in every clip (`PhaseDef.stance`, the clips named `@storm`). Every blow is a cut, or a fist driven into the ground, and the ground blows knock Kage down (the owner's rework, 2026-12-23). No kick, palm, stomp, hold or charge is left (`EmberGust` wind).

| Ability, phase 1 | Martial origin | Live | Total | Armour | Notes |
|---|---|---|---|---|---|
| `stormFist` | Sumō overhead | f45–49 overhead | 91 | f0–46 | The shock bursts with the fists and runs along the floor |
| `garanTsuppari` | Sumō *Tsuppari* | f29–32, 40–43, 50–53, 60–63 | 100 | f0–70 | Four walking palms |
| `charge` | Horns first | f36 on, until he meets something | 192 | all of it | Dodged, he runs into the wall and staggers |
| `garan.clinch` | Sumō hold | grab f14–18, slam f48 | 66 | until the slam | Carried over his head and thrown down behind him |
| `garan.gedanCombo` | Kyokushin *Seiken → Harite → Gedan Mawashi* | f16–20, f28–32, f42–46 low | 72 | | Left fist, right palm, right shin |
| `garan.shikoStomp` | Sumō *Shiko* and Raikon's floor line | f24–28 | 68 | f10–24 | `ShikoSparkLine` bursts with the foot |
| `garan.brokenPalm` | Raikon's *Static Palm* | f26–30 | 66 | f18–26 | A knockdown |
| `garan.hammerDrop` | Heel, then both fists | f15–19 low, f42–46 overhead | 68 | f28–46 | Changes height |
| `garan.faultSteps` | Two *Shiko* steps | lines burst on f22 and f49 | 78 | | |
| `garan.gateLift` | Rear uppercut | f21–27, launches | 58 | | |
| `garan.ironReap` | *Gedan Mawashi* | f26–31 low | 64 | f16–24 | A knockdown |

| Ability, phase 2 | What he does | Live | Total | Armour | Tell and opening |
|---|---|---|---|---|---|
| `garan.fallingGate` Falling Gate | Sinks, leaps to where Kage stood and lands behind the cleaver. From 1.5 m out: his way in, now that he no longer charges | f46–50 overhead, a knockdown | 96 | f10–46 | Crouched f10–20 with a glint. Open for 46 frames |
| `garan.tempest` Iron Tempest | Two whole turns with the cleaver | f24–28 mid, f44–48 low, a knockdown | 88 | f12–44 | Coiled until f21. Open for 40 frames |
| `garan.quake` Stormfall Quake | Both fists into the deck | f42–46 overhead, the shock f42, both knock down | 92 | f8–42 | Both fists held high f12–38, a glint, the ground marked for 30 frames. Open for 46 |
| `garan.walkingFaults` Walking Faults | His left fist into the deck, a step, and again | f25–29, f56–60, with a line of ground each, all knock down | 100 | f12–56 | Each strip is marked for 18 frames. Open for 40 |

| Normal move | Phase | Button | Live | Total | Armour | Notes |
|---|---|---|---|---|---|---|
| `garan.seiken` Straight and Rise | 1 | P | f12–16, f32–36 launches | 52 | | A straight right, then a left uppercut |
| `garan.gateKick` Gate Kick | 1 | K, or P + forward | f13–17 | 38 | | Shoves a guard |
| `garan.shin` Shin Cutter | 1 | K, P or S + down | f13–17 low | 38 | | |
| `garan.palm` Walking Palm | 1 | S, S + forward | f22–26 | 56 | | The lunge. Shares Broken Palm's drawing |
| `garan.lift` Rising Gate | 1 | S + up | f20–26, launches | 56 | | Against a jump. Shares Gate Lift's drawing |
| `garan.faultFist` Faultline Fist | 2 | P, P + forward | f24–28, the ground f24, both knock down | 64 | f12–24 | His left fist into the deck, which breaks open 0.9 to 2.6 m ahead. Open for 35 frames |
| `garan.hew` Hew | 2 | K, S + forward | f16–20 | 48 | f9–20 | The lunge. Runs on into the arc or the fist |
| `garan.arc` Wide Arc | 2 | K + forward | f18–23 | 54 | f10–23 | A knockdown |
| `garan.hamstring` Hamstring | 2 | S or K + down | f15–19 low | 46 | | Runs on into Stormfall |
| `garan.fall` Stormfall | 2 | P + back or down | f28–32 overhead | 66 | f10–32 | His heaviest cut |
| `garan.rend` Rend | 2 | S + up | f20–26, launches | 60 | f10–26 | Against a jump |
| `garan.storm` Broken Storm | 2 | S | f17–22, f46–50 overhead | 82 | f9–50 | The arc, then the overhead |

### Hisame, the Rain Courier (`HisameAbilities.cs`, `Combat/Foes/HisameMoves.cs`)

Timed and measured from her drawings ([foe-move-sets.md](foe-move-sets.md), SAN-185). Her fans reach 1.3 to 1.6 m. The far one comes high, at his head or down on it. The near one goes through his middle and at his legs.

She steps out of one attack at a time (`CharacterDef.evadeLimit`): after a hop, a dodge or Kocho she has to strike, or stand and guard. Each of them leaves her open for at least 16 fight frames.

- **Phase 1, Rainfall (100 %)**: `lightningCut`, `hisameKocho`, `hisame.kasumiMai`, `hisame.rainGust`, `hisame.partingFan`, `hisame.rainLift` (`RainWind`). A touch or two, then away. She goes on only after a blow that landed.
- **Phase 2, Downpour (50 %, berserk: cooldowns x 0.7)**: the same, and `smokeBomb`, `hisame.inazumaStep`, `hisame.rainScissors`, `hisame.thunderFold` (`DownpourSquall`). Her strings run on whether they land or not and change height, and her slide carries on past him, so the next blow comes from behind.

| Ability | Martial origin | Live | Total | Notes |
|---|---|---|---|---|
| `lightningCut` | Raikon's *Thunder Swing* | f36–40, both fans | 69 | Armour f0–32. A crouched tell, then straight through him |
| `hisameKocho` | *Kochō* butterfly step | f40–42 near | 63 | Untouchable f0–28, over his head. Only on a Kage who chases her |
| `hisame.kasumiMai` | *Atemi → Kasumi*, a full turn | f14–17 far, f26–30 far, f40–45 near | 70 | The far fan jabs shut and then opens, both at his head. The near one falls |
| `hisame.rainGust` | Fan cast | `rainGust.blade` f17 | 46 | A small step back into a dip |
| `hisame.partingFan` | Cut and leave | f13–17 near, low; f36–39 far | 62 | Hops back 1.45 m. The gust leaves the far fan on f37 |
| `hisame.rainLift` | Double scoop | f17–22, both fans | 49 | |
| `smokeBomb` | Smoke screen | Bomb f14 | 36 | Phase 2 |
| `hisame.inazumaStep` | Raikon's *Blink Flurry* | f25–32, both fans | 58 | Phase 2. A slide through him. `InazumaDelayedSlash` f25 bursts 22 frames later where he stood |
| `hisame.rainScissors` | High, then low | f17–20 far, overhead; f36–40 near, low | 62 | Phase 2 |
| `hisame.thunderFold` | *Atemi*, then the chop | f16–20 near; f38–42 far, overhead | 65 | Phase 2 |

| Normal move | Button | Live | Total | Notes |
|---|---|---|---|---|
| `hisame.tap` Folded Tap | P | f12–15 near | 30 | The fan shut, at his throat |
| `hisame.cut` Rain Cut | S | f13–17 near | 40 | |
| `hisame.backhand` Turned Leaf | S + back, S after a cut | f13–17 near | 40 | |
| `hisame.shutter` Shutter | P + back or down | f18–22 overhead, both fans | 54 | |
| `hisame.knee` Courier's Knee | K, or P + forward | f13–17 | 42 | Runs in 1 m |
| `hisame.slide` Gutter Slide | S + forward, S or K + down | f14–19 low | 50 | 1.3 m along the deck. A knockdown |
| `hisame.slide.wet` Downpour Slide | the same in phase 2 | f14–19 low | 54 | Goes on past him |
| `hisame.turn` Turning Umbrella | K + forward | f13–16 far, f27–31 near | 58 | |
| `hisame.updraft` Updraft | S + up | f16–21 near, launches | 48 | Against a jump |
| `hisame.dive` Heron Dive | P, K or S in the air | f16–27 overhead, both fans | 54 | Hangs first, both fans raised |
| `backflip` Back Step | K + back, and her answer to a blow | | 42 | Untouchable f2–14 |
| `roll` Slip Under | her answer in a corner | | 40 | Untouchable f2–19 |

### Shiden, the Last Lieutenant (`ShidenAbilities.cs`, `Combat/Foes/ShidenMoves.cs`)

Timed and measured from his drawings ([foe-move-sets.md](foe-move-sets.md), SAN-186). His point reaches 2.5 to 3.1 m and he stands at 2.1 m (`Shiden.FightRange`), where Kage's sword doesn't reach him. The whole shaft hits, so a Kage inside the point is struck too, or thrown back out by the boot.

He answers what Kage does. A rush sets the brace (`shidenBrace`), and running onto it sets off the thrust. In the second phase a light blow at him brings up the counter-guard (`vanguardGuard`) against the next one.

- **Phase 1, Vanguard (100 %)**: `vanguardBreak`, `shidenBrace`, `shiden.chargingThrust`, `shiden.makiOtoshi`, `shiden.sojutsuSweep`, `shiden.yieldingPoint`, `shiden.gateSplitter`, `shiden.skyfall`, `shiden.greatWheel`. The drill, one line at a time. A string goes on only after a blow that landed.
- **Phase 2, Hold the Line (50 %, aggressive)**: Yielding Point goes: he gives no more ground. `vanguardGuard`, `shiden.raijinLance`, `shiden.stormFurrow`, `shiden.forkedBolt` and `shiden.vaultingPoint` come (`LieutenantGust` wind). His strings run on through a guard and change height.

Both waves start at the drawn point, 2.3 to 2.4 m ahead of him, and fly away from him. A Kage inside the point sees one start behind him, and it can't hit him. They are for a Kage who keeps his distance.

| Ability | Martial origin | Live | Total | Notes |
|---|---|---|---|---|
| `vanguardBreak` | Overhead | f40–44 overhead | 85 | Armour f0–40. The shock bursts with it, round the point |
| `shidenBrace` | Set spear | set f18–92 | 126 | Only on a run-in from 1.9 to 4.6 m. The thrust: f12–20 of 42, always a critical |
| `vanguardGuard` | Upright shaft | catches f8–55 | 72 | Phase 2, only on a Kage who has just struck. The answer: f12–18 of 44, a knockdown |
| `shiden.chargingThrust` | Run behind the point | f35–106 | 131 | From 2 m out |
| `shiden.makiOtoshi` | Hōzōin-ryū *Maki-Otoshi → Ren-Tsuki* | f16–20, f29–33, f43–47 | 72 | Beats the guard down (`postureMul` 1.6), a probe, his whole weight |
| `shiden.sojutsuSweep` | *Suriage · Ō-Nagi* | f20–24 low, f35–39 | 60 | Then the point torn up |
| `shiden.yieldingPoint` | *Tsuki* after a step back | f26–30 | 58 | Phase 1. Gives 0.55 m, takes 1.2 m |
| `shiden.gateSplitter` | Overhead | f26–31 overhead | 58 | No shock |
| `shiden.raijinLance` | Raikon's *Raijin Arc* | f28–32 | 58 | Phase 2. Armour f0–26. `shiden.raijinWave` leaves the point on f30 |
| `shiden.stormFurrow` | *Ō-Nagi* into the deck | f19–24 low | 66 | Phase 2. The wave leaves the point on f22 |
| `shiden.forkedBolt` | *Ren-Tsuki*, chest then knee | f18–22, f40–44 low | 68 | Phase 2. Changes height |
| `shiden.skyfall` Skyfall Smash | Wushu *shuāi qiāng*, leaping | f46–50 overhead, the shock f46, both knock down | 100 | From 1.7 to 5 m. He sinks f10–20 with a glint, leaps, and smashes the whole spear flat on the deck 2 m short of where Kage stood. Open for 50 frames |
| `shiden.vaultingPoint` Vaulting Point | A vault over his own planted shaft into *Tsuki* | f42–46 | 88 | Phase 2. From 1.7 to 5.4 m. The butt goes into the deck f10–18, with a glint. Open for 42 frames |
| `shiden.greatWheel` Great Wheel | *Ō-Nagi*, two whole turns | f24–28 mid, f44–48 low, a knockdown | 90 | Clears the space round him. Changes height. Open for 42 frames |

**Where the acrobatics come from** (2026-12-23, searched on the web):

- *Skyfall Smash*: the spear smash of wushu, *shuāi qiāng*, thrown flat on the floor and usually done out of a jump ([Wushu Spear Smash](https://www.flashmavi.com/learn/wushu-spear-smash)), and the Wudang spear form's "Perched Eagle Catches Rabbit", a sudden strike down from above ([Wudang Ziwu Qian](https://neidan.discourse.group/t/wudang-ziwu-qian-the-wudang-spear-form/319)).
- *Great Wheel*: the Hōzōin-ryū, whose cross-bladed spear he carries, is summed up as "thrust like a spear, sweep like a naginata, reap like a sickle" ([Budo Japan](https://budojapan.com/?p=26217)). The first turn sweeps, the second reaps.
- *Vaulting Point*: no spear school in what was found teaches it. It is a stage and game move, asked for by the owner, and built from the jump and the thrust he already had.

Their drawings use the axe pack's run-jump attack and its two 360-degree cuts, the shield pack's jump and the bayonet stab. No source was missing.

| Normal move | Button | Live | Total | Notes |
|---|---|---|---|---|
| `shiden.probe` Probe | P | f12–15 | 31 | At the face. Opens most strings |
| `shiden.centre` Centre Line | S | f18–22 | 42 | |
| `shiden.lunge` Gate Lunge | S + forward | f22–26 | 49 | The same thrust with 1 m of ground |
| `shiden.fang` Twin Fang | K + down or forward | f12–15 low, f26–30 high | 51 | Shin, then throat |
| `shiden.reap` Ankle Reap | S + down | f18–23 low | 54 | A wide sweep. A knockdown |
| `shiden.fell` Felled Banner | P + back or down | f23–27 overhead | 60 | Reaches a Kage who is down |
| `shiden.boot` Out of the Line | K, or P + forward | f12–16 | 38 | Throws him 2 m back |
| `shiden.collar` Collar Point | P + up | f13–17 high | 40 | Over a guard, or a low jump |
| `shiden.rise` Rising Serpent | S + up | f14–20, launches | 52 | Against a jump |
| `shiden.fall` Falling Point | P, K or S in the air | f17–30 overhead | 48 | Phase 2 strings leap into it |

---

## 5. Difficulty ladder (`SubBossTier`)

Sub-boss I is the gentlest and sub-boss IV the hardest, and every rung is harder than the one before on every knob. The JS stats are unchanged; a tier is applied on top of them:

- In each roster's `Def()`: footwork and AI skill.
- In `Boss()`: per-phase attack speed, damage and cooldowns.
- In `Tuning/health.json`: health.

| Knob | Kuroe (I) | Garan (II) | Hisame (III) | Shiden (IV) |
|---|---|---|---|---|
| Walk/run speed (× JS speed) | 1.25 (→ 1.25) | 1.36 (→ 1.25) | 1.3 (→ 1.51) | 1.55 (→ 1.55) |
| Runs in beyond | 3.3 m | 3.0 m | 2.6 m | 2.3 m |
| AI skill (added to the stage level) | −0.08 | 0 | +0.04 | +0.2 |
| Attack speed P1 / P2 | 1.0 / 1.03 | 1.03 / 1.05 | 1.07 / 1.11 | 1.1 / 1.15 |
| Damage P1 / P2 (× JS dmg) | 0.9 / 0.95 (→ 1.04) | 1.0 / 1.07 (→ 1.1) | 1.26 / 1.40 (→ 1.2) | 1.3 / 1.38 (→ 1.21) |
| Ability cooldowns P1 / P2 | ×1.1 / ×0.92 | ×1.0 / ×0.82 | ×0.9 / ×0.74 | ×0.8 / ×0.66 |
| Phase 2 speed-up | ×1.05 | ×1.08 | ×1.1 | ×1.12 |
| Health (JS hp × pacing mul) | 360 × 1.05 = 378 | 395 × 1.0 = 395 | 375 × 1.74 = 652 | 400 × 1.75 = 700 |
| String chance P1 / P2 | 0.4 / 0.62 | 0.5 / 0.72 | 0.62 / 0.8 | 0.74 / 0.89 |
| Beat between links P1 / P2 | 15 / 11 f | 13 / 10 f | 10 / 7 f | 8 / 6 f |

- **Walking faster:** `CharacterDef.groundSpeedMul` scales walk and run only, not dash or jump distance.
- **Running in:** the AI used to approach in 8–16 frame steps, which never reached the 0.42 s run threshold. Beyond `runInBeyond` it now holds forward until it breaks into a run, and stops the moment it is back in its fighting range (`AIInputSource`, `pursue` steps).
- **AI skill:** `AIInputSource.Level` = stage level + skill. It drives reaction time, guard, parry and punish rates, aggression and think rate.

### Act II difficulty (SAN-162)

`StageWorld` reads the chapter id from the stage table for both roads and arena fights.

| Chapter | Road | Sub-boss | Boss |
|---|---|---|---|
| Prologue and Act I | 0.50 | 0.70 | 0.85 |
| Act II (`act2`) | 0.57 | 0.80 | 0.85 |

The Act II road level rounds `0.50 × (0.80 / 0.70)` to two decimal places. The Interlude spar uses 0.50.

`ActTwoSubBossLadder` starts above Shiden (0.90) and ends below Akari (1.20). Campaign AI profiles support levels above 1.0. All six fighters share one tuning. Add each fighter's skill to the stage level. Effective walk/run speed, damage and health also climb after applying the JS base stats.

| Knob | Tsugumi (I) | Sayo (II) | Utsushi (III) | Kasane (IV) |
|---|---|---|---|---|
| Walk/run speed (× JS speed) | 1.56 (→ 1.78) | 1.80 (→ 1.80) | 1.82 (→ 2.00) | 2.02 (→ 2.02) |
| Runs in beyond | 2.2 m | 2.1 m | 2.0 m | 1.9 m |
| AI skill (→ AI level) | +0.20 (→ 1.00) | +0.24 (→ 1.04) | +0.28 (→ 1.08) | +0.32 (→ 1.12) |
| Attack speed P1 / P2 | 1.12 / 1.17 | 1.14 / 1.19 | 1.16 / 1.21 | 1.18 / 1.23 |
| Damage P1 / P2 (× JS dmg) | 1.46 / 1.64 | 1.48 / 1.66 | 1.41 / 1.64 | 1.86 / 2.08 |
| Ability cooldowns P1 / P2 | ×0.72 / ×0.62 | ×0.68 / ×0.58 | ×0.64 / ×0.54 | ×0.60 / ×0.50 |
| Phase 2 speed-up | ×1.14 | ×1.16 | ×1.18 | ×1.20 |
| Health (JS hp × pacing mul) | 380 × 2.40 = 912 | 425 × 2.20 = 935 | 400 × 2.80 = 1120 | 470 × 2.60 = 1222 |
| String chance P1 / P2 | 0.76 / 0.90 | 0.80 / 0.92 | 0.84 / 0.94 | 0.88 / 0.96 |
| Beat between links P1 / P2 | 7 / 5 f | 6 / 4 f | 5 / 3 f | 4 / 2 f |

Each sub-boss ticket applies its named rung to the character, both phases and the ability strings through `SubBossTier`. `CharacterDef.FromJs` reads the health multipliers from `Tuning/health.json`.

The Act II styles put more pressure on a predictable approach without shortening attack tells or the opening after a missed string starter.

- Tsugumi can launch an approaching Kage, cut twice on the way out, or dash in while Courier's Fan cools.
- Sayo meets an approach with Dash Cut and can guard a flurry before drawing her blade.
- Utsushi sweeps repeated attacks and moves back after a knockdown to set up Echo Step.
- Kasane casts Ledger Chain from a distance and answers close pressure with a short guard and a reap.

The explicit EditMode test `AkariDifficultyTests.Act_II_sub_bosses_sit_between_Act_I_and_Akari` compares 16 seeds for each of four scripted play styles. Kage enters each stage with the gear earned from earlier clears. The test averages the [danger scores](akari-fans-combat.md#difficulty) across play styles and checks each Act II sub-boss against the highest Act I sub-boss score and Akari.

## 6. Attack patterns (boss strings)

Each kit's abilities string into follow-ups through `AbilityDef.chain`. The AI takes the first follow-up that is enabled in the current phase, off cooldown and in range, at its rung's chance and beat (§5). Phase 2 moves sit first in each list, so the strings change character when the phase turns.

| Boss | Strings |
|---|---|
| Kuroe | Sumi Barai → Bokuseki / Sumi Nidan · Bokuseki → Thunder Redaction (P2) / Sumi Nidan · Sumi Nidan → Quill Reversal / Hook and Shove / Thunder Redaction (P2) / Sumi Barai · Quill Reversal → Hook and Shove / Margin Stroke (P1) / Bokuseki / Sumi Nidan · Margin Stroke → Hook and Shove / Bokuseki / Sumi Barai · Ink Undertow → Crossed Seal / Quill Reversal · Thunder Redaction → Crossed Seal / Bokuseki · Crossed Seal → Quill Reversal / Sumi Barai |
| Garan | Gedan combo → Hammer Drop / Shiko Stomp / Tsuppari · Hammer Drop → Clinch / Gate Lift / Gedan combo · Gate Lift → Iron Reap / Shiko Stomp / Tsuppari · Iron Reap → Broken Palm / Fault Steps · Tsuppari → Clinch / Storm Fist · Shiko Stomp → Broken Palm / Storm Fist · Storm Fist → Fault Steps / Charge / Gedan combo · Fault Steps → Charge / Hammer Drop · Broken Palm → Charge / Tsuppari. Phase 2: Falling Gate → Tempest / Walking Faults · Tempest → Quake / Falling Gate · Walking Faults → Falling Gate / Tempest · Quake → Walking Faults / Falling Gate |
| Hisame | Rain Gust → Inazuma Step (P2) / Lightning Cut · Lightning Cut → Under the Eaves / Kasumi Mai / Smoke Bomb (P2) · Kasumi Mai → Rain Gust / Inazuma Step (P2) · Smoke Bomb → Lightning Cut / Inazuma Step · Inazuma Step → Rain Scissors / Kasumi Mai / Rain Gust · Rain Scissors → Parting Fan / Kasumi Mai · Kocho → Parting Fan / Kasumi Mai / Lightning Cut · Parting Fan → Rain Lift / Rain Gust / Lightning Cut · Rain Lift → Thunder Fold (P2) / Rain Gust · Thunder Fold → Parting Fan / Inazuma Step |
| Shiden | Maki-Otoshi → Suriage / Vanguard Break · Suriage → Storm Furrow (P2) / Raijin Arc (P2) / Charging Thrust / Maki-Otoshi · Storm Furrow → Gate Splitter / Charging Thrust · Vanguard Break → Maki-Otoshi / Raijin Arc (P2) · Raijin Arc → Charging Thrust / Maki-Otoshi · Charging Thrust → Yielding Point (P1) / Suriage / Maki-Otoshi · Yielding Point → Gate Splitter / Maki-Otoshi / Charging Thrust · Gate Splitter → Forked Bolt (P2) / Suriage · Forked Bolt → Gate Splitter / Raijin Arc · Skyfall → Great Wheel / Maki-Otoshi · Vaulting Point (P2) → Great Wheel / Skyfall / Gate Splitter · Great Wheel → Vaulting Point (P2) / Skyfall / Yielding Point (P1) |

**Chest to chest** (`CloseQuarters.cs` and `CloseQuarters.Strings.cs`; frames and damage in [foe-move-sets.md](foe-move-sets.md#chest-to-chest)). Within 1.1 m the AI takes any close-range attack that is ready after an ability that connected, and only then the list:

| Boss | Strings |
|---|---|
| Kuroe | Stamp and Seal → Hook and Shove / Final Notice / Quill Reversal · Short Strokes → Strike Out / Stamp and Seal / Sumi Barai · Hook and Shove → Final Notice / Strike Out / Quill Reversal · Strike Out → Red Line (P2) / Stamp and Seal / Sumi Barai · Final Notice → Margin Stroke (P1) / Quill Reversal / Hook and Shove · Red Line → Hook and Shove / Quill Reversal · Turned Page (answer) → Strike Out / Hook and Shove / Sumi Nidan |
| Garan | Grindstone → Collar Tie / Threshing Floor / Tsuppari · Threshing Floor → Twin Gates / Grindstone / Gate Lift · Twin Gates → Collar Tie / Pestle and Mortar / Hammer Drop · Pestle and Mortar → Twin Gates / Iron Reap / Gate Lift · Collar Tie → his clinch on contact, else Pestle and Mortar / Gedan combo · Horn Toll (answer) → Twin Gates / Pestle and Mortar / Gate Lift. Phase 2: Butcher's Block → Reap and Ram / Horn Ram / Quake · Horn Ram → Hilt and Storm / Butcher's Block / Tempest · Reap and Ram → Horns and Gate / Hilt and Storm / Walking Faults · Hilt and Storm → Horns and Gate / Reap and Ram / Tempest · Horns and Gate → Reap and Ram / Butcher's Block / Quake · Toll Gate (answer) → Hilt and Storm / Horn Ram / Tempest |
| Hisame | Patter → Eddy / Gutter and Eaves / Parting Fan · Under the Eaves → Flash Flood / Patter / Gutter and Eaves · Gutter and Eaves → Under the Eaves / Flash Flood / Rain Lift · Flash Flood → Cloudburst (P2) / Eddy / Parting Fan · Eddy → Gutter and Eaves / Patter / Rain Lift · Cloudburst → Under the Eaves / Eddy / Inazuma Step · Passing Shower (answer) → Eddy / Flash Flood / Rain Lift |
| Shiden | Short Drill → Boot Drill / Hobnail / Yielding Point (P1) · Hobnail → Breach / Ferrule and Reap / Maki-Otoshi · Breach → Maki-Otoshi / Ferrule and Reap / Gate Splitter · Ferrule and Reap → Last Drill (P2) / Boot Drill / Maki-Otoshi · Boot Drill → Yielding Point (P1) / Storm Furrow (P2) / Gate Splitter / Breach · Last Drill → Ferrule and Reap / Forked Bolt / Suriage · Turned Haft (answer) → Breach / Ferrule and Reap / Suriage |
