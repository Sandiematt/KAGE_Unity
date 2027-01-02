using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Lightning Ascendant's standing look and the thunder on everything he does, one level per phase (set by each phase's <see cref="PhaseDef.onEnter"/>).
    /// The phase index is <see cref="Phase"/> (0 Pure Samurai, 1 Storm Blade, 2 Lightning Ascendant, 3 Final Overload); <see cref="Level"/> is the blade static's
    /// level (0..2, as before):
    /// <list type="bullet">
    /// <item>Level 0 (Pure Samurai): steel only: a tiny metal spark off the blade now and then. No lightning anywhere.</item>
    /// <item>Level 1 (Storm Blade): crimson arcs crawling along the blade several times a second.</item>
    /// <item>Level 2 (Lightning Ascendant, Final Overload): denser blade arcs, and the permanent red trail of his eye: a thin flat ribbon that the gale draws back from it even while he
    /// stands, so the real Raikon is told from a copy of him. Nothing crackles round his body: that is the unblockable tell's.</item>
    /// </list>
    /// On top of that, the thunder pass (docs/raikon-ascendant-vfx.md), all scaled by <see cref="Phase"/>: the standing red aura (<see cref="RaikonAura"/>),
    /// the storm in the backdrop (<see cref="RaikonSkyStorm"/>), from phase 2 lightning along the blade (and down the striking limb) through every active window and a
    /// streak of lightning along every dash, and thunder on his landed and guarded blows (<see cref="Vfx.ThunderImpact"/>); from phase 3 a heavy blow also
    /// calls a bolt down out of a cloud onto the one he hit. None of it uses a tell's shape (the three-colour rule). It draws nothing headless or once he
    /// is knocked out.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class RaikonStorm : MonoBehaviour
    {
        Fighter _f;
        float _next, _surgeT, _skyHitCd, _t;
        Ribbon _eye;
        readonly Vector2[] _eyeAt = new Vector2[EyeSteps];
        readonly float[] _eyeTime = new float[EyeSteps];
        int _eyeCount;
        const int EyeSteps = 18;
        const float EyeLasts = 0.24f, EyeLongest = 1.1f;
        CombatLab.SpriteFighterView _view;
        bool _streaking, _dashing;
        Vector2 _lastChest;
        bool _hasChest;
        Vector2 _feet;
        float _facing;
        FightContext _subscribed;

        /// <summary>The blade static's level (0..2).</summary>
        public int Level { get; private set; }

        /// <summary>The boss phase it was last set to (0..3): how much thunder everything carries.</summary>
        public int Phase { get; private set; }

        /// <summary>Whether the eye trail is lit.</summary>
        public bool EyeTrail => Level >= 2;

        /// <summary>A phase's <see cref="PhaseDef.onEnter"/>: the storm on <paramref name="f"/> at the level of phase <paramref name="phase"/>.</summary>
        public static void Enter(Fighter f, int phase)
        {
            if (f == null) return;
            var s = f.GetComponent<RaikonStorm>();
            if (s == null) s = f.gameObject.AddComponent<RaikonStorm>();
            s._f = f;
            s.Phase = Mathf.Clamp(phase, 0, 3);
            s.SetLevel(Mathf.Clamp(phase, 0, 2));
            RaikonAura.Attach(f, s.Phase);
            RaikonSkyStorm.Attach(f, s.Phase);
            // one wind for all of it, harder each phase: the sky, the streamers, what flies past, his cloth and his flames (the owner, 2026-12-29)
            StageWind.Blow(WindOf[s.Phase]);
            RaikonCloth.Attach(f);
            StormGusts.Attach(f, s.Phase);
        }

        /// <summary>How hard the stage's wind blows in each phase (<see cref="StageWind.Level"/>).</summary>
        static readonly float[] WindOf = { 0.25f, 0.52f, 0.8f, 1f };

        /// <summary>The thunder power of <paramref name="f"/>'s storm: its phase, 0 without one.</summary>
        public static int PowerOf(Fighter f)
        {
            if (f == null) return 0;
            var s = f.GetComponent<RaikonStorm>();
            return s != null ? s.Phase : RaikonAscendant.PhaseOf(f);
        }

        void SetLevel(int level)
        {
            Level = level;
            if (!EyeTrail) DropEye();
        }

        void DropEye()
        {
            _eyeCount = 0;
            if (_eye == null || _eye.Count == 0) return;
            _eye.Begin();
            _eye.End();
        }

        /// <summary>
        /// The frames of a blink that nothing can hit or touch and no blow comes out of, on which he is nowhere: the way behind his foe of Thunder Step (back in sight for the steel glint on his boot), Afterimage Feint and Mirage Severance. The move slides him
        /// there, and drawn all the way he ran across the screen. His dashes that cut (Crimson Flash, Blink Flurry, the cage's chords, the Overload) stay in sight: they can be parried.
        /// </summary>
        internal static bool Between(Fighter f) => f != null && f.IsAttacking &&
            (f.move == RaikonAscendant.ThunderStep && f.moveFrame is >= 20 and <= 27 ||
             f.move == RaikonAscendant.AfterimageFeint && f.moveFrame is >= 4 and <= 11 || f.move == RaikonAscendant.MirageSeverance && f.moveFrame is >= 28 and <= 33);

        void LateUpdate()
        {
            Draw(Time.deltaTime);
            if (_f == null || !_f.IsAttacking || _f.ctx?.Camera == null) return;
            var m = _f.move;
            bool dive = m == RaikonAscendant.BlinkFlurry2 || m == RaikonAscendant.BlinkFlurry3 && _f.moveFrame <= 24 ||
                m == RaikonAscendant.ZenithGuillotine && _f.moveFrame <= 38;
            bool dash = m == RaikonAscendant.CrimsonFlash || m == RaikonAscendant.CrimsonFlashStorm ||
                m == RaikonAscendant.TempestCage || m == RaikonAscendant.FinalOverload && _f.moveFrame >= 72;
            _f.ctx.Camera.FrameAttack(_f, dive ? 6.6f : 0f, dash ? 13f : 0f);
        }

        void Draw(float dt)
        {
            var v = Vfx.I;
            if (_f == null || v == null || _f.rig == null) return;
            using var voice = Vfx.As(_f);
            Subscribe();
            var s = _f.Sprites;
            bool between = s != null && Between(_f);
            if (s != null)
            {
                if (_view == null || _view.body != s.Body) _view = s.Body.GetComponentInParent<CombatLab.SpriteFighterView>(true);
                if (_view != null) _view.Blinked = between;
            }
            if (_f.state == FState.KO || _f.health <= 0f || _f.Vanished || s != null && (!s.Body.enabled || !s.Body.gameObject.activeInHierarchy || s.Body.forceRenderingOff && !between))
            {
                _hasChest = _dashing = _streaking = false;
                DropEye();
                return;
            }
            if (dt <= 0f) return;
            _t += dt;
            if (s != null)
            {
                if (_facing != s.Facing || (_feet - _f.Pos).sqrMagnitude > 1f)
                {
                    _hasChest = _dashing = _streaking = false;
                    DropEye();
                }
                (_feet, _facing) = (_f.Pos, s.Facing);
            }
            _skyHitCd -= dt;
            _next -= dt;
            if (between) DropEye();
            else if (_next <= 0f && !RaikonAscendant.BladeHidden(_f))
            {
                switch (Level)
                {
                    case 0: _next = Random.Range(0.45f, 0.75f); RaikonAscendant.BladeStatic(_f); break;
                    case 1: _next = Random.Range(0.18f, 0.3f); RaikonAscendant.BladeArc(_f, 1); break;
                    default: _next = Random.Range(0.09f, 0.15f); RaikonAscendant.BladeArc(_f, Random.value < 0.35f ? 2 : 1); break;
                }
            }
            _surgeT -= dt;
            if (_surgeT <= 0f)
            {
                _surgeT += 1f / 60f;
                if (_surgeT < 0f) _surgeT = 0f;
                Surge(v, between);
            }
            if (Level < 2 || between) return;
            Eye(v);
        }

        /// <summary>
        /// The trail of his eye: where it was, carried back on the wind, as one flat red ribbon that runs to a point. Thin and dim, and it never flares: the eye flash is the warning.
        /// </summary>
        void Eye(Vfx v)
        {
            if (_eye == null || _eye.renderer == null)
            {
                if (_eye != null && _eye.mesh != null) MeshKit.DestroySafe(_eye.mesh);
                _eye = new Ribbon("RaikonEyeTrail", v.transform, MeshKit.Alpha, Vfx.Order + 35);
            }
            if (_eyeCount < 2 || _t - _eyeTime[1] > 1f / 70f)          // a place 60 times a second, however fast the screen is
            {
                if (_eyeCount == EyeSteps) _eyeCount--;
                for (int i = _eyeCount; i > 0; i--) (_eyeAt[i], _eyeTime[i]) = (_eyeAt[i - 1], _eyeTime[i - 1]);
                _eyeCount++;
            }
            (_eyeAt[0], _eyeTime[0]) = (RaikonAscendant.EyePos(_f, _f.Pos + Vector2.up * 1.9f), _t);
            while (_eyeCount > 1 && _t - _eyeTime[_eyeCount - 1] > EyeLasts) _eyeCount--;
            // on a dash it is a short streak behind the eye, never a line across the stage
            float along = 0f;
            for (int i = 1; i < _eyeCount; i++) if ((along += (_eyeAt[i] - _eyeAt[i - 1]).magnitude) > EyeLongest) { _eyeCount = i; break; }
            _eye.Begin();
            for (int layer = 0; layer < 2; layer++)
            {
                _eye.Break();
                for (int i = 0; i < _eyeCount; i++)
                {
                    float age = _t - _eyeTime[i], left = 1f - age / EyeLasts;
                    // carried on by the wind as it blew when the eye was there, so no two flicks of the tail are alike
                    float then = StageWind.Now - age, gust = StageWind.Gust(_eyeAt[i].x, then);
                    Vector2 p = _eyeAt[i] + new Vector2(-_f.facing * (0.9f + 0.9f * gust) * age,
                        (0.2f + 0.35f * gust) * age + 0.036f * (Wind.Noise(83, then * 13f) - 0.5f) * (1f - left));
                    float half = 0.017f * left + (layer == 0 ? 0.011f * left : 0f);
                    _eye.Add(p + Vector2.up * half, p - Vector2.up * half, layer == 0 ? Vfx.BloodBlack : Vfx.EyeRed, layer == 0 ? Vfx.BloodBlack : Vfx.EyeRed);
                }
            }
            _eye.End();
        }

        // ------------------------------------------------------------------------------------------------ the thunder on his moves
        /// <summary>
        /// One 60 Hz step of the thunder on his moves, from phase 2. Through an active blade window an arc along the blade every other step and sparks: the swept
        /// path is the blade's own cut (<see cref="RaikonBladeTrail"/>). Through a limb's window, arcs down the striking limb. Moving faster than a run in
        /// a move (the iaijutsu, a blink, a dash), lightning strung along his way (<see cref="Vfx.DashStreak"/>); in phase 1 only the air he shears. <paramref name="between"/>: he is out of
        /// sight on a blink, and the streak alone shows where he goes.
        /// </summary>
        void Surge(Vfx v, bool between)
        {
            int p = Phase;
            int frame = Application.isPlaying ? Time.frameCount : _f.ctx?.Clock.Frame ?? 0;
            bool attacking = _f.state == FState.Attack && _f.move != null;
            _dashing = false;
            bool blade = false, limb = false;
            HitPoint part = default;
            HitWindow window = null;
            if (attacking && !between)
                foreach (var w in _f.move.hits)
                {
                    if (_f.moveFrame < w.from - 1 || _f.moveFrame > w.to + 1 || w.points == null) continue;
                    foreach (var hp in w.points)
                    {
                        if (hp == HitPoint.Blade) blade = true;
                        else if (hp is HitPoint.Fist or HitPoint.FistF or HitPoint.Hilt or HitPoint.FootN or HitPoint.ShinN or HitPoint.KneeN or HitPoint.FootF or HitPoint.ShinF)
                        {
                            limb = true;
                            part = hp;
                            window = w;
                        }
                    }
                }

            if (blade && p >= 1 && !RaikonAscendant.BladeHidden(_f))
            {
                Vector2 tip = RaikonAnchors.Blade(_f, 1f), hilt = RaikonAnchors.Hilt(_f);
                if (frame % 2 == 0)
                {
                    float t0 = Random.Range(0.15f, 0.75f), t1 = Mathf.Clamp01(t0 + Random.Range(0.15f, 0.3f));
                    v.Arc(Vector2.Lerp(hilt, tip, t0), Vector2.Lerp(hilt, tip, t1), Random.Range(0.06f, 0.1f), 0.013f + 0.002f * p);
                }
                v.Spark(Vector2.Lerp(hilt, tip, Random.Range(0.5f, 1f)), new Vector2(Random.Range(-1.5f, 1.5f), Random.Range(0.2f, 2f)), Random.value < 0.4f ? Color.white : Vfx.Crimson,
                    0.025f, Random.Range(0.15f, 0.3f));
            }

            if (limb && p >= 1)
            {
                RaikonAnchors.Limb(_f, part, window, out var a, out var b);
                v.Arc(a, b, Random.Range(0.07f, 0.11f), 0.016f);
                if (p >= 2) v.Arc(b, b + Random.insideUnitCircle * 0.3f, 0.08f, 0.012f);
            }

            Vector2 chest = RaikonAnchors.Point(_f, CombatLab.SpritePoint.Chest, _f.Pos + Vector2.up * 1.0f);
            if ((attacking || _f.state == FState.Dash) && _hasChest)
            {
                float d = (chest - _lastChest).magnitude;
                // faster than about 10 m/s in a move: an iaijutsu, a blink, a dash. What he slides on after his last blow is none
                bool spent = attacking && !between && _f.move.hits.Count > 0 && _f.moveFrame > _f.move.hits[^1].to;
                if (d > 0.16f && d < 3f && (p == 0 || !spent))
                {
                    if (p == 0)
                    {
                        // steel and speed: the air tears in long needles behind his shoulders, hips and boots
                        float y = (frame % 3) switch { 0 => 0.55f, 1 => -0.15f, _ => -0.8f } + Random.Range(-0.12f, 0.12f);
                        Vector2 way = chest - _lastChest;
                        v.ShearLine(_lastChest - way * 1.6f + Vector2.up * y, _lastChest + way * 0.3f + Vector2.up * y, 0.014f, 0.14f);
                    }
                    else
                    {
                        _dashing = true;
                        // the drag has its gouge: he slides on for half a second, and a line at his back all that time says nothing
                        if (!_streaking && _f.move != RaikonAscendant.FulminationDrag && _f.move != RaikonAscendant.FulminationDragStorm)
                        {
                            _streaking = true;
                            v.DashStreak(OnDash, 0.018f + 0.004f * p);
                        }
                    }
                    if (p >= 1 && _f.Grounded)
                        v.Spark(new Vector2(RaikonAnchors.Floor(_f).x, 0.04f), new Vector2(-_f.facing * Random.Range(1f, 3f), Random.Range(0.5f, 2f)), Vfx.Crimson, 0.028f, 0.3f);
                }
            }
            _lastChest = chest; _hasChest = true;
            if (!_dashing) _streaking = false;
        }

        // Where the streak of his dash has got to. It is over once he slows down, turns, or is gone.
        bool OnDash(out Vector2 at)
        {
            at = _lastChest;
            return _dashing && this != null && isActiveAndEnabled;
        }

        // ------------------------------------------------------------------------------------------------ thunder on his blows
        void Subscribe()
        {
            var ctx = _f.ctx;
            if (ctx == _subscribed) return;
            if (_subscribed != null) _subscribed.Events.Published -= OnEvent;
            _subscribed = ctx;
            if (ctx != null) ctx.Events.Published += OnEvent;
        }

        void OnEvent(CombatEvent e)
        {
            var v = Vfx.I;
            if (v == null || e.Source != _f || _f == null) return;
            using var voice = Vfx.As(_f);
            if (e.Type != CombatEventType.Hit && e.Type != CombatEventType.Blocked) return;
            Vector2 at = e.Contact != Vector2.zero ? e.Contact : (e.Target != null ? e.Target.Pos + Vector2.up * 1.0f : _f.Pos + new Vector2(_f.facing * 0.8f, 1f));
            Vector2 dir = e.Knockback.sqrMagnitude > 1e-4f ? e.Knockback.normalized : new Vector2(_f.facing, 0.2f);
            if (e.Type == CombatEventType.Blocked)
            {
                if (Phase >= 1) v.ThunderImpact(at, -dir, Phase - 1, false);
                return;
            }
            bool heavy = e.Knockback.magnitude > 4.5f;
            v.ThunderImpact(at, dir, Phase, heavy);
            // From phase 3 the last blow of a move, if it is heavy, calls a bolt down onto the one it hit (art only: no hit window). Not in the middle of a string, where it hid the next blow,
            // and not in the moves that bring their own storm.
            if (Phase >= 2 && heavy && _skyHitCd <= 0f && e.Target != null && _f.move != null && e.MoveId == _f.move.id && !OwnStorm(_f.move) && _f.moveFrame >= _f.move.hits[^1].from)
            {
                _skyHitCd = 1.4f;
                float x = e.Target.Pos.x;
                var ground = new Vector2(x, 0f);
                v.After(0.06f, () =>
                {
                    if (Vfx.I == null) return;
                    Vector2 top = ThunderCloud.StrikeOver(x, 0f, Phase, _f, 1.8f);
                    Vfx.I.ThunderStrike(ground, top, 0.8f, Phase - 1);
                });
            }
        }

        static bool OwnStorm(MoveDef m) => m == RaikonAscendant.HeavensVerdict || m == RaikonAscendant.TempestCage || m == RaikonAscendant.ZenithGuillotine || m == RaikonAscendant.FinalOverload;

        void OnEnable()
        {
            if (_f != null) StageWind.Blow(WindOf[Phase]);
        }

        void OnDisable()
        {
            StageWind.Blow(0f);
            _dashing = _streaking = false;
            DropEye();
            if (_view != null) _view.Blinked = false;
        }

        void OnDestroy()
        {
            if (_eye != null)
            {
                if (_eye.renderer != null) MeshKit.DestroySafe(_eye.renderer.gameObject);
                MeshKit.DestroySafe(_eye.mesh);
            }
            if (_subscribed != null) _subscribed.Events.Published -= OnEvent;
            _subscribed = null;
            StageWind.Blow(0f);
        }
    }
}
