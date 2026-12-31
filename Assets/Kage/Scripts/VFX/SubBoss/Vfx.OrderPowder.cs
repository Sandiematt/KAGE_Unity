using System.Collections.Generic;
using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>Black powder: grains off the rack, one yellow spark at the match, and smoke with a hard dark edge. Fire itself is short, and always inside the ink.</summary>
    public sealed class OrderPowderLook : CombatLook
    {
        internal static readonly Color Ink = KMath.Hex("#121215"), Smoke = KMath.Hex("#38393E"), Iron = KMath.Hex("#767980"), Bone = KMath.Hex("#E2DAC5"), Ember = KMath.Hex("#F6C436");
        internal const string Match = "VFX_Kage_PowderMatch", Heave = "VFX_Kage_PowderHeave", Lands = "VFX_Kage_PowderLands", Spill = "VFX_Kage_PowderSpill",
            Catches = "VFX_Kage_PowderCatches", Blast = "VFX_Kage_PowderBlast";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            // The wick takes: this is what tells Kage which of them is about to be rid of one.
            EffectCues.Register(Match, (Vector2 p, in CueArgs a) =>
            {
                if (a.owner == null) return;
                ActOnePlaces.Now(a.owner);
                var at = ActOnePlaces.Eyes(a.owner) + new Vector2(a.owner.facing * .3f, -.12f);
                Vfx.I?.PowderSpark(at, .34f, .26f);
                a.owner.CombatAudio?.PlayAt(at, "wpn_shiranui_ready", intensity: .75f, pitch: 1.25f);
            });
            EffectCues.Register(Heave, (Vector2 p, in CueArgs a) =>
            {
                if (a.owner == null) return;
                Vfx.I?.Dust(a.owner.Pos, .9f, 0f);
                a.owner.CombatAudio?.PlayAt(a.owner.Pos, "move_jump", SfxKind.Whoosh, .7f);
            });
            EffectCues.Register(Lands, (Vector2 p, in CueArgs a) =>
            {
                if (a.owner == null) return;
                Vfx.I?.Dust(a.owner.Pos, 1.2f, 0f);
                Vfx.I?.PowderGrains(a.owner.Pos + Vector2.up * .05f, Vector2.up, .4f, 7, 150f);
                a.owner.CombatAudio?.PlayAt(a.owner.Pos, "move_land_heavy", SfxKind.Land, .9f);
            });
            // It runs out of the staves where they were struck, more with every blow.
            EffectCues.Register(Spill, (Vector2 p, in CueArgs a) =>
            {
                if (a.owner == null) return;
                Vfx.I?.PowderGrains(p, new Vector2(-a.owner.facing * .5f, 1f).normalized, .4f + .35f * a.scale, 6 + Mathf.RoundToInt(10 * a.scale), 130f);
                a.owner.CombatAudio?.PlayAt(p, "wpn_kurokiba_knock", intensity: .6f + .3f * a.scale, pitch: 1.1f - .35f * a.scale);
            });
            EffectCues.Register(Catches, (Vector2 p, in CueArgs a) =>
            {
                if (a.owner == null) return;
                Vfx.I?.PowderAlight(a.owner, a.seconds);
                a.owner.CombatAudio?.PlayAt(p, "wpn_shiranui_ready", intensity: 1f, pitch: .7f);
                a.owner.CombatAudio?.PlayAt(p, "tell_danger");
            });
            EffectCues.Register(Blast, (Vector2 p, in CueArgs a) => Vfx.I?.PowderBlast(p, a.scale));
        }

        /// <summary>The middle of what he carries, as it is drawn.</summary>
        internal static Vector2 LoadOf(Fighter f)
        {
            ActOnePlaces.Now(f);
            return ActOnePlaces.Point(f, SpritePoint.Scabbard, f.Pos + new Vector2(-f.facing * .35f, 1.35f));
        }

        public override bool SpriteTrail => true;
        public override WeaponTrail Trail(Fighter f, TrailSlot slot, Transform parent, int order) =>
            slot == TrailSlot.Blade ? new Shoves(parent, order, f) : new QuietTrail();

        /// <summary>Fists and boots have no edge to catch the light. A puff of grey goes off the match instead, and it glows.</summary>
        public override bool Glint(Fighter f)
        {
            ActOnePlaces.Now(f);
            var at = ActOnePlaces.Eyes(f) + new Vector2(f.facing * .3f, -.12f);
            bool big = f.move?.id == OrderPowderMoves.Ram;
            Vfx.I?.PowderSpark(at, big ? .4f : .26f, .22f);
            f.CombatAudio?.PlayAt(at, "boss_shiden_tell_tip", intensity: big ? .8f : .55f, pitch: big ? .6f : .8f);
            return true;
        }

        public override bool Hit(Fighter attacker, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            Vfx.I?.PikeChips(p, dir, crit || w.heavy ? .5f : .3f, w.heavy ? 7 : 4, 120);
            Vfx.I?.PowderGrains(p, dir, w.heavy ? .55f : .3f, w.heavy ? 10 : 5, 110f);
            return true;
        }

        public override bool Block(Fighter attacker, Vector2 p, Vector2 dir, HitWindow w)
        {
            Vfx.I?.PikeChips(p, -dir, .28f, 4, 110);
            return true;
        }

        /// <summary>One blunt stroke behind a fist or a boot, and a wall of it behind the load.</summary>
        sealed class Shoves : DrawnCutTrail
        {
            internal Shoves(Transform parent, int order, Fighter f) : base("Powder shove", parent, .15f, order, f, MeshKit.Alpha) { }

            protected override bool Edge(Fighter f, MoveDef m, HitWindow w, out Vector2 inner, out Vector2 outer)
            {
                var at = ActOnePlaces.Contact(f, w);
                float half = m.id == OrderPowderMoves.Ram ? .24f : w.heavy ? .15f : .09f;
                Vector2 across = w.strikeVector is StrikeVector.HighOverhead or StrikeVector.Upward ? Vector2.right * f.facing : Vector2.up;
                (inner, outer) = (at - across * half, at + across * half);
                return true;
            }

            protected override void DrawStroke(List<Section> secs, bool live)
            {
                var r = ribs[0];
                for (int band = 0; band < 2; band++)
                {
                    r.Break();
                    foreach (var s in secs)
                    {
                        float fade = 1f - s.age * s.age, width = fade * Mathf.Min(1f, 4f * s.along);
                        Vector2 mid = (s.a + s.b) / 2f, half = (s.b - s.a) * (.5f * width);
                        Color c = (band == 0 ? Ink : Bone).WithA(band == 0 ? .88f * fade : fade);
                        if (band == 0) r.Add(mid - half, mid + half, c, c);
                        else r.Add(mid + half * .55f, mid + half * .8f, c, c);
                    }
                }
            }
        }
    }

    public partial class Vfx
    {
        /// <summary>The match takes: a small yellow star inside a black one, so that it stands out on a pale sky.</summary>
        internal void PowderSpark(Vector2 at, float size, float seconds)
        {
            Dyn("Powder spark", MeshKit.Alpha, Order + 46, seconds, false, (r, u) =>
            {
                float grown = Mathf.Min(1f, u * 5f) * (1f - u * u);
                GlintShape(r, at, size * grown * 1.25f, 45f, OrderPowderLook.Ink, OrderPowderLook.Ink);
                GlintShape(r, at, size * grown * .8f, 45f, OrderPowderLook.Bone, OrderPowderLook.Ember);
            });
        }

        /// <summary>Loose powder: black grains, a bone one among them, that fly and fall.</summary>
        internal void PowderGrains(Vector2 at, Vector2 dir, float length, int count, float spread)
        {
            float angle = KMath.Ang(dir);
            Dyn("Powder grains", MeshKit.Alpha, Order + 43, .42f, false, (r, u) =>
            {
                float t = KMath.Apply(Ease.OutQuad, u);
                for (int i = 0; i < count; i++)
                {
                    float own = .45f + .55f * ((i * 5 % 9) / 8f), size = length * .075f * (1f - .8f * u) * (.7f + .5f * (i % 3) / 2f);
                    Vector2 c = at + KMath.Dir(angle + spread * ((i + .5f) / count - .5f)) * (length * own * (.15f + 1.1f * t)) + Vector2.down * (1.5f * length * u * u);
                    Vector2 x = KMath.Dir(i * 41f + 160f * u) * size, y = Vector2.Perpendicular(x);
                    Color dark = i % 5 == 3 ? OrderPowderLook.Bone : i % 2 == 0 ? OrderPowderLook.Ink : OrderPowderLook.Smoke;
                    r.Break();
                    r.Add(c - x, c - y, dark, dark);
                    r.Add(c + y, c + x, dark, dark);
                }
            });
        }

        /// <summary>
        /// The rack burns. For as long as the fuse has: flames with a black rim out of the kegs, smoke over them, and on the floor the ring he will take with him, which closes from
        /// its rim to his feet as the time runs out. The last third of a second it is whole and black.
        /// </summary>
        internal void PowderAlight(Fighter f, float seconds)
        {
            Track("Powder alight", MeshKit.Alpha, Order + 42, seconds + 2f, (r, u) =>
            {
                if (f == null || f.rig == null || f.ctx?.Things?.RackBurns(f) != true) return u * (seconds + 2f) < .05f && f != null && f.rig != null;
                var at = OrderPowderLook.LoadOf(f);
                float t = u * (seconds + 2f), rush = 7f + 9f * Mathf.Clamp01(t / seconds);
                for (int band = 0; band < 3; band++)
                    for (int k = 0; k < 5; k++)
                    {
                        float beat = .5f + .5f * Mathf.Sin(t * rush + k * 2.1f), tall = (.34f + .26f * beat) * (band == 0 ? 1.22f : band == 1 ? .86f : .45f);
                        float half = .13f * (band == 0 ? 1.35f : band == 1 ? .85f : .42f);
                        Vector2 root = at + new Vector2((k - 2) * .13f, .12f + .1f * (k % 2)), lean = new(-.1f * Mathf.Sin(t * 5f + k), 1f);
                        Color c = band == 0 ? OrderPowderLook.Ink : band == 1 ? new Color(.86f, .36f, .12f) : OrderPowderLook.Ember;
                        r.Break();
                        r.Add(root - Vector2.up * .06f, root - Vector2.up * .06f, c, c);
                        r.Add(root + lean * (tall * .3f) + Vector2.left * half, root + lean * (tall * .3f) + Vector2.right * half, c, c);
                        r.Add(root + lean * tall, root + lean * tall, c, c);
                    }
                return true;
            });
            Track("Powder ring", MeshKit.Alpha, Order - 1, seconds + 2f, (r, u) =>
            {
                if (f == null || f.rig == null || f.ctx?.Things?.RackBurns(f) != true) return u * (seconds + 2f) < .05f && f != null && f.rig != null;
                float gone = Mathf.Clamp01(u * (seconds + 2f) / seconds);
                var at = new Vector2(f.Pos.x, f.Floor + .025f);
                const float Wide = 2.4f, Tall = .15f;
                StalkerDisc(r, at, Wide, Tall, 0f, OrderPowderLook.Ink.WithA(.16f + (gone > .8f ? .3f : 0f)));
                StalkerDisc(r, at, Wide, Tall, .93f, OrderPowderLook.Ink);
                StalkerDisc(r, at, Wide * .93f, Tall * .93f, .96f, OrderPowderLook.Ember);
                float left = Mathf.Max(.04f, 1f - gone);
                StalkerDisc(r, at, Wide * left, Tall * left, .9f, OrderPowderLook.Ink);
                return true;
            });
        }

        /// <summary>The whole rack: a black burst with a short fire in it, planks and hoops out of that, and smoke that stands for a second.</summary>
        internal void PowderBlast(Vector2 at, float radius)
        {
            Dyn("Powder blast", MeshKit.Alpha, Order + 48, .5f, false, (r, u) =>
            {
                float t = KMath.Apply(Ease.OutExpo, u), fade = 1f - Mathf.InverseLerp(.45f, 1f, u);
                for (int band = 0; band < 3; band++)
                {
                    float share = band == 0 ? 1f : band == 1 ? .74f * (1f - u) : .46f * (1f - 1.6f * u);
                    if (share <= 0f) continue;
                    Color c = (band == 0 ? OrderPowderLook.Ink : band == 1 ? new Color(.86f, .36f, .12f) : OrderPowderLook.Ember).WithA(fade);
                    const int Points = 26;
                    r.Break();
                    for (int i = 0; i <= Points; i++)
                    {
                        float spike = i % 2 == 0 ? .92f + .16f * (i * 7 % 5 / 4f) : .6f;
                        r.Add(at, at + KMath.Dir(i * 360f / Points + band * 5f) * (radius * t * share * spike), c, c);
                    }
                }
            });
            BreakerSplinters(at, Vector2.up, radius * .7f, 12, 330f, .6f);
            PowderGrains(at, Vector2.up, radius * .8f, 22, 340f);
            for (int i = 0; i < 14; i++) Puff(at + KMath.Dir(i * 26f) * (radius * .3f), KMath.Dir(i * 26f) * 1.7f + Vector2.up * .8f, new Color(.16f, .15f, .16f, .85f), .5f, 1.1f);
            for (int i = 0; i < 10; i++) Embers(at, KMath.Dir(i * 36f) * 5f, new Color(1f, .6f, .2f), .09f, .55f);
        }
    }
}
