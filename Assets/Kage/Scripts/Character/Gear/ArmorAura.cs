using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Kage
{
    /// <summary>Yūrei's gold wake and Mugen's lightning follow the simulated seams of the mantle.</summary>
    [DefaultExecutionOrder(240)]
    public sealed class ArmorAura : MonoBehaviour
    {
        static readonly Color Gold = new(1f, 0.57f, 0.18f);
        static readonly Color Champagne = new(1f, 0.94f, 0.77f);
        static readonly Color Violet = new(0.74f, 0.24f, 1f);
        static readonly Color Lilac = new(0.96f, 0.79f, 1f);

        readonly List<Vector2> points = new(24);
        Fighter fighter;
        Ribbon ribbon, backdrop, inkLayer;
        float time, surge, alive = 1f;
        int parries;

        public ArmorAuraKind Kind { get; private set; }
        internal bool PreviewInput { get; set; }

        public static ArmorAura AttachIfLegendary(Fighter f, string armorId)
        {
            if (f == null) return null;
            f.TryGetComponent<ArmorAura>(out var aura);
            var design = ArmorDesigns.Get(armorId);
            var kind = design?.aura ?? ArmorAuraKind.None;
            if (kind == ArmorAuraKind.None)
            {
                if (aura != null)
                {
                    aura.Kind = kind;
                    aura.enabled = false;
                }
                return null;
            }
            if (aura == null) aura = f.gameObject.AddComponent<ArmorAura>();
            if (aura.Kind != kind)
            {
                aura.Hide();
                // Standalone rigs and portraits use the painted arc. On a fighter the animated halo replaces it.
                var wire = f.rig?.Bone(B.Head).Find($"Armor_{design.look}_HaloFrame");
                if (wire != null) wire.gameObject.SetActive(false);
                aura.time = aura.surge = 0f;
                aura.alive = 1f;
                aura.parries = f.ParriesMade;
            }
            aura.fighter = f;
            aura.Kind = kind;
            aura.enabled = true;
            return aura;
        }

        void LateUpdate()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            // a sprite fighter's armour is not drawn, and neither is its light
            if (fighter == null || fighter.rig == null || fighter.Sprites != null || !fighter.rig.isActiveAndEnabled ||
                fighter.rig.VisibleAlpha <= 0f || fighter.rig.ArmorCape == null)
            {
                Hide();
                return;
            }
            bool held = PreviewInput
                ? KeyBindings.Held(GameAction.Dash, Keyboard.current, Gamepad.current)
                : fighter.DashInputActive || fighter.state == FState.Dash;
            Draw(Time.deltaTime, held);
        }

        void Draw(float dt, bool held)
        {
            var cape = fighter.rig.ArmorCape;
            if (ribbon == null)
            {
                ribbon = new Ribbon("ArmorAura_Cloth", transform, MeshKit.Additive, 0);
                backdrop = new Ribbon("ArmorAura_Back", transform, MeshKit.Additive, 0);
                inkLayer = new Ribbon("ArmorAura_Ink", transform, MeshKit.Alpha, 0);
                var tint = new MaterialPropertyBlock();
                tint.SetVector("_Color", new Vector4(1.55f, 1.55f, 1.55f, 1f));
                ribbon.renderer.SetPropertyBlock(tint);
                backdrop.renderer.SetPropertyBlock(tint);
            }
            bool ko = fighter.state == FState.KO || fighter.health <= 0f;
            alive = Mathf.MoveTowards(alive, ko ? 0f : fighter.rig.VisibleAlpha, dt * 2f);
            if (fighter.ParriesMade > parries) surge = 1f;
            parries = fighter.ParriesMade;
            float target = held || fighter.state == FState.Ultimate ? 1f :
                           fighter.state == FState.Attack ? 0.65f : 0f;
            surge = Mathf.MoveTowards(surge, ko ? 0f : target, dt * (target > surge ? 7f : 2.8f));
            time += dt;
            ribbon.renderer.enabled = backdrop.renderer.enabled = inkLayer.renderer.enabled = alive > 0f;
            if (!ribbon.renderer.enabled) return;
            // The luminous threads lie over the coat, underneath the face and the near arm.
            ribbon.renderer.sortingOrder = fighter.rig.baseOrder + 239;
            backdrop.renderer.sortingOrder = Mathf.Min(fighter.rig.baseOrder, FightBuilder.FoeSortOrder) - 32;
            inkLayer.renderer.sortingOrder = backdrop.renderer.sortingOrder - 1;
            inkLayer.Begin();
            backdrop.Begin();
            ribbon.Begin();
            DrawHalo();
            DrawOrbitAndFootlight(cape);
            if (Kind == ArmorAuraKind.Void) DrawLightning(cape);
            else
            {
                DrawSpiritDragon();
                DrawGoldWake(cape);
                DrawSpiritFeathers(cape);
            }
            DrawMotes(cape);
            ribbon.End();
            backdrop.End();
            inkLayer.End();
        }

        Vector2 Local(Vector2 world) => transform.InverseTransformPoint(world + fighter.rig.PaintOffset);

        Vector2 Pin(B bone, float x, float y) => Local(fighter.rig.World(bone,
            KageModel.P(x, y) - fighter.rig.def.pivot[(int)bone]));

        void DrawLightning(SoftChains cape)
        {
            Vector2 shoulder = Pin(B.ArmNU, 897, 261);
            Vector2 pin = Pin(B.Chest, 857, 309);
            Vector2 mid = Local(cape.SeamPoint(1, 0.49f));
            Vector2 tip = Local(cape.SeamPoint(1, 1f));
            Vector2 inner = Local(cape.SeamPoint(0, 0.92f));
            float phase = time * 9f;
            float age = Mathf.Repeat(time + 0.16f, 1.72f);
            float light = alive * (0.74f + 0.26f * surge);
            DrawStormField(pin, light);
            float Flash(float delay) => Mathf.Clamp01(1f - Mathf.Abs(age - delay) / (0.19f + surge * 0.09f));
            if (age > 0.81f) return;
            Bolt(ribbon, pin, shoulder, 0.025f, phase, light * Flash(0.14f));
            Bolt(ribbon, shoulder, mid, 0.052f, phase + 3f, light * Flash(0.27f));
            Bolt(ribbon, mid, tip, 0.065f, phase + 7f, light * Flash(0.39f));
            Vector2 branch = points[6];
            Bolt(ribbon, mid, inner, 0.043f, phase + 9f, light * Flash(0.45f) * 0.77f);
            Vector2 fork = tip + new Vector2(-fighter.rig.facing * (0.08f + 0.19f * surge), 0.09f);
            Bolt(ribbon, branch, fork, 0.04f, phase + 2f, light * Flash(0.46f) * 0.7f);
            Vector2 collar = Pin(B.Chest, 803, 250);
            Bolt(ribbon, pin, Vector2.Lerp(collar, Pin(B.Chest, 727, 212), surge), 0.043f,
                 phase + 4f, light * Flash(0.14f));
            for (int i = 0; i < 3; i++)
            {
                Vector2 dir = new(fighter.rig.facing * (0.45f - i * 0.65f), 0.6f + (i % 2) * 0.4f);
                Glint(shoulder + dir * (age * 0.47f), 0.024f, Lilac.WithA(light * Flash(0.20f)));
            }
        }

        // Draw three independent discharges in the negative space around the mantle.
        // Their paths hold between strikes, with a quick return stroke on the same fork.
        void DrawStormField(Vector2 clasp, float light)
        {
            float face = fighter.rig.facing;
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
                Vfx.SoftBlob(backdrop, elbow, 0.25f, 0.20f, Violet.WithA(ink * 0.15f), 0f, 16);
                Bolt(backdrop, origin, elbow, 0.080f, seed, ink);
                Vector2 split = points[5];
                Bolt(backdrop, elbow, end, 0.073f, seed + 4f, ink);
                Bolt(backdrop, split, split + Offset(0.28f, i == 1 ? 0.15f : -0.16f), 0.042f, seed + 2f, ink * 0.66f);
                Glint(backdrop, elbow, 0.027f, Lilac.WithA(ink));
            }
        }

        void Bolt(Ribbon layer, Vector2 a, Vector2 b, float width, float phase, float light)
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

        // Four calligraphic strokes form a serpentine body and a swept mane.
        // The brows, horn, eye slit and long muzzle keep the spirit readable at armory scale.
        void DrawSpiritDragon()
        {
            float face = fighter.rig.facing;
            Vector2 shoulder = Pin(B.Chest, 937, 252);
            float sway = 0.029f * Mathf.Sin(time * 1.9f);
            Vector2 P(float x, float y) => shoulder + new Vector2(x * face, y);
            Vector2 neck = P(-0.47f, 0.19f + sway);
            Color amber = Gold.WithA(alive * 0.78f);
            Color pearl = Champagne.WithA(alive * 0.94f);
            Color shade = new Color(0.66f, 0.53f, 0.76f, alive * 0.75f);
            Stroke(P(-0.10f,-0.31f), P(-0.35f,-0.05f+sway), P(-0.96f,-0.18f), neck, 0.042f, amber, pearl);
            Stroke(P(-0.18f,-0.30f), P(-0.49f,0.01f+sway), P(-0.84f,-0.09f), neck, 0.018f, shade, pearl);
            Stroke(P(-0.64f,0.51f+sway), P(-0.69f,0.33f+sway), P(-0.44f,0.32f+sway), neck, 0.036f, shade, pearl);
            Stroke(P(-0.68f,0.39f+sway), P(-0.61f,0.25f+sway), P(-0.49f,0.36f+sway), neck, 0.021f, amber, pearl);
            Vector2 H(float x, float y) => neck + new Vector2(x * face, y);
            Stroke(H(-0.17f,0.22f), H(-0.07f,0.10f), H(-0.08f,0.16f), H(0.03f,0.04f), 0.013f, amber, pearl);
            Stroke(H(-0.12f,0.19f), H(-0.06f,0.13f), H(-0.04f,0.17f), H(0.05f,0.05f), 0.009f, shade, pearl);
            Stroke(H(-0.16f,0f), H(-0.10f,-0.025f), H(-0.02f,0.075f), H(0.08f,0.015f), 0.021f, shade, pearl);
            // Upper jaw in profile. The undercut between this and the lower jaw is left open.
            inkLayer.Break();
            inkLayer.Add(H(-0.095f,0.082f), H(-0.080f,0.006f), pearl, shade);
            inkLayer.Add(H(-0.009f,0.086f), H(-0.025f,-0.045f), pearl, shade);
            inkLayer.Add(H(0.060f,0.050f), H(0.051f,-0.014f), pearl, pearl);
            inkLayer.Add(H(0.098f,0.018f), H(0.091f,-0.013f), pearl, shade);
            inkLayer.Add(H(0.154f,0.006f), H(0.143f,-0.016f), pearl, pearl);
            inkLayer.Break();
            Color umber = new Color(0.40f, 0.14f, 0.12f, alive);
            inkLayer.AddTriangle(H(0.003f,0.048f), H(0.063f,0.026f), H(0.027f,0.020f), umber, umber, amber);
            inkLayer.AddTriangle(H(-0.019f,0.074f), H(0.066f,0.035f), H(0.033f,0.052f), pearl, amber, pearl);
            inkLayer.AddTriangle(H(0.129f,0.004f), H(0.154f,0.006f), H(0.144f,-0.003f), shade, umber, umber);
            Stroke(H(-0.03f,-0.032f), H(0.037f,-0.082f), H(0.102f,-0.040f), H(0.145f,-0.019f), 0.011f, shade, pearl);
            Stroke(H(0.126f,0f), H(0.19f,0.07f), H(0.23f,-0.013f), H(0.24f,0.055f), 0.004f, amber, pearl);
        }

        void Stroke(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float width, Color left, Color right)
        {
            inkLayer.Break();
            for (int j = 0; j <= 24; j++)
            {
                float u = j / 24f, v = 1f - u;
                Vector2 p = v*v*v*a + 3f*v*v*u*b + 3f*v*u*u*c + u*u*u*d;
                Vector2 n = Vector2.Perpendicular(v*v*(b-a) + 2f*v*u*(c-b) + u*u*(d-c)).normalized;
                n *= width * Mathf.Sin(u * Mathf.PI);
                inkLayer.Add(p - n, p + n, left, right);
            }
            inkLayer.Break();
        }

        void DrawGoldWake(SoftChains cape)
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
                    Vector2 p = Local(cape.SeamPoint(k, u));
                    float bow = Mathf.Sin(u * Mathf.PI);
                    p.x -= fighter.rig.facing * bow * (0.08f + 0.06f * Mathf.Sin(u * 6f - time * 7f));
                    p.y += bow * 0.06f;
                    points.Add(p);
                }
                float light = alive * (0.48f + 0.52f * surge) * Mathf.Clamp01((end - start) * 5f);
                Vfx.SoftLine(ribbon, points, 0.012f, 0.045f, Gold.WithA(light * 0.78f));
                Vfx.SoftLine(ribbon, points, 0.002f, 0.012f, Champagne.WithA(light));
                Glint(points[points.Count - 1], 0.026f, Champagne.WithA(light));
            }
        }

        // The feathers emerge at staggered points on the outer seam. Their folded
        // vanes open in flight, drift away from the silk and taper to a sharp tip.
        void DrawSpiritFeathers(SoftChains cape)
        {
            float facing = fighter.rig.facing;
            for (int i = 0; i < 6; i++)
            {
                float intensity = 0.74f + 0.26f * surge;
                if (intensity <= 0f) continue;
                float u = Mathf.Repeat(time * (0.68f + 0.035f * i) + 0.38197f * i, 1f);
                Vector2 p = Local(cape.SeamPoint(i % 2, 0.24f + 0.12f * i));
                float side = i % 3 == 0 ? facing : -facing;
                p += new Vector2(side * (0.13f + u * (0.43f + 0.12f * surge)),
                                 u * 0.41f + 0.11f * Mathf.Sin(Mathf.PI * u));
                float angle = -0.45f + u * 1.34f + 0.34f * Mathf.Sin(i * 2.5f + time * 3f);
                Vector2 axis = new(-facing * Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 across = Vector2.Perpendicular(axis);
                float size = (0.075f + 0.025f * (i % 3) + 0.065f * surge) * Mathf.Sin(Mathf.PI * u);
                float alpha = alive * intensity * Mathf.Min(1f, (1f - u) * 4f);
                Vector2 tip = p + axis * size;
                Vector2 low = p - axis * (size * 0.52f);
                Vector2 bend = p + across * size * 0.15f;
                Color amber = Gold.WithA(alpha * 0.88f);
                Color pearl = Champagne.WithA(alpha);
                ribbon.AddTriangle(low, bend, p - across * size * 0.20f, amber, pearl, amber);
                ribbon.AddTriangle(p - across * size * 0.20f, bend, tip, amber, pearl, pearl);
                ribbon.AddTriangle(low, p + across * size * 0.32f, bend, amber, pearl, pearl);
                ribbon.AddTriangle(bend + axis * size * 0.16f, p + across * size * 0.32f, tip, pearl, amber, pearl);
                if (i % 2 == 0) Glint(tip, size * 0.23f, pearl);
            }
            if (surge <= 0f) return;

            // A bright, tapered brushstroke unfurls outside the back silhouette as Shift is held.
            Vector2 root = Local(cape.SeamPoint(1, 0.15f));
            Vector2 hem = Local(cape.SeamPoint(1, 1f));
            float phase = Mathf.Repeat(time / 0.86f, 1f);
            float begin = Mathf.Max(0f, phase * 1.48f - 0.5f);
            float end = Mathf.Min(1f, phase * 1.48f);
            ribbon.Break();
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
                ribbon.Add(p - n * width, p + n * width, Gold.WithA(surge * alive * 0.65f),
                           Champagne.WithA(surge * alive));
            }
            ribbon.Break();
        }

        void DrawHalo()
        {
            bool spirit = Kind == ArmorAuraKind.Spirit;
            Color edge = spirit ? Gold : Violet;
            Color core = spirit ? Champagne : Lilac;
            // Match the painted HaloFrame in the head's bind pose, including flips and impact offsets.
            Vector2 center = Pin(B.Head, 899, 144);
            Vector2 xAxis = Pin(B.Head, 760, 144) - center;
            Vector2 yAxis = Pin(B.Head, 899, 5) - center;
            Vector2 Radial(float angle) => xAxis * Mathf.Cos(angle) + yAxis * Mathf.Sin(angle);
            float rotation = time * (spirit ? 0.39f : -0.32f);
            float pulse = 0.89f + 0.11f * Mathf.Sin(time * 2.1f);
            float light = alive * pulse * (0.90f + 0.10f * surge);
            const int steps = 88;
            Vfx.SoftBlob(backdrop, center, xAxis.magnitude * 1.35f, yAxis.magnitude * 1.35f,
                         edge.WithA(light * 0.13f), 0.45f, 40);
            // Two engraved rails enclose a band of slowly revolving lozenges.
            for (int rail = 0; rail < 2; rail++)
            {
                float radius = rail == 0 ? 0.872f : 1f;
                for (int i = 0; i <= steps; i++)
                {
                    Vector2 ray = Radial(i * (2f * Mathf.PI / steps));
                    Color metal = edge.WithA(light * (rail == 0 ? 0.68f : 0.94f));
                    float w = rail == 0 ? 0.007f : 0.012f;
                    backdrop.Add(center + ray * (radius - w), center + ray * (radius + w), metal, metal);
                }
                backdrop.Break();
            }
            for (int i = 0; i < 32; i++)
            {
                float a = rotation * 0.27f + i * (2f * Mathf.PI / 32f);
                Vector2 ray = Radial(a), tangent = Radial(a + Mathf.PI * 0.5f);
                Vector2 p = center + ray * 0.936f;
                Color ink = edge.WithA(light);
                if (i % 2 == 0)
                {
                    float span = spirit ? 0.022f : 0.032f;
                    backdrop.AddTriangle(p + ray*0.038f, p - tangent*span, p - ray*0.036f, core.WithA(light), ink, ink);
                    backdrop.AddTriangle(p + ray*0.038f, p - ray*0.036f, p + tangent*span, ink, ink, core.WithA(light));
                }
                else
                    backdrop.AddTriangle(p - ray*0.026f, p + tangent*0.024f, p + ray*0.029f, ink, ink, ink);
            }
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f;
                Vector2 ray = Radial(a), tangent = Radial(a + Mathf.PI * 0.5f);
                Vector2 p = center + ray;
                Color enamel = edge.WithA(light), hot = core.WithA(light);
                float spike = i == 1 ? 0.29f : 0.15f;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2 wing = tangent * (0.042f * side);
                    backdrop.AddTriangle(p + ray*spike, p + wing, p, enamel, enamel, hot);
                    backdrop.AddTriangle(p - ray*0.12f, p, p + wing, enamel, hot, enamel);
                    backdrop.AddTriangle(p + tangent*(0.104f*side), p + ray*0.023f, p - ray*0.023f, enamel, hot, enamel);
                }
                Glint(backdrop, p, i == 1 ? 0.065f : 0.038f, hot);
            }
            for (int i = 0; i <= steps; i++)
            {
                float angle = i * (2f * Mathf.PI / steps);
                Vector2 ray = Radial(angle);
                float wave = 0.5f + 0.5f * Mathf.Cos(angle - rotation - 2.3f);
                float highlight = wave * wave * wave;
                float width = (0.006f + 0.014f * highlight) * pulse;
                Color ink = Color.Lerp(edge, core, highlight * (spirit ? 0.90f : 0.46f))
                    .WithA(light * (0.28f + 0.70f * highlight));
                backdrop.Add(center + ray * (1f - width), center + ray * (1f + width), ink, ink);
            }
            backdrop.Break();

            // The gold lights orbit continuously. The violet charge runs a short jagged arc, then goes dark.
            float beat = Mathf.Repeat(time + 0.18f, 1.92f);
            float flicker = Mathf.Clamp01(1f - Mathf.Abs(beat - 0.22f) / 0.22f);
            float head = rotation + (spirit ? 2.3f : beat * 4.4f);
            for (int i = 0; i < (spirit ? 3 : 1); i++)
            {
                float energy = light * (spirit ? (0.65f + 0.35f * flicker) / (1f + i * 0.6f) : flicker);
                if (energy < 0.01f) continue;
                points.Clear();
                for (int j = 0; j <= 14; j++)
                {
                    float u = j / 14f;
                    float a = head + i * 2.35f - (1f - u) * (spirit ? 0.40f : 0.86f);
                    float kink = spirit ? 0f : 0.043f * Mathf.Sin(j * 2.24f + Mathf.Floor(beat * 21f));
                    points.Add(center + Radial(a) * (1f + kink));
                }
                Vfx.SoftLine(backdrop, points, 0.002f, 0.016f, edge.WithA(energy));
                Vfx.SoftLine(backdrop, points, 0.001f, 0.006f, core.WithA(energy));
                Glint(backdrop, points[points.Count - 1], (spirit ? 0.020f : 0.031f) * (1f + flicker * 0.3f), core.WithA(energy));
            }
        }

        void DrawOrbitAndFootlight(SoftChains cape)
        {
            bool spirit = Kind == ArmorAuraKind.Spirit;
            Color edge = spirit ? Gold : Violet;
            Color core = spirit ? Champagne : Lilac;
            Vector2 waist = Pin(B.Hips, 870, 422);
            Vector2 hem = Local(cape.SeamPoint(1, 0.85f));
            Vector2 center = Vector2.Lerp(waist, hem, 0.30f);
            float radius = Mathf.Clamp(Mathf.Abs(hem.x - waist.x) * 0.60f + 0.23f, 0.38f, 0.64f);
            // Two tapered sweeps pass alternately behind and in front of the lower coat.
            for (int side = 0; side < 2; side++)
            {
                Ribbon layer = side == 0 ? backdrop : ribbon;
                layer.Break();
                for (int j = 0; j <= 30; j++)
                {
                    float u = j / 30f;
                    float a = (side + u) * Mathf.PI;
                    float x = Mathf.Cos(a);
                    float y = Mathf.Sin(a) * (0.16f + 0.04f * Mathf.Cos(time * 1.32f))
                            + x * (0.14f + 0.07f * Mathf.Sin(time * 1.32f));
                    Vector2 pos = center + new Vector2(fighter.rig.facing * x * radius, y);
                    float wave = 0.5f + 0.5f * Mathf.Cos(a - time * 1.63f);
                    float weight = (0.23f + 0.77f * wave * wave) * Mathf.Sin(Mathf.PI * u);
                    float w = weight * (spirit ? 0.014f : 0.009f) * (1f + surge * 0.35f);
                    layer.Add(pos - Vector2.up * w, pos + Vector2.up * w,
                              edge.WithA(alive * weight * 0.50f), core.WithA(alive * weight * 0.84f));
                }
                layer.Break();
            }

            // Ground stays on the stage during jumps; the reflection fades as the boots lift.
            float lift = Mathf.Max(0f, fighter.Pos.y);
            float glow = alive * Mathf.Clamp01(1f - lift / 0.75f) * (0.72f + 0.18f * surge + 0.10f * Mathf.Sin(time * 2.1f));
            Vector2 feet = (Pin(B.FootN, 824, 811) + Pin(B.FootF, 944, 811)) * 0.5f;
            feet.y = transform.InverseTransformPoint(new Vector3(0f, 0.013f, 0f)).y;
            Vfx.SoftBlob(backdrop, feet, 0.49f, 0.057f, edge.WithA(glow * 0.42f), 0.02f, 36);
            Vfx.SoftBlob(backdrop, feet, 0.33f, 0.013f, core.WithA(glow * 0.56f), 0.04f, 32);
            if (glow <= 0.01f) return;
            for (int side = -1; side <= 1; side += 2)
            {
                float wind = Mathf.Sin(time * 1.7f + side) * 0.065f;
                Vector2 P(float x, float y) => feet + new Vector2(x * side, y);
                Color shadow = (spirit ? new Color(0.47f, 0.37f, 0.46f) : new Color(0.32f, 0.10f, 0.43f)).WithA(glow * 0.75f);
                Stroke(P(0.27f,0.02f), P(0.77f,0.03f), P(0.45f,0.17f+wind), P(0.70f,0.30f+wind),
                       0.031f, shadow, edge.WithA(glow * 0.70f));
                Stroke(P(0.39f,0.03f), P(0.70f,0.06f), P(0.58f,0.23f+wind), P(0.75f,0.18f+wind),
                       0.010f, shadow, core.WithA(glow * 0.82f));
            }
            for (int ring = 0; ring < 2; ring++)
            {
                for (int j = 0; j <= 64; j++)
                {
                    float a = j * (2f * Mathf.PI / 64f);
                    Vector2 ray = new(Mathf.Cos(a) * (ring == 0 ? 0.54f : 0.42f),
                                      Mathf.Sin(a) * (ring == 0 ? 0.060f : 0.044f));
                    Vector2 p = feet + ray;
                    Vector2 n = new Vector2(Mathf.Cos(a) * 0.11f, Mathf.Sin(a)).normalized * 0.0037f;
                    float sweep = Mathf.Cos(3f * a + time * 1.8f);
                    Color ink = Color.Lerp(edge, core, 0.5f + 0.5f * sweep).WithA(glow * (0.75f + 0.24f * sweep));
                    backdrop.Add(p - n, p + n, ink, ink);
                }
                backdrop.Break();
            }
            Glint(backdrop, feet + Vector2.down * 0.06f, 0.037f, core.WithA(glow));
        }

        void DrawMotes(SoftChains cape)
        {
            for (int i = 0; i < 8; i++)
            {
                float age = Mathf.Repeat(time * (0.67f + i * 0.021f) + i * 0.38197f, 1f);
                Vector2 p = Local(cape.SeamPoint(i % 2, Mathf.Repeat(i * 0.618f, 1f)));
                p.x += fighter.rig.facing * (i % 3 == 0 ? 1f : -1f) * (0.16f + age * 0.35f);
                p.y += age * (0.35f + 0.018f * i);
                Color color = Kind == ArmorAuraKind.Void ? Lilac : Gold;
                float intensity = alive * Mathf.Sin(age * Mathf.PI);
                Glint(backdrop, p, 0.014f + surge * 0.006f, color.WithA(intensity));
                if (i % 2 == 0)
                    backdrop.AddTriangle(p + new Vector2(-0.006f, 0.028f), p + Vector2.right * 0.004f,
                                         p - Vector2.up * 0.005f, color.WithA(0f), color.WithA(intensity), color.WithA(intensity));
            }
        }

        void Glint(Vector2 p, float size, Color color) => Glint(ribbon, p, size, color);

        static void Glint(Ribbon layer, Vector2 p, float size, Color color)
        {
            Vfx.SoftBlob(layer, p, size * 0.36f, size, color, 0.12f, 8);
            Vfx.SoftBlob(layer, p, size * 0.8f, size * 0.24f, color, 0.12f, 8);
        }

        void Hide()
        {
            if (ribbon != null) ribbon.renderer.enabled = false;
            if (backdrop != null) backdrop.renderer.enabled = false;
            if (inkLayer != null) inkLayer.renderer.enabled = false;
        }

        void OnDisable() => Hide();

        void OnDestroy()
        {
            Release(ribbon);
            Release(backdrop);
            Release(inkLayer);
        }

        static void Release(Ribbon layer)
        {
            if (layer == null) return;
            if (Application.isPlaying)
            {
                Destroy(layer.mesh);
                if (layer.renderer != null) Destroy(layer.renderer.gameObject);
            }
            else
            {
                DestroyImmediate(layer.mesh);
                if (layer.renderer != null) DestroyImmediate(layer.renderer.gameObject);
            }
        }
    }
}
