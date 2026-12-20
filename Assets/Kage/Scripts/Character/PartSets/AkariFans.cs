using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Akari's Crimson Blossom war fans (the owner's weapon sheet, 2026-12-04), one in each hand, drawn in her painting's tones.
    /// Each fan is a stack of folding pieces that <see cref="AkariMotion"/> mounts and spreads:
    /// <list type="bullet">
    /// <item><b>Pleats</b> (<see cref="Pleats"/>): a wedge of wine-dark leaf from <see cref="LeafInner"/> to <see cref="Radius"/>, lit and
    /// shadowed in turn like folded paper, with a spider lily or a flame stroke, a rose-metal rib on its leading edge that runs down
    /// into the open lattice by the pivot, a thorn at the rib's tip and a sakura stud at its foot. Its <c>_glow</c> twin carries the
    /// magenta leaf edge and the thorn's lit side.</item>
    /// <item><b>Guards</b>: the two outer sticks, lacquered with a sakura medallion, a barb by the pivot and a curved horn at the tip.</item>
    /// <item><b>Pivot</b>: a four-point crest, the tassel ring and the magenta jewel (its own glowing piece).</item>
    /// <item><b>Hangings</b>: two tassels and a ribbon, tied at the ring and left to gravity on spring chains.</item>
    /// </list>
    /// Fan pieces are drawn in fan space: the pivot at the origin, x along the fan's centre line (metres of bind space); a pleat or
    /// guard along its own x (the motion turns it into place), a hanging piece from its knot, hanging down.
    /// </summary>
    public static class AkariFans
    {
        public const string Near = "fanN", Far = "fanF";
        /// <summary>Pivot to the leaf's lit edge in bind units; multiplied by Akari.BodyScale in the fight.</summary>
        public const float Radius = .46f;
        public const float LeafInner = .40f * Radius;
        public const int Pleats = 9;
        /// <summary>Degrees between the guard sticks when the fan is fully open, and when it is folded shut.</summary>
        public const float OpenSpread = 150f, ShutSpread = 7f;
        /// <summary>Angular width of one pleat at full spread.</summary>
        public const float PleatWidth = OpenSpread / Pleats;
        /// <summary>Paint slots each fan takes (four orders per slot): hangings, guards, pleats and their glows, pivot and jewel.</summary>
        public const int Pieces = 3 + 4 + 2 * Pleats + 2;

        public enum Piece { Hanging, Guard, Pleat, Pivot }

        /// <summary>A fan part's side, piece and index from its name ("fanN_pleat3_glow" is the near fan's fourth pleat's glow).</summary>
        public static bool Parse(string name, out bool near, out Piece piece, out int index)
        {
            near = false; piece = Piece.Pivot; index = 0;
            if (name == null || name.Length < 6 || !name.StartsWith("fan", StringComparison.Ordinal) || name[4] != '_') return false;
            near = name[3] == 'N';
            string rest = name.Substring(5);
            int glow = rest.IndexOf("_glow", StringComparison.Ordinal);
            if (glow >= 0) rest = rest.Substring(0, glow);
            if (rest is "ribbon" or "tassel0" or "tassel1") { piece = Piece.Hanging; index = rest == "ribbon" ? 0 : rest == "tassel0" ? 1 : 2; return true; }
            if (rest is "pivot" or "jewel") { piece = Piece.Pivot; index = rest == "jewel" ? 1 : 0; return true; }
            if (rest.StartsWith("guard", StringComparison.Ordinal)) { piece = Piece.Guard; index = rest[5] - '0'; return true; }
            if (rest.StartsWith("pleat", StringComparison.Ordinal)) { piece = Piece.Pleat; index = int.Parse(rest.Substring(5)); return true; }
            return false;
        }

        // ---------------------------------------------------------------- palette (the painting's own tones)
        static readonly Color Ink = KMath.Hex("#14040A"), Lit = KMath.Hex("#5D122C"), Shade = KMath.Hex("#3B0B18"),
            Deep = KMath.Hex("#240A0F"), LitBand = KMath.Hex("#791033"), ShadeBand = KMath.Hex("#540D20"),
            Lily = KMath.Hex("#D2215B"), Stamen = KMath.Hex("#F2317B"), Flame = KMath.Hex("#A21A49"),
            Rib = KMath.Hex("#6A1129"), RibLight = KMath.Hex("#E898BC"), Thorn = KMath.Hex("#300D16"),
            Edge = KMath.Hex("#EC2A6F"), EdgeHot = KMath.Hex("#F8A1CB"), ThornLit = KMath.Hex("#F5458B"),
            Lacquer = KMath.Hex("#5A0E26"), LacquerLight = KMath.Hex("#DC9AB1"), Metal = KMath.Hex("#852E48"),
            Petal = KMath.Hex("#F57DB0"), PetalHeart = KMath.Hex("#FDE7EF"), Crest = KMath.Hex("#3A1B1E"),
            CrestRim = KMath.Hex("#A21A49"), Jewel = KMath.Hex("#EC2A6F"), JewelGlint = KMath.Hex("#FBD6E9"),
            Tassel = KMath.Hex("#D02167"), TasselDark = KMath.Hex("#88112A"), Ribbon = KMath.Hex("#B91E54"),
            RibbonDark = KMath.Hex("#791033"), RibbonLight = KMath.Hex("#F57DB0"), RibbonDot = KMath.Hex("#F8A1CB");

        /// <summary>The leaf glow, the thorn's lit side, the guard's lit line and the jewel: HDR multipliers on their pieces.</summary>
        public const float EdgeGlow = 1.55f, JewelGlow = 2.2f;

        /// <summary>The knot of the hangings in fan space: the pommel, just past the pivot and outside the fist (never back in the forearm).</summary>
        public static readonly Vector2 Knot = new(-.036f, 0f);

        /// <summary>
        /// Adds one fan's pieces to the rig: the near fan on the near hand, the far one (darkened by <paramref name="far"/>) on the far hand.
        /// <paramref name="order"/> is the first paint order of the fan's block (<see cref="Pieces"/> orders).
        /// </summary>
        public static void Add(RigDef rig, bool near, int order, Func<Color, Color> far, Color body, bool foldingMesh = false)
        {
            string side = near ? Near : Far;
            B bone = near ? B.HandN : B.HandF;
            Color T(Color c) => near ? c : far(c);
            // the far fan's energy stays readable behind her: its glows dim less than its paint
            Color G(Color c) => near ? c : Color.Lerp(far(c), c, .55f);
            float glow = near ? EdgeGlow : 1.25f;
            int o = order;

            PartDef Part(string name, List<(Vector2[] pts, Color col)> polys, float g = 1f, PartRole role = PartRole.Metal)
            {
                var part = new PartDef { name = side + "_" + name, bone = bone, order = o++, polys = polys, rim = false, glow = g, color = body, role = role };
                rig.parts.Add(part);
                return part;
            }
            // a hanging piece swings on one spring chain from the knot (its springs are the part set's, by name)
            void Hanging(string name, int index, List<(Vector2[] pts, Color col)> polys, ChainFeel feel)
            {
                var part = Part(name, Recolour(polys, T), 1f, PartRole.Detail);
                part.soft = SoftKind.Chain;
                part.chains = new List<Vector2[]> { Chain(index) };
                part.chainFeel = feel;
                part.chainFollowsRoot = true;   // they swing with the hand's cut, not the hips'
            }

            // hangings first: they fall behind the fan they hang from
            Hanging("ribbon", 0, RibbonPolys(), SoftPresets.Strip);
            Hanging("tassel0", 1, TasselPolys(-.013f, .125f), SoftPresets.Tassel);
            Hanging("tassel1", 2, TasselPolys(.015f, .105f), SoftPresets.Tassel);
            Part("guard0", Recolour(GuardPolys(-1), T));
            Part("guard0_glow", Recolour(GuardGlow(-1), G), glow, PartRole.Trim);
            for (int i = 0; i < Pleats; i++)
            {
                Part("pleat" + i, Recolour(PleatPolys(i), T), 1f, PartRole.Body);
                Part("pleat" + i + "_glow", Recolour(PleatGlow(i), G), glow, PartRole.Trim);
            }
            Part("guard1", Recolour(GuardPolys(1), T));
            Part("guard1_glow", Recolour(GuardGlow(1), G), glow, PartRole.Trim);
            // Give each folding mesh its own rig-owned buffer. Snapshots then freeze its current spread.
            Part("pivot", Recolour(PivotPolys(), T)).skinned = foldingMesh;
            Part("jewel", Recolour(JewelPolys(), G), near ? JewelGlow : 1.5f, PartRole.Eye);
        }

        /// <summary>Use the existing pivot slot so the rig owns depth order, flashes, visibility and afterimages.</summary>
        internal sealed class Leaf
        {
            // Both intro holds (2% and 18%) and Requiem's tucked wrist stay latched.
            const float Unlatch = 34f;
            readonly MeshRenderer pivot;
            readonly Mesh mesh;
            readonly Material open, closed;
            readonly Vector2[] openUV, shutUV;
            readonly int[] openIndices, shutIndices;
            readonly Color32[] openColors, shutColors;
            readonly Vector3[] shut, shutNormals, scaled;
            readonly Vector3[] bind, normals, vertices, turned;
            readonly float[] angles;
            float previous = -1;

            public Leaf(MeshRenderer pivot, AkariAttackEffects library, bool near)
            {
                this.pivot = pivot;
                mesh = pivot.GetComponent<MeshFilter>().sharedMesh;
                var source = library.openFan;
                open = near ? library.nearFan : library.farFan;
                openUV = source.uv;
                openIndices = source.triangles;
                openColors = source.colors32;
                if (library.closedFan)
                {
                    closed = near ? library.nearClosed : library.farClosed;
                    shutUV = library.closedFan.uv;
                    shutIndices = library.closedFan.triangles;
                    shutColors = library.closedFan.colors32;
                    shutNormals = library.closedFan.normals;
                    shut = library.closedFan.vertices;
                    scaled = new Vector3[shut.Length];
                    if (!near)
                        for (int i = 0; i < shut.Length; i++) shut[i].z += .065f;
                }
                bind = source.vertices;
                normals = source.normals;
                vertices = new Vector3[bind.Length];
                turned = new Vector3[bind.Length];
                angles = new float[bind.Length];
                for (int i = 0; i < bind.Length; i++)
                {
                    // The hinge stays round as the folds turn. Leave both fans behind Z=0
                    // and the far fan behind the near one, even when the wrists cross.
                    var p = bind[i];
                    angles[i] = Mathf.Atan2(p.y, p.x) * Mathf.InverseLerp(.026f, .076f, ((Vector2)p).magnitude);
                    if (!near) bind[i].z += .065f;
                }
            }

            public void Fold(float spread)
            {
                if (Mathf.Abs(spread - previous) < .05f) return;
                bool latched = closed && spread <= Unlatch;
                if (previous < 0 || latched != (closed && previous <= Unlatch))
                {
                    pivot.sharedMaterial = latched ? closed : open;
                    mesh.Clear();
                    mesh.vertices = latched ? shut : bind;
                    mesh.uv = latched ? shutUV : openUV;
                    mesh.colors32 = latched ? shutColors : openColors;
                    mesh.triangles = latched ? shutIndices : openIndices;
                    if (latched) mesh.normals = shutNormals;
                }
                previous = spread;
                if (latched)
                {
                    // Match the opening leaf's projected width at the change of topology.
                    float expand = Mathf.InverseLerp(ShutSpread, Unlatch, spread);
                    for (int i = 0; i < shut.Length; i++)
                    {
                        var p = shut[i];
                        p.y *= 1 + 1.22f * expand * Mathf.InverseLerp(.02f, Radius, p.x);
                        scaled[i] = p;
                    }
                    mesh.SetVertices(scaled);
                    return;
                }
                float leafAngle = closed ? Mathf.Lerp(12, spread, Mathf.InverseLerp(Unlatch, 63f, spread)) : spread;
                float fold = Mathf.Clamp(leafAngle, ShutSpread, OpenSpread) / OpenSpread - 1f;
                for (int i = 0; i < vertices.Length; i++)
                {
                    float a = angles[i] * fold, c = Mathf.Cos(a), s = Mathf.Sin(a);
                    Vector3 Turn(Vector3 v) => new(v.x * c - v.y * s, v.x * s + v.y * c, v.z);
                    vertices[i] = Turn(bind[i]);
                    turned[i] = Turn(normals[i]);
                }
                mesh.SetVertices(vertices);
                mesh.SetNormals(turned);
            }
        }

        /// <summary>The spring chains (fan space, knot first) of the hanging pieces: one each, five points, as every chain of her cut.</summary>
        public static Vector2[] Chain(int hanging) => hanging switch
        {
            0 => RibbonLine(5),
            1 => Line(new Vector2(-.013f, 0f), new Vector2(-.013f, -.125f), 5),
            _ => Line(new Vector2(.015f, 0f), new Vector2(.015f, -.105f), 5),
        };

        static List<(Vector2[] pts, Color col)> Recolour(List<(Vector2[] pts, Color col)> polys, Func<Color, Color> tone)
        {
            for (int i = 0; i < polys.Count; i++) polys[i] = (polys[i].pts, tone(polys[i].col));
            return polys;
        }

        // ---------------------------------------------------------------- shapes
        static Vector2 Polar(float r, float deg) => new(r * Mathf.Cos(deg * Mathf.Deg2Rad), r * Mathf.Sin(deg * Mathf.Deg2Rad));

        /// <summary>A ring sector from r0 to r1 between two angles (degrees), the arcs in <paramref name="n"/> steps.</summary>
        static Vector2[] Sector(float r0, float r1, float a0, float a1, int n = 8)
        {
            var pts = new Vector2[2 * (n + 1)];
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.Lerp(a0, a1, i / (float)n);
                pts[i] = Polar(r1, a);
                pts[2 * n + 1 - i] = Polar(r0, a);
            }
            return pts;
        }

        /// <summary>
        /// A tapering curved stroke: from <paramref name="start"/> heading <paramref name="deg"/>, turning <paramref name="bend"/> degrees over its
        /// <paramref name="length"/>, <paramref name="w0"/> wide at the root and <paramref name="w1"/> at the end, shifted sideways by <paramref name="side"/>
        /// times its width (a lit edge on one side of a thorn).
        /// </summary>
        static Vector2[] Strand(Vector2 start, float deg, float length, float bend, float w0, float w1, int n = 10, float side = 0f)
        {
            var left = new List<Vector2>(n + 1);
            var right = new List<Vector2>(n + 1);
            Vector2 p = start;
            float a = deg, step = length / n;
            w1 = Mathf.Max(w1, .0009f);
            for (int k = 0; k <= n; k++)
            {
                float t = k / (float)n;
                Vector2 dir = Polar(1f, a), nrm = new(-dir.y, dir.x);
                float w = Mathf.Lerp(w0, w1, t) * .5f;
                Vector2 c = p + nrm * (side * w);
                left.Add(c + nrm * w);
                right.Add(c - nrm * w);
                p += dir * step;
                a += bend / n;
            }
            right.Reverse();
            left.AddRange(right);
            return left.ToArray();
        }

        static Vector2[] Disc(Vector2 c, float r, int n = 14)
        {
            var pts = new Vector2[n];
            for (int i = 0; i < n; i++) pts[i] = c + Polar(r, 360f * i / n);
            return pts;
        }

        /// <summary>A five-petal sakura: each petal rounded, notched at its tip.</summary>
        static Vector2[] Blossom(Vector2 c, float r, float turn)
        {
            const int n = 60;
            var pts = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                float a = 360f * i / n;
                float petal = Mathf.Abs(Mathf.Cos(2.5f * a * Mathf.Deg2Rad));
                float tip = Mathf.Repeat(a + 36f, 72f) - 36f;               // degrees from the nearest petal's middle
                float notch = 1f - .16f * Mathf.Exp(-(tip * tip) / 30f);
                pts[i] = c + Polar(r * (.42f + .58f * Mathf.Sqrt(petal)) * notch, a + turn);
            }
            return pts;
        }

        static void Flower(List<(Vector2[] pts, Color col)> polys, Vector2 c, float r, float turn)
        {
            polys.Add((Disc(c, r * 1.12f), Ink));
            polys.Add((Blossom(c, r, turn), Petal));
            polys.Add((Disc(c, r * .3f, 10), PetalHeart));
        }

        static Vector2[] Line(Vector2 a, Vector2 b, int n)
        {
            var r = new Vector2[n];
            for (int i = 0; i < n; i++) r[i] = Vector2.Lerp(a, b, i / (n - 1f));
            return r;
        }

        // ---------------------------------------------------------------- pleat
        const float Overlap = .8f;

        // Paired hooks flare away from the centre fold, within the span of the guard horns.
        static Vector2[] Hook(int i, float inset, float width, float side = 0f)
        {
            float rib = PleatWidth * .5f;
            float sweep = i < Pleats / 2 ? -1f : 1f;
            float length = i is 1 or 3 or 4 or 6 ? .30f : .205f;
            return Strand(Polar(.88f * Radius, rib), rib - sweep * 7f, length * Radius - inset,
                sweep * 47f, width, .001f, 12, side * sweep);
        }

        static List<(Vector2[] pts, Color col)> PleatPolys(int i)
        {
            float h = PleatWidth * .5f + Overlap;
            bool lit = i % 2 == 0;
            float rib = PleatWidth * .5f;
            var p = new List<(Vector2[], Color)>
            {
                (Sector(LeafInner - .008f, Radius + .006f, -h - 1.1f, h + 1.1f), Ink),
                (Sector(LeafInner, Radius, -h, h), lit ? Lit : Shade),
                (Sector(LeafInner, LeafInner + .028f, -h, h, 6), Deep),
                (Sector(.78f * Radius, .935f * Radius, -h, h), lit ? LitBand : ShadeBand),
            };
            // A slit pupil in a petal-shaped setting between the two lilies.
            if (i == Pleats / 2)
            {
                Vector2 c = Polar(.65f * Radius, 0f);
                p.Add((new[] { c + new Vector2(-.095f, 0), c + new Vector2(-.01f, .044f),
                    c + new Vector2(.115f, 0), c + new Vector2(-.01f, -.044f) }, RibLight));
                p.Add((new[] { c + new Vector2(-.084f, 0), c + new Vector2(-.01f, .038f),
                    c + new Vector2(.093f, 0), c + new Vector2(-.01f, -.038f) }, Ink));
                p.Add((Disc(c, .03f), Stamen));
                p.Add((new[] { c + new Vector2(-.035f, 0), c + new Vector2(0, .011f),
                    c + new Vector2(.035f, 0), c + new Vector2(0, -.011f) }, Ink));
                p.Add((Disc(c + new Vector2(.009f, .013f), .008f, 8), PetalHeart));
            }
            else if (i % 3 == 1)
            {
                Vector2 c = Polar(.63f * Radius, (i % 2 == 0 ? -1.5f : 1.5f));
                for (int k = 0; k < 6; k++)
                {
                    float a = 60f * k + 15f * i;
                    p.Add((Strand(c + Polar(.006f, a), a, .028f, 70f, .011f, .001f, 7), Lily));
                }
                for (int k = 0; k < 5; k++)
                {
                    float a = -30f + 18f * k;
                    p.Add((Strand(c + Polar(.008f, a), a, .05f, -30f + 12f * k, .0042f, .0012f, 8), Stamen));
                }
                p.Add((Disc(c, .0075f, 10), Stamen));
            }
            else
            {
                Vector2 s = Polar(.5f * Radius, -h * .7f);
                p.Add((Strand(s, 8f + 14f * (i % 2), .14f, 38f - 6f * (i % 3), .012f, .002f, 12), Flame));
                if (i % 2 == 0) p.Add((Strand(Polar(.7f * Radius, h * .3f), 4f, .06f, -50f, .007f, .001f, 8), Lily));
            }
            if (i < Pleats - 1)
            {
                // the rib: the stick between this pleat and the next, down into the open lattice
                p.Add((Strand(Polar(.045f, rib), rib, .975f * Radius - .045f, 0f, .015f, .010f, 6), Ink));
                p.Add((Strand(Polar(.05f, rib), rib, .97f * Radius - .05f, 0f, .0105f, .0068f, 6), Rib));
                p.Add((Strand(Polar(.06f, rib + .9f), rib + .2f, .9f * Radius - .06f, 0f, .0028f, .0016f, 4), RibLight));
                // its thorn, curving ahead, and the sakura stud at its foot
                p.Add((Hook(i, 0f, .062f), Ink));
                p.Add((Hook(i, .007f, .049f), Thorn));
                Flower(p, Polar(.86f * Radius, rib), .0175f, 9f * i);
            }
            return p;
        }

        static List<(Vector2[] pts, Color col)> PleatGlow(int i)
        {
            float h = PleatWidth * .5f + Overlap;
            var p = new List<(Vector2[], Color)>
            {
                (Sector(.95f * Radius, Radius, -h, h), Edge),
                (Sector(.978f * Radius, Radius, -h, h), EdgeHot),
            };
            if (i < Pleats - 1) p.Add((Hook(i, .006f, .022f, 1.15f), ThornLit));
            return p;
        }

        // ---------------------------------------------------------------- guard sticks
        /// <param name="side">-1: the low guard (under the pleats), its horn curving outward below; +1: the high guard, on top.</param>
        static List<(Vector2[] pts, Color col)> GuardPolys(int side)
        {
            float L = 1.02f * Radius;
            var p = new List<(Vector2[], Color)>
            {
                // the tails end at the pommel's knot, inside the fist, so a cocked wrist never shows them through the forearm
                (Strand(new Vector2(-.034f, 0f), 0f, L + .034f, 0f, .038f, .022f, 8), Ink),
                (Strand(new Vector2(-.029f, 0f), 0f, L + .025f, 0f, .027f, .015f, 8), Lacquer),
                (Strand(new Vector2(-.03f, side * .0055f), 0f, L, 0f, .0045f, .0028f, 6), LacquerLight),
                // the barb by the pivot and the horn at the tip, both curving away from the pleats
                (Strand(new Vector2(.2f * Radius, side * .008f), side * 62f, .05f, side * 30f, .02f, .001f, 6), Ink),
                (Strand(new Vector2(.2f * Radius, side * .008f), side * 62f, .044f, side * 30f, .013f, .001f, 6), Lacquer),
                (Strand(new Vector2(.96f * Radius, 0f), side * 10f, .28f * Radius, side * 34f, .062f, .001f, 12), Ink),
                (Strand(new Vector2(.965f * Radius, 0f), side * 10f, .265f * Radius, side * 34f, .05f, .001f, 12), Thorn),
            };
            p.Add((Disc(new Vector2(.56f * Radius, 0f), .034f, 16), Crest));
            Flower(p, new Vector2(.56f * Radius, 0f), .026f, side * 18f);
            Flower(p, new Vector2(.93f * Radius, 0f), .016f, side * 40f);
            return p;
        }

        static List<(Vector2[] pts, Color col)> GuardGlow(int side) => new()
        {
            (Strand(new Vector2(.965f * Radius, 0f), side * 10f, .265f * Radius, side * 34f, .05f, .001f, 12, side * .6f), ThornLit),
            (Strand(new Vector2(.12f * Radius, side * .0105f), 0f, .8f * Radius, 0f, .0035f, .0022f, 6), ThornLit),
        };

        // ---------------------------------------------------------------- pivot
        static List<(Vector2[] pts, Color col)> PivotPolys()
        {
            Vector2[] Crown(float s)
            {
                const int n = 48;
                var pts = new Vector2[n];
                for (int i = 0; i < n; i++)
                {
                    float a = 360f * i / n, c = Mathf.Max(0f, Mathf.Cos(2f * a * Mathf.Deg2Rad));
                    // the long lobe points up the fan, the short one down the handle
                    float lobe = Mathf.Cos(a * Mathf.Deg2Rad) > 0f ? .04f : .018f;
                    pts[i] = Polar(s * (.026f + lobe * c * c * c), a);
                }
                return pts;
            }
            return new List<(Vector2[], Color)>
            {
                (Disc(Knot, .02f, 12), Ink),
                (Disc(Knot, .0145f, 12), Metal),
                (Disc(Knot, .0065f, 10), Deep),
                (Crown(1.25f), Ink),
                (Crown(1.1f), Crest),
                (Disc(Vector2.zero, .029f, 16), CrestRim),
            };
        }

        static List<(Vector2[] pts, Color col)> JewelPolys() => new()
        {
            (Disc(Vector2.zero, .021f, 16), Jewel),
            (Disc(new Vector2(.005f, .006f), .0075f, 10), JewelGlint),
        };

        // ---------------------------------------------------------------- hangings (from the knot, hanging down)
        static List<(Vector2[] pts, Color col)> TasselPolys(float x, float length)
        {
            var p = new List<(Vector2[], Color)>
            {
                (Strand(new Vector2(x, 0f), -90f, .046f, 0f, .0058f, .0058f, 6), TasselDark),
                (Disc(new Vector2(x, -.05f), .0105f, 12), Ink),
                (Disc(new Vector2(x, -.05f), .0085f, 12), Tassel),
            };
            // the tassel's skirt: a flared fringe, cut into points at the hem
            const int teeth = 4;
            float top = -.058f, bottom = -length, w0 = .008f, w1 = .015f;
            // down the right side, across the hem from right to left (every other point a notch), up the left side
            var poly = new List<Vector2> { new(x - w0, top), new(x + w0, top), new(x + w1, bottom + .02f) };
            for (int k = 0; k <= 2 * teeth; k++)
                poly.Add(new Vector2(x + w1 - 2f * w1 * k / (2f * teeth), bottom + (k % 2 == 1 ? .012f : 0f)));
            poly.Add(new Vector2(x - w1, bottom + .02f));
            p.Add((Grow(poly.ToArray(), .0018f), Ink));
            p.Add((poly.ToArray(), Tassel));
            p.Add((Strand(new Vector2(x - .004f, top - .004f), -90f, length + top - .01f, 0f, .0026f, .0022f, 4), TasselDark));
            p.Add((Strand(new Vector2(x + .005f, top - .004f), -90f, length + top - .014f, 0f, .0022f, .0018f, 4), TasselDark));
            return p;
        }

        static Vector2[] Grow(Vector2[] pts, float d) => MeshKit.Grow(pts, d);

        /// <summary>The ribbon's centre line: from the knot it hangs in two slow S-curves, about a third of a metre.</summary>
        static Vector2 RibbonAt(float u) => new(.018f * Mathf.Sin(u * 5.4f) - .006f * u, -.33f * u);

        static Vector2[] RibbonLine(int n)
        {
            var r = new Vector2[n];
            for (int i = 0; i < n; i++) r[i] = RibbonAt(i / (n - 1f));
            return r;
        }

        static List<(Vector2[] pts, Color col)> RibbonPolys()
        {
            // a dense strip so it bends smoothly on its chain; a swallowtail cut at the end
            const int n = 34;
            Vector2[] Strip(float w0, float w1, float shift, float from, float to)
            {
                var left = new List<Vector2>();
                var right = new List<Vector2>();
                for (int k = 0; k <= n; k++)
                {
                    float u = Mathf.Lerp(from, to, k / (float)n);
                    Vector2 c = RibbonAt(u), d = (RibbonAt(Mathf.Min(1f, u + .01f)) - RibbonAt(Mathf.Max(0f, u - .01f))).normalized;
                    Vector2 nrm = new(-d.y, d.x);
                    float w = Mathf.Lerp(w0, w1, u) * .5f;
                    left.Add(c + nrm * (w + shift));
                    right.Add(c - nrm * (w - shift));
                }
                if (to >= .999f)
                {
                    // the swallowtail: the end notched back into the strip
                    Vector2 c = RibbonAt(1f), d = (RibbonAt(1f) - RibbonAt(.97f)).normalized;
                    left.Add(c - d * .022f);
                }
                right.Reverse();
                left.AddRange(right);
                return left.ToArray();
            }
            var p = new List<(Vector2[], Color)>
            {
                (Strip(.036f, .03f, 0f, 0f, 1f), Ink),
                (Strip(.03f, .025f, 0f, .01f, 1f), Ribbon),
                (Strip(.008f, .007f, -.011f, .02f, .97f), RibbonDark),
                (Strip(.0045f, .004f, .0105f, .02f, .97f), RibbonLight),
            };
            for (int k = 1; k <= 4; k++)
            {
                Vector2 c = RibbonAt(.18f + .19f * k);
                p.Add((Blossom(c, .0075f, 23f * k), RibbonDot));
            }
            return p;
        }
    }
}
