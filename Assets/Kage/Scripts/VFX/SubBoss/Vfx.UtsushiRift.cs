using UnityEngine;

namespace Kage
{
    /// <summary>
    /// How Utsushi goes and comes (Stolen Blink, Echo Step, the masks of its play): a tear in the air that is sewn shut behind it, the double that is pulled into the seam, and on the
    /// floor the violet mark where the next tear will open.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>
        /// The mark where it will come out (<see cref="Fighter.MarkedBlinkX"/>), from the frame after the place is chosen until it is there: a flat lavender ring that tightens, a seam that
        /// opens on the floor inside it, and a short thread over it with a bead that comes down as the time runs out. If the blink is cut short it goes at once.
        /// </summary>
        public void UtsushiBlinkMark(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (f == null || f.rig == null || m == null || m.vanishTo < 0) return;
            float arrive = m.vanishTo + 1, from = f.MoveTime;
            Vector2 c = new(f.MarkedBlinkX, f.rig.groundY + 0.015f);
            float life = UtsushiLasting(m), endAt = -1f;
            UtsushiTrack(f, 0.1f, "UtsushiBlinkMark", MeshKit.Alpha, Order - 12, life, (rib, u) =>
            {
                float now = u * life;
                bool inMove = f != null && f.rig != null && f.state == FState.Attack && f.move == m;
                float t = inMove ? f.MoveTime : float.MaxValue;
                if (endAt < 0f && t >= arrive) endAt = now;
                float gone = endAt < 0f ? 1f : 1f - Mathf.Clamp01((now - endAt) / 0.1f);
                if (gone <= 0f) return false;
                UtsushiFloorMark(rib, c, endAt < 0f ? Mathf.Clamp01((t - from) / Mathf.Max(1f, arrive - from)) : 1f, gone, now, 0.8f);
                return true;
            });
        }

        /// <summary>The violet mark on the floor at <paramref name="build"/> 0..1 of its wait, <paramref name="gone"/> 1..0 as it closes.</summary>
        static void UtsushiFloorMark(Ribbon rib, Vector2 c, float build, float gone, float now, float height)
        {
            float shown = Mathf.Clamp01(build * 8f) * gone, rx = Mathf.Lerp(0.5f, 0.33f, KMath.Apply(Ease.OutQuad, build)) * (0.6f + 0.4f * shown);
            for (int layer = 0; layer < 2; layer++)
            {
                // broken into four arcs that turn
                float w = (layer == 0 ? 0.03f : 0.017f) * shown;
                Color col = layer == 0 ? UtsushiVoid : UtsushiEchoDeep;
                for (int k = 0; k < 4; k++)
                {
                    rib.Break();
                    for (int i = 0; i <= 10; i++)
                    {
                        Vector2 d = KMath.Dir(90f * k + 80f * build + 70f * i / 10f - (layer == 0 ? 2f : 0f));
                        d.y *= 0.2f;
                        rib.Add(c + d * (rx + w), c + d * Mathf.Max(0f, rx - w), col, col);
                    }
                    rib.Break();
                }
            }
            float open = 0.05f * KMath.Smooth01(build) * gone, half = rx * (0.3f + 0.55f * build);
            for (int layer = 0; layer < 3; layer++)
            {
                float edge = layer == 0 ? 0.018f * shown : layer == 1 ? 0.007f * shown : 0f;
                Color col = layer == 0 ? UtsushiEchoDeep : layer == 1 ? UtsushiPearl : UtsushiVoid;
                rib.Break();
                for (int i = 0; i <= 16; i++)
                {
                    float v = i / 8f - 1f, y = open * (1f - v * v) + edge * (1f - v * v);
                    Vector2 p = c + new Vector2(v * (half + edge * 1.5f), 0.012f * UtsushiTorn(v, 0.4f));
                    rib.Add(p + Vector2.up * y, p - Vector2.up * y, col, col);
                }
                rib.Break();
            }
            // the thread over it, drawn tight as the time comes, with a knot that comes down
            Vector2 top = c + new Vector2(0f, height), knot = Vector2.Lerp(top, c + Vector2.up * 0.06f, KMath.Apply(Ease.InQuad, build));
            UtsushiHungCord(rib, top, (top + c) * 0.5f + new Vector2(0.08f * (1f - build) * Mathf.Sin(now * 6f), 0f), c, 1f - shown, 1f, 0.007f, UtsushiEchoDeep, 0f);
            float size = 0.05f * shown;
            Kite(rib, knot, Vector2.down, -size, size * 1.7f, size * 0.7f, UtsushiVoid, 0.011f);
            Kite(rib, knot, Vector2.down, -size, size * 1.7f, size * 0.7f, UtsushiPearl);
        }

        /// <summary>
        /// A tear behind its chest, a metre long: torn open in three frames and sewn up again from both tips at once. <paramref name="arriving"/>: it comes out of this one, so it leans the other
        /// way and stands a little wider.
        /// </summary>
        void UtsushiRift(Fighter f, bool arriving)
        {
            Vector2 c = UtsushiSeen.Chest(f) + Vector2.down * 0.12f;
            float tilt = f.facing * (arriving ? 9f : -9f), life = arriving ? 0.22f : 0.18f, seed = Random.value, width = arriving ? 0.24f : 0.19f;
            UtsushiDyn(f, "UtsushiRift", MeshKit.Alpha, BehindBoth(f, 25), life, false, (rib, u) =>
            {
                float t = u * life;
                UtsushiTear(rib, c, tilt, 0.52f, width, KMath.Apply(Ease.OutCubic, Mathf.Clamp01((t + 0.017f) / 0.06f)), KMath.Smooth01((t - 0.06f) / (life - 0.06f)), seed, u * 0.8f);
            });
        }

        /// <summary>
        /// A blow that throws Kage down or off his feet tears the air where it lands: one long tear along the cut, behind both fighters, open for a tenth of a second and sewn shut in a third.
        /// Only on a blow that has landed.
        /// </summary>
        public void UtsushiWound(Vector2 p, Vector2 dir, int order)
        {
            float tilt = Mathf.Clamp(KMath.Ang(dir.sqrMagnitude > 1e-6f ? new Vector2(Mathf.Abs(dir.x), dir.y) : Vector2.right), -60f, 60f) * 0.6f + 24f, seed = Random.value;
            float side = dir.x >= 0f ? 1f : -1f;
            const float life = 0.44f;
            Dyn("UtsushiWound", MeshKit.Alpha, order, life, true, (rib, u) =>
            {
                float t = u * life;
                UtsushiTear(rib, p + new Vector2(side * 0.12f, 0.05f), side * tilt, 1.05f, 0.28f, KMath.Apply(Ease.OutCubic, Mathf.Clamp01((t + 0.017f) / 0.05f)), KMath.Smooth01((t - 0.1f) / (life - 0.1f)), seed, u * 0.8f);
            });
        }

        /// <summary>A foot is set down behind it: two broken arcs round the sole, the second an outline.</summary>
        public void UtsushiFootfall(Fighter f)
        {
            if (f == null || f.rig == null) return;
            Vector2 r = UtsushiSeen.Foot(f, false), l = UtsushiSeen.Foot(f, true), at = new((r.x - l.x) * f.facing > 0f ? r.x : l.x, f.rig.groundY + 0.02f);
            const float life = 0.3f;
            UtsushiDyn(f, "UtsushiFootfall", MeshKit.Alpha, Order - 12, life, false, (rib, u) =>
            {
                for (int pass = 0; pass < 2; pass++)
                {
                    float q = pass == 0 ? u / 0.75f : (u - 0.27f) / 0.73f;
                    if (q <= 0f || q >= 1f) continue;
                    float far = (pass == 0 ? 0.3f : 0.36f) * KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.2f + q)), w = (pass == 0 ? 0.022f : 0.009f) * (1f - q);
                    for (int layer = 0; layer < 2; layer++)
                        for (int k = 0; k < 2; k++)
                        {
                            rib.Break();
                            for (int i = 0; i <= 10; i++)
                            {
                                Vector2 d = KMath.Dir(180f * k - 58f + 11.6f * i);
                                float half = (w + (layer == 0 ? 0.011f * (1f - q) : 0f)) * Mathf.Sin(i / 10f * Mathf.PI);
                                Color c = layer == 0 ? UtsushiVoid : UtsushiEchoDeep;
                                rib.Add(at + new Vector2(d.x * (far + half), d.y * (far + half) * 0.2f), at + new Vector2(d.x * (far - half), d.y * (far - half) * 0.2f), c, c);
                            }
                            rib.Break();
                        }
                }
            });
        }

        /// <summary>
        /// The frame before it is gone: a tear opens where it stands and its double is pulled into the seam, the faint one after it. Stolen Blink leaves the borrowed mask hanging there too.
        /// </summary>
        public void UtsushiBlinkVanish(Fighter f)
        {
            if (f == null || f.rig == null) return;
            // the skin it sheds is torn away at once: half as wide after two frames, gone in six, the faint one two frames after it
            UtsushiDouble(f, UtsushiPuppet.Swallowed, 0.1f, Vector2.zero);
            UtsushiDouble(f, UtsushiPuppet.Swallowed, 0.1f, new Vector2(-f.facing * UtsushiEchoSetBack * 1.6f, 0f), true, 0.035f, 44);
            UtsushiRift(f, false);
            if (f.move != null && f.move.id.StartsWith(UtsushiAbilities.Blink)) UtsushiShedMask(f);
        }

        /// <summary>It is there: a tear behind it, and two doubles that run in from both sides and are one with it. A pearl flick at its feet.</summary>
        public void UtsushiBlinkArrive(Fighter f, Vector2 pos)
        {
            if (f == null || f.rig == null)
            {
                MotifGlint(pos, 0.16f, UtsushiEchoDeep.WithA(0.8f), UtsushiPearl, 0.14f, 1.8f, 0f);
                return;
            }
            Vector2 feet = UtsushiSeen.Floor(f) + Vector2.up * 0.07f;
            MotifGlint(feet, 0.2f, UtsushiEchoDeep.WithA(0.9f), UtsushiPearl, 0.14f, 1.8f, 0f);
            UtsushiRift(f, true);
            // it is shown again only after the cue has been played: a copy taken now would be empty
            After(1f / 60f, () =>
            {
                if (f == null || f.rig == null) return;
                UtsushiPutOn(f, 0.5f);
            });
        }
    }
}
