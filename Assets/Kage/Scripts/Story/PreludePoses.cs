namespace Kage
{
    /// <summary>
    /// Standing and talking poses for the Act III prelude figures (SAN-316): the Order toll soldier and the travelling weapon
    /// merchant. Root space, facing right, feet resting at y = 0.13 like every pose (<see cref="PoseLib"/>).
    /// <see cref="StoryActor"/> resolves <see cref="ActorPose.Stand"/> and <see cref="ActorPose.Talk"/> through <see cref="For"/>
    /// before falling back to <see cref="SurvivorPoses"/>.
    /// </summary>
    public static class PreludePoses
    {
        /// <summary>
        /// The pose for <paramref name="characterId"/> in <paramref name="pose"/>, or null if <paramref name="characterId"/> uses
        /// the shared <see cref="SurvivorPoses"/> instead.
        /// </summary>
        public static Pose For(string characterId, ActorPose pose)
        {
            switch (characterId)
            {
                case TollSoldier.Id:
                    return pose == ActorPose.Talk ? TollSoldierTalk() : pose == ActorPose.Stand ? TollSoldierStand() : null;
                case Merchant.Id:
                    return pose == ActorPose.Talk ? MerchantTalk() : pose == ActorPose.Stand ? MerchantStand() : null;
                default:
                    return null;
            }
        }

        /// <summary>
        /// Toll soldier standing on checkpoint duty: upright military spine, planted feet, near hand by his sash, cutter blade held low at rest.
        /// </summary>
        public static Pose TollSoldierStand() => new Pose()
            .Hip(0f, -0.02f, 0f)
            .Chest(-2f).Neck(1f).Head(2f)
            .ArmN(-6f, 22f, 4f)
            .HandF(0.14f, 0.88f, -10f).Blade(-72f)
            .Feet(0.16f, -0.18f);

        /// <summary>
        /// Toll soldier speaking / stopping Kage: firm stance, slight forward lean, near hand raised in a sharp halt-and-surrender gesture.
        /// </summary>
        public static Pose TollSoldierTalk() => new Pose()
            .Hip(0.01f, -0.03f, 1f)
            .Chest(-5f).Neck(2f).Head(4f)
            .HandN(0.34f, 1.24f, 14f)
            .HandF(0.12f, 0.86f, -10f).Blade(-78f)
            .Feet(0.18f, -0.16f);

        /// <summary>
        /// Merchant standing beside his stall: balanced wide stance leaning slightly forward under the heavy pack, hands resting by his straps.
        /// </summary>
        public static Pose MerchantStand() => new Pose()
            .Hip(0.02f, -0.05f, 1f)
            .Chest(-10f).Neck(3f).Head(8f)
            .ArmN(8f, 36f, 10f)
            .ArmF(-4f, 30f, 6f)
            .Feet(0.16f, -0.16f);

        /// <summary>
        /// Merchant talking / presenting his wares: warm forward lean, near hand gesturing open toward his stock, far hand raised mid-chest.
        /// </summary>
        public static Pose MerchantTalk() => new Pose()
            .Hip(0.03f, -0.05f, 2f)
            .Chest(-8f).Neck(4f).Head(6f)
            .HandN(0.38f, 1.18f, 20f)
            .HandF(0.24f, 1.04f, 10f)
            .Feet(0.18f, -0.15f);
    }
}
