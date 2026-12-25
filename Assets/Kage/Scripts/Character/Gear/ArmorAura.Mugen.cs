using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Mugen Armor's light: an eclipse that burns behind his head, its crescent travelling round it; forked lightning that lives on the seams of the
    /// mantle; two torn ribbons that circle him; and a ring of nothing that opens in the deck under each hard step. Quiet while he stands about,
    /// violent with a dash, a parry and a rage art. What is dark is ink, laid down first; only what burns is light.
    /// </summary>
    public sealed partial class ArmorAura
    {
        static readonly Color MugenVoid = new(0.020f, 0.010f, 0.035f), MugenDusk = new(0.095f, 0.045f, 0.150f);
        static readonly Color MugenBody = new(0.690f, 0.290f, 0.930f), MugenDeep = new(0.350f, 0.130f, 0.560f);

        partial void DrawMugen()
        {
            glow = GameFeel.reduceFlash ? 1.15f : 1.45f;
            // a parry strikes the whole armour once: over in a fifth of a second
            float shock = Mathf.Clamp01(1f - sinceParry / 0.22f) * (GameFeel.reduceFlash ? 0.35f : 1f);
            MugenSteps();
            MugenOrbit();
            MugenEclipse(shock);
            MugenSeams(shock);
        }

        // ---------------------------------------------------------------- chance that stands still
        // Lightning jumps, it never slides: every shape is drawn from the number of its strike and holds until the next one.
        static float MugenChance(int a, int b)
        {
            unchecked
            {
                uint h = (uint)(a * 374761393 + b * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }
        static float MugenEither(int a, int b) => MugenChance(a, b) * 2f - 1f;

        // ---------------------------------------------------------------- the eclipse behind his head
        void MugenEclipse(float shock)
        {
            const float Radius = 0.375f;
            Ring(Radius * Scale, out var middle, out var across, out var over);
            Vector2 Ray(float angle) => across * Mathf.Cos(angle) + over * Mathf.Sin(angle);
            const int Steps = 72;
            const float Turn = 2f * Mathf.PI / Steps;
            float life = Mathf.Max(surge, shock), restless = Mathf.Lerp(0.25f, 1f, Mathf.Max(awake * 0.5f, life));
            float crescent = 2.2f - time * 0.55f;
            int cut = Mathf.FloorToInt(time * 9f);

            // The disc: dusk at its middle, so his black hair stands out from it, and black toward the rim.
            Color dusk = MugenDusk.WithA(0.95f), night = MugenVoid.WithA(0.97f);
            for (int i = 0; i < Steps; i++)
            {
                Vector2 a = Ray(i * Turn), b = Ray((i + 1) * Turn);
                backInk.AddTriangle(middle, middle + a * 0.72f, middle + b * 0.72f, dusk, dusk, dusk);
                backInk.AddTriangle(middle + a * 0.72f, middle + a, middle + b * 0.72f, dusk, night, dusk);
                backInk.AddTriangle(middle + a, middle + b, middle + b * 0.72f, night, night, dusk);
            }
            // How much of the sun shows past the disc at an angle: a thin rim all round, and the crescent.
            float Sun(float angle)
            {
                float c = Mathf.Max(0f, Mathf.Cos(angle - crescent));
                return 0.028f + 0.090f * c * c * c + 0.030f * life;
            }
            // Tongues of its fire: teeth, cut anew nine times a second, long where the crescent stands.
            const int Teeth = 26;
            for (int i = 0; i < Teeth; i++)
            {
                float angle = (i + 0.5f * MugenChance(i, 7)) * (2f * Mathf.PI / Teeth);
                float sun = Sun(angle), reach = 1f + sun + (0.050f + sun * 1.5f + 0.13f * life) * restless * (0.30f + 0.70f * MugenChance(i, cut));
                reach = Mathf.Min(reach, HaloReach / Radius - 0.03f);
                float lean = 0.055f + 0.05f * restless;
                Vector2 tip = middle + Ray(angle + lean) * reach;
                Vector2 from = middle + Ray(angle - 0.075f), to = middle + Ray(angle + 0.075f);
                Color body = MugenBody.WithA(0.92f), tail = MugenDeep.WithA(0.80f);
                backInk.AddTriangle(from, tip, to, body, tail, body);
            }
            backInk.Break();
            for (int i = 0; i <= Steps; i++)
            {
                Vector2 ray = Ray(i * Turn);
                float sun = Sun(i * Turn);
                backInk.Add(middle + ray * 0.985f, middle + ray * (1f + sun), MugenBody, MugenBody);
            }
            backInk.Break();
            // White heat only in the crescent, and round the whole of it for the moment of a parry.
            for (int i = 0; i <= Steps; i++)
            {
                Vector2 ray = Ray(i * Turn);
                float c = Mathf.Max(0f, Mathf.Cos(i * Turn - crescent)), heat = Mathf.Max(c * c, shock);
                float sun = Sun(i * Turn);
                back.Add(middle + ray, middle + ray * (1f + sun * 0.55f), Violet.WithA(0.20f + 0.35f * heat), Lilac.WithA(0.10f + 0.85f * heat));
            }
            back.Break();
            Vector2 star = middle + Ray(crescent) * (1f + 0.055f);
            Glint(back, star, (0.050f + 0.030f * life) * Scale, Lilac.WithA(0.75f + 0.25f * life));
            // Its glow lies outside the rim alone: the disc stays black.
            Color near = Violet.WithA(0.16f + 0.20f * life), none = Violet.WithA(0f);
            for (int i = 0; i <= Steps; i++)
            {
                Vector2 ray = Ray(i * Turn);
                back.Add(middle + ray * 1.01f, middle + ray * (HaloReach / Radius - 0.02f), near, none);
            }
            back.Break();
        }

        // ---------------------------------------------------------------- the lightning on the seams
        const int MugenBends = 11;
        readonly Vector2[] mugenPath = new Vector2[MugenBends + 1];

        // Each long seam has its own clock. A discharge is three to five strokes on fresh paths, each held for a few frames, then darkness: long
        // while he stands about, none in a surge.
        void MugenSeams(float shock)
        {
            float fierce = Mathf.Max(surge, shock);
            float beat = GameFeel.reduceFlash ? 7f : 15f;
            for (int seam = 1; seam <= 3; seam++)
            {
                float clock = time * beat + seam * 6.7f;
                int stroke = Mathf.FloorToInt(clock);
                int round = Mathf.RoundToInt(Mathf.Lerp(30f, 13f, awake)), turn = stroke / round, within = stroke % round;
                int strokes = 3 + (int)(2.99f * MugenChance(turn, seam * 31));
                bool burst = within < strokes, forced = fierce > 0.55f || still && seam == 2;
                if (!burst && !forced) continue;
                // the front seam starts below his sword hand, the rear one below the tails of the scarf
                int seed = still ? 11 + seam : stroke * 17 + seam * 101;
                // a stroke starts at full force and is thinner the second half of its life: the return stroke
                float age = still ? 0.6f : clock - stroke;
                float force = (age < 0.45f ? 1f : 0.68f) * Mathf.Lerp(0.72f, 1.30f, fierce) * (burst || still ? 1f : 0.35f + 0.65f * MugenChance(seed, 5));
                float from = (seam == 2 ? 0.20f : 0.36f) + 0.16f * MugenChance(seed, 1), to = Mathf.Lerp(0.80f, 1f, Mathf.Max(MugenChance(seed, 2), fierce));
                MugenAlong(seam, from, to, 0.055f * Mathf.Lerp(0.8f, 1.35f, fierce), seed);
                MugenBolt(0.0125f * force, 0.0050f * force);
                Vector2 end = mugenPath[MugenBends];
                Glint(end, 0.034f * force * Scale, Lilac.WithA(0.9f));

                // It forks: over to the next seam, and off the torn hem into the air.
                int leaves = 3 + (int)(4.99f * MugenChance(seed, 3));
                Vector2 bough = mugenPath[leaves];
                float at = Mathf.Lerp(from, to, leaves / (float)MugenBends);
                int other = seam == 1 ? 2 : seam == 3 ? 2 : MugenChance(seed, 4) < 0.5f ? 1 : 3;
                Vector2 over = Seam(Mantle, other, Mathf.Min(1f, at + 0.24f));
                MugenBetween(bough, Vector2.Lerp(bough, over, 0.72f), 0.045f, seed + 7);
                MugenBolt(0.0080f * force, 0.0030f * force, true);
                if (fierce < 0.3f && !burst) continue;
                Vector2 fall = end - Seam(Mantle, seam, 0.80f);
                fall = fall.sqrMagnitude > 1e-6f ? fall.normalized : Vector2.down;
                Vector2 side = Vector2.Perpendicular(fall) * MugenEither(seed, 6);
                float leap = (0.10f + 0.17f * fierce) * Scale;
                MugenBetween(end, OverDeck(end + (fall + side * 0.9f) * leap), 0.035f, seed + 13);
                MugenBolt(0.0085f * force, 0.0032f * force, true);
            }
        }

        // A jagged path down a seam. It is pinned to the cloth, so it goes where the mantle goes.
        void MugenAlong(int seam, float from, float to, float wild, int seed)
        {
            Vector2 last = Seam(Mantle, seam, Mathf.Max(0f, from - 0.05f));
            for (int i = 0; i <= MugenBends; i++)
            {
                float u = i / (float)MugenBends;
                Vector2 at = Seam(Mantle, seam, Mathf.Lerp(from, to, u)), way = at - last;
                last = at;
                Vector2 off = way.sqrMagnitude > 1e-8f ? Vector2.Perpendicular(way).normalized : Vector2.right;
                // mostly from side to side, now and then twice the same way, and never by the same measure
                float swing = (i % 2 == 0 ? 1f : -1f) * (MugenChance(seed, 80 + i) < 0.26f ? -0.45f : 1f) * (0.18f + 0.95f * MugenChance(seed, 40 + i));
                mugenPath[i] = at + off * (swing * wild * Scale * Mathf.Min(1f, Mathf.Min(i, MugenBends - i) * 0.6f));
            }
        }

        void MugenBetween(Vector2 a, Vector2 b, float wild, int seed)
        {
            Vector2 off = Vector2.Perpendicular(b - a).normalized;
            for (int i = 0; i <= MugenBends; i++)
            {
                float u = i / (float)MugenBends;
                // a short fork has fewer bends than a seam: three points to a leg
                float swing = i % 3 == 0 ? 0f : (i / 3 % 2 == 0 ? 1f : -1f) * (0.4f + 0.6f * MugenChance(seed, 60 + i / 3)) * (i % 3 == 1 ? 1f : 0.35f);
                mugenPath[i] = Vector2.Lerp(a, b, u) + off * (swing * wild * Scale * Mathf.Sin(u * Mathf.PI));
            }
        }

        // The path in three values: an ink edge, the violet stroke, the white core. A fork runs out to a point.
        void MugenBolt(float body, float core, bool fork = false)
        {
            float edge = 0.0085f * Scale;
            body *= Scale;
            core *= Scale;
            MugenStrip(clothInk, body + edge, fork ? edge * 0.4f : body * 0.7f + edge, MugenVoid.WithA(0.88f));
            MugenStrip(clothInk, body, fork ? 0.001f : body * 0.7f, MugenBody);
            MugenStrip(cloth, body * 0.9f, fork ? 0.001f : body * 0.6f, Violet.WithA(0.30f));
            MugenStrip(cloth, core, fork ? 0.0005f : core * 0.6f, Lilac);
        }

        void MugenStrip(Ribbon layer, float start, float end, Color color)
        {
            layer.Break();
            for (int i = 0; i <= MugenBends; i++)
            {
                Vector2 way = mugenPath[Mathf.Min(i + 1, MugenBends)] - mugenPath[Mathf.Max(i - 1, 0)];
                Vector2 n = way.sqrMagnitude > 1e-10f ? Vector2.Perpendicular(way).normalized : Vector2.up;
                n *= Mathf.Lerp(start, end, i / (float)MugenBends);
                layer.Add(mugenPath[i] - n, mugenPath[i] + n, color, color);
            }
            layer.Break();
        }

        // ---------------------------------------------------------------- the ribbons that circle him
        void MugenOrbit()
        {
            const int Steps = 30;
            const float Long = 2.5f;        // radians from the point to the tail
            Vector2 middle = Vector2.Lerp(Hips, Chest, 0.18f);
            // they lie down with him
            Vector2 wide = new Vector2(Mathf.Lerp(1f, 0.6f, Mathf.Clamp01(1f - Up.y)), 0f) * (0.56f * Scale);
            float strong = Mathf.Lerp(0.62f, 1f, Mathf.Max(awake * 0.6f, surge));
            for (int k = 0; k < 2; k++)
            {
                float tilt = (k == 0 ? 0.24f : -0.26f) + 0.05f * Mathf.Sin(time * 0.7f + k);
                float head = (k == 0 ? time * 0.95f : -time * 0.78f + 2.4f);
                float way = k == 0 ? -1f : 1f, sink = k == 0 ? -0.05f : -0.22f;
                bool near = false;
                for (int i = 0; i <= Steps; i++)
                {
                    float u = i / (float)Steps, a = head + way * u * Long, sin = Mathf.Sin(a), cos = Mathf.Cos(a);
                    // the near half passes below the middle of the ellipse, over his legs: never before his face
                    Vector2 at = OverDeck(middle + wide * (cos * Face) + new Vector2(0f, (sin * 0.115f + cos * tilt * 0.42f + sink) * Scale));
                    bool here = sin < 0f;
                    if (i == 0 || here != near)
                    {
                        // one more section on the old side closes the gap where it goes round him
                        if (i > 0) MugenRibbon(near, at, u, strong, cos, sin, way);
                        (here ? frontInk : backInk).Break();
                        (here ? front : back).Break();
                        near = here;
                    }
                    MugenRibbon(near, at, u, strong, cos, sin, way);
                }
                frontInk.Break(); front.Break(); backInk.Break(); back.Break();
            }
        }

        // One section of a ribbon: black below and torn, deep violet above, with a burning upper edge. It narrows to a point at both ends and where it turns edge-on.
        void MugenRibbon(bool near, Vector2 at, float u, float strong, float cos, float sin, float way)
        {
            float taper = Mathf.Min(1f, u * 5f) * Mathf.Pow(1f - u, 0.7f), turned = 0.40f + 0.60f * Mathf.Abs(sin);
            float torn = 0.45f + 0.55f * Mathf.Repeat(u * 7f, 1f);
            float half = 0.046f * Scale * taper * turned * strong;
            Vector2 up = new Vector2(cos * 0.25f * way, 1f).normalized;
            Vector2 top = at + up * half, low = OverDeck(at - up * (half * 1.5f * torn));
            float dim = near ? 0.92f : 0.66f;
            float thread = 0.011f * Scale * taper;
            (near ? frontInk : backInk).Add(low, top, MugenVoid.WithA(dim), MugenDeep.WithA(dim));
            (near ? front : back).Add(top - up * thread, top + up * thread, Violet.WithA(0.55f * dim * strong), Lilac.WithA(0.80f * dim * strong));
        }

        // ---------------------------------------------------------------- the void under his feet
        struct MugenHole { public Vector2 at; public float age, weight; }
        readonly MugenHole[] mugenHoles = new MugenHole[5];
        int mugenNext;
        float mugenStep = Never, mugenParry = Never;

        void MugenSteps()
        {
            if (fresh)
                for (int i = 0; i < mugenHoles.Length; i++) mugenHoles[i].age = Never;
            else
            {
                if (sinceStep < mugenStep && stepWeight > 0.1f) MugenOpen(stepAt, stepWeight);
                if (sinceParry < mugenParry) MugenOpen(new Vector2(Feet.x, Deck), 1.15f);
            }
            mugenStep = sinceStep;
            mugenParry = sinceParry;
            for (int i = 0; i < mugenHoles.Length; i++)
            {
                ref var hole = ref mugenHoles[i];
                float life = 0.34f + 0.26f * hole.weight;
                if (hole.age >= life) continue;
                MugenHoleInDeck(hole.at, hole.age / life, hole.weight, i * 13 + mugenNext);
                hole.age += delta;
            }
        }

        void MugenOpen(Vector2 at, float weight)
        {
            mugenHoles[mugenNext] = new MugenHole { at = at, age = 0f, weight = weight };
            mugenNext = (mugenNext + 1) % mugenHoles.Length;
        }

        // It bursts open in a few frames, a black pool with a burning, saw-toothed rim; then it is eaten away from the middle until the rim is a thread.
        void MugenHoleInDeck(Vector2 at, float u, float weight, int seed)
        {
            const int Steps = 40;
            float open = 1f - Mathf.Pow(1f - Mathf.Clamp01(u / 0.38f), 3f), gone = Mathf.Clamp01((u - 0.34f) / 0.66f);
            float radius = (0.13f + 0.25f * weight) * open * Scale, inner = Mathf.Lerp(0f, 0.97f, gone * gone * (3f - 2f * gone));
            const float Flat = 0.17f;       // how flat a circle on the deck looks
            Color ink = MugenVoid.WithA(0.90f), body = MugenBody.WithA(1f - gone * gone);
            Color heat = Lilac.WithA((1f - Mathf.Clamp01(u / 0.45f)) * Mathf.Clamp01(weight + 0.2f));
            float rim = 0.017f * (0.5f + 0.5f * weight) * (1f - 0.75f * gone) * Scale;
            Vector2 Out(float angle, float r) => at + new Vector2(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r * Flat);
            for (int pass = 0; pass < 3; pass++)
            {
                var layer = pass == 2 ? back : backInk;
                layer.Break();
                for (int i = 0; i <= Steps; i++)
                {
                    float angle = i * (2f * Mathf.PI / Steps);
                    float tooth = i % 4 == 0 ? 1f + (0.10f + 0.16f * MugenChance(seed, i % Steps)) * open * (0.4f + 0.6f * weight) : 1f;
                    float r = radius * tooth;
                    if (pass == 0) layer.Add(Out(angle, radius * inner), Out(angle, r), ink, ink);
                    else if (pass == 1) layer.Add(Out(angle, r - rim), Out(angle, r + rim), body, body);
                    else layer.Add(Out(angle, r - rim * 0.4f), Out(angle, r + rim * 0.4f), heat, heat);
                }
                layer.Break();
            }
        }

        partial void DrawMugenOnRig()
        {
            OrnamentsOnRig();
            MugenLightning(Pin(B.ArmNU, 897, 261), Pin(B.Chest, 857, 309), Pin(B.Chest, 803, 250), Pin(B.Chest, 727, 212));
            Motes();
        }

        void MugenLightning(Vector2 shoulder, Vector2 pin, Vector2 collar, Vector2 farCollar)
        {
            Vector2 mid = Hang(1, 0.49f);
            Vector2 tip = Hang(1, 1f);
            Vector2 inner = Hang(0, 0.92f);
            float phase = time * 9f;
            float age = Mathf.Repeat(time + 0.16f, 1.72f);
            float light = 0.74f + 0.26f * surge;
            MugenStorm(pin, light);
            float Flash(float delay) => Mathf.Clamp01(1f - Mathf.Abs(age - delay) / (0.19f + surge * 0.09f));
            if (age > 0.81f) return;
            MugenRigBolt(cloth, pin, shoulder, 0.025f, phase, light * Flash(0.14f));
            MugenRigBolt(cloth, shoulder, mid, 0.052f, phase + 3f, light * Flash(0.27f));
            MugenRigBolt(cloth, mid, tip, 0.065f, phase + 7f, light * Flash(0.39f));
            Vector2 branch = points[6];
            MugenRigBolt(cloth, mid, inner, 0.043f, phase + 9f, light * Flash(0.45f) * 0.77f);
            Vector2 fork = tip + new Vector2(-Face * (0.08f + 0.19f * surge), 0.09f);
            MugenRigBolt(cloth, branch, fork, 0.04f, phase + 2f, light * Flash(0.46f) * 0.7f);
            MugenRigBolt(cloth, pin, Vector2.Lerp(collar, farCollar, surge), 0.043f,
                 phase + 4f, light * Flash(0.14f));
            for (int i = 0; i < 3; i++)
            {
                Vector2 dir = new(Face * (0.45f - i * 0.65f), 0.6f + (i % 2) * 0.4f);
                Glint(shoulder + dir * (age * 0.47f), 0.024f, Lilac.WithA(light * Flash(0.20f)));
            }
        }

        // Draw three independent discharges in the negative space around the mantle.
        // Their paths hold between strikes, with a quick return stroke on the same fork.
        void MugenStorm(Vector2 clasp, float light)
        {
            float face = Face;
            for (int i = 0; i < 3; i++)
            {
                float clock = time * 0.82f + i * 0.37f;
                float age = Mathf.Repeat(clock, 1f);
                float charge = Mathf.Exp(-age * 5f) + 0.55f * Mathf.Exp(-Mathf.Abs(age - 0.20f) * 24f);
                float ink = (0.56f + charge * 0.60f) * light;
                float seed = Mathf.Floor(clock) * 1.73f + i * 4.11f;
                float side = i == 2 ? face : -face;
                Vector2 Offset(float x, float y) => new(side * x, y);
                Vector2 origin = clasp + Offset(0.10f, 0.10f - 0.44f * i);
                Vector2 elbow = origin + Offset(0.40f, i == 0 ? 0.21f : -0.16f);
                Vector2 end = elbow + Offset(0.26f + 0.08f * Mathf.Sin(seed), i == 1 ? -0.32f : 0.32f);
                Vfx.SoftBlob(back, elbow, 0.25f, 0.20f, Violet.WithA(ink * 0.15f), 0f, 16);
                MugenRigBolt(back, origin, elbow, 0.080f, seed, ink);
                Vector2 split = points[5];
                MugenRigBolt(back, elbow, end, 0.073f, seed + 4f, ink);
                MugenRigBolt(back, split, split + Offset(0.28f, i == 1 ? 0.15f : -0.16f), 0.042f, seed + 2f, ink * 0.66f);
                Glint(back, elbow, 0.027f, Lilac.WithA(ink));
            }
        }

        void MugenRigBolt(Ribbon layer, Vector2 a, Vector2 b, float width, float phase, float light)
        {
            points.Clear();
            Vector2 normal = Vector2.Perpendicular(b - a).normalized;
            const int segments = 8;
            for (int i = 0; i <= segments; i++)
            {
                float u = i / (float)segments;
                float bend = 0.72f * Mathf.Sin(i * 1.47f + phase)
                           + 0.44f * Mathf.Sin(i * 3.73f - phase * 1.31f);
                points.Add(Vector2.Lerp(a, b, u) + normal * (Mathf.Sin(u * Mathf.PI) * width * bend));
            }
            Vfx.SoftLine(layer, points, 0.031f, 0.011f, Violet.WithA(light * 0.90f));
            Vfx.SoftLine(layer, points, 0.009f, 0.0015f, Lilac.WithA(Mathf.Min(1f, light * 1.8f)));
        }
    }
}
