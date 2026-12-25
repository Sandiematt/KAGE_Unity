using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The effects of Iwakudaki's three great moves (docs/legendary-arts.md): the furrow and the footfalls of the Tremor Drag, the crater of the Meteor Vault, the
    /// column and the crown of the Piledriver. The moves ask for them by name (<see cref="IwakudakiCues"/>).
    /// </summary>
    public partial class Vfx
    {
        // =========================================================================================== the drag

        /// <summary>The furrow the head ploughs while he drags it, as one shape from where it bit to where it is now.</summary>
        sealed class IwaGroove
        {
            public const int Most = 40;
            public readonly float[] x = new float[Most], born = new float[Most];
            public int n;
            public float clock, fed, hauls, dir, seed;
            public IwaAir air;
        }

        IwaGroove _groove;

        /// <summary>
        /// The head is at <paramref name="at"/> on the deck, dragged along <paramref name="dir"/>: the furrow grows to it. Its lips stand up on both sides, the light in it
        /// is dull after the first haul and white after the third. Call it every few frames; it cools and closes when the calls stop.
        /// </summary>
        internal void IwakudakiFurrow(Vector2 at, float dir, float hauls, IwaAir air)
        {
            var g = _groove;
            if (g == null || g.clock - g.fed > 0.2f || g.dir != dir || g.air != air || g.n == IwaGroove.Most)
            {
                g = _groove = new IwaGroove { dir = dir, seed = Random.value * 50f, air = air };
                DynFx fx = null;
                float last = 0f;
                fx = Dyn("IwakudakiDrag", MeshKit.Alpha, IwaFloor + 2, 6f, true, (rib, u) =>
                {
                    float t = u * 6f;
                    g.clock += t - last;
                    last = t;
                    if (IwaLeft(g.air) <= 0f || g.clock - g.fed > 1.3f) { if (fx != null) fx.life = Mathf.Min(fx.life, fx.t); return; }
                    IwaDragged(rib, g);
                });
            }
            if (g.n == 0 || Mathf.Abs(at.x - g.x[g.n - 1]) > 0.02f)
            {
                g.x[g.n] = at.x;
                g.born[g.n++] = g.clock;
            }
            g.fed = g.clock;
            g.hauls = hauls;
            // what the head throws up as it goes: the dust rolls back over the furrow, a stone now and then hops ahead
            IwaDustDome(new Vector2(at.x - dir * 0.1f, -0.05f), 0.3f + 0.11f * hauls, 0.1f + 0.035f * hauls, 0.34f, -0.8f * dir, air, IwaNear);
            if (g.n % 3 == 1) IwaStones(new Vector2(at.x, 0.06f), new Vector2(dir * 0.7f, 1f), 24f, 1, 2f + 0.5f * hauls, 0.045f + 0.012f * hauls, IwaNear + 2, air);
        }

        static void IwaDragged(Ribbon rib, IwaGroove g)
        {
            float shut = Mathf.Clamp01((g.clock - g.fed - 0.25f) / 0.9f), k = (1f - KMath.Apply(Ease.InQuad, shut)) * IwaLeft(g.air), half = 0.12f + 0.05f * g.hauls;
            const float y = -0.09f;
            if (g.n >= 2)
                for (int layer = 0; layer < 4; layer++)
                {
                    rib.Break();
                    for (int i = 0; i < g.n; i++)
                    {
                        float s = i / (g.n - 1f), age = g.clock - g.born[i], heat = Mathf.Clamp01(0.42f + 0.2f * g.hauls - 0.55f * age) * (1f - shut);
                        float w = half * IwaTilt * k * Mathf.Min(1f, 0.25f + s * 3f) * (0.75f + 0.5f * Hash(i, g.seed)) * (layer == 0 ? 1.4f : layer == 1 ? 1.05f : layer == 2 ? 0.66f : 0.26f);
                        Vector2 c = new(g.x[i], y + 0.02f * (Hash(i + 40, g.seed) - 0.5f) + (layer == 0 ? 0.014f : 0f));
                        Color t = layer == 0 ? IwaBasalt.lit : layer == 1 ? IwaChar : IwaHeat(layer == 2 ? heat * 0.85f : heat * 1.2f);
                        rib.Add(c + new Vector2(0f, w), c - new Vector2(0f, w), t, t);
                    }
                }
            rib.Break();
            // the lips: plates levered up on either side as the head goes by, and left standing
            for (int i = 1; i < g.n; i += 2)
            {
                float up = KMath.Apply(Ease.OutBack, Mathf.Clamp01((g.clock - g.born[i]) / 0.08f)) * k;
                if (up <= 0.03f) continue;
                bool near = i % 4 == 1;
                float size = (0.075f + 0.03f * g.hauls) * (0.7f + 0.6f * Hash(i, g.seed + 1f)) * up;
                Vector2 foot = new(g.x[i], y + (near ? -1f : 1f) * half * IwaTilt * 1.25f), tall = new(-g.dir * size * 0.35f, size * (near ? 0.55f : 1f));
                IwaPlate(rib, foot + tall * 0.6f, new Vector2(size * 0.85f, 0f), tall, new Vector2(g.dir * size * 0.1f, -size * 0.22f), g.seed + i, IwaBasalt, near ? IwaBasalt.lit : IwaBasalt.face);
            }
        }

        /// <summary>
        /// The deck jumps round <paramref name="at"/>: a ripple of plates that hop one after another out to <paramref name="reach"/> metres on both sides,
        /// <paramref name="tall"/> metres high at the foot. Plates and the black under them, no ring and no light.
        /// </summary>
        internal void IwakudakiRipple(Vector2 at, float reach, float tall, IwaAir air = null)
        {
            const float speed = 9f, hop = 0.24f, pitch = 0.27f;
            int n = Mathf.Clamp(Mathf.RoundToInt(reach / pitch), 2, 12);
            float seed = Random.value * 50f;
            IwaDraw("IwakudakiRipple", IwaNear - 2, n * pitch / speed + hop + 0.05f, air, (rib, t) =>
            {
                for (int i = 0; i < n; i++)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = (i + 0.7f) * pitch, u = (t - x / speed) / hop;
                        if (u <= 0f || u >= 1f) continue;
                        int id = i * 2 + (side > 0 ? 1 : 0);
                        float lift = 4f * u * (1f - u) * tall * (1f - 0.65f * i / n) * (0.7f + 0.6f * Hash(id, seed)) * IwaLeft(air), z = -0.05f - 0.07f * Hash(id + 30, seed);
                        Vector2 c = new(at.x + side * x, z);
                        float a = pitch * (0.4f + 0.12f * Hash(id + 60, seed)), tip = side * lift * 0.5f * (1f - 2f * u);
                        for (int k = 0; k < 6; k++) _iwaRim[k] = c + new Vector2(Mathf.Cos(k * 1.0472f) * a, Mathf.Sin(k * 1.0472f) * a * IwaTilt);
                        IwaFace(rib, _iwaRim, 6, IwaChar);
                        IwaPlate(rib, c + new Vector2(0f, lift), new Vector2(a, tip), new Vector2(0f, a * IwaTilt), new Vector2(0f, -0.045f - lift * 0.12f), seed + id, IwaBasalt, IwaBasalt.face);
                    }
            });
        }

        /// <summary>His foot comes down with the hammer's weight behind it; <paramref name="radius"/> is how far the deck shakes.</summary>
        internal void IwakudakiTremor(Vector2 at, float radius, IwaAir air)
        {
            at.y = 0f;
            IwakudakiRipple(at, radius, 0.05f + 0.05f * radius, air);
            IwakudakiStep(at, Mathf.Clamp01(0.3f + 0.2f * radius));
        }

        /// <summary>The head rips out of the furrow at <paramref name="at"/>: the deck goes up with it, more of it for every haul (1 to 3).</summary>
        internal void IwakudakiDragSwing(Vector2 at, float dir, float hauls, IwaAir air)
        {
            at.y = 0f;
            int n = Mathf.Clamp(Mathf.RoundToInt(hauls), 1, 3);
            IwaFootprint(at, 0.24f + 0.07f * hauls);
            IwaDeckWeb(at + new Vector2(dir * 0.2f, -0.08f), 0.7f + 0.35f * hauls, 5 + n, 0.75f, air, 0.085f);
            var cols = new IwaColumn[n + 1];
            for (int i = 0; i < cols.Length; i++)
                cols[i] = new IwaColumn
                {
                    foot = at + new Vector2(dir * (0.35f + 0.42f * i), 0.06f), lean = dir * (30f - 7f * i), half = 0.13f + 0.025f * hauls, len = (0.45f + 0.24f * hauls) * (0.72f + 0.2f * i),
                    turn = Random.Range(8f, 52f), seed = Random.value * 50f, delay = 0.02f + 0.03f * i, drums = 3 + n / 2,
                };
            IwaColumns("IwakudakiDragSwing", cols, IwaBack, 0.15f, dir, air);
            IwaRow(at + new Vector2(0f, -0.05f), dir, 0.7f + 0.3f * hauls, 0.2f + 0.03f * hauls, 2 + n, 0.024f, air);
            IwaDustDome(at + new Vector2(0f, -0.07f), 0.7f + 0.3f * hauls, 0.2f + 0.05f * hauls, 0.55f, 0.6f * dir, air);
            IwaStones(at + new Vector2(0f, 0.12f), new Vector2(dir * 0.55f, 1f), 22f, 1 + 2 * n, 4f + 0.9f * hauls, 0.065f + 0.012f * hauls, IwaNear + 2, air);
        }

        // =========================================================================================== rings of stone

        /// <summary>
        /// Columns in a ring on the deck round <paramref name="at"/>, leaning outwards: the far ones <paramref name="tall"/> behind everybody, the near ones no higher
        /// than <paramref name="front"/>, so neither he nor the foe is hidden.
        /// </summary>
        void IwaRing(string name, Vector2 at, float radius, int far, int near, float tall, float front, float lean, float stand, float light, IwaAir air)
        {
            var back = new List<IwaColumn>(far);
            for (int i = 0; i < far; i++)
            {
                float s = far == 1 ? 0f : 2f * i / (far - 1f) - 1f, up = Mathf.Sqrt(Mathf.Max(0f, 1f - 0.85f * s * s));
                back.Add(new IwaColumn
                {
                    foot = at + new Vector2(radius * s, 0.03f + 0.16f * radius * up * 0.6f), lean = lean * s * 1.15f, half = (0.13f + 0.03f * tall) * Random.Range(0.88f, 1.12f),
                    len = tall * (0.55f + 0.45f * up) * Random.Range(0.85f, 1.12f), turn = Random.Range(8f, 52f), seed = Random.value * 50f,
                    delay = 0.015f + 0.05f * Mathf.Abs(s), drums = tall > 1.6f ? 5 : tall > 0.8f ? 4 : 2,
                });
            }
            back.Sort((a, b) => b.foot.y.CompareTo(a.foot.y));
            IwaColumns(name, back.ToArray(), IwaBack, stand, light, air);
            if (near == 0) return;
            var fore = new IwaColumn[near];
            for (int i = 0; i < near; i++)
            {
                float s = near == 1 ? 0f : 2f * i / (near - 1f) - 1f, out1 = Mathf.Sqrt(Mathf.Max(0f, 1f - s * s * 0.8f));
                fore[i] = new IwaColumn
                {
                    foot = at + new Vector2(radius * 1.05f * s, -0.06f - 0.13f * out1), lean = lean * s * 1.3f, half = 0.11f * Random.Range(0.85f, 1.15f), len = front * Random.Range(0.7f, 1.05f),
                    turn = Random.Range(8f, 52f), seed = Random.value * 50f, delay = 0.03f + 0.04f * Mathf.Abs(s), drums = 2,
                };
            }
            IwaColumns(name + "Near", fore, IwaNear, stand * 0.8f, light, air);
        }

        /// <summary>
        /// The deck driven in: a dent <paramref name="r"/> metres to each side, its broken plates tipped towards the middle, the light in the joints between them.
        /// <paramref name="k"/> 0..1 how deep it stands.
        /// </summary>
        static void IwaDent(Ribbon rib, Vector2 c, float r, float k, float heat, float seed)
        {
            if (k <= 0.03f) return;
            const int n = 11;
            for (int i = 0; i < n; i++) _iwaRim[i] = IwaDentAt(c, r * 1.05f, i, n, seed);
            IwaFace(rib, _iwaRim, n, IwaChar, 0.012f);
            for (int i = 0; i < n; i++) _iwaRim[i] = IwaDentAt(c, r * (0.97f), i, n, seed);
            IwaFace(rib, _iwaRim, n, IwaHeat(heat * 0.85f));
            for (int i = 0; i < n; i++)
            {
                float mid = (i + 0.5f) * 360f / n;
                Vector2 a = IwaDentAt(c, r, i, n, seed), b = IwaDentAt(c, r, i + 1, n, seed), low = c - new Vector2(0f, 0.05f * r * k), d = (a + b) * 0.5f;
                Vector2 p = Vector2.Lerp(low, a, 0.42f + 0.16f * Hash(i, seed + 4f)), q = Vector2.Lerp(low, b, 0.42f + 0.16f * Hash(i + 1, seed + 6f));
                // each plate a little short of its neighbours: the light stands in the joints
                Vector2 m = (a + b + p + q) * 0.25f;
                float gap = 0.9f - 0.05f * k;
                // the far plates face the viewer and are lit, the near ones show their backs
                float facing = Mathf.Sin(mid * Mathf.Deg2Rad);
                IwaQuad(rib, m + (a - m) * gap, m + (b - m) * gap, m + (q - m) * gap, m + (p - m) * gap, facing > 0.35f ? IwaBasalt.lit : facing > -0.35f ? IwaBasalt.face : IwaBasalt.deep);
            }
            for (int i = 0; i < 7; i++) _iwaRim[i] = c - new Vector2(0f, 0.05f * r * k) + new Vector2(Mathf.Cos(i * 0.8976f) * r * 0.3f, Mathf.Sin(i * 0.8976f) * r * 0.3f * IwaTilt) * (0.8f + 0.4f * Hash(i, seed));
            IwaFace(rib, _iwaRim, 7, IwaChar);
            IwaFace(rib, _iwaRim, 7, Color.Lerp(IwaChar, IwaHeat(heat), Mathf.Clamp01(heat * 1.5f)));
        }

        static Vector2 IwaDentAt(Vector2 c, float r, int i, int n, float seed)
        {
            float a = i * Mathf.PI * 2f / n, w = r * (0.86f + 0.26f * Hash(i % n, seed));
            return c + new Vector2(Mathf.Cos(a) * w, Mathf.Sin(a) * w * IwaTilt);
        }

        void IwaDentStand(Vector2 at, float r, float life, IwaAir air)
        {
            float seed = Random.value * 50f;
            IwaDraw("IwakudakiDent", IwaFloor + 4, life, air, (rib, t) => IwaDent(rib, at, r * Mathf.Lerp(0.55f, 1f, KMath.Apply(Ease.OutExpo, t / 0.1f)) * (1f - 0.25f * Mathf.Clamp01((t - life * 0.7f) / (life * 0.3f))),
                (1f - Mathf.Clamp01((t - life * 0.7f) / (life * 0.3f))) * IwaLeft(air), 1.1f - 1.5f * t / life, seed));
        }

        /// <summary>The Meteor Vault lands: a crater, a low wall of stone thrown out all round it, stones, and the widest dust of his plain moves.</summary>
        internal void IwakudakiCrater(Vector2 at, float dir, float radius, IwaAir air)
        {
            at.y = 0f;
            float r = Mathf.Clamp(radius * 0.32f, 0.5f, 1.2f);
            IwaFootprint(at, r * 0.75f);
            IwaDeckWeb(at + new Vector2(0f, -0.09f), r * 2.1f, 9, 1.25f, air, 0.1f);
            IwaDentStand(at + new Vector2(0f, -0.1f), r, 1.1f, air);
            IwaRing("IwakudakiCrater", at, r * 1.15f, 6, 4, 0.72f, 0.26f, 38f, 0.2f, dir, air);
            IwakudakiRipple(at, radius, 0.14f, air);
            IwaDustDome(at + new Vector2(0f, -0.09f), 2f * r, 0.42f, 0.72f, 0.15f * dir, air);
            IwaStones(at + new Vector2(0f, 0.15f), new Vector2(dir * 0.2f, 1f), 48f, 7, 5f, 0.095f, IwaNear + 2, air);
        }

        /// <summary>The Piledriver goes in: a crown of stone round the hole, its far points taller than he is.</summary>
        internal void IwakudakiCrown(Vector2 at, float dir, float radius, IwaAir air)
        {
            at.y = 0f;
            float r = Mathf.Clamp(radius * 0.3f, 0.5f, 1.1f);
            IwaFootprint(at, r * 0.7f);
            IwaDeckWeb(at + new Vector2(0f, -0.09f), r * 1.9f, 9, 1.2f, air, 0.095f);
            IwaDentStand(at + new Vector2(0f, -0.1f), r * 0.75f, 1f, air);
            IwaRing("IwakudakiCrown", at, r * 1.25f, 7, 4, 1.75f, 0.36f, 24f, 0.24f, dir, air);
            IwaDustDome(at + new Vector2(0f, -0.09f), 1.8f * r, 0.36f, 0.66f, 0f, air);
            IwaStones(at + new Vector2(0f, 0.2f), Vector2.up, 30f, 6, 6f, 0.085f, IwaNear + 2, air);
        }
    }
}
