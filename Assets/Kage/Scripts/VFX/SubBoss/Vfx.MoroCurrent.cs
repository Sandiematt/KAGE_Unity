using Kage.CombatLab;
using UnityEngine;
using static Kage.ActOnePlaces;
using static Kage.AkariInk;
using static Kage.MoroAbilities;

namespace Kage
{
    public sealed class MoroLook : CombatLook
    {
        public override bool SpriteTrail => true;
        public override WeaponTrail Trail(Fighter f, TrailSlot slot, Transform parent, int order) =>
            slot == TrailSlot.Blade ? new MoroWires(f, parent) : new QuietTrail();
        public override bool Charge(Fighter f) => true;
        public override bool Glint(Fighter f) { Vfx.I?.MoroGlint(f); return true; }

        public override bool Hit(Fighter f, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            Vfx.I?.MoroCrack(Here(f, p, w), dir, w.heavy || crit ? .82f : .6f, Floor(f));
            return true;
        }
        public override bool Block(Fighter f, Vector2 p, Vector2 dir, HitWindow w)
        {
            Vfx.I?.MoroCrack(Here(f, p, w), -dir, .4f, Floor(f));
            return true;
        }

        // The current between the forks, the valve and the shove hit in open air.
        static Vector2 Here(Fighter f, Vector2 p, HitWindow w) =>
            w.level == HitLevel.Unblockable || f.move?.id is OpenValve or Surge ? p : Lands(f, w, p);
    }

    /// <summary>
    /// The light on his cables. On every lash a bright bead leaves the fist and runs along the drawn cable to the copper, which crackles while the blow is out. It keeps to the way the drawing gives
    /// (<see cref="MoroCables"/>); where a drawing gives none there is nothing on the cable and only the copper is alight.
    /// </summary>
    internal sealed class MoroWires : WeaponTrail
    {
        /// <summary>Frames of the move: it leaves the fist this long before the blow is out, and is in the copper this long after.</summary>
        const float Leaves = 10f, Arrives = 3f;
        readonly Ribbon _light;
        readonly Fighter _f;

        internal MoroWires(Fighter f, Transform parent)
        {
            _f = f;
            MoroCables.Load();
            _light = new Ribbon("MoroCable", parent, MeshKit.Alpha, Vfx.Order + 36);
            if (Application.isPlaying) _light.renderer.gameObject.AddComponent<MeshOwner>().meshes.Add(_light.mesh);
        }

        public override void Tick(bool emit, Vector2 inner, Vector2 outer)
        {
            _light.Begin();
            if (_f != null && _f.rig != null && !_f.Vanished && _f.IsAttacking && _f.move != null) Draw(_light, _f, _f.move, _f.MoveTime);
            _light.End();
        }

        static void Draw(Ribbon r, Fighter f, MoveDef m, float t)
        {
            foreach (var w in m.hits)
            {
                if (w.level == HitLevel.Unblockable || w.points is not { Length: > 0 } || w.points[0] != HitPoint.Blade) continue;
                float at = (t - (w.from - Leaves)) / (Leaves + Arrives);
                if (at <= 0f || t > w.to + 3f) continue;
                bool both = Vfx.MoroBoth(m, w), small = Vfx.MoroSmall(m, w);
                for (int line = 0; line < 2; line++)
                {
                    if (!both && line == 1 != small) continue;
                    // the bead is in the copper once the blow is out; its tail follows it in
                    if (MoroCables.Take(f, line == 1)) Vfx.MoroRunner(r, at, 1f, t, Floor(f));
                    if (t >= w.from) Vfx.MoroCopper(r, f, line == 1, t, Mathf.Clamp01((w.to + 3f - t) / 3f) * (w.heavy ? 1f : .8f));
                }
            }
        }

        public override void Dispose()
        {
            if (!Application.isPlaying) MeshKit.DestroySafe(_light.mesh);
            if (_light.renderer != null) MeshKit.DestroySafe(_light.renderer.gameObject);
        }
    }

    // What his current looks like: a dark sheath of ink with the deep green under it, jade and white inside. It bends in corners, never in curves, and it lies on something: a cable, a copper, the deck, a
    // body, or the gap between his two coppers.
    public partial class Vfx
    {
        internal static readonly Color MoroInk = KMath.Hex("#0A1F22"), MoroDeep = KMath.Hex("#0E4A3C"), MoroJade = KMath.Hex("#7FE6BF"), MoroWhite = KMath.Hex("#E2FFF3");
        /// <summary>His own white. Under a bright sky a purer one is taken for the red of a wound (<see cref="BrightSky.Flash"/>).</summary>
        static readonly Color MoroFlashed = KMath.Hex("#C6FFEC");
        static readonly Color MoroSoot = KMath.Hex("#24302F");

        /// <summary>Both cables strike in this window; else whether it is the small hand's.</summary>
        internal static bool MoroBoth(MoveDef m, HitWindow w) =>
            m.id is Crossover or OverheadLine or BothWays or TwoCircuits or ShortCircuit || m.id == EverythingOn && w == m.hits[2];
        internal static bool MoroSmall(MoveDef m, HitWindow w) => m.id == OverTheHump || m.id == HighLow && w == m.hits[0];

        // The costume exports the panes as Scabbard and the conduit mouth as Guard.
        static Vector2 Lantern(Fighter f) => Point(f, SpritePoint.Scabbard, Eyes(f) + Vector2.up * .26f);
        static Vector2 Pipe(Fighter f) => Point(f, SpritePoint.Guard, HandR(f));

        /// <summary>The stroke that has been set down, in his four colours: the heavy side stays deep green, the white lies toward the light side.</summary>
        static void MoroLay(Ribbon r, float rim, float shown = 1f, float deck = float.NegativeInfinity)
        {
            WardenInk.Lay(r, -1, 1, rim, Thin(MoroInk, shown), Thin(MoroInk, shown), deck);
            MoroLight(r, shown, deck);
        }

        static void MoroLight(Ribbon r, float shown = 1f, float deck = float.NegativeInfinity)
        {
            WardenInk.Lay(r, -1, 1, 0, Thin(MoroDeep, shown), Thin(MoroDeep, shown), deck);
            WardenInk.Lay(r, -.95f, .66f, 0, Thin(MoroJade, shown), Thin(MoroJade, shown), deck);
            WardenInk.Lay(r, -.62f, .2f, 0, Thin(MoroWhite, shown), Thin(MoroWhite, shown), deck);
        }

        /// <summary>
        /// The bead on the cable that has been taken up: <paramref name="at"/> 0 at the fist to 1 at the copper, and on past it until its tail is in too. The tail is the way it has just come. <paramref name="home"/>: from the copper to the fist instead.
        /// </summary>
        internal static void MoroRunner(Ribbon r, float at, float size, float t, float floor, bool home = false)
        {
            float all = MoroCables.Length(), tail = Mathf.Min(1.15f, all * .5f), head = Mathf.Min(all, at * all), back = Mathf.Max(0f, at * all - tail);
            if (all < .2f || back >= head - .02f) return;
            float On(float run) => home ? all - run : run;
            const int cuts = 18;
            int roll = (int)(t / 2f);
            WardenInk.Start();
            for (int i = 0; i <= cuts; i++)
            {
                float u = i / (float)cuts, w = size * .056f * Mathf.Pow(u, .7f);
                // its edges spit: one side stands out at one place, the other at the next
                float a = w * (.7f + 1.1f * Hash(roll * 3 + i, 12) * (i % 2)), b = w * (.7f + 1.1f * Hash(roll * 3 + i, 15) * (1 - i % 2));
                WardenInk.To(MoroCables.At(On(Mathf.Lerp(back, head, u))), a, b, .25f + 2.2f * u);
            }
            MoroLay(r, .022f, 1f, floor);
            if (at > 1f) return;
            Vector2 p = MoroCables.At(On(head)), d = (p - MoroCables.At(On(Mathf.Max(0f, head - .1f)))).normalized, n = new(-d.y, d.x);
            Disc(r, p, .118f * size, .118f * size, MoroInk, MoroInk, 9);
            Disc(r, p, .088f * size, .088f * size, MoroJade, MoroJade, 9);
            Disc(r, p + d * .012f, .058f * size, .058f * size, MoroWhite, MoroWhite, 8);
            // two hairs of current stand off the cable beside it and are somewhere else three frames later
            for (int s = -1; s <= 1; s += 2)
                MoroFork(r, p + n * (s * .07f), (n * s - d * (.5f + Hash(roll, 3 + s))).normalized, .3f * size, .7f, roll * 7 + s, floor);
        }

        /// <summary>One bent hair of current from <paramref name="p"/>: thickest near its root, run out to nothing.</summary>
        static void MoroFork(Ribbon r, Vector2 p, Vector2 d, float length, float broad, int seed, float floor = float.NegativeInfinity)
        {
            MoroBends(p, d, length, broad, seed);
            MoroLay(r, .017f, 1f, floor);
        }

        static void MoroBends(Vector2 p, Vector2 d, float length, float broad, int seed)
        {
            Vector2 n = new(-d.y, d.x);
            const int bends = 5;
            WardenInk.Start();
            for (int i = 0; i <= bends; i++)
            {
                float u = i / (float)bends, w = length * .075f * broad * (i == 0 ? .2f : Mathf.Pow(1f - u, .8f));
                float off = i == 0 ? 0f : (i % 2 == 0 ? 1f : -1f) * length * (.055f + .075f * Hash(seed + i, 4)) * (i == bends ? .4f : 1f);
                WardenInk.To(p + d * (length * (u + (i is 0 or bends ? 0f : .05f * (Hash(seed + i, 9) - .5f)))) + n * off, w, w * .8f);
            }
        }

        /// <summary>The copper at the end of a cable is alight: three short bends of current out of it, never twice the same.</summary>
        internal static void MoroCopper(Ribbon r, Fighter f, bool small, float t, float size)
        {
            if (size <= .05f || I != null && Time.time < I._moroStruck) return;
            Vector2 tip, neck;
            if (!small) { tip = Weapon(f, 1f); neck = Weapon(f, .94f); }
            else if (!OffWeapon(f, 1f, out tip)) return;
            else OffWeapon(f, .94f, out neck);
            MoroSparks(r, tip, (tip - neck).normalized, t, size, Floor(f), small ? 40 : 0);
        }

        /// <summary>Three short bends of current round a place, most of them the way <paramref name="d"/> points. On the deck they run along it.</summary>
        static void MoroSparks(Ribbon r, Vector2 p, Vector2 d, float t, float size, float floor = float.NegativeInfinity, int seed = 0)
        {
            if (size <= .05f || I != null && Time.time < I._moroStruck) return;
            int roll = (int)(t / 3f) * 5 + seed;
            for (int i = -1; i <= 1; i++)
            {
                Vector2 way = KMath.Rot(d, i * 62f + 34f * (Hash(roll + i, 6) - .5f));
                if (p.y < floor + .3f && way.y < .12f) way = new Vector2(way.x >= 0f ? 1f : -1f, .14f + .3f * Hash(roll + i, 2)).normalized;
                MoroFork(r, p - d * .05f, way, size * (.3f + .16f * Hash(roll + i, 1)), 1f, roll + i * 11, floor);
            }
        }

        float _moroStruck;

        /// <summary>
        /// His current goes into a body: one crack that lies along the blow, with two shorter forks out of its bends and one white heart where it went in. Never more than one at a time.
        /// </summary>
        internal void MoroCrack(Vector2 p, Vector2 dir, float size, float floor)
        {
            if (Time.time < _moroStruck) return;
            _moroStruck = Time.time + .2f;
            Vector2 d = dir.sqrMagnitude > .001f ? dir.normalized : Vector2.right;
            // near the deck it runs along it, not into it
            if (p.y < floor + .45f && d.y < 0f) d = new Vector2(d.x < 0f ? -1f : 1f, .12f).normalized;
            Vector2 n = new(-d.y, d.x);
            int seed = Mathf.Abs(Mathf.RoundToInt(p.x * 13f) + Mathf.RoundToInt(p.y * 29f)) % 50;
            Dyn("MoroCrack", MeshKit.Alpha, Order + 54, .24f, false, (r, u) =>
            {
                // there at once, whole for a third of its time, then it goes out from the heart to the ends
                float grow = Mathf.Min(1f, .7f + u * 3f), thin = u < .35f ? 1f : Mathf.Pow(1f - (u - .35f) / .65f, 1.4f), long_ = size * 1.32f * grow;
                Vector2 root = p - d * (size * .36f);
                for (int layer = 0; layer < 2; layer++)
                    for (int i = 2; i >= 0; i--)
                    {
                        if (i == 0) MoroBends(root, d, long_, 1.12f * thin, seed);
                        else
                        {
                            Vector2 at = root + d * (long_ * (i == 1 ? .4f : .6f)) + n * (size * (i == 1 ? .06f : -.05f));
                            MoroBends(at, KMath.Rot(d, i == 1 ? 36f : -31f), size * (i == 1 ? .62f : .48f) * grow, 1.25f * thin, seed + i * 9);
                        }
                        if (layer == 0) WardenInk.Lay(r, -1, 1, .03f * Mathf.Sqrt(thin), MoroInk, MoroInk, floor); else MoroLight(r, 1f, floor);
                    }
                if (u > .6f) return;
                float heart = size * .165f * (1f - u * 1.6f);
                WardenInk.Start();
                for (int i = 0; i <= 6; i++)
                {
                    float x = i / 3f - 1f, w = heart * (1f - Mathf.Abs(x)) * (i % 2 == 0 ? 1.1f : .82f);
                    WardenInk.To(p + d * (x * heart * 1.75f), w, w * .85f);
                }
                WardenInk.Lay(r, -1, 1, .028f, MoroInk, MoroInk);
                WardenInk.Lay(r, -1, 1, 0, MoroJade, MoroJade);
                WardenInk.Lay(r, -.72f, .72f, 0, MoroWhite, MoroWhite);
            });
        }

        /// <summary>A jagged line of current between two places, drawn anew every three frames. <paramref name="broad"/> metres to each side of it at its thickest.</summary>
        static void MoroBolt(Ribbon r, Vector2 a, Vector2 b, float t, float broad, float wild)
        {
            float run = Vector2.Distance(a, b);
            if (run < .05f) return;
            Vector2 d = (b - a) / run, n = new(-d.y, d.x);
            int cuts = Mathf.Clamp(Mathf.RoundToInt(run / .15f), 4, 24), roll = (int)(t / 3f) * 17;
            WardenInk.Start();
            for (int i = 0; i <= cuts; i++)
            {
                float u = i / (float)cuts, w = broad * (.62f + .5f * Hash(roll + i, 7)) * (i == 0 || i == cuts ? .5f : 1f);
                float off = i == 0 || i == cuts ? 0f : (i % 2 == 0 ? 1f : -1f) * wild * (.45f + .75f * Hash(roll + i, 3));
                WardenInk.To(a + d * (run * u) + n * off, w, w * .8f);
            }
            MoroLay(r, .032f);
        }

        /// <summary>The panes of his lantern without light, over the drawing, which is slower to put them out.</summary>
        static void MoroUnlit(Ribbon r, Fighter f)
        {
            Vector2 p = Lantern(f), axis = (p - Eyes(f)).normalized, side = new(axis.y, -axis.x);
            for (int i = -1; i <= 1; i += 2)
            {
                Vector2 at = p + side * (.043f * i);
                Segment(r, at - axis * .083f, at + axis * .083f, .031f, MoroSoot, MoroInk);
            }
        }

        /// <summary>Thin smoke out of a lantern that has gone out: two hairs of it, soot dark, that sway more the higher they are.</summary>
        static void MoroSmoke(Ribbon r, Vector2 p, float t, float age, float shown)
        {
            for (int s = 0; s < 2; s++)
            {
                float high = Mathf.Min(1f, age * (s == 0 ? 1f : .8f)) * (s == 0 ? .95f : .5f);
                if (high < .06f) continue;
                WardenInk.Start();
                for (int i = 0; i <= 13; i++)
                {
                    float u = i / 13f, sway = (s == 0 ? .1f : .06f) * u * Mathf.Sin(u * (s == 0 ? 7.5f : 5f) - t * .09f + s * .8f) - s * .13f * u, w = (.012f + .026f * Mathf.Sin(u * Mathf.PI)) * (s == 0 ? 1f : .7f);
                    WardenInk.To(p + new Vector2((s == 0 ? .02f : -.05f) + sway - .06f * u * u, .06f + high * u), w, w, shown * .82f * Mathf.Min(1f, 2.4f * (1f - u)));
                }
                WardenInk.Lay(r, -1, 1, 0, MoroSoot, MoroSoot);
            }
        }
    }
}
