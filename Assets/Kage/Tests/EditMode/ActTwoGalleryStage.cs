using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Kage.CombatLab;
using Kage.Rules;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Kage.Tests
{
    /// <summary>
    /// A stage of Act II with Kage and his foes on it, for <see cref="ActTwoGalleryRender"/>. It has the campaign's camera, bloom, vignette and colour
    /// (<see cref="StageWorld"/>'s own), and nothing in it moves by itself: nobody plays, the pictures say who does what. Edit mode runs no Update,
    /// so <see cref="Step"/> moves the fight one frame and everything that is only seen with it: cues, weapon trails, contact sparks, ribbons, particles,
    /// the camera's kick, in the order of a frame in play. Hit-stop holds what it holds in the game, and what runs on real time there runs on here.
    /// </summary>
    internal sealed class ActTwoGalleryStage : IDisposable, ICameraBounds
    {
        /// <summary>
        /// Somebody who does what the picture says. His AI is asked on every frame, as in the game, and its answer is dropped: his style watches from there, and
        /// a style of Act II's roads hangs its own effects on him as it does (EchoFlickerStyle, EchoHuskStyle).
        /// </summary>
        sealed class Told : ScriptedInput, IInputSource
        {
            FrameInput IInputSource.Poll(Fighter self)
            {
                Try("the AI of " + self.CharacterId, () => fallback?.Poll(self));
                return Poll(self);
            }
        }

        public const float Dt = 1f / 60f;
        /// <summary>Longer than any picture: the script of somebody who does nothing by himself.</summary>
        const int Forever = 1000000;
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        public readonly string Id;
        public readonly FightContext Fight;
        public readonly CameraRig Rig;
        public readonly Fighter Hero;
        public readonly List<Fighter> Foes = new();
        public Fighter Foe => Foes.Count > 0 ? Foes[0] : null;
        /// <summary>The road, or null in an arena.</summary>
        public readonly StretchData Road;
        public readonly StretchRoad Scenery;
        /// <summary>World x the pictures are taken around.</summary>
        public float X;
        /// <summary>Everybody is healed after each frame, so no blow of a picture ends the fight. Off for a phase change.</summary>
        public bool Heal = true;
        /// <summary>A cue is played: its id and whose it is.</summary>
        public event Action<string, Fighter> Cue;
        /// <summary>A blow met somebody: who struck, who was struck, what came of it.</summary>
        public event Action<Fighter, Fighter, HitResult> Met;
        /// <summary>Cues nothing is registered for, and what broke while an effect was drawn. For the log beside the pictures.</summary>
        public static readonly SortedSet<string> Notes = new();

        readonly GameObject _root;
        readonly StageWorld _host;
        readonly Camera _cam;
        readonly Transform _fightRoot, _arena, _vfxRoot;
        readonly FightBuilder _builder;
        readonly Vfx _vfx, _vfxBefore;
        readonly SimulationMode2D _mode;
        readonly RenderTexture _activeBefore;
        readonly Func<float> _trailClock;
        readonly Dictionary<string, CuePlayer> _players;
        readonly Dictionary<Fighter, Transform> _shadows = new();
        readonly Dictionary<Fighter, SpriteFighterSet> _sets = new();
        readonly Dictionary<Fighter, AIInputSource> _minds = new();
        readonly Dictionary<(int, int), RenderTexture> _targets = new();
        float _left, _right, _time;
        int _impactLeft;
        Fighter _inked;
        bool _effects = true;

        /// <summary>
        /// Fighter.ShownByHand, when there is one: with it the fight shows everything it shows in Play mode by itself (Fighter.PresentsCombat), also parries,
        /// posture breaks and what an effect asks PresentsCombat for. Without it the contacts and trails are shown from here.
        /// </summary>
        static readonly FieldInfo ShownByHand = typeof(Fighter).GetField("ShownByHand", Any);

        static void Show(bool on) => ShownByHand?.SetValue(null, on);

        /// <param name="id">A stage of the campaign: act1.sub1 to 4, act2.stretch1 to 4, act2.sub1 to 4, act2.boss.</param>
        /// <param name="backdrop">"stage", or a plain "dark" or "bright" ground that shows the effects alone.</param>
        public ActTwoGalleryStage(string id, string backdrop = "stage")
        {
            Random.InitState(5250);         // the fight throws its first dice as it is built, before anything is cleared: Raikon's storm came out another each time
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-still") >= 0) GameFeel.shakeScale = 0f;       // it shakes by the clock on the wall, and two runs could not be compared
            (_mode, _activeBefore, _vfxBefore, _trailClock) = (Physics2D.simulationMode, RenderTexture.active, Vfx.I, SampledTrail.TestClock);
            Id = id;
            _players = (Dictionary<string, CuePlayer>)typeof(EffectCues).GetField("Players", Any).GetValue(null);
            _root = new GameObject("Act II gallery");
            try
            {
                SampledTrail.TestClock = () => _time;
                RegisterCues();
                _host = _root.AddComponent<StageWorld>();
                Call(_host, "BuildCamera");
                Try("the post effects", () => Call(_host, "BuildVolume"));
                Rig = _host.Cam;
                _cam = Rig.cam;
                _cam.transform.SetParent(_root.transform, true);
                _vfxRoot = Child("VFX");
                _vfx = _vfxRoot.gameObject.AddComponent<Vfx>();
                Call(_vfx, "Awake");
                _fightRoot = Child("Fight");
                _arena = Child("Stage");
                _builder = new FightBuilder(_fightRoot, 80, manualClock: true);
                Fight = _builder.Context;
                Fight.SpriteFighters = Fight.SimulateVisuals = true;
                Fight.Camera = Rig;
                Road = StretchData.FromId(id);
                if (Road != null)
                {
                    Scenery = StretchRoad.Build(_arena, Road, Fight.Bounds, Rig);
                    Ground((float)Road.Encounters[0].X - 7f, (float)Road.Encounters[0].X + 7f);
                }
                else
                {
                    if (!BossArena.TryBuildForStage(_arena, Rig, id)) throw new ArgumentException($"no stage of the campaign: {id}");
                    (_left, _right) = (-Rig.stageHalf, Rig.stageHalf);
                    Rig.SetBounds(this);
                }
                // what falls and drifts is on its way already
                foreach (var part in _arena.GetComponentsInChildren<MonoBehaviour>())
                    if (Ticker(part.GetType()).tick is { } tick)
                        Try("the scenery", () => { for (int i = 0; i < 90; i++) tick.Invoke(part, new object[] { Dt }); });
                if (backdrop is "bright" or "dark")
                {
                    foreach (var r in _arena.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
                    _cam.backgroundColor = backdrop == "bright" ? new Color(.9f, .86f, .78f) : new Color(.085f, .07f, .1f);
                }
                Hero = _builder.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput());
                Present(Hero);
                EffectCues.Played += OnCue;
                _builder.Build().Begin();
            }
            catch { Dispose(); throw; }
        }

        float ICameraBounds.CameraLeft => _left;
        float ICameraBounds.CameraRight => _right;

        /// <summary>Moves the pictures to another part of the road: its floor from <paramref name="left"/> to <paramref name="right"/>.</summary>
        public void Ground(float left, float right)
        {
            Fight.Bounds.Set(left, right);
            (_left, _right) = (left - StretchSession.CameraMargin, right + StretchSession.CameraMargin);
            X = (left + right) / 2f;
            Rig.SetBounds(this);
        }

        // ------------------------------------------------------------------------------------------------ who is there

        public Fighter Enter(string id)
        {
            var def = CharacterCatalog.Get(id) ?? throw new ArgumentException($"no character {id}");
            Show(false);        // a rig is built for a fight that is posed by hand
            var ai = new AIInputSource { level = Road != null ? .57f : .8f, chapter = Road?.Chapter };
            ai.Configure(def);
            var f = _builder.Spawn(def, 1, new Told { fallback = ai }.Add(Forever));
            Show(_effects);
            if (_effects) AskWhenEffectsAreBuilt();
            _minds[f] = ai;
            Foes.Add(f);
            _builder.Build();
            Present(f);
            // The Shade's style asks for a screen before it puts its effects on, and has this for pictures.
            if (Road != null && id == HollowShade.Id && typeof(Vfx).Assembly.GetType("Kage.EchoShadeLight")?.GetMethod("Attach", Any) is { } attach)
                Try("the Shade's effects", () => attach.Invoke(null, new object[] { f }));
            return f;
        }

        /// <summary>Takes every foe off the stage, and lets go of their sheets when nobody else shows them.</summary>
        public void Empty()
        {
            Clear();
            foreach (var f in Foes)
            {
                if (_shadows.Remove(f, out var shadow) && shadow != null) Object.DestroyImmediate(shadow.gameObject);
                _sets.Remove(f);
                _minds.Remove(f);
                foreach (var trail in TrailsOf(f)) trail.Dispose();
                f.Dismiss();
                Fight.Fighters.Remove(f);
                Object.DestroyImmediate(f.gameObject);
            }
            Foes.Clear();
            Fight.LateTicks.Clear();        // only a style of theirs has put anything there
            Rig.targets.Clear();
            Hero.opponent = null;
        }

        /// <summary>The AI that watches for him; what it answers is dropped (<see cref="Told"/>).</summary>
        public AIInputSource Mind(Fighter f) => _minds[f];

        /// <summary>An input that does nothing, or holds what it is told.</summary>
        public ScriptedInput Still(Fighter f, string buttons = "", int fwd = 0) => new Told { fallback = _minds[f] }.Add(Forever, fwd: fwd, buttons: buttons);

        void Present(Fighter f)
        {
            f.onHit += OnHit;
            Try("the weapon trails", () => Call(f, "BuildTrails", f.rig.baseOrder, f.fxMain, f.fxCore));
            // A set that is built already is shown, whether or not the game lets it in yet (SpriteRoster.SetId).
            if (f.Sprites == null) _sets[f] = SpriteRoster.Get(f.CharacterId);
            Dress(f);
        }

        void Dress(Fighter f)
        {
            if (f.Sprites == null && _sets.TryGetValue(f, out var set) && set != null) f.DrawFrom(set);
        }

        /// <summary>
        /// Metres between the two when Kage is to be out of everything's way: a kunai flies ten and ends by itself. He stands at one end of the floor, and the
        /// foe has three metres behind him to step back into.
        /// </summary>
        public const float FarOff = 11.2f;

        /// <summary>
        /// Kage and the foe face each other, <paramref name="apart"/> metres between them, the foe facing <paramref name="face"/> (-1 left) and
        /// <paramref name="nearer"/> metres nearer to Kage's end of the floor than he would stand with both of them round the middle.
        /// </summary>
        public void Place(float apart, float face = -1f, int phase = 0, bool guard = false, int settle = 14, float nearer = 0f)
        {
            bool shown = Effects;
            Clear();
            Effects = false;
            if (shown) Fight.SimulateVisuals = true;
            float middle = X + face * nearer;
            Stand(Hero, middle + face * apart / 2f, -face, new ScriptedInput().Add(Forever, buttons: guard ? "G" : ""));
            Stand(Foe, middle - face * apart / 2f, face, Still(Foe));
            if (phase > 0) Foe.Phases?.JumpTo(phase);
            Dress(Foe);
            for (int i = 0; i < settle; i++) Step();
            Effects = shown;
            Clear();
            Rig.targets.Clear();
            Rig.targets.Add(Hero.rig.Bone(B.Hips));
            Rig.targets.Add(Foe.rig.Bone(B.Hips));
        }

        public void Stand(Fighter f, float x, float face, IInputSource input)
        {
            f.input = input;
            f.ResetForRound(x, face);
            f.BeginFight();
        }

        // ------------------------------------------------------------------------------------------------ time

        /// <summary>Off: the fight goes on and nothing of its effects is made, which finds out when things happen.</summary>
        public bool Effects
        {
            get => _effects;
            set
            {
                _effects = value;
                Vfx.I = value ? _vfx : null;
                Show(value);
                Fight.SimulateVisuals = value || Plain;
            }
        }

        /// <summary>For pictures without effects: hair and cloth of a cut-out move all the same.</summary>
        public bool Plain;

        /// <summary>Effects and particles that are alive now.</summary>
        public (int effects, int particles) Alive
        {
            get
            {
                int effects = Live.Count, particles = 0;
                foreach (var batch in Batches) effects += ((IList)Read(batch, "items")).Count;
                if (_vfx.transform.Find("AkariStage") is { } akari) effects += (int)akari.GetComponents<MonoBehaviour>()[0].GetType().GetProperty("Count", Any).GetValue(akari.GetComponents<MonoBehaviour>()[0]);
                foreach (var ps in _vfx.GetComponentsInChildren<ParticleSystem>()) particles += ps.particleCount;
                return (effects, particles);
            }
        }

        /// <summary>
        /// One frame of the screen, in the order it has in play: the fight's step and its physics (FixedUpdate), in which a cue still finds the last drawing on
        /// show; what ages and stands about (Update); then the fighters are posed and drawn, and only then are ribbons built on them (LateUpdate). False when
        /// hit-stop or slow motion held the fight.
        /// </summary>
        public bool Step()
        {
            // FightLoop.StepHeadless does its first and its last part in one go. In between comes what play has in Update.
            bool stopped = Fight.Clock.InHitstop, ran = _builder.Loop.Step();
            if (ran) Fight.Physics.Simulate(Dt);
            foreach (var f in Fight.Fighters)
            {
                if (Heal && f.state != FState.KO) f.health = f.maxHealth;
                Dress(f);
            }

            float dt = ran ? Dt : 0f;
            _time += dt;
            Feel();
            if (Foes.Count == 1)
            {
                bool front = Hero.IsAttacking || !Foe.IsAttacking;          // StageWorld.UpdatePost
                Hero.SetSortBase(front ? FightBuilder.PlayerSortOrder : FightBuilder.FoeSortOrder);
                Foe.SetSortBase(front ? FightBuilder.FoeSortOrder : FightBuilder.PlayerSortOrder);
            }
            Try("the shadows", Shadows);
            if (_effects)
            {
                Components(_fightRoot, dt, false);
                Components(_vfxRoot, dt, false);
                Age(dt);
            }

            foreach (var f in Fight.Fighters)
            {
                if (!f.isActiveAndEnabled) continue;
                if (ran)
                {
                    f.PoseOutput(0f, Dt, Fight.Clock.Frame * Dt);
                    Call(f, "DrawSprites", Dt * f.WorldTimeScale, Dt);
                }
                else if (stopped)
                {
                    f.PoseHitstopTick(Dt);
                    if (f.Ink != null) Call(f.Ink, "Hold", Dt);
                }
            }
            if (!_effects) return ran;
            foreach (var f in Fight.Fighters)
            {
                if (ran && ShownByHand == null) Try("a weapon trail", () => Call(f, "UpdateTrails"));
                if (f.Sprites == null) ChainVisual.LineOf(f.rig)?.Refresh();
            }
            Components(_fightRoot, dt, true);
            Components(_vfxRoot, dt, true);
            Build();
            WallClock(Dt);
            return ran;
        }

        /// <summary>Takes every effect, projectile and hazard away at once.</summary>
        public void Clear()
        {
            foreach (var h in Fight.Hazards.ToArray()) if (h != null) h.Kill();
            foreach (var p in Fight.Projectiles.ToArray()) if (p != null) p.Kill();
            // What a style hung on its fighter takes itself down as soon as the style is gone. It would never do so if it were only thrown away.
            var (screen, inputs) = (Vfx.I, new Dictionary<Fighter, IInputSource>());
            Vfx.I = _vfx;
            foreach (var f in Fight.Fighters) { inputs[f] = f.input; f.input = new ScriptedInput(); }
            Components(_fightRoot, 0f, false);
            Components(_fightRoot, 0f, true);
            Try("a ribbon", () => Call(_vfx, "FlushDynBatches"));
            foreach (var (f, input) in inputs) f.input = input;
            Vfx.I = screen;
            // An effect is over for whoever still counts it, too.
            void Over(object fx) => Write(fx, "t", (float)Read(fx, "life"));
            var live = Live;
            for (int i = live.Count - 1; i >= 0; i--) { Over(live[i]); Call(live[i], "Kill"); }
            live.Clear();
            foreach (var batch in Batches)
            {
                var items = (IList)Read(batch, "items");
                foreach (var fx in items) Over(fx);
                items.Clear();
            }
            Call(_vfx, "FlushDynBatches");
            foreach (var ps in _vfx.GetComponentsInChildren<ParticleSystem>()) ps.Clear(false);
            foreach (var part in _vfxRoot.GetComponentsInChildren<MonoBehaviour>(true))
                if (part != null && part != _vfx) Object.DestroyImmediate(part.gameObject);
            _time += 10f;           // so every stroke is over
            foreach (var f in Fight.Fighters) foreach (var trail in TrailsOf(f)) trail.Tick(false, default, default);
            WallClock(10f);
            _inked = null;
            GameFeel.trauma = GameFeel.punch = GameFeel.aberration = GameFeel.flashAmount = GameFeel.bloomPulse = GameFeel.vignettePulse = 0f;
            Kick(Vector2.zero);
            _impactLeft = 1;
            Feel();
            Random.InitState(5250);
        }

        // GameFeel.Tick goes by the clock on the wall, which stands still while a picture is made.
        void Feel()
        {
            Kick(GameFeel.kick * Mathf.Exp(-23f * Dt));
            GameFeel.bloomPulse = Mathf.MoveTowards(GameFeel.bloomPulse, 0f, 5f * Dt);
            GameFeel.vignettePulse = Mathf.MoveTowards(GameFeel.vignettePulse, 0f, Dt);
            GameFeel.trauma = Mathf.Max(0f, GameFeel.trauma - 1.5f * Dt);
            GameFeel.punch = Mathf.Max(0f, GameFeel.punch - .9f * Dt);
            GameFeel.aberration = Mathf.Max(0f, GameFeel.aberration - 2.5f * Dt);
            GameFeel.flashAmount = Mathf.Max(0f, GameFeel.flashAmount - GameFeel.flashDecay * Dt);
            if (!GameFeel.ImpactVisible) { _impactLeft = 0; return; }
            if (_impactLeft == 0) _impactLeft = 4;          // an impact frame lasts three
            if (--_impactLeft == 0) typeof(GameFeel).GetField("_impactFrame", Any)?.SetValue(null, -10);
        }

        static void Kick(Vector2 to) => typeof(GameFeel).GetProperty("kick", Any)?.SetValue(null, to);

        // ------------------------------------------------------------------------------------------------ what is only seen

        static void RegisterCues()
        {
            foreach (var type in typeof(Vfx).Assembly.GetTypes())
                foreach (var method in type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    if (method.Name.StartsWith("Register", StringComparison.Ordinal) && method.GetParameters().Length == 0 && !method.ContainsGenericParameters &&
                        method.IsDefined(typeof(RuntimeInitializeOnLoadMethodAttribute), false))
                        Try(type.Name + "." + method.Name, () => method.Invoke(null, null));
        }

        // The headless loop announces a cue and draws none.
        void OnCue(string id, Vector2 at, in CueArgs args)
        {
            if (args.owner != null && args.owner.ctx != Fight) return;
            Cue?.Invoke(id, args.owner);
            if (id is KageInk.HitCue or KageInk.GuardCue) _inked = args.owner;
            if (!_effects) return;
            var a = args;
            if (_players.TryGetValue(id, out var play)) { Try("the cue " + id, () => play(at, a)); return; }
            Notes.Add("no effect is registered for the cue " + id);
            _vfx.Star(at, .5f * (a.scale > 0f ? a.scale : 1f), Color.white, a.tint ?? (a.owner != null ? a.owner.fxMain : Color.white));
        }

        // What Fighter.OnHitResolved shows of a blow in the game, and leaves out here.
        void OnHit(Fighter by, Fighter to, HitInfo info, HitResult result)
        {
            Met?.Invoke(by, to, result);
            bool inked = _inked == by;
            _inked = null;
            // the fight has shown it, or it is a throw, which shows its own
            if (!_effects || ShownByHand != null || info.window < 0 && info.origin == HitOrigin.Melee) return;
            if (result == HitResult.Hit) Try("a contact", () => Call(by, "PresentHit", to, info, false, inked));
            else if (result == HitResult.Blocked)
                Try("a guarded blow", () =>
                {
                    GameFeel.Shake(.05f);
                    Vector2 dir = Call(by, "ImpactDirection", info, by.facing) is Vector2 d ? d : new Vector2(by.facing, 0f);
                    if (!inked && (by.Look == null || !by.Look.Block(by, info.contact, dir, info.w))) _vfx.BlockBurst(info.contact, -dir);
                });
        }

        static readonly string[] Trails = { "_trailBlade", "_trailBladeN", "_trailFist", "_trailFootN", "_trailFootF" };

        static IEnumerable<WeaponTrail> TrailsOf(Fighter f)
        {
            foreach (string name in Trails) if (typeof(Fighter).GetField(name, Any)?.GetValue(f) is WeaponTrail trail) yield return trail;
        }

        /// <summary>
        /// The clock on the wall stands still while a picture is made. What remembers a moment of it has that moment moved back instead: a trail's flare, the shake
        /// of a struck body, the sparks that a Ward and a Mimic still have in the air and may not outnumber.
        /// </summary>
        void WallClock(float dt)
        {
            static FieldInfo Find(Type type, string name)
            {
                for (var t = type; t != null; t = t.BaseType) if (t.GetField(name, Any) is { } field) return field;
                return null;
            }
            foreach (var f in Fight.Fighters)
            {
                foreach (var trail in TrailsOf(f))
                    if (Find(trail.GetType(), "_flareUntil") is { } until && until.GetValue(trail) is float at && at > 0f)
                        until.SetValue(trail, Mathf.Max(at - dt, Time.unscaledTime + 1e-5f));
                if (Find(typeof(FighterRig), "_impactStart") is { } start && start.GetValue(f.rig) is float struck) start.SetValue(f.rig, struck - dt);
                if (f.CharacterId != HollowMimic.Id) continue;
                foreach (var marksOf in typeof(Vfx).GetMethods(Any))
                {
                    if (marksOf.Name != "Marks" || marksOf.GetParameters() is not { Length: 1 } own || own[0].ParameterType != typeof(Fighter)) continue;
                    var marks = marksOf.Invoke(marksOf.IsStatic ? null : _vfx, new object[] { f });
                    if (Find(marks.GetType(), "sparks")?.GetValue(marks) is Queue<float> sparks)
                        for (int i = sparks.Count; i > 0; i--) sparks.Enqueue(sparks.Dequeue() - dt);
                    Find(marks.GetType(), "touched")?.SetValue(marks, -1);          // the frame it was, and every frame here has the same number
                }
            }
            if (Find(typeof(Vfx), "_wards")?.GetValue(_vfx) is IDictionary wards)
                foreach (var held in wards.Values)
                    if (Find(held.GetType(), "particles")?.GetValue(held) is List<float> alive)
                        for (int i = 0; i < alive.Count; i++) alive[i] -= dt;
        }

        static readonly Dictionary<Type, (MethodInfo tick, bool late)> Tickers = new();
        static readonly HashSet<Type> MovedElsewhere = new()
        {
            typeof(Fighter), typeof(FighterRig), typeof(FightLoop), typeof(Vfx), typeof(CameraRig), typeof(StageWorld), typeof(ChainLine), typeof(KageAudio),
        };

        static MethodInfo Own(Type type, string name, params Type[] args) => type.GetMethod(name, Any, null, args, null);

        // Most of what draws itself has "void Update() => Tick(Time.deltaTime)", or Draw, or the same in LateUpdate, when the fighters are drawn.
        static (MethodInfo tick, bool late) Ticker(Type type)
        {
            if (Tickers.TryGetValue(type, out var found)) return found;
            bool late = Own(type, "LateUpdate") != null;
            if (type.Assembly == typeof(Vfx).Assembly && !MovedElsewhere.Contains(type) && (late || Own(type, "Update") != null))
            {
                found = (Own(type, "Tick", typeof(float)) ?? Own(type, "Draw", typeof(float)) ?? Own(type, "Step", typeof(float)), late);
                if (found.tick == null && type != typeof(SubBossAura) && type != typeof(HazardMark))
                    Notes.Add($"{type.Name} moves only in the game: it has an Update, and no Tick, Draw or Step that takes the time");
            }
            return Tickers[type] = found;
        }

        static void Components(Transform root, float dt, bool late)
        {
            foreach (var part in root.GetComponentsInChildren<MonoBehaviour>())
            {
                if (part == null) continue;
                if (part is SubBossAura or HazardMark && late) continue;
                if (part is SubBossAura aura)
                {
                    // what stands about him between his moves
                    float next = (float)Read(aura, "_next") - dt;
                    Write(aura, "_next", next);
                    if (dt > 0f && next <= 0f) Try("the standing motif", () => Call(aura, "Update"));
                }
                else if (part is HazardMark mark)
                {
                    float t = (float)Read(mark, "_t") + dt;
                    Write(mark, "_t", t);
                    Call(mark, "Apply", Mathf.Clamp01(t / (float)Read(mark, "_life")));
                }
                else if (Ticker(part.GetType()) is { tick: not null } found && found.late == late) Try(part.GetType().Name, () => found.tick.Invoke(part, new object[] { dt }));
            }
        }

        IList Live => (IList)Read(_vfx, "_live");
        IList Batches => (IList)Read(_vfx, "_dynBatchList");

        // Vfx.Update, by hand, and the particles, which move between Update and LateUpdate.
        void Age(float dt)
        {
            float Next(object fx) => (float)Read(fx, "t") + ((bool)Read(fx, "unscaled") ? Dt : dt);
            var live = Live;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                if (i >= live.Count) continue;
                var fx = live[i];
                float t = Next(fx), life = (float)Read(fx, "life");
                Write(fx, "t", t);
                if (t < life) { Try("an effect", () => Call(fx, "Tick", t / life)); continue; }
                Call(fx, "Kill");
                live.RemoveAt(i);
            }
            foreach (var batch in Batches)
            {
                var items = (IList)Read(batch, "items");
                for (int i = items.Count - 1; i >= 0; i--)
                {
                    var fx = items[i];
                    if ((int)Read(fx, "spawnFrame") != Seen) continue;       // made in this frame: it is seen from its first moment on
                    float t = Next(fx);
                    Write(fx, "t", t);
                    if (t >= (float)Read(fx, "life")) items.RemoveAt(i);
                }
            }
            foreach (var ps in _vfx.GetComponentsInChildren<ParticleSystem>())
            {
                float step = ps.main.useUnscaledTime ? Dt : dt;
                if (step > 0f) ps.Simulate(step, false, false, false);
            }
        }

        /// <summary>Stands for every frame before this one, as all of them have one number here.</summary>
        const int Seen = -1;

        // Vfx.LateUpdate
        void Build()
        {
            Try("a ribbon", () => Call(_vfx, "FlushDynBatches"));
            foreach (var batch in Batches) foreach (var fx in (IList)Read(batch, "items")) Write(fx, "spawnFrame", Seen);
        }

        static bool _asked;

        /// <summary>
        /// Outside Play mode Vfx.Dyn builds a new effect at once, inside the cue, with the last drawing still on show. One that keeps the place it finds first
        /// then keeps the wrong one, which it doesn't in play. Vfx.Dyn has to leave it when the pictures build their effects themselves (Fighter.ShownByHand).
        /// </summary>
        void AskWhenEffectsAreBuilt()
        {
            if (_asked) return;
            _asked = true;
            bool early = false;
            Try("asking when an effect is built", () => Call(_vfx, "Dyn", "Asked", MeshKit.Alpha, Vfx.Order, .01f, true, (Action<Ribbon, float>)((_, _) => early = true)));
            if (early) Notes.Add("Vfx.Dyn builds effects before the drawing of their frame is up, so one that hangs on a blade or a fist may sit where it was a drawing earlier. In play it doesn't. " +
                                 "Its \"if (!Application.isPlaying)\" needs \"&& !Fighter.ShownByHand\"");
        }

        // ------------------------------------------------------------------------------------------------ pictures

        /// <summary>The campaign's bloom, vignette, contrast and grain, on or off.</summary>
        public void Grade(bool on)
        {
            var volume = _root.transform.Find("PostFX");
            if (volume != null) volume.gameObject.SetActive(on);
        }

        /// <summary>The fight as the player sees it: the campaign camera's own framing of the two, or that of a move which has the camera (<see cref="CameraRig.Take"/>).</summary>
        public void Game()
        {
            Rig.useOverride = Read(Rig, "_taker") != null;
            if (Rig.useOverride) (Rig.overrideCenter, Rig.overrideSize) = ((Vector2)Read(Rig, "_takenCenter"), (float)Read(Rig, "_takenSize"));       // a close picture has aimed it since
        }

        /// <summary>A close picture, after which the camera stands again as the fight has it: an effect of the next frame may take a still of the view, or measure itself by it.</summary>
        public Texture2D ShootClose(int width, int height)
        {
            Close();
            var shot = Shoot(width, height);
            Game();
            Rig.Snap();
            return shot;
        }

        /// <summary>The camera on a place: its centre and half its height, metres.</summary>
        public void Look(Vector2 centre, float size)
        {
            Rig.useOverride = true;
            Rig.overrideCenter = centre;
            Rig.overrideSize = size;
        }

        /// <summary>Close on the foe, with room ahead of him for what he strikes.</summary>
        public void Close()
        {
            float size = Mathf.Clamp(1.24f * (Foe.Character?.bodyScale ?? 1f), 1.45f, 1.85f);
            float x = Foe.Sprites != null ? Foe.Sprites.X : Foe.Pos.x;
            Look(new Vector2(x + Foe.facing * .5f, Mathf.Max(size - .35f, Foe.Pos.y + 1f)), size);
        }

        /// <summary>On the foe and what he has thrown or laid, wherever it is, for the moments when Kage is far off. Half the picture's height is 1.9 to 3.6 metres.</summary>
        public void Flight()
        {
            float x = Foe.Sprites != null ? Foe.Sprites.X : Foe.Pos.x, left = x, right = x;
            foreach (var p in Fight.Projectiles) if (p.Owner == Foe) (left, right) = (Mathf.Min(left, p.Position.x), Mathf.Max(right, p.Position.x));
            foreach (var h in Fight.Hazards) if (h.Owner == Foe) (left, right) = (Mathf.Min(left, h.Centre.x - h.Def.size.x / 2f), Mathf.Max(right, h.Centre.x + h.Def.size.x / 2f));
            // room for him, and ahead of him for what is still in his hand
            (left, right) = (left - (Foe.facing < 0f ? 1.8f : 1.2f), right + (Foe.facing > 0f ? 1.8f : 1.2f));
            float size = Mathf.Clamp((right - left) * 9f / 32f, 1.9f, 3.6f);
            Look(new Vector2(Rig.ClampX((left + right) / 2f, size * 16f / 9f), size * .64f), size);
        }

        /// <summary>The camera is where its own follow has brought it (the caller calls <see cref="CameraRig.Follow"/> on every step), and not at once where it wants to be.</summary>
        public bool CameraRolls;

        /// <summary>A picture of this moment. The caller destroys it.</summary>
        public Texture2D Shoot(int width, int height)
        {
            if (!_targets.TryGetValue((width, height), out var target))
                _targets[(width, height)] = target = new RenderTexture(width, height, 24) { antiAliasing = 4 };
            _cam.targetTexture = target;
            _cam.aspect = width / (float)height;
            if (!CameraRolls) Rig.Snap();
            Try("the impact frame", () => Call(_vfx, "TickSky"));
            Try("the post effects", () => Call(typeof(GameFeel), "ApplyPost", Read(_host, "_bloom"), Read(_host, "_vig"), Read(_host, "_ca"), Hero));
            _cam.Render();
            var before = RenderTexture.active;
            RenderTexture.active = target;
            var shot = new Texture2D(width, height, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
            RenderTexture.active = before;
            Flash(shot);
            shot.Apply(false);
            return shot;
        }

        // The HUD lays the full-screen flash over the finished picture.
        static void Flash(Texture2D shot)
        {
            float k = Mathf.Clamp01(GameFeel.flashAmount);
            if (k < .01f) return;
            Color32 over = GameFeel.flashColor;
            var pixels = shot.GetPixels32();
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color32.Lerp(pixels[i], over, k);
            shot.SetPixels32(pixels);
        }

        void Shadows()
        {
            foreach (var f in Fight.Fighters)
            {
                if (!_shadows.TryGetValue(f, out var shadow))
                {
                    var was = Vfx.I;
                    Vfx.I = _vfx;           // the glow under him is made of its material
                    shadow = (Transform)Call(_host, "MakeShadow", "Shadow", f == Hero ? Palette.Trim : f.fxMain);
                    Vfx.I = was;
                    shadow.SetParent(_arena, true);
                    _shadows[f] = shadow;
                }
                Own(typeof(StageWorld), "Place", typeof(Transform), typeof(Fighter))?.Invoke(null, new object[] { shadow, f });
            }
        }

        /// <summary>A mark in the world over everything, for a picture that points at something. The caller destroys it.</summary>
        public Transform Cross(Color colour, bool leaning)
        {
            static Vector2[] Bar(float x, float y) => new[] { new Vector2(-x, -y), new Vector2(x, -y), new Vector2(x, y), new Vector2(-x, y) };
            var cross = new GameObject("Mark").transform;
            cross.SetParent(_root.transform, false);
            foreach (bool upright in new[] { false, true })
            {
                MeshKit.MakeRenderer("Edge", cross, MeshKit.PolyShared(upright ? Bar(.026f, .135f) : Bar(.135f, .026f), Color.black, "Edge"), MeshKit.Alpha, 9000);
                MeshKit.MakeRenderer("Bar", cross, MeshKit.PolyShared(upright ? Bar(.015f, .124f) : Bar(.124f, .015f), colour, "Bar"), MeshKit.Alpha, 9001);
            }
            if (leaning) cross.rotation = Quaternion.Euler(0f, 0f, 45f);
            return cross;
        }

        // ------------------------------------------------------------------------------------------------ the end

        public void Dispose()
        {
            EffectCues.Played -= OnCue;
            Show(false);
            if (_vfx != null) Try("the end of the effects", () => Call(_vfx, "OnDestroy"));
            if (_cam != null)
            {
                _cam.targetTexture = null;
                Object.DestroyImmediate(_cam.gameObject);
            }
            RenderTexture.active = _activeBefore;
            foreach (var target in _targets.Values) { target.Release(); Object.DestroyImmediate(target); }
            _targets.Clear();
            var shown = new HashSet<SpriteFighterSet>();
            foreach (var f in Foes) if (f != null && f.Sprites != null) shown.Add(f.Sprites.Set.Whole);
            if (_root != null) Object.DestroyImmediate(_root);
            foreach (var set in shown) set.Forget();         // a stance keeps its sheets in memory for good
            Vfx.I = _vfxBefore;
            SampledTrail.TestClock = _trailClock;
            GameFeel.ManualClock = null;
            GameFeel.trauma = GameFeel.punch = GameFeel.aberration = GameFeel.flashAmount = GameFeel.bloomPulse = GameFeel.vignettePulse = 0f;
            Kick(Vector2.zero);
            Physics2D.simulationMode = _mode;
        }

        // ------------------------------------------------------------------------------------------------ private members of the game

        Transform Child(string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(_root.transform, false);
            return t;
        }

        static readonly Dictionary<(Type, string), FieldInfo> Fields = new();
        static readonly Dictionary<(Type, string), MethodInfo> Methods = new();

        static FieldInfo Field(Type type, string name)
        {
            if (Fields.TryGetValue((type, name), out var field)) return field;
            for (var t = type; t != null && field == null; t = t.BaseType) field = t.GetField(name, Any);
            return Fields[(type, name)] = field ?? throw new MissingFieldException(type.Name, name);
        }

        static object Read(object of, string name) => Field(of.GetType(), name).GetValue(of);
        static void Write(object of, string name, object value) => Field(of.GetType(), name).SetValue(of, value);

        /// <summary>Calls a method by name on an object, or on a type when it is static. No two that are asked for have one name.</summary>
        static object Call(object of, string name, params object[] args)
        {
            var type = of as Type ?? of.GetType();
            if (!Methods.TryGetValue((type, name), out var method))
            {
                foreach (var m in type.GetMethods(Any)) if (m.Name == name && m.GetParameters().Length == args.Length) { method = m; break; }
                Methods[(type, name)] = method ?? throw new MissingMethodException(type.Name, name);
            }
            return method.Invoke(method.IsStatic ? null : of, args);
        }

        /// <summary>
        /// A picture without one of its effects is better than no picture: what goes wrong is written down once, in <see cref="Notes"/> and in the log.
        /// </summary>
        static void Try(string what, Action act)
        {
            try { act(); }
            catch (Exception e)
            {
                while (e is TargetInvocationException && e.InnerException != null) e = e.InnerException;
                if (Notes.Add($"{what} broke: {e.GetType().Name}: {e.Message}")) Debug.LogWarning($"[Act2 gallery] {what} broke: {e}");
            }
        }
    }
}
