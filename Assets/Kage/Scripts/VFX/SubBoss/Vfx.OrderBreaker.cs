using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>Broken boards: black splinters with one raw bone side, off every blow, out of the floor and down from a ledge he is about to take out.</summary>
    public sealed class OrderBreakerLook : CombatLook
    {
        internal static readonly Color Ink = KMath.Hex("#131110"), Iron = KMath.Hex("#4E535A"), Bone = KMath.Hex("#CDBF9C");
        internal const string Split = "VFX_Kage_BreakerSplit", Wrench = "VFX_Kage_BreakerWrench", Creak = "VFX_Kage_BreakerCreak", Cry = "VFX_Kage_BreakerCry";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            // The edge goes into the boards, stays, and is torn out again.
            EffectCues.Register(Split, "wpn_iwakudaki_ground_slam", (Vector2 p, in CueArgs a) =>
            {
                if (!Floor(a.owner, out var at)) return;
                Vfx.I.BreakerSplinters(at, Vector2.up, .8f, 9, 150, .3f);
                Vfx.I.BreakerCrack(at, a.owner.facing);
                Vfx.I.Dust(at, .8f, 0f);
            });
            EffectCues.Register(Wrench, "wpn_kurokiba_knock", (Vector2 p, in CueArgs a) =>
            {
                if (Floor(a.owner, out var at)) Vfx.I.BreakerSplinters(at, Vector2.up, .42f, 5, 110, .2f);
            });
            // Kage stands on a ledge over him: what lies on its under side comes down where the edge will go in, half a second before it does.
            EffectCues.Register(Creak, (Vector2 p, in CueArgs a) =>
            {
                var f = a.owner;
                if (f?.opponent?.FloorLedge is not { Out: false } ledge || ledge == f.FloorLedge || ledge.Top < f.Pos.y) return;
                var under = new Vector2(Mathf.Clamp(f.Pos.x + f.facing * 1.2f, ledge.Left + .3f, ledge.Right - .3f), ledge.Top - ArenaFloors.Thickness);
                Vfx.I.BreakerSplinters(under, Vector2.down, .6f, 7, 70, .5f);
                Vfx.I.Dust(under, .7f, 0f);
                f.CombatAudio?.PlayAt(under, "wpn_kurokiba_knock", intensity: .8f, pitch: .62f);
            });
            EffectCues.Register(Cry, (Vector2 p, in CueArgs a) =>
            {
                var f = a.owner;
                if (f == null || f.rig == null) return;
                ActOnePlaces.Now(f);
                Vfx.I.BreakerCry(ActOnePlaces.Eyes(f), f.facing);
                f.CombatAudio?.PlayAt(f.Pos, "art_mizuchi_roar", intensity: .7f, pitch: .72f);
            });
        }

        static bool Floor(Fighter f, out Vector2 at)
        {
            at = default;
            if (f == null || f.rig == null) return false;
            ActOnePlaces.Now(f);
            at = new Vector2(ActOnePlaces.Weapon(f, .92f).x, f.Pos.y + .03f);
            return true;
        }

        public override bool SpriteTrail => true;
        public override WeaponTrail Trail(Fighter f, TrailSlot slot, Transform parent, int order) =>
            slot == TrailSlot.Blade ? new BroadTrail(parent, order, f) : new QuietTrail();

        public override bool Glint(Fighter f)
        {
            ActOnePlaces.Now(f);
            var at = ActOnePlaces.Weapon(f, .95f);
            Vfx.I?.BreakerSplinters(at, Vector2.up, .26f, 4, 360, .16f);
            f.CombatAudio?.PlayAt(at, "boss_shiden_tell_tip", intensity: .56f, pitch: .62f);
            return true;
        }

        public override bool Hit(Fighter attacker, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            Vfx.I?.BreakerSplinters(p, dir, crit ? .72f : w.heavy ? .6f : .36f, w.heavy ? 7 : 5, 130, .2f);
            return true;
        }

        public override bool Block(Fighter attacker, Vector2 p, Vector2 dir, HitWindow w)
        {
            Vfx.I?.BreakerSplinters(p, -dir, w.postureMul > 1.9f ? .6f : .36f, w.postureMul > 1.9f ? 7 : 4, 120, .18f);
            return true;
        }

        /// <summary>A slab of ink as wide as the axe is, ragged at its tail, with the ground edge along its rim.</summary>
        sealed class BroadTrail : DrawnCutTrail
        {
            internal BroadTrail(Transform parent, int order, Fighter f) : base("Breaker edge", parent, .16f, order, f, MeshKit.Alpha) { }

            protected override bool Turns => true;

            protected override bool Edge(Fighter f, MoveDef m, HitWindow w, out Vector2 inner, out Vector2 outer)
            {
                outer = ActOnePlaces.Contact(f, w);
                inner = ActOnePlaces.Weapon(f, .6f);
                if (!w.sword)
                {
                    var half = Vector2.up * .07f;
                    (inner, outer) = (outer - half, outer + half);
                }
                else if (w.strikeVector is StrikeVector.Mid or StrikeVector.Low)
                {
                    // A level swing is seen from its edge: as deep as the blade is tall.
                    var half = Vector2.up * .17f;
                    (inner, outer) = (outer - half, outer + half);
                }
                return true;
            }

            protected override void DrawStroke(List<Section> secs, bool live)
            {
                var r = ribs[0];
                for (int band = 0; band < 2; band++)
                {
                    r.Break();
                    int i = 0;
                    foreach (var s in secs)
                    {
                        float fade = 1 - s.age * s.age, torn = i++ % 3 == 0 ? .78f : 1;
                        Vector2 span = (s.a - s.b) * (fade * Mathf.Min(1, 4 * s.along));
                        Color c = (band == 0 ? Ink : Bone).WithA(band == 0 ? .9f * fade : fade);
                        r.Add(s.b + span * (band == 0 ? 0 : .06f), s.b + span * (band == 0 ? torn : .17f), c, c);
                    }
                }
            }
        }
    }

    public partial class Vfx
    {
        /// <summary>Splinters of a board from <paramref name="at"/>: long, black, each with one raw side.</summary>
        internal void BreakerSplinters(Vector2 at, Vector2 dir, float length, int count, float spread, float seconds)
        {
            float angle = KMath.Ang(dir);
            Dyn("Breaker splinters", MeshKit.Alpha, Order + 44, seconds, false, (r, u) =>
            {
                float t = KMath.Apply(Ease.OutQuad, u);
                for (int i = 0; i < count; i++)
                {
                    float own = .62f + .38f * ((i * 7 % 5) / 4f);
                    Vector2 axis = KMath.Dir(angle + spread * ((i + .5f) / count - .5f)), across = Vector2.Perpendicular(axis);
                    Vector2 centre = at + axis * (length * own * (.25f + .95f * t)) + Vector2.down * (.5f * length * t * t);
                    Vector2 along = KMath.Dir(angle + spread * ((i + .5f) / count - .5f) + (i % 2 == 0 ? 70 : -95) * t) * (length * own * .3f * (1 - .6f * t));
                    Vector2 width = Vector2.Perpendicular(along.normalized) * (length * .055f * (1 - t));
                    Color dark = OrderBreakerLook.Ink, raw = OrderBreakerLook.Bone;
                    r.Break();
                    r.Add(centre - along, centre - along, dark, dark);
                    r.Add(centre - along * .5f - width, centre - along * .5f + width, dark, dark);
                    r.Add(centre + along * .6f - width, centre + along * .6f + width * .6f, dark, dark);
                    r.Add(centre + along, centre + along, dark, dark);
                    r.Break();
                    r.Add(centre - along * .4f, centre - along * .4f + width * .55f, raw, raw);
                    r.Add(centre + along * .5f, centre + along * .5f + width * .35f, raw, raw);
                }
            });
        }

        /// <summary>The cleft his edge leaves in the boards while it is stuck there.</summary>
        internal void BreakerCrack(Vector2 at, float facing)
        {
            Dyn("Breaker cleft", MeshKit.Alpha, Order - 1, .62f, false, (r, u) =>
            {
                Color dark = OrderBreakerLook.Ink.WithA(1 - Mathf.Clamp01((u - .7f) / .3f));
                float grown = Mathf.Min(1, u * 9);
                r.Break();
                for (int i = 0; i <= 8; i++)
                {
                    float x = (i / 8f - .5f) * 1.5f * grown, half = .055f * (1 - Mathf.Abs(i / 4f - 1)) + (i % 2 == 0 ? .012f : 0);
                    r.Add(at + new Vector2(x * facing, -half - .02f), at + new Vector2(x * facing, half * .5f), dark, dark);
                }
            });
        }

        /// <summary>His cry: three ragged arcs of ink off his mouth, no light in them.</summary>
        internal void BreakerCry(Vector2 at, float facing)
        {
            Dyn("Breaker cry", MeshKit.Alpha, Order + 43, .34f, false, (r, u) =>
            {
                float t = KMath.Apply(Ease.OutQuad, u);
                for (int k = 0; k < 3; k++)
                {
                    float radius = .3f + .28f * k + .5f * t, thick = .05f * (1 - t);
                    Color dark = OrderBreakerLook.Ink.WithA(1 - t * t);
                    r.Break();
                    for (int i = 0; i <= 10; i++)
                    {
                        float a = 75 + (i / 10f - .5f) * 74;
                        Vector2 way = KMath.Dir(a);
                        way.x *= facing;
                        float w = thick * (1 - Mathf.Abs(i / 5f - 1)) * (i % 2 == 0 ? 1 : .55f);
                        r.Add(at + way * (radius - w), at + way * (radius + w), dark, dark);
                    }
                }
            });
        }
    }
}
