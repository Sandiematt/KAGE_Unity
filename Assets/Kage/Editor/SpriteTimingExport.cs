using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using Kage;
using Kage.CombatLab;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KageEditor
{
    /// <summary>
    /// Writes what Tools/kage_combat needs to know of the game before it can draw a foe: played.json (his moves, their hit windows, the slowest he plays them
    /// and his steps), which render.py reads, and (game id)_reach.json (where each blow of his lands), which pack.py reads. Run it after a move's frames or a
    /// foe's speed changed. He is measured on his skeleton alone, so he needs no sprite set, and one that is missing or half exported does no harm.
    /// <code>Unity -batchmode -projectPath (project) -executeMethod KageEditor.SpriteTimingExport.Write [-only tsugumi,sayo]</code>
    /// Nothing is written unless everybody asked for could be measured, and each file is replaced whole.
    /// </summary>
    public static class SpriteTimingExport
    {
        const string Tools = "Tools/kage_combat/", Played = Tools + "played.json";
        const string Sheets = "Assets/Kage/Art/Sprites/Roster/";

        /// <summary>Act I's sub-bosses and its boss, and the foes of the roads. What is written for them may not change with anything made for Act II.</summary>
        static readonly string[] ActOne =
        {
            Kuroe.Id, Garan.Id, Hisame.Id, Shiden.Id, Raikon.Id,
            OrderIronclad.Id, OrderShieldbearer.Id, HollowHusk.Id, HollowShade.Id, HollowFlicker.Id, OrderFootman.Id, OrderRunner.Id, OrderChainthrower.Id,
        };
        static readonly string[] ActTwo = { Akari.Id, Tsugumi.Id, Sayo.Id, Utsushi.Id, Kasane.Id, HollowWard.Id, HollowMimic.Id, Gonryu.Id, Shizune.Id, Moro.Id, Nagi.Id, Soma.Id, Takashi.Id };

        /// <summary>Those whose blows pack.py holds to their hit points.</summary>
        static bool HasReach(string id) => id == Raikon.Id || ActTwo.Contains(id);

        /// <summary>The entry for -executeMethod. A test calls it too, and then it writes everybody and leaves the Editor running.</summary>
        public static void Write() => EditorJob.Run("SpriteTimingExport", () =>
        {
            if (!EditorJob.Started) return Export();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);     // nothing on the floor but the two of them
            return Export(EditorJob.Names("-only"));
        });

        /// <summary>Writes the entries and reaches of <paramref name="only"/> (game ids or set ids), or of everybody, and returns what it did.</summary>
        public static string Export(ICollection<string> only = null)
        {
            var everybody = ActOne.Concat(ActTwo).ToList();
            bool Is(string id, string name) => string.Equals(name, id, StringComparison.OrdinalIgnoreCase) || string.Equals(name, SetId(id), StringComparison.OrdinalIgnoreCase);
            var strangers = (only ?? new string[0]).Where(name => !everybody.Any(id => Is(id, name))).ToList();
            if (strangers.Count > 0) throw new ArgumentException($"No such foe here: {string.Join(", ", strangers)}. There are {string.Join(", ", everybody)}. Nothing was written.");
            var ids = everybody.Where(id => only == null || only.Any(name => Is(id, name))).ToList();

            var faults = new List<string>();
            var entries = new Dictionary<string, string>();
            var files = new List<(string path, string text)>();
            foreach (string id in ids) Try(id, () => entries.Add(SetId(id), Entry(id)));
            foreach (string id in ids.Where(HasReach)) Try(id + "'s reach", () => files.Add(($"{Tools}{id}_reach.json", Reaches(id))));
            void Try(string what, Action act)
            {
                try { act(); }
                catch (Exception e) { faults.Add($"{what}: {e.Message}"); Debug.LogException(e); }
            }
            if (faults.Count > 0) throw new InvalidOperationException($"Nothing was written.\n{string.Join("\n", faults)}");

            files.Insert(0, (Played, Merged(File.Exists(Played) ? File.ReadAllText(Played).Replace("\r\n", "\n") : "", entries, out string changes)));
            Replace(files);
            return $"wrote {string.Join(", ", files.Select(f => f.path))}\n{changes}";
        }

        /// <summary>
        /// played.json with these entries in it. Every other entry keeps its text, and all keep their places, so what didn't change shows no difference.
        /// </summary>
        static string Merged(string was, IReadOnlyDictionary<string, string> entries, out string changes)
        {
            string Whole(IEnumerable<string> all) => "{\n" + string.Join(",\n", all) + "\n}\n";
            var old = Regex.Matches(was, "^ \"(\\w+)\": \\{.*?^ \\}", RegexOptions.Multiline | RegexOptions.Singleline).Cast<Match>().Select(m => (set: m.Groups[1].Value, text: m.Value)).ToList();
            if (was.Length > 0 && Whole(old.Select(e => e.text)) != was)
                throw new InvalidDataException($"{Played} is not laid out as this writes it, so its other entries could get lost. Put its last good version back first. Nothing was written.");
            var added = entries.Keys.Where(set => old.All(e => e.set != set)).ToList();
            var changed = old.Where(e => entries.TryGetValue(e.set, out string text) && text != e.text).Select(e => e.set).ToList();
            foreach (string set in changed.Intersect(ActOne.Select(SetId)))
                Debug.LogWarning($"SpriteTimingExport: the entry of {set} changed, and his sheets were drawn to the old one. Look at the difference before you keep it.");
            changes = $"played.json: new {Listed(added)}; changed {Listed(changed)}; written again without a change {Listed(entries.Keys.Except(added).Except(changed))}.";
            return Whole(old.Select(e => entries.TryGetValue(e.set, out string text) ? text : e.text).Concat(added.Select(set => entries[set])));
        }

        static string Listed(IEnumerable<string> names) => names.Any() ? string.Join(", ", names) : "none";

        /// <summary>
        /// Puts every text beside its file first and then in its place, so no reader finds half a file and a full disk costs nothing.
        /// </summary>
        static void Replace(List<(string path, string text)> files)
        {
            string Beside(string path) => path + ".part";
            var done = new List<string>();
            try
            {
                foreach (var (path, text) in files) File.WriteAllText(Beside(path), text);
                foreach (var (path, _) in files)
                {
                    for (int tries = 1; ; tries++)
                        try
                        {
                            if (File.Exists(path)) File.Replace(Beside(path), path, null);
                            else File.Move(Beside(path), path);
                            break;
                        }
                        catch (Exception e) when (tries < 20 && e is IOException or UnauthorizedAccessException) { Thread.Sleep(100); }     // a renderer has it open
                    done.Add(path);
                }
            }
            catch (Exception e)
            {
                throw new IOException($"{e.Message} Written, each of them whole: {Listed(done)}. As it was: {Listed(files.Select(f => f.path).Except(done))}.", e);
            }
            finally
            {
                foreach (var (path, _) in files) if (File.Exists(Beside(path))) File.Delete(Beside(path));
            }
        }

        // ---- one foe on an empty floor ----

        /// <summary>A foe alone with Kage on an empty floor, without a clock of its own.</summary>
        public sealed class Ring : IDisposable
        {
            public readonly Fighter him;
            readonly FightLoop _loop;
            readonly GameObject _root = new("Drawing rate");
            readonly SimulationMode2D _mode = Physics2D.simulationMode;

            /// <param name="sprites">Draw them from their sets: for a test that looks at the set. Nothing measured here depends on it.</param>
            public Ring(string id, bool sprites = false)
            {
                try
                {
                    var b = new FightBuilder(_root.transform, 45, manualClock: true);
                    b.Context.SpriteFighters = sprites;
                    b.AddGround();
                    var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput());
                    him = b.Spawn(CharacterCatalog.Get(id), 1, new ScriptedInput());
                    b.Build().Begin();
                    _loop = b.Loop;
                    kage.ResetForRound(-6f, 1f);
                    Place();
                }
                catch { Dispose(); throw; }
            }

            void Place() { him.ResetForRound(5f, -1f); him.BeginFight(); _loop.StepHeadless(); }

            /// <summary>Metres a frame once he is under way in a phase of his.</summary>
            public float Pace(FState state, bool back, int phase = 0)
            {
                Place();
                if (phase > 0) him.Phases.JumpTo(phase);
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

        /// <summary>Metres a frame, the slower of forward and back. For Act I that is his first phase, which is his slowest; for Act II's own the slowest there is.</summary>
        public static float Pace(Ring ring, FState state)
        {
            int phases = ActTwo.Contains(ring.him.CharacterId) ? ring.him.Phases?.Count ?? 1 : 1;
            return Enumerable.Range(0, phases).SelectMany(phase => new[] { ring.Pace(state, false, phase), ring.Pace(state, true, phase) }).Where(p => p > .001f).DefaultIfEmpty(0f).Min();
        }

        // ---- his moves ----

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
            return WithWhatFollows(him, moves);
        }

        static List<MoveDef> WithWhatFollows(Fighter him, List<MoveDef> moves)
        {
            bool steps = ActTwo.Contains(him.CharacterId);
            for (int i = 0; i < moves.Count; i++)
                foreach (var next in new[] { moves[i].onContact, moves[i].counterAnswer, moves[i].braceAnswer, moves[i].whiff, moves[i].then }.Concat(steps ? Started(moves[i]) : new MoveDef[0]))
                    if (next != null && !moves.Contains(next)) moves.Add(next);
            return moves.Distinct().ToList();
        }

        /// <summary>
        /// Every move his fight plays, and the slowest it is played at. For Act I's foes that is every move at the speed of the slowest phase. Raikon's set is
        /// the largest (SAN-198), so each of his moves counts at the slowest phase that plays it, and the retired six (Thunder Swing, Storm Break, Skyfall, the
        /// Redline Counters and their answer), which no phase enables, don't count. A clip still names them. Act II's own go by the phase as he does, but
        /// they keep the moves no phase is seen to play, at the slowest: their code may start one, and a clip drawn too sparsely is worse than a few drawings
        /// too many.
        /// </summary>
        public static Dictionary<MoveDef, float> Speeds(Fighter him)
        {
            float slowest = Slowest(him);
            bool actTwo = ActTwo.Contains(him.CharacterId);
            if (him.CharacterId != Raikon.Id && !actTwo) return Moves(him).ToDictionary(m => m, _ => slowest);
            var found = new Dictionary<MoveDef, float>();
            for (int phase = 0; phase < (him.Phases?.Count ?? 0); phase++)
            {
                him.Phases.JumpTo(phase);
                var starts = him.Character.abilities.Where(him.AbilityEnabled).Select(him.AbilityMove).Where(m => m != null).Select(m => m.variantFor?.Invoke(him) ?? m).ToList();
                if (starts.Contains(RaikonAscendant.ArcAnchor)) starts.Add(RaikonAscendant.ArcAnchorRecall);
                foreach (var move in WithWhatFollows(him, him.moves.All.Concat(starts).Append(him.Phases.Current.enterMove).Where(m => m != null).ToList()))
                    {
                    float rate = move.trueTime ? 1f : him.PlaybackRate;
                    found[move] = found.TryGetValue(move, out float speed) ? Mathf.Min(speed, rate) : rate;
                }
            }
            if (actTwo)
            {
                var played = new HashSet<string>(found.Keys.Select(m => m.id));
                var rest = Moves(him).Concat(WithWhatFollows(him, Kept(him).ToList())).Distinct().Where(m => !played.Contains(m.id)).ToList();
                foreach (var move in rest) found[move] = move.trueTime ? 1f : slowest;
                if (him.Phases != null && rest.Count > 0)
                    Debug.Log($"SpriteTimingExport: {him.CharacterId}: no phase is seen to play {string.Join(", ", rest.Select(m => m.id).Distinct())}. They are written at his slowest.");
            }
            him.Phases?.JumpTo(0);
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

        /// <summary>
        /// The moves an action on a frame of this one may start: <c>.Step(30, f => f.StartMove(low))</c> holds "low" in the object the compiler made for it.
        /// One named by a static field isn't held there: <see cref="Kept"/> finds it.
        /// </summary>
        static IEnumerable<MoveDef> Started(MoveDef move)
        {
            var seen = new HashSet<object>();
            IEnumerable<MoveDef> In(object held)
            {
                if (held == null || !held.GetType().Name.Contains("DisplayClass") || !seen.Add(held)) return new MoveDef[0];
                return held.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Select(f => f.GetValue(held)).ToList()
                    .SelectMany(value => value is Delegate act ? In(act.Target) : AsMoves(value).Concat(In(value)));
            }
            return move.steps.SelectMany(step => In(step.act.Target)).Where(m => m != move).ToList();
        }

        /// <summary>
        /// The moves his own classes hold in a field (TsugumiAbilities, HollowWardMoves, EchoWardStyle), for those that only code of theirs starts and nothing
        /// above leads to. And the kunai, for whoever may throw it: it belongs to no set.
        /// </summary>
        static IEnumerable<MoveDef> Kept(Fighter him)
        {
            const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            static bool Holds(FieldInfo field) => typeof(MoveDef).IsAssignableFrom(field.FieldType) || typeof(IEnumerable<MoveDef>).IsAssignableFrom(field.FieldType) ||
                typeof(IDictionary).IsAssignableFrom(field.FieldType) && field.FieldType.GetGenericArguments().Any(typeof(MoveDef).IsAssignableFrom);
            string set = SetId(him.CharacterId), echo = set.StartsWith("Hollow", StringComparison.Ordinal) ? "Echo" + set.Substring("Hollow".Length) : set;
            var held = typeof(Fighter).Assembly.GetTypes()
                .Where(t => !t.IsNested && !t.ContainsGenericParameters && (t.Name.StartsWith(set, StringComparison.Ordinal) || t.Name.StartsWith(echo, StringComparison.Ordinal)))
                .SelectMany(t => t.GetFields(Declared | BindingFlags.Static)).Where(Holds).Select(f => f.GetValue(null)).ToList();
            for (var type = him.moves.GetType(); him.moves is FoeMoves && type != typeof(FoeMoves); type = type.BaseType)
                held.AddRange(type.GetFields(Declared | BindingFlags.Instance).Where(Holds).Select(f => f.GetValue(him.moves)));
            if (him.Has(CharacterFlags.CanThrowKunai))
                held.Add((typeof(Fighter).GetField("KunaiThrow", BindingFlags.Static | BindingFlags.NonPublic) ?? throw new MissingFieldException("Fighter.KunaiThrow, the kunai's move, has another name now")).GetValue(null));
            return held.SelectMany(AsMoves);
        }

        static IEnumerable<MoveDef> AsMoves(object value) => value switch
        {
            MoveDef move => new[] { move },
            IEnumerable<MoveDef> moves => moves.Where(m => m != null),
            IDictionary named => named.Values.OfType<MoveDef>(),
            _ => new MoveDef[0],
        };

        // ---- what is written ----

        /// <summary>The id of a character's sprite set, whether he has one yet or not: order_ironclad's is OrderIronclad.</summary>
        public static string SetId(string character) => string.Concat(character.Split('_').Select(w => char.ToUpperInvariant(w[0]) + w.Substring(1)));

        static string F(float x) => x.ToString("0.#####", CultureInfo.InvariantCulture);

        /// <summary>His moves by the names render.py knows them by. The two rises share a clip: the longer one counts.</summary>
        static List<(string id, MoveDef move)> Named(Fighter him, IEnumerable<MoveDef> moves) =>
            moves.GroupBy(m => m == him.moves.roll ? "Roll" : m == him.moves.getUp || m == him.moves.getUpFront ? SpriteClips.GetUp : m.id)
                .OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => (g.Key, g.OrderByDescending(m => m.total).First())).ToList();

        /// <summary>His entry in played.json.</summary>
        static string Entry(string id)
        {
            using var ring = new Ring(id);
            var him = ring.him;
            float walk = Pace(ring, FState.Walk), run = Pace(ring, FState.Run);
            float speed = Slowest(him);
            var speeds = Speeds(him);
            var named = Named(him, speeds.Keys);
            if (ActTwo.Contains(id)) WarnOfTwins(him, speeds.Keys);
            // only a move that isn't played at his slowest says so: Raikon has some that are always quicker, and Akari some that keep true time
            var faster = named.Where(m => Mathf.Abs(speeds[m.move] - speed) > .0001f).Select(m => $"\"{m.id}\": {F(speeds[m.move])}").ToList();
            string own = faster.Count == 0 ? "" : $"  \"speeds\": {{{string.Join(", ", faster)}}},\n";
            var lines = named.Select(m => $"   \"{m.id}\": [{m.move.total}, [{string.Join(", ", m.move.hits.Select(h => $"[{h.from}, {h.to}]"))}]]");
            string set = SetId(id);
            CheckSheets(id, set);
            return $" \"{set}\": {{\n  \"speed\": {F(speed)}, \"walk\": {F(walk)}, \"run\": {F(run)},\n{own}  \"moves\": {{\n{string.Join(",\n", lines)}\n  }}\n }}";
        }

        /// <summary>Two moves of one id with other frames can't both be written, and the game finds their clip by the id alone.</summary>
        static void WarnOfTwins(Fighter him, IEnumerable<MoveDef> moves)
        {
            string Frames(MoveDef m) => $"{m.total} frames, hits {string.Join(" ", m.hits.Select(h => $"{h.from}-{h.to}"))}";
            foreach (var twins in moves.Where(m => m != him.moves.getUp && m != him.moves.getUpFront && m != him.moves.roll).GroupBy(m => m.id))
                if (twins.Select(Frames).Distinct().Count() > 1)
                    Debug.LogWarning($"SpriteTimingExport: {him.CharacterId} has {twins.Key} more than once ({string.Join("; ", twins.Select(Frames).Distinct())}). Only the longest is written: give the others ids of their own.");
        }

        [Serializable] class Head { public string id; }

        /// <summary>render.py looks him up by the id in his character file, which is also in the manifest of the sheets he has. None is fine, and so is a broken one.</summary>
        static void CheckSheets(string id, string set)
        {
            string manifest = Directory.Exists(Sheets + set) ? Directory.GetFiles(Sheets + set, "*_anims.json").FirstOrDefault() : null;
            if (manifest == null) return;
            string drawn;
            try { drawn = JsonUtility.FromJson<Head>(File.ReadAllText(manifest))?.id; }
            catch (Exception e) when (e is ArgumentException or IOException)
            {
                Debug.LogWarning($"SpriteTimingExport: {manifest} can't be read ({e.Message}). {id}'s times don't need it.");
                return;
            }
            if (drawn != set) throw new InvalidDataException($"{manifest} is the set \"{drawn}\", but render.py will look for \"{set}\": the id in his character file has to be that");
        }

        /// <summary>
        /// Every blow of his, for pack.py to hold the drawings to: the window's frames and hit points, and of the one that gets furthest ahead which it is, on
        /// which frame, and how far ahead of his feet and how high in metres (<see cref="SpriteBridge.Furthest"/>).
        /// </summary>
        static string Reaches(string id)
        {
            using var ring = new Ring(id);
            var him = ring.him;
            // Raikon's retired six too: a clip names them, and they have to reach as well
            var moves = Named(him, id == Raikon.Id ? Moves(him) : (IEnumerable<MoveDef>)Speeds(him).Keys);
            him.Phases?.JumpTo(0);
            var faults = new List<string>();
            string Window(MoveDef move, HitWindow w)
            {
                try
                {
                    var (point, frame, at) = SpriteBridge.Furthest(him, move, w);
                    return $"{{\"from\": {w.from}, \"to\": {w.to}, \"points\": [{string.Join(", ", w.points.Select(p => $"\"{p}\""))}], \"point\": \"{point}\", \"frame\": {frame}, \"reach\": {F(at.x)}, \"height\": {F(at.y)}}}";
                }
                catch (Exception e) { faults.Add($"{move.id}, frames {w.from} to {w.to}: {e.Message}"); return ""; }
            }
            var lines = moves.Select(m => $"  \"{m.id}\": {{\"total\": {m.move.total}, \"hits\": [{string.Join(",", m.move.hits.Select(w => "\n   " + Window(m.move, w)))}]}}").ToList();
            if (faults.Count > 0) throw new InvalidOperationException(string.Join("\n  ", faults));
            return $"{{\n \"bodyScale\": {F(him.Character.bodyScale)},\n \"moves\": {{\n{string.Join(",\n", lines)}\n }}\n}}\n";
        }
    }

    /// <summary>
    /// A production step the command line starts by name (-executeMethod). It ends Unity itself, so -quit isn't needed: with exit code 0, or with 1 and the
    /// reason in the log. Called from anywhere else, such as a test or an open Editor, it leaves Unity running and throws.
    /// </summary>
    public static class EditorJob
    {
        public static bool Started => Array.IndexOf(Environment.GetCommandLineArgs(), "-executeMethod") >= 0;

        /// <summary>
        /// The names after an option, up to the next one, parted by commas or spaces (PowerShell makes "a,b" into two arguments). Null without the option.
        /// </summary>
        public static List<string> Names(string option)
        {
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, option);
            if (at < 0) return null;
            var names = args.Skip(at + 1).TakeWhile(a => !a.StartsWith("-", StringComparison.Ordinal)).SelectMany(a => a.Split(',', ' ')).Where(a => a.Length > 0).ToList();
            return names.Count > 0 ? names : throw new ArgumentException($"{option} names nobody");
        }

        /// <summary>
        /// Runs a step and logs what it returns. With -then Class.Method the same Unity goes on to that job if the step succeeded, and that one ends it: sets are
        /// built and photographed in one start.
        /// </summary>
        public static void Run(string name, Func<string> step)
        {
            if (!Started) { Debug.Log($"{name}: {step()}"); return; }
            int code = 1;
            try
            {
                Debug.Log($"{name}: {step()}");
                code = 0;
            }
            catch (Exception e) { Debug.LogError($"{name} FAILED: {e}"); }
            if (code == 0 && Next() is { } next) next.Invoke(null, null);
            else EditorApplication.Exit(code);
        }

        static bool _went;

        static MethodInfo Next()
        {
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-then");
            if (at < 0 || at + 1 >= args.Length || _went) return null;
            _went = true;
            int dot = args[at + 1].LastIndexOf('.');
            var type = UnityEngine.Assemblies.CurrentAssemblies.GetLoadedAssemblies().Select(a => a.GetType(args[at + 1][..Mathf.Max(0, dot)])).FirstOrDefault(t => t != null);
            var method = type?.GetMethod(args[at + 1][(dot + 1)..], BindingFlags.Public | BindingFlags.Static);
            if (method == null) Debug.LogError($"-then {args[at + 1]}: there is no such job");
            return method;
        }
    }
}
