# ADR-0017: Content delivery with Addressables

- Status: Accepted (2026-12-29)
- Related: ADR-0015, ADR-0016, [sprite footprint](../sprite-footprint.md)

## Context

All 33 sprite sets lay in `Resources/Sprites`. Unity packs everything in a `Resources` folder into the player, so the first download held every fighter of both acts, whoever the player was about to meet. The Play Store limits the size of the base download, and a browser fetches the whole `.data` file before the title shows.

## Decision

**The sets come from Unity Addressables. Kage's core and the menus ship with the game. Every other weapon, boss and chapter is fetched when it is needed.**

| Group | Holds | Arrives |
|---|---|---|
| `CoreUI` | The menus' fonts, pictures, sounds and theme, the mix (`Content/CoreUI`) | With the game |
| `KageCore` | `kage`, `kage_bare`, `kage_lent`, the 33 Idle previews, and every sheet that a set of his borrows | With the game |
| `Weapon_<id>` | One of Kage's weapon sets | On demand |
| `Boss_<id>` | One sub-boss or boss | On demand |
| `Stage_<chapter>` | The road foes the player first meets in that chapter, one bundle each | On demand |

- **Nobody sorts assets by hand.** `KageEditor.ContentGroups` puts a set saved in `Content/Sprites` into its group by the rules above: `SpriteRoster` says whose weapon it is, the stage table says which stage brings a foe. It runs before each content build and when a set comes or goes.
- **What several sets use has its own bundles.** Kage's weapons borrow clips from his plain set. Left alone, Addressables would copy those sheets into each weapon's bundle. `ContentGroups` finds them by their references and gives all files with the same users one label, and `KageCore` is packed by label. A shared bundle goes when the last set that uses it goes.
- **Addressables counts the holds.** Each `StageSprites` has a `SpriteLoad` of its own for a set. It gives the hold back when the set has left its roster and no renderer shows it any more. The LRU budget works as before.
- **Three profiles.** They differ in where the on-demand groups come from. *Desktop*: beside the game. *Android*: each group is an on-demand asset pack (Play Asset Delivery, `com.unity.addressables.android`). *WebGL*: a CDN, at the profile's `CdnUrl`.
- **The game can't always wait for a file.** A browser has one thread, and an asset pack can't be waited for. `AddressableSprites.CanWait` says where it can. Where it can't, a set is asked for ahead of time, and `GameFlow` keeps the loading bar up until the stage's sets are there (since 2026-12-29; the pressed button spun before).
- **A download can fail.** A `SpriteLoad` asks three times, then goes on every 8 seconds. After the third time the player is asked: try again, or back to the map (`DownloadOverlay`). In the loadout the weapon he held stays in his hands, and a toast says that the new one is late.
- **The catalog ships with the player.** Player and content are built and put out together. The game asks no server at the start whether there is newer content.

A set that was never built is no failure. Its fighter is drawn by his parts, as before.

## Consequences

- A sprite set saved under `Resources` would be packed twice. Every player build looks through its scenes and `Resources` folders and stops when one holds a sheet, a set or a file of `CoreUI` (`ContentBuild`).
- In the Editor, Play mode reads the project's own assets ("Use Asset Database"), so there is nothing to build first. A hold given back frees nothing there. `StageSprites` unloads the sheets itself, in the Editor only.
- **The Editor reads sheets on the main thread** (`AddressableSprites.SheetsComeAlong` is false there), tens of milliseconds each. So no screen reads ahead while it is in use: the splash and the loading bar do the reading. Until 2026-12-29 the loadout read every weapon Kage owns in the background, and stuttered for seconds.
- The arena (`KageGame`) reads whole sets while the game stands still. It is left out of the Android and WebGL players.
- The fight's sounds, the voices and the bosses' music are still in `Resources` and still in the first download.

## Building

```
Unity -batchmode -buildTarget WebGL   -executeMethod KageEditor.ContentBuild.BuildWebGL   -buildOut Builds/WebGL -cdnUrl https://cdn.example.com/kage
Unity -batchmode -buildTarget Android -executeMethod KageEditor.ContentBuild.BuildAndroid -buildOut Builds/Android/KAGE.aab
Unity -batchmode                      -executeMethod KageEditor.ContentBuild.CheckReferences
```

The menu has the same under KAGE. The build log lists the size of every group (`[Content]`).

**The CDN.** A WebGL build writes the on-demand bundles to `ServerData/WebGL`, and once more in Brotli to `ServerData/WebGL-br`.

1. Upload the files of `ServerData/WebGL-br` to `<cdnUrl>/WebGL/`.
2. Send them with `Content-Encoding: br` and `Access-Control-Allow-Origin` for the game's page. A CDN that compresses by itself can take the plain files.
3. The names hold a hash, so they can be cached for good. Keep the old files up while players may still have the old page open.

`python Tools/webgl_serve.py Builds/WebGL ServerData/WebGL-br` plays such a build on this PC, with a slow CDN or a dead one if asked.

**Not possible yet: a whole WebGL player.** The Effekseer package (1808, from git) looks for its browser library under `/Effekseer/Plugins/WebGL/`. As a git package it lies under `Packages/org.effekseer.effekseerforunity/Plugins/WebGL/`, so its check finds none and stops every WebGL build. The content builds (`ContentBuild.Content`). For the player, the package has to be copied into `Packages/` with that path corrected in `Editor/EffekseerPluginSwitcher.cs`, and only the `4.0.19-64bit` library switched on.
