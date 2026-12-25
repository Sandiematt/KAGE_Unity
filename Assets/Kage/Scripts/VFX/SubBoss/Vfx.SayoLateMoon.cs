using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The two great moments of Sayo's fight (docs/act2-sprite-moves/sayo.md). The scene stays as it is through both; only a cut that lands changes it, for half a second.
    /// <para><b>Late Moon.</b> She sheathes, everything stops, one click, and a count later she is on the far side of him. Three thin lines hang in the air she came through. At each click of her thumb two
    /// lights set out from the ends of the next line, and where they meet it opens. Where the last one lands on him, the greatest moon of the fight falls in two.</para>
    /// <para><b>Second Hand.</b> She draws straight up. The moon she cuts is no wider than her shoulders and stands on the point of the sword; its halves sink to her hands, one crescent for each. The scabbard turns
    /// over in gold leaf, and the first tap rings out both ways. It hits nobody, so all of it stays on her.</para>
    /// </summary>
    public partial class Vfx
    {
        // =========================================================================================== Late Moon

        /// <summary>She puts the sword away: the light runs down what is left of the blade into the scabbard, and a star stands on its mouth as the guard meets it. The stage stays as it is.</summary>
        void SayoSheathes(SayoMoment now, float from)
        {
            var f = now.f;
            float until = SayoBeatOf(now.m, SayoAbilities.Still, from + 26f), shutAt = -1f;
            Track("SayoSheathes", MeshKit.Alpha, Order + 40, 1.4f, (rib, u) =>
            {
                if (!now.On || now.T >= until + 8f || shutAt >= 0f && now.T >= shutAt + 9f) return false;
                if (SayoAnchors.BladeOut(f))
                {
                    float q = Mathf.Clamp01((now.T - from) / Mathf.Max(1f, until - from));
                    Vector2 a = SayoAnchors.Blade(f, .1f), b = SayoAnchors.Blade(f, 1f), at = Vector2.Lerp(b, a, KMath.Apply(Ease.InOutQuad, q));
                    InkSliver(rib, at, Vector2.Lerp(at, a, .5f), .011f, SayoSilver, .01f, .2f);
                    return true;
                }
                if (shutAt < 0f) shutAt = now.T;
                float size = .3f * Mathf.Sin(Mathf.Clamp01((now.T - shutAt + 1f) / 9f) * Mathf.PI);
                Vector2 mouth = SayoAnchors.Mouth(f);
                SilverStar(rib, mouth, size, 8f, SayoInk, .012f);
                SilverStar(rib, mouth, size, 8f, SayoSilver);
                return true;
            });
        }

        /// <summary>The last line has landed on him. The greatest moon of the fight stands behind him, cut along the line, falls in two and is gone in a third of a second, over two black frames.</summary>
        void SayoGreatMoon(Vector2 p, float face)
        {
            SayoMoonFalls("SayoGreatMoon", p + Vector2.up * .75f, 1.95f, face, face * 5f, SayoSilver, .3f, .08f, .3f);
            GameFeel.ImpactFrame(SayoInk, 2f / 60f);
        }

        /// <summary>The draw that crosses the stage: a white line along the way she takes, there at once and gone in a fifth of a second.</summary>
        void SayoCrossing(SayoMoment now)
        {
            Vector2 a = SayoAnchors.Mouth(now.f), b = a + new Vector2(now.Face * (SayoAbilities.Crossing + .5f), .12f);
            a -= new Vector2(now.Face * .5f, .02f);
            Dyn("SayoCrossing", MeshKit.Alpha, Order + 42, .24f, false, (rib, u) =>
            {
                float tail = Ramp(.25f, 1f, u), half = .045f * (1f - Ramp(0f, .45f, u)) + .008f * (1f - u);
                Vector2 from = Vector2.Lerp(a, b, tail * .9f);
                InkSliver(rib, from, b, half, SayoSilver, .016f, .6f);
                Sliver(rib, Vector2.Lerp(from, b, .15f), b, half * .35f, SayoEdgeDeep, 0f, .6f, -half * .6f);
            });
            Dyn("SayoCrossingCore", AddHDR(2.4f), Order + 43, .07f, false, (rib, u) => Sliver(rib, a, b, .03f * (1f - u), Color.white, 0f, .6f));
            GameFeel.Shake(.1f);
        }

        // =========================================================================================== Late Moon: the lines

        /// <summary>The two ends of a line in its box on the deck: the first comes down over him, the second lies across his shins, the last runs along the whole way she came.</summary>
        static void SayoLineEnds(Vector2 ground, Vector2 size, float face, out Vector2 a, out Vector2 b)
        {
            float half = size.x * .5f;
            if (size.x > 2.5f) { a = ground + new Vector2(-face * half * 1.06f, .98f); b = ground + new Vector2(face * half * 1.06f, 1.34f); }
            else if (size.y < 1f) { a = ground + new Vector2(-face * half * 1.12f, .3f); b = ground + new Vector2(face * half * 1.12f, .4f); }
            else { a = ground + new Vector2(-face * half * .92f, size.y); b = ground + new Vector2(face * half * .92f, .22f); }
        }

        /// <summary>
        /// One line hangs, from the moment she has crossed until it falls (<paramref name="seconds"/> of fight time). It is thin and still, and a bracket on the deck under it is as wide as what it will strike. In its last
        /// <see cref="SayoMoves.Count"/> frames, from her click, the line swells, its underside turns pink and two lights run from its ends towards each other. They meet as it falls. All three can be guarded, so
        /// nothing in them is red. It counts by the ticks of the hazard it warns of, not by the effect clock: a perfect dodge slows the hazard and not the effects, and a line that hurts has to be seen until it
        /// falls. It is gone with its hazard: struck, or because she was knocked out of the move.
        /// </summary>
        void SayoLineHangs(Fighter f, Transform follow, Vector2 ground, Vector2 size, float seconds)
        {
            if (f == null || f.move == null || follow == null || seconds <= 0f) return;
            SayoAbilities.PlainLines = false;                       // the strip that stood in for these
            var line = follow.GetComponent<Hazard>();
            // The ribbon's own life is only a limit, long enough for a world slowed again and again.
            float face = f.facing >= 0f ? 1f : -1f, count = Mathf.Min(seconds, SayoMoves.Count / 60f / Mathf.Max(.1f, f.PlaybackRate)), life = seconds * 3f + 1f;
            SayoLineEnds(ground, size, face, out var a, out var b);
            // Seconds until it falls, or -1 once it has struck or been taken away.
            float Left(float t) => follow == null ? -1f : line == null ? seconds - t : line.Phase != HazardPhase.Telegraph ? -1f : Mathf.Max(0f, (line.TelegraphFrames - line.Age) / 60f);
            Track("SayoLine", MeshKit.Alpha, Order + 30, life, (rib, u) =>
            {
                float t = u * life, falls = Left(t);
                if (falls < 0f) return false;
                float drawn = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(t / .1f + .2f)), left = Mathf.Clamp01(falls / count), near = 1f - left;
                float half = Mathf.Lerp(.015f, .028f, near);
                Vector2 end = Vector2.Lerp(a, b, drawn);
                InkSliver(rib, a, end, half, SayoSilver, .024f);
                if (left < 1f)
                {
                    Vector2 n = new Vector2(-(b - a).y, (b - a).x).normalized * (face > 0f ? 1f : -1f);
                    Sliver(rib, a - n * half * .5f, b - n * half * .5f, half * .55f * Mathf.Min(1f, near * 3f), SayoEdgeDeep);
                    float star = .22f + .14f * near;
                    for (int side = 0; side < 2; side++)
                    {
                        Vector2 p = side == 0 ? Vector2.Lerp(a, b, .5f * near) : Vector2.Lerp(b, a, .5f * near);
                        SilverStar(rib, p, star, 10f, SayoInk, .013f);
                        SilverStar(rib, p, star, 10f, SayoSilver);
                    }
                }
                return true;
            });
            Track("SayoLineMark", MeshKit.Alpha, Order - 16, life, (rib, u) =>
            {
                float t = u * life, falls = Left(t);
                if (falls < 0f) return false;
                float open = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(t / .14f)), left = Mathf.Clamp01(falls / count), half = size.x * .5f * open;
                Vector2 p = ground + Vector2.up * .03f;
                // the bracket fills from its ends as the lights run
                InkSliver(rib, p - new Vector2(half, 0f), p + new Vector2(half, 0f), .016f, SayoMoonFace, .012f);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2 at = p + new Vector2(side * half, 0f);
                    InkSliver(rib, at, at + Vector2.up * .3f, .02f, SayoSilver, .012f, .2f);
                    if (left < 1f) InkSliver(rib, at, at - new Vector2(side * half * (1f - left), 0f), .03f, SayoSilver, .012f, .3f);
                }
                return true;
            });
        }

        /// <summary>
        /// A line falls: it opens behind him on the frame it strikes, night between a silver lip and a pink one, slips and closes. The last is the widest cut in the fight. Where it lands on him, the great moon falls in two
        /// behind it (<see cref="SayoGreatMoon"/>).
        /// </summary>
        void SayoLineFalls(Fighter f, Vector2 ground, Vector2 size)
        {
            float face = f == null || f.facing >= 0f ? 1f : -1f;
            bool last = size.x > 2.5f;
            SayoLineEnds(ground, size, face, out var a, out var b);
            Vector2 d = (b - a).normalized;
            a -= d * (last ? .5f : .25f);
            b += d * (last ? .5f : .25f);
            float half = last ? .25f : size.y < 1f ? .1f : .15f, slip = last ? .16f : .08f, life = last ? .3f : .2f;
            float Opened(float t) => KMath.Apply(Ease.OutBack, Mathf.Clamp01(.35f + t / .06f)) * (1f - .25f * Ramp(.08f, .2f, t));
            Dyn("SayoLineFalls", MeshKit.Alpha, SayoUnder(f), life, false, (rib, u) => LateCut(rib, a, b, 1f, Opened(u * life), Ramp(.35f, 1f, u), half, slip, false, SayoEdgeDeep));
            Dyn("SayoLineFlash", AddHDR(2.4f), SayoUnder(f) + 1, .06f, true, (rib, u) => Sliver(rib, a, b, half * .35f * (1f - u), Color.white));
            Vector2 mid = (a + b) * .5f;
            int bits = last ? 9 : 4;
            for (int i = 0; i < bits; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, (i + .5f) / bits);
                Spark(p, new Vector2(d.y, -d.x) * Random.Range(-4f, 4f) + d * Random.Range(-2f, 2f), i % 2 == 0 ? SayoSilver : SayoEdge, .022f, Random.Range(.14f, .28f));
            }
            SayoShavings(mid, new Vector2(0f, 1.6f), last ? 8 : 4, ground.y);
            GameFeel.Shake(last ? .3f : .12f);
        }

        // =========================================================================================== Second Hand: the phase change

        /// <summary>The frame a move first plays one of its beats on.</summary>
        static float SayoBeatOf(MoveDef m, string beat, float otherwise)
        {
            string id = SayoAbilities.CueFor(m.id, beat);
            foreach (var cue in m.cues)
                if (cue.cue == id) return cue.frame;
            return otherwise;
        }

        /// <summary>
        /// The sword goes straight up, and all of it stays on her, for this cut hits nobody. The blade leaves the widest flash she has, from the scabbard to over her head, and it opens late with night in it. Behind her
        /// raised hands stands a moon no wider than her shoulders, already cut. It falls in two, and each half sinks to one of her hands as a crescent and goes out there with a star: one for the sword, one for the
        /// scabbard she is about to draw.
        /// </summary>
        void SayoMoonCut(SayoMoment now)
        {
            const float R = .44f, Whole = 5f, Parted = 11f, Home = 30f;     // the moon's radius, and frames of the move after the cut
            var f = now.f;
            float from = now.T, face = now.Face, deck = SayoDeck(f), life = (now.m.total + 6) / 60f * 1.5f;
            var cut = new SayoCut(f.facing);
            var style = new SayoCut.Style { bow = .13f, length = 3.4f, flash = .15f, open = .06f, life = .2f, lit = SayoSilver, back = SayoEdgeDeep };
            cut.Begin(SayoAnchors.Mouth(f), SayoAnchors.Blade(f, 1f), SayoClock - 2f / 60f);
            SayoPaint(cut, style, f);
            bool rising = true;
            Vector2 Hangs() => SayoAnchors.Blade(f, .8f) + Vector2.down * .32f;     // behind her raised hands, clear of the picture's edge
            Vector2 point = Hangs();
            void Halves(Ribbon rib, float t, bool falling)
            {
                Vector2 axis = KMath.Dir(90f - face * 6f), side = new Vector2(axis.y, -axis.x);
                float parting = KMath.Apply(Ease.OutCubic, Mathf.Clamp01((t - Whole) / (Parted - Whole))), down = KMath.Apply(Ease.InOutCubic, Mathf.Clamp01((t - Parted) / (Home - Parted)));
                for (int i = -1; i <= 1; i += 2)
                {
                    Vector2 hand = i * face > 0f ? SayoAnchors.HandL(f) : SayoAnchors.HandR(f), start = point + side * (i * .16f * parting);
                    Vector2 at = falling ? Vector2.Lerp(start, hand, down) + side * (i * .34f * Mathf.Sin(down * Mathf.PI)) : start;
                    float turned = falling ? i * -70f * down : 0f;
                    MoonCrescent(rib, at, R * (1f - .5f * down), KMath.Rot(axis, turned), KMath.Rot(side * i, turned), face, .5f * parting + .36f * down, SayoSilver);
                }
            }
            // Whole and parting it stands behind the blade that cuts it, then its halves come down in front of her.
            Track("SayoSecondMoon", MeshKit.Alpha, BehindBoth(f, 6), life, (rib, u) =>
            {
                if (!now.On) return false;
                float t = now.T - from;
                Vector2 tip = SayoAnchors.Blade(f, 1f);
                if (rising) rising = t < 9f && tip.y > cut.Tip.y - .02f && cut.Add(SayoAnchors.Blade(f, 0f), tip, SayoClock);      // as long as it climbs
                if (t >= Parted) return false;
                point = Hangs();
                Halves(rib, t, false);
                return true;
            });
            Track("SayoCrescentsHome", MeshKit.Alpha, Order + 38, life, (rib, u) =>
            {
                float t = now.T - from;
                if (!now.On || t >= Home + 10f) return false;
                if (t < Parted) return true;
                if (t < Home) { Halves(rib, t, true); return true; }
                float size = .34f * Mathf.Sin(Mathf.Clamp01((t - Home + 1f) / 10f) * Mathf.PI);
                for (int i = 0; i < 2; i++)
                {
                    Vector2 hand = i == 0 ? SayoAnchors.HandR(f) : SayoAnchors.HandL(f);
                    SilverStar(rib, hand, size, 8f, SayoInk, .013f);
                    SilverStar(rib, hand, size, 8f, SayoSilver);
                }
                return true;
            });
            SayoShavings(point, new Vector2(0f, 2.6f), 8, deck);
            for (int i = 0; i < 10; i++) Spark(point, KMath.Dir(90f + Random.Range(-70f, 70f)) * Random.Range(2f, 5.5f), i % 3 == 0 ? SayoEdge : SayoSilver, .024f, Random.Range(.2f, .36f));
            GameFeel.Shake(.12f);
        }

        /// <summary>Her left hand takes the scabbard from the sash and turns it over once: its capped end leaves a line of gold leaf.</summary>
        void SayoScabbardTurns(SayoMoment now, float from)
        {
            var f = now.f;
            float until = SayoBeatOf(now.m, SayoAbilities.Tap, from + 14f);
            var turn = new SayoCut(f.facing);
            var style = new SayoCut.Style { length = 3.4f, flash = .05f, open = 0f, life = .16f, lit = SayoBandGold, back = SayoLacquer };
            bool over = false;
            Track("SayoScabbardTurns", MeshKit.Alpha, Order + 22, 1f, (rib, u) =>
            {
                if (!now.On) return false;
                over |= now.T >= until;
                if (!over && SayoAnchors.Scabbard(f, 0f, out var hand) && SayoAnchors.Scabbard(f, 1f, out var end)) over = !turn.Add(hand, end, SayoClock);
                turn.Draw(rib, SayoClock, style, f != null ? f.Pos.y : 0f, SayoCut.Pass.Flash);
                return !over || turn.Count > 0 && !turn.Gone(SayoClock, style.life);
            });
        }

        /// <summary>The first tap of the second hand: crescents ring out from her to the left and to the right, silver for the sword and gold for the scabbard, two each way.</summary>
        void SayoTwoCrescents(SayoMoment now, float from)
        {
            var f = now.f;
            Vector2 c = SayoAnchors.Chest(f);
            Track("SayoTwoCrescents", MeshKit.Alpha, Order + 38, .42f, (rib, u) =>
            {
                if (!now.On) return false;
                for (int i = 0; i < 2; i++)
                {
                    float q = Mathf.Clamp01((u - .16f * i) / (1f - .16f * i));
                    if (q <= 0f || q >= 1f) continue;
                    float r = Mathf.Lerp(.16f, .5f, KMath.Apply(Ease.OutCubic, q)), wide = .075f * (1f - q * q), span = 58f - 26f * q;
                    for (int side = 0; side < 2; side++)
                    {
                        Lune(rib, c, r, 180f * side, span, wide, SayoInk, .013f);
                        Lune(rib, c, r, 180f * side, span, wide, side == 0 == (now.Face > 0f) ? SayoSilver : SayoBandGold);
                    }
                }
                return true;
            });
            GameFeel.Shake(.04f);
        }
    }
}
