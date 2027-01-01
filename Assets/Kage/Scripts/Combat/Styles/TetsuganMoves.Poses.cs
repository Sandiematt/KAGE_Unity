using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The poses and the steps of Tetsugan's moves, taken from the drawings: on each of these frames the lead hand, and the end of the stone (or the butt, or the boot) that lands, are where the drawing
    /// has them, and so are his hips and his feet. A clip that is drawn again needs its lines solved again.
    /// </summary>
    public sealed partial class TetsuganMoves
    {
        /// <summary>His stance: a low wide squat, the stone on his rear shoulder.</summary>
        static Pose Guard() => At(0, -0.15f, -2, -6, 0.66f, -0.64f, 0.06f, 1.01f, 126);

        /// <summary>Hips and their lean, chest, front and rear foot, the wrist of the lead hand, and the line of the stone.</summary>
        static Pose At(float hx, float hy, float lean, float chest, float front, float back, float x, float y, float stone) =>
            new Pose().Hip(hx, hy, lean).Chest(chest).Head(-(lean + chest) * 0.5f).Feet(front, back).HandF(x, y).Blade(stone).Grip();

        /// <summary>The poses of <paramref name="m"/> by its id.</summary>
        static void Pose(MoveDef m)
        {
            m.keys.Clear();
            switch (m.id)
            {
                case "tetsugan.check":
                    m
                        .Key(4, At(0, 0.06f, -1, -2, 0.57f, -0.4f, -0.75f, 1.14f, 127), Ease.OutQuad)
                        .Key(7, At(0, 0.05f, 0, 0, 0.47f, -0.35f, -1.03f, 1.19f, 150), Ease.Linear)
                        .Key(11, At(0, 0.12f, 1, 2, 0.46f, -0.32f, -1.09f, 1.18f, 163), Ease.Linear)
                        .Key(13, At(0, 0.09f, 0, 0, 0.42f, -0.38f, -1.01f, 1.06f, 167), Ease.Linear)
                        .Key(15, At(0, -0.04f, -2, -4, 0.37f, -0.48f, -0.05f, 0.87f, 24), Ease.Linear)
                        .Key(16, At(0.27f, -0.17f, -11, -26, 0.28f, -0.4f, 0.81f, 0.36f, 6), Ease.Linear)
                        .Key(17, At(0, -0.27f, -7, -16, 0.2f, -0.43f, 0.19f, 0.71f, -2), Ease.Linear)
                        .Key(18, At(0, -0.3f, -8, -19, 0.16f, -0.48f, 0.01f, 0.76f, -6), Ease.Linear)
                        .Key(21, At(0, -0.32f, -9, -20, 0.14f, -0.51f, -0.04f, 0.75f, -7), Ease.Linear)
                        .Key(26, At(0, -0.31f, -9, -20, 0.13f, -0.53f, -0.06f, 0.65f, -5), Ease.Linear)
                        .Key(33, At(0, -0.15f, -6, -13, 0.24f, -0.44f, 0.07f, 0.71f, 5), Ease.Linear)
                        .Key(40, At(0, 0.07f, -2, -4, 0.44f, -0.44f, 0.4f, 1.07f, 52), Ease.Linear)
                        .Key(46, Guard(), Ease.InOutQuad);
                    break;
                case "tetsugan.sweep":
                    m
                        .Key(4, At(0, 0.01f, 3, 7, -0.34f, -0.68f, -0.46f, 0.66f, -158), Ease.OutQuad)
                        .Key(8, At(0, -0.01f, 3, 7, 0.18f, -0.35f, -0.79f, 0.69f, -165), Ease.Linear)
                        .Key(13, At(0, 0.1f, 3, 8, 0.52f, -0.35f, -0.82f, 0.78f, -162).FootN(0.52f, 0.3f), Ease.Linear)
                        .Key(15, At(0, 0.08f, 4, 10, 0.59f, -0.41f, -0.82f, 0.78f, -165).FootN(0.59f, 0.25f), Ease.Linear)
                        .Key(17, At(0, -0.09f, 3, 6, 0.45f, -0.5f, 0.29f, 1.05f, 16), Ease.Linear)
                        .Key(18, At(0.09f, -0.16f, -1, -3, 0.38f, -0.53f, 0.95f, 0.88f, 20), Ease.Linear)
                        .Key(19, At(0, -0.18f, -5, -12, 0.34f, -0.59f, 0.05f, 0.97f, 29), Ease.Linear)
                        .Key(20, At(0, -0.18f, -7, -17, 0.32f, -0.62f, -0.07f, 0.96f, 30), Ease.Linear)
                        .Key(21, At(0, -0.19f, -10, -23, 0.31f, -0.65f, -0.16f, 0.91f, 29), Ease.Linear)
                        .Key(24, At(0, -0.21f, -10, -24, 0.29f, -0.68f, -0.17f, 0.87f, 26), Ease.Linear)
                        .Key(30, At(0, -0.2f, -8, -19, 0.33f, -0.61f, -0.13f, 0.83f, 22), Ease.Linear)
                        .Key(37, At(0, -0.02f, -1, -3, 0.39f, -0.27f, -0.18f, 0.63f, 24), Ease.Linear)
                        .Key(44, At(0, 0.13f, 0, -1, 0.04f, -0.06f, -0.05f, 0.79f, 56).FootF(-0.06f, 0.21f, -20f), Ease.Linear)
                        .Key(50, Guard(), Ease.InOutQuad);
                    break;
                case "tetsugan.drop":
                    m
                        .Key(5, At(0, 0.27f, 5, 11, 0.25f, -0.34f, -0.35f, 1.92f, 138), Ease.OutQuad)
                        .Key(10, At(0, 0.28f, 6, 15, 0.33f, -0.42f, -0.47f, 1.67f, 153), Ease.Linear)
                        .Key(15, At(0, 0.31f, 7, 17, 0.39f, -0.46f, -0.47f, 1.67f, 161).FootN(0.39f, 0.25f), Ease.Linear)
                        .Key(19, At(0, 0.2f, 0, -1, 0.5f, -0.49f, 0.18f, 1.81f, 91).FootN(0.5f, 0.22f), Ease.Linear)
                        .Key(21, At(0, 0.03f, -6, -15, 0.53f, -0.39f, 0.66f, 1.36f, 38), Ease.Linear)
                        .Key(22, At(0.12f, -0.09f, -14, -32, 0.51f, -0.34f, 1.07f, 0.57f, 6), Ease.Linear)
                        .Key(23, At(0.3f, -0.12f, -19, -45, 0.49f, -0.31f, 0.88f, 0.13f, -12).FootN(0.49f, 0.2f), Ease.Linear)
                        .Key(24, At(0.3f, -0.1f, -19, -45, 0.46f, -0.32f, 0.7f, -0.01f, -1), Ease.Linear)
                        .Key(25, At(0.3f, -0.09f, -19, -45, 0.45f, -0.34f, 0.7f, 0, -2), Ease.Linear)
                        .Key(26, At(0.3f, -0.09f, -19, -45, 0.44f, -0.34f, 0.7f, 0, -3), Ease.Linear)
                        .Key(29, At(0, -0.08f, -10, -24, 0.42f, -0.37f, 0.79f, 0.01f, -3), Ease.Linear)
                        .Key(36, At(0, -0.09f, -10, -24, 0.38f, -0.4f, 0.78f, 0.04f, -5), Ease.Linear)
                        .Key(44, At(0, -0.08f, -10, -24, 0.38f, -0.4f, 0.79f, 0.07f, -8), Ease.Linear)
                        .Key(52, At(0, -0.04f, -9, -22, 0.55f, -0.44f, 0.87f, 0.61f, 35), Ease.Linear)
                        .Key(58, Guard(), Ease.InOutQuad);
                    break;
                case "tetsugan.drive":
                    m
                        .Key(4, At(0, 0.29f, -4, -8, 0.45f, -0.55f, 0.29f, 1.52f, 90), Ease.OutQuad)
                        .Key(8, At(0, 0.2f, -5, -12, 0.49f, -0.6f, 0.41f, 1.38f, 51), Ease.Linear)
                        .Key(13, At(0, 0.17f, -8, -18, 0.68f, -0.69f, 0.36f, 1.2f, 36).FootN(0.68f, 0.34f).FootF(-0.69f, 0.22f, -20f), Ease.Linear)
                        .Key(15, At(0, 0.08f, -10, -22, 0.78f, -0.73f, 0.37f, 1.04f, 29).FootN(0.78f, 0.34f).FootF(-0.73f, 0.2f, -20f), Ease.Linear)
                        .Key(17, At(0, -0.17f, -10, -24, 0.6f, -0.97f, 0.88f, 0.49f, 7).FootN(0.6f, 0.22f), Ease.Linear)
                        .Key(18, At(0.12f, -0.17f, -14, -32, 0.46f, -1.02f, 0.93f, 0.39f, 2).FootN(0.46f, 0.2f), Ease.Linear)
                        .Key(19, At(0.18f, -0.15f, -16, -36, 0.36f, -1.01f, 0.74f, 0.58f, 1), Ease.Linear)
                        .Key(20, At(0.12f, -0.11f, -14, -32, 0.04f, -0.97f, 0.62f, 0.45f, 0), Ease.Linear)
                        .Key(21, At(0.09f, -0.12f, -13, -30, -0.04f, -0.94f, 0.59f, 0.35f, 0), Ease.Linear)
                        .Key(22, At(0.09f, -0.13f, -13, -30, -0.11f, -0.88f, 0.54f, 0.34f, 0), Ease.Linear)
                        .Key(25, At(0, -0.14f, -10, -24, -0.21f, -0.75f, 0.58f, 0.33f, 0), Ease.Linear)
                        .Key(31, At(0, -0.22f, -9, -20, -0.3f, -0.45f, 0.56f, 0.3f, 4), Ease.Linear)
                        .Key(38, At(0, 0.05f, -10, -24, 0.13f, -0.3f, 0.41f, 0.88f, 20).FootN(0.13f, 0.39f).FootF(-0.3f, 0.26f, -20f), Ease.Linear)
                        .Key(46, At(0, 0.02f, -10, -24, -0.12f, -0.27f, 0.27f, 0.97f, 80).FootN(-0.12f, 0.22f).FootF(-0.27f, 0.3f, -20f), Ease.Linear)
                        .Key(52, Guard(), Ease.InOutQuad);
                    break;
                case "tetsugan.shove":
                    m
                        .Key(3, At(0, -0.1f, 3, 8, 0.5f, -0.42f, 0.01f, 1.03f, 12), Ease.OutQuad)
                        .Key(4, At(0, -0.08f, 5, 11, 0.51f, -0.41f, 0.08f, 1.03f, 10), Ease.Linear)
                        .Key(5, At(0, -0.03f, 4, 9, 0.52f, -0.4f, 0.24f, 1.05f, 9).FootN(0.52f, 0.27f).FootF(-0.4f, 0.26f, -20f), Ease.Linear)
                        .Key(6, At(0, -0.03f, 4, 9, 0.52f, -0.4f, 0.24f, 1.05f, 9).FootN(0.52f, 0.27f).FootF(-0.4f, 0.26f, -20f), Ease.Linear)
                        .Key(7, At(0, -0.13f, -2, -4, 0.36f, -0.55f, 0.93f, 0.7f, 5), Ease.Linear)
                        .Key(8, At(0.15f, -0.2f, -14, -33, 0.16f, -0.75f, 1.06f, 0.57f, 2), Ease.Linear)
                        .Key(9, At(0.18f, -0.22f, -16, -36, 0.11f, -0.8f, 1.15f, 0.47f, 0), Ease.Linear)
                        .Key(10, At(0.18f, -0.23f, -16, -36, 0.1f, -0.81f, 1.17f, 0.43f, 0), Ease.Linear)
                        .Key(11, At(0.18f, -0.23f, -16, -36, 0.1f, -0.81f, 0.9f, 0.65f, 0), Ease.Linear)
                        .Key(14, At(0, -0.23f, -10, -24, 0.11f, -0.8f, 1.2f, 0.51f, 0), Ease.Linear)
                        .Key(20, At(0, -0.17f, -10, -24, 0.15f, -0.76f, 1.2f, 0.6f, 3), Ease.Linear)
                        .Key(27, At(0, -0.01f, -8, -20, 0.25f, -0.66f, 1.16f, 1.08f, 35), Ease.Linear)
                        .Key(34, At(0, 0.02f, -7, -15, 0.42f, -0.59f, 0.55f, 1.25f, 99), Ease.Linear)
                        .Key(40, Guard(), Ease.InOutQuad);
                    break;
                case "tetsugan.barrel":
                    m
                        .Key(4, At(0, 0.18f, 1, 3, 0.01f, -0.11f, 0.12f, 1.45f, 130), Ease.OutQuad)
                        .Key(8, At(0, 0.15f, 0, 0, 0.43f, -0.46f, -0.28f, 1.47f, 167), Ease.Linear)
                        .Key(12, At(0, 0.21f, 1, 2, 0.39f, -0.53f, -0.35f, 1.48f, 175), Ease.Linear)
                        .Key(14, At(0, 0.12f, 3, 7, 0.26f, -0.71f, -0.41f, 1.24f, -173), Ease.Linear)
                        .Key(16, At(0, -0.04f, 1, 2, 0.21f, -0.75f, 0.18f, 0.47f, -27), Ease.Linear)
                        .Key(17, At(0.3f, -0.14f, -12, -28, 0.25f, -0.71f, 0.54f, 0.2f, -17), Ease.Linear)
                        .Key(18, At(0.3f, -0.18f, -15, -34, 0.27f, -0.69f, 0.54f, 0.14f, -14), Ease.Linear)
                        .Key(19, At(0.3f, -0.19f, -15, -36, 0.28f, -0.69f, 0.51f, 0.13f, -14), Ease.Linear)
                        .Key(20, At(0.3f, -0.2f, -16, -38, 0.3f, -0.67f, 0.47f, 0.15f, -16), Ease.Linear)
                        .Key(23, At(0, -0.2f, -8, -18, 0.31f, -0.65f, 0.6f, 0.15f, -18), Ease.Linear)
                        .Key(28, At(0, -0.18f, -7, -17, 0.34f, -0.62f, 0.55f, 0.25f, -15), Ease.Linear)
                        .Key(35, At(0, -0.04f, -5, -13, 0.45f, -0.52f, 0.46f, 0.59f, 0), Ease.Linear)
                        .Key(42, At(0, 0.11f, -4, -9, 0.56f, -0.23f, 0.15f, 1.21f, 66), Ease.Linear)
                        .Key(48, Guard(), Ease.InOutQuad);
                    break;
                case "tetsugan.heave":
                    m
                        .Key(4, At(0, 0.11f, 1, 2, 0.46f, -0.36f, -0.06f, 1.2f, 162).FootN(0.46f, 0.2f), Ease.OutQuad)
                        .Key(8, At(0, 0, -2, -4, 0.54f, -0.25f, 0.14f, 0.9f, -166).FootN(0.54f, 0.23f), Ease.Linear)
                        .Key(13, At(0, -0.1f, -3, -7, 0.56f, -0.23f, 0.24f, 0.42f, -153), Ease.Linear)
                        .Key(15, At(0, -0.1f, -2, -6, 0.54f, -0.25f, 0.26f, 0.42f, -148), Ease.Linear)
                        .Key(17, At(0, -0.09f, -1, -1, 0.47f, -0.31f, 0.79f, 0.53f, -39), Ease.Linear)
                        .Key(18, At(0.06f, -0.04f, -2, -4, 0.44f, -0.35f, 0.79f, 0.81f, -10), Ease.Linear)
                        .Key(19, At(0, 0.27f, 3, 6, 0.39f, -0.44f, 0.43f, 1.49f, 38), Ease.Linear)
                        .Key(20, At(0, 0.37f, 4, 8, 0.34f, -0.44f, 0.04f, 1.55f, 54).FootN(0.34f, 0.21f).FootF(-0.44f, 0.22f, -20f), Ease.Linear)
                        .Key(21, At(0, 0.35f, 5, 11, 0.34f, -0.41f, -0.28f, 1.61f, 74), Ease.Linear)
                        .Key(24, At(0, 0.32f, 5, 12, 0.34f, -0.41f, -0.35f, 1.59f, 82), Ease.Linear)
                        .Key(30, At(0, 0.22f, 5, 12, 0.36f, -0.4f, -0.34f, 1.5f, 92), Ease.Linear)
                        .Key(38, At(0, 0.21f, 3, 8, 0.36f, -0.39f, -0.06f, 1.43f, 106), Ease.Linear)
                        .Key(46, At(0, 0.18f, 0, 0, 0.43f, -0.46f, 0.04f, 1.27f, 123), Ease.Linear)
                        .Key(52, Guard(), Ease.InOutQuad);
                    break;
                case "tetsugan.mountain":
                    m
                        .Key(5, At(0, 0.17f, -6, -15, 0.67f, -0.63f, -0.72f, 1.27f, 128).FootN(0.67f, 0.27f), Ease.OutQuad)
                        .Key(10, At(0, 0.44f, 9, 21, 1.04f, 0.2f, -0.94f, 1.43f, 99).FootN(1.04f, 1.22f).FootF(0.2f, 1.02f, -20f), Ease.Linear)
                        .Key(15, At(0, 0.57f, -10, -24, -0.33f, -0.4f, -0.41f, 0.22f, -163).FootN(-0.33f, 1.99f).FootF(-0.4f, 2.14f, -20f), Ease.Linear)
                        .Key(19, At(0, 0.03f, 9, 21, 0.53f, -0.48f, -0.3f, 0.39f, 124).FootN(0.53f, 0.31f).FootF(-0.48f, 0.23f, -20f), Ease.Linear)
                        .Key(21, At(0, 0.13f, -10, -24, -0.08f, -0.29f, 0.4f, 0.57f, 53).FootF(-0.29f, 0.28f, -20f), Ease.Linear)
                        .Key(22, At(0.3f, -0.11f, -19, -45, 0.08f, -0.89f, 0.7f, 0.18f, 2), Ease.Linear)
                        .Key(23, At(0.3f, -0.11f, -19, -45, -0.17f, -0.92f, 0.89f, 0.1f, -5), Ease.Linear)
                        .Key(24, At(0.3f, -0.13f, -19, -45, -0.12f, -1, 0.82f, 0.02f, -4), Ease.Linear)
                        .Key(25, At(0.3f, -0.08f, -19, -45, -0.16f, -1, 0.78f, 0.04f, -7).FootF(-1, 0.28f, -20f), Ease.Linear)
                        .Key(26, At(0.3f, -0.06f, -19, -45, -0.18f, -0.99f, 0.74f, 0.05f, -7).FootF(-0.99f, 0.34f, -20f), Ease.Linear)
                        .Key(29, At(0, -0.05f, -10, -24, -0.22f, -0.96f, 0.79f, 0.06f, -6).FootF(-0.96f, 0.4f, -20f), Ease.Linear)
                        .Key(36, At(0, -0.04f, -10, -24, -0.29f, -0.9f, 0.74f, 0.05f, -6).FootF(-0.9f, 0.49f, -20f), Ease.Linear)
                        .Key(44, At(0, 0.24f, -8, -19, 0.16f, -0.42f, 0.1f, 1.17f, 67), Ease.Linear)
                        .Key(52, At(0, 0.04f, -2, -4, 0.59f, -0.53f, -0.01f, 1.05f, 111), Ease.Linear)
                        .Key(58, Guard(), Ease.InOutQuad);
                    break;
                case "tetsugan.airDrop":
                    m
                        .Key(3, At(0, -0.06f, 6, 14, -0.36f, -0.71f, -1.13f, 1.32f, 134).LegN(68f, -98f).LegF(48f, -90f), Ease.OutQuad)
                        .Key(5, At(0, 0.01f, 9, 21, -0.41f, -0.69f, -1.24f, 1.38f, 150).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(8, At(0, 0.19f, 9, 21, -0.44f, -0.54f, -1.25f, 1.51f, 160).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(9, At(0, 0.38f, 9, 20, -0.2f, -0.36f, -1.02f, 2.02f, 127).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(11, At(0, 0.35f, 3, 7, 0.04f, -0.05f, 0.03f, 2.08f, 63).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(12, At(0.03f, 0.02f, -8, -19, 0.05f, 0.03f, 1.11f, 1.24f, 14).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(13, At(0.09f, -0.01f, -13, -29, 0.07f, 0.04f, 0.86f, 0.99f, 2).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(14, At(0.09f, -0.01f, -13, -29, 0.07f, 0.04f, 0.86f, 0.99f, 2).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(15, At(0.15f, -0.02f, -15, -34, 0.08f, 0.05f, 1.04f, 0.64f, -9).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(16, At(0.21f, -0.03f, -16, -38, 0.09f, 0.06f, 1, 0.42f, -18).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(17, At(0.21f, -0.03f, -16, -38, 0.09f, 0.06f, 1, 0.42f, -18).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(18, At(0.3f, -0.04f, -19, -45, 0.09f, 0.07f, 0.91f, 0.3f, -25).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(19, At(0.3f, -0.04f, -19, -45, 0.1f, 0.08f, 0.89f, 0.25f, -21).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(20, At(0.3f, -0.05f, -19, -45, 0.12f, 0.09f, 0.83f, 0.2f, -17).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(28, At(0.3f, -0.07f, -19, -45, 0.15f, 0.13f, 0.77f, 0.2f, -17).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(31, At(0, -0.03f, -10, -24, 0.17f, 0.17f, 0.89f, 0.23f, -18).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(33, At(0, 0.03f, -10, -24, 0.21f, 0.2f, 0.88f, 0.32f, -18).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(37, At(0, 0.14f, -9, -20, 0.43f, -0.58f, 0.65f, 0.68f, 26).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(41, At(0, -0.08f, -4, -9, 0.63f, -0.63f, 0.17f, 1.03f, 105).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(44, Guard(), Ease.InOutQuad);
                    break;
                case "cleaver.hack":
                    m
                        .Key(3, At(0, 0.15f, 5, 11, 0.53f, -0.38f, -0.19f, 1.51f, 123), Ease.OutQuad)
                        .Key(5, At(0, 0.16f, 8, 18, 0.56f, -0.34f, -0.34f, 1.51f, 112), Ease.Linear)
                        .Key(8, At(0, 0.2f, 9, 20, 0.59f, -0.29f, -0.42f, 1.48f, 107), Ease.Linear)
                        .Key(9, At(0, 0.12f, 6, 13, 0.57f, -0.3f, -0.31f, 1.4f, 130), Ease.Linear)
                        .Key(11, At(0, 0.04f, -2, -5, 0.49f, -0.35f, 0.3f, 1.13f, 171), Ease.Linear)
                        .Key(12, At(0.12f, -0.03f, -14, -32, 0.38f, -0.47f, 0.74f, 0.81f, 169), Ease.Linear)
                        .Key(13, At(0.15f, -0.05f, -15, -34, 0.26f, -0.63f, 1.02f, 0.57f, 170), Ease.Linear)
                        .Key(14, At(0.15f, -0.04f, -15, -34, 0.26f, -0.63f, 0.82f, 0.82f, 169), Ease.Linear)
                        .Key(17, At(0, -0.03f, -10, -24, 0.29f, -0.6f, 1.05f, 0.69f, 167), Ease.Linear)
                        .Key(21, At(0, 0.01f, -10, -24, 0.34f, -0.55f, 1.03f, 0.74f, 162), Ease.Linear)
                        .Key(26, At(0, 0.09f, -5, -12, 0.37f, -0.54f, 0.62f, 0.73f, 151), Ease.Linear)
                        .Key(32, At(0, 0.01f, -3, -6, 0.53f, -0.56f, 0.36f, 0.6f, 136), Ease.Linear)
                        .Key(36, Guard(), Ease.InOutQuad);
                    break;
                case "cleaver.hack2":
                    m
                        .Key(4, At(0, 0.1f, 6, 13, 0.45f, -0.61f, -1.11f, 1.42f, 158), Ease.OutQuad)
                        .Key(7, At(0, 0.14f, 5, 12, 0.49f, -0.54f, -1.07f, 1.56f, 161), Ease.Linear)
                        .Key(11, At(0, 0.21f, 5, 11, 0.51f, -0.52f, -0.98f, 1.68f, 164), Ease.Linear)
                        .Key(13, At(0, 0.17f, 1, 3, 0.47f, -0.55f, -0.24f, 1.82f, 128), Ease.Linear)
                        .Key(15, At(0, 0.04f, -3, -7, 0.41f, -0.59f, 0.53f, 1.56f, 56), Ease.Linear)
                        .Key(16, At(0.15f, -0.07f, -10, -24, 0.35f, -0.65f, 1.09f, 0.71f, 6), Ease.Linear)
                        .Key(17, At(0.3f, -0.12f, -19, -44, 0.3f, -0.74f, 0.4f, 0.2f, -15), Ease.Linear)
                        .Key(18, At(0.3f, -0.14f, -19, -45, 0.3f, -0.76f, 0.34f, 0.23f, -16), Ease.Linear)
                        .Key(21, At(0, -0.15f, -10, -24, 0.3f, -0.77f, 0.43f, 0.2f, -17), Ease.Linear)
                        .Key(26, At(0, -0.13f, -10, -24, 0.31f, -0.75f, 0.35f, 0.24f, -20), Ease.Linear)
                        .Key(33, At(0, 0.02f, -6, -13, 0.44f, -0.61f, 0.45f, 0.58f, 15), Ease.Linear)
                        .Key(40, At(0, 0.08f, -2, -5, 0.6f, -0.48f, 0.14f, 1.1f, 92), Ease.Linear)
                        .Key(45, Guard(), Ease.InOutQuad);
                    break;
                case "cleaver.stepHack":
                    m
                        .Key(4, At(0, 0.2f, -1, -2, 0.25f, -0.31f, -0.07f, 1.6f, 130).FootN(0.25f, 0.28f), Ease.OutQuad)
                        .Key(8, At(0, 0.2f, 5, 12, -0.32f, -0.64f, -0.52f, 1.47f, 156).FootF(-0.64f, 0.25f, -20f), Ease.Linear)
                        .Key(13, At(0, 0.22f, 6, 14, -0.4f, -0.44f, -0.52f, 1.39f, 167).FootF(-0.44f, 0.24f, -20f), Ease.Linear)
                        .Key(15, At(0, 0.18f, 5, 12, -0.24f, -0.46f, -0.49f, 1.33f, 172).FootN(-0.24f, 0.22f), Ease.Linear)
                        .Key(17, At(0, 0.02f, 1, 3, 0.32f, -0.61f, -0.07f, 1.01f, -5), Ease.Linear)
                        .Key(18, At(0, -0.06f, 0, 1, 0.36f, -0.7f, 0.17f, 0.85f, -6), Ease.Linear)
                        .Key(19, At(0.09f, -0.09f, 1, 3, 0.33f, -0.73f, 0.62f, 0.62f, -9), Ease.Linear)
                        .Key(20, At(0.03f, -0.06f, 3, 8, 0.31f, -0.72f, 0.38f, 1.01f, -7), Ease.Linear)
                        .Key(23, At(0, -0.03f, 3, 7, 0.3f, -0.7f, 0.32f, 1.1f, -4), Ease.Linear)
                        .Key(28, At(0, 0.03f, 0, 1, 0.27f, -0.65f, 0.2f, 1.27f, 9), Ease.Linear)
                        .Key(35, At(0, 0.16f, 1, 2, 0.12f, -0.47f, 0.17f, 1.63f, 48).FootF(-0.47f, 0.22f, -20f), Ease.Linear)
                        .Key(42, At(0, 0.21f, -3, -7, 0.44f, -0.09f, 0.2f, 1.32f, 102), Ease.Linear)
                        .Key(48, Guard(), Ease.InOutQuad);
                    break;
                case "cleaver.lowHack":
                    m
                        .Key(3, At(0, -0.25f, -6, -14, 0.62f, -0.47f, 0.11f, 0.93f, 135), Ease.OutQuad)
                        .Key(7, At(0, -0.13f, -5, -11, 0.51f, -0.33f, 0.14f, 0.96f, 152).FootN(0.51f, 0.25f), Ease.Linear)
                        .Key(10, At(0, -0.11f, -5, -11, 0.49f, -0.26f, 0.15f, 0.96f, 155).FootN(0.49f, 0.27f), Ease.Linear)
                        .Key(12, At(0, -0.19f, -5, -12, 0.42f, 0.17f, 0.33f, 0.88f, 115), Ease.Linear)
                        .Key(14, At(0, -0.23f, -7, -17, 0.67f, 0.29f, 0.84f, 0.61f, 37), Ease.Linear)
                        .Key(15, At(0.12f, -0.27f, -12, -27, 0.73f, 0.19f, 0.65f, 0.57f, -10), Ease.Linear)
                        .Key(16, At(0.12f, -0.29f, -12, -29, 0.68f, 0.13f, 0.77f, 0.21f, -17), Ease.Linear)
                        .Key(17, At(0.12f, -0.31f, -12, -28, 0.66f, 0.1f, 0.76f, 0.2f, -17), Ease.Linear)
                        .Key(20, At(0, -0.29f, -8, -19, 0.65f, -0.01f, 0.83f, 0.24f, -18), Ease.Linear)
                        .Key(25, At(0, -0.29f, -8, -18, 0.64f, -0.04f, 0.82f, 0.26f, -19), Ease.Linear)
                        .Key(32, At(0, -0.31f, -7, -16, 0.64f, -0.04f, 0.5f, 0.75f, 45), Ease.Linear)
                        .Key(39, At(0, -0.27f, -6, -13, 0.34f, 0.26f, 0.38f, 0.93f, 107), Ease.Linear)
                        .Key(44, Guard(), Ease.InOutQuad);
                    break;
                case "cleaver.hew":
                    m
                        .Key(5, At(0, 0.27f, 5, 11, 0.25f, -0.34f, -0.35f, 1.92f, 138), Ease.OutQuad)
                        .Key(10, At(0, 0.28f, 6, 15, 0.33f, -0.42f, -0.47f, 1.67f, 153), Ease.Linear)
                        .Key(15, At(0, 0.31f, 7, 17, 0.39f, -0.46f, -0.47f, 1.67f, 161).FootN(0.39f, 0.25f), Ease.Linear)
                        .Key(19, At(0, 0.2f, 0, -1, 0.5f, -0.49f, 0.18f, 1.81f, 91).FootN(0.5f, 0.22f), Ease.Linear)
                        .Key(21, At(0, 0.03f, -6, -15, 0.53f, -0.39f, 0.66f, 1.36f, 38), Ease.Linear)
                        .Key(22, At(0.12f, -0.09f, -14, -32, 0.51f, -0.34f, 1.07f, 0.57f, 6), Ease.Linear)
                        .Key(23, At(0.3f, -0.12f, -19, -45, 0.49f, -0.31f, 0.88f, 0.13f, -12).FootN(0.49f, 0.2f), Ease.Linear)
                        .Key(24, At(0.3f, -0.1f, -19, -45, 0.46f, -0.32f, 0.7f, -0.01f, -1), Ease.Linear)
                        .Key(25, At(0.3f, -0.09f, -19, -45, 0.45f, -0.34f, 0.7f, 0, -2), Ease.Linear)
                        .Key(26, At(0.3f, -0.09f, -19, -45, 0.44f, -0.34f, 0.7f, 0, -3), Ease.Linear)
                        .Key(29, At(0, -0.09f, -10, -24, 0.41f, -0.38f, 0.79f, 0.02f, -3), Ease.Linear)
                        .Key(35, At(0, -0.09f, -10, -24, 0.38f, -0.4f, 0.78f, 0.04f, -5), Ease.Linear)
                        .Key(42, At(0, -0.08f, -10, -24, 0.38f, -0.41f, 0.79f, 0.07f, -7), Ease.Linear)
                        .Key(50, At(0, -0.04f, -9, -22, 0.55f, -0.44f, 0.87f, 0.61f, 35), Ease.Linear)
                        .Key(56, Guard(), Ease.InOutQuad);
                    break;
                case "cleaver.kick":
                    m
                        .Key(3, At(0, 0.23f, -1, -2, 0.2f, -0.31f, 0.21f, 1.41f, 128), Ease.OutQuad)
                        .Key(5, At(0, 0.23f, 3, 7, 0.1f, -0.32f, 0.17f, 1.43f, 130).FootF(-0.32f, 0.25f, -20f), Ease.Linear)
                        .Key(8, At(0, 0.3f, 6, 13, 0.02f, -0.22f, 0.1f, 1.48f, 131).FootF(-0.22f, 0.54f, -20f), Ease.Linear)
                        .Key(9, At(0, 0.31f, 6, 15, 0.18f, -0.04f, 0.06f, 1.47f, 133).FootN(0.18f, 0.68f), Ease.Linear)
                        .Key(11, At(0, 0.33f, 6, 15, 0.73f, -0.08f, 0.04f, 1.46f, 136).FootN(0.73f, 0.87f), Ease.Linear)
                        .Key(12, At(0.34f, 0.32f, 6, 15, 0.98f, -0.04f, 0.06f, 1.44f, 138).FootF(-0.04f, 0.13f).FootN(0.97f, 1, 100f), Ease.Linear)
                        .Key(13, At(0.34f, 0.33f, 7, 16, 1.01f, 0.05f, 0.09f, 1.45f, 136).FootF(0.05f, 0.13f).FootN(1, 1.29f, 100f), Ease.Linear)
                        .Key(14, At(0.34f, 0.32f, 7, 17, 0.96f, 0.08f, 0.1f, 1.45f, 134).FootF(0.08f, 0.13f).FootN(0.95f, 1.31f, 100f), Ease.Linear)
                        .Key(17, At(0, 0.31f, 8, 18, 0.88f, 0.1f, 0.1f, 1.45f, 132).FootN(0.88f, 1.41f), Ease.Linear)
                        .Key(21, At(0, 0.3f, 8, 20, 0.75f, 0.08f, 0.09f, 1.45f, 131).FootN(0.75f, 1.36f), Ease.Linear)
                        .Key(26, At(0, 0.3f, 9, 21, 0.21f, -0.05f, 0.06f, 1.47f, 128).FootN(0.21f, 1.03f), Ease.Linear)
                        .Key(32, At(0, 0.09f, 1, 2, 0.26f, -0.36f, 0.18f, 1.27f, 127).FootF(-0.36f, 0.49f, -20f), Ease.Linear)
                        .Key(36, Guard(), Ease.InOutQuad);
                    break;
                case "cleaver.pushKick":
                    m
                        .Key(3, At(0, 0.24f, 3, 8, 0.2f, -0.39f, -0.1f, 1.38f, 130), Ease.OutQuad)
                        .Key(6, At(0, 0.3f, 8, 19, 0.11f, -0.1f, -0.17f, 1.36f, 133), Ease.Linear)
                        .Key(9, At(0, 0.32f, 9, 21, 0.19f, -0.1f, -0.21f, 1.31f, 137).FootN(0.19f, 0.23f), Ease.Linear)
                        .Key(10, At(0, 0.33f, 9, 21, 0.31f, -0.13f, -0.24f, 1.27f, 141).FootN(0.31f, 0.33f), Ease.Linear)
                        .Key(12, At(0, 0.37f, 9, 21, 0.66f, -0.21f, -0.42f, 0.94f, 155).FootN(0.66f, 0.78f), Ease.Linear)
                        .Key(13, At(0.34f, 0.38f, 9, 21, 0.78f, -0.22f, -0.47f, 0.91f, 158).FootF(-0.22f, 0.13f).FootN(0.77f, 0.98f, 100f), Ease.Linear)
                        .Key(14, At(0.34f, 0.35f, 9, 21, 0.84f, -0.19f, -0.27f, 0.87f, 154).FootF(-0.19f, 0.13f).FootN(0.83f, 1.31f, 100f), Ease.Linear)
                        .Key(15, At(0.34f, 0.35f, 9, 21, 0.7f, -0.22f, -0.24f, 0.88f, 149).FootF(-0.22f, 0.13f).FootN(0.69f, 1.03f, 100f), Ease.Linear)
                        .Key(18, At(0, 0.32f, 9, 21, 0.65f, -0.23f, -0.21f, 0.89f, 144).FootN(0.65f, 0.76f), Ease.Linear)
                        .Key(23, At(0, 0.26f, 9, 21, 0.47f, -0.14f, -0.19f, 1.18f, 138).FootN(0.47f, 0.29f), Ease.Linear)
                        .Key(29, At(0, 0.16f, -3, -7, 0.38f, -0.46f, 0.06f, 1.29f, 129), Ease.Linear)
                        .Key(35, At(0, 0.04f, -3, -8, 0.57f, -0.55f, 0.08f, 1.2f, 127), Ease.Linear)
                        .Key(40, Guard(), Ease.InOutQuad);
                    break;
                case "cleaver.airChop":
                    m
                        .Key(3, At(0, 0.25f, 1, 2, 0.35f, -0.31f, -0.28f, 1.84f, 142).LegN(68f, -98f).LegF(48f, -90f), Ease.OutQuad)
                        .Key(4, At(0, 0.25f, 1, 2, 0.35f, -0.31f, -0.28f, 1.84f, 142).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(7, At(0, 0.4f, 4, 9, 0.27f, -0.35f, -0.31f, 1.95f, 156).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(9, At(0, 0.34f, 0, -1, 0.16f, -0.09f, 0.37f, 1.79f, 53).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(10, At(0, 0.28f, -3, -7, 0.14f, 0.13f, 0.93f, 1.37f, 4).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(11, At(0.09f, 0.26f, -7, -16, 0.31f, 0.1f, 0.75f, 1.18f, -15).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(12, At(0.18f, 0.25f, -11, -25, 0.43f, 0.07f, 0.8f, 0.83f, -29).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(13, At(0.3f, 0.24f, -15, -36, 0.52f, 0.01f, 0.7f, 0.58f, -36).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(14, At(0.3f, 0.24f, -15, -36, 0.52f, 0.01f, 0.7f, 0.58f, -36).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(15, At(0.3f, 0.24f, -16, -37, 0.54f, -0.07f, 0.57f, 0.46f, -38).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(16, At(0.3f, 0.23f, -16, -36, 0.48f, -0.2f, 0.35f, 0.43f, -34).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(19, At(0, 0.21f, -2, -5, 0.1f, -0.59f, -0.2f, 0.6f, -34).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(22, At(0, 0.18f, -1, -2, 0.38f, -0.42f, 0.04f, 1.4f, 21).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(27, At(0, 0.16f, -2, -5, 0.45f, -0.52f, 0.41f, 1.31f, 63).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(32, At(0, -0.02f, -2, -6, 0.64f, -0.62f, 0.18f, 1.12f, 105).LegN(68f, -98f).LegF(48f, -90f), Ease.Linear)
                        .Key(36, Guard(), Ease.InOutQuad);
                    break;
                case "tetsugan.brace":
                    m
                        .Key(4, At(0, -0.23f, 4, 10, 0.7f, -0.66f, 0.69f, 0.66f, 42), Ease.OutQuad)
                        .Key(9, At(0, -0.23f, 2, 5, 0.7f, -0.66f, 0.68f, 0.54f, 21), Ease.Linear)
                        .Key(24, At(0, -0.23f, 2, 5, 0.7f, -0.66f, 0.7f, 0.52f, 13), Ease.Linear)
                        .Key(40, Guard(), Ease.InOutQuad);
                    break;
            }
        }

        /// <summary>His feet: how far each move carries him, frame by frame, out of the sheets as they lie in the project: he moves when the picture does, so the foot he stands on stays where it is.</summary>
        static void Steps(MoveDef m)
        {
            switch (m.id)
            {
                case "tetsugan.check": Way(m, 0, 3.3f, 3.3f, 3.8f, 3.8f, 2.2f, -1.5f, -5.1f, -5.1f, -5.1f, 1.6f, 11.6f, 25, 35, 41.7f, 45, 46, 51.3f, 55.9f, 55.9f, 56.7f, 57.5f, 57.5f, 58.2f, 58.2f, 58.8f, 58.8f, 57.7f, 55.9f, 55.9f, 55.9f, 51.3f, 48.1f, 44, 44, 38.7f, 35.1f, 35.1f, 35.1f, 35.1f, 35.1f, 35.1f, 35.1f, 35.1f, 35.1f); break;
                case "tetsugan.sweep": Way(m, 0, 4.9f, 4.9f, 4.9f, 10.5f, 11.3f, 11.5f, 11.4f, 11.4f, 11.4f, 13.4f, 17.2f, 23, 30.7f, 38.4f, 44.2f, 48.1f, 50, 53.2f, 56.1f, 56.9f, 58.4f, 58.4f, 58.4f, 58.7f, 58.6f, 58.4f, 57.8f, 57.8f, 57.8f, 57.8f, 51.7f, 51.7f, 51.7f, 34.7f, 27.2f, 27.2f, 24.3f, 22.6f, 22.6f, 16.8f, 16.8f, 16.8f, 16.8f, 16.8f, 16.8f, 16.8f, 16.8f, 16.8f); break;
                case "tetsugan.drop": Way(m, 0, 0, 0.1f, 0.1f, 0, 0.8f, 2.8f, 2.8f, 3.9f, 6, 9.2f, 13.5f, 17.8f, 22.1f, 26.4f, 30.7f, 35, 39.3f, 43.6f, 46.8f, 48.9f, 50, 47.1f, 47.8f, 48.9f, 50, 52.4f, 52.4f, 53.2f, 53.2f, 54.8f, 54.8f, 55.4f, 56.1f, 56.5f, 56.5f, 56.5f, 57.4f, 57.6f, 57.6f, 57.6f, 57.3f, 57.3f, 56.6f, 56.6f, 55.9f, 54.9f, 55.9f, 55.9f, 55.9f, 55.9f, 54, 51.5f, 51.5f, 48.8f, 48.8f, 44.5f); break;
                case "tetsugan.drive": Way(m, 0, 2.3f, 7, 13.9f, 23.2f, 32.5f, 41.8f, 51.1f, 60.4f, 69.6f, 78.9f, 88.2f, 97.5f, 106.8f, 116.1f, 123, 127.7f, 130, 130, 130, 137.3f, 145.2f, 159.2f, 159.2f, 159.2f, 159.2f, 159.2f, 159.2f, 159.2f, 159.2f, 159.2f, 159.2f, 159.2f, 159.2f, 159.2f, 159.2f, 159.2f, 159.2f, 159.2f, 159.2f, 159.2f, 159.2f, 159.2f, 159.2f, 159.2f, 159.2f, 159.2f, 159.2f, 159.2f, 159.2f, 159.2f); break;
                case "tetsugan.shove": Way(m, 0, 0.6f, 0.6f, 5, 13.7f, 26.9f, 35.6f, 40, 42.6f, 45.8f, 45.7f, 45.6f, 45.6f, 45, 44.4f, 44.4f, 43.8f, 43.8f, 42.3f, 42.3f, 41, 39.4f, 39.4f, 36.1f, 34.4f, 32.8f, 32.8f, 31, 28.9f, 28.9f, 28.9f, 24.5f, 23.9f, 23.9f, 24.9f, 26.3f, 26.3f, 26.3f, 29.1f); break;
                case "tetsugan.barrel": Way(m, 0, 0.4f, 0.4f, 0.4f, 1.2f, 10, 10, 24.5f, 36.5f, 36.5f, 37.7f, 39.3f, 41, 42.6f, 43.8f, 44.6f, 45, 43.9f, 42.6f, 41.5f, 39.7f, 39.7f, 39, 39, 39, 37.7f, 37, 36.2f, 36.2f, 34.6f, 34.6f, 30.8f, 30.8f, 28.5f, 25.8f, 21.9f, 21.9f, 16.2f, 16.2f, 5.7f, 5.7f, 5.7f, 5.7f, 5.7f, 5.7f, 5.7f, 5.7f); break;
                case "tetsugan.heave": Way(m, 0, 0.7f, 2.1f, 4.2f, 7, 9.8f, 12.6f, 15.4f, 18.2f, 21, 23.8f, 25.9f, 27.3f, 28, 29.8f, 29.8f, 36.5f, 40, 40, 40, 40, 40, 40, 40, 40, 40, 40, 40, 40, 40, 40, 40, 40, 39.9f, 39.9f, 39.8f, 39.5f, 39.5f, 39.2f, 39.1f, 39.1f, 39.1f, 39.7f, 39.7f, 39.7f, 39.7f, 39.7f, 39.7f, 39.7f, 39.7f, 39.7f); break;
                case "tetsugan.mountain": Way(m, 0, 0, 1.1f, 4.2f, 9.1f, 15.6f, 23.4f, 32.4f, 42.3f, 52.8f, 63.8f, 75, 86.2f, 97.2f, 107.7f, 117.6f, 126.6f, 134.4f, 140.9f, 145.8f, 148.9f, 150, 150, 150, 150, 150, 150, 150, 150, 150, 150, 150, 150, 150, 150, 150, 150, 150, 150, 150, 150, 150, 150, 150, 150, 150, 150, 150, 150, 150, 150, 150, 150, 150, 150, 150, 150); break;
                case "cleaver.hack": Way(m, 0, 2.6f, 1.3f, 1.3f, 1.3f, 6.4f, 14.1f, 24.3f, 34.6f, 42.3f, 47.4f, 50, 62.8f, 66.1f, 64.8f, 64.8f, 63.3f, 63.3f, 63.3f, 60.1f, 58.3f, 57.1f, 57.1f, 57.3f, 57.3f, 57.3f, 55.9f, 54.8f, 55, 55, 55, 55, 55, 55, 55); break;
                case "cleaver.hack2": Way(m, 0, 0.2f, 0.2f, -0.9f, -0.9f, -2.5f, -5.1f, -7.1f, -7.1f, -7.1f, -3.1f, 4.7f, 16.5f, 28.2f, 36.1f, 40, 43.3f, 44.8f, 45.3f, 45.3f, 45.1f, 44.9f, 44.9f, 44.9f, 44.2f, 43.7f, 42.9f, 42.9f, 42.9f, 39, 36.5f, 33.9f, 33.9f, 30.5f, 25.8f, 25.8f, 25.8f, 14.1f, 13.6f, 17, 17, 15.3f, 15.3f, 12.3f); break;
                case "cleaver.stepHack": Way(m, 0, 1.6f, 4.8f, 9.6f, 16.1f, 22.5f, 28.9f, 35.4f, 41.8f, 48.2f, 54.6f, 61.1f, 67.5f, 73.9f, 80.4f, 85.2f, 88.4f, 90, 90.3f, 94.3f, 96.2f, 96.2f, 96.6f, 96.8f, 96.8f, 96.8f, 98.7f, 100.4f, 100.4f, 100.4f, 107.3f, 111.4f, 111.4f, 113.6f, 115.1f, 118.8f, 118.8f, 120.6f, 120.6f, 129.7f, 129.7f, 136.2f, 136.2f, 136.2f, 136.2f, 136.2f, 136.2f); break;
                case "cleaver.lowHack": Way(m, 0, 0.6f, 1.7f, 1.7f, 3.9f, 7.2f, 11.5f, 15.9f, 20.3f, 24.7f, 29.1f, 33.4f, 36.7f, 38.9f, 40, 44.2f, 47.4f, 49.3f, 49.3f, 60.5f, 60.5f, 62.2f, 62.5f, 62.5f, 62.8f, 62.8f, 62.8f, 63.3f, 63.5f, 63.3f, 63.1f, 63.1f, 62.7f, 62.7f, 49.1f, 49.1f, 48.1f, 48.1f, 48.1f, 48.1f, 48.1f, 48.1f, 48.1f); break;
                case "cleaver.hew": Way(m, 0, 0, 0.1f, 0.1f, 0, 0.8f, 2.8f, 2.8f, 3.7f, 5.3f, 7.9f, 11.3f, 14.6f, 18, 21.4f, 24.8f, 28.2f, 31.5f, 34.9f, 37.5f, 39.2f, 40, 37.1f, 37.8f, 38.9f, 40, 42.4f, 42.4f, 43.2f, 43.2f, 44.8f, 45.4f, 45.4f, 46.1f, 46.5f, 46.5f, 47.4f, 47.6f, 47.6f, 47.6f, 47.3f, 47.3f, 46.6f, 45.9f, 45.9f, 44.9f, 45.9f, 45.9f, 45.9f, 44, 44, 41.5f, 38.8f, 38.8f, 34.5f); break;
                case "cleaver.kick": Way(m, 0, 2, 7, 7, 7, 11, 17, 25, 33, 39, 43, 45, 38.6f, 34.6f, 31.2f, 31.2f, 31.5f, 31.5f, 31.5f, 32.4f, 33.2f, 34.6f, 34.6f, 36.6f, 41, 41, 50.8f, 53.9f, 53.9f, 53.9f, 53.9f, 53.9f, 53.9f, 53.9f, 53.9f); break;
                case "cleaver.pushKick": Way(m, 0, 1.7f, 5, 10, 16.7f, 23.3f, 30, 36.7f, 43.3f, 50, 55, 58.3f, 60, 56.1f, 57.6f, 62.8f, 62.8f, 62.8f, 61.3f, 59.2f, 59.2f, 56.5f, 56.5f, 50.3f, 50.3f, 48.1f, 53.9f, 47.6f, 47.6f, 39.7f, 39.7f, 27.5f, 27.5f, 24.8f, 24.8f, 24.8f, 24.8f, 24.8f, 24.8f); break;
                case "cleaver.lowKick": Way(m, 0, 0.7f, 2.1f, 4.3f, 7.1f, 10, 12.9f, 15.7f, 17.9f, 19.3f, 20, 7, 1.9f, 5.4f, 7.7f, 10.6f, 13.3f, 15.9f, 15.9f, 15.9f, 15.9f, 15.9f, 15.9f, 15.9f, 15.9f, 15.9f, 15.9f, 13.2f, 10.7f, 10.7f, 10.7f, 17.9f, 23.3f, 26.8f); break;
            }
        }

        /// <summary>Centimetres he has come by each frame, from the first on.</summary>
        static void Way(MoveDef m, params float[] cm)
        {
            m.motions.Clear();
            for (int i = 0; i < cm.Length; i++) m.Move(i + 1, i + 1, (cm[i] - (i > 0 ? cm[i - 1] : 0f)) * .6f);
            m.Move(cm.Length + 1, cm.Length + 1, 0f);
        }
    }
}
