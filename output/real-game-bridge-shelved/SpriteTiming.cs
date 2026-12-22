using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>Puts a clip's exposures on a move's own frames, so the picture strikes when the move's hit window opens.</summary>
    public static class SpriteTiming
    {
        /// <summary>
        /// The exposure at a move time. Each hit window lies over one strike (the strike exposure and the next). The windup
        /// and the recovery fill the frames before, between and after, whatever their length.
        /// </summary>
        public static float Attack(MoveDef move, SpriteClip clip, float time)
        {
            float f0 = 0, e0 = 0;
            int pairs = Mathf.Min(move.hits.Count, clip.strikes.Length), last = -1;
            for (int i = 0; i < pairs; i++)
            {
                var window = move.hits[i];
                if (window.from <= last) continue;      // two windows of one blow
                last = window.to;
                float open = window.from, shut = window.to + 1;
                float strike = clip.strikes[i], after = Mathf.Min(clip.frameCount, strike + 2);
                // Short of the strike until the very frame the window opens.
                if (time < open) return Mathf.Min(Span(time, f0, open, e0, strike), strike - .01f);
                if (time < shut) return Span(time, open, shut, strike, after);
                f0 = shut;
                e0 = after;
            }
            return Mathf.Min(Span(time, f0, move.total, e0, clip.frameCount), clip.frameCount - .01f);
        }

        static float Span(float t, float a, float b, float from, float to) => b <= a ? to : Mathf.Lerp(from, to, (t - a) / (b - a));

        /// <summary>
        /// The clip for a move no clip names: a kick for a leg, an overhead for a blow from above, else a swing. Null when
        /// the move has no blow.
        /// </summary>
        public static SpriteClip Closest(MoveDef move, IEnumerable<SpriteClip> clips)
        {
            if (move.hits.Count == 0) return null;
            var hit = move.hits[0];
            bool leg = hit.points.Length > 0 && hit.points[0] is HitPoint.FootN or HitPoint.FootF or HitPoint.ShinN or HitPoint.ShinF or HitPoint.KneeN;
            bool above = hit.level == HitLevel.Overhead || hit.strikeVector == StrikeVector.HighOverhead;
            string want = leg ? "kick" : above ? "slash" : "spin";
            SpriteClip any = null;
            foreach (var clip in clips)
            {
                if (!SpriteClips.IsAttack(clip.id)) continue;
                if (clip.attackType == want) return clip;
                if (any == null || any.attackType == "kick") any = clip;
            }
            return any;
        }
    }
}
