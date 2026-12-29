# Weapon Art Pipeline (`Tools/weapon_art`)

Generates the 27 weapon UI images in `Assets/Kage/Content/CoreUI/UI/Img/` (`big_w_*`, `ui_w_*`, `icon_w_*`) for all nine listed Armory weapons directly from their real in-game Blender models in `Tools/kage_combat/` (cel-shaded and inked, orthographic, transparent RGBA):

- `mumei` — `look.drawn_katana`
- `kagetsu` — `characters.kage_blades_parts.Kagetsu` (+ crimson pommel cords)
- `tsubame` — `characters.kage_tsubame_parts.tsubame` (single blade for `ui_w`/`icon_w`, crossed pair for `big_w`)
- `shizuka` — `characters.kage_blades_parts.Shizuka` (+ violet pommel cords)
- `onikiri` — `characters.kage_onikiri_parts.onikiri`
- `mizuchi` — `characters.kage_mizuchi_parts.tide_spear` (+ blue silk streamer)
- `yamigama` — `characters.kage_yamigama_parts.reaper_sickle`, `weight`, and chain links
- `nichirin` — `characters.kage_nichirin_parts.sun_glaive`
- `iwakudaki` — `characters.kage_iwakudaki_parts.iwakudaki`

## How to run

1. Render the high-resolution orthographic masters headless with Blender 5.2 (requires no FBX motion takes):

```powershell
& "C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" -b --factory-startup --python-exit-code 1 -P Tools/weapon_art/render_weapons.py -- --out D:/kage_renders/ui/masters
```

2. Compose the 27 UI PNGs at their exact game dimensions, framing, and diagonal angles, and generate the before/after contact sheet beside the in-game sprites:

```powershell
python Tools/weapon_art/compose_art.py --masters D:/kage_renders/ui/masters --before D:/kage_renders/ui/before --sheet D:/kage_renders/ui/weapons_before_after.png
```

All existing `.meta` files and filenames are preserved untouched (`big_w_*` at `1800x900` horizontal aligned to the `ArmoryBladeSway` pivot, `ui_w_*` diagonal at each file's exact dimensions, `icon_w_*` diagonal at `300x174` / `512x256` for `nichirin`).
