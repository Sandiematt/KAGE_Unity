# What the Armory lists (SAN-85, SAN-108)

The Armory has Weapons, Hairstyles, Armor and Helmets tabs. The gear lists come from `ArmoryListing` and `ArmoryView.Items`.

## The classes

- **(a) Implemented**: drawn on Kage in fights (a registered weapon family with its own drawing, an `ArmorVisuals` look, or the starter's own design), and the player can get it in the Prologue or Act I (starter, sold in the shop, or granted by an Act I stage in `JsTables.Stages`). Listed.
- **(b) Later act**: planned, with no Unity implementation yet: no drawing, no way to get it before a later act, or a stand-in for a family that is out of scope. Not listed.
- **(c) Placeholder**: enemy-only or retired JS gear that was never meant for the player. Not listed (it never was).

## One armour list, no Trophies section

The Armor tab shows one list: the starter and the seven shop armours, and the Act I reward armours (Ikazuchi-dō from Garan, Shiden Yoroi from Shiden) once the save owns them, and not before, so there is no locked "Trophy" card. The list goes by tier, so the reward armours stand between the epic and the Legendary ones. A worn reward armour is selected when the tab opens and can be equipped like any other. The trophy armours' data and old drawings (`ArmorLooksTrophies.cs`) stay, but they have no gear file: on his sprites Kage wears his own clothes with them, here and in a fight. The title's Trophies diamond and overlay (every boss stage and whether it has fallen) is a different feature and is unchanged.

## How the Armory shows him

Since 2026-12-25 the Hairstyles, Helmets and Armor tabs show the Kage of the fights: his sprites, in the gear he would wear ([ADR-0016](adr/0016-gear-on-the-sprite-kage.md)). Code: `ArmoryWorld`, `ArmoryScreen`.

- **The pose.** He stands in his Idle with the sword in its scabbard, from his empty-handed set (`kage_bare`). With a blade or a guard up, an arm or a sword would lie across the breastplate.
- **The row of armours.** A card is 240 px wide, and 370 px for the two Legendary ones, whose halo needs the room. The window holds six ordinary cards, or three and the two Legendary ones.
- **It turns in whole pages.** When the focus or the selection leaves the window, the row moves to the nearest place that shows that card and cuts no other. A card that the edge would cut stands there without its Kage.
- **Hairstyles and helmets** show one Kage, large: head, scarf and chest. His gear is drawn twice as fine there (`Sprites.Density` 2). Hair, cloth and tails move in the wind that is chosen.
- **Loading.** All three tabs share the one set. It is read in the background from the moment the Armory opens, and let go when it closes (`StudioSprites`). If a tab is opened before it is there, the cards show first and he fades in.
- **The Weapons tab** shows no Kage. It keeps the illustration of the blade.

The profile shows him with the weapon he has equipped, framed so that scarf and blade are in the picture (`ProfileKage`). The HUD medal and his portrait in the dialogue box are taken from the same drawings, and taken again when his gear changes (`StoryPortraits.Shoot`).

Pictures of the game show the tabs as described, and him in his gear ([review pictures](../Screenshots/review/kage-gear/README.md)). Nobody has used the screens by hand yet. What to try and the commands are in [ADR-0016](adr/0016-gear-on-the-sprite-kage.md#not-played-yet).

## Weapons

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

## Hairstyles

Spike, Messy Layers, Low Ponytail, Topknot (Samurai), Long Flowing and Undercut are available from the start. Selecting an ink silhouette saves the style and shows it on the live preview. Calm, Breeze and Gust adjust the preview wind. Every armor can be worn with every style. Each one is a **head piece** with locks and tails that swing (`Resources/Kage/Gear/Head/<id>.bytes`), on the same drawn head in the gallery, the profile and combat. Existing saves default to Spike.

## Helmets

The Helmets tab groups fourteen helmets by tier and shows the combat bonuses for each one. Common uses charcoal, Rare uses tidal blue, Epic uses amethyst, Trophy uses antique gold, and Legendary uses ember orange. Selecting a helmet equips it in the same saved head slot as a hairstyle, and it is a head piece as they are. Opening either gallery previews its first item when the equipped headwear belongs to the other gallery.

Helmet health scales the total from Kage's level and armor. Damage, movement speed and Rage bonuses add to the corresponding armor perks. Both Legendary helmets regenerate health in combat. Landing a critical hit or parrying an enemy makes that enemy lose a percentage of its own max HP for four seconds. Each trigger refreshes the duration. Cinder Fox restores 2% per second and drains 1.5% per second. Ash Dragon restores 1% per second and drains 2% per second.

## Armour

| Item | Where from | Drawing | Class | Armory |
| --- | --- | --- | --- | --- |
| Shinobi Garb (`tachibana_yoroi`) | starter | gear | (a) | listed |
| Ronin, Yami, Shinsen, Raikō, Kagehira, Yūrei, Mugen Armor | shop 400 to 4200 (Mugen also 25 gems) | gear | (a) | listed |
| Ikazuchi-dō | Act I, Garan | old drawing alone, no gear | (a) | listed once owned, between the epic and the Legendary armours |
| Shiden Yoroi | Act I, Shiden | old drawing alone, no gear | (a) | listed once owned, between the epic and the Legendary armours |
| Shirabe-dō | "Defeat Sayo" (later act) | drawn, kept | (b) | removed |
| Kasane Haori | "Defeat Kasane" (later act) | drawn, kept | (b) | removed |
| Tetsumon-dō | "Defeat Gonryu" (later act) | drawn, kept | (b) | removed |
| Kudamaki-dō | "Defeat Moro" (later act) | drawn, kept | (b) | removed |
| Mei-En Garb | "Defeat Akari" (later act) | drawn, kept | (b) | removed |
| Kysmei Robe | "Finish the Epilogue" | drawn, kept | (b) | removed |
| Kurokumo Yoroi | "Finish the Epilogue" | drawn, kept | (b) | removed |
| Shinsei Yoroi | "Finish the Epilogue in New Game+" | drawn, kept | (b) | removed |
| Kawa-dō, Hai Haori, Kasumi Shroud, Sōryo-e, Kozane-dō, Raiun Mantle, Shikkō Garb, Ō-sode Yoroi, Kurogane-dō, Gōka Yoroi | foes only, retired | | (c) | never listed |

"Gear" is a file in `Resources/Kage/Gear/Armor`, written by its model in `Tools/armor_art/gear`. `ArmoryListing.Drawn` still asks for the old look (`ArmorVisuals.Has`) and not for that file.

## Counts

The current campaign offers nine weapons, six hairstyles, fourteen helmets and ten armors, including two reward armors.

## Withheld weapons

The owner removed four boss weapons for now (Shinsen is meant to come only after Act 2 or 3): Shinsen, Raikō no Tachi, Kagehira & Yūrei and Mugen no Ha. `GameRules.IsWithheld` names them. A stage reward never grants them, the Armory and the loadout's weapon row never list them, and `ArmoryListing.Classify` reports them as (b). The table rows, the weapon families and the foes' own copies of the blades (Raikon still fights with his tachi) are untouched. Delete an id from `WithheldWeapons` in `GameRules.Campaign.cs` to turn one back on.

## Turning an item back on

Give the item a drawing and a way to get it in a stage's `reward` (or the shop), and `ArmoryListing.Classify` reports it as (a): nothing in the Armory changes. The one explicit exception is `ArmoryListing.StandIns` (Iwakudaki, until a hammer family exists).
