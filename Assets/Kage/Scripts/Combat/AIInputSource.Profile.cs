using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The profile-driven half of the AI (SAN-95, ADR-0005). A <see cref="profile"/> (one per JS archetype, from the generated table)
    /// changes how the same utility AI behaves: where it stands (<see cref="AiProfile.preferredRange"/>), how often it attacks and
    /// how long its strings run (aggression, combo length), how it answers an attack it sees (parry, guard, dodge, after its reaction
    /// delay), what it tries from range (dash-in, jump-in, the ranged Special), when it counters an opening, and which ability slot it
    /// presses. Everything it does is a button press through <see cref="FrameInput"/>, the same interface as the player; every roll
    /// is on the fight's "ai/&lt;FighterId&gt;" stream (ADR-0002). With no profile, or the legacy one, none of this runs and the AI is
    /// the pre-SAN-95 one, draw for draw.
    /// </summary>
    public partial class AIInputSource
    {
        /// <summary>The AI's profile (<see cref="CharacterDef.aiProfile"/>); null or <see cref="AiProfile.legacy"/> = the pre-SAN-95 behaviour.</summary>
        public AiProfile profile;
        /// <summary>A boss phase's <c>aggressive</c> flag (ADR-0008): aggression up by <see cref="AiTuning.aggressiveBonus"/>, ability chances times <see cref="AiTuning.aggressiveAbilityMul"/>.</summary>
        public bool aggressive;

        bool Profiled => profile != null && !profile.legacy;

        /// <summary>
        /// True for an AI with a profile (SAN-95). Only these throw the reference kata (<see cref="MoveDef.profiledOnly"/>: Crown Wheel, Poised
        /// Fang); the legacy AI keeps to the moves and chains it always had, so its fights replay as before.
        /// </summary>
        public bool IsProfiled => Profiled;

        /// <summary>Swaps the profile for a boss phase. An explicit character parry rate takes precedence.</summary>
        public void SetProfile(AiProfile p)
        {
            DropPattern();
            profile = p;
            parryRate = _characterParryRate > 0f && !LegacyReplay && T.keepCharacterParryRate
                ? _characterParryRate : p?.parryRate ?? 0f;
        }

        int _comboLeft;                       // attacks still to chain on hit in this string
        MoveDef _decidedFor, _punished;       // the opponent's attack already answered / already punished
        int _lastOppFrame = -1;
        readonly List<int> _abilityPick = new();

        AiTuning T => Tuning.Get<AiTuning>();

        /// <summary>The stage level's scale on aggression, guard, parry and punish (1 at the default level).</summary>
        float LevelScale() { var t = T; return t.levelBase + t.levelSlope * Level; }
        float Rate(float x) => Mathf.Min(T.rateCap, x * LevelScale());

        float ThinkMul => Profiled && profile.heavy ? T.heavyThinkMul : 1f;

        /// <summary>The attack chance per decision: the profile's aggression on the stage's curve, bolder or warier when hurt, bolder in an aggressive phase.</summary>
        float Aggression(Fighter self)
        {
            var t = T;
            float a = Rate(profile.aggression);
            if (self.maxHealth > 0f && self.health / self.maxHealth < t.lowHealthFraction)
                a += profile.cautious ? -t.lowHealthBoldness : t.lowHealthRashness;
            if (aggressive) a += t.aggressiveBonus;
            return Mathf.Clamp01(a);
        }

        /// <summary>The frames it takes this AI to notice an attack and answer it: the profile's reaction range, scaled to Unity's moves and the stage's level.</summary>
        int ReactFrames()
        {
            float k = ReactionScale;
            float lo = profile.reactMinFrames * k, hi = profile.reactMaxFrames * k;
            return Mathf.Max(ReactionFloor, Mathf.RoundToInt(Mathf.Lerp(lo, hi, R())));
        }

        // ---------------------------------------------------------------- answering an attack

        /// <summary>
        /// Once per incoming window, when it is in reach of a blow: roll parry, guard, dodge in that order on the profile's rates (the
        /// JS AIController.respond). The answer starts after the reaction delay counted from the start of the attack, so a quick attack
        /// can land before the guard is up. A parry attempt also holds its press back until the blow is half a window away (SAN-91).
        /// </summary>
        void ReactProfiled(Fighter self, Fighter opp, float dist)
        {
            if (!opp.IsAttacking || opp.move == null) { _decidedFor = null; _lastOppFrame = -1; return; }
            if (opp.moveFrame < _lastOppFrame) _decidedFor = null;      // a new attack began
            _lastOppFrame = opp.moveFrame;
            // the foe style answers this attack itself (AIInputSource.Style.cs). A blow of a string he knows is met even when the style misread it.
            if (StyleOwnsBlow && !(SpamStage > 0 && !Style.StepsAside && (!Reader.OwnsCurrentAttack || (_guardFrames > 0 && _meetsOneButton)))) return;
            if (_decidedFor == opp.move || self.IsAttacking || !self.Grounded) return;
            // his answer to the last string is on its way and is not stopped by this one: a guard now would only wipe it, and come too late
            if (_mindsReach && _answerAsked && (_plan.Count > 0 || _curLeft > 0)) return;
            // nor is the step he takes when one more string would break his guard (MeetOneButton)
            if (_mindsReach && _stepsOut == _polls) return;
            var m = opp.move;
            if (_guardFrames > 0 && !ReadsThrow(m) && (!PerWindow || _stance))
            {
                StanceParry(self, opp, dist);
                return;
            }
            if (!NextBlow(self, opp, dist, out int ahead, out var lvl)) return;
            _decidedFor = m;
            if (ReadsThrow(m)) DropGuard();

            var t = T;
            float parry = lvl == HitLevel.Unblockable ? 0f : ParryChance(self, m, false), guard = Rate(profile.guardRate), dodge = profile.dodgeRate;
            if (SpamStage > 0 && Style?.StepsAside != true) guard = Mathf.Max(guard, (_mindsReach && SpamStage >= 3 ? t.rateCap : t.spamGuard) * oneButtonGuard);
            if (lvl == HitLevel.Unblockable || m.isThrow) { parry = guard = 0f; dodge += t.unblockableDodgeBonus; }
            int age = UsesRole ? _polls - _attackSeenAt : opp.moveFrame;
            int wait = Mathf.Max(0, ReactFrames() - age);
            // the string of a player he has read he expects, he does not react to it: Kage's first cut lands in eight frames, and no foe of the road ever had his guard up in time for it
            if (_mindsReach && SpamStage >= 2) wait = 0;
            float r = R();
            bool covering = _guardFrames > 0 && lvl != HitLevel.Unblockable;
            if (r < parry + guard || covering)
            {
                _parryTry = r < parry && (!covering || ahead > 1);
                int press = _parryTry ? Mathf.Max(wait, ahead - Tuning.Get<ParryTuning>().windowFrames / 2) : wait;
                _parryWait = covering ? 0 : press;
                _guardFrames = GuardDuration(opp, ahead, _parryWait);
                _guardLow = lvl == HitLevel.Low;
                _stance = false;
                _stanceRepress = covering && _parryTry ? Mathf.Max(1, press) : 0;
                _plan.Clear(); _curLeft = 0;
            }
            else if (r < parry + guard + dodge)
            {
                _plan.Clear(); _curLeft = 0;
                bool cornered = Cornered(self, opp) || !MayEvade;
                if (cornered && lvl != HitLevel.Unblockable && !m.isThrow)
                {
                    // the wall is behind, or it has evaded enough (evadeLimit): no backflip into it (SAN-130); guard the blow instead (no parry), after the same reaction delay
                    _parryTry = false;
                    _parryWait = wait;
                    _guardFrames = GuardDuration(opp, ahead, wait);
                    _guardLow = lvl == HitLevel.Low;
                    return;
                }
                if (_guardFrames > 0) DropGuard();
                if (wait > 0) Enqueue(wait, 0, 0, Btn.None);
                Evade(self, opp);
            }
            else if (SharedPresses && dist < t.closeReach + t.tradeMargin && R() < Aggression(self) * t.tradeChance * attackRate)
            {
                _plan.Clear(); _curLeft = 0;
                if (UsesRole && wait > 0) Enqueue(wait, 0, 0, Btn.None);
                Enqueue(2, 0, 0, Btn.P);                                // trade with a quick punch
                _comboLeft = 0;
            }
        }

        // ---------------------------------------------------------------- reading the opponent, and the two-way parry (docs/combat-flow.md)

        bool _stance;                          // the guard up now is held for its own sake (a defensive stance), not an answer to a blow
        int _stanceRepress;                    // frames until the stance drops its guard for one frame and raises it again: the parry press
        readonly List<(string id, int frame)> _seen = new();      // the opponent's recent attack starts, oldest first
        MoveDef _seenMove;
        int _seenMoveFrame = -1, _polls, _parriesSeen, _attackSeenAt;

        /// <summary>Every poll: notes a new attack start by the opponent (a move with blows) for the read.</summary>
        void WatchOpponent(Fighter opp)
        {
            _polls++;
            if (opp.state is FState.Hitstun or FState.Launched or FState.Thrown or FState.Down) _sameButton = 0;      // a string cut short says nothing
            if (!opp.IsAttacking || opp.move == null) { _seenMove = null; _window = null; _seenMoveFrame = -1; return; }
            bool fresh = opp.move != _seenMove || opp.moveFrame < _seenMoveFrame;
            if (fresh || _seenTarget != opp) _attackSeenAt = _polls;
            WatchWindow(opp, fresh);
            _seenMove = opp.move;
            _seenMoveFrame = opp.moveFrame;
            if (!fresh || opp.move.hits.Count == 0) return;
            WatchButton(opp, opp.move);
            _seen.Add((opp.move.id, _polls));
            while (_seen.Count > Mathf.Max(1, T.readHistory)) _seen.RemoveAt(0);
        }

        /// <summary>How many earlier starts of <paramref name="m"/> this foe remembers (inside the read window), not counting the one running now.</summary>
        public int Repeats(MoveDef m)
        {
            if (m == null) return 0;
            int n = 0, window = T.readWindowFrames;
            foreach (var s in _seen) if (s.id == m.id && _polls - s.frame <= window) n++;
            return Mathf.Max(0, n - 1);
        }

        /// <summary>
        /// The chance this foe tries to parry <paramref name="m"/>: its parry rate on the stage's curve, plus its read of a repeated attack
        /// (<see cref="AiTuning.readPerRepeat"/> per earlier start in the read window, up to <see cref="AiTuning.readMax"/>) and, into a held guard, the
        /// stance's <see cref="AiTuning.stanceParry"/>, both times its tier's skill (<see cref="AiTuning.ParrySkillFor"/>); the read and the stance
        /// never lift it above <see cref="AiTuning.parryCap"/>. A player who goes on with the one thing he has been read for (<see cref="SpamStage"/> 2) is
        /// parried at least at <see cref="AiTuning.SpamParryFor"/>. With no profile it is the plain parry rate.
        /// </summary>
        public float ParryChance(Fighter self, MoveDef m, bool stance)
        {
            if (!Profiled) return parryRate;
            var t = T;
            float baseRate = Rate(parryRate);
            float read = Mathf.Min(t.readMax, t.readPerRepeat * Repeats(m));
            float bonus = (read + (stance ? t.stanceParry : 0f)) * t.ParrySkillFor(self.Tier) * LevelScale();
            float chance = Mathf.Max(baseRate, Mathf.Min(t.parryCap, baseRate + bonus));
            return SpamStage >= 2 && Style?.StepsAside != true ? Mathf.Max(chance, t.SpamParryFor(self.Tier) * oneButtonGuard) : chance;
        }

        /// <summary>
        /// The guard is already up as a stance and a blow is coming into it: roll the stance parry. On a hit the guard stays up
        /// and drops for one frame half a window before the blow, then goes up again: the press that opens the parry window.
        /// </summary>
        void StanceParry(Fighter self, Fighter opp, float dist)
        {
            if (!_stance || (_parryTry && !PerWindow) || !NextBlow(self, opp, dist, out int ahead, out var lvl)) return;
            var m = opp.move;
            if (UsesRole && _polls - _attackSeenAt < ReactionFloor) return;
            _decidedFor = m;
            bool parry = lvl != HitLevel.Unblockable && !m.isThrow && R() < ParryChance(self, m, true);
            if (!PerWindow && !parry) return;
            // Releasing Guard on the impact tick would give away the hit.
            _parryTry = parry && (!PerWindow || ahead > 1);
            _stanceRepress = _parryTry ? Mathf.Max(1, ahead - Tuning.Get<ParryTuning>().windowFrames / 2) : 0;
            _guardFrames = Mathf.Max(_guardFrames, GuardDuration(opp, ahead));
            _guardLow = lvl == HitLevel.Low;
        }

        /// <summary>
        /// This foe just parried the opponent: answer it. The guard comes down, it holds still for its tier's delay (<see cref="ParryTuning.AnswerDelayFor"/>,
        /// time for Kage to recover and defend), then attacks; the attack's wind-up shows the tell (Fighter.Parry.cs). Profiled foes only. True when it queued one.
        /// </summary>
        bool AnswerParry(Fighter self, float dist)
        {
            if (!Profiled) return false;
            if (self.ParriesMade < _parriesSeen) _parriesSeen = 0;          // a new round
            if (self.ParriesMade == _parriesSeen) return false;
            _parriesSeen = self.ParriesMade;
            _nextMeet = Mathf.Max(_nextMeet, _polls + T.spamAnswer);
            var answer = Style?.AfterParry(View(self, self.opponent, dist));
            bool read = SpamStage > 0;           // a player he has read is always answered
            if (read && (answer == null || GoesOver(self, self.opponent, dist, answer)) && CloseAnswer(self, self.opponent, dist, Tuning.Get<ParryTuning>().AnswerDelayFor(self.Tier)) is { } near) answer = near;
            else if (read && answer != null && GoesOver(self, self.opponent, dist, answer)) answer = StayBehind;        // nothing it has touches him there: the guard goes up again
            _answerAsked = answer != null && MindsReach && SpamStage >= 2;        // Kage is still getting over it: the answer is not given up, and not stopped (MakesRoomWith)
            if (answer == null && !read && (!SharedPresses || R() >= T.answerChance)) return false;
            _plan.Clear(); _curLeft = 0; _think = 0;
            _guardFrames = 0; _parryTry = false; ParryAttempt = false; _parryWait = 0; _stance = false; _stanceRepress = 0;
            if (answer != null)
            {
                PlayStyle(self, answer);
                return true;
            }
            int delay = Mathf.Max(1, Tuning.Get<ParryTuning>().AnswerDelayFor(self.Tier));
            // a sub-boss without a drawing of the parry (Garan) keeps the guard that caught it up for most of the wait: it was down on the next frame, and nobody saw what had happened
            if (_role.Id == "sub" && !read && self.Sprites is { } drawn && !drawn.Set.Clips.ContainsKey("Parry"))
            {
                _guardFrames = delay * 2 / 3;
                delay -= _guardFrames;
            }
            Enqueue(delay, 0, 0, Btn.None);
            if (!SharedPresses) StrikeBack(self, dist);
            else if (!QuickAttack(self, dist)) Attack(self, dist);
            return true;
        }

        static readonly StyleResponse StayBehind = StyleResponse.Guard(30);

        /// <summary>The distance at which a run-in (<see cref="runInBeyond"/>) stops: the profile's fighting range, a little beyond melee reach.</summary>
        float PursueStop() => _comesIn > 0 ? T.insideReach - .05f : Mathf.Max(T.meleeReach + T.pursueMeleeMargin, Profiled ? PreferredRange + T.pursuePreferredMargin : 0f);

        /// <summary>The distance it likes to fight at: its own (<see cref="fightRange"/>), else its profile's.</summary>
        float PreferredRange => _comesIn > 0 ? T.insideReach : fightRange > 0f ? fightRange : profile.preferredRange;

        // ---------------------------------------------------------------- openings

        /// <summary>
        /// The opponent's attack has finished its last hit window and it is in recovery (JS punish openings): counter it with a quick
        /// attack at the profile's punish rate, once per opening. True when it queued one.
        /// </summary>
        bool PunishOpening(Fighter self, Fighter opp, float dist)
        {
            if (!opp.IsAttacking || opp.move == null) { _punished = null; return false; }
            var m = opp.move;
            if (_punished == m || m.hits.Count == 0) return false;
            foreach (var w in m.hits) if (w.to >= opp.moveFrame) return false;       // still a blow to come
            if (opp.moveFrame >= m.total - 3 || (!MoveReach && dist > T.meleeReach)) return false;
            return QuickAttack(self, dist, m);
        }

        bool QuickPress(Fighter self, float dist, out Btn button, out int forward)
        {
            button = Btn.S;
            forward = 0;
            if (MoveReach)
            {
                bool Reaches(Btn b, int fwd) => self.moves.Select(b, fwd, 0, false, self) is var m && self.CanPoke(m, self.opponent, dist) && !GoesOver(self, self.opponent, dist, m) &&
                    !(_mindsReach && SpamStage > 0 && (WouldBeCut(self, self.opponent, dist, m) || TooSlow(self, self.opponent, dist, m)));
                if (dist < T.closeReach && Reaches(Btn.P, 0)) button = Btn.P;
                else if (!Reaches(Btn.S, 0))
                {
                    if (Reaches(Btn.S, 1)) forward = 1; // the chain's distant weight is on Forward + S
                    else if (Reaches(Btn.P, 0)) button = Btn.P;
                    else return false;
                }
            }
            else if (dist < T.legacyPunchReach) button = Btn.P;
            else if (dist >= T.legacyWeaponReach) return false;
            return true;
        }

        /// <summary>Choose a reachable first blow before spending the one punish roll for an opening.</summary>
        bool QuickAttack(Fighter self, float dist, MoveDef opening = null)
        {
            if (!SharedPresses || !QuickPress(self, dist, out var button, out int forward)) return false;
            if (opening != null)
            {
                _punished = opening;
                if (R() >= Rate(profile.punishRate) * attackRate) return false;
                if (MoveReach && PickPattern(self, dist, PatternGate.Recovering)) return true;
            }
            Enqueue(2, forward, 0, button);
            _comboLeft = 1;
            return true;
        }

        // ---------------------------------------------------------------- deciding

        void DecideProfiled(Fighter self, Fighter opp, float dist)
        {
            var t = T; var p = profile;
            bool oppDown = opp.state == FState.Down;
            bool wallBehind = WallBehind(self, opp);        // = Cornered: a backflip or step back goes into the wall
            bool presses = Presses(opp);        // he has waited long enough (AIInputSource.Pressure.cs)
            float aggr = presses ? 1f : Aggression(self);
            float pref = PreferredRange;

            // Kage played by the AI: his rage art, as soon as it would take hold
            if (self.RageArtReady && !opp.WouldTurnAside(self)) { Enqueue(1, 0, 0, Btn.None, rage: true); _comboLeft = 0; return; }

            if (HasBook(self))
            {
                if ((oppDown || Rising(opp)) && PickPattern(self, dist, PatternGate.Down)) return;
                if (!oppDown && !Rising(opp))
                {
                    if (opp.GuardBroken)
                    {
                        if (!QuickAttack(self, dist)) Enqueue(t.approachFrames, 1, 0, Btn.None);
                        return;
                    }
                    if (!opp.Grounded && PickPattern(self, dist, PatternGate.Airborne)) return;
                }
            }

            if (oppDown)
            {
                if (dist < t.downReach && R() < 0.5f && !WouldBeCut(self, opp, dist, self.moves.Select(Btn.P, 0, -1, false, self))) { Enqueue(2, 0, -1, Btn.P); _comboLeft = 0; return; }
                if (dist > t.downApproach) Enqueue(18 + N(12), 1, 0, Btn.None); else StepBack(18 + N(12), wallBehind);
                return;
            }
            if (TryAbility(self, dist, sure: presses && Style?.UsesDelayedReads == true)) return;       // Act II's sub-bosses strike with abilities alone: they have nothing else to press on with
            if (MakeRoomForKit(self, dist, wallBehind)) return;          // a whole-kit phase spaces itself for the ability it has still to show

            if (KeepsOff)
            {
                if (dist < pref - t.rangedBackOff && !wallBehind && R() < 0.6f)
                {
                    if (R() < p.dodgeRate) Backflip(false);         // only ever with no wall behind (the branch's own test)
                    else Enqueue(14 + N(10), -1, 0, Btn.None);
                    return;
                }
                if (dist > t.shotRange && R() < p.kunaiRate && AnyShotReady(self)) { Shoot(self); return; }
            }

            // A long weapon is no use close in: step back to its range before anything else, unless he has waited long enough to strike from where he is.
            if (!presses && fightRange > 0f && dist < pref - t.spacingBand && !wallBehind && R() < t.spacingChance)
            {
                Enqueue(8 + N(8), -1, 0, Btn.None);
                return;
            }
            // In an aggressive phase a foe who fights at such a range opens with a string before it thinks of its guard.
            if (fightRange > 0f && aggressive && !opp.InAttackMove && dist <= fightRange + t.attackRangeMargin && R() < aggr && HasBook(self)
                && PickPattern(self, dist, PatternGate.Any)) return;

            // Anticipate pressure between attacks. A defensive foe cannot react to a jab inside the floor.
            // Against a Kage who does nothing he only shows it, and never for long: he used to stand behind it for ten seconds.
            if (UsesRole && p.id == "defensive" && !presses && !opp.InAttackMove && dist <= t.lungeRange && self.PostureFill < t.patternPosture)
            {
                bool calm = Eager && !Threatened;
                if (R() < Rate(p.guardRate + parryRate) * (calm ? t.calmGuard : 1f))
                {
                    HoldStance(calm ? t.holdGuardMin : t.holdGuardMax);
                    return;
                }
            }

            if (dist > Mathf.Max(t.meleeReach, fightRange) + t.attackRangeMargin)
            {
                // out of range: a string of his own that reaches from here, the profile's ways of closing, else walk in to the preferred range and hold there
                if (Eager && !AtArmsLength && HasBook(self) && !opp.InAttackMove && R() < FromAfar && PickPattern(self, dist, PatternGate.Any)) return;
                if (p.dashInRate > 0f && dist < t.dashInRange && R() < p.dashInRate)
                {
                    Enqueue(1, 1, 0, Btn.None, dash: true);
                    Enqueue(6, 1, 0, R() < 0.5f ? Btn.P : Btn.K);
                    Combo(); return;
                }
                if (p.jumpRate > 0f && !PressedLong && dist < t.jumpInRange && R() < p.jumpRate)
                {
                    int wait = UsesPatterns ? Mathf.RoundToInt(Mathf.Lerp(t.jumpNear, t.jumpFar,
                        Mathf.InverseLerp(t.meleeReach + t.attackRangeMargin, t.jumpInRange, dist))) - 1 : 12;
                    Enqueue(1, 1, 1, Btn.None); Enqueue(wait, 1, 0, Btn.None); Enqueue(2, 0, 0, R() < 0.5f ? Btn.K : Btn.S);
                    Combo(); return;
                }
                if (dist > t.specialFar && p.kunaiRate > 0f && R() < p.kunaiRate * 0.6f && AnyShotReady(self)) { Shoot(self); return; }
                if (dist < t.lungeRange && R() < aggr * t.lungeShare) { Enqueue(2, 1, 0, Btn.S); Combo(); return; }      // the shadow step
                _why = "walks up";
                // a ranged foe with something to throw keeps his distance; everyone else goes to Kage
                if ((!KeepsOff || dist > pref + t.approachMargin) && CloseIn(dist)) return;
                if (dist > pref + t.approachMargin || (presses && !KeepsOff)) Enqueue(8 + N(8), 1, 0, Btn.None);
                else if (Eager) Shift(dist, pref, wallBehind);
                else { _why = "holds his range"; Enqueue(10 + N(10), 0, 0, Btn.None); }
                return;
            }

            // in range
            if (R() < aggr)
            {
                if (!HasBook(self)) Attack(self, dist);
                else if (PickPattern(self, dist, PatternGate.Any)) { }
                else if (Eager) Shift(dist, pref, wallBehind);      // every string of his is resting, and a cooldown is a cooldown
                else { _why = "no string ready"; Enqueue(t.approachFrames, dist > t.closeReach ? 1 : 0, 0, Btn.None); }
                return;
            }
            if (p.grabRate > 0f && dist < t.grabRange && (opp.IsGuarding || R() < 0.3f) && R() < p.grabRate)
            {
                Enqueue(2, 1, 0, Btn.P);                                // the throw: Punch toward the foe
                _comboLeft = 0;
                return;
            }
            if (dist < pref - t.spacingBand && !wallBehind && R() < t.spacingChance)
            {
                Enqueue(8 + N(8), -1, 0, Btn.None);                     // too close for its liking: back off to its range
                return;
            }
            float r = R();
            _why = "footwork";
            if (r < t.strafeChance)
            {
                int dir = R() < 0.5f ? 1 : -1;
                if (dir < 0 && wallBehind) dir = 1;
                Enqueue(8 + N(8), dir, 0, Btn.None);
            }
            else if (r < t.strafeChance + t.holdGuardChance && p.guardRate > 0.3f && (!UsesPatterns || self.PostureFill < t.patternPosture))
            {
                HoldStance(t.holdGuardMin + N(t.holdGuardMax - t.holdGuardMin + 1));
            }
            else if (dist > pref + t.stepInMargin) Enqueue(6 + N(6), 1, 0, Btn.None);
            else if (Eager) Shift(dist, pref, wallBehind);
            else { _why = "idle step"; Enqueue(8 + N(10), 0, 0, Btn.None); }
        }

        void HoldStance(int duration)
        {
            _guardFrames = duration;
            _guardLow = false; _parryTry = false; _parryWait = 0;
            _stance = true; _stanceRepress = 0;
        }

        /// <summary>The roll for chaining the next attack of a string after a hit: the legacy odds, or (profiled) the string's remaining attacks and <see cref="AiTuning.comboFollow"/>.</summary>
        bool ChainRoll()
        {
            if (!Profiled) return R() < Mathf.Lerp(0.25f, 0.85f, Level) * attackRate;
            if (_comboLeft <= 0 || R() >= T.comboFollow * attackRate) return false;
            _comboLeft--;
            return true;
        }

        /// <summary>The chance per attack that a punish after a guarded blow is thrown: the legacy <c>level x attackRate</c>, or the profile's punish rate.</summary>
        float PunishChance() => Profiled ? Rate(profile.punishRate) * attackRate : Level * attackRate;

        /// <summary>The fighter's weapon has a reference kata on Back + P (the katana's Poised Fang, the tachi's Thunder Poise).</summary>
        static bool OffersKata(Fighter self) => self != null && self.moves != null && self.moves.Select(Btn.P, -1, 0, false, self) is { profiledOnly: true };

        void Combo() => _comboLeft = Mathf.Max(0, N(profile.comboMax - profile.comboMin + 1) + profile.comboMin - 1);

        /// <summary>One string's first attack, by distance (the legacy bands with the throw and the retreats left to the other branches); the rest of the string chains on hit.</summary>
        void Attack(Fighter self, float dist)
        {
            // against one it knows, a style that minds its reach presses nothing that would go over him
            if (SpamStage > 0 && MindsReach)
            {
                if (CloseAnswer(self, self.opponent, dist, 0) is { } close) PlayStyle(self, close); else HoldStance(T.holdGuardMin);
                return;
            }
            var t = T;
            float r = R();
            if (dist < t.closeReach)
            {
                if (r < 0.38f) Enqueue(2, 0, 0, Btn.P);
                else if (r < 0.60f) Enqueue(2, 0, -1, Btn.K);
                else if (r < 0.78f) Enqueue(2, 0, 0, Btn.K);
                else Enqueue(2, 0, -1, Btn.P);
            }
            else if (dist < t.meleeReach)
            {
                if (r < 0.30f) Enqueue(2, 0, 0, Btn.S);
                else if (r < 0.56f) Enqueue(2, 0, 0, Btn.K);
                else if (r < 0.76f) Enqueue(2, 0, -1, Btn.K);
                else if (r < 0.90f) Enqueue(2, 1, 0, Btn.K);
                else if (r < 0.95f || !OffersKata(self)) Enqueue(2, 0, -1, Btn.S);
                else Enqueue(2, -1, 0, Btn.P);                          // Back + P: the Poised Fang's held overhead (a katana or a tachi)
            }
            else
            {
                if (r < 0.6f) Enqueue(2, 1, 0, Btn.S);                  // the shadow step closes the last of the gap
                else Enqueue(8, 1, 0, Btn.None);
            }
            Combo();
        }

        /// <summary>The ranged Special (a projectile move on the X button) is there to throw and the Shadow it costs is in the bar.</summary>
        bool ShotReady(Fighter self) => self.meter >= T.specialMeter && self.moves.Select(Btn.X, 0, 0, false, self)?.HasProjectile == true;

        /// <summary>A fighter with the kunai flag (the Hollow Mimic) and a knife left throws it as Special + Down, which costs no Shadow meter (SAN-159).</summary>
        static bool KunaiReady(Fighter self) => self.Has(CharacterFlags.CanThrowKunai) && self.KunaiCount > 0;

        bool AnyShotReady(Fighter self) => ShotReady(self) || KunaiReady(self);

        /// <summary>The ranged Special: the family's own (a crescent, Special) when it is ready, else a kunai (Special + Down).</summary>
        void Shoot(Fighter self)
        {
            if (ShotReady(self)) Enqueue(2, 0, 0, Btn.X);
            else Enqueue(2, 0, -1, Btn.X);
        }

        // ---------------------------------------------------------------- ability slots

        /// <summary>
        /// Boss and sub-boss abilities (the JS tryAbility): of the character's abilities that are enabled, off cooldown and in their distance
        /// band, pick one, then roll its chance (times <see cref="AiTuning.aggressiveAbilityMul"/> in an aggressive phase). A hit presses
        /// that slot in <see cref="FrameInput.ability"/>, like a button. An ability the catalog doesn't know is never picked.
        /// </summary>
        /// <summary>
        /// The reaction abilities (<see cref="AbilityDef.reactive"/>), asked every frame the fighter is free: the first one in slot order that is ready, in
        /// range, whose situation holds and whose chance rolls. Returns its slot, 0 for none. A failed roll costs the ability a short wait
        /// (<see cref="ReactiveRetryFrames"/>), so a reaction is not rolled again sixty times a second.
        /// </summary>
        int ReactiveAbility(Fighter self, float dist, bool shovesOnly = false)
        {
            var ids = self.AbilityIds;
            for (int i = 0; i < ids.Count; i++)
            {
                var a = AbilityCatalog.Get(ids[i]);
                if (a == null || !(a.reactive || a.pushAway) || (shovesOnly && !a.pushAway) || !self.AbilityReady(i + 1) || dist < a.range.x || dist > a.range.y) continue;
                // for room, whatever else it is for (AIInputSource.Defence.cs); or else for its own reason
                bool room = a.pushAway && Profiled && WantsRoom(self.opponent) && LandsFirst(self, self.opponent, dist, self.AbilityMove(a.id));
                if (!room && (shovesOnly || !a.reactive || (a.when != null && !a.when(self, self.opponent)))) continue;
                if (_reactiveWait.TryGetValue(a.id, out var until) && self.ctx != null && self.ctx.Clock.Frame < until) continue;
                if (R() < a.chance * (aggressive ? T.aggressiveAbilityMul : 1f)) { _shoveAsked = room; return i + 1; }
                if (self.ctx != null) _reactiveWait[a.id] = self.ctx.Clock.Frame + ReactiveRetryFrames;
            }
            return 0;
        }

        /// <summary>Frames a reaction ability waits after its chance roll failed before it is rolled again.</summary>
        public static int ReactiveRetryFrames => Tuning.Get<AiTuning>().reactiveRetryFrames;
        readonly System.Collections.Generic.Dictionary<string, int> _reactiveWait = new();

        /// <param name="sure">It is time for one: whatever could start now does, without its roll.</param>
        bool TryAbility(Fighter self, float dist, bool sure = false)
        {
            var ids = self.AbilityIds;
            if (ids.Count == 0 || self.Busy) return false;
            bool kit = ShowsWholeKit(self);
            _abilityPick.Clear();
            for (int i = 0; i < ids.Count; i++)
            {
                var a = AbilityCatalog.Get(ids[i]);
                if (a == null || a.inside || !self.AbilityReady(i + 1) || dist < KitNear(self, a) || dist > a.range.y) continue;
                // The style owns these jump responses, including its missed rolls.
                if (DelayedReads && (a.id == SayoAbilities.Rising || a.id == TsugumiAbilities.RisingKnifeId)) continue;
                if (a.reactive || (a.escapeAfterHits > 0 && !a.pushAway))
                {
                    // a reaction or an escape answers its own situation (ReactiveAbility, Fighter.TryEscapeAbility); a whole-kit phase also throws one
                    // that has not come up, once the phase has given it time to (AiTuning.kitGraceFrames)
                    if (!kit || self.AbilitySeen(a.id) || self.FramesWithAbilities < T.kitGraceFrames) continue;
                }
                else if (a.when != null && !a.when(self, self.opponent)) continue;
                if (WouldBeCut(self, self.opponent, dist, self.AbilityMove(a.id)) || GoesOver(self, self.opponent, dist, self.AbilityMove(a.id)) || TooSlow(self, self.opponent, dist, self.AbilityMove(a.id))) continue;
                _abilityPick.Add(i + 1);
            }
            if (_abilityPick.Count == 0) return false;
            int slot = PickWeighted(self, ids, kit || ShowsNow(dist));
            var d = AbilityCatalog.Get(ids[slot - 1]);
            bool unseen = kit && !self.AbilitySeen(d.id);
            float chance = ShowsNow(dist) && !self.AbilitySeen(d.id) ? Mathf.Max(d.chance, FirstShowing) : d.chance;
            if (!unseen && !sure && R() >= chance * (aggressive ? T.aggressiveAbilityMul : 1f)) return false;      // one the phase has not shown is never passed over
            _plan.Clear(); _curLeft = 0;
            Enqueue(1, 0, 0, Btn.None, ability: slot);
            _comboLeft = 0;
            return true;
        }

        /// <summary>The fighter's boss phase shows its whole kit (<see cref="PhaseDef.showWholeKit"/>).</summary>
        static bool ShowsWholeKit(Fighter self) => self.Phases != null && self.Phases.Current != null && self.Phases.Current.showWholeKit;

        /// <summary>
        /// The near end of <paramref name="a"/>'s band: its own, or, in a whole-kit phase that has run its grace and has not played it yet,
        /// <see cref="AiTuning.kitNearFloor"/> when that is nearer.
        /// </summary>
        float KitNear(Fighter self, AbilityDef a)
        {
            if (!ShowsWholeKit(self) || self.AbilitySeen(a.id) || self.FramesWithAbilities < T.kitGraceFrames) return a.range.x;
            return Mathf.Min(a.range.x, T.kitNearFloor);
        }

        /// <summary>A whole-kit phase still has an ability to show that could start now (enabled and ready; a reaction or escape only after the grace).</summary>
        bool KitLeft(Fighter self)
        {
            if (!ShowsWholeKit(self)) return false;
            var ids = self.AbilityIds;
            for (int i = 0; i < ids.Count; i++)
            {
                var a = AbilityCatalog.Get(ids[i]);
                if (a == null || self.AbilitySeen(a.id) || !self.AbilityReady(i + 1)) continue;
                if ((a.reactive || (a.escapeAfterHits > 0 && !a.pushAway)) && self.FramesWithAbilities < T.kitGraceFrames) continue;
                return true;
            }
            return false;
        }

        /// <summary>
        /// One of <see cref="_abilityPick"/>'s slots: uniformly (one draw, as before) when every candidate weighs 1, else by <see cref="AbilityDef.weight"/>,
        /// times <see cref="AiTuning.kitUnseenWeight"/> for one a whole-kit phase has not played yet.
        /// </summary>
        int PickWeighted(Fighter self, IReadOnlyList<string> ids, bool kit)
        {
            float Weight(int s)
            {
                var a = AbilityCatalog.Get(ids[s - 1]);
                float w = Mathf.Max(0f, a.weight);
                return kit && !self.AbilitySeen(a.id) ? w * T.kitUnseenWeight : w;
            }
            float total = 0f;
            bool weighted = false;
            foreach (var s in _abilityPick)
            {
                float w = Weight(s);
                total += w;
                if (!Mathf.Approximately(w, 1f)) weighted = true;
            }
            if (!weighted || total <= 0f) return _abilityPick[N(_abilityPick.Count)];
            float r = R() * total;
            foreach (var s in _abilityPick)
            {
                r -= Weight(s);
                if (r < 0f) return s;
            }
            return _abilityPick[_abilityPick.Count - 1];
        }

        /// <summary>
        /// A whole-kit phase (<see cref="PhaseDef.showWholeKit"/>) with an ability still to show that is ready but out of its distance band: step back to
        /// make room for a ranged one (never into a wall), or close in for a close one. True when it planned the step. Nothing when one is in its band
        /// (<see cref="TryAbility"/> takes that one) or none is ready.
        /// </summary>
        bool MakeRoomForKit(Fighter self, float dist, bool wallBehind)
        {
            if (!ShowsWholeKit(self)) return false;
            var ids = self.AbilityIds;
            bool needRoom = false, needClose = false;
            for (int i = 0; i < ids.Count; i++)
            {
                var a = AbilityCatalog.Get(ids[i]);
                if (a == null || self.AbilitySeen(a.id) || !self.AbilityReady(i + 1)) continue;
                if ((a.reactive || (a.escapeAfterHits > 0 && !a.pushAway)) && self.FramesWithAbilities < T.kitGraceFrames) continue;
                float near = KitNear(self, a);
                if (dist >= near && dist <= a.range.y) return false;
                if (dist < near) needRoom = true; else needClose = true;
            }
            if (needRoom && !wallBehind)
            {
                if (R() < 0.5f) Backflip(false);
                else Enqueue(16 + N(10), -1, 0, Btn.None);
                return true;
            }
            if (needClose)
            {
                Enqueue(8 + N(6), 1, 0, Btn.None);
                return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- boss strings

        MoveDef _chainSeen;          // the move last seen running (to notice a new one)
        MoveDef _chainLast;          // the last move that ran (what ended, for AbilityDef.chainIf)
        AbilityDef _chainFrom;       // the ability whose move (or its links) is running or just ended
        bool _chainConnected;
        int _whiffUntil;
        int _chainSlot, _chainWait;  // the chained slot and its remaining free frames

        /// <summary>
        /// A boss string (<see cref="AbilityDef.chain"/>): while an ability's move runs it is remembered; on the first free frame after it, the AI rolls the
        /// ability's <see cref="AbilityDef.chainChance"/> and, on a hit, holds still for the string's beat and presses the first of its follow-ups that is
        /// enabled, ready, in its band and whose situation holds. True when it used the frame (holding the beat or pressing).
        /// </summary>
        bool ChainStep(Fighter self, Fighter opp, float dist, ref FrameInput o)
        {
            if (self.IsAttacking)
            {
                if (self.move != _chainSeen)
                {
                    _chainSeen = self.move;
                    _chainLast = self.move;
                    var a = AbilityOf(self, self.move);
                    if (a != null)
                    {
                        _chainFrom = a;
                        _chainConnected = false;
                    } // a then follow-up keeps the connection of the first move
                    _chainSlot = 0;
                }
                _chainConnected |= self.MoveConnected;
                return false;
            }
            _chainSeen = null;
            if (self.Busy) { _chainFrom = null; _chainSlot = 0; return false; }
            if (_chainSlot > 0)
            {
                if (--_chainWait > 0) return true;
                int slot = _chainSlot;
                _chainSlot = 0;
                if (!self.AbilityReady(slot) || opp.state is FState.Down or FState.KO) return false;
                _plan.Clear(); _curLeft = 0; _comboLeft = 0; _guardFrames = 0;
                o.ability = slot;
                return true;
            }
            if (_chainFrom == null) return false;
            var from = _chainFrom;
            _chainFrom = null;
            if (from.chain == null || from.chain.Length == 0 || opp.state is FState.Down or FState.KO or FState.Thrown) return false;
            bool whiff = !LegacyReplay && BossTuning.Current.whiffOpenings && !_chainConnected && !from.landsLater;
            if (whiff)
            {
                // Also hold the opening when the roll fails or no follow-up is ready.
                _whiffUntil = _polls + BossTuning.Current.whiffBeat;
                _plan.Clear();
                _curLeft = _comboLeft = 0;
                DropPattern();
            }
            if (from.chainIf != null && !from.chainIf(_chainLast)) return whiff;
            // chest to chest the string goes on with a close-range attack, when one is ready (AIInputSource.Pressure.cs)
            if (!whiff && !AtArmsLength && FightInside(self, opp, dist)) return false;
            float chance = from.chainChance != null ? from.chainChance(self) : T.defaultChainChance;
            if (R() >= chance * (whiff ? from.whiffChainMul : 1f)) return whiff;
            if (!whiff && AtArmsLength && FightInside(self, opp, dist)) return false;
            var ids = self.AbilityIds;
            bool kitLeft = KitLeft(self);
            int pick = 0, beat = MindsReach && from.chainBeat != null ? from.chainBeat(self) : 0;
            foreach (var id in from.chain)
            {
                int s = IndexOf(ids, id) + 1;
                var a = AbilityCatalog.Get(id);
                if (s <= 0 || a == null || !self.AbilityReady(s)) continue;
                if (dist < a.range.x - ChainRangeSlack || dist > a.range.y + ChainRangeSlack) continue;
                if (a.when != null && !a.when(self, opp)) continue;
                if (self.AbilityMove(id) is var next && (GoesOver(self, opp, dist, next, beat) || TooSlow(self, opp, dist, next))) continue;
                if (!kitLeft || !self.AbilitySeen(a.id)) { pick = s; break; }       // a whole-kit phase takes a follow-up it has not shown first
                if (pick == 0) pick = s;
            }
            // with abilities still to show and none of them on this string, the string waits: the decision picks one (or makes room for it)
            if (pick == 0 || (kitLeft && self.AbilitySeen(ids[pick - 1]))) return whiff;
            _chainSlot = pick;
            _chainWait = Mathf.Max(1, from.chainBeat != null ? from.chainBeat(self) : T.defaultChainBeat);
            if (whiff)
            {
                _whiffUntil = _polls + Mathf.Max(_chainWait, BossTuning.Current.whiffBeat);
                _chainWait = 1; // the first free frame after the opening can press the slot
            }
            _plan.Clear(); _curLeft = 0;
            return true;
        }

        /// <summary>How far outside a follow-up's distance band a string still takes it, metres.</summary>
        public static float ChainRangeSlack => Tuning.Get<AiTuning>().chainRangeSlack;

        /// <summary>The ability whose move <paramref name="m"/> is (its own, or the phase variant it starts), or null.</summary>
        static AbilityDef AbilityOf(Fighter self, MoveDef m)
        {
            if (m == null) return null;
            foreach (var id in self.AbilityIds)
            {
                var am = self.AbilityMove(id);
                if (am == null) continue;
                if (am == m || (am.variantFor != null && am.variantFor(self) == m)) return AbilityCatalog.Get(id);
            }
            return null;
        }

        static int IndexOf(IReadOnlyList<string> ids, string id)
        {
            for (int i = 0; i < ids.Count; i++) if (ids[i] == id) return i;
            return -1;
        }

        /// <summary>Drops a string in progress (the fighter was hit, or a round began).</summary>
        void DropChain() { _whiffUntil = 0; _chainConnected = false; _chainFrom = null; _chainSeen = null; _chainSlot = 0; }
    }
}
