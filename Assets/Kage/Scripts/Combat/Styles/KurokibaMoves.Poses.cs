using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The poses and the steps of Kurokiba's moves, taken from the drawings: on each of these frames the lead hand, and the part of the axe (or the boot) that lands, are where the drawing
    /// has them, and so are his hips and his feet. A clip that is drawn again needs its lines solved again. The edge that rises is turned over (<see cref="Kage.Pose.EdgeUp"/>).
    /// </summary>
    public sealed partial class KurokibaMoves
    {
        /// <summary>His stance: low, the poll by his rear shoulder.</summary>
        static Pose Guard() => At(0, -0.09f, -4, -9, 0.62f, -0.6f, 0, 1.06f, 108);

        /// <summary>Hips and their lean, chest, front and rear foot, the wrist of the lead hand, and the line of the axe.</summary>
        static Pose At(float hx, float hy, float lean, float chest, float front, float back, float x, float y, float axe) =>
            new Pose().Hip(hx, hy, lean).Chest(chest).Head(-(lean + chest) * 0.5f).Feet(front, back).HandF(x, y).Blade(axe).Grip();

        /// <summary>The poses of <paramref name="m"/> by its id.</summary>
        static void Pose(MoveDef m)
        {
            m.keys.Clear();
            switch (m.id)
            {
                case "kurokiba.chop":
                    m
                        .Key(3, At(0, 0.14f, 4, 9, 0.61f, -0.58f, -0.86f, 1.99f, 127), Ease.OutQuad)
                        .Key(7, At(0, 0.14f, 7, 15, 0.5f, -0.33f, -1.17f, 1.29f, 146), Ease.Linear)
                        .Key(10, At(0, 0.13f, 7, 16, 0.48f, -0.25f, -1.16f, 1.17f, 150), Ease.Linear)
                        .Key(12, At(0, 0.15f, 3, 7, 0.5f, -0.37f, -0.83f, 1.26f, 121), Ease.Linear)
                        .Key(14, At(0, 0.17f, -3, -7, 0.48f, -0.42f, 0.04f, 1.39f, 58), Ease.Linear)
                        .Key(15, At(0, 0.12f, -5, -12, 0.44f, -0.46f, 0.49f, 1.15f, 11), Ease.Linear)
                        .Key(16, At(0.27f, 0.09f, -16, -38, 0.41f, -0.49f, 0.85f, 0.45f, -37), Ease.Linear)
                        .Key(17, At(0.27f, 0.07f, -16, -38, 0.39f, -0.51f, 0.87f, 0.44f, -36), Ease.Linear)
                        .Key(20, At(0, 0.04f, -8, -19, 0.36f, -0.54f, 1.01f, 0.48f, -34), Ease.Linear)
                        .Key(25, At(0, 0.01f, -7, -17, 0.33f, -0.57f, 1.04f, 0.48f, -34), Ease.Linear)
                        .Key(32, At(0, -0.01f, -6, -13, 0.32f, -0.58f, 1.09f, 0.57f, -36), Ease.Linear)
                        .Key(39, At(0, -0.03f, -5, -11, 0.4f, -0.59f, 1.07f, 0.91f, 10), Ease.Linear)
                        .Key(44, Guard(), Ease.InOutQuad);
                    break;
                case "kurokiba.poll":
                    m
                        .Key(4, At(0, 0.25f, -4, -10, 0.02f, -0.06f, -0.59f, 0.42f, -119), Ease.OutQuad)
                        .Key(7, At(0, 0.24f, -5, -13, 0, -0.13f, -0.75f, 0.55f, -115), Ease.Linear)
                        .Key(11, At(0, 0.23f, -6, -15, -0.12f, -0.31f, -0.95f, 0.83f, -132), Ease.Linear)
                        .Key(13, At(0, 0.24f, -5, -12, -0.14f, -0.25f, -0.7f, 0.51f, -110), Ease.Linear)
                        .Key(15, At(0, 0.27f, -2, -4, 0.23f, -0.32f, 0.69f, 0.47f, -9), Ease.Linear)
                        .Key(16, At(0.24f, 0.25f, -6, -15, 0.46f, -0.37f, 1.08f, 1.03f, -1), Ease.Linear)
                        .Key(17, At(0.06f, 0.22f, 2, 5, 0.41f, -0.42f, 0.86f, 1.91f, 37), Ease.Linear)
                        .Key(18, At(0, 0.18f, 5, 11, 0.39f, -0.44f, 0.14f, 1.92f, 69), Ease.Linear)
                        .Key(21, At(0, 0.19f, 6, 13, 0.35f, -0.48f, -0.24f, 1.91f, 91), Ease.Linear)
                        .Key(26, At(0, 0.21f, 8, 18, 0.31f, -0.52f, -0.61f, 1.61f, 117), Ease.Linear)
                        .Key(33, At(0, 0.22f, 8, 18, 0.29f, -0.54f, -0.77f, 1.08f, 129), Ease.Linear)
                        .Key(40, At(0, 0.16f, 5, 12, 0.12f, -0.31f, -0.35f, 1.11f, 139), Ease.Linear)
                        .Key(46, Guard(), Ease.InOutQuad);
                    break;
                case "kurokiba.hew":
                    m
                        .Key(5, At(0, 0.18f, 8, 19, 0.3f, -0.74f, -0.78f, 0.87f, 123), Ease.OutQuad)
                        .Key(9, At(0, 0.33f, 3, 8, 0.64f, -0.63f, -0.94f, 1.48f, 140).FootN(0.64f, 0.55f), Ease.Linear)
                        .Key(15, At(0, 0.34f, 3, 8, 0.75f, -0.6f, -0.91f, 1.54f, 150).FootN(0.75f, 0.66f).FootF(-0.6f, 0.23f, -20f), Ease.Linear)
                        .Key(18, At(0, 0.22f, -1, -2, 0.67f, -0.49f, 0.25f, 1.47f, 81).FootN(0.67f, 0.32f), Ease.Linear)
                        .Key(20, At(0, 0.15f, -6, -13, 0.56f, -0.39f, 1.1f, 1.16f, 29).FootN(0.56f, 0.2f), Ease.Linear)
                        .Key(21, At(0.24f, 0.08f, -17, -41, 0.47f, -0.41f, 1, 0.91f, -5), Ease.Linear)
                        .Key(22, At(0.3f, 0.07f, -19, -45, 0.44f, -0.44f, 0.96f, 0.3f, -19), Ease.Linear)
                        .Key(23, At(0.3f, 0.09f, -19, -45, 0.4f, -0.48f, 0.78f, 0.25f, -16), Ease.Linear)
                        .Key(24, At(0.3f, 0.1f, -19, -45, 0.38f, -0.5f, 0.78f, 0.25f, -15), Ease.Linear)
                        .Key(25, At(0.3f, 0.1f, -19, -45, 0.37f, -0.51f, 0.77f, 0.25f, -16), Ease.Linear)
                        .Key(28, At(0, 0.1f, -10, -24, 0.34f, -0.54f, 0.87f, 0.27f, -15), Ease.Linear)
                        .Key(34, At(0, 0.1f, -10, -24, 0.32f, -0.56f, 0.87f, 0.28f, -16), Ease.Linear)
                        .Key(42, At(0, 0.11f, -10, -24, 0.31f, -0.57f, 0.9f, 0.31f, -20), Ease.Linear)
                        .Key(50, At(0, 0.07f, -10, -24, 0.13f, -0.33f, 0.92f, 0.55f, 3), Ease.Linear)
                        .Key(56, Guard(), Ease.InOutQuad);
                    break;
                case "kurokiba.hook":
                    m
                        .Key(4, At(0, 0.12f, 8, 18, 0.59f, -0.55f, -1.08f, 1.54f, 127), Ease.OutQuad)
                        .Key(8, At(0, 0.15f, 9, 20, 0.53f, -0.37f, -1.15f, 1.31f, 137), Ease.Linear)
                        .Key(13, At(0, 0.12f, 9, 21, 0.42f, -0.41f, -1.18f, 1.12f, 144), Ease.Linear)
                        .Key(15, At(0, 0.12f, 8, 18, 0.39f, -0.44f, -0.98f, 1.12f, 122), Ease.Linear)
                        .Key(17, At(0, 0.17f, -4, -9, 0.46f, -0.48f, 0.39f, 1.35f, 21), Ease.Linear)
                        .Key(18, At(0.12f, 0.19f, -13, -30, 0.45f, -0.49f, 1.13f, 1.19f, -5), Ease.Linear)
                        .Key(19, At(0.21f, 0.19f, -16, -38, 0.45f, -0.49f, 1.24f, 0.89f, -13), Ease.Linear)
                        .Key(20, At(0.21f, 0.19f, -16, -38, 0.45f, -0.49f, 1.25f, 0.83f, -14), Ease.Linear)
                        .Key(21, At(0.24f, 0.19f, -17, -41, 0.45f, -0.49f, 0.98f, 1.04f, -31), Ease.Linear)
                        .Key(22, At(0.21f, 0.19f, -16, -38, 0.45f, -0.49f, 1.14f, 1, -32), Ease.Linear)
                        .Key(23, At(0.21f, 0.19f, -16, -38, 0.45f, -0.49f, 1.14f, 1, -32), Ease.Linear)
                        .Key(24, At(0.18f, 0.19f, -16, -36, 0.45f, -0.49f, 1.2f, 1.06f, -32), Ease.Linear)
                        .Key(25, At(0.15f, 0.19f, -14, -32, 0.45f, -0.49f, 1.29f, 1.15f, -33), Ease.Linear)
                        .Key(26, At(0.15f, 0.19f, -14, -32, 0.45f, -0.49f, 1.29f, 1.15f, -33), Ease.Linear)
                        .Key(27, At(0.15f, 0.2f, -12, -29, 0.46f, -0.49f, 0.91f, 1.33f, -33), Ease.Linear)
                        .Key(28, At(0.12f, 0.2f, -10, -22, 0.47f, -0.47f, 1.22f, 1.36f, -33), Ease.Linear)
                        .Key(29, At(0, 0.18f, -1, -3, 0.49f, -0.45f, 0.59f, 1.38f, -31), Ease.Linear)
                        .Key(30, At(0, 0.15f, 5, 11, 0.52f, -0.42f, 0.2f, 1.24f, -26), Ease.Linear)
                        .Key(31, At(0, 0.14f, 9, 21, 0.54f, -0.4f, -0.05f, 1.08f, -21), Ease.Linear)
                        .Key(32, At(0, 0.14f, 9, 21, 0.54f, -0.4f, -0.05f, 1.08f, -21), Ease.Linear)
                        .Key(33, At(0, 0.12f, 9, 21, 0.56f, -0.38f, -0.14f, 1.03f, -18), Ease.Linear)
                        .Key(34, At(0, 0.12f, 9, 21, 0.58f, -0.36f, -0.23f, 1.04f, -15), Ease.Linear)
                        .Key(37, At(0, 0.13f, 9, 21, 0.6f, -0.34f, -0.36f, 1.16f, -4), Ease.Linear)
                        .Key(41, At(0, 0.18f, 3, 8, 0.62f, -0.32f, -0.32f, 1.36f, 32), Ease.Linear)
                        .Key(46, At(0, 0.16f, -2, -5, 0.62f, -0.33f, -0.22f, 1.24f, 69), Ease.Linear)
                        .Key(52, At(0, -0.02f, -3, -8, 0.62f, -0.52f, -0.04f, 1.07f, 86), Ease.Linear)
                        .Key(56, Guard(), Ease.InOutQuad);
                    break;
                case "kurokiba.cleave":
                    m
                        .Key(4, At(0, 0.18f, 6, 13, 0.46f, -0.56f, -1.08f, 1.56f, 124), Ease.OutQuad)
                        .Key(9, At(0, 0.19f, 7, 16, 0.41f, -0.51f, -1.22f, 1.5f, 149), Ease.Linear)
                        .Key(14, At(0, 0.2f, 7, 16, 0.36f, -0.22f, -1.2f, 1.47f, 160), Ease.Linear)
                        .Key(17, At(0, 0.21f, 0, -1, 0.46f, -0.4f, 0.03f, 1.96f, 88), Ease.Linear)
                        .Key(19, At(0, 0.15f, -4, -8, 0.5f, -0.45f, 1.02f, 1.79f, 33), Ease.Linear)
                        .Key(20, At(0.18f, 0.15f, -12, -27, 0.47f, -0.49f, 1.2f, 0.98f, -3), Ease.Linear)
                        .Key(21, At(0.3f, 0.15f, -17, -40, 0.45f, -0.51f, 0.86f, 0.48f, -23), Ease.Linear)
                        .Key(22, At(0.3f, 0.14f, -19, -45, 0.41f, -0.55f, 0.47f, 0.41f, -30), Ease.Linear)
                        .Key(23, At(0.3f, 0.14f, -19, -45, 0.4f, -0.56f, 0.43f, 0.43f, -31), Ease.Linear)
                        .Key(24, At(0.3f, 0.14f, -19, -45, 0.39f, -0.57f, 0.4f, 0.44f, -33), Ease.Linear)
                        .Key(27, At(0, 0.12f, -10, -24, 0.37f, -0.59f, 0.51f, 0.41f, -33), Ease.Linear)
                        .Key(34, At(0, 0.07f, -10, -24, 0.34f, -0.63f, 0.46f, 0.41f, -32), Ease.Linear)
                        .Key(42, At(0, 0.09f, -7, -16, 0.33f, -0.63f, 0.52f, 0.48f, -29), Ease.Linear)
                        .Key(50, At(0, 0.09f, -3, -6, 0.39f, -0.62f, 0.23f, 1.13f, 58), Ease.Linear)
                        .Key(56, Guard(), Ease.InOutQuad);
                    break;
                case "kurokiba.haul":
                    m
                        .Key(3, At(0, 0.25f, -9, -21, 0.43f, -0.09f, 0.75f, 0.87f, 10).FootN(0.43f, 0.24f), Ease.OutQuad)
                        .Key(5, At(0, 0.16f, -9, -21, 0.53f, -0.22f, 0.81f, 0.86f, 14).FootN(0.53f, 0.24f), Ease.Linear)
                        .Key(8, At(0, 0.02f, -6, -14, 0.52f, -0.54f, 0.6f, 1.12f, 38), Ease.Linear)
                        .Key(9, At(0, 0.01f, -5, -12, 0.56f, -0.6f, 0.57f, 1.18f, 49).FootN(0.56f, 0.22f), Ease.Linear)
                        .Key(11, At(0, -0.01f, -3, -7, 0.62f, -0.63f, 0.5f, 1.25f, 64).FootN(0.62f, 0.2f), Ease.Linear)
                        .Key(12, At(0, -0.09f, -1, -2, 0.35f, -0.56f, 0.42f, 1.28f, 75), Ease.Linear)
                        .Key(13, At(0, -0.08f, 3, 8, 0.32f, -0.59f, 0.25f, 1.48f, 80), Ease.Linear)
                        .Key(14, At(0, -0.09f, 5, 12, 0.32f, -0.59f, 0.15f, 1.52f, 82), Ease.Linear)
                        .Key(15, At(0, -0.12f, 6, 14, 0.32f, -0.59f, 0.12f, 1.51f, 87), Ease.Linear)
                        .Key(18, At(0, -0.13f, 6, 15, 0.32f, -0.59f, 0.1f, 1.49f, 89), Ease.Linear)
                        .Key(23, At(0, 0, 7, 16, 0.32f, -0.59f, 0.1f, 1.62f, 92), Ease.Linear)
                        .Key(30, At(0, 0.18f, 1, 2, 0.32f, -0.59f, 0.03f, 1.35f, 109), Ease.Linear)
                        .Key(37, At(0, 0.05f, -3, -6, 0.47f, -0.59f, 0.01f, 1.02f, 118), Ease.Linear)
                        .Key(42, Guard(), Ease.InOutQuad);
                    break;
                case "kurokiba.check":
                    m
                        .Key(3, At(0, 0.17f, 5, 13, 0.6f, -0.56f, -0.16f, 1.36f, 113), Ease.OutQuad)
                        .Key(5, At(0, 0.23f, 5, 13, 0.53f, -0.46f, -0.18f, 1.44f, 108).FootF(-0.46f, 0.21f, -20f), Ease.Linear)
                        .Key(8, At(0, 0.27f, 4, 9, 0.47f, -0.36f, -0.1f, 1.48f, 104), Ease.Linear)
                        .Key(9, At(0, 0.24f, -1, -2, 0.45f, -0.42f, 0.13f, 1.43f, 98), Ease.Linear)
                        .Key(11, At(0, 0.16f, -5, -12, 0.39f, -0.48f, 0.43f, 1.24f, 88), Ease.Linear)
                        .Key(12, At(0, 0.09f, -8, -18, 0.35f, -0.53f, 0.9f, 1, 81), Ease.Linear)
                        .Key(13, At(0, 0.06f, -9, -20, 0.32f, -0.56f, 0.9f, 0.95f, 81), Ease.Linear)
                        .Key(14, At(0, 0.06f, -9, -22, 0.31f, -0.58f, 0.9f, 0.91f, 81), Ease.Linear)
                        .Key(15, At(0, 0.06f, -9, -22, 0.29f, -0.59f, 0.9f, 0.93f, 83), Ease.Linear)
                        .Key(18, At(0, 0.06f, -9, -21, 0.28f, -0.61f, 0.65f, 1.11f, 88), Ease.Linear)
                        .Key(22, At(0, 0.07f, -8, -18, 0.26f, -0.62f, 0.63f, 1.15f, 93), Ease.Linear)
                        .Key(28, At(0, 0.07f, -7, -15, 0.26f, -0.62f, 0.55f, 1.18f, 110), Ease.Linear)
                        .Key(33, At(0, 0, -6, -13, 0.4f, -0.61f, 0.39f, 1.11f, 120), Ease.Linear)
                        .Key(38, Guard(), Ease.InOutQuad);
                    break;
                case "kurokiba.reap":
                    m
                        .Key(4, At(0, 0.21f, -5, -12, 0.52f, -0.8f, -0.26f, 1.44f, 147).FootF(-0.8f, 0.29f, -20f), Ease.OutQuad)
                        .Key(8, At(0, 0.3f, -5, -12, 0.19f, -0.48f, -0.25f, 1.66f, 157).FootF(-0.48f, 0.5f, -20f), Ease.Linear)
                        .Key(12, At(0, 0.33f, -5, -13, -0.02f, -0.4f, -0.27f, 1.68f, 160).FootF(-0.4f, 0.52f, -20f), Ease.Linear)
                        .Key(14, At(0, 0.29f, -6, -14, 0.05f, -0.13f, -0.19f, 1.85f, 111).FootN(0.05f, 0.44f), Ease.Linear)
                        .Key(16, At(0, 0.19f, -4, -9, 0.37f, -0.18f, 0.33f, 1.36f, 20), Ease.Linear)
                        .Key(17, At(0.3f, 0.12f, -16, -38, 0.37f, -0.22f, 0.92f, 0.47f, -31), Ease.Linear)
                        .Key(18, At(0, 0.15f, -10, -24, 0.34f, -0.25f, 0.35f, 1.06f, -34), Ease.Linear)
                        .Key(19, At(0, 0.17f, -10, -24, 0.33f, -0.26f, 0.25f, 1.13f, -35), Ease.Linear)
                        .Key(20, At(0, 0.19f, -10, -22, 0.32f, -0.27f, 0.17f, 1.21f, -32), Ease.Linear)
                        .Key(23, At(0, 0.21f, -8, -20, 0.31f, -0.28f, 0.13f, 1.27f, -27), Ease.Linear)
                        .Key(28, At(0, 0.23f, -6, -14, 0.31f, -0.28f, 0.07f, 1.37f, -15), Ease.Linear)
                        .Key(35, At(0, 0.27f, -4, -8, 0.31f, -0.28f, 0.01f, 1.49f, 9), Ease.Linear)
                        .Key(42, At(0, 0.22f, -1, -3, 0.24f, -0.22f, -0.12f, 1.46f, 78), Ease.Linear)
                        .Key(48, Guard(), Ease.InOutQuad);
                    break;
                case "kurokiba.rise":
                    m
                        .Key(4, At(0, 0.18f, -4, -9, 0.6f, -0.5f, -0.86f, 1.23f, 167), Ease.OutQuad)
                        .Key(8, At(0, 0.01f, -7, -15, 0.57f, -0.15f, -0.63f, 0.62f, -168), Ease.Linear)
                        .Key(12, At(0, 0.03f, -7, -17, 0.62f, -0.15f, -0.54f, 0.56f, -164).EdgeUp(), Ease.Linear)
                        .Key(14, At(0, -0.12f, -9, -21, 0.66f, -0.23f, -0.1f, 0.24f, -166).EdgeUp(), Ease.Linear)
                        .Key(16, At(0, -0.2f, -8, -19, 0.6f, -0.29f, 0.91f, 0.14f, 0).EdgeUp(), Ease.Linear)
                        .Key(17, At(0.21f, -0.17f, -11, -27, 0.55f, -0.34f, 0.8f, 0.39f, 25).EdgeUp(), Ease.Linear)
                        .Key(18, At(0.09f, -0.1f, -5, -13, 0.52f, -0.37f, 0.74f, 0.75f, 48).EdgeUp(), Ease.Linear)
                        .Key(19, At(0, 0.02f, 1, 3, 0.45f, -0.44f, 0.39f, 1.23f, 79).EdgeUp(), Ease.Linear)
                        .Key(20, At(0, 0.08f, 3, 6, 0.43f, -0.46f, 0.3f, 1.34f, 90).EdgeUp(), Ease.Linear)
                        .Key(21, At(0, 0.11f, 4, 9, 0.41f, -0.48f, 0.23f, 1.44f, 99).EdgeUp(), Ease.Linear)
                        .Key(24, At(0, 0.16f, 5, 12, 0.37f, -0.52f, 0.1f, 1.61f, 110).EdgeUp(), Ease.Linear)
                        .Key(30, At(0, 0.12f, 5, 11, 0.3f, -0.59f, -0.28f, 1.73f, 116), Ease.Linear)
                        .Key(37, At(0, 0.04f, 7, 15, 0.3f, -0.59f, 0.21f, 1.4f, 100), Ease.Linear)
                        .Key(44, At(0, 0, 3, 8, 0.37f, -0.59f, 0.21f, 1.25f, 103), Ease.Linear)
                        .Key(50, Guard(), Ease.InOutQuad);
                    break;
                case "kurokiba.drop":
                    m
                        .Key(5, At(0, 0.15f, 1, 2, 0.41f, -0.77f, -0.08f, 1.47f, 101), Ease.OutQuad)
                        .Key(10, At(0, 0.2f, 9, 20, -0.75f, -0.86f, -1.31f, 1.47f, 133).FootN(-0.75f, 0.66f).FootF(-0.86f, 0.44f, -20f), Ease.Linear)
                        .Key(15, At(0, 0.49f, 9, 21, -0.59f, -0.64f, -1.42f, 1.57f, 150).FootN(-0.59f, 0.66f).FootF(-0.64f, 0.5f, -20f), Ease.Linear)
                        .Key(19, At(0, 0.57f, 9, 21, -0.11f, -0.38f, -1.2f, 2.12f, 131).FootN(-0.11f, 0.36f).FootF(-0.38f, 0.46f, -20f), Ease.Linear)
                        .Key(21, At(0, 0.49f, 5, 12, -0.01f, -0.14f, -0.3f, 2.29f, 79).FootN(-0.01f, 0.27f).FootF(-0.14f, 0.29f, -20f), Ease.Linear)
                        .Key(22, At(0, 0.34f, -3, -7, 0.05f, 0, 0.46f, 2.02f, 33), Ease.Linear)
                        .Key(23, At(0.09f, 0.13f, -13, -30, 0.07f, 0.01f, 1.25f, 1.24f, 1), Ease.Linear)
                        .Key(24, At(0.3f, -0.05f, -19, -45, 0.07f, 0.01f, 0.82f, 0.18f, -8), Ease.Linear)
                        .Key(25, At(0.3f, -0.07f, -19, -45, 0.07f, 0.01f, 0.8f, 0.18f, -7), Ease.Linear)
                        .Key(26, At(0.3f, -0.08f, -19, -45, 0.07f, 0.01f, 0.79f, 0.18f, -8), Ease.Linear)
                        .Key(29, At(0, -0.08f, -10, -24, 0.07f, 0.01f, 0.91f, 0.22f, -10), Ease.Linear)
                        .Key(35, At(0, -0.06f, -10, -24, 0.07f, 0.01f, 0.93f, 0.24f, -11), Ease.Linear)
                        .Key(42, At(0, 0, -10, -24, 0.07f, 0.01f, 0.95f, 0.29f, -16), Ease.Linear)
                        .Key(50, At(0, 0.11f, -9, -20, 0.21f, -0.14f, 0.46f, 1.01f, 32), Ease.Linear)
                        .Key(56, Guard(), Ease.InOutQuad);
                    break;
                case "kurokiba.wedge":
                    m
                        .Key(3, At(0, 0.24f, 1, 3, 0.37f, -0.31f, -0.35f, 1.85f, 127).LegN(68f, -98f).LegF(48f, -90f), Ease.OutQuad)
                        .Key(5, At(0, 0.4f, 4, 9, 0.26f, -0.34f, -0.38f, 1.96f, 142).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(8, At(0, 0.37f, 5, 11, 0.17f, -0.16f, -0.26f, 1.89f, 150).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(9, At(0, 0.32f, 2, 4, 0.15f, 0, 0.06f, 1.86f, 122).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(11, At(0, 0.27f, -2, -4, 0.21f, 0.12f, 0.45f, 1.68f, 64).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(12, At(0.06f, 0.25f, -7, -16, 0.41f, 0.07f, 1.01f, 1.2f, 15).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(13, At(0.12f, 0.25f, -9, -22, 0.48f, 0.04f, 1, 0.96f, 0).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(14, At(0.12f, 0.25f, -9, -22, 0.48f, 0.04f, 1, 0.96f, 0).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(15, At(0.21f, 0.24f, -13, -30, 0.52f, 0.01f, 0.91f, 0.73f, -16).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(16, At(0.3f, 0.24f, -16, -38, 0.55f, -0.03f, 0.79f, 0.56f, -30).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(17, At(0.3f, 0.24f, -16, -38, 0.55f, -0.03f, 0.79f, 0.56f, -30).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(18, At(0.3f, 0.24f, -17, -40, 0.54f, -0.07f, 0.69f, 0.45f, -38).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(19, At(0.3f, 0.24f, -18, -41, 0.52f, -0.12f, 0.58f, 0.43f, -35).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(20, At(0.3f, 0.23f, -18, -42, 0.5f, -0.17f, 0.45f, 0.43f, -33).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(28, At(0.3f, 0.21f, -14, -33, 0.16f, -0.55f, -0.16f, 0.62f, -49).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(31, At(0, 0.19f, -2, -5, -0.17f, -0.49f, -0.16f, 1.16f, -41).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(33, At(0, 0.18f, -2, -6, 0.11f, -0.36f, -0.03f, 1.36f, -25).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(37, At(0, 0.17f, -4, -8, 0.44f, -0.45f, 0.88f, 1.15f, 20).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(41, At(0, -0.02f, -4, -9, 0.61f, -0.58f, 0.11f, 1.12f, 90).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(44, Guard(), Ease.InOutQuad);
                    break;
                case "cleaver.hack":
                    m
                        .Key(3, At(0, 0.12f, 1, 3, 0.59f, -0.66f, -0.28f, 1.35f, 125), Ease.OutQuad)
                        .Key(5, At(0, 0.09f, 1, 2, 0.5f, -0.52f, -0.28f, 1.46f, 138), Ease.Linear)
                        .Key(8, At(0, 0.07f, 0, -1, 0.46f, -0.46f, -0.18f, 1.43f, 147), Ease.Linear)
                        .Key(9, At(0, 0.04f, -3, -6, 0.5f, -0.52f, -0.03f, 1.33f, 114), Ease.Linear)
                        .Key(11, At(0, 0.01f, -5, -11, 0.53f, -0.58f, 0.25f, 1.16f, 48), Ease.Linear)
                        .Key(12, At(0, -0.01f, -7, -15, 0.5f, -0.62f, 0.53f, 0.96f, 1), Ease.Linear)
                        .Key(13, At(0.3f, 0, -18, -42, 0.47f, -0.65f, 0.03f, 0.55f, -37), Ease.Linear)
                        .Key(14, At(0.3f, 0, -19, -44, 0.45f, -0.67f, -0.07f, 0.55f, -35), Ease.Linear)
                        .Key(17, At(0, 0.01f, -10, -24, 0.44f, -0.68f, -0.05f, 0.47f, -35), Ease.Linear)
                        .Key(21, At(0, 0.03f, -10, -24, 0.43f, -0.69f, 0.14f, 0.42f, -23), Ease.Linear)
                        .Key(26, At(0, 0.05f, -10, -23, 0.43f, -0.69f, 0.44f, 0.96f, 40), Ease.Linear)
                        .Key(32, At(0, 0, -6, -14, 0.52f, -0.63f, 0.11f, 1.1f, 97), Ease.Linear)
                        .Key(36, Guard(), Ease.InOutQuad);
                    break;
                case "cleaver.hack2":
                    m
                        .Key(3, At(0, 0.2f, -6, -13, 0.34f, -0.1f, 0.33f, 1.28f, -99), Ease.OutQuad)
                        .Key(6, At(0, 0.19f, -6, -14, 0.34f, 0.23f, 0.17f, 1.33f, -125), Ease.Linear)
                        .Key(10, At(0, 0.18f, -5, -12, 0.39f, 0.07f, -0.08f, 1.29f, -119), Ease.Linear)
                        .Key(11, At(0, 0.18f, -5, -12, 0.39f, 0.07f, -0.08f, 1.29f, -119), Ease.Linear)
                        .Key(13, At(0, 0.23f, -1, -3, 0.34f, 0.02f, -0.03f, 0.77f, -21), Ease.Linear)
                        .Key(14, At(0.3f, 0.24f, -9, -21, 0.33f, 0.01f, 0.07f, 0.81f, 15), Ease.Linear)
                        .Key(15, At(0, 0.26f, 2, 5, 0.32f, 0.01f, 0.4f, 1.37f, 77), Ease.Linear)
                        .Key(16, At(0, 0.26f, 2, 6, 0.32f, 0, 0.17f, 1.51f, 98), Ease.Linear)
                        .Key(19, At(0, 0.27f, 2, 5, 0.31f, 0, 0, 1.62f, 109), Ease.Linear)
                        .Key(23, At(0, 0.28f, 0, 1, 0.31f, -0.01f, -0.21f, 1.77f, 119), Ease.Linear)
                        .Key(29, At(0, 0.23f, -1, -3, 0.31f, -0.01f, -0.11f, 1.55f, 128), Ease.Linear)
                        .Key(35, At(0, 0.05f, -3, -7, 0.24f, -0.03f, 0.01f, 1.2f, 133), Ease.Linear)
                        .Key(40, Guard(), Ease.InOutQuad);
                    break;
                case "cleaver.stepHack":
                    m
                        .Key(4, At(0, 0.16f, 1, 3, 0.21f, -0.47f, -0.23f, 1.34f, 135), Ease.OutQuad)
                        .Key(8, At(0, 0.09f, 1, 3, 0.35f, -0.33f, -0.28f, 1.33f, 151).FootN(0.35f, 0.24f), Ease.Linear)
                        .Key(12, At(0, 0.07f, 1, 1, 0.53f, -0.43f, -0.25f, 1.26f, 156).FootN(0.53f, 0.27f), Ease.Linear)
                        .Key(14, At(0, 0.03f, -2, -5, 0.71f, -0.45f, -0.14f, 1.08f, 120).FootN(0.71f, 0.22f), Ease.Linear)
                        .Key(16, At(0, 0, -4, -10, 0.71f, -0.47f, 0, 0.93f, 49), Ease.Linear)
                        .Key(17, At(0, -0.06f, -6, -14, 0.69f, -0.49f, 0.29f, 0.79f, -1), Ease.Linear)
                        .Key(18, At(0, -0.05f, -8, -19, 0.66f, -0.52f, 0.29f, 0.8f, -39), Ease.Linear)
                        .Key(19, At(0, -0.06f, -8, -19, 0.63f, -0.55f, 0.16f, 0.82f, -42), Ease.Linear)
                        .Key(22, At(0, -0.06f, -8, -19, 0.59f, -0.59f, 0.1f, 0.84f, -43), Ease.Linear)
                        .Key(27, At(0, -0.07f, -8, -20, 0.52f, -0.66f, 0.05f, 0.85f, -41), Ease.Linear)
                        .Key(34, At(0, -0.04f, -8, -20, 0.5f, -0.68f, 0.05f, 0.87f, 1), Ease.Linear)
                        .Key(41, At(0, -0.04f, -7, -16, 0.22f, -0.34f, 0.14f, 0.99f, 91).FootN(0.22f, 0.23f).FootF(-0.34f, 0.21f, -20f), Ease.Linear)
                        .Key(46, Guard(), Ease.InOutQuad);
                    break;
                case "cleaver.lowHack":
                    m
                        .Key(3, At(0, -0.22f, -6, -14, 0.59f, -0.62f, -0.13f, 0.74f, 121), Ease.OutQuad)
                        .Key(6, At(0, -0.18f, -6, -13, 0.5f, -0.46f, -0.08f, 0.9f, 133), Ease.Linear)
                        .Key(9, At(0, -0.15f, -5, -12, 0.54f, -0.43f, 0.14f, 0.92f, 141), Ease.Linear)
                        .Key(10, At(0, -0.15f, -5, -12, 0.61f, -0.48f, 0.22f, 0.9f, 119), Ease.Linear)
                        .Key(12, At(0, -0.14f, -5, -11, 0.58f, -0.56f, 0.46f, 0.88f, 18), Ease.Linear)
                        .Key(13, At(0, -0.16f, -4, -10, 0.55f, -0.59f, 0.49f, 0.85f, -13), Ease.Linear)
                        .Key(14, At(0, -0.2f, -4, -10, 0.52f, -0.62f, 0.09f, 0.78f, -39), Ease.Linear)
                        .Key(15, At(0, -0.21f, -6, -14, 0.5f, -0.64f, 0.09f, 0.76f, -37), Ease.Linear)
                        .Key(18, At(0, -0.21f, -7, -17, 0.48f, -0.66f, 0.17f, 0.71f, -33), Ease.Linear)
                        .Key(23, At(0, -0.24f, -9, -21, 0.46f, -0.68f, 0.46f, 0.45f, -19), Ease.Linear)
                        .Key(29, At(0, -0.29f, -7, -16, 0.46f, -0.68f, 0.17f, 0.73f, 62), Ease.Linear)
                        .Key(35, At(0, -0.23f, -6, -13, 0.52f, -0.64f, 0.09f, 0.84f, 94), Ease.Linear)
                        .Key(40, Guard(), Ease.InOutQuad);
                    break;
                case "cleaver.hew":
                    m
                        .Key(5, At(0, 0.18f, 8, 19, 0.3f, -0.74f, -0.78f, 0.87f, 123), Ease.OutQuad)
                        .Key(9, At(0, 0.33f, 3, 8, 0.64f, -0.63f, -0.94f, 1.48f, 140).FootN(0.64f, 0.55f), Ease.Linear)
                        .Key(15, At(0, 0.34f, 3, 8, 0.75f, -0.6f, -0.91f, 1.54f, 150).FootN(0.75f, 0.66f).FootF(-0.6f, 0.23f, -20f), Ease.Linear)
                        .Key(18, At(0, 0.22f, -1, -2, 0.67f, -0.49f, 0.25f, 1.47f, 81).FootN(0.67f, 0.32f), Ease.Linear)
                        .Key(20, At(0, 0.15f, -6, -13, 0.56f, -0.39f, 1.1f, 1.16f, 29).FootN(0.56f, 0.2f), Ease.Linear)
                        .Key(21, At(0.24f, 0.08f, -17, -41, 0.47f, -0.41f, 1, 0.91f, -5), Ease.Linear)
                        .Key(22, At(0.3f, 0.07f, -19, -45, 0.44f, -0.44f, 0.96f, 0.3f, -19), Ease.Linear)
                        .Key(23, At(0.3f, 0.09f, -19, -45, 0.4f, -0.48f, 0.78f, 0.25f, -16), Ease.Linear)
                        .Key(24, At(0.3f, 0.1f, -19, -45, 0.38f, -0.5f, 0.78f, 0.25f, -15), Ease.Linear)
                        .Key(25, At(0.3f, 0.1f, -19, -45, 0.37f, -0.51f, 0.77f, 0.25f, -16), Ease.Linear)
                        .Key(28, At(0, 0.1f, -10, -24, 0.34f, -0.54f, 0.87f, 0.27f, -15), Ease.Linear)
                        .Key(34, At(0, 0.1f, -10, -24, 0.31f, -0.57f, 0.88f, 0.28f, -16), Ease.Linear)
                        .Key(41, At(0, 0.11f, -10, -24, 0.31f, -0.57f, 0.91f, 0.32f, -20), Ease.Linear)
                        .Key(48, At(0, 0.07f, -10, -24, 0.13f, -0.33f, 0.92f, 0.55f, 3), Ease.Linear)
                        .Key(54, Guard(), Ease.InOutQuad);
                    break;
                case "cleaver.kick":
                    m
                        .Key(3, At(0, 0.17f, 1, 2, 0.54f, -0.64f, -0.01f, 1.26f, 111), Ease.OutQuad)
                        .Key(5, At(0, 0.19f, 3, 6, 0.42f, -0.42f, -0.05f, 1.25f, 113).FootF(-0.42f, 0.2f, -20f), Ease.Linear)
                        .Key(8, At(0, 0.21f, 3, 7, 0.31f, 0.28f, -0.11f, 1.27f, 115).FootN(0.31f, 0.45f), Ease.Linear)
                        .Key(9, At(0, 0.21f, 3, 6, 0.82f, 0.22f, -0.15f, 1.26f, 117).FootN(0.82f, 0.71f), Ease.Linear)
                        .Key(11, At(0, 0.21f, 2, 6, 0.98f, 0.16f, -0.2f, 1.25f, 120).FootN(0.98f, 1.17f), Ease.Linear)
                        .Key(12, At(0.34f, 0.21f, 3, 6, 0.94f, 0.11f, -0.23f, 1.24f, 121).FootF(0.11f, 0.13f).FootN(0.93f, 1.31f, 100f), Ease.Linear)
                        .Key(13, At(0.34f, 0.21f, 2, 4, 1.02f, 0.07f, -0.21f, 1.27f, 117).FootF(0.07f, 0.13f).FootN(1.01f, 1.06f, 100f), Ease.Linear)
                        .Key(14, At(0.34f, 0.21f, 1, 3, 0.97f, 0.06f, -0.18f, 1.31f, 115).FootF(0.06f, 0.13f).FootN(0.96f, 0.73f, 100f), Ease.Linear)
                        .Key(17, At(0, 0.22f, 1, 2, 0.71f, 0.06f, -0.15f, 1.33f, 114).FootN(0.71f, 0.54f), Ease.Linear)
                        .Key(20, At(0, 0.24f, 0, 0, 0.08f, 0.06f, -0.09f, 1.35f, 112).FootN(0.08f, 0.25f), Ease.Linear)
                        .Key(26, At(0, 0.21f, -1, -2, 0.06f, -0.49f, -0.05f, 1.34f, 110), Ease.Linear)
                        .Key(31, At(0, 0.08f, -2, -5, 0.28f, -0.52f, -0.03f, 1.23f, 109), Ease.Linear)
                        .Key(35, Guard(), Ease.InOutQuad);
                    break;
                case "cleaver.pushKick":
                    m
                        .Key(3, At(0, 0.24f, 5, 11, 0.31f, -0.25f, -0.2f, 1.33f, 113), Ease.OutQuad)
                        .Key(6, At(0, 0.27f, 9, 21, 0.29f, 0.08f, -0.28f, 1.24f, 117), Ease.Linear)
                        .Key(9, At(0, 0.29f, 9, 21, 0.5f, -0.05f, -0.31f, 1.18f, 121).FootN(0.5f, 0.35f), Ease.Linear)
                        .Key(10, At(0, 0.31f, 9, 21, 0.64f, -0.09f, -0.42f, 0.94f, 126).FootN(0.64f, 0.53f), Ease.Linear)
                        .Key(12, At(0, 0.38f, 9, 21, 0.86f, -0.17f, -0.55f, 0.9f, 139).FootN(0.86f, 1.02f), Ease.Linear)
                        .Key(13, At(0.34f, 0.39f, 9, 21, 0.96f, -0.21f, -0.54f, 0.89f, 141).FootF(-0.21f, 0.13f).FootN(0.95f, 1.17f, 100f), Ease.Linear)
                        .Key(14, At(0.34f, 0.36f, 9, 21, 0.83f, -0.24f, -0.37f, 0.83f, 135).FootF(-0.24f, 0.13f).FootN(0.82f, 1.21f, 100f), Ease.Linear)
                        .Key(15, At(0.34f, 0.33f, 9, 21, 0.71f, -0.26f, -0.36f, 0.84f, 129).FootF(-0.26f, 0.13f).FootN(0.7f, 0.8f, 100f), Ease.Linear)
                        .Key(18, At(0, 0.29f, 9, 21, 0.63f, -0.28f, -0.32f, 0.86f, 124).FootN(0.63f, 0.55f), Ease.Linear)
                        .Key(23, At(0, 0.25f, 9, 21, 0.38f, -0.3f, -0.26f, 1.17f, 119), Ease.Linear)
                        .Key(29, At(0, 0.18f, -3, -7, 0.25f, -0.3f, -0.01f, 1.29f, 111), Ease.Linear)
                        .Key(35, At(0, 0.07f, -4, -9, 0.4f, -0.41f, 0.01f, 1.2f, 109), Ease.Linear)
                        .Key(40, Guard(), Ease.InOutQuad);
                    break;
                case "cleaver.airChop":
                    m
                        .Key(3, At(0, -0.01f, 6, 14, -0.55f, -0.65f, -0.03f, 1.46f, 129).LegN(68f, -98f).LegF(48f, -90f), Ease.OutQuad)
                        .Key(4, At(0, -0.01f, 6, 14, -0.55f, -0.65f, -0.03f, 1.46f, 129).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(7, At(0, -0.21f, 5, 12, -0.48f, -0.76f, -0.09f, 1.32f, 145).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(9, At(0, 0.14f, -1, -2, 0.04f, -0.68f, 0.22f, 1.49f, 47).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(10, At(0, 0.21f, -4, -8, 0.39f, -0.54f, 0.35f, 1.42f, -1).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(11, At(0, 0.18f, -4, -10, 0.58f, -0.38f, 0.42f, 1.24f, -22).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(12, At(0, 0.18f, -5, -11, 0.67f, -0.16f, 0.55f, 0.91f, -38).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(13, At(0.09f, 0.18f, -9, -21, 0.74f, 0.06f, 0.37f, 0.64f, -45).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(14, At(0.09f, 0.18f, -9, -21, 0.74f, 0.06f, 0.37f, 0.64f, -45).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(15, At(0.3f, 0.05f, -17, -40, 0.73f, -0.01f, 0.12f, 0.53f, -37).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(16, At(0.3f, -0.05f, -19, -45, 0.66f, -0.11f, -0.05f, 0.48f, -28).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(19, At(0, -0.26f, -10, -24, 0.47f, -0.13f, -0.24f, 0.41f, -21).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(22, At(0, -0.28f, -6, -15, 0.25f, -0.17f, -0.35f, 0.47f, 12).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(27, At(0, -0.15f, -6, -15, 0.17f, -0.2f, -0.28f, 0.48f, 48).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(32, At(0, 0.1f, -5, -12, 0.64f, -0.48f, 0.16f, 0.61f, 88).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(36, Guard(), Ease.InOutQuad);
                    break;
            }
        }

        /// <summary>How far each move carries him, by the one plan that also puts his feet on the deck in the drawings (Tools/kage_combat/plant_feet.py): the foot he stands on stays where it is.</summary>
        void TakeSteps()
        {
            Way(chop, 0, 0.1f, 0.6f, 0.6f, 3.9f, 3.9f, 7.4f, 11.7f, 11.7f, 18.5f, 18.5f, 18.5f, 31.3f, 36.2f, 40, 42.4f, 44.3f, 45.1f, 45.1f, 47.7f, 47.7f, 49, 50.1f, 50.1f, 50.8f, 50.8f, 50.8f, 51.6f, 51.8f, 52);
            Way(poll, 0, 0, -0.6f, -0.9f, -0.9f, -0.7f, 0.4f, 2.7f, 2.7f, 2.7f, 12.4f, 19, 19, 26, 26, 38, 41.3f, 44, 46.2f, 46.2f, 48.3f, 49.7f, 49.7f, 51, 51, 52.9f, 52.9f, 53.6f, 54.2f, 54.2f, 54.2f, 54.9f, 55);
            Way(hew, 0, 0, 0, 1.2f, 1.2f, 2.9f, 5.7f, 9.3f, 9.3f, 9.3f, 17.8f, 22.6f, 22.6f, 27.5f, 32.4f, 32.4f, 32.4f, 42.4f, 47.2f, 51.8f, 56, 58.5f, 60.9f, 63, 64.9f, 66.4f, 66.4f, 68.7f, 69.6f, 69.6f, 70.3f, 70.3f, 70.3f, 71.3f, 71.6f, 71.7f, 71.7f, 71.9f, 71.9f, 71.9f, 72);
            Way(hook, 0, 0.1f, 0.1f, 0.1f, 1.9f, 3.7f, 5.8f, 8.1f, 8.1f, 8.1f, 13.9f, 17.5f, 17.5f, 21.8f, 24.9f, 24.9f, 29.3f, 30, 30, 30, 30, 30, 30, 30, 30, 30, 29.4f, 27.6f, 27.6f, 25.5f, 23.2f, 20.9f, 18.7f, 17.2f, 17.2f, 17.2f, 15.1f, 14.3f, 13.7f, 13.7f, 13.7f, 13.1f, 13);
            Way(cleave, 0, 0, 0, 0.4f, 1.1f, 1.1f, 2.3f, 2.3f, 5.3f, 7.3f, 7.3f, 10.6f, 10.6f, 15, 15, 15, 26.9f, 32.5f, 37.7f, 42, 44.3f, 46.2f, 47.8f, 49.2f, 51.2f, 51.2f, 51.2f, 53, 53.7f, 53.7f, 54.3f, 54.3f, 55.2f, 55.2f, 55.5f, 55.8f, 55.8f, 55.9f, 56);
            Way(check, 0, 0.2f, 1.4f, 1.4f, 1.4f, 8.7f, 14.6f, 20.9f, 20.9f, 27.4f, 27.4f, 38, 39.8f, 42.3f, 43.1f, 44.1f, 44.1f, 44.8f, 45.5f, 45.5f, 46.4f, 46.4f, 46.6f, 46.8f, 46.9f, 46.9f, 46.9f, 47);
            Way(reap, 0, -0.2f, -0.2f, -0.2f, 9.7f, 19.1f, 19.1f, 30.1f, 42.5f, 42.5f, 57.6f, 63.3f, 68.5f, 68.5f, 74.7f, 74.7f, 84, 85.6f, 87.8f, 88.5f, 89.5f, 89.5f, 89.9f, 89.9f, 89.9f, 90);
            Way(rise, 0, 0.2f, 0.9f, 0.9f, 0.9f, 3.8f, 3.8f, 6.1f, 9.3f, 9.3f, 15.3f, 18.6f, 22, 22, 27.2f, 27.2f, 38, 41.2f, 44.6f, 47.7f, 50.4f, 53.9f, 53.9f, 56.1f, 58.1f, 58.1f, 58.1f, 60.9f, 61.8f, 61.8f, 62.5f, 63, 63, 63, 63.3f, 63.3f, 63.3f, 63.2f, 63.1f, 63.1f, 63.1f, 63);
            Way(drop, 0, 0, 0, 0, 0, 1.7f, 6.4f, 13.8f, 13.8f, 13.8f, 39, 56.5f, 56.5f, 75, 93.7f, 93.7f, 93.7f, 126.6f, 126.6f, 139, 147.1f, 150);
            Way(hack, 0, 0.5f, 2.4f, 2.4f, 2.4f, 11.3f, 17.1f, 23.1f, 23.1f, 29.1f, 29.1f, 39, 41.4f, 43, 43.9f, 43.9f, 44.7f, 44.7f, 44.7f, 45.7f, 46, 46.1f, 46.1f, 46.1f, 46.1f, 46.1f, 46);
            Way(hack2, 0, 1.5f, 1.5f, 1.5f, 11.3f, 16.1f, 20.9f, 20.9f, 25.5f, 25.5f, 32.4f, 35, 36.9f, 38, 38.5f, 38.9f, 39, 39, 39.6f, 39.6f, 39.8f, 40);
            Way(stepHack, 0, 3, 3, 3, 38.1f, 60.3f, 60.3f, 80.2f, 91.8f, 91.8f, 99.8f, 101.8f, 103.2f, 103.2f, 104.6f, 104.6f, 108, 110.1f, 112.5f, 115.2f, 115.2f, 118.4f, 121.1f, 121.1f, 121.1f, 124, 125, 125.7f, 125.7f, 125.7f, 126.7f, 126.9f, 127);
            Way(lowHack, 0, 0.5f, 0.5f, 0.5f, 6.2f, 11.1f, 11.1f, 16.7f, 22.4f, 22.4f, 30.9f, 34.7f, 38, 40.4f, 42.2f, 43.4f, 43.4f, 43.4f, 45.3f, 45.9f, 45.9f, 46.3f, 46.6f, 46.6f, 46.6f, 46.9f, 47);
            Way(groundHew, 0, 0, 0, 1.2f, 1.2f, 2.9f, 5.7f, 9.3f, 9.3f, 9.3f, 17.8f, 22.6f, 22.6f, 27.5f, 32.4f, 32.4f, 32.4f, 42.4f, 47.2f, 51.8f, 56, 58.5f, 60.9f, 63, 64.9f, 66.4f, 66.4f, 68.6f, 69.5f, 69.5f, 70.2f, 70.2f, 71.2f, 71.2f, 71.4f, 71.7f, 71.8f, 71.9f, 71.9f, 72);
            Way(kick, 0, 2.1f, 7.2f, 7.2f, 7.2f, 19.9f, 26.8f, 33.5f, 33.5f, 40, 40, 51, 53.7f, 55.2f, 55.9f, 55.9f, 56);
            Way(pushKick, 0, 4.8f, 4.8f, 4.8f, 22.4f, 29.7f, 29.7f, 36.4f, 42.7f, 42.7f, 51.5f, 55.4f, 59, 61.7f, 63.5f, 64.8f, 64.8f, 64.8f, 66.6f, 67.1f, 67.1f, 67.5f, 67.8f, 67.8f, 67.8f, 68);
            Way(lowKick, 0, 0, 1.1f, 4, 8.3f, 13.3f, 18.7f, 23.7f, 28, 30.9f, 32, 19, 13.9f, 17.4f, 19.7f, 22.6f, 22.6f, 22.6f, 22.6f, 22.6f, 22.6f, 22.6f, 22.6f, 22.6f, 22.6f, 22.6f, 22.6f, 19.9f, 17.4f);
        }

        /// <summary>Along the haft to whoever would not come, as far as the axe can be thrown. It ends at arm's length from him (<c>Fighter.HaulStep</c>).</summary>
        static void StepIn(MoveDef m) => Way(m, 0, 0.3f, 0.3f, 0.3f, 27.7f, 52.5f, 70.7f, 70.7f, 106.3f, 106.3f, 128.2f, 142.1f, 144.7f, 145);

        /// <summary>Centimetres he has come by each frame, from the first on.</summary>
        static void Way(MoveDef m, params float[] cm)
        {
            m.motions.Clear();
            for (int i = 0; i < cm.Length; i++) m.Move(i + 1, i + 1, (cm[i] - (i > 0 ? cm[i - 1] : 0f)) * .6f);
            m.Move(cm.Length + 1, cm.Length + 1, 0f);
        }
    }
}
