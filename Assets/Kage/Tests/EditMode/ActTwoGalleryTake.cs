using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// What Kage does while a move is photographed: he stands in it, guards it, stands further off than anything of it gets, breaks it off with a heavy blow, or
    /// strikes a light one into the window of a stance that catches it.
    /// </summary>
    internal enum Against { Stands, Guards, Away, Breaks, Strikes }

    /// <summary>A move of a character and the boss phase it belongs to.</summary>
    internal sealed class GalleryMove
    {
        public MoveDef move;
        public int phase;
        /// <summary>It opens its phase.</summary>
        public bool enters;

        public bool Strikes => move.hits.Count > 0;
        /// <summary>It waits for a blow of Kage's and answers it.</summary>
        public bool Catches => move.counterFrom >= 0;
        public bool Casts => move.HasProjectile || move.extraThrows.Count > 0 || move.hazard != null || move.extraHazards.Count > 0;

        /// <summary>Everything a fighter can play, each move once, in the first phase that has it.</summary>
        public static List<GalleryMove> Of(Fighter f)
        {
            var all = new List<GalleryMove>();
            void Add(MoveDef m, int phase, bool enters = false)
            {
                if (m != null && all.All(a => a.move != m)) all.Add(new GalleryMove { move = m, phase = phase, enters = enters });
            }
            int phases = f.Phases?.Count ?? 1;
            foreach (string id in f.AbilityIds)
            {
                int first = 0;
                for (int p = phases - 1; p >= 0; p--)
                    if (f.Phases?.Boss.phases[p].abilities is not { } own || Array.IndexOf(own, id) >= 0) first = p;
                Add(f.AbilityMove(id), first);
            }
            if (f.Phases != null && f.CharacterId is Kuroe.Id or Garan.Id or Hisame.Id or Shiden.Id)
            {
                for (int p = 0; p < phases; p++)
                {
                    f.Phases.JumpTo(p);
                    foreach (var b in new[] { Btn.P, Btn.K, Btn.S })
                        for (int fwd = -1; fwd <= 1; fwd++)
                            for (int dy = -1; dy <= 1; dy++)
                                foreach (var air in new[] { false, true })
                                    Add(f.moves.Select(b, fwd, dy, air, f), p);
                }
                f.Phases.JumpTo(0);
            }
            foreach (var m in f.moves.All) Add(m, 0);       // after the abilities: a move that is both belongs to the phase that has the ability
            for (int p = 0; p < phases; p++)
            {
                f.Phases?.JumpTo(p);
                foreach (var m in all.Where(a => a.phase <= p).ToArray()) Add(m.move.variantFor?.Invoke(f), p);
                if (p > 0) Add(f.Phases.Boss.phases[p].enterMove, p, true);
                if (f.Phases != null) Add(f.Phases.Boss.phases[p].lastStand, p);
            }
            f.Phases?.JumpTo(0);
            Add(f.Style?.riposte, 0);
            for (int i = 0; i < all.Count; i++)
                foreach (var next in new[] { all[i].move.then, all[i].move.onContact, all[i].move.counterAnswer, all[i].move.braceAnswer }) Add(next, all[i].phase);
            return all;
        }

        public static bool Named(MoveDef move, string name)
        {
            bool Same(string a) => string.Equals(a, name, StringComparison.OrdinalIgnoreCase);
            return Same(move.id) || Same(move.display) || Same(move.id.Substring(move.id.LastIndexOf('.') + 1));
        }
    }

    /// <summary>
    /// One staging of one move: where the two stand so that it lands, and on which frame of the screen each thing happens. A first run with nothing drawn finds
    /// that out, and the pictures are taken in a second one just like it.
    /// </summary>
    internal sealed class ActTwoGalleryTake
    {
        const int Longest = 420;

        public readonly GalleryMove Of;
        public readonly float Apart;
        /// <summary>Frames of the screen, counted from the move's first: hit-stop counts too.</summary>
        public int Strike = -1, LastStrike = -1, End = -1;
        public readonly List<(int at, string id)> Cues = new();
        public readonly List<int> Meets = new();
        /// <summary>The first and the last frame anything he threw or laid was there; -1 for a move that makes nothing.</summary>
        public int Made = -1, Gone = -1;

        // ---- a stance that catches (GalleryMove.Catches) ----
        /// <summary>The blow it catches, and the frame Kage begins it on: negative when he has to begin before the stance does.</summary>
        public MoveDef Blow;
        public int BlowAt;
        /// <summary>The frame the stance has it; -1 when none of Kage's light blows was caught.</summary>
        public int Catch = -1;
        /// <summary>The frame its window opens.</summary>
        public int Opens = -1;

        ActTwoGalleryTake(GalleryMove of, float apart) => (Of, Apart) = (of, apart);

        /// <summary>The move from here, with Kage doing what is asked and beginning his blow in time for the stance.</summary>
        public void Run(ActTwoGalleryStage stage, float face, Against against, Func<int, bool> each, int breakAt = 0) =>
            Play(stage, Of, Apart, face, against, each, breakAt, null, against == Against.Strikes ? Blow : null, BlowAt);

        /// <summary>What Kage does when nothing else is asked: he strikes into a stance and stands in everything else.</summary>
        public Against Plainly => Catch >= 0 ? Against.Strikes : Against.Stands;

        /// <summary>The distance at which the move lands: from where its blow gets to when nobody is there, else the first of a few that works.</summary>
        public static ActTwoGalleryTake Find(ActTwoGalleryStage stage, GalleryMove of)
        {
            var move = of.move;
            if (of.Catches) return Caught(stage, of);
            var distances = new List<float>();
            if (move.isThrow) distances.Add(Mathf.Max(.7f, move.grabRange - .15f));
            else if (of.Strikes)
            {
                float reach = Reach(stage, of);
                distances.Add(Mathf.Clamp(reach - .2f, .75f, 5.4f));
                distances.Add(Mathf.Clamp(reach - .6f, .75f, 5.4f));
                distances.AddRange(new[] { 1.1f, 2.2f, 3.4f });
            }
            else if (of.Casts) distances.AddRange(new[] { 3.2f, 2.2f, 1.2f });
            else distances.Add(2.2f);

            ActTwoGalleryTake first = null;
            foreach (float apart in distances)
            {
                var take = Rehearse(stage, of, apart);
                first ??= take;
                if (take.Meets.Count > 0) return take;
                if (!of.Strikes && !of.Casts && !move.isThrow) return take;
            }
            return first;
        }

        /// <summary>The same move with Kage far off, so that nothing of it meets him and what he throws ends by itself.</summary>
        public static ActTwoGalleryTake Missing(ActTwoGalleryStage stage, GalleryMove of) => Rehearse(stage, of, ActTwoGalleryStage.FarOff, Against.Away);

        /// <summary>
        /// A stance and a light blow of Kage's that lands while it is open. Light, because some stances let a heavy one through and every one catches a light one.
        /// It is timed from how long each of them takes alone.
        /// </summary>
        static ActTwoGalleryTake Caught(ActTwoGalleryStage stage, GalleryMove of)
        {
            var move = of.move;
            var frames = new List<int>();       // the stance's own frame after each frame of the screen
            stage.Effects = false;
            try
            {
                Play(stage, of, 2.6f, -1f, Against.Stands, i =>
                {
                    if (stage.Foe.move != move) return false;
                    frames.Add(stage.Foe.moveFrame);
                    return stage.Foe.moveFrame <= move.counterTo;
                });
            }
            finally { stage.Effects = true; }
            int open = Mathf.Max(0, frames.FindIndex(f => f >= move.counterFrom)), shut = Mathf.Max(open, frames.FindLastIndex(f => f <= move.counterTo));
            foreach (var blow in LightBlows(stage.Hero).Take(4))
                foreach (float apart in new[] { 1.2f, 1f, 1.45f, .85f })
                {
                    int lands = Lands(stage, blow, apart, of.phase);
                    if (lands < 0) continue;
                    // not at once, so the open stance is seen, and not so late that it closes
                    foreach (float part in new[] { .4f, .2f, .7f })
                    {
                        var take = Rehearse(stage, of, apart, Against.Strikes, blow, Mathf.RoundToInt(Mathf.Lerp(open + 1, shut, part)) - lands);
                        take.Opens = open;
                        if (take.Catch >= 0) return take;
                    }
                }
            ActTwoGalleryStage.Notes.Add($"no light blow of Kage's was caught by {move.id}, so its pictures show the stance alone");
            var alone = Rehearse(stage, of, 2.2f);
            alone.Opens = open;
            return alone;
        }

        /// <summary>Kage's blows that any guard, parry or stance can deal with, his plain cut first, those of the blade before fist and foot.</summary>
        static IEnumerable<MoveDef> LightBlows(Fighter hero)
        {
            var plain = new[] { hero.moves.Select(Btn.S, 0, 0, false, hero), hero.moves.Select(Btn.S, -1, 0, false, hero), hero.moves.Select(Btn.P, 0, 0, false, hero) };
            return plain.Concat(hero.moves.All.OrderBy(m => m.hits.Count > 0 ? m.hits[0].from : 0)).Where(m => m != null && m.hits.Count > 0 && !m.isThrow && !m.airborne && m.counterFrom < 0 &&
                m.hits.All(h => !h.heavy && !h.breaksWeapon && !h.unguardable && !h.launch && h.level is HitLevel.High or HitLevel.Mid)).Distinct().OrderByDescending(m => m.hits[0].sword);
        }

        /// <summary>Frames of the screen from the start of a blow of Kage's until it meets a foe who only stands there; -1 when it doesn't from here.</summary>
        static int Lands(ActTwoGalleryStage stage, MoveDef blow, float apart, int phase)
        {
            int met = -1;
            Action<Fighter, Fighter, HitResult> hit = (by, _, _) => { if (by == stage.Hero) met = Mathf.Max(met, 0); };
            stage.Effects = false;
            try
            {
                stage.Place(apart, -1f, phase);
                stage.Met += hit;
                stage.Hero.StartMove(blow);
                for (int i = 0; i < blow.total; i++)
                {
                    stage.Step();
                    if (met >= 0) return i;
                }
                return -1;
            }
            finally { stage.Met -= hit; stage.Effects = true; }
        }

        static ActTwoGalleryTake Rehearse(ActTwoGalleryStage stage, GalleryMove of, float apart, Against against = Against.Stands, MoveDef blow = null, int blowAt = 0)
        {
            var take = new ActTwoGalleryTake(of, apart) { Blow = blow, BlowAt = blowAt };
            int now = -1, made = 0;          // -1: they are still taking their places
            Action<string, Fighter> cue = (id, owner) => { if (now >= 0 && owner == stage.Foe) take.Cues.Add((now, id)); };
            Action<Fighter, Fighter, HitResult> met = (by, to, result) =>
            {
                if (now < 0 || result == HitResult.Whiff) return;
                if (result == HitResult.Countered && to == stage.Foe && take.Catch < 0) take.Catch = now;
                if (take.Meets.Count == 0 || take.Meets[^1] != now) take.Meets.Add(now);
            };
            stage.Effects = false;
            stage.Cue += cue;
            stage.Met += met;
            try
            {
                Play(stage, of, apart, -1f, against, i =>
                {
                    var foe = stage.Foe;
                    // the events of the frame after this one carry the next number
                    now = i + 1;
                    int things = stage.Fight.Projectiles.Count(p => p.Owner == foe) + stage.Fight.Hazards.Count(h => h.Owner == foe);
                    bool live = foe.IsAttacking && foe.move.hits.Any(w => foe.moveFrame >= w.from && foe.moveFrame <= w.to) || things > made;
                    made = Mathf.Max(made, things);
                    if (things > 0) { take.Gone = i; if (take.Made < 0) take.Made = i; }
                    if (live)
                    {
                        if (take.Strike < 0) take.Strike = i;
                        take.LastStrike = i;
                    }
                    if (foe.IsAttacking || things > 0) return true;
                    if (i < 2) return true;
                    if (take.End < 0) take.End = i;
                    return i < take.End + 6;
                }, 0, () => now = 0, blow, blowAt);
            }
            finally
            {
                stage.Cue -= cue;
                stage.Met -= met;
                stage.Effects = true;
            }
            if (take.End < 0) take.End = Longest;
            return take;
        }

        /// <summary>Plays the move and calls <paramref name="each"/> after every frame of the screen (0 is its first) until it returns false.</summary>
        /// <param name="breakAt">With <see cref="Against.Breaks"/>: the frame Kage's blow comes. One the move shrugs off is tried again on the next.</param>
        /// <param name="begin">Called as the move starts, with both in their places.</param>
        /// <param name="blow">With <see cref="Against.Strikes"/>: Kage's blow, and in <paramref name="blowAt"/> the frame he begins it on.</param>
        public static void Play(ActTwoGalleryStage stage, GalleryMove of, float apart, float face, Against against, Func<int, bool> each, int breakAt = 0,
            Action begin = null, MoveDef blow = null, int blowAt = 0)
        {
            var move = of.move;
            if (against == Against.Away) stage.Place(ActTwoGalleryStage.FarOff, face, of.phase, nearer: 1.1f);
            else stage.Place(apart, face, of.phase, guard: against == Against.Guards);
            Fighter foe = stage.Foe, hero = stage.Hero;
            for (int i = blow != null ? blowAt : 0; i < 0; i++)
            {
                if (i == blowAt) hero.StartMove(blow);
                stage.Step();
            }
            if (move.airborne) foe.rb.position = foe.transform.position = new Vector2(foe.Pos.x, 1.1f);
            begin?.Invoke();
            foe.StartMove(move);
            bool broken = false;
            for (int i = 0; i < Longest; i++)
            {
                if (blow != null && i == blowAt) hero.StartMove(blow);
                if (against == Against.Breaks && !broken && i >= breakAt && i < breakAt + 40) broken = Break(hero, foe);
                stage.Step();
                if (!each(i)) return;
            }
        }

        /// <summary>
        /// Kage strikes the foe on his guard, or as he raises it to parry, and <paramref name="each"/> is called from the frame they meet on (0) until it returns
        /// false. False when none of his light blows was blocked or parried.
        /// </summary>
        public static bool Defends(ActTwoGalleryStage stage, int phase, float face, bool parries, Func<int, bool> each)
        {
            var wanted = parries ? HitResult.Parried : HitResult.Blocked;
            HitResult? result = null;
            Action<Fighter, Fighter, HitResult> met = (by, _, what) => { if (by == stage.Hero) result ??= what; };

            // From the blow's start: the frame they met on, or -1. Shows itself when it is given somebody to show it to.
            int Play(MoveDef blow, float apart, int lands, Func<int, bool> show)
            {
                stage.Place(apart, face, phase);
                result = null;
                if (!parries) { stage.Foe.input = stage.Still(stage.Foe, "G"); for (int i = 0; i < 24; i++) stage.Step(); }
                stage.Hero.StartMove(blow);
                int at = -1;
                for (int i = 0; i < Longest; i++)
                {
                    // a parry is a guard raised a moment before the blow
                    if (parries && i == Mathf.Max(0, lands - 3)) stage.Foe.input = stage.Still(stage.Foe, "G");
                    stage.Step();
                    if (at < 0 && result == wanted) at = i;
                    if (at < 0 && (result != null || i > blow.total)) return -1;
                    if (at >= 0 && (show == null || !show(i - at))) return at;
                }
                return at;
            }

            stage.Met += met;
            try
            {
                foreach (var blow in LightBlows(stage.Hero).Take(4))
                    foreach (float apart in new[] { 1.2f, 1f, 1.45f, .85f })
                    {
                        int lands = Lands(stage, blow, apart, phase);
                        if (lands < 0) continue;
                        stage.Effects = false;
                        int at = Play(blow, apart, lands, null);
                        stage.Effects = true;
                        if (at < 0) continue;
                        Play(blow, apart, lands, each);
                        return true;
                    }
                return false;
            }
            finally { stage.Met -= met; stage.Effects = true; }
        }

        static bool Break(Fighter by, Fighter foe)
        {
            var w = new HitWindow { dmg = 1, level = HitLevel.Mid, stun = 26, kb = new Vector2(1.6f, 0f), heavy = true, sword = true, points = new[] { HitPoint.Blade } };
            var result = foe.ReceiveHit(new HitInfo
            {
                attacker = by, w = w, dmg = 1, kb = new Vector2(w.kb.x * by.facing, 0f), contact = foe.Pos + Vector2.up * 1.1f, moveId = "gallery", window = -1,
            });
            return result == HitResult.Hit && !foe.IsAttacking || result == HitResult.Countered;       // a stance has it: no second one
        }

        // Metres ahead of where he begins that the first window's weapon or limb gets to, with nobody in the way.
        static float Reach(ActTwoGalleryStage stage, GalleryMove of)
        {
            var window = of.move.hits[0];
            float from = 0f, far = float.MinValue;
            stage.Effects = false;
            try
            {
                Play(stage, of, ActTwoGalleryStage.FarOff, -1f, Against.Away, i =>
                {
                    var foe = stage.Foe;
                    if (i == 0) from = foe.Pos.x;
                    if (foe.move != of.move) return false;
                    if (foe.moveFrame >= window.from && foe.moveFrame <= window.to) far = Mathf.Max(far, (Tip(foe, window).x - from) * foe.facing);
                    return foe.moveFrame <= window.to;
                });
            }
            finally { stage.Effects = true; }
            return far == float.MinValue ? 1.3f : far;
        }

        /// <summary>Where the skeleton's weapon or limb ends now, in the world: the furthest of the window's points.</summary>
        public static Vector2 Tip(Fighter f, HitWindow w)
        {
            Vector2 best = f.Pos;
            float far = float.MinValue;
            foreach (var point in w.points)
            {
                Vector2 at = point switch
                {
                    HitPoint.Blade when w.chainWhip => f.ActiveWeaponTipWorld(w),
                    HitPoint.Blade => f.rig.World(B.Sword, Vector2.Lerp(f.BladeBaseLocal, f.BladeTipLocal, w.bladeTo)),
                    HitPoint.BladeN => f.rig.World(B.HandN, f.NearBladeTipLocal),
                    HitPoint.Hilt => f.rig.World(B.HandF, f.def.hiltLocal),
                    HitPoint.FootN or HitPoint.ShinN => f.rig.World(B.FootN, f.def.footTipLocal),
                    HitPoint.FootF or HitPoint.ShinF => f.rig.World(B.FootF, f.def.footTipLocal),
                    HitPoint.Fist => f.rig.World(B.HandN, f.def.fistLocal),
                    HitPoint.FistF => f.rig.World(B.HandF, f.def.BindLocal(B.Sword)),
                    HitPoint.KneeN => f.rig.World(B.LegNL, Vector2.zero),
                    HitPoint.Head => f.rig.World(B.Head, f.BrowLocal),
                    _ => f.Pos + Vector2.up,
                };
                float ahead = (at.x - f.Pos.x) * f.facing;
                if (ahead > far) (best, far) = (at, ahead);
            }
            return best;
        }

        // ------------------------------------------------------------------------------------------------ which moments

        /// <summary>
        /// The frames that tell the move, in order: each contact with the two moments after it, the blow and the frame before, what each cue begins, then the
        /// windup and the trace that fades, and the widest gaps until there are <paramref name="count"/>.
        /// </summary>
        public List<int> Moments(int count)
        {
            var chosen = new List<int>();
            void Want(int at, int apart = 2)
            {
                if (at >= 0 && chosen.Count < count && chosen.All(c => Mathf.Abs(c - at) >= apart)) chosen.Add(at);
            }
            int strike = Strike >= 0 ? Strike : End / 2, last = Mathf.Max(strike, LastStrike, Meets.Count > 0 ? Meets.Last() : -1);
            int contacts = Mathf.Clamp(Meets.Count, 1, 4);
            if (Catch >= 0) { Want(Catch - 1); Want(Opens + 1); }
            Want(strike - 1);
            Want(strike, 1);
            // blows of one string, not the ticks of one that burns
            int before = -100;
            foreach (int at in Meets)
            {
                if (at - before < 5 || contacts-- <= 0) continue;
                before = at;
                Want(at, 1);
                Want(at + 2, 1);
                Want(at + 5);
            }
            Want(last + 10);
            Want(last + 22, 3);
            Want(last + 40, 4);
            if (strike > 6) Want(strike / 2);
            foreach (var (at, _) in Cues) Want(at + 1, 3);
            Want(2);
            while (chosen.Count < count)
            {
                chosen.Sort();
                int widest = 0, middle = -1;
                for (int i = 1; i < chosen.Count; i++)
                    if (chosen[i] - chosen[i - 1] > widest) (widest, middle) = (chosen[i] - chosen[i - 1], (chosen[i] + chosen[i - 1]) / 2);
                if (widest < 4) { Want(chosen[^1] + 8); if (chosen[^1] > Longest - 20) break; }
                else chosen.Add(middle);
            }
            chosen.Sort();
            return chosen;
        }

        /// <summary>The flight of what he throws or lays, from his hand to a moment after it is gone.</summary>
        public List<int> Flight(int count)
        {
            var chosen = new List<int> { Made + 1, Gone, Gone + 5 };
            for (int k = 1; chosen.Count < count; k++) chosen.Add(Mathf.RoundToInt(Mathf.Lerp(Made + 1, Gone, k / (count - 2f))));
            return chosen.Distinct().OrderBy(x => x).ToList();
        }

        /// <summary>The beat a frame belongs to.</summary>
        public string Beat(int at)
        {
            if (Catch >= 0)
            {
                if (at < Catch) return "stance";
                if (at < Catch + 7) return "caught";
                if (at < Strike) return "answer";
            }
            foreach (int m in Meets) if (at >= m && at < m + 7) return "contact";
            int strike = Strike >= 0 ? Strike : End / 2;
            return at < strike ? "windup" : at <= LastStrike ? "strike" : at <= End ? "recovery" : "after";
        }

        /// <summary>The names of the cues played after frame <paramref name="after"/>, up to <paramref name="at"/>.</summary>
        public string Played(int after, int at)
        {
            var names = Cues.Where(c => c.at > after && c.at <= at).Select(c => Short(c.id)).Distinct().ToList();
            return names.Count == 0 ? "" : "  < " + string.Join(", ", names);
        }

        public static string Short(string cue) => cue.StartsWith("VFX_Kage_", StringComparison.Ordinal) ? cue.Substring(9) : cue.StartsWith("VFX_", StringComparison.Ordinal) ? cue.Substring(4) : cue;
    }
}
