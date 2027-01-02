using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// A storm cloud that gathers over a point before lightning falls out of it: every bolt from the sky in Raikon's fight comes from one
    /// (docs/raikon-ascendant-vfx.md, "The storm, drawn to match him"). It is the strike's anticipation (craft §2), and it is drawn like the clouds painted behind the bridge: flat dark streaks
    /// with hard ragged edges, long and pointed at both ends, five of them lying over each other.
    /// <list type="bullet">
    /// <item><b>Gather</b>: the streaks run in from both sides, one after the other, and swell into one cloud just inside the top of the view. A crimson light under it grows towards the strike, brightest where
    /// the bolt will leave; from power 1 a vein of lightning shows inside it now and then, faster as the strike nears.</item>
    /// <item><b>Strike</b> (<see cref="Strike"/>): the light runs up the underside round the bolt's root, white-hot in the middle, on the beats of the stroke. The rest of the cloud stays dark.</item>
    /// <item><b>Dissipation</b>: the streaks draw out to thin lines, one after the other, and are gone. It never fades to grey.</item>
    /// </list>
    /// One mesh, one draw call. It follows a transform's x while it gathers (a sky bolt's mark that tracks Kage) and stops when it strikes; one that is never struck goes on its own.
    /// </summary>
    [DefaultExecutionOrder(240)]
    public sealed class ThunderCloud : MonoBehaviour
    {
        static readonly List<ThunderCloud> Live = new();

        /// <summary>Sorting order: behind the fighters (1000..1700) and the strokes that fall behind them, in front of the backdrop and its floor.</summary>
        public const int OrderBody = 601;
        const int Columns = 26;

        /// <summary>One streak: its middle and half its length in shares of the cloud's width, its foot and height in shares of the cloud's height, and when it comes (0..1).</summary>
        readonly struct Streak
        {
            public readonly float x, half, foot, high, late;
            public readonly bool front;
            public Streak(float x, float half, float foot, float high, float late, bool front) => (this.x, this.half, this.foot, this.high, this.late, this.front) = (x, half, foot, high, late, front);
        }

        // From the back to the front. The bolts leave the last two.
        static readonly Streak[] Streaks =
        {
            new(-0.2f, 0.4f, 0.42f, 0.55f, 0.25f, false), new(0.25f, 0.34f, 0.34f, 0.44f, 0.4f, false), new(-0.42f, 0.42f, 0.24f, 0.16f, 0.1f, false),
            new(0.03f, 0.6f, 0.06f, 0.5f, 0f, true), new(0.2f, 0.46f, -0.05f, 0.17f, 0.3f, true),
        };

        Ribbon _body;
        Transform _follow;
        Fighter _owner;
        float _x, _w, _t, _form, _linger = 0.9f, _struckAt = -1f, _least = float.MinValue, _aim, _seed;
        float _veinAt, _veinLeft, _veinFrom, _veinTo;
        int _power;
        bool _melt;
        float _mirror = 1f;
        readonly float[] _top = new float[Columns + 1], _low = new float[Columns + 1], _at = new float[Columns + 1], _light = new float[Columns + 1];

        /// <summary>True once lightning has left it.</summary>
        public bool Struck => _struckAt >= 0f;
        /// <summary>World x of its centre.</summary>
        public float X => _x;
        /// <summary>World y of its base, where its bolts start.</summary>
        public float BaseY { get; private set; }
        /// <summary>Its power (the boss phase it was gathered in, 0..3).</summary>
        public int Power => _power;

        /// <summary>
        /// Gathers a cloud over <paramref name="x"/>, <paramref name="width"/> metres wide, ready to strike after <paramref name="form"/> seconds, no lower than <paramref name="least"/>.
        /// Null with no <see cref="Vfx"/> (headless).
        /// </summary>
        public static ThunderCloud Gather(float x, float width, float form, int power, Transform follow = null, Fighter owner = null, float linger = 0.9f, float least = float.MinValue)
        {
            var v = Vfx.I;
            if (v == null) return null;
            var go = new GameObject("ThunderCloud");
            go.transform.SetParent(v.transform, false);
            var c = go.AddComponent<ThunderCloud>();
            c._least = least;
            c.Init(x, width, form, power, follow, owner, linger);
            return c;
        }

        /// <summary>The nearest cloud within <paramref name="within"/> metres of <paramref name="x"/> that has not struck yet, or null.</summary>
        public static ThunderCloud Near(float x, float within = 1.8f)
        {
            ThunderCloud best = null;
            float bd = within;
            foreach (var c in Live)
            {
                if (c == null || c.Struck) continue;
                float d = Mathf.Abs(c._x - x);
                if (d <= bd) { bd = d; best = c; }
            }
            return best;
        }

        /// <summary>
        /// The cloud over <paramref name="x"/> that is waiting to strike, or a new one that forms in <paramref name="form"/> seconds; it strikes and returns
        /// the point under it a bolt towards <paramref name="x"/> starts from. Without a <see cref="Vfx"/>: a point 7.5 m up.
        /// </summary>
        public static Vector2 StrikeOver(float x, float groundY, int power, Fighter owner = null, float width = 2.2f, float form = 0.06f, bool playSfx = true)
        {
            var c = Near(x);
            if (c == null) c = Gather(x, width, form, power, null, owner, 0.7f);
            if (playSfx) PlayStrikeSfx(owner, power, new Vector2(x, groundY));
            return c != null ? c.Strike(x) : new Vector2(x, groundY + 7.5f);
        }

        /// <summary>
        /// The bolt's own thunder (the layered <c>boss_raikon_thunder_strike</c>: leader sizzle, crack, boom, rolling tail), louder and a little
        /// lower with the storm's power. Callers with their own bespoke bolt clip pass <c>playSfx: false</c> to <see cref="StrikeOver"/>.
        /// </summary>
        internal static void PlayStrikeSfx(Fighter owner, int power, Vector2 at, string key = "boss_raikon_thunder_strike")
        {
            var audio = owner != null && owner.CombatAudio != null ? owner.CombatAudio : KageGame.I != null ? KageGame.I.Audio : null;
            int p = Mathf.Clamp(power, 0, 3);
            // Overload has its own low register and five cracks spaced to match StormFall.
            float pitch = key == "boss_raikon_overload" ? 1f : 1.04f - 0.04f * p;
            audio?.PlayAt(at, key, intensity: 0.68f + 0.10f * p, pitch: pitch);
        }

        void Init(float x, float width, float form, int power, Transform follow, Fighter owner, float linger)
        {
            _x = _aim = x; _w = Mathf.Max(1f, width); _form = Mathf.Max(0.05f, form); _power = Mathf.Clamp(power, 0, 3);
            _follow = follow; _owner = owner; _linger = Mathf.Max(0.2f, linger);
            using var voice = owner != null ? Vfx.As(owner) : Vfx.Same();
            _seed = Random.Range(0f, 100f);
            _mirror = Random.value < 0.5f ? -1f : 1f;
            _body = new Ribbon("CloudBody", transform, MeshKit.Alpha, OrderBody);
            BaseY = Mathf.Max(_least, Vfx.CloudBaseY(Vfx.ViewCam(_owner)));
            Live.Add(this);
            Draw(0f);
        }

        /// <summary>Lightning leaves the cloud: its flash, and the start of its dissipation. Returns the point under it a bolt towards <paramref name="towardX"/> starts from.</summary>
        public Vector2 Strike(float towardX)
        {
            Vector2 root = BoltTop(towardX);
            if (!Struck)
            {
                if (_t < _form) _t = _form;            // struck early (a cloud made on the strike's own frame): it is whole when it flashes
                _struckAt = _t;
                _aim = root.x;
                Draw(0f);
            }
            return root;
        }

        /// <summary>A point on the cloud's base towards <paramref name="towardX"/>.</summary>
        public Vector2 BoltTop(float towardX) => new(Mathf.Clamp(towardX, _x - _w * 0.35f, _x + _w * 0.35f) + Random.Range(-0.12f, 0.12f), BaseY + 0.05f);

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            using var voice = Vfx.As(_owner);
            _t += dt;
            if (!Struck && _t > _form + 0.6f) { _struckAt = _t; _melt = true; }      // never struck: it tears apart, with no flash
            if (Struck && _t - _struckAt >= _linger) { Destroy(gameObject); return; }
            Draw(dt);
        }

        /// <summary>The cloud's light after the strike, on the beats of <see cref="Vfx.Stroke"/>.</summary>
        static float Beat(float frame) => frame < 3f ? 1f : frame < 5f ? 0.5f : frame < 8f ? 0.85f : frame < 12f ? 0.3f * (12f - frame) / 4f : 0f;

        void Draw(float dt)
        {
            if (!Struck)
            {
                if (_follow != null) _x = _follow.position.x;
                _aim = _x;
            }
            BaseY = Mathf.Max(_least, Vfx.CloudBaseY(Vfx.ViewCam(_owner)));
            float u = Mathf.Clamp01(_t / _form);                                                // gathering 0..1
            float gone = Struck ? Mathf.Clamp01((_t - _struckAt) / _linger) : 0f;               // going 0..1
            float tall = Mathf.Min(0.95f, 0.42f + 0.07f * _power + 0.08f * _w);
            float charge = Struck ? 0f : 0.12f + 0.6f * u * u, strike = Struck && !_melt ? Beat((_t - _struckAt) * 60f) : 0f;
            int step = Mathf.FloorToInt(_t / Vfx.RestrikeSeconds);

            _body.Begin();
            for (int k = 0; k < Streaks.Length; k++)
            {
                var s = Streaks[k];
                float come = KMath.Apply(Ease.OutCubic, Mathf.Clamp01((u - s.late * 0.55f) / (1f - s.late * 0.55f))), go = Mathf.Clamp01((gone - 0.15f - 0.3f * (1f - s.late)) / 0.5f);
                float swell = come * (1f - go), side = _mirror * Mathf.Sign(s.x);
                if (swell <= 0.01f) continue;
                float middle = _x + _mirror * s.x * _w + side * (1f - come) * 1.3f + 0.04f * Mathf.Sin(_t * 1.3f + k * 2.1f) + side * go * 0.5f;
                float half = s.half * _w * (0.55f + 0.45f * come) * (1f + 0.3f * go), foot = BaseY + 0.06f + tall * s.foot, high = tall * s.high * swell;
                for (int i = 0; i <= Columns; i++)
                {
                    float at = i / (Columns * 0.5f) - 1f, body = Mathf.Max(0f, 1f - at * at);
                    // the crest rolls in a few unlike lumps, the foot hangs in torn rags
                    float roll = 0.62f + 0.38f * Mathf.Sqrt(Mathf.Abs(Mathf.Sin(at * (2.3f + 0.5f * k) + k * 1.7f + _seed))) - 0.14f * Mathf.PerlinNoise(at * 5f + _seed, k);
                    float rag = 0.25f + 0.9f * Mathf.PerlinNoise(at * 4.5f + _seed * 2f, k + 3.7f) * (0.55f + 0.45f * Vfx.Hash(i + k * 41, _seed));
                    _at[i] = middle + at * half;
                    _top[i] = foot + high * Mathf.Pow(body, 0.75f) * roll;
                    _low[i] = foot - Mathf.Min(high * 0.5f, 0.17f) * Mathf.Pow(body, 0.6f) * rag;
                    float near = Mathf.Abs(_at[i] - _aim);
                    _light[i] = !s.front ? 0f : body * swell * (0.7f + 0.6f * Vfx.Hash(i / 2 + step * 7 + k * 13, _seed)) *
                        Mathf.Max(charge * (0.4f + 0.75f * Mathf.Clamp01(1f - near / (0.45f * _w))), strike * Mathf.Clamp01(1.15f - near / (0.5f + 0.14f * _w)));
                }
                Band(0f, 0f, 1f, 0f, Vfx.CloudDark, 0.016f);
                Band(s.front ? 0.5f : 0.3f, 0f, 1f, -0.02f, s.front ? Vfx.CloudBody : Color.Lerp(Vfx.CloudBody, Vfx.CloudLit, 0.45f), 0f);
                if (!s.front) continue;
                // the light stands in the underside, hard-edged: deep red, crimson over it where it is strong, white-hot at the bolt's root
                Glow(0.6f, Color.Lerp(Vfx.CloudBody, Vfx.Crimson, 0.55f), 0.03f);
                Glow(0.36f, Vfx.Crimson, 0.2f);
                if (strike > 0f) Glow(0.2f, Vfx.HotWhite, 0.5f);
                if (k == 3) Vein(dt, u);
            }
            _body.End();
        }

        // A flat layer between two shares of the cloud's height, moved by metres. It breaks off where the cloud is torn.
        void Band(float from, float fromBy, float to, float toBy, Color c, float grow)
        {
            _body.Break();
            for (int i = 0; i <= Columns; i++)
            {
                float tall = _top[i] - _low[i], edge = Mathf.Min(grow, tall * 0.4f), a = _low[i] + tall * from + fromBy - edge, b = _low[i] + tall * to + toBy + edge;
                if (b < a) { _body.Break(); continue; }
                _body.Add(new Vector2(_at[i], b), new Vector2(_at[i], a), c, c);
            }
        }

        // The light along the underside: as high as it is strong, only where it is stronger than "least".
        void Glow(float high, Color c, float least)
        {
            _body.Break();
            for (int i = 0; i <= Columns; i++)
            {
                float tall = _top[i] - _low[i], lit = Mathf.Clamp01((_light[i] - least) / (1f - least));
                if (tall < 0.03f || lit <= 0.02f) { _body.Break(); continue; }
                float a = _low[i] + 0.012f, b = a + Mathf.Min(tall * 0.85f, tall * high * lit + 0.02f);
                _body.Add(new Vector2(_at[i], b), new Vector2(_at[i], a), c, c);
            }
        }

        // Lightning inside the cloud, 3 frames at a time.
        void Vein(float dt, float u)
        {
            if (Struck || _power < 1 || u < 0.25f) return;
            _veinAt -= dt;
            _veinLeft -= dt;
            if (_veinAt <= 0f && dt > 0f)
            {
                _veinAt = Mathf.Lerp(0.32f, 0.1f, u) * Random.Range(0.7f, 1.3f);
                _veinLeft = 0.05f;
                float from = Random.Range(0.18f, 0.6f);
                (_veinFrom, _veinTo) = (from, from + Random.Range(0.16f, 0.26f));
            }
            if (_veinLeft <= 0f) return;
            int a = Mathf.RoundToInt(_veinFrom * Columns), b = Mathf.RoundToInt(_veinTo * Columns), step = Mathf.FloorToInt(_t / Vfx.RestrikeSeconds);
            for (int layer = 0; layer < 2; layer++)
            {
                _body.Break();
                for (int i = a; i <= b; i++)
                {
                    float tall = _top[i] - _low[i];
                    if (tall < 0.1f) { _body.Break(); continue; }
                    float y = Mathf.Lerp(_low[i], _top[i], 0.3f + 0.38f * Vfx.Hash(i + step * 17, _seed)), half = (layer == 0 ? 0.026f : 0.01f) * Mathf.Sin((i - a + 0.5f) / (b - a + 1f) * Mathf.PI);
                    _body.Add(new Vector2(_at[i], y + half), new Vector2(_at[i], y - half), layer == 0 ? Vfx.Crimson : Vfx.HotWhite, layer == 0 ? Vfx.Crimson : Vfx.HotWhite);
                }
            }
        }

        void OnDestroy()
        {
            Live.Remove(this);
            if (_body != null) MeshKit.DestroySafe(_body.mesh);
        }
    }
}
