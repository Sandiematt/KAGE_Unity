using System.Collections.Generic;
using UnityEngine;

namespace Kage.CombatLab
{
    /// <summary>
    /// Shows one fighter from a <see cref="SpriteFighterSet"/>. Kage's controller and the
    /// foes' brains say which clip and when. This turns that into a sprite on the deck, world positions of the weapon
    /// and body anchors, and the white flash.
    /// In the game a <see cref="SpriteBridge"/> drives it.
    /// </summary>
    public sealed class SpriteFighterView : MonoBehaviour
    {
        public SpriteFighterSet set;
        /// <summary>Clips that whichever set draws him borrows while the game runs (<see cref="SpriteRoster.Beside"/>); null for most.</summary>
        internal SpriteFighterSet beside;
        /// <summary>The set the drawing on show is from: his own, or the one beside it.</summary>
        internal SpriteFighterSet Drawn => _drawing ? _drawing : set;
        /// <summary>The set a clip is from.</summary>
        internal SpriteFighterSet Of(SpriteClip clip) => beside && beside.Clips.TryGetValue(clip.id, out var loan) && loan == clip ? beside : set;
        /// <summary>This object or a child. It is mirrored to face left.</summary>
        public SpriteRenderer body;
        public Transform shadow;

        const float FlashTime = 2f / 60;
        static readonly int FlashId = Shader.PropertyToID("_Flash");
        MaterialPropertyBlock _block;
        float _flash;
        int _flashFrame;
        SpriteFighterSet _drawing;
        /// <summary>Draws Kage in his gear in place of <see cref="body"/> while he has some on. Null for everybody else.</summary>
        internal KageDresser Dresser;

        public Dictionary<string, SpriteClip> Clips => set.Clips;
        public SpriteClip this[string id] => set.Clips[id];
        public bool Flashing => _flash > 0;

        /// <summary>
        /// Keeps the drawing off the screen while everything else about the fighter goes on: a blink has him at one place, then at another, and never on the way. Off unless an effect
        /// asks for it, and read by effects only.
        /// </summary>
        public bool Blinked
        {
            get => _blinked;
            set
            {
                if (_blinked == value) return;
                _blinked = value;
                KeepOff(value);
            }
        }
        bool _blinked;

        /// <summary>Takes what shows him off the screen, the sprite and the dressed picture, or puts it back.</summary>
        internal void KeepOff(bool off)
        {
            body.forceRenderingOff = off;
            var picture = Dresser?.Picture;
            if (picture != null) picture.forceRenderingOff = off;
        }

        /// <summary>
        /// Draw a clip at a time counted in exposures. The manifest decides the drawing, so a stepped clip holds
        /// each exposure and a smooth one moves on in between.
        /// </summary>
        public void Show(SpriteClip clip, float exposure, Vector2 feet, float facing)
        {
            var from = Of(clip);
            if (_drawing != from)
            {
                _drawing = from;
                StageSprites.KeepWhileDrawn(body, from.Whole);
            }
            body.sprite = clip.sprites[clip.At(exposure)];
            transform.position = feet;
            // Scale, not flipX: the flash material reads plain vertices.
            var scale = body.transform.localScale;
            scale.x = Mathf.Abs(scale.x) * (facing < 0 ? -1 : 1);
            body.transform.localScale = scale;
            if (shadow) shadow.position = Vector3.right * feet.x;
        }

        /// <summary>Draw a clip in step with a game move at its current frame. See <see cref="SpriteClip.Exposure"/>.</summary>
        public void Show(SpriteClip clip, MoveDef move, float frame, Vector2 feet, float facing) =>
            Show(clip, clip.Exposure(move, frame), feet, facing);

        /// <summary>World position of a manifest point such as Blade_Hilt, Blade_Tip, contact or pivot.</summary>
        public static Vector2 Anchor(SpriteClip clip, float[] uv, Vector2 feet, float facing, float scale = 1)
        {
            float unit = scale / clip.sprites[0].pixelsPerUnit;
            return new Vector2(feet.x + facing * (uv[0] - clip.pivotNormalized[0]) * clip.cellWidth * unit,
                               feet.y + (uv[1] - clip.pivotNormalized[1]) * clip.cellHeight * unit);
        }

        /// <summary>Pure white silhouette for two frames. Needs the Flash material on body.</summary>
        public void Flash()
        {
            _flash = FlashTime;
            _flashFrame = Time.frameCount;
            Whiten(1);
        }

        /// <summary>Count the flash down in real time, so it plays through hitstop.</summary>
        public void Advance(float dt)
        {
            if (_flash <= 0 || (_flash -= dt) > 0) return;
            // On a fast screen it lasts its time, on a slow one its two frames.
            if (Time.frameCount - _flashFrame < 2) _flash = .001f;
            else Whiten(0);
        }

        void OnDisable()
        {
            if (_flash <= 0) return;
            _flash = 0;
            Whiten(0);
        }

        void Whiten(float amount)
        {
            _block ??= new MaterialPropertyBlock();
            body.GetPropertyBlock(_block);
            _block.SetFloat(FlashId, amount);
            body.SetPropertyBlock(_block);
        }
    }
}
