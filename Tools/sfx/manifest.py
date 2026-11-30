"""KAGE sound effects: every clip generated with ElevenLabs Sound Effects v3.

Each row is (key, folder, variants, seconds, prompt). A key with several variants is saved as
<key>_01.wav, <key>_02.wav ...; a single one as <key>.wav. Folders sit under
Assets/Kage/Resources/Audio/SFX/. Prompts name the sound itself (the model guide: short, concrete,
no visual words, one sound per generation).
"""

DRY = "close-mic, loud and punchy, dry, isolated"      # "dry close-mic foley" came back too quiet in the first run

ROWS = [
    # --- Locomotion, dodges & body foley -------------------------------------------------------
    ("move_dash_ground", "Locomotion", 3, 0.5, "Quick sandal scrape on stone and a snappy linen cloth whoosh, " + DRY),
    ("move_dash_air", "Locomotion", 2, 0.5, "Fast body cutting through air, sharp pressurized wind slice, clean transient, isolated"),
    ("move_backstep", "Locomotion", 2, 0.5, "Quick backward slide step on stone, crisp heel scrape and a short coat rustle, " + DRY),
    ("move_shadow_slide", "Locomotion", 2, 0.55, "Low fast slide along the ground, airy rush with soft cloth and gravel brush, " + DRY),
    ("move_jump", "Locomotion", 2, 0.5, "Agile jump takeoff from stone, crisp foot push and a light fabric flutter, " + DRY),
    ("move_air_jump", "Locomotion", 2, 0.5, "Mid-air double jump, compact puff of air and a sharp cloth snap, " + DRY),
    ("move_land_light", "Locomotion", 2, 0.5, "Light agile landing on stone, soft foot thud and a touch of gravel, " + DRY),
    ("move_land_heavy", "Locomotion", 2, 0.6, "Heavy armored warrior landing hard on stone, deep stomp with iron plate rattle, " + DRY),
    ("move_heavy_step", "Locomotion", 3, 0.5, "Single heavy armored footstep on stone, deep weighted boot stomp, " + DRY),
    ("move_skid", "Locomotion", 2, 0.5, "Short boot skid braking on dusty stone, crisp gravel scrape, " + DRY),
    ("move_getup", "Locomotion", 2, 0.5, "Fighter pushing up off a stone floor with palms, quick cloth rustle and grit, " + DRY),
    ("body_bounce", "Locomotion", 2, 0.6, "Body slamming hard onto stone ground, deep thud with leather and armor clatter, " + DRY),
    ("body_down", "Locomotion", 2, 0.5, "Body slumping onto stone, dull heavy flop and cloth rustle, " + DRY),
    ("throw_grab", "Locomotion", 2, 0.5, "Forceful grab of a cloth jacket collar, snappy fabric snatch and leather grip, " + DRY),
    ("throw_slam", "Locomotion", 1, 0.7, "Shoulder throw slamming a body into stone floor, heavy low impact and bone thud, " + DRY),
    ("throw_nograb", "Locomotion", 1, 0.5, "Hands bouncing off heavy iron armor, solid dull metal clunk, " + DRY),

    # --- Unarmed: punches, kicks, hilt, Fists family -------------------------------------------
    ("unarmed_punch_whoosh", "Unarmed", 3, 0.5, "Fast bare-fist punch through air, tight short whoosh, no impact, " + DRY),
    ("unarmed_heavy_whoosh", "Unarmed", 2, 0.5, "Heavy haymaker punch swinging through air with a taut sleeve snap, no impact, " + DRY),
    ("unarmed_kick_whoosh", "Unarmed", 3, 0.5, "Powerful roundhouse kick cutting air, wide low whoosh and trouser cloth snap, no impact, " + DRY),
    ("unarmed_punch_hit", "Unarmed", 3, 0.5, "Punch landing on a torso, tight meaty knuckle slap with a punchy thump, " + DRY),
    ("unarmed_punch_heavy", "Unarmed", 2, 0.6, "Heavy knockout punch impact, deep concussive chest thump and a crisp bone crack, " + DRY),
    ("unarmed_kick_hit", "Unarmed", 3, 0.5, "Shin kick hitting a body, broad meaty slap and hollow body thud, " + DRY),
    ("unarmed_kick_heavy", "Unarmed", 2, 0.6, "Brutal axe kick slamming down on a body, heavy concussive thump and bone impact, " + DRY),
    ("unarmed_hilt_hit", "Unarmed", 2, 0.5, "Brass sword pommel striking a chest, dense blunt metal-on-flesh knock, " + DRY),
    ("fists_quake_slam", "Unarmed", 1, 0.8, "Fist punching a stone floor, seismic crack and deep earth rumble"),
    ("fists_shadow_palm", "Unarmed", 1, 0.6, "Explosive palm strike, sudden concussive air burst boom"),
    ("fists_iron_guard", "Unarmed", 1, 0.5, "Forearms braced in a guard, solid tight thud and an iron bracer click, " + DRY),

    # --- Weapons: Mumei (plain katana) ---------------------------------------------------------
    ("wpn_mumei_swing_light", "Weapons", 3, 0.5, "Katana slicing fast through air, crisp thin steel whistle, " + DRY),
    ("wpn_mumei_swing_heavy", "Weapons", 2, 0.6, "Two-handed overhead katana cut tearing down through air, deep sharp blade whoosh, " + DRY),
    ("wpn_mumei_hit_light", "Weapons", 3, 0.5, "Katana slicing through cloth and flesh, crisp steel bite and cold scrape, " + DRY),
    ("wpn_mumei_hit_heavy", "Weapons", 2, 0.6, "Heavy katana cleave impact, visceral slicing tear with resonant steel hum, " + DRY),
    ("wpn_mumei_mikazuki_cast", "Weapons", 1, 1.1, "Huge sweeping blade wave released, dark wind inhale then a roaring rush of air"),
    ("wpn_mumei_mikazuki_hit", "Weapons", 1, 0.8, "Giant energy blade ripping through a target, thunderous razor tear"),
    # Kagetsu (kenjutsu katana)
    ("wpn_kagetsu_swing_light", "Weapons", 3, 0.5, "Very fast katana cut whistling through air with a faint hot hiss, " + DRY),
    ("wpn_kagetsu_swing_heavy", "Weapons", 2, 0.6, "Sweeping heavy katana arc with a fierce roaring wind trail"),
    ("wpn_kagetsu_hit_light", "Weapons", 3, 0.5, "Surgical katana slash impact with a bright warm steel ring, " + DRY),
    ("wpn_kagetsu_hit_heavy", "Weapons", 2, 0.65, "Finishing katana cut, visceral tear with a resonant steel ring and an ember crackle"),
    ("wpn_kagetsu_iai_counter", "Weapons", 1, 0.7, "Lightning-fast sword draw from the scabbard ripping air, sharp shockwave snap"),
    ("wpn_katana_crescent_cast", "Weapons", 1, 0.7, "Spinning blade projectile launched, sharp whirring wind-blade whistle"),
    ("wpn_katana_crescent_hit", "Weapons", 1, 0.5, "Flying wind blade slashing into a target, crisp burning tear"),
    ("wpn_katana_tame_glint", "Weapons", 1, 0.5, "Tense shimmering steel ring of a raised sword, high metallic glint"),
    # Shizuka (iaijutsu katana)
    ("wpn_shizuka_draw_fast", "Weapons", 3, 0.5, "Katana quick-drawn from a lacquered wooden scabbard, crisp unsheathe zip into a whisper-thin slice, " + DRY),
    ("wpn_shizuka_thrust", "Weapons", 2, 0.5, "High-speed sword thrust, piercing needle whistle through air, " + DRY),
    ("wpn_shizuka_saya_click", "Weapons", 2, 0.5, "Katana sliding smoothly into a wooden scabbard ending in a crisp dry lock click, " + DRY),
    ("wpn_shizuka_silent_cut_small", "Weapons", 1, 0.6, "Sudden air vacuum then a razor slice snapping open in mid-air"),
    ("wpn_shizuka_silent_cut_big", "Weapons", 1, 0.9, "Dead hush then a devastating steel rend erupting with a deep resonant drop"),
    ("wpn_shizuka_iai_counter", "Weapons", 1, 0.65, "Instant sword draw-slash and immediate metallic re-sheathe, supersonic steel flash"),
    # Tsubame (twin blades)
    ("wpn_tsubame_swing_light", "Weapons", 3, 0.5, "Nimble short blade flicked through air, high-pitched crisp short whoosh, " + DRY),
    ("wpn_tsubame_swing_double", "Weapons", 2, 0.5, "Two short blades scissoring through air, two quick overlapping blade zips, " + DRY),
    ("wpn_tsubame_hit_light", "Weapons", 3, 0.5, "Fast stinging dagger cut impact with a tiny electric static crackle"),
    ("wpn_tsubame_hit_heavy", "Weapons", 2, 0.55, "Double blade rend with a bright crackling electric snap"),
    ("wpn_tsubame_dash_cancel", "Weapons", 2, 0.5, "Quick wind snap with a crackling electric spark zip"),
    ("wpn_tsubame_storm_max", "Weapons", 1, 0.6, "Rising crackling electric surge with a static shimmer chime"),
    # Mizuchi (spear)
    ("wpn_mizuchi_swing_thrust", "Weapons", 3, 0.5, "Long spear thrusting forward, whistling hardwood shaft and a sharp air cut, " + DRY),
    ("wpn_mizuchi_swing_sweep", "Weapons", 2, 0.55, "Wide polearm sweep through air with a rushing water-spray whip tail"),
    ("wpn_mizuchi_hit_inner", "Weapons", 2, 0.5, "Wooden spear shaft knocking against a body, hollow muted wood thud, no blade, " + DRY),
    ("wpn_mizuchi_hit_normal", "Weapons", 3, 0.5, "Spearhead piercing a body, crisp steel puncture and meaty impact, " + DRY),
    ("wpn_mizuchi_hit_tip", "Weapons", 2, 0.6, "Spear tip strike, razor metallic snap with a pressurized water splash burst"),
    ("wpn_mizuchi_counter_riposte", "Weapons", 1, 0.65, "Steel deflection ring sliding into a fast spear thrust with surging water spray"),
    # Yamigama (chain sickle)
    ("wpn_yamigama_swing_close", "Weapons", 3, 0.5, "Curved sickle slicing air with sharp rattling iron chain links, " + DRY),
    ("wpn_yamigama_lash_chain", "Weapons", 3, 0.6, "Iron chain whipping out fast through air, whistling links snapping taut, " + DRY),
    ("wpn_yamigama_hit_hook", "Weapons", 2, 0.55, "Curved blade biting flesh then iron chain links clanking and locking shut"),
    ("wpn_yamigama_hit_reap", "Weapons", 2, 0.7, "Taut iron chain yanked hard into a deep ripping blade tear with a dark glassy chime"),
    # Onikiri (cleaver)
    ("wpn_onikiri_swing_light", "Weapons", 3, 0.55, "Massive iron cleaver swung through air, deep low wind tear, heavy weapon foley"),
    ("wpn_onikiri_swing_heavy", "Weapons", 2, 0.7, "Huge executioner cleaver overhead swing, heavy metallic whoosh with a fiery roar"),
    ("wpn_onikiri_hit_light", "Weapons", 3, 0.55, "Heavy cleaver hacking into a body, deep bone crunch and coarse iron tear, " + DRY),
    ("wpn_onikiri_hit_heavy", "Weapons", 2, 0.7, "Cleaver smashing through flesh, bass crunch with a scorching sizzle"),
    ("wpn_onikiri_guard_crush", "Weapons", 2, 0.65, "Iron cleaver grinding through a sword guard, screeching steel shove and spark shower"),
    # Iwakudaki (war hammer)
    ("wpn_iwakudaki_swing_heavy", "Weapons", 3, 0.65, "Huge war hammer swung through air, deep throaty low groan of displaced air, no blade"),
    ("wpn_iwakudaki_windup_charge", "Weapons", 2, 0.6, "Straining stone creak and a resonant low earth hum building up"),
    ("wpn_iwakudaki_hit_blunt", "Weapons", 3, 0.65, "Iron war hammer hitting a body, thunderous anvil-like crushing thud and bass punch, no blade"),
    ("wpn_iwakudaki_ground_slam", "Weapons", 2, 1.0, "War hammer smashing into stone floor, shattering rock, seismic tremor and tumbling debris"),
    ("wpn_iwakudaki_fissure_travel", "Weapons", 1, 0.75, "Stone fissure cracking fast along the ground with crumbling rock and low rumble"),
    ("wpn_iwakudaki_counter_anvil", "Weapons", 1, 0.65, "Bright blacksmith anvil ring then a crushing hammer slam"),
    # Heavy tachi
    ("wpn_tachi_swing", "Weapons", 3, 0.6, "Oversized greatsword sweeping through air, long deep resonant blade whoosh, " + DRY),
    ("wpn_tachi_hit_heavy", "Weapons", 2, 0.65, "Long heavy blade cleave impact with a deep metallic resonance, " + DRY),

    # --- Defence, parry, clash, counter, KO ----------------------------------------------------
    ("def_block_blade", "Defence", 3, 0.5, "Sword blocked by steel, short tight muffled metal clack with almost no ring, " + DRY),
    ("def_block_blunt", "Defence", 2, 0.5, "Heavy blow blocked by braced forearms, dense low thud with leather and wood creak, " + DRY),
    ("def_guard_strain", "Defence", 2, 0.5, "Steel blade groaning under pressure, short tense metallic stress creak, " + DRY),
    ("def_parry_kage", "Defence", 3, 0.7, "Katana parry deflection, bright sharp high-carbon steel clang with a clear ringing harmonic, " + DRY),
    ("def_parry_perfect", "Defence", 2, 1.0, "Perfect sword parry, razor steel strike blooming into a bright bell-like metallic ring with a low punch"),
    ("def_parry_foe", "Defence", 2, 0.7, "Harsh low iron sword deflection, dissonant raspy steel slam and deadened metallic thud"),
    ("def_answer_tell", "Defence", 1, 0.5, "Urgent sharp blade glint ping, brief high metallic sting"),
    ("def_back_warn", "Defence", 1, 0.5, "Subtle quick metallic tick alert, short and crisp"),
    ("def_clash", "Defence", 2, 0.9, "Two katanas slamming together, grinding sparks then recoiling with an intense dual steel ring"),
    ("def_perfect_dodge", "Defence", 2, 0.95, "Sudden low vacuum inhale, razor wind slice and an icy crystalline shimmer tail"),
    ("def_counter_catch", "Defence", 2, 0.7, "Sudden steel catch followed by a razor-fast whoosh"),
    ("def_rage_countered", "Defence", 1, 1.1, "Rising energy surge choked off by a massive dark iron slam, metallic shatter and a heavy low drop"),
    ("off_counter_hit", "Defence", 2, 0.65, "Sharp blade crack layered with a deep punchy low thump, hard hit confirm"),
    ("off_whiff_punish", "Defence", 2, 0.5, "Crisp surgical snap, sharp glassy blade ping and a tight pop"),
    ("off_crit_accent", "Defence", 2, 0.5, "Crunchy electric steel snap with a tight punch, short hit accent"),
    ("def_guard_break_foe", "Defence", 2, 0.9, "Guard shattering, iron armor snapping and ceramic cracking apart with a heavy low thud"),
    ("def_guard_broken_player", "Defence", 1, 0.95, "Harsh splintering crack then a heavy stunned bass thud and a hollow ringing dip"),
    ("def_armour_absorb", "Defence", 3, 0.5, "Sword striking heavy iron armor plate without cutting, solid dull clank and blunt thud, " + DRY),
    ("def_sword_break", "Defence", 1, 1.0, "Katana blade snapping in half, high-tension steel crack then broken metal clattering on stone"),
    ("proj_kunai_throw", "Defence", 2, 0.5, "Throwing knife flicked through air, short sharp metallic whistle, " + DRY),
    ("proj_kunai_hit", "Defence", 2, 0.5, "Small steel throwing knife puncturing cloth and flesh, tight crisp light impact, " + DRY),
    ("combat_ko", "Defence", 1, 2.0, "Final blow boom melting into a deep resonant Japanese temple gong with a slow bass swell"),

    # --- Rage Arts -----------------------------------------------------------------------------
    ("art_cutin_freeze", "RageArts", 1, 0.9, "Sharp ink brush slash snapping into a sudden deep sub-bass freeze drop"),
    ("art_legendary_prism", "RageArts", 1, 0.9, "Radiant crystalline harmonic burst shimmering with bright chimes"),
    ("art_crimson_cut", "RageArts", 3, 0.55, "Huge blade slash tearing through air with a fierce burning steel howl"),
    ("art_crimson_finisher", "RageArts", 1, 1.6, "Giant blade rend exploding into a deep taiko shockwave and dark wind"),
    ("art_silent_stillness", "RageArts", 1, 0.8, "Sudden hushed wind vacuum with a single faint glass wind-chime"),
    ("art_silent_draw", "RageArts", 1, 0.8, "Supersonic sword flash-draw, razor air rip fading into silence"),
    ("art_silent_lattice", "RageArts", 3, 0.5, "Tiny glass-sharp blade ping, delicate and crisp"),
    ("art_silent_fall", "RageArts", 1, 1.6, "Many blade cuts erupting at once into a deep tragic bronze bell resonance"),
    ("art_swallow_charge", "RageArts", 1, 0.7, "High-voltage electric arcs crackling fiercely, energetic electric build-up"),
    ("art_swallow_bolt", "RageArts", 3, 0.5, "Close lightning bolt slash, crisp electric snap merged with a blade cut"),
    ("art_swallow_raijin", "RageArts", 1, 1.6, "Massive close thunderclap explosion with a crackling electric shockwave"),
    ("art_hell_aura", "RageArts", 1, 1.0, "Roaring furnace fire erupting with cracking stone and a deep volcanic rumble"),
    ("art_hell_impact", "RageArts", 1, 1.5, "Flaming blade splitting the earth, fiery explosion and flying rock debris"),
    ("art_hell_pillar", "RageArts", 2, 0.9, "Molten lava pillar bursting up through cracked stone with a blazing fire roar"),
    ("art_water_gather", "RageArts", 1, 1.0, "Torrential rain and swirling rushing water drawing inward"),
    ("art_water_dragon_burst", "RageArts", 1, 1.1, "Huge roaring torrent of water surging out, thunderous ocean rush and spray"),
    ("art_water_coil_hit", "RageArts", 2, 0.5, "High-pressure water jet slamming a body, heavy liquid slap and splash"),
    ("art_water_crash", "RageArts", 1, 1.6, "Giant wave crashing down onto stone, booming water explosion and cascading spray"),
    ("art_requiem_dark", "RageArts", 1, 1.0, "Eerie ghostly whispers and an ominous dark sub-bass swell"),
    ("art_requiem_chains", "RageArts", 1, 0.8, "Heavy iron chains snapping violently taut, metallic chain slam"),
    ("art_requiem_clone_cut", "RageArts", 3, 0.55, "Eerie fast whoosh into a cruel iron scythe slice"),
    ("art_requiem_finish", "RageArts", 1, 1.7, "Two huge scythe blades carving down, devastating dark explosion with a glassy chime"),
    ("art_earth_rise", "RageArts", 1, 1.2, "Deep earthquake rumble with heavy boulders grinding and a resonant low hum"),
    ("art_earth_smash", "RageArts", 1, 1.3, "Colossal hammer slam cracking the earth open, seismic boom and exploding rock"),
    ("art_earth_wave", "RageArts", 2, 0.8, "Seismic shockwave tearing across a stone floor, rolling crumbling rock and a heavy bass pulse"),
    ("hud_screen_crack", "RageArts", 1, 0.8, "Heavy plate glass cracking into a spiderweb, sharp brittle fracture snap"),
    ("hud_screen_shatter", "RageArts", 1, 1.8, "Sheet of tempered glass exploding into hundreds of tumbling glass shards"),
    ("art_shadows_vanish", "RageArts", 1, 0.7, "Sudden dark smoke poof, tight airy burst then a drop"),
    ("art_shadows_cut", "RageArts", 3, 0.5, "Fast dark steel cut from nowhere, sharp whoosh into a slice"),
    ("art_shadows_finish", "RageArts", 1, 1.4, "Double blade X-slash detonation with a deep booming impact"),

    # --- Bosses & ambience ---------------------------------------------------------------------
    ("boss_kuroe_ink_slash", "Boss", 2, 0.55, "Wet ink brush whipping violently merged with a sharp sword slash"),
    ("boss_kuroe_seal_glint", "Boss", 1, 0.5, "Crisp dry paper snap with a mystic chime"),
    ("boss_kuroe_redaction_bolt", "Boss", 1, 0.8, "Sharp lightning bolt crack with a wet ink splash burst"),
    ("boss_garan_stomp", "Boss", 2, 0.75, "Massive sumo stomp on a stone floor, earth-shaking impact and deep rumble"),
    ("boss_garan_palm_wave", "Boss", 2, 0.6, "Thunderous palm strike blasting a shockwave of air with a static spark"),
    ("boss_garan_wall_stagger", "Boss", 1, 0.7, "Big armored body crashing into a stone wall, heavy stone crunch and armor clatter"),
    ("boss_hisame_fan_snap", "Boss", 2, 0.5, "Iron war fan snapping open fast and slicing air with a metallic flutter, " + DRY),
    ("boss_hisame_kocho_vault", "Boss", 1, 0.65, "Fluttering silk whoosh ending with a sharp steel glint"),
    ("boss_hisame_smoke_bomb", "Boss", 1, 0.8, "Ceramic smoke bomb popping on stone and a thick hissing cloud of smoke"),
    ("boss_shiden_brace", "Boss", 1, 0.55, "Spear butt planting hard into stone with a taut steel lock-in ring"),
    ("boss_shiden_charging_thrust", "Boss", 1, 0.9, "Armored charge across stone with a roaring wind rush and storm crackle"),
    ("boss_raikon_blade_charge", "Boss", 1, 0.9, "Lightning surging along a steel blade, menacing high-voltage crackle and hum"),
    ("boss_raikon_thunder_wave", "Boss", 2, 0.9, "Ground-hugging lightning wave surging across stone, intense electric roar and rumble"),
    ("boss_raikon_skyfall_lock", "Boss", 1, 0.65, "Ominous crackling electric hum rising in tension"),
    ("boss_raikon_skyfall_bolt", "Boss", 2, 1.3, "Ear-splitting close lightning strike into stone, blinding crack and deep thunder"),
    ("boss_raikon_blink", "Boss", 2, 0.5, "Instant electric teleport snap, sharp static air pop"),
    ("boss_raikon_cage", "Boss", 1, 1.2, "Electric bars slamming into the ground and buzzing ominously"),
    ("boss_phase_shift", "Boss", 1, 1.5, "Deep resonant bronze temple gong with a fierce storm wind shockwave"),
    ("amb_thunder_distant", "Ambience", 2, 3.5, "Distant thunder rolling across rooftops, muted crack melting into deep rumble"),
    ("amb_wind_taiko_loop", "Ambience", 1, 10.0, "Dark night wind across stone rooftops with a very subtle distant slow taiko heartbeat, no melody"),

    # --- In-fight HUD --------------------------------------------------------------------------
    ("hud_rage_ready", "HUD", 1, 0.75, "Quick hot ember whoosh into a crisp warm bronze bell ring"),
    ("hud_rage_cue_open", "HUD", 1, 0.5, "Single crisp brass chime glint tick, very short"),
    ("hud_low_hp_pulse", "HUD", 1, 0.6, "Single low muffled heartbeat taiko drum thump"),
    ("hud_combo_milestone", "HUD", 1, 0.5, "Single crisp Japanese hyoshigi wooden clapper strike, dry"),
    ("hud_boss_phase", "HUD", 1, 1.3, "Sharp static tear burst into a deep ominous bronze temple bell swell"),
    ("hud_title_card", "HUD", 1, 1.2, "Ink brush sweeping across paper layered with a soft distant bronze gong"),
    ("hud_fight_start", "HUD", 1, 0.9, "Kabuki hyoshigi wooden clappers striking sharply then a tight punchy taiko hit"),
    ("hud_gate_close", "HUD", 1, 0.8, "Heavy wooden and iron gate slamming shut with a lock thud, " + DRY),
    ("hud_gate_open", "HUD", 1, 0.9, "Heavy wooden gate sliding open with a light brass wind-chime"),
    ("hud_wave_start", "HUD", 1, 0.65, "Short tense taiko drum roll"),
    ("hud_wave_clear", "HUD", 1, 0.75, "Short relieving pentatonic bronze chime flourish"),
    ("hud_stage_clear", "HUD", 1, 1.8, "Powerful taiko hit with a bright noble bronze bell resonance, victory stinger"),
    ("hud_stage_fail", "HUD", 1, 1.8, "Heavy hollow low iron gong toll fading into dark wind, defeat stinger"),
    ("hud_prompt_show", "HUD", 1, 0.5, "Crisp folded paper slip snapping open, " + DRY),
    ("hud_prompt_clear", "HUD", 1, 0.55, "Ink brush stroke with a warm small brass confirm chime"),
    ("hud_error", "HUD", 1, 0.5, "Short muted hollow wooden knock, dull"),
    ("hud_pause_open", "HUD", 1, 0.5, "Soft lacquered wooden box closing with a muffled breath whoosh"),
    ("hud_pause_close", "HUD", 1, 0.5, "Soft lacquered wooden box lid lifting open, crisp"),

    # --- Menus, story UI -----------------------------------------------------------------------
    # ui_nav_hover is gone (the menus no longer sound on hover); ui_nav_confirm, the click, is synthesised (CombatBank.UiKeys).
    ("ui_nav_back", "UI", 1, 0.5, "Quick soft reverse brush swoosh"),
    ("ui_ink_wipe", "UI", 1, 0.6, "Wide wet ink brush sweeping across paper, " + DRY),
    ("ui_splash_reveal", "UI", 1, 1.8, "Crisp katana unsheathe ending in a deep resonant stamp boom"),
    ("ui_map_chapter", "UI", 1, 0.5, "Old paper scroll unrolling smoothly, " + DRY),
    ("ui_map_card_open", "UI", 1, 0.5, "Heavy paper card snapping open onto a wooden table, " + DRY),
    ("ui_armory_equip_weapon", "UI", 1, 0.6, "Katana unsheathed and locked into the hand, crisp steel, " + DRY),
    ("ui_armory_equip_armor", "UI", 1, 0.55, "Lacquered armor plates settling with a taut silk cord pull, " + DRY),
    ("ui_armory_buy", "UI", 1, 0.65, "Heavy gold coins clinking into a wooden tray, " + DRY),
    ("ui_armory_upgrade", "UI", 1, 0.85, "Smith hammer striking hot steel on an anvil with a bright ringing spark"),
    ("ui_toast_normal", "UI", 1, 0.5, "Clean small brass chime notification"),
    ("ui_toast_alert", "UI", 1, 0.5, "Low taut woodblock knock with a deep thump"),
    ("ui_results_tick", "UI", 1, 0.5, "Single tiny crisp wooden abacus bead click"),
    ("ui_results_stamp", "UI", 1, 0.75, "Heavy seal stamped firmly onto paper with a subtle deep taiko accent"),
    ("ui_dlg_blip_normal", "UI", 2, 0.5, "Tiny soft brush-pen tap on textured paper"),
    ("ui_dlg_blip_whisper", "UI", 1, 0.5, "Very soft breathy whisper tick"),
    ("ui_dlg_blip_radio", "UI", 1, 0.5, "Brief crisp vintage radio static click"),
    ("ui_dlg_blip_tape", "UI", 1, 0.5, "Tiny mechanical cassette reel click with faint hiss"),
    ("ui_dlg_advance", "UI", 1, 0.5, "Light paper page corner flick with a tiny wooden click"),
    ("ui_clue_hint", "UI", 1, 0.5, "Delicate glass wind-chime shimmer"),
    ("ui_doc_open", "UI", 1, 0.55, "Folded paper letter unfolding, " + DRY),
    ("ui_doc_close", "UI", 1, 0.5, "Paper letter folding shut, " + DRY),
]

LOOPS = {"amb_wind_taiko_loop"}


def total_seconds():
    return sum(n * d for _, _, n, d, _ in ROWS)


if __name__ == "__main__":
    import collections
    keys = [r[0] for r in ROWS]
    assert len(keys) == len(set(keys)), "duplicate key"
    by = collections.Counter()
    for k, f, n, d, p in ROWS:
        by[f] += n * d
    for f, s in by.items():
        print(f"{f:12s} {s:6.1f}s  ~{s * 10:5.0f} credits")
    print(f"rows {len(ROWS)}  files {sum(r[2] for r in ROWS)}  total {total_seconds():.1f}s  ~{total_seconds() * 10:.0f} credits")
