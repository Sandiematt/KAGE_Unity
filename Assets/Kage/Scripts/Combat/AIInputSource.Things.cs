using UnityEngine;

namespace Kage
{
    /// <summary>
    /// A foe and the things of an arena (SAN-339, docs/things-to-throw.md). Who has the line <see cref="LedgeWay.Throws"/> fetches one that lies on his floor, or takes his own
    /// (<see cref="CharacterDef.ownThing"/>), and throws it up at a Kage above him. Who has <see cref="LedgeWay.Breaks"/> strikes the ledge from under him. Both are asked by
    /// <see cref="StaysBelow"/>. And every foe may guard against a thing that comes at him. The rolls are on the stream "ledges/&lt;FighterId&gt;"; nothing here runs on a road without things
    /// or ledges.
    /// </summary>
    public partial class AIInputSource
    {
        /// <summary>What he has with him to throw (<see cref="CharacterDef.ownThing"/>).</summary>
        public string ownThing;
        /// <summary>The ability he throws it with (<see cref="CharacterDef.ownThrow"/>), or null.</summary>
        public string ownThrow;

        int _throwAt, _fetching, _coversThing;
        Projectile _seenThing;

        /// <summary>He throws, and has something to throw or can get it: so he can get at Kage from below, and is given a turn (<see cref="CutOff"/>).</summary>
        bool HasToThrow(Fighter self) => ledgeWay == LedgeWay.Throws && self.state != FState.Climb && TopOf(_his) > self.Floor + .5f &&
            (CastsUp || (self.ctx.Things is { } things && (self.Thing != null || ownThing != null || things.OnHisFloor(self, L.fetches) != null)));

        /// <summary>What he throws is no thing of the arena's (the Lamp Caster's fire): he needs none about.</summary>
        bool CastsUp => ownThrow != null && ownThing == null;

        /// <summary>
        /// One frame of a foe who throws, on his feet below Kage. True while he is at it: on his way to the thing, taking it up, and throwing it so that it comes down on the ledge where
        /// Kage stands now. While it isn't his turn, or he has only just thrown, false: he keeps his distance, with it in his hands.
        /// </summary>
        bool ThrowsUp(Fighter self, Fighter opp, bool waiting, ref FrameInput o)
        {
            if (CastsUp) return LobsUp(self, opp, waiting, ref o);
            if (self.ctx.Things is not { } things) return false;
            if (ownThrow != null) return LobsUp(self, opp, waiting, ref o);
            if (self.Thing == null)
            {
                if (_now < _throwAt) return false;
                var lies = things.OnHisFloor(self, L.fetches);
                if (lies == null || _fetching > 240)
                {
                    _fetching = 0;
                    if (ownThing == null || waiting) return false;
                    things.Bring(self, ownThing);
                    _throwAt = _now + 24;               // it is seen in his hands before it flies
                    return true;
                }
                _why = "fetches a thing";
                _fetching++;
                float side = self.Pos.x >= lies.Feet.x ? 1f : -1f;
                self.walksHisWay = true;
                if (!WalksTo(self, lies.Feet.x + side * .3f, .25f, ref o) || waiting) return true;
                self.wantsThing = true;
                if (self.ThingInReach != null) { o.p = true; _throwAt = _now + 50; }
                return true;
            }
            _fetching = 0;
            if (waiting || _now < _throwAt || !opp.Grounded || opp.IsDown) return false;
            _why = "throws up";
            // the arc that comes down on him: long enough in the air that it is falling again when it gets there
            var from = new Vector2(Things.FromOverhead.x * self.facing, Things.FromOverhead.y + self.Thing.Height / 2f);
            Vector2 to = opp.Pos + Vector2.up * .9f - self.Pos - from;
            float pull = -Physics2D.gravity.y * self.Thing.Numbers.gravity, time = Mathf.Max(.75f, Mathf.Sqrt(2f * Mathf.Max(0f, to.y) / pull) * 1.25f);
            self.throwAim = new Vector2(to.x / time, to.y / time + .5f * pull * time);
            o.p = true;
            o.dy = 1;
            _throwAt = _now + L.throwRest + _ledgeRng.Range(0, L.throwRestMore + 1);
            return true;
        }

        /// <summary>The same for one with a throw of his own: the arc is the move's (<see cref="ArenaThings"/>), and it waits until it may be thrown.</summary>
        bool LobsUp(Fighter self, Fighter opp, bool waiting, ref FrameInput o)
        {
            if (waiting || _now < _throwAt || self.Busy || !opp.Grounded || opp.IsDown || Mathf.Abs(opp.Pos.x - self.Pos.x) > 7.5f) return false;
            int slot = 0;
            for (int i = 0; i < self.AbilityIds.Count; i++) if (self.AbilityIds[i] == ownThrow) slot = i + 1;
            if (!self.AbilityReady(slot)) return false;
            _why = "throws up";
            o.ability = slot;
            _throwAt = _now + L.throwRest + _ledgeRng.Range(0, L.throwRestMore + 1);
            return true;
        }

        /// <summary>A bearer knows his powder: with nothing else on his hands he walks out of the reach of a keg that lies there burning.</summary>
        void LeavesTheFire(Fighter self, ref FrameInput o)
        {
            if (passive || self.Busy || !self.Grounded || o.ability > 0 || o.guard || o.p || o.k || o.s || o.x || o.jump) return;
            float reach = Tuning.Get<ThingTuning>().burstRadius + .5f;
            foreach (var g in self.ctx.Things.All)
            {
                if (!g.Lies || !g.Burns || Mathf.Abs(g.Feet.y - self.Pos.y) > 1.6f) continue;
                float to = self.Pos.x - g.Feet.x;
                if (Mathf.Abs(to) > reach) continue;
                int away = to >= 0f ? 1 : -1;
                if (away > 0 ? self.Pos.x > self.ctx.Bounds.Right - .3f : self.Pos.x < self.ctx.Bounds.Left + .3f) continue;       // the wall is behind him
                o = new FrameInput { dx = away };
                return;
            }
        }

        /// <summary>His blow that reaches the under side of the ledge Kage stands on, from his feet or out of a jump, and how far ahead of him it does.</summary>
        bool DeckBlow(Fighter self, Fighter opp, out Reply reply, out float ahead, out bool hop)
        {
            (reply, ahead, hop) = (default, 0f, false);
            if (opp.FloorLedge is not { Out: false } ledge || ledge == self.FloorLedge) return false;
            float up = ledge.Top - ArenaFloors.Thickness - self.Floor;
            if (up < .5f) return false;
            foreach (var r in Replies(self))
                if (MayUse(self, opp, r) && self.HighestOf(r.move, out ahead) >= up) { reply = r; return true; }
            foreach (var b in Buttons)
                if (self.moves.Select(b, 0, 0, true, self) is { hits: { Count: > 0 } } m && self.HighestOf(m, out ahead) + Hop >= up) return hop = true;
            return false;
        }

        bool CanBreak(Fighter self, Fighter opp) => ledgeWay == LedgeWay.Breaks && self.state != FState.Climb && DeckBlow(self, opp, out _, out _, out _);

        /// <summary>
        /// One frame of a foe who breaks ledges, below Kage: under it he goes, and strikes it. What the blow does to it is <see cref="ArenaFloors.Tick"/>'s. False when he has no blow that
        /// reaches it: too high a ledge is safe from him, though not for ever (<see cref="LedgeTuning.comesUpAfter"/>).
        /// </summary>
        bool BreaksDeck(Fighter self, Fighter opp, bool waiting, ref FrameInput o)
        {
            if (waiting || !DeckBlow(self, opp, out var reply, out float ahead, out bool hop)) return false;
            var ledge = opp.FloorLedge;
            _why = "breaks the ledge";
            float side = self.Pos.x >= opp.Pos.x ? 1f : -1f;
            if (!WalksTo(self, Mathf.Clamp(opp.Pos.x + side * ahead, ledge.Left + .2f, ledge.Right - .2f), .2f, ref o) || _now < _knockAt) return true;
            _knockAt = _now + L.knockRest + _ledgeRng.Range(0, L.knockRestMore + 1);
            _deckHop = hop;
            _atTheDeck = !hop;
            if (hop) o.jump = true;
            else if (reply.slot > 0) o.ability = reply.slot;
            else
            {
                (o.dx, o.dy) = (reply.forward * (int)self.facing, reply.vertical);
                Press(ref o, reply.button);
            }
            return true;
        }

        bool _deckHop, _atTheDeck;

        /// <summary>
        /// A thing comes at him: once for each he decides whether to guard it, by his guard rate, and the guard goes up as it arrives. His mind reads a throw off the move, as any shot, and that
        /// guard is down again before a slow thing is there.
        /// </summary>
        void MeetsThings(Fighter self, ref FrameInput o)
        {
            if (passive || !EngagementManager.Limits(self) || self.Thing != null || !self.Grounded || (self.Busy && self.state != FState.Blockstun)) { _coversThing = 0; return; }
            _ledgeRng ??= StyleStream(self, "ledges/");
            if (_coversThing <= 0)
                foreach (var p in self.ctx.Projectiles)
                {
                    if (p == null || !p.Alive || p == _seenThing || p.Tag is not ArenaThing || p.Owner == null || p.Owner.team == self.team || p.Age < ReactionFloor) continue;
                    Vector2 to = self.Pos + Vector2.up * .8f - p.Position;
                    float toward = p.Velocity.x * Mathf.Sign(to.x), ticks = toward > .5f ? Mathf.Abs(to.x) / toward * 60f : 999f;
                    if (ticks > 14f && to.magnitude > 1.3f) continue;
                    if (Mathf.Abs(to.y) > 1.6f) continue;
                    _seenThing = p;
                    if (_ledgeRng.Chance(Mathf.Min(T.rateCap, Profiled ? Rate(profile.guardRate) + L.guardMore : .3f))) _coversThing = Mathf.CeilToInt(Mathf.Min(ticks, 14f)) + 8;
                    break;
                }
            if (_coversThing <= 0) return;
            _coversThing--;
            o = new FrameInput { guard = true };
        }
    }
}
