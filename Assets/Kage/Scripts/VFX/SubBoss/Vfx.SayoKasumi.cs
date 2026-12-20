using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Sayo's signature set (docs/act2-subbosses-vfx.md, "Signature pass"): <b>the screen haze</b>. Her mask is the kasumi mask, and kasumi on a painted
    /// screen is not weather but a flat band of cloud with scalloped ends that divides one scene from the next. Hers slide in behind her and hold dead
    /// still while her counter is live, and are cut in two by its answer. She runs her teacher's drills at half speed, so her signature cuts are stamped
    /// frame by frame as still hairlines (a chronophotograph of the drill), and her slow cut arrives late: one long hairline drawn in the silence after
    /// the blow ("Quiet, now."). No ripple, no droplet, no mist: those are Hisame's.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>The indigo of her riding coat, lifted so a band reads on the dark Echoes stage; alpha-blended behind her.</summary>
        public static readonly Color SayoBandBody = KMath.Hex("#4A4570").WithA(0.58f);
        /// <summary>The coat indigo lifted toward her lavender-grey lining: the lit top of a band.</summary>
        static readonly Color SayoBandLight = KMath.Hex("#6E6898");
        /// <summary>Her rose-gold trim at mid value: the gold-leaf edge of a painted-screen cloud (the pale #D4A188 burns white when added).</summary>
        public static readonly Color SayoBandGold = KMath.Hex("#C98E6E");

        /// <summary>
        /// A kasumi band centred on <paramref name="c"/>, <paramref name="len"/> long and <paramref name="h"/> thick: a flat band of painted-screen cloud
        /// whose ends swell into cloud heads, three stacked round lobes rising off the top and one bulging below. Only the part between band-local x
        /// <paramref name="x0"/> and <paramref name="x1"/> is drawn. The body pass fills it in <paramref name="col"/>, lighter along its top; the rim pass
        /// draws its top edge as a gold-leaf line and its bottom edge as a fainter silver one.
        /// </summary>
        static void KasumiBand(Ribbon rib, bool rimPass, Vector2 c, float len, float h, float x0, float x1, Color col)
        {
            if (col.a <= 0.003f || len <= 0f || h <= 0f) return;
            float lo = Mathf.Max(-len * 0.5f, x0), hi = Mathf.Min(len * 0.5f, x1);
            if (hi - lo < 0.005f) return;
            int seg = Mathf.Clamp(Mathf.CeilToInt((hi - lo) / (h * 0.12f)), 8, 96);
            float w = Mathf.Max(0.003f, h * 0.045f);
            for (int pass = 0; pass < (rimPass ? 2 : 1); pass++)
            {
                rib.Break();
                for (int i = 0; i <= seg; i++)
                {
                    float x = Mathf.Lerp(lo, hi, i / (float)seg);
                    float top = BandTop(x, len, h), bottom = BandBottom(x, len, h);
                    if (top - bottom < 1e-4f) { rib.Break(); continue; }
                    Vector2 pt = c + new Vector2(x, top), pb = c + new Vector2(x, bottom);
                    if (!rimPass) rib.Add(pt, pb, Color.Lerp(col, SayoBandLight, 0.35f).WithA(col.a * 0.9f), col);
                    else if (pass == 0) rib.Add(pt + Vector2.up * w, pt - Vector2.up * w, SayoBandGold.WithA(col.a), SayoBandGold.WithA(col.a * 0.6f));
                    else rib.Add(pb + Vector2.up * w * 0.6f, pb - Vector2.up * w * 0.6f, SayoSilverShade.WithA(col.a * 0.45f), SayoSilverShade.WithA(col.a * 0.2f));
                }
                rib.Break();
            }
        }

        /// <summary>The flat band's half thickness, for x between its two cloud heads.</summary>
        static float BandFlat(float x, float len, float h) => Mathf.Abs(x) <= len * 0.5f - h * 0.62f ? h * 0.5f : -1f;

        /// <summary>The band's top edge at <paramref name="x"/>: its flat top, and at each end a cloud head of three stacked lobes.</summary>
        static float BandTop(float x, float len, float h)
        {
            float top = BandFlat(x, len, h);
            float e = len * 0.5f;
            for (int s = -1; s <= 1; s += 2)
            {
                top = Mathf.Max(top, Lobe(x, s * (e - h * 0.62f), h * 0.62f, h * 0.12f));
                top = Mathf.Max(top, Lobe(x, s * (e - h * 1.45f), h * 0.48f, h * 0.3f));
                top = Mathf.Max(top, Lobe(x, s * (e - h * 2.1f), h * 0.36f, h * 0.38f));
            }
            return top;
        }

        /// <summary>The band's bottom edge at <paramref name="x"/>: its flat underside, and at each end the cloud head's lower lobes.</summary>
        static float BandBottom(float x, float len, float h)
        {
            float flat = BandFlat(x, len, h);
            float bottom = flat > 0f ? -flat : 0f;
            float e = len * 0.5f;
            for (int s = -1; s <= 1; s += 2)
            {
                bottom = Mathf.Min(bottom, -Lobe(x, s * (e - h * 0.62f), h * 0.62f, -h * 0.12f));
                bottom = Mathf.Min(bottom, -Lobe(x, s * (e - h * 1.25f), h * 0.42f, h * 0.18f));
            }
            return bottom;
        }

        /// <summary>The height of a round lobe of radius <paramref name="r"/> centred at x <paramref name="cx"/>, <paramref name="lift"/> off the band's middle (0 outside it).</summary>
        static float Lobe(float x, float cx, float r, float lift)
        {
            float q = (x - cx) / r;
            return Mathf.Abs(q) >= 1f ? 0f : lift + r * Mathf.Sqrt(1f - q * q);
        }

        /// <summary>One pass of one band at <paramref name="a"/> of full strength: its indigo body, or with <paramref name="rimPass"/> its rims; from band-local x0 to x1.</summary>
        static void KasumiBandBoth(Ribbon rib, bool rimPass, Vector2 c, float len, float h, float x0, float x1, float a)
        {
            if (rimPass) KasumiBand(rib, true, c, len, h, x0, x1, Color.white.WithA(0.85f * a));
            else KasumiBand(rib, false, c, len, h, x0, x1, SayoBandBody.WithA(SayoBandBody.a * a));
        }

        /// <summary>The two counter bands' places for <paramref name="f"/>: one at the hips, one over the chest, both set a little behind her.</summary>
        static void CounterBands(Fighter f, out Vector2 low, out Vector2 high)
        {
            float face = f.facing >= 0f ? 1f : -1f;
            low = new Vector2(f.Pos.x - face * 0.1f, f.rig.World(B.Hips, Vector2.zero).y - 0.04f);
            high = new Vector2(f.Pos.x + face * 0.05f, f.rig.World(B.Chest, Vector2.zero).y + 0.24f);
        }

        const float LowBandLen = 1.5f, LowBandH = 0.17f, HighBandLen = 1.15f, HighBandH = 0.14f;

        // =========================================================================================== Counter Stance's bands

        /// <summary>
        /// Counter Stance, while the counter is live: two kasumi bands slide in from behind her over seven frames, hold dead still but for a few
        /// centimetres of breath, and fade over three frames when the window closes or the answer takes the move. Drawn behind her body.
        /// </summary>
        void SayoCounterBands(Fighter f, MoveDef m)
        {
            float from = m.counterFrom, to = m.counterTo;
            float life = (m.total + 6) / 60f;
            float face = f.facing >= 0f ? 1f : -1f;
            int order = f.rig.baseOrder - 30;
            for (int pass = 0; pass < 2; pass++)
            {
                bool rim = pass == 1;
                Track(rim ? "SayoKasumiRim" : "SayoKasumiBand", rim ? AddHDR(1.4f) : MeshKit.Alpha, order + pass, life, (rib, u) =>
                {
                    if (f == null || f.rig == null || f.state != FState.Attack || f.move != m) return false;
                    float t = f.MoveTime;
                    if (t >= to + 3f) return false;
                    if (t < from - 2f) return true;
                    float k = KMath.Apply(Ease.OutCubic, Mathf.Clamp01((t - (from - 2f)) / 7f));
                    float a = k * (1f - Mathf.Clamp01((t - to) / 3f));
                    if (a <= 0.01f) return true;
                    CounterBands(f, out var low, out var high);
                    // The moon's two limbs frame the counter window and close with it.
                    if (rim && t >= from && t <= to)
                    {
                        Vector2 centre = (low + high) * 0.5f;
                        for (int side = -1; side <= 1; side += 2)
                        {
                            float angle = side == 1 ? 0f : 180f;
                            CrescentBand(rib, centre, 0.79f, angle, 128f * k, 0.12f, SayoEdgeDeep.WithA(a));
                            CrescentBand(rib, centre, 0.79f, angle, 115f * k, 0.026f, SayoSilver.WithA(a));
                            Vector2 spark = centre + KMath.Dir(angle + 104f * ((t - from) / (to - from) - 0.5f)) * 0.79f;
                            GlintShape(rib, spark, 0.12f, 0f, SayoSilver.WithA(a), SayoEdge.WithA(0f));
                        }
                    }
                    float slide = -face * 0.7f * (1f - k), breath = 0.03f * Mathf.Sin((t - from) * 0.09f);
                    KasumiBandBoth(rib, rim, low + new Vector2(slide + face * breath, 0f), LowBandLen, LowBandH, -9f, 9f, a);
                    KasumiBandBoth(rib, rim, high + new Vector2(slide * 0.8f - face * breath, 0f), HighBandLen, HighBandH, -9f, 9f, a);
                    return true;
                });
            }
        }

        /// <summary>
        /// Kaeshi, the counter's answer: the stance's two bands hold until its cut, then are cut where the blade passes. The halves slide apart
        /// (0.32 m over 0.35 s) and fade, each cut edge lit pink.
        /// </summary>
        public void SayoBandsCut(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (f == null || f.rig == null || m == null || m.hits.Count == 0) return;
            int cut = m.hits[0].from;
            CounterBands(f, out var low, out var high);
            float life = (m.total + 6) / 60f + 0.5f, cutAt = -1f, splitLow = 0f, splitHigh = 0f;
            int order = f.rig.baseOrder - 30;
            void Split(float now)
            {
                if (cutAt >= 0f) return;
                bool inMove = f != null && f.rig != null && f.state == FState.Attack && f.move == m;
                if (inMove && f.MoveTime < cut) return;
                cutAt = now;
                Vector2 tip = f != null && f.rig != null ? f.rig.World(B.Sword, BladeOnlyTip(f)) : low;
                splitLow = Mathf.Clamp(tip.x - low.x, -LowBandLen * 0.35f, LowBandLen * 0.35f);
                splitHigh = Mathf.Clamp(tip.x - high.x, -HighBandLen * 0.35f, HighBandLen * 0.35f);
            }
            for (int pass = 0; pass < 2; pass++)
            {
                bool rim = pass == 1;
                Track(rim ? "SayoBandsCutRim" : "SayoBandsCut", rim ? AddHDR(1.6f) : MeshKit.Alpha, order + pass, life, (rib, u) =>
                {
                    float now = u * life;
                    Split(now);
                    if (cutAt < 0f)
                    {
                        KasumiBandBoth(rib, rim, low, LowBandLen, LowBandH, -9f, 9f, 1f);
                        KasumiBandBoth(rib, rim, high, HighBandLen, HighBandH, -9f, 9f, 1f);
                        return true;
                    }
                    float s = Mathf.Clamp01((now - cutAt) / 0.35f);
                    if (s >= 1f) return false;
                    float gap = 0.32f * KMath.Apply(Ease.OutCubic, s), a = 1f - KMath.Apply(Ease.InQuad, s);
                    foreach (var (c, len, h, x) in new[] { (low, LowBandLen, LowBandH, splitLow), (high, HighBandLen, HighBandH, splitHigh) })
                    {
                        KasumiBandBoth(rib, rim, c + Vector2.left * gap, len, h, -9f, x, a);
                        KasumiBandBoth(rib, rim, c + Vector2.right * gap, len, h, x, 9f, a);
                        if (!rim) continue;
                        // the cut edges, lit pink
                        float top = BandTop(x, len, h), bottom = BandBottom(x, len, h);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            Vector2 e = c + new Vector2(x + side * gap, 0f);
                            AkariInk.Segment(rib, e + new Vector2(0f, bottom), e + new Vector2(0f, top), 0.004f,
                                SayoEdge.WithA(0.85f * a), SayoEdge.WithA(0.85f * a));
                        }
                    }
                    return true;
                });
            }
        }

        // =========================================================================================== the half-speed strobe

        /// <summary>
        /// Her drill at half speed: from frame <paramref name="from"/> to <paramref name="to"/> of <paramref name="m"/>, a still silver hairline is stamped
        /// where the kodachi is each frame of the swing (at most eight), with a pink point at its tip, the newest brightest. They hold as a comb of separate
        /// positions and go out together, oldest first, six frames after the swing.
        /// </summary>
        public void SayoStrobe(Fighter f, MoveDef m, int from, int to)
        {
            if (f == null || f.rig == null || m == null) return;
            var stamps = new List<(Vector2 g, Vector2 tip)>(8);
            float next = from, endAt = -1f, life = (m.total + 6) / 60f + 0.3f;
            Track("SayoStrobe", AddHDR(1.8f), Order + 53, life, (rib, u) =>
            {
                float now = u * life;
                bool inMove = f != null && f.rig != null && f.state == FState.Attack && f.move == m;
                float t = inMove ? f.MoveTime : float.MaxValue;
                if (inMove && t >= next && t <= to + 0.5f && stamps.Count < 8)
                {
                    stamps.Add((f.rig.World(B.Sword, f.BladeBaseLocal), f.rig.World(B.Sword, BladeOnlyTip(f))));
                    next = Mathf.Floor(t) + 1f;
                }
                if (endAt < 0f && (!inMove || t > to + 6f)) endAt = now;
                if (stamps.Count == 0) return inMove && t <= to + 0.5f;
                int n = stamps.Count;
                float gone = endAt < 0f ? 0f : (now - endAt) / 0.1f;
                for (int i = 0; i < n; i++)
                {
                    float age = n > 1 ? i / (float)(n - 1) : 1f;              // 0 for the oldest
                    float a = (0.3f + 0.6f * age) * (1f - Mathf.Clamp01(gone * n - i));
                    if (a <= 0.01f) continue;
                    var (g, tip) = stamps[i];
                    AkariInk.Segment(rib, Vector2.Lerp(g, tip, 0.3f), tip, 0.0045f, SayoSilverShade.WithA(0.35f * a), SayoSilver.WithA(0.85f * a));
                    SoftBlob(rib, tip, 0.016f, 0.016f, SayoEdge.WithA(0.7f * a), 0.4f, 10);
                }
                return endAt < 0f || now - endAt < 0.12f;
            });
        }

        // =========================================================================================== the late line

        /// <summary>
        /// "Quiet, now.": four fight frames after the blow at <paramref name="beat"/> of her current move has passed (hit-stop does not count, so the line
        /// comes after the freeze, not inside it), one long silver hairline (2.6 m) is drawn
        /// along the cut through where the blade was at the beat, its head racing out over three frames. It holds for eight frames, then opens in the
        /// middle and the halves slide apart and fade. The line is the cut arriving after the fact; it deals nothing. A follow-up that takes the move on
        /// contact (Slow Hand's overhead) does not cut it; a move cut short before the beat draws nothing.
        /// </summary>
        public void SayoLateLine(Fighter f, int beat)
        {
            var m = f != null ? f.move : null;
            if (f == null || f.rig == null || m == null) return;
            Vector2 a0 = default, a1 = default, mid = default, dir = Vector2.right;
            float startAt = -1f, life = (m.total + 6) / 60f + 1.2f, lastNow = 0f, waited = 0f, wait = 4f / 60f / Mathf.Max(0.5f, f.PlaybackRate);
            bool recorded = false;
            Track("SayoLateLine", AddHDR(2.2f), Order + 57, life, (rib, u) =>
            {
                float now = u * life;
                if (!recorded)
                {
                    bool inMove = f != null && f.rig != null && f.state == FState.Attack && f.move == m;
                    if (!inMove) return false;
                    if (f.MoveTime < beat) return true;
                    Vector2 g = f.rig.World(B.Sword, f.BladeBaseLocal), tip = f.rig.World(B.Sword, BladeOnlyTip(f));
                    dir = (tip - g).sqrMagnitude > 1e-6f ? (tip - g).normalized : new Vector2(f.facing, 0f);
                    if (dir.x * f.facing < 0f) dir = -dir;
                    mid = Vector2.Lerp(g, tip, 0.8f);
                    a0 = mid - dir * 0.9f;
                    a1 = mid + dir * 1.7f;
                    lastNow = now;
                    recorded = true;
                }
                if (startAt < 0f)
                {
                    bool frozen = f != null && f.ctx != null && f.ctx.Clock != null && f.ctx.Clock.InHitstop;
                    if (!frozen) waited += now - lastNow;
                    lastNow = now;
                    if (waited < wait) return true;
                    startAt = now;
                }
                float s = now - startAt;
                if (s > 0.46f) return false;
                float head = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(s / 0.05f));
                float open = Mathf.Clamp01((s - 0.18f) / 0.26f), gap = 0.22f * KMath.Apply(Ease.OutCubic, open), a = 1f - KMath.Apply(Ease.InQuad, open);
                Vector2 end = Vector2.Lerp(a0, a1, head);
                if (open <= 0f)
                    LateStroke(rib, a0, end, a);
                else
                {
                    LateStroke(rib, a0 - dir * gap, mid - dir * gap, a);
                    LateStroke(rib, mid + dir * gap, a1 + dir * gap, a);
                }
                if (head > 0.98f)
                {
                    GlintShape(rib, a0 - dir * gap, 0.05f * a, KMath.Ang(dir), SayoEdge.WithA(0.8f * a), SayoEdge.WithA(0f));
                    GlintShape(rib, a1 + dir * gap, 0.06f * a, KMath.Ang(dir), SayoEdge.WithA(0.8f * a), SayoEdge.WithA(0f));
                }
                return true;
            });
        }

        static void LateStroke(Ribbon rib, Vector2 a, Vector2 b, float alpha)
        {
            AkariInk.Segment(rib, a, b, 0.01f, SayoSilverShade.WithA(0.32f * alpha), SayoSilverShade.WithA(0.32f * alpha));
            AkariInk.Segment(rib, a, b, 0.0035f, SayoSilver.WithA(0.95f * alpha), SayoSilver.WithA(0.95f * alpha));
        }

        // =========================================================================================== phase 2, presence

        /// <summary>Second Hand begins: three kasumi bands sweep across her from back to front at knee, waist and shoulder height, staggered, behind her body.</summary>
        public void SayoKasumiWipe(Fighter f)
        {
            if (f == null || f.rig == null) return;
            float face = f.facing >= 0f ? 1f : -1f, ground = f.rig.groundY, x = f.Pos.x;
            const float life = 0.75f;
            int order = f.rig.baseOrder - 30;
            for (int pass = 0; pass < 2; pass++)
            {
                bool rim = pass == 1;
                Dyn(rim ? "SayoKasumiWipeRim" : "SayoKasumiWipe", rim ? AddHDR(1.4f) : MeshKit.Alpha, order + pass, life, false, (rib, u) =>
                {
                    for (int i = 0; i < 3; i++)
                    {
                        float q = Mathf.Clamp01((u * life - i * 0.06f) / 0.55f);
                        if (q <= 0f || q >= 1f) continue;
                        float e = KMath.Apply(Ease.InOutCubic, q), a = Mathf.Sin(q * Mathf.PI);
                        Vector2 c = new(x + face * Mathf.Lerp(-1.6f, 1.6f, e), ground + 0.45f + i * 0.7f);
                        KasumiBandBoth(rib, rim, c, 1.2f - i * 0.12f, 0.13f, -9f, 9f, a);
                    }
                });
            }
        }

        /// <summary>One small kasumi band drifting slowly behind her knees with the breeze, in and out over 1.3 s (Second Hand's presence).</summary>
        void SayoDriftBand(Fighter f)
        {
            float face = f.facing >= 0f ? 1f : -1f;
            Vector2 c = new(f.Pos.x - face * 0.3f + Random.Range(-0.2f, 0.2f), f.rig.groundY + Random.Range(0.32f, 0.55f));
            Vector2 drift = new(f.rig.wind.steady.x * 0.08f - face * 0.12f, 0f);
            const float life = 1.3f;
            int order = f.rig.baseOrder - 30;
            for (int pass = 0; pass < 2; pass++)
            {
                bool rim = pass == 1;
                Dyn(rim ? "SayoDriftBandRim" : "SayoDriftBand", rim ? AddHDR(1.3f) : MeshKit.Alpha, order + pass, life, false, (rib, u) =>
                    KasumiBandBoth(rib, rim, c + drift * (u * life), 0.55f, 0.08f, -9f, 9f, 0.55f * Mathf.Sin(u * Mathf.PI)));
            }
        }
    }
}
