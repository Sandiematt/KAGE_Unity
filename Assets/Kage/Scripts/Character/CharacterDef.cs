using System.Collections.Generic;
using Kage.Rules;
using UnityEngine;

namespace Kage
{
    /// <summary>What a character is allowed or immune to. Read only through <see cref="Fighter.Has"/>, so a boss phase can change them.</summary>
    [System.Flags]
    public enum CharacterFlags
    {
        None = 0,
        Armour = 1,          // light hits don't flinch (Ironclad, Garan, Raikon) — SAN-102
        NoGrab = 2,          // throws fail (Raikon, Shiden) — SAN-102
        FrontalArmour = 4,   // hits from the front don't flinch (Shieldbearer) — SAN-98
        // 8 was the rage arts' flag (removed, SAN-172)
        CanThrowKunai = 16,  // Special + Down kunai (Kage) — SAN-88
        NonFighter = 32,     // a speaker, never a fighter: a fight refuses to spawn it (the Survivor) — SAN-136
        AshDissolve = 64,    // the Hollow family's end: a knocked-out body dissolves into violet ash (Hollow Ward, Hollow Mimic) — SAN-159
    }

    /// <summary>A character's effect colours: trails, hit bursts, dash ghosts, shadow glow. Its part set also uses them as its trim.</summary>
    [System.Serializable]
    public struct FighterColors
    {
        public Color main, core, dark;
        public FighterColors(Color main, Color core, Color dark) { this.main = main; this.core = core; this.dark = dark; }
    }

    /// <summary>
    /// Character data (ADR-0005): everything that makes one fighter different from another. A fighter is
    /// built from it by <see cref="FightBuilder.Spawn(CharacterDef,int,IInputSource)"/>. Entries live in
    /// Character/Roster (one file each) and are registered in <see cref="CharacterCatalog"/>.
    /// </summary>
    public sealed class CharacterDef
    {
        public string id;                 // "kage", "ronin", or the JS ENEMIES id: "order_footman", "kuroe", "raikon", ...
        /// <summary>The fighter he repeats in every move, for an echo of Act IV (<see cref="HollowEchoes"/>); null for everybody else.</summary>
        public string echoOf;
        /// <summary>Whose fight this is: his own id, or that of the one he repeats. What a fighter does goes by it, and what is shown or counted by <see cref="id"/>.</summary>
        public string Plays => echoOf ?? id;
        public string displayName;        // HUD name ("Order Footman")
        public string title;              // HUD title ("Order of Silence", "the Lightning Ascendant")

        // ---- stats ----
        /// <summary>JS health before the health scale (ADR-0010). Kage: <see cref="GameRules.PlayerMaxHp"/> (232 on a fresh save).</summary>
        public float jsHealth;
        /// <summary>Per-character pacing knob on top of the shared health scale (SAN-110).</summary>
        public float healthMul = 1f;
        /// <summary>Damage reduction 0..0.5 (JS <c>def</c>). Applied by the damage formula (ADR-0006, SAN-70).</summary>
        public float defense;
        /// <summary>Multiplier on the damage this character deals (JS <c>dmg</c>). Applied by the damage formula (ADR-0006, SAN-70).</summary>
        public float damageMul = 1f;
        /// <summary>Locomotion speed: walk, run, dash, jump distance (JS <c>speed</c>). Not the move rate.</summary>
        public float speedMul = 1f;
        /// <summary>Walk and run speed only (not dash or jump), on top of <see cref="speedMul"/>: a sub-boss's footwork (<see cref="SubBossTier"/>).</summary>
        public float groundSpeedMul = 1f;
        /// <summary>Attack playback rate (Footman 0.9). Applied by fractional move playback (ADR-0006, SAN-70).</summary>
        public float moveRate = 1f;
        /// <summary>
        /// Posture bar size (SAN-86): 60 for Kage and regular foes, larger for bosses (Raikon 100). A guarded hit fills it by
        /// damage x 1.5 (guard.json), so about two blocked strings break a regular guard.
        /// </summary>
        public float postureMax = 60f;
        /// <summary>Rigidbody2D mass; knockback impulses are divided by it (SAN-68).</summary>
        public float mass = 1f;
        /// <summary>Extra multiplier on knockback received, on top of mass.</summary>
        public float knockbackTaken = 1f;
        /// <summary>Uniform scale of the whole fighter (Ronin 1.04, Raikon about 1.24).</summary>
        public float bodyScale = 1f;
        /// <summary>Scale world-space hurt and strike radii with the posed skeleton.</summary>
        public bool scaleContactRadii;
        /// <summary>
        /// Her blade blows (<see cref="HitPoint.Blade"/>, <see cref="HitPoint.BladeN"/>) also strike with the forearm that carries each blade, elbow to
        /// wrist: for a long-armed fighter whose blades reach past a foe pressed against her (Akari, whose fans sit 1.2 m out), so a blow thrown
        /// point-blank lands where her arm passes through him. The blade's own samples come first, so a touch of both still reads as the blade's.
        /// </summary>
        public bool armStrikes;

        // ---- look ----
        /// <summary>Id of the part set that draws this character (<see cref="CharacterCatalog.PartSet"/>).</summary>
        public string partSet;
        public FighterColors colors;
        /// <summary>Kage’s cosmetic hair silhouette.</summary>
        public string hairstyle;
        /// <summary>The JS id of the equipped armour that is drawn on this character (Kage's part set layers it, <see cref="ArmorVisuals"/>); null, the starter or an id with no drawing = his plain coat.</summary>
        public string armor;

        // ---- fighting ----
        /// <summary>
        /// Weapon family id (ADR-0006): "katana", "twin", "spear", "chain", "cleaver", "fists", "tachi". The weapon
        /// decides: this is used when <see cref="weaponId"/> is null or its family isn't registered yet.
        /// </summary>
        public string family = "katana";
        /// <summary>
        /// This character's own move set in place of the one he shares with everyone who fights with his <see cref="family"/>
        /// (docs/foe-move-sets.md): takes the family's set, returns his. Null = the family's set. It is his only while he holds a
        /// weapon of that family; handed another, he fights with that weapon's family like anyone else.
        /// </summary>
        public System.Func<MoveSet, MoveSet> moveSet;
        /// <summary>
        /// A per-character blade length (SAN-107), in metres from the guard to the tip along the drawn blade (Sword-bone units, before the build scale).
        /// 0 (the default) = the family's <see cref="WeaponFamilyDef.bladeLength"/> times the weapon's reach. Set, it replaces both: <c>Fighter.SetBlade</c>
        /// puts the Blade hit points exactly this long, so a character whose painted weapon is not the family's length (Raikon's tachi) hits where it is drawn.
        /// </summary>
        public float bladeLength;
        /// <summary>JS weapon id for stats and drawing; null = the family's reference weapon.</summary>
        public string weaponId;
        /// <summary>Weapon level 1..8 (the player's upgrade; foes fight at 1). Scales damage, move rate and reach (ADR-0006).</summary>
        public int weaponLevel = 1;
        /// <summary>The summed perks of the equipped helmet and armour (Kage only, from his save; SAN-84). None for every foe.</summary>
        public GearPerks perks;
        /// <summary>
        /// The AI profile (<see cref="AiProfiles"/>, SAN-95): "regular", "agile", "defensive", "ranged", "heavy" or "boss", the JS archetype (from
        /// <see cref="FromJs"/>), or <see cref="AiProfiles.LegacyId"/> for the Ronin's pre-SAN-95 behaviour; null for the player.
        /// </summary>
        public string aiProfile;
        /// <summary>How often the AI throws an attack it has chosen, 0..1 (1 = the profile as is). The tutorial Hollow uses 0.3. A per-character knob on top of the profile.</summary>
        public float attackRate = 1f;
        /// <summary>
        /// A parry rate of this character's own, 0..1, that replaces its profile's (SAN-91, SAN-95). 0 (the default) means the profile's: regular 0.06,
        /// agile 0.05, defensive 0.16, ranged 0.04, heavy 0, boss 0.12 (the JS <c>parry</c> column). A parry attempt presses Guard half a parry window before the blow.
        /// </summary>
        public float parryRate;
        /// <summary>Added to the AI's stage level (0 easy .. 1 hard) for this character: a sub-boss's rank on the Act I ladder (<see cref="SubBossTier"/>).</summary>
        public float aiSkill;
        /// <summary>Metres: further from its target than this, the AI holds forward long enough to break into a run instead of walking in short steps. 0 = never.</summary>
        public float runInBeyond;
        /// <summary>
        /// Metres: where the AI stands and strikes from when this character's weapon reaches further than the shared melee range
        /// (<see cref="AiTuning.meleeReach"/>), in place of his profile's preferred range. 0 = the shared one.
        /// </summary>
        public float fightRange;
        /// <summary>
        /// How many times in a row the AI may step out of an attack (a back step, a roll, an ability that starts untouchable) before it has to strike:
        /// after that it guards instead. 0 (the default) = no limit.
        /// </summary>
        public int evadeLimit;
        /// <summary>
        /// 0..1: how often the AI meets a player who presses one button (<see cref="AIInputSource.ReadsOneButton"/>) or one string
        /// (<see cref="AIInputSource.ReadsString"/>) over and over with its guard already up, and answers when his string is spent. Going on with it turns
        /// that guard into parries, and then has him shoved out (<see cref="AIInputSource.SpamStage"/>). A player who mixes his blows never sees any of it.
        /// 0 (the default) = it doesn't notice. Every boss and sub-boss has it.
        /// </summary>
        public float oneButtonGuard;
        /// <summary>
        /// For a foe without a style of his own what <see cref="FoeStyle.MindsItsReach"/> and <see cref="FoeStyle.PicksItsMoment"/> are for one with it: no blow that would pass over a Kage who stands
        /// inside it or that he would cut into, and an answer from up close to a string he has read. Act III's mini-bosses and its guard. It takes <see cref="oneButtonGuard"/> to read anybody.
        /// </summary>
        public bool mindsItsReach;
        /// <summary>What he does about a Kage on a ledge above him (<see cref="LedgeWay"/>, docs/foes-on-ledges.md). Only read in an arena with ledges.</summary>
        public LedgeWay ledgeWay;
        /// <summary>
        /// What a foe who throws (<see cref="LedgeWay.Throws"/>) has with him when nothing lies about: "keg" for a powder bearer, by the names in <see cref="RoadThing"/>. Null: he throws only
        /// what he finds. Only on a road with things.
        /// </summary>
        public string ownThing;
        /// <summary>The ability he throws it up with, if he has a throw of his own: he then never fetches what lies about. Null: he throws as Kage does (<see cref="Things.ThrowUp"/>).</summary>
        public string ownThrow;
        /// <summary>Ability ids this character may use, in slot order (ADR-0008).</summary>
        public List<string> abilities = new();
        /// <summary>BossDef id when the character has phases (ADR-0008); else null.</summary>
        public string bossId;
        public CharacterFlags flags;

        // ---- gameplay skeleton ----
        /// <summary>Hurt circles on the 20-bone skeleton; null = Kage's layout, scaled by <see cref="bodyScale"/>.</summary>
        public List<HurtDef> hurt;

        /// <summary>True for the player's character (no AI profile).</summary>
        public bool IsPlayer => aiProfile == null;

        /// <summary>Health at fight start: JS health × healthMul × the shared health scale (ADR-0010).</summary>
        public float MaxHealth() => (float)((double)jsHealth * healthMul * Tuning.Get<HealthTuning>().healthScale);

        /// <summary>A copy that can be changed without touching the original (lists are copied too).</summary>
        public CharacterDef Clone()
        {
            var c = (CharacterDef)MemberwiseClone();
            c.abilities = abilities != null ? new List<string>(abilities) : null;
            c.hurt = hurt != null ? new List<HurtDef>(hurt) : null;
            return c;
        }

        /// <summary>
        /// A character with the JS stats of an ENEMIES entry (raw <c>hp</c>, <c>def</c>, <c>dmg</c>, <c>speed</c>, name,
        /// title, AI archetype, weapon, build scale, <c>heavyArmor</c> and <c>noGrab</c>; ADR-0010). The character file adds
        /// the Unity values: part set, family, mass, posture, move rate, colours. Null when the id is unknown.
        /// </summary>
        public static CharacterDef FromJs(string enemyId)
        {
            var e = JsTables.Enemy(enemyId);
            if (e == null) return null;
            var c = new CharacterDef
            {
                id = e.Id,
                displayName = e.Name,
                title = e.Title,
                jsHealth = e.Hp,
                healthMul = HealthTuning.MulOf(e.Id),     // the pacing multiplier of Tuning/health.json (SAN-110)
                defense = (float)e.Def,
                damageMul = (float)e.Dmg,
                speedMul = (float)e.Speed,
                bodyScale = e.Build != null ? (float)e.Build.Scale : 1f,
                weaponId = e.Weapon,
                aiProfile = e.Ai,
                abilities = new List<string>(e.Abilities ?? new string[0]),
            };
            // a JS boss lists its abilities only in its phases: the slots are every phase's abilities in first-use order (ADR-0008)
            if (c.abilities.Count == 0 && e.Phases != null)
                foreach (var p in e.Phases)
                    foreach (var a in p.Abilities ?? new string[0])
                        if (!c.abilities.Contains(a)) c.abilities.Add(a);
            if (e.HeavyArmor) c.flags |= CharacterFlags.Armour;
            if (e.NoGrab) c.flags |= CharacterFlags.NoGrab;
            if (e.Phases != null && e.Phases.Length > 0) c.bossId = e.Id;      // the boss data is the JS phases until the boss's own entry (BossCatalog, SAN-102)
            return c;
        }
    }
}
