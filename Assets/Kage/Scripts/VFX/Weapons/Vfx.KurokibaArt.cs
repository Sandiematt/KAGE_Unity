using UnityEngine;

namespace Kage
{
    /// <summary>One boar's tusk: a single bend from its broad root past <see cref="knee"/> to its point. <see cref="half"/> is half its width where it is broadest, metres.</summary>
    internal struct KurokibaHorn
    {
        internal Vector2 root, knee, tip;
        internal float half;

        internal KurokibaHorn(Vector2 root, Vector2 knee, Vector2 tip, float half) => (this.root, this.knee, this.tip, this.half) = (root, knee, tip, half);

        internal readonly Vector2 At(float s) => root * ((1f - s) * (1f - s)) + knee * (2f * s * (1f - s)) + tip * (s * s);
        /// <summary>Across it at s, toward the outside of the bend.</summary>
        internal readonly Vector2 Out(float s)
        {
            Vector2 d = (knee - root) * (1f - s) + (tip - knee) * s;
            d = d.sqrMagnitude > 1e-8f ? d.normalized : Vector2.up;
            Vector2 span = tip - root, bend = knee - root;
            return new Vector2(-d.y, d.x) * (span.x * bend.y - span.y * bend.x >= 0f ? 1f : -1f);
        }
        /// <summary>Half its width at s: full a little past the root, then drawn out to the point.</summary>
        internal readonly float Half(float s) => half * Mathf.Min(1f, .74f + 1.7f * s) * Mathf.Pow(Mathf.Max(0f, 1f - s), .72f);
    }

    /// <summary>The ember along the blade of the axe. The art says how hot; over 1 it has a pale core.</summary>
    internal sealed class KurokibaBlade
    {
        internal float heat, seen, now, left = -1f;
        internal void Leave() { if (left < 0f) left = now; }
    }

    /// <summary>
    /// The snare of <see cref="BoarsSnareArt"/>: two tusks that shut behind the foe, the one that pushes it along and the one under its heels. It goes by the art's own frame.
    /// </summary>
    internal sealed class KurokibaSnare
    {
        /// <summary>The frame of the art, and where the foe is on it.</summary>
        internal float frame, x;
        /// <summary>From Kage to the foe, its size, and where the snare was laid.</summary>
        internal float side, tall, from;
        internal float now, left = -1f;
        internal void Leave() { if (left < 0f) left = now; }
    }

    /// <summary>The great tusk of the last blow. It stands until the art lets it cool.</summary>
    internal sealed class KurokibaFang
    {
        internal KurokibaHorn horn;
        internal float now, cools = -1f, left = -1f;
        internal void Cool() { if (cools < 0f) cools = now; }
        internal void Leave() { if (left < 0f) left = now; }
    }

    /// <summary>
    /// Boar's Snare in pictures (docs/weapon-vfx/kurokiba.md): one shape and no other, a thick curved horn with one point. Black at the rim, hide inside, an ember along the outside of its bend and
    /// ivory where it is worn. Nothing in it is a block, a column, a ring or a thin crescent.
    /// </summary>
    public partial class Vfx
    {
        static readonly Color KurokibaInk = KMath.Hex("#0d0809"), KurokibaHide = KMath.Hex("#3b241f"), KurokibaUnder = KMath.Hex("#23130f"), KurokibaEmber = KMath.Hex("#f2601a"),
            KurokibaHot = KMath.Hex("#ffb765"), KurokibaIvory = KMath.Hex("#f6e4bd"), KurokibaBone = KMath.Hex("#b18d62"), KurokibaAsh = KMath.Hex("#6e5a50");

        const float KurokibaFrame = 1f / 60f, KurokibaGoes = 6f * KurokibaFrame;
        /// <summary>What is left of an added light where flashes are reduced.</summary>
        static float KurokibaLight => GameFeel.reduceFlash ? .35f : 1f;
        static float KurokibaKeep(float now, float left) => left < 0f ? 1f : 1f - (now - left) / KurokibaGoes;

        // =====================================================================================
        //  THE TUSK
        // =====================================================================================
        /// <summary>
        /// One tusk, the stretch <paramref name="from"/> to <paramref name="to"/> of it (0 at the root): it grows out of its root, and goes from there or back into it. <paramref name="heat"/>: 0 is a
        /// dead edge, 1 an ember, 2 has a pale core. <paramref name="bone"/>: 0 is hide, 1 ivory. <paramref name="until"/>: only the part before this is drawn, cut straight, to lie over the rest.
        /// </summary>
        static void KurokibaTusk(Ribbon rib, in KurokibaHorn h, float from, float to, float heat, float bone = 0f, float fade = 1f, float until = 1f)
        {
            if (to - from < .02f || h.half < .003f || fade <= .02f) return;
            float rim = .012f + .07f * h.half;
            Color under = Color.Lerp(KurokibaUnder, KurokibaBone, bone), edge = Color.Lerp(KurokibaAsh, KurokibaEmber, heat);
            KurokibaPass(rib, h, from, to, until, 0f, 1f, -1f, 1f, rim, KurokibaInk.WithA(fade));
            KurokibaPass(rib, h, from, to, until, 0f, .985f, -.84f, .7f, 0f, Color.Lerp(KurokibaHide, KurokibaIvory, bone).WithA(fade));
            KurokibaPass(rib, h, from, to, until, 0f, .95f, -.84f, -.36f, 0f, under.WithA(fade));
            KurokibaMarks(rib, h, from, Mathf.Min(to - .06f, until), bone, fade);
            KurokibaPass(rib, h, from, to, until, .02f, .97f, .42f, .9f, 0f, edge.WithA(fade));
            if (heat > .35f) KurokibaPass(rib, h, from, to, until, .05f, .9f, .56f, .78f, 0f, (GameFeel.reduceFlash ? KurokibaEmber : KurokibaHot).WithA(fade * Mathf.Clamp01(heat)));
            if (heat > 1f && !GameFeel.reduceFlash) KurokibaPass(rib, h, from, to, until, .06f, .8f, .3f, .7f, 0f, KurokibaIvory.WithA(fade * Mathf.Clamp01(heat - 1f)));
        }

        /// <summary>One band along it, from <paramref name="inner"/> to <paramref name="outer"/> of half its width, the outside of the bend being 1. Never under the deck.</summary>
        static void KurokibaPass(Ribbon rib, in KurokibaHorn h, float from, float to, float until, float a, float b, float inner, float outer, float rim, Color c)
        {
            const int Steps = 26;
            float s0 = Mathf.Max(from, a), s1 = Mathf.Min(Mathf.Min(to, b), until);
            if (s1 - s0 < .005f) return;
            rib.Break();
            for (int i = 0; i <= Steps; i++)
            {
                float s = Mathf.Lerp(s0, s1, i / (float)Steps), ends = KurokibaEnds(s, from, to), w = h.Half(s) * ends;
                Vector2 p = h.At(s), n = h.Out(s);
                rib.Add(KurokibaUp(p + n * (w * inner - rim * ends)), KurokibaUp(p + n * (w * outer + rim * ends)), c, c);
            }
            rib.Break();
        }

        /// <summary>Where it has only just grown to, or is gone from, it is as pointed as it is at its point. A whole root is blunt.</summary>
        static float KurokibaEnds(float s, float from, float to) => Mathf.Min(1f, (to - s) * 5f) * Mathf.Min(1f, from > 0f ? .05f + (s - from) * 5f : .62f + s * 6f);

        static Vector2 KurokibaUp(Vector2 p) => new(p.x, Mathf.Max(-.02f, p.y));

        /// <summary>The rings of its growth, close to the root, and the flecks where it is worn.</summary>
        static void KurokibaMarks(Ribbon rib, in KurokibaHorn h, float from, float to, float bone, float fade)
        {
            Color ring = Color.Lerp(KurokibaInk, KurokibaBone, bone * .8f).WithA(.75f * fade);
            for (int i = 0; i < 4; i++)
            {
                float s = .05f + .05f * i, thick = .0055f - .0007f * i;
                if (s < from + .05f || s > to) continue;
                float w = h.Half(s) * KurokibaEnds(s, from, 1f);
                rib.Break();
                for (int k = 0; k <= 3; k++)
                {
                    float across = Mathf.Lerp(-.84f, .4f, k / 3f), at = s + .016f * (1f - across * across);
                    Vector2 n = h.Out(at) * (w * across);
                    rib.Add(KurokibaUp(h.At(at - thick) + n), KurokibaUp(h.At(at + thick) + n), ring, ring);
                }
                rib.Break();
            }
            Color fleck = Color.Lerp(KurokibaIvory, KurokibaHide, bone * .75f).WithA(.85f * fade);
            for (int i = 0; i < 7; i++)
            {
                float s = .17f + .095f * i;
                if (s < from + .08f || s > to) continue;
                float w = h.Half(s), across = Mathf.Lerp(-.55f, .25f, KMath.Hash(41 + 13 * i)), size = .11f + .1f * KMath.Hash(77 + 7 * i);
                Vector2 n = h.Out(s), d = new(n.y, -n.x), p = h.At(s) + n * (w * across);
                KurokibaChip(rib, p, d * (w * size * 1.9f), n * (w * size * .42f), fleck);
            }
        }

        static void KurokibaChip(Ribbon rib, Vector2 p, Vector2 along, Vector2 across, Color c)
        {
            rib.AddTriangle(p - along, p + across, p + along, c, c, c);
            rib.AddTriangle(p - along, p + along, p - across, c, c, c);
        }

        /// <summary>The light its edge throws: clear toward both sides, strongest on the ember.</summary>
        static void KurokibaGlow(Ribbon rib, in KurokibaHorn h, float from, float to, float wide, float alpha)
        {
            alpha *= KurokibaLight;
            if (alpha <= .01f || to - from < .03f) return;
            const int Steps = 18;
            for (int pass = 0; pass < 2; pass++)
            {
                rib.Break();
                for (int i = 0; i <= Steps; i++)
                {
                    float s = Mathf.Lerp(from, Mathf.Min(to, .97f), i / (float)Steps), ends = KurokibaEnds(s, from, to), w = h.Half(s) * ends;
                    Vector2 n = h.Out(s), on = h.At(s) + n * (w * .66f);
                    Color lit = KurokibaEmber.WithA(alpha * Mathf.Min(1f, 7f * (s - from)) * ends);
                    rib.Add(KurokibaUp(on), KurokibaUp(on + n * ((pass == 0 ? 1f : -.6f) * (w * .5f + wide * ends))), lit, KurokibaEmber.WithA(0f));
                }
                rib.Break();
            }
        }

        /// <summary>A handle's drawing: it goes on while <paramref name="build"/> says so, and is not hurried by the art's let-go. Its clock is in seconds.</summary>
        void KurokibaHolds(string name, Material mat, int order, bool real, System.Func<Ribbon, float, bool> build)
        {
            const float Most = 12f;
            OwnedByNobody(() =>
            {
                DynFx fx = null;
                fx = Dyn(name, mat, order, Most, real, (rib, u) => { if (!build(rib, u * Most) && fx != null) fx.life = Mathf.Min(fx.life, fx.t); });
            });
        }

        // =====================================================================================
        //  THE BLADE
        // =====================================================================================
        /// <summary>The ember along the edge of the drawn axe, out until the art heats it.</summary>
        internal KurokibaBlade KurokibaBladeWakes(Fighter f)
        {
            var blade = new KurokibaBlade();
            KurokibaHolds("KurokibaBlade", MeshKit.Alpha, Order + 16, false, (rib, now) => KurokibaBladeDraw(rib, f, blade, now, false));
            KurokibaHolds("KurokibaBladeLight", AddHDR(1.3f), Order + 17, false, (rib, now) => KurokibaBladeDraw(rib, f, blade, now, true));
            return blade;
        }

        static bool KurokibaBladeDraw(Ribbon rib, Fighter f, KurokibaBlade blade, float now, bool light)
        {
            if (!light)
            {
                blade.seen = Mathf.MoveTowards(blade.seen, blade.heat, (now - blade.now) * 9f);
                blade.now = now;
            }
            float keep = KurokibaKeep(now, blade.left), heat = blade.seen * keep;
            if (keep <= 0f || f == null || f.rig == null) return false;
            if (heat < .06f) return true;
            Vector2 lead = f.SeenWeapon(0f), edge = f.SeenWeapon(1f), haft = edge - lead;
            if (haft.sqrMagnitude < .09f) return true;                                  // drawn end on
            haft = haft.normalized;
            Vector2 down = new Vector2(-haft.y, haft.x) * -f.facing;
            float beat = 1f + .05f * Mathf.Sin(now * 9f);
            var horn = new KurokibaHorn(edge + haft * .03f + down * .12f, edge - haft * .2f + down * .27f, edge - haft * .44f + down * .1f, .052f * Mathf.Min(1.25f, .5f + .5f * heat) * beat);
            if (light) KurokibaGlow(rib, horn, 0f, 1f, .09f, .34f * Mathf.Min(1.3f, heat));
            else KurokibaTusk(rib, horn, 0f, Mathf.Min(1f, .35f + heat), Mathf.Min(1.6f, heat + .2f));
            return true;
        }

        // =====================================================================================
        //  THE SNARE
        // =====================================================================================
        /// <summary>Two tusks as tall as the foe and more grow out of the deck on either side of x, and do what the frames of the art say. They stand behind both fighters; what ploughs is before them.</summary>
        internal KurokibaSnare KurokibaSnares(Fighter f, float x, float side, float tall)
        {
            var snare = new KurokibaSnare { frame = BoarsSnareArt.Rouse, x = x, from = x, side = side, tall = tall };
            int back = BehindBoth(f, 44);
            KurokibaHolds("KurokibaFurrow", MeshKit.Alpha, back - 2, false, (rib, now) => { snare.now = now; return KurokibaFurrow(rib, snare); });
            KurokibaHolds("KurokibaJawsLight", AddHDR(1.3f), back - 1, false, (rib, now) => KurokibaJaws(rib, snare, now, true));
            KurokibaHolds("KurokibaJaws", MeshKit.Alpha, back, false, (rib, now) => KurokibaJaws(rib, snare, now, false));
            KurokibaHolds("KurokibaPlough", MeshKit.Alpha, Order + 12, false, (rib, now) => KurokibaPlough(rib, snare, now, false));
            KurokibaHolds("KurokibaPloughLight", AddHDR(1.5f), Order + 13, false, (rib, now) => KurokibaPlough(rib, snare, now, true));
            return snare;
        }

        static bool KurokibaJaws(Ribbon rib, KurokibaSnare s, float now, bool light)
        {
            const float Drag = BoarsSnareArt.Drag, Home = BoarsSnareArt.Home, Snap = BoarsSnareArt.Snap;
            float keep = KurokibaKeep(now, s.left), f = s.frame;
            if (keep <= 0f || f >= Home + 9f) return false;
            float t = f - Snap;
            // up and open, a breath, then shut in three frames and a shiver in the teeth of it
            float grown = KMath.Apply(Ease.OutCubic, (f - BoarsSnareArt.Rouse + 1f) / 10f), shut = KMath.Apply(Ease.InQuad, 1f + t / 4f);
            if (t > 0f) shut += .07f * Mathf.Sin(t * 1.9f) * Mathf.Exp(-t * .3f);
            float heat = t < 0f ? .25f + .5f * grown : Mathf.Lerp(1.9f, .8f, Mathf.Clamp01((t - 2f) / 9f));
            for (int i = 0; i < 2; i++)
            {
                bool near = i == 1;                         // the one between them lets go as the drag begins
                float way = near ? -s.side : s.side, from = 0f, to = grown, x = s.from, lean = 0f;
                if (near) to = Mathf.Min(to, 1f - KMath.Apply(Ease.InQuad, (f - Drag) / 7f));
                else if (f > Drag)
                {
                    x = s.x;
                    lean = .3f * Mathf.Clamp01((f - Drag) / 6f);
                    from = Mathf.SmoothStep(0f, 1f, (f - Home) / 9f);
                }
                var horn = KurokibaJaw(x, way, shut, lean, s.tall);
                horn.half *= keep;
                if (light) KurokibaGlow(rib, horn, from, to * keep, .16f, .3f * heat * keep);
                else KurokibaTusk(rib, horn, from, to * keep, heat);
            }
            return true;
        }

        /// <summary>One jaw, rooted <paramref name="way"/> of x. Open, its point leans out; shut, it has crossed the middle behind the foe's head. <paramref name="lean"/>: metres over toward the other side.</summary>
        static KurokibaHorn KurokibaJaw(float x, float way, float shut, float lean, float tall)
        {
            Vector2 foot = new(x + way * .98f * tall, 0f);
            Vector2 knee = Vector2.LerpUnclamped(new Vector2(1.15f, .95f), new Vector2(1.62f, 1.45f), shut), tip = Vector2.LerpUnclamped(new Vector2(2.15f, 1.75f), new Vector2(-.2f, 2.2f), shut);
            return new KurokibaHorn(foot, new Vector2(x + way * (knee.x * tall - lean * .5f), knee.y * tall), new Vector2(x + way * (tip.x * tall - lean), tip.y * tall), .24f * tall);
        }

        /// <summary>The blazing one: it lies under the foe's heels with its point where the drag began, and its bow wave curls up before them.</summary>
        static bool KurokibaPlough(Ribbon rib, KurokibaSnare s, float now, bool light)
        {
            const float Drag = BoarsSnareArt.Drag, Home = BoarsSnareArt.Home;
            float keep = KurokibaKeep(now, s.left), f = s.frame;
            if (keep <= 0f || f >= Home + 10f) return false;
            float run = Mathf.Abs(s.x - s.from);
            if (f <= Drag || run < .06f) return true;
            float over = Mathf.SmoothStep(0f, 1f, (f - Home) / 10f), swell = Mathf.Clamp01(run / .3f) * keep, heat = Mathf.Lerp(1.9f, .6f, over);
            float heel = s.x + s.side * .1f;
            var trail = new KurokibaHorn(new Vector2(heel, .07f), new Vector2(Mathf.Lerp(heel, s.from, .45f), .36f * swell), new Vector2(s.from + s.side * .5f, .03f), .15f * swell);
            var wave = new KurokibaHorn(new Vector2(heel, .03f), new Vector2(s.x - s.side * .6f, -.02f), new Vector2(s.x - s.side * .56f, .58f * swell), .11f * swell);
            if (light)
            {
                KurokibaGlow(rib, trail, over, 1f, .15f, .5f * (1f - over) * keep);
                KurokibaGlow(rib, wave, over, 1f, .12f, .45f * (1f - over) * keep);
                return true;
            }
            KurokibaTusk(rib, trail, over, 1f, heat);
            KurokibaTusk(rib, wave, over, 1f, heat);
            return true;
        }

        /// <summary>What it tears in the deck: one long low groove, alight and then dark.</summary>
        static bool KurokibaFurrow(Ribbon rib, KurokibaSnare s)
        {
            const float Drag = BoarsSnareArt.Drag, Home = BoarsSnareArt.Home;
            float keep = KurokibaKeep(s.now, s.left), f = s.frame;
            if (keep <= 0f || f >= Home + 40f) return false;
            if (f <= Drag || Mathf.Abs(s.x - s.from) < .06f && f < Home) return true;
            float gone = Mathf.SmoothStep(0f, 1f, (f - Home - 22f) / 18f), cool = Mathf.Clamp01((f - Home) / 24f);
            float end = f < Home + 1f ? s.x : s.from - s.side * (BoarsSnareArt.Cast - BoarsSnareArt.Close);        // the foe goes on, the groove does not
            var groove = new KurokibaHorn(new Vector2(end - s.side * .15f, .01f), new Vector2(Mathf.Lerp(end, s.from, .5f), .05f), new Vector2(s.from + s.side * .3f, .01f), .075f * keep * (1f - gone));
            KurokibaTusk(rib, groove, 0f, 1f, 1.3f * (1f - cool));
            return true;
        }

        // =====================================================================================
        //  BLOWS
        // =====================================================================================
        /// <summary>
        /// A tusk goes through the foe: out of its root to its point in <paramref name="grows"/> frames, and after it from the root on. <paramref name="real"/>: through the hit-stop of its blow.
        /// </summary>
        internal void KurokibaGore(Vector2 root, Vector2 knee, Vector2 tip, float half, int grows, float frames, Ease ease, bool real)
        {
            var horn = new KurokibaHorn(root, knee, tip, half);
            float leaves = Mathf.Lerp(grows, frames, .42f);
            static float White(float t) => 1f + Mathf.Clamp01(1.4f - t / 5f);
            Dyn("KurokibaGore", MeshKit.Alpha, Order + 26, frames * KurokibaFrame, real, (rib, u) =>
            {
                float t = u * frames;
                KurokibaTusk(rib, horn, Mathf.SmoothStep(0f, 1f, (t - leaves) / (frames - leaves)), Mathf.Lerp(.3f, 1f, KMath.Apply(ease, t / grows)), White(t));
            });
            Dyn("KurokibaGoreLight", AddHDR(1.4f), Order + 27, leaves * KurokibaFrame, real, (rib, u) =>
                KurokibaGlow(rib, horn, 0f, Mathf.Lerp(.3f, 1f, KMath.Apply(ease, u * leaves / grows)), .08f + .4f * horn.half, .4f * (1f - u)));
        }

        /// <summary>
        /// The way the edge came, as his moves have it: broad just behind the axe at <paramref name="edge"/>, its point back where the swing began, and it draws in to the edge. In real time.
        /// </summary>
        internal void KurokibaSwing(Vector2 edge, Vector2 over, Vector2 began, float half, float frames)
        {
            var horn = new KurokibaHorn(edge, over, began, half);
            Dyn("KurokibaSwing", MeshKit.Alpha, Order + 20, frames * KurokibaFrame, true, (rib, u) =>
                KurokibaTusk(rib, horn, 0f, 1f - KMath.Apply(Ease.InQuad, (u - .25f) / .75f), 1f + Mathf.Clamp01(1f - u * 3f)));
        }

        /// <summary>The edge in the deck: two low slivers torn out of it, the longer one on ahead. Their length is <paramref name="size"/> metres.</summary>
        internal void KurokibaRiven(Vector2 at, float way, float size)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float d = s * way, reach = size * (s > 0 ? 1f : .62f);
                KurokibaGore(at + new Vector2(d * .08f * size, 0f), at + new Vector2(d * reach * .85f, .02f), at + new Vector2(d * reach, .46f * reach), .11f * reach, 3, 15f + 5f * size, Ease.OutQuad, false);
            }
        }

        /// <summary>Flecks of ivory, hide and ember knocked off: they turn, fall and lie. <paramref name="way"/> is where they go, metres a second, <paramref name="spread"/> how far from it.</summary>
        internal void KurokibaFlecks(Vector2 at, Vector2 way, int count, float spread)
        {
            const float Frames = 34f, Falls = 9.5f;
            int seed = Random.Range(0, 900);
            Dyn("KurokibaFlecks", MeshKit.Alpha, Order + 28, Frames * KurokibaFrame, false, (rib, u) =>
            {
                float t = u * Frames * KurokibaFrame;
                for (int i = 0; i < count; i++)
                {
                    float a = KMath.Hash(seed + 7 * i), b = KMath.Hash(seed + 7 * i + 3), c = KMath.Hash(seed + 7 * i + 5), mine = .6f + .4f * c, k = t / (Frames * KurokibaFrame * mine);
                    if (k >= 1f) continue;
                    Vector2 v = way + KMath.Dir(a * 360f) * (spread * (.35f + .65f * b)), p = at + v * t + Vector2.down * (.5f * Falls * t * t);
                    float turn = a * 360f + (b - .5f) * 900f * t, size = (.028f + .034f * c) * (1f - k * k);
                    if (p.y < .03f) (p.y, turn) = (.03f, (b - .5f) * 24f);
                    Vector2 d = KMath.Dir(turn), n = new(-d.y, d.x);
                    KurokibaChip(rib, p, d * (size * 1.9f + .012f), n * (size * .62f + .01f), KurokibaInk);
                    KurokibaChip(rib, p, d * (size * 1.9f), n * (size * .62f), (i % 3) switch { 0 => Color.Lerp(KurokibaEmber, KurokibaAsh, k), 1 => KurokibaIvory, _ => KurokibaHide });
                }
            });
        }

        // =====================================================================================
        //  THE GREAT TUSK
        // =====================================================================================
        /// <summary>
        /// One tusk as tall as two men, out of the deck before his boots and through the foe at <paramref name="foe"/> (its feet): ivory, black at the rim and an ember on the outside of its bend. All
        /// of it lies behind the fighters but its root, which lies over the foe. It is whole in four frames of real time, and stands until <see cref="KurokibaFang.Cool"/>.
        /// </summary>
        internal KurokibaFang KurokibaGreatFang(Fighter f, Vector2 foe, float side, float tall)
        {
            Vector2 On(float ahead, float y) => foe + new Vector2(side * ahead, y) * tall;
            var fang = new KurokibaFang { horn = new KurokibaHorn(On(-.78f, .05f), On(1.38f, 1.25f), On(1.02f, 3.75f), .47f * tall) };
            int back = BehindBoth(f, 36);
            KurokibaHolds("KurokibaFangLight", AddHDR(1.5f), back, true, (rib, now) => { fang.now = now; return KurokibaFangDraw(rib, fang, 1f, true); });
            KurokibaHolds("KurokibaFang", MeshKit.Alpha, back + 1, true, (rib, now) => KurokibaFangDraw(rib, fang, 1f, false));
            KurokibaHolds("KurokibaFangRoot", MeshKit.Alpha, Order + 18, true, (rib, now) => KurokibaFangDraw(rib, fang, .215f, false));
            return fang;
        }

        static bool KurokibaFangDraw(Ribbon rib, KurokibaFang fang, float until, bool light)
        {
            const float Goes = 26f;
            float t = fang.now / KurokibaFrame, keep = KurokibaKeep(fang.now, fang.left), cool = fang.cools < 0f ? 0f : (fang.now - fang.cools) / (Goes * KurokibaFrame);
            if (keep <= 0f || cool >= 1f) return false;
            float to = Mathf.Lerp(.42f, 1f, KMath.Apply(Ease.OutCubic, (t + 1f) / 5f)), from = Mathf.SmoothStep(0f, 1f, (cool - .12f) / .88f);
            float heat = Mathf.Lerp(2f, 1f, (t - 5f) / 14f) * (1f - .8f * Mathf.Clamp01(cool * 2f));
            var horn = fang.horn;
            horn.half *= keep * (1f + .16f * Mathf.Clamp01(1f - Mathf.Abs(t - 3f) / 4f));       // it swells as it goes through
            if (light)
            {
                KurokibaGlow(rib, horn, from, to, .55f, .55f * Mathf.Min(1.5f, heat) * keep * (1f - cool));
                return true;
            }
            KurokibaTusk(rib, horn, from, to, heat, 1f, 1f, until);
            return true;
        }
    }
}
