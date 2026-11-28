using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Survivor's colours (SAN-136): the Order's slate world worn thin. A civilian's patched slate coat (not the soldiers' lacquer), a bone
    /// head wrap, a grey beard, bare cold-dulled skin and straw sandals, under the Order's cold back-light (<see cref="OrderPalette.Rim"/>).
    /// </summary>
    public static class SurvivorPalette
    {
        public static readonly Color Coat = KMath.Hex("#3A424C");          // the patched over-coat
        public static readonly Color CoatDeep = KMath.Hex("#2B3139");
        public static readonly Color CoatFar = KMath.Hex("#1F242B");       // the coat on the far side of the body
        public static readonly Color PatchWarm = KMath.Hex("#4D4A43");     // a patch cut from a brown-grey cloth
        public static readonly Color PatchCold = KMath.Hex("#2E3A46");     // a patch cut from a bluer one
        public static readonly Color Stitch = KMath.Hex("#8E8777");        // the coarse thread round a patch
        public static readonly Color Under = KMath.Hex("#6C6A63");         // the under-kimono at the collar
        public static readonly Color Trousers = KMath.Hex("#2A2E34");
        public static readonly Color TrousersFar = KMath.Hex("#1C1F24");
        public static readonly Color Wrap = KMath.Hex("#B7B0A1");          // the head wrap and the shin wraps
        public static readonly Color WrapShade = KMath.Hex("#847D70");
        public static readonly Color Skin = KMath.Hex("#A28E7C");
        public static readonly Color SkinShade = KMath.Hex("#6C5D51");
        public static readonly Color Beard = KMath.Hex("#C9C6BE");
        public static readonly Color BeardShade = KMath.Hex("#8F8C86");
        public static readonly Color Eye = KMath.Hex("#17181B");
        public static readonly Color Straw = KMath.Hex("#7A6A4E");         // the rope belt and the waraji
        public static readonly Color StrawDark = KMath.Hex("#4E432F");
        public static readonly Color Rim = OrderPalette.Rim;
    }
}
