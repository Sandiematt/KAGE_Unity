using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Kage
{
    /// <summary>
    /// The one place that says what a phone or a browser gets less of than a desktop: frame rate, antialiasing, film grain, the gear's samples,
    /// the resident sprite budget and how much the splash builds ahead. Nothing here reaches the fight: its clock, moves and hits are the same everywhere.
    /// </summary>
    public static class PlatformQuality
    {
#if UNITY_ANDROID || UNITY_IOS || UNITY_WEBGL
        const bool BuiltConstrained = true;
#else
        const bool BuiltConstrained = false;
#endif

        const long MiB = 1024L * 1024L;

        /// <summary>
        /// Forces the mobile/WebGL limits on (true) or off (false) whatever the build target is; null follows the target. The Editor sets it from
        /// KAGE > Performance > Preview Mobile and WebGL Limits. Set it before the campaign or the arena starts: worlds read it as they are built.
        /// </summary>
        public static bool? Override { get; set; }

        /// <summary>True on Android, iOS and WebGL, or when <see cref="Override"/> says so.</summary>
        public static bool Constrained => Override ?? BuiltConstrained;

        /// <summary>The most frames a second the game asks for. The fight steps 60 times a second either way.</summary>
        public static int TargetFrameRate => Constrained ? 60 : 120;

        public static bool FilmGrain => !Constrained;

        /// <summary>Samples a pixel of Kage's gear, drawn off screen (<see cref="KageDresser"/>).</summary>
        public static int GearSamples => Constrained ? 1 : 2;

        /// <summary>The most picture pixels his gear gets for each of his sheets'.</summary>
        public static int MostGearDensity => Constrained ? 1 : 2;

        /// <summary>
        /// Resident sprite memory the campaign session keeps between screens. Desktop, 1,650 MiB: fits the heaviest stage (Raikon 999 MiB + Kage 496 MiB
        /// + KageBare 109 MiB = 1,604 MiB) or Kage + KageBare + 3-4 Armory weapons, inside a 4 GB GPU. What the stage in play needs is held whatever
        /// the budget is: a small one only stops the cache from keeping, or reading ahead, anything else.
        /// </summary>
        public static long SpriteBudgetBytes => (Constrained ? 256L : 1650L) * MiB;

        /// <summary>The splash builds every look, fighter and stage once to warm their caches. A phone builds each when it is first needed.</summary>
        public static bool PreloadWorlds => !Constrained;

        /// <summary>Menu portraits kept as still pictures, about 1 MiB each.</summary>
        public static int PortraitsKept => Constrained ? 6 : 16;

        /// <summary>SMAA on the camera that shows the game; none on a phone or in a browser.</summary>
        public static void ApplyAntialiasing(UniversalAdditionalCameraData data)
        {
            if (data != null) data.antialiasing = Constrained ? AntialiasingMode.None : AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        }
    }
}
