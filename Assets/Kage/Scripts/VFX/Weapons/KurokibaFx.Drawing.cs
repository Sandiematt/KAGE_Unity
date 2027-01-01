using UnityEngine;

namespace Kage
{
    public sealed partial class KurokibaFx
    {
        static readonly Color Ink = KMath.Hex("#0d0809"), Hide = KMath.Hex("#3b241f"), Rim = KMath.Hex("#8a4a2c"),
            Ember = KMath.Hex("#f2601a"), Hot = KMath.Hex("#ffb765"), Ivory = KMath.Hex("#f6e4bd"), Ash = KMath.Hex("#6e5a50"), Bone = KMath.Hex("#d9d4cf");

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
        /// The swing: a horn laid along the way the edge came. Its outer side is that way, it comes thin out of the edge, is broad just behind it, and draws in to the point.
        /// </summary>
        void Horn(Ribbon r, int from, int to, float width, float longest) => Wake(r, from, to, width, longest, Ember, true);

        /// <summary>The same for the back of the head: short and dull, without an ember.</summary>
        void Butt(Ribbon r, int from, int to, float width, float longest) => Wake(r, from, to, width, longest, Rim, false);

        /// <summary>Rising Edge: from behind his heel along the deck and up through the foe, the whole way in one horn, and a few sparks where the edge scraped.</summary>
        void Rise(Ribbon r, MoveDef m, int frame)
        {
            int from = m.hits[0].from - 3;
            Wake(r, from, m.hits[0].to + 6, .25f, 4.2f, Ember, true, true);
            if (frame < from || frame > m.hits[0].from + 2) return;
            // where the edge lay when it began to scrape
            Vector2 lay = path[0].tip;
            for (int i = 1; i < count && path[i].frame >= from; i++) lay = path[i].tip;
            for (int i = 0; i < 4; i++)
            {
                float age = (frame - from - i * .8f) / 4f;
                if (age <= 0f || age >= 1f) continue;
                Vector2 way = new(Facing * (.9f + .25f * i), 1.3f - .2f * i - 1.9f * age);
                Vector2 p = new(lay.x + Facing * (.34f * i + .5f * age), Kage.Floor + .05f + (1.05f - .12f * i) * age * (1f - age));
                Lens(r, p - Axis(way) * .15f, p + Axis(way) * .08f, 0f, .028f * (1.2f - age), .7f, i % 2 == 0 ? Bright : Ember, 1f - age * age);
            }
        }

        /// <summary>
        /// The way of the edge for a stroke that comes from behind him, newest first, into <see cref="arc"/>. Between two drawings it may go half round him, and that way leads along the deck
        /// and up in front (<see cref="Vfx.RareWeaponFx.Swept"/> takes so wide a turn for his turning round).
        /// </summary>
        int Scraped(int from)
        {
            int n = 0;
            for (int i = 0; i < count && path[i].frame >= from; i++)
            {
                Vector2 old = path[i].tip;
                if (i == 0) { arc[n++] = old; continue; }
                Vector2 now = path[i - 1].tip, a = now - path[i - 1].grip, b = old - path[i].grip;
                if ((now - old).sqrMagnitude < .0002f) continue;
                float turn = Vector2.SignedAngle(a, b);
                bool under = Mathf.Abs(turn) > 100f;
                int steps = under ? 26 : 6;
                for (int k = 1; k <= steps && n < arc.Length; k++)
                {
                    float u = k / (float)steps;
                    if (!under) { arc[n++] = Vector2.Lerp(path[i - 1].grip, path[i].grip, u) + KMath.Rot(Axis(a), turn * u) * Mathf.Lerp(a.magnitude, b.magnitude, u); continue; }
                    float q = u * Mathf.PI * .5f;
                    arc[n++] = new Vector2(Mathf.Lerp(old.x, now.x, Mathf.Pow(Mathf.Max(0f, Mathf.Cos(q)), .6f)), Mathf.Lerp(now.y, Mathf.Max(old.y, Kage.Floor + .05f), Mathf.Pow(Mathf.Sin(q), .6f)));
                }
            }
            return n;
        }

        void Wake(Ribbon r, int from, int to, float width, float longest, Color edge, bool sharp, bool scraped = false)
        {
            int f = path[0].frame;
            // once it has struck, the mark on the foe is what counts. A blow from below strikes at the start of its way: its horn goes up with it to the end of the window (six frames before to)
            if (_struck >= from) to = Mathf.Min(to, Mathf.Max(_struck + 3, to - 5));
            if (f < from || f > to) return;
            int n = scraped ? Scraped(from) : Swept(from - 1, false);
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
            for (int pass = 0; pass < 3; pass++)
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
                    float w = width * Mathf.Pow(1f - t, sharp ? .85f : 1.15f) * Mathf.Min(1f, .1f + t * 5.5f) * Mathf.Min(1f, (b - t) * 7f + .02f);     // it swells out of the edge and leaves the head of the axe to be seen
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

        /// <summary>The way home while it has caught nobody: one line from where the edge had got to, to the beard.</summary>
        void Home(Ribbon r, Vector2 beard)
        {
            Vector2 near = Lip(beard);
            if ((_far - near).magnitude > .16f) Bitten(r, _far, near, .05f * Facing, .04f, .8f, 0f, 1f);
        }

        /// <summary>It holds: one taut line from the beard to his belt, as long as there is haft to bring home. It trembles, it does not bend.</summary>
        void Taut(Ribbon r, Vector2 beard, float left)
        {
            Vector2 hips = new(Kage.Pos.x + .2f * Facing, Kage.Floor + 1.14f), from = beard + new Vector2(.1f * Facing, -.04f), way = hips - from;
            if (way.magnitude < .2f || left <= .03f) return;
            Bitten(r, from, from + way * .86f, .012f * Mathf.Sin(path[0].frame * 2.4f), .07f * left, .2f, path[0].frame < KurokibaMoves.HookBack + 3 ? 1f : 0f, left);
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

        /// <summary>It landed, and a press may follow: the inside of the beard is one thin hot edge until he is back in his stance.</summary>
        void Lit(Ribbon r, Vector2 lead, Vector2 beard, int frame, int total)
        {
            var (haft, down) = Head(lead, beard);
            float left = 1f - Smooth(total - 8f, total, frame), beat = 1f + .16f * Mathf.Sin(frame * .9f);
            Lens(r, beard + haft * .05f - down * .08f, beard - haft * .2f + down * .02f, .06f * Facing, .017f * beat, .4f, Ember, left);
        }

        /// <summary>Before the hook, while a foe stands where it would get him: an ember breathes along the blade, from the beard to its lip. It is the only light on the axe at rest.</summary>
        void Hungry(Ribbon r, Vector2 lead, Vector2 tip)
        {
            Vector2 haft = Axis(tip - lead), down = Across(haft) * -Facing;
            float beat = .75f + .25f * Mathf.Sin(Time.time * 7f);
            Vector2 lip = tip + haft * .03f + down * .12f, back = tip - haft * .4f + down * .1f;
            Tusk(r, lip, back, .12f * Facing, .105f * (.7f + .3f * beat), 0f, 1f, Hot, .55f + .45f * beat);
            Tusk(r, lip, Vector2.Lerp(lip, back, .7f), .1f * Facing, .034f * beat, 0f, 1f, Ivory, beat);
        }

        /// <summary>The edge in the deck: two slivers torn out of it, low, the longer one on ahead, and nothing else.</summary>
        void Riven(Vector2 at, float size)
        {
            Beat("Kurokiba riven", 8, (r, u) =>
            {
                float grown = .6f + .4f * Out(Mathf.Clamp01(u / .3f)), gone = Smooth(.4f, 1f, u);
                for (int s = -1; s <= 1; s += 2)
                {
                    float way = s * Facing, reach = size * (s > 0 ? 1f : .6f);
                    Vector2 root = at + new Vector2(way * size * .06f, .02f), tip = root + new Vector2(way * reach * .85f, reach * .36f) * grown;
                    Bitten(r, Vector2.Lerp(root, tip, gone * .8f), tip, -.09f * reach * way, .062f * reach * (1f - .7f * gone), .3f, 0f, 1f);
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
            float left = 1f - Smooth(6f, 10f, frame), grown = .45f + .55f * Out(Mathf.Clamp01(frame / 4f)), reach = Mathf.Abs(foe.Pos.x - hand.x) + .06f;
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
        static Color Bright => GameFeel.reduceFlash ? Ember : Hot;

        /// <summary>A sliver, pointed at both ends and broadest at <paramref name="peak"/> of its length.</summary>
        static void Lens(Ribbon r, Vector2 a, Vector2 b, float bow, float width, float peak, Color c, float fade)
        {
            if (width < .002f || fade <= .02f) return;
            Vector2 span = b - a, n = Across(Axis(span));
            const int steps = 16;
            c = Faded(c, fade);
            r.Break();
            for (int i = 0; i <= steps; i++)
            {
                float s = i / (float)steps, w = width * (s < peak ? Mathf.Sin(Mathf.PI * .5f * s / peak) : Mathf.Cos(Mathf.PI * .5f * (s - peak) / (1f - peak)));
                Vector2 p = a + span * s + n * (bow * 4f * s * (1f - s)), side = Across(Axis(span + n * (bow * 4f * (1f - 2f * s))));
                r.Add(p - side * w, p + side * w, c, c);
            }
        }

        /// <summary>The bite of the edge: a sliver with a black rim, ember in it, and while <paramref name="heat"/> lasts an ivory core.</summary>
        static void Bitten(Ribbon r, Vector2 a, Vector2 b, float bow, float width, float peak, float heat, float fade)
        {
            Lens(r, a, b, bow, width, peak, Ink, fade);
            Vector2 d = b - a;
            Lens(r, a + d * .05f, b - d * .05f, bow * .9f, width * .64f, peak, Ember, fade);
            Lens(r, a + d * .12f, b - d * .1f, bow * .78f, width * .36f, peak, Bright, fade);
            if (!GameFeel.reduceFlash) Lens(r, a + d * .16f, b - d * .14f, bow * .7f, width * .22f * heat, peak, Ivory, fade);
        }

        /// <summary>
        /// The edge goes in: one bite that goes on from the horn, out of the drawn edge, in the way the edge is going. Its tail follows its point out. It never goes into the deck.
        /// </summary>
        void Gash(Vector2 at, Vector2 dir, float size, bool[] held = null)
        {
            Vector2 d = Axis(dir);
            float bow = .06f * size * Facing, floor = Kage.Floor + .04f;
            bool placed = held != null;                             // the beard goes home, not on
            Beat("Kurokiba gash", 8, (r, u) =>
            {
                if (held != null && held[0]) return;                // the hook holds: the taut line is there instead
                if (!placed)
                {
                    // the drawing of the blow is on show only now
                    placed = true;
                    if (count > 0 && (path[0].tip - at).sqrMagnitude < .8f)
                    {
                        Vector2 haft = Axis(path[0].tip - path[0].grip), on = Across(haft);
                        if (Vector2.Dot(on, d) < 0f) on = -on;
                        at = path[0].tip;
                        d = Axis(on + haft * .3f);
                    }
                }
                float grown = .7f + .3f * Out(Mathf.Clamp01(u / .25f)), gone = Smooth(.35f, 1f, u);
                Vector2 a = at - d * (size * Mathf.Lerp(.24f, -.4f, gone)), b = at + d * (size * .76f * grown);
                if (b.y < floor && b.y < a.y) b = Vector2.Lerp(a, b, Mathf.Clamp01((a.y - floor) / (a.y - b.y)));
                Bitten(r, a, b, bow * (1f - gone), .078f * size * (1f - .75f * gone), .42f, 1f - Smooth(.2f, .45f, u), 1f);
            });
        }

        /// <summary>Iron or a boot, no edge: one dull front, nearly straight, goes off the way of the blow, away from him.</summary>
        void Knock(Vector2 at, Vector2 dir, float size)
        {
            Vector2 d = Axis(Axis(dir) + Vector2.right * (Facing * .9f)), n = Across(d);
            Beat("Kurokiba knock", 8, (r, u) =>
            {
                float gone = Smooth(.3f, 1f, u), half = size * (.4f + .14f * Out(u)), w = .085f * size * (1f - .85f * gone);
                Vector2 c = at + d * (size * (.16f + .3f * Out(u))), a = c - n * half, b = c + n * half;
                float bow = -.1f * size;
                Lens(r, a, b, bow, w, .5f, Ink, 1f);
                Lens(r, a, b, bow, w * .62f, .5f, Ash, 1f);
                if (u < .3f && !GameFeel.reduceFlash) Lens(r, a, b, bow, w * .26f, .5f, Bone, 1f);
            });
        }

        /// <summary>The haft, a fist or a boot goes out through the air: one dull line behind it.</summary>
        void Shove(Vector2 at, Vector2 dir, float size)
        {
            Vector2 d = Axis(dir);
            Beat("Kurokiba shove", 6, (r, u) =>
            {
                Vector2 a = at - d * (size * (1f - .7f * u)), b = at + d * (.08f * size);
                Lens(r, a, b, .02f * Facing, .05f * size * (1f - u), .8f, Ink, 1f);
                Lens(r, a, b, .02f * Facing, .03f * size * (1f - u), .8f, Ash, 1f);
            });
        }

        /// <summary>On a guard the edge skids off: one short bite back up the way it came, going dull.</summary>
        void Glance(Vector2 at, Vector2 dir, float size)
        {
            Vector2 d = Axis(dir), back = Axis(-d * .8f + new Vector2(-Facing * .5f, 1f));
            Beat("Kurokiba glance", 7, (r, u) =>
            {
                float gone = Smooth(.3f, 1f, u);
                Bitten(r, at + back * (size * .4f * gone), at + back * (size * (.34f + .22f * Out(u))), -.05f * Facing * size, .06f * size * (1f - .8f * gone), .3f, 0f, 1f);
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
