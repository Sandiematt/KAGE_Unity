using UnityEngine;

namespace Kage
{
    /// <summary>
    /// How a sub-boss meets Kage's blade (the owner, 2026-12-29, after playing: "the sub bosses are not even deflecting our attacks. in act 2 the sub bosses should do dodge,
    /// deflect and avoid spam attacks as well").
    /// <para>
    /// Why they did not. A foe answers what it has seen, no sooner than <see cref="BossTuning.reactionFloor"/> frames after (10 frames, or 10 to 11 for Act II readers), and Kage's
    /// jab, first cut and kick land 5 to 9 frames after they begin. So the guard went up behind the blow, however high the parry rate was, and the parry of a player who
    /// repeats himself came just as late. Only a slow cleave could be parried at all.
    /// </para>
    /// <para>
    /// A swordsman does not react to a cut that fast, he expects it. So this is no reaction: once for each attack of Kage's a sub-boss who stands free rolls whether he was
    /// ready for this one (<see cref="BossTuning.deflects"/>), and then the press or the step is timed by the blow. Everything slower goes on as before, after the reaction delay.
    /// </para>
    /// <para>
    /// He is no wall. He is never ready while he strikes, reels or lies open after a miss. After each blow he has met he is not ready for the next
    /// <see cref="BossTuning.deflectRest"/> frames, and no more than <see cref="BossTuning.deflectRun"/> are met in a row before he has struck himself or been hit. A heavy blow is met more seldom,
    /// and a throw, a shot and what can't be guarded are not met at all.
    /// </para>
    /// </summary>
    public partial class AIInputSource
    {
        BlowRead _meets;                    // how he meets the blow that is on its way; Pass: not at all, or it is done
        int _metSeen = -1, _nextReady, _metRun, _metParries, _blowIn;       // the attack he has rolled for; when he is ready again; met in a row; parries counted; frames to the blow
        bool _slipped;
        FightRandom _meetRng;

        /// <summary>The blows he has met with a parry or a step since the fight began, and those he was asked about: for the tests and the reports.</summary>
        public int BlowsMet { get; private set; }
        public int BlowsRolled { get; private set; }

        /// <summary>
        /// What he is ready with, or null for one who only reacts. Sub-bosses, and the one boss who has a row: Takashi. Until 2027-01-02 a boss's row was never looked at, so his 54 per cent stood in the table while
        /// not one quick cut of Kage's could be turned aside: the jab lands 5 to 9 frames after it begins, and he reacts after 10.
        /// </summary>
        BossTuning.Deflect MeetingRow => Profiled && !_friendly && !LegacyReplay && _role.Id is "sub" or "boss" && BossTuning.Current.deflect && (Style == null || DelayedReads)
            ? BossTuning.Current.DeflectOf(_characterId) : null;

        /// <summary>The frames he rests after a blow he has met, and how many he may meet in a row, in the phase he is in.</summary>
        int MeetRest(Fighter self) => MeetingRow is { rest: { Length: > 0 } rest } ? rest[Mathf.Clamp(self.Phases?.Index ?? 0, 0, rest.Length - 1)] : BossTuning.Current.deflectRest;
        int MeetRun(Fighter self) => MeetingRow is { run: { Length: > 0 } run } ? run[Mathf.Clamp(self.Phases?.Index ?? 0, 0, run.Length - 1)] : BossTuning.Current.deflectRun;

        /// <summary>Stands so that a guard or a step can come out of it now.</summary>
        static bool CanMeet(Fighter self) => self.Grounded && !self.GuardBroken &&
            self.state is FState.Idle or FState.Walk or FState.Run or FState.Crouch or FState.Skid or FState.Land or FState.Blockstun;

        /// <summary>Every poll, whatever he is doing: a parry made, and what ends a run of them.</summary>
        void WatchMeeting(Fighter self)
        {
            if (self.ParriesMade < _metParries) (_metParries, _metRun) = (0, 0);           // a new round
            if (self.ParriesMade > _metParries)
            {
                _metParries = self.ParriesMade;
                Met(self);
            }
            if (!Strikes(self) && self.state is not (FState.Hitstun or FState.Launched or FState.Thrown or FState.Down)) return;
            _metRun = 0;
            _meets = BlowRead.Pass;
            _slipped = false;
        }

        void Met(Fighter self)
        {
            BlowsMet++;
            _metRun++;
            int rest = SpamStage >= 2 ? Mathf.Min(T.spamRest, MeetRest(self)) : MeetRest(self);
            _nextReady = _polls + rest;
        }

        /// <summary>
        /// The chance that he is ready for <paramref name="m"/>, to parry it and to step out of it: his own, more for a blow he has just seen (<see cref="BossTuning.deflectRepeat"/>) and
        /// for each one he has taken without striking back (<see cref="BossTuning.deflectPressed"/>).
        /// </summary>
        public (float parry, float dodge) MeetingChance(Fighter self, MoveDef m, bool heavy)
        {
            var row = MeetingRow;
            if (row == null) return (0f, 0f);
            var t = BossTuning.Current;
            float own = row.ParryIn(self), more = t.deflectRepeat * Mathf.Min(3, Repeats(m)) + t.deflectPressed * Mathf.Min(4, _beaten), all = own + row.dodge;
            float scale = 1f + more / Mathf.Max(.05f, all);         // what comes on top is shared out as he shares it himself
            float parry = own * scale * (heavy ? Mathf.Max(t.deflectHeavy, row.heavy) : 1f), dodge = row.dodge * scale;
            if (SpamStage >= 2 && Style?.StepsAside != true) parry = Mathf.Max(parry, T.SpamParryFor(self.Tier) * oneButtonGuard * (heavy ? t.deflectHeavy : 1f));
            float over = (parry + dodge) / Mathf.Max(.05f, Mathf.Max(t.deflectCap, row.cap));
            return over > 1f ? (parry / over, dodge / over) : (parry, dodge);
        }

        /// <summary>Rolls for the attack that has just come into his reach. The rolls are on a stream of their own, so his other choices keep their dice.</summary>
        BlowRead ReadyFor(Fighter self, Fighter opp, int ahead, HitLevel level)
        {
            var m = opp.move;
            if (level == HitLevel.Unblockable || ReadsThrow(m) || ReadsProjectile(m) || _window == null || ahead < 1) return BlowRead.Pass;
            if (_polls < _nextReady || _metRun >= MeetRun(self)) return BlowRead.Pass;
            var (parry, dodge) = MeetingChance(self, m, _window.heavy);
            // a guard he has just raised keeps the parry window shut for a while (ParryTuning.lockoutFrames): that press would only be a block
            int lead = ActTwoReader.LeadFrames(BlowRead.Parry), press = Mathf.Max(0, ahead - lead);
            if (self.ParryLockoutLeft > press + 1 || (self.GuardHeld && ahead < 2)) parry = 0f;
            if (ahead < StepLead + 2 || self.state == FState.Blockstun || !MayEvade || Cornered(self, opp)) dodge = 0f;
            _meetRng ??= StyleStream(self, "meets/");
            BlowsRolled++;
            float roll = _meetRng.Value();
            return roll < parry ? BlowRead.Parry : roll < parry + dodge ? BlowRead.Dodge : BlowRead.Pass;
        }

        /// <summary>
        /// Every poll while it is his turn. True while a blow he is ready for is on its way, or is met on this one: the press opens the parry window half of it before the blow
        /// (a guard already up comes down for one frame first), the back step starts so that nothing touches him when it lands.
        /// </summary>
        bool MeetBlow(Fighter self, Fighter opp, float dist)
        {
            if (MeetingRow == null) return false;
            if (_metSeen != _attackSeenAt) _meets = BlowRead.Pass;
            if (!opp.InAttackMove || self.IsAttacking || !CanMeet(self)) { _meets = BlowRead.Pass; return false; }
            if (!NextBlow(self, opp, dist, out _blowIn, out var level))
            {
                _blowIn = int.MaxValue;         // out of his reach again, or spent: nothing to stand still for
                return _meets != BlowRead.Pass;
            }
            if (_metSeen != _attackSeenAt)
            {
                _metSeen = _attackSeenAt;
                _meets = ReadyFor(self, opp, _blowIn, level);
                if (_meets != BlowRead.Pass)
                {
                    // this one is his: neither the profile's roll nor the style's read may answer it a second time
                    _decidedFor = opp.move;
                    if (DelayedReads) { _readAt = -1; _missedRead = true; }
                }
            }
            if (_meets == BlowRead.Pass) return false;
            if (_blowIn > (_meets == BlowRead.Dodge ? ActTwoReader.DodgeLead + 1 : ActTwoReader.LeadFrames(BlowRead.Parry) + (self.GuardHeld ? 1 : 0))) return true;
            _plan.Clear();
            _curLeft = _comboLeft = 0;
            DropPattern();
            if (_meets == BlowRead.Dodge)
            {
                DropGuard();
                Evade(self, opp, style: Style != null);
                _slipped = true;
                Met(self);
            }
            else
            {
                _parryTry = true;
                _parryWait = 0;
                _stance = false;
                _stanceRepress = self.GuardHeld ? 1 : 0;
                _guardFrames = GuardDuration(opp, _blowIn);
                _guardLow = level == HitLevel.Low;
            }
            _meets = BlowRead.Pass;
            return true;
        }

        /// <summary>The blow is nearly there: he stands and waits for it instead of beginning something it would cut into.</summary>
        bool AwaitsBlow => _meets != BlowRead.Pass && _blowIn <= T.guardLead;

        /// <summary>He has stepped out of a blow, and Kage has struck the air: as often as <see cref="BossTuning.slipAnswer"/> says he comes straight back with a blow of his own.</summary>
        bool AnswersSlip(Fighter self, Fighter opp, float dist)
        {
            if (!_slipped) return false;
            _slipped = false;
            if (MeetingRow == null || opp.IsDown || Rising(opp) || !opp.Grounded || Swings(opp)) return false;
            _meetRng ??= StyleStream(self, "meets/");
            if (!_meetRng.Chance(BossTuning.Current.slipAnswer)) return false;
            _why = "answers a miss";
            return StyleStrikes(self, opp, dist) || TryAbility(self, dist, sure: true);
        }
    }
}
