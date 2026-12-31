using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The weapon styles' effects (docs/weapon-styles.md), on the effekseer-vfx craft rules as the rest of
    /// <see cref="Vfx"/>: a time structure (contact, a body that changes shape, secondary motion, dissipation), value layering (a
    /// white-hot core, a saturated body, a dark rim or residue in alpha blend), eased travel, and elements that differ in shape,
    /// motion and rhythm rather than colour:
    /// <list type="bullet">
    /// <item><b>Violet</b> (Shizuka): long thin lines and lens cuts that open and thin from the tips.</item>
    /// <item><b>Lightning</b> (Tsubame): the jagged <see cref="Bolt"/> that doesn't travel; afterimages.</item>
    /// <item><b>Hell fire</b> (Onikiri): cracks in the floor that cool from white to red to dark.</item>
    /// <item><b>Water</b> (Mizuchi): droplets under gravity.</item>
    /// <item><b>Shadow</b> (Yamigama): alpha-black bodies with a violet edge.</item>
    /// </list>
    /// </summary>
    public partial class Vfx
    {
        static readonly Color InkViolet = new(0.05f, 0.02f, 0.09f, 1f);

        // =====================================================================================
        //  THE IMPACT FRAME: a tint behind the fighters for a couple of frames (GameFeel.ImpactFrame)
        // =====================================================================================
        MeshRenderer _sky;
        MaterialPropertyBlock _skyMpb;          // made on first use: a MonoBehaviour can't create one in a field initializer
        /// <summary>Sorted over the arena's backdrop and floor (-1100 and below) and under every fighter (1000 and up).</summary>
        const int SkyOrder = -900;

        void TickSky()
        {
            bool impact = GameFeel.ImpactVisible;
            if (_sky == null)
            {
                if (!impact) return;
                var go = new GameObject("ImpactSky");
                go.transform.SetParent(transform, false);
                _sky = MeshKit.MakeRenderer("ImpactSkyMesh", go.transform, MeshKit.Quad(1f, 1f, Color.white), MeshKit.Alpha, SkyOrder);
            }
            _sky.enabled = impact;
            if (!impact) return;
            var cam = Camera.main;
            if (cam != null)
            {
                float h = cam.orthographic ? cam.orthographicSize * 2f + 2f : 40f, w = h * Mathf.Max(1f, cam.aspect) + 2f;
                _sky.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
                _sky.transform.localScale = new Vector3(w, h, 1f);
            }
            _skyMpb ??= new MaterialPropertyBlock();
            _skyMpb.SetVector("_Color", GameFeel.impactTint);
            _sky.SetPropertyBlock(_skyMpb);
        }

        // =====================================================================================
        //  SHARED STROKES
        // =====================================================================================
        /// <summary>A centre-bright strip from a to b between path fractions [from, to], half-width w with a sine profile (both halves meet at the core).</summary>
        static void Strip(Ribbon rib, Vector2 a, Vector2 b, float from, float to, float w, Color edge, Color centre, int seg = 18, float bow = 0f)
        {
            if (to <= from) return;
            Vector2 d = b - a;
            Vector2 n = new Vector2(-d.y, d.x).normalized;
            for (int half = 0; half < 2; half++)
            {
                rib.Break();
                for (int i = 0; i <= seg; i++)
                {
                    float s = Mathf.Lerp(from, to, i / (float)seg);
                    float prof = Mathf.Sin(Mathf.Clamp01((s - from) / (to - from)) * Mathf.PI);
                    Vector2 c = a + d * s + n * (Mathf.Sin(s * Mathf.PI) * bow);
                    float ww = w * prof;
                    if (half == 0) rib.Add(c + n * ww, c, edge, centre);
                    else rib.Add(c, c - n * ww, centre, edge);
                }
            }
        }

        // =====================================================================================
        //  VIOLET (Shizuka)
        // =====================================================================================
        /// <summary>
        /// The one long thin line (craft §5.6): the path of a draw nobody saw, drawn across in a few frames, held, then thinning from
        /// where it started. A soft body, a white-hot core, a dark residue under it that outlives the light.
        /// </summary>
        public void ArtLine(Vector2 a, Vector2 b, Color body, Color hot, float life = 0.9f, float width = 0.03f)
        {
            if ((b - a).sqrMagnitude < 1e-4f) return;
            Dyn("ArtLine", AddHDR(2.6f), Order + 52, life, true, (rib, u) =>
            {
                float head = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u / 0.07f));
                float tail = KMath.Apply(Ease.InCubic, Mathf.Clamp01((u - 0.3f) / 0.7f));
                float w = width * (1f - 0.75f * KMath.Apply(Ease.InQuad, u));
                Strip(rib, a, b, tail, head, w * 3.2f, body.WithA(0f), body.WithA(0.55f * (1f - u)), 24);
                Strip(rib, a, b, tail, head, w, hot.WithA(0f), hot.WithA(1f - u * 0.7f), 24);
            });
            Dyn("ArtLineResidue", MeshKit.Alpha, Order + 44, life * 1.5f, true, (rib, u) =>
            {
                float tail = KMath.Apply(Ease.InQuad, u), head = Mathf.Clamp01(u / 0.07f);
                Strip(rib, a, b, tail, head, width * 2.4f, InkViolet.WithA(0f), InkViolet.WithA(0.5f * (1f - u)), 16);
            });
        }

        /// <summary>
        /// A lens cut (the JS violet mark): a thin lens of light at <paramref name="angleDeg"/> that opens from its centre to its tips in the
        /// first fifth of its life, then thins away; a dark backing a little wider behind it, a white core inside.
        /// </summary>
        public void LensCut(Vector2 c, float angleDeg, float scale, Color body, Color hot, float life = 0.55f)
        {
            Vector2 d = KMath.Dir(angleDeg) * (0.72f * scale);
            Vector2 a = c - d, b = c + d;
            Dyn("LensBack", MeshKit.Alpha, Order + 46, life, true, (rib, u) =>
            {
                float open = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u / 0.2f));
                Strip(rib, a, b, 0.5f - 0.5f * open, 0.5f + 0.5f * open, 0.1f * scale * (1f - u), InkViolet.WithA(0f), InkViolet.WithA(0.6f * (1f - u)), 14);
            });
            Dyn("LensCut", AddHDR(2.8f), Order + 51, life, true, (rib, u) =>
            {
                float open = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u / 0.2f));
                float w = 0.07f * scale * (1f - KMath.Apply(Ease.InQuad, u));
                float lo = 0.5f - 0.5f * open, hi = 0.5f + 0.5f * open;
                Strip(rib, a, b, lo, hi, w, body.WithA(0f), body.WithA(0.9f * (1f - u)), 14);
                Strip(rib, a, b, lo + 0.08f, hi - 0.08f, w * 0.32f, hot.WithA(0f), hot.WithA(1f - u * 0.5f), 14);
            });
            Star(c, 0.18f * scale, hot, body, 0.08f, 4, true, Order + 60, 0.4f);
        }

        /// <summary>Shizuka's silent cut opening on a foe: a lens cut across the body, a contact flash, violet sparks that hang, petals of light.</summary>
        public void SilentCut(Vector2 p, float dir, float scale)
        {
            Color col = KMath.Hex("#a46bff"), hot = KMath.Hex("#f0e6ff");
            LensCut(p, dir > 0f ? -24f : 204f, scale, col, hot, 0.6f);
            Ring(p, 0.06f, 0.7f * scale, 0.05f * scale, col, 0.3f, true, 1f, 2.2f);
            for (int i = 0; i < Mathf.RoundToInt(10 * scale); i++)
                Emit(_sparks, p, KMath.Dir(Random.Range(0f, 360f)) * Random.Range(1.5f, 4.5f) * scale, Random.Range(0.025f, 0.045f), Random.Range(0.3f, 0.6f), i % 3 == 0 ? hot : col);
            for (int i = 0; i < 4; i++)
                Emit(_motes, p + Random.insideUnitCircle * 0.25f, Random.insideUnitCircle * 0.3f + Vector2.down * 0.2f, Random.Range(0.06f, 0.1f), Random.Range(0.6f, 1f), hot.WithA(0.7f));
        }

        // =====================================================================================
        //  HELL FIRE (Onikiri)
        // =====================================================================================
        /// <summary>
        /// Cracks racing out along the floor from <paramref name="x"/>: jagged glowing lines that grow out fast, then cool from white-hot to
        /// the body colour to a dark scar (ground feedback, craft §5.8).
        /// </summary>
        public void GroundCracks(float x, int n, float minLen, float maxLen, Color col, Color hot, float life, float floor = 0f)
        {
            var dirs = new float[n]; var lens = new float[n]; var lift = new float[n];
            var jag = new float[n * 6];
            for (int i = 0; i < n; i++)
            {
                dirs[i] = i % 2 == 0 ? 1f : -1f;
                lens[i] = Random.Range(minLen, maxLen);
                lift[i] = Random.Range(0.005f, 0.06f);
                for (int k = 0; k < 6; k++) jag[i * 6 + k] = Random.Range(-0.025f, 0.025f);
            }
            System.Action<Ribbon, float, bool> build = (rib, u, core) =>
            {
                float grow = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u / 0.22f));
                for (int i = 0; i < n; i++)
                {
                    rib.Break();
                    float w = (core ? 0.012f : 0.035f) * (1f - u * 0.6f);
                    for (int k = 0; k <= 5; k++)
                    {
                        float s = k / 5f * grow;
                        Vector2 c = new(x + dirs[i] * lens[i] * s, floor + 0.015f + lift[i] * s + jag[i * 6 + k]);
                        float a = (1f - s * 0.5f) * (1f - u);
                        Color cc = core ? Color.Lerp(hot, col, Mathf.Clamp01(u * 2.5f)).WithA(a) : col.WithA(a * 0.6f);
                        rib.Add(c + Vector2.up * w, c - Vector2.up * w, cc, cc);
                    }
                }
            };
            Dyn("Cracks", AddHDR(1.8f), Order - 5, life, false, (rib, u) => build(rib, u, false));
            Dyn("CracksCore", AddHDR(2.6f), Order - 4, life * 0.7f, false, (rib, u) => build(rib, u, true));
        }

        // =====================================================================================
        //  WATER (Mizuchi)
        // =====================================================================================
        /// <summary>A splash of water at p along dir: a flash, a ring, droplets thrown out and falling.</summary>
        public void Splash(Vector2 p, Vector2 dir, Color col, Color hot, float scale)
        {
            Star(p, 0.35f * scale, hot, col, 0.09f, 6, true, Order + 60);
            Ring(p, 0.06f, 0.65f * scale, 0.06f * scale, col, 0.3f, true, 1f, 2f);
            Vector2 d = dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector2.up;
            for (int i = 0; i < Mathf.RoundToInt(14 * scale); i++)
            {
                Vector2 v = (d + Random.insideUnitCircle * 0.9f + Vector2.up * 0.6f).normalized * Random.Range(2.5f, 6f) * scale;
                Emit(_sparks, p, v, Random.Range(0.03f, 0.06f), Random.Range(0.35f, 0.7f), Random.value < 0.4f ? hot : col);
            }
        }

        /// <summary>The spear's sweet spot: a small crisp splash off the tip, along the thrust.</summary>
        public void TipSplash(Vector2 p, Vector2 dir) => Splash(p, dir, KMath.Hex("#2f9dff"), KMath.Hex("#d4f1ff"), 0.6f);

        // =====================================================================================
        //  SHADOW (Yamigama)
        // =====================================================================================
        /// <summary>
        /// A scythe crescent through c (the dark element, craft §3: an alpha-black body with a lit edge): the arc sweeps open in the first
        /// quarter of its life, thick in the middle and thin at the tips, then erodes from the tips; a violet body and a hot outer edge.
        /// </summary>
        public void ScytheCrescent(Vector2 c, float rotDeg, float scale, float dir, Color col, Color hot, Color deep)
        {
            float R = 0.95f * scale;
            float rot = rotDeg * Mathf.Deg2Rad;
            Vector2 L(float x, float y)
            {
                x *= dir;
                return c + new Vector2(x * Mathf.Cos(rot) - y * Mathf.Sin(rot), x * Mathf.Sin(rot) + y * Mathf.Cos(rot));
            }
            System.Action<Ribbon, float, int> arc = (rib, u, layer) =>
            {
                float sweep = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u / 0.25f));
                float erode = KMath.Apply(Ease.InQuad, Mathf.Clamp01((u - 0.35f) / 0.65f));
                const float a0 = -1.35f, span = 2.7f;
                float lo = a0 + span * 0.5f * erode, hi = a0 + span * sweep - span * 0.5f * erode;
                if (hi <= lo) return;
                rib.Break();
                for (int i = 0; i <= 24; i++)
                {
                    float a = Mathf.Lerp(lo, hi, i / 24f);
                    float thick = Mathf.Sin(Mathf.Clamp01((a - a0) / span) * Mathf.PI);
                    float outer = R * (layer == 0 ? 1.06f : 1f), inner = R * (1f - (layer == 2 ? 0.05f : 0.2f) * thick);
                    Vector2 po = L(Mathf.Cos(a) * outer, Mathf.Sin(a) * outer), pi = L(Mathf.Cos(a) * inner - R * 0.1f * thick, Mathf.Sin(a) * inner);
                    Color co, ci;
                    if (layer == 0) { co = ci = deep.WithA(0.75f * (1f - u)); }
                    else if (layer == 1) { co = col.WithA(0.9f * (1f - u)); ci = col.WithA(0f); }
                    else { co = hot.WithA(1f - u); ci = hot.WithA(0f); }
                    rib.Add(po, pi, co, ci);
                }
            };
            Dyn("ScytheDark", MeshKit.Alpha, Order + 44, 0.6f, true, (rib, u) => arc(rib, u, 0));
            Dyn("Scythe", AddHDR(2.4f), Order + 50, 0.6f, true, (rib, u) => arc(rib, u, 1));
            Dyn("ScytheEdge", AddHDR(3f), Order + 52, 0.45f, true, (rib, u) => arc(rib, u, 2));
            for (int i = 0; i < Mathf.RoundToInt(10 * scale); i++)
                Emit(_sparks, c, KMath.Dir(Random.Range(0f, 360f)) * Random.Range(1.5f, 5f) * Mathf.Sqrt(scale), Random.Range(0.025f, 0.05f), Random.Range(0.3f, 0.6f), i % 3 == 0 ? hot : col);
        }

        /// <summary>The chain sickle's reap: a dark burst that draws inward, then a violet ring and sparks.</summary>
        public void ReapBurst(Vector2 p, Vector2 dir)
        {
            Color col = KMath.Hex("#9a3cff"), hot = KMath.Hex("#f0c8ff");
            for (int i = 0; i < 8; i++)
            {
                Vector2 off = Random.insideUnitCircle.normalized * Random.Range(0.4f, 0.8f);
                Emit(_motes, p + off, -off / 0.22f, Random.Range(0.08f, 0.14f), 0.22f, InkViolet.WithA(0.85f));
            }
            Star(p, 0.4f, hot, col, 0.1f, 6, true, Order + 60);
            Ring(p, 0.05f, 0.7f, 0.07f, col, 0.3f, true, 1f, 2f);
            ScytheCrescent(p, Random.Range(-30f, 30f), 0.42f, dir.x >= 0f ? 1f : -1f, col, hot, InkViolet);
        }

        /// <summary>The hook mark taking hold: a small violet ring closing on the foe and a glint.</summary>
        public void HookMark(Vector2 p)
        {
            Color col = KMath.Hex("#9a3cff");
            Ring(p, 0.55f, 0.12f, 0.035f, col, 0.3f, true, 1f, 1.8f);
            Glint(p, col);
        }

        /// <summary>The cleaver crushing through a guard: hot orange sparks back off the guard and a broken ring.</summary>
        public void GuardCrush(Vector2 p, Vector2 dir)
        {
            Color col = KMath.Hex("#ff3a1c"), hot = KMath.Hex("#ffd2a0");
            Star(p, 0.42f, hot, col, 0.09f, 5, true, Order + 60, 0.7f);
            Ring(p, 0.08f, 0.55f, 0.06f, col, 0.24f, true, 1f, 2.2f);
            for (int i = 0; i < 12; i++)
                Emit(_sparks, p, KMath.Dir(KMath.Ang(dir) + Random.Range(-70f, 70f)) * Random.Range(3f, 7f), 0.04f, Random.Range(0.25f, 0.5f), i % 3 == 0 ? hot : col);
        }

        // =====================================================================================
        //  FOOTWORK (the JS WeaponFootwork.dash)
        // =====================================================================================
        /// <summary>One frame of a dash's trail in the weapon's element, behind a fighter at <paramref name="pos"/> dashing along <paramref name="dir"/>.</summary>
        public void FootworkTrail(Footwork kind, FighterRig rig, Vector2 pos, float dir, bool grounded)
        {
            Vector2 back = pos + new Vector2(-dir * 0.18f, Random.Range(0.25f, 1.45f));
            switch (kind)
            {
                case Kage.Footwork.Crimson:
                    Emit(_embers, back, new Vector2(-dir * Random.Range(0.5f, 1.5f), Random.Range(-0.2f, 0.4f)), 0.04f, 0.3f, KMath.Hex("#ff2238"));
                    break;
                case Kage.Footwork.Lightning:
                    if (Random.value < 0.5f) Bolt(back, back + new Vector2(-dir * Random.Range(0.35f, 0.8f), Random.Range(-0.25f, 0.25f)), 0.012f, 0.1f, KMath.Hex("#38c8ff"), 6, -1f, 1);
                    if (rig != null) Ghost(rig, KMath.Hex("#38c8ff").WithA(0.32f), 0.2f);
                    break;
                case Kage.Footwork.Violet:
                    if (rig != null) Ghost(rig, KMath.Hex("#a46bff").WithA(0.3f), 0.3f);
                    Emit(_motes, back, new Vector2(-dir * Random.Range(0.2f, 0.7f), Random.Range(-0.25f, 0.1f)), Random.Range(0.04f, 0.07f), Random.Range(0.4f, 0.7f), KMath.Hex("#c9a8ff").WithA(0.8f));
                    break;
                case Kage.Footwork.Flame:
                    Emit(_embers, pos + new Vector2(-dir * 0.15f, Random.Range(0.1f, 1.0f)), new Vector2(-dir * Random.Range(0.4f, 1.2f), Random.Range(1.4f, 2.8f)), Random.Range(0.04f, 0.08f), Random.Range(0.3f, 0.5f), Random.value < 0.5f ? KMath.Hex("#ffb35a") : KMath.Hex("#ff3a1c"));
                    break;
                case Kage.Footwork.Sun:
                    Spark(back, new Vector2(-dir * 3f, 0.35f), WeaponLook.Sun.col, 0.045f, 0.22f);
                    if (grounded) Embers(pos + Vector2.up * 0.06f, new Vector2(-dir, 1.2f), WeaponLook.Sun.hot);
                    break;
                case Kage.Footwork.Water:
                    if (grounded)
                        for (int i = 0; i < 2; i++)
                            Emit(_sparks, pos + new Vector2(-dir * Random.Range(0f, 0.25f), 0.03f), new Vector2(-dir * Random.Range(0.5f, 1.7f), Random.Range(1f, 2.8f)), 0.03f, Random.Range(0.3f, 0.55f), i == 0 ? KMath.Hex("#bfe6ff") : KMath.Hex("#2f9dff"));
                    if (rig != null && Random.value < 0.5f) Ghost(rig, KMath.Hex("#2f9dff").WithA(0.24f), 0.2f);
                    break;
                case Kage.Footwork.Earth:
                    if (grounded)
                    {
                        Dust(pos + new Vector2(-dir * 0.2f, 0f), 0.45f, -dir);
                        Emit(_sparks, pos + new Vector2(-dir * 0.15f, 0.04f), new Vector2(-dir * Random.Range(0.4f, 1.4f), Random.Range(1.5f, 3.5f)), Random.Range(0.04f, 0.07f), Random.Range(0.35f, 0.6f), Random.value < 0.3f ? new Color(1f, 0.71f, 0.12f, 1f) : new Color(0.29f, 0.23f, 0.16f, 1f));
                    }
                    if (rig != null && Random.value < 0.4f) Ghost(rig, new Color(1f, 0.71f, 0.12f, 0.18f), 0.16f);
                    break;
                case Kage.Footwork.Shadow:
                    Emit(_dust, back, new Vector2(-dir * Random.Range(0.3f, 0.8f), Random.Range(-0.3f, 0.05f)), Random.Range(0.15f, 0.26f), Random.Range(0.4f, 0.7f), new Color(0.09f, 0.04f, 0.13f, 0.55f));
                    if (rig != null && Random.value < 0.5f) Ghost(rig, new Color(0.24f, 0.08f, 0.35f, 0.45f), 0.3f);
                    break;
            }
        }
    }
}
