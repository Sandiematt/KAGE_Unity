using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Opponent brain that drives a fighter through the same input interface as the player.
    /// Utility-style choice by range every few frames: approach, poke, combo, throw, sweep,
    /// jump-in, roll, retreat; reads the player's active move to guard high/low with the Guard input (ADR-0004: walking
    /// backward doesn't guard); punishes after
    /// blocking; extends combos on hit; mashes to kip-up.
    /// In a group fight a foe the engagement manager hasn't engaged waits its turn instead (SAN-83, <see cref="WaitTurn"/>):
    /// it keeps <see cref="EngagementTuning.waitDistance"/> from its target and circles, guards as usual, and never attacks.
    /// </summary>
    public partial class AIInputSource : IInputSource
    {
        public float level = 0.6f;     // The stage sets the base AI level. At 0.6 the profile uses its own numbers.
        public bool passive;           // training: just stands and guards sometimes
        /// <summary>How often a chosen attack is actually thrown (<see cref="CharacterDef.attackRate"/>): 1 is the profile as is, 0.3 holds back seven times in ten.</summary>
        public float attackRate = 1f;
        /// <summary>Added to <see cref="level"/> for this character (<see cref="CharacterDef.aiSkill"/>): a sub-boss's rank on the Act I ladder.</summary>
        public float skill;
        /// <summary>
        /// Metres (<see cref="CharacterDef.runInBeyond"/>): further from its target than this, a profiled AI holds forward until it breaks into a run, and stops
        /// the moment it is back in its fighting range, instead of walking in short steps. 0 = never.
        /// </summary>
        public float runInBeyond;
        /// <summary>
        /// Metres (<see cref="CharacterDef.fightRange"/>): where a profiled AI stands and strikes from, for a weapon that reaches further than the shared
        /// melee range. 0 = the profile's preferred range and the shared one.
        /// </summary>
        public float fightRange;
        /// <summary>Evasions in a row before it has to strike (<see cref="CharacterDef.evadeLimit"/>); 0 = no limit.</summary>
        public int evadeLimit;
        /// <summary>How often it meets one button or one string pressed over and over with its guard (<see cref="CharacterDef.oneButtonGuard"/>); 0 = never.</summary>
        public float oneButtonGuard;
        bool _mindsReach;
        /// <summary>He minds the hole inside his weapon and answers a player he has read from up close: by his style (<see cref="FoeStyle.MindsItsReach"/>), or without one (<see cref="CharacterDef.mindsItsReach"/>).</summary>
        bool MindsReach => _mindsReach || Style?.MindsItsReach == true;
        /// <summary>Against a player he has read he begins nothing that would be cut into: likewise.</summary>
        bool PicksMoment => _mindsReach || Style?.PicksItsMoment == true;

        // Preserve the difference between late bosses above 1. Range bands still use the normalised level.
        public float Level => UsesRole ? Mathf.Max(0f, level + skill) : Mathf.Clamp01(level + skill);

        /// <summary>
        /// Takes the character's AI knobs (ADR-0005): its <see cref="CharacterDef.aiProfile"/> (<see cref="AiProfiles"/>), <see cref="CharacterDef.attackRate"/>
        /// and the parry rate (the character's own when it sets one, else the profile's). Called by <see cref="FightBuilder.Spawn(CharacterDef,int,IInputSource)"/>.
        /// </summary>
        public void Configure(CharacterDef def)
        {
            if (def == null) return;
            _friendly = def.id == YoungRem.Id;
            _characterId = def.Plays;
            profile = AiProfiles.Get(def.aiProfile);
            _role = Rules.JsTables.AiRole(Fighter.TierOf(def) switch
            {
                CombatTier.Boss => "boss", CombatTier.Sub => "sub", _ => "regular"
            });
            attackRate = def.attackRate;
            skill = def.aiSkill;
            runInBeyond = def.runInBeyond;
            fightRange = def.fightRange;
            evadeLimit = def.evadeLimit;
            _mindsReach = def.mindsItsReach;
            oneButtonGuard = def.oneButtonGuard;
            ledgeWay = def.ledgeWay;
            ownThing = def.ownThing;
            ownThrow = def.ownThrow;
            _characterParryRate = def.parryRate;
            parryRate = _characterParryRate > 0f ? _characterParryRate : profile?.parryRate ?? 0f;
            UseStyle(FoeStyles.For(def.Plays, chapter)); // the character's foe style, if it has one (ADR-0012); Act II road foes get theirs
        }

        /// <summary>
        /// The campaign chapter of the fight (a stretch's <c>Chapter</c>), set before the fighter is spawned; null outside the campaign. On an
        /// Act II road it gives the road foes their Act II style (<see cref="ActTwoRoadStyles"/>); elsewhere it changes nothing.
        /// </summary>
        public string chapter;

        /// <summary>
        /// The share of the attacks this AI guards that it tries to parry (<see cref="CharacterDef.parryRate"/>, SAN-91): 0 never, 1 every one it guards.
        /// With a <see cref="profile"/> (SAN-95) it is the chance per attack, the JS <c>parry</c> number, and it comes from the profile unless the character sets its own.
        /// </summary>
        public float parryRate;
        float _characterParryRate;
        string _characterId;
        /// <summary>True while the guard being held is a parry attempt. A foe's parry only happens then (see Fighter.Parry.cs), so a plain guard that goes up by chance inside the window is only a block.</summary>
        public bool ParryAttempt { get; private set; }
        bool _parryTry;
        int _parryWait;

        /// <summary>One step of the plan. <c>style</c>: a foe style's response; <c>gate</c>: it waits until the fighter can take it; <c>guard</c>: a held guard (AIInputSource.Style.cs).</summary>
        struct Step { public int frames; public int fwd, dy; public Btn btn; public bool tap; public int tapDir; public int ability; public bool dash; public bool pursue; public bool style, gate, guard, rage; }
        readonly Queue<Step> _plan = new();
        Step _cur;
        int _curLeft, _think, _guardFrames;
        bool _guardLow, _waited;
        FightRandom _rng;

        /// <summary>Every AI choice rolls on the fight's "ai/&lt;FighterId&gt;" stream (ADR-0002).</summary>
        float R() => _rng.Value();
        int N(int maxExclusive) => _rng.Range(0, maxExclusive);

        public void Sample() { }

        public FrameInput Poll(Fighter self)
        {
            bool floors = self.ctx?.Floors != null, things = self.ctx?.Things != null;
            if (floors) WatchLevels(self);                          // an arena with ledges (AIInputSource.Ledges.cs)
            if (self.CharacterId == OrderMute.Id && TwinInput(self, out var twin)) return twin;
            if (self.CharacterId == Nagi.Id && HushInput(self, out var hushed)) return hushed;       // he is not heard (AIInputSource.Nagi.cs)
            if (!floors && !things) return Decides(self);
            var input = Decides(self);
            if (floors) MindsTheLevels(self, ref input);
            if (things) MeetsThings(self, ref input);               // and one with things to throw (AIInputSource.Things.cs)
            if (things && ownThing != null && ownThrow != null) LeavesTheFire(self, ref input);
            return input;
        }

        FrameInput Decides(Fighter self)
        {
            _rng ??= self.ctx != null ? self.ctx.Random.Stream("ai/" + self.FighterId) : new FightRandom(1234);
            var opp = self.opponent;
            var o = new FrameInput();
            if (opp == null) { DropPattern(); return o; }
            WatchEvasions(self);
            FadeSpam();
            WatchOpponent(opp);              // the read: which attacks the opponent keeps starting (AIInputSource.Profile.cs)
            float face = self.facing;
            float dist = Mathf.Abs(opp.Pos.x - self.Pos.x);
            var group = self.ctx?.Engagement;
            bool waiting = group != null && !group.MayAttack(self);
            WatchRest(opp, dist);
            WatchPatience(self, opp);        // how long since his last blow (AIInputSource.Pressure.cs)
            if (!waiting) WatchDistance(self, dist);
            WatchRoom(self, opp, dist);      // how long he has been crowded (AIInputSource.Defence.cs)
            WatchMeeting(self);              // the blows a sub-boss has met (AIInputSource.Deflect.cs)
            StyleWatch(self, opp, dist, waiting);    // a foe style's reader watches Kage and reads each new attack (AIInputSource.Style.cs)
            CheckPattern(self, waiting);
            if (UsesPatterns && _stance && self.PostureFill >= T.patternPosture)
            {
                _guardFrames = _stanceRepress = _parryWait = 0;
                _stance = _parryTry = ParryAttempt = false;
            }

            // knocked down: mash for a quick kip-up (a waiting foe gets up in its own time: a mashed button would attack). A style without the
            // shared presses gets up in its own time too: the input queue keeps the mashed Punch through the get-up and plays it as the family's
            // jab (Akari's "twin.jab", 2026-12-14). The roll stays first, so the AI's random stream is unchanged.
            if (self.state == FState.Down) { if (!waiting && R() < 0.08f * Level && SharedPresses) o.p = true; return o; }
            if (self.state is FState.Hitstun or FState.Launched or FState.Thrown or FState.KO) { _plan.Clear(); _curLeft = 0; _parryTry = ParryAttempt = false; _stance = false; _stanceRepress = 0; _answerAsked = false; DropChain(); return o; }

            // Kage is still in the last beats of a rage art: nothing touches him, so nobody swings at him.
            if (opp.Art != null) { DropGuard(); DropPattern(); _plan.Clear(); _curLeft = 0; DropChain(); return o; }

            // Kage is on another floor of an arena with ledges: the way to him, or what is done from here (AIInputSource.Ledges.cs). Never on a stage without them.
            if (HuntsHim(self, opp, waiting, ref o) || AcrossFloors(self, opp, waiting, ref o)) return o;       // or from over his head (AIInputSource.Hunts.cs)

            if (!passive && waiting && group.Coordinated && !group.Rests(self) && opp.IsAttacking &&
                NextBlow(self, opp, dist, out _, out var level) && level != HitLevel.Unblockable)
            {
                DropGuard();
                o.guard = true;
                o.dy = level == HitLevel.Low ? -1 : 0;
                return o;
            }

            // Reserve the opening before a reaction slot or ordinary decision can fill it.
            if (!passive && !waiting && Profiled && !LegacyReplay && BossTuning.Current.whiffOpenings)
            {
                if (_polls < _whiffUntil) return o;
                if (!self.IsAttacking && !_chainConnected && _chainFrom?.chain != null &&
                    ChainStep(self, opp, dist, ref o)) return o;
            }

            // it just parried: hold for its tier's beat, then answer (the wind-up shows a tell; AIInputSource.Profile.cs)
            if (!passive && !waiting) AnswerParry(self, dist);

            // the style's timed answer to a blow it read: the parry press, a guard or the back step, on the blow's own timing
            if (!passive && !waiting) StyleDefend(self, opp, dist);

            // a sub-boss who was ready for this blow turns it aside or is not there (AIInputSource.Deflect.cs); else what he does about a string that is over, or comes again
            if (!passive && !waiting && !MeetBlow(self, opp, dist)) { AnswerSpentString(self, opp, dist); AnswerGuarded(self, opp, dist); MeetOneButton(self, dist); }

            // held down for too long: out of it with a blow, whatever is on its way
            if (!passive && !waiting && !self.Busy && GetsOut(self, opp, dist, out int wayOut))
            {
                DropGuard(); DropPattern(); _plan.Clear(); _curLeft = _comboLeft = 0;
                o.ability = wayOut;
                return o;
            }

            // a reaction ability (Raikon's Iron Guard vs spam, Sky-Splitter vs a jump) answers the moment its situation holds
            // and a shove answers a Kage he wants out of close range, out of his guard too. A guard that only waits for the next string gives way to all of them
            // neither is there anything left to guard once Kage's string is spent: his answer to it (CloseQuarters.Answers) comes out from behind his guard
            bool onGuard = _guardFrames > 0 && !(_meetsOneButton && _stance && !opp.IsAttacking) && !(Eager && CloseQuarters.Spent(self, opp));
            if (!passive && !waiting && !self.Busy && (!onGuard || (Profiled && WantsRoom(opp))))
            {
                int slot = ReactiveAbility(self, dist, shovesOnly: onGuard);
                if (slot > 0) { DropGuard(); DropPattern(); _plan.Clear(); _curLeft = 0; _comboLeft = 0; o.ability = slot; return o; }
            }

            if (!passive)
            {
                if (Profiled) ReactProfiled(self, opp, dist);
                else ReactUnprofiled(self, opp, dist);
            }
            if (_guardFrames > 0)
            {
                DropPattern();
                _guardFrames--;
                bool up = _parryWait <= 0;      // the same Guard input the player has; Down makes it a low guard
                if (_stanceRepress > 0 && --_stanceRepress == 0) up = false;    // a stance parry: one frame down, then up again is the press
                o.guard = up;
                if (_parryWait > 0) _parryWait--;
                o.dy = _guardLow ? -1 : 0;
                ParryAttempt = _parryTry;
                if (_guardFrames == 0) { _parryTry = false; ParryAttempt = false; _stance = false; _stanceRepress = 0; }
                if (_guardFrames == 0 && self.state == FState.Blockstun && !waiting) Punish(self, dist);
                return o;
            }
            if (passive) return o;
            if (!waiting && AwaitsBlow) { DropPattern(); return o; }
            if (waiting)
            {
                if (!group.IsEngaged(self)) return WaitTurn(self, opp, dist, o);
                if (Eager) return Prowl(self, opp, dist, o);
                _waited = true;
                return o;
            }
            if (_waited) { _waited = false; _plan.Clear(); _curLeft = 0; _think = 0; }   // just engaged: decide afresh

            if (group != null && group.ShouldAnswer(self) && !self.Busy && self.Grounded)
            {
                DropPattern();
                DropChain();
                _plan.Clear();
                _curLeft = _comboLeft = 0;
                if (_mindsReach && SpamStage > 0)
                {
                    // a player he has read: only with what reaches him from here, and never on foot into his string
                    if (CloseAnswer(self, opp, dist, 0) is { } close) { PlayStyle(self, close); _answerAsked = SpamStage >= 2; }
                    else HoldStance(T.holdGuardMin);
                    return o;
                }
                if (QuickPress(self, dist, out var button, out int forward))
                {
                    o.dx = (int)(forward * face);
                    Press(ref o, button);
                }
                else o.dx = (int)face;
                return o;
            }

            // a boss string: straight from one ability into the next on the string's beat (AbilityDef.chain; Raikon's)
            if (Profiled && ChainStep(self, opp, dist, ref o)) return o;

            if (_pattern == null && SlipsPast(self, opp, dist))
            {
                _plan.Clear();
                _curLeft = 0;
                if (face > 0f) o.tapRight2 = true; else o.tapLeft2 = true;
                return o;
            }

            // a foe style's reactions, asked on every free frame (some styles can break off their own footwork)
            if (Style != null && !self.Busy && _pattern == null && StyleCanReact) StyleRules(self, opp, dist, everyFrame: true);
            if (_pattern != null && _plan.Count != 0) DropPattern();
            if (_pattern != null && FollowPattern(self, dist, ref o)) return o;

            // chase a launch: jump-cancel the launcher and follow with an air attack
            bool followUps = Style == null || Style.SharedFollowUps;
            if (followUps && self.IsAttacking && self.moveHit && self.move.jumpCancelFrom >= 0 && self.moveFrame >= self.move.jumpCancelFrom - 2 && _plan.Count == 0)
            {
                if (R() < Mathf.Lerp(0.3f, 0.9f, Level))
                {
                    o.dy = 1;
                    o.dx = (int)face;
                    Enqueue(6 + N(4), 1, 0, Btn.None);
                    Enqueue(1, 0, 0, R() < 0.5f ? Btn.K : Btn.S);
                    return o;
                }
            }

            // continue combos on confirmed hits
            if (followUps && self.IsAttacking && self.moveHit && self.move.chain.Count > 0 && self.moveFrame >= self.move.cancelFrom - 3 && ChainRoll())
            {
                var keys = new List<Btn>(self.move.chain.Keys);
                if (!Profiled) keys.RemoveAll(k => self.move.chain[k] != null && self.move.chain[k].profiledOnly);     // the legacy AI's chains stay as they were
                if (keys.Count == 0) return o;
                Btn b = keys[N(keys.Count)];
                Press(ref o, b);
                return o;
            }

            // a run-in ends the moment the target is back in fighting range: decide afresh this frame instead of running into it
            if (_curLeft > 0 && _cur.pursue && dist <= PursueStop()) { _curLeft = 0; _plan.Clear(); _think = 0; }

            if (_curLeft <= 0)
            {
                if (_plan.Count > 0)
                {
                    if (StepGateOpen(self)) { _cur = _plan.Dequeue(); _curLeft = _cur.frames; if (_cur.guard) StartStyleGuard(); }
                }
                else if (Profiled && !self.Busy && SharedPresses && PunishOpening(self, opp, dist)) { }
                else if (--_think <= 0 && !self.Busy)
                {
                    _why = "decided";
                    // the foe style's rules first (ADR-0012); when none fires, the shared AI decides as it always has
                    // chest to chest a foe with attacks for it fights there before anything else (AIInputSource.Pressure.cs)
                    if (!AnswersSlip(self, opp, dist) && !FightInside(self, opp, dist) && !ComesIn(self, opp, dist) && !PressStyle(self, opp, dist) && !StyleRules(self, opp, dist, everyFrame: false) && !ReachesIn(self, opp, dist))
                    {
                        if (Profiled) DecideProfiled(self, opp, dist); else Decide(self, opp, dist);
                        Restrain(self, opp, dist);
                    }
                    _think = ThinkAgain();
                }
            }
            if (_curLeft > 0)
            {
                bool first = _curLeft == _cur.frames;
                if (first && _cur.btn != Btn.None && SpamStage > 0 && !self.Busy && self.moves.Select(_cur.btn, _cur.fwd, _cur.dy, !self.Grounded, self) is var blow &&
                    ((GoesOver(self, opp, dist, blow) && !(_mindsReach && _answerAsked)) || (_mindsReach && !_answerAsked && (WouldBeCut(self, opp, dist, blow) || TooSlow(self, opp, dist, blow)))))
                {
                    // whoever pressed it, it would pass over him, or a foe of the road would be cut out of it (FoeStyle.MindsItsReach)
                    _plan.Clear();
                    _curLeft = _comboLeft = 0;
                    HoldStance(T.holdGuardMin);
                    return o;
                }
                _curLeft--;
                o.dx = (int)(_cur.fwd * face);
                o.dy = _cur.dy;
                if (first && _cur.btn != Btn.None) Press(ref o, _cur.btn);
                if (first && _cur.rage) o.rage = true;
            if (first && _cur.ability > 0) o.ability = _cur.ability;      // an ability slot is pressed like a button (SAN-95)
                if (first && _cur.dash) o.dash = true;
                if (first && _cur.tap)
                {
                    bool right = _cur.tapDir * face > 0;
                    if (right) o.tapRight2 = true; else o.tapLeft2 = true;
                    o.dx = 0;
                }
            }
            return o;
        }

        /// <summary>
        /// A waiting foe's turn (the JS AIController.waitTurn): too near its target, it backs away; too far, it walks in;
        /// at its distance it circles (a walking step in or out, <see cref="EngagementTuning.circleChance"/>) or holds.
        /// Movement only: it never presses an attack button.
        /// </summary>
        FrameInput WaitTurn(Fighter self, Fighter opp, float dist, FrameInput o)
        {
            if (!_waited) { _waited = true; _plan.Clear(); _curLeft = 0; }
            if (_curLeft <= 0)
            {
                if (_plan.Count > 0) { _cur = _plan.Dequeue(); _curLeft = _cur.frames; }
                else if (!self.Busy) PlanWait(self, opp, dist);
            }
            if (_curLeft > 0)
            {
                _curLeft--;
                o.dx = (int)(_cur.fwd * self.facing);
            }
            return o;
        }

        void PlanWait(Fighter self, Fighter opp, float dist)
        {
            var t = Tuning.Get<EngagementTuning>();
            bool wallBehind = WallBehind(self, opp);
            if (dist < t.waitDistance - t.retreatInside && !wallBehind) Enqueue(t.stepFrames, -1, 0, Btn.None);
            else if (dist > t.waitDistance + t.approachBeyond) Enqueue(t.stepFrames, 1, 0, Btn.None);
            else if (R() < (Eager ? T.waitCircle : t.circleChance))      // one who presses on paces up and down
            {
                int dir = R() < 0.5f ? 1 : -1;
                if (dir < 0 && wallBehind) dir = 1;
                Enqueue(_rng.Range(t.circleStepMin, t.circleStepMax + 1), dir, 0, Btn.None);
            }
            else Enqueue(_rng.Range(t.holdMin, (Eager ? t.holdMin + 6 : t.holdMax) + 1), 0, 0, Btn.None);
        }

        /// <summary>
        /// True when <paramref name="self"/> stands at a wall on the side away from <paramref name="opp"/>, so a step back walks into it.
        /// The wall comes from the fight's bounds (<see cref="Fighter.WallSide"/>), not the sign of x, which only said it in the dev arena (SAN-116).
        /// </summary>
        public static bool WallBehind(Fighter self, Fighter opp)
        {
            int wall = self.WallSide;
            return (wall != 0 && wall == -Mathf.Sign(opp.Pos.x - self.Pos.x)) || self.EdgeBehind(opp);      // the end of a foe's ledge is a wall to him
        }

        /// <summary>
        /// Cornered: the wall behind <paramref name="self"/> and <paramref name="opp"/> in front, so a backflip or a step back goes into
        /// the wall. The same condition as <see cref="WallBehind"/>; the name is what the dodge and retreat choices ask. A cornered foe
        /// never retreats: <see cref="Backflip"/> rolls forward out of the corner instead and <see cref="StepBack"/> holds a guard (SAN-130;
        /// before it the test was inverted, true only with the opponent on the wall's side, so a foe backflipped into the wall).
        /// </summary>
        public static bool Cornered(Fighter self, Fighter opp) => WallBehind(self, opp);

        /// <summary>The back-step dodge, a flat slide (a double tap back); cornered, the forward slide out of the corner (a double tap forward) instead.</summary>
        void Backflip(bool cornered, bool style = false) =>
            Enqueue(1, 0, 0, Btn.None, tap: true, tapDir: cornered ? 1 : -1, style: style);

        /// <summary>A walk back for <paramref name="frames"/>; cornered, a plain high guard held as long instead (no parry), since a step back walks into the wall.</summary>
        void StepBack(int frames, bool cornered)
        {
            if (!cornered) { Enqueue(frames, -1, 0, Btn.None); return; }
            _guardFrames = frames;
            _guardLow = false; _parryTry = false; _parryWait = 0;
            _stance = true; _stanceRepress = 0;          // a held guard: a stance a skilled foe may parry out of (AIInputSource.Profile.cs)
        }

        static void Press(ref FrameInput o, Btn b)
        {
            switch (b) { case Btn.P: o.p = true; break; case Btn.K: o.k = true; break; case Btn.S: o.s = true; break; case Btn.X: o.x = true; break; }
        }

        void Enqueue(int frames, int fwd, int dy, Btn b, bool tap = false, int tapDir = 0, int ability = 0, bool dash = false, bool pursue = false,
                     bool style = false, bool gate = false, bool guard = false, bool rage = false)
        {
            _plan.Enqueue(new Step { frames = frames, fwd = fwd, dy = dy, btn = b, tap = tap, tapDir = tapDir, ability = ability, dash = dash, pursue = pursue,
                                     style = style, gate = gate, guard = guard, rage = rage });
        }

        /// <summary>
        /// A character with an attack rate under 1 throws only that share of the attacks <see cref="Decide"/> picked: the rest
        /// of the plan becomes a short approach (when far) or a pause.
        /// </summary>
        void Restrain(Fighter self, Fighter opp, float dist)
        {
            if (attackRate >= 1f || Presses(opp) || (_plan.Count == 0 && _pattern == null)) return;
            bool attacks = _pattern != null;
            foreach (var st in _plan) if (st.btn != Btn.None) { attacks = true; break; }
            if (!attacks || R() < attackRate) return;
            DropPattern();
            _plan.Clear();
            if (Eager && dist <= T.meleeReach) { Shift(dist, PreferredRange, WallBehind(self, opp)); return; }
            _why = "held back";
            Enqueue(dist > T.meleeReach ? 10 + N(12) : 30 + N(30), dist > T.meleeReach ? 1 : 0, 0, Btn.None);
        }

        string _why = "";
        /// <summary>What he is at on this frame, in a word or two, for the reports (FoePressureReport): it changes nothing.</summary>
        public string Doing =>
            _waited ? "waits his turn" :
            _polls < _whiffUntil ? "open after a miss" :
            _chainSlot > 0 ? "beat of a string" :
            _guardFrames > 0 ? (_meetsOneButton ? "guards a spammer" : _stance ? "guard stance" : "guards a blow") :
            _pattern != null ? (_step == 0 ? "begins a string" : "between two blows") :
            _curLeft > 0 || _plan.Count > 0 ? ((_curLeft > 0 ? _cur.style : _plan.Peek().style) ? "style: " + LastStyleRule : _why) : "thinks";

        void Punish(Fighter self, float dist)
        {
            bool read = _meetsOneButton;
            _meetsOneButton = false;
            if (R() > PunishChance() && !read) return;      // one button it has read: the opening after the string is always taken
            QuickAttack(self, dist);
        }

        void Decide(Fighter self, Fighter opp, float dist)
        {
            float r = R();
            bool oppDown = opp.state == FState.Down;
            bool cornered = Cornered(self, opp);
            if (oppDown)
            {
                if (dist < T.downReach && r < 0.5f) { Enqueue(2, 0, -1, Btn.P); return; }
                if (dist > T.downApproach) Enqueue(18 + N(12), 1, 0, Btn.None); else StepBack(18 + N(12), cornered);
                return;
            }
            if (self.meter >= T.specialMeter && dist > T.legacyShotRange && r < 0.25f * Level + 0.05f && self.moves.Select(Btn.X, 0, 0, false, self)?.HasProjectile == true) { Enqueue(2, 0, 0, Btn.X); return; }
            if (dist > T.legacyFarRange)
            {
                if (r < 0.62f) Enqueue(14 + N(16), 1, 0, Btn.None);
                else if (r < 0.75f) { Enqueue(1, 1, 1, Btn.None); Enqueue(14, 1, 0, Btn.None); Enqueue(2, 0, 0, Btn.K); }
                else if (r < 0.85f) Enqueue(1, 0, 0, Btn.None, tap: true, tapDir: 1);
                else Enqueue(18, 0, 0, Btn.None);
                return;
            }
            if (dist > T.meleeReach)
            {
                if (r < 0.35f) Enqueue(10 + N(10), 1, 0, Btn.None);
                else if (r < 0.5f) Enqueue(2, 1, 0, Btn.S);                       // shadow step
                else if (r < 0.62f) { Enqueue(1, 1, 1, Btn.None); Enqueue(12, 1, 0, Btn.None); Enqueue(2, 0, 0, Btn.K); }
                else if (r < 0.72f) Enqueue(1, 0, 0, Btn.None, tap: true, tapDir: 1);
                else if (r < 0.82f) StepBack(12, cornered);
                else Enqueue(14, 0, 0, Btn.None);
                return;
            }
            if (dist > T.closeReach)
            {
                if (r < 0.2f) Enqueue(2, 0, 0, Btn.S);
                else if (r < 0.38f) Enqueue(2, 0, 0, Btn.K);
                else if (r < 0.52f) Enqueue(2, 0, -1, Btn.K);
                else if (r < 0.62f) Enqueue(2, 1, 0, Btn.K);
                else if (r < 0.7f) Enqueue(2, 0, -1, Btn.S);
                else if (r < 0.8f) Enqueue(8, 1, 0, Btn.None);
                else if (r < 0.88f) Backflip(cornered);
                else StepBack(10, cornered);
                return;
            }
            if (r < 0.3f) Enqueue(2, 0, 0, Btn.P);
            else if (r < 0.48f) Enqueue(2, 1, 0, Btn.P);                          // throw
            else if (r < 0.62f) Enqueue(2, 0, -1, Btn.K);
            else if (r < 0.74f) Enqueue(2, 0, 0, Btn.K);
            else if (r < 0.82f) Enqueue(2, 0, -1, Btn.P);
            else if (r < 0.9f) Backflip(cornered);
            else StepBack(12, cornered);
        }
    }
}
