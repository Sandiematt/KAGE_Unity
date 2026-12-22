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

        WeaponLook(string col, string hot, string deep) { this.col = KMath.Hex(col); this.hot = KMath.Hex(hot); this.deep = KMath.Hex(deep); }

        /// <summary>Yari: gold, a pale sun core, a scorched brown.</summary>
        public static readonly WeaponLook Sun = new("#ffac19", "#fff7ca", "#190e0b");
        /// <summary>Yamigama: reaper violet, a pale orchid core, the dark itself.</summary>
        public static readonly WeaponLook Reaper = new("#9a3cff", "#f0c8ff", "#06020c");
        /// <summary>Iwakudaki: gold, a cream-white core, a buried brown-black.</summary>
        public static readonly WeaponLook Earth = new("#ffb51f", "#fff1bf", "#1e1200");
    }
}
