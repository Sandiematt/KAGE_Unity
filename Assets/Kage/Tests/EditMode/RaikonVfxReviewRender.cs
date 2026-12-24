using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// A strip on the Gate Bridge. KAGE_MOVE is a move id, KAGE_PHASE is 1..4, KAGE_FACING is left or right,
    /// KAGE_FX is on or off and KAGE_BACKDROP is bridge or bright. KAGE_FROM, KAGE_EVERY and KAGE_COUNT
    /// count advancing fight frames. KAGE_APART and KAGE_SIZE are the initial distance and camera half-height in metres.
    /// </summary>
    [Explicit("Renders Raikon's effects on the Gate Bridge. Requires a graphics device.")]
    public class RaikonVfxReviewRender
    {
        const int W = 768, H = 432;
        const float Dt = 1f / 60f;
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        GameObject _root;
        CameraRig _camera;
        RenderTexture _rt, _active;
        Texture2D _strip;
        SimulationMode2D _mode;
        Random.State _random;
        Vfx _vfx, _before;
        FightLoop _loop;
        FightClock _clock;
        Fighter _raikon, _kage;
        float _time;
        System.Func<float> _trailClock;
        bool _bright;

        // One strip of KAGE_JOBS overrides the variables above it.
        static readonly Dictionary<string, string> Job = new();

        static string Option(string name, string fallback) =>
            Job.TryGetValue(name, out string value) ? value : System.Environment.GetEnvironmentVariable("KAGE_" + name) is { Length: > 0 } s ? s : fallback;
        static int Number(string name, int fallback) => int.TryParse(Option(name, ""), out int n) ? n : fallback;
        static float Metres(string name, float fallback) => float.TryParse(Option(name, ""), System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out float value) ? value : fallback;

        [SetUp]
        public void SetUp()
        {
            (_mode, _active, _before, _random) = (Physics2D.simulationMode, RenderTexture.active, Vfx.I, Random.state);
            (_clock, _trailClock) = (GameFeel.ManualClock, SampledTrail.TestClock);
            Random.InitState(208);
            SampledTrail.TestClock = () => _time;
            Vfx.I = null;
        }

        [TearDown]
        public void TearDown()
        {
            EffectCues.Played -= Present;
            if (_camera != null) _camera.cam.targetTexture = null;
            RenderTexture.active = _active;
            if (_strip != null) Object.DestroyImmediate(_strip);
            if (_rt != null) { _rt.Release(); Object.DestroyImmediate(_rt); }
            if (_root != null) Object.DestroyImmediate(_root);
            (GameFeel.ManualClock, SampledTrail.TestClock) = (_clock, _trailClock);
            (Physics2D.simulationMode, Vfx.I, Random.state) = (_mode, _before, _random);
        }

        static void Call(object target, string method, params object[] args) => target.GetType().GetMethod(method, Any).Invoke(target, args);
        static FieldInfo Field(object target, string name) => target.GetType().GetField(name, Any);
        static float Read(object target, string name) => (float)Field(target, name).GetValue(target);

        // The headless loop announces cues but leaves the drawing to the reviewer.
        static void Present(string id, Vector2 at, in CueArgs args)
        {
            var players = (Dictionary<string, CuePlayer>)typeof(EffectCues).GetField("Players", Any).GetValue(null);
            if (players.TryGetValue(id, out var play)) play(at, args);
        }

        void Stage(int phase, float facing, bool effects)
        {
            _root = new GameObject("Raikon review");
            Transform Child(string name)
            {
                var t = new GameObject(name).transform;
                t.SetParent(_root.transform, false);
                return t;
            }
            var eye = Child("Camera").gameObject;
            _camera = eye.AddComponent<CameraRig>();
            var cam = _camera.cam = eye.AddComponent<Camera>();
            cam.orthographic = true;
            cam.aspect = W / (float)H;
            cam.targetTexture = _rt = new RenderTexture(W, H, 24) { antiAliasing = 4 };
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(.9f, .86f, .78f);
            _camera.useOverride = true;
            _camera.overrideSize = Metres("SIZE", 2.45f);

            var fight = new FightBuilder(_root.transform, 208, manualClock: true);
            fight.Context.SpriteFighters = fight.Context.SimulateVisuals = true;
            fight.Context.Camera = _camera;
            var arena = Child("Gate Bridge");
            BossArena.TryBuild(arena, _camera, Raikon.Id);
            if (_bright) foreach (var r in arena.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            _kage = fight.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput());
            _raikon = fight.Spawn(CharacterCatalog.Get(Raikon.Id), 1, new ScriptedInput());
            fight.Build().Begin();
            _loop = fight.Loop;
            float x = facing * Metres("APART", 1.7f) * .5f;
            _kage.ResetForRound(x, -facing);
            _raikon.ResetForRound(-x, facing);
            _kage.BeginFight();
            _raikon.BeginFight();
            _raikon.Phases.JumpTo(phase - 1);
            if (effects)
            {
                _vfx = Child("VFX").gameObject.AddComponent<Vfx>();
                Call(_vfx, "Awake");
                RaikonAbilities.RegisterCues();
                RaikonAscendant.RegisterCues();
                EffectCues.Played += Present;
                Call(_raikon, "BuildTrails", _raikon.rig.baseOrder, _raikon.fxMain, _raikon.fxCore);
            }
            for (int i = 0; i < 24; i++) Step();
        }

        MoveDef Find(string name)
        {
            var moves = typeof(RaikonAscendant).GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.FieldType == typeof(MoveDef)).Select(f => (MoveDef)f.GetValue(null))
                .Concat(_raikon.moves.All).Concat(_raikon.AbilityIds.Select(_raikon.AbilityMove)).Where(m => m != null);
            bool Same(string a) => string.Equals(a, name, System.StringComparison.OrdinalIgnoreCase);
            return moves.FirstOrDefault(m => Same(m.id) || m.id.StartsWith("raikon.") && Same(m.id.Substring(7)))
                ?? moves.FirstOrDefault(m => Same(m.display)) ?? throw new System.ArgumentException("Unknown Raikon move " + name);
        }

        void Step()
        {
            // The strip counts the advancing frames once each, even where hitstop holds a picture.
            for (int i = 0; !_loop.StepHeadless(); i++)
                if (i > 300) throw new System.InvalidOperationException("The review clock stopped advancing.");
            _camera.overrideCenter = new Vector2((_raikon.Pos.x + _kage.Pos.x) * .5f, _camera.overrideSize - .65f);
            _camera.Snap();
            if (_vfx == null) return;
            _time += Dt;
            Call(_raikon, "UpdateTrails");
            Call(_raikon.GetComponent<RaikonStorm>(), "Draw", Dt);
            Call(_raikon.GetComponent<RaikonAura>(), "Draw", Dt);
            if (!_bright) Call(_raikon.GetComponent<RaikonSkyStorm>(), "Draw", Dt);
            foreach (var wave in _root.GetComponentsInChildren<ThunderWaveLook>()) Call(wave, "Draw", Dt);
            foreach (var mark in _root.GetComponentsInChildren<RaikonBoltMark>()) Call(mark, "Draw", Dt);
            foreach (var ring in _root.GetComponentsInChildren<RaikonZenithRing>()) Call(ring, "Draw", Dt);
            foreach (var cloud in _root.GetComponentsInChildren<ThunderCloud>())
            {
                float t = Read(cloud, "_t") + Dt;
                Field(cloud, "_t").SetValue(cloud, t);
                if (!cloud.Struck && t > Read(cloud, "_form") + .6f)
                {
                    Field(cloud, "_struckAt").SetValue(cloud, t);
                    Field(cloud, "_melt").SetValue(cloud, true);
                }
                if (cloud.Struck && t - Read(cloud, "_struckAt") >= Read(cloud, "_linger")) cloud.gameObject.SetActive(false);
                else Call(cloud, "Draw", Dt);
            }
            var live = (IList)Field(_vfx, "_live").GetValue(_vfx);
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var fx = live[i];
                float t = Read(fx, "t") + Dt, life = Read(fx, "life");
                Field(fx, "t").SetValue(fx, t);
                if (t < life) Call(fx, "Tick", t / life);
                else { Call(fx, "Kill"); live.RemoveAt(i); }
            }
            foreach (var batch in (IList)Field(_vfx, "_dynBatchList").GetValue(_vfx))
            {
                var items = (IList)Field(batch, "items").GetValue(batch);
                for (int i = items.Count - 1; i >= 0; i--)
                {
                    var fx = items[i];
                    float t = Read(fx, "t") + Dt;
                    if (t >= Read(fx, "life")) items.RemoveAt(i);
                    else Field(fx, "t").SetValue(fx, t);
                }
            }
            Call(_vfx, "FlushDynBatches");
            foreach (var ps in _vfx.GetComponentsInChildren<ParticleSystem>()) ps.Simulate(Dt, false, false, false);
        }

        /// <summary>
        /// Many strips in one run of Unity: KAGE_JOBS holds them apart with semicolons, and the options of one with commas, such as
        /// "MOVE=raikon.kesaGiri,PHASE=1,FROM=10;MOVE=raikon.staticPalm,PHASE=2,FACING=left". What a strip leaves out comes from the variables.
        /// </summary>
        [Test]
        public void RenderJobs()
        {
            foreach (string job in Option("JOBS", "").Split(new[] { ';' }, System.StringSplitOptions.RemoveEmptyEntries))
            {
                Job.Clear();
                foreach (string pair in job.Split(',')) Job[pair.Split('=')[0].Trim()] = pair.Split('=')[1].Trim();
                try { Render(); }
                finally
                {
                    Job.Clear();
                    TearDown();
                    (_vfx, _strip, _rt, _root, _camera, _time) = (null, null, null, null, null, 0f);
                    SetUp();
                }
            }
        }

        [Test]
        public void Render()
        {
            int phase = Mathf.Clamp(Number("PHASE", 1), 1, 4);
            float face = Option("FACING", "right") is "left" or "-1" ? -1f : 1f;
            bool effects = Option("FX", "on") is not ("off" or "0");
            _bright = Option("BACKDROP", "bridge") == "bright";
            Stage(phase, face, effects);
            var move = Find(Option("MOVE", "raikon.kesaGiri"));
            int count = Mathf.Clamp(Number("COUNT", 12), 1, 120);
            int first = Mathf.Max(0, Number("FROM", 1)), every = Mathf.Max(1, Number("EVERY", 2));
            int columns = Mathf.Min(count, Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(count * .75f))));
            int rows = (count + columns - 1) / columns;
            _strip = new Texture2D(columns * W, rows * H, TextureFormat.RGB24, false);
            if (move.airborne) _raikon.Warp(new Vector2(_raikon.Pos.x, 1.1f));
            _raikon.StartMove(move);
            if (first == 0 && _raikon.Sprites != null)
            {
                Call(_raikon.Sprites, "Draw", 0f);
                if (_vfx != null)
                {
                    Call(_raikon.GetComponent<RaikonAura>(), "Draw", 0f);
                    Call(_vfx, "FlushDynBatches");
                }
            }
            for (int i = 0; i < count; i++)
            {
                for (int k = 0; k < (i == 0 ? first : every); k++) Step();
                _camera.cam.Render();
                RenderTexture.active = _rt;
                _strip.ReadPixels(new Rect(0, 0, W, H), i % columns * W, (rows - 1 - i / columns) * H, false);
            }
            _strip.Apply();
            string dir = Option("REVIEW_DIR", Path.Combine(Application.dataPath, "..", "Logs", "raikon-vfx"));
            Directory.CreateDirectory(dir);
            string file = $"{move.id}-p{phase}-{(face < 0 ? "left" : "right")}-{(effects ? "fx" : "plain")}-{(_bright ? "bright" : "bridge")}-{first}-{every}-{count}.png";
            File.WriteAllBytes(Path.Combine(dir, file), _strip.EncodeToPNG());
        }
    }
}
