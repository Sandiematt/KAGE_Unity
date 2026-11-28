using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The scratched photograph (SAN-143): an old sepia photograph, creased and stained, of three figures standing side by side in the ruined
    /// village: a tall man in the middle (Takashi) with his hands on the shoulders of two brothers, Kage on the left and Rem on the right.
    /// Someone has gouged out the faces of the tall man and Kage with a blade, down to the bare paper, and left Rem's face untouched.
    /// Static: nothing moves on it. Drawn flat, in the bible's silhouette style, from UI shapes.
    /// </summary>
    public sealed class PhotographDocument : DocumentArt
    {
        const float W = 640f, H = 520f;

        static readonly Color Border = KMath.Hex("#e1d6b8"), BorderDeep = KMath.Hex("#cdbf98"),
            SkyTop = KMath.Hex("#9d8e72"), SkyMid = KMath.Hex("#cbbb97"), SkyLow = KMath.Hex("#a99a77"),
            Hills = KMath.Hex("#85775a"), GroundTop = KMath.Hex("#6f634a"), GroundLow = KMath.Hex("#4a4232"),
            Hair = KMath.Hex("#1b150e"), Robe = KMath.Hex("#2a2217"), RobeLit = KMath.Hex("#3b3022"), Skin = KMath.Hex("#c6a47d"),
            Scraped = KMath.Hex("#ebe2c6"), Scratch = KMath.Hex("#34291e"), ScratchPale = KMath.Hex("#f7f1dc"), Stain = KMath.Hex("#6b4a22");

        public override Vector2 Size => new Vector2(720f, 600f);

        protected override void Build(RectTransform root)
        {
            // the photograph lies a little crooked
            var photo = Ui.Node(root, "Photo", (720f - W) / 2f, (600f - H) / 2f, W, H);
            photo.pivot = new Vector2(0.5f, 0.5f);
            photo.anchoredPosition = new Vector2((720f - W) / 2f + W / 2f, -((600f - H) / 2f + H / 2f));
            photo.localRotation = Quaternion.Euler(0f, 0f, -2.2f);

            Ui.Box(photo, 12f, 16f, W, H, new Color(0f, 0f, 0f, 0.5f), "Shadow");
            // the paper, its corners worn
            Ui.Shape(photo, 0, 0, W, H, new[]
            {
                new Vector2(0, 7), new Vector2(11, 0), new Vector2(W - 9, 3), new Vector2(W, 13), new Vector2(W - 3, H - 9),
                new Vector2(W - 14, H), new Vector2(9, H - 4), new Vector2(0, H - 14),
            }, Border, BorderDeep, BorderDeep, false, "Paper");

            // the picture: sky, far hills, a ruined house, the ground
            const float px = 36f, py = 34f, pw = 568f, ph = 380f, ground = 335f, feet = 402f;
            Ui.Shape(photo, 0, 0, W, H, Quad(px, py, pw, ph), SkyTop, SkyMid, SkyLow, false, "Sky");
            Ui.Shape(photo, 0, 0, W, H, new[] { new Vector2(px, 300), new Vector2(110, 268), new Vector2(205, 290), new Vector2(300, 250), new Vector2(400, 284), new Vector2(505, 258), new Vector2(px + pw, 288), new Vector2(px + pw, ground + 8), new Vector2(px, ground + 8) }, Hills, Hills, Hills, false, "Hills");
            // a burnt house far behind, roof fallen in on one side
            Ui.Shape(photo, 0, 0, W, H, new[] { new Vector2(66, ground + 4), new Vector2(66, 286), new Vector2(100, 262), new Vector2(122, 280), new Vector2(150, 270), new Vector2(150, ground + 4) }, KMath.Hex("#5d5240"), null, null, false, "House");
            Ui.Shape(photo, 0, 0, W, H, new[] { new Vector2(px, ground), new Vector2(px + pw, ground), new Vector2(px + pw, py + ph), new Vector2(px, py + ph) }, GroundTop, GroundLow, GroundLow, false, "Ground");

            // the figures, back to front: the tall man, then the brothers in front of his hands
            Figure(photo, 320f, feet, tall: true);
            Arm(photo, new Vector2(274, 178), new Vector2(200, 244));
            Arm(photo, new Vector2(366, 178), new Vector2(446, 280));
            Figure(photo, 170f, feet, tall: false, head: new Vector2(170f, 226f), shoulderY: 248f, bodyHalf: 32f, color: KMath.Hex("#3b2e24"), headR: 19f);
            Figure(photo, 470f, feet, tall: false, head: new Vector2(470f, 262f), shoulderY: 282f, bodyHalf: 26f, color: KMath.Hex("#4a3a2c"), headR: 17f);

            // Rem's face, untouched
            var rem = new Vector2(470f, 262f);
            Ui.Disc(photo, rem.x, rem.y, 17f, Skin);
            Ui.Shape(photo, 0, 0, W, H, new[] { new Vector2(rem.x - 19, rem.y + 1), new Vector2(rem.x - 16, rem.y - 14), new Vector2(rem.x, rem.y - 21), new Vector2(rem.x + 16, rem.y - 14), new Vector2(rem.x + 19, rem.y + 1), new Vector2(rem.x + 11, rem.y - 8), new Vector2(rem.x - 11, rem.y - 8) }, Hair, null, null, false, "RemHair");
            Ui.Disc(photo, rem.x - 6f, rem.y + 1f, 2.1f, Hair);
            Ui.Disc(photo, rem.x + 6f, rem.y + 1f, 2.1f, Hair);
            Ui.Line(photo, new[] { new Vector2(rem.x - 4f, rem.y + 10f), new Vector2(rem.x, rem.y + 11.5f), new Vector2(rem.x + 4f, rem.y + 10f) }, 1.6f, KMath.Hex("#6b4a38"));

            // the tall man's and Kage's faces, scraped to the bare paper and cut over with a blade
            Gouge(photo, new Vector2(320f, 130f), 24f, 1);
            Gouge(photo, new Vector2(170f, 226f), 19f, 2);

            // age: the folds, stains, a darker edge round the picture
            Ui.Box(photo, 318f, 0f, 2.5f, H, new Color(1f, 0.98f, 0.9f, 0.32f), "FoldLight");
            Ui.Box(photo, 320.5f, 0f, 3f, H, new Color(0.2f, 0.12f, 0.04f, 0.16f), "FoldShade");
            Ui.Box(photo, 0f, 258f, W, 2f, new Color(1f, 0.98f, 0.9f, 0.22f), "CreaseLight");
            Ui.Box(photo, 0f, 260f, W, 2.5f, new Color(0.2f, 0.12f, 0.04f, 0.13f), "CreaseShade");
            Ui.Glow(photo, 90f, 438f, 80f, Ui.A(Stain, 0.22f), 1.5f);
            Ui.Glow(photo, 560f, 60f, 95f, Ui.A(Stain, 0.2f), 1.6f);
            Ui.Glow(photo, 520f, 470f, 70f, Ui.A(Stain, 0.14f), 1.4f);
            Ui.Stroke(photo, 0, 0, W, H, Quad(px, py, pw, ph), 2.5f, Ui.A(KMath.Hex("#4b3a22"), 0.55f), 0f, "PictureEdge");
            // a bent corner at the top right
            Ui.Shape(photo, 0, 0, W, H, new[] { new Vector2(W - 70, 2), new Vector2(W - 6, 4), new Vector2(W - 4, 66) }, KMath.Hex("#bfb18a"), KMath.Hex("#a99a72"), KMath.Hex("#a99a72"), false, "BentCorner");
        }

        public override void Apply(in DialogueBoxView view, float t) { }

        static Vector2[] Quad(float x, float y, float w, float h) => new[] { new Vector2(x, y), new Vector2(x + w, y), new Vector2(x + w, y + h), new Vector2(x, y + h) };

        /// <summary>An arm: the tall man's hand on a brother's shoulder.</summary>
        static void Arm(Transform parent, Vector2 from, Vector2 to) =>
            Ui.Line(parent, new[] { from, Vector2.Lerp(from, to, 0.55f) + new Vector2(0f, 10f), to }, 17f, Robe);

        /// <summary>A standing figure's body and hair; its face is drawn by the caller. The tall man by default.</summary>
        static void Figure(Transform p, float cx, float feet, bool tall, Vector2? head = null, float shoulderY = 165f, float bodyHalf = 52f, Color? color = null, float headR = 24f)
        {
            Color body = color ?? Robe;
            var h = head ?? new Vector2(cx, 130f);
            float sy = shoulderY;
            if (tall)
            {
                Ui.Shape(p, 0, 0, W, H, new[] { new Vector2(cx - 52, sy), new Vector2(cx + 52, sy), new Vector2(cx + 74, sy + 86), new Vector2(cx + 80, feet), new Vector2(cx - 80, feet), new Vector2(cx - 74, sy + 86) }, body, KMath.Hex("#1d170f"), KMath.Hex("#1d170f"), false, "TallBody");
                Ui.Shape(p, 0, 0, W, H, new[] { new Vector2(cx - 20, sy), new Vector2(cx + 20, sy), new Vector2(cx, sy + 52) }, KMath.Hex("#8d7c5c"), null, null, false, "Collar");
                Ui.Shape(p, 0, 0, W, H, new[] { new Vector2(cx - 68, sy + 100), new Vector2(cx + 68, sy + 100), new Vector2(cx + 70, sy + 116), new Vector2(cx - 70, sy + 116) }, KMath.Hex("#4e3d28"), null, null, false, "Sash");
                // shoulder plates and a topknot
                Ui.Shape(p, 0, 0, W, H, new[] { new Vector2(cx - 60, sy - 4), new Vector2(cx - 18, sy - 9), new Vector2(cx - 22, sy + 24), new Vector2(cx - 64, sy + 27) }, RobeLit, null, null, false, "PlateL");
                Ui.Shape(p, 0, 0, W, H, new[] { new Vector2(cx + 60, sy - 4), new Vector2(cx + 18, sy - 9), new Vector2(cx + 22, sy + 24), new Vector2(cx + 64, sy + 27) }, RobeLit, null, null, false, "PlateR");
                Ui.Disc(p, h.x, h.y - headR - 4f, 9f, Hair);
                Ui.Shape(p, 0, 0, W, H, new[] { new Vector2(h.x - headR - 2, h.y), new Vector2(h.x - headR + 2, h.y - headR - 2), new Vector2(h.x, h.y - headR - 8), new Vector2(h.x + headR - 2, h.y - headR - 2), new Vector2(h.x + headR + 2, h.y) }, Hair, null, null, false, "HairCap");
            }
            else
            {
                Ui.Shape(p, 0, 0, W, H, new[] { new Vector2(cx - bodyHalf, sy), new Vector2(cx + bodyHalf, sy), new Vector2(cx + bodyHalf + 8, sy + 54), new Vector2(cx + bodyHalf + 12, feet), new Vector2(cx - bodyHalf - 12, feet), new Vector2(cx - bodyHalf - 8, sy + 54) }, body, KMath.Hex("#1d170f"), KMath.Hex("#1d170f"), false, "Body");
                Ui.Box(p, cx - bodyHalf - 6f, sy + 62f, bodyHalf * 2f + 12f, 9f, KMath.Hex("#5c4833"), "Belt");
                Ui.Shape(p, 0, 0, W, H, new[] { new Vector2(h.x - headR - 1, h.y + 2), new Vector2(h.x - headR + 2, h.y - headR + 2), new Vector2(h.x, h.y - headR - 5), new Vector2(h.x + headR - 2, h.y - headR + 2), new Vector2(h.x + headR + 1, h.y + 2) }, Hair, null, null, false, "HairCap");
                if (cx < 300f) Ui.Line(p, new[] { new Vector2(h.x + headR - 4, h.y - 8), new Vector2(h.x + headR + 16, h.y + 8), new Vector2(h.x + headR + 12, h.y + 36) }, 6f, Hair);       // Kage's tied hair
            }
        }

        /// <summary>A face scraped off a photograph: bare paper with blade cuts across it, running a little past the head.</summary>
        static void Gouge(Transform p, Vector2 c, float r, int seed)
        {
            Ui.Disc(p, c.x, c.y, r, Scraped);
            Ui.Disc(p, c.x - r * 0.25f, c.y + r * 0.2f, r * 0.7f, Ui.A(KMath.Hex("#d9ceb0"), 0.7f));
            // flakes of lifted emulsion round the wound
            for (int i = 0; i < 6; i++)
            {
                float a = (i / 6f + DocumentArt.Hash(seed * 17 + i) * 0.1f) * Mathf.PI * 2f;
                Ui.Disc(p, c.x + Mathf.Cos(a) * (r + 3f), c.y + Mathf.Sin(a) * (r + 3f), 2f + 2.5f * DocumentArt.Hash(seed * 31 + i), Scraped);
            }
            for (int i = 0; i < 9; i++)
            {
                float a = (0.15f + 0.11f * i + 0.45f * DocumentArt.Hash(seed * 53 + i)) * Mathf.PI;       // mostly slanting down to the left, as a hand cuts
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var n = new Vector2(-d.y, d.x);
                float reach = r * (1.25f + 0.45f * DocumentArt.Hash(seed * 71 + i));
                Vector2 off = n * ((DocumentArt.Hash(seed * 97 + i) - 0.5f) * r * 1.3f);
                var a0 = c + off - d * reach;
                var a1 = c + off + d * reach;
                var mid = Vector2.Lerp(a0, a1, 0.5f) + n * ((DocumentArt.Hash(seed * 11 + i) - 0.5f) * 5f);
                bool pale = i % 3 == 2;
                Ui.Line(p, new[] { a0, mid, a1 }, pale ? 1.7f : 2.5f, pale ? ScratchPale : Scratch);
            }
        }
    }
}
