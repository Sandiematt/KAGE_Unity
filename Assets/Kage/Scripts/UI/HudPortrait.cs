using System.Collections.Generic;
using Kage.CombatLab;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Kage
{
    /// <summary>
    /// The bust in a HUD medal (JS <c>drawPortrait</c>, SAN-108): the fighter framed on its head. A bare rig uses a copy of its Idle drawing,
    /// and so do Act II's sprite fighters (<see cref="SpriteRoster.IsActTwos"/>).
    /// For a fighter with parts, a hidden camera looks at the head bone and draws the fighter's renderers on a spare layer.
    /// The medal shows the resulting transparent texture over its radial glow. Called in Update, never while a camera renders.
    /// </summary>
    public sealed class HudPortrait
    {
        /// <summary>A layer nothing else uses.</summary>
        public const int Layer = 31;
        public const int Size = 192;
        /// <summary>Half the height of the framed area, metres: the JS frames the head at about 30% of the medal.</summary>
        public const float HalfHeight = 0.42f;

        public RenderTexture Texture { get; private set; }
        Camera _cam;
        SpriteRenderer _idle;
        GameObject _go;
        readonly List<(GameObject go, int layer)> _saved = new();

        public HudPortrait()
        {
            Texture = new RenderTexture(Size, Size, 16, RenderTextureFormat.ARGB32) { name = "HudPortrait", antiAliasing = 1 };
            Texture.Create();
        }

        /// <summary>Renders <paramref name="f"/>'s head into <see cref="Texture"/>. Returns false when the fighter has nothing to draw yet.</summary>
        public bool Capture(Fighter f)
        {
            if (f == null || f.rig == null || f.rig.def == null || Texture == null) return false;
            if (f.rig.def.parts.Count == 0 || (f.Sprites != null && SpriteRoster.IsActTwos(f.CharacterId))) return CaptureIdle(f);
            var head = f.rig.Bone(B.Head);
            if (head == null) return false;
            var renderers = f.GetComponentsInChildren<Renderer>(false);
            if (renderers.Length == 0) return false;
            EnsureCamera();

            _saved.Clear();
            foreach (var r in renderers)
            {
                var g = r.gameObject;
                _saved.Add((g, g.layer));
                g.layer = Layer;
            }
            f.rig.ShowPartsForPortrait(true);
            float face = f.facing >= 0f ? 1f : -1f;
            // JS: the head sits a little below the middle of the medal
            _go.transform.position = new Vector3(head.position.x + face * 0.03f, head.position.y - 0.02f, -10f);
            _cam.orthographicSize = HalfHeight * Mathf.Max(0.8f, f.Character != null ? f.Character.bodyScale : 1f);
            try { _cam.Render(); }
            finally
            {
                f.rig.ShowPartsForPortrait(false);
                foreach (var (go, layer) in _saved) if (go != null) go.layer = layer;
                _saved.Clear();
            }
            return true;
        }

        // Never change the live sprite, even if the fighter is hidden or midway through a move.
        bool CaptureIdle(Fighter f)
        {
            var drawing = f.Sprites;
            if (drawing == null || !drawing.Set.Whole.Clips.TryGetValue(SpriteClips.Idle, out var clip)) return false;
            int i = clip.At(0);
            var sprite = clip.sprites[i];
            if (sprite == null) return false;

            EnsureCamera();
            if (_idle == null)
            {
                var go = new GameObject("PortraitIdle") { layer = Layer, hideFlags = HideFlags.HideAndDontSave };
                go.transform.SetParent(_go.transform, false);
                _idle = go.AddComponent<SpriteRenderer>();
                _idle.sharedMaterial = MeshKit.Alpha;
            }
            float face = f.facing >= 0f ? 1f : -1f;
            float scale = drawing.Scale;
            var image = clip.images[i];
            var eyes = image.Point(SpritePoint.Eyes, out _, out _)
                ? SpriteFighterView.Anchor(clip, image.eyes, default, face, scale)
                : new Vector2(sprite.bounds.center.x * face, sprite.bounds.max.y - sprite.bounds.size.y * .2f) * scale;
            _idle.transform.localScale = new Vector3(face * scale, scale, 1f);
            _idle.transform.localPosition = new Vector3(-eyes.x, -eyes.y + .02f, 10f);
            _cam.orthographicSize = HalfHeight * Mathf.Max(.8f, f.Character?.bodyScale ?? 1f);
            _idle.sprite = sprite;
            try { _cam.Render(); }
            finally { _idle.sprite = null; }
            return true;
        }

        void EnsureCamera()
        {
            if (_cam != null) return;
            _go = new GameObject("HudPortraitCamera") { hideFlags = HideFlags.HideAndDontSave };
            _cam = _go.AddComponent<Camera>();
            _cam.enabled = false;
            _cam.orthographic = true;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            _cam.cullingMask = 1 << Layer;
            _cam.nearClipPlane = 0.1f;
            _cam.farClipPlane = 50f;
            _cam.targetTexture = Texture;
            var data = _cam.GetUniversalAdditionalCameraData();
            if (data != null) { data.renderPostProcessing = false; data.antialiasing = AntialiasingMode.None; data.renderShadows = false; }
        }

        public void Dispose()
        {
            if (_go != null) MeshKit.DestroySafe(_go);
            _go = null; _cam = null;
            if (Texture != null) { Texture.Release(); MeshKit.DestroySafe(Texture); Texture = null; }
        }
    }
}
