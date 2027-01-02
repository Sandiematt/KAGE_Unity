using System.Collections.Generic;
using Kage.CombatLab;
using UnityEngine;
using static Kage.ActOnePlaces;

namespace Kage
{
    /// <summary>What is seen of Takashi's rage art (<see cref="TakashiRageArt"/>): the blows of his hands, the echoes of him in gold, what they carve, the click, and the pillar. The night behind it is <see cref="TakashiRageScene"/>.</summary>
    public partial class Vfx
    {
        // =====================================================================================  echoes of him
        readonly Stack<(GameObject go, SpriteRenderer back, SpriteRenderer front)> _takashiEchoes = new();

        sealed class TakashiEchoFx : Fx
        {
            public Vfx owner;
            public SpriteRenderer back, front;
            public bool dark;
            static readonly MaterialPropertyBlock Block = new();

            static void Paint(SpriteRenderer r, Color c, float flat, float alpha)
            {
                r.GetPropertyBlock(Block);
                Block.SetVector(MeshKit.PropColor, new Vector4(1f, 1f, 1f, alpha));
                Block.SetColor(MeshKit.PropFlashColor, c);
                Block.SetFloat(MeshKit.PropFlash, flat);
                r.SetPropertyBlock(Block);
            }

            public override void Tick(float u)
            {
                float left = 1f - Brush.Smooth(.45f, 1f, u);
                Paint(back, TkVoid, 1f, left);
                // white as he comes, then gold with the ink of the drawing still in it
                Paint(front, dark ? TkVoid : u < .10f ? Color.white : Color.Lerp(TkSun, TkFire, Brush.Smooth(.4f, 1f, u)), dark ? 1f : u < .10f ? 1f : .64f, left);
            }

            public override void Kill()
            {
                if (owner != null && !owner._destroying && go != null && owner._takashiEchoes.Count < 8)
                {
                    go.SetActive(false);
                    owner._takashiEchoes.Push((go, back, front));
                    go = null;
                    return;
                }
                base.Kill();
            }
        }

        /// <summary>
        /// A picture of him out of one of his clips, in gold and ink: on its blow number <paramref name="strike"/>, or with a minus as he is drawn now. False while he has no drawings at all.
        /// </summary>
        internal bool TakashiEcho(Fighter f, string clipId, int strike, Vector2 feet, float facing, float seconds, bool dark = false)
        {
            if (f.Sprites == null || clipId == null) return false;
            // a form that is not drawn yet is shown as he stands
            if (!f.Sprites.Set.Clips.TryGetValue(clipId, out var clip) && !f.Sprites.Set.Clips.TryGetValue(SpriteClips.Idle, out clip) || clip.sprites == null) return false;
            float exposure = strike < 0 || clip.strikes is not { Length: > 0 } ? f.Sprites.Exposure : clip.strikes[Mathf.Min(strike, clip.strikes.Length - 1)];
            var picture = clip.sprites[clip.At(Mathf.Clamp(exposure, 0f, clip.frameCount - .01f))];
            if (picture == null) return false;
            GameObject go;
            SpriteRenderer back, front;
            if (_takashiEchoes.Count > 0 && _takashiEchoes.Peek().go != null) { (go, back, front) = _takashiEchoes.Pop(); go.SetActive(true); }
            else
            {
                go = new GameObject("TakashiEcho");
                go.transform.SetParent(transform, false);
                SpriteRenderer Made(string name, int order)
                {
                    var r = new GameObject(name).AddComponent<SpriteRenderer>();
                    r.transform.SetParent(go.transform, false);
                    (r.sharedMaterial, r.sortingOrder) = (MeshKit.Alpha, order);
                    return r;
                }
                back = Made("Ink", Order + 34);
                front = Made("Gold", Order + 35);
            }
            back.sharedMaterial = front.sharedMaterial = MeshKit.Alpha;         // the last one may have been his echo's, or this one is
            float size = f.Sprites.Scale;
            go.transform.position = feet;
            go.transform.localScale = new Vector3(size * (facing < 0f ? -1f : 1f), size, 1f);
            back.transform.localPosition = new Vector3(-.055f / size, -.030f / size, 0f);
            (back.sprite, front.sprite) = (picture, picture);
            var fx = new TakashiEchoFx { owner = this, go = go, back = back, front = front, life = seconds, dark = dark, maker = _maker };
            _live.Add(fx);
            fx.Tick(0f);
            return true;
        }

        // =====================================================================================  his hands
        /// <summary>A fist, an elbow, a knee: a cone of flat wedges out of the place, the way it went.</summary>
        internal void TakashiImpact(Vector2 at, Vector2 way, float size)
        {
            float turn = KMath.Ang(way);
            int seed = Mathf.RoundToInt(at.x * 61f + at.y * 17f);
            Dyn("TakashiImpact", MeshKit.Alpha, Order + 51, .24f, true, (r, u) =>
            {
                float go = TkQuick(u * 2.2f), left = 1f - u * u;
                for (int pass = 0; pass < 3; pass++)
                    for (int i = 0; i < 9; i++)
                    {
                        float k = TkDie(seed + i), a = turn + (i - 4) * 19f + (i % 3 == 0 ? 180f : 0f);
                        Vector2 d = KMath.Dir(a), p = at + d * (size * (.04f + .30f * go * TkQuick(u * 1.2f))), q = at + d * (size * (.35f + (.7f + .5f * k) * go) * (i % 3 == 0 ? .6f : 1f));
                        Brush.Splinter(r, p, q, 0f, size * (pass == 0 ? .105f : pass == 1 ? .072f : .028f) * left, .25f, pass == 0 ? TkVoid : pass == 1 ? TkSun : TkHot);
                    }
                // the air it pushes: a part of a ring, on the side the blow goes to
                TkHoop(r, at, size * (.30f + .62f * go), (.07f * size + .012f) * (1f - u), TkVoid, 1f, turn - 64f, turn + 64f);
                TkHoop(r, at, size * (.30f + .62f * go), .050f * size * (1f - u), TkHot, 1f, turn - 62f, turn + 62f);
            });
        }

        // =====================================================================================  what the echoes cut
        /// <summary>One of six: a bent rent through the place where Kage hangs, and the shards of it.</summary>
        internal void TakashiCarves(Vector2 at, float angle, int n)
        {
            Vector2 d = KMath.Dir(angle);
            float bow = n % 2 == 0 ? .42f : -.42f;
            int seed = 300 + n * 29;
            Dyn("TakashiCarves", MeshKit.Alpha, Order + 50, .42f, false, (r, u) =>
            {
                float open = u < .10f ? 1f : 1f - Brush.Smooth(.25f, 1f, u), half = 2.15f * (.7f + .3f * TkQuick(u * 6f));
                Vector2 a = at - d * half, b = at + d * half;
                if (u < .10f) { TkGash(r, a, b, .20f, bow, seed, .2f, Color.white); return; }
                TkGash(r, a, b, .215f * open, bow, seed, .28f, u < .45f ? TkSun : TkFire);
                TkGash(r, a, b, .150f * open, bow, seed + 41, .34f, TkVoid);
                TkGash(r, a, b, .012f * open, bow, seed, 0f, TkHot);
            });
            TakashiFlecks(at, d, 9, 1.1f, seed, .09f, 1.2f);
        }

        /// <summary>The click: every line he has drawn is there again for a moment, as thin as it can be.</summary>
        internal void TakashiClicks(Fighter f, Vector2 at, float[] angles)
        {
            TakashiRound(Hips(f) + new Vector2(f.facing * .15f, .05f), .06f, .9f, .030f, .20f);
            Dyn("TakashiThreads", MeshKit.Alpha, Order + 55, .16f, true, (r, u) =>
            {
                for (int i = 0; i < angles.Length; i++)
                {
                    Vector2 d = KMath.Dir(angles[i]);
                    Brush.Splinter(r, at - d * 9f, at + d * 9f, 0f, .030f * (1f - u), .5f, TkVoid);
                    Brush.Splinter(r, at - d * 9f, at + d * 9f, 0f, .013f * (1f - u), .5f, Color.white);
                }
            });
        }

        /// <summary>A wave as it breaks, in one flat colour: it stands up broad off the deck, leans over and runs out in a claw. <paramref name="foam"/>: only the line of light along its back.</summary>
        static void TkWave(Ribbon r, Vector2 foot, float side, float h, float grow, Color c, bool foam)
        {
            const int n = 16;
            Vector2 p = foot;
            r.Break();
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, a = Mathf.Lerp(104f, -118f, t * t * .55f + t * .45f);
                Vector2 d = KMath.Dir(a);
                d.x *= side;
                Vector2 back = new(-d.y * side, d.x * side);          // the outer side of the bend
                float w = h * .30f * Mathf.Pow(1f - t, .85f) + (i < n ? grow : 0f);
                if (foam) r.Add(p + back * (w * .92f), p + back * (w * .92f - h * .050f * (1f - t)), c, c);
                else r.Add(p + back * w, p - back * (w * .55f), c, c);
                p += d * (h * 1.75f / n * (1f - .35f * t));
            }
            r.Break();
        }

        // =====================================================================================  the pillar
        /// <summary>Molten gold and black ink, from the deck out of the picture: four flat colours one in the other, torn along both sides, drawn anew fifteen times a second. Waves break at its foot.</summary>
        internal void TakashiPillar(Fighter f, float x)
        {
            float floor = Floor(f);
            const float life = 1.25f, tall = 8.5f;
            float Wide(float u) => u < .10f ? Mathf.Lerp(.10f, 1.30f, TkQuick(u / .10f)) : u < .48f ? 1.30f + .06f * Mathf.Sin(u * 90f) : 1.30f * (1f - Brush.Smooth(.48f, .96f, u));
            Dyn("TakashiPillar", MeshKit.Alpha, UnderThem(f, 9), life, false, (r, u) =>
            {
                float wide = Wide(u);
                int tick = (int)(u * life * 15f);
                for (int pass = 0; pass < 4; pass++)
                {
                    float w = wide * (pass == 0 ? 1.20f : pass == 1 ? 1f : pass == 2 ? .78f : .34f);
                    if (pass == 0) w += .05f * Mathf.Clamp01(wide * 4f);
                    Color c = pass == 0 ? TkVoid : pass == 1 ? TkFire : pass == 2 ? TkSun : TkHot;
                    r.Break();
                    const int n = 34;
                    for (int i = 0; i <= n; i++)
                    {
                        // the tears run up it: long swells, and on every few of them a tongue that stands out
                        int k = i - tick, l = Mathf.FloorToInt(k / 4f);
                        float y = Mathf.Min(tall, tall * (i + (i > 0 ? .7f * (TkDie(k + 400) - .5f) : 0f)) / n * TkQuick(u * 9f)), foot = 1f + .85f * Mathf.Exp(-y * 1.5f), torn = pass == 3 ? .10f : .15f, near = Mathf.Repeat(k / 4f, 1f);
                        float Edge(int side)
                        {
                            int at = 900 + side * 1000 + pass * 50;
                            float swell = Mathf.Lerp(TkDie(at + l), TkDie(at + l + 1), near) * 2f - 1f, lick = TkDie(at + 500 + k) > .78f ? (pass == 3 ? .10f : .30f) : 0f;
                            return w * foot * (1f + torn * swell + lick);
                        }
                        r.Add(new Vector2(x - Edge(0), floor + y), new Vector2(x + Edge(1), floor + y), c, c);
                    }
                    r.Break();
                }
            });
            // before them: ink that flies up it, and the breaking waves
            Dyn("TakashiPillarInk", MeshKit.Alpha, Order + 53, life, false, (r, u) =>
            {
                float wide = Wide(u), t = u * life;
                for (int i = 0; i < 22; i++)
                {
                    // strokes of ink torn off upward, no two alike
                    float k = TkDie(70 + i), at = Mathf.Repeat(t * (1.5f + 1.3f * k) + TkDie(i * 3), 1f), y = tall * at, size = (.22f + .75f * k) * Mathf.Clamp01(wide * 1.5f) * (1f - .5f * at), side = TkDie(i * 5) * 2f - 1f;
                    Vector2 foot = new(x + side * wide * 1.1f, floor + y), top = foot + new Vector2(side * .22f * size + .10f * (k - .5f), size);
                    Brush.Splinter(r, foot, top, .10f * (TkDie(i * 9) - .5f), .020f + .075f * size, .25f, TkVoid);
                    if (i % 3 == 0) Brush.Splinter(r, Vector2.Lerp(foot, top, .15f), Vector2.Lerp(foot, top, .8f), .10f * (TkDie(i * 9) - .5f), .030f * size, .25f, TkSun);
                }
                float go = TkQuick(u * 3.2f), left = 1f - Brush.Smooth(.45f, .9f, u);
                for (int pass = 0; pass < 3; pass++)
                    for (int side = -1; side <= 1; side += 2)
                        for (int i = 0; i < 3; i++)
                        {
                            // a crest: it stands up, leans over outward and ends in a claw
                            float h = (1.25f - .32f * i) * left, far = (.75f + .78f * i) * go + .5f, grow = pass == 0 ? .035f : 0f;
                            if (h < .05f) continue;
                            TkWave(r, new Vector2(x + side * far, floor + .01f), side, h, grow, pass == 0 ? TkVoid : pass == 1 ? (i == 1 ? TkFire : TkSun) : TkHot, pass == 2);
                        }
            });
            TakashiFlecks(new Vector2(x, floor + .6f), Vector2.right, 30, 1.3f, 517, .17f, 2.8f);
            TakashiDeckRing(f, x, 4.2f, .8f);
        }
    }

    /// <summary>
    /// The night the echoes carve in (<see cref="TakashiRageArt"/>): black behind Kage, and on it, a sixth at each blow, a sun that is covered and a seal of breaking waves round it. On the click it goes off.
    /// </summary>
    public sealed class TakashiRageScene : ArtScene
    {
        public override string WeaponId => TakashiRageArt.ArtId;
        protected override float OpenSeconds => .22f;
        protected override float CloseSeconds => .75f;

        const float Radius = 1.18f, Up = 2.55f;
        Transform _night, _seal;
        Ribbon _wind, _drawn;
        float _carved;

        protected override void Build()
        {
            _night = Layer("Night", 1f, 1f);
            var plate = MeshKit.MakeRenderer("Plate", _night, MeshKit.Quad(44f, 30f, Vfx.TkVoid, false), MeshKit.Alpha, Front - 3);
            plate.transform.localPosition = new Vector3(0f, 2f, 0f);
            _seal = Layer("Seal", 0f);
            _wind = new Ribbon("Wind", _seal, MeshKit.Alpha, Front - 2);
            _drawn = new Ribbon("Waves", _seal, MeshKit.Alpha, Front - 1);
        }

        static void Arc(Ribbon r, Vector2 c, float radius, float half, float from, float to, Color col)
        {
            if (Mathf.Abs(to - from) < .5f) return;
            int n = Mathf.Max(3, Mathf.CeilToInt(Mathf.Abs(to - from) / 7f));
            r.Break();
            for (int i = 0; i <= n; i++)
            {
                Vector2 d = KMath.Dir(Mathf.Lerp(from, to, i / (float)n));
                r.Add(c + d * (radius + half), c + d * (radius - half), col, col);
            }
            r.Break();
        }

        protected override void Frame(float open, float dt)
        {
            var art = Kage != null ? Kage.Art as TakashiRageArt : null;
            Fade(_night, Closing ? open * open : open);
            if (art != null) _carved = Mathf.MoveTowards(_carved, art.Carved, dt * 9f);
            float gone = Closing ? 1f - open : 0f, live = Closing ? 1f - Brush.Smooth(.15f, 1f, gone) : open, big = 1f + 2.4f * Brush.Out(gone);
            Vector2 c = new((art != null ? _x = art.Middle - Root.position.x : _x), Up);
            _wind.Begin();
            _drawn.Begin();
            // hairs of light all round, more of them as it fills
            int hairs = Mathf.RoundToInt(70f * Mathf.Clamp01(_carved / 6f));
            for (int i = 0; i < hairs; i++)
            {
                Vector2 d = KMath.Dir(i * 137.5f);
                float from = Radius * big * (1.05f + .9f * Brush.Dice(i)), far = from + (.5f + 2.2f * Brush.Dice(i + 90)) * big;
                Brush.Splinter(_wind, c + d * from, c + d * far, 0f, (.004f + .006f * Brush.Dice(i + 7)) * live, .2f, Vfx.TkSun.WithA(.75f));
            }
            for (int sixth = 0; sixth < 6; sixth++)
            {
                float done = Mathf.Clamp01(_carved - sixth);
                if (done <= 0f) break;
                float a0 = 90f - sixth * 60f, a1 = a0 - 60f * done;
                // the covered sun: fire outside, gold, and the black of the moon in it
                Arc(_drawn, c, Radius * big + .05f, .075f * live, a0, a1, Vfx.TkFire);
                Arc(_drawn, c, Radius * big, .048f * live, a0, a1, Vfx.TkHot);
                // three waves to a sixth, each of three scales one in the other, in two rows
                for (int k = 0; k < 3; k++)
                {
                    float here = Mathf.Clamp01(done * 3f - k);
                    if (here <= 0f) break;
                    for (int row = 0; row < 2; row++)
                    {
                        float a = a0 - 20f * (k + .5f) - row * 10f, size = (.30f + .05f * row) * here * (Closing ? 1f + gone : 1f);
                        Vector2 at = c + KMath.Dir(a) * ((1.62f + .30f * row) * big);
                        for (int ring = 0; ring < 3; ring++) Arc(_drawn, at, size * (1f - .31f * ring), .013f * live, a - 92f, a + 92f, ring == 1 ? Vfx.TkFire : Vfx.TkSun);
                    }
                }
                // and its edge: a broken line with a tooth at every twentieth degree
                for (int k = 0; k < 3; k++)
                {
                    Vector2 d = KMath.Dir(a0 - 20f * k);
                    if (done * 3f > k) Brush.Splinter(_drawn, c + d * (2.30f * big), c + d * (2.62f * big), 0f, .030f * live, .2f, Vfx.TkSun);
                }
                Arc(_drawn, c, 2.28f * big, .012f * live, a0, a1, Vfx.TkSun);
            }
            _wind.End();
            _drawn.End();
        }
        float _x;
    }
}
