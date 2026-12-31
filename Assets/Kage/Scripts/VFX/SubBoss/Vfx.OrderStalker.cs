using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>Three scratches of ink with bone in them, chips of tile, and the shadow that lies where it will come down.</summary>
    public sealed class OrderStalkerLook : CombatLook
    {
        internal static readonly Color Ink = KMath.Hex("#0E0F12"), Iron = KMath.Hex("#70757C"), Slate = KMath.Hex("#3A3F48"), Bone = KMath.Hex("#E5DDC9"), Tile = KMath.Hex("#F0C946");
        internal const string Shadow = "VFX_Kage_StalkerShadow", Leaves = "VFX_Kage_StalkerLeaves", Landing = "VFX_Kage_StalkerLanding", Scrape = "VFX_Kage_StalkerScrape";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            EffectCues.Register(Shadow, (Vector2 p, in CueArgs a) => Vfx.I.StalkerShadow(a.owner));
            EffectCues.Register(Leaves, (Vector2 p, in CueArgs a) =>
            {
                if (a.owner == null) return;
                Vfx.I.Dust(a.owner.Pos, .7f, -a.owner.facing);
                Vfx.I.StalkerTiles(a.owner.Pos + Vector2.up * .04f, Vector2.up, .3f, 4, 150);
                a.owner.CombatAudio?.PlayAt(a.owner.Pos, "move_jump", SfxKind.Whoosh, .8f);
            });
            EffectCues.Register(Landing, (Vector2 p, in CueArgs a) =>
            {
                if (a.owner == null) return;
                var at = a.owner.Pos + new Vector2(a.owner.facing * .5f, .04f);
                Vfx.I.Dust(at, 1f, 0f);
                Vfx.I.StalkerTiles(at, Vector2.up, .62f, 8, 160);
                a.owner.CombatAudio?.PlayAt(at, "wpn_kurokiba_knock", intensity: .8f, pitch: 1.12f);
            });
            // It holds on to the wall behind it: four scratches down the plaster, and the sound of them.
            EffectCues.Register(Scrape, (Vector2 p, in CueArgs a) =>
            {
                if (a.owner == null) return;
                var at = a.owner.Pos + new Vector2(-a.owner.facing * .42f, 1.35f);
                Vfx.I.StalkerScrape(at);
                Vfx.I.StalkerTiles(at, new Vector2(a.owner.facing, .3f).normalized, .34f, 5, 120);
                a.owner.CombatAudio?.PlayAt(at, "boss_shiden_tell_tip", intensity: .8f, pitch: .8f);
            });
        }

        public override bool SpriteTrail => true;
        public override WeaponTrail Trail(Fighter f, TrailSlot slot, Transform parent, int order) =>
            slot == TrailSlot.Blade ? new Scratches(f, parent, order) : new QuietTrail();

        /// <summary>The hand that will strike opens: its claws catch the light a third of a second ahead.</summary>
        public override bool Glint(Fighter f)
        {
            ActOnePlaces.Now(f);
            var at = ActOnePlaces.Weapon(f, .8f);
            if (NextIsLeft(f)) ActOnePlaces.OffWeapon(f, .8f, out at);
            bool big = f.move?.id is OrderStalkerMoves.Drop or OrderStalkerMoves.Leap or OrderStalkerMoves.Wall;
            Vfx.I?.StalkerGlint(at, big ? .34f : .24f, f.facing);
            f.CombatAudio?.PlayAt(at, "boss_shiden_tell_tip", intensity: big ? .8f : .52f, pitch: big ? 1.02f : 1.3f);
            return true;
        }

        static bool NextIsLeft(Fighter f)
        {
            if (f.move == null) return false;
            if (f.move.hits.Count == 0) return f.MoveTime > 24f;            // the second nail
            foreach (var w in f.move.hits) if (w.from > f.MoveTime) return w.points[0] == HitPoint.BladeN;
            return false;
        }

        public override bool Hit(Fighter attacker, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            Vfx.I?.PikeChips(p, dir, crit || w.heavy ? .46f : .3f, w.heavy ? 6 : 4, 100);
            if (w.heavy) Vfx.I?.StalkerTiles(p, dir, .4f, 4, 110);
            return true;
        }

        public override bool Block(Fighter attacker, Vector2 p, Vector2 dir, HitWindow w)
        {
            Vfx.I?.PikeChips(p, -dir, .26f, 4, 110);
            return true;
        }

        /// <summary>What three claws leave behind them, side by side. The kick draws one broad stroke.</summary>
        sealed class Scratches : DrawnCutTrail
        {
            internal Scratches(Fighter f, Transform parent, int order) : base("Stalker scratches", parent, .13f, order, f, MeshKit.Alpha) { }
            protected override bool Turns => true;
            bool _kick;

            protected override bool Edge(Fighter f, MoveDef m, HitWindow w, out Vector2 inner, out Vector2 outer)
            {
                _kick = !w.sword;
                outer = ActOnePlaces.Contact(f, w);
                inner = ActOnePlaces.Weapon(f, .35f);
                if (w.points[0] == HitPoint.BladeN) ActOnePlaces.OffWeapon(f, .35f, out inner);
                if (_kick) (inner, outer) = (outer - Vector2.up * .1f, outer + Vector2.up * .1f);
                else if ((outer - inner).sqrMagnitude < .02f) inner = outer + new Vector2(-f.facing * .15f, 0f);
                return true;
            }

            protected override void DrawStroke(List<Section> secs, bool live)
            {
                var r = ribs[0];
                int lines = _kick ? 1 : 3;
                for (int band = 0; band < 2; band++)
                    for (int i = 0; i < lines; i++)
                    {
                        r.Break();
                        foreach (var s in secs)
                        {
                            float fade = 1f - s.age * s.age, taper = Mathf.Min(1f, 4f * s.along);
                            Vector2 span = s.b - s.a, across = span.normalized, at = s.a + span * (_kick ? .5f : .3f + .33f * i);
                            float half = (_kick ? .1f : .036f + .008f * i) * fade * taper * (band == 0 ? 1f : _kick ? .16f : .34f);
                            Color c = (band == 0 ? Ink : Bone).WithA(fade);
                            r.Add(at - across * half, at + across * half, c, c);
                        }
                    }
            }
        }
    }

    public partial class Vfx
    {
        /// <summary>
        /// Its shadow on the floor from the first frames of the crouch on. It runs along under Kage while the Stalker gathers, thin and wide; when it leaves the ground the
        /// shadow stops, closes and turns black. It covers what the claws reach. A thin line of bone inside the rim shows it on a dark floor as on a pale one.
        /// </summary>
        internal void StalkerShadow(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (m == null || m.vaultTo <= m.vaultFrom) return;
            Track("Stalker shadow", MeshKit.Alpha, Order - 1, 2f, (r, u) =>
            {
                if (!ActOnePlaces.Playing(f, m) || f.MoveTime > m.vaultTo + 2f) return false;
                float grown = Mathf.Clamp01(f.MoveTime / 9f), gone = Mathf.InverseLerp(m.vaultFrom, m.vaultTo, f.MoveTime);
                bool locked = f.MoveTime >= m.vaultFrom;
                Vector2 at = f.LandingOf(m);
                float side = f.opponent != null && f.opponent.Pos.x < at.x ? -1f : 1f;
                at += new Vector2(side * .5f, .025f);
                float half = (locked ? Mathf.Lerp(.95f, .72f, gone) : 1.05f) * grown, tall = .075f + .03f * gone;
                Color fill = OrderStalkerLook.Ink.WithA(locked ? Mathf.Lerp(.62f, .9f, gone) : .4f * grown), rim = OrderStalkerLook.Ink.WithA(grown), line = OrderStalkerLook.Bone.WithA((locked ? .95f : .6f) * grown);
                StalkerDisc(r, at, half, tall, 0f, fill);
                StalkerDisc(r, at, half, tall, .8f, rim);
                StalkerDisc(r, at, half * .8f, tall * .8f, .88f, line);
                return true;
            });
        }

        /// <summary>A disc that lies on the floor, or the ring of it outside <paramref name="hole"/> (a part of its size).</summary>
        static void StalkerDisc(Ribbon r, Vector2 at, float half, float tall, float hole, Color c)
        {
            const int N = 28;
            r.Break();
            for (int i = 0; i <= (hole > 0f ? N : N / 2); i++)
            {
                float a = i * 2f * Mathf.PI / N;
                if (hole > 0f)
                {
                    var way = new Vector2(Mathf.Cos(a) * half, Mathf.Sin(a) * tall);
                    r.Add(at + way * hole, at + way, c, c);
                }
                else r.Add(at + new Vector2(Mathf.Cos(a) * half, -Mathf.Sin(a) * tall), at + new Vector2(Mathf.Cos(a) * half, Mathf.Sin(a) * tall), c, c);
            }
        }

        /// <summary>Three claws open: three short hooks, ink with a bone edge.</summary>
        internal void StalkerGlint(Vector2 at, float size, float facing)
        {
            Dyn("Stalker glint", MeshKit.Alpha, Order + 45, .2f, false, (r, u) =>
            {
                float open = Mathf.Min(1f, u * 5f), fade = 1f - u * u;
                for (int pass = 0; pass < 2; pass++)
                    for (int k = -1; k <= 1; k++)
                    {
                        r.Break();
                        Color c = (pass == 0 ? OrderStalkerLook.Ink : k == 0 ? OrderStalkerLook.Tile : OrderStalkerLook.Bone).WithA(fade);
                        for (int i = 0; i <= 6; i++)
                        {
                            float t = i / 6f * open;
                            var way = KMath.Dir(38f * k + 34f - 58f * t);
                            way.x *= facing;
                            Vector2 p = at + way * (size * (.2f + t)), across = Vector2.Perpendicular(way) * (size * (pass == 0 ? .11f : .05f) * (1f - .9f * t));
                            r.Add(p - across, p + across, c, c);
                        }
                    }
            });
        }

        /// <summary>Broken tile from <paramref name="at"/>: dark, square, one lip of bone each, one of them yellow.</summary>
        internal void StalkerTiles(Vector2 at, Vector2 dir, float length, int count, float spread)
        {
            float angle = KMath.Ang(dir);
            Dyn("Stalker tiles", MeshKit.Alpha, Order + 43, .34f, false, (r, u) =>
            {
                float t = KMath.Apply(Ease.OutQuad, u);
                for (int i = 0; i < count; i++)
                {
                    float own = .6f + .4f * ((i * 5 % 7) / 6f);
                    Vector2 centre = at + KMath.Dir(angle + spread * ((i + .5f) / count - .5f)) * (length * own * (.2f + t)) + Vector2.down * (.9f * length * u * u);
                    Vector2 along = KMath.Dir(i * 67f + (i % 2 == 0 ? 210f : -170f) * u) * (length * .13f * own * (1f - .7f * u)), across = Vector2.Perpendicular(along) * .7f;
                    Color dark = i % 3 == 0 ? OrderStalkerLook.Slate : OrderStalkerLook.Ink, lip = i == 1 ? OrderStalkerLook.Tile : OrderStalkerLook.Bone;
                    r.Break();
                    r.Add(centre - along - across, centre - along + across, dark, dark);
                    r.Add(centre + along - across, centre + along + across, dark, dark);
                    r.Break();
                    r.Add(centre + along * .65f - across, centre + along * .65f + across, lip, lip);
                    r.Add(centre + along - across, centre + along + across, lip, lip);
                }
            });
        }

        /// <summary>Four scratches down a wall, for as long as it hangs there.</summary>
        internal void StalkerScrape(Vector2 at)
        {
            Dyn("Stalker scrape", MeshKit.Alpha, Order - 1, .6f, false, (r, u) =>
            {
                float down = .5f * KMath.Apply(Ease.OutQuad, Mathf.Clamp01(u * 2.4f)), fade = 1f - Mathf.InverseLerp(.6f, 1f, u);
                for (int pass = 0; pass < 2; pass++)
                    for (int k = 0; k < 4; k++)
                    {
                        Vector2 top = at + new Vector2(.07f * (k - 1.5f), .03f * (k % 2)), low = top + Vector2.down * (down * (1f - .12f * (k % 3)));
                        float half = pass == 0 ? .019f : .007f;
                        Color c = (pass == 0 ? OrderStalkerLook.Ink : OrderStalkerLook.Bone).WithA(fade);
                        r.Break();
                        r.Add(top + Vector2.left * half, top + Vector2.right * half, c, c);
                        r.Add(low, low, c, c);
                    }
            });
        }
    }
}
