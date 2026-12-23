using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>Yari keeps the spear's unarmed, aerial and counter options. Its ground attacks turn around the guiding hand.</summary>
    public sealed class NichirinMoves : MoveSet
    {
        static readonly HitPoint[] Edge = { HitPoint.Blade };
        readonly SpearMoves spear;
        public readonly MoveDef cut, reverse, wheel, orbit, rise, rush, fall;

        static Pose Turn(float hip, float lean, float x, float y, float angle, float slide = 0f) =>
            new Pose().Hip(-lean * 0.004f, hip, lean * 0.4f).Chest(lean).Head(-lean * 0.6f)
                .Feet(0.34f + Mathf.Abs(lean) * 0.004f, -0.32f)
                .HandF(x, y).Blade(angle).Grip().GripSpan(-0.34f, -0.68f).ShaftSlide(slide);

        static Pose Guard(float angle = 18f) => Turn(-0.12f, -10f, 0.32f, 1f, angle);

        public NichirinMoves(SpearMoves family)
        {
            spear = family;
            ShareBodyMoves(family);
            cut = new MoveDef("nichirin.cut", "Dawn Arc", 31)
                .Key(7, Turn(-0.18f, 7, 0.22f, 1.32f, 65, -0.15f))
                .Key(11, Turn(-0.2f, -22, 0.68f, 0.94f, -10f), Ease.InQuad)
                .Key(13, Turn(-0.2f, -22, 0.67f, 0.77f, -23f), Ease.Linear)
                .Key(15, Turn(-0.23f, -24, 0.66f, 0.73f, -25f), Ease.Linear)
                .Key(17, Turn(-0.23f, -24, 0.66f, 0.73f, -25f))
                .Key(31, Guard(), Ease.InOutQuad)
                .Travel(1, 11, 0.16f)
                .Hit(11, 15, Edge, 7, HitLevel.Mid, new(1.1f, 0), stun: 19, hitstop: 4)
                .Vector(StrikeVector.Mid).Segment(0.13f, 1)
                .Step(8, f => Vfx.I?.SunArc(f.Pos, f.facing, 1f, 65, -98, 1.65f, 0.56f, 0.24f / f.PlaybackRate))
                .Fx(8, 16, FxKind.TrailBlade).Sword().Cancel(17);

            reverse = new MoveDef("nichirin.reverse", "Returning Light", 34)
                .Key(6, Turn(-0.28f, -14, 0.29f, 0.78f, -30, -0.16f))
                .Key(11, Turn(-0.16f, -18, 0.53f, 1.11f, 9f), Ease.InQuad)
                .Key(12, Turn(-0.16f, -18, 0.55f, 1.41f, 30f), Ease.Linear)
                .Key(13, Turn(-0.16f, -18, 0.45f, 1.63f, 53f, 0.02f).Hip(0.19f, -0.16f, -7f), Ease.Linear)
                .Key(14, Turn(-0.16f, -18, 0.41f, 1.63f, 63f, 0.1f).Hip(0.19f, -0.16f, -7f), Ease.Linear)
                .Key(16, Turn(-0.06f, 6, 0.37f, 1.74f, 63f).Hip(0.18f, -0.06f, 2f), Ease.Linear)
                .Key(18, Turn(-0.06f, 6, 0.37f, 1.74f, 63f).Hip(0.18f, -0.06f, 2f))
                .Key(34, Guard(), Ease.InOutQuad)
                .Travel(2, 11, 0.34f).Travel(12, 16, 0.14f).Travel(19, 32, -0.47f)
                .Hit(11, 16, Edge, 7, HitLevel.Mid, new(1.1f, 0.6f), stun: 22, hitstop: 4)
                .Vector(StrikeVector.Upward).Segment(0.13f, 1)
                .Step(8, f => Vfx.I?.SunArc(f.Pos, f.facing, 1.02f, -45, 133, 1.68f, 0.68f, 0.26f / f.PlaybackRate))
                .Fx(8, 18, FxKind.TrailBlade).Sword().Cancel(18);

            // Keep angles unwrapped through the revolution. Draw the grip back as the point passes beneath the hands.
            wheel = new MoveDef("nichirin.wheel", "Sun Wheel", 44)
                .Key(5, Turn(-0.12f, 8, 0.23f, 1.48f, 102))
                .Key(9, Turn(-0.19f, -17, 0.56f, 0.97f, -6f), Ease.InQuad)
                .Key(10, Turn(-0.19f, -17, 0.33f, 0.85f, -27f), Ease.Linear)
                .Key(13, Turn(-0.1f, -8, -0.08f, 0.82f, -26f), Ease.Linear)
                .Key(15, Turn(-0.1f, -8, -0.08f, 0.82f, -26f), Ease.Linear)
                .Key(19, Turn(-0.06f, 10, 0.07f, 1.52f, -180, -0.28f), Ease.Linear)
                .Key(22, Turn(-0.08f, 8, 0.27f, 1.48f, -270, -0.1f), Ease.Linear)
                .Key(25, Turn(-0.23f, -26, 0.79f, 0.78f, -366f), Ease.Linear)
                .Key(27, Turn(-0.23f, -26, 0.78f, 0.67f, -380f).Hip(0.18f, -0.23f, -10f), Ease.Linear)
                .Key(29, Turn(-0.23f, -26, 0.79f, 0.65f, -380f).Hip(0.22f, -0.23f, -10f), Ease.Linear)
                .Key(32, Turn(-0.23f, -26, 0.79f, 0.65f, -380f).Hip(0.22f, -0.23f, -10f))
                .Key(44, Guard(-342), Ease.InOutQuad)
                .Travel(2, 9, 0.18f).Travel(10, 29, 0.17f).Travel(32, 42, -0.35f)
                .Hit(9, 13, Edge, 4, HitLevel.Mid, new(0.6f, 0), stun: 23, hitstop: 3)
                .Vector(StrikeVector.Mid).Segment(0.12f, 1)
                .Hit(25, 29, Edge, 9, HitLevel.Overhead, new(3.4f, 2.1f), stun: 26, hitstop: 7, shake: 0.24f, knockdown: true, heavy: true)
                .Vector(StrikeVector.HighOverhead).Segment(0.12f, 1)
                .Step(7, f => Vfx.I?.SunWheel(f.Pos + new Vector2(f.facing * 0.57f, 1.35f), f.facing, 1.32f, 0.43f / f.PlaybackRate))
                .Gust(26, new(8, -6)).Fx(6, 30, FxKind.TrailBlade).Sword().Normalize();

            orbit = new MoveDef("nichirin.orbit", "Horizon Sweep", 36)
                .Key(8, Turn(-0.31f, -8, 0.14f, 0.71f, 160, -0.15f))
                .Key(11, Turn(-0.38f, -28, 0.61f, 0.48f, -12f), Ease.OutExpo)
                .Key(18, Turn(-0.38f, -28, 0.59f, 0.5f, -13f), Ease.Linear)
                .Key(19, Turn(-0.38f, -28, 0.59f, 0.5f, -13f))
                .Key(36, Guard(), Ease.InOutQuad)
                .Travel(1, 11, 0.1f)
                .Hit(11, 18, Edge, 8, HitLevel.Low, new(1.6f, 2.6f), stun: 21, knockdown: true, otg: true)
                .Vector(StrikeVector.Low).Segment(0.12f, 1)
                .Step(8, f => Vfx.I?.SunArc(f.Pos, f.facing, 0.47f, 164, -405, 1.94f, 0.18f, 0.38f / f.PlaybackRate))
                .Fx(12, 12, FxKind.Dust).Sword();

            rise = new MoveDef("nichirin.rise", "Sunrise", 40)
                .Key(8, Turn(-0.32f, -17, 0.26f, 0.63f, -24, -0.2f))
                .Key(11, Turn(-0.15f, -12, 0.68f, 1.46f, 25f).Hip(0.13f, -0.15f, -5f), Ease.InQuad)
                .Key(12, Turn(-0.15f, -12, 0.68f, 1.46f, 25f).Hip(0.13f, -0.15f, -5f), Ease.Linear)
                .Key(13, Turn(-0.15f, -12, 0.53f, 1.65f, 45f).Hip(0.25f, -0.15f, -5f), Ease.Linear)
                .Key(15, Turn(-0.15f, -12, 0.13f, 1.66f, 79f, 0.2f), Ease.Linear)
                .Key(16, Turn(-0.02f, 12, 0.07f, 1.82f, 79f, 0.06f).Hip(0.07f, -0.02f, 5f), Ease.Linear)
                .Key(18, Turn(-0.02f, 12, -0.23f, 1.71f, 107f), Ease.Linear)
                .Key(40, Guard(), Ease.InOutQuad)
                .Travel(7, 11, 0.09f).Travel(12, 18, 0.06f)
                .Hit(11, 18, Edge, 9, HitLevel.Mid, new(0.8f, 6.8f), stun: 28, launch: true, heavy: true)
                .Vector(StrikeVector.Upward).Segment(0.14f, 1).JumpCancel(19)
                .Step(8, f => Vfx.I?.SunArc(f.Pos, f.facing, 1.3f, -46, 164, 1.65f, 0.96f, 0.3f / f.PlaybackRate))
                .Gust(13, new(5, 9)).Fx(10, 19, FxKind.TrailBlade).Sword();

            rush = new MoveDef("nichirin.rush", "Sunbeam", 33)
                .Key(5, Turn(-0.23f, -12, 0.19f, 0.86f, 4, -0.24f))
                .Key(8, Turn(-0.25f, -29, 0.66f, 0.89f, 4f), Ease.OutExpo)
                .Key(15, Turn(-0.23f, -24, 0.56f, 0.86f, 4f), Ease.Linear)
                .Key(33, Guard(), Ease.InOutQuad)
                .Travel(5, 8, 0.45f).Travel(9, 15, 0.6f)
                .Hit(8, 15, Edge, 8, HitLevel.Mid, new(1.8f, 0), stun: 22)
                .Vector(StrikeVector.Thrust).Segment(0.16f, 1)
                .Step(7, f => Vfx.I?.SunRush(f.Pos, f.facing, 3.2f))
                .Gust(8, new(12, 0)).Fx(7, 15, FxKind.TrailBlade).Fx(7, 7, FxKind.Dust).Sword().Cancel(19);

            fall = new MoveDef("nichirin.fall", "Daybreak", 46)
                .Key(10, Turn(-0.06f, 17, 0.06f, 1.61f, 147, -0.14f))
                .Key(14, Turn(-0.09f, 6, 0.24f, 1.55f, 99), Ease.InQuad)
                .Key(17, Turn(-0.22f, -23, 0.87f, 0.75f, 3f).Hip(0.25f, -0.22f, -9f), Ease.InQuad)
                .Key(18, Turn(-0.22f, -23, 0.87f, 0.75f, 3f).Hip(0.25f, -0.22f, -9f), Ease.Linear)
                .Key(19, Turn(-0.22f, -23, 0.79f, 0.65f, -9f, 0.14f).Hip(0.29f, -0.22f, -9f), Ease.Linear)
                .Key(20, Turn(-0.22f, -23, 0.75f, 0.62f, -4f, 0.14f).Hip(0.29f, -0.22f, -9f), Ease.Linear)
                .Key(21, Turn(-0.35f, -30, 0.81f, 0.44f, -4f, 0.04f).Hip(0.32f, -0.35f, -12f), Ease.Linear)
                .Key(22, Turn(-0.35f, -30, 0.81f, 0.44f, -4f, 0.04f).Hip(0.32f, -0.35f, -12f), Ease.Linear)
                .Key(23, Turn(-0.35f, -30, 0.81f, 0.44f, -4f, 0.04f).Hip(0.32f, -0.35f, -12f), Ease.Linear)
                .Key(30, Turn(-0.35f, -30, 0.81f, 0.44f, -4f, 0.04f).Hip(0.32f, -0.35f, -12f))
                .Key(46, Guard(), Ease.InOutQuad)
                .Travel(3, 17, 1.2f)
                .Hit(17, 23, Edge, 14, HitLevel.Overhead, new(3.4f, 2f), stun: 30, hitstop: 9, shake: 0.32f, heavy: true, knockdown: true, postureMul: 1.5f)
                .Vector(StrikeVector.HighOverhead).Segment(0.1f, 1)
                .Step(10, f => Vfx.I?.Glint(f.rig.World(B.Sword, f.BladeTipLocal), WeaponLook.Sun.hot))
                .Step(13, f => Vfx.I?.SunArc(f.Pos + Vector2.right * (f.facing * 0.45f), f.facing, 1.12f, 138, -173, 1.87f, 1, 0.32f / f.PlaybackRate, 0.48f))
                .Step(22, f => Vfx.I?.SunBreak(f.Pos, f.facing, 2.05f))
                .Gust(20, new(7, -10)).Fx(13, 23, FxKind.TrailBlade).Sword();

            cut.chain[Btn.S] = reverse;
            reverse.chain[Btn.S] = wheel;
            rush.chain[Btn.S] = wheel;
        }

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (!air && self != null && self.IsForwardDash && b is Btn.S or Btn.P) return rush;
            if (air || b != Btn.S) return spear.Select(b, fwd, dy, air, self);
            if (dy > 0) return rise;
            if (dy < 0) return orbit;
            if (fwd > 0) return fall;
            return fwd < 0 ? spear.counterGuard : cut;
        }

        public override IEnumerable<MoveDef> All
        {
            get
            {
                foreach (var m in spear.All) yield return m;
                yield return cut;
                yield return reverse;
                yield return wheel;
                yield return orbit;
                yield return rise;
                yield return rush;
                yield return fall;
            }
        }
    }
}
