using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Earth and legendary effects (docs/weapon-styles.md): Iwakudaki's ground (stomps, quake waves racing along the floor, golden runes,
    /// rocks that float up and are flung away, light rising off the ground) and the legendary tier's prism (sparks and rings whose hue runs
    /// round the colour wheel). On the effekseer-vfx craft rules as the rest of <see cref="Vfx"/>: the earth element is heavy and ground-up
    /// (matter first: dust, rock, cracks; the gold is the light in the cracks and the runes), the prism is only ever an accent over an
    /// element's own body, never the body itself.
    /// </summary>
    public partial class Vfx
    {
        static readonly Color Gold = new(1f, 0.71f, 0.12f, 1f), GoldHot = new(1f, 0.945f, 0.75f, 1f), Rock = new(0.24f, 0.2f, 0.15f, 1f), RockLit = new(0.42f, 0.34f, 0.24f, 1f);

        /// <summary>A hammer meeting the floor: a gold contact star at the head, a flattened shock ring as wide as the tremor, cracks, dust and thrown rock.</summary>
        public void QuakeStomp(Vector2 at, float radius)
        {
            Star(at + Vector2.up * 0.15f, 0.7f, GoldHot, Gold, 0.1f, 6, true, Order + 60);
            Ring(new Vector2(at.x, 0.03f), 0.1f, radius, 0.09f, Gold, 0.4f, true, 0.16f, 2f);
            Ring(new Vector2(at.x, 0.03f), 0.05f, radius * 0.55f, 0.05f, GoldHot, 0.28f, true, 0.16f, 1.6f);
            GroundCracks(at.x, 6, 0.4f, radius * 0.6f, Gold, GoldHot, 0.9f);
            for (int i = 0; i < 10; i++)
                Emit(_sparks, at + new Vector2(Random.Range(-0.3f, 0.3f), 0.04f), new Vector2(Random.Range(-3f, 3f), Random.Range(2f, 6f)), Random.Range(0.04f, 0.07f), Random.Range(0.4f, 0.8f), i % 3 == 0 ? GoldHot : RockLit);
            Dust(at, 1.4f, 0f);
        }

        /// <summary>A golden quake wave racing out from x along the floor both ways: a flattened ring, a band of light, thrown rock and dust.</summary>
        public void QuakeWave(Vector2 at, float radius, float life = 0.6f)
        {
            Ring(new Vector2(at.x, 0.03f), 0.2f, radius, 0.16f, Gold, life, false, 0.13f, 2.4f);
            Ring(new Vector2(at.x, 0.03f), 0.1f, radius * 0.72f, 0.07f, GoldHot, life * 0.7f, false, 0.13f, 2f);
            Dyn("QuakeBand", AddHDR(1.8f), Order + 6, life, false, (rib, u) =>
            {
                float r = radius * KMath.Apply(Ease.OutCubic, u), a = 1f - u;
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = at.x + side * r;
                    Strip(rib, new Vector2(x, 0f), new Vector2(x, 0.55f + 0.6f * a), 0f, 1f, 0.12f * a, Gold.WithA(0f), Gold.WithA(0.7f * a), 6);
                }
            });
            for (int i = 0; i < 16; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                Emit(_sparks, new Vector2(at.x + side * Random.Range(0.3f, radius * 0.6f), 0.04f), new Vector2(side * Random.Range(1f, 3f), Random.Range(2.5f, 6.5f)), Random.Range(0.05f, 0.09f), Random.Range(0.5f, 0.9f), i % 4 == 0 ? Gold : Rock);
            }
            for (int i = 0; i < 8; i++)
                Emit(_dust, new Vector2(at.x + Random.Range(-radius * 0.7f, radius * 0.7f), 0.08f), new Vector2(Random.Range(-1f, 1f), Random.Range(0.3f, 1.1f)), Random.Range(0.35f, 0.6f), Random.Range(0.7f, 1.1f), new Color(0.36f, 0.3f, 0.24f, 0.55f));
        }

        /// <summary>
        /// A rune circle on the floor (flattened), two gold rings and a ring of glyph ticks that turn slowly; it lights over the first fifth of its
        /// life, pulses, and fades at the end. <paramref name="col"/> and <paramref name="hot"/> colour it (gold for Iwakudaki, red for Onikiri).
        /// </summary>
        public void RuneCircle(Vector2 at, float radius, Color col, Color hot, float life)
        {
            Dyn("RuneCircle", AddHDR(2f), Order - 6, life, false, (rib, u) =>
            {
                float k = Mathf.Clamp01(u / 0.2f) * (u > 0.85f ? 1f - (u - 0.85f) / 0.15f : 1f);
                float pulse = 0.75f + 0.25f * Mathf.Sin(u * 40f);
                const float sy = 0.24f;
                for (int ring = 0; ring < 2; ring++)
                {
                    float r = radius * (ring == 0 ? 1f : 0.78f), w = ring == 0 ? 0.035f : 0.02f;
                    Color c = (ring == 0 ? col : hot).WithA(0.85f * k * pulse);
                    rib.Break();
                    for (int i = 0; i <= 48; i++)
                    {
                        float a = i / 48f * Mathf.PI * 2f;
                        Vector2 d = new(Mathf.Cos(a), Mathf.Sin(a) * sy);
                        rib.Add(at + d * (r + w), at + d * (r - w), c.WithA(0f), c);
                    }
                }
                float spin = u * 1.6f;
                for (int i = 0; i < 16; i++)
                {
                    float a = i / 16f * Mathf.PI * 2f + spin;
                    Vector2 d = new(Mathf.Cos(a), Mathf.Sin(a) * sy);
                    Vector2 p0 = at + d * (radius * 0.82f), p1 = at + d * (radius * 0.96f);
                    Color c = (i % 2 == 0 ? hot : col).WithA(0.9f * k);
                    Strip(rib, p0, p1, 0f, 1f, 0.025f, c.WithA(0f), c, 3);
                }
            });
        }

        /// <summary>Long shafts of light rising off the ground round x (the JS goldenQuake sky), flickering, through <paramref name="life"/>.</summary>
        public void GroundRays(Vector2 at, float halfWidth, Color col, float life, int n = 7)
        {
            var xs = new float[n]; var ws = new float[n]; var ph = new float[n];
            for (int i = 0; i < n; i++) { xs[i] = at.x + Random.Range(-halfWidth, halfWidth); ws[i] = Random.Range(0.1f, 0.3f); ph[i] = Random.Range(0f, 6f); }
            Dyn("GroundRays", AddHDR(1.4f), Order - 30, life, false, (rib, u) =>
            {
                float k = Mathf.Clamp01(u / 0.15f) * (u > 0.8f ? 1f - (u - 0.8f) / 0.2f : 1f);
                for (int i = 0; i < n; i++)
                {
                    float fl = 0.6f + 0.4f * Mathf.Sin(u * 30f + ph[i]);
                    Vector2 b = new(xs[i], 0f), t = new(xs[i] + 0.4f, 4.5f);
                    Strip(rib, b, t, 0f, 1f, ws[i], col.WithA(0f), col.WithA(0.26f * k * fl), 6);
                }
            });
        }

        /// <summary>Rocks that float up off the floor and hang (Earthsplitter's anticipation); <see cref="Rocks.Fling"/> throws them away from a point.</summary>
        public sealed class Rocks
        {
            internal System.Action<Vector2> fling;
            /// <summary>Every rock is thrown away from <paramref name="from"/> and falls (the slam).</summary>
            public void Fling(Vector2 from) => fling?.Invoke(from);
        }

        // Each group owns its transforms. The Tripo mesh and the material are
        // shared across the levitating stones, fracture spray and final pillars.
        sealed class BasaltFx : Fx
        {
            static readonly int Fault = Shader.PropertyToID("_Fault");
            readonly MaterialPropertyBlock paint = new();
            readonly MeshRenderer[] rocks;
            public System.Action<BasaltFx, float> draw;

            public BasaltFx(Transform parent, string name, int count, int order)
            {
                go = new GameObject(name);
                go.transform.SetParent(parent, false);
                var mesh = Resources.Load<Mesh>("Kage/IwakudakiBasalt");
                var mat = Resources.Load<Material>("Kage/IwakudakiGold");
                rocks = new MeshRenderer[count];
                for (int i = 0; i < count; i++)
                {
                    rocks[i] = MeshKit.MakeRenderer("Basalt", go.transform, mesh, mat, order);
                    rocks[i].enabled = false;
                }
            }

            public override void Tick(float u) => draw(this, u);

            public void Place(int i, Vector2 centre, Vector3 scale, Quaternion rotation, float heat)
            {
                var rock = rocks[i];
                rock.enabled = scale.y > .005f;
                if (!rock.enabled) return;
                // Self-occlusion lives behind the z=0 ink plane. Keep the rear rank
                // farther away so foreground fragments can pass in front of it.
                float depth = rock.sortingOrder < FightBuilder.FoeSortOrder ? 5 : 2;
                rock.transform.SetPositionAndRotation(new Vector3(centre.x, centre.y, depth), rotation);
                rock.transform.localScale = scale;
                paint.SetVector(Fault, new Vector4(heat, Mathf.Repeat(i * .618f, 1), 0, 0));
                rock.SetPropertyBlock(paint);
            }
        }

        struct FloatingStone
        {
            public Vector2 pos, velocity;
            public float angle, spin, radius, rise;
        }

        public Rocks FloatingRocks(Vector2 at, float halfWidth, int n, float life)
        {
            var stones = new FloatingStone[n];
            var group = new BasaltFx(transform, "FloatingRocks", n, FightBuilder.FoeSortOrder - 50) { life = life };
            float flungAt = -1;
            for (int i = 0; i < n; i++)
            {
                ref var stone = ref stones[i];
                stone.pos = new Vector2(at.x + Mathf.Lerp(-halfWidth, halfWidth, (i + Random.Range(.1f, .9f)) / n), .05f);
                stone.radius = Random.Range(.085f, .218f);
                stone.rise = Random.Range(.6f, 2.2f);
                stone.angle = Random.Range(0f, 360f);
                stone.spin = Random.Range(-70f, 70f);
            }
            group.draw = (fx, _) =>
            {
                float dt = Time.deltaTime;
                bool flung = flungAt >= 0;
                float heat = flung ? Mathf.Lerp(.24f, 1.3f, Mathf.Exp(-3 * (fx.t - flungAt))) : .5f + .4f * fx.t;
                float fade = flung ? Mathf.InverseLerp(1.4f, .9f, fx.t - flungAt) : Mathf.Clamp01(fx.t / .28f);
                for (int i = 0; i < n; i++)
                {
                    ref var s = ref stones[i];
                    if (!flung)
                    {
                        float target = s.rise + Mathf.Sin(fx.t * 2 + i) * .04f;
                        s.pos.y = Mathf.Lerp(s.pos.y, target, 1 - Mathf.Exp(-2.2f * dt));
                    }
                    else
                    {
                        s.velocity.y -= 14f * dt;
                        s.pos += s.velocity * dt;
                        float floor = s.radius * .8f * fade;
                        if (s.pos.y < floor && s.velocity.y < 0)
                        {
                            s.pos.y = floor;
                            s.velocity = new Vector2(s.velocity.x * .5f, -s.velocity.y * .3f);
                            s.spin *= .68f;
                        }
                    }
                    s.angle += s.spin * dt * (flung ? 4 : 1);
                    Vector3 scale = new Vector3(2f, 1.32f + .37f * (i % 4), 1.7f) * (s.radius * fade);
                    fx.Place(i, s.pos, scale, Quaternion.Euler(37*i, .76f*s.angle, s.angle), heat);
                }
            };
            _live.Add(group);
            return new Rocks
            {
                fling = from =>
                {
                    if (flungAt >= 0) return;
                    flungAt = group.t;
                    group.life = group.t + 1.5f;
                    for (int i = 0; i < n; i++)
                    {
                        float side = stones[i].pos.x >= from.x ? 1 : -1;
                        stones[i].velocity = new Vector2(side * Random.Range(2f, 6f), Random.Range(2f, 7f));
                    }
                },
            };
        }

        // =====================================================================================
        //  THE PRISM (the legendary tier)
        // =====================================================================================
        /// <summary>Sparks whose hues run round the wheel (the legendary accent), bursting from p and hanging.</summary>
        public void PrismSparks(Vector2 p, int n, float speed = 1f)
        {
            float h0 = Random.value;
            for (int i = 0; i < n; i++)
            {
                Color c = Color.HSVToRGB(Mathf.Repeat(h0 + i / (float)Mathf.Max(1, n), 1f), 0.55f, 1f);
                Emit(_sparks, p, KMath.Dir(Random.Range(0f, 360f)) * Random.Range(1.5f, 5f) * speed, Random.Range(0.025f, 0.045f), Random.Range(0.3f, 0.6f), c);
            }
        }

        /// <summary>A ring whose hue runs round the wheel and drifts as it opens (the legendary finisher's accent), over the art's own rings.</summary>
        public void PrismRing(Vector2 c, float r0, float r1, float width, float life, float sy = 1f)
        {
            float h0 = Random.value;
            Dyn("PrismRing", AddHDR(2f), Order + 22, life, true, (rib, u) =>
            {
                float r = Mathf.Lerp(r0, r1, KMath.Apply(Ease.OutExpo, u)), w = Mathf.Lerp(width, 0f, KMath.Apply(Ease.InQuad, u));
                const int seg = 48;
                for (int i = 0; i <= seg; i++)
                {
                    float a = i / (float)seg * Mathf.PI * 2f;
                    Color cc = Color.HSVToRGB(Mathf.Repeat(h0 + i / (float)seg + u * 0.6f, 1f), 0.55f, 1f).WithA(0.85f * (1f - u));
                    Vector2 d = new(Mathf.Cos(a), Mathf.Sin(a) * sy);
                    rib.Add(c + d * (r + w * 0.5f), c + d * Mathf.Max(0f, r - w * 0.5f), cc.WithA(0f), cc);
                }
            });
        }
    }
}
