using System.Collections.Generic;
using UnityEngine;
using static Kage.Silhouettes;

namespace Kage
{
    /// <summary>
    /// The Gate Bridge (SAN-148; screenplay Act I Scene 3: "a wide stone bridge in the pouring rain. Huge iron gates block the path forward. Red
    /// lightning strikes the center of the bridge"): Raikon's arena. A storm night, red-black; Raikon's own sky storm (<see cref="RaikonSkyStorm"/>,
    /// set by his phases) churns across the top and strikes behind the far ridge and the Order's fortress, more often each phase; a river gorge
    /// drops away behind the bridge's low parapet, the ruined archive standing on its far cliff to the left, where Kage came from; the stone deck
    /// is wet, its puddles and the parapet's lip catching every flash; the iron gates (<see cref="GateBridgeGates"/>) shut the right end until his
    /// last scene opens them. The storm is always on, whatever the fight is doing (<see cref="ThunderFx"/>, SAN-148 rework): lightning forks
    /// down out of the cloud base behind the ridge or flashes inside the clouds every few seconds, lighting the sky, the clouds' undersides, the
    /// rain and the wet stone, and the thunder rolls after it. The rain pours in three depths, slanting with a gusting wind: fine and slow far
    /// back over the gorge, heavier just behind the fighters, long fast streaks in front of them (thin enough that his hazards read), and it
    /// splashes on the deck and rings the puddles. Palette: Raikon's red over storm black, oxblood stone and vermilion reflections.
    /// </summary>
    public sealed class GateBridgeBackdrop : ILocationPainter
    {
        public static readonly GateBridgeBackdrop Instance = new();

        public string Name => "GateBridge";

        /// <summary>The height of the parapet's lip (metres): the strikes' feet hide behind it.</summary>
        public const float ParapetY = 0.85f;

        /// <summary>How far past the span's right end the gates' middle stands (metres): the arena's wall is just in front of them.</summary>
        public const float GateInset = 0.7f;

        static readonly Color SkyTop = KMath.Hex("#36091E"), SkyHigh = KMath.Hex("#65102D"), SkyMid = KMath.Hex("#A32240"),
            SkyLow = KMath.Hex("#CD4650"), Horizon = KMath.Hex("#F48471"), RedGlow = KMath.Hex("#FF5752"),
            Ridge = KMath.Hex("#451128"), Fortress = KMath.Hex("#35101F"), FortressLight = KMath.Hex("#FF8A71"),
            Cliff = KMath.Hex("#581B30"), CliffLit = KMath.Hex("#934051"), Mist = KMath.Hex("#AA3044"),
            Archive = KMath.Hex("#391122"), ArchiveLight = KMath.Hex("#F58268"),
            Deck = KMath.Hex("#2D0D1A"), DeckTop = KMath.Hex("#803545"), Slab = KMath.Hex("#431724"),
            Puddle = KMath.Hex("#B04751"), Glint = KMath.Hex("#FFB0A0"),
            Parapet = KMath.Hex("#692739"), ParapetLit = KMath.Hex("#BF6371"), Post = KMath.Hex("#47182B"),
            Front = KMath.Hex("#240A17"), RainC = KMath.Hex("#F3A7A9"), Spray = KMath.Hex("#FFC0B5"),
            CloudInk = KMath.Hex("#480D27"), CloudShade = KMath.Hex("#81122F"), CloudFace = KMath.Hex("#B92740"),
            CloudLip = KMath.Hex("#F55457"), SkyFlashLow = KMath.Hex("#F9746B"), SkyFlashHigh = KMath.Hex("#BB364F"),
            BoltCore = KMath.Hex("#FFE5CF"), BoltGlow = KMath.Hex("#FF4148");

        /// <summary>The storm clouds' base (far-weather metres): the bolts drop out of it.</summary>
        public const float CloudBaseY = 3.15f;

        public void Paint(BackdropCanvas c)
        {
            // ---- sky: storm black over a red horizon ----
            c.Sky(new[] { -6f, -0.2f, 0.8f, 2f, 3.4f, 5.2f, 14f }, new[] { Horizon, Horizon, SkyLow, SkyMid, SkyHigh, SkyTop, SkyTop });

            const BackdropLayer FW = BackdropLayer.FarWeather;
            c.Glow(FW, "Red horizon", new Vector2(0.4f, 1.1f), 4.5f, RedGlow.WithA(0.32f), 3.2f, 0.34f, -38);
            var thunder = ThunderFx.Make(c.Layer(FW), -6f, 6f, CloudBaseY, -0.6f, 0f, BoltCore, BoltGlow, BackdropCanvas.OrderOf(FW) - 32, c.Seed);
            var skyFlash = c.Band(BackdropLayer.Sky, "SkyFlash", -30f, 30f, -6f, 14f, SkyFlashLow, SkyFlashHigh, 1);
            thunder.Add(skyFlash, 0.36f);
            DrawStormEye(c, thunder);
            DrawThunderheads(c, thunder);

            // ---- far: a ridge and the Order's fortress on it, lit red from below by the storm ----
            const BackdropLayer F = BackdropLayer.Far;
            c.Poly(F, "Ridge", Range(c.From(F), c.To(F), 0.45f, 0.7f, 1f, 47, -3f, 1.5f), Ridge);
            float fx = (c.SpanStart + c.SpanEnd) * 0.5f * (1f - BackdropCanvas.FactorOf(F)) + 3.2f;
            var fort = new List<(Vector2[], Color)>();
            float w = 1.1f, ty = 1.25f;
            fort.Add((Rect(fx - 1.6f, -1f, fx + 1.6f, 1.25f), Fortress));
            for (int t = 0; t < 4; t++, w *= 0.72f, ty += 0.44f)
            {
                fort.Add((Rect(fx - w * 0.6f, ty, fx + w * 0.6f, ty + 0.3f), Fortress));
                fort.Add((new[] { new Vector2(fx - w, ty + 0.3f), new Vector2(fx + w, ty + 0.3f), new Vector2(fx + w * 0.55f, ty + 0.46f), new Vector2(fx - w * 0.55f, ty + 0.46f) }, Fortress));
                fort.Add((Line(new(fx - w, ty + 0.32f), new(fx - w * 0.54f, ty + 0.46f), 0.028f), CliffLit));
            }
            fort.Add((Line(new(fx, ty), new(fx, ty + 0.43f), 0.042f), Fortress));
            c.Ink(F, "Fortress", fort, 1);
            var lights = new List<(Vector2[], Color)>();
            for (int i = 0; i < 5; i++) lights.Add((Rect(fx - 0.6f + c.H(60 + i) * 1.2f, 1.4f + c.H(70 + i) * 1.1f, fx - 0.57f + c.H(60 + i) * 1.2f, 1.44f + c.H(70 + i) * 1.1f), FortressLight.WithA(0.8f)));
            c.Multi(F, "FortressLights", lights, 2);

            // ---- mid: the gorge's far cliff, the river's mist rising out of it, the ruined archive standing on the left ----
            const BackdropLayer M = BackdropLayer.Mid;
            c.Poly(M, "FarCliff", Range(c.From(M), c.To(M), 0.15f, 0.35f, 0.6f, 53, -3f, 1.2f), Cliff);
            var edges = new List<(Vector2[], Color)>();
            for (float x = c.From(M); x < c.To(M); x += 1.4f + c.H(100 + (int)(x * 3 + 50)) * 1.2f)
                edges.Add((Line(new Vector2(x, -1f), new Vector2(x + 0.3f, 0.3f + c.H(120 + (int)(x * 3 + 50)) * 0.4f), 0.03f), CliffLit));
            c.Multi(M, "CliffFaces", edges, 1);
            var spans = new List<(Vector2[], Color)>();
            GorgeViaduct(spans);
            c.Multi(M, "GorgeViaduct", spans, 1);
            float ax = c.SpanStart * (1f - BackdropCanvas.FactorOf(M)) - 4.5f;       // to the left, where Kage came from
            var arch = new List<(Vector2[], Color)>
            {
                (Rect(ax - 2.2f, -1f, ax + 1.8f, 1.9f), Archive),
                (new[] { new Vector2(ax - 2.4f, 1.9f), new Vector2(ax + 2f, 1.9f), new Vector2(ax + 1.4f, 2.25f), new Vector2(ax + 0.3f, 2.05f), new Vector2(ax - 0.4f, 2.4f), new Vector2(ax - 1.6f, 2.1f) }, Archive),
                (Rect(ax + 0.9f, 1.9f, ax + 1.25f, 2.8f), Archive),
            };
            for (int i = 0; i < 4; i++) arch.Add((Rect(ax - 1.8f + i * 0.9f, 1.1f, ax - 1.72f + i * 0.9f, 1.22f), (i % 2 == 0 ? ArchiveLight.WithA(0.65f) : Archive)));
            c.Ink(M, "Archive", arch, 2);
            c.Band(M, "GorgeMist", c.From(M), c.To(M), -0.4f, 0.9f, Mist.WithA(0.55f), Mist.WithA(0f), 3);

            // ---- floor: the wet stone deck, its slabs and puddles; the puddles flash with every strike ----
            const BackdropLayer FL = BackdropLayer.Floor;
            float x0 = c.SpanStart - 25f, x1 = c.SpanEnd + 25f;
            c.Band(FL, "Deck", x0, x1, -9f, 0f, Deck, DeckTop);
            var slabs = SceneryInk.Pavers(c, x0, x1, 1.14f, DeckTop, Slab);
            c.Multi(FL, "Slabs", slabs, 1);
            var puddles = new List<(Vector2[], Color)>();
            var glints = new List<(Vector2[], Color)>();
            var pools = new List<(Vector2 c, float rx)>();
            int n = 0;
            for (float x = x0; x < x1; x += 1.3f + c.H(300 + n) * 1.8f, n++)
            {
                var pc = new Vector2(x, -0.15f - c.H(320 + n) * 0.7f);
                float prx = 0.45f + c.H(340 + n) * 0.6f;
                var e = Ellipse(pc, prx, 0.035f + c.H(360 + n) * 0.03f, 18);
                puddles.Add((e, Puddle.WithA(0.55f)));
                // Broken ribbons of reflected sky sit inside each pool. Only the thin crests flare.
                for (int streak = 0; streak < 3; streak++)
                {
                    float y = pc.y + (streak - 1) * 0.017f;
                    float xShift = prx * 0.20f * Mathf.Sin(n + streak * 2f);
                    float half = prx * (0.67f - streak * 0.13f);
                    var ripple = new Vector2[] { new(pc.x + xShift - half, y), new(pc.x + xShift, y + 0.012f),
                        new(pc.x + xShift + half, y + 0.005f), new(pc.x + xShift + half * 0.22f, y - 0.008f) };
                    puddles.Add((ripple, CloudLip.WithA(0.36f)));
                    glints.Add((ripple, Glint));
                }
                pools.Add((pc, prx));
            }
            c.Multi(FL, "Puddles", puddles, 2);
            var flashes = FlashFx.Make(c.Layer(FL), c.Seed, 0f, 0f, followBackdrop: true);
            thunder.Follow(flashes, 0.6f);
            flashes.Add(c.Multi(FL, "PuddleFlash", glints, 3), 0.55f);

            // ---- near: the low parapet along the back, its posts, its wet lip; the iron gates at the right end ----
            const BackdropLayer N = BackdropLayer.Near;
            float gx = c.SpanEnd + GateInset;
            float px0 = c.SpanStart - 14f, px1 = gx - GateBridgeGates.Width * 0.5f - 1f;
            var wall = new List<(Vector2[], Color)> { (Rect(px0, 0f, px1, ParapetY), Parapet) };
            for (int course = 0; course < 3; course++)
            {
                float y = course * 0.24f + 0.06f;
                for (float x = px0 - (course % 2) * 0.47f; x < px1; x += 0.94f)
                {
                    float left = Mathf.Max(px0, x + 0.018f), right = Mathf.Min(px1, x + 0.92f);
                    if (left >= right) continue;
                    float tone = c.H(1200 + (int)((x - px0 + 1f) * 3f) + course * 50);
                    wall.Add((Rect(left, y, right, y + 0.22f), Color.Lerp(Post, ParapetLit, 0.16f + 0.18f * tone)));
                }
            }
            for (float x = px0; x < px1; x += 2.1f)
            {
                wall.Add((Rect(x - 0.14f, 0f, x + 0.14f, ParapetY + 0.3f), Post));
                wall.Add((Rect(x - 0.18f, ParapetY + 0.28f, x + 0.18f, ParapetY + 0.36f), ParapetLit));
                if (Mathf.RoundToInt((x - px0) / 2.1f) % 4 == 2)
                {
                    wall.Add((Line(new(x, ParapetY + 0.3f), new(x, ParapetY + 1.05f), 0.045f), Post));
                    WindStreamer.Hang(c, N, new(x, ParapetY + 1f), -0.93f, 0.23f, KMath.Hex("#8F424F"), 3);
                }
            }
            c.Ink(N, "Parapet", wall);
            var lip = c.Poly(N, "ParapetLip", Rect(px0, ParapetY - 0.04f, px1, ParapetY + 0.02f), ParapetLit, 1);
            var lipFlash = c.Poly(N, "ParapetLipFlash", Rect(px0, ParapetY - 0.04f, px1, ParapetY + 0.02f), Glint, 2);
            flashes.Add(lipFlash, 0.8f);
            GateBridgeGates.Build(c.Layer(N), gx, BackdropCanvas.OrderOf(N) + 4);
            // Raikon's story (SAN-152): the red bolt that strikes the deck, and the access token he throws down
            var strike = BridgeStrike.Build(c.Layer(N), BackdropCanvas.OrderOf(N) + 8, c.Seed);
            strike.Lights(flashes);
            AccessToken.Build(c.Layer(N), BackdropCanvas.OrderOf(N) + 12);

            // ---- foreground: chunks of broken balustrade low at the bottom edge ----
            const BackdropLayer FG = BackdropLayer.Foreground;
            var front = new List<(Vector2[], Color)>();
            n = 0;
            for (float x = c.From(FG) - 4f; x < c.To(FG) + 8f; x += 9f + c.H(700 + n) * 4f, n++)
            {
                front.Add((Tufts(x, x + 1.8f + c.H(720 + n) * 1.4f, -0.62f, 0.22f, 61 + n, 0.12f), Front));
                front.Add((Rect(x + 0.4f, -0.72f, x + 0.62f, -0.34f), Front));
            }
            c.Multi(FG, "Balustrade", front);

            // ---- the rain, in three depths on one gusting wind: fine and slow far back over the gorge, heavier behind the fighters, long fast
            //      streaks in front of them; all of it lit by the lightning ----
            var P = c.Layer(BackdropLayer.Particles);
            var camBox = UnityEngine.Rect.MinMaxRect(-10f, -4.6f, 10f, 4.8f);
            var far = WeatherFx.Downpour(c.Layer(M), "RainFar", 220, RainC.WithA(0.15f), 20f, 3f, 7f, 7f, 0.22f, 0.008f, BackdropCanvas.OrderOf(M) + 10, c.Seed + 1,
                UnityEngine.Rect.MinMaxRect(-10f, -0.5f, 10f, 7.5f));
            var mid = WeatherFx.Downpour(P, "Rain", 170, RainC.WithA(0.22f), 21f, 3f, 7f, 11f, 0.4f, 0.011f, BackdropCanvas.OrderOf(BackdropLayer.Particles) + 5, c.Seed + 2, camBox);
            var near = WeatherFx.Downpour(P, "Downpour", 100, RainC.WithA(0.3f), 23f, 4f, 7f, 15f, 0.72f, 0.015f, BackdropCanvas.OrderOf(BackdropLayer.Foreground) - 10, c.Seed + 3, camBox);

            // ---- where it lands: crowns of spray on the deck and the parapet's top, rings on the puddles ----
            var splash = RainSplashFx.Make(c.Layer(N), Spray.WithA(0.6f), 64, 24, BackdropCanvas.OrderOf(N) + 6, c.Seed);
            splash.AddArea(UnityEngine.Rect.MinMaxRect(x0 + 10f, -1.5f, x1 - 10f, -0.03f), 3f, 1.3f, 0.7f);
            splash.AddArea(UnityEngine.Rect.MinMaxRect(px0, ParapetY + 0.01f, px1, ParapetY + 0.02f), 1.2f, 0.6f, 0.6f);
            foreach (var (pc, prx) in pools) splash.AddPuddle(pc, prx, 0.8f);

            thunder.Lit(far.Light);
            thunder.Lit(mid.Light);
            thunder.Lit(near.Light);
            thunder.Lit(splash.Light);
        }

        // Spiral bands seen from below. Squashing their common rotation plane keeps the
        // eye high in the sky while the leading edges roll past each other in perspective.
        static void DrawStormEye(BackdropCanvas c, ThunderFx thunder)
        {
            const BackdropLayer layer = BackdropLayer.FarWeather;
            var eye = new Vector2(-1.4f, 3.06f);
            c.Glow(layer, "Light inside the eye", eye, 1.85f, CloudLip.WithA(0.56f), 1.9f, 0.48f, -38);
            for (int tier = 0; tier < 3; tier++)
            {
                var body = new List<(Vector2[], Color)>();
                var lit = new List<(Vector2[], Color)>();
                int arms = tier + 2;
                for (int i = 0; i < arms; i++)
                {
                    float start = i * Mathf.PI * 2f / arms + tier * 0.76f;
                    float sweep = Mathf.PI * 2f / arms * (1.16f + 0.21f * c.H(870 + i));
                    float r = 0.8f + tier * 1.55f;
                    const int segments = 36;
                    Vector2 Edge(int j, float side)
                    {
                        float u = j / (float)segments, angle = start + u * sweep;
                        float belly = Mathf.Sin(u * Mathf.PI);
                        float lobe = Mathf.PerlinNoise(3.6f * u + i * 7, tier * 4.7f + 0.38f);
                        float radius = r * (0.76f + 0.72f * u) + belly * (lobe - 0.5f) * (0.5f + tier * 0.32f);
                        radius += side * belly * (0.18f + tier * 0.36f + lobe * 0.48f);
                        return new Vector2(Mathf.Cos(angle) * radius - u * 0.34f, Mathf.Sin(angle) * radius);
                    }
                    for (int j = 0; j < segments; j++)
                    {
                        Vector2[] Strip(float from, float to) => new[] { Edge(j, from), Edge(j + 1, from),
                            Edge(j + 1, to), Edge(j, to) };
                        body.Add((Strip(0f, 1f), tier == 0 ? CloudFace : CloudShade));
                        body.Add((Strip(0.50f, 1f), tier == 0 ? CloudShade : CloudInk));
                        body.Add((Strip(0f, 0.14f), CloudLip));
                        if ((j + i * 3) % 19 < 13) lit.Add((Strip(0f, 0.22f), Glint));
                    }
                }
                var disc = new GameObject("Cloud bank " + tier).transform;
                disc.SetParent(c.Layer(layer), false);
                disc.localPosition = eye;
                disc.localRotation = Quaternion.Euler(0f, 0f, -6f);
                disc.localScale = new Vector3(1.65f, 0.28f, 1f);
                var ink = c.Multi(layer, "Rolling crimson cloud", body, -37 + tier);
                ink.transform.SetParent(disc, false);
                var rim = c.Multi(layer, "Lightning on the cloud rim", lit, -34);
                rim.transform.SetParent(ink.transform, false);
                thunder.Add(rim, 0.86f);
                SceneryMotion.Hinge(ink.transform, Vector2.zero, 9f + tier * 3f, 12f + tier * 3f, tier * 1.8f);
            }
        }

        // Overlapping thunderheads cross the near edge of the eye. Each scallop has a
        // rising windward face and a short bright lip where the lightning shines through.
        static void DrawThunderheads(BackdropCanvas c, ThunderFx thunder)
        {
            const BackdropLayer layer = BackdropLayer.FarWeather;
            var clouds = new List<(Vector2[], Color)>();
            var rims = new List<(Vector2[], Color)>();
            for (int bank = 0; bank < 2; bank++)
            {
                clouds.Clear();
                rims.Clear();
                float x = -18f;
                int cell = 0;
                while (x < 18f)
                {
                    int seed = 2300 + bank * 240 + cell * 4;
                    float width = 0.78f + c.H(seed) * 1.7f;
                    float bulge = (0.30f + c.H(seed + 1) * 0.49f) * (bank == 0 ? 0.59f : 1f);
                    float Base(float px) => bank == 0
                        ? 1.8f + 0.20f * Mathf.Sin(px * 0.85f)
                        : 3.16f + 1.22f * Mathf.Exp(-Mathf.Pow((px + 1.4f) * 0.42f, 2f)) + 0.27f * Mathf.Sin(px * 1.2f);
                    const int steps = 14;
                    var edge = new Vector2[steps + 1];
                    for (int j = 0; j <= steps; j++)
                    {
                        float u = j / (float)steps, px = x + u * width;
                        float curve = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(u * Mathf.PI)), 0.56f);
                        edge[j] = new Vector2(px, Base(px) + (bank == 0 ? bulge : -bulge) * curve * (1.22f - 0.46f * u));
                    }
                    var mass = new List<Vector2>(edge) { new(x + width, bank == 0 ? 0.35f : 12f), new(x, bank == 0 ? 0.35f : 12f) };
                    clouds.Add((mass.ToArray(), bank == 0 ? Color.Lerp(CloudFace, CloudShade, 0.43f) : CloudInk));
                    for (int j = 1; j < steps - 1; j++)
                    {
                        float Direction(float u) => (bank == 0 ? -1f : 1f) * bulge * Mathf.Sin(Mathf.PI * u) * (1f - u);
                        Vector2 a = edge[j], b = edge[j + 1];
                        Vector2 da = Vector2.up * Direction(j / (float)steps), db = Vector2.up * Direction((j + 1f) / steps);
                        clouds.Add((new[] { a, b, b + db * 0.9f, a + da * 0.9f }, bank == 0 ? CloudFace : CloudShade));
                        if (bank == 1 && j < 11)
                        {
                            // A second fold inside each overhead billow keeps its volume visible between strikes.
                            var offset = new Vector2(-0.11f * width, 0.28f + bulge * 0.28f);
                            var fold = new[] { a + offset, b + offset, b + offset + db * 0.49f, a + offset + da * 0.49f };
                            clouds.Add((fold, Color.Lerp(CloudInk, CloudShade, 0.61f)));
                            rims.Add((fold, CloudLip));
                        }
                        if (j <= steps / 2)
                        {
                            var lip = new[] { a, b, b + db * 0.25f, a + da * 0.25f };
                            clouds.Add((lip, bank == 0 ? CloudLip : CloudFace));
                            rims.Add((lip, Glint));
                        }
                    }
                    x += width;
                    cell++;
                }
                // The low horizon bank stays behind the vortex. The ceiling overlaps its outer curls.
                int order = bank == 0 ? -39 : -28;
                var silhouette = c.Multi(layer, "Crimson thunderheads", clouds, order);
                var light = c.Multi(layer, "Storm-lit scallops", rims, order + 1);
                light.transform.SetParent(silhouette.transform, false);
                thunder.Add(light, 0.92f);
                SceneryMotion.Hinge(silhouette.transform, new Vector2(-2f, 2.6f), 1.9f, 14f + bank * 5f, bank * 1.7f);
            }
        }

        // The old approach crosses the far side of the gorge. Each arch shrinks as it
        // recedes towards the keep, with the storm visible through the openings.
        static void GorgeViaduct(List<(Vector2[], Color)> spans)
        {
            float x = -7.8f, scale = 1f;
            var stone = Color.Lerp(Cliff, CliffLit, 0.38f);
            var coping = Color.Lerp(CliffLit, ParapetLit, 0.28f);
            for (int i = 0; i < 8; i++)
            {
                float width = 2.16f * scale, nextScale = scale * 0.88f;
                float top = 0.98f + 1.45f * scale, nextTop = 0.98f + 1.45f * nextScale;
                float DeckY(float px) => Mathf.Lerp(top, nextTop, (px - x) / width);
                Vector2 Soffit(int step)
                {
                    float angle = Mathf.PI * step / 12f;
                    return new Vector2(x + width * (0.5f - 0.42f * Mathf.Cos(angle)),
                        top - scale * (1.19f - 0.85f * Mathf.Sin(angle)));
                }
                for (int k = 0; k < 12; k++)
                {
                    var a = Soffit(k);
                    var b = Soffit(k + 1);
                    spans.Add((new[] { a, b, new Vector2(b.x, DeckY(b.x)), new Vector2(a.x, DeckY(a.x)) }, stone));
                    spans.Add((Line(a, b, 0.042f * scale), CliffLit));
                }
                spans.Add((Rect(x, -0.2f, Soffit(0).x, top), stone));
                spans.Add((Rect(Soffit(12).x, -0.2f, x + width, nextTop), stone));
                spans.Add((Line(new(x, top), new(x + width, nextTop), 0.07f * scale), coping));
                x += width;
                scale = nextScale;
            }
        }
    }
}
