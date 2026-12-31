using UnityEngine;

namespace Kage
{
    public sealed partial class KurokibaFx
    {
        static readonly Color Ink = KMath.Hex("#0d0809"), Hide = KMath.Hex("#3b241f"), Rim = KMath.Hex("#8a4a2c"),
            Ember = KMath.Hex("#f2601a"), Hot = KMath.Hex("#ffb765"), Ivory = KMath.Hex("#f6e4bd"), Ash = KMath.Hex("#6e5a50");

        static Color Faded(Color c, float a) => new(c.r, c.g, c.b, c.a * Mathf.Clamp01(a));
        static float Smooth(float from, float to, float x)
        {
            float t = Mathf.Clamp01((x - from) / Mathf.Max(1e-5f, to - from));
            return t * t * (3f - 2f * t);
        }

        // =====================================================================================
        //  THE TUSK
        // =====================================================================================
        /// <summary>
        /// One horn from its broad root to its point, bent to the side of <paramref name="bow"/>. Black, with the hide's brown inside and the ember on the outside of the bend.
        /// <paramref name="from"/> and <paramref name="to"/>, 0 to 1, are how much of its length there is: it grows from the root and goes from the root. <paramref name="broken"/>: no point.
        /// </summary>
        static void Tusk(Ribbon r, Vector2 root, Vector2 point, float bow, float width, float from, float to, Color edge, float fade, bool broken = false)
        {
            if (to - from < .03f || width < .003f || fade <= .02f) return;
            Vector2 span = point - root, n = Across(Axis(span));
            float side = bow >= 0f ? 1f : -1f;
            const int steps = 14;
            Vector2 At(float s) => root + span * s + n * (bow * Mathf.Sin(Mathf.PI * (.12f + .88f * s)) - bow * .368f * (1f - s));
            void Pass(float left, float right, float a, float b, Color c)
            {
                r.Break();
                for (int i = 0; i <= steps; i++)
                {
                    float u = a + (b - a) * i / steps, s = from + (to - from) * u;
                    // full a little past the root, then drawn out; the end that has just grown is never cut square
                    float w = width * Mathf.Min(1f, .62f + s * 3.8f) * Mathf.Pow(1f - s, .82f);
                    w *= Mathf.Min(1f, (1f - u) * (broken ? 9f : 5f)) * Mathf.Min(1f, .3f + u * 8f);
                    if (broken) w = Mathf.Max(w, width * .3f * Mathf.Min(1f, (1f - u) * 14f));
                    Vector2 p = At(s), across = Across(Axis(At(Mathf.Min(1f, s + .03f)) - At(Mathf.Max(0f, s - .03f)))) * side;
                    r.Add(p + across * (w * left), p + across * (w * right), c, c);
                }
            }
            Pass(-1f, 1f, 0f, 1f, Faded(Ink, fade));
            Pass(-.62f, .52f, .06f, .9f, Faded(Hide, fade));
            Pass(.4f, .82f, .03f, .95f, Faded(edge, fade));
        }

        /// <summary>
        /// The swing: a horn laid along the way the edge came. Its outer side is that way, its broad end the axe itself, and the inner side draws in to the point behind.
        /// </summary>
        void Horn(Ribbon r, int from, int to, float width, float longest) => Wake(r, from, to, width, longest, Ember, true);

        /// <summary>The same for the back of the head: short and dull, without an ember.</summary>
        void Butt(Ribbon r, int from, int to, float width, float longest) => Wake(r, from, to, width, longest, Rim, false);

        void Wake(Ribbon r, int from, int to, float width, float longest, Color edge, bool sharp)
        {
            int f = path[0].frame;
            // once it has struck, the mark on the foe is what counts
            if (_struck >= from) to = Mathf.Min(to, _struck + 3);
            if (f < from || f > to) return;
            int n = Swept(from - 1, false);
            if (n < 6) return;
            // no longer than a tusk can be: the start of a wide swing is let go of
            float length = 0f;
            for (int i = 1; i < n; i++)
            {
                length += (arc[i] - arc[i - 1]).magnitude;
                if (length > longest) { n = i + 1; break; }
            }
            if (n < 6 || length < .14f) return;
            // the hands stop and start between two drawings, a horn has no corners
            for (int pass = 0; pass < 10; pass++)
            {
                Vector2 before = arc[0];
                for (int i = 1; i < n - 1; i++)
                {
                    Vector2 here = arc[i];
                    arc[i] = here * .5f + (before + arc[i + 1]) * .25f;
                    before = here;
                }
            }
            float left = Mathf.Clamp01((to - f + 1) / 4f);
            width *= Mathf.Min(1f, length / (longest * .55f)) * (.4f + .6f * left);
            // one side of it all along is the outer one: the side away from his hands at the middle of the stroke
            int mid = n / 3;
            float turn = Vector2.Dot(Across(arc[mid - 1] - arc[mid + 1]), arc[mid] - path[0].grip) >= 0f ? 1f : -1f;
            void Pass(float outer, float inner, float a, float b, Color c)
            {
                r.Break();
                for (int i = 0; i < n; i++)
                {
                    float t = i / (n - 1f);
                    if (t < a || t > b) continue;
                    float w = width * Mathf.Pow(1f - t, sharp ? .85f : 1.15f) * Mathf.Min(1f, .42f + t * 5f) * Mathf.Min(1f, (b - t) * 7f + .02f);
                    Vector2 outward = Across(Axis(arc[Mathf.Max(0, i - 2)] - arc[Mathf.Min(n - 1, i + 2)])) * turn;
                    Color cc = Faded(c, left * 1.6f);
                    r.Add(arc[i] + outward * (w * outer), arc[i] + outward * (w * inner), cc, cc);
                }
            }
            Pass(.2f, -.9f, 0f, 1f, Ink);
            Pass(0f, -.58f, .05f, .84f, Hide);
            Pass(.1f, -.14f, .02f, .95f, edge);
            // the light on the edge, for the frames it is new
            if (sharp && left >= 1f) Pass(.1f, .01f, .02f, .42f, Hot);
        }

        // =====================================================================================
        //  THE HOOK
        // =====================================================================================
        /// <summary>The front of the blade, low, while the beard comes home: the stroke hangs from there, clear of the axe.</summary>
        Vector2 Lip(Vector2 beard) => beard + new Vector2(.15f * Facing, -.13f);

        /// <summary>The way the haft points, and the way the beard hangs from it, off the line from his lead hand to the inside of the beard.</summary>
        (Vector2 haft, Vector2 down) Head(Vector2 lead, Vector2 beard)
        {
            Vector2 haft = KMath.Rot(Axis(beard - lead), 31f * Facing);
            return (haft, Across(haft) * -Facing);
        }

        /// <summary>From where the edge had got to, home to where the beard is: a point far out, and at Kage's end the broad root with a barb under it.</summary>
        void Home(Ribbon r, Vector2 beard, float left, bool caught)
        {
            Vector2 near = Lip(beard), way = _far - near;
            float far = way.magnitude;
            if (far < .16f || left <= .03f) return;
            Vector2 d = way / far;
            Color edge = caught ? Hot : Ember;
            Tusk(r, near - d * .06f, _far + d * .1f, -.13f * Facing * Mathf.Min(1f, far), .088f * left * Mathf.Min(1f, .4f + far), 0f, 1f, edge, left);
            // the barb: it leaves the root and curls back out, as the beard does
            Vector2 heel = near - d * .1f + Vector2.up * .02f;
            Tusk(r, heel, heel + d * .3f - Vector2.up * .2f, -.1f * Facing, .062f * left, 0f, 1f, edge, left);
        }

        /// <summary>It caught nobody: the horn he drew home goes dull, breaks in three and drops, and lies there while he drags the head back.</summary>
        void Slack(Ribbon r, Vector2 beard, float u)
        {
            Vector2 near = Lip(_missed ? _dropped : beard);
            if (!_missed) { _missed = true; _dropped = beard; near = Lip(beard); }
            Vector2 way = _far - near;
            float far = Mathf.Max(.3f, way.magnitude), left = 1f - Smooth(.62f, 1f, u), floor = Kage.Floor + .06f;
            Vector2 d = Axis(way);
            for (int i = 0; i < 3; i++)
            {
                float since = Mathf.Clamp01((u - .05f * i) * 2.6f), w = .078f - .016f * i;
                Vector2 p = near + d * (far * (.02f + .34f * i));
                p.x += Facing * .05f * i * since;
                p.y = Mathf.Lerp(p.y, floor, since * since);
                // each comes down on its own side and ends flat
                float lean = Mathf.Lerp(Mathf.Atan2(d.y, d.x * Facing) * Mathf.Rad2Deg, i == 1 ? 9f : -4f, since) + Mathf.Sin(since * Mathf.PI) * (i == 1 ? 34f : -26f);
                Vector2 lie = KMath.Rot(Vector2.right, lean);
                lie.x *= Facing;
                Tusk(r, p, p + lie * (far * .34f), -.05f * Facing, w * (.5f + .5f * left), 0f, 1f, u < .16f ? Rim : Ash, left, i < 2);
            }
        }

        /// <summary>It landed: the inside of the beard glows until he is back in his stance, and brighter from the frame on which a press may follow.</summary>
        void Lit(Ribbon r, Vector2 lead, Vector2 beard, int frame)
        {
            var (haft, down) = Head(lead, beard);
            float left = 1f - Smooth(50f, 60f, frame), beat = 1f + .16f * Mathf.Sin(frame * .9f);
            bool open = frame >= KurokibaMoves.HookOpens;
            Vector2 a = beard + haft * .1f - down * .12f, b = beard - haft * .3f + down * .02f;
            Tusk(r, a, b, .13f * Facing, (open ? .056f : .042f) * beat, 0f, 1f, open ? Hot : Ember, left);
            if (open) Tusk(r, a + down * .03f, Vector2.Lerp(a, b, .8f) + down * .04f, .11f * Facing, .017f * beat, 0f, 1f, Ivory, left);
        }

        /// <summary>The catch: two tusks come round from behind the foe, shut on the place, and are gone toward Kage.</summary>
        void Bite(Vector2 at, Vector2 home)
        {
            Vector2 d = Axis(home);
            float side = d.x >= 0f ? 1f : -1f;
            Beat("Kurokiba catch", 8, (r, u) =>
            {
                float shut = Out(Mathf.Clamp01(u / .32f)), go = Smooth(.45f, 1f, u), left = 1f - Smooth(.78f, 1f, u);
                Vector2 c = at + d * (.26f * go);
                for (int s = -1; s <= 1; s += 2)
                {
                    float gape = Mathf.Lerp(.58f, .4f, shut);
                    Vector2 root = c - d * (.36f - .1f * shut) + Vector2.up * (s * gape), tip = c + d * Mathf.Lerp(-.1f, .2f, shut) + Vector2.up * (s * Mathf.Lerp(.32f, .05f, shut));
                    Tusk(r, root, tip, s * side * .17f, s > 0 ? .115f : .092f, go * .82f, 1f, u < .55f ? Hot : Ember, left);
                }
            });
        }

        /// <summary>The foe's heels on the deck as he is drawn in: one long low tusk, broad at him.</summary>
        void Furrow(Ribbon r, float x, float floor)
        {
            float way = x - _foeFrom;
            if (Mathf.Abs(way) < .05f) return;
            Vector2 now = new(x, floor + .045f), was = new(_foeFrom + .1f * -Mathf.Sign(way), floor + .02f);
            Tusk(r, now, was, .035f * Mathf.Sign(way), .04f, 0f, 1f, Ember, 1f);
        }

        /// <summary>The Step In: he will not come, so Kage goes, behind two tusks that point at him over and under the haft.</summary>
        void Charge(Ribbon r, int frame)
        {
            if (Kage.HauledTo is not { } foe) return;
            Vector2 hand = path[0].grip;
            float left = 1f - Smooth(8f, 12f, frame), grown = .45f + .55f * Out(Mathf.Clamp01(frame / 5f)), reach = Mathf.Abs(foe.Pos.x - hand.x) + .06f;
            if (reach < .3f || left <= .03f) return;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector2 root = hand + new Vector2(-.06f * Facing, s > 0 ? .1f : -.12f), tip = new(hand.x + reach * Facing, hand.y + (s > 0 ? .16f : -.22f));
                Tusk(r, root, tip, s * Facing * .21f, (s > 0 ? .105f : .08f) * (.5f + .5f * left), 0f, grown, frame < 4 ? Hot : Ember, left);
            }
        }

        // =====================================================================================
        //  BLOWS
        // =====================================================================================
        /// <summary>A pair of tusks driven in where the edge went: the long one over the short one, open like a boar's.</summary>
        void Tusks(Vector2 at, Vector2 dir, float size, bool edge, int frames, bool[] bitten = null)
        {
            Vector2 d = Axis(dir), n = Across(d);
            float up = n.y >= 0f ? 1f : -1f;
            Beat("Kurokiba tusks", frames, (r, u) =>
            {
                if (bitten != null && bitten[0]) return;            // the hook held: the bite is there instead
                float grown = .4f + .6f * Out(Mathf.Clamp01(u / .25f)), gone = Smooth(.42f, 1f, u);
                Vector2 c = at - d * (.22f * size) + d * (.16f * size * Out(u));
                Color ember = edge ? u < .3f ? Hot : Ember : Rim;
                for (int k = 0; k < 2; k++)
                {
                    float s = (k == 0 ? 1f : -1f) * up, long_ = k == 0 ? 1f : .7f;
                    Vector2 root = c + n * (s * .045f * size), tip = root + d * (.6f * size * long_) + n * (s * .3f * size * long_);
                    Tusk(r, root, tip, -s * .12f * size * long_, .098f * size * (k == 0 ? 1f : .84f) * (1f - .3f * gone), gone * .92f, grown, ember, 1f - Smooth(.82f, 1f, u));
                }
                if (edge && u < .34f)
                {
                    float l = 1f - u / .34f;
                    Tusk(r, at - d * (.13f * size), at + d * (.26f * size), 0f, .036f * size * l, 0f, 1f, Ivory, 1f);
                }
                if (size > 1.2f) Splinters(r, at, d, n * up, size, u);
            });
        }

        static void Splinters(Ribbon r, Vector2 at, Vector2 d, Vector2 n, float size, float u)
        {
            float left = 1f - u * u;
            for (int i = 0; i < 4; i++)
            {
                float turn = (i - 1.5f) * .62f;
                Vector2 way = Axis(d + n * turn);
                Vector2 p = at + way * (size * (.16f + (.34f + .07f * (i % 3)) * Out(u))) - Vector2.up * (.12f * u * u);
                Tusk(r, p, p + way * (.13f * size * left), (i % 2 == 0 ? .03f : -.03f) * size, .022f * size * left, 0f, 1f, Rim, left);
            }
        }

        /// <summary>Iron, no edge: three broken stumps burst apart from the place, the middle one the longest.</summary>
        void Knock(Vector2 at, Vector2 dir, float size)
        {
            Vector2 d = Axis(dir), n = Across(d);
            Beat("Kurokiba knock", 8, (r, u) =>
            {
                float gone = Smooth(.3f, 1f, u), left = 1f - Smooth(.75f, 1f, u);
                for (int i = -1; i <= 1; i++)
                {
                    Vector2 way = Axis(d + n * (i * 1.15f));
                    Vector2 p = at + way * (size * (.03f + .2f * Out(u)));
                    Tusk(r, p, p + way * ((i == 0 ? .36f : .3f) * size), i * .09f * size, (i == 0 ? .1f : .082f) * size * (1f - .5f * gone), gone * .8f, 1f, u < .25f ? Ivory : Ash, left, true);
                }
            });
        }

        /// <summary>The haft goes out: two short horns part round it.</summary>
        void Shove(Vector2 at, Vector2 dir, float size)
        {
            Vector2 d = Axis(dir);
            Beat("Kurokiba shove", 7, (r, u) =>
            {
                float grown = .35f + .65f * Out(Mathf.Clamp01(u / .4f)), gone = Smooth(.4f, 1f, u);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 root = at + d * (.06f + .1f * Out(u)) + Vector2.up * (s * .1f * size), tip = root + d * (.1f * size) + Vector2.up * (s * .4f * size);
                    Tusk(r, root, tip, s * -.11f * size * d.x, .05f * size, gone * .9f, grown, Ash, 1f - Smooth(.8f, 1f, u));
                }
            });
        }

        /// <summary>On a guard the horn breaks: its stump skids back up the way it came, and the point drops.</summary>
        void Glance(Vector2 at, Vector2 dir, float size)
        {
            Vector2 d = Axis(dir);
            Beat("Kurokiba glance", 7, (r, u) =>
            {
                float left = 1f - Smooth(.45f, 1f, u), t = Out(u);
                Vector2 back = Axis(-d * .8f + new Vector2(-Facing * .5f, 1f)), p = at + back * (.02f + .2f * t) * size;
                Tusk(r, p, p + back * (.5f * size), -.13f * Facing * size, .11f * size * (.4f + .6f * left), 0f, 1f, u < .3f ? Hot : Ember, left, true);
                Vector2 chip = at + new Vector2(-Facing * .24f * t, .1f * t - .5f * u * u) * size;
                Tusk(r, chip, chip + KMath.Rot(new Vector2(-Facing * .22f, -.08f), Facing * 90f * u) * size, .05f * size, .055f * size, 0f, 1f, Rim, left);
            });
        }

        /// <summary>Haft against steel: the foe's blow is taken between two tusks and thrown open toward him.</summary>
        void Locked(Vector2 at, Vector2 toward, float size, bool perfect)
        {
            Vector2 d = Axis(toward), n = Across(d);
            Beat("Kurokiba parry", 8, (r, u) =>
            {
                float grown = .45f + .55f * Out(Mathf.Clamp01(u / .28f)), gone = Smooth(.45f, 1f, u), open = .16f + .2f * Out(u);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 root = at - d * (.1f * size) + n * (s * open * .5f * size), tip = at + d * (.56f * size) + n * (s * open * 1.7f * size);
                    Tusk(r, root, tip, s * .17f * size, .096f * size, gone * .9f, grown, u < .35f ? Hot : Ember, 1f - Smooth(.85f, 1f, u));
                }
                if (u > .5f) return;
                float l = 1f - u / .5f;
                Tusk(r, at - n * (.2f * size * l), at + n * (.24f * size * l), .03f * size, (perfect ? .042f : .028f) * size * l, 0f, 1f, Ivory, 1f);
                if (perfect) Tusk(r, at - d * (.06f * size), at + d * (.34f * size * l), 0f, .034f * size * l, 0f, 1f, Ivory, 1f);
            });
        }

        /// <summary>The deck torn by a foot: a low tusk that curls up behind him.</summary>
        void Rooted(Vector2 at, float way, float size)
        {
            Beat("Kurokiba furrow", 8, (r, u) =>
            {
                float grown = .3f + .7f * Out(Mathf.Clamp01(u / .35f)), gone = Smooth(.4f, 1f, u);
                Vector2 root = at + new Vector2(way * size * .1f, .03f), tip = root + new Vector2(way * size * .85f, size * .26f);
                Tusk(r, root, tip, -.12f * size * way, .072f * size, gone * .9f, grown, Rim, 1f - Smooth(.8f, 1f, u));
                Tusk(r, root + new Vector2(way * size * .2f, 0f), root + new Vector2(way * size * .5f, size * .3f), -.05f * size * way, .04f * size, gone * .9f, grown, Ash, 1f - Smooth(.7f, 1f, u));
            });
        }

        /// <summary>Guard: a dark lip under the haft between his fists and the head.</summary>
        void Braced(Ribbon r, Vector2 lead, Vector2 tip)
        {
            Vector2 d = Axis(tip - lead), a = lead + d * .1f;
            Tusk(r, a + d * .34f, a, .03f * Facing, .02f, 0f, 1f, Rim, .9f);
        }
    }
}
