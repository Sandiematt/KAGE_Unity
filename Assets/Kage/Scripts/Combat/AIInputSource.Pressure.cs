using UnityEngine;

namespace Kage
{
    /// <summary>
    /// What keeps a foe on Kage (the owner's report of 2026-12-24: the mini-bosses and sub-bosses stood still). A foe who has let
    /// <see cref="Patience"/> frames pass without a blow goes and strikes, whatever his guard, his spacing and his aggression say. He walks up in one go
    /// instead of a step at a time, shifts his feet where he used to stand, and prowls while another foe has the turn. Inside
    /// <see cref="AiTuning.insideReach"/> he takes the close-range attacks of his own (<see cref="AbilityDef.inside"/>). The bosses, the Ronin, Young Rem and a foe who
    /// is told to hold back (<see cref="CharacterDef.attackRate"/>) keep the old ways. FoePressureTests holds the numbers.
    /// <para>
    /// Act II was left out of it by the owner's order of 2026-12-24. His order of 2026-12-29 takes its place: "they rarely fight at all; some do fight but some
    /// do not even attack at all". So Act II's sub-bosses, the Mimic, the Ward and every foe of its roads press on as Act I's do, each with the blows of his own
    /// style (<see cref="PressStyle"/>). New for everybody that day: one who fights from further off comes in now and then (<see cref="ComesIn"/>), a string
    /// that met his guard is answered (<see cref="AnswerGuarded"/>), and one who is pressed for long strikes his way out (<see cref="PressedLong"/>).
    /// </para>
    /// </summary>
    public partial class AIInputSource
    {
        int _sinceBlow;             // free frames since his last blow, with Kage on his feet
        int _silent, _beaten;       // all frames since then, reeling and on guard too, and the blows he took or stopped in them
        int _entries, _unanswered;    // the last state he entered, and the blows his guard has stopped that he has not answered
        int _apart, _comesIn;       // frames a foe who fights from further off has been away from Kage, and those he still has to come in
        FightRandom _insideRng;
        string _lastInside;

        bool _friendly;             // a friendly bout in the yard (Young Rem): he does not press

        /// <summary>He presses on, and takes turns and places as those who do (<see cref="EngagementManager"/>).</summary>
        public bool PressesOn => Eager;

        /// <summary>This foe presses on by himself.</summary>
        bool Eager => Profiled && !_friendly && !LegacyReplay && T.pressOn && _role.Id != "boss" && attackRate >= .5f && profile.aggression > 0f;

        /// <summary>
        /// A sub-boss who presses on is in reach so much sooner that some of his attacks never got their turn: one he has not shown in this phase comes first when
        /// it could start now.
        /// </summary>
        bool ShowsMore => Eager && _role.Id == "sub" && !SlipsAway && !AtArmsLength;
        /// <summary>From here. One with a range of his own (Kuroe) fights chest to chest with what is made for it, and shows the rest from further out.</summary>
        bool ShowsNow(float dist) => ShowsMore && (fightRange <= 0f || dist > T.insideReach);
        /// <summary>He fights from the length of his spear (Shiden) and keeps to it: nothing brings him in sooner than his own strings do.</summary>
        bool AtArmsLength => fightRange >= 1.8f;
        /// <summary>The least chance he takes such an attack at: it is not passed over, as in a phase that shows its whole kit.</summary>
        const float FirstShowing = 1f;
        /// <summary>How often he comes in with a string that reaches Kage from where he is, a leap, instead of on foot.</summary>
        const float FromAfar = .4f;

        /// <summary>The free frames he lets pass without a blow. A slow decider takes longer, a harder stage gives him less.</summary>
        public int Patience => Mathf.RoundToInt(Mathf.LerpUnclamped(T.patienceEasy, T.patienceHard, Mathf.Clamp01(Level)) * (profile.heavy ? T.heavyPatience : 1f));

        /// <summary>He has waited long enough. Never into a blow that is already on its way; one that is spent is no reason to wait.</summary>
        bool Presses(Fighter opp) => Eager && _sinceBlow >= Patience && !Swings(opp) && !SlipsAway;

        /// <summary>A blow of his is still to come out of the move he is in.</summary>
        static bool Swings(Fighter f) => f.InAttackMove && (f.move.hits.Count == 0 || f.moveFrame <= Fighter.LastActiveFrame(f.move));

        /// <summary>He is in a move of his own that is no roll, no step back and no getting up.</summary>
        static bool Strikes(Fighter f) => f.IsAttacking && f.move != null && f.move != f.moves.roll && f.move != f.moves.backflip && f.move != f.moves.getUp && f.move != f.moves.getUpFront;

        /// <summary>
        /// A foe who lives by stepping out of things (<see cref="evadeLimit"/>, Hisame) and has that step left, while Kage is striking at her: she keeps to it
        /// instead of trading blows chest to chest. Against a Kage who only stands there she fights inside like the others. A limit alone does not make anybody
        /// such a foe: one who never steps out of a blow (no share of it in <see cref="BossTuning.deflects"/>: Gonryu, Moro, Nagi, and every mini-boss) used to wait for a step he never took, and had no
        /// patience, no close-range attack and no answer from behind his guard for as long as Kage went on striking.
        /// </summary>
        bool SlipsAway => evadeLimit > 0 && MayEvade && Threatened && _role.Id == "sub" && BossTuning.Current.DeflectOf(_characterId) is not { dodge: <= 0f };

        /// <summary>Kage has struck at him lately, so a guard held against the next blow is worth it.</summary>
        bool Threatened => _seen.Count > 0 && _polls - _seen[_seen.Count - 1].frame <= T.threatFrames;

        /// <summary>
        /// Every poll: how long it has been. Reeling, a step back and getting up only stop the count: they used to begin it again, so a Kage who kept striking
        /// kept him quiet for as long as he liked.
        /// </summary>
        void WatchPatience(Fighter self, Fighter opp)
        {
            bool stands = !opp.IsDown && !Rising(opp) && opp.state is not (FState.Launched or FState.Thrown or FState.KO);
            if (_entries != self.StateEntries)
            {
                _entries = self.StateEntries;
                if (self.state is FState.Hitstun or FState.Blockstun or FState.Launched or FState.Thrown) _beaten++;
                _unanswered = self.state switch { FState.Blockstun => _unanswered + 1, FState.Hitstun or FState.Launched or FState.Thrown or FState.Down => 0, _ => _unanswered };
            }
            if (Strikes(self)) _sinceBlow = _silent = _beaten = _unanswered = 0;
            else if (stands)
            {
                _silent++;
                if (!self.Busy || self.state == FState.Blockstun) _sinceBlow++;
            }
        }

        /// <summary>
        /// Kage has kept him from striking for a long time, with blows he took or had to stop: the next thing he does is strike his way out
        /// (<see cref="GetsOut"/>, <see cref="BreaksOut"/>). Sooner on a harder stage.
        /// </summary>
        internal bool PressedLong => Eager && _beaten >= T.breakBlows && _silent >= Mathf.Lerp(T.breakAfterEasy, T.breakAfterHard, Mathf.Clamp01(Level));

        /// <summary>
        /// The way out on a free frame, his guard up or not: his shove if it is ready and reaches, else a close-range attack. Blows on their way don't hold him
        /// back, and don't stop him before the first of his has landed (<see cref="MakesRoomWith"/>): all of them hurt. It is shown with the tell of an answered
        /// parry, can be guarded and parried like any other, and there are <see cref="AiTuning.shoveRest"/> frames between two.
        /// </summary>
        bool GetsOut(Fighter self, Fighter opp, float dist, out int slot)
        {
            slot = 0;
            if (!PressedLong || _polls < _nextShove || !self.Grounded || !opp.Grounded || opp.IsDown || Rising(opp) ||
                opp.state is FState.Hitstun or FState.Thrown or FState.KO) return false;
            var ids = self.AbilityIds;
            foreach (bool shove in new[] { true, false })
                for (int i = 0; i < ids.Count && slot == 0; i++)
                    if (AbilityCatalog.Get(ids[i]) is { } a && (shove ? a.pushAway : a.inside) && self.AbilityReady(i + 1) && dist >= a.range.x && dist <= a.range.y &&
                        (shove || a.when == null || a.when(self, opp)) && self.AbilityMove(a.id) is { hits: { Count: > 0 } }) slot = i + 1;
            if (slot == 0) return false;
            _shoveAsked = true;
            self.AttackTell();
            return true;
        }

        /// <summary>
        /// He has stopped a blow of Kage's and the string is over: he strikes, once for each string and not always (<see cref="AiTuning.guardAnswer"/>). For one he has read
        /// there is more to it (<see cref="AnswerSpentString"/>).
        /// </summary>
        void AnswerGuarded(Fighter self, Fighter opp, float dist)
        {
            if (!Eager || _unanswered == 0 || _meetsOneButton || SlipsAway || self.Busy || !self.Grounded || Swings(opp) || opp.IsDown || Rising(opp) || dist > T.oneButtonReach) return;
            _unanswered = 0;
            if (_mindsReach && _answerAsked) return;        // it has its answer already (StrikeBack), and this would take it away again
            _insideRng ??= StyleStream(self, "inside/");
            if (!_insideRng.Chance(T.guardAnswer * LevelScale())) return;
            DropPattern();
            _plan.Clear();
            _curLeft = _comboLeft = 0;
            if (FightInside(self, opp, dist, sure: true) || StyleStrikes(self, opp, dist) || (SharedPresses && QuickAttack(self, dist)) || TryAbility(self, dist, sure: true)) DropGuard();
        }

        int _blocked, _nextPast;    // frames a fellow has stood in his way, and when he may slip past one again

        /// <summary>
        /// He is on his way to Kage and another foe stands right in front of him: he slides past, and Kage too if he is that near, and comes out on the other side. Foes push each
        /// other, so on the road he walked into the back of the one before him for as long as he had his place (a Shade for fifteen seconds).
        /// </summary>
        bool SlipsPast(Fighter self, Fighter opp, float dist)
        {
            bool inTheWay = false;
            if (Eager && !self.Busy && self.Grounded && opp.Grounded && !opp.IsDown && self.ctx != null && dist > T.meleeReach + T.attackRangeMargin && dist <= T.slipPast && !(KeepsOff && dist <= PreferredRange))
                foreach (var f in self.ctx.Fighters)
                {
                    if (f == null || f == self || f.team != self.team || !f.isActiveAndEnabled || f.PassesThrough) continue;
                    float ahead = (f.Pos.x - self.Pos.x) * self.facing;
                    if (ahead > 0f && ahead <= Fighter.PushWidth + .12f && ahead < dist) { inTheWay = true; break; }
                }
            _blocked = inTheWay ? _blocked + 1 : 0;
            if (_blocked < T.blockedFrames || _polls < _nextPast || Swings(opp)) return false;
            _blocked = 0;
            _nextPast = _polls + T.slipPastRest;
            return true;
        }

        static bool OnlyWalks(StyleResponse response)
        {
            foreach (var s in response.Steps) if (s.kind != StyleStep.Kind.Walk) return false;
            return true;
        }

        /// <summary>He fights from further off, and is not on his way in just now.</summary>
        bool KeepsOff => profile.ranged && _comesIn <= 0;

        /// <summary>
        /// Every poll while it is his turn: how long a foe who throws, or strikes with a chain, has kept away. After <see cref="AiTuning.comeInAfter"/> frames, more while he has something to throw, he has
        /// <see cref="AiTuning.comeInFrames"/> to come in and fight, and goes back to his distance behind the first blow he strikes there.
        /// </summary>
        void WatchDistance(Fighter self, float dist)
        {
            if (!Eager) return;
            if (!profile.ranged) { WatchArts(self); return; }
            if (_comesIn > 0)
            {
                _comesIn--;
                if (Strikes(self) && dist <= T.meleeReach) _comesIn = 0;
            }
            else if (dist <= T.meleeReach) _apart = Mathf.Max(0, _apart - 2);
            else if (++_apart >= (AnyShotReady(self) ? T.throwerComesInAfter : T.comeInAfter))
            {
                _apart = 0;
                _comesIn = T.comeInFrames;
            }
        }

        int _sinceArt;
        bool _artShown;

        /// <summary>
        /// The same for a mini-boss who fights at a weapon's length (the owner, 2026-12-29, after playing: "the martial for mini bosses at check point is not coming"). His close-range strings
        /// are asked for within <see cref="AiTuning.insideReach"/> (1.12 m), but he runs in no nearer than <see cref="PursueStop"/> (1.55 m), and a Kage with a blade stands off at a metre and a half: on the road they were
        /// only ever seen by one who walked into his chest, as the tests did. So he comes in for one: the first soon after he has got his turn, then every <see cref="AiTuning.artsAfter"/> frames without
        /// one. A foe with a long weapon of his own (the Ward) half as often.
        /// </summary>
        void WatchArts(Fighter self)
        {
            if (_role.Id == "sub" || !KnowsArts(self)) return;
            if (AbilityOf(self, self.IsAttacking ? self.move : null)?.inside == true)
            {
                _sinceArt = _comesIn = 0;
                _artShown = true;
            }
            else if (_comesIn > 0) _comesIn--;
            else if (++_sinceArt >= (_artShown ? T.artsAfter : T.artsFirst) * (fightRange > 0f ? 2 : 1))
            {
                _sinceArt = 0;
                _comesIn = T.comeInFrames;
            }
        }

        static bool KnowsArts(Fighter self)
        {
            foreach (string id in self.AbilityIds) if (AbilityCatalog.Get(id)?.inside == true) return true;
            return false;
        }

        /// <summary>He is on his way in: up to Kage, and then whatever he has for close range. His style only gets its reactions meanwhile.</summary>
        bool ComesIn(Fighter self, Fighter opp, float dist)
        {
            if (_comesIn <= 0 || opp.IsDown || Rising(opp) || !opp.Grounded) return false;
            _why = "comes in";
            if (dist > T.insideReach)
            {
                if (!CloseIn(dist)) Enqueue(8, 1, 0, Btn.None);
                return true;
            }
            return FightInside(self, opp, dist, sure: true) || (HasBook(self) && PickPattern(self, dist, PatternGate.Any));
        }

        /// <summary>
        /// A foe with a style who has waited long enough. A blow of the style's own comes first, whatever chance it gives it, but never past its cooldown. When none holds
        /// the steps, the waits and the guards it would do instead are left out (<see cref="LeavesOut"/>), and the shared AI decides exactly as it does for one without a style: he
        /// strikes with what his set has, or goes to Kage. One who keeps his distance keeps his style's footwork, and has his strings tried here.
        /// </summary>
        bool PressStyle(Fighter self, Fighter opp, float dist)
        {
            if (Style == null || !StyleWaitedLong(opp)) return false;
            // One who throws and still has something to throw does that from where he stands. A dash cut of his style took the Mimic in to Kage each time his patience was over.
            if (KeepsOff && AnyShotReady(self) && dist > T.meleeReach)
            {
                if (StyleStrikes(self, opp, dist, thrown: true)) return true;
                if (dist <= T.shotRange) return false;
                Shoot(self);
                return true;
            }
            return StyleStrikes(self, opp, dist) || (KeepsOff && HasBook(self) && PickPattern(self, dist, PatternGate.Any));
        }

        bool StyleWaitedLong(Fighter opp) => Presses(opp) && !opp.IsDown && !Rising(opp) && opp.Grounded;

        /// <summary>
        /// A style's rules are asked before the shared AI, and most of what they say is a step or a wait, so without this his patience would never have been asked about. What it asks on
        /// every frame, the Flicker's pacing, is left out only after twice his patience: with somebody behind it, it paced back into him for six seconds.
        /// </summary>
        bool LeavesOut(Fighter self, Fighter opp, StyleRule r) => !KeepsOff && StyleWaitedLong(opp) &&
            (r.everyFrame ? _sinceBlow >= 2 * Patience && OnlyWalks(r.response) : !HasBlow(self, r.response));

        readonly System.Collections.Generic.List<StyleRule> _strikes = new();

        /// <summary>One of the rules a style decides by that begins or ends in a blow and holds now, by the weight of its chance. Its reactions keep their own dice.</summary>
        /// <param name="thrown">Only one that throws something.</param>
        bool StyleStrikes(Fighter self, Fighter opp, float dist, bool thrown = false)
        {
            if (Style == null) return false;
            var v = View(self, opp, dist);
            int now = StyleNow(self);
            _strikes.Clear();
            float total = 0f;
            foreach (var r in Style.Rules)
            {
                if (r.everyFrame || now < r.readyAt || r.chance <= 0f || (DelayedReads && r.kageAirborne == true) || !HasBlow(self, r.response, thrown)) continue;
                if (!r.Holds(v) || !r.response.CanStart(self, opp) || (!r.ownRisk && WouldBeCut(self, opp, dist, r.response)) || GoesOver(self, opp, dist, r.response) || TooSlow(self, opp, dist, r.response)) continue;
                _strikes.Add(r);
                total += r.chance;
            }
            if (_strikes.Count == 0) return false;
            _insideRng ??= StyleStream(self, "inside/");
            float roll = _insideRng.Value() * total;
            var pick = _strikes[_strikes.Count - 1];
            foreach (var r in _strikes)
            {
                roll -= r.chance;
                if (roll < 0f) { pick = r; break; }
            }
            pick.readyAt = now + pick.cooldownFrames;
            PlayStyle(self, pick.response);
            StyleRulesFired++;
            LastStyleRule = pick.name;
            return true;
        }

        /// <summary>Somewhere in it he strikes, throws or takes hold: a step, a guard or a stance alone is none.</summary>
        static bool HasBlow(Fighter self, StyleResponse response, bool thrown = false)
        {
            foreach (var s in response.Steps)
            {
                var m = s.kind switch
                {
                    StyleStep.Kind.Press => self.moves.Select(s.btn, s.fwd, s.dy, false, self), StyleStep.Kind.Ability => self.AbilityMove(s.ability), _ => null,
                };
                if (thrown ? m != null && m.HasProjectile : m != null && (m.hits.Count > 0 || m.isThrow || m.HasProjectile || m.hazard != null || m.extraHazards.Count > 0)) return true;
            }
            return false;
        }

        /// <summary>A step in of a style's, from where the others run: he runs. From nine metres off a Shade and a Ward came a step at a time and never arrived.</summary>
        bool RunsInstead(StyleResponse response, float dist)
        {
            if (!Eager || dist <= Mathf.Max(RunBeyond, PursueStop() + .1f)) return false;
            foreach (var s in response.Steps) if (s.kind != StyleStep.Kind.Walk || s.fwd <= 0) return false;
            _plan.Clear();
            _curLeft = _comboLeft = 0;
            return CloseIn(dist);
        }

        /// <summary>Frames until he decides again: a breath after a blow or a guard, next to none after a step, or he would stand still between any two of them.</summary>
        int ThinkAgain()
        {
            bool steps = Eager && _pattern == null && _guardFrames <= 0;
            foreach (var s in _plan) if (s.btn != Btn.None || s.ability > 0 || s.guard || s.tap) steps = false;
            if (steps) return 1;
            return Mathf.RoundToInt(Mathf.Lerp(16f, 5f, Level) * ThinkMul) + N(6);
        }

        /// <summary>Further than this he runs: his own distance, else the shared one. A heavy foe walks at half the pace of the others and would never get to a Kage who keeps moving.</summary>
        float RunBeyond => runInBeyond > 0f ? runInBeyond : !Eager ? 0f : profile.heavy ? Mathf.Min(HeavyRuns, T.runInFrom) : T.runInFrom;
        const float HeavyRuns = 2f;

        /// <summary>
        /// Up to Kage. Beyond <see cref="RunBeyond"/> forward is held past the run threshold, and either way <see cref="PursueStop"/> cuts it short in Poll.
        /// </summary>
        bool CloseIn(float dist)
        {
            if (RunBeyond > 0f && dist > RunBeyond)
            {
                Enqueue(Mathf.Clamp(Mathf.RoundToInt(dist * 12f) + 30, 36, 96), 1, 0, Btn.None, pursue: true);
                return true;
            }
            if (!Eager || dist <= PursueStop()) return false;
            Enqueue(Mathf.Clamp(Mathf.RoundToInt(dist * 12f), 12, 40), 1, 0, Btn.None, pursue: true);
            return true;
        }

        /// <summary>
        /// Where he used to stand for a moment he shifts his feet: a step in when he is further off than he likes, one out when he is nearer, else either way.
        /// Now and then he does stand, for less than <see cref="AiTuning.standMax"/> frames.
        /// </summary>
        void Shift(float dist, float likes, bool wallBehind)
        {
            if (R() < T.standChance) { _why = "stands"; Enqueue(4 + N(Mathf.Max(1, T.standMax - 4)), 0, 0, Btn.None); return; }
            int dir = dist > likes + T.stepInMargin ? 1 : dist < likes - T.stepInMargin ? -1 : R() < .5f ? 1 : -1;
            if (dir < 0 && wallBehind) dir = 1;
            _why = "footwork";
            Enqueue(8 + N(8), dir, 0, Btn.None);
        }

        /// <summary>
        /// He has a place in the fight, but another foe has the turn: he stays within a step of Kage and keeps his feet moving. He used to stand there
        /// until it was over, and on the road it is somebody else's turn half the time.
        /// </summary>
        FrameInput Prowl(Fighter self, Fighter opp, float dist, FrameInput o)
        {
            if (!_waited) { _waited = true; _plan.Clear(); _curLeft = 0; }
            if (_curLeft <= 0)
            {
                if (_plan.Count > 0) { _cur = _plan.Dequeue(); _curLeft = _cur.frames; }
                else if (!self.Busy)
                {
                    float likes = PreferredRange + T.prowlOutside;
                    if (dist > likes + .6f) Enqueue(10, 1, 0, Btn.None);
                    else Shift(dist, likes, WallBehind(self, opp));
                }
            }
            if (_curLeft > 0)
            {
                _curLeft--;
                o.dx = (int)(_cur.fwd * self.facing);
            }
            return o;
        }

        /// <summary>
        /// Kage stands against him: one of his close-range attacks (<see cref="AbilityDef.inside"/>) instead of a step back or a blow meant for further out.
        /// Not at a Kage who lies, gets up or would still reel when it lands, and not in front of a blow that would land first. The same one seldom comes twice running.
        /// </summary>
        /// <param name="sure">It is time for one: no roll whether.</param>
        bool FightInside(Fighter self, Fighter opp, float dist, bool sure = false)
        {
            if (!Profiled || attackRate <= 0f || dist > T.insideReach || SlipsAway || !self.Grounded || !opp.Grounded || opp.IsDown || Rising(opp) || opp.state is FState.Thrown or FState.KO) return false;
            // A Kage who hides behind his guard is taken hold of. A mini-boss's own strings had left no room for his throw at all.
            if (_role.Id != "sub" && Eager && SharedPresses && profile.grabRate > 0f && opp.IsGuarding && opp.CanBeThrown && dist <= T.grabRange &&
                self.moves.Select(Btn.P, 1, 0, false, self) is { isThrow: true })
            {
                _insideRng ??= StyleStream(self, "inside/");
                if (_insideRng.Chance(profile.grabRate))
                {
                    _why = "takes hold";
                    Enqueue(2, 1, 0, Btn.P);
                    _comboLeft = 0;
                    return true;
                }
            }
            var ids = self.AbilityIds;
            _abilityPick.Clear();
            for (int i = 0; i < ids.Count; i++)
            {
                var a = AbilityCatalog.Get(ids[i]);
                if (a == null || !a.inside || !self.AbilityReady(i + 1) || dist < a.range.x || dist > a.range.y) continue;
                if (a.when != null && !a.when(self, opp)) continue;
                var move = self.AbilityMove(a.id);
                if (move == null || !LandsFirst(self, opp, dist, move) || Reels(move) > InsideWait) continue;
                _abilityPick.Add(i + 1);
            }
            if (_abilityPick.Count == 0) return false;
            _insideRng ??= StyleStream(self, "inside/");         // his other choices keep their dice
            // with an attack of his ready that he has not shown yet, that one gets its turn half the time
            if (!sure && !Presses(opp) && !_insideRng.Chance(Mathf.Clamp01(T.insideChance * LevelScale() + (aggressive ? T.insideAggressive : 0f)) * (HasNew(self, dist) ? .5f : 1f))) return false;
            float Weight(int slot) => AbilityCatalog.Get(ids[slot - 1]).weight * (ids[slot - 1] == _lastInside ? T.insideRepeat : 1f);
            float total = 0f;
            foreach (int slot in _abilityPick) total += Weight(slot);
            float roll = _insideRng.Value() * total;
            int pick = _abilityPick[_abilityPick.Count - 1];
            foreach (int slot in _abilityPick)
            {
                roll -= Weight(slot);
                if (roll < 0f) { pick = slot; break; }
            }
            _lastInside = ids[pick - 1];
            _why = "fights inside";
            _plan.Clear();
            _curLeft = _comboLeft = 0;
            // a Kage who still reels when it lands could do nothing about it: he lets the last of it pass first
            int wait = Reels(self.AbilityMove(ids[pick - 1]));
            if (wait > 0) Enqueue(wait, 0, 0, Btn.None);
            Enqueue(1, 0, 0, Btn.None, ability: pick);
            return true;

            int Reels(MoveDef m) => opp.state != FState.Hitstun ? 0 : Mathf.Max(0, Mathf.CeilToInt(opp.StunLeft - m.hits[0].from / Mathf.Max(.1f, self.PlaybackRate)) + 1);
        }

        /// <summary>One of his other attacks could start from here now and has not come up in this phase.</summary>
        bool HasNew(Fighter self, float dist)
        {
            if (!ShowsMore || fightRange > 0f) return false;
            var ids = self.AbilityIds;
            for (int i = 0; i < ids.Count; i++)
            {
                var a = AbilityCatalog.Get(ids[i]);
                if (a != null && !a.inside && !a.reactive && !a.pushAway && a.escapeAfterHits <= 0 && !self.AbilitySeen(a.id) && self.AbilityReady(i + 1) && dist >= a.range.x && dist <= a.range.y &&
                    (a.when == null || a.when(self, self.opponent))) return true;
            }
            return false;
        }

        /// <summary>The most frames he waits for Kage to be able to answer before a close-range attack: longer, and he does something else.</summary>
        const int InsideWait = 14;
    }
}
