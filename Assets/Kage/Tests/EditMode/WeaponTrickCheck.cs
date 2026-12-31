using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Whether the trait of each weapon of the second phase fires when a player's buttons ask for it, and keeps quiet when it should: each is played in the real fight by presses alone,
    /// against a foe who does one thing. Not a test of the suite: a report for whoever has just made or changed a weapon.
    /// <code>py Tools/kage_unity.py tricks -executeMethod Kage.Tests.WeaponTrickCheck.CommandLine -report Logs/tricks.txt -weapon hibari,ryujin</code>
    /// </summary>
    public static class WeaponTrickCheck
    {
        sealed class Keys : IInputSource
        {
            public Func<FrameInput> at;
            public void Sample() { }
            public FrameInput Poll(Fighter self) => at();
        }

        sealed class Bout
        {
            public KageGalleryStage stage;
            public Fighter Kage => stage.Kage;
            public Fighter Foe => stage.Foe;
            public int frame, delay;
            public readonly List<string> moves = new();
            public float start, nearest = 99f, highest;
            public int landed = -1;
            public string Move => Kage.move != null && Kage.IsAttacking ? Kage.move.id : null;
            public int At => Kage.moveFrame;
            public bool Did(string id) => moves.Contains(id);
            /// <summary>True on every fourth frame: a press, let go, and pressed again.</summary>
            public bool Tap => frame % 4 == 0;
            public MoveDef FoeMove(string id) => Foe.moves.All.First(m => m.id == id);
        }

        static readonly StringBuilder Report = new();
        static int _bad;
        /// <summary>Who stands before him.</summary>
        static string _foe = OrderGuard.Id;
        /// <summary><c>-trace</c>: every frame of his moves in the report.</summary>
        static bool Trace => Environment.GetCommandLineArgs().Contains("-trace");

        static void Play(string weapon, string what, float apart, Func<Bout, FrameInput> buttons, Action<Bout> foe, int frames, Func<Bout, bool> good, int delay = 0, bool quiet = false, List<int> worked = null, string foeHolds = "")
        {
            string line;
            bool ok = false;
            try
            {
                using var stage = new KageGalleryStage(weapon, null, "spike", "act3.stretch1", _foe, "stage");
                stage.Effects = false;
                stage.Place(apart, holds: "", foeHolds: foeHolds);
                var b = new Bout { stage = stage, delay = delay, start = stage.Kage.Pos.x };
                stage.Kage.input = new Keys { at = () => buttons(b) };
                string was = null;
                for (; b.frame < frames; b.frame++)
                {
                    foe?.Invoke(b);
                    stage.Step();
                    if (b.Move != was && b.Move != null) b.moves.Add(b.Move);
                    was = b.Move;
                    if (Trace && b.Move != null) Report.AppendLine($"       {b.frame,3} {b.Move} {b.At} hit {b.Kage.moveHit}; foe {b.Foe.state} {b.Foe.Pos.x - b.Kage.Pos.x:0.00} m, {b.Foe.LogicVelocity.x:0.00} m/s, stun {b.Foe.stateFrame}");
                    b.nearest = Mathf.Min(b.nearest, Mathf.Abs(b.Foe.Pos.x - b.Kage.Pos.x));
                    b.highest = Mathf.Max(b.highest, b.Foe.Pos.y);
                    if (b.landed < 0 && b.Kage.moveHit) b.landed = b.frame;
                    if (good(b)) { ok = true; break; }
                }
                line = $"{string.Join(" > ", b.moves)}; foe {b.Foe.state}, nearest {b.nearest:0.00} m, highest {b.highest:0.00} m, after {b.frame} frames";
            }
            catch (Exception e) { line = "broke: " + e.Message; }
            if (ok) worked?.Add(delay);
            if (quiet) return;
            if (!ok) _bad++;
            Report.AppendLine($"{(ok ? "ok  " : "BAD ")} {weapon}: {what}. {line}");
        }

        /// <summary>The thing must not happen in this time: good says that it did.</summary>
        static void Never(string weapon, string what, float apart, Func<Bout, FrameInput> buttons, Action<Bout> foe, int frames, Func<Bout, bool> happened, string foeHolds = "")
        {
            int before = _bad;
            Play(weapon, what, apart, buttons, foe, frames, happened, foeHolds: foeHolds);
            string all = Report.ToString();
            int last = all.LastIndexOf('\n', all.Length - 2) + 1;          // its line is the last one
            bool did = _bad == before || all.IndexOf("broke: ", last, StringComparison.Ordinal) >= 0;      // a run that broke proves nothing
            _bad = before + (did ? 1 : 0);
            Report.Remove(last, 4).Insert(last, did ? "BAD " : "ok  ");
        }

        static void Blow(Bout b, int frame = 10) { if (b.frame == frame) b.Foe.StartMove(b.FoeMove("guard.cross")); }

        public static void CommandLine()
        {
            var args = Environment.GetCommandLineArgs();
            string One(string name) { int i = Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1].Trim() : null; }
            var only = One("-weapon")?.Split(',');
            bool On(string id) => only == null || only.Contains(id);
            var none = default(FrameInput);
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                if (On("kannuki"))
                {
                    FrameInput Answer(Bout b, bool late)
                    {
                        if (b.frame < 60 && !b.Did("kannuki.jab") && (b.Foe.IsAttacking && b.Foe.moveFrame < 20 || b.frame < 12))
                            return new FrameInput { guard = late ? b.Foe.IsAttacking && b.Foe.moveFrame >= 13 : b.frame > 2, guardPressed = late ? b.Foe.IsAttacking && b.Foe.moveFrame == 13 : b.frame == 3 };
                        if (b.Move == "kannuki.jab") return new FrameInput { k = b.Tap };
                        return new FrameInput { s = b.Tap && b.Move == null };
                    }
                    Play("kannuki", "a last-moment block, Weapon, Kick opens the gate", 1.2f, b => Answer(b, true), b => Blow(b), 160, b => b.Did(KannukiMoves.OpenedGate.id));
                    Never("kannuki", "a guard held long before does not", 1.2f, b => Answer(b, false), b => Blow(b), 160, b => b.Did(KannukiMoves.OpenedGate.id));
                }
                if (On("hibari"))
                    Play("hibari", "Back + Weapon catches the cut, and the next thrust goes round him", 1.25f,
                        b => b.Foe.IsAttacking && b.Foe.moveFrame is >= 7 and <= 9 && !b.Did("hibari.catch") ? new FrameInput { dx = -1, s = true } : b.Did("hibari.bind") ? new FrameInput { s = b.Tap } : none,
                        b => Blow(b), 200, b => b.Did("hibari.turn") && b.Kage.Pos.x > b.Foe.Pos.x + .2f);
                if (On("hibari"))
                    Never("hibari", "a low cut goes under the fork", 1.2f, b => b.Foe.IsAttacking && b.Foe.moveFrame is >= 7 and <= 9 && !b.Did("hibari.catch") ? new FrameInput { dx = -1, s = true } : none,
                        b => { if (b.frame == 10) b.Foe.StartMove(b.FoeMove("guard.low")); }, 120, b => b.Did("hibari.bind"));
                if (On("tetsugan"))
                {
                    foreach (var (how, apart, rush) in new (string, float, Action<Bout>)[]
                    {
                        ("dashes", 3.4f, b => { if (b.frame == 26) b.Foe.input = new ScriptedInput().Add(300, fwd: 1, dash: true); }),
                        ("lunges with his sabre", 1.85f, b => { if (b.frame == 24) b.Foe.StartMove(b.FoeMove("guard.lunge")); }),
                    })
                        Play("tetsugan", "a foe who " + how + " into the brace is shoved", apart, b => b.frame == 14 ? new FrameInput { dx = -1, s = true } : none, rush, 120, b => b.Did(TetsuganMoves.Shove.id));
                    Never("tetsugan", "a foe who stands and waits is not", 1.6f, b => b.frame == 6 ? new FrameInput { dx = -1, s = true } : none, null, 110, b => b.Did(TetsuganMoves.Shove.id));
                    Play("tetsugan", "the low roll links into the heave", 1.4f, b => b.Did("tetsugan.barrel") ? new FrameInput { s = b.Tap } : new FrameInput { dy = -1, s = b.frame == 6 }, null, 120, b => b.Did("tetsugan.heave"));
                }
                if (On("yamaneko"))
                {
                    FrameInput Chase(Bout b) => !b.Did(YamanekoMoves.RiseId) ? new FrameInput { dy = b.frame >= 6 ? 1 : 0, s = b.frame == 6 }
                        : b.Kage.Grounded ? new FrameInput { dy = b.At > 14 && b.Tap ? 1 : 0, jump = b.At > 14 && b.Tap } : new FrameInput { s = b.Tap };
                    Play("yamaneko", "a clean rising rake, a jump and Weapon twice: the chase and one more", .85f, Chase, null, 220, b => b.Did(YamanekoMoves.ChaseId) && b.moves.Count(m => m == "yamaneko.dive") > 0);
                    Never("yamaneko", "a guarded rake opens no chase", .85f, Chase, null, 160, b => b.Did(YamanekoMoves.ChaseId), foeHolds: "G");
                }
                if (On("shiranui"))
                {
                    FrameInput Twice(Bout b) => new() { s = b.frame == 6 || (b.Move == ShiranuiMoves.CutId && b.At >= 8 && b.Tap) };
                    Play("shiranui", "a cut that lands opens the fast rear blade", 1.3f, Twice, null, 90, b => b.Did(ShiranuiMoves.Quick.id));
                    Play("shiranui", "a guarded one gives the slow blade", 1.3f, Twice, null, 90, b => b.Did("shiranui.reverse") && !b.Did(ShiranuiMoves.Quick.id), foeHolds: "G");
                }
                if (On("kurokiba"))
                {
                    Play("kurokiba", "the hook drags in who backs away", 1.55f, b => b.frame == 8 ? new FrameInput { dx = 1, s = true } : none,
                        b => { if (b.frame == 6) b.Foe.input = new ScriptedInput().Add(400, fwd: -1); }, 90, b => b.landed > 0 && b.frame > b.landed + 14 && b.nearest < 1.2f);
                    Never("kurokiba", "a foe who stands his ground is not dragged", 1.7f, b => b.frame == 8 ? new FrameInput { dx = 1, s = true } : none, null, 90, b => b.nearest < 1.35f);
                    Play("kurokiba", "and Punch follows", 1.55f, b => b.frame == 8 ? new FrameInput { dx = 1, s = true } : new FrameInput { p = b.At > 28 && b.Tap },
                        b => { if (b.frame == 6) b.Foe.input = new ScriptedInput().Add(400, fwd: -1); }, 120, b => b.moves.Count > 1);
                }
                if (On("nisshoku"))
                {
                    Play("nisshoku", "moon, then sun: he goes up", .85f, b => new FrameInput { s = b.frame == 6 || (b.Move == "nisshoku.hook" && b.At >= 9 && b.Tap) }, null, 110, b => b.Did(NisshokuMoves.UpperId) && b.highest > .4f);
                    Never("nisshoku", "a sun without a moon keeps him down", .85f, b => new FrameInput { p = false, dx = b.frame == 6 ? 1 : 0, s = b.frame == 6 }, null, 90, b => b.highest > .4f && !b.moves.Any(m => m.Contains("launch")));
                }
                if (On("ryujin"))
                {
                    var worked = new List<int>();
                    for (int d = 0; d <= 36; d += 3)
                    {
                        int swept = -1;
                        Play("ryujin", "", 1.5f, b =>
                        {
                            if (b.Move == "ryujin.prongs" && b.Kage.moveHit && swept < 0) swept = b.frame;
                            if (b.Did(RyujinMoves.ForkId)) return new FrameInput { s = b.Move == RyujinMoves.ForkId && b.Kage.moveHit && b.Tap };
                            if (swept >= 0) return new FrameInput { s = b.frame == swept + 12 + b.delay };
                            return new FrameInput { s = b.frame == 6 || (b.Move is "ryujin.check" or "ryujin.thrust" && b.At >= 14 && b.Tap) };
                        }, null, 260, b => b.Did(RyujinMoves.Claim.id), d, quiet: true, worked: worked);
                    }
                    bool ok = worked.Count >= 3;
                    if (!ok) _bad++;
                    Report.AppendLine($"{(ok ? "ok  " : "BAD ")} ryujin: after the prong sweep landed, Weapon pressed so many frames later catches him and claims: {(worked.Count == 0 ? "never" : string.Join(", ", worked.Select(w => w + 12)))} of 12 to 48");
                    Never("ryujin", "the fork at a foe who stands claims nothing", 1.4f, b => new FrameInput { dy = b.frame is >= 6 and < 10 ? 1 : 0, s = b.frame == 6 || (b.Move == RyujinMoves.ForkId && b.Tap) }, null, 90, b => b.Did(RyujinMoves.Claim.id));
                }
                if (On("tenkai"))
                {
                    FrameInput Breach(Bout b, int way) => b.Did("tenkai.breach")
                        ? new FrameInput { dx = way, s = b.Move == "tenkai.breach" && b.At >= 34 && b.Tap }
                        : new FrameInput { s = b.frame == 6 || (b.Move is "tenkai.check" or "tenkai.split" && b.At >= 18 && b.Tap) };
                    Play("tenkai", "the breach leaves a rift, and Forward + Weapon steps into it", 1.5f, b => Breach(b, 1), null, 260, b => b.moves.Any(m => m.Contains("riftStep") || m.Contains("step")));
                    Play("tenkai", "or Back + Weapon cuts it again", 1.5f, b => Breach(b, -1), null, 260, b => b.moves.Any(m => m.Contains("clos")));
                }
                if (On("mirror"))
                {
                    // the Mirror Guard sends Kage's knives back (SAN-360): Special + Down
                    _foe = OrderMirror.Id;
                    FrameInput Knife(Bout b) => b.frame == 14 ? new FrameInput { dy = -1, x = true } : none;
                    bool Struck(Bout b) => b.Foe.state is FState.Hitstun or FState.Launched or FState.Down;
                    bool Back(Bout b) => b.Kage.state is FState.Hitstun or FState.Launched or FState.Down;
                    Play("kannuki", "against the Mirror Guard: a knife from the front comes back and strikes Kage", 3.2f, Knife, null, 120, Back);
                    Never("kannuki", "against the Mirror Guard: and never touches him", 3.2f, Knife, null, 120, Struck);
                    Play("kannuki", "against the Mirror Guard: a knife while he cuts goes home", 3.2f, Knife, b => { if (b.frame == 16) b.Foe.StartMove(b.FoeMove("mirror.pair")); }, 120, Struck);
                    Play("kannuki", "against the Mirror Guard: a returned knife can be guarded", 3.2f, b => b.frame > 34 ? new FrameInput { guard = true, guardPressed = b.frame == 35 } : Knife(b), null, 120, b => b.Kage.state == FState.Blockstun);
                    _foe = OrderGuard.Id;
                }
            }
            catch (Exception e) { _bad++; Report.AppendLine("BAD  it stopped: " + e); }
            string file = Path.GetFullPath(One("-report") ?? "Logs/tricks.txt");
            File.WriteAllText(file, Report.ToString());
            Debug.Log("[Tricks]\n" + Report);
            EditorApplication.Exit(_bad > 0 ? 1 : 0);
        }
    }
}
