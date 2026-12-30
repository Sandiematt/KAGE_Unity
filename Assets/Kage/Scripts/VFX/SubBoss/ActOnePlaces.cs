using System.Collections.Generic;
using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Places on Act I's four sub-bosses as they are seen: on the drawing, or on the rig while there is no sprite set. The hidden skeleton is not where the
    /// drawing is, so no effect of theirs asks it for anything while there is a drawing (docs/act1-subbosses-vfx.md §3).
    /// </summary>
    internal static class ActOnePlaces
    {
        /// <summary>
        /// The drawing, on the frame the fight has reached. A move's cues play before its frame is drawn, so it is shown first, without moving its clock on.
        /// </summary>
        internal static SpriteBridge Now(Fighter f)
        {
            var s = f != null ? f.Sprites : null;
            if (s != null && f.IsAttacking && !f.rig.PaintingHeld)
            {
                var (clip, exposure) = s.Shows(f.move);
                if (clip != s.Clip || exposure != s.Exposure) s.Draw(0f);
            }
            return s;
        }

        /// <summary>A place along the weapon, 0 at the grip to 1 at the point: Kuroe's brush, Garan's cleaver, Shiden's spear, Hisame's fan in the hand nearer the camera.</summary>
        internal static Vector2 Weapon(Fighter f, float along) => f.Sprites != null ? f.Sprites.Weapon(along)
            : f.rig.World(B.Sword, Vector2.LerpUnclamped(f.BladeBaseLocal, f.BladeTipLocal, along));

        /// <summary>The same along the weapon in the other hand (Hisame's second fan). False when the drawing on show has none; the first weapon's place is given then.</summary>
        internal static bool OffWeapon(Fighter f, float along, out Vector2 at)
        {
            if (f.Sprites == null)
            {
                at = f.rig.World(B.HandN, Vector2.LerpUnclamped(f.NearBladeBaseLocal, f.NearBladeTipLocal, along));
                return true;
            }
            if (f.Sprites.OffWeapon(along, out at)) return true;
            at = f.Sprites.Weapon(along);
            return false;
        }

        /// <summary>What strikes in the drawing on show: a fist, a palm, a shin, the edge of a weapon.</summary>
        internal static Vector2 Contact(Fighter f, HitWindow w = null)
        {
            if (f.Sprites != null) return f.Sprites.Contact;
            var kind = w != null && w.points != null && w.points.Length > 0 ? w.points[0] : HitPoint.Blade;
            return kind switch
            {
                HitPoint.Fist => f.rig.World(B.HandN, Vector2.zero),
                HitPoint.FistF or HitPoint.Hilt => f.rig.World(B.HandF, Vector2.zero),
                HitPoint.FootF or HitPoint.ShinF => f.rig.World(B.FootF, Vector2.zero),
                HitPoint.FootN or HitPoint.ShinN => f.rig.World(B.FootN, Vector2.zero),
                HitPoint.KneeN => f.rig.World(B.LegNL, Vector2.zero),
                HitPoint.Head => f.rig.World(B.Head, Vector2.zero),
                HitPoint.BladeN => f.rig.World(B.HandN, f.NearBladeTipLocal),
                _ => f.rig.World(B.Sword, f.BladeTipLocal),
            };
        }

        /// <summary>A joint as it is drawn, else <paramref name="without"/>.</summary>
        internal static Vector2 Point(Fighter f, SpritePoint point, Vector2 without) => f.Sprites != null && f.Sprites.Point(point, out var at, out _) ? at : without;

        internal static Vector2 HandR(Fighter f) => f.Sprites != null ? Point(f, SpritePoint.HandR, Weapon(f, 0f)) : f.rig.World(B.HandN, Vector2.zero);
        internal static Vector2 HandL(Fighter f) => f.Sprites != null ? Point(f, SpritePoint.HandL, Weapon(f, 0f)) : f.rig.World(B.HandF, Vector2.zero);
        internal static Vector2 Eyes(Fighter f) => f.Sprites != null ? Point(f, SpritePoint.Eyes, f.Pos + new Vector2(f.facing * 0.14f, 2f)) : f.rig.World(B.Head, new Vector2(0.06f, 0.06f));
        internal static Vector2 Chest(Fighter f) => f.Sprites != null ? Point(f, SpritePoint.Chest, f.Pos + Vector2.up * 1.45f) : f.rig.World(B.Chest, Vector2.zero);
        internal static Vector2 Hips(Fighter f) => f.Sprites != null ? Point(f, SpritePoint.Hips, f.Pos + Vector2.up * 1.05f) : f.rig.World(B.Hips, Vector2.zero);

        /// <summary>The height of the floor under him.</summary>
        internal static float Floor(Fighter f) => f.rig != null ? f.rig.groundY : 0f;

        /// <summary>The deck under the lower of the two feet.</summary>
        internal static Vector2 Feet(Fighter f)
        {
            Vector2 r = Point(f, SpritePoint.FootR, f.Pos), l = Point(f, SpritePoint.FootL, f.Pos);
            return new Vector2(r.y <= l.y ? r.x : l.x, Floor(f));
        }

        /// <summary>Whether <paramref name="m"/> is still being played: what rides a move ends with it, however it ends.</summary>
        internal static bool Playing(Fighter f, MoveDef m) => f != null && f.rig != null && f.state == FState.Attack && f.move == m;

        /// <summary>Whether the fighter has been struck and has no say in what he does.</summary>
        internal static bool Reels(Fighter f) => f == null || f.state is FState.Hitstun or FState.Blockstun or FState.Launched or FState.Down or FState.Thrown or FState.KO;

        /// <summary>The hit window that is open now, or that opens within <paramref name="lead"/> frames of the move. Null between blows.</summary>
        internal static HitWindow Window(Fighter f, float lead = 0f)
        {
            if (f == null || !f.IsAttacking || f.move == null) return null;
            float t = f.MoveTime;
            foreach (var w in f.move.hits) if (t >= w.from - lead && t <= w.to) return w;
            return null;
        }

        /// <summary>
        /// Where a blow is shown to land. The fight measures it on the skeleton; when that is more than a hand's breadth from what is drawn striking, it is brought
        /// to within that of it.
        /// </summary>
        internal static Vector2 Lands(Fighter f, HitWindow w, Vector2 p)
        {
            if (f == null || f.rig == null || f.Sprites == null || w == null || !f.IsAttacking || !f.move.hits.Contains(w)) return p;
            f.Sprites.Draw(0f);
            Vector2 grip = f.Sprites.Weapon(0f), along = f.Sprites.Weapon(1f) - grip, near = f.Sprites.Contact;
            bool armed = false;
            if (w.points != null) foreach (var h in w.points) armed |= h is HitPoint.Blade or HitPoint.BladeN;
            if (armed && along.sqrMagnitude > 1e-4f)
            {
                Vector2 on = grip + along * Mathf.Clamp01(Vector2.Dot(p - grip, along) / along.sqrMagnitude);
                if ((on - p).sqrMagnitude < (near - p).sqrMagnitude) near = on;
            }
            Vector2 off = p - near;
            const float Hand = 0.24f;
            return off.sqrMagnitude > Hand * Hand ? near + off.normalized * Hand : p;
        }
    }

    /// <summary>A slot of a fighter's trails that draws nothing: one trail draws all that strikes, or the look has none.</summary>
    internal sealed class QuietTrail : WeaponTrail
    {
        public override void Tick(bool emit, Vector2 inner, Vector2 outer) { }
        public override void Dispose() { }
    }

    /// <summary>
    /// A cut painted along the way the drawn weapon went. It asks for no trail window of the move's data: it is open while a hit window is, and
    /// <see cref="Lead"/> frames ahead of it, so a retimed move keeps its cut. One window is one stroke. A fighter struck out of his move leaves none of it
    /// behind. Samples are taken in <see cref="Edge"/>, the stroke is drawn in <see cref="SampledTrail.DrawStroke"/>.
    /// </summary>
    internal abstract class DrawnCutTrail : SampledTrail
    {
        /// <summary>The window the stroke being drawn belongs to; null between blows.</summary>
        protected HitWindow Cutting { get; private set; }
        MoveDef _move;
        float _facing;

        protected DrawnCutTrail(string name, Transform parent, float life, int order, Fighter owner, params Material[] mats) : base(name, parent, life, order, owner, mats) { }

        /// <summary>Frames of the swing ahead of its window that belong to the cut.</summary>
        protected virtual float Lead => 3f;

        /// <summary>
        /// Whether the weapon is taken to turn round <see cref="Hold"/> between two drawings. A swing is a handful of drawings far apart, and a line from one point
        /// to the next would cut the corner off every arc. Off for a trail that rounds its own path.
        /// </summary>
        protected virtual bool Turns => false;

        /// <summary>What the weapon turns round: the hand that swings it.</summary>
        protected virtual Vector2 Hold(Fighter f) => ActOnePlaces.Weapon(f, 0f);

        Vector2 _hold, _nextHold;

        protected override void OnMove(Vector2 pa, Vector2 pb, Vector2 a, Vector2 b, float dt)
        {
            if (!Turns || samples.Count == 0) return;
            var last = samples[^1];
            Vector2 ra = pa - _hold, rb = pb - _hold, qa = a - _nextHold, qb = b - _nextHold;
            float turn = Vector2.SignedAngle(rb, qb);
            int steps = Mathf.Min(16, Mathf.FloorToInt(Mathf.Abs(turn) / 11f));
            if (steps < 1 || rb.magnitude < 0.2f || qb.magnitude < 0.2f) return;
            // From one side of him level to the other: he spun, and the weapon went round in front. That ring is seen from its edge, not as a half circle overhead.
            bool spun = Mathf.Abs(turn) > 125f && Mathf.Abs(rb.y) < 0.55f * rb.magnitude && Mathf.Abs(qb.y) < 0.55f * qb.magnitude;
            float now = last.t + Mathf.Max(dt, 1e-4f), dip = 0.2f * (rb.magnitude + qb.magnitude);
            for (int i = 1; i <= steps; i++)
            {
                float u = i / (steps + 1f), e = 0.5f - 0.5f * Mathf.Cos(u * Mathf.PI);
                Vector2 hold = Vector2.Lerp(_hold, _nextHold, u), inner, outer;
                if (spun)
                {
                    Vector2 down = Vector2.down * (dip * Mathf.Sin(u * Mathf.PI));
                    outer = Vector2.Lerp(rb, qb, e) + down;
                    inner = Vector2.Lerp(ra, qa, e) + down * (ra.magnitude / rb.magnitude);
                }
                else
                {
                    outer = KMath.Rot(rb, turn * u) * Mathf.Lerp(1f, qb.magnitude / rb.magnitude, u);
                    inner = KMath.Rot(ra, turn * u) * Mathf.Lerp(1f, qa.magnitude / Mathf.Max(0.01f, ra.magnitude), u);
                }
                samples.Add(new Sample { a = hold + inner, b = hold + outer, t = Mathf.Lerp(last.t, now, u), stroke = last.stroke });
            }
        }

        /// <summary>The two edges of what strikes in window <paramref name="w"/>, inner toward the hand. False: this window is not drawn.</summary>
        protected virtual bool Edge(Fighter f, MoveDef m, HitWindow w, out Vector2 inner, out Vector2 outer)
        {
            inner = ActOnePlaces.Weapon(f, 0.45f);
            outer = ActOnePlaces.Weapon(f, 1f);
            return true;
        }

        public sealed override void Tick(bool emit, Vector2 a, Vector2 b)
        {
            bool there = owner != null && owner.rig != null && !owner.Vanished;
            if (!there || ActOnePlaces.Reels(owner) || _facing * owner.facing < 0f) samples.Clear();
            _facing = there ? owner.facing : 0f;
            var w = there ? ActOnePlaces.Window(owner, Lead) : null;
            // a frame's gap between two windows, and between two moves, so that no stroke joins them
            bool joins = w != null && Cutting != null && (w != Cutting || owner.move != _move);
            Cutting = w;
            _move = there ? owner.move : null;
            Vector2 inner = default, outer = default;
            bool on = w != null && !joins && Edge(owner, owner.move, w, out inner, out outer);
            if (on && Turns) _nextHold = Hold(owner);
            base.Tick(on, inner, outer);
            _hold = _nextHold;
        }
    }
}
