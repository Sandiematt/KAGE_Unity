using UnityEngine;
using static Kage.ActOnePlaces;

namespace Kage
{
    /// <summary>Garan's iron. A bright lip on a black, broken slab, in the scar, in the compressed air and in the floor.</summary>
    public partial class Vfx
    {
        public static readonly Color GaranIron = GaranPalette.IronFar;
        public static readonly Color GaranFace = GaranPalette.IronLit;
        public static readonly Color GaranEmber = GaranPalette.Storm;
        public static readonly Color GaranCinder = GaranPalette.StormDark;
        public static readonly Color GaranHeat = Color.Lerp(GaranPalette.Horn, new Color(1f, .92f, .69f), .88f);
        public static readonly Color GaranDust = GaranPalette.HornShade;

        public void GaranCue(string cue, Vector2 p, in CueArgs a)
        {
            var f = a.owner;
            switch (cue)
            {
                case GaranAbilities.ShikoLineMarkCue: GaranMark(p, a); return;
                case GaranAbilities.ShockCue:
                case GaranAbilities.ShikoLineStrikeCue: GaranBreak(p, a, cue == GaranAbilities.ShockCue); return;
            }
            if (f == null || f.rig == null || f.move == null) return;
            switch (cue)
            {
                case GaranAbilities.ScarChargeCue:
                    if (f.move.id == "garan.draw") GaranDraw(f);
                    else if (f.move.isThrow) GaranClinch(f);
                    else GaranGather(f, false);
                    break;
                case GaranAbilities.ShikoChargeCue: GaranGather(f, true); break;
                case GaranAbilities.ChargeRushCue: GaranRush(f); break;
                case GaranAbilities.ShikoStompCue:
                    Now(f);
                    GaranSplinters(Feet(f), f.facing, .85f);
                    break;
                case GaranAbilities.ClinchSlamCue:
                    // The release has its own Quake at the victim. Here the air snaps shut between his hands.
                    GaranBlow(f, null, Vector2.down, .34f, "GaranClinchSlam");
                    break;
                case GaranAbilities.HeavyPalmWaveCue:
                    if (f.move.id == "garan.draw") { GaranRoar(f); break; }
                    goto case GaranAbilities.PalmWaveCue;
                case GaranAbilities.PalmWaveCue:
                case GaranAbilities.SeikenCue:
                case GaranAbilities.GedanKickCue:
                    var w = Window(f, 1f);
                    if (w == null) break;
                    if (GaranBlade(w)) GaranGust(f, w);
                    else GaranBlow(f, w, GaranWay(f, w), cue == GaranAbilities.HeavyPalmWaveCue ? .44f :
                        cue == GaranAbilities.SeikenCue ? .23f : .31f, cue == GaranAbilities.GedanKickCue ? "GaranShin" : "GaranPalm");
                    break;
            }
        }

        static bool GaranBlade(HitWindow w) => w?.points != null && w.points.Length > 0 && w.points[0] == HitPoint.Blade;

        void GaranRide(string name, Fighter f, float frames, System.Action<Ribbon, float> draw)
        {
            var m = f.move;
            float start = f.MoveTime;
            Now(f);
            Track(name, MeshKit.Alpha, Order + 48, (m.total + 10f) / 30f, (r, _) =>
            {
                if (!Playing(f, m) || f.MoveTime < start || f.MoveTime >= start + frames) return false;
                draw(r, (f.MoveTime - start) / frames);
                return true;
            });
        }

        // A broken-off piece of iron. The two faces share the high corner, leaving a single slant of heat.
        internal static void GaranChip(Ribbon r, Vector2 p, Vector2 d, float length, float half, Color light)
        {
            if (half < .002f) return;
            Vector2 n = new Vector2(-d.y, d.x) * half, l = d * length;
            Vector2 a = p - l * .46f - n, b = p - l * .58f + n * .72f, c = p + l * .5f + n, e = p + l * .31f - n * .68f;
            r.Break();
            r.Add(a, b, GaranIron, GaranIron);
            r.Add(e, c, GaranIron, GaranIron);
            r.AddTriangle(p - l * .32f - n * .75f, p - l * .44f + n * .39f, p + l * .32f + n * .51f, GaranFace, GaranFace, GaranFace);
            r.AddTriangle(b, c, p + l * .39f + n * .2f, light, light, light);
        }

        static Vector2 GaranWay(Fighter f, HitWindow w)
        {
            if (w.launch) return new Vector2(.38f * f.facing, .92f);
            if (w.level == HitLevel.Overhead || w.strikeVector == StrikeVector.HighOverhead || f.move.id == GaranAbilities.ShikoStompId)
                return new Vector2(.24f * f.facing, -.97f);
            return new Vector2(f.facing, w.level == HitLevel.Low ? -.16f : .05f).normalized;
        }

        // The front is broad and blunt. A bite out of the inside of each end leaves two hooks of compressed air.
        static void GaranBow(Ribbon r, Vector2 p, Vector2 d, float radius, float width, Color lip)
        {
            if (width < .003f) return;
            Vector2 n = new(-d.y, d.x);
            for (int layer = 0; layer < 3; layer++)
            {
                Color col = layer == 0 ? GaranIron : layer == 1 ? lip : GaranHeat;
                r.Break();
                for (int i = -6; i <= 6; i++)
                {
                    float t = i / 6f, curve = 1f - t * t;
                    Vector2 front = p + n * (radius * t) + d * (radius * (.72f * curve - .49f));
                    float h = width * curve * (Mathf.Abs(i) == 4 ? .43f : 1f);
                    float edge = layer == 0 ? .13f : layer == 1 ? 0f : -.11f;
                    float back = layer == 0 ? 1f : layer == 1 ? .72f : .32f;
                    r.Add(front + d * (h * edge), front - d * (h * back), col, col);
                }
            }
            r.Break();
        }

        // Fault Steps has no melee window. Its rig fallback still needs to know which foot he lifts.
        static readonly HitWindow GaranStep = new() { points = new[] { HitPoint.FootN } };

        void GaranGather(Fighter f, bool leg)
        {
            var w = Window(f, 60f);
            float left = w == null ? 8f : w.from - f.MoveTime;
            if (left <= 0f) return;
            bool high = f.move.id is "garan.stormFist" or GaranAbilities.QuakeId;
            GaranRide(leg ? "GaranShikoLift" : "GaranScar", f, Mathf.Min(high ? 12f : 8f, left), (r, u) =>
            {
                Vector2 p = leg ? Contact(f, w ?? GaranStep) : high ? (HandR(f) + HandL(f)) * .5f : Chest(f);
                float t = u * u;
                if (high) GaranBow(r, p, Vector2.up, .42f - .28f * t, .072f * (1f - t), GaranEmber);
                for (int i = 0; i < 3; i++)
                {
                    Vector2 d = KMath.Dir(32f + 120f * i + t * 26f);
                    float size = high ? 1.4f : 1f;
                    GaranChip(r, p + d * (size * (.32f - .3f * t)), d, size * (.16f - .06f * u), size * (.032f + t * .021f), GaranEmber);
                }
            });
        }

        internal void GaranTell(Fighter f)
        {
            if (f?.move == null || f.rig == null || f.move.isThrow) return;
            var w = Window(f, 60f);
            bool draw = f.move.id == "garan.draw";
            GaranRide("GaranGlint", f, 8f, (r, u) =>
            {
                Vector2 p = draw ? HandR(f) : GaranBlade(w) ? Weapon(f, .92f) : Contact(f, w);
                float s = .32f * Mathf.Min(.35f + 3f * u, 1f - u * u);
                GlintShape(r, p, 1.24f * s, 28f, GaranIron, GaranIron);
                GlintShape(r, p, s, 28f, GaranHeat, GaranEmber);
            });
        }

        void GaranClinch(Fighter f)
        {
            GaranRide("GaranClinch", f, f.move.grabTo + 1f - f.MoveTime, (r, u) =>
            {
                float s = Mathf.Clamp01(.3f + 6f * u);
                GaranBow(r, HandR(f), Vector2.up, .23f * s, .085f, UnguardableRed);
                GaranBow(r, HandL(f), Vector2.down, .23f * s, .085f, UnguardableRed);
            });
        }

        void GaranRush(Fighter f)
        {
            float length = f.move.total - f.MoveTime;
            GaranRide("GaranHornRush", f, length, (r, u) =>
            {
                float t = u * length;
                Vector2 d = Vector2.right * f.facing, head = Eyes(f), foot = Feet(f);
                for (int i = 0; i < 2; i++)
                {
                    float q = Mathf.Repeat(t / 9f + i * .5f, 1f);
                    GaranBow(r, head + d * (.16f + q * .28f), d, .26f + q * .22f, .095f * (1f - q), GaranEmber);
                }
                for (int i = 0; i < 6; i++)
                {
                    float q = Mathf.Repeat(t / 13f + i * .17f, 1f);
                    Vector2 p = foot - d * (.86f * q) + Vector2.up * (.05f + q * (1f - q) * (.3f + .18f * (i % 3)));
                    GaranChip(r, p, d, .33f * (1f - q), .083f * (1f - q), i % 3 == 0 ? GaranEmber : GaranDust);
                }
            });
        }

        // A second pressure front peels away on a named blow. Broken Palm leaves a broken spark inside it.
        void GaranBlow(Fighter f, HitWindow w, Vector2 d, float size, string name)
        {
            bool palm = f.move.id == GaranAbilities.BrokenPalmId;
            GaranRide(name, f, palm ? 10f : 7f, (r, u) =>
            {
                float pop = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(.1f + u * 3f));
                Vector2 at = w != null ? Contact(f, w) : (HandR(f) + HandL(f)) * .5f;
                Vector2 c = at + d * (size * (.1f + u * .78f));
                GaranBow(r, c, d, size * pop, size * .31f * (1f - u), GaranEmber);
                if (!palm) return;
                Vector2 n = new(-d.y, d.x);
                for (int i = -1; i <= 1; i++)
                    GaranChip(r, c - d * .12f + n * (i * .19f * pop), (d + n * (i * .56f)).normalized, .39f * pop, .045f * (1f - u), GaranHeat);
            });
        }

        internal void GaranStrike(Fighter f, HitWindow w)
        {
            if (f?.move == null || f.rig == null || f.move.id == "garan.charge") return;
            if (GaranBlade(w)) { GaranCut(f, w); return; }
            GaranBlow(f, w, GaranWay(f, w), w.heavy ? .32f : .22f, "GaranPressure");
        }

        internal void GaranContact(Vector2 p, Vector2 dir, bool guard, bool heavy)
        {
            Vector2 d = dir.sqrMagnitude > .001f ? dir.normalized : Vector2.right;
            float size = heavy ? .47f : .34f;
            Dyn(guard ? "GaranGuard" : "GaranImpact", MeshKit.Alpha, Order + 62, heavy ? .22f : .15f, true, (r, u) =>
            {
                float t = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(.1f + 2f * u));
                if (guard) GaranBow(r, p, -d, size * t, .12f * (1f - u), GaranPalette.Horn);
                for (int i = 0; i < 7; i++)
                {
                    float angle = guard ? 90f + 30f * i : 52f * i + (i % 2) * 12f;
                    Vector2 way = KMath.Dir(KMath.Ang(d) + angle);
                    float s = size * (i % 2 == 0 ? 1f : .68f);
                    Vector2 q = p + way * (s * (.56f * t + .5f * u));
                    GaranChip(r, q, way, s * (1f - u), s * .17f * (1f - u), i % 2 == 0 ? GaranEmber : GaranHeat);
                }
                GlintShape(r, p, .25f * Mathf.Clamp01(1f - u * 3f), 18f, GaranHeat, GaranHeat);
            });
        }
    }

    /// <summary>His hands drive the air. Only a blade window opens the iron trail, even in strings that mix horns, pommel and cuts.</summary>
    public sealed class GaranLook : CombatLook
    {
        public override bool SpriteTrail => true;
        public override WeaponTrail Trail(Fighter f, TrailSlot slot, Transform parent, int order) =>
            slot == TrailSlot.Blade ? new GaranTrail(f, parent) : new QuietTrail();
        public override void Strike(Fighter f, HitWindow w) => Vfx.I?.GaranStrike(f, w);
        public override bool Charge(Fighter f) => true;
        public override bool Glint(Fighter f) { Vfx.I?.GaranTell(f); return true; }
        public override bool Telegraph(Fighter f, Vector2 ground, in CueArgs a)
        {
            if (Vfx.I == null) return false;
            Vfx.I.GaranMark(ground, a);
            return true;
        }
        public override bool Quake(Fighter f, Vector2 ground)
        {
            // Ignore the move's Shockwave while he is still carrying Kage. ReleaseVictim supplies the actual landing spot.
            if (f?.move == null || f.rig == null) return false;
            if (f.move.isThrow)
            {
                if (f.opponent != null && f.opponent.state != FState.Thrown)
                {
                    Vector2 deck = new(ground.x, Floor(f));
                    Vfx.I?.GaranSplinters(deck, -f.facing, 1f);
                    Vfx.I?.GaranContact(deck + Vector2.up * .26f, Vector2.down, false, true);
                    Vfx.I?.GaranLanding(f, deck);
                }
            }
            else if (f.move.id != GaranAbilities.FallingGateId) Vfx.I?.GaranSplinters(Feet(f), f.facing, .8f);
            return true;
        }
        public override bool Hit(Fighter f, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            Vector2 at = Lands(f, w, p);
            Vfx.I?.GaranContact(at, dir, false, w.heavy || w.knockdown || crit);
            if (f?.move != null && f.move.hits.Contains(w)) Vfx.I?.GaranLanding(f, at);
            return true;
        }
        public override bool Block(Fighter f, Vector2 p, Vector2 dir, HitWindow w)
        {
            Vfx.I?.GaranContact(Lands(f, w, p), dir, true, w.heavy);
            return true;
        }
    }
}
