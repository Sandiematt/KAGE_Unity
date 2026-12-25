# Weapon styles and rage arts

> **2026-12-25 (SAN-261):** every weapon has effects of its own now ([What each weapon looks like](#what-each-weapon-looks-like)), and the two Legendary weapons have a rage art again ([The rage arts](#the-rage-arts)). The arts of the other weapons were removed on 2026-12-22 (SAN-172) and stay removed. The old arts and their effects are kept below as history: the code they name is gone.

Each shop weapon now fights its own way and has its own rage art. The owner's brief (2026-11-23): "each weapon should have unique combat styles, attacking patterns ... I should feel the difference between the combat in each weapon", a rage art per weapon "with VFX" and its name on the screen, and Shizuka's art reworked: "he will sheathe the sword ... then he cuts, then moves past him, and then the person falls down."

The second round (same day): "Iwakudaki is not designed yet: design it; Earthsplitter is its rage art: it should hit the opponent and crack the ground, and the entire screen should break like glass after the opponent has been killed, a big animation when triggered"; "make Hell Splitter a little fancier with more VFX"; "the hammer is not displayed properly: there is a gap in the weapon"; and the tiers: "a basic katana with no design as the common and starting weapon; there is only one common, then rare starts with Kagetsu, then epic, and the last two legendary with a rainbow gradient; design the legendary weapons' VFX accordingly".

Code: `Combat/Styles/` (`WeaponStyle`, `WeaponStyles`, `ShizukaMoves`, `HammerMoves`, `YamigamaMoves`), `Combat/Fighter.Style.cs`, `Combat/RageArts/`, `VFX/Weapons/` (`WeaponFx` and one class for each weapon), `VFX/WeaponLook.cs`, `VFX/WeaponCues.cs`, `UI/Hud.RageArt.cs`, `UI/Hud.RageCue.cs`, `UI/Hud.Shatter.cs`; the tiers and the plain starter in `Rules/GameRules.Gear.cs` and `Rules/JsTables.Lookup.cs`. Tests: `WeaponStyleTests`, `WeaponTierTests`, `WeaponDrawingTests`, `WeaponCounterTests` (EditMode); `WeaponStyleFightTests` (PlayMode). The tests of the old arts went with them.

## The tiers

| Tier | Weapons | Notes |
| --- | --- | --- |
| Common | **Mumei** (無銘, "unsigned") | the plain starting katana, the only common: free, owned by every save, Kagetsu's steel numbers (x1), no style trait |
| Rare | Kagetsu (now sold, 300), Tsubame | |
| Epic | Shizuka, Onikiri, Mizuchi, Yari | |
| Legendary | Yamigama, Iwakudaki | the rainbow tier line in the Armory (the legendary helmets' treatment); prismatic sparks on their landed blows |

The JS tables are never edited: Mumei is a Unity row (`JsTables.UnityWeapons`, found by `JsTables.Weapon` like any row, walked through `JsTables.AllWeapons`), and the tiers and Kagetsu's price are a Unity layer (`GameRules.WeaponTiers`, `WeaponPrices`), as the legendary helmets are. A new save starts with Mumei (`GameRules.StarterWeaponId`); an older save keeps its Kagetsu and is given Mumei on load. The catalog's reference Kage (`CharacterCatalog`) still holds Kagetsu, the katana family's x1 weapon, so every fight test, the baseline replay and the dev arena are unchanged. In fights Mumei is Kage's own plain base katana; the Armory images (`ui_w_mumei`, `big_w_mumei`, `icon_w_mumei`) were drawn for Unity in the shop renders' flat style.

## The attack pattern system

A weapon's family (ADR-0006) still owns its moves, grip, blade and drawing. On top of it, a **weapon style** (`WeaponStyle`, one per shop weapon in `WeaponStyles`) owns the feel. It is small on purpose: every field is neutral at its default, a weapon with no style (every foe weapon, Raikon's tachi, bare hands) fights exactly as its family, and every rule a style adds is read in one file, `Fighter.Style.cs`. Only the player's own equipped weapon takes its style (`Fighter.EquipWeapon`): a foe with no weapon of its own is handed its family's reference weapon (a Footman's "kagetsu") and must keep fighting exactly as its family does.

| Part | Fields | What it changes |
| --- | --- | --- |
| Tremor | `quakes`, `quakeRadius`, `quakeStun` | a move's impact frame shakes the floor: grounded foes near it are stunned, guarding or not (a jump clears it) |
| Tier | `legendary` | prismatic sparks on landed blows and dashes |
| Footwork | `moveMul`, `dashMul`, `footwork`, `heavyStep` | walk, run and dash speed; the dash's trail; thudding footfalls and landings |
| Tempo | `tempoPerHit`, `tempoMax`, `tempoHoldFrames`, `dashCancelOnHit` | momentum: landed blows speed up the next ones; a landed cut dash-cancels |
| Blows | `damageMul`, `postureMul`, `armouredSwings`, `guardCrush*`, `tip*`/`inner*`, `hook*` | weight, posture, armour, chip through a guard, the sweet spot, the hook mark |
| Defence | `riposteFrames`, `riposte` | after a guard or a parry, the Weapon button plays the Iai Counter, out of blockstun too |
| The scabbard | `echoes`, `echoDelay`, `MoveDef.sheathFrom/To` | the blade goes home; a silent cut opens on the foe a beat later |
| Buttons | `buildMoves` | a move set that plays some buttons differently over the family's (Shizuka) |
| Colours | `look` | the palette of the weapon's trail and strikes (Yari, Yamigama, Iwakudaki); null keeps Kage's own |
| Parry | `parryPosture`, `parryPush`, `parryStagger`, `parryTempo`, `parryRelock` | what a parry earns in this weapon's hands ([combat-nine-sols.md](combat-nine-sols.md)) |

Each weapon gets one or two traits, chosen so no two weapons win the same way (`WeaponStyleTests.No_two_weapons_win_the_same_way`).

> **2026-12-23:** the moves below are timed, posed and stepped from their drawings now, and each weapon earns something of its own from a parry: [combat-nine-sols.md](combat-nine-sols.md) has the frames. Where a frame number here differs, that note and the code are right.

## The six weapons

| Weapon | Style | How it wins | Traits (numbers) |
| --- | --- | --- | --- |
| **Kagetsu** (katana) | Kenjutsu | The balanced reference: the full katana kit, and a reactive answer. Guard or parry, then strike. | Iai Counter for 45 frames after a guard or parry (the JS 0.75 s); a lunging cut out of waki that lands on frame 3, 13 damage, always critical, invulnerable on its first frames, cancels blockstun. Footwork crimson. Every other number is Kagetsu's old one, so the baseline replay still holds while Kage doesn't guard. |
| **Shizuka** (katana) | Iaijutsu | Burst and stillness. The Weapon button is four draws from the scabbard: Nukitsuke (one-handed, lands on frame 4, the quickest first blow), Kiriage (rising, lifts), Tsuki (two thrusts), Noto (a wide draw, then the blade slides home). Sheathing ends the string; if the Noto landed, the silent cut opens 18 frames (0.3 s) after the click, unblockable, 12 damage, knockdown. | Its own Iai Counter (lands on frame 2, 14 damage, critical) that sheathes at once and leaves a 6-damage silent cut. Every other button is the katana's. Shizuka now wears a saya at the left hip; the hilt shows at its mouth while the blade is home. Footwork violet. |
| **Tsubame** (twin blades) | Twin Storm | Volume and speed. The fastest feet; momentum builds with every landed blow. | Walk and run × 1.12, dash × 1.15; +6 % playback per landed blow up to +36 %, held 50 frames, then drains; a landed blade blow can dash-cancel the rest of the move; posture × 0.75 (many light blows). Footwork lightning. |
| **Onikiri** (cleaver) | Oni Cleaver | Commitment. Slow feet and heavy steps, but nothing light stops a swing, and a guard is no shelter. | Walk and run × 0.84, dash × 0.85; every Weapon swing is armoured against light blows from its first frame to its last blow; a guarded blade blow chips 25 % of its damage through and shoves the guard back × 1.7; posture × 1.35; footfalls and landings thud. Footwork flame. |
| **Yari** (槍, glaive) | Sun Wheel | Weapon three times chains Dawn Arc, Returning Light and the two hits of Sun Wheel. Dash + Weapon or Punch opens with Sunbeam and can link directly to Sun Wheel. | Down + Weapon sweeps low, Up + Weapon launches, Forward + Weapon brings Daybreak down. Back + Weapon keeps the spear counter. Golden sparks trail each dash. |
| **Mizuchi** (spear) | Tide Spear | Spacing. The outer third of the reach is the sweet spot; a foe inside the shaft takes less. | Tip (outer 34 % of the blade line): × 1.35 damage, × 1.45 push, a "TIP" splash; inner 30 %: × 0.8 damage. Walk and run × 0.96. Footwork water. |
| **Yamigama** (chain sickle, legendary) | Reaper Chain | Hook and reap. A blade blow marks the foe; the next one spends the mark. | The mark lasts 90 frames ("HOOKED"); the blow that spends it deals × 1.4 and drags the foe in instead of knocking it away ("REAP"). Footwork shadow; prismatic sparks. Three moves of its own since 2026-12-25 ([legendary-arts.md](legendary-arts.md#yamigama)). |
| **Iwakudaki** (war hammer, legendary) | Earthbreaker | The slowest and the heaviest. The Weapon button is the hammer's own two-blow string: **Rock Smash** (raised high and held, down into the floor in front, armoured, 30; the head splits the ground and a fissure races 4 m along the floor, a low blow) then **Rising Break** (from low behind up through the foe, 24, throws it). Every smash shakes the floor. | The tremor: the Rock Smash and the cleaver's Ground Slam (Down + Weapon) stun every grounded foe within 2.4 m for 22 frames ("QUAKE"), guarding or not; walk and run × 0.78, dash × 0.8, heavy steps, posture × 1.5. It still fights with the cleaver family underneath (no hammer family yet, ADR-0006). Footwork earth (dust, thrown rock, gold); prismatic sparks. Three moves of its own since 2026-12-25 ([legendary-arts.md](legendary-arts.md#iwakudaki)). |
| **Raikō no Tachi** (heavy tachi) | Thunder Poise | Few cuts, all heavy. Turn a blow aside, then break the guard with one stroke. | A parry takes × 1.25 posture and holds the foe 8 frames longer; walk and run × 0.94, dash × 0.95. The cuts are the family's, with the most posture of any (× 2.2 to 3.0). |
| **Mumei** (katana, common) | Plain Steel | The starter: the katana set exactly, nothing added. | none |

## What Kage does with any of them (2026-12-24)

Three kicks are the same with every weapon, drawn with that weapon in his hand: the **Compass Heel** (Up + Kick), the **Returning Heel** (Kick again) and the **Turning Side Kick** (out of a
forward dash, Kick). The last sends the foe flying, and the Weapon button after it is the weapon's own way of going after it: Falling Star with a katana, Dragon Piercer with Mizuchi and the
Yari, the Lunging Meat-Hook Cleave with Onikiri and Iwakudaki, Lightning Thrust with the tachi, Swallow Pass with Tsubame and Iron Whip Lash with Yamigama. The katanas and the bare fists share
four blows of the hands besides, and the katanas have six cuts of their own. The table is in [combat-flow.md](combat-flow.md) ("Kage's own techniques").

The side kick also ends the kick string each of them had: Kick, Kick with the spears, the cleaver, the hammer and the tachi, and a third Kick with the twin blades and the chain sickle.

## What each weapon looks like

Since 2026-12-25 every weapon draws its own swings, contacts, parry, dash and finisher: one class in `VFX/Weapons/<Name>Fx.cs`, one brief in `docs/weapon-vfx`. A weapon is told by its shapes, its rhythm and its motion, not by its colour.

| Weapon | Its effects in short | Brief |
| --- | --- | --- |
| Bare hands | **Air pressure.** A blow is a cone of bowed plates of air, a kick a crescent of the same, a parry a clap. No colour: bone white, grey and ink. All over in 9 frames after a light blow and 17 after a heavy one. | [fists.md](weapon-vfx/fists.md) |
| Mumei | **One brush stroke.** The point writes a line of ink along its way, and a blow of fist or boot presses a fat dot. Nothing glows. The line splits into hairs and is lifted off. | [mumei.md](weapon-vfx/mumei.md) |
| Kagetsu | **A crimson moon.** A cut is a crescent of red paint in black ink. A fuller blow shows more of the moon, and the full one stands only behind the Iai Counter and the last cut of the finisher. It narrows into hairs of ink, and embers go out above it. | [kagetsu.md](weapon-vfx/kagetsu.md) |
| Tsubame | **Lightning that is struck, not swung.** A cut is a thin jagged bolt that stands still, jumps to a new path every two or three frames and breaks into splinters. After a heavy blow a torn blue shade of him hangs behind it. The bolts fork more as the momentum grows. | [tsubame.md](weapon-vfx/tsubame.md) |
| Shizuka | **Silence, then one line.** A straight violet hair stands in the air for three frames. Petals hang without moving while the blade goes home. Then the cuts open as thin slits, and the petals drop. | [shizuka.md](weapon-vfx/shizuka.md) |
| Onikiri | **Hot iron.** A swing is a thick slab that breaks into blocks of slag. The deck splits and cools from white to charcoal. Only a heavy blow that lands sends ember tusks up out of the ground. | [onikiri.md](weapon-vfx/onikiri.md) |
| Mizuchi | **Water under pressure.** A thrust is a jet, a sweep a ribbon with claws of foam. The sweet spot raises a crown of water, and the dragon comes only with Dragon Piercer and the end of the finisher. Everything falls and lies flat on the deck. | [mizuchi.md](weapon-vfx/mizuchi.md) |
| Yari | **The wheel of the sun.** The point draws a braided golden cord, and a spoke lights at every 30 degrees: 3 for a light blow, 7 for a heavy one, 12 for the whole wheel. It frays and its flames fly off. | [nichirin.md](weapon-vfx/nichirin.md) |
| Yamigama | **Everything closes inwards.** Black crescents, lit on the cutting edge, draw in as they go. The hook mark is the left half of a black sun on the foe, and the reap brings the right half home. | [yamigama.md](weapon-vfx/yamigama.md) |
| Iwakudaki | **Stone first, light second.** Six-sided columns lean with the blow, plates of the deck stand on edge, and dust lies low. The gold is only inside the cracks. | [iwakudaki.md](weapon-vfx/iwakudaki.md) |

How it works:

- The fight calls the hooks of `WeaponFx`: the start and end of a move, each swing and each live frame of it, a hit, a guarded blow, a parry, a trait, a dash, a step, the blows of a finisher. A hook that says no leaves the shared effect in place.
- The hooks only draw. Damage, sounds, hit-stop, shake and numbers are the fight's.
- Effects hang on the drawing: the drawn grip and point of the weapon, his drawn hands and feet. Not on the hidden skeleton.
- A move that is broken off takes what it has in the air with it within 8 frames.
- Nothing dresses or darkens the stage before a blow lands.
- **Accents** (`WeaponAccents`) are small Effekseer effects over some of these. Eleven are built: two each for bare hands, Kagetsu, the Yari, Onikiri and Tsubame, and one for Mumei. The other four weapons have none. They play only in Play mode, and every effect is whole without them. The recipes are in `vfx/src`, the built files in `Art/WeaponFx`. `KageEditor.WeaponAccentBuilder.Build` writes the list the game reads, `Resources/WeaponAccents.asset`. Run it again after a change of the files.

Pictures of the game with every weapon are in the [review pictures](../Screenshots/review/kage-gear/README.md). Nobody has played with any of it yet.

## The rage arts

Special + Down with a full Rage bar, on the ground, with a foe, and with a Legendary weapon whole in his hands. With any other weapon the press throws a kunai. Beats, frames and damage are in [legendary-arts.md](legendary-arts.md), the look in the briefs above.

| Weapon | Art | Word | What happens |
| --- | --- | --- | --- |
| Yamigama | Reaper's Requiem 闇鎌 | REQUIEM | 5.6 s. Three shadows of his rise out of ink round the foe. His chain and theirs bind it. On three commands of his hand a shadow goes through it, and each leaves a crescent in the air. He leaps, and two giant scythes shut through the foe as he comes down. 35 damage |
| Iwakudaki | Earthsplitter 岩砕 | EARTHSPLITTER | 6 s. He lifts the hammer slowly, and slabs of basalt come up off the deck. The first slam cracks the ground and the screen, and two waves run out along the deck. He whirls the hammer once and brings down the second slam. If that kills, the whole screen shatters like glass. 42 damage |

What both share (`Combat/RageArts/`):

- **The world is held** from the first frame to the finisher. Nothing touches Kage meanwhile.
- **The blows can't be blocked or parried.** The ones before the finisher leave a foe its last point, so the knock-out always comes with the word.
- **A sub-boss or a boss reads it.** It turns the art aside unless it is reeling, thrown up, on the floor or committed to an attack. The Rage is spent, and Kage reels for 48 frames (`rageArtCounter.json`). While his bar is full, a gold 怒 mark over the boss shows that it is open. Every other foe takes the art wherever it stands.
- **On the screen**: RAGE READY on the full bar, a band with the name as the art begins, and the word with the finisher.
- **A scene of its own** opens behind the fighters with the first landed blow and is gone after the last (`Stage/ArtScenes/`). This is the one place where something large stands behind a fight.
- A boss's phase that comes due during an art waits until the art is over.

Each has one clip of its own, `ReaperRequiem` and `Earthsplitter`, that shows him from the first frame to the last. Both were photographed in the game, once with a foe that lives and once with one that dies of it. Nobody has played either.

## History: the rage arts of 2026-11-23

Removed on 2026-12-22 (SAN-172). The arts below, their code and their effects are gone. The two of today are described above.

Special + Down with full Rage, on the ground (ADR-0004). Every art except Thousand Shadows follows Crimson Moon's rules (ADR-0002): the world is held at scale 0 with Kage exempt from the first frame to the finisher, a cut-in band slides across with the art's name and kanji, the arena takes the art's deep colour (`Hud.ArtGrade`), the camera closes in through the rig's override, every blow is unblockable and lands only on the foe the art started on (the floor arts' blows also catch foes standing in them), and **the finisher's word is slammed onto the screen** (`Hud.ArtStamp`: the word in the brush font, the kanji large behind it, the art's name under it). Bare hands and the heavy tachi keep Thousand Shadows. With no foe (the training bag) the press is spent and the art announced, as before.

**The bosses read it** (`Fighter.RageArtCounter.cs`, `rageArtCounter.json`): against a sub-boss or Raikon every art has to be timed. It plays only when the boss is open as Kage starts it: reeling (a blow's hit-stun, a parry's stagger, a broken guard), thrown up by a blow, on the floor, or committed to an attack (wind-up to recovery). A boss in neutral, guarding, rolling or getting up, on invulnerable frames, or in a counter stance that catches Kage from the front turns it aside: the Rage is spent, no freeze or cut-in, Kage lunges in and reels 48 frames with no early way out, "RAGE COUNTERED" over him in PARRIED's red brush (`callout_rage_countered`, painted by `Tools/callout_art/make_rage_countered.py`), and the boss answers (its stance's own move, or its AI's answer to a parry). Every other foe takes the art wherever it stands. **The cue:** while Kage's Rage is full (and he is on his feet, not reeling) and the boss he targets is open, a small gold 怒 diamond (the RAGE READY pill's colours, a crimson beat behind it, a chevron pointing down) floats over the boss's head: press now. It pops in at each opening, breathes while it lasts and fades out when it closes (`Hud.RageCue.cs`, `HudRageCue.cs`, `HudReader.RageCue`).

| Weapon | Art | Word | Beats (frames at 60 fps) |
| --- | --- | --- | --- |
| Kagetsu | Crimson Moon 紅月 | MOONFALL | unchanged (SAN-82); now also the grade and the word |
| Shizuka | Silent Moon 静月 | SILENCE | f0–14 sheathe (click, a ring of silence), f14–44 stillness in the iai crouch, petals hang; **f44 the draw**: Kage is past the foe on its far side, back turned, one long violet line left across, afterimages along it; f56–81 eight thin cuts bloom on the foe, which doesn't move; f84 chiburi, f92–108 the blade slides home, click; **f112 the fall**: every cut opens at once, a violet cross, the foe falls where it stands; f140 drawn again |
| Tsubame | Thousand Swallows 雷燕 | RAIJIN | f0–30 lightning crawls between the fangs; f30–68 eight strikes from eight spots round the foe (floor, air, behind), a bolt through it each time, an afterimage left at each; f74 Kage steps out behind; **f87** every afterimage strikes at once, a lightning X |
| Onikiri | Hell Splitter 鬼斬 | HELL SPLIT | f0–30 the demon aura: a ring of hell runes under Kage, fire wound round him in a helix, two horns of flame over his head, heat rings off the floor, the floor cracking red; f30 the leap in a trail of fire, f47 the fall behind a giant flaming crescent; **the landing** splits the floor: a dome of fire bursts off it, molten droplets and rock are thrown up, fire runs out along the fissures both ways; 7, 16 and 24 frames later lava pillars erupt at 1.3, 2.6 and 3.9 m each way, each throwing rock; embers rise off the burning floor |
| Yari | Heavenly Wheel 天輪 | TENRIN | Kage plants his feet at f34 and spins Yari through six full turns. The tip draws the first arc. The rim grows with each revolution as light crosses twelve spokes in step with the blade. Forward passes at f54, f72, f88, f102 and f124 lift the foe until the wheel surrounds them. On the sixth turn the wheel drops at f148 and slams into the ground at f160. A column of gold erupts through the hub, throwing up stone and sending shock waves across the cracked floor. |
| Mizuchi | Rising Water Dragon 水龍 | MIZUCHI | f0–36 rain, the floor floods, water drawn into the spear; f36 the dragon bursts from the spear, f53 it reaches the foe and coils round it twice (five blows), lifting it; f87–108 it climbs high with the foe and dives; **f108** the tidal crash slams the foe into the floor |
| Yamigama | Reaper's Requiem 闇鎌 (legendary) | REQUIEM | f0–36 the dark closes in, eyes open in it, three shadow clones rise out of the floor round the foe; f36 chains from Kage and the clones bind it; f51, f60, f69 each clone passes through it and leaves a scythe crescent; f78 the clones fall to ash, Kage leaps; **f96** two enormous scythe crescents carve down through the foe |
| Iwakudaki | Earthsplitter 地裂 (legendary) | EARTHSPLITTER | **the trigger**: a prism ring bursts off Kage, a gold rune circle lights under him, rocks float up off the floor across the arena, shafts of light rise out of the ground; f0–40 the ground shudders and gold gathers into the hammer head; f40 the leap, f58 the plunge; **the smash** (the landing) comes down on the foe: the ground cracks open in a gold web, the rocks are flung away, the first wave races out, **the screen cracks like glass** round the impact (a jagged star of cracks that glints and fades in 0.8 s: the warning); +16 and +32 two wider golden waves strike every grounded foe; **+46** a second smash, the last wave throws the foe and stuns every grounded foe on the stage. **If a blow of the art kills the foe, the whole screen shatters like glass** a beat later: the frame (HUD and all) is captured, the web races over all of it in 0.14 s (kinked spokes, bowed rings broken off further out: small shards at the impact, large ones at the edges), the frame shivers with the cracks lit, and at 0.42 s it breaks with a shake: the shards burst out from the impact and fall away, turning and tumbling, their edges catching the light when they turn edge-on, black behind them giving way to the fight |

Damage per art is the JS art's, scaled by the weapon like every rage art: Silent Moon 4 + 8 × 2 + 16, Thousand Swallows 8 × 3 + 14, Hell Splitter 22 (+ 5 a pillar), Water Dragon 6 + 5 × 3 + 16, Reaper's Requiem 4 + 3 × 5 + 16, Earthsplitter 18 + 5 + 5 + 14 (and 10 / 5 / 12 on every other grounded foe the waves catch).

## History: the VFX briefs of the old arts

The effects are procedural, in `Vfx.RageArts.cs`, built on the effekseer-vfx skill's craft rules the way `Vfx.cs` and the Raikon effects are (`docs/raikon-ascendant-vfx.md`): a time structure (anticipation, a 2–5 frame contact, a body that changes shape, secondary motion, dissipation), value layering (a white-hot core, a saturated body, a dark rim or residue in alpha blend), eased travel, and elements that differ in shape, motion and rhythm, not colour. Only the finisher of each art gets an impact flash.

| Element (art) | Core / body / dark | Shape read first | Motion and rhythm | Secondary and residue | Avoid |
| --- | --- | --- | --- | --- | --- |
| Violet (Silent Moon) | `#f0e6ff` / `#a46bff` / `#12052a` | one long thin line (well over 40:1) and thin lens cuts | stillness, then one instant; cuts open from the centre to the tips in 20 % of their life, then thin | petals that hang and fall only after the finisher; ink-violet residue under the line | a glowing blob; anything moving during the stillness |
| Lightning (Thousand Swallows) | `#e6f9ff` / `#38c8ff` / `#021626` | jagged bolts through the foe | does not travel; re-struck, a strike every 5 frames | afterimages that hold, then fade one by one; sparks | a straight line; bolts that slide |
| Hell fire (Hell Splitter) | `#ffd2a0` / `#ff3a1c` / `#2a0500` | the floor splitting, columns | heavy, ground-up; cracks grow out fast then cool from white to red to dark; pillars rise, hold, collapse | rock (dark) and embers thrown up, dark smoke rolling over, dust | fire that only scales and fades |
| Water (Water Dragon) | `#d4f1ff` / `#2f9dff` / `#001428` | a dragon: a tapered ribbon body with a dark rim, a light belly band, fins, a horned head | a scripted flight: launch, two coils, rise, dive | droplets under gravity, spray shed off the body, rain at a constant speed, a sheet on the floor, a tidal column and rings at the crash | a body that disappears before the crash |
| Shadow (Reaper's Requiem) | `#f0c8ff` / `#9a3cff` / `#06020c` | alpha-black scythe crescents with a lit edge; shadow clones | long draw-in (the dark, the clones rising) and one release | ash where the clones fall, chains, eyes, inward motes on a reap | black in additive (draws nothing); a clean full ring |
| Earth (Earthsplitter) | `#fff1bf` / `#ffb51f` / `#1e1200` | matter first: rock, dust, cracks; the gold is the light in the cracks, the runes and the rays | heavy and ground-up: a long rising build (rocks, rays, tremor), then three waves that widen | rocks flung and bouncing, dust rolling out along the floor, crack glow cooling, the glass web, the shards under gravity | a gold blob; waves that are only rings (each has a band of light, rock and dust) |
| Prism (the legendary tier) | the hue wheel | an accent only: sparks and a ring at the opening and the finisher, the rainbow name and word | follows the element it decorates | none of its own | a rainbow body: the element keeps its own colour |

The weapon styles add smaller cues with the same palettes: each dash leaves its weapon's trail (crimson embers, cyan bolts and afterimages, violet motes, rising flame, kicked-up water, dark puffs), the spear's "TIP" splash, the chain's hook mark and reap burst, the cleaver's guard-crush sparks, the katanas' glint while the Iai Counter is ready, and Shizuka's silent cut.

## History: Mizuchi's water dragon

The model is still used: the dragon of Dragon Piercer and of the finisher has its head (`Resources/Kage/Weapons/Mizuchi.fbx`, drawn by `VFX/Weapons/Vfx.MizuchiDragon.cs`).

The spear launches a horned Tripo head. The attack supplies the position and depth of each turn on the combat clock. `Vfx.Mizuchi.cs` draws the near and far sections separately so each coil passes behind the opponent. The water shader measures distance along the curve to keep the fins and foam at the same scale during the dive. The head dissolves first on impact, then the trail drains toward the floor.

The source is Tripo Studio model `01a2994b-ff76-71e2-b302-06aa01faad93` (HD v3.1, untextured, STL export `01a2994c-43f7-702e-8a28-5727322abc05`). The game uses `Resources/Kage/Weapons/Mizuchi.fbx` with 17,534 triangles. The neck is the pivot, +X points toward the muzzle, and +Y points toward the horns. The eye markings in `MizuchiHead.shader` use this mesh's local coordinates. Check them if replacing the model.

## History: Yari's thread and Iwakudaki's basalt

Both models are still used. The braid is the rim of the Yari's halo (`Resources/Kage/Weapons/YariThread.fbx`), and the stone is what Iwakudaki breaks off (`Resources/Kage/IwakudakiBasalt.fbx`).

**Heavenly Wheel** uses a single braided cord from Tripo Studio model `01a2995a-da7b-7899-b18d-bb505f6b6c24`. In `YariThread.fbx` the braid runs along local X from 0 to 1 with a radius of about 0.052. `TenrinVfx` supplies the blade path and each half-turn of the binding to `YariSilk.shader`. The shader bends the same mesh along each path. The front and rear turns draw on opposite sides of the fighter. Keep the shader's 37 samples in sync with the blade wake length.

**Earthsplitter** uses Tripo Studio model `01a29959-ee7a-7405-b144-618e7940ee7f`. The centred, chipped stone in `Resources/Kage/IwakudakiBasalt.fbx` tumbles during the windup and stretches into the columns on the final blow. The hammer also throws smaller pieces on direct hits and ground impacts. `IwakudakiStone.shader` anchors the gold veins in model space so they turn with each fragment.

## History: review images of the old arts

`RageArtScreenshots` (PlayMode, needs a GPU: `-testFilter RageArtScreenshots` without `-nographics`) renders an eight-tile sheet per art into `Screenshots/review/weapon-arts/` (`silent_moon_sheet.png`, `thousand_swallows_sheet.png`, `hell_splitter_sheet.png`, `water_dragon_sheet.png`, `reapers_requiem_sheet.png`, and `tiles/`); Crimson Moon's and Thousand Shadows' (now with bare hands) stay in `Screenshots/review/SAN-82/`. The second round adds `earthsplitter_sheet.png`, `earthsplitter_kill_sheet.png` (a foe it kills: the shatter) and `look_iwakudaki.png`, `look_iwakudaki_raised.png`, `look_mumei.png`, `look_kagetsu.png` (close-ups of the weapons in Kage's hands). One round of fixes came from looking at them: a held foe no longer stays white (it can't fade a hit flash while the world is held, so it takes a faint tint of the art), the finisher's flash and rings are smaller, the word sits above the fighters, the lava and water columns keep their colour, and the water dragon carries the foe up instead of dropping it into a fall. The HUD now steps by the fixed capture time when one is set (`Hud.UiDeltaTime`: `Time.unscaledDeltaTime` ignores `Time.captureDeltaTime`), so the cut-in band, the stamp and the glass run at their real length in the sheets; the game never sets a capture time, so nothing changes there. The second round's fixes from the sheets:

- **The hammer's gap** (the owner's screenshot): a corner of Iwakudaki's head came out NaN (`Mathf.Sin(PI)` is a hair below zero in float, and a negative to the power 1.6 is NaN), and the broken polygon left a wedge of the head undrawn. Clamped at 0 (`CleaverVisual`, and the same expression in `Vfx.Lightning`). `WeaponDrawingTests` (EditMode) checks every shop weapon's drawing on Kage's rig is whole: finite vertices, and the main shapes' triangles cover exactly their outline's area.
- **The glass drew nothing**: its crack and shard graphics are classes nested in `Hud`, so Unity had no script asset to read `Graphic`'s `[RequireComponent(typeof(CanvasRenderer))]` from, and without a `CanvasRenderer` a graphic draws nothing, silently. They are created with one now. `GlassScreenTests` (PlayMode, needs a GPU, `-testFilter GlassScreenTests`) checks the crack lights the screen and the shatter carries the captured frame and is gone after.
- The smash's crack covered the whole screen as a regular yellow web for the rest of the art; it is a local, jagged star now, gone in 0.8 s, and the full web is the kill's.

## Not verified in November

- **Independent review remains open.** The original harness sheets used a plain backdrop. The Mizuchi, Yari and Iwakudaki redesigns were reviewed in Unity's shrine arena, including mirrored casts for Mizuchi and Yari.
- **PlayMode coverage is partial.** The redesigns passed the weapon rage art, spear, cleaver, weapon style, overhaul and Nichirin fight and wheel tests. The original review ran `RageArtScreenshots` and `GlassScreenTests`. These runs did not cover `RageArtCrimsonMoonTests` or `RageArtThousandShadowsTests`.
- **The shatter in the game** is captured differently from the sheets: `ScreenCapture.CaptureScreenshotIntoRenderTexture` at the end of the frame (the HUD there is a screen overlay), flipped where `SystemInfo.graphicsUVStartsAtTop`. The sheets take the camera's texture instead. The in-game path has not been seen.
- **EditMode**: 925 tests, 916 pass, 1 skipped; the 8 that fail already failed on the commit before this work (Raikon's Ascendant tests, a stage trophy, the pacing damage hash, a foe's ability slots, a rope sag tolerance), checked by running them on a clean checkout.
- **Feel numbers are first guesses** (speeds, momentum, armour, sweet spot, hook, the arts' frames): they want the owner's playtest.
- **The baseline replay** (Kagetsu at level 1) should be unchanged: Kagetsu's only new rule fires after Kage guards or parries. If a recorded scenario has Kage guard and then press Weapon within 45 frames, it changes there.

## Back + Weapon counters (2026-11-27)

Every weapon now has a counter stance on Back + Weapon, as the katana's Mirror Guard always had. The stance catches a blow in frames 4-24; the blow is turned aside (the attacker reels as from a parry) and the weapon's riposte plays at once: fast, untouchable through its first frames, unblockable.

| Weapon (family) | Stance | Riposte |
|---|---|---|
| Kagetsu, Mumei, Shizuka (katana) | Mirror Guard | Kage Counter (teleports behind the attacker) |
| Mizuchi (spear) and Yari (glaive) | Tide Turn (`spear.counterGuard`) | Tide Riposte, a sliding thrust (`spear.counterThrust`, 12) |
| Yamigama (chain sickle) | Reaper's Snare (`chain.counterGuard`) | Reaper's Reply, a reaping cut (`chain.counterReap`, 11) |
| Onikiri (cleaver) | Oni Wall (`cleaver.counterGuard`) | Oni Rebuke, a diagonal hack (`cleaver.counterHack`, 14) |
| Iwakudaki (hammer) | Anvil Guard (`iwakudaki.counterGuard`) | Anvil Rebound, a chopping slam (`iwakudaki.counterSmash`, 15) |

What Back + Weapon did before stays for the legacy (unprofiled) AI only: the spear's Raised Guard, the chain's Cyclone Chain Arc, the cleaver's sweep, the hammer's Rising Anvil (still on Up + Weapon). For the player the Cyclone Chain Arc has no button now. `WeaponCounterTests` (EditMode) fights each stance against a test blow.

## Not tested yet

**Nobody has played the work of 2026-12-25, and none of the project's tests has been run on it**, by the owner's order. Try these first:

- Both rage arts in a real fight: against a foe of the road, against a sub-boss that is open, and against one that is not.
- A rage art that a new round or a story scene breaks off: the world has to run again, and nothing of the art may stay on the screen.
- The six new moves of the two Legendary weapons by their presses ([combat-flow.md](combat-flow.md#2c-3-what-the-two-legendary-weapons-add-2026-12-25)).

The commands, with the Editor closed:

```powershell
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.6.9f1\Editor\Unity.exe'
# pictures of the game, one weapon at a time (fists mumei kagetsu tsubame shizuka onikiri mizuchi nichirin yamigama iwakudaki). They need a graphics card
& $unity -batchmode -projectPath . -logFile Logs/mumei.log -executeMethod Kage.Tests.KageGallery.CommandLine -weapon mumei -what strips,hits,finisher -out Logs/kage-gallery | Out-Null
& $unity -batchmode -projectPath . -logFile Logs/arts.log -executeMethod Kage.Tests.KageGallery.CommandLine -weapon yamigama,iwakudaki -what art -out Logs/kage-gallery | Out-Null
# the tests
python Tools/kage_test.py . "WeaponStyleTests|WeaponTierTests|WeaponDrawingTests|WeaponCounterTests|KageInkTests|InkBannerTests" weapons
python Tools/kage_test.py . "FullRageTests|HudJsModelTests|WorldTimeScaleTests|KageArtsTests|WeaponFamilyTests" rage
python Tools/kage_test.py . "PacingTuningTests|MoveFrameDataTests|CombatFlowTests" shared      # what the new moves must not change
```

`WeaponStyleFightTests`, `SickleFamilyFightTests`, `CleaverFamilyFightTests`, `EffectCueTests` and `KunaiTests` are PlayMode tests, which `kage_test.py` does not run.
