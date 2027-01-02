using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// Takashi's last phase, the verdict and his rage art, in pictures (Screenshots/review/act3-takashi), and before them the cases that are easier played than read: each is told who does what, and what came
    /// of it is written to Logs/takashi-phases.txt. Nothing is asserted.
    /// <code>py Tools/kage_unity.py phases -executeMethod Kage.Tests.TakashiPhasesReview.Render -quit [-only rage-echoes,verdict] [-cases 0]</code>
    /// </summary>
    public static class TakashiPhasesReview
    {
        /// <summary>-out writes them somewhere else, to lie beside older ones.</summary>
        static string Dir { get { var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-out"); return i >= 0 && i + 1 < a.Length ? a[i + 1] : "Screenshots/review/act3-takashi"; } }
        const int W = 640, H = 360;

        static ActTwoGalleryStage S;
        static Fighter T => S.Foe;
        static Fighter K => S.Hero;
        static readonly StringBuilder Said = new();
        static KageGalleryHud _hud;

        static string One(string name, string none)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1].Trim() : none;
        }

        public static void Render()
        {
            Directory.CreateDirectory(Dir);
            var only = One("-only", "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            void Heard(string text, string stack, LogType type)
            {
                if (type is LogType.Exception or LogType.Error) Said.AppendLine("FAULT " + text.Split('\n')[0] + " @ " + (stack ?? "").Split('\n').FirstOrDefault(l => l.Contains("Kage")));
            }
            Application.logMessageReceived += Heard;
            using (S = new ActTwoGalleryStage("act3.boss"))
            {
                S.Enter(Takashi.Id);
                Say($"sprites: {T.Sprites != null}, his health {T.maxHealth:0}, Kage's {K.maxHealth:0}");
                if (One("-cases", "1") == "1") Cases();
                S.Effects = true;
                using (_hud = new KageGalleryHud(S.Fight, () => K, () => T, S.Shoot, S.Rig.cam, W, H))
                {
                    S.Fight.Hud = _hud.Hud;
                    foreach (var (name, take) in Strips())
                        if (only.Length == 0 || only.Contains(name))
                        {
                            try { take(); }
                            catch (Exception e) { Say($"{name} BROKE {e}"); }
                        }
                }
                foreach (var note in ActTwoGalleryStage.Notes) Say("note: " + note);
            }
            Application.logMessageReceived -= Heard;
            File.WriteAllText("Logs/takashi-phases.txt", Said.ToString());
        }

        static void Say(string line) => Said.AppendLine(line);

        // ================================================================ the cases
        static string State(Fighter f) => $"{f.state}{(f.move != null ? " " + f.move.id.Replace("takashi.", "") + "@" + f.moveFrame : "")}";
        static TakashiVoid Void => TakashiVoid.Of(T);

        /// <summary>Everybody where the case begins, with nothing left of the one before.</summary>
        static void Begin(float apart, int phase, float his = 1f, float kages = 1f, bool heal = false)
        {
            S.Heal = true;
            Enters(apart, phase);
            S.Heal = heal;
            (T.health, K.health) = (T.maxHealth * his, K.maxHealth * kages);
            if (Void == null) Say("  no watcher");
        }

        /// <summary>A round begins as in the game, with its first phase, and then he is put into the one that is asked for.</summary>
        static void Enters(float apart, int phase)
        {
            S.Place(apart);
            for (int i = 0; i < 3; i++) S.Step();
            if (phase > 0) T.Phases.JumpTo(phase);
            for (int i = 0; i < 4; i++) S.Step();
        }

        static ScriptedInput Does(int after, string buttons = "", int fwd = 0, int dy = 0, bool dash = false, int hold = 600) => new ScriptedInput().Add(Mathf.Max(1, after)).Add(hold, fwd, dy, buttons, dash: dash);

        static void Case(string name, int frames, Func<bool> until = null, Action each = null)
        {
            var heard = new List<string>();
            void Hears(CombatEvent e)
            {
                if (e.Type is CombatEventType.Hit or CombatEventType.Blocked or CombatEventType.Parried or CombatEventType.PerfectDodged or CombatEventType.KnockedOut or CombatEventType.GuardBroken or CombatEventType.Countered)
                    heard.Add($"{e.Type}:{(e.MoveId ?? "").Replace("takashi.", "")}{(e.Damage > 0f ? $"({e.Damage:0})" : "")}@{T.moveFrame}");
            }
            S.Fight.Events.Published += Hears;
            int i = 0;
            try { for (; i < frames && !(until?.Invoke() ?? false); i++) { each?.Invoke(); S.Step(); } }
            finally { S.Fight.Events.Published -= Hears; }
            var clock = S.Fight.Clock;
            Say($"{name}: {i} frames; {string.Join(" ", heard)}\n    he {State(T)} {T.health / T.maxHealth:0.00}, Kage {State(K)} {K.health / K.maxHealth:0.00}{(K.GuardBroken ? " broken" : "")}, apart {K.Pos.x - T.Pos.x:0.00}, up {K.Pos.y:0.00}, posture {K.Posture:0} of {K.PostureMax:0}; world {clock.WorldScale:0.0}, lines {Void?.Hanging}, camera {(S.Rig.useOverride ? "held" : "free")}");
        }

        static MoveDef M(string id) => AbilityCatalog.Get(id)?.move;

        static void Cases()
        {
            S.Effects = false;
            foreach (string id in new[] { TakashiAbilities.SolarCuts, TakashiAbilities.InfiniteCuts, TakashiAbilities.FracturedHorizon, TakashiAbilities.FlashStep, TakashiAbilities.SolarCleave, TakashiAbilities.Sunfall, TakashiAbilities.VoidHeel,
                TakashiAbilities.KneelingSun, TakashiAbilities.Palm, TakashiAbilities.RisingSun, TakashiAbilities.LastClick, TakashiAbilities.SwordRush })
            {
                float apart = id is TakashiAbilities.VoidHeel or TakashiAbilities.Palm ? 1.1f : id is TakashiAbilities.Sunfall ? 4.2f : id is TakashiAbilities.InfiniteCuts or TakashiAbilities.FracturedHorizon or TakashiAbilities.SwordRush ? 3.6f : 2.0f;
                Begin(apart, 3);
                T.StartMove(M(id));
                Case("stands, " + id, 220, () => !T.IsAttacking && Void.Hanging == 0);
                Begin(apart, 3);
                K.input = Does(1, "G", dy: id == TakashiAbilities.FracturedHorizon ? -1 : 0);
                T.StartMove(M(id));
                Case("guards, " + id, 220, () => !T.IsAttacking && Void.Hanging == 0);
            }
            Begin(3.6f, 3);
            K.input = Does(22, fwd: -1);
            T.StartMove(M(TakashiAbilities.InfiniteCuts));
            Case("walks back out of the lines", 160, () => !T.IsAttacking);
            Begin(3.6f, 3);
            K.input = new ScriptedInput().Add(30).Add(30, fwd: -1, dash: true).Add(600);
            T.StartMove(M(TakashiAbilities.InfiniteCuts));
            Case("dashes back out of them, ten frames after they are there", 160, () => !T.IsAttacking);
            Begin(3.6f, 3);
            K.input = Does(40, dy: 1, hold: 2);
            T.StartMove(M(TakashiAbilities.FracturedHorizon));
            Case("jumps the break", 160, () => !T.IsAttacking);
            Begin(3.6f, 3);
            T.StartMove(M(TakashiAbilities.InfiniteCuts));
            Case("the lines hang", 60, () => T.moveFrame >= 40);
            T.Stagger(30);
            Case("he is stopped while they hang", 30);
            Begin(2.2f, 3);
            K.Warp(new Vector2(K.StageRight, K.Pos.y));
            T.Warp(new Vector2(K.StageRight - 2.2f, T.Pos.y), K.StageRight);
            T.StartMove(M(TakashiAbilities.FlashStep));
            Case("steps with Kage at the wall", 130, () => !T.IsAttacking);

            // ---- the entry
            Begin(1.0f, 2);
            T.health = T.maxHealth * .32f;
            Case("the entry, Kage near", 200, () => T.Phases.Index == 3 && T.Phases.InStance && !T.IsAttacking && S.Fight.Clock.Frame > 0 && T.ForcedMove == null);

            // ---- the verdict
            void Verdict(string name, IInputSource kage, Action each = null, float apart = 3f, int frames = 430, Action first = null)
            {
                Begin(apart, 3, .155f);
                K.input = kage ?? new ScriptedInput();
                first?.Invoke();
                Case(name, frames, () => K.state == FState.KO || S.Fight.Clock.Frame > 0 && Void.SinceVerdict > 1 && Void.SinceVerdict < 9999 && !TakashiAbilities.InBroken(T), each);
            }
            Verdict("verdict, Kage stands", null);
            Verdict("verdict, Kage guards it all", Does(1, "G", hold: 2000));
            void Presses(Func<MoveDef, int, bool> when)
            {
                if (T.move != null && when(T.move, T.moveFrame)) K.input = new ScriptedInput().Add(5, buttons: "G").Add(2000);
            }
            Verdict("verdict, all five parried", null, () => Presses((m, t) => m == TakashiAbilities.JudgmentsMove && TakashiAbilities.Judgments.Contains(t + 2)));
            Verdict("verdict, the draw parried", Does(1, "", hold: 1), () =>
            {
                if (T.move == TakashiAbilities.JudgmentsMove) K.health = K.maxHealth;
                Presses((m, t) => m == TakashiAbilities.ErasureMove && t == 36);
            });
            Verdict("verdict, the draw dodged to the last frame", null, () =>
            {
                if (T.move == TakashiAbilities.JudgmentsMove) K.health = K.maxHealth;
                if (T.move == TakashiAbilities.ErasureMove && T.moveFrame == 36) K.input = new ScriptedInput().Add(20, fwd: -1, dash: true).Add(2000);
            });
            Verdict("verdict, Kage jumps the draw", null, () =>
            {
                if (T.move == TakashiAbilities.JudgmentsMove) K.health = K.maxHealth;
                if (T.move == TakashiAbilities.ErasureMove && T.moveFrame == 26) K.input = new ScriptedInput().Add(2, dy: 1).Add(2000);
            });
            Verdict("verdict, Kage has a full bar and asks for his art", Does(1, "R", hold: 2), () => { K.meter = 100f; if (S.Fight.Clock.Frame % 20 == 0) K.input = new ScriptedInput().Add(3, buttons: "R").Add(2000); });
            Say($"    his bar after it {K.meter:0}");
            // broken, and Kage strikes him on his knee
            Begin(2.0f, 3, .155f);
            K.input = new ScriptedInput();
            Case("verdict, broken, then struck on his knee", 520, () => Void.SinceVerdict > 160 && Void.SinceVerdict < 9999, () =>
            {
                if (T.move == TakashiAbilities.JudgmentsMove) K.health = K.maxHealth;
                Presses((m, t) => m == TakashiAbilities.ErasureMove && t == 36);
                if (TakashiAbilities.InBroken(T) && T.moveFrame == 16) { K.Warp(new Vector2(T.Pos.x + T.facing * 1.2f, K.Pos.y), T.Pos.x); K.input = new ScriptedInput().Add(14, buttons: "P").Add(14, buttons: "P").Add(20, buttons: "P").Add(30, buttons: "K").Add(2000); }
            });
            // the ring of a Kage who does nothing
            Begin(6f, 3, .5f, heal: true);
            Case("the Silence Ring", 1700, () => TakashiAbilities.InVerdict(T), () => T.health = T.maxHealth * .25f);
            // his health falls to where it is forced, right after another: it is put off, and comes when 20 seconds are over
            Begin(4f, 3, .25f);
            T.QueueForcedMove(TakashiAbilities.VerdictMove);
            Case("a verdict at a quarter", 500, () => Void.SinceVerdict > 1 && Void.SinceVerdict < 9999, () => { if (T.move == TakashiAbilities.JudgmentsMove) K.health = K.maxHealth; Presses((m, t) => m == TakashiAbilities.ErasureMove && t == 36); });
            T.health = T.maxHealth * .155f;
            Case("    and he is at 16 per cent at once", 200, () => T.move != null && T.move.id == TakashiAbilities.FlashStep);
            int from = S.Fight.Clock.Frame;
            Case("    which comes", 1500, () => TakashiAbilities.InVerdict(T) && T.moveFrame > 5, () => K.health = K.maxHealth);
            Say($"    after {S.Fight.Clock.Frame - from} frames");

            // ---- the rage art
            void Art(string name, int phase, Action<int> each, float kages = 1f, float apart = 2.8f, int frames = 420, IInputSource kage = null)
            {
                Begin(apart, phase, phase == 1 ? .73f : .25f, kages);
                K.input = kage ?? new ScriptedInput();
                T.StartMove(TakashiAbilities.RageCatchMove);
                int n = 0;
                Case(name, frames, () => K.state == FState.KO && T.Art == null || n > 4 && !T.IsAttacking && T.Art == null, () => { n++; each?.Invoke(n); });
            }
            Art("rage art, caught standing", 1, null);
            Art("rage art, caught in his guard, phase III", 3, null, kage: Does(1, "G", hold: 2000));
            Art("rage art, parried", 1, _ => { if (T.move == TakashiAbilities.RageCatchMove && T.moveFrame == 22) K.input = new ScriptedInput().Add(8, buttons: "G").Add(2000); });
            Art("rage art, jumped", 1, _ => { if (T.move == TakashiAbilities.RageCatchMove && T.moveFrame == 15) K.input = new ScriptedInput().Add(24, dy: 1).Add(2000); });
            Art("rage art, Kage nearly beaten", 1, null, .12f);
            Art("rage art, Kage at the wall", 1, n => { if (n == 1) { K.Warp(new Vector2(K.StageRight, K.Pos.y)); T.Warp(new Vector2(K.StageRight - 2.8f, T.Pos.y), K.StageRight); } });
            Art("rage art, a new round in the middle", 1, n => { if (T.Art != null && n == 150) { K.ResetForRound(-2f, 1f); T.ResetForRound(2f, -1f); K.BeginFight(); T.BeginFight(); } });
            Art("rage art, he falls in the middle", 1, n => { if (T.Art != null && n == 150) { T.health = 0f; typeof(Fighter).GetMethod("KnockOut", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(T, new object[] { new HitInfo { attacker = K, kb = Vector2.right, w = new HitWindow() } }); } });
            Begin(3f, 1, .73f);
            S.Heal = true;
        }

        // ================================================================ the strips
        static IEnumerable<(string, Action)> Strips()
        {
            yield return ("domain-cuts", () => Strip("domain-cuts", 4, () => { Stage(3.4f, 3); T.StartMove(M(TakashiAbilities.InfiniteCuts)); },
                At(TakashiAbilities.InfiniteCuts, 28, 40, 49, 51, 57, 63), Then(() => { Stage(2.5f, 3); T.StartMove(M(TakashiAbilities.SolarCuts)); }), At(TakashiAbilities.SolarCuts, 19, 38, 52, 61, 74, 86)));
            yield return ("domain-rush", () => Strip("domain-rush", 4, () => { Stage(3.6f, 3); T.StartMove(M(TakashiAbilities.SwordRush)); }, At(TakashiAbilities.SwordRush, 10, 24, 40, 50, 62, 74, 77, 79, 86, 98, 112, 128, 142, 157, 161, 166)));
            yield return ("domain-rush-parried", () => Strip("domain-rush-parried", 4, () =>
            {
                Stage(4.4f, 3);
                var taps = new ScriptedInput().Add(1);
                int at = 1;
                for (int i = 0; i < 5; i++) { int press = TakashiAbilities.RushFirst + i * TakashiAbilities.RushEvery - 3; taps.Add(Mathf.Max(1, press - at)).Add(3, buttons: "G"); at = press + 3; }
                K.input = taps.Add(2000);
                T.StartMove(M(TakashiAbilities.SwordRush));
            }, At(TakashiAbilities.SwordRush, 76, 80, 82, 92, 95, 106, 120, 134)));
            yield return ("domain-stomp", () => Strip("domain-stomp", 4, () => { Stage(3.6f, 3); T.StartMove(M(TakashiAbilities.FracturedHorizon)); },
                At(TakashiAbilities.FracturedHorizon, 18, 32, 44, 53, 56, 62), Then(() => { Stage(2.6f, 3); T.StartMove(M(TakashiAbilities.KneelingSun)); }), At(TakashiAbilities.KneelingSun, 24, 37, 41, 46),
                Then(() => { Stage(3.0f, 3); T.StartMove(M(TakashiAbilities.FlashStep)); }), At(TakashiAbilities.FlashStep, 25, 32)));
            yield return ("domain-entry", () => Strip("domain-entry", 4, () => { Stage(1.6f, 3, open: false); T.StartMove(TakashiAbilities.ExpansionMove); }, At(TakashiAbilities.DomainExpansion, 20, 46, 70, 80, 84, 96, 118, 142)));
            yield return ("verdict", () => Strip("verdict", 4, () => { Stage(3.2f, 3); T.StartMove(TakashiAbilities.VerdictMove); S.Heal = true; },
                At(TakashiAbilities.Verdict, 30, 60, 90), At(TakashiAbilities.VerdictCuts, 34, 42, 58, 75, 86, 88, 99, 101), At(TakashiAbilities.Erasure, 12, 24, 37, 41, 46)));
            yield return ("verdict-broken", () => Strip("verdict-broken", 4, () => { Stage(3.2f, 3); T.StartMove(TakashiAbilities.VerdictMove); S.Heal = true; },
                At(TakashiAbilities.Erasure, 37), At(TakashiAbilities.VerdictBroken, 1, 3, 7, 14, 24, 50, 100)));
            yield return ("rage-catch", () => Strip("rage-catch", 4, () => { Stage(3.0f, 1); T.StartMove(TakashiAbilities.RageCatchMove); }, At(TakashiAbilities.RageCatch, 4, 11, 19, 24, 28), Art(5, 17, 31)));
            yield return ("rage-echoes", () => Strip("rage-echoes", 4, () => { Stage(2.4f, 1); T.StartMove(TakashiAbilities.RageCatchMove); }, Art(55, 67, 99, 101, 114, 128, 141, 153, 163, 167, 180, 205)));
            yield return Reel("fight-hands", 0, (TakashiAbilities.Flurry, 1.2f), (TakashiAbilities.Collarbone, .9f), (TakashiAbilities.GateKicker, 1.4f), (TakashiAbilities.Whirlwind, 2.4f), (TakashiAbilities.Crescent, 1.2f), (TakashiAbilities.Grip, 1.1f));
            yield return Reel("fight-hands-two", 0, (TakashiAbilities.Clinch, .9f), (TakashiAbilities.Headbutt, 1.0f), (TakashiAbilities.Reaping, 1.1f), (TakashiAbilities.FlyingKnee, 2.6f), (TakashiAbilities.BackFlip, 1.0f), (TakashiAbilities.Shoulder, 1.6f));
            yield return Reel("fight-sword", 1, (TakashiAbilities.Unsheathe, 1.8f), (TakashiAbilities.MasterCut, 2.2f), (TakashiAbilities.IaiFlash, 3.6f), (TakashiAbilities.Zanshin, 2.0f), (TakashiAbilities.EclipseCleave, 2.6f), (TakashiAbilities.KickDraw, 1.4f));
            yield return Reel("fight-sword-two", 1, (TakashiAbilities.ElbowTurn, 1.0f), (TakashiAbilities.ReapAndFall, 1.1f), (TakashiAbilities.WhirlwindFall, 2.6f), (TakashiAbilities.LowCut, 2.8f), (TakashiAbilities.LungeThrust, 2.9f), (TakashiAbilities.LeapExecution, 3.8f));
            yield return Reel("fight-domain", 3, (TakashiAbilities.SolarCuts, 2.2f), (TakashiAbilities.SolarCleave, 2.6f), (TakashiAbilities.Sunfall, 4.0f), (TakashiAbilities.VoidHeel, 1.1f), (TakashiAbilities.LastClick, 2.0f), (TakashiAbilities.Palm, 1.0f));
            yield return ("rage-pillar", () => Strip("rage-pillar", 4, () => { Stage(2.4f, 3); T.StartMove(TakashiAbilities.RageCatchMove); }, Art(190, 226, 262, 266, 267, 270, 276, 284, 292, 299)));
        }

        /// <summary>Moves of one phase as they are in the fight, a row each: wound up, the first blow, the last one, and after it. For one without blows, four moments of it.</summary>
        static (string, Action) Reel(string name, int phase, params (string id, float apart)[] moves) => (name, () =>
        {
            var moments = new List<IEnumerable<Func<string>>>();
            foreach (var (id, apart) in moves)
            {
                var m = M(id) ?? (id == TakashiAbilities.Unsheathe ? TakashiAbilities.UnsheatheMove : id == TakashiAbilities.Awakening ? TakashiAbilities.AwakeningMove : null);
                if (m == null) { Say($"{name}: no {id}"); continue; }
                moments.Add(Then(() => { Stage(apart, phase); T.StartMove(m); }));
                int first = m.hits.Count > 0 ? m.hits[0].from : m.isThrow ? m.grabFrame : m.total / 4, last = m.hits.Count > 0 ? m.hits[^1].from : m.isThrow ? (m.grabTo + m.releaseFrame) / 2 : m.total / 2;
                moments.Add(At(id, Mathf.Max(2, first - 5), first + 1, m.hits.Count == 1 ? last + 4 : last + 1, m.hits.Count > 0 ? m.hits[^1].to + 7 : m.isThrow ? m.releaseFrame + 4 : m.total * 3 / 4));
            }
            Strip(name, 4, () => { }, moments.ToArray());
        });

        /// <summary>He and Kage in place, with the place they fight in round them.</summary>
        static void Stage(float apart, int phase, bool open = true)
        {
            TakashiDomain.Close(T, true);
            S.Heal = true;
            for (int i = 0; i < 240; i++) _hud.Tick();          // what the strip before has left on the screen
            Enters(apart, phase);
            TakashiDomain.Close(T, true);
            if (open && phase == 3)
            {
                TakashiDomain.Open(T, true);
                for (int i = 0; i < 30; i++) S.Step();
            }
        }

        static IEnumerable<Func<string>> At(string id, params int[] frames)
        {
            foreach (int frame in frames) yield return () => T.move != null && T.move.id == id && T.moveFrame >= frame ? $"{id.Replace("takashi.", "")} {T.moveFrame}" : null;
        }

        static IEnumerable<Func<string>> Art(params int[] frames)
        {
            var clock = typeof(RageArt).GetProperty("F", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            foreach (int frame in frames) yield return () => T.Art != null && (int)clock.GetValue(T.Art) is var f && f >= frame ? $"art {f}" : null;
        }

        static IEnumerable<Func<string>> Then(Action act) { yield return () => { act(); return ""; }; }

        /// <summary>Goes on until each moment has come, and takes it. Blows that should break the verdict are parried here.</summary>
        static void Strip(string name, int columns, Action begin, params IEnumerable<Func<string>>[] moments)
        {
            begin();
            var tiles = new List<Texture2D>();
            var said = new List<string>();
            foreach (var moment in moments.SelectMany(m => m))
            {
                string now = null;
                for (int i = 0; i < 620 && (now = moment()) == null; i++)
                {
                    if (name == "verdict-broken" && T.move == TakashiAbilities.ErasureMove && T.moveFrame == 36) K.input = new ScriptedInput().Add(8, buttons: "G").Add(3000);
                    S.Step();
                    _hud.Tick();
                }
                if (now == "") continue;
                said.Add(now ?? "never came");
                S.Game();
                S.Rig.Snap();
                tiles.Add(_hud.Over(S.Shoot(W, H)));
            }
            int rows = (tiles.Count + columns - 1) / columns;
            var sheet = new Texture2D(columns * W, rows * H, TextureFormat.RGB24, false);
            for (int i = 0; i < tiles.Count; i++)
            {
                sheet.SetPixels32(i % columns * W, (rows - 1 - i / columns) * H, W, H, tiles[i].GetPixels32());
                Object.DestroyImmediate(tiles[i]);
            }
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(Dir, name + ".png"), sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
            Say($"{name}: {string.Join(", ", said)}");
        }
    }
}
