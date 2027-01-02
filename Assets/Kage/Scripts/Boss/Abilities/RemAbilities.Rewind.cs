using System.Collections.Generic;
using UnityEngine;
using static Kage.CorruptedRemMoves;

namespace Kage
{
    /// <summary>
    /// Time that stutters. <see cref="BlinkCancel"/>: he sticks fast in the middle of a string, and goes on behind Kage. <see cref="MemoryRewind"/>: a blow that Kage got out of has not been, and the one that comes
    /// in its place is another. <see cref="CorruptedFrames"/>: where he will be stands in the air before he is there. What he keeps in mind for it is a <see cref="RemMemory"/>.
    /// </summary>
    public static partial class RemAbilities
    {
        /// <summary>Metres he keeps from a wall wherever he puts himself.</summary>
        const float FromTheWall = .40f;
        /// <summary>A place on the floor he stands on, never in a wall or past the edge of a ledge.</summary>
        internal static float Standing(Fighter f, float x)
        {
            float lo = f.StandMin + FromTheWall, hi = f.StandMax - FromTheWall;
            return lo > hi ? (lo + hi) * .5f : Mathf.Clamp(x, lo, hi);
        }

        // ================================================================ Blink Cancel
        const int Sticks = 18, Goes = 24, Comes = 27;
        /// <summary>What a parry of the second cut takes of his guard, on top of what any parry does: a share of the whole.</summary>
        internal const float BlinkGuard = .18f;

        /// <summary>Blink Cancel: a cut, six frames stuck fast with a chime, and the second from behind. Whoever heard it parries: the parry turns him, and it costs Rem more than any other.</summary>
        static MoveDef FreezeAndBlink() => new MoveDef(BlinkCancel, "Blink Cancel", 68)
            .Key(7, One(Coiled().Chest(-20f), .04f, 1.10f, 200f), Ease.OutQuad).Key(11, One(Coiled().Chest(-23f), .00f, 1.10f, 204f))
            .Key(14, Point(Driven().Chest(-6f), 1.85f, 1.20f, 2f), Ease.OutExpo).Key(18, Point(Driven().Chest(-2f), 1.72f, 1.28f, 10f)).Key(26, Point(Driven().Chest(-2f), 1.72f, 1.28f, 10f)).Key(28, One(Coiled(), -.14f, 1.30f, 150f)).Key(34, One(Coiled(), -.18f, 1.32f, 154f))
            .Key(37, Point(Driven(), 1.85f, 1.25f, 4f), Ease.OutExpo).Key(43, Point(Driven(), 1.70f, 1.06f, -8f)).Key(56, Point(Driven(), 1.66f, 1.04f, -9f)).Key(68, Scars, Ease.InOutQuad)
            .Travel(6, 14, .35f).Vanish(Goes, Comes).Invuln(Goes, Comes).NoPush(Goes, Comes + 2)
            .Cut(14, 17, HitLevel.Mid, 8, 1.85f, 1.20f, sweep: -35f, last: false, push: .4f, stun: 14).Cut(37, 41, HitLevel.Mid, 10, 1.85f, 1.25f, sweep: 35f, down: true, posture: 1.6f)
            .Step(Comes, BehindHim).Mark(Sticks, RemCues.BlinkFreeze).Mark(Goes, RemCues.BlinkOut).Mark(Comes, RemCues.BlinkIn).Shines(14, 17).Shines(37, 41).Gust(37, new Vector2(8f, 1f), .18f).Sword();

        /// <summary>To the other side of Kage, a sword's length off and looking at him. With a wall at Kage's back he comes out where there is room, on his own side.</summary>
        static void BehindHim(Fighter f) => Beside(f, 1.20f);
        /// <summary>For whoever else of his goes through nothing: to the other side of Kage, or back to his own where a wall is. True when he is behind him.</summary>
        internal static bool Beside(Fighter f, float away)
        {
            var kage = f.opponent;
            if (kage == null) return false;
            float side = Mathf.Abs(kage.Pos.x - f.Pos.x) > .02f ? Mathf.Sign(kage.Pos.x - f.Pos.x) : f.facing, x = Standing(f, kage.Pos.x + side * away);
            bool behind = (x - kage.Pos.x) * side >= .70f;
            if (!behind) x = Standing(f, kage.Pos.x - side * away);
            f.Warp(new Vector2(x, f.Pos.y), kage.Pos.x);
            return behind;
        }

        // ================================================================ Memory Rewind
        /// <summary>At most once in so many seconds: in the second phase, and in the last.</summary>
        public const float RewindEvery = 14f, HollowRewindEvery = 12f;
        /// <summary>The frame after the overhead on which he knows that Kage got out of it.</summary>
        const int Knows = 34;
        /// <summary>Time runs back for so many frames of the second blow. Nothing touches him while it does.</summary>
        const int RunsBack = 18;

        static MoveDef _rewound;

        /// <summary>Memory Rewind: both hands over his head and magenta along the edge. No guard and no parry stops it. Taken, he stands open after it. Got out of, it has not been.</summary>
        static MoveDef Overhead() => new MoveDef(MemoryRewind, "Memory Rewind", 66)
            .Key(10, One(Tall(), .02f, 1.72f, 112f, -.04f, 1.62f), Ease.OutQuad).Key(22, One(Tall().Chest(15f), -.04f, 1.76f, 120f, -.10f, 1.66f))
            .Key(26, Point(Driven(), 1.60f, 1.50f, 18f, .30f, 1.20f), Ease.InCubic).Key(31, Point(Deep(), 1.80f, .70f, -17f, .34f, .80f), Ease.Linear).Key(50, Point(Deep(), 1.76f, .68f, -18f, .34f, .78f)).Key(66, Scars, Ease.InOutQuad)
            .Travel(14, 26, .50f)
            .Cut(26, 31, HitLevel.Overhead, 14, 1.80f, .70f, sweep: 75f, down: true, push: 2.4f, radius: .13f).NoStopping()
            .Step(1, Remembers).Step(Knows, MayGoBack).Mark(10, RemCues.RewindWarns).Shines(26, 31).Fx(30, 30, FxKind.Dust).Gust(26, new Vector2(3f, -12f), .22f).Sword();

        /// <summary>This is where he goes back to.</summary>
        internal static void Remembers(Fighter f) => RemMemory.Of(f)?.Here();

        static void MayGoBack(Fighter f) => GoesBack(f, _rewound, RewindEvery);

        /// <summary>
        /// Kage got out of the blow he is in: it has met nobody, and Kage stands near enough and on his own feet. Then, if the last time is long enough ago, <paramref name="into"/> begins, which opens with
        /// <see cref="RunsBackTo"/>. For a move that had <see cref="Remembers"/> on its first frame.
        /// </summary>
        internal static bool GoesBack(Fighter f, MoveDef into, float every)
        {
            var kage = f.opponent;
            if (into == null || kage == null || f.MoveConnected || !f.Grounded || RemMemory.Of(f) is not { Wound: not null } mind || !mind.MayRewind) return false;
            if (kage.state is FState.KO or FState.Down or FState.Launched or FState.Thrown or FState.Hitstun || Mathf.Abs(kage.Pos.x - f.Pos.x) > 4.5f) return false;
            mind.Rewinds(every);
            mind.Undoes = f.move?.id;
            f.StartMove(into);
            return true;
        }

        /// <summary>The first frames of a blow that comes in the place of another: he goes back along the deck to where he wound that up, out of reach until he is there, and looks for Kage.</summary>
        internal static MoveDef RunsBackTo(this MoveDef m, int frames)
        {
            m.Invuln(0, frames).NoPush(0, frames);
            for (int i = 1; i <= frames; i++)
            {
                int at = i;
                m.Step(at, f => RemMemory.Of(f)?.Back(at, frames));
            }
            return m;
        }

        /// <summary>The same blow backwards, and then the other one, along the deck. It is steel: it can be jumped, guarded low and parried.</summary>
        static MoveDef LowInstead() => new MoveDef(Rewound, "Memory Rewind", 74)
            .Key(2, Point(Deep(), 1.76f, .68f, -18f, .34f, .78f)).Key(8, Point(Driven(), 1.50f, 1.50f, 18f, .30f, 1.20f), Ease.Linear).Key(18, One(Tall().Chest(15f), -.04f, 1.76f, 120f, -.10f, 1.66f), Ease.Linear)
            .Key(24, One(Deep(), -.14f, .94f, 190f), Ease.InOutQuad).Key(31, One(Deep().Hip(0f, -.44f, -2f), -.18f, .84f, 190f))
            .Key(34, Point(Deep().Hip(.08f, -.48f, -8f), 1.75f, .25f, -4f), Ease.OutExpo).Key(41, Point(Deep().Hip(.08f, -.48f, -8f), 1.70f, .26f, -4f)).Key(58, Point(Deep(), 1.64f, .30f, -5f)).Key(74, Scars, Ease.InOutQuad)
            .Cut(34, 38, HitLevel.Low, 10, 1.75f, .25f, down: true, posture: 1.6f, push: 1.6f)
            .RunsBackTo(RunsBack).Shines(34, 38).Fx(34, 34, FxKind.Dust).Gust(34, new Vector2(10f, -1f), .2f).Sword();

        // ================================================================ Corrupted Frames
        const int FirstPin = 8, SecondPin = 16, FirstSnap = 29, SecondSnap = 47, SnapLasts = 6;
        public const float SnapLine = 3.20f;

        /// <summary>
        /// Corrupted Frames: a ghost of him stands at the end of the line he will go along, and a second one where he goes from there. Then he does, and cuts whoever is on either line. They stay where they were pinned,
        /// whatever Kage does.
        /// </summary>
        static MoveDef TwoLines()
        {
            var m = new MoveDef(CorruptedFrames, "Corrupted Frames", 86)
                .Key(8, One(Wide(), .10f, 1.10f, 170f, -.20f, 1.00f), Ease.OutQuad).Key(20, One(Deep(), -.12f, 1.02f, 186f, -.10f, .96f), Ease.InOutQuad).Key(28, One(Deep().Hip(-.06f, -.38f, 6f), -.16f, 1.00f, 188f, -.14f, .96f))
                .Key(32, Point(Driven(), 1.80f, 1.20f, 2f), Ease.OutExpo).Key(37, Point(Driven().Chest(-4f), 1.68f, 1.26f, 10f)).Key(44, One(Deep(), -.14f, 1.02f, 188f, -.12f, .96f), Ease.InOutQuad)
                .Key(50, Point(Driven(), 1.80f, 1.20f, 2f), Ease.OutExpo).Key(56, Point(Driven().Chest(-4f), 1.68f, 1.26f, 10f)).Key(72, Point(Driven().Chest(-4f), 1.64f, 1.26f, 11f)).Key(86, Scars, Ease.InOutQuad)
                .Cut(32, 35, HitLevel.Mid, 9, 1.80f, 1.20f, last: false, push: .3f, inside: -1.9f, stun: 12).Cut(50, 53, HitLevel.Mid, 9, 1.80f, 1.20f, down: true, posture: 1.5f, push: 2.0f, inside: -1.9f)
                .NoPush(FirstSnap - 1, SecondSnap + SnapLasts + 1).Step(FirstPin, f => Pins(f, false)).Step(SecondPin, f => Pins(f, true)).Step(40, TurnsToSecond)
                .Mark(FirstSnap, RemCues.GhostSnap).Mark(SecondSnap, RemCues.GhostSnap).Shines(32, 35).Shines(50, 53).Sword();
            for (int i = 1; i <= SnapLasts; i++)
            {
                float u = i / (float)SnapLasts;
                m.Step(FirstSnap + i - 1, f => Along(f, false, u)).Step(SecondSnap + i - 1, f => Along(f, true, u));
            }
            return m;
        }

        /// <summary>A line is settled and shown. The first goes through where Kage stands; the second comes back through him, or goes on where he is further off than the first is long.</summary>
        static void Pins(Fighter f, bool second)
        {
            if (RemMemory.Of(f) is not { } mind) return;
            if (!second)
            {
                mind.Lines = (f.Pos.x, Standing(f, f.Pos.x + f.facing * SnapLine), f.Pos.x);
                Ghost(f, mind.Lines.from, mind.Lines.first, FirstSnap - FirstPin);
                return;
            }
            float side = f.facing, on = Standing(f, mind.Lines.first + side * SnapLine), back = Standing(f, mind.Lines.first - side * SnapLine);
            bool past = f.opponent != null && (f.opponent.Pos.x - mind.Lines.first) * side > .3f && (on - mind.Lines.first) * side > SnapLine * .5f;
            mind.Lines.second = past ? on : back;
            Ghost(f, mind.Lines.first, mind.Lines.second, SecondSnap - SecondPin);
        }

        static void Ghost(Fighter f, float from, float to, int frames)
        {
            if (f.PresentsCombat) EffectCues.Play(RemCues.GhostPin, new Vector2(to, f.Pos.y), new CueArgs { owner = f, dir = new Vector2(to - from, 0f), scale = 1f, seconds = frames / 60f });
        }

        static void TurnsToSecond(Fighter f)
        {
            if (RemMemory.Of(f) is { } mind && Mathf.Abs(mind.Lines.second - f.Pos.x) > .05f) f.SetFacing(Mathf.Sign(mind.Lines.second - f.Pos.x), true);
        }

        /// <summary>The first frame of a line.</summary>
        static bool Passes(float u) => u < 1.5f / SnapLasts;

        static void Along(Fighter f, bool second, float u)
        {
            if (RemMemory.Of(f) is not { } mind) return;
            if (!second && Passes(u)) mind.Lines.from = f.Pos.x;        // Kage may have pushed him a hand's breadth since it was pinned; where it ends stays
            var (from, to) = second ? (mind.Lines.first, mind.Lines.second) : (mind.Lines.from, mind.Lines.first);
            f.Warp(new Vector2(Mathf.Lerp(from, to, u), f.Pos.y));
        }

        // ================================================================ his kit
        static partial void RegisterRewind()
        {
            _rewound = GonryuCues.Beats(LowInstead(), 32);
            Art(Siphon, FreezeAndBlink(), 12, 4.2, .3f, 2.2f, .7f).weight = 1.2f;
            Art(Siphon, Overhead(), 24, 6.0, .3f, 2.2f, .6f);
            Art(Siphon, TwoLines(), FirstSnap, 8.0, .9f, 4.6f, .5f);
        }

        /// <summary>A phase or a round begins: nothing of his hangs, lies or flies any more. After a round he remembers nothing either.</summary>
        static partial void BrokenTimeEnters(Fighter f, int phase)
        {
            if (f == null || f.ctx == null) return;
            RemMemory.Clear(f);
            // made here, before he needs it: it has to have heard what his first blow met
            RemMemory.Of(f).Forgets(phase == Half);
        }

        // ================================================================ what he goes straight into
        static partial void RegisterStrings()
        {
            void From(string id, params string[] next)
            {
                // a string names only what is there
                if (AbilityCatalog.Get(id) == null) return;
                var there = System.Array.FindAll(next, n => AbilityCatalog.Get(n) != null);
                if (there.Length > 0) BossTuning.Current.Chain(CorruptedRem.Id, id, there);
            }
            // ---- family steel and the claw
            From(SwallowRush, ArmadaSweep, CrescentVault, HollowSnare, HiltCheck);
            From(SplitDiscipline, SwallowRush, HiltCheck);
            From(CrescentVault, SwallowRush, SplitDiscipline);
            From(ArmadaSweep, SplitDiscipline, CrescentVault);
            From(HiltCheck, ThunderStep, HollowEchoCut, SplitDiscipline, HollowSnare);
            From(ClawRiposte, HollowSnare, CrescentVault);
            // ---- the scars
            From(ThunderStep, HollowEchoCut, BlinkCancel, MemoryRewind);
            From(HollowEchoCut, ThunderStep, MemoryRewind);
            From(BlinkCancel, ThunderStep, HiltCheck, VioletSkyfall);
            From(MemoryShards, CorruptedFrames, ThunderStep, VioletSkyfall);
            From(CorruptedFrames, HollowEchoCut, BlinkCancel);
            From(GlitchPush, MemoryShards, VioletSkyfall, CorruptedFrames);
            HollowStrings(From);
        }
    }

    /// <summary>
    /// What he keeps in mind beside the move he is in, one for each Rem and fight: where he wound up the blow that may be undone and when he last undid one, the lines his ghosts are pinned on, the volley that
    /// flies, and what his last blow met. It hears the fight and puts everything of his away when somebody has won: bosses are not cleared by <see cref="PhaseController"/>.
    /// </summary>
    internal sealed class RemMemory : ILateTick
    {
        readonly Fighter _f;
        readonly FightContext _ctx;
        int _rewindAt, _metFrame = -1, _metWindow;
        string _metBy;
        float _owes;
        Fighter _owesTo;
        Vector2 _from;

        /// <summary>Where he wound up, on the floor he stood on; null when nothing may be undone.</summary>
        internal float? Wound { get; private set; }
        /// <summary>Corrupted Frames: where he starts, where the first line ends, and the second.</summary>
        internal (float from, float first, float second) Lines;
        /// <summary>The three shards in the air, whoever of them is left (RemAbilities.Siphon.cs).</summary>
        internal object Volley;
        /// <summary>The move he last took back: what runs backwards is drawn from that one (SpriteSplices.CrushRewound).</summary>
        internal string Undoes;

        RemMemory(Fighter f)
        {
            (_f, _ctx) = (f, f.ctx);
            _ctx.LateTicks.Add(this);
            _ctx.Events.Published += Hears;
        }

        internal static RemMemory Peek(Fighter f)
        {
            if (f?.ctx != null) foreach (var t in f.ctx.LateTicks) if (t is RemMemory m && m._f == f) return m;
            return null;
        }
        /// <summary>His, made when it is first asked for; null outside a fight.</summary>
        internal static RemMemory Of(Fighter f) => f?.ctx == null ? null : Peek(f) ?? new RemMemory(f);

        int Now => _ctx.Clock.Frame;

        /// <summary>A phase begins, or with <paramref name="round"/> a round: then a blow can be undone again at once.</summary>
        internal void Forgets(bool round)
        {
            (Wound, Volley, _owes, _owesTo, _metBy, _metFrame) = (null, null, 0f, null, null, -1);
            if (round) _rewindAt = 0;
        }

        // ---------------------------------------------------------------- time back
        internal void Here()
        {
            Wound = _f.Pos.x;
            if (_f.PresentsCombat) EffectCues.Play(RemCues.TimeKept, _f.Pos, new CueArgs { owner = _f, dir = new Vector2(_f.facing, 0f), scale = 1f });
        }
        internal bool MayRewind => Now >= _rewindAt;
        internal void Rewinds(float every) => _rewindAt = Now + Mathf.RoundToInt(every * 60f);

        /// <summary>Frame <paramref name="at"/> of the <paramref name="frames"/> he takes to where he wound up. He stays on the deck he is on, and looks at Kage once he is there.</summary>
        internal void Back(int at, int frames)
        {
            if (Wound is not { } x) return;
            x = RemAbilities.Standing(_f, x);
            if (at <= 1)
            {
                _from = _f.Pos;
                if (_f.PresentsCombat) EffectCues.Play(RemCues.RewindRuns, _f.Pos, new CueArgs { owner = _f, dir = new Vector2(x - _from.x, 0f), scale = 1f, seconds = frames / 60f });
            }
            bool there = at >= frames;
            _f.Warp(new Vector2(Mathf.Lerp(_from.x, x, at / (float)frames), _f.Pos.y), there && _f.opponent != null ? _f.opponent.Pos.x : float.NaN);
            if (!there) return;
            Wound = null;
            if (_f.PresentsCombat) EffectCues.Play(RemCues.RewindEnds, _f.Pos, new CueArgs { owner = _f, dir = new Vector2(_f.facing, 0f), scale = 1f });
        }

        // ---------------------------------------------------------------- what he hears
        /// <summary>A blow of his of this move has met somebody on this frame or the few before it, however it was answered.</summary>
        internal bool JustMet(string move, int window) => _metBy == move && _metWindow == window && Now - _metFrame <= 4;

        void Hears(CombatEvent e)
        {
            if (_f == null) return;
            switch (e.Type)
            {
                // the rings have shut on a blow: the magenta of the heel shows while the fight still stands for the catch, and not after it
                case CombatEventType.MoveStarted when e.Source == _f && e.MoveId == RemAbilities.ReversalHeel && _f.PresentsCombat:
                    EffectCues.Play(RemCues.ClawWarns, _f.Pos + Vector2.up, new CueArgs { owner = _f, dir = new Vector2(_f.facing, 0f), scale = 1f });
                    break;
                case CombatEventType.KnockedOut when e.Target == _f || e.Target == _f.opponent: Over(); break;
                case CombatEventType.Hit or CombatEventType.Blocked or CombatEventType.Parried or CombatEventType.PerfectDodged or CombatEventType.Countered when e.Source == _f:
                    (_metBy, _metWindow, _metFrame) = (e.MoveId, e.Window, Now);
                    // the blow out of nowhere, turned aside: he has given himself up for it. Taken in the late tick, when the parry itself is done with
                    if (e.Type is CombatEventType.Parried or CombatEventType.Countered && e.MoveId == RemAbilities.BlinkCancel && e.Window == 1) (_owes, _owesTo) = (_f.PostureMax * RemAbilities.BlinkGuard, e.Target);
                    break;
            }
        }

        void Over()
        {
            Clear(_f);
            Forgets(false);
        }

        public void LateTick()
        {
            if (_f == null || _f.ctx == null || _owes <= 0f) return;
            var (owes, to) = (_owes, _owesTo);
            (_owes, _owesTo) = (0f, null);
            if (_f.state == FState.KO) return;
            _f.AddPosture(owes, to, RemAbilities.BlinkCancel);
            _f.FlushGuardBreak();
        }

        /// <summary>Nothing of his lies on the deck, hangs in the air or flies any more. What is striking on this very frame may be what has won it for him: it ends by itself, and has nobody left to strike.</summary>
        internal static void Clear(Fighter f)
        {
            if (f?.ctx == null) return;
            bool won = f.opponent != null && f.opponent.state == FState.KO;
            foreach (var h in new List<Hazard>(f.ctx.Hazards)) if (h != null && h.Owner == f && !(won && h.Phase == HazardPhase.Strike)) h.Kill();
            foreach (var p in new List<Projectile>(f.ctx.Projectiles)) if (p != null && p.Owner == f) p.Kill();
        }
    }
}
