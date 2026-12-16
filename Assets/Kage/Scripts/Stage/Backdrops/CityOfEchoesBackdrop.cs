using System.Collections.Generic;
using UnityEngine;
using static Kage.Silhouettes;

namespace Kage
{
    /// <summary>
    /// The City of Echoes (SAN-156; after the JS <c>echoes</c> environment): a district rebuilt from stored memories. Rooftop city layers
    /// under a violet-sepia memory wash (violet over the night, warmer sepia low by the road), a pale violet moon and scattered stars,
    /// ghost buildings half-loading in dashed violet outline over the skyline, ruled memory tiles along the street (some lit as if still
    /// being written), road props (remembered echo houses with alternate and unfinished variants, unison-swinging lantern posts, fixed-text
    /// signs and the roadside bridge shrine), and pale violet memory flecks drifting upward.
    /// </summary>
    public sealed class CityOfEchoesBackdrop : ILocationPainter
    {
        public static readonly CityOfEchoesBackdrop Instance = new();

        public string Name => "CityOfEchoes";

        /// <summary>Pitch between memory tiles on the street (metres; JS 160 px / 115).</summary>
        public const float TilePitch = 160f / 115f;

        static readonly Color SkyTop = KMath.Hex("#0E0C1B"), SkyHigh = KMath.Hex("#241E3D"), SkyMid = KMath.Hex("#403564"),
            SkyLow = KMath.Hex("#665586"), Horizon = KMath.Hex("#937F8D"), SepiaHorizon = KMath.Hex("#AE9888"),
            Star = KMath.Hex("#E6E0F5"), Moon = KMath.Hex("#D5CBFF"), MoonCrater = KMath.Hex("#A596D4"), MoonHalo = KMath.Hex("#B9A8FF"),
            CloudDark = KMath.Hex("#1A162C"), CloudMid = KMath.Hex("#2C2546"),
            FarBuilding = KMath.Hex("#251F38"), FarPagoda = KMath.Hex("#2F2846"), FarWindow = KMath.Hex("#C9A45C"),
            GhostOutline = KMath.Hex("#B9A8FF"), GhostSheen = KMath.Hex("#6E5BC2"),
            MidRoof = KMath.Hex("#1B172A"), MidRoofLit = KMath.Hex("#2A243E"), RoofRib = KMath.Hex("#7D7392"),
            Wire = KMath.Hex("#473E54"), StringLantern = KMath.Hex("#C95248"), StringLanternGlow = KMath.Hex("#E06D58"),
            WashViolet = KMath.Hex("#4A3B86"), WashSepia = KMath.Hex("#C8B48C"),
            RoadDark = KMath.Hex("#0E0C14"), RoadTop = KMath.Hex("#2E283D"), RoadJoint = KMath.Hex("#171422"), RoadEdge = KMath.Hex("#645873"),
            TileBase = KMath.Hex("#B9A8FF"), TileLit = KMath.Hex("#D1C6FF"),
            Front = KMath.Hex("#0D0B14"),
            FleckLight = KMath.Hex("#D6CCFF"), FleckViolet = KMath.Hex("#B9A8FF");

        /// <summary>
        /// Builds the City of Echoes backdrop over <paramref name="spanStart"/>..<paramref name="spanEnd"/> with an explicit set of road props.
        /// </summary>
        public static Transform Build(Transform root, CameraRig cam, float spanStart, float spanEnd, IReadOnlyList<CityOfEchoesProp> roadProps)
        {
            var top = new GameObject("Backdrop_" + Instance.Name).transform;
            top.SetParent(root, false);
            int seed = 17;
            foreach (char ch in Instance.Name) seed = (seed * 31 + ch) & 0x7fff;
            Instance.Paint(new BackdropCanvas(top, cam, spanStart, spanEnd, seed), roadProps);
            return top;
        }

        public void Paint(BackdropCanvas c) => Paint(c, null);

        public void Paint(BackdropCanvas c, IReadOnlyList<CityOfEchoesProp> explicitProps)
        {
            bool arena = c.SpanEnd - c.SpanStart < 20f;
            var pulse = EchoPulseFx.Make(c.Root, "CityPulse");

            Night(c, new Vector2(2.7f, 2.95f));
            Rooftops(c, pulse);
            Street(c, pulse);

            // ---- near: road props (echo houses, lantern posts, fixed-text signs, bridge shrine) ----
            const BackdropLayer N = BackdropLayer.Near;
            var nearLayer = c.Layer(N);
            int nearOrder = BackdropCanvas.OrderOf(N);
            var roadProps = explicitProps ?? DefaultRoadProps(c.SpanStart, c.SpanEnd, arena);
            CityOfEchoesProps.PlaceAll(nearLayer, roadProps, nearOrder);

            WeatherFx.Flecks(c.Layer(BackdropLayer.Particles), 52, FleckLight.WithA(0.75f), FleckViolet.WithA(0.60f),
                BackdropCanvas.OrderOf(BackdropLayer.Particles), c.Seed);
        }

        static void Night(BackdropCanvas c, Vector2 moonPos)
        {
            // ---- sky: deep night-indigo stepping down to dusky violet and a warm sepia-lavender horizon ----
            c.Sky(new[] { -6f, -0.3f, 0.55f, 1.55f, 2.85f, 4.6f, 14f },
                new[] { SepiaHorizon, Horizon, SkyLow, SkyMid, SkyHigh, SkyTop, SkyTop });

            // ---- far weather: stars, pale violet moon with halo, and dark night clouds ----
            const BackdropLayer FW = BackdropLayer.FarWeather;
            var stars = new List<(Vector2[], Color)>();
            for (int i = 0; i < 64; i++)
            {
                float sx = Mathf.Lerp(-16f, 16f, c.H(10 + i));
                float sy = 1.9f + c.H(80 + i) * 3.6f;
                float r = 0.015f + 0.016f * c.H(150 + i);
                stars.Add((Rect(sx - r, sy - r, sx + r, sy + r), Star.WithA(0.25f + 0.45f * c.H(220 + i))));
            }
            c.Multi(FW, "Stars", stars);

            c.Glow(FW, "MoonHaloOuter", moonPos, 3.1f, MoonHalo.WithA(0.11f), 1.2f, 1.05f, 1);
            c.Glow(FW, "MoonHalo", moonPos, 1.55f, MoonHalo.WithA(0.24f), 1.1f, 1.05f, 2);
            c.Poly(FW, "Moon", Ellipse(moonPos, 0.58f, 0.58f, 40), Moon, 3);
            var craters = new List<(Vector2[], Color)>
            {
                (Ellipse(moonPos + new Vector2(-0.18f, 0.12f), 0.12f, 0.10f, 16), MoonCrater.WithA(0.32f)),
                (Ellipse(moonPos + new Vector2(0.18f, -0.14f), 0.08f, 0.07f, 14), MoonCrater.WithA(0.28f)),
                (Ellipse(moonPos + new Vector2(0.06f, 0.22f), 0.06f, 0.05f, 12), MoonCrater.WithA(0.22f)),
            };
            c.Multi(FW, "MoonCraters", craters, 4);

            var clouds = new List<(Vector2[], Color)>();
            for (int i = 0; i < 10; i++)
            {
                float cx = Mathf.Lerp(-18f, 18f, c.H(300 + i));
                float cy = 1.8f + c.H(320 + i) * 2.9f;
                float w = 2.4f + c.H(340 + i) * 3.4f;
                clouds.Add((CloudBank(new Vector2(cx, cy), w, 0.24f + 0.16f * c.H(360 + i), i + 71),
                    (i % 2 == 0 ? CloudDark : CloudMid).WithA(0.72f)));
            }
            c.Multi(FW, "NightClouds", clouds, 5);
        }

        static void Rooftops(BackdropCanvas c, EchoPulseFx pulse)
        {
            // ---- far: distant rooftop skyline with pagodas, amber lights, and dashed ghost buildings ----
            const BackdropLayer F = BackdropLayer.Far;
            var skyline = new List<(Vector2[], Color)>();
            var farWins = new List<(Vector2[], Color)>();
            int n = 0;
            for (float x = c.From(F); x < c.To(F); n++)
            {
                float bw = 0.65f + c.H(400 + n) * 1.15f;
                float bh = 0.85f + c.H(440 + n) * 1.55f;
                bool pagoda = c.H(480 + n) < 0.42f;
                Color col = pagoda ? FarPagoda : FarBuilding;
                skyline.Add((Rect(x, -2.5f, x + bw, bh), col));
                if (pagoda)
                {
                    for (int t = 0; t < 3; t++)
                    {
                        float ty = bh + t * 0.26f;
                        float ww = bw + 0.34f - t * 0.16f;
                        float mid = x + bw * 0.5f;
                        skyline.Add((new[]
                        {
                            new Vector2(mid - ww * 0.5f - 0.10f, ty + 0.02f),
                            new Vector2(mid, ty + 0.20f),
                            new Vector2(mid + ww * 0.5f + 0.10f, ty + 0.02f),
                            new Vector2(mid + ww * 0.5f - 0.06f, ty - 0.04f),
                            new Vector2(mid - ww * 0.5f + 0.06f, ty - 0.04f),
                        }, col));
                        if (t < 2) skyline.Add((Rect(mid - ww * 0.32f, ty, mid + ww * 0.32f, ty + 0.26f), col));
                    }
                }
                for (int k = 0; k < 5; k++)
                {
                    if (c.H(520 + n * 7 + k) < 0.34f)
                    {
                        float wx = x + 0.10f + c.H(580 + n * 7 + k) * Mathf.Max(0.1f, bw - 0.24f);
                        float wy = 0.35f + c.H(640 + n * 7 + k) * Mathf.Max(0.2f, bh - 0.5f);
                        farWins.Add((Rect(wx, wy, wx + 0.045f, wy + 0.065f), FarWindow.WithA(0.32f + 0.45f * c.H(700 + n * 5 + k))));
                    }
                }
                x += bw + 0.10f + c.H(760 + n) * 0.35f;
            }
            c.Multi(F, "Skyline", skyline);
            c.Multi(F, "SkylineLights", farWins, 1);

            // Ghost buildings: dashed violet outlines of a skyline that keeps half-loading in and out.
            var ghostsA = new List<(Vector2[], Color)>();
            var ghostsB = new List<(Vector2[], Color)>();
            n = 0;
            for (float x = c.From(F) + 0.6f; x < c.To(F); n++)
            {
                float gw = 0.85f + c.H(800 + n) * 1.15f;
                float gh = 1.35f + c.H(840 + n) * 1.65f;
                bool tiers = c.H(880 + n) < 0.55f;
                var bucket = (n % 2 == 0) ? ghostsA : ghostsB;
                AddGhostBuilding(bucket, x, 0.25f, gw, gh, tiers);
                x += gw + 1.1f + c.H(920 + n) * 1.5f;
            }
            var gMrA = c.Multi(F, "GhostBuildingsA", ghostsA, 3);
            var gMrB = c.Multi(F, "GhostBuildingsB", ghostsB, 4);
            pulse.AddWave(gMrA, 0.48f, 0.95f, 0.7f, 0.5f);
            pulse.AddWave(gMrB, 0.42f, 0.92f, 0.7f, 2.8f);
            c.Band(F, "FarVioletHaze", c.From(F), c.To(F), -0.3f, 1.3f, WashViolet.WithA(0.32f), WashViolet.WithA(0f), 5);

            // ---- mid: sweeping Japanese rooftops, swaying lantern strings, mid ghost outlines, and the violet-sepia wash ----
            const BackdropLayer M = BackdropLayer.Mid;
            var roofs = new List<(Vector2[], Color)>();
            var ribs = new List<(Vector2[], Color)>();
            var peaks = new List<Vector2>();
            n = 0;
            for (float x = c.From(M) - 0.5f; x < c.To(M) + 0.5f; n++)
            {
                float rw = 1.85f + c.H(1000 + n) * 1.85f;
                float top = 0.85f + c.H(1040 + n) * 0.55f;
                float ridge = top + 0.32f + c.H(1080 + n) * 0.14f;
                Color rc = (n % 2 == 0) ? MidRoof : MidRoofLit;
                roofs.Add((new[]
                {
                    new Vector2(x - 0.28f, -2.5f),
                    new Vector2(x + rw + 0.28f, -2.5f),
                    new Vector2(x + rw + 0.28f, top),
                    new Vector2(x + rw * 0.68f, ridge),
                    new Vector2(x + rw * 0.32f, ridge),
                    new Vector2(x - 0.28f, top),
                }, rc));
                roofs.Add((Rect(x + rw * 0.30f, ridge - 0.03f, x + rw * 0.70f, ridge + 0.04f), MidRoofLit));
                for (float kx = x + 0.12f; kx < x + rw - 0.10f; kx += 0.16f)
                    ribs.Add((Line(new Vector2(kx, top + 0.24f), new Vector2(kx - 0.08f, top - 0.12f), 0.014f), RoofRib.WithA(0.18f)));
                peaks.Add(new Vector2(x + rw * 0.5f, ridge + 0.38f));
                x += rw + 0.55f + c.H(1120 + n) * 0.75f;
            }
            c.Ink(M, "Rooftops", roofs);
            c.Multi(M, "RooftopTiles", ribs, 1);

            // Mid-distance ghost outlines rising behind the rooftops so the memory skyline reads at game scale too.
            var midGhosts = new List<(Vector2[], Color)>();
            n = 0;
            for (float x = c.From(M) + 1.2f; x < c.To(M); n++)
            {
                float gw = 1.0f + c.H(1160 + n) * 1.1f;
                float gh = 1.2f + c.H(1200 + n) * 1.1f;
                AddGhostBuilding(midGhosts, x, 0.75f, gw, gh, c.H(1240 + n) < 0.5f);
                x += gw + 3.2f + c.H(1280 + n) * 2.4f;
            }
            var midGhostMr = c.Multi(M, "GhostBuildingsMid", midGhosts, 2);
            pulse.AddWave(midGhostMr, 0.38f, 0.85f, 0.85f, 1.6f);

            // Hanging lantern strings draped between mid-rooftop peaks (from JS rooftops.back).
            var wires = new List<(Vector2[], Color)>();
            var strLanterns = new List<(Vector2[], Color)>();
            for (int i = 0; i < peaks.Count - 1; i++)
            {
                var a = peaks[i];
                var b = peaks[i + 1];
                if (b.x - a.x > 5.5f) continue;
                const int segs = 6;
                for (int s = 0; s < segs; s++)
                {
                    float u0 = s / (float)segs, u1 = (s + 1) / (float)segs;
                    Vector2 p0 = Vector2.Lerp(a, b, u0) + Vector2.down * (Mathf.Sin(u0 * Mathf.PI) * 0.34f);
                    Vector2 p1 = Vector2.Lerp(a, b, u1) + Vector2.down * (Mathf.Sin(u1 * Mathf.PI) * 0.34f);
                    wires.Add((Line(p0, p1, 0.014f), Wire.WithA(0.75f)));
                    if (s == 2 || s == 4)
                    {
                        var lp = p0 + Vector2.down * 0.09f;
                        strLanterns.Add((Ellipse(lp, 0.055f, 0.085f, 10), StringLantern));
                        strLanterns.Add((Rect(lp.x - 0.04f, lp.y + 0.075f, lp.x + 0.04f, lp.y + 0.095f), MidRoof));
                        strLanterns.Add((Rect(lp.x - 0.04f, lp.y - 0.095f, lp.x + 0.04f, lp.y - 0.075f), MidRoof));
                        if (i % 2 == 0) c.Glow(M, "StrGlow_" + i + "_" + s, lp, 0.28f, StringLanternGlow.WithA(0.24f), 1f, 1f, 3);
                    }
                }
            }
            c.Multi(M, "LanternWires", wires, 3);
            c.Multi(M, "StringLanterns", strLanterns, 4);

            // The violet-sepia memory wash over the rooftop layers (behind the floor, road props and fighters).
            c.Band(M, "MemoryWashViolet", c.From(M) - 4f, c.To(M) + 4f, -2.5f, 9f, WashViolet.WithA(0.20f), WashViolet.WithA(0.18f), 25);
            c.Band(M, "MemoryWashSepia", c.From(M) - 4f, c.To(M) + 4f, -0.35f, 2.6f, WashSepia.WithA(0.18f), WashSepia.WithA(0f), 26);
        }

        internal static void Street(BackdropCanvas c, EchoPulseFx pulse, bool rose = false)
        {
            // The moonlight changes in Akari's court, including the light on the paving.
            Color road = rose ? KMath.Hex("#591832") : RoadTop;
            Color joint = rose ? KMath.Hex("#300b20") : RoadJoint;
            Color edge = rose ? KMath.Hex("#d45179") : RoadEdge;
            Color tile = rose ? KMath.Hex("#ff95b2") : TileBase;
            Color lit = rose ? KMath.Hex("#ffcad7") : TileLit;
            const BackdropLayer FL = BackdropLayer.Floor;
            float x0 = c.SpanStart - 25f, x1 = c.SpanEnd + 25f;
            c.Band(FL, "Road", x0, x1, -9f, 0f, rose ? joint : RoadDark, road);
            var pavers = SceneryInk.Pavers(c, x0, x1, 0.72f, road, joint);
            pavers.Add((Rect(x0, -0.018f, x1, 0.015f), edge));
            c.Multi(FL, "Pavers", pavers, 1);

            // Faint memory tiles ruled along the road, some periodically lit as if still being written.
            var tilesBase = new List<(Vector2[], Color)>();
            var tilesLitA = new List<(Vector2[], Color)>();
            var tilesLitB = new List<(Vector2[], Color)>();
            int ti = 0;
            for (float tx = Mathf.Floor(x0 / TilePitch) * TilePitch; tx < x1; tx += TilePitch, ti++)
            {
                var tileRect = Rect(tx + 0.04f, -0.105f, tx + TilePitch - 0.05f, -0.025f);
                tilesBase.Add((tileRect, tile.WithA(0.10f)));
                tilesBase.Add((Rect(tx + 0.04f, -0.032f, tx + TilePitch - 0.05f, -0.022f), tile.WithA(0.22f)));
                int mod = ((ti % 7) + 7) % 7;
                if (mod == 1 || mod == 4) tilesLitA.Add((tileRect, lit.WithA(0.32f)));
                else if (mod == 3 || mod == 6) tilesLitB.Add((tileRect, lit.WithA(0.30f)));
            }
            c.Multi(FL, "MemoryTiles", tilesBase, 2);
            var litMrA = c.Multi(FL, "MemoryTilesLitA", tilesLitA, 3);
            var litMrB = c.Multi(FL, "MemoryTilesLitB", tilesLitB, 4);
            pulse.AddWave(litMrA, 0.15f, 1f, 1.3f, 0.9f);
            pulse.AddWave(litMrB, 0.15f, 1f, 1.3f, 3.6f);

            // ---- foreground: sparse low dark stone ridges along the bottom edge (below fighters' feet) ----
            const BackdropLayer FG = BackdropLayer.Foreground;
            var front = new List<(Vector2[], Color)>();
            int n = 0;
            for (float x = c.From(FG) - 4f; x < c.To(FG) + 8f; x += 11.5f + c.H(1400 + n) * 4.5f, n++)
            {
                front.Add((Tufts(x, x + 2.4f + c.H(1440 + n) * 1.4f, -0.82f, 0.20f, 71 + n, 0.14f), (rose ? joint : Front).WithA(0.88f)));
            }
            c.Multi(FG, "ForegroundEaves", front);
        }

        static void AddGhostBuilding(List<(Vector2[], Color)> into, float x, float baseY, float w, float h, bool pagodaTiers)
        {
            into.Add((Rect(x, baseY, x + w, baseY + h), GhostSheen.WithA(0.08f)));
            CityOfEchoesProps.AddDashedRect(into, x, baseY, x + w, baseY + h, 0.15f, 0.10f, 0.022f, GhostOutline.WithA(0.58f));
            if (!pagodaTiers) return;
            for (int k = 0; k < 3; k++)
            {
                float ty = baseY + h + k * 0.24f;
                float inset = k * 0.08f;
                var a = new Vector2(x - 0.12f + inset, ty);
                var peak = new Vector2(x + w * 0.5f, ty + 0.18f);
                var b = new Vector2(x + w + 0.12f - inset, ty);
                CityOfEchoesProps.AddDashedLine(into, a, peak, 0.13f, 0.08f, 0.02f, GhostOutline.WithA(0.54f));
                CityOfEchoesProps.AddDashedLine(into, peak, b, 0.13f, 0.08f, 0.02f, GhostOutline.WithA(0.54f));
            }
        }

        /// <summary>
        /// Default street prop layout when painted directly by <see cref="LocationBackdrop.Build"/> without an explicit list: frames an arena
        /// cleanly or populates a road with every City of Echoes prop kind.
        /// </summary>
        static List<CityOfEchoesProp> DefaultRoadProps(float spanStart, float spanEnd, bool arena)
        {
            var list = new List<CityOfEchoesProp>();
            if (arena)
            {
                list.Add(CityOfEchoesProp.House(-6.2f));
                list.Add(CityOfEchoesProp.LanternPost(-3.7f));
                list.Add(CityOfEchoesProp.Sign(-2.4f, "TACHIBANA TEA HOUSE"));
                list.Add(CityOfEchoesProp.BridgeShrine(2.8f));
                list.Add(CityOfEchoesProp.LanternPost(4.1f));
                list.Add(CityOfEchoesProp.House(6.6f, alt: true, unfinished: true));
                return list;
            }

            string[] signs =
            {
                "TACHIBANA TEA HOUSE",
                "LANTERNS \u00b7 REPAIRED",
                "HASHI BRIDGE \u2192 HOSHIMURA",
                "WARD 9 \u00b7 RESIDENTS ONLY",
            };

            int block = 0;
            for (float x = spanStart - 6f; x < spanEnd + 8f; x += 14.5f, block++)
            {
                bool unfinished = block % 3 == 2;
                list.Add(CityOfEchoesProp.House(x, alt: block % 2 == 1, unfinished: unfinished));
                list.Add(CityOfEchoesProp.Sign(x + 2.8f, signs[block % signs.Length]));
                list.Add(CityOfEchoesProp.LanternPost(x + 6.0f));
                if (block % 2 == 1) list.Add(CityOfEchoesProp.BridgeShrine(x + 7.4f));
                list.Add(CityOfEchoesProp.House(x + 9.8f, alt: block % 2 == 0, unfinished: block % 3 == 1));
                list.Add(CityOfEchoesProp.LanternPost(x + 12.6f));
            }
            return list;
        }
    }
}
