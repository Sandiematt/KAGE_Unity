using Kage.CombatLab;
using UnityEngine;
using static Kage.ActOnePlaces;
using A = Kage.TakashiAbilities;
using C = Kage.TakashiCues;

namespace Kage
{
    /// <summary>The same blow can be made with the giant behind it, or under the sun.</summary>
    public sealed partial class TakashiLook : CombatLook
    {
        internal static readonly Color Bone = KMath.Hex("#fff8ec"), Ink = KMath.Hex("#1a1419"), Brass = KMath.Hex("#dfac4f"),
            Amber = KMath.Hex("#ffd84a"), Soot = KMath.Hex("#6e2c0a"), Sun = KMath.Hex("#ffb82e"), Hot = KMath.Hex("#fff6cc"), Fire = KMath.Hex("#ff6e1a"),
            Steel = KMath.Hex("#120d12"), Edge = KMath.Hex("#e8b854"), Red = KMath.Hex("#a61d2f");

        internal static int Phase(Fighter f) => A.In(f, A.InfiniteSilence) ? A.InfiniteSilence : f?.Phases?.Worn ?? A.PhaseOf(f);
        internal static Color Light(int phase) => phase switch { 1 => Edge, 2 => Amber, 3 => Sun, _ => Brass };
        internal static Color Dark(int phase) => phase switch { 1 => Steel, 2 => Soot, 3 => Fire, _ => Ink };
        internal static bool Blade(HitWindow w) => w?.points is { Length: > 0 } && w.points[0] == HitPoint.Blade;
        static Vector2 Impact(Fighter f, HitWindow w, Vector2 p) =>
            f.Sprites != null && f.move != null && f.Sprites.Set.ForMove(f.move.id) == null ? p : Lands(f, w, p);

        public override bool SpriteTrail => true;
        public override WeaponTrail Trail(Fighter f, TrailSlot slot, Transform parent, int order) =>
            slot == TrailSlot.Blade ? new SunTrail(f, parent) : new QuietTrail();
        public override bool Charge(Fighter f) => true;
        public override bool Glint(Fighter f)
        {
            if (f?.move != null && f.rig != null) Vfx.I?.MasterGlint(f, false, false);
            return true;
        }
        public override bool Hit(Fighter f, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            Vfx.I?.MasterHit(f, Impact(f, w, p), dir, crit || w?.heavy == true, false);
            return true;
        }
        public override bool Block(Fighter f, Vector2 p, Vector2 dir, HitWindow w)
        {
            Vfx.I?.MasterHit(f, Impact(f, w, p), -dir, w?.heavy == true, true);
            return true;
        }

        internal static Vector2 End(Fighter f, HitWindow w)
        {
            if (w == null) return HandR(f);
            if (f.Sprites != null && f.move != null && f.Sprites.Set.ForMove(f.move.id) != null)
                return Blade(w) ? Weapon(f, .95f) : Contact(f, w);
            if (w.line == null) return Contact(f, w);
            var p = w.line(f.MoveTime).to;
            return f.Pos + new Vector2(p.x * f.facing, p.y);
        }

        internal static void Circle(Ribbon r, Vector2 p, float radius, float width, Color c, float sy = 1)
        {
            r.Break();
            for (int i = 0; i <= 44; i++)
            {
                Vector2 d = KMath.Dir(i * (360f / 44));
                d.y *= sy;
                r.Add(p + d * radius, p + d * (radius - width), c, c);
            }
        }
    }

    public partial class Vfx
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void RegisterTakashiOne()
        {
            foreach (var id in new[] { A.Flurry, A.Collarbone, A.RibBreaker, A.Clinch, A.Headbutt, A.Shoulder, A.GateKicker, A.Crescent, A.Whirlwind, A.SnapKick, A.Reaping,
                A.Grip, A.OldHeel, A.FlyingKnee, A.BackFlip, A.OpenHand, A.ShoulderThrow })
            {
                int hits = id switch { A.Whirlwind => 4, A.Clinch => 3, A.Flurry or A.FlyingKnee => 2, _ => 1 };
                MasterBeats(id, hits, false);
            }
            MasterBind(C.ArmourRings, "one_armour");
            MasterBind(C.GrabGlint, "one_grab");
            MasterBind(C.GripHolds, "one_lift");
            MasterBind(C.GripSlams, "one_slam");
            MasterBind(C.ThrowSlams, "one_slam");
            MasterFlow();
        }

        static void MasterBeats(string id, int count, bool steel)
        {
            MasterBind(id + ".windup", steel ? "flow_grip" : "one_coil");
            MasterBind(id + ".release", steel ? "flow_edge" : "one_breath");
            for (int i = 1; i <= count; i++)
            {
                bool blade = steel && id != A.Pommel && (id switch
                {
                    A.KickDraw or A.ElbowTurn or A.ReapAndFall => i == 2,
                    A.WhirlwindFall => i == 3,
                    _ => true
                });
                MasterBind(id + ".contact" + (i == 1 ? "" : i.ToString()), blade ? "flow_steel" : i == count ? "one_break" : "one_knock");
            }
            MasterBind(id + ".fade", steel ? "flow_return" : "one_settle");
        }

        // Move hooks leave the ordinary warning on. The material sounds once on the authored frame.
        static void MasterBind(string cue, string clip)
        {
            string sound = "boss_takashi_" + clip;
            EffectCues.Register(cue, (Vector2 p, in CueArgs a) =>
            {
                a.owner?.CombatAudio?.PlayAt(p, sound);
                I?.MasterCue(cue, p, a);
            });
        }

        void MasterCue(string cue, Vector2 p, in CueArgs a)
        {
            var f = a.owner;
            if (f == null || f.rig == null) return;
            Now(f);
            float way = f.facing;
            var feet = Feet(f);
            int phase = TakashiLook.Phase(f);
            var light = TakashiLook.Light(phase);
            switch (cue)
            {
                case C.GrabGlint: MasterGlint(f, false, true); return;
                case C.ArmourRings: MasterArmour(f); return;
                case C.GripHolds: MasterHit(f, HandR(f), Vector2.up, false, true); return;
                case C.ThrowSlams: case C.GripSlams:
                    Vector2 deck = new(f.opponent != null ? f.opponent.Pos.x : feet.x + way * .8f, feet.y);
                    MasterHit(f, deck, Vector2.down, true, false);
                    MasterDust(deck, 1.45f);
                    return;
                case C.RingGlint: case C.UnsheatheGrip: case C.UnsheatheShock: case C.Click: case C.EchoHangs: case C.EchoOpens:
                    MasterDraw(cue, f, p, a);
                    return;
            }
            if (f.move == null) return;
            if (cue.EndsWith(".windup", System.StringComparison.Ordinal))
            {
                var w = f.move.hits.Count > 0 ? f.move.hits[0] : null;
                if (w?.unguardable == true || f.move.id == A.Grip) { MasterDust(feet, .36f); return; }
                WardenRide("Master winds", f, Mathf.Min(11, w?.from ?? 11), (r, u) =>
                {
                    var at = TakashiLook.Blade(w) ? HandR(f) : HandL(f);
                    TakashiLook.Circle(r, at, .33f - .23f * u, .017f, light.WithA(1 - u));
                });
            }
            else if (cue.EndsWith(".release", System.StringComparison.Ordinal))
            {
                if (f.Grounded) MasterDust(feet, .45f);
                else MotifGlint(HandR(f), .18f, light, TakashiLook.Hot, .12f);
            }
            else if (cue.EndsWith(".fade", System.StringComparison.Ordinal))
                SmokeCurl(feet, -way, TakashiLook.Dark(phase), light, 2, 2, .4f);
            else
            {
                var w = Window(f, 2);
                if (w == null) return;
                var end = TakashiLook.End(f, w);
                if (TakashiLook.Blade(w)) MotifGlint(end, .2f, light, TakashiLook.Bone, .1f);
                else MasterBreath(f, w, end);
                if (w.level == HitLevel.Low || w.knockdown && w.level == HitLevel.Overhead) MasterDust(new Vector2(end.x, feet.y), .86f);
            }
        }

        internal void MasterGlint(Fighter f, bool grip, bool grab)
        {
            Now(f);
            bool red = grab || f.move?.id is A.IaiFlash or A.Erasure or A.TitanGrasp;
            if (f.move != null)
                foreach (var w in f.move.hits)
                    if (w.to >= f.MoveTime) { red |= w.unguardable; break; }
            // an echo says by the heart of it whether a parry helps, and is half as large again
            var stops = grab || f.move?.id == A.TitanGrasp ? Stops.Nothing : Stops.Parry;
            Color ring = red ? Within(TakashiLook.Sun, stops) : TakashiLook.Sun, hot = red && Hollow ? stops == Stops.Nothing ? EchoPalette.UnblockableLit : EchoPalette.Rim : TakashiLook.Hot;
            float k = red && Hollow ? 1.5f : 1f;
            Dyn("Master's ring", MeshKit.Alpha, Order + 63, .23f, false, (r, u) =>
            {
                if (f == null || f.rig == null) return;
                Vector2 p = grip ? Point(f, SpritePoint.Guard, Hips(f) + new Vector2(f.facing * .32f, .05f)) : HandR(f);
                float a = 1 - u * u, radius = (.13f + .07f * u) * k;
                var c = red ? UnguardableRed : TakashiLook.Sun;
                TakashiLook.Circle(r, p, radius + .02f * k, .068f * k, TakashiLook.Ink.WithA(a));
                TakashiLook.Circle(r, p, radius, .034f * k, ring.WithA(a));
                if (red) TakashiLook.Circle(r, p, radius + .076f * k, .043f * k, c.WithA(a));
                Brush.Spark(r, p + KMath.Dir(45 + 62 * u) * radius, 13, .29f * k * a, c, hot);
            });
        }

        void MasterArmour(Fighter f)
        {
            Dyn("Gilt armour", MeshKit.Alpha, Order + 48, .29f, true, (r, u) =>
            {
                if (f == null || f.rig == null) return;
                for (int i = 0; i < 2; i++)
                {
                    var p = i == 0 ? Chest(f) : Eyes(f) + Vector2.up * .12f;
                    float w = i == 0 ? .54f : .59f;
                    var a = p - Vector2.right * w;
                    var b = p + Vector2.right * w;
                    Brush.Splinter(r, a, b, .12f, .078f, .54f, TakashiLook.Ink.WithA(.75f * (1 - u)));
                    Brush.Splinter(r, a, b, .18f, .022f, .54f, TakashiLook.Sun.WithA(1 - u));
                    Brush.Spark(r, Vector2.Lerp(a, b, u) + Vector2.up * (.72f * u * (1 - u)), 80, .24f * (1 - u), TakashiLook.Brass, TakashiLook.Bone);
                }
            });
        }

        void MasterDust(Vector2 p, float size)
        {
            CelDust(p, 1, size);
            CelDust(p, -1, size);
            for (int i = 0; i < 8; i++)
            {
                var d = KMath.Dir(i % 2 == 0 ? 14 + i * 4 : 168 - i * 4);
                Puff(p, d * (size * (1 + Hash(i, 5) * 3)), TakashiLook.Brass.WithA(.44f), .24f * size, .36f);
            }
        }

        void MasterBreath(Fighter f, HitWindow w, Vector2 p)
        {
            int phase = TakashiLook.Phase(f);
            Vector2 d = new Vector2(f.facing, w.launch ? 1 : w.level == HitLevel.Overhead ? -.6f : .05f).normalized;
            Vector2 n = new(-d.y, d.x);
            Dyn("Air off the fist", MeshKit.Alpha, Order + 41, .17f, false, (r, u) =>
            {
                float k = (w.heavy ? .86f : .61f) * (1 - u * .33f);
                Vector2 at = p + d * (.39f * u);
                for (int i = -4; i <= 4; i++)
                {
                    var tail = at - d * (k * (.4f + .54f * Hash(i + 4, 7))) + n * (.081f * i * k);
                    var head = at + d * (.16f - .018f * Mathf.Abs(i)) + n * (.014f * i);
                    Brush.Splinter(r, tail, head, i * .014f, .036f * (1 - u), .67f, (i % 2 == 0 ? TakashiLook.Dark(phase) : TakashiLook.Bone).WithA(1 - u));
                }
                Brush.Splinter(r, at - n * .32f, at + n * .32f, -.16f, .045f * (1 - u), .5f, phase == 2 ? TakashiLook.Amber : TakashiLook.Bone);
            });
        }

        internal void MasterHit(Fighter f, Vector2 p, Vector2 dir, bool heavy, bool guard)
        {
            int phase = TakashiLook.Phase(f);
            var light = TakashiLook.Light(phase);
            var dark = TakashiLook.Dark(phase);
            float size = guard ? .37f : heavy ? .75f : .49f;
            Dyn("Master strikes", MeshKit.Alpha, Order + 52, .32f, true, (r, u) =>
            {
                float t = KMath.Apply(Ease.OutCubic, u), a = 1 - u;
                float rad = size * (.31f + .66f * t);
                TakashiLook.Circle(r, p, rad, .042f * a, light.WithA(a));
                if (heavy) TakashiLook.Circle(r, p, rad * .76f, .069f * a * a, TakashiLook.Bone.WithA(a));
                for (int i = 0; i < (heavy ? 21 : 12); i++)
                {
                    var d = KMath.Dir(i * 137.5f) + dir * (guard ? .84f : .43f);
                    var q = p + d * (size * t * (.58f + Hash(i, 9))) - Vector2.up * (u * u * .22f);
                    if (i % 3 == 0 && !guard) Brush.Drop(r, q, d, size * (.04f + .08f * Hash(i, 1)) * a, dark);
                    else Brush.Splinter(r, q - d * (.34f * a), q, 0, size * .036f * a, .69f, i % 2 == 0 ? light : TakashiLook.Bone);
                }
                Brush.Spark(r, p, 19, size * Mathf.Clamp01(1 - 3 * u), dark, TakashiLook.Hot);
            });
        }
    }
}
