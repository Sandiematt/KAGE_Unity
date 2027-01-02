using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>The dome belongs to the fight. The art runner only closes it when asked.</summary>
    public static class TakashiDomain
    {
        internal static readonly Dictionary<Fighter, TakashiDomainScene> Scenes = new();

        static TakashiDomainScene Scene(Fighter boss) =>
            boss != null && Scenes.TryGetValue(boss, out var s) && s.Live ? s : null;

        public static void Open(Fighter boss, bool atOnce = false)
        {
            if (boss == null || !boss.PresentsCombat || IsOpen(boss)) return;
            Close(boss, true);
            using var voice = Vfx.As(boss);         // his echo's is a violet one, with a sun that is broken
            var runner = ArtScene.Prepare(TakashiDomainScene.Id, boss.opponent != null ? boss.opponent : boss, boss);
            if (runner == null) return;
            Scenes[boss].Start(runner, atOnce);
        }

        public static void Close(Fighter boss, bool atOnce = false)
        {
            if (boss != null && Scenes.TryGetValue(boss, out var s)) s.Stop(atOnce);
        }

        public static bool IsOpen(Fighter boss) => Scene(boss) != null;
        public static void Flare(Fighter boss, float strength, int frames) => Scene(boss)?.Flare(strength, frames);
        public static void Monochrome(Fighter boss, bool on) => Scene(boss)?.Verdict(on);
        public static void SilenceRing(Fighter boss, float fill) => Scene(boss)?.Ring(fill);
        public static void Crack(Fighter boss) => Scene(boss)?.Crack();
        public static void Ripple(Fighter boss, float x, float strength) => Scene(boss)?.Ripple(x, strength);
        /// <summary>One of the swords that hang in the sky over <paramref name="x"/> lights up and is gone upward: it is one of those that come down (<see cref="TakashiAbilities.SwordRush"/>).</summary>
        public static void Detach(Fighter boss, float x) => Scene(boss)?.Detach(x);
        /// <summary>He has called them: every sword of the sky stands to, point down and bright, until he lets them go.</summary>
        public static void Rally(Fighter boss, bool on) => Scene(boss)?.Rally(on);
    }

    /// <summary>One unit is half the height of the view. Only the mirror and the opening of the dome need the world underneath.</summary>
    public sealed partial class TakashiDomainScene : ArtScene
    {
        internal const string Id = "takashi.silence";
        public override string WeaponId => Id;
        protected override float OpenSeconds => .01f;
        protected override float CloseSeconds => 2.4f;
        internal bool Live => _runner != null && !Closing && _runner.gameObject.activeSelf;

        const float High = .32f, Radius = .42f, Tau = 2 * Mathf.PI;
        static readonly Vector2 Sun = new(0, High);
        static readonly Color Night = KMath.Hex("#05040a"), Gold = KMath.Hex("#ffb82e"), Flame = KMath.Hex("#ff6e1a"),
            Hot = KMath.Hex("#fff6cc"), Smoke = KMath.Hex("#24192a"), Dawn = KMath.Hex("#efc771");
        readonly Ribbon[] _wheels = new Ribbon[4], _far = new Ribbon[5];
        Ribbon _near, _sky, _wind, _sun, _sea, _glass, _mist, _break;
        Transform _screen, _void;
        Runner _runner;
        MeshOwner _meshes;
        bool _mono, _instant;
        float _fill, _strength, _until, _cracked = -10, _hum, _left, _right;
        float _wide, _scale, _ground;
        Color Paint(Color c) => _mono ? new Color(c.grayscale, c.grayscale, c.grayscale, c.a) : c;

        internal void Start(Runner runner, bool atOnce)
        {
            (_runner, _instant) = (runner, atOnce);
            (_left, _right) = (Kage.Pos.x, Foe.Pos.x);
            Ripple(_left, .65f);
            Ripple(_right, 1);
            if (!atOnce) Foe.CombatAudio?.PlayKey("boss_takashi_stage_sky");
            runner.Open();
        }

        internal void Stop(bool now)
        {
            if (now) Restore();
            if (_runner != null) _runner.Close(now);
        }

        internal void Flare(float strength, int frames)
        {
            _strength = Mathf.Clamp01(strength);
            _until = Age + frames / 60f;
        }
        internal void Ring(float fill) => _fill = Mathf.Clamp01(fill);
        internal void Verdict(bool on)
        {
            if (_mono == on) return;
            _mono = on;
            if (on) PrepareInk();
            else Restore();
            Bleach(on);
            PaintSky();
        }
        internal void Crack()
        {
            _cracked = Age;
            Foe.CombatAudio?.PlayKey("boss_takashi_stage_crack");
        }

        protected override void Last()
        {
            Verdict(false);
            Crack();
        }

        sealed class Lease : MonoBehaviour
        {
            [System.NonSerialized] public TakashiDomainScene owner;
            void OnDestroy()
            {
                owner?.Dispose();
                if (owner != null && TakashiDomain.Scenes.TryGetValue(owner.Foe, out var s) && s == owner)
                    TakashiDomain.Scenes.Remove(owner.Foe);
            }
        }

        Ribbon Sheet(string name, int order)
        {
            var r = new Ribbon(name, _void, MeshKit.Alpha, order);
            _meshes.meshes.Add(r.mesh);
            return r;
        }

        protected override void Build()
        {
            _meshes = Root.gameObject.AddComponent<MeshOwner>();
            _screen = Layer("Infinite Silence", 0);
            _void = new GameObject("Echoes").transform;
            _void.SetParent(_screen, false);
            _sky = Sheet("Obsidian", -986);
            _wind = Sheet("Time", -985);
            for (int i = 0; i < _far.Length; i++) _far[i] = Sheet("Far swords", -984);
            _near = Sheet("Near swords", -983);
            HangSwords();
            _glass = Sheet("Memory", -982);
            _mist = Sheet("Last light", -981);
            for (int i = 0; i < 4; i++) _wheels[i] = Sheet("Astrolabe", -980 + i);
            _sun = Sheet("Eclipse", -970);
            _sea = Sheet("Mirror", -960);
            _break = Sheet("Fortress", -950);
            _break.renderer.transform.SetParent(_screen, false);
            PaintSky();
            Root.gameObject.AddComponent<Lease>().owner = this;
            TakashiDomain.Scenes[Foe] = this;
        }

        protected override void Frame(float open, float dt)
        {
            if (Foe == null || Kage == null) { Stop(true); return; }
            if (View.height <= 0) return;
            if (_mono) Ink();
            _scale = View.height * .5f;
            _wide = View.width / View.height;
            _ground = -View.center.y / _scale;
            _screen.localPosition = View.center;
            _screen.localScale = new Vector3(_scale, _scale, 1);
            float time = _instant || Closing ? 2 : Age;
            bool visible = time >= .22f;
            if (_void.gameObject.activeSelf != visible) _void.gameObject.SetActive(visible);
            _break.renderer.enabled = time < 1.16f;
            if (time < 1.16f) Shatter(time);
            if (!visible) return;
            if (Closing) Fade(_void, Mathf.SmoothStep(0, 1, open * 1.24f));
            if (!Closing && _hum <= Age && dt > 0)
            {
                Foe.CombatAudio?.PlayKey("boss_takashi_stage_hum");
                _hum = Age + 1.96f;
            }
            _wind.renderer.transform.localRotation = Quaternion.Euler(0, 0, Age * -1.7f);
            _mist.renderer.transform.localPosition = new Vector2(.086f * Mathf.Sin(Age * .23f) - View.center.x * .03f, _ground + .073f);
            for (int i = 0; i < 4; i++)
                _wheels[i].renderer.transform.localRotation = Quaternion.Euler(0, 0, Age * (i % 2 == 0 ? 1 : -1) * (2.4f + i * 1.1f));
            float slip = View.center.x / _scale;
            // the far ones sink without an end: each sheet is drawn twice, one above the other, and goes back by one as it has sunk by one
            for (int i = 0; i < _far.Length; i++)
                _far[i].renderer.transform.localPosition = new Vector2(-slip * .028f + .022f * Mathf.Sin(Age * (.21f + .05f * i) + i * 2f), _ground * .06f - Mathf.Repeat(Age * (.016f + .007f * i) + .2f * i, 1f) * FarHigh);
            _near.renderer.transform.localPosition = new Vector2(-slip * .092f, _ground * .18f);
            Swords(dt);
            Memories(slip);
            Eclipse();
            Mirror();
        }

        static float H(int i, float seed = 7) => Vfx.Hash(i, seed);
        static Vector2 Dir(float a) => new(Mathf.Cos(a), Mathf.Sin(a));
        static Vector2 Side(Vector2 d) => new(-d.y, d.x);

        static void Line(Ribbon r, Vector2 a, Vector2 b, float w, Color c, float end = 1)
        {
            Vector2 n = Side((b - a).normalized) * (.5f * w);
            r.Break();
            r.Add(a - n, a + n, c, c);
            r.Add(b - n * end, b + n * end, c, c);
        }

        static void Band(Ribbon r, float lo, float hi, Color a, Color b)
        {
            r.Break();
            r.Add(new Vector2(-3.4f, lo), new Vector2(3.4f, lo), a, a);
            r.Add(new Vector2(-3.4f, hi), new Vector2(3.4f, hi), b, b);
        }

        static void Arc(Ribbon r, Vector2 p, float radius, float w, float a, float b, int n, Color c, float squash = 1)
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
