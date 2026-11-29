using System.Collections.Generic;
using UnityEngine;
using static Kage.Silhouettes;

namespace Kage
{
    /// <summary>
    /// Inside the Ruined Military Archive (SAN-147; screenplay Act I Scene 2): road 4 and Shiden's arena, where the evidence scene happens. A
    /// night interior: a broken ceiling whose holes show the storm sky, rain falling through them in columns onto puddles; tall archive
    /// shelves, some toppled, broken walls and heavy blast doors standing half open; gold emergency lamps (Takashi's colour) casting warm pools;
    /// files scattered on cracked tiles; and, between the first and second encounters, the cut stone pillar where Kage finds the crossed sword
    /// marks (the clue itself is SAN-150). Dust hangs in the lamplight. Palette: interior slate, black steel, and gold.
    /// </summary>
    public sealed class MilitaryArchiveBackdrop : ILocationPainter
    {
        public static readonly MilitaryArchiveBackdrop Instance = new();

        public string Name => "MilitaryArchive";

        /// <summary>
        /// Where the cut stone pillar stands on road 4 (metres): at the sword-marks clue of the stage table (SAN-137: past the last gate,
        /// outside every encounter), so the clue (SAN-150) is read at the pillar it is about. 41.3 m if the table has no such clue.
        /// </summary>
        public static float PillarX
        {
            get
            {
                var road = Rules.StretchData.FromId("act1.stretch4");
                if (road != null)
                    foreach (var clue in road.Clues)
                        if (clue.Kind == Rules.ClueKind.SwordMarks) return (float)clue.X;
                return 41.3f;
            }
        }

        /// <summary>The middles of the holes in the ceiling on road 4 (metres), where the rain comes through; the arena has its own two.</summary>
        public static readonly float[] RoadHoles = { 5f, 12.6f, 22.5f, 30.8f, 39.4f, 46.5f }, ArenaHoles = { -4.2f, 3.6f };

        /// <summary>The ceiling's underside (metres): above the fighters, at the top of a game-scale view.</summary>
        public const float CeilingY = 3.5f;

        static readonly Color SkyTop = KMath.Hex("#090B10"), SkyMid = KMath.Hex("#141821"), SkyLow = KMath.Hex("#1E212A"),
            Storm = KMath.Hex("#9A3A34"),
            Hall = KMath.Hex("#303242"), HallArch = KMath.Hex("#1F222E"), Fog = KMath.Hex("#3C4053"),
            Shelf = KMath.Hex("#393D4E"), ShelfEdge = KMath.Hex("#5B6074"), Box = KMath.Hex("#6A6669"), BoxPale = KMath.Hex("#9C9288"),
            Wall = KMath.Hex("#444550"), Door = KMath.Hex("#535968"), DoorEdge = KMath.Hex("#737D89"), Rivet = KMath.Hex("#4E5560"), Hazard = KMath.Hex("#B88A3E"),
            Ceiling = KMath.Hex("#222332"), Beam = KMath.Hex("#484756"),
            Gold = KMath.Hex("#E2B35A"), LampBox = KMath.Hex("#47414A"),
            Stone = KMath.Hex("#55575C"), StoneShade = KMath.Hex("#3C3E43"), Cut = KMath.Hex("#C9C6BE"),
            Tile = KMath.Hex("#1E2025"), TileTop = KMath.Hex("#565664"), Grout = KMath.Hex("#141519"), Crack = KMath.Hex("#0E0F12"), Puddle = KMath.Hex("#4A5260"),
            FileC = KMath.Hex("#A9A293"), Front = KMath.Hex("#08090B"), RainC = KMath.Hex("#A2ACBA"), Dust = KMath.Hex("#B9B2A2");

        public void Paint(BackdropCanvas c)
        {
            bool arena = c.SpanEnd - c.SpanStart < 20f;
            float[] holes = arena ? ArenaHoles : RoadHoles;
            float pillarX = PillarX;

            // ---- sky: the storm, seen only through the holes in the ceiling ----
            c.Sky(new[] { -6f, 0f, 2.5f, 5f, 14f }, new[] { SkyLow, SkyLow, SkyMid, SkyTop, SkyTop });
            const BackdropLayer FW = BackdropLayer.FarWeather;
            var cloud = new List<(Vector2[], Color)>();
            for (int i = 0; i < 10; i++) cloud.Add((Ellipse(new Vector2(Mathf.Lerp(-16f, 16f, c.H(10 + i)), 3.6f + c.H(20 + i) * 1.6f), 3f + c.H(30 + i) * 2f, 0.3f, 20), SkyMid.WithA(0.9f)));
            c.Multi(FW, "StormCloud", cloud);
            var storm = FlashFx.Make(c.Layer(FW), c.Seed, 4f, 9f);
            storm.Add(c.Glow(FW, "StormGlow", new Vector2(0f, 4.6f), 6f, Storm.WithA(0.35f), 2.2f, 0.5f, 1), 1f);

            // ---- far: the hall going back into the dark, arches and pillars in a fog ----
            const BackdropLayer F = BackdropLayer.Far;
            var hall = new List<(Vector2[], Color)> { (Rect(c.From(F), -3f, c.To(F), 3.8f), Hall) };      // up behind the ceiling: no sky under it
            for (float x = c.From(F); x < c.To(F); x += 2.2f)
            {
                hall.Add((Rect(x, -3f, x + 0.35f, 3.1f), HallArch));
                var arch = new List<Vector2> { new(x + 0.35f, 2.4f) };
                for (int k = 0; k <= 8; k++) { float u = k / 8f; arch.Add(new Vector2(x + 0.35f + u * 1.85f, 2.4f + Mathf.Sin(Mathf.PI * u) * 0.5f)); }
                arch.Add(new Vector2(x + 2.2f, 3.1f)); arch.Add(new Vector2(x + 0.35f, 3.1f));
                hall.Add((arch.ToArray(), HallArch));
            }
            c.Ink(F, "Hall", hall);
            c.Band(F, "Fog", c.From(F), c.To(F), -0.5f, 2.2f, Fog.WithA(0.6f), Fog.WithA(0f), 1);

            // ---- mid: tall shelves (some toppled), broken walls, blast doors half open ----
            const BackdropLayer M = BackdropLayer.Mid;
            var mid = new List<(Vector2[], Color)>();
            // Leave a sightline down a cross aisle, between the two banks of stacks.
            float aisleX = (c.SpanStart + c.SpanEnd) * 0.5f * (1f - BackdropCanvas.FactorOf(M)) + 0.25f;
            const float aisleHalf = 2.45f;
            int n = 0;
            for (float x = c.From(M); x < c.To(M); n++)
            {
                if (x < aisleX + aisleHalf && x + 3.2f > aisleX - aisleHalf)
                    x = aisleX + aisleHalf;
                float pick = c.H(100 + n);
                if (pick < 0.55f) { DrawShelf(mid, x, 2.6f + c.H(120 + n) * 0.5f, 1.3f, c.H(140 + n) < 0.25f, n, c); x += 1.6f; }
                else if (pick < 0.75f) { BlastDoors(mid, x, 2.5f, c.H(160 + n)); x += 3.2f; }
                else { BrokenWall(mid, x, 1.6f + c.H(180 + n), c.H(200 + n)); x += 2.2f; }
                x += 0.2f + c.H(220 + n) * 0.8f;
            }
            CrossAisle(mid, aisleX, aisleHalf);
            mid.Add((Rect(aisleX - 0.67f, 2.89f, aisleX + 0.67f, 3.16f), DoorEdge));
            mid.Add((Rect(aisleX - 0.64f, 2.92f, aisleX + 0.64f, 3.13f), Door));
            BackdropText.Write(c.Layer(M), "Archive aisle sign", "RECORDS", new(aisleX, 3.025f),
                0.135f, FileC, BackdropCanvas.OrderOf(M) + 2);
            c.Ink(M, "Stacks", mid);
            c.Band(M, "Gloom", c.From(M), c.To(M), -0.3f, 1.2f, Fog.WithA(0.35f), Fog.WithA(0f), 1);

            // ---- floor: cracked tiles, puddles under the holes ----
            const BackdropLayer FL = BackdropLayer.Floor;
            float x0 = c.SpanStart - 25f, x1 = c.SpanEnd + 25f;
            c.Band(FL, "Tiles", x0, x1, -9f, 0f, Tile, TileTop);
            var grout = SceneryInk.Pavers(c, x0, x1, 0.70f, TileTop, Grout);
            n = 0;
            for (float x = x0; x < x1; x += 2.4f + c.H(300 + n) * 3f, n++)
            {
                var a = new Vector2(x, -0.05f - c.H(320 + n) * 0.6f);
                grout.Add((Line(a, a + new Vector2(0.3f, -0.15f), 0.012f), Crack));
                grout.Add((Line(a + new Vector2(0.3f, -0.15f), a + new Vector2(0.5f, -0.05f), 0.01f), Crack));
            }
            foreach (float h in holes) grout.Add((Ellipse(new Vector2(h, -0.22f), 0.9f, 0.06f, 20), Puddle.WithA(0.6f)));
            c.Multi(FL, "Grout", grout, 1);

            // ---- near: the broken ceiling, lamps, scattered files, the cut pillar; rain falling through the holes ----
            const BackdropLayer N = BackdropLayer.Near;
            var ceil = new List<(Vector2[], Color)>();
            float cx0 = c.SpanStart - 14f, cx1 = c.SpanEnd + 14f;
            // the ceiling slab, broken open at each hole, its jagged edges hanging
            float from = cx0;
            var sorted = new List<float>(holes); sorted.Sort();
            foreach (float h in sorted)
            {
                float a = h - 0.75f, b = h + 0.75f;
                // Cool skylight fans out from the actual breach and dies away in the damp air.
                var shaft = new Vector2[] { new(a + 0.14f, CeilingY + 0.1f), new(b - 0.12f, CeilingY + 0.1f),
                    new(h + 1.05f, 0.02f), new(h - 1.7f, 0.02f) };
                MeshKit.MakeRenderer("Skylight", c.Layer(N), MeshKit.PolyGradient(shaft, RainC.WithA(0f), RainC.WithA(0.075f)),
                    MeshKit.Alpha, BackdropCanvas.OrderOf(N) - 1);
                ceil.Add((new[] { new Vector2(from, CeilingY), new Vector2(a, CeilingY), new Vector2(a + 0.1f, CeilingY + 0.25f), new Vector2(a - 0.05f, CeilingY + 0.5f), new Vector2(a + 0.15f, CeilingY + 1.2f), new Vector2(a + 0.15f, CeilingY + 8f), new Vector2(from, CeilingY + 8f) }, Ceiling));
                ceil.Add((Line(new Vector2(a - 0.3f, CeilingY + 0.1f), new Vector2(a + 0.35f, CeilingY - 0.35f), 0.08f), Beam));     // a beam hanging down
                from = b;
                ceil.Add((new[] { new Vector2(b, CeilingY + 0.1f), new Vector2(b + 0.2f, CeilingY), new Vector2(b + 0.2f, CeilingY + 8f), new Vector2(b - 0.1f, CeilingY + 8f), new Vector2(b + 0.05f, CeilingY + 0.6f) }, Ceiling));
            }
            ceil.Add((new[] { new Vector2(from, CeilingY), new Vector2(cx1, CeilingY), new Vector2(cx1, CeilingY + 8f), new Vector2(from, CeilingY + 8f) }, Ceiling));
            for (float x = cx0; x < cx1; x += 2.6f)
            {
                bool open = false;
                foreach (float h in holes) if (Mathf.Abs(x - h) < 0.9f) open = true;
                if (!open) ceil.Add((Rect(x, CeilingY - 0.18f, x + 0.22f, CeilingY), Beam));
            }
            c.Ink(N, "Ceiling", ceil);

            // gold emergency lamps on the walls, warm pools on the floor
            n = 0;
            int li = 0;
            for (float x = c.SpanStart - 6f; x < c.SpanEnd + 6f; x += 5.5f + c.H(500 + n) * 3f, n++)
            {
                if (!arena && Mathf.Abs(x - pillarX) < 1.2f) continue;
                var lamp = new List<(Vector2[], Color)> {
                    (Line(new(x, CeilingY), new(x, 2.47f), 0.025f), LampBox),
                    (new Vector2[] { new(x - 0.26f, 2.29f), new(x - 0.09f, 2.47f),
                        new(x + 0.09f, 2.47f), new(x + 0.26f, 2.29f) }, DoorEdge),
                    (Rect(x - 0.15f, 2.07f, x + 0.15f, 2.29f), Gold),
                    (Rect(x - 0.17f, 2.06f, x + 0.17f, 2.10f), LampBox)
                };
                for (int bar = -1; bar <= 1; bar++)
                    lamp.Add((Rect(x + bar * 0.10f, 2.09f, x + bar * 0.10f + 0.018f, 2.30f), LampBox));
                var housing = c.Ink(N, "Caged lamp", lamp, 3);
                var glow = c.Glow(N, "LampGlow" + li, new Vector2(x, 2.2f), 0.65f, Gold.WithA(0.28f), 1f, 1f, 2);
                glow.transform.SetParent(housing.transform, false);
                SceneryMotion.Hinge(housing.transform, new(x, CeilingY), 4.5f, 4.1f, x);
                c.Glow(N, "LampPool" + li++, new Vector2(x, 0.05f), 1.1f, Gold.WithA(0.16f), 1.6f, 0.22f, 2);
            }

            // scattered files and toppled boxes
            var files = new List<(Vector2[], Color)>();
            n = 0;
            for (float x = c.SpanStart - 8f; x < c.SpanEnd + 8f; x += 1.1f + c.H(600 + n) * 2f, n++)
            {
                files.Add((Rect(x, 0.005f, x + 0.16f, 0.025f), FileC.WithA(0.8f)));
                if (c.H(620 + n) < 0.3f) files.Add((Rect(x + 0.3f, 0f, x + 0.62f, 0.24f), c.H(640 + n) < 0.5f ? Box : BoxPale));
            }
            c.Multi(N, "Files", files, 1);

            // the cut stone pillar: a column with its capital, the two crossing sword cuts lit pale on its face
            if (!arena)
            {
                var pillar = new List<(Vector2[], Color)>
                {
                    (Rect(pillarX - 0.32f, 0f, pillarX + 0.32f, 0.22f), StoneShade),
                    (Rect(pillarX - 0.24f, 0.22f, pillarX + 0.24f, 2.9f), Stone),
                    (Rect(pillarX + 0.1f, 0.22f, pillarX + 0.24f, 2.9f), StoneShade),
                    (Rect(pillarX - 0.34f, 2.9f, pillarX + 0.34f, 3.1f), StoneShade),
                    (Rect(pillarX - 0.4f, 3.1f, pillarX + 0.4f, CeilingY), Stone),
                    (Line(new Vector2(pillarX - 0.2f, 1.75f), new Vector2(pillarX + 0.18f, 1.05f), 0.035f), Cut),
                    (Line(new Vector2(pillarX + 0.2f, 1.8f), new Vector2(pillarX - 0.18f, 1.1f), 0.035f), Cut),
                    (Line(new Vector2(pillarX - 0.2f, 1.75f) + new Vector2(0.015f, -0.02f), new Vector2(pillarX + 0.18f, 1.05f) + new Vector2(0.015f, -0.02f), 0.012f), StoneShade),
                };
                c.Ink(N, "CutPillar", pillar, 3);
            }

            // rain through the holes: world-fixed columns from the ceiling to the floor
            var cols = new Rect[holes.Length];
            for (int i = 0; i < holes.Length; i++) cols[i] = UnityEngine.Rect.MinMaxRect(holes[i] - 0.6f, -0.1f, holes[i] + 0.6f, CeilingY + 0.4f);
            WeatherFx.Rain(c.Layer(N), 26 * holes.Length, RainC.WithA(0.38f), 4f, 7f, 0.3f, 0.014f, BackdropCanvas.OrderOf(N) + 4, c.Seed, cols);

            // ---- foreground: low rubble and a fallen shelf board in front ----
            const BackdropLayer FG = BackdropLayer.Foreground;
            var front = new List<(Vector2[], Color)>();
            n = 0;
            for (float x = c.From(FG) - 4f; x < c.To(FG) + 8f; x += 10.5f + c.H(700 + n) * 4.5f, n++)
            {
                front.Add((Tufts(x, x + 2.2f + c.H(720 + n) * 1.6f, -0.62f, 0.24f, 51 + n, 0.12f), Front));
                front.Add((Line(new Vector2(x + 0.5f, -0.66f), new Vector2(x + 2.4f, -0.48f), 0.08f), Front));
            }
            c.Multi(FG, "Rubble", front);

            // ---- particles: dust hanging in the lamplight ----
            WeatherFx.Embers(c.Layer(BackdropLayer.Particles), 28, Dust.WithA(0.35f), BackdropCanvas.OrderOf(BackdropLayer.Particles), c.Seed + 9);
        }

        static void CrossAisle(List<(Vector2[], Color)> into, float x, float half)
        {
            const float height = 3.44f;
            var vanishingPoint = new Vector2(x + 0.27f, 1.27f);
            Vector2 Project(float offset, float y, float scale) =>
                Vector2.LerpUnclamped(vanishingPoint, new Vector2(x + offset, y), scale);

            into.Add((Rect(x - half, 0f, x + half, height), Hall));
            into.Add((new[] { Project(-half, 0f, 1f), Project(half, 0f, 1f), Project(half, 0f, 0.13f),
                Project(-half, 0f, 0.13f) }, Tile));
            for (int side = -1; side <= 1; side += 2)
            {
                float edge = side * half;
                into.Add((new[] { Project(edge, 0f, 1f), Project(edge, height, 1f),
                    Project(edge, height, 0.13f), Project(edge, 0f, 0.13f) }, side < 0 ? ShelfEdge : Door));
                for (int bay = 0; bay < 5; bay++)
                {
                    float near = Mathf.Pow(0.67f, bay), far = near * 0.67f;
                    for (int row = 0; row < 4; row++)
                    {
                        float y = 0.25f + row * 0.76f;
                        into.Add((new[] { Project(edge, y, near * 0.96f), Project(edge, y + 0.56f, near * 0.96f),
                            Project(edge, y + 0.56f, far * 1.04f), Project(edge, y, far * 1.04f) },
                            Color.Lerp(Hall, Shelf, near)));
                        for (int file = 0; file < 4; file++)
                        {
                            if ((file + row + bay + side) % 4 == 0) continue;
                            float front = Mathf.Lerp(near, far, 0.06f + file * 0.22f);
                            float back = Mathf.Lerp(near, far, 0.23f + file * 0.22f);
                            float fileTop = y + 0.32f + ((file + row) % 3) * 0.055f;
                            into.Add((new[] { Project(edge, y, front), Project(edge, fileTop, front),
                                Project(edge, fileTop, back), Project(edge, y, back) },
                                Color.Lerp(Shelf, (row + file) % 3 == 0 ? BoxPale : Box, near * 0.48f)));
                        }
                    }
                }
            }
            for (int bay = 0; bay < 4; bay++)
            {
                float scale = Mathf.Pow(0.67f, bay + 1);
                into.Add((Line(Project(-half, height - 0.18f, scale), Project(half, height - 0.18f, scale),
                    0.09f * scale), Beam));
                into.Add((Line(Project(-0.43f, height - 0.24f, scale), Project(0.43f, height - 0.24f, scale),
                    0.09f * scale), Color.Lerp(Fog, Gold, 0.55f * scale + 0.15f)));
            }
        }

        /// <summary>A tall archive shelf of file boxes; toppled ones lie leaning across the next.</summary>
        static void DrawShelf(List<(Vector2[], Color)> into, float x, float h, float w, bool toppled, int seed, BackdropCanvas c)
        {
            float tilt = toppled ? -28f : 0f;
            Vector2 o = new(x, 0f);
            Vector2 R(float px, float py) => o + (Vector2)(Quaternion.Euler(0f, 0f, tilt) * new Vector3(px, py, 0f));
            Vector2[] Q(float a, float b, float cc, float d) => new[] { R(a, b), R(cc, b), R(cc, d), R(a, d) };
            into.Add((Q(0f, 0f, w, h), Shelf));
            into.Add((Q(0f, 0f, 0.06f, h), ShelfEdge));
            into.Add((Q(w - 0.06f, 0f, w, h), ShelfEdge));
            int rows = 5;
            for (int r = 0; r < rows; r++)
            {
                float y = 0.1f + r * (h - 0.15f) / rows;
                into.Add((Q(0f, y, w, y + 0.04f), ShelfEdge));
                for (float bx = 0.1f; bx < w - 0.15f; bx += 0.16f)
                    if (c.H(seed * 37 + r * 11 + (int)(bx * 10)) < 0.7f) into.Add((Q(bx, y + 0.04f, bx + 0.12f, y + 0.04f + (h - 0.15f) / rows * 0.75f), c.H(seed * 41 + r + (int)(bx * 7)) < 0.6f ? Box : BoxPale));
            }
        }

        /// <summary>Heavy blast doors standing half open: two riveted steel leaves in a frame, a gold-and-black hazard band, the gap dark.</summary>
        static void BlastDoors(List<(Vector2[], Color)> into, float x, float h, float r)
        {
            float w = 3f, gap = 0.5f + r * 0.6f;
            into.Add((Rect(x, 0f, x + w, h + 0.3f), Wall));
            into.Add((Rect(x + 0.15f, 0f, x + w - 0.15f, h), HallArch));
            float leaf = (w - 0.3f - gap) * 0.5f;
            foreach (float lx in new[] { x + 0.15f, x + 0.15f + leaf + gap })
            {
                into.Add((Rect(lx, 0f, lx + leaf, h), Door));
                into.Add((Rect(lx, h - 0.06f, lx + leaf, h), DoorEdge));
                into.Add((Rect(lx, 0.55f, lx + leaf, 0.75f), Hazard));
                for (float sx = lx; sx < lx + leaf - 0.05f; sx += 0.2f) into.Add((new[] { new Vector2(sx, 0.55f), new Vector2(sx + 0.08f, 0.55f), new Vector2(sx + 0.16f, 0.75f), new Vector2(sx + 0.08f, 0.75f) }, Door));
                for (float ry = 1f; ry < h - 0.1f; ry += 0.35f) { into.Add((Ellipse(new Vector2(lx + 0.08f, ry), 0.025f, 0.025f, 8), Rivet)); into.Add((Ellipse(new Vector2(lx + leaf - 0.08f, ry), 0.025f, 0.025f, 8), Rivet)); }
            }
        }

        /// <summary>A wall section broken at the top, its rubble at the foot.</summary>
        static void BrokenWall(List<(Vector2[], Color)> into, float x, float h, float r)
        {
            into.Add((new[] { new Vector2(x, 0f), new Vector2(x + 1.8f, 0f), new Vector2(x + 1.8f, h * 0.6f), new Vector2(x + 1.3f, h * (0.8f + 0.2f * r)), new Vector2(x + 0.9f, h * 0.7f), new Vector2(x + 0.4f, h), new Vector2(x, h * 0.85f) }, Wall));
            into.Add((Ellipse(new Vector2(x + 1.9f, 0.05f), 0.35f, 0.12f, 12), ShelfEdge));
        }
    }
}
