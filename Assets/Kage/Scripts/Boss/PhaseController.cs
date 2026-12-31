namespace Kage
{
    /// <summary>
    /// Runs a boss's phases (SAN-102, ADR-0008). One is attached to every fighter whose <see cref="CharacterDef.bossId"/> is set
    /// (<see cref="FightBuilder.Spawn(CharacterDef,int,IInputSource)"/>) and ticked by the fight loop after each frame's hits, projectiles and
    /// hazards have resolved. It compares the boss's health fraction with the next phase's <see cref="PhaseDef.at"/>: at or below it, the phase
    /// opens (a hit that crosses two thresholds opens both, in order). Phases only go forward; a new round (<see cref="Fighter.ResetForRound"/>)
    /// starts again from the first.
    /// <para>
    /// Entering a phase changes only what the fighter already exposes, so there is no second combat path: the enabled ability ids
    /// (<see cref="Fighter.SetEnabledAbilities"/>), the AI's profile and <c>aggressive</c> flag (<see cref="AIInputSource.SetProfile"/>), the
    /// speed, move rate and damage multipliers, the character flags (<see cref="Fighter.Flags"/>), the ability cooldown scale
    /// (<c>berserk</c>) and <see cref="Fighter.SecondWaveDelay"/>. It then publishes <see cref="CombatEventType.BossPhaseChanged"/>.
    /// A phase may hold one move back for the last of his health (<see cref="PhaseDef.lastStand"/>). It is no phase of its own.
    /// A boss driven by a player input (no AI) still gets everything but the AI's two settings.
    /// </para>
    /// </summary>
    public sealed class PhaseController
    {
        /// <summary>JS: a berserk phase cools abilities down in 0.7 of the time.</summary>
        public const float BerserkCooldownMul = 0.7f;

        readonly Fighter _f;
        bool _announced;
        int _deferredEntry = -1;

        public BossDef Boss { get; }

        /// <summary>The current phase index (0 = the first).</summary>
        public int Index { get; private set; }

        public PhaseDef Current => Boss.phases[Index];

        /// <summary>
        /// True once he is in the phase's stance (<see cref="PhaseDef.stance"/>): at once, or from the first frame of the entry move that shows him
        /// taking it. Until then he has the last phase's drawings, and nothing of the new phase may be played.
        /// </summary>
        public bool InStance { get; private set; } = true;
        /// <summary>The phase he is still seen in: the open one, or until its entry move begins the one he had before it. One blow may take him past two.</summary>
        public int Worn => InStance ? Index : WornBefore;
        /// <summary>The phase he was seen in before the open one: what its entry move turns him out of.</summary>
        public int WornBefore { get; private set; }
        MoveDef _stanceMove;

        /// <summary>Draws him in his stance. The entry move waits until he can act, so the stance waits for it.</summary>
        void TickStance()
        {
            if (!InStance && _deferredEntry < 0 && (_f.move == _stanceMove && _f.IsAttacking || _f.ForcedMove != _stanceMove)) InStance = true;
            if (_f.Sprites == null || !InStance) return;
            var set = _f.Sprites.Set.InStance(Current.stance);
            if (set != _f.Sprites.Set) _f.DrawFrom(set);
        }
        public int Count => Boss.phases.Count;

        /// <summary>
        /// Optional hook invoked when a new phase (&gt;= 1) opens. Return true to pause the fight for a phase-transition dialogue first and
        /// defer the phase's wind, <see cref="PhaseDef.onEnter"/> VFX and <see cref="PhaseDef.enterMove"/> until <see cref="PlayDeferredEntry"/> is called.
        /// </summary>
        public System.Func<int, bool> OnPhaseDeferred;

        /// <summary>True while a phase's wind, <see cref="PhaseDef.onEnter"/> VFX and <see cref="PhaseDef.enterMove"/> are waiting on dialogue to finish.</summary>
        public bool HasDeferredEntry => _deferredEntry >= 0;

        public PhaseController(Fighter fighter, BossDef boss)
        {
            _f = fighter;
            Boss = boss;
            Apply(0);
        }

        /// <summary>The AI behind the fighter's input (directly, or as a scripted input's fallback); null for a player.</summary>
        AIInputSource Ai => AIInputSource.Of(_f);

        /// <summary>
        /// Opens every phase the boss's health has fallen into. The first call after a reset publishes the first phase's
        /// event, so a listener sees "phase 0" as the fight's first boss event. A boss with no health left opens no new phase.
        /// </summary>
        public void Tick()
        {
            if (!_announced)
            {
                _announced = true;
                Publish();
            }
            if (_f.state == FState.KO && IsSubBoss(Boss.id)) { ClearAway(); return; }
            TickWind();
            TickStance();
            if (_f.health <= 0f || _f.maxHealth <= 0f) return;
            float fraction = _f.health / _f.maxHealth;
            while (Index + 1 < Count && fraction <= Boss.phases[Index + 1].at)
            {
                int next = Index + 1;
                bool defer = OnPhaseDeferred != null && OnPhaseDeferred(next);
                Apply(next, triggerVisuals: !defer);
                if (defer)
                {
                    WaitForStance(Current.enterMove);
                    _deferredEntry = next;
                    Publish();
                    break;
                }
                var enter = Current.enterMove;
                WaitForStance(enter);
                if (enter != null) _f.QueueForcedMove(enter);         // a later phase's entry replaces an earlier one still waiting
                Publish();
            }
            TickLastStand();
        }

        /// <summary>True once the phase's last stand (<see cref="PhaseDef.lastStand"/>) is under way or over: it does not come twice.</summary>
        public bool LastStandSpent { get; private set; }

        /// <summary>Forces the phase's one last move once he is hurt enough, after whatever the phase opened with. It is spent when nothing can stop it any more.</summary>
        void TickLastStand()
        {
            var move = Current.lastStand;
            if (move == null || LastStandSpent || HasDeferredEntry || _f.health > (float)(_f.maxHealth * Current.lastStandAt)) return;     // the cast: the product may be kept finer than the health it is held against
            if (_f.IsAttacking && _f.move == move) { LastStandSpent = move.Invulnerable(_f.moveFrame); return; }
            if (InStance && _f.ForcedMove == null && !(_f.IsAttacking && _f.move == Current.enterMove)) _f.QueueForcedMove(move);
        }

        /// <summary>One of those on the three acts' ladders. Neither Raikon nor Akari is.</summary>
        static bool IsSubBoss(string id)
        {
            foreach (var tier in ActTwoSubBossLadder.Ladder) if (tier.id == id) return true;
            foreach (var tier in ActThreeSubBossLadder.Ladder) if (tier.id == id) return true;
            return SubBossTier.For(id) != null;
        }

        /// <summary>A beaten sub-boss takes what he threw and laid with him: his wave used to fly on, and could still kill the Kage who had won.</summary>
        void ClearAway()
        {
            if (_f.ctx == null) return;
            foreach (var h in _f.ctx.Hazards.ToArray()) if (h != null && h.Owner == _f) h.Kill();
            foreach (var p in _f.ctx.Projectiles.ToArray()) if (p != null && p.Owner == _f) p.Kill();
        }

        void WaitForStance(MoveDef enter)
        {
            _stanceMove = enter;
            InStance = enter == null || Current.stance == null;
        }

        /// <summary>Plays the deferred phase wind, <see cref="PhaseDef.onEnter"/> VFX and <see cref="PhaseDef.enterMove"/> once the phase dialogue ends.</summary>
        public void PlayDeferredEntry()
        {
            if (_deferredEntry < 0 || _deferredEntry >= Count) return;
            int idx = _deferredEntry;
            _deferredEntry = -1;
            var p = Boss.phases[idx];
            StartWind(p, false);
            p.onEnter?.Invoke(_f, idx);
            if (p.enterMove != null) _f.QueueForcedMove(p.enterMove);
        }

        // ---- the phase's wind (FighterRig.wind on both rigs), ramped in ----
        Wind _windFrom, _windTo;
        int _windAge, _windFrames;

        /// <summary>The wind the phase is blowing now (mid-ramp: between the last phase's and this one's), in world space.</summary>
        public Wind WindNow => _windFrames <= 0 || _windAge >= _windFrames ? _windTo : LerpWind(_windFrom, _windTo, _windAge / (float)_windFrames);

        void StartWind(PhaseDef p, bool instant)
        {
            if (p.wind == null) return;
            var w = p.wind.Value;
            float face = _f.facing >= 0f ? 1f : -1f;
            w.steady = new UnityEngine.Vector2(w.steady.x * face, w.steady.y);
            _windFrom = instant ? w : WindNow;
            _windTo = w;
            _windAge = 0;
            _windFrames = instant ? 0 : p.windRampFrames;
            SetWind(WindNow);
        }

        void TickWind()
        {
            if (_windFrames <= 0 || _windAge >= _windFrames) return;
            _windAge++;
            SetWind(WindNow);
        }

        void SetWind(Wind w)
        {
            if (_f.rig != null) _f.rig.wind = w;
            if (_f.opponent != null && _f.opponent.rig != null) _f.opponent.rig.wind = w;
        }

        /// <summary>Steady wind, gust and gust rate eased linearly; the seed is the target's (a calm end keeps the start's, so gusts don't jump).</summary>
        public static Wind LerpWind(Wind a, Wind b, float u)
        {
            u = UnityEngine.Mathf.Clamp01(u);
            float rateA = a.gustRate > 0f ? a.gustRate : 0.6f, rateB = b.gustRate > 0f ? b.gustRate : 0.6f;
            return new Wind
            {
                steady = UnityEngine.Vector2.Lerp(a.steady, b.steady, u),
                gust = UnityEngine.Mathf.Lerp(a.gust, b.gust, u),
                gustRate = UnityEngine.Mathf.Lerp(rateA, rateB, u),
                seed = b.IsCalm ? a.seed : b.seed,
            };
        }

        /// <summary>Back to the first phase (a new round: the boss has its health back).</summary>
        public void Reset()
        {
            _deferredEntry = -1;
            Apply(0);
            TickStance();
            _announced = false;
        }

        /// <summary>Applies phase <paramref name="index"/> at once with no entry move (tests, a dev jump to a phase).</summary>
        public void JumpTo(int index)
        {
            _deferredEntry = -1;
            Apply(UnityEngine.Mathf.Clamp(index, 0, Count - 1));
            WornBefore = UnityEngine.Mathf.Max(0, Index - 1);
            TickStance();
            Publish();
        }

        void Publish()
        {
            var ctx = _f.ctx;
            ctx?.Events.Publish(CombatEvent.BossPhaseChanged(ctx.Clock.Frame, _f, Index, Current.name));
        }

        void Apply(int index, bool triggerVisuals = true)
        {
            WornBefore = Worn;
            Index = index;
            LastStandSpent = false;
            var p = Boss.phases[index];
            var c = _f.Character;
            _stanceMove = null;
            InStance = true;
            _f.SetEnabledAbilities(p.abilities);
            _f.SpeedMul = c.speedMul * p.speedMul;
            _f.MoveRate = c.moveRate * p.moveRateMul;
            _f.DamageMul = c.damageMul * p.damageMul;
            _f.Flags = (c.flags | p.addFlags) & ~p.removeFlags;
            _f.AbilityCooldownMul = (p.berserk ? BerserkCooldownMul : 1f) * p.cooldownMul;
            _f.SecondWaveDelay = p.secondWave;
            var ai = Ai;
            if (ai != null)
            {
                if (p.aiProfile != null) ai.SetProfile(AiProfiles.Get(p.aiProfile));
                ai.aggressive = p.aggressive;
            }
            if (!triggerVisuals) return;
            StartWind(p, index == 0);
            p.onEnter?.Invoke(_f, index);
        }
    }
}
