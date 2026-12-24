using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Kage.CombatLab;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// A sub-boss is drawn 45 times a second in every clip, as the game plays it (the owner's rule, 2026-12-23), and since 2026-12-24 so is every foe of the
    /// roads: their blows were stepped before. A clip's own rate is not enough: a move
    /// stretches its clip to its own frames (<see cref="SpriteClip.Exposure"/>), most of all in the recovery. So each move is played through
    /// at the slowest speed he has, and every exposure of its clip needs the drawings for the time it is on show. The renderer works out the same times
    /// from the moves in Tools/kage_combat/played.json, which <see cref="Write_WhatTheRendererReads"/> writes.
    /// </summary>
    public class SubBossDrawingRateTests
    {
        public const float Rate = 45f;
        const string Played = "Tools/kage_combat/played.json", RaikonsReach = "Tools/kage_combat/raikon_reach.json";
        static readonly string[] SubBosses = { Kuroe.Id, Garan.Id, Hisame.Id, Shiden.Id };
        static readonly string[] Road =
        {
            OrderIronclad.Id, OrderShieldbearer.Id, HollowHusk.Id, HollowShade.Id, HollowFlicker.Id, OrderFootman.Id, OrderRunner.Id, OrderChainthrower.Id,
        };
        static readonly string[] Ids = SubBosses.Concat(Road).ToArray();

        /// <summary>A sub-boss alone with Kage on an empty floor, without a clock of its own.</summary>
        sealed class Ring : System.IDisposable
        {
            public readonly Fighter him;
            readonly FightLoop _loop;
            readonly GameObject _root = new("Drawing rate");
            readonly SimulationMode2D _mode = Physics2D.simulationMode;

            public Ring(string id)
            {
                var b = new FightBuilder(_root.transform, 45, manualClock: true);
                b.Context.SpriteFighters = true;
                b.AddGround();
                var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput());
                him = b.Spawn(CharacterCatalog.Get(id), 1, new ScriptedInput());
                b.Build().Begin();
                _loop = b.Loop;
                kage.ResetForRound(-6f, 1f);
                Place();
            }

            void Place() { him.ResetForRound(5f, -1f); him.BeginFight(); _loop.StepHeadless(); }

            /// <summary>Metres a frame once he is under way, the slower of forward and back.</summary>
            public float Pace(FState state, bool back)
            {
                Place();
                him.input = new ScriptedInput().Add(90, fwd: back ? -1 : 1);
                float last = him.Pos.x, pace = 0f;
                for (int i = 0; i < 80; i++)
                {
                    _loop.StepHeadless();
                    if (him.state == state) pace = Mathf.Max(pace, Mathf.Abs(him.Pos.x - last));
                    last = him.Pos.x;
                }
                him.input = new ScriptedInput();
                return pace;
            }

            public void Dispose()
            {
                Object.DestroyImmediate(_root);
                GameFeel.ManualClock = null;
                Physics2D.simulationMode = _mode;
            }
        }

        /// <summary>Everything he has, whether a phase plays it or not, with what follows from it.</summary>
        static List<MoveDef> Moves(Fighter him)
        {
            // his thrown blade calls this one up from a step of its own, so no move leads to it
            var called = him.CharacterId == Raikon.Id ? new[] { RaikonAscendant.ArcAnchorRecall } : new MoveDef[0];
            var moves = him.moves.All.Concat(him.Character.abilities.Select(him.AbilityMove))
                .Concat(him.Phases == null ? new MoveDef[0] : him.Phases.Boss.phases.Select(p => p.enterMove)).Concat(called).Where(m => m != null).ToList();
            for (int phase = 0; phase < (him.Phases?.Count ?? 0); phase++)
            {
                him.Phases.JumpTo(phase);
                moves.AddRange(moves.Select(m => m.variantFor?.Invoke(him)).Where(m => m != null).ToList());
            }
            return WithWhatFollows(moves);
        }

        static List<MoveDef> WithWhatFollows(List<MoveDef> moves)
        {
            for (int i = 0; i < moves.Count; i++)
                foreach (var next in new[] { moves[i].onContact, moves[i].counterAnswer, moves[i].braceAnswer, moves[i].whiff, moves[i].then })
                    if (next != null && !moves.Contains(next)) moves.Add(next);
            return moves.Distinct().ToList();
        }

        /// <summary>
        /// Every move his fight plays, and the slowest it is played at. For everybody but Raikon that is every move he has at the speed of his slowest
        /// phase. Raikon's set is the largest (SAN-198), so each of his moves counts at the slowest phase that plays it, and the retired six (Thunder
        /// Swing, Storm Break, Skyfall, the Redline Counters and their answer), which no phase enables, don't count. A clip still names them.
        /// </summary>
        static Dictionary<MoveDef, float> Speeds(Fighter him)
        {
            float slowest = Slowest(him);
            if (him.CharacterId != Raikon.Id) return Moves(him).ToDictionary(m => m, _ => slowest);
            var found = new Dictionary<MoveDef, float>();
            for (int phase = 0; phase < him.Phases.Count; phase++)
            {
                him.Phases.JumpTo(phase);
                var starts = him.Character.abilities.Where(him.AbilityEnabled).Select(him.AbilityMove).Where(m => m != null).Select(m => m.variantFor?.Invoke(him) ?? m).ToList();
                if (starts.Contains(RaikonAscendant.ArcAnchor)) starts.Add(RaikonAscendant.ArcAnchorRecall);
                foreach (var move in WithWhatFollows(him.moves.All.Concat(starts).Append(him.Phases.Current.enterMove).Where(m => m != null).ToList()))
                    found[move] = found.TryGetValue(move, out float speed) ? Mathf.Min(speed, him.PlaybackRate) : him.PlaybackRate;
            }
            him.Phases.JumpTo(0);
            return found;
        }

        /// <summary>How fast his moves play in the phase that plays them slowest.</summary>
        static float Slowest(Fighter him)
        {
            if (him.Phases == null) return him.PlaybackRate;
            float speed = Enumerable.Range(0, him.Phases.Count).Min(i => { him.Phases.JumpTo(i); return him.PlaybackRate; });
            him.Phases.JumpTo(0);
            return speed;
        }

        /// <summary>Metres a frame, the slower of forward and back.</summary>
        static float Pace(Ring ring, FState state) => new[] { ring.Pace(state, false), ring.Pace(state, true) }.Where(p => p > .001f).DefaultIfEmpty(0f).Min();

        /// <summary>For every clip a move or his steps play: the fight frames each exposure stays on show, at the slowest any of them plays it.</summary>
        static Dictionary<string, float[]> Stays(Ring ring)
        {
            var him = ring.him;
            var set = him.Sprites.Set;
            var found = new Dictionary<string, float[]>();
            float[] Of(SpriteClip clip) => found.TryGetValue(clip.id, out var stay) ? stay : found[clip.id] = new float[clip.frameCount];

            foreach (var (move, speed) in Speeds(him))
            {
                bool rise = move == him.moves.getUp || move == him.moves.getUpFront;
                var clips = rise ? set.Clips.Values.Where(c => SpriteClips.Base(c.id) == SpriteClips.GetUp).ToList()
                    : move == him.moves.roll ? set.Clips.Values.Where(c => SpriteClips.Base(c.id) == "Roll").ToList()
                    : new List<SpriteClip> { set.ForMove(move.id) };
                foreach (var clip in clips.Where(c => c != null))
                {
                    const float Step = .05f;
                    var stay = new float[clip.frameCount];
                    for (float t = Step / 2; t < move.total; t += Step)
                        stay[(int)(rise ? t / move.total * (clip.frameCount - .01f) : clip.Exposure(move, t))] += Step / speed;
                    var most = Of(clip);
                    for (int i = 0; i < stay.Length; i++) most[i] = Mathf.Max(most[i], stay[i]);
                }
            }
            foreach (var (id, state) in new[] { (SpriteClips.Walk, FState.Walk), (SpriteClips.Run, FState.Run) })
            {
                float pace = Pace(ring, state);
                if (pace <= 0f) continue;
                foreach (var clip in set.Clips.Values.Where(c => SpriteClips.Base(c.id) == id))
                {
                    var stay = Of(clip);
                    for (int i = 0; i < stay.Length; i++) stay[i] = clip.stride * him.Sprites.Scale / clip.frameCount / pace;
                }
            }
            return found;
        }

        /// <summary>
        /// How a clip runs as played: its drawings a second over the whole of it, the slowest exposure, and the longest one picture stays, in seconds.
        /// </summary>
        static (float whole, float slowest, int at, float still) Measure(SpriteClip clip, float[] stays)
        {
            float slowest = float.MaxValue, still = 0f, run = 0f, all = 0f;
            int at = 0, last = -1;
            for (int k = 0; k < clip.frameCount; k++)
            {
                // a clip played by the clock lasts as long as it says; one a move plays lasts as long as that
                float seconds = stays != null ? stays[k] / 60f : 1f / clip.fps;
                if (seconds <= .0001f) continue;
                int from = clip.Slot(k), to = k + 1 < clip.frameCount ? clip.Slot(k + 1) : clip.drawings.Length;
                float rate = (to - from) / seconds;
                all += seconds;
                if (rate < slowest) { slowest = rate; at = k; }
                for (int i = from; i < to; i++)
                {
                    run = clip.drawings[i] == last ? run + 1f / rate : 1f / rate;
                    last = clip.drawings[i];
                    // a guard that is up stays as it is until it comes down
                    if (k < clip.frameCount - 1 || SpriteClips.Base(clip.id) != SpriteClips.Block) still = Mathf.Max(still, run);
                }
            }
            return (clip.drawings.Length / all, slowest, at, still);
        }

        static List<string> Report(string id, out List<string> slow)
        {
            var lines = new List<string>();
            slow = new List<string>();
            using var ring = new Ring(id);
            var stays = Stays(ring);
            foreach (var clip in ring.him.Sprites.Set.Clips.Values)
            {
                // an attack no move of his plays is never on show: the Shade keeps some of the katana family's
                if (!stays.TryGetValue(clip.id, out var stay) && SpriteClips.IsAttack(clip.id))
                {
                    lines.Add($"{clip.id,-28} is never played");
                    continue;
                }
                var (whole, slowest, at, still) = Measure(clip, stay);
                lines.Add(string.Format(CultureInfo.InvariantCulture, "{0,-28} {1,5:0.0} drawings a second as played, at least {2,5:0.0} (exposure {3} of {4}), one picture up to {5:0.000} s, {6} pictures",
                    clip.id, whole, slowest, at, clip.frameCount, still, clip.images.Length));
                // at 45 a second on a screen of 60 frames a drawing stays for one frame or for two, and never for three
                if (whole < Rate * .99f) slow.Add($"{clip.id}: {whole:0.0} drawings a second");
                if (slowest < 60f / 2.1f) slow.Add($"{clip.id}: {slowest:0.0} drawings a second at exposure {at}");
                // nor does a pose freeze: only the pose a clip ends in may stay for an exposure, a fifteenth of a second
                if (still > .07f) slow.Add($"{clip.id}: one picture for {still:0.000} s");
            }
            return lines;
        }

        [TestCaseSource(nameof(Ids))]
        public void EveryClip_IsDrawn45TimesASecond_AsTheGamePlaysIt(string id)
        {
            var lines = Report(id, out var slow);
            Debug.Log($"[Drawing rate] {id}\n" + string.Join("\n", lines));
            CollectionAssert.IsEmpty(slow, $"{id}: write {Played} again (Write_WhatTheRendererReads), then render and pack these clips");
        }

        [Test]
        public void ASlowRecovery_GetsTheDrawingsOfItsOwnExposures()
        {
            var clip = new SpriteClip { frameCount = 3, fps = 15, strikes = new[] { 1 }, drawings = new[] { 0, 1, 2, 3, 4, 5, 6, 7 }, starts = new[] { 0, 2, 3, 8 } };
            Assert.AreEqual(new[] { 0, 1, 2, 3, 5, 7 }, new[] { 0f, .5f, 1f, 2f, 2.4f, 2.99f }.Select(clip.Slot).ToArray());
            clip.starts = null;
            Assert.AreEqual(new[] { 0, 2, 5, 7 }, new[] { 0f, 1f, 2f, 2.99f }.Select(clip.Slot).ToArray(), "spread evenly without them");
        }

        /// <summary>
        /// Before a fight he stands on the "Prepare for battle" screen and shows nothing but his idle. It used to run a slow source through in half a
        /// second, so his weapon swung 15 cm twice a second. He breathes: slowly, a few centimetres, his feet where they are.
        /// </summary>
        [TestCaseSource(nameof(SubBosses))]
        public void HisIdle_OnlyBreathes(string id)
        {
            using var ring = new Ring(id);
            foreach (var clip in ring.him.Sprites.Set.Clips.Values.Where(c => SpriteClips.Base(c.id) == SpriteClips.Idle))
            {
                float seconds = clip.frameCount / (float)clip.fps, step = seconds / clip.drawings.Length;
                Assert.GreaterOrEqual(seconds, 2f, clip.id + ": one breath");
                Vector2 At(System.Func<SpriteDrawing, float[]> point, int i) => SpriteFighterView.Anchor(clip, point(clip.images[clip.drawings[i % clip.drawings.Length]]), default, 1f, ring.him.Sprites.Scale);
                foreach (var (name, point, most) in new (string, System.Func<SpriteDrawing, float[]>, float)[]
                    { ("the weapon's point", d => d.Blade_Tip, .06f), ("his grip", d => d.Blade_Hilt, .05f), ("his hips", d => d.pivot, .02f) })
                {
                    var spots = Enumerable.Range(0, clip.drawings.Length + 1).Select(i => At(point, i)).ToList();
                    float wide = spots.Max(p => p.x) - spots.Min(p => p.x), high = spots.Max(p => p.y) - spots.Min(p => p.y);
                    float quickest = spots.Zip(spots.Skip(1), (p, q) => Vector2.Distance(p, q)).Max() / step;
                    Debug.Log($"[Idle] {id} {clip.id}, {name}: {100 * wide:0.0} by {100 * high:0.0} cm, at most {100 * quickest:0} cm a second");
                    Assert.Less(Mathf.Max(wide, high), most, $"{clip.id}: {name} sways");
                    Assert.Less(quickest, .15f, $"{clip.id}: {name} jerks (metres a second)");
                }
                Assert.IsTrue(clip.travel.All(t => Mathf.Abs(t) < .001f), clip.id + ": his feet stay where they are");
            }
        }

        /// <summary>What played.json holds for the sets this fixture doesn't write: Kage's.</summary>
        static IEnumerable<string> OthersIn(string json, ICollection<string> written) =>
            System.Text.RegularExpressions.Regex.Matches(json.Replace("\r\n", "\n"), "^ \"(\\w+)\": \\{.*?^ \\}", System.Text.RegularExpressions.RegexOptions.Multiline | System.Text.RegularExpressions.RegexOptions.Singleline)
                .Where(m => !written.Contains(m.Groups[1].Value)).Select(m => m.Value);

        /// <summary>The id of a character's sprite set, whether he has one yet or not: order_ironclad's is OrderIronclad.</summary>
        static string SetId(string character) => string.Concat(character.Split('_').Select(w => char.ToUpperInvariant(w[0]) + w.Substring(1)));

        static string F(float x) => x.ToString("0.#####", CultureInfo.InvariantCulture);

        /// <summary>His moves by the names render.py knows them by. The two rises share a clip: the longer one counts.</summary>
        static List<(string id, MoveDef move)> Named(Fighter him, IEnumerable<MoveDef> moves) =>
            moves.GroupBy(m => m == him.moves.roll ? "Roll" : m == him.moves.getUp || m == him.moves.getUpFront ? SpriteClips.GetUp : m.id)
                .OrderBy(g => g.Key, System.StringComparer.Ordinal).Select(g => (g.Key, g.OrderByDescending(m => m.total).First())).ToList();

        /// <summary>
        /// Every blow of his, for pack.py to hold the drawings to: the window's frames and hit points, and of the one that gets furthest ahead which it is, on
        /// which frame, and how far ahead of his feet and how high in metres (<see cref="SpriteBridge.Furthest"/>).
        /// </summary>
        static string Reaches(Fighter him, IEnumerable<(string id, MoveDef move)> moves)
        {
            string Window(MoveDef move, HitWindow w)
            {
                var (point, frame, at) = SpriteBridge.Furthest(him, move, w);
                return $"{{\"from\": {w.from}, \"to\": {w.to}, \"points\": [{string.Join(", ", w.points.Select(p => $"\"{p}\""))}], \"point\": \"{point}\", \"frame\": {frame}, \"reach\": {F(at.x)}, \"height\": {F(at.y)}}}";
            }
            var lines = moves.Select(m => $"  \"{m.id}\": {{\"total\": {m.move.total}, \"hits\": [{string.Join(",", m.move.hits.Select(w => "\n   " + Window(m.move, w)))}]}}");
            return $"{{\n \"bodyScale\": {F(him.Character.bodyScale)},\n \"moves\": {{\n{string.Join(",\n", lines)}\n }}\n}}\n";
        }

        [Test, Explicit("Writes Tools/kage_combat/played.json, which render.py reads, and raikon_reach.json, which pack.py reads. Run it after a move's frames or a foe's speed changed.")]
        public void Write_WhatTheRendererReads()
        {
            var sets = new List<string>();
            var written = new HashSet<string>();
            // Raikon's clips are drawn from these times, so he is in here before he has a set
            foreach (string id in Ids.Append(Raikon.Id))
            {
                using var ring = new Ring(id);
                var him = ring.him;
                float walk = Pace(ring, FState.Walk), run = Pace(ring, FState.Run);
                float speed = Slowest(him);
                var speeds = Speeds(him);
                var named = Named(him, speeds.Keys);
                // only a move that is never played as slowly as he can play one says so, and only Raikon has any
                var faster = named.Where(m => speeds[m.move] > speed + .0001f).Select(m => $"\"{m.id}\": {F(speeds[m.move])}").ToList();
                string own = faster.Count == 0 ? "" : $"  \"speeds\": {{{string.Join(", ", faster)}}},\n";
                var lines = named.Select(m => $"   \"{m.id}\": [{m.move.total}, [{string.Join(", ", m.move.hits.Select(h => $"[{h.from}, {h.to}]"))}]]");
                string set = SetId(id);
                if (him.Sprites != null) Assert.AreEqual(him.Sprites.Set.Library.id, set, "render.py looks him up by the id of his set");
                written.Add(set);
                sets.Add($" \"{set}\": {{\n  \"speed\": {F(speed)}, \"walk\": {F(walk)}, \"run\": {F(run)},\n{own}  \"moves\": {{\n{string.Join(",\n", lines)}\n  }}\n }}");
            }
            if (File.Exists(Played)) sets.AddRange(OthersIn(File.ReadAllText(Played), written));
            File.WriteAllText(Played, "{\n" + string.Join(",\n", sets) + "\n}\n");

            using var raikon = new Ring(Raikon.Id);
            var blows = Named(raikon.him, Moves(raikon.him));      // the retired six too: a clip names them, and they have to reach as well
            raikon.him.Phases.JumpTo(0);
            File.WriteAllText(RaikonsReach, Reaches(raikon.him, blows));
        }
    }
}
