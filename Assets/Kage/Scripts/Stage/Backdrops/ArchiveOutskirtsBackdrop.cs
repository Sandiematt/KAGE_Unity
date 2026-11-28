using System.Collections.Generic;
using UnityEngine;
using static Kage.Silhouettes;

namespace Kage
{
    /// <summary>
    /// The archive outskirts at the edge of town (SAN-146): road 3 (The Burned Registry) and Hisame's arena. Night and steady rain; red
    /// lightning low on the horizon now and then, the storm ahead (Raikon's colour), caught faintly by the puddles; the burned registry's
    /// ruined frames and chimneys; the Ruined Military Archive's dark bulk ahead on the right; scorched filing cabinets toppled on wet stone,
    /// charred beams, scattered paper; scorched paper blowing through the rain. Palette: night slate, char, and a red the storm brings.
    /// </summary>
    public sealed class ArchiveOutskirtsBackdrop : ILocationPainter
    {
        public static readonly ArchiveOutskirtsBackdrop Instance = new();

        public string Name => "ArchiveOutskirts";

        static readonly Color SkyTop = KMath.Hex("#07090D"), SkyHigh = KMath.Hex("#0D1016"), SkyMid = KMath.Hex("#151922"),
            SkyLow = KMath.Hex("#1F222A"), Horizon = KMath.Hex("#2A2229"),
            CloudC = KMath.Hex("#10131A"), FlashRed = KMath.Hex("#E0483C"), FlashHot = KMath.Hex("#FF9A86"),
            Archive = KMath.Hex("#0C0E12"), ArchiveEdge = KMath.Hex("#2A2D35"), ArchiveWindow = KMath.Hex("#C9A45C"),
            Ruin = KMath.Hex("#14171D"), RuinLit = KMath.Hex("#262A32"),
            Char = KMath.Hex("#1E1A18"), CharLit = KMath.Hex("#3A322D"), Cabinet = KMath.Hex("#2C2A2B"), CabinetEdge = KMath.Hex("#4A4647"),
            PaperC = KMath.Hex("#B3AA97"), PaperBurnt = KMath.Hex("#3B2A20"),
            Stone = KMath.Hex("#1A1D22"), StoneTop = KMath.Hex("#30343C"), StoneEdge = KMath.Hex("#4C525C"), Seam = KMath.Hex("#121418"),
            Puddle = KMath.Hex("#3B424D"), PuddleRed = KMath.Hex("#C24A40"),
            Front = KMath.Hex("#090A0D"), RainC = KMath.Hex("#9AA5B4");

        public void Paint(BackdropCanvas c)
        {
            // ---- sky: night, a faint wine tint at the horizon from the storm ahead ----
            c.Sky(new[] { -6f, -0.3f, 0.6f, 1.6f, 3f, 5f, 14f }, new[] { Horizon, Horizon, SkyLow, SkyMid, SkyHigh, SkyTop, SkyTop });

            // ---- far weather: heavy cloud, and the red flashes low on the horizon ----
            const BackdropLayer FW = BackdropLayer.FarWeather;
            var clouds = new List<(Vector2[], Color)>();
            for (int i = 0; i < 14; i++)
            {
                float cx = Mathf.Lerp(-18f, 18f, c.H(10 + i)), cy = 1.2f + c.H(20 + i) * 3.6f, w = 3f + c.H(30 + i) * 3.5f;
                clouds.Add((Ellipse(new Vector2(cx, cy), w, 0.32f + 0.25f * c.H(40 + i), 26), CloudC.WithA(0.9f)));
            }
            c.Multi(FW, "StormCloud", clouds);
            var flashes = FlashFx.Make(c.Layer(FW), c.Seed, 2.5f, 6f);
            for (int i = 0; i < 3; i++)
            {
                float fx = -7f + i * 7f + c.H(50 + i) * 2f;
                flashes.Add(c.Glow(FW, "Flash" + i, new Vector2(fx, 0.6f), 2.0f, FlashRed.WithA(0.5f), 1.7f, 0.55f, 1), 1f);      // low on the horizon, never a wash over the fight
                // the bolt itself, a thin jag down behind the horizon
                var bolt = new List<Vector2>();
                float bx = fx + 0.3f, by = 3.2f;
                for (int k = 0; k < 6; k++) { bolt.Add(new Vector2(bx, by)); bx += (c.H(60 + i * 6 + k) - 0.5f) * 0.5f; by -= 0.48f; }
                var pts = new List<Vector2>();
                foreach (var p in bolt) pts.Add(p + new Vector2(-0.02f, 0f));
                for (int k = bolt.Count - 1; k >= 0; k--) pts.Add(bolt[k] + new Vector2(0.02f, 0f));
                flashes.Add(c.Poly(FW, "Bolt" + i, pts, FlashHot, 2), 1f);
            }

            // ---- far: the archive's dark bulk ahead, a few gold emergency lights still burning in it ----
            const BackdropLayer F = BackdropLayer.Far;
            c.Poly(F, "Hills", Range(c.From(F), c.To(F), 0.1f, 0.3f, 0.9f, 31, -3f, 1.2f), Ruin);
            float ax = c.SpanEnd * (1f - BackdropCanvas.FactorOf(F)) + 3.5f;      // ahead: toward the road's end
            var arch = new List<(Vector2[], Color)>
            {
                (Rect(ax - 2.4f, -1f, ax + 2.6f, 1.6f), Archive),
                (new[] { new Vector2(ax - 2.6f, 1.6f), new Vector2(ax + 2.8f, 1.6f), new Vector2(ax + 2.2f, 1.95f), new Vector2(ax + 0.9f, 1.8f), new Vector2(ax + 0.4f, 2.15f), new Vector2(ax - 0.6f, 1.75f), new Vector2(ax - 2.0f, 1.95f) }, Archive),
                (Rect(ax - 2.4f, 1.55f, ax + 2.6f, 1.6f), ArchiveEdge),
                (Rect(ax + 1.2f, 1.6f, ax + 1.6f, 2.5f), Archive),
            };
            for (int i = 0; i < 5; i++) arch.Add((Rect(ax - 2f + i * 0.9f, 0.7f, ax - 1.9f + i * 0.9f, 0.85f), (i % 2 == 0 ? ArchiveWindow.WithA(0.7f) : Archive)));
            c.Multi(F, "Archive", arch, 1);

            // ---- mid: the burned registry, frames of walls and chimneys standing in the rain ----
            const BackdropLayer M = BackdropLayer.Mid;
            var ruins = new List<(Vector2[], Color)>();
            int n = 0;
            for (float x = c.From(M); x < c.To(M); x += 3.2f + c.H(100 + n) * 2.8f, n++)
            {
                float w = 1.6f + c.H(120 + n) * 1.4f, h = 1.0f + c.H(140 + n) * 0.9f;
                // a wall frame: two jagged piers and a broken lintel
                ruins.Add((new[] { new Vector2(x, -2f), new Vector2(x + 0.3f, -2f), new Vector2(x + 0.3f, h), new Vector2(x + 0.15f, h + 0.2f), new Vector2(x, h - 0.1f) }, Ruin));
                ruins.Add((new[] { new Vector2(x + w - 0.3f, -2f), new Vector2(x + w, -2f), new Vector2(x + w, h * 0.7f), new Vector2(x + w - 0.2f, h * 0.85f), new Vector2(x + w - 0.3f, h * 0.6f) }, Ruin));
                ruins.Add((new[] { new Vector2(x, h - 0.25f), new Vector2(x + w * 0.6f, h - 0.3f), new Vector2(x + w * 0.55f, h - 0.12f), new Vector2(x, h - 0.05f) }, Ruin));
                ruins.Add((Rect(x - 0.02f, -2f, x + 0.02f, h - 0.1f), RuinLit));
                if (c.H(160 + n) < 0.55f) ruins.Add((Rect(x + w * 0.45f, -2f, x + w * 0.45f + 0.22f, h + 0.7f + c.H(180 + n) * 0.5f), Ruin));     // a chimney left standing
            }
            c.Multi(M, "Registry", ruins);
            c.Band(M, "RainHaze", c.From(M), c.To(M), -0.2f, 1.1f, SkyLow.WithA(0.55f), SkyLow.WithA(0f), 1);

            // ---- floor: wet stone, seams, puddles that catch the red flashes ----
            const BackdropLayer FL = BackdropLayer.Floor;
            float x0 = c.SpanStart - 25f, x1 = c.SpanEnd + 25f;
            c.Band(FL, "Stone", x0, x1, -9f, 0f, Stone, StoneTop);
            var seams = new List<(Vector2[], Color)> { (Rect(x0, -0.02f, x1, 0.02f), StoneEdge) };
            for (float x = x0; x < x1; x += 0.9f) seams.Add((Line(new Vector2(x, -0.02f), new Vector2(x * 1.02f - 0.2f, -1.2f), 0.018f), Seam));
            for (int r = 0; r < 4; r++) seams.Add((Rect(x0, -0.24f - r * 0.3f, x1, -0.22f - r * 0.3f), Seam));
            c.Multi(FL, "Seams", seams, 1);
            var puddles = new List<(Vector2[], Color)>();
            var glints = new List<(Vector2[], Color)>();
            n = 0;
            for (float x = x0; x < x1; x += 1.6f + c.H(300 + n) * 2.4f, n++)
            {
                var e = Ellipse(new Vector2(x, -0.18f - c.H(320 + n) * 0.7f), 0.4f + c.H(340 + n) * 0.6f, 0.04f + c.H(360 + n) * 0.03f, 18);
                puddles.Add((e, Puddle.WithA(0.7f)));
                glints.Add((e, PuddleRed));
            }
            c.Multi(FL, "Puddles", puddles, 2);
            flashes.Add(c.Multi(FL, "PuddleFlash", glints, 3), 0.35f);

            // ---- near: toppled scorched cabinets, charred beams, scattered paper ----
            const BackdropLayer N = BackdropLayer.Near;
            var props = new List<(Vector2[], Color)>();
            var paper = new List<(Vector2[], Color)>();
            n = 0;
            for (float x = c.SpanStart - 9f; x < c.SpanEnd + 9f; n++)
            {
                float pick = c.H(400 + n);
                if (pick < 0.45f) DrawCabinet(props, x, 0.55f + c.H(420 + n) * 0.4f, (c.H(440 + n) - 0.5f) * 60f);
                else if (pick < 0.8f) Beams(props, x, c.H(460 + n));
                else props.Add((Rect(x, 0f, x + 0.18f, 1.2f + c.H(480 + n) * 0.6f), Char));        // a burnt post
                for (int k = 0; k < 4; k++)
                {
                    float px = x - 0.5f + c.H(500 + n * 4 + k) * 2f;
                    paper.Add((Rect(px, 0.005f, px + 0.11f, 0.03f), k % 3 == 0 ? PaperBurnt : PaperC.WithA(0.85f)));
                }
                x += 2.2f + c.H(520 + n) * 3.2f;
            }
            c.Multi(N, "Debris", props);
            c.Multi(N, "Paper", paper, 1);

            // ---- foreground: low char and a broken drawer in front ----
            const BackdropLayer FG = BackdropLayer.Foreground;
            var front = new List<(Vector2[], Color)>();
            n = 0;
            for (float x = c.From(FG) - 4f; x < c.To(FG) + 8f; x += 10.5f + c.H(700 + n) * 4.5f, n++)
                front.Add((Tufts(x, x + 2.2f + c.H(720 + n) * 1.6f, -0.62f, 0.26f, 37 + n, 0.12f), Front));
            c.Multi(FG, "Char", front);

            // ---- particles: steady rain, scorched paper on the wind ----
            var pl = c.Layer(BackdropLayer.Particles);
            WeatherFx.Rain(pl, 190, RainC.WithA(0.32f), 12f, 8f, 0.32f, 0.014f, BackdropCanvas.OrderOf(BackdropLayer.Particles), c.Seed);
            WeatherFx.Paper(pl, 12, PaperC, PaperBurnt, BackdropCanvas.OrderOf(BackdropLayer.Particles) + 1, c.Seed + 7);
        }

        /// <summary>A scorched filing cabinet, tipped over at <paramref name="tilt"/> degrees, its drawers lined and one hanging open.</summary>
        static void DrawCabinet(List<(Vector2[], Color)> into, float x, float h, float tilt)
        {
            float w = 0.42f;
            Vector2 o = new(x, 0f);
            Vector2 R(float px, float py) => o + (Vector2)(Quaternion.Euler(0f, 0f, tilt) * new Vector3(px, py, 0f));
            Vector2 lift = new(0f, Mathf.Abs(Mathf.Sin(tilt * Mathf.Deg2Rad)) * w * 0.5f);
            into.Add((new[] { R(-w / 2, 0f) + lift, R(w / 2, 0f) + lift, R(w / 2, h) + lift, R(-w / 2, h) + lift }, Cabinet));
            for (int i = 1; i < 4; i++) into.Add((new[] { R(-w / 2 + 0.03f, h * i / 4f - 0.01f) + lift, R(w / 2 - 0.03f, h * i / 4f - 0.01f) + lift, R(w / 2 - 0.03f, h * i / 4f + 0.01f) + lift, R(-w / 2 + 0.03f, h * i / 4f + 0.01f) + lift }, CabinetEdge));
            into.Add((new[] { R(w / 2, h * 0.5f) + lift, R(w / 2 + 0.22f, h * 0.48f) + lift, R(w / 2 + 0.22f, h * 0.7f) + lift, R(w / 2, h * 0.72f) + lift }, Char));
        }

        /// <summary>Two or three charred beams fallen across each other.</summary>
        static void Beams(List<(Vector2[], Color)> into, float x, float r)
        {
            into.Add((Line(new Vector2(x, 0.03f), new Vector2(x + 1.6f, 0.55f + r * 0.4f), 0.11f), Char));
            into.Add((Line(new Vector2(x + 0.3f, 0.6f), new Vector2(x + 1.8f, 0.04f), 0.09f), CharLit));
            if (r > 0.5f) into.Add((Line(new Vector2(x - 0.4f, 0.04f), new Vector2(x + 1.1f, 0.04f), 0.08f), Char));
        }
    }
}
