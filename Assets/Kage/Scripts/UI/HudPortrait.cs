using System.Collections.Generic;
using Kage.CombatLab;
using Kage.Rules;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Kage
{
    /// <summary>Right-facing CoreUI busts. Only the consuming UI decides which way they look.</summary>
    internal static class PortraitCards
    {
        public static string Key(string id, string stance = null) => (id, stance) switch
        {
            ("hollow_akari", "demon") => "Portraits/hollow_akari_demon",
            ("hollow_takashi", "domain") => "Portraits/hollow_takashi_domain",
            ("corrupted_rem", "arise") => "Portraits/corrupted_rem_arise",
            ("corrupted_rem", "eclipse") => "Portraits/corrupted_rem_eclipse",
            ("corrupted_rem", _) => "Portraits/corrupted_rem",
            _ when HollowEchoes.Is(id) => "Portraits/" + id,
            (Akari.Id, "demon") => "Portraits/akari_demon",
            (Gonryu.Id, "broken") => "Portraits/gonryu_broken",
            (Takashi.Id, "domain") => "Portraits/takashi_domain",
            (Raikon.Id or Akari.Id or Takashi.Id or "witness", _) => "boss_" + id,
            (YoungKage.Id or YoungRem.Id, _) => id + "_hud_portrait",
            (TestHeavy.Id, _) => "Portraits/" + Ronin.Id,
            (FootmanBoss.Id, _) => "Portraits/" + OrderFootman.Id,
            (null or "", _) => null,
            _ => "Portraits/" + SpriteRoster.SetId(id)
        };

        // The Tachi and Yari sheets include the hair and don't take equipment overlays.
        public static Texture2D Find(CharacterDef def, string stance = null, bool? plain = null)
        {
            if (def == null) return null;
            if (def.id == KageCharacter.Id)
            {
                if (plain ?? (SpriteRoster.KageSet(def.weaponId) is "kage_tachi" or "kage_yari"))
                    return Ui.Tex("Portraits/kage_plain");
                if (Hairstyles.Resolve(def.hairstyle) != Hairstyles.Default || def.armor != "tachibana_yoroi")
                    return null;
            }
            return Key(def.id, stance) is string key ? Ui.Tex(key) : null;
        }

        // The opaque ink background must end at the diagonal edges of the lacquer frame.
        public static RawImage Inset(Transform parent, float inset, float w, float h, float corner)
        {
            var clip = Ui.Shape(parent, inset, inset, w, h, Ui.Chamfer(0, 0, w, h, corner), Color.white, name: "PortraitMask");
            clip.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var image = Ui.Node(clip.transform, "Portrait", 0, 0, w, h).gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            image.color = Color.clear;
            return image;
        }

        public static void Bind(RawImage image, Texture texture, bool mirror = false)
        {
            image.texture = texture;
            image.color = texture != null ? Color.white : Color.clear;
            if (texture == null) return;
            var size = image.rectTransform.rect;
            // Bias narrow crops towards the gaze so a mask or nose stays inside the frame.
            Ui.CoverUv(image, size.width, size.height, texture is RenderTexture ? .5f : .78f);
            // Studio shots are already posed for their slot.
            if (!mirror || texture is RenderTexture) return;
            var uv = image.uvRect;
            image.uvRect = new Rect(uv.xMax, uv.y, -uv.width, uv.height);
        }
    }

    /// <summary>
    /// On-demand medal snapshot for custom equipment or an unillustrated fighter.
    /// Standard cards bypass this studio entirely.
    /// </summary>
    public sealed class HudPortrait
    {
        /// <summary>A layer nothing else uses.</summary>
        public const int Layer = 31;
        public const int Size = 192;
        /// <summary>Half the height of the framed area, metres: the JS frames the head at about 30% of the medal.</summary>
        public const float HalfHeight = 0.42f;

        // The medal is a disc: his hair and collar fill it. The ground is the warm brown the medal had, lighter behind his head.
        static readonly StoryPortraits.Crop KageHead = new()
        {
            Down = .33f, Up = .39f, Back = .46f, Ahead = .12f, LeastUp = .33f, LeastBack = .35f, Margin = .05f, Round = true, Middle = KMath.Hex("#8f6040"), Edge = KMath.Hex("#40261b"),
        };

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
            if (OnSprites(f))
            {
                StoryPortraits.Shoot(f.Character, 1f, Texture, KageHead, f.WeaponId, f.ctx?.StageSprites);
                return true;
            }
            if (f.rig.def.parts.Count == 0 || f.Sprites != null) return CaptureIdle(f);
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

        static bool OnSprites(Fighter f) => f.CharacterId == KageCharacter.Id && f.Sprites != null && f.Character != null;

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
            var eyes = StoryPortraits.IdleEyes(drawing.Set.Whole, clip, i, default, face, scale);
            _idle.transform.localScale = new Vector3(face * scale, scale, 1f);
            _idle.transform.localPosition = new Vector3(-eyes.x, -eyes.y + .02f, 10f);
            _cam.orthographicSize = HalfHeight * Mathf.Max(.8f, f.Character?.bodyScale ?? 1f);
            _idle.sharedMaterial = f.IsEcho && SpriteFighterView.HollowMaterial is { } hollow ? hollow : MeshKit.Alpha;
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
            _cam.allowMSAA = false;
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
