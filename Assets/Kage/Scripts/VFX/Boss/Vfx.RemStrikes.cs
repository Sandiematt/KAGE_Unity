using System.Collections.Generic;
using Kage.CombatLab;
using UnityEngine;
using static Kage.ActOnePlaces;
using C = Kage.RemCues;

namespace Kage
{
    /// <summary>
    /// Corrupted Rem as his blows are seen (docs/act4-sprite-moves/corrupted_rem.md, "Colours"): jagged violet ink with black round it, and a pale heart in what can be parried. Magenta, without any white, is what
    /// neither a guard nor a parry stops, and nothing else. Every colour is one of <see cref="CorruptedRemPartSet"/>'s.
    /// </summary>
    public sealed class RemLook : CombatLook
    {
        internal static readonly Color Ink = CorruptedRemPartSet.Abyss, Dark = CorruptedRemPartSet.Indigo, Mid = CorruptedRemPartSet.Necrotic, Light = CorruptedRemPartSet.Amethyst, Soft = CorruptedRemPartSet.Orchid,
            Pale = CorruptedRemPartSet.Pale, Doom = CorruptedRemPartSet.Doom, DoomInk = EchoPalette.UnblockableDark, Safe = CorruptedRemPartSet.Safe;

        /// <summary>The phase he is seen in.</summary>
        internal static int Phase(Fighter f) => f?.Phases?.Worn ?? 0;
        internal static bool Dooms(HitWindow w) => w is { level: HitLevel.Unblockable };
        /// <summary>A tear of the claw (<see cref="RemLines.Rend"/> and <see cref="RemLines.Doom"/> mark it on its first frame), and not a fist or a foot.</summary>
        internal static bool Claws(MoveDef m, HitWindow w)
        {
            if (m != null && w != null) foreach (var c in m.cues) if (c.frame == w.from && c.cue is C.ClawTear or C.DoomTear) return true;
            return false;
        }

        public override bool SpriteTrail => true;
        public override WeaponTrail Trail(Fighter f, TrailSlot slot, Transform parent, int order) => slot == TrailSlot.Blade ? new Vfx.RemTrail(f, parent) : new QuietTrail();
        public override bool Charge(Fighter f) => true;
        /// <summary>His stars say what a blow is, so each comes from the blow itself (<see cref="RemCues.PaleTell"/>, <see cref="RemCues.DoomTell"/>).</summary>
        public override bool Glint(Fighter f) => true;
        public override bool Hit(Fighter f, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            Vfx.I?.RemHit(Lands(f, w, p), dir, crit || w?.heavy == true, Dooms(w), Claws(f?.move, w));
            if (w is { heavy: true }) Vfx.I?.RemShock(f, .8f);
            return true;
        }
        public override bool Block(Fighter f, Vector2 p, Vector2 dir, HitWindow w)
        {
            Vfx.I?.RemBlock(Lands(f, w, p), -dir);
            return true;
        }
        public override void Armoured(Fighter f, in HitInfo info) => Vfx.I?.RemArmour(f);
        public override bool Quake(Fighter f, Vector2 ground) { Vfx.I?.RemDeckRing(f, ground.x, 1.3f, .36f); return true; }
        public override bool Telegraph(Fighter f, Vector2 ground, in CueArgs a) => false;
    }

    public partial class Vfx
    {
        static readonly Color RmInk = RemLook.Ink, RmMid = RemLook.Mid, RmLight = RemLook.Light, RmPale = RemLook.Pale, RmDark = RemLook.Dark, RmSoft = RemLook.Soft, RmDoom = RemLook.Doom, RmDoomInk = RemLook.DoomInk;

        // =====================================================================================  the shapes
        /// <summary>A talon: blunt at <paramref name="a"/>, a point at <paramref name="b"/>, its edges broken like torn paper. The same <paramref name="seed"/> breaks them in the same places.</summary>
        static void RmTalon(Ribbon r, Vector2 a, Vector2 b, float half, float bow, int seed, float torn, Color c, float from = 0f, float to = 1f)
        {
            Vector2 span = b - a;
            if (half < .002f || span.sqrMagnitude < 1e-4f) return;
            Vector2 n = new Vector2(-span.y, span.x).normalized;
            const int k = 13;
            r.Break();
            for (int i = 0; i <= k; i++)
            {
                float u = i / (float)k, t = Mathf.Lerp(from, to, u), w = half * Mathf.Pow(1f - t, .72f) * Mathf.Min(1f, .55f + 4f * t) * (from > 0f || to < 1f ? Mathf.Sqrt(Mathf.Sin(Mathf.PI * Mathf.Clamp(u, .01f, .99f))) : 1f);
                float off = torn * half * (TkDie(seed + i * 5) * 2f - 1f) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 1.05f));
                Vector2 p = a + span * t + n * (4f * bow * t * (1f - t) + off);
                float up = w * (1f + torn * (TkDie(seed + i * 3) * 1.5f - .5f)), down = w * (1f + torn * (TkDie(seed + i * 3 + 61) * 1.5f - .5f));
                r.Add(p + n * up, p - n * down, c, c);
            }
            r.Break();
        }

        /// <summary>The same in all its layers: ink, the dark of the claw, magenta, and the pale core.</summary>
        static void RmTornTalon(Ribbon r, Vector2 a, Vector2 b, float half, float bow, int seed, float torn)
        {
            Vector2 d = (b - a).normalized;
            RmTalon(r, a - d * .012f, b + d * (.02f + half * .5f), half + .017f, bow, seed, torn, RmInk);
            RmTalon(r, a, b + d * (half * .25f), half + .007f, bow, seed, torn, RmDoomInk);
            RmTalon(r, a, b, half, bow, seed, torn, RmDoom);
            RmTalon(r, a, b, half * .36f, bow, seed, torn * .5f, RmPale, .06f, .80f);
        }

        /// <summary>A strand of ink that hangs in the air: thick where it is held, a hair at its end, and it winds the more the further out. <paramref name="sway"/>: where in its winding it is.</summary>
        static void RmStrand(Ribbon r, Vector2 root, Vector2 way, float length, float wind, float sway, float half, Color c, float from = 0f, float to = 1f)
        {
            if (half < .002f || length < .03f) return;
            Vector2 n = new(-way.y, way.x);
            const int k = 15;
            r.Break();
            Vector2 before = root;
            for (int i = 0; i <= k; i++)
            {
                float u = i / (float)k, t = Mathf.Lerp(from, to, u), w = half * Mathf.Pow(1f - t, .8f) * Mathf.Min(1f, .30f + 5f * u) * (from > 0f || to < 1f ? Mathf.Sqrt(Mathf.Sin(Mathf.PI * Mathf.Clamp(u, .01f, .99f))) : 1f);
                Vector2 p = root + way * (length * t) + n * (wind * length * t * Mathf.Sin(t * 5.2f - sway)), d = i == 0 ? way : (p - before).normalized, side = new(-d.y, d.x);
                before = p;
                r.Add(p + side * w, p - side * w, c, c);
            }
            r.Break();
        }

        /// <summary>A crooked line from one place to another, broken at every step and thinner to its end.</summary>
        static void RmVein(Ribbon r, Vector2 a, Vector2 b, int seed, float wild, float half, Color c, int corners = 9, float end = .25f)
        {
            Vector2 span = b - a;
            if (half < .0015f || span.sqrMagnitude < 1e-4f) return;
            Vector2 n = new Vector2(-span.y, span.x).normalized;
            r.Break();
            for (int i = 0; i <= corners; i++)
            {
                float t = i / (float)corners, w = half * Mathf.Lerp(1f, end, t), off = i == 0 || i == corners ? 0f : (TkDie(seed + i * 11) * 2f - 1f) * wild;
                Vector2 p = a + span * t + n * off;
                r.Add(p + n * w, p - n * w, c, c);
            }
            r.Break();
        }

        /// <summary>A flat shape with four corners, in order.</summary>
        static void RmPlate(Ribbon r, Color c, Vector2 p, Vector2 q, Vector2 s, Vector2 t)
        {
            r.AddTriangle(p, q, s, c, c, c);
            r.AddTriangle(p, s, t, c, c, c);
        }

        /// <summary>A rent with the colour of what made it: ink outside, a body, a pale core.</summary>
        static void RmRent(Ribbon r, Vector2 a, Vector2 b, float half, float bow, int seed, Color body, float core = .34f)
        {
            TkGash(r, a, b, half + .020f * Mathf.Clamp01(half * 30f), bow, seed, .30f, RmInk);
            TkGash(r, a, b, half, bow, seed, .30f, body);
            if (core > 0f) TkGash(r, Vector2.Lerp(a, b, .08f), Vector2.Lerp(a, b, .92f), half * core, bow * .84f, seed + 31, .2f, RmPale);
        }

        /// <summary>A ring in two flat colours with ink round it, standing in the air or lying on the deck.</summary>
        static void RmHoop(Ribbon r, Vector2 c, float radius, float half, Color col, float flat = 1f, float from = 0f, float to = 360f)
        {
            if (half < .001f) return;
            TkHoop(r, c, radius, half + .012f, RmInk, flat, from, to);
            TkHoop(r, c, radius, half, col, flat, from, to);
        }

        internal void RemFlecks(Vector2 at, Vector2 along, int count, float spread, int seed, float size, float force, Color lit, float life = .44f, bool unscaled = false)
        {
            Vector2 n = new(-along.y, along.x);
            Dyn("RemFlecks", MeshKit.Alpha, Order + 52, life, unscaled, (r, u) =>
            {
                float t = u * life, left = 1f - u * u;
                for (int i = 0; i < count; i++)
                {
                    float side = i % 2 == 0 ? 1f : -1f, k = TkDie(seed + i * 7);
                    Vector2 p = at + along * ((TkDie(seed + i) * 2f - 1f) * spread) + n * (side * (.05f + (1.0f + 2.6f * k) * force * t)) + Vector2.down * (3.2f * t * t) + along * ((k - .5f) * 1.8f * t);
                    Vector2 e = KMath.Dir(seed * 11f + i * 73f + side * 460f * t) * (size * (.5f + k) * (1f + .9f * TkDie(seed + i * 13)) * left), q = new(-e.y * .42f, e.x * .42f);
                    float grow = (.010f + size * .12f) * left;
                    Vector2 w = e.normalized * grow, v = q.normalized * grow;
                    r.AddTriangle(p + e + w, p + q + v - e * .2f, p - q - v - e * .7f - w, RmInk, RmInk, RmInk);
                    Color c = i % 3 != 0 ? lit : lit == RmDoom ? RmDoomInk : RmPale;
                    r.AddTriangle(p + e, p + q - e * .2f, p - q - e * .7f, c, c, c);
                }
            });
        }

        internal void RemSpark(Vector2 at, float size, float frames, Color light, float turn = 0f)
        {
            Dyn("RemSpark", MeshKit.Alpha, Order + 54, frames / 60f, false, (r, u) => RmSpark(r, at, size * (u < .2f ? TkQuick(u / .2f) : 1f - Brush.Smooth(.2f, 1f, u)), light, turn));
        }

        /// <summary>A four-pointed spark: ink, its colour, and white-violet where it is hottest.</summary>
        static void RmSpark(Ribbon r, Vector2 at, float s, Color light, float turn = 0f)
        {
            if (s < .02f) return;
            Brush.Spark(r, at, turn, s, RmInk, light);
            if (light != RmPale && light != RmDoom) Brush.Spark(r, at, turn, s * .55f, light, RmPale);
        }

        internal void RemRound(Vector2 at, float from, float to, float half, float seconds, Color c, float flat = 1f)
        {
            Dyn("RemRound", MeshKit.Alpha, Order + 48, seconds, false, (r, u) => RmHoop(r, at, Mathf.Lerp(from, to, to > from ? TkQuick(u) : u * u), half * (to > from ? 1f - u : .45f + .55f * u), c, flat));
        }

        /// <summary>A ring that runs out over the deck, behind both of them.</summary>
        internal void RemDeckRing(Fighter f, float x, float radius, float seconds, Color? of = null)
        {
            Vector2 c = new(x, Floor(f) + .015f);
            Color body = of ?? RmLight;
            Dyn("RemDeckRing", MeshKit.Alpha, UnderThem(f, 8), seconds, false, (r, u) =>
            {
                float go = TkQuick(u * 1.15f), w = .034f * (1f - u);
                RmHoop(r, c, radius * go, w, u < .35f && body != RmDoom ? RmPale : body, .15f);
                TkHoop(r, c, radius * .58f * go, w * .55f, body, .15f);
            });
        }

        /// <summary>Ink that stands up where something has met the deck, and falls over.</summary>
        internal void RemDeckBurst(Fighter f, float x, float half, float high, Color body)
        {
            float floor = Floor(f);
            int seed = Mathf.RoundToInt(x * 53f);
            Dyn("RemDeckBurst", MeshKit.Alpha, Order + 31, .46f, false, (r, u) =>
            {
                float up = TkQuick(u * 4f), left = 1f - Brush.Smooth(.35f, 1f, u);
                for (int i = 0; i < 9; i++)
                {
                    float s = i / 4f - 1f, k = TkDie(seed + i * 5), h = high * (1.15f - .7f * Mathf.Abs(s)) * (.6f + .6f * k) * up * left;
                    Vector2 foot = new(x + s * half * .8f, floor), top = foot + new Vector2(s * half * (.35f + .5f * u), h);
                    if (h < .05f) continue;
                    float w = (.042f + .030f * k) * left, bow = .10f * s * h;
                    RmTalon(r, foot, top + Vector2.up * .05f, w + .016f, bow, seed + i, .20f, RmInk);
                    RmTalon(r, foot, top, w, bow, seed + i, .20f, body);
                    RmTalon(r, foot, Vector2.Lerp(foot, top, .9f), w * .40f, bow * .9f, seed + i, .12f, body == RmDoom ? RmDoomInk : RmSoft);
                }
            });
        }

        // =====================================================================================  what his blows do
        internal void RemHit(Vector2 p, Vector2 dir, bool heavy, bool hard, bool claw)
        {
            dir = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right;
            Vector2 n = new(-dir.y, dir.x);
            float size = heavy ? .78f : .50f;
            int seed = Mathf.RoundToInt(p.x * 97f + p.y * 31f);
            Color body = hard ? RmDoom : RmLight;
            Dyn("RemHit", MeshKit.Alpha, Order + 52, heavy ? .34f : .26f, true, (r, u) =>
            {
                float t = TkQuick(u * 2.2f), left = 1f - Brush.Smooth(.25f, 1f, u);
                if (claw)
                    // three talons have gone through: long, side by side
                    for (int i = -1; i <= 1; i++)
                    {
                        Vector2 at = p + n * (i * .15f * size / .5f), slant = (dir + n * .30f).normalized;
                        RmRent(r, at - slant * (size * .85f * t), at + slant * (size * (1f - .12f * Mathf.Abs(i)) * t), .052f * left * (i == 0 ? 1.2f : 1f), .03f * i, seed + i * 17, body, hard ? 0f : .34f);
                    }
                for (int pass = 0; pass < 3; pass++)
                    for (int i = 0; i < (heavy ? 13 : 9); i++)
                    {
                        float k = TkDie(seed + i), a = i * 360f / (heavy ? 13f : 9f) + 22f * k;
                        Vector2 d = (KMath.Dir(a) + dir * .55f).normalized;
                        float far = size * (.55f + .75f * k) * t, near = far * (.20f + .75f * u), w = (.030f + .022f * k) * left * (heavy ? 1.25f : 1f);
                        Brush.Splinter(r, p + d * near, p + d * far, 0f, pass == 0 ? w + .014f * left : pass == 1 ? w : w * .42f, .35f, pass == 0 ? RmInk : pass == 1 ? body : hard ? RmDoomInk : RmPale);
                    }
                RmSpark(r, p, size * .8f * Mathf.Clamp01(1f - 2.6f * u), hard ? RmDoom : RmPale, 20f);
            });
            RemFlecks(p, n, heavy ? 10 : 5, .12f, seed, heavy ? .085f : .06f, heavy ? 1.5f : 1f, body);
        }

        internal void RemBlock(Vector2 p, Vector2 toHim)
        {
            float a0 = KMath.Ang(toHim.sqrMagnitude > 1e-6f ? toHim : Vector2.right);
            Dyn("RemBlock", MeshKit.Alpha, Order + 51, .22f, true, (r, u) =>
            {
                float left = 1f - u;
                RmHoop(r, p, Mathf.Lerp(.16f, .42f, TkQuick(u)), .030f * left, RmPale, 1f, a0 - 62f, a0 + 62f);
                for (int i = 0; i < 6; i++)
                {
                    Vector2 d = KMath.Dir(a0 - 60f + 24f * i);
                    Brush.Splinter(r, p + d * (.20f + .40f * u), p + d * (.32f + .55f * TkQuick(u)), 0f, .018f * left, .4f, i % 2 == 0 ? RmPale : RmLight);
                }
                RmSpark(r, p, .30f * (1f - u * u), RmPale, a0);
            });
        }

        /// <summary>Kage has turned a blow of his aside: a cross of white-violet steel where the blades met, and a ring that goes out from it.</summary>
        internal void RemParried(Vector2 p, float way, bool last)
        {
            float size = last ? 1.05f : .72f;
            int seed = Mathf.RoundToInt(p.x * 61f);
            Dyn("RemParried", MeshKit.Alpha, Order + 57, last ? .40f : .30f, true, (r, u) =>
            {
                float go = TkQuick(u * 2.6f), left = 1f - Brush.Smooth(.2f, 1f, u);
                for (int pass = 0; pass < 3; pass++)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector2 d = KMath.Dir(90f + s * 48f);
                        float w = .046f * left;
                        Brush.Splinter(r, p - d * (size * .8f * go), p + d * (size * go), 0f, pass == 0 ? w + .018f * left : pass == 1 ? w : w * .5f, .5f, pass == 0 ? RmInk : pass == 1 ? RmLight : RmPale);
                    }
                RmHoop(r, p, Mathf.Lerp(.12f, size * .95f, TkQuick(u)), .026f * (1f - u), RmPale);
                RmSpark(r, p, size * .62f * Mathf.Clamp01(1f - 2f * u), RmPale, 45f);
            });
            RemFlecks(p, new Vector2(0f, 1f), last ? 14 : 8, .15f, seed, .06f, 1.7f, RmLight, .40f, true);
        }

        /// <summary>A light blow has run off him: two plates of the same violet as his sash, for a blink.</summary>
        internal void RemArmour(Fighter f)
        {
            Dyn("RemArmour", MeshKit.Alpha, Order + 47, .24f, true, (r, u) =>
            {
                if (f == null || f.rig == null) return;
                Vector2 c = Chest(f);
                for (int i = -1; i <= 1; i++)
                {
                    Vector2 a = c + new Vector2(f.facing * (.30f + .10f * u), .18f * i + .12f), b = a + new Vector2(-f.facing * .16f, -.20f);
                    Brush.Splinter(r, a, b, .03f * f.facing, .052f * (1f - u), .5f, RmInk);
                    Brush.Splinter(r, a, b, .03f * f.facing, .030f * (1f - u), .5f, RmPale);
                }
            });
        }

        // =====================================================================================  the cues of steel and claw
        /// <summary>
        /// A cue of his: what it sounds like, if there is a sound of that name, and what it shows. It sounds whether or not the move calls it mute: <see cref="GonryuCues.Mark"/> says so of every cue, to keep it out
        /// of <see cref="MoveDef.HasAuthoredTell"/> (Takashi's are bound the same way). <paramref name="pitch"/>: for what climbs.
        /// </summary>
        static void RmOn(string cue, string sound, System.Action<Vfx, Fighter, Vector2, CueArgs> show, System.Func<Fighter, float> pitch = null)
        {
            void Play(Vector2 at, in CueArgs a)
            {
                if (a.owner == null || a.owner.rig == null) return;
                if (sound != null && !RmHushed(cue, a.owner)) a.owner.CombatAudio?.PlayAt(at, "boss_rem_" + sound, pitch: pitch?.Invoke(a.owner) ?? 1f);
                if (I != null) show?.Invoke(I, a.owner, at, a);
            }
            EffectCues.Register(cue, Play);
        }

        static bool RmHushed(string cue, Fighter f) => false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void RegisterRemStrikes()
        {
            RmOn(C.PaleTell, "glint", (v, f, _, _) => v.RemPaleTell(f));
            RmOn(C.DoomTell, "claw_warn", (v, f, _, _) => v.RemDoomTell(f));
            RmOn(C.BodyBlow, null, (v, f, _, _) => v.RemSwings(f));
            RmOn(C.ClawTear, "claw", (v, f, _, _) => v.RemTears(f));
            RmOn(C.DoomTear, "claw", (v, f, _, _) => { if (RemLook.Claws(f.move, Window(f, 2f))) v.RemTears(f); else v.RemSwings(f); });

            RmOn(C.ChokeTakes, "snare_hold", (v, f, _, _) => { if (f.opponent != null) v.RemGrips(f, f.opponent, 66); });
            RmOn(C.ChokeFissures, "scar_opens", (v, f, _, _) => { if (f.opponent != null) v.RemFissures(f.opponent); });
            RmOn(C.ChokeDeck, "snare_slam", (v, f, _, _) => v.RemSlams(f, .90f, 1.15f));
            RmOn(C.TakedownTakes, "snare_hold", null);
            RmOn(C.TakedownDeck, "snare_slam", (v, f, _, _) => v.RemSlams(f, 1.00f, 1f));
            RmOn(C.PhantomBehind, "blink_in", (v, f, _, _) => v.RemEyesOpen(f));
            RmOn(C.FlipsAway, "vault", (v, f, _, _) => v.RemFlecks(Chest(f), Vector2.up, 9, .4f, f.moveFrame * 7 + 3, .07f, .9f, RmMid));
            RmOn(C.CrushDeck, "crush_lands", (v, f, _, _) => v.RemSlams(f, .95f, .9f));
            RmOn(C.Stalks, null, (v, f, _, a) =>
            {
                f.CombatAudio?.PlayAt(f.Pos, "boss_soma_breath_01", pitch: .72f);
                v.RemDread(f, a.seconds);
            });
            RmOn(C.Ambush, "ghost_snap", (v, f, _, _) => v.RemEyesOpen(f));
        }

        // =====================================================================================  the shock
        static float _remShock = -9f;
        /// <summary>What the two of them are for those two frames: violet enough that a bright sky does not take it for white and make it red (<see cref="BrightSky.Flash"/>).</summary>
        static readonly Color RmShocked = KMath.Hex("#D8B6FF");
        /// <summary>
        /// The picture turned round for two frames: the sky goes black and the two of them white. Not more than once in two thirds of a second, and never for the player who has asked for less flashing
        /// (<see cref="GameFeel.ImpactFrame"/> is a soft dim then).
        /// </summary>
        internal void RemShock(Fighter f, float strength = 1f)
        {
            if (f == null || Time.unscaledTime - _remShock < .66f) return;
            _remShock = Time.unscaledTime;
            GameFeel.ImpactFrame(RmInk, 2f / 60f);
            GameFeel.Punch(.10f * strength);
            if (GameFeel.reduceFlash) return;
            f.rig?.Flash(RmShocked, .95f, 26f);
            f.opponent?.rig?.Flash(RmShocked, .95f, 26f);
        }

        /// <summary>A star with four points on what the blow comes with: it can be guarded and parried.</summary>
        internal void RemPaleTell(Fighter f)
        {
            Now(f);
            var w = RmNext(f);
            Dyn("RemPaleTell", MeshKit.Alpha, Order + 63, .22f, false, (r, u) =>
            {
                if (f == null || f.rig == null || f.Vanished || Reels(f)) return;
                Vector2 p = RemLook.Claws(f.move, w) ? RmPalm(f, out _) : Contact(f, w);
                RmSpark(r, p, .46f * (u < .25f ? TkQuick(u * 4f) : 1f - Brush.Smooth(.25f, 1f, u)), RmPale, 0f);
            });
        }

        /// <summary>
        /// A crescent of ink with a broken outer edge, from <paramref name="from"/> to <paramref name="to"/> degrees round <paramref name="c"/>: thin where it began, widest two thirds of the way. Black, a dark body, a lit
        /// rim, and a pale hair along the edge of what can be parried. <paramref name="left"/>: 1 as it is struck, 0 as it is gone; it comes apart from its tail.
        /// </summary>
        static void RmCrescent(Ribbon r, Vector2 c, float radius, float wide, float from, float to, int seed, Color body, Color rim, float left, bool hard, float flat = 1f)
        {
            if (left <= .02f) return;
            const int k = 22;
            float tail = 1f - Mathf.Min(1f, left * 1.5f);
            for (int pass = 0; pass < 4; pass++)
            {
                if (pass == 3 && hard) break;
                r.Break();
                for (int i = 0; i <= k; i++)
                {
                    float u = Mathf.Lerp(tail, 1f, i / (float)k), a = Mathf.Lerp(from, to, u) * Mathf.Deg2Rad, body0 = Mathf.Pow(u, .8f) * Mathf.Pow(Mathf.Clamp01((1f - u) * 5f), .5f) * wide * (.35f + .65f * left);
                    float torn = (TkDie(seed + i * 7) - .35f) * body0 * .55f, jag = i % 3 == 0 ? body0 * .30f : 0f;
                    Vector2 d = new(Mathf.Cos(a), Mathf.Sin(a) * flat);
                    float outer = radius + (pass == 0 ? body0 * .5f + torn + jag + .020f : pass == 1 ? body0 * .5f + torn + jag : pass == 2 ? body0 * .5f + torn : body0 * .34f), inner = radius - (pass == 0 ? body0 * .5f + .018f : pass == 1 ? body0 * .5f : pass == 2 ? -body0 * .12f : -body0 * .20f);
                    Color col = pass == 0 ? RmInk : pass == 1 ? body : pass == 2 ? rim : RmPale;
                    r.Add(c + d * outer, c + d * inner, col, col);
                }
                r.Break();
            }
        }

        /// <summary>What a blow of his body leaves in the air: a crescent for what goes round, a cone for what goes in, a hook for what comes up or down. And needles that go on where it stopped.</summary>
        internal void RemSwings(Fighter f)
        {
            var w = Window(f, 2f);
            if (w?.line == null) return;
            Now(f);
            bool hard = RemLook.Dooms(w);
            float face = f.facing;
            var (root, end) = w.line(w.to);
            Vector2 at = f.Pos + new Vector2(end.x * face, end.y), from = f.Pos + new Vector2(root.x * face, root.y), way = (at - from).normalized, n = new(-way.y, way.x);
            int seed = Mathf.RoundToInt(at.x * 41f) + w.from * 13;
            Color body = hard ? RmDoomInk : w.heavy ? RmDark : RmMid, rim = hard ? RmDoom : RmLight;
            float size = w.heavy ? 1f : .68f, life = w.heavy ? .26f : .17f, reach = Mathf.Max(.45f, (at - from).magnitude);
            var vector = w.strikeVector;
            Dyn("RemSwings", MeshKit.Alpha, Order + 41, life, false, (r, u) =>
            {
                float left = 1f - Brush.Smooth(.12f, 1f, u);
                switch (vector)
                {
                    case StrikeVector.Thrust:
                        // the air is cut open before the fist and shuts behind it
                        float go = TkQuick(u * 3f);
                        for (int i = -1; i <= 1; i++)
                        {
                            Vector2 tip = at + way * (.20f + .14f * go) + n * (i * .05f), tail = at - way * (reach * (.9f - .16f * Mathf.Abs(i))) + n * (i * (.17f + .10f * u) * size);
                            float half = (.055f - .016f * Mathf.Abs(i)) * size * left;
                            Brush.Splinter(r, tail, tip, .03f * i, half + .015f * left, .7f, RmInk);
                            Brush.Splinter(r, tail, tip, .03f * i, half, .7f, i == 0 ? rim : body);
                            if (i == 0 && !hard) Brush.Splinter(r, Vector2.Lerp(tail, tip, .35f), tip, 0f, half * .38f, .7f, RmPale);
                        }
                        break;
                    case StrikeVector.Upward:
                        RmCrescent(r, new Vector2(f.Pos.x + face * (end.x - .62f), at.y - .42f), .72f, .30f * size, face > 0f ? -62f : 242f, face > 0f ? 74f : 106f, seed, body, rim, left, hard);
                        break;
                    case StrikeVector.HighOverhead:
                        RmCrescent(r, new Vector2(f.Pos.x + face * (end.x - .55f), at.y + .22f), .78f, .32f * size, face > 0f ? 112f : 68f, face > 0f ? -38f : 218f, seed, body, rim, left, hard);
                        break;
                    case StrikeVector.Low:
                        RmCrescent(r, new Vector2(f.Pos.x + face * .15f, at.y + .03f), reach, .22f * size, face > 0f ? -150f : -30f, face > 0f ? 12f : 168f, seed, body, rim, left, hard, .22f);
                        break;
                    default:
                        RmCrescent(r, new Vector2(f.Pos.x + face * .05f, at.y), reach * .96f, .26f * size, face > 0f ? -128f : 308f, face > 0f ? 22f : 158f, seed, body, rim, left, hard, .34f);
                        break;
                }
            });
            if (w.heavy) RemFlecks(at, n, 8, .18f, seed, .065f, 1.2f, hard ? RmDoom : RmLight, .36f);
            if (w.level == HitLevel.Low || vector == StrikeVector.HighOverhead || w.knockdown) RemDeckRing(f, at.x, .85f, .28f, hard ? RmDoom : RmMid);
        }

        // =====================================================================================  the moments of phase I
        /// <summary>His hand on Kage's throat, for as long as he holds him there: thorns of ink round the neck, and veins that go down from it.</summary>
        internal void RemGrips(Fighter f, Fighter him, int frames)
        {
            var m = f.move;
            Track("RemGrips", MeshKit.Alpha, Order + 45, 2f, (r, _) =>
            {
                if (!Playing(f, m) || f.MoveTime > frames || him == null || him.rig == null || him.state != FState.Thrown) return false;
                Now(f);
                float t = f.MoveTime, tight = TkQuick(t / 8f);
                int beat = (int)(t / 4f);
                Vector2 neck = Vector2.Lerp(RmPalm(f, out bool _), Chest(him) + Vector2.up * .18f, .55f);
                for (int i = 0; i < 5; i++)
                {
                    float a = 200f + i * 35f + 6f * TkDie(beat * 3 + i);
                    Vector2 d = new(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad) * .5f), from = neck + d * .24f, to = neck + d * Mathf.Lerp(.34f, .04f, tight) + Vector2.up * .05f;
                    RmTalon(r, from, to, .034f, .05f * (i - 2), beat + i * 9, .3f, RmInk);
                    RmTalon(r, from, to, .018f, .05f * (i - 2), beat + i * 9, .3f, RmLight);
                }
                for (int i = 0; i < 3; i++)
                {
                    Vector2 down = neck + new Vector2((i - 1) * .11f, -(.24f + .20f * TkDie(beat + i * 5)) * tight);
                    RmVein(r, neck, down, beat * 7 + i * 31, .05f, .020f, RmInk, 7, .3f);
                    RmVein(r, neck, down, beat * 7 + i * 31, .05f, .010f, i == 1 ? RmSoft : RmLight, 7, .3f);
                }
                return true;
            });
        }

        /// <summary>Something violet goes through him: for a moment he is only his outline, and cracks of light run from his breast to his hands and feet.</summary>
        internal void RemFissures(Fighter him)
        {
            him.rig?.Flash(RmDark, 1f, 5f);
            GameFeel.Shake(.16f);
            GameFeel.Punch(.06f);
            int seed = him.ctx != null ? him.ctx.Clock.Frame : 7;
            Dyn("RemFissures", MeshKit.Alpha, Order + 50, .30f, false, (r, u) =>
            {
                if (him == null || him.rig == null) return;
                Now(him);
                float run = TkQuick(u * 2.6f), left = 1f - Brush.Smooth(.4f, 1f, u);
                Vector2 c = Chest(him), h = Hips(him);
                Vector2[] to = { HandL(him), HandR(him), Point(him, SpritePoint.FootL, h + new Vector2(-.12f, -.8f)), Point(him, SpritePoint.FootR, h + new Vector2(.12f, -.8f)), Eyes(him) };
                for (int i = 0; i < to.Length; i++)
                {
                    Vector2 b = Vector2.Lerp(c, to[i], run);
                    RmVein(r, c, b, seed + i * 17, .09f, .034f * left, RmInk, 8, .35f);
                    RmVein(r, c, b, seed + i * 17, .09f, .021f * left, RmLight, 8, .35f);
                    RmVein(r, c, b, seed + i * 17, .09f, .008f * left, RmPale, 8, .35f);
                }
                RmSpark(r, c, .34f * left, RmLight, 45f * u);
            });
        }

        /// <summary>Somebody has gone into the deck: it breaks in rays that stay there and glow out for two seconds.</summary>
        internal void RemSlams(Fighter f, float ahead, float size)
        {
            float x = f.Pos.x + f.facing * ahead, floor = Floor(f);
            int seed = Mathf.RoundToInt(x * 67f);
            RemDeckRing(f, x, 1.7f * size, .42f);
            RemDeckBurst(f, x, .85f * size, .85f * size, RmLight);
            RemFlecks(new Vector2(x, floor + .15f), Vector2.right, 14, .5f * size, seed, .085f, 1.5f, RmMid, .55f);
            RemShock(f);
            GameFeel.Shake(.32f * size);
            GameFeel.Kick(Vector2.down, .13f);
            Dyn("RemCrater", MeshKit.Alpha, UnderThem(f, 9), 2.2f, false, (r, u) =>
            {
                float go = TkQuick(u * 14f), left = 1f - Brush.Smooth(.45f, 1f, u), glow = 1f - Brush.Smooth(.05f, .5f, u);
                for (int i = 0; i < 9; i++)
                {
                    float side = i / 4f - 1f, k = TkDie(seed + i * 3);
                    Vector2 a = new(x + side * .10f, floor + .012f), b = new(x + side * (.45f + .75f * k) * size * go + .05f * side, floor + .012f - .05f * (i % 3));
                    RmVein(r, a, b, seed + i * 11, .035f, .034f * left * size, RmInk, 6, .2f);
                    if (glow > 0f) RmVein(r, a, b, seed + i * 11, .035f, .015f * glow * size, i % 2 == 0 ? RmLight : RmMid, 6, .2f);
                }
            });
        }

        /// <summary>Two slits of light where his eyes are, and then he is there.</summary>
        internal void RemEyesOpen(Fighter f)
        {
            Dyn("RemEyes", MeshKit.Alpha, Order + 60, .34f, false, (r, u) =>
            {
                if (f == null || f.rig == null || Reels(f)) return;
                Now(f);
                Vector2 e = Eyes(f);
                float wide = .16f * TkQuick(u * 5f) * (1f - Brush.Smooth(.5f, 1f, u));
                Vector2 d = new(f.facing, .10f);
                Brush.Splinter(r, e - d * wide * 1.6f, e + d * wide, 0f, .030f * Mathf.Min(1f, wide * 9f), .5f, RmInk);
                Brush.Splinter(r, e - d * wide * 1.5f, e + d * wide * .9f, 0f, .015f * Mathf.Min(1f, wide * 9f), .5f, RmSoft);
            });
        }

        /// <summary>While he stalks: the edges of the picture close in and let go again, as a heart does, and black comes up off the deck where he has trodden.</summary>
        internal void RemDread(Fighter f, float seconds)
        {
            if (seconds <= 0f) return;
            int beats = 0;
            Track("RemDread", MeshKit.Alpha, UnderThem(f, 7), seconds + .5f, (r, clock) =>
            {
                float t = clock * (seconds + .5f);
                if (f == null || f.rig == null || f.state == FState.KO) return false;
                if (t < seconds && !f.IsAttacking && t > beats * .33f) { beats++; GameFeel.vignettePulse = Mathf.Max(GameFeel.vignettePulse, .11f); }
                float left = (1f - Brush.Smooth(seconds, seconds + .5f, t)) * TkQuick(t * 4f), floor = Floor(f);
                for (int i = 0; i < 7; i++)
                {
                    int seed = (int)(t * 9f) + i * 23;
                    float x = f.Pos.x - f.facing * (.15f + .16f * i) + .05f * (TkDie(seed) - .5f), h = (.10f + .22f * TkDie(i * 13 + (int)(t * 5f))) * left;
                    RmTalon(r, new Vector2(x, floor - .01f), new Vector2(x - f.facing * .06f, floor + h), .030f * left, .03f, seed, .4f, RmInk);
                    if (i % 2 == 0) RmTalon(r, new Vector2(x, floor - .01f), new Vector2(x - f.facing * .06f, floor + h * .8f), .013f * left, .03f, seed, .4f, RmMid);
                }
                return t < seconds + .5f;
            });
        }

        /// <summary>The blow he is on his way to.</summary>
        static HitWindow RmNext(Fighter f)
        {
            if (f == null || f.move == null || !f.IsAttacking) return null;
            foreach (var w in f.move.hits) if (w.to >= f.MoveTime) return w;
            return null;
        }

        /// <summary>Nothing stops what comes now: a ring of magenta that closes on his left hand until the claw goes out, and a spark in it. Only for a guard or a parry that would not help.</summary>
        internal void RemDoomTell(Fighter f)
        {
            Now(f);
            var w = RmNext(f);
            var m = f.move;
            bool claw = w == null || RemLook.Claws(m, w);
            float start = f.MoveTime, until = w != null ? w.from : start + 16f;
            Track("RemDoomTell", MeshKit.Alpha, Order + 62, 1.2f, (r, _) =>
            {
                if (!Playing(f, m) || f.Vanished || f.MoveTime >= until) return false;
                float u = Mathf.Clamp01((f.MoveTime - start) / Mathf.Max(1f, until - start));
                Vector2 p = claw ? RmPalm(f, out bool behind) : Contact(f, w);
                // torn in three, and it turns as it closes
                for (int i = 0; i < 3; i++) RmHoop(r, p, Mathf.Lerp(.62f, .12f, u * u), .020f + .016f * u, RmDoom, 1f, i * 120f - 70f * u, i * 120f - 70f * u + 92f);
                // four marks that go in with it
                for (int i = 0; i < 4; i++)
                {
                    Vector2 d = KMath.Dir(45f + 90f * i + 40f * u);
                    float at = Mathf.Lerp(.78f, .20f, u * u);
                    Brush.Splinter(r, p + d * at, p + d * (at + .20f), 0f, .024f, .3f, RmInk);
                    Brush.Splinter(r, p + d * (at + .015f), p + d * (at + .175f), 0f, .013f, .3f, RmDoom);
                }
                RmSpark(r, p, .46f * (u < .2f ? u * 5f : 1f - .5f * u), RmDoom, 45f * u);
                return true;
            });
        }

        /// <summary>What the claw has torn open: three rents side by side that hang a moment where it went.</summary>
        internal void RemTears(Fighter f)
        {
            var w = Window(f, 2f);
            if (w == null || w.line == null) return;
            Now(f);
            Vector2 palm = RmPalm(f, out _), line = w.line(w.to).to, end = f.Pos + new Vector2(line.x * f.facing, line.y), way = end - palm;
            bool hard = RemLook.Dooms(w);
            Color body = hard ? RmDoom : RmLight;
            bool low = line.y < .45f;
            Vector2 d = low ? new Vector2(f.facing, 0f) : way.normalized, n = new(-d.y, d.x);
            int seed = Mathf.RoundToInt(end.x * 37f);
            float length = Mathf.Clamp(way.magnitude, .8f, 1.5f), floor = Floor(f);
            int phase = RemLook.Phase(f);
            float grand = (w.heavy ? 1.12f : .92f) * (1f + .10f * phase), arc = (w.strikeVector == StrikeVector.Upward ? -1f : 1f) * f.facing;
            Dyn("RemTears", MeshKit.Alpha, Order + 42, w.heavy ? .36f : .27f, false, (r, u) =>
            {
                float go = TkQuick(u * 3.6f), left = 1f - Brush.Smooth(.26f, 1f, u), gone = Brush.Smooth(.15f, 1f, u);
                for (int i = 0; i < 4; i++)
                {
                    float off = i - 1.5f, longer = 1f - .11f * Mathf.Abs(off);
                    Vector2 b = end + n * (.155f * off * grand) + d * (.12f - .06f * Mathf.Abs(off)), a = b - d * (length * longer);
                    a.y = Mathf.Max(a.y, floor + .05f);
                    b.y = Mathf.Max(b.y, floor + .05f);
                    float half = .050f * grand * left * (1f - .5f * gone) * (i is 1 or 2 ? 1.15f : .85f), bow = low ? .03f * off : arc * .16f * length;
                    Vector2 from = Vector2.Lerp(a, b, .5f * gone), to = Vector2.Lerp(a, b, go);
                    // the dark comes a little wider on the side it was torn to, and the light is its edge
                    TkGash(r, from, to, half + .020f * left, bow, seed + i * 23, .34f, RmInk);
                    TkGash(r, from, to, half, bow, seed + i * 23, .34f, hard ? RmDoomInk : RmDark);
                    TkGash(r, Vector2.Lerp(from, to, .05f), to, half * .62f, bow, seed + i * 23 + 5, .30f, body);
                    if (!hard) TkGash(r, Vector2.Lerp(from, to, .25f), Vector2.Lerp(from, to, .94f), half * .24f, bow, seed + i * 23 + 9, .2f, RmPale);
                }
            });
            RemFlecks(end, n, 8, .25f, seed, .07f, 1.1f, body);
            if (low) RemDeckBurst(f, end.x, .38f, .26f, body);
        }

        // =====================================================================================  what hangs on him
        /// <summary>His left hand as it is drawn, the one the claw is on. <paramref name="hidden"/>: his body is before it.</summary>
        static Vector2 RmPalm(Fighter f, out bool hidden)
        {
            hidden = false;
            if (f.Sprites == null) return f.rig.World(B.HandN, Vector2.zero);
            return f.Sprites.Point(SpritePoint.HandL, out var at, out hidden) ? at : f.Sprites.Weapon(0f);
        }

        /// <summary>Everything of his that is drawn anew on every frame (<see cref="RemPresence"/>). The fighter makes it, feeds it and takes it away.</summary>
        internal sealed class RemTrail : WeaponTrail
        {
            readonly RemPresence _presence;
            internal RemTrail(Fighter f, Transform parent) => _presence = new RemPresence(f, parent);
            public override void Tick(bool emit, Vector2 inner, Vector2 outer) => _presence.Tick();
            public override void Dispose() => _presence.Dispose();
        }

        /// <summary>
        /// What is on him and round him as long as he lives: embers off the claw; in the second phase the three wisps (Vfx.RemArise.cs); in the last the halo with its three eyes and the light in his breast
        /// (Vfx.RemEclipse.cs). Nothing of it is started or stopped by anybody: each frame it is drawn from what he is doing on that frame, so whatever he is struck out of, and a new round, leaves nothing behind.
        /// </summary>
        sealed partial class RemPresence
        {
            readonly Fighter _f;
            readonly GameObject _go;
            readonly Ribbon _sky, _behind, _front;
            float _last = -1f, _time, _dt;

            internal RemPresence(Fighter f, Transform parent)
            {
                _f = f;
                _go = new GameObject("RemPresence");
                _go.transform.SetParent(parent, false);
                _sky = new Ribbon("RemSky", _go.transform, MeshKit.Alpha, -890);
                _behind = new Ribbon("RemBehind", _go.transform, MeshKit.Alpha, FightBuilder.FoeSortOrder - 4);
                _front = new Ribbon("RemFront", _go.transform, MeshKit.Alpha, Order + 44);
                if (!Application.isPlaying) return;
                var meshes = _go.AddComponent<MeshOwner>();
                foreach (var r in new[] { _sky, _behind, _front }) meshes.meshes.Add(r.mesh);
            }

            internal void Dispose() { if (_go != null) MeshKit.DestroySafe(_go); }

            internal void Tick()
            {
                float now = SampledTrail.TestClock != null ? SampledTrail.TestClock() : Time.time;
                _dt = _last < 0f ? 1f / 60f : Mathf.Clamp(now - _last, 0f, .05f);
                _last = now;
                _time += _dt;
                _sky.Begin(); _behind.Begin(); _front.Begin();
                if (_f != null && _f.rig != null)
                {
                    bool there = !_f.Vanished && _f.state != FState.KO;
                    Pall();
                    Embers(there);
                    Wisps(there);
                    Halo(there);
                }
                _sky.End(); _behind.End(); _front.End();
            }

            /// <summary>The frame of the move he is in when it is this one; -1.</summary>
            float At(string id) => _f.IsAttacking && _f.move != null && _f.move.id == id ? _f.MoveTime : -1f;

            /// <summary>Embers off the claw that fall and go out on the deck. A few always, many while he only walks: then one sees where he has been.</summary>
            readonly Vector2[] _ember = new Vector2[18], _drift = new Vector2[18];
            readonly float[] _lit = new float[18];
            float _nextEmber;
            int _emberAt;

            void Embers(bool there)
            {
                bool walks = there && _f.state == FState.Walk, strikes = there && _f.IsAttacking;
                if (there && (_nextEmber -= _dt) <= 0f)
                {
                    _nextEmber = walks ? .035f : strikes ? .09f : .20f;
                    Vector2 palm = RmPalm(_f, out _);
                    int seed = ++_emberAt * 37;
                    int i = _emberAt % _ember.Length;
                    (_ember[i], _drift[i], _lit[i]) = (palm + new Vector2(.14f * (TkDie(seed) - .5f), .14f * (TkDie(seed + 1) - .5f)), new Vector2(-_f.facing * .25f * TkDie(seed + 2), .25f * TkDie(seed + 3)), 1f);
                }
                float floor = Floor(_f) + .015f;
                for (int i = 0; i < _ember.Length; i++)
                {
                    if (_lit[i] <= 0f) continue;
                    _lit[i] -= _dt * 1.25f;
                    _drift[i] += new Vector2(0f, -1.5f) * _dt;
                    _ember[i] += _drift[i] * _dt;
                    if (_ember[i].y < floor) (_ember[i].y, _drift[i]) = (floor, Vector2.zero);
                    float s = .030f * Mathf.Clamp01(_lit[i] * 1.6f);
                    if (s < .004f) continue;
                    Vector2 p = _ember[i], up = new(0f, s * 1.5f), side = new(s * .7f, 0f);
                    RmPlate(_front, RmInk, p + up * 1.5f, p + side * 1.6f, p - up * 1.5f, p - side * 1.6f);
                    RmPlate(_front, _lit[i] > .6f ? RmSoft : _lit[i] > .3f ? RmLight : RmMid, p + up, p + side, p - up, p - side);
                }
            }
            /// <summary>What lies over the stage in the second phase (Vfx.RemPall.cs).</summary>
            partial void Pall();
            /// <summary>The three that go round him in the second phase (Vfx.RemArise.cs).</summary>
            partial void Wisps(bool there);
            /// <summary>The black arch behind his head with its three eyes (Vfx.RemEclipse.cs).</summary>
            partial void Halo(bool there);
        }
    }
}
