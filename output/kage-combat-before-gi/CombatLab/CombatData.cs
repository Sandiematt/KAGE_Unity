using UnityEngine;

namespace Kage.CombatLab
{
    public enum StrokeKind { Slash, Thrust, Low, Spin, Kick, Palm, Burst }

    /// <summary>Cyan: cyan-white. Crimson: crimson-gold. Shadow: jet ink with a crimson core.</summary>
    public enum StrokePalette { Cyan, Crimson, Shadow }

    /// <summary>One stroke in world units, taken from the strike exposure.</summary>
    public struct StrokeSpec
    {
        public StrokeKind kind;
        public StrokePalette palette;
        /// <summary>body is the feet, pivot the hips, windup the contact point one exposure earlier.</summary>
        public Vector2 body, hilt, tip, contact, pivot, windup;
        /// <summary>1 faces right, -1 left.</summary>
        public float facing;
        /// <summary>Arc of a kick in degrees, 140 to 180.</summary>
        public float sweep;
    }
}
