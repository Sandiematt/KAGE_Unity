using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>Corrupted Rem's phase III domain: opens over Hollow Point when he calls it, and closes when he falls.</summary>
    public static class AbyssalEclipse
    {
        internal static readonly Dictionary<Fighter, AbyssalEclipseScene> Scenes = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Scenes.Clear();

        static AbyssalEclipseScene Scene(Fighter boss) =>
            boss != null && Scenes.TryGetValue(boss, out var s) && s.Live ? s : null;

        public static void Open(Fighter boss, bool atOnce = false)
        {
            if (boss == null || !boss.PresentsCombat || IsOpen(boss)) return;
            Close(boss, true);
            using var voice = Vfx.As(false);
            var runner = ArtScene.Prepare(AbyssalEclipseScene.Id, boss.opponent != null ? boss.opponent : boss, boss);
            if (runner == null) return;
            Scenes[boss].Start(runner, atOnce);
        }

        public static void Close(Fighter boss, bool atOnce = false)
        {
            if (boss != null && Scenes.TryGetValue(boss, out var s)) s.Stop(atOnce);
        }

        public static bool IsOpen(Fighter boss) => Scene(boss) != null;
        public static void Flare(Fighter boss, float strength, int frames) => Scene(boss)?.Flare(strength, frames);
        public static void Crack(Fighter boss) => Scene(boss)?.Crack();
        public static void Ripple(Fighter boss, float x, float strength) => Scene(boss)?.Ripple(x, strength);
        /// <summary>Tenfold Eclipse: the fire round the eclipse shrinks to a thin violet hair, and every eye opens to watch Kage.</summary>
        public static void Dim(Fighter boss, bool on) => Scene(boss)?.Dim(on);
        /// <summary>Every watching eye in the dark shuts and opens once together.</summary>
        public static void Blink(Fighter boss) => Scene(boss)?.Blink();
    }

    /// <summary>
    /// The Abyssal Eclipse domain, laid out in halves of the screen height as <see cref="TakashiDomainScene"/> is.
    /// Colours stay strictly within <see cref="CorruptedRemPartSet"/> (never pale lavender-white #F1DEFF, magenta #FF4FD8 or ivory #FAF6F3).
    /// </summary>
    public sealed partial class AbyssalEclipseScene : ArtScene
    {
        internal const string Id = "rem.abyssalEclipse";
        public override string WeaponId => Id;
        protected override float OpenSeconds => .01f;
        protected override float CloseSeconds => 2.2f;
        internal bool Live => _runner != null && !Closing && _runner.gameObject.activeSelf;

        const float High = .56f, Radius = .37f, Tau = 2f * Mathf.PI;
        const float ShatterEnd = .74f;
        static readonly Vector2 Sun = new(0f, High);

        // CorruptedRemPartSet palette + calm bruised-violet band tones (>= #3A1D5C behind the fighters).
        static readonly Color Abyss = CorruptedRemPartSet.Abyss;
        static readonly Color Indigo = CorruptedRemPartSet.Indigo;
        static readonly Color Necrotic = CorruptedRemPartSet.Necrotic;
        static readonly Color Amethyst = CorruptedRemPartSet.Amethyst;
        static readonly Color Orchid = CorruptedRemPartSet.Orchid;
        static readonly Color VoidTop = KMath.Hex("#140724");
        static readonly Color BandTop = KMath.Hex("#3C1E60");
        static readonly Color BandMid = KMath.Hex("#4B2578");
        static readonly Color BandLow = KMath.Hex("#5B2E8F");
        static readonly Color MirrorMid = KMath.Hex("#200B38");
        static readonly Color MirrorEdge = KMath.Hex("#4C227C");

        readonly Ribbon[] _cracks = new Ribbon[3];
        readonly Ribbon[] _far = new Ribbon[3];
        readonly Ribbon[] _near = new Ribbon[2];
        Ribbon _sky, _band, _eyes, _sun, _ash, _sea, _ripples, _break;
        Transform _screen, _void;
        Runner _runner;
        MeshOwner _meshes;
        bool _instant, _primed, _dimOn;
        bool _dirtySun, _dirtySea, _dirtyEyes, _dirtyAsh;
        bool _kageAir, _foeAir;
        float _dim, _flare, _flareUntil, _cracked = -10f, _blinkAt = -10f;
        float _left, _right, _wide, _scale, _ground, _lastWide;
        int _tick;

        internal void Start(Runner runner, bool atOnce)
        {
            (_runner, _instant) = (runner, atOnce);
            (_left, _right) = (Kage.Pos.x, Foe.Pos.x);
            (_kageAir, _foeAir) = (Kage.Pos.y > .15f, Foe.Pos.y > .15f);
            Ripple(_left, .55f);
            Ripple(_right, .95f);
            runner.Open();
        }

        internal void Stop(bool now)
        {
            if (_runner != null) _runner.Close(now);
        }

        internal void Flare(float strength, int frames)
        {
            float scale = GameFeel.reduceFlash ? .32f : 1f;
            _flare = Mathf.Max(_flare, Mathf.Clamp01(strength) * scale);
            float dur = Mathf.Max(frames / 60f, GameFeel.reduceFlash ? .16f : .04f);
            _flareUntil = Mathf.Max(_flareUntil, Age + dur);
            _dirtySun = true;
        }

        internal void Crack()
        {
            _cracked = Age;
            _dirtySun = true;
        }

        internal void Dim(bool on)
        {
            if (_dimOn == on) return;
            _dimOn = on;
            _dirtySun = _dirtySea = _dirtyEyes = true;
        }

        internal void Blink()
        {
            _blinkAt = Age;
            _dirtyEyes = true;
        }

        protected override void Last()
        {
            _dimOn = false;
            _cracked = Age;
            _dirtySun = _dirtySea = _dirtyEyes = true;
        }

        sealed class Lease : MonoBehaviour
        {
            [System.NonSerialized] public AbyssalEclipseScene owner;
            void OnDestroy()
            {
                if (owner != null && !ReferenceEquals(owner.Foe, null) &&
                    AbyssalEclipse.Scenes.TryGetValue(owner.Foe, out var s) && s == owner)
                    AbyssalEclipse.Scenes.Remove(owner.Foe);
            }
        }

        Ribbon Sheet(string name, int order, Transform parent = null)
        {
            var r = new Ribbon(name, parent != null ? parent : _void, MeshKit.Alpha, order);
            _meshes.meshes.Add(r.mesh);
            return r;
        }

        protected override void Build()
        {
            _meshes = Root.gameObject.AddComponent<MeshOwner>();
            _screen = Layer("Abyssal Eclipse", 0f);
            _void = new GameObject("Void").transform;
            _void.SetParent(_screen, false);

            _sky = Sheet("Bruised Void", -988);
            for (int i = 0; i < _cracks.Length; i++) _cracks[i] = Sheet("Sky Cracks", -986 + i);
            for (int i = 0; i < _far.Length; i++) _far[i] = Sheet("Far Monoliths", -983 + i);
            _eyes = Sheet("Watchers", -980);
            _band = Sheet("Calm Horizon", -978);
            for (int i = 0; i < _near.Length; i++) _near[i] = Sheet("Near Monoliths", -976 + i);
            _sun = Sheet("Eclipse", -970);
            _ash = Sheet("Ash", -966);
            _sea = Sheet("Mirror", -960);
            _ripples = Sheet("Ripples", -958);
            _break = Sheet("Shatter", -950, _screen);

            PaintSky();
            InitEyes();
            Root.gameObject.AddComponent<Lease>().owner = this;
            AbyssalEclipse.Scenes[Foe] = this;
        }

        protected override void Frame(float open, float dt)
        {
            if (Foe == null || Kage == null) { Stop(true); return; }
            if (View.height <= 0f) return;

            _scale = View.height * .5f;
            _wide = View.width / View.height;
            _ground = -View.center.y / _scale;
            _screen.localPosition = View.center;
            _screen.localScale = new Vector3(_scale, _scale, 1f);

            float time = _instant || Closing ? 2f : Age;
            bool visible = time >= .09f;
            if (_void.gameObject.activeSelf != visible) _void.gameObject.SetActive(visible);
            bool shattering = time < ShatterEnd;
            _break.renderer.enabled = shattering;
            if (shattering) Shatter(time);
            if (!visible) return;

            if (Closing) Fade(_void, Mathf.SmoothStep(0f, 1f, open * 1.24f));

            float dimBefore = _dim;
            _dim = Mathf.MoveTowards(_dim, _dimOn ? 1f : 0f, dt * (_dimOn ? 3.2f : 1.8f));
            if (Mathf.Abs(_dim - dimBefore) > .001f) _dirtySun = _dirtySea = _dirtyEyes = true;
            if (Age > _flareUntil) _flare = Mathf.MoveTowards(_flare, 0f, dt * (GameFeel.reduceFlash ? 2.5f : 5f));

            // Keep the calm violet band locked from the deck (y = 0) up to 2.6 m above it, whatever the zoom.
            float bandScale = 2.6f / Mathf.Max(.2f, _scale);
            _band.renderer.transform.localPosition = new Vector3(0f, _ground, 0f);
            _band.renderer.transform.localScale = new Vector3(1f, bandScale, 1f);

            // Anchor mirror & ripples to the exact deck every frame so camera motion never jitters the floor line.
            _sea.renderer.transform.localPosition = new Vector3(0f, _ground, 0f);
            _ripples.renderer.transform.localPosition = new Vector3(0f, _ground, 0f);

            // Concentric sky cracks turn slowly against one another.
            for (int i = 0; i < _cracks.Length; i++)
                _cracks[i].renderer.transform.localRotation = Quaternion.Euler(0f, 0f, Age * (i % 2 == 0 ? 1f : -1f) * (1.5f + i * .85f));

            // Monoliths drift in slow parallax.
            float slip = View.center.x / _scale;
            for (int i = 0; i < _far.Length; i++)
            {
                float bob = .018f * Mathf.Sin(Age * (.22f + .06f * i) + i * 2.1f);
                float drift = .015f * Mathf.Sin(Age * (.14f + .04f * i) + i * 1.3f);
                _far[i].renderer.transform.localPosition = new Vector3(-slip * (.025f + .018f * i) + drift, _ground * .08f + bob, 0f);
            }
            for (int i = 0; i < _near.Length; i++)
            {
                float bob = .026f * Mathf.Sin(Age * (.28f + .07f * i) + 1.4f + i * 2.7f);
                _near[i].renderer.transform.localPosition = new Vector3(-slip * (.082f + .035f * i), _ground * .16f + bob, 0f);
            }

            if (Mathf.Abs(_wide - _lastWide) > .02f) { _lastWide = _wide; _dirtySea = true; }

            // Stagger dynamic mesh redraws across frames; keep ripples every frame for silky 60 FPS feedback.
            bool first = !_primed;
            _primed = true;
            bool blinking = Age - _blinkAt < .30f;

            if (first || _dirtySun || (_tick & 1) == 0) { Eclipse(); _dirtySun = false; }
            if (first || _dirtySea || (_tick & 1) == 1) { Mirror(); _dirtySea = false; }
            if (first || _dirtyEyes || blinking || (_tick & 1) == 0) { Eyes(slip); _dirtyEyes = false; }
            if (first || _dirtyAsh || (_tick & 3) == 3) { Ash(slip); _dirtyAsh = false; }
            Ripples();
            _tick++;
        }

        Vector2 Sees(Vector2 world) => new((world.x - Root.position.x - View.center.x) / _scale, (world.y - Root.position.y - View.center.y) / _scale);

        static float H(int i, float seed = 7f) => Vfx.Hash(i, seed);
        static Vector2 Dir(float a) => new(Mathf.Cos(a), Mathf.Sin(a));
        static Vector2 Side(Vector2 d) => new(-d.y, d.x);

        static void Line(Ribbon r, Vector2 a, Vector2 b, float w, Color c, float end = 1f)
        {
            Vector2 delta = b - a;
            if (delta.sqrMagnitude < 1e-8f) return;
            Vector2 n = Side(delta.normalized) * (.5f * w);
            r.Break();
            r.Add(a - n, a + n, c, c);
            r.Add(b - n * end, b + n * end, c, c);
        }

        static void Band(Ribbon r, float lo, float hi, Color a, Color b)
        {
            r.Break();
            r.Add(new Vector2(-4.2f, lo), new Vector2(4.2f, lo), a, a);
            r.Add(new Vector2(-4.2f, hi), new Vector2(4.2f, hi), b, b);
        }

        static void Arc(Ribbon r, Vector2 p, float radius, float w, float a, float b, int n, Color c, float squash = 1f)
        {
            r.Break();
            for (int j = 0; j <= n; j++)
            {
                var d = Dir(Mathf.Lerp(a, b, j / (float)n));
                d.y *= squash;
                r.Add(p + d * (radius - w), p + d * radius, c, c);
            }
        }
    }
}
