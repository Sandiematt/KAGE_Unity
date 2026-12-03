#!/usr/bin/env node
'use strict';
/*
 * KAGE JS content export (ADR-0010).
 *
 * Loads the JS reference game with its own headless loader (tests/helpers/load-sim.js), so every value is read AFTER all
 * JS modules have loaded (later modules change entries: Garan's health, sub-boss ability lists), and writes
 * Assets/Kage/Rules/Generated/JsTables.g.cs. Nothing here is typed by hand: to change a JS value, change the JS game and
 * run this script again. The generated file is never edited by hand.
 *
 *   node Tools/js_export/export.js [--js <path to the JS game>] [--out <output file>] [--check]
 *
 * --js    the JS game checkout (default: $KAGE_JS_DIR, else E:\PROJECTS\KAGE\KAGE). Read only.
 * --out   the C# file to write (default: Assets/Kage/Rules/Generated/JsTables.g.cs next to this repo's root).
 * --check write nothing; exit 1 when the file on disk differs from what would be generated.
 *
 * The output is deterministic (no timestamp), so a re-run on the same JS commit gives an identical file.
 * The row types are in Assets/Kage/Rules/JsTableTypes.cs.
 *
 * It writes no campaign table (SAN-137, ADR-0011): the chapters, stages, roads, encounters, prompts, rewards, clues and story scene
 * ids are Unity's own data (Assets/Kage/Rules/StageTable.cs). The JS campaign is still read, only to choose which foes to export.
 */
const fs = require('node:fs');
const path = require('node:path');
const cp = require('node:child_process');

const REPO_ROOT = path.resolve(__dirname, '..', '..');
const args = process.argv.slice(2);
const opt = (name) => { const i = args.indexOf(name); return i >= 0 ? args[i + 1] : null; };
const JS_DIR = path.resolve(opt('--js') || process.env.KAGE_JS_DIR || 'E:\\PROJECTS\\KAGE\\KAGE');
const OUT = path.resolve(opt('--out') || path.join(REPO_ROOT, 'Assets', 'Kage', 'Rules', 'Generated', 'JsTables.g.cs'));
const CHECK = args.includes('--check');

// The JS chapters this scope ports (the Prologue, Act I, the Interlude and Act II). Every foe their stages fight is exported (the stage table itself is Unity's).
const CHAPTERS = ['prologue', 'act1', 'interlude', 'act2'];
// Foes a ported chapter fights that are not exported yet: Akari, Act II's boss, is designed by hand later (SAN-153), so her row, her ~20 boss
// abilities and her fighting style stay out of the tables. Her stage is Unity's own data (ADR-0011).
const SKIP_ENEMIES = ['akari'];

const { loadSim } = require(path.join(JS_DIR, 'tests', 'helpers', 'load-sim.js'));
const js = loadSim({ seed: 1, exports: ['HELMETS', 'ARMORS', 'GEAR_MAX', 'GEAR_TIERS', 'CAMPAIGN', 'AI_PROFILES', 'TUTORIAL_STEPS', 'DEV', 'RAIKON_VARIANTS',
  'PROJ', 'BUDO', 'DIFFICULTIES', 'FIGHT_STYLES', 'SHIDEN_BRACE', 'RAIKON_SKYFALL', 'RAIKON_STYLE', 'AKARI_VARIANTS', 'SPAR'] });
// The basic moves the sub-boss abilities are measured against or built from (SAN-104): the jab (the damage scale) and the grab (the clinch);
// and the twin blades' first cut (SAN-105: Hisame's Kocho ends in it).
const MOVE_IDS = ['p1', 'grab', 'tw1'];

/* ---------------- C# literal helpers ---------------- */
const pascal = (k) => k[0].toUpperCase() + k.slice(1);
function str(s) {
  let o = '"';
  for (const ch of String(s)) {
    const c = ch.codePointAt(0);
    if (ch === '"') o += '\\"';
    else if (ch === '\\') o += '\\\\';
    else if (c < 0x20 || c > 0x7e) o += c > 0xffff ? '\\U' + c.toString(16).padStart(8, '0') : '\\u' + c.toString(16).padStart(4, '0');
    else o += ch;
  }
  return o + '"';
}
function num(n) {
  if (!Number.isFinite(n)) throw new Error('non-finite number ' + n);
  return String(n);
}
const strArray = (a) => a.length ? `new string[] { ${a.map(str).join(', ')} }` : 'new string[0]';
const numArray = (a, type) => `new ${type}[] { ${a.map(num).join(', ')} }`;
const IND = '    ';
// A tidy multi-line object initializer.
function obj(type, pairs, level) {
  const items = pairs.filter(([, v]) => v !== undefined && v !== null && v !== false).map(([k, v]) => `${k} = ${v}`);
  const pad = IND.repeat(level + 1), end = IND.repeat(level);
  if (!items.length) return `new ${type}()`;
  return `new ${type}\n${end}{\n${items.map((i) => pad + i).join(',\n')}\n${end}}`;
}
function arr(type, rows, level) {
  if (!rows.length) return `new ${type}[0]`;
  const pad = IND.repeat(level + 1), end = IND.repeat(level);
  return `new ${type}[]\n${end}{\n${rows.map((r) => pad + r).join(',\n')}\n${end}}`;
}
const scalar = (v) => v === undefined || v === null ? undefined : typeof v === 'string' ? str(v) : typeof v === 'boolean' ? (v ? 'true' : undefined) : typeof v === 'number' ? num(v) : (() => { throw new Error('not a scalar: ' + JSON.stringify(v)); })();
const truthy = (v) => v ? 'true' : undefined;
const pick = (o, keys) => keys.map((k) => [pascal(k), scalar(o[k])]);

/* ---------------- tables ---------------- */
function weaponRow(id, w, level) {
  return obj('JsWeapon', [
    ['Id', str(id)], ...pick(w, ['name', 'cls', 'tab', 'tier', 'base', 'stance', 'hint', 'desc', 'lore', 'price', 'gems', 'len']),
    ['Hands', w.hands === undefined ? undefined : str(String(w.hands))],
    ['Stats', numArray(w.stats, 'int')],
    ['Exclusive', truthy(w.exclusive)], ['Enemy', truthy(w.enemy)],
  ], level);
}
function perks(p) {
  const e = Object.entries(p || {});
  return e.length ? `new Dictionary<string, double> { ${e.map(([k, v]) => `{ ${str(k)}, ${num(v)} }`).join(', ')} }` : undefined;
}
function gearRow(id, g, level) {
  return obj('JsGear', [
    ['Id', str(id)], ...pick(g, ['name', 'tier', 'look', 'hue', 'hint', 'givenBy', 'lore', 'def', 'hp', 'price', 'gems']),
    ['Perks', perks(g.perks)],
    ['Exclusive', truthy(g.exclusive)], ['Enemy', truthy(g.enemy)], ['Retired', truthy(g.retired)], ['NgOnly', truthy(g.ngOnly)],
  ], level);
}
function enemyRow(id, e, level) {
  const b = e.build || {};
  return obj('JsEnemy', [
    ['Id', str(id)], ...pick(e, ['name', 'title', 'type', 'family', 'unit', 'rank', 'outfit', 'ai', 'weapon', 'helmet', 'armor', 'hp', 'def', 'dmg', 'speed',
      'eye', 'accent', 'longScarf', 'defeat', 'taunt', 'tip', 'lore', 'defeatLine', 'win', 'flashEyes']),
    ['Build', obj('JsBuild', pick(b, ['scale', 'w', 'legs', 'head', 'arms']), level + 1)],
    ['HeavyArmor', truthy(e.heavyArmor)], ['NoGrab', truthy(e.noGrab)], ['Tutorial', truthy(e.tutorial)],
    ['Phases', e.phases ? arr('JsPhase', e.phases.map((p) => obj('JsPhase', [
      ['Name', str(p.name)], ['At', scalar(p.at)], ['Abilities', strArray(p.abilities || [])],
      ['Aggressive', truthy(p.aggressive)], ['Berserk', truthy(p.berserk)], ['SecondWave', scalar(p.secondWave)],
    ], level + 2)), level + 1) : undefined],
    ['Abilities', e.abilities ? strArray(e.abilities) : undefined],
  ], level);
}
function aiRow(id, a, level) {
  return obj('JsAiProfile', [
    ['Id', str(id)], ...pick(a, ['pref', 'aggr', 'block', 'parry', 'dodge', 'jump', 'punish', 'grab', 'kunai', 'dashIn']),
    ['React', numArray(a.react, 'double')], ['Combo', numArray(a.combo, 'int')],
    ['Ranged', truthy(a.ranged)], ['Heavy', truthy(a.heavy)],
  ], level);
}
// A boss ability (BOSS_ABILITIES in 40-ai.js: cd, range, chance) and, for the Act I sub-bosses' reduced Raikon moves, the variant's
// own numbers (RAIKON_VARIANTS in 10-data.js: base, label, stance, punish, dmg, unb, windup, shock, shockLife, reach, dash, wave) or, for
// the Act II sub-bosses' reduced Akari moves (AKARI_VARIANTS: base, label, windup, dmg as a number or a [low, high] pair, dash, dist, smoke).
function bossAbilityRow(id, a, v, level) {
  v = v || {};
  const flag = (x) => (x === undefined || x === null ? undefined : x ? 'true' : 'false');
  const dmgPair = Array.isArray(v.dmg);
  return obj('JsBossAbility', [
    ['Id', str(id)], ['Cd', scalar(a.cd)], ['Range', a.range ? numArray(a.range, 'double') : undefined], ['Chance', scalar(a.chance)],
    ...pick(v, ['base', 'label', 'stance', 'punish']),
    ['Dmg', dmgPair ? undefined : scalar(v.dmg)], ['DmgRange', dmgPair ? numArray(v.dmg, 'double') : undefined],
    ...pick(v, ['windup', 'shock', 'shockLife', 'reach', 'dash', 'dist']),
    ['SmokeLife', v.smoke ? scalar(v.smoke.life) : undefined], ['SmokeRadius', v.smoke ? scalar(v.smoke.radius) : undefined],
    ['Unb', flag(v.unb)], ['Wave', flag(v.wave)],
  ], level);
}
// The spar (SPAR in 10-data.js): the clock, the interrupt threshold and young Kage's fixed character.
function sparObj(sp, level) {
  return obj('JsSpar', [...pick(sp, ['timer', 'interruptAt']),
    ['Kage', obj('JsSparKage', [...pick(sp.kage, ['hp', 'weapon', 'helmet', 'armor']), ['Build', obj('JsBuild', pick(sp.kage.build, ['scale', 'w', 'legs', 'head', 'arms']), level + 2)]], level + 1)]], level);
}
// A basic move (MOVES): its timing [wind-up, active, recovery] in seconds, damage and hit box [x, y, w, h] in pixels (SAN-104).
function moveRow(id, m, level) {
  return obj('JsMove', [['Id', str(id)], ['Kind', scalar(m.kind)], ['T', numArray(m.t, 'double')], ['Dmg', scalar(m.dmg)], ['Box', m.box ? numArray(m.box, 'double') : undefined]], level);
}
// A projectile (PROJ in 30-combat.js): the shockwaves of Storm Break and its reduced versions (SAN-104), kunai, orbs...
function projRow(id, p, level) {
  return obj('JsProjectile', [['Id', str(id)], ...pick(p, ['speed', 'r', 'dmg', 'hs', 'kb', 'up', 'life', 'grav', 'imp']),
    ['Kd', truthy(p.kd)], ['Unb', truthy(p.unb)], ['Ground', truthy(p.ground)]], level);
}
// A foe's fighting style (FIGHT_STYLES in 41-styles/*.js): its school and its strings (SAN-104). `When` marks a string the style plays
// only in a situation (a guarding Kage, an airborne one); the condition itself is code and is described in the ability that uses it.
function styleRow(id, st, level) {
  return obj('JsFightStyle', [['Id', str(id)], ['Art', scalar(st.art)], ['Poise', scalar(st.poise)],
    ['Strings', arr('JsStyleString', (st.strings || []).map((x) => obj('JsStyleString', [
      ['Seq', strArray(x.seq)], ['Range', numArray(x.range, 'double')], ['W', scalar(x.w)], ['Tell', scalar(x.tell)], ['When', truthy(x.when)],
    ], level + 2)), level + 1)]], level);
}

/* ---------------- gather ---------------- */
const chapters = CHAPTERS.map((id) => {
  const ch = js.CAMPAIGN.chapters.find((c) => c.id === id);
  if (!ch) throw new Error('chapter not found in the JS campaign: ' + id);
  return ch;
});
const enemyIds = [];
const addEnemy = (id) => { if (id && !SKIP_ENEMIES.includes(id) && !enemyIds.includes(id)) enemyIds.push(id); };
for (const ch of chapters) for (const st of ch.stages) {
  addEnemy(st.enemy);
  if (st.stretch) for (const e of st.stretch.encounters) for (const wave of e.waves) wave.forEach(addEnemy);
}
for (const id of enemyIds) if (!js.ENEMIES[id]) throw new Error('stage names a missing enemy: ' + id);
// every ability the exported foes use (their own lists and their boss phases'), in first-use order
const abilityIds = [];
for (const id of enemyIds) {
  const e = js.ENEMIES[id];
  for (const a of (e.abilities || []).concat(...(e.phases || []).map((p) => p.abilities || []))) if (!abilityIds.includes(a)) abilityIds.push(a);
}
for (const id of abilityIds) if (!js.BOSS_ABILITIES[id]) throw new Error('a foe names a missing boss ability: ' + id);
// every reduced Akari move must reach the tables through some exported foe (SAN-154); a new one the foes do not use is a gap to look at
for (const id of Object.keys(js.AKARI_VARIANTS)) if (!abilityIds.includes(id)) throw new Error('AKARI_VARIANTS entry no exported foe uses: ' + id);

function gitInfo() {
  const run = (...a) => cp.execFileSync('git', ['-C', JS_DIR, ...a], { encoding: 'utf8' }).trim();
  try {
    const hash = run('rev-parse', 'HEAD'), date = run('log', '-1', '--format=%cI');
    const dirty = run('status', '--porcelain', '--', 'src', 'tests/helpers').length > 0;
    return `git ${hash} (${date})${dirty ? ' + uncommitted changes in src/' : ''}`;
  } catch (e) {
    const m = fs.statSync(path.join(JS_DIR, 'src', 'js', '10-data.js')).mtime.toISOString();
    return `no git repository; src/js/10-data.js modified ${m}`;
  }
}

/* ---------------- write ---------------- */
const L = 2; // indentation level of members inside the class inside the namespace
const out = [];
out.push(`// <auto-generated>
// Generated by Tools/js_export/export.js from the JS game: ${gitInfo()}
// Do not edit by hand. To change a JS value, change the JS game and re-run: node Tools/js_export/export.js (ADR-0010).
// Values are read after every JS module has loaded (load-sim), so later overrides are included.
// </auto-generated>
using System.Collections.Generic;

namespace Kage.Rules
{
    public static partial class JsTables
    {
        public const int GearMaxWeapons = ${js.GEAR_MAX.weapons};
        public const int GearMaxHelmets = ${js.GEAR_MAX.helmets};
        public const int GearMaxArmors = ${js.GEAR_MAX.armors};
        public const int DevCoins = ${js.DEV.coins};
        public const int DevGems = ${js.DEV.gems};
`);
const member = (type, name, rows) => out.push(`        public static readonly ${type}[] ${name} = ${arr(type, rows, L)};\n`);
member('JsTier', 'GearTiers', Object.entries(js.GEAR_TIERS).map(([id, t]) => obj('JsTier', [['Id', str(id)], ['Rank', num(t.rank)], ['Label', str(t.label)]], L + 1)));
member('JsWeapon', 'Weapons', Object.entries(js.WEAPONS).map(([id, w]) => weaponRow(id, w, L + 1)));
member('JsGear', 'Helmets', Object.entries(js.HELMETS).map(([id, g]) => gearRow(id, g, L + 1)));
member('JsGear', 'Armors', Object.entries(js.ARMORS).map(([id, g]) => gearRow(id, g, L + 1)));
member('JsEnemy', 'Enemies', enemyIds.map((id) => enemyRow(id, js.ENEMIES[id], L + 1)));
member('JsBossAbility', 'BossAbilities', abilityIds.map((id) => bossAbilityRow(id, js.BOSS_ABILITIES[id], js.RAIKON_VARIANTS[id] || js.AKARI_VARIANTS[id], L + 1)));
member('JsMove', 'Moves', MOVE_IDS.map((id) => moveRow(id, js.MOVES[id], L + 1)));
member('JsProjectile', 'Projectiles', Object.entries(js.PROJ).map(([id, p]) => projRow(id, p, L + 1)));
member('JsAiRole', 'AiRoles', Object.entries(js.BUDO.roles).map(([id, r]) => obj('JsAiRole', [['Id', str(id)], ...pick(r, ['hp', 'dmg', 'aggr', 'guard', 'parry', 'react', 'punish', 'idle', 'windup', 'recovery'])], L + 1)));
member('JsDifficulty', 'Difficulties', Object.entries(js.DIFFICULTIES).map(([id, d]) => obj('JsDifficulty', [['Id', str(id)], ...pick(d, ['hp', 'dmg', 'bossHp', 'bossDmg', 'windup', 'recovery'])], L + 1)));
member('JsFightStyle', 'FightStyles', enemyIds.filter((id) => js.FIGHT_STYLES[id]).map((id) => styleRow(id, js.FIGHT_STYLES[id], L + 1)));
// Shiden's Braced Spear (SAN-106): its numbers are a const of 41-styles/shiden.js, not a BOSS_ABILITIES field.
out.push(`        public static readonly JsBrace ShidenBrace = ${obj('JsBrace', pick(js.SHIDEN_BRACE, ['hold', 'reach', 'trigger', 'dmg', 'open']), L)};
`);
// The Interlude spar (SAN-154): SPAR in 10-data.js (the clock, the interrupt threshold, young Kage's fixed stats and look).
out.push(`        public static readonly JsSpar Spar = ${sparObj(js.SPAR, L)};
`);
// Raikon's Skyfall (SAN-107): RAIKON_SKYFALL in 10-data.js (charge, fall, width, damage, zap, and the call's cooldown, range and chance), and his
// Redline Counter's martial stance, RAIKON_STYLE.redline in 41-styles/raikon.js (the stance length per phase, the settle, the punish).
out.push(`        public static readonly JsSkyfall RaikonSkyfall = ${obj('JsSkyfall', [...pick(js.RAIKON_SKYFALL, ['cd', 'chance', 'charge', 'fall', 'width', 'dmg', 'zap', 'color']), ['Range', numArray(js.RAIKON_SKYFALL.range, 'double')]], L)};
`);
out.push(`        public static readonly JsRaikonRedline RaikonRedline = ${obj('JsRaikonRedline', [...pick(js.RAIKON_STYLE.redline, ['cd', 'settle', 'punish', 'dmg', 'spent', 'spentPosture', 'hurtPosture']), ['Stance', numArray(js.RAIKON_STYLE.redline.stance, 'double')]], L)};
`);
member('JsAiProfile', 'AiProfiles', Object.entries(js.AI_PROFILES).map(([id, a]) => aiRow(id, a, L + 1)));
member('JsTutorialStep', 'TutorialSteps', Object.entries(js.TUTORIAL_STEPS).map(([id, t]) => obj('JsTutorialStep', [['Id', str(id)], ['Verb', str(t.verb)], ['Hint', str(t.hint)]], L + 1)));
// No campaign table: the stage table is Unity's own since SAN-137 (Assets/Kage/Rules/StageTable.cs, ADR-0011).
out.push('    }\n}\n');

const text = out.join('\n').replace(/\r?\n/g, '\n');
if (CHECK) {
  const have = fs.existsSync(OUT) ? fs.readFileSync(OUT, 'utf8').replace(/\r\n/g, '\n') : null;
  if (have !== text) { console.error('JsTables.g.cs is out of date; run: node Tools/js_export/export.js'); process.exit(1); }
  console.log('JsTables.g.cs is up to date');
} else {
  fs.mkdirSync(path.dirname(OUT), { recursive: true });
  fs.writeFileSync(OUT, text, 'utf8');
  console.log(`wrote ${path.relative(REPO_ROOT, OUT)}: ${Object.keys(js.WEAPONS).length} weapons, ${Object.keys(js.HELMETS).length} helmets, ${Object.keys(js.ARMORS).length} armours, ${enemyIds.length} enemies, ${abilityIds.length} boss abilities (the foes of ${chapters.length} JS chapters)`);
}
