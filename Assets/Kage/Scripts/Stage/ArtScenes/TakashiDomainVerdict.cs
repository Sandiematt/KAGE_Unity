using UnityEngine;

namespace Kage
{
    public sealed partial class TakashiDomainScene
    {
        // The verdict uses the same small colour table as Akari's changes of dress.
        // The light is in the blade, not in a full-screen pass on the camera.
        Material _grey;
        Texture3D _table;
        readonly Drawing _master = new(), _son = new();

        /// <summary>The verdict takes the violet of his echo's sky as it takes the gold of his own.</summary>
        void Bleach(bool on)
        {
            if (Foe == null || !Foe.IsEcho) return;
            using var voice = Vfx.As(!on);
            foreach (var r in _screen.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterial = MeshKit.Alpha;
        }

        void PrepareInk()
        {
            if (_grey != null || !SystemInfo.supports3DTextures) return;
            var shader = Resources.Load<Shader>("Kage/Repaint");
            if (shader == null || !shader.isSupported) return;
            const int size = 24;
            _table = new Texture3D(size, size, size, TextureFormat.RGBA32, false, true)
            {
                name = "The verdict", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var pixels = _table.GetPixelData<Color32>(0);
            int at = 0;
            for (int z = 0; z < size; z++)
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float light = Mathf.Sqrt(.32f * x * x + .57f * y * y + .11f * z * z) / (size - 1);
                        byte g = (byte)(255 * Mathf.Clamp01(light * 1.21f));
                        pixels[at++] = new Color32(g, g, g, 255);
                    }
            _table.Apply(false, true);
            _grey = new Material(shader) { name = "Black and white" };
            _grey.SetTexture("_PaintTwo", _table);
            _grey.SetTexture("_PaintThree", _table);
            _grey.SetFloat(AkariPaint.LevelId, 1);
        }

        void Ink()
        {
            if (_grey == null) return;
            _master.Show(Foe, _grey);
            _son.Show(Kage, _grey);
        }

        void Restore()
        {
            _master.Restore(_grey);
            _son.Restore(_grey);
        }

        sealed class Drawing
        {
            Renderer _picture;
            Material _original;
            MeshFilter _filter;
            Mesh _whole, _crop;
            Vector4 _rect;
            readonly Vector2[] _uv = new Vector2[4];
            readonly MaterialPropertyBlock _block = new();
            static readonly int Cell = Shader.PropertyToID("_MainTex_ST");

            public void Show(Fighter f, Material grey)
            {
                var sprites = f != null ? f.Sprites : null;
                Renderer picture = sprites == null ? null : sprites.Dressed ? sprites.Dresser.Picture : sprites.Body;
                if (_picture != picture)
                {
                    Restore(grey);
                    if (picture == null) return;
                    _picture = picture;
                    _original = picture.sharedMaterial;
                    if (sprites.Dressed)
                    {
                        // The dresser uses just a corner of its texture. Give that corner to the paint shader in the UVs.
                        _filter = picture.GetComponent<MeshFilter>();
                        _whole = _filter.sharedMesh;
                        if (_crop == null) _crop = Object.Instantiate(_whole);
                        _filter.sharedMesh = _crop;
                    }
                }
                if (_picture == null) return;
                if (_picture.sharedMaterial != grey) _picture.sharedMaterial = grey;
                if (_filter == null) return;
                _picture.GetPropertyBlock(_block);
                var rect = _block.GetVector(Cell);
                if (_rect == rect) return;
                _rect = rect;
                _uv[1] = new Vector2(0, rect.y);
                _uv[2] = new Vector2(rect.x, rect.y);
                _uv[3] = new Vector2(rect.x, 0);
                _crop.uv = _uv;
            }

            public void Restore(Material grey)
            {
                if (_picture != null && _picture.sharedMaterial == grey) _picture.sharedMaterial = _original;
                if (_filter != null && _filter.sharedMesh == _crop) _filter.sharedMesh = _whole;
                _filter = null;
                _picture = null;
            }

            public void Dispose() => MeshKit.DestroySafe(_crop);
        }

        void Dispose()
        {
            Restore();
            _master.Dispose();
            _son.Dispose();
            MeshKit.DestroySafe(_grey);
            MeshKit.DestroySafe(_table);
        }
    }
}
