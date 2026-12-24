using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Raikon's signature combat look (2026-11-29, owner: "I need to see those VFX effects more"): before it every ordinary blow of his played the
    /// generic hit spark, so the lightning only showed on his rarer abilities. Now every blade path and every contact carries his storm, grown by phase
    /// (docs/raikon-ascendant-vfx.md, "Combat look"):
    /// <list type="bullet">
    /// <item><b>Pure Samurai</b>: steel and warm metal only (no lightning in phase 1): a hot contact star, a fan of metal sparks, a crimson cut.</item>
    /// <item><b>Storm Blade</b>: crimson lightning forks off each contact along the blow, arcs crawl the guard, a lightning line runs beside the blade's path.</item>
    /// <item><b>Lightning Ascendant</b>: a shock ring, a second fork into the floor, scorch under heavy blows, a thicker re-struck line.</item>
    /// </list>
    /// Value layering throughout: white-hot core, crimson body, blood-black residue (the Lightning Ascendant palette, Vfx.Lightning.cs).
    /// The steel colour stays the blockable tell's alone: none of this uses it.
    /// </summary>
    public sealed class RaikonLook : CombatLook
    {
        static readonly Color Metal = new(1f, 0.86f, 0.7f, 1f);

        public override bool SpriteTrail => true;

        public override WeaponTrail Trail(Fighter f, TrailSlot slot, Transform parent, int order) =>
            slot == TrailSlot.Blade ? new RaikonBladeTrail(parent, order, f) : null;

        /// <summary>Every blow he throws with Kage in close: its close-quarters effect, in every phase (<see cref="RaikonAscendant.CloseStrike"/>).</summary>
        public override void Strike(Fighter a, HitWindow w) => RaikonAscendant.CloseStrike(a, w);

        public override bool Hit(Fighter a, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            var v = Vfx.I;
            if (v == null) return false;
            int phase = RaikonAscendant.PhaseOf(a);
            bool heavy = w.heavy || crit;
            float s = heavy ? 1.3f : 1f;
            Vector2 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right;
            Vector2 n = new(-d.y, d.x);

            // contact: the cut itself in his colours, a white-hot star on the point of contact
            v.HitBurst(p, d, heavy ? 1.35f : 0.95f, w.sword, Vfx.Crimson, Vfx.HotWhite, Vfx.BloodBlack, heavy);
            v.Star(p, (0.3f + 0.12f * Mathf.Min(phase, 2)) * s, Color.white, phase == 0 ? Metal : Vfx.Crimson);
            if (heavy) v.LensStreak(p, 1.1f + 0.4f * Mathf.Min(phase, 2), phase == 0 ? Metal : Vfx.Crimson, 0.16f, KMath.Ang(n), 0.014f);

            if (phase == 0)
            {
                // pure samurai: warm metal sparks thrown along the blow, no lightning
                for (int i = 0; i < 9; i++)
                    v.Spark(p, (d * Random.Range(2.5f, 6f) + n * Random.Range(-2.2f, 2.2f)) * s, i % 3 == 0 ? Color.white : Metal, 0.024f, Random.Range(0.16f, 0.32f));
            }
            else
            {
                // the storm: crimson lightning forks off along the blow, arcs crackle round the contact
                Vector2 end = p + (d * (0.9f + 0.35f * phase) + n * Random.Range(-0.25f, 0.25f)) * s;
                v.Bolt(p - d * 0.15f, end, 0.03f * s, 0.2f, Vfx.Crimson, 10, -1f, Mathf.Min(phase, 3));
                v.Crackle(p, 0.32f * s, 0.28f * s, 1 + phase);
                for (int i = 0; i < 10 + 4 * phase; i++)
                    v.Spark(p, (d * Random.Range(2f, 6.5f) + Random.insideUnitCircle * 2.5f) * s, i % 2 == 0 ? Color.white : Vfx.Crimson, 0.026f, Random.Range(0.2f, 0.38f));
            }
            if (phase >= 2)
            {
                v.Ring(p, 0.05f, 0.75f * s, 0.05f, Vfx.Crimson, 0.22f, false, 1f, 2.2f);
                float floor = a != null && a.opponent != null ? a.opponent.Pos.y : p.y - 1f;
                v.Arc(p, new Vector2(p.x + d.x * Random.Range(0.3f, 0.7f), floor + 0.02f), 0.16f, 0.02f);
                if (heavy)
                {
                    v.Scorch(new Vector2(p.x + d.x * 0.3f, floor), 0.5f, 0.8f);
                    GameFeel.Shake(0.12f);
                }
            }
            // dissipation: a breath of dark residue drifting off the contact
            v.Puff(p - d * 0.05f, -d * 0.35f + Vector2.up * 0.4f, Vfx.BloodBlack.WithA(0.45f), 0.22f * s, 0.55f);
            return true;
        }

        public override bool Block(Fighter a, Vector2 p, Vector2 dir, HitWindow w)
        {
            var v = Vfx.I;
            if (v == null) return false;
            int phase = RaikonAscendant.PhaseOf(a);
            Vector2 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right;
            Vector2 along = new(-d.y, d.x);
            v.BlockBurst(p, -d);
            if (phase == 0)
            {
                for (int i = 0; i < 8; i++)
                    v.Spark(p, along * (i % 2 == 0 ? 1f : -1f) * Random.Range(2.5f, 6f) - d * Random.Range(0.5f, 1.8f), i % 3 == 0 ? Color.white : Metal, 0.022f, Random.Range(0.14f, 0.28f));
                return true;
            }
            // the storm runs along the guard: an arc across it, crimson sparks fanned out, from phase 3 a crackle round it
            v.Arc(p - along * 0.28f, p + along * 0.28f, 0.14f, 0.018f);
            for (int i = 0; i < 10; i++)
                v.Spark(p, along * (i % 2 == 0 ? 1f : -1f) * Random.Range(3f, 6.5f) - d * Random.Range(0.5f, 2f), i % 2 == 0 ? Color.white : Vfx.Crimson, 0.024f, Random.Range(0.16f, 0.3f));
            if (phase >= 2) v.Crackle(p, 0.26f, 0.32f, 2);
            return true;
        }
    }

    /// <summary>
    /// The path of Raikon's painted blade: a blood-black sheet trailing the outer blade, a crimson sheet over it and a white-hot edge along the point's
    /// track; from Storm Blade a line of crimson lightning beside the track re-struck every 3 frames (thicker in the Lightning Ascendant). Gone in
    /// 0.16 s; sparks (and from phase 2 arcs) come off the point when it moves fast.
    /// </summary>
    public sealed class RaikonBladeTrail : SampledTrail
    {
        readonly float _seed = Random.Range(0f, 100f);

        public RaikonBladeTrail(Transform parent, int order, Fighter f)
            : base("RaikonBladeTrail", parent, 0.16f, order, f, MeshKit.Alpha,
                Vfx.I != null ? Vfx.I.AddHDR(2.0f) : MeshKit.Additive, Vfx.I != null ? Vfx.I.AddHDR(3.0f) : MeshKit.Additive) { }

        int Phase => RaikonAscendant.PhaseOf(owner);

        protected override bool SwingAroundGrip => _clip != null;

        CombatLab.SpriteClip _clip;
        float _facing;
        Vector2 _feet;
        int _entry;

        public override void Tick(bool emit, Vector2 a, Vector2 b)
        {
            if (owner != null && owner.Sprites is { } s)
            {
                bool hidden = !s.Body.enabled || !s.Body.gameObject.activeInHierarchy || s.Body.forceRenderingOff || RaikonAscendant.BladeHidden(owner);
                // A new clip, turn or blink has no arc joining the two drawings.
                if (hidden || _clip != s.Clip || _facing != s.Facing || _entry != owner.StateEntries || (owner.Pos - _feet).sqrMagnitude > 1f)
                    ClearStroke();
                (_clip, _facing, _entry, _feet) = (s.Clip, s.Facing, owner.StateEntries, owner.Pos);
                emit &= !hidden;
            }
            else if (_clip != null) { _clip = null; ClearStroke(); }
            base.Tick(emit, a, b);
        }

        protected override void DrawStroke(List<Section> secs, bool live)
        {
            var back = ribs[0]; var sheet = ribs[1]; var edge = ribs[2];
            int phase = Phase;
            float now = TestClock != null ? TestClock() : Time.time;
            int strike = Mathf.FloorToInt(now / Vfx.RestrikeSeconds);
            float body = phase == 0 ? 0.45f : phase == 1 ? 0.6f : 0.72f;
            back.Break(); sheet.Break(); edge.Break();
            for (int i = 0; i < secs.Count; i++)
            {
                var s = secs[i];
                float k = 1f - s.age;
                float ramp = Mathf.Clamp01(s.along * 2.5f);
                Color dark = Vfx.BloodBlack.WithA(0.7f * k * k * ramp);
                back.Add(Vector2.LerpUnclamped(s.a, s.b, 0.5f), Vector2.LerpUnclamped(s.a, s.b, 1.05f), dark.WithA(0f), dark);
                Color c = Vfx.Crimson.WithA(body * Mathf.Pow(k, 1.2f) * ramp);
                sheet.Add(Vector2.LerpUnclamped(s.a, s.b, 0.62f), Vector2.LerpUnclamped(s.a, s.b, 1.03f), c.WithA(0f), c);
            }
            for (int i = 0; i < secs.Count; i++)
            {
                var s = secs[i];
                float k = 1f - s.age;
                float ramp = Mathf.Clamp01(s.along * 2.5f);
                Vector2 tip = s.b;
                Vector2 prev = i > 0 ? secs[i - 1].b : tip, next = i + 1 < secs.Count ? secs[i + 1].b : tip;
                Vector2 t = next - prev;
                Vector2 n = t.sqrMagnitude > 1e-8f ? new Vector2(-t.y, t.x).normalized : (s.b - s.a).normalized;
                float w = Mathf.Lerp(0.006f, 0.02f, s.along) * k;
                Color core = Color.Lerp(Vfx.HotWhite, Vfx.Crimson, s.age).WithA(k * ramp);
                edge.Add(tip + n * w, tip - n * w, core, core);
            }
            if (phase < 1) return;
            // the storm's lightning beside the point's track, re-struck every 3 frames
            edge.Break();
            float jag = phase >= 2 ? 0.22f : 0.15f, width = phase >= 2 ? 0.01f : 0.007f;
            for (int i = 0; i < secs.Count; i += 2)
            {
                var s = secs[i];
                float k = 1f - s.age;
                Vector2 across = (s.b - s.a).sqrMagnitude > 1e-8f ? (s.b - s.a).normalized : Vector2.up;
                float j = (Vfx.Hash(i + strike * 41, _seed) - 0.5f) * jag * k;
                Vector2 q = s.b - across * (0.05f - j);
                float wq = width * k;
                Color c = Color.Lerp(Vfx.Crimson, Vfx.HotWhite, 0.35f).WithA(0.9f * k * Mathf.Clamp01(s.along * 2.5f));
                edge.Add(q + across * wq, q - across * wq, c, c);
            }
        }

        protected override void OnMove(Vector2 pa, Vector2 pb, Vector2 a, Vector2 b, float dt)
        {
            var v = Vfx.I;
            if (v == null || dt <= 0f) return;
            Vector2 vel = (b - pb) / dt;
            if (vel.sqrMagnitude < 49f) return;
            int phase = Phase;
            if (Random.value < 0.6f) v.Spark(b, vel * 0.3f + Random.insideUnitCircle * 0.6f, Random.value < 0.35f ? Color.white : phase == 0 ? Vfx.HotWhite : Vfx.Crimson, 0.02f, 0.2f);
            if (phase >= 1 && Random.value < 0.15f + 0.1f * phase)
                v.Arc(b, b - vel.normalized * Random.Range(0.25f, 0.45f) + Random.insideUnitCircle * 0.06f, 0.08f, 0.013f);
        }
    }
}
