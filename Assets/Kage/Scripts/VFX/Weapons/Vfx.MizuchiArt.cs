using UnityEngine;
using static Kage.MizuchiWater;

namespace Kage
{
    /// <summary>
    /// The water of <see cref="WaterDragonArt"/> along the deck: it runs in from both sides to the foot of the spear, stands there with waves rolling toward it, and is thrown out again by
    /// the crash.
    /// </summary>
    internal sealed class MizuchiFlood
    {
        internal float x, floor, now, crashed = -1f, left = -1f, drains = .8f;

        internal void Crash(float at) => (x, crashed) = (at, now);
        /// <summary>It drains in this many seconds, from what there still is of it.</summary>
        internal void Leave(float seconds)
        {
            if (left >= 0f && seconds >= drains) return;
            left = now - (1f - Share) * seconds;
            drains = seconds;
        }
        internal float Share => left < 0f ? 1f : 1f - Mathf.Clamp01((now - left) / drains);

        /// <summary>It lies on the deck <paramref name="half"/> metres to either side; <paramref name="front"/>: the thin sheet over the fighters' feet, else the waves behind them.</summary>
        internal void Draw(Ribbon rib, float half, bool front)
        {
            float share = Share, came = OutExpo(now / 0.42f), from = Mathf.Lerp(half, 0f, came);
            if (share <= 0f) return;
            float since = crashed < 0f ? -1f : now - crashed, out_ = since < 0f ? 0f : 4.4f * (1f - Mathf.Exp(-3.4f * since));
            for (int pass = 0; pass < 2; pass++)
                for (int side = -1; side <= 1; side += 2)
                {
                    const int n = 64;
                    Mirror = side;
                    Begin();
                    for (int i = 0; i <= n; i++)
                    {
                        // from the far end to the foot of the spear, so the foam's crest leans inward
                        float q = i / (float)n, d = Mathf.Lerp(half, from, q), edge = Ramp(0f, 0.7f, d - from), wave = Claw(-d * 1.05f - now * 1.7f + side * 0.21f);
                        float h = front ? 0.030f + 0.030f * Claw(-d * 1.3f - now * 1.9f + 0.4f) : 0.05f + 0.23f * wave * Ramp(0f, 1.6f, d) * (0.6f + 0.4f * Mathf.Sin(d * 2.1f + side)) + 0.10f * (1f - came) * (1f - edge);
                        h *= share * Mathf.Max(0.12f, edge);
                        // the crash leaves a bare ring that fills again
                        if (since >= 0f) h *= 0.25f + 0.75f * Ramp(-0.5f, 0.6f, d - out_ + 5f * Mathf.Max(0f, since - 0.5f));
                        Put(new Vector2(x * side + d, floor + (front ? -0.015f : 0.01f)), front ? h * 0.6f : 0.05f * share, front ? 0.05f * share : h, front ? 0f : 0.12f * wave);
                    }
                    Flow(rib, front ? Look.Lip : Look.Dull, pass == 0, 0.010f, now * 9f);
                }
            Mirror = 1f;
        }
    }

    /// <summary>Two threads of water that wind up the shaft of the drawn spear, faster and thicker as the pressure grows.</summary>
    internal sealed class MizuchiPressure
    {
        internal Fighter kage;
        internal float power, now, turned;
        internal bool over;

        internal void Draw(Ribbon rib, bool near)
        {
            if (power <= 0.02f) return;
            Vector2 a = kage.SeenWeapon(-0.75f), b = kage.SeenWeapon(1.02f), way = b - a;
            float length = way.magnitude;
            if (length < 0.4f) return;
            Vector2 d = way / length, n = Perp(d);
            const int m = 70;
            for (int pass = 0; pass < 2; pass++)
                for (int k = 0; k < 2; k++)
                {
                    Begin();
                    for (int i = 0; i <= m; i++)
                    {
                        float q = i / (float)m, reach = Ramp(q - 0.12f, q, power * 1.15f), at = q * length * 7.2f - turned + k * Mathf.PI, depth = Mathf.Cos(at);
                        float r = (0.055f + 0.065f * power) * (0.7f + 0.5f * q), w = (0.016f + 0.022f * power) * reach * Mathf.Min(1f, q * 8f) * Mathf.Min(1f, (1f - q) * 9f);
                        bool shown = depth >= -0.08f == near;
                        Put(a + d * (q * length) + n * (r * Mathf.Sin(at)), shown ? w : 0f, shown ? w : 0f);
                    }
                    Flow(rib, Look.Lip, pass == 0, 0.009f, now * 24f);
                }
        }
    }

    /// <summary>
    /// The dragon of <see cref="WaterDragonArt"/>. It goes a way laid out beforehand: out of the spear, round the foe twice and a half, up, over, and straight down through the deck. The body
    /// follows the way its head went, like a train; near passes lie over the foe and far ones behind it.
    /// </summary>
    internal sealed class MizuchiGreatDragon
    {
        internal const float Long = 9f, Size = 0.29f;
        /// <summary>Half the width of its coils, how high they climb in a turn, how many there are, and the height it dives from.</summary>
        internal const float Round = 0.94f, Climb = 0.84f, Turns = 2.5f, Height = 3.35f;

        const int Most = 520;
        readonly Vector2[] _p = new Vector2[Most];
        readonly float[] _z = new float[Most], _s = new float[Most];           // metres toward the camera, and along the way
        int _n;
        readonly float _m, _floor;
        readonly (float frame, float at)[] _keys;
        readonly MizuchiDrops _drops = new(44);
        float _shed;
        GameObject _root;
        MeshRenderer _head, _rim;
        MaterialPropertyBlock _paint, _dark;

        /// <summary>Seconds since it burst out, in the fight's own time.</summary>
        internal float now, left = -1f;
        internal bool Over { get; private set; }
        internal void Leave() { if (left < 0f) left = now; }

        /// <summary>
        /// From <paramref name="tip"/> to the foe that stands at <paramref name="x"/>, <paramref name="size"/> times a man's. The frames since it burst out: <paramref name="bites"/> as it crosses the foe the first time,
        /// <paramref name="wound"/> at the end of its coils, <paramref name="top"/> over the foe, <paramref name="crash"/> in the deck.
        /// </summary>
        internal MizuchiGreatDragon(Vector2 tip, float x, float floor, float m, float size, float bites, float wound, float top, float crash)
        {
            (_m, _floor) = (m, floor);
            float around = Round * size, high = Height + (size - 1f) * 1.3f, cx = x * m, x0 = tip.x * m, edge = cx - around;
            // out of the point, in a low swing, to the near side of the foe
            Vector2 a = new(x0, tip.y), b = new(Mathf.Lerp(x0, edge, 0.5f), Mathf.Max(floor + 0.30f, tip.y - 0.35f)), c = new(edge - 0.10f, floor + 0.30f), e = new(edge, floor + 0.52f);
            for (int i = 0; i < 40; i++)
            {
                float t = i / 40f, u = 1f - t;
                Lay(a * (u * u * u) + b * (3f * u * u * t) + c * (3f * u * t * t) + e * (t * t * t), 0f);
            }
            float entry = _s[_n - 1], first = 0f;
            const int coil = 200;
            for (int i = 0; i <= coil; i++)
            {
                float k = i / (float)coil * Turns, w = k * 2f * Mathf.PI, r = around * (1f - 0.10f * Mathf.Sin(k * Mathf.PI / Turns));
                Lay(new Vector2(cx - r * Mathf.Cos(w), floor + 0.52f + Climb * k - 0.17f * Mathf.Sin(w)), around * Mathf.Sin(w));
                if (k <= 0.25f) first = _s[_n - 1];
            }
            float coiled = _s[_n - 1], y0 = floor + 0.52f + Climb * Turns;
            for (int i = 1; i <= 24; i++) Lay(new Vector2(cx + around + 0.10f * Mathf.Sin(i / 24f * Mathf.PI), Mathf.Lerp(y0, high, i / 24f)), 0.12f);
            float r1 = around * 0.5f, over = 0f;
            for (int i = 1; i <= 40; i++)
            {
                float w = i / 40f * Mathf.PI;
                Lay(new Vector2(cx + r1 + r1 * Mathf.Cos(w), high + r1 * 1.25f * Mathf.Sin(w)), 0.2f);
                if (i == 22) over = _s[_n - 1];
            }
            float dive = _s[_n - 1], deck = dive + high - floor;
            for (int i = 1; i <= 170; i++) Lay(new Vector2(cx, high - i * 0.1f), 0.3f);
            _keys = new[]
            {
                (0f, 0.35f), (bites - 2f, entry), (bites + 2f, first + 0.2f), (wound, coiled), (top - 6f, over - 0.5f), (top + 2f, over + 0.12f), (crash, deck), (crash + 6f, deck + Long),
            };
        }

        void Lay(Vector2 p, float z)
        {
            if (_n == Most) return;
            (_p[_n], _z[_n]) = (p, z);
            _s[_n] = _n == 0 ? 0f : _s[_n - 1] + Mathf.Sqrt((p - _p[_n - 1]).sqrMagnitude + (z - _z[_n - 1]) * (z - _z[_n - 1]));
            _n++;
        }

        // Metres along the way at a frame, with the corners of the timetable rounded off.
        float Head(float frame)
        {
            float sum = 0f;
            for (int i = -2; i <= 2; i++) sum += At(frame + i * 1.5f);
            return sum / 5f;

            float At(float f)
            {
                if (f <= _keys[0].frame) return _keys[0].at;
                for (int i = 1; i < _keys.Length; i++)
                    if (f < _keys[i].frame) return Mathf.Lerp(_keys[i - 1].at, _keys[i].at, (f - _keys[i - 1].frame) / (_keys[i].frame - _keys[i - 1].frame));
                return _keys[^1].at;
            }
        }

        Vector2 Place(float s, out float z)
        {
            int lo = 0, hi = _n - 1;
            s = Mathf.Clamp(s, 0f, _s[hi]);
            while (hi - lo > 1)
            {
                int mid = (lo + hi) / 2;
                if (_s[mid] <= s) lo = mid; else hi = mid;
            }
            float t = Mathf.InverseLerp(_s[lo], _s[hi], s);
            z = Mathf.Lerp(_z[lo], _z[hi], t);
            return Vector2.Lerp(_p[lo], _p[hi], t);
        }

        float Going => left < 0f ? 0f : Mathf.Clamp01((now - left) / (8f * Frame));

        internal void Body(Ribbon rib, bool far)
        {
            float going = Going, head = Head(now * 60f), tail = Mathf.Max(0f, head - Long), length = head - tail;
            if (going >= 1f || tail >= _s[_n - 1] || length < 0.05f) { Over = going >= 1f || now > 0.5f; return; }
            const int m = 170;
            Color water = far ? Color.Lerp(MizuchiWater.Body, Ink, 0.36f) : MizuchiWater.Body;
            bool live = false;
            Vector2 left0 = default, right0 = default;
            float u0 = 0f;
            Mirror = _m;
            rib.Break();
            for (int i = 0; i <= m; i++)
            {
                float q = i / (float)m, s = tail + length * q;
                Vector2 p = Place(s, out float z), v = Place(s + 0.03f, out _) - Place(s - 0.03f, out _), n = Perp(v.sqrMagnitude > 1e-8f ? v.normalized : Vector2.right);
                float grown = Mathf.Min(1f, length / Long * 1.6f), along = (head - s) / Long;       // 0 at the neck, 1 at the end of its tail
                float r = 1.12f * Size * (0.08f + 0.92f * Mathf.Pow(1f - along, 0.45f)) * Mathf.Lerp(0.55f, 1f, grown) * (1f - 0.16f * Ramp(0.10f, 0f, along)) * (1f - going) * (1f + 0.05f * Mathf.Sin(s * 8f - now * 21f));
                bool on = z < 0f == far && p.y > _floor - 0.04f;
                Vector2 l = p + n * r, g = p - n * r;
                (l.y, g.y) = (Mathf.Max(_floor - 0.03f, l.y), Mathf.Max(_floor - 0.03f, g.y));
                float u = (s - now * 3.4f) * 0.42f / Size;
                Color c = water.WithA(Mathf.Clamp01((1f - along) * 7f));
                if (on && !live)
                {
                    rib.Break();
                    if (i > 0) rib.Add(Out(left0), Out(right0), c, c, u0);
                }
                if (on || live) rib.Add(Out(l), Out(g), c, c, u);
                if (!on && live) rib.Break();
                (live, left0, right0, u0) = (on, l, g, u);
            }
            rib.Break();
            Mirror = 1f;
        }

        /// <summary>What it sheds as it goes by: drops off the outer side of its bends, which fall.</summary>
        internal void Shed(Ribbon rib)
        {
            float head = Head(now * 60f);
            while (_shed < head - 0.3f && left < 0f)
            {
                _shed += 0.26f;
                Vector2 p = Place(_shed, out _), v = (Place(_shed + 0.05f, out _) - p).normalized;
                if (p.y < _floor + 0.1f) continue;
                int i = (int)(_shed * 31f);
                float side = i % 2 == 0 ? 1f : -1f;
                _drops.Throw(p + Perp(v) * (side * Size), v * Pick(i, 2f, 0.6f, 2.4f) + Perp(v) * (side * 1.5f) + Vector2.up * 0.8f, Pick(i, 3f, 0.026f, 0.062f), now + Pick(i, 4f, 0f, 3f) * Frame, Pick(i, 5f, 0.45f, 0.75f));
            }
            Mirror = _m;
            if (Going < 1f) for (int pass = 0; pass < 2; pass++) _drops.Draw(rib, now, _floor, pass == 0);
            Mirror = 1f;
        }

        // ---- the head ----
        static readonly int DeepId = Shader.PropertyToID("_Deep"), WaterId = Shader.PropertyToID("_Water"), FoamId = Shader.PropertyToID("_Foam"), FlowId = Shader.PropertyToID("_Flow");

        internal GameObject Sculpt(Transform parent, Mesh mesh, Material water, Material rim, int order)
        {
            _root = new GameObject("MizuchiGreatDragon");
            _root.transform.SetParent(parent, false);
            _rim = MeshKit.MakeRenderer("Rim", _root.transform, mesh, rim, order);
            _head = MeshKit.MakeRenderer("Head", _root.transform, mesh, water, order + 1);
            (_paint, _dark) = (new MaterialPropertyBlock(), new MaterialPropertyBlock());
            _paint.SetColor(DeepId, Ink);
            _paint.SetColor(WaterId, MizuchiWater.Body);
            _paint.SetColor(FoamId, Foam);
            _dark.SetColor(DeepId, Ink);
            _rim.enabled = _head.enabled = false;
            return _root;
        }

        /// <summary>Puts the head on the end of its body, turned the way it goes, round the foe as well as up and along.</summary>
        internal void Turn(int front, int behind)
        {
            if (_head == null) return;
            float at = Head(now * 60f), going = Going;
            Vector2 p = Place(at, out float z), q = Place(at + 0.12f, out float ahead);
            bool shown = going < 1f && p.y > _floor + 0.05f;
            _head.enabled = _rim.enabled = shown;
            if (!shown) return;
            Vector2 v = (q - p) / 0.12f;
            float toward = (ahead - z) / 0.12f, flat = Mathf.Sqrt(v.x * v.x + toward * toward);
            float pitch = Mathf.Atan2(v.y, flat) * Mathf.Rad2Deg, yaw = flat > 0.12f ? Mathf.Atan2(toward, v.x) * Mathf.Rad2Deg : 0f;
            yaw = yaw < -90f ? yaw - 16f : yaw + 16f;                           // a little to the camera, so there is always a face to see
            Vector2 on = p + v.normalized * (Size * 0.2f);
            _root.transform.SetPositionAndRotation(new Vector3(on.x * _m, on.y, 2f), Quaternion.Euler(0f, _m > 0f ? yaw : 180f - yaw, pitch));
            _root.transform.localScale = Vector3.one * (Size * 4.3f * (0.55f + 0.45f * Ramp(0f, 8f * Frame, now)));
            int order = z > -0.12f ? front : behind;
            (_rim.sortingOrder, _head.sortingOrder) = (order, order + 1);
            _paint.SetVector(FlowId, new Vector4(now * 26f, going * 1.2f, 1f, 0f));
            _dark.SetVector(FlowId, new Vector4(now * 26f, going * 1.2f, 1f, 0.03f));
            _head.SetPropertyBlock(_paint);
            _rim.SetPropertyBlock(_dark);
        }
    }

    /// <summary>Rising Water Dragon in pictures (docs/weapon-vfx/mizuchi.md): flat inked water with weight. It is thrown up, it breaks, it falls.</summary>
    public partial class Vfx
    {
        /// <summary>The water runs in along the deck to <paramref name="x"/>.</summary>
        internal MizuchiFlood MizuchiRunIn(Fighter f, float x, float floor)
        {
            const float Most = 9f;
            var flood = new MizuchiFlood { x = x, floor = floor };
            OwnedByNobody(() =>
            {
                Track("MizuchiFlood", MeshKit.Alpha, BehindBoth(f, 40), Most, (rib, u) => { flood.now = u * Most; flood.Draw(rib, 8.5f, false); return flood.Share > 0f; });
                Track("MizuchiFloodFront", MeshKit.Alpha, MizuchiFront - 4, Most, (rib, u) => { flood.Draw(rib, 8.5f, true); return flood.Share > 0f; });
            });
            return flood;
        }

        /// <summary>The water winds up the shaft; its <see cref="MizuchiPressure.power"/> is the art's to set.</summary>
        internal MizuchiPressure MizuchiWind(Fighter f)
        {
            const float Most = 6f;
            var wind = new MizuchiPressure { kage = f };
            bool Over() => wind.over || f == null || f.rig == null;
            OwnedByNobody(() =>
            {
                Track("MizuchiWindFar", MeshKit.Alpha, BehindBoth(f, 10), Most, (rib, u) => { if (Over()) return false; wind.Draw(rib, false); return true; });
                Track("MizuchiWind", MeshKit.Alpha, MizuchiFront + 1, Most, (rib, u) =>
                {
                    if (Over()) return false;
                    wind.turned += (u * Most - wind.now) * (9f + 22f * wind.power);
                    wind.now = u * Most;
                    wind.Draw(rib, true);
                    return true;
                });
            });
            return wind;
        }

        // The head goes with its body and is taken away as that is over.
        sealed class MizuchiGreatHead : Fx
        {
            internal MizuchiGreatDragon dragon;
            public override void Tick(float u) { if (dragon.Over) t = life; }
        }

        /// <summary>The dragon is let loose. It goes on by itself, on the fight's own time.</summary>
        internal void MizuchiLoose(Fighter f, MizuchiGreatDragon dragon, float floor)
        {
            const float Most = 6f;
            MizuchiLoad();
            if (_mizuchiCurrent == null) return;
            int behind = BehindBoth(f, 60);
            OwnedByNobody(() =>
            {
                Track("MizuchiGreatFar", _mizuchiCurrent, behind, Most, (rib, u) => { dragon.now = u * Most; dragon.Body(rib, true); return !dragon.Over; });
                if (_mizuchiHead != null)
                {
                    var go = dragon.Sculpt(transform, _mizuchiHead, _mizuchiSkin, _mizuchiRim, MizuchiNear + 1);
                    _live.Add(new MizuchiGreatHead { go = go, life = Most, dragon = dragon });
                }
                Track("MizuchiGreatNear", _mizuchiCurrent, MizuchiNear, Most, (rib, u) => { dragon.Body(rib, false); dragon.Turn(MizuchiNear + 1, behind + 1); return !dragon.Over; });
                Track("MizuchiGreatShed", MeshKit.Alpha, MizuchiNear + 3, Most, (rib, u) => { dragon.Shed(rib); return dragon.left < 0f || !dragon.Over; });
            });
        }

        // A pair of talons of water, one to each side: a slender stem that climbs, leans outward and hooks over, foam in teeth along its back, a drop off its point. They sink back into the deck.
        static void MizuchiTalons(Ribbon rib, float x, float floor, float t, float from, float run, float height, float lies, float gone)
        {
            float fall = MizuchiWater.Ramp(lies, gone, t);
            if (t < 0f || fall >= 1f) return;
            const int n = 44;
            float up = OutExpo((t + 1f / 60f) / (9f / 60f)), h = height * up * (1f - fall), out_ = from + run * (1f - Mathf.Exp(-3.6f * t)), hook = 0.21f * h * (1f + 0.35f * fall);
            for (int pass = 0; pass < 2; pass++)
                for (int side = -1; side <= 1; side += 2)
                {
                    Mirror = side;
                    Begin();
                    Vector2 end = default;
                    for (int i = 0; i <= n; i++)
                    {
                        float q = i / (float)n;
                        Vector2 o;
                        if (q < 0.6f)
                        {
                            float z = q / 0.6f;
                            o = new Vector2(h * 0.30f * z * z, h * 0.80f * z);
                        }
                        else
                        {
                            // over in a hook that draws in as it goes round
                            float b = (q - 0.6f) / 0.4f, a = b * Mathf.PI * 1.15f, r = hook * (1f - 0.35f * b);
                            o = new Vector2(h * 0.30f + r * (1f - Mathf.Cos(a)), h * 0.80f + r * 1.05f * Mathf.Sin(a) - 0.10f * h * b * b);
                        }
                        float w = h * (0.125f * Mathf.Pow(1f - q, 0.75f) + 0.012f) * (1f + 0.9f * Ramp(0.22f, 0f, q));
                        float teeth = q is > 0.12f and < 0.93f ? h * 0.065f * Claw(q * 5.2f - t * 3.4f + side * 0.2f) * (1f - fall) : 0f;
                        end = new Vector2(x * side + out_ + o.x, floor + Mathf.Max(0.01f, o.y));
                        Put(end, w * 0.75f + teeth, w, 0.05f * h);
                    }
                    Flow(rib, Look.Lip, pass == 0, 0.014f, t * 22f);
                    MizuchiWater.Drop(rib, end + new Vector2(0f, -0.04f * h), Vector2.down * (1.5f + 2f * fall), 0.032f * h, floor, pass == 0);
                }
            Mirror = 1f;
        }

        /// <summary>
        /// The dragon goes into the deck with the foe: talons of water higher than a man open behind them, walls of foam roll
        /// out before them to both sides, and heavy drops come down after everything else.
        /// </summary>
        internal void MizuchiCrash(Fighter f, Vector2 at, float floor)
        {
            float seed = MizuchiSeed;
            Vector2 foot = new(at.x, floor + 0.06f);
            // three pairs, each lower, further out and nearer to the camera than the last, opening through the hit-stop
            int behind = BehindBoth(f, 25);
            MizuchiShow("MizuchiCrashFar", behind, 1.05f, true, (rib, t) => MizuchiTalons(rib, at.x, floor, t, 0.42f, 0.80f, 2.15f, 24f / 60f, 52f / 60f));
            MizuchiShow("MizuchiCrashMiddle", behind + 2, 1.05f, true, (rib, t) => MizuchiTalons(rib, at.x, floor, t - 2f / 60f, 0.75f, 1.70f, 1.45f, 26f / 60f, 54f / 60f));
            MizuchiShow("MizuchiCrashWalls", MizuchiSplash + 1, 1.15f, true, (rib, t) => MizuchiWaves(rib, at.x, floor, t - 3f / 60f, 0.60f, 3.5f, 0.80f, 30f / 60f, 60f / 60f));
            var rain = new MizuchiDrops(34);
            for (int i = 0; i < 34; i++)
            {
                Vector2 v = KMath.Dir(90f + Pick(i, seed, -52f, 52f)) * Pick(i, seed + 1f, 4.5f, 10.5f);
                rain.Throw(foot + new Vector2(Pick(i, seed + 2f, -0.7f, 0.7f), 0.2f), v, Pick(i, seed + 4f, 0.035f, 0.095f), Pick(i, seed + 5f, 0f, 4f) / 60f, Pick(i, seed + 6f, 0.8f, 1.25f));
            }
            MizuchiShow("MizuchiCrashRain", MizuchiSplash + 4, 1.35f, false, (rib, t) => { for (int pass = 0; pass < 2; pass++) rain.Draw(rib, t, floor, pass == 0); });
            MizuchiShow("MizuchiCrashPool", BehindBoth(f, 20), 1.1f, false, (rib, t) => MizuchiPool(rib, at.x, floor, 1.9f, t / 1.1f));
        }
    }
}
