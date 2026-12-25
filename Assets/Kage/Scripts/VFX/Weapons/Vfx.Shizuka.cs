using UnityEngine;

namespace Kage
{
    /// <summary>A line Shizuka has drawn through the air (<see cref="Vfx.ShizukaDraw"/>): whole on its first frame, thinning from where it began.</summary>
    internal sealed class ShizukaLine
    {
        internal Vector2 a, b;
        internal float half, life, lasts;           // half its width in metres; seconds its light and its ink stand
        internal bool quiet;                        // a fist's or a boot's: ink and shade, no light
        /// <summary>The share of it that stands, from where it began. A guard cuts off the rest.</summary>
        internal float stop = 1f;
        internal float now, left = -1f;

        internal Vector2 Way => (b - a).normalized;
        internal Vector2 At(float along) => Vector2.Lerp(a, b, along);

        /// <summary>It ends at the place on it nearest to <paramref name="p"/>.</summary>
        internal void StopAt(Vector2 p)
        {
            Vector2 d = b - a;
            stop = Mathf.Min(stop, Mathf.Clamp(Vector2.Dot(p - a, d) / Mathf.Max(1e-4f, d.sqrMagnitude), .1f, 1f));
        }

        /// <summary>Gone 7 frames from now.</summary>
        internal void Leave() { if (left < 0f) left = now; }
        internal float Gone => left < 0f ? 0f : Mathf.Clamp01((now - left) * 60f / 7f);
    }

    /// <summary>
    /// Petals round him that come to rest, hang without moving, and drop when they are let go (<see cref="Vfx.ShizukaHang"/>). They run on fight time, so a hit-stop holds them.
    /// </summary>
    internal sealed class ShizukaPetals
    {
        internal struct Petal
        {
            public Vector2 from, rest;
            public float size, turn, fold;          // metres; degrees its tip points; its width seen at a slant, 0 to 1
            public bool behind;                     // behind the fighters
            public float down;                      // when it touched the deck, or -1
        }

        internal Petal[] all;
        internal float deck, gather, most;          // seconds they take to come to rest (0: there at once), and the longest they hang
        internal float now, falls = -1f, folds = -1f;
        internal bool over;

        internal bool Hanging => !over && falls < 0f && folds < 0f;
        internal void Fall() { if (falls < 0f && folds < 0f) falls = Mathf.Max(now, gather); }
        /// <summary>They close where they hang and are gone in 6 frames.</summary>
        internal void Fold() { if (folds < 0f) folds = now; }
    }

    /// <summary>
    /// The shapes of Shizuka, "Silence" (docs/weapon-vfx/shizuka.md): the hair, the lens, the still petal, the sliver and the hush. Flat values with hard edges in alpha blend, an ink rim round
    /// each. Light is laid over them for 3 or 4 frames and no longer. Nothing here travels along a cut: a line is there from end to end or it is not there.
    /// </summary>
    public partial class Vfx
    {
        static readonly Color ShizukaCore = KMath.Hex("#f0e6ff"), ShizukaBody = KMath.Hex("#a46bff"), ShizukaShade = KMath.Hex("#5b2fa8"), ShizukaInk = KMath.Hex("#12052a");
        const float ShizukaFrame = 1f / 60f;

        // What is left of a flash with flashes reduced in the settings.
        static float ShizukaGlow => GameFeel.reduceFlash ? .3f : 1f;

        // 0 until from, 1 at to, slow at first: how a line and a lens are eaten away.
        static float ShizukaEats(float t, float from, float to) => KMath.Apply(Ease.InCubic, Mathf.InverseLerp(from, to, t));

        // =====================================================================================
        //  THE HAIR
        // =====================================================================================
        /// <summary>
        /// The part of a needle from <paramref name="a"/> to <paramref name="b"/> between two shares of its length, pointed at both ends and <paramref name="half"/> to each side at
        /// its waist. <paramref name="edge"/> grows it all round: the same call with an edge, drawn first, is its rim.
        /// </summary>
        static void ShizukaHair(Ribbon rib, Vector2 a, Vector2 b, float from, float to, float half, float waist, Color c, float edge = 0f)
        {
            Vector2 d = b - a;
            float len = d.magnitude, run = (to - from) * len;
            if (run < .015f || half <= .0004f) return;
            d /= len;
            Vector2 n = new(-d.y, d.x);
            edge = Mathf.Min(edge, half * 2f);
            Vector2 start = a + d * (from * len - edge * 5f), end = a + d * (to * len + edge * 5f);
            const int Seg = 16;
            rib.Break();
            for (int i = 0; i <= Seg; i++)
            {
                float k = i / (float)Seg, w = Mathf.Clamp01(k < waist ? k / waist : (1f - k) / (1f - waist));
                w = (half + edge) * Mathf.Pow(w, .7f);
                Vector2 p = Vector2.Lerp(start, end, k);
                rib.Add(p + n * w, p - n * w, c, c);
            }
            rib.Break();
        }

        /// <summary>
        /// Draws a line from <paramref name="a"/> to <paramref name="b"/>. Its light stands for <paramref name="life"/> seconds of fight time and its ink for <paramref name="lasts"/>.
        /// </summary>
        internal ShizukaLine ShizukaDraw(Vector2 a, Vector2 b, float half, float life, float lasts, bool quiet = false)
        {
            var line = new ShizukaLine { a = a, b = b, half = half, life = life, lasts = Mathf.Max(life, lasts), quiet = quiet };
            float whole = line.lasts;
            Track("ShizukaLine", MeshKit.Alpha, Order + 46, whole, (rib, u) =>
            {
                float t = line.now = u * whole, gone = line.Gone;
                if (gone >= 1f) return false;
                bool guarded = line.stop < 1f;
                float light = Mathf.Clamp01(t / life), old = Mathf.Clamp01(t / whole), keep = 1f - gone;
                float waist = guarded ? .97f : Mathf.Lerp(.5f, .8f, light);         // it is thickest where it went last
                float inkFrom = ShizukaEats(t, 6f * ShizukaFrame, whole) * line.stop, from = ShizukaEats(t, 3f * ShizukaFrame, life) * line.stop;
                ShizukaHair(rib, a, b, inkFrom, line.stop, half * (1f - .55f * old) * keep, waist, ShizukaInk, .011f * keep);
                // what the ink holds once the light has gone: a violet so deep that it still shows on a dark stage
                ShizukaHair(rib, a, b, inkFrom, line.stop, half * (.62f - .4f * old) * keep, waist, ShizukaShade);
                if (light >= 1f || quiet && t > 3f * ShizukaFrame) return true;
                ShizukaHair(rib, a, b, from, line.stop, half * (1f - .6f * light) * keep, waist, ShizukaBody);
                if (!quiet) ShizukaHair(rib, a, b, from, line.stop, half * (.46f - .22f * light) * keep, waist, ShizukaCore);
                return true;
            });
            if (quiet) return line;
            Track("ShizukaLineLight", AddHDR(2.2f), Order + 51, 4f * ShizukaFrame, (rib, u) =>
            {
                if (line.left >= 0f) return false;
                ShizukaHair(rib, a, b, 0f, line.stop, half * .5f * (1f - u), line.stop < 1f ? .97f : .5f, ShizukaCore.WithA(.9f * ShizukaGlow * (1f - u)));
                return true;
            });
            return line;
        }

        /// <summary>
        /// The windup's sign: a hair along the edge of the drawn blade, there at once. It stays on the drawing, thins toward the point from <paramref name="from"/> on and is gone at move frame
        /// <paramref name="until"/>, as the blow starts.
        /// </summary>
        internal void ShizukaEdge(Fighter f, MoveDef m, float from, float until)
        {
            Track("ShizukaEdge", MeshKit.Alpha, Order + 48, Mathf.Max(1f, m.total / 60f * 3f), (rib, u) =>
            {
                if (f == null || f.rig == null || !f.IsAttacking || f.move != m || f.MoveTime >= until) return false;
                float eaten = ShizukaEats(f.MoveTime, from, until);
                Vector2 a = SeenBlade(f, .16f), b = SeenBlade(f, 1.04f);
                ShizukaHair(rib, a, b, eaten, 1f, .007f, .7f, ShizukaBody, .006f);
                ShizukaHair(rib, a, b, eaten, 1f, .007f, .7f, ShizukaCore);
                return true;
            });
        }

        /// <summary>
        /// The answer to a blow he turned aside is open, <paramref name="left"/> of its time to go: a hair stands on the edge of the drawn blade, as long as what is left. Called every 6 frames.
        /// </summary>
        internal void ShizukaReady(Fighter f, float left)
        {
            const float Frames = 7f, Open = 45f;
            Track("ShizukaReady", MeshKit.Alpha, Order + 48, Frames * ShizukaFrame, (rib, u) =>
            {
                if (f == null || f.rig == null || f.IsAttacking) return false;
                float gone = Mathf.Clamp01(1f - left + u * Frames / Open);
                Vector2 a = SeenBlade(f, .16f), b = SeenBlade(f, 1.04f);
                ShizukaHair(rib, a, b, gone, 1f, .0085f, .7f, ShizukaBody, .007f);
                ShizukaHair(rib, a, b, gone, 1f, .0085f, .7f, ShizukaCore);
                return true;
            });
        }

        /// <summary>The blade leaves its scabbard, or clicks home in it: one needle across the mouth, there and gone, which goes nowhere.</summary>
        internal void ShizukaMouth(Vector2 at, float lean, float size, float life)
        {
            Vector2 d = KMath.Dir(lean) * size;
            Dyn("ShizukaMouth", MeshKit.Alpha, Order + 48, life, true, (rib, u) =>
            {
                float half = .0095f * (1f - KMath.Apply(Ease.InQuad, u)), from = ShizukaEats(u, .3f, 1f);
                Vector2 a = at + d * .6f, b = at - d * .4f;
                ShizukaHair(rib, a, b, from, 1f, half, .5f, ShizukaInk, .01f);
                ShizukaHair(rib, a, b, from, 1f, half, .5f, ShizukaCore);
            });
            Dyn("ShizukaMouthLight", AddHDR(2.4f), Order + 52, 3f * ShizukaFrame, true, (rib, u) =>
                ShizukaHair(rib, at + d * .5f, at - d * .3f, 0f, 1f, .007f * (1f - u), .5f, ShizukaCore.WithA(ShizukaGlow)));
        }

        // =====================================================================================
        //  THE CONTACT
        // =====================================================================================
        /// <summary>
        /// A blow meets a body: a needle straight across the line where it crossed him, on the frame it lands and through the hit-stop. It shuts toward the crossing.
        /// </summary>
        internal void ShizukaNick(Vector2 p, float lean, float size, bool strong)
        {
            Vector2 d = KMath.Dir(lean + 90f) * size;
            float half = strong ? .02f : .013f, life = (strong ? 10f : 7f) * ShizukaFrame;
            Dyn("ShizukaNick", MeshKit.Alpha, Order + 49, life, true, (rib, u) =>
            {
                float shut = ShizukaEats(u, .25f, 1f) * .5f, w = half * (1f - .8f * KMath.Apply(Ease.InQuad, u));
                ShizukaHair(rib, p - d, p + d, shut, 1f - shut, w, .5f, ShizukaInk, .012f);
                ShizukaHair(rib, p - d, p + d, shut, 1f - shut, w, .5f, ShizukaBody);
                ShizukaHair(rib, p - d, p + d, shut, 1f - shut, w * .55f, .5f, ShizukaCore);
            });
            Dyn("ShizukaNickLight", AddHDR(2.4f), Order + 53, 3f * ShizukaFrame, true, (rib, u) =>
                ShizukaHair(rib, p - d * .8f, p + d * .8f, 0f, 1f, half * .6f * (1f - u), .5f, ShizukaCore.WithA(ShizukaGlow)));
        }

        /// <summary>
        /// Slivers of light jump out of <paramref name="p"/> along <paramref name="lean"/>, stop dead and thin away where they hang. No gravity, no droop: that is what tells them from sparks.
        /// <paramref name="both"/>: half of them go the other way.
        /// </summary>
        internal void ShizukaSlivers(Vector2 p, float lean, int n, float spread, float reach, float life, bool both = false, float wait = 0f)
        {
            var way = new Vector2[n];
            var far = new float[n];
            var size = new float[n];
            for (int i = 0; i < n; i++)
            {
                way[i] = KMath.Dir(lean + Random.Range(-spread, spread) + (both && i % 2 == 1 ? 180f : 0f));
                far[i] = reach * Random.Range(.35f, 1f);
                size[i] = Random.Range(.09f, .2f);
            }
            float whole = wait + life;
            Dyn("ShizukaSlivers", MeshKit.Alpha, Order + 47, whole, true, (rib, u) =>
            {
                float t = u * whole - wait;
                if (t < 0f) return;
                float k = Mathf.Clamp01(t / life), gone = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(k / .4f)), left = 1f - ShizukaEats(k, .35f, 1f);
                for (int i = 0; i < n; i++)
                {
                    Vector2 head = p + way[i] * (.05f + far[i] * gone), tail = head - way[i] * (size[i] + far[i] * .5f * (1f - gone));
                    float half = (i % 3 == 0 ? .011f : .0085f) * left;
                    ShizukaHair(rib, tail, head, 0f, 1f, half, .7f, ShizukaInk, .007f * left);
                    ShizukaHair(rib, tail, head, 0f, 1f, half, .7f, i % 3 == 0 ? ShizukaCore : ShizukaBody);
                }
            });
        }

        /// <summary>A guard holds: a short bar stands across the line where it was stopped, and shuts from its ends.</summary>
        internal void ShizukaBar(Vector2 p, float lean, float size)
        {
            Vector2 d = KMath.Dir(lean + 90f) * size;
            Dyn("ShizukaBar", MeshKit.Alpha, Order + 49, 10f * ShizukaFrame, true, (rib, u) =>
            {
                float shut = ShizukaEats(u, .4f, 1f) * .5f, w = .02f * (1f - .6f * u);
                ShizukaHair(rib, p - d, p + d, shut, 1f - shut, w, .5f, ShizukaInk, .02f);
                ShizukaHair(rib, p - d, p + d, shut, 1f - shut, w * .6f, .5f, u < .3f ? ShizukaCore : ShizukaBody);
            });
        }

        // =====================================================================================
        //  THE LENS
        // =====================================================================================
        /// <summary>
        /// A cut that comes late: <paramref name="wait"/> frames from now a slit snaps open through <paramref name="c"/>, <paramref name="reach"/> metres either way. Its first frame is ink with a
        /// violet lip. From the next there is light in it, which narrows to a hair, and the slit shuts from the end it was cut from. <paramref name="real"/>: it opens through a hit-stop; otherwise it
        /// waits for the fight to go on.
        /// </summary>
        internal void ShizukaLens(Vector2 c, float lean, float reach, float half, float wait, float frames, bool real)
        {
            Vector2 d = KMath.Dir(lean) * reach, a = c - d, b = c + d;
            float whole = wait + frames;
            Dyn("ShizukaLens", MeshKit.Alpha, Order + 50, whole * ShizukaFrame, real, (rib, u) =>
            {
                float t = u * whole - wait;
                if (t < -.01f) return;
                float k = Mathf.Clamp01(t / frames), shut = ShizukaEats(k, .3f, 1f) * .92f;
                float dark = half * (t < .99f ? 1.25f : Mathf.Lerp(1.1f, .12f, KMath.Apply(Ease.InOutQuad, k)));
                ShizukaSlit(rib, a, b, shut, dark + .016f, ShizukaInk);
                ShizukaSlit(rib, a, b, shut, dark + .006f, t < .99f ? ShizukaBody : ShizukaShade);
                ShizukaSlit(rib, a, b, shut, dark, ShizukaInk);
                if (t < .99f) return;
                float light = half * (t < 3f ? 1f : Mathf.Lerp(.85f, 0f, KMath.Apply(Ease.OutQuad, Mathf.InverseLerp(3f, frames * .85f, t))));
                ShizukaSlit(rib, a, b, shut, light * .82f, ShizukaBody);
                ShizukaSlit(rib, a, b, shut, light * .4f, ShizukaCore);
            });
            Dyn("ShizukaLensLight", AddHDR(2.2f), Order + 53, (wait + 5f) * ShizukaFrame, real, (rib, u) =>
            {
                float t = u * (wait + 5f) - wait;
                if (t < .99f) return;
                ShizukaSlit(rib, a, b, 0f, half * .36f * (1f - t / 5f), ShizukaCore.WithA(ShizukaGlow));
            });
        }

        // A slit from a to b, pointed at both ends and widest in the middle, of which the first share has shut.
        static void ShizukaSlit(Ribbon rib, Vector2 a, Vector2 b, float shut, float half, Color c)
        {
            if (half <= .0006f || shut >= .99f) return;
            Vector2 d = (b - a).normalized, n = new(-d.y, d.x);
            const int Seg = 18;
            rib.Break();
            for (int i = 0; i <= Seg; i++)
            {
                float k = i / (float)Seg, w = half * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(k * Mathf.PI)), 1.25f);
                Vector2 p = Vector2.Lerp(a, b, Mathf.Lerp(shut, 1f, k));
                rib.Add(p + n * w, p - n * w, c, c);
            }
            rib.Break();
        }

        /// <summary>
        /// The silent cuts open on a foe through the hit-stop, one after another, three frames apart. <paramref name="big"/>: Noto's three; else the counter's two.
        /// </summary>
        internal void ShizukaSilentCuts(Vector2 at, float facing, bool big)
        {
            void Cut(float lean, float reach, float half, float wait, Vector2 off)
            {
                float turned = facing >= 0f ? lean : 180f - lean;
                Vector2 p = at + new Vector2(off.x * facing, off.y);
                ShizukaLens(p, turned, reach, half, wait, big ? 24f : 18f, true);
                ShizukaSlivers(p, turned, big ? 4 : 3, 9f, reach * .95f, 16f * ShizukaFrame, true, wait * ShizukaFrame);
            }
            if (big)
            {
                Cut(-27f, .92f, .046f, 0f, new Vector2(-.06f, .3f));
                Cut(34f, .78f, .038f, 3f, new Vector2(.05f, -.3f));
                Cut(-5f, 1.22f, .052f, 6f, new Vector2(0f, .02f));
            }
            else
            {
                Cut(-20f, .62f, .032f, 0f, new Vector2(0f, .17f));
                Cut(33f, .5f, .027f, 3f, new Vector2(.03f, -.15f));
            }
        }

        /// <summary>The knock-out of the draw finisher: five cuts made a second ago open as the blade clicks home, the level one last.</summary>
        internal void ShizukaLastCuts(Vector2 at, float facing)
        {
            for (int i = 0; i < 5; i++)
            {
                var (lean, reach, half, off) = i switch
                {
                    0 => (-34f, .95f, .042f, new Vector2(-.1f, .34f)),
                    1 => (24f, .85f, .038f, new Vector2(.04f, -.42f)),
                    2 => (-47f, .8f, .036f, new Vector2(.3f, -.06f)),
                    3 => (72f, 1f, .042f, new Vector2(-.24f, .08f)),
                    _ => (-3f, 1.75f, .062f, new Vector2(0f, .04f)),
                };
                float turned = facing >= 0f ? lean : 180f - lean, wait = i * 3f;
                Vector2 p = at + new Vector2(off.x * facing, off.y);
                ShizukaLens(p, turned, reach, half, wait, i == 4 ? 34f : 24f, true);
                ShizukaSlivers(p, turned, i == 4 ? 8 : 3, 8f, reach, 18f * ShizukaFrame, true, wait * ShizukaFrame);
            }
        }

        // =====================================================================================
        //  THE HUSH
        // =====================================================================================
        // How far it has run at a frame, as a share of its reach.
        static float ShizukaHushAt(float t) => KMath.Apply(Ease.OutExpo, Mathf.Clamp01(t / 12f));

        /// <summary>
        /// A ring of silence runs out from <paramref name="p"/>: one round stroke of ink, heavy where the brush was set down and open where it was lifted, with a violet hair inside it. The
        /// dimness behind it is clear again in the middle, so nobody is hidden. It goes as the lines do, from where it began.
        /// </summary>
        internal void ShizukaHush(Vector2 p, float reach, float wait, float frames, float dim)
        {
            float whole = wait + frames, set = Random.Range(195f, 250f);
            Dyn("ShizukaHush", MeshKit.Alpha, Order + 45, whole * ShizukaFrame, true, (rib, u) =>
            {
                float t = u * whole - wait;
                if (t < 0f) return;
                float r = reach * ShizukaHushAt(t + 1f), left = 1f - KMath.Smooth01(Mathf.InverseLerp(frames * .3f, frames, t)), eaten = ShizukaEats(t, frames * .25f, frames);
                Color clear = ShizukaInk.WithA(0f), dark = ShizukaInk.WithA(dim * left);
                ShizukaRound(rib, p, r * .35f, r * .86f, clear, dark);
                ShizukaRound(rib, p, r * .86f, r, dark, clear);
                float thick = Mathf.Min(.04f, r * .06f);
                ShizukaBrush(rib, p, r, thick, set, eaten, ShizukaInk);
                ShizukaBrush(rib, p, r - thick * .3f, thick * .3f, set + 6f, eaten, ShizukaBody);
            });
        }

        static void ShizukaRound(Ribbon rib, Vector2 c, float inner, float outer, Color ci, Color co)
        {
            const int Seg = 40;
            rib.Break();
            for (int i = 0; i <= Seg; i++)
            {
                Vector2 d = KMath.Dir(i * 360f / Seg);
                rib.Add(c + d * inner, c + d * outer, ci, co);
            }
            rib.Break();
        }

        // One stroke round a circle from a place in degrees, clockwise, 330 of them: soon at its thickest, and thinner all the way to where it lifts.
        static void ShizukaBrush(Ribbon rib, Vector2 c, float r, float thick, float set, float eaten, Color paint)
        {
            const int Seg = 52;
            rib.Break();
            for (int i = 0; i <= Seg; i++)
            {
                float k = Mathf.Lerp(eaten, 1f, i / (float)Seg), w = thick * Mathf.Min(1f, (k - eaten) * 12f) * Mathf.Lerp(1f, .12f, Mathf.Pow(k, .8f)) * Mathf.Min(1f, (1f - k) * 9f);
                Vector2 d = KMath.Dir(set - 330f * k);
                rib.Add(c + d * (r + w * .5f), c + d * (r - w * .5f), paint, paint);
            }
            rib.Break();
        }

        /// <summary>
        /// He turns a blow aside: one upright hair where the blades met, sparks, and the hush that runs after the sparks. Each stops where it is overtaken and goes dark. A perfect one is
        /// taller and wider, and 8 frames later a level hair opens through both fighters.
        /// </summary>
        internal void ShizukaParry(Vector2 p, Vector2 toward, bool perfect, float deck)
        {
            float tall = perfect ? 3.3f : 2.3f, half = perfect ? .02f : .015f, life = (perfect ? 24f : 16f) * ShizukaFrame, reach = perfect ? 1.2f : .85f;
            Vector2 top = p + Vector2.up * (tall * .55f), foot = new(p.x, Mathf.Max(deck + .04f, p.y - tall * .45f));
            Dyn("ShizukaParry", MeshKit.Alpha, Order + 49, life, true, (rib, u) =>
            {
                float from = ShizukaEats(u, .25f, 1f), w = half * (1f - .6f * u);
                ShizukaHair(rib, top, foot, from, 1f, w, .55f, ShizukaInk, .013f);
                ShizukaHair(rib, top, foot, from, 1f, w, .55f, ShizukaBody);
                ShizukaHair(rib, top, foot, from, 1f, w * .5f, .55f, ShizukaCore);
            });
            Dyn("ShizukaParryLight", AddHDR(2.6f), Order + 53, 4f * ShizukaFrame, true, (rib, u) =>
                ShizukaHair(rib, top, foot, 0f, 1f, half * .8f * (1f - u), .55f, ShizukaCore.WithA(ShizukaGlow)));

            // the sparks, and the frame the hush reaches each of them
            const float Hushed = 4f;
            int n = perfect ? 16 : 11;
            var way = new Vector2[n];
            var far = new float[n];
            var held = new float[n];
            float back = KMath.Ang(toward);
            for (int i = 0; i < n; i++)
            {
                way[i] = KMath.Dir(i % 4 == 3 ? back + 180f + Random.Range(-40f, 40f) : back + Random.Range(-75f, 75f));
                far[i] = reach * Random.Range(.55f, 1.05f);
                held[i] = 20f;
                for (float t = Hushed; t < 20f; t += .5f)
                    if (reach * ShizukaHushAt(t - Hushed) >= far[i] * KMath.Apply(Ease.OutQuad, t / 9f)) { held[i] = t; break; }
            }
            const float Frames = 24f;
            Dyn("ShizukaParrySparks", MeshKit.Alpha, Order + 44, Frames * ShizukaFrame, true, (rib, u) =>
            {
                float t = u * Frames + 1f;
                for (int i = 0; i < n; i++)
                {
                    float at = Mathf.Min(t, held[i]), d = far[i] * KMath.Apply(Ease.OutQuad, at / 9f), dark = Mathf.Clamp01((t - held[i]) / 12f);
                    if (dark >= 1f) continue;
                    Vector2 head = p + way[i] * (.04f + d), tail = head - way[i] * Mathf.Min(d + .02f, dark > 0f ? .1f : .26f);
                    float w = .0115f * (1f - dark * dark);
                    ShizukaHair(rib, tail, head, 0f, 1f, w, .75f, ShizukaInk, .007f);
                    ShizukaHair(rib, tail, head, 0f, 1f, w, .75f, dark > 0f ? ShizukaShade : ShizukaCore);
                }
            });
            ShizukaHush(p, reach, Hushed - 1f, perfect ? 20f : 15f, perfect ? .32f : .34f);
            if (perfect) ShizukaLens(p, toward.x >= 0f ? 2f : 178f, 1.7f, .026f, 8f, 20f, true);
        }

        // =====================================================================================
        //  THE PETALS
        // =====================================================================================
        /// <summary>
        /// Petals come to rest where <paramref name="petals"/> says and hang there. They drop on <see cref="ShizukaPetals.Fall"/>, or by themselves when they have hung for their longest.
        /// </summary>
        internal ShizukaPetals ShizukaHang(ShizukaPetals petals, Fighter f)
        {
            const float Falling = 2.7f;
            bool back = false, front = false;
            for (int i = 0; i < petals.all.Length; i++)
            {
                petals.all[i].down = -1f;
                back |= petals.all[i].behind;
                front |= !petals.all[i].behind;
            }
            float whole = petals.gather + petals.most + Falling;
            // not the move's to hurry: a silent cut still comes when he is struck out of his stillness, and they wait for it. ShizukaFx ends them
            var maker = _maker;
            _maker = null;
            void Layer(string name, int order, bool behind) => Track(name, MeshKit.Alpha, order, whole, (rib, u) =>
            {
                petals.now = u * whole;
                if (petals.over) return false;
                if (petals.Hanging && petals.now >= petals.gather + petals.most) petals.Fall();
                float shut = petals.folds < 0f ? 1f : 1f - Mathf.Clamp01((petals.now - petals.folds) / (6f * ShizukaFrame));
                if (shut <= 0f || petals.falls >= 0f && petals.now - petals.falls > Falling) { petals.over = true; return false; }
                for (int i = 0; i < petals.all.Length; i++)
                    if (petals.all[i].behind == behind) ShizukaPetalAt(rib, petals, i, shut);
                return true;
            });
            if (back) Layer("ShizukaPetalsBehind", f != null && f.rig != null ? BehindBoth(f, 30) : Order - 30, true);
            if (front) Layer("ShizukaPetals", Order + 38, false);
            _maker = maker;
            return petals;
        }

        static void ShizukaPetalAt(Ribbon rib, ShizukaPetals set, int i, float shut)
        {
            ref var petal = ref set.all[i];
            float side = i % 2 == 0 ? 1f : -1f, t = set.now, fold = petal.fold, turn = petal.turn;
            Vector2 at = petal.rest;
            if (t < set.gather)
            {
                float come = KMath.Apply(Ease.OutExpo, t / set.gather);
                at = Vector2.Lerp(petal.from, petal.rest, come);
                turn += side * 150f * (1f - come);
                shut *= Mathf.Clamp01(t / (3f * ShizukaFrame));
            }
            float falling = set.falls < 0f ? 0f : t - set.falls - i * .025f;        // one after another, too close to count
            if (falling > 0f)
            {
                float loose = 1f - Mathf.Exp(-falling / .24f);                       // it takes a moment to get going
                at.y -= .95f * (falling - .24f * loose);
                at.x += side * .13f * loose * Mathf.Sin(falling * 3.3f);
                turn += side * 46f * loose * Mathf.Sin(falling * 2.5f);
                fold = Mathf.Lerp(fold, .3f + .7f * Mathf.Abs(Mathf.Cos(falling * 3.6f + i)), loose);
                if (at.y <= set.deck + .02f)
                {
                    if (petal.down < 0f) petal.down = t;
                    float lies = t - petal.down;
                    at.y = set.deck + .02f;
                    fold = .32f;
                    turn = side > 0f ? 6f : 174f;
                    shut *= 1f - KMath.Smooth01(Mathf.InverseLerp(.15f, .5f, lies));
                }
            }
            if (shut > .02f) ShizukaPetal(rib, at, petal.size, turn, fold * shut);
        }

        /// <summary>One petal: two round lobes with a nick between them, pale on one side of the vein and deep on the other, in an ink rim.</summary>
        static void ShizukaPetal(Ribbon rib, Vector2 c, float size, float turn, float fold)
        {
            Vector2 d = KMath.Dir(turn), n = new(-d.y, d.x), root = c - d * (size * .5f);
            const int Seg = 9;
            const float Rim = .0085f;
            for (int layer = 0; layer < 2; layer++)
                for (int half = -1; half <= 1; half += 2)
                {
                    float rim = layer == 0 ? Rim : 0f;
                    Color paint = layer == 0 ? ShizukaInk : half > 0 ? ShizukaCore : ShizukaBody;
                    rib.Break();
                    for (int i = 0; i <= Seg; i++)
                    {
                        float k = i / (float)Seg, swell = Mathf.Sin(Mathf.Pow(k * .93f, .72f) * Mathf.PI);
                        float w = size * .4f * fold * Mathf.Pow(Mathf.Max(0f, swell), .75f) + rim, reach = rim * (2f * k - 1f);
                        rib.Add(root + d * (size * k * .84f + reach), root + d * (size * k + reach) + n * (half * w), paint, paint);
                    }
                    rib.Break();
                }
        }

        // =====================================================================================
        //  THE FEET
        // =====================================================================================
        /// <summary>A foot comes down: a hair on the deck, as wide as the step was heavy (1 a hard landing, more for a blow into the deck). It thins to its middle and raises no dust.</summary>
        internal void ShizukaStep(Vector2 at, float weight)
        {
            float reach = Mathf.LerpUnclamped(.14f, .75f, weight), half = Mathf.LerpUnclamped(.005f, .012f, weight);
            Vector2 a = at + new Vector2(-reach, .015f), b = at + new Vector2(reach, .015f);
            Dyn("ShizukaStep", MeshKit.Alpha, Order - 16, Mathf.Lerp(7f, 15f, weight) * ShizukaFrame, false, (rib, u) =>
            {
                float shut = ShizukaEats(u, .2f, 1f) * .5f;
                ShizukaHair(rib, a, b, shut, 1f - shut, half * (1f - .5f * u), .5f, ShizukaInk, .008f);
                ShizukaHair(rib, a, b, shut, 1f - shut, half * (1f - .5f * u), .5f, u < .35f ? ShizukaCore : ShizukaBody);
            });
        }

        /// <summary>He is gone from here: his outline stands for 10 frames without moving, folds shut on its own upright line, and the line goes out.</summary>
        internal void ShizukaAfterimage(FighterRig rig)
        {
            if (rig == null) return;
            var root = rig.Snapshot(ShizukaShade, rig.baseOrder - 40, silhouette: true);
            root.transform.SetParent(transform, true);
            var rs = root.GetComponentsInChildren<MeshRenderer>();
            if (rs.Length == 0) { MeshKit.DestroySafe(root); return; }
            var bounds = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) bounds.Encapsulate(rs[i].bounds);
            float x = rig.transform.position.x, tall = Mathf.Min(1.9f, bounds.size.y), foot = rig.transform.position.y;
            var fx = new ShizukaShadow { go = root, rs = rs, x = x, life = ShizukaShadow.Shut * ShizukaFrame, maker = _maker };
            _live.Add(fx);
            fx.Tick(0f);
            const float From = ShizukaShadow.Shut - 2f, Frames = 9f;
            Vector2 a = new(x, foot + tall), b = new(x, foot + .05f);
            Track("ShizukaShadowLine", MeshKit.Alpha, rig.baseOrder - 39, (From + Frames) * ShizukaFrame, (rib, u) =>
            {
                float t = u * (From + Frames) - From;
                if (t < 0f) return true;
                float from = ShizukaEats(t / Frames, .15f, 1f), w = .012f * (1f - .5f * t / Frames);
                ShizukaHair(rib, a, b, from, 1f, w, .5f, ShizukaInk, .008f);
                ShizukaHair(rib, a, b, from, 1f, w, .5f, t < 3f ? ShizukaCore : ShizukaBody);
                return true;
            });
        }

        sealed class ShizukaShadow : Fx
        {
            internal const float Still = 10f, Shut = 15f;
            public MeshRenderer[] rs;
            public float x;
            readonly MaterialPropertyBlock _mpb = new();

            public override void Tick(float u)
            {
                float frame = u * Shut, wide = 1f - KMath.Apply(Ease.InQuad, Mathf.InverseLerp(Still, Shut, frame)) * .97f;
                go.transform.localScale = new Vector3(wide, 1f, 1f);
                go.transform.position = new Vector3(x * (1f - wide), 0f, 0f);       // about the line he stood on
                foreach (var r in rs)
                {
                    if (r == null) continue;
                    r.GetPropertyBlock(_mpb);
                    _mpb.SetVector(MeshKit.PropColor, new Vector4(1f, 1f, 1f, Mathf.Lerp(.75f, .5f, wide)));
                    _mpb.SetColor(MeshKit.PropFlashColor, Color.Lerp(ShizukaBody, ShizukaShade, wide));
                    _mpb.SetFloat(MeshKit.PropFlash, 1f);
                    r.SetPropertyBlock(_mpb);
                }
            }
        }
    }
}
