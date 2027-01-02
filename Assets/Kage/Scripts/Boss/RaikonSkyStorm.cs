using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The thunderstorm in the backdrop of Raikon's fight (docs/raikon-ascendant-vfx.md, "Thunder pass"), one level per boss phase:
    /// <list type="bullet">
    /// <item><b>A storm bank</b> hanging across the top of the sky, fixed to the view like the sky (in front of the moon and the painted clouds, behind
    /// the far city): three strips of inked clouds (<see cref="StormClouds"/>, modelled in Tripo) of different size and depth, drifting past each other on the stage's wind. Thicker and lower each phase.
    /// Until their picture is imported it is the two flat ragged ribbons it was.</item>
    /// <item><b>Sheet lightning</b>: a flash has no shape of its own: it stands behind and inside the clouds near it, their rims catch first and it eats its way in, hard-edged.</item>
    /// <item><b>Far bolts</b> forking down out of the bank behind the far city (its blocks and pagodas stand black against them).</item>
    /// <item>From phase 2, <b>crawlers</b>: a bolt running sideways along the bank's underside.</item>
    /// <item>From phase 3, <b>near strikes</b> on the roofs behind the arena (their ridges hide the foot) that light the whole backdrop.</item>
    /// </list>
    /// Phase 1 has the bank alone, dark and still: his first form has no lightning. Phase 2 rolls in (1.8–3.6 s), phase 3 breaks over the rooftops (0.8–1.9 s), the Final
    /// Overload is the storm at its height (0.45–1.1 s). A phase shift sets off a burst of three. It never touches the fight's own layers, never
    /// flashes the fighters, never shakes the camera more than a nudge, and draws nothing headless (no <see cref="Vfx"/>).
    /// </summary>
    [DefaultExecutionOrder(260)]
    public sealed class RaikonSkyStorm : MonoBehaviour
    {
        /// <summary>Sorting orders among the Gate Bridge's layers (SAN-148, <see cref="GateBridgeBackdrop"/>): the bank over the sky and the far
        /// weather's low cloud (kept under -2978); far bolts over the bank, behind the far ridge and fortress (-2900); near strikes over the gorge (-2700),
        /// behind the bridge's parapet and gates (-1150), which hide their foot.</summary>
        public const int OrderBankBack = -2978, OrderBank = -2977, OrderFar = -2950, OrderNear = -2606;

        const int Columns = 84;
        /// <summary>A bolt far off in the haze: paler than the sky behind it, with no white core.</summary>
        static readonly Color FarBody = new(1f, 0.5f, 0.45f, 1f), FarInk = new(0.3f, 0.03f, 0.09f, 1f);

        static readonly float[] ThicknessOf = { 0.55f, 0.85f, 1.15f, 1.35f }, CloudsOf = { 0.72f, 0.92f, 1.1f, 1.25f };
        static readonly Vector2[] IntervalOf = { new(3.5f, 7f), new(1.8f, 3.6f), new(0.8f, 1.9f), new(0.45f, 1.1f) };
        static readonly float[] SheetShareOf = { 0.55f, 0.35f, 0.2f, 0.15f };

        Fighter _f;
        Camera _cam;
        int _level;
        int _burst;
        float _next = 1.2f, _t;
        GameObject _root;
        Ribbon _bank;
        StormClouds _back, _front;
        float _thick = -1f;
        struct Flash { public float x, age, life, amp, rx; }
        readonly List<Flash> _flashes = new();

        /// <summary>The storm's level (0..3).</summary>
        public int Level => _level;

        /// <summary>The seconds between storm events at a level (min, max): shorter each phase, so strikes come more often (SAN-148).</summary>
        public static Vector2 IntervalAt(int level) => IntervalOf[Mathf.Clamp(level, 0, IntervalOf.Length - 1)];

        /// <summary>The backdrop storm of <paramref name="f"/>'s fight at the level of boss phase <paramref name="phase"/>; a level up sets off a burst.</summary>
        public static RaikonSkyStorm Attach(Fighter f, int phase)
        {
            if (f == null) return null;
            var s = f.GetComponent<RaikonSkyStorm>();
            if (s == null) s = f.gameObject.AddComponent<RaikonSkyStorm>();
            s._f = f;
            int lv = Mathf.Clamp(phase, 0, 3);
            if (lv > s._level) { s._burst = 3; s._next = 0.15f; }
            s._level = lv;
            return s;
        }

        void Build(Vfx v)
        {
            if (_bank != null && _bank.mesh != null) MeshKit.DestroySafe(_bank.mesh);
            _root = new GameObject("RaikonSkyStorm");
            _root.transform.SetParent(v.transform, false);
            _back?.Free(); _front?.Free();
            (_back, _front, _bank) = (null, null, null);
            var art = StormCloudArt.Load();
            if (art == null) { _bank = new Ribbon("StormBank", _root.transform, MeshKit.Alpha, OrderBank); return; }
            // the great heads far off, a shelf before them, and torn dark ones nearest, fastest and lowest at the sides
            _back = new StormClouds(art, "StormBank", _root.transform, OrderBankBack,
                new StormClouds.Strip { near = 0f, hang = 1.25f, step = 1.95f, width = 3.5f, drift = 0.45f, parallax = 0.07f, seed = 11 },
                new StormClouds.Strip { near = 0.5f, hang = 0.95f, step = 1.7f, width = 2.7f, drift = 0.8f, parallax = 0.1f, seed = 23 }) { Lit = Lit };
            _front = new StormClouds(art, "StormBankFront", _root.transform, OrderBank,
                new StormClouds.Strip { near = 1f, hang = 0.62f, step = 1.45f, width = 2.05f, drift = 1.45f, parallax = 0.14f, seed = 37 }) { Lit = Lit };
        }

        void LateUpdate() => Draw(Time.deltaTime);

        void Draw(float dt)
        {
            var v = Vfx.I;
            if (_f == null || v == null) return;
            using var voice = Vfx.As(_f);
            if (_root == null) Build(v);
            _t += dt;
            if (_cam == null || !_cam.isActiveAndEnabled) _cam = Vfx.ViewCam(_f);
            var view = Vfx.ViewRect(_cam);
            // storm events, from Storm Blade on
            if (_level > 0 && dt > 0f && (_next -= dt) <= 0f)
            {
                if (_burst > 0) { _burst--; _next = Random.Range(0.12f, 0.25f); FarBolt(v, view, true); }
                else { _next = Random.Range(IntervalOf[_level].x, IntervalOf[_level].y); Event(v, view); }
            }

            for (int i = _flashes.Count - 1; i >= 0; i--)
            {
                var f = _flashes[i];
                f.age += dt;
                if (f.age >= f.life) _flashes.RemoveAt(i);
                else _flashes[i] = f;
            }
            if (_back != null) { Clouds(view, dt); return; }
            _bank.Begin();
            Bank(view, 0);
            Bank(view, 1);
            _bank.End();
        }

        /// <summary>The bank as clouds: it rolls down to a phase's thickness over a second or two, and drifts by the wind that blows everything else (<see cref="StageWind"/>), faster in a gust.</summary>
        void Clouds(Rect view, float dt)
        {
            _thick = _thick < 0f ? CloudsOf[_level] : Mathf.MoveTowards(_thick, CloudsOf[_level], dt * 0.4f);
            float force = StageWind.Force(view.center.x), speed = (0.1f + 0.16f * _level) * (0.4f + 1.2f * force);
            foreach (var c in Sets)
            {
                (c.MoonX, c.MoonHalf) = (view.center.x, 0.31f * view.width);
                c.Hang(dt, view.xMin, view.xMax, view.yMax, _thick, speed, force, view.center.x);
            }
        }

        StormClouds[] _sets;
        StormClouds[] Sets => _sets != null && _sets[0] == _back ? _sets : _sets = new[] { _back, _front };

        /// <summary>How far the bank hangs down at <paramref name="x"/>, metres: the clouds that hang there now, or the ribbons.</summary>
        float Depth(Rect view, float x)
        {
            if (_back == null) return Mathf.Max(Hang(view, x, 0), Hang(view, x, 1));
            float deep = Mathf.Max(_back.Depth(x, view.yMax), _front.Depth(x, view.yMax));
            return Mathf.Max(deep, 0.12f);          // through a gap a bolt comes from above the view
        }

        /// <summary>
        /// One layer of the bank: hanging lobes of unlike size with a hard ragged edge, drifting with the wind. The nearer one (1) is darker and moves faster. Both draw back from the blood moon in the
        /// middle, even in the Overload. A flash stands behind the nearer layer: it lights the farther one from its ragged edge up, and the nearer one hangs black against it.
        /// </summary>
        void Bank(Rect view, int layer)
        {
            float level = _level / 3f, w = view.width * 1.04f;
            Color far = Color.Lerp(new Color(0.19f, 0.08f, 0.16f), new Color(0.33f, 0.05f, 0.13f), level), near = Color.Lerp(new Color(0.12f, 0.05f, 0.11f), new Color(0.18f, 0.03f, 0.09f), level);
            Color body = layer == 0 ? far : near, light = Color.Lerp(body, new Color(0.95f, 0.18f, 0.24f), 0.8f);
            _bank.Break();
            for (int i = 0; i <= Columns; i++)
            {
                float s = i / (float)Columns - 0.5f, x = view.center.x + s * w;
                _bank.Add(new Vector2(x, view.yMax + 0.3f), new Vector2(x, view.yMax - Hang(view, x, layer)), body, body);
            }
            if (_flashes.Count == 0 || layer > 0) return;
            _bank.Break();
            for (int i = 0; i <= Columns; i++)
            {
                float s = i / (float)Columns - 0.5f, x = view.center.x + s * w, lit = Lit(x);
                if (lit < 0.04f) { _bank.Break(); continue; }
                float hang = Hang(view, x, layer), y = view.yMax - hang;
                _bank.Add(new Vector2(x, y + hang * Mathf.Min(1f, 1.3f * lit) * (0.75f + 0.25f * Mathf.Abs(Mathf.Sin(s * 90f + _t)))), new Vector2(x, y), light, light);
            }
        }

        /// <summary>How far a layer of the bank hangs down from the top of the view at <paramref name="x"/>, metres.</summary>
        float Hang(Rect view, float x, int layer)
        {
            float off = x - view.center.x, wave = (off + view.center.x * 0.12f + _t * (0.05f + 0.06f * _level) * (layer == 0 ? 0.6f : 1f) + layer * 37f) * (layer == 0 ? 0.9f : 1.25f);
            float lobes = 0.5f * Mathf.Sqrt(Mathf.Abs(Mathf.Sin(wave))) + 0.24f * Mathf.Abs(Mathf.Sin(wave * 2.7f + 1.3f)) + 0.12f * Mathf.Abs(Mathf.Sin(wave * 6.1f + 0.4f));
            float hang = ThicknessOf[_level] * (layer == 0 ? 1f : 0.72f) * (0.12f + lobes * (0.55f + 0.75f * Mathf.PerlinNoise(wave * 0.35f, layer * 5f + 0.5f)));
            return hang * (1f - 0.72f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Abs(off) / (0.31f * view.width))));
        }

        /// <summary>Where a bolt leaves the bank at <paramref name="x"/>: just inside its lower edge.</summary>
        Vector2 Edge(Rect view, float x) => new(x, view.yMax - Depth(view, x) + 0.08f);

        /// <summary>How strongly the flashes light the bank at <paramref name="x"/>, 0 to 1.</summary>
        float Lit(float x)
        {
            float sum = 0f;
            foreach (var f in _flashes)
            {
                float near = 1f - Mathf.Abs(x - f.x) / f.rx;
                if (near > 0f) sum += near * f.amp * Vfx.StrokeEnvelope(f.age / f.life);
            }
            return Mathf.Clamp01(sum);
        }

        void AddFlash(float x, float amp, float life, float rx = 2.2f) => _flashes.Add(new Flash { x = x, age = 0f, life = life, amp = amp, rx = rx });

        /// <summary>The kinds of storm event (<see cref="Play"/>).</summary>
        public enum StormEvent { Sheet, FarBolt, Crawler, NearStrike }

        /// <summary>
        /// Plays one storm event now at <paramref name="viewX"/> (-0.5..0.5 of the view's width from its centre), whatever the level allows: the review
        /// screenshots ask for each. Nothing without a <see cref="Vfx"/>.
        /// </summary>
        public void Play(StormEvent e, float viewX = 0.2f)
        {
            var v = Vfx.I;
            if (v == null) return;
            if (_root == null) Build(v);
            var view = Vfx.ViewRect(Vfx.ViewCam(_f));
            float x = view.center.x + viewX * view.width;
            switch (e)
            {
                case StormEvent.Sheet: AddFlash(x, 0.8f, 0.5f, 2.4f); break;
                case StormEvent.FarBolt: FarBolt(v, view, false, x); break;
                case StormEvent.Crawler: Crawler(v, view, x); break;
                default: NearStrike(v, view, x); break;
            }
        }

        void Event(Vfx v, Rect view)
        {
            float roll = Random.value;
            float x = Random.Range(view.xMin + 0.6f, view.xMax - 0.6f);
            if (roll < SheetShareOf[_level]) { AddFlash(x, Random.Range(0.45f, 0.85f), 0.5f, Random.Range(1.6f, 2.8f)); return; }
            if (_level >= 2 && roll > 0.8f) { NearStrike(v, view, x); return; }
            if (_level >= 1 && roll > 0.68f) { Crawler(v, view, x); return; }
            FarBolt(v, view, false, x);
        }

        /// <summary>A bolt forking down out of the bank behind the far city, the bank lit over it.</summary>
        void FarBolt(Vfx v, Rect view, bool big, float x = float.NaN)
        {
            if (float.IsNaN(x)) x = Random.Range(view.xMin + 0.6f, view.xMax - 0.6f);
            var top = Edge(view, x + Random.Range(-0.3f, 0.3f));
            var foot = new Vector2(x + Random.Range(-0.9f, 0.9f), Random.Range(0.35f, 1.3f));
            float k = big ? 1.4f : 1f;
            v.Stroke(top, foot, (0.018f + 0.004f * _level) * k, 1 + _level, OrderFar, FarBody, FarInk, core: false);
            AddFlash(top.x, k, 0.45f);
        }

        /// <summary>A bolt running sideways along the bank's underside.</summary>
        void Crawler(Vfx v, Rect view, float x)
        {
            float len = Random.Range(1.6f, 3f);
            Vector2 a = Edge(view, x - len), b = Edge(view, x + len);
            if (Random.value < 0.5f) (a, b) = (b, a);
            v.Stroke(a, b, 0.018f, 3, OrderFar, FarBody, FarInk, core: false);
            AddFlash(x, 0.7f, 0.4f, len * 1.1f);
        }

        /// <summary>A strike on the roofs behind the arena: their ridges hide its foot; the whole backdrop lights up; a nudge of the camera.</summary>
        void NearStrike(Vfx v, Rect view, float x)
        {
            var top = Edge(view, x + Random.Range(-0.2f, 0.2f));
            var foot = new Vector2(x + Random.Range(-0.5f, 0.5f), Random.Range(0.15f, 0.45f));
            v.Stroke(top, foot, 0.042f, 4, OrderNear);
            v.BackdropFlash(0.12f + 0.03f * _level, 0.3f);
            AddFlash(x, 1.2f, 0.45f, 3f);
            GameFeel.Shake(0.04f);
        }

        void OnDestroy()
        {
            _back?.Free(); _front?.Free();
            if (_root != null) MeshKit.DestroySafe(_root);
            if (_bank != null && _bank.mesh != null) MeshKit.DestroySafe(_bank.mesh);
        }
    }
}
