using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// What pressing the same thing over and over is worth against each boss (the owner's request, 2026-12-24), in fights of a Kage who presses one
    /// button, one who repeats one string, and one who mixes his blows, guards, steps back and jumps. Health comes back every frame, so only the exchange is
    /// measured. Written to Logs/spam-&lt;KAGE_LABEL&gt;.txt, to compare two states of the code.
    /// </summary>
    [Explicit("Measures; asserts nothing. BossAntiSpamTests holds the rules.")]
    public class BossSpamReport
    {
        internal static readonly string[] Bosses =
            { Kuroe.Id, Garan.Id, Hisame.Id, Shiden.Id, Raikon.Id, Tsugumi.Id, Sayo.Id, Utsushi.Id, Kasane.Id, Akari.Id };
        internal static readonly string[] Others = { OrderIronclad.Id, OrderShieldbearer.Id, OrderChainthrower.Id };

        /// <summary>
        /// Walks up to his foe and goes round these buttons for good, in the rhythm of OneButtonGuardTests. He presses one until its blow comes out before he goes
        /// on to the next. Knocked out of the string, he begins it again.
        /// </summary>
        internal sealed class Spammer : IInputSource
        {
            readonly string _buttons;
            int _n, _wait, _frame;
            MoveDef _was;
            public Spammer(string buttons) => _buttons = buttons;
            public void Sample() { }
            public FrameInput Poll(Fighter self)
            {
                var o = new FrameInput();
                float dx = self.opponent.Pos.x - self.Pos.x;
                if (self.InAttackMove && (self.move != _was || self.moveFrame < _frame)) _n++;       // it came out
                _was = self.IsAttacking ? self.move : null;
                _frame = self.moveFrame;
                if (self.state is FState.Hitstun or FState.Launched or FState.Down or FState.Thrown) { _n = 0; _wait = 0; return o; }
                if (_wait > 0) { _wait--; return o; }
                if (Mathf.Abs(dx) > 1.15f) { o.dx = (int)Mathf.Sign(dx); return o; }
                char b = _buttons[_n % _buttons.Length];
                o.p = b == 'P'; o.k = b == 'K'; o.s = b == 'S';
                _wait = 9;
                return o;
            }
        }

        /// <summary>A Kage who thinks: other blows each time, a guard when he sees one coming, a step back now and then, a jump.</summary>
        internal sealed class Mixer : IInputSource
        {
            readonly FightRandom _r;
            int _wait, _hold, _left;
            FrameInput _held;
            public Mixer(int seed) => _r = new FightRandom(seed);
            public void Sample() { }
            public FrameInput Poll(Fighter self)
            {
                var foe = self.opponent;
                float dx = foe.Pos.x - self.Pos.x;
                int to = (int)Mathf.Sign(dx);
                if (_hold > 0) { _hold--; return _held; }
                var o = new FrameInput();
                if (foe.IsAttacking && Mathf.Abs(dx) < 2.4f && _r.Value() < .12f) return Hold(new FrameInput { guard = true, dy = _r.Value() < .3f ? -1 : 0 }, _r.Range(14, 30));
                if (_wait > 0) { _wait--; return o; }
                if (_left <= 0)
                {
                    // a short string, then he looks at what it did
                    _left = _r.Range(1, 4);
                    if (_r.Value() < .55f) return Hold(new FrameInput { dx = -to }, _r.Range(16, 40));
                    if (_r.Value() < .2f) { _wait = 20; return new FrameInput { dy = 1, dx = to }; }
                    _wait = _r.Range(12, 40);
                    return o;
                }
                if (Mathf.Abs(dx) > 1.25f) { o.dx = to; return o; }
                int pick = _r.Range(0, 3), dir = _r.Range(0, 4);
                o.p = pick == 0; o.k = pick == 1; o.s = pick == 2;
                o.dx = dir == 1 ? to : 0;
                o.dy = dir == 2 ? -1 : 0;
                _left--;
                _wait = _r.Range(8, 18);
                return o;
            }
            FrameInput Hold(FrameInput what, int frames) { _held = what; _hold = frames; return what; }
        }

        internal sealed class Tally
        {
            public int frames, blows, landed, stopped, parried, countered, foeBlows, longest, stunned, close, shoves;
            public float dealt, taken, health;                  // health: the foe's, full
            public readonly List<float> fights = new();         // what each fight dealt the foe, a minute
            /// <summary>Damage a minute over the fights: the mean, and how far that mean itself may be off (one standard error).</summary>
            public (float mean, float error) Dealt()
            {
                float mean = fights.Average(), spread = fights.Sum(f => (f - mean) * (f - mean)) / Mathf.Max(1, fights.Count - 1);
                return (mean, Mathf.Sqrt(spread / fights.Count));
            }
            int _run;
            public Dictionary<string, int> used = new();
            float Min => frames / 3600f;
            public void Landed() { landed++; longest = Mathf.Max(longest, ++_run); }
            public void Broke() => _run = 0;
            public override string ToString() =>
                $"lands {landed / Min,5:0.0}/min ({100f * landed / Mathf.Max(1, blows),3:0}% of {blows / Min,4:0}) stopped {stopped / Min,5:0.0} parried {parried / Min,4:0.0} countered {countered / Min,4:0.0}  longest run {longest,2}  " +
                $"foe reeling {100f * stunned / frames,3:0}%  Kage within 1.2 m {100f * close / frames,3:0}%  dealt {dealt / Min,5:0} taken {taken / Min,5:0} foe blows {foeBlows / Min,4:0.0}";
        }

        internal static Tally Measure(string id, System.Func<int, IInputSource> player, int seeds, int seconds, int phase = 0, float level = .7f, System.Action<CharacterDef> change = null)
        {
            var t = new Tally();
            for (int seed = 0; seed < seeds; seed++)
            {
                var root = new GameObject("Spam");
                var simulation = Physics2D.simulationMode;
                try
                {
                    var b = new FightBuilder(root.transform, 700 + seed, manualClock: true);
                    b.AddGround();
                    var def = CharacterCatalog.Get(id);
                    change?.Invoke(def);
                    var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, player(seed));
                    var foe = b.Spawn(def, 1, new AIInputSource { level = level });
                    var ctx = b.Build();
                    ctx.Begin();
                    kage.ResetForRound(-1f, 1f); kage.BeginFight();
                    foe.ResetForRound(1f, -1f); foe.BeginFight();
                    if (foe.Phases != null && phase > 0) foe.Phases.JumpTo(Mathf.Min(phase, foe.Phases.Count - 1));
                    ctx.Events.Published += e =>
                    {
                        if (e.Type == CombatEventType.MoveStarted && e.Source == foe) t.used[e.MoveId ?? ""] = t.used.GetValueOrDefault(e.MoveId ?? "") + 1;
                        if (e.Type == CombatEventType.MoveStarted && e.Source == kage && kage.move != null && kage.move.hits.Count > 0) t.blows++;
                        if (e.Target == foe && e.Source == kage)
                        {
                            if (e.Type == CombatEventType.Hit) t.Landed();
                            else if (e.Type == CombatEventType.Blocked) { t.stopped++; t.Broke(); }
                            else if (e.Type == CombatEventType.Countered) { t.countered++; t.Broke(); }
                            else if (e.Type == CombatEventType.Parried) { t.parried++; t.Broke(); }
                        }
                        if (e.Target == kage && e.Source == foe && e.Type is CombatEventType.Hit or CombatEventType.Blocked) { t.foeBlows++; t.Broke(); }
                    };
                    float full = t.health = foe.maxHealth, before = t.dealt;
                    float hold = foe.Phases != null && phase > 0 ? full * Mathf.Min(foe.Phases.Current.at, 1f) : full;
                    for (int i = 0; i < 60 * seconds; i++)
                    {
                        float mine = kage.health, his = foe.health;
                        b.Loop.StepHeadless();
                        t.taken += Mathf.Max(0f, mine - kage.health);
                        t.dealt += Mathf.Max(0f, his - foe.health);
                        kage.health = kage.maxHealth;
                        foe.health = hold;
                        t.frames++;
                        if (foe.state is FState.Hitstun or FState.Launched or FState.Down) t.stunned++;
                        if (Mathf.Abs(kage.Pos.x - foe.Pos.x) < 1.2f) t.close++;
                    }
                    t.fights.Add((t.dealt - before) * 60f / seconds);
                }
                finally { Object.DestroyImmediate(root); GameFeel.ManualClock = null; Physics2D.simulationMode = simulation; }
            }
            return t;
        }

        /// <summary>
        /// The same without the test runner, in each phase of a boss, and what he used: for whoever has just made one.
        /// <code>py Tools/kage_unity.py bouts -executeMethod Kage.Tests.BossSpamReport.CommandLine -ids gonryu,kasane -seeds 4 -seconds 20 -report Logs/bouts.txt</code>
        /// </summary>
        public static void CommandLine()
        {
            var args = System.Environment.GetCommandLineArgs();
            string One(string name, string none) { int i = System.Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1].Trim() : none; }
            int seeds = int.Parse(One("-seeds", "4")), seconds = int.Parse(One("-seconds", "20"));
            float level = float.Parse(One("-level", ".8"), System.Globalization.CultureInfo.InvariantCulture);
            bool good = true;
            using (var w = new StreamWriter(One("-report", "Logs/bouts.txt")))
                foreach (string id in One("-ids", Kasane.Id).Split(','))
                {
                    int phases = Mathf.Max(1, BossCatalog.Get(id)?.Count ?? 1);
                    for (int phase = 0; phase < phases; phase++)
                    {
                        var used = new Dictionary<string, int>();
                        foreach (var (name, player) in new (string, System.Func<int, IInputSource>)[]
                            { ("S S S S", _ => new Spammer("S")), ("PPKS", _ => new Spammer("PPKS")), ("mixed", s => new Mixer(900 + s)) })
                            try
                            {
                                var t = Measure(id, player, seeds, seconds, phase, level);
                                w.WriteLine($"{id,-10} phase {phase + 1} {name,-9} {t}");
                                foreach (var u in t.used) used[u.Key] = used.GetValueOrDefault(u.Key) + u.Value;
                            }
                            catch (System.Exception e) { good = false; w.WriteLine($"{id,-10} phase {phase + 1} {name,-9} BROKE: {e}"); }
                        w.WriteLine("    used: " + string.Join(", ", used.OrderByDescending(u => u.Value).Select(u => $"{u.Key} {u.Value}")));
                        w.Flush();
                    }
                }
            UnityEditor.EditorApplication.Exit(good ? 0 : 1);
        }

        [Test]
        public void Report()
        {
            string label = System.Environment.GetEnvironmentVariable("KAGE_LABEL") ?? "now";
            using var w = new StreamWriter($"Logs/spam-{label}.txt");
            foreach (string id in Bosses.Concat(Others))
            {
                float level = LevelOf(id);
                foreach (var (name, player) in new (string, System.Func<int, IInputSource>)[]
                    { ("S S S S", _ => new Spammer("S")), ("PPKS", _ => new Spammer("PPKS")), ("mixed", s => new Mixer(900 + s)) })
                {
                    var t = Measure(id, player, 10, 20, 0, level);
                    w.WriteLine($"{id,-18} {name,-9} {t}");
                }
                w.Flush();
            }
        }

        /// <summary>
        /// Every blow that lands on a boss in many fights, with what he was doing when it did, to Logs/openings-&lt;KAGE_LABEL&gt;.csv, and what each fight cost him to
        /// Logs/fights-&lt;KAGE_LABEL&gt;.csv. KAGE_IDS names the bosses (all of them), KAGE_FIGHTS how many fights of each kind (60), KAGE_PHASE the phase
        /// they are fought in, from 0.
        /// </summary>
        [Test, Timeout(1800000)]
        public void Openings()
        {
            string label = System.Environment.GetEnvironmentVariable("KAGE_LABEL") ?? "now";
            var ids = System.Environment.GetEnvironmentVariable("KAGE_IDS")?.Split(',') ?? Bosses;
            int fights = int.TryParse(System.Environment.GetEnvironmentVariable("KAGE_FIGHTS"), out int n) ? n : 60;
            int phase = int.TryParse(System.Environment.GetEnvironmentVariable("KAGE_PHASE"), out int p) ? p : 0;
            Openings(label, ids, fights, phase, new[] { "S", "PPKS", "mixed" });
        }

        /// <summary>
        /// The same without the test runner, in every phase: Logs/openings-LABEL-PHASE.csv and Logs/fights-LABEL-PHASE.csv.
        /// <code>py Tools/kage_unity.py openings -executeMethod Kage.Tests.BossSpamReport.OpeningsCommandLine -ids gonryu,kasane -fights 8 -keys S,PPKS -label now</code>
        /// </summary>
        public static void OpeningsCommandLine()
        {
            var args = System.Environment.GetCommandLineArgs();
            string One(string name, string none) { int i = System.Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1].Trim() : none; }
            // a foe may bring his level with him: hollow_ward:.57. Kage fights with -weapon (fists: none)
            var asked = One("-ids", Kasane.Id).Split(',').Select(i => i.Split(':')).ToArray();
            var ids = asked.Select(i => i[0]).ToArray();
            foreach (var i in asked) if (i.Length > 1) Levels[i[0]] = float.Parse(i[1], System.Globalization.CultureInfo.InvariantCulture);
            _weapon = One("-weapon", null);
            try
            {
                for (int phase = 0; phase < Mathf.Max(1, ids.Max(id => BossCatalog.Get(id)?.Count ?? 1)); phase++)
                    Openings($"{One("-label", "now")}-{phase + 1}", ids, int.Parse(One("-fights", "8")), phase, One("-keys", "S,PPKS,mixed").Split(','));
            }
            catch (System.Exception e) { Debug.LogException(e); UnityEditor.EditorApplication.Exit(1); return; }
            UnityEditor.EditorApplication.Exit(0);
        }

        static readonly string[] ActThreeRoad = { OrderMirror.Id, OrderStalker.Id, OrderHalberdier.Id, OrderLamp.Id, OrderPowder.Id, OrderDancer.Id, OrderBreaker.Id, OrderMute.Id, OrderGuard.Id };
        static readonly Dictionary<string, float> Levels = new();
        static string _weapon;
        /// <summary>His mind at the level asked for. One of Act II's road foes has the style he has on its roads.</summary>
        static AIInputSource Mind(string id) => new() { level = LevelOf(id), chapter = ActTwoRoadStyles.Makers.ContainsKey(id) && id.StartsWith("hollow_") ? ActTwoRoadStyles.Chapter : null };

        static float LevelOf(string id) => Levels.TryGetValue(id, out float asked) ? asked : ActThreeRoad.Contains(id) ? .64f : ActTwoSubBossLadder.Ladder.Any(t => t.id == id) || ActThreeSubBossLadder.Ladder.Any(t => t.id == id) || id == Akari.Id ? .8f : .7f;

        const System.Reflection.BindingFlags Inner = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        static readonly System.Reflection.MethodInfo StrikeBoxOf = typeof(Fighter).GetMethod("StrikeBox", Inner), LoggedBy = typeof(Fighter).GetMethod("Logged", Inner);
        static readonly System.Reflection.PropertyInfo StunOf = typeof(Fighter).GetProperty("StunLeft", Inner);
        static bool Met(Fighter foe, HitWindow window, Fighter kage) => (bool)LoggedBy.Invoke(foe, new object[] { window, kage });

        static void Openings(string label, string[] ids, int fights, int phase, string[] buttons)
        {
            using var hits = new StreamWriter($"Logs/openings-{label}.csv");
            using var sums = new StreamWriter($"Logs/fights-{label}.csv");
            using var moves = new StreamWriter($"Logs/moves-{label}.csv");       // each move he began: how often, how often it was cut off before its last blow, and what it did to Kage
            moves.WriteLine("id,keys,move,begun,cut,landed,damage");
            // each blow of his that came out: how far off Kage was, what it swept (his root space, up to where the bodies are), what Kage was doing, and whether it met him
            using var blows = new StreamWriter($"Logs/blows-{label}.csv");
            blows.WriteLine("id,keys,move,blow,apart,ahead,from,to,low,high,kage,kagemove,kageframe,stunleft,met");
            var did = new SortedDictionary<string, (int begun, int cut, int landed, float damage)>();
            hits.WriteLine("id,keys,fight,frame,move,window,damage,crit,counter,punish,run,state,his,at,first,last,total,guard,posture,apart,stage");
            sums.WriteLine("id,keys,fight,health,dealt,taken,landed,stopped,parried,longest,reeling,broken,shoves,known,knownframes,free,guard,windup,strikes,open,begun,cut,shovecut");
            foreach (string id in ids)
                foreach (string keys in buttons)
                    for (int fight = 0; fight < fights; fight++)
                    {
                        var root = new GameObject("Openings");
                        var simulation = Physics2D.simulationMode;
                        try
                        {
                            var b = new FightBuilder(root.transform, 700 + fight, manualClock: true);
                            b.AddGround();
                            var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, keys == "mixed" ? new Mixer(900 + fight) : new Spammer(keys));
                            var foe = b.Spawn(CharacterCatalog.Get(id), 1, Mind(id));
                            if (_weapon != null) kage.EquipWeapon(_weapon);
                            var ctx = b.Build();
                            ctx.Begin();
                            kage.ResetForRound(-1f, 1f); kage.BeginFight();
                            foe.ResetForRound(1f, -1f); foe.BeginFight();
                            float hold = foe.maxHealth;
                            if (foe.Phases != null && phase > 0)
                            {
                                foe.Phases.JumpTo(Mathf.Min(phase, foe.Phases.Count - 1));
                                hold *= Mathf.Min(foe.Phases.Current.at, 1f);
                            }
                            int frame = 0, run = 0, landed = 0, stopped = 0, parried = 0, longest = 0, reeling = 0, broken = 0, shoves = 0;
                            float dealt = 0f, taken = 0f, posture = 0f;
                            var state = foe.state;
                            MoveDef his = null;
                            var swung = new Dictionary<HitWindow, string>();
                            int at = 0;
                            bool guard = false;
                            // by name, so that a state of the code without it can be measured too
                            var known = typeof(AIInputSource).GetProperty("SpamStage");
                            int stage = 0, knownFrames = 0;
                            float afterwards = 0f;
                            // how he spends the fight, frames: free, behind his guard, before his first blow, from that to his last, and open after it. And the moves he began, those cut off before their first blow
                            int free = 0, guarding = 0, windup = 0, strikes = 0, open = 0, begun = 0, cut = 0, shoveCut = 0;
                            ctx.Events.Published += e =>
                            {
                                if (e.Type == CombatEventType.MoveStarted && e.Source == foe && (e.MoveId?.Contains("Shove") == true || e.MoveId == "utsushi.emptyPalm" || e.MoveId is AkariFight.RingRepulseId)) shoves++;
                                if (e.Type == CombatEventType.GuardBroken && e.Target == foe) broken++;
                                if (e.Source == foe && e.Type is CombatEventType.MoveStarted or CombatEventType.Hit && e.Source == foe)
                                {
                                    string key = $"{id},{keys},{e.MoveId}";
                                    var d = did.GetValueOrDefault(key);
                                    did[key] = e.Type == CombatEventType.Hit ? (d.begun, d.cut, d.landed + 1, d.damage + e.Damage) : (d.begun + 1, d.cut, d.landed, d.damage);
                                }
                                if (e.Source == foe && e.Target == kage && e.Type is CombatEventType.Hit or CombatEventType.Blocked) run = 0;
                                if (e.Source != kage || e.Target != foe) return;
                                if (e.Type == CombatEventType.Blocked) { stopped++; run = 0; }
                                if (e.Type is CombatEventType.Parried or CombatEventType.Countered) { parried++; run = 0; }
                                if (e.Type != CombatEventType.Hit) return;
                                landed++;
                                longest = Mathf.Max(longest, ++run);
                                int first = his?.hits.Count > 0 ? his.hits.Min(h => h.from) : -1, last = his?.hits.Count > 0 ? his.hits.Max(h => h.to) : -1;
                                hits.WriteLine(System.FormattableString.Invariant($"{id},{keys},{fight},{frame},{e.MoveId},{e.Window},{e.Damage:0.##},{(e.Crit ? 1 : 0)},{(foe.LastHitCounter ? 1 : 0)},{(foe.LastHitPunish ? 1 : 0)},{run},{state},{his?.id},{at},{first},{last},{his?.total ?? 0},{(guard ? 1 : 0)},{posture:0.00},{Mathf.Abs(kage.Pos.x - foe.Pos.x):0.00},{stage}"));
                            };
                            for (; frame < 60 * 20; frame++)
                            {
                                var before = his;
                                int beforeAt = at;
                                (state, his, at, guard, posture) = (foe.state, foe.IsAttacking ? foe.move : null, foe.moveFrame, foe.IsGuarding, foe.PostureFill);
                                if (his != null && his.hits.Count > 0)
                                {
                                    int from = his.hits.Min(h => h.from), to = his.hits.Max(h => h.to);
                                    if (at < from) windup++; else if (at <= to) strikes++; else open++;
                                    if (his != before || at < beforeAt) begun++;
                                }
                                else if (guard || state == FState.Blockstun) guarding++;
                                else if (his == null && state is FState.Idle or FState.Walk or FState.Run) free++;
                                if (before != null && before.hits.Count > 0 && beforeAt < before.hits.Min(h => h.from) && state is FState.Hitstun or FState.Launched or FState.Down)
                                {
                                    cut++;
                                    string key = $"{id},{keys},{before.id}";
                                    var d = did.GetValueOrDefault(key);
                                    did[key] = (d.begun, d.cut + 1, d.landed, d.damage);
                                    if (AbilityCatalog.Get(before.id)?.pushAway == true) shoveCut++;
                                }
                                if (his != null)
                                    for (int w = 0; w < his.hits.Count; w++)
                                    {
                                        var window = his.hits[w];
                                        if (at < window.from) { swung.Remove(window); continue; }
                                        if (swung.TryAdd(window, null))
                                        {
                                            var box = (Rect)StrikeBoxOf.Invoke(foe, new object[] { his, window });
                                            swung[window] = System.FormattableString.Invariant($"{id},{keys},{his.id},{w},{Mathf.Abs(kage.Pos.x - foe.Pos.x):0.00},{(kage.Pos.x - foe.Pos.x) * foe.facing:0.00},{box.xMin:0.00},{box.xMax:0.00},{box.yMin:0.00},{box.yMax:0.00},{kage.state},{(kage.IsAttacking ? kage.move?.id : "")},{kage.moveFrame},{StunOf.GetValue(kage)}");
                                        }
                                        if (swung[window] != "" && (at >= window.to || Met(foe, window, kage)))
                                        {
                                            blows.WriteLine($"{swung[window]},{(Met(foe, window, kage) ? 1 : 0)}");
                                            swung[window] = "";
                                        }
                                    }
                                else swung.Clear();
                                stage = known != null ? (int)known.GetValue(foe.input) : 0;
                                float mine = kage.health, left = foe.health;
                                b.Loop.StepHeadless();
                                taken += Mathf.Max(0f, mine - kage.health);
                                dealt += Mathf.Max(0f, left - foe.health);
                                if (stage > 0) { knownFrames++; afterwards += Mathf.Max(0f, left - foe.health); }
                                kage.health = kage.maxHealth;
                                foe.health = hold;
                                if (foe.state is FState.Hitstun or FState.Launched or FState.Down) reeling++;
                            }
                            sums.WriteLine(System.FormattableString.Invariant($"{id},{keys},{fight},{foe.maxHealth:0},{dealt * 3:0.0},{taken * 3:0.0},{landed * 3},{stopped * 3},{parried * 3},{longest},{reeling / 12f:0.0},{broken * 3},{shoves * 3},{afterwards:0.0},{knownFrames},{free / 12f:0.0},{guarding / 12f:0.0},{windup / 12f:0.0},{strikes / 12f:0.0},{open / 12f:0.0},{begun * 3},{cut * 3},{shoveCut * 3}"));
                        }
                        finally { Object.DestroyImmediate(root); GameFeel.ManualClock = null; Physics2D.simulationMode = simulation; }
                    }
            foreach (var (key, d) in did) moves.WriteLine(System.FormattableString.Invariant($"{key},{d.begun},{d.cut},{d.landed},{d.damage:0}"));
        }

        /// <summary>
        /// Fights blow by blow: what he throws, what comes of it, and how far the answer has gone. KAGE_FIGHT names them, such as garan:PPKS:700,akari:S:701 (who,
        /// buttons, seed). Written to Logs/spam-trace.txt.
        /// </summary>
        [Test]
        public void Trace()
        {
            using var w = new StreamWriter("Logs/spam-trace.txt");
            foreach (string fight in (System.Environment.GetEnvironmentVariable("KAGE_FIGHT") ?? "garan:PPKS:700").Split(',')) Trace(w, fight.Split(':'));
        }

        /// <summary>The same without the test runner, a fight's phase as a fourth word: -fight shizune:S:700:1. Written to Logs/spam-trace.txt.</summary>
        public static void TraceCommandLine()
        {
            var args = System.Environment.GetCommandLineArgs();
            using (var w = new StreamWriter("Logs/spam-trace.txt"))
                foreach (string fight in args[System.Array.IndexOf(args, "-fight") + 1].Trim().Split(',')) Trace(w, fight.Split(':'));
            UnityEditor.EditorApplication.Exit(0);
        }

        static void Trace(StreamWriter w, string[] ask)
        {
            w.WriteLine("==== " + string.Join(" ", ask));
            var root = new GameObject("Trace");
            var simulation = Physics2D.simulationMode;
            try
            {
                var b = new FightBuilder(root.transform, int.Parse(ask[2]), manualClock: true);
                b.AddGround();
                var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new Spammer(ask[1]));
                var ai = new AIInputSource { level = LevelOf(ask[0]) };
                var foe = b.Spawn(CharacterCatalog.Get(ask[0]), 1, ai);
                var ctx = b.Build();
                ctx.Begin();
                kage.ResetForRound(-1f, 1f); kage.BeginFight();
                foe.ResetForRound(1f, -1f); foe.BeginFight();
                float full = foe.maxHealth;
                if (ask.Length > 3 && foe.Phases != null && int.Parse(ask[3]) > 0) { foe.Phases.JumpTo(int.Parse(ask[3])); full *= Mathf.Min(foe.Phases.Current.at, 1f); }
                int frame = 0;
                ctx.Events.Published += e =>
                {
                    if (e.Type is CombatEventType.MoveStarted or CombatEventType.Hit or CombatEventType.Blocked or CombatEventType.Parried or CombatEventType.Countered or CombatEventType.GuardBroken)
                        w.WriteLine($"{frame,4} {(e.Source == kage ? "Kage" : ask[0]),-8} {e.Type,-11} {e.MoveId,-24} stage {ai.SpamStage} one {ai.ReadsOneButton} string {ai.ReadsString} foe {foe.state} posture {foe.PostureFill:0.00} apart {Mathf.Abs(kage.Pos.x - foe.Pos.x):0.00} hits {foe.HitsTakenInARow} guard {foe.IsGuarding} | {ai.LastStyleRule} | Kage {kage.state} {kage.moveFrame}");
                };
                for (; frame < 60 * 14; frame++) { b.Loop.StepHeadless(); kage.health = kage.maxHealth; foe.health = full; }
            }
            finally { Object.DestroyImmediate(root); GameFeel.ManualClock = null; Physics2D.simulationMode = simulation; }
        }
    }
}
