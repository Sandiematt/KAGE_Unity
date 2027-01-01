"""Single-source catalog for the Armory weapon art pipeline (Tools/weapon_art).

Adding a new weapon whose Blender model exists in Tools/kage_combat/characters/kage_<id>_parts.py
is ONE line in CATALOG below (see README.md).
"""
from dataclasses import dataclass
from typing import Optional, Tuple

# Pair layout: (front_loc, front_rot_deg, back_loc, back_rot_deg, back_dim)
PairLayout = Tuple[
    Tuple[float, float, float],
    Tuple[float, float, float],
    Tuple[float, float, float],
    Tuple[float, float, float],
    float,
]


@dataclass(frozen=True)
class WeaponSpec:
    # Blender model lookup (None for bespoke Phase 1 flat-pen builders in render_weapons.py)
    module: Optional[str] = None
    fn: Optional[str] = None
    costume: Optional[str] = None
    ink: float = 0.45
    pivot: Tuple[float, float] = (0.0, 0.0)
    rot_deg: Tuple[float, float, float] = (0.0, 0.0, 0.0)
    # Optional pair layout. When pair_ui=False (tsubame), big_w uses "<id>_pair" and ui_w/icon_w use "<id>".
    # When pair_ui=True (kannuki, yamaneko, nisshoku), all three outputs use the paired render.
    pair: Optional[PairLayout] = None
    pair_ui: bool = False
    pair_pivot: Optional[Tuple[float, float]] = None
    fn_back: Optional[str] = None              # the back one's own model, where the two are not alike (nisshoku: sun in front, moon behind)
    extra: Optional[str] = None
    # Output framing (compose_art.py)
    ui_size: Tuple[int, int] = (392, 230)
    icon_size: Tuple[int, int] = (300, 174)
    angle: float = 30.0
    big_mode: str = "pivot"                    # "pivot" or "center"
    big_span: Tuple[int, int] = (740, 260)     # (target_w/max_w, max_h) in 1800x900
    big_pos: Tuple[int, int] = (525, 450)      # (px, py) for pivot or (cx, cy) for center
    sprite_folder: Optional[str] = None
    ref: Optional[str] = None                  # filename under docs/reference/final-act-weapons/


# Phase 1 (first nine weapons) + Phase 2 (add one line here as each model finishes)
CATALOG = {
    # ---- Phase 1 ----
    "mumei": WeaponSpec(
        extra="mumei", pivot=(0.36, 0.0),
        ui_size=(392, 230), icon_size=(300, 174), angle=34.0,
        big_mode="pivot", big_span=(740, 240), big_pos=(525, 450), sprite_folder="KageCombat",
    ),
    "kagetsu": WeaponSpec(
        extra="kagetsu", pivot=(0.36, 0.0),
        ui_size=(392, 230), icon_size=(300, 174), angle=31.0,
        big_mode="pivot", big_span=(740, 260), big_pos=(525, 450), sprite_folder="KageKagetsu",
    ),
    "tsubame": WeaponSpec(
        "kage_tsubame_parts", "tsubame", "Tsubame", ink=0.36, pivot=(3.2, 0.0),
        pair=((0.0, -3.0, -1.8), (0.0, -5.0, 0.0), (1.0, 3.0, 3.4), (0.0, 10.0, 0.0), 0.86),
        pair_ui=False, pair_pivot=(3.2, 0.8),
        ui_size=(302, 219), icon_size=(300, 174), angle=32.0,
        big_mode="pivot", big_span=(590, 340), big_pos=(525, 450), sprite_folder="KageTsubame",
    ),
    "shizuka": WeaponSpec(
        extra="shizuka", pivot=(0.36, 0.0),
        ui_size=(429, 233), icon_size=(300, 174), angle=29.0,
        big_mode="pivot", big_span=(770, 260), big_pos=(525, 450), sprite_folder="KageShizuka",
    ),
    "onikiri": WeaponSpec(
        "kage_onikiri_parts", "onikiri", "Onikiri", ink=0.58, pivot=(4.2, -1.0),
        ui_size=(544, 350), icon_size=(300, 174), angle=28.0,
        big_mode="pivot", big_span=(890, 280), big_pos=(525, 450), sprite_folder="KageOnikiri",
    ),
    "mizuchi": WeaponSpec(
        "kage_mizuchi_parts", "tide_spear", "Mizuchi", ink=0.58, pivot=(0.0, 0.0), extra="mizuchi_silk",
        ui_size=(994, 444), icon_size=(300, 174), angle=24.0,
        big_mode="center", big_span=(1640, 320), big_pos=(880, 450), sprite_folder="KageMizuchi",
    ),
    "yamigama": WeaponSpec(
        "kage_yamigama_parts", "reaper_sickle", "Yamigama", ink=0.55, pivot=(6.0, 0.0),
        rot_deg=(180.0, 0.0, 0.0), extra="yamigama_chain",
        ui_size=(265, 288), icon_size=(300, 174), angle=22.0,
        big_mode="center", big_span=(920, 700), big_pos=(900, 450), sprite_folder="KageYamigama",
    ),
    "nichirin": WeaponSpec(
        "kage_nichirin_parts", "sun_glaive", "Nichirin", ink=0.60, pivot=(0.0, 0.0),
        ui_size=(1024, 512), icon_size=(512, 256), angle=25.0,
        big_mode="center", big_span=(1620, 320), big_pos=(880, 450), sprite_folder="KageNichirin",
    ),
    "iwakudaki": WeaponSpec(
        "kage_iwakudaki_parts", "iwakudaki", "Iwakudaki", ink=0.62, pivot=(0.0, 0.0),
        ui_size=(667, 397), icon_size=(300, 174), angle=26.0,
        big_mode="center", big_span=(1420, 460), big_pos=(900, 450), sprite_folder="KageIwakudaki",
    ),

    # ---- Phase 2 (one line per finished model) ----
    "kannuki": WeaponSpec("kage_kannuki_parts", "kannuki", "Kannuki", ink=0.26, pivot=(5.0, 2.5), pair=((0.0, -3.5, 0.0), (0.0, 0.0, 0.0), (4.6, 3.5, 11.8), (0.0, 0.0, 0.0), 0.90), pair_ui=True, ui_size=(302, 219), angle=33.0, big_span=(580, 310), sprite_folder="KageKannuki", ref="01-kannuki.png"),
    "hibari": WeaponSpec("kage_hibari_parts", "jitte", "Hibari", ink=0.31, pivot=(3.5, 0.0), rot_deg=(12.0, 0.0, 0.0), extra="hibari_tassel", ui_size=(392, 230), angle=31.0, big_span=(740, 260), sprite_folder="KageHibari", ref="02-hibari.png"),
    "tetsugan": WeaponSpec("kage_tetsugan_parts", "tetsugan", "Tetsugan", ink=0.38, pivot=(19.4, 0.0), rot_deg=(0.0, 0.0, -37.0), ui_size=(544, 350), angle=30.0, big_mode="center", big_span=(1180, 420), big_pos=(900, 450), sprite_folder="KageTetsugan", ref="03-tetsugan.png"),
    "yamaneko": WeaponSpec("kage_yamaneko_parts", "yamaneko", "Yamaneko", ink=0.22, pivot=(0.0, 5.2), pair=((0.0, -3.5, 0.0), (0.0, 0.0, 0.0), (1.4, 3.5, 10.6), (0.0, 0.0, 0.0), 0.94), pair_ui=True, ui_size=(302, 219), angle=16.0, big_span=(590, 320), sprite_folder="KageYamaneko", ref="04-yamaneko.png"),
    "shiranui": WeaponSpec("kage_shiranui_parts", "staff", "Shiranui", ink=0.44, pivot=(8.0, 0.0), ui_size=(994, 444), angle=25.0, big_mode="center", big_span=(1620, 360), big_pos=(900, 450), sprite_folder="KageShiranui", ref="05-shiranui.png"),
    "kurokiba": WeaponSpec("kage_kurokiba_parts", "kurokiba", "Kurokiba", ink=0.42, pivot=(17.0, 0.0), ui_size=(544, 350), angle=44.0, big_mode="center", big_span=(1240, 520), big_pos=(900, 450), sprite_folder="KageKurokiba", ref="06-kurokiba.png"),
    "nisshoku": WeaponSpec("kage_nisshoku_parts", "sun", "Nisshoku", ink=0.30, pivot=(0.0, 0.0), pair=((0.0, -4.0, 0.0), (0.0, 0.0, 180.0), (22.0, 4.0, -9.0), (0.0, 0.0, 180.0), 1.0), pair_ui=True, fn_back="moon", ui_size=(392, 288), angle=0.0, big_mode="center", big_span=(1100, 560), big_pos=(900, 450), sprite_folder="KageNisshoku", ref="07-nisshoku.png"),
    "ryujin": WeaponSpec("kage_ryujin_parts", "dragon_trident", "Ryujin", ink=0.44, pivot=(0.0, 0.0), ui_size=(994, 444), angle=25.0, big_mode="center", big_span=(1620, 360), big_pos=(900, 450), sprite_folder="KageRyujin", ref="08-ryujin.png"),
    "tenkai": WeaponSpec("kage_tenkai_parts", "kuro", "Tenkai", ink=0.36, pivot=(0.0, 0.0), pair=((-20.0, -4.0, -12.5), (0.0, -32.0, 0.0), (20.0, 4.0, -12.5), (0.0, -32.0, 180.0), 1.0), pair_ui=True, fn_back="shiro", ui_size=(667, 397), angle=0.0, big_mode="center", big_span=(1300, 640), big_pos=(900, 450), sprite_folder="KageTenkai", ref="09-tenkai.png"),
}

PHASE1_WEAPONS = [
    "mumei", "kagetsu", "tsubame", "shizuka", "onikiri",
    "mizuchi", "yamigama", "nichirin", "iwakudaki",
]

PHASE2_WEAPONS = [wid for wid in CATALOG if wid not in PHASE1_WEAPONS]
