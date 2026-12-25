using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Kage's katana in ink (SAN-180): the Prototype's strokes and impacts (<see cref="InkImpact"/>), while he is drawn from his sprites with a
    /// katana in hand. Each strike of the drawn clip starts a stroke on the drawn blade, or on the hand or foot that strikes, and his blows that
    /// land or are guarded and his parries show the Prototype's impacts in place of the generic bursts. It only draws: hitstop, shake, flashes
    /// and sound stay the fight's. His other weapons leave the same strokes, and keep the impacts of their own look (<see cref="WeaponLook"/>). Strokes run on the fighter's own time, so a hitstop holds them; impacts run on real time, as the game's
    /// other contact effects do.
    /// </summary>
    public sealed class KageInk
    {
        /// <summary>A strike's stroke, one of his blows landing, and one being guarded. His parry has its own cue (<see cref="Fighter.ParryCue"/>).</summary>
        public const string StrokeCue = "VFX_Kage_InkStroke", HitCue = "VFX_Kage_InkHit", GuardCue = "VFX_Kage_InkGuard";

        // Over every fighter and his trails, and behind them all for the far half of a spin. Vfx.Order is above both.
        const int Front = 2600, Behind = 800;
        // Crown Wheel's second beat paints two strokes a few frames apart, and a quick chain starts one before the last has gone.
        const int Strokes = 6;

        static Material _ink, _radiance;
        static Texture2D _bristles;

        readonly Fighter _f;
        InkImpact _fx;
        int _entry = -1, _next;             // the state entry the strikes are counted in, and the next one to paint
        SpriteClip _clip;                   // of the live stroke, with its strike exposure
        SpriteClip _shown;                  // the clip on show then: _clip, but for a kick in a weapon's clip
        int _strike;
        bool _both;
        float _exposure;

        internal KageInk(Fighter f) => _f = f;

        /// <summary>Reads the paint (the splash's preload does, so his first cut doesn't wait for it).</summary>
        public static void Load()
        {
            if (_ink == null) _ink = Resources.Load<Material>("Kage/Ink/Ink");
            if (_radiance == null) _radiance = Resources.Load<Material>("Kage/Ink/Radiance");
            if (_bristles == null) _bristles = Resources.Load<Texture2D>("Kage/Ink/Bristles");
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            EffectCues.Register(StrokeCue, (Vector2 pos, in CueArgs a) => a.owner?.Ink?.Stroke());
            EffectCues.Register(HitCue, (Vector2 pos, in CueArgs a) => a.owner?.Ink?.Hit(pos));
            EffectCues.Register(GuardCue, (Vector2 pos, in CueArgs a) => a.owner?.Ink?.Guard(pos));
        }

        // Made at the first stroke that is shown, so a fight nobody sees has none. Beside the fighter, as his trails are.
        InkImpact Fx
        {
            get
            {
                if (_fx != null) return _fx;
                Load();
                var go = new GameObject("KageInk");
                go.transform.SetParent(_f.transform.parent, false);
                // Awake builds the meshes. Give it the materials, draw orders and pool size before it runs.
                go.SetActive(false);
                _fx = go.AddComponent<InkImpact>();
                _fx.ink = _ink;
                _fx.radiance = _radiance;
                _fx.bristles = _bristles;
                _fx.strokes = Strokes;
                _fx.front = Front;
                _fx.behind = Behind;
                go.SetActive(true);
                return _fx;
            }
        }

        /// <summary>After his picture is drawn: <paramref name="dt"/> is his own time since the last one, <paramref name="real"/> the real time.</summary>
        internal void Draw(float dt, float real)
        {
            if (_fx != null) _fx.Advance(dt, real);
            Paint(_f.Sprites.Clip, _f.Sprites.Exposure);
            Follow();
        }

        // Starts the stroke of each strike the clip has reached in this move.
        void Paint(SpriteClip clip, float exposure)
        {
            if (_entry != _f.StateEntries) (_entry, _next) = (_f.StateEntries, 0);
            if (!_f.IsAttacking) return;
            // a palm drawn for a throw or a kunai strikes nothing. A finisher's move has no hit windows, but its kicks land
            bool finisher = clip.attackType == "kick" && Finishers.IsFinisher(_f.move.id);
            if (clip.Unarmed && (_f.move.isThrow || (_f.move.hits.Count == 0 && !finisher))) return;
            bool own = _f.OwnsStroke(_f.move);          // his weapon draws this move's strokes itself (WeaponFx.OwnStroke)
            for (; _next < clip.strikes.Length && exposure >= clip.strikes[_next]; _next++)
            {
                if (own) continue;
                (_shown, _strike) = (clip, clip.strikes[_next]);
                _clip = clip.ByLimb(_strike) ? clip.AsKick : clip;
                _exposure = Mathf.Min(exposure, _strike + 1.99f);
                if (_next + 1 < clip.strikes.Length) _exposure = Mathf.Min(_exposure, clip.strikes[_next + 1] - .01f);
                EffectCues.Play(StrokeCue, _f.Sprites.Contact, new CueArgs { owner = _f, dir = new Vector2(_f.facing, 0f) });
            }
        }

        void Stroke()
        {
            var sprites = _f.Sprites;
            Fx.Fit(SpriteClips.KageSize * sprites.Scale);
            var spec = StrokeSpec.Of(_clip, _strike, sprites.Stands, _f.rig.facing, sprites.Scale);
            var look = WeaponLook.For(_f.WeaponId);
            bool main = false, off = false;
            if (_f.Dual && !_clip.Unarmed)
                foreach (var e in _f.move.fx)
                {
                    main |= e.kind == FxKind.TrailBlade;
                    off |= e.kind == FxKind.TrailBladeN;
                }
            // The rig's near hand need not be the sheet's left hand. A lone cut follows the drawing's contact.
            var drawing = _clip.images[_clip.At(_strike)];
            _both = main && off && drawing.Off_Tip is { Length: 2 };
            bool left = !_clip.Unarmed && drawing.Off_Tip is { Length: 2 } other &&
                drawing.contact[0] == other[0] && drawing.contact[1] == other[1];
            if (_both) Fx.BeginSweep(spec, look, _clip, _strike, _exposure, sprites.Scale, true);
            Fx.BeginSweep(spec, look, _clip, _strike, _exposure, sprites.Scale, !_both && left);
        }

        // Stop depositing paint on recovery or interruption. Each older stroke fades where it ended.
        void Follow()
        {
            if (_fx == null || !_fx.StrokeVisible || !_f.IsAttacking || _next == 0 || _f.OwnsStroke(_f.move)) return;
            var sprites = _f.Sprites;
            if (sprites.Clip != _shown || sprites.Exposure < _strike || sprites.Exposure >= _strike + 2) return;
            _fx.Trace(_clip, sprites.Exposure, sprites.Stands, _f.rig.facing, sprites.Scale, _both);
        }

        /// <summary>
        /// One of his blows landed or was guarded at <paramref name="at"/>. True when the ink shows it, so the generic burst doesn't: a blow of the
        /// move he is playing, not a kunai, a Crescent or a throw. <paramref name="shown"/>: his weapon has shown the contact itself, so only the stroke is
        /// painted here.
        /// </summary>
        internal bool Contact(in HitInfo info, bool guarded, Vector2 at, bool shown = false)
        {
            var move = _f.IsAttacking ? _f.move : null;
            if (move == null || move.isThrow || info.origin != HitOrigin.Melee || !move.hits.Contains(info.w)) return false;
            // The blow is settled before this frame is drawn, and its hitstop holds what the frame shows: the stroke has to be there.
            var (clip, exposure) = _f.Sprites.Shows(move);
            Paint(clip, exposure);
            // another weapon keeps the impact of its own look: water, stone, embers
            if (shown || !SpriteRoster.KatanaInHand(_f)) return false;
            EffectCues.Play(guarded ? GuardCue : HitCue, at, new CueArgs { owner = _f, dir = new Vector2(_f.facing, 0f) });
            return true;
        }

        void Hit(Vector2 at)
        {
            Fx.Fit(SpriteClips.KageSize * _f.Sprites.Scale);
            Fx.Complete();
            Fx.Hit(at);
        }

        // The sparks of a guarded blow fly back at him.
        void Guard(Vector2 at)
        {
            Fx.Fit(SpriteClips.KageSize * _f.Sprites.Scale);
            Fx.Complete();
            Fx.Guard(at, -_f.facing, false);
        }

        internal void Parry(Vector2 at)
        {
            Fx.Fit(SpriteClips.KageSize * _f.Sprites.Scale);
            Fx.Guard(at, _f.facing, true);
        }

        /// <summary>A frame the hitstop holds: only the impacts play on.</summary>
        internal void Hold(float real) { if (_fx != null) _fx.Advance(0f, real); }

        /// <summary>Takes all of it off the screen at once.</summary>
        internal void Clear() { if (_fx != null) _fx.Clear(); }

        internal void Remove()
        {
            if (_fx == null) return;
            _fx.Free();
            MeshKit.DestroySafe(_fx.gameObject);
            _fx = null;
        }
    }
}
