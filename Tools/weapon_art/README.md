# Weapon Art Pipeline (`Tools/weapon_art`)

Generates the weapon UI images in `Assets/Kage/Content/CoreUI/UI/Img/` (`big_w_*`, `ui_w_*`, `icon_w_*`) and their `.meta` files directly from the real in-game Blender models in `Tools/kage_combat/` (cel-shaded and inked, orthographic, transparent RGBA).

All weapon entries live in `Tools/weapon_art/catalog.py` (`CATALOG`).

## Adding the next Phase 2 weapon

Once `Tools/kage_combat/characters/kage_<id>_parts.py` exists, add **one line** to `CATALOG` in `Tools/weapon_art/catalog.py`:

```python
"<id>": WeaponSpec("kage_<id>_parts", "<model_fn>", "<CostumeClass>", ink=0.45, pivot=(0.0, 0.0), ui_size=(392, 230), angle=30.0, big_span=(740, 260), sprite_folder="Kage<Id>", ref="NN-<id>.png"),
```

(For paired weapons, pass `pair=(front_loc, front_rot_deg, back_loc, back_rot_deg, back_dim), pair_ui=True` as `kannuki` does.) Where the two are not alike, `fn_back` names the model of the back one, as with `nisshoku`: the sun in front, the moon behind.

Then run Blender + compose into a temporary master folder outside the repo:

```powershell
& "C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" -b --factory-startup --python-exit-code 1 -P Tools/weapon_art/render_weapons.py -- --out "$env:TEMP/kage_weapon_masters" --weapons <id>
py Tools/weapon_art/compose_art.py --masters "$env:TEMP/kage_weapon_masters" --weapons <id> --review Screenshots/review/act3-weapons/armory.png
```

`compose_art.py` preserves existing `.meta` files and generates fresh `.meta` files (fresh GUID, `UiTexturePostprocessor` settings) for any new PNGs.
