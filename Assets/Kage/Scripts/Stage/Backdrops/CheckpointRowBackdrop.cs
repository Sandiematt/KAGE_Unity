using System.Collections.Generic;
using UnityEngine;
using static Kage.Silhouettes;

namespace Kage
{
    /// <summary>
    /// Checkpoint Row (SAN-145; screenplay Act I Scene 1: "rusted checkpoints and shattered war banners"): road 2 and Garan's arena. An evening
    /// sky a shade deeper than the districts', the first light drizzle; the Order's long wall line with watchtowers, a lit window in a few,
    /// roofs behind it; on the road, rusted checkpoint gates with barrier poles, shattered crimson war banners with the Order's crest hanging
    /// torn from their poles, the Order's name painted down them ("ORDER OF SILENCE", SAN-145 rework) and across a long banner hung from
    /// each checkpoint's crossbar, stacked sandbags and hanging lanterns giving warm pools of light; packed earth and broken paving with puddles
    /// catching the lanterns. Drizzle falls and lantern motes float. Palette: deep slate, rust, the banners' crimson and warm lantern light.
    /// </summary>
    public sealed class CheckpointRowBackdrop : ILocationPainter
    {
        public static readonly CheckpointRowBackdrop Instance = new();

        public string Name => "CheckpointRow";

        static readonly Color SkyTop = KMath.Hex("#0F1218"), SkyHigh = KMath.Hex("#2A3349"), SkyMid = KMath.Hex("#46506A"),
            SkyLow = KMath.Hex("#66748A"), Horizon = KMath.Hex("#98909B"),
            CloudC = KMath.Hex("#1A1E25"),
            WallFar = KMath.Hex("#454C60"), WallMid = KMath.Hex("#414859"), Tower = KMath.Hex("#363946"), TowerLight = KMath.Hex("#D69A52"),
            Rust = KMath.Hex("#8E5C4D"), RustDark = KMath.Hex("#62444A"), RustLit = KMath.Hex("#B88865"),
            PoleRed = KMath.Hex("#7A2A26"), PoleBone = KMath.Hex("#9C9585"),
            Banner = KMath.Hex("#963D44"), BannerDark = KMath.Hex("#56151A"), Crest = KMath.Hex("#1A1C21"), CrestRing = KMath.Hex("#B9B3A6"),
            Sandbag = KMath.Hex("#706658"), SandbagLit = KMath.Hex("#9A896E"), Wood = KMath.Hex("#2A2624"),
            LanternC = KMath.Hex("#E7A452"),
            Earth = KMath.Hex("#1E1F22"), EarthTop = KMath.Hex("#5E5964"), Paving = KMath.Hex("#777486"), Crack = KMath.Hex("#151618"), Puddle = KMath.Hex("#7C8592"),
            Front = KMath.Hex("#0C0E11"), Drizzle = KMath.Hex("#A6B0BD"), Mote = KMath.Hex("#F0B868"),
            Lettering = KMath.Hex("#D8CDB4");

        /// <summary>The Order's name as it is painted on its banners.</summary>
        public const string OrderName = "ORDER OF SILENCE";

        /// <summary>A line break: the tall banners stack the name a word to a line.</summary>
        const string StackedBreak = "\n";

        static void GuardTower(List<(Vector2[], Color)> tower, float x)
        {
            var iron = Color.Lerp(WallMid, RustLit, 0.28f);
            var siding = Color.Lerp(WallMid, Paving, 0.45f);
            for (int side = -1; side <= 1; side += 2)
            {
                tower.Add((Line(new(x + side * 0.94f, 0f), new(x + side * 0.68f, 2.16f), 0.14f), iron));
                tower.Add((Line(new(x + side * 0.83f, 0.34f), new(x - side * 0.71f, 1.91f), 0.07f), iron));
            }
            tower.Add((Rect(x - 1.06f, 1.94f, x + 1.06f, 2.09f), iron));
            tower.Add((Rect(x - 0.82f, 2.09f, x + 0.82f, 3.03f), siding));
            for (int slat = 0; slat < 3; slat++)
            {
                float y = 2.14f + slat * 0.11f;
                tower.Add((Rect(x - 0.82f, y, x + 0.82f, y + 0.022f), iron));
            }
            tower.Add((Rect(x - 0.68f, 2.48f, x + 0.67f, 2.86f), Tower));
            for (int pane = 0; pane < 3; pane++)
            {
                float left = x - 0.62f + pane * 0.41f;
                tower.Add((Rect(left, 2.53f, left + 0.34f, 2.81f),
                    Color.Lerp(siding, TowerLight, 0.32f - pane * 0.08f)));
            }
            tower.Add((new Vector2[] { new(x - 1.12f, 2.97f), new(x - 0.56f, 3.37f), new(x + 0.6f, 3.37f),
                new(x + 1.1f, 2.97f), new(x + 0.93f, 2.91f), new(x - 0.99f, 2.91f) }, WallFar));
            tower.Add((Line(new(x - 0.56f, 3.37f), new(x + 0.6f, 3.37f), 0.04f), iron));
            tower.Add((Rect(x - 1.12f, 2.95f, x + 1.11f, 2.99f), iron));
            // The stair drops outside the cross-braced legs.
            var landing = new Vector2(x - 0.98f, 1.98f);
            var foot = new Vector2(x - 2.52f, 0.04f);
            tower.Add((Line(landing, foot, 0.09f), iron));
            var rail = Vector2.up * 0.44f;
            tower.Add((Line(landing + rail, foot + rail, 0.035f), siding));
            for (int i = 0; i < 9; i++)
            {
                var tread = Vector2.Lerp(landing, foot, i / 9f);
                tower.Add((Rect(tread.x - 0.16f, tread.y, tread.x + 0.03f, tread.y + 0.04f), siding));
                if (i % 3 == 0) tower.Add((Line(tread, tread + rail, 0.035f), siding));
            }
        }

        public void Paint(BackdropCanvas c)
        {
            // ---- sky: evening, deep slate, a low grey glow under the cloud ----
            c.Sky(new[] { -6f, -0.3f, 0.7f, 1.8f, 3.2f, 5f, 14f }, new[] { Horizon, Horizon, SkyLow, SkyMid, SkyHigh, SkyTop, SkyTop });

            // ---- far weather: low cloud and the grey veil of the drizzle ----
            const BackdropLayer FW = BackdropLayer.FarWeather;
            var clouds = new List<(Vector2[], Color)>();
            for (int i = 0; i < 14; i++)
            {
                float cx = Mathf.Lerp(-18f, 18f, c.H(10 + i)), cy = 1.4f + c.H(20 + i) * 3.4f, w = 2.8f + c.H(30 + i) * 3.4f;
                clouds.Add((CloudBank(new Vector2(cx, cy), w, 0.55f + 0.32f * c.H(40 + i), i + 30), CloudC.WithA(0.8f)));
            }
            c.Multi(FW, "LowCloud", clouds);
            c.Band(FW, "Veil", -30f, 30f, -1f, 3f, SkyLow.WithA(0.35f), SkyLow.WithA(0f), 1);

            // ---- far: the Order's long wall with watchtowers, roofs behind it ----
            const BackdropLayer F = BackdropLayer.Far;
            var wall = new List<(Vector2[], Color)>();
            var lights = new List<(Vector2[], Color)>();
            float x0 = c.From(F), x1 = c.To(F);
            wall.Add((Range(x0, x1, 0.35f, 0.25f, 0.8f, 19, -3f, 1.2f), WallFar));                     // roofs behind the wall
            wall.Add((Rect(x0, -3f, x1, 0.55f), WallMid));
            for (float x = x0; x < x1; x += 0.22f) wall.Add((Rect(x, 0.55f, x + 0.12f, 0.66f), WallMid));    // crenels
            int n = 0;
            for (float x = x0 + 1f; x < x1; x += 3.4f + c.H(100 + n) * 2.6f, n++)
            {
                float h = 1.4f + c.H(120 + n) * 0.6f;
                wall.Add((Rect(x - 0.24f, 0.4f, x + 0.24f, h), Tower));
                wall.Add((new[] { new Vector2(x - 0.38f, h), new Vector2(x + 0.38f, h), new Vector2(x + 0.06f, h + 0.3f), new Vector2(x - 0.06f, h + 0.3f) }, Tower));
                if (c.H(140 + n) < 0.6f) lights.Add((Rect(x - 0.05f, h - 0.32f, x + 0.05f, h - 0.2f), TowerLight.WithA(0.85f)));
            }
            c.Ink(F, "Wall", wall);
            c.Multi(F, "TowerLights", lights, 1);

            // ---- mid: a nearer stretch of wall and gatehouses, dark, with rain haze over the foot ----
            const BackdropLayer M = BackdropLayer.Mid;
            var mid = new List<(Vector2[], Color)>();
            n = 0;
            for (float x = c.From(M); x < c.To(M); x += 4.5f + c.H(200 + n) * 3f, n++)
            {
                float w = 2.2f + c.H(220 + n) * 1.6f, h = 0.9f + c.H(240 + n) * 0.5f;
                mid.Add((Rect(x, -2f, x + w, h), Tower));
                mid.Add((new[] { new Vector2(x - 0.2f, h), new Vector2(x + w + 0.2f, h), new Vector2(x + w * 0.5f + 0.15f, h + 0.45f), new Vector2(x + w * 0.5f - 0.15f, h + 0.45f) }, Tower));
                mid.Add((Rect(x + w * 0.5f - 0.3f, -2f, x + w * 0.5f + 0.3f, h * 0.55f), Color.Lerp(Tower, Color.black, 0.4f)));     // the gate arch
            }
            float watchX = c.SpanEnd * (1f - BackdropCanvas.FactorOf(M)) - 1.35f;
            GuardTower(mid, watchX);
            mid.Add((Line(new(watchX - 0.42f, 3.27f), new(watchX - 0.42f, 3.99f), 0.042f), RustDark));
            WindStreamer.Hang(c, M, new(watchX - 0.42f, 3.94f), 1.06f, 0.24f, Banner, 2);
            c.Ink(M, "Gatehouses", mid);
            c.Band(M, "RainHaze", c.From(M), c.To(M), -0.2f, 0.9f, SkyLow.WithA(0.5f), SkyLow.WithA(0f), 1);

            // ---- floor: packed earth, broken paving, puddles catching the lanterns ----
            const BackdropLayer FL = BackdropLayer.Floor;
            float fx0 = c.SpanStart - 25f, fx1 = c.SpanEnd + 25f;
            c.Band(FL, "Earth", fx0, fx1, -9f, 0f, Earth, EarthTop);
            var floor = new List<(Vector2[], Color)> { (Rect(fx0, -0.02f, fx1, 0.02f), Paving) };
            n = 0;
            for (float x = fx0; x < fx1; x += 0.7f + c.H(300 + n) * 1.6f, n++)
            {
                if (c.H(320 + n) < 0.5f)
                {
                    float y = -0.14f - c.H(340 + n) * 0.5f, w = 0.5f + c.H(360 + n) * 0.6f;
                    floor.Add((new Vector2[] { new(x, y), new(x + 0.12f, y + 0.045f), new(x + w, y + 0.045f),
                        new(x + w - 0.07f, y - 0.025f), new(x + w * 0.3f, y - 0.04f) }, Paving.WithA(0.65f)));
                }
                if (c.H(380 + n) < 0.3f) floor.Add((Line(new Vector2(x, -0.05f), new Vector2(x + 0.4f, -0.5f), 0.02f), Crack));
                if (c.H(400 + n) < 0.22f) floor.Add((Ellipse(new Vector2(x, -0.3f - c.H(420 + n) * 0.6f), 0.35f + c.H(440 + n) * 0.4f, 0.03f, 16), Puddle.WithA(0.32f)));
            }
            c.Multi(FL, "Paving", floor, 1);

            // ---- near: checkpoint gates, barrier poles, war banners, sandbags, lanterns ----
            const BackdropLayer N = BackdropLayer.Near;
            var props = new List<(Vector2[], Color)>();
            var cloth = new List<(Vector2[], Color)>();
            var lanterns = new List<Vector2>();
            var words = new List<(Vector2 at, string text, float h)>();
            n = 0;
            for (float x = c.SpanStart - 9f; x < c.SpanEnd + 9f; n++)
            {
                float pick = c.H(500 + n);
                if (pick < 0.3f) { CheckpointGate(props, cloth, words, x, 2.6f, c.H(520 + n)); lanterns.Add(new Vector2(x + 0.15f, 2.2f)); x += 3.4f; }
                else if (pick < 0.6f) { WarBanner(props, cloth, words, x, 2.6f + c.H(540 + n) * 0.6f, c.H(560 + n)); x += 1.8f; }
                else if (pick < 0.82f) { Sandbags(props, x, 3 + (int)(c.H(580 + n) * 3f)); x += 2.2f; }
                else { LanternPole(props, x); lanterns.Add(new Vector2(x + 0.32f, 1.9f)); x += 1.6f; }
                x += 1.2f + c.H(600 + n) * 2.4f;
            }
            c.Ink(N, "Props", props);
            c.Ink(N, "Banners", cloth, 1);
            int wi = 0;
            foreach (var (at, text, h) in words) BackdropText.Write(c.Layer(N), "OrderName" + wi++, text, at, h, Lettering.WithA(0.88f), BackdropCanvas.OrderOf(N) + 2);
            int li = 0;
            foreach (var l in lanterns)
            {
                c.Glow(FL, "WetLanternReflection" + li, new Vector2(l.x, -0.24f), 0.65f, LanternC.WithA(0.18f), 1.2f, 0.2f, 2);
                c.Glow(N, "LanternPool" + li, new Vector2(l.x, 0.05f), 0.9f, LanternC.WithA(0.18f), 1.4f, 0.25f, 2);
                c.Glow(N, "LanternGlow" + li, l, 0.5f, LanternC.WithA(0.38f), 1f, 1f, 2);
                c.Poly(N, "Lantern" + li++, Ellipse(l, 0.08f, 0.12f, 12), LanternC, 3);
            }

            // ---- foreground: low broken paving slabs and a fallen pole at the bottom edge ----
            const BackdropLayer FG = BackdropLayer.Foreground;
            var front = new List<(Vector2[], Color)>();
            n = 0;
            for (float x = c.From(FG) - 4f; x < c.To(FG) + 8f; x += 10.5f + c.H(700 + n) * 4.5f, n++)
            {
                front.Add((Tufts(x, x + 2.2f + c.H(720 + n) * 1.6f, -0.62f, 0.26f, 23 + n, 0.12f), Front));
                front.Add((Line(new Vector2(x + 0.4f, -0.68f), new Vector2(x + 2.6f, -0.42f), 0.07f), Front));
            }
            c.Multi(FG, "Slabs", front);

            // ---- particles: the first drizzle, lantern motes ----
            var p = c.Layer(BackdropLayer.Particles);
            WeatherFx.Rain(p, 110, Drizzle.WithA(0.28f), 10f, 5.5f, 0.22f, 0.012f, BackdropCanvas.OrderOf(BackdropLayer.Particles), c.Seed);
            WeatherFx.Embers(p, 10, Mote.WithA(0.7f), BackdropCanvas.OrderOf(BackdropLayer.Particles) + 1, c.Seed + 3);
        }

        /// <summary>
        /// A rusted checkpoint: two posts and a crossbar, a barrier pole (red and bone, faded) dropped across or broken off, and a long crimson banner
        /// hung from the crossbar with the Order's crest at each end and its name between them.
        /// </summary>
        static void CheckpointGate(List<(Vector2[], Color)> into, List<(Vector2[], Color)> cloth, List<(Vector2, string, float)> words, float x, float h, float r)
        {
            into.Add((Rect(x - 0.08f, 0f, x + 0.08f, h), Rust));
            into.Add((Rect(x + 2.2f - 0.08f, 0f, x + 2.2f + 0.08f, h * 0.85f), RustDark));
            into.Add((Rect(x - 0.15f, h - 0.12f, x + 2.4f, h), Rust));
            into.Add((Rect(x - 0.15f, h - 0.02f, x + 2.4f, h + 0.02f), RustLit));
            into.Add((Rect(x - 0.02f, h * 0.2f, x + 0.03f, h - 0.15f), RustLit));
            // the barrier pole: down across the road, or snapped and hanging
            Vector2 a = new(x + 0.1f, 0.95f), b = r < 0.5f ? new Vector2(x + 2.3f, 0.95f) : new Vector2(x + 1.5f, 0.15f);
            Vector2 d = (b - a) / 6f;
            for (int i = 0; i < 6; i++) into.Add((Line(a + d * i, a + d * (i + 1), 0.09f), i % 2 == 0 ? PoleRed : PoleBone));
            into.Add((Rect(x - 0.12f, 0.85f, x + 0.24f, 1.05f), RustDark));      // the pole's pivot box

            // the long banner under the crossbar, its foot torn and sagging a little to one side
            float l = x + 0.34f, rr = x + 2.1f, top = h - 0.12f, bot = top - 0.46f;      // clear of the lantern on the left post
            var pts = new List<Vector2> { new(l, top), new(rr, top) };
            for (int i = 10; i >= 0; i--) pts.Add(new Vector2(Mathf.Lerp(l, rr, i / 10f), bot + ((i % 2 == 0) ? 0f : 0.05f) + (i < 3 ? 0.06f * r : 0f)));
            cloth.Add((pts.ToArray(), Banner));
            cloth.Add((Rect(l, top - 0.05f, rr, top), BannerDark));
            float mid = (top - 0.05f + bot) * 0.5f;
            foreach (float cx in new[] { l + 0.16f, rr - 0.16f }) DrawCrest(cloth, new Vector2(cx, mid), 0.11f);
            words.Add((new Vector2((l + rr) * 0.5f, mid), OrderName, 0.105f));
        }

        /// <summary>The Order's crest: a bone ring round a dark disc, barred across.</summary>
        static void DrawCrest(List<(Vector2[], Color)> cloth, Vector2 at, float r)
        {
            cloth.Add((Ellipse(at, r, r, 20), CrestRing));
            cloth.Add((Ellipse(at, r * 0.76f, r * 0.76f, 20), Crest));
            cloth.Add((Rect(at.x - r * 0.88f, at.y - r * 0.15f, at.x + r * 0.88f, at.y + r * 0.15f), CrestRing));
        }

        /// <summary>
        /// A war banner on a pole: crimson cloth with the Order's crest and its name painted down it, torn ragged at the foot, one corner ripped
        /// away, a cut across its tail.
        /// </summary>
        static void WarBanner(List<(Vector2[], Color)> into, List<(Vector2[], Color)> cloth, List<(Vector2, string, float)> words, float x, float h, float r)
        {
            into.Add((Rect(x - 0.04f, 0f, x + 0.04f, h + 0.1f), Wood));
            into.Add((Rect(x - 0.05f, h - 0.04f, x + 0.62f, h + 0.02f), Wood));
            float bw = 0.56f, top = h - 0.04f, bot = h - 1.45f - r * 0.35f;
            var pts = new List<Vector2> { new(x + 0.04f, top), new(x + bw, top) };
            // torn edge: zig-zag up from the foot, one corner gone
            pts.Add(new Vector2(x + bw, bot + 0.4f + r * 0.3f));
            for (int i = 6; i >= 0; i--) pts.Add(new Vector2(x + 0.04f + bw * i / 6f, bot + ((i % 2 == 0) ? 0f : 0.16f) + (i > 3 ? 0.25f * r : 0f)));
            cloth.Add((pts.ToArray(), Banner));
            cloth.Add((Rect(x + 0.04f, top - 0.08f, x + bw, top), BannerDark));
            Vector2 crest = new(x + 0.04f + bw * 0.5f, top - 0.3f);
            DrawCrest(cloth, crest, 0.17f);
            words.Add((new Vector2(crest.x, top - 0.72f), string.Join(StackedBreak, "ORDER", "OF", "SILENCE"), 0.1f));
            // a cut across its tail, under the words
            cloth.Add((Line(new Vector2(x + 0.08f, bot + 0.42f), new Vector2(x + bw - 0.04f, bot + 0.24f), 0.03f), BannerDark));
        }

        /// <summary>A low wall of stacked sandbags, <paramref name="rows"/> high.</summary>
        static void Sandbags(List<(Vector2[], Color)> into, float x, int rows)
        {
            for (int r = 0; r < rows; r++)
                for (int i = 0; i < 4 - r % 2; i++)
                {
                    float cx = x + 0.22f + i * 0.42f + (r % 2) * 0.21f, cy = 0.12f + r * 0.2f;
                    into.Add((Ellipse(new Vector2(cx, cy), 0.23f, 0.12f, 14), r % 2 == 0 ? Sandbag : SandbagLit));
                }
        }

        /// <summary>A pole with a hanging lantern on an arm.</summary>
        static void LanternPole(List<(Vector2[], Color)> into, float x)
        {
            into.Add((Rect(x - 0.04f, 0f, x + 0.04f, 2.2f), Wood));
            into.Add((Rect(x - 0.04f, 2.12f, x + 0.36f, 2.18f), Wood));
            into.Add((Rect(x + 0.31f, 2.0f, x + 0.33f, 2.14f), Wood));
        }
    }
}
