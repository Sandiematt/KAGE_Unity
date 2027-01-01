using UnityEngine;

namespace Kage
{
    public sealed partial class NisshokuFx
    {
        static readonly Color Ink = KMath.Hex("#090812"), Night = KMath.Hex("#262a5e"), Silver = KMath.Hex("#c9d6f4"), Pale = KMath.Hex("#f8fbff"),
            Iron = KMath.Hex("#2a1210"), Fire = KMath.Hex("#d9560e"), Gold = KMath.Hex("#ffab22"), Hot = KMath.Hex("#ffe08c"), Dull = KMath.Hex("#5b5a72"), Steel = KMath.Hex("#c3cbe6");

        // =====================================================================================
        //  THE TWO ARCS
        // =====================================================================================
        /// <summary>The moon: ink, the night, and its light along the outer edge. Smooth.</summary>
        static void MoonArc(Ribbon r, Vector2 c, float radius, float from, float to, float depth, float fade)
        {
            float lap = Mathf.Sign(to - from) * 180f / Mathf.PI / Mathf.Max(.1f, radius);
            Sickle(r, c, radius + .016f, from - lap * .035f, to + lap * .035f, depth + .034f, Faded(Ink, fade));
            Sickle(r, c, radius, from, to, depth, Faded(Night, fade));
            Sickle(r, c, radius, from, to, depth, Faded(Silver, fade), .52f, 0f);
            Sickle(r, c, radius, from + lap * .02f, to - lap * .02f, depth, Faded(Pale, fade), .24f, .05f);
        }

        /// <summary>The sun: black iron with fire on its outer edge, and rays that stand out of it, longest in the middle.</summary>
        static void SunArc(Ribbon r, Vector2 c, float radius, float from, float to, float depth, float ray, float fade)
        {
            float lap = Mathf.Sign(to - from) * 180f / Mathf.PI / Mathf.Max(.1f, radius);
            if (ray > .012f)
            {
                // feathers of fire, one after the other without a gap, all swept back the way the crescent came: broad where they stand, and highest in the middle of the arc
                int n = Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(to - from) * Mathf.Deg2Rad * radius / .17f), 2, 9);
                float step = (to - from) / (n + .6f);
                for (int pass = 0; pass < 3; pass++)
                    for (int i = 0; i < n; i++)
                    {
                        float a = from + step * (i + .5f), t = (i + .6f) / n, high = ray * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * .9f + .06f)), .8f);
                        float rim = pass == 0 ? .02f : 0f, slim = pass == 2 ? .45f : 1f, inner = radius - depth * .2f, over = 180f / Mathf.PI / Mathf.Max(.1f, radius) * rim * Mathf.Sign(step);
                        Color col = Faded(pass == 0 ? Ink : pass == 1 ? Fire : Gold, fade);
                        Vector2 front = c + KMath.Dir(a - over) * inner, back = c + KMath.Dir(a + step * slim + over) * inner;
                        Vector2 tip = c + KMath.Dir(a + step * 1.35f + over * 2.5f) * (radius + high * (pass == 2 ? .8f : 1f) + rim);
                        r.AddTriangle(front, back, tip, col, col, col);
                    }
            }
            Sickle(r, c, radius + .016f, from - lap * .035f, to + lap * .035f, depth + .034f, Faded(Ink, fade));
            Sickle(r, c, radius, from, to, depth, Faded(Iron, fade));
            Sickle(r, c, radius, from, to, depth, Faded(Fire, fade), .66f, 0f);
            Sickle(r, c, radius, from, to, depth, Faded(Gold, fade), .42f, 0f);
            Sickle(r, c, radius, from + lap * .02f, to - lap * .02f, depth, Faded(Hot, fade), .16f, .03f);
        }

        /// <summary>The round a stroke lies on: through its newest point, its middle and its oldest. False when it is too straight for one.</summary>
        bool Orbit(out Vector2 c, out float radius, out float from, out float to)
        {
            Vector2 a = line[0], b = line[Steps / 2], d = line[Steps];
            (c, radius, from, to) = (default, 0f, 0f, 0f);
            float twist = 2f * (a.x * (b.y - d.y) + b.x * (d.y - a.y) + d.x * (a.y - b.y));
            if (Mathf.Abs(twist) < 1e-4f) return false;
            float aa = a.sqrMagnitude, bb = b.sqrMagnitude, dd = d.sqrMagnitude;
            c = new Vector2((aa * (b.y - d.y) + bb * (d.y - a.y) + dd * (a.y - b.y)) / twist, (aa * (d.x - b.x) + bb * (a.x - d.x) + dd * (b.x - a.x)) / twist);
            radius = (a - c).magnitude;
            if (radius > 1.15f) return false;
            from = KMath.Ang(a - c);
            float half = Mathf.DeltaAngle(from, KMath.Ang(b - c));
            to = from + half + Mathf.DeltaAngle(from + half, KMath.Ang(d - c));
            return true;
        }

        void Moonrise(Ribbon r, int from, int to, float depth, float longest) => Stroke(r, from, to, depth, longest, true);
        void Sunrise(Ribbon r, int from, int to, float depth, float longest) => Stroke(r, from, to, depth, longest, false);

        /// <summary>
        /// A swing: the arc the crescent has just gone, laid on a true round, and across the gap the thin arc of the other. It wanes from its old end.
        /// </summary>
        void Stroke(Ribbon r, int from, int to, float depth, float longest, bool moon)
        {
            float left = Left(path[0].frame, from, to);
            if (left <= 0f || !Trace(from - 1, moon, longest)) return;
            depth *= Mathf.Min(1f, .35f + length / (longest * .8f)) * (.35f + .65f * left);
            float fade = Mathf.Min(1f, left * 1.7f);
            if (!Orbit(out var c, out float radius, out float a, out float b))
            {
                Flat(r, moon, depth * .5f, fade);
                return;
            }
            float span = b - a;
            b = a + Mathf.Clamp(span, -285f, 285f) * (.4f + .6f * left);
            if (moon) MoonArc(r, c, radius, a, b, depth, fade);
            else SunArc(r, c, radius, a, b, depth, depth * .7f * left, fade);

            // the other one, on the far side of the same round and a little inside it: two gaps, never less than a hand wide. Not into the deck
            float open = 360f - Mathf.Abs(span), rest = Mathf.Min(open - 90f, 78f) * left;
            if (rest < 18f || length < .5f || radius > .7f) return;       // on a wide round it would stand far off from him, alone
            float mid = a - Mathf.Sign(span) * open * .5f, thin = depth * .4f, inside = radius * .84f;
            if (c.y - inside * 1.04f < Kage.Floor && Mathf.Abs(Mathf.DeltaAngle(mid, -90f)) < 75f) return;
            if (moon) SunArc(r, c, inside, mid - rest * .5f, mid + rest * .5f, thin, 0f, fade);
            else MoonArc(r, c, inside, mid - rest * .5f, mid + rest * .5f, thin, fade);
        }

        // =====================================================================================
        //  THE ECLIPSE
        // =====================================================================================
        /// <summary>
        /// Both hands: silver and gold run round him apart, and from <paramref name="meets"/> on they shut into one ring between the two crescents, with the black disc in it.
        /// </summary>
        void Closing(Ribbon r, int frame, int from, int meets, int to, float size)
        {
            if (frame < from) return;
            if (frame < meets)
            {
                float grown = Mathf.Clamp01((frame - from + 1) / 5f);
                Turned(r, true, from - 1, grown);
                Turned(r, false, from - 1, grown);
                return;
            }
            if (_shut) return;
            float left = to == 0 ? 0f : Mathf.Clamp01((to - frame + 1f) / 4f), shut = Smooth(meets - 1f, meets + 3f, frame);
            if (left <= 0f) return;
            Vector2 at = (path[0].tip + path[0].lead) * .5f;
            Rings(r, at, size * (.8f + .2f * shut), Mathf.Lerp(70f, 0f, shut), frame * 24f * Facing, left);
        }

        /// <summary>The way one hand has gone while he turns.</summary>
        void Turned(Ribbon r, bool moon, int from, float grown)
        {
            if (!Trace(from, moon, 1.3f)) return;
            if (Orbit(out var c, out float radius, out float a, out float b))
            {
                b = a + Mathf.Clamp(b - a, -200f, 200f);
                if (moon) MoonArc(r, c, radius, a, b, .1f * grown, 1f);
                else SunArc(r, c, radius, a, b, .1f * grown, .06f * grown, 1f);
                return;
            }
            Flat(r, moon, .042f * grown, 1f);
        }

        /// <summary>A way too straight to lie on a round: a flat sickle, bent a little so that it is none the less one.</summary>
        void Flat(Ribbon r, bool moon, float half, float fade)
        {
            float bow = length * .07f;
            Lane(r, 0f, 1f, 0f, 0f, bow, half + .016f, Cut.Sickle, Faded(Ink, fade));
            Lane(r, .03f, .97f, 0f, 0f, bow, half, Cut.Sickle, Faded(moon ? Night : Fire, fade));
            Lane(r, .03f, .97f, 0f, 0f, bow, half, Cut.Sickle, Faded(moon ? Silver : Gold, fade), .1f, 1f);
        }

        /// <summary>The black disc and the two halves of its ring. <paramref name="gap"/>: degrees still open between them. At nought there is one thin corona.</summary>
        static void Rings(Ribbon r, Vector2 at, float radius, float gap, float turned, float fade)
        {
            float shut = 1f - gap / 90f;
            Disc(r, at, radius * (.62f + .38f * shut), Faded(Ink, fade));
            float ring = radius * Mathf.Lerp(1.4f, 1.14f, shut), deep = Mathf.Lerp(.07f, .035f, shut);
            if (gap > 2f)
            {
                MoonArc(r, at, ring, turned + gap * .5f, turned + 180f - gap * .5f, deep, fade);
                SunArc(r, at, ring, turned + 180f + gap * .5f, turned + 360f - gap * .5f, deep, .03f, fade);
                return;
            }
            Hoop(r, at, radius, .022f, Faded(Ink, fade));
            Hoop(r, at, radius, .009f, Faded(Hot, fade));
        }

        /// <summary>The blow of both hands has landed: the sun goes out over the place. A black disc, a thin corona with long uneven rays, one bright bead on its rim that runs round it, and then the light
        /// comes back from one side and the disc is a sickle, and gone.</summary>
        void Eclipse(Vector2 at, Vector2 dir, float size)
        {
            float lean = KMath.Ang(Axis(dir)), way = Facing;
            Beat("Nisshoku eclipse", 8, (r, u) =>
            {
                float shut = Out(Mathf.Clamp01(u / .16f)), wane = Smooth(.5f, 1f, u), fade = 1f - Smooth(.86f, 1f, u);
                float radius = size * (.3f + .05f * u) * (.75f + .25f * shut);
                // the corona: streamers of light, broad at the disc and drawn out to hairs, long to both sides of the blow and short along it, none as long as the next
                const int rays = 18;
                float burst = Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * 1.05f + .16f));
                for (int pass = 0; pass < 2; pass++)
                    for (int i = 0; i < rays; i++)
                    {
                        float a = lean + (i + .34f * Dice(i * 3)) * 360f / rays + 12f * u * way, along = Mathf.Abs(Mathf.Sin((a - lean) * Mathf.Deg2Rad));
                        float reach = size * burst * (.05f + .3f * along * along + .2f * Mathf.Abs(Dice(i + 40))) * (i % 2 == 0 ? 1f : .5f), wide = size * (.016f + .014f * along) + (pass == 0 ? .012f : 0f);
                        Vector2 d = KMath.Dir(a), n = Across(d) * wide, root = at + d * (radius * .96f);
                        Color c = Faded(pass == 0 ? Ink : i % 3 == 0 ? Gold : Pale, fade);
                        Vector2 tip = root + d * (reach + (pass == 0 ? .045f : 0f)) + Across(d) * (reach * .16f * way);
                        r.AddTriangle(root - n, root + n, tip, c, c, c);
                    }
                float ring = radius + .012f;
                // the disc wanes: what is left of it is a sickle on the far side
                if (wane <= 0f) Disc(r, at, radius, Faded(Ink, fade));
                else Sickle(r, at, radius, lean - 110f + 50f * wane, lean + 110f - 50f * wane, radius * 2f * (1f - wane) + .02f, Faded(Ink, fade));
                if (wane < .6f) Hoop(r, at, ring, .013f * size * (1f - wane), Faded(Hot, fade));
                Vector2 bead = at + KMath.Dir(lean + (150f - 210f * Out(u)) * way) * ring;
                Disc(r, bead, .045f * size * (1f - u), Pale);
                Glitter(r, bead, Axis(bead - at), .62f * size * (1f - u * u), Faded(Ink, fade), Pale);
            });
        }

        /// <summary>
        /// The moon out there and the sun with him, and what is between them is drawn together: the two halves of one ring, the silver one at the moon and the golden one before him, come in from both sides,
        /// and the light between them runs to the middle.
        /// </summary>
        void Narrows(Ribbon r, int frame)
        {
            int from = NisshokuMoves.DrawsIn - 2, shuts = NisshokuMoves.Shuts;
            if (frame < from || frame >= shuts) return;
            float u = (frame - from) / (float)(shuts - from), grown = Smooth(0f, .35f, u);
            Vector2 mid = Kage.Between;
            float half = Mathf.Max(.55f, Mathf.Abs(Kage.MoonAt.x - mid.x)), to = Kage.MoonAt.x >= mid.x ? 0f : 180f, radius = Mathf.Lerp(half, half * .55f + .12f, u * u);
            const int streaks = 16;
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < streaks; i++)
                {
                    float a = (i + .4f * Dice(i * 7)) * 360f / streaks, run = Mathf.Repeat(u * 1.6f + .5f + .5f * Dice(i + 21), 1f), far = Mathf.Lerp(radius * .95f, radius * .2f, run), long_ = radius * .34f * Mathf.Sin(Mathf.PI * run) * grown;
                    Vector2 d = KMath.Dir(a), p = mid + new Vector2(d.x * far, d.y * far * .8f), n = Across(d) * (pass == 0 ? .03f : .014f);
                    if (p.y < Kage.Floor + .03f) continue;
                    Color c = pass == 0 ? Ink : d.x * (to == 0f ? 1f : -1f) > 0f ? Pale : Hot;
                    r.AddTriangle(p + d * long_ - n, p + d * long_ + n, p - d * (pass == 0 ? .03f : 0f), c, c, c);
                }
            float arc = Mathf.Lerp(28f, 74f, grown);
            MoonArc(r, mid, radius, to - arc, to + arc, .12f * grown, 1f);
            SunArc(r, mid, radius, to + 180f - arc, to + 180f + arc, .12f * grown, .08f * grown, 1f);
            Disc(r, mid, .05f + .13f * u, Ink);
            Hoop(r, mid, .065f + .14f * u, .008f, Hot);
        }

        /// <summary>They have shut: the two halves are home in a moment, and over the place stands the largest eclipse he has, with a wave along the deck.</summary>
        void Implode(Vector2 mid, Vector2 span)
        {
            float half = Mathf.Max(.5f, Mathf.Abs(span.x)), to = span.x >= 0f ? 0f : 180f;
            Beat("Nisshoku implosion", 5, (r, u) =>
            {
                float radius = Mathf.Lerp(half * .6f, .3f, Out(u)), arc = Mathf.Lerp(74f, 90f, u), fade = 1f - Smooth(.7f, 1f, u);
                MoonArc(r, mid, radius, to - arc, to + arc, .16f, fade);
                SunArc(r, mid, radius, to + 180f - arc, to + 180f + arc, .16f, .12f, fade);
            });
            Eclipse(mid, new Vector2(Facing, 0f), 1.9f);
            Wave(mid, 1.75f);
        }

        // =====================================================================================
        //  BLOWS
        // =====================================================================================
        /// <summary>
        /// The mark of a blow: the round broken open by it. The striking half stands on the far side, bowed the way it went, the thin one behind it, and they part. <paramref name="moon"/>: null for a boot.
        /// </summary>
        void Round(Vector2 at, Vector2 dir, float size, bool? moon, int frames)
        {
            float lean = KMath.Ang(Axis(dir)), way = Facing;
            Vector2 d = Axis(dir);
            Beat("Nisshoku round", frames, (r, u) =>
            {
                float grown = Out(Mathf.Clamp01(u / .3f)), gone = Smooth(.35f, 1f, u), fade = 1f - Smooth(.82f, 1f, u);
                float radius = size * (.17f + .13f * grown), wide = Mathf.Lerp(104f, 34f, gone), turn = 26f * u * way, apart = size * .1f * Out(u);
                float deep = size * .115f * (1f - .55f * gone);
                Vector2 near = at - d * apart, far = at + d * apart;
                if (moon == null)
                {
                    // nothing of the weapon in it: two pale arcs, no light and no metal
                    Sickle(r, far, radius + .014f, lean - wide * .8f, lean + wide * .8f, deep * .7f + .03f, Faded(Ink, fade));
                    Sickle(r, far, radius, lean - wide * .74f, lean + wide * .74f, deep * .8f, Faded(Steel, fade));
                    Sickle(r, near, radius + .012f, lean + 180f - wide * .44f, lean + 180f + wide * .44f, deep * .5f + .024f, Faded(Ink, fade));
                    Sickle(r, near, radius, lean + 180f - wide * .4f, lean + 180f + wide * .4f, deep * .5f, Faded(Dull, fade));
                    return;
                }
                if (moon.Value)
                {
                    MoonArc(r, far, radius, lean + turn - wide, lean + turn + wide, deep, fade);
                    SunArc(r, near, radius * .94f, lean + turn + 180f - wide * .44f, lean + turn + 180f + wide * .44f, deep * .4f, 0f, fade);
                }
                else
                {
                    SunArc(r, far, radius, lean + turn - wide, lean + turn + wide, deep, size * .12f * (1f - gone) * grown, fade);
                    MoonArc(r, near, radius * .94f, lean + turn + 180f - wide * .44f, lean + turn + 180f + wide * .44f, deep * .4f, fade);
                }
                if (u < .4f) Glitter(r, at, d, .42f * size * (1f - u / .4f), Ink, moon.Value ? Pale : Hot);
            });
        }

        /// <summary>On a guard the arc is dented and springs off in three pieces, back over the hand that struck.</summary>
        void Dented(Vector2 at, Vector2 dir, float size, bool moon)
        {
            float lean = KMath.Ang(Axis(dir));
            Vector2 back = Axis(-Axis(dir) + new Vector2(0f, .55f));
            Beat("Nisshoku dent", 7, (r, u) =>
            {
                float fade = 1f - Smooth(.55f, 1f, u), t = Out(u);
                for (int i = -1; i <= 1; i++)
                {
                    float a = lean + 180f + i * 62f;
                    Vector2 p = at + back * (size * .12f * t) + KMath.Dir(a) * (size * .13f * t) - Vector2.up * (.14f * u * u);
                    float half = 40f * (1f - .35f * u), spin = i * 60f * u, radius = size * .31f;
                    if (moon) MoonArc(r, p, radius, a + spin - half, a + spin + half, size * .085f, fade);
                    else SunArc(r, p, radius, a + spin - half, a + spin + half, size * .085f, 0f, fade);
                }
                if (u < .3f) Glitter(r, at, Across(Axis(dir)), .3f * size * (1f - u / .3f), Ink, Pale);
            });
        }

        /// <summary>The two crescents laid over each other: an eye of silver and gold that opens on the blow and throws it back. A perfect one has the black sun in it.</summary>
        void Crossed(Vector2 at, Vector2 toward, bool perfect)
        {
            Vector2 d = Axis(toward);
            float lean = KMath.Ang(d), size = perfect ? 1.2f : .92f;
            Beat("Nisshoku parry", 8, (r, u) =>
            {
                float t = Out(Mathf.Clamp01(u / .4f)), gone = Smooth(.45f, 1f, u), fade = 1f - Smooth(.84f, 1f, u);
                float radius = size * .36f, half = Mathf.Lerp(74f, 28f, gone), apart = size * Mathf.Lerp(.2f, -.05f, t);
                if (perfect && u < .7f) Disc(r, at, size * .15f * (1f - Smooth(.3f, .7f, u)), Ink);
                MoonArc(r, at - d * apart, radius, lean - half, lean + half, size * .1f * (1f - .4f * gone), fade);
                SunArc(r, at + d * apart, radius, lean + 180f - half, lean + 180f + half, size * .1f * (1f - .4f * gone), perfect ? .07f * (1f - gone) : 0f, fade);
                if (u < .5f) Glitter(r, at + d * (radius - apart) * t, Across(d), (perfect ? .72f : .46f) * (1f - u / .5f), Ink, Pale);
            });
        }

        // =====================================================================================
        //  THE CHARGE
        // =====================================================================================
        /// <summary>The middle of the fist and the arc's own radius, from the line the drawing gives.</summary>
        static (Vector2 fist, float radius, float lean) Crescent(Vector2 bar, Vector2 edge)
        {
            Vector2 d = edge - bar;
            return (bar - d * .38f, Mathf.Max(.2f, d.magnitude * 1.38f), KMath.Ang(Axis(d)));
        }

        /// <summary>He holds a charge: a rim of moonlight lies on the sun crescent from horn to horn, and one bright bead runs along it.</summary>
        void Lit(Ribbon r, Vector2 bar, Vector2 edge, float shown)
        {
            var (fist, radius, lean) = Crescent(bar, edge);
            float breath = .5f + .5f * Mathf.Sin(clock * 7f), half = 96f * shown, ring = radius + .045f;
            Sickle(r, fist, ring + .02f, lean - half - 5f, lean + half + 5f, .086f, Faded(Ink, shown));
            Sickle(r, fist, ring, lean - half, lean + half, .05f + .012f * breath, Faded(Silver, shown));
            Sickle(r, fist, ring, lean - half, lean + half, .05f + .012f * breath, Faded(Pale, shown), .5f, .06f);
            float run = Mathf.Repeat(clock * .8f, 1f);
            Glitter(r, fist + KMath.Dir(lean + Mathf.Lerp(-half, half, run) * .86f) * (ring - .015f), KMath.Dir(lean + Mathf.Lerp(-half, half, run) * .86f), .24f * shown * Mathf.Sin(Mathf.PI * run), Ink, Pale);
        }

        /// <summary>
        /// Two charges: both crescents stand in one unbroken light, each a black disc in a whole ring with rays that flicker round it. Whoever sees it knows that the next blow of both is the total one.
        /// </summary>
        void Whole(Ribbon r, float shown)
        {
            One(Weapon(0f), Weapon(1f), 0);
            if (OffWeapon(0f, out var bar) && OffWeapon(1f, out var edge)) One(bar, edge, 7);

            void One(Vector2 a, Vector2 b, int seed)
            {
                var (fist, radius, lean) = Crescent(a, b);
                float ring = radius + .015f, breath = .5f + .5f * Mathf.Sin(clock * 11f + seed);
                Hoop(r, fist, ring, .024f * shown, Faded(Ink, shown));
                Hoop(r, fist, ring, (.008f + .005f * breath) * shown, Faded(seed == 0 ? Hot : Pale, shown));
                const int rays = 10;
                for (int i = 0; i < rays; i++)
                {
                    float at = lean + i * 360f / rays + clock * 60f * (seed == 0 ? 1f : -1f);
                    float high = (.03f + .07f * Mathf.Abs(Mathf.Sin(clock * 9f + i * 2.1f + seed))) * (i % 2 == 0 ? 1f : .5f) * shown;
                    Vector2 d = KMath.Dir(at), n = Across(d) * .018f, root = fist + d * ring;
                    Color c = Faded(seed == 0 ? Gold : Silver, shown);
                    r.AddTriangle(root - n, root + n, root + d * high, c, c, c);
                }
            }
        }

        /// <summary>
        /// Corona opens: he hangs in the middle of a great round, and each crescent has drawn one half of it out of the place where they were crossed, the moon the fore half and the sun the hind one. Rays
        /// stand out of it all round, the longest the way his limbs point. It goes with him for as long as he hangs there, and lies behind both of them where the two halves meet, so nobody's face is under it.
        /// </summary>
        void Crown()
        {
            float way = Facing;
            Beat("Nisshoku crown", 13, (r, u) =>
            {
                Vector2 sun = Weapon(1f), moon = OffWeapon(1f, out var lead) ? lead : sun + new Vector2(way * 1.6f, 0f);
                Vector2 at = (sun + moon) * .5f - Vector2.up * .12f;
                float open = Out(Mathf.Clamp01(u / .3f)), gone = Smooth(.5f, 1f, u), fade = 1f - Smooth(.72f, 1f, u);
                float radius = Mathf.Max(.95f, (sun - moon).magnitude * .56f) * Mathf.Lerp(.45f, 1.06f, open), deep = .2f * (1f - .7f * gone) * (.4f + .6f * open), half = 86f * open * (1f - .45f * gone);
                const int rays = 16;
                for (int pass = 0; pass < 2; pass++)
                    for (int i = 0; i < rays; i++)
                    {
                        float a = i * 360f / rays + 9f + 14f * u * way;
                        Vector2 d = KMath.Dir(a);
                        if (at.y + d.y * radius < Kage.Floor + .03f) continue;
                        float high = (i % 4 == 0 ? .62f : i % 2 == 0 ? .38f : .2f) * open * (1f - gone), wide = .055f * (1f - .5f * gone) + (pass == 0 ? .018f : 0f);
                        Vector2 n = Across(d) * wide, root = at + d * (radius - .02f);
                        Color c = Faded(pass == 0 ? Ink : d.x * way > 0f ? Pale : Gold, fade);
                        r.AddTriangle(root - n, root + n, root + d * (high + (pass == 0 ? .05f : 0f)), c, c, c);
                    }
                float fore = way > 0f ? 0f : 180f;
                MoonArc(r, at, radius, fore - half * way, fore + half * way, deep, fade);
                SunArc(r, at, radius, fore + 180f - half * way, fore + 180f + half * way, deep, 0f, fade);
            });
        }

        /// <summary>
        /// The wave of a Total Eclipse: one ring that goes out to where it still strikes, <paramref name="reach"/> metres, black outside and burning inside, with long rays thrown ahead of it. The middle stays
        /// open, so both fighters can be seen through it.
        /// </summary>
        void Wave(Vector2 at, float reach)
        {
            float way = Facing;
            Beat("Nisshoku wave", 11, (r, u) =>
            {
                float t = Out(Mathf.Clamp01(u * 1.15f)), fade = 1f - Smooth(.6f, 1f, u), radius = Mathf.Lerp(.25f, reach, t), thick = .24f * (1f - .7f * u);
                const int rays = 26;
                for (int pass = 0; pass < 2; pass++)
                    for (int i = 0; i < rays; i++)
                    {
                        float a = (i + .3f * Dice(i * 5)) * 360f / rays + 20f * u * way;
                        Vector2 d = KMath.Dir(a);
                        if (at.y + d.y * radius < Kage.Floor + .02f) continue;           // nothing of it goes into the deck
                        float long_ = (.2f + .42f * Mathf.Abs(Dice(i + 60))) * (1f - u) * (i % 2 == 0 ? 1f : .55f), wide = .05f * (1f - .6f * u) + (pass == 0 ? .016f : 0f);
                        Vector2 n = Across(d) * wide, root = at + d * radius;
                        Color c = Faded(pass == 0 ? Ink : i % 3 == 0 ? Pale : Gold, fade);
                        r.AddTriangle(root - n, root + n, root + d * (long_ + (pass == 0 ? .05f : 0f)), c, c, c);
                    }
                Ring(radius + thick * .22f, thick * 1.3f + .03f, Faded(Ink, fade));
                Ring(radius - thick * .1f, thick * .55f, Faded(Fire, fade));
                Ring(radius - thick * .16f, thick * .3f, Faded(Hot, fade));
                if (u < .45f) Glitter(r, at, Vector2.right, 1.3f * (1f - u / .45f), Ink, Pale);

                // the part of a ring that stands over the deck
                void Ring(float radius_, float broad, Color c)
                {
                    float under = (at.y - Kage.Floor) / Mathf.Max(.01f, radius_);
                    if (under >= 1f) { Hoop(r, at, radius_, broad * .5f, c); return; }
                    float dip = Mathf.Asin(Mathf.Clamp(under, -1f, 1f)) * Mathf.Rad2Deg;
                    Sickle(r, at, radius_ + broad * .5f, -dip, 180f + dip, broad, c, 1f, 0f);
                }
            });
        }

        /// <summary>A moon blow has landed: its light leaves the foe as a small sickle and goes over to the sun crescent.</summary>
        void Lend(Vector2 at)
        {
            Beat("Nisshoku lend", 8, (r, u) =>
            {
                var (fist, radius, lean) = Crescent(Weapon(0f), Weapon(1f));
                float t = Smooth(.08f, .95f, u);
                Vector2 to = fist + KMath.Dir(lean) * radius, mid = (at + to) * .5f + Vector2.up * .3f;
                Vector2 p = Fighter.ChainBezier(at, mid, to, t);
                float a = Mathf.LerpAngle(90f, lean, t), half = Mathf.Lerp(120f, 80f, t), size = Mathf.Lerp(.1f, .17f, t);
                MoonArc(r, p - KMath.Dir(a) * size, size, a - half, a + half, .06f, 1f - Smooth(.9f, 1f, u));
            });
        }

        /// <summary>The sun spends it: silver and gold run once round each other over a small black sun, and go up with the foe.</summary>
        void Spent(Vector2 at, Vector2 dir)
        {
            float way = Facing;
            Beat("Nisshoku spend", 8, (r, u) =>
            {
                float t = Out(u), gone = Smooth(.55f, 1f, u), fade = 1f - Smooth(.86f, 1f, u);
                Vector2 p = at + new Vector2(way * .1f * t, .1f + .5f * t);
                float radius = .3f + .16f * t, turn = way * (200f * t - 90f), half = Mathf.Lerp(66f, 26f, gone);
                Disc(r, p, .12f * (1f - gone), Faded(Ink, fade));
                Hoop(r, p, .145f * (1f - gone), .01f, Faded(Hot, fade));
                MoonArc(r, p, radius, turn - half, turn + half, .1f * (1f - .5f * gone), fade);
                SunArc(r, p, radius, turn + 180f - half, turn + 180f + half, .1f * (1f - .5f * gone), .08f * (1f - gone), fade);
            });
        }

        /// <summary>He was struck: the rim breaks off the crescent in four dull pieces and drops.</summary>
        void Lost()
        {
            var (fist, radius, lean) = Crescent(Weapon(0f), Weapon(1f));
            Beat("Nisshoku lost", 8, (r, u) =>
            {
                float fade = 1f - Smooth(.6f, 1f, u);
                for (int i = 0; i < 4; i++)
                {
                    float a = lean - 72f + 48f * i;
                    Vector2 p = fist + KMath.Dir(a) * (.1f * Out(u)) - Vector2.up * ((.34f + .08f * (i % 2)) * u * u);
                    float spin = (i % 2 == 0 ? 80f : -60f) * u;
                    Sickle(r, p, radius + .06f, a + spin - 22f, a + spin + 22f, .06f, Faded(Ink, fade));
                    Sickle(r, p, radius + .045f, a + spin - 19f, a + spin + 19f, .034f, Faded(Dull, fade));
                }
            });
        }

        // =====================================================================================
        //  THE REST
        // =====================================================================================
        /// <summary>Guard: a dull edge on both arcs, no light.</summary>
        void Braced(Ribbon r)
        {
            if (_full > 0f) return;
            if (_lent <= 0f) Edge(Weapon(0f), Weapon(1f), Fire);
            if (OffWeapon(0f, out var bar) && OffWeapon(1f, out var edge)) Edge(bar, edge, Dull);
            void Edge(Vector2 a, Vector2 b, Color c)
            {
                var (fist, radius, lean) = Crescent(a, b);
                Sickle(r, fist, radius + .04f, lean - 62f, lean + 62f, .034f, Ink);
                Sickle(r, fist, radius + .032f, lean - 56f, lean + 56f, .018f, c);
            }
        }

        /// <summary>A dash: a flat sickle of each skims the deck behind him, the silver one over the gold.</summary>
        void Skim(Vector2 at, float way, bool first)
        {
            float size = first ? 1f : .7f;
            Beat("Nisshoku skim", 8, (r, u) =>
            {
                float t = Out(u), fade = 1f - Smooth(.5f, 1f, u), reach = size * (.35f + .5f * t);
                for (int i = 0; i < 2; i++)
                {
                    Vector2 a = at + new Vector2(way * size * (.1f + .32f * t + .1f * i), .015f + .13f * i), b = a + new Vector2(way * reach * (1f - .25f * i), .05f * i);
                    Rimmed(r, a, b, .07f * way * (1 + i), .026f * size * (1f - .5f * u), .3f, Faded(Ink, fade), Faded(i == 0 ? Gold : Silver, fade));
                }
            });
        }
    }
}
