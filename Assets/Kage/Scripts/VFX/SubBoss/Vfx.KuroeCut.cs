using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The cut of every blow Kuroe lands with her brush: one stroke of sumi along the way its drawn point went, wet and round behind the point, dry and coming apart at its tail, with the nib's
    /// gold on its outer side. A thrust writes a slim line on its own way. It is open with the hit window, so a retimed move keeps it. What she does with her hand, her boot or the butt of the
    /// staff is no brush stroke and writes nothing.
    /// </summary>
    internal sealed class KuroeBrushTrail : DrawnCutTrail
    {
        const int Most = 40;
        struct Stroke { public float at, seed; public bool heavy; }

        readonly Vector2[] _hold = new Vector2[Most], _end = new Vector2[Most];
        readonly float[] _time = new float[Most];
        Stroke _now, _before;
        // the last two places of the brush in this window, to see it turn back
        Vector2 _h0, _t0, _h1, _t1;
        int _seen;
        HitWindow _of, _spent;

        const float Life = 0.26f;

        internal KuroeBrushTrail(Transform parent, int order, Fighter f)
            : base("KuroeInkArc", parent, Life, order, f, MeshKit.Alpha, Vfx.I != null ? Vfx.I.AddHDR(1.5f) : MeshKit.Additive) { }

        protected override bool Edge(Fighter f, MoveDef m, HitWindow w, out Vector2 inner, out Vector2 outer)
        {
            inner = outer = default;
            if (w.points == null || System.Array.IndexOf(w.points, HitPoint.Blade) < 0) return false;
            if (w != _of) { _of = w; _seen = 0; _spent = null; }
            if (w == _spent) return false;
            inner = ActOnePlaces.Weapon(f, 0f);
            outer = ActOnePlaces.Weapon(f, 1f);
            if (_seen > 0 && (outer - _t1).sqrMagnitude < 0.0009f) return true;
            if (_seen > 1 && !CutPath.SameSwing(_h0, _t0, _h1, _t1, inner, outer))
            {
                // It turned back. Ahead of the blow that was the windup, and the stroke begins here. After it the brush only goes home, and that is not written.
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
            _before = _now;
            var w = Cutting;
            _now = new Stroke { at = Clock, seed = Random.value, heavy = w != null && (w.heavy || w.knockdown || w.launch) };
        }

        static float Clock => TestClock != null ? TestClock() : Time.time;

        protected override void DrawStroke(System.Collections.Generic.List<Section> secs, bool live)
        {
            // every fourth section is a place the brush was drawn at; the ones between are chords, and the brush turns round her hand
            int n = Mathf.Min(Most, (secs.Count - 1) / 4 + 1), skip = (secs.Count - 1) / 4 + 1 - n;
            for (int i = 0; i < n; i++)
            {
                var s = secs[(i + skip) * 4];
                (_hold[i], _end[i], _time[i]) = (s.a, s.b, s.t);
            }
            var last = secs[^1];
            var stroke = last.t >= _now.at - 0.001f ? _now : _before;
            float now = last.t + last.age * Life, more = PhaseTwo ? 1.12f : 1f;
            Vfx.KuroeCutArt(ribs[0], ribs[1], _hold, _end, _time, n, now, stroke.heavy ? Life : 0.21f, (stroke.heavy ? 0.33f : 0.26f) * more, stroke.heavy ? 3.4f : 3f,
                owner.rig.groundY + 0.03f, stroke.seed, live ? 0f : Mathf.Clamp01((now - last.t) / 0.06f));
        }
    }

    /// <summary>
    /// Kuroe's cuts, contacts and guards. A blow that lands is a blot with a bar struck through it; a heavy one also sets the censor's seal behind the two of them, and the seal in her palm
    /// leaves its own print. A guard breaks the bar in two.
    /// </summary>
    public sealed class KuroeLook : CombatLook
    {
        public override bool SpriteTrail => true;
        public override WeaponTrail Trail(Fighter f, TrailSlot slot, Transform parent, int order) =>
            slot == TrailSlot.Blade ? new KuroeBrushTrail(parent, order, f) : new QuietTrail();

        public override bool Hit(Fighter attacker, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            Vfx.I?.KuroeContact(attacker, p, dir, w, crit);
            return true;
        }

        public override bool Block(Fighter attacker, Vector2 p, Vector2 dir, HitWindow w)
        {
            Vfx.I?.KuroeGuarded(attacker, p, dir, w);
            return true;
        }

        /// <summary>Every glint in her moves' own data falls on the frame of <see cref="KuroeAbilities.SealGlintCue"/>, which draws it.</summary>
        public override bool Glint(Fighter f) => true;
    }
}
