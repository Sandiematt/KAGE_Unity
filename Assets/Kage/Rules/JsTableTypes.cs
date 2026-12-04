using System.Collections.Generic;

namespace Kage.Rules
{
    // Row types of the generated JS content tables (JsTables.g.cs, ADR-0010). Plain data: the export script fills them with
    // the values the JS game has once every module has loaded. A field the JS entry doesn't have keeps its default here.
    // Defaults mirror the JS reads: `dmg || 1`, `speed || 1`, a build's `legs`, `head` and `arms` are 1.

    /// <summary>One rarity step (JS GEAR_TIERS).</summary>
    public sealed class JsTier
    {
        public string Id;
        public int Rank;
        public string Label;
    }

    /// <summary>A weapon (JS WEAPONS), shop, trophy or enemy-only.</summary>
    public sealed class JsWeapon
    {
        public string Id, Name, Cls, Tab, Tier, Base, Stance, Hint, Desc, Lore;
        /// <summary>"0", "1", "2" or "dual".</summary>
        public string Hands;
        public int Len;
        /// <summary>[damage, speed, reach] at weapon level 1.</summary>
        public int[] Stats;
        public int Price, Gems;
        public bool Exclusive, Enemy;
    }

    /// <summary>A helmet or an armour (JS HELMETS, ARMORS).</summary>
    public sealed class JsGear
    {
        public string Id, Name, Tier, Look, Hue, Hint, GivenBy, Lore;
        public double Def;
        public int Hp, Price, Gems;
        public Dictionary<string, double> Perks;
        public bool Exclusive, Enemy, Retired, NgOnly;
    }

    public sealed class JsBuild
    {
        public double Scale = 1, W = 10, Legs = 1, Head = 1, Arms = 1;
    }

    /// <summary>A boss phase: starts when health falls to <see cref="At"/> (a fraction).</summary>
    public sealed class JsPhase
    {
        public string Name;
        public double At;
        public string[] Abilities = new string[0];
        public bool Aggressive, Berserk;
        public double SecondWave;
    }

    /// <summary>A foe (JS ENEMIES): the Prologue and Act I regular foes, the four sub-bosses, Raikon and the Hollow Husk, then (SAN-154) Young Rem, the four Act II sub-bosses and the Hollow Ward and Mimic. Stats are the values after the JS style files' overrides.</summary>
    public sealed class JsEnemy
    {
        public string Id, Name, Title, Type, Family, Unit, Outfit, Ai, Weapon, Helmet, Armor, Eye, Accent, LongScarf;
        public string Defeat, Taunt, Tip, Lore, DefeatLine, Win;
        public int Rank, Hp;
        public double Def, Dmg = 1, Speed = 1, FlashEyes;
        public JsBuild Build = new JsBuild();
        public bool HeavyArmor, NoGrab, Tutorial;
        public JsPhase[] Phases = new JsPhase[0];
        public string[] Abilities = new string[0];
    }

    /// <summary>
    /// A boss ability the exported foes use (JS BOSS_ABILITIES: cooldown in seconds, distance band in pixels, pick chance) and, for an
    /// Act I sub-boss's reduced Raikon move (JS RAIKON_VARIANTS), the variant's numbers: the base move, its call-out, how long a counter
    /// stance is held, the punish delay, the damage multiplier, whether the punish breaks guards (null = the base move's), the wind-up
    /// fraction, the shockwave, the reach and dash, and whether a Thunder Swing sends its wave. For an Act II sub-boss's reduced Akari move (JS
    /// AKARI_VARIANTS; SAN-154) the same row carries the variant's damage (<see cref="Dmg"/> for one number, <see cref="DmgRange"/> for the
    /// [low, high] pair of a Twin Fang), the step length (<see cref="Dist"/>) and the smoke puff (<see cref="SmokeLife"/> s, <see cref="SmokeRadius"/> px).
    /// Seconds and pixels as in the JS (ADR-0010).
    /// </summary>
    public sealed class JsBossAbility
    {
        public string Id, Base, Label;
        public double Cd, Chance;
        public double[] Range;
        public double Stance, Punish, Dmg, Windup, Shock, ShockLife, Reach, Dash;
        public double[] DmgRange;
        public double Dist, SmokeLife, SmokeRadius;
        public bool? Unb, Wave;
    }

    /// <summary>A basic move (JS MOVES): timing [wind-up, active, recovery] in seconds, damage, hit box [x, y, w, h] in pixels (SAN-104).</summary>
    public sealed class JsMove
    {
        public string Id, Kind;
        public double[] T = new double[0];
        public double Dmg;
        public double[] Box;
    }

    /// <summary>A projectile (JS PROJ): speed px/s, radius px, damage, hitstun s, knockback and lift px/s, life s, gravity; knock-down, unblockable, ground wave (SAN-104).</summary>
    public sealed class JsProjectile
    {
        public string Id;
        public double Speed, R, Dmg, Hs, Kb, Up, Life, Grav, Imp;
        public bool Kd, Unb, Ground;
    }

    /// <summary>
    /// Shiden's Braced Spear (JS <c>SHIDEN_BRACE</c>, 41-styles/shiden.js; SAN-106): how long the brace is held (s), how far the thrust
    /// carries (px, x his scale), how close a rushing Kage must come before the point goes out (px, x his scale), the thrust's damage, and
    /// how long he stands open after lifting the point when nobody came (s).
    /// </summary>
    public sealed class JsBrace
    {
        public double Hold, Reach, Trigger, Dmg, Open;
    }

    /// <summary>
    /// Raikon's Skyfall (JS <c>RAIKON_SKYFALL</c>, 10-data.js; SAN-107): its cooldown (s), the distance band he calls it from (px), the chance, how
    /// long the mark follows his foe while the storm gathers (s, x the mode's wind-up), how long from the lock to the bolt (s: the dodge window), the
    /// strike's width (px), its damage, how long a struck foe stays electrified (s) and the lightning's colour.
    /// </summary>
    public sealed class JsSkyfall
    {
        public double Cd, Chance, Charge, Fall, Width, Dmg, Zap;
        public double[] Range;
        public string Color;
    }

    /// <summary>
    /// Raikon's Redline Counter stance (JS <c>RAIKON_STYLE.redline</c>, 41-styles/raikon.js; SAN-107): its cooldown (s), how long before the stance can
    /// catch a blow (s), how long it is held in phase two and in phase three (s), the punish's delay (s x the mode's wind-up) and damage, how long he
    /// stands open once the stance is spent (s), the share of the JS guard (out of 100) the spent stance costs him, and what each blow into the spent
    /// stance costs him on top.
    /// </summary>
    public sealed class JsRaikonRedline
    {
        public double Cd, Settle, Punish, Dmg, Spent, SpentPosture, HurtPosture;
        public double[] Stance;
    }

    /// <summary>
    /// The Interlude spar's settings (JS <c>SPAR</c>, 10-data.js; SAN-154): the round's clock (s), the health fraction either brother falls to
    /// before Takashi stops it, and young Kage's fixed character.
    /// </summary>
    public sealed class JsSpar
    {
        public double Timer, InterruptAt;
        public JsSparKage Kage = new JsSparKage();
    }

    /// <summary>Young Kage in the spar (JS <c>SPAR.kage</c>): fixed health, weapon, helmet, armour and build, whatever the player owns.</summary>
    public sealed class JsSparKage
    {
        public int Hp;
        public string Weapon, Helmet, Armor;
        public JsBuild Build = new JsBuild();
    }

    /// <summary>A foe role's multipliers on its AI tuning (JS BUDO.roles: regular, sub, boss), e.g. the wind-up of its tells (SAN-104).</summary>
    public sealed class JsAiRole
    {
        public string Id;
        public double Hp = 1, Dmg = 1, Aggr = 1, Guard = 1, Parry = 1, React = 1, Punish = 1, Idle = 1, Windup = 1, Recovery = 1;
    }

    /// <summary>A difficulty mode (JS DIFFICULTIES): multipliers on today's tuning; Normal is all 1 (SAN-104 reads its wind-up).</summary>
    public sealed class JsDifficulty
    {
        public string Id;
        public double Hp = 1, Dmg = 1, BossHp = 1, BossDmg = 1, Windup = 1, Recovery = 1;
    }

    /// <summary>One string of a fighting style: the moves in order, the distance band in pixels, its weight, its tell in seconds, and whether it plays only in a situation (code).</summary>
    public sealed class JsStyleString
    {
        public string[] Seq = new string[0];
        public double[] Range = new double[0];
        public double W, Tell;
        public bool When;
    }

    /// <summary>A foe's fighting style (JS FIGHT_STYLES): its school, its strings (SAN-104) and its poise (posture gained x poise; 1 when the style has none; SAN-106).</summary>
    public sealed class JsFightStyle
    {
        public string Id, Art;
        public double Poise = 1;
        public JsStyleString[] Strings = new JsStyleString[0];
    }

    /// <summary>One AI archetype (JS AI_PROFILES): a design brief for the Unity AI profiles.</summary>
    public sealed class JsAiProfile
    {
        public string Id;
        public double Pref, Aggr, Block, Parry, Dodge, Jump, Punish, Grab, Kunai, DashIn;
        public double[] React;
        public int[] Combo;
        public bool Ranged, Heavy;
    }

    public sealed class JsTutorialStep
    {
        public string Id, Verb, Hint;
    }

    /// <summary>Unit conversion from the JS game (ADR-0010).</summary>
    public static class JsUnits
    {
        /// <summary>JS pixels per metre (the JS body is about 200 px tall, Kage about 1.75 m).</summary>
        public const double PxPerMetre = 115;

        public static double PxToMetres(double px) { return px / PxPerMetre; }
    }
}
