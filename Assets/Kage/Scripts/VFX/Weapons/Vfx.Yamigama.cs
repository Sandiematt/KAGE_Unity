using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The shapes of Yamigama, the reaper chain (docs/weapon-vfx/yamigama.md). The black is the body and the light only its rim, and everything moves
    /// <b>inwards</b>: a crescent shuts on its own middle, hooks chase one another round the foe, runes run back into the hand, sparks fall into the
    /// black. Nothing else in the game does that.
    /// <para>This file holds the pen (<see cref="Ink"/>) and the shapes. The blows are in Vfx.YamigamaBlows.cs, his picture in ink in
    /// Vfx.YamigamaShade.cs, the rage art in Vfx.YamigamaRequiem.cs.</para>
    /// </summary>
    public partial class Vfx
    {
        /// <summary>Every shape of the reaper chain, by itself so that no other weapon's names meet these.</summary>
        static partial class Reap
        {
            internal static readonly Color Orchid = KMath.Hex("#f0c8ff"), Reaper = KMath.Hex("#9a3cff"), Void = KMath.Hex("#06020c"), Pearl = KMath.Hex("#fff6ff"),
                Dusk = KMath.Hex("#3a1466"), Iron = KMath.Hex("#120a1c"), IronLit = KMath.Hex("#6d5790");

            // =====================================================================================
            //  THE PEN
            // =====================================================================================
            /// <summary>
            /// One effect in the air, drawn whole once a frame into as many layers as it needs. A layer is an order and a light: 0 is alpha, where black
            /// draws, anything else adds with that strength. Each layer is an ordinary Dyn effect, so what ends, hastens or shows those does it to these.
            /// </summary>
            internal sealed class Ink
            {
                public string name;
                /// <summary>Seconds it was made to last, and the 60ths of a second it has reached. A broken-off move runs through the rest faster.</summary>
                public float life, f;
                public bool unscaled;
                public Action<Ink> draw;
                /// <summary>Everything it draws at this share of its opacity.</summary>
                public float alpha = 1f;
                public Vfx owner;
                public readonly List<InkLayer> layers = new();
                float _at = -1f;
                int _frame = -1;

                /// <summary>Counts what it has been used for, so an old handle can tell that this is no longer its effect.</summary>
                public int serial;
                float _letGo = -1f, _over;

                /// <summary>All of it fades within so many frames, whatever it was about to do.</summary>
                public void LetGo(float frames) { if (_letGo < 0f) (_letGo, _over) = (f, Mathf.Max(1f, frames)); }

                public bool Over => layers.Count == 0 || layers[0].fx.t >= layers[0].fx.life;

                /// <summary>It is gone with the next frame.</summary>
                public void End() { foreach (var l in layers) l.fx.t = l.fx.life; }

                public void Refresh(float u)
                {
                    if (_frame == Time.frameCount && _at == u) return;
                    (_frame, _at) = (Time.frameCount, u);
                    f = u * life * 60f;
                    for (int i = 0; i < layers.Count; i++) layers[i].Clear();
                    if (_letGo >= 0f)
                    {
                        alpha = 1f - (f - _letGo) / _over;
                        if (alpha <= 0f) { End(); return; }
                    }
                    draw(this);
                }

                public void Start() { (_frame, _at, alpha, f, _letGo) = (-1, -1f, 1f, 0f, -1f); serial++; }

                /// <summary>The layer of an order (over <see cref="Order"/>) and a light, on a strip of its own.</summary>
                public InkLayer On(int order, float light = 0f)
                {
                    int key = order * 64 + Mathf.RoundToInt(light * 10f);
                    for (int i = 0; i < layers.Count; i++)
                        if (layers[i].key == key) { layers[i].Break(); return layers[i]; }
                    var layer = LayerFor(this, key);
                    if (Layers.TryGetValue(name, out var known) && !known.Contains(key)) known.Add(key);
                    return layer;
                }
            }

            /// <summary>A layer's strips, written down by its <see cref="Ink"/> and laid into the shared ribbon of that order and material.</summary>
            internal sealed class InkLayer
            {
                struct Mark { public Vector2 a, b, c; public Color ca, cb, cc; public byte kind; }

                public int key;
                public Ink of;
                public DynFx fx;
                public readonly Action<Ribbon, float> replay;
                readonly List<Mark> _marks = new();

                public InkLayer() => replay = Replay;
                public void Clear() => _marks.Clear();
                public void Break() { if (_marks.Count > 0) _marks.Add(default); }

                public void Add(Vector2 a, Vector2 b, Color ca, Color cb)
                {
                    ca.a *= of.alpha; cb.a *= of.alpha;
                    _marks.Add(new Mark { a = a, b = b, ca = ca, cb = cb, kind = 1 });
                }

                public void Tri(Vector2 a, Vector2 b, Vector2 c, Color ca, Color cb, Color cc)
                {
                    ca.a *= of.alpha; cb.a *= of.alpha; cc.a *= of.alpha;
                    _marks.Add(new Mark { a = a, b = b, c = c, ca = ca, cb = cb, cc = cc, kind = 2 });
                }

                void Replay(Ribbon rib, float u)
                {
                    of.Refresh(u);
                    foreach (var m in _marks)
                        if (m.kind == 1) rib.Add(m.a, m.b, m.ca, m.cb);
                        else if (m.kind == 2) rib.AddTriangle(m.a, m.b, m.c, m.ca, m.cb, m.cc);
                        else rib.Break();
                }
            }

            /// <summary>The layers every effect of a name has used, so the next one has them all from its first frame.</summary>
            internal static readonly Dictionary<string, List<int>> Layers = new();
            internal static readonly List<Ink> Inks = new();
            internal static readonly Stack<InkLayer> Spare = new();

            /// <summary>Puts an effect into the air for so many frames.</summary>
            internal static Ink Draw(Vfx on, string name, float frames, bool unscaled, Action<Ink> draw)
            {
                Ink ink = null;
                for (int i = Inks.Count - 1; i >= 0; i--)
                    if (Inks[i].owner != on) Inks.RemoveAt(i);          // of a stage that is gone
                    else if (Inks[i].Over) ink = Inks[i];
                if (ink == null) Inks.Add(ink = new Ink { owner = on });
                foreach (var l in ink.layers) { l.Clear(); Spare.Push(l); }
                ink.layers.Clear();
                (ink.name, ink.life, ink.unscaled, ink.draw) = (name, Mathf.Max(1f, frames) / 60f, unscaled, draw);
                ink.Start();
                if (!Layers.TryGetValue(name, out var known)) Layers[name] = known = new List<int>();
                if (known.Count == 0) known.Add(44 * 64);           // one layer has to be there to draw the first frame
                for (int i = 0; i < known.Count; i++)
                {
                    bool there = false;             // in the editor the first layer draws at once and may have made the others
                    foreach (var l in ink.layers) there |= l.key == known[i];
                    if (!there) LayerFor(ink, known[i]);
                }
                return ink;
            }

            internal static InkLayer LayerFor(Ink ink, int key)
            {
                var layer = Spare.Count > 0 ? Spare.Pop() : new InkLayer();
                layer.key = key;
                layer.of = ink;
                int light = ((key % 64) + 64) % 64, order = (key - light) / 64;
                var first = ink.layers.Count > 0 ? ink.layers[0].fx : null;
                ink.layers.Add(layer);
                layer.fx = new DynFx { t = 0f, life = 1f };         // Dyn may draw at once, before it returns
                layer.fx = ink.owner.Dyn(ink.name, light == 0 ? MeshKit.Alpha : ink.owner.AddHDR(light * .1f), Order + order, ink.life, ink.unscaled, layer.replay);
                if (first != null) (layer.fx.t, layer.fx.life, layer.fx.maker, layer.fx.spawnFrame) = (first.t, first.life, first.maker, first.spawnFrame);
                return layer;
            }

            // ---- small change ----
            internal static float OutCubic(float t) => KMath.Apply(Ease.OutCubic, t);
            internal static float InCubic(float t) => KMath.Apply(Ease.InCubic, t);
            internal static float OutExpo(float t) => KMath.Apply(Ease.OutExpo, t);
            internal static float OutBack(float t) => KMath.Apply(Ease.OutBack, t);
            internal static float InQuad(float t) => KMath.Apply(Ease.InQuad, t);
            internal static float OutQuad(float t) => KMath.Apply(Ease.OutQuad, t);
            internal static float Smooth(float t) => KMath.Smooth01(t);
            /// <summary>A half wave, 0 at both ends and never below, so that a power of it is a number.</summary>
            internal static float Hump(float t) => Mathf.Sin(Mathf.PI * Mathf.Clamp01(t)) is > 0f and var s ? s : 0f;
            internal static float Hump(float t, float power) => Mathf.Pow(Hump(t), power);
            internal static float Rand(int n) => KMath.Hash(n);
            internal static Vector2 Across(Vector2 v) => new(-v.y, v.x);

            // =====================================================================================
            //  THE CRESCENT
            // =====================================================================================
            const int CrescentMost = 40;
            internal static readonly Vector2[] _outer = new Vector2[CrescentMost + 1], _inner = new Vector2[CrescentMost + 1];
            internal static readonly float[] _belly = new float[CrescentMost + 1];

            /// <summary>
            /// The scythe's crescent: a black blade on an arc round <paramref name="F"/> from its heel at <paramref name="a0"/> degrees to its beak at
            /// <paramref name="a1"/>, where it curls in. The light is on the concave side, the edge a scythe cuts with. Only the part from
            /// <paramref name="lo"/> to <paramref name="hi"/> of its length is there.
            /// </summary>
            internal static void Crescent(Ink ink, Vector2 F, float R, float a0, float a1, float thick = .26f, float hook = .16f, float lo = 0f, float hi = 1f,
                float alpha = 1f, int order = 0, int seg = 30)
            {
                if (hi - lo < .01f || alpha <= .004f || R < .012f) return;
                seg = Mathf.Min(seg, CrescentMost);
                bool part = lo > 0f || hi < 1f;
                for (int i = 0; i <= seg; i++)
                {
                    float k = i / (float)seg, s = Mathf.Lerp(lo, hi, k);
                    float curl = hook * Mathf.Pow(Mathf.Max(0f, (s - .8f) / .2f), 2f);
                    float belly = Hump(Mathf.Pow(s, .8f), .85f);
                    Vector2 d = KMath.Dir(Mathf.LerpUnclamped(a0, a1, s));
                    float ro = R * (1f - curl), ri = ro - R * thick * belly;
                    Vector2 o = F + d * ro, n = F + d * ri;
                    if (part)
                    {
                        float t = Mathf.Min(1f, Hump(k) * 2.2f);
                        Vector2 m = (o + n) * .5f;
                        (o, n, belly) = (m + (o - m) * t, m + (n - m) * t, belly * t);
                    }
                    (_outer[i], _inner[i], _belly[i]) = (o, n, belly);
                }
                var black = Void.WithA(.96f * alpha);
                var glow = ink.On(43 + order, 1.6f);
                for (int i = 0; i <= seg; i++)
                {
                    Vector2 d = Out(i);
                    glow.Add(_outer[i] + d * (R * .045f * _belly[i]), _outer[i] - d * (R * .01f), Reaper.WithA(0f), Reaper.WithA(.42f * alpha * _belly[i]));
                }
                var body = ink.On(44 + order);
                for (int i = 0; i <= seg; i++) body.Add(_outer[i], _inner[i], black, black);
                var edge = ink.On(45 + order, 1.5f);
                for (int i = 0; i <= seg; i++)
                    edge.Add(_inner[i] + (_outer[i] - _inner[i]) * .2f, _inner[i], Reaper.WithA(0f), Reaper.WithA(.62f * alpha));
                edge.Break();
                for (int i = 0; i <= seg; i++)
                {
                    Vector2 d = Out(i);
                    edge.Add(_outer[i] + d * (R * .012f * _belly[i]), _outer[i] - d * (R * .004f), Reaper.WithA(.9f * alpha), Reaper.WithA(.9f * alpha));
                }
                var hot = ink.On(52 + order, 2.2f);
                for (int i = 0; i <= seg; i++)
                {
                    Vector2 d = Out(i);
                    float w = R * .03f * Mathf.Max(_belly[i], .12f);
                    hot.Add(_inner[i] + d * (w * .3f), _inner[i] - d * w, Orchid.WithA(alpha), Orchid.WithA(alpha));
                }

                static Vector2 Out(int i) => (_outer[i] - _inner[i]) is { sqrMagnitude: > 1e-10f } d ? d.normalized : Vector2.up;
            }

            /// <summary>
            /// A blow's crescent over its life: it opens from the heel to the beak, hangs while the blow is live, then shuts. The radius draws in, the heel runs
            /// after the beak, and three slivers of it are sucked to the middle.
            /// </summary>
            internal static void SwingShape(Ink ink, Vector2 F, float R, float a0, float a1, float f, float live, float thick, float life, int order = 0)
            {
                float turn = Mathf.Sign(a1 - a0), over = (a1 - a0) * .1f * OutCubic(f / 6f);
                float c = Mathf.Clamp01((f - live - 1f) / (life - live - 1f));
                if (c <= 0f)
                {
                    float open = Mathf.Max(.02f, OutExpo(f / 3.2f));
                    Crescent(ink, F, R, a0 + over, a0 + over + (a1 - a0) * open, thick * (.55f + .45f * open), order: order);
                    return;
                }
                float shut = InCubic(c) * .55f + c * .45f;
                over += (a1 - a0) * .16f * shut;
                Crescent(ink, F, R * (1f - .42f * shut), a0 + over, a1 + over, thick * (1f - .55f * shut), lo: .62f * OutQuad(c), alpha: 1f - Smooth((c - .7f) / .3f), order: order);
                var sliver = ink.On(46 + order);
                for (int i = 0; i < 3; i++)
                {
                    float b = Mathf.Clamp01((c - .1f * i) / .62f);
                    if (b <= 0f || b >= 1f) continue;
                    float a = a0 + (a1 - a0) * (.1f + .2f * i) + over + (a1 - a0) * .22f * b;
                    Vector2 d = KMath.Dir(a), n = Across(d) * turn, m = F + d * (R * (1f - .9f * InCubic(b)));
                    float length = R * (.2f - .04f * i) * (1f - b * .6f), w = R * .045f * (1f - b), fade = 1f - Smooth((b - .75f) / .25f);
                    sliver.Break();
                    for (int j = 0; j <= 8; j++)
                    {
                        float t = j / 8f, bend = 2f * t - 1f;
                        Vector2 p = m + n * (length * (t - .5f)) - d * (length * .25f * bend * bend);
                        float ww = w * Hump(t);
                        sliver.Add(p + d * ww, p - d * ww, Void.WithA(fade), Reaper.WithA(fade));
                    }
                }
            }

            /// <summary>One of the seal's hooks: a short crescent whose beak curls hard towards <paramref name="at"/>.</summary>
            internal static void Hook(Ink ink, Vector2 at, float R, float bearing, float side, float alpha = 1f, float span = 118f, float thick = .32f, int order = 0, float hi = 1f) =>
                Crescent(ink, at, R, bearing, bearing + side * span, thick, .42f, 0f, hi, alpha, order, 20);

            /// <summary>
            /// The seal: hooks that chase one another inwards until they shut. <paramref name="u"/> 0 to 1 is its whole course.
            /// </summary>
            internal static void Seal(Ink ink, Vector2 at, float R, float u, int hooks, float side, float turn, int order = 0, float shutFrom = .3f)
            {
                if (u >= 1f || u < 0f) return;
                float open = OutCubic(u * 4.2f), close = Smooth(Mathf.InverseLerp(shutFrom, .95f, u)), fade = 1f - Smooth(Mathf.InverseLerp(.8f, 1f, u));
                for (int i = 0; i < hooks; i++)
                {
                    float bearing = turn + 360f * i / hooks - 44f + 30f * open + 120f * close;
                    Hook(ink, at, R * (1f - .7f * close) * (.7f + .3f * open), side > 0f ? bearing : 180f - bearing, side, fade, 112f - 20f * close, .3f, order, Mathf.Max(.05f, open));
                }
            }

            // =====================================================================================
            //  THE BLACK SUN, THE SLIT, THE SHADOWS
            // =====================================================================================
            /// <summary>The black sun: a disc of nothing with an uneven rim of light.</summary>
            internal static void Sun(Ink ink, Vector2 at, float R, float alpha, float corona, float f, int order = 47)
            {
                if (R < .004f || alpha <= 0f) return;
                var body = ink.On(order);
                Color black = Void.WithA(.97f * alpha);
                for (int i = 0; i <= 36; i++) body.Add(at, at + KMath.Dir(i * 10f) * R, black, black);
                var rim = ink.On(order + 1, 2.4f);
                Color hot = Orchid.WithA(alpha * Mathf.Clamp01(corona));
                for (int i = 0; i <= 45; i++)
                {
                    float a = i * 8f, wave = .5f + .5f * Mathf.Sin((a * 3f + f * 14f) * Mathf.Deg2Rad);
                    Vector2 d = KMath.Dir(a);
                    rim.Add(at + d * (R * .965f), at + d * (R + R * (.1f + .1f * wave * wave) * corona), hot, Reaper.WithA(0f));
                }
            }

            /// <summary>A slit of light along a cut: the eye that opens on the foe for two frames.</summary>
            internal static void Slit(Ink ink, Vector2 at, Vector2 along, float half, float width, int order = 60)
            {
                float strong = GameFeel.reduceFlash ? .4f : 1f;
                Vector2 n = Across(along);
                for (int k = 0; k < 2; k++)
                {
                    var light = ink.On(order + k, k == 0 ? 1.5f : 2.4f);
                    Color c = (k == 0 ? Orchid : Pearl).WithA(strong);
                    float reach = half * (k == 0 ? 1f : .82f), thick = width * (k == 0 ? 1f : .62f);
                    for (int j = 0; j <= 16; j++)
                    {
                        float t = j / 16f;
                        Vector2 p = at + along * (reach * (2f * t - 1f)), w = n * (thick * Hump(t, 1.7f));
                        light.Add(p + w, p - w, c, c);
                    }
                }
            }

            /// <summary>
            /// Shadows drawn in on a curl: long black tears with a violet lip that leave a ring of <paramref name="R"/> round the place and are swallowed by it
            /// within <paramref name="life"/> frames.
            /// </summary>
            internal static void Tears(Ink ink, Vector2 at, float R, float f, int n, int seed, float life, float size = 1f, int order = 42)
            {
                float run = f / life;
                if (run <= 0f || run >= 1f) return;
                for (int pass = 0; pass < 2; pass++)
                {
                    var ribbon = ink.On(order + pass);
                    for (int i = 0; i < n; i++)
                    {
                        float h = Rand(seed * 97 + i * 13), h2 = Rand(seed * 31 + i * 29 + 5), delay = Rand(seed * 53 + i * 7 + 11) * .34f;
                        float u = Mathf.Clamp01((run - delay) / (1f - delay));
                        if (u <= 0f || u >= 1f) continue;
                        float a = 360f * (i + h * .7f) / n, e = u * u * (1.6f - .6f * u), far = R * (.75f + .45f * h2);
                        float length = .13f + .15f * e, fade = Smooth(u * 5f) * (1f - Smooth((u - .86f) / .14f)), w = .021f * size * (.7f + .6f * h) * (1f - .45f * u);
                        Color lip = Reaper.WithA(fade), black = Void.WithA(fade);
                        ribbon.Break();
                        for (int j = 0; j <= 6; j++)
                        {
                            float t = j / 6f, e2 = Mathf.Max(0f, e - length * (1f - t));
                            Vector2 p = Path(e2), side = Across((Path(Mathf.Min(1f, e2 + .02f)) - p).normalized);
                            float ww = w * Hump(.08f + t * .84f, .7f) * (.35f + .65f * t);
                            if (pass == 0) ribbon.Add(p + side * (ww * 1.45f), p - side * (ww * 1.15f), lip, lip.WithA(fade * .6f));
                            else ribbon.Add(p + side * (ww * .85f), p - side * ww, black, black);
                        }
                        Vector2 Path(float e2) => at + KMath.Dir(a + 78f * e2) * (far * (1f - e2));
                    }
                }
            }

            /// <summary>The Legendary's prism, his way: small sparks of every colour that start out and then fall into the black.</summary>
            internal static void PrismFall(Ink ink, Vector2 at, float f, int n, float R, int seed, float life, float width = .0105f)
            {
                if (f < 0f || f >= life) return;
                var light = ink.On(62, 2f);
                for (int i = 0; i < n; i++)
                {
                    float h = Rand(seed * 11 + i * 17), u = f / life / (.7f + .3f * h);
                    if (u >= 1f) continue;
                    float a = 360f * (i + .5f * h) / n + seed * 40f, go = OutCubic(u / .35f), fall = InCubic((u - .3f) / .7f);
                    Vector2 d = KMath.Dir(a + 60f * fall), p = at + d * (R * (.25f + .75f * go) * (1f - fall) * (.8f + .4f * h));
                    Vector2 t = ((fall > 0f ? -d : d) + Across(d) * (.45f * fall)).normalized, w = Across(t) * (width * (1f - .5f * u));
                    float length = R * (.1f + .16f * fall + .12f * (1f - go));
                    Color c = Color.HSVToRGB(Mathf.Repeat(i / (float)n + h * .05f, 1f), .62f, 1f).WithA(1f - Smooth((u - .8f) / .2f));
                    light.Tri(p + w, p - w, p + t * (length * .55f), c, c, c);
                    light.Tri(p + w, p - w, p - t * length, c, c, c.WithA(0f));
                }
            }

            // =====================================================================================
            //  THE CHAIN AND ITS RUNES
            // =====================================================================================
            internal static Vector2[] Stroke(params float[] xy)
            {
                var p = new Vector2[xy.Length / 2];
                for (int i = 0; i < p.Length; i++) p[i] = new Vector2(xy[i * 2], xy[i * 2 + 1]);
                return p;
            }

            /// <summary>The six signs, in strokes: a moon with two stars, the eye, three claws under a bar, a thorn, the sickle on its haft, two hooks closing.</summary>
            internal static readonly Vector2[][][] Signs =
            {
                new[] { Stroke(.3f, .5f, -.16f, .34f, -.34f, 0f, -.16f, -.34f, .3f, -.5f), Stroke(.04f, .1f, .3f, .1f), Stroke(.04f, -.12f, .3f, -.12f) },
                new[] { Stroke(-.4f, 0f, 0f, .3f, .4f, 0f, 0f, -.3f, -.4f, 0f), Stroke(0f, .55f, 0f, -.55f) },
                new[] { Stroke(-.34f, .46f, .36f, .3f), Stroke(-.26f, .36f, -.38f, -.42f), Stroke(.02f, .32f, -.08f, -.18f), Stroke(.28f, .28f, .22f, -.5f, -.02f, -.36f) },
                new[] { Stroke(0f, .55f, 0f, -.55f), Stroke(0f, .3f, .36f, .1f), Stroke(0f, -.02f, -.36f, .16f), Stroke(0f, -.22f, .34f, -.42f) },
                new[] { Stroke(.02f, .55f, -.12f, -.55f), Stroke(-.38f, .2f, .06f, .4f, .38f, .04f), Stroke(-.36f, -.34f, .24f, -.34f) },
                new[] { Stroke(-.34f, .4f, 0f, .06f, .34f, .4f), Stroke(-.34f, -.02f, 0f, -.36f, .34f, -.02f), Stroke(0f, -.3f, 0f, -.58f) },
            };
            internal static readonly Vector2[] Tag = { new(0f, .62f), new(.42f, .42f), new(.42f, -.42f), new(0f, -.62f), new(-.42f, -.42f), new(-.42f, .42f), new(0f, .62f) };

            /// <summary>A black tag on a link with its sign. <paramref name="light"/>: 1 as it is lit, 0 as it has cooled to violet.</summary>
            internal static void Rune(Ink ink, Vector2 at, Vector2 up, float h, int sign, float light, float alpha, int order = 54)
            {
                if (h <= .008f || alpha <= .004f) return;
                Vector2 right = new Vector2(up.y, -up.x) * (h * .56f), high = up * h;
                var rim = ink.On(order - 1);
                Color line = (light > .02f ? Reaper : Dusk).WithA(alpha), black = Void.WithA(alpha);
                foreach (var p in Tag) rim.Add(at, at + right * (p.x * 1.37f) + high * (p.y * 1.1f), line, line);
                var body = ink.On(order);
                foreach (var p in Tag) body.Add(at, at + right * (p.x * 1.18f) + high * p.y, black, black);
                var glow = ink.On(order + 1, 2.1f);
                Color c = Color.Lerp(Reaper, Orchid, light).WithA(alpha * Mathf.Lerp(.4f, 1f, light));
                float w = h * .048f;
                foreach (var stroke in Signs[((sign % 6) + 6) % 6])
                    for (int i = 1; i < stroke.Length; i++)
                    {
                        Vector2 a = at + right * (stroke[i - 1].x * .72f) + high * (stroke[i - 1].y * .72f), b = at + right * (stroke[i].x * .72f) + high * (stroke[i].y * .72f);
                        Vector2 d = (b - a).normalized * (w * .6f), n = Across((b - a).normalized) * w;
                        glow.Break();
                        glow.Add(a - d + n, a - d - n, c, c);
                        glow.Add(b + d + n, b + d - n, c, c);
                    }
            }

            /// <summary>
            /// The runes of a cast: they light one after another from the hand to the weight, hold, and run back along the chain into the hand, the far ones
            /// first. False once the last is home.
            /// </summary>
            internal static bool Runes(Ink ink, Vector2 grip, Vector2 tip, float f, int n, float hold, int seed, float h = .17f, float step = 1.1f, float back = 8f, int order = 54)
            {
                Vector2 d = tip - grip, up = Across(d.normalized);
                if (up.y < 0f) up = -up;
                float lit = step * (n - 1);
                bool any = f < lit + hold;
                for (int i = 0; i < n; i++)
                {
                    float t = f - step * i;
                    if (t < 0f) continue;
                    float home = Mathf.Clamp01((f - lit - hold - (n - 1 - i) * .8f) / back);
                    if (home >= 1f) continue;
                    any = true;
                    float pop = t < 1.5f ? 1.25f * OutCubic(t / 1.5f) : Mathf.Lerp(1.25f, 1f, (t - 1.5f) / 2f);
                    float s = (i + .75f) / (n + .35f) * (1f - InCubic(home)), light = Mathf.Max(1f - Smooth((t - 2.5f) / 5f), .9f * home);
                    Rune(ink, grip + d * s, up, h * pop * (1f - .65f * InQuad(home)), i + seed, light, 1f - Smooth((home - .7f) / .3f), order);
                }
                return any;
            }

            /// <summary>A line a chain hangs on: from a to b, sagging, trembling, and drawn in to its first part.</summary>
            internal struct ChainLine2
            {
                public Vector2 a, b, sideways;
                /// <summary>Metres its middle hangs down, metres it bows along <see cref="sideways"/>, metres it trembles.</summary>
                public float sag, bow, tremble, phase;
                /// <summary>The share of it that is out, and the shares its two ends are drawn in to the middle.</summary>
                public float reach, gather;

                public Vector2 At(float s)
                {
                    s *= reach;
                    s = .5f + (s - .5f) * (1f - gather);
                    float hang = Mathf.Sin(Mathf.PI * s);
                    return Vector2.LerpUnclamped(a, b, s) + new Vector2(0f, -hang * sag + tremble * Mathf.Sin(s * 21f + phase)) + sideways * (bow * hang * (1f - gather));
                }
            }

            /// <summary>Links along a line, every second one seen edge-on: black iron with a violet rim, which turns to light with <paramref name="lit"/>.</summary>
            internal static void Links(Ink ink, in ChainLine2 line, int n, float w, float alpha, float lit, int order)
            {
                if (alpha <= .004f || n < 1) return;
                Color rim = Color.Lerp(Reaper, Orchid, lit).WithA(alpha * (.55f + .45f * lit)), body = Iron.WithA(alpha), plane = IronLit.WithA(alpha);
                for (int pass = 0; pass < 3; pass++)
                {
                    var ribbon = ink.On(order + pass);
                    Color c = pass == 0 ? rim : pass == 1 ? body : plane;
                    float grow = pass == 0 ? .011f : 0f;
                    for (int i = 0; i < n; i += pass == 2 ? 2 : 1)
                    {
                        Vector2 a = line.At(i / (float)n), b = line.At(Mathf.Min(1f, (i + 1.28f) / n)), d = (b - a).normalized, q = Across(d), m = (a + b) * .5f;
                        float half = (b - a).magnitude * .5f;
                        ribbon.Break();
                        if (pass == 2)
                        {
                            if (q.y < 0f) q = -q;
                            Vector2 along = d * (half * .55f), up = q * .0055f, on = m + q * (w * .66f);
                            ribbon.Add(on - along + up, on - along - up, c, c);
                            ribbon.Add(on + along + up, on + along - up, c, c);
                            continue;
                        }
                        if (i % 2 == 1)
                        {
                            Vector2 g = q * (w * .42f + grow);
                            ribbon.Add(a + g - d * grow, a - g - d * grow, c, c);
                            ribbon.Add(b + g + d * grow, b - g + d * grow, c, c);
                            continue;
                        }
                        for (int j = 0; j <= 12; j++)
                        {
                            float t = j * Mathf.PI / 6f, x = Mathf.Cos(t), y = Mathf.Sin(t);
                            ribbon.Add(m + (d * (x * (half + w * .2f)) + q * (y * w)) * (1f + grow / w * .55f), m + (d * (x * (half - w * .55f)) + q * (y * w * .34f)) * (1f - grow / w * .4f), c, c);
                        }
                    }
                }
            }

            /// <summary>Two hooks round the weight at the end of a cast: open in flight, shut as the chain runs out (<paramref name="u"/> 0 to 1).</summary>
            internal static void Claws(Ink ink, Vector2 at, Vector2 along, float u, float R, float alpha, int order = 4)
            {
                float gape = 62f * (1f - InCubic(u)), a = KMath.Ang(along);
                for (int side = -1; side <= 1; side += 2)
                    Hook(ink, at + along * (R * .2f), R, a + side * (160f - gape * .2f), -side, alpha, 138f - gape * .6f, .3f, order);
            }
        }
    }
}
