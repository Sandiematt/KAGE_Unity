using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// The balance figures of Act I (SAN-195): real fights from the catalog, played to the end by an AI foe and a Kage driven by rules a person
    /// plays by, over many seeds. It only measures. Tools/kage_balance.py puts two sets of figures side by side.
    /// <para>
    /// Kage never falls: his bar is filled again after every frame and what he lost is added up, so every fight shows its whole length and every
    /// road all its waves. A fight is <b>won</b> when the foe fell before Kage had lost one bar. <b>Cost</b> is the bars Kage loses for each foe he beats.
    /// </para>
    /// <para>
    /// One run plays for about a minute and adds its fights to Logs/balance-&lt;label&gt;/fights.csv, attacks.csv and waves.csv. The next run with the
    /// same settings goes on where it stopped, so it fits between other jobs. Settings, all by environment variable, lists with commas:
    /// </para>
    /// <list type="bullet">
    /// <item><c>KAGE_FOE</c>: character ids ("kuroe"), one phase of a boss held open ("kuroe@0", or "kuroe@all" for each), or a road ("act1.stretch1").</item>
    /// <item><c>KAGE_LABEL</c>: which set of figures; use a new one whenever the game changed. Default "now".</item>
    /// <item><c>KAGE_GEAR</c>: fresh (the starting katana and armour), campaign (what he has by that stage), fists and campaignfists (bare hands).</item>
    /// <item><c>KAGE_PLAYER</c>: see <see cref="Players"/>. Default all of <see cref="Usual"/>.</item>
    /// <item><c>KAGE_RAGE</c>: hold (Special at a full bar: the rage art while the game had one), spend (Special as soon as it can be paid), none.</item>
    /// <item><c>KAGE_SEEDS</c> (default 24) and <c>KAGE_SECONDS</c> (default 60, the time to play for).</item>
    /// <item><c>KAGE_PLAN</c>: several settings for one run, in place of all but the label and the time: "foes|gear|rage|players|seeds;...". They
    /// are played in this order.</item>
    /// <item><c>KAGE_TRY</c>: multiplies numbers for this run only, to see what a change would do before it is made: "hisame:health*1.2,
    /// garan:damage*0.9,order_shieldbearer:shieldbearer.thrust*0.7". The first part is the foe, the second his health, damage, rate (how fast his
    /// attacks play), or the damage of one of his own moves or abilities. Give it a label of its own.</item>
    /// </list>
    /// </summary>
    public class ActOneBalanceReport
    {
        const int FightSeconds = 240, PhaseSeconds = 40, RoadSeconds = 420, Burst = 120;

        // ---------------------------------------------------------------------------------------------- the players
        sealed class Skill
        {
            /// <summary>The buttons he goes round, how often he answers a blow he had time to see, frames between presses, presses in a row, rest after them.</summary>
            public string buttons = "PPKS";
            public float care;
            public int beat = 10, links = 3, rest = 26;
            /// <summary>He also leaves marked ground and answers projectiles.</summary>
            public bool reads;
            /// <summary>He waits for the last moment to guard, which parries. The others guard as soon as they see the blow, and parry only a quick one.</summary>
            public bool parries;
            /// <summary>He jumps in and strikes from the air; he stands behind his guard between two strings.</summary>
            public bool jumps, holds;
        }

        /// <summary>slash and jab press one button and never defend; masher presses three. The rest press the same three and guard more and more of what they see coming.</summary>
        static readonly Dictionary<string, Skill> Players = new()
        {
            ["slash"] = new() { buttons = "S", beat = 9, links = 4, rest = 12 },
            ["jab"] = new() { buttons = "P", beat = 9, links = 4, rest = 12 },
            ["masher"] = new() { beat = 9, links = 4, rest = 12 },
            ["average"] = new() { care = .55f, links = 4 },
            ["careful"] = new() { care = .85f, links = 4, rest = 18, reads = true },
            ["expert"] = new() { care = .96f, beat = 8, links = 4, rest = 10, reads = true, parries = true },
            // these two are there to be answered: a foe's anti-air and his answer to a guard show up against nobody else
            ["jumper"] = new() { beat = 9, links = 4, rest = 12, jumps = true },
            ["turtle"] = new() { care = .55f, links = 4, rest = 8, holds = true },
        };

        const string Usual = "slash,masher,average,careful,expert";

        sealed class Player : IInputSource
        {
            const int React = 13;            // frames from the start of a blow to a person's answer

            sealed class Blow { public MoveDef move; public HitWindow answered; public int seen, last; }

            readonly System.Random _roll;
            readonly Skill _skill;
            readonly string _rage;
            readonly bool _road;
            readonly float _reach;
            readonly Dictionary<Fighter, Blow> _blows = new();
            int _link, _wait, _guard, _side, _hop, _hold;
            bool _low;

            public Player(Skill skill, int seed, string rage, float reach, bool road)
            {
                _skill = skill; _roll = new System.Random(seed); _rage = rage; _reach = reach; _road = road;
            }

            public void Sample() { }

            public FrameInput Poll(Fighter self)
            {
                var o = new FrameInput();
                if (_skill.care > 0f)
                    foreach (var f in self.ctx.Fighters)
                        if (f != null && f.team != self.team && f.state != FState.KO && Answer(self, f, ref o)) return o;
                var foe = self.opponent;
                if (foe == null || foe.state == FState.KO) { o.dx = _road ? 1 : 0; return o; }
                if (_skill.reads && Reads(self, ref o)) return o;

                float dx = foe.Pos.x - self.Pos.x, d = Mathf.Abs(dx);
                if (_guard > 0) { _guard--; o.guard = true; o.dy = _low ? -1 : 0; o.dx = _side; _side = 0; return o; }
                bool free = self.Grounded && self.state is FState.Idle or FState.Walk or FState.Run or FState.Crouch;
                bool open = _skill.care <= 0f || foe.state == FState.Hitstun || (foe.IsAttacking && foe.move != null && !foe.move.Invulnerable(foe.moveFrame));
                if (_rage != "none" && self.meter >= (_rage == "hold" ? 100f : 35f) && free && open && d < 2f) { o.x = true; return o; }
                if (_skill.jumps)
                {
                    int towards = (int)Mathf.Sign(dx);
                    if (!self.Grounded) { o.dx = towards; if (d < 1.3f && _hop > 0) { _hop = 0; o.s = true; } return o; }
                    if (free && d > 1.2f && d < 2.4f) { _hop = 1; o.jump = true; o.dy = 1; o.dx = towards; return o; }
                }
                if (_skill.holds && _link == 0 && d < 1.8f && _hold > 0) { _hold--; o.guard = true; return o; }
                if (_wait > 0) { _wait--; return o; }
                if (d > _reach) { _link = 0; o.dx = (int)Mathf.Sign(dx); return o; }
                // someone who defends leaves the wind-ups alone and takes the recoveries
                if (_skill.care > 0f && _link == 0 && foe.IsAttacking && foe.move != null && foe.moveFrame <= Fighter.LastActiveFrame(foe.move)) return o;
                switch (_skill.buttons[_link % _skill.buttons.Length]) { case 'P': o.p = true; break; case 'K': o.k = true; break; default: o.s = true; break; }
                _wait = ++_link >= _skill.links ? _skill.rest : _skill.beat;
                if (_link >= _skill.links) { _link = 0; _hold = 50; }
                return o;
            }

            /// <summary>Watches one foe's blow. True when he steps back out of one he can't guard; a guard starts on its own.</summary>
            bool Answer(Fighter self, Fighter foe, ref FrameInput o)
            {
                if (!_blows.TryGetValue(foe, out var b)) _blows[foe] = b = new Blow();
                if (!foe.IsAttacking || foe.move == null) { b.move = null; return false; }
                if (foe.move != b.move || foe.moveFrame < b.last) { b.seen = 0; b.answered = null; }
                b.move = foe.move; b.last = foe.moveFrame; b.seen++;
                HitWindow next = null;
                foreach (var w in foe.move.hits) if (w.to >= foe.moveFrame && (next == null || w.from < next.from)) next = w;
                float dx = foe.Pos.x - self.Pos.x;
                if (next == null || next == b.answered || b.seen < React || next.from - foe.moveFrame > (_skill.parries ? 8 : 40) || Mathf.Abs(dx) >= 2.6f) return false;
                b.answered = next;
                if (_roll.NextDouble() >= _skill.care) return false;
                _link = 0;
                if (next.level == HitLevel.Unblockable) { o.dash = true; o.dx = -(int)Mathf.Sign(dx); return true; }
                _guard = next.to - foe.moveFrame + 4;
                _low = next.level == HitLevel.Low;
                _side = dx * self.facing < 0f ? (int)Mathf.Sign(dx) : 0;
                return false;
            }

            bool Reads(Fighter self, ref FrameInput o)
            {
                if (self.IsBound) { o.x = self.meter >= 100f; o.dy = -1; return true; }
                foreach (var h in self.ctx.Hazards)
                {
                    if (h == null || !h.Alive || h.Owner == null || h.Owner.team == self.team || h.Def.noHit) continue;
                    float off = self.Pos.x - h.Centre.x;
                    if (Mathf.Abs(off) > h.Def.size.x * .5f + .35f) continue;
                    bool wall = off >= 0f ? self.Pos.x > self.StageRight - .6f : self.Pos.x < self.StageLeft + .6f;
                    o.dx = (off >= 0f ? 1 : -1) * (wall ? -1 : 1);
                    if (h.Def.hit.level != HitLevel.Unblockable && h.Age > h.TelegraphFrames - 8) { o.dx = 0; o.guard = true; }
                    return true;
                }
                foreach (var p in self.ctx.Projectiles)
                {
                    if (p == null || !p.Alive || p.Harmless || p.Owner == null || p.Owner.team == self.team || Mathf.Abs(p.Position.x - self.Pos.x) > 2.2f) continue;
                    if (p.Def.hit.level == HitLevel.Unblockable) { o.jump = true; o.dy = 1; } else o.guard = true;
                    return true;
                }
                return false;
            }
        }

        // ---------------------------------------------------------------------------------------------- one fight
        sealed class Job
        {
            public string fight, gear, rage, player;
            public int seed, phase;
            public bool Road => StretchData.FromStage(fight) != null;
            public string Key => $"{fight},{gear},{rage},{player},{phase},{seed}";
        }

        sealed class Use { public string kind; public int uses, hits, blocked, stopped; public float damage; }

        sealed class Wave { public int number, foes, frames, most; public string ids; public float lost, burst; }

        sealed class Result
        {
            public int frames, hits, blocked, caught, guarded, foeParries, evasions, attacks, attacking, guarding, reeling, together, most, helpless, downAt = -1;
            public bool over;
            public float lost, foeLeft = 1f, foeLost, burst, unnamed;
            public readonly Dictionary<(string who, int phase, string move), Use> uses = new();
            public readonly Dictionary<int, (float lost, int frames)> phases = new();
            public readonly List<Wave> waves = new();
        }

        /// <summary>Base AI levels: a road foe, a sub-boss or a boss as its stage builds it.</summary>
        static float Level(CharacterDef foe) =>
            foe.bossId == null ? StageWorld.FoeLevel(StageWorldKind.Road)
            : foe.id == Raikon.Id ? StageWorld.FoeLevel(StageWorldKind.Boss)
            : StageWorld.FoeLevel(StageWorldKind.SubBoss);

        /// <summary>The first stage of the campaign that has this foe: Kage's gear there is what he meets it with.</summary>
        static string StageOf(string fight)
        {
            foreach (var st in GameRules.Stages)
            {
                if (st.Id == fight || (st.Kind != "stretch" && st.Enemy == fight)) return st.Id;
                var road = StretchData.FromStage(st.Id);
                if (road != null && road.Encounters.Any(e => e.Waves.Any(w => w.Contains(fight)))) return st.Id;
            }
            return "act1.stretch1";
        }

        static readonly Dictionary<(string stage, string gear), SaveData> Saves = new();

        /// <summary>Kage's save as he walks into a stage. "campaign": every earlier stage cleared, every coin in his katana, his best armour on.</summary>
        static SaveData Save(string stage, string gear)
        {
            if (Saves.TryGetValue((stage, gear), out var save)) return save;
            save = GameRules.DefaultSave(false);
            if (gear.StartsWith("campaign"))
                foreach (var st in GameRules.Stages)
                {
                    while (GameRules.UpgradeItem(save, GearKind.Weapons, save.equipped.weapon)) { }
                    string best = null;
                    double most = -1;
                    foreach (var kv in GameRules.OwnedOf(save, GearKind.Armors))
                    {
                        if (!GameRules.CanEquip(save, GearKind.Armors, kv.Key)) continue;
                        double worth = GameRules.GearDef(GearKind.Armors, kv.Key, kv.Value) * 1000 + GameRules.GearHp(GearKind.Armors, kv.Key, kv.Value);
                        if (worth > most) { most = worth; best = kv.Key; }
                    }
                    if (best != null) GameRules.EquipItem(save, GearKind.Armors, best);
                    if (st.Id == stage) break;
                    GameRules.CompleteStage(save, st.Id, new FightResult { win = true, hpLeft = 0.8, time = 40, maxCombo = 4 });
                }
            if (gear.EndsWith("fists")) save.equipped.weapon = "fists";
            return Saves[(stage, gear)] = save;
        }

        static string Kind(MoveDef m) =>
            m.hits.Count > 0 || m.isThrow || m.HasProjectile || m.counterFrom >= 0 || m.hazard != null || m.extraHazards.Count > 0 || m.extraThrows.Count > 0 ? "attack"
            : m.invulnFrom >= 0 ? "evade" : "body";

        static Result Play(Job job)
        {
            var r = new Result();
            var mode = Physics2D.simulationMode;
            var root = new GameObject("Balance " + job.fight);
            try
            {
                var b = new FightBuilder(root.transform, 1000 + job.seed * 31, manualClock: true);
                var def = KageCharacter.Def(Save(StageOf(job.fight), job.gear));
                var hand = new Player(Players[job.player], 500 + job.seed, job.rage, def.family == WeaponFamilies.Fists ? .95f : 1.15f, job.Road);
                var kage = b.Spawn(def, 0, hand);
                Fighter foe = null;
                StretchSession session = null;
                if (job.Road)
                {
                    var ctx = b.Build();
                    var data = StretchData.FromStage(job.fight);
                    StretchRoad.BuildPhysics(root.transform, data, ctx.Bounds);
                    ctx.Begin();
                    session = new StretchSession(ctx, b, data, kage, foeLevel: StageWorld.FoeLevel(StageWorldKind.Road, data.Chapter));
                    session.Begin();
                }
                else
                {
                    b.AddGround();
                    var it = CharacterCatalog.Get(job.fight);
                    foe = b.Spawn(it, 1, new AIInputSource { level = Level(it) });
                    b.Build().Begin();
                    kage.ResetForRound(-1.8f, 1f); kage.BeginFight();
                    foe.ResetForRound(1.8f, -1f); foe.BeginFight();
                }
                Watch(job, b, kage, foe, session, r);
                session?.Dispose();
            }
            finally
            {
                Object.DestroyImmediate(root);
                GameFeel.ManualClock = null;
                Physics2D.simulationMode = mode;
            }
            return r;
        }

        static void Watch(Job job, FightBuilder b, Fighter kage, Fighter foe, StretchSession session, Result r)
        {
            var ctx = b.Loop.Context;
            // what a projectile or a hazard belongs to: the move that sent it
            var owner = new Dictionary<string, string>();
            var kinds = new Dictionary<string, string>();
            var foeHealth = new Dictionary<Fighter, float>();
            float named = 0f;
            void Learn(MoveDef m)
            {
                if (m == null || m.id == null || kinds.ContainsKey(m.id)) return;
                kinds[m.id] = Kind(m);
                void Sends(string id) { if (id != null && id != m.id && !kinds.ContainsKey(id) && !owner.ContainsKey(id)) owner[id] = m.id; }
                Sends(m.projectile?.id);
                Sends(m.hazard?.id);
                foreach (var t in m.extraThrows) Sends(t.def?.id);
                foreach (var h in m.extraHazards) Sends(h.def?.id);
            }
            Use Of(Fighter who, string move)
            {
                if (move == null) move = "?";
                if (owner.TryGetValue(move, out string by)) move = by;
                var key = (who == kage ? "kage" : who.CharacterId, who.Phases?.Index ?? 0, move);
                if (!r.uses.TryGetValue(key, out var use)) r.uses[key] = use = new Use();
                return use;
            }
            void Saw(CombatEvent e)
            {
                if (e.Source == null) return;
                if (e.Type == CombatEventType.MoveStarted) { Learn(e.Source.move); Of(e.Source, e.MoveId).uses++; return; }
                if (e.Target == null || e.Source.team == e.Target.team) return;
                bool byFoe = e.Target == kage;
                var use = e.Type is CombatEventType.Hit or CombatEventType.Blocked or CombatEventType.Parried or CombatEventType.PerfectDodged or CombatEventType.Countered
                    ? Of(e.Source, e.MoveId) : null;
                switch (e.Type)
                {
                    case CombatEventType.Hit:
                        use.hits++; use.damage += e.Damage;
                        if (byFoe) { r.hits++; named += e.Damage; }
                        break;
                    case CombatEventType.Blocked:
                        use.blocked++; use.damage += e.Damage;
                        if (byFoe) { r.blocked++; named += e.Damage; } else r.guarded++;
                        break;
                    case CombatEventType.Parried: case CombatEventType.PerfectDodged: case CombatEventType.Countered:
                        use.stopped++;
                        if (byFoe) r.caught++; else r.foeParries++;
                        break;
                }
            }
            ctx.Events.Published += Saw;

            float holdAt = 1f;
            if (job.phase >= 0)
            {
                foe.Phases.JumpTo(job.phase);
                holdAt = foe.Phases.Current.at;
                foe.health = foe.maxHealth * holdAt;
            }
            int cap = 60 * (job.phase >= 0 ? PhaseSeconds : session != null ? RoadSeconds : FightSeconds);
            var recent = new Queue<float>();
            float inBurst = 0f;
            int helpless = 0;
            Wave wave = null;
            for (; r.frames < cap; r.frames++)
            {
                b.Loop.StepHeadless();
                float hurt = Mathf.Max(0f, kage.maxHealth - kage.health) / kage.maxHealth;
                if (kage.state == FState.KO) throw new InvalidOperationException($"{job.Key}: Kage fell to {hurt:P0} of his bar in one frame");
                kage.health = kage.maxHealth;
                r.lost += hurt;
                if (r.downAt < 0 && r.lost >= 1f) r.downAt = r.frames;
                recent.Enqueue(hurt);
                inBurst += hurt;
                if (recent.Count > Burst) inBurst -= recent.Dequeue();
                r.burst = Mathf.Max(r.burst, inBurst);
                helpless = kage.state is FState.Hitstun or FState.Launched or FState.Down or FState.Thrown ? helpless + 1 : 0;
                r.helpless = Mathf.Max(r.helpless, helpless);

                int attackers = 0;
                foreach (var f in ctx.Fighters)
                {
                    if (f == null || f.team == kage.team) continue;
                    if (f.InAttackMove) attackers++;
                    if (!foeHealth.TryGetValue(f, out float had)) had = f.maxHealth * (job.phase >= 0 ? holdAt : 1f);
                    r.foeLost += Mathf.Max(0f, had - f.health) / f.maxHealth;
                    foeHealth[f] = f.health;
                }
                r.most = Mathf.Max(r.most, attackers);
                if (attackers > 1) r.together++;

                if (session != null)
                {
                    if (session.StretchWave > 0 && (wave == null || wave.number != session.StretchWave))
                    {
                        var ids = session.Data.Encounters[session.EncounterNumber - 1].Waves[session.WaveNumber - 1];
                        r.waves.Add(wave = new Wave { number = session.StretchWave, foes = ids.Length, ids = string.Join("+", ids) });
                        recent.Clear();
                        inBurst = 0f;
                    }
                    if (wave != null)
                    {
                        wave.lost += hurt;
                        wave.burst = Mathf.Max(wave.burst, inBurst);
                        wave.most = Mathf.Max(wave.most, attackers);
                        if (session.FoesLeft > 0) wave.frames++;
                    }
                    r.over = session.Cleared;
                    if (r.over) break;
                    continue;
                }

                int phase = foe.Phases?.Index ?? 0;
                r.phases.TryGetValue(phase, out var sofar);
                r.phases[phase] = (sofar.lost + hurt, sofar.frames + 1);
                if (foe.IsAttacking) r.attacking++;
                else if (foe.state is FState.Hitstun or FState.Blockstun or FState.Launched or FState.Down or FState.Thrown) r.reeling++;
                else if (foe.IsGuarding) r.guarding++;
                if (job.phase >= 0) { foe.health = foe.maxHealth * holdAt; foeHealth[foe] = foe.health; }
                else if (foe.state == FState.KO) { r.over = true; break; }
            }
            ctx.Events.Published -= Saw;
            r.foeLeft = foe != null ? Mathf.Clamp01(foe.health / foe.maxHealth) : 0f;
            r.unnamed = r.lost - named / kage.maxHealth;
            foreach (var use in r.uses)
            {
                use.Value.kind = kinds.TryGetValue(use.Key.move, out string kind) ? kind : "attack";
                if (use.Key.who == "kage") continue;
                if (use.Value.kind == "evade") r.evasions += use.Value.uses;
                if (use.Value.kind == "attack") r.attacks += use.Value.uses;
            }
        }

        // ---------------------------------------------------------------------------------------------- the report
        static string Env(string name, string usual) => Environment.GetEnvironmentVariable(name) is { Length: > 0 } v ? v : usual;
        static string N(float v) => v.ToString("0.####", CultureInfo.InvariantCulture);

        const string Columns = "fight,gear,rage,player,phase,seed";
        const string FightColumns = Columns + ",won,over,seconds,down,lost,foeLeft,foeLost,attacks,hits,blocked,caught,guarded,parried,evasions,attacking,guarding,reeling,burst,helpless,together,most,unnamed,phaseLost,phaseSeconds";
        const string AttackColumns = Columns + ",who,inPhase,move,kind,uses,hits,blocked,stopped,damage";
        const string WaveColumns = Columns + ",wave,foes,ids,seconds,lost,burst,most";

        [Test, Explicit("Plays Act I's fights over many seeds and writes the balance figures to Logs. See the summary of the class for its environment variables."), Timeout(1200000)]
        public void Report()
        {
            string folder = Path.Combine(Application.dataPath, "../Logs/balance-" + Env("KAGE_LABEL", "now"));
            Directory.CreateDirectory(folder);
            string fights = Path.Combine(folder, "fights.csv"), attacks = Path.Combine(folder, "attacks.csv"), waves = Path.Combine(folder, "waves.csv");
            if (!File.Exists(fights)) File.WriteAllText(fights, FightColumns + "\n");
            if (!File.Exists(attacks)) File.WriteAllText(attacks, AttackColumns + "\n");
            if (!File.Exists(waves)) File.WriteAllText(waves, WaveColumns + "\n");
            var done = new HashSet<string>(File.ReadLines(fights).Select(l => string.Join(",", l.Split(',').Take(6))));

            string trial = Env("KAGE_TRY", ""), trialFile = Path.Combine(folder, "try.txt");
            if (File.Exists(trialFile)) Assert.AreEqual(File.ReadAllText(trialFile), trial, "this label has figures of other numbers");
            File.WriteAllText(trialFile, trial);
            var restore = new List<Action>();
            try { Try(trial, restore); Run(folder, fights, attacks, waves, done); }
            finally { for (int i = restore.Count - 1; i >= 0; i--) restore[i](); }
        }

        /// <summary>Changes the catalog's own entries, which everything in the fight reads, and says how to put them back.</summary>
        static void Try(string trial, List<Action> restore)
        {
            // Get gives a copy; the entry itself is private
            CharacterCatalog.Get(KageCharacter.Id);
            var entries = (Dictionary<string, CharacterDef>)typeof(CharacterCatalog).GetField("_defs", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            foreach (string change in trial.Split(',').Where(c => c.Length > 0))
            {
                var parts = change.Split(':', '*');
                Assert.AreEqual(3, parts.Length, change);
                Assert.IsTrue(entries.TryGetValue(parts[0], out var def), change);
                string what = parts[1];
                float by = float.Parse(parts[2], CultureInfo.InvariantCulture);
                float health = def.healthMul, damage = def.damageMul, rate = def.moveRate;
                if (what == "health") { def.healthMul *= by; restore.Add(() => def.healthMul = health); Assert.AreEqual(health * by, CharacterCatalog.Get(parts[0]).healthMul, 1e-4f, change); }
                else if (what == "damage") { def.damageMul *= by; restore.Add(() => def.damageMul = damage); }
                else if (what == "rate") { def.moveRate *= by; restore.Add(() => def.moveRate = rate); }
                else if (def.abilities.Select(a => AbilityCatalog.Get(a)?.move).FirstOrDefault(m => m != null && m.id == what) is { } move)
                    foreach (var w in move.hits) { var hit = w; var was = hit.dmg; Scale(hit, by); restore.Add(() => hit.dmg = was); }
                else
                {
                    // by name: the baseline's characters have no set of their own
                    var field = typeof(CharacterDef).GetField("moveSet");
                    var build = field?.GetValue(def) as Func<MoveSet, MoveSet>;
                    Assert.IsNotNull(build, change + ": no such move");
                    Func<MoveSet, MoveSet> changed = family =>
                    {
                        var set = build(family);
                        var found = set.All.FirstOrDefault(m => m.id == what);
                        Assert.IsNotNull(found, change + ": no such move");
                        foreach (var hit in found.hits) Scale(hit, by);
                        return set;
                    };
                    field.SetValue(def, changed);
                    restore.Add(() => field.SetValue(def, build));
                }
            }
        }

        static void Scale(HitWindow hit, float by) => hit.dmg = Mathf.Max(1, Mathf.RoundToInt(hit.dmg * by));

        static void Run(string folder, string fights, string attacks, string waves, HashSet<string> done)
        {
            var jobs = new List<Job>();
            string plan = Env("KAGE_PLAN", string.Join("|", Env("KAGE_FOE", Kuroe.Id), Env("KAGE_GEAR", "fresh"), Env("KAGE_RAGE", "hold"), Env("KAGE_PLAYER", Usual), Env("KAGE_SEEDS", "24")));
            foreach (string settings in plan.Split(';'))
            {
                var set = settings.Split('|');
                Assert.AreEqual(5, set.Length, settings);
                var these = new List<Job>();
                foreach (string named in set[0].Split(','))
                {
                    string fight = named.Split('@')[0];
                    Assert.IsTrue(StretchData.FromStage(fight) != null || CharacterCatalog.Get(fight) != null, $"'{fight}' is neither a foe nor a road");
                    var phases = new List<int> { -1 };
                    if (named.Contains('@'))
                    {
                        string which = named.Split('@')[1];
                        phases = which == "all" ? Enumerable.Range(0, BossCatalog.Get(CharacterCatalog.Get(fight).bossId).phases.Count).ToList() : new List<int> { int.Parse(which) };
                    }
                    foreach (int phase in phases)
                        foreach (string gear in set[1].Split(','))
                            foreach (string rage in set[2].Split(','))
                                foreach (string player in set[3].Split(','))
                                    for (int seed = 0; seed < int.Parse(set[4]); seed++)
                                        these.Add(new Job { fight = fight, gear = gear, rage = rage, player = player, seed = seed, phase = phase });
                    WriteKit(folder, fight);
                }
                // seed by seed, so a run that stops early has looked at everything equally often
                jobs.AddRange(these.OrderBy(j => j.seed));
            }
            var left = jobs.Where(j => done.Add(j.Key)).ToList();
            var clock = Stopwatch.StartNew();
            double seconds = double.Parse(Env("KAGE_SECONDS", "60"), CultureInfo.InvariantCulture);
            int played = 0;
            foreach (var job in left)
            {
                if (clock.Elapsed.TotalSeconds > seconds) break;
                var r = Play(job);
                Append(fights, attacks, waves, job, r);
                played++;
            }
            string line = $"[Balance] {played} fights in {clock.Elapsed.TotalSeconds:0} s, {left.Count - played} of {jobs.Count} left.";
            var tables = jobs.Select(j => j.fight).Distinct().Select(f => Table(folder, f)).ToList();
            File.WriteAllText(Path.Combine(folder, "last-run.txt"), line + "\n");
            Debug.Log(line + "\n" + string.Join("\n", tables));
        }

        static void Append(string fights, string attacks, string waves, Job job, Result r)
        {
            string Yes(bool b) => b ? "1" : "0";
            string Phases(Func<(float lost, int frames), string> of) => string.Join("|", r.phases.OrderBy(p => p.Key).Select(p => $"{p.Key}:{of(p.Value)}"));
            var a = new StringBuilder();
            foreach (var (key, use) in r.uses.OrderBy(u => u.Key.ToString()).Select(u => (u.Key, u.Value)))
                a.Append($"{job.Key},{key.who},{key.phase},{key.move},{use.kind},{use.uses},{use.hits},{use.blocked},{use.stopped},{N(use.damage)}\n");
            File.AppendAllText(attacks, a.ToString());
            if (r.waves.Count > 0) File.AppendAllText(waves, string.Concat(r.waves.Select(w => $"{job.Key},{w.number},{w.foes},{w.ids},{N(w.frames / 60f)},{N(w.lost)},{N(w.burst)},{w.most}\n")));
            // the fight's own line last: a run that is cut off here plays the fight again
            File.AppendAllText(fights, $"{job.Key},{Yes(r.over && r.lost < 1f)},{Yes(r.over)},{N(r.frames / 60f)},{N(r.downAt / 60f)},{N(r.lost)},{N(r.foeLeft)},{N(r.foeLost)}," +
                $"{r.attacks},{r.hits},{r.blocked},{r.caught},{r.guarded},{r.foeParries},{r.evasions},{N(r.attacking / 60f)},{N(r.guarding / 60f)},{N(r.reeling / 60f)}," +
                $"{N(r.burst)},{N(r.helpless / 60f)},{N(r.together / 60f)},{r.most},{N(r.unnamed)},{Phases(p => N(p.lost))},{Phases(p => N(p.frames / 60f))}\n");
        }

        /// <summary>The moves a foe has, so that one nobody saw shows up: his own set's (docs/foe-move-sets.md) and his abilities'.</summary>
        static void WriteKit(string folder, string fight)
        {
            var road = StretchData.FromStage(fight);
            var ids = road == null ? new[] { fight } : road.Encounters.SelectMany(e => e.Waves).SelectMany(w => w).Distinct().ToArray();
            string path = Path.Combine(folder, "kit.csv");
            var lines = new HashSet<string>(File.Exists(path) ? File.ReadAllLines(path) : new[] { "who,move" });
            var root = new GameObject("Kit");
            var mode = Physics2D.simulationMode;
            try
            {
                var b = new FightBuilder(root.transform, 1, manualClock: true);
                foreach (string id in ids)
                {
                    var f = b.Spawn(CharacterCatalog.Get(id), 1, new ScriptedInput());
                    // by name: the baseline has no foes with a set of their own
                    if (f.moves.GetType().GetProperty("Own", BindingFlags.Instance | BindingFlags.Public)?.GetValue(f.moves) is IEnumerable own)
                        foreach (MoveDef m in own) lines.Add(id + "," + m.id);
                    foreach (string ability in f.Character.abilities) if (AbilityCatalog.Get(ability)?.move is { } m) lines.Add(id + "," + m.id);
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
                GameFeel.ManualClock = null;
                Physics2D.simulationMode = mode;
            }
            File.WriteAllText(path, string.Join("\n", lines) + "\n");
        }

        /// <summary>One foe's or road's figures so far, from every run with this label. Also written to its own text file.</summary>
        static string Table(string folder, string fight)
        {
            List<string[]> Rows(string file) => File.ReadLines(Path.Combine(folder, file)).Skip(1).Select(l => l.Split(',')).Where(c => c[0] == fight).ToList();
            float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
            string Spread(IEnumerable<float> of)
            {
                var v = of.ToArray();
                float mean = v.Average(), sd = v.Length < 2 ? 0f : Mathf.Sqrt(v.Sum(x => (x - mean) * (x - mean)) / (v.Length - 1));
                return $"{mean:0.00} ±{sd / Mathf.Sqrt(v.Length):0.00}";
            }
            var s = new StringBuilder($"{fight}   (± is the standard error of the mean)\n");
            s.AppendLine($"  {"gear / rage / player",-30} {"n",3} {"won",5} {"seconds",14} {"bars lost",14} {"foe left",9} {"hits",6} {"guarded",8} {"parried",8}");
            foreach (var g in Rows("fights.csv").GroupBy(c => $"{c[1]} / {c[2]} / {c[3]}{(c[4] == "-1" ? "" : " phase " + (int.Parse(c[4]) + 1))}"))
                s.AppendLine($"  {g.Key,-30} {g.Count(),3} {g.Average(c => F(c[6])),5:P0} {Spread(g.Select(c => F(c[8]))),14} {Spread(g.Select(c => F(c[10]))),14} {g.Average(c => F(c[11])),9:P0} {g.Average(c => F(c[14])),6:0.0} {g.Average(c => F(c[15])),8:0.0} {g.Average(c => F(c[16])),8:0.0}");
            foreach (var who in Rows("attacks.csv").Where(c => c[6] != "kage" && c[9] == "attack").GroupBy(c => c[6]))
            {
                float uses = who.Sum(c => F(c[10])), damage = Mathf.Max(.001f, who.Sum(c => F(c[14])));
                s.AppendLine($"  {who.Key}: {"attack",-28} {"use",6} {"lands",6} {"damage",7}");
                foreach (var m in who.GroupBy(c => c[8]).OrderByDescending(m => m.Sum(c => F(c[14]))))
                    s.AppendLine($"    {m.Key,-32} {m.Sum(c => F(c[10])) / Mathf.Max(1f, uses),6:P0} {m.Sum(c => F(c[11])) / Mathf.Max(1f, m.Sum(c => F(c[10]))),6:0.00} {m.Sum(c => F(c[14])) / damage,7:P0}");
            }
            File.WriteAllText(Path.Combine(folder, fight + ".txt"), s.ToString());
            return s.ToString();
        }
    }
}
