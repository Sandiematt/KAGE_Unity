using UnityEngine;

namespace Kage
{
    /// <summary>The poses a story actor holds or moves through (SAN-136). Root space, facing right, like every pose (<see cref="PoseLib"/>).</summary>
    public enum ActorPose
    {
        /// <summary>Standing, at rest.</summary>
        Stand,
        /// <summary>Speaking, gesturing.</summary>
        Talk,
        /// <summary>Sitting on a log by the fire.</summary>
        Sit,
        /// <summary>Half way up from the log: leaning over his knees, hands pushing on them.</summary>
        Rise,
        /// <summary>The near foot swept forward along the ground (the "kicks dirt over the fire" staging).</summary>
        Kick,
        /// <summary>Walking (a cycle, see <see cref="SurvivorPoses.Walk"/>).</summary>
        Walk,
        /// <summary>Cut down by the Order's footmen and left on his back: legs out straight, one hand pressed to the wound, the head lifted to talk.</summary>
        LieDown,
        /// <summary>Cut down face first, as if he fell running: one arm reaching out along the ground, the head turned up off the dirt.</summary>
        Prone,
    }

    /// <summary>
    /// The Survivor's poses (SAN-136): an old man's stoop, the chest bent forward and the head lifted to look ahead, arms hanging loose. He sits
    /// on a log by his fire with his hands on his knees, gets up through <see cref="ActorPose.Rise"/>, shuffles when he walks and sweeps a foot
    /// to put the fire out. Feet rest at y = 0.13 like everyone's.
    /// </summary>
    public static class SurvivorPoses
    {
        /// <summary>The height of the top of the log he sits on, metres above the ground (<see cref="Campfire"/> draws it).</summary>
        public const float SeatHeight = 0.42f;

        /// <summary>The forward offset of his hips in the sitting pose (root space, metres).</summary>
        const float SitHipX = 0.04f;

        /// <summary>Where to stand him (x) so that, sitting and facing <paramref name="facing"/>, his hips are over a log centred at <paramref name="seatX"/>.</summary>
        public static float SitX(float seatX, float facing) => seatX - SitHipX * (facing >= 0f ? 1f : -1f);

        public static Pose Stand() => new Pose().Hip(0.02f, -0.06f, 2f).Chest(-16f).Neck(4f).Head(12f)
            .ArmN(-4f, 14f).ArmF(-8f, 16f).Feet(0.12f, -0.14f);

        public static Pose Sit() => new Pose().Hip(SitHipX, -0.22f, 0f).Chest(-12f).Neck(2f).Head(10f)
            .FootN(0.42f, 0.13f).FootF(0.3f, 0.13f).HandN(0.36f, 0.56f, -20f).HandF(0.3f, 0.58f, -20f);

        public static Pose Rise() => new Pose().Hip(0.1f, -0.3f, 0f).Chest(-36f).Neck(6f).Head(24f)
            .FootN(0.28f, 0.13f).FootF(0.08f, 0.13f).HandN(0.34f, 0.62f, -10f).HandF(0.26f, 0.64f, -10f);

        public static Pose Kick() => new Pose().Hip(-0.03f, -0.05f, 4f).Chest(-8f).Neck(2f).Head(8f)
            .ArmN(-22f, 18f).ArmF(14f, 12f).FootN(0.44f, 0.18f, -12f).FootF(-0.16f, 0.13f);

        /// <summary>
        /// On his back where the footmen left him (the fighters' <see cref="PoseLib.Lie"/>, held as a wounded man holds it): the near hand
        /// pressed to the cut in his chest, the far arm flung out, both legs out straight, the head lifted off the ground to talk.
        /// </summary>
        public static Pose LieDown() => new Pose().Hip(0.25f, -0.54f, 90f).Chest(-8f).Neck(-14f).Head(-10f)
            .ArmN(23f, 108f, 10f).ArmF(-34f, 18f).LegN(-8f, 0f, -32f).LegF(10f, -8f, -18f);

        /// <summary>
        /// Face down where he fell running. The far hand reaches past the face along the ground,
        /// the near hand rests against the coat and the trailing feet relax behind him.
        /// </summary>
        public static Pose Prone() => new Pose().Hip(-0.2f, -0.56f, -90f).Chest(4f).Neck(8f).Head(28f)
            .ArmN(4f, 15f).ArmF(141f, 10f).LegN(1f, 0f, -38f).LegF(31f, -2f, -61f);

        /// <summary>
        /// Parses a scene pose name into an <see cref="ActorPose"/>: "lie" (on his back, wounded) or "prone" (face down), plus "sit" and
        /// "stand". Nobody on Act I's roads kneels or sits working by a fire any more: anything else ("crouch", "rest") lies wounded.
        /// </summary>
        public static ActorPose Parse(string name) => (name ?? "").ToLowerInvariant() switch
        {
            "prone" or "fallen" => ActorPose.Prone,
            "sit" => ActorPose.Sit,
            "stand" => ActorPose.Stand,
            "talk" => ActorPose.Talk,
            _ => ActorPose.LieDown,
        };

        /// <summary>The pose for a held state (the walk is a cycle: phase 0).</summary>
        public static Pose For(ActorPose p) => p switch
        {
            ActorPose.Sit => Sit(),
            ActorPose.Rise => Rise(),
            ActorPose.Kick => Kick(),
            ActorPose.Walk => Walk(0f, new Pose()),
            ActorPose.LieDown => LieDown(),
            ActorPose.Prone => Prone(),
            _ => Stand(),
        };

        /// <summary>Stride (metres) and gait cycles per metre of his slow shuffle.</summary>
        public const float Stride = 0.3f, Duty = 0.62f;

        /// <summary>Gait cycles for a distance walked: one cycle moves him two strides' worth of ground at the duty the feet stay planted.</summary>
        public static float CyclesFor(float metres) => metres * Duty / Stride;

        /// <summary>His shuffle at <paramref name="phase"/> (cycles): planted feet slide back under him while the other swings low and forward.</summary>
        public static Pose Walk(float phase, Pose into)
        {
            Foot(phase, 0.12f, out float nx, out float ny, out float na);
            Foot(phase + 0.5f, -0.14f, out float fx, out float fy, out float fa);
            float w = phase * Mathf.PI * 2f, bob = Mathf.Cos(w * 2f);
            return into.Hip(0.02f, -0.07f + bob * 0.01f, 2f).Chest(-18f + Mathf.Sin(w) * 1.5f).Neck(4f).Head(12f)
                .ArmN(-4f - Mathf.Sin(w) * 10f, 16f).ArmF(-8f + Mathf.Sin(w) * 10f, 18f)
                .FootN(nx, ny, na).FootF(fx, fy, fa);
        }

        static void Foot(float p, float centre, out float x, out float y, out float ang)
        {
            p -= Mathf.Floor(p);
            if (p < Duty)
            {
                float s = p / Duty;
                x = centre + Stride * (0.5f - s);
                y = 0.13f;
                ang = 0f;
            }
            else
            {
                float s = (p - Duty) / (1f - Duty);
                float arc = Mathf.Sin(Mathf.PI * s);
                x = centre + Stride * (-0.5f + KMath.Smooth01(s));
                y = 0.13f + 0.04f * arc;
                ang = -arc * 4f;
            }
        }
    }
}
