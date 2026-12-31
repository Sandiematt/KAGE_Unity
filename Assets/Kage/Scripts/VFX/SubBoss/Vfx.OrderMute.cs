using System.Collections.Generic;
using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>One yellow knot on a shared drawing. It follows the elbow even as the two guards change sides.</summary>
    public sealed class OrderMuteLook : CombatLook
    {
        internal static readonly Color Ink = KMath.Hex("#0E0F12"), Iron = KMath.Hex("#464A50"),
            Bone = KMath.Hex("#E5DDC9"), Cord = KMath.Hex("#E8C766");

        public override bool SpriteTrail => true;
        public override WeaponTrail Trail(Fighter f, TrailSlot slot, Transform parent, int order) =>
            slot == TrailSlot.Blade ? new Sleeve(f, parent, order) : new QuietTrail();

        public override bool Glint(Fighter f)
        {
            f.CombatAudio?.PlayAt(f.Pos, "boss_akari_wrist", intensity: .46f, pitch: 1.13f);
            return true;
        }

        public override bool Hit(Fighter attacker, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            Vfx.I?.PikeChips(p, dir, crit ? .39f : .28f, 4, 102);
            return true;
        }

        public override bool Block(Fighter attacker, Vector2 p, Vector2 dir, HitWindow w)
        {
            Vfx.I?.PikeChips(p, -dir, .22f, 3, 90);
            return true;
        }

        sealed class Sleeve : WeaponTrail
        {
            readonly Fighter _owner;
            readonly Ribbon _tie;
            readonly Edge _blade;

            internal Sleeve(Fighter f, Transform parent, int order)
            {
                _owner = f;
                _blade = new Edge(f, parent, order);
                _tie = new Ribbon("Vow knot", parent, MeshKit.Alpha, order + 1);
            }

            public override void Tick(bool emit, Vector2 inner, Vector2 outer)
            {
                _blade.Tick(emit, inner, outer);
                _tie.Begin();
                if (_owner != null && _owner.rig != null && !_owner.Vanished && _owner.state != FState.KO)
                    Draw(_owner);
                _tie.End();
            }

            void Draw(Fighter f)
            {
                // Spawn ids run order_mute, order_mute#2, #3, #4 ... even across successive waves.
                string id = f.FighterId;
                bool left = !string.IsNullOrEmpty(id) && char.IsDigit(id[^1]) && (id[^1] - '0') % 2 == 0;
                var at = ActOnePlaces.Point(f, left ? SpritePoint.ElbowL : SpritePoint.ElbowR,
                    f.rig.World(left ? B.ArmNL : B.ArmFL, Vector2.zero));
                var shoulder = ActOnePlaces.Chest(f);
                var along = (shoulder - at).normalized;
                if (along.sqrMagnitude < .5f) along = Vector2.up;
                var across = Vector2.Perpendicular(along);
                Vector2 knot = at + along * .035f;
                var window = ActOnePlaces.Window(f, 15);
                float tight = window == null ? 0 : Mathf.Clamp01((f.MoveTime - window.from + 15) / 3f)
                    * Mathf.Clamp01((window.to - f.MoveTime) / 4f);
                float way = (left ? 1 : -1) * f.facing;
                float lift = window?.level == HitLevel.Low ? -.26f : .21f;
                // Two tails hang from the knot and stir; ahead of a blow they snap out straight, one a little longer than the other, and tremble until it is over.
                float time = f.ctx != null ? f.ctx.Clock.Frame / 60f : 0f;
                var (colour, flash, alpha) = f.rig.Tint;
                for (int pass = 0; pass < 2; pass++)
                {
                    Color shade = Color.Lerp(pass == 0 ? Ink : Cord, colour, flash).WithA(alpha);
                    float rim = pass == 0 ? .013f : 0f;
                    for (int tail = 0; tail < 2; tail++)
                    {
                        Vector2 slack = new Vector2((tail == 0 ? .1f : .3f) * way, -1f).normalized, taut = new Vector2(way, lift * 1.4f + (tail == 0 ? .1f : -.16f)).normalized;
                        Vector2 dir = Vector2.Lerp(slack, taut, tight).normalized, side = Vector2.Perpendicular(dir);
                        float length = (tail == 0 ? .34f : .25f) * (1f + .38f * tight);
                        _tie.Break();
                        for (int i = 0; i <= 10; i++)
                        {
                            float t = i / 10f;
                            float wave = Mathf.Lerp(.045f * Mathf.Sin(t * 4.2f - time * 3.1f + tail * 1.7f), .014f * Mathf.Sin(t * 11f - time * 46f), tight) * t;
                            Vector2 p = knot + dir * (length * t) + side * wave;
                            if (p.y < f.Floor + .03f) p.y = f.Floor + .03f;
                            float w = (.02f + .004f * tight) * (1f - .62f * t) + rim;
                            _tie.Add(p - side * w, p + side * w, shade, shade);
                        }
                    }
                    Line(knot - across * .075f, knot + across * .075f, .026f + rim, shade);
                }
            }

            void Line(Vector2 a, Vector2 b, float width, Color c)
            {
                var side = Vector2.Perpendicular((b - a).normalized) * width;
                _tie.Break();
                _tie.Add(a - side, a + side, c, c);
                _tie.Add(b - side, b + side, c, c);
            }

            public override void Dispose()
            {
                _blade.Dispose();
                if (_tie.renderer != null) MeshKit.DestroySafe(_tie.renderer.gameObject);
                MeshKit.DestroySafe(_tie.mesh);
            }
        }

        sealed class Edge : DrawnCutTrail
        {
            internal Edge(Fighter f, Transform parent, int order)
                : base("Vow edge", parent, .105f, order, f, MeshKit.Alpha) { }
            protected override bool Turns => true;

            protected override void DrawStroke(List<Section> secs, bool live)
            {
                var r = ribs[0];
                for (int band = 0; band < 2; band++)
                {
                    r.Break();
                    foreach (var s in secs)
                    {
                        float fade = 1 - s.age;
                        var span = (s.a - s.b) * (fade * Mathf.Min(1, s.along * 4));
                        var c = (band == 0 ? Ink : Bone).WithA(fade);
                        r.Add(s.b + span * (band == 0 ? 0 : .18f), s.b + span * (band == 0 ? 1 : .27f), c, c);
                    }
                }
            }
        }
    }
}
