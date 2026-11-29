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

        static readonly Color SkyTop = KMath.Hex("#07090D"), SkyHigh = KMath.Hex("#26273F"), SkyMid = KMath.Hex("#414159"),
            SkyLow = KMath.Hex("#69637A"), Horizon = KMath.Hex("#866677"),
            CloudC = KMath.Hex("#10131A"), FlashRed = KMath.Hex("#E0483C"), FlashHot = KMath.Hex("#FF9A86"),
            Archive = KMath.Hex("#383848"), ArchiveEdge = KMath.Hex("#68647A"), ArchiveWindow = KMath.Hex("#C9A45C"),
            Ruin = KMath.Hex("#555466"), RuinLit = KMath.Hex("#838092"),
            Char = KMath.Hex("#463949"), CharLit = KMath.Hex("#716171"), Cabinet = KMath.Hex("#655763"), CabinetEdge = KMath.Hex("#99878E"),
            PaperC = KMath.Hex("#B3AA97"), PaperBurnt = KMath.Hex("#3B2A20"),
            Stone = KMath.Hex("#1A1D22"), StoneTop = KMath.Hex("#585969"), StoneEdge = KMath.Hex("#777889"), Seam = KMath.Hex("#121418"),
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
                clouds.Add((CloudBank(new Vector2(cx, cy), w, 0.6f + 0.38f * c.H(40 + i), i + 40), CloudC.WithA(0.9f)));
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
            c.Ink(F, "Archive", arch, 1);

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
            float facadeX = (c.SpanStart + c.SpanEnd) * 0.5f * (1f - BackdropCanvas.FactorOf(M)) - 2.9f;
            RegistryWindows(ruins, facadeX);
            // A torn page caught on the split rafter snaps towards the open window.
            WindStreamer.Hang(c, M, new(facadeX + 2.47f, 2.44f), 0.68f, 0.19f, PaperC, 2);
            c.Ink(M, "Registry", ruins);
            c.Band(M, "RainHaze", c.From(M), c.To(M), -0.2f, 1.1f, SkyLow.WithA(0.55f), SkyLow.WithA(0f), 1);

            // ---- floor: wet stone, seams, puddles that catch the red flashes ----
            const BackdropLayer FL = BackdropLayer.Floor;
            float x0 = c.SpanStart - 25f, x1 = c.SpanEnd + 25f;
            c.Band(FL, "Stone", x0, x1, -9f, 0f, Stone, StoneTop);
            var seams = SceneryInk.Pavers(c, x0, x1, 0.83f, StoneTop, Seam);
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
            c.Ink(N, "Debris", props);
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

        // Three empty arched windows of the registry. The roof and the last arch have fallen in.
        static void RegistryWindows(List<(Vector2[], Color)> ruins, float x)
        {
            var brick = Color.Lerp(RuinLit, CabinetEdge, 0.28f);
            var wetEdge = Color.Lerp(brick, StoneEdge, 0.48f);
            const float bay = 1.24f, spring = 2.05f, radius = 0.51f;
            for (int i = 0; i < 4; i++)
            {
                float pier = x + i * bay;
                float top = i == 3 ? 1.12f : spring + 0.12f;
                ruins.Add((Rect(pier - 0.14f, 0f, pier + 0.14f, top), brick));
                ruins.Add((Rect(pier - 0.15f, top - 0.09f, pier + 0.16f, top), wetEdge));
                ruins.Add((Rect(pier + 0.07f, 0f, pier + 0.14f, top - 0.09f), RuinLit));
                if (i == 3) break;
                var center = new Vector2(pier + bay * 0.5f, spring);
                int firstStone = i == 2 ? 5 : 0;
                for (int k = firstStone; k < 9; k++)
                {
                    float a = Mathf.PI * k / 9f, b = Mathf.PI * (k + 0.96f) / 9f;
                    var u = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    var v = new Vector2(Mathf.Cos(b), Mathf.Sin(b));
                    ruins.Add((new[] { center + u * radius, center + u * 0.71f, center + v * 0.71f, center + v * radius },
                        k == 4 ? wetEdge : brick));
                }
                ruins.Add((Rect(pier, 0f, pier + bay, 0.67f), RuinLit));
                ruins.Add((Rect(pier, 0.65f, pier + bay, 0.72f), brick));
                if (i == 2) continue;
                ruins.Add((Rect(center.x - 0.024f, 0.72f, center.x + 0.024f, spring + radius), RuinLit));
                ruins.Add((Rect(pier + 0.1f, 1.77f, pier + bay - 0.1f, 1.81f), RuinLit));
            }
            ruins.Add((Line(new(x, spring), new(x, 2.78f), 0.14f), brick));
            ruins.Add((Line(new(x + bay, 2.15f), new(x + bay, 3.08f), 0.085f), RuinLit));
            ruins.Add((Line(new(x - 0.24f, 2.63f), new(x + 0.88f, 3.27f), 0.11f), brick));
            ruins.Add((Line(new(x + 0.88f, 3.27f), new(x + 2.72f, 2.31f), 0.1f), RuinLit));
            // Courses remain at the base; isolated teeth step down into the breach.
            for (int row = 0; row < 6; row++)
            {
                int blocks = row < 3 ? 9 : 6 - row;
                for (int k = 0; k < blocks; k++)
                {
                    float left = x - 0.50f + k * 0.41f - (row % 2) * 0.19f, y = row * 0.19f;
                    ruins.Add((new Vector2[] { new(left, y + 0.012f), new(left + 0.38f, y),
                        new(left + 0.39f, y + 0.15f), new(left + 0.33f, y + 0.18f), new(left, y + 0.17f) },
                        Color.Lerp(brick, wetEdge, (k * 3 + row) % 5 * 0.11f)));
                }
            }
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
