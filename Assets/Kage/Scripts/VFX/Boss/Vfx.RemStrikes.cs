using System.Collections.Generic;
using Kage.CombatLab;
using UnityEngine;
using static Kage.ActOnePlaces;
using A = Kage.RemAbilities;
using C = Kage.RemCues;

namespace Kage
{
    /// <summary>
    /// Corrupted Rem as his blows are seen (docs/act4-design.md): lavender-white ink where Zankyō goes, and on his left hand a claw of torn magenta that no drawing of his has. Flat shapes with hard edges in
    /// the colours of <see cref="EchoPalette"/>, each with ink round it and a pale core in it, because he is near-black himself. Magenta is what neither a guard nor a parry stops, and nothing else.
    /// </summary>
    public sealed class RemLook : CombatLook
    {
        internal static readonly Color Ink = EchoPalette.Dark, Mid = EchoPalette.Mid, Light = EchoPalette.Light, Pale = EchoPalette.Rim, Claw = EchoPalette.Unblockable, ClawInk = EchoPalette.UnblockableDark,
            Late = EchoPalette.Delayed;

        /// <summary>The phase he is seen in.</summary>
        internal static int Phase(Fighter f) => f?.Phases?.Worn ?? 0;
        internal static bool Blade(HitWindow w) => w?.points is { Length: > 0 } && w.points[0] == HitPoint.Blade;
        /// <summary>A tear of the claw (<see cref="RemLines.Claw"/> marks it on its first frame), and not an edge of the sword or a heel that nothing stops either.</summary>
        internal static bool Claws(MoveDef m, HitWindow w)
        {
            if (m == null || w == null || w.level != HitLevel.Unblockable) return false;
            foreach (var c in m.cues) if (c.frame == w.from && c.cue == C.ClawTear) return true;
            return false;
        }

        public override bool SpriteTrail => true;
        public override WeaponTrail Trail(Fighter f, TrailSlot slot, Transform parent, int order) => slot == TrailSlot.Blade ? new Vfx.RemTrail(f, parent) : new QuietTrail();
        public override bool Charge(Fighter f) => true;
        /// <summary>His glints say what a blow is, so each comes from the blow itself (<see cref="RemCues.SteelGlint"/>, <see cref="RemCues.ClawWarns"/>).</summary>
        public override bool Glint(Fighter f) => true;
        public override bool Hit(Fighter f, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            // the bolt and an edge nothing stops have the colour of the claw, but not its three talons
            Vfx.I?.RemHit(Lands(f, w, p), dir, crit || w?.heavy == true, w?.level == HitLevel.Unblockable, Claws(f?.move, w));
            return true;
        }
        public override bool Block(Fighter f, Vector2 p, Vector2 dir, HitWindow w)
        {
            Vfx.I?.RemBlock(Lands(f, w, p), -dir);
            return true;
        }
        public override void Armoured(Fighter f, in HitInfo info) => Vfx.I?.RemArmour(f);
        public override bool Quake(Fighter f, Vector2 ground) { Vfx.I?.RemDeckRing(f, ground.x, 1.3f, .36f); return true; }
        public override bool Telegraph(Fighter f, Vector2 ground, in CueArgs a)
        {
            Vfx.I?.RemMark(f, a.follow != null ? a.follow.GetComponent<Hazard>() : null);
            return true;
        }
    }

    public partial class Vfx
    {
        static readonly Color RmInk = RemLook.Ink, RmMid = RemLook.Mid, RmLight = RemLook.Light, RmPale = RemLook.Pale, RmClaw = RemLook.Claw, RmClawInk = RemLook.ClawInk;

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
            RmTalon(r, a, b + d * (half * .25f), half + .007f, bow, seed, torn, RmClawInk);
            RmTalon(r, a, b, half, bow, seed, torn, RmClaw);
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
            TkGash(r, Vector2.Lerp(a, b, .08f), Vector2.Lerp(a, b, .92f), half * core, bow * .84f, seed + 31, .2f, RmPale);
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
                    Color c = i % 3 == 0 ? RmPale : lit;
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
            if (light != RmPale) Brush.Spark(r, at, turn, s * .55f, light, RmPale);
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
                RmHoop(r, c, radius * go, w, u < .35f ? RmPale : body, .15f);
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
                    RmTalon(r, foot, Vector2.Lerp(foot, top, .9f), w * .40f, bow * .9f, seed + i, .12f, RmPale);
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
            Color body = hard ? RmClaw : RmLight;
            Dyn("RemHit", MeshKit.Alpha, Order + 52, heavy ? .34f : .26f, true, (r, u) =>
            {
                float t = TkQuick(u * 2.2f), left = 1f - Brush.Smooth(.25f, 1f, u);
                if (claw)
                    // three talons have gone through: long, side by side
                    for (int i = -1; i <= 1; i++)
                    {
                        Vector2 at = p + n * (i * .15f * size / .5f), slant = (dir + n * .30f).normalized;
                        RmRent(r, at - slant * (size * .85f * t), at + slant * (size * (1f - .12f * Mathf.Abs(i)) * t), .052f * left * (i == 0 ? 1.2f : 1f), .03f * i, seed + i * 17, RmClaw);
                    }
                for (int pass = 0; pass < 3; pass++)
                    for (int i = 0; i < (heavy ? 13 : 9); i++)
                    {
                        float k = TkDie(seed + i), a = i * 360f / (heavy ? 13f : 9f) + 22f * k;
                        Vector2 d = (KMath.Dir(a) + dir * .55f).normalized;
                        float far = size * (.55f + .75f * k) * t, near = far * (.20f + .75f * u), w = (.030f + .022f * k) * left * (heavy ? 1.25f : 1f);
                        Brush.Splinter(r, p + d * near, p + d * far, 0f, pass == 0 ? w + .014f * left : pass == 1 ? w : w * .42f, .35f, pass == 0 ? RmInk : pass == 1 ? body : RmPale);
                    }
                RmSpark(r, p, size * .8f * Mathf.Clamp01(1f - 2.6f * u), RmPale, 20f);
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

        /// <summary>Two of his cues on one frame, and the other one speaks: the deck under the claw and under the clash, the click of the scabbard for the foot after it, the glint for him who is there again, three shards for the last of them.</summary>
        static bool RmHushed(string cue, Fighter f) => (cue, f.move?.id) switch
        {
            (C.ClawTear, RemAbilities.CorruptionCrush) or (C.SteelArc, RemAbilities.Clash) or (C.BlinkIn, RemAbilities.BlinkCancel) => true,
            (C.SteelGlint, RemAbilities.HollowEchoCut) => f.moveFrame > 30,
            (C.ShardMeets, _) => RemAbilities.ThirdTurned(f),
            _ => false,
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void RegisterRemStrikes()
        {
            RmOn(C.SteelGlint, "glint", (v, f, _, _) => v.RemGlint(f));
            RmOn(C.ClawWarns, "claw_warn", (v, f, _, _) => v.RemClawWarns(f));
            RmOn(C.SteelArc, "steel", (v, f, _, _) => v.RemSteel(f));
            RmOn(C.ClawTear, "claw", (v, f, _, _) => v.RemTears(f));
            RmOn(C.SnareExtend, "snare", (v, f, _, _) => v.RemDeckRing(f, f.Pos.x + f.facing * .45f, .7f, .26f, RmClaw));
            RmOn(C.SnareHolds, "snare_hold", (v, f, _, _) => { if (f.opponent != null) v.RemHolds(f.opponent); });
            RmOn(C.SnareOver, "vault", null);
            RmOn(C.SnareSlams, "snare_slam", (v, f, _, _) =>
            {
                float x = f.opponent != null ? f.opponent.Pos.x : f.Pos.x - f.facing * 1.2f;
                v.RemDeckRing(f, x, 1.6f, .42f, RmLight);
                v.RemDeckBurst(f, x, .8f, .75f, RmLight);
                GameFeel.Shake(.26f);
            });
            RmOn(C.SnareEmpty, "snare_empty", (v, f, _, _) => v.RemFlecks(new Vector2(f.Pos.x + f.facing * 2.4f, Floor(f) + .25f), Vector2.right, 7, .25f, 19, .06f, .7f, RmClaw));
            RmOn(C.VaultOver, "vault", (v, f, _, _) => v.RemVault(f));
            RmOn(C.KasumiGuard, "kasumi", (v, f, _, _) => v.RemKasumi(f));
        }

        /// <summary>Steel that can be parried is coming: a spark of lavender-white on what it comes with, and a line of light along the blade.</summary>
        internal void RemGlint(Fighter f)
        {
            Now(f);
            var w = RmNext(f);
            bool blade = w == null || RemLook.Blade(w);
            Dyn("RemGlint", MeshKit.Alpha, Order + 63, .22f, false, (r, u) =>
            {
                if (f == null || f.rig == null || f.Vanished || Reels(f)) return;
                Vector2 p = blade ? Weapon(f, .35f + .6f * TkQuick(u * 1.4f)) : Contact(f, w);
                if (blade)
                {
                    Vector2 a = Weapon(f, .12f), b = Weapon(f, 1f);
                    Brush.Splinter(r, a, b, 0f, .026f * (1f - u), .6f, RmInk);
                    Brush.Splinter(r, a, b, 0f, .012f * (1f - u), .6f, RmPale);
                }
                RmSpark(r, p, .40f * (u < .25f ? TkQuick(u * 4f) : 1f - Brush.Smooth(.25f, 1f, u)), RmPale, 18f + 30f * u);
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
        internal void RemClawWarns(Fighter f)
        {
            Now(f);
            var w = RmNext(f);
            var m = f.move;
            bool blade = RemLook.Blade(w), claw = w == null || RemLook.Claws(m, w);
            float start = f.MoveTime, until = w != null ? w.from : start + 16f;
            Track("RemClawWarns", MeshKit.Alpha, Order + 62, 1.2f, (r, _) =>
            {
                if (!Playing(f, m) || f.Vanished || f.MoveTime >= until) return false;
                float u = Mathf.Clamp01((f.MoveTime - start) / Mathf.Max(1f, until - start));
                Vector2 p = blade ? Weapon(f, .8f) : claw ? RmPalm(f, out bool behind) : Contact(f, w);
                // torn in three, and it turns as it closes
                for (int i = 0; i < 3; i++) RmHoop(r, p, Mathf.Lerp(.62f, .12f, u * u), .020f + .016f * u, RmClaw, 1f, i * 120f - 70f * u, i * 120f - 70f * u + 92f);
                // four marks that go in with it
                for (int i = 0; i < 4; i++)
                {
                    Vector2 d = KMath.Dir(45f + 90f * i + 40f * u);
                    float at = Mathf.Lerp(.78f, .20f, u * u);
                    Brush.Splinter(r, p + d * at, p + d * (at + .20f), 0f, .024f, .3f, RmInk);
                    Brush.Splinter(r, p + d * (at + .015f), p + d * (at + .175f), 0f, .013f, .3f, RmClaw);
                }
                RmSpark(r, p, .46f * (u < .2f ? u * 5f : 1f - .5f * u), RmClaw, 45f * u);
                return true;
            });
        }

        internal void RemSteel(Fighter f)
        {
            var w = Window(f, 2f);
            if (w == null) return;
            Now(f);
            Vector2 tip = Weapon(f, .96f);
            bool hard = w.level == HitLevel.Unblockable;
            RemSpark(tip, w.heavy ? .34f : .24f, 8f, hard ? RmClaw : RmPale, 30f);
            if (w.heavy) RemFlecks(tip, KMath.Dir(90f), 6, .2f, Mathf.RoundToInt(tip.x * 41f), .05f, 1.1f, hard ? RmClaw : RmLight, .32f);
            if (w.level == HitLevel.Low || w.level == HitLevel.Overhead || w.knockdown) RemDeckRing(f, tip.x, .8f, .26f);
        }

        /// <summary>What the claw has torn open: three rents side by side that hang a moment where it went.</summary>
        internal void RemTears(Fighter f)
        {
            var w = Window(f, 2f);
            if (w == null || w.line == null) return;
            Now(f);
            Vector2 palm = RmPalm(f, out _), line = w.line(w.to).to, end = f.Pos + new Vector2(line.x * f.facing, line.y), way = end - palm;
            if (f.move?.id == A.CorruptionCrush) return;              // that one goes into the deck, and the deck shows it (CrushLands)
            bool low = line.y < .45f;
            Vector2 d = low ? new Vector2(f.facing, 0f) : way.normalized, n = new(-d.y, d.x);
            int seed = Mathf.RoundToInt(end.x * 37f);
            float length = Mathf.Clamp(way.magnitude, .8f, 1.5f), floor = Floor(f);
            Dyn("RemTears", MeshKit.Alpha, Order + 42, .34f, false, (r, u) =>
            {
                float go = TkQuick(u * 3.4f), left = 1f - Brush.Smooth(.28f, 1f, u);
                for (int i = -1; i <= 1; i++)
                {
                    Vector2 off = n * (.17f * i), b = end + off + d * (.10f - .07f * Mathf.Abs(i)), a = b - d * (length * (.95f - .14f * Mathf.Abs(i)));
                    a.y = Mathf.Max(a.y, floor + .05f);
                    b.y = Mathf.Max(b.y, floor + .05f);
                    float gone = Brush.Smooth(.15f, 1f, u);
                    RmRent(r, Vector2.Lerp(a, b, .45f * gone), Vector2.Lerp(a, b, go), .046f * left * (1f - .55f * gone) * (i == 0 ? 1.15f : .85f), .07f * i * way.x / Mathf.Max(.1f, Mathf.Abs(way.x)), seed + i * 23, RmClaw);
                }
            });
            RemFlecks(end, n, 8, .25f, seed, .07f, 1.1f, RmClaw);
            if (low) RemDeckBurst(f, end.x, .38f, .26f, RmClaw);
        }

        /// <summary>The snare has shut on him: a torn ring that closes on him and goes where he goes.</summary>
        internal void RemHolds(Fighter him)
        {
            Dyn("RemHolds", MeshKit.Alpha, Order + 48, .18f, false, (r, u) =>
            {
                if (him == null || him.rig == null) return;
                Vector2 c = Chest(him);
                for (int i = 0; i < 4; i++) RmHoop(r, c, Mathf.Lerp(.80f, .32f, u * u), .034f, RmClaw, 1f, i * 90f + 60f * u, i * 90f + 60f * u + 62f);
            });
        }

        /// <summary>He goes over Kage: a bow of ink along the way, pale on its outer side.</summary>
        internal void RemVault(Fighter f)
        {
            var m = f.move;
            var way = new List<Vector2>(32);
            float ends = -1f;
            Track("RemVault", MeshKit.Alpha, UnderThem(f, 5), 1.2f, (r, u) =>
            {
                float now = u * 1.2f;
                bool up = Playing(f, m) && f.MoveTime <= 23f;
                if (up) { Vector2 h = Hips(f); if (way.Count == 0 || (way[^1] - h).sqrMagnitude > .0025f) way.Add(h); }
                else if (ends < 0f) ends = now;
                float left = ends < 0f ? 1f : 1f - (now - ends) / .22f;
                if (left <= 0f) return false;
                if (!Brush.Way(way, new Vector2(f.Pos.x, Floor(f)), 3.2f, Floor(f))) return ends < 0f;
                Brush.Stroke(r, .30f * left, .30f * left, left, 7, RmInk, RmLight);
                Brush.Hair(r, .02f, .7f * left, .08f * left, .022f * left, RmPale);
                return true;
            });
        }

        /// <summary>The family's Kasumi guard: the blade level at his eyes, with a light that goes to and fro on it as long as it answers.</summary>
        internal void RemKasumi(Fighter f)
        {
            var m = f.move;
            float start = f.MoveTime, until = m != null && m.counterTo > 0 ? m.counterTo : 24f;
            Track("RemKasumi", MeshKit.Alpha, Order + 45, 1.2f, (r, _) =>
            {
                if (!Playing(f, m) || f.MoveTime > until) return false;
                float u = Mathf.Clamp01((f.MoveTime - start) / Mathf.Max(1f, until - start)), came = Mathf.Min(TkQuick(u * 5f), (1f - u) * 6f);
                Vector2 a = Weapon(f, .05f), b = Weapon(f, 1f), d = (b - a).normalized, n = new(-d.y, d.x);
                Brush.Splinter(r, a, b, 0f, .032f * came, .5f, RmInk);
                Brush.Splinter(r, a, b, 0f, .016f * came, .5f, RmPale);
                RmSpark(r, Vector2.Lerp(a, b, .5f - .5f * Mathf.Cos(u * 9.4f)), .30f * came, RmPale, 20f);
                // two short strokes over and under it: this side is shut
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 c = Vector2.Lerp(a, b, .62f) + n * (s * (.20f + .05f * came));
                    Brush.Splinter(r, c - d * .30f, c + d * .30f, .03f * s, .022f * came, .5f, RmInk);
                    Brush.Splinter(r, c - d * .27f, c + d * .27f, .03f * s, .010f * came, .5f, RmLight);
                }
                return true;
            });
        }

        // =====================================================================================  along his sword
        /// <summary>His left hand as it is drawn, the one the claw is on. <paramref name="hidden"/>: his body is before it.</summary>
        static Vector2 RmPalm(Fighter f, out bool hidden)
        {
            hidden = false;
            if (f.Sprites == null) return f.rig.World(B.HandN, Vector2.zero);
            return f.Sprites.Point(SpritePoint.HandL, out var at, out hidden) ? at : f.Sprites.Weapon(0f);
        }

        /// <summary>Everything of his that is drawn anew on every frame: the ink behind his sword, and what hangs on him (<see cref="RemPresence"/>). The fighter makes it, feeds it and takes it away.</summary>
        internal sealed class RemTrail : WeaponTrail
        {
            readonly RemInk _ink;
            readonly RemPresence _presence;

            internal RemTrail(Fighter f, Transform parent)
            {
                _ink = new RemInk(f, parent);
                _presence = new RemPresence(f, parent);
            }
            public override void Tick(bool emit, Vector2 inner, Vector2 outer) { _ink.Tick(emit, inner, outer); _presence.Tick(); }
            public override void Flare() => _ink.Flare();
            public override void Dispose() { _ink.Dispose(); _presence.Dispose(); }
        }

        /// <summary>The way Zankyō went, as one stroke: ink on the side of his hand, lavender-white on the side that cuts. An edge that nothing stops has magenta there.</summary>
        sealed class RemInk : DrawnCutTrail
        {
            readonly List<Vector2> _way = new(160);
            HitWindow _last;

            internal RemInk(Fighter f, Transform parent) : base("Zankyo", parent, .25f, Order + 43, f, MeshKit.Alpha) { }
            protected override bool Turns => true;
            protected override float Lead => 3f;
            protected override Vector2 Hold(Fighter f) => HandR(f);

            protected override bool Edge(Fighter f, MoveDef m, HitWindow w, out Vector2 inner, out Vector2 outer)
            {
                bool cut = RemLook.Blade(w);
                inner = cut ? Weapon(f, .3f) : Chest(f);
                outer = cut ? Weapon(f, .97f) : Contact(f, w);
                _last = w;
                return !RemLook.Claws(m, w);               // the claw is its own picture
            }

            protected override void DrawStroke(List<Section> secs, bool live)
            {
                _way.Clear();
                foreach (var s in secs) _way.Add(s.b);
                bool blade = RemLook.Blade(_last), hard = _last is { level: HitLevel.Unblockable };
                float left = 1f - secs[^1].age, end = Mathf.Min(1f, left * 1.7f);
                if (!Brush.Way(_way, HandR(owner), blade ? 3.5f : 1.3f, Floor(owner))) return;
                if (blade && (_last.strikeVector == StrikeVector.Thrust || Brush.Length < .40f))
                {
                    Vector2 tip = secs[^1].b, back = (secs[^1].a - tip).normalized;
                    Brush.Straight(tip, tip + back * 1.9f, -.05f * owner.facing);
                }
                int phase = RemLook.Phase(owner), seed = (int)(secs[^1].t * 9f);
                var r = ribs[0];
                float width = (blade ? .27f + .03f * phase : .12f) * Mathf.Clamp01(Brush.Length * 1.5f) * (.30f + .70f * left);
                Color edge = hard ? RmClaw : RmPale;
                Brush.Stroke(r, width * 1.16f, left * .52f, end, seed, RmInk, RmInk);
                // what the three have left in him shows in the second phase as a violet vein in the ink, and in the last it is most of it
                if (phase > 0) Brush.Hair(r, .02f, end * .92f, -width * .22f, width * (phase == 1 ? .07f : .13f), hard ? RmClawInk : RmMid);
                Brush.Hair(r, 0f, end, width * .24f, width * .25f, hard ? RmClaw : RmLight);
                Brush.Hair(r, 0f, end * .94f, width * .32f, width * .155f, hard ? RmPale : edge);
                if (blade) Brush.Hair(r, .05f, end * .80f, width * .60f, .010f, edge);
            }
        }

        // =====================================================================================  what hangs on him
        /// <summary>
        /// What is on him and round him as long as he lives: the claw on his left hand; in the second phase the three wisps (Vfx.RemSiphon.cs); in the last the ink that hangs round him and the mask
        /// (Vfx.RemHollow.cs), and the dark of the Chorus (Vfx.RemFinale.cs). Nothing of it is started or stopped by anybody: each frame it is drawn from what he is doing on that frame, so whatever he is
        /// struck out of, and a new round, leaves nothing behind.
        /// </summary>
        sealed partial class RemPresence
        {
            readonly Fighter _f;
            readonly GameObject _go;
            readonly Ribbon _sky, _behind, _front;
            float _last = -1f, _time, _dt;
            /// <summary>How far the claw has grown, 0 at rest to 1 as it strikes, where it goes, and how far its talons are spread.</summary>
            float _grown, _open;
            Vector2 _aim;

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
                    bool there = !_f.Vanished && _f.state != FState.KO && !_f.Kneeling;
                    Dark();
                    Haze(there);
                    Wisps(there);
                    Mask(there);
                    Hand(there);
                }
                _sky.End(); _behind.End(); _front.End();
            }

            /// <summary>The frame of the move he is in when it is this one; -1.</summary>
            float At(string id) => _f.IsAttacking && _f.move != null && _f.move.id == id ? _f.MoveTime : -1f;

            void Hand(bool there)
            {
                if (!there) { if (!_f.Vanished) _grown = _open = 0f; return; }
                Vector2 palm = RmPalm(_f, out bool hidden), elbow = Point(_f, SpritePoint.ElbowL, palm - new Vector2(_f.facing * .25f, .05f)), rest = palm - elbow;
                rest = rest.sqrMagnitude > 1e-4f ? rest.normalized : new Vector2(_f.facing, 0f);
                int beat = (int)(_time * 14f);                                  // it is drawn anew fourteen times a second, as something that does not hold still
                if (Snare(palm, beat)) return;

                float want = 0f, open = 0f, warn = .34f;
                Vector2 aim = palm + rest * .3f;
                if (_f.IsAttacking && _f.move != null)
                {
                    float t = _f.MoveTime;
                    bool crush = _f.move.id == A.CorruptionCrush;
                    foreach (var w in _f.move.hits)
                    {
                        if (!RemLook.Claws(_f.move, w) || w.line == null) continue;
                        float warns = crush ? 22f : 18f;
                        if (t < w.from - warns || t > w.to + 11f) continue;
                        Vector2 end = w.line(w.to).to;
                        aim = _f.Pos + new Vector2(end.x * _f.facing, end.y);
                        if (t < w.from - 2f) { want = (crush ? .62f : warn) * Mathf.Clamp01((t - w.from + warns) / 8f); open = 1f; if (crush) aim = palm + new Vector2(_f.facing * .35f, 1f); }
                        else if (t <= w.to + 1f) want = 1f;
                        else want = 1f - (t - w.to - 1f) / 10f;
                        break;
                    }
                }
                _grown = Mathf.MoveTowards(_grown, want, _dt * (want > _grown ? (want >= 1f ? 30f : 6f) : 7f));
                _open = Mathf.MoveTowards(_open, open, _dt * 9f);
                Vector2 to = aim - palm;
                float far = Mathf.Clamp(to.magnitude, .30f, 1.85f);
                _aim = Vector2.Lerp(_aim.sqrMagnitude < .01f ? rest : _aim, want > 0f ? to.normalized : rest, want > .6f ? 1f : 1f - Mathf.Exp(-14f * _dt)).normalized;
                float length = Mathf.Lerp(.25f + .03f * Mathf.Sin(_time * 7f), far, _grown);
                var r = hidden && _grown < .12f ? _behind : _front;
                Sleeve(r, palm, elbow, beat);
                Talons(r, palm, _aim, length, beat);
            }

            /// <summary>What crawls up his forearm from it.</summary>
            void Sleeve(Ribbon r, Vector2 palm, Vector2 elbow, int beat)
            {
                Vector2 back = elbow - palm;
                float whole = Mathf.Min(.34f, back.magnitude);
                if (whole < .05f) return;
                Vector2 d = back.normalized, n = new(-d.y, d.x);
                for (int i = 0; i < 3; i++)
                {
                    int seed = beat / (i + 1) * 7 + i * 31;
                    float side = i - 1f, reach = whole * (.55f + .5f * TkDie(seed)) * (1f + .5f * _grown);
                    Vector2 a = palm + n * (side * .030f), b = palm + d * reach + n * (side * .055f + .03f * (TkDie(seed + 3) - .5f));
                    RmTalon(r, a, b, .026f, 0f, seed, .5f, RmInk);
                    RmTalon(r, a, b - d * .02f, .013f, 0f, seed, .5f, i == 1 ? RmClaw : RmClawInk);
                }
            }

            void Talons(Ribbon r, Vector2 palm, Vector2 dir, float length, int beat)
            {
                Vector2 n = new(-dir.y, dir.x);
                if (n.y < 0f || Mathf.Abs(n.y) < .05f && n.x * _f.facing > 0f) n = -n;      // they bend over, as fingers do
                float half = Mathf.Lerp(.022f, .066f, _grown), fan = Mathf.Lerp(Mathf.Lerp(17f, 6.5f, _grown), 38f, _open * (1f - _grown * .4f));
                float turn = Mathf.Sign(dir.x * n.y - dir.y * n.x);
                for (int i = 0; i < 4; i++)
                {
                    float u = (i - 1.5f) / 1.5f;
                    int seed = beat * 3 + i * 41;
                    Vector2 d = KMath.Rot(dir, u * fan * turn), a = palm + n * (u * Mathf.Lerp(.030f, .085f, _grown));
                    float far = length * (1f - .13f * Mathf.Abs(u)) * (.92f + .14f * TkDie(seed + 9));
                    RmTornTalon(r, a, a + d * far, half * (1f - .18f * Mathf.Abs(u)), far * (.10f + .05f * _open), seed, .34f);
                }
                // the back of it, where they come together
                float knot = Mathf.Lerp(.036f, .105f, _grown);
                RmPlate(r, RmInk, palm + n * (knot + .016f), palm + dir * (knot * 1.2f), palm - n * (knot + .016f), palm - dir * (knot * 1.3f));
                RmPlate(r, RmClaw, palm + n * knot, palm + dir * knot, palm - n * knot, palm - dir * knot);
                RmPlate(r, RmPale, palm + n * (knot * .42f), palm + dir * (knot * .5f), palm - n * (knot * .42f), palm - dir * (knot * .4f));
                // and pieces of it that have come loose while it waits
                if (_open < .1f) return;
                for (int i = 0; i < 5; i++)
                {
                    int seed = beat * 5 + i * 17;
                    Vector2 p = palm + KMath.Dir(360f * TkDie(seed)) * (.16f + .22f * TkDie(seed + 1)), s = new Vector2(.022f + .05f * TkDie(seed + 2), .012f) * _open;
                    RmPlate(r, i % 2 == 0 ? RmClaw : RmInk, p + new Vector2(-s.x, s.y), p + s, p + new Vector2(s.x, -s.y), p - s);
                }
            }

            /// <summary>The snare's own length, RemAbilities.Snares.</summary>
            const int SnareFrames = 66;

            /// <summary>The snare: out of his hand into the deck, along it, and shut 2.4 m ahead. And what it has caught, until Kage strikes the deck behind him.</summary>
            bool Snare(Vector2 palm, int beat)
            {
                float t = _f.move?.total == SnareFrames ? At(A.HollowSnare) : -1f, held = At(A.SnareThrow);        // not the short stand after Kage has slipped out of it: that goes by the same id
                float floor = Floor(_f) + .03f, face = _f.facing;
                if (held >= 0f && _f.opponent != null)
                {
                    float left = 1f - Mathf.Clamp01((held - 32f) / 9f);
                    _grown = .3f * left;
                    if (left <= 0f) return false;
                    Vector2 him = Chest(_f.opponent);
                    him.y = Mathf.Max(him.y, floor + .30f);
                    Vector2 way = him - palm, d = way.normalized, n = new(-d.y, d.x);
                    for (int i = -1; i <= 1; i++)
                    {
                        int seed = beat * 7 + i * 29;
                        RmVein(_front, palm, him + n * (i * .14f), seed, .07f, .052f * left, RmInk, 9, .8f);
                        RmVein(_front, palm, him + n * (i * .14f), seed, .07f, .032f * left, RmClaw, 9, .8f);
                        if (i == 0) RmVein(_front, palm, him, seed, .07f, .011f * left, RmPale, 9, .8f);
                    }
                    for (int i = 0; i < 4; i++)
                    {
                        // two talons round him from either side
                        float side = i < 2 ? 1f : -1f, up = i % 2 == 0 ? .26f : -.16f;
                        Vector2 a = him + n * (side * .05f) - d * .10f, b = him + d * (.34f * left) + n * (side * .07f) + Vector2.up * up;
                        (a.y, b.y) = (Mathf.Max(a.y, floor), Mathf.Max(b.y, floor));
                        RmTornTalon(_front, a, b, .050f * left, .26f * side, beat * 3 + i * 13, .3f);
                    }
                    return true;
                }
                if (t < 0f) return false;
                // his hand goes down and opens, and from 14 on it runs
                _open = Mathf.MoveTowards(_open, t < 20f ? 1f : 0f, _dt * 9f);
                _grown = Mathf.MoveTowards(_grown, t < 40f ? .34f : 0f, _dt * 5f);
                Talons(_front, palm, Vector2.Lerp(new Vector2(face, 0f), new Vector2(face * .5f, -1f), Mathf.Clamp01(t / 12f)).normalized, .30f + .22f * _grown, beat);
                float out_ = t < 14f ? 0f : t < 26f ? TkQuick((t - 14f) / 12f) : t < 38f ? 1f : 1f - Brush.Smooth(38f, 52f, t);
                if (out_ <= .02f) return true;
                float foot = _f.Pos.x + face * .35f, head = foot + face * (2.05f * out_), width = Mathf.Clamp01(out_ * 2f);
                Vector2 into = new(foot, floor);
                RmVein(_front, palm, into, beat * 5, .06f, .040f * width, RmInk, 6, .9f);
                RmVein(_front, palm, into, beat * 5, .06f, .022f * width, RmClaw, 6, .9f);
                for (int i = 0; i < 3; i++)
                {
                    int seed = beat / 2 * 3 + i * 47;
                    Vector2 b = new(head - face * (.16f * i), floor + .045f * i);
                    RmVein(_front, into, b, seed, .05f, .050f * width, RmInk, 12, .55f);
                    RmVein(_front, into, b, seed, .05f, .028f * width, i == 1 ? RmClawInk : RmClaw, 12, .55f);
                    if (i == 0) RmVein(_front, into, b, seed, .05f, .010f * width, RmPale, 12, .55f);
                }
                // thorns that stand up behind its head as it passes
                for (int i = 0; i < 6; i++)
                {
                    float x = Mathf.Lerp(foot, head, (i + .6f) / 6f), h = (.10f + .12f * TkDie(beat + i * 3)) * width;
                    RmTalon(_front, new Vector2(x, floor - .01f), new Vector2(x + face * .09f, floor + h + .02f), .030f, 0f, beat + i, .3f, RmInk);
                    RmTalon(_front, new Vector2(x, floor - .01f), new Vector2(x + face * .09f, floor + h), .016f, 0f, beat + i, .3f, RmClaw);
                }
                // the jaws: flat on the deck while it runs, and shut from 26 to 30
                float shut = Brush.Smooth(25f, 29f, t), high = Mathf.Lerp(.16f, .92f, Mathf.Clamp01((t - 20f) / 7f)) * (t < 38f ? 1f : out_);
                for (int i = 0; i < 4; i++)
                {
                    float side = i < 2 ? 1f : -1f, deep = i % 2 == 0 ? 1f : .68f;
                    Vector2 a = new(head + face * side * .36f * deep, floor - .02f), b = new(head + face * side * Mathf.Lerp(.80f, .05f, shut) * deep, floor + high * deep);
                    RmTornTalon(_front, a, b, .062f * deep, -.20f * high * side * face, beat * 3 + i * 19, .3f);
                }
                return true;
            }
        }
    }
}
