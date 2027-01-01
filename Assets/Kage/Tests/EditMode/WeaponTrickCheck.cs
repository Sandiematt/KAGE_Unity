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
            public int landed = -1, landed3 = -1;
            public string Move => Kage.move != null && Kage.IsAttacking ? Kage.move.id : null;
            public int At => Kage.moveFrame;
            public bool Did(string id) => moves.Contains(id);
            /// <summary>Once for each blow, on the first frame it has landed: a player who presses when he sees it land.</summary>
            public bool Lands => Kage.moveHit && _answered != moves.Count && (_answered = moves.Count) > 0;
            int _answered;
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
                    if (Trace && b.Move != null) Report.AppendLine($"       {b.frame,3} {b.Move} {b.At} hit {b.Kage.moveHit}; foe {b.Foe.state} {b.Foe.Pos.x - b.Kage.Pos.x:0.00} m, up {b.Foe.Pos.y:0.00}, {b.Foe.LogicVelocity.x:0.00} m/s, stun {b.Foe.stateFrame}; he {b.Kage.state} {b.Kage.health:0} of {b.Kage.maxHealth:0}");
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
                    string gate = KannukiMoves.OpenedGate.id;
                    // he guards the foe's cut, early or at the last moment, and presses Kick or Special after it
                    FrameInput Guard(Bout b, bool late, Btn then)
                    {
                        if (b.frame < 60 && !b.Foe.IsAttacking && b.frame > 12 || b.Foe.IsAttacking && b.Foe.moveFrame > 20) return new FrameInput { k = then == Btn.K && b.Tap, x = then == Btn.X && b.Tap };
                        return new FrameInput { guard = late ? b.Foe.IsAttacking && b.Foe.moveFrame >= 13 : b.frame > 2, guardPressed = late ? b.Foe.IsAttacking && b.Foe.moveFrame == 13 : b.frame == 3 };
                    }
                    // the baton string, and then one more button after a while
                    FrameInput String(Bout b, int wait, Btn then)
                    {
                        if (!b.Did(KannukiMoves.SwingId)) return new FrameInput { s = b.Tap };
                        if (b.landed3 < 0) { if (b.Move == KannukiMoves.SwingId && b.Kage.moveHit) b.landed3 = b.frame; return none; }
                        return b.frame < b.landed3 + wait ? none : new FrameInput { k = then == Btn.K && b.Tap, x = then == Btn.X && b.Tap };
                    }
                    Play("kannuki", "a guard held long before, then Kick opens the gate", 1.2f, b => Guard(b, false, Btn.K), b => Blow(b), 160, b => b.Did(gate));
                    Play("kannuki", "a last-moment block, then Special opens it", 1.2f, b => Guard(b, true, Btn.X), b => Blow(b), 160, b => b.Did(gate));
                    Play("kannuki", "the whole baton string, then Kick opens it", 1f, b => String(b, 0, Btn.K), null, 200, b => b.Did(gate) && b.Kage.moveHit);
                    Play("kannuki", "the whole baton string, then Special opens it, without Rage", 1f, b => { b.Kage.meter = 0f; return String(b, 0, Btn.X); }, null, 200, b => b.Did(gate) && b.Kage.moveHit);
                    Never("kannuki", "a hundred frames after the string it is shut again", 1f, b => String(b, 100, Btn.K), null, 260, b => b.Did(gate));
                    Never("kannuki", "Kick alone does not open it", 1f, b => new FrameInput { k = b.Tap }, null, 120, b => b.Did(gate));
                    Never("kannuki", "it opens once, not twice", 1f, b => String(b, 0, Btn.K), null, 260, b => b.moves.Count(m => m == gate) > 1);
                    Play("kannuki", "the gate goes through a foe who guards", 1f, b => { if (b.frame == 20) b.Kage.PrimeGate(); return new FrameInput { k = b.frame > 20 && b.Tap }; }, null, 120,
                        b => b.Did(gate) && b.Foe.state is FState.Launched or FState.Down, foeHolds: "G");
                    foreach (var (how, cut) in new[] { ("high", "guard.cross"), ("low", "guard.low"), ("lunging", "guard.lunge") })
                        Play("kannuki", $"the cross guard catches a {how} cut, and elbow and bar answer", 1.2f, b => b.Foe.IsAttacking && b.Foe.moveFrame is >= 7 and <= 9 && !b.Did("kannuki.guard") ? new FrameInput { dx = -1, s = true } : none,
                            b => { if (b.frame == 10) b.Foe.StartMove(b.FoeMove(cut)); }, 120, b => b.Did("kannuki.answer") && b.Kage.moveHit && b.Kage.moveFrame >= 12);
                    Play("kannuki", "and the gate stands open after it", 1.2f, b => b.Foe.IsAttacking && b.Foe.moveFrame is >= 7 and <= 9 && !b.Did("kannuki.guard") ? new FrameInput { dx = -1, s = true } : new FrameInput { k = b.Did("kannuki.answer") && b.Tap },
                        b => Blow(b), 160, b => b.Did(gate) && b.Kage.moveHit);
                    Play("kannuki", "a dash goes out of a jab that landed", 1f, b => new FrameInput { s = b.frame == 6, dx = b.Kage.moveHit ? -1 : 0, dash = b.Kage.moveHit && b.Tap }, null, 60, b => b.Did(KannukiMoves.JabId) && b.Kage.state == FState.Dash);
                    Play("kannuki", "a jump goes after the rising bolt, and both bars meet the foe up there", 1f,
                        b => !b.Did("kannuki.lift") ? new FrameInput { dy = 1, s = b.Tap } : b.Kage.Grounded ? new FrameInput { dy = 1, jump = b.Kage.moveHit && b.Tap } : new FrameInput { s = b.Tap }, null, 160, b => b.Move == "kannuki.drop" && b.Kage.moveHit);
                    Play("kannuki", "Weapon pressed on and on runs through five blows, and the fifth throws him up", 1f, b => new FrameInput { s = b.Tap }, null, 200,
                        b => string.Join(" ", b.moves) == "kannuki.jab kannuki.elbow kannuki.swing kannuki.low kannuki.lift" && b.Kage.moveHit && b.Foe.state == FState.Launched);
                    Play("kannuki", "the Special: the knee and both bars land", 1.1f, b => { b.Kage.meter = 100f; return new FrameInput { x = b.frame == 6 }; }, null, 120, b => b.Did("kannuki.breaker") && b.Kage.moveHit && b.Kage.moveFrame >= 18 && b.Kage.comboCount >= 2);
                }
                if (On("hibari"))
                {
                    const string Catch = HibariMoves.CatchId, Bind = HibariMoves.BindId, Switch = HibariMoves.TurnId;
                    // the fork goes up as the foe's blow is on its way; then: what he presses once it is caught
                    FrameInput Fork(Bout b, FrameInput then) => b.Foe.IsAttacking && b.Foe.moveFrame is >= 7 and <= 9 && !b.Did(Catch) ? new FrameInput { dx = -1, s = true } : b.Did(Bind) && b.Tap ? then : none;
                    void With(Bout b, string blow) { if (b.frame == 10) b.Foe.StartMove(b.FoeMove(blow)); }
                    foreach (var (how, blow) in new[] { ("cut", "guard.cross"), ("lunge", "guard.lunge"), ("kick", "guard.boot") })
                        Play("hibari", $"Back + Weapon catches a {how}, and the bind hurts him at once", 1.2f, b => Fork(b, none), b => With(b, blow), 120, b => b.Did(Bind) && b.Kage.moveHit && b.Foe.LastHitCounter && b.Foe.LastHitDamage >= 8);
                    foreach (var (how, press) in new[] { ("Weapon", new FrameInput { s = true }), ("Forward + Weapon", new FrameInput { dx = 1, s = true }), ("Special, without Rage,", new FrameInput { x = true }), ("Back + Weapon, still held,", new FrameInput { dx = -1, s = true }) })
                        Play("hibari", $"then {how} is the Side Switch: through, and the thrust lands from his other side", 1.25f, b => { b.Kage.meter = 0f; return Fork(b, press); }, b => With(b, "guard.cross"), 120,
                            b => b.Move == Switch && b.Kage.moveHit && b.Kage.Pos.x > b.Foe.Pos.x + .3f && b.Kage.facing < 0f);
                    Play("hibari", "with a wall at the foe's back he comes round on his own side, and it lands", 1.2f, b => Fork(b, new FrameInput { s = true }),
                        b => { if (b.frame == 5) b.Kage.ctx.Bounds.Set(b.Kage.ctx.Bounds.Left, b.Foe.Pos.x + .3f); With(b, "guard.cross"); }, 120, b => b.Move == Switch && b.Kage.moveHit && b.Kage.Pos.x < b.Foe.Pos.x);
                    Never("hibari", "one catch, one switch", 1.25f, b => Fork(b, new FrameInput { s = true }), b => With(b, "guard.cross"), 220, b => b.moves.Count(m => m == Switch) > 1);
                    Never("hibari", "a low cut goes under the fork", 1.2f, b => Fork(b, none), b => With(b, "guard.low"), 120, b => b.Did(Bind));
                    Never("hibari", "without a catch Weapon is no Side Switch", 1f, b => new FrameInput { s = b.Tap }, null, 160, b => b.Did(Switch));
                    Play("hibari", "a stance that met nothing is over soon: Weapon goes on from it", 1.1f, b => b.frame == 6 ? new FrameInput { dx = -1, s = true } : new FrameInput { s = b.frame == 26 }, null, 44, b => b.Did(Catch) && b.Did("hibari.thrust") && b.landed >= 0);
                    Play("hibari", "out of a lunge that landed the fork is up again", 1.8f, b => new FrameInput { dx = b.frame == 6 ? 1 : b.Did("hibari.lunge") ? -1 : 0, s = b.frame == 6 || b.Did("hibari.lunge") && b.landed >= 0 && b.Tap }, null, 60, b => b.landed >= 0 && b.Move == Catch);
                    Play("hibari", "and out of one that was guarded", 1.8f, b => new FrameInput { dx = b.frame == 6 ? 1 : b.Did("hibari.lunge") ? -1 : 0, s = b.frame == 6 || b.Did("hibari.lunge") && b.At > 10 && b.Tap }, null, 60, b => b.Move == Catch, foeHolds: "G");
                    Play("hibari", "a dash takes him out of a blow that landed", 1f, b => new FrameInput { s = b.frame == 6, dx = b.landed >= 0 ? -1 : 0, dash = b.landed >= 0 && b.Tap }, null, 40, b => b.landed >= 0 && b.Kage.state == FState.Dash);
                    Play("hibari", "Skylark: the boot takes him up, the rod puts him down, and Weapon finds him there", 1.2f, b => { b.Kage.meter = 100f; return new FrameInput { x = b.frame == 6, s = b.Did(HibariMoves.SkylarkId) && b.At > 20 && b.Tap }; }, null, 120,
                        b => b.Did(HibariMoves.SkylarkId) && b.Move == "hibari.tap" && b.Kage.moveHit);
                    Play("hibari", "Forward + Weapon three times: lunge, Gavel, and a tap for the man on the floor", 1.6f, b => new FrameInput { dx = b.frame == 6 ? 1 : 0, s = b.frame == 6 || b.Did("hibari.lunge") && b.Tap }, null, 120,
                        b => b.Did("hibari.gavel") && b.Move == "hibari.tap" && b.Kage.moveHit);
                    Play("hibari", "Down + Punch taps him there too", 1f, b => new FrameInput { dy = b.frame >= 6 ? -1 : 0, k = b.frame == 6, p = b.Foe.state == FState.Down && b.Move == null && b.Tap }, null, 120, b => b.Did("hibari.reap") && b.Move == "hibari.tap" && b.Kage.moveHit);
                }
                if (On("tetsugan"))
                {
                    string shove = TetsuganMoves.ShoveId;
                    // Back + Weapon on frame 6, the button down until this frame
                    FrameInput Braced(Bout b, int until) => new() { dx = b.frame is >= 6 and < 10 ? -1 : 0, s = b.frame == 6, weaponHeld = b.frame >= 6 && b.frame < until };
                    foreach (var (how, apart, rush) in new (string, float, Action<Bout>)[]
                    {
                        ("dashes", 3.4f, b => { if (b.frame == 26) b.Foe.input = new ScriptedInput().Add(300, fwd: 1, dash: true); }),
                        ("lunges with his sabre", 1.85f, b => { if (b.frame == 24) b.Foe.StartMove(b.FoeMove("guard.lunge")); }),
                    })
                        Play("tetsugan", "a foe who " + how + " into the held brace is shoved, and it lands", apart, b => Braced(b, 999), rush, 120, b => b.Move == shove && b.Kage.moveHit);
                    Play("tetsugan", "a foe at arm's length is shoved at once", 1.2f, b => Braced(b, 999), null, 40, b => b.Move == shove && b.Kage.moveHit);
                    Never("tetsugan", "with nobody near he stands braced as long as the button is down", 3.4f, b => Braced(b, 999), null, 100, b => b.frame > 8 && b.Move != TetsuganMoves.BraceId);
                    Play("tetsugan", "the button let go is the shove", 1.75f, b => Braced(b, 40), null, 70, b => b.Move == shove && b.Kage.moveHit);
                    Play("tetsugan", "no trap: a tap in front of nobody, and he is free again within 62 frames", 3.4f, b => Braced(b, 8), null, 68, b => b.Did(shove) && !b.Kage.IsAttacking);
                    Play("tetsugan", "forward out of the brace is the ram, and it gets there from 2.4 m", 2.4f, b => b.frame < 30 ? Braced(b, 999) : new FrameInput { dx = 1, weaponHeld = true }, null, 90, b => b.Move == "tetsugan.drive" && b.Kage.moveHit);
                    Play("tetsugan", "Weapon again is the Overhead Drop", 1.75f, b => new FrameInput { dx = b.frame == 6 ? -1 : 0, s = b.frame is 6 or 14, weaponHeld = b.frame is >= 6 and < 10 or >= 14 and < 18 }, null, 70, b => b.Move == "tetsugan.drop" && b.Kage.moveHit);
                    Play("tetsugan", "a guard gets him out of it", 3.4f, b => b.frame < 30 ? Braced(b, 999) : new FrameInput { guard = true }, null, 40, b => b.frame > 30 && b.Kage.IsGuarding);
                    Play("tetsugan", "a light blow does not stop the ram", 1.7f, b => new FrameInput { dx = b.frame == 12 ? 1 : 0, s = b.frame == 12 }, b => Blow(b, 10), 70, b => b.Move == "tetsugan.drive" && b.Kage.moveHit);
                    Play("tetsugan", "the drop opens a guard", 1.3f, b => new FrameInput { dx = b.frame == 6 ? -1 : 0, s = b.frame is 6 or 9, weaponHeld = b.frame is >= 6 and < 14 }, null, 60, b => b.Did("tetsugan.drop") && b.Foe.state == FState.Hitstun, foeHolds: "G");
                    Play("tetsugan", "and whoever only stands near it staggers", 2.9f, b => new FrameInput { dx = b.frame == 6 ? -1 : 0, s = b.frame is 6 or 9, weaponHeld = b.frame is >= 6 and < 14 }, null, 60, b => b.Move == "tetsugan.drop" && b.landed < 0 && b.Foe.state == FState.Hitstun);
                    Play("tetsugan", "the low roll picks him up and the heave meets him in the air", 1.4f, b => b.Did("tetsugan.barrel") ? new FrameInput { s = b.Tap } : new FrameInput { dy = -1, s = b.frame == 6 }, null, 160, b => b.Move == "tetsugan.heave" && b.Kage.moveHit);
                    Play("tetsugan", "a jump goes after what the heave threw up", 1.3f, b => new FrameInput { dy = b.frame == 6 ? 1 : 0, s = b.frame == 6, jump = b.landed >= 0 }, null, 90, b => b.Did("tetsugan.heave") && b.landed >= 0 && !b.Kage.Grounded && !b.Kage.IsAttacking);
                    Play("tetsugan", "the Special comes from 2.3 m, bounces him, and Weapon goes on from there", 2.3f, b => { b.Kage.meter = 100f; return new FrameInput { x = b.frame == 6, s = b.Move == TetsuganMoves.MountainId && b.landed >= 0 && b.Tap }; }, null, 180, b => b.Did(TetsuganMoves.MountainId) && b.Move == "tetsugan.barrel" && b.Kage.moveHit);
                    // a blow held back: the string's first, its third, and what a heavy blow in between does to it
                    int plain = 0, held = 0;
                    Play("tetsugan", "", 1.3f, b => new FrameInput { s = b.frame == 6, weaponHeld = b.frame is >= 6 and < 10 }, null, 60, b => { if (b.Kage.moveHit) plain = b.Foe.LastHitDamage; return plain > 0; }, quiet: true);
                    Play("tetsugan", "the Rib Check held back does half as much again", 1.3f, b => new FrameInput { s = b.frame == 6, weaponHeld = b.frame >= 6 }, null, 100, b => { if (b.Kage.moveHit) held = b.Foe.LastHitDamage; return held >= plain * 1.4f && plain > 0; });
                    Play("tetsugan", "let go half way, it comes at once", 1.3f, b => new FrameInput { s = b.frame == 6, weaponHeld = b.frame is >= 6 and < 30 }, null, 44, b => b.Move == TetsuganMoves.CheckId && b.Kage.moveHit);
                    bool struck = false;        // the foe's own blow has landed on him meanwhile
                    Play("tetsugan", "not even a heavy blow stops the drop once it is on its way", 1.4f, b => new FrameInput { dx = b.frame == 6 ? -1 : 0, s = b.frame is 6 or 9, weaponHeld = b.frame is >= 6 and < 14 },
                        b => { if (b.frame == 6) b.Foe.StartMove(b.Foe.moves.All.First(m => m.hits.Count > 0 && m.hits[0].heavy && !m.isThrow)); },
                        70, b => { struck |= b.Foe.IsAttacking && b.Foe.moveHit; return struck && b.Move == "tetsugan.drop" && b.Kage.moveHit; });
                    Never("tetsugan", "and there is no second blow before the stone is out of the first", 1.2f, b => new FrameInput { s = b.Tap }, null, 40, b => b.moves.Count > 1);
                }
                if (On("yamaneko"))
                {
                    // up once, then one button again and again: the leap and three strikes come by themselves
                    FrameInput Rave(Bout b, Btn ender) => !b.Did(YamanekoMoves.RiseId) ? new FrameInput { dy = b.frame == 6 ? 1 : 0, s = b.frame == 6 }
                        : ender == Btn.S ? new FrameInput { s = b.Tap }
                        : b.At is >= 7 and <= 10 && b.Tap ? new FrameInput { s = b.Move != YamanekoMoves.MaulId, k = b.Move == YamanekoMoves.MaulId } : none;       // one press a blow, or a Weapon is waiting before the Kick
                    bool All(Bout b, params string[] ids) => ids.All(b.Did);
                    Play("yamaneko", "a clean rising rake, then Weapon and nothing else: leap, three strikes, and the last one slams him into the deck", .95f, b => Rave(b, Btn.S), null, 200,
                        b => All(b, YamanekoMoves.ChaseId, YamanekoMoves.MaulId, YamanekoMoves.DiveId) && b.Foe.state == FState.Down);
                    Play("yamaneko", "or Kick for the last: he is hurled at the wall, and it gives him back", .95f, b => Rave(b, Btn.K),
                        b => { if (b.frame == 5) b.Kage.ctx.Bounds.Set(b.Kage.ctx.Bounds.Left, b.Foe.Pos.x + 2.4f); }, 200, b => b.Did(YamanekoMoves.HurlId) && b.Foe.state == FState.Launched && b.Foe.LogicVelocity is { x: < -1.5f, y: > 1f });
                    Play("yamaneko", "Down + Weapon, Weapon is a launcher too", .95f, b => b.frame == 6 ? new FrameInput { dy = -1, s = true } : new FrameInput { s = b.Did("yamaneko.gut") && b.Tap }, null, 220,
                        b => All(b, YamanekoMoves.RiseId, YamanekoMoves.ChaseId, YamanekoMoves.MaulId, YamanekoMoves.DiveId));
                    Play("yamaneko", "and so is the Special", 1.1f, b => { b.Kage.meter = 100f; return new FrameInput { x = b.frame == 6, s = b.Did(YamanekoMoves.FrenzyId) && (b.Move != YamanekoMoves.FrenzyId || b.At > 24) && b.Tap }; }, null, 220,
                        b => All(b, YamanekoMoves.FrenzyId, YamanekoMoves.ChaseId, YamanekoMoves.MaulId));
                    Play("yamaneko", "Up held out of the launcher is a jump, and Weapon goes after him from there", .95f, b => new FrameInput { dy = b.frame >= 6 && !b.Did(YamanekoMoves.ChaseId) ? 1 : 0, s = b.frame == 6 || (!b.Kage.Grounded && b.Tap) }, null, 200,
                        b => All(b, YamanekoMoves.ChaseId, YamanekoMoves.MaulId));
                    Never("yamaneko", "never a fourth strike", .95f, b => Rave(b, Btn.S), null, 200, b => b.moves.Count(m => m is YamanekoMoves.ChaseId or YamanekoMoves.MaulId or YamanekoMoves.DiveId or YamanekoMoves.HurlId) > 3);
                    Never("yamaneko", "a guarded rake opens no leap", .95f, b => Rave(b, Btn.S), null, 60, b => b.Did(YamanekoMoves.ChaseId), foeHolds: "G");
                    Play("yamaneko", "a dash takes him out of a claw blow that landed", .95f, b => new FrameInput { s = b.frame == 6, dx = b.landed >= 0 ? 1 : 0, dash = b.landed >= 0 && b.Tap }, null, 40, b => b.landed >= 0 && b.Kage.state == FState.Dash);
                    Play("yamaneko", "and out of one in the air", .95f, b => b.Move == YamanekoMoves.ChaseId ? new FrameInput { dx = 1, dash = b.At > 5 && b.Tap } : Rave(b, Btn.S), null, 120, b => b.Did(YamanekoMoves.ChaseId) && b.Kage.state == FState.Dash);
                    Play("yamaneko", "Forward + Weapon twice: the pounce from 2 m and both claws after it", 2f, b => new FrameInput { dx = b.frame >= 6 ? 1 : 0, s = b.frame == 6 || (b.Did("yamaneko.pounce") && b.Tap) }, null, 90, b => b.landed >= 0 && b.Did("yamaneko.savage"));
                    Play("yamaneko", "the gut hooks drag him in", 1.25f, b => new FrameInput { dy = b.frame == 6 ? -1 : 0, s = b.frame == 6 }, null, 60, b => b.landed >= 0 && Mathf.Abs(b.Foe.Pos.x - b.Kage.Pos.x) < .82f);
                }
                if (On("shiranui"))
                {
                    const string quick = ShiranuiMoves.QuickId, reverse = "shiranui.reverse", turn = "shiranui.turn", lunge = "shiranui.lunge";
                    FrameInput Tapped(Bout b) => new() { s = b.frame >= 6 && b.Tap };
                    FrameInput Held(Bout b) => new() { s = b.frame == 6, weaponHeld = b.frame >= 6 };
                    // this press first, and once it has landed Weapon again and again
                    FrameInput Then(Bout b, FrameInput first, string id) => b.frame == 6 ? first : new() { s = b.Did(id) && b.landed >= 0 && b.Tap };
                    Play("shiranui", "Weapon tapped: front, rear, front and the whole turn, every one of them lands", 1.3f, Tapped, null, 120, b => b.Did(quick) && b.Did(reverse) && b.Move == turn && b.At >= 18 && b.Kage.moveHit);
                    Play("shiranui", "Weapon held does the same by itself", 1.3f, Held, null, 120, b => b.Did(quick) && b.Did(reverse) && b.Move == turn && b.At >= 18 && b.Kage.moveHit);
                    Play("shiranui", "and it goes round in front of nobody too, and builds the flow", 4f, Held, null, 160, b => b.Did(turn) && b.Kage.Flow > .45f);
                    Never("shiranui", "one short tap is one cut", 1.3f, b => new() { s = b.frame == 6, weaponHeld = b.frame is >= 6 and < 13 }, null, 90, b => b.Did(quick));
                    Play("shiranui", "the staff is at full speed by the end of the string", 1.3f, Tapped, null, 140, b => b.Did(turn) && b.Kage.Flow > .95f);
                    Play("shiranui", "and has run down two seconds after he stopped", 1.3f, b => b.Did(turn) ? none : Tapped(b), null, 300, b => b.Did(turn) && b.frame > 100 && !b.Kage.IsAttacking && b.Kage.Flow <= 0f);
                    foreach (var (how, first, id, next) in new[]
                    {
                        ("the thrust", new FrameInput { dx = 1, s = true }, lunge, quick), ("the low sweep", new FrameInput { dy = -1, s = true }, "shiranui.sweep", quick),
                        ("the prod", new FrameInput { p = true }, "shiranui.jab", quick), ("the rising wheel", new FrameInput { dy = 1, s = true }, "shiranui.rise", reverse),
                    })
                        Play("shiranui", $"{how} goes on into the other end, and that lands", 1.2f, b => Then(b, first, id), null, 110, b => b.Move == next && b.Kage.moveHit);
                    Play("shiranui", "Back + Weapon lands on whoever comes in, gets him out of reach, and Weapon takes him back in", 1.2f, b => Then(b, new FrameInput { dx = -1, s = true }, "shiranui.retreat"), null, 120, b => b.Move == lunge && b.Kage.moveHit);
                    Play("shiranui", "the same with nobody there to be hit", 2f, b => b.frame == 6 ? new FrameInput { dx = -1, s = true } : new() { s = b.Did("shiranui.retreat") && b.Tap }, null, 120, b => b.Did(lunge));
                    foreach (var (how, press, id) in new[] { ("Punch", Btn.P, "shiranui.pin"), ("Kick", Btn.K, "shiranui.lowKick"), ("Weapon", Btn.S, "shiranui.sweep") })
                    {
                        string asked = null;            // one press a blow: a second would wait and go first
                        FrameInput Once(Bout b)
                        {
                            if (b.frame == 6) return new() { s = true };
                            if (b.Move == null || b.Move == asked || b.At < 4 || b.Did(id)) return none;
                            if (b.Move == turn && !b.Kage.moveHit) return none;
                            asked = b.Move;
                            return b.Move == turn ? new() { p = press == Btn.P, k = press == Btn.K, s = press == Btn.S } : new() { s = true };
                        }
                        Play("shiranui", $"after the turn he lies there, and {how} still gets him", 1.3f, Once, null, 200, b => b.Move == id && b.Kage.moveHit);
                    }
                    Play("shiranui", "a jump goes after the rising wheel, and the falling one meets him up there", 1.1f,
                        b => !b.Did("shiranui.rise") ? new FrameInput { dy = 1, s = b.Tap } : b.Kage.Grounded ? new FrameInput { dy = 1, jump = b.Kage.moveHit && b.Tap } : new FrameInput { s = b.Tap }, null, 160, b => b.Move == "shiranui.wheel" && b.Kage.moveHit);
                    Play("shiranui", "the Special out of a cut that landed: all three of its blows", 1.2f, b => { b.Kage.meter = 100f; return new FrameInput { s = b.frame == 6, x = b.landed >= 0 && !b.Did("shiranui.sea") && b.Tap }; }, null, 140,
                        b => b.Move == "shiranui.sea" && b.At >= 28 && b.Kage.comboCount >= 4);
                }
                if (On("kurokiba"))
                {
                    FrameInput fs = new() { dx = 1, s = true };
                    // the hook at frame 8, and out of it, from the moment it is on, the button that is tapped
                    Func<Bout, FrameInput> Hook(FrameInput then) => b => b.frame == 8 ? fs : b.Did(KurokibaMoves.HookId) && b.Move is KurokibaMoves.HookId or KurokibaMoves.HaulId && b.Kage.moveHit && b.Tap ? then : none;
                    void Flees(Bout b) { if (b.frame == 6) b.Foe.input = new ScriptedInput().Add(400, fwd: -1); }
                    Play("kurokiba", "the hook drags in who backs away", 1.55f, Hook(none), Flees, 110, b => b.landed > 0 && b.nearest < 1.05f);
                    Play("kurokiba", "and who stands his ground", 1.9f, Hook(none), null, 110, b => b.landed > 0 && b.nearest < 1.05f);
                    Play("kurokiba", "Weapon follows, the Execution, and lands", 1.9f, Hook(new() { s = true }), null, 160, b => b.Move == KurokibaMoves.CleaveId && b.Kage.moveHit);
                    Play("kurokiba", "Punch follows and lands", 1.9f, Hook(new() { p = true }), Flees, 160, b => b.Move == "cleaver.hack" && b.Kage.moveHit);
                    Play("kurokiba", "Kick follows and lands", 1.9f, Hook(new() { k = true }), null, 160, b => b.Move == "cleaver.kick" && b.Kage.moveHit);
                    Play("kurokiba", "the Special follows and lands", 1.9f, Hook(new() { x = true }), b => b.Kage.meter = 100f, 190, b => b.Move == KurokibaMoves.DropId && b.Kage.moveHit);
                    Never("kurokiba", "nobody is dragged by a hook he guarded", 1.7f, Hook(none), b => { if (b.frame == 4) b.Foe.input = new ScriptedInput().Add(400, buttons: "G"); }, 110, b => b.nearest < 1.05f);
                    _foe = OrderIronclad.Id;
                    Play("kurokiba", "one too heavy to come: Kage steps in", 1.9f, Hook(none), null, 120, b => b.Move == KurokibaMoves.HaulId && b.Kage.moveHit && b.nearest < 1.2f);
                    Play("kurokiba", "and the Execution follows that, too", 1.9f, Hook(new() { s = true }), null, 220, b => b.Did(KurokibaMoves.HaulId) && b.Move == KurokibaMoves.CleaveId && b.Kage.moveHit);
                    Play("kurokiba", "and any blow follows that: Up + Weapon", 1.9f, b => b.frame == 8 ? fs : b.Move == KurokibaMoves.HaulId && b.Kage.moveHit && b.Tap ? new FrameInput { dy = 1, s = true } : none, null, 160, b => b.Did(KurokibaMoves.HaulId) && b.Move == "kurokiba.rise");
                    _foe = OrderGuard.Id;
                }
                if (On("nisshoku"))
                {
                    // each press of a string once, a few frames after the blow before it has begun
                    int asked = 0;
                    FrameInput Then(Bout b, params FrameInput[] presses)
                    {
                        if (b.frame == 6) { asked = 1; return presses[0]; }
                        if (b.frame < 6 || b.moves.Count < asked || asked >= presses.Length || b.Move == null || b.At < 3) return none;
                        return presses[asked++];
                    }
                    FrameInput s = new() { s = true }, p = new() { p = true }, x = new() { x = true }, back = new() { s = true, dx = -1 };
                    Play("nisshoku", "moon, then sun: he goes up", .9f, b => Then(b, s, s), null, 110, b => b.Did(NisshokuMoves.UpperId) && b.highest > .6f);
                    Never("nisshoku", "a sun without a moon keeps him down", .9f, b => b.frame == 6 ? new FrameInput { dx = 1, s = true } : none, null, 90, b => b.highest > .4f);
                    Play("nisshoku", "Weapon, Punch, Weapon: two moons, and the eclipse is total", .9f, b => Then(b, s, p, s), null, 140, b => b.Did(NisshokuMoves.EclipseId) && b.Kage.EclipseIsTotal);
                    Never("nisshoku", "Weapon three times: the sun has spent the charge, and it is not", .9f, b => Then(b, s, s, s), null, 140, b => b.Kage.EclipseIsTotal);
                    Play("nisshoku", "Weapon, Punch, Special: a total Corona", .9f, b => Then(b, s, p, x), b => b.Kage.meter = 100f, 140, b => b.Did(NisshokuMoves.CoronaId) && b.Kage.EclipseIsTotal);
                    int charge = 0;
                    Play("nisshoku", "Back + Weapon out of the string carries both charges off", .9f, b => Then(b, s, back), b => charge = Mathf.Max(charge, b.Kage.StyleCharge), 80, b => b.frame > 70 && b.Kage.StyleCharge == 2 && b.Foe.Pos.x - b.Kage.Pos.x > 1.7f);
                    Play("nisshoku", "and Weapon brings him back in behind the sun", .9f, b => Then(b, s, back, s), null, 160, b => b.Did(NisshokuMoves.ShoulderId) && b.Kage.moveHit && b.Move == NisshokuMoves.ShoulderId);
                    Play("nisshoku", "the wave reaches a foe the blow does not", 2.3f, b => b.frame == 6 ? x : none, b => { b.Kage.meter = 100f; if (b.frame < 8) b.Kage.FillCharge(); }, 60, b => b.highest > .4f);
                    Play("nisshoku", "a dash out of a moon that landed", .9f,
                        b => b.Move == NisshokuMoves.HookId && b.Kage.moveHit ? new FrameInput { dx = 1, dash = true } : Then(b, s), null, 60, b => b.Kage.state == FState.Dash);
                    int out_ = 0;
                    Never("nisshoku", "but not out of the sun, before it is out of him", .9f,
                        b => b.Move == NisshokuMoves.UpperId && b.Kage.moveHit ? new FrameInput { dx = 1, dash = b.Tap } : Then(b, s, s), b => { if (b.Move == NisshokuMoves.UpperId) out_ = b.At; }, 90, b => b.Did(NisshokuMoves.UpperId) && b.Kage.state == FState.Dash && out_ < 23);
                    Play("nisshoku", "Weapon twice and the Special: it meets him up there", .9f, b => Then(b, s, s, x), b => b.Kage.meter = 100f, 140, b => b.Move == NisshokuMoves.CoronaId && b.Kage.moveHit);
                    Play("nisshoku", "a launcher, and the eclipse on his way down", .9f, b => Then(b, new FrameInput { s = true, dy = -1 }, s, s), null, 160, b => b.Did(NisshokuMoves.LaunchId) && b.Move == NisshokuMoves.EclipseId && b.Kage.moveHit);
                    Play("nisshoku", "Punch three times goes over, under and round: two moons, and a third", .9f, b => Then(b, p, p, p), null, 120, b => b.Did(NisshokuMoves.DipId) && b.Move == NisshokuMoves.AuId && b.Kage.moveHit && b.Kage.StyleCharge == 2);
                    Play("nisshoku", "the cartwheel goes through a blow", .9f, b => b.frame == 12 ? p : none, b => { if (b.frame == 12) b.Kage.StartMove(b.Kage.moves.All.First(m => m.id == NisshokuMoves.AuId)); Blow(b, 10); }, 90, b => b.Move == NisshokuMoves.AuId && b.Kage.moveHit && b.Kage.health >= b.Kage.maxHealth);
                    // the moon out of his hand
                    FrameInput Out(Bout b, int way = 0) => new() { dx = b.frame is >= 6 and < 26 ? way : 0, s = b.frame == 6, weaponHeld = b.frame >= 6 && !b.Kage.MoonAway };
                    FrameInput Later(Bout b, FrameInput then, int wait, int way = 0) => b.Kage.MoonStays && b.frame >= wait ? b.Tap ? then : none : Out(b, way);
                    Never("nisshoku", "a tap of Weapon keeps the moon in his hand", 1.6f, b => b.frame == 6 ? s : none, null, 90, b => b.Kage.MoonAway);
                    Play("nisshoku", "Weapon held sends it out, and it wheels where it met him", 2.2f, b => Out(b), null, 90, b => b.Did(NisshokuMoves.OrbitId) && b.Kage.MoonStays);
                    Play("nisshoku", "Forward and Weapon held does the same", 2.6f, b => Out(b, 1), null, 90, b => b.Did(NisshokuMoves.OrbitId) && b.Kage.MoonStays);
                    Play("nisshoku", "out there it goes on cutting and stores both charges", 2.2f, b => Out(b), null, 130, b => b.Kage.MoonStays && b.Kage.StyleCharge == 2);
                    Play("nisshoku", "he fights on with the sun: Punch is the Sun Flare", 2.2f, b => Later(b, new FrameInput { p = true }, 40), null, 130, b => b.Kage.MoonAway && b.Move == NisshokuMoves.FlareId);
                    Play("nisshoku", "and with his legs", 2.2f, b => Later(b, new FrameInput { k = true }, 40), null, 130, b => b.Kage.MoonAway && b.Move == "nisshoku.snap");
                    Play("nisshoku", "Weapon shuts the two: who stood at the moon is in the middle of it, and goes up", 2.6f, b => Later(b, s, 50), null, 160, b => b.Move == NisshokuMoves.ImplodeId && !b.Kage.MoonAway && b.Foe.state == FState.Launched && b.highest > .8f);
                    Play("nisshoku", "so does Special, without Rage", 2.6f, b => { b.Kage.meter = 0f; return Later(b, x, 50); }, null, 160, b => b.Move == NisshokuMoves.ImplodeId && b.Foe.state == FState.Launched);
                    Play("nisshoku", "he draws in who stands between them", 1.3f, b => { if (b.frame == 6) b.Kage.LetMoonGo(new Vector2(b.Kage.Pos.x + 2.9f, 1f)); return b.frame == 12 ? s : none; }, null, 90, b => b.Move == NisshokuMoves.ImplodeId && b.Foe.state == FState.Launched);
                    Play("nisshoku", "Back + Weapon calls it home over his shoulder", 2.6f, b => Later(b, back, 50), null, 160, b => b.Did(NisshokuMoves.HomeId) && !b.Kage.MoonAway);
                    Play("nisshoku", "left alone it comes home by itself", 2.6f, b => Out(b), b => { if (b.frame == 4) b.Foe.input = new ScriptedInput().Add(600); }, 420, b => b.Did(NisshokuMoves.OrbitId) && b.frame > 200 && !b.Kage.MoonAway);
                    Play("nisshoku", "struck off his feet he has it again", 2.6f, b => Out(b), b => { if (b.Kage.MoonStays && b.frame == 60) b.Kage.state = FState.Down; }, 90, b => b.frame > 60 && !b.Kage.MoonAway);
                }
                if (On("ryujin"))
                {
                    string fork = RyujinMoves.ForkId, claim = RyujinMoves.ClaimId, prongs = RyujinMoves.ProngsId, storm = RyujinMoves.StormId;
                    // the string by its rhythm, up to the sweep that throws him up
                    FrameInput String(Bout b) => new() { s = b.frame == 6 || b.Move is "ryujin.check" or "ryujin.thrust" && b.Lands };
                    bool Claimed(Bout b) => b.Did(claim) && b.Move == claim && b.Kage.moveHit;
                    var worked = new List<int>();
                    for (int d = 0; d <= 24; d += 3)
                    {
                        int swept = -1;
                        Play("ryujin", "", 1.4f, b =>
                        {
                            if (b.Move == prongs && b.Kage.moveHit && swept < 0) swept = b.frame;
                            return swept >= 0 ? new FrameInput { s = b.frame == swept + 3 + b.delay } : String(b);
                        }, null, 300, Claimed, d, quiet: true, worked: worked);
                    }
                    // he is up there for about 35 frames and the fork needs 12: every press of the first 15 has to do, and after that he has landed
                    bool ok = Enumerable.Range(0, 5).All(i => worked.Contains(3 * i));
                    if (!ok) _bad++;
                    Report.AppendLine($"{(ok ? "ok  " : "BAD ")} ryujin: after the prong sweep landed, one press of Weapon so many frames later catches him and the impale lands by itself: {(worked.Count == 0 ? "never" : string.Join(", ", worked.Select(w => w + 3)))} of 3 to 27, and 3 to 15 are asked for");
                    Play("ryujin", "the same out of the low sweep, with the stick held forward", 1.3f, b => b.frame == 6 ? new FrameInput { dy = -1, s = true } : new FrameInput { dx = 1, s = b.Move == RyujinMoves.SweepId && b.Kage.moveHit && b.Tap }, null, 220, Claimed);
                    Play("ryujin", "a foe who jumps is drawn in from two metres and caught", 2.1f, b => new FrameInput { dy = b.frame is >= 14 and < 18 ? 1 : 0, s = b.frame == 14 },
                        b => { if (b.frame == 6) b.Foe.input = new ScriptedInput().Add(1, dy: 1).Add(200); }, 150, Claimed);
                    Play("ryujin", "one who stands is thrown up; Weapon, and Weapon again, and he hangs on the horns", 1.2f,
                        b => new FrameInput { dy = b.frame == 6 ? 1 : 0, s = b.frame == 6 || (b.Move == fork && b.Kage.moveHit || b.Move == prongs && b.Kage.moveHit) && b.Tap }, null, 320, b => b.Did(prongs) && Claimed(b));
                    Never("ryujin", "the fork alone at one who stands claims nothing", 1.2f, b => new FrameInput { dy = b.frame == 6 ? 1 : 0, s = b.frame == 6 }, null, 110, b => b.Did(claim));
                    Never("ryujin", "nor at one who guards", 1.2f, b => new FrameInput { dy = b.frame == 6 ? 1 : 0, s = b.frame == 6 }, null, 110, b => b.Did(claim), foeHolds: "G");
                    Play("ryujin", "the Special throws him up, and Weapon catches him out of it", 1.4f, b => { if (b.frame < 7) b.Kage.meter = 100f; return new FrameInput { x = b.frame == 6, s = b.Move == storm && b.Kage.moveHit && b.Tap }; }, null, 240, b => b.Did(storm) && Claimed(b));
                    Play("ryujin", "the Special out of a thrust that landed", 1.3f, b => { b.Kage.meter = 100f; return b.Move == "ryujin.thrust" ? new FrameInput { x = b.Kage.moveHit && b.Tap } : String(b); }, null, 160, b => b.Move == storm && b.Kage.moveHit);
                    Play("ryujin", "a jump goes after him out of the prong sweep, and the plunge meets him up there", 1.3f,
                        b => !b.Did(prongs) ? String(b) : b.Kage.Grounded ? new FrameInput { dy = 1, jump = b.Kage.moveHit && b.Tap } : new FrameInput { s = b.Tap }, null, 300, b => b.Move == "ryujin.plunge" && b.Kage.moveHit);
                    // the throw: Forward + Weapon and the button still down; out through the foe, and it stands
                    FrameInput Throw(Bout b, int way = 1) => new() { dx = b.frame is >= 6 and < 30 ? way : 0, s = b.frame == 6, weaponHeld = b.frame >= 6 && !b.Kage.TridentAway };
                    FrameInput After(Bout b, FrameInput then, int wait) => b.Kage.Trident == TridentIs.Planted && b.Kage.TridentAge >= wait ? b.Tap ? then : none : Throw(b);
                    Never("ryujin", "a tap of Forward + Weapon does not throw it", 1.6f, b => new FrameInput { dx = b.frame == 6 ? 1 : 0, s = b.frame == 6, weaponHeld = b.frame is >= 6 and < 11 }, null, 80, b => b.Kage.TridentAway);
                    Play("ryujin", "held it flies across the stage, goes through him and stands there, and he is held to it", 4.2f, b => Throw(b), null, 90, b => b.Kage.Trident == TridentIs.Planted && b.Kage.Skewered == b.Foe && b.Foe.state == FState.Hitstun);
                    Play("ryujin", "Back + Weapon held throws it as well, and it meets one who stands right before him", 1.2f, b => Throw(b, -1), null, 90, b => b.Kage.Trident == TridentIs.Planted && b.Foe.state == FState.Hitstun);
                    Play("ryujin", "he has his fists while it is gone", 1.3f, b => After(b, new FrameInput { p = true }, 4), null, 120, b => b.Kage.TridentAway && b.Kage.IsAttacking && b.Kage.move.id == "jab" && b.Kage.moveHit);
                    int bolts = 0;
                    Play("ryujin", "the lightning strikes round it, and again", 3.2f, b => Throw(b), b => { if (b.frame == 0) b.stage.Met += (by, on, how) => { if (by == b.Kage && b.Kage.Trident == TridentIs.Planted && b.Kage.TridentAge >= RyujinMoves.FirstBolt) bolts++; }; }, 200, b => bolts >= 2);
                    Play("ryujin", "Weapon calls it back through him, and he goes straight on onto the horns", 3.4f, b => After(b, new FrameInput { s = true }, 20), null, 220, b => b.Did(RyujinMoves.RecallId) && b.Did(fork) && Claimed(b));
                    Play("ryujin", "Forward + Weapon puts him there, and it comes up out of the ground", 4f, b => After(b, new FrameInput { dx = 1, s = true }, 14), null, 160, b => b.Move == RyujinMoves.BlinkId && b.Kage.moveHit && !b.Kage.TridentAway && b.Foe.state == FState.Launched);
                    Play("ryujin", "and so does Special, without Rage", 4f, b => { b.Kage.meter = 0f; return After(b, new FrameInput { x = true }, 14); }, null, 160, b => b.Move == RyujinMoves.BlinkId && b.Kage.moveHit);
                    Play("ryujin", "left alone it comes home by itself", 6.5f, b => Throw(b), b => { if (b.frame == 4) b.Foe.input = new ScriptedInput().Add(600); }, 520, b => b.Did(RyujinMoves.HarpoonId) && b.frame > 300 && !b.Kage.TridentAway);
                    // the same prod from close by and with the points
                    float Loss(float apart)
                    {
                        float lost = 0f;
                        Play("ryujin", "", apart, b => new FrameInput { p = b.frame == 6 }, null, 60, b => { if (b.Kage.moveHit) lost = b.Foe.LastHitDamage; return lost > 0f; }, quiet: true);
                        return lost;
                    }
                    float inside = Loss(0.95f), points = Loss(1.95f);
                    ok = inside > 0f && points > inside;
                    if (!ok) _bad++;
                    Report.AppendLine($"{(ok ? "ok  " : "BAD ")} ryujin: a prod does {inside:0.#} with the shaft at 0.95 m and {points:0.#} with the points at 1.95 m");
                }
                if (On("tenkai"))
                {
                    string breach = TenkaiMoves.BreachId, sky = TenkaiMoves.SkyId, sever = TenkaiMoves.SeverId;
                    // one press a blow, once it has landed
                    FrameInput String(Bout b) => new() { s = b.frame == 6 || b.Move is TenkaiMoves.CheckId or "tenkai.night" && b.Kage.moveHit && b.Lands };
                    FrameInput Breach(Bout b, int way) => b.Did(breach) ? new FrameInput { dx = way, s = b.Move == breach && b.At >= TenkaiMoves.Opens && b.Tap } : String(b);
                    FrameInput Special(Bout b, int way) => b.Did(sky) ? new FrameInput { dx = way, s = way != 0 && b.Move == sky && b.At >= TenkaiMoves.Opens && b.Tap } : new FrameInput { x = b.frame == 6 };
                    void Rage(Bout b) => b.Kage.meter = 100f;
                    bool Felled(Bout b) => b.Foe.state is FState.Launched or FState.Down;
                    // each press of a string once, when the blow before it has landed
                    FrameInput InTurn(Bout b, string buttons) => b.frame != 6 && (b.moves.Count >= buttons.Length || !b.Lands) ? none
                        : new FrameInput { s = buttons[b.moves.Count] == 'S', p = buttons[b.moves.Count] == 'P' };
                    foreach (var (buttons, ends) in new[] { ("SSS", breach), ("PPP", TenkaiMoves.HorizonId), ("SPS", breach), ("PSP", TenkaiMoves.CrossId), ("SSP", TenkaiMoves.CrossId), ("SPP", TenkaiMoves.HorizonId) })
                        Play("tenkai", $"{buttons} ends in {ends}, and it lands", 1.3f, b => InTurn(b, buttons), null, 180, b => b.moves.Count == 3 && b.Move == ends && b.Kage.moveHit);
                    Play("tenkai", "the breach leaves a rift, and Forward + Weapon steps into it", 1.3f, b => Breach(b, 1), null, 240, b => b.Move == "tenkai.step" && b.Kage.moveHit);
                    Play("tenkai", "or Back + Weapon shuts both swords on it", 1.3f, b => Breach(b, -1), null, 240, b => b.Did("tenkai.close") && Felled(b));
                    Never("tenkai", "a string that is not answered cuts nothing twice", 1.3f, b => String(b), null, 200, b => b.Did("tenkai.step") || b.Did("tenkai.close") || b.Did(sever));
                    Play("tenkai", "the Special tears the sky and leaves a rift as well", 1.3f, b => Special(b, 0), Rage, 90, b => b.Did(sky) && b.highest > .6f && b.Kage.StylePlaceLeft > 0);
                    Play("tenkai", "and Forward + Weapon goes through it", 1.3f, b => Special(b, 1), Rage, 160, b => b.Move == "tenkai.step" && b.At > TenkaiMoves.LeapTo);
                    Play("tenkai", "the Special out of a landed breach, and two rifts stand", 1.3f, b => b.Did(breach) ? new FrameInput { x = b.Move == breach && b.Kage.moveHit && b.Tap } : String(b), Rage, 260, b => b.Did(sky) && b.Kage.StylePlaces == 2);
                    // a horizon held back tears the air with nobody there; let go early it does not
                    FrameInput Horizon(Bout b, bool hold) => b.Did(TenkaiMoves.HorizonId) ? new FrameInput { punchHeld = hold } : new FrameInput { p = b.frame == 6 || b.Lands, punchHeld = hold && b.Did("tenkai.split") };
                    Play("tenkai", "a White Horizon held back to the full tears a rift", 1.3f, b => Horizon(b, true), null, 240, b => b.Did(TenkaiMoves.HorizonId) && b.Kage.StylePlaces == 1);
                    Never("tenkai", "and a tap of it does not", 1.3f, b => Horizon(b, false), null, 200, b => b.Kage.StylePlaces > 0);
                    // Weapon held with a rift open: he gathers, and the rift cuts a foe who stands by it and not by him
                    Play("tenkai", "an answer goes before the presses that were still waiting", 1.3f, b => b.Did(breach) ? new FrameInput { dx = b.At > 24 ? 1 : 0, s = b.Move == breach && (b.At is 8 or 12 or 25) } : String(b), null, 200, b => b.Did("tenkai.step"));
                    void Torn(Bout b, float at) { if (b.frame == 5) b.Kage.OpenRift(at); }
                    FrameInput Held(Bout b) => new() { s = b.frame == 10, weaponHeld = b.frame >= 10 };
                    Play("tenkai", "Weapon held with a rift open is the Sever, and it reaches who stands at the rift", 3.6f, Held, b => Torn(b, 3.5f), 90, b => b.Did(sever) && Felled(b));
                    Play("tenkai", "it takes both rifts at once", 3.6f, Held, b => { Torn(b, 3.5f); Torn(b, 1.2f); }, 90, b => b.Did(sever) && Felled(b) && b.Kage.StylePlaces == 0);
                    Never("tenkai", "held with no rift it is a Black Cut", 1.3f, Held, null, 70, b => b.Did(sever));
                    Play("tenkai", "the Closing Cut shuts a rift from right across the stage", 6.4f, b => new FrameInput { dx = b.frame == 10 ? -1 : 0, s = b.frame == 10 }, b => Torn(b, 6.3f), 60, b => b.Did("tenkai.close") && Felled(b));
                    // a foe who comes after him walks into the cut he left
                    Play("tenkai", "a Hanging Retreat cuts whoever follows it", 1.5f, b => b.frame == 14 ? new FrameInput { dx = -1, s = true } : none,
                        b => { if (b.frame == 6) b.Foe.input = new ScriptedInput().Add(400, fwd: 1); }, 60, b => b.Foe.state == FState.Hitstun && b.Kage.move == b.Kage.moves.All.First(m => m.id == "tenkai.retreat"));
                    int when = 0;
                    Never("tenkai", "no dash before the sword is out of him", 1.2f, b => new FrameInput { s = b.frame == 6, dx = b.frame > 20 ? 1 : 0, dash = b.Kage.moveHit && b.Tap }, b => { if (b.Move == TenkaiMoves.CheckId) when = b.At; }, 60, b => b.Kage.state == FState.Dash && when < 24);
                    Play("tenkai", "and one after", 1.2f, b => new FrameInput { s = b.frame == 6, dx = b.frame > 20 ? 1 : 0, dash = b.Kage.moveHit && b.Tap }, null, 60, b => b.Kage.state == FState.Dash);
                    Play("tenkai", "Kick out of the first cut, and Weapon back in", 1.2f, b => b.frame == 6 ? new FrameInput { s = true } : b.moves.Count > 2 || !b.Lands ? none : b.moves.Count == 1 ? new FrameInput { k = true } : new FrameInput { s = true }, null, 180,
                        b => b.moves.Count > 2 && b.Kage.moveHit && b.moves[2].StartsWith("tenkai."));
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
            OneStart.End(_bad > 0 ? 1 : 0);
        }
    }
}
