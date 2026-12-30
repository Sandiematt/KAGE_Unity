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

        /// <summary>
        /// The stroke of a clip's strike exposure, for a fighter drawn at <paramref name="feet"/>. <paramref name="scale"/> is the
        /// world size of a sheet unit: 1 in the Prototype, <see cref="SpriteBridge.Scale"/> in the game.
        /// </summary>
        public static StrokeSpec Of(SpriteClip clip, int strike, Vector2 feet, float facing, float scale = 1)
        {
            Vector2 Anchor(float[] uv) => uv == null || uv.Length < 2 ? feet + Vector2.up * (1.2f * SpriteClips.KageSize * scale) :
                SpriteFighterView.Anchor(clip, uv, feet, facing, scale);
            SpriteExposure frame = clip.frames[strike], windup = clip.frames[Mathf.Max(0, strike - 1)];
            var kind = clip.TypeAt(strike) switch {
                "thrust" => StrokeKind.Thrust, "low" => StrokeKind.Low, "spin" => StrokeKind.Spin,
                "kick" => StrokeKind.Kick, "palm" => StrokeKind.Palm, "burst" => StrokeKind.Burst,
                _ => StrokeKind.Slash
            };
            return new StrokeSpec {
                kind = kind,
                palette = kind is StrokeKind.Palm or StrokeKind.Burst ? StrokePalette.Shadow :
                    kind == StrokeKind.Kick || clip.id.StartsWith("LightCut") || clip.id == "LowSweepSpin" ?
                    StrokePalette.Cyan : StrokePalette.Crimson,
                body = feet, hilt = Anchor(frame.Blade_Hilt), tip = Anchor(frame.Blade_Tip),
                contact = Anchor(frame.contact), pivot = Anchor(frame.pivot), windup = Anchor(windup.contact),
                facing = facing,
                sweep = clip.id switch { "FrontKick" => 140, "DropKick" => 170, "SpinKick" => 180, _ => 158 }
            };
        }
    }
}
