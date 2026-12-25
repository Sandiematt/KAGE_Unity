using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Sayo's kasumi, her stillness and the line that comes late. Her mask is the kasumi mask, and kasumi on a painted screen is not weather: it is flat bands that lie one over the other. Hers are hairlines, only ever
    /// seen cut, where a blow of hers has landed. No ripple, no droplet, no puff of mist: those are Hisame's.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>The indigo of her riding coat, lifted so a band reads on the dark Echoes stage.</summary>
        public static readonly Color SayoBandBody = KMath.Hex("#4A4570").WithA(.58f);
        /// <summary>Her rose-gold trim at mid value: the gold-leaf edge of a painted-screen cloud.</summary>
        public static readonly Color SayoBandGold = KMath.Hex("#C98E6E");

        // =========================================================================================== stillness

        /// <summary>
        /// Everything stops, and the scene with it: nothing is laid over the stage while she waits. What shows it is small and close to her. For the counter it is the lunes in front of the scabbard; for
        /// every other hold, three hairlines that hang still round her hands until the sword leaves.
        /// </summary>
        void SayoStill(SayoMoment now)
        {
            if (now.m.id == SayoAbilities.Counter) { SayoCounterStance(now); return; }
            float from = now.T, until = SayoBeatOf(now.m, SayoAbilities.Draw, from + 30f);
            var f = now.f;
            Track("SayoHush", MeshKit.Alpha, Order + 36, (now.m.total + 6) / 60f * 1.5f, (rib, u) =>
            {
                if (!now.On || now.T >= until + 3f) return false;
                float k = KMath.Apply(Ease.OutCubic, Mathf.Clamp01((now.T - from + 1f) / 8f)), cut = Mathf.Clamp01((now.T - until) / 3f);
                Vector2 p = SayoAnchors.HandR(f);
                for (int i = 0; i < 3; i++)
                {
                    float half = (.2f - .04f * i) * k, y = i == 0 ? .19f : i == 1 ? -.17f : .33f, x = -now.Face * (i == 1 ? .1f : -.04f + .5f * (1f - k));
                    Vector2 c = p + new Vector2(x, y);
                    // the draw goes through them: each parts in the middle and closes
                    float gap = .12f * cut, thin = .016f * k * (1f - cut);
                    InkSliver(rib, c + new Vector2(-half - gap, 0f), c + new Vector2(-gap, 0f), thin, SayoSilverShade, .01f, .6f);
                    InkSliver(rib, c + new Vector2(gap, 0f), c + new Vector2(half + gap, 0f), thin, SayoSilver, .01f, .4f);
                }
                return true;
            });
        }

        // =========================================================================================== the counter

        /// <summary>
        /// Counter Stance, while it is live (<see cref="MoveDef.counterFrom"/> to <see cref="MoveDef.counterTo"/>): in front of the scabbard she offers stand three lunes, one inside the other, open towards him.
        /// Strike at them and she has you. They go out one at a time, the outer one first, as the window runs down, so what is left of it can be seen. A blow she catches draws all three into the scabbard with a
        /// flash. If nobody comes, the last one closes and she is open.
        /// </summary>
        void SayoCounterStance(SayoMoment now)
        {
            var f = now.f;
            float from = now.m.counterFrom, to = now.m.counterTo;
            if (from < 0f || to <= from) return;
            float face = now.Face, life = (now.m.total + 6f) / 60f * 1.6f + .4f, over = -1f;
            bool caught = false;
            Vector2 centre = default;
            Track("SayoCounterStance", MeshKit.Alpha, Order + 38, life, (rib, u) =>
            {
                float t = u * life;
                if (over < 0f)
                {
                    if (now.On && now.T < to)
                    {
                        centre = SayoAnchors.Chest(f) + new Vector2(face * .22f, -.05f);
                        float gone = Mathf.Clamp01((now.T - from) / (to - from)) * 3f, k = KMath.Apply(Ease.OutBack, Mathf.Clamp01((now.T - from + 3f) / 7f));
                        SayoCounterLunes(rib, centre, face, k, gone, 0f);
                        return true;
                    }
                    over = t;
                    caught = f != null && f.state == FState.Attack && f.move != null && f.move == now.m.counterAnswer;
                    if (caught) SayoCaught(centre + new Vector2(face * .5f, .05f), face);
                }
                float q = (t - over) / .12f;
                if (caught && q < 1f) SayoCounterLunes(rib, centre, face, 1f, 0f, KMath.Apply(Ease.InQuad, q));
                return caught && q < 1f;
            });
        }

        static void SayoCounterLunes(Ribbon rib, Vector2 c, float face, float k, float gone, float drawn)
        {
            float ang = face > 0f ? 4f : 176f;
            for (int i = 0; i < 3; i++)
            {
                // the outer lune goes first
                float left = 1f - Ramp(2 - i + .35f, 3 - i, gone), r = Mathf.Lerp((.4f + .13f * i) * k, .1f, drawn), span = (58f - 5f * i) * left, wide = (.05f - .007f * i) * left * (1f - .5f * drawn);
                Lune(rib, c, r, ang, span, wide, SayoInk, .013f);
                Lune(rib, c, r, ang, span, wide, i == 1 ? SayoEdgeDeep : SayoSilver);
            }
        }

        /// <summary>She has turned his blow aside: a star where the lunes meet, white at the heart, and sparks thrown back at him.</summary>
        void SayoCaught(Vector2 p, float face)
        {
            Dyn("SayoCaught", MeshKit.Alpha, Order + 57, .2f, true, (rib, u) =>
            {
                float go = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(.3f + u * 2f)), thin = 1f - u * u;
                SilverStar(rib, p, .62f * go * thin, 10f, SayoInk, .018f);
                SilverStar(rib, p, .62f * go * thin, 10f, SayoSilver);
            });
            Dyn("SayoCaughtCore", AddHDR(2.6f), Order + 58, .07f, true, (rib, u) => SilverStar(rib, p, .46f, 10f, Color.white));
            for (int i = 0; i < 8; i++) Spark(p, new Vector2(face * Random.Range(1.5f, 6f), Random.Range(-1.5f, 3f)), i % 3 == 0 ? SayoEdge : SayoSilver, .022f, Random.Range(.16f, .3f));
            GameFeel.Kick(new Vector2(face, .2f), .05f);
        }

        // =========================================================================================== the late line

        /// <summary>
        /// "Quiet, now." A frame after blow <paramref name="w"/> has passed, one long hairline <paramref name="length"/> metres long is drawn along the cut, through the place the blade was. The air opens along
        /// it, night between a silver lip and a pink one, slips and closes from its ends, all behind the two of them and within ten frames. It is the cut arriving after the fact, and it hurts nobody.
        /// A follow-up that takes the move on contact doesn't stop it; a move cut short before the blow draws nothing.
        /// </summary>
        void SayoLateLine(SayoMoment now, HitWindow w, float length)
        {
            var f = now.f;
            float rise = SayoRise(w) * .8f;
            Vector2 d = KMath.Dir(now.Face > 0f ? rise : 180f - rise), mid = SayoAnchors.Blade(f, .75f);
            SayoLateStroke("SayoLateLine", mid - d * (length * .4f), mid + d * (length * .6f), 1f / 60f, .04f, .07f, SayoEdgeDeep, SayoUnder(f));
        }

        /// <summary>
        /// One late cut from <paramref name="a"/> to <paramref name="b"/>: nothing for <paramref name="wait"/> seconds of fight time, a hairline that runs out in two frames, and then it opens
        /// <paramref name="half"/> metres to each side, slips by <paramref name="slip"/> and closes. A hit-stop holds it wherever it is.
        /// </summary>
        void SayoLateStroke(string name, Vector2 a, Vector2 b, float wait, float half, float slip, Color inner, int order)
        {
            const float Out = .03f, Open = .035f, Shut = .085f;
            float life = wait + Out + Open + Shut;
            float Drawn(float t) => KMath.Apply(Ease.OutExpo, Mathf.Clamp01((t - wait) / Out + .15f));
            float Opened(float t) => KMath.Apply(Ease.OutBack, Mathf.Clamp01((t - wait - Out) / Open));
            float Closed(float t) => Ramp(life - Shut, life, t);
            Dyn(name, MeshKit.Alpha, order, life, false, (rib, u) =>
            {
                float t = u * life;
                if (t < wait) return;
                LateCut(rib, a, b, Drawn(t), Opened(t), Closed(t), half, slip, false, inner);
                float end = Mathf.Sin(Mathf.Clamp01((t - wait) / (life - wait)) * Mathf.PI) * .11f;
                if (Drawn(t) > .95f && Closed(t) < .4f) { SilverStar(rib, a, end, 0f, SayoSilver); SilverStar(rib, b, end, 0f, SayoSilver); }
            });
            Dyn(name + "Core", AddHDR(2.2f), order + 1, wait + Out + Open * .5f, false, (rib, u) =>
            {
                float t = u * (wait + Out + Open * .5f);
                if (t >= wait) LateCut(rib, a, b, Drawn(t), Opened(t), 0f, half, slip, true, inner);
            });
        }

        // =========================================================================================== the deck

        /// <summary>A cut that comes down reaches the deck: a hairline runs along it from <paramref name="at"/> both ways, longer ahead, and a moment later the deck opens by a finger's breadth.</summary>
        internal void SayoDeckLine(Vector2 at, float facing, float length, bool red)
        {
            float face = facing >= 0f ? 1f : -1f;
            Vector2 p = at + Vector2.up * .035f;
            SayoLateStroke("SayoDeckLine", p - new Vector2(face * length * .35f, 0f), p + new Vector2(face * length * .65f, 0f), .02f, .028f, .05f, red ? UnguardableRed : SayoEdgeDeep, SayoBehind + 6);
            SayoShavings(at + new Vector2(face * .1f, .05f), new Vector2(face * .8f, 2.4f), 4, at.y);
        }

        /// <summary>
        /// A low cut has gone through his shins, and through the mist round them: three hairlines of kasumi lie there, one over the other, parted where the blade went, and their halves slide off to both sides.
        /// Lines and no body: a band with a body lies at his feet like a log.
        /// </summary>
        void SayoDeckBand(Vector2 c, float face)
        {
            Dyn("SayoDeckBand", MeshKit.Alpha, SayoBehind + 6, .18f, false, (rib, u) =>
            {
                float open = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(.3f + u * 3f)), thin = .013f * open * (1f - Ramp(.35f, 1f, u)), gap = .4f * KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u * 1.3f));
                for (int i = 0; i < 3; i++)
                {
                    float half = (.62f - .14f * i) * open;
                    Vector2 mid = c + new Vector2(face * (.1f - .16f * i), -.07f + .12f * i);
                    Color line = i == 0 ? SayoBandGold : i == 1 ? SayoSilver : SayoSilverShade;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector2 from = mid + new Vector2(side * gap * (.5f + .2f * i), 0f);
                        InkSliver(rib, from, from + new Vector2(side * half, 0f), thin, line, .008f, .3f);
                    }
                }
            });
        }
    }
}
