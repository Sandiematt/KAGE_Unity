using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Yūrei Armor's light: the ghost that will not leave it. A broken halo of cold fire turns behind his head; a spirit dragon the colour of his soul lies in
    /// one coil round him, behind his shoulder and in front of his thighs; scraps of the shroud come loose when he moves and sail down; a seal lies on the
    /// ground under his feet. It is painted solid on a rim of ink, so it shows on a bright stage and on a dark one. Only the hottest line of each is light.
    /// (It was gold while the armour was a crane's; the armour is a ghost since 2026-12-29.)
    /// </summary>
    public sealed partial class ArmorAura
    {
        static readonly Color YureiInk = new(0.020f, 0.028f, 0.055f);
        static readonly Color YureiSoul = new(0.42f, 0.80f, 0.98f);
        static readonly Color YureiFrost = new(0.86f, 0.97f, 1f);
        static readonly Color YureiDeep = new(0.19f, 0.42f, 0.74f);
        static readonly Color YureiHot = new(0.95f, 1f, 1f);
        static readonly Color YureiVeil = new(0.93f, 0.975f, 1f);
        static readonly Color YureiShade = new(0.62f, 0.76f, 0.88f);
        static readonly Color YureiGlow = new(0.30f, 0.72f, 1f);

        const float YureiRound = Mathf.PI * 2f;

        partial void DrawYurei()
        {
            YureiSeal();
            YureiHalo();
            YureiCoil();
            YureiPlumes();
        }

        /// <summary>What a parry adds, from 1 at the catch to nothing a moment later. Dimmed for whoever asked for fewer flashes.</summary>
        float YureiBurst(float fall) => Mathf.Exp(-Mathf.Min(sinceParry, 9f) * fall) * (GameFeel.reduceFlash ? 0.35f : 1f);

        // ---------------------------------------------------------------- the halo
        // Straight down it is open, where his neck and shoulders stand. The opening stays; the rays and the beads turn through it.
        const float YureiOpen = 0.62f;                                          // radians to either side of straight down
        static float YureiFromBelow(float angle) => Mathf.Abs(Mathf.Repeat(angle + Mathf.PI * 1.5f, YureiRound) - Mathf.PI);

        void YureiHalo()
        {
            Ring(0.345f * Scale, out var c, out var across, out var over);
            Vector2 Ray(float a) => across * Mathf.Cos(a) + over * Mathf.Sin(a);
            float live = Mathf.Lerp(0.62f, 1f, awake) * (1f + 0.2f * surge), solid = Mathf.Min(1f, live), burst = YureiBurst(5f);
            float turned = time * 0.22f;
            Vfx.SoftBlob(back, c, Mathf.Abs(across.x) * 1.42f, over.y * 1.42f, YureiGlow.WithA(0.10f * live), 0.35f, 40);

            // two rails, each on its ink, that run out into points at the opening
            Color deep = YureiInk.WithA(0.86f), thin = YureiInk.WithA(0.70f), rail = YureiSoul.WithA(0.9f * solid);
            YureiArc(backInk, c, across, over, 0.905f, 1.125f, YureiOpen - 0.05f, deep, deep);
            YureiArc(backInk, c, across, over, 0.775f, 0.850f, YureiOpen + 0.16f, thin, thin);
            YureiArc(backInk, c, across, over, 0.945f, 1.085f, YureiOpen, YureiSoul.WithA(solid), YureiDeep.WithA(solid));
            YureiArc(backInk, c, across, over, 0.795f, 0.832f, YureiOpen + 0.20f, rail, rail);

            // the white-hot line: a light that walks round the ring
            const int Steps = 72;
            back.Break();
            for (int i = 0; i <= Steps; i++)
            {
                float a = -Mathf.PI * 0.5f + Mathf.Lerp(YureiOpen + 0.06f, YureiRound - YureiOpen - 0.06f, i / (float)Steps);
                float w = 0.5f + 0.5f * Mathf.Cos(a - time * 0.8f);
                w = Mathf.Max(w * w * w, burst);
                float half = (0.010f + 0.022f * w) * Mathf.Clamp01(Mathf.Min(i, Steps - i) / (float)Steps * YureiRound / 0.5f);
                Vector2 ray = Ray(a);
                Color hot = YureiHot.WithA((0.35f + 0.65f * w) * live);
                back.Add(c + ray * (1.018f - half), c + ray * (1.018f + half), hot, hot);
            }
            back.Break();

            // 36 rays: six long, six of middle length, the rest short
            for (int i = 0; i < 36; i++)
            {
                float a = turned + i * (YureiRound / 36f), open = Mathf.Clamp01((YureiFromBelow(a) - YureiOpen - 0.02f) / 0.22f);
                if (open <= 0f) continue;
                bool great = i % 6 == 0, middle = i % 3 == 0;
                float length = (great ? 0.25f : middle ? 0.15f : 0.085f) * open * (Mathf.Lerp(0.72f, 1f, awake) + 0.25f * burst);
                float half = great ? 0.030f : middle ? 0.021f : 0.015f;
                Vector2 ray = Ray(a), side = Ray(a + Mathf.PI * 0.5f), foot = c + ray * 1.115f;
                Color gold = YureiSoul.WithA(solid);
                backInk.AddTriangle(foot - ray * 0.03f - side * (half + 0.016f), foot - ray * 0.03f + side * (half + 0.016f), foot + ray * (length + 0.05f),
                                    deep, deep, deep);
                backInk.AddTriangle(foot - side * half, foot + side * half, foot + ray * length, gold, gold, YureiFrost.WithA(solid));
            }

            // twelve beads between the rails, turning the other way
            for (int i = 0; i < 12; i++)
            {
                float a = i * (YureiRound / 12f) - turned * 1.6f, open = Mathf.Clamp01((YureiFromBelow(a) - YureiOpen - 0.12f) / 0.2f);
                if (open <= 0f) continue;
                Vector2 ray = Ray(a), side = Ray(a + Mathf.PI * 0.5f) * 0.8f, p = c + ray * 0.88f;
                float size = 0.028f * open, rim = size + 0.018f;
                Color ink = YureiInk.WithA(0.8f), pale = YureiFrost.WithA(solid), gold = YureiSoul.WithA(solid);
                backInk.AddTriangle(p - side * rim, p + ray * rim, p + side * rim, ink, ink, ink);
                backInk.AddTriangle(p - side * rim, p - ray * rim, p + side * rim, ink, ink, ink);
                backInk.AddTriangle(p - side * size, p + ray * size, p + side * size, pale, pale, pale);
                backInk.AddTriangle(p - side * size, p - ray * size, p + side * size, gold, gold, gold);
            }
        }

        /// <summary>A band of a ring from one side of its opening to the other, pointed at both ends.</summary>
        static void YureiArc(Ribbon layer, Vector2 c, Vector2 across, Vector2 over, float inner, float outer, float open, Color inside, Color outside)
        {
            const int Steps = 72;
            float middle = (inner + outer) * 0.5f, half = (outer - inner) * 0.5f;
            layer.Break();
            for (int i = 0; i <= Steps; i++)
            {
                float a = -Mathf.PI * 0.5f + Mathf.Lerp(open, YureiRound - open, i / (float)Steps);
                float k = Mathf.Clamp01(Mathf.Min(i, Steps - i) / (float)Steps * (YureiRound - 2f * open) / 0.5f);
                float w = half * k * (2f - k);
                Vector2 ray = across * Mathf.Cos(a) + over * Mathf.Sin(a);
                layer.Add(c + ray * (middle - w), c + ray * (middle + w), inside, outside);
            }
            layer.Break();
        }

        // ---------------------------------------------------------------- the dragon
        // One coil, laid out by hand: the head behind his shoulder, the neck bent back from it, the body behind his waist, across his thighs and round
        // behind his calves. (metres ahead of his hips, metres above them, 1 in front of him and -1 behind)
        static readonly Vector3[] YureiPath =
        {
            new(-0.60f,0.63f,-1f), new(-0.78f,0.66f,-1f), new(-0.90f,0.50f,-1f), new(-0.74f,0.24f,-1f), new(-0.26f,0.10f,-1f), new(0.20f,0.05f,-1f),
            new(0.46f,-0.05f,-0.3f), new(0.41f,-0.21f,1f), new(0.10f,-0.27f,1f), new(-0.26f,-0.29f,1f), new(-0.49f,-0.39f,0.3f), new(-0.40f,-0.56f,-1f),
            new(-0.06f,-0.61f,-1f), new(0.28f,-0.55f,-1f), new(0.50f,-0.40f,-1f),
        };
        const int YureiParts = 84, YureiLags = 10;
        readonly Vector2[] yureiLine = new Vector2[YureiParts + 1], yureiSpine = new Vector2[YureiParts + 1], yureiLag = new Vector2[YureiLags];
        readonly bool[] yureiAhead = new bool[YureiParts + 1];
        float yureiFace = 1f;
        Vector2 yureiUp = Vector2.up;

        // Half the thickness of the body, metres at scale 1, from the neck (0) to the tip of the tail (1).
        static float YureiGirth(float u) =>
            (0.036f + 0.016f * Mathf.Sin(Mathf.Min(1f, u / 0.6f) * Mathf.PI)) * Mathf.Pow(Mathf.Min(1f, Mathf.Max(0f, 1f - u) / 0.55f), 0.8f);

        Vector3 YureiKnot(int k)
        {
            k = Mathf.Clamp(k, 0, YureiPath.Length - 1);
            var p = YureiPath[k];
            float free = Mathf.Max(0f, 1f - k / 3f);                             // the head moves more than the coil
            return new Vector3(p.x * (1f + 0.06f * surge) + 0.020f * Mathf.Sin(time * 0.7f + k * 0.9f) + 0.05f * surge * free,
                               p.y + 0.022f * Mathf.Sin(time * 0.9f + k * 0.7f) + 0.05f * surge * free, p.z);
        }

        void YureiCoil()
        {
            float size = Scale;
            // It trails him: every part follows where his hips were a moment before the part in front of it.
            float ease = 1f - Mathf.Exp(-delta / 0.03f);
            if (fresh)
            {
                yureiFace = Face;
                yureiUp = Vector2.up;
                for (int k = 0; k < YureiLags; k++) yureiLag[k] = Hips;
            }
            yureiLag[0] = Hips;
            for (int k = 1; k < YureiLags; k++)
            {
                Vector2 off = Vector2.Lerp(yureiLag[k], yureiLag[k - 1], ease) - Hips;
                yureiLag[k] = Hips + Vector2.ClampMagnitude(off, 0.26f * size * k / (YureiLags - 1f));
            }
            // Where he turns round the coil swings through, it does not jump. It leans with him by less than half.
            yureiFace = Mathf.MoveTowards(yureiFace, Face, delta * 9f);
            Vector2 lean = Up.y > 0.2f ? Vector2.Lerp(Vector2.up, Up, 0.4f).normalized : Vector2.up;
            yureiUp = Vector2.Lerp(yureiUp, lean, 1f - Mathf.Exp(-delta / 0.12f)).normalized;
            Vector2 up = yureiUp, ahead = new Vector2(up.y, -up.x) * yureiFace;

            int last = YureiPath.Length - 1;
            for (int i = 0; i <= YureiParts; i++)
            {
                float u = i / (float)YureiParts, at = u * last;
                int k = Mathf.Min(last - 1, (int)at);
                float f = at - k;
                Vector3 a = YureiKnot(k - 1), b = YureiKnot(k), c = YureiKnot(k + 1), d = YureiKnot(k + 2);
                Vector3 p = b + 0.5f * f * (c - a + f * (2f * a - 5f * b + 4f * c - d + f * (3f * (b - c) + d - a)));
                p.y += 0.014f * Mathf.Sin(u * 26f - time * 2.3f) * Mathf.Min(1f, u * 6f);
                float then = u * (YureiLags - 1f);
                int l = Mathf.Min(YureiLags - 2, (int)then);
                Vector2 q = Vector2.Lerp(yureiLag[l], yureiLag[l + 1], then - l) + ahead * (p.x * size) + up * (p.y * size);
                q.y = Mathf.Max(q.y, Deck + 0.035f * size);
                yureiLine[i] = q;
                yureiAhead[i] = p.z >= 0f;
            }
            float turn = yureiFace < 0f ? -1f : 1f;                               // the side its back is on
            for (int i = 0; i <= YureiParts; i++)
            {
                Vector2 along = yureiLine[Mathf.Max(0, i - 1)] - yureiLine[Mathf.Min(YureiParts, i + 1)];
                yureiSpine[i] = along.sqrMagnitude > 1e-9f ? Vector2.Perpendicular(along).normalized * turn : Vector2.up;
            }

            // On his back, or rolling, there is no room for it: it goes thin.
            float room = Mathf.Clamp01(((Head.y - Deck) / size - 0.45f) / 0.45f);
            float wake = Mathf.Lerp(0.6f, 1f, awake) * room;
            if (wake <= 0.01f) return;
            YureiBeast(backInk, back, false, wake, size);
            YureiBeast(frontInk, front, true, wake * Mathf.Lerp(0.72f, 1f, awake), size);
        }

        /// <summary>The parts of the dragon behind him, or those in front of him, into one pair of layers.</summary>
        void YureiBeast(Ribbon ink, Ribbon light, bool ahead, float alpha, float size)
        {
            Color dark = YureiInk.WithA(0.92f * alpha), gold = YureiSoul.WithA(0.95f * alpha), pale = YureiFrost.WithA(alpha), bronze = YureiDeep.WithA(0.95f * alpha);
            // flames along its back, under the body
            for (int i = 4; i < YureiParts - 6; i += 3)
            {
                if (yureiAhead[i] != ahead) continue;
                Vector2 p = yureiLine[i], n = yureiSpine[i], tail = (yureiLine[i + 1] - yureiLine[i - 1]).normalized;
                float w = YureiGirth(i / (float)YureiParts) * size, f = w * 1.5f + 0.006f * size;
                Vector2 a = p + n * (w * 0.6f) - tail * w, b = p + n * (w * 0.6f) + tail * (w * 0.9f), tip = p + n * (w + f) + tail * (f * 1.35f);
                ink.AddTriangle(a, b, tip, dark, dark, dark);
                ink.AddTriangle(Vector2.Lerp(a, tip, 0.35f), Vector2.Lerp(b, tip, 0.5f), Vector2.Lerp(b, tip, 0.97f), gold, gold, pale);
            }
            YureiStrip(ink, ahead, -1f, 1f, 0.007f * size, size, dark, dark);
            YureiStrip(ink, ahead, 0.62f, 1f, 0f, size, gold, pale);
            // plates down its belly, each a little apart from the next
            for (int i = 2; i < YureiParts - 4; i += 2)
            {
                if (yureiAhead[i] != ahead) continue;
                float w0 = YureiGirth(i / (float)YureiParts) * size, w1 = YureiGirth((i + 1.72f) / YureiParts) * size;
                Vector2 p = yureiLine[i], q = Vector2.Lerp(yureiLine[i + 1], yureiLine[i + 2], 0.72f), m0 = -yureiSpine[i], m1 = -yureiSpine[i + 1];
                Vector2 inner = p + m0 * (w0 * 0.12f), outer = q + m1 * (w1 * 0.95f);
                ink.AddTriangle(inner, p + m0 * (w0 * 0.95f), outer, bronze, gold, gold);
                ink.AddTriangle(inner, outer, q + m1 * (w1 * 0.30f), bronze, gold, bronze);
            }
            // one light runs down its back
            light.Break();
            for (int i = 0; i <= YureiParts; i++)
            {
                if (!YureiJoins(i, ahead)) { light.Break(); continue; }
                float g = 0.5f + 0.5f * Mathf.Cos(i / (float)YureiParts * 7.5f - time * 2.4f);
                g *= g; g *= g;
                float w = YureiGirth(i / (float)YureiParts) * size * 0.8f;
                Color hot = YureiHot.WithA(g * alpha * (0.55f + 0.45f * awake));
                light.Add(yureiLine[i] + yureiSpine[i] * (w - 0.004f * g * size), yureiLine[i] + yureiSpine[i] * (w + 0.006f * g * size), hot, hot);
            }
            light.Break();
            if (yureiAhead[0] == ahead) YureiHead(ink, light, alpha, size);
        }

        // A part belongs to a side when it or a neighbour lies there, so the body closes where it passes round him.
        bool YureiJoins(int i, bool ahead) =>
            yureiAhead[i] == ahead || yureiAhead[Mathf.Max(0, i - 1)] == ahead || yureiAhead[Mathf.Min(YureiParts, i + 1)] == ahead;

        void YureiStrip(Ribbon layer, bool ahead, float lo, float hi, float grow, float size, Color low, Color high)
        {
            layer.Break();
            for (int i = 0; i <= YureiParts; i++)
            {
                if (!YureiJoins(i, ahead)) { layer.Break(); continue; }
                float w = YureiGirth(i / (float)YureiParts) * size;
                Vector2 p = yureiLine[i], n = yureiSpine[i];
                layer.Add(p + n * (w * lo - grow), p + n * (w * hi + grow), low, high);
            }
            layer.Break();
        }

        // The head in profile, in its own measure: x along the muzzle, y up over the brow, 1 is about the length of the skull.
        static readonly Vector2[] YureiSkull =
        {
            new(-0.45f,-0.05f), new(-0.34f,0.36f), new(-0.05f,0.54f), new(0.20f,0.46f), new(0.36f,0.32f), new(0.62f,0.30f), new(0.84f,0.42f), new(1.04f,0.36f),
            new(1.16f,0.18f), new(1.10f,0.02f), new(0.80f,-0.02f), new(0.45f,0f), new(0.12f,-0.12f), new(-0.20f,-0.26f),
        };
        static readonly Vector2[] YureiJaw =
        {
            new(-0.20f,-0.10f), new(0.14f,-0.14f), new(0.50f,-0.12f), new(0.84f,-0.18f), new(1.00f,-0.30f), new(0.88f,-0.42f), new(0.50f,-0.44f),
            new(0.10f,-0.42f), new(-0.25f,-0.30f),
        };
        static readonly Vector2[] YureiBrow = { new(-0.22f,0.34f), new(-0.03f,0.47f), new(0.18f,0.40f), new(0.32f,0.27f), new(0.10f,0.31f) };
        static readonly Vector2[] YureiMuzzle =
            { new(0.40f,0.24f), new(0.62f,0.24f), new(0.84f,0.35f), new(1.02f,0.30f), new(1.08f,0.18f), new(0.86f,0.20f), new(0.62f,0.16f) };
        static readonly Vector2[] YureiChin = { new(-0.10f,-0.27f), new(0.40f,-0.30f), new(0.86f,-0.30f), new(0.60f,-0.37f), new(0.10f,-0.36f) };
        // The mane, four locks: root, bend, tip. The third number is half the width at the root.
        static readonly Vector3[] YureiMane =
        {
            new(-0.25f,0.30f,0.17f), new(-0.75f,0.46f), new(-1.25f,0.26f), new(-0.30f,0.10f,0.18f), new(-0.85f,0.12f), new(-1.30f,-0.16f),
            new(-0.28f,-0.12f,0.17f), new(-0.70f,-0.24f), new(-1.02f,-0.56f), new(-0.10f,-0.24f,0.13f), new(-0.36f,-0.48f), new(-0.55f,-0.86f),
        };

        Vector2 yureiAt, yureiAlong, yureiOver;                                   // the head's own place and axes in this frame
        Vector2 YureiOnHead(float x, float y) => yureiAt + yureiAlong * x + yureiOver * y;
        Vector2 YureiOnHead(Vector2 p) => yureiAt + yureiAlong * p.x + yureiOver * p.y;

        void YureiHead(Ribbon ink, Ribbon light, float alpha, float size)
        {
            Vector2 along = yureiLine[0] - yureiLine[3];
            along = along.sqrMagnitude > 1e-8f ? along.normalized : new Vector2(Face, 0f);
            yureiAt = yureiLine[0];
            yureiAlong = along * (0.135f * size);
            yureiOver = yureiSpine[1] * (0.135f * size);
            Color dark = YureiInk.WithA(0.95f * alpha), gold = YureiSoul.WithA(0.97f * alpha), pale = YureiFrost.WithA(alpha), bronze = YureiDeep.WithA(0.97f * alpha);

            float breath = 0.05f * Mathf.Sin(time * 1.7f);
            for (int i = 0; i < YureiMane.Length; i += 3)
            {
                Vector2 root = YureiMane[i], bend = YureiMane[i + 1], tip = (Vector2)YureiMane[i + 2] + new Vector2(0f, breath * (2f + YureiMane[i + 2].y));
                float w = YureiMane[i].z;
                YureiHorn(ink, root, bend, tip, w + 0.05f, dark, dark);
                YureiHorn(ink, root, bend, Vector2.Lerp(bend, tip, 0.9f), w * 0.45f, bronze, gold);
            }
            YureiFan(ink, new Vector2(0.20f, 0.12f), YureiSkull, dark);
            YureiFan(ink, new Vector2(0.35f, -0.26f), YureiJaw, dark);
            YureiHorn(ink, new(-0.12f,0.40f), new(-0.45f,0.86f), new(-1.12f,0.98f), 0.13f, dark, dark);
            YureiHorn(ink, new(-0.12f,0.42f), new(-0.45f,0.86f), new(-1.05f,0.965f), 0.075f, gold, pale);
            YureiHorn(ink, new(0.02f,0.44f), new(-0.10f,0.80f), new(-0.50f,1.02f), 0.09f, dark, dark);
            YureiHorn(ink, new(0.02f,0.46f), new(-0.10f,0.79f), new(-0.46f,1.00f), 0.045f, bronze, gold);
            YureiFan(ink, new Vector2(0.08f, 0.40f), YureiBrow, pale);
            YureiFan(ink, new Vector2(0.75f, 0.27f), YureiMuzzle, gold);
            YureiFan(ink, new Vector2(0.35f, -0.33f), YureiChin, gold);
            // two fangs, and the eye
            ink.AddTriangle(YureiOnHead(0.92f,0.02f), YureiOnHead(0.80f,0f), YureiOnHead(0.85f,-0.15f), pale, pale, pale);
            ink.AddTriangle(YureiOnHead(0.60f,0.01f), YureiOnHead(0.50f,0f), YureiOnHead(0.54f,-0.10f), pale, pale, pale);
            Color eye = YureiHot.WithA(alpha);
            light.AddTriangle(YureiOnHead(0.16f,0.20f), YureiOnHead(0.42f,0.17f), YureiOnHead(0.22f,0.08f), eye, eye, eye);
            Glint(light, YureiOnHead(0.27f,0.15f), 0.030f * size, YureiHot.WithA(0.8f * alpha));

            float sway = 0.16f * Mathf.Sin(time * 2.6f);
            YureiWhisker(ink, new(1.02f,0.10f), new(1.32f,0.02f + sway * 0.4f), new(1.42f,-0.30f + sway), new(1.05f,-0.82f - sway), 0.010f * size, pale);
            YureiWhisker(ink, new(0.86f,0.06f), new(1.02f,-0.10f), new(0.98f,-0.46f - sway), new(0.70f,-0.80f - sway * 0.6f), 0.008f * size, gold);
        }

        void YureiFan(Ribbon layer, Vector2 middle, Vector2[] outline, Color colour)
        {
            Vector2 c = YureiOnHead(middle);
            for (int i = 0; i < outline.Length; i++)
                layer.AddTriangle(c, YureiOnHead(outline[i]), YureiOnHead(outline[(i + 1) % outline.Length]), colour, colour, colour);
        }

        void YureiHorn(Ribbon layer, Vector2 a, Vector2 b, Vector2 c, float w, Color root, Color edge)
        {
            layer.Break();
            for (int i = 0; i <= 8; i++)
            {
                float t = i / 8f, v = 1f - t;
                Vector2 p = v * v * a + 2f * v * t * b + t * t * c;
                Vector2 n = Vector2.Perpendicular(v * (b - a) + t * (c - b)).normalized * (w * Mathf.Pow(v, 0.8f) + 0.004f);
                layer.Add(YureiOnHead(p - n), YureiOnHead(p + n), root, edge);
            }
            layer.Break();
        }

        void YureiWhisker(Ribbon layer, Vector2 a, Vector2 b, Vector2 c, Vector2 d, float w, Color colour)
        {
            points.Clear();
            for (int i = 0; i <= 12; i++)
            {
                float t = i / 12f, v = 1f - t;
                points.Add(YureiOnHead(v * v * v * a + 3f * v * v * t * b + 3f * v * t * t * c + t * t * t * d));
            }
            Vfx.SoftLine(layer, points, w, w * 0.25f, colour);
        }

        // ---------------------------------------------------------------- the seal on the ground
        void YureiSeal()
        {
            float size = Scale, near = Mathf.Clamp01(1f - Lift / (0.7f * size));
            if (near <= 0.01f) return;
            float burst = YureiBurst(3.2f), shine = near * (Mathf.Lerp(0.34f, 0.62f, awake) + 0.25f * surge + 0.9f * burst), solid = Mathf.Min(1f, shine);
            Vector2 c = new(Feet.x, Deck), half = new(0.70f * size, 0.098f * size);
            Color ink = YureiInk.WithA(0.34f * near), gold = YureiSoul.WithA(solid), pale = YureiFrost.WithA(solid);
            Vfx.SoftBlob(back, c, half.x * 1.02f, half.y * 1.02f, YureiGlow.WithA(0.13f * shine), 0.2f, 40);
            YureiEllipse(backInk, c, half, 1f, 0.030f, ink);
            YureiEllipse(backInk, c, half, 1f, 0.014f, gold);
            YureiEllipse(backInk, c, half, 0.90f, 0.022f, ink);
            YureiEllipse(backInk, c, half, 0.90f, 0.006f, gold);
            YureiEllipse(backInk, c, half, 0.50f, 0.026f, ink);
            YureiEllipse(backInk, c, half, 0.50f, 0.010f, gold);
            Vector2 At(float a, float r) => c + new Vector2(Mathf.Cos(a) * half.x * r, Mathf.Sin(a) * half.y * r);
            float turned = time * 0.16f;
            for (int i = 0; i < 10; i++)
            {
                float a = turned + i * (YureiRound / 10f), h = YureiRound / 10f * 0.27f;
                backInk.AddTriangle(At(a, 0.55f), At(a - h * 1.35f, 0.68f), At(a, 0.88f), ink, ink, ink);
                backInk.AddTriangle(At(a, 0.55f), At(a + h * 1.35f, 0.68f), At(a, 0.88f), ink, ink, ink);
                backInk.AddTriangle(At(a, 0.57f), At(a - h, 0.68f), At(a, 0.85f), gold, gold, pale);
                backInk.AddTriangle(At(a, 0.57f), At(a + h, 0.68f), At(a, 0.85f), gold, gold, pale);
            }
            // A parry lights the rim, and a ring runs out from it.
            if (burst > 0.03f) YureiEllipse(back, c, half, 1f, 0.015f, YureiHot.WithA(burst * near));
            if (sinceParry < 0.55f)
            {
                float q = 1f - sinceParry / 0.55f;
                YureiEllipse(back, c, half, 1f + 0.42f * (1f - q * q), 0.03f * q, YureiGlow.WithA(q * near * (GameFeel.reduceFlash ? 0.4f : 1f)));
            }
            // A foot that comes down hard leaves a small ring where it stood.
            if (sinceStep < 0.42f && stepWeight > 0.4f)
            {
                float q = 1f - sinceStep / 0.42f, r = (0.12f + 0.24f * stepWeight * (1f - q * q)) * size;
                Vector2 small = new(r, r * 0.15f);
                YureiEllipse(backInk, stepAt, small, 1f, 0.09f * q, YureiInk.WithA(0.40f * q));
                YureiEllipse(backInk, stepAt, small, 1f, 0.05f * q, YureiFrost.WithA(0.85f * q));
            }
        }

        static void YureiEllipse(Ribbon layer, Vector2 c, Vector2 half, float radius, float width, Color colour)
        {
            layer.Break();
            for (int i = 0; i <= 64; i++)
            {
                float a = i * (YureiRound / 64f);
                Vector2 ray = new(Mathf.Cos(a) * half.x, Mathf.Sin(a) * half.y);
                layer.Add(c + ray * (radius - width), c + ray * (radius + width), colour, colour);
            }
            layer.Break();
        }

        // ---------------------------------------------------------------- the scraps of the shroud
        struct YureiPlume
        {
            public Vector2 at, speed;
            public float age, life, size, phase, lean;
            public bool down;
        }
        const int YureiMost = 9;
        readonly YureiPlume[] yureiPlumes = new YureiPlume[YureiMost];
        float yureiDue;
        int yureiCount;
        Vector2 yureiHem;

        // A number between 0 and 1 for the n-th scrap, the same every time.
        static float YureiChance(int n, float salt) => Mathf.Repeat(Mathf.Sin(n * 12.9898f + salt * 78.233f) * 437.5453f, 1f);

        void YureiPlumes()
        {
            float size = Scale;
            Vector2 hem = Seam(Mantle, 2, 0.95f);
            if (fresh)
            {
                for (int i = 0; i < YureiMost; i++) yureiPlumes[i].life = 0f;
                yureiHem = hem;
                yureiCount = 0;
                yureiDue = 0.5f;
                YureiLoosen(size, Vector2.zero);
            }
            Vector2 swept = delta > 1e-4f ? Vector2.ClampMagnitude((hem - yureiHem) / delta, 7f) : Vector2.zero;
            yureiHem = hem;
            // Standing about he loses one in about three seconds. The faster the mantle sweeps, the more come loose.
            yureiDue += delta * (0.34f + 0.35f * awake + 0.75f * Mathf.Max(0f, swept.magnitude / size - 0.6f) + 1.2f * surge);
            if (yureiDue >= 1f)
            {
                yureiDue = Mathf.Min(yureiDue - 1f, 1f);
                YureiLoosen(size, swept);
            }

            for (int i = 0; i < YureiMost; i++)
            {
                ref var f = ref yureiPlumes[i];
                if (f.life <= 0f) continue;
                // left far behind it is soon gone
                f.age += delta * (Mathf.Abs(f.at.x - Hips.x) > 1.3f * size ? 3f : 1f);
                if (f.age >= f.life) { f.life = 0f; continue; }
                float swing = f.age * 3.1f + f.phase;
                if (!f.down)
                {
                    // It falls as a feather does: from side to side, slow at the turns and quick between them.
                    Vector2 want = new Vector2(Mathf.Cos(swing) * 0.42f, -0.30f - 0.16f * Mathf.Abs(Mathf.Cos(swing))) * size;
                    f.speed = Vector2.Lerp(f.speed, want, 1f - Mathf.Exp(-delta * 3.4f));
                    f.at += f.speed * delta;
                    f.lean = Mathf.Cos(swing) * 0.55f;
                    if (f.at.y < Deck + 0.02f * size)
                    {
                        f.at.y = Deck + 0.02f * size;
                        f.down = true;
                        f.life = Mathf.Min(f.life, f.age + 0.7f);
                    }
                }
                else f.lean = Mathf.MoveTowards(f.lean, 0f, delta * 3f);
                float alpha = Mathf.Clamp01(f.age / 0.18f) * Mathf.Clamp01((f.life - f.age) / 0.55f);
                float open = f.down ? 0.42f : 0.62f + 0.38f * Mathf.Abs(Mathf.Sin(swing * 0.5f + 0.7f));
                float angle = f.lean + (f.phase > Mathf.PI ? Mathf.PI : 0f);
                bool behind = (i & 1) == 1;
                YureiFeather(behind ? backInk : frontInk, behind ? back : front, f.at, angle, f.size * size, open, alpha);
            }
        }

        void YureiLoosen(float size, Vector2 swept)
        {
            // the first free place, or that of the oldest
            int slot = 0;
            float most = -1f;
            for (int i = 0; i < YureiMost; i++)
            {
                float spent = yureiPlumes[i].life <= 0f ? 2f : yureiPlumes[i].age / yureiPlumes[i].life;
                if (spent > most) { most = spent; slot = i; }
            }
            int n = yureiCount++;
            yureiPlumes[slot] = new YureiPlume
            {
                at = Seam(Mantle, 1 + n % 3, Mathf.Lerp(0.55f, 1f, YureiChance(n, 1f))),
                speed = swept * 0.22f + new Vector2(-Face * Mathf.Lerp(0.05f, 0.35f, YureiChance(n, 2f)), 0.25f) * size,
                life = Mathf.Lerp(2.3f, 3.1f, YureiChance(n, 3f)),
                size = Mathf.Lerp(0.15f, 0.21f, YureiChance(n, 4f)),
                phase = YureiChance(n, 5f) * YureiRound,
            };
        }

        // Its outline above and below the fold down its middle, end to end: torn, so no two bays are alike.
        static readonly Vector2[] YureiVaneOver = { new(-0.5f,0f), new(-0.40f,0.17f), new(-0.04f,0.11f), new(0.20f,0.24f), new(0.5f,0f) };
        static readonly Vector2[] YureiVaneUnder = { new(-0.5f,0f), new(-0.28f,-0.06f), new(0.02f,-0.20f), new(0.26f,-0.07f), new(0.5f,0f) };

        static void YureiFeather(Ribbon ink, Ribbon light, Vector2 at, float angle, float size, float open, float alpha)
        {
            Vector2 along = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * size, over = Vector2.Perpendicular(along) * open;
            if (over.y < 0f) over = -over;
            for (int pass = 0; pass < 2; pass++)
            {
                float rim = pass == 0 ? 0.055f : 0f, longer = 1f + rim * 1.2f;
                for (int side = 0; side < 2; side++)
                {
                    var edge = side == 0 ? YureiVaneOver : YureiVaneUnder;
                    Color colour = pass == 0 ? YureiInk.WithA(0.9f * alpha) : (side == 0 ? YureiVeil : YureiShade).WithA(alpha);
                    ink.Break();
                    for (int k = 0; k < edge.Length; k++)
                    {
                        float quill = (YureiVaneOver[k].x + YureiVaneUnder[k].x) * 0.5f * longer;
                        ink.Add(at + along * quill, at + along * (edge[k].x * longer) + over * (edge[k].y + (side == 0 ? rim : -rim)), colour, colour);
                    }
                    ink.Break();
                }
            }
            Color gold = YureiSoul.WithA(alpha), pale = YureiFrost.WithA(alpha), hot = YureiHot.WithA(0.5f * alpha);
            ink.AddTriangle(at - along * 0.72f, at - along * 0.3f + over * 0.03f, at + along * 0.42f, gold, gold, pale);
            ink.AddTriangle(at - along * 0.72f, at - along * 0.3f - over * 0.03f, at + along * 0.42f, gold, gold, pale);
            light.AddTriangle(at - along * 0.3f, at + over * 0.02f, at + along * 0.42f, hot, hot, hot);
        }

        // ---------------------------------------------------------------- the old rig's light, as it was
        partial void DrawYureiOnRig()
        {
            OrnamentsOnRig();
            YureiDragon(Pin(B.Chest, 937, 252));
            YureiWake();
            YureiFeathers();
            Motes();
        }

        // Four calligraphic strokes form a serpentine body and a swept mane.
        // The brows, horn, eye slit and long muzzle keep the spirit readable at armory scale.
        void YureiDragon(Vector2 shoulder)
        {
            float face = Face;
            float sway = 0.029f * Mathf.Sin(time * 1.9f);
            Vector2 P(float x, float y) => shoulder + new Vector2(x * face, y);
            Vector2 neck = P(-0.47f, 0.19f + sway);
            Color amber = Gold.WithA(0.78f);
            Color pearl = Champagne.WithA(0.94f);
            Color shade = new Color(0.66f, 0.53f, 0.76f, 0.75f);
            Stroke(P(-0.10f,-0.31f), P(-0.35f,-0.05f+sway), P(-0.96f,-0.18f), neck, 0.042f, amber, pearl);
            Stroke(P(-0.18f,-0.30f), P(-0.49f,0.01f+sway), P(-0.84f,-0.09f), neck, 0.018f, shade, pearl);
            Stroke(P(-0.64f,0.51f+sway), P(-0.69f,0.33f+sway), P(-0.44f,0.32f+sway), neck, 0.036f, shade, pearl);
            Stroke(P(-0.68f,0.39f+sway), P(-0.61f,0.25f+sway), P(-0.49f,0.36f+sway), neck, 0.021f, amber, pearl);
            Vector2 H(float x, float y) => neck + new Vector2(x * face, y);
            Stroke(H(-0.17f,0.22f), H(-0.07f,0.10f), H(-0.08f,0.16f), H(0.03f,0.04f), 0.013f, amber, pearl);
            Stroke(H(-0.12f,0.19f), H(-0.06f,0.13f), H(-0.04f,0.17f), H(0.05f,0.05f), 0.009f, shade, pearl);
            Stroke(H(-0.16f,0f), H(-0.10f,-0.025f), H(-0.02f,0.075f), H(0.08f,0.015f), 0.021f, shade, pearl);
            // Upper jaw in profile. The undercut between this and the lower jaw is left open.
            backInk.Break();
            backInk.Add(H(-0.095f,0.082f), H(-0.080f,0.006f), pearl, shade);
            backInk.Add(H(-0.009f,0.086f), H(-0.025f,-0.045f), pearl, shade);
            backInk.Add(H(0.060f,0.050f), H(0.051f,-0.014f), pearl, pearl);
            backInk.Add(H(0.098f,0.018f), H(0.091f,-0.013f), pearl, shade);
            backInk.Add(H(0.154f,0.006f), H(0.143f,-0.016f), pearl, pearl);
            backInk.Break();
            Color umber = new Color(0.40f, 0.14f, 0.12f, 1f);
            backInk.AddTriangle(H(0.003f,0.048f), H(0.063f,0.026f), H(0.027f,0.020f), umber, umber, amber);
            backInk.AddTriangle(H(-0.019f,0.074f), H(0.066f,0.035f), H(0.033f,0.052f), pearl, amber, pearl);
            backInk.AddTriangle(H(0.129f,0.004f), H(0.154f,0.006f), H(0.144f,-0.003f), shade, umber, umber);
            Stroke(H(-0.03f,-0.032f), H(0.037f,-0.082f), H(0.102f,-0.040f), H(0.145f,-0.019f), 0.011f, shade, pearl);
            Stroke(H(0.126f,0f), H(0.19f,0.07f), H(0.23f,-0.013f), H(0.24f,0.055f), 0.004f, amber, pearl);
        }

        void YureiWake()
        {
            // Two staggered sweeps move from the clasp to the hem over one reference loop.
            for (int k = 0; k < 2; k++)
            {
                float head = Mathf.Repeat(time / 0.84f + k * 0.45f, 1f) * 1.5f;
                float start = Mathf.Clamp01(head - 0.5f);
                float end = Mathf.Clamp01(head);
                points.Clear();
                for (int j = 0; j <= 18; j++)
                {
                    float u = Mathf.Lerp(start, end, j / 18f);
                    Vector2 p = Hang(k, u);
                    float bow = Mathf.Sin(u * Mathf.PI);
                    p.x -= Face * bow * (0.08f + 0.06f * Mathf.Sin(u * 6f - time * 7f));
                    p.y += bow * 0.06f;
                    points.Add(p);
                }
                float light = (0.48f + 0.52f * surge) * Mathf.Clamp01((end - start) * 5f);
                Vfx.SoftLine(cloth, points, 0.012f, 0.045f, Gold.WithA(light * 0.78f));
                Vfx.SoftLine(cloth, points, 0.002f, 0.012f, Champagne.WithA(light));
                Glint(points[points.Count - 1], 0.026f, Champagne.WithA(light));
            }
        }

        // The feathers emerge at staggered points on the outer seam. Their folded
        // vanes open in flight, drift away from the silk and taper to a sharp tip.
        void YureiFeathers()
        {
            float facing = Face;
            for (int i = 0; i < 6; i++)
            {
                float intensity = 0.74f + 0.26f * surge;
                if (intensity <= 0f) continue;
                float u = Mathf.Repeat(time * (0.68f + 0.035f * i) + 0.38197f * i, 1f);
                Vector2 p = Hang(i % 2, 0.24f + 0.12f * i);
                float side = i % 3 == 0 ? facing : -facing;
                p += new Vector2(side * (0.13f + u * (0.43f + 0.12f * surge)),
                                 u * 0.41f + 0.11f * Mathf.Sin(Mathf.PI * u));
                float angle = -0.45f + u * 1.34f + 0.34f * Mathf.Sin(i * 2.5f + time * 3f);
                Vector2 axis = new(-facing * Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 across = Vector2.Perpendicular(axis);
                float size = (0.075f + 0.025f * (i % 3) + 0.065f * surge) * Mathf.Sin(Mathf.PI * u);
                float alpha = intensity * Mathf.Min(1f, (1f - u) * 4f);
                Vector2 tip = p + axis * size;
                Vector2 low = p - axis * (size * 0.52f);
                Vector2 bend = p + across * size * 0.15f;
                Color amber = Gold.WithA(alpha * 0.88f);
                Color pearl = Champagne.WithA(alpha);
                cloth.AddTriangle(low, bend, p - across * size * 0.20f, amber, pearl, amber);
                cloth.AddTriangle(p - across * size * 0.20f, bend, tip, amber, pearl, pearl);
                cloth.AddTriangle(low, p + across * size * 0.32f, bend, amber, pearl, pearl);
                cloth.AddTriangle(bend + axis * size * 0.16f, p + across * size * 0.32f, tip, pearl, amber, pearl);
                if (i % 2 == 0) Glint(tip, size * 0.23f, pearl);
            }
            if (surge <= 0f) return;

            // A bright, tapered brushstroke unfurls outside the back silhouette as Shift is held.
            Vector2 root = Hang(1, 0.15f);
            Vector2 hem = Hang(1, 1f);
            float phase = Mathf.Repeat(time / 0.86f, 1f);
            float begin = Mathf.Max(0f, phase * 1.48f - 0.5f);
            float end = Mathf.Min(1f, phase * 1.48f);
            cloth.Break();
            for (int j = 0; j <= 20; j++)
            {
                float f = j / 20f;
                float u = Mathf.Lerp(begin, end, f);
                float arc = Mathf.Sin(u * Mathf.PI);
                Vector2 p = Vector2.Lerp(root, hem, u);
                p += new Vector2(-facing * (0.50f * arc + 0.12f * u), 0.16f * arc);
                Vector2 tangent = hem - root + new Vector2(-facing * (1.57f * Mathf.Cos(u * Mathf.PI) + 0.12f),
                                                            0.50f * Mathf.Cos(u * Mathf.PI));
                Vector2 n = Vector2.Perpendicular(tangent).normalized;
                float width = 0.031f * Mathf.Sin(f * Mathf.PI) * Mathf.Clamp01((end - begin) * 4f);
                cloth.Add(p - n * width, p + n * width, Gold.WithA(surge * 0.65f),
                           Champagne.WithA(surge));
            }
            cloth.Break();
        }
    }
}
