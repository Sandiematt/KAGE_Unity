using System.Collections.Generic;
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

        // ---- the same thing over and over (CharacterDef.oneButtonGuard); nothing here runs or rolls for a fighter without it ----
        MoveDef _lastBlow;
        (Btn button, int fwd, int dy) _lastButton, _knownButton;
        int _sameButton, _lastBlowAt, _nextMeet, _rest, _lastRest, _pause;      // ... and frames he has been free since his last blow, before his last string, and the shorter of the last two such pauses
        bool _meetsOneButton, _stopped;             // the guard up now, or last up, was raised for it; it has stopped a blow since
        readonly List<(Btn button, int fwd, int dy)> _presses = new();       // the presses his last blows came from, each soon after the one before, oldest first
        bool _oneString;
        int _stepsOut = -1;                         // the poll on which he stepped out from under a string
        int _spam, _spamIdle;                       // the account: blows thrown while he was read, less what he has done since; frames since it last changed

        /// <summary>
        /// Its opponent's last <see cref="AiTuning.oneButtonBlows"/> blows, none longer than <see cref="AiTuning.oneButtonGap"/> after the one before,
        /// all came from the same button. A string that was cut short starts the count again, but a button he is known for is read from its second blow.
        /// </summary>
        public bool ReadsOneButton => oneButtonGuard > 0f && _polls - _lastBlowAt <= T.oneButtonGap &&
            _sameButton >= (_spam > 0 && _lastButton == _knownButton ? Mathf.Min(2, T.oneButtonBlows) : T.oneButtonBlows);

        /// <summary>
        /// Its opponent has gone round one string of up to <see cref="AiTuning.stringLength"/> presses twice without a change, or has made his last few presses in
        /// the same order <see cref="AiTuning.stringTimes"/> times now within <see cref="AiTuning.stringMemory"/> blows, whatever a hit cut out in between. None
        /// longer than <see cref="AiTuning.stringGap"/> after the one before. Presses and not moves, because a string that was cut short goes on in other moves.
        /// </summary>
        public bool ReadsString => oneButtonGuard > 0f && _oneString && _polls - _lastBlowAt <= T.stringGap;

        /// <summary>He presses one button or one string over and over.</summary>
        public bool ReadsSpam => ReadsOneButton || ReadsString;

        /// <summary>
        /// How far the answer to it has gone: 0 he is not known for it; 1 the guard goes up before his next string; 2 the guard parries; 3 he is shoved out of
        /// close range (<see cref="WantsRoom"/>). It climbs with every blow he goes on with, faster on a harder stage. It outlasts a hit he takes, drops
        /// with every other blow he throws, and is forgotten while he throws none.
        /// </summary>
        public int SpamStage => _spam <= 0 ? 0 : _spam >= Sooner(T.spamShove) ? 3 : _spam >= Sooner(T.spamParry) ? 2 : 1;

        int Sooner(int blows) => Mathf.Max(1, Mathf.RoundToInt(blows / Mathf.Max(.5f, LevelScale())));

        /// <summary>Every poll: what he is known for is forgotten one blow at a time while he throws nothing.</summary>
        void FadeSpam()
        {
            if (_spam == 0 || ++_spamIdle < T.spamFade) return;
            _spamIdle = 0;
            _spam--;
        }

        /// <summary>Every poll: how long he has stood free and in his reach since his last blow. The walk back in after a shove is no pause.</summary>
        void WatchRest(Fighter opp, float dist)
        {
            if (opp.IsAttacking) return;
            if (opp.state is not (FState.Idle or FState.Walk or FState.Run or FState.Crouch)) _rest = 0;
            else if (dist <= T.spamNear + .15f) _rest++;
        }

        /// <summary>Counts a blow the opponent has just started.</summary>
        void WatchButton(Fighter opp, MoveDef m)
        {
            if (oneButtonGuard <= 0f) return;
            int since = _polls - _lastBlowAt;
            bool follows = since <= T.oneButtonGap, link = _lastBlow != null && _lastBlow.chain.ContainsValue(m);
            if (!link) { (_pause, _lastRest) = (Mathf.Min(_rest, _lastRest), _rest); if (m.hits.Count > 0) _opener = m; }
            _rest = 0;
            var button = PressOf(opp, follows ? _lastBlow : null, m);
            _sameButton = button.button == Btn.None ? 0 : follows && button == _lastButton ? _sameButton + 1 : 1;
            if (since > T.stringGap) _presses.Clear();
            _presses.Add(button);
            while (_presses.Count > T.stringMemory) _presses.RemoveAt(0);
            _oneString = TwiceRound() || TimesRound() >= T.stringTimes;
            _lastBlow = m;
            _lastButton = button;
            _lastBlowAt = _polls;
            _spamIdle = 0;
            if (ReadsSpam)
            {
                _spam = Mathf.Min(_spam + 1, 2 * T.spamShove);
                _knownButton = ReadsOneButton ? button : default;
            }
            // a press he has not made lately is a change of play
            else if (_spam > 0 && button != _knownButton && _presses.IndexOf(button) == _presses.Count - 1) _spam--;
        }

        /// <summary>His last presses are the ones just before them over again: a string of one to four, for as long as twice the longest.</summary>
        bool TwiceRound()
        {
            int longest = T.stringLength, first = _presses.Count - 2 * longest;
            if (first < 0) return false;
            for (int length = 1; length <= longest; length++)
            {
                int i = first + length;
                while (i < _presses.Count && _presses[i] == _presses[i - length]) i++;
                if (i == _presses.Count) return true;
            }
            return false;
        }

        /// <summary>How often his last few presses have come in this order, this time included.</summary>
        int TimesRound()
        {
            int length = T.stringLength, times = 0;
            for (int from = _presses.Count - length; from >= 0; from--)
            {
                int same = 0;
                while (same < length && _presses[from + same] == _presses[_presses.Count - length + same]) same++;
                if (same == length) times++;
            }
            return times;
        }

        /// <summary>
        /// The press a blow comes from, which anyone who knows the weapon can tell: the next link of the string it follows, else a string's first blow. The same
        /// button with another direction held is another press, unless it only goes on with the string.
        /// </summary>
        (Btn button, int fwd, int dy) PressOf(Fighter opp, MoveDef from, MoveDef m)
        {
            if (from != null)
                foreach (var link in from.chain)
                    if (link.Value == m) return link.Key == _lastButton.button ? _lastButton : (link.Key, 0, 0);
            foreach (var button in new[] { Btn.P, Btn.K, Btn.S })
                foreach (int fwd in new[] { 0, 1, -1 })
                    foreach (int dy in new[] { 0, -1, 1 })
                        if (opp.moves.Select(button, fwd, dy, !opp.Grounded, opp) == m) return (button, fwd, dy);
            return default;
        }

        /// <summary>
        /// Raises its guard (or takes its own stance, <see cref="FoeMoves.OneButtonAnswer"/>) before the next string of a player it has read, once 
        /// every <see cref="AiTuning.oneButtonRest"/> frames at most, or every <see cref="AiTuning.spamRest"/> once it parries them. A player it knows well is
        /// met as he comes back into reach, before he has begun. It also goes up as the foe gets up: the blow a spammer swings over a rising foe used to land on
        /// the first frame that could be hit, and put him down again for as long as he liked.
        /// </summary>
        void MeetOneButton(Fighter self, float dist)
        {
            bool rises = SpamStage > 0 && Rising(self) && self.moves is not FoeMoves { OneButtonAnswer: not null };
            if (!(ReadsSpam || SpamStage >= 2) || !Profiled || (self.Busy && !rises) || !self.Grounded || _guardFrames > 0 || _polls < _nextMeet ||
                dist > T.oneButtonReach || self.opponent.IsDown) return;
            if (self.PostureFill >= T.patternPosture)
            {
                // one more string would break his guard, and he used to stand there without one: he gets out from under it
                if (rises || Style?.StepsAside == true || !MayEvade) return;
                _nextMeet = _polls + T.oneButtonRest;
                if (R() >= oneButtonGuard) return;
                DropPattern();
                _plan.Clear();
                _curLeft = _comboLeft = 0;
                Evade(self, self.opponent, style: Style != null);
                _stepsOut = _polls;
                return;
            }
            if (!rises && Style?.StepsAside == true) { SlipAway(self, dist); return; }
            _nextMeet = _polls + (SpamStage >= 2 ? T.spamRest : T.oneButtonRest);
            _meetsOneButton = _stopped = false;
            if (R() >= oneButtonGuard) return;
            DropPattern();
            _plan.Clear();
            _curLeft = 0;
            if (self.moves is FoeMoves { OneButtonAnswer: { } answer })
            {
                _comboLeft = 0;
                Enqueue(2, answer.forward, answer.vertical, answer.button);
            }
            else
            {
                HoldStance(T.holdGuardMax);
                _nextMeet += _guardFrames;
                _meetsOneButton = true;
            }
        }

        const int StepLead = 3;                    // the frames from asking for the back step to its first
        StyleResponse _lastSlip;                    // what he was slipped with last; null: the back step

        /// <summary>
        /// The same for a style that steps aside: as he comes into reach it is gone, with the first of its own slips (<see cref="FoeStyle.Slips"/>) he wouldn't cut into, or
        /// the back step under his blow. His string opens in eight frames, faster than anybody reacts to it, so it goes because it knows what comes. Never out of an opening he has left.
        /// </summary>
        void SlipAway(Fighter self, float dist)
        {
            var opp = self.opponent;
            if (dist > T.spamSlip || (opp.IsAttacking && !opp.InAttackMove && opp.TicksUntil(opp.move.total) > T.guardLead)) return;
            StyleResponse answer = null;
            foreach (var slip in Style.Slips(View(self, opp, dist)))
                if (slip != _lastSlip && slip.CanStart(self, opp) && !WouldBeCut(self, opp, dist, slip)) { answer = slip; break; }
            // a frame or two too soon and it comes out of its slip into his next cut: it waits for the frame that takes it past that one too, for as long as the back step still can
            if (answer == null && (!opp.InAttackMove || !NextBlow(self, opp, dist, out int ahead, out _) || ahead > (self.moves.backflip?.invulnFrom ?? 0) + StepLead)) return;
            _nextMeet = _polls + T.spamRest;
            if (R() >= oneButtonGuard) return;
            DropPattern();
            _plan.Clear();
            _curLeft = _comboLeft = 0;                 // a walk it had begun would be finished first
            _lastSlip = answer;         // never the same one twice running, or he would be held off by one cut for ever
            if (answer != null) PlayStyle(self, answer);
            else Evade(self, opp, style: true);
        }

        /// <summary>
        /// The guard it raised for him stays up for as long as his string goes on. Once the string has been stopped and its last blow is spent, down comes the
        /// guard, and it strikes while he recovers. A shove goes first when it wants room, and a style of its own picks its own answer. When he would be the
        /// first to swing again (<see cref="InTime"/>) it stays on guard for the next string: that one meets the parry.
        /// </summary>
        void AnswerSpentString(Fighter self, Fighter opp, float dist)
        {
            if (_guardFrames <= 0) return;
            _stopped |= self.state == FState.Blockstun;
            // a guard that went up for one of his blows is held for the rest of the string too; by one that steps aside only when this guard or its
            // last one has stopped a blow of his, or it would stand there while he cuts the air
            _meetsOneButton |= SpamStage > 0 && (_stopped || Style?.StepsAside != true);
            if (!_meetsOneButton) return;
            bool goesOn = opp.InAttackMove || (opp.IsAttacking && opp.move.chain.Count > 0 && opp.moveFrame < opp.move.total - 4);
            if (goesOn && dist <= T.oneButtonReach) _guardFrames = Mathf.Max(_guardFrames, 4);
            if (!_stopped || self.Busy || goesOn) return;
            DropGuard();
            _meetsOneButton = _stopped = false;
            _think = 0;
            _nextMeet = Mathf.Max(_nextMeet, _polls + T.spamAnswer);        // the answer first, or the next guard would wipe it
            if (Style?.StepsAside == true) { _nextMeet = _polls; return; }      // gone at once (SlipAway), not on guard for the next one
            if (!opp.IsAttacking && WantsRoom(opp) && CanShove(self, opp, dist)) return;
            // with nothing that reaches him or is ready he would stand there without his guard for as long as the answer was given (spamAnswer), and be cut down
            bool full = self.PostureFill >= T.patternPosture;
            if ((full || InTime(self, opp, dist)) && StrikeBack(self, dist) || full) return;
            HoldStance(T.holdGuardMax);
            _meetsOneButton = true;
        }

        /// <summary>
        /// Its quick blow would land before his next one: within what is left of his recovery, the pause he made before his last string, and
        /// <see cref="AiTuning.spamOpening"/> frames more. Striking back later than that gave a spammer the first blow of every string: he is swinging again on the
        /// frame he can. One who takes his time is struck in it.
        /// </summary>
        bool InTime(Fighter self, Fighter opp, float dist)
        {
            // his answer from up close is held up until its first blow is over (MakesRoomWith), so it need not be the quicker of the two
            // but he gives a guard up for it only when it gives way soon: as long as it holds, the next string meets the parry
            if (MindsReach && SpamStage >= 2 && self.PostureFill >= (_mindsReach ? SoonGivesWay : GivesWay) && CloseAnswer(self, opp, dist, 0) != null) return true;
            int left = (opp.IsAttacking ? opp.TicksUntil(opp.move.total) : 0) + Mathf.Max(0, _pause - (opp.IsAttacking ? 0 : _rest));
            if (!QuickPress(self, dist, out var button, out int forward)) return left >= PushAway.Windup;       // out of its reach: an ability, and those take as long
            var blow = self.moves.Select(button, forward, 0, false, self);
            if (blow == null || blow.hits.Count == 0) return false;
            return blow.hits[0].from <= (left + T.spamOpening) * Mathf.Max(.1f, self.PlaybackRate);
        }

        /// <summary>
        /// The answer to a read player's spent string: the quick blow that reaches him, else an ability that does. A style that plays its own offence has no
        /// answer of its own to a string that is over: Sayo stopped every blow of one and stood there. False when it has nothing for this distance now.
        /// </summary>
        bool StrikeBack(Fighter self, float dist)
        {
            if (MindsReach)
            {
                if (CloseAnswer(self, self.opponent, dist, 0) is { } close) { PlayStyle(self, close); _answerAsked = SpamStage >= 2; return true; }
            }
            if (SharedPresses) return QuickAttack(self, dist);
            if (!QuickPress(self, dist, out var button, out int forward)) return TryAbility(self, dist);
            Enqueue(2, forward, 0, button, style: true);
            return true;
        }

        // ---- choosing the moment (FoeStyle.PicksItsMoment) ----
        const int AskLead = 2;                      // the frames from asking for a move to its first
        MoveDef _opener;                            // the first blow of the string he throws over and over

        /// <summary>
        /// A player it knows would cut into <paramref name="m"/>, begun after <paramref name="lead"/> frames: his next blow lands before its own, or before it is out of
        /// his reach, or where it comes out of its slip, or he is out of its blow before it has another for him. What that costs is the blow, the critical a windup takes, and the rest
        /// of his string. Utsushi blinked in front of a swinging Kage nine times a minute, eleven frames too slow, and Akari let needles fall while he walked up to her.
        /// </summary>
        internal bool WouldBeCut(Fighter self, Fighter opp, float dist, MoveDef m, int lead = 0, MoveDef then = null)
        {
            if (SpamStage <= 0 || !PicksMoment || m == null || _opener == null || _opener.hits.Count == 0) return false;
            if (m.counterFrom >= 0 || opp.state is FState.Launched or FState.Thrown or FState.KO) return false;
            m = m.variantFor?.Invoke(self) ?? m;
            float rate = Mathf.Max(.1f, self.PlaybackRate), his = Mathf.Max(.1f, opp.PlaybackRate);

            // the frame of the fight its own blow, shot or hazard is out. A cast that only sets something going stands there to its end
            int first = int.MaxValue;
            foreach (var w in m.hits) first = Mathf.Min(first, w.from);
            if (m.HasProjectile) first = Mathf.Min(first, m.projectileFrame);
            if (m.hazard != null) first = Mathf.Min(first, m.hazardFrame);
            if (first == int.MaxValue) first = m.total + (then != null && then.hits.Count > 0 ? then.hits[0].from : 0);
            float mine = lead + first / rate;

            // when he is free to begin again, and how long his blow takes: the string from its beginning, or the next link of the one he is in
            float busy;
            int next = _opener.hits[0].from;
            if (opp.IsDown) busy = Mathf.Max(0, Tuning.Get<CombatTuning>().quickWakeFrames - opp.stateFrame) + (opp.moves.getUp?.total ?? 0) / his;       // he presses on, so he is up as soon as he can be
            else if (opp.IsAttacking)
            {
                bool link = opp.move.chain.Count > 0;
                busy = link ? opp.TicksUntil(Mathf.Min(opp.move.cancelFrom, opp.move.total)) : opp.TicksUntil(opp.move.total) + (Rising(opp) ? 0 : _pause);
                if (link) foreach (var l in opp.move.chain.Values) if (l != null && l.hits.Count > 0) next = Mathf.Min(next, l.hits[0].from);
            }
            else if (opp.state is FState.Hitstun or FState.Blockstun) busy = opp.StunLeft;
            else busy = Mathf.Max(0, _pause - _rest);
            float blow = next / his;

            // from where he can touch it: at once in his reach, or when he has walked up. A blink, a vault or a slip has to be under way before his blow is out,
            // and is open to him again where it ends
            float speed = Mathf.Max(T.spamWalk, opp.LogicVelocity.x * Mathf.Sign(self.Pos.x - opp.Pos.x));       // he may be running already
            float open = opp.CanPoke(_opener, self, dist) ? 0f : Mathf.Max(0f, dist - T.spamNear) / speed * 60f, begins = Mathf.Max(busy, open);
            int gone = m.vanishFrom >= 0 ? m.vanishFrom : m.vaultTo >= 0 ? m.vaultFrom : m.invulnFrom >= 0 ? m.invulnFrom : m.then?.invulnFrom == 0 ? m.total : -1;
            if (gone >= 0)
            {
                float leaves = lead + gone / rate;
                if (Mathf.Max(busy, open) + blow <= leaves) return true;
                if (gone >= m.total) return false;      // what follows is untouchable from its first frame (her blink)
                open = lead + (Mathf.Max(m.vanishTo, m.invulnFrom <= m.vanishTo + 1 || m.vanishTo < 0 ? m.invulnTo : -1, m.vaultTo) + 1) / rate;
            }
            float lands = Mathf.Max(busy, open) + blow;
            if (opp.InAttackMove && NextBlow(self, opp, dist, out int ahead, out _) && ahead >= open) lands = Mathf.Min(lands, ahead);
            // out of a slip she may come back into the middle of his string: the blow he threw at where she was is still out
            if (gone >= 0) lands = Mathf.Min(lands, StringLands(opp.IsAttacking ? opp.move : null, begins, open, his, T.stringLength));

            // a husk he strikes calls her back at once (her False Opening), and the next blow of his string may be quicker than her answer
            if (m.vanishFrom >= 0 && m.then != null && m.then.hits.Count > 0)
                foreach (var link in _opener.chain.Values)
                {
                    if (link == null || link.hits.Count == 0) continue;
                    float after = (Mathf.Min(_opener.cancelFrom, _opener.total) - _opener.hits[0].from + link.hits[0].from) / his;
                    if (after > m.then.invulnTo / rate && after <= m.then.hits[0].from / rate + AskLead) return true;
                }

            // a blow that lands and lets him out of it before the next one, or before it is over, is no better
            foreach (var w in m.hits)
            {
                int until = m.total;
                foreach (var after in m.hits) if (after.from > w.from) until = Mathf.Min(until, after.from);
                if (!w.launch && !w.knockdown && (until - w.from) / rate > w.stun + blow) return true;
            }
            return lands <= mine + AskLead;
        }

        /// <summary>The first frame from <paramref name="open"/> on with a blow of his string out, when the blow after <paramref name="after"/> (null: his opener) begins at <paramref name="begins"/>.</summary>
        float StringLands(MoveDef after, float begins, float open, float his, int blows)
        {
            float lands = float.MaxValue;
            if (blows <= 0) return lands;
            if (after == null || after.chain.Count == 0) return BlowLands(_opener);
            foreach (var link in after.chain.Values) if (link != null) lands = Mathf.Min(lands, BlowLands(link));
            return lands;

            float BlowLands(MoveDef m)
            {
                float first = float.MaxValue;
                foreach (var w in m.hits) if (begins + w.to / his >= open) first = Mathf.Min(first, Mathf.Max(open, begins + w.from / his));
                return first < float.MaxValue ? first : StringLands(m, begins + (m.chain.Count > 0 ? Mathf.Min(m.cancelFrom, m.total) : m.total) / his, open, his, blows - 1);
            }
        }

        /// <summary>The same for what a response of its style starts with. One that begins with a guard or only moves its feet is never cut into.</summary>
        bool WouldBeCut(Fighter self, Fighter opp, float dist, StyleResponse response)
        {
            if (SpamStage <= 0 || !PicksMoment) return false;
            int lead = 0;
            foreach (var s in response.Steps)
                switch (s.kind)
                {
                    case StyleStep.Kind.Guard: return false;
                    case StyleStep.Kind.Press: return WouldBeCut(self, opp, dist, self.moves.Select(s.btn, s.fwd, s.dy, !self.Grounded, self), lead);
                    case StyleStep.Kind.Ability: return WouldBeCut(self, opp, dist, self.AbilityMove(s.ability), lead, AbilityCatalog.Get(s.ability)?.followUp?.Invoke(self));
                    default: lead += s.frames; break;
                }
            return false;
        }

        // ---- minding its reach (FoeStyle.MindsItsReach) ----
        /// <summary>
        /// The first blow of <paramref name="m"/>, begun after <paramref name="lead"/> frames, would pass over a player it knows: he comes in to begin his string, and by then stands nearer than where the first
        /// of what strikes is. A naginata, a cable and a bell on a cord have a hole of a metre and more inside them, and a player who only walked in and pressed one button stood in it for the whole fight.
        /// Against anybody else it only looks where he stands now: a blow that could not touch him there is not begun, and stepping in under one that has begun is as good an answer as ever.
        /// </summary>
        internal bool GoesOver(Fighter self, Fighter opp, float dist, MoveDef m, int lead = 0)
        {
            if (!MindsReach || m == null) return false;
            m = m.variantFor?.Invoke(self) ?? m;
            if (m.hits.Count == 0 || m.HasProjectile || m.hazard != null || m.extraHazards.Count > 0 || m.counterFrom >= 0 || m.vanishFrom >= 0) return false;
            if (!opp.Grounded || opp.IsDown) return false;
            float rate = Mathf.Max(.1f, self.PlaybackRate);
            int held = opp.IsAttacking ? opp.TicksUntil(opp.move.total) : opp.state is FState.Hitstun or FState.Blockstun ? opp.StunLeft : 0;
            var w = m.hits[0];
            if (w.sword && self.Character?.armStrikes == true) return false;       // the arm behind the weapon meets him there
            if (SpamStage <= 0) return dist - Fighter.Travelled(m, w.from) < self.StrikeBox(m, w).xMin + EdgeOfBlow;
            float walks = Mathf.Max(0f, AskLead + lead + w.from / rate - held) / 60f * T.spamWalk;
            float stands = Mathf.Min(dist, Mathf.Max(T.spamNear, dist - walks)) - Fighter.Travelled(m, w.from);
            var box = self.StrikeBox(m, w);
            if (stands < box.xMin + EdgeOfReach || box.yMin > Leaning) return true;
            // a long string: between two blows he gets up to him, and the rest of it goes over him
            for (int i = 1; i < m.hits.Count; i++)
                if (m.hits[i].from - m.hits[i - 1].to > GetsIn + m.hits[i - 1].stun && self.StrikeBox(m, m.hits[i]).xMin > T.spamNear + EdgeOfReach) return true;
            return false;
        }

        const float EdgeOfBlow = .1f;               // metres past where it begins that a blow is sure to touch somebody: measured, one in twenty lands nearer than that edge and nine in ten beyond it
        const float EdgeOfReach = .15f;             // metres: a blow that begins this near to where he stands goes by him all the same, he leans into his cut
        const float Leaning = 1.43f;                // how high he still is as he runs in and cuts: a cable at the height of a head goes over him
        const float GivesWay = .5f;                 // how full his posture is when he goes over from the guard to striking his way out of it
        const float SoonGivesWay = .15f;            // the same for a foe of the road, whose guard is broken in half the time
        const int GetsIn = 12;                      // the frames he needs, once he can move again, to be inside it
        const int QuickTell = 24;                   // a blow it dares to begin into his string is out by this frame

        /// <summary>
        /// A style that minds its reach takes a risk only with something quick. "Too long" and the strings of its rung threw blows with windups of thirty frames and more into the hands of a player who
        /// presses on, and hardly one of them ever came out.
        /// </summary>
        bool TooSlow(Fighter self, Fighter opp, float dist, StyleResponse response)
        {
            if (SpamStage <= 0 || !MindsReach) return false;
            foreach (var s in response.Steps)
            {
                var m = s.kind == StyleStep.Kind.Press ? self.moves.Select(s.btn, s.fwd, s.dy, !self.Grounded, self) : s.kind == StyleStep.Kind.Ability ? self.AbilityMove(s.ability) : null;
                if (m != null) return TooSlow(self, opp, dist, m);
            }
            return false;
        }

        bool TooSlow(Fighter self, Fighter opp, float dist, MoveDef m)
        {
            // on the road he is met running, at twice the pace WouldBeCut reckons with
            if (_mindsReach && dist > T.spamNear) dist = Mathf.Lerp(T.spamNear, dist, .5f);
            return ComesTooLate(self, opp, dist, m);
        }

        bool ComesTooLate(Fighter self, Fighter opp, float dist, MoveDef m) => SpamStage > 0 && MindsReach && m != null &&
            (m.hits.Count == 0 || m.hits[0].from > QuickTell) &&
            (m.vaultTo >= 0 || WouldBeCut(self, opp, m.hits.Count == 0 ? dist : Mathf.Max(Mathf.Min(dist, T.spamNear), dist - Mathf.Max(0f, Fighter.Travelled(m, m.hits[0].from))), m));      // a leap comes down in his cut, and any way to go brings him into it the sooner

        /// <summary>
        /// What such a style answers a player it knows with when its own answer would go over him: one of its close-range attacks that reaches him from here, a step further off than it would begin one
        /// otherwise. A blow it turned aside leaves him at 1.1 m, just outside of them and well inside everything else it has.
        /// </summary>
        StyleResponse CloseAnswer(Fighter self, Fighter opp, float dist, int wait)
        {
            if (!MindsReach) return null;
            string pick = null;
            float total = 0f;
            _insideRng ??= StyleStream(self, "inside/");
            for (int i = 0; i < self.AbilityIds.Count; i++)
            {
                var a = AbilityCatalog.Get(self.AbilityIds[i]);
                if (a == null || !a.inside || !self.AbilityReady(i + 1) || self.AbilityMove(a.id) is not { hits: { Count: > 0 } } m) continue;
                if (!self.InStrikeRange(m, m.hits[0], opp, dist - Fighter.Travelled(m, m.hits[0].from))) continue;
                float weight = a.weight * (a.id == _lastInside ? T.insideRepeat : 1f);
                total += weight;
                if (_insideRng.Value() * total < weight) pick = a.id;
            }
            if (pick == null) return QuickAnswer(self, opp, dist, wait);
            _lastInside = pick;
            return wait > 0 ? StyleResponse.String(StyleStep.Wait(wait), StyleStep.Ability(pick)) : StyleResponse.Ability(pick);
        }

        /// <summary>
        /// The same for a foe without a style, whose one close-range string is seldom ready: the quickest blow he has on a button that reaches from here, a kick, a knock of the shaft or a short cut.
        /// </summary>
        StyleResponse QuickAnswer(Fighter self, Fighter opp, float dist, int wait)
        {
            if (!_mindsReach || SpamStage <= 0) return null;
            (Btn button, int dy, int step) best = default;
            int first = QuickTell;
            foreach (var button in new[] { Btn.K, Btn.S, Btn.P })
                foreach (int dy in new[] { 0, -1 })
                {
                    var m = self.moves.Select(button, 0, dy, false, self);
                    if (m == null || m.isThrow || m.HasProjectile || m.hits.Count == 0 || m.hits[0].from >= first) continue;
                    // a cut he has stopped leaves Kage half a step outside of a short knock: he takes that step first
                    float near = dist - Fighter.Travelled(m, m.hits[0].from);
                    int step = self.InStrikeRange(m, m.hits[0], opp, near) ? 0 : self.InStrikeRange(m, m.hits[0], opp, near - HalfStep) ? StepsIn : -1;
                    if (step < 0) continue;
                    // two blows with room for one of his between them are no answer to somebody who only presses on
                    if (m.hits.Count > 1 && _opener?.hits.Count > 0 && m.hits[1].from - m.hits[0].from > m.hits[0].stun + _opener.hits[0].from) continue;
                    (best, first) = ((button, dy, step), m.hits[0].from);
                }
            if (best.button == Btn.None) return null;
            var press = StyleStep.Press(best.button, 0, best.dy);
            if (best.step > 0) return wait > 0 ? StyleResponse.String(StyleStep.Wait(wait), StyleStep.Walk(1, best.step), press) : StyleResponse.String(StyleStep.Walk(1, best.step), press);
            return wait > 0 ? StyleResponse.String(StyleStep.Wait(wait), press) : StyleResponse.Move(best.button, 0, best.dy);
        }
        const float HalfStep = .22f;                // metres, and the frames he takes for them
        const int StepsIn = 6;

        /// <summary>
        /// Kage stands a step too far off for its close-range attacks and too near for the long ones, and none of its rules holds: it takes one of the close ones that reaches him all the same, instead of
        /// swinging something long past him as it used to.
        /// </summary>
        bool ReachesIn(Fighter self, Fighter opp, float dist)
        {
            if (!MindsReach || dist <= T.insideReach || !self.Grounded || !opp.Grounded || opp.IsDown || Rising(opp) || Swings(opp) || opp.state is FState.Hitstun or FState.Thrown or FState.KO) return false;
            if (CloseAnswer(self, opp, dist, 0) is not { } close || WouldBeCut(self, opp, dist, close)) return false;
            _why = "reaches in";
            PlayStyle(self, close);
            return true;
        }

        /// <summary>The same for the first blow of a response of its style.</summary>
        bool GoesOver(Fighter self, Fighter opp, float dist, StyleResponse response)
        {
            if (!MindsReach) return false;
            int lead = 0;
            foreach (var s in response.Steps)
                switch (s.kind)
                {
                    case StyleStep.Kind.Press: return GoesOver(self, opp, dist, self.moves.Select(s.btn, s.fwd, s.dy, !self.Grounded, self), lead);
                    case StyleStep.Kind.Ability: return GoesOver(self, opp, dist, self.AbilityMove(s.ability), lead);
                    default: lead += s.frames; break;
                }
            return false;
        }

        // ---- making room (AbilityDef.pushAway) ----
        int _crowded, _nextShove;
        MoveDef _shoving, _roomMove;                // the move running; the same, when it is a shove he took because he wanted room
        bool _shoveAsked;
        MoveDef _answerMove;                        // the close-range attack running that answers the spent string of a player he knows well (FoeStyle.MindsItsReach)
        bool _answerAsked;

        /// <summary>The AI that drives a fighter, directly or behind a scripted input; null for a player.</summary>
        public static AIInputSource Of(Fighter f) => f?.input as AIInputSource ?? (f?.input as ScriptedInput)?.fallback as AIInputSource;

        /// <summary>Nearer than this Kage is too near: well inside a range of his own, else at the shared close range.</summary>
        float CrowdReach => fightRange > 0f ? fightRange - T.crowdInside : T.crowdReach;

        /// <summary>
        /// It wants Kage out of close range: he has pressed the same thing past every other answer (<see cref="SpamStage"/> 3), or he has stood too near for
        /// <see cref="AiTuning.crowdFrames"/> frames and thrown <see cref="AiTuning.crowdBlows"/> blows from there. Never sooner than
        /// <see cref="AiTuning.shoveRest"/> frames after the last shove, and never at a Kage who is reeling, down or getting up.
        /// </summary>
        public bool WantsRoom(Fighter opp)
        {
            if (opp == null || _polls < _nextShove || !opp.Grounded || Rising(opp) ||
                opp.state is FState.Hitstun or FState.Launched or FState.Down or FState.Thrown or FState.KO) return false;
            return SpamStage >= 3 || Crowded;
        }

        /// <summary>
        /// The shove would land before the blow that is on its way: he guards that one and shoves behind it. Begun into the last cut of a string it was answered
        /// by the heaviest blow of it, and he paid more for making room than he had for standing there.
        /// </summary>
        bool LandsFirst(Fighter self, Fighter opp, float dist, MoveDef shove) => !WouldBeCut(self, opp, dist, shove) && (!opp.InAttackMove || shove == null ||
            shove.hits.Count == 0 || !NextBlow(self, opp, dist, out int ahead, out _) || ahead * Mathf.Max(.1f, self.PlaybackRate) >= shove.hits[0].from);

        /// <summary>He has a shove that is ready, reaches this far and would land first.</summary>
        bool CanShove(Fighter self, Fighter opp, float dist)
        {
            for (int i = 0; i < self.AbilityIds.Count; i++)
                if (AbilityCatalog.Get(self.AbilityIds[i]) is { pushAway: true } a && self.AbilityReady(i + 1) && dist >= a.range.x && dist <= a.range.y &&
                    LandsFirst(self, opp, dist, self.AbilityMove(a.id))) return true;
            return false;
        }

        /// <summary>
        /// A read player has landed <see cref="AiTuning.shoveAfterHits"/> blows in a row: the shove comes out of the stun, armoured, instead of the rest of the
        /// string (<see cref="AbilityDef.escapeIf"/>). So it does when anybody has kept him from striking for long (<see cref="PressedLong"/>).
        /// </summary>
        internal bool BreaksOut(Fighter self)
        {
            _shoveAsked = Profiled && !passive && _polls >= _nextShove && self.opponent != null && Mathf.Abs(self.opponent.Pos.x - self.Pos.x) <= T.oneButtonReach &&
                (PressedLong || (SpamStage > 0 && self.HitsTakenInARow >= (SpamStage >= 2 ? 1 : T.shoveAfterHits))) &&
                (self.ctx == null || self.ctx.Engagement.TryAttack(self));          // among others he needs the turn for it, as for any blow
            if (_shoveAsked && PressedLong) self.AttackTell();
            return _shoveAsked;
        }

        /// <summary>
        /// <paramref name="m"/> is a shove he took because he wanted room, and it has not landed yet at <paramref name="frame"/>: blows hurt him and don't stop it
        /// (Fighter.Armour.cs). The spammer's second blow used to knock him out of it. The same move thrown for any other reason can be stopped as ever.
        /// A close-range string he strikes his way out with (<see cref="GetsOut"/>) is held up only until its first blow is over, and so is the one a style that minds its reach answers a spent
        /// string with (<see cref="StrikeBack"/>): what it has up close takes longer than the next cut of a player who only presses on.
        /// </summary>
        internal bool MakesRoomWith(Fighter self, MoveDef m, int frame) => m != null && m.hits.Count > 0 &&
            (m == _roomMove || m == _answerMove || (_answerAsked && Answers(self, m)) || (_shoveAsked && AbilityOf(self, m) is { } a && (a.pushAway || a.inside))) &&      // asked for, and begun on this very frame
            frame <= (AbilityOf(self, m)?.inside == true ? m.hits[0].to : Fighter.LastActiveFrame(m));

        /// <summary>One of his close-range attacks, or the button of a foe who has no other answer.</summary>
        bool Answers(Fighter self, MoveDef m) => AbilityOf(self, m) is { inside: true } || (_mindsReach && m.hits.Count > 0 && m.hits[0].from <= QuickTell);

        /// <summary>What a blow of the player he has read weighs on his guard: he knows it is coming (<see cref="AiTuning.spamPosture"/>).</summary>
        internal float GuardWeight => SpamStage <= 0 ? 1f : _mindsReach ? T.spamPosture * RoadGuard : T.spamPosture;
        const float RoadGuard = .65f;               // a foe of the road has less posture, and one string over and over is no more a way through his guard than through a boss's

        /// <summary>
        /// The blow of a player he has read meets him in a shove or an answer that it can't stop: it hurts, and is no critical for the windup it falls into, because he took it knowing it would come. Those
        /// criticals were half of what one button dealt to a style that has to make room this often (<see cref="FoeStyle.MindsItsReach"/>).
        /// </summary>
        internal bool Braced(Fighter self) => SpamStage > 0 && MindsReach && MakesRoomWith(self, self.move, self.moveFrame);

        bool Crowded
        {
            get
            {
                if (_crowded < T.crowdFrames) return false;
                int blows = 0;
                foreach (var s in _seen) if (_polls - s.frame <= T.crowdWindow) blows++;
                return blows >= Mathf.Min(T.crowdBlows, T.readHistory);
            }
        }

        /// <summary>Every poll: how long Kage has stood too near, and a shove that has just begun, which settles both accounts.</summary>
        void WatchRoom(Fighter self, Fighter opp, float dist)
        {
            // over a foe on the floor nobody crowds him
            bool near = dist <= CrowdReach && opp.Grounded && !opp.IsDown && !Rising(opp) && self.state != FState.Launched && !self.IsDown && !Rising(self);
            _crowded = Mathf.Clamp(_crowded + (near ? 1 : -2), 0, 2 * T.crowdFrames);
            var move = self.IsAttacking ? self.move : null;
            if (move == _shoving) { _shoveAsked = false; return; }
            if (_mindsReach && move == null) _nextMeet = _polls;        // his own blow is over: the guard goes up behind it, before the next string
            _shoving = move;
            _roomMove = _answerMove = null;
            if (move != null)
            {
                if (_answerAsked && Answers(self, move)) { _answerMove = move; self.AttackTell(); }
                _answerAsked = false;
            }
            if (move != null) _nextMeet = Mathf.Min(_nextMeet, _polls + T.spamRest);        // the answer is on its way: the guard may go up again behind it
            if (AbilityOf(self, move) is not { } way || !(way.pushAway || (way.inside && _shoveAsked))) return;
            if (_shoveAsked) _roomMove = move;
            _shoveAsked = false;
            _nextShove = _polls + T.shoveRest;
            _crowded = 0;
            _spam = Mathf.Min(_spam, Sooner(T.spamParry));      // he goes on being met with parries, and has to earn the next one
        }

        void Evade(Fighter self, Fighter opp, bool style = false)
        {
            if (!MayEvade) return;
            bool cornered = Cornered(self, opp);
            if (cornered && opp.IsAttacking && ReadsThrow(opp.move)) Enqueue(1, 0, 1, Btn.None, style: style);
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
