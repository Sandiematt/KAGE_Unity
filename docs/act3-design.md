# Act III: The Fortress of Silence

The contract for Act III's tickets: names, ids, order and scope. A ticket that needs another id or name changes it here first. Asked for by the owner on 2026-12-31. The tickets are the sub-issues of SAN-311 in Linear, and the label `account:...` says which account works on one.

## Scope

**In:** the nine weapons of the final acts and their combat, a prelude in which Kage loses his weapons and meets a merchant, an Armory in two phases, eight checkpoints with climbing arenas, eight new mini-bosses and a new rank and file, five sub-bosses, a light yellow look, and Takashi, the boss (his fight since 2027-01-01, by the owner's order of that day).

**Not now, by the owner's order:** finishers for the new weapons, story scenes, and painted backgrounds beyond a yellow sky with a sun. A new weapon kills with the mixed finishers that any weapon without its own falls back on. Their rage arts came on 2027-01-01 ([below](#their-rage-arts)).

## The map

Two chapters follow `act2`. "Checkpoint" is the owner's word for a **stretch** (`StageKind.Stretch`). The number of checkpoints before each sub-boss alternates: 2, 1, 2, 1, 2.

| # | Stage id | Kind | Name |
| --- | --- | --- | --- |
| | `interlude2.road` | stretch | Empty Hands (chapter `interlude2`, "The Disarming") |
| 1 | `act3.stretch1` | stretch | The Outer Gate |
| 2 | `act3.stretch2` | stretch | The Barbican Stairs |
| 3 | `act3.sub1` | sub-boss | **Gonryu**, the Gate Warden |
| 4 | `act3.stretch3` | stretch | The Hall of Records |
| 5 | `act3.sub2` | sub-boss | **Shizune**, the First Disciple |
| 6 | `act3.stretch4` | stretch | The Conduit Galleries |
| 7 | `act3.stretch5` | stretch | The Pump House |
| 8 | `act3.sub3` | sub-boss | **Moro**, the Conduit Warden |
| 9 | `act3.stretch6` | stretch | The Silent Belfry |
| 10 | `act3.sub4` | sub-boss | **Nagi**, the Stilled Bell |
| 11 | `act3.stretch7` | stretch | The Lord's Barracks |
| 12 | `act3.stretch8` | stretch | The Last Stair |
| 13 | `act3.sub5` | sub-boss | **Soma**, the Silent Blademaster |
| 14 | `act3.boss` | boss | **Takashi**, the Master's Flow ([his move sheet](act3-sprite-moves/takashi.md)) |

Gonryu, Shizune, Moro, Soma and Takashi come from [the progression plan](power-scaling-and-progression-plan.md). Nagi is new: the act had four sub-bosses and the owner wants five.

Location: `Location.Fortress`, for every Act III stage. Its background is small on purpose (the owner, 2026-12-31: not a plain yellow, something on it, perhaps just a sun, and not much work): a light yellow sky, one large pale sun, a band or two of haze and a low far ridge. The owner makes the real scenes later. Until that ticket lands, `LocationBackdrop` shows the neutral fallback.

## The sub-bosses

Two phases each, two stances, no attack clip shared between them, at least two close-range answers in each phase, as in Act II ([ADR-0015](adr/0015-sprite-fighters-over-the-gameplay-skeleton.md)). Black faces, white eyes, told apart by outline first.

| Id | Who | Weapon | How the fight is won |
| --- | --- | --- | --- |
| `gonryu` | Broad as the gate he keeps. Iron boards on chest and shoulders, gold studs | The gate's own bar, two men long | Phase 1 he holds the road and pushes Kage back; phase 2 he drops the boards, swings the bar freely and leaves openings. Heavy, cannot be thrown |
| `shizune` | Takashi's first pupil, upright and exact, grey hair in a plain knot | A naginata | She knows Kage's school: she punishes a string he repeats. Phase 2 she stops waiting and leads |
| `moro` | Wound in pipe and cable, one arm larger than the other | Two live conduit lashes | He charges stretches of floor; Kage makes him ground himself. Phase 2 the lashes move together |
| `nagi` | A blind bell monk, very still, sleeves to the floor | A bronze bell without its clapper | Rings travel at three heights; a ring parried goes back. Phase 2 silences part of the arena: in it her tells are seen and not heard |
| `soma` | The last student, slim, bareheaded, never speaks | An odachi | Few cuts, all of them final. One draw, one answer. Phase 2 draws the short sword as well |

**They wear yellow** (the owner, 2026-12-31), each a shade of his own, and nobody else in the act does: that is how a sub-boss is known. The sky behind them is yellow too, so every dress is clearly darker or stronger than `#F4E6B0`, with black ink and a dark second colour.

**Their movement comes from the Combat Library** (`D:/GAME DEV/Combat Library`, described in [act2-motion-library.md](act2-motion-library.md)). Take real takes, splice and re-aim them; don't pose attacks from nothing.

| Id | Dress | Takes from |
| --- | --- | --- |
| `gonryu` | Ochre `#B8862B` under dark iron boards | Great Sword Pack, Pro Melee Axe Pack, `Bosses/Mutant Swiping` |
| `shizune` | Straw gold `#D9B85C`, lined with umber | Pro Melee Axe Pack and Great Sword Pack re-aimed to a long haft, `Polearm/Bayonet Stab` |
| `moro` | Amber `#D98E1F` cloth, sulphur `#E3C229` cable | Pro Magic Pack, `Bosses` |
| `nagi` | Saffron `#E09A1A`, a monk's robe | Pro Magic Pack |
| `soma` | Old gold `#9C7A22` with a lemon collar `#EAD46A` | Great Sword Pack, the draws of Pro Sword and Shield Pack |

## The checkpoints

| | Act I and II | Act III |
| --- | --- | --- |
| Roads | 4 each | 8 |
| Encounters on a road | 2 to 3 | 3, from `stretch5` on 4 |
| Waves on a road | 4 to 6 | 8 to 10 |
| Foes on a road | 9 to 17 | 22 to 30 |
| At once | 4 at most | 4 at most (memory, and the engagement rules) |

Every wave has a mini-boss, and half of a road's foes or more are mini-bosses. **None of them has been seen before** (the owner, 2026-12-31: other designs than in Acts I and II): no foe of the earlier acts stands on an Act III road. Their movement comes from the Combat Library as well. They wear black, iron and bone with one small mark in yellow, never a yellow dress.

| Id | Name | What is new about it | Takes from |
| --- | --- | --- | --- |
| `order_mirror` | Mirror Guard | A round bronze mirror for a shield: it sends back what is thrown at it | Pro Sword and Shield Pack |
| `order_stalker` | Eaves Stalker | Climbs, drops on Kage from above, throws knives from a ledge | Agile, Action Adventure Pack, `Bosses/Flip Kick` |
| `order_halberdier` | Order Halberdier | The longest reach on the roads; its rising cut hits who stands on a ledge | Pro Melee Axe Pack, `Polearm/Bayonet Stab` |
| `order_lamp` | Lamp Caster | A lamp on a pole; casts fire that lies on the floor and pushes Kage off a level | Pro Magic Pack |
| `order_powder` | Powder Bearer | Lobs powder kegs that Kage can pick up, or strike back, before they burst | Pro Magic Pack (throws), Unarmed, `Bosses/Mutant Swiping` |
| `order_dancer` | Vow Dancer | Barefoot, no weapon: kicks out of a swaying step that hides when they come | Capoeira |
| `order_breaker` | Hall Breaker | A great axe that breaks ledges' planks and guards | Pro Melee Axe Pack |
| `order_mute` | Mute Twin | Comes in twos; the pair strike on alternate beats and give no cry | Agile (`Sword Fight One`, `Thrust Slash`), Pro Sword and Shield Pack |

The rank and file is new too: `order_guard`, the **Fortress Guard**, takes the place of footman and runner.

### As built (SAN-356)

The waves are in `Rules/StageTable.ActThree.cs`, the arenas in `StageTable.ActThree.Arenas.cs`. `py Tools/kage_roads.py` checks both without Unity (`--waves` lists every wave).

| Road | About | Idea | Encounters, waves, foes | Mini-bosses | A wave takes | Arenas |
| --- | --- | --- | --- | --- | --- | --- |
| 1 The Outer Gate | Mirror Guard | Numbers. Alone, then with one guard, fair for bare hands; then more and more of them | 3, 8, 22 | 50 % | 63 s | Toll yard: a low ledge, one chain, crate and jar before the fight begins, open floor after |
| 2 The Barbican Stairs | Eaves Stalker | Climbing. From the road first, from over the stairs at the end | 3, 9, 22 | 59 % | 50 s | Two flights of stone and a perch on a chain |
| 3 The Hall of Records | Order Halberdier | Reach. He holds the aisle and hooks up through the shelves | 3, 9, 24 | 67 % | 55 s | One long gallery with a gap, at the height of his hook |
| 4 The Conduit Galleries | Lamp Caster | Numbers. Fire on the floor while a crowd presses | 3, 9, 28 | 57 % | 56 s | Two long pipes, one over the other |
| 5 The Pump House | Powder Bearer | Climbing. Kegs against high ground, both ways | 4, 10, 29 | 62 % | 49 s | Two towers and a cradle between; a high walk over the sump, with kegs to drop |
| 6 The Silent Belfry | Vow Dancer | Rhythm. Kicks out of the sway, on beams | 4, 10, 30 | 63 % | 44 s | Three beams, each shorter than the one below; three landings round the bell's shaft |
| 7 The Lord's Barracks | Hall Breaker | Numbers. The barracks turns out, and he takes the planks from under Kage | 4, 10, 30 | 60 % | 55 s | Bunks with a long one across; a row of three planks and a loft |
| 8 The Last Stair | Mute Twins, and all the others | Climbing. Everybody met on the way up | 4, 10, 29 | 83 % | 42 s | Two high landings over a low one; the stair that folds back on itself |

- **Laid out** by one rule: an encounter's 1500 px, then 500 px of empty road. The fight begins 700 px into a flat one and 320 px into an arena, 800 px in the first, where ledge, chain, crate and jar are learned in peace.
- **Who comes when.** The first wave of a road is its mini-boss alone (the Twins are two). Nobody comes before his own road. Three different ones in a wave only on roads 7 and 8. Never two Lamp Casters, never two Powder Bearers with a Stalker.
- **The two roads before one sub-boss.** The one of numbers (1, 4, 7) has more foes to a wave and ends on open road. The one of climbing (2, 5, 8) has more of its waves in arenas and ends in one.
- **An arena** lets Kage up to every ledge by a jump of 215 px at most, a leap or a climb. Ledges are no higher than 383 px where Halberdiers fight and 480 px where a Hall Breaker does, and the Twins never need a climb.
- **How hard a road is (SAN-358).** Measured with a weak player of the machine's who walks a whole road, his health put back on every frame and his losses added up: the bars he loses, over the bars he has there (one, and a quarter from each gate but the last). Act II's hardest road, its last, asks 7.2 times what he has. Against that, Act III's roads stand at 0.96, 1.06, 1.14, 1.17, 1.22, 1.16, 1.27 and 1.54 (3 to 5 walks each, 2027-01-01), and half the waves of a road are over within 54 to 71 s. Two things hold it there, both only for the roads: the health of the nine foes (`Tuning/health.json`), and the **breath** (`breaths` in `Tuning/engagement.json`): while two or more stand, nobody begins a blow for some frames after one has ended, longer after one that landed, and nobody hides behind his guard in them. It is longest on the first roads and shortest on the last. What their blows cost beside each other is set there too; alone they cost what `JsTables.ActThree.cs` says. Measure again with `ActThreeLooks.RoadsCommandLine` and `py Tools/kage_strain.py LABEL`.
- **How long a wave takes** is reckoned by `kage_roads.py`, not measured (measured, see above). Act I's four roads took 55.7 to 59.7 s a wave ([ADR-0010](adr/0010-js-content-tables-units-and-health-scale.md), 2026-12-30). Divided into their foes' health (over what defence lets through) that is 4.5 to 4.9 damage a second at x1, 4.76 on average. The same rate goes at the act's foes, with the damage of a player who puts every coin into the weapon he holds: he comes to the merchant with an empty purse, buys Kannuki with what the merchant adds to it, and raises it from there. With bare hands all the way it is 50 to 77 s. It takes every weapon for as good as Mumei, bare hands too, and knows nothing of ledges, mirrors or dodges.
- **Health at the gates (SAN-358).** Each time a gate opens, except the last of a road, Kage gets a quarter of his full health back in half a second: twice on roads 1 to 4, three times on roads 5 to 8. The bar lights and fills, "+58" or whatever a quarter of his health is stands over its end, and the gate is heard (`hud_gate_open`). The share is `gateHealShare` in `Tuning/health.json`. Whoever has his full health sees and hears nothing. Healing gear comes on top, and neither goes over the full. The prelude and the roads of Acts I and II give nothing back. It is in `StretchSession.HealAtGate`.
- **Memory.** The fullest is road 8 with all nine sets: about 293 MiB and 173 for Kage on a desktop, 135 and 108 on a phone, whose budget is 256.

## The arenas

Every road has one encounter in a **climbing arena**, and from `stretch5` on two. Inside its gates it has:

- **Ledges**: platforms Kage jumps up through, stands and fights on, and drops down through (crouch + jump).
- **Climbs**: marked places (a chain, a scaffold, a wall of studs) that carry him to a ledge too high to jump to.
- **Throwables**: things lying about that he picks up, carries and throws at foes: a crate, a lantern, a jar, a powder keg.

Foes use the ledges too. A foe that cannot climb never stands helpless under one: it waits out of reach, throws, or knocks him down. Flat fights, which is every existing stage, must play exactly as before.

## The weapons

The source is [the owner's page](reference/final-act-weapons/index.html) with its [prompts](reference/final-act-weapons/prompts.md): grip, moves, trait, reach and opener frames of each. Its numbers are targets for the prototype. Each has a sprite set `kage_<id>` and files of its own.

| Id | Name | Tier | Starts from family | Wins by | Price | Owner |
| --- | --- | --- | --- | --- | --- | --- |
| `kannuki` | Kannuki, gatebolt tonfa | rare | `twin` | walking in with blow after blow; a guard, or a whole string, opens the big kick | 1200 | Claude Sanjay |
| `hibari` | Hibari, jitte | rare | `katana` | catching and redirecting | 1500 | Claude Personal |
| `tetsugan` | Tetsugan, basalt kanabo | rare | `cleaver` | a brace that turns into a shove, a ram or a drop, and a deck that staggers | 1800 | Claude Fury ME |
| `yamaneko` | Yamaneko, wildcat claws | epic | `twin` | chasing a launch | 2600 | Claude Personal |
| `shiranui` | Shiranui, twinblade staff | epic | `spear` | a staff that never stops turning | 3000 | Claude Sanjay |
| `kurokiba` | Kurokiba, bearded masakari | epic | `cleaver` | fetching a foe who stands off or backs away | 3400 | Claude Fury ME |
| `nisshoku` | Nisshoku, eclipse crescents | legendary | `twin` | alternating sun and moon | 6000 | Claude Personal |
| `ryujin` | Ryūjin, dragon trident | legendary | `spear` | holding the space, catching whoever is in the air | 7000 | Claude Fury ME |
| `tenkai` | Tenkai, twin long swords | legendary | `tachi` | choosing the second strike | 8500 | Claude Sanjay |

The merchant sells all nine, and all nine can be used in Act III (the owner, 2026-12-31; his page had kept the legendary three for Act IV). The legendary ones are meant to be dear: a first clear of the act pays about 3,700 to 5,600 coins, so one of them takes savings.

### Their rage arts

Asked for by the owner on 2027-01-01. Same rules and tiers as the first phase's ([weapon-styles.md](weapon-styles.md#the-rage-arts)), no sheets of their own: each is cut out of the weapon's clips.

| Weapon | Art | Word | Frames | Damage | Backdrop | A kill on the screen |
| --- | --- | --- | --- | --- | --- | --- |
| Kannuki | Iron Gate 鉄門 (`IronGateArt`) | GATEBREAK | 162 | 30 | the arena, dimmed | none |
| Hibari | Lark's Turn 雲雀返 (`LarksTurnArt`) | VERDICT | 156 | 30 | the arena, dimmed | none |
| Tetsugan | Oni Bulwark 鬼岩 (`OniBulwarkArt`) | BEDROCK | 174 | 31 | the arena, dimmed | none |
| Yamaneko | Night Prowl 夜狩 (`NightProwlArt`) | FERAL | 240 | 36 | almost black, violet motes | none |
| Shiranui | Hundred Lanterns 百灯 (`HundredLanternsArt`) | SHIRANUI | 258 | 36 | marsh teal, jade motes | none |
| Kurokiba | Boar's Snare 黒牙罠 (`BoarsSnareArt`) | BLACK FANG | 264 | 37 | forge charcoal, embers | none |
| Nisshoku | Total Eclipse 皆既日蝕 (`TotalEclipseArt`) | ECLIPSE | 348 | 42 | `TotalEclipseScene` | `Hud.CrescentShutter.cs` |
| Ryūjin | Storm Sovereign 龍神降臨 (`StormSovereignArt`) | RYUJIN | 360 | 42 | `StormSovereignScene` | `Hud.StormSplit.cs` |
| Tenkai | Severed Horizon 天開断 (`SeveredHorizonArt`) | TENKAI | 372 | 44 | `SeveredHorizonScene` | `Hud.ScreenCleave.cs` |

### What a player can pay (SAN-358)

Reckoned with the game's own rules, each stage won once with a B. A road of the act then pays 215 coins and a sub-boss 470, and everything before the act 4,920 with the 250 of a new save. (All C: 195, 430 and 4,480. All S: 295, 645 and 6,610.) A lost fight still pays a quarter of the base. Every weapon of the second phase, the legendary ones too, is raised for the same coins: 320, 480, 630, 770, 930, 1,080, 1,230, together 5,440.

Coins in the purse when he spends nothing in the act but the 1,200 for Kannuki. In brackets: when he buys nothing at all.

| Where he stands | Paid since | Spent all he had before | Spent half (2,460) | Spent nothing | What that is enough for |
| --- | --- | --- | --- | --- | --- |
| At the merchant's | | 1,200 (all of it the merchant's) | 2,460 | 4,920 | A rare one for everybody; with half his coins any rare one; with all of them any epic one |
| After Gonryu | 900 | 900 (2,100) | 2,160 (3,360) | 4,620 (5,820) | Kannuki to level 3 (800) |
| After Shizune | 685 | 1,585 (2,785) | 2,845 (4,045) | 5,305 (6,505) | Half: Yamaneko as a second weapon. Nothing spent and nothing bought: Nisshoku |
| After Moro | 900 | 2,485 (3,685) | 3,745 (4,945) | 6,205 (7,405) | Half: Shiranui or Kurokiba instead. Nothing spent before: Nisshoku beside Kannuki |
| After Nagi | 685 | 3,170 (4,370) | 4,430 (5,630) | 6,890 (8,090) | All spent before: Yamaneko or Shiranui as a second weapon |
| After Soma | 900 | 4,070 (5,270) | 5,330 (6,530) | 7,790 (8,990) | Half and nothing bought: Nisshoku. Tenkai only for who saved from the first stage on and bought nothing |

- **Everybody can buy a rare one: this failed, and is mended.** Who put every coin into upgrades came to the merchant with 0 to about 700, and the cheapest weapon costs 1,200. Now the merchant fills the purse up to the price of his cheapest weapon, once, with the first clear of the prelude (`GameRules.MerchantsAdvance`). A short notice says so. Who has 1,200 or more gets nothing, a replay gives nothing, and no price and no other reward changed. A lower price would not have helped an empty purse, and a reward for everybody would have brought the legendary ones nearer for those who had saved.
- **The legendary ones are dear: holds.** Without savings from the earlier acts, and with Bs, none can be paid for in a first clear of this one. After that a replay pays half.
- **Nobody is sent back: holds.** Who arrives with nothing and puts everything into Kannuki has it at level 3 after Gonryu, 4 after Shizune, 5 after Moro and 6 after Nagi. All nine deal their blows' own damage at level 1, so a dear one is not needed to go on.

## Two phases of weapons

- **First phase**: the nine weapons of today. **Second phase**: the nine above.
- In `act3.*` only second-phase weapons can be held, and in every stage before it, the interludes included, only first-phase ones (the owner, 2027-01-01; until then the earlier acts took both). The Armory shows both phases everywhere, and buys and upgrades in both.
- Each phase remembers its own equipped weapon. Going into Act III and back never unequips anything.
- The soldier of the prelude takes the first-phase weapons for the story. The save keeps them: they stay owned and work in the earlier acts.
- With no second-phase weapon owned, Kage fights Act III with his bare hands. Whoever reaches the merchant can afford at least one rare weapon: he fills a short purse up to the price of the cheapest.

## The prelude

One short road, `interlude2.road`. A soldier of the Order stops Kage at the fortress toll and takes his weapons. He walks on with empty hands. At the end of the road the merchant opens his catalogue, and from then on the Armory shows its second phase. A line or two each on the existing dialogue box is enough: no new scene work. It pays no reward but what the merchant adds to a short purse ("What a player can pay"), and clearing it opens Act III.

**The road (SAN-334).** 24 m: the toll at 5 m, two Fortress Guards one after the other from 12 m to the gate at 16.5 m, the stall at 22 m. The two talks are road scenes of `story_script.json`. The soldier takes the weapons on the cue `kage_weapons`, which a skip applies too, and only this attempt's Kage loses them. The guards here have 60% of a Fortress Guard's health and attack less (`StageFoe`).

**The stall (SAN-335).** The end of the scene at his stall (`interlude2.road.merchant`), played or skipped, calls `StageWorld.ReachMerchant()`. If the story script has no such scene, the end of the walk does. Meeting him clears the road. The flow saves that ordinary clear, with what the merchant adds to a short purse, before opening the Armory on Second Phase alone. This one clear unlocks both Act III and the weapons, so quitting before the stall leaves the road to walk again and quitting in the catalogue leaves both open. Each purchase saves the payment, ownership and second weapon slot together. The earlier acts keep their phase choice.

Leaving goes straight to the Act III map, even on a replay. The first close records `storyFlags["merchant.catalogue"]` for the Armory reminder alone. Quitting before closing still lets the player see it on a replay. Replaying opens the same shop and grants nothing.

## The look

Light yellow where Act II is pink: the map's sky, moon, ground and drifting petals, the chapter's accents, the fallback background. Same layout language, same triangles and diamonds, same change between acts, opening from the middle. No tree and no detailed village: both were tried in earlier acts and taken out.

| Use | Colour |
| --- | --- |
| Sky of the map, top to bottom | `#A8883A`, `#D9BE72`, `#F4E6B0` |
| Sky behind the fights, top to bottom | `#D2AE4F`, `#EBD488`, `#F6EAB8`, with a sun `#FFFBEA` and low ridges `#DCC27A`, `#C4A55A` |
| Moon | `#FFF6D8` |
| Ground | `#4A3A14` |
| Petals, light and deep | `#FFF1C2`, `#E8C766` |

The map has to hold 14 places where it held 9.

## Working rules

- **No EditMode and no PlayMode tests at all**, by the owner's order for this act. Check C# with `py Tools/kage_compile.py`.
- The owner's Unity Editor may be open. Don't start a second one on this folder and don't close his.
- Write only the files your ticket names. Shared registries belong to the foundation tickets.
- Don't commit or push. The main agent reviews, commits and pushes.
