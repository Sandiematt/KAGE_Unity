using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// Pictures of the climbing arenas (SAN-315, SAN-341), without the test runner: an arena with Kage and four foes on its levels and the things to throw lying about, a
    /// climb and a drop through a ledge as a row of moments, and a road's wave before its own background. What each fighter does is told, as in <see cref="ActTwoGalleryStage"/>.
    /// <code>py Tools/kage_unity.py arenas -executeMethod Kage.Tests.ArenaGalleryRender.CommandLine -out DIR [-arenas dev.steps,act3.stretch1] [-climb dev.arena]</code>
    /// The log has a line for each moment of the climb: his height, his state and the floor under him.
    /// </summary>
    public static class ArenaGalleryRender
    {
        const string Tag = "[Arenas] ";
        const int W = 1920, H = 1080;

        /// <summary>The keys held on each frame of a scene.</summary>
        sealed class Keys : IInputSource
        {
            public Func<int, FrameInput> at;
            int _frame;
            public void Sample() { }
            public FrameInput Poll(Fighter self) => at(_frame++);
        }

        /// <summary>What a road does for its ledges at the end of every frame (StretchSession.LateTick): a breaker's blow takes one out, and it comes back in its time.</summary>
        sealed class Ledges : ILateTick
        {
            public FightContext ctx;
            static readonly System.Reflection.MethodInfo Tick = typeof(ArenaFloors).GetMethod("Tick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
            public void LateTick() { if (ctx.Floors != null) Tick.Invoke(ctx.Floors, new object[] { ctx }); }
        }

        public static void CommandLine()
        {
            int code = 0;
            string folder = Path.GetFullPath(One("-out") ?? Path.Combine(Application.dataPath, "..", "output", "arenas"));
            Directory.CreateDirectory(folder);
            void Try(string what, Action draw)
            {
                try { draw(); }
                catch (Exception e) { code = 1; Debug.LogError($"{Tag}{what} FAILED: {e}"); }
            }
            foreach (string id in (One("-arenas") ?? "dev.arena,dev.steps,dev.hoist,dev.crossing").Split(',').SelectMany(EachArena)) Try(id, () => Arena(id, folder));
            if (One("-climb") is { } climb) Try("climb " + climb, () => Climb(climb, folder));
            if (One("-hunt") is { } hunts) foreach (string id in hunts.Split(',')) Try("hunt " + id, () => Hunt(id, (One("-who") ?? OrderGuard.Id + "," + OrderGuard.Id).Split(','), folder));
            if (One("-melee") is { } melee) Try("melee " + melee, () => Melee(melee, One("-on") ?? "act3.stretch8", folder));
            if (One("-throw") is { } throws) Try("throw " + throws, () => Throw(throws, (One("-who") ?? OrderGuard.Id).Split(',')[0], folder));
            if (One("-below") is { } lows) foreach (string id in lows.Split(',')) Try("below " + id, () => Below(id, (One("-who") ?? OrderGuard.Id).Split(',')[0], folder));
            if (One("-kegs") is { } kegs) foreach (string id in kegs.Split(',')) Try("kegs " + id, () => Kegs(id, folder));
            if (One("-knife") is { } knives) Try("knife " + knives, () => Knife(knives));
            if (One("-prelude") != null) Try("the prelude", () => Prelude(folder));
            if (One("-ultimates") is { } great) foreach (string id in great.Split(',')) foreach (string keys in new[] { "stands", "throws", "rolls" }) Try("ultimate of " + id, () => Ultimate(id, keys));
            if (One("-heal") is { } heals) foreach (string id in heals.Split(',')) Try("heal " + id, () => Heal(id, folder));
            EditorApplication.Exit(code);
        }

        static string One(string name)
        {
            var all = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(all, name);
            return at >= 0 && at + 1 < all.Length ? all[at + 1].Trim() : null;
        }

        /// <summary>The encounter of the road that is open, from 0. A name may say which: act3.stretch5@2 is its second, and act3.stretch5@all is every one of them that has ledges.</summary>
        static int _at;

        static System.Collections.Generic.IEnumerable<string> EachArena(string name)
        {
            if (!name.EndsWith("@all", StringComparison.Ordinal)) return new[] { name };
            string road = name.Substring(0, name.Length - 4);
            return Rules.StretchData.FromId(road).Encounters.Select((e, n) => (e, n)).Where(p => p.e.Arena != null).Select(p => road + "@" + (p.n + 1));
        }

        static System.Collections.Generic.List<ArenaFloors.Ledge> Here(ArenaFloors floors) => floors == null ? new() : floors.Ledges.Where(l => l.Encounter == _at).ToList();
        static System.Collections.Generic.List<ArenaFloors.Climb> ClimbsHere(ArenaFloors floors) => floors == null ? new() : floors.Climbs.Where(c => c.Encounter == _at).ToList();

        /// <summary>The road with its first arena shut, its ledges under everybody's feet, and the camera as CameraRig.FrameArena has it.</summary>
        static (ActTwoGalleryStage stage, ArenaFloors floors) Open(string id)
        {
            int which = id.IndexOf('@');
            _at = which < 0 ? 0 : int.Parse(id.Substring(which + 1)) - 1;
            var stage = new ActTwoGalleryStage(which < 0 ? id : id.Substring(0, which));
            var road = stage.Road;
            float left = (float)road.ArenaLeft(_at), right = (float)road.Encounters[_at].Gate;
            stage.Ground(left, right);
            stage.Scenery.SetGate(_at, true);
            var floors = ArenaFloors.Build(stage.Hero.transform.parent, road);
            if (floors != null && Here(floors).Count == 0) floors = null;           // this stretch of it is flat
            stage.Fight.Floors = floors;
            if (floors != null) stage.Fight.LateTicks.Add(new Ledges { ctx = stage.Fight });
            float high = floors == null ? 0f : Here(floors).Max(l => l.Top) + 2.85f, width = right - left + 2f * StretchSession.CameraMargin;
            float size = .5f * Mathf.Max(floors == null ? 6.2f : width * H / W, high / .73f);
            stage.Look(new Vector2((left + right) / 2f, size * (floors == null ? .64f : .8f)), size);
            return (stage, floors);
        }

        static void On(ActTwoGalleryStage stage, Fighter f, float x, float y, float face, IInputSource input)
        {
            stage.Stand(f, x, face, input);
            f.rb.position = new Vector2(x, y + .02f);
            f.transform.position = new Vector3(x, y + .02f, 0f);
        }

        static void Arena(string id, string folder)
        {
            var (stage, floors) = Open(id);
            using (stage)
            {
                var foes = stage.Road.Encounters[_at].Waves.OrderBy(w => w.Length).Last();
                foreach (string foe in foes) stage.Enter(foe);
                float middle = stage.X;
                var spots = new System.Collections.Generic.List<Vector2>();
                if (floors != null) foreach (var l in Here(floors).OrderByDescending(l => l.Top)) { spots.Add(new Vector2(l.Middle - .7f, l.Top)); spots.Add(new Vector2(l.Middle + .9f, l.Top)); }
                spots.AddRange(new[] { new Vector2(middle - 1.2f, 0f), new Vector2(middle + 1.6f, 0f), new Vector2(middle - 4f, 0f), new Vector2(middle + 4.4f, 0f), new Vector2(middle + 5.6f, 0f) });
                if (floors == null) spots.Insert(0, new Vector2(middle, 0f));
                On(stage, stage.Hero, spots[0].x, spots[0].y, 1f, new ScriptedInput());
                for (int i = 0; i < stage.Foes.Count; i++)
                {
                    var at = spots[Mathf.Min(1 + i * (floors == null ? 1 : 2), spots.Count - 1)];
                    On(stage, stage.Foes[i], at.x, at.y, Mathf.Sign(stage.Hero.Pos.x - at.x), stage.Still(stage.Foes[i]));
                }
                var things = new[] { ("crate", ArenaPropState.Whole), ("lantern", ArenaPropState.Whole), ("jar", ArenaPropState.Whole), ("keg", ArenaPropState.Burning), ("crate", ArenaPropState.Broken), ("jar", ArenaPropState.Broken) };
                ArenaThings real = null;
                if (id.Contains('@'))                   // a road of the game: what lies there lies where the road has it
                {
                    typeof(Fighter).GetField("ShownByHand", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).SetValue(null, true);
                    real = stage.Fight.Things = ArenaThings.Build(stage.Fight, stage.Hero.transform.parent, stage.Road);
                }
                for (int i = 0; real == null && floors != null && i < things.Length; i++)
                {
                    var (root, size) = ArenaPropArt.Build(things[i].Item1, things[i].Item2, stage.Hero.transform.parent);
                    root.position = new Vector3(middle - 5.4f + i * 2.1f, size.y / 2f, 0f);
                }
                for (int i = 0; i < 16; i++) { stage.Step(); real?.Tick(_at); }
                foreach (var f in stage.Foes.Append(stage.Hero)) Debug.Log($"{Tag}{id}: {f.CharacterId} at {f.Pos.x:0.00}, {f.Pos.y:0.00} floor {f.Floor:0.00} grounded {f.Grounded} {f.state}");
                if (stage.Foes.Count > 0 && stage.Foes[0].moves.All.FirstOrDefault(m => m.hits.Count > 0 && !m.airborne && !m.isThrow && m.hits[0].from > 10) is { } blow) stage.Foes[0].StartMove(blow);
                for (int i = 0; i < 9; i++) stage.Step();
                Save(stage.Shoot(W, H), Path.Combine(folder, id.Replace('@', '-') + ".png"));
            }
        }

        /// <summary>From the floor up the first climb, over the top onto its ledge, and down through it again.</summary>
        static void Climb(string id, string folder)
        {
            var (stage, floors) = Open(id);
            using (stage)
            {
                var climb = ClimbsHere(floors)[0];
                int top = -1, frame = 0;
                var kage = stage.Hero;
                On(stage, kage, climb.X, climb.Foot, 1f, new Keys
                {
                    at = n =>
                    {
                        if (n < 12) return default;
                        if (top < 0) return new FrameInput { dy = 1 };
                        int since = frame - top;
                        return since < 20 ? default : since < 32 ? new FrameInput { dy = -1 } : since == 32 ? new FrameInput { dy = -1, jump = true } : default;
                    },
                });
                const int w = 640, h = 540, columns = 6, rows = 2;
                var sheet = new Texture2D(w * columns, h * rows, TextureFormat.RGB24, false);
                int shots = 0, landed = -1;
                bool dropped = false, over = false;
                for (; frame < 600 && shots < columns * rows; frame++)
                {
                    stage.Step();
                    if (top < 0 && frame > 14 && kage.state != FState.Climb && kage.Floor > climb.Top - .1f) top = frame;
                    if (top >= 0 && kage.state == FState.Air) dropped = true;
                    if (dropped && landed < 0 && kage.Grounded) landed = frame;
                    bool now = top < 0 ? frame == 6 || (frame >= 20 && (frame - 20) % 28 == 0) || (!over && kage.state == FState.Climb && kage.Pos.y > climb.Top - .35f && (over = true))
                        : frame == top + 8 || frame == top + 30 || (dropped && landed < 0 && (frame - top) % 14 == 0) || (landed >= 0 && frame == landed + 10);
                    if (!now) { if (landed >= 0 && frame > landed + 10) break; continue; }
                    Debug.Log($"{Tag}climb, frame {frame}: at {kage.Pos.x:0.00}, {kage.Pos.y:0.00} {kage.state} floor {kage.Floor:0.00} grounded {kage.Grounded}");
                    var shot = stage.Shoot(W, H);
                    var part = shot.GetPixels(Mathf.Clamp((int)((climb.X - stage.X) / (stage.Rig.overrideSize * 2f * W / H) * W + W / 2f) - w * 3 / 4, 0, W - w * 3 / 2), 0, w * 3 / 2, H);
                    var cut = new Texture2D(w * 3 / 2, H, TextureFormat.RGB24, false);
                    cut.SetPixels(part); cut.Apply();
                    int column = shots % columns, row = rows - 1 - shots / columns;
                    for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) sheet.SetPixel(column * w + x, row * h + y, cut.GetPixelBilinear((x + .5f) / w, (y + .5f) / h));
                    Object.DestroyImmediate(cut); Object.DestroyImmediate(shot);
                    shots++;
                }
                Debug.Log($"{Tag}climb: top at frame {top}, down again at {landed}, on floor {kage.Floor:0.00} at {kage.Pos.y:0.00}");
                Save(sheet, Path.Combine(folder, "climb-" + id.Replace('@', '-') + ".png"));
            }
        }

        /// <summary>
        /// Kage stands on the highest ledge and does nothing, and one or two foes on the floor (<c>-who</c>, else two Fortress Guards) are after him with their own minds, for twenty
        /// seconds. The log says when each first stands on his floor, when each first strikes him, when his ledge is lost, and how long either stood idle below; twelve pictures show it.
        /// </summary>
        static void Hunt(string id, string[] who, string folder)
        {
            var (stage, floors) = Open(id);
            using (stage)
            {
                var high = Here(floors).OrderByDescending(l => l.Top).First();
                On(stage, stage.Hero, high.Middle, high.Top, 1f, new ScriptedInput());
                var up = new System.Collections.Generic.Dictionary<Fighter, int>();
                var hits = new System.Collections.Generic.Dictionary<Fighter, int>();
                int now = 0;
                for (int i = 0; i < Mathf.Min(2, who.Length); i++)
                {
                    float x = i == 0 ? -4f : 4.5f;
                    var f = stage.Enter(who[i]);
                    var mind = new AIInputSource { level = .64f, chapter = "act3" };
                    mind.Configure(f.Character);
                    On(stage, f, stage.X + x, 0f, Mathf.Sign(high.Middle - stage.X - x), mind);
                }
                stage.Met += (by, whom, result) => { if (whom == stage.Hero && !hits.ContainsKey(by)) hits[by] = now; };
                const int w = 640, h = 360, columns = 4, rows = 3, frames = 1200;
                var sheet = new Texture2D(w * columns, h * rows, TextureFormat.RGB24, false);
                int still = 0, shots = 0;
                for (int frame = 0; frame < frames; now = ++frame)
                {
                    float stood = stage.Hero.Floor;
                    stage.Step();
                    if (stage.Hero.Floor < stood - .5f)
                        Debug.Log($"{Tag}hunt {id}, frame {frame}: Kage's floor goes from {stood:0.0} to {stage.Hero.Floor:0.0}; {string.Join(", ", stage.Foes.Select(f => (f.move?.id ?? f.state.ToString()) + " " + f.moveFrame))}");
                    foreach (var f in stage.Foes)
                    {
                        if (!up.ContainsKey(f) && f.Grounded && Mathf.Abs(f.Pos.y - stage.Hero.Pos.y) < .3f) { up[f] = frame; Debug.Log($"{Tag}hunt {id}: guard {stage.Foes.IndexOf(f)} is on his floor at frame {frame}"); }
                        if (f.state == FState.Idle && Mathf.Abs(f.Pos.y - stage.Hero.Pos.y) > .5f) still++;
                    }
                    if (frame % 60 == 0) Debug.Log($"{Tag}hunt {id}, frame {frame}: Kage {stage.Hero.Pos.x:0.0},{stage.Hero.Pos.y:0.0} " + string.Join("  ", stage.Foes.Select(f => $"{f.Pos.x:0.0},{f.Pos.y:0.0} {f.state} {f.move?.id}")));
                    if (frame % (frames / (columns * rows)) != 20) continue;
                    var shot = stage.Shoot(W, H);
                    int column = shots % columns, row = rows - 1 - shots / columns;
                    for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) sheet.SetPixel(column * w + x, row * h + y, shot.GetPixelBilinear((x + .5f) / w, (y + .5f) / h));
                    Object.DestroyImmediate(shot);
                    shots++;
                }
                Debug.Log($"{Tag}hunt {id}: struck him first at {string.Join(", ", stage.Foes.Select(f => hits.TryGetValue(f, out int at) ? at.ToString() : "never"))}; idle below for {still} of {frames * 2} frames");
                Save(sheet, Path.Combine(folder, "hunt-" + id.Replace('@', '-') + (who[0] == OrderGuard.Id ? "" : "-" + who[0]) + ".png"));
            }
        }

        /// <summary>
        /// These foes (ids, with commas) against a Kage who stands still and is healed after every blow, with their own minds for thirty seconds on a flat piece of road. The log
        /// has every blow with its frame, how often each foe struck, and the frames on which two of them struck at once; the picture has the moments around their blows, close.
        /// </summary>
        static void Melee(string who, string where, string folder)
        {
            using var stage = new ActTwoGalleryStage(where);
            var kage = stage.Hero;
            stage.Ground(stage.X - 8f, stage.X + 8f);
            On(stage, kage, stage.X, 0f, 1f, new ScriptedInput());
            var ids = who.Split(',');
            for (int i = 0; i < ids.Length; i++)
            {
                var f = stage.Enter(ids[i]);
                var mind = new AIInputSource { level = .64f, chapter = "act3" };
                mind.Configure(f.Character);
                float x = (i % 2 == 0 ? 1f : -1f) * (2.6f + i * .7f);
                On(stage, f, stage.X + x, 0f, -Mathf.Sign(x), mind);
            }
            stage.Rig.targets.Clear();
            const int w = 640, h = 420, columns = 4, rows = 4, frames = 1800;
            var sheet = new Texture2D(w * columns, h * rows, TextureFormat.RGB24, false);
            var blows = new System.Collections.Generic.Dictionary<string, int>();
            var was = new string[ids.Length];
            var log = new System.Text.StringBuilder();
            int shots = 0, last = -99, both = 0, struck = 0;
            stage.Met += (by, whom, result) => { if (whom == kage) struck++; };
            static bool Live(Fighter f) => f.IsAttacking && f.move.hits.Any(x => f.moveFrame >= x.from && f.moveFrame <= x.to);
            for (int frame = 0; frame < frames; frame++)
            {
                stage.Step();
                for (int i = 0; i < stage.Foes.Count; i++)
                {
                    var f = stage.Foes[i];
                    string now = f.IsAttacking ? f.move.id : null;
                    if (now != null && now != was[i]) { blows[now] = (blows.TryGetValue(now, out int n) ? n : 0) + 1; log.Append($"{frame}:{i}{now.Substring(now.IndexOf('.'))} "); }
                    was[i] = now;
                }
                var live = stage.Foes.Where(Live).ToList();
                if (live.Count > 1) { both++; if (both < 12) Debug.Log($"{Tag}melee, frame {frame}: at once {string.Join(" and ", live.Select(f => f.move.id + " " + f.moveFrame))}"); }
                var near = stage.Foes.FirstOrDefault(f => f.IsAttacking && f.move.hits.Count > 0 && (f.moveFrame == f.move.hits[0].from - 6 || f.moveFrame == f.move.hits[0].from));
                if (near == null || frame - last < 6 || shots >= columns * rows) continue;
                last = frame;
                stage.Look(new Vector2(kage.Pos.x, 1.35f), 1.75f);
                var shot = stage.Shoot(W, H);
                int column = shots % columns, row = rows - 1 - shots / columns;
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) sheet.SetPixel(column * w + x, row * h + y, shot.GetPixelBilinear(.5f + ((x + .5f) / w - .5f) * (w / (float)h) * H / W, (y + .5f) / h));
                Object.DestroyImmediate(shot);
                shots++;
            }
            Debug.Log($"{Tag}melee {who}: {string.Join(", ", blows.OrderByDescending(b => b.Value).Select(b => b.Key + " x" + b.Value))}; struck Kage {struck} times; two at once on {both} of {frames} frames");
            Debug.Log($"{Tag}melee order: {log}");
            Save(sheet, Path.Combine(folder, "melee-" + who.Replace(',', '-') + ".png"));
        }

        /// <summary>
        /// Kage stands on the floor in the middle of the arena, and one foe (<c>-who</c>) has a minute with him. For who comes from above: the log has the longest time the foe's feet were
        /// out of Kage's reach, and what each blow from up there did; the pictures show the first ones.
        /// </summary>
        static void Below(string id, string who, string folder)
        {
            var (stage, floors) = Open(id);
            using (stage)
            {
                var kage = stage.Hero;
                On(stage, kage, stage.X, 0f, 1f, new ScriptedInput());
                var f = stage.Enter(who);
                var mind = new AIInputSource { level = .64f, chapter = "act3" };
                mind.Configure(f.Character);
                On(stage, f, stage.X + 4f, 0f, -1f, mind);
                const int w = 640, h = 360, columns = 4, rows = 4, frames = 3600;
                var sheet = new Texture2D(w * columns, h * rows, TextureFormat.RGB24, false);
                int aloft = 0, longest = 0, visits = 0, shots = 0;
                string was = null;
                var blows = new System.Collections.Generic.Dictionary<string, int>();
                var log = new System.Text.StringBuilder();
                stage.Met += (by, whom, result) => { if (whom == kage && by == f) log.Append(result).Append(' '); };
                for (int frame = 0; frame < frames; frame++)
                {
                    stage.Step();
                    bool high = f.Pos.y - kage.Floor > 1.2f;
                    if (high && aloft == 0) visits++;
                    aloft = high ? aloft + 1 : 0;
                    longest = Mathf.Max(longest, aloft);
                    string now = f.IsAttacking ? f.move.id : null;
                    if (now != null && now != was)
                    {
                        blows[now] = (blows.TryGetValue(now, out int n) ? n : 0) + 1;
                        if (f.FloorLedge != null) log.Append($"| {frame}: {now} from {f.Floor:0.0} m ");
                    }
                    was = now;
                    bool shoot = f.state == FState.Climb && frame % 30 == 0 || f.FloorLedge != null && (now == null ? frame % 40 == 0 : f.moveFrame is 12 or 24 or 38) || f.move is { vaultOnto: true } && f.moveFrame is 24 or 38 or 46;
                    if (!shoot || shots >= columns * rows) continue;
                    var shot = stage.Shoot(W, H);
                    int column = shots % columns, row = rows - 1 - shots / columns;
                    for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) sheet.SetPixel(column * w + x, row * h + y, shot.GetPixelBilinear((x + .5f) / w, (y + .5f) / h));
                    Object.DestroyImmediate(shot);
                    shots++;
                }
                Debug.Log($"{Tag}below {id}, {who}: up there {visits} times in {frames / 60} s, the longest {longest / 60f:0.0} s out of reach; {string.Join(", ", blows.OrderByDescending(b => b.Value).Select(b => b.Key + " x" + b.Value))}");
                Debug.Log($"{Tag}below {id}, from above: {log}");
                Save(sheet, Path.Combine(folder, "below-" + id.Replace('@', '-') + "-" + who + ".png"));
            }
        }

        /// <summary>
        /// Two Powder Bearers and two Fortress Guards against a Kage who stands on the floor, for forty seconds; after thirty of them the rack of the first is struck until it burns. The log
        /// says how many kegs were alight at once, how many went off, whom they struck, and when the rack went up.
        /// </summary>
        static void Kegs(string id, string folder)
        {
            const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            var (stage, floors) = Open(id);
            using (stage)
            {
                var kage = stage.Hero;
                typeof(Fighter).GetField("ShownByHand", any).SetValue(null, true);
                var things = stage.Fight.Things = ArenaThings.Build(stage.Fight, kage.transform.parent, stage.Road);
                typeof(ArenaThings).GetField("_powder", any).SetValue(things, true);
                On(stage, kage, stage.X, 0f, 1f, new ScriptedInput());
                var who = One("-with")?.Split(',') ?? new[] { OrderPowder.Id, OrderPowder.Id, OrderGuard.Id, OrderGuard.Id };
                for (int i = 0; i < who.Length; i++)
                {
                    var f = stage.Enter(who[i]);
                    var mind = new AIInputSource { level = .64f, chapter = "act3" };
                    mind.Configure(f.Character);
                    float x = (i % 2 == 0 ? 1f : -1f) * (3.4f + i * .5f);
                    On(stage, f, stage.X + x, 0f, -Mathf.Sign(x), mind);
                }
                const int w = 640, h = 360, columns = 4, rows = 5, frames = 2400;
                var sheet = new Texture2D(w * columns, h * rows, TextureFormat.RGB24, false);
                int most = 0, thrown = 0, shots = 0, last = -99, fires = 0, kageHit = 0, foeHit = 0;
                var log = new System.Text.StringBuilder();
                var was = new string[who.Length];
                stage.Met += (by, whom, result) => { if (whom == kage) kageHit++; };
                stage.Fight.Events.Published += e => { if (e.Type == CombatEventType.Hit && (e.MoveId ?? "").Contains("burst")) { if (e.Target == kage) log.Append("KAGE "); else { foeHit++; log.Append("foe "); } } };
                for (int frame = 0; frame < frames; frame++)
                {
                    stage.Step();
                    things.Tick(_at);
                    int burning = Object.FindObjectsByType<Hazard>().Length;
                    fires = Mathf.Max(fires, burning);
                    if (frame == 1800 && stage.Foes[0].CharacterId == OrderPowder.Id) for (int n = 0; n < 40; n++) typeof(ArenaThings).GetMethod("RackTakes", any).Invoke(things, new object[] { stage.Foes[0], 4f, kage });
                    int alight = things.All.Count(g => g.Burns && !g.Gone);
                    if (Environment.GetCommandLineArgs().Contains("-trace") && frame % 40 == 0 && frame < 1000)
                        for (int i = 0; i < 2; i++)
                        {
                            var f = stage.Foes[i];
                            Debug.Log($"{Tag}kegs, frame {frame}, bearer {i}: {Mathf.Abs(f.Pos.x - kage.Pos.x):0.0} m, {f.state} {f.move?.id}, thing {f.Thing?.Kind ?? "none"}, may light {typeof(ArenaThings).GetMethod("MayLight", any).Invoke(things, new object[] { f })}, ctx {ReferenceEquals(f.ctx, stage.Fight)}, ready " +
                                string.Join(" ", f.AbilityIds.Select((id2, n) => id2 + ":" + f.AbilityReady(n + 1) + "/" + f.AbilityCooldownLeft(id2))) + $", why {typeof(AIInputSource).GetField("_why", any)?.GetValue(f.input)}");
                        }
                    if (alight > most) { most = alight; log.Append($"[{frame}: {alight} alight] "); }
                    bool event_ = false;
                    for (int i = 0; i < stage.Foes.Count; i++)
                    {
                        var f = stage.Foes[i];
                        string now = f.IsAttacking ? f.move.id : null;
                        if (now != null && now != was[i] && (now.StartsWith("powder") || now.StartsWith("lamp"))) { thrown++; log.Append($"{frame}:{i}{now.Substring(now.IndexOf('.'))} "); }
                        was[i] = now;
                        if (f.CharacterId is OrderPowder.Id or OrderLamp.Id && f.IsAttacking && f.moveFrame is 24 or 38 or 50 or 70) event_ = true;
                    }
                    if (frame > 1800 && (frame - 1800) % 24 == 0 && frame < 1960) event_ = true;
                    if (!event_ || frame - last < 12 || shots >= columns * rows || (shots >= 13 && frame < 1800)) continue;
                    last = frame;
                    var shot = stage.Shoot(W, H);
                    int column = shots % columns, row = rows - 1 - shots / columns;
                    for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) sheet.SetPixel(column * w + x, row * h + y, shot.GetPixelBilinear((x + .5f) / w, (y + .5f) / h));
                    Object.DestroyImmediate(shot);
                    shots++;
                }
                Debug.Log($"{Tag}kegs {id}: at most {most} kegs alight at once, {fires} fires; bearers' moves {thrown}; Kage struck {kageHit} times, foes by a burst {foeHit}");
                Debug.Log($"{Tag}kegs {id}, in order: {log}");
                Save(sheet, Path.Combine(folder, "kegs-" + id.Replace('@', '-') + ".png"));
            }
        }

        /// <summary>
        /// Kage walks up to the first crate on the floor, picks it up, carries it and throws it at a guard, by his buttons alone and with the prompts of a new save on the
        /// screen; then up the first climb. <c>kage_climb</c> is laid beside his set by hand, as a road's loading does it in play.
        /// </summary>
        static void Throw(string id, string who, string folder)
        {
            var (stage, floors) = Open(id);
            using (stage)
            {
                var kage = stage.Hero;
                // things are drawn in a fight that shows itself, which the stage only turns on when somebody comes in
                typeof(Fighter).GetField("ShownByHand", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).SetValue(null, true);
                var things = stage.Fight.Things = ArenaThings.Build(stage.Fight, kage.transform.parent, stage.Road);
                var clips = SpriteRoster.Get(SpriteRoster.KageClimb);
                var bridge = kage.Sprites.GetType().GetField("_view", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(kage.Sprites);
                var beside = bridge.GetType().GetField("beside", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                Debug.Log($"{Tag}throw: things {string.Join(", ", things.All.Select(t => $"{t.Kind} {t.Feet.x:0.0},{t.Feet.y:0.0}"))}; clips {(clips ? string.Join(" ", clips.Clips.Keys) : "NOT BUILT")}");
                var crate = things.All.Where(t => t.Feet.y < .1f).OrderBy(t => t.Kind == "crate" ? 0 : 1).First();
                float side = crate.Feet.x > stage.X ? -1f : 1f;                 // toward the middle of the arena, where the guard stands
                stage.Enter(who);
                On(stage, stage.Foe, crate.Feet.x + side * 4.6f, 0f, -side, stage.Still(stage.Foe));
                int frame = 0, held = -1, thrown = -1, climbs = -1;
                var climb = ClimbsHere(floors).OrderBy(c => c.Foot).First();
                int go = (int)side;
                On(stage, kage, crate.Feet.x - side * 2.4f, 0f, side, new Keys
                {
                    at = _ =>
                    {
                        if (frame < 24) return default;
                        if (held < 0) return kage.ThingInReach != null && Mathf.Abs(crate.Feet.x - kage.Pos.x) < .85f ? new FrameInput { p = frame % 8 == 0 } : new FrameInput { dx = kage.IsAttacking ? 0 : go };
                        if (thrown < 0) return frame - held < 40 ? new FrameInput { dx = go } : new FrameInput { p = frame - held > 58 && (frame - held) % 10 == 0 };
                        if (frame - thrown < 70) return default;
                        float to = climb.X - kage.Pos.x;
                        if (kage.state != FState.Climb && climbs < 0 && Mathf.Abs(to) > .12f) return new FrameInput { dx = (int)Mathf.Sign(to) };
                        if (climbs < 0) climbs = frame;
                        return new FrameInput { dy = 1 };
                    },
                });
                var done = new System.Collections.Generic.HashSet<string>();
                UiClock.Reset();
                UiClock.Freeze(100f);
                using var prompts = PlacePrompts.ForClimbingArena(stage.Fight, kage, done.Contains, flag => { done.Add(flag); Debug.Log($"{Tag}throw: {flag} done at frame {frame}"); });
                prompts.Device = InputDeviceKind.Keyboard;
                using var hud = new KageGalleryHud(stage.Fight, () => kage, () => stage.Foe, null, stage.Rig.cam, W, H);
                const int w = 720, h = 540, columns = 4, rows = 4;           // a window of the screen round him, at its own size
                var sheet = new Texture2D(w * columns, h * rows, TextureFormat.RGB24, false);
                int shots = 0;
                string was = null;
                for (; frame < 900 && shots < columns * rows; frame++)
                {
                    beside.SetValue(bridge, clips);
                    stage.Step();
                    things.Tick(_at);
                    UiClock.Advance(1f / 60f);
                    hud.Tick();
                    hud.Hud.SetPlacePrompt(prompts.NowView(), prompts.CurrentAnchor, prompts.DoneView(), prompts.DoneAnchor);
                    hud.Hud.SetWorldHint(prompts.CurrentHint());
                    if (held < 0 && kage.Thing != null) { held = frame; Debug.Log($"{Tag}throw: he holds the {kage.Thing.Kind} at frame {frame}"); }
                    if (held >= 0 && thrown < 0 && kage.Thing == null) { thrown = frame; Debug.Log($"{Tag}throw: it left his hands at frame {frame}"); }
                    string now = $"{kage.state} {kage.move?.id}";
                    if (now != was) Debug.Log($"{Tag}throw, frame {frame}: {now} at {kage.Pos.x:0.00}, {kage.Pos.y:0.00}, guard {stage.Foe.state} {stage.Foe.health:0}, Kage {kage.health:0}");
                    was = now;
                    int since = thrown >= 0 ? frame - thrown : -1;
                    bool shoot = frame is 20 or 40 || (held < 0 && kage.IsAttacking && kage.moveFrame is 6 or 16) || (held >= 0 && thrown < 0 && (frame - held) is 2 or 20 or 50) ||
                        (thrown < 0 && kage.IsAttacking && held >= 0 && kage.moveFrame == 12) || since is 0 or 8 or 16 or 24 or 40 || (climbs >= 0 && (frame - climbs) is 20 or 60 or 100 or 118);
                    if (!shoot) continue;
                    var shot = hud.Over(stage.Shoot(W, H));
                    int column = shots % columns, row = rows - 1 - shots / columns;
                    var on = stage.Rig.cam.WorldToViewportPoint(kage.Pos + new Vector2(side * 1.6f, 1.3f));
                    int left = Mathf.Clamp((int)(on.x * W) - w / 2, 0, W - w), low = Mathf.Clamp((int)(on.y * H) - h / 2, 0, H - h);
                    sheet.SetPixels(column * w, row * h, w, h, shot.GetPixels(left, low, w, h));
                    Object.DestroyImmediate(shot);
                    shots++;
                }
                Save(sheet, Path.Combine(folder, "throw-" + id.Replace('@', '-') + (who == OrderGuard.Id ? "" : "-" + who) + ".png"));
                UiClock.Reset();
            }
        }

        /// <summary>A knife from a ledge flies at the height of his hand over that ledge. In the log only: how high it flies, and whom it strikes.</summary>
        static void Knife(string id)
        {
            var (stage, floors) = Open(id);
            using (stage)
            {
                var ledge = Here(floors).OrderBy(l => l.Top).First();
                stage.Enter(OrderGuard.Id);
                float middle = ledge.Middle;
                int frame = 0;
                On(stage, stage.Foe, middle + 1.1f, ledge.Top, -1f, stage.Still(stage.Foe));
                On(stage, stage.Hero, middle - 1.1f, ledge.Top, 1f, new Keys { at = _ => frame == 14 ? new FrameInput { dy = -1, x = true } : default });
                float high = -1f;
                int struck = -1;
                for (; frame < 90; frame++)
                {
                    stage.Step();
                    if (struck < 0 && stage.Foe.state == FState.Hitstun) struck = frame;
                    foreach (var p in Object.FindObjectsByType<Projectile>()) if (high < 0f) high = p.Position.y;
                }
                Debug.Log($"{Tag}knife {id}: the ledge is at {ledge.Top:0.00}, the knife flew at {high:0.00}, and struck the guard on it at frame {struck}");
            }
        }

        /// <summary>
        /// Everything a sub-boss of Act III begins in twenty seconds of the last fifth of his health, against a Kage who stands there, one who throws whenever he can, and one who rolls at every
        /// blow: that his ultimate comes, goes through all its parts and ends. In the log only.
        /// </summary>
        static void Ultimate(string id, string keys)
        {
            var root = new GameObject("Ultimate");
            var simulation = Physics2D.simulationMode;
            try
            {
                var b = new FightBuilder(root.transform, 4711, manualClock: true);
                b.AddGround();
                var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new Keys
                {
                    at = i =>
                    {
                        var (me, foe) = (b.Loop.Context.Fighters[0], b.Loop.Context.Fighters[1]);
                        int to = foe.Pos.x > me.Pos.x ? 1 : -1;
                        float gap = Mathf.Abs(foe.Pos.x - me.Pos.x);
                        if (keys == "throws") return gap > .75f ? new FrameInput { dx = to } : new FrameInput { dx = to, p = i % 7 == 0 };
                        if (keys == "rolls" && foe.IsAttacking && foe.move.hits.Any(h => h.from - foe.moveFrame is > 2 and < 8)) return new FrameInput { dash = true, dx = to };
                        return default;
                    },
                });
                var boss = b.Spawn(CharacterCatalog.Get(id), 1, new AIInputSource { level = .7f });
                var ctx = b.Build();
                ctx.Begin();
                kage.ResetForRound(-1f, 1f); kage.BeginFight();
                boss.ResetForRound(1.2f, -1f); boss.BeginFight();
                boss.Phases.JumpTo(boss.Phases.Count - 1);
                var said = new System.Text.StringBuilder();
                int thrown = 0;
                ctx.Events.Published += e => { if (e.Type == CombatEventType.MoveStarted && e.Source == boss) said.Append(' ').Append(ctx.Clock.Frame).Append(':').Append(e.MoveId?.Replace(id + ".", "")); };
                for (int frame = 0; frame < 1200; frame++)
                {
                    boss.health = boss.maxHealth * .2f;
                    kage.health = kage.maxHealth;
                    var was = boss.state;
                    b.Loop.StepHeadless();
                    if (boss.state == FState.Thrown && was != FState.Thrown) { thrown++; said.Append(" THROWN"); }
                }
                Debug.Log($"{Tag}ultimate of {id}, Kage {keys}, thrown {thrown} times:{said}");
            }
            finally
            {
                Object.DestroyImmediate(root);
                GameFeel.ManualClock = null;
                Physics2D.simulationMode = simulation;
            }
        }

        /// <summary>
        /// A road's session from its first wave to its end, with a hurt Kage and foes a touch fells: what each gate gives him back, and the HUD's sign for it. In the
        /// log a line for each gate. On a road of another act nothing comes back.
        /// </summary>
        static void Heal(string id, string folder)
        {
            using var stage = new ActTwoGalleryStage(id);
            var kage = stage.Hero;
            var builder = (FightBuilder)typeof(ActTwoGalleryStage).GetField("_builder", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(stage);
            stage.Heal = false;
            stage.Fight.Floors = null;
            stage.Stand(kage, 1f, 1f, new Keys
            {
                at = i =>
                {
                    var foe = kage.opponent != null && kage.opponent.state != FState.KO ? kage.opponent : null;
                    float off = foe != null ? foe.Pos.x - kage.Pos.x : 9f;
                    return Mathf.Abs(off) > 1.1f ? new FrameInput { dx = foe != null ? (int)Mathf.Sign(off) : 1 } : new FrameInput { s = i % 9 == 0 };
                },
            });
            var road = new StretchSession(stage.Fight, builder, stage.Road, kage, foeLevel: .1f);
            road.Begin();
            using var hud = new KageGalleryHud(stage.Fight, () => kage, () => null, null, stage.Rig.cam, W, H);
            hud.Hud.BindStretch(road);
            UiClock.Reset();
            UiClock.Freeze(100f);
            int shots = 0, gates = 0, opened = -1;
            float had = 0f;
            for (int frame = 0; frame < 60 * 200 && !road.Cleared; frame++)
            {
                foreach (var f in road.Foes) if (f.state != FState.KO) f.health = Mathf.Min(f.health, 1f);
                if (road.GateClosed) kage.health = kage.maxHealth * (gates == 0 ? .3f : .9f);
                float before = kage.health;
                stage.Step();
                UiClock.Advance(1f / 60f);
                hud.Tick();
                if (road.EncountersCleared > gates) { gates = road.EncountersCleared; opened = frame; had = before; }
                int since = opened < 0 ? -1 : frame - opened;
                if (since == 100) Debug.Log($"{Tag}heal {id}: gate {gates} of {road.EncounterCount} opened, he had {had:0} of {kage.maxHealth:0} and now has {kage.health:0}");
                if (gates != 1 || since is not (4 or 20 or 60) || shots > 2) continue;
                stage.Look(new Vector2(kage.Pos.x, 2f), 3.1f);
                stage.Step();
                Save(hud.Over(stage.Shoot(W, H)), Path.Combine(folder, $"heal-{id}-{++shots}.png"));
            }
            Debug.Log($"{Tag}heal {id}: {(road.Cleared ? "cleared" : "NOT CLEARED")}, {road.StretchWave} of {road.TotalWaves} waves");
            road.Dispose();
            UiClock.Reset();
        }

        /// <summary>The prelude's road: the toll before and after it takes his weapon, the guards he meets with empty hands, and the merchant's stall.</summary>
        static void Prelude(string folder)
        {
            using var stage = new ActTwoGalleryStage(Rules.GameRules.PreludeStageId);
            var (kage, people) = (stage.Hero, new FightStager(stage.Fight, stage.Hero, stage.Rig));
            stage.Ground(1f, 27f);
            PreludeStaging.SetUp(Rules.GameRules.PreludeStageId, kage.transform.parent, people, new RoadBystanders());
            void Shoot(string name, float x, float middle, float size, string talks)
            {
                stage.Stand(kage, x, 1f, new ScriptedInput());
                stage.Look(new Vector2(middle, size * .62f), size);
                people.ActorFor(TollSoldier.Id)?.Play(talks == TollSoldier.Id ? ActorPose.Talk : ActorPose.Stand);
                people.ActorFor(Merchant.Id)?.Play(talks == Merchant.Id ? ActorPose.Talk : ActorPose.Stand);
                for (int i = 0; i < 40; i++) { stage.Step(); people.Tick(1f / 60f); }
                Save(stage.Shoot(W, H), Path.Combine(folder, "prelude-" + name + ".png"));
            }
            Shoot("1-toll", 5f, 6.1f, 2.3f, TollSoldier.Id);
            kage.Character.family = WeaponFamilies.Fists;                    // as StageWorld.TakePlayersWeapon does
            kage.Character.weaponId = Rules.GameRules.BareHands;
            kage.Character.weaponLevel = 1;
            kage.EquipWeapon(Rules.GameRules.BareHands);
            Shoot("2-empty-hands", 5f, 6.1f, 2.3f, null);
            Shoot("3-stall", 20f, 21.2f, 2.5f, Merchant.Id);
            Shoot("4-stall-wide", 20f, 21f, 3.6f, null);
            stage.Enter(OrderGuard.Id);
            stage.Stand(stage.Foe, 14.6f, -1f, stage.Still(stage.Foe));
            Shoot("5-guard", 13.1f, 13.8f, 2.8f, null);
        }

        static void Save(Texture2D shot, string file)
        {
            File.WriteAllBytes(file, shot.EncodeToPNG());
            Object.DestroyImmediate(shot);
            Debug.Log(Tag + "wrote " + file);
        }
    }
}
