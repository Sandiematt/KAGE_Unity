using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The effects of Heavenly Wheel (docs/legendary-arts.md), in the Yari's own shapes (docs/weapon-vfx/nichirin.md): one great twelve-spoked wheel of the sun that
    /// grows behind the hanging foe with every pass of the glaive, the cords that wind round him and then round the foe, before and behind, and the wake of the blade.
    /// What the wheel comes to when it is driven into the deck is in Vfx.NichirinArtSlam.cs. Behind them all is <see cref="HeavenlyWheelScene"/>.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>
        /// One Heavenly Wheel, told by the art on every frame what it is at (<see cref="HeavenlyWheelArt"/>); the layers below only read it. Its places are the pen's:
        /// metres of the world with x turned by the way he faces.
        /// </summary>
        internal sealed class HeavenlyCast
        {
            const int Most = 64;
            public const int Rings = 4;

            public Fighter kage;
            public float face = 1f, deck;
            /// <summary>The frame of the art, with its fraction.</summary>
            public float frame;
            public Vector2 hub, feet, disc;
            /// <summary>The rim, and the degrees the wheel has turned (clockwise is less).</summary>
            public float radius, turn, heat;
            /// <summary>Spokes that burn, counted from the top, and the frame each was lit.</summary>
            public int lit;
            public readonly float[] litAt = new float[12];
            /// <summary>Cords round the foe, and the frame each was thrown.</summary>
            public int bound;
            public readonly float[] boundAt = new float[Rings];
            /// <summary>The frame the wheel met the deck, below 0 until then.</summary>
            public float slammed = -1f;
            public bool cut, over;
            /// <summary>Lets go of the rim.</summary>
            internal System.Action letGo;

            // the blade, place by place: degrees unwrapped about the grip, metres off it, the grip, and the frame
            readonly float[] _ang = new float[Most], _far = new float[Most], _when = new float[Most];
            readonly Vector2[] _grip = new Vector2[Most];
            int _n;

            /// <summary>What is left of it, 1 to 0: an art broken off is out of the air in six frames.</summary>
            public float Left { get; private set; } = 1f;

            internal void Run(float dt) { if (cut) Left = Mathf.Max(0f, Left - dt * 10f); }

            public void Blade(Vector2 grip, Vector2 tip)
            {
                Vector2 r = tip - grip;
                float ang = KMath.Ang(r);
                if (_n > 0)
                {
                    float last = _ang[_n - 1], turned = Mathf.DeltaAngle(last, ang);
                    // the wake is of a blade going round clockwise; when it goes back it begins anew
                    if (turned > 14f && turned < 150f) _n = 0;
                    else if (turned >= 150f) turned -= 360f;
                    if (_n > 0 && turned > -.4f) return;
                    if (_n > 0) ang = last + turned;
                }
                if (_n == Most)
                {
                    _n--;
                    System.Array.Copy(_ang, 1, _ang, 0, _n);
                    System.Array.Copy(_far, 1, _far, 0, _n);
                    System.Array.Copy(_when, 1, _when, 0, _n);
                    System.Array.Copy(_grip, 1, _grip, 0, _n);
                }
                (_ang[_n], _far[_n], _when[_n], _grip[_n]) = (ang, r.magnitude, frame, grip);
                _n++;
            }

            /// <summary>Lays the last <paramref name="most"/> degrees of the wake along <see cref="NichirinPath"/>, no older than <paramref name="age"/> frames. False when it is too short to show.</summary>
            public bool Wake(float most, float age)
            {
                if (_n < 2) return false;
                int first = _n - 1;
                while (first > 0 && frame - _when[first - 1] < age) first--;
                float to = _ang[_n - 1], from = Mathf.Min(_ang[first], to + most);
                if (from - to < 14f || frame - _when[_n - 1] > age) return false;
                int j = first;
                for (int i = 0; i < NichirinPath.N; i++)
                {
                    float a = Mathf.Lerp(from, to, i / (NichirinPath.N - 1f));
                    while (j < _n - 2 && _ang[j + 1] > a) j++;
                    float t = Mathf.InverseLerp(_ang[j], _ang[j + 1], a);
                    Vector2 p = Vector2.Lerp(_grip[j], _grip[j + 1], t) + KMath.Dir(a) * Mathf.Lerp(_far[j], _far[j + 1], t);
                    NichirinPath.At[i] = new Vector2(p.x, Mathf.Max(p.y, deck + .04f));
                }
                NichirinPath.Measure();
                return true;
            }
        }

        // =====================================================================================
        //  THE LAYERS
        // =====================================================================================
        /// <summary>The wheel of one art. It draws itself until the art says it is over, or for as long as it is left of when it is cut.</summary>
        internal HeavenlyCast HeavenlyBegin(Fighter f, float face)
        {
            var c = new HeavenlyCast { kage = f, face = face, deck = f.rig.groundY };
            int behind = NichirinBehind(f);
            var back = NichirinRim(behind - 8);
            if (back != null)
            {
                (back.t, back.life, back.unscaled) = (0f, 60f, true);
                _live.Add(back);
            }
            c.letGo = () => { if (back != null) back.life = Mathf.Min(back.life, back.t); };
            void Layer(string name, int order, bool light, System.Action<NichirinPen, HeavenlyCast> draw) =>
                Track(name, light ? AddHDR(1.9f) : MeshKit.Alpha, order, 60f, (rib, u) =>
                {
                    if (c.over || c.Left <= 0f)
                    {
                        c.letGo?.Invoke();
                        return false;
                    }
                    draw(new NichirinPen(rib, face), c);
                    return true;
                });
            // the first layer keeps the time of a cut and the rim's place, which is a mesh of its own
            Layer("Heavenly wheel", behind - 6, false, (pen, cast) =>
            {
                cast.Run(Mathf.Clamp(Time.unscaledDeltaTime, 1f / 240f, .05f));
                HeavenlyWheel(pen, cast, back);
            });
            Layer("Heavenly wheel, far cords", behind - 2, false, (pen, cast) => HeavenlyCords(pen, cast, false));
            Layer("Heavenly wheel, near cords", NichirinFront, false, (pen, cast) => HeavenlyCords(pen, cast, true));
            Layer("Heavenly wheel, light", NichirinGlow, true, HeavenlyGlow);
            return c;
        }

        /// <summary>The art is over; <paramref name="cut"/>: broken off, and what is in the air shrinks away within six frames.</summary>
        internal void HeavenlyEnd(HeavenlyCast c, bool cut)
        {
            if (c == null) return;
            if (cut)
            {
                c.cut = true;
                LetGo(c, 6f / 60f);
            }
            else
            {
                c.over = true;
                c.letGo?.Invoke();
            }
        }

        /// <summary>One of the slam's own effects: it runs in real frames, and shrinks away with the art when that is cut. <paramref name="draw"/>: pen, frame, what is left.</summary>
        void HeavenlyShot(HeavenlyCast c, string name, int order, bool light, float frames, System.Action<NichirinPen, float, float> draw)
        {
            float cutAt = -1f;
            DynFx fx = null;
            fx = Dyn(name, light ? AddHDR(1.9f) : MeshKit.Alpha, order, frames / 60f, true, (rib, u) =>
            {
                float frame = u * frames;
                if (c.cut && cutAt < 0f) cutAt = frame;
                float left = cutAt < 0f ? 1f : 1f - (frame - cutAt) / 6f;
                if (left <= 0f) { if (fx != null) fx.life = Mathf.Min(fx.life, fx.t); return; }
                draw(new NichirinPen(rib, c.face), frame, left);
            });
        }

        // =====================================================================================
        //  THE WHEEL
        // =====================================================================================
        /// <summary>
        /// The great wheel behind them both. Its rim is the braid of the halo, as far round as the spokes that burn; between hub and rim stand twelve blades, and a flame
        /// outside each. At the zenith every flame has two others at its foot. When it meets the deck only what is above stays: half a sun on the horizon.
        /// </summary>
        static void HeavenlyWheel(in NichirinPen pen, HeavenlyCast c, NichirinHalo rim)
        {
            if (c.lit <= 0 || c.radius < .1f) return;
            float f = c.frame, R = c.radius, thick = Mathf.Lerp(.06f, .1f, Mathf.InverseLerp(.8f, 2.1f, R)) * c.Left;
            float high = c.hub.y - c.deck, burnt = 0f;
            bool whole = c.lit >= 12;
            // after the slam it burns away from the left round, spoke by spoke
            if (c.slammed >= 0f) burnt = Mathf.Max(0f, f - c.slammed - HeavenlyWheelArt.SunStands) * 7.5f;
            if (high < R)
            {
                // sunk into the deck: the rim runs from where it comes out on the left, over the top, to where it goes in again
                float dip = Mathf.Asin(Mathf.Clamp(high / R, -1f, 1f)) * Mathf.Rad2Deg, from = Mathf.Max(.01f, burnt), to = 180f + 2f * dip;
                rim?.Show(c.hub, R, thick, 90f + dip, from, Mathf.Min(to, 359f), c.heat, c.face);
            }
            else rim?.Show(c.hub, R, thick, c.turn, 0f, whole ? 361f : c.lit * 30f, c.heat, c.face);

            float inner = R * .36f, blade = R - thick;
            // the inner ring: a single strand the blades stand on
            HeavenlyArc(pen, c.hub, inner, .017f * c.Left * Mathf.Clamp01(R), c.turn, whole ? 360f : c.lit * 30f, c.deck, burnt > 0f ? 180f - burnt : 999f);
            // the rest of the rim, cold: a dark strand that says how large the wheel will be
            if (!whole) HeavenlyArc(pen, c.hub, R, .014f * c.Left, c.turn, -(360f - c.lit * 30f), c.deck, 999f, NichirinShade);
            for (int k = 0; k < c.lit; k++)
            {
                float age = f - c.litAt[k], open = NichirinOpen((age + 1f) / 7f), deg = c.turn + 90f - 30f * k;
                Vector2 d = KMath.Dir(deg);
                if (high < R && c.hub.y + d.y * R < c.deck + .05f) continue;
                float gone = 0f;
                if (burnt > 0f)
                {
                    // degrees from the left end of the half sun to this spoke
                    float at = Mathf.Repeat(180f - deg, 360f);
                    gone = Mathf.Clamp01((burnt - at) / 55f);
                    if (gone >= 1f) continue;
                }
                float left = c.Left * (1f - gone), wide = (.05f + .034f * R) * left;
                bool fresh = age < 5f || c.heat > .3f;
                HeavenlyBlade(pen, c.hub + d * (R * .2f), d, (blade - R * .2f) * open, wide, fresh, c.deck);
                NichirinBead(pen, c.hub + d * R, d, thick * 1.5f * open * (1f - gone), thick * .95f * open * (1f - gone), NichirinPale);
                // the flame leaves the rim as the spoke goes out
                Vector2 root = c.hub + d * (R + thick * 1.25f + .55f * gone);
                float zenith = whole ? KMath.Smooth01((f - HeavenlyWheelArt.Zenith) / 5f) : 0f, tall = (.17f * R + .12f + .16f * zenith) * open * c.Left * (1f - .5f * gone * gone);
                float lick = 1f + .07f * Mathf.Sin(f * .37f + k * 2.1f);
                if (zenith > 0f)
                    for (int side = -1; side <= 1; side += 2)
                        NichirinRay(pen, c.hub + KMath.Dir(deg + 5.5f * side) * (R + thick * 1.1f), KMath.Dir(deg + 17f * side), tall * .52f * zenith * lick, .045f * left * zenith, false, c.deck);
                NichirinRay(pen, root, d, tall * lick * (1f + .5f * gone), (.045f + .022f * R) * left, fresh, c.deck);
            }
            if (c.slammed < 0f && high > R * .2f) NichirinHub(pen, c.hub, R * .17f * c.Left * 1f, c.turn);
        }

        /// <summary>One of the wheel's spokes: a long blade with a bright and a shaded side and a dark vein, widest near the rim.</summary>
        static void HeavenlyBlade(in NichirinPen pen, Vector2 root, Vector2 d, float length, float half, bool lit, float deck)
        {
            if (length < .06f || half < .004f) return;
            Vector2 n = new(-d.y, d.x);
            if (n.y - .3f * n.x < 0f) n = -n;
            Vector2 neck = root + d * (length * .16f), belly = root + d * (length * .74f), tip = root + d * length;
            if (tip.y < deck) return;
            float thin = half * .3f, e = NichirinLine * 1.15f;
            pen.Break();
            pen.Add(root - d * e * 1.5f, root - d * e * 1.5f, NichirinInk);
            pen.Add(neck + n * (thin + e), neck - n * (thin + e), NichirinInk);
            pen.Add(belly + n * (half + e), belly - n * (half + e), NichirinInk);
            pen.Add(tip + d * e * 2f, tip + d * e * 2f, NichirinInk);
            pen.Break();
            pen.Add(root, root, lit ? NichirinHot : NichirinGold);
            pen.Add(neck + n * thin, neck, lit ? NichirinHot : NichirinGold);
            pen.Add(belly + n * half, belly, lit ? NichirinHot : NichirinGold);
            pen.Add(tip, tip, lit ? NichirinHot : NichirinGold);
            pen.Break();
            pen.Add(root, root, NichirinShade);
            pen.Add(neck, neck - n * thin, NichirinShade);
            pen.Add(belly, belly - n * half, NichirinShade);
            pen.Add(tip, tip, NichirinShade);
            pen.Break();
        }

        /// <summary>A plain gold strand round <paramref name="hub"/> from the top clockwise, with its ink. Nothing of it goes under the deck or left of <paramref name="most"/> degrees.</summary>
        static void HeavenlyArc(in NichirinPen pen, Vector2 hub, float radius, float half, float turn, float degrees, float deck, float most, Color? tone = null)
        {
            if (half < .003f) return;
            int steps = Mathf.Max(4, Mathf.CeilToInt(Mathf.Abs(degrees) / 7.5f));
            for (int layer = 0; layer < 2; layer++)
            {
                float h = layer == 0 ? half + NichirinLine : half;
                pen.Break();
                for (int i = 0; i <= steps; i++)
                {
                    float a = turn + 90f - degrees * i / steps;
                    Vector2 d = KMath.Dir(a);
                    if (hub.y + d.y * radius < deck + .02f || (most < 900f && Mathf.Repeat(a, 360f) > most)) { pen.Break(); continue; }
                    pen.Add(hub + d * (radius + h), hub + d * (radius - h), layer == 0 ? NichirinInk : tone ?? NichirinGold);
                }
                pen.Break();
            }
        }

        // =====================================================================================
        //  THE CORDS
        // =====================================================================================
        // Before them (near) or behind them: the coils of the opening, the wake of the blade, the turns round the foe.
        static void HeavenlyCords(in NichirinPen pen, HeavenlyCast c, bool near)
        {
            float f = c.frame;
            if (near && f < HeavenlyWheelArt.RipOut + 8f) HeavenlyIgnition(pen, c);
            if (f > HeavenlyWheelArt.Plant && f < HeavenlyWheelArt.RipOut + 14f) HeavenlyCoils(pen, c, near);
            if (f > HeavenlyWheelArt.Launch && f < HeavenlyWheelArt.Zenith + 10f && c.Wake(near ? 105f : 235f, 9f))
            {
                float length = NichirinPath.Length, strength = Mathf.Lerp(1.25f, 1.7f, Mathf.InverseLerp(HeavenlyWheelArt.Launch, HeavenlyWheelArt.Passes[^1], f)) * c.Left;
                NichirinCord(pen, .05f * strength, .031f * strength, new Vector3(length, length - .1f, length - .2f), new Vector3(0f, length * .12f, length * .24f), 0f, -f * .4f, .6f, 1.1f, .2f);
            }
            for (int i = 0; i < c.bound; i++) HeavenlyRing(pen, c, i, near);
            if (near && c.slammed < 0f && f > HeavenlyWheelArt.Leap + 10f) HeavenlyFalling(pen, c);
        }

        /// <summary>He hangs over the wheel: the disc on the glaive burns whole again, and as he falls two cords stand straight up out of it, the way he came.</summary>
        static void HeavenlyFalling(in NichirinPen pen, HeavenlyCast c)
        {
            float f = c.frame, open = NichirinOpen((f - HeavenlyWheelArt.Leap - 10f) / 16f), fall = f - HeavenlyWheelArt.Plunge;
            if (fall > 0f)
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = c.disc.x + .24f * side, top = Mathf.Min(HeavenlyWheelArt.LeapHeight + 2.4f, c.disc.y + .9f + .62f * fall);
                    for (int i = 0; i < NichirinPath.N; i++) NichirinPath.At[i] = new Vector2(x, Mathf.Lerp(top, c.disc.y + .25f, i / (NichirinPath.N - 1f)));
                    NichirinPath.Measure();
                    NichirinCord(pen, .036f * c.Left, .023f * c.Left, Vector3.one * NichirinPath.Length, Vector3.zero, 0f, -f * .5f, .42f, 1.6f, .1f);
                }
            for (int k = 0; k < 12; k++)
            {
                Vector2 d = KMath.Dir(90f - 30f * k);
                float beat = 1f + .12f * Mathf.Sin(f * .5f + k * 2.1f);
                NichirinRay(pen, c.disc + d * .17f, d, (k % 3 == 0 ? .52f : .32f) * open * beat * c.Left, .055f * open * c.Left, true, c.deck);
            }
        }

        // Where the braid winds round the foe: how each turn leans, and how high it lies on it.
        static readonly (float lean, float up)[] HeavenlyTurns = { (-20f, -.12f), (24f, .2f), (-34f, .3f), (38f, -.3f) };

        /// <summary>One turn of the braid round the hanging foe. It is thrown round in ten frames and is drawn in with every pass after it.</summary>
        static void HeavenlyRing(in NichirinPen pen, HeavenlyCast c, int i, bool near)
        {
            float age = c.frame - c.boundAt[i], open = NichirinOpen(age / 12f), after = c.bound - 1 - i, off = 0f;
            if (age < 0f) return;
            float tight = c.lit >= 12 ? KMath.Smooth01((c.frame - HeavenlyWheelArt.Zenith) / 6f) : 0f, loose = 0f;
            if (c.slammed >= 0f)
            {
                // the slam bursts them: they fly open and run off
                loose = Mathf.Clamp01((c.frame - c.slammed) / 6f);
                if (loose >= 1f) return;
                off = loose;
            }
            float rx = Mathf.Lerp(Mathf.Lerp(1.25f, .78f, open) - .05f * after, .5f + .05f * i, tight) * (1f + 1.4f * loose), ry = rx * .27f;
            var (lean, up) = HeavenlyTurns[i];
            Vector2 along = KMath.Dir(lean), across = new(-along.y, along.x), mid = c.hub + new Vector2(0f, up);
            float side = near ? -1f : 1f;
            for (int n = 0; n < NichirinPath.N; n++)
            {
                float a = Mathf.PI * n / (NichirinPath.N - 1f);
                Vector2 p = mid + along * (rx * Mathf.Cos(a)) + across * (ry * side * Mathf.Sin(a));
                NichirinPath.At[n] = new Vector2(p.x, Mathf.Max(p.y, c.deck + .04f));
            }
            NichirinPath.Measure();
            float length = NichirinPath.Length, grown = near ? Mathf.Clamp01(open * 2f) : Mathf.Clamp01(open * 2f - 1f);
            if (grown <= .02f) return;
            NichirinCord(pen, .036f * c.Left, .024f * c.Left, Vector3.one * (length * grown), Vector3.one * (length * off), loose, -c.frame * .12f, .36f, .05f, .05f);
        }

        /// <summary>The coils of the opening: two cords climb round him from the planted glaive, wider with every half turn, and are drawn off upward as he tears it out.</summary>
        static void HeavenlyCoils(in NichirinPen pen, HeavenlyCast c, bool near)
        {
            const int Halves = 3;
            float f = c.frame - HeavenlyWheelArt.Plant, grown = Mathf.Clamp01(f / 22f) * Halves, gone = KMath.Smooth01((c.frame - HeavenlyWheelArt.RipOut + 4f) / 16f) * Halves, spin = f * 5.5f;
            Vector2 foot = c.feet + new Vector2(.12f, .06f);
            for (int cord = 0; cord < 2; cord++)
                for (int h = 0; h < Halves; h++)
                {
                    if ((h + cord) % 2 == 0 == near || h >= grown || h + 1 <= gone) continue;
                    float from = 180f * (h + cord), side = near ? -1f : 1f;
                    for (int n = 0; n < NichirinPath.N; n++)
                    {
                        float t = n / (NichirinPath.N - 1f), s = h + t, r = .5f + .17f * s + .04f * Mathf.Sin((spin + 90f * s) * Mathf.Deg2Rad), a = (from + 180f * t) * Mathf.Deg2Rad;
                        NichirinPath.At[n] = foot + new Vector2(Mathf.Cos(a) * r, .08f + .25f * s + side * Mathf.Abs(Mathf.Sin(a)) * r * .24f);
                    }
                    NichirinPath.Measure();
                    float length = NichirinPath.Length, head = Mathf.Clamp01(grown - h) * length, tail = Mathf.Clamp01(gone - h) * length;
                    float w = (.0165f + .002f * h) * c.Left;
                    NichirinCord(pen, w * 1.5f, w, Vector3.one * head, Vector3.one * tail, 0f, -c.frame * .2f, .38f, .06f, grown - h < 1f ? .3f : .06f);
                }
        }

        /// <summary>The disc on the glaive takes fire: a spoke every second frame, clockwise from the top. All twelve stand until he tears it out.</summary>
        static void HeavenlyIgnition(in NichirinPen pen, HeavenlyCast c)
        {
            float f = c.frame, gone = KMath.Smooth01((f - HeavenlyWheelArt.RipOut) / 8f);
            if (f < HeavenlyWheelArt.Ignite || gone >= 1f) return;
            for (int k = 0; k < 12; k++)
            {
                float age = f - HeavenlyWheelArt.Ignite - 2f * k;
                if (age < 0f) break;
                Vector2 d = KMath.Dir(90f - 30f * k);
                float open = NichirinOpen((age + 1f) / 6f), beat = 1f + .5f * Mathf.Max(0f, 1f - age / 5f);
                NichirinRay(pen, c.disc + d * .16f, d, .34f * open * beat * (1f - gone) * c.Left, .05f * (1f - gone) * c.Left, age < 6f, c.deck);
            }
            HeavenlyArc(pen, c.disc, .15f, .014f * (1f - gone) * c.Left, 0f, Mathf.Min(360f, (f - HeavenlyWheelArt.Ignite) * 15f + 1f), c.deck, 999f);
        }

        // =====================================================================================
        //  THE LIGHT
        // =====================================================================================
        static void HeavenlyGlow(NichirinPen pen, HeavenlyCast c)
        {
            float f = c.frame, k = NichirinLight * c.Left;
            // the disc as it takes fire
            float ignite = Mathf.InverseLerp(HeavenlyWheelArt.Ignite, HeavenlyWheelArt.Ignite + 24f, f) * (1f - KMath.Smooth01((f - HeavenlyWheelArt.RipOut) / 6f));
            if (ignite > 0f) NichirinStar(pen, c.disc, .16f + .1f * ignite + .015f * Mathf.Sin(f * .9f), 12, 0f, .45f, NichirinHot.WithA(.75f * ignite * k));
            float over = c.slammed < 0f ? KMath.Smooth01((f - HeavenlyWheelArt.Top) / 8f) : 0f;
            if (over > 0f) NichirinStar(pen, c.disc, .26f + .02f * Mathf.Sin(f * .9f), 12, 0f, .5f, NichirinHot.WithA(.8f * over * k));
            // the edge the blade has just left
            if (f > HeavenlyWheelArt.Launch && f < HeavenlyWheelArt.Zenith && c.Wake(75f, 6f))
            {
                float length = NichirinPath.Length;
                pen.Break();
                for (int i = 0; i < NichirinPath.N; i++)
                {
                    float q = NichirinPath.Run[i] / length, w = .036f * Mathf.Sqrt(q) * (1f - KMath.Smooth01((q - .92f) / .08f));
                    pen.Add(NichirinPath.At[i] + NichirinPath.Side[i] * w, NichirinPath.At[i] - NichirinPath.Side[i] * w, NichirinHot.WithA(q * q * k));
                }
                pen.Break();
            }
            // the zenith: the spokes themselves are white for a moment
            float white = c.lit >= 12 && c.slammed < 0f ? Mathf.Clamp01(1f - (f - HeavenlyWheelArt.Zenith) / 10f) : 0f;
            if (white > 0f)
                for (int i = 0; i < 12; i++)
                {
                    Vector2 d = KMath.Dir(c.turn + 90f - 30f * i), n = new(-d.y, d.x), a = c.hub + d * (c.radius * .22f), b = c.hub + d * (c.radius * (1.1f + .5f * (1f - white)));
                    pen.Tri(a, Vector2.Lerp(a, b, .7f) + n * (.05f * white), b, NichirinHot.WithA(.8f * white * k));
                    pen.Tri(a, b, Vector2.Lerp(a, b, .7f) - n * (.05f * white), NichirinHot.WithA(.8f * white * k));
                }
        }
    }
}
