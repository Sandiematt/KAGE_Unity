using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// A grid of pictures for <see cref="ActTwoGalleryRender"/>, each with a line of text under it, and a title over all of them. A sheet too tall for one
    /// file goes on in a second one. It owns the pictures it is given.
    /// </summary>
    internal sealed class ActTwoGallerySheet : IDisposable
    {
        const int Bar = 26, Head = 40, Tallest = 9000;
        static readonly Color Paper = new(.09f, .085f, .1f), Ink = new(.93f, .92f, .9f), Quiet = new(.62f, .6f, .64f);

        readonly int _columns, _width, _height;
        readonly List<(Texture2D shot, string text)> _tiles = new();

        public string Title;
        public int Count => _tiles.Count;

        public ActTwoGallerySheet(int columns, int width, int height, string title)
        {
            (_columns, _width, _height, Title) = (columns, width, height, title);
        }

        /// <summary>
        /// The picture is marked as in use: between two characters ActTwoGalleryRender.LetGo unloads what nothing in the scene uses, and would take the pictures of this sheet along.
        /// </summary>
        public void Add(Texture2D shot, string text)
        {
            if (shot != null) shot.hideFlags = HideFlags.DontUnloadUnusedAsset;
            _tiles.Add((shot, text));
        }

        /// <summary>The next picture begins a row.</summary>
        public void Row() { while (_tiles.Count % _columns != 0) _tiles.Add((null, null)); }

        /// <summary>Writes the sheet and returns its files.</summary>
        public List<string> Save(string path)
        {
            var written = new List<string>();
            if (_tiles.Count == 0) return written;
            int rows = (_tiles.Count + _columns - 1) / _columns, most = Mathf.Max(1, (Tallest - Head) / (_height + Bar));
            for (int from = 0; from < rows; from += most)
            {
                int here = Mathf.Min(most, rows - from), height = Head + here * (_height + Bar);
                var sheet = new Texture2D(_columns * _width, height, TextureFormat.RGB24, false);
                try
                {
                    var paper = new Color32[sheet.width * height];
                    Color32 ground = Paper;
                    for (int i = 0; i < paper.Length; i++) paper[i] = ground;
                    sheet.SetPixels32(paper);
                    Put(sheet, ActTwoGalleryText.Draw(rows > most ? $"{Title}   (page {from / most + 1})" : Title, sheet.width, Head, 21, Ink, Paper), 0, height - Head);
                    for (int i = from * _columns; i < Mathf.Min(_tiles.Count, (from + here) * _columns); i++)
                    {
                        var (shot, text) = _tiles[i];
                        if (shot == null) continue;
                        int x = i % _columns * _width, y = height - Head - (i / _columns - from + 1) * (_height + Bar);
                        sheet.SetPixels32(x, y + Bar, _width, _height, shot.GetPixels32());
                        if (!string.IsNullOrEmpty(text)) Put(sheet, ActTwoGalleryText.Draw(text, _width, Bar, 15, Quiet, Paper), x, y);
                        // a seam, so two dark pictures don't run together
                        sheet.SetPixels32(x + _width - 1, y, 1, _height + Bar, Seam(_height + Bar));
                    }
                    string file = from == 0 ? path : Path.Combine(Path.GetDirectoryName(path) ?? "", $"{Path.GetFileNameWithoutExtension(path)}-{from / most + 1}.png");
                    File.WriteAllBytes(file, sheet.EncodeToPNG());
                    written.Add(file);
                }
                finally { Object.DestroyImmediate(sheet); }
            }
            return written;
        }

        static Color32[] Seam(int height)
        {
            var seam = new Color32[height];
            Color32 c = Paper;
            for (int i = 0; i < height; i++) seam[i] = c;
            return seam;
        }

        static void Put(Texture2D sheet, Texture2D text, int x, int y)
        {
            sheet.SetPixels32(x, y, text.width, text.height, text.GetPixels32());
            Object.DestroyImmediate(text);
        }

        public void Dispose()
        {
            foreach (var (shot, _) in _tiles) if (shot != null) Object.DestroyImmediate(shot);
            _tiles.Clear();
        }
    }

    /// <summary>
    /// Lines of text as pictures. They are drawn by a camera of their own, on a layer the campaign's camera leaves out, so no bloom or vignette touches them.
    /// </summary>
    internal static class ActTwoGalleryText
    {
        const int Layer = 5;            // UI: StageWorld's camera doesn't draw it
        const float Unit = 100f;        // pixels
        static Camera _cam;
        static TextMesh _text;
        static readonly Dictionary<(int, int), RenderTexture> Targets = new();

        public static Texture2D Draw(string text, int width, int height, int size, Color ink, Color paper)
        {
            if (_cam == null) Build();
            if (!Targets.TryGetValue((width, height), out var target)) Targets[(width, height)] = target = new RenderTexture(width, height, 24) { antiAliasing = 4 };
            // about half its height to a letter: what doesn't fit is cut off rather than run over the edge
            int fits = Mathf.Max(4, Mathf.FloorToInt((width - 16) / (size * .52f)));
            _text.text = text.Length > fits ? text.Substring(0, fits - 2) + ".." : text;
            _text.fontSize = size * 2;
            _text.characterSize = 10f / (2f * Unit);
            _text.color = ink;
            _text.transform.localPosition = new Vector3(-width / (2f * Unit) + .08f, 0f, 10f);
            _cam.backgroundColor = paper;
            _cam.orthographicSize = height / (2f * Unit);
            _cam.aspect = width / (float)height;
            _cam.targetTexture = target;
            _cam.enabled = false;
            _cam.Render();
            var before = RenderTexture.active;
            RenderTexture.active = target;
            var shot = new Texture2D(width, height, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
            shot.Apply(false);
            RenderTexture.active = before;
            return shot;
        }

        static void Build()
        {
            var eye = new GameObject("Gallery text");
            eye.transform.position = new Vector3(0f, -500f, -10f);
            _cam = eye.AddComponent<Camera>();
            _cam.orthographic = true;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.cullingMask = 1 << Layer;
            var line = new GameObject("Line") { layer = Layer };
            line.transform.SetParent(eye.transform, false);
            _text = line.AddComponent<TextMesh>();
            _text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _text.anchor = TextAnchor.MiddleLeft;
            line.GetComponent<MeshRenderer>().sharedMaterial = _text.font.material;
        }

        public static void Release()
        {
            if (_cam != null)
            {
                _cam.targetTexture = null;
                Object.DestroyImmediate(_cam.gameObject);
            }
            (_cam, _text) = (null, null);
            foreach (var target in Targets.Values) if (target != null) { target.Release(); Object.DestroyImmediate(target); }
            Targets.Clear();
        }
    }
}
