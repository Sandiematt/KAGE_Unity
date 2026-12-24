using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Kage's own techniques (KageArts.cs, docs/combat-flow.md): pressed as the player presses them, each one comes out, lands every blow it has and
    /// leads where its links say. Nothing a direction did before does anything else now, and no foe of a family has any of it.
    /// </summary>
    public class KageArtsTests
    {
        static readonly string[] Katanas = { "mumei", "kagetsu", "shizuka", "shinsen", "mugen_no_ha" };
        /// <summary>One weapon of every other kind, with the glaive's and the hammer's styles.</summary>
        static readonly string[] Others = { "mizuchi", "nichirin", "onikiri", "iwakudaki", "raiko_no_tachi", "tsubame", "yamigama" };
        static IEnumerable<string> Everything() => Katanas.Append("fists").Concat(Others);

        GameObject _root;
        SimulationMode2D _mode;

        [SetUp]
        public void SetUp() => _mode = Physics2D.simulationMode;

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _mode;
        }

        sealed class Bout
        {
            public FightLoop loop;
            public Fighter kage, foe;
            public readonly List<string> started = new();
            public readonly List<(string move, int window, int combo)> landed = new();
            public readonly List<string> starts = new();

            public void Place(float distance)
            {
                kage.ResetForRound(-distance / 2, 1f);
                foe.ResetForRound(distance / 2, -1f);
                kage.input = new ScriptedInput();
                foe.input = new ScriptedInput();
                kage.BeginFight();
                foe.BeginFight();
                for (int i = 0; i < 20; i++) loop.StepHeadless();       // the dash's cool-down
                foe.health = foe.maxHealth;
                started.Clear();
                starts.Clear();
                landed.Clear();
            }

            /// <summary>Plays a script of presses, "D" a forward dash first, "U" with Up, "F" "B" "L" forward, back and down, and each later press while the move before it runs.</summary>
            public void Play(string script, int most = 260)
            {
                var presses = script.Split(' ');
                int next = 0;
                for (int i = 0; i < most; i++)
                {
                    // the first at once, and each after it while the move before it runs
                    if (next < presses.Length && (next == 0 || (started.Count >= next && kage.move != null && kage.moveFrame >= 3)))
                    {
                        string p = presses[next++];
                        int fwd = p.Contains('F') || p.Contains('D') ? 1 : p.Contains('B') ? -1 : 0, dy = p.Contains('U') ? 1 : p.Contains('L') ? -1 : 0;
                        var input = new ScriptedInput();
                        if (p.Contains('D')) input.Add(1, fwd: 1, dash: true).Add(5, fwd: 1);
                        kage.input = input.Add(1, fwd, dy, p[^1].ToString()).Add(400);
                    }
                    loop.StepHeadless();
                    if (next == presses.Length && i > 20 && kage.state == FState.Idle) break;
                }
            }
        }

        Bout Fight(string weapon, bool sprites = false, string foe = "order_footman")
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("Kage's arts");
            var b = new FightBuilder(_root.transform, 224, manualClock: true);
            b.Context.SpriteFighters = sprites;
            b.AddGround();
            var def = CharacterCatalog.Get(KageCharacter.Id);
            def.weaponId = weapon;
            def.family = WeaponFamilies.FamilyIdOf(weapon);
            var bout = new Bout { kage = b.Spawn(def, 0, new ScriptedInput()), foe = b.Spawn(CharacterCatalog.Get(foe), 1, new ScriptedInput()) };
            b.Build().Begin();
            bout.loop = b.Loop;
            bout.loop.Context.Events.Published += e =>
            {
                if (e.Source != bout.kage) return;
                if (e.Type == CombatEventType.MoveStarted)
                {
                    bout.started.Add(e.MoveId);
                    bout.starts.Add($"{e.MoveId} with it {bout.foe.Pos.x - bout.kage.Pos.x:0.00} m away, {bout.foe.state} at {bout.foe.Pos.y:0.00}");
                }
                if (e.Type == CombatEventType.Hit) bout.landed.Add((e.MoveId, e.Window, bout.kage.comboCount));
            };
            bout.Place(3f);
            return bout;
        }

        // ---------------------------------------------------------------------------------------------- the buttons
        static readonly (string press, string katana, string fists, string other)[] Buttons =
        {
            ("DK", "kage.turningKick", "kage.turningKick", "kage.turningKick"),
            ("UK", "kage.compassHeel", "kage.compassHeel", "kage.compassHeel"),
            ("DP", "kage.quadFist", "kage.quadFist", null),
            ("UP", "kage.risingKnee", "fists.fallingHammer", null),
            ("DS", "kage.swallowRun", null, null),
            ("US", "kage.leapingWheel", "fists.risingPalm", null),
        };

        [TestCaseSource(nameof(Everything))]
        public void EachTechnique_ComesOutOfItsButtons(string weapon)
        {
            var bout = Fight(weapon);
            foreach (var (press, katana, fists, other) in Buttons)
            {
                string want = weapon == "fists" ? fists : Katanas.Contains(weapon) ? katana : other;
                bout.Place(5f);
                bout.Play(press);
                if (want != null) Assert.AreEqual(want, bout.started.FirstOrDefault(), $"{weapon}: {press}");
                else Assert.IsFalse(bout.started.Any(id => id.StartsWith("kage.")), $"{weapon}: {press} is still its own ({string.Join(", ", bout.started)})");
            }
        }

        /// <summary>Every press the family had an answer for keeps it: only Up alone and a press out of the dash are his.</summary>
        [TestCaseSource(nameof(Everything))]
        public void NoOtherPress_DoesAnythingElseThanItDid(string weapon)
        {
            var bout = Fight(weapon);
            var kage = bout.kage;
            var style = weapon == "bokken" ? null : WeaponStyles.Of(weapon);
            var family = new MoveSets().Get(kage.Family.id, style);
            foreach (float distance in new[] { .7f, 3f })
            {
                bout.Place(distance);
                foreach (var b in new[] { Btn.P, Btn.K, Btn.S, Btn.X })
                    foreach (int fwd in new[] { -1, 0, 1 })
                        foreach (int dy in new[] { -1, 0, 1 })
                            foreach (bool air in new[] { false, true })
                            {
                                if (!air && dy > 0 && fwd == 0) continue;
                                Assert.AreEqual(family.Select(b, fwd, dy, air, kage)?.id, kage.moves.Select(b, fwd, dy, air, kage)?.id, $"{weapon}: {b} {fwd} {dy} air {air} at {distance}");
                            }
            }
        }

        [Test]
        public void ADashIntoAFoeInReach_StillThrows()
        {
            var bout = Fight("mumei");
            bout.Place(1.6f);
            bout.kage.input = new ScriptedInput().Add(1, fwd: 1, dash: true).Add(8, fwd: 1).Add(1, fwd: 1, buttons: "P").Add(60);
            for (int i = 0; i < 40; i++) bout.loop.StepHeadless();
            Assert.AreEqual("throw", bout.started.FirstOrDefault());
        }

        // ---------------------------------------------------------------------------------------------- the blows
        /// <summary>Where the foe stands for each press to be met by the whole of it.</summary>
        static readonly (string script, float distance, string[] moves)[] Strings =
        {
            // every weapon
            ("UK K", 1.35f, new[] { "kage.compassHeel", "kage.returningHeel" }),
            ("DK", 2.4f, new[] { "kage.turningKick" }),
            // katana and hands
            ("DP K", 2f, new[] { "kage.quadFist", "kage.turningKick" }),
            ("DP P", 2f, new[] { "kage.quadFist", "kage.bearClaw" }),
            ("K P P", .95f, new[] { "kick1", "kage.hookPunch", "kage.bearClaw" }),
            ("K K P P", .95f, new[] { "kick1", "kick2", "kage.hookPunch", "kage.bearClaw" }),
            // katana
            ("UP", 1.2f, new[] { "kage.risingKnee" }),
            ("P P P K", .8f, new[] { "jab", "cross", "uppercut", "kage.risingKnee" }),
            ("S S K", 1.2f, new[] { "iai", "risingMoon", "kage.risingKnee" }),
            ("K K K P", .8f, new[] { "kick1", "kick2", "axe", "groundPound" }),
            ("UK P S", 1.35f, new[] { "kage.compassHeel", "kage.hookPunch", "kage.deepLunge" }),
            ("DS S", 2.4f, new[] { "kage.swallowRun", "kage.leapingWheel" }),
            ("DS K K", 2.4f, new[] { "kage.swallowRun", "kage.compassHeel", "kage.returningHeel" }),
            ("DP S P", 2f, new[] { "kage.quadFist", "kage.crossCut", "kage.stormWheel" }),
            ("FP S S", 1.1f, new[] { "lunge", "kage.crossCut", "kage.deepLunge" }),
            ("LP S K", .8f, new[] { "crouchPunch", "kage.crossCut", "kage.turningKick" }),
            ("S K S", 1.3f, new[] { "iai", "kage.turningKick", "kage.fallingStar" }),
            ("S P P", 1.3f, new[] { "iai", "crownWheel", "kage.stormWheel" }),
            ("K P S", .95f, new[] { "kick1", "kage.hookPunch", "kage.deepLunge" }),
            ("DK S", 2.4f, new[] { "kage.turningKick", "kage.fallingStar" }),
            ("US", 1.7f, new[] { "kage.leapingWheel" }),
        };

        static IEnumerable<TestCaseData> KatanaStrings() => Strings.Select(s => new TestCaseData("mumei", s.script, s.distance, s.moves).SetName("Katana: " + s.script));
        static IEnumerable<TestCaseData> FistStrings() => Strings.Skip(2).Take(4).Concat(Strings.Take(2)).Select(s => new TestCaseData("fists", s.script, s.distance, s.moves).SetName("Fists: " + s.script));
        static IEnumerable<TestCaseData> OtherStrings() => Others.SelectMany(w => Strings.Take(2).Select(s => new TestCaseData(w, s.script, s.distance, s.moves).SetName(w + ": " + s.script)));

        static readonly HashSet<string> OnAFlooredFoe = new() { "groundPound", "kage.fallingStar" };

        [TestCaseSource(nameof(KatanaStrings))]
        [TestCaseSource(nameof(FistStrings))]
        [TestCaseSource(nameof(OtherStrings))]
        public void AString_IsPressedOut_AndEveryBlowOfItLands(string weapon, string script, float distance, string[] moves)
        {
            var bout = Fight(weapon);
            bout.Place(distance);
            bout.Play(script);
            string said = $"{weapon} {script}: started {string.Join(", ", bout.starts)}; left {bout.foe.Pos.x - bout.kage.Pos.x:0.00} m apart; landed {string.Join(", ", bout.landed.Select(l => l.move + "#" + l.window + " x" + l.combo))}";
            Debug.Log("[Arts] " + said);
            CollectionAssert.AreEqual(moves, bout.started.Take(moves.Length), said);
            foreach (string id in moves)
            {
                var move = bout.kage.moves.All.First(m => m.id == id);
                for (int w = 0; w < move.hits.Count; w++) Assert.IsTrue(bout.landed.Any(l => l.move == id && l.window == w), $"blow {w} of {id}; {said}");
            }
            // one string: nothing in it lets the foe go, but for the blow that finds it on the floor
            if (moves.Length > 1 && !moves.Any(OnAFlooredFoe.Contains))
                Assert.AreEqual(bout.landed.Count, bout.landed.Max(l => l.combo), "the foe got out of it: " + said);
        }

        /// <summary>With the other weapons the side kick ends the kick string they had, and the Weapon button after it goes after the foe.</summary>
        [TestCase("mizuchi", "K K S", "spear.lunge")]
        [TestCase("nichirin", "K K S", "spear.lunge")]
        [TestCase("onikiri", "K K S", "cleaver.charge")]
        [TestCase("iwakudaki", "K K S", "cleaver.charge")]
        [TestCase("raiko_no_tachi", "K K S", "tachi.thrust")]
        [TestCase("tsubame", "K K K S", "twin.dashThrough")]
        [TestCase("yamigama", "K K K S", "chain.lash")]
        public void AnotherWeaponsKicks_EndInTheSideKick_AndItsOwnChase(string weapon, string script, string chase)
        {
            var bout = Fight(weapon);
            bout.Place(.9f);
            bout.Play(script);
            string said = string.Join(", ", bout.starts) + "; landed " + string.Join(", ", bout.landed.Select(l => l.move));
            int presses = script.Split(' ').Length;
            Assert.AreEqual(presses, bout.started.Count, said);
            Assert.AreEqual("kage.turningKick", bout.started[^2], said);
            Assert.AreEqual(chase, bout.started[^1], said);
            Assert.IsTrue(bout.landed.Any(l => l.move == "kage.turningKick"), said);
        }

        // ---------------------------------------------------------------------------------------------- whose they are
        [Test]
        public void NoFoeOfAFamily_HasAnyOfIt_AndHisLinksStayHis()
        {
            var sets = new MoveSets();
            foreach (string family in new[] { "katana", "fists", "twin", "spear", "chain", "cleaver", "tachi" })
            {
                var theirs = sets.Get(family);
                var his = sets.Kage.Get(family);
                Assert.AreNotSame(theirs, his, family);
                Assert.AreEqual(theirs.GetType(), his.GetType(), family);
                CollectionAssert.IsEmpty(theirs.All.Where(m => m.id.StartsWith("kage.")).Select(m => m.id), family);
                CollectionAssert.IsEmpty(theirs.All.SelectMany(m => m.chain.Values).Where(m => m.id.StartsWith("kage.")).Select(m => m.id), family + "'s links");
                CollectionAssert.IsSubsetOf(theirs.All.Select(m => m.id).ToList(), his.All.Select(m => m.id).ToList(), family + ": he keeps every move it has");
                Assert.GreaterOrEqual(his.All.Count(m => m.id.StartsWith("kage.")), 3, family);
                // the frames of what they share are the same
                foreach (var m in theirs.All)
                {
                    var same = his.All.First(x => x.id == m.id);
                    Assert.AreEqual(m.total, same.total, m.id);
                    CollectionAssert.AreEqual(m.hits.Select(h => (h.from, h.to, h.dmg, h.stun)), same.hits.Select(h => (h.from, h.to, h.dmg, h.stun)), m.id);
                    foreach (var (button, next) in m.chain) Assert.AreEqual(next.id, same.chain[button].id, $"{m.id}, {button}");
                }
            }
            Assert.GreaterOrEqual(sets.Kage.Get("katana").All.Count(m => m.id.StartsWith("kage.")), 13);
        }

        [Test]
        public void ALegacyFightersSet_NeverOffersThem()
        {
            foreach (string family in new[] { "katana", "spear" })
                foreach (var m in new MoveSets().Kage.Get(family).All.Where(m => m.id.StartsWith("kage.")))
                    Assert.IsTrue(m.profiledOnly, m.id);
        }

        /// <summary>With the blade broken a link into a cut is the blow of the hands that does its work, and the presses that begin with a cut do nothing.</summary>
        [Test]
        public void WithABrokenSword_TheLinksGoOnInHisHands()
        {
            var bout = Fight("mumei");
            foreach (var (script, moves) in new[]
            {
                ("K P S", new[] { "kick1", "kage.hookPunch", "kage.bearClaw" }), ("FP S", new[] { "lunge", "kage.quadFist" }),
                ("DK S", new[] { "kage.turningKick", "kage.risingKnee" }), ("DP K", new[] { "kage.quadFist", "kage.turningKick" }),
            })
            {
                bout.Place(script[0] == 'D' ? 3f : 1.4f);
                bout.kage.BreakSword();
                bout.Play(script);
                CollectionAssert.AreEqual(moves, bout.started.Take(moves.Length), script + ": " + string.Join(", ", bout.started));
            }
            bout.Place(3f);
            bout.kage.BreakSword();
            bout.Play("US", 40);
            CollectionAssert.IsEmpty(bout.started);
        }

        /// <summary>No link starts the move it comes from, and no string is one button from its first blow to its strongest.</summary>
        [Test]
        public void TheStrings_AreWorthMixing()
        {
            foreach (string family in new[] { "katana", "spear", "cleaver", "tachi", "twin", "chain" })
                foreach (var m in new MoveSets().Kage.Get(family).All.Where(m => m.id.StartsWith("kage.")))
                {
                    Assert.IsFalse(m.chain.ContainsValue(m), m.id);
                    if (m.chain.Count > 0) Assert.Less(m.cancelFrom, m.total, m.id + " has links and a frame they open on");
                    Assert.Greater(m.cancelFrom, m.hits.Max(h => h.to), m.id + " is over before the next one starts");
                }
        }

        /// <summary>The power of each is paid for: what it costs him to miss, in frames after the last blow, grows with what it does.</summary>
        [Test]
        public void ABiggerBlow_LeavesHimOpenLonger()
        {
            var arts = new MoveSets().Kage.Get("katana").All.Where(m => m.id.StartsWith("kage.")).ToList();
            foreach (var m in arts)
            {
                int damage = m.hits.Sum(h => h.dmg), open = m.total - m.hits.Max(h => h.to);
                Assert.GreaterOrEqual(open, damage + 6, $"{m.id}: {damage} damage, {open} frames open");
            }
        }

        // ---------------------------------------------------------------------------------------------- where they are taught
        [Test]
        public void TheMoveList_NamesEveryOne_AndTheGuideTheirButtons()
        {
            var arts = new MoveSets().Kage.Get("katana").All.Where(m => m.id.StartsWith("kage.")).ToList();
            foreach (var m in arts) StringAssert.Contains(m.display, Hud.MoveListText, m.id);
            var columns = ControlsOverlay.TechniqueRows();
            foreach (string name in columns.SelectMany(c => c).Select(r => r[0])) Assert.IsTrue(arts.Any(m => m.display == name), name + " is a technique of his");
            string Row(string name) => columns.SelectMany(c => c).First(r => r[0] == name)[1];
            StringAssert.Contains(KeyBindings.ShortLabel(GameAction.Kick, InputDeviceKind.Keyboard), Row("Compass Heel"));
            StringAssert.Contains(ControlsOverlay.Buttons(GameAction.Kick), Row("Turning Side Kick"));
            StringAssert.Contains(KeyBindings.ShortLabel(GameAction.Weapon, InputDeviceKind.Keyboard), Row("Swallow Run"));
        }

        // ---------------------------------------------------------------------------------------------- numbers for the drawings
        [Test, Explicit("Writes Logs/kage-arts.csv: where each technique's hit point is on every live frame, and his root, for the drawing table to be fitted to.")]
        public void Report()
        {
            var csv = new StringBuilder("weapon,move,frame,window,x,y,root,height,total\n");
            foreach (string weapon in new[] { "mumei", "mizuchi", "onikiri" })
            {
                var bout = Fight(weapon);
                foreach (var move in bout.kage.moves.All.Where(m => m.id.StartsWith("kage.")))
                {
                    bout.Place(12f);
                    float from = bout.kage.Pos.x;
                    bout.kage.StartMove(move);
                    for (int i = 0; i < move.total + 10; i++)
                    {
                        bout.loop.StepHeadless();
                        if (bout.kage.move != move) break;
                        int f = bout.kage.moveFrame, w = move.hits.FindIndex(h => f >= h.from && f <= h.to);
                        Vector2 at = w < 0 ? Vector2.zero : SpriteFighterTests.Tip(bout.kage, move.hits[w]) - new Vector2(bout.kage.Pos.x, 0f);
                        csv.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3},{4:0.000},{5:0.000},{6:0.000},{7:0.000},{8}", weapon, move.id, f, w, at.x, at.y,
                            bout.kage.Pos.x - from, bout.kage.Pos.y, move.total));
                    }
                }
            }
            File.WriteAllText(Path.Combine(Application.dataPath, "..", "Logs", "kage-arts.csv"), csv.ToString());
        }
    }
}
