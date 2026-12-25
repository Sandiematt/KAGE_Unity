using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Reaper's Requiem in pictures (docs/weapon-vfx/yamigama.md): the pools, the clones, the chains, the crescents that stay in the air and the two
    /// scythes that close. ReaperRequiemArt plays them, on the fight's own time, so a hit-stop holds them; only the last blow runs on real time, and
    /// everything that shuts with it follows its clock.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>One of the three shadows of the Requiem: his own picture as it is on show, in ink with orchid eyes.</summary>
        public sealed class InkClone
        {
            /// <summary>Where its feet are, and the way it faces.</summary>
            public Vector2 At { get; internal set; }
            public float Facing { get; internal set; }
            public bool Alive { get; internal set; }
            /// <summary>The fist it throws the chain with, in the world.</summary>
            public Vector2 Hand => hand != null ? hand() : At + new Vector2(Facing * .42f, 1.2f);

            internal Action repose;
            internal Action<Vector2, float, int> pass;
            internal Action<float> ash;
            internal Func<Vector2> hand;

            /// <summary>Takes the picture he shows now.</summary>
            public void Repose() => repose?.Invoke();
            /// <summary>
            /// Runs through the foe at <paramref name="through"/> to <paramref name="farX"/> in this many frames, and is at the foe half way. The first one
            /// goes level, the second rises, the third comes down from above. The crescent it leaves is <see cref="RequiemCrescent"/>.
            /// </summary>
            public void Pass(Vector2 through, float farX, int frames) => pass?.Invoke(through, farX, frames);
            /// <summary>Falls to ash after <paramref name="delay"/> seconds.</summary>
            public void Ash(float delay = 0f)
            {
                if (!Alive) return;
                Alive = false;
                ash?.Invoke(delay);
            }
        }

        /// <summary>A chain of the Requiem: it reaches out, bites and holds taut until it is let go.</summary>
        public sealed class InkChain
        {
            internal bool released, hauled;
            /// <summary>Lets go: it is drawn in, link by link, to the hand that threw it.</summary>
            public void Release() => released = true;
            /// <summary>It is hauled taut: it shivers and its runes light again.</summary>
            public void Haul() => hauled = true;
        }

        // ---- what the art has in the air ----
        readonly List<(Reap.Ink ink, int serial)> _requiem = new();
        /// <summary>Frames since the two scythes met, on real time; below 0 until they do.</summary>
        float _requiemShut = -1f;
        /// <summary>Degrees the great seal has turned about the foe since its third crescent hangs.</summary>
        float _requiemTurn;
        int _requiemCuts, _requiemClones;

        void Note(Reap.Ink ink)
        {
            for (int i = _requiem.Count - 1; i >= 0; i--)
                if (_requiem[i].ink.Over || _requiem[i].ink.serial != _requiem[i].serial) _requiem.RemoveAt(i);
            _requiem.Add((ink, ink.serial));
        }

        /// <summary>The dark is drawn in to a point: before the leap, and round his chest as the art begins.</summary>
        public void RequiemGather(Func<Vector2> at, float radius, float life)
        {
            float frames = life * 60f;
            Note(Reap.Draw(this, "RequiemGather", frames, false, ink =>
            {
                Vector2 p = at();
                float u = ink.f / frames;
                Reap.Tears(ink, p, radius, ink.f, 20, 9, frames, 1.7f, 38);
                Reap.Tears(ink, p, radius * .6f, ink.f - frames * .3f, 12, 21, frames * .7f, 1.2f, 38);
                Reap.Sun(ink, p, .12f * Reap.OutQuad(u) * (u < .85f ? 1f : (1f - u) / .15f), 1f, 1f, ink.f, 40);
            }));
        }

        // =====================================================================================
        //  THE CLONES
        // =====================================================================================
        /// <summary>Behind every fighter, in front of the pools and of the art's scene.</summary>
        const int CloneOrder = 840;

        /// <summary>A shadow of <paramref name="kage"/> rises out of a pool at <paramref name="at"/> in <paramref name="rise"/> seconds. Its eyes open last.</summary>
        public InkClone RequiemClone(Fighter kage, Vector2 at, float facing, float rise = .4f)
        {
            int index = _requiemClones++ % 3, order = CloneOrder + index * 2;
            var clone = new InkClone { At = at, Facing = facing, Alive = true };
            float up = Mathf.Max(1f, rise * 60f), now = 0f, ashAt = -1f, passAt = -1f, passOver = 12f, farX = at.x;
            Vector2 start = at;
            float ashOver = 14f;
            var fx = new InkPictureFx { life = 60f };
            if (!fx.picture.Take(kage, transform, order, .6f)) return clone;
            fx.picture.seed = 1f + index * 3.1f;
            clone.hand = () => fx.picture.There ? fx.picture.Hand : clone.At + new Vector2(clone.Facing * .42f, 1.2f);
            clone.repose = () => fx.picture.Take(kage, transform, order, .6f);
            clone.pass = (through, far, frames) =>
            {
                (passAt, passOver, farX, start) = (now, Mathf.Max(2, frames), far, clone.At);
                fx.picture.Take(kage, transform, order, .6f);
            };
            clone.ash = delay =>
            {
                if (ashAt >= 0f) return;
                ashAt = now + delay * 60f;
                float wait = delay * 60f, over = ashOver;
                Note(Reap.Draw(this, "RequiemAsh", wait + over + 16f, false, ink => Reap.Flakes(ink, clone.At, .95f, 1.8f, ink.f - wait, 34, 5 + index, over + 14f, CloneOrder + 10 - Order)));
            };
            fx.run = (p, f) =>
            {
                now = f;
                float risen = Reap.OutCubic(f / up);
                Vector2 on = start;
                p.way = Vector2.zero;
                if (passAt >= 0f)
                {
                    float u = Mathf.Clamp01((f - passAt) / passOver), dir = Mathf.Sign(farX - start.x);
                    on.x = Mathf.Lerp(start.x, farX, u);
                    float high = index switch
                    {
                        1 => u < .3f ? 0f : 1.05f * Reap.Hump((u - .3f) / .7f),                                                  // up through it
                        2 => u < .25f ? 1.6f * Reap.OutQuad(u / .25f) : 1.6f * (1f - Mathf.Pow(Mathf.Clamp01((u - .25f) / .5f), 1.5f)),   // down on it
                        _ => 0f,
                    };
                    on.y += high;
                    float speed = u < 1f ? 1f : Mathf.Max(0f, 1f - (f - passAt - passOver) / 6f);
                    p.way = new Vector2(-dir * .55f * speed, index == 2 && u is > .25f and < .8f ? .3f : index == 1 && u is > .3f and < .7f ? -.3f : 0f);
                }
                clone.At = on;
                p.at = on + Vector2.down * (1.75f * (1f - risen));
                (p.facing, p.floor) = (clone.Facing, start.y);
                p.eyes = f > up + 2f ? 1f : 0f;
                if (ashAt >= 0f && f >= ashAt)
                {
                    float g = (f - ashAt) / ashOver;
                    (p.fromTop, p.eaten) = (true, Mathf.Clamp01(g));
                    if (g >= 1f) return false;
                }
                return true;
            };
            _live.Add(fx);
            fx.Tick(0f);
            return clone;
        }

        // =====================================================================================
        //  THE BINDING
        // =====================================================================================
        /// <summary>
        /// A chain from <paramref name="from"/> to <paramref name="to"/>, read each frame, for <paramref name="life"/> seconds at most: out in five frames,
        /// taut in ten, its runes lit from the hand to the foe. <paramref name="drawn"/>: his own is in the picture already, so only the runes and the
        /// claws are drawn.
        /// </summary>
        public InkChain RequiemChain(Func<Vector2> from, Func<Vector2> to, float life, bool drawn = false)
        {
            var chain = new InkChain();
            float frames = life * 60f, let = -1f, hauledAt = -99f;
            int seed = _requiem.Count;
            Note(Reap.Draw(this, "RequiemChain", frames + 11f, false, ink =>
            {
                float f = ink.f;
                if (let < 0f && (chain.released || f >= frames)) let = f;
                if (chain.hauled) (chain.hauled, hauledAt) = (false, f);
                float home = let < 0f ? 0f : (f - let) / 10f;
                if (home >= 1f) { ink.End(); return; }
                Vector2 a = from(), b = to(), d = (b - a).sqrMagnitude > 1e-6f ? (b - a).normalized : Vector2.right;
                float reach = Reap.OutExpo((f + 1f) / 5f) * (1f - Reap.InCubic(home)), length = Vector2.Distance(a, b) * reach;
                if (length < .05f) return;
                float since = f - hauledAt, shiver = .02f * Mathf.Exp(-f * .12f) + (since < 40f ? .022f * Mathf.Exp(-since * .14f) : 0f);
                var line = new Reap.ChainLine2 { a = a, b = b, reach = reach, sag = drawn ? 0f : .2f * (1f - Reap.Smooth((f - 2f) / 12f)) + .1f * home, tremble = shiver, phase = f * 1.7f };
                const int Under = -1350;            // over the fighters, under his blows
                if (!drawn)
                {
                    Reap.Links(ink, line, Mathf.Max(3, Mathf.RoundToInt(length / .095f)), .034f, 1f, Mathf.Max(0f, 1f - f / 7f), Under);
                    Vector2 end = line.At(1f);
                    var weight = ink.On(Under + 4);
                    for (int i = 0; i <= 12; i++) weight.Add(end, end + KMath.Dir(i * 30f) * .058f, Reap.Reaper, Reap.Reaper);
                    var iron = ink.On(Under + 5);
                    for (int i = 0; i <= 12; i++) iron.Add(end, end + KMath.Dir(i * 30f) * .046f, Reap.Void, Reap.Void);
                }
                else if (home <= 0f) Reap.Claws(ink, b, d, Mathf.Clamp01(f / 5f), .2f, 1f, Under + 6 - 44);
                int n = drawn ? 5 : 3;
                Vector2 up = Reap.Across(d);
                if (up.y < 0f) up = -up;
                for (int i = 0; i < n; i++)
                {
                    float s = (i + .8f) / (n + .6f), t = f - 1.2f * i - 1f;
                    if (t <= 0f || s > reach + .02f) continue;
                    float light = Mathf.Max(1f - Reap.Smooth((t - 3f) / 9f), since < 40f ? 1f - Reap.Smooth((since - 1.5f * i) / 16f) : 0f);
                    Reap.Rune(ink, Vector2.LerpUnclamped(a, b, s) + Vector2.down * (line.sag * Mathf.Sin(Mathf.PI * s)), up, .17f * Mathf.Min(1f, Reap.OutCubic(t / 2f)), i + seed, light, 1f, Under + 10);
                }
            }));
            return chain;
        }

        // =====================================================================================
        //  THE CRESCENTS THAT STAY
        // =====================================================================================
        /// <summary>
        /// A black crescent through the foe that stays in the air until <see cref="RequiemClose"/>. It cuts along <paramref name="degrees"/>, then slides
        /// out and hangs round the foe: the three of them are the great seal. <paramref name="side"/> 1 cuts to the right, -1 to the left.
        /// </summary>
        public void RequiemCrescent(Vector2 at, float degrees, float size, float side)
        {
            if (_requiemCuts == 0) (_requiemShut, _requiemTurn) = (-1f, 0f);
            int slot = _requiemCuts++ % 3;
            float way = side >= 0f ? 1f : -1f, to = slot switch { 0 => 270f, 1 => 150f, _ => 30f }, start = KMath.Ang(-Reap.Across(KMath.Dir(degrees)) * way);
            if (way < 0f) start += 180f;            // the belly of a cut hangs down whichever way it went
            Note(Reap.Draw(this, "RequiemCrescent", 60f * 30f, false, ink =>
            {
                float f = ink.f, shut = _requiemShut < 0f ? 0f : Mathf.Clamp01((_requiemShut - 2f) / 9f);
                if (shut >= 1f) { ink.End(); return; }
                if (slot == 2 && f > 16f) _requiemTurn = (f - 16f) * .5f;
                float open = Reap.OutExpo((f + 1f) / 3.4f), settle = Reap.Smooth((f - 5f) / 16f), draw = 1f - .92f * Reap.InCubic(shut);
                float a = start + (Mathf.Repeat(to - start + 180f, 360f) - 180f) * settle + _requiemTurn, R = size * draw * (1f + .02f * Mathf.Sin(f * .23f));
                Vector2 F = at - KMath.Dir(a) * (R * .86f * (1f - settle));
                Reap.Crescent(ink, F, R, a - way * 58f, a - way * 58f + way * 116f * Mathf.Max(.04f, open), .3f - .05f * settle, .16f, alpha: 1f - Reap.Smooth((shut - .75f) / .25f));
                if (f < 2f) Reap.Slit(ink, at, KMath.Dir(degrees), size * .95f, .06f);
            }));
        }

        // =====================================================================================
        //  THE GUILLOTINE
        // =====================================================================================
        /// <summary>
        /// The two giant scythes open to the left and the right of the foe and wait, <paramref name="lead"/> seconds before the blow. They shut with
        /// <see cref="RequiemClose"/>, crossing in the foe, and go into the black with everything else.
        /// </summary>
        public void RequiemGuillotine(Vector2 at, float facing, float lead)
        {
            _requiemShut = -1f;
            float wait = Mathf.Max(2f, lead * 60f);
            const float R = 1.62f, Cross = R * .61f;
            Note(Reap.Draw(this, "RequiemScythes", wait + 90f, false, ink =>
            {
                float f = ink.f, open = Reap.OutCubic(f / 9f), hang = Mathf.Clamp01(f / wait), strain = Reap.InQuad(hang);
                float shut = _requiemShut < 0f ? 0f : Reap.OutExpo((_requiemShut + 1.2f) / 3f), gone = _requiemShut < 0f ? 0f : Mathf.Clamp01((_requiemShut - 7f) / 13f);
                if (gone >= 1f) { ink.End(); return; }
                float into = Reap.InCubic(gone), r = R * (1f - .86f * into), fade = 1f - Reap.Smooth((gone - .75f) / .25f);
                for (int side = -1; side <= 1; side += 2)
                {
                    float shiver = .02f * Mathf.Sin(f * 1.9f + side) * hang * (1f - shut), turned = Mathf.Lerp(-10f * strain, 81f, shut);
                    Vector2 F = new(at.x + side * Mathf.Lerp(.62f + .22f * strain, -Cross, shut) + shiver, at.y + Mathf.Lerp(.5f, Cross, shut));
                    F += (at - F) * into;
                    float a0 = 90f + side * (2f - turned), sweep = -side * 112f * Mathf.Max(.05f, shut > 0f ? 1f : open);
                    int order = side > 0 ? 10 : 0;
                    Reap.Crescent(ink, F, r, a0, a0 + sweep, .3f, .2f, alpha: fade, order: order);
                    // the haft stands square to the blade at its heel, as a scythe's does
                    float haft = 1.45f * open * (1f - gone);
                    if (haft < .05f) continue;
                    Vector2 heel = F + KMath.Dir(a0) * (r * .985f), along = KMath.Dir(a0 - side * 9f), n = Reap.Across(along);
                    for (int pass = 0; pass < 3; pass++)
                    {
                        var wood = ink.On((pass == 0 ? 42 : pass == 1 ? 43 : 45) + order, pass == 0 ? 1.2f : pass == 1 ? 0f : 1.6f);
                        Color c = (pass == 0 ? Reap.Reaper : pass == 1 ? Reap.Void : Reap.Orchid).WithA(fade);
                        float w = pass == 0 ? .054f : pass == 1 ? .042f : .006f, off = pass == 2 ? -.028f * side : 0f;
                        for (int j = 0; j <= 8; j++)
                        {
                            float t = j / 8f;
                            Vector2 p = heel + along * (haft * (t - .06f)) + n * (side * .1f * Mathf.Sin(Mathf.PI * t) + off), q = n * (w * (1f - .3f * t));
                            wood.Add(p + q, p - q, c, c);
                        }
                    }
                }
            }));
        }

        /// <summary>
        /// The blow of the two scythes: a cross of light, then the crescents, the scythes and the shadows all fall into one black sun, which goes out. With
        /// <paramref name="kill"/> the prism bursts out of it.
        /// </summary>
        public void RequiemClose(Vector2 at, float facing, bool kill)
        {
            const float R = .62f;
            _requiemShut = 0f;
            Note(Reap.Draw(this, "RequiemClose", kill ? 46f : 30f, true, ink =>
            {
                float f = ink.f;
                _requiemShut = f;
                if (f < 3f)
                    for (int side = -1; side <= 1; side += 2)
                        Reap.Slit(ink, at, KMath.Dir(90f + 38f * side), 1.75f * (1f - .1f * f), (f < 1f ? .13f : .1f) * (1f - .2f * f), 70);
                if (kill) Reap.PrismFall(ink, at, f - 3f, 38, 1.9f, 8, 40f, .018f);
                float g = f - 1.5f, u = g / 24f;
                if (g < 0f) return;
                Reap.Sun(ink, at, R * (g < 2f ? 1.1f : 1f) * (1f - Reap.InCubic((g - 6f) / 10f)) * Reap.OutCubic((g + 1f) / 2f), 1f, 1.5f - .9f * Mathf.Clamp01((g - 6f) / 10f), g, 66);
                Reap.Seal(ink, at, R * 2.1f, u, 3, 1f, 74f, 24, .25f);
                Reap.Tears(ink, at, R * 4.2f, g, 22, 8, 24f, 1.7f, 61);
            }));
            (_requiemCuts, _requiemClones) = (0, 0);
        }

        /// <summary>The art is over. <paramref name="cut"/>: it was broken off, and all of it is gone 8 frames later. Else what is left ends as it was going to.</summary>
        public void RequiemEnd(bool cut)
        {
            foreach (var (ink, serial) in _requiem)
                if (!ink.Over && ink.serial == serial && (cut || ink.name is "RequiemCrescent" or "RequiemScythes" or "RequiemChain" && _requiemShut < 0f)) ink.LetGo(8f);
            _requiem.Clear();
            (_requiemTurn, _requiemCuts, _requiemClones) = (0f, 0, 0);
        }
    }
}
