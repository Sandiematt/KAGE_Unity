using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kage.CombatLab
{
    /// <summary>
    /// Shows one fighter from the sheets and manifest of Tools/kage_combat. Every fighter uses it: Kage's
    /// controller and the foes' brains say which clip and when, and this turns that into a sprite on the deck,
    /// world positions of the weapon and body anchors, live strike windows and the white flash.
    /// </summary>
    public sealed class SpriteFighterView : MonoBehaviour
    {
        /// <summary>The manifest JSON. sprites are its slices, named clip_00 and up.</summary>
        public TextAsset timing;
        public Sprite[] sprites;
        /// <summary>This object or a child. It is mirrored to face left.</summary>
        public SpriteRenderer body;
        public Transform shadow;

        const float FlashTime = 2f / 60;
        static readonly int FlashId = Shader.PropertyToID("_Flash");
        Dictionary<string, CombatClip> clips;
        MaterialPropertyBlock block;
        float flash;
        int flashFrame;

        /// <summary>The move table by clip id. Loaded on first use, so Awake order doesn't matter.</summary>
        public Dictionary<string, CombatClip> Clips => clips ??= Load();
        public CombatClip this[string id] => Clips[id];
        public Vector2 Feet { get; private set; }
        /// <summary>1 faces right, -1 left.</summary>
        public int Facing { get; private set; } = 1;
        public bool Flashing => flash > 0;

        Dictionary<string, CombatClip> Load()
        {
            var bank = new Dictionary<string, Sprite>();
            foreach (var sprite in sprites) bank.Add(sprite.name, sprite);
            var found = new Dictionary<string, CombatClip>();
            foreach (var clip in JsonUtility.FromJson<CombatLibrary>(timing.text).clips)
            {
                clip.sprites = new Sprite[clip.images.Length];
                for (int i = 0; i < clip.images.Length; i++)
                    clip.sprites[i] = bank[$"{clip.id}_{i:D2}"];
                clip.strikes ??= Array.Empty<int>();
                found.Add(clip.id, clip);
            }
            return found;
        }

        /// <summary>
        /// Draw a clip at a time counted in exposures. The manifest decides the drawing, so a stepped clip holds
        /// each exposure and a smooth one moves on in between.
        /// </summary>
        public void Show(CombatClip clip, float exposure, Vector2 feet, int facing)
        {
            Feet = feet;
            Facing = facing;
            body.sprite = clip.sprites[clip.At(exposure)];
            transform.position = feet;
            // Scale, not flipX: the flash material reads plain vertices.
            var scale = body.transform.localScale;
            scale.x = Mathf.Abs(scale.x) * facing;
            body.transform.localScale = scale;
            if (shadow) shadow.position = Vector3.right * feet.x;
        }

        /// <summary>World position of a manifest point such as Blade_Hilt, Blade_Tip, contact or pivot.</summary>
        public static Vector2 Anchor(CombatClip clip, float[] uv, Vector2 feet, int facing)
        {
            float ppu = clip.sprites[0].pixelsPerUnit;
            return new Vector2(feet.x + facing * (uv[0] - clip.pivotNormalized[0]) * clip.cellWidth / ppu,
                               feet.y + (uv[1] - clip.pivotNormalized[1]) * clip.cellHeight / ppu);
        }

        /// <summary>Is the exposure inside a strike? Each strike is live for its exposure and the next.</summary>
        public static bool Live(CombatClip clip, int frame)
        {
            foreach (int strike in clip.strikes)
                if (frame == strike || frame == strike + 1) return true;
            return false;
        }

        /// <summary>Pure white silhouette for two frames. Needs the Flash material on body.</summary>
        public void Flash()
        {
            flash = FlashTime;
            flashFrame = Time.frameCount;
            Whiten(1);
        }

        /// <summary>Count the flash down in real time, so it plays through hitstop.</summary>
        public void Advance(float dt)
        {
            if (flash <= 0 || (flash -= dt) > 0) return;
            // On a fast screen it lasts its time, on a slow one its two frames.
            if (Time.frameCount - flashFrame < 2) flash = .001f;
            else Whiten(0);
        }

        void OnDisable()
        {
            if (flash <= 0) return;
            flash = 0;
            Whiten(0);
        }

        void Whiten(float amount)
        {
            block ??= new MaterialPropertyBlock();
            body.GetPropertyBlock(block);
            block.SetFloat(FlashId, amount);
            body.SetPropertyBlock(block);
        }
    }
}
