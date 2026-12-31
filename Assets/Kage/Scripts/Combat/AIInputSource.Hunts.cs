using UnityEngine;

namespace Kage
{
    /// <summary>
    /// A foe who fights from above (<see cref="LedgeWay.Hunts"/>, SAN-350, docs/act3-sprite-moves/order_stalker.md). Between his blows he goes up over a Kage who stands
    /// below him, by the ways every foe knows (AIInputSource.Ledges.cs), sits at the end of the ledge, throws at him if there is time, and falls on him.
    /// <para>
    /// <b>He is never out of Kage's reach for three seconds.</b> <see cref="_aloft"/> counts the frames his feet are higher than Kage can strike. At
    /// <see cref="LedgeTuning.huntAloft"/> of them he leaves, whatever he has done up there: with a blow when Kage is near enough, else through the ledge. On a climb he
    /// stops at the height of Kage's head, below that count, where any blow knocks him off.
    /// </para>
    /// Nothing here runs on a stage without ledges: there he leaps from the road (OrderStalkerMoves).
    /// </summary>
    public partial class AIInputSource
    {
        /// <summary>The ledge he goes up to over Kage's head, or null.</summary>
        ArenaFloors.Ledge _huntUp;
        /// <summary>He sits over Kage, or comes down from there: he holds his place in the fight.</summary>
        bool _hunting;
        int _aloft;                             // frames Kage has not been able to reach him
        int _huntAt = 60;                       // the next time he goes up; 0: rolled anew
        int _huntFor, _hung, _sat, _sinks;
        bool _threwDown;

        /// <summary>Knives take this long, and only when they are over in time does he throw any.</summary>
        const int KnivesTake = 62;

        void WatchHunt(Fighter self, Fighter opp)
        {
            if (ledgeWay != LedgeWay.Hunts) return;
            _hunting = _huntUp != null || Above(self, opp);
            _aloft = self.Pos.y - opp.Floor > L.huntReach ? _aloft + 1 : 0;
        }

        static bool Above(Fighter self, Fighter opp) => self.FloorLedge != null && self.state != FState.Climb && self.Floor - opp.Floor > 1f;

        /// <summary>True when this frame was decided here. A jump on the way up is <see cref="InTheAir"/>'s.</summary>
        bool HuntsHim(Fighter self, Fighter opp, bool waiting, ref FrameInput o)
        {
            if (ledgeWay != LedgeWay.Hunts || self.ctx?.Floors == null || passive || !EngagementManager.Limits(self)) return false;
            if (self.state == FState.Climb) return _huntUp != null && UpTheClimb(self, opp, waiting, ref o);
            if (self.state == FState.Air) { _sinks = 0; return false; }
            if (Above(self, opp)) return SitsOver(self, opp, waiting, ref o);

            (_sat, _sinks, _threwDown) = (0, 0, false);
            if (_huntUp == null && (waiting || !GoesUp(self, opp))) return false;
            // he turns to a blow that is on its way, and to a Kage who has gone up himself
            bool off = waiting || self.Busy || _otherFloor || _huntUp.Out || ++_huntFor > L.huntLimit || (opp.InAttackMove && Mathf.Abs(opp.Pos.x - self.Pos.x) < 2.4f);
            if (off || !self.Grounded) { if (off) EndsHunt(); return false; }
            TakesOver();
            if (!TakesTheWay(self, opp, climbs: true, ref o)) { EndsHunt(); return false; }
            _why = "goes up over him";
            return true;
        }

        void EndsHunt()
        {
            _huntUp = _headsFor = null;
            _way = null;
            _huntAt = _now + 70;
        }

        /// <summary>Whether he goes up now, and where to: the ledge over Kage's side of the road he is soonest on.</summary>
        bool GoesUp(Fighter self, Fighter opp)
        {
            if (_huntAt == 0) _huntAt = _now + L.huntRest + _ledgeRng.Range(0, L.huntRestMore + 1);
            float x = self.Pos.x, kage = opp.Pos.x;
            if (_now < _huntAt || _now < _restUntil || _otherFloor || self.Busy || !self.Grounded || _pattern != null || _guardFrames > 0 ||
                Mathf.Abs(kage - x) < 1.4f || opp.InAttackMove) return false;
            foreach (var f in self.ctx.Fighters)
                if (f != null && f != self && f.isActiveAndEnabled && f.state != FState.KO && f.input is AIInputSource { _hunting: true }) return false;        // one at a time

            float best = 9f;
            foreach (var l in self.ctx.Floors.Ledges)
            {
                float up = l.Top - self.Floor, seat = Seat(l, kage);
                if (l.Out || up < 1.2f || up > L.huntHighest || Mathf.Abs(seat - kage) > L.huntFalls - .3f || seat < self.ctx.Bounds.Left + .2f || seat > self.ctx.Bounds.Right - .2f) continue;
                if (self.ctx.Floors.Ways.Next(self.FloorLedge, l, x, kage, true) is not { } way || way.To != l) continue;
                float at = way.Begin(x), cost = Mathf.Abs(at - x) + Mathf.Abs(way.End(at) - seat) + up * .5f;
                if (cost < best) (best, _huntUp) = (cost, l);
            }
            if (_huntUp == null) { _huntAt = _now + 40; return false; }
            (_huntFor, _hung) = (0, 0);
            _way = null;
            return true;
        }

        /// <summary>Where he sits on it: at the end nearer to Kage, or right over him on a wide one.</summary>
        static float Seat(ArenaFloors.Ledge l, float kage)
        {
            float lo = Mathf.Min(l.Left + .3f, l.Middle), hi = Mathf.Max(l.Right - .3f, l.Middle), end = Mathf.Abs(kage - lo) < Mathf.Abs(kage - hi) ? lo : hi;
            return Mathf.Abs(end - kage) <= 2.4f ? end : Mathf.Clamp(kage, lo, hi);
        }

        /// <summary>Up the chain, with a halt where Kage can strike him off it.</summary>
        bool UpTheClimb(Fighter self, Fighter opp, bool waiting, ref FrameInput o)
        {
            float over = self.Pos.y - opp.Floor;
            if (_huntUp.Out || self.Climbing is not { } c || (waiting && over < 1.4f)) { EndsHunt(); return false; }
            self.climbs = true;
            if (_hung < L.huntHangs && over >= 1f && over < L.huntReach && self.Pos.y > c.Foot + .05f && Mathf.Abs(opp.Pos.x - self.Pos.x) < 3f)
            {
                _hung++;
                _why = "hangs";
                self.perches = true;
                return true;
            }
            _why = "climbs over him";
            o.dy = 1;
            return true;
        }

        /// <summary>On a ledge over Kage's floor, however he came there.</summary>
        bool SitsOver(Fighter self, Fighter opp, bool waiting, ref FrameInput o)
        {
            TakesOver();
            _huntUp = _headsFor = null;
            _way = null;
            _huntAt = 0;
            _why = "sits over him";
            bool late = _aloft >= L.huntAloft;
            if (late) _coverLeft = 0;
            else if (_sinks == 0 && Covers(self, opp, ref o)) return true;
            if (self.Busy || !self.Grounded || self.FloorLedge is not { } l) return true;

            float x = self.Pos.x, kage = opp.Pos.x, away = Mathf.Abs(kage - x);
            if (_sinks > 0 || waiting) { Sinks(ref o); return true; }
            bool there = WalksTo(self, Seat(l, kage), .15f, ref o);
            if (!there && !late) { self.walksHisWay = true; return true; }
            o.dx = 0;
            if (Mathf.Abs(self.LogicVelocity.x) < .3f) self.perches = true;
            if (!late && ++_sat < L.huntSits) return true;
            if (!late && !_threwDown && !opp.IsDown && _aloft + KnivesTake <= L.huntAloft && away is > 1.4f and < 6f && ClearDown(l, x, kage, self.Floor - opp.Floor))
            {
                _threwDown = true;
                _why = "throws down";
                Press(ref o, Btn.K);
                return true;
            }
            if (away <= L.huntFalls && !opp.IsDown) { _why = "falls on him"; Press(ref o, Btn.P); return true; }
            if (late || _aloft >= L.huntAloft - 25) Sinks(ref o);           // too far off: down through it
            return true;
        }

        /// <summary>Through the ledge under him: a short crouch, and then the press.</summary>
        void Sinks(ref FrameInput o)
        {
            _why = "drops through";
            o.dx = 0;
            o.dy = -1;
            o.jump = ++_sinks > 7;
        }

        /// <summary>From his hand to Kage's chest past the end of the ledge he sits on, and not through its boards.</summary>
        static bool ClearDown(ArenaFloors.Ledge l, float x, float kage, float height)
        {
            float at = Mathf.Lerp(x + Mathf.Sign(kage - x) * .7f, kage, Mathf.Clamp01(1f / height));
            return at < l.Left - .1f || at > l.Right + .1f;
        }
    }
}
