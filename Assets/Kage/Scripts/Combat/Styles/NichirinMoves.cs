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
            cut = new MoveDef("nichirin.cut", "Dawn Arc", 28)
                .Key(5, Turn(-0.18f, 7, 0.22f, 1.32f, 65, -0.15f))
                .Key(10, Turn(-0.2f, -22, 0.51f, 0.91f, -13, 0.08f), Ease.InQuad)
                .Key(14, Turn(-0.23f, -24, 0.48f, 0.85f, -23))
                .Key(28, Guard(), Ease.InOutQuad)
                .Move(5, 10, 2.3f)
                .Hit(8, 12, Edge, 7, HitLevel.Mid, new(1.1f, 0), stun: 19, hitstop: 4)
                .Vector(StrikeVector.Mid).Segment(0.13f, 1)
                .Step(6, f => Vfx.I?.SunArc(f.Pos, f.facing, 1f, 65, -98, 1.65f, 0.56f, 0.24f / f.PlaybackRate))
                .Fx(6, 13, FxKind.TrailBlade).Sword().Cancel(13);

            reverse = new MoveDef("nichirin.reverse", "Returning Light", 30)
                .Key(4, Turn(-0.28f, -14, 0.29f, 0.78f, -30, -0.16f))
                .Key(9, Turn(-0.16f, -18, 0.52f, 1.04f, 8, 0.12f), Ease.InQuad)
                .Key(14, Turn(-0.06f, 6, 0.34f, 1.38f, 74))
                .Key(30, Guard(), Ease.InOutQuad)
                .Move(5, 10, 2.6f)
                .Hit(7, 12, Edge, 7, HitLevel.Mid, new(1.1f, 0.6f), stun: 22, hitstop: 4)
                .Vector(StrikeVector.Upward).Segment(0.13f, 1)
                .Step(5, f => Vfx.I?.SunArc(f.Pos, f.facing, 1.02f, -45, 133, 1.68f, 0.68f, 0.26f / f.PlaybackRate))
                .Fx(5, 14, FxKind.TrailBlade).Sword().Cancel(14);

            // Keep angles unwrapped through the revolution. Draw the grip back as the point passes beneath the hands.
            wheel = new MoveDef("nichirin.wheel", "Sun Wheel", 43)
                .Key(5, Turn(-0.12f, 8, 0.23f, 1.48f, 102))
                .Key(10, Turn(-0.19f, -17, 0.49f, 1.02f, -6), Ease.InQuad)
                .Key(14, Turn(-0.1f, -8, 0.4f, 1.41f, -94, -0.35f), Ease.Linear)
                .Key(18, Turn(-0.06f, 10, 0.07f, 1.52f, -180, -0.28f), Ease.Linear)
                .Key(22, Turn(-0.08f, 8, 0.27f, 1.48f, -270, -0.1f), Ease.Linear)
                .Key(26, Turn(-0.23f, -26, 0.54f, 0.89f, -373, 0.13f), Ease.Linear)
                .Key(31, Turn(-0.25f, -26, 0.5f, 0.76f, -382))
                .Key(43, Guard(-342), Ease.InOutQuad)
                .Move(6, 10, 2.3f).Move(21, 26, 3.2f)
                .Hit(9, 12, Edge, 4, HitLevel.Mid, new(0.6f, 0), stun: 23, hitstop: 3)
                .Vector(StrikeVector.Mid).Segment(0.12f, 1)
                .Hit(24, 28, Edge, 9, HitLevel.Overhead, new(3.4f, 2.1f), stun: 26, hitstop: 7, shake: 0.24f, knockdown: true, heavy: true)
                .Vector(StrikeVector.HighOverhead).Segment(0.12f, 1)
                .Step(7, f => Vfx.I?.SunWheel(f.Pos + new Vector2(f.facing * 0.57f, 1.35f), f.facing, 1.32f, 0.43f / f.PlaybackRate))
                .Gust(25, new(8, -6)).Fx(6, 29, FxKind.TrailBlade).Sword().Normalize();

            orbit = new MoveDef("nichirin.orbit", "Horizon Sweep", 35)
                .Key(7, Turn(-0.31f, -8, 0.14f, 0.71f, 160, -0.15f))
                .Key(12, Turn(-0.38f, -28, 0.44f, 0.54f, -8, 0.12f), Ease.OutExpo)
                .Key(18, Turn(-0.38f, -28, 0.47f, 0.51f, -12))
                .Key(35, Guard(), Ease.InOutQuad)
                .Move(8, 13, 1.9f)
                .Hit(10, 17, Edge, 8, HitLevel.Low, new(1.6f, 2.6f), stun: 21, knockdown: true, otg: true)
                .Vector(StrikeVector.Low).Segment(0.12f, 1)
                .Step(7, f => Vfx.I?.SunArc(f.Pos, f.facing, 0.47f, 164, -405, 1.94f, 0.18f, 0.38f / f.PlaybackRate))
                .Fx(11, 11, FxKind.Dust).Sword();

            rise = new MoveDef("nichirin.rise", "Sunrise", 37)
                .Key(6, Turn(-0.32f, -17, 0.26f, 0.63f, -24, -0.2f))
                .Key(10, Turn(-0.15f, -12, 0.47f, 1.06f, 14, 0.14f), Ease.InQuad)
                .Key(15, Turn(-0.02f, 12, 0.27f, 1.54f, 104))
                .Key(37, Guard(), Ease.InOutQuad)
                .Move(6, 11, 1.8f)
                .Hit(8, 15, Edge, 9, HitLevel.Mid, new(0.8f, 6.8f), stun: 28, launch: true, heavy: true)
                .Vector(StrikeVector.Upward).Segment(0.14f, 1).JumpCancel(16)
                .Step(6, f => Vfx.I?.SunArc(f.Pos, f.facing, 1.3f, -46, 164, 1.65f, 0.96f, 0.3f / f.PlaybackRate))
                .Gust(10, new(5, 9)).Fx(7, 16, FxKind.TrailBlade).Sword();

            rush = new MoveDef("nichirin.rush", "Sunbeam", 32)
                .Key(4, Turn(-0.23f, -12, 0.19f, 0.86f, 4, -0.24f))
                .Key(8, Turn(-0.25f, -29, 0.58f, 0.98f, 3, 0.3f), Ease.OutExpo)
                .Key(14, Turn(-0.23f, -24, 0.54f, 1.01f, 4, 0.24f))
                .Key(32, Guard(), Ease.InOutQuad)
                .Move(4, 12, 7.2f).Move(13, 16, 1f)
                .Hit(6, 14, Edge, 8, HitLevel.Mid, new(1.8f, 0), stun: 22)
                .Vector(StrikeVector.Thrust).Segment(0.16f, 1)
                .Step(5, f => Vfx.I?.SunRush(f.Pos, f.facing, 3.2f))
                .Gust(6, new(12, 0)).Fx(5, 14, FxKind.TrailBlade).Fx(5, 5, FxKind.Dust).Sword().Cancel(15);

            fall = new MoveDef("nichirin.fall", "Daybreak", 47)
                .Key(10, Turn(-0.06f, 17, 0.06f, 1.61f, 147, -0.14f))
                .Key(14, Turn(-0.09f, 6, 0.24f, 1.55f, 99), Ease.InQuad)
                .Key(19, Turn(-0.22f, -23, 0.53f, 1.04f, 4, 0.12f), Ease.InQuad)
                .Key(22, Turn(-0.35f, -30, 0.51f, 0.6f, -22, 0.08f))
                .Key(30, Turn(-0.35f, -30, 0.5f, 0.6f, -22))
                .Key(47, Guard(), Ease.InOutQuad)
                .Move(13, 20, 3.9f)
                .Hit(17, 23, Edge, 14, HitLevel.Overhead, new(3.4f, 2f), stun: 30, hitstop: 9, shake: 0.32f,
                    heavy: true, knockdown: true, postureMul: 1.5f)
                .Vector(StrikeVector.HighOverhead).Segment(0.1f, 1)
                .Step(10, f => Vfx.I?.Glint(f.rig.World(B.Sword, f.BladeTipLocal), RageArtLook.Sun.hot))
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
