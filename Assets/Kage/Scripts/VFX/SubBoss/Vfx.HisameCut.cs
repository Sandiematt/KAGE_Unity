using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>Where Hisame's two fans are, on her drawing or on the rig.</summary>
    public static class HisameFans
    {
        /// <summary>
        /// A place on one of her fans, 0 in the hand to 1 at the rim. The near fan is the one her <see cref="HitPoint.BladeN"/> blows land with. The drawing names that one its weapon and the far one
        /// its off weapon; on the rig the sword bone is in the far hand, so there it is the other way round.
        /// </summary>
        public static Vector2 At(Fighter f, bool near, float along)
        {
            if (near == (f.Sprites != null)) return ActOnePlaces.Weapon(f, along);
            ActOnePlaces.OffWeapon(f, along, out var at);
            return at;
        }

        internal static bool Strikes(HitWindow w, bool near) => w != null && w.points != null && System.Array.IndexOf(w.points, near ? HitPoint.BladeN : HitPoint.Blade) >= 0;

        /// <summary>The blow that is open or comes next in the move she is playing. Null when there is none left.</summary>
        internal static HitWindow Next(Fighter f)
        {
            if (f == null || !f.IsAttacking || f.move == null) return null;
            HitWindow best = null;
            foreach (var w in f.move.hits) if (f.MoveTime <= w.to + 1f && (best == null || w.from < best.from)) best = w;
            return best;
        }
    }

    /// <summary>
    /// The cut of one of her fans: a thin blade of water along the way its drawn rim went. It is open while a blow with that fan is, so a blow with both leaves two. In the Kasumi Fan Dance the
    /// fan is followed from well before its blow, as a hair of water, because there the turn that brings it round is the move.
    /// </summary>
    internal sealed class HisameFanTrail : DrawnCutTrail
    {
        const int Most = 40;
        const float Life = 0.21f, Before = 3f;
        struct Cut { public float at, opens; public bool heavy; }

        readonly bool _near;
        readonly Vector2[] _hold = new Vector2[Most], _end = new Vector2[Most];
        readonly float[] _time = new float[Most];
        Cut _now, _was;
        float _turns = -1f;                 // until when the fan of the cut being made is only being brought round
        // the last two places of the fan in this window, to see it turn back
        Vector2 _h0, _t0, _h1, _t1;
        int _seen;
        HitWindow _of, _spent;

        internal HisameFanTrail(string name, bool near, Transform parent, int order, Fighter f)
            : base(name, parent, Life, order, f, MeshKit.Alpha, Vfx.I != null ? Vfx.I.AddHDR(1.7f) : MeshKit.Additive) => _near = near;

        protected override float Lead => owner.move != null && owner.move.id == HisameAbilities.KasumiMaiId ? 9f : Before;

        protected override bool Edge(Fighter f, MoveDef m, HitWindow w, out Vector2 inner, out Vector2 outer)
        {
            inner = outer = default;
            if (!HisameFans.Strikes(w, _near)) return false;
            if (w != _of) { _of = w; _seen = 0; _spent = null; }
            if (w == _spent) return false;
            inner = HisameFans.At(f, _near, 0f);
            outer = HisameFans.At(f, _near, 1f);
            if (f.MoveTime < w.from - Before) _turns = Clock + 1f / 60f;
            if (_seen > 0 && (outer - _t1).sqrMagnitude < 0.0009f) return true;
            if (_seen > 1 && !CutPath.SameSwing(_h0, _t0, _h1, _t1, inner, outer))
            {
                // it turned back: ahead of the blow the cut begins here, after it there is no more of it
                _seen = 0;
                if (f.MoveTime >= w.from) _spent = w;
                return false;
            }
            (_h0, _t0, _h1, _t1) = (_h1, _t1, inner, outer);
            _seen++;
            return true;
        }

        protected override void OnStrokeStart(Vector2 a, Vector2 b)
        {
            _was = _now;
            var w = Cutting;
            _now = new Cut { at = Clock, opens = -1f, heavy = w != null && (w.heavy || w.knockdown || w.launch) };
        }

        static float Clock => TestClock != null ? TestClock() : Time.time;

        protected override void DrawStroke(List<Section> secs, bool live)
        {
            // every fourth section is a place the fan was drawn at; between two of them it turns round her hand
            int all = (secs.Count - 1) / 4 + 1, n = Mathf.Min(Most, all);
            for (int i = 0; i < n; i++)
            {
                var s = secs[(i + all - n) * 4];
                (_hold[i], _end[i], _time[i]) = (s.a, s.b, s.t);
            }
            if (live && _turns > _now.at) _now.opens = _turns;
            var last = secs[^1];
            var cut = last.t >= _now.at - 0.001f ? _now : _was;
            Vfx.HisameCutArt(ribs[0], ribs[1], _hold, _end, _time, n, last.t + last.age * Life, Life, cut.heavy ? 0.17f : 0.135f, 2.6f, owner.rig.groundY + 0.03f, cut.opens, PhaseTwo ? 2 : 1);
        }
    }

    /// <summary>Both fans in one slot: a sprite fighter of Act I has only the first trail of the five fed.</summary>
    internal sealed class HisameTwoFans : WeaponTrail
    {
        readonly HisameFanTrail _far, _near;

        internal HisameTwoFans(Transform parent, int order, Fighter f)
        {
            _far = new HisameFanTrail("HisameFanCutFar", false, parent, order, f);
            _near = new HisameFanTrail("HisameFanCutNear", true, parent, order + 2, f);
        }

        public override void Tick(bool emit, Vector2 inner, Vector2 outer) { _far.Tick(emit, inner, outer); _near.Tick(emit, inner, outer); }
        public override void Flare() { _far.Flare(); _near.Flare(); }
        public override void Dispose() { _far.Dispose(); _near.Dispose(); }
    }

    /// <summary>
    /// Hisame's cuts, contacts and guards. A cut that lands leaves one short crossing blade and splinters of rain; a heavy one opens a thunder-fan behind the two of them. A guard splits the
    /// blade in two.
    /// </summary>
    public sealed class HisameLook : CombatLook
    {
        public override bool SpriteTrail => true;
        public override WeaponTrail Trail(Fighter f, TrailSlot slot, Transform parent, int order) =>
            slot == TrailSlot.Blade ? new HisameTwoFans(parent, order, f) : new QuietTrail();

        public override bool Hit(Fighter attacker, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            Vfx.I?.HisameContact(attacker, p, dir, w, crit);
            return true;
        }

        public override bool Block(Fighter attacker, Vector2 p, Vector2 dir, HitWindow w)
        {
            Vfx.I?.HisameGuarded(attacker, p, dir, w);
            return true;
        }

        /// <summary>A glint in a move's data is drawn like her tells, unless one of her tell cues falls on the same moment and draws it.</summary>
        public override bool Glint(Fighter f)
        {
            if (f == null || f.move == null) return true;
            foreach (var c in f.move.cues)
                if (c.cue is HisameAbilities.KochoGlintCue or HisameAbilities.CutGlintCue && Mathf.Abs(c.frame - f.moveFrame) <= 2) return true;
            ActOnePlaces.Now(f);
            Vfx.I?.HisameTell(f, 0.22f);
            return true;
        }
    }
}
