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
    /// splashes on the deck and rings the puddles. Palette: Raikon's red over storm black, the Order's slate in the stone.
    /// </summary>
    public sealed class GateBridgeBackdrop : ILocationPainter
    {
        public static readonly GateBridgeBackdrop Instance = new();

        public string Name => "GateBridge";

        /// <summary>The height of the parapet's lip (metres): the strikes' feet hide behind it.</summary>
        public const float ParapetY = 0.85f;

        /// <summary>How far past the span's right end the gates' middle stands (metres): the arena's wall is just in front of them.</summary>
        public const float GateInset = 0.7f;

        static readonly Color SkyTop = KMath.Hex("#080405"), SkyHigh = KMath.Hex("#12070A"), SkyMid = KMath.Hex("#22090E"),
            SkyLow = KMath.Hex("#3A1216"), Horizon = KMath.Hex("#52191B"),
            CloudLow = KMath.Hex("#170A0D"), RedGlow = KMath.Hex("#B3382E"),
            Ridge = KMath.Hex("#140A0C"), Fortress = KMath.Hex("#0E0709"), FortressLight = KMath.Hex("#D2483C"),
            Cliff = KMath.Hex("#1C1115"), CliffLit = KMath.Hex("#3A2226"), Mist = KMath.Hex("#4A2A2E"),
            Archive = KMath.Hex("#120B0E"), ArchiveLight = KMath.Hex("#C9A45C"),
            Deck = KMath.Hex("#231C1F"), DeckTop = KMath.Hex("#463B40"), Slab = KMath.Hex("#1A1417"), Puddle = KMath.Hex("#5A4A50"), Glint = KMath.Hex("#E0868A"),
            Parapet = KMath.Hex("#33292D"), ParapetLit = KMath.Hex("#5C4C52"), Post = KMath.Hex("#2A2125"),
            Front = KMath.Hex("#0A0607"), RainC = KMath.Hex("#C7B9BE"),
            CloudCeiling = KMath.Hex("#0B0507"), CloudCeilingBack = KMath.Hex("#140A0C"), CloudLit = KMath.Hex("#8A3436"), LowCloudLit = KMath.Hex("#6E2A2E"),
            SkyFlashLow = KMath.Hex("#C25A5C"), SkyFlashHigh = KMath.Hex("#5C2638"), BoltCore = KMath.Hex("#FFE9E6"), BoltGlow = KMath.Hex("#FF4D45"),
            Spray = KMath.Hex("#D9CDD1");

        /// <summary>The storm clouds' base (far-weather metres): the bolts drop out of it.</summary>
        public const float CloudBaseY = 3.15f;

        public void Paint(BackdropCanvas c)
        {
            // ---- sky: storm black over a red horizon ----
            c.Sky(new[] { -6f, -0.2f, 0.8f, 2f, 3.4f, 5.2f, 14f }, new[] { Horizon, Horizon, SkyLow, SkyMid, SkyHigh, SkyTop, SkyTop });

            // ---- far weather: low cloud and a red glow low down, kept under Raikon's storm bank (it draws at -2978 and up) ----
            const BackdropLayer FW = BackdropLayer.FarWeather;
            var low = new List<(Vector2[], Color)>();
            for (int i = 0; i < 10; i++)
                low.Add((Ellipse(new Vector2(Mathf.Lerp(-18f, 18f, c.H(10 + i)), 0.9f + c.H(20 + i) * 1.6f), 3f + c.H(30 + i) * 3f, 0.25f + 0.2f * c.H(40 + i), 24), CloudLow.WithA(0.85f)));
            c.Multi(FW, "LowCloud", low, -30);
            var lowLit = new List<(Vector2[], Color)>();
            foreach (var (pts, _) in low) lowLit.Add((pts, LowCloudLit));
            var lowCloudLit = c.Multi(FW, "LowCloudLit", lowLit, -29);
            c.Glow(FW, "RedHorizon", new Vector2(0f, 0.4f), 6f, RedGlow.WithA(0.22f), 3f, 0.35f, -28);

            // ---- the storm's ceiling: a low ragged cloud base across the top of the sky, its underside lit by every strike ----
            var ceiling = new List<Vector2> { new(-24f, 12f) };
            var back = new List<Vector2> { new(-24f, 12f) };
            var lit = new List<CombineInstance>();
            int k = 0;
            for (float x = -24f; x <= 24.01f; x += 0.7f, k++)
            {
                float y = CloudBaseY + 0.22f * c.H(900 + k) + 0.12f * Mathf.Sin(x * 0.9f + 1.3f);
                ceiling.Add(new Vector2(x, y));
                back.Add(new Vector2(x + 0.35f, y - 0.16f - 0.12f * c.H(950 + k)));
                if (k % 2 == 0) lit.Add(new CombineInstance { mesh = MeshKit.Disc(new Vector2(x, y + 0.12f), 1f, CloudLit, CloudLit.WithA(0f), 24, 1.1f + 0.5f * c.H(980 + k), 0.32f) });
            }
            ceiling.Add(new Vector2(24f, 12f));
            back.Add(new Vector2(24.35f, 12f));
            c.Poly(FW, "CloudCeilingBack", back.ToArray(), CloudCeilingBack, -37);
            c.Poly(FW, "CloudCeiling", ceiling.ToArray(), CloudCeiling, -36);
            // the cloud base lit from below: soft glows along it, not a lit slab
            var litMesh = new Mesh { name = "CloudCeilingLit" };
            litMesh.CombineMeshes(lit.ToArray(), true, false);
            foreach (var ci in lit) { if (Application.isPlaying) Object.Destroy(ci.mesh); else Object.DestroyImmediate(ci.mesh); }
            var cloudLit = MeshKit.MakeRenderer("CloudCeilingLit", c.Layer(FW), litMesh, MeshKit.Additive, BackdropCanvas.OrderOf(FW) - 35);
            var skyFlash = c.Band(BackdropLayer.Sky, "SkyFlash", -30f, 30f, -6f, 14f, SkyFlashLow, SkyFlashHigh, 1);
            // the bolts' feet sit low, so the far ridge, the fortress and the parapet hide them however high the camera frames the fight
            var thunder = ThunderFx.Make(c.Layer(FW), -6f, 6f, CloudBaseY, -0.6f, 0f, BoltCore, BoltGlow, BackdropCanvas.OrderOf(FW) - 32, c.Seed);
            thunder.Add(skyFlash, 0.3f);
            thunder.Add(cloudLit, 0.9f);
            thunder.Add(lowCloudLit, 0.35f);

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
            }
            c.Multi(F, "Fortress", fort, 1);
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
            float ax = c.SpanStart * (1f - BackdropCanvas.FactorOf(M)) - 4.5f;       // to the left, where Kage came from
            var arch = new List<(Vector2[], Color)>
            {
                (Rect(ax - 2.2f, -1f, ax + 1.8f, 1.9f), Archive),
                (new[] { new Vector2(ax - 2.4f, 1.9f), new Vector2(ax + 2f, 1.9f), new Vector2(ax + 1.4f, 2.25f), new Vector2(ax + 0.3f, 2.05f), new Vector2(ax - 0.4f, 2.4f), new Vector2(ax - 1.6f, 2.1f) }, Archive),
                (Rect(ax + 0.9f, 1.9f, ax + 1.25f, 2.8f), Archive),
            };
            for (int i = 0; i < 4; i++) arch.Add((Rect(ax - 1.8f + i * 0.9f, 1.1f, ax - 1.72f + i * 0.9f, 1.22f), (i % 2 == 0 ? ArchiveLight.WithA(0.65f) : Archive)));
            c.Multi(M, "Archive", arch, 2);
            c.Band(M, "GorgeMist", c.From(M), c.To(M), -0.4f, 0.9f, Mist.WithA(0.55f), Mist.WithA(0f), 3);

            // ---- floor: the wet stone deck, its slabs and puddles; the puddles flash with every strike ----
            const BackdropLayer FL = BackdropLayer.Floor;
            float x0 = c.SpanStart - 25f, x1 = c.SpanEnd + 25f;
            c.Band(FL, "Deck", x0, x1, -9f, 0f, Deck, DeckTop);
            var slabs = new List<(Vector2[], Color)> { (Rect(x0, -0.02f, x1, 0.02f), ParapetLit) };
            for (float x = x0; x < x1; x += 1.2f) slabs.Add((Line(new Vector2(x, -0.02f), new Vector2(x * 1.03f - 0.3f, -1.4f), 0.02f), Slab));
            for (int r = 0; r < 4; r++) slabs.Add((Rect(x0, -0.28f - r * 0.32f, x1, -0.26f - r * 0.32f), Slab));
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
                glints.Add((e, Glint));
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
            for (float x = px0; x < px1; x += 2.1f)
            {
                wall.Add((Rect(x - 0.14f, 0f, x + 0.14f, ParapetY + 0.3f), Post));
                wall.Add((Rect(x - 0.18f, ParapetY + 0.28f, x + 0.18f, ParapetY + 0.36f), ParapetLit));
            }
            for (float x = px0; x < px1; x += 0.7f) wall.Add((Rect(x, 0.1f, x + 0.02f, ParapetY - 0.1f), Slab));       // the stones' joints
            c.Multi(N, "Parapet", wall);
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
    }
}
