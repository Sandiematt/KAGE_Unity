using UnityEngine;
using static Kage.ActOnePlaces;

namespace Kage
{
    /// <summary>Shiden's lightning turns only at right angles. Each stroke keeps the straight silver point of his cross-bladed spear.</summary>
    public partial class Vfx
    {
        public static readonly Color ShidenInk = ShidenPalette.ClothFar;
        public static readonly Color ShidenDeep = ShidenPalette.AccentDeep;
        public static readonly Color ShidenViolet = ShidenPalette.Accent;
        public static readonly Color ShidenSilver = ShidenPalette.SilverHi;

        public void ShidenCue(string cue, Vector2 p, in CueArgs a)
        {
            var f = a.owner;
            switch (cue)
            {
                case ShidenAbilities.ShockCue: ShidenShock(p, a); return;
                case ShidenAbilities.RaijinWaveFlightCue: ShidenFlight(p, a); return;
            }
            if (f == null || f.rig == null || f.move == null) return;
            switch (cue)
            {
                case ShidenAbilities.ChargeGlintCue:
                    if (f.move.braceFrom >= 0 || f.move.counterFrom >= 0) ShidenStance(f);
                    else ShidenTell(f);
                    break;
                case ShidenAbilities.CrackleCue: ShidenCharge(f); break;
                case ShidenAbilities.SpearPierceCue:
                case ShidenAbilities.StormPierceCue: ShidenFork(f, cue == ShidenAbilities.StormPierceCue); break;
                case ShidenAbilities.MakiBeatCue: ShidenTurn(f, Vector2.down, "ShidenBeat"); break;
                case ShidenAbilities.LowSweepCue: ShidenTurn(f, Vector2.right * f.facing, "ShidenReap"); break;
                case ShidenAbilities.RisingFangCue: ShidenTurn(f, Vector2.up, "ShidenFang"); break;
            }
        }

        void ShidenRide(string name, Fighter f, float until, System.Action<Ribbon, float> draw, Material core = null)
        {
            var m = f.move;
            float start = f.MoveTime;
            if (until <= start) return;
            Now(f);
            Track(name, core ?? MeshKit.Alpha, core != null ? Order + 50 : Order + 49, (m.total + 8f) / 30f, (r, _) =>
            {
                if (!Playing(f, m) || f.MoveTime < start || f.MoveTime >= until) return false;
                draw(r, (f.MoveTime - start) / (until - start));
                return true;
            });
        }

        static Vector2 ShidenNormal(Vector2 d) => new(-d.y, d.x);

        static Vector2 ShidenAxis(Fighter f)
        {
            Vector2 d = Weapon(f, 1f) - Weapon(f, 0f);
            return d.sqrMagnitude < .0001f ? Vector2.right * f.facing : d.normalized;
        }

        // A long diamond with its shoulders close to the head. The tail is always the longer of the two points.
        static void ShidenPoint(Ribbon r, Vector2 a, Vector2 b, float half, Color edge)
        {
            if (half < .002f) return;
            Vector2 d = b - a, n = ShidenNormal(d.normalized) * half;
            for (int i = 0; i < 3; i++)
            {
                Color c = i == 0 ? ShidenInk : i == 1 ? edge : ShidenSilver;
                float k = i == 0 ? 1f : i == 1 ? .71f : .28f;
                Vector2 p = a + d * .72f;
                r.Break();
                r.Add(a + d * (.08f * i), a + d * (.08f * i), c, c);
                r.Add(p - n * k, p + n * k, c, c);
                r.Add(b - d * (.025f * i), b - d * (.025f * i), c, c);
            }
            r.Break();
        }

        // A single step out, across and back. Mitred corners keep the core continuous at both bends.
        static void ShidenBolt(Ribbon r, Vector2 a, Vector2 b, float step, float half, float bend = .34f)
        {
            if (half < .002f || (b - a).sqrMagnitude < .0001f) return;
            Vector2 d = (b - a).normalized, n = ShidenNormal(d), lift = n * step;
            Vector2 p = Vector2.Lerp(a, b, bend), q = Vector2.Lerp(a, b, bend + .26f);
            for (int i = 0; i < 3; i++)
            {
                float w = half * (i == 0 ? 1f : i == 1 ? .68f : .24f);
                Color c = i == 0 ? ShidenInk : i == 1 ? ShidenViolet : ShidenSilver;
                Vector2 x = (n - d * Mathf.Sign(step)) * w, y = (n + d * Mathf.Sign(step)) * w;
                r.Break();
                r.Add(a, a, c, c);
                r.Add(p - x, p + x, c, c);
                r.Add(p + lift - x, p + lift + x, c, c);
                r.Add(q + lift - y, q + lift + y, c, c);
                r.Add(q - y, q + y, c, c);
                r.Add(b, b, c, c);
            }
            r.Break();
        }

        internal static bool ShidenBlade(HitWindow w) => w?.points != null && w.points.Length > 0 && w.points[0] == HitPoint.Blade;

        internal void ShidenTell(Fighter f)
        {
            if (f?.move == null || f.rig == null || f.move.counterFrom >= 0 || f.move.braceFrom >= 0) return;
            var w = Window(f, 60f);
            if (w == null) return;
            float until = Mathf.Min(w.from, f.MoveTime + 12f);
            ShidenRide("ShidenTipGlint", f, until, (r, u) =>
            {
                Vector2 p = ShidenBlade(w) ? Weapon(f, 1f) : Contact(f, w);
                Vector2 d = ShidenBlade(w) ? ShidenAxis(f) : Vector2.right * f.facing;
                float s = Mathf.Min(.38f + u * 4f, 1f - u * u);
                Color edge = w.unguardable || w.level == HitLevel.Unblockable ? UnguardableRed : ShidenViolet;
                ShidenPoint(r, p - d * (.41f * s), p + d * (.16f * s), .061f * s, edge);
                Vector2 n = ShidenNormal(d);
                ShidenPoint(r, p - n * (.21f * s), p + n * (.09f * s), .042f * s, edge);
                ShidenPoint(r, p + n * (.21f * s), p - n * (.09f * s), .042f * s, edge);
            });
        }

        void ShidenCharge(Fighter f)
        {
            var w = Window(f, 50f);
            float until = f.MoveTime + (f.move.id == ShidenAbilities.VaultId ? 14f : 6f);
            ShidenRide("ShidenCharge", f, w != null ? Mathf.Min(until, w.from) : until, (r, u) =>
            {
                float j = Mathf.Floor(f.MoveTime / 3f);
                float side = (int)j % 2 == 0 ? 1f : -1f;
                float size = .036f * Mathf.Min(1f, Mathf.Min(.62f + u * 3f, 2.2f - 2f * u));
                Vector2 point = Weapon(f, 1f), axis = ShidenAxis(f);
                ShidenBolt(r, point - axis * (.82f - u * .24f), point, .135f * side, size, .25f + u * .22f);
            });
        }

        void ShidenStance(Fighter f)
        {
            var m = f.move;
            bool brace = m.braceFrom >= 0;
            int from = brace ? m.braceFrom : m.counterFrom, last = brace ? m.braceTo : m.counterTo;
            ShidenRide(brace ? "ShidenSetPoint" : "ShidenUpright", f, last + 1f, (r, _) =>
            {
                if (f.moveFrame < from || f.moveFrame > last) return;
                float t = f.MoveTime - from, beat = .5f + .5f * Mathf.Cos(t * .32f);
                Vector2 d = ShidenAxis(f), n = ShidenNormal(d);
                if (brace)
                {
                    // Barbs close on the point that will run him through.
                    Vector2 tip = Weapon(f, 1f);
                    ShidenPoint(r, tip - d * .74f, tip + d * .08f, .054f + .018f * beat, ShidenViolet);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        Vector2 p = tip - d * (.29f + .06f * beat);
                        ShidenBolt(r, p - d * .3f, tip, i * .13f, .029f);
                        ShidenPoint(r, p, p + (n * i - d * .6f) * .22f, .042f, ShidenViolet);
                    }
                }
                else
                {
                    // A pair of live rails brackets the upright shaft at chest height.
                    Vector2 middle = Weapon(f, .34f);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        Vector2 offset = n * (i * (.082f + beat * .022f));
                        ShidenBolt(r, middle + offset - d * .46f, middle + offset + d * .46f, i * .073f, .031f, .37f);
                        Vector2 cap = middle + d * (.35f * i);
                        ShidenPoint(r, cap - n * .19f * i, cap + n * .19f * i, .049f, ShidenViolet);
                    }
                }
            });
        }

        internal void ShidenContact(Vector2 p, Vector2 dir, bool guard, bool heavy, bool wave)
        {
            Vector2 d = dir.sqrMagnitude > .001f ? dir.normalized : Vector2.right;
            Vector2 n = ShidenNormal(d);
            Dyn(guard ? "ShidenGuard" : wave ? "ShidenWaveHit" : "ShidenImpact", MeshKit.Alpha, Order + 60, .19f, true, (r, u) =>
            {
                float t = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(.17f + u * 2.8f));
                float k = (heavy ? .49f : .36f) * t, w = .069f * (1f - u * u);
                Vector2 axis = guard ? n : wave ? Vector2.up : d;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2 q = axis * (side * k);
                    ShidenPoint(r, p + q * u, p + q, w, guard ? ShidenPalette.Silver : ShidenViolet);
                    Vector2 way = guard ? (-d + n * side).normalized : ShidenNormal(axis) * side;
                    ShidenBolt(r, p + way * (k * u), p + way * k * .89f, .11f * (1f - u), w * .54f);
                }
            });
        }

        public void ShidenAura(Fighter f, int level)
        {
            if (level < 1 || f == null || f.rig == null || f.IsAttacking || Reels(f)) return;
            Track("ShidenStatic", MeshKit.Alpha, Order + 36, .16f, (r, u) =>
            {
                if (Reels(f) || f.rig == null || f.IsAttacking) return false;
                ShidenBolt(r, Weapon(f, .46f + .2f * u), Weapon(f, .69f + .2f * u), .065f, .021f * (1f - u));
                return true;
            });
        }

        public void ShidenPhaseBurst(Fighter f)
        {
            if (f == null || f.rig == null) return;
            Dyn("ShidenStandard", MeshKit.Alpha, Order + 40, .49f, false, (r, u) =>
            {
                if (f == null || f.rig == null) return;
                Vector2 d = ShidenAxis(f), n = ShidenNormal(d);
                float open = KMath.Apply(Ease.OutQuad, Mathf.Clamp01(.17f + 1.68f * u));
                float close = KMath.Apply(Ease.InOutQuad, Mathf.InverseLerp(.35f, .92f, u));
                Vector2 start = Weapon(f, close), crest = Weapon(f, open);
                for (int i = -1; i <= 1; i += 2)
                {
                    Vector2 offset = n * (.102f * i * (1f - close));
                    ShidenPoint(r, start + offset, crest + offset, .063f * (1f - close), ShidenViolet);
                }
                float flash = Mathf.Min(Mathf.Clamp01((u - .34f) * 7f), Mathf.Clamp01((1f - u) * 3.6f));
                ShidenPoint(r, crest - d * (.53f * flash), crest + d * (.28f * flash), .11f * flash, ShidenSilver);
            });
        }

        internal void ShidenThrough(Fighter f, Vector2 p, HitWindow w)
        {
            if (f?.move == null || f.rig == null || !f.move.hits.Contains(w) || !ShidenBlade(w)) return;
            if (!(w.heavy || w.critical || w.knockdown) || !(ShidenThrust(f.move, w) || f.move.id == ShidenAbilities.SkyfallId)) return;
            Vector2 d = ShidenAxis(f);
            Dyn("ShidenThrough", MeshKit.Alpha, BehindBoth(f, 7), .31f, false, (r, u) =>
            {
                float t = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(2f * u)), w0 = 1f - u * u;
                Vector2 tail = p - d * (.69f + .15f * t), end = p + d * (.98f + .16f * t);
                ShidenBolt(r, tail, end, .28f * Mathf.Sign(d.x) * w0, .091f * w0, .45f);
            });
        }
    }

    /// <summary>Shiden's spear, its answers and the lightning where it strikes.</summary>
    public sealed class ShidenLook : CombatLook
    {
        public override bool SpriteTrail => true;
        public override WeaponTrail Trail(Fighter f, TrailSlot slot, Transform parent, int order) =>
            slot == TrailSlot.Blade ? new ShidenTrail(f, parent) : new QuietTrail();
        public override void Strike(Fighter f, HitWindow w) => Vfx.I?.ShidenStrike(f, w);
        public override bool Glint(Fighter f)
        {
            // Hold the Line has its own continuous tell, and some strings already sound a tip glint on this very frame.
            if (f?.move != null)
            {
                foreach (var cue in f.move.cues)
                    if (cue.cue == ShidenAbilities.ChargeGlintCue && cue.frame == f.moveFrame) return true;
                Vfx.I?.ShidenTell(f);
            }
            return true;
        }
        public override bool Telegraph(Fighter f, Vector2 ground, in CueArgs a)
        {
            if (Vfx.I == null) return false;
            Vfx.I.ShidenMark(ground, a);
            return true;
        }
        // The hazard or the departing wave already draws the deck at the point, well ahead of his feet.
        public override bool Quake(Fighter f, Vector2 ground) => true;
        public override bool Hit(Fighter f, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            Vector2 at = Lands(f, w, p);
            Vfx.I?.ShidenContact(at, dir, false, w.heavy || w.critical || crit, w == ShidenAbilities.RaijinWave?.hit);
            Vfx.I?.ShidenThrough(f, at, w);
            return true;
        }
        public override bool Block(Fighter f, Vector2 p, Vector2 dir, HitWindow w)
        {
            Vfx.I?.ShidenContact(Lands(f, w, p), dir, true, w.heavy, w == ShidenAbilities.RaijinWave?.hit);
            return true;
        }
    }
}
