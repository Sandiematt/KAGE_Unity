using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>Bronze ring on the rim, a dark four-point glint on the polished face.</summary>
    public sealed class OrderMirrorLook : CombatLook
    {
        internal static readonly Color Ink = KMath.Hex("#0F1013"), Iron = KMath.Hex("#44484F"),
            Bone = KMath.Hex("#E5DDC9"), Bronze = KMath.Hex("#A36F49");

        public override bool SpriteTrail => true;
        public override WeaponTrail Trail(Fighter f, TrailSlot slot, Transform parent, int order) =>
            slot == TrailSlot.Blade ? new ReturnStroke(f, parent, order) : new QuietTrail();

        public override bool Glint(Fighter f)
        {
            ActOnePlaces.Now(f);
            bool dash = f.move?.id == OrderMirrorMoves.Dash;
            bool mirror = dash || f.move?.id is OrderMirrorMoves.Bash or OrderMirrorMoves.Inside;
            var at = ActOnePlaces.Weapon(f, .89f);
            if (mirror) ActOnePlaces.OffWeapon(f, 1, out at);
            Vfx.I?.MirrorGlint(at, dash ? .47f : mirror ? .26f : .19f);
            f.CombatAudio?.PlayAt(at, mirror ? "def_counter_catch" : "boss_shiden_tell_tip",
                intensity: dash ? .85f : .5f, pitch: dash ? 1.28f : mirror ? .83f : 1.08f);
            return true;
        }

        public override bool Hit(Fighter attacker, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            if (w.sword) Vfx.I?.PikeChips(p, dir, crit ? .48f : .34f, 5, 110);
            else
            {
                Vfx.I?.MirrorGlint(p, .29f);
                attacker.CombatAudio?.PlayAt(p, "def_armour_hit", intensity: .65f, pitch: .9f);
            }
            return true;
        }

        public override bool Block(Fighter attacker, Vector2 p, Vector2 dir, HitWindow w)
        {
            Vfx.I?.PikeChips(p, -dir, .26f, 4, 120);
            return true;
        }

        sealed class ReturnStroke : DrawnCutTrail
        {
            internal ReturnStroke(Fighter f, Transform parent, int order)
                : base("Bronze edge", parent, .12f, order, f, MeshKit.Alpha) { }
            protected override bool Turns => true;

            protected override bool Edge(Fighter f, MoveDef m, HitWindow w, out Vector2 inner, out Vector2 outer)
            {
                outer = ActOnePlaces.Contact(f, w);
                inner = ActOnePlaces.Weapon(f, .42f);
                if (!w.sword || w.strikeVector == StrikeVector.Thrust)
                {
                    var half = Vector2.up * (w.sword ? .065f : .16f);
                    (inner, outer) = (outer - half, outer + half);
                }
                return true;
            }

            protected override void DrawStroke(List<Section> secs, bool live)
            {
                var r = ribs[0];
                for (int band = 0; band < 3; band++)
                {
                    r.Break();
                    foreach (var s in secs)
                    {
                        float fade = 1 - s.age;
                        Vector2 span = (s.a - s.b) * (fade * Mathf.Min(1, 5 * s.along));
                        Color c = (band == 0 ? Ink : band == 1 ? Bronze : Bone).WithA(fade);
                        float lo = band == 0 ? 0 : band == 1 ? .1f : .18f;
                        float hi = band == 0 ? 1 : band == 1 ? .45f : .26f;
                        r.Add(s.b + span * lo, s.b + span * hi, c, c);
                    }
                }
            }
        }
    }

    public partial class Vfx
    {
        internal void MirrorGlint(Vector2 at, float radius)
        {
            Dyn("Polished bronze", MeshKit.Alpha, Order + 45, .19f, false, (r, u) =>
            {
                float size = radius * Mathf.Min(1, u * 7 + .25f) * (1 - u * u);
                for (int pass = 0; pass < 2; pass++)
                {
                    Color c = pass == 0 ? OrderMirrorLook.Ink : OrderMirrorLook.Bone;
                    for (int i = 0; i < 4; i++)
                    {
                        Vector2 axis = KMath.Dir(17 + 90 * i + u * 21);
                        Vector2 side = Vector2.Perpendicular(axis) * (size * (pass == 0 ? .20f : .085f));
                        Vector2 tip = at + axis * (size * (i % 2 == 0 ? 1 : .76f) * (pass == 0 ? 1 : .72f));
                        r.Break();
                        r.Add(at - side, at + side, c, c);
                        r.Add(tip, tip, c, c);
                    }
                }
            });
        }
    }
}
