using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kage.CombatLab
{
    /// <summary>
    /// The clip IDs of every sprite fighter rendered by Tools/kage_combat (contract.py there holds the same list).
    /// Any other clip is an attack. Its ID is the ID of the game move it was made for, and its
    /// <see cref="SpriteClip.moves"/> name more moves that could show the same picture.
    /// </summary>
    public static class SpriteClips
    {
        public const string Idle = "Idle", Walk = "Walk", Run = "Run", Block = "Block", HitRecoil = "HitRecoil", Death = "Death";
        public static readonly string[] Required = { Idle, Walk, Run, Block, HitRecoil, Death };
        public static bool IsAttack(string id) => Array.IndexOf(Required, id) < 0;

        /// <summary>Kage's drawn size (characters/kage.py). Every manifest gives its fighter's size on the same scale.</summary>
        public const float KageSize = 1.07f;

        /// <summary>What breaks the contract: missing clips, attacks with no strike, a move shown by two clips.</summary>
        public static List<string> Problems(SpriteManifest library)
        {
            var found = new List<string>();
            var ids = new Dictionary<string, SpriteClip>();
            foreach (var clip in library.clips) ids[clip.id] = clip;
            foreach (string id in Required) if (!ids.ContainsKey(id)) found.Add(id + " is missing");
            foreach (string id in new[] { Idle, Walk, Run }) if (ids.TryGetValue(id, out var c) && !c.loop) found.Add(id + " must loop");
            var shown = new Dictionary<string, string>();
            foreach (var clip in library.clips)
            {
                bool attack = IsAttack(clip.id);
                if (attack && (clip.strikes == null || clip.strikes.Length == 0)) found.Add(clip.id + " is an attack without a strike");
                if (clip.travel == null || clip.travel.Length != clip.drawings.Length) found.Add(clip.id + " needs its travel by drawing");
                var moves = new List<string>(clip.moves ?? Array.Empty<string>());
                if (attack) moves.Add(clip.id);
                foreach (string move in moves)
                    if (!shown.TryAdd(move, clip.id)) found.Add($"{move} is on both {shown[move]} and {clip.id}");
            }
            if (library.size <= 0) found.Add("size is missing");
            return found;
        }
    }

    [Serializable] public class SpriteExposure
    {
        /// <summary>Cell coordinates from the bottom left, 0 to 1.</summary>
        public float[] Blade_Hilt, Blade_Tip, contact, pivot;
    }

    /// <summary>One picture on the clip's sheet, with its own anchors.</summary>
    [Serializable] public class SpriteDrawing : SpriteExposure
    {
        /// <summary>x, y, width and height in pixels from the sheet's bottom left.</summary>
        public int[] rect;
        /// <summary>The feet inside rect, 0 to 1. They may lie outside it.</summary>
        public float[] anchor;
    }

    [Serializable] public class SpriteClip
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
        public SpriteExposure[] frames;
        /// <summary>Forward travel of the source's hips by each drawing, and over one loop, in sprite units.</summary>
        public float[] travel;
        public float stride;
        /// <summary>Game move IDs that could show this clip besides its own.</summary>
        public string[] moves;
        /// <summary>
        /// The pictures shown over the clip as indices into images: 45 a second for Kage, 24 for a foe's idle, steps and
        /// falls, one per exposure where a clip is stepped.
        /// </summary>
        public int[] drawings;
        public SpriteDrawing[] images;
        [NonSerialized] public Sprite[] sprites;

        /// <summary>The place in drawings at a time counted in exposures.</summary>
        public int Slot(float exposure) =>
            Mathf.Clamp((int)(exposure * drawings.Length / frameCount + .001f), 0, drawings.Length - 1);
        /// <summary>The picture at a time counted in exposures.</summary>
        public int At(float exposure) => drawings[Slot(exposure)];
        public bool Live(int frame)
        {
            foreach (int strike in strikes)
                if (frame == strike || frame == strike + 1) return true;
            return false;
        }
    }

    /// <summary>The manifest. character is the game character he is drawn after. Nothing in the game reads it.</summary>
    [Serializable] public class SpriteManifest
    {
        public string id, character;
        public float size;
        public SpriteClip[] clips;
    }
}
