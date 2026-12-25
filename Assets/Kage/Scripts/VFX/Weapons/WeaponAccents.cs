using System.Collections.Generic;
using Effekseer;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The compiled Effekseer accents of Kage's weapons, by file name (VFX_Kage_Mumei_Cut), written by KageEditor.WeaponAccentBuilder. An accent lies
    /// over an effect that is whole without it: with no bank, no such file, no Effekseer or outside Play mode nothing is drawn and nothing is said.
    /// </summary>
    public sealed class WeaponAccents : ScriptableObject
    {
        [SerializeField] EffekseerEffectAsset[] effects;

        /// <summary>What is left of an accent with flashes reduced in the settings.</summary>
        const float Reduced = .35f;

        static WeaponAccents _bank;
        static bool _missing;
        static Fighter _kage;
        Dictionary<string, EffekseerEffectAsset> _byName;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() { _bank = null; _missing = false; _kage = null; }

        /// <summary>Loads the effects and their textures ahead of the first blow (the splash's preload).</summary>
        public static void Load()
        {
            if (_bank != null || _missing) return;
            _bank = Resources.Load<WeaponAccents>("WeaponAccents");
            _missing = _bank == null;
            if (_missing) return;
            _bank._byName = new Dictionary<string, EffekseerEffectAsset>();
            if (_bank.effects == null) return;
            foreach (var effect in _bank.effects) if (effect) _bank._byName[effect.name] = effect;
        }

        /// <summary>
        /// Plays an accent and returns it, or null where there is none to play: call it with "?.".
        /// It ends with the move Kage is in: broken off, it is gone 8 frames later.
        /// </summary>
        /// <param name="id">The recipe's name, "VFX_Kage_Mumei_Cut".</param>
        /// <param name="at">Its middle, in the world.</param>
        /// <param name="size">1 is the recipe's own size: one of its units is one unit of the world.</param>
        /// <param name="facing">-1 mirrors it, as a recipe is written for a blow to the right.</param>
        /// <param name="colour">Multiplies the recipe's colours. None: as written.</param>
        /// <param name="turn">Degrees it leans up from the horizontal, before it is mirrored.</param>
        /// <param name="owner">Whose move it ends with. None: Kage's.</param>
        /// <param name="real">Runs on through hit-stop and slow motion.</param>
        public static WeaponAccent Play(string id, Vector2 at, float size = 1f, float facing = 1f, Color? colour = null, float turn = 0f,
            Fighter owner = null, bool real = false)
        {
            if (!Application.isPlaying || !EffekseerSystem.IsValid || Vfx.I == null || string.IsNullOrEmpty(id)) return null;
            Load();
            if (_bank == null || !_bank._byName.TryGetValue(id, out var effect)) return null;
            var handle = EffekseerSystem.PlayEffect(effect, at);
            if (!handle.exists) return null;
            var tint = colour ?? Color.white;
            float over = Mathf.Max(1f, tint.maxColorComponent);      // Effekseer takes bytes: a colour over 1 would wrap round
            tint = new Color(tint.r / over, tint.g / over, tint.b / over, Mathf.Clamp01(tint.a));
            if (GameFeel.reduceFlash) tint.a *= Reduced;
            handle.SetRotation(Quaternion.Euler(0f, facing < 0f ? 180f : 0f, turn));
            handle.SetScale(Vector3.one * Mathf.Max(.01f, size));
            handle.SetAllColor(tint);
            if (real) handle.TimeScale = EffekseerTimeScale.Unscale;
            var accent = new WeaponAccent(handle, tint, owner != null ? owner : FindKage());
            Vfx.I.Hold(accent, real);
            return accent;
        }

        static Fighter FindKage()
        {
            if (_kage != null && _kage.isActiveAndEnabled) return _kage;
            _kage = null;
            foreach (var f in FindObjectsByType<Fighter>())
                if (f.CharacterId == KageCharacter.Id) { _kage = f; break; }
            return _kage;
        }

#if UNITY_EDITOR
        /// <summary>The builder's: every effect among these assets, in the order given. Returns how many.</summary>
        public int Fill(IEnumerable<Object> assets)
        {
            var found = new List<EffekseerEffectAsset>();
            foreach (var asset in assets) if (asset is EffekseerEffectAsset effect) found.Add(effect);
            effects = found.ToArray();
            return effects.Length;
        }

        /// <summary>The textures and models an effect names and does not have: it would draw nothing, or a white square.</summary>
        public static IEnumerable<string> Lacks(Object asset)
        {
            if (asset is not EffekseerEffectAsset effect) { yield return "no compiled effect"; yield break; }
            if (effect.efkBytes == null || effect.efkBytes.Length == 0) yield return "an empty effect";
            if (effect.textureResources != null) foreach (var t in effect.textureResources) if (t.texture == null) yield return t.path;
            if (effect.modelResources != null) foreach (var m in effect.modelResources) if (m.asset == null) yield return m.path;
            if (effect.materialResources != null) foreach (var m in effect.materialResources) if (m.asset == null) yield return m.path;
            if (effect.curveResources != null) foreach (var c in effect.curveResources) if (c.asset == null) yield return c.path;
        }
#endif
    }

#if UNITY_EDITOR
    /// <summary>One compiled effect held at a frame of its life in edit mode, where nothing plays by itself: for the builder's pictures.</summary>
    public sealed class WeaponAccentStill : System.IDisposable
    {
        static EffekseerSystem _system;
        EffekseerHandle _handle;

        public WeaponAccentStill(Object effect, Vector2 at)
        {
            if (Application.isPlaying) throw new System.InvalidOperationException("only in edit mode");
            if (!EffekseerSystem.IsValid)
            {
                _system ??= new EffekseerSystem();
                _system.InitPlugin();
                _system.OnEnable();
            }
            var asset = (EffekseerEffectAsset)effect;
            EffekseerSystem.Instance.LoadEffect(asset);
            EffekseerSystem.Instance.renderer.disableCullingMask = true;
            _handle = EffekseerSystem.PlayEffect(asset, at);
        }

        /// <summary>Its frame of 60 a second, ready to be rendered.</summary>
        public void Show(float frame)
        {
            _handle.UpdateHandleToMoveToFrame(frame);
            EffekseerSystem.Instance.UpdateTime(1f);
            EffekseerSystem.Instance.ApplyLightingToNative();
            EffekseerSystem.Instance.UpdateRendererState();
        }

        public void Dispose() => _handle.Stop();

        /// <summary>Lets Effekseer go again, if it was started here.</summary>
        public static void Close()
        {
            if (_system == null) return;
            if (_system.enabled) { _system.OnDisable(); _system.TermPlugin(); }
            _system = null;
        }
    }
#endif

    /// <summary>An accent in the air (<see cref="WeaponAccents.Play"/>).</summary>
    public sealed class WeaponAccent
    {
        const float FadeTime = 8f / 60f;
        /// <summary>A move seen this near its last frame ran to its end: the picture can skip a few frames of the fight.</summary>
        const int Slack = 4;

        EffekseerHandle _handle;
        readonly Color _tint;
        readonly Fighter _owner;
        readonly MoveDef _move;
        int _frame;
        bool _over;
        float _fade = -1f;

        internal WeaponAccent(EffekseerHandle handle, Color tint, Fighter owner)
        {
            _handle = handle;
            _tint = tint;
            _owner = owner;
            _move = owner != null && owner.IsAttacking ? owner.move : null;
            _frame = owner != null ? owner.moveFrame : 0;
        }

        /// <summary>It is still on show.</summary>
        public bool Live => EffekseerSystem.IsValid && _handle.exists;

        /// <summary>Takes it along with the drawing: the blade, the fist.</summary>
        public void MoveTo(Vector2 at) { if (Live) _handle.SetLocation(at); }

        /// <summary>Lets it go: it fades and is gone 8 frames later.</summary>
        public void Stop() { if (_fade < 0f) _fade = 0f; }

        /// <summary>Takes it away at once.</summary>
        public void Cut() { if (Live) _handle.Stop(); }

        /// <summary>One rendered frame. False when it is over.</summary>
        internal bool Step(float dt)
        {
            if (!Live) return false;
            if (_fade < 0f && BrokenOff()) _fade = 0f;
            if (_fade < 0f) return true;
            _fade += dt;
            if (_fade >= FadeTime) { Cut(); return false; }
            var c = _tint;
            c.a *= 1f - _fade / FadeTime;
            _handle.SetAllColor(c);
            return true;
        }

        /// <summary>
        /// Its move is broken off, by the measure the hooks have (WeaponFx.MoveEnd): somebody struck him out of it, or he left it before its last blow was
        /// through. A move that ran on into its recovery, its end or the next blow of its string leaves the accent to fade as it was authored.
        /// </summary>
        bool BrokenOff()
        {
            if (_move == null || _over || _owner == null) return false;
            if (_owner.IsAttacking && _owner.move == _move && _owner.moveFrame >= _frame) { _frame = _owner.moveFrame; return false; }
            _over = true;
            if (_frame >= _move.total - Slack) return false;
            if (_owner.state is FState.Hitstun or FState.Launched or FState.Down or FState.Thrown or FState.KO) return true;
            int last = -1;
            foreach (var w in _move.hits) last = Mathf.Max(last, w.to);
            return _frame < last;
        }
    }

    public partial class Vfx
    {
        // Longer than any accent: what a pause or a lost handle leaves behind goes with it.
        const float AccentLife = 4f;

        sealed class AccentFx : Fx
        {
            public WeaponAccent accent;
            float _at;

            public override void Tick(float u)
            {
                float dt = t - _at;
                _at = t;
                if (!accent.Step(dt)) t = life;
            }

            public override void Kill() => accent.Cut();
        }

        internal void Hold(WeaponAccent accent, bool real) => _live.Add(new AccentFx { accent = accent, life = AccentLife, unscaled = real });
    }
}
