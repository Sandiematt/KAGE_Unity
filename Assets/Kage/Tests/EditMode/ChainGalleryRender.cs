using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Kage.Rules;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// Pictures of Kage's chained executions (<see cref="ChainExecutions"/>) as the game shows them, and what happened on each frame of them. Like <see cref="KageGallery"/> it draws and
    /// writes files, judges nothing, and the test runner knows nothing of it:
    /// <code>py Tools/kage_unity.py chain -executeMethod Kage.Tests.ChainGallery.CommandLine -weapon mumei,tsubame -out Logs/chain</code>
    /// For each weapon he stands among three mini-bosses with the full streak on and kills them one after the other: <c>&lt;weapon&gt;.png</c> has the streak in a picture every
    /// <c>-every</c> frames of the screen (3 when left out), <c>&lt;weapon&gt;.txt</c> each frame of the fight. With <c>-each</c> every execution of the weapon is played once, on its own sheet.
    /// <c>-nopictures</c> writes the frames alone, and <c>-scenes</c> what comes of a guard, a dodge, a blow, a wall and each way of the stick (<c>&lt;weapon&gt;-scenes.txt</c>). A weapon
    /// whose streak does not take all three is an error. <c>-road act1.stretch2,act1.stretch3</c> plays whole roads instead, wave by wave as the campaign does, with a Kage who walks up
    /// and strikes: each foe's end is a line of <c>road-&lt;stage&gt;-&lt;weapon&gt;.txt</c>. No foe is weakened there and no finisher asked for.
    /// </summary>
    public static class ChainGallery
    {
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        const int Width = 1280, Height = 720, Tile = 3;

        static readonly string[] All = { "mumei", "kagetsu", "shizuka", "tsubame", "mizuchi", "nichirin", "yamigama", "onikiri", "iwakudaki", "raiko_no_tachi", "fists" };
        static string[] Victims = { OrderIronclad.Id, OrderChainthrower.Id, HollowHusk.Id };

        /// <summary>Kage's hands: what he does on a frame is asked of the picture.</summary>
        sealed class Hands : IInputSource
        {
            public Func<Fighter, FrameInput> says = _ => default;
            public void Sample() { }
            public FrameInput Poll(Fighter self) => says(self);
        }

        public static void CommandLine()
        {
            string[] args = Environment.GetCommandLineArgs();
            string After(string name, string otherwise) => Array.IndexOf(args, name) is >= 0 and var at && at + 1 < args.Length ? args[at + 1] : otherwise;
            string folder = After("-out", "Logs/chain");
            int every = int.Parse(After("-every", "3")), failed = 0;
            bool pictures = !args.Contains("-nopictures"), each = args.Contains("-each"), scenes = args.Contains("-scenes");
            string which = After("-weapon", "all");
            if (After("-foes", null) is { } foes) Victims = foes.Split(',');
            Directory.CreateDirectory(folder);
            float captureBefore = Time.captureDeltaTime;
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                Time.captureDeltaTime = ActTwoGalleryStage.Dt;
                Finishers.InHeadless = true;        // without effects the stage is a headless fight, which has none unless it asks
                foreach (string weapon in which == "all" ? All : which.Split(','))
                {
                    try
                    {
                        if (After("-road", null) is { } roads) foreach (string road in roads.Split(',')) Road(road, weapon, folder);
                        else if (each) Each(weapon, folder, every);
                        else if (scenes && (!pictures || weapon == which.Split(',')[0])) { Streak(weapon, folder, every, pictures); Scenes(weapon, folder); Live(weapon, folder); }
                        else Streak(weapon, folder, every, pictures);
                    }
                    catch (Exception e) { failed++; Debug.LogError($"[Chain gallery] {weapon}: {e}"); }
                    KageGallery.LetGo();
                }
            }
            finally
            {
                Finishers.InHeadless = false;
                Tuning.ClearOverrides();
                Time.captureDeltaTime = captureBefore;
            }
            foreach (string note in ActTwoGalleryStage.Notes) Debug.Log("[Chain gallery] note: " + note);
            Debug.Log($"[Chain gallery] done, {failed} failed");
            if (Application.isBatchMode) EditorApplication.Exit(failed > 0 ? 1 : 0);
        }

        static ActTwoGalleryStage On(string weapon, bool shown, params string[] foes)
        {
            var def = CharacterCatalog.Get(KageCharacter.Id);
            (def.weaponId, def.weaponLevel, def.family) = (weapon, 1, WeaponFamilies.FamilyIdOf(weapon));
            var all = (Dictionary<string, CharacterDef>)typeof(CharacterCatalog).GetField("_defs", Any).GetValue(null);
            var was = all[KageCharacter.Id];
            all[KageCharacter.Id] = def;
            ActTwoGalleryStage stage;
            try { stage = new ActTwoGalleryStage("act1.stretch4"); }
            finally { all[KageCharacter.Id] = was; }
            stage.Rig.cam.aspect = 16f / 9f;
            stage.Heal = false;
            stage.Effects = shown;
            foreach (string foe in foes) stage.Enter(foe);
            return stage;
        }

        static void Place(ActTwoGalleryStage stage, Hands hands, params float[] at)
        {
            bool shown = stage.Effects;
            stage.Effects = false;
            stage.Stand(stage.Hero, stage.X, 1f, hands);
            for (int i = 0; i < stage.Foes.Count; i++) stage.Stand(stage.Foes[i], stage.X + at[i], -Mathf.Sign(at[i]), stage.Still(stage.Foes[i]));
            for (int i = 0; i < 14; i++) stage.Step();
            stage.Effects = shown;
            stage.Rig.targets.Clear();
            stage.Rig.targets.Add(stage.Hero.rig.Bone(B.Hips));
            foreach (var foe in stage.Foes) stage.Rig.targets.Add(foe.rig.Bone(B.Hips));
            stage.Rig.Snap();
        }

        /// <summary>One line of the frame file: his move and its frame, where everybody stands, and what is held.</summary>
        static string Line(ActTwoGalleryStage stage, bool ran)
        {
            var kage = stage.Hero;
            var def = kage.Execution;
            var foes = stage.Foes.Select(f => $"{f.CharacterId.Replace("order_", "").Replace("hollow_", "")} {f.Pos.x - stage.X:0.000}{(f.Pinned ? "*" : "")} {f.state}{(f.Pinned ? "/" + f.HeldAs : "")} {f.health:0}");
            string marks = def == null ? "" : kage.moveFrame == def.warpEnd ? " WARPED" : kage.moveFrame == def.lethalFrame ? " LETHAL" : Array.IndexOf(def.blows, kage.moveFrame) >= 0 ? " BLOW" : "";
            return $"{stage.Fight.Clock.Frame,4} {(ran ? "  " : "||")} {kage.state,-9} {kage.move?.id,-26} {kage.moveFrame,3} x{kage.ChainCount} kage {kage.Pos.x - stage.X:0.000} {(kage.facing > 0f ? ">" : "<")} " +
                $"{kage.Sprites?.Clip.id}@{kage.Sprites?.Exposure:0.00}{marks} | {string.Join(" | ", foes)} | next {kage.ChainTarget?.CharacterId}";
        }

        static void Streak(string weapon, string folder, int every, bool pictures)
        {
            using var stage = On(weapon, pictures, Victims);
            var hands = new Hands();
            Place(stage, hands, 1.3f, 3.4f, -.8f);
            var kage = stage.Hero;
            stage.Foes[0].health = stage.Foes[0].maxHealth * .02f;
            var log = new StringBuilder();
            using var events = new CombatEventLog(stage.Fight.Events);
            // the opener, and a button on the lethal frame of each kill; the stick at rest
            hands.says = f => f.Execution is { } def ? new FrameInput { s = f.moveFrame == def.lethalFrame } : new FrameInput { s = f.state == FState.Idle && f.ChainCount == 0 && stage.Foes[0].state != FState.KO };
            var shots = new List<(Texture2D shot, string text)>();
            int after = 0;
            for (int i = 0; i < 420 && after < 40; i++)
            {
                bool ran = stage.Step();
                if (pictures) stage.Rig.Follow(ActTwoGalleryStage.Dt);
                log.AppendLine(Line(stage, ran));
                if (pictures && i % every == 0) shots.Add((stage.Shoot(Width, Height), $"{i}  {kage.move?.id?.Replace("Takedown", "")} {kage.moveFrame}{(ran ? "" : " held")}"));
                if (stage.Foes.All(f => f.state == FState.KO)) after++;
            }
            log.AppendLine().AppendLine(string.Join("\n", events.Lines()));
            File.WriteAllText(Path.Combine(folder, weapon + ".txt"), log.ToString());
            if (pictures) Save(shots, Path.Combine(folder, weapon + ".png"), 7);
            int kills = events.Count(CombatEventType.KnockedOut), links = events.Count(CombatEventType.ChainStarted) + events.Count(CombatEventType.ChainLinked);
            if (kills != Victims.Length || links != Victims.Length) throw new InvalidOperationException($"{links} links and {kills} kills of {Victims.Length}");
        }

        /// <summary>Everything that can come between two kills, one line for each: what was done on which frame, and how the fight stood on the next and half a second on.</summary>
        static void Scenes(string weapon, string folder)
        {
            using var stage = On(weapon, false, Victims);
            var kage = stage.Hero;
            var said = new StringBuilder();
            FrameInput guard = new() { guard = true, guardPressed = true }, attack = new() { p = true };

            // at: a frame of the opener, or counted from its lethal frame when from is "kill"
            void Play(string what, string from, int at, FrameInput press, float[] places = null, Action<int> then = null, int more = 30, Action begin = null)
            {
                var hands = new Hands();
                Place(stage, hands, places ?? new[] { 1.3f, 4f, -3.2f });
                stage.Foes[0].health = stage.Foes[0].maxHealth * .02f;
                using var events = new CombatEventLog(stage.Fight.Events);
                kage.StartMove(kage.moves.Select(Btn.P, 0, 0, false, kage));
                var def = kage.Execution ?? throw new InvalidOperationException("no execution");
                begin?.Invoke();
                int frame = from == "kill" ? def.lethalFrame + at : from == "in" ? def.chainInputFrom + at : from == "out" ? def.chainInputTo + at : at;
                for (int i = 0; i < 200 && kage.moveFrame < frame - 1; i++) stage.Step();
                then?.Invoke(frame);
                bool threatened = kage.Threatened();
                hands.says = _ => press;
                stage.Step();
                hands.says = _ => default;
                string now = (begin != null ? $"(threatened {threatened}) " : "") + Now();
                for (int i = 0; i < more; i++) stage.Step();
                said.AppendLine($"{what,-34} {def.id.Replace("Takedown", ""),-16} frame {frame,2} (warp {def.warpEnd}, kill {def.lethalFrame}, window {def.chainInputFrom}-{def.chainInputTo}, next {def.chainTransitionFrame}, all {def.move.total})");
                said.AppendLine($"    then:  {now}").AppendLine($"    later: {Now()}");
                said.AppendLine("    " + string.Join(", ", events.All.Where(e => e.Type is CombatEventType.ChainStarted or CombatEventType.ChainLinked or CombatEventType.ChainEnded or CombatEventType.KnockedOut)
                    .Select(e => $"{e.Type} {e.TargetId?.Replace("order_", "").Replace("hollow_", "")} {(e.Index > 0 ? e.Index.ToString() : "")}{e.Name}")));
            }
            string Now() => $"kage {kage.state} {kage.move?.id} {kage.moveFrame} {(kage.IsGuarding ? "guarding " : "")}{(kage.IsForwardDash ? "forward " : "")}at {kage.Pos.x - stage.X:0.00}{(kage.facing > 0f ? ">" : "<")} x{kage.ChainCount} | " +
                string.Join(" | ", stage.Foes.Select(f => $"{f.state}{(f.Pinned ? "*" : "")} {f.health:0.0} at {f.Pos.x - stage.X:0.00}"));

            Play("nothing", "kill", 1, default);
            Play("a button a frame too early", "in", -1, attack);
            Play("a button on the first frame", "in", 0, attack);
            Play("a button on the last frame", "out", 0, attack);
            Play("a button a frame too late", "out", 1, attack);
            Play("the stick to the right", "kill", 0, new FrameInput { p = true, dx = 1 });
            Play("the stick to the left", "kill", 0, new FrameInput { p = true, dx = -1 });
            Play("to the left with nobody there", "kill", 0, new FrameInput { p = true, dx = -1 }, new[] { 1.3f, 4f, 5f });
            foreach (var (name, from, at) in new[] { ("on the way in", "", 4), ("in the blow, unthreatened", "kill", -1), ("after the kill", "kill", 2) })
            {
                Play("a guard " + name, from, at, guard);
                Play("a dash " + name, from, at, new FrameInput { dash = true, dx = 1 });
                Play("a back dash " + name, from, at, new FrameInput { dash = true, dx = -1 });
                Play("Shadow Slide " + name, from, at, new FrameInput { tapRight2 = true, dx = 1 });
                Play("Back Step " + name, from, at, new FrameInput { tapLeft2 = true, dx = -1 });
            }
            Play("struck on the way in", "", 4, default, new[] { 2.8f, 4f, -1.2f }, _ =>
            {
                var w = new HitWindow { from = 0, to = 2, dmg = 6, level = HitLevel.Mid, kb = new Vector2(1.5f, 0f), points = new[] { HitPoint.Fist } };
                kage.ReceiveHit(new HitInfo { attacker = stage.Foes[2], w = w, dmg = 6, kb = w.kb, contact = kage.Pos + Vector2.up, moveId = "test", window = 0 });
            });
            // the Husk begins a blow behind him as he reaches the first victim, and he raises his guard on the frame before the kill
            Play("a guard in the blow, threatened", "kill", -1, guard, new[] { 1.3f, 4f, -1.1f }, _ => { }, 30, () => stage.Foes[2].StartMove(stage.Foes[2].moves.Select(Btn.P, 0, 0, false, stage.Foes[2])));
            float left = stage.Fight.Bounds.Left - stage.X, right = stage.Fight.Bounds.Right - stage.X;
            Walls(stage, said, left, right);
            Play($"others all over the victim", "kill", -1, default, new[] { 1.6f, 1.2f, 1.9f });
            said.AppendLine($"the walls are at {left:0.00} and {right:0.00}");
            File.WriteAllText(Path.Combine(folder, weapon + "-scenes.txt"), said.ToString());
        }

        /// <summary>Every kill of the weapon's by itself on a foe two metres off, the contact frames as they are held.</summary>
        static void Each(string weapon, string folder, int every)
        {
            using var stage = On(weapon, true, OrderIronclad.Id);
            var kage = stage.Hero;
            var foe = stage.Foe;
            foreach (string id in Finishers.TakedownsOf(ChainExecutions.FamilyOf(kage)))
            {
                var hands = new Hands();
                Place(stage, hands, 2f);
                foe.health = foe.maxHealth * .02f;
                var def = Finishers.Execution(id, kage, foe, 1);
                typeof(Fighter).GetMethod("HoldFor", Any).Invoke(foe, new object[] { kage, def });
                typeof(Fighter).GetMethod("TakeFinisher", Any).Invoke(kage, new object[] { def, foe });
                kage.StartMove(def.move);
                var shots = new List<(Texture2D shot, string text)>();
                for (int i = 0; i < def.move.total + 26; i++)
                {
                    bool ran = stage.Step();
                    stage.Rig.Follow(ActTwoGalleryStage.Dt);
                    if (i % every == 0) shots.Add((stage.Shoot(Width, Height), $"{i}  {id.Replace("Takedown", "")} {kage.moveFrame}{(ran ? "" : " held")} gap {(foe.Pos.x - kage.Pos.x) * kage.facing:0.00}"));
                }
                Save(shots, Path.Combine(folder, $"{weapon}-{id.Replace("Takedown", "")}.png"), 6);
            }
        }

        /// <summary>At each wall, from the open side and with his back to it: where the two stand at the end of the warp and just before the kill, and the longest step he took.</summary>
        static void Walls(ActTwoGalleryStage stage, StringBuilder said, float left, float right)
        {
            var kage = stage.Hero;
            foreach (var (name, him, it) in new[] { ("the victim at the right wall", right - 3f, right - .1f), ("the victim at the left wall", left + 3f, left + .1f), ("his back to the left wall", left + .3f, left + .9f), ("his back to the right wall", right - .3f, right - .9f) })
                foreach (string id in Finishers.TakedownsOf(ChainExecutions.FamilyOf(kage)))
                {
                    Place(stage, new Hands(), 1.3f, 4f, -1.6f);
                    KageGalleryStage.Put(kage, stage.X + him);
                    KageGalleryStage.Put(stage.Foes[0], stage.X + it);
                    stage.Step();
                    var def = Finishers.Execution(id, kage, stage.Foes[0], 1);
                    typeof(Fighter).GetMethod("HoldFor", Any).Invoke(stage.Foes[0], new object[] { kage, def });
                    typeof(Fighter).GetMethod("TakeFinisher", Any).Invoke(kage, new object[] { def, stage.Foes[0] });
                    kage.StartMove(def.move);
                    float last = kage.Pos.x, step = 0f, warped = 0f, struck = 0f, least = float.MaxValue, most = float.MinValue;
                    while (kage.Execution != null)
                    {
                        stage.Step();
                        step = Mathf.Max(step, Mathf.Abs(kage.Pos.x - last));
                        last = kage.Pos.x;
                        (least, most) = (Mathf.Min(least, last - stage.X), Mathf.Max(most, last - stage.X));
                        float gap = Mathf.Abs(stage.Foes[0].Pos.x - last);
                        if (kage.moveFrame == def.warpEnd) warped = gap;
                        if (kage.moveFrame == def.lethalFrame - 1) struck = gap;
                    }
                    said.AppendLine($"{name,-30} {id.Replace("Takedown", ""),-16} sync {def.syncGap:0.00}: {warped:0.00} after the warp, {struck:0.00} before the kill; he went from {least:0.00} to {most:0.00}, {step * 60f:0.0} m/s at most; {stage.Foes[0].state}");
                }
        }

        /// <summary>
        /// Four mini-bosses who fight, and a Kage who strikes all the time and asks for the next link on every kill: how his chains end, and what the others do in them.
        /// </summary>
        static void Live(string weapon, string folder)
        {
            using var stage = On(weapon, false, OrderIronclad.Id, OrderChainthrower.Id, HollowHusk.Id, OrderShieldbearer.Id);
            var kage = stage.Hero;
            var said = new StringBuilder();
            int chains = 0, links = 0, struck = 0, begun = 0, together = 0, closest = int.MaxValue, longest = 0;
            var ends = new Dictionary<string, int>();
            for (int round = 0; round < 12; round++)
            {
                var hands = new Hands();
                Place(stage, hands, 1.3f, 3.2f, -1.6f, -3.4f);
                foreach (var foe in stage.Foes)
                {
                    var ai = new AIInputSource { level = .8f };
                    ai.Configure(CharacterCatalog.Get(foe.CharacterId));
                    foe.input = ai;
                }
                hands.says = f => new FrameInput { s = f.Execution is { } def ? f.moveFrame == def.lethalFrame : f.moveFrame % 5 == 0 };
                using var events = new CombatEventLog(stage.Fight.Events);
                var attacking = new HashSet<Fighter>();
                int since = -1;
                float health = kage.health;
                for (int i = 0; i < 600 && stage.Foes.Any(f => f.state != FState.KO) && kage.state != FState.KO; i++)
                {
                    if (i % 90 == 40 && !kage.InChain && stage.Foes.Where(f => f.state != FState.KO).OrderBy(f => Mathf.Abs(f.Pos.x - kage.Pos.x)).First() is var near) near.health = near.maxHealth * .02f;
                    bool chained = kage.InChain;
                    stage.Step();
                    if (since >= 0) since++;
                    if (kage.health < health && chained) struck++;
                    health = kage.health;
                    int now = 0;
                    foreach (var foe in stage.Foes)
                    {
                        bool on = foe.InAttackMove && !foe.Pinned && foe.state != FState.KO;
                        if (on && foe.moveFrame <= Fighter.LastActiveFrame(foe.move)) now++;
                        if (on && attacking.Add(foe) && chained && kage.InChain)
                        {
                            begun++;
                            if (since >= 0) closest = Mathf.Min(closest, since);
                            since = 0;
                        }
                        else if (!on) attacking.Remove(foe);
                    }
                    if (kage.InChain) together = Mathf.Max(together, now); else since = -1;
                }
                chains += events.Count(CombatEventType.ChainStarted);
                links += events.Count(CombatEventType.ChainLinked);
                foreach (var e in events.All.Where(e => e.Type == CombatEventType.ChainEnded))
                {
                    ends[e.Name] = ends.GetValueOrDefault(e.Name) + 1;
                    longest = Mathf.Max(longest, e.Index);
                }
                var loose = stage.Foes.Where(f => f.Pinned && kage.Finishing != f).ToArray();
                if (loose.Length > 0) throw new InvalidOperationException($"held by nobody: {string.Join(", ", loose.Select(f => f.FighterId))}");
            }
            said.AppendLine($"{weapon}: {chains} chains, {links} links, the longest {longest}; {string.Join(", ", ends.Select(e => $"{e.Key} {e.Value}"))}");
            said.AppendLine($"in them the others began {begun} blows, never nearer than {(closest == int.MaxValue ? "-" : closest.ToString())} frames; at most {together} on their way at once; he lost health {struck} times");
            File.WriteAllText(Path.Combine(folder, weapon + "-live.txt"), said.ToString());
        }

        /// <summary>
        /// A road of the campaign from its first wave to its last (<see cref="StretchSession"/>), without pictures. He is healed on every frame, goes to the nearest foe, strikes with the weapon
        /// button every nine frames and goes on doing so in a kill, as a player does who does not count frames.
        /// </summary>
        static void Road(string stageId, string weapon, string folder)
        {
            var mode = Physics2D.simulationMode;
            var root = new GameObject("Chained executions on a road");
            var said = new StringBuilder();
            try
            {
                var b = new FightBuilder(root.transform, 4711, manualClock: true);
                b.Context.SpriteFighters = true;
                var def = CharacterCatalog.Get(KageCharacter.Id);
                (def.weaponId, def.weaponLevel, def.family) = (weapon, 1, WeaponFamilies.FamilyIdOf(weapon));
                var hands = new Hands();
                var kage = b.Spawn(def, 0, hands);
                var ctx = b.Build();
                var data = StretchData.FromStage(stageId);
                StretchRoad.BuildPhysics(root.transform, data, ctx.Bounds);
                ctx.Begin();
                var road = new StretchSession(ctx, b, data, kage, foeLevel: .5f);
                road.Begin();
                using var events = new CombatEventLog(ctx.Events);
                FrameInput asked = default;
                int beat = 0, minis = 0, finished = 0, seen = 0, pairs = 0, idle = 0;
                hands.says = f =>
                {
                    beat++;
                    var foe = f.opponent != null && f.opponent.state != FState.KO ? f.opponent : null;
                    if (foe == null) return new FrameInput { dx = 1 };
                    float off = foe.Pos.x - f.Pos.x;
                    // in a chain he goes on holding the stick toward the one he is killing
                    return asked = new FrameInput { dx = f.InChain ? (int)f.facing : Mathf.Abs(off) > 1.1f ? (int)Mathf.Sign(off) : 0, s = (Mathf.Abs(off) < 2f || f.InChain) && beat % 9 == 0 };
                };
                for (int i = 0; i < 60 * 240 && !road.Cleared; i++)
                {
                    var def0 = kage.Execution;
                    int frame0 = kage.moveFrame;
                    b.Loop.StepHeadless();
                    kage.health = kage.maxHealth;
                    // while the window is open: what he asks for, and why nobody answers
                    if (def0 != null && kage.InChain && kage.Execution == def0 && kage.moveFrame != frame0 && kage.moveFrame >= def0.chainInputFrom && kage.moveFrame % 6 == 0 && kage.ChainTarget == null && ChainExecutions.Another(kage, kage.Finishing))
                        said.AppendLine($"{ctx.Clock.Frame,6}       window {kage.moveFrame} of {def0.chainInputFrom}-{def0.chainInputTo}, stick {asked.dx}{(asked.s ? " and a button" : "")}, he is at {kage.Pos.x:0.0}{(kage.facing > 0f ? ">" : "<")}: " +
                            string.Join("; ", road.Foes.Where(f => f != null && f != kage.Finishing && f.state != FState.KO && ChainExecutions.Takes(f))
                                .Select(f => $"{f.FighterId} {f.state} {(f.Grounded ? "" : "in the air ")}{(f.Vanished ? "vanished " : "")}at {f.Pos.x:0.0}, can be next {ChainExecutions.Eligible(kage, f)}")));
                    int about = road.Foes.Count(f => f != null && f.state != FState.KO && ChainExecutions.Takes(f));
                    if (about > 1) idle++;
                    for (; seen < events.All.Count; seen++)
                    {
                        var e = events.All[seen];
                        if (e.Type is CombatEventType.ChainStarted or CombatEventType.ChainLinked or CombatEventType.ChainEnded) said.AppendLine($"{e.Frame,6}     {e.Type} {e.TargetId} {e.Index} {e.Name}");
                        if (e.Type == CombatEventType.WaveStarted) said.AppendLine($"{e.Frame,6} wave {e.Index}: {string.Join(", ", road.Foes.Where(f => f != null && f.state != FState.KO).Select(f => f.FighterId))}");
                        if (e.Type != CombatEventType.KnockedOut || e.Target == null || e.Target == kage) continue;
                        bool mini = Finishers.TierOf(e.Target) == FinisherTier.MiniBoss;
                        if (mini) { minis++; if (e.Target.FinisherKO) finished++; }
                        if (e.Target.FinisherKO && Finishers.IsTakedown(e.MoveId)) pairs++;
                        said.AppendLine($"{e.Frame,6}     {(mini ? "MINI-BOSS" : "foe")} {e.TargetId} knocked out by {e.MoveId}{(e.Target.FinisherKO ? " (finisher)" : "")}, {about} left about");
                    }
                }
                said.Insert(0, $"{stageId} with {weapon}: {(road.Cleared ? "cleared" : "NOT CLEARED")} on frame {ctx.Clock.Frame}. {minis} mini-bosses, {finished} of them finished, {pairs} by an execution. " +
                    $"{events.Count(CombatEventType.ChainStarted)} chains, {events.Count(CombatEventType.ChainLinked)} links; two of those a chain takes, or more, were about for {idle} frames\n\n");
                road.Dispose();
            }
            finally
            {
                Object.DestroyImmediate(root);
                GameFeel.ManualClock = null;
                Physics2D.simulationMode = mode;
            }
            File.WriteAllText(Path.Combine(folder, $"road-{stageId}-{weapon}.txt"), said.ToString());
            Debug.Log($"[Chain gallery] {said.ToString().Split('\n')[0]}");
        }

        static void Save(List<(Texture2D shot, string text)> shots, string path, int columns)
        {
            using var sheet = new ActTwoGallerySheet(columns, Width / Tile, Height / Tile, Path.GetFileNameWithoutExtension(path));
            foreach (var (shot, text) in shots)
            {
                sheet.Add(KageGalleryFiles.Smaller(shot, Tile), text);
                Object.DestroyImmediate(shot);
            }
            sheet.Save(path);
        }
    }
}
