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
        /// <summary>
        /// No guard stops it. Alone it means that no parry does either. Round a clear heart of <see cref="Rim"/> it means that a parry does, as crimson and gold do with the bosses the echoes repeat.
        /// Steel that can be guarded and parried glints in <see cref="Rim"/> alone.
        /// </summary>
        public static readonly Color Unblockable = KMath.Hex("#FF4FD8"), UnblockableDark = KMath.Hex("#3B0A59"), UnblockableLit = KMath.Hex("#FF9DEB");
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

        /// <summary>The same for a colour that may be the act's own already: violet and magenta stay as they are, as in HollowFx of Resources/Kage/Hollow.hlsl.</summary>
        public static Color Keep(Color c)
        {
            float blue = c.b / Mathf.Max(c.r, 1e-4f), green = c.g / Mathf.Max(c.r, 1e-4f);
            bool violet = blue >= 1f && c.r - c.g > .05f * c.b, magenta = c.r > .5f && blue >= .82f && blue < 1f && green < .56f;      // a dark one is some wine-red of the original's
            return violet || magenta ? c : Of(c);
        }

        /// <summary>A colour of a warning that nothing stops the blow: black to dark violet, whatever was red to magenta, white to a light magenta, for a white heart would say that a parry helps.</summary>
        public static Color Warns(Color c)
        {
            float v = Mathf.Clamp01(c.r * .299f + c.g * .587f + c.b * .114f);
            return (v < .34f ? Color.Lerp(UnblockableDark, Unblockable, v / .34f) : Color.Lerp(Unblockable, UnblockableLit, (v - .60f) / .40f)).WithA(c.a);
        }
    }
}
