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
