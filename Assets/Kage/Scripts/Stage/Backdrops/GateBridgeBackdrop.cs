using System.Collections.Generic;
using UnityEngine;
using static Kage.Silhouettes;

namespace Kage
{
    /// <summary>
    /// The Gate Bridge (SAN-148; screenplay Act I Scene 3: "a wide stone bridge in the pouring rain. Huge iron gates block the path forward. Red
    /// lightning strikes the center of the bridge"): Raikon's arena. A storm night, red-black; Raikon's own sky storm (<see cref="RaikonSkyStorm"/>,
    /// set by his phases) churns across the top and strikes behind the far ridge and the Order's fortress, more often each phase.
    /// A blood moon lights hillside homes above the gorge and the ruined archive on the far cliff to the left. The stone deck
    /// is wet, its puddles and the parapet's lip catching every flash; the iron gates (<see cref="GateBridgeGates"/>) shut the right end until his
    /// last scene opens them. The storm is always on, whatever the fight is doing (<see cref="ThunderFx"/>, SAN-148 rework): lightning forks
    /// down out of the cloud base behind the ridge or flashes inside the clouds every few seconds, lighting the sky, the clouds' undersides, the
    /// rain and the wet stone, and the thunder rolls after it. The rain pours in three depths, slanting with a gusting wind: fine and slow far
    /// back over the gorge, heavier just behind the fighters, long fast streaks in front of them (thin enough that his hazards read), and it
    /// splashes on the deck and rings the puddles. Palette: Raikon's red over storm black, slate and vermilion reflections.
    /// </summary>
    public sealed class GateBridgeBackdrop : ILocationPainter
    {
        public static readonly GateBridgeBackdrop Instance = new();

        public string Name => "GateBridge";

        /// <summary>The height of the parapet's lip (metres): the strikes' feet hide behind it.</summary>
        public const float ParapetY = 0.59f;

        /// <summary>How far past the span's right end the gates' middle stands (metres): the arena's wall is just in front of them.</summary>
        public const float GateInset = 0.7f;

        static readonly Color SkyTop = KMath.Hex("#191225"), SkyHigh = KMath.Hex("#501A34"), SkyMid = KMath.Hex("#AB3848"),
            SkyLow = KMath.Hex("#BF5960"), Horizon = KMath.Hex("#DB7970"), RedGlow = KMath.Hex("#FF353D"),
            Ridge = KMath.Hex("#583448"), Fortress = KMath.Hex("#211829"), FortressLight = KMath.Hex("#FF8361"),
            Cliff = KMath.Hex("#382336"), CliffLit = KMath.Hex("#925062"), Mist = KMath.Hex("#74657C"),
            Archive = KMath.Hex("#261A2A"), ArchiveLight = KMath.Hex("#F58268"),
            Deck = KMath.Hex("#141420"), DeckTop = KMath.Hex("#3E3143"), Slab = KMath.Hex("#171523"),
            Puddle = KMath.Hex("#854351"), Glint = KMath.Hex("#FFB0A0"),
            Parapet = KMath.Hex("#312437"), ParapetLit = KMath.Hex("#A45664"), Post = KMath.Hex("#161422"),
            Front = KMath.Hex("#15111F"), RainC = KMath.Hex("#F3A7A9"), Spray = KMath.Hex("#FFC0B5"),
            CloudInk = KMath.Hex("#21162C"), CloudShade = KMath.Hex("#591C36"),
            CloudLip = KMath.Hex("#F55457"), SkyFlashLow = KMath.Hex("#F9746B"), SkyFlashHigh = KMath.Hex("#BB364F"),
            BoltCore = KMath.Hex("#FFE5CF"), BoltGlow = KMath.Hex("#FF4148");

        /// <summary>The storm clouds' base (far-weather metres): the bolts drop out of it.</summary>
        public const float CloudBaseY = 3.15f;

        const float MoonX = -0.19f;

        public void Paint(BackdropCanvas c)
        {
            // ---- sky: storm black over a red horizon ----
            c.Sky(new[] { -6f, -0.2f, 0.8f, 1.7f, 2.85f, 4.28f, 14f }, new[] { Horizon, Horizon, SkyLow, SkyMid, SkyHigh, SkyTop, SkyTop });

            const BackdropLayer FW = BackdropLayer.FarWeather;
            // The fork must clear both painted banks, but stay under Raikon's phase storm.
            var thunder = ThunderFx.Make(c.Layer(FW), -6f, 6f, CloudBaseY, -0.6f, 0f, BoltCore, BoltGlow, BackdropCanvas.OrderOf(FW) - 23, c.Seed);
            var skyFlash = c.Band(BackdropLayer.Sky, "SkyFlash", -30f, 30f, -6f, 14f, SkyFlashLow, SkyFlashHigh, 1);
            thunder.Add(skyFlash, 0.36f);
            DrawMoon(c);
            DrawThunderheads(c, thunder);

            DrawTown(c);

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
            // A broken column of moonlight follows the sky across the wet flags.
            var reflection = new List<(Vector2[], Color)>();
            for (int i = 0; i < 95; i++)
            {
                int seed = 17000 + i * 4;
                float y = -0.04f - 1.4f * c.H(seed);
                float x = (c.H(seed + 1) - 0.5f) * (1.3f - 1.6f * y);
                float w = 0.025f + 0.27f * c.H(seed + 2);
                var glimmer = Color.Lerp(CloudLip, Glint, c.H(seed + 3)).WithA(0.44f / (1f + x * x * 5f));
                reflection.Add((new Vector2[] { new(x - w, y), new(x, y + 0.013f), new(x + w, y), new(x, y - 0.006f) }, glimmer));
            }
            var sheen = c.Multi(FL, "Moon reflection", reflection, 4);
            sheen.transform.localPosition = Vector3.right * MoonX;
            c.TrackReflection(sheen.transform, FW);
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
                float y = course * 0.17f + 0.04f;
                for (float x = px0 - (course % 2) * 0.47f; x < px1; x += 0.94f)
                {
                    float left = Mathf.Max(px0, x + 0.018f), right = Mathf.Min(px1, x + 0.92f);
                    if (left >= right) continue;
                    float tone = c.H(1200 + (int)((x - px0 + 1f) * 3f) + course * 50);
                    wall.Add((Rect(left, y, right, y + 0.15f), Color.Lerp(Post, ParapetLit, 0.16f + 0.18f * tone)));
                }
            }
            const float spacing = 2.1f;
            for (int post = Mathf.CeilToInt(px0 / spacing - 0.5f); (post + 0.5f) * spacing < px1; post++)
            {
                float x = (post + 0.5f) * spacing;
                wall.Add((Rect(x - 0.14f, 0f, x + 0.14f, ParapetY + 0.18f), Post));
                wall.Add((Rect(x - 0.18f, ParapetY + 0.16f, x + 0.18f, ParapetY + 0.21f), ParapetLit));
                if (post == -2 || post == 1)
                {
                    float y = ParapetY + 0.21f;
                    wall.Add((Rect(x - 0.11f, y, x + 0.11f, y + 0.29f), Post));
                    wall.Add((Rect(x - 0.08f, y + 0.035f, x + 0.08f, y + 0.245f), CloudLip));
                    wall.Add((Rect(x - 0.046f, y + 0.052f, x + 0.046f, y + 0.226f), Glint));
                    wall.Add((Rect(x - 0.008f, y, x + 0.008f, y + 0.25f), Post));
                    wall.Add((new Vector2[] { new(x - 0.18f, y + 0.27f), new(x + 0.18f, y + 0.27f),
                        new(x + 0.035f, y + 0.36f), new(x, y + 0.42f), new(x - 0.035f, y + 0.36f) }, Post));
                    c.Glow(N, "Lantern glow", new Vector2(x, y + 0.15f), 0.46f, RedGlow.WithA(0.53f), 1f, 1.1f, 3);
                }
                else if (Mathf.Abs(x) > 4f && post % 4 == 0)
                {
                    wall.Add((Line(new(x, ParapetY + 0.2f), new(x, ParapetY + 1.05f), 0.045f), Post));
                    WindStreamer.Hang(c, N, new(x, ParapetY + 1f), 0.93f, 0.23f, KMath.Hex("#8F424F"), 3);
                }
            }
            c.Ink(N, "Parapet", wall);
            c.Poly(N, "ParapetLip", Rect(px0, ParapetY - 0.04f, px1, ParapetY + 0.02f), ParapetLit, 1);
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
                front.Add((Tufts(x, x + 1.8f + c.H(720 + n) * 1.4f, -1.06f, 0.22f, 61 + n, 0.12f), Front));
                front.Add((Rect(x + 0.4f, -1.16f, x + 0.62f, -0.78f), Front));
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

        // The moon and the two banks share a parallax plane. The banks move independently
        // across the disc, with a gap between the high and low wisps for the moon's face.
        static void DrawMoon(BackdropCanvas c)
        {
            const BackdropLayer layer = BackdropLayer.FarWeather;
            Vector2 center = new(MoonX, 2.53f);
            const float radius = 0.84f;
            c.Glow(layer, "Moon halo", center, 2.55f, RedGlow.WithA(0.66f), 1.18f, 1f, -39);
            c.Glow(layer, "Moon bloom", center, 1.26f, RedGlow.WithA(0.82f), 1f, 1f, -38);
            c.Poly(layer, "Moon rim", Ellipse(center, radius, radius, 112), KMath.Hex("#FF8463"), -37);
            var disc = Ellipse(center + Vector2.up * 0.006f, radius - 0.012f, radius - 0.012f, 112);
            MeshKit.MakeRenderer("BloodMoon", c.Layer(layer), MeshKit.PolyGradient(disc,
                KMath.Hex("#FF6550"), KMath.Hex("#C92438")), MeshKit.Alpha, BackdropCanvas.OrderOf(layer) - 36);

            // Stipple the lunar seas in clusters. Compress marks near the limb so the
            // dark shapes turn with the sphere and stay inside its bright edge.
            var marks = new List<(Vector2[], Color)>();
            var shade = KMath.Hex("#991D36");
            for (int i = 0; i < 240; i++)
            {
                int seed = 4300 + i * 4;
                Vector2 p = new(c.H(seed) * 2f - 1f, c.H(seed + 1) * 2f - 1f);
                if (p.sqrMagnitude > 0.94f) continue;
                float sea = Mathf.PerlinNoise(3f + p.x * 2.5f, 4f + p.y * 2.5f);
                float r = Mathf.Min(0.98f - p.magnitude, 0.006f + c.H(seed + 3) * 0.016f + Mathf.Max(0f, sea - 0.42f) * 0.69f);
                if (r <= 0f) continue;
                var patch = new Vector2[14];
                for (int j = 0; j < patch.Length; j++)
                {
                    float a = j * 2f * Mathf.PI / patch.Length;
                    Vector2 dir = new(Mathf.Cos(a), Mathf.Sin(a));
                    dir -= p * Vector2.Dot(dir, p) * 0.65f;
                    patch[j] = center + radius * (p + dir * (r * (0.48f + 0.52f * c.H(6000 + i * 14 + j))));
                }
                marks.Add((patch, (sea > 0.43f ? shade : Glint).WithA(0.08f + 0.13f * c.H(seed + 2))));
            }
            c.Multi(layer, "Lunar seas", marks, -35);
        }

        static void DrawThunderheads(BackdropCanvas c, ThunderFx thunder)
        {
            const BackdropLayer layer = BackdropLayer.FarWeather;
            // The great clouds along the top are inked ones (the owner, 2026-12-29: "the clouds appearing above does not have definition"), one strip high over the other, their feet above the moon.
            // They hang before the far bolts, which come out from under them, and before the soft glow of a strike: only their own hard edges catch it.
            // The thin wisps across the moon's face stay. Without the clouds' picture the painted banks stay too.
            bool inked = false;
            for (int row = 0; row < 2; row++)
            {
                var clouds = StormCloudBank.Make(c.Layer(layer), "Crimson thunderheads", BackdropCanvas.OrderOf(layer) - 22 + row * 2, c.From(layer), c.To(layer), row == 0 ? 6.4f : 4.75f, row == 0 ? 2.2f : 1.9f,
                    0.05f, MoonX, new StormClouds.Strip { near = 0.18f + 0.3f * row, hang = 1f, step = 2.5f - 0.35f * row, width = 4.4f - 0.9f * row, drift = 0.8f + 0.5f * row, parallax = 1f, seed = 51 + row * 8 });
                if (clouds == null) break;
                inked = true;
                thunder.Add(clouds.Renderer, 0.62f);
            }
            for (int bank = 0; bank < 2; bank++)
            {
                var clouds = new List<(Vector2[], Color)>();
                var rims = new List<(Vector2[], Color)>();
                // Taper both ends to brush points. The wind stretches the shadow
                // farther than the red lining on the side facing the moon.
                void Wisp(float x, float y, float width, float height, Color ink, int seed)
                {
                    const int steps = 58;
                    var edge = new Vector2[steps + 1];
                    var back = new Vector2[steps + 1];
                    float slope = (c.H(seed) - 0.38f) * 0.09f;
                    for (int i = 0; i <= steps; i++)
                    {
                        float u = i / (float)steps;
                        float taper = 4f * u * (1f - u);
                        float fold = Mathf.PerlinNoise(seed, u * 6f) + 0.26f * Mathf.PerlinNoise(u * 15f, seed);
                        float curl = Mathf.Sin(11f * u + seed) * 0.14f;
                        var p = new Vector2(x + width * u, y + slope * width * (u - 0.5f) + curl * height);
                        edge[i] = p - Vector2.up * (height * taper * (fold - 0.29f));
                        back[i] = p + Vector2.up * (height * taper * (0.24f + 0.78f * Mathf.PerlinNoise(seed + 0.5f, u * 8f)));
                    }
                    // Small banks break up the long contour with curls of thinner vapour.
                    if (height > 0.2f)
                    {
                        for (int j = 0; j < 5; j++)
                        {
                            int index = 7 + j * 10;
                            var puff = CloudBank(edge[index], width * 0.13f, -height * (0.18f + 0.18f * c.H(seed + index)), seed + j);
                            clouds.Add((puff, ink.WithA(ink.a * 0.72f)));
                        }
                    }
                    var shape = new List<Vector2>(edge);
                    for (int i = steps - 1; i > 0; i--) shape.Add(back[i]);
                    clouds.Add((shape.ToArray(), ink));
                    for (int i = 1; i < steps - 1; i++)
                    {
                        Vector2 a = edge[i], b = edge[i + 1];
                        float t = 0.075f + 0.06f * Mathf.Sin(i * 0.34f);
                        var hem = new[] { a, b, Vector2.Lerp(b, back[i + 1], t), Vector2.Lerp(a, back[i], t) };
                        clouds.Add((hem, CloudLip.WithA(0.18f)));
                        if (i % 13 < 9) rims.Add((hem, Glint));
                    }
                }

                for (int i = 0; i < 16 && !inked; i++)
                {
                    int seed = 2500 + 80 * bank + 4 * i;
                    float x = -16f + i * 2f;
                    float y = (bank == 0 ? 3.76f : 4.17f) + 0.35f * c.H(seed);
                    Wisp(x, y, 4.9f, 1.08f, bank == 0 ? CloudShade : CloudInk, seed + 1);
                    if (x < -4f || x >= 2f)
                        Wisp(x, y - 0.95f, 3f, 0.53f, CloudShade, seed + 2);
                }
                if (bank == 0)
                {
                    Wisp(-5.4f, 2.88f, 4.81f, 0.58f, CloudShade, 2951);
                    Wisp(-3.4f, 2.78f, 3.21f, 0.14f, CloudShade.WithA(0.78f), 2960);
                    Wisp(-1.2f, 2.71f, 0.83f, 0.06f, CloudShade.WithA(0.63f), 2961);
                    Wisp(-0.07f, 2.14f, 2.88f, 0.09f, CloudShade.WithA(0.7f), 2962);
                    Wisp(-3.9f, 2.41f, 3.05f, 0.21f, CloudShade.WithA(0.84f), 2952);
                    Wisp(-0.37f, 2.01f, 4.4f, 0.21f, CloudShade.WithA(0.91f), 2953);
                    Wisp(-3.9f, 1.91f, 3.6f, 0.15f, CloudShade.WithA(0.6f), 2954);
                }
                else
                {
                    Wisp(-5.2f, 3.22f, 4.41f, 0.87f, CloudInk, 2955);
                    Wisp(0.33f, 3.22f, 5.8f, 0.86f, CloudInk, 2956);
                    Wisp(0.57f, 2.74f, 3.95f, 0.32f, CloudShade, 2957);
                    Wisp(-4.87f, 2.44f, 3.21f, 0.32f, CloudInk, 2958);
                }
                int order = -29 + bank * 2;
                var silhouette = c.Multi(layer, "Crimson thunderheads", clouds, order);
                var light = c.Multi(layer, "Storm-lit wisps", rims, order + 1);
                light.transform.SetParent(silhouette.transform, false);
                thunder.Add(light, 0.52f);
                // They wander slowly on the wind and never by the same way.
                WispDrift.On(silhouette.transform, 0.34f + 0.16f * bank, 5 + bank);
            }
        }

        // Two terraces of houses follow the sides of the valley. Keep the lowest
        // roofs under the moon and let the keep rise above the eastern terrace.
        static void DrawTown(BackdropCanvas c)
        {
            const BackdropLayer layer = BackdropLayer.Far;
            float left = c.From(layer), right = c.To(layer);
            var peaks = Range(left, right, 1.02f, 0.4f, 0.097f, 24);
            for (int i = 1; i < peaks.Length - 1; i++)
                peaks[i].y += 0.27f * Mathf.Clamp01(Mathf.Abs(peaks[i].x) / 2.5f) + 0.24f * Mathf.PerlinNoise(1.7f * peaks[i].x, 5.3f) + c.H(15000 + i) * 0.095f;
            c.Poly(layer, "Distant peaks", peaks, KMath.Hex("#793A50"));
            c.Poly(layer, "Ridge", Range(left, right, 0.91f, 0.54f, 0.22f, 47), Ridge, 1);
            var roofs = new List<(Vector2[], Color)>();

            void House(float x, float y, float w, int floors, Color wall, Color tile, int seed)
            {
                float step = w * 0.53f;
                for (int level = 0; level < floors; level++, y += step, w *= 0.81f)
                {
                    Vector2 P(float dx, float dy) => new(x + dx * w, y + dy * w);
                    if (level == 0)
                    {
                        // The retaining wall widens at its foot and disappears into the river mist.
                        roofs.Add((new[] { P(-0.7f, -0.43f), P(0.7f, -0.43f), new Vector2(x + 1.24f * w, 0f),
                            new Vector2(x - 1.24f * w, 0f) }, Color.Lerp(wall, tile, 0.48f)));
                    }
                    roofs.Add((Rect(x - 0.66f * w, y - step, x + 0.66f * w, y), wall));
                    roofs.Add((new[] { P(-0.66f, 0f), P(0.66f, 0f), P(0.66f, -0.28f), P(-0.66f, -0.12f) }, tile));
                    roofs.Add((new[] { P(-1f, 0.16f), P(-0.78f, 0.04f), P(-0.55f, 0.13f), P(-0.3f, 0.32f),
                        P(0.3f, 0.32f), P(0.55f, 0.13f), P(0.78f, 0.04f), P(1f, 0.16f),
                        P(0.8f, -0.075f), P(-0.8f, -0.075f) }, tile));
                    roofs.Add((Line(P(-0.36f, 0.34f), P(0.36f, 0.34f), 0.065f * w), tile));
                    float side = x > 0 ? -1f : 1f;
                    roofs.Add((Line(P(side * 0.33f, 0.32f), P(side * 0.6f, 0.12f), 0.024f * w), CliffLit));
                    roofs.Add((Line(P(-0.78f, 0.005f), P(0.76f, 0.005f), 0.023f * w), CliffLit));
                    for (int sidePost = -1; sidePost <= 1; sidePost += 2)
                    {
                        roofs.Add((Line(P(sidePost * 0.57f, -0.04f), P(sidePost * 0.57f, -0.53f), w * 0.046f), tile));
                        roofs.Add((Line(P(sidePost * 0.29f, 0.34f), P(sidePost * 0.36f, 0.42f), w * 0.04f), tile));
                    }
                    roofs.Add((Line(P(-0.72f, -0.38f), P(0.72f, -0.38f), 0.048f * w), tile));
                    for (int j = -2; j <= 2; j++)
                    {
                        float light = c.H(seed + level * 5 + j);
                        if (light < 0.44f) continue;
                        Vector2 p = P(j * 0.2f, -0.25f);
                        roofs.Add((Rect(p.x - w * 0.036f, p.y - w * 0.05f, p.x + w * 0.036f, p.y + w * 0.05f),
                            FortressLight.WithA(light * 0.82f)));
                        if (light > 0.84f) roofs.Add((Ellipse(p, w * 0.11f, w * 0.09f), RedGlow.WithA(0.08f)));
                    }
                }
            }

            for (int row = 0; row < 2; row++)
            {
                float x = left;
                for (int i = 0; x < right; i++)
                {
                    int seed = 10000 + row * 2000 + i * 23;
                    float w = (row == 0 ? 0.19f : 0.36f) + 0.16f * c.H(seed);
                    float hill = Mathf.SmoothStep(0f, 0.59f, Mathf.Abs(x) / 3.6f);
                    float y = (row == 0 ? 1.22f : 0.86f) + hill + c.H(seed + 1) * 0.28f;
                    int floors = (row == 1 && hill > 0.24f) || c.H(seed + 2) > 0.65f ? 2 : 1;
                    House(x, y - (floors - 1) * w * 0.4f, w, floors, row == 0 ? Ridge : Cliff,
                        row == 0 ? Cliff : Fortress, seed + 6);
                    x += w * (1.3f + 0.45f * c.H(seed + 3));
                }
                if (row == 0)
                {
                    House(3.36f, 1.36f, 0.82f, 4, Cliff, Fortress, 14020);
                    roofs.Add((Line(new(3.36f, 2.76f), new(3.36f, 3.05f), 0.025f), Fortress));
                    c.Multi(layer, "Fortress", roofs, 2);
                    roofs.Clear();
                }
            }
            c.Multi(layer, "Hillside houses", roofs, 3);

            var fog = new List<(Vector2[], Color)>();
            for (int i = 0; i < 36; i++)
            {
                float x = Mathf.Lerp(left, right, i / 35f);
                fog.Add((CloudBank(new Vector2(x, 0.72f + c.H(16000 + i) * 0.42f), 1.48f, 0.16f, i), Mist.WithA(0.11f)));
            }
            c.Multi(layer, "River fog", fog, 4);
            c.Band(layer, "Valley haze", left, right, 0.35f, 1.82f, Mist.WithA(0.76f), Mist.WithA(0f), 5);
        }

        // The old approach crosses the far side of the gorge. Each arch shrinks as it
        // recedes towards the keep, with the storm visible through the openings.
        static void GorgeViaduct(List<(Vector2[], Color)> spans)
        {
            float x = -7.8f, scale = 1f;
            var stone = Color.Lerp(Cliff, Mist, 0.42f);
            var coping = Color.Lerp(stone, ParapetLit, 0.34f);
            for (int i = 0; i < 8; i++)
            {
                float width = 2.16f * scale, nextScale = scale * 0.88f;
                float top = 0.55f + 0.68f * scale, nextTop = 0.55f + 0.68f * nextScale;
                float DeckY(float px) => Mathf.Lerp(top, nextTop, (px - x) / width);
                Vector2 Soffit(int step)
                {
                    float angle = Mathf.PI * step / 12f;
                    return new Vector2(x + width * (0.5f - 0.42f * Mathf.Cos(angle)),
                        top - scale * (0.57f - 0.4f * Mathf.Sin(angle)));
                }
                for (int k = 0; k < 12; k++)
                {
                    var a = Soffit(k);
                    var b = Soffit(k + 1);
                    spans.Add((new[] { a, b, new Vector2(b.x, DeckY(b.x)), new Vector2(a.x, DeckY(a.x)) }, stone));
                    spans.Add((Line(a, b, 0.024f * scale), CliffLit));
                }
                spans.Add((Rect(x, -0.2f, Soffit(0).x, top), stone));
                spans.Add((Rect(Soffit(12).x, -0.2f, x + width, nextTop), stone));
                spans.Add((Line(new(x, top), new(x + width, nextTop), 0.035f * scale), coping));
                x += width;
                scale = nextScale;
            }
        }
    }
}
