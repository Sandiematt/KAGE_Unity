using System;
using UnityEngine;

namespace Kage.CombatLab
{
    [Serializable] public class Exposure
    {
        /// <summary>Cell coordinates from the bottom left, 0 to 1.</summary>
        public float[] Blade_Hilt, Blade_Tip, contact, pivot;
    }

    [Serializable] public class CombatClip
    {
        /// <summary>attackType: slash, thrust, low, spin, kick, palm, burst or none. weapon: drawn or sheathed.</summary>
        public string id, fileName, attackType, weapon;
        /// <summary>cancelFrame is the first exposure the next move may interrupt.</summary>
        public int cellWidth, cellHeight, frameCount, fps, activeStartFrame, activeEndFrame, cancelFrame;
        /// <summary>Exposures that start a new stroke. Each is live for that exposure and the next.</summary>
        public int[] strikes;
        public bool loop;
        public float[] pivotNormalized;
        public Exposure[] frames;
        [NonSerialized] public Sprite[] sprites;
    }

    [Serializable] public class CombatLibrary { public CombatClip[] clips; }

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
