using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kage.Rules;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Two looks at Act III with real health on both sides (SAN-358), from the command line; nothing is asserted. The player is the bot of <see cref="BossSpamReport"/> who mixes his blows.
    /// <list type="bullet">
    /// <item><b>Waves</b>: the last wave of each road's last encounter, on its own ground. Kage never falls (his bar is filled again and what he lost is added up), so every wave shows its whole length.</item>
    /// <item><b>Duels</b>: the sub-bosses to the end, nobody healed.</item>
    /// </list>
    /// <code>py Tools/kage_unity.py looks -executeMethod Kage.Tests.ActThreeLooks.CommandLine -seeds 12 -weapon hibari -epic shiranui -report Logs/looks.csv</code>
    /// </summary>
    public static class ActThreeLooks
    {
        const int WaveSeconds = 180, DuelSeconds = 300;

        /// <summary>The mixing bot on a road: he walks on when nobody is there, and lets the game's own mind take him to a foe on another floor.</summary>
        sealed class Player : IInputSource
        {
            readonly IInputSource _mixes;
            readonly AIInputSource _climbs = new() { level = .8f };
            public Player(int seed) => _mixes = new BossSpamReport.Mixer(seed);
            public void Sample() { }
            public FrameInput Poll(Fighter self)
            {
                var foe = self.opponent;
                if (foe == null || foe.state == FState.KO || foe.team == self.team) return new FrameInput { dx = 1 };
                return foe.Grounded && Mathf.Abs(foe.Pos.y - self.Pos.y) > .5f ? _climbs.Poll(self) : _mixes.Poll(self);
            }
        }

        /// <summary>Kage as he walks into this stage: every stage before it cleared, his best armour on, and this weapon at this level.</summary>
        static SaveData Save(string stage, string weapon, int level)
        {
            var save = GameRules.DefaultSave(false);
            foreach (var st in GameRules.Chapters.SelectMany(c => c.Stages))
            {
                if (st.Id == stage) break;
                if (!st.ComingSoon) GameRules.CompleteStage(save, st.Id, new FightResult { win = true, hpLeft = .8, time = 40, maxCombo = 4 });
            }
            var best = GameRules.OwnedOf(save, GearKind.Armors).Where(a => GameRules.CanEquip(save, GearKind.Armors, a.Key))
                .OrderByDescending(a => GameRules.GearDef(GearKind.Armors, a.Key, a.Value) * 1000 + GameRules.GearHp(GearKind.Armors, a.Key, a.Value)).FirstOrDefault();
            if (best.Key != null) GameRules.EquipItem(save, GearKind.Armors, best.Key);
            save.owned.weapons[weapon] = level;
            GameRules.EquipItem(save, GearKind.Weapons, weapon, stage);
            return save;
        }

        public static void CommandLine()
        {
            var args = System.Environment.GetCommandLineArgs();
            string One(string name, string none) { int i = System.Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1].Trim() : none; }
            int seeds = int.Parse(One("-seeds", "12")), level = int.Parse(One("-weaponLevel", "3"));
            var stages = One("-stages", null)?.Split(',');        // others than Act III's, to compare with
            bool good = true;
            using (var w = new StreamWriter(One("-report", "Logs/looks.csv")))
            {
                w.WriteLine("kind,stage,foes,weapon,seed,seconds,over,won,bars,left,kagehealth,foehealth");
                foreach (var st in GameRules.Chapters.SelectMany(c => c.Stages).Where(s => !s.ComingSoon && (stages == null ? s.Id.StartsWith("act3.") : stages.Contains(s.Id))))
                    for (int seed = 0; seed < seeds; seed++)
                        try
                        {
                            if (st.Kind == "stretch") w.WriteLine(Wave(st.Id, One("-weapon", "hibari"), level, seed));
                            else if (BossCatalog.Get(st.Enemy) != null) w.WriteLine(Duel(st.Id, st.Enemy, One("-epic", "shiranui"), level, seed));
                        }
                        catch (System.Exception e) { good = false; w.WriteLine($"BROKE,{st.Id},{e.ToString().Replace('\n', ' ')}"); }
            }
            UnityEditor.EditorApplication.Exit(good ? 0 : 1);
        }

        // ---------------------------------------------------------------------------------------------- whole roads
        /// <summary>
        /// What a player has there (docs/power-scaling-and-progression-plan.md, 3.1 to 3.3): the weapon and its level, and the level of the best armour he owns by then.
        /// </summary>
        static readonly Dictionary<string, (string weapon, int level, int armour)> Gear = new()
        {
            ["act1.stretch4"] = ("kagetsu", 4, 2),
            ["act2.stretch1"] = ("shizuka", 5, 2), ["act2.stretch2"] = ("shizuka", 6, 2), ["act2.stretch3"] = ("shizuka", 7, 1), ["act2.stretch4"] = ("shizuka", 7, 3),
            ["act3.stretch1"] = ("hibari", 3, 4), ["act3.stretch2"] = ("hibari", 3, 4), ["act3.stretch3"] = ("shiranui", 3, 4), ["act3.stretch4"] = ("shiranui", 3, 4),
            ["act3.stretch5"] = ("shiranui", 3, 4), ["act3.stretch6"] = ("shiranui", 6, 4), ["act3.stretch7"] = ("shiranui", 6, 4), ["act3.stretch8"] = ("shiranui", 6, 4),
        };

        const int WaveLimit = 120;
        static readonly System.Reflection.MethodInfo Falls = typeof(Fighter).GetMethod("SetState", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic, null, new[] { typeof(FState) }, null);

        /// <summary>
        /// Whole roads, first wave to last, Kage's health put back on every frame and what he lost added up, for each wave: how long it had foes alive, the bars it cost him, and whether it ended
        /// within <see cref="WaveLimit"/> seconds (what is left of one that doesn't falls, and he goes on). And for each foe how long he lived and what he did with that time.
        /// <code>py Tools/kage_unity.py roads -executeMethod Kage.Tests.ActThreeLooks.RoadsCommandLine -seeds 2 -stages act3.stretch3,act2.stretch4 -label now</code>
        /// Written to Logs/roads-LABEL.csv and Logs/roadfoes-LABEL.csv; <c>py Tools/kage_strain.py LABEL</c> makes the table.
        /// </summary>
        public static void RoadsCommandLine()
        {
            var args = System.Environment.GetCommandLineArgs();
            string One(string name, string none) { int i = System.Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1].Trim() : none; }
            string label = One("-label", "now");
            int first = int.Parse(One("-first", "0")), seeds = int.Parse(One("-seeds", "6"));
            bool good = true;
            using (var w = new StreamWriter($"Logs/roads-{label}.csv"))
            using (var each = new StreamWriter($"Logs/roadfoes-{label}.csv"))
            {
                w.WriteLine("stage,seed,encounter,wave,foes,seconds,ended,bars,most,together,gates,health,reels,swings,near,apart,taken,away");
                each.WriteLine("stage,seed,wave,foe,lived,fell,full,damage,landed,stopped,guard,reeling,strikes,free,far,above,behind");
                foreach (string stage in One("-stages", string.Join(",", Gear.Keys)).Split(','))
                    for (int seed = first; seed < first + seeds; seed++)
                        try { Run(stage, seed, (b, root) => { Road(b, root, stage, seed, w, each); return ""; }); w.Flush(); each.Flush(); }
                        catch (System.Exception e) { good = false; Debug.LogException(e); }
            }
            UnityEditor.EditorApplication.Exit(good ? 0 : 1);
        }

        sealed class Lived { public string id; public int wave, frames, guard, reeling, strikes, free, far, above, behind, landed, stopped; public float full, damage; public bool fell; }

        static void Road(FightBuilder b, Transform root, string stage, int seed, StreamWriter w, StreamWriter each)
        {
            var data = StretchData.FromStage(stage);
            var gear = Gear[stage];
            var save = Save(stage, gear.weapon, gear.level);
            save.owned.armors[save.equipped.armor] = Mathf.Min(gear.armour, GameRules.MaxLevel(GearKind.Armors, save.equipped.armor));
            var kage = b.Spawn(KageCharacter.Def(save, stage), 0, new Player(900 + seed));
            var ctx = b.Build();
            StretchRoad.BuildPhysics(root, data, ctx.Bounds);
            ctx.Begin();
            using var session = new StretchSession(ctx, b, data, kage, foeLevel: StageWorld.FoeLevel(StageWorldKind.Road, data.Chapter));
            session.Begin();
            int wave = 0, frames = 0, most = 0, together = 0, enc = 0;
            // what Kage did in it: seconds he reels or lies, swings, stands within his own reach of somebody; how far the nearest is; the blows he took and how hard each threw him
            int reels = 0, swings = 0, near = 0, taken = 0;
            float apart = 0f, away = 0f;
            float bars = 0f;
            bool ended = true;
            var lived = new Dictionary<Fighter, Lived>();
            ctx.Events.Published += e =>
            {
                if (e.Target == kage && e.Type == CombatEventType.Hit) { taken++; away += Mathf.Abs(e.Source?.move?.hits.LastOrDefault(h => h.from <= e.Source.moveFrame)?.kb.x ?? 0f); }
                if (e.Source != kage || e.Target == null || !lived.TryGetValue(e.Target, out var l)) return;
                if (e.Type == CombatEventType.Hit) { l.landed++; l.damage += e.Damage; }
                else if (e.Type is CombatEventType.Blocked or CombatEventType.Parried or CombatEventType.Countered) l.stopped++;
            };
            string foes = "";
            void Close()
            {
                if (wave > 0) w.WriteLine(System.FormattableString.Invariant($"{stage},{seed},{enc},{wave},{foes},{frames / 60f:0.0},{(ended ? 1 : 0)},{bars:0.000},{most},{together / 60f:0.0},{data.Encounters.Length},{kage.maxHealth:0},{reels / 60f:0.0},{swings / 60f:0.0},{near / 60f:0.0},{apart / Mathf.Max(1, frames):0.00},{taken},{away / Mathf.Max(1, taken):0.00}"));
                (reels, swings, near, apart, taken, away) = (0, 0, 0, 0f, 0, 0f);
                (frames, most, together, bars, ended) = (0, 0, 0, 0f, true);
            }
            for (int f = 0; f < 60 * 60 * 40 && !session.Cleared; f++)
            {
                b.Loop.StepHeadless();
                if (kage.state == FState.KO) throw new System.InvalidOperationException(stage + ": Kage fell in one frame");
                float lost = Mathf.Max(0f, kage.maxHealth - kage.health) / kage.maxHealth;
                kage.health = kage.maxHealth;
                if (session.StretchWave != wave && session.StretchWave > 0)
                {
                    Close();
                    wave = session.StretchWave;
                    enc = session.EncounterNumber;
                    foes = string.Join("+", data.Encounters[enc - 1].Waves[session.WaveNumber - 1]).Replace("order_", "").Replace("hollow_", "");
                }
                bars += lost;
                if (session.FoesLeft == 0) continue;
                frames++;
                if (kage.state is FState.Hitstun or FState.Launched or FState.Down or FState.Thrown) reels++;
                else if (kage.InAttackMove) swings++;
                float close = session.Foes.Where(x => x.state != FState.KO).Select(x => Mathf.Abs(x.Pos.x - kage.Pos.x)).DefaultIfEmpty(9f).Min();
                apart += close;
                if (close < 1.3f) near++;
                int strike = 0;
                foreach (var foe in session.Foes)
                {
                    if (!lived.TryGetValue(foe, out var l)) lived[foe] = l = new Lived { id = foe.CharacterId, wave = wave, full = foe.maxHealth };
                    if (foe.state == FState.KO) { l.fell |= ended; continue; }
                    l.frames++;
                    if (foe.InAttackMove) { strike++; l.strikes++; }
                    else if (foe.IsGuarding || foe.state == FState.Blockstun) l.guard++;
                    else if (foe.state is FState.Hitstun or FState.Launched or FState.Down or FState.Thrown) l.reeling++;
                    else l.free++;
                    if (Mathf.Abs(foe.Pos.x - kage.Pos.x) > 1.6f) l.far++;
                    if (foe.Pos.y - kage.Pos.y > .5f) l.above++;
                    if (kage.opponent != foe) l.behind++;
                }
                most = Mathf.Max(most, strike);
                if (strike > 1) together++;
                if (frames < 60 * WaveLimit) continue;
                ended = false;
                foreach (var foe in session.Foes.ToList()) if (foe.state != FState.KO) Falls.Invoke(foe, new object[] { FState.KO });
            }
            Close();
            foreach (var l in lived.Values)
                each.WriteLine(System.FormattableString.Invariant($"{stage},{seed},{l.wave},{l.id},{l.frames / 60f:0.0},{(l.fell ? 1 : 0)},{l.full:0},{l.damage:0},{l.landed},{l.stopped},{l.guard / 60f:0.0},{l.reeling / 60f:0.0},{l.strikes / 60f:0.0},{l.free / 60f:0.0},{l.far / 60f:0.0},{l.above / 60f:0.0},{l.behind / 60f:0.0}"));
        }

        static string Wave(string stage, string weapon, int level, int seed) => Run(stage, seed, (b, root) =>
        {
            var data = StretchData.FromStage(stage);
            var last = data.Encounters[^1];
            last.Waves = new[] { last.Waves[^1] };
            data.Encounters = new[] { last };
            var kage = b.Spawn(KageCharacter.Def(Save(stage, weapon, level), stage), 0, new Player(900 + seed));
            var ctx = b.Build();
            StretchRoad.BuildPhysics(root, data, ctx.Bounds);
            ctx.Begin();
            using var session = new StretchSession(ctx, b, data, kage, foeLevel: StageWorld.FoeLevel(StageWorldKind.Road, data.Chapter));
            session.Begin();
            // he starts just before the arena: the road up to it is not what is asked about
            kage.ResetForRound(Mathf.Max(1f, (float)last.X - 1f), 1f);
            kage.BeginFight();
            int frames = 0;
            float lost = 0f;
            for (int f = 0; f < 60 * WaveSeconds && !session.Cleared; f++)
            {
                b.Loop.StepHeadless();
                lost += Mathf.Max(0f, kage.maxHealth - kage.health) / kage.maxHealth;
                kage.health = kage.maxHealth;
                if (session.FoesLeft > 0) frames++;
            }
            return System.FormattableString.Invariant($"wave,{stage},{string.Join("+", last.Waves[0]).Replace("order_", "")},{weapon},{seed},{frames / 60f:0.0},{(session.Cleared ? 1 : 0)},{(session.Cleared && lost < 1f ? 1 : 0)},{lost:0.00},,{kage.maxHealth:0},");
        });

        static string Duel(string stage, string enemy, string weapon, int level, int seed) => Run(stage, seed, (b, root) =>
        {
            b.AddGround();
            var kage = b.Spawn(KageCharacter.Def(Save(stage, weapon, level), stage), 0, new BossSpamReport.Mixer(900 + seed));
            var foe = b.Spawn(CharacterCatalog.Get(enemy), 1, new AIInputSource { level = StageWorld.FoeLevel(StageWorldKind.SubBoss, stage[..4]) });
            b.Build().Begin();
            kage.ResetForRound(-1.8f, 1f); kage.BeginFight();
            foe.ResetForRound(1.8f, -1f); foe.BeginFight();
            int f = 0;
            for (; f < 60 * DuelSeconds && kage.state != FState.KO && foe.state != FState.KO; f++) b.Loop.StepHeadless();
            bool over = kage.state == FState.KO || foe.state == FState.KO;
            return System.FormattableString.Invariant($"duel,{stage},{enemy},{weapon},{seed},{f / 60f:0.0},{(over ? 1 : 0)},{(foe.state == FState.KO ? 1 : 0)},{1f - Mathf.Max(0f, kage.health) / kage.maxHealth:0.00},{Mathf.Max(0f, foe.health) / foe.maxHealth:0.00},{kage.maxHealth:0},{foe.maxHealth:0}");
        });

        static string Run(string stage, int seed, System.Func<FightBuilder, Transform, string> play)
        {
            var root = new GameObject("Look " + stage);
            var simulation = Physics2D.simulationMode;
            try { return play(new FightBuilder(root.transform, 700 + seed, manualClock: true), root.transform); }
            finally { Object.DestroyImmediate(root); GameFeel.ManualClock = null; Physics2D.simulationMode = simulation; }
        }
    }
}
