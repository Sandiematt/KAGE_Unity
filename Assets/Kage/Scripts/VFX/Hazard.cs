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

        // ---- more for the two acts' bosses. Each is off by default, so every other hazard strikes as before. ----
        /// <summary>The box delivers no hit: <see cref="touch"/> runs for each fighter inside on every strike frame instead (Sayo's needles).</summary>
        public bool noHit;
        public System.Action<Hazard, Fighter> touch;
        /// <summary>Gameplay told a hit landed or was guarded (the sign of a burst that has struck): the hazard, the target and what the hit did.</summary>
        public System.Action<Hazard, IHittable, HitResult> onHit;
        /// <summary>Asked before a hit is delivered (Akari's heart of ten spares whoever stands on Ivory ground); false passes that target by this frame. Null: any.</summary>
        public System.Func<Hazard, IHittable, bool> canHit;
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
        /// <summary>Anything the hazard's maker keeps on it (whom it has already shaken).</summary>
        [System.NonSerialized] public object Tag;
        /// <summary>True once its strike has started.</summary>
        public bool Struck => _strikeAt >= 0;

        readonly List<IHittable> _log = new();
        int _strikeAt = -1;
        MoveDef _laidBy;
        static readonly List<Hurtbox> BoxTmp = new();
        static readonly List<IHittable> TargetTmp = new();

        /// <summary>Creates a hazard standing on <paramref name="groundPoint"/>; the telegraph starts at once.</summary>
        public static Hazard Spawn(FightContext ctx, Fighter owner, HazardDef def, Vector2 groundPoint) => Spawn(ctx, owner, def, groundPoint, def.telegraphFrames);

        /// <summary>The same with its own telegraph, in fight frames (<see cref="HazardDef.withMove"/>).</summary>
        public static Hazard Spawn(FightContext ctx, Fighter owner, HazardDef def, Vector2 groundPoint, int telegraph)
        {
            var go = new GameObject("Hazard_" + def.id) { layer = PhysicsLayers.Hazard };
            go.transform.SetParent(owner.transform.parent, false);    // the fight root
            go.transform.position = groundPoint;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = def.size;
            col.offset = new Vector2(0f, def.size.y * 0.5f);
            var h = go.AddComponent<Hazard>();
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
                owner = owner, scale = 1f, follow = transform, size = def.size, seconds = telegraph / 60f, window = def.hit,
                noGuard = def.hit != null && (def.hit.unguardable || def.hit.level == HitLevel.Unblockable),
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
            if (_strikeAt < 0)
            {
                int telegraph = TelegraphFrames;
                if (Age <= telegraph) return;
                _strikeAt = Age;
                Phase = HazardPhase.Strike;
                var args = new CueArgs { owner = Owner, scale = 1f, size = Def.size, dir = Vector2.right, window = Def.hit };
                EffectCues.Play(Def.strikeCue, transform.position, args);
            }
            Strike();
            if (Age >= _strikeAt + Def.strikeFrames - 1) Finish();
        }

        /// <summary>Clears the hazard away at once (its owner fell, a phase changed, the fight ended).</summary>
        public void Kill()
        {
            if (Phase != HazardPhase.Done) Finish();
        }

        void MoveTo(float x)
        {
            float y = transform.position.y;
            if (Ctx.Floors != null) y = Owner.HazardFloor(x, true);          // it follows him from floor to floor
            transform.position = new Vector3(x, y, transform.position.z);
            Centre = new Vector2(x, Ctx.Floors != null ? y + Def.size.y * 0.5f : Centre.y);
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
                if (_log.Contains(t) || Def.canHit != null && !Def.canHit(this, t)) continue;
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
                Def.onHit?.Invoke(this, t, result);
            }
        }

        void Finish()
        {
            Phase = HazardPhase.Done;
            Ctx.Hazards.Remove(this);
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

        /// <summary>
        /// A pulsing red mark on the floor, as wide as the box, that lasts as long as the telegraph. A fighter's own look may draw its own instead
        /// (<see cref="CombatLook.Telegraph"/>).
        /// </summary>
        internal static void PlayTelegraph(Vector2 pos, in CueArgs a)
        {
            if (a.follow == null) return;
            if (a.owner != null && a.owner.Look != null && a.owner.Look.Telegraph(a.owner, pos, a)) return;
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
