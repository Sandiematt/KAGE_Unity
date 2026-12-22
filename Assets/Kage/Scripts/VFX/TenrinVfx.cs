using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Tenrin is a single, mirrored stage in metres. The painted light field sits behind the duel.
    /// Geometry gives the twelve points sharp silhouettes and lets the coils cross the actor plane.
    /// Everything, including the debris, is sampled at the same combat frame as the bound fighter.
    /// </summary>
    sealed class TenrinVfx
    {
        const float Tau = 2f * Mathf.PI;
        static readonly Color Ivory = new(1, 0.97f, 0.76f);
        static readonly Color Gold = new(1, 0.67f, 0.13f);
        static readonly Color Flame = new(1, 0.42f, 0.025f);
        static readonly int Wheel = Shader.PropertyToID("_Wheel");
        static readonly int Beat = Shader.PropertyToID("_Beat");
        static readonly int Impact = Shader.PropertyToID("_Impact");
        static readonly int Spin = Shader.PropertyToID("_Spin");
        readonly GameObject root;
        readonly FighterRig rig;
        readonly Material field;
        readonly MeshRenderer glow;
        readonly Ribbon back, front, stone, glint, wake;
        Vector2 centre, radii;

        // One straight braid follows the blade and one per half-turn crosses the
        // fighter plane. All share the imported mesh. Only the bend samples change.
        const int HalfTurns = 10;
        readonly MeshRenderer thread;
        readonly MeshRenderer[] wraps = new MeshRenderer[HalfTurns];
        readonly MaterialPropertyBlock silk = new();
        readonly Vector4[] spine = new Vector4[WakeLength + 1];
        static readonly int Spine = Shader.PropertyToID("_Spine");
        static readonly int Weave = Shader.PropertyToID("_Weave");

        // The angular spacing is independent of display rate and of the speed of each revolution.
        const int Samples = 72;
        readonly Vector2[] path = new Vector2[Samples];
        int lastSample = -1;
        float sweep, reach;
        Vector2 tip, grip;

        public TenrinVfx(Transform parent, Fighter caster, float x, float face)
        {
            rig = caster.rig;
            root = new GameObject("Tenrin");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(x, 0, 0);
            root.transform.localScale = new Vector3(face, 1, 1);
            var owner = root.AddComponent<MeshOwner>();
            var quad = MeshKit.Quad(24, 14, Color.white);
            owner.meshes.Add(quad);
            field = new Material(Resources.Load<Shader>("Kage/Tenrin"));
            glow = MeshKit.MakeRenderer("Solar wind", root.transform, quad, field, 600);
            glow.enabled = false;
            glow.transform.localPosition = new Vector3(2, 2, 0);
            back = new Ribbon("Wheel", root.transform, MeshKit.Additive, 620);
            stone = new Ribbon("Shale", root.transform, MeshKit.Alpha, 640);
            front = new Ribbon("Coils", root.transform, MeshKit.Additive, Vfx.Order + 5);
            wake = new Ribbon("Yari wake", root.transform, MeshKit.Additive, Vfx.Order + 4);
            owner.meshes.Add(wake.mesh);
            owner.meshes.Add(back.mesh);
            owner.meshes.Add(stone.mesh);
            owner.meshes.Add(front.mesh);
            // The tip light follows the actual interpolated pose, even during the final recoil.
            glint = new Ribbon("Yari light", caster.rig.Bone(B.Sword), MeshKit.Additive, Vfx.Order + 6);
            glint.renderer.transform.localRotation = Quaternion.Euler(0, 0, caster.def.bladeBindAngle);
            owner.meshes.Add(glint.mesh);

            var braid = Resources.Load<Mesh>("Kage/YariThread");
            var gold = Resources.Load<Material>("Kage/YariGold");
            MeshRenderer Strand(string name, int order)
            {
                var r = MeshKit.MakeRenderer(name, root.transform, braid, gold, order);
                // The vertex shader bends the unit mesh far outside its import bounds.
                r.localBounds = new Bounds(new Vector3(2, 2, 2), new Vector3(12, 10, 6));
                r.enabled = false;
                return r;
            }
            thread = Strand("Yari thread", Vfx.Order + 5);
            for (int i = 0; i < HalfTurns; i++)
                wraps[i] = Strand("Sun binding", i % 2 == 0 ? Vfx.Order + 6 : 630);
        }

        public void Dispose()
        {
            if (glint.renderer != null)
            {
                glint.renderer.enabled = false;
                MeshKit.DestroySafe(glint.renderer.gameObject);
            }
            if (root != null) root.SetActive(false);
            MeshKit.DestroySafe(root);
            MeshKit.DestroySafe(field);
        }

        static Vector2 Dir(float a) => new(Mathf.Cos(a), Mathf.Sin(a));
        static Vector2 Perp(Vector2 v) => new(-v.y, v.x);
        static float Ramp(float x, float a, float b) => KMath.Smooth01(Mathf.InverseLerp(a, b, x));

        // Per-particle seeds don't touch the fight's RNG. A stopped frame has no particle drift.
        static float Seed(int i)
        {
            uint v = unchecked((uint)i * 747796405u + 2891336453u);
            v = unchecked(((v >> (int)((v >> 28) + 4)) ^ v) * 277803737u);
            return ((v >> 22) ^ v) * (1f / 4294967296f);
        }

        void SampleBlade(bool spinning)
        {
            // The light sits on the same bone and bind axis as the visible facets. Undo the
            // mirrored stage transform here, so the left and right casts use the same maths.
            var blade = glint.renderer.transform;
            Vector2 local = root.transform.InverseTransformPoint(blade.TransformPoint(Vector3.right * NichirinVisual.Tip));
            Vector2 pivot = root.transform.InverseTransformPoint(blade.TransformPoint(Vector3.left * rig.current.shaftSlide));
            Vector2 axis = local - pivot;
            // Recover the turn count from the pose on skipped frames. ApplyGrip can wrap the
            // pose to +/-180 near the floor, so keep the last turn as a reference in that case.
            // Only the rendered blade determines the angle within that turn.
            float reference = Mathf.Max(sweep * Mathf.Rad2Deg, -rig.current.swAbs);
            float measured = reference + Mathf.DeltaAngle(reference, -KMath.Ang(axis));
            float next = spinning ? Mathf.Max(0, measured * Mathf.Deg2Rad) : sweep;
            float radius = axis.magnitude;
            if (lastSample < 0)
            {
                grip = pivot;
                reach = radius;
            }
            int end = Mathf.FloorToInt(next * Samples / Tau);
            for (int j = lastSample + 1; j <= end; j++)
            {
                float a = j * Tau / Samples;
                float u = Mathf.InverseLerp(sweep, next, a);
                path[j % Samples] = Vector2.Lerp(grip, pivot, u) + Dir(-a) * Mathf.Lerp(reach, radius, u);
            }
            lastSample = end;
            sweep = next;
            reach = radius;
            grip = pivot;
            tip = local;
        }

        public void Charge(float amount)
        {
            // No world-space glint left behind at the point where the windup started.
            glint.Begin();
            TipLight(amount, amount);
            glint.End();
        }

        public void Draw(float f, Vector2 body, float drop, bool bound, float age, float pulse)
        {
            if (root == null) return;
            glow.enabled = true;
            SampleBlade(age < 1);
            // Each revolution stores another band of light. Ease the growth into each
            // forward pass without ever contracting the rim between beats.
            float turns = Mathf.Clamp(sweep / Tau, 0, 6);
            float whole = Mathf.Floor(turns);
            float part = turns - whole;
            float bands = whole + Mathf.Lerp(part, Ramp(part, 0.18f, 1), 0.8f);
            float open = Ramp(turns, 0, 0.86f);
            float spread = Ramp(turns, 1, 3.7f);
            float locked = Ramp(turns, 3.4f, 5);
            float dim = 1f - Ramp(age, 17, 53);
            float rim = 1f - Ramp(age, 3, 26);
            float beam = age < 0 ? 0 : 1f - Ramp(age, 0, 19);
            float expand = Ramp(age, 0, 22);
            float radius = 1.07f + bands * (0.24f + 0.0085f * bands);
            float oval = 0.12f * (1 - Ramp(bands, 3, 5));
            radii = new Vector2(radius + oval, radius);
            radii *= 1 + expand * 0.27f;

            // Let the arc leave the grip, roll across the floor and close around the
            // captive. The falling hub follows the body while the rim keeps growing.
            float travel = Ramp(bands, 0.52f, 5);
            float x = Mathf.Lerp(1.02f, Mathf.Lerp(3, body.x, locked), travel);
            float y = Mathf.Lerp(radius, Mathf.Max(radius, body.y), locked);
            centre = Vector2.Lerp(grip, new Vector2(x, y), Ramp(turns, 0.12f, 1));
            centre.y = Mathf.Lerp(centre.y, 0.32f, drop) - 0.32f * expand;
            field.SetVector(Spin, new Vector4(grip.x, grip.y, sweep, reach));
            field.SetVector(Wheel, new Vector4(centre.x, centre.y, radii.x, radii.y));
            field.SetVector(Beat, new Vector4(f, open, locked, dim));
            field.SetVector(Impact, new Vector4(age, beam, rim, pulse));

            glint.Begin();
            TipLight(pulse, dim);
            glint.End();
            back.Begin();
            wake.Begin();
            thread.enabled = false;
            foreach (var wrap in wraps) wrap.enabled = false;
            if (age < 5) DrawWake(1 - Ramp(age, 0, 5));
            wake.End();
            front.Begin();
            stone.Begin();
            if (rim > 0)
            {
                Dial(locked, open * rim);
                Streamers(open * rim);
            }
            if (bound && age < 0)
            {
                Helix(body, open * (1 - drop), spread, locked, pulse);
                LiftDebris(body, open * (1 - drop));
            }
            if (age >= 0) Eruption(age, dim, beam);
            back.End();
            stone.End();
            front.End();
        }

        static void Stroke(Ribbon r, Vector2 a, Vector2 b, float w, Color c, Color end)
        {
            Vector2 n = Perp((b - a).normalized) * w;
            r.Break();
            r.Add(a - n, a + n, c, c);
            r.Add(b - n, b + n, end, end);
        }

        static void Spark(Ribbon r, Vector2 p, Vector2 reach, float w, Color c)
        {
            Vector2 n = Perp(reach.normalized) * w;
            r.Break();
            r.Add(p - reach, p - reach, c.WithA(0), c.WithA(0));
            r.Add(p - n, p + n, c, c);
            Vector2 tip = p + reach * 0.42f;
            r.Add(tip, tip, c, c);
        }

        // The first part is the real path of the blade tip. As the stroke ages, it peels
        // away from that path and joins the wheel at the corresponding angle.
        const int WakeLength = Samples / 2;
        readonly Vector2[] stroke = new Vector2[WakeLength + 2];

        void Bend(MeshRenderer strand, int intervals, float light, float depth)
        {
            if (light <= .001f) return;
            silk.SetVectorArray(Spine, spine);
            silk.SetVector(Weave, new Vector4(intervals, sweep * 1.7f, light, depth));
            strand.SetPropertyBlock(silk);
            strand.enabled = true;
        }

        void DrawWake(float alpha)
        {
            int count = Mathf.Min(WakeLength, lastSample + 1);
            if (count < 1 || sweep < 0.001f) return;
            // Once the seal has moved away from the hand, blending to its far side would
            // fold the ribbon back across itself. Keep the close arc on the actual swept path.
            float separation = Vector2.Distance(grip, centre) / radii.x;
            float join = Ramp(sweep, 0.64f, Tau) * (1 - Ramp(separation, 0.46f, 0.89f));
            stroke[0] = tip;
            for (int i = 1; i <= count; i++)
            {
                int sample = lastSample + 1 - i;
                Vector2 past = path[sample % Samples];
                Vector2 rimPoint = centre + Vector2.Scale(Dir(-sample * Tau / Samples), radii);
                float peel = Ramp(i, 7, WakeLength) * join;
                stroke[i] = Vector2.Lerp(past, rimPoint, peel);
            }

            // Fit the braid inside the amber glow and retain the fine split ends.
            for (int layer = -2; layer <= 2; layer++)
            {
                wake.Break();
                for (int i = 0; i <= count; i++)
                {
                    Vector2 c = stroke[i];
                    Vector2 tangent = stroke[Mathf.Min(i + 1, count)] - stroke[Mathf.Max(0, i - 1)];
                    Vector2 n = Perp(tangent.normalized);
                    float u = i / (float)count;
                    float taper = 1 - Ramp(u, 0.33f, 1);
                    float width = (0.014f + 0.022f * Mathf.Sin(Mathf.PI * u)) * taper * Ramp(i, 0, 3);
                    float light = alpha * taper * Mathf.Clamp01(sweep * 1.8f);
                    if (layer == 0)
                    {
                        Vector2 radius = n * (width * 2.1f * alpha);
                        spine[i] = new Vector4(c.x, c.y, radius.x, radius.y);
                    }
                    else if (Mathf.Abs(layer) == 1)
                    {
                        wake.Add(c, c + n * (layer * width * 5.4f), Gold.WithA(light), Flame.WithA(0));
                    }
                    else
                    {
                        float fork = 1.4f + 0.72f * Mathf.Sin(u * 13 + sweep * 2 + layer);
                        Vector2 strand = c + n * (layer * width * fork);
                        Vector2 w = n * (width * 0.17f);
                        wake.Add(strand - w, strand + w, Ivory.WithA(light * 0.7f), Gold.WithA(light));
                    }
                }
            }
            Bend(thread, count, alpha, 1);
            // Tiny fragments fly tangent to the arc the tip has just traced.
            for (int i = 2; i < count; i += 2)
            {
                float u = i / (float)count;
                Vector2 tangent = (stroke[i + 1] - stroke[i - 1]).normalized;
                float seed = Seed(lastSample - i);
                Vector2 c = stroke[i] + Perp(tangent) * ((seed - 0.5f) * (0.19f + 0.67f * u));
                Spark(wake, c, -tangent * (0.05f + 0.15f * seed), 0.009f, Ivory.WithA((1 - u) * alpha));
            }
        }

        void TipLight(float flare, float amount)
        {
            Vector2 hub = new(0.97f, 0);
            Vector2 point = new(NichirinVisual.Tip, 0);
            for (int s = -1; s <= 1; s += 2)
            {
                glint.Break();
                for (int j = 0; j <= 18; j++)
                {
                    float u = j / 18f;
                    Vector2 p = Vector2.Lerp(hub - Vector2.right * 0.17f, point + Vector2.right * 0.12f, u);
                    float glow = Mathf.Sin(u * Mathf.PI);
                    glint.Add(p, p + Vector2.up * (s * glow * 0.23f), Gold.WithA(amount * glow * 0.58f), Flame.WithA(0));
                }
                Stroke(glint, hub + new Vector2(0.19f, s * 0.064f), point, 0.008f, Gold.WithA(0), Ivory.WithA(amount));
            }
            Spark(glint, hub, Vector2.up * (0.1f + 0.13f * flare), 0.009f, Ivory.WithA(amount));
            Spark(glint, point - Vector2.right * 0.06f, Vector2.right * 0.41f, 0.014f, Ivory.WithA(amount));
            Spark(glint, hub, Vector2.right * 0.54f, 0.009f, Ivory.WithA(amount));
        }

        void Dial(float locked, float alpha)
        {
            for (int i = 0; i < 12; i++)
            {
                float a = Tau * i / 12;
                float travel = sweep - (i == 0 ? 0 : Tau - a);
                if (travel < 0) continue;
                float strength = (0.30f + 0.63f * locked + 0.56f * SweepLight(a)) * alpha;
                Vector2 ray = Vector2.Scale(Dir(a), radii);
                if (centre.y + ray.y * 0.96f < 0) continue;
                Vector2 n = Perp(ray.normalized);
                Vector2 basePt = centre + ray * (0.08f + 0.27f * locked);
                Vector2 collar = centre + ray * 0.72f;
                Vector2 tip = centre + ray * 0.936f;
                Vector2 ridge = centre + ray * 0.815f;
                float w = 0.092f * alpha;
                var lit = Ivory.WithA(strength);
                var mid = Gold.WithA(strength * 0.76f);
                var edge = Ivory.WithA(strength * 0.52f);
                Spark(back, ridge, ray * 0.3f, w * 1.75f, Gold.WithA(strength * 0.32f));
                Stroke(back, basePt, collar, w * 0.27f, Gold.WithA(0.02f), mid);
                Stroke(back, basePt, ridge, 0.006f, mid, lit);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 fin = centre + ray * 0.738f + n * (s * w);
                    Vector2 heel = collar - ray * 0.041f + n * (s * w * 0.54f);
                    back.AddTriangle(tip, fin, ridge, lit, mid, edge);
                    back.AddTriangle(heel, fin, ridge, mid, edge, mid);
                    Stroke(back, fin, tip, 0.0045f, lit, lit);
                    Stroke(back, heel, fin, 0.005f, lit, lit);
                    Stroke(back, collar, fin, 0.003f, mid, lit);
                    Stroke(back, basePt, heel, 0.004f, Gold.WithA(0), mid);
                }
                Spark(back, ridge, ray * 0.27f, 0.012f, lit);
                Spark(back, tip, n * 0.094f, 0.004f, edge);
                for (int j = 0; j < 3; j++)
                {
                    Vector2 band = collar - ray * (0.049f + 0.014f * j);
                    Stroke(back, band - n * 0.028f, band + n * 0.028f, 0.005f, mid, lit);
                }
            }
            if (locked <= 0) return;
            for (int i = 0; i < 144; i++)
            {
                Vector2 ray = Vector2.Scale(Dir(Tau * i / 144), radii);
                if (centre.y + ray.y * 0.75f < 0) continue;
                Stroke(back, centre + ray * (i % 3 == 0 ? 0.691f : 0.716f), centre + ray * 0.743f,
                    0.003f, Flame.WithA(0), Gold.WithA(locked * alpha * 0.6f));
            }
        }

        // Light each spoke on the moving edge, leaving the dial fixed behind it.
        float SweepLight(float angle) => 1 - Ramp(Mathf.Repeat(angle + sweep, Tau), 0, 1.34f);

        void Streamers(float amount)
        {
            float f = sweep * 3.1f;
            for (int i = 0; i < 172; i++)
            {
                float time = Mathf.Repeat(f * (0.012f + Seed(i + 75) * 0.021f) + Seed(i), 1);
                float brightness = amount * Mathf.Sin(time * Mathf.PI);
                float a = Tau * Seed(i + 121) - time * 1.65f;
                if (Mathf.Repeat(-a, Tau) > sweep) continue;
                brightness *= 0.48f + SweepLight(a);
                Vector2 p = centre + Vector2.Scale(Dir(a), radii) * (0.87f + 0.35f * time + 0.12f * Seed(i + 99));
                if (p.y < 0) continue;
                Vector2 v = Vector2.Scale(Dir(a - 1.32f), radii).normalized * (0.046f + Seed(i) * 0.16f);
                Spark(back, p, v * 1.4f, 0.029f, Flame.WithA(0.17f * brightness));
                Spark(back, p, v, 0.012f, Ivory.WithA(brightness));
            }
            for (int i = 0; i < 54; i++)
            {
                float time = Mathf.Repeat(f * 0.046f + Seed(i + 34), 1);
                Vector2 p = new(-2 + Seed(i) * 8, 0);
                Vector2 v = new(Mathf.Sign(p.x - centre.x) * (0.13f + 0.36f * Seed(i + 61)), 0.07f + 0.37f * Seed(i + 80));
                Spark(back, p + v * time, v * Mathf.Min(time, 0.7f), 0.024f * (1 - time), Gold.WithA(amount * (1 - time)));
            }
        }

        // Split the turns at the silhouette tangents. Each half keeps the same amber fringe as the blade.
        void Helix(Vector2 p, float amount, float spread, float locked, float beat)
        {
            float turns = 2.6f + 1.43f * spread - 0.75f * locked;
            float phase = sweep;
            float length = Mathf.PI * 2 * turns;
            float height = 1.27f + 0.5f * spread - 0.31f * locked;
            float width = 0.56f + 0.14f * spread - 0.16f * locked + 0.046f * beat;
            for (int i = 0; i < HalfTurns; i++)
            {
                float start = i * Mathf.PI - Mathf.Repeat(phase, Tau);
                if (start >= length || start + Mathf.PI < 0) continue;
                var r = i % 2 == 0 ? front : back;
                for (int pass = -1; pass <= 2; pass++)
                {
                    r.Break();
                    for (int j = 0; j <= 32; j++)
                    {
                        float a = j * Mathf.PI / 32;
                        float u = (start + a) / length;
                        if (pass != 0 && (u < 0 || u > 1)) continue;
                        float pulse = 0.55f + 0.45f * Mathf.Sin(u * 39 - phase * 2);
                        float fade = amount * Mathf.Clamp01(Mathf.Min(u, 1 - u) * 13);
                        float x = Mathf.Cos(a) * (i % 2 == 0 ? 1 : -1);
                        float z = Mathf.Sin(a) * (i % 2 == 0 ? 1 : -1);
                        float radius = width * (0.82f + 0.18f * Mathf.Sin(u * Mathf.PI));
                        Vector2 c = p + new Vector2(x * radius + (u - 0.5f) * 0.12f,
                            (0.46f - u) * height - z * 0.129f + x * 0.043f);
                        Vector2 n = new Vector2(height / length + 0.129f * x + 0.043f * z, 0.12f / length - z * radius).normalized;
                        float core = (0.011f + 0.012f * pulse + 0.008f * beat) * fade;
                        if (pass == 2)
                        {
                            var fleck = Gold.WithA(fade * pulse);
                            Vector2 streak = c + n * (0.046f + 0.017f * Mathf.Sin(u * 59 + phase));
                            r.Add(streak - n * 0.003f, streak + n * 0.003f, fleck, fleck);
                        }
                        else if (pass == 0)
                        {
                            Vector2 radiusVector = n * ((.049f + .012f * beat + .006f * pulse) * fade);
                            spine[j] = new Vector4(c.x, c.y, radiusVector.x, radiusVector.y);
                            if (j % 9 == 1 && i % 2 == 0)
                            {
                                Vector2 tangent = Perp(n);
                                Spark(back, c + n * 0.067f, tangent * 0.081f, 0.007f, Gold.WithA(pulse * fade));
                            }
                        }
                        else
                        {
                            r.Add(c, c + n * (core * 5f * pass), Flame.WithA(fade * 0.95f), Flame.WithA(0));
                        }
                    }
                }
                bool near = i % 2 == 0;
                Bend(wraps[i], 32, amount * (near ? 1.12f : .64f), near ? 1.6f : 4);
            }
        }

        void Rock(Vector2 p, float angle, float size, float opacity)
        {
            Vector2 v = Dir(angle) * size;
            Vector2 n = Perp(v) * 0.52f;
            Vector2 a = p + v, b = p - v * 0.27f + n, c = p - v, d = p - v * 0.6f - n * 0.68f;
            Vector2 e = p + v * 0.44f - n * 0.77f;
            Color black = new(0.094f, 0.048f, 0.047f, opacity);
            Color rust = new(0.48f, 0.235f, 0.09f, opacity);
            Color umber = new(0.23f, 0.126f, 0.079f, opacity);
            stone.AddTriangle(a, b, d, umber, black, black);
            stone.AddTriangle(b, c, d, black, rust, umber);
            stone.AddTriangle(a, d, e, rust, umber, black);
            Stroke(stone, c, d, size * 0.05f, Gold.WithA(opacity), Flame.WithA(opacity));
            Stroke(stone, e, d, size * 0.024f, rust, Gold.WithA(opacity));
        }

        void LiftDebris(Vector2 p, float amount)
        {
            float f = sweep * 3.1f;
            for (int i = 0; i < 19; i++)
            {
                float t = Mathf.Repeat(Seed(i) + f * (0.013f + Seed(i + 42) * 0.018f), 1);
                float a = Seed(i + 85) * Tau - t * 3.4f;
                float h = Mathf.Max(0, p.y - 0.73f);
                Vector2 point = new(p.x + Mathf.Cos(a) * (0.19f + Seed(i + 15) * 0.35f), h * t);
                Rock(point, a, 0.02f + 0.049f * Seed(i + 63), amount * Mathf.Sin(t * Mathf.PI));
            }
        }

        // A white edge, orange fill and a much wider falloff. Keep the whole crack in
        // stage space as its leading edge advances, so the stone never slides underneath it.
        void Fissure(Vector2 a, Vector2 b, float width, float light, float heat)
        {
            Vector2 n = Perp((b - a).normalized) * (width * 6);
            Color core = Color.Lerp(Flame, Ivory, heat).WithA(light);
            Color lava = Flame.WithA(light * 0.76f);
            for (int side = -1; side <= 1; side += 2)
            {
                front.Break();
                front.Add(a, a + side * n, lava, Flame.WithA(0));
                front.Add(b, b + side * n, lava, Flame.WithA(0));
            }
            Stroke(front, a, b, width * 1.8f, Gold.WithA(light * heat), lava);
            Stroke(front, a, b, width, core, core);
        }

        void Fracture(Vector2 floor, float age, float dim)
        {
            float heat = 1 - Ramp(age, 1, 34);
            float distance = 0.68f + 0.32f * Ramp(age, 0, 7);
            for (int i = 0; i < 15; i++)
            {
                float a = -Mathf.PI * (i + 0.32f + Seed(i) * 0.36f) / 15;
                Vector2 reach = Dir(a) * (3.3f + 3.7f * Seed(82 + i));
                reach.y *= 0.18f;
                float thickness = (i % 3 == 0 ? 0.015f : 0.0075f) * (0.42f + heat * 0.58f);
                Vector2 p = floor;
                for (int j = 1; j <= 14; j++)
                {
                    int id = i * 14 + j;
                    float u = j / 14f;
                    float reveal = Mathf.Clamp01((distance - u) * 14 + 1);
                    if (reveal <= 0) break;
                    Vector2 joint = floor + reach * u + new Vector2((Seed(id) - 0.5f) * 0.42f, (Seed(id + 191) - 0.5f) * 0.085f);
                    float w = thickness * (1 - u * 0.76f) * (0.64f + Seed(id + 67));
                    float light = dim * (1 - u * 0.64f) * Ramp(distance - u, -0.08f, 0.17f);
                    Fissure(p, Vector2.Lerp(p, joint, reveal), w, light, heat);
                    if (j % 4 == 3)
                    {
                        Vector2 branch = new((Seed(id + 28) - 0.5f) * 1.35f, -0.04f - 0.13f * Seed(id));
                        Vector2 fork = p + branch * (0.52f * reveal);
                        Fissure(p, fork, w * 0.55f, light * 0.72f, heat);
                        Fissure(fork, p + branch * reveal + Vector2.down * 0.056f, w * 0.33f, light * 0.5f, heat);
                    }
                    p = joint;
                }
            }
            // Two ground waves sweep out from the same point as the column.
            for (int i = 0; i < 2; i++)
            {
                float t = (age + 3 - 4 * i) / 17;
                if (t <= 0 || t >= 1) continue;
                float radius = 7.5f * t * (2 - t);
                for (int k = 0; k < 2; k++)
                {
                    front.Break();
                    for (int j = 0; j <= 84; j++)
                    {
                        Vector2 d = Dir(-Mathf.PI * j / 84);
                        d.y *= 0.116f;
                        float l = (1 - t) * (0.62f + 0.38f * Mathf.Cos(j * 0.61f + age * 0.17f));
                        Vector2 p = floor + d * radius;
                        Vector2 w = d * (k == 0 ? 0.09f : 0.5f);
                        front.Add(p, p - w, Ivory.WithA(l), Flame.WithA(k == 0 ? l : 0));
                    }
                }
            }
        }

        void Blast(Vector2 floor, float age, float beam)
        {
            float flash = 1 - Ramp(age, 0, 11);
            if (flash <= 0) return;
            // A fan of long, uneven blades of light launches in the gaps between the rocks.
            for (int i = 0; i < 62; i++)
            {
                float a = Mathf.PI * (i + Seed(i + 533)) / 62;
                Vector2 d = Dir(a);
                Vector2 start = floor + new Vector2(d.x * Seed(i + 783) * 0.91f, 0);
                float length = (0.61f + 3.55f * Mathf.Pow(Seed(271 + i), 2)) * (1 + 0.041f * age);
                float width = (0.015f + 0.092f * Seed(568 + i)) * flash;
                Vector2 n = Perp(d) * width;
                Vector2 end = start + d * length;
                Vector2 mid = Vector2.Lerp(start, end, 0.27f);
                back.AddTriangle(start - n, mid + n, end, Gold.WithA(beam), Gold.WithA(flash), Flame.WithA(0));
                back.AddTriangle(start - n, start + n, end, Ivory.WithA(flash), Gold.WithA(flash), Ivory.WithA(0.08f * flash));
                back.AddTriangle(start - n * 0.18f, start + n * 0.18f, end, Ivory.WithA(flash), Ivory.WithA(flash), Gold.WithA(0));
            }

            // Hot, fractured fragments already high in the air on the held contact pose.
            for (int i = 0; i < 26; i++)
            {
                float s = i % 2 == 0 ? 1 : -1;
                float height = 0.76f + Seed(i + 36) * 2.95f;
                Vector2 v = new(s * (0.25f + 0.60f * Seed(i + 19)), 1);
                Vector2 p = floor + new Vector2(s * (0.22f + 0.67f * Seed(i + 251)), 0) + v * (height + age * 0.123f);
                float size = (0.042f + 0.17f * Seed(i + 39)) * flash;
                Spark(back, p, v * size * 3, size * 0.33f, Flame.WithA(flash));
                Spark(back, p, v * size * 2, size * 0.13f, Ivory.WithA(flash));
                for (int j = 0; j < 5; j++)
                {
                    Vector2 c = p - v * (size * (1 + 0.49f * j)) + Perp(v) * ((Seed(i + j * 28) - 0.5f) * size);
                    Spark(back, c, v * size * 0.24f, size * 0.054f, Gold.WithA(flash));
                }
                Rock(p, Mathf.Atan2(v.y, v.x) + s * age * 0.11f, size, flash);
            }
        }

        void Eruption(float age, float dim, float beam)
        {
            Vector2 floor = new(centre.x, 0);
            Blast(floor, age, beam);
            Fracture(floor, age, dim);
            float flight = (age + 3) / 60f;
            // Launch the fastest splinters before the large chunks. Heavy shards settle first.
            for (int i = 0; i < 152; i++)
            {
                float s = i % 2 == 0 ? 1 : -1;
                float v = Seed(77 + i);
                float t = flight + 0.064f * Seed(i + 25);
                Vector2 velocity = new(s * (0.74f + 8 * Seed(i + 99)), 2.8f + v * 16.5f);
                Vector2 p = floor + Vector2.right * (s * (0.13f + Seed(i + 23) * 1.55f)) + t * velocity;
                p.y -= 28 * t * t;
                if (p.y < 0) continue;
                velocity.y -= 56 * t;
                if (i % 3 == 0)
                {
                    Spark(back, p, velocity * 0.039f, 0.027f * dim, Gold.WithA(beam));
                    Rock(p, s * (0.97f + t * 9 * v), 0.027f + Seed(i) * 0.108f, dim);
                }
                else Spark(back, p, velocity * 0.026f, dim * 0.019f, Ivory.WithA(dim));
            }
            for (int i = 0; i < 28; i++)
            {
                float s = i % 2 == 0 ? 1 : -1;
                float d = 0.18f + 2.12f * Seed(i);
                float size = (0.072f + 0.40f * Seed(i + 45)) * Ramp(d, 0.04f, 0.94f) * dim;
                Vector2 p = floor + new Vector2(s * d, size * (0.22f + Seed(i + 79) * 0.53f) - 0.021f);
                float angle = s > 0 ? 0.67f : 2.47f;
                Rock(p, angle + (Seed(i + 88) - 0.5f) * 1.04f, size, dim);
                Vector2 ray = Dir(angle + s * Seed(i + 32) * 0.74f);
                Vector2 flash = new(p.x, 0.028f);
                float flare = size * (0.56f + 1.49f * Seed(i + 176));
                Spark(front, flash, -ray * flare, 0.048f * beam, Gold.WithA(beam));
                Spark(front, flash, -ray * flare * 0.83f, 0.025f * beam, Ivory.WithA(beam));
                Spark(front, flash, Vector2.right * size, 0.01f * beam, Ivory.WithA(beam));
            }
            // Broken hoops expand up the light column, with their nearer halves passing in front.
            for (int i = 0; i < 5 && beam > 0; i++)
            {
                float t = flight * (2.2f + i * 0.48f);
                float y = 1.27f + i * 0.55f + t * 1.28f;
                float width = (3.65f - 0.32f * i) * (0.84f + 0.52f * t);
                for (int j = 0; j < 6; j++)
                {
                    float a = j * Tau / 6 + t * (i % 2 == 0 ? 1 : -1) + i * 1.5f;
                    var r = Mathf.Sin(a + 0.45f) > 0 || i < 2 ? back : front;
                    r.Break();
                    for (int k = 0; k <= 20; k++)
                    {
                        float u = k / 20f;
                        Vector2 q = Dir(a + u * (0.58f + Seed(i * 6 + j) * 0.45f));
                        Vector2 c = floor + new Vector2(q.x * width, y + q.y * width * 0.18f + q.x * (0.31f - i * 0.08f));
                        float thickness = (0.032f + 0.047f * Seed(i * 6 + j)) * (1 - u * u);
                        Vector2 n = new Vector2(q.x * 0.54f, q.y) * (beam * thickness);
                        float shine = k % 6 == 0 ? 1 : 0.62f;
                        r.Add(c - n, c + n, Gold.WithA(shine * beam), Ivory.WithA(beam));
                    }
                }
            }
        }
    }
}
