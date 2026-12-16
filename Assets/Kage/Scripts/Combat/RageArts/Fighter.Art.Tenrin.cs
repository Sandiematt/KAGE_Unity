using UnityEngine;

namespace Kage
{
    public partial class Fighter
    {
        // The bound fighter's own clock is stopped. Its pose follows the cast's frame instead.
        TenrinArt _tenrinBind;

        sealed class TenrinArt : CinematicArt
        {
            public override string Id => Tenrin;
            const int Cast = 34, Lock = 124, Drop = 148, Slam = 160;
            // Each forward pass of the equipped Yari is a hit. The final, slower revolution ends in the slam.
            static readonly int[] Passes = { Cast, 54, 72, 88, 102, Lock, Slam };
            float side, fromX, plantX, focusX, aspect;
            int pulseFrame;
            Vector2 initial, wheelBody;
            float drop;
            readonly Pose caught = new();
            readonly Pose rising = new Pose().Hip(-0.04f, 0, 10).Chest(16).Neck(11).Head(16)
                .HandN(-0.55f, 0.98f).HandF(0.31f, 1.12f).Blade(-68)
                .FootN(-0.17f, 0.11f, -41).FootF(0.18f, 0.16f, -58);
            readonly Pose suspended = new Pose().Hip(0, 0, 7).Chest(12).Neck(15).Head(19)
                .HandN(-0.62f, 1.18f).HandF(0.42f, 1.22f).Blade(-58)
                .FootN(-0.09f, 0.07f, -52).FootF(0.24f, 0.19f, -62);
            readonly Pose falling = new Pose().Hip(0, -0.21f, 61).Chest(-5).Neck(-5).Head(8)
                .ArmN(55, 28).ArmF(96, 34).LegN(25, -38).LegF(37, -52).Blade(28);
            TenrinVfx wheel;

            static Pose Brace(float lean, float depth, float hand, float y, float angle) =>
                new Pose().Hip(-lean * 0.004f, depth - 0.10f, lean * 0.46f).Chest(lean).Head(-lean * 0.82f)
                    .Feet(0.65f, -0.62f).HandF(hand + 0.23f, y - 0.055f).Blade(angle).Grip().GripSpan(-0.33f, -0.65f).ShaftSlide(0.09f);

            // The whole weapon turns on B.Sword. Keep angles unwrapped until the last key so the
            // interpolated poses rotate in one direction, including at the +/-180 degree boundary.
            static MoveDef Spin()
            {
                const int draw = 5;
                var motion = new MoveDef(Tenrin, "Heavenly Wheel", Slam - Cast + draw)
                    .Key(draw, Brace(-21, -0.27f, 0.69f, 1.06f, 0), Ease.InCubic);
                for (int pass = 1; pass < Passes.Length; pass++)
                {
                    int start = Passes[pass - 1], duration = Passes[pass] - start;
                    for (int eighth = 1; eighth <= 8; eighth++)
                    {
                        int step = Mathf.RoundToInt(duration * eighth / 8f);
                        float phase = step / (float)duration;
                        float angle = -360f * (pass - 1 + phase);
                        int frame = start + step;
                        if (frame == Slam)
                        {
                            motion.Key(motion.total, Brace(-26, -0.33f, 0.71f, 0.89f, angle - 6), Ease.InQuad);
                            continue;
                        }

                        // Raise the wrists on both vertical passes so the point and the butt clear
                        // the ground. Slide the shaft through the grip as the arm extends forward.
                        Vector2 axis = KMath.Dir(angle);
                        float vertical = axis.y * axis.y;
                        float extend = Mathf.Max(0, axis.x);
                        float slide = -0.30f + 0.28f * extend * extend + 0.10f * axis.y;
                        float lean = -13 - 5 * axis.x + 3 * axis.y;
                        float depth = -0.28f + 0.018f * axis.y;
                        var pose = new Pose().Hip(-lean * 0.004f, depth, lean * 0.46f).Chest(lean).Head(-lean * 0.82f)
                            .Feet(0.65f, -0.62f).HandF(0.57f + 0.15f * axis.x - 0.035f * vertical, 1.08f + 0.21f * vertical + 0.035f * axis.y)
                            .Blade(angle).Grip().GripSpan(-0.135f - slide, -0.65f).ShaftSlide(slide);
                        motion.Key(frame - Cast + draw, pose, Ease.Linear);
                    }
                }
                return motion.Normalize();
            }

            public override void Init()
            {
                total = 218;
                closeIn = 28;
                cutIn = 30;
                if (k.moves is NichirinMoves m) Play(0, m.wheel, 0, 22, 23);
                Hold(23, Brace(5, -0.23f, 0.13f, 1.16f, 24), 6, Ease.InOutQuad);
                var spin = Spin();
                Play(Slam - spin.total, spin, 0, spin.total, spin.total);
                Hold(Slam + 1, Brace(-21, -0.29f, 0.66f, 0.94f, -4), 10);
                Hold(180, Brace(-12, -0.21f, 0.43f, 0.95f, 7), 15, Ease.InOutQuad);
                Hold(196, PoseLib.Stance(), 21, Ease.InOutQuad);
            }

            static float EaseAt(int f, int a, int b) => KMath.Smooth01(Mathf.InverseLerp(a, b, f));

            public override void Start()
            {
                side = SideOfTarget;
                fromX = k.Pos.x;
                initial = Live ? tgt.Pos : new Vector2(fromX + side * 3f, 0.02f);
                aspect = k.ctx.Camera != null && k.ctx.Camera.cam != null ? k.ctx.Camera.cam.aspect : 16f / 9f;
                // Even the narrower road camera sees 0.6 m past the wall. Leave
                // 2.4 m behind the target on stage for the rim and its fringe.
                float margin = Mathf.Min(3.9f, (k.StageMax - k.StageMin) * 0.5f);
                float mid = Mathf.Clamp(initial.x - side * 1.5f, k.StageMin + margin, k.StageMax - margin);
                plantX = mid - side * 1.5f;
                focusX = mid + side * 1.5f;
            }

            public override float CamSize(int f)
            {
                // Pull back before the last two passes. Lead the fall so the damped
                // camera catches the ground on contact and has space for the eruption.
                float lift = EaseAt(f, 51, 135);
                float fall = EaseAt(f, 148, 156);
                float size = 1.52f + 0.72f * EaseAt(f, 18, 52) + 0.82f * lift
                    + 0.075f * EaseAt(f, 124, 146) - 1.175f * fall + 0.52f * EaseAt(f, Slam, Slam + 14);
                float width = 2.64f + 1.14f * lift - 0.82f * fall;
                return Mathf.Max(size, width / Mathf.Max(0.5f, aspect));
            }

            public override float CamX(int f)
            {
                float aim = 1.54f + 0.64f * EaseAt(f, 64, 112) - 0.48f * EaseAt(f, 146, 162);
                return Mathf.Lerp(k.Pos.x + side * 0.45f, plantX + side * aim, EaseAt(f, 9, Cast));
            }

            public override float CamY(int f) => CamSize(f) * (0.77f + 0.07f * EaseAt(f, 52, 96) - 0.14f * EaseAt(f, 150, 156));

            public void PoseVictim(Pose output)
            {
                int f = k.RageArtFrame;
                if (f < 53) Pose.Blend(tgt.def, caught, rising, EaseAt(f, Cast, 53), output);
                else if (f < Drop) Pose.Blend(tgt.def, rising, suspended, EaseAt(f, 60, Lock) + 0.09f * Mathf.Sin(f * 0.23f), output);
                else Pose.Blend(tgt.def, suspended, falling, EaseAt(f, Drop, Slam), output);
            }

            void Release()
            {
                if (tgt != null && tgt._tenrinBind == this) tgt._tenrinBind = null;
            }

            public override void Stop()
            {
                Release();
                wheel?.Dispose();
            }

            public override void Tick(int f)
            {
                // The cast has its own tip-sampled trail. Leave the ordinary trail on the windup.
                trail = f is >= 5 and <= 23;
                if (f <= Cast)
                {
                    k.ArtPlace(Mathf.Lerp(fromX, plantX, EaseAt(f, 10, 32)), 0.02f, side);
                    if (Live && f >= 25)
                    {
                        float u = EaseAt(f, 25, Cast);
                        tgt.ArtPlace(Mathf.Lerp(initial.x, focusX - side * 0.24f, u), Mathf.Lerp(initial.y, 0.02f, u), -side);
                    }
                    if (f == 9) k.ArtSfx("art_swallow_charge", SfxKind.Crescent);
                    if (f == 28 && Vfx.I != null && k.ctx.SimulateVisuals) wheel = new TenrinVfx(Vfx.I.transform, k, plantX, side);
                    if (f < Cast) return;
                    if (Live)
                    {
                        caught.CopyFrom(tgt._display);
                        tgt.Stagger(16);
                        tgt._tenrinBind = this;
                    }
                    k.rig?.SwingGust(new Vector2(-side * 9f, 1.9f), 1.3f);
                    k.ArtSfx("art_earth_rise", SfxKind.Thud);
                }

                drop = Mathf.Pow(Mathf.InverseLerp(Drop, Slam, f), 2.6f);
                float height = 0.02f + 0.59f * EaseAt(f, Cast, 59) + 1.11f * EaseAt(f, 57, 95)
                    - 0.16f * EaseAt(f, 98, Lock) + 0.09f * EaseAt(f, 134, Drop);
                float x = focusX + side * (-0.24f + 0.86f * EaseAt(f, Cast, 95) - 0.62f * EaseAt(f, 99, Lock));
                float y = Mathf.Lerp(height, 0.10f, drop);
                if (f <= Slam && Live && tgt._tenrinBind == this)
                {
                    tgt.ArtPlace(x, y, -side);
                    tgt.Grounded = y <= 0.025f;
                }

                if (f < Slam && System.Array.IndexOf(Passes, f) >= 0)
                {
                    pulseFrame = f;
                    Blow(4, Vector2.zero, stun: 16, hitstop: f == Lock ? 4 : 2, shake: f == Lock ? 0.24f : 0.12f);
                    if (Live) tgt.rig?.SetFlash(Look.col, 0.045f, 12f);
                    if (f == Lock)
                    {
                        k.rig?.SwingGust(new Vector2(-side * 7f, 2.2f), 0.38f);
                        k.ArtSfx("art_legendary_prism", SfxKind.Crescent);
                        k.ArtSynthOnly("art_cutin_freeze", SfxKind.Gong);
                        GameFeel.Punch(0.06f);
                    }
                    else k.ArtSfx("art_water_coil_hit", SfxKind.SwordWhoosh);
                }
                if (f == Drop) k.ArtSfx("art_silent_draw", SfxKind.Whoosh);
                if (f == Slam)
                {
                    Release();
                    Blow(16, new Vector2(1.15f, -9f), stun: 40, knockdown: true, heavy: true, hitstop: 0, keepMotion: true);
                    Finish(new Vector2(focusX, 0.1f), hitstop: 8, slow: 0.33f, slowSeconds: 0.4f, shake: 0.92f, punch: 0.145f, rings: false);
                    if (k.ctx.SimulateVisuals) GameFeel.Kick(new Vector2(0.18f * side, -1), 0.135f);
                    k.rig?.SwingGust(new Vector2(-side * 11f, 4f), 0.46f);
                    k.ArtSfx("art_earth_smash", SfxKind.Thud);
                }
                if (f == Slam + 8) k.ArtSfx("art_earth_wave", SfxKind.Thud);
                wheelBody = new Vector2((x - plantX) * side, y + 0.87f);
            }

            // Called once the rig has applied the interpolated pose, including the grip slide.
            public void DrawWheel(float alpha)
            {
                if (wheel == null) return;
                int f = k.RageArtFrame;
                if (f < Cast)
                {
                    wheel.Charge(EaseAt(f, 27, Cast));
                    return;
                }
                float pulse = 1 - EaseAt(f, pulseFrame, pulseFrame + 7);
                float age = f < Slam ? f - Slam : f - Slam + alpha;
                wheel.Draw(f + alpha, wheelBody, drop, Live, age, pulse);
            }
        }
    }
}
