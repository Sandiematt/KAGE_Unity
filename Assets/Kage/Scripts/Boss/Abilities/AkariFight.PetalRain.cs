using UnityEngine;

namespace Kage
{
    public static partial class AkariFight
    {
        // The fan strokes, floor warnings and successive cuts all run on the same 60 Hz move clock.
        public const int RequiemEnd = 660;
        internal const int RainBloom = 180, RainCross = 306, RainCrescent = 448, RainSever = 488, RainOpening = 548;
        internal const int RainInterval = 6;
        internal enum RainCut { Falling, Rising, Spears, Cross, Lightning, Cyclone, Volley, Crescent, Sever }

        internal readonly struct RainBeat
        {
            public readonly int frame;
            public readonly HazardDef strike;
            public readonly RainCut cut;
            public readonly float rise, fall;
            public int Lock => frame - strike.telegraphFrames;

            public RainBeat(int contact, int lead, float width, int hits, RainCut cut, float rise, float fall)
            {
                frame = contact;
                this.cut = cut;
                this.rise = rise;
                this.fall = fall;
                bool finish = cut == RainCut.Sever;
                bool heavy = cut is RainCut.Cross or RainCut.Crescent or RainCut.Sever;
                strike = Blast(RequiemId + (finish ? ".sever" : ".petal"), width, finish ? 2.9f : 2.05f,
                    Dmg(finish ? 14 : 1), HitLevel.Mid, finish ? new Vector2(1.4f, 0f) : Vector2.zero,
                    finish ? 54 : 9, false);
                // Divide the flurry across one fixed box. Leaving its mark evades every subsequent
                // cut. Only the last blow freezes the world, so each rake lands at full speed.
                strike.onHit = RainHit;
                if (!finish)
                {
                    strike.tickFrames = RainInterval;
                    strike.strikeFrames = (hits - 1) * RainInterval + 3;
                    // The shared guard rules increase posture on every consecutive cut.
                    strike.hit.postureMul = .36f;
                }
                strike.telegraphFrames = lead;
                strike.hit.heavy = finish;
                strike.hit.shake = finish ? .32f : heavy ? .075f : .038f;
                strike.hit.hitstop = finish ? 7 : 0;
            }
        }

        static void RainHit(Hazard h, IHittable target, HitResult result)
        {
            if (result != HitResult.Hit || target is not Fighter f || f.state != FState.Hitstun) return;
            var d = AkariDirector.Of(h.Owner);
            d.RainVictim = f;
            d.RainContact = h.Owner.moveFrame;
        }

        // Alternate the shoulders and ribs on actual hits. Guarding or evading the finisher
        // must never drop a fighter to one knee just because an earlier slash connected.
        internal static int RainFlinch(Fighter f)
        {
            var owner = f.opponent;
            if (owner == null || !owner.CastingPetalRain) return 0;
            var d = AkariDirector.Peek(owner);
            if (d?.RainVictim != f || d.RainContact >= RainSever || owner.moveFrame - d.RainContact >= 9) return 0;
            return (d.RainContact / RainInterval) % 2 == 0 ? 1 : -1;
        }

        // Only the idle katana stance changes. Guard, movement and attacks always take priority.
        internal static void RainStance(Pose p, int frame)
        {
            float lower = KMath.Smooth01(frame / 24f) * KMath.Smooth01((438f - frame) / 27f);
            float raise = KMath.Smooth01((frame - 425f) / 12f) * KMath.Smooth01((477f - frame) / 15f);
            p.Hip(0, -.08f + .058f * lower, -4f + 4f * lower).Chest(-8f + 7f * lower)
                .HandF(PoseLib.ChudanX - .1f * lower + .09f * raise, PoseLib.ChudanY - .2f * lower + .15f * raise)
                .Blade(PoseLib.ChudanBlade - 58f * lower + 48f * raise);
        }

        // Kage can stand up by acting. The held pose never disables physics or input.
        static readonly Pose Knee = new Pose().Hip(.04f, -.48f, -6f).Chest(-22f).Neck(6).Head(-8f)
            .FootN(.38f, .13f).FootF(-.32f, .15f, -54f).HandF(.31f, .56f).Blade(-32).HandN(.29f, .54f);

        internal static bool RainRecovery(Fighter f, Pose pose)
        {
            var owner = f.opponent;
            if (owner == null || !owner.IsAttacking || owner.move != Requiem || owner.moveFrame < RainSever + 38) return false;
            var d = AkariDirector.Peek(owner);
            if (d?.RainVictim != f || d.RainContact < RainSever) return false;
            pose.CopyFrom(Knee);
            return true;
        }

        internal static readonly RainBeat[] RainBeats =
        {
            // First contact, warning, width, number of hits, gesture, takeoff and exit heights.
            new(74, 28, 1.28f, 2, RainCut.Falling, 1.32f, 0.12f), new(107, 24, 1.28f, 2, RainCut.Rising, 0.08f, 1.16f),
            new(142, 25, 1.36f, 2, RainCut.Spears, 1.48f, 0.14f), new(RainBloom, 26, 1.58f, 2, RainCut.Cross, 0.45f, 0.8f),
            new(218, 24, 1.24f, 1, RainCut.Spears, 1.43f, 0.08f), new(246, 21, 1.24f, 1, RainCut.Spears, 0.06f, 1.26f),
            new(274, 21, 1.24f, 1, RainCut.Spears, 1.42f, 0.1f), new(RainCross, 22, 1.58f, 2, RainCut.Cross, 0.14f, 0.36f),
            new(344, 26, 1.38f, 3, RainCut.Lightning, 1.51f, 0.14f), new(370, 20, 1.38f, 3, RainCut.Cyclone, 0.14f, 1.12f),
            new(394, 18, 1.38f, 2, RainCut.Volley, 0.86f, 0.22f), new(417, 18, 1.38f, 2, RainCut.Volley, 0.1f, 1.3f),
            new(RainCrescent, 22, 1.72f, 5, RainCut.Crescent, 1.44f, 0.09f), new(RainSever, 30, 1.96f, 1, RainCut.Sever, 1.54f, 0f)
        };

        // The second fan comes out of the sleeve for the paired cuts and the alternating rain.
        internal static float RearFanSpread(int frame)
        {
            float Open(int start, int end) => Mathf.InverseLerp(start, start + 10, frame) * Mathf.InverseLerp(end, end - 12, frame);
            return Mathf.Max(Mathf.Max(Open(149, 198), Open(202, 321)), Open(348, 528));
        }

        static Pose HoverPose(float tilt) =>
            T().Hip(-.015f - tilt * .005f, -.025f, -2f - tilt * .35f).Chest(3f + tilt * 1.38f).Head(-3f - .73f * tilt)
               .FootN(.11f + tilt * .006f, .18f, -26f + tilt).FootF(-.12f - tilt * .007f, .27f, -34f - tilt);

        static Pose FloatFan(float x, float y, float angle, float tilt = 0f, float flare = 0f) =>
            HoverPose(tilt).Fans2(x, y, angle, -.21f - .22f * flare, .82f + .3f * flare, -115f - 36f * flare);

        static void BuildPetalRain()
        {
            var m = new MoveDef(RequiemId, "Thousand Petal Requiem", RequiemEnd)
                .Step(0, RequiemBegin).Invuln(0, RainOpening - 1).Hang(0, RainSever + 17).NoPush(0, RainSever + 9)
                .Key(10, FloatFan(.4f, .94f, -36f), Ease.OutQuad)
                .Key(23, FloatFan(.45f, 1.01f, -28f, 3f))
                .Key(35, FloatFan(.28f, 1.23f, 35f, 6f), Ease.InOutQuad)
                .Key(49, FloatFan(.42f, 1.67f, 88f, 4f, 1f), Ease.InOutQuad)
                .Key(57, FloatFan(.19f, 1.64f, 119f, 9f, .65f))
                .Key(66, FloatFan(.26f, 1.57f, 105f, 9f, .9f))
                .Key(74, FloatFan(.7f, .91f, -41f, -16f, 1f), Ease.InExpo)
                .Key(78, FloatFan(.47f, .76f, -65f, -6f))
                .Key(90, FloatFan(.12f, .83f, -107f, 7f), Ease.InOutQuad)
                .Key(101, FloatFan(.22f, .77f, -88f, 8f))
                .Key(107, FloatFan(.65f, 1.52f, 49f, -14f, .9f), Ease.InExpo)
                .Key(111, FloatFan(.36f, 1.67f, 99f, 6f))
                .Key(129, FloatFan(.23f, 1.61f, 122f, 9f, .5f), Ease.InOutQuad)
                .Key(142, FloatFan(.66f, .91f, -34f, -11f, 1f), Ease.InExpo)
                .Key(154, CrossedHigh(HoverPose(6f)), Ease.InOutQuad)
                .Key(164, Crossed(HoverPose(10f)))
                .Key(180, Spread(HoverPose(-15f), .36f), Ease.InExpo)
                .Key(187, Spread(HoverPose(-4f), .18f))
                .Key(209, FloatFan(.47f, 1.57f, 83f, 7f, .5f), Ease.InOutQuad)
                .Key(218, FloatFan(.65f, .86f, -46f, -11f).HandF(.12f, 1.6f).Blade(114f), Ease.InExpo)
                .Key(237, FloatFan(.27f, 1.03f, -57f, 6f).HandF(.19f, 1.67f).Blade(91f))
                .Key(246, FloatFan(.12f, 1.53f, 125f, -10f).HandF(.66f, .84f).Blade(-42f), Ease.InExpo)
                .Key(266, FloatFan(.31f, 1.65f, 95f, 7f).HandF(.43f, .8f).Blade(-60f))
                .Key(274, FloatFan(.68f, .86f, -41f, -12f, .85f), Ease.InExpo)
                .Key(285, Spread(HoverPose(8f), -.27f), Ease.InOutQuad)
                .Key(291, CrossedHigh(HoverPose(11f)))
                .Key(306, Spread(HoverPose(-15f), -.32f), Ease.InExpo)
                .Key(311, Spread(HoverPose(-5f), -.19f))
                .Key(322, FloatFan(.47f, 1.54f, 76f, 6f), Ease.InOutQuad)
                .Key(337, FloatFan(.23f, 1.67f, 121f, 8f))
                .Key(344, FloatFan(.69f, 1.08f, -10f, -15f), Ease.InExpo)
                .Key(347, FloatFan(.14f, .99f, -92f, 5f), Ease.OutQuad)
                .Key(363, FloatFan(.32f, 1.31f, 65f, 8f))
                .Key(370, FloatFan(.68f, 1.33f, 6f, -6f), Ease.OutExpo)
                .Key(386, FloatFan(.24f, .87f, -75f, 6f))
                .Key(394, FloatFan(.58f, 1.51f, 51f, -7f), Ease.OutExpo)
                .Key(410, FloatFan(.24f, 1.55f, 114f, 7f))
                .Key(417, FloatFan(.68f, .98f, -27f, -10f), Ease.OutExpo)
                .Key(427, FloatFan(.19f, 1.2f, 38f, 6f))
                .Key(434, FloatFan(.4f, 1.69f, 94f, 7f, 1f), Ease.OutQuad)
                .Key(441, FloatFan(.46f, 1.57f, 65f, 4f, .6f))
                .Key(RainCrescent, FloatFan(.69f, 1.24f, -4f, -8f), Ease.InExpo)
                .Key(454, FloatFan(.12f, .82f, -98f, 9f).HandF(.65f, 1.54f).Blade(56f), Ease.OutQuad)
                .Key(460, FloatFan(.6f, 1.58f, 59f, -11f).HandF(.34f, .81f).Blade(-82f), Ease.OutQuad)
                .Key(466, Spread(HoverPose(-6f), .24f), Ease.OutExpo)
                .Key(472, Crossed(HoverPose(7f)), Ease.OutQuad)
                .Key(479, CrossedHigh(HoverPose(15f)), Ease.InOutQuad)
                .Key(485, FloatFan(.07f, 1.72f, 136f, 14f, 1f))
                .Key(RainSever, FloatFan(.75f, .84f, -49f, -19f, 1f), Ease.InQuad)
                .Key(494, Crouch().Fans2(.58f, .42f, -40f, -.43f, 1.08f, 151f), Ease.OutQuad)
                .Key(504, Crouch().Fans2(.43f, .43f, -64f, -.31f, .92f, 142f))
                .Key(532, Crossed(Crouch()), Ease.InOutQuad)
                .Key(RainOpening, Spent(), Ease.OutQuad)
                .Key(626, Spent())
                .Key(RequiemEnd, Ready(), Ease.InOutQuad)
                .Gust(40, new Vector2(-3f, 1.4f), .6f)
                .Cue(71, DownCutCue).Cue(104, RiseCue).Cue(138, FallCutCue)
                .Cue(177, CrossCutCue).Cue(215, DownCutCue).Cue(243, RiseCue)
                .Cue(271, DownCutCue).Cue(303, CrossCutCue)
                .Gust(325, new Vector2(-4f, 1f), .35f)
                .Cue(341, WindCutCue).Cue(367, CutCue).Cue(391, RiseCue).Cue(414, DownCutCue)
                .Cue(445, CutHeavyCue).Cue(464, CrossCutCue).Cue(475, GemCue).Cue(RainSever, CutHeavyCue)
                .Step(RainOpening, Opening).Step(RequiemEnd - 1, RequiemDone).Sword();

            for (int i = 0; i < RainBeats.Length; i++)
            {
                int index = i;
                var beat = RainBeats[i];
                // The last warning is already on the floor during her return pass.
                int depart = beat.cut == RainCut.Sever ? RainCrescent + 18 : beat.Lock;
                m.Step(beat.Lock, f => LockRain(f, index))
                 .Step(depart, f => TakeOff(f, index, beat.frame, beat.rise, beat.fall))
                 .Impulse(beat.frame, new Vector2(beat.strike.hit.heavy ? -6f : -2f, 1.2f));
                if (beat.cut == RainCut.Crescent)
                    m.Step(RainCrescent + 6, f => TakeOff(f, index, RainCrescent + 12, .15f, 1.04f));
            }
            Requiem = Keep(m);
        }

        // Each pass is committed to the same spot as its warning. The fan reaches the
        // target on impact, then Akari passes through it. At a wall she kicks back out.
        internal readonly struct RainPass
        {
            readonly int start, contact;
            readonly Vector2 from, windup, strike, exit;
            public readonly float direction;
            public bool Active => direction != 0f;

            public RainPass(Fighter f, Vector2 mark, int hit, float rise, float fall)
            {
                start = f.moveFrame;
                contact = hit;
                from = f.Pos;
                float min = f.StageLeft + .24f, max = f.StageRight - .24f;
                float side = Mathf.Sign(from.x - mark.x);
                if (Mathf.Abs(from.x - mark.x) < .05f) side = -f.facing;
                if (mark.x + side * .84f < min || mark.x + side * .84f > max) side = -side;
                direction = -side;
                bool finish = hit == RainSever;
                float reach = finish ? 2.65f : 1.9f + .3f * rise;
                float landing = Mathf.Clamp(mark.x - side * (finish ? 2.35f : 1.93f), min, max);
                bool wall = Mathf.Abs(landing - mark.x) < .9f;
                if (wall) landing = Mathf.Clamp(mark.x + side * 1.78f, min, max);
                windup = new Vector2(Mathf.Clamp(mark.x + side * reach, min, max), mark.y + rise);
                strike = new Vector2(Mathf.Clamp(mark.x + side * .51f, min, max),
                    mark.y + (finish ? .37f : .06f + .23f * rise + .18f * fall));
                exit = new Vector2(landing, mark.y + (wall && !finish ? .98f : fall));
            }

            public Vector2 At(int frame)
            {
                int dash = Mathf.Max(start + 1, contact - 5);
                if (frame < dash)
                {
                    float t = KMath.Smooth01(Mathf.InverseLerp(start, dash, frame));
                    return Vector2.Lerp(from, windup, t) + Vector2.up * (.22f * Mathf.Sin(t * Mathf.PI));
                }
                if (frame < contact)
                {
                    float t = Mathf.InverseLerp(dash, contact, frame);
                    return Vector2.Lerp(windup, strike, t * t);
                }
                float through = Mathf.InverseLerp(contact, contact + 5, frame);
                return Vector2.Lerp(strike, exit, 1f - (1f - through) * (1f - through));
            }

            public bool Dashing(int frame) => Active && frame >= contact - 5 && frame <= contact + 4;
            public bool Turn(int frame) => Active && frame == contact + (contact == RainSever ? 16 : 6);
        }

        static void TakeOff(Fighter f, int index, int at, float rise, float fall)
        {
            var d = AkariDirector.Of(f);
            if (d == null || d.RainLocks[index] is not Vector2 mark) return;
            d.RainPath = new RainPass(f, mark, at, rise, fall);
            f.SetFacing(d.RainPath.direction);
        }

        static void LockRain(Fighter f, int index)
        {
            var d = AkariDirector.Of(f);
            if (d == null || !f.TryHazardFollowX(out float x)) return;
            var beat = RainBeats[index];
            var h = Lay(f, beat.strike, x);
            d.RainLocks[index] = h.transform.position;
            d.RequiemSpawns.Add(h);
        }

        internal static void FlyRain(Fighter f, AkariDirector d)
        {
            int frame = f.moveFrame;
            if (!f.move.Hanging(frame)) return;
            var path = d.RainPath;
            Vector2 at = path.Active ? path.At(frame)
                : new Vector2(f.Pos.x, d.GroundY + .22f * Mathf.SmoothStep(0f, 1f, frame / 26f));
            if (path.Turn(frame) && f.opponent != null)
                f.SetFacing(f.opponent.Pos.x - f.Pos.x);
            // Drive the real fighter through the physics step. A counter cancels this
            // movement with the move itself, without a tween or a pending teleport.
            f.rb.linearVelocity = (at - f.Pos) / Time.fixedDeltaTime;
        }
    }
}
