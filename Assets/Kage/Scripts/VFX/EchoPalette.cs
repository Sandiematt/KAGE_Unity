using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The colours of everything that is Hollow in Act IV (docs/act4-design.md): the sprites that SpriteHollow.shader repaints, the effects of the three echoes, and all of Corrupted Rem's.
    /// Act II's Hollows keep theirs, HollowPalette. Dark, Mid, Light and Rim are one ramp, from ink to glint. <see cref="Unblockable"/> and <see cref="SafeFloor"/> are signs: nothing else may have their colour.
    /// </summary>
    public static class EchoPalette
    {
        public static readonly Color Dark = KMath.Hex("#1B102E"), Mid = KMath.Hex("#7B46D4"), Light = KMath.Hex("#C79BFF"), Rim = KMath.Hex("#F1DEFF");
        /// <summary>No guard and no parry stops it. Steel that can be parried glints in <see cref="Rim"/>.</summary>
        public static readonly Color Unblockable = KMath.Hex("#FF4FD8"), UnblockableDark = KMath.Hex("#3B0A59");
        /// <summary>Where nothing will strike.</summary>
        public static readonly Color SafeFloor = KMath.Hex("#FFF8F0");
        /// <summary>A beat that comes late.</summary>
        public static readonly Color Delayed = KMath.Hex("#9A4DFF");
        /// <summary>The echo of Takashi's Susanoo: its lacquer (at .26 before him) and its edges.</summary>
        public static readonly Color Titan = KMath.Hex("#6D38C9"), TitanEdge = KMath.Hex("#E2C8FF");

        /// <summary>A colour of the original effect in the ramp: as bright as it was, in violet. Alpha stays.</summary>
        public static Color Of(Color c)
        {
            float v = Mathf.Clamp01(c.r * .299f + c.g * .587f + c.b * .114f);
            Color to = v < .40f ? Color.Lerp(Dark, Mid, v / .40f) : v < .72f ? Color.Lerp(Mid, Light, (v - .40f) / .32f) : Color.Lerp(Light, Rim, (v - .72f) / .28f);
            return to.WithA(c.a);
        }
    }
}
