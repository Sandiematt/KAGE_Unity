namespace Kage
{
    /// <summary>
    /// The foe style hook (ADR-0012, SAN-155). A character with a <see cref="FoeStyle"/> (<see cref="FoeStyles"/>, by character id) gets it
    /// when the AI is configured, with an <see cref="ActTwoReader"/> watching Kage. Each frame:
    /// <list type="bullet">
    /// <item>the reader watches Kage, and on the frame a new attack of his is seen the style's defensive read (<see cref="FoeStyle.ReadBlow"/>) is asked;</item>
    /// <item>an answer the style chose is carried out when the blow is close enough (the timed guard, a plain guard or the back step), whatever the
    /// AI's reaction delay; the shared AI's own parry, guard and dodge rolls leave that attack alone;</item>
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

        FightRandom _styleRng;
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
            Reader = style != null ? new ActTwoReader() : null;
        }

        /// <summary>The slot (1-based) of ability <paramref name="id"/> on <paramref name="self"/>, 0 when it has none.</summary>
        public static int SlotOf(Fighter self, string id) => id == null ? 0 : IndexOf(self.AbilityIds, id) + 1;

        int StyleNow(Fighter self) => self.ctx != null ? self.ctx.Clock.Frame : _polls;

        StyleView View(Fighter self, Fighter opp, float dist)
        {
            _styleRng ??= self.ctx != null ? self.ctx.Random.Stream("style/" + self.FighterId) : new FightRandom(4321);
            _view.Refresh(self, opp, dist, Reader, _styleRng);
            return _view;
        }

        /// <summary>Every poll: the reader watches Kage; a new attack of his is read by the style (an idle or waiting foe reads nothing).</summary>
        void StyleWatch(Fighter self, Fighter opp, float dist, bool waiting)
        {
            if (Style == null) return;
            Reader.Observe(opp, StyleNow(self));
            if (Reader.NewAttack == null) return;
            Reader.Arm(passive || waiting ? BlowRead.Pass : Style.ReadBlow(View(self, opp, dist), Reader.NewAttack));
        }

        /// <summary>The style answers the attack running now itself: the shared AI's reactions leave it alone.</summary>
        bool StyleOwnsBlow => Reader != null && Reader.OwnsCurrentAttack;

        /// <summary>
        /// The reader's timed answer: when the blow the style chose to answer is its lead away, raise the guard (a parry attempt or a plain guard)
        /// or start the back step. A guard already up drops for one frame first, so the press opens the parry window.
        /// </summary>
        void StyleDefend(Fighter self, Fighter opp, float dist)
        {
            if (!StyleOwnsBlow || !opp.IsAttacking || opp.move == null) return;
            if (!self.Grounded || (self.Busy && self.state != FState.Blockstun)) return;
            if (!NextBlow(opp, dist, out int firstHit, out var lvl)) return;
            int ahead = firstHit - opp.moveFrame;
            var due = Reader.TakeDue(ahead);
            if (due == BlowRead.Pass) return;
            _plan.Clear(); _curLeft = 0; _comboLeft = 0;
            if (due == BlowRead.Dodge)
            {
                _guardFrames = 0; _parryTry = false; ParryAttempt = false; _stance = false; _stanceRepress = 0;
                Backflip(Cornered(self, opp), style: true);
                return;
            }
            if (lvl == HitLevel.Unblockable || opp.move.isThrow) return;      // no guard stops it
            _parryTry = due == BlowRead.Parry;
            _parryWait = 0;
            _stance = false;
            _stanceRepress = self.GuardHeld ? 1 : 0;
            _guardFrames = ahead + 10;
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
                if (!r.Holds(v) || !r.response.CanStart(self, opp) || !v.Chance(r.chance)) continue;
                r.readyAt = now + r.cooldownFrames;
                PlayStyle(self, r.response);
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

        /// <summary>A style may replace a standalone walk or wait with an immediate reaction. A committed string keeps its steps.</summary>
        bool StyleCanReact => !StyleRunning || (Style.ReactDuringFootwork &&
            (_curLeft > 0 ? _plan.Count == 0 && IsStyleFootwork(_cur) : _plan.Count == 1 && IsStyleFootwork(_plan.Peek())));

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
            }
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
