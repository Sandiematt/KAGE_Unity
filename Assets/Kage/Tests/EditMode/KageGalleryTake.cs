using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// One staging of one of Kage's moves: how far off the foe has to stand for it to land, and on which frame of the screen each thing happens. A run with nothing
    /// drawn finds that out, and the pictures are taken in another just like it.
    /// </summary>
    internal sealed class KageGalleryTake
    {
        const int Longest = 420;
        const float FarOff = 11f, OffTheGround = 1.1f;

        public readonly MoveDef Move;
        public readonly float Apart;
        /// <summary>Frames of the screen, counted from the move's first: hit-stop counts too. -1 for what doesn't happen.</summary>
        public int Strike = -1, LastStrike = -1, End = -1;
        /// <summary>The frames his blows meet the foe, and the one the foe's blow is caught on by a stance.</summary>
        public readonly List<int> Meets = new();
        public int Catch = -1;
        public readonly List<(int at, string id)> Cues = new();

        /// <summary>The foe's blow into a stance, and the frame it is begun on: negative when it has to begin before the stance does.</summary>
        FoeBlow _against;
        int _againstAt;

        KageGalleryTake(MoveDef move, float apart) => (Move, Apart) = (move, apart);

        // ------------------------------------------------------------------------------------------------ playing it

        /// <summary>Plays the move and calls <paramref name="each"/> after every frame of the screen (0 is its first) until it returns false.</summary>
        /// <param name="guards">The foe guards. <paramref name="misses"/>: he is further off than anything of it gets.</param>
        public void Play(KageGalleryStage stage, float face, Func<int, bool> each, bool guards = false, bool misses = false, Action begin = null)
        {
            stage.Place(misses ? FarOff : Apart, face, settle: guards ? 26 : 14, foeHolds: guards ? "G" : "");
            for (int i = _against != null ? _againstAt : 0; i < 0; i++)
            {
                if (i == _againstAt) stage.Foe.StartMove(_against.move);
                stage.Step();
            }
            if (Move.airborne) KageGalleryStage.Put(stage.Kage, stage.Kage.Pos.x, OffTheGround);
            begin?.Invoke();
            stage.Kage.StartMove(Move);
            for (int i = 0; i < Longest; i++)
            {
                if (_against != null && i == _againstAt) stage.Foe.StartMove(_against.move);
                stage.Step();
                if (!each(i)) return;
            }
        }

        /// <summary>The distance at which the move lands: from where its blow gets to with nobody there, else the first of a few that works.</summary>
        public static KageGalleryTake Find(KageGalleryStage stage, MoveDef move)
        {
            bool shown = stage.Effects;
            stage.Effects = false;
            try
            {
                if (move.counterFrom >= 0 && stage.FoesBlow() is { } blow)
                {
                    // well into the window, so the open stance is seen
                    int at = Mathf.Min(move.counterTo, move.counterFrom + 7) - blow.lands;
                    foreach (int later in new[] { 0, 3, -3, 6 })
                    {
                        var caught = Rehearse(stage, move, blow.apart, blow, at + later);
                        if (caught.Catch >= 0) return caught;
                    }
                }
                var distances = new List<float>();
                bool throws = move.HasProjectile || move.extraThrows.Count > 0;
                if (move.isThrow) distances.Add(Mathf.Max(.7f, move.grabRange - .15f));
                else if (move.hits.Count > 0)
                {
                    float reach = Reach(stage, move);
                    foreach (float off in new[] { .25f, .5f, .8f }) distances.Add(Mathf.Clamp(reach - off, .75f, 5.4f));
                    distances.AddRange(new[] { 1.2f, .85f, 2f, 3f });
                }
                else if (throws) distances.AddRange(new[] { 3f, 2f });
                else distances.Add(2f);

                KageGalleryTake first = null;
                foreach (float apart in distances)
                {
                    var take = Rehearse(stage, move, apart);
                    first ??= take;
                    if (take.Meets.Count > 0 || move.hits.Count == 0 && !throws && !move.isThrow) return take;
                }
                return first;
            }
            finally { stage.Effects = shown; }
        }

        static KageGalleryTake Rehearse(KageGalleryStage stage, MoveDef move, float apart, FoeBlow against = null, int againstAt = 0)
        {
            var take = new KageGalleryTake(move, apart) { _against = against, _againstAt = againstAt };
            int now = -1, made = 0;          // -1: they are still taking their places
            Action<string, Fighter> cue = (id, owner) => { if (now >= 0 && owner == stage.Kage) take.Cues.Add((now, id)); };
            Action<Fighter, Fighter, HitResult> met = (by, to, result) =>
            {
                if (now < 0 || result == HitResult.Whiff) return;
                if (by != stage.Kage) { if (result == HitResult.Countered && take.Catch < 0) take.Catch = now; return; }
                if (take.Meets.Count == 0 || take.Meets[^1] != now) take.Meets.Add(now);
            };
            stage.Cue += cue;
            stage.Met += met;
            try
            {
                take.Play(stage, 1f, i =>
                {
                    var kage = stage.Kage;
                    now = i + 1;            // the events of the frame after this one carry the next number
                    int things = stage.Fight.Projectiles.Count(p => p.Owner == kage) + stage.Fight.Hazards.Count(h => h.Owner == kage);
                    if (kage.IsAttacking && kage.move.hits.Any(w => kage.moveFrame >= w.from && kage.moveFrame <= w.to) || things > made)
                    {
                        if (take.Strike < 0) take.Strike = i;
                        take.LastStrike = i;
                    }
                    made = Mathf.Max(made, things);
                    if (i < 2 || kage.IsAttacking || things > 0 || kage.PendingSilentCuts > 0) return true;
                    if (take.End < 0) take.End = i;
                    return i < take.End + 6;
                }, begin: () => now = 0);
            }
            finally
            {
                stage.Cue -= cue;
                stage.Met -= met;
            }
            if (take.End < 0) take.End = Longest;
            return take;
        }

        // Metres ahead of where he begins that the first window's weapon or limb gets to, with nobody in the way.
        static float Reach(KageGalleryStage stage, MoveDef move)
        {
            var window = move.hits[0];
            float from = 0f, far = float.MinValue;
            new KageGalleryTake(move, FarOff).Play(stage, 1f, i =>
            {
                var kage = stage.Kage;
                if (i == 0) from = kage.Pos.x;
                if (kage.move != move) return false;
                if (kage.moveFrame >= window.from && kage.moveFrame <= window.to) far = Mathf.Max(far, (ActTwoGalleryTake.Tip(kage, window).x - from) * kage.facing);
                return kage.moveFrame <= window.to;
            });
            return far == float.MinValue ? 1.3f : far;
        }

        // ------------------------------------------------------------------------------------------------ which moments

        /// <summary>
        /// The frames that tell the move, in order: the windup, the frame before the blow and the blow, what fades, each contact with the moments after it, what
        /// the cues begin, and then the widest gaps until there are <paramref name="count"/>.
        /// </summary>
        public List<int> Moments(int count)
        {
            var chosen = new List<int>();
            void Want(int at, int apart = 2)
            {
                if (at >= 0 && chosen.Count < count && chosen.All(c => Mathf.Abs(c - at) >= apart)) chosen.Add(at);
            }
            int strike = Strike >= 0 ? Strike : End / 2, last = Mathf.Max(strike, LastStrike, Meets.Count > 0 ? Meets[^1] : -1);
            if (Catch >= 0) { Want(Catch - 2); Want(Catch, 1); Want(Catch + 3); }
            // the windup and what fades first: a long string of blows must not push them out
            Want(strike / 2);
            Want(strike - 1);
            Want(strike, 1);
            Want(last + 10);
            Want(last + 20, 3);
            // blows of one string, not the ticks of one that burns
            int before = -100, contacts = Mathf.Clamp(Meets.Count, 1, 3);
            foreach (int at in Meets)
            {
                if (at - before < 5 || contacts-- <= 0) continue;
                before = at;
                Want(at, 1);
                Want(at + 2, 1);
                Want(at + 5);
            }
            Want(2);
            foreach (var (at, _) in Cues) if (chosen.Count < count - 1) Want(at + 1, 3);
            Want(last + 34, 4);
            Fill(chosen, count);
            return chosen;
        }

        /// <summary>Puts more frames into the widest gaps until there are <paramref name="count"/>, and puts them in order.</summary>
        public static void Fill(List<int> chosen, int count)
        {
            while (chosen.Count < count && chosen.Count > 1)
            {
                chosen.Sort();
                int widest = Enumerable.Range(1, chosen.Count - 1).OrderByDescending(i => chosen[i] - chosen[i - 1]).First();
                if (chosen[widest] - chosen[widest - 1] < 2) break;
                chosen.Add((chosen[widest] + chosen[widest - 1]) / 2);
            }
            chosen.Sort();
        }

        /// <summary>The beat a frame belongs to.</summary>
        public string Beat(int at)
        {
            if (Catch >= 0 && at < Strike) return at < Catch ? "stance" : "caught";
            foreach (int m in Meets) if (at >= m && at < m + 7) return "contact";
            int strike = Strike >= 0 ? Strike : End / 2;
            return at < strike ? "windup" : at <= LastStrike ? "strike" : at <= End ? "recovery" : "after";
        }

        /// <summary>The move he plays now and its own frame, or what else he does.</summary>
        public static string At(Fighter kage) => kage.IsAttacking ? $"{kage.move.id} {kage.moveFrame}/{kage.move.total}" : kage.state.ToString().ToLowerInvariant();
    }
}
