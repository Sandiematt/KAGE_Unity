using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Who may attack (SAN-83): at most <see cref="EngagementTuning.maxAttackers"/> foes are <b>engaged</b> at once; the
    /// others wait at a distance and circle (<see cref="AIInputSource"/>). Foes are the fighters not on Kage's team (team 0);
    /// Kage's side is never limited. One per fight (<see cref="FightContext.Engagement"/>), updated by the fight loop at the
    /// start of every frame, after targets are picked and before input (ADR-0002).
    /// <para>The rules, in order, each frame:</para>
    /// <list type="number">
    /// <item>An engaged foe that is knocked out, gone (inactive) or has no target leaves its place.</item>
    /// <item>Free places go to the waiting foes nearest to their targets, a mini-boss counted <see cref="EngagementTuning.miniBossLead"/> nearer (ties: fighter order). So when an engaged foe is
    /// defeated, the nearest waiting foe takes its place on the next frame.</item>
    /// <item>The engaged foe farthest from its target gives its place to the nearest waiting foe when that one is
    /// <see cref="EngagementTuning.swapMargin"/> nearer, but only while it is not committed to an attack
    /// (<see cref="Fighter.CommittedToAttack"/>).</item>
    /// <item>A foe who has waited too long takes the place of the one who has just struck, or has had his the longest (<see cref="EngagementTuning.waitLimit"/>).</item>
    /// </list>
    /// A foe that isn't engaged can't attack: its attack buttons are dropped at the input phase
    /// (<see cref="Fighter.PollInput"/>), whatever drives it. Together with rule 3 this means every foe in an attack move is
    /// engaged, so no more than maxAttackers foes are ever <see cref="Fighter.InAttackMove"/> on the same frame.
    /// With one foe it is always engaged and nothing changes.
    /// <para>While Kage is in a chained execution (<see cref="ChainExecutions"/>) the foes it has not taken strike one at a time and early in a kill
    /// (<see cref="WaitsForTheKill"/>), and the one he holds gives up its place.</para>
    /// <para>In an arena with ledges a foe who can't get at Kage from the floor he is on leaves his place to one who can (SAN-340, <see cref="AIInputSource.CutOff"/>).</para>
    /// </summary>
    public sealed partial class EngagementManager
    {
        readonly List<Fighter> _engaged = new();
        Fighter _token, _answer, _opener, _target, _last;
        int _gap, _answerLeft, _turn, _rest;
        bool _landed;                        // the blow that has the turn has struck Kage
        bool _pincerFinish;
        internal bool Coordinated { get; private set; }

        /// <summary>The engaged foes, in the order they took their places.</summary>
        public IReadOnlyList<Fighter> Engaged => _engaged;

        public int MaxAttackers => Mathf.Max(0, Tuning.Get<EngagementTuning>().maxAttackers);

        /// <summary>True for a fighter whose attacks the manager limits: a foe (any team but Kage's).</summary>
        public static bool Limits(Fighter f) => f != null && f.team != 0;

        public bool IsEngaged(Fighter f) => _engaged.Contains(f);

        /// <summary>True when <paramref name="f"/> may attack this frame: Kage's side always, a foe only when engaged.</summary>
        public bool MayAttack(Fighter f)
        {
            if (!Limits(f)) return true;
            if (!IsEngaged(f) || WaitsForTheKill(f)) return false;
            if (!Coordinated) return true;
            if (_answer != null && f != _answer && IsEngaged(_answer) && _answer.input is AIInputSource { passive: false } && CanAnswer(_answer)) return false;
            if (_token == null && _rest > 0) return false;
            return _token == null ? !LeavesTheTurn(f) : _token == f;
        }

        /// <summary>The breath this road leaves Kage between the blows of a group (<see cref="EngagementTuning.breaths"/>), set by the road (<see cref="StretchSession"/>); null anywhere else, and then nothing of it runs.</summary>
        internal EngagementTuning.Breath Breath { private get; set; }

        /// <summary>
        /// The pause between two of their blows (<see cref="Breath"/>), and <paramref name="f"/> stands in it as everybody does. It is Kage's: who has no turn stops his blows for
        /// nothing at any other time, and behind five guards the pause was worth nothing to him.
        /// </summary>
        internal bool Rests(Fighter f) => Coordinated && _token == null && _rest > 0 && Limits(f);

        /// <summary>What a blow of <paramref name="f"/> costs just now: 1 but for a foe on a road that has a breath (<see cref="EngagementTuning.Breath.always"/>, and <see cref="EngagementTuning.Breath.damage"/> in company).</summary>
        internal float GroupDamage(Fighter f) => Breath == null || !Limits(f) ? 1f : (f.IsEcho ? 1f : Breath.always) * (Coordinated ? Breath.damage : 1f);

        int _sinceBystander = 9999;          // frames since a foe last began a blow at a Kage in a chained execution

        /// <summary>
        /// Kage is killing somebody else in a chain, and <paramref name="f"/> may not start a blow at him now: another's is on its way, the last was a moment
        /// ago, or his would land in the kill itself, where nothing touches Kage and no guard is raised. What he has begun he ends.
        /// </summary>
        bool WaitsForTheKill(Fighter f)
        {
            var kage = f.opponent;
            if (kage == null || !kage.InChain || f.InAttackMove) return false;
            var t = Tuning.Get<ChainExecutionTuning>();
            if (!t.paceBystanders) return false;
            if (_sinceBystander < t.bystanderGap || !kage.ExecutionLetsIn) return true;
            foreach (var other in kage.Targets)
                if (other != f && !other.Pinned && other.InAttackMove && other.moveFrame <= Fighter.LastActiveFrame(other.move)) return true;
            return false;
        }

        /// <summary>
        /// He could use his answer: on his feet, his own master and near enough. Until 2026-12-29 the others stood still for the whole of it (<see cref="EngagementTuning.answerFrames"/>)
        /// while he reeled, and a Kage who went on hitting him silenced all of them.
        /// </summary>
        static bool CanAnswer(Fighter f) => GetsAt(f) && f.Grounded && f.state is not (FState.Hitstun or FState.Launched or FState.Down or FState.Thrown or FState.KO) &&
            Distance(f) <= Tuning.Get<EngagementTuning>().turnReach;

        /// <summary>The rules for turns and places hold among foes who press on (AIInputSource.Pressure.cs), on the roads of both acts, and not for a foe driven some other way.</summary>
        static bool Shares(Fighter f) => f != null && f.input is AIInputSource { passive: false, PressesOn: true };
        /// <summary>
        /// The Chainthrower is one too, though he has no armour: until 2026-12-29 he counted as a footman, and beside two mini-bosses, who yield only
        /// to another, he watched the whole fight.
        /// </summary>
        static bool MiniBoss(Fighter f) => Shares(f) && Finishers.TierOf(f) == FinisherTier.MiniBoss;

        /// <summary>
        /// <paramref name="f"/> struck last, and a partner beside Kage is free to go now (<see cref="EngagementTuning.turnFrames"/>). Or that partner has not struck for
        /// <see cref="EngagementTuning.owedAfter"/> frames and longer than he: then the turn is kept for him a while more (<see cref="EngagementTuning.owedFrames"/>), whoever struck last. A
        /// mini-boss yields only to another. One who throws, or strikes with a chain, is near enough from where he does it.
        /// </summary>
        bool LeavesTheTurn(Fighter f)
        {
            if (!Shares(f)) return false;
            var t = Tuning.Get<EngagementTuning>();
            bool next = f == _last && _turn > 0;
            if (!next && _idle >= t.owedFrames) return false;
            foreach (var partner in _engaged)
                if (partner != f && (MiniBoss(partner) || !MiniBoss(f)) && !partner.Busy && partner.Grounded && partner.opponent == f.opponent &&
                    Distance(partner) <= (KeepsOff(partner) ? t.rangedReach : t.turnReach) && Shares(partner) &&
                    (next || (Since(partner) >= t.owedAfter && Since(partner) > Since(f)))) return true;
            return false;
        }

        static bool KeepsOff(Fighter f) => f.input is AIInputSource { profile: { ranged: true } };

        readonly Dictionary<Fighter, int> _since = new();     // frames since each of those who share last began a blow, with a place or without
        int _idle;                                            // frames nobody has had the turn
        int Since(Fighter f) => _since.TryGetValue(f, out int n) ? n : 0;

        internal bool TryAttack(Fighter fighter)
        {
            if (Crossing(fighter)) return true; // Scissors already spent one turn for the two X presses.
            if (!MayAttack(fighter)) return false;
            if (Limits(fighter) && fighter.opponent != null && fighter.opponent.InChain && !fighter.InAttackMove) _sinceBystander = 0;
            if (!Coordinated || !Limits(fighter)) return true;
            _token = fighter;
            _since[fighter] = 0;
            _idle = 0;
            _gap = Tuning.Get<EngagementTuning>().attackGapFrames;
            _pincerFinish = fighter == _answer && _opener != null;
            if (fighter == _answer) ClearAnswer();
            return true;
        }

        internal bool ShouldAnswer(Fighter fighter) => fighter == _answer && MayAttack(fighter);

        void ClearAnswer()
        {
            _answer = _opener = _target = null;
            _answerLeft = 0;
        }

        internal void ResetCoordination()
        {
            Coordinated = _pincerFinish = false;
            _token = _last = null;
            _gap = _turn = _idle = _rest = 0;
            _landed = false;
            _here.Clear();
            _since.Clear();
            ClearAnswer();
        }

        static bool Opposite(Fighter first, Fighter second, Fighter target) =>
            (first.Pos.x - target.Pos.x) * (second.Pos.x - target.Pos.x) < 0f;

        internal void Contact(Fighter source, Fighter target, HitResult result)
        {
            if (!Coordinated || source == null) return;
            var tuning = Tuning.Get<EngagementTuning>();
            if (Limits(target))
            {
                if (result != HitResult.Hit || Limits(source)) return;
                if (_opener != null && (_opener == target || _answer == target)) ClearAnswer();
                if (!Placed(target) || IsEngaged(target)) return;
                _answer = target;
                _target = source;
                _opener = null;
                _answerLeft = tuning.answerFrames;
                return;
            }
            if (!IsEngaged(source)) return;
            _landed |= result == HitResult.Hit;
            if (result is HitResult.Hit or HitResult.Blocked)
            {
                _token = source;
                _gap = tuning.attackGapFrames;
            }
            if (source == _opener && result != HitResult.Blocked) ClearAnswer();
            if (result != HitResult.Blocked || _answer != null || _pincerFinish || source.opponent != target) return;
            foreach (var partner in _engaged)
            {
                if (partner == source || partner.opponent != target || partner.CommittedToAttack ||
                    partner.input is not AIInputSource { passive: false } || !Opposite(source, partner, target)) continue;
                _opener = source;
                _answer = partner;
                _target = target;
                _answerLeft = tuning.pincerFrames;
                break;
            }
        }

        static bool GroupFight(List<Fighter> fighters)
        {
            if (fighters.Count <= 2) return false;
            int foes = 0;
            foreach (var fighter in fighters)
            {
                if (!InFight(fighter) && !(fighter != null && fighter.HeldForChain)) continue;
                if (fighter.input is AIInputSource { LegacyReplay: true }) return false;
                if (Limits(fighter)) foes++;
            }
            return foes > 1;
        }

        static bool Outstanding(Fighter owner)
        {
            if (owner.PendingBlow) return true;
            foreach (var shot in owner.ctx.Projectiles)
                if (shot != null && shot.Owner == owner && shot.Alive) return true;
            foreach (var hazard in owner.ctx.Hazards)
                // a fire that already lies there burning is no blow of his any more: the others need not wait until it is out (the Lamp Caster's)
                if (hazard != null && hazard.Owner == owner && hazard.Alive && !(hazard.Def.noHit && hazard.Struck)) return true;
            return false;
        }

        bool AnswerValid(List<Fighter> fighters)
        {
            if (!fighters.Contains(_answer) || !Placed(_answer) || _answer.opponent != _target ||
                _target == null || _target.state == FState.KO) return false;
            return _opener == null || (IsEngaged(_opener) && IsEngaged(_answer) && _opener.opponent == _target &&
                                       Opposite(_opener, _answer, _target));
        }

        void Advance(List<Fighter> fighters)
        {
            var tuning = Tuning.Get<EngagementTuning>();
            if (!tuning.groupCoordination || !GroupFight(fighters))
            {
                if (Coordinated) ResetCoordination();
                return;
            }
            Coordinated = true;
            if (_answer != null && (--_answerLeft < 0 || !AnswerValid(fighters))) ClearAnswer();
            if (_token == null)
                foreach (var fighter in _engaged)
                    if (fighter.PendingBlow) { _token = fighter; break; }
            if (_token == null) { _idle++; if (_turn > 0) _turn--; if (_rest > 0) _rest--; return; }
            _idle = 0;
            if (_gap > 0) _gap--;
            if (_gap <= 0 && (!InFight(_token) || !fighters.Contains(_token) || !Outstanding(_token)))
            {
                _last = _token;
                _turn = tuning.turnFrames;
                _rest = Breath == null ? 0 : _landed ? Breath.hitRest : Breath.rest;
                _landed = false;
                _token = null;
                _pincerFinish = false;
            }
        }

        /// <summary>The foes waiting their turn: in the fight, not engaged.</summary>
        public void Waiting(List<Fighter> fighters, List<Fighter> into)
        {
            into.Clear();
            foreach (var f in fighters) if (Limits(f) && InFight(f) && !_engaged.Contains(f)) into.Add(f);
        }

        /// <summary>The fight loop, each frame: applies the three rules above to <paramref name="fighters"/> (tick order).</summary>
        public void Update(List<Fighter> fighters)
        {
            TakePlaces(fighters);
            ArrangeTwins();
        }

        void TakePlaces(List<Fighter> fighters)
        {
            if (_sinceBystander < 9999) _sinceBystander++;
            for (int i = _engaged.Count - 1; i >= 0; i--)
                if (!Placed(_engaged[i]) || !fighters.Contains(_engaged[i])) _engaged.RemoveAt(i);

            int max = MaxAttackers;
            while (_engaged.Count > max) _engaged.RemoveAt(_engaged.Count - 1);
            Advance(fighters);
            if (Coordinated)
                foreach (var f in fighters)
                    if (Limits(f) && InFight(f) && Shares(f)) _since[f] = Since(f) + 1;
            while (_engaged.Count < max)
            {
                var w = _answer != null && !IsEngaged(_answer) ? _answer : NearestWaiting(fighters);
                if (w == null) break;
                _engaged.Add(w);
            }

            bool promote = _answer != null && !IsEngaged(_answer);
            var near = promote ? _answer : NearestWaiting(fighters);
            if (near == null || _engaged.Count == 0) return;
            int far = -1;
            float farDist = float.MinValue;
            for (int i = 0; i < _engaged.Count; i++)
            {
                var e = _engaged[i];
                if (e.CommittedToAttack || e == _answer || e == _opener || (Coordinated && e.PendingBlow)) continue;
                if (!promote && HasYetToStrike(e)) continue;
                float d = Rank(e);
                if (d > farDist) { farDist = d; far = i; }
            }
            if (far >= 0 && (promote || farDist - Rank(near) > Tuning.Get<EngagementTuning>().swapMargin)) _engaged[far] = near;
            Rotate(fighters);
        }

        readonly Dictionary<Fighter, int> _here = new();      // frames he has had his place, or, below zero, waited for one

        /// <summary>
        /// He has not begun a blow since he got his place, and has not had it for long: it is still his. A place used to go round by the clock alone, and to whoever
        /// stood nearer, so a slow foe or one who throws from three metres off often lost his before he had struck. One who was knocked far away has no claim.
        /// </summary>
        bool HasYetToStrike(Fighter f) => Coordinated && Shares(f) && _here.TryGetValue(f, out int n) && n > 0 && n < Tuning.Get<EngagementTuning>().strikeFrames &&
            Since(f) >= n && Distance(f) <= Tuning.Get<EngagementTuning>().claimReach;

        /// <summary>
        /// Everyone gets his turn: who has waited <see cref="EngagementTuning.waitLimit"/> frames, and of those the one who has not struck for the longest, takes the place of a foe who
        /// has struck since he got his, unless that one is in the middle of something. One who has not gives it up only when he has had it for
        /// <see cref="EngagementTuning.strikeFrames"/>. A mini-boss is served first, and gives his up only to another.
        /// </summary>
        void Rotate(List<Fighter> fighters)
        {
            var t = Tuning.Get<EngagementTuning>();
            if (!Coordinated || t.waitLimit <= 0) { _here.Clear(); return; }
            Fighter waits = null, had = null;
            int longest = int.MinValue, most = t.placeFrames;
            foreach (var f in fighters)
            {
                if (!Limits(f) || !Placed(f) || !Shares(f)) continue;
                _here.TryGetValue(f, out int n);
                n = IsEngaged(f) ? Mathf.Max(n, 0) + 1 : Mathf.Min(n, 0) - 1;
                _here[f] = n;
                int claim = Since(f) + (MiniBoss(f) ? 10000 : 0);
                if (n <= -t.waitLimit && claim > longest) { longest = claim; waits = f; }
            }
            if (waits == null) return;
            foreach (var f in _engaged)
                if (_here.TryGetValue(f, out int n) && n >= most && (MiniBoss(waits) || !MiniBoss(f)) && f != _answer && f != _opener && !f.CommittedToAttack && !f.PendingBlow && !HasYetToStrike(f)) { most = n; had = f; }
            if (had != null) _engaged[_engaged.IndexOf(had)] = waits;
        }

        Fighter NearestWaiting(List<Fighter> fighters)
        {
            Fighter best = null;
            float bestDist = float.MaxValue;
            foreach (var f in fighters)
            {
                if (!Limits(f) || !Placed(f) || _engaged.Contains(f)) continue;
                float d = Rank(f);
                if (d < bestDist) { bestDist = d; best = f; }
            }
            return best;
        }

        /// <summary>Taking part: built, active, not knocked out nor held by a chained execution, with a target.</summary>
        static bool InFight(Fighter f) => f != null && f.isActiveAndEnabled && f.rb != null && f.state != FState.KO && f.opponent != null && !f.HeldForChain;

        /// <summary>
        /// From the floor he is on he can get at his target. In an arena with ledges one who can't neither holds a place nor waits for one (SAN-340); what he has begun he
        /// ends. Always true on a stage without ledges.
        /// </summary>
        static bool GetsAt(Fighter f) => f.input is not AIInputSource { CutOff: true } || f.CommittedToAttack;

        /// <summary>In the fight, and a place would be of use to him.</summary>
        static bool Placed(Fighter f) => InFight(f) && GetsAt(f);

        /// <summary>His distance as places are given out: a mini-boss counts nearer than he is (<see cref="EngagementTuning.miniBossLead"/>).</summary>
        static float Rank(Fighter f) => Distance(f) - (MiniBoss(f) ? Tuning.Get<EngagementTuning>().miniBossLead : 0f);

        /// <summary>Horizontal distance from a foe to its target.</summary>
        public static float Distance(Fighter f) => Mathf.Abs(f.opponent.Pos.x - f.Pos.x);
    }
}
