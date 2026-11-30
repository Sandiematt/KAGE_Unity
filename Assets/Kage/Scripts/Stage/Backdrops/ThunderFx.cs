using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// A thunderstorm in a backdrop's sky (the Gate Bridge, SAN-148), always going whatever the fight is doing: every few seconds lightning, either
    /// a forked bolt dropping out of the cloud base behind the far ridge (it flickers, a return stroke, then fades) or sheet lightning flashing
    /// inside the clouds; sometimes a second strike close after the first. Each lights the sky behind the clouds, the clouds' undersides, the
    /// rain and, fainter, the things below that catch it (<see cref="Add"/>, <see cref="Lit"/>, <see cref="Follow"/>); then, after a delay that
    /// grows with distance, the thunder rolls. Cosmetic only: its own clock and a fixed seed; it never touches the fight clock, hitstop, time
    /// scale or camera. Raikon's own sky storm (<see cref="RaikonSkyStorm"/>) plays over it in his fight. <see cref="Tick"/> advances it (Update
    /// calls it; tests and edit-mode renders call it directly).
    /// </summary>
    public sealed class ThunderFx : MonoBehaviour
    {
        /// <summary>The share of its range either side of the middle that a strike of its own never lands in (the fight is there).</summary>
        public const float ClearMiddle = 0.42f;

        /// <summary>The seconds from one strike to the next, unless a second strike follows close.</summary>
        public const float GapMin = 2.4f, GapMax = 5.5f;

        sealed class Bolt { public Transform t; public MeshRenderer core, glow; }

        readonly List<Bolt> _bolts = new();
        readonly List<(MeshRenderer r, float strength)> _targets = new();
        readonly List<Action<float>> _lit = new();
        readonly List<(FlashFx f, float amp)> _follow = new();
        readonly List<float> _rumbles = new();
        Bolt _active;
        MeshRenderer _sheet;
        float _t, _next, _age = 99f, _amp;
        float _xMin, _xMax, _topY, _footMin, _footMax;
        uint _seed;
        static MaterialPropertyBlock _mpb;
        KageAudio _audio;

        /// <summary>True for a storm painted outside play (the campaign card's view of the location): its thunder is never heard.</summary>
        public bool Silent { get; set; }

        /// <summary>How bright the sky is lit now, 0..1.</summary>
        public float Level { get; private set; }

        /// <summary>How bright the bolt on show is now, 0..1 (0 when the strike is sheet lightning).</summary>
        public float BoltLevel { get; private set; }

        /// <summary>How many strikes have started, and how many of them were forked bolts.</summary>
        public int Strikes { get; private set; }
        public int Bolts { get; private set; }

        /// <summary>How many claps of thunder have rolled (in play each one is heard).</summary>
        public int Rumbles { get; private set; }

        /// <summary>Where the bolt on show stands (layer-local x), or NaN.</summary>
        public float BoltX => _active != null && BoltLevel > 0f ? _active.t.localPosition.x : float.NaN;

        /// <summary>
        /// A storm whose bolts drop in <paramref name="layer"/> from the cloud base at <paramref name="cloudBaseY"/> to feet between
        /// <paramref name="footMin"/> and <paramref name="footMax"/> (hidden behind what stands in front), anywhere from <paramref name="xMin"/> to
        /// <paramref name="xMax"/> (layer-local), at sorting <paramref name="order"/> (their glow in the cloud just under it).
        /// </summary>
        public static ThunderFx Make(Transform layer, float xMin, float xMax, float cloudBaseY, float footMin, float footMax, Color core, Color glow, int order, int seed)
        {
            var go = new GameObject("Thunder");
            go.transform.SetParent(layer, false);
            var fx = go.AddComponent<ThunderFx>();
            fx._seed = (uint)(seed * 2654435761u + 3u);
            (fx._xMin, fx._xMax, fx._topY, fx._footMin, fx._footMax) = (xMin, xMax, cloudBaseY, footMin, footMax);
            for (int k = 0; k < 4; k++)
            {
                var (c, g) = BoltMeshes(fx, cloudBaseY - (footMin + footMax) * 0.5f, core, glow, k);
                var t = new GameObject("Bolt" + k).transform;
                t.SetParent(go.transform, false);
                var b = new Bolt
                {
                    t = t,
                    glow = MeshKit.MakeRenderer("Glow", t, g, MeshKit.Additive, order - 1),
                    core = MeshKit.MakeRenderer("Core", t, c, MeshKit.Alpha, order),
                };
                t.gameObject.SetActive(false);
                fx._bolts.Add(b);
            }
            // the cloud base lit from inside where the strike is: a bolt's top, or sheet lightning on its own
            fx._sheet = MeshKit.MakeRenderer("CloudGlow", go.transform, MeshKit.Disc(Vector2.zero, 1f, glow.WithA(0.75f), glow.WithA(0f), 32, 2.8f, 0.8f), MeshKit.Additive, order - 2);
            fx._next = fx.Rand(0.6f, 1.6f);
            fx.Apply();
            return fx;
        }

        /// <summary>Adds a renderer the strikes light: its alpha is the sky's <see cref="Level"/> times <paramref name="strength"/>.</summary>
        public void Add(MeshRenderer r, float strength)
        {
            if (r == null) return;
            _targets.Add((r, strength));
            Apply();
        }

        /// <summary>Calls <paramref name="lit"/> with the sky's <see cref="Level"/> every step (the rain and splashes catch the light).</summary>
        public void Lit(Action<float> lit) { if (lit != null) _lit.Add(lit); }

        /// <summary>Sets off <paramref name="f"/>'s flash at <paramref name="amp"/> of each strike's strength (puddles, a wet parapet).</summary>
        public void Follow(FlashFx f, float amp) { if (f != null) _follow.Add((f, amp)); }

        /// <summary>
        /// Strikes now (the review renders and tests ask for one): a forked bolt at <paramref name="x01"/> (0..1 across its range; NaN for anywhere),
        /// or sheet lightning in the clouds when <paramref name="bolt"/> is false, at <paramref name="amp"/> of full strength.
        /// </summary>
        public void Strike(bool bolt = true, float x01 = float.NaN, float amp = 1f)
        {
            Strikes++;
            _age = 0f;
            _next = Mathf.Max(_next, _t + 0.5f);      // the storm's own next strike never lands on top of this one
            _amp = Mathf.Clamp01(amp);
            if (_active != null) _active.t.gameObject.SetActive(false);
            _active = null;
            if (float.IsNaN(x01))
            {
                // off to either side of the middle, where the fight is: a far strike must never read as one on the fighters
                float u = Rand(0f, 0.5f - ClearMiddle * 0.5f);
                x01 = Rand(0f, 1f) < 0.5f ? u : 1f - u;
            }
            float x = Mathf.Lerp(_xMin, _xMax, Mathf.Clamp01(x01));
            _sheet.transform.localPosition = new Vector3(x, _topY + 0.15f, 0f);
            _sheet.transform.localScale = Vector3.one * (bolt ? 1f : Rand(1.1f, 1.6f));
            if (bolt)
            {
                Bolts++;
                _active = _bolts[(int)(Rand(0f, 1f) * _bolts.Count) % _bolts.Count];
                float foot = Rand(_footMin, _footMax);
                float len = _topY - (_footMin + _footMax) * 0.5f;
                _active.t.localPosition = new Vector3(x, _topY, 0f);
                _active.t.localScale = new Vector3(Rand(0f, 1f) < 0.5f ? -1f : 1f, (_topY - foot) / len, 1f);
                _active.t.gameObject.SetActive(true);
            }
            foreach (var (f, a) in _follow) f.Trigger(a * _amp);
            _rumbles.Add(Rand(0.5f, 1.2f) + (1f - _amp) * 1.2f);      // fainter, further: the thunder comes later
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            _t += dt;
            _age += dt;
            if (_t >= _next)
            {
                bool bolt = Rand(0f, 1f) < 0.65f;
                Strike(bolt, float.NaN, bolt ? Rand(0.7f, 1f) : Rand(0.45f, 0.8f));
                _next = _t + (Rand(0f, 1f) < 0.25f ? Rand(0.5f, 1.1f) : Rand(GapMin, GapMax));      // storms strike in clusters
            }
            for (int i = _rumbles.Count - 1; i >= 0; i--)
            {
                _rumbles[i] -= dt;
                if (_rumbles[i] > 0f) continue;
                _rumbles.RemoveAt(i);
                Rumbles++;
                if (Application.isPlaying && !Silent)
                {
                    if (_audio == null) _audio = FindAnyObjectByType<KageAudio>();
                    if (_audio != null) _audio.Play("amb_thunder_distant", SfxKind.Thunder, 0.5f + 0.5f * _amp);     // intensity: the storm's amplitude
                }
            }
            BoltLevel = _active != null ? BoltEnvelope(_age) * _amp : 0f;
            Level = Mathf.Clamp01(SkyEnvelope(_age) * _amp);
            if (_active != null && BoltLevel <= 0f && _age > 0.5f) { _active.t.gameObject.SetActive(false); _active = null; }
            Apply();
        }

        /// <summary>A bolt: on, a flicker off, the return stroke, then it fades (seconds since the strike).</summary>
        public static float BoltEnvelope(float age) =>
            age < 0f ? 0f : age < 0.05f ? 1f : age < 0.09f ? 0.15f : age < 0.16f ? 0.95f : Mathf.Max(0f, 0.95f * (1f - (age - 0.16f) / 0.24f));

        /// <summary>The sky lit by a strike: up at once, the flicker, then a slower fade than the bolt's.</summary>
        public static float SkyEnvelope(float age) =>
            age < 0f ? 0f : age < 0.05f ? 1f : age < 0.09f ? 0.4f : age < 0.16f ? 0.9f : Mathf.Max(0f, 0.9f * (1f - (age - 0.16f) / 0.6f));

        void Apply()
        {
            _mpb ??= new MaterialPropertyBlock();
            foreach (var (r, s) in _targets) Set(r, Mathf.Clamp01(Level * s));
            if (_active != null)
            {
                Set(_active.core, BoltLevel);
                Set(_active.glow, BoltLevel);
            }
            Set(_sheet, Level);
            foreach (var l in _lit) l(Level);
        }

        static void Set(MeshRenderer r, float a)
        {
            if (r == null) return;
            r.GetPropertyBlock(_mpb);
            _mpb.SetColor("_Color", new Color(1f, 1f, 1f, a));
            r.SetPropertyBlock(_mpb);
        }

        /// <summary>
        /// A forked bolt <paramref name="length"/> long hanging down from the origin: a jagged main channel that wanders as it falls, two or three
        /// branches forking off it and thinning out; a thin hot core and a wide soft glow.
        /// </summary>
        static (Mesh core, Mesh glow) BoltMeshes(ThunderFx fx, float length, Color core, Color glow, int k)
        {
            var cores = new List<(Vector2[], Color)>();
            var glows = new List<(Vector2[], Color)>();
            var main = new List<Vector2> { Vector2.zero };
            int segs = 18;
            float drift = fx.Rand(-0.4f, 0.4f);
            for (int i = 1; i <= segs; i++)
            {
                var prev = main[i - 1];
                main.Add(new Vector2(prev.x + drift / segs + fx.Rand(-0.2f, 0.2f), -length * i / segs + fx.Rand(-0.05f, 0.05f)));
            }
            void Channel(List<Vector2> pts, float w0, float w1, float alpha)
            {
                for (int i = 0; i < pts.Count - 1; i++)
                {
                    float w = Mathf.Lerp(w0, w1, i / (float)(pts.Count - 1));
                    cores.Add((Silhouettes.Line(pts[i], pts[i + 1], w), core.WithA(core.a * alpha)));
                    glows.Add((Silhouettes.Line(pts[i], pts[i + 1], w * 6f), glow.WithA(glow.a * alpha * 0.35f)));
                }
            }
            Channel(main, 0.022f, 0.014f, 1f);
            int forks = 2 + (k % 2);
            for (int f = 0; f < forks; f++)
            {
                int at = 2 + (int)(fx.Rand(0f, 1f) * (segs - 6));
                float side = (f % 2 == 0 ? 1f : -1f) * fx.Rand(0.5f, 1f);
                var br = new List<Vector2> { main[at] };
                int n = 4 + (int)(fx.Rand(0f, 1f) * 4f);
                for (int i = 1; i <= n; i++)
                {
                    var prev = br[i - 1];
                    br.Add(new Vector2(prev.x + side * fx.Rand(0.06f, 0.16f), prev.y - fx.Rand(0.07f, 0.15f)));
                }
                Channel(br, 0.012f, 0.005f, 0.75f);
            }
            return (MeshKit.PolyMulti(cores, Vector2.zero, "BoltCore" + k), MeshKit.PolyMulti(glows, Vector2.zero, "BoltGlow" + k));
        }

        float Rand(float lo, float hi)
        {
            _seed ^= _seed << 13; _seed ^= _seed >> 17; _seed ^= _seed << 5;
            return Mathf.Lerp(lo, hi, (_seed & 0xFFFFFF) / (float)0x1000000);
        }
    }
}
