using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The 18 joints of a drawing of Kage, in the order of the pose files (Tools/kage_combat/layers.py). R and L are his own: facing right on the screen,
    /// his right side is the near one. <see cref="Head"/> is the drawn head, not the skull of the rig.
    /// </summary>
    public enum GearBone { Hips, Spine, Spine1, Spine2, Neck, Head, ArmR, ForeArmR, HandR, ArmL, ForeArmL, HandL, UpLegR, LegR, FootR, UpLegL, LegL, FootL }

    /// <summary>
    /// Cell space, in which gear is made, posed and shaded: millimetres on Kage's Blender rig from the foot pivot of the drawing. x is the depth and a
    /// smaller one is nearer the camera, -y is ahead of him (to the right in the picture), z is up. It is right-handed, and only the shaders' last line
    /// leaves it. Quaternions are Blender's, whose sums are the same as Unity's.
    /// </summary>
    public static class GearSpace
    {
        /// <summary>Joints of a drawing, and with a piece's own ones the most a piece can have.</summary>
        public const int Bones = 18, MostBones = 32, MostLocks = 16;
        /// <summary>A cell, 5.12 sprite units, at Kage's size.</summary>
        public const float CellMm = 172f / 1.07f;
        /// <summary>
        /// Millimetres squared (.06 mm, a quarter of a pixel of his sheets at most) that cloth or hair may be off the picture on show before it is worth another
        /// one. Counted from what was drawn last, so a slow breath adds up and is drawn.
        /// </summary>
        public const float Unseen = .0036f;
        /// <summary>Sprite units in a millimetre.</summary>
        public const float Unit = 5.12f / CellMm;

        /// <summary>A place in the picture, millimetres ahead of his feet and up.</summary>
        public static Vector2 Picture(Vector3 cell) => new(-cell.y, cell.z);

        /// <summary>How far a joint leans in the picture, degrees: 0 upright, positive counter-clockwise for a drawing that faces right.</summary>
        public static float Lean(Quaternion turn)
        {
            var up = turn * Vector3.forward;
            return Mathf.Atan2(up.y, up.z) * Mathf.Rad2Deg;
        }

        /// <summary>How far a joint is turned from the profile towards the camera, degrees.</summary>
        public static float Yaw(Quaternion turn)
        {
            var ahead = turn * Vector3.down;
            return Mathf.Atan2(-ahead.x, -ahead.y) * Mathf.Rad2Deg;
        }
    }
}
