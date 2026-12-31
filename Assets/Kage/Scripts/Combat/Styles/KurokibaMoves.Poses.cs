using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The poses of Kurokiba's moves, solved from the drawings: on each of these frames the lead hand, and the part of the axe that lands, are where the drawing has them, and so are his hips and his
    /// feet. A clip that is drawn again needs its lines solved again. The edge that rises is turned over (<see cref="Kage.Pose.EdgeUp"/>).
    /// </summary>
    public sealed partial class KurokibaMoves
    {
        /// <summary>His stance: low, the poll by his rear shoulder.</summary>
        static Pose Guard() => At(0, -0.09f, -2, -6, 0.57f, -0.58f, -0.03f, 1.16f, 108);

        /// <summary>Hips and their lean, chest, front and rear foot, the wrist of the lead hand, and the line of the axe.</summary>
        static Pose At(float hx, float hy, float lean, float chest, float front, float back, float x, float y, float axe) =>
            new Pose().Hip(hx, hy, lean).Chest(chest).Head(-(lean + chest) * 0.5f).Feet(front, back).HandF(x, y).Blade(axe).Grip();

        /// <summary>The poses of <paramref name="m"/> by its id. One of the family's loses its own for them.</summary>
        static void Pose(MoveDef m)
        {
            m.keys.Clear();
            switch (m.id)
            {
                case "kurokiba.chop":
                    m
                        .Key(7, At(0, -0.15f, 0, 0, 0.57f, -0.58f, -0.27f, 1.45f, 126), Ease.OutQuad)
                        .Key(12, At(0, -0.17f, -4, -9, 0.57f, -0.58f, 0.27f, 1.42f, 83), Ease.Linear)
                        .Key(14, At(0, -0.18f, -5, -11, 0.57f, -0.58f, 0.54f, 1.16f, 41), Ease.Linear)
                        .Key(15, At(0.03f, -0.18f, -7, -15, 0.57f, -0.58f, 0.99f, 0.79f, 3), Ease.Linear)
                        .Key(16, At(0.12f, -0.18f, -10, -23, 0.57f, -0.58f, 0.77f, 0.65f, -19), Ease.Linear)
                        .Key(17, At(0.15f, -0.18f, -11, -27, 0.57f, -0.58f, 0.87f, 0.36f, -25), Ease.Linear)
                        .Key(18, At(0.15f, -0.18f, -13, -30, 0.57f, -0.58f, 0.8f, 0.45f, -24), Ease.Linear)
                        .Key(21, At(0, -0.18f, -10, -23, 0.57f, -0.58f, 0.94f, 0.35f, -21), Ease.Linear)
                        .Key(29, At(0, -0.22f, -11, -25, 0.57f, -0.58f, 0.52f, 0.9f, 29), Ease.Linear)
                        .Key(42, Guard(), Ease.InOutQuad);
                    break;
                case "kurokiba.poll":
                    m
                        .Key(6, At(0, -0.16f, -6, -14, 0.57f, -0.58f, 0.1f, 0.91f, -5), Ease.OutQuad)
                        .Key(9, At(0, -0.16f, -7, -16, 0.57f, -0.58f, -0.01f, 0.78f, -12), Ease.Linear)
                        .Key(11, At(0, -0.16f, -2, -4, 0.57f, -0.58f, 0.15f, 0.75f, 2), Ease.Linear)
                        .Key(12, At(0, -0.16f, 1, 3, 0.57f, -0.58f, 0.33f, 0.84f, 21), Ease.Linear)
                        .Key(13, At(0.06f, -0.18f, 2, 5, 0.57f, -0.58f, 0.76f, 0.81f, 41), Ease.Linear)
                        .Key(14, At(0.06f, -0.21f, 3, 7, 0.57f, -0.58f, 0.48f, 0.95f, 47), Ease.Linear)
                        .Key(15, At(0, -0.26f, 5, 11, 0.57f, -0.58f, 0.67f, 0.82f, 54), Ease.Linear)
                        .Key(18, At(0, -0.23f, 4, 9, 0.57f, -0.58f, 0.33f, 0.9f, 65), Ease.Linear)
                        .Key(25, At(0, -0.17f, 1, 3, 0.57f, -0.58f, 0.04f, 0.93f, 95), Ease.Linear)
                        .Key(38, Guard(), Ease.InOutQuad);
                    break;
                case "kurokiba.hew":
                    m
                        .Key(11, At(0, -0.15f, 4, 10, 0.57f, -0.58f, -0.67f, 1.96f, 106), Ease.OutQuad)
                        .Key(19, At(0, -0.21f, -1, -3, 0.57f, -0.58f, -0.24f, 1.2f, 89), Ease.Linear)
                        .Key(21, At(0, -0.2f, -4, -10, 0.57f, -0.58f, 0.24f, 1.04f, 43), Ease.Linear)
                        .Key(22, At(0, -0.22f, -6, -13, 0.57f, -0.58f, 0.51f, 0.83f, -1), Ease.Linear)
                        .Key(23, At(0.09f, -0.24f, -10, -22, 0.57f, -0.58f, 0.88f, 0.38f, -23), Ease.Linear)
                        .Key(24, At(0.12f, -0.26f, -11, -26, 0.57f, -0.58f, 0.79f, 0.51f, -22), Ease.Linear)
                        .Key(25, At(0.15f, -0.27f, -13, -30, 0.57f, -0.58f, 0.74f, 0.59f, -21), Ease.Linear)
                        .Key(26, At(0.15f, -0.27f, -13, -30, 0.57f, -0.58f, 1.01f, 0.32f, -20), Ease.Linear)
                        .Key(27, At(0.15f, -0.28f, -13, -31, 0.57f, -0.58f, 1.05f, 0.32f, -19), Ease.Linear)
                        .Key(30, At(0, -0.28f, -9, -21, 0.57f, -0.58f, 1.11f, 0.36f, -19), Ease.Linear)
                        .Key(42, At(0, -0.16f, -5, -12, 0.57f, -0.58f, 0.29f, 0.85f, 27), Ease.Linear)
                        .Key(60, Guard(), Ease.InOutQuad);
                    break;
                case "kurokiba.hook":
                    m
                        .Key(8, At(0, -0.18f, -4, -8, 0.62f, -0.54f, -0.06f, 1.1f, 111), Ease.OutQuad)
                        .Key(14, At(0, -0.5f, -7, -15, 0.52f, -0.64f, 0.58f, 0.89f, 49), Ease.Linear)
                        .Key(16, At(0, -0.49f, -8, -19, 0.51f, -0.65f, 0.7f, 0.84f, 27), Ease.Linear)
                        .Key(17, At(0.03f, -0.46f, -10, -24, 0.49f, -0.66f, 0.77f, 0.78f, 11), Ease.Linear)
                        .Key(18, At(0.06f, -0.42f, -13, -31, 0.49f, -0.66f, 0.84f, 0.67f, -10), Ease.Linear)
                        .Key(19, At(0.03f, -0.35f, -10, -23, 0.5f, -0.66f, 0.73f, 0.76f, -10), Ease.Linear)
                        .Key(20, At(0, -0.32f, -7, -17, 0.5f, -0.65f, 1.02f, 0.7f, -27), Ease.Linear)
                        .Key(21, At(0, -0.32f, -7, -17, 0.5f, -0.65f, 1.02f, 0.7f, -27), Ease.Linear)
                        .Key(22, At(0, -0.24f, -4, -10, 0.53f, -0.62f, 0.55f, 0.91f, -28), Ease.Linear)
                        .Key(23, At(0, -0.17f, -1, -2, 0.56f, -0.59f, 0.34f, 0.91f, -29), Ease.Linear)
                        .Key(24, At(0, -0.11f, 2, 5, 0.59f, -0.56f, 0.17f, 0.99f, -29), Ease.Linear)
                        .Key(25, At(0, -0.11f, 2, 5, 0.59f, -0.56f, 0.17f, 0.99f, -29), Ease.Linear)
                        .Key(26, At(0, -0.13f, 4, 8, 0.6f, -0.55f, 0.15f, 0.98f, -30), Ease.Linear)
                        .Key(27, At(0, -0.15f, 5, 12, 0.61f, -0.54f, 0.13f, 0.96f, -30), Ease.Linear)
                        .Key(28, At(0, -0.17f, 6, 15, 0.62f, -0.53f, 0.11f, 0.93f, -30), Ease.Linear)
                        .Key(31, At(0, -0.21f, 8, 19, 0.64f, -0.52f, 0.1f, 0.89f, -31), Ease.Linear)
                        .Key(45, At(0, -0.13f, 5, 12, 0.61f, -0.55f, 0.11f, 0.98f, -12), Ease.Linear)
                        .Key(66, Guard(), Ease.InOutQuad);
                    break;
                case "kurokiba.check":
                    m
                        .Key(4, At(0, -0.09f, 6, 15, 0.57f, -0.58f, 0.02f, 1, 101), Ease.OutQuad)
                        .Key(6, At(0, -0.08f, 6, 14, 0.57f, -0.58f, -0.01f, 1.17f, 100), Ease.Linear)
                        .Key(8, At(0, -0.09f, -3, -7, 0.57f, -0.58f, 0.19f, 1.16f, 95), Ease.Linear)
                        .Key(9, At(0, -0.12f, -7, -16, 0.57f, -0.58f, 0.43f, 0.98f, 91), Ease.Linear)
                        .Key(10, At(0, -0.16f, -8, -19, 0.57f, -0.58f, 0.64f, 0.97f, 86), Ease.Linear)
                        .Key(11, At(0, -0.17f, -8, -18, 0.57f, -0.58f, 0.64f, 0.97f, 85), Ease.Linear)
                        .Key(12, At(0, -0.18f, -8, -19, 0.57f, -0.58f, 0.64f, 0.96f, 85), Ease.Linear)
                        .Key(15, At(0, -0.18f, -8, -18, 0.58f, -0.58f, 0.64f, 0.97f, 85), Ease.Linear)
                        .Key(21, At(0, -0.1f, -1, -2, 0.57f, -0.58f, 0.12f, 1.01f, 100), Ease.Linear)
                        .Key(33, Guard(), Ease.InOutQuad);
                    break;
                case "kurokiba.haul":
                    m
                        .Key(6, At(0, -0.01f, -4, -10, 0.67f, -0.89f, 0.48f, 1.08f, 8), Ease.OutQuad)
                        .Key(9, At(0, -0.07f, -6, -14, 0.57f, -0.89f, 0.52f, 1.02f, 27).FootF(-0.89f, 0.3f, -20f), Ease.Linear)
                        .Key(11, At(0, -0.12f, -6, -14, 0.48f, -0.84f, 0.52f, 0.99f, 64).FootF(-0.84f, 0.28f, -20f), Ease.Linear)
                        .Key(12, At(0, -0.12f, -7, -15, 0.44f, -0.83f, 0.53f, 1.01f, 75).FootF(-0.83f, 0.22f, -20f), Ease.Linear)
                        .Key(13, At(0, -0.11f, -8, -19, 0.42f, -0.85f, 0.55f, 0.99f, 79).FootF(-0.85f, 0.26f, -20f), Ease.Linear)
                        .Key(14, At(0, -0.1f, -9, -22, 0.41f, -0.86f, 0.56f, 0.97f, 81).FootF(-0.86f, 0.29f, -20f), Ease.Linear)
                        .Key(15, At(0, -0.04f, -9, -21, 0.46f, -0.82f, 0.44f, 0.99f, 85).FootF(-0.82f, 0.31f, -20f), Ease.Linear)
                        .Key(18, At(0, 0.03f, -6, -15, 0.53f, -0.72f, 0.28f, 1.11f, 95).FootF(-0.72f, 0.23f, -20f), Ease.Linear)
                        .Key(24, At(0, 0.08f, -3, -7, 0.55f, -0.51f, 0.1f, 1.22f, 113), Ease.Linear)
                        .Key(36, Guard(), Ease.InOutQuad);
                    break;
                case "kurokiba.reap":
                    m
                        .Key(7, At(0, -0.23f, -5, -11, 0.57f, -0.58f, 0.01f, 0.7f, -167), Ease.OutQuad)
                        .Key(11, At(0, -0.22f, 2, 4, 0.57f, -0.58f, 0.07f, 0.71f, -80), Ease.Linear)
                        .Key(13, At(0, -0.23f, 0, 0, 0.57f, -0.58f, 0.59f, 0.39f, -30), Ease.Linear)
                        .Key(14, At(0.15f, -0.24f, -9, -21, 0.57f, -0.58f, 0.74f, 0.56f, -23), Ease.Linear)
                        .Key(15, At(0.15f, -0.24f, -12, -29, 0.57f, -0.58f, 0.85f, 0.48f, -20), Ease.Linear)
                        .Key(16, At(0.15f, -0.23f, -17, -41, 0.57f, -0.58f, 0.85f, 0.57f, -18), Ease.Linear)
                        .Key(17, At(0.12f, -0.23f, -17, -40, 0.57f, -0.58f, 1.11f, 0.33f, -17), Ease.Linear)
                        .Key(18, At(0.12f, -0.23f, -17, -40, 0.57f, -0.58f, 1.09f, 0.33f, -18), Ease.Linear)
                        .Key(21, At(0, -0.24f, -12, -29, 0.57f, -0.58f, 1.11f, 0.38f, -19), Ease.Linear)
                        .Key(31, At(0, -0.21f, -2, -4, 0.57f, -0.58f, 0.27f, 1, 44), Ease.Linear)
                        .Key(46, Guard(), Ease.InOutQuad);
                    break;
                case "kurokiba.rise":
                    m
                        .Key(7, At(0, -0.38f, -2, -5, 0.57f, -0.58f, -0.24f, 0.21f, 161), Ease.OutQuad)
                        .Key(12, At(0, -0.34f, -3, -8, 0.57f, -0.58f, 0.43f, 0.24f, 39).EdgeUp(), Ease.Linear)
                        .Key(14, At(0, -0.27f, -2, -4, 0.57f, -0.58f, 0.83f, 0.39f, 6).EdgeUp(), Ease.Linear)
                        .Key(15, At(0.15f, -0.21f, -5, -12, 0.57f, -0.58f, 0.94f, 0.57f, 9).EdgeUp(), Ease.Linear)
                        .Key(16, At(0.12f, -0.17f, -3, -8, 0.57f, -0.58f, 1, 0.85f, 20).EdgeUp(), Ease.Linear)
                        .Key(17, At(0.09f, -0.14f, -2, -4, 0.57f, -0.58f, 1.01f, 1.13f, 33).EdgeUp(), Ease.Linear)
                        .Key(18, At(0.06f, -0.1f, -1, -1, 0.57f, -0.58f, 0.96f, 1.39f, 45).EdgeUp(), Ease.Linear)
                        .Key(19, At(0.06f, -0.08f, 0, -1, 0.57f, -0.58f, 0.56f, 1.47f, 56).EdgeUp(), Ease.Linear)
                        .Key(20, At(0.03f, -0.06f, 1, 1, 0.57f, -0.58f, 0.75f, 1.8f, 68).EdgeUp(), Ease.Linear)
                        .Key(23, At(0, -0.03f, 1, 3, 0.57f, -0.58f, 0.56f, 2.01f, 81).EdgeUp(), Ease.Linear)
                        .Key(33, At(0, 0, 3, 6, 0.57f, -0.58f, 0.25f, 2.2f, 95), Ease.Linear)
                        .Key(49, Guard(), Ease.InOutQuad);
                    break;
                case "kurokiba.wedge":
                    m
                        .Key(5, At(0, -0.28f, 5, 11, -0.43f, -0.75f, -0.58f, 1.72f, 134).LegN(68f, -98f).LegF(48f, -90f), Ease.OutQuad)
                        .Key(8, At(0, 0.03f, 1, 2, 0.03f, -0.68f, -0.04f, 1.76f, 126).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(10, At(0, 0.07f, -3, -7, 0.59f, -0.35f, 0.84f, 1.53f, 48).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(11, At(0.12f, 0.08f, -8, -18, 0.69f, -0.1f, 1.01f, 0.84f, -13).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(12, At(0.12f, 0.08f, -8, -18, 0.69f, -0.1f, 1.01f, 0.84f, -13).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(13, At(0.15f, 0.08f, -9, -22, 0.71f, -0.04f, 0.95f, 0.71f, -23).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(14, At(0.15f, 0.08f, -9, -22, 0.71f, -0.04f, 0.95f, 0.71f, -23).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(15, At(0.21f, 0.08f, -12, -27, 0.72f, 0.01f, 0.74f, 0.81f, -32).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(16, At(0.24f, 0.08f, -13, -30, 0.74f, 0.05f, 0.76f, 0.5f, -40).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(17, At(0.24f, 0.08f, -13, -30, 0.74f, 0.05f, 0.76f, 0.5f, -40).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(18, At(0.24f, 0.05f, -14, -32, 0.74f, 0.04f, 0.72f, 0.45f, -38).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(19, At(0.24f, 0.05f, -14, -32, 0.74f, 0.04f, 0.72f, 0.45f, -38).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(32, At(0, -0.33f, -12, -29, 0.52f, -0.13f, 0.22f, 0.57f, -19).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(35, At(0, -0.38f, -10, -23, 0.37f, -0.13f, 0.13f, 0.61f, -23).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(38, At(0, -0.39f, -7, -16, 0.25f, -0.17f, 0.07f, 0.63f, -24).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(46, Guard(), Ease.InOutQuad);
                    break;
                case "cleaver.hack":
                    m
                        .Key(5, At(0, -0.1f, -1, -3, 0.57f, -0.58f, -0.96f, 1.06f, 117), Ease.OutQuad)
                        .Key(7, At(0, -0.1f, -2, -5, 0.57f, -0.58f, -0.68f, 1.18f, 92), Ease.Linear)
                        .Key(9, At(0, -0.14f, 0, -1, 0.57f, -0.58f, 0.2f, 0.97f, 22), Ease.Linear)
                        .Key(10, At(0.03f, -0.16f, 0, -1, 0.57f, -0.58f, 0.71f, 0.62f, -5), Ease.Linear)
                        .Key(11, At(0.15f, -0.16f, -4, -9, 0.57f, -0.58f, 0.82f, 0.53f, -15), Ease.Linear)
                        .Key(12, At(0.24f, -0.16f, -7, -16, 0.57f, -0.58f, 0.71f, 0.77f, -23), Ease.Linear)
                        .Key(13, At(0.27f, -0.15f, -7, -17, 0.57f, -0.58f, 0.78f, 0.78f, -29), Ease.Linear)
                        .Key(14, At(0.24f, -0.15f, -7, -16, 0.57f, -0.58f, 1, 0.53f, -33), Ease.Linear)
                        .Key(15, At(0.12f, -0.14f, -4, -9, 0.57f, -0.58f, 0.86f, 0.57f, -36), Ease.Linear)
                        .Key(18, At(0, -0.13f, -3, -7, 0.57f, -0.58f, -0.05f, 0.9f, -25), Ease.Linear)
                        .Key(21, At(0, -0.25f, 0, 0, 0.57f, -0.58f, 0.17f, 0.99f, 53), Ease.Linear)
                        .Key(28, Guard(), Ease.InOutQuad);
                    break;
                case "cleaver.stepHack":
                    m
                        .Key(5, At(0, 0.14f, 2, 4, 0.45f, -0.51f, -0.84f, 1.7f, 113), Ease.OutQuad)
                        .Key(7, At(0, 0.09f, 2, 4, 0.39f, -0.59f, -0.68f, 1.94f, 107), Ease.Linear)
                        .Key(9, At(0, 0.01f, -1, -2, 0.35f, -0.66f, 0.5f, 1.57f, 33), Ease.Linear)
                        .Key(10, At(0.06f, 0, -3, -8, 0.33f, -0.68f, 1.05f, 1.24f, -1), Ease.Linear)
                        .Key(11, At(0.09f, 0.01f, -5, -11, 0.29f, -0.68f, 1.02f, 0.96f, -15), Ease.Linear)
                        .Key(12, At(0.12f, 0.03f, -6, -14, 0.26f, -0.66f, 0.94f, 0.76f, -25), Ease.Linear)
                        .Key(13, At(0.18f, 0.04f, -8, -19, 0.23f, -0.63f, 0.74f, 0.68f, -31), Ease.Linear)
                        .Key(14, At(0.24f, 0.05f, -10, -23, 0.2f, -0.6f, 0.64f, 0.52f, -35), Ease.Linear)
                        .Key(15, At(0.3f, 0.06f, -12, -28, 0.17f, -0.55f, 0.53f, 0.47f, -38), Ease.Linear)
                        .Key(18, At(0, 0.08f, -3, -7, 0.12f, -0.47f, 0.57f, 0.47f, -32), Ease.Linear)
                        .Key(23, At(0, 0.12f, -2, -5, 0.03f, -0.3f, 0.13f, 1.09f, 39).FootF(-0.3f, 0.2f, -20f), Ease.Linear)
                        .Key(33, Guard(), Ease.InOutQuad);
                    break;
                case "cleaver.hack2":
                    m
                        .Key(5, At(0, -0.18f, -2, -5, 0.57f, -0.58f, 0.39f, 0.39f, -2), Ease.OutQuad)
                        .Key(7, At(0, -0.15f, -1, -3, 0.57f, -0.58f, 0.63f, 0.43f, -5), Ease.Linear)
                        .Key(9, At(0, -0.17f, -1, -2, 0.57f, -0.58f, 0.77f, 0.47f, 0), Ease.Linear)
                        .Key(10, At(0.15f, -0.19f, -5, -12, 0.57f, -0.58f, 0.6f, 0.76f, 15), Ease.Linear)
                        .Key(11, At(0.12f, -0.21f, -4, -10, 0.57f, -0.58f, 0.82f, 0.57f, 23), Ease.Linear)
                        .Key(12, At(0.09f, -0.23f, -3, -8, 0.57f, -0.58f, 0.62f, 0.74f, 31), Ease.Linear)
                        .Key(13, At(0.03f, -0.24f, -2, -5, 0.57f, -0.58f, 0.77f, 0.64f, 37), Ease.Linear)
                        .Key(14, At(0.03f, -0.24f, -2, -5, 0.57f, -0.58f, 0.77f, 0.64f, 37), Ease.Linear)
                        .Key(15, At(0, -0.22f, -1, -3, 0.57f, -0.58f, 0.43f, 0.84f, 42), Ease.Linear)
                        .Key(16, At(0, -0.19f, -2, -4, 0.57f, -0.58f, 0.31f, 0.88f, 46), Ease.Linear)
                        .Key(19, At(0, -0.18f, -2, -5, 0.57f, -0.58f, -0.13f, 1.03f, 60), Ease.Linear)
                        .Key(23, At(0, -0.16f, 0, 1, 0.57f, -0.58f, -0.76f, 1.3f, 94), Ease.Linear)
                        .Key(31, Guard(), Ease.InOutQuad);
                    break;
                case "cleaver.lowHack":
                    m
                        .Key(5, At(0, -0.21f, -7, -16, 0.57f, -0.58f, -0.68f, 1.1f, 105), Ease.OutQuad)
                        .Key(7, At(0, -0.19f, -5, -13, 0.57f, -0.58f, 0.21f, 1.29f, 45), Ease.Linear)
                        .Key(9, At(0, -0.2f, -5, -12, 0.57f, -0.58f, 0.51f, 1.08f, 4), Ease.Linear)
                        .Key(10, At(0.12f, -0.23f, -8, -19, 0.57f, -0.58f, 1.16f, 0.77f, -25), Ease.Linear)
                        .Key(11, At(0.18f, -0.25f, -10, -23, 0.57f, -0.58f, 0.85f, 0.8f, -29), Ease.Linear)
                        .Key(12, At(0.18f, -0.26f, -9, -22, 0.57f, -0.58f, 0.81f, 0.74f, -33), Ease.Linear)
                        .Key(13, At(0.12f, -0.27f, -7, -17, 0.57f, -0.58f, 1, 0.48f, -33), Ease.Linear)
                        .Key(14, At(0.09f, -0.28f, -6, -15, 0.57f, -0.58f, 0.78f, 0.56f, -31), Ease.Linear)
                        .Key(15, At(0.03f, -0.28f, -5, -11, 0.57f, -0.58f, 0.79f, 0.44f, -30), Ease.Linear)
                        .Key(18, At(0, -0.28f, -6, -15, 0.57f, -0.58f, 0.42f, 0.68f, -29), Ease.Linear)
                        .Key(21, At(0, -0.23f, -7, -17, 0.57f, -0.58f, 0.06f, 0.92f, 45), Ease.Linear)
                        .Key(28, Guard(), Ease.InOutQuad);
                    break;
                case "cleaver.hew":
                    m
                        .Key(9, At(0, -0.15f, 4, 10, 0.57f, -0.58f, -0.67f, 1.96f, 106), Ease.OutQuad)
                        .Key(15, At(0, -0.21f, -1, -3, 0.57f, -0.58f, -0.24f, 1.2f, 89), Ease.Linear)
                        .Key(17, At(0, -0.2f, -4, -10, 0.57f, -0.58f, 0.24f, 1.04f, 43), Ease.Linear)
                        .Key(18, At(0, -0.22f, -6, -13, 0.57f, -0.58f, 0.51f, 0.83f, -1), Ease.Linear)
                        .Key(19, At(0.03f, -0.23f, -7, -17, 0.57f, -0.58f, 0.86f, 0.51f, -13), Ease.Linear)
                        .Key(20, At(0.09f, -0.24f, -10, -22, 0.57f, -0.58f, 0.88f, 0.38f, -23), Ease.Linear)
                        .Key(21, At(0.12f, -0.26f, -11, -26, 0.57f, -0.58f, 0.79f, 0.51f, -22), Ease.Linear)
                        .Key(22, At(0.15f, -0.27f, -13, -30, 0.57f, -0.58f, 0.74f, 0.59f, -21), Ease.Linear)
                        .Key(23, At(0.15f, -0.27f, -13, -30, 0.57f, -0.58f, 1.01f, 0.32f, -20), Ease.Linear)
                        .Key(24, At(0.15f, -0.27f, -13, -30, 0.57f, -0.58f, 1.01f, 0.32f, -20), Ease.Linear)
                        .Key(25, At(0.15f, -0.28f, -13, -31, 0.57f, -0.58f, 1.05f, 0.32f, -19), Ease.Linear)
                        .Key(28, At(0, -0.27f, -9, -20, 0.57f, -0.58f, 1.07f, 0.35f, -19), Ease.Linear)
                        .Key(34, At(0, -0.16f, -5, -12, 0.57f, -0.58f, 0.29f, 0.85f, 27), Ease.Linear)
                        .Key(44, Guard(), Ease.InOutQuad);
                    break;
                case "cleaver.airChop":
                    m
                        .Key(5, At(0, 0.25f, 1, 2, 0.32f, -0.36f, -0.21f, 2.01f, 113).LegN(68f, -98f).LegF(48f, -90f), Ease.OutQuad)
                        .Key(7, At(0, 0.28f, 1, 3, 0.18f, -0.22f, -0.05f, 2, 115).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(9, At(0, 0.16f, -1, -2, 0.22f, 0.12f, 0.9f, 1.75f, 26).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(10, At(0.09f, 0.14f, -4, -10, 0.41f, 0.07f, 1.06f, 1.21f, -15).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(11, At(0.15f, 0.14f, -7, -16, 0.5f, 0.03f, 1.02f, 0.91f, -28).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(12, At(0.15f, 0.14f, -7, -16, 0.5f, 0.03f, 1.02f, 0.91f, -28).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(13, At(0.21f, 0.13f, -9, -22, 0.54f, -0.02f, 0.91f, 0.7f, -38).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(14, At(0.27f, 0.13f, -12, -27, 0.54f, -0.07f, 0.77f, 0.56f, -43).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(15, At(0.3f, 0.13f, -13, -30, 0.52f, -0.12f, 0.69f, 0.51f, -44).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(16, At(0.3f, 0.13f, -13, -30, 0.5f, -0.16f, 0.61f, 0.48f, -42).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(17, At(0.3f, 0.12f, -13, -30, 0.47f, -0.21f, 0.51f, 0.47f, -38).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(20, At(0, 0.11f, -2, -5, 0.28f, -0.45f, 0.22f, 0.46f, -38).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(26, At(0, 0.07f, 0, 1, 0.26f, -0.39f, 0.03f, 1.45f, 7).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(36, Guard(), Ease.InOutQuad);
                    break;
            }
        }

        /// <summary>
        /// His feet: metres he is carried from frame to frame, read off the drawings of each move, so that the foot he stands on stays where it is.
        /// </summary>
        void TakeSteps()
        {
            foreach (var m in new[] { chop, poll, hew, check, reap, rise, _c.hack, _c.hack2, _c.hew, _c.lowHack }) Step(m);      // both feet planted from first to last
            Step(hook, (0, 0, -0.02f), (2, 3, -0.03f), (5, 8, 0.02f), (9, 12, 0.08f), (13, 13, 0.01f), (15, 16, 0.03f), (17, 20, -0.01f), (21, 23, -0.09f), (24, 25, -0.01f), (26, 28, -0.03f), (40, 47, 0.04f), (48, 57, 0.02f));
            Step(reap, (0, 44, 0.01f));
            Step(_c.stepHack, (0, 0, -0.1f), (1, 1, -0.06f), (2, 2, 0.03f), (4, 4, 0.11f), (6, 6, 0.08f), (7, 7, 0.05f), (8, 8, 0.02f), (9, 14, 0.18f), (15, 15, 0.04f), (16, 16, 0.02f), (18, 19, 0.04f), (21, 21, 0.03f), (22, 22, 0.01f), (23, 23, -0.02f), (25, 25, -0.06f), (26, 26, -0.1f), (27, 27, -0.11f), (28, 28, -0.11f), (30, 30, -0.08f), (31, 31, -0.05f));
            Step(_c.kick, (0, 0, 0.08f), (1, 1, 0.13f), (3, 3, 0.12f), (4, 4, 0.03f), (5, 5, 0.09f), (6, 6, 0.08f), (8, 8, -0.01f), (9, 9, -0.03f), (10, 13, -0.03f), (14, 16, -0.04f), (17, 18, -0.05f), (20, 20, -0.02f), (21, 21, -0.06f), (22, 23, -0.17f), (24, 24, -0.04f), (25, 25, 0.02f), (27, 28, 0.03f));
            Step(_c.pushKick, (0, 0, 0.08f), (1, 1, 0.13f), (3, 3, 0.12f), (4, 4, 0.03f), (5, 5, 0.09f), (6, 6, 0.08f), (8, 8, -0.01f), (9, 9, -0.03f), (10, 13, -0.03f), (14, 16, -0.04f), (18, 20, -0.07f), (22, 22, -0.06f), (23, 24, -0.17f), (26, 26, -0.04f), (27, 27, 0.02f), (28, 28, 0.02f), (30, 30, 0.01f));
            Step(_c.lowKick);
        }

        static void StepIn(MoveDef m) => Step(m, (1, 1, 0.03f), (3, 4, 0.13f), (5, 5, 0.06f), (6, 6, 0.04f), (7, 7, 0.05f), (9, 10, 0.1f), (11, 12, 0.05f), (13, 13, 0.01f), (14, 14, -0.05f), (15, 15, -0.04f), (16, 17, -0.02f), (18, 22, -0.03f), (26, 30, -0.02f));

        static void Step(MoveDef m, params (int from, int to, float metres)[] steps)
        {
            m.motions.Clear();
            foreach (var (from, to, metres) in steps) m.Travel(from, to, metres);
        }
    }
}
