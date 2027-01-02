using UnityEngine;
using static Kage.Silhouettes;

namespace Kage
{
    /// <summary>
    /// The Fortress of Silence (SAN-338, Act III), until its scenes are painted: a light yellow sky, one large pale sun with a soft rim above head height
    /// that drifts slowly with the camera, two low pale ridges and a calm floor. No buildings, props, trees, petals or weather.
    /// </summary>
    public sealed class FortressBackdrop : ILocationPainter
    {
        public static readonly FortressBackdrop Instance = new();

        public string Name => "Fortress";

        /// <summary>Height of the sun's centre in <see cref="BackdropLayer.FarWeather"/> coordinates (above fighter head height).</summary>
        public const float SunY = 2.95f;

        /// <summary>Radius of the pale sun disc (metres).</summary>
        public const float SunRadius = 0.80f;

        static readonly Color SkyTop = KMath.Hex("#D2AE4F"),
            SkyMid = KMath.Hex("#EBD488"),
            SkyLow = KMath.Hex("#F6EAB8"),
            Sun = KMath.Hex("#FFFBEA"),
            FarRidge = KMath.Hex("#DCC27A"),
            NearRidge = KMath.Hex("#C4A55A"),
            Ground = KMath.Hex("#6B5522"),
            GroundDeep = KMath.Hex("#4A3A14"),
            GroundEdge = KMath.Hex("#8E7434");

        public void Paint(BackdropCanvas c)
        {
            // ---- sky: light yellow, darkest at the top and palest toward the horizon ----
            c.Sky(new[] { -6f, 0.4f, 1.55f, 2.75f, 4.35f, 14f }, new[] { SkyLow, SkyLow, SkyLow, SkyMid, SkyTop, SkyTop });

            // ---- far weather: one large pale sun above head height, drifting gently with the camera ----
            const BackdropLayer FW = BackdropLayer.FarWeather;
            float sunX = (c.SpanStart + c.SpanEnd) * 0.5f * (1f - BackdropCanvas.FactorOf(FW)) + 1.0f;
            var sunPos = new Vector2(sunX, SunY);
            c.Glow(FW, "SunHalo", sunPos, SunRadius * 2.1f, Sun.WithA(0.35f), 1.06f, 1.02f, 0);
            c.Glow(FW, "SunRim", sunPos, SunRadius * 1.34f, Sun.WithA(0.5f), 1f, 1f, 1);
            c.Poly(FW, "Sun", Ellipse(sunPos, SunRadius, SunRadius, 64), Sun, 2);

            // ---- far: two low pale ridges, below the chest of whoever fights, so that he stands against the light sky: Kage and the foes of the roads are
            // black, and the sub-bosses' yellows are told from the ridges by their ink ----
            const BackdropLayer F = BackdropLayer.Far;
            // Takashi's Susanoo takes the camera further back than any other fight, and past the ends of the stage
            const float Wider = 9f;
            float from = c.From(F) - Wider, to = c.To(F) + Wider;
            c.Poly(F, "FarRidge", Range(from, to, 0.80f, 0.24f, 0.9f, 19 + c.Seed % 17, -3f, 1.4f), FarRidge, 0);
            c.Poly(F, "NearRidge", Range(from, to, 0.46f, 0.18f, 1.3f, 43 + c.Seed % 17, -3f, 1.1f), NearRidge, 1);

            // ---- floor: calm ground in the Act III ground colour ----
            const BackdropLayer FL = BackdropLayer.Floor;
            float x0 = c.SpanStart - 25f, x1 = c.SpanEnd + 25f;
            c.Band(FL, "Ground", x0, x1, -9f, 0f, GroundDeep, Ground, 0);
            c.Poly(FL, "Edge", Rect(x0, -0.02f, x1, 0.02f), GroundEdge, 1);
        }
    }
}
