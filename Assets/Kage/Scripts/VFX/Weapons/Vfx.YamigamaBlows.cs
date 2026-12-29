using System;
using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The reaper chain in a fight: swings, casts, hits, the hook and its reap, the parry, and the new moves of docs/yamigama-moves.md.
    /// <see cref="YamigamaFx"/> calls them. Swings and casts run on the fighter's own time, so a hit-stop holds them; contacts run on real time.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>A contact in the air. The hook's reap, which comes on the same frame, takes its place.</summary>
        internal sealed class ReaperContact { public bool quiet; }

        /// <summary>The half sign on a hooked foe. It hangs there until the mark is spent or runs out.</summary>
        internal sealed class ReaperSign { public Fighter on; public float left; public bool gone; }

        /// <summary>The middle of a fighter's chest: on his drawing where it says, else on the skeleton under it.</summary>
        internal static Vector2 ChestOf(Fighter f)
        {
            if (f == null) return Vector2.zero;
            if (f.Sprites != null && f.Sprites.Point(SpritePoint.Chest, out var at, out _)) return at;
            return f.rig != null ? Vector2.Lerp(f.rig.Bone(B.Chest).position, f.rig.Bone(B.Neck).position, .5f) : f.Pos + Vector2.up * 1.1f;
        }

        static partial class Reap
        {
            /// <summary>Three black tears that run from a place towards a hand: what he hauls in.</summary>
            public static void Haul(Ink ink, Vector2 at, Vector2 pull, float reach, float f, int order = 48)
            {
                Vector2 q = Across(pull);
                for (int i = 0; i < 3; i++)
                {
                    float t = Mathf.Clamp01((f - 1.2f * i) / 9f);
                    if (t <= 0f || t >= 1f) continue;
                    Vector2 a = at + q * (.17f * (i - 1));
                    float e = t * t * (3f - 2f * t), w = .03f * (1f - .5f * t), fade = 1f - Smooth((t - .7f) / .3f);
                    Vector2 p0 = a + pull * (reach * Mathf.Max(0f, e - .3f)), p1 = a + pull * (reach * e);
                    var tear = ink.On(order);
                    for (int j = 0; j <= 8; j++)
                    {
                        float s = j / 8f, ww = w * Hump(s * .9f + .05f) * (.4f + .6f * s);
                        Vector2 p = Vector2.Lerp(p0, p1, s);
                        tear.Add(p + q * (ww * 1.2f), p - q * ww, Reaper.WithA(fade), Void.WithA(fade));
                    }
                }
            }

            /// <summary>
            /// Half a black sun with one hook round it: the left half (<paramref name="side"/> -1) is the hook's sign, the right one the reap's. Together
            /// they are whole.
            /// </summary>
            public static void Half(Ink ink, Vector2 at, float R, int side, float alpha, float corona, float f, float lean = 12f, int order = 56)
            {
                if (R < .01f || alpha <= .004f) return;
                float from = (side < 0 ? 90f : -90f) + lean;
                var body = ink.On(order);
                Color black = Void.WithA(.97f * alpha), hot = Orchid.WithA(alpha);
                for (int i = 0; i <= 20; i++) body.Add(at, at + KMath.Dir(from + 9f * i) * R, black, black);
                var rim = ink.On(order + 1, 2f);
                for (int i = 0; i <= 24; i++)
                {
                    float t = i / 24f, w = R * (.1f + .14f * Hump(t) * (.6f + .4f * Mathf.Sin(t * 9f + f * .25f))) * corona;
                    Vector2 d = KMath.Dir(from + 180f * t);
                    rim.Add(at + d * (R * .95f), at + d * (R + w), hot, Reaper.WithA(0f));
                }
                rim.Break();
                Vector2 a = at + KMath.Dir(from) * R, b = at + KMath.Dir(from + 180f) * R, n = Across((b - a).normalized);
                for (int i = 0; i <= 8; i++)
                {
                    float t = i / 8f, w = R * .045f * Hump(t);
                    Vector2 p = Vector2.Lerp(a, b, t);
                    rim.Add(p + n * w, p - n * w, hot, hot);
                }
                Hook(ink, at, R * 1.72f, from + 22f, 1f, alpha, 128f, .26f, order - 46);
            }

            /// <summary>The arcs of the whirled chain: black blades that chase one another round his fist, the far half behind him.</summary>
            public static void Ring(Ink ink, Vector2 at, float rx, float ry, float head, float way, float lean, float alpha, int behind)
            {
                const int Arcs = 3;
                const float Span = 96f, Width = .135f;
                if (rx < .05f || alpha <= .004f) return;
                for (int back = 0; back < 2; back++)
                    for (int layer = 0; layer < 3; layer++)
                    {
                        var ribbon = ink.On((back == 1 ? behind : 44) + layer, layer == 0 ? 1.3f : layer == 1 ? 0f : 2f);
                        for (int i = 0; i < Arcs; i++)
                        {
                            bool on = false;
                            ribbon.Break();
                            for (int j = 0; j <= 32; j++)
                            {
                                float t = j / 32f, a = head + 360f * i / Arcs - way * Span * (1f - t);
                                bool far = Mathf.Sin(a * Mathf.Deg2Rad) > 0f;
                                if (far != (back == 1)) { if (on) ribbon.Break(); on = false; continue; }
                                on = true;
                                Vector2 p = E(a), inward = (at - p).normalized;
                                float w = Width * Hump(Mathf.Pow(t, 1.5f), .8f) * (far ? .62f : 1f) * Mathf.Min(1f, rx / .7f);
                                if (layer == 0) ribbon.Add(p - inward * (w * .12f + .012f), p + inward * (w + .004f), Reaper.WithA(alpha), Reaper.WithA(alpha));
                                else if (layer == 1) ribbon.Add(p, p + inward * w, Void.WithA(alpha), Void.WithA(alpha));
                                else ribbon.Add(p + inward * (w - .011f), p + inward * (w + .011f), Orchid.WithA(alpha), Orchid.WithA(alpha));
                            }
                        }
                    }
                for (int i = 0; i < Arcs; i++)
                {
                    float a = head + 360f * i / Arcs + way * 11f;
                    bool far = Mathf.Sin(a * Mathf.Deg2Rad) > 0f;
                    Rune(ink, E(a), Vector2.up, .15f * (far ? .7f : 1f) * Mathf.Min(1f, rx / .6f), i, .6f, alpha, far ? behind + 5 : 54);
                }
                Vector2 E(float a) => at + KMath.Rot(new Vector2(Mathf.Cos(a * Mathf.Deg2Rad) * rx, Mathf.Sin(a * Mathf.Deg2Rad) * ry), lean);
            }
        }

        // =====================================================================================
        //  SWINGS AND CASTS
        // =====================================================================================
        /// <summary>
        /// A blow of the sickle: a crescent round <paramref name="F"/> from its heel to its beak. It goes with him for <paramref name="live"/> frames and
        /// then shuts where it stands.
        /// </summary>
        internal void ReaperSwing(Fighter kage, Vector2 F, float R, float a0, float a1, float live, float thick, float life)
        {
            Vector2 from = kage.transform.position, at = F;
            Reap.Draw(this, "ReaperSwing", life, false, ink =>
            {
                if (ink.f <= live && kage != null) at = F + ((Vector2)kage.transform.position - from);
                Reap.SwingShape(ink, at, R, a0, a1, ink.f + 1f, live, thick, life);
            });
        }

        /// <summary>
        /// A cast of the chain: the runes light along it to the weight and run home again, and two claws shut on what the weight met. It stays on the
        /// drawn chain for as long as the drawing has one.
        /// </summary>
        internal void ReaperCast(Fighter kage, MoveDef move, Vector2 grip, Vector2 tip, float hold, int seed)
        {
            float length = Vector2.Distance(grip, tip);
            int n = Mathf.Clamp(Mathf.RoundToInt(length / .27f), 3, 7);
            bool on = true;
            Reap.Draw(this, "ReaperCast", 1.1f * (n - 1) + hold + .8f * (n - 1) + 9f, false, ink =>
            {
                float f = ink.f;
                if (on && kage != null)
                {
                    Vector2 a = kage.SeenWeapon(0f), b = kage.SeenWeapon(1f);
                    if ((b - a).sqrMagnitude > .85f * .85f && kage.move == move) (grip, tip) = (a, b);
                    else if (f > 2f) on = false;
                }
                Reap.Runes(ink, grip, tip, f + 1f, n, hold, seed);
                float shut = Mathf.Clamp01(f / 4f), gone = Reap.Smooth((f - 5f) / 6f);
                if (gone < 1f) Reap.Claws(ink, tip, (tip - grip).normalized, shut, .19f * (1f - .5f * gone), 1f - gone);
            });
        }

        /// <summary>A moment before a heavy blow: the shadows run into the weapon, and a small black sun swells on it and goes out as it strikes.</summary>
        internal void ReaperGather(Func<Vector2> at, float frames, float R, int seed)
        {
            Reap.Draw(this, "ReaperGather", frames, false, ink =>
            {
                Vector2 p = at();
                float u = ink.f / frames;
                Reap.Tears(ink, p, R, ink.f, 11, seed, frames, 1f, 30);
                Reap.Sun(ink, p, .075f * Reap.OutQuad(u) * (u < .86f ? 1f : (1f - u) / .14f), 1f, .9f, ink.f, 34);
            });
        }

        // =====================================================================================
        //  CONTACTS
        // =====================================================================================
        /// <summary>
        /// His blow lands: two frames of light along the cut, then the same place turned to black, and hooks that shut on it. No star and no ring: an
        /// eclipse.
        /// </summary>
        internal ReaperContact ReaperHit(Vector2 at, Vector2 dir, float size, int hooks, float side, int seed)
        {
            var contact = new ReaperContact();
            bool heavy = size > .6f;
            float life = heavy ? 21f : 16f;
            if (dir.sqrMagnitude < 1e-6f) dir = Vector2.right;
            Reap.Draw(this, "ReaperHit", life + 6f, true, ink =>
            {
                float f = ink.f;
                if (f < 2f) Reap.Slit(ink, at, dir, size * (heavy ? 1f : .85f) * (f < 1f ? 1.15f : 1f), size * (f < 1f ? .13f : .17f));
                // A hard edge catches the light right at contact, before the hooks close. A mark
                // spent on this blow already has its own flash in ReaperClose.
                if (contact.quiet) return;
                if (heavy && f < 3f)
                    Reap.Slit(ink, at, Reap.Across(dir), size * (.62f - .12f * f), .04f * (1f - f / 3f));
                if (f >= 2f)
                {
                    float d = Mathf.Clamp01((f - 2f) / (life * .75f));
                    Reap.Sun(ink, at, size * .34f * (1f - Reap.InCubic(d)) * (f > 3f ? 1f : 1.12f), 1f, 1f - .4f * d, f);
                }
                if (hooks > 0) Reap.Seal(ink, at, size, (f - 1f) / life, hooks, side, seed * 47f);
                Reap.Tears(ink, at, size * 1.25f, f - 1f, 7 + Mathf.RoundToInt(size * 9f), seed, life);
            });
            return contact;
        }

        /// <summary>A guard holds: the hooks shut half way, stop on it and crumble, and the shadows run back to his blade.</summary>
        internal void ReaperGuarded(Vector2 at, Vector2 dir, float side, int seed)
        {
            Vector2 back = -dir;
            var steel = new Color(.8f, .86f, 1f);
            Reap.Draw(this, "ReaperGuarded", 15f, true, ink =>
            {
                float f = ink.f, stop = Reap.OutCubic(f / 4f), crumble = Reap.Smooth((f - 5f) / 6f);
                if (f < 2f) Reap.Slit(ink, at, Reap.Across(dir), .3f, .045f);
                float a = KMath.Ang(dir);
                for (int i = -1; i <= 1; i += 2)
                    Reap.Hook(ink, at + back * .06f, .34f * (1f - .22f * stop), a + 180f + i * (118f - 34f * stop), -i, 1f - crumble, 86f, .3f, 0, Mathf.Max(.05f, stop));
                var arc = ink.On(58, 1.8f);
                for (int j = 0; j <= 14; j++)
                {
                    float t = j / 14f, w = .02f * Mathf.Sin(Mathf.PI * t) * (1f - f / 12f);
                    Vector2 d = KMath.Dir(a - 62f + 124f * t);
                    if (w > 0f) arc.Add(at + d * (.16f + w), at + d * (.16f - w), steel.WithA(1f - f / 12f), steel.WithA(1f - f / 12f));
                }
                Reap.Haul(ink, at, back, .75f, f - 2f);
            });
        }

        /// <summary>HOOKED: the left half of the sign shuts on the foe and hangs there while the mark lasts. It thins in the last third of a second.</summary>
        internal ReaperSign ReaperMark(Fighter foe, float frames)
        {
            var sign = new ReaperSign { on = foe, left = frames };
            float went = -1f;
            Reap.Draw(this, "ReaperMark", frames + 30f, false, ink =>
            {
                float f = ink.f;
                if (went < 0f && (sign.gone || sign.on == null || sign.left <= 0f)) went = f;
                float leave = went < 0f ? 0f : (f - went) / 6f;
                if (leave >= 1f) { ink.End(); return; }
                float land = Reap.OutBack(f / 7f), R = .15f * (1f + 1.6f * (1f - Mathf.Clamp01(f / 6f))) * (1f + .05f * Mathf.Sin(f * .21f));
                float thin = .4f + .6f * Mathf.Clamp01(sign.left / 20f);
                Reap.Half(ink, ChestOf(sign.on), R * thin * (1f - .6f * leave), -1, Reap.Smooth(f / 3f) * (1f - leave), .6f + .4f * Mathf.Sin(f * .21f), f, 12f - 50f * (1f - land));
            });
            return sign;
        }

        /// <summary>
        /// REAP: the right half of the sign comes home, for a few frames the black sun is whole, and it goes out inwards while the foe is hauled along
        /// <paramref name="pull"/>.
        /// </summary>
        internal void ReaperClose(Vector2 at, Vector2 pull, int seed)
        {
            const float R = .25f, Meets = 3f, Life = 20f;
            float side = pull.x <= 0f ? 1f : -1f;           // the other half comes from beyond the foe
            Reap.Draw(this, "ReaperClose", Life + Meets + 6f, true, ink =>
            {
                float f = ink.f;
                if (f < Meets)
                {
                    float away = 1f - Reap.InCubic(f / Meets);
                    Reap.Half(ink, at - new Vector2(R * .08f, 0f), R * .86f, -1, 1f, 1f, f, 12f + (side < 0f ? -70f * away : 0f));
                    Reap.Half(ink, at + new Vector2(R * .05f + side * .75f * away, .2f * away), R * .86f, 1, 1f, 1f, f, 12f + (side > 0f ? 70f * away : 0f));
                    return;
                }
                float g = f - Meets, u = g / Life;
                if (g < 2f) Reap.Slit(ink, at, KMath.Dir(78f), R * 3.1f, R * (g < 1f ? .34f : .24f), 66);
                if (u >= 1f) return;
                if (g >= 1f)
                {
                    float c = Reap.InCubic((g - 5f) / 11f);
                    Reap.Sun(ink, at, R * (g < 3f ? 1.12f : 1f) * (1f - c), 1f, 1.3f - .8f * c, g, 56);
                }
                Reap.Seal(ink, at, R * 2.35f, u, 3, 1f, 64f, 8, .18f);
                Reap.Tears(ink, at, R * 3.6f, g, 13, seed, 18f, 1.25f);
                Reap.Haul(ink, at, pull.normalized, 1.15f, g - 2f);
            });
        }

        /// <summary>
        /// A parry: the chain snaps taut across the blow, trembles, and is drawn in from both ends to where it met. A perfect one shuts the seal on the
        /// blow as well.
        /// </summary>
        internal void ReaperParry(Vector2 at, Vector2 toward, bool perfect, int seed)
        {
            Vector2 n = toward.sqrMagnitude > 1e-6f ? toward.normalized : Vector2.right, along = Reap.Across(n);
            if (along.y < 0f) along = -along;
            along = (along + n * .28f).normalized;
            float half = perfect ? .86f : .66f;
            int links = perfect ? 18 : 14, runes = perfect ? 5 : 3;
            Reap.Draw(this, "ReaperParry", perfect ? 24f : 19f, true, ink =>
            {
                float f = ink.f, home = Mathf.Clamp01((f - 9f) / 9f), e = Reap.InCubic(home);
                var line = new Reap.ChainLine2
                {
                    a = at - along * half, b = at + along * half, sideways = n, reach = 1f, gather = e,
                    bow = f < 1.5f ? -.3f * (1f - f / 1.5f) : .085f * Mathf.Cos((f - 1.5f) * 1.55f) * Mathf.Exp(-(f - 1.5f) * .3f),
                };
                if (home < 1f)
                {
                    Reap.Links(ink, line, links, .036f, 1f - Reap.Smooth((home - .8f) / .2f), 1f - Reap.Smooth((f - 3f) / 6f), 50);
                    for (int i = 0; i < runes; i++)
                    {
                        float s = (i + .5f) / runes, t = f - 1.2f - 2f * (1f - Mathf.Abs(2f * s - 1f));      // from the ends to the middle
                        if (t <= 0f || Mathf.Abs(s - .5f) < .05f) continue;
                        Reap.Rune(ink, line.At(s), along, .17f * Mathf.Min(1.2f, Reap.OutCubic(t / 2f) * 1.2f) * (1f - .7f * e), i + seed, 1f - Reap.Smooth((t - 2f) / 6f),
                            1f - Reap.Smooth((home - .7f) / .3f), 56);
                    }
                }
                if (f < 3f) Reap.Slit(ink, at, along, (perfect ? 1f : .72f) * (1f - .12f * f), (perfect ? .085f : .055f) * (1.1f - .3f * f), 64);
                if (!perfect) { Reap.Tears(ink, at, .55f, f - 2f, 8, seed, 12f); return; }
                if (f < 2f) return;
                Vector2 on = at + n * .16f;
                float d = Mathf.Clamp01((f - 2f) / 12f);
                Reap.Sun(ink, on, .17f * (1f - Reap.InCubic(d)), 1f, 1f - .4f * d, f);
                Reap.Seal(ink, on, .5f, (f - 1f) / 18f, 3, n.x >= 0f ? 1f : -1f, 30f);
                Reap.Tears(ink, on, .7f, f - 1f, 11, seed, 17f);
            });
        }

        // =====================================================================================
        //  THE NEW MOVES
        // =====================================================================================
        /// <summary>Reaper's Lasso: the ring of the whirled chain round his fist, wide while it turns and drawn in as the weight is thrown.</summary>
        internal void ReaperLasso(Fighter kage, MoveDef move)
        {
            float last = 0f, stopped = -1f;
            Vector2 hand = kage.Pos + Vector2.up * 1.75f;
            Reap.Draw(this, "ReaperLasso", 90f, false, ink =>
            {
                bool on = kage != null && kage.move == move && kage.state == FState.Attack;
                if (on) last = kage.MoveTime;
                else if (stopped < 0f) stopped = ink.f;
                float shut = Mathf.Max(Reap.InCubic((last - YamigamaMoves.LassoRingEnd) / 4f), stopped < 0f ? 0f : (ink.f - stopped) / 6f);
                if (shut >= 1f) { ink.End(); return; }
                float way = kage != null ? -Mathf.Sign(kage.facing) : -1f;
                const float Flat = .37f;
                float rx = YamigamaMoves.LassoRadius * Reap.OutCubic((last - 1f) / 9f) * (1f - shut), ry = rx * Flat;
                move.ChainAt(last, out _, out float angle, out _, out _);
                float head = way < 0f ? angle : 180f - angle, lean = -6.5f * way;         // the drawn circle is tilted up ahead of him
                if (on)
                {
                    Vector2 grip = kage.SeenWeapon(0f), tip = kage.SeenWeapon(1f), chain = tip - grip;
                    if (kage.Sprites != null && kage.Sprites.Point(SpritePoint.HandL, out var fist, out _)) hand = fist;
                    else if (chain.sqrMagnitude > .55f * .55f) hand = grip;
                    else hand = (Vector2)kage.transform.position + Vector2.up * 1.75f;
                    // the first blade of the ring runs on the drawn weight
                    Vector2 out_ = KMath.Rot(tip - hand, -lean);
                    if (out_.sqrMagnitude > .45f * .45f) head = Mathf.Atan2(out_.y / Flat, out_.x) * Mathf.Rad2Deg;
                }
                float strong = last < YamigamaMoves.LassoRing ? .55f + .45f * Reap.Smooth(last / YamigamaMoves.LassoRing) : 1f;
                int behind = kage != null && kage.rig != null ? kage.rig.baseOrder - 60 - Order : -3100;
                Reap.Ring(ink, hand, rx, ry, head, way, lean, strong * Reap.Smooth(last / 4f) * (1f - Reap.Smooth(shut)), behind);
            });
        }

        /// <summary>
        /// The tether's bite: cracks run through the deck to the weight, and two jaws of ink come up out of it and shut. They hold for
        /// <paramref name="held"/> frames, then they are torn open and fall back.
        /// </summary>
        internal void ReaperBite(Vector2 at, float held, int seed)
        {
            Reap.Draw(this, "ReaperBite", held + 9f, false, ink =>
            {
                float f = ink.f, u = Mathf.Clamp01((f + 1f) / 5f), torn = Mathf.Clamp01((f - held) / 8f);
                for (int core = 0; core < 2; core++)
                {
                    var crack = ink.On(core == 0 ? -7 : -6, core == 0 ? 0f : 1.8f);
                    Color ca = (core == 1 ? Reap.Orchid : Reap.Void).WithA(1f - torn), cb = (core == 1 ? Reap.Reaper : Reap.Void).WithA(1f - torn);
                    for (int i = 0; i < 7; i++)
                    {
                        float h = Reap.Rand(seed * 41 + i * 7), h2 = Reap.Rand(seed * 23 + i * 11), side = i % 2 == 0 ? 1f : -1f, length = .35f + .75f * h, from = 1f - Reap.OutExpo(u);
                        crack.Break();
                        for (int j = 0; j <= 6; j++)
                        {
                            float q = Mathf.Max(from, j / 6f), jag = j is > 0 and < 6 ? .018f * (j % 2 * 2 - 1) : 0f, w = (core == 1 ? .007f : .02f) * (.25f + .75f * q);
                            Vector2 p = at + new Vector2(side * length * (1f - q), -.02f - (.03f + .05f * h2) * (1f - q) - jag);
                            crack.Add(p + new Vector2(0f, w), p - new Vector2(0f, w), ca, cb);
                        }
                    }
                }
                float jaws = Reap.OutBack((f + 1f) / 5f) * (1f - Reap.InCubic(torn));
                if (jaws > .03f)
                    for (int side = -1; side <= 1; side += 2)
                        Reap.Hook(ink, at + new Vector2(0f, .02f), .36f * jaws, (side > 0 ? -8f : 188f) + side * 22f * (1f - u + torn), side, 1f, 112f, .4f, 2);
                if (f < 2f) Reap.Slit(ink, at + new Vector2(0f, .05f), Vector2.up, .4f, .06f);
                if (torn > 0f) Reap.Flakes(ink, at, .5f, .5f, f - held, 10, seed, 9f, 30);
            });
        }

        /// <summary>The scythe wheel: two crescents back to back round his body, the heavier on the drawn blade, while he turns over in the air.</summary>
        internal void ReaperWheel(Fighter kage, MoveDef move, float until)
        {
            Vector2 at = ChestOf(kage);
            float a = 0f, stopped = -1f, way = -Mathf.Sign(kage.facing);
            Reap.Draw(this, "ReaperWheel", 60f, false, ink =>
            {
                bool on = kage != null && kage.move == move && kage.MoveTime <= until + 1f;
                if (on)
                {
                    at = ChestOf(kage);
                    if (kage.Sprites != null && kage.Sprites.Point(SpritePoint.Hips, out var hips, out _)) at = Vector2.Lerp(at, hips, .5f);
                    a = KMath.Ang(kage.SeenWeapon(1f) - at);
                }
                else if (stopped < 0f) stopped = ink.f;
                float shut = stopped < 0f ? 0f : (ink.f - stopped) / 7f;
                if (shut >= 1f) { ink.End(); return; }
                float open = Reap.OutExpo((ink.f + 1f) / 3f), R = 1.12f * (1f - .75f * Reap.InCubic(shut)), fade = 1f - Reap.Smooth((shut - .6f) / .4f), run = way * 80f * shut;
                Reap.Crescent(ink, at, R, a + run - way * 168f * open, a + run + way * 8f, .3f, .2f, alpha: fade);
                Reap.Crescent(ink, at, R * .8f, a + run + 180f - way * 150f * open, a + run + 180f + way * 4f, .24f, .24f, alpha: fade * .96f, order: -10);
            });
        }

        /// <summary>
        /// The Shadow Reap: a crescent from either side, shut through the foe like shears. <paramref name="up"/>: the second blow, the same two torn
        /// through it the other way.
        /// </summary>
        internal void ReaperCross(Vector2 at, float size, bool up)
        {
            const float Life = 16f;
            Reap.Draw(this, "ReaperCross", Life, false, ink =>
            {
                float f = ink.f, open = Reap.OutExpo((f + 1f) / 3f), c = Mathf.Clamp01((f - 4f) / (Life - 4f)), fade = 1f - Reap.Smooth((c - .7f) / .3f), way = up ? -1f : 1f;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2 q = Reap.Across(KMath.Dir(90f + (up ? -30f : 34f) * side)) * side;
                    Vector2 F = at + q * ((size * .8f + (1f - open) * .7f * size) * (1f - .3f * Reap.InCubic(c)));
                    float a = KMath.Ang(at - F);
                    Reap.Crescent(ink, F, size * (1f - .35f * Reap.InCubic(c)), a - side * 66f * way, a + side * 62f * way, .24f * (1f - .5f * c), .16f, .55f * Reap.OutQuad(c),
                        Mathf.Max(.05f, open), fade, side > 0 ? 0 : 9);
                }
            });
        }
    }
}
