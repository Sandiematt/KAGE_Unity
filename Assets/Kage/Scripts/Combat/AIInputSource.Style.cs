using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The foe style hook (ADR-0012, SAN-155). A character with a <see cref="FoeStyle"/> (<see cref="FoeStyles"/>, by character id) gets it
    /// when the AI is configured, with an <see cref="ActTwoReader"/> watching Kage. Each frame:
    /// <list type="bullet">
    /// <item>The reader records starts immediately. An Act II style chooses its answer after its reaction delay.</item>
    /// <item>The shared AI leaves pending and missed reads alone. A deliberate pass hands the blow back to the profile.</item>
    /// <item>on every frame the foe is free, the style's <see cref="StyleRule.everyFrame"/> rules are asked; at each decision point its other
    /// rules are asked before the shared AI decides. The first rule that fires plays its response; when none does, the shared AI decides
    /// exactly as it would with no style.</item>
    /// </list>
    /// The style rolls only on its own stream ("style/&lt;FighterId&gt;"), so a style that never fires leaves the fight, frame for frame, as it
    /// was without it; and with no style none of this runs.
    /// </summary>
    public partial class AIInputSource
    {
        /// <summary>The character's style, or null (the shared AI alone).</summary>
        public FoeStyle Style { get; private set; }
        /// <summary>Whether the shared AI's quick presses run for this foe (<see cref="FoeStyle.SharedPunish"/>; always with no style).</summary>
        bool SharedPresses => Style == null || Style.SharedPunish;
        /// <summary>The Act II reader watching Kage for this foe; null without a style.</summary>
        public ActTwoReader Reader { get; private set; }
        /// <summary>How many times one of the style's rules fired, and the name of the last one.</summary>
        public int StyleRulesFired { get; private set; }
        public string LastStyleRule { get; private set; }
        /// <summary>How many decision points the style's rules were asked at (fired or not).</summary>
        public int StyleDecisionsAsked { get; private set; }

        /// <summary>The frames a step of a style's string waits for the fighter to be able to take it before the string is dropped.</summary>
        public const int StyleStepMaxWait = 60;

        FightRandom _styleRng, _readRng;
        static FightRandom StyleStream(Fighter self, string prefix) =>
            self.ctx != null ? self.ctx.Random.Stream(prefix + self.FighterId) : new FightRandom(4321);
        readonly StyleView _view = new();
        int _gateWaited;
        // the move running when the string's latest button was pressed (null: pressed from neutral) and its frame then: a later button
        // waits for the move that press started, so two presses never land in one chain window and the string loses a link
        MoveDef _stylePressMove;
        int _stylePressFrame;

        /// <summary>Puts <paramref name="style"/> on this AI (null: none), with a fresh reader.</summary>
        public void UseStyle(FoeStyle style)
        {
            Style = style;
            _readTarget = null;
            _readAt = _airAt = -1;
            _missedRead = false;
            Reader = style != null ? new ActTwoReader() : null;
        }

        /// <summary>The slot (1-based) of ability <paramref name="id"/> on <paramref name="self"/>, 0 when it has none.</summary>
        public static int SlotOf(Fighter self, string id) => id == null ? 0 : IndexOf(self.AbilityIds, id) + 1;

        int StyleNow(Fighter self) => self.ctx != null ? self.ctx.Clock.Frame : _polls;

        StyleView View(Fighter self, Fighter opp, float dist)
        {
            _styleRng ??= StyleStream(self, "style/");
            _view.Refresh(self, opp, dist, Reader, _styleRng);
            return _view;
        }

        bool DelayedReads => Style?.UsesDelayedReads == true && !LegacyReplay && BossTuning.Current.delayedReads;
        int _readAt = -1, _airAt = -1;
        bool _missedRead, _airSuccess, _airSpent;
        Fighter _readTarget;

        float ReadChance => Mathf.Clamp01(Mathf.LerpUnclamped(BossTuning.Current.readMin,
            BossTuning.Current.readMax, Level));

        int ReadDelay()
        {
            var t = BossTuning.Current;
            return Mathf.Max(ReactionFloor, Mathf.RoundToInt(Mathf.LerpUnclamped(t.slowRead, t.fastRead, Level) * RoleReaction));
        }

        // Count the attack immediately for history, but do not ask the style until it could react.
        // A missed read spends this window. A deliberate Pass still permits the profile to answer.
        void StyleWatch(Fighter self, Fighter opp, float dist, bool waiting)
        {
            if (Style == null) return;
            int now = StyleNow(self);
            Reader.Observe(opp, now, PerWindow ? _window : null);
            if (DelayedReads)
            {
                // Timing and success rolls must not reshuffle the style's offensive choices.
                _readRng ??= StyleStream(self, "style/read/");
                if (opp != _readTarget)
                {
                    _readTarget = opp;
                    _airAt = _readAt = -1;
                    _missedRead = false;
                }
                if (opp.Grounded) _airAt = -1;
                else if (_airAt < 0 && opp.state is FState.Air or FState.Attack)
                {
                    _airAt = now + ReadDelay();
                    _airSpent = false;
                    _airSuccess = _readRng.Chance(ReadChance * BossTuning.Current.antiAirChance);
                }
                if (!opp.InAttackMove || passive || waiting)
                {
                    _readAt = -1;
                    _missedRead = false;
                    return;
                }
                if (Reader.NewBlow)
                {
                    _readAt = now + ReadDelay();
                    _missedRead = false;
                }
                if (_readAt < 0 || now < _readAt) return;
                _readAt = -1;
            }
            else if (!Reader.NewBlow) return;

            var read = passive || waiting ? BlowRead.Pass : Style.ReadBlow(View(self, opp, dist), opp.move);
            if (ReadsThrow(opp.move) && read != BlowRead.Dodge) read = BlowRead.Pass;
            int error = 0;
            if (DelayedReads && read != BlowRead.Pass)
            {
                var t = BossTuning.Current;
                float chance = ReadChance;
                if (!Style.Familiar(_view, opp.move)) chance *= t.unfamiliarMul;
                if (!_readRng.Chance(chance))
                {
                    _missedRead = true;
                    return;
                }
                int spread = Mathf.Max(0, Mathf.RoundToInt(Mathf.LerpUnclamped(t.wideError, t.narrowError, Level)));
                error = _readRng.Range(-spread, spread + 1);
            }
            Reader.Arm(read, error);
        }

        bool CanAntiAir(Fighter target) => !DelayedReads || (!_airSpent && _airSuccess && _airAt >= 0 &&
            StyleNow(target) >= _airAt && !target.Grounded && target.state is FState.Air or FState.Attack);

        bool StyleOwnsBlow => Reader != null && (Reader.OwnsCurrentAttack || (DelayedReads && (_readAt >= 0 || _missedRead)));

        /// <summary>
        /// The reader's timed answer: when the blow the style chose to answer is its lead away, raise the guard (a parry attempt or a plain guard)
        /// or start the back step. A guard already up drops for one frame first, so the press opens the parry window.
        /// </summary>
        void StyleDefend(Fighter self, Fighter opp, float dist)
        {
            if (Reader == null || !Reader.OwnsCurrentAttack || !opp.IsAttacking || opp.move == null) return;
            if (!self.Grounded || (self.Busy && self.state != FState.Blockstun)) return;
            if (!NextBlow(self, opp, dist, out int ahead, out var lvl)) return;
            var due = Reader.TakeDue(ahead);
            if (due == BlowRead.Pass) return;
            if (due == BlowRead.Dodge && self.Busy && SpamStage > 0) due = BlowRead.Guard;       // held in his string he can't step yet, and would only open his guard for the next cut
            _plan.Clear(); _curLeft = 0; _comboLeft = 0;
            if (due == BlowRead.Dodge)
            {
                DropGuard();
                Evade(self, opp, style: true);
                return;
            }
            if (lvl == HitLevel.Unblockable || opp.move.isThrow) return;      // no guard stops it
            _parryTry = due == BlowRead.Parry && (!PerWindow || !self.GuardHeld || ahead > 1);
            _parryWait = 0;
            _stance = false;
            _stanceRepress = self.GuardHeld && (_parryTry || !PerWindow) ? 1 : 0;
            _guardFrames = GuardDuration(opp, ahead);
            _guardLow = lvl == HitLevel.Low;
        }

        /// <summary>
        /// Asks the style's rules (the every-frame ones, or those of a decision point) in order; the first whose situation holds, whose response
        /// can start, that is off its cooldown and whose chance rolls plays its response. True when one fired.
        /// </summary>
        bool StyleRules(Fighter self, Fighter opp, float dist, bool everyFrame)
        {
            if (Style == null) return false;
            var v = View(self, opp, dist);
            int now = StyleNow(self);
            if (!everyFrame) StyleDecisionsAsked++;
            foreach (var r in Style.Rules)
            {
                if (r.everyFrame != everyFrame || now < r.readyAt) continue;
                if (LeavesOut(self, opp, r)) continue;
                bool antiAir = DelayedReads && (r.kageAirborne == true || (r.alsoAntiAir && v.KageAirborne));
                if (antiAir && !CanAntiAir(opp)) continue;
                if (!r.Holds(v) || !r.response.CanStart(self, opp)) continue;
                if (!r.ownRisk && WouldBeCut(self, opp, dist, r.response)) continue;       // not now: he would be first (AIInputSource.Defence.cs)
                if (GoesOver(self, opp, dist, r.response) || TooSlow(self, opp, dist, r.response)) continue;                       // nor this: he would stand inside it
                if (antiAir) _airSpent = true;
                if (!v.Chance(r.chance)) continue;
                r.readyAt = now + r.cooldownFrames;
                if (!RunsInstead(r.response, dist)) PlayStyle(self, r.response);
                StyleRulesFired++;
                LastStyleRule = r.name;
                return true;
            }
            return false;
        }

        /// <summary>A style response becomes the plan: its steps in order, each after the first waiting for the fighter to be able to take it.</summary>
        void PlayStyle(Fighter self, StyleResponse response)
        {
            _plan.Clear(); _curLeft = 0; _comboLeft = 0; _gateWaited = 0; _stylePressMove = null;
            var steps = response.Steps;
            for (int i = 0; i < steps.Count; i++)
            {
                var s = steps[i];
                bool gate = i > 0;
                switch (s.kind)
                {
                    case StyleStep.Kind.Press: Enqueue(s.frames, s.fwd, s.dy, s.btn, style: true, gate: gate); break;
                    case StyleStep.Kind.Ability: Enqueue(1, 0, 0, Btn.None, ability: SlotOf(self, s.ability), style: true, gate: gate); break;
                    case StyleStep.Kind.Walk: Enqueue(s.frames, s.fwd, 0, Btn.None, style: true, gate: gate); break;
                    case StyleStep.Kind.Dash: Enqueue(1, s.fwd, 0, Btn.None, dash: true, style: true, gate: gate); break;
                    case StyleStep.Kind.Wait: Enqueue(s.frames, 0, 0, Btn.None, style: true, gate: gate); break;
                    case StyleStep.Kind.Guard: Enqueue(s.frames, 0, s.dy, Btn.None, style: true, gate: gate, guard: true); break;
                }
            }
        }

        /// <summary>A step of the style's own is playing or waiting to play.</summary>
        bool StyleRunning => (_curLeft > 0 && _cur.style) || (_plan.Count > 0 && _plan.Peek().style);

        /// <summary>
        /// A style may replace walking and waiting with an immediate reaction, however many steps of it are left: a step in and out again is no more important than one
        /// step. A string with a blow, a dash or a guard still to come keeps its steps.
        /// </summary>
        bool StyleCanReact => !StyleRunning || (Style.ReactDuringFootwork && (_curLeft <= 0 || IsStyleFootwork(_cur)) && OnlyFootworkLeft());

        bool OnlyFootworkLeft()
        {
            foreach (var step in _plan) if (!IsStyleFootwork(step)) return false;
            return true;
        }

        static bool IsStyleFootwork(Step step) =>
            step.style && step.btn == Btn.None && step.ability == 0 && !step.guard && !step.dash && !step.tap;

        /// <summary>
        /// The next step of the plan may start: always, unless it is a gated step of a style string, which waits until the fighter is out of its
        /// move (or, for a button the running move chains into, in its chain window). A button waits for the move the string's previous button
        /// started: pressed in the same chain window, it would be spent on the same link. A string that waits too long is dropped.
        /// </summary>
        bool StepGateOpen(Fighter self)
        {
            var s = _plan.Peek();
            var opp = self.opponent;
            if (s.gate)
            {
                var m = self.move;
                bool newMove = m != _stylePressMove || self.moveFrame < _stylePressFrame;
                bool ready = !self.Busy || (s.btn != Btn.None && self.IsAttacking && newMove && m.chain.ContainsKey(s.btn) && self.moveFrame >= m.cancelFrom - 3);
                if (!ready)
                {
                    if (++_gateWaited > StyleStepMaxWait) { _plan.Clear(); _gateWaited = 0; }
                    return false;
                }
                _gateWaited = 0;
                // its string is over when he would be first now: what was safe to begin is not always safe to go on with (AIInputSource.Defence.cs)
                if (s.ability > 0 && opp != null && !_answerAsked && WouldBeCut(self, opp, Mathf.Abs(opp.Pos.x - self.Pos.x), self.AbilityMove(self.AbilityIds[s.ability - 1]))) { _plan.Clear(); return false; }
            }
            // nor is a link that would go over him
            if (s.style && opp != null && SpamStage > 0 && !(_mindsReach && _answerAsked) && (s.btn != Btn.None ? self.moves.Select(s.btn, s.fwd, s.dy, !self.Grounded, self) : s.ability > 0 ? self.AbilityMove(self.AbilityIds[s.ability - 1]) : null) is { } link &&
                GoesOver(self, opp, Mathf.Abs(opp.Pos.x - self.Pos.x), link)) { _plan.Clear(); return false; }
            if (s.style && s.btn != Btn.None) { _stylePressMove = self.IsAttacking ? self.move : null; _stylePressFrame = self.moveFrame; }
            return true;
        }

        /// <summary>A style's guard step starts: the guard held for the step's frames as a stance (the shared AI's stance parry may turn a blow aside).</summary>
        void StartStyleGuard()
        {
            _guardFrames = _cur.frames;
            _curLeft = 0;
            _guardLow = _cur.dy < 0;
            _parryTry = false; _parryWait = 0;
            _stance = true; _stanceRepress = 0;
        }
    }
}
