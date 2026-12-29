using System;
using Kage.CombatLab;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace Kage
{
    /// <summary>One piece of gear as a dresser draws it: the model, its joints on the drawing on show, and what hangs on it.</summary>
    internal struct GearLayer
    {
        public GearModel model;
        public Vector3[] place;
        public Quaternion[] turn;
        /// <summary>Of each lock, y and z in the head's frame, millimetres. Null for a piece that has none.</summary>
        public Vector4[] drifts;
        public GearCloth[] cloths;
    }

    /// <summary>
    /// Puts gear on a drawing of the sprite Kage (ADR-0016). Into a texture at the sheet's own density go the gear, with its depth, and then the drawing with
    /// the depth of its sheet: what of him is in front covers the gear, sample for sample, and what is behind does not. The picture is shown by one quad in the
    /// sprite's place and order. The gear is drawn with two samples a pixel (one on a phone, <see cref="PlatformQuality.GearSamples"/>) in a buffer that is only borrowed; the drawing is copied texel for texel, so it does
    /// not change where there is no gear. An armour that is a whole outfit has his old clothes left out of the drawing (<see cref="KageUndress"/>).
    /// <para>It draws at once, outside any camera, in play mode and in edit mode.</para>
    /// </summary>
    public sealed class KageDresser : IDisposable
    {
        const int Step = 64, Most = 2048;
        /// <summary>A change of <see cref="Light"/> too small to see: under half a step of an 8 bit colour, even on a facet twice as bright as its paint.</summary>
        const float Unlit = 1f / 512f;
        const int InkPass = 0, FillPass = 1, ClothInkPass = 2, ClothFillPass = 3;

        static readonly int Turn = Shader.PropertyToID("_GearTurn"), Place = Shader.PropertyToID("_GearPlace"), Drift = Shader.PropertyToID("_GearDrift"),
            View = Shader.PropertyToID("_GearView"), Size = Shader.PropertyToID("_GearSize"), RimColour = Shader.PropertyToID("_GearRim"),
            Glow = Shader.PropertyToID("_GearGlow"), Depth = Shader.PropertyToID("_DepthTex"), Rect = Shader.PropertyToID("_BodyRect"),
            Sheet = Shader.PropertyToID("_BodySheet"), Deck = Shader.PropertyToID("_Deck"), MainSt = Shader.PropertyToID("_MainTex_ST");

        static Material _gear, _sheet, _shown;
        static Mesh _quad;
        static bool _missing;

        readonly SpriteRenderer _body;
        readonly MeshRenderer _picture;
        readonly CommandBuffer _list = new() { name = "Dress Kage" };
        readonly MaterialPropertyBlock _block = new(), _tint = new();
        readonly Vector4[] _turn = new Vector4[GearSpace.MostBones], _place = new Vector4[GearSpace.MostBones], _drift = new Vector4[GearSpace.MostLocks];
        readonly KageUndress _undress = new();
        RenderTexture _texture;
        int _wide, _tall;               // the part of the texture that is in use

        /// <summary>How much brighter than its paint a glowing facet is drawn, 1 as painted. For an effect that lets a stone pulse.</summary>
        public float Light { get; set; } = 1f;
        /// <summary>
        /// Picture pixels for each pixel of the sheet, 1 or 2. At 2 the gear stays crisp where a screen shows him twice as large as a fight does, and his
        /// drawing is as soft there as the sheet makes it. A phone or a browser draws 1 whatever is asked for.
        /// </summary>
        public int Density { get; set; } = 1;
        /// <summary>Called when he is taken down, for what else has to go with him.</summary>
        internal Action Gone;
        /// <summary>The quad that shows him, a child of the sprite.</summary>
        public Renderer Picture => _picture;
        public bool Shown => _picture != null && _picture.enabled;
        /// <summary>True once there is a picture and the graphics card still has it.</summary>
        internal bool Whole => _texture != null && _texture.IsCreated();
        float _lit = float.NaN;
        /// <summary>True when the picture has to be drawn again though nothing of him has moved: it is lost, or <see cref="Light"/> has changed.</summary>
        internal bool Stale => !Whole || !(Mathf.Abs(_lit - Light) < Unlit);      // so written that NaN, no picture yet, is stale

        internal KageDresser(SpriteRenderer body)
        {
            _body = body;
            var go = new GameObject("Dressed") { layer = body.gameObject.layer };
            go.transform.SetParent(body.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = Quad;
            _picture = go.AddComponent<MeshRenderer>();
            _picture.sharedMaterial = Ready ? _shown : null;
            _picture.shadowCastingMode = ShadowCastingMode.Off;
            _picture.receiveShadows = false;
            _picture.lightProbeUsage = LightProbeUsage.Off;
            _picture.reflectionProbeUsage = ReflectionProbeUsage.Off;
            _picture.enabled = false;
            go.AddComponent<GearHolder>().dresser = this;
        }

        /// <summary>False without a graphics card, or when a shader is not in the build.</summary>
        internal static bool Ready
        {
            get
            {
                if (_gear != null && _sheet != null && _shown != null) return true;
                if (_missing || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return false;
                _gear = Load("KageGear");
                _sheet = Load("KageBody");
                _shown = Load("KageDressed");
                if (_shown != null) _shown.renderQueue = 3000;
                return !_missing;
            }
        }

        static Material Load(string name)
        {
            var shader = Resources.Load<Shader>("Kage/Gear/" + name);
            if (shader != null && shader.isSupported) return new Material(shader) { name = name, hideFlags = HideFlags.HideAndDontSave };
            _missing = true;
            Debug.LogWarning($"Resources/Kage/Gear/{name}.shader is {(shader == null ? "missing" : "not supported here")}: the sprite Kage wears no gear.");
            return null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            _missing = false;
            _gear = _sheet = _shown = null;
            _quad = null;
        }

        /// <summary>A unit square from its bottom left corner.</summary>
        static Mesh Quad
        {
            get
            {
                if (_quad != null) return _quad;
                _quad = Square(1f, 1f);
                _quad.hideFlags = HideFlags.HideAndDontSave;
                return _quad;
            }
        }

        static Mesh Square(float u, float v)
        {
            var mesh = new Mesh
            {
                name = "Dressed", vertices = new[] { Vector3.zero, Vector3.up, new Vector3(1f, 1f, 0f), Vector3.right },
                uv = new[] { Vector2.zero, new Vector2(0f, v), new Vector2(u, v), new Vector2(u, 0f) }, colors = new[] { Color.white, Color.white, Color.white, Color.white },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
            };
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Draws a picture of a clip with the first <paramref name="count"/> of <paramref name="layers"/> on it, and leaves it in the texture. False when it
        /// can't, and the plain sprite has to do. <paramref name="deck"/> is where the floor lies, millimetres up from his feet: his own body is never drawn
        /// under it, and neither is his gear.
        /// </summary>
        internal bool Draw(SpriteClip clip, int image, Texture2D depth, GearLayer[] layers, int count, float deck = 0f)
        {
            if (!Ready || depth == null || count == 0) return false;
            var drawing = clip.images[image];
            var sprite = clip.sprites[image];
            var sheet = sprite != null ? sprite.texture : null;
            if (sheet == null) return false;

            // Everything is counted in the picture's pixels from his foot pivot. The drawing's own corner lies a part of a pixel off, and the texture starts
            // whole pixels from it, so that texel falls on texel.
            int fine = Mathf.Clamp(Density, 1, PlatformQuality.MostGearDensity);
            float density = fine * clip.cellHeight / GearSpace.CellMm;
            int w = drawing.rect[2] * fine, h = drawing.rect[3] * fine;
            var corner = new Vector2(-drawing.anchor[0] * w, -drawing.anchor[1] * h);
            Vector2 low = corner, high = corner + new Vector2(w, h);
            for (int i = 0; i < count; i++) Enclose(layers[i], density, ref low, ref high);
            low.y = Mathf.Max(low.y, Mathf.Min(corner.y, deck * density));
            int left = Beyond(corner.x - low.x), below = Beyond(corner.y - low.y);
            (_wide, _tall) = (Mathf.Min(Most, left + w + Beyond(high.x - corner.x - w)), Mathf.Min(Most, below + h + Beyond(high.y - corner.y - h)));
            var origin = corner - new Vector2(left, below);
            Reserve(_wide, _tall);

            var wide = Descriptor(_texture.width, _texture.height, true);
            var buffer = RenderTexture.GetTemporary(wide);
            _list.Clear();
            _list.SetRenderTarget(buffer);
            _list.ClearRenderTarget(true, true, Color.clear, 1f);
            var size = new Vector4(2f / _texture.width, 2f / _texture.height, 0f, 0f);
            for (int i = 0; i < count; i++) Put(layers[i], new Vector4(-origin.x, -origin.y, density, 0f), size, deck);
            _block.Clear();
            _block.SetTexture(MeshKit.PropMainTex, sheet);
            _block.SetTexture(Depth, depth);
            _block.SetVector(Rect, new Vector4(left, below, w, h));
            _block.SetVector(Sheet, new Vector4(drawing.rect[0], drawing.rect[1], 1f / fine, 0f));
            _block.SetVector(Size, size);
            KageUndress.Leave(_block);
            for (int i = 0; i < count; i++)
            {
                if (layers[i].model.Dress is not { } dress) continue;
                _undress.Find(layers[i].place, layers[i].turn, drawing);
                _undress.Give(_block, dress, new Vector2(drawing.rect[0] + drawing.anchor[0] * drawing.rect[2], drawing.rect[1] + drawing.anchor[1] * drawing.rect[3]),
                    GearSpace.CellMm / clip.cellHeight);
                break;
            }
            _list.DrawMesh(Quad, Matrix4x4.identity, _sheet, 0, 0, _block);
            if (wide.bindMS) _list.ResolveAntiAliasedSurface(buffer, _texture);
            else _list.Blit(buffer, _texture);

            var active = RenderTexture.active;
            bool encode = GL.sRGBWrite;
            GL.sRGBWrite = QualitySettings.activeColorSpace == ColorSpace.Linear;       // it may be off outside a camera's own rendering
            Graphics.ExecuteCommandBuffer(_list);
            GL.sRGBWrite = encode;
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(buffer);

            _lit = Light;
            float unit = 1f / (sprite.pixelsPerUnit * fine);
            _picture.transform.localPosition = new Vector3(origin.x * unit, origin.y * unit, 0f);
            _picture.transform.localScale = new Vector3(_wide * unit, _tall * unit, 1f);
            return true;
        }

        static int Beyond(float pixels) => pixels <= 0f ? 0 : Mathf.CeilToInt(pixels) + 1;

        /// <summary>Widens the picture by what a piece needs, from the boxes round what each joint holds.</summary>
        static void Enclose(in GearLayer layer, float density, ref Vector2 low, ref Vector2 high)
        {
            var model = layer.model;
            float swing = 0f;
            if (layer.drifts != null)
                for (int i = 0; i < model.Locks.Length; i++) swing = Mathf.Max(swing, Mathf.Max(Mathf.Abs(layer.drifts[i].x), Mathf.Abs(layer.drifts[i].y)));
            for (int b = 0; model.Mesh != null && b < model.Boxes.Length; b++)
            {
                var (middle, half, any) = model.Boxes[b];
                if (!any) continue;
                var turn = layer.turn[b];
                Vector3 at = layer.place[b] + turn * middle, x = turn * new Vector3(half.x, 0f, 0f), y = turn * new Vector3(0f, half.y, 0f), z = turn * new Vector3(0f, 0f, half.z);
                var reach = new Vector2(Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y) + swing, Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z) + swing);
                Take(GearSpace.Picture(at), reach, density, ref low, ref high);
            }
            if (layer.cloths == null) return;
            foreach (var cloth in layer.cloths)
            {
                var box = cloth.Mesh.bounds;
                Take(GearSpace.Picture(box.center), new Vector2(box.extents.y, box.extents.z), density, ref low, ref high);
            }
        }

        static void Take(Vector2 at, Vector2 reach, float density, ref Vector2 low, ref Vector2 high)
        {
            // a chain gone astray must not ask for a picture as large as the stage
            const float far = 1.4f * GearSpace.CellMm;
            if (!(at.sqrMagnitude < far * far) || !(reach.sqrMagnitude < far * far)) return;
            low = Vector2.Min(low, (at - reach) * density);
            high = Vector2.Max(high, (at + reach) * density);
        }

        void Put(in GearLayer layer, Vector4 view, Vector4 size, float deck)
        {
            var model = layer.model;
            for (int b = 0; b < model.Bind.Length; b++)
            {
                var turn = layer.turn[b];
                _turn[b] = new Vector4(turn.x, turn.y, turn.z, turn.w);
                _place[b] = layer.place[b] - turn * model.Bind[b];
            }
            Array.Clear(_drift, 0, _drift.Length);
            if (layer.drifts != null) Array.Copy(layer.drifts, _drift, Mathf.Min(_drift.Length, layer.drifts.Length));
            _block.Clear();
            _block.SetVectorArray(Turn, _turn);
            _block.SetVectorArray(Place, _place);
            _block.SetVectorArray(Drift, _drift);
            _block.SetVector(View, view);
            _block.SetVector(Size, size);
            _block.SetVector(RimColour, new Vector4(model.Rim.r / 255f, model.Rim.g / 255f, model.Rim.b / 255f, 1f));      // sRGB: the shader turns it linear
            _block.SetFloat(Glow, Light);
            _block.SetFloat(Deck, deck);
            if (model.Mesh != null)
            {
                if (model.Mesh.GetSubMesh(1).indexCount > 0) _list.DrawMesh(model.Mesh, Matrix4x4.identity, _gear, 1, InkPass, _block);
                _list.DrawMesh(model.Mesh, Matrix4x4.identity, _gear, 0, FillPass, _block);
            }
            if (layer.cloths == null) return;
            foreach (var cloth in layer.cloths)
            {
                _list.DrawMesh(cloth.Mesh, Matrix4x4.identity, _gear, 0, ClothInkPass, _block);
                _list.DrawMesh(cloth.Mesh, Matrix4x4.identity, _gear, 0, ClothFillPass, _block);
            }
        }

        static RenderTextureDescriptor Descriptor(int w, int h, bool buffer)
        {
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            var d = new RenderTextureDescriptor(w, h, linear ? GraphicsFormat.R8G8B8A8_SRGB : GraphicsFormat.R8G8B8A8_UNorm,
                buffer ? SystemInfo.GetGraphicsFormat(DefaultFormat.DepthStencil) : GraphicsFormat.None, 1) { msaaSamples = 1, useMipMap = false, autoGenerateMips = false };
            if (!buffer) return d;
            d.msaaSamples = PlatformQuality.GearSamples;
            if (d.msaaSamples == 1) return d;
            d.msaaSamples = Mathf.Max(1, SystemInfo.GetRenderTextureSupportedMSAASampleCount(d));
            d.bindMS = d.msaaSamples > 1 && SystemInfo.supportsMultisampledTextures != 0;
            return d;
        }

        /// <summary>Makes the texture large enough. It only grows, in steps, so a run through his moves asks for a new one a few times at most.</summary>
        void Reserve(int w, int h)
        {
            if (_texture != null && _texture.width >= w && _texture.height >= h)
            {
                if (!_texture.IsCreated()) _texture.Create();
                return;
            }
            int Room(int needed, int had) => Mathf.Min(Most, Mathf.Max(had, (needed + Step - 1) / Step * Step));
            (w, h) = (Room(w, _texture != null ? _texture.width : 0), Room(h, _texture != null ? _texture.height : 0));
            Drop();
            _texture = new RenderTexture(Descriptor(w, h, false))
            {
                name = "Dressed Kage", hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp,
            };
            _texture.Create();
        }

        void Drop()
        {
            if (_texture == null) return;
            _texture.Release();
            MeshKit.DestroySafe(_texture);
            _texture = null;
        }

        /// <summary>Shows the picture, or hides it, with the flash, the tint and the place in the order that the sprite has, and with his breath in it, null for none.</summary>
        internal void Show(bool shown, Color flashColour, float flash, float alpha, IdleBreath breath = null)
        {
            if (_picture == null) return;
            _picture.enabled = shown;
            if (!shown) return;
            if (_picture.sharedMaterial != _shown) _picture.sharedMaterial = _shown;
            _picture.sortingLayerID = _body.sortingLayerID;
            _picture.sortingOrder = _body.sortingOrder;
            _picture.forceRenderingOff = _body.forceRenderingOff;
            _tint.Clear();
            _tint.SetTexture(MeshKit.PropMainTex, _texture);
            _tint.SetVector(MainSt, new Vector4(_wide / (float)_texture.width, _tall / (float)_texture.height, 0f, 0f));
            _tint.SetVector(MeshKit.PropColor, new Vector4(1f, 1f, 1f, alpha));
            _tint.SetColor(MeshKit.PropFlashColor, flashColour);
            _tint.SetFloat(MeshKit.PropFlash, flash);
            breath?.Give(_tint, true);
            _picture.SetPropertyBlock(_tint);
        }

        /// <summary>
        /// A copy of the picture on show, as a mesh under <paramref name="root"/>, for the ghosts and doubles that fade, tint and cut it: they find one
        /// MeshRenderer with its texture in <c>_MainTex</c> and treat it as they do the copy of a sheet. The copy keeps pixels of its own until the object
        /// is destroyed, and its texture then goes back to the pool.
        /// </summary>
        internal MeshRenderer Copy(GameObject root, int order)
        {
            if (!Shown || !Whole) return null;
            var kept = RenderTexture.GetTemporary(_texture.descriptor);
            kept.filterMode = FilterMode.Bilinear;
            kept.wrapMode = TextureWrapMode.Clamp;
            if (!kept.IsCreated()) kept.Create();
            if ((SystemInfo.copyTextureSupport & CopyTextureSupport.Basic) != 0) Graphics.CopyTexture(_texture, kept);
            else Graphics.Blit(_texture, kept);
            var mesh = Square(_wide / (float)_texture.width, _tall / (float)_texture.height);
            var holder = root.AddComponent<GearHolder>();
            (holder.texture, holder.mesh) = (kept, mesh);
            var r = MeshKit.MakeRenderer("Dressed", root.transform, mesh, _shown, order);
            var block = new MaterialPropertyBlock();
            block.SetTexture(MeshKit.PropMainTex, kept);
            r.SetPropertyBlock(block);
            var t = _picture.transform;
            r.transform.SetPositionAndRotation(t.position, t.rotation);
            r.transform.localScale = t.lossyScale;
            return r;
        }

        public void Dispose()
        {
            Gone?.Invoke();
            Gone = null;
            Drop();
            _list.Release();
        }
    }

    /// <summary>Lets go of textures when the object that shows them is destroyed, in edit mode too.</summary>
    [ExecuteAlways]
    sealed class GearHolder : MonoBehaviour
    {
        internal KageDresser dresser;
        internal RenderTexture texture;
        internal Mesh mesh;

        void OnDestroy()
        {
            dresser?.Dispose();
            if (texture != null) RenderTexture.ReleaseTemporary(texture);
            if (mesh != null) MeshKit.DestroySafe(mesh);
            (dresser, texture, mesh) = (null, null, null);
        }
    }
}
