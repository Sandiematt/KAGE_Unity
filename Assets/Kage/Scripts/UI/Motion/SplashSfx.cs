namespace Kage
{
    /// <summary>Air leads the stroke. Steel lands with the spark on the splash timeline.</summary>
    public static class SplashSfx
    {
        public const float Lead = .06f;
        static readonly float[] Pan = { -.24f, -.08f, .08f, .24f };
        static readonly string[] Cuts = { "ui_slash_k", "ui_slash_a", "ui_slash_g", "ui_slash_e" };

        public static void Play(int i)
        {
            bool final = i == Cuts.Length;
            KageAudio.Menu?.PlayKeyIn(final ? "ui_splash_reveal" : Cuts[i], SfxCategory.Splash,
                pan: final ? 0f : Pan[i]);
        }
    }
}
