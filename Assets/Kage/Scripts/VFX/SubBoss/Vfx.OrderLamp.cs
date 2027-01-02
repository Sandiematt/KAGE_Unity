using System.Collections.Generic;
using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Lamp oil: every flame has a hard black rim, a burnt orange body and a small yellow heart, because the act's sky is as pale as fire is. Nothing white, and no glow.
    /// </summary>
    public sealed class OrderLampLook : CombatLook
    {
        internal static readonly Color Ink = KMath.Hex("#121215"), Soot = KMath.Hex("#34343A"), Iron = KMath.Hex("#6A6F76"), Bone = KMath.Hex("#CAC1AB"),
            Fire = KMath.Hex("#D8571C"), Heart = KMath.Hex("#FAC42E");
        internal const string Flare = "VFX_Kage_LampFlare", Sets = "VFX_Kage_LampSets", Flies = "VFX_Kage_LampFlies", Ember = "VFX_Kage_LampEmber", Splash = "VFX_Kage_LampSplash",
            Catches = "VFX_Kage_LampCatches", Burst = "VFX_Kage_LampBurst";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            // The sign of all of them: the wick is turned up, and for as long as it is the keeper has not struck yet.
            EffectCues.Register(Flare, (Vector2 p, in CueArgs a) =>
            {
                if (a.owner == null) return;
                Vfx.I?.LampFlare(a.owner, a.owner.move);
                a.owner.CombatAudio?.PlayAt(LampOf(a.owner), "wpn_shiranui_ready", intensity: .9f, pitch: a.owner.move?.id == OrderLampMoves.Ring ? 1.3f : .92f);
                a.owner.CombatAudio?.PlayAt(LampOf(a.owner), "boss_shiden_tell_tip", intensity: .45f, pitch: .7f);
            });
            EffectCues.Register(Sets, (Vector2 p, in CueArgs a) =>
            {
                if (a.owner == null) return;
                var at = LampOf(a.owner);
                Vfx.I?.Dust(new Vector2(at.x, a.owner.Floor), .9f, a.owner.facing);
                Vfx.I?.LampSparks(at, new Vector2(a.owner.facing, .5f).normalized, .8f, 12, 110f);
                a.owner.CombatAudio?.PlayAt(at, "wpn_kurokiba_knock", intensity: .8f, pitch: 1.25f);
                a.owner.CombatAudio?.PlayAt(at, "swing_shiranui_heavy", intensity: .9f, pitch: .8f);
            });
            EffectCues.Register(Flies, (Vector2 p, in CueArgs a) =>
            {
                if (a.owner == null) return;
                var at = LampOf(a.owner);
                Vfx.I?.LampSparks(at, new Vector2(a.owner.facing, .4f).normalized, .7f, 9, 80f);
                a.owner.CombatAudio?.PlayAt(at, "swing_shiranui_quick", intensity: 1f, pitch: .85f);
            });
            EffectCues.Register(Ember, (Vector2 p, in CueArgs a) => Vfx.I?.LampEmber(a.follow));
            EffectCues.Register(Splash, (Vector2 p, in CueArgs a) =>
            {
                Vfx.I?.LampCrown(p, .75f, .3f, 9);
                Vfx.I?.LampSparks(p, Vector2.up, .8f, 10, 190f);
                a.owner?.CombatAudio?.PlayAt(p, "wpn_shiranui_hit_heavy", SfxKind.Thud, .8f);
            });
            EffectCues.Register(Catches, (Vector2 p, in CueArgs a) =>
            {
                Vfx.I?.LampSparks(p + Vector2.up * .05f, Vector2.up, .45f, 5, 120f);
                a.owner?.CombatAudio?.PlayAt(p, "swing_shiranui_light", intensity: .55f, pitch: .75f);
            });
            EffectCues.Register(Burst, (Vector2 p, in CueArgs a) =>
            {
                Vfx.I?.LampCrown(p, 1.65f, .42f, 19);
                Vfx.I?.LampSparks(p + Vector2.up * .1f, Vector2.up, 1.5f, 18, 200f);
                Vfx.I?.Dust(p, 1.5f, 0f);
                GameFeel.Shake(.22f);
                a.owner?.CombatAudio?.PlayAt(p, "throw_slam", SfxKind.Thud, .9f);
                a.owner?.CombatAudio?.PlayAt(p, "swing_shiranui_heavy", intensity: 1f, pitch: .7f);
            });
        }

        /// <summary>The middle of the lamp as it is drawn, whatever end of the pole strikes.</summary>
        internal static Vector2 LampOf(Fighter f)
        {
            ActOnePlaces.Now(f);
            return ActOnePlaces.Point(f, SpritePoint.Scabbard, f.Pos + new Vector2(f.facing * .85f, 1.8f));
        }

        public override bool SpriteTrail => true;
        public override WeaponTrail Trail(Fighter f, TrailSlot slot, Transform parent, int order) => slot == TrailSlot.Blade ? new Strokes(f, parent, order) : new QuietTrail();

        /// <summary>The iron foot catches the light before it comes.</summary>
        public override bool Glint(Fighter f)
        {
            ActOnePlaces.Now(f);
            var at = ActOnePlaces.Contact(f);
            Vfx.I?.LampGlint(at, .24f);
            f.CombatAudio?.PlayAt(at, "boss_shiden_tell_tip", intensity: .55f, pitch: 1.15f);
            return true;
        }

        public override bool Hit(Fighter attacker, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            Vfx.I?.PikeChips(p, dir, crit || w.heavy ? .46f : .3f, w.heavy ? 6 : 4, 110);
            if (attacker.move?.id == OrderLampMoves.Sweep) Vfx.I?.LampSparks(p, dir, .8f, 12, 120f);
            return true;
        }

        public override bool Block(Fighter attacker, Vector2 p, Vector2 dir, HitWindow w)
        {
            Vfx.I?.PikeChips(p, -dir, .27f, 4, 110);
            if (attacker.move?.id == OrderLampMoves.Sweep) Vfx.I?.LampSparks(p, -dir, .45f, 6, 100f);
            return true;
        }

        /// <summary>Behind the lamp a ragged band of fire inside its ink, behind the iron foot one blunt grey stroke.</summary>
        sealed class Strokes : DrawnCutTrail
        {
            internal Strokes(Fighter f, Transform parent, int order) : base("Lamp stroke", parent, .16f, order, f, MeshKit.Alpha) { }
            bool _lamp;

            protected override bool Edge(Fighter f, MoveDef m, HitWindow w, out Vector2 inner, out Vector2 outer)
            {
                _lamp = m.id == OrderLampMoves.Sweep;
                var at = ActOnePlaces.Contact(f, w);
                float half = _lamp ? .2f : w.heavy ? .1f : .07f;
                Vector2 across = w.strikeVector is StrikeVector.Thrust or StrikeVector.Mid ? Vector2.up : Vector2.right * f.facing;
                (inner, outer) = (at - across * half, at + across * half);
                return true;
            }

            protected override void DrawStroke(List<Section> secs, bool live)
            {
                var r = ribs[0];
                for (int band = 0; band < (_lamp ? 3 : 2); band++)
                {
                    r.Break();
                    foreach (var s in secs)
                    {
                        float fade = 1f - s.age * s.age, wide = fade * Mathf.Min(1f, 4f * s.along);
                        Vector2 mid = (s.a + s.b) / 2f, half = (s.b - s.a) * (.5f * wide);
                        if (_lamp)
                        {
                            float share = band == 0 ? 1f : band == 1 ? .74f : .34f, lick = .82f + .18f * Mathf.Sin(s.t * 74f + band);
                            Color c = (band == 0 ? Ink : band == 1 ? Fire : Heart).WithA(fade);
                            r.Add(mid - half * share, mid + half * (share * lick), c, c);
                        }
                        else if (band == 0) r.Add(mid - half, mid + half, Ink.WithA(.9f * fade), Ink.WithA(.9f * fade));
                        else r.Add(mid + half * .3f, mid + half * .62f, Bone.WithA(fade), Bone.WithA(fade));
                    }
                }
            }
        }
    }

    public partial class Vfx
    {
        /// <summary>One tongue of fire: black, orange and yellow inside each other. <paramref name="lean"/> metres its point is blown aside.</summary>
        static void LampTongue(Ribbon r, Vector2 root, float half, float tall, float lean, int band, float a)
        {
            float share = band == 0 ? 1f : band == 1 ? .72f : .36f, high = band == 0 ? 1f : band == 1 ? .84f : .5f;
            Color c = (band == 0 ? OrderLampLook.Ink : band == 1 ? OrderLampLook.Fire : OrderLampLook.Heart).WithA(a);
            root += Vector2.up * (band * .012f);
            half *= share;
            tall *= high;
            r.Break();
            r.Add(root - Vector2.right * (half * .7f), root + Vector2.right * (half * .7f), c, c);
            for (int k = 1; k <= 4; k++)
            {
                float t = k / 4f, w = half * (k == 1 ? 1f : k == 2 ? .72f : k == 3 ? .34f : 0f);
                Vector2 at = root + new Vector2(lean * t * t + half * .3f * Mathf.Sin(t * 5f + root.x * 9f) * (1f - t), tall * t);
                r.Add(at - Vector2.right * w, at + Vector2.right * w, c, c);
            }
        }

        /// <summary>
        /// A stretch of floor that burns, for as long as its <see cref="Hazard"/> does: up at once from the near end to the far one, low again in its last third of a second. Its edges are
        /// where it stops burning, and a black line on the floor shows them. Half of the tongues stand before whoever is in it.
        /// </summary>
        internal void LampFire(Hazard h, float left, float right, float floor)
        {
            float wide = right - left;
            float shut = -1f, from = h.Owner != null ? h.Owner.facing : 1f, fire = 0f;
            const float Life = 9f;
            for (int row = 0; row < 2; row++)
            {
                bool front = row == 1;
                Track(front ? "Lamp fire" : "Lamp fire behind", MeshKit.Alpha, front ? Order + 38 : Order - 2, Life, (r, u) =>
                {
                    float now = u * Life, high;
                    if (h != null && h.Alive)
                    {
                        if (!h.Struck) return true;
                        int burnt = h.Age - h.TelegraphFrames, over = h.Def.strikeFrames - burnt;
                        high = Mathf.Min(1f, .35f + burnt / 9f) * Mathf.Clamp01(.18f + over / 22f);
                        shut = now;
                    }
                    else
                    {
                        if (shut < 0f) return false;            // it never burned
                        high = .18f * (1f - (now - shut) / .16f);
                        if (high <= 0f) return false;
                    }
                    if (!front)
                    {
                        Color scorch = OrderLampLook.Ink.WithA(.8f);
                        r.Break();
                        r.Add(new Vector2(left, floor), new Vector2(left, floor + .035f), scorch, scorch);
                        r.Add(new Vector2(right, floor), new Vector2(right, floor + .035f), scorch, scorch);
                    }
                    fire = high;
                    if (front && h != null && h.Alive && h.Struck && h.Age % 9 == 0)
                        Puff(new Vector2(left + wide * (.5f + .45f * Mathf.Sin(h.Age * 1.7f)), floor + .4f), new Vector2(.1f, .7f), new Color(.13f, .13f, .14f, .55f), .2f, .8f);
                    return true;
                });
            }
            // the fire itself is the game's (Flames.cs): one row behind whoever is in it, a lower one before him
            for (int row = 0; row < 2; row++)
            {
                bool front = row == 1;
                Track(front ? "Lamp flames" : "Lamp flames behind", Flames.Paint(FlamePaint.Ember), front ? Order + 39 : Order - 1, Life, (r, u) =>
                {
                    if (h == null || !h.Alive) { if (shut < 0f || u * Life - shut > .16f) return false; }
                    else if (!h.Struck) return true;
                    Flames.Ground(r, left - .05f, right + .05f, floor - .02f, (front ? .55f : .98f) * Mathf.Max(.15f, fire), u * Life, front ? .4f : .1f, .5f * (1f - fire), -from * .12f);
                    return true;
                });
            }
        }

        /// <summary>The wick turned up: black spokes and a yellow star round the lamp that grow to the moment it strikes, and go with the move.</summary>
        internal void LampFlare(Fighter f, MoveDef m)
        {
            if (m == null) return;
            float strikes = m.hits.Count > 0 ? m.hits[0].from : m.projectileFrame, begins = f.MoveTime;
            Track("Lamp flare", MeshKit.Alpha, Order + 45, 2f, (r, u) =>
            {
                if (!ActOnePlaces.Playing(f, m) || f.MoveTime >= strikes) return false;
                float t = Mathf.InverseLerp(begins, strikes, f.MoveTime), pulse = .5f + .5f * Mathf.Sin(u * 90f);
                var at = OrderLampLook.LampOf(f);
                for (int band = 0; band < 2; band++)
                    for (int k = 0; k < 8; k++)
                    {
                        float size = (.34f + .12f * t + .05f * pulse) * (k % 2 == 0 ? 1f : .74f);
                        Vector2 way = KMath.Dir(k * 45f + 11f + 26f * t), across = Vector2.Perpendicular(way) * (band == 0 ? .03f : .012f);
                        Vector2 a = at + way * (size * (.72f - .1f * t)), b = at + way * (size * (band == 0 ? 1.18f : 1.08f));
                        Color c = (band == 0 ? OrderLampLook.Ink : OrderLampLook.Heart).WithA(Mathf.Min(1f, t * 6f));
                        r.Break();
                        r.Add(a - across, a + across, c, c);
                        r.Add(b, b, c, c);
                    }
                return true;
            });
        }

        /// <summary>The ball of fire in the air: a black drop with fire in it that points back the way it came.</summary>
        internal void LampEmber(Transform ball)
        {
            if (ball == null) return;
            Vector2 last = ball.position, way = Vector2.up;
            Track("Lamp ember", MeshKit.Alpha, Order + 44, 5f, (r, u) =>
            {
                if (ball == null) return false;
                Vector2 at = ball.position;
                if ((at - last).sqrMagnitude > 1e-5f) way = Vector2.Lerp(way, (last - at).normalized, .5f).normalized;
                last = at;
                Vector2 across = Vector2.Perpendicular(way);
                for (int band = 0; band < 3; band++)
                {
                    float share = band == 0 ? 1f : band == 1 ? .76f : .42f, beat = 1f + .12f * Mathf.Sin(u * 260f + band);
                    Color c = band == 0 ? OrderLampLook.Ink : band == 1 ? OrderLampLook.Fire : OrderLampLook.Heart;
                    r.Break();
                    for (int k = 0; k <= 10; k++)
                    {
                        float t = k / 10f, along = t < .4f ? -Mathf.Cos(t / .4f * Mathf.PI / 2f) : (t - .4f) / .6f * 2.6f * beat;
                        float w = t < .4f ? Mathf.Sin(t / .4f * Mathf.PI / 2f) : Mathf.Pow(1f - (t - .4f) / .6f, .8f) * (1f + .16f * Mathf.Sin(t * 20f + u * 300f));
                        Vector2 mid = at + way * (.21f * share * along);
                        r.Add(mid - across * (.21f * share * w), mid + across * (.21f * share * w), c, c);
                    }
                }
                return true;
            });
        }

        /// <summary>A crown of fire off the floor that runs outwards: the ring, and the ember where it comes down.</summary>
        internal void LampCrown(Vector2 at, float radius, float seconds, int count)
        {
            Dyn("Lamp crown", MeshKit.Alpha, Order + 40, seconds, false, (r, u) =>
            {
                float out_ = KMath.Apply(Ease.OutCubic, u), high = Mathf.Sin(Mathf.Min(1f, u * 1.15f + .12f) * Mathf.PI);
                for (int band = 0; band < 3; band++)
                    for (int i = 0; i < count; i++)
                    {
                        float side = 2f * (i + .5f) / count - 1f, own = .75f + .25f * Mathf.Sin(i * 2.7f);
                        LampTongue(r, at + new Vector2(side * radius * (.25f + .75f * out_), 0f), .13f * Mathf.Lerp(.8f, 1.2f, radius / 1.65f), (.35f + .32f * radius) * own * high * (1f - .35f * Mathf.Abs(side)),
                            side * .28f * radius * out_, band, 1f);
                    }
            });
        }

        /// <summary>Sparks of burning oil: small black squares with a yellow or an orange face, that fly and fall.</summary>
        internal void LampSparks(Vector2 at, Vector2 dir, float length, int count, float spread)
        {
            float angle = KMath.Ang(dir);
            Dyn("Lamp sparks", MeshKit.Alpha, Order + 46, .4f, false, (r, u) =>
            {
                float t = KMath.Apply(Ease.OutQuad, u);
                for (int band = 0; band < 2; band++)
                    for (int i = 0; i < count; i++)
                    {
                        float own = .4f + .6f * ((i * 5 % 9) / 8f), size = .036f * (1f - .85f * u) * (band == 0 ? 1.7f : 1f) * (.7f + .6f * (i % 3) / 2f);
                        Vector2 c = at + KMath.Dir(angle + spread * ((i + .5f) / count - .5f)) * (length * own * (.12f + t)) + Vector2.down * (length * .9f * u * u);
                        Vector2 x = KMath.Dir(i * 53f + 200f * u) * size, y = Vector2.Perpendicular(x);
                        Color k = band == 0 ? OrderLampLook.Ink : i % 3 == 0 ? OrderLampLook.Heart : OrderLampLook.Fire;
                        r.Break();
                        r.Add(c - x, c - y, k, k);
                        r.Add(c + y, c + x, k, k);
                    }
            });
        }

        internal void LampGlint(Vector2 at, float size) => Dyn("Lamp glint", MeshKit.Alpha, Order + 45, .2f, false, (r, u) =>
        {
            float grown = size * Mathf.Min(1f, u * 5f) * (1f - u * u);
            GlintShape(r, at, grown * 1.3f, 20f, OrderLampLook.Ink, OrderLampLook.Ink);
            GlintShape(r, at, grown * .8f, 20f, OrderLampLook.Bone, OrderLampLook.Bone);
        });
    }
}
