using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// One Act II sub-boss move in a headless fight with its real cues drawn (docs/act2-subbosses-vfx.md). <see cref="EffectCues.Play"/> draws nothing in
    /// edit mode, so every cue the boss plays is handed to its registered player here, into a scratch <see cref="Vfx"/> ticked by hand (<see cref="Step"/>).
    /// Kage stands still and never guards; both fighters are healed every frame. Records which effects lived (by name), the most effects and particles
    /// alive at once, and checks every effect mesh for non-finite vertices. Used by <see cref="ActTwoSubBossVfxTests"/> and
    /// <see cref="ActTwoMotifReviewRender"/>.
    /// <para>
    /// <see cref="Vfx"/> keeps two kinds of effect: whole objects in its live list (stars, ghosts) and dynamic ribbons, which it batches by material and
    /// sorting order into shared meshes. Both are ticked here; a batched effect is found by the name it was made with, and its bounds are probed by
    /// building it alone into a scratch ribbon.
    /// </para>
    /// <para>
    /// The headless fight leaves out what the game shows of a blow that lands or is guarded (<see cref="CombatLook.Hit"/>, <see cref="CombatLook.Block"/>)
    /// and the cut that follows the blade (<see cref="CombatLook.Trail"/>). With <c>contacts</c> both are shown here too. Whatever is as large as scenery
    /// comes only with a blow that has landed (the owner, 2026-12-25), so a test about such a piece needs them.
    /// </para>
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
        /// <summary>How many of the boss's blows have landed on Kage.</summary>
        public int landed;
        public string badMesh;
        readonly CueObserver _obs;
        readonly SimulationMode2D _sim;
        readonly bool _contacts;
        readonly WeaponTrail _trail;
        Ribbon _probe;

        public ActTwoMotifRun(string bossId, float gap, float bossX = 0f, bool contacts = false)
        {
            _contacts = contacts;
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
            boss.onHit += OnHit;
            if (!contacts) return;
            SampledTrail.TestClock = () => frame / 60f;
            _trail = boss.Look?.Trail(boss, TrailSlot.Blade, root.transform, Vfx.Order);
        }

        // What Fighter.OnHitResolved shows of a blow in the game. A throw shows its own.
        void OnHit(Fighter by, Fighter to, HitInfo info, HitResult result)
        {
            if (result == HitResult.Hit) landed++;
            if (!_contacts || by.Look == null || info.window < 0 && info.origin == HitOrigin.Melee) return;
            var dir = (Vector2)typeof(Fighter).GetMethod("ImpactDirection", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { info, by.facing });
            if (result == HitResult.Hit) by.Look.Hit(by, info.contact, dir, info.w, info.crit);
            else if (result == HitResult.Blocked) by.Look.Block(by, info.contact, dir, info.w);
        }

        // The blade's trail, as Fighter.UpdateTrails feeds it on the rig.
        void TickTrail()
        {
            if (_trail == null) return;
            bool open = false;
            if (boss.IsAttacking && boss.move != null)
                foreach (var e in boss.move.fx) open |= e.kind == FxKind.TrailBlade && boss.moveFrame >= e.from && boss.moveFrame <= e.to;
            _trail.Tick(open, boss.rig.World(B.Sword, boss.BladeBaseLocal), boss.rig.World(B.Sword, boss.BladeTipLocal));
        }

        /// <summary>The whole-object effects alive now (stars, ghosts); <see cref="LiveCount"/> also counts the batched ribbons.</summary>
        public IList Live => (IList)typeof(Vfx).GetField("_live", Any).GetValue(vfx);

        /// <summary>Every effect alive now: whole objects and batched ribbons.</summary>
        public int LiveCount
        {
            get
            {
                int n = Live.Count;
                foreach (var items in BatchItems()) n += items.Count;
                return n;
            }
        }

        /// <summary>The item lists of <see cref="Vfx"/>'s ribbon batches (empty when it does not batch).</summary>
        IEnumerable<IList> BatchItems()
        {
            var list = typeof(Vfx).GetField("_dynBatchList", Any)?.GetValue(vfx) as IList;
            if (list == null) yield break;
            foreach (var batch in list)
                if (batch.GetType().GetField("items", Any)?.GetValue(batch) is IList items) yield return items;
        }

        IEnumerable<Ribbon> BatchRibbons()
        {
            var list = typeof(Vfx).GetField("_dynBatchList", Any)?.GetValue(vfx) as IList;
            if (list == null) yield break;
            foreach (var batch in list)
                if (batch.GetType().GetField("rib", Any)?.GetValue(batch) is Ribbon rib) yield return rib;
        }

        static string NameOf(object fx) => fx.GetType().GetField("name", Any)?.GetValue(fx) as string;

        /// <summary>
        /// True once Akari's petal particle system has been made: nothing of the sub-bosses' may make it. Read from its field while <see cref="Vfx"/> keeps
        /// one, else from any particle system named for petals under the scratch Vfx.
        /// </summary>
        public bool PetalsMade
        {
            get
            {
                var field = typeof(Vfx).GetField("_petals", Any);
                if (field != null) return field.GetValue(vfx) != null;
                foreach (var ps in vfx.GetComponentsInChildren<ParticleSystem>(true))
                    if (ps.name.IndexOf("Petal", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
                return false;
            }
        }

        /// <summary>One fight frame and one frame of effects.</summary>
        public void Step()
        {
            builder.Loop.StepHeadless();
            frame++;
            kage.health = kage.maxHealth;
            boss.health = boss.maxHealth;
            ChainVisual.LineOf(boss.rig)?.Refresh();
            TickTrail();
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
            foreach (var items in BatchItems())
                foreach (var fx in items)
                {
                    if (NameOf(fx) != name) continue;
                    var b = Probe(fx);
                    if (b.HasValue) r.Add((fx, b.Value));
                }
            return r;
        }

        /// <summary>Builds one batched effect alone at its current age into a scratch ribbon: its bounds, or null if it drew nothing.</summary>
        Bounds? Probe(object fx)
        {
            var type = fx.GetType();
            float t = (float)type.GetField("t", Any).GetValue(fx), life = (float)type.GetField("life", Any).GetValue(fx);
            if (t >= life) return null;
            var build = (System.Action<Ribbon, float>)type.GetField("build", Any).GetValue(fx);
            _probe ??= new Ribbon("MotifProbe", root.transform, MeshKit.Additive, 0);
            _probe.renderer.enabled = false;
            _probe.Begin();
            build(_probe, t / life);
            _probe.End();
            return _probe.Count > 0 ? _probe.mesh.bounds : (Bounds?)null;
        }

        /// <summary>How many distinct effects named <paramref name="name"/> have lived.</summary>
        public int Count(string name) => seen.TryGetValue(name, out var s) ? s.Count : 0;

        void Observe()
        {
            maxLive = Mathf.Max(maxLive, LiveCount);
            int particles = 0;
            foreach (var ps in vfx.GetComponentsInChildren<ParticleSystem>()) particles += ps.particleCount;
            maxParticles = Mathf.Max(maxParticles, particles);
            foreach (var fx in Live)
            {
                var go = (GameObject)fx.GetType().GetField("go", Any).GetValue(fx);
                if (go == null) continue;
                Saw(go.name, fx);
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>()) CheckMesh(mf.sharedMesh, go.name);
            }
            foreach (var items in BatchItems())
                foreach (var fx in items)
                {
                    string n = NameOf(fx);
                    if (n != null) Saw(n, fx);
                }
            foreach (var rib in BatchRibbons()) CheckMesh(rib.mesh, rib.mesh.name);
        }

        void Saw(string name, object fx)
        {
            if (!seen.TryGetValue(name, out var set)) seen[name] = set = new HashSet<object>();
            set.Add(fx);
        }

        void CheckMesh(Mesh mesh, string what)
        {
            if (mesh == null || badMesh != null) return;
            foreach (var p in mesh.vertices)
                if (!float.IsFinite(p.x) || !float.IsFinite(p.y)) { badMesh = what + " at frame " + frame; return; }
        }

        /// <summary>
        /// One frame of <see cref="Vfx"/> by hand (its Update needs Play mode): every live effect's clock and Tick, the expired destroyed at once, every
        /// batched ribbon's clock advanced and the batches rebuilt, the particles simulated.
        /// </summary>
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
            foreach (var items in BatchItems())
                for (int i = items.Count - 1; i >= 0; i--)
                {
                    var fx = items[i];
                    float t = (float)tF.GetValue(fx) + dt, life = (float)lifeF.GetValue(fx);
                    tF.SetValue(fx, t);
                    if (t >= life) items.RemoveAt(i);
                }
            typeof(Vfx).GetMethod("FlushDynBatches", Any)?.Invoke(vfx, null);
            foreach (var ps in vfx.GetComponentsInChildren<ParticleSystem>()) ps.Simulate(dt, false, false, false);
        }

        public void Dispose()
        {
            EffectCues.Played -= _obs;
            _trail?.Dispose();
            if (_contacts) SampledTrail.TestClock = null;
            if (root != null) Object.DestroyImmediate(root);
            Vfx.I = null;
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _sim;
        }
    }
}
