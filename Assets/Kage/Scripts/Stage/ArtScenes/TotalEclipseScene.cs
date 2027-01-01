using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The sky Total Eclipse is fought under (<see cref="TotalEclipseArt"/>), cut out of flat paper: to the left an indigo night with its stars and a giant silver crescent, to the right a sky of burnt
    /// obsidian and amber with a feathered crescent of the sun. Between the two sheets stands a seam of twilight. With every blow the sheets slide nearer and the crescents turn towards each other, until
    /// both arcs lie in one ring overhead. The last blow shuts it: one black disc, a corona as thin as a hair with a single bead on it, and the light of a sunset all along the horizon. It does not burst:
    /// it hangs there and the sky is taken away.
    /// <para>It is laid out by the screen and not by the stage, so that the two crescents are in sight however near the camera is. One unit is half the height of the view.</para>
    /// </summary>
    public sealed class TotalEclipseScene : ArtScene
    {
        public override string WeaponId => "nisshoku";
        protected override float OpenSeconds => .42f;
        protected override float CloseSeconds => _kill ? 2f : 1.3f;

        /// <summary>The middle of the ring, its outer edge, and how wide the seam is before the first blow.</summary>
        const float High = .4f, R = .4f, Seam = .74f;
        const float Wide = 3.4f, Over = 1.7f, Under = -2.2f;       // as far as the paper goes

        static readonly Color Twilight = KMath.Hex("#b5788f"), Rose = KMath.Hex("#e9b9a6"), Dusk = KMath.Hex("#2a1830"), Black = KMath.Hex("#07060f");

        /// <summary>One side of the sky: its flat bands from the horizon up, the two sheets that look out from under it, and its cut edge.</summary>
        readonly struct Side
        {
            public readonly float way;
            public readonly Color[] sky;
            public readonly Color under, deeper, rim, cloud, lit, far, near, ground, edge;
            public Side(float way, string[] c)
            {
                this.way = way;
                sky = new Color[5];
                for (int i = 0; i < 5; i++) sky[i] = KMath.Hex(c[i]);
                (under, deeper, rim, cloud, lit) = (KMath.Hex(c[5]), KMath.Hex(c[6]), KMath.Hex(c[7]), KMath.Hex(c[8]), KMath.Hex(c[9]));
                (far, near, ground, edge) = (KMath.Hex(c[10]), KMath.Hex(c[11]), KMath.Hex(c[12]), KMath.Hex(c[13]));
            }
        }

        static readonly Side Moonside = new(-1f, new[] { "#55669f", "#3a4785", "#283268", "#1a204b", "#0f1231", "#4b4782", "#7c6394", "#dfe8ff", "#212a5c", "#8496cc", "#34407c", "#262e62", "#12152f", "#7f90cc" });
        static readonly Side Sunside = new(1f, new[] { "#b8661f", "#8e4317", "#5f2912", "#371710", "#1b0d10", "#84422f", "#a65f58", "#ffcf7a", "#34160f", "#cf7a2a", "#74331a", "#4d2013", "#1c0d0b", "#d07a2c" });

        static readonly float[] Bands = { Under, -.34f, -.02f, .34f, .74f, Over };

        readonly List<Mesh> _made = new();
        Transform _all, _sky, _left, _right, _dark, _glow, _arcs, _moon, _sun, _shut;
        readonly Transform[] _lands = new Transform[3];
        Ribbon _air, _glints;
        float _near, _speed, _target, _struck, _closing, _drift;
        bool _kill;

        // =========================================================================================== built once
        protected override void Build()
        {
            _all = Node("Paper", Root);
            _sky = Node("Sky", _all);
            Middle();
            _left = Sheet(Moonside, -984);
            _right = Sheet(Sunside, -982);
            _air = new Ribbon("Stars and embers", _sky, MeshKit.Alpha, -976);
            _made.Add(_air.mesh);

            _dark = Node("Dark", _all);
            var dark = Drawn("Dark", _dark, -960);
            dark.Add(new Vector2(-Wide, Under), new Vector2(Wide, Under), Black, Black);
            dark.Add(new Vector2(-Wide, Over), new Vector2(Wide, Over), Black, Black);
            dark.End();
            _glow = Node("Sunset all round", _all);
            var glow = Drawn("Sunset", _glow, -956);
            foreach (var (y, c) in new[] { (-.05f, KMath.Hex("#ffb469").WithA(.95f)), (.07f, KMath.Hex("#f08a45").WithA(.82f)), (.24f, KMath.Hex("#a8476a").WithA(.5f)), (.52f, KMath.Hex("#3b2a68").WithA(0f)) })
                glow.Add(new Vector2(-Wide, y), new Vector2(Wide, y), c, c);
            glow.End();

            _arcs = Node("Crescents", _all);
            _moon = Node("Moon", _arcs);
            _sun = Node("Sun", _arcs);
            Crescents();
            _shut = Node("Shut", _all);
            Shut();
            _glints = new Ribbon("Glints", _all, Vfx.I != null ? Vfx.I.AddHDR(1.6f) : MeshKit.Additive, -940);
            _made.Add(_glints.mesh);

            _dark.gameObject.SetActive(false);
            _glow.gameObject.SetActive(false);
            _shut.gameObject.SetActive(false);
            Root.gameObject.AddComponent<Meshes>().made = _made;
        }

        // The meshes are made for this one art, and go with it.
        sealed class Meshes : MonoBehaviour
        {
            public List<Mesh> made;
            void OnDestroy() { if (made != null) foreach (var m in made) if (m != null) MeshKit.DestroySafe(m); }
        }

        static Transform Node(string name, Transform under)
        {
            var node = new GameObject(name).transform;
            node.SetParent(under, false);
            return node;
        }

        Ribbon Drawn(string name, Transform under, int order, Material mat = null)
        {
            var rib = new Ribbon(name, under, mat != null ? mat : MeshKit.Alpha, order);
            _made.Add(rib.mesh);
            rib.Begin();
            return rib;
        }

        static float H(int i, float seed) => Vfx.Hash(i, seed);

        /// <summary>The cut both sheets share, so that they fit when they meet. Straight where the land begins.</summary>
        static float Cut(float y) => (.06f * Mathf.Sin(y * 4.3f + .7f) + .018f * Mathf.Sin(y * 12.7f)) * KMath.Smooth01((y + .46f) / .3f);

        // The twilight in the gap: a rose sky that is palest down its middle, and its own strip of land.
        void Middle()
        {
            var rib = Drawn("Twilight", _sky, Back + 1);
            rib.Add(new Vector2(-Wide, Under), new Vector2(Wide, Under), Twilight, Twilight);
            rib.Add(new Vector2(-Wide, Over), new Vector2(Wide, Over), Twilight, Twilight);
            rib.Break();
            for (int i = 0; i <= 40; i++)
            {
                float y = Mathf.Lerp(Under, Over, i / 40f), x = Cut(y);
                rib.Add(new Vector2(x - .09f, y), new Vector2(x + .09f, y), Rose, Rose);
            }
            rib.End();
            _lands[2] = Node("Land", _sky);
            var land = Drawn("Ground", _lands[2], Back + 2);
            Flat(land, -Wide, Wide, .03f, 0f, KMath.Hex("#8a5570"));
            Flat(land, -Wide, Wide, 0f, Under, Dusk);
            land.End();
        }

        static void Flat(Ribbon rib, float x0, float x1, float top, float bottom, Color c)
        {
            rib.Break();
            rib.Add(new Vector2(x0, top), new Vector2(x1, top), c, c);
            rib.Add(new Vector2(x0, bottom), new Vector2(x1, bottom), c, c);
        }

        /// <summary>One sheet: the sky in flat bands up to its cut edge, clouds, and the land under it. Its edge lies on x = 0.</summary>
        Transform Sheet(Side s, int order)
        {
            var hold = Node(s.way < 0f ? "Night" : "Day", _sky);
            // two sheets look out from under this one, and go in under the other as they meet
            var below = Drawn("Under it", hold, order == -984 ? -987 : -986);
            Paper(below, s, .2f, s.deeper);
            Paper(below, s, .1f, s.under);
            below.End();

            var rib = Drawn("Bands", hold, order);
            for (int b = 0; b < 5; b++)
            {
                rib.Break();
                Color c = s.sky[b];
                for (int i = 0; i <= 12; i++) Row(Mathf.Lerp(Bands[b], Bands[b + 1], i / 12f), c);
                // each lies on the one above it, with a thin shadow
                if (b == 4) continue;
                rib.Break();
                Color shade = Color.Lerp(s.sky[b + 1], Black, .35f);
                Row(Bands[b + 1], shade);
                Row(Bands[b + 1] + .014f, shade);
            }
            // long cut clouds, lit from the side of their own light
            for (int i = 0; i < 9; i++)
            {
                float y = -.24f + 1.02f * H(i, 4f + s.way), x = s.way * (.34f + 2f * H(i + 20, 4f + s.way)), w = .13f + .26f * H(i + 40, 4f), h = .012f + .02f * H(i + 60, 4f);
                Cloud(new Vector2(x, y + h * .5f), w, h, s.lit.WithA(.75f));
                Cloud(new Vector2(x, y), w, h, s.cloud);
            }
            // the cut edge catches the light
            rib.Break();
            for (int i = 0; i <= 60; i++)
            {
                float y = Mathf.Lerp(Under, Over, i / 60f);
                rib.Add(new Vector2(Cut(y) + s.way * .016f, y), new Vector2(Cut(y), y), s.rim, s.rim);
            }
            rib.End();

            var land = _lands[s.way < 0f ? 0 : 1] = Node("Land", hold);
            var hills = Drawn("Ridges", land, order == -984 ? -972 : -971);
            Ridge(hills, s, .17f, 3f, s.far);
            Ridge(hills, s, .09f, 8f, s.near);
            Flat(hills, 0f, s.way * Wide, .011f, 0f, s.edge);
            Flat(hills, 0f, s.way * Wide, 0f, Under, s.ground);
            for (int i = 1; i < 4; i++) Flat(hills, 0f, s.way * Wide, -.045f * i * i + .003f, -.045f * i * i - .003f, s.edge.WithA(.3f - .07f * i));
            hills.End();
            return hold;

            void Row(float y, Color c) => rib.Add(new Vector2(s.way * Wide, y), new Vector2(Cut(y), y), c, c);
            void Cloud(Vector2 at, float w, float h, Color c)
            {
                rib.Break();
                for (int j = 0; j <= 14; j++)
                {
                    float u = j / 14f, e = Mathf.Sin(Mathf.PI * u);
                    rib.Add(at + new Vector2((2f * u - 1f) * w, h * e), at + new Vector2((2f * u - 1f) * w, -h * .4f * e), c, c);
                }
            }
        }

        static void Paper(Ribbon rib, Side s, float out_, Color c)
        {
            rib.Break();
            for (int i = 0; i <= 40; i++)
            {
                float y = Mathf.Lerp(Under, Over, i / 40f);
                rib.Add(new Vector2(s.way * Wide, y), new Vector2(Cut(y * 1.1f + out_ * 2f) - s.way * out_, y), c, c);
            }
        }

        /// <summary>The night has round hills, the day splinters of black glass.</summary>
        static void Ridge(Ribbon rib, Side s, float high, float seed, Color c)
        {
            const int n = 46;
            rib.Break();
            for (int i = 0; i <= n; i++)
            {
                float x = Wide * i / n, y;
                if (s.way < 0f) y = high * (.62f + .26f * Mathf.Sin(x * 3.1f + seed) + .12f * Mathf.Sin(x * 7.3f + seed * 2f));
                else y = high * (i % 2 == 0 ? .28f + .2f * H(i, seed) : .62f + .6f * H(i, seed));
                rib.Add(new Vector2(s.way * x, y), new Vector2(s.way * x, -.01f), c, c);
            }
        }

        // The moon is the left half of the ring and the sun the right one, each a little more than a half, so that their horns pass each other.
        void Crescents()
        {
            var moon = Drawn("Silver", _moon, -950);
            var pen = new NisshokuArtPen(moon, 1f, -99f);
            pen.Moon(Vector2.zero, R, 78f, 282f, .17f, 1f);
            Color sea = KMath.Hex("#9fb0d8");
            foreach (var (deg, off, size) in new[] { (158f, .052f, .016f), (178f, .07f, .027f), (196f, .045f, .013f), (211f, .06f, .018f) }) pen.Disc(KMath.Dir(deg) * (R - off), size, sea);
            moon.End();
            var sun = Drawn("Gold", _sun, -949);
            pen = new NisshokuArtPen(sun, 1f, -99f);
            pen.Sun(Vector2.zero, R, -102f, 102f, .17f, .13f, 1f);
            sun.End();
        }

        void Shut()
        {
            var disc = Drawn("Disc", _shut, -946);
            var pen = new NisshokuArtPen(disc, 1f, -99f);
            pen.Disc(Vector2.zero, R + .02f, Black);
            pen.Hoop(Vector2.zero, R + .0235f, .0042f, Color.white, .1f);
            disc.End();
            var light = Drawn("Corona", _shut, -945, Vfx.I != null ? Vfx.I.AddHDR(1.7f) : MeshKit.Additive);
            // its own light, no wider than a hair's breadth more
            float k = NisshokuArtPen.Light;
            for (int side = 0; side < 2; side++)
            {
                light.Break();
                for (int i = 0; i <= 72; i++)
                {
                    Vector2 d = KMath.Dir(i * 5f);
                    Color c = NisshokuArtPen.Prism(.1f + i / 72f, .42f * k);
                    if (side == 0) light.Add(d * (R + .024f), d * (R + .05f), c, c.WithA(0f));
                    else light.Add(d * (R + .0205f), d * (R + .0265f), NisshokuArtPen.Pale.WithA(.5f * k), NisshokuArtPen.Pale.WithA(.5f * k));
                }
            }
            light.End();
        }

        // =========================================================================================== every frame
        protected override void Last()
        {
            _closing = 0f;
            _kill = !Fighter.ArtLive(Foe);
            _target = 1f;
            _struck = 1f;
        }

        protected override void Frame(float open, float dt)
        {
            float half = View.height > .1f ? View.height * .5f : 3f, aspect = View.height > .1f ? View.width / View.height : 1.78f, deck = -View.center.y / half;
            _all.localPosition = new Vector3(View.center.x, View.center.y, 0f);
            _all.localScale = new Vector3(half, half, 1f);
            _drift += dt;
            if (Closing) _closing += dt;
            Pull(dt);

            float apart = Mathf.Clamp01(1f - _near), air = Closing ? KMath.Smooth01(open * (_kill ? 2.4f : 2f)) : Mathf.Clamp01(open * 3f);
            // the two sheets are pushed in from the sides
            float come = Closing ? 0f : (1f - KMath.Apply(Ease.OutCubic, Mathf.Clamp01(open))) * (aspect + .4f), seam = Seam * .5f * apart + come;
            _left.localPosition = new Vector3(-seam, 0f, 0f);
            _right.localPosition = new Vector3(seam, 0f, 0f);
            foreach (var land in _lands) land.localPosition = new Vector3(0f, deck, 0f);
            Fade(_sky, air);

            float shut = Closing ? KMath.Smooth01(_closing / .12f) : 0f, dark = Closing ? Mathf.Lerp(.3f, .8f, KMath.Smooth01(_closing / .1f)) : .3f * KMath.Smooth01((_near - .8f) / .18f);
            Show(_dark, dark * air);
            _glow.localPosition = new Vector3(0f, deck, 0f);
            Show(_glow, Mathf.InverseLerp(.05f, .8f, dark) * air);

            // wide apart and leaning away from each other, then one ring
            float off = apart * Mathf.Min(aspect, 2f) * .6f + come;
            _moon.localPosition = new Vector3(-off, High - .07f * apart, 0f);
            _sun.localPosition = new Vector3(off, High + .05f * apart, 0f);
            _moon.localRotation = Quaternion.Euler(0f, 0f, -38f * apart);
            _sun.localRotation = Quaternion.Euler(0f, 0f, -34f * apart);
            float beat = 1f + .05f * _struck;
            _moon.localScale = _sun.localScale = new Vector3(beat, beat, 1f) * (1f - .12f * shut);
            Show(_arcs, air * (1f - shut));
            _shut.localPosition = new Vector3(0f, High, 0f);
            float stands = Closing ? KMath.Apply(Ease.OutBack, Mathf.Clamp01((_closing + .02f) / .16f)) : 0f;
            _shut.localScale = new Vector3(Mathf.Max(.01f, stands), Mathf.Max(.01f, stands), 1f);
            Show(_shut, Closing ? air : 0f);
            Stars(air, seam);
            Glints(air);
        }

        void Show(Transform what, float alpha)
        {
            bool on = alpha > .004f;
            if (what.gameObject.activeSelf != on) what.gameObject.SetActive(on);
            if (on) Fade(what, alpha);
        }

        /// <summary>The sky goes after the art's own progress, and snaps: a little past the place and back.</summary>
        void Pull(float dt)
        {
            if (!Closing && Kage != null && Kage.Art is TotalEclipseArt art && art.Progress > _target + .001f) (_target, _struck) = (art.Progress, 1f);
            _struck = Mathf.Max(0f, _struck - dt * 4.5f);
            float stiff = Closing ? 900f : 420f, damp = Closing ? 60f : 27f, step = Mathf.Min(dt, .05f) / 4f;
            for (int i = 0; i < 4; i++)
            {
                _speed += ((_target - _near) * stiff - _speed * damp) * step;
                _near += _speed * step;
            }
            if (_near > 1f) (_near, _speed) = (1f, 0f);         // there is nothing beyond totality
        }

        // Stars over the one sheet and embers over the other. They go with their sheets, and come nearer with them.
        void Stars(float air, float seam)
        {
            _air.Begin();
            if (air > .02f)
            {
                var pen = new NisshokuArtPen(_air, 1f, -99f);
                for (int i = 0; i < 44; i++)
                {
                    Vector2 p = new(-seam - .12f - 2f * H(i, 21f), -.3f + 1.3f * H(i + 50, 21f));
                    float size = .005f + .011f * H(i + 100, 21f) * H(i + 150, 21f), twinkle = .55f + .45f * Mathf.Sin(_drift * (1.2f + 1.6f * H(i + 200, 21f)) + i * 2.1f);
                    Color c = (i % 5 == 0 ? NisshokuArtPen.Pale : NisshokuArtPen.Silver).WithA(twinkle * air * .9f);
                    if (i % 7 == 0) pen.Glint(p, Vector2.up, size * 3f, c);
                    else pen.Fleck(p, size, 0f, c);
                }
                for (int i = 0; i < 30; i++)
                {
                    float rise = Mathf.Repeat(H(i + 50, 31f) + _drift * (.03f + .05f * H(i + 100, 31f)), 1f);
                    Vector2 p = new(seam + .1f + 2f * H(i, 31f) + .02f * Mathf.Sin(_drift * 1.3f + i), -.62f + 1.6f * rise);
                    float a = Mathf.Clamp01(rise * 6f) * Mathf.Clamp01((1f - rise) * 3f) * air;
                    pen.Fleck(p, .006f + .01f * H(i + 150, 31f), _drift * (2f + H(i, 41f)) + i, (i % 3 == 0 ? NisshokuArtPen.Hot : NisshokuArtPen.Gold).WithA(a));
                }
            }
            _air.End();
        }

        /// <summary>A light on each horn as a blow draws them nearer, each in a colour of its own, and the one bead that is left on the rim when they have shut.</summary>
        void Glints(float air)
        {
            _glints.Begin();
            var pen = new NisshokuArtPen(_glints, 1f, -99f);
            float k = air * NisshokuArtPen.Light;
            if (!Closing && _struck > .02f)
            {
                float a = _struck * _struck * k, size = .07f + .09f * _struck;
                for (int i = 0; i < 4; i++)
                {
                    bool moon = i < 2;
                    Transform of = moon ? _moon : _sun;
                    Vector2 horn = (Vector2)of.localPosition + KMath.Rot(KMath.Dir(moon ? i == 0 ? 82f : 278f : i == 2 ? 98f : -98f), of.localEulerAngles.z) * (R * of.localScale.x);
                    pen.Glint(horn, KMath.Dir(90f + 24f * (1f - _struck)), size, NisshokuArtPen.Prism(.08f + .25f * i, a));
                }
            }
            else if (Closing && _closing > .05f)
            {
                float a = Mathf.Clamp01((_closing - .05f) / .1f) * k;
                Vector2 d = KMath.Dir(62f - 9f * _closing), at = new Vector2(0f, High) + d * (R + .0235f);
                pen.Glint(at, d, .17f + .03f * Mathf.Sin(_closing * 3f), NisshokuArtPen.Pale.WithA(a));
                pen.Disc(at, .017f, NisshokuArtPen.Pale.WithA(a));
            }
            _glints.End();
        }
    }
}
