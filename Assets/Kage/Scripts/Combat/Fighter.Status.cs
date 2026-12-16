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
    /// <item><b>Poison</b> (<see cref="Poison"/>): a timer that only ever refreshes to the longer of the two (the JS max(current, new)); every
    /// <see cref="PoisonTickFrames"/> it takes <see cref="PoisonPerTick"/> health and it never takes the last point (it stops at 1).</item>
    /// <item><b>The lotus bind</b> (<see cref="TryBind"/>): a ground-only restraint. The fighter's move is cancelled, it stands in hit-stun with no
    /// sideways motion and no control, and no blow but the binder's own finisher (laid after the release) can touch it. Full Rage breaks it:
    /// Special (X) while bound releases the fighter, staggers and pushes the binder and starts the rage art. A binder that falls, or a bind
    /// that outlives its time, releases it; <see cref="ReleaseBind"/> tells the binder how it ended.</item>
    /// </list>
    /// </summary>
    public partial class Fighter
    {
        // ---------------------------------------------------------------- poison
        /// <summary>Poison ticks every 0.25 s (15 frames), as the JS boundary.</summary>
        public const int PoisonTickFrames = 15;

        /// <summary>Frames of poison left (0 = none).</summary>
        public int PoisonLeft { get; private set; }
        /// <summary>Health each tick takes while poisoned.</summary>
        public float PoisonPerTick { get; private set; }
        /// <summary>The fighter whose dart, trap or mist poisoned this one (null when none).</summary>
        public Fighter PoisonedBy { get; private set; }
        int _poisonClock;

        /// <summary>The cue a poison tick plays at the chest (registered by the fight that poisons: Akari's jade bubble). Null: none.</summary>
        public static string PoisonTickCue;

        /// <summary>
        /// Poisons the fighter for at least <paramref name="frames"/> frames (refreshes to the longer of what is left and this), taking
        /// <paramref name="perTick"/> health every <see cref="PoisonTickFrames"/>. A knocked-out fighter is not poisoned.
        /// </summary>
        public void Poison(int frames, float perTick, Fighter by)
        {
            if (state == FState.KO || frames <= 0 || perTick <= 0f) return;
            if (PoisonLeft <= 0) _poisonClock = 0;
            PoisonLeft = Mathf.Max(PoisonLeft, frames);
            PoisonPerTick = Mathf.Max(PoisonLeft > frames ? PoisonPerTick : 0f, perTick);
            PoisonedBy = by;
        }

        /// <summary>Ends any poison at once (a new round, a cleanup).</summary>
        public void CurePoison()
        {
            PoisonLeft = 0;
            _poisonClock = 0;
            PoisonedBy = null;
        }

        void PoisonTick()
        {
            if (PoisonLeft <= 0) return;
            if (state == FState.KO) { CurePoison(); return; }
            PoisonLeft--;
            if (++_poisonClock < PoisonTickFrames) return;
            _poisonClock = 0;
            float floor = Mathf.Max(1f, healthFloor);
            if (health > floor) health = Mathf.Max(floor, health - PoisonPerTick);      // never the last point (JS: stops at 1)
            if (PoisonTickCue != null && rig != null)
                EffectCues.Play(PoisonTickCue, rig.World(B.Chest, Vector2.zero), new CueArgs { owner = PoisonedBy, scale = 1f, follow = transform, muteSound = true });
        }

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
        /// and only when it can be held (not down, launched, thrown, in a rage art or already bound). <paramref name="ended"/> is told how it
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
            bool rage = Has(CharacterFlags.CanRageArt) && meter >= 100f;
            if (rage && !_bindPrompted)
            {
                _bindPrompted = true;
                KageGame.I?.Hud?.Float(Pos + Vector2.up * 2.3f, "SPECIAL: BREAK THE LOTUS", new Color(1f, 0.62f, 0.8f), 0.9f);
            }
            if (rage && inp.x)
            {
                ReleaseBind(BindEnd.Broken);
                _stun = 0;
                SetState(FState.Idle);
                if (by.rb != null)
                {
                    by.Stagger(BindBreakStagger);
                    by.rb.linearVelocity = new Vector2(Mathf.Sign(by.Pos.x - Pos.x) * BindBreakPush, by.rb.linearVelocity.y);
                }
                inp = default;
                StartRageArt();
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

        // Petal Rain shares an id with Blood Sun. Only the live fan choreography locks attacks.
        // Derive the lock from the caster so an interruption or reset releases it on the same frame.
        internal bool CastingPetalRain => IsAttacking && move == AkariFight.Requiem && moveFrame < AkariFight.RainOpening && health > 0f;

        internal void PushFromPetalRain(Fighter caster)
        {
            _presses.Clear();
            if (state is FState.KO or FState.Down or FState.Launched or FState.Thrown or FState.Ultimate or FState.Intro or FState.Victory) return;
            float away = Pos.x == caster.Pos.x ? caster.facing : Mathf.Sign(Pos.x - caster.Pos.x);
            Stagger(24);
            rb.linearVelocity = new Vector2(away * 4.7f, 0f);
        }

        void PetalRainTick(ref FrameInput inp)
        {
            if (opponent == null || !opponent.CastingPetalRain) return;
            // Read Rage before stripping attack buttons. A failed attempt must never queue a kunai,
            // a riposte or a combo for the opening. Movement, evasion and guard remain available.
            bool counter = inp.x && (inp.dy < 0 || (!FairT.rageRequiresDown && input is not AIInputSource)) && RageArtReady;
            inp.p = inp.k = inp.s = inp.x = false;
            inp.ability = 0;
            if (!counter) return;

            inp = default;
            _stun = 0;
            rb.linearVelocity = Vector2.zero;
            SetFacing(opponent.Pos.x - Pos.x, true);
            StartRageArt();
        }

        /// <summary>Apply status effects before any attack input enters the buffer.</summary>
        void StatusTick(ref FrameInput inp)
        {
            BindTick(ref inp);
            PetalRainTick(ref inp);
            PoisonTick();
        }

        /// <summary>A new round: no poison, no bind (the binder is not told: its fight is being reset too).</summary>
        void ResetStatus()
        {
            CurePoison();
            BoundLeft = 0;
            BoundBy = null;
            _bindEnded = null;
        }
    }
}
