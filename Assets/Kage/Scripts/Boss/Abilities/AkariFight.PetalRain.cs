using UnityEngine;

namespace Kage
{
    public static partial class AkariFight
    {
        // The 24 fps film has a 20 second picture track. All animation, particles and locks
        // use the same 60 Hz move clock, including when hit-stop holds a frame.
        public const int RequiemEnd = 1200;
        internal const int RainBloom = 389, RainCrescent = 875, RainPillar = 920, RainOpening = 984;
        internal readonly struct RainBeat
        {
            public readonly int frame;
            public readonly HazardDef strike;
            public int Lock => frame - strike.telegraphFrames;

            public RainBeat(int contact, int lead, float width, int damage, bool heavy = false, bool finish = false)
            {
                frame = contact;
                strike = Blast(RequiemId + (finish ? ".pillar" : ".petal"), width, finish ? 2.9f : 2.05f,
                    Dmg(damage), HitLevel.Mid, finish ? new Vector2(1.4f, 0f) : Vector2.zero,
                    finish ? 54 : heavy ? 18 : 10, false);
                if (finish) strike.onHit = PillarHit;
                strike.telegraphFrames = lead;
                strike.hit.heavy = heavy;
                strike.hit.shake = finish ? .32f : heavy ? .15f : .06f;
                strike.hit.hitstop = finish ? 4 : heavy ? 2 : 0;
            }
        }

        static void PillarHit(Hazard h, IHittable target, HitResult result)
        {
            if (result != HitResult.Hit || target is not Fighter f || f.state != FState.Hitstun) return;
            AkariDirector.Of(h.Owner).RainVictim = f;
        }

        // Only the idle katana stance changes. Guard, movement and attacks always take priority.
        internal static void RainStance(Pose p, int frame)
        {
            float lower = KMath.Smooth01(frame / 24f) * KMath.Smooth01((857f - frame) / 52f);
            float raise = KMath.Smooth01((frame - 831f) / 23f) * KMath.Smooth01((902f - frame) / 24f);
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
            if (owner == null || !owner.IsAttacking || owner.move != Requiem ||
                owner.moveFrame < RainPillar + 38 || AkariDirector.Peek(owner)?.RainVictim != f) return false;
            pose.CopyFrom(Knee);
            return true;
        }

        internal static readonly RainBeat[] RainBeats =
        {
            new(710, 36, 1.38f, 5), new(747, 30, 1.38f, 5),
            new(773, 24, 1.38f, 4), new(795, 21, 1.38f, 4),
            new(RainCrescent, 34, 1.72f, 9, true), new(RainPillar, 38, 1.96f, 16, true, true)
        };

        // The far fan stays folded under the sleeve. The front hand traces an arc,
        // with the wrist following through after the shoulder has stopped.
        static Pose FloatFan(float x, float y, float angle, float tilt = 0f, float flare = 0f) =>
            T().Hip(-.015f, -.025f, -2f).Chest(3f + tilt).Head(-3f - .55f * tilt)
               .FootN(.11f, .18f, -26f).FootF(-.12f, .27f, -34f)
               .Fans2(x, y, angle, -.21f - .22f * flare, .82f + .3f * flare, -115f - 36f * flare);

        static void BuildPetalRain()
        {
            var m = new MoveDef(RequiemId, "Thousand Petal Requiem", RequiemEnd)
                .Step(0, RequiemBegin).Invuln(0, RainOpening - 1).Hang(0, RequiemEnd - 12)
                .Key(18, FloatFan(.4f, .94f, -36f), Ease.OutQuad)
                .Key(58, FloatFan(.45f, 1.01f, -28f, 3f))
                .Key(82, FloatFan(.28f, 1.23f, 35f, 6f), Ease.InOutQuad)
                .Key(115, FloatFan(.42f, 1.67f, 88f, 4f, 1f), Ease.InOutQuad)
                .Key(149, FloatFan(.54f, 1.54f, 54f, 1f, .65f))
                .Key(200, FloatFan(.61f, 1.21f, -5f, -4f), Ease.InOutQuad)
                .Key(243, FloatFan(.57f, 1.23f, 8f, -3f))
                .Key(303, FloatFan(.44f, 1.61f, 75f, 3f, .65f), Ease.InOutQuad)
                .Key(360, FloatFan(.5f, 1.5f, 56f, 5f))
                .Key(385, FloatFan(.31f, 1.33f, 48f, 8f))
                .Key(395, FloatFan(.52f, 1.55f, 84f, -3f, 1f), Ease.OutExpo)
                .Key(447, FloatFan(.47f, 1.57f, 83f, 2f, .5f))
                .Key(482, FloatFan(.48f, 1.23f, 25f, -5f))
                .Key(520, FloatFan(.3f, 1.16f, 63f, 3f))
                .Key(615, FloatFan(.32f, 1.18f, 61f, 1f))
                .Key(655, FloatFan(.47f, 1.54f, 76f, 6f), Ease.InOutQuad)
                .Key(675, FloatFan(.65f, 1.16f, -6f, -8f), Ease.InExpo)
                .Key(699, FloatFan(.64f, 1.22f, 6f, -4f))
                .Key(714, FloatFan(.14f, .99f, -92f, 5f), Ease.OutQuad)
                .Key(738, FloatFan(.32f, 1.31f, 65f, 8f))
                .Key(747, FloatFan(.68f, 1.33f, 6f, -6f), Ease.OutExpo)
                .Key(777, FloatFan(.63f, 1.29f, 0f, -2f))
                .Key(797, FloatFan(.68f, 1.34f, 5f, -5f))
                .Key(818, FloatFan(.19f, 1.2f, 38f, 6f))
                .Key(841, FloatFan(.4f, 1.69f, 94f, 7f, 1f), Ease.OutQuad)
                .Key(864, FloatFan(.46f, 1.57f, 65f, 4f, .6f))
                .Key(RainCrescent, FloatFan(.69f, 1.24f, -4f, -8f), Ease.InExpo)
                .Key(907, FloatFan(.56f, 1.31f, 29f, 4f))
                .Key(RainPillar, FloatFan(.66f, 1.37f, 12f, -5f, .7f), Ease.OutExpo)
                .Key(977, FloatFan(.58f, 1.39f, 12f, -1f))
                .Key(1045, FloatFan(.31f, .93f, -66f, 4f), Ease.InOutQuad)
                .Key(1158, FloatFan(.29f, .91f, -74f, 3f))
                .Key(RequiemEnd, Ready(), Ease.InOutQuad)
                .Gust(92, new Vector2(-3f, 1.4f), .6f)
                .Impulse(RainBloom, new Vector2(-5f, 2f))
                .Gust(665, new Vector2(-4f, 1f), .35f)
                .Step(RainOpening, Opening).Step(RequiemEnd - 1, RequiemDone).Sword();

            for (int i = 0; i < RainBeats.Length; i++)
            {
                int index = i;
                var beat = RainBeats[i];
                m.Step(beat.Lock, f => LockRain(f, index))
                 .Impulse(beat.frame, new Vector2(beat.strike.hit.heavy ? -6f : -2f, 1.2f));
            }
            Requiem = Keep(m);
        }

        static void LockRain(Fighter f, int index)
        {
            var d = AkariDirector.Of(f);
            if (d == null || !f.TryHazardFollowX(out float x)) return;
            if (Mathf.Abs(x - f.Pos.x) > .1f) f.SetFacing(x - f.Pos.x);
            var h = Lay(f, RainBeats[index].strike, x);
            d.RainLocks[index] = h.transform.position;
            d.RequiemSpawns.Add(h);
        }

        internal static void Hover(Fighter f, float floor)
        {
            int frame = f.moveFrame;
            if (!f.move.Hanging(frame)) return;
            float lift = Mathf.SmoothStep(0f, 1f, frame / 26f) * Mathf.SmoothStep(0f, 1f, (RequiemEnd - 10 - frame) / 36f);
            float y = floor + lift * (.175f + .042f * Mathf.Sin(frame * .046f));
            // The fight loop simulates physics after the director tick.
            f.rb.linearVelocity = new Vector2(0f, (y - f.Pos.y) / Time.fixedDeltaTime);
        }
    }
}
