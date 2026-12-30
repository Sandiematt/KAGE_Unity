using System;
using System.Collections.Generic;
using System.Linq;
using Kage.CombatLab;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>What <see cref="FoeMoveSetChecks"/> looks at. A foe who may break one for a move says so in his test, with the reason.</summary>
    [Flags]
    public enum FoeCheck
    {
        /// <summary>A clip of his names the move, and a move that strikes has a clip that strikes.</summary>
        Drawing = 1,
        /// <summary>The drawing strikes exactly while the blow is live.</summary>
        Timing = 2,
        /// <summary>The blow lands where the weapon, fist or boot is drawn.</summary>
        Reach = 4,
        /// <summary>He has covered about as much ground as his drawing when he strikes, so his feet don't slide.</summary>
        Travel = 8,
        /// <summary>The windup is long enough to answer.</summary>
        Windup = 16,
        /// <summary>The shared AI plays it. A boss plays every ability of a phase in that phase.</summary>
        Used = 32,
        /// <summary>
        /// What he lays, throws or waits with belongs to its drawing: a projectile leaves the drawn weapon on a drawn strike, a hazard is laid or bursts
        /// on one and leaves time to step off it, and a counter window is open only while his stance is drawn.
        /// </summary>
        Cast = 64,
        /// <summary>A boss's later phase does more damage a minute than the one before it. The move is "phase 2".</summary>
        Harder = 128,
    }

    /// <summary>
    /// The reusable test of a foe's own move set (docs/foe-move-sets.md). One line per foe:
    /// <code>FoeMoveSetChecks.Check(OrderIronclad.Id);</code>
    /// It plays every move of his set and his abilities once against his drawings, then lets the shared AI fight a Kage who guards, jumps,
    /// attacks and walks, over many seeds. A boss's moves are played in a phase that has them, at his fastest, and he fights every phase over
    /// all the seeds. Every problem names the move and the number that is wrong.
    /// </summary>
    public static class FoeMoveSetChecks
    {
        /// <summary>Metres the drawn weapon may reach past the blow. The picture only ever slides forward, so this gap would show.</summary>
        public const float MaxShort = .12f;
        /// <summary>Metres between the height of the blow and of the drawn weapon, each where it reaches furthest.</summary>
        public const float MaxHeight = .3f;
        /// <summary>Metres he may have moved more or less than his drawing by the time he strikes. A step taken as the picture changes doesn't show.</summary>
        public const float MaxSlip = .5f;
        /// <summary>Fights of <see cref="Seconds"/> each. A move has to come up <see cref="MinUses"/> times in all of them together.</summary>
        public const int Seeds = 24, Seconds = 30, MinUses = 3;
        /// <summary>A foe with close-range attacks of his own (CloseQuarters) has two to four more to share his time between: each of the others still comes up.</summary>
        static int Least(Fighter foe) => foe.AbilityIds.Any(a => AbilityCatalog.Get(a)?.inside == true) ? 1 : MinUses;
        /// <summary>Metres between the drawn weapon and the place a projectile starts from.</summary>
        public const float MaxThrow = .6f;

        /// <summary>Fails with every problem of the foe's set. An exception that is no longer needed fails too, so the lists stay true.</summary>
        /// <param name="drawn">False for a foe who has no sprite set yet: his drawings aren't checked. Once he has one, this has to go.</param>
        /// <param name="chapter">The campaign chapter he fights in (<see cref="AIInputSource.chapter"/>), for a foe whose moves are pressed by the style of its roads.</param>
        /// <param name="allowed">Moves that may break a check, and why.</param>
        public static void Check(string id, bool drawn = true, string chapter = null, params (string move, FoeCheck check, string why)[] allowed)
        {
            var found = Problems(CharacterCatalog.Get(id), out string report, drawn, allowed, chapter: chapter);
            Debug.Log(report);
            Assert.IsEmpty(found, $"{id}: {found.Count} problems\n" + string.Join("\n", found) + "\n\n" + report);
        }

        /// <summary>The same as a list, for a character as given (a test may break one on purpose). Without seeds the AI isn't checked.</summary>
        public static List<string> Problems(CharacterDef foe, out string report, bool drawn = true,
            (string move, FoeCheck check, string why)[] allowed = null, int seeds = Seeds, SpriteFighterSet set = null, string chapter = null)
        {
            var lines = new List<string>();
            var found = new List<(string move, FoeCheck check, string what)>();
            if (foe.moveSet == null) { report = ""; return new List<string> { foe.id + " names no move set (CharacterDef.moveSet)" }; }

            using (var ring = new Ring(foe, sprites: drawn))
            {
                if (set != null) ring.foe.DrawFrom(set);
                if (drawn && ring.foe.Sprites == null) { report = ""; return new List<string> { foe.id + " has no sprite set: check him with drawn: false until he has one" }; }
                var phases = Phases(ring.foe);
                foreach (var move in Moves(ring.foe, phases)) Play(ring, move, phases, found, lines);
                foreach (var (b, fwd, dy) in SharedPresses)
                    if (ring.foe.moves.Select(b, fwd, dy, false, ring.foe) == null)
                        found.Add(("", 0, $"the shared AI presses {b}{(fwd > 0 ? " + forward" : "")}{(dy < 0 ? " + down" : "")} at times, and his set does nothing on it"));
            }
            if (!drawn && SpriteRoster.Get(foe.id) != null) found.Add(("", 0, "he has a sprite set now: check his drawings too"));

            if (seeds > 0)
            {
                using var ring = new Ring(foe, sprites: false);
                var phases = Phases(ring.foe);
                bool boss = ring.foe.Phases != null;
                var fights = phases.Select((_, i) => Fight(foe, seeds, boss ? i : -1, chapter)).ToList();
                // a shove answers a Kage who crowds him or spams, and this one does neither for long: BossAntiSpamTests holds him to it
                // Some moves wait for what these fights never have: a boss who is nearly beaten, or a Kage who strikes into a stance or a parry again and again.
                // Only a move that has not come up yet is looked for there, so nobody's other figures change with it.
                var pressed = new Dictionary<int, Tally>();
                int Pressed(int i, string move) => (pressed.TryGetValue(i, out var t) ? t : pressed[i] = Fight(foe, seeds, boss ? i : -1, chapter, pressed: true)).Uses(move);
                var shoves = ring.foe.AbilityIds.Where(a => AbilityCatalog.Get(a)?.pushAway == true).Select(a => ring.foe.AbilityMove(a)?.id).ToHashSet();
                foreach (var move in Moves(ring.foe, phases).Where(m => !shoves.Contains(m.id) && (m.hits.Count > 0 || m.isThrow || m.counterFrom >= 0 || m.HasProjectile || m.hazard != null)))
                {
                    int uses = fights.Sum(f => f.Uses(move.id));
                    for (int i = 0; i < fights.Count && uses < Least(ring.foe); i++) uses += Pressed(i, move.id);
                    if (uses < Least(ring.foe))
                        found.Add((move.id, FoeCheck.Used, $"{move.id}: the AI played it {uses} times in {seeds * fights.Count} fights of {Seconds} s, fewer than {Least(ring.foe)}"));
                }
                for (int i = 0; boss && i < phases.Count; i++)
                {
                    foreach (string ability in Abilities(ring.foe, i))
                    {
                        string move = Started(ring.foe, ability, i)?.id;
                        if (move == null || shoves.Contains(move)) continue;
                        int uses = fights[i].Uses(move);
                        if (uses < Least(ring.foe)) uses += Pressed(i, move);
                        if (uses < Least(ring.foe))
                            found.Add((move, FoeCheck.Used, $"{move}: the AI played it {uses} times in {seeds} fights of {Seconds} s in phase {i + 1}, fewer than {Least(ring.foe)}"));
                    }
                    if (i > 0 && fights[i].DamageAMinute <= fights[i - 1].DamageAMinute)
                        found.Add(($"phase {i + 1}", FoeCheck.Harder, $"phase {i + 1} does {fights[i].DamageAMinute:0} damage a minute, no more than the {fights[i - 1].DamageAMinute:0} of phase {i}"));
                }
                for (int i = 0; i < fights.Count; i++) lines.Add((boss ? $"  phase {i + 1}, {ring.foe.Phases.Boss.phases[i].name}\n" : "") + fights[i].Report());
            }

            var problems = new List<string>();
            var needed = new HashSet<(string, FoeCheck)>();
            foreach (var (move, check, what) in found)
                if (allowed != null && allowed.Any(a => a.move == move && a.check.HasFlag(check) && check != 0)) needed.Add((move, check));
                else problems.Add(what);
            foreach (var (move, check, why) in allowed ?? Array.Empty<(string, FoeCheck, string)>())
                foreach (FoeCheck one in Enum.GetValues(typeof(FoeCheck)))
                    if (check.HasFlag(one) && !needed.Contains((move, one)))
                        problems.Add($"{move} passes {one} now: drop its exception ({why})");
            report = $"[Foe moves] {foe.id}\n" + string.Join("\n", lines);
            return problems;
        }

        /// <summary>
        /// The buttons the shared AI presses whatever the book says: a punish and a trade (P, S, S + forward), a blow at a downed Kage (P + down),
        /// an answer to a held guard (P + forward) and the lunge (S + forward). K is a dash-in's.
        /// </summary>
        static readonly (Btn b, int fwd, int dy)[] SharedPresses = { (Btn.P, 0, 0), (Btn.P, 0, -1), (Btn.P, 1, 0), (Btn.K, 0, 0), (Btn.S, 0, 0), (Btn.S, 1, 0) };

        /// <summary>His own moves and abilities with everything they lead to. The roll, the get-ups and the like are drawn by state.</summary>
        static List<MoveDef> Moves(Fighter foe, List<HashSet<MoveDef>> phases)
        {
            var own = ((FoeMoves)foe.moves).Own.ToHashSet();
            return SpriteFighterTests.MovesOf(foe).Concat(phases.SelectMany(p => p)).Distinct().Where(m => own.Contains(m) || !foe.moves.All.Contains(m)).ToList();
        }

        /// <summary>The abilities a boss may use in a phase; without phases, all of them.</summary>
        static IEnumerable<string> Abilities(Fighter foe, int phase) => foe.Phases?.Boss.phases[phase].abilities ?? foe.Character.abilities.ToArray();

        /// <summary>The move an ability starts in a phase: its own, or the variant it picks there.</summary>
        static MoveDef Started(Fighter foe, string ability, int phase)
        {
            foe.Phases?.JumpTo(phase);
            var move = foe.AbilityMove(ability);
            return move?.variantFor?.Invoke(foe) ?? move;
        }

        /// <summary>What he can play in each of his phases: his own set, that phase's abilities and what follows from either. One set for a foe without phases.</summary>
        static List<HashSet<MoveDef>> Phases(Fighter foe)
        {
            var found = new List<HashSet<MoveDef>>();
            for (int i = 0; i < Mathf.Max(1, foe.Phases?.Count ?? 1); i++)
            {
                var moves = ((FoeMoves)foe.moves).Own.Concat(Abilities(foe, i).Select(a => Started(foe, a, i))).Where(m => m != null).ToList();
                for (int k = 0; k < moves.Count; k++)
                    foreach (var next in new[] { moves[k].onContact, moves[k].counterAnswer, moves[k].braceAnswer, moves[k].whiff, moves[k].then })
                        if (next != null && !moves.Contains(next)) moves.Add(next);
                found.Add(moves.ToHashSet());
            }
            foe.Phases?.JumpTo(0);
            return found;
        }

        // ---------------------------------------------------------------------------------------------- one move
        static int Floor(HitWindow blow) => blow.level is HitLevel.Overhead or HitLevel.Unblockable || blow.unguardable
            ? Tuning.Get<AiTuning>().overheadTell : BossTuning.Current.reactionFloor;

        static void Play(Ring ring, MoveDef move, List<HashSet<MoveDef>> phases, List<(string, FoeCheck, string)> found, List<string> lines)
        {
            var foe = ring.foe;
            void Wrong(FoeCheck check, string what) => found.Add((move.id, check, $"{move.id}: {what}"));
            // the phase that has the move and plays it fastest
            var has = Enumerable.Range(0, phases.Count).Where(i => phases[i].Contains(move)).DefaultIfEmpty(0).ToList();
            int phase = foe.Phases == null ? 0 : has.OrderByDescending(i => foe.Phases.Boss.phases[i].moveRateMul).First();
            void Reset()
            {
                foe.ResetForRound(4f, -1f);
                foe.Phases?.JumpTo(phase);
            }
            Reset();

            if (move.hits.Count > 0)
            {
                var first = move.hits.OrderBy(w => w.from).First();
                float frames = first.from / (move.trueTime ? 1f : foe.PlaybackRate);
                bool sneaky = first.level is HitLevel.Overhead or HitLevel.Unblockable || first.unguardable;
                int least = Floor(first);
                if (frames < least) Wrong(FoeCheck.Windup, $"winds up for {frames:0.#} frames, fewer than the {least} a player needs{(sneaky ? " against an overhead or an unblockable" : "")}");
                // Akari's light is the crimson of her rings, sent from a step of the move: AkariKitUsageTests holds every blow of hers to it
                if (foe.CharacterId != Akari.Id && (first.level == HitLevel.Unblockable || first.unguardable) && !move.fx.Any(f => f.kind == FxKind.Glint && f.from < first.from) && move.cues.All(c => c.frame >= first.from))
                    Wrong(FoeCheck.Windup, "can't be guarded, and nothing glints before it");
            }
            foreach (var (frame, shot) in Shots(move))
                if (frame / foe.PlaybackRate < Floor(shot.hit)) Wrong(FoeCheck.Windup, $"throws {shot.id} after {frame / foe.PlaybackRate:0.#} frames, fewer than the {Floor(shot.hit)} a player needs");
            string line = $"  {move.id,-20} {(phases.Count > 1 ? "phase " + string.Join("+", has.Select(i => i + 1)) + ", " : "")}windup {(move.hits.Count > 0 ? move.hits.Min(w => w.from) : 0),2}, live {string.Join("+", move.hits.Select(w => w.to - w.from + 1)),-5} of {move.total,3}, " +
                $"damage {string.Join("+", move.hits.Select(w => w.dmg)),-5}{(move.armorFrom >= 0 ? $" armour {move.armorFrom}-{move.armorTo}" : "")}";
            if (foe.Sprites == null) { lines.Add(line); return; }

            var clip = foe.Sprites.Set.ForMove(move.id);
            if (clip == null) { Wrong(FoeCheck.Drawing, "no clip of his names it"); lines.Add(line + " NO CLIP"); return; }
            line += $" on {clip.id}";
            bool casts = move.HasProjectile && move.projectile != null || move.extraThrows.Count > 0 || move.hazard != null || move.extraHazards.Count > 0;
            // his guard stands in for a stance, and it is up whenever he holds it
            bool waits = move.counterFrom >= 0 && clip.strikes.Length > 0;
            if (move.hits.Count == 0 && !casts && !waits) { lines.Add(line); return; }
            if (clip.strikes.Length == 0) { Wrong(FoeCheck.Drawing, $"{(move.hits.Count > 0 ? "strikes" : "casts")}, but its clip {clip.id} never does"); lines.Add(line); return; }

            Reset();
            foe.BeginFight();
            var cast = casts || waits ? new Casting(ring, move) : null;
            if (move.airborne) foe.rb.position = foe.transform.position = new Vector2(4f, 9f);     // room to finish before the floor ends it
            foe.StartMove(move);
            int from = move.hits.Count > 0 ? move.hits.Min(w => w.from) : -1, to = move.hits.Count > 0 ? move.hits.Max(w => w.to) : -1, early = -1, idle = -1;
            float moved = float.NaN, travel = 0f;
            var lands = move.hits.ToDictionary(w => w, _ => new Vector2(float.MinValue, 0f));
            var shown = move.hits.ToDictionary(w => w, _ => new Vector2(float.MinValue, 0f));
            for (int i = 0; i < move.total * 3 && (i == 0 || foe.move == move); i++)
            {
                ring.loop.StepHeadless();
                cast?.Watch();
                if (foe.move != move) break;
                int f = foe.moveFrame;
                bool live = move.hits.Any(w => f >= w.from && f <= w.to), strikes = foe.Sprites.Clip.Live((int)foe.Sprites.Exposure);
                if (live && !strikes && idle < 0) idle = f;
                if (live && float.IsNaN(moved))
                {
                    moved = (foe.Pos.x - 4f) * foe.facing;
                    travel = (clip.travel[clip.Slot(foe.Sprites.Exposure)] - clip.travel[0]) * foe.Sprites.Scale;
                }
                // between two blows the picture may hold the first until the second
                if (strikes && !live && from >= 0 && (f < from || f > to) && early < 0) early = f;
                foreach (var w in move.hits.Where(w => f >= w.from && f <= w.to))
                {
                    Vector2 hit = SpriteFighterTests.Tip(foe, w) - foe.Pos, picture = foe.Sprites.Contact - foe.Pos;
                    hit.x *= foe.facing;
                    picture.x = picture.x * foe.facing - foe.Sprites.Slide;
                    if (hit.x > lands[w].x) lands[w] = hit;
                    if (picture.x > shown[w].x) shown[w] = picture;
                }
            }
            if (cast != null)
            {
                cast.Finish();
                foreach (string what in cast.wrong) Wrong(FoeCheck.Cast, what);
                line += cast.line;
            }
            if (move.hits.Count == 0) { lines.Add(line); return; }
            if (idle >= 0) Wrong(FoeCheck.Timing, $"its blow is live on frame {idle}, but {clip.id} isn't striking");
            if (early >= 0) Wrong(FoeCheck.Timing, $"{clip.id} strikes on frame {early}, when its blow isn't live ({from} to {to})");
            if (!move.airborne && Mathf.Abs(moved - travel) > MaxSlip)
                Wrong(FoeCheck.Travel, $"has moved {moved:0.00} m as it strikes, and its drawing {travel:0.00} m. They may differ by {MaxSlip} m");
            line += $", moved {moved:0.00} (drawn {travel:0.00})";
            foreach (var w in move.hits)
            {
                if (lands[w].x == float.MinValue) { Wrong(FoeCheck.Timing, $"its blow on frame {w.from} never came"); continue; }
                float gap = lands[w].x - shown[w].x, height = lands[w].y - shown[w].y;
                line += $", lands {lands[w].x:0.00} at {lands[w].y:0.00}, gap {gap:+0.00;-0.00}, height {height:+0.00;-0.00}";
                if (gap > SpriteBridge.MaxSlide) Wrong(FoeCheck.Reach, $"lands {gap:0.00} m past the drawn weapon, more than the {SpriteBridge.MaxSlide} m the picture may slide");
                if (gap < -MaxShort) Wrong(FoeCheck.Reach, $"lands {-gap:0.00} m short of the drawn weapon, more than {MaxShort} m");
                if (Mathf.Abs(height) > MaxHeight) Wrong(FoeCheck.Reach, $"lands {Mathf.Abs(height):0.00} m {(height > 0 ? "above" : "below")} the drawn weapon, more than {MaxHeight} m");
            }
            lines.Add(line);
        }

        static IEnumerable<(int frame, ProjectileDef def)> Shots(MoveDef move)
        {
            if (move.HasProjectile && move.projectile != null) yield return (move.projectileFrame, move.projectile);
            foreach (var shot in move.extraThrows) yield return (shot.frame, shot.def);
        }

        /// <summary>Follows what a move lays and throws, and its counter window, against the drawing on show.</summary>
        sealed class Casting
        {
            readonly Ring _ring;
            readonly MoveDef _move;
            readonly HashSet<Projectile> _thrown = new();
            readonly Dictionary<Hazard, (int frame, bool drawn, bool struck)> _laid = new();
            int _early = -1, _late = -1;
            public readonly List<string> wrong = new();
            public string line = "";

            public Casting(Ring ring, MoveDef move)
            {
                _ring = ring;
                _move = move;
                foreach (var h in ring.context.Hazards.ToArray()) h.Kill();
                _thrown.UnionWith(ring.context.Projectiles);
            }

            bool Drawn => _ring.foe.move == _move && _ring.foe.Sprites.Clip.Live((int)_ring.foe.Sprites.Exposure);

            public void Watch()
            {
                var foe = _ring.foe;
                foreach (var shot in _ring.context.Projectiles.Where(p => p.Owner == foe && _thrown.Add(p)).ToList())
                {
                    if (!Drawn) wrong.Add($"throws {shot.Def.id} on frame {foe.moveFrame}, when its drawing {foe.Sprites.Clip.id} isn't striking");
                    float gap = Mathf.Min(FromLine(shot.transform.position, foe.Sprites.Weapon(0f), foe.Sprites.Weapon(1f)), Vector2.Distance(shot.transform.position, foe.Sprites.Contact));
                    line += $", throws on {foe.moveFrame}, {gap:0.00} m from the drawn weapon";
                    if (gap > MaxThrow) wrong.Add($"throws {shot.Def.id} {gap:0.00} m away from the drawn weapon, more than {MaxThrow} m");
                }
                foreach (var h in _ring.context.Hazards.Where(h => h.Owner == foe).ToList())
                    if (!_laid.TryGetValue(h, out var seen))
                    {
                        _laid[h] = (foe.moveFrame, Drawn, false);
                        int warns = h.TelegraphFrames - h.Def.followFrames;
                        line += $", {h.Def.id} laid on {foe.moveFrame}, stands {warns} frames before it bursts";
                        if (!h.Def.noHit && warns < Floor(h.Def.hit)) wrong.Add($"{h.Def.id} stands still for {warns} frames before it bursts, fewer than the {Floor(h.Def.hit)} a player needs");
                    }
                    else if (h.Struck && !seen.struck)
                    {
                        _laid[h] = (seen.frame, seen.drawn || Drawn, true);
                        if (Drawn) line += $" (on {foe.moveFrame}, with a strike)";
                    }
                if (_move.counterFrom >= 0 && foe.move == _move && foe.Sprites.Clip.strikes.Length > 0)
                {
                    var clip = foe.Sprites.Clip;
                    bool open = foe.moveFrame >= _move.counterFrom && foe.moveFrame <= _move.counterTo;
                    if (open && _early < 0 && foe.Sprites.Exposure < clip.strikes[0] - .1f) _early = foe.moveFrame;
                    if (open && _late < 0 && foe.Sprites.Exposure > clip.cancelFrame + .1f) _late = foe.moveFrame;
                }
            }

            public void Finish()
            {
                foreach (var (hazard, (frame, drawn, _)) in _laid)
                    if (!drawn) wrong.Add($"lays {hazard.Def.id} on frame {frame}, and it neither starts nor bursts on a strike of its drawing");
                int due = (_move.hazard != null ? 1 : 0) + _move.extraHazards.Count;
                if (_laid.Count < due) wrong.Add($"laid {_laid.Count} of its {due} hazards");
                if (_early >= 0) wrong.Add($"catches a blow on frame {_early}, before its stance is drawn");
                if (_late >= 0) wrong.Add($"still catches a blow on frame {_late}, when its stance is no longer drawn");
            }

            static float FromLine(Vector2 p, Vector2 a, Vector2 b)
            {
                float t = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / Mathf.Max(1e-4f, (b - a).sqrMagnitude));
                return Vector2.Distance(p, Vector2.Lerp(a, b, t));
            }
        }

        // ---------------------------------------------------------------------------------------------- the AI
        /// <summary>What a foe did over many fights.</summary>
        public sealed class Tally
        {
            public readonly Dictionary<string, int> started = new();
            public int seconds, hits, blocked;
            public float damage;
            public int Uses(string move) => started.TryGetValue(move, out int n) ? n : 0;
            public int Attacks => started.Values.Sum();
            public float DamageAMinute => 60f * damage / seconds;
            public string Report() => $"  {Attacks} attacks in {seconds} s, {60f * Attacks / seconds:0.0} a minute. {hits} hits and {blocked} blocked, {DamageAMinute:0} damage a minute.\n" +
                string.Join("\n", started.OrderByDescending(p => p.Value).Select(p => $"  {p.Key,-20} {p.Value,4}  {100f * p.Value / Attacks:0.0} %"));
        }

        /// <summary>
        /// The shared AI against a Kage who guards, crouches, jumps, walks, attacks and stands about, a different fight for each seed. The AI's
        /// level and a boss's phase go round, unless one <paramref name="phase"/> is asked for. Neither can fall. In a <paramref name="chapter"/> a foe
        /// of its roads fights in that chapter's style (<see cref="ActTwoRoadStyles"/>). A Kage who has him <paramref name="pressed"/> strikes all the time, one
        /// button in every other fight and any of them in the rest, and a boss in his last phase has little left to lose.
        /// </summary>
        public static Tally Fight(CharacterDef foe, int seeds = Seeds, int phase = -1, string chapter = null, bool pressed = false)
        {
            var tally = new Tally { seconds = seeds * Seconds };
            for (int seed = 0; seed < seeds; seed++)
            {
                var kage = new ScriptedInput();
                var roll = new System.Random(seed);
                for (int frames = 0; frames < Seconds * 90;)
                {
                    int n = roll.Next(15, 60);
                    frames += n;
                    switch (roll.Next(9))
                    {
                        case 0: kage.Add(n); break;
                        case 1: kage.Add(n + 30, buttons: "G"); break;
                        case 2: kage.Add(n, dy: -1, buttons: "G"); break;
                        case 3: kage.Add(1, fwd: roll.Next(-1, 2), dy: 1).Add(40); break;
                        case 4: kage.Add(n, fwd: -1); break;
                        case 5: kage.Add(24, buttons: "P").Add(14, buttons: "P"); break;
                        case 6: kage.Add(36, buttons: "S"); break;
                        default: kage.Add(n, fwd: 1); break;
                    }
                }
                IInputSource hands = !pressed ? kage : seed % 2 == 0 ? new BossSpamReport.Spammer("S") : new BossSpamReport.Mixer(900 + seed);
                using var ring = new Ring(foe, sprites: false, seed, hands, new AIInputSource { level = .3f + .3f * (seed % 3), chapter = chapter }, 2.4f);
                if (ring.foe.Phases != null) ring.foe.Phases.JumpTo(phase >= 0 ? phase : seed / 3 % ring.foe.Phases.Count);
                using var log = new CombatEventLog(ring.context.Events);
                for (int i = 0; i < Seconds * 60; i++)
                {
                    ring.loop.StepHeadless();
                    ring.kage.health = ring.kage.maxHealth;
                    ring.foe.health = ring.foe.maxHealth * (pressed && ring.foe.Phases != null && ring.foe.Phases.Index == ring.foe.Phases.Count - 1 ? .25f : 1f);
                }
                foreach (var e in log.All.Where(e => e.Source == ring.foe))
                    switch (e.Type)
                    {
                        case CombatEventType.MoveStarted when !Body(ring.foe, e.MoveId): tally.started[e.MoveId] = tally.Uses(e.MoveId) + 1; break;
                        case CombatEventType.Hit: tally.hits++; tally.damage += e.Damage; break;
                        case CombatEventType.Blocked: tally.blocked++; break;
                    }
            }
            return tally;
        }

        static bool Body(Fighter f, string move) =>
            move == f.moves.roll.id || move == f.moves.backflip.id || move == f.moves.getUp.id || move == f.moves.getUpFront.id || move == f.moves.throwWhiff.id;

        /// <summary>Kage and the foe on an empty floor.</summary>
        sealed class Ring : IDisposable
        {
            public readonly FightLoop loop;
            public readonly FightContext context;
            public readonly Fighter kage, foe;
            readonly GameObject _root = new("Foe move set");
            readonly SimulationMode2D _mode = Physics2D.simulationMode;

            public Ring(CharacterDef def, bool sprites, int seed = 175, IInputSource kageInput = null, IInputSource foeInput = null, float apart = 8f)
            {
                var b = new FightBuilder(_root.transform, seed, manualClock: true);
                b.Context.SpriteFighters = sprites;
                b.AddGround();
                kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, kageInput ?? new ScriptedInput());
                foe = b.Spawn(def, 1, foeInput ?? new ScriptedInput());
                context = b.Build();
                context.Begin();
                loop = b.Loop;
                kage.ResetForRound(-apart / 2, 1f);
                foe.ResetForRound(apart / 2, -1f);
                kage.BeginFight();
                foe.BeginFight();
                loop.StepHeadless();
            }

            public void Dispose()
            {
                Object.DestroyImmediate(_root);
                GameFeel.ManualClock = null;
                Physics2D.simulationMode = _mode;
            }
        }
    }
}
