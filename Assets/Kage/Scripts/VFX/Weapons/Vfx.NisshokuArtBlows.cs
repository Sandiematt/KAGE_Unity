using UnityEngine;

namespace Kage
{
    /// <summary>
    /// What the blows of Total Eclipse leave (<see cref="TotalEclipseArt"/>): the round that breaks open on the foe and throws splinters of every colour up towards the sky, two crescents that skate out
    /// over the deck, the notches the rings shut in, and totality itself.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>A blow meets the foe, <paramref name="way"/> in the world. <paramref name="moon"/>: null for both crescents.</summary>
        internal void NisshokuArtMeet(NisshokuArtCast c, Vector2 at, Vector2 way, bool? moon, float power)
        {
            if (c == null) return;
            Vector2 p = NisshokuArtPen.In(at, c.face), d = NisshokuArtPen.In(way, c.face).normalized;
            float lean = KMath.Ang(d), seed = Random.value * 10f, hue = Random.value;
            NisshokuArtShot(c, "Total Eclipse, blow", NisshokuArtFront + 1, false, 34f, (pen, frame, left) =>
            {
                float u = frame / 17f;
                if (u < 1f)
                {
                    float open = NisshokuArtOut(u * 2.6f), gone = KMath.Smooth01((u - .35f) / .65f), fade = (1f - KMath.Smooth01((u - .8f) / .2f)) * left;
                    float radius = power * (.3f + .24f * open), half = Mathf.Lerp(106f, 30f, gone), deep = power * .15f * (1f - .6f * gone) * left, apart = power * .2f * open, turn = 34f * u;
                    bool silver = moon ?? true;
                    Half(p + d * apart, lean + turn, half, deep, silver);
                    Half(p - d * apart, lean + turn + 180f, moon == null ? half : half * .5f, moon == null ? deep : deep * .45f, !silver);

                    void Half(Vector2 c_, float mid, float half_, float deep_, bool silver_)
                    {
                        if (silver_) pen.Moon(c_, radius, mid - half_, mid + half_, deep_, fade);
                        else pen.Sun(c_, radius, mid - half_, mid + half_, deep_, deep_ * .9f, fade);
                    }
                }
                NisshokuArtSplinters(pen, p, 11, 3.4f * power, .62f, frame, hue, seed, left);
            });
            NisshokuArtShot(c, "Total Eclipse, blow, light", NisshokuArtGlow, true, 8f, (pen, frame, left) =>
            {
                float a = (1f - frame / 8f) * left;
                pen.Glint(p, d, power * (.5f + .55f * NisshokuArtOut(frame / 4f)) * left, (moon == true ? NisshokuArtPen.Pale : NisshokuArtPen.Hot).WithA(a * a * NisshokuArtPen.Light));
            });
        }

        /// <summary>Splinters of every colour, thrown out and most of them up. They hang, turn and go out one after another.</summary>
        static void NisshokuArtSplinters(in NisshokuArtPen pen, Vector2 from, int count, float speed, float seconds, float frame, float hue, float seed, float left)
        {
            float t = frame / 60f;
            for (int i = 0; i < count; i++)
            {
                float u = t / (seconds * (.55f + .45f * Hash(i, seed)));
                if (u >= 1f) continue;
                Vector2 d = KMath.Dir(90f + 250f * (Hash(i + 20, seed) - .5f));
                Vector2 p = from + d * (speed * (.5f + .6f * Hash(i + 40, seed)) * (1f - Mathf.Exp(-6f * t)) / 6f) + new Vector2(0f, .55f * t - .9f * t * t);
                pen.Fleck(p, (.028f + .03f * Hash(i + 60, seed)) * (1f - u * u) * left, t * 11f + i, NisshokuArtPen.Prism(hue + i / (float)count, 1f));
            }
        }

        /// <summary>Somebody meets the deck at world <paramref name="x"/>: a crescent skates out over it to each side, silver to the left and gold to the right, as the sky has them.</summary>
        internal void NisshokuArtDeck(NisshokuArtCast c, float x, float power) => NisshokuArtSkate(c, x, .55f + .85f * power, .36f * power, 20f);

        void NisshokuArtSkate(NisshokuArtCast c, float x, float reach, float high, float frames)
        {
            if (c == null) return;
            float mid = NisshokuArtPen.In(new Vector2(x, 0f), c.face).x;
            NisshokuArtShot(c, "Total Eclipse, deck", NisshokuArtFront - 1, false, frames, (pen, frame, left) =>
            {
                float u = frame / frames, run = KMath.Apply(Ease.OutCubic, u), fade = (1f - KMath.Smooth01((u - .7f) / .3f)) * left, size = high * Mathf.Min(1f, .45f + u * 4f) * (1f - .55f * u * u);
                for (int side = -1; side <= 1; side += 2)
                {
                    // it stands on the deck on its lower horn and leans the way it goes
                    Vector2 at = new(mid + side * Mathf.Lerp(.12f, reach, run), c.deck + .02f);
                    float from = side > 0 ? 128f : 52f, to = side > 0 ? 2f : 178f, deep = size * .42f * (1f - .5f * u) * left;
                    if (side * c.face < 0f) pen.Moon(at, size, from, to, deep, fade);
                    else pen.Sun(at, size, from, to, deep, deep * .7f, fade);
                    // and the scratch it leaves
                    Vector2 back = new(mid + side * Mathf.Lerp(.05f, reach, run * run), c.deck + .03f);
                    pen.Tri(back, at + new Vector2(0f, .035f * (1f - u)), at + new Vector2(0f, .006f), (side * c.face < 0f ? NisshokuArtPen.Silver : NisshokuArtPen.Gold).WithA(.8f * fade));
                }
            });
        }

        /// <summary>The rings shut by one notch: a hard light where their horns meet, over the foe and under it, and a hair of the rainbow round both.</summary>
        internal void NisshokuArtClick(NisshokuArtCast c, Vector2 at, int notch)
        {
            if (c == null) return;
            Vector2 p = NisshokuArtPen.In(at, c.face);
            float hue = .15f + .3f * notch, size = .26f + .12f * notch;
            NisshokuArtShot(c, "Total Eclipse, notch", _nisshokuArtBehind - 1, false, 13f, (pen, frame, left) =>
            {
                float u = frame / 13f, a = (1f - u) * left;
                pen.Hoop(p, 1.02f + .1f * NisshokuArtOut(u), .006f + .006f * (1f - u), Color.white.WithA(a), hue);
            });
            NisshokuArtShot(c, "Total Eclipse, notch, light", NisshokuArtGlow, true, 9f, (pen, frame, left) =>
            {
                float u = frame / 9f, a = (1f - u) * left * NisshokuArtPen.Light;
                for (int end = -1; end <= 1; end += 2) pen.Glint(p + new Vector2(0f, 1.02f * end), Vector2.up, size * (1f - .5f * u), NisshokuArtPen.Pale.WithA(a));
            });
        }

        // =====================================================================================
        //  TOTALITY
        // =====================================================================================
        /// <summary>
        /// Silver and gold are home within five frames, and where they were stands one black disc, behind the two fighters, with a corona as thin as a hair in every colour and one bead of light on
        /// it. It stands for half a second. Then it parts along the seam into two thin crescents, and they are gone.
        /// </summary>
        internal void NisshokuArtTotality(NisshokuArtCast c, Vector2 at)
        {
            if (c == null) return;
            const float Whole = 56f, Home = 5f, Stands = 32f, R = 1.3f;
            Vector2 p = NisshokuArtPen.In(at, c.face);
            float hue = Random.value, seed = Random.value * 10f, left_ = c.face > 0f ? 180f : 0f;
            NisshokuArtShot(c, "Total Eclipse, disc", _nisshokuArtBehind + 1, false, Whole, (pen, frame, left) =>
            {
                float home = Mathf.Clamp01(frame / Home), gone = KMath.Smooth01((frame - Stands) / (Whole - Stands)), fade = (1f - KMath.Smooth01((gone - .7f) / .3f)) * left;
                float radius = R * Mathf.LerpUnclamped(.78f, 1f, KMath.Apply(Ease.OutBack, Mathf.Clamp01((frame + 1f) / 7f))) * left;
                if (gone <= 0f)
                {
                    pen.Hoop(p, radius + .03f, .03f, NisshokuArtPen.Ink.WithA(left));
                    pen.Hoop(p, radius + .012f, .0105f, Color.white.WithA(left), hue + frame * .006f);
                    pen.Disc(p, radius, NisshokuArtPen.Ink.WithA(left));
                    if (home < 1f)
                    {
                        float ring = radius + .5f * (1f - home), half = Mathf.Lerp(78f, 92f, home), deep = .24f * (1f - .8f * home);
                        pen.Moon(p, ring, left_ - half, left_ + half, deep, left);
                        pen.Sun(p, ring, left_ + 180f - half, left_ + 180f + half, deep, .16f * (1f - home), left);
                    }
                }
                else
                {
                    // it parts where it shut
                    float apart = .55f * gone, half = Mathf.Lerp(90f, 46f, gone), deep = Mathf.Lerp(radius, .03f, Mathf.Pow(gone, .35f));
                    Vector2 off = new(left_ > 90f ? -apart : apart, 0f);
                    pen.Sickle(p + off, radius, left_ - half, left_ + half, deep, NisshokuArtPen.Ink.WithA(fade));
                    pen.Sickle(p + off, radius + .01f, left_ - half, left_ + half, .03f, NisshokuArtPen.Silver.WithA(fade));
                    pen.Sickle(p - off, radius, left_ + 180f - half, left_ + 180f + half, deep, NisshokuArtPen.Ink.WithA(fade));
                    pen.Sickle(p - off, radius + .01f, left_ + 180f - half, left_ + 180f + half, .03f, NisshokuArtPen.Gold.WithA(fade));
                }
            });
            NisshokuArtShot(c, "Total Eclipse, splinters", NisshokuArtFront + 2, false, 58f, (pen, frame, left) => NisshokuArtSplinters(pen, p, 26, 8.5f, .95f, frame, hue, seed, left));
            NisshokuArtShot(c, "Total Eclipse, disc, light", _nisshokuArtBehind + 2, true, Stands + 6f, (pen, frame, left) =>
            {
                float k = left * NisshokuArtPen.Light, flash = Mathf.Max(0f, 1f - frame / 8f), stands = 1f - KMath.Smooth01((frame - Stands + 6f) / 12f);
                pen.Hoop(p, R + .012f, .008f + .02f * flash, NisshokuArtPen.Pale.WithA((.3f + .6f * flash) * stands * k));
                // the last of the sun in a valley of the moon
                Vector2 bead = p + KMath.Dir(62f - .35f * frame) * (R + .012f);
                pen.Glint(bead, (bead - p).normalized, (.2f + .5f * NisshokuArtOut((frame - 2f) / 8f)) * stands, NisshokuArtPen.Pale.WithA(.95f * stands * k));
            });
            NisshokuArtSkate(c, at.x, TotalEclipseArt.WaveReach, .62f, 30f);
        }
    }
}
