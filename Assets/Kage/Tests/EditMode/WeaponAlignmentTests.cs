using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Kage.CombatLab;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Measures every blow of every weapon against its drawing (docs/combat-nine-sols.md). The hidden skeleton decides a hit (ADR-0015), so the
    /// move's data has to say what the clip shows. Each move is played once with nobody in reach, and five things are read off it:
    /// <list type="bullet">
    /// <item><b>Pace</b>: how fast the picture runs in the windup, the blow and the recovery, against the speed it was drawn at (4 frames an exposure).</item>
    /// <item><b>Reach</b> and <b>height</b>: the hit point against the drawn weapon, each where it reaches furthest, before the picture slides.</item>
    /// <item><b>Apart</b>: metres between the hit point and the drawn weapon on each live frame, slide included: the average, and the worst. It is
    /// what "the blow lands when and where it is drawn" means, so it is the number the moves are held to.</item>
    /// <item><b>Travel</b>: root motion by the first live frame against the drawing's own step.</item>
    /// <item><b>Cancel</b>: the frame the next move may start against the clip's cancel exposure.</item>
    /// </list>
    /// The table goes to Logs/alignment/&lt;who&gt;.md and every frame to the .csv beside it. Runs of two versions compare line by line.
    /// </summary>
    public class WeaponAlignmentTests
    {
        /// <summary>The weapons whose moves this check holds to their drawings. The others are measured and reported only.</summary>
        static readonly string[] Held = { "iwakudaki", "onikiri", "mizuchi", "nichirin", "tsubame", "raiko_no_tachi", "fists" };
        static readonly string[] Measured = { "mumei", "shizuka", "yamigama" };
        static readonly string[] Foes =
        {
            OrderFootman.Id, OrderRunner.Id, OrderShieldbearer.Id, OrderChainthrower.Id, OrderIronclad.Id, HollowShade.Id, HollowFlicker.Id, HollowHusk.Id,
        };

        GameObject _root;
        SimulationMode2D _mode;

        [SetUp] public void SetUp() => _mode = Physics2D.simulationMode;

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _mode;
        }

        internal sealed class Row
        {
            public string id, clip;
            public int from, to, total, cancel, clipCancel;
            public float wind, live, rest, reach, height, apart, worst, moved, travel, cancelAt;
            public bool air, hits;
        }

        /// <summary>Average metres apart over a blow's live frames, and the worst single frame.</summary>
        const float MaxApart = .15f, MaxWorst = .35f;
        /// <summary>Metres of root motion more or less than the drawn step. A lunge may carry him further: the foe is the thing it closes on.</summary>
        const float MaxSlip = .36f;
        const int MaxCancel = 4;
        /// <summary>How fast the picture may run against the speed it was drawn at. A light weapon plays quick, a heavy one near its own speed.</summary>
        static readonly Vector2 Windup = new(.7f, 1.7f), Blow = new(.9f, 1.7f), Recovery = new(.55f, 1.75f);

        [TestCaseSource(nameof(Held))]
        public void EveryBlow_KeepsToItsDrawing(string weapon)
        {
            var wrong = new List<string>();
            var needed = new HashSet<string>();
            foreach (var r in Measure(weapon, Kage(weapon)))
            {
                if (!Own(weapon, r)) continue;
                void Check(bool fine, string what)
                {
                    if (fine) return;
                    if (Allowed.ContainsKey(r.id)) needed.Add(r.id);
                    else wrong.Add($"{r.id} on {r.clip}: {what}");
                }
                bool held = r.air && r.to - r.from > 14;           // a dive or a flying kick holds its picture until he lands
                Check(r.apart <= MaxApart, $"the blow is {r.apart:0.00} m from the drawn weapon on average");
                Check(r.worst <= MaxWorst, $"the blow is {r.worst:0.00} m from the drawn weapon on its worst frame");
                Check(In(r.wind, held ? new Vector2(Windup.x, 2.1f) : Windup), $"the windup plays at x{r.wind:0.00}");
                if (!held) Check(In(r.live, Blow), $"the blow plays at x{r.live:0.00}");
                if (r.air) continue;
                Check(In(r.rest, Recovery), $"the recovery plays at x{r.rest:0.00}");
                Check(Mathf.Abs(r.moved - r.travel) <= MaxSlip, $"he has moved {r.moved:0.00} m as it lands, and the drawing {r.travel:0.00} m");
                if (r.cancel < 900) Check(Mathf.Abs(r.cancel - r.cancelAt) <= MaxCancel, $"it cancels on frame {r.cancel}, and the drawing on {r.cancelAt:0}");
            }
            CollectionAssert.IsEmpty(wrong, string.Join("\n", wrong));
            foreach (var (id, _) in Allowed)
                if (Own(weapon, id)) Assert.IsTrue(needed.Contains(id), id + " keeps to its drawing now: drop its exception");
        }

        static bool In(float v, Vector2 band) => v >= band.x && v <= band.y;

        /// <summary>Blows that may differ, each with its reason.</summary>
        static readonly Dictionary<string, string> Allowed = new()
        {
            ["twin.kick1"] = OverHisHead, ["twin.backKick"] = OverHisHead, ["tachi.heelDrop"] = OverHisHead,
            ["nichirin.fall"] = "the drawing leaps 2.4 m; he covers half, or the blow would cross most of a screen",
            ["nichirin.rise"] = "the point turns 80 degrees in eight frames, and the glaive plays 3 % fast: the pose and the picture can be a frame apart",
            ["tachi.sweep"] = "its source runs 2.9 m before the cut; he takes the last 1.2 m of it",
            ["iwakudaki.tremorDrag"] = "three hauls carry him two metres along the deck, and the strip is drawn on its spot (docs/legendary-arts.md); the blow itself lies on the drawing",
            ["iwakudaki.meteorVault"] = "he flies 2.6 m over the planted head, by the drawing's own path (HammerMoves.VaultPath), and the strip stays on its spot",
            ["fists.lowHook"] = "a low blow borrows the palm strike's drawing, whose hand is at the waist",
        };
        const string OverHisHead = "the high kick is drawn higher than the skeleton's leg reaches; the blow stays at head height, where it lands";

        /// <summary>
        /// The moves a weapon is held to. A style's set also plays its family's moves on other drawings (the hammer the cleaver's, the glaive the
        /// spear's), and the family's own weapon answers for those. The fists' jabs and kicks are the katana's, by reference.
        /// </summary>
        static bool Own(string weapon, Row r) => Own(weapon, r.id);
        static bool Own(string weapon, string id) => id.StartsWith(weapon switch
        {
            "onikiri" => "cleaver.", "mizuchi" => "spear.", "tsubame" => "twin.", "raiko_no_tachi" => "tachi.", _ => weapon + ".",
        });

        [TestCaseSource(nameof(Measured))]
        public void OtherWeapons_AreMeasured(string weapon) => Measure(weapon, Kage(weapon));

        [TestCaseSource(nameof(Foes))]
        public void RoadFoes_AreMeasured(string foe) => Measure(foe, CharacterCatalog.Get(foe));

        static CharacterDef Kage(string weapon)
        {
            var def = CharacterCatalog.Get(KageCharacter.Id);
            def.weaponId = weapon;
            def.family = WeaponFamilies.FamilyIdOf(weapon);
            return def;
        }

        List<Row> Measure(string name, CharacterDef def)
        {
            _root = new GameObject("Alignment");
            var b = new FightBuilder(_root.transform, 189, manualClock: true);
            b.Context.SpriteFighters = true;
            b.AddGround();
            var f = b.Spawn(def, 0, new ScriptedInput());
            var other = b.Spawn(CharacterCatalog.Get(OrderFootman.Id), 1, new ScriptedInput());
            b.Build().Begin();
            other.ResetForRound(6f, -1f);                         // out of reach of the longest leap
            if (f.Sprites == null) Assert.Ignore(name + " has no sprite set");

            var rows = new List<Row>();
            var csv = new StringBuilder("move,clip,frame,exposure,strike,window,x,y,travel,slide,ax,ay,bx,by,hx,hy,tx,ty,cx,cy,ox,oy,qx,qy\n");
            foreach (var move in SpriteFighterTests.MovesOf(f).Where(m => m.hits.Count > 0).OrderBy(m => m.id, System.StringComparer.Ordinal))
                if (Play(b.Loop, f, move, csv) is Row row) rows.Add(row);

            var table = new StringBuilder($"# {name}\n\n| move | clip | live | total | pace windup/live/recovery | reach gap | height gap | apart mean/worst | moved/drawn | cancel (drawn) |\n|---|---|---|---|---|---|---|---|---|---|\n");
            foreach (var r in rows)
                table.Append($"| {r.id} | {r.clip} | {r.from}-{r.to} | {r.total} | {r.wind:0.00}/{r.live:0.00}/{r.rest:0.00} | {r.reach:+0.00;-0.00} | {r.height:+0.00;-0.00} | {r.apart:0.00}/{r.worst:0.00} | {r.moved:0.00}/{r.travel:0.00} | {(r.cancel < 900 ? r.cancel.ToString() : "-")} ({r.cancelAt:0}) |\n");
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "alignment"));
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, name + ".md"), table.ToString());
            File.WriteAllText(Path.Combine(folder, name + ".csv"), csv.ToString());
            Debug.Log("[Alignment] " + table);
            return rows;
        }

        static Row Play(FightLoop loop, Fighter f, MoveDef move, StringBuilder csv)
        {
            f.input = SpriteFighterTests.HandsFor(move);
            f.ResetForRound(-4f, 1f);
            f.BeginFight();
            if (move.airborne) f.rb.position = f.transform.position = new Vector2(-4f, 9f);
            f.StartMove(move);
            var clip = f.Sprites.Set.ForMove(move.id);
            if (clip == null || clip.strikes.Length == 0) return null;
            int first = move.hits.Min(w => w.from), last = move.hits.Max(w => w.to);
            int end = Mathf.Min(clip.frameCount, clip.strikes[^1] + 2);
            var row = new Row
            {
                id = move.id, clip = clip.id, from = first, to = last, total = move.total, cancel = move.cancelFrom, clipCancel = clip.cancelFrame,
                wind = 4f * clip.strikes[0] / Mathf.Max(1, first), live = 4f * (end - clip.strikes[0]) / (last - first + 1),
                rest = 4f * (clip.frameCount - end) / Mathf.Max(1, move.total - last - 1), air = move.airborne, hits = true, moved = float.NaN,
            };
            for (int i = 0; i <= move.total; i++) if (clip.Exposure(move, i) >= clip.cancelFrame - .01f) { row.cancelAt = i; break; }
            Vector2 lands = new(float.MinValue, 0f), shown = new(float.MinValue, 0f);
            Vector2 Local(Vector2 p) => new((p.x - f.Pos.x) * f.facing, p.y - f.Pos.y);
            var points = move.hits[0];
            float sum = 0f;
            int count = 0;
            for (int i = 0; i < move.total * 3 && (i == 0 || f.move == move); i++)
            {
                loop.StepHeadless();
                if (f.move != move) break;
                int at = f.moveFrame;
                var live = move.hits.FirstOrDefault(w => at >= w.from && at <= w.to);
                points = live ?? points;
                var view = f.Sprites;
                var image = view.Clip.images[view.Clip.At(view.Exposure)];
                float slide = view.Slide;
                Vector2 Drawn(float[] uv)
                {
                    if (uv == null || uv.Length < 2) return Vector2.zero;
                    return SpriteFighterView.Anchor(view.Clip, uv, default, 1f, view.Scale);
                }
                Vector2 hilt = Drawn(image.Blade_Hilt), tip = Drawn(image.Blade_Tip), contact = Drawn(image.contact), offHilt = Drawn(image.Off_Hilt), offTip = Drawn(image.Off_Tip);
                // of a twin blade's two lines, the one that strikes in the picture
                var point = points.points.OrderBy(p => (Local(Tip(f, points, p)) - contact).sqrMagnitude).First();
                Vector2 hit = Local(Tip(f, points, point)), bb = hit;
                Vector2 a = point switch
                {
                    HitPoint.Blade => Local(f.rig.World(B.Sword, f.BladeBaseLocal)),
                    HitPoint.BladeN => Local(f.rig.World(B.HandN, f.NearBladeBaseLocal)),
                    _ => hit,
                };
                float travel = (view.Clip.travel[view.Clip.Slot(view.Exposure)] - view.Clip.travel[0]) * view.Scale;
                float x = (f.Pos.x + 4f) * f.facing;
                csv.AppendLine(string.Join(",", new object[]
                {
                    move.id, clip.id, at, N(view.Exposure), view.Clip.Live((int)view.Exposure) ? 1 : 0, live != null ? move.hits.IndexOf(live) : -1, N(x), N(f.Pos.y), N(travel), N(slide),
                    N(a.x), N(a.y), N(bb.x), N(bb.y), N(hilt.x), N(hilt.y), N(tip.x), N(tip.y), N(contact.x), N(contact.y), N(offHilt.x), N(offHilt.y), N(offTip.x), N(offTip.y),
                }));
                if (live == null) continue;
                if (float.IsNaN(row.moved)) { row.moved = x; row.travel = travel; }
                if (hit.x > lands.x) lands = hit;
                if (contact.x > shown.x) shown = contact;
                float apart = Vector2.Distance(hit, contact + new Vector2(slide, 0f));
                sum += apart;
                count++;
                row.worst = Mathf.Max(row.worst, apart);
            }
            if (lands.x == float.MinValue) return row;
            row.apart = sum / count;
            row.reach = lands.x - shown.x;
            row.height = lands.y - shown.y;
            return row;
        }

        static Vector2 Tip(Fighter f, HitWindow w, HitPoint p) =>
            SpriteFighterTests.Tip(f, new HitWindow { points = new[] { p == HitPoint.ShinF ? HitPoint.FootF : p }, bladeTo = w.bladeTo, bladeFrom = w.bladeFrom, chainWhip = w.chainWhip });

        static string N(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
    }
}
