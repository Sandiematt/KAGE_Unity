using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Rain hitting the ground (the Gate Bridge, SAN-148): tiny crowns of spray kicking up where drops land on stone, and rings spreading on the
    /// puddles. Each lives a moment, bigger near the camera (low on the deck) than far back. Cosmetic only: its own clock and a fixed seed, never
    /// the fight's random streams, no colliders. <see cref="Tick"/> advances it (Update calls it; tests and edit-mode renders call it directly);
    /// <see cref="Light"/> lights it with a lightning flash.
    /// </summary>
    public sealed class RainSplashFx : MonoBehaviour
    {
        /// <summary>How long a crown of spray and a ring on a puddle last (seconds).</summary>
        public const float CrownLife = 0.2f, RingLife = 0.55f;

        struct Slot { public Transform t; public MeshRenderer r; public float age, life, size; public bool ring, alive; }

        readonly List<Slot> _slots = new();
        readonly List<(Rect area, float rate, float nearY, float farY)> _areas = new();
        readonly List<(Vector2 c, float rx)> _puddles = new();
        float[] _acc;
        float _ringRate, _ringAcc, _lit;
        uint _seed;
        static MaterialPropertyBlock _mpb;

        /// <summary>How many splashes and rings have started.</summary>
        public int Spawned { get; private set; }

        /// <summary>How many are showing now.</summary>
        public int Alive { get; private set; }

        /// <summary>
        /// Splashes in <paramref name="layer"/> (world-fixed, layer-local metres) at sorting <paramref name="order"/>: <paramref name="crowns"/> and
        /// <paramref name="rings"/> pooled, in <paramref name="c"/>. Add where they land with <see cref="AddArea"/> and <see cref="AddPuddle"/>.
        /// </summary>
        public static RainSplashFx Make(Transform layer, Color c, int crowns, int rings, int order, int seed)
        {
            var go = new GameObject("RainSplashes");
            go.transform.SetParent(layer, false);
            var fx = go.AddComponent<RainSplashFx>();
            fx._seed = (uint)(seed * 2246822519u + 7u);
            var crown = MeshKit.PolyMulti(new List<(Vector2[], Color)>
            {
                (Silhouettes.Ellipse(Vector2.zero, 0.05f, 0.008f, 12), c.WithA(c.a * 0.6f)),
                (Silhouettes.Line(new Vector2(-0.008f, 0f), new Vector2(-0.04f, 0.055f), 0.008f), c),
                (Silhouettes.Line(new Vector2(0f, 0f), new Vector2(0.004f, 0.07f), 0.008f), c),
                (Silhouettes.Line(new Vector2(0.008f, 0f), new Vector2(0.042f, 0.05f), 0.008f), c),
            }, Vector2.zero, "SplashCrown");
            var ring = MeshKit.Ring(Vector2.zero, 1f, 0.82f, c, 28);
            for (int i = 0; i < crowns + rings; i++)
            {
                bool isRing = i >= crowns;
                var r = MeshKit.MakeRenderer(isRing ? "Ring" : "Crown", go.transform, isRing ? ring : crown, MeshKit.Alpha, order + (isRing ? 0 : 1));
                r.enabled = false;
                fx._slots.Add(new Slot { t = r.transform, r = r, ring = isRing });
            }
            return fx;
        }

        /// <summary>
        /// Drops land on <paramref name="area"/> (layer-local) at <paramref name="ratePerMetre"/> splashes a second for each metre of its width; a crown at
        /// its bottom edge (<paramref name="nearScale"/>) is bigger than one at its top (<paramref name="farScale"/>): the deck recedes.
        /// </summary>
        public RainSplashFx AddArea(Rect area, float ratePerMetre, float nearScale = 1f, float farScale = 1f)
        {
            _areas.Add((area, ratePerMetre * area.width, nearScale, farScale));
            _acc = new float[_areas.Count];
            return this;
        }

        /// <summary>A puddle (centre and half-width, layer-local) that rings spread on, at <paramref name="ratePerPuddle"/> rings a second each.</summary>
        public RainSplashFx AddPuddle(Vector2 centre, float halfWidth, float ratePerPuddle)
        {
            _puddles.Add((centre, halfWidth));
            _ringRate = ratePerPuddle;
            return this;
        }

        /// <summary>Lights the splashes with a flash (0..1), as <see cref="WeatherFx.Light"/> lights the rain.</summary>
        public void Light(float level) => _lit = Mathf.Clamp01(level);

        void Update() => Tick(Time.deltaTime);

        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            for (int a = 0; a < _areas.Count; a++)
            {
                var (area, rate, near, far) = _areas[a];
                _acc[a] += rate * dt;
                for (; _acc[a] >= 1f; _acc[a] -= 1f)
                {
                    float y = Mathf.Lerp(area.yMin, area.yMax, Rand());
                    float size = Mathf.Lerp(near, far, Mathf.InverseLerp(area.yMin, area.yMax, y)) * Mathf.Lerp(0.75f, 1.2f, Rand());
                    Spawn(false, new Vector2(Mathf.Lerp(area.xMin, area.xMax, Rand()), y), size, CrownLife * Mathf.Lerp(0.8f, 1.2f, Rand()));
                }
            }
            if (_puddles.Count > 0)
            {
                _ringAcc += _ringRate * _puddles.Count * dt;
                for (; _ringAcc >= 1f; _ringAcc -= 1f)
                {
                    var (c, rx) = _puddles[(int)(Rand() * _puddles.Count) % _puddles.Count];
                    var at = c + new Vector2((Rand() * 2f - 1f) * rx * 0.7f, (Rand() * 2f - 1f) * rx * 0.05f);
                    Spawn(true, at, Mathf.Min(rx * 0.5f, 0.16f) * Mathf.Lerp(0.6f, 1f, Rand()), RingLife * Mathf.Lerp(0.8f, 1.2f, Rand()));
                }
            }

            _mpb ??= new MaterialPropertyBlock();
            int alive = 0;
            for (int i = 0; i < _slots.Count; i++)
            {
                var s = _slots[i];
                if (!s.alive) continue;
                s.age += dt;
                if (s.age >= s.life) { s.alive = false; s.r.enabled = false; _slots[i] = s; continue; }
                float u = s.age / s.life;
                float alpha;
                if (s.ring)
                {
                    float grow = 0.25f + 0.75f * Mathf.Sqrt(u);
                    s.t.localScale = new Vector3(s.size * grow, s.size * grow * 0.2f, 1f);
                    alpha = 0.75f * (1f - u);
                }
                else
                {
                    s.t.localScale = new Vector3(s.size * (0.8f + 0.5f * u), s.size * (0.45f + 0.75f * Mathf.Sin(u * Mathf.PI * 0.6f)), 1f);
                    alpha = Mathf.Pow(1f - u, 1.5f);
                }
                s.r.GetPropertyBlock(_mpb);
                _mpb.SetColor("_Color", new Color(1f + 2f * _lit, 1f + 1.6f * _lit, 1f + 1.7f * _lit, alpha));
                s.r.SetPropertyBlock(_mpb);
                _slots[i] = s;
                alive++;
            }
            Alive = alive;
        }

        void Spawn(bool ring, Vector2 at, float size, float life)
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                var s = _slots[i];
                if (s.alive || s.ring != ring) continue;
                s.alive = true;
                s.age = 0f;
                s.life = life;
                s.size = size;
                s.t.localPosition = new Vector3(at.x, at.y, 0f);
                s.t.localScale = Vector3.zero;
                s.r.enabled = true;
                _slots[i] = s;
                Spawned++;
                return;
            }
        }

        float Rand()
        {
            _seed ^= _seed << 13; _seed ^= _seed >> 17; _seed ^= _seed << 5;
            return (_seed & 0xFFFFFF) / (float)0x1000000;
        }
    }
}
