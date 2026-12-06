using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// One Act II sub-boss move in a headless fight with its real cues drawn (docs/act2-subbosses-vfx.md). <see cref="EffectCues.Play"/> draws nothing in
    /// edit mode, so every cue the boss plays is handed to its registered player here, into a scratch <see cref="Vfx"/> ticked by hand (<see cref="Step"/>).
    /// Kage stands still and never guards; both fighters are healed every frame. Records which effects lived (by their GameObject's name), the most
    /// effects and particles alive at once, and checks every effect mesh for non-finite vertices. Used by <see cref="ActTwoSubBossVfxTests"/> and
    /// <see cref="ActTwoMotifReviewRender"/>.
    /// </summary>
    internal sealed class ActTwoMotifRun : System.IDisposable
    {
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        static Dictionary<string, CuePlayer> _players;

        public readonly GameObject root;
        public readonly FightBuilder builder;
        public readonly FightContext context;
        public readonly Fighter kage, boss;
        public readonly Vfx vfx;
        public readonly List<(int frame, string cue)> played = new();
        /// <summary>Each effect that lived, by name: the distinct instances.</summary>
        public readonly Dictionary<string, HashSet<object>> seen = new();
        public int frame, maxLive, maxParticles;
        public string badMesh;
        readonly CueObserver _obs;
        readonly SimulationMode2D _sim;

        public ActTwoMotifRun(string bossId, float gap, float bossX = 0f)
        {
            _sim = Physics2D.simulationMode;
            root = new GameObject("ActTwoMotif_" + bossId);
            builder = new FightBuilder(root.transform, 5250, manualClock: true);
            builder.AddGround();
            kage = builder.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput());
            boss = builder.Spawn(CharacterCatalog.Get(bossId), 1, new ScriptedInput());
            context = builder.Build();
            context.Begin();
            kage.ResetForRound(bossX - gap, 1f); kage.BeginFight();
            boss.ResetForRound(bossX, -1f); boss.BeginFight();
            builder.Loop.StepHeadless();

            var vgo = new GameObject("MotifVfx");
            vgo.transform.SetParent(root.transform, false);
            vfx = vgo.AddComponent<Vfx>();
            typeof(Vfx).GetMethod("Awake", Any).Invoke(vfx, null);
            Vfx.I = vfx;

            _players ??= (Dictionary<string, CuePlayer>)typeof(EffectCues).GetField("Players", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
            _obs = (string id, Vector2 pos, in CueArgs a) =>
            {
                if (a.owner != boss) return;
                played.Add((frame, id));
                if (_players.TryGetValue(id, out var p)) p(pos, a);
            };
            EffectCues.Played += _obs;
        }

        public IList Live => (IList)typeof(Vfx).GetField("_live", Any).GetValue(vfx);

        /// <summary>True once Akari's petal particle system has been made: nothing of the sub-bosses' may make it.</summary>
        public bool PetalsMade => typeof(Vfx).GetField("_petals", Any).GetValue(vfx) != null;

        /// <summary>One fight frame and one frame of effects.</summary>
        public void Step()
        {
            builder.Loop.StepHeadless();
            frame++;
            kage.health = kage.maxHealth;
            boss.health = boss.maxHealth;
            ChainVisual.LineOf(boss.rig)?.Refresh();
            Tick(1f / 60f);
            Observe();
        }

        /// <summary>Steps until the boss's move ends (or <paramref name="max"/> frames).</summary>
        public void PlayOut(int max = 240)
        {
            for (int i = 0; i < max; i++)
            {
                Step();
                if (i > 2 && !boss.IsAttacking && context.Projectiles.Count == 0) break;
            }
        }

        /// <summary>The bounds of every live effect named <paramref name="name"/> that drew something this frame.</summary>
        public List<Bounds> Drawn(string name)
        {
            var r = new List<Bounds>();
            foreach (var (_, b) in DrawnEach(name)) r.Add(b);
            return r;
        }

        /// <summary>Each live effect named <paramref name="name"/> that drew something this frame, with its bounds.</summary>
        public List<(object fx, Bounds b)> DrawnEach(string name)
        {
            var r = new List<(object, Bounds)>();
            foreach (var fx in Live)
            {
                var go = (GameObject)fx.GetType().GetField("go", Any).GetValue(fx);
                if (go == null || go.name != name) continue;
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                    if (mf.sharedMesh != null && mf.sharedMesh.vertexCount > 0) r.Add((fx, mf.sharedMesh.bounds));
            }
            return r;
        }

        /// <summary>How many distinct effects named <paramref name="name"/> have lived.</summary>
        public int Count(string name) => seen.TryGetValue(name, out var s) ? s.Count : 0;

        void Observe()
        {
            var live = Live;
            maxLive = Mathf.Max(maxLive, live.Count);
            int particles = 0;
            foreach (var ps in vfx.GetComponentsInChildren<ParticleSystem>()) particles += ps.particleCount;
            maxParticles = Mathf.Max(maxParticles, particles);
            foreach (var fx in live)
            {
                var go = (GameObject)fx.GetType().GetField("go", Any).GetValue(fx);
                if (go == null) continue;
                if (!seen.TryGetValue(go.name, out var set)) seen[go.name] = set = new HashSet<object>();
                set.Add(fx);
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                {
                    if (mf.sharedMesh == null) continue;
                    foreach (var p in mf.sharedMesh.vertices)
                        if (!float.IsFinite(p.x) || !float.IsFinite(p.y)) { badMesh ??= go.name + " at frame " + frame; break; }
                }
            }
        }

        /// <summary>One frame of <see cref="Vfx"/> by hand (its Update needs Play mode): every live effect's clock and Tick, the expired destroyed at once, the particles simulated.</summary>
        public void Tick(float dt)
        {
            var live = Live;
            var fxType = typeof(Vfx).GetNestedType("Fx", BindingFlags.NonPublic);
            FieldInfo tF = fxType.GetField("t"), lifeF = fxType.GetField("life"), goF = fxType.GetField("go");
            for (int i = live.Count - 1; i >= 0; i--)
            {
                if (i >= live.Count) continue;
                var fx = live[i];
                float t = (float)tF.GetValue(fx) + dt, life = (float)lifeF.GetValue(fx);
                tF.SetValue(fx, t);
                if (t >= life)
                {
                    var go = (GameObject)goF.GetValue(fx);
                    live.RemoveAt(i);
                    if (go != null) Object.DestroyImmediate(go);
                    else fx.GetType().GetMethod("Kill", Any).Invoke(fx, null);
                    continue;
                }
                fx.GetType().GetMethod("Tick", Any).Invoke(fx, new object[] { t / life });
            }
            foreach (var ps in vfx.GetComponentsInChildren<ParticleSystem>()) ps.Simulate(dt, false, false, false);
        }

        public void Dispose()
        {
            EffectCues.Played -= _obs;
            if (root != null) Object.DestroyImmediate(root);
            Vfx.I = null;
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _sim;
        }
    }
}
