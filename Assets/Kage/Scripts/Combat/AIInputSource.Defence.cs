using UnityEngine;

namespace Kage
{
    /// <summary>The next threat is shared by the profile, the unprofiled AI and the Act II reader.</summary>
    public partial class AIInputSource
    {
        internal bool LegacyReplay => profile?.id == AiProfiles.LegacyId;
        bool PerWindow => !LegacyReplay && T.defendPerWindow;
        bool MoveReach => !LegacyReplay && T.useMoveReach;
        bool ReadsThrow(MoveDef m) => m.isThrow && !LegacyReplay && T.readThrows;

        // The old defensive read missed shots released on frame zero. Playback and shot selection always included them.
        internal static bool ReadsProjectile(MoveDef m, bool legacy = false) =>
            m.HasProjectile && (m.projectileFrame != 0 || (!legacy && Tuning.Get<AiTuning>().readProjectiles));

        HitWindow _window;
        Fighter _seenTarget;

        // Called once per poll, even during blockstun. The active window keeps its level until its last
        // frame has actually played. Otherwise a far-away second blow can change a low guard too early.
        void WatchWindow(Fighter opp, bool fresh)
        {
            bool perWindow = PerWindow;
            HitWindow next = null;
            foreach (var w in opp.move.hits)
            {
                // Input observes the previous tick's pose. Even a one-frame window is spent at its end.
                bool spent = perWindow ? opp.MoveTime > 0f && w.to <= opp.moveFrame : w.from < opp.moveFrame;
                if (spent) continue;
                if (next == null || w.from < next.from) next = w;
            }
            if (fresh || _seenTarget != opp)
            {
                if (perWindow || ReadsThrow(opp.move)) _decidedFor = null;
                if (perWindow) _punished = null;
            }
            else if (perWindow && next != _window) _decidedFor = null;
            _seenTarget = opp;
            _window = next;
        }

        // Return the lead in fight ticks, not the authored frame number. Fast and slow weapons
        // cross a different number of authored frames between successive input polls.
        int Lead(Fighter opp, int frame) => PerWindow ? opp.TicksUntil(frame) : frame - opp.moveFrame;

        bool NextBlow(Fighter self, Fighter opp, float dist, out int ahead, out HitLevel level)
        {
            var m = opp.move;
            if (ReadsThrow(m))
            {
                level = HitLevel.Unblockable;
                ahead = Mathf.Max(0, Lead(opp, m.grabFrame));
                return opp.opponent == self && self.CanBeThrown && !self.Has(CharacterFlags.NoGrab) &&
                       opp.moveFrame <= Mathf.Max(m.grabFrame, m.grabTo) && dist < m.grabRange;
            }

            bool shot = ReadsProjectile(m, LegacyReplay);
            if (_window == null)
            {
                ahead = Lead(opp, m.projectileFrame);
                level = m.projectile?.hit?.level ?? HitLevel.Mid;
                return shot && !LegacyReplay && T.readProjectiles && m.hits.Count == 0 &&
                       opp.moveFrame <= m.projectileFrame && dist < T.projectileReach;
            }
            ahead = Lead(opp, _window.from);
            level = _window.level;
            if (shot) return dist < T.projectileReach;
            if (MoveReach) return opp.InStrikeRange(m, _window, self, dist);
            return dist < (m.swordFront ? T.legacyBladeReach : T.legacyBodyReach);
        }

        int GuardDuration(Fighter opp, int ahead, int wait = 0)
        {
            int hold = Mathf.Max(ahead, wait) + T.guardTailFrames;
            return PerWindow ? Mathf.Max(hold, opp.TicksUntil(Fighter.LastActiveFrame(opp.move))) : hold;
        }

        void DropGuard()
        {
            _guardFrames = _parryWait = _stanceRepress = 0;
            _parryTry = ParryAttempt = _stance = false;
        }

        // ---- evasions in a row (CharacterDef.evadeLimit); nothing here runs for a fighter without a limit ----
        int _evasions, _evasionFrame;
        MoveDef _evasionMove;

        /// <summary>False once it has stepped out of <see cref="evadeLimit"/> attacks without striking since. Always true without a limit.</summary>
        public bool MayEvade => evadeLimit <= 0 || _evasions < evadeLimit;

        /// <summary>Counts the evasions as they start. A blow of its own that isn't part of one, or being hit, clears the count.</summary>
        void WatchEvasions(Fighter self)
        {
            if (evadeLimit <= 0) return;
            if (self.state is FState.Hitstun or FState.Launched or FState.Thrown or FState.Down) { _evasions = 0; _evasionMove = null; return; }
            var m = self.IsAttacking ? self.move : null;
            bool fresh = m != null && (m != _evasionMove || self.moveFrame < _evasionFrame);
            _evasionMove = m;
            _evasionFrame = self.moveFrame;
            if (!fresh || m == self.moves.getUp || m == self.moves.getUpFront) return;
            if (m.invulnFrom >= 0) _evasions++;
            else if (m.hits.Count > 0 || m.HasProjectile) _evasions = 0;
        }

        void Evade(Fighter self, Fighter opp, bool style = false)
        {
            if (!MayEvade) return;
            bool cornered = Cornered(self, opp);
            if (cornered && ReadsThrow(opp.move)) Enqueue(1, 0, 1, Btn.None, style: style);
            else Backflip(cornered, style);
        }

        void ReactUnprofiled(Fighter self, Fighter opp, float dist)
        {
            if (!opp.IsAttacking || self.IsAttacking || !self.Grounded || StyleOwnsBlow) return;
            var m = opp.move;
            bool held = _guardFrames > 0;
            bool decideOnce = PerWindow || ReadsThrow(m);
            if (decideOnce ? _decidedFor == m : held) return;
            if (!NextBlow(self, opp, dist, out int ahead, out var lvl)) return;
            if (decideOnce) _decidedFor = m;
            // Preserve the Ronin's per-frame retries and draw order.
            if (!held && R() >= Mathf.Lerp(0.18f, 0.75f, Level)) return;
            _plan.Clear(); _curLeft = 0;
            if (ReadsThrow(m))
            {
                DropGuard();
                Evade(self, opp);
                return;
            }
            _guardFrames = GuardDuration(opp, ahead);
            _guardLow = lvl == HitLevel.Low;
            _parryTry = parryRate > 0f && lvl != HitLevel.Unblockable && R() < parryRate;
            _parryWait = _parryTry ? Mathf.Max(0, ahead - Tuning.Get<ParryTuning>().windowFrames / 2) : 0;
            if (held && _parryTry)
            {
                _parryTry = ahead > 1;
                _stanceRepress = _parryTry ? Mathf.Max(1, _parryWait) : 0;
                _parryWait = 0;
            }
            if (lvl == HitLevel.Unblockable && R() < Level) { _guardFrames = 0; Backflip(Cornered(self, opp)); }
        }
    }
}
