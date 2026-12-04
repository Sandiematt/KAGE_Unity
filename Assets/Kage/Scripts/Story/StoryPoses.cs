namespace Kage
{
    /// <summary>
    /// The poses story scenes hold fighters in (SAN-142). <see cref="Kneel"/>: a beaten sub-boss or the boss on one knee, the near foot planted
    /// forward, the far knee on the ground, bent over and getting its breath, leaning on its weapon: Kuroe on her brush-staff, Garan on his
    /// cleaver, Hisame with her fans lowered, Shiden on his planted blade, Raikon on his sword (his own kneel from the Ascendant's fall).
    /// </summary>
    public static class StoryPoses
    {
        /// <summary>The legs and trunk of a kneel: hips low, the near foot forward, the far knee down on its toes, the chest bent over.</summary>
        static Pose Legs(float lean = -32f, float head = 22f) =>
            new Pose().Hip(0.05f, -0.5f, -8f).Chest(lean).Neck(8f).Head(head).FootN(0.4f, 0.13f).FootF(-0.3f, 0.15f, -60f);

        /// <summary><paramref name="f"/>'s kneel, for its character and weapon.</summary>
        public static Pose Kneel(Fighter f) => Kneel(f != null ? f.CharacterId : null);

        /// <summary>The kneel of the character <paramref name="characterId"/> (any other: a plain kneel leaning on a weapon held point down).</summary>
        public static Pose Kneel(string characterId)
        {
            switch (characterId)
            {
                case Sayo.Id:
                    return Legs(-22f, 14f).HandF(0.32f, 0.53f).Blade(-155f).HandN(0.30f, 0.51f, -12f);
                case Kuroe.Id:
                    // the brush-staff planted upright beside her near knee, her hand high on it; the other hand on her knee
                    return Legs(-26f, 18f).HandF(0.34f, 0.74f).Blade(92f).HandN(0.32f, 0.5f, -20f);
                case Garan.Id:
                    // the cleaver laid down ahead of him, its point on the ground, both hands still on its handle
                    return Legs(-36f, 26f).HandF(0.42f, 0.46f).Blade(-20f).Grip();
                case Hisame.Id:
                    // her fans lowered, closed, one hand on her knee, the other trailing
                    return Legs(-30f, 24f).HandF(0.38f, 0.48f).Blade(-40f).HandN(0.16f, 0.4f).BladeN(-70f);
                case Kasane.Id:
                    return Legs(-28f, 18f).HandF(0.36f, 0.51f).Blade(-64f).HandN(0.06f, 0.60f);
                case Shiden.Id:
                    // his blade planted point down beside his knee, both hands on the hilt, leaning on it to stay up
                    return Legs(-22f, 14f).HandF(0.42f, 0.92f).Blade(-90f).Grip();
                case Tsugumi.Id:
                    // One knife by her planted knee, the other lowered beside the satchel.
                    return Legs(-28f, 17f).Dual().HandF(0.35f, 0.47f).Blade(-48f).HandN(0.06f, 0.39f).BladeN(-78f);
                case Raikon.Id:
                    // his own kneel from the Ascendant's fall: the sword planted ahead, leaning on it
                    return Legs(-40f, 30f).HandF(0.5f, 0.45f).Blade(-70f).Grip();
                default:
                    return Legs().HandF(0.46f, 0.5f).Blade(-80f).HandN(0.3f, 0.48f);
            }
        }
    }
}
