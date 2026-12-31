using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// The fight's HUD over a picture, for <see cref="KageGalleryStage"/>. On the player's screen it is an overlay, which no camera draws. Here it stands in the
    /// world just as an overlay does, a metre to the pixel, with the picture behind it, and a camera of its own looks at both. So no bloom or grain touches it,
    /// and what the HUD places on the screen is where it would be.
    /// </summary>
    internal sealed class KageGalleryHud : IDisposable
    {
        const int Layer = 5;            // UI: the stage's camera leaves it out
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        public readonly Hud Hud;
        readonly Func<Fighter> _kage, _foe;
        readonly Func<int, int, Texture2D> _bare;
        readonly Camera _fight, _eye;
        readonly GameObject _root;
        readonly RawImage _picture;
        readonly int _width, _height;
        readonly RenderTexture _whole;
        RenderTexture _part;

        public KageGalleryHud(KageGalleryStage stage, Camera fight, int width, int height)
            : this(stage.Fight, () => stage.Kage, () => stage.Foe, stage.Bare, fight, width, height) { }

        /// <param name="bare">The stage without fighters, for <see cref="Medal"/>; null where nobody asks for one.</param>
        public KageGalleryHud(FightContext ctx, Func<Fighter> kage, Func<Fighter> foe, Func<int, int, Texture2D> bare, Camera fight, int width, int height)
        {
            (_kage, _foe, _bare, _fight, _width, _height) = (kage, foe, bare, fight, width, height);
            _root = new GameObject("Gallery HUD");
            _whole = new RenderTexture(width, height, 24) { antiAliasing = 4 };
            var eye = new GameObject("Eye");
            eye.transform.SetParent(_root.transform, false);
            _eye = eye.AddComponent<Camera>();
            _eye.enabled = false;
            _eye.orthographic = true;
            _eye.clearFlags = CameraClearFlags.SolidColor;
            _eye.backgroundColor = Color.black;
            _eye.cullingMask = 1 << Layer;
            _eye.nearClipPlane = 1f;
            _eye.farClipPlane = 8000f;          // glass that falls out of the screen turns in depth

            var back = new GameObject("Picture", typeof(RectTransform));
            back.transform.SetParent(_root.transform, false);
            back.AddComponent<Canvas>();
            Stand(back, -30000, 1f);
            _picture = back.AddComponent<RawImage>();

            var go = new GameObject("HUD", typeof(RectTransform));
            go.transform.SetParent(_root.transform, false);
            Hud = go.AddComponent<Hud>();
            Hud.Build(fight);
            if (go.TryGetComponent<CanvasScaler>(out var scaler)) Object.DestroyImmediate(scaler);
            Stand(go, 100, Mathf.Sqrt(width / 1920f * (height / 1080f)));
            // the dev arena's text is no part of the campaign, and the stage has laid its flash over the picture already
            foreach (string name in new[] { "Hint", "Round", "Mode", "Training", "Flash" })
                if (go.transform.Find(name) is { } part) part.gameObject.SetActive(false);
            Hud.DevText = false;
            Hud.Bind(kage());
            Hud.SetNames("KAGE  影", foe() != null ? foe().Character.displayName.ToUpperInvariant() : "");
            Hud.SetFormat(FightFormat.Boss);
            Hud.BindEvents(ctx.Events);
            Hud.SetPlayerLevel(1);
            Whole();
            for (int i = 0; i < 8; i++) Tick();         // it settles to its size and takes the portraits
        }

        // Where an overlay canvas stands: its middle at the screen's, one unit to a pixel.
        void Stand(GameObject go, int order, float scale)
        {
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = _eye;
            canvas.sortingOrder = order;
            canvas.scaleFactor = 1f;
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f);
            rt.localScale = new Vector3(scale, scale, scale);
            rt.sizeDelta = new Vector2(_width, _height) / scale;
            rt.position = new Vector3(_width / 2f, _height / 2f, 0f);
        }

        /// <summary>One frame of it, and of everything on it that moves by itself in play.</summary>
        public void Tick()
        {
            Canvas.ForceUpdateCanvases();
            Hud.Tick(_kage(), _foe(), 0f, 1, false);
            foreach (var part in Hud.GetComponentsInChildren<MonoBehaviour>())
                if (part != null && part != Hud && Ticker(part.GetType()) is { } tick) tick.Invoke(part, new object[] { KageGalleryStage.Dt });
        }

        static readonly Dictionary<Type, MethodInfo> Tickers = new();

        // What has an Update of its own has a Tick with the time in it that the Update calls.
        static MethodInfo Ticker(Type type)
        {
            if (Tickers.TryGetValue(type, out var tick)) return tick;
            bool moves = type.Assembly == typeof(Hud).Assembly && (type.GetMethod("Update", Any, null, Type.EmptyTypes, null) ?? type.GetMethod("LateUpdate", Any, null, Type.EmptyTypes, null)) != null;
            return Tickers[type] = moves ? type.GetMethod("Tick", Any, null, new[] { typeof(float) }, null) : null;
        }

        // The eye on the whole screen, from where the HUD also asks it what lies under a place in the fight.
        void Whole() => See(new Vector2(_width, _height) / 2f, _height / 2f, _whole);

        void See(Vector2 middle, float half, RenderTexture target)
        {
            _eye.transform.position = new Vector3(middle.x, middle.y, -2000f);
            _eye.orthographicSize = half;
            _eye.aspect = target.width / (float)target.height;
            _eye.targetTexture = target;
        }

        /// <summary>The picture with the HUD over it, in place of the one it is given. The fight's camera has it as its last frame from then on, which breaking glass is made of.</summary>
        public Texture2D Over(Texture2D picture)
        {
            var over = Draw(picture);
            if (_fight.targetTexture != null) Graphics.Blit(_whole, _fight.targetTexture);
            return over;
        }

        /// <summary>His medal alone, square and large.</summary>
        public Texture2D Medal(int size)
        {
            var medal = Hud.GetComponentsInChildren<RectTransform>(true).First(t => t.name == "Medal");      // his is built before the foe's
            if (_part == null) _part = new RenderTexture(size, size, 24) { antiAliasing = 4 };
            var corners = new Vector3[4];
            medal.GetWorldCorners(corners);
            See((corners[0] + corners[2]) / 2f, (corners[2].y - corners[0].y) * .56f, _part);
            try { return Draw(_bare(_width, _height)); }
            finally { Whole(); }
        }

        Texture2D Draw(Texture2D picture)
        {
            var target = _eye.targetTexture;
            foreach (var t in Hud.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;
            _picture.gameObject.layer = Layer;
            _picture.texture = picture;
            Canvas.ForceUpdateCanvases();
            _eye.Render();
            var before = RenderTexture.active;
            RenderTexture.active = target;
            var shot = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
            shot.Apply(false);
            RenderTexture.active = before;
            _picture.texture = null;
            Object.DestroyImmediate(picture);
            return shot;
        }

        public void Dispose()
        {
            _eye.targetTexture = null;
            Hud.GetType().GetMethod("OnDestroy", Any)?.Invoke(Hud, null);       // it lets go of the fight's events, which Unity does not ask of it in edit mode
            Object.DestroyImmediate(_root);
            foreach (var target in new[] { _whole, _part })
            {
                if (target == null) continue;
                target.Release();
                Object.DestroyImmediate(target);
            }
        }
    }
}
