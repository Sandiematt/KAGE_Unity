using System.Collections.Generic;
using UnityEngine;
using static Kage.Silhouettes;

namespace Kage
{
    /// <summary>
    /// The Outer Districts of Yomi (SAN-144; screenplay Act I Scene 1): road 1 and Kuroe's arena. An overcast slate dusk with a thin warm band
    /// low on the horizon; the Order's high fortress small on a far ridge; rows of district houses with tiled roofs and a few lit windows,
    /// chimney smoke rising; on the street, notice boards with names struck out in red ink (a big one in Kuroe's arena, where she paints),
    /// lantern posts and shuttered stalls on cobbles; a clear patch near the road start for the Survivor's fire. Smoke drifts over it all with
    /// the odd ember. Palette: the Order's slate, a little warm light, and the red of the censor's ink.
    /// </summary>
    public sealed class OuterDistrictsBackdrop : ILocationPainter
    {
        public static readonly OuterDistrictsBackdrop Instance = new();

        public string Name => "OuterDistricts";

        /// <summary>The clear patch on road 1 (metres) where the Survivor keeps his fire: no props stand there.</summary>
        public const float FireSpotX = 3.2f, FireSpotHalf = 2.2f;

        /// <summary>Where Kuroe's notice board stands in her arena (metres from its middle).</summary>
        public const float KuroeBoardX = -3.6f;

        static readonly Color SkyTop = KMath.Hex("#171B22"), SkyHigh = KMath.Hex("#41415B"), SkyMid = KMath.Hex("#656279"),
            SkyLow = KMath.Hex("#8D8191"), Horizon = KMath.Hex("#C59A86"), Warm = KMath.Hex("#C98B5A"),
            CloudDark = KMath.Hex("#353749"), CloudLit = KMath.Hex("#525365"),
            Ridge = KMath.Hex("#262B33"), Fortress = KMath.Hex("#444451"), FortressLight = KMath.Hex("#C9A45C"),
            HouseFar = KMath.Hex("#555366"), House = KMath.Hex("#746677"), RoofTile = KMath.Hex("#484758"), Window = KMath.Hex("#D9A55E"),
            Wood = KMath.Hex("#554153"), WoodLit = KMath.Hex("#91776F"), Paper = KMath.Hex("#BDB5A2"), PaperShade = KMath.Hex("#8E8778"), Ink = KMath.Hex("#9E2A2E"),
            Shutter = KMath.Hex("#61596A"), Awning = KMath.Hex("#806575"), LanternLit = KMath.Hex("#E0A35A"),
            Cobble = KMath.Hex("#595966"), CobbleDark = KMath.Hex("#24282E"), CobbleLine = KMath.Hex("#1A1D22"), Edge = KMath.Hex("#5A606A"),
            Front = KMath.Hex("#101317"), SmokeC = KMath.Hex("#5E6168"), Ember = KMath.Hex("#F2A55A");

        public void Paint(BackdropCanvas c)
        {
            bool arena = c.SpanEnd - c.SpanStart < 20f;

            // ---- sky: overcast slate, a thin warm band at the horizon ----
            c.Sky(new[] { -6f, -0.3f, 0.6f, 1.6f, 3.0f, 4.8f, 14f }, new[] { Horizon, Horizon, SkyLow, SkyMid, SkyHigh, SkyTop, SkyTop });

            // ---- far weather: the warm smudge where the sun went down, heavy cloud banks over it ----
            const BackdropLayer FW = BackdropLayer.FarWeather;
            c.Glow(FW, "Afterglow", new Vector2(3f, 0.5f), 3.2f, Warm.WithA(0.22f), 2.2f, 0.45f);
            var clouds = new List<(Vector2[], Color)>();
            for (int i = 0; i < 12; i++)
            {
                float cx = Mathf.Lerp(-18f, 18f, c.H(10 + i)), cy = 1.6f + c.H(20 + i) * 3f, w = 2.5f + c.H(30 + i) * 3.5f;
                clouds.Add((CloudBank(new Vector2(cx, cy), w, 0.45f + 0.3f * c.H(40 + i), i + 20), (i % 3 == 0 ? CloudLit : CloudDark).WithA(0.85f)));
            }
            c.Multi(FW, "CloudBanks", clouds, 1);

            // ---- far: a ridge with the Order's high fortress on it, small, a few lights ----
            const BackdropLayer F = BackdropLayer.Far;
            c.Poly(F, "Ridge", Range(c.From(F), c.To(F), 0.3f, 0.55f, 1.1f, 13, -3f, 1.4f), Ridge);
            float fx = (c.SpanStart + c.SpanEnd) * 0.5f * (1f - BackdropCanvas.FactorOf(F)) + 2.5f;
            var fort = new List<(Vector2[], Color)>();
            DrawFortress(fort, fx, 1.05f, Fortress);
            c.Ink(F, "Fortress", fort, 1);
            var lights = new List<(Vector2[], Color)>();
            for (int i = 0; i < 6; i++) lights.Add((Rect(fx - 0.5f + c.H(60 + i) * 1f, 1.3f + c.H(70 + i) * 0.9f, fx - 0.48f + c.H(60 + i) * 1f, 1.33f + c.H(70 + i) * 0.9f), FortressLight.WithA(0.8f)));
            c.Multi(F, "FortressLights", lights, 2);

            // ---- mid: rows of district houses, tiled roofs, a few lit windows ----
            const BackdropLayer M = BackdropLayer.Mid;
            var far = new List<(Vector2[], Color)>();
            var near = new List<(Vector2[], Color)>();
            var wins = new List<(Vector2[], Color)>();
            int n = 0;
            for (float x = c.From(M); x < c.To(M); n++)
            {
                float w = 1.2f + c.H(100 + n) * 1.4f, h = 0.7f + c.H(120 + n) * 0.6f;
                DrawHouse(far, x, 0.35f, w * 0.8f, h * 0.9f, HouseFar, HouseFar);
                x += w * 0.85f;
            }
            n = 0;
            for (float x = c.From(M) + 0.6f; x < c.To(M); n++)
            {
                float w = 1.5f + c.H(200 + n) * 1.6f, h = 0.9f + c.H(220 + n) * 0.8f;
                DrawHouse(near, x, 0f, w, h, House, RoofTile);
                for (int k = 0; k < 3; k++)
                    if (c.H(240 + n * 3 + k) < 0.35f)
                    {
                        float wx = x + 0.2f + c.H(260 + n * 3 + k) * (w - 0.5f), wy = 0.25f + c.H(280 + n * 3 + k) * (h - 0.5f);
                        wins.Add((Rect(wx, wy, wx + 0.16f, wy + 0.2f), Window.WithA(0.55f + 0.35f * c.H(300 + n))));
                    }
                if (c.H(320 + n) < 0.45f) near.Add((Rect(x + w * 0.7f, h + 0.3f, x + w * 0.7f + 0.14f, h + 0.75f), RoofTile));     // a chimney
                x += w + 0.08f + c.H(340 + n) * 0.3f;
            }
            c.Ink(M, "HousesFar", far);
            c.Ink(M, "Houses", near, 1);
            c.Multi(M, "Windows", wins, 2);
            c.Band(M, "Haze", c.From(M), c.To(M), -0.2f, 0.7f, SkyLow.WithA(0.45f), SkyLow.WithA(0f), 3);

            // ---- floor: cobbles ----
            const BackdropLayer FL = BackdropLayer.Floor;
            float x0 = c.SpanStart - 25f, x1 = c.SpanEnd + 25f;
            c.Band(FL, "Street", x0, x1, -9f, 0f, CobbleDark, Cobble);
            var cob = SceneryInk.Pavers(c, x0, x1, 0.52f, Cobble, CobbleLine);
            c.Multi(FL, "Cobbles", cob, 1);

            // ---- near: notice boards, lantern posts, shuttered stalls; the Survivor's spot left clear ----
            const BackdropLayer N = BackdropLayer.Near;
            var props = new List<(Vector2[], Color)>();
            var ink = new List<(Vector2[], Color)>();
            var glows = new List<Vector2>();
            n = 0;
            if (arena)
            {
                NoticeGallery(props, KuroeBoardX - 1.15f);
                float plaque = KuroeBoardX + 0.42f;
                props.Add((Rect(plaque - 0.76f, 2.12f, plaque + 0.76f, 2.36f), Wood));
                BackdropText.Write(c.Layer(N), "Gallery sign", "DISTRICT REGISTER", new(plaque, 2.24f),
                    0.12f, PaperShade, BackdropCanvas.OrderOf(N) + 2);
                NoticeBoard(props, ink, KuroeBoardX, 1.7f, 1.25f, 7, c);
                NoticeBoardInk.Build(c.Layer(N), KuroeBoardX, 1.7f, 1.25f, BackdropCanvas.OrderOf(N) + 3);      // the notice she strikes out (SAN-142)
            }
            for (float x = c.SpanStart - 8f; x < c.SpanEnd + 8f; n++)
            {
                if (!arena && Mathf.Abs(x - FireSpotX) < FireSpotHalf) { x = FireSpotX + FireSpotHalf; continue; }
                if (arena && Mathf.Abs(x - KuroeBoardX) < 1.3f) { x += 1.4f; continue; }
                float pick = c.H(400 + n);
                if (pick < 0.35f) { NoticeBoard(props, ink, x, 1.1f + c.H(420 + n) * 0.3f, 0.8f + c.H(440 + n) * 0.3f, n, c); x += 3.2f; }
                else if (pick < 0.65f) { LanternPost(props, x, 2.1f); glows.Add(new Vector2(x + 0.28f, 1.86f)); x += 2.6f; }
                else
                {
                    Stall(props, x, 1.9f + c.H(460 + n) * 0.6f);
                    ShopSign(c, props, x + 0.24f);
                    x += 3.6f;
                }
                x += c.H(480 + n) * 2.5f;
            }
            c.Ink(N, "Props", props);
            c.Multi(N, "StruckNames", ink, 1);
            int gi = 0;
            foreach (var g in glows)
            {
                c.Glow(N, "LanternGlow" + gi++, g, 0.55f, LanternLit.WithA(0.4f), 1f, 1f, 2);
                c.Poly(N, "Lantern" + gi, Ellipse(g, 0.08f, 0.11f, 12), LanternLit, 3);
            }

            // ---- foreground: low rubble at the bottom edge ----
            const BackdropLayer FG = BackdropLayer.Foreground;
            var front = new List<(Vector2[], Color)>();
            n = 0;
            for (float x = c.From(FG) - 4f; x < c.To(FG) + 8f; x += 11f + c.H(600 + n) * 4f, n++)
            {
                front.Add((Tufts(x, x + 2.4f + c.H(620 + n) * 1.4f, -0.62f, 0.28f, 11 + n, 0.12f), Front));
            }
            c.Multi(FG, "Rubble", front);

            // ---- particles: chimney smoke drifting over the view, the odd ember ----
            var p = c.Layer(BackdropLayer.Particles);
            WeatherFx.Smoke(p, 26, SmokeC.WithA(0.22f), BackdropCanvas.OrderOf(BackdropLayer.Particles) - 30, c.Seed);
            WeatherFx.Embers(p, 14, Ember.WithA(0.9f), BackdropCanvas.OrderOf(BackdropLayer.Particles), c.Seed + 5);
        }

        static void ShopSign(BackdropCanvas c, List<(Vector2[], Color)> props, float x)
        {
            var pivot = new Vector2(x, 2.04f);
            props.Add((Line(new(x + 0.34f, 1.57f), new(x + 0.34f, 2.04f), 0.075f), Wood));
            props.Add((Line(pivot, pivot + Vector2.right * 0.42f, 0.065f), WoodLit));
            var sign = new List<(Vector2[], Color)> {
                (Line(pivot, pivot + new Vector2(-0.13f, -0.20f), 0.023f), Wood),
                (Line(pivot, pivot + new Vector2(0.13f, -0.20f), 0.023f), Wood),
                (Rect(x - 0.2f, 1.43f, x + 0.2f, 1.85f), WoodLit),
                (Rect(x - 0.16f, 1.48f, x + 0.16f, 1.81f), PaperShade),
                (new Vector2[] { new(x - 0.12f, 1.69f), new(x + 0.12f, 1.69f),
                    new(x + 0.055f, 1.59f), new(x - 0.055f, 1.59f) }, Ink),
                (Rect(x - 0.07f, 1.56f, x + 0.07f, 1.59f), Ink)
            };
            SceneryMotion.Hinge(c.Ink(BackdropLayer.Near, "Tea shop sign", sign, 2).transform, pivot, 9f, 3.7f, x);
        }

        /// <summary>A district house: a block with a gabled tiled roof whose eaves overhang.</summary>
        static void DrawHouse(List<(Vector2[], Color)> into, float x, float y, float w, float h, Color wall, Color roof)
        {
            into.Add((Rect(x, y - 2f, x + w, y + h), wall));
            if (wall != roof)
            {
                // Timber-framed shop front with a recessed lattice window and an eave shadow.
                var post = Color.Lerp(roof, wall, 0.18f);
                into.Add((Rect(x + w * 0.72f, y, x + w, y + h), Color.Lerp(wall, roof, 0.56f)));
                into.Add((Rect(x + 0.10f, y + h * 0.31f, x + w * 0.65f, y + h * 0.78f), post));
                for (float slat = x + 0.18f; slat < x + w * 0.65f; slat += 0.16f)
                    into.Add((Rect(slat, y + h * 0.31f, slat + 0.032f, y + h * 0.78f), wall));
                into.Add((Rect(x + 0.08f, y + h * 0.50f, x + w * 0.68f, y + h * 0.53f), wall));
                into.Add((new Vector2[] { new(x, y + h), new(x + w, y + h), new(x + w * 0.87f, y + h - 0.15f),
                    new(x, y + h - 0.09f) }, post));
            }
            float over = 0.14f, peak = 0.32f + w * 0.12f;
            into.Add((new Vector2[] { new(x - over, y + h + 0.09f), new(x + w * 0.18f, y + h + 0.16f),
                new(x + w * 0.46f, y + h + peak), new(x + w * 0.54f, y + h + peak),
                new(x + w * 0.82f, y + h + 0.16f), new(x + w + over, y + h + 0.09f),
                new(x + w, y + h - 0.04f), new(x, y + h - 0.04f) }, roof));
            into.Add((Rect(x - over - 0.04f, y + h - 0.04f, x + w + over + 0.04f, y + h + 0.03f), roof));
            if (wall == roof) return;
            for (int tile = 0; tile <= 8; tile++)
            {
                float u = tile / 8f;
                var lip = new Vector2(x + Mathf.Lerp(-over, w + over, u), y + h + 0.03f);
                var shoulder = new Vector2(x + w * (0.34f + u * 0.32f), y + h + peak * 0.64f);
                into.Add((Line(shoulder, lip, 0.016f), Color.Lerp(roof, wall, 0.56f)));
            }
        }

        // A covered posting place. The eaves frame the notice Kuroe crosses out.
        static void NoticeGallery(List<(Vector2[], Color)> into, float x)
        {
            const float w = 3.65f;
            var clay = Color.Lerp(House, PaperShade, 0.32f);
            into.Add((Rect(x, 0f, x + w, 2.53f), clay));
            into.Add((Rect(x, 0f, x + w, 0.6f), Shutter));
            for (int i = 0; i < 14; i++)
            {
                float slat = x + 0.08f + i * 0.26f;
                into.Add((Rect(slat, 0.07f, slat + 0.022f, 0.57f), Wood));
            }
            into.Add((Rect(x, 0.57f, x + w, 0.64f), WoodLit));
            for (float beam = x; beam <= x + w; beam += w / 3f)
                into.Add((Rect(beam - 0.055f, 0f, beam + 0.055f, 2.55f), Wood));
            into.Add((Rect(x - 0.08f, 2.34f, x + w + 0.08f, 2.58f), WoodLit));
            var roof = new Vector2[] { new(x - 0.42f, 2.68f), new(x + 0.25f, 2.74f), new(x + 0.72f, 3.05f),
                new(x + w - 0.72f, 3.05f), new(x + w - 0.25f, 2.74f), new(x + w + 0.42f, 2.68f),
                new(x + w + 0.16f, 2.51f), new(x - 0.16f, 2.51f) };
            into.Add((roof, RoofTile));
            into.Add((Rect(x + 0.65f, 3.02f, x + w - 0.65f, 3.09f), WoodLit));
            into.Add((Rect(x - 0.16f, 2.55f, x + w + 0.16f, 2.58f), Shutter));
            for (int i = 0; i < 12; i++)
            {
                float u = i / 11f;
                into.Add((Line(new(x + 0.72f + u * (w - 1.44f), 3.02f),
                    new(x - 0.08f + u * (w + 0.16f), 2.57f), 0.026f), Shutter));
            }
            // Two short, faded curtains hang at the end away from the board.
            for (int i = 0; i < 2; i++)
            {
                float left = x + w - 0.72f + i * 0.31f;
                into.Add((new Vector2[] { new(left, 2.39f), new(left + 0.3f, 2.39f),
                    new(left + 0.27f, 1.89f + i * 0.07f), new(left + 0.05f, 1.94f) }, Color.Lerp(Awning, Ink, 0.4f)));
            }
        }

        /// <summary>The Order's fortress: tiered keep over a walled base, towers at the corners. Small and far.</summary>
        static void DrawFortress(List<(Vector2[], Color)> into, float x, float y, Color c)
        {
            into.Add((Rect(x - 1.4f, y - 1f, x + 1.4f, y + 0.45f), c));
            for (int i = -1; i <= 1; i += 2) into.Add((Rect(x + i * 1.3f - 0.18f, y, x + i * 1.3f + 0.18f, y + 0.8f), c));
            float w = 0.9f, ty = y + 0.45f;
            for (int t = 0; t < 4; t++, w *= 0.72f)
            {
                into.Add((Rect(x - w * 0.6f, ty, x + w * 0.6f, ty + 0.28f), c));
                into.Add((new[] { new Vector2(x - w, ty + 0.28f), new Vector2(x + w, ty + 0.28f), new Vector2(x + w * 0.55f, ty + 0.42f), new Vector2(x - w * 0.55f, ty + 0.42f) }, c));
                ty += 0.4f;
            }
            into.Add((Rect(x - 0.02f, ty, x + 0.02f, ty + 0.3f), c));
        }

        /// <summary>A notice board on two posts, papered with names, most of them struck out in red ink.</summary>
        static void NoticeBoard(List<(Vector2[], Color)> into, List<(Vector2[], Color)> ink, float x, float h, float w, int seed, BackdropCanvas c)
        {
            into.Add((Rect(x - 0.06f, 0f, x + 0.04f, h + 0.25f), Wood));
            into.Add((Rect(x + w - 0.04f, 0f, x + w + 0.06f, h + 0.25f), Wood));
            into.Add((Rect(x - 0.12f, h * 0.45f, x + w + 0.12f, h + 0.08f), WoodLit));
            into.Add((new[] { new Vector2(x - 0.22f, h + 0.08f), new Vector2(x + w + 0.22f, h + 0.08f), new Vector2(x + w + 0.12f, h + 0.24f), new Vector2(x - 0.12f, h + 0.24f) }, Wood));
            int cols = Mathf.Max(2, (int)(w / 0.2f));
            for (int i = 0; i < cols; i++)
                for (int r = 0; r < 3; r++)
                {
                    float px = x + 0.04f + i * (w - 0.08f) / cols, py = h * 0.5f + r * (h * 0.5f - 0.04f) / 3f;
                    float pw = (w - 0.08f) / cols - 0.03f, ph = (h * 0.5f - 0.04f) / 3f - 0.03f;
                    into.Add((Rect(px, py, px + pw, py + ph), (i + r) % 3 == 0 ? PaperShade : Paper));
                    if (c.H(seed * 13 + i * 5 + r) < 0.7f)
                        ink.Add((Line(new Vector2(px + 0.01f, py + ph * 0.3f), new Vector2(px + pw - 0.01f, py + ph * 0.7f), 0.018f), Ink));
                }
        }

        static void LanternPost(List<(Vector2[], Color)> into, float x, float h)
        {
            into.Add((Rect(x - 0.05f, 0f, x + 0.05f, h), Wood));
            into.Add((Rect(x - 0.05f, h - 0.08f, x + 0.36f, h - 0.02f), Wood));
            into.Add((Rect(x + 0.27f, h - 0.16f, x + 0.29f, h - 0.04f), Wood));
        }

        /// <summary>A shuttered stall: a counter, wooden shutters pulled down, a cloth awning sagging over it.</summary>
        static void Stall(List<(Vector2[], Color)> into, float x, float w)
        {
            into.Add((Rect(x, 0f, x + w, 1.35f), Shutter));
            for (float sx = x + 0.12f; sx < x + w - 0.05f; sx += 0.18f) into.Add((Rect(sx, 0.4f, sx + 0.02f, 1.3f), CobbleLine));
            into.Add((Rect(x - 0.05f, 0f, x + w + 0.05f, 0.42f), Wood));
            into.Add((Rect(x - 0.05f, 0.4f, x + w + 0.05f, 0.46f), WoodLit));
            into.Add((new[] { new Vector2(x - 0.25f, 1.35f), new Vector2(x + w + 0.25f, 1.35f), new Vector2(x + w + 0.1f, 1.62f), new Vector2(x + w * 0.5f, 1.56f), new Vector2(x - 0.1f, 1.62f) }, Awning));
            into.Add((Rect(x - 0.03f, 0f, x + 0.05f, 1.62f), Wood));
            into.Add((Rect(x + w - 0.05f, 0f, x + w + 0.03f, 1.62f), Wood));
        }
    }
}
