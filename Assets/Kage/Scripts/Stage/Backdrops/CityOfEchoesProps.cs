using System.Collections.Generic;
using UnityEngine;
using static Kage.Silhouettes;

namespace Kage
{
    /// <summary>The road prop kinds of the City of Echoes (SAN-156).</summary>
    public enum CityOfEchoesPropKind
    {
        /// <summary>A two-storey remembered townhouse with a curved tiled roof, warm paper windows and a three-panel noren.</summary>
        EchoHouse,
        /// <summary>The alternate gabled-roof variant of the echo house.</summary>
        EchoHouseAlt,
        /// <summary>The unfinished variant of the echo house whose right half is only a dashed violet memory outline.</summary>
        EchoHouseUnfinished,
        /// <summary>A street lantern hanging from a post; every lantern in the City swings at the same angle in no wind.</summary>
        LanternPost,
        /// <summary>A hanging shop sign on a bracket post displaying one fixed text.</summary>
        Sign,
        /// <summary>A small roadside hokora shrine on a post with a blinking red recorder light inside (The Two-Ended Bridge).</summary>
        BridgeShrine,
    }

    /// <summary>One prop placed on a City of Echoes road: its kind, world x position (metres), variant flags and fixed sign text.</summary>
    public readonly struct CityOfEchoesProp
    {
        public readonly CityOfEchoesPropKind Kind;
        public readonly float X;
        public readonly bool Alt;
        public readonly bool Unfinished;
        public readonly string Text;

        CityOfEchoesProp(CityOfEchoesPropKind kind, float x, bool alt, bool unfinished, string text)
        {
            Kind = kind;
            X = x;
            Alt = alt;
            Unfinished = unfinished;
            Text = text;
        }

        /// <summary>An echo house at <paramref name="x"/>, optionally with its alternate gabled roof and/or unfinished right half.</summary>
        public static CityOfEchoesProp House(float x, bool alt = false, bool unfinished = false)
        {
            var kind = unfinished ? CityOfEchoesPropKind.EchoHouseUnfinished
                : alt ? CityOfEchoesPropKind.EchoHouseAlt
                : CityOfEchoesPropKind.EchoHouse;
            return new CityOfEchoesProp(kind, x, alt, unfinished, null);
        }

        /// <summary>A street lantern on a timber post at <paramref name="x"/>.</summary>
        public static CityOfEchoesProp LanternPost(float x) =>
            new CityOfEchoesProp(CityOfEchoesPropKind.LanternPost, x, false, false, null);

        /// <summary>A hanging shop sign at <paramref name="x"/> showing one fixed <paramref name="text"/>.</summary>
        public static CityOfEchoesProp Sign(float x, string text) =>
            new CityOfEchoesProp(CityOfEchoesPropKind.Sign, x, false, false, string.IsNullOrEmpty(text) ? "CITY OF ECHOES" : text);

        /// <summary>A small roadside hokora shrine at <paramref name="x"/> with a blinking red recorder light inside.</summary>
        public static CityOfEchoesProp BridgeShrine(float x) =>
            new CityOfEchoesProp(CityOfEchoesPropKind.BridgeShrine, x, false, false, null);
    }

    /// <summary>
    /// Builds the road props of the City of Echoes (SAN-156) in the Near layer behind the fighters: the remembered townhouses (curved roof,
    /// gabled alternate and half-loaded unfinished outline), unison-swinging lantern posts, fixed-text hanging shop signs, and the roadside
    /// bridge shrine with its blinking recorder light. Cosmetic: no colliders.
    /// </summary>
    public static class CityOfEchoesProps
    {
        /// <summary>Width and wall height of an echo house (metres; after JS 300x250 px at 115 px/m).</summary>
        public const float HouseWidth = 2.8f, HouseHeight = 2.25f;

        static readonly Color TimberDark = KMath.Hex("#211B2E"), Timber = KMath.Hex("#362E48"), TimberLit = KMath.Hex("#524768"),
            Plaster = KMath.Hex("#473E59"), PlasterShade = KMath.Hex("#2F2840"), Plinth = KMath.Hex("#3A3548"),
            RoofDark = KMath.Hex("#1B1628"), RoofTile = KMath.Hex("#2B233D"), RoofRim = KMath.Hex("#B9A8FF"),
            WindowPaper = KMath.Hex("#D9B57A"), WindowGlow = KMath.Hex("#E8C88A"), Mullion = KMath.Hex("#181322"),
            Doorway = KMath.Hex("#130F1B"), Noren = KMath.Hex("#4A3B86"), NorenDark = KMath.Hex("#322761"), NorenHem = KMath.Hex("#C9BDFF"),
            GhostViolet = KMath.Hex("#B9A8FF"), GhostFill = KMath.Hex("#6C58B8"),
            LanternPaper = KMath.Hex("#DFD0A8"), LanternRib = KMath.Hex("#A89872"), LanternGlow = KMath.Hex("#C9BDFF"),
            SignBg = KMath.Hex("#1B1722"), SignBorder = KMath.Hex("#C9BDFF"), SignText = KMath.Hex("#ECE5D3"), Scanline = KMath.Hex("#B9A8FF"),
            ShrineStone = KMath.Hex("#4C465A"), ShrineWood = KMath.Hex("#3E344B"), ShrineLit = KMath.Hex("#625470"),
            ShrineRoof = KMath.Hex("#211B2E"), RecorderRed = KMath.Hex("#FF4A3C");

        /// <summary>Places one City of Echoes prop in <paramref name="layer"/> at <paramref name="order"/> (behind the fighters).</summary>
        public static Transform Place(Transform layer, CityOfEchoesProp prop, int order) => prop.Kind switch
        {
            CityOfEchoesPropKind.EchoHouse => BuildEchoHouse(layer, prop.X, prop.Alt, prop.Unfinished, order),
            CityOfEchoesPropKind.EchoHouseAlt => BuildEchoHouse(layer, prop.X, alt: true, prop.Unfinished, order),
            CityOfEchoesPropKind.EchoHouseUnfinished => BuildEchoHouse(layer, prop.X, prop.Alt, unfinished: true, order),
            CityOfEchoesPropKind.LanternPost => BuildLanternPost(layer, prop.X, order),
            CityOfEchoesPropKind.Sign => BuildSign(layer, prop.X, prop.Text ?? "CITY OF ECHOES", order),
            CityOfEchoesPropKind.BridgeShrine => BuildBridgeShrine(layer, prop.X, order),
            _ => BuildEchoHouse(layer, prop.X, false, false, order),
        };

        /// <summary>Places one City of Echoes prop into the Near layer of <paramref name="canvas"/>.</summary>
        public static Transform Place(BackdropCanvas canvas, CityOfEchoesProp prop, int sub = 0) =>
            Place(canvas.Layer(BackdropLayer.Near), prop, BackdropCanvas.OrderOf(BackdropLayer.Near) + sub);

        /// <summary>Places a sequence of City of Echoes props into <paramref name="layer"/>.</summary>
        public static List<Transform> PlaceAll(Transform layer, IEnumerable<CityOfEchoesProp> props, int order)
        {
            var list = new List<Transform>();
            if (props == null) return list;
            foreach (var p in props) list.Add(Place(layer, p, order));
            return list;
        }

        // ---------------- echo house ----------------

        static Transform BuildEchoHouse(Transform layer, float x, bool alt, bool unfinished, int order)
        {
            string name = unfinished ? (alt ? "EchoHouseAltUnfinished" : "EchoHouseUnfinished") : (alt ? "EchoHouseAlt" : "EchoHouse");
            var go = new GameObject(name);
            go.transform.SetParent(layer, false);

            const float hw = HouseWidth * 0.5f, h = HouseHeight, midY = h * 0.54f;
            float rightSolid = unfinished ? x : x + hw;
            var faces = new List<(Vector2[], Color)>();

            // Stone foundation plinth and timber-framed plaster walls (left half only when unfinished).
            faces.Add((Rect(x - hw - 0.05f, 0f, rightSolid + (unfinished ? 0f : 0.05f), 0.14f), Plinth));
            faces.Add((Rect(x - hw, 0.14f, rightSolid, h), Plaster));
            faces.Add((Rect(x - hw, 0.14f, x - hw + 0.14f, h), PlasterShade));
            if (!unfinished) faces.Add((Rect(x + hw - 0.24f, 0.14f, x + hw, h), PlasterShade));

            // Corner and middle structural posts.
            faces.Add((Rect(x - hw - 0.03f, 0.14f, x - hw + 0.08f, h), Timber));
            faces.Add((Rect(x - 0.42f, 0.14f, x - 0.34f, midY), Timber));
            if (!unfinished)
            {
                faces.Add((Rect(x + 0.34f, 0.14f, x + 0.42f, midY), Timber));
                faces.Add((Rect(x + hw - 0.08f, 0.14f, x + hw + 0.03f, h), Timber));
            }

            // Mid-storey eave overhang between the two storeys.
            float eaveRight = unfinished ? x : x + hw + 0.14f;
            faces.Add((Rect(x - hw - 0.14f, midY - 0.05f, eaveRight, midY + 0.07f), TimberDark));
            faces.Add((Rect(x - hw - 0.16f, midY + 0.04f, eaveRight, midY + 0.09f), TimberLit));

            // Dark recessed doorway at the centre of the ground floor.
            float doorRight = unfinished ? x : x + 0.35f;
            faces.Add((Rect(x - 0.35f, 0f, doorRight, midY - 0.05f), Doorway));

            // Warm paper shoji windows with dark timber cross-mullions.
            AddWindow(faces, x - 1.12f, 1.48f, 0.64f, 0.48f);
            AddWindow(faces, x - 1.12f, 0.44f, 0.56f, 0.44f);
            if (!unfinished) AddWindow(faces, x + 0.48f, 1.48f, 0.64f, 0.48f);

            // Roof: standard curved tiled roof or alternate tall gabled roof (solid left half when unfinished).
            if (alt) AddGabledRoof(faces, x, hw, h, unfinished);
            else AddCurvedRoof(faces, x, hw, h, unfinished);

            MeshKit.MakeRenderer("HouseBody", go.transform, MeshKit.PolyMulti(SceneryInk.Draw(faces, 0.02f), Vector2.zero, name), MeshKit.Alpha, order);

            // Soft violet highlight along the solid roof ridge and warm glow over the paper windows.
            var accents = new List<(Vector2[], Color)>();
            if (alt)
            {
                var peak = new Vector2(x, h + 0.88f);
                var leftEave = new Vector2(x - hw - 0.28f, h - 0.02f);
                accents.Add((Line(leftEave, peak, 0.025f), RoofRim.WithA(0.45f)));
                if (!unfinished) accents.Add((Line(peak, new Vector2(x + hw + 0.28f, h - 0.02f), 0.025f), RoofRim.WithA(0.45f)));
            }
            else
            {
                float ridgeEnd = unfinished ? x : x + hw + 0.22f;
                accents.Add((Line(new Vector2(x - hw - 0.22f, h + 0.44f), new Vector2(ridgeEnd, h + 0.44f), 0.024f), RoofRim.WithA(0.42f)));
            }
            MeshKit.MakeRenderer("RoofRim", go.transform, MeshKit.PolyMulti(accents, Vector2.zero, "RoofRim"), MeshKit.Alpha, order + 1);

            MeshKit.MakeRenderer("WindowGlowL", go.transform, MeshKit.Disc(new Vector2(x - 0.80f, 1.72f), 0.55f, WindowGlow.WithA(0.18f), WindowGlow.WithA(0f), 20, 1.2f, 0.9f), MeshKit.Additive, order + 1);
            if (!unfinished)
                MeshKit.MakeRenderer("WindowGlowR", go.transform, MeshKit.Disc(new Vector2(x + 0.80f, 1.72f), 0.55f, WindowGlow.WithA(0.18f), WindowGlow.WithA(0f), 20, 1.2f, 0.9f), MeshKit.Additive, order + 1);

            // Three-panel noren curtain over the doorway, rocking gently.
            var noren = new List<(Vector2[], Color)>();
            int panels = unfinished ? 2 : 3;
            for (int i = 0; i < panels; i++)
            {
                float px = x - 0.34f + i * 0.235f;
                float pw = unfinished && i == 1 ? 0.105f : 0.205f;
                noren.Add((Rect(px, midY - 0.46f, px + pw, midY - 0.05f), i == 1 ? NorenDark : Noren));
                noren.Add((Rect(px + 0.02f, midY - 0.43f, px + pw - 0.02f, midY - 0.40f), NorenHem.WithA(0.45f)));
            }
            var norenMr = MeshKit.MakeRenderer("Noren", go.transform, MeshKit.PolyMulti(noren, Vector2.zero, "Noren"), MeshKit.Alpha, order + 2);
            SceneryMotion.Hinge(norenMr.transform, new Vector2(x, midY - 0.05f), 2.4f, 4.4f, x * 0.5f);

            // Unfinished variant: the far right half is a dashed violet memory outline that never filled in.
            if (unfinished)
            {
                var ghost = new List<(Vector2[], Color)>
                {
                    (Rect(x, 0f, x + hw, h), GhostFill.WithA(0.12f)),
                };
                AddDashedRect(ghost, x, 0.02f, x + hw, h, 0.14f, 0.09f, 0.026f, GhostViolet.WithA(0.78f));
                AddDashedLine(ghost, new Vector2(x, midY), new Vector2(x + hw + 0.14f, midY), 0.14f, 0.09f, 0.024f, GhostViolet.WithA(0.68f));
                // Ghost upper-right window outline.
                AddDashedRect(ghost, x + 0.48f, 1.48f, x + 1.12f, 1.96f, 0.11f, 0.08f, 0.02f, GhostViolet.WithA(0.58f));
                // Ghost right-half roof outline.
                if (alt)
                {
                    AddDashedLine(ghost, new Vector2(x, h + 0.88f), new Vector2(x + hw + 0.28f, h - 0.02f), 0.14f, 0.09f, 0.026f, GhostViolet.WithA(0.78f));
                    AddDashedLine(ghost, new Vector2(x, h), new Vector2(x + hw + 0.28f, h - 0.02f), 0.14f, 0.09f, 0.022f, GhostViolet.WithA(0.55f));
                }
                else
                {
                    AddDashedLine(ghost, new Vector2(x, h + 0.44f), new Vector2(x + hw + 0.22f, h + 0.44f), 0.14f, 0.09f, 0.026f, GhostViolet.WithA(0.75f));
                    AddDashedLine(ghost, new Vector2(x + hw + 0.22f, h + 0.44f), new Vector2(x + hw + 0.32f, h - 0.02f), 0.12f, 0.08f, 0.026f, GhostViolet.WithA(0.75f));
                    AddDashedLine(ghost, new Vector2(x, h), new Vector2(x + hw + 0.32f, h - 0.02f), 0.14f, 0.09f, 0.022f, GhostViolet.WithA(0.55f));
                }
                var outlineMr = MeshKit.MakeRenderer("GhostOutline", go.transform, MeshKit.PolyMulti(ghost, Vector2.zero, "GhostOutline"), MeshKit.Alpha, order + 2);
                var pulse = EchoPulseFx.Make(go.transform, "OutlinePulse");
                pulse.AddWave(outlineMr, 0.62f, 1f, 1.1f, x * 0.7f);
            }

            return go.transform;
        }

        static void AddWindow(List<(Vector2[], Color)> into, float wx, float wy, float ww, float wh)
        {
            into.Add((Rect(wx - 0.03f, wy - 0.03f, wx + ww + 0.03f, wy + wh + 0.03f), TimberDark));
            into.Add((Rect(wx, wy, wx + ww, wy + wh), WindowPaper));
            into.Add((Rect(wx + ww * 0.5f - 0.015f, wy, wx + ww * 0.5f + 0.015f, wy + wh), Mullion));
            into.Add((Rect(wx, wy + wh * 0.5f - 0.015f, wx + ww, wy + wh * 0.5f + 0.015f), Mullion));
        }

        static void AddCurvedRoof(List<(Vector2[], Color)> into, float x, float hw, float h, bool leftOnly)
        {
            float leftEave = x - hw - 0.36f, rightEave = leftOnly ? x : x + hw + 0.36f;
            float leftRidge = x - hw - 0.12f, rightRidge = leftOnly ? x : x + hw + 0.12f;
            float ridgeY = h + 0.48f;
            // Curved Japanese machiya roof: slightly upturned eave tips sweeping gracefully up to the ridge.
            var pts = new List<Vector2>
            {
                new(leftEave, h + 0.04f),
                new(leftEave + 0.12f, h - 0.04f),
                new(rightEave - (leftOnly ? 0f : 0.12f), h - 0.04f),
            };
            if (!leftOnly)
            {
                pts.Add(new Vector2(rightEave, h + 0.04f));
                pts.Add(new Vector2(Mathf.Lerp(rightEave, rightRidge, 0.52f), h + 0.19f));
                pts.Add(new Vector2(rightRidge, ridgeY));
            }
            else
            {
                pts.Add(new Vector2(x, ridgeY));
            }
            pts.Add(new Vector2(leftRidge, ridgeY));
            pts.Add(new Vector2(Mathf.Lerp(leftEave, leftRidge, 0.52f), h + 0.19f));
            into.Add((pts.ToArray(), RoofTile));
            into.Add((Rect(leftRidge - 0.08f, ridgeY - 0.02f, rightRidge + (leftOnly ? 0f : 0.08f), ridgeY + 0.06f), RoofDark));
            into.Add((Rect(leftEave + 0.08f, h - 0.06f, rightEave - (leftOnly ? 0f : 0.08f), h + 0.01f), RoofDark));
            int ribs = leftOnly ? 5 : 10;
            for (int i = 1; i < ribs; i++)
            {
                float u = i / (float)ribs;
                var a = new Vector2(Mathf.Lerp(leftRidge, rightRidge, u), ridgeY - 0.02f);
                var b = new Vector2(Mathf.Lerp(leftEave + 0.10f, rightEave - (leftOnly ? 0f : 0.10f), u), h + 0.01f);
                into.Add((Line(a, b, 0.018f), TimberLit.WithA(0.45f)));
            }
        }

        static void AddGabledRoof(List<(Vector2[], Color)> into, float x, float hw, float h, bool leftOnly)
        {
            float peakY = h + 0.88f;
            var left = new Vector2(x - hw - 0.28f, h - 0.02f);
            var peak = new Vector2(x, peakY);
            if (leftOnly)
            {
                into.Add((new[] { left, new Vector2(x, h - 0.02f), peak }, RoofTile));
                into.Add((new[] { left + new Vector2(0.18f, 0.02f), new Vector2(x, h), new Vector2(x, peakY - 0.18f) }, PlasterShade));
                into.Add((Line(left, peak, 0.09f), RoofDark));
                into.Add((Rect(x - 0.06f, h + 0.36f, x, h + 0.52f), TimberDark));
            }
            else
            {
                var right = new Vector2(x + hw + 0.28f, h - 0.02f);
                into.Add((new[] { left, right, peak }, RoofTile));
                into.Add((new[] { left + new Vector2(0.20f, 0.02f), right - new Vector2(0.20f, 0.02f), peak - new Vector2(0f, 0.18f) }, PlasterShade));
                into.Add((Line(left, peak, 0.09f), RoofDark));
                into.Add((Line(peak, right, 0.09f), RoofDark));
                into.Add((Rect(x - 0.12f, h + 0.36f, x + 0.12f, h + 0.52f), TimberDark));
                into.Add((Rect(x - 0.08f, h + 0.39f, x + 0.08f, h + 0.49f), WindowPaper.WithA(0.75f)));
            }
        }

        // ---------------- lantern post ----------------

        static Transform BuildLanternPost(Transform layer, float x, int order)
        {
            var go = new GameObject("LanternPost");
            go.transform.SetParent(layer, false);

            const float h = 2.28f, arm = 0.40f;
            var post = new List<(Vector2[], Color)>
            {
                (Rect(x - 0.11f, 0f, x + 0.11f, 0.14f), Plinth),
                (Rect(x - 0.045f, 0.12f, x + 0.045f, h), TimberDark),
                (Rect(x - 0.045f, h - 0.06f, x + arm + 0.06f, h), Timber),
                (Line(new Vector2(x + 0.03f, h - 0.34f), new Vector2(x + 0.26f, h - 0.05f), 0.035f), TimberLit),
                (Rect(x - 0.08f, h, x + 0.08f, h + 0.05f), TimberLit),
            };
            MeshKit.MakeRenderer("Post", go.transform, MeshKit.PolyMulti(SceneryInk.Draw(post, 0.018f), Vector2.zero, "LanternPost"), MeshKit.Alpha, order);

            // Soft violet-warm pool cast onto the street.
            MeshKit.MakeRenderer("LanternPool", go.transform,
                MeshKit.Disc(new Vector2(x + arm, 0.04f), 0.78f, LanternGlow.WithA(0.14f), LanternGlow.WithA(0f), 24, 1.35f, 0.22f),
                MeshKit.Additive, order + 1);

            // Hanging lantern: every lantern in the City swings at the exact same angle (phase 0) in no wind.
            var pivot = new Vector2(x + arm, h - 0.05f);
            var lantern = new GameObject("HangingLantern").transform;
            lantern.SetParent(go.transform, false);

            var lanternCenter = pivot + new Vector2(0f, -0.32f);
            var body = new List<(Vector2[], Color)>
            {
                (Line(pivot, pivot + new Vector2(0f, -0.15f), 0.018f), TimberLit),
                (Ellipse(lanternCenter, 0.11f, 0.17f, 18), LanternPaper),
                (Rect(lanternCenter.x - 0.095f, lanternCenter.y - 0.055f, lanternCenter.x + 0.095f, lanternCenter.y - 0.042f), LanternRib),
                (Rect(lanternCenter.x - 0.095f, lanternCenter.y + 0.042f, lanternCenter.x + 0.095f, lanternCenter.y + 0.055f), LanternRib),
                (Rect(lanternCenter.x - 0.075f, lanternCenter.y + 0.155f, lanternCenter.x + 0.075f, lanternCenter.y + 0.195f), TimberDark),
                (Rect(lanternCenter.x - 0.075f, lanternCenter.y - 0.195f, lanternCenter.x + 0.075f, lanternCenter.y - 0.155f), TimberDark),
            };
            MeshKit.MakeRenderer("LanternGlow", lantern,
                MeshKit.Disc(lanternCenter, 0.58f, LanternGlow.WithA(0.36f), LanternGlow.WithA(0f), 24),
                MeshKit.Additive, order + 2);
            MeshKit.MakeRenderer("LanternBody", lantern,
                MeshKit.PolyMulti(body, Vector2.zero, "LanternBody"), MeshKit.Alpha, order + 3);
            SceneryMotion.Hinge(lantern, pivot, 8.5f, 5.2f, 0f);

            return go.transform;
        }

        // ---------------- hanging sign (one fixed text) ----------------

        static Transform BuildSign(Transform layer, float x, string text, int order)
        {
            var go = new GameObject("Sign");
            go.transform.SetParent(layer, false);

            const float postH = 2.52f, boardBot = 1.84f, boardTop = 2.28f;
            float boardW = Mathf.Max(1.65f, text.Length * 0.105f + 0.48f);
            float bx0 = x + 0.16f, bx1 = bx0 + boardW;
            float cx = (bx0 + bx1) * 0.5f, cy = (boardBot + boardTop) * 0.5f;

            var frame = new List<(Vector2[], Color)>
            {
                (Rect(x - 0.12f, 0f, x + 0.12f, 0.15f), Plinth),
                (Rect(x - 0.05f, 0.14f, x + 0.05f, postH), TimberDark),
                (Rect(x - 0.06f, postH - 0.07f, bx1 + 0.10f, postH), Timber),
                (Line(new Vector2(x + 0.04f, postH - 0.36f), new Vector2(x + 0.34f, postH - 0.06f), 0.04f), TimberLit),
                (Line(new Vector2(bx0 + 0.22f, postH - 0.06f), new Vector2(bx0 + 0.22f, boardTop), 0.024f), TimberLit),
                (Line(new Vector2(bx1 - 0.22f, postH - 0.06f), new Vector2(bx1 - 0.22f, boardTop), 0.024f), TimberLit),
            };
            MeshKit.MakeRenderer("SignPost", go.transform, MeshKit.PolyMulti(SceneryInk.Draw(frame, 0.018f), Vector2.zero, "SignPost"), MeshKit.Alpha, order);

            var board = new List<(Vector2[], Color)>
            {
                (Rect(bx0, boardBot, bx1, boardTop), SignBg),
                (Rect(bx0 + 0.03f, boardBot + 0.03f, bx1 - 0.03f, boardBot + 0.052f), SignBorder.WithA(0.65f)),
                (Rect(bx0 + 0.03f, boardTop - 0.052f, bx1 - 0.03f, boardTop - 0.03f), SignBorder.WithA(0.65f)),
                (Rect(bx0 + 0.03f, boardBot + 0.03f, bx0 + 0.052f, boardTop - 0.03f), SignBorder.WithA(0.65f)),
                (Rect(bx1 - 0.052f, boardBot + 0.03f, bx1 - 0.03f, boardTop - 0.03f), SignBorder.WithA(0.65f)),
                // Thin violet memory scanline across the board.
                (Rect(bx0 + 0.04f, cy - 0.07f, bx1 - 0.04f, cy - 0.05f), Scanline.WithA(0.26f)),
            };
            MeshKit.MakeRenderer("SignBoard", go.transform, MeshKit.PolyMulti(board, Vector2.zero, "SignBoard"), MeshKit.Alpha, order + 2);
            MeshKit.MakeRenderer("SignGlow", go.transform,
                MeshKit.Disc(new Vector2(cx, cy), boardW * 0.52f, SignBorder.WithA(0.12f), SignBorder.WithA(0f), 20, 1.15f, 0.35f),
                MeshKit.Additive, order + 1);

            BackdropText.Write(go.transform, "SignText", text, new Vector2(cx, cy), 0.13f, SignText, order + 4);
            return go.transform;
        }

        // ---------------- bridge shrine (hokora) ----------------

        static Transform BuildBridgeShrine(Transform layer, float x, int order)
        {
            var go = new GameObject("BridgeShrine");
            go.transform.SetParent(layer, false);

            var faces = new List<(Vector2[], Color)>
            {
                // Stepped stone footing and pedestal post.
                (Rect(x - 0.22f, 0f, x + 0.22f, 0.10f), ShrineStone),
                (Rect(x - 0.14f, 0.10f, x + 0.14f, 0.18f), ShrineLit),
                (Rect(x - 0.06f, 0.18f, x + 0.06f, 0.88f), ShrineWood),
                // Small offering ledge under the sanctuary.
                (Rect(x - 0.38f, 0.84f, x + 0.38f, 0.91f), ShrineLit),
                // Sanctuary box and dark inner niche.
                (Rect(x - 0.32f, 0.91f, x + 0.32f, 1.42f), ShrineWood),
                (Rect(x - 0.16f, 0.96f, x + 0.16f, 1.32f), Doorway),
                (Rect(x - 0.32f, 0.91f, x - 0.24f, 1.42f), TimberDark),
                (Rect(x + 0.24f, 0.91f, x + 0.32f, 1.42f), TimberDark),
                // Curved overhanging hokora roof.
                (new[]
                {
                    new Vector2(x - 0.54f, 1.40f),
                    new Vector2(x - 0.44f, 1.35f),
                    new Vector2(x + 0.44f, 1.35f),
                    new Vector2(x + 0.54f, 1.40f),
                    new Vector2(x + 0.30f, 1.56f),
                    new Vector2(x + 0.08f, 1.72f),
                    new Vector2(x - 0.08f, 1.72f),
                    new Vector2(x - 0.30f, 1.56f),
                }, ShrineRoof),
                (Rect(x - 0.12f, 1.70f, x + 0.12f, 1.77f), ShrineLit),
            };
            MeshKit.MakeRenderer("ShrineBody", go.transform, MeshKit.PolyMulti(SceneryInk.Draw(faces, 0.018f), Vector2.zero, "BridgeShrine"), MeshKit.Alpha, order);

            // Subtle violet edge rim over the shrine eaves.
            var rim = new List<(Vector2[], Color)>
            {
                (Line(new Vector2(x - 0.52f, 1.41f), new Vector2(x, 1.73f), 0.02f), RoofRim.WithA(0.36f)),
                (Line(new Vector2(x, 1.73f), new Vector2(x + 0.52f, 1.41f), 0.02f), RoofRim.WithA(0.36f)),
            };
            MeshKit.MakeRenderer("ShrineRim", go.transform, MeshKit.PolyMulti(rim, Vector2.zero, "ShrineRim"), MeshKit.Alpha, order + 1);

            // Blinking red recorder light inside the shrine niche.
            var lightPos = new Vector2(x, 1.14f);
            var glowMr = MeshKit.MakeRenderer("RecorderGlow", go.transform,
                MeshKit.Disc(lightPos, 0.28f, RecorderRed.WithA(0.45f), RecorderRed.WithA(0f), 20),
                MeshKit.Additive, order + 2);
            var ledPolys = new List<(Vector2[], Color)>
            {
                (Rect(lightPos.x - 0.034f, lightPos.y - 0.034f, lightPos.x + 0.034f, lightPos.y + 0.034f), RecorderRed),
                (Rect(lightPos.x - 0.015f, lightPos.y - 0.015f, lightPos.x + 0.015f, lightPos.y + 0.015f), KMath.Hex("#FFC2B8")),
            };
            var ledMr = MeshKit.MakeRenderer("RecorderLight", go.transform,
                MeshKit.PolyMulti(ledPolys, Vector2.zero, "RecorderLight"),
                MeshKit.Alpha, order + 3);

            var pulse = EchoPulseFx.Make(go.transform, "ShrineBlink");
            pulse.AddBlink(glowMr, 0.05f, 1f, 5f, 0.4f);
            pulse.AddBlink(ledMr, 0.22f, 1f, 5f, 0.4f);

            return go.transform;
        }

        // ---------------- dashed outline helpers ----------------

        internal static void AddDashedLine(List<(Vector2[], Color)> into, Vector2 a, Vector2 b, float dash, float gap, float width, Color col)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 1e-4f) return;
            Vector2 dir = d / len;
            for (float s = 0f; s < len; s += dash + gap)
            {
                float e = Mathf.Min(s + dash, len);
                if (e - s > 0.015f) into.Add((Line(a + dir * s, a + dir * e, width), col));
            }
        }

        internal static void AddDashedRect(List<(Vector2[], Color)> into, float x0, float y0, float x1, float y1, float dash, float gap, float width, Color col)
        {
            AddDashedLine(into, new Vector2(x0, y0), new Vector2(x1, y0), dash, gap, width, col);
            AddDashedLine(into, new Vector2(x1, y0), new Vector2(x1, y1), dash, gap, width, col);
            AddDashedLine(into, new Vector2(x1, y1), new Vector2(x0, y1), dash, gap, width, col);
            AddDashedLine(into, new Vector2(x0, y1), new Vector2(x0, y0), dash, gap, width, col);
        }
    }
}
