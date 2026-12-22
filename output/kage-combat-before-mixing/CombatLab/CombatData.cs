using System;
using UnityEngine;

namespace Kage.CombatLab
{
    [Serializable] public class Exposure
    {
        /// <summary>Cell coordinates from the bottom left, 0 to 1.</summary>
        public float[] Blade_Hilt, Blade_Tip, contact, pivot;
    }

    /// <summary>One picture on the clip's sheet, with its own anchors.</summary>
    [Serializable] public class Drawing : Exposure
    {
        /// <summary>x, y, width and height in pixels from the sheet's bottom left.</summary>
        public int[] rect;
        /// <summary>The feet inside rect, 0 to 1. They may lie outside it.</summary>
        public float[] anchor;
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
        /// <summary>Exposures time the fight at fps.</summary>
        public Exposure[] frames;
        /// <summary>Forward travel of the source's hips by each exposure, and over one loop, in world units.</summary>
        public float[] travel;
        public float stride;
        /// <summary>The pictures shown over the clip as indices into images: about 45 a second, or one per exposure when stepped.</summary>
        public int[] drawings;
        public Drawing[] images;
        [NonSerialized] public Sprite[] sprites;

        /// <summary>The picture at a time counted in exposures.</summary>
        public int At(float exposure) =>
            drawings[Mathf.Clamp((int)(exposure * drawings.Length / frameCount + .001f), 0, drawings.Length - 1)];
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
