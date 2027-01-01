using UnityEngine;
using static Kage.TakashiMoves;

namespace Kage
{
    /// <summary>
    /// Absolute Silence: Memory Erasure. Forced once at 16 % of his health (<see cref="PhaseDef.lastStand"/>), and again for a Kage who has landed nothing for 25 seconds (the Silence Ring round the
    /// eclipse). Four moves in true time, one after the other, and the rhythm never varies:
    /// <list type="number">
    /// <item><see cref="Verdict"/>: he rises out of reach, the colour goes, the world is slow, and he points.</item>
    /// <item><see cref="VerdictCuts"/>: five judgments (<see cref="Judgments"/>), each a line through Kage that a bell announces 18 frames before. A guard stops them and is worn down by them. All five parried
    /// break the silence there and then.</item>
    /// <item><see cref="Erasure"/>: he is on the deck with the sword put away. The ring glints crimson and gold, and 20 frames later a line goes through the whole lane. If it lands it is over, whatever
    /// anybody's health. A parry or a perfect dodge breaks the silence.</item>
    /// <item><see cref="VerdictBroken"/>: one knee, the sword in the mirror, for 78 frames.</item>
    /// </list>
    /// </summary>
    public static partial class TakashiAbilities
    {
        static MoveDef _judgments, _erasure, _broken;
        public static MoveDef JudgmentsMove => _judgments;
        public static MoveDef ErasureMove => _erasure;
        public static MoveDef BrokenMove => _broken;

        /// <summary>How high he hangs, metres.</summary>
        internal const float VerdictHeight = 2.2f;
        /// <summary>The frames of <see cref="VerdictCuts"/> the five come on, and how long each is seen before.</summary>
        public static readonly int[] Judgments = { 42, 60, 75, 88, 100 };
        public const int JudgmentShown = 18;
        /// <summary>How each of them lies. The same every time.</summary>
        static readonly float[] JudgmentLies = { -14f, 31f, -58f, 62f, 0f };
        /// <summary>The ring glints; the line lies still; the draw; the last frame of it.</summary>
        internal const int ErasureGlints = 20, ErasureLocks = 36, ErasureAt = 40, ErasureTo = 45;
        /// <summary>He is down on his knee from here, and no blow lifts him off it until here.</summary>
        internal const int KneeFrom = 14, KneeTo = 92;

        /// <summary>He is in it, from the first frame to the draw. What breaks it is no part of it.</summary>
        public static bool InVerdict(Fighter f) => f != null && f.IsAttacking && f.move != null && (f.move == VerdictMove || f.move == _judgments || f.move == _erasure && f.moveFrame <= ErasureTo + 1);
        /// <summary>His silence is broken, and he kneels.</summary>
        public static bool InBroken(Fighter f) => f != null && f.IsAttacking && f.move != null && f.move == _broken;

        static readonly HitWindow Judgment = new()
        {
            dmg = 7, level = HitLevel.Mid, kb = new Vector2(.5f, 0f), stun = 11, hitstop = 4, shake = .18f, sword = true, postureMul = .36f, keepsFeet = true, trueStun = true, strikeVector = StrikeVector.Mid,
        };

        static MoveDef Rises() => new MoveDef(Verdict, "Absolute Silence", 112).TrueTime()
            .Key(14, One(Tall().Head(-4f), -.06f, .88f, -66f, .14f, .94f), Ease.InOutQuad).Key(40, One(Afloat(), -.20f, .86f, -60f, .22f, .92f), Ease.InOutQuad).Key(72, One(Afloat(), -.20f, .87f, -60f, .22f, .93f))
            .Key(84, Pointing(Afloat()), Ease.InOutQuad).Key(112, Pointing(Afloat()))
            .Invuln(0, 112).NoPush(0, 112).Borne((24, 0f), (48, VerdictHeight), (112, VerdictHeight))
            // on the third frame: by then the phase knows that it has come (PhaseController.LastStandSpent), and it can be put off without being lost
            .Step(3, f => TakashiVoid.Of(f)?.VerdictOpens()).Step(84, FacesHim)
            .Mark(4, TakashiCues.VerdictFalls).Mark(24, TakashiCues.VerdictRises).Mark(84, TakashiCues.VerdictPoints).Sword();

        static MoveDef FiveJudgments()
        {
            var m = new MoveDef(VerdictCuts, "Five Judgments", 112).TrueTime().Key(8, Pointing(Afloat()), Ease.InOutQuad).Key(112, Pointing(Afloat()))
                .Invuln(0, 112).NoPush(0, 112).Borne((0, VerdictHeight), (112, VerdictHeight)).Sword();
            for (int i = 0; i < Judgments.Length; i++)
            {
                int n = i;
                m.Step(Judgments[n] - JudgmentShown, f =>
                {
                    FacesHim(f);
                    TakashiVoid.Of(f)?.Judges(m, n, JudgmentLies[n] * f.facing, Judgment);
                });
                m.Key(Judgments[n] - 5, Pointing(Afloat().Chest(9f)), Ease.OutQuad).Key(Judgments[n], Pointing(Afloat().Chest(-6f)), Ease.OutExpo);
            }
            // a pose each, in the order of the frames
            m.keys.Sort((a, b) => a.frame.CompareTo(b.frame));
            return m;
        }

        static MoveDef Erases() => new MoveDef(Erasure, "Memory Erasure", 100).TrueTime()
            .Key(6, Hands(Deep().Hip(-.06f, -.42f, 6f), .30f, .84f, .20f, .82f), Ease.InQuad).Key(30, Hands(Deep().Hip(-.08f, -.46f, 7f), .28f, .82f, .18f, .80f))
            .Key(ErasureAt, Point(Driven(), 2.50f, 1.20f, 2f), Ease.OutExpo).Key(46, Point(Driven().Chest(-4f), 2.40f, 1.34f, 12f)).Key(74, Point(Driven().Chest(-4f), 2.36f, 1.36f, 13f)).Key(100, Drawn(), Ease.InOutQuad)
            .Travel(34, 42, 6.00f).NoPush(0, 48).Invuln(0, ErasureTo).Vanish(30, 37)
            // the edge itself: the lane's own line does the striking (TakashiVoid.MeetsLane), so that it is the same blow wherever Kage stands
            .Cut(40, 45, HitLevel.Mid, 0, 2.50f, 1.20f, StrikeVector.Mid, posture: 1f, inside: .05f).NoGuard()
            .Borne((0, VerdictHeight), (6, 0f)).Step(7, FacesHim).Step(ErasureGlints, f => TakashiVoid.Of(f)?.LaneOpens(_erasure)).Step(ErasureAt - 1, f => { if (f.opponent != null) f.CountAsStruck(f.opponent); })
            .Mark(6, TakashiCues.ErasureLands).Mark(ErasureGlints, TakashiCues.ErasureGlints).Mark(30, TakashiCues.ErasureGone).Mark(ErasureAt, TakashiCues.ErasureDraws).Burns(ErasureAt, ErasureTo)
            .Gust(ErasureAt, new Vector2(16f, 0f), .4f).Sword();

        static MoveDef Breaks()
        {
            var m = new MoveDef(VerdictBroken, "The Silence Breaks", 120).TrueTime()
                .Key(5, One(Leaning(), -.24f, 1.30f, 130f, -.30f, 1.20f), Ease.OutExpo).Key(KneeFrom, One(OnOneKnee(), .36f, .98f, -86f, .30f, .92f), Ease.InQuad).Key(KneeTo, One(OnOneKnee().Chest(-19f).Head(6f), .36f, .96f, -86f, .30f, .90f))
                .Key(120, Drawn(), Ease.InOutQuad)
                .Unflinching(KneeTo).NoPush(0, KneeFrom).Hang(0, KneeFrom)
                .Mark(KneeFrom, TakashiCues.BrokenKneels).Mark(KneeTo, TakashiCues.BrokenRises).Fx(KneeFrom, KneeFrom, FxKind.Dust).Sword();
            for (int k = 0; k <= KneeFrom; k++) m.Step(k, f => TakashiVoid.Of(f)?.SinksFrom(f.moveFrame / (float)KneeFrom));
            return m;
        }

        static partial void RegisterVerdict()
        {
            _broken = GonryuCues.Beats(Breaks(), 2);
            _erasure = GonryuCues.Beats(Erases(), ErasureAt - 2);
            _judgments = GonryuCues.Beats(FiveJudgments(), Judgments[0] - JudgmentShown).ThenAgainst(_erasure);
            VerdictMove = GonryuCues.Beats(Rises(), 82).ThenAgainst(_judgments);
        }
    }

    public sealed partial class TakashiVoid
    {
        /// <summary>The Silence Ring is full after this many of his frames without a blow of Kage's, and there are at least so many between the end of one verdict and the next.</summary>
        internal const int RingFills = 1500, VerdictRests = 1200;
        /// <summary>Nor so soon after his rage art.</summary>
        const int AfterTheArt = 300;
        const float WorldSlow = .5f;

        float _silence, _laneY, _sankFrom;
        int _parried, _verdictEnded = -99999, _artEnded = -99999;
        bool _inVerdict, _owed, _slowed, _mono;

        /// <summary>How full the Silence Ring is, 0 to 1.</summary>
        public float Silence => _silence;
        /// <summary>How many of the five he has turned aside in this one.</summary>
        public int JudgmentsParried => _parried;
        public int SinceVerdict => Now - _verdictEnded;

        void BeginsVerdict()
        {
            (_silence, _parried, _verdictEnded, _artEnded, _owed, _inVerdict) = (0f, 0, -99999, -99999, false, false);
            EndsVerdict();
        }

        /// <summary>The colour and the speed of the world are given back.</summary>
        void EndsVerdict()
        {
            if (_mono) { _mono = false; TakashiDomain.Monochrome(_f, false); }
            if (!_slowed) return;
            _slowed = false;
            if (_ctx.Clock.WorldExempt == _f && _ctx.Clock.WorldScale < 1f) _ctx.Clock.ResumeWorld();
        }

        bool TooSoon => SinceVerdict < VerdictRests || Now - _artEnded < AfterTheArt;

        /// <summary>It begins, unless the last one is hardly over: then it is owed, and comes later. He goes into a step instead, which he was low for anyway.</summary>
        internal void VerdictOpens()
        {
            if (TooSoon)
            {
                _owed = true;
                _f.StartMove(AbilityCatalog.Get(TakashiAbilities.FlashStep)?.move);
                return;
            }
            (_owed, _parried, _inVerdict, _silence) = (false, 0, true, 0f);
            Clear();
            _mono = true;
            TakashiDomain.Monochrome(_f, true);
            _slowed = true;
            _ctx.Clock.SlowWorld(WorldSlow, 84 - 3, _f);
        }

        void TickVerdict(bool runs, bool kagesArt)
        {
            bool there = TakashiAbilities.In(_f, TakashiAbilities.InfiniteSilence) && !Plays(_f, TakashiAbilities.ExpansionMove), now = TakashiAbilities.InVerdict(_f);
            if (_slowed && !Plays(_f, TakashiAbilities.VerdictMove))
            {
                _slowed = false;
                if (_ctx.Clock.WorldExempt == _f && _ctx.Clock.WorldScale < 1f) _ctx.Clock.ResumeWorld();
            }
            if (_inVerdict && !now)
            {
                // over, however it ended
                (_inVerdict, _verdictEnded, _silence) = (false, Now, 0f);
                EndsVerdict();
            }
            if (!there || !runs || kagesArt) return;
            if (!now && !TakashiAbilities.InBroken(_f)) _silence = Mathf.Min(1f, _silence + 1f / RingFills);
            TakashiDomain.SilenceRing(_f, _silence);
            if (now || TakashiAbilities.InBroken(_f) || InRage || TooSoon || _f.ForcedMove != null || _f.opponent == null || _f.opponent.state is FState.KO or FState.Victory || !_f.opponent.controlEnabled) return;
            if (_owed || _silence >= 1f) _f.QueueForcedMove(TakashiAbilities.VerdictMove);
        }

        // ---------------------------------------------------------------- the five
        internal void Judges(MoveDef of, int n, float angle, HitWindow hit)
        {
            var k = _f.opponent;
            if (k == null || k.state == FState.KO) return;
            Lay(new TakashiSeam
            {
                kind = TakashiSeam.Kind.Judgment, at = ChestOf(k), angle = angle, half = 9f, of = of, frame = TakashiAbilities.Judgments[n], locks = TakashiAbilities.Judgments[n] - 3, hit = hit, id = TakashiAbilities.VerdictCuts, number = n,
            });
        }

        /// <summary>One of the five has met him. All five turned aside, and there is no silence left to erase him in.</summary>
        void Judged(TakashiSeam s, HitResult result)
        {
            if (result is not (HitResult.Parried or HitResult.Countered)) return;
            _parried++;
            Sound(s.at, "boss_takashi_domain_answer", 1f, 1f + .06f * _parried);
            if (_parried >= TakashiAbilities.Judgments.Length) Shatters(s.at);
        }

        // ---------------------------------------------------------------- the draw
        /// <summary>The crimson and gold line along which it will come: as high as Kage's breast, wherever that goes, until four frames before.</summary>
        internal void LaneOpens(MoveDef of)
        {
            var k = _f.opponent;
            _laneY = k != null ? ChestOf(k).y : _f.Floor + 1.05f;
            Lay(new TakashiSeam
            {
                kind = TakashiSeam.Kind.Lane, at = new Vector2(k != null ? k.Pos.x : _f.Pos.x, _laneY), angle = 0f, half = 14f, of = of, frame = TakashiAbilities.ErasureAt, locks = TakashiAbilities.ErasureLocks,
                lasts = TakashiAbilities.ErasureTo - TakashiAbilities.ErasureAt + 1, id = TakashiAbilities.Erasure,
            });
        }

        /// <summary>The draw, on each of its frames until it has met him.</summary>
        void MeetsLane(TakashiSeam s)
        {
            var k = _f.opponent;
            if (s.met || k == null || k.state == FState.KO) return;
            Samples.Clear();
            for (int i = -5; i <= 5; i++) { var p = new Vector2(k.Pos.x + i * .13f, s.at.y); Samples.Add((p, p)); }
            Hurtbox.SyncAll();
            if (!ExternalHit.FindContact(ExternalHit.PhysicsOf(_ctx), k, Samples, .13f, out var zone, out var contact)) return;
            var result = Delivers(k, Lethal, TakashiAbilities.Erasure, contact, zone, new Vector2(_f.facing, 0f), Mathf.CeilToInt(k.maxHealth) * 20, HitOrigin.Melee, 0);
            if (result == null) return;
            s.met = true;
            if (result == HitResult.Hit)
            {
                // the knock-out has told everybody (Hears); this is only how it looks
                if (_f.ArtHud is { } hud) hud.EraseScreen(contact, _f.facing);
                Sound(contact, "boss_takashi_domain_erased");
                return;
            }
            if (result is HitResult.Parried or HitResult.Countered or HitResult.Dodged) Shatters(contact);
        }

        /// <summary>It passes through a guard, and through somebody who lies there. Only the answer to it is not in it.</summary>
        static readonly HitWindow Lethal = new()
        {
            dmg = 1, level = HitLevel.Mid, unguardable = true, otg = true, heavy = true, sword = true, kb = new Vector2(3.4f, 2.2f), stun = 40, hitstop = 14, shake = .7f, postureMul = 0f, strikeVector = StrikeVector.Mid,
        };

        // ---------------------------------------------------------------- the silence breaks
        void Shatters(Vector2 at)
        {
            foreach (var s in Seams) s.gone = true;
            _sankFrom = Mathf.Max(0f, _f.Pos.y - _f.Floor);
            StandsOff(1.35f);
            _f.StartMove(TakashiAbilities.BrokenMove);
            TakashiDomain.Crack(_f);
            if (_f.ArtHud is { } hud)
            {
                hud.SilenceBreaks(at);
                hud.NegativeFrames(3);
            }
            if (Shown) Vfx.I.TakashiShatters(_f, at);
            Sound(at, "boss_takashi_domain_shatter");
            GameFeel.Hitstop(14);
            GameFeel.Shake(.7f);
            GameFeel.Punch(.12f);
        }

        /// <summary>The draw has taken him into Kage or past him: he is thrown back to where a sword reaches him, on the side he was going to, or with a wall there on the other. He faces Kage.</summary>
        void StandsOff(float metres)
        {
            var k = _f.opponent;
            if (k == null) return;
            float dx = _f.Pos.x - k.Pos.x, side = Mathf.Abs(dx) > .3f ? Mathf.Sign(dx) : _f.facing, x = Mathf.Abs(dx) < metres ? k.Pos.x + side * metres : _f.Pos.x;
            if (x < _f.StageLeft || x > _f.StageRight) x = k.Pos.x - side * metres;
            _f.Warp(new Vector2(x, _f.Pos.y), k.Pos.x);
        }

        /// <summary>Out of the air and onto his knee. On the deck already, he stays on it.</summary>
        internal void SinksFrom(float u) => TakashiAbilities.FliesAt(_f, _sankFrom * (1f - Mathf.Clamp01(u) * Mathf.Clamp01(u)));

        /// <summary>A blow of Kage's has landed on him: the ring is empty.</summary>
        void RingEmpties()
        {
            if (TakashiAbilities.In(_f, TakashiAbilities.InfiniteSilence)) _silence = 0f;
        }

        bool FramesVerdict()
        {
            float t = _f.moveFrame;
            if (Plays(_f, TakashiAbilities.VerdictMove) && t >= 3f) { Aim(3.15f, .5f, 2.3f, t < 84f ? 1.0f : 2.0f); _f.CombatAudio?.Hush(.45f, .10f); return true; }
            if (Plays(_f, TakashiAbilities.JudgmentsMove)) { Aim(3.15f, .5f, 2.3f, 2f); _f.CombatAudio?.Hush(.75f, .10f); return true; }
            if (Plays(_f, TakashiAbilities.ErasureMove) && t <= TakashiAbilities.ErasureTo) { Aim(2.75f, .5f, 1.75f, 3f); _f.CombatAudio?.Hush(.55f, .03f); return true; }
            return false;
        }
    }
}
