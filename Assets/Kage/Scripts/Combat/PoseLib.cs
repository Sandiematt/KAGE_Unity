using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Base stances and reactions. Root space, facing right, units (Kage ≈ 1.9 tall).
    /// Ankles rest at y = 0.13 (boot height). Blade angles: 0 forward, 90 up, ±180 back.
    /// </summary>
    public static class PoseLib
    {
        /// <summary>The reference pose itself: Kage standing, katana low, exactly as drawn.</summary>
        public static Pose Ref() => new Pose();

        // Two-handed stances (SAN-113, docs/reference/two_handed_sword_stances.png). Only the arms and the
        // blade are new: hips, chest, head and feet stay as they were, so the hurt circles don't move.

        /// <summary>Chūdan-no-kamae: both hands on the grip at the waist, the blade forward and up at the opponent.</summary>
        public static Pose Stance() => new Pose().Hip(0f, -0.08f, -4f).Chest(-8f).Head(5f)
            .Feet(0.24f, -0.26f).HandF(ChudanX, ChudanY, 0f).Blade(ChudanBlade).Grip();

        public const float ChudanX = 0.27f, ChudanY = 0.97f, ChudanBlade = 34f;

        /// <summary>Gedan-no-kamae: crouched, both hands low, the point lowered towards the opponent's knees.</summary>
        public static Pose Crouch() => new Pose().Hip(-0.02f, -0.3f, 0f).Chest(-20f).Head(14f)
            .FootN(0.24f, 0.13f).FootF(-0.26f, 0.16f, -25f).HandF(0.27f, 0.74f).Blade(-18f).Grip();

        /// <summary>
        /// High guard: both hands raised in front of the chest, the blade upright across the line of attack and leaning a little back
        /// (SAN-118: like uke-nagashi, a blow slides off it backwards instead of being stopped dead).
        /// </summary>
        public static Pose Block() => new Pose().Hip(-0.03f, -0.1f, -2f).Chest(-2f).Head(-6f)
            .Feet(0.2f, -0.28f).HandF(0.24f, 1.26f, 0f).Blade(97f).Grip();

        /// <summary>Low guard (Gedan): crouched, both hands low in front, the blade lowered straight across the legs.</summary>
        public static Pose CrouchBlock() => new Pose().Hip(-0.02f, -0.3f, 0f).Chest(-16f).Head(8f)
            .FootN(0.24f, 0.13f).FootF(-0.26f, 0.16f, -25f).HandF(0.26f, 0.84f).Blade(-62f).Grip();

        // ---------------------------------------------------------------- reference stances (start / finish of swings)
        /// <summary>Jōdan-no-kamae: hands above the forehead, the blade raised up and back. Overhead cuts start here.</summary>
        public static Pose Jodan(Pose p) => p.HandF(0.06f, 1.62f, 0f).Blade(118f).Grip();
        /// <summary>Waki-gamae: hands at the rear hip, the blade low and pointing back. Sweeps and draws start here.</summary>
        public static Pose Waki(Pose p) => p.HandF(0.02f, 0.86f, 0f).Blade(-160f).Grip();
        /// <summary>
        /// Kasumi-no-kamae: the hands at the forehead beside the head, the blade level over the eyes and pointing at the opponent's
        /// face, the edge turned up (SAN-118: head height, as the reference). Mirror Guard holds it; the Kage Counter thrusts out of it.
        /// </summary>
        public static Pose Kasumi(Pose p) => p.HandF(KasumiX, KasumiY, 0f).Blade(-8f).Grip().EdgeUp();

        public const float KasumiX = 0.14f, KasumiY = 1.53f;

        /// <summary>Hassō-no-kamae: the hilt by the shoulder, the blade almost upright and tilted back. Kesa-giri starts here (SAN-118).</summary>
        public static Pose Hasso(Pose p) => p.HandF(-0.04f, 1.36f, 0f).Blade(106f).Grip();

        /// <summary>The unarmed guard (sword broken): both fists up.</summary>
        public static Pose FistGuard(Pose p) => p.HandN(0.26f, 1.3f, 10f).HandF(0.16f, 1.18f, 10f);

        public static Pose JumpRise() => new Pose().Hip(0f, 0f, 0f).Chest(-4f).Head(4f)
            .FootN(0.18f, 0.36f, -20f).FootF(-0.14f, 0.3f, -30f).HandN(0.18f, 1.18f).HandF(0.08f, 0.94f).Blade(-140f);

        public static Pose JumpTuck() => new Pose().Hip(0f, 0f, 0f).Chest(-38f).Neck(-10f).Head(-10f)
            .LegN(110f, -140f).LegF(105f, -135f).HandN(0.22f, 0.82f).HandF(0.18f, 0.72f).Blade(-170f);

        public static Pose JumpFall() => new Pose().Hip(0f, 0f, 0f).Chest(-6f).Head(6f)
            .FootN(0.15f, 0.08f, -10f).FootF(-0.15f, 0.1f, -20f).HandN(0.25f, 1.25f).HandF(0.3f, 1.0f).Blade(-60f);

        public static Pose Land() => new Pose().Hip(0f, -0.2f, 0f).Chest(-14f).Head(10f)
            .Feet(0.22f, -0.24f).HandN(0.22f, 1.0f).HandF(0.26f, 0.75f).Blade(-30f);

        /// <summary>Guard broken (SAN-86): knocked upright and open, the blade thrown up and back, the near arm flung wide.</summary>
        public static Pose GuardBroken() => new Pose().Hip(-0.02f, -0.08f, 4f).Chest(8f).Neck(6f).Head(12f)
            .Feet(0.26f, -0.3f).HandN(-0.16f, 1.22f, 70f).HandF(0.02f, 1.42f).Blade(140f);

        public static Pose HurtHigh() => new Pose().Hip(-0.05f, -0.08f, 6f).Chest(16f).Neck(8f).Head(22f)
            .Feet(0.22f, -0.28f).HandN(0.0f, 1.0f, 40f).HandF(-0.02f, 0.82f).Blade(-120f);

        public static Pose HurtBody() => new Pose().Hip(-0.03f, -0.14f, -6f).Chest(-34f).Neck(-6f).Head(-6f)
            .Feet(0.2f, -0.28f).HandN(0.14f, 0.88f, 30f).HandF(0.06f, 0.74f).Blade(-100f);

        public static Pose HurtLow() => new Pose().Hip(-0.02f, -0.22f, -2f).Chest(-14f).Head(12f)
            .FootN(0.28f, 0.16f, 30f).FootF(-0.24f, 0.13f).HandN(0.12f, 1.0f).HandF(0.1f, 0.8f).Blade(-60f);

        // The first jolt takes a few frames regardless of hit length. Time the slower transfer
        // of weight and return to guard against the actual stun left after resistance and combos.
        internal static void Stagger(RigDef def, Pose hurt, Pose guard, float age, float left, Pose into)
        {
            float u = Mathf.Clamp01(age / Mathf.Max(1f, age + left));
            float brace = KMath.Smooth01((u - .55f) / .45f);
            Pose.Blend(def, hurt, guard, brace, into);
            float snap = Mathf.Sin(age * .78f) * Mathf.Exp(-age * .25f) * (1f - brace);
            float sway = Mathf.Sin(u * Mathf.PI * 3f) * (1f - u);
            float bend = Mathf.Sign(hurt.a[(int)B.Chest]);
            into.hip.x -= .032f * snap + .024f * sway;
            into.hip.y -= .016f * Mathf.Abs(sway) + .025f * brace;
            into.a[(int)B.Chest] += bend * (11f * snap + 4f * sway) - 4f * brace;
            into.a[(int)B.Head] += bend * (14f * snap - 5f * sway);
            // Let the blade hang clear of the floor as the torso folds over it.
            into.target[(int)Limb.ArmF] += new Vector2(-.06f * snap, .03f * sway + Mathf.Lerp(.12f, .06f, brace));
            into.target[(int)Limb.ArmN] += new Vector2(-.04f * snap, -.04f * sway + .06f * brace);
            into.swAbs -= 12f * snap + 6f * sway;
            into.MarkDirty();
        }

        // Applied after the contact solver. Zero at contact, then yield and rebound into guard.
        internal static void BlockRecoil(Pose p, float age, float left, float weight)
        {
            float spring = weight * Mathf.Sin(age * .7f) * Mathf.Exp(-age * .34f) * KMath.Smooth01(left / 3f);
            p.hip.x -= .025f * spring;
            p.a[(int)B.Chest] += 7f * spring;
            p.a[(int)B.Head] -= 3f * spring;
            p.target[(int)Limb.ArmF].x -= .075f * spring;
            p.target[(int)Limb.ArmN].x -= .075f * spring;
            p.MarkDirty();
        }

        // Falls (docs/combat-flow.md): the shapes the physical fall's muscles pull towards. A body knocked down is never a plank or a
        // jack-knife: the spine keeps a soft curve, the knees and elbows stay a little bent, and every joint stays inside its human range.

        /// <summary>
        /// Knocked backwards, turning onto the back: the chin tucked and the back gently rounded (the head kept off the floor), the hips and
        /// knees softly bent, the arms thrown forward to slap the ground.
        /// </summary>
        public static Pose Tumble() => new Pose().Hip(0f, 0f, 35f).Chest(-10f).Neck(-8f).Head(-10f)
            .LegN(40f, -46f).LegF(20f, -30f).ArmN(112f, 36f).ArmF(78f, 30f);

        /// <summary>
        /// Knocked forwards, turning onto the front: the back slightly arched and the head up (the face kept off the floor), the hips open
        /// and the knees bent so the shins trail, both arms reaching down ahead to break the fall. Never a fold at the hips.
        /// </summary>
        public static Pose TumbleFront() => new Pose().Hip(0f, 0f, -35f).Chest(8f).Neck(4f).Head(14f)
            .LegN(-6f, -28f).LegF(-18f, -46f).ArmN(100f, 24f).ArmF(70f, 30f);

        /// <summary>On the back: flat but not stiff, the knees a little bent, the arms loose along the body, the head resting.</summary>
        public static Pose Lie() => new Pose().Hip(0.25f, -0.54f, 90f).Chest(-3f).Neck(-4f).Head(-6f)
            .ArmN(14f, 22f).ArmF(-8f, 16f).LegN(0f, -14f).LegF(16f, -10f);

        /// <summary>On the front: the head turned up off the floor, the hands drawn in by the shoulders (forearms flat), the knees soft.</summary>
        public static Pose LieFront() => new Pose().Hip(-0.2f, -0.56f, -90f).Chest(4f).Neck(2f).Head(16f)
            .ArmN(41f, 135f).ArmF(38f, 128f).LegN(-4f, -10f).LegF(14f, -14f);

        public static Pose Thrown(float spin) => new Pose().Hip(0f, 0f, spin).Chest(18f).Head(16f)
            .LegN(50f, -60f).LegF(30f, -40f).ArmN(140f, 40f).ArmF(110f, 30f);

        public static Pose Victory() => new Pose().Head(-6f).Neck(-4f);

        // ---------------------------------------------------------------- air
        /// <summary>Top of the jump: knees drawn up, guard held.</summary>
        public static Pose JumpApex() => new Pose().Hip(0f, 0.02f, 0f).Chest(-10f).Head(8f)
            .FootN(0.22f, 0.45f, -25f).FootF(-0.06f, 0.38f, -40f).HandN(0.24f, 1.22f, 10f).HandF(0.12f, 0.98f).Blade(-120f);

        /// <summary>Second-jump kick-off: a tight tuck (no rotation).</summary>
        public static Pose AirTuck() => new Pose().Hip(0f, 0.04f, 0f).Chest(-24f).Neck(-6f).Head(6f)
            .FootN(0.18f, 0.56f, -35f).FootF(0.0f, 0.5f, -45f).HandN(0.26f, 1.0f, 10f).HandF(0.18f, 0.86f).Blade(-150f);

        /// <summary>Descending: legs open towards the ground, arms rise for balance.</summary>
        public static Pose FallOpen() => new Pose().Hip(0f, 0.02f, 3f).Chest(2f).Head(-4f)
            .FootN(0.18f, 0.12f, 10f).FootF(-0.16f, 0.2f, -30f).HandN(0.36f, 1.32f, 35f).HandF(-0.04f, 1.18f).Blade(-150f);

        /// <summary>Long, fast drop: arms high and wide, back arched, rear leg trailing.</summary>
        public static Pose FallLong() => new Pose().Hip(0f, 0.03f, 6f).Chest(8f).Head(-10f)
            .FootN(0.2f, 0.1f, 15f).FootF(-0.2f, 0.24f, -35f).HandN(0.4f, 1.48f, 60f).HandF(-0.28f, 1.4f).Blade(-195f);

        /// <summary>Last few frames before touchdown: knees soften, feet reach for the floor.</summary>
        public static Pose PreLand() => new Pose().Hip(0f, -0.04f, 0f).Chest(-10f).Head(8f)
            .FootN(0.24f, 0.2f, 12f).FootF(-0.22f, 0.22f, -8f).HandN(0.26f, 1.12f, 15f).HandF(0.2f, 0.86f).Blade(-45f);

        /// <summary>Hard landing: deep knee bend absorbing a long fall.</summary>
        public static Pose LandDeep() => new Pose().Hip(0.02f, -0.32f, 0f).Chest(-24f).Head(18f)
            .Feet(0.25f, -0.27f).HandN(0.3f, 0.86f).HandF(0.3f, 0.6f).Blade(-25f);

        // ---------------------------------------------------------------- dash / skid
        public static Pose DashFwd() => new Pose().Hip(0.06f, -0.2f, -14f).Chest(-24f).Head(26f)
            .FootN(0.4f, 0.15f, -8f).FootF(-0.42f, 0.24f, -40f).HandN(0.3f, 0.98f, 10f).HandF(-0.14f, 0.92f).Blade(-170f);

        public static Pose DashBack() => new Pose().Hip(-0.06f, -0.14f, 8f).Chest(4f).Head(-2f)
            .FootN(0.36f, 0.2f, 25f).FootF(-0.34f, 0.13f, -5f).HandN(0.22f, 1.22f, 30f).HandF(0.16f, 0.98f).Blade(-70f);

        public static Pose AirDash() => new Pose().Hip(0f, 0.05f, -18f).Chest(-20f).Head(28f)
            .FootN(0.12f, 0.38f, -30f).FootF(-0.32f, 0.3f, -50f).HandN(0.32f, 1.12f, 10f).HandF(-0.22f, 1.0f).Blade(-172f);

        /// <summary>Braking out of a run: lead foot planted ahead, body leaning back.</summary>
        public static Pose Skid() => new Pose().Hip(-0.04f, -0.2f, 8f).Chest(8f).Head(-2f)
            .FootN(0.4f, 0.13f, 22f).FootF(-0.18f, 0.13f, -6f).HandN(0.3f, 1.08f, 20f).HandF(0.0f, 0.86f).Blade(-60f);

        internal static void Dash(Pose dash, float u, float dir, bool air, Pose into)
        {
            into.CopyFrom(dash);
            float load = 1f - KMath.Smooth01((u - .1f) / .3f);
            float brake = KMath.Smooth01((u - .57f) / .36f);
            float reach = 1f - load - brake;
            into.hip.x += dir * (.035f * reach - .035f * brake);
            into.hip.y += .025f * reach - .065f * load - .04f * brake;
            into.HipRot(dir * (-5f * load - (air ? 20f : 14f) * reach + 3f * brake))
                .Chest(dir * (-13f * load - (dir > 0f ? 23f : 6f) * reach + 4f * brake))
                .Head(dir * (12f * load + (dir > 0f ? 26f : 7f) * reach - 4f * brake));
            int front = (int)Limb.LegN, rear = (int)Limb.LegF;
            into.target[front].x += .045f * reach - .12f * load;
            into.target[rear].x -= .055f * reach - .12f * load;
            into.target[(int)Limb.ArmF].x -= dir * (.07f * reach - .1f * brake);
            into.target[(int)Limb.ArmN].y += .09f * brake - .06f * load;
            into.swAbs += dir * (12f * brake - 6f * reach);
            if (air)
            {
                into.target[front].y += .12f * load - .13f * brake;
                into.target[rear].y += .08f * load + .09f * brake;
            }
            else
            {
                // Finish on the foot in the direction of travel, heel down.
                int plant = dir > 0f ? front : rear;
                into.target[plant].y = Mathf.Lerp(into.target[plant].y, .13f, brake);
                into.footAbs[dir > 0f ? 0 : 1] *= 1f - brake;
            }
            into.MarkDirty();
        }

        internal static void SkidCarry(Pose stance, Pose skid)
        {
            Plant(stance, skid);
            stance.Chest(skid.a[(int)B.Chest]).Head(skid.a[(int)B.Head]);
            stance.target[(int)Limb.ArmF].y -= .045f;
            stance.target[(int)Limb.ArmN].y -= .045f;
            stance.MarkDirty();
        }

        internal static void SkidLean(Pose into, float speedFraction)
        {
            float lean = KMath.Smooth01(speedFraction);
            into.HipRot(11f * lean).Chest(12f * lean).Head(-4f * lean);
            into.hip.x *= lean;
            into.MarkDirty();
        }

        // ---------------------------------------------------------------- locomotion
        // Feet are planted: while a foot is on the ground it moves backwards in root space at exactly
        // the body's ground speed, so the cycle never slides. Phase is in cycles and advances by
        // distance travelled (GaitRate), never by time.
        public const float WalkDuty = 0.58f, WalkStride = 0.38f, RunDuty = 0.34f, RunStride = 0.6f;

        /// <summary>Gait cycles per second for a ground speed (m/s) and walk(0)..run(1) blend.</summary>
        public static float GaitRate(float speed, float run) =>
            speed * Mathf.Lerp(WalkDuty, RunDuty, run) / Mathf.Lerp(WalkStride, RunStride, run);

        /// <summary>Foot entering stance in (before, after], both phases wrapped to [0,1). Backpedalling also advances phase.</summary>
        public static B? GaitPlant(float before, float after)
        {
            if (after < before) return B.FootN;
            if (before < .5f && after >= .5f) return B.FootF;
            return null;
        }

        /// <summary>One foot of a planted gait. p = foot phase (cycles), dir = +1 moving forward / -1 back.</summary>
        static void GaitFoot(float p, float dir, float centre, float stride, float duty, float lift, bool run,
            out float x, out float y, out float ang)
        {
            p -= Mathf.Floor(p);
            if (p < duty)
            {
                float s = p / duty;
                x = centre + dir * stride * (0.5f - s);
                y = 0.13f;
                ang = run ? Mathf.Lerp(6f, -16f, s) : 0f;      // heel-to-toe roll while running
            }
            else
            {
                float s = (p - duty) / (1f - duty);
                float e = KMath.Smooth01(s);
                x = centre + dir * stride * (-0.5f + e);
                // the run lifts the heel early (kick back), the walk shuffles low and even
                float arc = run ? Mathf.Sin(Mathf.PI * Mathf.Pow(s, 0.7f)) : Mathf.Sin(Mathf.PI * s);
                y = 0.13f + lift * arc;
                ang = run ? Mathf.Lerp(-50f, 8f, e) : -arc * lift * 120f;
            }
        }

        /// <summary>Fighting-stance shuffle walk (feet never cross). phase in cycles.</summary>
        public static Pose WalkCycle(float phase, float dir, Pose into)
        {
            GaitFoot(phase, dir, 0.24f, WalkStride, WalkDuty, 0.055f, false, out float nx, out float ny, out float na);
            GaitFoot(phase + 0.5f, dir, -0.26f, WalkStride, WalkDuty, 0.055f, false, out float fx, out float fy, out float fa);
            float w = phase * Mathf.PI * 2f;
            float s = Mathf.Sin(w), bob = Mathf.Cos(w * 2f);
            into.Hip(0.01f * dir, -0.09f + bob * 0.012f, -4f - 2f * dir).Chest(-9f - 2f * dir + s * 1.2f).Head(5f - s * 0.8f)
                .FootN(nx, ny, na).FootF(fx, fy, fa)
                .HandF(ChudanX - s * 0.015f, ChudanY - bob * 0.008f).Blade(ChudanBlade + s * 3f).Grip();
            into.MarkDirty();
            return into;
        }

        /// <summary>
        /// Forward sprint: torso low and forward, the katana carried in both hands in a low chūdan, the point forward and a little
        /// up (SAN-118: a drawn sword is never trailed in one hand; the JS armed run keeps the stance arms). The hands ride the
        /// stride with the shoulders. phase in cycles.
        /// </summary>
        public static Pose RunCycle(float phase, Pose into)
        {
            GaitFoot(phase, 1f, 0.04f, RunStride, RunDuty, 0.24f, true, out float nx, out float ny, out float na);
            GaitFoot(phase + 0.5f, 1f, 0.0f, RunStride, RunDuty, 0.24f, true, out float fx, out float fy, out float fa);
            // body drops on each mid-stance (twice per cycle) and rises through the flight phase
            float bob = Mathf.Cos((phase - RunDuty * 0.5f) * Mathf.PI * 4f);
            float sway = Mathf.Sin((phase - RunDuty) * Mathf.PI * 2f + Mathf.PI * 0.5f);   // the shoulders turn against the near leg
            into.Hip(0.04f, -0.12f - bob * 0.045f, -9f).Chest(-17f + bob * 2f).Neck(4f).Head(16f - bob * 1.5f)
                .FootN(nx, ny, na).FootF(fx, fy, fa)
                .HandF(RunCarryX + sway * 0.02f, RunCarryY - bob * 0.02f).Blade(RunCarryBlade + sway * 3f).Grip();
            into.MarkDirty();
            return into;
        }

        /// <summary>The run's two-handed carry: the lead wrist low in front of the belly, the blade forward and a little up.</summary>
        public const float RunCarryX = 0.26f, RunCarryY = 0.88f, RunCarryBlade = 16f;

        static void Plant(Pose stance, Pose gait)
        {
            stance.hip = gait.hip;
            stance.HipRot(gait.a[(int)B.Hips]);
            stance.FootN(gait.target[(int)Limb.LegN].x, gait.target[(int)Limb.LegN].y, gait.footAbs[0]);
            stance.FootF(gait.target[(int)Limb.LegF].x, gait.target[(int)Limb.LegF].y, gait.footAbs[1]);
        }

        // Start with the weapon's own guard. Transfer just the gait's planted lower body,
        // lean and rhythmic movement, damping the load at the wrists for a heavy weapon.
        internal static void Carry(Pose stance, Pose gait, float run, bool heavy)
        {
            float weight = heavy ? .55f : 1f;
            Vector2 bob = gait.target[(int)Limb.ArmF] -
                new Vector2(Mathf.Lerp(ChudanX, RunCarryX, run), Mathf.Lerp(ChudanY, RunCarryY, run));
            float swing = gait.swAbs - Mathf.Lerp(ChudanBlade, RunCarryBlade, run);
            Plant(stance, gait);
            stance.a[(int)B.Chest] += gait.a[(int)B.Chest] + 8f;
            stance.a[(int)B.Neck] += gait.a[(int)B.Neck];
            stance.a[(int)B.Head] += gait.a[(int)B.Head] - 5f;
            stance.target[(int)Limb.ArmF] += bob * weight;
            stance.target[(int)Limb.ArmN] += bob * weight;
            stance.swAbs += swing * weight;
            if (stance.dual) stance.swNAbs += swing * weight;
            stance.MarkDirty();
        }

        /// <summary>Procedural shuffle-walk built on the stance; phase in radians, dir = +1 forward / -1 back.</summary>
        public static Pose Walk(float phase, float dir, Pose into)
        {
            float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
            float liftN = Mathf.Max(0f, c * dir) * 0.06f;
            float liftF = Mathf.Max(0f, -c * dir) * 0.06f;
            into.Hip(0.01f * dir, -0.085f + Mathf.Abs(s) * 0.012f, -4f - 2f * dir).Chest(-9f - 2f * dir).Head(5f)
                .FootN(0.24f + s * 0.07f, 0.13f + liftN, liftN * -120f)
                .FootF(-0.26f - s * 0.07f, 0.13f + liftF, liftF * -150f)
                .HandN(0.2f + s * 0.015f, 1.12f + c * 0.01f, 10f).HandF(0.24f - s * 0.01f, 0.88f).Blade(-32f + s * 4f);
            into.MarkDirty();
            return into;
        }
    }
}
