using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>The fork in his helmet repeats in the wake of the blade and the two chips at contact.</summary>
    public sealed class OrderHalberdierLook : CombatLook
    {
        internal static readonly Color Ink = KMath.Hex("#101115"), Iron = KMath.Hex("#50555E"), Bone = KMath.Hex("#DFD7C1");
        internal const string Deck = "VFX_Kage_HalberdStone";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => EffectCues.Register(Deck, "wpn_iwakudaki_ground_slam", (Vector2 p, in CueArgs a) =>
        {
            var f = a.owner;
            if (f == null || f.rig == null) return;
            ActOnePlaces.Now(f);
            var floor = new Vector2(ActOnePlaces.Weapon(f, .86f).x, f.Pos.y + .035f);
            Vfx.I.PikeChips(floor, Vector2.up, .54f, 6, 135);
        });

        public override bool SpriteTrail => true;
        public override WeaponTrail Trail(Fighter f, TrailSlot slot, Transform parent, int order) =>
            slot == TrailSlot.Blade ? new HookTrail(parent, order, f) : new QuietTrail();

        public override bool Glint(Fighter f)
        {
            ActOnePlaces.Now(f);
            var at = ActOnePlaces.Weapon(f, .91f);
            Vfx.I?.PikeChips(at, Vector2.up, .21f, 4, 360);
            f.CombatAudio?.PlayAt(at, "boss_shiden_tell_tip", intensity: .56f, pitch: .79f);
            return true;
        }

        public override bool Hit(Fighter attacker, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            Vfx.I?.PikeChips(p, dir, crit ? .55f : w.heavy ? .44f : .32f, 5, 145);
            return true;
        }

        public override bool Block(Fighter attacker, Vector2 p, Vector2 dir, HitWindow w)
        {
            Vfx.I?.PikeChips(p, -dir, .29f, 3, 112);
            return true;
        }

        sealed class HookTrail : DrawnCutTrail
        {
            internal HookTrail(Transform parent, int order, Fighter f)
                : base("Halberd edge", parent, .14f, order, f, MeshKit.Alpha) { }

            protected override bool Turns => true;

            protected override bool Edge(Fighter f, MoveDef m, HitWindow w, out Vector2 inner, out Vector2 outer)
            {
                outer = ActOnePlaces.Contact(f, w);
                inner = ActOnePlaces.Weapon(f, .73f);
                // A foreshortened edge and a straight push have no visible arc. Draw the width of the iron.
                if (!w.sword || w.strikeVector is StrikeVector.Thrust or StrikeVector.Mid)
                {
                    var half = Vector2.up * (w.sword ? .084f : .045f);
                    inner = outer - half;
                    outer += half;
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
                        float fade = 1 - s.age * s.age;
                        Vector2 span = (s.a - s.b) * (fade * Mathf.Min(1, 5 * s.along));
                        float lo = band == 0 ? 0 : band == 1 ? .78f : .16f;
                        float hi = band == 0 ? .66f : band == 1 ? 1 : .30f;
                        Color color = (band == 2 ? Bone : Ink).WithA(fade);
                        r.Add(s.b + span * lo, s.b + span * hi, color, color);
                    }
                }
            }
        }
    }

    public partial class Vfx
    {
        // Alpha ink stays dark against the pale sun. The short bone facet is inside the black silhouette.
        internal void PikeChips(Vector2 at, Vector2 dir, float length, int count, float spread)
        {
            float angle = KMath.Ang(dir);
            Dyn("Halberd chips", MeshKit.Alpha, Order + 44, .16f, false, (r, u) =>
            {
                float t = KMath.Apply(Ease.OutQuad, u);
                for (int i = 0; i < count; i++)
                {
                    Vector2 axis = KMath.Dir(angle + spread * ((i + .5f) / count - .5f));
                    Vector2 width = Vector2.Perpendicular(axis) * (.12f * length * (1 - t));
                    float size = length * (i % 2 == 0 ? 1 : .72f);
                    Vector2 root = at + axis * (size * t * .87f);
                    Vector2 end = at + axis * (size * (.63f + .37f * t));
                    Vector2 mid = Vector2.Lerp(root, end, .32f);
                    Color dark = OrderHalberdierLook.Ink;
                    r.Break();
                    r.Add(root, root, dark, dark);
                    r.Add(mid - width, mid + width, dark, dark);
                    r.Add(end, end, dark, dark);
                    r.Break();
                    Color bone = OrderHalberdierLook.Bone;
                    r.Add(mid, mid + width * .58f, bone, bone);
                    var tip = Vector2.Lerp(mid, end, .78f);
                    r.Add(tip, tip, bone, bone);
                }
            });
        }
    }
}
