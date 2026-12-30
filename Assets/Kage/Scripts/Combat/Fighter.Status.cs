using UnityEngine;

namespace Kage
{
    /// <summary>How a lotus bind ended (<see cref="Fighter.ReleaseBind"/>): its time ran out, Rage broke it, or a fail-safe let it go.</summary>
    public enum BindEnd
    {
        /// <summary>It held for its whole time: the binder's finisher follows.</summary>
        Expired,
        /// <summary>Full Rage broke it (Special while bound).</summary>
        Broken,
        /// <summary>A fail-safe released it without damage: the binder fell, a phase changed, the fighter left the hold, a new round.</summary>
        Cancelled,
    }

    /// <summary>
    /// Status effects a fighter can carry (ADR-0013; Akari's fight, docs/akari-fans-combat.md). They are off until a move puts them on, so no
    /// other fight changes.
    /// <list type="bullet">
    /// <item><b>The lotus bind</b> (<see cref="TryBind"/>): a ground-only restraint. The fighter's move is cancelled, it stands in hit-stun with no
    /// sideways motion and no control, and no blow but the binder's own finisher (laid after the release) can touch it. Full Rage breaks it:
    /// Special (X) while bound spends the whole meter, releases the fighter and staggers and pushes the binder. A binder that falls, or a bind
    /// that outlives its time, releases it; <see cref="ReleaseBind"/> tells the binder how it ended.</item>
    /// <item><b>The cage</b> (<see cref="Cage"/>): two walls of his own, a few steps apart, and nothing else. Everything he can do he can do in it. Whoever shut him in lets him out
    /// (<see cref="Uncage"/>).</item>
    /// </list>
    /// </summary>
    public partial class Fighter
    {
        // ---------------------------------------------------------------- the lotus bind
        /// <summary>The fighter holding this one bound (null when free).</summary>
        public Fighter BoundBy { get; private set; }
        /// <summary>Frames of the bind left, and its whole length.</summary>
        public int BoundLeft { get; private set; }
        public int BoundTotal { get; private set; }
        public bool IsBound => BoundLeft > 0;
        System.Action<Fighter, BindEnd> _bindEnded;
        bool _bindPrompted;

        /// <summary>Full Rage breaks the bind: the binder reels this long (1.2 s baseline) and is pushed away at this speed (220 JS px/s).</summary>
        public const int BindBreakStagger = 72;
        public const float BindBreakPush = 220f / 115f;

        /// <summary>
        /// Binds the fighter for <paramref name="frames"/> frames. Only on the ground (an airborne fighter keeps its momentum and evades the bind)
        /// and only when it can be held (not down, launched, thrown or already bound). <paramref name="ended"/> is told how it
        /// ended: (this fighter, how). True when it took hold.
        /// </summary>
        public bool TryBind(Fighter by, int frames, System.Action<Fighter, BindEnd> ended)
        {
            if (frames <= 0 || IsBound || !Grounded) return false;
            if (state is FState.KO or FState.Down or FState.Launched or FState.Thrown or FState.Ultimate or FState.Intro or FState.Victory) return false;
            Stagger(frames + 4);
            BoundBy = by;
            BoundLeft = BoundTotal = frames;
            _bindEnded = ended;
            _bindPrompted = false;
            return true;
        }

        /// <summary>
        /// Lets the fighter go, <paramref name="how"/> it ended. The protection ends at once and the binder is told (its finisher on
        /// <see cref="BindEnd.Expired"/>, else the cleanup of its seal). A fighter that is not bound is left alone.
        /// </summary>
        public void ReleaseBind(BindEnd how)
        {
            if (!IsBound) return;
            var ended = _bindEnded;
            BoundLeft = 0;
            BoundBy = null;
            _bindEnded = null;
            if (state == FState.Hitstun) _stun = Mathf.Min(_stun, 6);
            ended?.Invoke(this, how);
        }

        /// <summary>One frame of the bind, with the frame's input: holds the fighter still and reads the Rage break. Clears the input it ate.</summary>
        void BindTick(ref FrameInput inp)
        {
            if (!IsBound) return;
            var by = BoundBy;
            // fail-safes: the fighter or the binder fell, or something else took the fighter out of the hold
            if (state == FState.KO || by == null || by.state == FState.KO || by.health <= 0f || state != FState.Hitstun)
            {
                ReleaseBind(BindEnd.Cancelled);
                return;
            }
            bool rage = isPlayer && meter >= 100f;
            if (rage && !_bindPrompted)
            {
                _bindPrompted = true;
                KageGame.I?.Hud?.Float(Pos + Vector2.up * 2.3f, "SPECIAL: BREAK THE LOTUS", new Color(1f, 0.62f, 0.8f), 0.9f);
            }
            if (rage && (inp.x || inp.rage))
            {
                meter = 0f;
                ReleaseBind(BindEnd.Broken);
                _stun = 0;
                SetState(FState.Idle);
                if (by.rb != null)
                {
                    by.Stagger(BindBreakStagger);
                    by.rb.linearVelocity = new Vector2(Mathf.Sign(by.Pos.x - Pos.x) * BindBreakPush, by.rb.linearVelocity.y);
                }
                inp = default;
                return;
            }
            inp = default;
            _stun = Mathf.Max(_stun, 2);
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            if (--BoundLeft <= 0)
            {
                BoundLeft = 1;          // ReleaseBind reads IsBound
                ReleaseBind(BindEnd.Expired);
            }
        }

        // ---------------------------------------------------------------- the cage
        float _cageLeft, _cageRight;

        /// <summary>Who has shut this fighter in (null when nobody has).</summary>
        public Fighter CagedBy { get; private set; }

        /// <summary>
        /// He can't get out of the cage he stands in: its sides are his walls (Hannya's Prison). It is no bind. He walks, guards, parries, dodges, jumps and strikes in it as anywhere, and
        /// blows reach him. A rage art of his own takes no notice of it.
        /// </summary>
        public bool Caged => CagedBy != null && _art == null && state != FState.KO;

        /// <summary>Shuts him in between two places on the floor, until <see cref="Uncage"/>. Whoever does it has to let him go again: when it is over, and when he who did it falls.</summary>
        public void Cage(Fighter by, float left, float right)
        {
            if (by == null || state == FState.KO || right <= left) return;
            (CagedBy, _cageLeft, _cageRight) = (by, left, right);
        }

        public void Uncage() => CagedBy = null;

        /// <summary>
        /// Whatever holds him reeling lets go after this many more frames, and every way out of it is open then: a counter of a boss's stance that is answered in his face has to leave him
        /// the time to answer back (Sakura Reversal).
        /// </summary>
        internal void ReelNoLongerThan(int frames)
        {
            if (state == FState.Hitstun && !GuardBroken) _stun = Mathf.Min(_stun, Mathf.Max(1, frames));
        }

        /// <summary>
        /// In Akari's Tenfold Judgment, up to her landing. Read from her move, so whatever ends it, and a new round, lets go on the same frame. While it holds, what Kage presses to strike
        /// is discarded but for his rage art, and nothing he turns aside ends it.
        /// </summary>
        public bool CastingRequiem => health > 0f && AkariFight.InRequiem(this);

        /// <summary>As her rings go up: he is carried back without damage and what he had pressed is forgotten.</summary>
        internal void PushedByRequiem(Fighter caster)
        {
            _presses.Clear();
            _rageBuf = 99;
            if (state is FState.KO or FState.Down or FState.Launched or FState.Thrown or FState.Ultimate or FState.Intro or FState.Victory) return;
            float away = Pos.x == caster.Pos.x ? caster.facing : Mathf.Sign(Pos.x - caster.Pos.x);
            Stagger(24);
            rb.linearVelocity = new Vector2(away * 4.7f, 0f);
        }

        void RequiemTick(ref FrameInput inp)
        {
            if (opponent == null || !opponent.CastingRequiem) return;
            // A press during it must never queue a kunai, a riposte or a combo for the opening. Movement, evasion, guard and the rage art remain.
            inp.p = inp.k = inp.s = inp.x = false;
            inp.ability = 0;
        }

        /// <summary>Apply status effects before any attack input enters the buffer.</summary>
        void StatusTick(ref FrameInput inp)
        {
            BindTick(ref inp);
            RequiemTick(ref inp);
        }

        /// <summary>A new round: no cage, no bind (the binder is not told: its fight is being reset too).</summary>
        void ResetStatus()
        {
            BoundLeft = 0;
            BoundBy = null;
            _bindEnded = null;
            Uncage();
        }
    }
}
