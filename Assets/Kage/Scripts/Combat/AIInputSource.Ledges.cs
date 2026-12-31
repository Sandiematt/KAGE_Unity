using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Up and down (SAN-340, docs/foes-on-ledges.md). The shared AI knows left, right and distance. In an arena with ledges this file decides for it as long as Kage is on
    /// another floor: the way to him, a blow that reaches him from there, or where to wait. On one floor with him the shared AI fights as anywhere, and two things are
    /// looked after behind it: he doesn't walk or slide off his ledge, and he doesn't swing at a Kage he can't touch.
    /// <para>
    /// <b>The hard rule.</b> Without <see cref="FightContext.Floors"/> none of it runs. <see cref="Poll"/> then is one test for null and the decision as it always was. The rolls here
    /// are on a stream of their own ("ledges/&lt;FighterId&gt;"), so they shift nobody else's either.
    /// </para>
    /// </summary>
    public partial class AIInputSource
    {
        /// <summary>What he does about a Kage above him (<see cref="CharacterDef.ledgeWay"/>).</summary>
        public LedgeWay ledgeWay;

        /// <summary>He can't get at his target from the floor he is on, so he holds no place in the fight (<see cref="EngagementManager"/>). Always false on a stage without ledges.</summary>
        public bool CutOff { get; private set; }

        LedgeTuning L => Tuning.Get<LedgeTuning>();
        FightRandom _ledgeRng;

        int _now;                               // his own count of polls
        Fighter _watched;
        ArenaFloors.Ledge _his, _stoodOn;       // the floor he takes Kage to be on; the ledge he himself stood on last
        int _news;                              // frames Kage has been on another one
        bool _otherFloor, _acrossFloors, _comesUp;   // on another floor than Kage; this file has the say; he stays below, but goes up now
        int _shutOut;                           // frames nobody has been able to get at Kage
        bool _wasClimbing;
        int _falls, _restUntil, _sameFloor;

        ArenaWays.Step _way;                   // the step he is on, the pair of floors it was chosen for, where it begins, and for how long he has tried
        ArenaFloors.Ledge _wayFrom, _wayTo, _airTo;
        float _wayAt;
        int _wayFor, _crouched;
        bool _secondJump;

        int _coverLeft, _coverAsked = -1, _knockAt, _paceUntil, _paceDir, _passUntil, _passDir, _walked;
        bool _coverLow, _metFall, _meetsFall;

        /// <summary>The floor above that he is on his way to, or null.</summary>
        ArenaFloors.Ledge _headsFor;

        static readonly Btn[] Buttons = { Btn.S, Btn.K, Btn.P };

        static float TopOf(ArenaFloors.Ledge l) => l?.Top ?? 0f;

        // ---------------------------------------------------------------- every frame

        /// <summary>First thing in his frame, whatever state he is in: which floor Kage is on, whether he can be got at from here, and what became of his last way up.</summary>
        void WatchLevels(Fighter self)
        {
            _now++;
            _ledgeRng ??= StyleStream(self, "ledges/");
            self.walksHisWay = self.wantsThing = self.perches = false;
            if (self.state != FState.Climb) self.climbs = false;        // only while he reaches for one, or a stray jump would hang him on it
            var opp = self.opponent;
            if (opp == null || !EngagementManager.Limits(self)) { CutOff = _otherFloor = false; return; }

            var seen = opp.Climbing is { } c ? (opp.Pos.y - c.Foot > .8f ? c.Onto : opp.FloorLedge) : opp.Grounded ? opp.FloorLedge : _his;
            if (_watched != opp) (_watched, _his, _news) = (opp, seen, 0);
            else if (seen == _his) _news = 0;
            else if (++_news >= Mathf.RoundToInt(Mathf.Lerp(L.noticeEasy, L.noticeHard, Mathf.Clamp01(Level))) || (self.Grounded && opp.Grounded && seen == self.FloorLedge)) (_his, _news) = (seen, 0);

            Tumbles(self);
            WatchHunt(self, opp);
            _otherFloor = self.state == FState.Climb || self.FloorLedge != _his;
            if (!_otherFloor)
            {
                CutOff = _comesUp = false;
                _headsFor = null;
                _shutOut = 0;
                if (++_sameFloor > 240) _falls = 0;
                return;
            }
            _sameFloor = 0;
            CutOff = !ComesDown(self, opp) && !(Mathf.Abs(opp.Pos.x - self.Pos.x) <= 3f && self.state != FState.Climb && KnockFrom(self, opp, out _, out _)) && !HasToThrow(self) && !CanBreak(self, opp);
            bool somebody = !CutOff;
            if (!somebody)
                foreach (var f in self.ctx.Fighters)
                    if (f != null && f != self && f.team == self.team && f.isActiveAndEnabled && f.state != FState.KO && f.input is AIInputSource { CutOff: false }) { somebody = true; break; }
            if (_hunting) CutOff = false;                           // he is on his way down to him
            _shutOut = somebody ? 0 : _shutOut + 1;
        }

        /// <summary>Kage is in the air over his floor, whatever ledge he comes from.</summary>
        static bool ComesDown(Fighter self, Fighter opp) => !opp.Grounded && opp.state is FState.Air or FState.Attack or FState.Dash && opp.FloorLedge == self.FloorLedge;

        /// <summary>He was struck off a climb, or off the ledge Kage is still on: he doesn't come straight back for the next one.</summary>
        void Tumbles(Fighter self)
        {
            bool climbing = self.state == FState.Climb;
            if (_wasClimbing && self.state is FState.Hitstun or FState.Launched or FState.Down) Rests();
            _wasClimbing = climbing;
            if (!self.Grounded) return;
            if (_stoodOn != null && _stoodOn == _his && self.Floor < _stoodOn.Top - .1f) Rests();
            _stoodOn = self.FloorLedge;
        }

        void Rests()
        {
            _falls = Mathf.Min(_falls + 1, 3);
            _restUntil = _now + _falls * L.restAfterFall;
            _way = null;
            _headsFor = _airTo = _huntUp = null;
        }

        // ---------------------------------------------------------------- Kage on another floor

        /// <summary>True when this frame was decided here. He is on his feet, on a climb, in the air or in a move of his own: who reels or lies has been dealt with before.</summary>
        bool AcrossFloors(Fighter self, Fighter opp, bool waiting, ref FrameInput o)
        {
            if (self.ctx?.Floors == null || passive || !EngagementManager.Limits(self)) return false;
            bool air = self.state == FState.Air, ownHop = air && _airTo == null && (_plan.Count > 0 || _curLeft > 0 || _pattern != null);
            if (!_otherFloor && (!air || ownHop))
            {
                if (!_acrossFloors) return false;
                _acrossFloors = false;
                _way = null;
                _airTo = null;
                _coverLeft = _think = 0;
                return false;
            }
            TakesOver();
            _why = "another floor";
            if (self.state == FState.Climb) { OnTheClimb(self, ref o); return true; }
            if (air) { InTheAir(self, opp, waiting, ref o); return true; }
            _airTo = null;
            _deckHop = false;
            if (Covers(self, opp, ref o) || self.Busy || !self.Grounded) return true;
            if (!waiting && MeetsHim(self, opp, ref o)) return true;
            if (TopOf(_his) < self.Floor - .1f) { TakesTheWay(self, opp, climbs: ClimbsToo, ref o); return true; }

            // whoever stays below, or finds nothing to jump to, comes up all the same when nobody gets at Kage for long (LedgeTuning.comesUpAfter)
            if (!ClimbsToo && L.comesUpAfter > 0 && _shutOut >= L.comesUpAfter) _comesUp = true;
            bool level = TopOf(_his) < self.Floor + .5f;            // no higher than a step: across to him is a way for anybody
            bool goes = _comesUp || level || ClimbsToo || ledgeWay == LedgeWay.Leaps;
            if (goes && _now >= _restUntil && RoomAbove(self) && TakesTheWay(self, opp, climbs: _comesUp || ClimbsToo, ref o)) return true;
            _headsFor = null;
            StaysBelow(self, opp, waiting, ref o);
            return true;
        }

        /// <summary>This file has the say from here on: what the shared AI had in mind is off.</summary>
        void TakesOver()
        {
            if (_acrossFloors) return;
            _acrossFloors = true;
            DropGuard();
            DropPattern();
            DropChain();
            _plan.Clear();
            _curLeft = _comboLeft = _coverLeft = 0;
            _walked = _crouched = 0;
        }

        /// <summary>He takes hold of a climb after Kage.</summary>
        bool ClimbsToo => ledgeWay is LedgeWay.Climbs or LedgeWay.Hunts;

        /// <summary>No more go up to Kage than may strike at him. The others wait where he would come down.</summary>
        bool RoomAbove(Fighter self)
        {
            if (_headsFor == _his && _his != null) return true;
            int there = 0;
            foreach (var f in self.ctx.Fighters)
                if (f != null && f != self && f.team == self.team && f.isActiveAndEnabled && f.state != FState.KO &&
                    (f.FloorLedge == _his || f.input is AIInputSource { _headsFor: { } to } && to == _his)) there++;
            return there < Mathf.Max(1, self.ctx.Engagement.MaxAttackers);
        }

        // ---------------------------------------------------------------- the way

        /// <summary>One frame of the way to Kage's floor. False when nothing leads there, or he has just given it up.</summary>
        bool TakesTheWay(Fighter self, Fighter opp, bool climbs, ref FrameInput o)
        {
            float x = self.Pos.x, kage = opp.Pos.x;
            ArenaFloors.Ledge mine = self.FloorLedge, goal = _huntUp ?? _his;         // over his head, or to him
            if (_way == null || _wayFrom != mine || _wayTo != goal || _way.To is { Out: true } || (_way.Climb != null && !climbs))
            {
                var ways = self.ctx.Floors.Ways;
                _way = ways.Next(mine, goal, x, kage, climbs);
                if (_way == null && TopOf(goal) < self.Floor - .1f) _way = ways.Next(mine, null, x, kage, climbs);      // no way to that one: off this one, at least
                (_wayFrom, _wayTo, _wayFor, _crouched) = (mine, goal, 0, 0);
                if (_way == null) return false;
                _wayAt = BeginsAt(_way, goal, x, kage);
            }
            if (++_wayFor > L.wayLimit) { Rests(); return false; }
            _headsFor = TopOf(goal) > self.Floor + .1f ? goal : null;
            _why = "goes to his floor";
            self.walksHisWay = true;
            if (_crouched == 0 && !WalksTo(self, _wayAt, _way.Kind == ArenaWays.Kind.Climb ? .25f : .15f, ref o)) return true;
            switch (_way.Kind)
            {
                case ArenaWays.Kind.Climb:
                    if (ClimbTaken(self, _way.Climb)) break;
                    self.climbs = true;
                    o.dy = 1;
                    break;
                case ArenaWays.Kind.Drop:
                    // a short crouch, which is the sign of it, and then the press
                    o.dy = -1;
                    if (++_crouched < 7) break;
                    o.jump = true;
                    _way = null;
                    _crouched = 0;
                    break;
                default:
                    if (Mathf.Abs(self.LogicVelocity.x) > .7f) break;
                    o.jump = true;
                    if (_way.Kind == ArenaWays.Kind.Leap) o.dx = _way.Side;
                    _airTo = _way.To;
                    _secondJump = false;
                    break;
            }
            return true;
        }

        /// <summary>Not right under Kage's feet, nor onto his head: a little to his own side of him, where the step can be begun there.</summary>
        static float BeginsAt(ArenaWays.Step step, ArenaFloors.Ledge his, float x, float kage)
        {
            float at = step.Begin(x), side = x >= kage ? 1f : -1f;
            if (step.Kind == ArenaWays.Kind.Drop && step.To == his) return step.Begin(kage + side * 1.1f);
            if (step.Kind != ArenaWays.Kind.Jump || Mathf.Abs(at - kage) >= 1f) return at;
            float near = step.Begin(kage + side), far = step.Begin(kage - side);
            return Mathf.Abs(near - kage) >= Mathf.Abs(far - kage) - .3f ? near : far;
        }

        /// <summary>Another one is still on the lower part of it.</summary>
        static bool ClimbTaken(Fighter self, ArenaFloors.Climb climb)
        {
            foreach (var f in self.ctx.Fighters) if (f != null && f != self && f.Climbing == climb && f.Pos.y - self.Pos.y < 1.4f) return true;
            return false;
        }

        /// <summary>Walks or runs to <paramref name="x"/> and stops there, without running past it and back. True when he is there.</summary>
        static bool WalksTo(Fighter self, float x, float near, ref FrameInput o)
        {
            float to = x - self.Pos.x, side = Mathf.Sign(to), speed = self.LogicVelocity.x * side;
            if (Mathf.Abs(to) <= near) return true;
            if (speed <= 1.9f || Mathf.Abs(to) > speed * speed / 28f + .05f) o.dx = (int)side;
            return false;
        }

        void OnTheClimb(Fighter self, ref FrameInput o)
        {
            if (self.Climbing is not { } c) return;
            self.climbs = true;
            // Kage has come down again, and he is not far up yet: he lets go. A jump pressed without Up is that.
            if (TopOf(_his) < c.Top - .3f && self.Pos.y - self.Floor < 1.4f) o.jump = true;
            else o.dy = 1;
        }

        /// <summary>On a jump up or across: over the ledge, with the second jump where the first has spent itself. On the way down a blow, when it touches.</summary>
        void InTheAir(Fighter self, Fighter opp, bool waiting, ref FrameInput o)
        {
            float x = self.Pos.x, y = self.Pos.y, up = self.LogicVelocity.y;
            if (_airTo is { } to)
            {
                o.dx = x < to.Left + .25f ? 1 : x > to.Right - .25f ? -1 : 0;
                if (!_secondJump && up < .6f && y < to.Top + .1f) o.jump = _secondJump = true;
                if (y < to.Top) return;
            }
            if (waiting || up > 3f || opp.IsDown) return;
            if (_deckHop && up < 2f)
            {
                // under a ledge he means to break: the blow that goes highest, at the top of his jump
                _deckHop = false;
                Btn best = Btn.None;
                float high = 0f;
                foreach (var b in Buttons)
                    if (self.moves.Select(b, 0, 0, true, self) is { hits: { Count: > 0 } } m && self.HighestOf(m, out _) is var h && h > high) (best, high) = (b, h);
                Press(ref o, best);
                return;
            }
            foreach (var b in Buttons)
                if (self.moves.Select(b, 0, 0, true, self) is { hits: { Count: > 0 } } m && self.WouldTouch(m, opp)) { Press(ref o, b); return; }
        }

        // ---------------------------------------------------------------- blows from one floor to another

        /// <summary>A blow of Kage's that would touch him across the floors: once for each he decides whether to guard it, by his guard rate and no sooner than he reacts to any other.</summary>
        bool Covers(Fighter self, Fighter opp, ref FrameInput o)
        {
            if (_coverLeft <= 0 && self.Grounded && !self.Busy && opp.InAttackMove && _coverAsked != _attackSeenAt && _polls - _attackSeenAt >= ReactionFloor && opp.WouldTouch(opp.move, self))
            {
                _coverAsked = _attackSeenAt;
                float rate = Mathf.Min(T.rateCap, (Profiled ? Rate(profile.guardRate) : .3f) + L.guardMore);
                if (_ledgeRng.Chance(rate))
                {
                    _coverLeft = opp.TicksUntil(Fighter.LastActiveFrame(opp.move)) + 6;
                    _coverLow = _window?.level == HitLevel.Low;
                }
            }
            if (_coverLeft <= 0) return false;
            _coverLeft--;
            _why = "guards a blow";
            o.guard = true;
            o.dy = _coverLow ? -1 : 0;
            return true;
        }

        /// <summary>One thing he could press, and the blow that comes of it.</summary>
        readonly struct Reply
        {
            public readonly Btn button;
            public readonly int forward, vertical, slot;
            public readonly MoveDef move;
            public Reply(Btn button, int forward, int vertical, int slot, MoveDef move) => (this.button, this.forward, this.vertical, this.slot, this.move) = (button, forward, vertical, slot, move);
        }

        readonly List<Reply> _replies = new(), _reach = new();
        int _repliesAt = -999;
        MoveSet _repliesOf;

        /// <summary>Every blow he has from where he stands, by button and by ability. Looked up anew twice a second: Shadow and cooldowns change what there is.</summary>
        List<Reply> Replies(Fighter self)
        {
            if (_repliesOf == self.moves && _now - _repliesAt < 30) return _replies;
            (_repliesOf, _repliesAt) = (self.moves, _now);
            _replies.Clear();
            foreach (var b in Buttons)
                foreach (int fwd in new[] { 0, 1, -1 })
                    foreach (int dy in new[] { 0, 1, -1 })
                        if (Blow(self, self.moves.Select(b, fwd, dy, false, self)) is { } m && !_replies.Exists(r => r.move == m)) _replies.Add(new Reply(b, fwd, dy, 0, m));
            for (int i = 0; i < self.AbilityIds.Count; i++)
                if (AbilityCatalog.Get(self.AbilityIds[i]) is { reactive: false } a && self.AbilityReady(i + 1) && Blow(self, self.AbilityMove(a.id)) is { } m) _replies.Add(new Reply(Btn.None, 0, 0, i + 1, m));
            return _replies;
        }

        static MoveDef Blow(Fighter self, MoveDef m) => m != null && m.hits.Count > 0 && !m.isThrow && !m.airborne && m.counterFrom < 0 && m.meterCost <= self.meter ? m : null;

        /// <summary>How high a foe's single jump takes his feet: less than the lowest ledge, so he comes down where he was.</summary>
        const float Hop = 1f;

        /// <summary>
        /// He has a blow that touches a Kage who stands where he stands now: from his feet, or out of a jump. <paramref name="away"/>: how far to the side of him it is
        /// struck from.
        /// </summary>
        bool KnockFrom(Fighter self, Fighter opp, out float away, out bool hop)
        {
            float up = opp.Pos.y - self.Pos.y;
            hop = false;
            away = 0f;
            if (up < .5f) return false;
            foreach (var r in Replies(self))
                if (MayUse(self, opp, r) && self.KnocksFrom(r.move, opp, up) is { } from) { away = from; return true; }
            foreach (var b in Buttons)
                if (self.moves.Select(b, 0, 0, true, self) is { hits: { Count: > 0 } } m && self.KnocksFrom(m, opp, up - Hop) is { } from) { away = from; return hop = true; }
            return false;
        }

        /// <summary>
        /// A blow that touches Kage where he will be when it lands: one who stands above him, one who hangs on a climb, or one who comes down (once for each fall, by a
        /// roll). Nobody swings at what he can't touch.
        /// </summary>
        bool MeetsHim(Fighter self, Fighter opp, ref FrameInput o)
        {
            bool falls = ComesDown(self, opp) && opp.LogicVelocity.y < 0f;
            if (!falls) _metFall = false;
            else if (!_metFall)
            {
                _metFall = true;
                _meetsFall = _ledgeRng.Chance(Mathf.Lerp(L.antiAirEasy, L.antiAirHard, Mathf.Clamp01(Level)));
            }
            if (opp.IsDown || opp.state is FState.Thrown or FState.KO || (falls ? !_meetsFall : _now < _knockAt)) return false;
            _reach.Clear();
            foreach (var r in Replies(self)) if (MayUse(self, opp, r) && self.WouldTouch(r.move, opp)) _reach.Add(r);
            if (_reach.Count == 0) return false;
            var pick = _reach[_ledgeRng.Range(0, _reach.Count)];
            _why = falls ? "meets his fall" : "strikes up";
            _meetsFall = false;
            _knockAt = _now + L.knockRest + _ledgeRng.Range(0, L.knockRestMore + 1);
            if (pick.slot > 0) { o.ability = pick.slot; return true; }
            o.dx = pick.forward * (int)self.facing;
            o.dy = pick.vertical;
            Press(ref o, pick.button);
            return true;
        }

        static bool MayUse(Fighter self, Fighter opp, Reply r) =>
            r.slot == 0 || (self.AbilityReady(r.slot) && AbilityCatalog.Get(self.AbilityIds[r.slot - 1]) is { } a && (a.when == null || a.when(self, opp)));

        // ---------------------------------------------------------------- below

        /// <summary>
        /// Kage is above and he doesn't go up, or not now. With a blow that reaches he goes to where it does and strikes. Else he keeps out of Kage's way, a step or two to
        /// the side, and never stands still for long. He follows only when Kage has left the band he waits in, so he doesn't run to and fro under him.
        /// </summary>
        void StaysBelow(Fighter self, Fighter opp, bool waiting, ref FrameInput o)
        {
            if (ledgeWay == LedgeWay.Throws && ThrowsUp(self, opp, waiting, ref o)) return;
            if (ledgeWay == LedgeWay.Breaks && BreaksDeck(self, opp, waiting, ref o)) return;
            float x = self.Pos.x, kage = opp.Pos.x, dist = Mathf.Abs(kage - x), side = x >= kage ? 1f : -1f;
            if (!CutOff && !waiting && opp.Grounded && _now >= _knockAt - 30 && KnockFrom(self, opp, out float away, out bool hop))
            {
                _why = "comes under him";
                float at = kage + side * away;
                if (at < self.ctx.Bounds.Left + .2f || at > self.ctx.Bounds.Right - .2f) at = kage - side * away;       // no room on this side of him
                if (!WalksTo(self, at, .12f, ref o) || !hop || _now < _knockAt) return;
                o.jump = true;
                _knockAt = _now + L.knockRest + _ledgeRng.Range(0, L.knockRestMore + 1);
                return;
            }

            _why = "waits below";
            float near = ledgeWay == LedgeWay.Throws ? L.throwerNear : L.waitNear, far = near + L.waitBand;
            int toKage = side > 0f ? -1 : 1;
            bool wall = WallBehind(self, opp);
            if (wall && dist < near && _now >= _passUntil) (_passUntil, _passDir) = (_now + 150, toKage);       // a wall behind him: he goes out under Kage, all the way
            if (_now < _passUntil && !(toKage != _passDir && dist >= near)) { o.dx = _passDir; return; }
            _passUntil = 0;
            if (_now >= _paceUntil || (dist < near && _paceDir != -toKage && !wall) || (dist > far && _paceDir != toKage))
            {
                bool still = _paceDir != 0 && dist >= near && dist <= far;
                _paceDir = dist < near && !wall ? -toKage : dist > far ? toKage : still ? 0 : _ledgeRng.Chance(.5f) && !wall ? -toKage : toKage;
                _paceUntil = _now + (_paceDir == 0 ? _ledgeRng.Range(12, 31) : _ledgeRng.Range(14, 27));
            }
            if ((_paceDir == toKage && dist < near + .2f) || (_paceDir == -toKage && dist > far - .2f && !wall)) return;
            // he walks: held longer than this the way forward becomes a run, which is for one who has been left far behind
            _walked = _paceDir == 0 ? 0 : _walked + 1;
            if (_walked % 22 != 21 || dist > far + 2f) o.dx = _paceDir;
        }

        // ---------------------------------------------------------------- behind the shared AI

        /// <summary>What the shared AI has decided, on a road with ledges: no blow at a Kage who is too high or too low for it, and no step, slide or dash off the end of the ledge he fights on.</summary>
        void MindsTheLevels(Fighter self, ref FrameInput o)
        {
            var opp = self.opponent;
            if (opp == null || passive || !EngagementManager.Limits(self) || self.state == FState.Climb) return;
            if (_atTheDeck) { _atTheDeck = false; return; }         // that blow is for the ledge
            bool strikes = (o.p || o.k || o.s || o.ability > 0) && self.Thing == null && !self.wantsThing;       // with a thing in his hands, or beside one, a press is no blow
            var blow = !strikes || self.IsAttacking || !self.Grounded ? null
                : o.ability > 0 ? self.AbilityMove(o.ability <= self.AbilityIds.Count ? self.AbilityIds[o.ability - 1] : null)
                : self.moves.Select(o.p ? Btn.P : o.k ? Btn.K : Btn.S, o.dx * (int)self.facing, o.dy, false, self);
            if (blow != null && blow.hits.Count > 0 && !blow.isThrow && !blow.HasProjectile && !blow.vaultOnto && blow.hazard == null && blow.counterFrom < 0 &&
                Mathf.Abs(opp.Pos.y - self.Pos.y) > .5f && !self.WouldTouch(blow, opp)) { HoldsBack(ref o); return; }

            if (_acrossFloors || self.FloorLedge is not { } l || !self.Grounded) return;
            float x = self.Pos.x;
            float Room(float way) => way > 0f ? l.Right - x : x - l.Left;
            bool Between(float way) => opp.Grounded && opp.FloorLedge == l && (opp.Pos.x - x) * way > 0f;       // Kage stands there: he is no further than him
            if (o.tapLeft2 || o.tapRight2)
            {
                float way = o.tapRight2 ? 1f : -1f;
                var slide = way == self.facing ? self.moves.roll : self.moves.backflip;
                if (slide != null && Room(way) < Mathf.Abs(Fighter.Travelled(slide, slide.total)) + L.edgeRoom)
                {
                    o.tapLeft2 = o.tapRight2 = false;
                    o.guard = true;
                }
            }
            if (o.dash && Room(o.dx != 0 ? o.dx : self.facing) < 1.9f) o.dash = false;
            if (blow != null && !Between(self.facing) && Room(self.facing) < Fighter.Travelled(blow, blow.total)) { HoldsBack(ref o); return; }
            if (strikes || o.dx == 0) return;
            float speed = Mathf.Max(0f, self.LogicVelocity.x * o.dx);
            if (Room(o.dx) < L.edgeRoom + (speed > 1.9f ? speed * speed / 28f : 0f)) o.dx = 0;
        }

        static void HoldsBack(ref FrameInput o)
        {
            o.p = o.k = o.s = false;
            o.ability = o.dx = o.dy = 0;
        }
    }
}
