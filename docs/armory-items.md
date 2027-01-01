# What the Armory lists (SAN-85, SAN-108, SAN-328)

The Armory has Weapons, Hairstyles, Armor and Helmets tabs. The gear lists come from `ArmoryListing` and `ArmoryView.Items`.

## The classes

- **(a) Implemented** gear has a registered weapon family, an `ArmorVisuals` look or the starter's own design. The player starts with it, can buy it or can earn it in the campaign. The merchant's weapons count even while they borrow another weapon's sprites.
- **(b) Later act**: planned, with no Unity implementation yet: no drawing, no way to get it before a later act, or a stand-in for a family that is out of scope. Not listed.
- **(c) Placeholder**: enemy-only or retired JS gear that was never meant for the player. Not listed (it never was).

## One armour list, no Trophies section

The Armor tab shows one list: the starter and the seven shop armours, and the Act I reward armours (Ikazuchi-dō from Garan, Shiden Yoroi from Shiden) once the save owns them, and not before, so there is no locked "Trophy" card. The list goes by tier, so the reward armours stand between the epic and the Legendary ones. A worn reward armour is selected when the tab opens and can be equipped like any other. The two reward armours of Act I have gear of their own since 2026-12-29, like the shop's. The trophies of the later acts have only data and old drawings (`ArmorLooksTrophies.cs`). The title's Trophies diamond and overlay (every boss stage and whether it has fallen) is a different feature and is unchanged.

## How the Armory shows him

Since 2026-12-25 the Hairstyles, Helmets and Armor tabs show the Kage of the fights: his sprites, in the gear he would wear ([ADR-0016](adr/0016-gear-on-the-sprite-kage.md)). Since 2026-12-29 the Weapons tab does too, showing him holding the previewed weapon in his equipped gear. Code: `ArmoryWorld`, `ArmoryScreen`.

- **The pose.** On Hairstyles, Helmets and Armor he stands in his Idle with the sword in its scabbard, from his empty-handed set (`kage_bare`). With a blade or a guard up, an arm or a sword would lie across the breastplate. On Weapons he stands in the previewed weapon's own Idle sprite set (`SpriteRoster.KageSet`), wearing his equipped armour and headwear, framed so scarf, weapon tip and headwear fit in the preview area.
- **The row of armours.** A card is 240 px wide, and 370 px for the two Legendary ones, whose halo needs the room. The window holds six ordinary cards, or three and the two Legendary ones.
- **It turns in whole pages.** When the focus or the selection leaves the window, the row moves to the nearest place that shows that card and cuts no other. A card that the edge would cut stands there without its Kage.
- **Hairstyles and helmets** show one Kage, large: head, scarf and chest. His gear is drawn twice as fine there (`Sprites.Density` 2). Hair, cloth and tails move in the wind that is chosen.
- **Loading.** Hairstyles, Helmets and Armor share `kage_bare`; the Weapons tab loads the selected weapon's own sprite set. Only one set is held in memory at a time: switching weapons or tabs destroys the previous studio fighter and releases the old set before reading the next in the background (`StudioSprites`), and everything is let go when the Armory closes. While a set reads, the cards or weapon illustration show first and Kage fades in.
- **The Weapons tab** shows the current sprite Kage holding the previewed weapon in front of that weapon's flat dark shadow silhouette (`big_w_*` rendered through `ArmoryBladeSway` with a soft penumbra and subtle backlit crimson rim so it reads over both the red sun and the dark backdrop beside it, without colour, lines or highlights); the old ghost silhouette (`armory_ghost`) and coloured background blade are gone.

The profile shows him with the weapon he has equipped, framed so that scarf and blade are in the picture (`ProfileKage`). Campaign sub-boss cards show each foe's current sprite set (`ProfileKage.EnsureFoe`), loaded one at a time in the background and released on close. The HUD medal (`HudPortrait`) and dialogue portraits (`StoryPortraits.Shoot`) use Kage's dressed sprites and each sprite foe's current Idle sprite.

The [review pictures](../Screenshots/review/kage-gear/README.md) show Kage in his gear before the phase switch was added. What to try and the commands are in [ADR-0016](adr/0016-gear-on-the-sprite-kage.md#not-played-yet).

## Weapons

The switch above the weapon details opens **First Phase** or **Second Phase**. Q and E or the shoulder buttons visit them in order, then Hairstyles, Armor and Helmets. Until the road beyond Akari's court is cleared, the second phase shows nine silhouettes and a merchant hint. Dev mode opens both phases immediately.

Each phase marks its own equipped weapon. From a loadout the Armory opens on the phase of its act: Second Phase for Act III, First Phase for every act before it. The other phase still allows purchases and upgrades there, but nothing in it can be equipped for that stage. Without a second-phase weapon Kage fights Act III bare-handed. From the title, results or merchant any owned weapon can be equipped: it goes into its own phase's slot, and the menus show Kage with the one chosen last. **Use** takes up the other phase's remembered weapon ([save rules](adr/0009-save-schema-and-dev-mode.md#notes-from-the-implementation-2026-12-31-san-313-two-phases-of-weapons)).

At the [stall](act3-design.md#the-prelude), `OpenCatalogue` shows Second Phase alone. Buying here or in the Armory equips the purchase in the second slot immediately. Back asks once per visit before leaving empty-handed if the player could afford a weapon. The catalogue closes to the map without a results screen.

### First Phase

In the order of the Armory: by tier, and inside a tier by price. Yari and Yamigama changed places on 2026-12-29 (`GameRules.WeaponTiers`, `WeaponPrices`).

| Item | Where from | Family | Class | Armory |
| --- | --- | --- | --- | --- |
| Mumei | starter (Unity's own row, 2026-11-23) | katana, common | (a) | listed |
| Kagetsu | shop 300 (was the starter) | katana, rare | (a) | listed |
| Tsubame | shop 450 | twin blades, rare | (a) | listed |
| Shizuka | shop 1100 | katana, epic | (a) | listed |
| Onikiri | shop 1400 | cleaver, epic | (a) | listed |
| Mizuchi | shop 1700 | spear, epic | (a) | listed |
| Yamigama | shop 2100 (the JS table says 2600) | chain sickle, epic | (a) | listed |
| Yari | shop 2600 (Unity's own row) | glaive, legendary | (a) | listed |
| Iwakudaki | shop 3200 | hammer (its own style and smash string over the cleaver set), legendary | (a) | listed |
| Raikō no Tachi | Act I boss (Raikon) | heavy tachi | (b) withheld | removed: Raikon no longer grants it (owner, 2026-11-23) |
| Shinsen | boss weapon, "Defeat Akari" (later act) | katana | (b) | removed |
| Kagehira & Yūrei | boss weapon, "Defeat Akari" (later act) | twin blades | (b) | removed |
| Mugen no Ha | "Finish the Epilogue" | katana | (b) | removed |
| Bare Hands | what Kage fights with when no weapon is held | fists | fallback | never an item |
| 30 foe weapons (Shadow Daggers, Chain Hook, Raider Cleaver, Bokken, ...) | foes only | | (c) | never listed |

### Second Phase

All nine [merchant weapons](act3-design.md#the-weapons) are class (a) (`JsTables.SecondPhaseRows`, `GameRules.WeaponTiers`, `GameRules.WeaponPrices`). They unlock when the prelude road (`interlude2.road`, *Empty Hands*) is cleared — or immediately in dev mode — and are sold in the merchant's catalogue and the Armory's Second Phase tab. The three legendary weapons use the same rainbow tier line as Yari and Iwakudaki.

| Item | Where from | Family | Class | Armory |
| --- | --- | --- | --- | --- |
| Kannuki (Tonfa) | merchant / Second Phase shop 1200 | twin blades (`twin`), rare | (a) | listed |
| Hibari (Jitte) | merchant / Second Phase shop 1500 | katana (`katana`, one-handed grip), rare | (a) | listed |
| Tetsugan (Kanabo) | merchant / Second Phase shop 1800 | cleaver (`cleaver`), rare | (a) | listed |
| Yamaneko (Claws) | merchant / Second Phase shop 2600 | twin blades (`twin`), epic | (a) | listed |
| Shiranui (Twinblade staff) | merchant / Second Phase shop 3000 | spear (`spear`), epic | (a) | listed |
| Kurokiba (Axe) | merchant / Second Phase shop 3400 | cleaver (`cleaver`), epic | (a) | listed |
| Nisshoku (Crescents) | merchant / Second Phase shop 6000 | twin blades (`twin`), legendary | (a) | listed |
| Ryūjin (Trident) | merchant / Second Phase shop 7000 | spear (`spear`), legendary | (a) | listed |
| Tenkai (Twin Swords) | merchant / Second Phase shop 8500 | two long swords (`tachi`, one in each hand), legendary | (a) | listed |

All nine have their CoreUI tile/icon/illustration art (`ui_w_<id>`, `icon_w_<id>`, `big_w_<id>`) and their own built sprite sets (`kage_<id>` in `SpriteRoster.KageWeapons`). If a set is ever missing, `SpriteRoster.KageSet` falls back to that family's nearest First Phase stand-in.

## Hairstyles

Spike, Messy Layers, Topknot (Samurai), Long Flowing and Undercut are available from the start. Low Ponytail was taken out on 2026-12-29, and a save that wore it goes back to Spike. Selecting an ink silhouette saves the style and shows it on the live preview. Calm, Breeze and Gust adjust the preview wind. Every armor can be worn with every style. Each one is a **head piece** with locks and tails that swing (`Resources/Kage/Gear/Head/<id>.bytes`), on the same drawn head in the gallery, the profile and combat. Existing saves default to Spike.

## Helmets

The Helmets tab groups fourteen helmets by tier and shows the combat bonuses for each one. Common uses charcoal, Rare uses tidal blue, Epic uses amethyst, Trophy uses antique gold, and Legendary uses ember orange. Every tier has its price (`Hairstyles.HelmetPrices`, the owner's order of 2026-12-29): common 250, rare 700, epic 1400, trophy 2200, legendary 3200 coins. It stands beside the tier's name and on each helmet that is not owned. Selecting one of those only tries it on; **Buy** takes the price and keeps it on. Selecting an owned helmet equips it. Owned helmets are in the save (`owned.helmets`). A save from before the prices keeps the helmet worn then, and dev mode owns them all.

Helmet health scales the total from Kage's level and armor. Damage, movement speed and Rage bonuses add to the corresponding armor perks. Both Legendary helmets regenerate health in combat. Landing a critical hit or parrying an enemy makes that enemy lose a percentage of its own max HP for four seconds. Each trigger refreshes the duration. Cinder Fox restores 2% per second and drains 1.5% per second. Ash Dragon restores 1% per second and drains 2% per second.

## Armour

| Item | Where from | Drawing | Class | Armory |
| --- | --- | --- | --- | --- |
| Shinobi Garb (`tachibana_yoroi`) | starter | gear | (a) | listed |
| Ronin, Yami, Shinsen, Raikō, Kagehira, Yūrei, Mugen Armor | shop 400 to 4200 (Mugen also 25 gems) | gear | (a) | listed |
| Ikazuchi-dō | Act I, Garan | gear | (a) | listed once owned, between the epic and the Legendary armours |
| Shiden Yoroi | Act I, Shiden | gear | (a) | listed once owned, between the epic and the Legendary armours |
| Shirabe-dō | "Defeat Sayo" (later act) | drawn, kept | (b) | removed |
| Kasane Haori | "Defeat Kasane" (later act) | drawn, kept | (b) | removed |
| Tetsumon-dō | "Defeat Gonryu" (later act) | drawn, kept | (b) | removed |
| Kudamaki-dō | "Defeat Moro" (later act) | drawn, kept | (b) | removed |
| Mei-En Garb | "Defeat Akari" (later act) | drawn, kept | (b) | removed |
| Kysmei Robe | "Finish the Epilogue" | drawn, kept | (b) | removed |
| Kurokumo Yoroi | "Finish the Epilogue" | drawn, kept | (b) | removed |
| Shinsei Yoroi | "Finish the Epilogue in New Game+" | drawn, kept | (b) | removed |
| Kawa-dō, Hai Haori, Kasumi Shroud, Sōryo-e, Kozane-dō, Raiun Mantle, Shikkō Garb, Ō-sode Yoroi, Kurogane-dō, Gōka Yoroi | foes only, retired | | (c) | never listed |

"Gear" is a file in `Resources/Kage/Gear/Armor`, written by its model in `Tools/armor_art/gear`. Since 2026-12-29 each one is a whole outfit that replaces Kage's own dress ([ADR-0016](adr/0016-gear-on-the-sprite-kage.md#amendment-2026-12-29-an-armour-is-a-whole-outfit)):

| Armour | What he wears | Scarf |
| --- | --- | --- |
| Shinobi Garb | fitted black with crimson piping, a flat belt with a steel plate, bound calves | crimson |
| Ronin | torn vest, one iron shoulder, moss-grey patched trousers, straw-bound shins, rope and old leather | faded rust |
| Yami | a runner's skin of indigo, faceted shards on shoulder, thigh and shin | dusk blue |
| Shinsen | white haori with crimson teeth, indigo trousers tied below the knee, white wrapped shins | crimson |
| Raikō | obsidian and gold, raised hawk wings, gilded lames on the thigh, a beak over each knee | storm gold |
| Kagehira | crimson scales to the thigh, wine-black trousers, steel greaves with a fin | crimson |
| Ikazuchi-dō | black iron lames from neck to thigh, square shoulders, ember lightning in the cracks | crimson |
| Shiden Yoroi | a midnight riding coat lined with violet, one white bolt, silver greaves | crimson |
| Yūrei | a rib cage over a burning soul, a horned death mask on the shoulder, a shroud torn to strips that end in blue fire | ghost white |
| Mugen | black scale with glowing seams, the eclipse on shoulder and belt, fangs, a crystal mantle | void violet |

 `ArmoryListing.Drawn` still asks for the old look (`ArmorVisuals.Has`) and not for that file.

## Counts

The current campaign offers eighteen weapons in two phases of nine, five hairstyles, fourteen helmets and ten armors, including two reward armors.

## Withheld weapons

The owner removed four boss weapons for now (Shinsen is meant to come only after Act 2 or 3): Shinsen, Raikō no Tachi, Kagehira & Yūrei and Mugen no Ha. `GameRules.IsWithheld` names them. A stage reward never grants them, the Armory and the loadout's weapon row never list them, and `ArmoryListing.Classify` reports them as (b). The table rows, the weapon families and the foes' own copies of the blades (Raikon still fights with his tachi) are untouched. Delete an id from `WithheldWeapons` in `GameRules.Campaign.cs` to turn one back on.

## Turning an item back on

Give the item a drawing and a way to get it in a stage's `reward` or the shop. `ArmoryListing.Classify` then reports it as (a). `ArmoryListing.StandIns` is empty. Iwakudaki has its own drawing and belongs to the cleaver family.
