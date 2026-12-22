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
        /// <summary>The shared AI plays it.</summary>
        Used = 32,
    }

    /// <summary>
    /// The reusable test of a foe's own move set (docs/foe-move-sets.md). One line per foe:
    /// <code>FoeMoveSetChecks.Check(OrderIronclad.Id);</code>
    /// It plays every move of his set and his abilities once against his drawings, then lets the shared AI fight a Kage who guards, jumps,
    /// attacks and walks, over many seeds. Every problem names the move and the number that is wrong.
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

        /// <summary>Fails with every problem of the foe's set. An exception that is no longer needed fails too, so the lists stay true.</summary>
        /// <param name="drawn">False for a foe who has no sprite set yet: his drawings aren't checked. Once he has one, this has to go.</param>
        /// <param name="allowed">Moves that may break a check, and why.</param>
        public static void Check(string id, bool drawn = true, params (string move, FoeCheck check, string why)[] allowed)
        {
            var found = Problems(CharacterCatalog.Get(id), out string report, drawn, allowed);
            Debug.Log(report);
            Assert.IsEmpty(found, $"{id}: {found.Count} problems\n" + string.Join("\n", found) + "\n\n" + report);
        }

        /// <summary>The same as a list, for a character as given (a test may break one on purpose). Without seeds the AI isn't checked.</summary>
        public static List<string> Problems(CharacterDef foe, out string report, bool drawn = true,
            (string move, FoeCheck check, string why)[] allowed = null, int seeds = Seeds, SpriteFighterSet set = null)
        {
            var lines = new List<string>();
            var found = new List<(string move, FoeCheck check, string what)>();
            if (foe.moveSet == null) { report = ""; return new List<string> { foe.id + " names no move set (CharacterDef.moveSet)" }; }

            using (var ring = new Ring(foe, sprites: drawn))
            {
                if (set != null) ring.foe.DrawFrom(set);
                if (drawn && ring.foe.Sprites == null) { report = ""; return new List<string> { foe.id + " has no sprite set: check him with drawn: false until he has one" }; }
                foreach (var move in Moves(ring.foe)) Play(ring, move, found, lines);
                foreach (var (b, fwd, dy) in SharedPresses)
                    if (ring.foe.moves.Select(b, fwd, dy, false, ring.foe) == null)
                        found.Add(("", 0, $"the shared AI presses {b}{(fwd > 0 ? " + forward" : "")}{(dy < 0 ? " + down" : "")} at times, and his set does nothing on it"));
            }
            if (!drawn && SpriteRoster.Get(foe.id) != null) found.Add(("", 0, "he has a sprite set now: check his drawings too"));

            if (seeds > 0)
            {
                var fights = Fight(foe, seeds);
                using var ring = new Ring(foe, sprites: false);
                foreach (var move in Moves(ring.foe).Where(m => m.hits.Count > 0 || m.isThrow || m.counterFrom >= 0 || m.HasProjectile || m.hazard != null))
                    if (fights.Uses(move.id) < MinUses)
                        found.Add((move.id, FoeCheck.Used, $"{move.id}: the AI played it {fights.Uses(move.id)} times in {seeds} fights of {Seconds} s, fewer than {MinUses}"));
                lines.Add(fights.Report());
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
        static List<MoveDef> Moves(Fighter foe)
        {
            var own = ((FoeMoves)foe.moves).Own.ToHashSet();
            return SpriteFighterTests.MovesOf(foe).Where(m => own.Contains(m) || !foe.moves.All.Contains(m)).ToList();
        }

        // ---------------------------------------------------------------------------------------------- one move
        static void Play(Ring ring, MoveDef move, List<(string, FoeCheck, string)> found, List<string> lines)
        {
            var foe = ring.foe;
            void Wrong(FoeCheck check, string what) => found.Add((move.id, check, $"{move.id}: {what}"));

            if (move.hits.Count > 0)
            {
                var first = move.hits.OrderBy(w => w.from).First();
                float frames = first.from / foe.PlaybackRate;
                bool sneaky = first.level is HitLevel.Overhead or HitLevel.Unblockable || first.unguardable;
                int least = sneaky ? Tuning.Get<AiTuning>().overheadTell : BossTuning.Current.modes.First(m => m.id == "normal").reactionFloor;
                if (frames < least) Wrong(FoeCheck.Windup, $"winds up for {frames:0.#} frames, fewer than the {least} a player needs{(sneaky ? " against an overhead or an unblockable" : "")}");
                if ((first.level == HitLevel.Unblockable || first.unguardable) && !move.fx.Any(f => f.kind == FxKind.Glint && f.from < first.from) && move.cues.All(c => c.frame >= first.from))
                    Wrong(FoeCheck.Windup, "can't be guarded, and nothing glints before it");
            }
            string line = $"  {move.id,-20} windup {(move.hits.Count > 0 ? move.hits.Min(w => w.from) : 0),2}, live {string.Join("+", move.hits.Select(w => w.to - w.from + 1)),-5} of {move.total,3}, " +
                $"damage {string.Join("+", move.hits.Select(w => w.dmg)),-5}{(move.armorFrom >= 0 ? $" armour {move.armorFrom}-{move.armorTo}" : "")}";
            if (foe.Sprites == null) { lines.Add(line); return; }

            var clip = foe.Sprites.Set.ForMove(move.id);
            if (clip == null) { Wrong(FoeCheck.Drawing, "no clip of his names it"); lines.Add(line + " NO CLIP"); return; }
            line += $" on {clip.id}";
            if (move.hits.Count == 0) { lines.Add(line); return; }
            if (clip.strikes.Length == 0) { Wrong(FoeCheck.Drawing, $"strikes, but its clip {clip.id} never does"); lines.Add(line); return; }

            foe.ResetForRound(4f, -1f);
            foe.BeginFight();
            if (move.airborne) foe.rb.position = foe.transform.position = new Vector2(4f, 9f);     // room to finish before the floor ends it
            foe.StartMove(move);
            int from = move.hits.Min(w => w.from), to = move.hits.Max(w => w.to), early = -1, idle = -1;
            float moved = float.NaN, travel = 0f;
            var lands = move.hits.ToDictionary(w => w, _ => new Vector2(float.MinValue, 0f));
            var shown = move.hits.ToDictionary(w => w, _ => new Vector2(float.MinValue, 0f));
            for (int i = 0; i < move.total * 3 && (i == 0 || foe.move == move); i++)
            {
                ring.loop.StepHeadless();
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
                if (strikes && !live && (f < from || f > to) && early < 0) early = f;
                foreach (var w in move.hits.Where(w => f >= w.from && f <= w.to))
                {
                    Vector2 hit = SpriteFighterTests.Tip(foe, w) - foe.Pos, picture = foe.Sprites.Contact - foe.Pos;
                    hit.x *= foe.facing;
                    picture.x = picture.x * foe.facing - foe.Sprites.Slide;
                    if (hit.x > lands[w].x) lands[w] = hit;
                    if (picture.x > shown[w].x) shown[w] = picture;
                }
            }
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

        // ---------------------------------------------------------------------------------------------- the AI
        /// <summary>What a foe did over many fights.</summary>
        public sealed class Tally
        {
            public readonly Dictionary<string, int> started = new();
            public int seconds, hits, blocked;
            public float damage;
            public int Uses(string move) => started.TryGetValue(move, out int n) ? n : 0;
            public int Attacks => started.Values.Sum();
            public string Report() => $"  {Attacks} attacks in {seconds} s, {60f * Attacks / seconds:0.0} a minute. {hits} hits and {blocked} blocked, {60f * damage / seconds:0} damage a minute.\n" +
                string.Join("\n", started.OrderByDescending(p => p.Value).Select(p => $"  {p.Key,-20} {p.Value,4}  {100f * p.Value / Attacks:0.0} %"));
        }

        /// <summary>
        /// The shared AI against a Kage who guards, crouches, jumps, walks, attacks and stands about, a different fight for each seed. The AI's
        /// level and a boss's phase go round. Neither can fall.
        /// </summary>
        public static Tally Fight(CharacterDef foe, int seeds = Seeds)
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
                using var ring = new Ring(foe, sprites: false, seed, kage, new AIInputSource { level = .3f + .3f * (seed % 3) }, 2.4f);
                if (ring.foe.Phases != null) ring.foe.Phases.JumpTo(seed / 3 % ring.foe.Phases.Count);
                using var log = new CombatEventLog(ring.context.Events);
                for (int i = 0; i < Seconds * 60; i++)
                {
                    ring.loop.StepHeadless();
                    ring.kage.health = ring.kage.maxHealth;
                    ring.foe.health = ring.foe.maxHealth;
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
