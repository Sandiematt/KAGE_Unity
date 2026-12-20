using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Akari's hanafubuki (花吹雪, "blossom blizzard") pass (docs/akari-fans-combat.md, "Hanafubuki pass"): the owner asked for her attacks to be
    /// far louder than the compact concept pass, flashy across the whole screen, and cherry blossom rather than Raikon's thunder. Every family
    /// keeps the effekseer-vfx craft rules (a contact flash, a body that changes shape, a secondary that eases out, a dissipation that keeps moving;
    /// a dark wine backing, the phase's petal body, a mid-value glow edge) and grows with the phase:
    /// <list type="bullet">
    /// <item><b>Petal edge</b> (each fan, each window): a wide crescent built of petals that follows the fan's real sweep, then peels apart into a
    /// tumbling petal spray (<see cref="AkariHanaEdge"/>).</item>
    /// <item><b>Bloom pop</b> (each fan, each window): a sakura opens at the fan's edge and its five petals fly off (<see cref="AkariHanaPop"/>).</item>
    /// <item><b>Gather</b> (each wind-up): petals spiral into the fan's pivot round a glowing bud (<see cref="AkariHanaGather"/>).</item>
    /// <item><b>Blossom storm</b> (each window, once): a stream of petals thrown at him, a shake; heavy blows add a screen-wide gust of wind lines
    /// and petals, a cherry branch cracking across the air behind the fighters, and from the Demon of Petals a giant blossom behind her
    /// (<see cref="AkariHanafubuki"/>).</item>
    /// <item><b>Blossom burst</b> (each contact): a flash, a five-lobed shock ring, a bloom that shatters along the blow and small blossoms thrown
    /// out on curves (<see cref="AkariHanaBurst"/>).</item>
    /// <item><b>Blizzard</b> (always, from her aura): petals blowing across the screen, denser each phase and while she attacks
    /// (<see cref="HanaDrift"/>).</item>
    /// </list>
    /// Phase I is soft sakura pink, II crimson, III crimson with ink-black petals and bark, the Requiem crimson with gold.
    /// </summary>
    public partial class Vfx
    {
        // =========================================================================================
        //  palette
        // =========================================================================================
        /// <summary>A petal's light tone per phase.</summary>
        static readonly Color[] HanaLight = { KMath.Hex("#FFC3DC"), KMath.Hex("#FF86BC"), KMath.Hex("#FF4A8C"), KMath.Hex("#FF4A7E") };
        /// <summary>A petal's deep tone per phase.</summary>
        static readonly Color[] HanaDeep = { KMath.Hex("#EE6FA6"), KMath.Hex("#D82A78"), KMath.Hex("#A60F48"), KMath.Hex("#9E0C38") };
        /// <summary>
        /// The phase's accent petal: pale in I and II, ink-black in III, a pale warm ivory in the Requiem (a saturated gold petal reads as an
        /// autumn leaf; the Requiem's gold lives in its stamens, rims and wind instead).
        /// </summary>
        static readonly Color[] HanaAccent = { KMath.Hex("#FFF1F7"), KMath.Hex("#FFD9EA"), KMath.Hex("#2B0A16"), KMath.Hex("#FFE9CF") };
        /// <summary>The additive edge per phase: a mid-value saturated pink (a pale one burns to flat white under AddHDR).</summary>
        static readonly Color[] HanaGlow = { KMath.Hex("#E8508F"), KMath.Hex("#E42A7C"), KMath.Hex("#D3105E"), KMath.Hex("#D3104A") };
        static readonly Color HanaGold = KMath.Hex("#E8A22E");
        /// <summary>Cherry bark per phase: plum, wine, then ink.</summary>
        static readonly Color[] HanaBark = { KMath.Hex("#4E1532"), KMath.Hex("#360A20"), KMath.Hex("#14040C"), KMath.Hex("#14040C") };

        /// <summary>Under both fighters (their rigs sort from 1000) and the tornado's far half (944), over the street, its props and every floor warning.</summary>
        public const int HanaBehind = 930;

        static Color HanaPetalColor(int ph)
        {
            float accent = ph >= 2 ? 0.2f : 0.14f;
            if (Random.value < accent) return HanaAccent[ph].WithA(Random.Range(0.82f, 0.95f));
            return Color.Lerp(HanaLight[ph], HanaDeep[ph], Random.value).WithA(Random.Range(0.82f, 0.97f));
        }

        static Color HanaEdgeGlow(int ph) => ph == 3 ? Color.Lerp(HanaGlow[3], HanaGold, 0.45f) : HanaGlow[ph];

        // =========================================================================================
        //  the petals' particles: a notched petal texture that tumbles (3D rotation on a billboard), drifts on noise and is slowed by the air
        // =========================================================================================
        static Texture2D _hanaPetalTex;
        Material _hanaMat;
        ParticleSystem _hanaFront, _hanaBack, _hanaGlint;

        /// <summary>The petal's half-width (0..1) at <paramref name="v"/> from its claw (0) to its tip (1): narrow claw, widest past the middle.</summary>
        static float HanaHalfWidth(float v)
        {
            if (v <= 0f || v >= 1f) return 0f;
            float x = v < 0.6f ? (v - 0.6f) / 0.6f : (v - 0.6f) / 0.4f;
            float claw = 0.35f + 0.65f * KMath.Smooth01(v / 0.5f);
            return Mathf.Sqrt(Mathf.Max(0f, 1f - x * x)) * claw;
        }

        static Texture2D HanaPetalTexture
        {
            get
            {
                if (_hanaPetalTex != null) return _hanaPetalTex;
                const int n = 64;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "Kage Sakura Petal", wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    // v runs from the claw (0) up to the tip (1), s across (-1..1)
                    float v = (y + 0.5f) / n, s = (x + 0.5f) / n * 2f - 1f;
                    float side = (HanaHalfWidth(v) * 0.94f - Mathf.Abs(s)) * n * 0.5f;
                    float notch = (0.86f + 0.8f * Mathf.Abs(s) - v) * n;
                    float a = Mathf.Clamp01(Mathf.Min(side, notch) / 1.4f + 0.5f);
                    float lum = 0.74f + 0.26f * Mathf.Pow(v, 0.7f) - 0.08f * Mathf.Exp(-s * s / 0.01f) * (1f - v);
                    byte l = (byte)(Mathf.Clamp01(lum) * 255f);
                    px[y * n + x] = new Color32(l, l, l, (byte)(a * 255f));
                }
                tex.SetPixels32(px);
                tex.Apply();
                return _hanaPetalTex = tex;
            }
        }

        Material HanaMat => _hanaMat != null ? _hanaMat
            : (_hanaMat = MeshKit.MakeMat(UnityEngine.Rendering.BlendMode.SrcAlpha, UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha, "Kage Sakura Petal", HanaPetalTexture));

        /// <summary>Petals over the fighters.</summary>
        ParticleSystem HanaFront => _hanaFront != null ? _hanaFront : (_hanaFront = MakeHanaPS("HanaFront", Order + 34));
        /// <summary>Petals behind both fighters.</summary>
        ParticleSystem HanaBack => _hanaBack != null ? _hanaBack : (_hanaBack = MakeHanaPS("HanaBack", HanaBehind + 8));
        /// <summary>Soft glints that twinkle among the petals.</summary>
        ParticleSystem HanaGlintPS => _hanaGlint != null ? _hanaGlint
            : (_hanaGlint = MakePS("HanaGlint", AddHDRSoft(1.7f), Order + 42, false, ParticleSystemRenderMode.Billboard, drag: 2.2f, gravity: -0.02f, sizeEnd: 0.15f));

        internal ParticleSystem MakeHanaPS(string name, int order)
        {
            var kit = AkariAttackEffects.Library;
            bool solid = kit && kit.petalShard && kit.petalInk;
            var ps = MakePS(name, solid ? kit.petalInk : HanaMat, order, false,
                solid ? ParticleSystemRenderMode.Mesh : ParticleSystemRenderMode.Billboard, drag: 1.5f, gravity: 0.1f, sizeEnd: 0.75f);
            if (solid) ps.GetComponent<ParticleSystemRenderer>().mesh = kit.petalShard;
            var main = ps.main;
            main.maxParticles = 4000;
            main.startRotation3D = true;
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.9f;
            noise.frequency = 0.45f;
            noise.scrollSpeed = 0.35f;
            noise.damping = true;
            noise.quality = ParticleSystemNoiseQuality.Medium;
            var col = ps.colorOverLifetime;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.04f), new GradientAlphaKey(0.9f, 0.72f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            return ps;
        }

        /// <summary>One tumbling petal at <paramref name="p"/> flying at <paramref name="v"/> (<paramref name="size"/> is its width in metres).</summary>
        void HanaEmit(bool front, Vector2 p, Vector2 v, float size, float life, Color c)
        {
            var ps = front ? HanaFront : HanaBack;
            float flip = Random.value < 0.5f ? -1f : 1f;
            var ep = new ParticleSystem.EmitParams
            {
                position = new Vector3(p.x, p.y, 0f),
                velocity = new Vector3(v.x, v.y, 0f),
                startSize = size,
                startLifetime = life,
                startColor = c,
                rotation3D = new Vector3(Random.Range(-50f, 50f), Random.Range(-40f, 40f), Random.Range(0f, 360f)),
                angularVelocity3D = new Vector3(flip * Random.Range(160f, 520f), Random.Range(-90f, 90f), Random.Range(-260f, 260f)),
            };
            ps.Emit(ep, 1);
        }

        void HanaGlint(Vector2 p, Vector2 v, Color c, float size, float life) => Emit(HanaGlintPS, p, v, size, life, c);

        /// <summary>A spray of <paramref name="n"/> petals from <paramref name="p"/> along <paramref name="dir"/>, <paramref name="spread"/> degrees either side.</summary>
        void HanaSpray(Vector2 p, Vector2 dir, int n, float speed, float spread, int ph, float jitter = 0.08f, float size = 1f)
        {
            Vector2 d = dir.sqrMagnitude > 1e-8f ? dir.normalized : Vector2.up;
            for (int i = 0; i < n; i++)
            {
                Vector2 v = KMath.Rot(d, Random.Range(-spread, spread)) * (speed * Random.Range(0.35f, 1f)) + Vector2.up * Random.Range(0.1f, 0.9f);
                HanaEmit(Random.value < 0.7f, p + Random.insideUnitCircle * jitter, v, Random.Range(0.07f, 0.12f) * size, Random.Range(0.9f, 1.7f), HanaPetalColor(ph));
            }
        }

        // =========================================================================================
        //  shapes
        // =========================================================================================
        /// <summary>Outline points a side of a petal: 5 for a small one, 12 for one big enough to show facets.</summary>
        static int HanaSides(float len) => len > 0.45f ? 12 : 5;

        /// <summary>
        /// One sakura petal as a mesh, the same profile as the particle texture (<see cref="HanaHalfWidth"/>): its claw at <paramref name="c"/>,
        /// its notched tip <paramref name="len"/> along <paramref name="dir"/>, <paramref name="wid"/> across at its widest;
        /// <paramref name="baseCol"/> at the claw to <paramref name="tipCol"/> at the tip.
        /// </summary>
        static void HanaPetal(Ribbon rib, Vector2 c, Vector2 dir, float len, float wid, Color baseCol, Color tipCol)
        {
            if (len <= 1e-3f || wid <= 1e-4f || (baseCol.a <= 0.003f && tipCol.a <= 0.003f)) return;
            Vector2 d = dir.sqrMagnitude > 1e-10f ? dir.normalized : Vector2.up;
            Vector2 n = new Vector2(-d.y, d.x) * (wid * 0.5f);
            d *= len;
            Vector2 centre = c + d * 0.5f, prev = c;
            Color mid = Color.Lerp(baseCol, tipCol, 0.5f), prevC = baseCol;
            void To(Vector2 q, Color qc)
            {
                rib.AddTriangle(centre, prev, q, mid, prevC, qc);
                prev = q;
                prevC = qc;
            }
            int k = HanaSides(len);
            for (int i = 1; i <= k; i++)
            {
                float v = i / (float)k * 0.97f;
                To(c + d * v + n * HanaHalfWidth(v), Color.Lerp(baseCol, tipCol, v));
            }
            To(c + d * 0.86f, Color.Lerp(baseCol, tipCol, 0.86f));
            for (int i = k; i >= 1; i--)
            {
                float v = i / (float)k * 0.97f;
                To(c + d * v - n * HanaHalfWidth(v), Color.Lerp(baseCol, tipCol, v));
            }
            To(c, baseCol);
        }

        /// <summary>A petal's outline as a thin closed line (the giant blossom's drawing).</summary>
        static void HanaPetalOutline(Ribbon rib, List<Vector2> tmp, Vector2 c, Vector2 dir, float len, float wid, float lw, Color col)
        {
            if (len <= 1e-3f || col.a <= 0.003f) return;
            Vector2 d = dir.sqrMagnitude > 1e-10f ? dir.normalized : Vector2.up;
            Vector2 n = new Vector2(-d.y, d.x) * (wid * 0.5f);
            d *= len;
            tmp.Clear();
            tmp.Add(c);
            const int k = 16;
            for (int i = 1; i <= k; i++) { float v = i / (float)k * 0.97f; tmp.Add(c + d * v + n * HanaHalfWidth(v)); }
            tmp.Add(c + d * 0.86f);
            for (int i = k; i >= 1; i--) { float v = i / (float)k * 0.97f; tmp.Add(c + d * v - n * HanaHalfWidth(v)); }
            tmp.Add(c);
            AkariInk.Line(rib, tmp, lw, col, col);
        }

        /// <summary>A window that opens within 8 frames of an earlier one of the same move (Thousand Cuts' rapid cuts): its effects are smaller.</summary>
        static bool HanaRapid(Fighter f, HitWindow w)
        {
            if (f == null || w == null || f.move == null) return false;
            foreach (var o in f.move.hits)
                if (o != w && o.from < w.from && w.from - o.from <= 8) return true;
            return false;
        }

        /// <summary>
        /// A five-petal blossom of radius <paramref name="R"/> opened by <paramref name="open"/> (OutBack may carry it past 1), turned by
        /// <paramref name="spinDeg"/>: <paramref name="heart"/> at the claws, <paramref name="rim"/> at the tips, five stamens and a heart disc.
        /// </summary>
        static void HanaBlossom(Ribbon rib, Vector2 c, float R, float spinDeg, float open, Color heart, Color rim, Color stamen)
        {
            if (R <= 1e-3f || open <= 0.01f) return;
            float o = Mathf.Clamp01(open);
            for (int k = 0; k < 5; k++)
            {
                Vector2 dir = KMath.Dir(90f + spinDeg + k * 72f);
                HanaPetal(rib, c + dir * (R * 0.06f), dir, R * open, R * 0.86f * open, heart, rim);
            }
            if (stamen.a > 0.003f)
                for (int k = 0; k < 5; k++)
                {
                    Vector2 dir = KMath.Dir(126f + spinDeg + k * 72f);
                    Vector2 tip = c + dir * (R * 0.34f * o);
                    AkariInk.Segment(rib, c, tip, R * 0.016f, heart, stamen);
                    AkariInk.Disc(rib, tip, R * 0.045f * o, R * 0.045f * o, stamen, stamen, 6);
                }
            AkariInk.Disc(rib, c, R * 0.12f * o, R * 0.12f * o, heart, heart, 10);
        }

        /// <summary>A star of <paramref name="points"/> thin rays of radius <paramref name="R"/> (the contact flash).</summary>
        static void HanaStar(Ribbon rib, Vector2 c, float R, float rotDeg, int points, float aspect, Color core, Color tip)
        {
            if (R <= 1e-3f || core.a <= 0.003f) return;
            for (int i = 0; i < points; i++)
            {
                Vector2 d = KMath.Dir(rotDeg + i * 360f / points);
                float len = R * (i % 2 == 0 ? 1f : 0.55f);
                Vector2 side = new Vector2(-d.y, d.x) * (R * aspect);
                rib.AddTriangle(c + side, c - side, c + d * len, core, core, tip);
            }
        }

        /// <summary>A five-lobed sakura outline (the shock ring of a blossom burst).</summary>
        static void HanaSakuraRing(Ribbon rib, List<Vector2> tmp, Vector2 c, float R, float rotDeg, float w, Color col)
        {
            if (R <= 1e-3f || w <= 1e-4f || col.a <= 0.003f) return;
            tmp.Clear();
            const int seg = 60;
            for (int i = 0; i <= seg; i++)
            {
                float t = i / (float)seg * Mathf.PI * 2f;
                float lobe = Mathf.Pow(Mathf.Abs(Mathf.Cos(2.5f * t)), 0.55f);
                float r = R * (0.74f + 0.26f * lobe);
                tmp.Add(c + KMath.Dir(rotDeg + t * Mathf.Rad2Deg) * r);
            }
            AkariInk.Line(rib, tmp, w, col, col);
        }

        // =========================================================================================
        //  the effect object: up to three ribbons (an alpha body, an additive edge, an additive core) built by one callback
        // =========================================================================================
        sealed class HanaFx : Fx
        {
            public Ribbon ink, lit, hot;
            public System.Action<HanaFx, float> build;
            public override void Tick(float u)
            {
                ink?.Begin(); lit?.Begin(); hot?.Begin();
                build(this, u);
                ink?.End(); lit?.End(); hot?.End();
            }
        }

        const int HanaNone = int.MinValue;

        HanaFx Hana(string name, float life, int inkOrder, int litOrder, float litK, int hotOrder, float hotK, System.Action<HanaFx, float> build,
            bool unscaled = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var owner = go.AddComponent<MeshOwner>();
            var fx = new HanaFx { go = go, life = Mathf.Max(0.05f, life), unscaled = unscaled, build = build };
            if (inkOrder != HanaNone) { fx.ink = new Ribbon(name + "Ink", go.transform, MeshKit.Alpha, inkOrder); owner.meshes.Add(fx.ink.mesh); }
            if (litOrder != HanaNone) { fx.lit = new Ribbon(name + "Lit", go.transform, AddHDR(litK), litOrder); owner.meshes.Add(fx.lit.mesh); }
            if (hotOrder != HanaNone) { fx.hot = new Ribbon(name + "Hot", go.transform, AddHDR(hotK), hotOrder); owner.meshes.Add(fx.hot.mesh); }
            _live.Add(fx);
            fx.Tick(0f);
            return fx;
        }

        // =========================================================================================
        //  the petal edge: a wide crescent of petals along the fan's real sweep, peeling apart into the air
        // =========================================================================================
        struct HanaSeed
        {
            public float s, rf, len, jit, tilt, det, outSpd, fwdSpd, spin, flutter;
            public Color baseCol, tipCol;
        }

        /// <summary>
        /// The petal crescent of one fan's release (docs/akari-fans-combat.md, "Hanafubuki pass"): it turns about her chest and follows the fan's
        /// real sweep for the window's frames (unwrapped, so a fan that snaps 120° in one frame still draws a smooth arc), its head running on past
        /// the fan. Rows of petals pop in as the head passes (thick in the middle, sharp at both ends) over a wine backing with a glowing rim; as
        /// the tail catches up each petal peels off, tumbling outward and forward and falling. Bigger and denser each phase and on heavy blows.
        /// </summary>
        void AkariHanaEdge(Fighter f, bool near, APal pal, bool heavy, HitWindow w)
        {
            if (f == null) return;
            int ph = pal.phase;
            float body = ABody(f);
            Vector2 chest = f.Pos + Vector2.up * (1.3f * body);
            Vector2 rel = FanTipOf(f, near) - chest;
            float rTip = Mathf.Clamp(rel.magnitude, 0.5f * body, 1.25f * body);
            float a0 = KMath.Ang(rel), last = a0, acc = 0f, tPrev = -1f;
            float face = f.facing >= 0f ? 1f : -1f;
            bool rapid = !heavy && HanaRapid(f, w);
            float band = (0.36f + 0.11f * ph) * (heavy ? 1.3f : rapid ? 0.75f : 1f) * body;
            float rIn = rTip * 0.88f;
            float life = (0.6f + 0.06f * ph + (heavy ? 0.14f : 0f)) * (rapid ? 0.8f : 1f);
            float track = (Mathf.Max(1, w != null ? w.to - w.from + 1 : 4) + 2) / 60f;
            float minSweep = (heavy ? 150f : 118f) + 12f * ph;
            var move = f.move;
            int rows = Mathf.Max(2, 3 + (ph >= 2 ? 1 : 0) + (heavy ? 1 : 0) - (rapid ? 1 : 0));
            int perRow = Mathf.RoundToInt((13 + 3 * ph + (heavy ? 4 : 0)) * (rapid ? 0.6f : 1f));
            var seeds = new HanaSeed[rows * perRow];
            Color backing = Color.Lerp(HanaDeep[ph], pal.dark, 0.45f);
            for (int r = 0, i = 0; r < rows; r++)
            for (int k = 0; k < perRow; k++, i++)
            {
                float s = (k + Random.Range(0.1f, 0.9f)) / perRow;
                float rf = (r + Random.Range(0.15f, 0.85f)) / rows;
                bool accent = Random.value < (ph >= 2 ? 0.16f : 0.1f);
                Color tip = accent ? HanaAccent[ph] : Color.Lerp(HanaLight[ph], HanaDeep[ph], (1f - rf) * 0.6f + Random.Range(0f, 0.3f));
                seeds[i] = new HanaSeed
                {
                    s = s, rf = rf,
                    len = (0.14f + 0.03f * ph) * body * Random.Range(0.8f, 1.2f) * (heavy ? 1.15f : 1f),
                    jit = Random.Range(-3f, 3f), tilt = Random.Range(4f, 16f),
                    det = 0.1f + s * life * 0.38f + Random.Range(0f, 0.05f),
                    outSpd = Random.Range(0.5f, 1.6f) * (0.6f + 0.4f * rf) * (heavy ? 1.3f : 1f),
                    fwdSpd = Random.Range(0.4f, 1.3f),
                    spin = Random.Range(-560f, 560f), flutter = Random.Range(6f, 13f),
                    baseCol = (accent ? tip : Color.Lerp(backing, tip, 0.35f)).WithA(0.96f),
                    tipCol = tip.WithA(0.95f),
                };
            }
            Color glow = HanaEdgeGlow(ph), core = Color.Lerp(pal.hi, Color.white, 0.25f);
            Color wine = Color.Lerp(AkariInk.Ink, pal.dark, 0.5f);
            int sprayTotal = Mathf.RoundToInt((12 + 8 * ph) * (heavy ? 1.8f : rapid ? 0.6f : 1f)), sprayed = 0;
            int glints = 3 + ph + (heavy ? 3 : 0), glinted = 0;

            Hana("AkariHanaEdge", life, Order + 17, Order + 23, 1.6f, Order + 25, 2.4f, (fx, u) =>
            {
                float secs = u * life;
                if (secs > tPrev)
                {
                    // the fan's sweep, while the window runs (the same move still playing)
                    if (secs <= track && f != null && f.IsAttacking && f.move == move)
                    {
                        float now = KMath.Ang(FanTipOf(f, near) - chest);
                        acc += Mathf.DeltaAngle(last, now);
                        last = now;
                    }
                    tPrev = secs;
                }
                float dirSign = Mathf.Abs(acc) > 8f ? Mathf.Sign(acc) : -face;      // no turn yet: a downward cut in front of her
                float total = Mathf.Max(minSweep, Mathf.Abs(acc) + 70f);
                float end = a0 + acc + dirSign * 30f, start = end - dirSign * total;
                float head = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(secs / 0.1f));
                float tailS = Mathf.Clamp01((secs - 0.1f) / (life * 0.38f));

                Vector2 At(float s, float rf, out Vector2 radial, out Vector2 tangent)
                {
                    float ang = start + dirSign * total * s;
                    radial = KMath.Dir(ang);
                    tangent = new Vector2(-radial.y, radial.x) * dirSign;
                    float prof = 0.3f + 0.7f * SinPos(Mathf.PI * s);
                    return chest + radial * (rIn + band * prof * rf);
                }

                // the wine backing and the glowing rim, between the tail and the head
                if (head - tailS > 0.004f)
                {
                    const int seg = 30;
                    for (int layer = 0; layer < 3; layer++)
                    {
                        var rib = layer == 0 ? fx.ink : fx.lit;
                        rib.Break();
                        for (int j = 0; j <= seg; j++)
                        {
                            float s = Mathf.Lerp(tailS, head, j / (float)seg);
                            float edge = SinPos(Mathf.PI * (j / (float)seg));
                            float prof = 0.3f + 0.7f * SinPos(Mathf.PI * s);
                            float ang = start + dirSign * total * s;
                            Vector2 d = KMath.Dir(ang);
                            if (layer == 0)
                            {
                                Color c = wine.WithA(0.5f * (1f - u) * edge);
                                rib.Add(chest + d * (rIn + band * prof + 0.05f), chest + d * Mathf.Max(0f, rIn - 0.05f), c.WithA(c.a * 0.4f), c);
                            }
                            else
                            {
                                bool outer = layer == 1;
                                float r = outer ? rIn + band * prof + 0.02f : rIn;
                                float ww = (outer ? 0.035f + 0.01f * ph : 0.016f) * (0.4f + 0.6f * prof) * edge;
                                Color c = glow.WithA((outer ? 0.9f : 0.5f) * Mathf.Sqrt(Mathf.Max(0f, 1f - u)));
                                rib.Add(chest + d * (r + ww), chest + d * Mathf.Max(0f, r - ww), c.WithA(0f), c);
                            }
                        }
                    }
                }

                // the petals: pop in as the head passes, peel off as the tail catches up; thinned over either fighter's face
                Vector2 h0 = AkariHead(f), h1 = AkariHead(f != null ? f.opponent : null);
                for (int i = 0; i < seeds.Length; i++)
                {
                    ref var sd = ref seeds[i];
                    float appear = Mathf.Clamp01((head - sd.s) / 0.08f);
                    if (appear <= 0f) continue;
                    float pop = KMath.Apply(Ease.OutBack, appear);
                    Vector2 p = At(sd.s, sd.rf, out var radial, out var tangent);
                    float prof = 0.3f + 0.7f * SinPos(Mathf.PI * sd.s);
                    Vector2 dir = KMath.Rot(tangent, dirSign * (sd.tilt + sd.jit));
                    float len = sd.len * (0.55f + 0.45f * prof) * pop, wid = len * 0.62f;
                    float alpha = 1f;
                    if (secs > sd.det)
                    {
                        float k = secs - sd.det;
                        float e = 1f - Mathf.Exp(-3.2f * k);
                        p += radial * (sd.outSpd * e) + tangent * (sd.fwdSpd * e) + Vector2.down * (0.55f * k * k);
                        dir = KMath.Rot(dir, sd.spin * k);
                        float fade = Mathf.Clamp01(k / Mathf.Max(0.05f, life - sd.det));
                        alpha = 1f - fade * fade;
                        wid *= 0.2f + 0.8f * Mathf.Abs(Mathf.Cos(sd.flutter * k + i));
                        len *= 1f - 0.25f * fade;
                    }
                    alpha *= AkariFaceGuard(p, h0, h1);
                    HanaPetal(fx.ink, p - dir * (len * 0.5f), dir, len, wid, sd.baseCol.WithA(sd.baseCol.a * alpha), sd.tipCol.WithA(sd.tipCol.a * alpha));
                }

                // the head's flash while it races
                if (secs < 0.14f)
                {
                    float hf = 1f - secs / 0.14f;
                    float s0 = Mathf.Max(0f, head - 0.2f);
                    fx.hot.Break();
                    for (int j = 0; j <= 10; j++)
                    {
                        float s = Mathf.Lerp(s0, head, j / 10f);
                        float prof = 0.3f + 0.7f * SinPos(Mathf.PI * s);
                        Vector2 d = KMath.Dir(start + dirSign * total * s);
                        float r = rIn + band * prof;
                        float ww = 0.05f * (j / 10f) * hf * (heavy ? 1.4f : 1f);
                        Color c = core.WithA(hf * (j / 10f));
                        fx.hot.Add(chest + d * (r + ww), chest + d * Mathf.Max(0f, r - ww * 2f), c.WithA(0f), c);
                    }
                }

                // the spray and the glints ride the head
                int want = Mathf.RoundToInt(sprayTotal * head);
                for (; sprayed < want; sprayed++)
                {
                    float s = Random.Range(Mathf.Max(0f, head - 0.25f), head);
                    Vector2 p = At(s, Random.value, out var radial, out var tangent);
                    Vector2 v = tangent * Random.Range(2.5f, 6f) + radial * Random.Range(0.8f, 2.6f) + Vector2.up * 0.4f;
                    HanaEmit(Random.value < 0.7f, p, v, Random.Range(0.075f, 0.12f) * body, Random.Range(1f, 1.8f), HanaPetalColor(ph));
                }
                int wantG = Mathf.RoundToInt(glints * head);
                for (; glinted < wantG; glinted++)
                {
                    Vector2 p = At(Random.Range(0f, head), 1f, out var radial, out var tangent);
                    HanaGlint(p, tangent * Random.Range(1f, 2.5f) + radial, glow, Random.Range(0.08f, 0.14f), Random.Range(0.3f, 0.6f));
                }
            });
        }

        // =========================================================================================
        //  the bloom pop: a sakura opens at the fan's edge, then its petals fly off
        // =========================================================================================
        void AkariHanaPop(Vector2 at, Vector2 along, APal pal, bool heavy, float body)
        {
            int ph = pal.phase;
            float R = (0.2f + 0.045f * ph) * (heavy ? 1.3f : 1f) * body;
            float life = 0.7f + 0.05f * ph;
            Vector2 d = along.sqrMagnitude > 1e-8f ? along.normalized : Vector2.right;
            float spin0 = Random.Range(0f, 72f), spinDir = Random.value < 0.5f ? -1f : 1f;
            var fly = new Vector2[5];
            var flySpin = new float[5];
            for (int k = 0; k < 5; k++)
            {
                fly[k] = (KMath.Dir(90f + spin0 + k * 72f) * 0.9f + d * 0.8f) * (R * Random.Range(2.2f, 3.6f));
                flySpin[k] = Random.Range(-420f, 420f);
            }
            Color heart = Color.Lerp(HanaDeep[ph], pal.dark, 0.35f), rim = HanaLight[ph], stamen = ph == 3 ? HanaGold : pal.hi;
            Color shadow = Color.Lerp(AkariInk.Ink, pal.dark, 0.5f).WithA(0.6f);
            Color glow = HanaEdgeGlow(ph), core = Color.Lerp(pal.hi, Color.white, 0.4f);
            const float split = 0.15f;
            bool burst = false;
            Hana("AkariHanaPop", life, Order + 26, Order + 27, 1.7f, Order + 64, 2.6f, (fx, u) =>
            {
                float secs = u * life;
                float open = KMath.Apply(Ease.OutBack, Mathf.Clamp01(secs / 0.08f));
                float spin = spin0 + spinDir * (90f * KMath.Apply(Ease.OutCubic, Mathf.Clamp01(secs / 0.3f)) + 40f * secs);
                if (secs < split)
                {
                    HanaBlossom(fx.ink, at, R * 1.16f, spin, open, shadow, shadow, Color.clear);
                    HanaBlossom(fx.ink, at, R, spin, open, heart, rim, stamen);
                }
                else
                {
                    if (!burst)
                    {
                        burst = true;
                        HanaSpray(at, d, 6 + 2 * ph + (heavy ? 4 : 0), 3.2f, 75f, ph, R * 0.5f, body);
                    }
                    float k = secs - split, q = Mathf.Clamp01(k / (life - split));
                    float e = 1f - Mathf.Exp(-4f * k);
                    for (int i = 0; i < 5; i++)
                    {
                        Vector2 dir0 = KMath.Dir(90f + spin + i * 72f);
                        Vector2 p = at + dir0 * (R * 0.06f) + fly[i] * e + Vector2.down * (0.7f * k * k);
                        float flutter = 0.25f + 0.75f * Mathf.Abs(Mathf.Cos(9f * k + i));
                        float a = 1f - q * q;
                        HanaPetal(fx.ink, p, KMath.Rot(dir0, flySpin[i] * k), R * (1f - 0.3f * q), R * 0.86f * (1f - 0.3f * q) * flutter,
                            heart.WithA(a), rim.WithA(a));
                    }
                }
                // a glow ring opens behind the bloom
                float g = 1f - Mathf.Clamp01(secs / 0.3f);
                if (g > 0f)
                {
                    float rr = R * (0.9f + 1.2f * KMath.Apply(Ease.OutCubic, 1f - g));
                    AkariInk.Ring(fx.lit, at, rr, rr, 0.06f * R * (0.5f + g), glow.WithA(0.85f * g), glow.WithA(0f));
                }
                // the snap: a short four-ray flash
                if (secs < 0.07f)
                {
                    float hf = 1f - secs / 0.07f;
                    HanaStar(fx.hot, at, R * (1.6f + 0.6f * (1f - hf)), spin + 45f, 4, 0.07f, core.WithA(hf), glow.WithA(0f));
                }
            });
        }

        // =========================================================================================
        //  the gather: petals spiral into the fan's pivot round a glowing bud
        // =========================================================================================
        void AkariHanaGather(Vector2 pivot, APal pal, float seconds, bool heavy, float body)
        {
            int ph = pal.phase;
            int n = 6 + 3 * ph + (heavy ? 5 : 0);
            float life = Mathf.Clamp(seconds, 0.06f, 0.2f) + 0.04f;
            float spinDir = Random.value < 0.5f ? -1f : 1f;
            var ang0 = new float[n];
            var r0 = new float[n];
            var delay = new float[n];
            var size = new float[n];
            var col = new Color[n];
            for (int i = 0; i < n; i++)
            {
                ang0[i] = Random.Range(0f, 360f);
                r0[i] = Random.Range(0.6f, 1.3f) * body * (heavy ? 1.25f : 1f);
                delay[i] = Random.Range(0f, 0.3f);
                size[i] = Random.Range(0.1f, 0.16f) * body;
                col[i] = HanaPetalColor(ph);
            }
            Color glow = HanaEdgeGlow(ph);
            float budR = (0.09f + 0.02f * ph) * body * (heavy ? 1.3f : 1f);
            Hana("AkariHanaGather", life, Order + 19, Order + 21, 1.7f, HanaNone, 0f, (fx, u) =>
            {
                for (int i = 0; i < n; i++)
                {
                    float q = Mathf.Clamp01((u - delay[i]) / (1f - delay[i]));
                    if (q <= 0f) continue;
                    float e = KMath.Apply(Ease.InQuad, q);
                    float ang = ang0[i] + spinDir * 200f * e;
                    float r = r0[i] * (1f - e);
                    Vector2 p = pivot + KMath.Dir(ang) * r;
                    Vector2 motion = KMath.Dir(ang + spinDir * 90f) * 0.6f - KMath.Dir(ang);
                    float s = size[i] * (0.45f + 0.55f * (1f - e));
                    HanaPetal(fx.ink, p, motion, s, s * 0.62f, col[i].WithA(Mathf.Min(1f, q * 4f) * col[i].a), col[i].WithA(Mathf.Min(1f, q * 4f) * col[i].a));
                }
                // the bud: five closed petals swelling at the pivot, and a ring drawn in
                float b = KMath.Apply(Ease.OutCubic, u);
                for (int k = 0; k < 5; k++)
                {
                    Vector2 d = KMath.Dir(90f + k * 72f + spinDir * 60f * u);
                    AkariInk.Shard(fx.lit, pivot + d * (budR * 0.35f * b), d, budR * (0.6f + 0.6f * b), budR * 0.32f, glow.WithA(0.9f * b), glow.WithA(0.6f * b), glow.WithA(0f));
                }
                float rr = Mathf.Lerp(0.55f * body, 0.06f, KMath.Apply(Ease.InQuad, u));
                AkariInk.Ring(fx.lit, pivot, rr, rr, 0.025f, glow.WithA(0.7f * u), glow.WithA(0f));
            });
        }

        // =========================================================================================
        //  the blossom storm: once per window, everything that belongs to the blow rather than to one fan
        // =========================================================================================
        /// <summary>
        /// The director's per-window cue (<see cref="AkariFight.HanafubukiCue"/>, on each window's first frame): a stream of petals thrown at him
        /// and a shake on every blow; heavy blows add a pink flash and a camera kick, a screen-wide gust, and a cherry branch cracking out across
        /// the air behind the fighters. From the Crimson Petal every blow grows a branch; knockdowns, and from the Demon of Petals every heavy blow,
        /// open a giant blossom behind her; in the Requiem every blow brings a gust. A rapid cut (<see cref="HanaRapid"/>) throws fewer petals and
        /// leaves the gust and the branch to the string's big blows.
        /// </summary>
        public void AkariHanafubuki(Vector2 at, in CueArgs a)
        {
            var f = a.owner;
            var pal = AkariPal(a);
            int ph = pal.phase;
            var w = a.window;
            bool heavy = w != null && (w.heavy || w.knockdown), down = w != null && w.knockdown;
            float face = AFace(a);
            float s = f != null ? ABody(f) : 1f;
            Vector2 me = f != null ? f.Pos : at + Vector2.down * 1.2f;
            Vector2 foe = f != null && f.opponent != null ? f.opponent.Pos : me + Vector2.right * (face * 2.2f);
            var director = f != null ? AkariDirector.Peek(f) : null;
            float ground = director != null ? director.GroundY : me.y;
            Vector2 mid = new((me.x + foe.x) * 0.5f, ground);

            // a rapid cut (Thousand Cuts' later cuts) keeps the stream and the shake; the gust and the branch wait for the string's big blows
            bool rapid = !heavy && HanaRapid(f, w);
            // every blow: a stream of petals thrown at him, and the screen answers
            bool wheel = WheelCombo(f);
            int stream = wheel ? (heavy ? 12 : 5) : Mathf.RoundToInt((14 + 9 * ph) * (heavy ? 2f : rapid ? 0.6f : 1f));
            for (int i = 0; i < stream; i++)
                HanaEmit(Random.value < 0.65f, at + Random.insideUnitCircle * (0.35f * s),
                    new Vector2(face * Random.Range(2.5f, 8f), Random.Range(-1f, 2.4f)), Random.Range(0.075f, 0.13f) * s, Random.Range(1.1f, 2f), HanaPetalColor(ph));
            GameFeel.Shake(heavy ? 0.12f + 0.05f * ph : 0.035f + 0.015f * ph);
            if (heavy)
            {
                GameFeel.Kick(new Vector2(face, 0.15f), 0.04f + 0.015f * ph);
                GameFeel.Flash(Color.Lerp(HanaGlow[ph], Color.white, 0.35f).WithA(0.08f + 0.035f * ph), 0.2f);
            }

            // Keep the recoil and stream, leave the open space between Hellwheel's hooks clear.
            if (wheel) return;
            if (heavy || (ph == 3 && !rapid)) AkariHanaGust(mid, face, pal, heavy ? 1f : 0.5f);
            if (heavy || (ph >= 1 && !rapid))
            {
                float len = (heavy ? 2.6f + 0.5f * ph : 1.6f + 0.3f * ph) * s;
                AkariHanaBranch(at, new Vector2(face, Random.Range(0.15f, 0.55f)), len, pal, heavy ? 2 : 1, ground);
                if (heavy && ph >= 1) AkariHanaBranch(at, new Vector2(face, Random.Range(-0.4f, -0.05f)), len * 0.7f, pal, 1, ground);
            }
            if (down || (heavy && ph >= 2)) AkariHanaMandala(me + Vector2.up * (1.9f * s), pal, (2f + 0.25f * ph) * s);
        }

        // =========================================================================================
        //  the gust: long wind lines sweep the whole screen and carry a blizzard of petals
        // =========================================================================================
        void AkariHanaGust(Vector2 mid, float face, APal pal, float power)
        {
            int ph = pal.phase;
            const float half = 6.5f;
            int lines = Mathf.RoundToInt((6 + 2 * ph) * Mathf.Lerp(0.6f, 1f, power));
            float life = 0.6f + 0.05f * ph;
            var y = new float[lines];
            var amp = new float[lines];
            var freq = new float[lines];
            var phs = new float[lines];
            var wid = new float[lines];
            var delay = new float[lines];
            var lag = new float[lines];
            var front = new bool[lines];
            for (int i = 0; i < lines; i++)
            {
                y[i] = mid.y + Random.Range(0.15f, 3.9f);
                amp[i] = Random.Range(0.08f, 0.4f);
                freq[i] = Random.Range(0.4f, 1.1f);
                phs[i] = Random.Range(0f, Mathf.PI * 2f);
                wid[i] = Random.Range(0.012f, 0.032f) * (0.8f + 0.1f * ph);
                delay[i] = Random.Range(0f, 0.15f);
                lag[i] = Random.Range(0.18f, 0.35f);
                front[i] = i % 3 == 0;
            }
            Color glow = HanaEdgeGlow(ph);
            Color ink = Color.Lerp(AkariInk.Ink, pal.dark, 0.55f);
            for (int layer = 0; layer < 2; layer++)
            {
                bool over = layer == 1;
                var pts = new List<Vector2>(52);
                Hana(over ? "AkariHanaGustFront" : "AkariHanaGustBack", life,
                    over ? Order + 8 : HanaBehind + 2, over ? Order + 9 : HanaBehind + 3, 1.5f, HanaNone, 0f, (fx, u) =>
                {
                    float secs = u * life;
                    for (int i = 0; i < lines; i++)
                    {
                        if (front[i] != over) continue;
                        float q = (secs - delay[i]) / Mathf.Max(0.05f, life - delay[i] - 0.04f);
                        if (q <= 0f) continue;
                        float head = KMath.Apply(Ease.OutQuad, Mathf.Clamp01(q / 0.6f));
                        float tail = KMath.Apply(Ease.InQuad, Mathf.Clamp01((q - lag[i]) / (1f - lag[i])));
                        if (head - tail < 0.003f) continue;
                        pts.Clear();
                        const int seg = 48;
                        for (int j = 0; j <= seg; j++)
                        {
                            float x01 = Mathf.Lerp(tail, head, j / (float)seg);
                            float X = mid.x + face * (-half + 2f * half * x01);
                            float Y = y[i] + amp[i] * Mathf.Sin(freq[i] * X * 1.7f + phs[i] + secs * 5f) + 0.35f * x01 * x01;
                            pts.Add(new Vector2(X, Y));
                        }
                        float fade = 1f - 0.5f * Mathf.Clamp01(q);
                        AkariInk.Strap(fx.ink, pts, wid[i] * 0.6f, wid[i] * 0.6f, 1.8f, ink.WithA(0.24f * fade), ink.WithA(0.24f * fade));
                        AkariInk.Strap(fx.lit, pts, wid[i] * 0.35f, wid[i] * 0.35f, 1.6f, glow.WithA(0f), glow.WithA(0.85f * fade));
                    }
                });
            }
            // the blizzard rides it: some petals fill the screen at once, the rest blow in from upwind
            int petals = Mathf.RoundToInt((70 + 45 * ph) * power);
            for (int i = 0; i < petals; i++)
            {
                bool across = i % 5 < 2;
                float x = across ? mid.x + Random.Range(-half, half) : mid.x - face * Random.Range(half * 0.6f, half * 1.1f);
                Vector2 p = new(x, mid.y + Random.Range(0.1f, 4.2f));
                Vector2 v = new(face * Random.Range(across ? 3f : 7f, across ? 7f : 13f), Random.Range(-0.6f, 1.6f));
                HanaEmit(Random.value < 0.55f, p, v, Random.Range(0.07f, 0.13f), Random.Range(1.3f, 2.3f), HanaPetalColor(ph));
            }
            for (int i = 0; i < 6 + 3 * ph; i++)
                HanaGlint(new Vector2(mid.x + Random.Range(-half, half), mid.y + Random.Range(0.3f, 3.8f)), new Vector2(face * Random.Range(2f, 5f), 0.3f), glow,
                    Random.Range(0.09f, 0.16f), Random.Range(0.4f, 0.8f));
        }

        // =========================================================================================
        //  the branch: a cherry branch cracks out across the air behind the fighters, blossoms pop along it, then it crumbles into petals
        // =========================================================================================
        sealed class HanaLimb
        {
            public readonly List<Vector2> p = new(32);
            public readonly List<float> d = new(32);
            public float w0;
        }

        struct HanaBud
        {
            public Vector2 p;
            public float d, R, spin;
            public Color heart, rim;
            public Vector2 fall;
            public float fallSpin;
        }

        static HanaBud HanaMakeBud(Vector2 p, float d, int ph, bool tip)
        {
            Color rim = Random.value < 0.12f && ph < 2 ? HanaAccent[ph] : HanaLight[ph];
            return new HanaBud
            {
                p = p, d = d,
                R = (tip ? Random.Range(0.09f, 0.15f) : Random.Range(0.055f, 0.095f)) * (1f + 0.1f * ph),
                spin = Random.Range(0f, 72f),
                heart = HanaDeep[ph], rim = rim,
                fall = new Vector2(Random.Range(-0.6f, 0.6f), Random.Range(0.1f, 0.6f)),
                fallSpin = Random.Range(-300f, 300f),
            };
        }

        static void HanaGrow(List<HanaLimb> limbs, List<HanaBud> buds, Vector2 at, float ang, float len, float w0, float d0, int depth, int ph, float floor)
        {
            var limb = new HanaLimb { w0 = w0 };
            limbs.Add(limb);
            const float step = 0.12f;
            int steps = Mathf.Max(3, Mathf.CeilToInt(len / step));
            float curl = Random.Range(-1f, 1f) * 6f;
            Vector2 p = at;
            float d = d0;
            limb.p.Add(p);
            limb.d.Add(d);
            int fork = Random.Range(3, 5);
            for (int i = 1; i <= steps; i++)
            {
                ang += curl + Random.Range(-13f, 13f);
                p += KMath.Dir(ang) * step;
                if (p.y < floor + 0.08f)
                {
                    // a branch never digs into the street: it turns along it and up
                    p.y = floor + 0.08f;
                    ang = Mathf.Cos(ang * Mathf.Deg2Rad) >= 0f ? 18f : 162f;
                }
                d += step;
                limb.p.Add(p);
                limb.d.Add(d);
                float along = i / (float)steps;
                if (depth > 0 && i == fork && i < steps - 1)
                {
                    float side = Random.value < 0.5f ? -1f : 1f;
                    HanaGrow(limbs, buds, p, ang + side * Random.Range(26f, 58f), len * Random.Range(0.38f, 0.58f) * (1f - 0.4f * along),
                        w0 * Mathf.Lerp(1f, 0.3f, along) * 0.7f, d, depth - 1, ph, floor);
                    fork = i + Random.Range(4, 7);
                }
                if (depth <= 1 && i > 1 && Random.value < 0.3f) buds.Add(HanaMakeBud(p, d, ph, false));
            }
            buds.Add(HanaMakeBud(p, d, ph, true));
        }

        void AkariHanaBranch(Vector2 origin, Vector2 dir, float length, APal pal, int depth, float floor)
        {
            int ph = pal.phase;
            var limbs = new List<HanaLimb>();
            var buds = new List<HanaBud>();
            float w0 = (0.04f + 0.008f * ph) * Mathf.Clamp(length / 3f, 0.6f, 1.3f);
            HanaGrow(limbs, buds, origin, KMath.Ang(dir), length, w0, 0f, depth, ph, floor);
            float speed = length / 0.15f;
            float total = 0f;
            foreach (var l in limbs) total = Mathf.Max(total, l.d[l.d.Count - 1]);
            float growT = total / speed;
            float life = growT + 0.8f + 0.08f * ph;
            float erodeAt = growT + 0.3f;
            Color bark = HanaBark[ph].WithA(0.92f);
            Color rimC = HanaEdgeGlow(ph);
            Color stamen = ph == 3 ? HanaGold : pal.hi;
            Color spark = Color.Lerp(pal.hi, Color.white, 0.4f);
            var tmp = new List<Vector2>(48);
            var rim = new List<Vector2>(48);
            int fell = 0;
            Hana("AkariHanaBranch", life, HanaBehind + 4, HanaBehind + 5, 1.6f, HanaBehind + 6, 2.4f, (fx, u) =>
            {
                float secs = u * life;
                float grown = secs * speed;
                float eroded = secs > erodeAt ? (secs - erodeAt) * speed * 1.1f : -1f;
                float fresh = 1f - Mathf.Clamp01((secs - growT) / 0.55f);
                foreach (var l in limbs)
                {
                    float lEnd = l.d[l.d.Count - 1], lStart = l.d[0];
                    if (grown <= lStart || eroded >= lEnd) continue;
                    tmp.Clear();
                    rim.Clear();
                    float from = Mathf.Max(lStart, eroded), to = Mathf.Min(lEnd, grown);
                    for (int i = 0; i < l.p.Count; i++)
                    {
                        float di = l.d[i];
                        if (di < from || di > to) continue;
                        if (tmp.Count == 0 && i > 0 && di > from) tmp.Add(Vector2.Lerp(l.p[i - 1], l.p[i], Mathf.InverseLerp(l.d[i - 1], di, from)));
                        tmp.Add(l.p[i]);
                    }
                    int last = l.p.Count - 1;
                    for (int i = 1; i <= last; i++)
                        if (l.d[i] > to && l.d[i - 1] < to) { tmp.Add(Vector2.Lerp(l.p[i - 1], l.p[i], Mathf.InverseLerp(l.d[i - 1], l.d[i], to))); break; }
                    if (tmp.Count < 2) continue;
                    float span = Mathf.Max(1e-3f, lEnd - lStart);
                    float wa = l.w0 * Mathf.Lerp(1f, 0.25f, (from - lStart) / span), wb = l.w0 * Mathf.Lerp(1f, 0.25f, (to - lStart) / span);
                    AkariInk.Strap(fx.ink, tmp, wa, wb, 0f, bark, bark);
                    // the rim light on the branch's upper side, cooling after it has grown
                    if (fresh > 0.01f)
                    {
                        for (int i = 0; i < tmp.Count; i++)
                        {
                            Vector2 t = tmp[Mathf.Min(i + 1, tmp.Count - 1)] - tmp[Mathf.Max(i - 1, 0)];
                            Vector2 n = t.sqrMagnitude > 1e-10f ? new Vector2(-t.y, t.x).normalized : Vector2.up;
                            if (n.y < 0f) n = -n;
                            float q = i / (tmp.Count - 1f);
                            rim.Add(tmp[i] + n * Mathf.Lerp(wa, wb, q) * 0.7f);
                        }
                        AkariInk.Strap(fx.lit, rim, wa * 0.3f, wb * 0.3f, 0f, rimC.WithA(0.9f * fresh), rimC.WithA(0.9f * fresh));
                    }
                    // the growing tip burns
                    if (grown < lEnd)
                    {
                        Vector2 tipP = tmp[tmp.Count - 1], tipD = tipP - tmp[tmp.Count - 2];
                        AkariInk.Shard(fx.hot, tipP, tipD, 0.2f, 0.05f, spark, rimC, rimC.WithA(0f));
                    }
                }
                // the blossoms pop where the growth reaches, and fall when the crumbling does
                for (int i = 0; i < buds.Count; i++)
                {
                    var b = buds[i];
                    if (grown < b.d) continue;
                    float open = KMath.Apply(Ease.OutBack, Mathf.Clamp01((grown - b.d) / speed / 0.07f));
                    if (eroded < b.d)
                    {
                        HanaBlossom(fx.ink, b.p, b.R, b.spin + 25f * secs, open, b.heart, b.rim, stamen);
                        continue;
                    }
                    float k = (eroded - b.d) / (speed * 1.1f);
                    float q = Mathf.Clamp01(k / 0.5f);
                    if (q >= 1f) continue;
                    if (k < 0.02f && fell < 40) { fell++; HanaEmit(false, b.p, b.fall * 2f, Random.Range(0.06f, 0.1f), Random.Range(0.9f, 1.5f), HanaPetalColor(ph)); }
                    for (int j = 0; j < 5; j++)
                    {
                        Vector2 d0 = KMath.Dir(90f + b.spin + j * 72f);
                        Vector2 p = b.p + d0 * (b.R * (0.2f + 1.6f * q)) + b.fall * q + Vector2.down * (0.9f * k * k);
                        float a = 1f - q * q;
                        HanaPetal(fx.ink, p, KMath.Rot(d0, b.fallSpin * k), b.R, b.R * 0.8f * (0.3f + 0.7f * Mathf.Abs(Mathf.Cos(10f * k + j))),
                            b.heart.WithA(a), b.rim.WithA(a));
                    }
                }
            });
        }

        // =========================================================================================
        //  the giant blossom: a sakura many metres wide opens behind her, turns, and drifts apart
        // =========================================================================================
        void AkariHanaMandala(Vector2 c, APal pal, float R)
        {
            int ph = pal.phase;
            float life = 1.0f + 0.1f * ph;
            float spin0 = Random.Range(0f, 72f), spinDir = Random.value < 0.5f ? -1f : 1f;
            var tmp = new List<Vector2>(24);
            Color fill = Color.Lerp(pal.dark, AkariInk.Ink, 0.3f);
            Color line = HanaEdgeGlow(ph);
            Color inner = ph == 3 ? HanaGold : HanaLight[ph];
            bool shed = false;
            Hana("AkariHanaMandala", life, HanaBehind - 6, HanaBehind - 5, 1.45f, HanaBehind - 4, 2f, (fx, u) =>
            {
                float secs = u * life;
                float open = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(secs / 0.2f));
                float scatter = KMath.Apply(Ease.InQuad, Mathf.Clamp01((secs - 0.45f) / (life - 0.45f)));
                float a = 1f - scatter;
                float spin = spin0 + spinDir * (30f * open + 22f * secs);
                for (int k = 0; k < 5; k++)
                {
                    Vector2 d = KMath.Dir(90f + spin + k * 72f);
                    Vector2 root = c + d * (R * (0.05f + 0.55f * scatter));
                    Vector2 aim = KMath.Rot(d, spinDir * scatter * 25f);
                    float len = R * open * (1f + 0.15f * scatter);
                    HanaPetal(fx.ink, root, aim, len, len * 0.84f, fill.WithA(0.42f * a), fill.WithA(0.18f * a));
                    HanaPetalOutline(fx.lit, tmp, root, aim, len, len * 0.84f, 0.008f * R * (0.6f + 0.4f * a), line.WithA(0.6f * a));
                }
                // a smaller blossom turning the other way inside it
                float ri = R * 0.42f * open;
                for (int k = 0; k < 5; k++)
                {
                    Vector2 d = KMath.Dir(126f - spin * 1.6f + k * 72f);
                    HanaPetalOutline(fx.lit, tmp, c + d * (ri * 0.08f + R * 0.3f * scatter), d, ri, ri * 0.84f, 0.006f * R, inner.WithA(0.5f * a));
                }
                // rays of light as it opens
                float rays = 1f - Mathf.Clamp01(secs / 0.3f);
                if (rays > 0f)
                    for (int k = 0; k < 10; k++)
                    {
                        Vector2 d = KMath.Dir(spin + 18f + k * 36f);
                        AkariInk.Segment(fx.hot, c + d * (R * 0.15f), c + d * (R * 1.25f * open), 0.012f * R * rays, line.WithA(0.8f * rays), line.WithA(0f));
                    }
                if (!shed && secs >= 0.45f)
                {
                    shed = true;
                    for (int i = 0; i < 20 + 10 * ph; i++)
                    {
                        Vector2 d = KMath.Dir(Random.Range(0f, 360f));
                        HanaEmit(false, c + d * (R * Random.Range(0.4f, 1f)), d * Random.Range(1f, 3f) + Vector2.up * 0.5f, Random.Range(0.08f, 0.14f),
                            Random.Range(1.2f, 2f), HanaPetalColor(ph));
                    }
                }
            });
        }

        // =========================================================================================
        //  the blossom burst: a contact
        // =========================================================================================
        /// <summary>
        /// A blow of hers lands (<see cref="AkariBloomCut"/>): a short eight-ray flash, a five-lobed sakura shock ring racing out, a bloom that pops
        /// and shatters along the line of the blow, small blossoms thrown out on curving paths, and a petal spray along the blow. A heavy blow adds a
        /// pink flash, from the Crimson Petal a cherry branch from the point of impact, and from the Demon of Petals a dark impact frame.
        /// </summary>
        void AkariHanaBurst(Vector2 p, Vector2 dir, float power, APal pal, bool heavy, Fighter owner)
        {
            int ph = pal.phase;
            Vector2 d = dir.sqrMagnitude > 1e-8f ? dir.normalized : Vector2.right;
            float R = (0.22f + 0.045f * ph) * power * (heavy ? 1.3f : 1f);
            float life = 0.72f + 0.05f * ph;
            int minis = 4 + 2 * ph + (heavy ? 3 : 0);
            var mVel = new Vector2[minis];
            var mCurl = new float[minis];
            var mR = new float[minis];
            var mSpin = new float[minis];
            for (int i = 0; i < minis; i++)
            {
                mVel[i] = KMath.Rot(d, Random.Range(-150f, 150f) * (i % 3 == 0 ? 1f : 0.5f)) * (R * Random.Range(2.5f, 5f));
                mCurl[i] = Random.Range(-160f, 160f);
                mR[i] = R * Random.Range(0.22f, 0.36f);
                mSpin[i] = Random.Range(-360f, 360f);
            }
            var fly = new Vector2[5];
            var flySpin = new float[5];
            float spin0 = Random.Range(0f, 72f);
            for (int k = 0; k < 5; k++)
            {
                fly[k] = (KMath.Dir(90f + spin0 + k * 72f) * 0.7f + d * 1.1f) * (R * Random.Range(2.4f, 4f));
                flySpin[k] = Random.Range(-480f, 480f);
            }
            Color heart = Color.Lerp(HanaDeep[ph], pal.dark, 0.3f), rimC = HanaLight[ph], stamen = ph == 3 ? HanaGold : pal.hi;
            Color shadow = Color.Lerp(AkariInk.Ink, pal.dark, 0.5f).WithA(0.65f);
            Color glow = HanaEdgeGlow(ph), core = Color.Lerp(pal.hi, Color.white, 0.4f);
            var tmp = new List<Vector2>(64);
            const float split = 0.1f;
            Hana("AkariHanaBurst", life, Order + 44, Order + 45, 1.8f, Order + 63, 2.6f, (fx, u) =>
            {
                float secs = u * life;
                if (secs < 0.07f)
                {
                    float hf = 1f - secs / 0.07f;
                    HanaStar(fx.hot, p, R * 2.2f * (0.6f + 0.4f * KMath.Apply(Ease.OutExpo, 1f - hf)), spin0, 8, 0.06f, core.WithA(hf), glow.WithA(0f));
                }
                float ring = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(secs / 0.35f));
                if (secs < 0.35f)
                {
                    HanaSakuraRing(fx.lit, tmp, p, R * (0.4f + 2.6f * ring), spin0, (0.05f * R + 0.02f) * (1f - ring), glow.WithA(1f - ring));
                    HanaSakuraRing(fx.ink, tmp, p, R * (0.36f + 2.4f * ring), spin0, (0.08f * R + 0.025f) * (1f - ring), shadow.WithA(0.5f * (1f - ring)));
                }
                float open = KMath.Apply(Ease.OutBack, Mathf.Clamp01(secs / 0.05f));
                float spin = spin0 + 70f * secs;
                if (secs < split)
                {
                    // see-through, so the struck pose still reads inside the bloom
                    HanaBlossom(fx.ink, p, R * 1.16f, spin, open, shadow.WithA(0.45f), shadow.WithA(0.45f), Color.clear);
                    HanaBlossom(fx.ink, p, R, spin, open, heart.WithA(0.9f), rimC.WithA(0.72f), stamen);
                }
                else
                {
                    float k = secs - split, q = Mathf.Clamp01(k / (life - split));
                    float e = 1f - Mathf.Exp(-4.5f * k);
                    for (int i = 0; i < 5; i++)
                    {
                        Vector2 d0 = KMath.Dir(90f + spin + i * 72f);
                        Vector2 at = p + fly[i] * e + Vector2.down * (0.8f * k * k);
                        float a = 1f - q * q, len = R * 0.75f * (1f - 0.3f * q);
                        HanaPetal(fx.ink, at, KMath.Rot(d0, flySpin[i] * k), len, len * 0.86f * (0.25f + 0.75f * Mathf.Abs(Mathf.Cos(9f * k + i))),
                            heart.WithA(a), rimC.WithA(a));
                    }
                }
                // the small blossoms thrown out on curving paths
                float mq = Mathf.Clamp01(secs / (life * 0.85f));
                if (mq < 1f)
                    for (int i = 0; i < minis; i++)
                    {
                        float e = 1f - Mathf.Exp(-4f * secs);
                        Vector2 v = KMath.Rot(mVel[i], mCurl[i] * e);
                        Vector2 at = p + v * e + Vector2.down * (0.5f * secs * secs);
                        float a = 1f - mq * mq;
                        float o = KMath.Apply(Ease.OutBack, Mathf.Clamp01(secs / 0.08f));
                        HanaBlossom(fx.ink, at, mR[i] * (1f - 0.4f * mq), mSpin[i] * secs, o, heart.WithA(a), rimC.WithA(a), stamen.WithA(a));
                    }
            });
            HanaSpray(p, d, Mathf.RoundToInt((14 + 8 * ph) * (heavy ? 2f : 1f)), 6.5f, 65f, ph, 0.1f);
            for (int i = 0; i < 6 + 2 * ph; i++) HanaGlint(p, KMath.Rot(d, Random.Range(-80f, 80f)) * Random.Range(2f, 6f), glow, Random.Range(0.08f, 0.14f), Random.Range(0.25f, 0.5f));
            if (heavy)
            {
                GameFeel.Flash(Color.Lerp(HanaGlow[ph], Color.white, 0.4f).WithA(0.1f + 0.03f * ph), 0.18f);
                if (ph >= 2) GameFeel.ImpactFrame(new Color(0.2f, 0.01f, 0.07f, 0.78f), 2f / 60f);
                if (ph >= 1)
                {
                    var director = owner != null ? AkariDirector.Peek(owner) : null;
                    float floor = director != null ? director.GroundY : p.y - 1.2f;
                    AkariHanaBranch(p, d + Vector2.up * 0.35f, (2.2f + 0.4f * ph) * power, pal, ph >= 2 ? 2 : 1, floor);
                }
            }
        }

        // =========================================================================================
        //  the blizzard: petals blowing across the screen round the fight, from her aura every frame
        // =========================================================================================
        /// <summary>
        /// One drifting petal of the standing blizzard round the fight: anywhere across ±7 m of <paramref name="mid"/>, up to 4.6 m above the street,
        /// blown by <paramref name="wind"/> (m/s, signed). A third pass over the fighters, the rest behind them.
        /// </summary>
        public void HanaDrift(Vector2 mid, float ground, float wind, int phase)
        {
            int ph = Mathf.Clamp(phase, 0, 3);
            Vector2 p = new(mid.x + Random.Range(-7f, 7f) - wind * 0.6f, ground + Random.Range(0.3f, 4.6f));
            Vector2 v = new(wind * Random.Range(0.6f, 1.4f), Random.Range(-0.35f, 0.25f));
            HanaEmit(Random.value < 0.33f, p, v, Random.Range(0.06f, 0.11f), Random.Range(2.4f, 3.8f), HanaPetalColor(ph));
            if (Random.value < 0.06f + 0.03f * ph)
                HanaGlint(p, v * 0.6f, HanaEdgeGlow(ph), Random.Range(0.06f, 0.11f), Random.Range(0.4f, 0.8f));
        }

        // =========================================================================================
        //  the rest of her kit: landings, the lotus, the burst's return, the shifts
        // =========================================================================================
        /// <summary>The middle of her fight on the street (between her and him, at her ground) and the way the wind blows there (toward him).</summary>
        static Vector2 HanaMid(Fighter f, Vector2 fallback, out float face)
        {
            face = 1f;
            if (f == null) return fallback;
            Vector2 me = f.Pos, foe = f.opponent != null ? f.opponent.Pos : me + Vector2.right * (f.facing * 2.2f);
            face = foe.x >= me.x ? 1f : -1f;
            var director = AkariDirector.Peek(f);
            return new Vector2((me.x + foe.x) * 0.5f, director != null ? director.GroundY : me.y);
        }

        /// <summary>
        /// A set piece's blossom storm (a landing, the lotus collapse, the burst coming home, a phase shift): a burst at <paramref name="c"/>, a
        /// screen-wide gust, and with <paramref name="R"/> &gt; 0 the giant blossom behind it; <paramref name="branches"/> cracks cherry branches out
        /// both ways.
        /// </summary>
        void AkariHanaSetPiece(Fighter f, Vector2 c, APal pal, float power, float R, bool branches)
        {
            Vector2 mid = HanaMid(f, c + Vector2.down * 1.2f, out float face);
            AkariHanaBurst(c, Vector2.up, power, pal, true, f);
            AkariHanaGust(mid, face, pal, 1f);
            if (R > 0f) AkariHanaMandala(c, pal, R);
            if (!branches) return;
            for (int side = -1; side <= 1; side += 2)
            {
                AkariHanaBranch(c, new Vector2(side, Random.Range(0.2f, 0.6f)), 3f + 0.4f * pal.phase, pal, 2, mid.y);
                AkariHanaBranch(c, new Vector2(side, Random.Range(-0.3f, 0f)), 2f + 0.3f * pal.phase, pal, 1, mid.y);
            }
            GameFeel.Shake(0.25f);
        }

        /// <summary>A blow of hers taken on a guard: petals knocked off the guard and a small blossom ring.</summary>
        void AkariHanaGuard(Vector2 p, Vector2 dir, APal pal)
        {
            int ph = pal.phase;
            Vector2 d = dir.sqrMagnitude > 1e-8f ? dir.normalized : Vector2.right;
            HanaSpray(p, -d, 8 + 3 * ph, 3.5f, 70f, ph, 0.08f);
            Color glow = HanaEdgeGlow(ph);
            var tmp = new List<Vector2>(64);
            float spin0 = Random.Range(0f, 72f);
            Hana("AkariHanaGuard", 0.28f, HanaNone, Order + 45, 1.6f, HanaNone, 0f, (fx, u) =>
            {
                float e = KMath.Apply(Ease.OutExpo, u);
                HanaSakuraRing(fx.lit, tmp, p, 0.15f + 0.6f * e, spin0, 0.03f * (1f - u), glow.WithA(1f - u));
            });
        }
    }
}
