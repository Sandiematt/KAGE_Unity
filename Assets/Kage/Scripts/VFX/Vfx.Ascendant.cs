using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Lightning Ascendant expansion's effects (docs/raikon-ascendant-vfx.md, "Effect briefs" and "VFX implementation notes"), on the effekseer-vfx
    /// skill's craft rules like the rest of the procedural <see cref="Vfx"/>: every effect has a time structure (anticipation, contact, body, secondary,
    /// dissipation), value layering (a white core, a saturated body, a blood-black alpha rim or residue), a body that changes shape (it sweeps open,
    /// erodes, is re-struck), and eased particles. Phase 1's are steel, air shear, dust and embers only (the pale shear colour, never a tell's star or
    /// streak); phase 2's add ground lightning and static; phase 3's call the storm.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>Phase 1's air: pale shear #EEF1F6, never above 70 % alpha (blade arcs, air cones, wind blades).</summary>
        public static readonly Color Shear = new(0.933f, 0.945f, 0.965f, 1f);

        static Vector2 Quad(Vector2 a, Vector2 c, Vector2 b, float t) { float s = 1f - t; return s * s * a + 2f * s * t * c + t * t * b; }

        static Vector2 QuadTangent(Vector2 a, Vector2 c, Vector2 b, float t)
        {
            Vector2 d = Quad(a, c, b, Mathf.Min(1f, t + 0.01f)) - Quad(a, c, b, Mathf.Max(0f, t - 0.01f));
            return d.sqrMagnitude > 1e-10f ? d.normalized : (b - a).normalized;
        }

        // =========================================================================================
        //  PHASE 1: STEEL, AIR SHEAR, DUST, EMBERS
        // =========================================================================================
        /// <summary>
        /// The air off one of Sheathe Cross's two draws, along the drawn blade from <paramref name="a"/> to <paramref name="b"/>: two needles of shear beside it and a few warm
        /// embers off its point. The cut itself is the blade's own (<see cref="RaikonBladeTrail"/>).
        /// </summary>
        public void DrawAir(Vector2 a, Vector2 b)
        {
            Vector2 d = (b - a).normalized, n = new(-d.y, d.x);
            for (int side = -1; side <= 1; side += 2)
                ShearLine(Vector2.Lerp(a, b, 0.55f) + n * (0.12f * side), Vector2.Lerp(a, b, 1.3f) + n * (0.08f * side), 0.011f, 0.14f);
            for (int i = 0; i < 4; i++)
                Emit(_embers, Vector2.Lerp(a, b, Random.Range(0.8f, 1f)), d * Random.Range(0.4f, 1.4f) + Vector2.down * Random.Range(0f, 0.5f), 0.032f, Random.Range(0.3f, 0.5f), Metal);
        }

        /// <summary>
        /// Where Sheathe Cross's two cuts meet at <paramref name="c"/>, ahead of him: a short X, the rising cut first and the falling one two frames after it over it, steel white in a thin crimson
        /// body, gone in 11 frames. It stays where the cuts met.
        /// </summary>
        public void CrossCut(Vector2 c, float face)
        {
            Vector2 rise = new(CrossArmA.x * face, CrossArmA.y), fall = new(CrossArmB.x * face, CrossArmB.y);
            AirCut(c - rise, c + rise, -0.05f * face, 0.045f, 9 / 60f, 0.7f);
            After(2 / 60f, () => { if (I != null) I.AirCut(c - fall, c + fall, 0.05f * face, 0.05f, 9 / 60f, 0.7f, Order + 42); });
        }

        /// <summary>The backstep's kick: dust off the front foot rolling the way he came from, and a few low clods.</summary>
        public void BackstepDust(Vector2 feet, float face, bool atBoot = false)
        {
            if (atBoot) feet -= Vector2.right * face * .25f;
            CelDust(feet + Vector2.right * face * 0.2f, face, 1f, 6);
        }

        /// <summary>
        /// Tsuba Press's compressed air: thin needles of air close on the hilt (the squeeze), then shoot out ahead of it in a narrow cone behind one bow of force.
        /// No star: the white four-point star is the steel tell's.
        /// </summary>
        public void AirCone(Vector2 hilt, float face, float life = 0.2f)
        {
            const int n = 5;
            var ang = new float[n];
            for (int i = 0; i < n; i++) ang[i] = Mathf.Lerp(-30f, 30f, i / (n - 1f)) + Random.Range(-5f, 5f);
            Dyn("AirCone", MeshKit.Alpha, Order + 24, life, false, (rib, u) =>
            {
                for (int layer = 0; layer < 2; layer++)
                    for (int i = 0; i < n; i++)
                    {
                        Vector2 d = KMath.Dir(face > 0f ? ang[i] : 180f - ang[i]);
                        float edge = layer == 0 ? 0.009f : 0f;
                        Color c = layer == 0 ? BloodBlack : Shear;
                        if (u < 0.4f)
                        {
                            float r = Mathf.Lerp(0.85f, 0.08f, KMath.Apply(Ease.InQuad, u / 0.4f));
                            Kite(rib, hilt, d, r, r + 0.3f, 0.011f, c, edge);
                        }
                        else
                        {
                            float k = (u - 0.4f) / 0.6f, go = KMath.Apply(Ease.OutExpo, k);
                            Kite(rib, hilt, d, 0.12f + 0.95f * go, 0.12f + 0.95f * go + Mathf.Lerp(0.5f, 0.12f, k), 0.017f * (1f - k), c, edge * (1f - k), 0.7f);
                        }
                    }
            });
            After(life * 0.4f, () => { if (I != null) I.ForceBow(hilt, Vector2.right * face, 0.55f, 0.3f, Shear); });
        }

        /// <summary>The shove connected: hard shards off the guard along his way, and warm metal sparks thrown back and up, drooping under gravity.</summary>
        public void RingSpark(Vector2 p, float face)
        {
            GuardClash(p, Vector2.up, Vector2.left * face, 0);
            for (int i = 0; i < 8; i++)
            {
                float a = face > 0f ? Random.Range(95f, 200f) : Random.Range(-20f, 85f);
                Emit(_sparks, p, KMath.Dir(a) * Random.Range(2f, 5.2f), Random.Range(0.02f, 0.03f), Random.Range(0.22f, 0.4f), i % 3 == 0 ? Color.white : Metal);
            }
        }

        /// <summary>
        /// The cleave's wind-split where the blade comes down: three short needles of air torn off beside the falling edge, none of them in line, and as the edge lands the deck
        /// itself splits, with chips and flat dust both ways (<see cref="DeckSplit"/>).
        /// </summary>
        public void WindSplit(Vector2 top, Vector2 ground, float face, float lands = 3 / 60f)
        {
            float height = top.y - ground.y;
            for (int i = 0; i < 3; i++)
            {
                Vector2 at = new(top.x + face * (0.16f - 0.17f * i), top.y - height * (0.08f + 0.2f * i));
                ShearLine(at, at + new Vector2(face * Random.Range(0.04f, 0.14f), -height * Random.Range(0.2f, 0.3f)), 0.013f, 0.12f);
            }
            After(lands, () =>
            {
                if (I == null) return;
                I.DeckSplit(ground, face, 1f);
                I.CelDust(ground, face, 1.15f);
                I.CelDust(ground, -face, 0.9f, 4);
            });
        }

        /// <summary>
        /// Whirlwind Feint's cancelled swing: the swing starts behind him at the drawn point <paramref name="tip"/> and is dropped. Three hair-thin needles of air run on a little from there and
        /// stop behind his back, and a few embers drift off. Nothing of it reaches in front of him: it must never read as a cut that lands.
        /// </summary>
        public void FeintSmear(Vector2 tip, float face)
        {
            for (int i = 0; i < 3; i++)
            {
                Vector2 at = tip + new Vector2(face * 0.1f * i, 0.07f - 0.08f * i);
                ShearLine(at, at + new Vector2(face * (0.62f - 0.15f * i), -0.1f), 0.012f, 0.16f, BehindFighters + 2);
            }
            for (int i = 0; i < 5; i++)
                Emit(_embers, tip + Random.insideUnitCircle * 0.1f, new Vector2(-face * Random.Range(0.2f, 0.9f), Random.Range(0.1f, 0.6f)), 0.032f, Random.Range(0.3f, 0.5f), Metal);
        }

        /// <summary>The sidestep's skid: dirt thrown low and back, and a dark streak on the floor that fades.</summary>
        public void Skid(Vector2 feet, float face)
        {
            CelDust(feet, -face, 0.9f);
            Vector2 a = feet - Vector2.right * face * 0.7f, b = feet;
            var dirt = new Color(0.18f, 0.13f, 0.12f, 1f);
            Dyn("Skid", MeshKit.Alpha, Order - 28, 0.7f, false, (rib, u) =>
            {
                float al = 0.4f * (1f - u);
                for (int i = 0; i <= 6; i++)
                {
                    float t = i / 6f;
                    Vector2 p = Vector2.Lerp(a, b, t) + Vector2.up * 0.01f;
                    float w = 0.018f * Mathf.Sin(t * Mathf.PI);
                    rib.Add(p + Vector2.up * w, p - Vector2.up * w, dirt.WithA(al), dirt.WithA(al));
                }
            });
        }

        /// <summary>
        /// A thrust, seen on the frame it hits: a spearhead of light from the guard at <paramref name="from"/> along the whole blade and on past its point, widest near the front, with two needles
        /// of air torn off beside it. It is there whole at once, then its root runs after its point, and it is gone in 9 frames. One-sided (not the eye tell's even streak): white core, crimson body, black edge;
        /// three sparks off the end.
        /// </summary>
        public void NeedleFlash(Vector2 from, Vector2 dir, float length = 1.6f, float life = 9 / 60f)
        {
            Vector2 d = dir.normalized, n = new(-d.y, d.x);
            void Draw(Ribbon rib, float u, float edge, float share, Color c)
            {
                float reach = length * KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.55f + u / 0.2f)), root = reach * KMath.Apply(Ease.InQuad, Mathf.Clamp01((u - 0.22f) / 0.78f));
                Kite(rib, from, d, root, reach, 0.085f * share * (1f - u * u), c, edge * (1f - u), 0.66f);
            }
            Dyn("Needle", MeshKit.Alpha, Order + 56, life, false, (rib, u) => { Draw(rib, u, 0.018f, 1f, BloodBlack); Draw(rib, u, 0f, 1f, Crimson); });
            Dyn("NeedleCore", AddHDR(2.6f), Order + 57, life * 0.75f, false, (rib, u) => Draw(rib, u * 0.75f, 0f, 0.56f * (1f - 0.5f * u), Color.white));
            for (int side = -1; side <= 1; side += 2)
                ShearLine(from + d * (length * 0.45f) + n * (0.13f * side), from + d * (length * 0.98f) + n * (0.17f * side), 0.012f, 0.12f, Order + 54);
            for (int i = 0; i < 3; i++)
                Emit(_sparks, from + d * length, d * Random.Range(2.5f, 5f) + Random.insideUnitCircle * 0.6f, 0.025f, 0.2f, i == 0 ? Color.white : Crimson);
        }

        // =========================================================================================
        //  PHASE 2: STATIC, GROUND LIGHTNING, TETHERS, WIND BLADES
        // =========================================================================================
        // as wide as the Static Cross's hit area (1.2 m)
        static readonly Vector2 CrossArmA = new(0.56f, 0.4f), CrossArmB = new(0.56f, -0.44f);

        /// <summary>
        /// The Static Cross's linger: the X of the two draws stays, dim crimson, re-struck every 4 frames; its flicker and the arcs crawling along its arms
        /// rise towards the snap. It must never look like the snap. The X stands behind both fighters: he walks on into it before it snaps, and over him it looked like a blow on himself. The
        /// warning in front of them lies on the deck, at height <paramref name="deck"/>.
        /// </summary>
        public void StaticCrossMark(Vector2 c, float deck, float seconds)
        {
            if (seconds <= 0f) return;
            var jagA = new Jag(c - CrossArmA, c + CrossArmA, 10, 0.025f, 0, Random.Range(1, 1 << 20));
            var jagB = new Jag(c - CrossArmB, c + CrossArmB, 10, 0.025f, 0, Random.Range(1, 1 << 20));
            float arcAt = 0f;
            void Cross(Ribbon rib, float u, float w, Color col, float alpha)
            {
                int s = Mathf.FloorToInt(u * seconds / 0.067f);
                jagA.Strike(s); jagB.Strike(s);
                float flick = (0.45f + 0.4f * u + Random.Range(-0.06f, 0.06f)) * alpha;
                PolyStrip(rib, jagA.main, w * 0.2f, w, col.WithA(col.a * flick), false);
                PolyStrip(rib, jagB.main, w * 0.2f, w, col.WithA(col.a * flick), false);
            }
            // What says where not to stand, in front of both: a cross of cracks on the deck as wide as the hit area, and a thread of lightning climbing at each end of it, knee-high at first and
            // chest-high as it is about to snap.
            const float Half = 0.6f;
            var cracks = new[]
            {
                new Jag(new Vector2(c.x - Half, deck + 0.07f), new Vector2(c.x + Half, deck - 0.02f), 9, 0.018f, 0, Random.Range(1, 1 << 20)),
                new Jag(new Vector2(c.x - Half, deck - 0.02f), new Vector2(c.x + Half, deck + 0.07f), 9, 0.018f, 0, Random.Range(1, 1 << 20)),
            };
            var threads = new[]
            {
                new Jag(new Vector2(c.x - Half, deck + 0.02f), new Vector2(c.x - Half, deck + 1.05f), 8, 0.05f, 0, Random.Range(1, 1 << 20)),
                new Jag(new Vector2(c.x + Half, deck + 0.02f), new Vector2(c.x + Half, deck + 1.05f), 8, 0.05f, 0, Random.Range(1, 1 << 20)),
            };
            var run = new List<Vector2>(9);
            Dyn("StaticCrossDeck", MeshKit.Alpha, Order - 8, seconds, false, (rib, u) =>
            {
                int s = Mathf.FloorToInt(u * seconds / 0.067f);
                float half = Mathf.Lerp(0.013f, 0.026f, u) * (s % 2 == 0 ? 1f : 0.75f);
                int climbed = Mathf.RoundToInt(Mathf.Lerp(3f, 8f, u));
                for (int layer = 0; layer < 2; layer++)
                {
                    float edge = layer == 0 ? 0.014f : 0f;
                    Color col = layer == 0 ? BloodBlack : Crimson;
                    foreach (var crack in cracks) { crack.Strike(s); HardLine(rib, crack.main, half + edge, half + edge, col); }
                    foreach (var thread in threads)
                    {
                        thread.Strike(s);
                        run.Clear();
                        for (int i = 0; i <= climbed; i++) run.Add(thread.main[i]);
                        HardLine(rib, run, half * 0.8f + edge, edge * 0.3f, col);
                    }
                }
            });
            Dyn("StaticCrossRim", MeshKit.Alpha, BehindFighters, seconds, false, (rib, u) => Cross(rib, u, 0.05f, BloodBlack, 1.4f));
            Dyn("StaticCrossMark", AddHDR(2.4f), BehindFighters + 1, seconds, false, (rib, u) =>
            {
                Cross(rib, u, 0.024f, Crimson, 1f);
                if (u * seconds >= arcAt)
                {
                    arcAt += Mathf.Lerp(0.09f, 0.035f, u);
                    for (int k = 0; k < 2; k++)
                    {
                        Vector2 arm = k == 0 ? CrossArmA : CrossArmB;
                        float t0 = Random.Range(-1f, 0.6f);
                        Vector2 from = c + arm * t0, to = c + arm * (t0 + Random.Range(0.25f, 0.45f)) + Random.insideUnitCircle * 0.08f;
                        Bolt(from, to, 0.016f, 0.09f, Crimson, 5, 0.05f, 0, false, BehindFighters + 2);
                    }
                    if (Random.value < 0.5f) Emit(_sparks, c + CrossArmA * Random.Range(-1f, 1f), Random.insideUnitCircle * 1.5f, 0.025f, 0.2f, Crimson);
                }
            });
        }

        /// <summary>
        /// The Static Cross snaps, in front of both fighters: each of its four arms shoots out as a thin tongue split in two, with a hair of lightning in the fork, and all of it is gone in 6 frames.
        /// The upper arms are the shorter ones and stay under his face; pieces of a ring run out over the deck. Then sparks and embers.
        /// </summary>
        public void StaticCrossSnap(Vector2 c, float deck)
        {
            var tongues = new Shard[8];
            for (int i = 0; i < 4; i++)
            {
                Vector2 arm = (i < 2 ? CrossArmA : CrossArmB) * (i % 2 == 0 ? 1f : -1f);
                float angle = KMath.Ang(arm), reach = arm.y > 0f ? 0.58f : 0.84f;
                tongues[i * 2] = new Shard { angle = angle + Random.Range(5f, 8f), reach = reach * Random.Range(0.95f, 1.1f), half = 0.026f };
                tongues[i * 2 + 1] = new Shard { angle = angle - Random.Range(5f, 9f), reach = reach * Random.Range(0.68f, 0.82f), half = 0.019f };
                Bolt(c, c + arm.normalized * (reach * 1.12f), 0.016f, 6 / 60f, Crimson, 6, 0.045f, 0, false, Order + 60);
            }
            Burst("StaticCrossSnap", c, tongues, Crimson, 6 / 60f, false, 0.65f, Order + 58);
            BrokenRing(new Vector2(c.x, deck), 0.75f, Crimson, 9 / 60f);
            for (int i = 0; i < 12; i++)
                Emit(_sparks, c, Random.insideUnitCircle.normalized * Random.Range(2f, 5f), 0.03f, Random.Range(0.25f, 0.4f), i % 3 == 0 ? Color.white : Crimson);
            for (int i = 0; i < 4; i++)
                Emit(_embers, c + Random.insideUnitCircle * 0.3f, new Vector2(Random.Range(-0.2f, 0.2f), Random.Range(0.2f, 0.6f)), 0.035f, 0.5f, Crimson);
            GameFeel.Shake(0.2f);
        }

        /// <summary>The cleave's V: two diagonal floor lines from in front of the blade fanning forward (one nearer the camera, one further), both
        /// telegraphed by the dim crawling crack of the floor spark line.</summary>
        public void VeeMark(Vector2 apex, float face, float length, float seconds)
        {
            SparkLineMark(apex, apex + new Vector2(face * length, -0.14f), seconds);
            SparkLineMark(apex, apex + new Vector2(face * length, 0.18f), seconds);
        }

        /// <summary>The V erupts: both lines strike as floor spark lines.</summary>
        public void VeeStrike(Vector2 apex, float face, float length)
        {
            SparkLineStrike(apex, apex + new Vector2(face * length, -0.14f));
            SparkLineStrike(apex, apex + new Vector2(face * length, 0.18f));
        }

        /// <summary>
        /// One step of Fulmination Drag's rooster tail (every 2 frames), from the dragged point <paramref name="tip"/>: hard shards kicked back off the deck and, when
        /// <paramref name="microBolt"/>, a micro-bolt hopping off the gouge behind it. The gouge itself runs on every frame (<see cref="DragGouge"/>).
        /// </summary>
        public void RoosterTail(Vector2 tip, float floorY, float face, bool microBolt)
        {
            Vector2 at = new(tip.x, floorY + 0.03f);
            var shards = new Shard[3];
            for (int i = 0; i < 3; i++)
            {
                float a = 28f + 26f * i + Random.Range(-10f, 10f);
                shards[i] = new Shard { angle = face > 0f ? 180f - a : a, reach = Random.Range(0.28f, 0.5f), half = Random.Range(0.018f, 0.03f) };
            }
            Burst("Rooster", at, shards, Crimson, 7 / 60f, false, 0.5f, Order + 8);
            if (microBolt) Arc(at, at + new Vector2(-face * Random.Range(0.15f, 0.35f), Random.Range(0.2f, 0.4f)), 0.09f, 0.014f);
        }

        /// <summary>The flick's upward fan: shards off the tip along the cut, then seven jagged lightning needles fanning up over 3 frames, biased forward; sparks up.</summary>
        public void NeedleFan(Vector2 p, float face)
        {
            CutFlare(p, new Vector2(face * 0.45f, 1f), 0.75f);
            for (int i = 0; i < 7; i++)
            {
                float ang = 40f + i * 14f + Random.Range(-4f, 4f);
                if (face < 0f) ang = 180f - ang;
                float len = Random.Range(0.8f, 1.8f);
                Vector2 end = p + KMath.Dir(ang) * len;
                After(i * 0.008f, () => { if (I != null) I.Bolt(p, end, 0.022f, 0.2f, Crimson, 6, len * 0.09f, 0); });
            }
            for (int i = 0; i < 10; i++)
                Emit(_sparks, p, KMath.Dir(face > 0f ? Random.Range(45f, 120f) : Random.Range(60f, 135f)) * Random.Range(3f, 7f), 0.03f, Random.Range(0.3f, 0.5f), i % 3 == 0 ? Color.white : Crimson);
        }

        /// <summary>A gouge pillar: a light column and a bolt rising out of the floor (a quick rising streak first), a star at its foot, sparks up, a scorch.</summary>
        public void GougePillar(Vector2 ground, float height = 3f)
        {
            Vector2 top = ground + new Vector2(Random.Range(-0.15f, 0.15f), height);
            Dyn("PillarRise", AddHDR(3f), Order + 57, 0.12f, false, (rib, u) =>
            {
                float h = height * KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u / 0.5f));
                float w = 0.06f * (1f - u);
                Color c = Color.white.WithA(1f - u);
                rib.Add(ground + Vector2.right * w, ground - Vector2.right * w, c, c);
                rib.Add(ground + new Vector2(w * 0.3f, h), ground + new Vector2(-w * 0.3f, h), c.WithA(0f), c.WithA(0f));
            });
            LightPillar(ground, top, 0.3f, 0.4f, new Color(1f, 0.35f, 0.4f, 0.9f));
            Bolt(top, ground, 0.06f, 0.32f, Crimson, 12, 0.16f, 2);
            Star(ground + Vector2.up * 0.25f, 0.6f, Color.white, Crimson);
            for (int i = 0; i < 10; i++)
                Emit(_sparks, ground + Vector2.up * Random.Range(0.1f, height * 0.5f), new Vector2(Random.Range(-1.5f, 1.5f), Random.Range(1.5f, 4f)), 0.03f, Random.Range(0.3f, 0.5f), i % 2 == 0 ? Color.white : Crimson);
            Scorch(ground, 0.45f, 0.8f);
        }

        /// <summary>
        /// Arc Anchor's thrown tachi: the blade spinning inside a crimson-white buzzsaw halo while it flies (it rides <paramref name="follow"/>), planted in
        /// the floor and humming once it lands, and a flickering static tether from his far hand to it the whole time (dim, no white core: a strike's
        /// value never). It goes when <paramref name="keep"/> says (the blink, the recall, the move ending).
        /// </summary>
        public void AnchorBlade(Fighter owner, Transform follow, Vector2 start, float face, float groundY, System.Func<bool> keep)
        {
            if (owner == null) return;
            var go = new GameObject("AnchorBlade");
            go.transform.SetParent(transform, false);
            var fx = new AnchorFx
            {
                go = go, life = 3f, vfx = this, owner = owner, follow = follow, keep = keep, at = start, face = face, groundY = groundY, seed = Random.Range(1, 1 << 20),
                rim = new Ribbon("TetherRim", go.transform, MeshKit.Alpha, Order + 44),
                tether = new Ribbon("Tether", go.transform, AddHDR(2f), Order + 46),
                halo = new Ribbon("Halo", go.transform, AddHDR(2.4f), Order + 52),
                blade = new Ribbon("Blade", go.transform, MeshKit.Alpha, Order + 53),
                veins = new Ribbon("Veins", go.transform, AddHDR(2f), Order + 54),
            };
            go.AddComponent<MeshOwner>().meshes.AddRange(new[] { fx.rim.mesh, fx.tether.mesh, fx.halo.mesh, fx.blade.mesh, fx.veins.mesh });
            _live.Add(fx);
            fx.Tick(0f);
        }

        class AnchorFx : Fx
        {
            public Vfx vfx; public Fighter owner; public Transform follow; public System.Func<bool> keep;
            public Ribbon rim, tether, halo, blade, veins;
            public Vector2 at; public float face, groundY; public int seed;
            float _spin, _restrike;
            int _strike;
            bool _planted;
            readonly List<Vector2> _pts = new();

            public override void Tick(float u)
            {
                if (owner == null || owner.rig == null || keep == null || !keep()) { t = life; Clear(); return; }
                float dt = Application.isPlaying ? Time.deltaTime : 1f / 60f;
                var state = RaikonAscendant.StateOf(owner);
                bool flying = follow != null && !state.anchorEnded;
                if (flying) at = follow.position;
                else if (!_planted)
                {
                    _planted = true;
                    at = new Vector2(state.anchorEnded ? state.anchorAt.x : at.x, groundY);
                }
                _spin += dt * (flying ? 1500f : 0f);
                _restrike += dt;
                bool struck = false;
                if (_restrike >= RestrikeSeconds) { _restrike = 0f; _strike++; struck = true; }

                float bladeAng = flying ? _spin : (face > 0f ? 118f : 62f);       // planted: tip in the floor, hilt up and back
                Vector2 d = KMath.Dir(bladeAng);
                float length = owner.Character.bladeLength * owner.Character.bodyScale;
                Vector2 tip = flying ? at - d * (.38f * length) : at;
                Vector2 guard = tip + d * length, hilt = guard + d * (.24f * length);
                RaikonAnchors.Now(owner);
                Vector2 hand = RaikonAnchors.Body(owner, B.HandF);

                // the tether: a long jagged line re-struck every 3 frames, flickering dim
                var r = new System.Random(seed * 31 + _strike);
                float F() => (float)r.NextDouble();
                float len = (hilt - hand).magnitude;
                int segs = Mathf.Clamp(Mathf.RoundToInt(len / 0.25f), 6, 40);
                Vector2 dd = hilt - hand, nn = dd.sqrMagnitude > 1e-8f ? new Vector2(-dd.y, dd.x).normalized : Vector2.up;
                _pts.Clear();
                for (int i = 0; i <= segs; i++)
                {
                    float tt = i / (float)segs, pin = Mathf.Sin(tt * Mathf.PI);
                    _pts.Add(Vector2.Lerp(hand, hilt, tt) + nn * ((F() - 0.5f) * 0.12f * pin));
                }
                float flick = 0.35f + 0.25f * F();
                rim.Begin(); PolyStrip(rim, _pts, 0.04f, 0.04f, BloodBlack.WithA(0.4f), true); rim.End();
                tether.Begin(); PolyStrip(tether, _pts, 0.016f, 0.016f, Crimson.WithA(flick), true); tether.End();

                // the halo: three broken arcs spinning round the flying blade, re-struck; once planted, a faint hum
                halo.Begin();
                if (flying)
                {
                    // two hooked blades of light on the circle its ends cut, pointed behind, thick at the steel
                    for (int layer = 0; layer < 2; layer++)
                        for (int k = 0; k < 2; k++)
                        {
                            float head = bladeAng + (k == 0 ? 180f : 0f), sweep = 105f - 35f * k, r0 = length * (k == 0 ? .38f : .62f);
                            halo.Break();
                            for (int i = 0; i <= 16; i++)
                            {
                                float s = i / 16f;
                                Vector2 rd = KMath.Dir(head - sweep * (1f - s));
                                float w = (layer == 0 ? 0.045f : 0.018f) * s * s;
                                Color c = layer == 0 ? Crimson : HotWhite;
                                halo.Add(at + rd * (r0 + w * 0.4f), at + rd * (r0 - w), c, c);
                            }
                        }
                }
                halo.End();
                if (!flying && struck && _strike % 3 == 0) vfx.Arc(at + Random.insideUnitCircle * 0.2f, at + d * 0.3f + Random.insideUnitCircle * 0.2f, 0.08f, 0.011f);

                Tachi(tip, guard, d * length);
            }

            // The point stays planted. The steel bows away from the straight line to the guard.
            void Tachi(Vector2 tip, Vector2 guard, Vector2 axis)
            {
                Vector2 across = new Vector2(-axis.y, axis.x) * face;
                Color gold = new(.95f, .68f, .32f), bronze = new(.48f, .23f, .09f);
                blade.Begin();
                veins.Begin();
                for (int i = 0; i <= 24; i++)
                {
                    float k = i / 24f;
                    Vector2 p = Vector2.Lerp(tip, guard, k) + across * (.17f * k * (1f - k));
                    float width = Mathf.Min(1f, k * 6f) * (.021f + k * .012f);
                    blade.Add(p - across * width, p + across * width, BloodBlack, Crimson);
                    Vector2 vein = p + across * (width * (Hash(i, seed) - .5f));
                    veins.Add(vein - across * (width * .14f), vein + across * (width * .14f), Crimson, HotWhite);
                }
                // A pale cutting edge, red binding over a dark grip, and the round guard seen on edge.
                blade.Break();
                for (int i = 0; i <= 24; i++)
                {
                    float k = i / 24f;
                    float width = Mathf.Min(1f, k * 6f) * (.021f + k * .012f);
                    Vector2 p = Vector2.Lerp(tip, guard, k) + across * (.17f * k * (1f - k));
                    blade.Add(p + across * width, p + across * (.76f * width), HotWhite, Steel);
                    if (i % 3 != 1) continue;
                    Vector2 vein = p + across * (width * (Hash(i, seed) - .5f));
                    veins.AddTriangle(vein - axis * .009f, vein + axis * .009f, p + across * (i % 2 == 0 ? width : -width) + axis * .05f,
                        HotWhite, Crimson, Crimson);
                }
                void Band(float from, float to, float w, float slant, Color a, Color b)
                {
                    Vector2 half = across * w + axis * slant;
                    blade.Break();
                    blade.Add(guard + axis * from - half, guard + axis * from + half, a, b);
                    blade.Add(guard + axis * to - half, guard + axis * to + half, a, b);
                }
                Band(0, .25f, .024f, 0, BloodBlack, BloodBlack);
                for (int i = 0; i < 7; i++) Band(.025f + .03f * i, .044f + .03f * i, .024f, .01f, BloodBlack, Crimson);
                Band(.238f, .258f, .025f, 0f, bronze, gold);
                Band(-.05f, 0f, .035f, 0f, bronze, gold);
                blade.Break();
                for (int i = 0; i <= 16; i++)
                {
                    float angle = Mathf.PI * i / 16;
                    Vector2 p = guard + across * (.072f * Mathf.Cos(angle)), h = axis * (.028f * Mathf.Sin(angle));
                    blade.Add(p - h, p + h, gold, bronze);
                }
                blade.End();
                veins.End();
            }

            void Clear()
            {
                rim.Begin(); rim.End(); tether.Begin(); tether.End(); halo.Begin(); halo.End(); blade.Begin(); blade.End(); veins.Begin(); veins.End();
            }
        }

        /// <summary>The thrown tachi lands: impact sparks thrown up and back, a small ring, dust and a scorch where it sticks.</summary>
        public void AnchorLand(Vector2 at, float groundY, float face)
        {
            Vector2 g = new(at.x, groundY);
            for (int i = 0; i < 12; i++)
                Emit(_sparks, g + Vector2.up * 0.1f, KMath.Dir(face > 0f ? Random.Range(95f, 165f) : Random.Range(15f, 85f)) * Random.Range(2.5f, 6f), 0.03f, Random.Range(0.25f, 0.45f), i % 3 == 0 ? Color.white : Crimson);
            FloorBurst(g, -face, 0.7f, Crimson);
            CelDust(g, -face, 0.7f, 4);
            Scorch(g, 0.3f, 0.6f);
        }

        /// <summary>The blink along the tether: crimson-white ghosts strung from where he stood to the hilt, and a dim streak along the line.</summary>
        public void TetherGhosts(FighterRig rig, Vector2 from, Vector2 to)
        {
            if (rig == null) return;
            int n = Mathf.Clamp(Mathf.FloorToInt((to - from).magnitude / 1.9f), 1, 3);
            for (int i = 1; i <= n; i++) FlatGhost(rig, 0.16f - 0.025f * i, (from - to) * (i / (float)n), 0.62f - 0.14f * (i - 1));
            Bolt(from + Vector2.up * 1.0f, to + Vector2.up * 1.0f, 0.03f, 0.16f, Crimson, 14, 0.08f, 0, false, Order + 50, 1f, 0f);
        }

        /// <summary>A deflected blade recalled: the tether yanks it back to the hand (a dim streak) and sparks at the catch.</summary>
        public void AnchorRecall(Vector2 from, Vector2 hand)
        {
            Bolt(from, hand, 0.03f, 0.18f, Crimson, 12, 0.1f, 0, false, Order + 50, 1f, 0f);
            for (int i = 0; i < 6; i++)
                Emit(_sparks, hand, Random.insideUnitCircle.normalized * Random.Range(1.5f, 3.5f), 0.025f, 0.25f, i % 2 == 0 ? Color.white : Crimson);
        }

        /// <summary>
        /// The extraction slash: broken crescents sweeping round him with the drawn blade, a wider set low over the deck, sparks thrown out all round. No line crosses
        /// his body: the cut itself is the blade's own (<see cref="RaikonBladeTrail"/>).
        /// </summary>
        public void RadialSlash(Vector2 ground, Vector2? centre = null, float face = 1f)
        {
            Vector2 c = centre ?? ground + Vector2.up;
            WheelArcs(new Vector2(c.x, Mathf.Lerp(ground.y, c.y, 0.75f)), 1.35f, 0.17f, face);
            BrokenRing(ground, 1.55f, Crimson);
            CelDust(ground, 1f, 1.5f, 6);
            CelDust(ground, -1f, 1.5f, 6);
            for (int i = 0; i < 16; i++)
                Emit(_sparks, c, KMath.Dir(i * 22.5f + Random.Range(-8f, 8f)) * Random.Range(3f, 6.5f), 0.032f, Random.Range(0.25f, 0.45f), i % 3 == 0 ? Color.white : Crimson);
            GameFeel.Shake(0.35f);
        }

        /// <summary>The shapes a wind crescent draws: 0 the tall vacuum blade, 1 the low crescent, 2 the X.</summary>
        public enum CrescentKind { Vacuum, Low, X }

        /// <summary>
        /// Gale Sever's wind blades in flight, riding <paramref name="follow"/>: a translucent pale crescent (alpha blended, so it reads as air, not
        /// light), crimson static crawling on its rim and re-struck every 3 frames, and twin dust wakes skimming the floor under it.
        /// </summary>
        public void WindCrescent(Transform follow, Vector2 start, float face, float groundY, CrescentKind kind)
        {
            var go = new GameObject("WindCrescent");
            go.transform.SetParent(transform, false);
            var fx = new CrescentFx
            {
                go = go, life = 3f, follow = follow, at = start, face = face, groundY = groundY, kind = kind, vfx = this, seed = Random.Range(1, 1 << 20),
                body = new Ribbon("CrescentBody", go.transform, MeshKit.Alpha, Order + 30),
                rim = new Ribbon("CrescentRim", go.transform, AddHDR(2.4f), Order + 32),
            };
            _live.Add(fx);
            fx.Tick(0f);
        }

        class CrescentFx : Fx
        {
            public Vfx vfx; public Transform follow; public Ribbon body, rim;
            public Vector2 at; public float face, groundY; public CrescentKind kind; public int seed;
            float _restrike, _wake;
            int _strike;
            readonly List<Vector2> _pts = new();

            public override void Tick(float u)
            {
                if (follow == null) { t = life; body.Begin(); body.End(); rim.Begin(); rim.End(); return; }
                at = follow.position;
                float dt = Application.isPlaying ? Time.deltaTime : 1f / 60f;
                _restrike += dt;
                if (_restrike >= RestrikeSeconds) { _restrike = 0f; _strike++; }
                var r = new System.Random(seed * 17 + _strike);
                body.Begin(); rim.Begin();
                switch (kind)
                {
                    case CrescentKind.Vacuum: Draw(r, at + new Vector2(-face * 0.12f, -0.62f), at + new Vector2(-face * 0.12f, 0.62f), 0.3f, 0.09f); break;
                    case CrescentKind.Low: Draw(r, new Vector2(at.x - face * 0.15f, groundY + 0.02f), new Vector2(at.x - face * 0.15f, groundY + 0.5f), 0.45f, 0.07f); break;
                    default:
                        foreach (float tilt in new[] { 35f, -35f })
                        {
                            Vector2 dd = KMath.Dir(90f + tilt) * 0.55f;
                            Draw(r, at - dd, at + dd, 0.22f, 0.07f);
                        }
                        break;
                }
                body.End(); rim.End();

                _wake -= dt;
                if (_wake <= 0f)
                {
                    _wake = 0.05f;
                    vfx.CelDust(new Vector2(at.x - face * 0.15f, groundY), -face, 0.6f, 2);
                }
            }

            /// <summary>
            /// One crescent from a to b bulging <paramref name="bulge"/> forward: a blade of air, pointed at both ends, black behind and white along its leading edge,
            /// with the static jumping ahead of it.
            /// </summary>
            void Draw(System.Random r, Vector2 a, Vector2 b, float bulge, float width)
            {
                Vector2 mid = (a + b) * 0.5f, ctrl = mid + Vector2.right * face * bulge * 2f;
                const int seg = 22;
                for (int layer = 0; layer < 3; layer++)
                {
                    var rib = layer == 2 ? rim : body;
                    Color c = layer == 0 ? BloodBlack : layer == 1 ? Shear : Color.white;
                    rib.Break();
                    for (int i = 0; i <= seg; i++)
                    {
                        float s = i / (float)seg;
                        Vector2 p = Quad(a, ctrl, b, s), n = Lead(a, ctrl, b, s);
                        float w = width * Mathf.Sin(s * Mathf.PI), edge = layer == 0 ? Mathf.Min(0.018f, w) : 0f;
                        rib.Add(p + n * (w * 0.5f + edge), p - n * ((layer == 2 ? -0.1f : 1f) * w + edge * 1.6f), c, c);
                    }
                }
                _pts.Clear();
                for (int i = 0; i <= seg; i += 2)
                {
                    float s = i / (float)seg;
                    _pts.Add(Quad(a, ctrl, b, s) + Lead(a, ctrl, b, s) * (width * 0.6f * Mathf.Sin(s * Mathf.PI) + (float)r.NextDouble() * 0.07f));
                }
                PolyStrip(body, _pts, 0.022f, 0.022f, BloodBlack, false);
                PolyStrip(body, _pts, 0.012f, 0.012f, Crimson, false);
            }

            /// <summary>Out of the bulge, the way it flies.</summary>
            Vector2 Lead(Vector2 a, Vector2 ctrl, Vector2 b, float s)
            {
                Vector2 tg = QuadTangent(a, ctrl, b, s), n = new(-tg.y, tg.x);
                return n.x * face < 0f ? -n : n;
            }
        }

        /// <summary>A wind crescent ends: it breaks where it stopped into a few pale shards and crimson sparks.</summary>
        public void CrescentEnd(Vector2 at)
        {
            var shards = new Shard[5];
            for (int i = 0; i < shards.Length; i++) shards[i] = new Shard { angle = i * 72f + Random.Range(-20f, 20f), reach = Random.Range(0.2f, 0.42f), half = Random.Range(0.018f, 0.03f) };
            Burst("CrescentEnd", at, shards, Shear, 7 / 60f, false, 0f);
            for (int i = 0; i < 5; i++) Emit(_sparks, at, Random.insideUnitCircle.normalized * Random.Range(1f, 2.5f), 0.022f, 0.2f, Crimson);
        }

        /// <summary>Faint wind streaks at the screen's edges, blowing the way the wind blades fly (a wide swing's air across the whole view).</summary>
        public void ScreenWind(float face, Fighter owner = null)
        {
            var cam = ViewCam(owner);
            if (cam == null) return;
            var view = ViewRect(cam);
            for (int i = 0; i < 6; i++)
            {
                bool left = i < 3;
                float x = left ? view.xMin + Random.Range(0.2f, 1.4f) : view.xMax - Random.Range(0.2f, 1.4f);
                float y = Mathf.Lerp(view.yMin, view.yMax, Random.Range(0.25f, 0.85f)), len = Random.Range(1.1f, 2f), sx = x;
                Dyn("ScreenWind", AddHDR(1.4f), Order + 70, 0.25f, false, (rib, u) =>
                {
                    float hx = sx + face * len * KMath.Apply(Ease.OutExpo, u);
                    Color c = Shear.WithA(0.25f * Mathf.Sin(u * Mathf.PI));
                    rib.AddTriangle(new Vector2(hx - face * len, y + 0.006f), new Vector2(hx - face * len, y - 0.006f), new Vector2(hx, y), c.WithA(0f), c.WithA(0f), c);
                });
            }
        }

        /// <summary>
        /// The X-crescent's burning static residue along the floor (<paramref name="nearX"/> to <paramref name="farX"/>): crimson embers ignite behind the
        /// crescent as it passes, small arcs crawl on it for <paramref name="seconds"/>, and it cools to blood black.
        /// </summary>
        public void StaticResidue(float nearX, float farX, float floorY, float seconds, float sweepSpeed = 14f)
        {
            float span = Mathf.Abs(farX - nearX);
            float arcAt = 0f;
            Dyn("ResidueGlow", AddHDR(1.6f), Order - 11, seconds, false, (rib, u) =>
            {
                float lit = Mathf.Clamp01(u * seconds * sweepSpeed / Mathf.Max(0.1f, span));
                float x1 = Mathf.Lerp(nearX, farX, lit);
                float a = 0.85f * Mathf.Sqrt(1f - u) * (0.8f + Random.Range(-0.15f, 0.15f));
                Color c = Crimson.WithA(a);
                const int seg = 10;
                for (int i = 0; i <= seg; i++)
                {
                    Vector2 p = new(Mathf.Lerp(nearX, x1, i / (float)seg), floorY + 0.012f);
                    rib.Add(p + Vector2.up * 0.055f, p - Vector2.up * 0.02f, c.WithA(0f), c);
                }
                if (u * seconds >= arcAt && lit > 0.05f)
                {
                    arcAt += Random.Range(0.05f, 0.1f);
                    float x = Mathf.Lerp(nearX, x1, Random.value);
                    Arc(new Vector2(x, floorY + 0.02f), new Vector2(x + Random.Range(-0.35f, 0.35f), floorY + Random.Range(0.1f, 0.3f)), 0.1f, 0.014f);
                    if (Random.value < 0.4f) Emit(_embers, new Vector2(x, floorY + 0.03f), new Vector2(Random.Range(-0.2f, 0.2f), Random.Range(0.4f, 0.9f)), 0.035f, 0.5f, Crimson);
                }
            });
            Dyn("ResidueCool", MeshKit.Alpha, Order - 30, seconds * 1.2f, false, (rib, u) =>
            {
                Color c = BloodBlack.WithA(0.45f * (1f - u));
                rib.Add(new Vector2(nearX, floorY + 0.03f), new Vector2(nearX, floorY - 0.01f), c, c);
                rib.Add(new Vector2(farX, floorY + 0.03f), new Vector2(farX, floorY - 0.01f), c, c);
            });
        }

        // =========================================================================================
        //  PHASE 3: THE STORM CALLED DOWN
        // =========================================================================================
        /// <summary>Tempest Cage's hilt slam: the deck splits under the point, shards and dust go up. The spears, the fall, the copy and the cuts that wait are in Vfx.StormCall.cs.</summary>
        public void HiltSlam(Vector2 p, float face = 1f)
        {
            DeckSplit(p, face, 0.9f);
            FloorBurst(p, face, 0.9f, Crimson);
            GroundCracks(p, 0.9f, 5, 0.5f);
            CelDust(p, 1f, 1f, 4);
            CelDust(p, -1f, 1f, 4);
        }
    }
}
