# Weapon styles and rage arts

> **2027-01-01:** the nine weapons of Act III have rage arts too.
>
> **2026-12-29:** all eight weapons above common have a rage art, on a button of its own, and how great it is goes by the weapon's tier ([The rage arts](#the-rage-arts)). Yari is Legendary now and Yamigama Epic.
>
> **2026-12-25 (SAN-261):** every weapon has effects of its own ([What each weapon looks like](#what-each-weapon-looks-like)). The old arts of November and their effects are kept below as history: the code they name is gone.

Each shop weapon now fights its own way and has its own rage art. The owner's brief (2026-11-23): "each weapon should have unique combat styles, attacking patterns ... I should feel the difference between the combat in each weapon", a rage art per weapon "with VFX" and its name on the screen, and Shizuka's art reworked: "he will sheathe the sword ... then he cuts, then moves past him, and then the person falls down."

The second round (same day): "Iwakudaki is not designed yet: design it; Earthsplitter is its rage art: it should hit the opponent and crack the ground, and the entire screen should break like glass after the opponent has been killed, a big animation when triggered"; "make Hell Splitter a little fancier with more VFX"; "the hammer is not displayed properly: there is a gap in the weapon"; and the tiers: "a basic katana with no design as the common and starting weapon; there is only one common, then rare starts with Kagetsu, then epic, and the last two legendary with a rainbow gradient; design the legendary weapons' VFX accordingly".

Code: `Combat/Styles/` (`WeaponStyle`, `WeaponStyles`, `ShizukaMoves`, `HammerMoves`, `YamigamaMoves`), `Combat/Fighter.Style.cs`, `Combat/RageArts/`, `VFX/Weapons/` (`WeaponFx` and one class for each weapon), `VFX/WeaponLook.cs`, `VFX/WeaponCues.cs`, `UI/Hud.RageArt.cs`, `UI/Hud.RageCue.cs`, `UI/Hud.Shatter.cs`; the tiers and the plain starter in `Rules/GameRules.Gear.cs` and `Rules/JsTables.Lookup.cs`. Tests: `WeaponStyleTests`, `WeaponTierTests`, `WeaponDrawingTests`, `WeaponCounterTests` (EditMode); `WeaponStyleFightTests` (PlayMode). The tests of the old arts went with them.

## The tiers

| Tier | First Phase | Second Phase (Act III merchant) | Notes |
| --- | --- | --- | --- |
| Common | **Mumei** (無銘, "unsigned") | — | the plain starting katana, the only common: free, owned by every save, Kagetsu's steel numbers (×1), no style trait |
| Rare | Kagetsu (300), Tsubame (450) | **Kannuki** (1200), **Hibari** (1500), **Tetsugan** (1800) | |
| Epic | Shizuka (1100), Onikiri (1400), Mizuchi (1700), Yamigama (2100) | **Yamaneko** (2600), **Shiranui** (3000), **Kurokiba** (3400) | |
| Legendary | Yari (2600), Iwakudaki (3200) | **Nisshoku** (6000), **Ryūjin** (7000), **Tenkai** (8500) | rainbow tier line in the Armory; all of them have prismatic sparks on what lands and longer heavy hit-stop. `legendary = true` stays off on the second-phase three, since it also brings the hammer's shapes and sounds: they get theirs from `Fighter.Legendary.cs` (`NewLegend`) and `LegendaryWeaponFx` |

The JS tables are never edited: Mumei is a Unity row (`JsTables.UnityWeapons`) and the nine second-phase weapons are Unity rows (`JsTables.SecondPhaseRows`), all found by `JsTables.Weapon` and walked through `JsTables.AllWeapons`. Tiers and Unity prices live in `GameRules.WeaponTiers` and `GameRules.WeaponPrices`. Yari and Yamigama changed tiers and prices on 2026-12-29. A new save starts with Mumei (`GameRules.StarterWeaponId`); an older save keeps its Kagetsu and is given Mumei on load. The catalog's reference Kage (`CharacterCatalog`) still holds Kagetsu, the katana family's x1 weapon, so every fight test, the baseline replay and the dev arena are unchanged. In fights Mumei is Kage's own plain base katana; the Armory images (`ui_w_mumei`, `big_w_mumei`, `icon_w_mumei`) were drawn for Unity in the shop renders' flat style.

## The attack pattern system

A weapon's family (ADR-0006) still owns its moves, grip, blade and drawing. On top of it, a **weapon style** (`WeaponStyle`, one per shop weapon in `WeaponStyles`) owns the feel. It is small on purpose: every field is neutral at its default, a weapon with no style (every foe weapon, Raikon's tachi, bare hands) fights exactly as its family, and every rule a style adds is read in one file, `Fighter.Style.cs`. Only the player's own equipped weapon takes its style (`Fighter.EquipWeapon`): a foe with no weapon of its own is handed its family's reference weapon (a Footman's "kagetsu") and must keep fighting exactly as its family does.

| Part | Fields | What it changes |
| --- | --- | --- |
| Tremor | `quakes`, `quakeRadius`, `quakeStun` | a move's impact frame shakes the floor: grounded foes near it are stunned, guarding or not (a jump clears it) |
| Tier | `legendary` | prismatic sparks on landed blows and dashes |
| Footwork | `moveMul`, `dashMul`, `footwork`, `heavyStep` | walk, run and dash speed; the dash's trail; thudding footfalls and landings |
| Tempo | `tempoPerHit`, `tempoMax`, `tempoHoldFrames`, `dashCancelOnHit` | momentum: landed blows speed up the next ones; a landed cut dash-cancels |
| Spin flow (Shiranui) | `spinFlow`, `spinWidth`, `tempoCall`; `MoveDef.CancelOnHit`; `FrameInput.weaponHeld` | momentum also from every blow of the wheel out of another, met or not; Weapon held goes on by itself; edges up to `spinWidth` wider at full momentum; links that open earlier once the blow has landed |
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
| **Yari** (槍, glaive, legendary) | Sun Wheel | Weapon three times chains Dawn Arc, Returning Light and the two hits of Sun Wheel. Dash + Weapon or Punch opens with Sunbeam and can link directly to Sun Wheel. | Down + Weapon sweeps low, Up + Weapon launches, Forward + Weapon brings Daybreak down. Back + Weapon keeps the spear counter. Golden sparks trail each dash; prismatic sparks on what lands. |
| **Mizuchi** (spear) | Tide Spear | Spacing. The outer third of the reach is the sweet spot; a foe inside the shaft takes less. | Tip (outer 34 % of the blade line): × 1.35 damage, × 1.45 push, a "TIP" splash; inner 30 %: × 0.8 damage. Walk and run × 0.96. Footwork water. |
| **Yamigama** (chain sickle) | Reaper Chain | Hook, lash, cast and cut on the return. A fourth Weapon press launches. Back + Punch whirls the chain and Down + Weapon sweeps low. | The mark lasts 90 frames ("HOOKED"). The next blade blow spends it for ×1.4 damage and a 3.57 m/s inward pull before mass scaling ("REAP"). Shadow footwork. [Strings, reach and three signature moves](yamigama-moves.md). |
| **Iwakudaki** (war hammer, legendary) | Earthbreaker | The slowest and the heaviest. The Weapon button is the hammer's own two-blow string: **Rock Smash** (raised high and held, down into the floor in front, armoured, 30; the head splits the ground and a fissure races 4 m along the floor, a low blow) then **Rising Break** (from low behind up through the foe, 24, throws it). Every smash shakes the floor. | The tremor: the Rock Smash and the cleaver's Ground Slam (Down + Weapon) stun every grounded foe within 2.4 m for 22 frames ("QUAKE"), guarding or not; walk and run × 0.78, dash × 0.8, heavy steps, posture × 1.5. It still fights with the cleaver family underneath (no hammer family yet, ADR-0006). Footwork earth (dust, thrown rock, gold); prismatic sparks. Three moves of its own since 2026-12-25 ([legendary-arts.md](legendary-arts.md#iwakudaki)). |
| **Raikō no Tachi** (heavy tachi) | Thunder Poise | Few cuts, all heavy. Turn a blow aside, then break the guard with one stroke. | A parry takes × 1.25 posture and holds the foe 8 frames longer; walk and run × 0.94, dash × 0.95. The cuts are the family's, with the most posture of any (× 2.2 to 3.0). |
| **Mumei** (katana, common) | Plain Steel | The starter: the katana set exactly, nothing added. | none |

### Second phase (Act III)

All nine have their own style and move files (`Combat/Styles/<Name>Style.cs` and `<Name>Moves.cs`), built over the family each starts from (`WeaponFamilies.RootFamily`). Each has a [rage art](#the-rage-arts); none has a finisher of its own yet.

| Weapon | Style | How it wins | Traits (numbers) |
| --- | --- | --- | --- |
| **Kannuki** (tonfa, `twin`, rare) | Gate Guard | Always walking in. Short iron, elbows, shins and knees that go on into each other on every button. | **Gate Lock**: any guard or parry, a blow caught on the Cross Guard, or the whole baton string landed (`anyBlockOpens`, `openingString`) opens 80 frames (`lastMomentFrames`) in which the next Kick or Special on the ground is **Opened Gate** (14 dmg, armoured, a guard does not hold it, knockdown), out of any blow that landed too. A dash goes out of every blow that landed. **Cross Guard** (Back + Weapon, frames 2–18) catches any melee blow from the front that a guard could hold and answers with elbow and bar (**Crossbar Elbow**). Special: **Falling Bolts** (25 shadow). Parry push × 0.55; blade length 0.36 m. [Move sheet](weapon-moves/kannuki.md). |
| **Hibari** (jitte, `katana`, rare) | Lark's Prong | In, tap, out, and past you: every blow comes in on a step, any button follows one that landed, and the fork or a dash comes out of all of them. | One-hand grip (`OneHand`, 0.56 m); walk and run × 1.08, dash × 1.1; parry posture × 1.2, +4 stagger; dash out of a rod blow that landed. **Fork Catch** (Back + Weapon, frames 2–20, over at 21) catches any melee blow from the front but a Low one (a grab beats it). **Fork Bind** bites at once (6, half as much again as a counter hit, posture × 1.5), holds the foe 34 frames, and opens **Side Switch** for 75 frames within 2.6 m, on Weapon, Forward + Weapon or Special (thrust on 10 from behind him, 11). Special is **Skylark** (25 Rage). [Move sheet](weapon-moves/hibari.md). |
| **Tetsugan** (kanabo, `cleaver`, rare) | Stone Brace | A slow juggernaut: nothing stops a Weapon blow once it is up, a deck that staggers whoever stands near, a stone that crushes through a guard. | Heavy two-hand grip (0.90 m), sounds like Iwakudaki; walk and run × 0.80, dash × 0.82, heavy steps, earth footwork, posture × 1.45, a third of the damage through a guard; startups of 16 to 22 frames, `committed`, `levelSpeed` .2, and the three blows of the string can be held back (`holds`); parry posture × 1.15, +6 stagger. **Stone Brace** (Back + Weapon, held) is armoured from frame 4 and has no recovery: let go, or a foe near, is **Stone Shove** (8-frame startup, nothing stops it 0–12, 14 dmg), Forward the armoured **Shoulder Drive**, Weapon again the **Overhead Drop**. Every ground press is his own, the Special is **Mountain Fall**. [Move sheet](weapon-moves/tetsugan.md). |
| **Yamaneko** (claws, `twin`, epic) | Wildcat Leap | Never letting go. Shortest reach (0.20 m), fastest hands, and every blow steps in. | Walk and run × 1.12, dash × 1.12. A dash cancels any claw blow that landed (`dashCancelOnHit`). The **air rave**: out of a clean **Rising Rake** (Up + Weapon) or the Special **Nine Lives** any blow button leaps after the foe for up to three strikes, the last a slam (**Claw Dive**) or a wall bounce (**Wall Hurl**, Kick). **Gut Hooks** (Down + Weapon) pull him in. [Move sheet](weapon-moves/yamaneko.md). |
| **Shiranui** (twinblade staff, `spear`, epic) | Spin Flow | The staff never stops turning. Front blade, rear blade, front blade, each blow a stride further in. | Both halves of the staff strike (`Blade` to 0.557 m before the guard, `BladeN` 0.42–1.043 m behind it). After any blow that landed Weapon is a quick one from the other end, two frames after the last live one (`CancelOnHit`): **Lantern Cut**, **Answering Flame**, **Reverse Flame**, **Marsh-Fire Turn**. **Spin flow** (`spinFlow`, `Fighter.Shiranui.cs`): each landed blow and each blow of the wheel out of another adds 4 % speed, up to 24 % (`tempoPerHit`, `tempoMax`, held 45 frames), and up to 0.12 m of width (`spinWidth`); Weapon held goes on by itself. **Parting Flame** (Back + Weapon) gets out of reach and goes back in with **Wandering Light**. Special: **Sea of Lanterns** (25 Rage). [Move sheet](weapon-moves/shiranui.md). |
| **Kurokiba** (bearded masakari, `cleaver`, epic) | Bearded Hook | An executioner who comes and gets you. Heavy axe whose inner beard drags a foe, standing or backing off, in reach of the next blow. | Heavy two-hand grip (0.85 m); walk and run × 0.84, dash × 0.86, heavy steps, earth footwork, posture × 1.3, `committed`, `levelSpeed` .2; the Diagonal Hew and the Execution can be held back. **Overreaching Hook** (Forward + Weapon, 56 frames) chops on frames 18–20, bites, then hauls home with the beard on 28–34, dragging whoever the head met up to 1.2 m, to 0.92 m; from frame 36 Weapon is the **Execution** (`kurokiba.cleave`, 44 dmg) and any other press its own blow. A foe too heavy (`MovedAtLeast` < 0.6) or armoured pulls Kage to him instead: **Step In**, which nothing stops, into any blow from frame 20. Special: **Executioner's Drop** (25 Rage). His steps end at the length of the axe (`KeepAtAxe`). [Move sheet](weapon-moves/kurokiba.md). |
| **Nisshoku** (eclipse crescents, `twin`, legendary) | Wax and Wane | Turning from moon to sun. Moon stores, sun spends, both together at full charge are the Total Eclipse. | Blade length 0.21 m, walk and run × 1.04, dash × 1.06. **Two paces:** the moon lands on 5 to 8 and a dash goes out of it (`dashCancelMoves`), the sun on 12 to 17 and is `committed`. Each landed moon blow stores a charge (`chargeMax` 2, on the crescents themselves: `NisshokuFx`); each landed sun blow spends one for × 1.5 damage and a launch with a sure bounce (once per combo). A blow of both crescents (Crossing Eclipse, Corona, Fallen Eclipse, Overlapping Dive) with two charges is a **Total Eclipse**: a wave of 1.9 m goes out 5 frames after it (`Fighter.Nisshoku.cs`). At two charges Weapon after a moon goes straight to the Crossing Eclipse (`CancelWhen.FullCharge`). Guarded sun blows spend nothing; **Moon Retreat** (Back + Weapon) keeps the charges; a clean hit taken, a throw or a new round clears them. Weapon held sends the moon out of his hand (**Orbiting Crescent**, `NisshokuMoves.Moon.cs`): it wheels there, cuts and stores while he fights on with the sun and his legs, until Weapon or Special shuts the two on whatever is between (**Total Eclipse**, 36 dmg) or Back + Weapon calls it home. Special: **Corona** (25 rage). [Move sheet](weapon-moves/nisshoku.md). |
| **Ryūjin** (dragon trident, `spear`, legendary) | Dragon Fork | Holding the space, and the air. Longest reach of the nine (1.40 m from the rear fist). | Walk and run × 0.92, startups of 12 to 16, `committed`, `levelSpeed` .3. All of the shaft strikes at full damage, the points (`tipZone` 0.38) × 1.3 with lightning; parry push × 1.5. **Fork Intercept** (Up + Weapon, or Weapon out of anything that threw the foe up) draws in and catches any foe off the ground (`catchAnyAir`, `Fighter.InTheAir`) and goes on into **Dragon's Claim** (32 dmg) by itself. Forward or Back + Weapon held throws the trident (**Tidal Harpoon**, `RyujinMoves.Trident.cs`): it stands in the deck with lightning round it, Weapon calls it back through the foe and on into the fork (**Lightning Recall**), Forward + Weapon or Special takes him to it (**Storm Blink**); meanwhile he has his fists. Special **Stormfall** (36 dmg, 25 Rage) launches into it. [Move sheet](weapon-moves/ryujin.md). |
| **Tenkai** (twin long swords, `tachi`, legendary) | Split Heaven | Two colours on two buttons: Weapon is Kuro, the black sword, Punch is Shiro, the white one, and every order of three has an ender of its own. The great blows tear rifts. | `GripPose.Dual`, blade length 1.05 m each, posture × 1.2; walk and run × 0.88, dash × 0.90, startups of 14 to 20, `committed`, `levelSpeed` .2. A landed or guarded **Overhead Breach** or **Tearing Sky**, and a **White Horizon** held back to the full, tear a rift (`TenkaiRift`, 300 frames, two at the most, each at its own height); from frame 30 of the blow, or neutral, spend it on Forward + Weapon (**Rift Step**, within 5 m, out of reach on frames 2 to 8, 27 dmg), on Back + Weapon (**Closing Cut** at the rift on frame 18, from any distance) or, Weapon held, on the **Dual-Horizon Sever** through all of them. **Hanging Retreat** (Back + Weapon with no rift) leaves a cut where he stood that opens on frame 9 (`Fighter.CutLeft`). Special: **Tearing Sky** (35 Rage, launches), out of any landed blow. [Move sheet](weapon-moves/tenkai.md). |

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
| Kannuki | **Iron closing.** One smear of teal with a hot core on the way of every blow, one black crack where it lands, and iron jaws where iron meets iron. While the gate is primed, bolts sit in keepers on both bars; Opened Gate springs them. | [kannuki.md](weapon-vfx/kannuki.md) |
| Hibari | **A lark turning.** Blue steel with an ink edge: a broad stroke with the prong's thin line beside it, a needle for a thrust, and a line that bends once, sharply, wherever it meets somebody. A gold eye opens in the fork while Side Switch is ready. | [hibari.md](weapon-vfx/hibari.md) |
| Tetsugan | **Broken basalt.** A swing is one blunt slab of black stone with a vermilion seam in it that breaks up behind him; a blow splits the way it goes; plates of the deck stand up and fall back under his heavy ones. The seam wakes when a brace would pay, and the cap shuts its jaws in it. | [tetsugan.md](weapon-vfx/tetsugan.md) |
| Yamaneko | **Wildcat claws.** Three violet claws with a dark rim and one hot line per gauntlet (six on dual blows), drawn from the move's own hit windows. The golden cat's eyes on both bracers are alight while he has a strike left in the air. | [yamaneko.md](weapon-vfx/yamaneko.md) |
| Shiranui | **Ghost fire on a wheel.** One crescent of jade flame with a dark rim and a hot edge on the way of whichever end strikes. Both points burn, the next one to strike first, and higher the faster the staff turns: a crown on each at full spin flow. | [shiranui.md](weapon-vfx/shiranui.md) |
| Kurokiba | **The boar's tusk.** One broad black-and-hide curved tusk with an ember edge. On the hook's return it reverses to point back at Kage with a barb, shuts as two trap-tusks on a catch, or breaks grey on a miss. | [kurokiba.md](weapon-vfx/kurokiba.md) |
| Nisshoku | **A round that is never whole.** A large arc of the striking hand, silver and smooth for the moon, gold and feathered for the sun, and across a gap a thin one of the other. The blows of both hands shut it into a black disc with a thin corona. | [nisshoku.md](weapon-vfx/nisshoku.md) |
| Ryūjin | **Three horns and two gaps.** Dark and dry, but where the points themselves land violet-white lightning stands in the gaps. A foe in the air within reach: a spark from horn to horn. The catch brings the dragon's head round him, the Special a bolt out of the sky. | [ryujin.md](weapon-vfx/ryujin.md) |
| Tenkai | **A cut of ink and a cut of light**, one from each sword: the black with a hot gold edge, the white with a dark rim. The rift is a thin black seam that hangs in the air and shuts; while it stands the cracks of the black sword glow. | [tenkai.md](weapon-vfx/tenkai.md) |

How it works:

- The fight calls the hooks of `WeaponFx`: the start and end of a move, each swing and each live frame of it, a hit, a guarded blow, a parry, a trait, a dash, a step, the blows of a finisher. A hook that says no leaves the shared effect in place.
- The hooks only draw. Damage, sounds, hit-stop, shake and numbers are the fight's.
- Effects hang on the drawing: the drawn grip and point of the weapon, his drawn hands and feet. Not on the hidden skeleton.
- A move that is broken off takes what it has in the air with it within 8 frames.
- Nothing dresses or darkens the stage before a blow lands.
- **Accents** (`WeaponAccents`) are small Effekseer effects over some of these. Eleven are built: two each for bare hands, Kagetsu, the Yari, Onikiri and Tsubame, and one for Mumei. The other four weapons have none. They play only in Play mode, and every effect is whole without them. The recipes are in `vfx/src`, the built files in `Art/WeaponFx`. `KageEditor.WeaponAccentBuilder.Build` writes the list the game reads, `Resources/WeaponAccents.asset`. Run it again after a change of the files.

Pictures of the game with every weapon are in the [review pictures](../Screenshots/review/kage-gear/README.md). Nobody has played with any of it yet.

## The rage arts

**One button**: I on the keyboard, the right stick pressed in (R3) on a gamepad (`GameAction.RageArt`), with a full Rage bar, on the ground, with a foe, and with the weapon whole in his hands. A press at the end of a blow waits for it as any other does. The Special is on U and V, and Special + Down is the kunai at any Rage. Mumei and bare hands have no art: RAGE READY and the mark over a boss never show, and the button does nothing.

| Tier | Weapon | Art | Word | Seconds | Damage | What happens |
| --- | --- | --- | --- | --- | --- | --- |
| **Legendary** | Yari | Heavenly Wheel 天輪 | TENRIN | 6 | 41 | He lights the glaive spoke by spoke, lifts the foe into the middle of a wheel of the sun that grows with every turn, and drives the whole wheel into the deck from above. [Frames](legendary-arts.md#yari) |
| | Iwakudaki | Earthsplitter 岩砕 | EARTHSPLITTER | 6 | 42 | He lifts the hammer slowly, and slabs of basalt come up off the deck. The first slam cracks the ground and the screen, and two waves run out along the deck. He whirls the hammer once and brings down the second slam. If that kills, the whole screen shatters like glass. [Frames](legendary-arts.md#iwakudaki) |
| **Epic** | Yamigama | Reaper's Requiem 闇鎌 | REQUIEM | 4.8 | 35 | Three shadows of his rise out of ink round the foe. His chain and theirs bind it. On three commands of his hand a shadow goes through it, and each leaves a crescent in the air. He leaps, and two giant scythes shut through the foe as he comes down. [Frames](#reapers-requiem) |
| | Shizuka | Silent Moon 静月 | SILENCE | 4.4 | 36 | The blade clicks home, petals stop in the air, and nothing moves. One line across the screen, and he stands behind the foe. Eight cuts show on it that it has not felt. The blade slides home again, *click*, and all of them open. [Frames](#silent-moon) |
| | Onikiri | Hell Splitter 鬼斬 | HELL SPLIT | 4.2 | 37 | The iron goes white and the deck cracks under his boots. He leaps, and a slab of molten iron as long as two men comes down through the foe and breaks. The deck tears open, three pairs of columns stand up along it, and the largest comes up under the foe. [Frames](#hell-splitter) |
| | Mizuchi | Rising Water Dragon 水龍 | MIZUCHI | 4.2 | 37 | Water runs in along the deck and winds up the spear. The dragon bursts out of the point, coils round the foe, over it and behind it, and carries it up. Then it turns over and dives into the deck with it. [Frames](#rising-water-dragon) |
| **Rare** | Kagetsu | Crimson Moon 紅月 | MOONFALL | 2.7 | 30 | Two strokes of the brush, the blade goes home, and the last draw takes him past the foe. A full moon stands behind the cut and comes apart along it. [Frames](#crimson-moon) |
| | Tsubame | Thousand Swallows 雷燕 | RAIJIN | 2.75 | 30 | Arcs jump from fang to fang. Six strikes from six places round the foe, each a bolt through it, each leaving a torn shade of him. He lands behind it, and all the shades strike at once. [Frames](#thousand-swallows) |

The nine of the second phase (2027-01-01), cut out of the clips each weapon already has:

| Tier | Weapon | Art | Word | Seconds | Damage | What happens |
| --- | --- | --- | --- | --- | --- | --- |
| **Legendary** | Nisshoku | Total Eclipse 皆既日蝕 | ECLIPSE | 5.8 | 42 | A paper sky, night on one side and the sun on the other. Moon and sun strike in turn, and every blow draws the two crescents closer. They click shut overhead, and the full turn closes them on the foe as a black disc. A kill splits the screen along a crescent and turns the halves apart. [Frames](weapon-moves/nisshoku.md#the-rage-art) |
| | Ryūjin | Storm Sovereign 龍神降臨 | RYUJIN | 6 | 42 | A dark, dry coast. He sweeps the foe up and catches it between the horns, and only then does the storm break. A dragon's head shuts on it through three shocks, and three pillars of thunder come down. A kill splits the screen in three. [Frames](weapon-moves/ryujin.md#the-rage-art) |
| | Tenkai | Severed Horizon 天開断 | TENKAI | 6.2 | 44 | He tears the sky open behind the foe and steps into it. Three cuts come out of nowhere, each in two rails. Silence, then he steps out and one level cut shears the rift itself. A kill slides the middle of the screen out of its place. [Frames](weapon-moves/tenkai.md#the-rage-art) |
| **Epic** | Yamaneko | Night Prowl 夜狩 | FERAL | 4 | 36 | The lights go out, and only a cat's eyes are left. Three pounces out of the dark, and the claw marks stay open in the air round the foe. He comes down from above, and all nine shut. [Frames](weapon-moves/yamaneko.md#the-rage-art) |
| | Shiranui | Hundred Lanterns 百灯 | SHIRANUI | 4.3 | 36 | Every turn of the staff throws off ghost fires, until twelve circle the foe. They lean in, he strikes, and they go off one after the other. [Frames](weapon-moves/shiranui.md#the-rage-art) |
| | Kurokiba | Boar's Snare 黒牙罠 | BLACK FANG | 4.4 | 37 | Two tusks shut behind the foe like a trap, and he drags it across the deck to his boots. Up, down, and one tusk as tall as two men goes through it. [Frames](weapon-moves/kurokiba.md#the-rage-art) |
| **Rare** | Kannuki | Iron Gate 鉄門 | GATEBREAK | 2.7 | 30 | Two leaves of a fortress gate shut on the foe. Three blows drive bolts through them, and the kick blows both off the screen. [Frames](weapon-moves/kannuki.md#the-rage-art) |
| | Hibari | Lark's Turn 雲雀返 | VERDICT | 2.6 | 30 | One blue line, bent three times, closes round the foe as he turns past it. A pause, and the lunge through the middle snaps it. [Frames](weapon-moves/hibari.md#the-rage-art) |
| | Tetsugan | Oni Bulwark 鬼岩 | BEDROCK | 2.9 | 31 | A mask of basalt stands behind him. He drives the foe into a wall that comes up out of the deck, and sweeps the wall away with it. [Frames](weapon-moves/tetsugan.md#the-rage-art) |

Damage is the art's own, before the weapon's factor.

**What the tier decides:**

| | Legendary | Epic | Rare |
| --- | --- | --- | --- |
| Length | 5.5 to 6.2 s | 3.5 to 4.8 s | 2.2 to 3.2 s |
| His picture | Earthsplitter has a clip of its own; Heavenly Wheel is cut out of the Yari's own clips until it has one | the Requiem has one; the others are cut out of the weapon's own clips | cut out of the weapon's own clips |
| Behind them | a world of its own (`ArtScene`) | the arena, dark from its edges in the weapon's colour, with a few motes (`ArtTint`) | the arena, dimmed |
| On the screen | a sign of its own on a knock-out; prismatic accents | none | none |
| Band and word (`Hud.ArtTier`) | rainbow lines and letters | amethyst and gold lines, letters in the weapon's colours, a little smaller | thin blue steel lines, letters in the weapon's colours, smaller again |

What all of them share (`Combat/RageArts/`):

- **The world is held** from the first frame to the finisher. Nothing touches Kage meanwhile.
- **The blows can't be blocked or parried.** The ones before the finisher leave a foe its last point, so the knock-out always comes with the word.
- **A sub-boss or a boss reads it.** It turns the art aside unless it is reeling, thrown up, on the floor or committed to an attack. The Rage is spent, and Kage reels for 48 frames (`rageArtCounter.json`). While his bar is full, a gold 怒 mark over the boss shows that it is open. Every other foe takes the art wherever it stands.
- **On the screen**: RAGE READY with its button on the full bar, a band with the name as the art begins, and the word with the finisher.
- **The backdrop** opens behind the fighters with the first landed blow and is gone after the last (`Stage/ArtScenes/`).
- **Cut short** (a new round, a story scene, his removal) it gives everything back at once, and what it has in the air is gone within 8 frames. `RageArtTests` holds every art to it.
- A boss's phase that comes due during an art waits until the art is over.
- **Its sounds** are its own (`art_<weapon>_<beat>`, 2026-12-29): the key and frame of every cue are in the [foley README](../Tools/sfx/foley/README.md).

The frames below are fight frames, 60 a second. Hit-stop and slow motion come on top.

### Reaper's Requiem

`ReaperRequiemArt`, 288 frames. Drawn whole by one clip, `ReaperRequiem`: 84 exposures of 24/7 frames each. Its strikes are `[22, 32, 38, 44, 61]`: the binding, the three commands, the guillotine. The strip stays on the spot and holds the height of the leap (about 1.6 m). It was a Legendary art of 336 frames until 2026-12-29; the beats are the same, a seventh quicker.

"Ahead" is from Kage toward the foe, "behind it" is beyond the foe.

| Frame | Kage | The clones | Blow |
| --- | --- | --- | --- |
| 0-33 | lets the weight fall and draws the chain round himself, his head bowed | **3**: the dark opens at his feet. **10-33**: it carries him to 2.0 m from the foe | |
| 34-61 | the arms open from crossed to wide, his head comes up | pools of ink at **31, 38, 45**; out of each a clone rises in 17 frames: A 1.3 m behind the foe, B 1.0 m before it, C 2.3 m behind it | |
| 62-74 | the cast drawn back | the clones draw theirs back with him | |
| **75** | **the binding cast**, a straight line to the foe's chest | the arena goes dark. The clones' chains land at **81, 86, 91**, and all four tighten at **96** | 4 |
| **110** | **first command**: the sickle hand falls | A goes through the foe from behind, level: a flat crescent stays in the air. A is ash ten frames later, as the others | 5 |
| **130** | **second command**: the hand is torn up | B goes through from the front, rising | 5 |
| **151** | **third command**: the hand closes into a fist | C comes down on the foe from above | 5 |
| 165-181 | lets the chain go and sinks into a crouch | the three crescents hang and turn slowly about the foe | |
| 182-208 | **the leap** | **192**: the two giant scythes stand open to the left and the right of the foe | |
| **209** | **the guillotine**, on the deck at 213 | the scythes shut through the foe and cross in it. REQUIEM. The world runs again | 16 |
| 213-287 | kneels over the blade, winds the chain in from **254** and stands up | ash falls | |

If the guillotine doesn't kill, the foe is thrown away from him; if it does, it falls where it stands. **Walls:** his place, 2.0 m from the foe, shrinks to the room there is on his side. With less than 1.3 m, and more on the other side, the dark swallows him at frame 14 and gives him back beyond the foe at frame 22, turned round. A shadow with no room behind the foe rises on Kage's side of it.

### Silent Moon

`SilentMoonArt`, 264 frames, 4.4 s. Effects: `VFX/Weapons/Vfx.ShizukaArt.cs`.

| Frame | Kage | Stand-in | The scene | Blow |
| --- | --- | --- | --- | --- |
| 0-21 | the blade goes home | `Noto` 4.6-7.4 | | |
| **22** | **click** | `Noto` 7.4-9.2 | the arena goes dark, a ring of hush runs out, twelve petals come to rest in 15 frames | |
| 40-87 | sinks into the crouch of the draw, thumb on the guard | `FinisherBladeCut` 50.4-53 | nothing moves; the camera creeps in from 62 | |
| **88** | **the draw**: he stands 1.75 m past the foe, his back to it | `FinisherBladeCut` 54-60.6 | one hair across the screen, 7 cm thick and over 8 m long; three outlines along his way, folded by 104. The foe goes on looking at where he was | 4 |
| **104, 111, 117, 122, 127, 131, 135, 139** | low, the blade held out | | a cut shows on the foe each time: two frames of ink, then violet, then a hair that stays | 8 x 2 |
| 146-157 | flicks the blade clean | 60.6-62.4 | five slivers off the point | |
| 158-195 | slides it home, slowly | 62.4-67.9 | the camera closes in on both | |
| **196** | **click** | 67.9-68.9 | a needle at the scabbard's mouth | |
| **202** | **the release** | `Noto` 7.2-11.9 | all eight cuts open on one frame, the hair goes, the petals drop. SILENCE. The world runs again | 16 |
| 203-263 | stands, and draws again | | | |

Damage 4 + 8 x 2 + 16 = **36**. If the foe lives it is thrown 0.9 m/s away and 1.5 up: it drops where it stood. A knock-out has none of the usual star of light and rings over it (`RageArt.QuietKnockOut`): only the cuts.

**Walls.** With less than 1 m behind the foe, and more on Kage's side, he goes through it and is out again on the side he came from, his back to it. His outlines still run through the foe.

### Hell Splitter

`HellSplitterArt`, 252 frames, 4.2 s. Effects: `VFX/Weapons/Vfx.OnikiriArt.cs`.

| Frame | Kage | Stand-in | The scene | Blow |
| --- | --- | --- | --- | --- |
| 0-59 | sinks under the cleaver | `Idle` 0-1.2, from 6 `Crouch` 0-4.9 | the fuller fills and goes white, 6 to 54. The deck cracks under his boots at **12, 28, 44**, wider each time; the arena goes dark at 12 | |
| **60** | **the leap**, 1.2 m, up by 82 | `Jump` 0-1.2, from 65 `cleaver.airPlunge` 0-1.6 | thud and slag where he stood | |
| 76-92 | hangs, the blade behind his head | `airPlunge` 1.6-2.5 | molten iron gathers round the blade: a slab 2.55 m long and .92 broad | |
| 93-103 | the plunge, down 1.15 m before the foe | `airPlunge` 2.5-4 | the slab turns over with him | |
| **104** | **the split**, kneeling over it | `airPlunge` 4-7.2 | the slab lies in the deck through the foe for the hit-stop, breaks at 106 into 14 blocks. The deck tears open 4.6 m both ways, one length after another | 14; 6 on others within 1.5 m |
| **118, 130, 142** | the blade is stuck | | a pair of magma columns each time, 1.95, 3.1 and 4.25 m either side, 1.25, 1.6 and 2 m high, each with a tusk | 3 x 3; 5 on others within .75 m of a column |
| 156-167 | the wrench | `cleaver.hack2` 1.9-2.9 | | |
| **168** | **the burst**: the blade comes up out of the deck | `cleaver.hack2` 3-7.9 | a column 3.5 m high and 1.2 broad under the foe, through the hit-stop, two tusks before it. HELL SPLIT. The world runs again | 14; 6 on others within 1.5 m, thrown |
| 194-251 | shoulders the cleaver | from 232 `Idle` 0-1.8 | the column crusts over and falls apart, about a second after the burst | |

Damage 14 + 3 x 3 + 14 = **37**. If the foe lives it is thrown 1.5 m/s away and 7.4 up.

**Walls.** With no room for his feet 1.15 m before the foe he leaps over it and comes down facing back. A column more than .4 m outside the stage is left out, with its blow on others.

### Rising Water Dragon

`WaterDragonArt`, 252 frames, 4.2 s. Effects: `VFX/Weapons/Vfx.MizuchiArt.cs`.

| Frame | Kage | Stand-in | The scene | Blow |
| --- | --- | --- | --- | --- |
| **4** | the spear out before him | `IronGuard` 0-6.2 | the arena goes dark, water runs in along the deck from both sides | |
| 10-31 | the water carries him to 2.35 to 3.1 m from the foe, if he is nearer or further | | two threads wind up the shaft, thicker until 50 | |
| 24-55 | the spear lifted upright | `spear.skewer` .3-4.6 | | |
| 56-75 | **thrown down and forward** | `spear.skewer` 4.7-7.4 | **60**: the dragon bursts off the spear | |
| **64** | | | **the bite**: its head goes across the foe | 6 |
| **76, 87, 98, 108, 117** | the spear swung up, and held up from 90 | `spear.vault` .8-6.2 | two coils and a half round the foe, near ones over it, far ones behind. They lift it 1.55 m by 122 | 5 x 3 |
| 122-154 | whirls the spear over his head | `FinisherSpearImpale` 22.4-27.9 | the dragon climbs clear, turns over at about 3.9 m; the foe hangs at 1.95 m | |
| 155-165 | slams it down | `FinisherSpearImpale` 28-29.8 | the dive: the head takes the foe down by the chest | |
| **166** | **the crash** | `spear.crescentCleave` 6-10.9 | the body goes into the deck after the head. Two pairs of water talons, 2.15 and 1.45 m, two walls of foam rolling out, heavy drops. MIZUCHI. The world runs again | 16 |
| 190-251 | stands up into his stance | from 230 `Idle` 0-1.6 | the flood drains in .8 s from 190 | |

Damage 6 + 5 x 3 + 16 = **37**. If the foe lives it is thrown 2.2 m/s away and 4.2 up.

**Walls.** His place shrinks to the room behind him. With less than 1.4 m there, and more on the other side, the water carries him past the foe and he turns round. The coils may reach over the end of the stage: they are picture only.

### What these three share

- The third column of their tables is what stands in for a clip of their own, with its exposures: no set has `SilentMoon`, `HellSplitter` or `WaterDragon` yet, and one that gets them plays those instead.
- The art opens the tint itself, before its first blow.
- With reduced flashes the additive light is taken down and Onikiri's iron gets no hotter than red. The shapes stay.
- The small blows (Shizuka's draw and cuts, Onikiri's heat, Mizuchi's coils) do not flash the foe white: it takes a short tint of the weapon instead, or five to eight of them would hide the effect on it.

### Crimson Moon

`CrimsonMoonArt`, 162 frames. The last draw is the one of his finisher (`FinisherBladeCut`, exposures 50 to 70), the cuts are `CrossCut` and the same draw, the blade goes home with `Noto`.

| Frame | Kage | What is seen | Blow |
| --- | --- | --- | --- |
| 0-13 | low, his thumb on the guard | a hand's breadth of the steel is lit | |
| **14** | slides in to 1.15 m from the foe, by frame 25 | | |
| **27** | **the draw**, level | the first stroke: a crescent of red paint | 6 |
| **44** | **the cut back up** | the second, rising | 7 |
| 54-73 | the blade goes home, *click* at **68** | | |
| 74-89 | he sinks and is still | the camera closes in | |
| **90-95** | **the last draw** takes him 1.25 m past the foe | a low brush stroke under his feet | |
| **96** | kneels behind it, the blade held out | **the full moon**, 1.95 m in radius, stands behind both, split along the cut. MOONFALL. The world runs again. The halves shear apart over 58 frames, their paint lets go in strokes, and embers climb | 17 |
| 128-161 | the blade goes home, he stands up | | |

**Walls:** with less than .75 m behind the foe he goes up to it and not past.

### Thousand Swallows

`ThousandSwallowsArt`, 165 frames, out of the twin blades' own blows.

| Frame | Kage | What is seen | Blow |
| --- | --- | --- | --- |
| 0-28 | crouches, then raises both fangs | arcs jump from point to point, closer and closer; now and then one goes into the deck | |
| **32, 41, 50, 59, 68, 77** | **six strikes**: gone three frames before each, and standing in the next place with it. Behind the foe; before it in the air; behind it in the air; above it; low before it; and 2 m past it | each time one bolt from where he was, through the foe, to where he is, and a torn shade of him that stays (not at the last: there he stands himself) | 3 each |
| 84-103 | stands past the foe, his back to it | nothing moves. **99**: a hair of light up each fang | |
| **104** | | **every shade strikes at once**, and over them a cross of two bolts nearly four metres long. RAIJIN. The world runs again | 12 |
| 104-164 | lowers the fangs, stands | | |

**Walls:** with less than .7 m behind the foe the strikes from there come from his own side.

## History: the rage arts of 2026-11-23

Removed on 2026-12-22 (SAN-172). The arts below, their code and their effects are gone. Those of today are described above; they took their ideas and their words from these.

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

Among the second-phase weapons, only the three Rare ones use Back + Weapon defensively: **Kannuki** (**Cross Guard** frames 2–18 → **Crossbar Elbow**), **Hibari** (**Fork Catch** frames 2–20 → **Fork Bind** → **Side Switch**), and **Tetsugan** (**Stone Brace**, held → **Stone Shove**, **Shoulder Drive** or **Overhead Drop**). The six Epic and Legendary weapons use Back + Weapon for movement, spacing or traits (**Slip and Rake**, **Parting Flame**, **Haft Check**, **Moon Retreat**, **Butt Strike**, and **Hanging Retreat** / **Closing Cut**).

## Not played yet

**Nobody has played the work of 2026-12-25 and 2026-12-29.** It has been photographed in the game and tested. Try these first:

- Every rage art in a real fight: against a foe of the road, against a sub-boss that is open, and against one that is not.
- The new keys: the rage art on I, the Special and the kunai on U.
- A rage art that a new round or a story scene breaks off: the world has to run again, and nothing of the art may stay on the screen.
- The six moves of Yamigama and Iwakudaki by their presses ([combat-flow.md](combat-flow.md#2c-3-what-yamigama-and-iwakudaki-add-2026-12-25-and-the-rage-arts)).

The commands, with the Editor closed:

```powershell
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.6.9f1\Editor\Unity.exe'
# pictures of the game, one weapon at a time (fists mumei kagetsu tsubame shizuka onikiri mizuchi nichirin yamigama iwakudaki). They need a graphics card
& $unity -batchmode -projectPath . -logFile Logs/mumei.log -executeMethod Kage.Tests.KageGallery.CommandLine -weapon mumei -what strips,hits,finisher -out Logs/kage-gallery | Out-Null
& $unity -batchmode -projectPath . -logFile Logs/arts.log -executeMethod Kage.Tests.KageGallery.CommandLine -weapon nichirin,iwakudaki,yamigama,shizuka,onikiri,mizuchi,kagetsu,tsubame -what art -out Logs/kage-gallery | Out-Null
# the tests
python Tools/kage_test.py . "WeaponStyleTests|WeaponTierTests|WeaponDrawingTests|WeaponCounterTests|KageInkTests|InkBannerTests" weapons
python Tools/kage_test.py . "RageArtTests|FullRageTests|HudJsModelTests|WorldTimeScaleTests|KageArtsTests|WeaponFamilyTests" rage
python Tools/kage_test.py . "PacingTuningTests|MoveFrameDataTests|CombatFlowTests" shared      # what the new moves must not change
```

`WeaponStyleFightTests`, `SickleFamilyFightTests`, `CleaverFamilyFightTests`, `EffectCueTests` and `KunaiTests` are PlayMode tests, which `kage_test.py` does not run.

## Hooks of the second phase (2026-12-31, SAN-312)

The nine weapons of Act III ([act3-design.md](act3-design.md#the-weapons)) are in every registry and each has its own `<Name>Style.cs`, `<Name>Moves.cs`, and built sprite set `kage_<id>` (`SpriteRoster.KageWeapons`). All nine have effects and foley of their own (`KannukiFx` through `TenkaiFx`). If a set is ever missing, `SpriteRoster` falls back to the family's nearest First Phase set and logs once.

The rules the owner's page asks for and a style could not say before are fields of `WeaponStyle`, off by default, read in `Fighter.Style.Hooks.cs` and nowhere else. No weapon of the first phase sets one. Move ids name the moves, and frames are the move's own.

| Field | What it does | For |
| --- | --- | --- |
| `HitPoint.BladeN`, `rearFrom`, `rearTo` | A window with `BladeN` strikes with the edge in the near hand, in any family. With `rearTo` above 0 it strikes with the far end of the shaft, from `rearFrom` to `rearTo` metres behind the guard. The set draws that end as its off weapon (`Off_Hilt`, `Off_Tip`). | Shiranui; the pairs of Kannuki, Yamaneko and Nisshoku |
| `cancels` (`StyleCancel`: `moveId`, `button`, `from`, `when`, `into`) | Once the move has landed, a press cuts it short from frame `from`, before the move's own link. `into` null plays what the button has. `when` is `Landed`, `LandedStraight` (landed, and a press without a direction), `LastMomentBlock`, `CaughtFalling`, `AirStrike` or `FullCharge` (all the charges in hand, and a press without a direction). | and the rows below |
| `lastMomentFrames`, `anyBlockOpens`, `openingString` | After a parry, or a guard pressed just too early for one, the `LastMomentBlock` cancels are open for so many frames, for one use. With `anyBlockOpens` every guard does it, and so do the moves of `openingString` landed one after the other (`Fighter.Kannuki.cs`). | Kannuki |
| `braces` (`RushBrace`: `moveId`, `from`, `to`, `reach`, `shove`), `rushSpeed` | In these frames of a swing, a foe that rushes in within `reach` metres sets off `shove`. A dash is a rush, and so is a run or an attack at `rushSpeed` or faster. | Tetsugan A blow that carries a foe in counts from half that speed: a lunge moves at 1.6 m/s where a run has 4.6. |
| `chargeMoves`, `chargeMax`, `chargeSpends` (`ChargeSpend`: `moveId`, `damage`, `launch`, `bounce`) | A landed blow of the first stores a charge, one of the second spends it: more damage, a launch, a sure bounce once in a combo. A guarded blow spends nothing. A clean hit taken, a throw or a new round clears it. Read it with `Fighter.StyleCharge`. | Nisshoku |
| `placeMarks` (`PlaceMark`: `moveId`, `cancelFrom`, `high`, `heldOnly`), `placeFrames`, `placeMax`, `placeReach`, `placeAnswers` (`PlaceAnswer`: `forward`, `button`, `move`, `stepFrom`, `stepTo`, `stepStop`, `cutFrame`, `cut`) | A landed blow leaves a place in the world for `placeFrames`, one or as many as `placeMax` says, each as `high` as its mark; with `heldOnly` only a blow held back to the full leaves one, met or not. An answer with `anywhere` needs no reach. A Weapon press in an answer's direction plays it and uses the place up: a step into it that stops at a foe and at the edge of the stage, or a blow that opens there. That blow can be guarded and dodged, not parried. Read it with `StylePlace` and `StylePlaceLeft`. | Tenkai |
| `Fighter.IsFalling`, `catchMoves`, `catchKb`, `catchAnyAir` | `IsFalling`: in the air and on the way down. A blow of `catchMoves` that lands on such a foe knocks it by `catchKb` and opens the move's `CaughtFalling` cancels. With `catchAnyAir` it takes whoever is off the ground (`Fighter.InTheAir`), on the way up as well. | Ryūjin |
| `pulls` (`HookPull`: `moveId`, `window`, `metres`, `frames`, `stopAt`, `retreatingOnly`) | The blow draws the foe in where it would push it away, no nearer than a body's width and never past the edge of the stage. A heavy foe comes less far. `window` counts from 0; -1 is any. | Kurokiba |
| `airStrikeAfter` | A launcher that lands clean allows one more strike before he comes down: when the first is over, or out of it with an `AirStrike` cancel. | Yamaneko |
| `MoveDef.counterWhen` | What a counter window asks of the blow: any but a low one, say. A grab beats every counter window already. | Hibari |
| `holds` (`HoldBlow`: `moveId`, `button`, `at`, `most`, `stop`, `damage`, `posture`, `into`, `when`) | While the button of a blow stays down it waits on frame `at`, `most` frames long, and grows. With `into` it is another move instead when that time is over. Read it with `Fighter.HoldPower` (`Fighter.HeldBlows.cs`). | Tetsugan, Kurokiba, Tenkai; `into`: Ryūjin, Nisshoku, Tenkai's Sever |
| `levelSpeed` | How much of the speed its levels add the weapon keeps; the rest becomes damage (half) and posture (all). 1 as everywhere else. | the five slow ones |
| `committed` | The dash and the guard that every landed blow may end in open with the next blow, not right after contact. | the five slow ones |
| `dashCancelMoves` | `dashCancelOnHit` only for these moves. | Nisshoku |
| `MoveDef.Unflinching(from, to)` | Nothing stops the blow in these frames, a heavy one neither; it still hurts, and he cannot be thrown. | the same |
| `grip`, `bladeLength`, `soundsLike` | The grip and the length where they are not the family's, and the weapon whose recorded sounds it borrows. | Hibari (one hand), all nine, Tetsugan (`iwakudaki`) |

A move that a style names in `into`, `shove` or `PlaceAnswer.move` is a static `MoveDef`, as Shizuka's `Counter` is. List it in the weapon's `All` too, so the tools and the tests find it. Colours are `look = new WeaponLook(main, core, dark)`. Leave `legendary` off: it brings the Yari's and the hammer's own shared effects.

The effects of these hooks are traits (`WeaponFx.Trait`): `opening`, `brace`, `charge`, `spend`, `chargeLost`, `place`, `placeCut`, `catch`, `pull`. One the weapon does not draw shows a small shared sign; `chargeLost` shows none.

None of the nine has a finisher of its own. A beaten foe gets the mixed finishers, and a chained execution the bare hands' kills (`Finishers.WeaponOf`, `ChainExecutions.FamilyOf`).

Not played and not tested yet: `SecondPhaseWeaponTests` covers the registries and most of the hooks, and nobody has run it.
