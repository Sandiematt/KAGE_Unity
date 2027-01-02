using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// What he goes straight into from what (<see cref="BossTuning.Chain"/>), once every phase's moves are there: a blitz of two or three in the first phase, a call and then himself out of it in the second, and in
    /// the last one boss's trap shut by another's. A move may have a string in one phase that names moves of another: an ability that is not of the phase he is in is passed over.
    /// </summary>
    public static partial class RemAbilities
    {
        static void RegisterStrings()
        {
            static void From(string id, params string[] next)
            {
                if (AbilityCatalog.Get(id) == null) return;
                var there = new List<string>();
                foreach (string n in next) if (AbilityCatalog.Get(n) != null) there.Add(n);
                if (there.Count > 0) BossTuning.Current.Chain(CorruptedRem.Id, id, there.ToArray());
            }

            // Whoever wants it, a string, an escape or his style: nothing begins whose blows would come down together with something else of his. (Those of the last phase ask it in RemAbilities.Finale.cs.)
            foreach (string id in AllIds)
            {
                if (Kits[Eclipse].Contains(id) || AbilityCatalog.Get(id) is not { } art) continue;
                var allowed = art.mayStart;
                art.mayStart = f => (allowed == null || allowed(f)) && RemMind.Peek(f)?.Fair(art.move) != false;
            }

            // ---- I, and what of it he still has in II
            From(ClawRend, QuadFlurry, KneeExecution, SpiderSweep, TwinImpale, VoidNodeBlitz);
            From(QuadFlurry, SpiderSweep, ChokeSlam, FlipCrush, GoblinBlink);
            From(ElbowRush, KneeExecution, ChokeSlam, ClawRend, MutantPunch);
            From(KneeExecution, MmaChain, FlyingKnee);
            From(SpiderSweep, FlipCrush, ClawRend, MmaChain);
            From(MmaChain, PhantomStep, Takedown, GoblinBlink);
            From(FlyingKnee, ElbowRush, QuadFlurry, ClawRend);
            From(FlipCrush, ClawRend, ChokeSlam);
            From(BackflipUpper, FlyingKnee, ClawRend);
            From(PhantomStep, QuadFlurry, ElbowRush, ClawRend);
            From(Headbutt, KneeExecution, ElbowRush);

            // ---- II: the call, and then he is somewhere else
            From(AriseWave, GoblinBlink, WispVolley, FlyingKnee);
            From(AriseStampede, GoblinBlink, PhantomStep, ShadowLeap);
            From(AriseAmbush, MutantPunch, ShadowLeap, FlyingKnee);
            From(GoblinBlink, QuadFlurry, TwinImpale);
            From(WispVolley, FlyingKnee, ShadowLeap, AriseAmbush);
            From(WispMaw, GoblinBlink, MutantPunch);
            From(MutantPunch, AriseWave, TwinImpale);
            From(ShadowLeap, AriseAmbush, ClawRend);
            From(TwinImpale, MutantPunch, PhantomStep, VoidBlinkFlurry);
            From(VoidRoar, AriseWave, AriseStampede, VoidThreads, EclipseVerdict);

            // ---- III: Raikon's cage, Takashi's threads across it, Akari's rings round what is left
            From(VoidSpearCage, VoidThreads, EclipsePrison);
            From(VoidThreads, EclipsePrison, VoidBlinkFlurry, HollowMirage);
            From(EclipsePrison, AbyssalGuillotine, VoidCyclone);
            From(VoidBlinkFlurry, VoidThreads, ShadowTitanClaw);
            From(EclipseVerdict, VoidNodeBlitz, VoidSpearCage);
            From(AbyssalGuillotine, ShatteredAbyss, TwinImpale);
            From(HollowMirage, VoidCyclone, ClawRend);
            From(VoidNodeBlitz, VoidThreads, TwinImpale);
            From(VoidCyclone, VoidRain, HollowMirage);
            From(HollowUpper, VoidBlinkFlurry, EclipseVerdict);
            From(EclipseCollapse, VoidNodeBlitz, FivefoldVerdict);
            From(ShatteredAbyss, VoidBlinkFlurry, VoidCyclone);
            From(VoidRain, VoidSpearCage, HollowMirage);
            From(FivefoldVerdict, EclipseCollapse, TwinImpale);
            From(ShadowTitanClaw, VoidRain, AbyssalGuillotine);
        }
    }

    /// <summary>
    /// The rule of a fair fight: whatever of his strikes by itself (a goblin's leap, a bolt, a ring that snaps shut) says on which frame it will (<see cref="Books"/>), and nothing else of his may strike within
    /// <see cref="Apart"/> frames of it. He begins no move that would break it (<see cref="Fair"/>), and what can wait asks for the first frame that is free (<see cref="FirstFree"/>).
    /// </summary>
    public sealed partial class RemMind
    {
        public const int Apart = 12;
        readonly List<(int frame, object by)> _books = new();

        /// <summary>Something of his strikes on this frame of the fight. <paramref name="by"/>: whose it is, so that it can be taken back.</summary>
        internal void Books(int at, object by)
        {
            for (int i = _books.Count - 1; i >= 0; i--) if (_books[i].frame < Now - Apart) _books.RemoveAt(i);
            _books.Add((at, by));
        }
        internal void Unbooks(object by)
        {
            for (int i = _books.Count - 1; i >= 0; i--) if (ReferenceEquals(_books[i].by, by)) _books.RemoveAt(i);
        }

        /// <summary>Nothing of his strikes within <see cref="Apart"/> frames of this one: neither what has been booked, nor a blow of the move he is in.</summary>
        internal bool Free(int at, object but = null) => FreeOfBooks(at, but) && FreeOfMove(at);

        bool FreeOfBooks(int at, object but)
        {
            foreach (var (frame, by) in _books) if (!(but != null && ReferenceEquals(by, but)) && Mathf.Abs(frame - at) < Apart) return false;
            return true;
        }

        bool FreeOfMove(int at)
        {
            if (!_f.IsAttacking || _f.move == null) return true;
            bool Clear(int first, int last)
            {
                if (last < _f.MoveTime) return true;
                int from = Now + Mathf.Max(0, _f.TicksUntil(first)), to = Now + Mathf.Max(0, _f.TicksUntil(last));
                return at <= from - Apart || at >= to + Apart;
            }
            foreach (var w in _f.move.hits) if (!Clear(w.from, w.to)) return false;
            var (shuts, open) = Grab(_f.move);
            return shuts < 0 || Clear(shuts, open);
        }

        /// <summary>The first frame from <paramref name="at"/> on that is free, at most <paramref name="within"/> later; -1 when there is none.</summary>
        internal int FirstFree(int at, int within = 90, object but = null)
        {
            for (int k = at; k <= at + within; k++) if (Free(k, but)) return k;
            return -1;
        }

        /// <summary>The frames a hand of his shuts on Kage: a grab has no window of its own to ask. What it holds then belongs to it until he lets go. (-1, -1) for any other move.</summary>
        static (int from, int to) Grab(MoveDef m) => m.id switch
        {
            RemAbilities.ChokeSlam => (26, 31), RemAbilities.Takedown => (22, 30), RemAbilities.ChokeHold => (0, 66), RemAbilities.TakedownSlam => (0, 36), _ => (-1, -1),
        };

        /// <summary>None of the blows of this move would come down together with what is booked already.</summary>
        internal bool Fair(MoveDef m)
        {
            if (m == null || _books.Count == 0) return true;
            float rate = Mathf.Max(.05f, _f.PlaybackRate);
            bool Clear(int first, int last)
            {
                int from = Now + Mathf.CeilToInt(first / rate), to = Now + Mathf.CeilToInt(last / rate);
                foreach (var (frame, _) in _books) if (frame > from - Apart && frame < to + Apart) return false;
                return true;
            }
            foreach (var w in m.hits) if (!Clear(w.from, w.to)) return false;
            var (shuts, open) = Grab(m);
            return shuts < 0 || Clear(shuts, open);
        }
    }
}
