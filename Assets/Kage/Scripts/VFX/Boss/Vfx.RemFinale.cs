using Kage.CombatLab;
using UnityEngine;
using static Kage.ActOnePlaces;
using A = Kage.RemAbilities;
using C = Kage.RemCues;

namespace Kage
{
    /// <summary>
    /// Chorus of Hollows as it is seen: the arena goes dark behind them both under a ring of lavender light, as long as it lasts and no longer, and the mask comes off his face in pieces when Kage has turned
    /// the last blow aside. The dark is one flat sheet between the scene and the fighters: no second camera and no picture of the screen.
    /// </summary>
    public partial class Vfx
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void RegisterRemFinale()
        {
            RmOn(C.FinaleStart, "finale_start", (v, f, _, _) => { v.RemDeckRing(f, f.Pos.x, 4.2f, .9f); v.RemGathers(f, 20f, 2.1f, RmLight); GameFeel.Shake(.2f); });
            RmOn(C.ClashLeaps, "clash_leaps", (v, f, _, _) => { v.RemDeckRing(f, f.Pos.x, 1.6f, .4f); v.RemBloom(f, Hips(f), 1.3f, 9, 67, .34f); v.RemFallMark(f, 36f, 1.35f, .8f, false); });
            RmOn(C.ClashLands, "clash_lands", (v, f, _, _) =>
            {
                float x = f.Pos.x + f.facing * 1.35f;
                v.RemDeckBurst(f, x, .9f, 1.1f, RmLight);
                v.RemDeckRing(f, x, 2.0f, .44f);
                v.RemCracks(f, x, 1.1f, 1.0f);
                GameFeel.Shake(.36f);
            });
            RmOn(C.MaskCrack, "mask_crack", (v, f, at, _) => v.RemMaskCracks(f, at));
            RmOn(C.FinaleEnd, "finale_end", (v, f, _, _) => v.RemDeckRing(f, f.Pos.x, 3.0f, .7f));
        }

        sealed partial class RemPresence
        {
            float _dark;

            /// <summary>How dark it is: from what he is doing, so that nothing can leave the arena dark.</summary>
            void Dark()
            {
                bool on = _f.state != FState.KO && _f.opponent is not { state: FState.KO } && (At(A.Chorus) >= 4f || At(A.Clash) >= 0f);
                _dark = Mathf.MoveTowards(_dark, on ? 1f : 0f, _dt * (on ? 3.4f : 2.2f));
                if (_dark <= .01f) return;
                var cam = _f.ctx?.Camera != null && _f.ctx.Camera.cam != null ? _f.ctx.Camera.cam : Camera.main;
                if (cam == null) return;
                float high = cam.orthographic ? cam.orthographicSize : 6f, wide = high * Mathf.Max(1f, cam.aspect) + 1f, floor = Floor(_f);
                Vector2 c = cam.transform.position;
                float top = c.y + high + 1f, foot = c.y - high - 1f;
                void Band(float lo, float hi, Color a, Color b)
                {
                    _sky.Break();
                    _sky.Add(new Vector2(c.x - wide, lo), new Vector2(c.x + wide, lo), a, a);
                    _sky.Add(new Vector2(c.x - wide, hi), new Vector2(c.x + wide, hi), b, b);
                    _sky.Break();
                }
                float deep = Brush.Smooth(0f, 1f, _dark);
                // violet enough that a man in black is seen against it, and darker to the top
                Color night = RmInk.WithA(.97f * deep), dusk = Color.Lerp(RmInk, RmMid, .62f).WithA(.97f * deep), deck = Color.Lerp(RmInk, RmMid, .22f).WithA(.97f * deep);
                Band(floor, top, dusk, night);
                Band(foot, floor, deck, deck);
                Band(floor - .012f, floor + .012f, RmLight.WithA(.8f * deep), RmLight.WithA(.8f * deep));

                // what the memory has lost: short level dashes that come and go in steps
                int beat = (int)(_time * 9f);
                for (int i = 0; i < 16; i++)
                {
                    int seed = beat / (1 + i % 3) * 11 + i * 23;
                    if (TkDie(seed) < .42f) continue;
                    float x = c.x + (TkDie(seed + 1) * 2f - 1f) * wide, y = Mathf.Lerp(floor + .4f, top, TkDie(seed + 2)), len = .10f + .55f * TkDie(seed + 3);
                    TkBar(_sky, new Vector2(x - len, y), new Vector2(x + len, y), .012f, (i % 4 == 0 ? RmLight : RmMid).WithA(.75f * deep));
                }

                // the ring: a sun that has been put out, and what is left of its light round it
                float rad = high * .40f * (.80f + .20f * TkQuick(_dark)), breath = .5f + .5f * Mathf.Sin(_time * 1.7f);
                Vector2 sun = new(c.x + (_f.Pos.x - c.x) * .12f, Mathf.Max(floor + rad * 1.35f, c.y + high * .26f));
                for (int i = 0; i < 44; i++)
                {
                    // no wheel: thin, and no two of a length
                    float k = TkDie(i * 9), a = i * 360f / 44f + 5f * TkDie(i * 5) + _time * 2f, far = rad * (1.10f + .62f * k * k * k * (.8f + .4f * breath) + .05f * k);
                    Vector2 d = KMath.Dir(a);
                    Brush.Splinter(_sky, sun + d * (rad * 1.02f), sun + d * far, 0f, rad * (.014f + .018f * k), .2f, (k > .55f ? RmLight : RmMid).WithA(deep));
                }
                TkHoop(_sky, sun, rad, rad * .060f, RmLight.WithA(deep), 1f);
                TkHoop(_sky, sun, rad * 1.005f, rad * .026f, RmPale.WithA(deep), 1f);
                TkHoop(_sky, sun, rad * .48f, rad * .48f, RmInk.WithA(deep), 1f);
                // it is broader on one side, as on his back
                Brush.Round(sun, rad * .955f, rad * .955f, 88f, 292f);
                for (int k = 0; k <= Brush.Steps; k++) Brush.Line[k] += Brush.Side[k] * (-rad * .055f * Mathf.Sin(Mathf.PI * k / Brush.Steps));
                _sky.Break();
                for (int k = 0; k <= Brush.Steps; k++)
                {
                    float w = rad * .085f * Mathf.Sin(Mathf.PI * k / Brush.Steps);
                    _sky.Add(Brush.Line[k] - Brush.Side[k] * w, Brush.Line[k] + Brush.Side[k] * w, RmPale.WithA(deep), RmPale.WithA(deep));
                }
                _sky.Break();
                // and it lies on the deck under them
                TkHoop(_sky, new Vector2(sun.x, floor - .30f), rad * 1.5f, rad * .020f, RmMid.WithA(deep), .12f);
            }
        }

        /// <summary>
        /// The clash is turned aside and the mask goes: it cracks across, the two plates, the horn and a dozen splinters of it fly off his face away from Kage, and for two frames the scene behind them is as
        /// pale as the steel. What is under it is the face he was drawn with.
        /// </summary>
        internal void RemMaskCracks(Fighter f, Vector2 at)
        {
            Now(f);
            Vector2 p = RmFace(f);
            float away = -f.facing, floor = Floor(f) + .03f;
            int seed = 313;
            Dyn("RemMaskPieces", MeshKit.Alpha, Order + 58, 1.05f, false, (r, u) =>
            {
                float t = u * 1.05f, left = 1f - Brush.Smooth(.7f, 1f, u);
                for (int i = 0; i < 15; i++)
                {
                    bool plate = i < 3;
                    float k = TkDie(seed + i * 7), s = (plate ? .135f : .035f + .050f * k) * left, a = (away > 0f ? 0f : 180f) + away * (-35f + 150f * TkDie(seed + i * 3)), fast = 1.6f + 2.6f * k;
                    Vector2 q = Thrown(p + KMath.Dir(i * 97f) * .07f, KMath.Dir(a) * fast + Vector2.up * 1.1f, t, 1.3f, 7.5f, floor), d = KMath.Dir(i * 61f + (q.y <= floor + .01f ? 0f : (i % 2 == 0 ? 1f : -1f) * 520f * t)), n = new(-d.y, d.x);
                    float thin = plate ? .55f : .42f, g = .016f * left;
                    RmPlate(r, RmInk, q + d * (s + g * 1.5f), q + n * (s * thin + g), q - d * (s * .8f + g), q - n * (s * thin * .7f + g));
                    RmPlate(r, plate ? RmMid : i % 3 == 0 ? RmPale : RmLight, q + d * s, q + n * (s * thin), q - d * (s * .8f), q - n * (s * thin * .7f));
                    if (plate) RmPlate(r, RmPale, q + d * s, q + n * (s * thin), q + n * (s * thin * .45f), q + d * (s * .5f));
                }
            });
            // the crack itself, held through the hit-stop
            Dyn("RemMaskCrack", MeshKit.Alpha, Order + 59, .46f, true, (r, u) =>
            {
                float go = TkQuick(u * 5f), left = 1f - Brush.Smooth(.45f, 1f, u);
                for (int pass = 0; pass < 2; pass++)
                    for (int i = 0; i < 11; i++)
                    {
                        Vector2 d = KMath.Dir(i * 360f / 11f + 20f * TkDie(seed + i));
                        float far = (i % 2 == 0 ? 1.5f : .85f) * (.7f + .5f * TkDie(seed + i * 5)) * go;
                        RmVein(r, p, p + d * far, seed + i * 13, .09f, (pass == 0 ? .046f : .022f) * left, pass == 0 ? RmInk : RmPale, 7, .1f);
                    }
                RmSpark(r, p, 1.15f * Mathf.Clamp01(1f - 1.9f * u), RmPale, 12f);
            });
            RemRound(p, .15f, 2.6f, .055f, .50f, RmPale);
            RemBloom(f, Chest(f), 2.2f, 15, 97, .5f);
            RemFlecks(p, Vector2.up, 16, .2f, seed, .08f, 2.2f, RmLight, .6f);
            GameFeel.ImpactFrame(RmPale, 3f / 60f);
            GameFeel.Shake(.7f);
            GameFeel.Punch(.12f);
        }
    }
}
