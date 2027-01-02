using UnityEngine;
using static Kage.ActOnePlaces;
using A = Kage.RemAbilities;
using C = Kage.RemCues;

namespace Kage
{
    /// <summary>
    /// Tenfold Eclipse (RemAbilities.Finale.cs): the sky shuts, ten lights stand over him in an arch, and one after the other comes down on Kage. Each that is turned aside burns amethyst in the arch, each that is not
    /// goes out. Ten that burn break the mask.
    /// </summary>
    public partial class Vfx
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void RegisterRemFinale()
        {
            RmOn(C.TenfoldRises, "crush_leaps", (v, f, _, _) => { v.RemDeckRing(f, f.Pos.x, 2f, .5f); v.RemDraws(f, 26, 1.6f); });
            RmOn(C.TenfoldShuts, "finale_start", (v, f, _, a) =>
            {
                AbyssalEclipse.Dim(f, true);
                GameFeel.Flash(RmInk.WithA(.6f), .7f);
                GameFeel.Shake(.4f);
                v.RemTenLights(f);
            });
            RmOn(C.TenfoldComes, "scar_rings", (v, f, at, a) => v.RemBeatComes(f, at, a.size.x, a.seconds, a.follow), f => 1f + .05f * RmBeat(f));
            RmOn(C.TenfoldStrikes, "scar_bolt", (v, f, at, a) =>
            {
                v.RemDeckRing(f, at.x, a.size.x * .7f, .28f);
                v.RemDeckBurst(f, at.x, a.size.x * .32f, a.size.x > 2f ? 1.3f : .55f, RmLight);
                v.RemRound(at + Vector2.up * 1.15f, .1f, a.size.x * .62f, .05f, .22f, RmSoft);
                GameFeel.Shake(a.size.x > 2f ? .6f : .16f);
                if (a.size.x > 2f) v.RemShock(f);
            });
            RmOn(C.TenfoldTurned, "glint", (v, f, at, _) =>
            {
                v.RemParried(at, f.facing, RmBeat(f) >= 9);
                AbyssalEclipse.Flare(f, .35f, 6);
            });
            RmOn(C.TenfoldGround, "kasumi", (v, _, at, a) => v.RemIvory(at, a.size.x, a.seconds));
            RmOn(C.TenfoldLands, "crush_lands", (v, f, _, _) => v.RemSlams(f, 0f, 1.1f));
            RmOn(C.MaskBreaks, "mask_crack", (v, f, _, _) => v.RemMaskBreaks(f));
            RmOn(C.TenfoldEnds, "finale_end", (_, f, _, _) => { AbyssalEclipse.Dim(f, false); AbyssalEclipse.Blink(f); });
        }

        /// <summary>Which of the ten he is at, 0 to 9.</summary>
        static int RmBeat(Fighter f)
        {
            if (!A.Plays(f, A.TenfoldBeats)) return 0;
            int n = 0;
            while (n < 9 && f.MoveTime > AkariFight.BeatFrame(n) + 2f) n++;
            return n;
        }

        /// <summary>The ten in an arch over him. One that is on its way is empty; what has become of it is in its place afterwards.</summary>
        internal void RemTenLights(Fighter f)
        {
            var mind = RemMind.Peek(f);
            if (mind == null) return;
            float began = Time.time, out_ = -1f;
            Track("RemTen", MeshKit.Alpha, FightBuilder.FoeSortOrder - 9, 12f, (r, _) =>
            {
                if (f == null || f.rig == null) return false;
                float t = Time.time - began;
                bool on = A.InTenfold(f);
                if (!on && out_ < 0f) out_ = Time.time;
                float here = TkQuick(t * 2.5f) * (out_ < 0f ? 1f : 1f - Mathf.Clamp01((Time.time - out_) * 2.5f));
                if (here <= .01f) return t < .3f;
                int now = A.Plays(f, A.TenfoldBeats) ? RmBeat(f) : 0;
                Vector2 c = Chest(f) + Vector2.up * .1f;
                for (int i = 0; i < 10; i++)
                {
                    float a = Mathf.Lerp(188f, -8f, i / 9f), beat = 1f + .08f * Mathf.Sin(t * 6f + i);
                    Vector2 p = c + new Vector2(Mathf.Cos(a * Mathf.Deg2Rad) * 1.95f, Mathf.Sin(a * Mathf.Deg2Rad) * 1.55f + .25f) * Mathf.Lerp(.5f, 1f, here);
                    bool gone = A.Plays(f, A.TenfoldBeats) && f.MoveTime > AkariFight.BeatFrame(i) + 3f, turned = (mind.TenfoldParries & 1 << i) != 0 || i == 9 && mind.TenthSpared, coming = !gone && i == now && A.Plays(f, A.TenfoldBeats) && f.MoveTime > AkariFight.BeatFrame(i) - AkariFight.BeatShown;
                    float s = (i == 9 ? .17f : .115f) * here * beat;
                    TkHoop(r, p, s + .020f, s + .020f, RmInk);
                    TkHoop(r, p, s * .86f, s * .22f, turned ? RmSoft : gone ? RmDark : RmLight);
                    if (coming) continue;
                    if (turned) { TkHoop(r, p, s * .55f, s * .55f, RmLight); RmSpark(r, p, s * 2.6f, RmLight, 45f); }
                    else if (!gone) TkHoop(r, p, s * .40f, s * .40f, RmMid);
                }
                return true;
            });
        }

        /// <summary>One of them leaves his hand and is on Kage on its beat: a pale ring that grows narrow on the way, and the star at the end of it.</summary>
        internal void RemBeatComes(Fighter f, Vector2 from, float wide, float seconds, Transform on)
        {
            if (on == null) return;
            float began = Time.time;
            bool great = wide > 2f;
            Track("RemBeat", MeshKit.Alpha, Order + 57, seconds + .1f, (r, _) =>
            {
                if (on == null || f == null) return false;
                float t = Time.time - began, u = Mathf.Clamp01(t / Mathf.Max(.05f, seconds)), go = Mathf.Clamp01((u - .45f) / .55f);
                Vector2 to = (Vector2)on.position + Vector2.up * 1.15f, p = Vector2.Lerp(from, to, go * go);
                float radius = (great ? .62f : .34f) * (u < .45f ? TkQuick(u * 3f) : 1f - .45f * go);
                RmRing(r, p, radius, radius, great ? .060f : .036f, t * 400f, great ? 14 : 9, RmLight, RmPale, 31);
                // where it will be: it closes on him, and is as wide as the ring when it is there
                TkArcEllipse(r, to, Mathf.Lerp(wide * .75f, radius, u), Mathf.Lerp(wide * .75f, radius, u), .010f + .008f * u, RmPale);
                if (seconds - t < .17f) RmSpark(r, to, (great ? .8f : .48f) * Mathf.Clamp01((.17f - seconds + t) * 14f), RmPale);
                return t < seconds;
            });
        }

        /// <summary>The mask goes: a crack of light down the middle of it, and then it is in the air in pieces.</summary>
        internal void RemMaskBreaks(Fighter f)
        {
            RemShock(f);
            GameFeel.Hitstop(14);
            GameFeel.SlowMo(.35f, .55f);
            GameFeel.Shake(.7f);
            GameFeel.Punch(.2f);
            AbyssalEclipse.Crack(f);
            AbyssalEclipse.Flare(f, 1f, 30);
            Now(f);
            Vector2 at = Eyes(f);
            float face = f.facing;
            Dyn("RemMask", MeshKit.Alpha, Order + 61, 1.1f, false, (r, u) =>
            {
                float first = Brush.Smooth(0f, .08f, u), left = 1f - Brush.Smooth(.55f, 1f, u), t = u * 1.1f;
                if (u < .16f)
                {
                    RmVein(r, at + Vector2.up * .26f, at - Vector2.up * .28f, 3, .05f, .040f * first, RmInk, 8, .6f);
                    RmVein(r, at + Vector2.up * .26f, at - Vector2.up * .28f, 3, .05f, .020f * first, RmPale, 8, .6f);
                    RmSpark(r, at, .9f * first * (1f - u / .16f), RmPale, 20f);
                }
                for (int i = 0; i < 16; i++)
                {
                    float a = 360f * TkDie(i * 7 + 2), speed = .8f + 2.4f * TkDie(i * 5), size = (.045f + .07f * TkDie(i * 3)) * left;
                    Vector2 d = KMath.Dir(a) + new Vector2(face * .5f, .5f), p = at + d * (speed * t) + Vector2.down * (3.4f * t * t);
                    float turn = a + 500f * t * (i % 2 == 0 ? 1f : -1f);
                    Vector2 e = KMath.Dir(turn) * size, q = new Vector2(-e.y, e.x) * .55f;
                    r.AddTriangle(p + e * 1.35f, p + q * 1.5f - e * .5f, p - q * 1.5f - e * .5f, RmInk, RmInk, RmInk);
                    Color bone = i % 4 == 0 ? RmSoft : KMath.Hex("#F3E8F6");
                    r.AddTriangle(p + e, p + q - e * .35f, p - q - e * .35f, bone, bone, bone);
                }
            });
        }
    }
}
