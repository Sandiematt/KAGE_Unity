using UnityEngine;

namespace Kage
{
    /// <summary>
    /// What keeps a foe on Kage (the owner's report of 2026-12-24: the mini-bosses and sub-bosses stood still). A foe who has let
    /// <see cref="Patience"/> frames pass without a blow goes and strikes, whatever his guard, his spacing and his aggression say. He walks up in one go
    /// instead of a step at a time, shifts his feet where he used to stand, and prowls while another foe has the turn. Inside
    /// <see cref="AiTuning.insideReach"/> he takes the close-range attacks of his own (<see cref="AbilityDef.inside"/>). The bosses, the Ronin, a foe who
    /// is told to hold back (<see cref="CharacterDef.attackRate"/>) and all of Act II (<see cref="IsOfActTwo"/>) keep the old ways. FoePressureTests holds the numbers.
    /// </summary>
    public partial class AIInputSource
    {
        int _sinceBlow;             // free frames since his last blow, with Kage on his feet
        FightRandom _insideRng;
        string _lastInside;

        bool _actTwo;

        /// <summary>
        /// Act II is left as it is (the owner, 2026-12-24): its sub-bosses, the two Hollows who stand on no other road, and every foe of its roads, the Shade,
        /// the Flicker, the Husk and the Runner of Act I among them.
        /// </summary>
        static bool IsOfActTwo(string id, string chapter)
        {
            if (chapter == ActTwoRoadStyles.Chapter || id is HollowMimic.Id or HollowWard.Id) return true;
            if (id == YoungRem.Id) return true;         // a friendly bout in the yard: he does not press
            foreach (var tier in ActTwoSubBossLadder.Ladder) if (tier.id == id) return true;
            return false;
        }

        /// <summary>He presses on, and takes turns and places as those who do (<see cref="EngagementManager"/>).</summary>
        internal bool PressesOn => Eager;

        /// <summary>This foe presses on by himself.</summary>
        bool Eager => Profiled && !_actTwo && !LegacyReplay && T.pressOn && _role.Id != "boss" && attackRate >= .5f && profile.aggression > 0f;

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

        /// <summary>He has waited long enough. Never into a blow that is already on its way.</summary>
        bool Presses(Fighter opp) => Eager && _sinceBlow >= Patience && !opp.InAttackMove && !SlipsAway;

        /// <summary>
        /// A foe who lives by stepping out of things (<see cref="evadeLimit"/>, Hisame) and has that step left, while Kage is striking at her: she keeps to it
        /// instead of trading blows chest to chest. Against a Kage who only stands there she fights inside like the others.
        /// </summary>
        bool SlipsAway => evadeLimit > 0 && MayEvade && Threatened;

        /// <summary>Kage has struck at him lately, so a guard held against the next blow is worth it.</summary>
        bool Threatened => _seen.Count > 0 && _polls - _seen[_seen.Count - 1].frame <= T.threatFrames;

        /// <summary>Every poll: how long it has been.</summary>
        void WatchPatience(Fighter self, Fighter opp)
        {
            if (self.Busy && self.state != FState.Blockstun) _sinceBlow = 0;
            else if (!opp.IsDown && !Rising(opp) && opp.state is not (FState.Launched or FState.Thrown or FState.KO)) _sinceBlow++;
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
        bool FightInside(Fighter self, Fighter opp, float dist)
        {
            if (!Profiled || dist > T.insideReach || SlipsAway || !self.Grounded || !opp.Grounded || opp.IsDown || Rising(opp) || opp.state is FState.Thrown or FState.KO) return false;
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
            if (!_insideRng.Chance(Mathf.Clamp01(T.insideChance * LevelScale() + (aggressive ? T.insideAggressive : 0f)) * (HasNew(self, dist) ? .5f : 1f))) return false;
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
