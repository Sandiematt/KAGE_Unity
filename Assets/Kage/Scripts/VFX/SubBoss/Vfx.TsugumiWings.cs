using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Tsugumi's wings of cut glass, and what they do. While a blow is loaded there is only a tip of glass on each feather of her own mantle (<see cref="TsugumiEdge"/>). The wings themselves belong to the
    /// blow that lands: they burst out of her with it and are in pieces within half a second (<see cref="TsugumiWingsLand"/>). A bird's wing in
    /// quills: an arm of rose-gold from the shoulder to the wrist, six long quills off the wrist with barbs on their lower edge, five short ones along the arm. They stand behind both fighters.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>How a pair of wings stands: every share from 0 to 1.</summary>
        struct WingPose
        {
            /// <summary>Folded along her back at 0, spread at 1.</summary>
            public float open;
            /// <summary>Whole at 0. By 1 every quill has let go and is gone.</summary>
            public float shed;
            /// <summary>Degrees the arms are raised above where they rest, or lowered.</summary>
            public float lift;
            /// <summary>Where along the wing the light is that runs over it, 0 at the shoulder. Past 1.3 there is none.</summary>
            public float shine;
            public float scale;
            /// <summary>How brightly every edge burns, 0 to 1: the first frames of a burst.</summary>
            public float flash;
        }

        /// <summary>Both wings from the shoulders at <paramref name="c"/>. She is seen from the side: the wing behind her is the greater one, the one before her stands higher and is shorter.</summary>
        static void GlassWings(Ribbon rib, Ribbon hot, Vector2 c, float face, in WingPose pose, float seed)
        {
            Wing(rib, hot, c + new Vector2(face * 0.05f, 0.05f) * pose.scale, face, 0.74f, 16f, pose, seed + 7f);
            Wing(rib, hot, c - new Vector2(face * 0.08f, 0f) * pose.scale, -face, 1f, 0f, pose, seed);
        }

        static void Wing(Ribbon rib, Ribbon hot, Vector2 shoulder, float side, float share, float raised, in WingPose pose, float seed)
        {
            float size = pose.scale * share, open = pose.open;
            if (size <= 0f || open <= 0.01f) return;
            float arm = Mathf.Lerp(-38f, 47f + raised, open) + pose.lift;
            Vector2 wrist = shoulder + Side(arm, side) * (0.78f * size * (0.35f + 0.65f * open));
            // the short quills hang off the arm and lie under the long ones
            for (int i = 4; i >= 0; i--)
            {
                float k = i / 4f, fan = Mathf.Clamp01(open * 1.5f - 0.3f - 0.2f * k);
                Quill(rib, hot, Vector2.Lerp(wrist, shoulder, 0.16f + 0.72f * k), Mathf.Lerp(-62f, arm - 92f - 13f * k, fan), side,
                    size * Mathf.Lerp(0.98f, 0.52f, k) * (0.3f + 0.7f * fan), size * 0.062f, pose, 0.35f * (1f - k), 0.45f + 0.1f * i, seed + i, 0);
            }
            for (int i = 5; i >= 0; i--)
            {
                float k = i / 5f, fan = Mathf.Clamp01(open * 1.35f - 0.35f * (1f - k));
                Quill(rib, hot, Vector2.Lerp(wrist, shoulder, 0.05f * i), Mathf.Lerp(-66f, arm + Mathf.Lerp(20f, -74f, k), fan), side,
                    size * Mathf.Lerp(1.62f, 1.12f, k) * (0.3f + 0.7f * fan), size * Mathf.Lerp(0.085f, 0.07f, k), pose, 1f - 0.45f * k, 0.09f * i, seed + 11f + i, 3);
            }
            float whole = 1f - Mathf.Clamp01(pose.shed * 1.6f);
            if (rib == null || whole <= 0f) return;
            float w = 0.03f * size * whole;
            HairLine(rib, shoulder, wrist + (wrist - shoulder).normalized * (0.1f * size), w + 0.014f, TsugumiInk, 0.72f);
            HairLine(rib, shoulder, wrist + (wrist - shoulder).normalized * (0.06f * size), w, TsugumiRoseGlow, 0.72f);
        }

        static Vector2 Side(float angle, float side)
        {
            Vector2 d = KMath.Dir(angle);
            return new Vector2(d.x * side, d.y);
        }

        /// <summary>
        /// One quill. <paramref name="place"/> is where the light has to be to catch it and <paramref name="late"/> its turn to let go, both 0 to 1. Once loose it slides off along itself, falls and gets short.
        /// </summary>
        static void Quill(Ribbon rib, Ribbon hot, Vector2 root, float angle, float side, float len, float half, in WingPose pose, float place, float late, float seed, int barbs)
        {
            float loose = Mathf.Clamp01((pose.shed - 0.4f * Mathf.Clamp01(late)) / 0.6f), left = 1f - loose * loose;
            if (left <= 0.02f || len < 0.03f) return;
            float r = Hash((int)(seed * 3f), 1.7f);
            angle += (r - 0.5f) * 5f - loose * (30f + 60f * r);
            Vector2 d = Side(angle, side), n = Side(angle - 90f, side);
            root += d * (0.35f * loose) + new Vector2(side * 0.3f * loose, -0.9f * loose * loose);
            Vector2 tip = root + d * (len * left);
            float shine = Mathf.Clamp01(1f - Mathf.Abs(pose.shine - place) * 4.5f), light = Mathf.Max(shine, pose.flash);
            half *= 0.55f + 0.45f * left;
            for (int i = 0; i < barbs; i++)
            {
                Vector2 at = Vector2.Lerp(root, tip, 0.42f + 0.16f * i);
                Splinter(rib, null, at + n * (half * 0.4f), at + d * (len * 0.1f * left) + n * (half * (2.1f - 0.35f * i)), half * 0.42f, -0.7f, 0.013f, 0.3f);
            }
            Splinter(rib, hot, root, tip, half, light > 0f ? 1f : (r < 0.5f ? 0.45f : 0.7f), 0.03f, 0.42f, light);
            if (shine > 0.35f) DiamondGlint(rib, hot, tip, 0.17f * shine, angle + 45f, shine);
        }

        /// <summary>
        /// A blow is loading: each feather of her own mantle gets a tip of glass, from over her head to low behind her back. They lie behind her, so no more of them is seen than what stands out past the
        /// feathers, a hand's breadth or two. Light runs along them, and as frame <paramref name="until"/> comes near they burn. Cut short, they are gone at once.
        /// </summary>
        void TsugumiEdge(Fighter f, float from, float until, float view = 0f)
        {
            var m = f.move;
            float seed = Random.Range(0f, 50f);
            GlassTrack("TsugumiMantleEdge", BehindBoth(f, 12), (m.total + 6) / 60f, (rib, hot, u) =>
            {
                if (!TsugumiPlaces.Playing(f, m)) return false;
                float t = f.MoveTime;
                if (t >= until) return false;
                if (rib != null && view > 0f) TsugumiView(f, view);
                if (t < from || f.Vanished) return true;
                float grown = KMath.Apply(Ease.OutBack, Mathf.Clamp01((t - from + 1f) / 7f)), near = Mathf.Clamp01(1f - (until - t) / 10f), flare = Mathf.Clamp01(1f - (TsugumiClock - _edgeLit) / 0.25f);
                float run = Mathf.Repeat(t - from, 40f) / 26f;
                Vector2 c = TsugumiPlaces.Chest(f) + new Vector2(-f.facing * 0.1f, 0.12f);
                const int n = 9;
                for (int i = 0; i < n; i++)
                {
                    float k = i / (n - 1f), light = Mathf.Max(near, flare, Mathf.Clamp01(1f - Mathf.Abs(run - k) * 5f));
                    Vector2 d = Side(Mathf.Lerp(98f, 214f, k) + 8f * (Hash(i, seed) - 0.5f) + 2f * Mathf.Sin(t * 0.13f + i), f.facing);
                    float reach = (0.8f + 0.12f * Hash(i * 3, seed)) * (0.6f + 0.4f * grown);
                    // rooted at her back, so none of them ever hangs loose in the air
                    Splinter(rib, hot, c + d * 0.15f, c + d * reach, 0.036f * grown, i % 2 == 0 ? 0.7f : -0.7f, 0.02f, 0.5f, light);
                }
                return true;
            });
        }

        /// <summary>Seconds of the fight: the game's own, or those of whoever shows a fight by hand.</summary>
        static float TsugumiClock => SampledTrail.TestClock != null ? SampledTrail.TestClock() : Time.time;

        float _edgeLit = -10f;      // when the glass on her mantle last flared
        float _changed = -100f;     // when she entered her second phase

        /// <summary>
        /// A blow of hers has landed, or been stopped by his guard: with the last one of a move that has them, her wings burst out of her (<see cref="TsugumiWingsBurst"/>). They are largest on the thrust
        /// she enters her second phase with and on the last dive and the last letter of her ultimate.
        /// </summary>
        internal void TsugumiWingsLand(Fighter f, HitWindow w)
        {
            if (f == null || f.rig == null || !f.IsAttacking) return;
            var m = f.move;
            if (m == TsugumiAbilities.DeadRecall)
            {
                // three letters come home one after the other: the first two only light the glass on her mantle
                _edgeLit = TsugumiClock;
                if (f.MoveTime >= 112f) TsugumiWingsBurst(f, 1.3f, -14f);
                return;
            }
            if (m.hits.Count == 0 || m.hits[m.hits.Count - 1] != w) return;
            if (m.id == "tsugumi.lunge") TsugumiWingsBurst(f, TsugumiClock - _changed < 2.6f ? 1.4f : 0.95f, -12f);
            else if (m == TsugumiAbilities.DeadDive1 || m == TsugumiAbilities.DeadDive2) TsugumiWingsBurst(f, 1.15f, 26f);
            else if (m == TsugumiAbilities.DeadDive3) TsugumiWingsBurst(f, 1.45f, 26f);
            else if (m.id == "tsugumi.stoop" || m.id == "tsugumi.stoop.air" || m.id == "tsugumi.falseAddress.answer") TsugumiWingsBurst(f, 1f, 26f);
            else if (m.id is TsugumiAbilities.WingbeatId or TsugumiAbilities.SmallPrintId) TsugumiWingsBurst(f, 1.05f, -20f);
            else if (m.id == TsugumiAbilities.OverflightId) TsugumiWingsBurst(f, 0.85f, -12f);
            else if (m.id == "tsugumi.flyingKnee" || m.id == "tsugumi.risingKnife.sender") TsugumiWingsBurst(f, 0.72f, -10f);
        }

        /// <summary>
        /// Her wings, all at once: open within two frames, every edge burning, whole for as long as the hit-stop of a heavy blow, then each quill lets go and falls. On real time, and gone in 27 frames. They
        /// stand behind both fighters, go with her while they are whole, and are left behind as they break.
        /// </summary>
        void TsugumiWingsBurst(Fighter f, float scale, float lift)
        {
            const float Frames = 27f, Whole = 8f;
            float seed = Random.Range(0f, 50f), face = f.facing;
            Vector2 c = TsugumiPlaces.Chest(f) + new Vector2(-face * 0.1f, 0.12f), last = TsugumiPlaces.Chest(f);
            Glass("TsugumiPrismWings", BehindBoth(f, 25), Frames / 60f, true, (rib, hot, u) =>
            {
                float t = u * Frames, shed = Mathf.Clamp01((t - Whole) / (Frames - Whole));
                if (rib != null && f.rig != null && !f.Vanished)
                {
                    Vector2 now = TsugumiPlaces.Chest(f), step = now - last;
                    last = now;
                    if (step.sqrMagnitude < 0.25f) c += step * Mathf.Clamp01(1f - 2.5f * shed);
                }
                var pose = new WingPose
                {
                    open = KMath.Apply(Ease.OutBack, Mathf.Clamp01((t + 1.5f) / 3.5f)), shed = shed, scale = scale * (1f + 0.06f * u),
                    lift = lift - 34f * shed, shine = 9f, flash = Mathf.Clamp01(1f - (t - 3f) / 9f),
                };
                GlassWings(rib, hot, c, face, pose, seed);
            });
        }

        /// <summary>The camera draws back so that <paramref name="height"/> metres can be seen while she is up there.</summary>
        static void TsugumiView(Fighter f, float height)
        {
            var camera = f.ctx != null ? f.ctx.Camera : null;
            if (camera != null) camera.FrameAttack(f, height, 0f);
        }

        // =========================================================================================== the wings shut

        /// <summary>
        /// Shut wings always say one thing: guard, don't swing. She folds her own mantle about her, and thin quills of glass run down its two edges, before her and behind her back. While a blow against them
        /// would be answered, porcelain runs down every edge and a broken ring turns in front. When he does strike them they stand, cracked, for as long as the fight holds still. <paramref name="until"/> is the frame they burst or open on.
        /// </summary>
        void TsugumiShell(Fighter f, float until)
        {
            var m = f.move;
            float start = f.MoveTime, seed = Random.Range(0f, 50f), liveFrom = m.counterFrom, liveTo = m.counterTo;
            TsugumiShellSide(f, m, start, until, seed, true);
            TsugumiShellSide(f, m, start, until, seed + 9f, false);
            if (liveFrom < 0f) return;
            // nobody struck: the glass falls off them
            Track("TsugumiShellOver", MeshKit.Alpha, Order, (m.total + 6) / 60f, (rib, u) =>
            {
                if (!TsugumiPlaces.Playing(f, m)) return false;
                if (f.MoveTime < until) return true;
                GlassSpray("TsugumiShellGlass", TsugumiPlaces.Chest(f) + new Vector2(f.facing * 0.2f, -0.1f), Vector2.up, 8, 130f, 0.6f, 1.8f, 0.07f, 0.5f, TsugumiPlaces.Floor(f));
                return false;
            });
            GlassTrack("TsugumiShellLive", Order + 26, (m.total + 6) / 60f, (rib, hot, u) =>
            {
                if (!TsugumiPlaces.Playing(f, m)) return false;
                float t = f.MoveTime;
                if (t > liveTo) return false;
                if (t < liveFrom) return true;
                float q = Mathf.Clamp01((t - liveFrom) / 5f), left = Mathf.Clamp01((liveTo - t) / 4f);
                BrokenHex(rib, hot, TsugumiPlaces.Chest(f) + new Vector2(f.facing * 0.5f, -0.1f), Mathf.Lerp(0.72f, 0.48f, KMath.Apply(Ease.OutCubic, q)), 6, t * 1.6f, 0.032f * left, 0.2f, 0.05f, seed);
                return true;
            });
        }

        void TsugumiShellSide(Fighter f, MoveDef m, float start, float until, float seed, bool before)
        {
            float seen = start;
            GlassTrack(before ? "TsugumiShellFront" : "TsugumiShellBack", before ? Order + 22 : BehindBoth(f, 25), (m.total + 6) / 60f, (rib, hot, u) =>
            {
                bool caught = TsugumiPlaces.Caught(f, m);
                if (!caught && !TsugumiPlaces.Playing(f, m)) return false;
                float t = caught ? seen : f.MoveTime;
                seen = t;
                if (t >= until) return false;
                float shut = KMath.Apply(Ease.OutBack, Mathf.Clamp01((t - start + 1f) / 7f)), side = before ? f.facing : -f.facing;
                float live = m.counterFrom >= 0 && t >= m.counterFrom && t <= m.counterTo ? 0.55f + 0.45f * Mathf.Sin(t * 0.5f) : 0f;
                Vector2 shoulder = TsugumiPlaces.Chest(f) + new Vector2(side * (before ? 0.2f : 0.05f), 0.3f), wrist = shoulder + Side(Mathf.Lerp(20f, 78f, shut), side) * 0.4f;
                int n = before ? 4 : 6;
                for (int i = n - 1; i >= 0; i--)
                {
                    float k = i / (n - 1f);
                    Vector2 root = Vector2.Lerp(wrist, shoulder, 0.75f * k), d = Side(Mathf.Lerp(28f - 60f * k, -82f - 8f * k, shut), side);
                    root.x += side * 0.1f * (1f - k);
                    float len = Mathf.Lerp(1.2f, 0.9f, k) * (0.5f + 0.5f * shut);
                    Splinter(rib, hot, root, root + d * len, 0.04f, live > 0f ? 1f : 0.35f + 0.4f * Hash(i, seed), GlassEdge, 0.36f, live);
                }
                if (rib != null) RazorLine(rib, null, shoulder, wrist + (wrist - shoulder) * 0.15f, 0.028f, 0.7f, 0f);
                if (before && caught) Cracks(rib, hot, shoulder + new Vector2(side * 0.16f, -0.45f), 0.5f, seed);
                return true;
            });
        }

        /// <summary>A star of cracks where he struck: six bright lines from one place, each with a bend in it.</summary>
        static void Cracks(Ribbon rib, Ribbon hot, Vector2 p, float reach, float seed)
        {
            for (int i = 0; i < 6; i++)
            {
                Vector2 d = KMath.Dir(i * 60f + 30f * Hash(i, seed)), knee = p + d * (reach * (0.35f + 0.25f * Hash(i * 3, seed)));
                RazorLine(rib, hot, p, knee, 0.017f, 0.1f, 0.7f);
                RazorLine(rib, hot, knee, knee + KMath.Rot(d, i % 2 == 0 ? 28f : -28f) * (reach * 0.4f), 0.011f, 0.1f, 0.7f);
            }
        }

        /// <summary>
        /// The shut wings strike: splinters fly ahead of them in a fan and the air is pushed before them. The great wings themselves come with the hit (<see cref="TsugumiWingsLand"/>).
        /// </summary>
        public void TsugumiWingBurst(Fighter f)
        {
            if (f == null || f.rig == null || f.move == null) return;
            TsugumiPlaces.Now(f);
            Vector2 c = TsugumiPlaces.Chest(f) + new Vector2(f.facing * 0.35f, -0.05f), d = new(f.facing, 0.08f);
            GlassStar("TsugumiWingBurst", c, d, 0.85f, 8, 12f / 60f, 52f, Order + 48, false);
            TsugumiShove(c + d * 0.25f, d, 1.15f, TsugumiPlaces.Floor(f));
            WineSmoke(TsugumiPlaces.Feet(f), -f.facing, 1f, 4);
        }

        /// <summary>Whoever struck the shut wings broke an empty shell: a copy of her in glass, its quills and a ring fly apart where she stood. She is above him already.</summary>
        public void TsugumiHusk(Fighter f)
        {
            if (f == null || f.rig == null) return;
            Vector2 c = TsugumiPlaces.Chest(f);
            float seed = Random.Range(0f, 50f), floor = TsugumiPlaces.Floor(f);
            TsugumiCopy(f, 0.5f, 0.95f, new Vector2(-f.facing * 0.6f, 0.2f));
            Fleeting("TsugumiHusk", MeshKit.Alpha, Order + 49, 12f / 60f, false, (rib, u) =>
            {
                BrokenHex(rib, rib, c, Mathf.Lerp(0.28f, 0.78f, KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.1f + u))), 6, 12f + 20f * u, 0.062f * (1f - u * u), 0.1f + 0.5f * u, 0.12f * u, seed);
            });
            GlassSpray("TsugumiHuskGlass", c, Vector2.up, 12, 170f, 1.8f, 4.2f, 0.12f, 0.9f, floor, false, 1.2f);
            GameFeel.Punch(0.08f);
        }

        // =========================================================================================== the second phase

        /// <summary>Return to Sender begins: each vial on her hat cracks (a star of cracks) and throws off three splinters.</summary>
        public void TsugumiVialCrack(Fighter f)
        {
            if (f == null || f.rig == null) return;
            TsugumiPlaces.Vials(f, out var front, out var back);
            TsugumiCrackOne(f, front);
            TsugumiCrackOne(f, back);
        }

        void TsugumiCrackOne(Fighter f, Vector2 c)
        {
            float rot = Random.Range(0f, 60f), seed = Random.Range(0f, 50f);
            Fleeting("TsugumiVialCrack", MeshKit.Alpha, Order + 63, 0.45f, false, (rib, u) =>
            {
                float grow = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.3f + u / 0.2f)), left = 1f - KMath.Apply(Ease.InQuad, u);
                for (int i = 0; i < 6; i++)
                {
                    Vector2 d = KMath.Dir(rot + i * 60f + 22f * Hash(i, seed));
                    RazorLine(rib, rib, c + d * (0.3f * u * u), c + d * (0.3f * grow * (0.5f + 0.5f * Hash(i * 3, seed))), 0.013f * left, 0.25f, 0.5f);
                }
                DiamondGlint(rib, rib, c, 0.24f * left * grow, rot, 0.8f);
            });
        }

        /// <summary>
        /// Return to Sender begins, on the frame her second phase is entered: both vials on her hat crack, a broken ring of six sides opens about her chest, no wider than she is, and smoke rolls from her feet. What follows is
        /// the move she enters it with, drawn by its cues.
        /// </summary>
        public void TsugumiPhaseBurst(Fighter f)
        {
            if (f == null || f.rig == null) return;
            Vector2 c = TsugumiPlaces.Chest(f);
            float seed = Random.Range(0f, 50f);
            Fleeting("TsugumiPhaseRing", MeshKit.Alpha, BehindBoth(f, 20), 0.34f, false, (rib, u) =>
            {
                float e = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.1f + u));
                BrokenHex(rib, rib, c, Mathf.Lerp(0.25f, 0.8f, e), 6, 30f + 16f * u, 0.065f * (1f - u * u), 0.08f + 0.5f * u, 0.1f * u, seed);
            });
            TsugumiVialCrack(f);
            WineSmoke(TsugumiPlaces.Feet(f), 0f, 1.1f, 6);
        }
    }
}
