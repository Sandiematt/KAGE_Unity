using Kage.CombatLab;
using UnityEngine;
using static Kage.ActOnePlaces;
using A = Kage.RemAbilities;
using C = Kage.RemCues;

namespace Kage
{
    /// <summary>
    /// Corrupted Rem's second phase as it is seen (Boss/Abilities/RemAbilities.Arise.cs): the word that runs out along the deck as the picture of a distorted voice, the three wisps round him and what he makes of
    /// them, the arm that grows, and the spikes. His goblins are in Vfx.RemGoblins.cs.
    /// </summary>
    public partial class Vfx
    {
        // =====================================================================================  the wisps round him
        sealed partial class RemPresence
        {
            readonly Vector2[] _wispAt = new Vector2[3];
            readonly float[] _wispIs = new float[3];
            /// <summary>Smaller while he strikes: it is his hands that must be seen then.</summary>
            float _wispRoom = 1f;

            partial void Wisps(bool there)
            {
                Goblins();
                float entry = At(A.AriseEntry);
                bool his = there && RemLook.Phase(_f) == A.Arise && (entry < 0f || entry >= 114f);
                float sends = At(A.WispVolley), maw = At(A.WispMaw);
                float round = _time * 96f;
                _wispRoom = Mathf.MoveTowards(_wispRoom, _f.IsAttacking && sends < 0f && maw < 0f ? .62f : 1f, _dt * 4f);
                for (int i = 0; i < 3; i++)
                {
                    float a = (round + i * 120f) * Mathf.Deg2Rad, deep = Mathf.Sin(a);
                    Vector2 chest = _f.Pos + new Vector2(0f, 1.30f), to = chest + new Vector2(Mathf.Cos(a) * .80f, .16f * deep + .30f * Mathf.Sin(a * .5f + i));
                    bool gone = false, still = false;
                    if (sends >= 0f)
                    {
                        // they stand still before his hand, and each waits for its frame
                        Vector2 stands = A.WispStands(i);
                        to = _f.Pos + new Vector2(stands.x * _f.facing, stands.y);
                        gone = sends >= A.FirstWisp + i * A.WispBeat;
                        still = true;
                    }
                    else if (maw >= 0f)
                    {
                        // round and round and into one another between his hands; from there on they are one (RemMawGathers)
                        float into = Brush.Smooth(4f, 22f, maw);
                        to = Vector2.Lerp(to, RmBetween(_f) + KMath.Dir(maw * 21f + i * 120f) * (.34f * (1f - into)), TkQuick(maw / 10f));
                        gone = maw >= 22f;
                        still = true;
                    }
                    // one that has been sent grows again where it was, slowly
                    _wispIs[i] = !his || gone ? Mathf.Max(0f, _wispIs[i] - _dt * (gone ? 60f : 5f)) : Mathf.Min(1f, _wispIs[i] + _dt * 1.6f);
                    _wispAt[i] = (_wispAt[i] - to).sqrMagnitude > 9f || _wispIs[i] <= .02f ? to : KMath.Damp(_wispAt[i], to, still ? 26f : 15f, _dt);
                    if (_wispIs[i] <= .02f) continue;
                    RmWisp(still || deep < .1f ? _front : _behind, _wispAt[i], _wispIs[i] * (still ? 1.15f : (1f - .12f * deep) * _wispRoom), Vector2.up, _time, i * 31);
                    if (sends < 0f) continue;
                    float tell = sends - (A.FirstWisp + i * A.WispBeat - 10);
                    if (tell >= 0f && !gone) RmSpark(_front, _wispAt[i], .44f * (tell < 3f ? TkQuick((tell + 1f) / 3f) : 1f - .25f * (tell - 3f) / 7f), RmPale);
                }
            }
        }

        /// <summary>The place between his two hands.</summary>
        static Vector2 RmBetween(Fighter f) => Vector2.Lerp(RmPalm(f, out bool _), HandR(f), .5f) + new Vector2(f.facing * .10f, 0f);

        /// <summary>A small fire of ink: three tongues away from <paramref name="up"/>'s foot, a violet body, and a slit in it that looks at one.</summary>
        static void RmWisp(Ribbon r, Vector2 at, float size, Vector2 up, float t, int seed)
        {
            if (size < .04f) return;
            int beat = (int)(t * 15f);
            Vector2 n = new(-up.y, up.x);
            for (int pass = 0; pass < 4; pass++)
            {
                float more = pass == 0 ? .026f : pass == 1 ? .010f : pass == 2 ? -.012f : -.042f, half = (.105f + more) * size;
                Color c = pass == 0 ? RmInk : pass == 1 ? RmLight : pass == 2 ? RmDark : RmInk;
                TkHoop(r, at, half * .5f, half * .5f, c, 1f);
                if (pass == 3) break;
                for (int i = -1; i <= 1; i++)
                {
                    float h = (i == 0 ? .34f : .22f) * (.8f + .45f * TkDie(seed + beat + i * 7)) * size + more, sway = .06f * size * Mathf.Sin(t * 13f + i * 2f + seed);
                    RmTalon(r, at + n * (i * .050f * size), at + up * h + n * (i * .075f * size + sway), half * (i == 0 ? .74f : .50f), sway, seed + i, .10f, c);
                }
            }
            Vector2 slit = new(.052f * size, 0f);
            Brush.Splinter(r, at - slit, at + slit, 0f, .030f * size, .5f, RmLight);
            Brush.Splinter(r, at - slit * .8f, at + slit * .8f, 0f, .015f * size, .5f, RmSoft);
        }

        /// <summary>One in flight: the fire lies back along its way.</summary>
        internal void RemWispFlies(Transform follow, float seconds)
        {
            Vector2 last = follow.position, way = Vector2.right;
            int seed = Mathf.RoundToInt(last.y * 91f);
            Track("RemWispFlies", MeshKit.Alpha, Order + 44, seconds + .2f, (r, u) =>
            {
                if (follow == null) return false;
                float t = u * (seconds + .2f);
                Vector2 p = follow.position, d = p - last;
                if (d.sqrMagnitude > 1e-6f) way = d.normalized;
                last = p;
                Vector2 n = new(-way.y, way.x);
                float far = Mathf.Min(1f, t * 9f);
                for (int i = -1; i <= 1; i++)
                {
                    Vector2 end = p - way * ((i == 0 ? .95f : .62f) * far) + n * (.09f * i + .05f * Mathf.Sin(t * 30f + i * 2f));
                    RmTalon(r, p + n * (.04f * i), end, .085f, .05f * i, seed + (int)(t * 20f) + i, .25f, RmInk);
                    RmTalon(r, p + n * (.04f * i), Vector2.Lerp(p, end, .86f), .058f, .05f * i, seed + (int)(t * 20f) + i, .25f, i == 0 ? RmLight : RmMid);
                }
                RmWisp(r, p, 1.15f, -way, t, seed);
                // it can be parried: a pale edge before it
                TkHoop(r, p, .175f, .014f, RmPale, 1f, KMath.Ang(way) - 62f, KMath.Ang(way) + 62f);
                return true;
            });
        }

        internal void RemWispBreaks(Vector2 at, Vector2 way, bool met)
        {
            int seed = Mathf.RoundToInt(at.x * 83f + at.y * 17f);
            RemRound(at, .10f, met ? .62f : .36f, .026f, .24f, RmLight);
            Dyn("RemWispBreaks", MeshKit.Alpha, Order + 50, .34f, false, (r, u) =>
            {
                float go = TkQuick(u * 2.4f), left = 1f - Brush.Smooth(.25f, 1f, u);
                for (int i = 0; i < 7; i++)
                {
                    Vector2 d = KMath.Dir(i * 51f + 30f * TkDie(seed + i)), b = at + d * ((met ? .52f : .30f) * go * (.6f + .6f * TkDie(seed + i * 3))) + Vector2.up * (.25f * u);
                    RmTalon(r, at + d * (.08f + .2f * u), b, .046f * left, .06f, seed + i, .2f, RmInk);
                    RmTalon(r, at + d * (.08f + .2f * u), b, .026f * left, .06f, seed + i, .2f, i % 2 == 0 ? RmLight : RmSoft);
                }
            });
        }

        // =====================================================================================  three become one
        /// <summary>What they make between his hands: black that pulls everything to itself. From frame 26 its rim is torn and magenta, and grows until he lets it go.</summary>
        internal void RemMawGathers(Fighter f)
        {
            var m = f.move;
            Track("RemMawGathers", MeshKit.Alpha, Order + 46, 2f, (r, _) =>
            {
                if (!Playing(f, m) || f.MoveTime >= A.MawGoes) return false;
                float t = f.MoveTime, grown = Brush.Smooth(14f, 42f, t), hard = Brush.Smooth(24f, 28f, t), size = .08f + .25f * grown;
                Vector2 c = RmBetween(f);
                int beat = (int)(t / 2f);
                for (int i = 0; i < 9; i++)
                {
                    float u = Mathf.Repeat(t * .045f + i * .111f, 1f), a = i * 40f + 150f * u;
                    Vector2 from = c + KMath.Dir(a) * Mathf.Lerp(1.05f, size, u), to = c + KMath.Dir(a + 26f) * Mathf.Lerp(1.05f, size, Mathf.Min(1f, u + .22f));
                    Brush.Splinter(r, from, to, .05f, .030f * grown + .012f, .6f, RmInk);
                    Brush.Splinter(r, from, to, .05f, .012f * grown + .006f, .6f, RmLight);
                }
                RmMawBall(r, c, size, Mathf.Lerp(8f, 74f, hard) * (.75f + .25f * Mathf.Sin(t * .8f)), beat, hard, f.facing);
                return true;
            });
        }

        /// <summary>
        /// The maw itself: a head without a body, nothing but jaws. Torn rim, ink, teeth along both of them, one slit for an eye, and it snaps as it goes. <paramref name="wide"/>: degrees it is open,
        /// <paramref name="way"/>: where it looks, 1 or -1.
        /// </summary>
        static void RmMawBall(Ribbon r, Vector2 c, float size, float wide, int seed, float hard, float way)
        {
            Color rim = hard > .5f ? RmDoom : RmLight, second = hard > .5f ? RmDoomInk : RmDark;
            Vector2 At(float a, float far) { Vector2 d = KMath.Dir(a); return c + new Vector2(d.x * way, d.y) * far; }
            float half = wide * .5f;
            // the throat, seen between the jaws
            TkHoop(r, c, size * .36f, size * .36f, second, 1f);
            for (int pass = 0; pass < 3; pass++)
            {
                float more = pass == 0 ? .046f : pass == 1 ? .024f : -.006f, gap = half - (pass == 0 ? 7f : pass == 1 ? 4f : 0f);
                Color col = pass == 1 ? rim : RmInk;
                Vector2 root = c - new Vector2(way * size * (.16f - more), 0f);
                const int k = 26;
                r.Break();
                for (int i = 0; i <= k; i++)
                {
                    float u = i / (float)k, a = Mathf.Lerp(gap, 360f - gap, u), back = Mathf.Sin(Mathf.PI * u);
                    // smooth along the jaws, torn into hair behind
                    float torn = back * size * (.55f * TkDie(seed + i * 7) * (i % 2) + .05f);
                    r.Add(At(a, size + more + torn), root, col, col);
                }
                r.Break();
            }
            for (int jaw = -1; jaw <= 1; jaw += 2)
                for (int i = 0; i < 5; i++)
                {
                    float far = size * (.42f + .135f * i), h = size * (i % 2 == 0 ? .30f : .20f) * Mathf.Min(1f, half / 20f);
                    Vector2 a = At(jaw * half, far - size * .075f), b = At(jaw * half, far + size * .075f), tip = At(jaw * half, far) + new Vector2(0f, -jaw * h);
                    r.AddTriangle(a, tip, b, rim, rim, rim);
                }
            Vector2 eye = At(104f, size * .52f);
            Brush.Splinter(r, eye - new Vector2(way * size * .24f, -size * .10f), eye + new Vector2(way * size * .20f, -size * .06f), 0f, size * .085f, .6f, rim);
        }

        /// <summary>It runs: it snaps along the deck, black is thrown up behind it, and the deck stays broken where it has been.</summary>
        internal void RemMawRuns(Fighter f, Transform follow, float way, float seconds)
        {
            float floor = Floor(f), start = follow.position.x;
            Vector2 p = follow.position;
            int seed = Mathf.RoundToInt(start * 57f);
            Track("RemMawRuns", MeshKit.Alpha, Order + 44, seconds + .2f, (r, u) =>
            {
                if (follow == null) return false;
                float t = u * (seconds + .2f);
                p = follow.position;
                int beat = (int)(t * 20f);
                for (int i = 0; i < 6; i++)
                {
                    float back = .18f + .20f * i, k = TkDie(seed + beat + i * 3), h = (.62f - .08f * i) * (.6f + .7f * k);
                    if (Mathf.Abs(p.x - start) < back * .7f) continue;
                    Vector2 foot = new(p.x - way * back, floor), top = foot + new Vector2(-way * (.18f + .16f * k), h);
                    RmTalon(r, foot, top, .085f, -way * .07f, beat + i, .3f, RmDoom);
                    RmTalon(r, foot, top - Vector2.up * .02f, .066f, -way * .07f, beat + i, .3f, RmInk);
                }
                RmMawBall(r, new Vector2(p.x, floor + .38f), .36f, 52f + 44f * Mathf.Sin(t * 26f), beat, 1f, way);
                return true;
            });
            Track("RemMawScar", MeshKit.Alpha, UnderThem(f, 8), seconds + .9f, (r, u) =>
            {
                float t = u * (seconds + .9f);
                if (follow != null) p = follow.position;
                float left = follow != null ? 1f : 0f;
                RmVein(r, new Vector2(start, floor + .01f), new Vector2(p.x, floor + .01f), seed, .03f, .038f, RmInk, 14, .9f);
                if (left > 0f) RmVein(r, new Vector2(Mathf.Lerp(p.x, start, Mathf.Min(1f, 1.6f / Mathf.Max(.1f, Mathf.Abs(p.x - start)))), floor + .01f), new Vector2(p.x, floor + .01f), seed + 3, .03f, .018f, RmDoom, 8, 1f);
                return follow != null || t < .3f;
            });
        }

        internal void RemMawBreaks(Fighter f, Vector2 at, bool met)
        {
            RemDeckBurst(f, at.x, met ? .75f : .5f, met ? .95f : .5f, RmDoom);
            RemDeckRing(f, at.x, met ? 1.5f : .9f, .36f, RmDoom);
            if (met) GameFeel.Shake(.22f);
        }

        // =====================================================================================  Arise
        /// <summary>
        /// A voice as a machine draws it, torn and far too loud, standing on the deck: it runs out to both sides of <paramref name="x"/> and dies away where it began. <paramref name="reach"/> metres to each side,
        /// <paramref name="high"/> where it is loudest.
        /// </summary>
        internal void RemWord(Fighter f, float x, float reach, float high, float seconds, int order)
        {
            float floor = Floor(f) + .02f;
            int seed = Mathf.RoundToInt(x * 29f) + 5;
            Dyn("RemWord", MeshKit.Alpha, order, seconds, false, (r, u) =>
            {
                float front = reach * TkQuick(u * 1.25f), tail = reach * Brush.Smooth(.30f, 1f, u);
                int beat = (int)(u * seconds * 30f);
                const float step = .085f;
                int n = Mathf.CeilToInt(reach / step);
                for (int pass = 0; pass < 3; pass++)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        r.Break();
                        for (int i = 0; i <= n; i++)
                        {
                            float d = i * step;
                            if (d > front) break;
                            // two voices that do not agree, and on top of them what a broken speaker makes
                            float loud = Mathf.Exp(-Mathf.Pow((d - front * .82f) / (.30f * reach), 2f)) + .35f * (1f - d / reach);
                            float voice = Mathf.Abs(Mathf.Sin(d * 9.3f - u * 26f) * .6f + Mathf.Sin(d * 23.7f + u * 41f) * .4f), noise = TkDie(seed + i * 3 + beat * 17);
                            float h = high * loud * (.16f + .50f * voice + .55f * noise * noise) * Mathf.Clamp01((d - tail) * 2.5f + .0f) * (i % 2 == 0 ? 1f : .34f) * Mathf.Min(1f, (front - d) * 6f + .15f);
                            float w = h * (pass == 0 ? 1f : pass == 1 ? .86f : .42f) + (pass == 0 ? .034f : pass == 1 ? .014f : .004f) * Mathf.Clamp01(h * 30f);
                            Color c = pass == 0 ? RmInk : pass == 1 ? RmMid : RmLight;
                            Vector2 at = new(x + side * d, floor);
                            r.Add(at + new Vector2(0f, w), at - new Vector2(0f, w * .16f), c, c);
                        }
                        r.Break();
                    }
            });
        }

        /// <summary>The claw is in the deck: everything that lit it goes back into his hand, ring after ring, and there is no sound.</summary>
        internal void RemHush(Fighter f)
        {
            var m = f.move;
            Track("RemHush", MeshKit.Alpha, UnderThem(f, 7), 1f, (r, _) =>
            {
                if (!Playing(f, m) || f.MoveTime >= 54f) return false;
                float t = f.MoveTime - 34f;
                Vector2 c = new(RmPalm(f, out bool _).x, Floor(f) + .015f);
                GameFeel.vignettePulse = Mathf.Max(GameFeel.vignettePulse, .22f * Mathf.Clamp01(t / 8f));
                for (int i = 0; i < 4; i++)
                {
                    float u = Mathf.Repeat(t / 20f + i * .25f, 1f);
                    RmHoop(r, c, Mathf.Lerp(3.2f, .15f, u * u), .010f + .022f * u, i % 2 == 0 ? RmMid : RmDark, .15f);
                }
                return true;
            });
        }

        /// <summary>He roars: rings that are not round go out from his mouth, and the air before it is torn into strips.</summary>
        internal void RemRoars(Fighter f, float frames, float size, Color body)
        {
            var m = f.move;
            float began = f.MoveTime;
            int seed = f.moveFrame * 7;
            bool hard = body == RmDoom;
            Track("RemRoars", MeshKit.Alpha, UnderThem(f, 5), 1.5f, (r, _) =>
            {
                if (!Playing(f, m) || f.MoveTime > began + frames) return false;
                float t = f.MoveTime - began, left = 1f - Brush.Smooth(frames * .6f, frames, t);
                Vector2 c = Eyes(f) + new Vector2(f.facing * .05f, -.14f);
                int beat = (int)(t / 3f);
                for (int i = 0; i < 4; i++)
                {
                    float u = Mathf.Repeat(t / 14f + i * .25f, 1f);
                    if (t / 14f + i * .25f < (i == 0 ? 0f : .25f)) continue;
                    float rad = Mathf.Lerp(.25f, 2.7f, u) * size;
                    for (int pass = 0; pass < 2; pass++)
                    {
                        r.Break();
                        for (int k = 0; k <= 36; k++)
                        {
                            // never whole, or it would be a web: every ring is torn in other places
                            if (TkDie(seed + i * 13 + (k + beat * 2) / 5 * 7) < .42f) { r.Break(); continue; }
                            float w = ((pass == 0 ? .052f : .032f) * (1f - u) + .004f) * left, off = rad * (1f + .07f * (TkDie(seed + k % 36 * 5 + i * 31 + beat) - .5f));
                            Vector2 d = KMath.Dir(k * 10f);
                            r.Add(c + d * (off + w), c + d * (off - w), pass == 0 ? RmInk : body, pass == 0 ? RmInk : body);
                        }
                        r.Break();
                    }
                }
                for (int i = 0; i < 9; i++)
                {
                    float k = TkDie(seed + beat * 3 + i * 5), a = i * 40f + 34f * k;
                    Vector2 d = KMath.Dir(a);
                    float near = (.5f + .5f * k) * size, far = near + (.6f + 1.2f * k) * size;
                    Brush.Splinter(r, c + d * near, c + d * far, 0f, .034f * left, .4f, RmInk);
                    Brush.Splinter(r, c + d * (near + .03f), c + d * (far - .05f), 0f, .016f * left, .4f, i % 3 == 0 && !hard ? RmSoft : body);
                }
                return true;
            });
        }

        /// <summary>A pool by itself: the deck gives way, and shuts again.</summary>
        internal void RemWell(Fighter f, float x, float seconds)
        {
            float floor = Floor(f);
            int seed = Mathf.RoundToInt(x * 77f);
            Dyn("RemWell", MeshKit.Alpha, UnderThem(f, 7), Mathf.Max(.1f, seconds), false, (r, u) =>
                RmPool(r, x, floor, .46f, TkQuick(u * seconds * 7f) * (1f - Brush.Smooth(.72f, 1f, u)), u * seconds, seed, RmLight, RmSoft));
        }

        // =====================================================================================  the long arm
        /// <summary>His arm is more than it was: ink runs from his shoulder into the claw behind him, and when it comes, all of that comes with it.</summary>
        internal void RemArmGrows(Fighter f)
        {
            var m = f.move;
            Track("RemArmGrows", MeshKit.Alpha, Order + 40, 1.6f, (r, _) =>
            {
                if (!Playing(f, m) || f.Vanished || f.MoveTime > 46f) return false;
                float t = f.MoveTime, grown = TkQuick((t - 12f) / 8f), goes = Mathf.Clamp01((t - 28f) / 3f), left = 1f - Brush.Smooth(35f, 46f, t);
                Vector2 chest = Chest(f) + new Vector2(0f, .14f), palm = RmPalm(f, out bool _);
                Vector2 back = f.Pos + new Vector2(-f.facing * (.72f + .42f * grown), 1.02f + .05f * Mathf.Sin(t * .9f)), front = f.Pos + new Vector2(f.facing * 1.95f, 1.20f);
                Vector2 hand = Vector2.Lerp(Vector2.Lerp(palm, back, grown), front, goes);
                int beat = (int)(t / 3f);
                for (int pass = 0; pass < 3; pass++)
                    for (int i = -1; i <= 1; i++)
                    {
                        float half = (i == 0 ? .085f : .050f) * grown * left + (pass == 0 ? .022f : pass == 1 ? .008f : -.012f) * left;
                        if (half < .006f) continue;
                        Vector2 a = chest + new Vector2(0f, i * .07f), bow = new(0f, (goes > 0f ? .05f : -.16f) * (1f + .4f * i));
                        Vector2 mid = Vector2.Lerp(a, hand, .5f) + bow + new Vector2(0f, .03f * (TkDie(beat * 5 + i) - .5f));
                        Color c = pass == 0 ? RmInk : pass == 1 ? i == 0 ? RmLight : RmMid : RmInk;
                        RmBand(r, a, mid, hand, half * .75f, half * 1.25f, c);
                    }
                // three talons on the end of it, spread until it goes
                Vector2 way = goes > 0f ? new Vector2(f.facing, 0f) : (hand - chest).normalized, n = new(-way.y, way.x);
                for (int i = -1; i <= 1; i++)
                {
                    Vector2 tip = hand + way * (.42f * grown) + n * (i * Mathf.Lerp(.20f, .09f, goes));
                    RmTalon(r, hand + n * (i * .05f), tip, .062f * grown * left, .03f * i, 7 + i, .15f, RmInk);
                    RmTalon(r, hand + n * (i * .05f), tip, .040f * grown * left, .03f * i, 7 + i, .15f, RmLight);
                    RmTalon(r, hand + n * (i * .05f), tip, .018f * grown * left, .03f * i, 7 + i, .15f, RmInk);
                }
                return true;
            });
        }

        /// <summary>A band through three places, this wide at its root and at its end.</summary>
        static void RmBand(Ribbon r, Vector2 a, Vector2 mid, Vector2 b, float wa, float wb, Color c)
        {
            const int k = 12;
            r.Break();
            Vector2 over = mid * 2f - (a + b) * .5f, before = a;
            for (int i = 0; i <= k; i++)
            {
                float t = i / (float)k, w = Mathf.Lerp(wa, wb, t);
                Vector2 p = (1f - t) * (1f - t) * a + 2f * t * (1f - t) * over + t * t * b, next = i == 0 ? Vector2.Lerp(a, over, .1f) - a : p - before, n = new Vector2(-next.y, next.x).normalized;
                before = p;
                r.Add(p + n * w, p - n * w, c, c);
            }
            r.Break();
        }

        // =====================================================================================  the leap
        /// <summary>He tears himself off the deck: the black he stood in comes with him for a way.</summary>
        internal void RemLeaves(Fighter f)
        {
            float x = f.Pos.x, floor = Floor(f);
            var m = f.move;
            RemDeckRing(f, x, 1.1f, .34f);
            RemDeckBurst(f, x, .55f, .42f, RmMid);
            Track("RemLeaves", MeshKit.Alpha, UnderThem(f, 4), 1f, (r, _) =>
            {
                if (!Playing(f, m) || f.MoveTime > 44f) return false;
                float t = f.MoveTime - 14f, left = 1f - Brush.Smooth(7f, 18f, t);
                Vector2 to = Hips(f);
                for (int i = 0; i < 3; i++)
                {
                    Vector2 a = new(x + (i - 1) * .24f, floor), b = Vector2.Lerp(a, to, .94f - .22f * i * (1f - left)), mid = Vector2.Lerp(a, b, .5f) + new Vector2(-f.facing * .20f + .10f * (i - 1), -.10f);
                    for (int pass = 0; pass < 2; pass++) RmBand(r, a, mid, b, (pass == 0 ? .150f : .122f) * left, (pass == 0 ? .050f : .030f) * left, pass == 0 ? RmMid : RmInk);
                }
                return true;
            });
        }

        /// <summary>Where a spike will stand: a torn magenta crack in the deck that opens, and three small points out of it.</summary>
        internal void RemSpikeMark(Fighter f, Transform follow, float seconds, Vector2 size)
        {
            Vector2 at = follow.position;
            int seed = Mathf.RoundToInt(at.x * 63f);
            Track("RemSpikeMark", MeshKit.Alpha, UnderThem(f, 5), seconds + .1f, (r, u) =>
            {
                float t = u * (seconds + .1f), k = Mathf.Clamp01(t / seconds);
                if (follow == null || k >= 1f) return false;
                float half = size.x * .5f * Mathf.Lerp(.55f, 1.05f, TkQuick(k * 3f));
                TkHoop(r, at + Vector2.up * .012f, half * .5f, half * .5f + .02f, RmInk, .17f);
                TkHoop(r, at + Vector2.up * .012f, half, .016f + .014f * k, RmDoom, .17f);
                for (int i = 0; i < 3; i++)
                {
                    float h = (.06f + .13f * k) * (.7f + .6f * TkDie(seed + i + (int)(t * 16f)));
                    Vector2 foot = at + new Vector2((i - 1) * half * .5f, 0f);
                    RmTalon(r, foot, foot + new Vector2((i - 1) * .03f, h + .02f), .034f, 0f, seed + i, .1f, RmInk);
                    RmTalon(r, foot, foot + new Vector2((i - 1) * .03f, h), .020f, 0f, seed + i, .1f, RmDoom);
                }
                return true;
            });
        }

        /// <summary>It stands: three thorns of ink with a magenta edge, as high as his hip, and they sink again.</summary>
        internal void RemSpikeStands(Fighter f, Vector2 at, Vector2 size)
        {
            int seed = Mathf.RoundToInt(at.x * 63f);
            float lean = Mathf.Sign(at.x - f.Pos.x) * .16f;
            GameFeel.Shake(.07f);
            Dyn("RemSpikeStands", MeshKit.Alpha, Order + 42, .46f, false, (r, u) =>
            {
                float up = TkQuick(u * 7f) * (1f - Brush.Smooth(.45f, 1f, u));
                for (int pass = 0; pass < 3; pass++)
                    for (int i = 0; i < 4; i++)
                    {
                        float s = (i - 1.5f) / 1.5f, h = (1f - .28f * Mathf.Abs(s) + .12f * TkDie(seed + i)) * (size.y + .30f) * up;
                        Vector2 foot = at + new Vector2(s * size.x * .36f, -.01f), tip = foot + new Vector2(lean + s * .10f, h);
                        if (h < .04f) continue;
                        RmTalon(r, foot, tip, pass == 0 ? .098f : pass == 1 ? .078f : .050f, lean * .2f, seed + i, .12f, pass == 1 ? RmDoom : RmInk);
                    }
            });
        }

        // =====================================================================================  the pressure
        /// <summary>He folds over himself and everything near is drawn to him: torn magenta, for nothing stops what comes of it.</summary>
        internal void RemRoarGathers(Fighter f)
        {
            var m = f.move;
            Track("RemRoarGathers", MeshKit.Alpha, UnderThem(f, 5), 1f, (r, _) =>
            {
                if (!Playing(f, m) || f.MoveTime >= 22f) return false;
                float u = Mathf.Clamp01((f.MoveTime - 4f) / 18f);
                Vector2 c = Chest(f);
                for (int i = 0; i < 12; i++)
                {
                    float k = TkDie(i * 7 + (int)(f.MoveTime / 2f)), at = Mathf.Lerp(1.9f, .45f, Mathf.Repeat(u * 1.6f + k, 1f));
                    Vector2 d = KMath.Dir(i * 30f + 16f * k);
                    Brush.Splinter(r, c + d * at, c + d * (at + .34f), 0f, .030f, .3f, RmInk);
                    Brush.Splinter(r, c + d * (at + .02f), c + d * (at + .30f), 0f, .015f, .3f, i % 2 == 0 ? RmDoom : RmMid);
                }
                return true;
            });
        }

        // =====================================================================================  the cues
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void RegisterRemArise()
        {
            RmOn(C.AriseClaw, "crush_lands", (v, f, _, _) => v.RemSlams(f, .50f, .85f), _ => .85f);
            RmOn(C.AriseSilence, null, (v, f, _, _) => v.RemHush(f));
            RmOn(C.AriseWord, "siphon_open", (v, f, _, _) =>
            {
                f.CombatAudio?.PlayAt(f.Pos, "boss_rem_phase3_hang", pitch: .7f);
                float x = f.Pos.x + f.facing * .5f;
                v.RemWord(f, x, 7.5f, 1.15f, 1.15f, v.UnderThem(f, 9));
                v.RemDeckRing(f, x, 3.2f, .55f);
                v.RemShock(f);
                GameFeel.Shake(.38f);
                GameFeel.Punch(.14f);
            }, _ => .75f);
            RmOn(C.AriseWell, "rift_runs", (v, f, at, a) => v.RemWell(f, at.x, a.seconds), _ => .82f);
            RmOn(C.AriseRoars, "phase3_roar", (v, f, _, _) =>
            {
                v.RemRoars(f, 18f, 1.25f, RmLight);
                GameFeel.Shake(.45f);
                GameFeel.Punch(.12f);
            });
            RmOn(C.AriseWisps, "phase3_wisps", (v, f, _, _) =>
            {
                for (int i = 0; i < 3; i++) v.RemSpark(f.Pos + new Vector2(.66f * Mathf.Cos(i * 2.1f), 1.3f + .2f * Mathf.Sin(i * 2.1f)), .34f, 14f, RmLight, 45f);
            });
            RmOn(C.PackCalls, "siphon_open", (v, f, _, _) =>
            {
                v.RemWord(f, f.Pos.x + f.facing * .2f, 3.2f, .42f, .55f, v.UnderThem(f, 9));
                v.RemSpark(RmPalm(f, out bool _), .30f, 12f, RmLight, 45f);
                GameFeel.Shake(.10f);
            }, _ => 1.15f);

            RmOn(C.WispTell, "glint", null, _ => 1.1f);
            RmOn(C.WispFlies, "siphon_wisp", (v, f, _, a) => { if (a.follow != null) v.RemWispFlies(a.follow, a.seconds); });
            RmOn(C.WispMeets, "scar_shard_hit", (v, f, at, a) => v.RemWispBreaks(at, a.dir, true));
            RmOn(C.WispSpent, null, (v, f, at, a) => v.RemWispBreaks(at, a.dir, false));
            RmOn(C.MawGathers, "siphon_orbs", (v, f, _, _) => v.RemMawGathers(f), _ => .8f);
            RmOn(C.MawRuns, "rift_runs", (v, f, _, a) => { if (a.follow != null) v.RemMawRuns(f, a.follow, a.dir.x >= 0f ? 1f : -1f, a.seconds); });
            RmOn(C.MawMeets, "rift_hit", (v, f, at, _) => v.RemMawBreaks(f, at, true));
            RmOn(C.MawSpent, null, (v, f, at, _) => v.RemMawBreaks(f, at, false));

            RmOn(C.ArmGrows, "chain", (v, f, _, _) => v.RemArmGrows(f), _ => .7f);
            RmOn(C.LeapLeaves, "crush_leaps", (v, f, _, _) => v.RemLeaves(f));
            RmOn(C.LeapLands, "crush_lands", (v, f, _, _) => v.RemSlams(f, .70f, 1f));
            RmOn(C.SpikeMark, "scar_mark", (v, f, _, a) => { if (a.follow != null) v.RemSpikeMark(f, a.follow, a.seconds, a.size); });
            RmOn(C.SpikeStands, "rift_hit", (v, f, at, a) => v.RemSpikeStands(f, at, a.size), _ => 1.2f);

            RmOn(C.RoarGathers, "siphon_fold", (v, f, _, _) => v.RemRoarGathers(f));
            RmOn(C.RoarBursts, "void_push", (v, f, _, _) =>
            {
                v.RemRoars(f, 14f, .85f, RmDoom);
                v.RemDeckRing(f, f.Pos.x, 2.0f, .36f, RmDoom);
                GameFeel.Shake(.26f);
            });
        }
    }
}
