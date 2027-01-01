using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The effects of Storm Sovereign (<see cref="StormSovereignArt"/>, docs/weapon-moves/ryujin.md), in the trident's own shapes: three points and the two gaps between them. Until the catch there
    /// are only the three dry lanes of a swing. From the catch on the gaps are full of lightning, a great fork stands out of the drawn one, rain falls, and the dragon's head looks out of the storm
    /// (Vfx.RyujinArtDragon.cs); at the end three pillars come down with the same two gaps between them. The shapes are in Vfx.RyujinArtShapes.cs, and behind it all is <see cref="StormSovereignScene"/>.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>One Storm Sovereign, told by the art on every drawn frame what it is at; the layers below only read it.</summary>
        internal sealed class StormCast
        {
            const int Most = 24;
            public float side = 1f, deck;
            /// <summary>The draw order behind both fighters.</summary>
            public int behind;
            /// <summary>The frame of the art with its fraction, and real seconds, which run through a hit-stop: what flickers goes by these.</summary>
            public float frame, clock;
            public Vector2 neck, point, foe, mouth;
            public float size = 1f;
            /// <summary>1 as the sky goes off, and down again within a dozen frames.</summary>
            public float heat;
            /// <summary>The frames of the catch and of the parting of the clouds, below 0 until then.</summary>
            public float caught = -1f, parted = -1f;
            public bool cut, over;
            float _struckAt = -9f;

            readonly Vector2[] _tip = new Vector2[Most], _grip = new Vector2[Most];
            readonly float[] _when = new float[Most];
            int _n;

            /// <summary>What is left of it, 1 to 0: an art broken off is out of the air in six frames.</summary>
            public float Left { get; private set; } = 1f;
            internal void Run(float real) { if (cut) Left = Mathf.Max(0f, Left - real * 10f); }

            /// <summary>Real seconds since the sky last went off.</summary>
            public float Since => clock - _struckAt;
            public void Struck(float force) => (heat, _struckAt) = (Mathf.Max(heat, force), clock);

            /// <summary>Where the drawn fork is now.</summary>
            public void Fork(Vector2 from, Vector2 to)
            {
                (neck, point) = (from, to);
                if (_n > 0 && (_tip[_n - 1] - to).sqrMagnitude < .0016f) return;       // the same drawing, or next to it
                if (_n == Most)
                {
                    _n--;
                    System.Array.Copy(_tip, 1, _tip, 0, _n);
                    System.Array.Copy(_grip, 1, _grip, 0, _n);
                    System.Array.Copy(_when, 1, _when, 0, _n);
                }
                (_tip[_n], _grip[_n], _when[_n]) = (to, from, frame);
                _n++;
            }

            /// <summary>Lays the way of the point over the last <paramref name="age"/> frames along <see cref="RyujinStorm.Way"/>, newest first. False when it is too short to show.</summary>
            public bool Wake(float age, float since)
            {
                int first = _n;
                while (first > 0 && frame - _when[first - 1] < age && _when[first - 1] >= since) first--;
                int count = _n - first;
                if (count < 3) return false;
                float metres = 0f;
                for (int i = first + 1; i < _n; i++) metres += (_tip[i] - _tip[i - 1]).magnitude;
                if (metres < .55f) return false;
                for (int k = 0; k <= RyujinStorm.Laid; k++)
                {
                    float s = (1f - k / (float)RyujinStorm.Laid) * (count - 1);
                    int i = Mathf.Min(count - 2, (int)s);
                    float u = s - i;
                    Vector2 a = _tip[first + Mathf.Max(0, i - 1)], b = _tip[first + i], c = _tip[first + i + 1], d = _tip[first + Mathf.Min(count - 1, i + 2)];
                    RyujinStorm.Way[k] = .5f * (2f * b + (c - a) * u + (2f * a - 5f * b + 4f * c - d) * (u * u) + (3f * b - a - 3f * c + d) * (u * u * u));
                    Vector2 inwards = Vector2.Lerp(_grip[first + i] - b, _grip[first + i + 1] - c, u);
                    RyujinStorm.Hand[k] = inwards.sqrMagnitude > 1e-5f ? inwards.normalized : Vector2.down;
                }
                return true;
            }

            // ---- the head, by the frame alone ----
            /// <summary>How much of the dragon is there.</summary>
            public float Here => RyujinStorm.Ease01(StormSovereignArt.Awakes, StormSovereignArt.Awakes + 9, frame) * (1f - RyujinStorm.Ease01(StormSovereignArt.Release + 2, StormSovereignArt.Down, frame));
            float Going => RyujinStorm.Ease01(StormSovereignArt.Release, StormSovereignArt.Down, frame);

            /// <summary>How far its jaws stand open, 1 to 0. They fall open as it comes, and shut on the foe with each shock, in three frames.</summary>
            public float Jaws
            {
                get
                {
                    var shocks = StormSovereignArt.Shocks;
                    if (frame >= shocks[^1]) return .07f * Mathf.Abs(Mathf.Sin(clock * 31f)) * heat + 1.15f * Going;
                    int next = 0;
                    while (frame >= shocks[next]) next++;
                    float wide = next == 0 ? RyujinStorm.Ease01(StormSovereignArt.Awakes + 1, StormSovereignArt.Awakes + 11, frame) : .46f * RyujinStorm.Ease01(shocks[next - 1] + 5, shocks[next] - 5, frame);
                    float shut = Mathf.Clamp01((frame - shocks[next] + 3f) / 3f);
                    return wide * (1f - shut * shut);
                }
            }

            /// <summary>It comes forward out of the cloud, and draws back into it.</summary>
            public float Size => size * .9f * (Mathf.Lerp(.84f, 1f, RyujinStorm.Ease01(StormSovereignArt.Awakes, StormSovereignArt.Shocks[0], frame)) + .035f * heat + .06f * Going);

            /// <summary>A place on the head in the world.</summary>
            public Vector2 Head(Vector2 at) => mouth + new Vector2(0f, .5f * Going + .012f * heat * Mathf.Sin(clock * 70f)) + at * Size;
        }

        const int StormFront = Order + 46, StormGlow = Order + 50;

        /// <summary>The storm of one art. It draws itself until the art says it is over, or for as long as it is left of when it is cut.</summary>
        internal StormCast RyujinStormBegin(Fighter f, float side)
        {
            var c = new StormCast { side = side, deck = f.rig.groundY, behind = BehindBoth(f, 26) };
            var head = new RyujinHead(c, transform) { maker = _maker };
            _live.Add(head);
            void Layer(string name, int order, bool light, System.Action<Ribbon, StormCast> draw) =>
                Track(name, light ? AddHDR(1.8f) : MeshKit.Alpha, order, 60f, (rib, u) =>
                {
                    if (c.over || c.Left <= 0f) return false;
                    draw(rib, c);
                    return true;
                });
            // the first layer keeps the time of a cut
            Layer("Storm Sovereign", StormFront, false, (rib, cast) =>
            {
                cast.Run(Mathf.Clamp(Time.unscaledDeltaTime, 1f / 240f, .05f));
                StormStrokes(rib, cast);
            });
            Layer("Storm Sovereign, rain", Order + 28, false, StormRain);
            Layer("Storm Sovereign, light", StormGlow, true, StormLight);
            return c;
        }

        /// <summary>The art is over; <paramref name="cut"/>: broken off, and what is in the air is gone within six frames.</summary>
        internal void RyujinStormEnd(StormCast c, bool cut)
        {
            if (c == null) return;
            if (cut) c.cut = true;
            else c.over = true;
        }

        /// <summary>One of its own effects that stands by itself: it runs in real frames, through the hit-stop of its blow, and goes with the art when that is cut. <paramref name="draw"/>: frame, what is left.</summary>
        void StormShot(StormCast c, string name, int order, bool light, float frames, System.Action<Ribbon, float, float> draw) =>
            Dyn(name, light ? AddHDR(1.8f) : MeshKit.Alpha, order, frames / 60f, true, (rib, u) => { if (!c.over && c.Left > 0f) draw(rib, u * frames, c.Left); });

        // =====================================================================================
        //  ALL THE WAY THROUGH
        // =====================================================================================
        static void StormStrokes(Ribbon r, StormCast c)
        {
            float f = c.frame, left = c.Left;
            // the swings: dry, three lanes and two gaps
            if (f < StormSovereignArt.Sweep + 14f) Stroke(StormSovereignArt.Sweep - 8f, 8f, 1.25f, StormSovereignArt.Sweep + 5f, StormSovereignArt.Sweep + 13f);
            else if (f > StormSovereignArt.Catch - 9f && f < StormSovereignArt.Catch + 8f) Stroke(StormSovereignArt.Catch - 9f, 7f, 1f, StormSovereignArt.Catch + 1f, StormSovereignArt.Catch + 7f);
            else if (f > StormSovereignArt.Release && f < StormSovereignArt.Back) Stroke(StormSovereignArt.Release, 9f, 1.15f, StormSovereignArt.Down - 1f, StormSovereignArt.Back);

            // the great fork of the storm, for as long as the horns have the foe
            if (c.caught >= 0f && f < StormSovereignArt.Down + 2f)
            {
                float grown = RyujinStorm.Ease01(c.caught, c.caught + 7f, f) * (1f - RyujinStorm.Ease01(StormSovereignArt.Release + 4f, StormSovereignArt.Down, f));
                RyujinStorm.Fork(r, c.neck, c.point, grown, c.size, c.heat, c.Since, c.clock, left);
            }
            // he waits: one spark after the other goes round the points
            if (c.parted >= 0f && f < StormSovereignArt.Claim) StormWaits(r, c, left);
            if (f >= StormSovereignArt.Drive + 1f && f < StormSovereignArt.Claim + 12f) StormThrust(r, c, left);
            // what its whiskers are: two bolts out of the nose, and each the mirror of the other
            float here = c.Here * left;
            if (here > .05f)
                for (int s = -1; s <= 1; s += 2)
                {
                    float up = .62f * c.Jaws, far = 1f + .35f * c.heat;
                    Vector2 a = c.Head(new Vector2(.34f * s, .8f + up)), b = c.Head(new Vector2(1.34f * s * far, .98f + up)), d = c.Head(new Vector2(2.35f * s * far, .28f + up));
                    int seed = RyujinStorm.Jump(c.clock * .6f, 21);
                    RyujinStorm.Bolt(r, a, b, seed, 4, .09f * s, (.018f + .016f * c.heat) * here, here);
                    RyujinStorm.Bolt(r, b, d, seed + 3, 5, .11f * s, (.014f + .012f * c.heat) * here, here);
                }

            void Stroke(float since, float age, float size, float fades, float gone)
            {
                if (c.Wake(age, since)) RyujinStorm.Swing(r, size, left * (1f - RyujinStorm.Ease01(fades, gone, f)));
            }
        }

        // The fork drawn back and level, the rain over: the current goes from horn to point to horn, quicker as the blow comes near.
        static void StormWaits(Ribbon r, StormCast c, float left)
        {
            float how = Mathf.InverseLerp(StormSovereignArt.Part, StormSovereignArt.Claim, c.frame);
            Vector2 d = (c.point - c.neck).normalized, n = new(-d.y, d.x), over = c.point + d * (.1f + .12f * how);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector2 horn = c.neck + d * .36f + n * (.15f * s);
                RyujinStorm.Bolt(r, horn, over, RyujinStorm.Jump(c.clock, 31), 3, .05f * s, .01f + .012f * how, left);
                if (how > .5f) RyujinStorm.Bolt(r, c.neck + d * .2f + n * (.13f * s), c.neck + d * .3f, RyujinStorm.Jump(c.clock, 37), 3, .04f * s, .012f, left);
            }
        }

        // Dragon's Claim: the point ahead and a horn to either side of it, all the way back over the braid.
        static void StormThrust(Ribbon r, StormCast c, float left)
        {
            float f = c.frame, go = Mathf.Clamp01((f - StormSovereignArt.Drive - 1f) / 5f), fade = left * (1f - RyujinStorm.Ease01(StormSovereignArt.Claim + 4f, StormSovereignArt.Claim + 12f, f));
            Vector2 d = (c.point - c.neck).normalized, n = new(-d.y, d.x), tip = c.point + d * (.16f * go);
            float length = .5f + 1.75f * go, thin = .35f + .65f * fade;
            for (int s = -1; s <= 1; s += 2)
                RyujinStorm.Horn(r, tip - d * length, tip - d * .2f + n * (.2f * s * go), .15f * s * go, .068f * thin, .72f, RyujinStorm.Deep, RyujinStorm.Violet, s, fade);
            RyujinStorm.Horn(r, tip - d * (length * 1.1f), tip + d * .12f, 0f, .05f * thin, .78f, RyujinStorm.Brass, RyujinStorm.Ivory, c.side, fade);
        }

        // Before the fighters there are few drops and long ones; the rest of the rain is in the scene. It stops where the clouds have parted.
        static void StormRain(Ribbon r, StormCast c)
        {
            if (c.caught < 0f) return;
            float f = c.frame, much = RyujinStorm.Ease01(c.caught + 2f, c.caught + 26f, f) * (1f - RyujinStorm.Ease01(StormSovereignArt.Part - 2f, StormSovereignArt.Drive, f)) * c.Left;
            if (much <= .02f) return;
            const int Drops = 46;
            const float Wide = 13f, High = 7.4f;
            for (int i = 0; i < Drops * much; i++)
            {
                float quick = 15f + 7f * Hash(i, 3f), tall = .34f + .4f * Hash(i, 5f), y = High - Mathf.Repeat(c.clock * quick + High * Hash(i, 7f), High) - .3f, x = c.mouth.x + Wide * (Hash(i, 9f) - .5f) - .1f * y * c.side;
                Color tone = (i % 5 == 0 ? RyujinStorm.White : RyujinStorm.Lilac).WithA(much * (.2f + .25f * Hash(i, 11f)));
                Vector2 low = new(x, y), high = low + new Vector2(-.1f * c.side * tall, tall);
                r.AddTriangle(high, low + new Vector2(.011f, .03f), low - new Vector2(.011f, -.03f), tone.WithA(0f), tone, tone);
                if (i % 3 == 0 && y < .5f)
                {
                    // where one meets the deck
                    Vector2 at = new(x, c.deck + .02f);
                    r.AddTriangle(at + new Vector2(.02f, 0f), at - new Vector2(.02f, 0f), at + new Vector2(.09f, .08f), tone, tone, tone.WithA(0f));
                    r.AddTriangle(at + new Vector2(.02f, 0f), at - new Vector2(.02f, 0f), at + new Vector2(-.09f, .08f), tone, tone, tone.WithA(0f));
                }
            }
        }

        static void StormLight(Ribbon r, StormCast c)
        {
            float k = c.Left * RyujinStorm.Light, here = c.Here;
            if (here > .05f)
                for (int s = -1; s <= 1; s += 2)
                {
                    // the eyes are there before the rest of it is
                    Vector2 eye = c.Head(new Vector2(RyujinStorm.Eye.x * s, RyujinStorm.Eye.y + .62f * c.Jaws));
                    float size = c.Size * (1f + .5f * c.heat);
                    r.AddSoftBlob(eye, .42f * size, .2f * size, RyujinStorm.Violet.WithA((.4f + .4f * c.heat) * here * k), .1f);
                    r.AddSoftBlob(eye, .16f * size, .08f * size, RyujinStorm.White.WithA((.35f + .4f * c.heat) * here * k), .3f);
                }
            // behind the rungs, only as a shock lands
            if (c.caught >= 0f && c.heat > .05f && c.frame < StormSovereignArt.Release)
                r.AddSoftBlob(c.foe, 1.15f * c.size, .95f * c.size, RyujinStorm.Violet.WithA(.42f * c.heat * k), .15f, 20);
        }

        // =====================================================================================
        //  THE BLOWS
        // =====================================================================================
        /// <summary>Three points driven in side by side, with a dark gap to either side of the middle one. <paramref name="live"/>: a rung stands in both.</summary>
        internal void RyujinPierced(StormCast c, Vector2 at, Vector2 dir, float size, bool live)
        {
            if (c == null) return;
            Vector2 d = dir.normalized, n = new(-d.y, d.x);
            StormShot(c, "Storm Sovereign, points", Order + 56, false, 9f, (r, f, left) =>
            {
                float u = f / 9f, grown = KMath.Apply(Ease.OutQuad, Mathf.Clamp01(u / .28f)), gone = KMath.Smooth01((u - .42f) / .58f), fade = left * (1f - KMath.Smooth01((u - .84f) / .16f));
                Vector2 At(int s, float t) => at + d * (size * (Mathf.Lerp(-.3f, s == 0 ? .62f : .42f, t) + .1f * u)) + n * (s * size * Mathf.Lerp(.12f, .2f, t));
                for (int s = -1; s <= 1; s++)
                {
                    float from = gone * .8f, width = (s == 0 ? .045f : .055f) * size * (1f - .4f * gone);
                    RyujinStorm.Horn(r, At(s, from), At(s, Mathf.Max(from + .1f, grown)), s * .04f * size, width, .45f, s == 0 ? RyujinStorm.Brass : RyujinStorm.Deep, s == 0 ? RyujinStorm.Ivory : RyujinStorm.Violet, s == 0 ? c.side : s, fade);
                }
                if (!live || u > .8f) return;
                for (int s = -1; s <= 1; s += 2) RyujinStorm.Bolt(r, At(s, .85f), At(0, .5f), RyujinStorm.Jump(c.clock, 41), 3, .05f * size * s, .016f * size, fade);
            });
        }

        /// <summary>The horns have it. The first lightning of the art comes straight down into the fork, and the storm behind it is there.</summary>
        internal void RyujinCaught(StormCast c, Vector2 at)
        {
            if (c == null) return;
            // the way the fork stands on the drawing of the catch, which is not on show before the end of this frame
            Vector2 d = new(.57f * c.side, .82f), into = at + d * .3f;
            RyujinPierced(c, at, d, 1.3f, true);
            StormShot(c, "Storm Sovereign, catch", Order + 55, false, 11f, (r, f, left) =>
            {
                float u = f / 11f, fade = left * (1f - KMath.Smooth01((u - .5f) / .5f)), thick = (.085f - .06f * u) * (.55f + .45f * RyujinStorm.Light);
                int seed = RyujinStorm.Jump(c.clock, 51);
                Vector2 top = new(into.x - .3f * c.side, into.y + 5.5f), mid = new(into.x + .16f * c.side, into.y + 2.5f);
                RyujinStorm.Bolt(r, top, mid, seed, 7, .15f, thick, fade);
                RyujinStorm.Bolt(r, mid, into, seed + 3, 7, .11f, thick * .9f, fade);
                for (int s = -1; s <= 1; s += 2) RyujinStorm.Bolt(r, mid, mid + new Vector2(s * 1.1f, -.7f), seed + 7 + s, 4, .13f, thick * .36f, fade);
                if (u < .45f) RyujinStorm.Cross(r, at, d, 1.5f * (1f - u / .45f), RyujinStorm.White, left);
            });
            StormShot(c, "Storm Sovereign, catch light", StormGlow, true, 10f, (r, f, left) =>
                r.AddSoftBlob(at, 1.7f, 1.4f, RyujinStorm.Violet.WithA(.5f * (1f - f / 10f) * left * RyujinStorm.Light), .12f, 22));
        }

        /// <summary>The jaws shut: from the four great fangs a bolt goes out to either side, above and below, and each half of it is the mirror of the other.</summary>
        internal void RyujinShock(StormCast c, Vector2 at, int which)
        {
            if (c == null) return;
            float far = 1.5f + .28f * which;
            StormShot(c, "Storm Sovereign, shock", Order + 54, false, 10f, (r, f, left) =>
            {
                float u = f / 10f, t = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u / .45f)), fade = left * (1f - KMath.Smooth01((u - .55f) / .45f)), thin = (.036f - .022f * u) * c.size;
                int seed = RyujinStorm.Jump(c.clock, 61 + 9 * which);
                for (int s = -1; s <= 1; s += 2)
                    for (int v = -1; v <= 1; v += 2)
                    {
                        Vector2 root = at + new Vector2(.44f * s, .2f * v) * c.size, knee = root + new Vector2(.62f * s, .2f * v) * (far * t), end = knee + new Vector2(.5f * s, .36f * v) * (far * t);
                        RyujinStorm.Bolt(r, root, knee, seed + v, 5, .1f * s, thin, fade);
                        RyujinStorm.Bolt(r, knee, end, seed + 5 + v, 4, .09f * s, thin * .7f, fade);
                        RyujinStorm.Bolt(r, knee, knee + new Vector2(.34f * s, -.16f * v) * (far * t), seed + 11 + v, 3, .06f * s, thin * .45f, fade);
                    }
                if (u < .4f) RyujinStorm.Cross(r, at, Vector2.up, 1.35f * (1f - u / .4f) * c.size, RyujinStorm.White, left);
            });
        }

        /// <summary>It is down on the wet deck: what was in the fork runs off along it, and water flies up to both sides in short flat splinters.</summary>
        internal void RyujinFloored(StormCast c, Vector2 at)
        {
            if (c == null) return;
            at.y = c.deck;
            StormShot(c, "Storm Sovereign, floored", Order + 52, false, 16f, (r, f, left) =>
            {
                float u = f / 16f, t = KMath.Apply(Ease.OutQuad, u), fade = left * (1f - KMath.Smooth01((u - .6f) / .4f));
                for (int s = -1; s <= 1; s += 2)
                {
                    if (u < .6f) RyujinStorm.Bolt(r, at + new Vector2(.1f * s, .05f), at + new Vector2(s * (.5f + 1.3f * t), .06f), RyujinStorm.Jump(c.clock, 71), 6, .09f * s * (1f - u), .024f * (1f - u), fade);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = 16f + 13f * i, go = .25f + (.95f - .11f * i) * t;
                        Vector2 d = new(Mathf.Cos(a * Mathf.Deg2Rad) * s, Mathf.Sin(a * Mathf.Deg2Rad)), p = at + d * go - new Vector2(0f, .7f * u * u);
                        if (p.y < c.deck) continue;
                        RyujinStorm.Horn(r, p, p + d * (.24f * (1f - .6f * u)), 0f, .024f * (1f - .7f * u), .6f, RyujinStorm.Deep, RyujinStorm.Lilac, s, fade);
                    }
                }
            });
        }

        // =====================================================================================
        //  THE PILLARS
        // =====================================================================================
        /// <summary>Metres from the lance to the horn on either side of it, and half the width of each: what lies between them is a clean dark gap.</summary>
        const float PillarApart = .84f, LanceHalf = .27f, HornHalf = .19f, PillarTop = 11f;
        /// <summary>Real frames they stand at their full width, and until they have thinned away. The screen parts on the twelfth.</summary>
        const float PillarsStand = 30f, PillarsGone = 46f;

        /// <summary>The last blow: the lance, and two frames after it the horns. Behind the fighters, who stand black against them; before them only the lance's white heart and what runs out along the deck.</summary>
        internal void RyujinPillars(StormCast c, Vector2 foot, float chest)
        {
            if (c == null) return;
            foot.y = c.deck;
            RyujinPierced(c, new Vector2(foot.x, chest), new Vector2(c.side, 0f), 1.9f, true);
            StormShot(c, "Storm Sovereign, pillars", c.behind, false, PillarsGone, (r, f, left) =>
            {
                float whole = Thinned(f), night = .96f * left * Mathf.Clamp01(f / 2f) * (1f - KMath.Smooth01((f - PillarsStand) / 12f)), wide = PillarApart + HornHalf + .34f;
                // dark behind all three, so that the gaps are dark whatever the sky does
                Color ink = RyujinStorm.Ink.WithA(night);
                r.Break();
                r.Add(new Vector2(foot.x - wide - .5f, PillarTop), new Vector2(foot.x - wide - .5f, foot.y), ink.WithA(0f), ink.WithA(0f));
                r.Add(new Vector2(foot.x - wide, PillarTop), new Vector2(foot.x - wide, foot.y), ink, ink);
                r.Add(new Vector2(foot.x + wide, PillarTop), new Vector2(foot.x + wide, foot.y), ink, ink);
                r.Add(new Vector2(foot.x + wide + .5f, PillarTop), new Vector2(foot.x + wide + .5f, foot.y), ink.WithA(0f), ink.WithA(0f));
                for (int s = -1; s <= 1; s++)
                {
                    float fall = Mathf.Clamp01((f + 1f - (s == 0 ? 0f : 2f)) / 2f);
                    if (fall <= 0f) continue;
                    RyujinStorm.Pillar(r, foot.x + s * PillarApart, Mathf.Lerp(PillarTop - 1f, foot.y, fall), PillarTop, (s == 0 ? LanceHalf : HornHalf) * whole, s, left);
                }
            });
            StormShot(c, "Storm Sovereign, lance", Order + 53, false, PillarsGone, (r, f, left) =>
            {
                float whole = Thinned(f);
                RyujinStorm.Pillar(r, foot.x, foot.y, PillarTop, .05f * whole * (f < 6f ? 1.6f : 1f), 0, left * (.9f - .5f * KMath.Smooth01((f - 6f) / 14f)));
                StormRunners(r, c, foot, f, left);
            });
            StormShot(c, "Storm Sovereign, pillar light", StormGlow, true, PillarsGone, (r, f, left) =>
            {
                float k = left * RyujinStorm.Light * Thinned(f) * (.55f + .45f * Mathf.Clamp01(1f - f / 10f));
                for (int s = -1; s <= 1; s++)
                {
                    // light beside each, no further than half a gap
                    float x = foot.x + s * PillarApart, half = s == 0 ? LanceHalf : HornHalf;
                    Color on = (s == 0 ? RyujinStorm.Lilac : RyujinStorm.Violet).WithA((s == 0 ? .16f : .3f) * k), off = on.WithA(0f);
                    r.Break();
                    r.Add(new Vector2(x - half - .13f, PillarTop), new Vector2(x - half - .13f, foot.y), off, off);
                    r.Add(new Vector2(x, PillarTop), new Vector2(x, foot.y + .1f), on, on);
                    r.Add(new Vector2(x + half + .13f, PillarTop), new Vector2(x + half + .13f, foot.y), off, off);
                }
                r.AddSoftBlob(foot + new Vector2(0f, .06f), 2.6f, .26f, RyujinStorm.Lilac.WithA(.5f * k), .1f, 24);
            });

            static float Thinned(float f) => 1f - KMath.Apply(Ease.InCubic, Mathf.Clamp01((f - PillarsStand) / (PillarsGone - PillarsStand)));
        }

        // Out along the deck to both sides, as far as the last blow reaches: straight and low, one behind the other, and a splinter stands up where each breaks.
        static void StormRunners(Ribbon r, StormCast c, Vector2 foot, float f, float left)
        {
            float u = f / 24f;
            if (u >= 1f) return;
            float t = KMath.Apply(Ease.OutCubic, u), fade = left * (1f - KMath.Smooth01((u - .55f) / .45f));
            for (int s = -1; s <= 1; s += 2)
            {
                float far = StormSovereignArt.AroundReach * t;
                Vector2 a = foot + new Vector2(.2f * s, .09f), b = foot + new Vector2(s * far, .07f);
                RyujinStorm.Bolt(r, a, b, RyujinStorm.Jump(c.clock, 81), 10, .055f * s * (1f - .5f * u), .046f * (1f - .7f * u), fade);
                for (int i = 1; i <= 4; i++)
                {
                    float x = StormSovereignArt.AroundReach * i / 4.4f, age = Mathf.Clamp01((far - x) / 1.1f);
                    if (age <= 0f) continue;
                    float tall = (.95f - .15f * i) * Mathf.Sin(Mathf.PI * Mathf.Min(1f, age * .6f + .2f * u));
                    Vector2 root = foot + new Vector2(s * x, .02f);
                    RyujinStorm.Horn(r, root, root + new Vector2(s * .18f * tall, tall), 0f, .05f * (1f - .6f * u), .3f, RyujinStorm.Deep, i % 2 == 0 ? RyujinStorm.Lilac : RyujinStorm.Violet, s, fade);
                }
            }
        }
    }
}
