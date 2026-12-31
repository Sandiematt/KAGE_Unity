using System.Collections.Generic;
using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// A bell without its clapper: nothing here shines. A rope of ink follows the foot with a thin line of bone in it, a hand on the boards leaves an open ring round
    /// itself, and a blow throws open rings, which are the mouths of the bells.
    /// </summary>
    public sealed class OrderDancerLook : CombatLook
    {
        internal static readonly Color Ink = KMath.Hex("#0D0E11"), Iron = KMath.Hex("#767C84"), Bone = KMath.Hex("#E0D8C4"), Yellow = KMath.Hex("#F0C942");
        internal const string Lands = "VFX_Kage_DancerLands", Down = "VFX_Kage_DancerDown";
        const string Boards = "wpn_kurokiba_knock";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            EffectCues.Register(Lands, (Vector2 p, in CueArgs a) =>
            {
                if (a.owner == null) return;
                ActOnePlaces.Now(a.owner);
                var at = new Vector2(ActOnePlaces.Feet(a.owner).x, a.owner.Pos.y + .03f);
                Vfx.I.Dust(at, .8f, 0f);
                Vfx.I.DancerRing(at, .34f, .24f, false);
                a.owner.CombatAudio?.PlayAt(at, Boards, intensity: .6f, pitch: 1.3f);
            });
            // Spent: the bells of the leg that struck knock on the boards, and it is down there with them.
            EffectCues.Register(Down, (Vector2 p, in CueArgs a) =>
            {
                if (a.owner == null) return;
                ActOnePlaces.Now(a.owner);
                var foot = ActOnePlaces.Point(a.owner, SpritePoint.FootR, a.owner.Pos);
                var at = new Vector2(foot.x, a.owner.Pos.y + .04f);
                Vfx.I.Dust(at, .7f, -a.owner.facing);
                Vfx.I.DancerBells(at, Vector2.up, .4f, 4, 140);
                a.owner.CombatAudio?.PlayAt(at, Boards, intensity: .75f, pitch: .7f);
            });
        }

        public override bool SpriteTrail => true;
        public override WeaponTrail Trail(Fighter f, TrailSlot slot, Transform parent, int order) =>
            slot == TrailSlot.FootN ? new Rope(f, parent, order) : new QuietTrail();

        /// <summary>
        /// The tell. A hand on the boards: an ink ring round it and a knock, lower for the slower kick, so that each can be heard as well as seen. A kick without a hand
        /// rings nothing: only the bells at the ankle that will come open.
        /// </summary>
        public override bool Glint(Fighter f)
        {
            ActOnePlaces.Now(f);
            string id = f.move?.id;
            bool second = f.move != null && f.move.hits.Count > 1 && f.MoveTime > f.move.hits[0].to;
            bool hand = second || id is OrderDancerMoves.High or OrderDancerMoves.Sweep or OrderDancerMoves.Heel or OrderDancerMoves.Slip || id == OrderDancerMoves.Cross && f.MoveTime < 40f;
            if (hand)
            {
                Vector2 r = ActOnePlaces.HandR(f), l = ActOnePlaces.HandL(f);
                var at = new Vector2(r.y < l.y ? r.x : l.x, f.Pos.y + .03f);
                bool slow = id == OrderDancerMoves.Heel;
                Vfx.I?.DancerRing(at, slow ? .5f : .38f, slow ? .34f : .28f, true);
                f.CombatAudio?.PlayAt(at, Boards, intensity: slow ? .8f : .6f, pitch: id switch
                {
                    OrderDancerMoves.High => 1.55f, OrderDancerMoves.Heel => .82f, OrderDancerMoves.Cross => 1.8f, OrderDancerMoves.Slip => 2f, _ => 1.15f,
                });
                return true;
            }
            var foot = ActOnePlaces.Point(f, SpritePoint.FootR, f.Pos + Vector2.up * .2f);
            Vfx.I?.DancerBells(foot, new Vector2(f.facing, .8f).normalized, .24f, 3, 90);
            f.CombatAudio?.PlayAt(foot, "boss_shiden_tell_tip", intensity: .5f, pitch: id == OrderDancerMoves.Push ? .9f : 1.2f);
            return true;
        }

        public override bool Hit(Fighter attacker, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            Vfx.I?.DancerRing(p, crit || w.heavy ? .46f : .3f, .2f, false, 90f);
            Vfx.I?.DancerBells(p, dir, crit || w.heavy ? .62f : .38f, w.heavy ? 6 : 4, 110);
            return true;
        }

        public override bool Block(Fighter attacker, Vector2 p, Vector2 dir, HitWindow w)
        {
            Vfx.I?.DancerBells(p, -dir, w.heavy ? .5f : .3f, w.heavy ? 5 : 3, 120);
            return true;
        }

        /// <summary>What the foot leaves in the air: a rope of ink, thick where it is new, frayed into two at its end.</summary>
        sealed class Rope : DrawnCutTrail
        {
            internal Rope(Fighter f, Transform parent, int order) : base("Dancer rope", parent, .17f, order, f, MeshKit.Alpha) { }
            protected override bool Turns => true;
            protected override Vector2 Hold(Fighter f) => ActOnePlaces.Hips(f);

            protected override bool Edge(Fighter f, MoveDef m, HitWindow w, out Vector2 inner, out Vector2 outer)
            {
                outer = ActOnePlaces.Contact(f, w);
                Vector2 hips = ActOnePlaces.Hips(f), leg = outer - hips;
                inner = outer - leg.normalized * Mathf.Min(.3f, leg.magnitude * .5f);
                outer += leg.normalized * .05f;
                return true;
            }

            protected override void DrawStroke(List<Section> secs, bool live)
            {
                var r = ribs[0];
                for (int band = 0; band < 4; band++)
                {
                    r.Break();
                    foreach (var s in secs)
                    {
                        float fade = 1f - s.age * s.age, grown = Mathf.Min(1f, 4f * s.along), split = .16f * s.age;
                        Vector2 span = (s.b - s.a) * grown;
                        // two strands of ink that part with age, a line of iron on the one and of bone on the other
                        (float lo, float hi) = band switch { 0 => (.02f, .5f - split), 1 => (.5f + split, 1f), 2 => (.3f - split * .5f, .35f - split * .5f), _ => (.86f, .94f) };
                        Color c = (band < 2 ? Ink : band == 2 ? Iron : Bone).WithA(fade);
                        r.Add(s.b - span * (1f - lo), s.b - span * (1f - hi), c, c);
                    }
                }
            }
        }
    }

    public partial class Vfx
    {
        /// <summary>An open ring that lies on the boards round a hand (<paramref name="tilt"/> 0) or stands in the air where a foot met something (90). It closes on a tell and opens on a blow.</summary>
        internal void DancerRing(Vector2 at, float radius, float life, bool closes, float tilt = 0f)
        {
            float flat = tilt > 45f ? 1f : .26f;
            Dyn("Dancer ring", MeshKit.Alpha, Order + (flat < 1f ? -1 : 44), life, false, (r, u) =>
            {
                const int N = 30;
                float open = KMath.Apply(Ease.OutQuad, u), size = radius * (closes ? 1.35f - .6f * open : .4f + .7f * open), fade = 1f - u * u * u;
                for (int pass = 0; pass < 2; pass++)
                {
                    r.Break();
                    float wide = (pass == 0 ? .3f : .09f) * (1f - .55f * u), mid = pass == 0 ? 1f : .97f;
                    Color c = (pass == 0 ? OrderDancerLook.Ink : OrderDancerLook.Bone).WithA(fade);
                    // it is broken at two places, like something struck and not cast
                    for (int i = 0; i <= N; i++)
                    {
                        float a = (i / (float)N * 360f + 24f) * Mathf.Deg2Rad, w = wide * Mathf.Min(1f, 3.2f * Mathf.Abs(Mathf.Sin(a + .5f)));
                        var way = new Vector2(Mathf.Cos(a) * size, Mathf.Sin(a) * size * flat);
                        r.Add(at + way * (mid - w * .5f), at + way * (mid + w * .5f), c, c);
                    }
                }
            });
        }

        /// <summary>Small bells thrown off a blow: dark cups with an open mouth of bone, one of them with a yellow tie.</summary>
        internal void DancerBells(Vector2 at, Vector2 dir, float length, int count, float spread)
        {
            float angle = KMath.Ang(dir);
            Dyn("Dancer bells", MeshKit.Alpha, Order + 43, .34f, false, (r, u) =>
            {
                float t = KMath.Apply(Ease.OutQuad, u), left = 1f - u * u;
                for (int i = 0; i < count; i++)
                {
                    float own = .6f + .4f * ((i * 4 % 7) / 6f), big = Mathf.Max(.045f, length * .13f) * own * left;
                    Vector2 centre = at + KMath.Dir(angle + spread * ((i + .5f) / count - .5f)) * (length * own * (.25f + t)) + Vector2.down * (1.1f * length * u * u);
                    Vector2 down = KMath.Dir(i * 71f - 90f + (i % 2 == 0 ? 230f : -190f) * u), side = Vector2.Perpendicular(down);
                    r.Break();
                    r.Add(centre - down * big - side * big * .35f, centre - down * big + side * big * .35f, OrderDancerLook.Ink, OrderDancerLook.Ink);
                    r.Add(centre - side * big * .75f, centre + side * big * .75f, OrderDancerLook.Ink, OrderDancerLook.Ink);
                    r.Add(centre + down * big - side * big * 1.15f, centre + down * big + side * big * 1.15f, OrderDancerLook.Ink, OrderDancerLook.Ink);
                    Color mouth = i == 1 ? OrderDancerLook.Yellow : OrderDancerLook.Bone;
                    r.Break();
                    r.Add(centre + down * big * .72f - side * big * .95f, centre + down * big * .72f + side * big * .95f, mouth, mouth);
                    r.Add(centre + down * big - side * big * 1.02f, centre + down * big + side * big * 1.02f, mouth, mouth);
                }
            });
        }
    }
}
