using System.Collections.Generic;
using UnityEngine;
using static Kage.ActOnePlaces;
using A = Kage.TakashiAbilities;
using C = Kage.TakashiCues;

namespace Kage
{
    public sealed partial class TakashiLook
    {
        /// <summary>The brush takes the path of the drawn point, including the turn between exposures.</summary>
        sealed class SunTrail : DrawnCutTrail
        {
            readonly List<Vector2> _path = new(160);
            HitWindow _last;
            public SunTrail(Fighter f, Transform parent) : base("Ring guard", parent, .24f, Vfx.Order + 46, f, MeshKit.Alpha, Flames.Paint(FlamePaint.Sun)) { }
            protected override bool Turns => true;
            protected override float Lead => 4;
            protected override Vector2 Hold(Fighter f) => HandR(f);

            protected override bool Edge(Fighter f, MoveDef m, HitWindow w, out Vector2 inner, out Vector2 outer)
            {
                bool cut = Blade(w);
                inner = cut ? Weapon(f, .3f) : Chest(f);
                outer = End(f, w);
                _last = w;
                return true;
            }

            protected override void DrawStroke(List<Section> secs, bool live)
            {
                _path.Clear();
                foreach (var s in secs) _path.Add(s.b);
                bool blade = Blade(_last);
                int phase = Phase(owner);
                bool flame = phase == A.InfiniteSilence;
                float age = secs[^1].age, left = 1 - age;
                if (blade && _last.line != null && owner.move?.id is A.IaiFlash or A.FlashStep or A.Erasure)
                {
                    // Out of the scabbard and three metres on in the same breath: the way its point went dives under the deck. What is seen of such a cut is one line at the height it was made at.
                    var tip = secs[0].b;
                    foreach (var s in secs) if ((s.b.x - tip.x) * owner.facing > 0f) tip = s.b;
                    tip.y = owner.Pos.y + _last.line(_last.to).Item2.y;
                    Brush.Straight(tip, tip - Vector2.right * (owner.facing * 3.4f), -.05f * owner.facing);
                    Draw(ribs[0], true, flame, phase, left, secs[^1].t);
                    if (flame) Burn(ribs[1], left, secs[^1].t);
                    return;
                }
                if (!Brush.Way(_path, HandR(owner), blade ? 4.6f : 1.35f, Floor(owner))) return;
                if (blade && (_last.strikeVector == StrikeVector.Thrust || Brush.Length < .45f))
                    Brush.Straight(secs[^1].b, secs[0].a, -.065f * owner.facing);
                Draw(ribs[0], blade, flame, phase, left, secs[^1].t);
                if (flame && blade) Burn(ribs[1], left, secs[^1].t);
            }

            /// <summary>The way his sword went burns on: a row of the game's fire along its outer edge, eaten up from the old end.</summary>
            static void Burn(Ribbon r, float left, float clock)
            {
                if (left <= .05f || Brush.Length < .5f) return;
                Flames.Start();
                int last = Brush.Steps;
                for (int i = 0; i <= last; i++)
                {
                    float t = i / (float)last, old = Mathf.Clamp01((t - left * 1.15f + .35f) / .35f);
                    Vector2 back = (Brush.Line[Mathf.Min(last, i + 1)] - Brush.Line[Mathf.Max(0, i - 1)]).normalized;
                    Flames.To(Brush.Line[i] - Brush.Side[i] * .05f, (Brush.Side[i] + back * .55f + Vector2.up * .25f).normalized, Mathf.Sin(Mathf.PI * Mathf.Clamp(t * .9f + .12f, 0f, 1f)) * .7f + .3f, Mathf.Max(old, i == 0 ? .6f : 0f));
                }
                Flames.Lay(r, .78f * (.55f + .45f * left), clock * .8f, from: clock * .37f);
            }

            static void Draw(Ribbon r, bool blade, bool flame, int phase, float left, float clock)
            {
                float width = (blade ? flame ? .34f : .29f : .103f) * Mathf.Clamp01(Brush.Length * 1.5f) * (.35f + left * .65f);
                float end = Mathf.Min(1, left * 1.7f);
                int seed = (int)(clock * 14);
                if (!flame)
                {
                    Brush.Stroke(r, width, left * .56f, end, seed, blade ? Steel : Dark(phase), blade ? Red : Light(phase), left);
                    Brush.Hair(r, 0, end, width * .46f, width * .15f, (blade || phase == 2 ? Light(phase) : Bone).WithA(left));
                    if (blade)
                    {
                        Brush.Hair(r, .04f, end * .84f, width * .53f, .012f, Bone.WithA(left));
                        Brush.Hair(r, .12f, end, -width * .58f, .012f, Red.WithA(left));
                    }
                    return;
                }
                Brush.Stroke(r, width, left * .49f, end, seed, Fire, Steel, left);
                Brush.Hair(r, 0, end, 0, width * .47f, Sun.WithA(left));
                Brush.Hair(r, 0, end * .93f, width * .17f, width * .24f, Hot.WithA(left));
            }
        }
    }

    public partial class Vfx
    {
        static void MasterFlow()
        {
            foreach (var id in new[] { A.Unsheathe, A.MasterCut, A.IaiFlash, A.Zanshin, A.SheathCounter, A.EclipseCleave, A.KickDraw, A.ElbowTurn, A.ReapAndFall,
                A.WhirlwindFall, A.RisingCut, A.LowCut, A.LungeThrust, A.Pommel, A.LeapExecution })
            {
                int count = id switch
                {
                    A.EclipseCleave or A.WhirlwindFall => 3,
                    A.MasterCut or A.KickDraw or A.ElbowTurn or A.ReapAndFall or A.LungeThrust => 2,
                    _ => 1
                };
                MasterBeats(id, count, true);
            }
            MasterBind(C.RingGlint, "flow_ring");
            MasterBind(C.UnsheatheGrip, "flow_grip");
            MasterBind(C.UnsheatheShock, "flow_draw");
            MasterBind(C.Click, "flow_click");
            MasterBind(C.EchoHangs, "flow_hang");
            MasterBind(C.EchoOpens, "flow_open");
        }

        void MasterDraw(string cue, Fighter f, Vector2 p, in CueArgs args)
        {
            var gold = TakashiLook.Edge;
            var white = TakashiLook.Hot;
            if (cue is C.RingGlint or C.UnsheatheGrip or C.Click)
            {
                MasterGlint(f, true, false);
                return;
            }
            if (cue == C.UnsheatheShock)
            {
                var at = Hips(f);
                Dyn("The draw", MeshKit.Alpha, Order + 42, .42f, false, (r, u) =>
                {
                    float k = Brush.Out(u), a = 1 - u;
                    TakashiLook.Circle(r, at, 2.7f * k, .126f * a, gold.WithA(a), .43f);
                    TakashiLook.Circle(r, at, 2.63f * k, .066f * a, white.WithA(a), .43f);
                    TakashiLook.Circle(r, at, 2.1f * k, .034f * a, TakashiLook.Steel.WithA(a), .4f);
                });
                MasterDust(Feet(f), 1.55f);
                return;
            }
            bool opens = cue == C.EchoOpens;
            var centre = p + Vector2.up * (args.size.y * .5f);
            var extent = new Vector2(args.size.x * .5f, .33f);
            var follow = args.follow;
            Track("What the sheath keeps", MeshKit.Alpha, Order + 47, opens ? .25f : Mathf.Max(.02f, args.seconds), (r, u) =>
            {
                if (!opens && follow == null) return false;
                float k = opens ? 1 - u : .32f + .68f * u;
                Brush.Straight(centre - extent, centre + extent, .035f);
                Brush.Stroke(r, opens ? .26f * k : .028f, .71f, 1, 8, TakashiLook.Steel, TakashiLook.Red, k);
                Brush.Hair(r, 0, 1, opens ? .12f * k : .008f, opens ? .047f * k : .015f, gold);
                Brush.Hair(r, 0, 1, 0, opens ? .022f * k : .009f, white);
                Brush.Spark(r, centre + extent * (2 * u - 1), 18, .18f * k, gold, white);
                return true;
            });
        }
    }
}
