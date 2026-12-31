using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The colours a weapon's own strikes and trail are drawn in (docs/weapon-styles.md, <see cref="WeaponStyle.look"/>): a body, a hot core and a
    /// dark rim. Compared by reference: a trail draws the sun's, the reaper's and the earth's strokes differently (<see cref="MotionTrail"/>).
    /// </summary>
    public sealed class WeaponLook
    {
        public readonly Color col, hot, deep;

        /// <summary>For a weapon whose style brings its colours in a file of its own.</summary>
        internal WeaponLook(string col, string hot, string deep) { this.col = KMath.Hex(col); this.hot = KMath.Hex(hot); this.deep = KMath.Hex(deep); }

        /// <summary>Yari: gold, a pale sun core, a scorched brown.</summary>
        public static readonly WeaponLook Sun = new("#ffac19", "#fff7ca", "#190e0b");
        /// <summary>Yamigama: reaper violet, a pale orchid core, the dark itself.</summary>
        public static readonly WeaponLook Reaper = new("#9a3cff", "#f0c8ff", "#06020c");
        /// <summary>Iwakudaki: gold, a cream-white core, a buried brown-black.</summary>
        public static readonly WeaponLook Earth = new("#ffb51f", "#fff1bf", "#1e1200");

        // Weapon styles with an explicit look take precedence. Every other weapon takes the colour of its metal,
        // engraving or element of their drawing. Keep this out of the impact and damage rules.
        static readonly WeaponLook Crimson = new("#ed263d", "#ffe0ad", "#340411");
        static readonly WeaponLook Violet = new("#a46bff", "#f0e6ff", "#12052a");
        static readonly WeaponLook Steel = new("#b9bdc7", "#f7fbff", "#171520");
        static readonly WeaponLook Storm = new("#38c8ff", "#e6f9ff", "#021626");
        static readonly WeaponLook Water = new("#2f9dff", "#d4f1ff", "#001428");
        static readonly WeaponLook Flame = new("#ff3a1c", "#ffd2a0", "#2a0500");
        static readonly WeaponLook Thunder = new("#ef2537", "#fff3be", "#2a0413");
        static readonly WeaponLook Memory = new("#dc7f30", "#fff2b5", "#27132a");

        public static WeaponLook For(string weapon) => WeaponStyles.Of(weapon)?.look ?? (weapon switch
        {
            "mumei" => Steel,
            "kagetsu" => Crimson,
            "shizuka" => Violet,
            "tsubame" => Storm,
            "onikiri" => Flame,
            "mizuchi" => Water,
            "raiko_no_tachi" => Thunder,
            "shinsen" => Sun,
            "mugen_no_ha" => Violet,
            "vanguard_yari" => Violet,
            "kagehira_yurei" => Memory,
            _ => null
        });
    }
}
