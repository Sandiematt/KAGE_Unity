using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Iwakudaki's blows (docs/weapon-vfx/iwakudaki.md), from the shapes of Vfx.IwakudakiShapes.cs: the hammer on the deck, on a body and on a guard, the anvil
    /// of his parry, the plough of his dash. Matter first, light second: stone bursts, stands and falls to pieces, dust rolls out low, and the gold cools in the
    /// cracks. They run on real time as the game's contacts do, so the stone comes up while a hitstop holds the fighters. <see cref="IwakudakiFx"/> plays them.
    /// </summary>
    public partial class Vfx
    {
        // Cracks lie on the deck behind everybody and tall stone stands behind every foe; only what stays below the knee is drawn in front.
        const int IwaFloor = -300, IwaBack = -260, IwaNear = Order + 12, IwaContact = Order + 58;

        /// <summary>A shape of his that is rebuilt each frame: <paramref name="build"/> gets the seconds since it began. It ends at once when its move's air is gone.</summary>
        void IwaDraw(string name, int order, float life, IwaAir air, System.Action<Ribbon, float> build)
        {
            DynFx fx = null;
            fx = Dyn(name, MeshKit.Alpha, order, life, true, (rib, u) =>
            {
                if (air != null && air.k <= 0f) { if (fx != null) fx.life = Mathf.Min(fx.life, fx.t); return; }
                build(rib, u * life);
            });
        }

        static float IwaLeft(IwaAir air) => air?.k ?? 1f;

        // =========================================================================================== stone that comes and goes

        /// <summary>
        /// Columns that burst out of the deck one after another, each up in five frames and a little too far, stand <paramref name="stand"/> seconds and fall to
        /// pieces. List the far ones first.
        /// </summary>
        void IwaColumns(string name, IwaColumn[] cols, int order, float stand, float light, IwaAir air)
        {
            const float up = 0.085f;
            float last = 0f;
            foreach (var c in cols) last = Mathf.Max(last, c.delay);
            IwaDraw(name, order, last + up + stand + 0.62f, air, (rib, t) =>
            {
                float k = IwaLeft(air);
                for (int i = 0; i < cols.Length; i++)
                {
                    float s = t - cols[i].delay;
                    if (s <= 0f) continue;
                    IwaHole(rib, cols[i].foot, cols[i].half * 1.45f, Mathf.Clamp01(s * 30f) * k * (1f - Mathf.Clamp01((s - up - stand - 0.3f) / 0.3f)), 1f - s * 2f, cols[i].seed);
                    IwaPillar(rib, cols[i], KMath.Apply(Ease.OutBack, s / up) * k, s - up - stand, Mathf.Clamp01(1.2f - s * 2.4f), IwaBasalt, light);
                }
            });
        }

        /// <summary>The broken place a stone has come out of: a black gap in the deck with the light at its rim.</summary>
        static void IwaHole(Ribbon rib, Vector2 c, float r, float k, float heat, float seed)
        {
            if (k <= 0.03f) return;
            const int n = 9;
            for (int layer = 0; layer < 2; layer++)
            {
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2f / n, w = r * k * (layer == 0 ? 1.12f : 0.88f) * (0.78f + 0.44f * Hash(i, seed + 2f));
                    _iwaRim[i] = c + new Vector2(Mathf.Cos(a) * w, Mathf.Sin(a) * w * 0.34f);
                }
                IwaFace(rib, _iwaRim, n, layer == 0 ? (heat > 0.06f ? IwaHeat(heat * 0.8f) : IwaBasalt.deep) : IwaChar);
            }
        }

        /// <summary>
        /// Stones thrown from <paramref name="at"/> along <paramref name="dir"/> that turn as they fly, fall, bounce once and roll to a stop: the real stone
        /// (IwakudakiBasalt.fbx) with its veins fixed in it. <paramref name="size"/> is a stone's radius, metres.
        /// </summary>
        internal void IwaStones(Vector2 at, Vector2 dir, float spread, int n, float speed, float size, int order, IwaAir air, float floor = 0f)
        {
            const float g = 13f, rest = 0.34f;
            var fly = new (Vector2 v, float r, float spin, float hit, float again, Vector3 turn)[n];
            float ang = KMath.Ang(dir), life = 0f;
            for (int i = 0; i < n; i++)
            {
                float a = ang + spread * (n == 1 ? 0f : 2f * i / (n - 1f) - 1f) + Random.Range(-8f, 8f);
                Vector2 v = KMath.Dir(a) * (speed * Random.Range(0.65f, 1.1f));
                float r = size * Random.Range(0.6f, 1.15f), high = Mathf.Max(0f, at.y - floor - r * 0.7f), hit = (v.y + Mathf.Sqrt(v.y * v.y + 2f * g * high)) / g;
                float again = hit + 2f * rest * Mathf.Abs(v.y - g * hit) / g;
                fly[i] = (v, r, Random.Range(260f, 620f) * (v.x >= 0f ? -1f : 1f), hit, again, new Vector3(Random.Range(0f, 360f), Random.Range(0f, 360f), Random.Range(0f, 360f)));
                life = Mathf.Max(life, again + 0.34f);
            }
            var group = new BasaltFx(transform, "IwakudakiStones", n, order) { life = life, unscaled = true, maker = _maker };
            group.draw = (fx, u) =>
            {
                float t = u * life, k = IwaLeft(air);
                for (int i = 0; i < n; i++)
                {
                    var (v, r, spin, hit, again, turn) = fly[i];
                    float first = Mathf.Min(t, hit), second = Mathf.Clamp(t - hit, 0f, again - hit), back = rest * Mathf.Abs(v.y - g * hit);
                    var p = new Vector2(at.x + v.x * (first + 0.45f * second), t < hit ? at.y + v.y * t - 0.5f * g * t * t : floor + r * 0.7f + back * second - 0.5f * g * second * second);
                    float left = (1f - Mathf.Clamp01((t - again - 0.12f) / 0.2f)) * k, s = r * 1.7f * left;
                    fx.Place(i, p - new Vector2(0f, (1f - left) * r), new Vector3(s, s * 0.94f, s), Quaternion.Euler(turn.x, turn.y, turn.z + spin * (first + 0.55f * second)), Mathf.Clamp01(1.05f - t * 1.7f), -0.3f);
                }
            };
            _live.Add(group);
            group.Tick(0f);
        }

        /// <summary>Plates of the deck knocked up on edge one after another from <paramref name="at"/> to <paramref name="reach"/> metres along <paramref name="dir"/>, and over.</summary>
        void IwaRow(Vector2 at, float dir, float reach, float tall, int n, float each, IwaAir air, int order = IwaNear)
        {
            float seed = Random.value * 50f;
            IwaDraw("IwakudakiRow", order, n * each + 0.42f, air, (rib, t) =>
            {
                for (int i = 0; i < n; i++)
                {
                    float s = t - i * each, along = (i + 0.6f) / n;
                    if (s <= 0f || s >= 0.42f) continue;
                    float size = tall * (0.6f + 0.6f * Hash(i, seed)) * (1f - 0.45f * along) * IwaLeft(air);
                    IwaFlap(rib, new Vector2(at.x + dir * reach * along, at.y - 0.05f * Hash(i + 5, seed)), dir, size, s / 0.42f, seed + i);
                }
            });
        }

        /// <summary>One plate: levered up from the deck, on past its edge, and down on its back, broken.</summary>
        static void IwaFlap(Ribbon rib, Vector2 foot, float dir, float size, float u, float seed)
        {
            float up = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u / 0.3f)), over = KMath.Apply(Ease.InQuad, Mathf.Clamp01((u - 0.35f) / 0.4f)), gone = Mathf.Clamp01((u - 0.78f) / 0.22f);
            float ang = 72f * up + 88f * over, hop = size * 0.9f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(u / 0.76f));
            Vector2 d = KMath.Dir(90f - dir * (90f - ang)), side = new Vector2(dir * size * 0.34f, 0f);
            d = new Vector2(-dir * Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad)) * (size * 0.5f * (1f - gone));
            Vector2 c = foot + new Vector2(dir * size * (0.2f + 0.9f * over), hop + Mathf.Max(0.02f, d.y * 0.6f));
            IwaPlate(rib, c, d, side * (1f - gone) + new Vector2(0f, size * 0.1f), new Vector2(-dir * size * 0.1f, -size * 0.12f) * (1f - gone), seed, IwaBasalt, ang < 95f ? IwaBasalt.lit : IwaBasalt.face);
        }

        /// <summary>A dome of dust: see <see cref="IwaDome"/>. A second, lower one follows the first when it is a large one.</summary>
        internal void IwaDustDome(Vector2 at, float reach, float height, float life, float lean, IwaAir air, int order = IwaNear + 6)
        {
            float seed = Random.value * 50f;
            bool twice = reach > 1.4f;
            IwaDraw("IwakudakiDust", order, life * (twice ? 1.3f : 1f), air, (rib, t) =>
            {
                float k = IwaLeft(air);
                if (twice) IwaDome(rib, at + new Vector2(0f, 0.02f), reach * 0.66f, height * 0.62f * k, (t - life * 0.22f) / (life * 1.05f), seed + 9f, lean);
                IwaDome(rib, at, reach, height * k, t / life, seed, lean);
            });
        }

        /// <summary>The light of a contact on the deck: a flat hexagon, white for two frames, that is the shape of the stone to come.</summary>
        void IwaFootprint(Vector2 at, float r)
        {
            IwaDraw("IwakudakiFootprint", IwaContact, 0.075f, null, (rib, t) =>
            {
                float u = t / 0.075f, w = r * (0.75f + 0.5f * KMath.Apply(Ease.OutExpo, u)), h = 1f - u;
                for (int layer = 0; layer < 2; layer++)
                {
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * Mathf.PI / 3f, s = layer == 0 ? 1.14f : 1f;
                        _iwaRim[i] = at + new Vector2(Mathf.Cos(a) * w * s, Mathf.Sin(a) * w * 0.26f * s * h + 0.05f);
                    }
                    IwaFace(rib, _iwaRim, 6, layer == 0 ? IwaGold : IwaBright(IwaHot, 1f + 2.4f * IwaFlash * h));
                }
                // and one beat of it along the deck, low and flat
                Color c = IwaBright(IwaHot, 1f + 1.6f * IwaFlash * h);
                IwaQuad(rib, at + new Vector2(-w * 2.2f, 0.03f), at + new Vector2(0f, 0.03f + 0.11f * r * h), at + new Vector2(w * 2.2f, 0.03f), at + new Vector2(0f, 0.03f - 0.07f * r * h), c);
            });
        }

        /// <summary>The web on the deck: it runs out in five frames, stands open, cools from white to gold to char, and closes.</summary>
        void IwaDeckWeb(Vector2 at, float radius, int arms, float life, IwaAir air, float half = 0.085f)
        {
            float seed = Random.value * 50f;
            IwaDraw("IwakudakiWeb", IwaFloor, life, air, (rib, t) =>
            {
                float u = t / life;
                IwaWeb(rib, at, radius, arms, KMath.Apply(Ease.OutExpo, Mathf.Clamp01(t / 0.12f)), (0.45f + 0.55f * Mathf.Clamp01(t / 0.1f)) * (1f - KMath.Apply(Ease.InQuad, Mathf.Clamp01((u - 0.55f) / 0.45f))) * IwaLeft(air),
                    Mathf.Clamp01(1.1f - 1.25f * u), seed, half);
            });
        }

        // =========================================================================================== the hammer on the deck

        /// <summary>
        /// The head comes down on the deck at <paramref name="at"/>: the footprint of light, the web, columns that burst up along the blow and lean with it, plates and
        /// stones thrown up, and the dust rolling out both ways. <paramref name="power"/>: .6 a short chop, 1 a smash, 1.3 the meteor.
        /// </summary>
        internal void IwakudakiSlam(Vector2 at, float dir, float power, IwaAir air = null)
        {
            at.y = 0f;
            IwaFootprint(at, 0.42f * power);
            IwaDeckWeb(at + new Vector2(0f, -0.07f), 1.55f * power, power > 0.8f ? 9 : 6, 0.7f + 0.45f * power, air, 0.075f + 0.02f * power);
            int n = power > 1.15f ? 5 : power > 0.8f ? 4 : 2;
            var cols = new IwaColumn[n];
            for (int i = 0; i < n; i++)
            {
                // low under the head, tallest a stride on, low again: a wave of stone that has the blow's direction
                float s = n == 1 ? 0f : i / (n - 1f), tall = (0.42f + 0.8f * Mathf.Sin(Mathf.PI * Mathf.Clamp(0.22f + 0.62f * s, 0f, 1f))) * power;
                cols[i] = new IwaColumn
                {
                    foot = at + new Vector2(dir * (0.12f + 1.12f * power * s), 0.05f + 0.03f * (i % 2)), lean = dir * (11f + 17f * s + Random.Range(-3f, 3f)), half = (0.19f - 0.05f * s) * Mathf.Sqrt(power) * Random.Range(0.9f, 1.1f),
                    len = tall * Random.Range(0.92f, 1.1f), turn = Random.Range(8f, 52f), seed = Random.value * 50f, delay = 0.017f + 0.026f * i, drums = tall > 0.75f ? 4 : 3,
                };
            }
            IwaColumns("IwakudakiColumns", cols, IwaBack, 0.17f, dir, air);
            IwaRow(at + new Vector2(-dir * 0.1f, -0.06f), dir, 1.15f * power, 0.2f * power, power > 0.8f ? 4 : 2, 0.03f, air);
            IwaRow(at + new Vector2(-dir * 0.15f, -0.06f), -dir, 0.6f * power, 0.15f * power, 2, 0.035f, air);
            IwaDustDome(at + new Vector2(0f, -0.08f), 1.5f * power, 0.36f * power, 0.62f, 0.25f * dir, air);
            IwaStones(at + new Vector2(dir * 0.1f, 0.12f), new Vector2(dir * 0.35f, 1f), 38f, power > 1.15f ? 6 : power > 0.8f ? 4 : 2, 4.6f * Mathf.Sqrt(power), 0.085f * power, IwaNear + 2, air);
        }

        /// <summary>
        /// The deck pushed up under a rising blow: one column <paramref name="height"/> metres tall at <paramref name="at"/>, a short one on either side, stones thrown
        /// up with it. It stands behind the foe it lifts.
        /// </summary>
        internal void IwakudakiRise(Vector2 at, float dir, float height, IwaAir air = null)
        {
            at.y = 0f;
            float wide = 0.13f + 0.055f * height;
            var cols = new[]
            {
                new IwaColumn { foot = at + new Vector2(dir * wide * 1.7f, 0.07f), lean = dir * 9f, half = wide * 0.72f, len = height * 0.52f, turn = 20f, seed = Random.value * 50f, delay = 0.035f, drums = 3 },
                new IwaColumn { foot = at + new Vector2(-dir * wide * 1.6f, 0.06f), lean = -dir * 6f, half = wide * 0.66f, len = height * 0.36f, turn = 41f, seed = Random.value * 50f, delay = 0.05f, drums = 2 },
                new IwaColumn { foot = at + new Vector2(0f, 0.02f), lean = dir * 3f, half = wide, len = height, turn = 12f, seed = Random.value * 50f, delay = 0f, drums = height > 1.2f ? 5 : 3 },
            };
            IwaColumns("IwakudakiRise", cols, IwaBack, 0.19f, dir, air);
            IwaDeckWeb(at + new Vector2(0f, -0.05f), 0.5f + 0.38f * height, 6, 0.8f, air, 0.07f);
            IwaRow(at + new Vector2(dir * 0.1f, -0.06f), dir, 0.5f, 0.15f, 2, 0.03f, air);
            IwaDustDome(at + new Vector2(0f, -0.07f), 0.55f + 0.35f * height, 0.17f + 0.06f * height, 0.5f, 0f, air);
            IwaStones(at + new Vector2(0f, 0.1f), Vector2.up, 26f, height > 1.2f ? 5 : 3, 3.6f + height, 0.07f, IwaNear + 2, air);
        }

        /// <summary>The head dragged low over the deck from <paramref name="from"/> to <paramref name="to"/>: the plates it catches flip up one after another behind it.</summary>
        internal void IwakudakiRake(Vector2 from, Vector2 to, IwaAir air = null)
        {
            float dir = to.x >= from.x ? 1f : -1f, reach = Mathf.Abs(to.x - from.x);
            if (reach < 0.2f) return;
            int n = Mathf.Clamp(Mathf.RoundToInt(reach / 0.24f), 3, 7);
            IwaRow(new Vector2(from.x, -0.03f), dir, reach, 0.23f, n, 0.016f, air);
            float seed = Random.value * 50f;
            IwaDraw("IwakudakiScore", IwaFloor, 0.75f, air, (rib, t) => IwaFissure(rib, new Vector2(from.x, -0.05f), dir > 0f ? 0f : 180f, reach * 1.15f, 0.075f, KMath.Apply(Ease.OutExpo, t / 0.12f),
                (1f - KMath.Apply(Ease.InQuad, Mathf.Clamp01((t - 0.35f) / 0.4f))) * IwaLeft(air), 1f - t * 1.7f, seed));
            IwaDustDome(new Vector2(to.x, -0.06f), 0.75f, 0.2f, 0.46f, 0.7f * dir, air);
        }

        // =========================================================================================== the swing

        /// <summary>
        /// The air pressed together by the hammer's flat face and driven ahead of it from <paramref name="at"/>: chevrons with a blunt nose, the last the fastest, so
        /// they close up before they go. <paramref name="size"/> is the span of the largest.
        /// </summary>
        internal void IwakudakiFront(Vector2 at, Vector2 dir, float size, int count, IwaAir air = null)
        {
            if (dir.sqrMagnitude < 1e-4f) return;
            dir = dir.normalized;
            const float each = 0.03f, life = 0.19f;
            IwaDraw("IwakudakiFront", Order + 34, life + each * count, air, (rib, t) =>
            {
                float k = IwaLeft(air);
                for (int i = 0; i < count; i++)
                {
                    float u = (t - each * i) / life;
                    if (u <= 0f || u >= 1f) continue;
                    // the first is the widest and gets the furthest; those behind it are pressed smaller and run up on it
                    float run = size * (0.1f + (1.15f - 0.2f * i) * KMath.Apply(Ease.OutCubic, u)), span = size * (0.3f + 0.24f * u) * (1f - 0.24f * i), thin = 1f - KMath.Apply(Ease.InQuad, u);
                    float thick = size * 0.17f * thin * k * (1f - 0.2f * i);
                    Vector2 nose = at + dir * run;
                    IwaChevron(rib, nose, dir, span, span * 0.42f, thick, IwaInk, 0.013f * k * thin);
                    IwaChevron(rib, nose, dir, span, span * 0.42f, thick, Color.Lerp(IwaDustLit, IwaDust, u));
                    if (i == 0) IwaChevron(rib, nose, dir, span * 0.7f, span * 0.26f, thick * 0.45f, IwaBright(IwaHot, 1f + 0.4f * IwaFlash * (1f - u)));
                }
            });
        }

        /// <summary>
        /// What the head tears behind it: one slab of pressed air along the smooth line it came, thin at both ends, that splits into three behind. The light lies on its
        /// outer edge alone. It is fed the drawn hammer a frame at a time (<see cref="Feed"/>), turning about the grip between two frames, and drawn as one curve through
        /// all of them: his drawings change 45 times a second, so the raw points have corners.
        /// </summary>
        internal sealed class IwaWake
        {
            const int Most = 64, Fine = 32;
            const float Life = 0.13f;
            readonly Vector2[] _at = new Vector2[Most];
            readonly float[] _born = new float[Most];
            static readonly Vector2[] Line = new Vector2[Fine + 1], Smooth = new Vector2[Fine + 1];
            static readonly float[] Old = new float[Fine + 1];
            int _n;
            float _clock, _ang, _len, _half;
            Vector2 _grip;
            bool _fed;
            internal IwaAir air;
            /// <summary>What shows it now, and where: a second swing goes on in the picture of the first.</summary>
            internal object shown;
            internal Vfx home;
            internal bool Alive => _n > 0;

            public void Begin(float half, IwaAir a) { _n = 0; _fed = false; _half = half; air = a; }

            public void Feed(Vector2 grip, Vector2 tip)
            {
                Vector2 d = tip - grip;
                float ang = KMath.Ang(d), len = d.magnitude;
                if (_fed)
                {
                    float turn = KMath.Wrap(ang - _ang);
                    int steps = Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(turn) / 7f), 1, 14);
                    for (int i = 1; i <= steps; i++)
                    {
                        float s = i / (float)steps;
                        Put(Vector2.Lerp(_grip, grip, s) + KMath.Dir(_ang + turn * s) * Mathf.Lerp(_len, len, s));
                    }
                }
                else Put(tip);
                (_grip, _ang, _len, _fed) = (grip, ang, len, true);
            }

            void Put(Vector2 p)
            {
                if (_n > 0 && (p - _at[_n - 1]).sqrMagnitude < 4e-4f) return;
                if (_n == Most) Drop(1);
                _at[_n] = p;
                _born[_n++] = _clock;
            }

            void Drop(int gone)
            {
                _n -= gone;
                System.Array.Copy(_at, gone, _at, 0, _n);
                System.Array.Copy(_born, gone, _born, 0, _n);
            }

            public void Tick(float dt)
            {
                _clock += dt;
                int gone = 0;
                while (gone < _n && _clock - _born[gone] > Life) gone++;
                if (gone > 0) Drop(gone);
            }

            // The points as one even curve: spread along the way by length, then drawn smooth with both ends held.
            float Curve()
            {
                float whole = 0f;
                for (int i = 1; i < _n; i++) whole += (_at[i] - _at[i - 1]).magnitude;
                if (whole < 0.3f) return 0f;
                int k = 1;
                float before = 0f, step = (_at[1] - _at[0]).magnitude;
                for (int i = 0; i <= Fine; i++)
                {
                    float want = whole * i / Fine;
                    while (k < _n - 1 && before + step < want) { before += step; k++; step = (_at[k] - _at[k - 1]).magnitude; }
                    float s = step > 1e-5f ? Mathf.Clamp01((want - before) / step) : 0f;
                    Line[i] = Vector2.Lerp(_at[k - 1], _at[k], s);
                    Old[i] = Mathf.Clamp01((_clock - Mathf.Lerp(_born[k - 1], _born[k], s)) / Life);
                }
                for (int pass = 0; pass < 14; pass++)
                {
                    for (int i = 1; i < Fine; i++) Smooth[i] = (Line[i - 1] + Line[i] * 2f + Line[i + 1]) * 0.25f;
                    for (int i = 1; i < Fine; i++) Line[i] = Smooth[i];
                }
                return whole;
            }

            internal void Draw(Ribbon rib)
            {
                if (_n < 3) return;
                float whole = Curve();
                if (whole <= 0f) return;
                // a short way is a thin one: it grows into its breadth over the first metre
                float k = IwaLeft(air) * Mathf.Clamp01((whole - 0.3f) / 0.8f), side = 0f;
                for (int i = 0; i <= Fine; i++) side += Vector2.Dot(Across(i), Line[i] - _grip);
                float outer = side >= 0f ? 1f : -1f;
                for (int layer = 0; layer < 3; layer++)
                    for (int lane = -1; lane <= 1; lane++)
                    {
                        if (layer == 2 && lane != 1) continue;
                        // the outer lane is the longest, the inner one the shortest
                        float first = lane == 1 ? 0f : lane == 0 ? 0.2f : 0.42f;
                        if (layer == 2) first = 0.12f;
                        rib.Break();
                        for (int i = 0; i <= Fine; i++)
                        {
                            float s = i / (float)Fine, own = (s - first) / (1f - first);
                            if (own < 0f) continue;
                            // thin at the tail, broad three quarters of the way, thin again where it goes in under the head
                            float rise = Mathf.Clamp01(own / 0.72f), body = rise * rise * (3f - 2f * rise) * (1f - 0.72f * KMath.Smooth01((s - 0.8f) / 0.2f)) * (1f - 0.5f * Old[i]) * k;
                            float wide = _half * 0.345f * body;
                            Vector2 n = Across(i) * outer, c = Line[i] + n * (_half * 0.67f * lane * Mathf.Clamp01(0.25f + 0.75f * body));
                            if (layer == 2)
                            {
                                Color light = IwaBright(IwaHot, 1f + 0.35f * s);
                                rib.Add(c + n * wide, c + n * (wide * 0.35f), light, light);
                                continue;
                            }
                            if (layer == 0) wide += 0.013f * Mathf.Min(1f, body * 3f);
                            Color col = layer == 0 ? IwaInk : Color.Lerp(IwaDustDeep, lane == 1 ? IwaDustLit : lane == 0 ? IwaDust : IwaDustDeep, s * 1.3f);
                            rib.Add(c + n * wide, c - n * wide, col, col);
                        }
                    }
                rib.Break();
            }

            static Vector2 Across(int i)
            {
                Vector2 way = (Line[Mathf.Min(Fine, i + 1)] - Line[Mathf.Max(0, i - 1)]).normalized;
                return new Vector2(-way.y, way.x);
            }
        }

        /// <summary>Shows <paramref name="wake"/> at <paramref name="order"/> while <paramref name="on"/> says so and until the last of it has gone.</summary>
        internal void IwakudakiWake(IwaWake wake, int order, System.Func<bool> on)
        {
            if (wake.home == this && wake.shown is DynFx old && old.t < old.life) return;
            DynFx fx = null;
            fx = Dyn("IwakudakiWake", MeshKit.Alpha, order, 5f, true, (rib, u) =>
            {
                if (IwaLeft(wake.air) <= 0f || (!on() && !wake.Alive)) { if (fx != null) fx.life = Mathf.Min(fx.life, fx.t); return; }
                wake.Draw(rib);
            });
            (wake.home, wake.shown) = (this, fx);
        }

        // =========================================================================================== on a body, on a guard

        /// <summary>
        /// The head meets a body: a hexagon of light, broken already, for two frames, then six pieces of a stone ring broken apart along the blow, chevrons out of its far side, chips, and
        /// the ring of the Legendary tier, small. <paramref name="power"/>: .5 a light blow, 1 a heavy one, 1.3 the last.
        /// Without <paramref name="front"/> no chevrons leave it, without <paramref name="prism"/> no ring.
        /// </summary>
        internal void IwakudakiImpact(Vector2 at, Vector2 dir, float power, bool front = true, bool prism = true)
        {
            dir = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right;
            float spin = Random.Range(0f, 60f), hue = Random.value, seed = Random.value * 50f, life = 0.16f + 0.07f * power;
            IwaDraw("IwakudakiImpact", IwaContact, life, null, (rib, t) =>
            {
                float u = t / life, open = KMath.Apply(Ease.OutExpo, u);
                IwaHexagon(rib, at - new Vector2(0f, 0.3f * u * u * power), dir, Mathf.Lerp(0.13f, 0.47f, open) * power, 0.21f * power * (1f - KMath.Apply(Ease.InQuad, u)), spin + 24f * open, 1f - u * 2.2f, seed, IwaBasalt);
                float flash = 1f - t / 0.042f;
                if (flash > 0f) IwaTablet(rib, at, 0.23f * power * (0.85f + 0.4f * open), spin, 0.1f + 0.5f * open, 0f, 0.6f + 0.4f * flash, 1f, 0f, seed);
            });
            if (prism) IwaPrismRing(at, 0.6f * power, 0.052f + 0.014f * power, 10, hue, 0.34f, 1f);
            if (front) IwakudakiFront(at + dir * (0.24f * power), dir, 0.62f * power, power > 0.8f ? 3 : 2);
            IwaStones(at, dir + Vector2.up * 0.45f, 34f, power > 1.1f ? 5 : power > 0.8f ? 3 : 1, 3.4f + 1.6f * power, 0.055f + 0.02f * power, IwaNear + 2, null);
        }

        /// <summary>A ring of prism slips that opens round <paramref name="at"/> and closes on its own hues. <paramref name="squash"/> lays it on the deck.</summary>
        internal void IwaPrismRing(Vector2 at, float r, float size, int n, float hue, float life, float squash)
        {
            float turn = Random.Range(0f, 360f);
            IwaDraw("IwakudakiPrism", IwaContact + 4, life, null, (rib, t) =>
            {
                float u = t / life, open = KMath.Apply(Ease.OutExpo, u);
                IwaPrisms(rib, at, r * (0.35f + 0.65f * open), size * (u < 0.12f ? u / 0.12f : 1f - KMath.Apply(Ease.InQuad, (u - 0.12f) / 0.88f)), turn + 40f * open, n, hue + 0.2f * u, 1f, squash);
            });
        }

        /// <summary>A guard holds: the near half of the ring alone breaks off it, and the chips drop straight down. No light but the iron's.</summary>
        internal void IwakudakiGuarded(Vector2 at, Vector2 dir, float power)
        {
            dir = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right;
            float seed = Random.value * 50f, back = KMath.Ang(-dir);
            const float life = 0.24f;
            IwaDraw("IwakudakiGuarded", IwaContact, life, null, (rib, t) =>
            {
                float u = t / life, open = KMath.Apply(Ease.OutExpo, u), thick = 0.13f * power * (1f - KMath.Apply(Ease.InQuad, u));
                for (int i = 0; i < 3 && thick > 0.008f; i++)
                {
                    float a = back + 52f * (i - 1);
                    Vector2 d = KMath.Dir(a), n = new(-d.y, d.x), m = at + d * (0.2f + 0.3f * open) * power + new Vector2(0f, -0.35f * u * u), h = n * (0.19f * power * (1f - 0.4f * u));
                    _iwaRim[0] = m + h; _iwaRim[1] = m + h * 0.7f + d * thick; _iwaRim[2] = m - h * 0.74f + d * thick * 1.1f; _iwaRim[3] = m - h;
                    IwaFace(rib, _iwaRim, 4, IwaInk, 0.014f);
                    IwaFace(rib, _iwaRim, 4, d.y > 0.2f ? IwaBasalt.lit : IwaBasalt.face);
                }
                float flash = 1f - t / 0.05f;
                if (flash > 0f)
                {
                    Vector2 n = new Vector2(-dir.y, dir.x) * (0.44f * power), w = dir * (0.07f * power * flash);
                    IwaQuad(rib, at - n, at + w, at + n, at - w, IwaBright(IwaHot, 1f + 1.8f * IwaFlash * flash));
                }
            });
            IwaStones(at, Vector2.down + dir * -0.4f, 50f, 3, 1.2f, 0.05f, IwaNear + 2, null);
            IwaDustDome(new Vector2(at.x + dir.x * 0.3f, -0.05f), 0.5f * power, 0.12f, 0.36f, dir.x >= 0f ? 0.6f : -0.6f, null);
        }

        // =========================================================================================== the anvil

        /// <summary>
        /// His parry: he is the anvil. Where the blow stops, ahead of the haft and clear of him, stands a hexagon of stone; it cracks through with light in the cracks and its
        /// pieces drop, all in eight frames. Dust is shaken off him from <paramref name="body"/> (his back, his rear elbow) and falls straight down behind him. A perfect one is
        /// larger and breaks the deck round his heels.
        /// </summary>
        internal void IwakudakiParry(Vector2 at, Vector2 toward, bool perfect, Vector2 feet, Vector2[] body)
        {
            float size = perfect ? 0.32f : 0.24f, life = perfect ? 0.15f : 0.133f, seed = Random.value * 50f, way = toward.x >= 0f ? 1f : -1f;
            // before his chest and under his eyes, whatever the two weapons made of the place
            Vector2 stone = new(feet.x + way * Mathf.Clamp((at.x - feet.x) * way + 0.2f, 0.84f, 1.15f), feet.y + Mathf.Clamp(at.y - feet.y, 1f, 1.28f));
            IwaDraw("IwakudakiAnvil", IwaContact + 2, life, null, (rib, t) =>
            {
                float u = t / life, open = KMath.Smooth01(u / 0.5f), drop = Mathf.Max(0f, u - 0.35f);
                IwaTablet(rib, stone, size * Mathf.Lerp(0.8f, 1f, KMath.Apply(Ease.OutExpo, u * 5f)), 8f * way, 0.03f + 0.3f * open, 2.8f * drop * drop, 1f - KMath.Apply(Ease.InQuad, Mathf.Clamp01((u - 0.55f) / 0.45f)),
                    0.35f * (1f - Mathf.Clamp01(u / 0.14f)), 1f - 2.4f * u, seed);
            });
            int n = body?.Length ?? 0;
            if (n > 0) body = (Vector2[])body.Clone();          // the caller's own are for the next parry
            if (n > 0)
                IwaDraw("IwakudakiShaken", IwaBack + 8, 0.55f, null, (rib, t) =>
                {
                    for (int pass = 0; pass < 2; pass++)
                        for (int i = 0; i < n * 3; i++)
                        {
                            // each place lets go of three crumbs, one after another
                            float s = t - 0.02f * (i / n) - 0.03f * Hash(i, seed), floor = feet.y - 0.03f;
                            if (s <= 0f) continue;
                            Vector2 p = body[i % n] + new Vector2(0.42f * (Hash(i + 7, seed) - 0.5f), 0.02f - 0.35f * s - 3.6f * s * s);
                            float r = (0.018f + 0.022f * Hash(i + 3, seed)) * (1f - Mathf.Clamp01(s / 0.5f)) * (perfect ? 1.2f : 1f);
                            if (r < 0.006f || p.y < floor) continue;
                            if (pass == 0) IwaLobe(rib, p, r, floor, IwaDustDeep);
                            else IwaLobe(rib, p + new Vector2(0f, r * 0.12f), r * 0.78f, floor, IwaDust);
                        }
                });
            float dir = toward.x >= 0f ? 1f : -1f;
            feet.y = 0f;
            IwaDustDome(feet + new Vector2(0f, -0.05f), perfect ? 0.95f : 0.55f, perfect ? 0.2f : 0.12f, 0.46f, 0f, null);
            if (!perfect) return;
            IwaDeckWeb(feet + new Vector2(-dir * 0.2f, -0.06f), 0.95f, 7, 0.8f, null, 0.075f);
            IwaRow(feet + new Vector2(-dir * 0.3f, -0.03f), -dir, 0.55f, 0.24f, 2, 0.02f, null);
            IwaRow(feet + new Vector2(dir * 0.3f, -0.03f), dir, 0.55f, 0.24f, 2, 0.02f, null);
            IwaPrismRing(stone, 0.5f, 0.05f, 10, Random.value, 0.3f, 1f);
        }

        /// <summary>Anvil Guard goes up: the deck gives under his rear heel, and grit runs off the iron at <paramref name="at"/>.</summary>
        internal void IwakudakiSign(Vector2 at, Vector2 feet, float dir, IwaAir air)
        {
            IwaStones(at, Vector2.down, 40f, 2, 0.4f, 0.028f, Order - 30, air);
            IwaRow(new Vector2(feet.x - dir * 0.25f, -0.03f), -dir, 0.35f, 0.13f, 2, 0.02f, air);
            IwaDustDome(new Vector2(feet.x - dir * 0.3f, -0.05f), 0.35f, 0.1f, 0.34f, -0.5f * dir, air);
        }

        // =========================================================================================== his feet

        /// <summary>A footfall: a low roll of dust, and from a heavy one (<paramref name="weight"/> 0 to 1) a pebble that jumps and a crack.</summary>
        internal void IwakudakiStep(Vector2 at, float weight)
        {
            at.y = -0.03f;
            IwaDustDome(at, 0.2f + 0.45f * weight, 0.07f + 0.1f * weight, 0.3f + 0.14f * weight, 0f, null, IwaNear);
            if (weight < 0.55f) return;
            IwaDeckWeb(at, 0.2f + 0.4f * weight, 5, 0.45f, null, 0.045f);
            IwaRow(at, Random.value < 0.5f ? 1f : -1f, 0.3f, 0.09f + 0.07f * weight, 2, 0.02f, null);
        }

        /// <summary>One frame of a dash (<paramref name="frame"/> from 0) at <paramref name="feet"/>: he ploughs, and the deck stands up in a bow before him.</summary>
        internal void IwakudakiPlough(int frame, Vector2 feet, float dir, IwaAir air)
        {
            if (frame % 2 != 0) return;
            feet.y = 0f;
            float seed = Random.value * 50f, size = 0.23f + 0.1f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(frame / 16f));
            IwaDraw("IwakudakiPlough", IwaNear, 0.4f, air, (rib, t) =>
            {
                float u = t / 0.4f, k = IwaLeft(air);
                // two plates to a furrow, the far one a little behind and thrown the other way
                IwaFlap(rib, feet + new Vector2(dir * 0.95f, 0.05f), dir, size * 0.85f * k, Mathf.Clamp01(u * 1.05f - 0.05f), seed + 1f);
                IwaFlap(rib, feet + new Vector2(dir * 1.05f, -0.08f), dir, size * k, u, seed);
            });
            IwaDraw("IwakudakiFurrow", IwaFloor, 0.5f, air, (rib, t) => IwaFissure(rib, feet + new Vector2(dir * 0.9f, -0.07f), dir > 0f ? 180f : 0f, 0.7f, 0.09f, 1f, (1f - KMath.Apply(Ease.InQuad, t / 0.5f)) * IwaLeft(air), 0.5f - 1.9f * t, seed));
            if (frame % 4 == 0) IwaDustDome(feet + new Vector2(-dir * 0.25f, -0.05f), 0.48f, 0.16f, 0.42f, -0.8f * dir, air, IwaNear + 4);
            if (frame == 0) IwaDustDome(feet + new Vector2(-dir * 0.1f, -0.05f), 0.9f, 0.24f, 0.5f, -0.7f * dir, air);
        }

        /// <summary>The crack that runs along the deck from a smash, riding <paramref name="follow"/>: it is open and bright at its head, plates tip off its sides, and it closes behind.</summary>
        internal void IwakudakiFissure(Transform follow, float dir)
        {
            if (follow == null) return;
            float from = follow.position.x, x = from, gone = -1f, seed = Random.value * 50f, plate = from;
            IwaDraw("IwakudakiFissure", IwaFloor + 6, 4f, null, (rib, t) =>
            {
                if (follow != null) x = follow.position.x;
                else if (gone < 0f) gone = t;
                float shut = gone < 0f ? 0f : Mathf.Clamp01((t - gone) / 0.45f), len = Mathf.Abs(x - from);
                if (shut >= 1f || len < 0.08f) return;
                float tail = Mathf.Clamp01(1f - 1.7f / len);
                IwaFissure(rib, new Vector2(from, -0.06f), dir > 0f ? 0f : 180f, len * 1.08f, 0.12f, 1f, 1f - shut, 1f - 0.8f * shut, seed, tail);
            });
            IwaDraw("IwakudakiFissurePlates", IwaNear, 4f, null, (rib, t) =>
            {
                // no shape of its own: each stride of the crack it passes sets a pair of plates and a little dust going
                if (follow == null || Mathf.Abs(follow.position.x - plate) < 0.3f) return;
                plate = follow.position.x;
                IwaRow(new Vector2(plate, -0.03f), dir, 0.34f, 0.17f, 2, 0.02f, null);
                IwaDustDome(new Vector2(plate - dir * 0.1f, -0.05f), 0.32f, 0.11f, 0.32f, -0.6f * dir, null, IwaNear + 4);
            });
        }
    }
}
