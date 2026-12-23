using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>What a hazard is (ADR-0007): data only. Skyfall, Storm Break's shock, Storm Fist's shock.</summary>
    public sealed class HazardDef
    {
        /// <summary>Event MoveId: "skyfall", "stormBreak.shock", "garan.stormFist.shock".</summary>
        public string id;
        /// <summary>Frames the ground mark shows with no hit.</summary>
        public int telegraphFrames;
        /// <summary>
        /// The strike belongs to a frame of the move that lays it (Storm Fist's shock with the slam): the telegraph is counted in the move's frames, so a
        /// boss that plays its moves faster (<see cref="PhaseDef.moveRateMul"/>) still strikes with the blow. Off: telegraphFrames is fight frames.
        /// </summary>
        public bool withMove;
        /// <summary>
        /// The strike is the move's own blow meeting the ground, so it never comes when its owner is knocked out of that move first: struck,
        /// thrown, or stopped by a parry. Off: once laid, the hazard goes on by itself (a bolt that has been called).
        /// </summary>
        public bool endsWithMove;
        /// <summary>
        /// For this many of the first frames the hazard follows its owner's current target along the floor (SAN-107: Skyfall's mark follows Kage while the
        /// storm gathers, then locks). 0 = it stays where it was laid.
        /// </summary>
        public int followFrames;
        /// <summary>Active frames after the telegraph.</summary>
        public int strikeFrames = 1;
        /// <summary>The box on the floor, metres (width, height); it stands on the ground point.</summary>
        public Vector2 size;
        /// <summary>Unblockable unless set otherwise. Knockback x points away from the hazard's centre.</summary>
        public HitWindow hit = new() { level = HitLevel.Unblockable };
        public string telegraphCue = "VFX_Kage_HazardTelegraph";
        public string strikeCue = "VFX_Kage_HazardStrike";

        // ---- Akari's petal fields (docs/akari-fans-combat.md, ADR-0013). Each is off by default, so every other hazard strikes as before. ----
        /// <summary>During the strike a target can be hit again every this many frames (a storm column's 0.25 s ticks). 0: once per target.</summary>
        public int tickFrames;
        /// <summary>Metres per second the box travels from its first frame; x along the direction it was laid with (a petal tornado). Zero: it stays.</summary>
        public Vector2 drift;
        /// <summary>A drifting box ends once its centre is this many metres past a wall (the tornado's 60 px). Negative: never.</summary>
        public float wallSlack = -1f;
        /// <summary>
        /// A trap (Withered Bloom): after the telegraph (its arming) it waits up to <see cref="waitFrames"/> for a target whose centre comes within this
        /// many metres of its own, then strikes; left untouched it withers away. 0: strikes as soon as the telegraph is over.
        /// </summary>
        public float triggerHalfWidth;
        public int waitFrames;
        /// <summary>The box delivers no hit: <see cref="touch"/> runs for each fighter inside on every strike frame instead (poison mist).</summary>
        public bool noHit;
        public System.Action<Hazard, Fighter> touch;
        /// <summary>Gameplay told a hit landed or was guarded (poison on an unguarded blow): the hazard, the target and what the hit did.</summary>
        public System.Action<Hazard, IHittable, HitResult> onHit;
        /// <summary>Called once when the hazard runs out on its own (a storm leaving mist); not when it is cleared away (<see cref="Hazard.Kill"/>).</summary>
        public System.Action<Hazard> onEnd;
        /// <summary>The strike cue rides the hazard (<see cref="CueArgs.follow"/>) and is told the strike's length (<see cref="CueArgs.seconds"/>): a look that lasts.</summary>
        public bool strikeFollows;
    }

    public enum HazardPhase { Telegraph, Strike, Done }

    /// <summary>
    /// An area that warns, then strikes (ADR-0007): a trigger box on the Hazard layer that the fight loop
    /// ticks. For <see cref="HazardDef.telegraphFrames"/> it only shows its ground mark. Then, for
    /// <see cref="HazardDef.strikeFrames"/>, each frame it overlaps its box against the Hurtbox layer and
    /// delivers a hit to each target inside, once per target. A fighter who left the box isn't hit. It
    /// never hits its owner or the owner's team.
    /// </summary>
    public sealed class Hazard : MonoBehaviour, IHasOwner
    {
        public Fighter Owner { get; private set; }
        public HazardDef Def { get; private set; }
        public FightContext Ctx { get; private set; }
        public HazardPhase Phase { get; private set; }
        public bool Alive => Phase != HazardPhase.Done;
        public int Age { get; private set; }
        /// <summary>Fight frames this one warns for: the def's, or fewer when the move that laid it plays faster (<see cref="HazardDef.withMove"/>).</summary>
        public int TelegraphFrames { get; private set; }
        /// <summary>The floor box in world space.</summary>
        public Vector2 Centre { get; private set; }
        /// <summary>+1 or -1: the way a drifting hazard travels (the direction it was laid with).</summary>
        public float Dir { get; private set; } = 1f;
        /// <summary>Anything the hazard's maker keeps on it (which trap set, which storm field).</summary>
        [System.NonSerialized] public object Tag;
        /// <summary>True once its strike has started (a trap that went off, against one that withered unstepped-on).</summary>
        public bool Struck => _strikeAt >= 0;
        /// <summary>Scales this one's <see cref="HazardDef.drift"/> from now on (Akari's Crimson Gale speeds her tornado). 1: the def's speed.</summary>
        [System.NonSerialized] public float DriftScale = 1f;
        /// <summary>True while an armed trap waits for a target (its telegraph over, its strike not started): <see cref="Spring"/> can set it off.</summary>
        public bool Armed => Def != null && Def.triggerHalfWidth > 0f && _strikeAt < 0 && Phase != HazardPhase.Done && Age > TelegraphFrames;

        readonly List<IHittable> _log = new();
        readonly Dictionary<IHittable, int> _lastHit = new();
        int _strikeAt = -1;
        MoveDef _laidBy;
        bool _sprung;

        /// <summary>
        /// Sets off an <see cref="Armed"/> trap on its next frame whether or not a target is near (Akari's Crimson Gale springs her seals). False when
        /// it is not armed (still arming, already struck or gone, or not a trap).
        /// </summary>
        public bool Spring()
        {
            if (!Armed) return false;
            _sprung = true;
            return true;
        }
        static readonly List<Hurtbox> BoxTmp = new();
        static readonly List<IHittable> TargetTmp = new();

        /// <summary>Creates a hazard standing on <paramref name="groundPoint"/>; the telegraph starts at once.</summary>
        public static Hazard Spawn(FightContext ctx, Fighter owner, HazardDef def, Vector2 groundPoint) => Spawn(ctx, owner, def, groundPoint, def.telegraphFrames);

        /// <summary>The same with its own telegraph, in fight frames (<see cref="HazardDef.withMove"/>).</summary>
        public static Hazard Spawn(FightContext ctx, Fighter owner, HazardDef def, Vector2 groundPoint, int telegraph) => Spawn(ctx, owner, def, groundPoint, telegraph, 1f);

        /// <summary>The same, travelling along <paramref name="dir"/> (+1 right, -1 left) when the def drifts (<see cref="HazardDef.drift"/>).</summary>
        public static Hazard Spawn(FightContext ctx, Fighter owner, HazardDef def, Vector2 groundPoint, int telegraph, float dir)
        {
            var go = new GameObject("Hazard_" + def.id) { layer = PhysicsLayers.Hazard };
            go.transform.SetParent(owner.transform.parent, false);    // the fight root
            go.transform.position = groundPoint;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = def.size;
            col.offset = new Vector2(0f, def.size.y * 0.5f);
            var h = go.AddComponent<Hazard>();
            h.Dir = dir >= 0f ? 1f : -1f;
            h.Init(ctx, owner, def, groundPoint, telegraph);
            return h;
        }

        void Init(FightContext ctx, Fighter owner, HazardDef def, Vector2 ground, int telegraph)
        {
            TelegraphFrames = telegraph;
            Ctx = ctx; Owner = owner; Def = def;
            _laidBy = def.endsWithMove && owner != null ? owner.move : null;
            Centre = ground + new Vector2(0f, def.size.y * 0.5f);
            Phase = telegraph > 0 ? HazardPhase.Telegraph : HazardPhase.Strike;
            ctx.Hazards.Add(this);
            EffectCues.Play(def.telegraphCue, ground, new CueArgs
            {
                owner = owner, scale = 1f, follow = transform, size = def.size, seconds = telegraph / 60f,
            });
        }

        void OnDestroy() => Ctx?.Hazards.Remove(this);

        /// <summary>
        /// One fight-loop frame. Under the world time scale (SAN-92) a hazard its owner doesn't keep at full speed only
        /// counts (telegraph, strike) on the slowed world's frames.
        /// </summary>
        public void Tick()
        {
            if (Phase == HazardPhase.Done) return;
            if (!Ctx.Clock.Advances(Owner)) return;
            if (_laidBy != null && _strikeAt < 0 && (!Owner.IsAttacking || Owner.move != _laidBy)) { Kill(); return; }
            Age++;
            if (Age <= Def.followFrames && Owner != null && Owner.TryHazardFollowX(out float fx)) MoveTo(fx);
            if (Def.drift != Vector2.zero && Drift()) return;
            if (_strikeAt < 0)
            {
                int telegraph = TelegraphFrames;
                if (Age <= telegraph) return;
                if (Def.triggerHalfWidth > 0f && !_sprung && !TargetNear())
                {
                    if (Age > telegraph + Def.waitFrames) Finish(true);     // a trap nobody stepped on withers away
                    return;
                }
                _strikeAt = Age;
                Phase = HazardPhase.Strike;
                var args = new CueArgs { owner = Owner, scale = 1f, size = Def.size, dir = new Vector2(Dir, 0f) };
                if (Def.strikeFollows) { args.follow = transform; args.seconds = Def.strikeFrames / 60f; }
                EffectCues.Play(Def.strikeCue, transform.position, args);
            }
            Strike();
            if (Age >= _strikeAt + Def.strikeFrames - 1) Finish(true);
        }

        /// <summary>Clears the hazard away at once (its owner fell, a phase changed, the fight ended): no <see cref="HazardDef.onEnd"/>.</summary>
        public void Kill()
        {
            if (Phase != HazardPhase.Done) Finish(false);
        }

        /// <summary>A drifting hazard's step along the floor; true when it went past a wall's slack and ended.</summary>
        bool Drift()
        {
            float dt = Time.fixedDeltaTime * Mathf.Max(0f, Ctx.Clock.ScaleFor(Owner));
            Vector2 at = (Vector2)transform.position + new Vector2(Def.drift.x * Dir, Def.drift.y) * (dt * DriftScale);
            transform.position = new Vector3(at.x, at.y, transform.position.z);
            Centre = at + new Vector2(0f, Def.size.y * 0.5f);
            if (Def.wallSlack < 0f) return false;
            var b = Ctx.Bounds;
            if (at.x <= b.Right + Def.wallSlack && at.x >= b.Left - Def.wallSlack) return false;
            Finish(true);
            return true;
        }

        /// <summary>A trap's trigger: an enemy fighter's centre within <see cref="HazardDef.triggerHalfWidth"/> of the trap, on the floor.</summary>
        bool TargetNear()
        {
            foreach (var f in Ctx.Fighters)
            {
                if (f == null || !ExternalHit.CanTarget(Owner, f) || f.state == FState.KO) continue;
                if (Mathf.Abs(f.Pos.x - Centre.x) <= Def.triggerHalfWidth && f.Pos.y < Def.size.y) return true;
            }
            return false;
        }

        void MoveTo(float x)
        {
            transform.position = new Vector3(x, transform.position.y, transform.position.z);
            Centre = new Vector2(x, Centre.y);
        }

        /// <summary>Whether <paramref name="t"/> can be struck on this frame: once per strike, or again after <see cref="HazardDef.tickFrames"/>.</summary>
        bool Ready(IHittable t)
        {
            if (Def.tickFrames <= 0) return !_log.Contains(t);
            return !_lastHit.TryGetValue(t, out int at) || Age - at >= Def.tickFrames;
        }

        void Strike()
        {
            Hurtbox.SyncAll();
            Hurtbox.OverlapBox(ExternalHit.PhysicsOf(Ctx), Centre, Def.size, BoxTmp);
            ExternalHit.OrderedTargets(Ctx, BoxTmp, TargetTmp);
            var targets = new List<IHittable>(TargetTmp);
            var inside = new List<Hurtbox>(BoxTmp);
            foreach (var t in targets)
            {
                if (!ExternalHit.CanTarget(Owner, t)) continue;
                if (Def.noHit)
                {
                    if (t is Fighter tf) Def.touch?.Invoke(this, tf);
                    continue;
                }
                if (!Ready(t)) continue;
                Hurtbox best = null;
                foreach (var b in inside) if (ReferenceEquals(b.Owner, t) && (best == null || b.Index < best.Index)) best = b;
                if (best == null) continue;
                Vector2 pos = best.Centre;
                float away = pos.x >= Centre.x ? 1f : -1f;
                var w = Def.hit;
                var info = new HitInfo
                {
                    attacker = Owner, w = w, dmg = w.dmg <= 0 ? 0 : DamageCalc.For(Owner, t, w.dmg, false, false),     // 0: a knockback-only shockwave (Raikon's phase shifts)
                    kb = new Vector2(w.kb.x * away, w.kb.y), zone = best.Zone, contact = pos,
                    moveId = Def.id, window = -1, origin = HitOrigin.Hazard,
                };
                var outcome = ExternalHit.Deliver(Owner, t, info, out var result);
                if (outcome == ExternalHit.Outcome.Missed) continue;
                _log.Add(t);
                _lastHit[t] = Age;
                Def.onHit?.Invoke(this, t, result);
            }
        }

        void Finish(bool ranOut)
        {
            Phase = HazardPhase.Done;
            Ctx.Hazards.Remove(this);
            if (ranOut) Def.onEnd?.Invoke(this);
            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);      // an EditMode test ticking it outside play mode (as Projectile)
        }

        // ---- placeholder cues ----
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void RegisterCues()
        {
            EffectCues.Register("VFX_Kage_HazardTelegraph", PlayTelegraph);
            EffectCues.Register("VFX_Kage_HazardStrike", PlayStrike);
        }

        /// <summary>A pulsing red mark on the floor, as wide as the box, that lasts as long as the telegraph.</summary>
        internal static void PlayTelegraph(Vector2 pos, in CueArgs a)
        {
            if (a.follow == null) return;
            var mark = new GameObject("TelegraphMark");
            mark.transform.SetParent(a.follow, false);
            mark.transform.localPosition = Vector3.zero;
            var look = mark.AddComponent<HazardMark>();
            look.Init(a.size.x, Mathf.Max(0.05f, a.seconds), a.tint ?? new Color(0.9f, 0.12f, 0.1f));
        }

        internal static void PlayStrike(Vector2 pos, in CueArgs a)
        {
            Color c = a.tint ?? (a.owner != null ? a.owner.fxMain : Color.white);
            Vfx.I.Shockwave(pos + Vector2.up * 0.03f, Mathf.Max(0.6f, a.size.x * 0.5f), c);
            Vfx.I.Dust(pos, Mathf.Max(0.8f, a.size.x * 0.6f), 0f);
            GameFeel.Shake(0.2f);
        }
    }

    /// <summary>The placeholder ground mark of a hazard's telegraph: a flat strip that pulses faster as the strike nears.</summary>
    public sealed class HazardMark : MonoBehaviour
    {
        MeshRenderer _r;
        Mesh _mesh;
        Color _c;
        float _life, _t;
        MaterialPropertyBlock _mpb;      // made in Init: Unity forbids creating one in a MonoBehaviour's field initializer (SAN-104 found it)

        public void Init(float width, float seconds, Color c)
        {
            _life = seconds; _c = c;
            _mpb = new MaterialPropertyBlock();
            _mesh = new Mesh { name = "HazardMark" };
            float h = 0.07f, hw = width * 0.5f;
            _mesh.vertices = new[] { new Vector3(-hw, 0f), new Vector3(hw, 0f), new Vector3(hw, h), new Vector3(-hw, h) };
            _mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            var cols = new Color[4];
            for (int i = 0; i < 4; i++) cols[i] = MeshKit.L(Color.white);
            _mesh.colors = cols;
            _r = MeshKit.MakeRenderer("Mark", transform, _mesh, MeshKit.Alpha, Vfx.Order - 10);
            Apply(0f);
        }

        void Update()
        {
            _t += Time.deltaTime;
            Apply(Mathf.Clamp01(_t / _life));
        }

        void Apply(float u)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(_t * Mathf.Lerp(10f, 34f, u));
            _mpb.SetColor("_Color", new Color(_c.r, _c.g, _c.b, Mathf.Lerp(0.25f, 0.8f, pulse) * Mathf.Lerp(0.6f, 1f, u)));
            _r.SetPropertyBlock(_mpb);
        }

        void OnDestroy() { if (_mesh != null) Destroy(_mesh); }
    }
}
