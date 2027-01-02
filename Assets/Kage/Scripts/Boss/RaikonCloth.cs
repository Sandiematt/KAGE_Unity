using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The wind in Raikon's cloak, coat and plume (the owner, 2026-12-29: "raikon wind physics feels like a loop, make it flowyyy"). His sheets can't be drawn again, and standing he played 1.3
    /// seconds of drawings forwards and then the same ones backwards, so his cloth came back to the same place twice in every breath. Three things break that up, by the stage's own wind
    /// (<see cref="StageWind"/>):
    /// <list type="bullet">
    /// <item><b>The bend</b> (Kage/RaikonCloth): waves run out from his chest through whatever lies away from his body, and a gust lifts and leans it. Their clocks are turned by the wind, so
    /// they never fall in step with the drawings or with each other, and each swells and dies away by itself. The bend dies out before his limbs, face, armour, blade and scabbard: the points of
    /// his manifest say where they are. Nothing of the fight reads the picture, so no blow and no hurt circle moves.</item>
    /// <item><b>The drift</b> (<see cref="Idle"/>): he wanders through the standing drawings, slowly and never twice the same way. What is between two of them is made from both
    /// (<see cref="RaikonIdleFlow"/>), so no step from one to the next is seen.</item>
    /// <item><b>The breath</b> (<see cref="IdleBreath"/>): chest, head and blade rise and sink by a pixel or two.</item>
    /// </list>
    /// Smaller in a blow, so the drawn stroke reads as it was drawn. It does nothing headless, without the shader, or while his picture lies turned in a fall.
    /// </summary>
    [DefaultExecutionOrder(240)]        // after his picture is up, before RaikonAura draws round it
    public sealed class RaikonCloth : MonoBehaviour
    {
        public const string ShaderPath = "Kage/RaikonCloth";
        const int Bones = 13;           // as in the shader

        static readonly int CellId = Shader.PropertyToID("_Cell"), CellUvId = Shader.PropertyToID("_CellUv"), BoneId = Shader.PropertyToID("_Bone"), GirthId = Shader.PropertyToID("_Girth"),
            MiddleId = Shader.PropertyToID("_Middle"), GustId = Shader.PropertyToID("_Gust"), WaveId = Shader.PropertyToID("_Wave"), ClothId = Shader.PropertyToID("_Cloth"),
            SwellId = Shader.PropertyToID("_Swell"), NextId = Shader.PropertyToID("_Next"), NextUvId = Shader.PropertyToID("_NextUv"), FlowId = Shader.PropertyToID("_Flow"),
            FlowCellId = Shader.PropertyToID("_FlowCell"), FlowTileId = Shader.PropertyToID("_FlowTile"), FlowById = Shader.PropertyToID("_FlowBy");

        Fighter _f;
        Material _mat;
        bool _tried;
        readonly Vector4[] _bone = new Vector4[Bones], _girth = new Vector4[Bones];
        Vector4 _cell, _cellUv, _middle, _gust, _wave, _swell, _next, _nextUv, _flowCell, _flowTile, _flowBy;
        Vector2 _clocksA;
        float _clockB, _pull = 0.4f, _calm = 1f, _lastX;
        bool _hasLast;
        System.Func<SpriteClip, float, float> _idle;
        float _idleClock, _swingA, _swingB, _between, _blown;
        SpriteClip _asked;
        RaikonIdleFlow _flow;
        float[] _due;
        int[] _slot;
        int _image;

        /// <summary>Whether his picture is bent now: what is drawn round it has to bend with it.</summary>
        public bool Live { get; private set; }

        public static RaikonCloth Attach(Fighter f)
        {
            if (f == null) return null;
            var c = f.GetComponent<RaikonCloth>();
            if (c == null) c = f.gameObject.AddComponent<RaikonCloth>();
            c._f = f;
            return c;
        }

        /// <summary>A material that draws him or his outline with the bend; null without the shader.</summary>
        internal static Material Make(string name, UnityEngine.Rendering.BlendMode onto)
        {
            var shader = Resources.Load<Shader>(ShaderPath);
            if (shader == null || !shader.isSupported) return null;
            var m = new Material(shader) { name = name, renderQueue = 3000 };
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)onto);
            return m;
        }

        /// <summary>Gives a material this frame's bones, cell and wind.</summary>
        internal void ApplyTo(Material m)
        {
            m.SetVector(CellId, _cell);
            m.SetVector(CellUvId, _cellUv);
            m.SetVectorArray(BoneId, _bone);
            m.SetVectorArray(GirthId, _girth);
            m.SetVector(MiddleId, _middle);
            m.SetVector(GustId, _gust);
            m.SetVector(WaveId, _wave);
            m.SetVector(SwellId, _swell);
            // the way to the next drawing: _Next is nothing when he is drawn as he is
            m.SetVector(NextId, _next);
            if (_next != default)
            {
                m.SetVector(NextUvId, _nextUv);
                m.SetTexture(FlowId, _flow.map);
                m.SetVector(FlowCellId, _flowCell);
                m.SetVector(FlowTileId, _flowTile);
                m.SetVector(FlowById, _flowBy);
            }
            _f.Sprites.Breath?.Give(m);
            m.SetFloat(ClothId, 1f);
        }

        void LateUpdate() => Draw(Time.deltaTime);

        void Draw(float dt)
        {
            var s = _f != null ? _f.Sprites : null;
            if (s == null || Vfx.I == null || s.Body == null)
            {
                Live = false;
                if (_mat != null) _mat.SetFloat(ClothId, 0f);           // whatever is drawn next is drawn as it is
                return;
            }
            if (!_tried)
            {
                _tried = true;
                _mat = Make("Raikon in the wind", UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                if (_mat != null && _f.IsEcho) SpriteFighterView.Violet(_mat);
            }
            s.IdleAt = _idle ??= Idle;
            if (_mat == null) return;
            if (s.Body.sharedMaterial != _mat) s.Body.sharedMaterial = _mat;

            Move(dt);
            Live = s.Body.sprite != null && s.Body.transform.rotation == Quaternion.identity && Place(s);
            if (Live)
            {
                Morph(s);
                ApplyTo(_mat);
            }
            else _mat.SetFloat(ClothId, 0f);
        }

        void Move(float dt)
        {
            Vector2 at = _f.Pos;
            float speed = _hasLast && dt > 0f ? Mathf.Min(8f, Mathf.Abs(at.x - _lastX) / dt) : 0f;
            (_lastX, _hasLast) = (at.x, true);
            float force = Mathf.Min(1.25f, StageWind.Force(at.x) + 0.06f * speed);
            // cloth takes the wind a moment late, and lets it go more slowly than it takes it
            _pull = Mathf.Lerp(_pull, force, 1f - Mathf.Exp(-dt * (force > _pull ? 5f : 2.2f)));
            _calm = Mathf.MoveTowards(_calm, _f.IsAttacking ? 0.5f : 1f, dt * (_f.IsAttacking ? 8f : 2.5f));

            // The clocks never go back and are taken round by whole turns, where the shader's sines are the same.
            const float turn = Mathf.PI * 2f;
            _clocksA.x = Mathf.Repeat(_clocksA.x + dt * (2.6f + 5.2f * _pull), turn);
            _clocksA.y = Mathf.Repeat(_clocksA.y + dt * (3.7f + 8.1f * _pull), turn);
            _clockB = Mathf.Repeat(_clockB + dt * (1.7f + 3.1f * _pull), turn);
            // and each wave swells and dies away by itself, so no beat of theirs is ever heard twice
            _blown = Mathf.Repeat(_blown + dt * (0.6f + 0.5f * _pull), 3600f);
            float Swell(int seed, float pace) => 0.35f + 1.2f * Wind.Noise(seed, _blown * pace);
            _swell = new Vector4(Swell(921, 0.53f), Swell(923, 0.71f), Swell(927, 0.61f), 0f);
            _wave = new Vector4(_clocksA.x, _clocksA.y, _clockB, 0.07f * (_pull - 0.4f) * _calm);
            _gust = new Vector4(1f, (0.012f + 0.075f * (_pull - 0.35f)) * _calm, (0.014f + 0.042f * _pull) * _calm, 0f);
        }

        /// <summary>His cell on the sheet and in the world, and the pieces of him that stand still, from the drawing on show. False when it does not say where he is.</summary>
        bool Place(SpriteBridge s)
        {
            if (!s.Point(SpritePoint.Eyes, out var eyes, out _) || !s.Point(SpritePoint.Chest, out var chest, out _) || !s.Point(SpritePoint.Hips, out var hips, out _)) return false;
            var sprite = s.Body.sprite;
            if (sprite.texture == null) return false;
            Vector3 at = s.Body.transform.position, size = s.Body.transform.lossyScale;
            (_cell, _cellUv) = IdleBreath.Cell(sprite, s.Body.transform);
            _middle = chest;
            _gust.w = at.y;

            // Numbers are metres on him as he fights, 0.617 metres to a unit of his sheet. They are those of the broad body he has since 2026-12-31.
            float k = Mathf.Abs(size.y) / 0.617f, way = Mathf.Sign(size.x);
            (_pieces, _size) = (0, k);
            Vector2 hat = eyes + new Vector2(-0.095f * way, 0.09f) * k, brim = new Vector2(0.27f * k, 0f);
            Piece(hips, chest, 0.18f, 0.3f);
            Piece(chest, eyes, 0.17f, 0.26f);
            Piece(hat - brim, hat + brim, 0.1f, 0.2f);
            Arm(s, chest, SpritePoint.ElbowR, SpritePoint.HandR);
            Arm(s, chest, SpritePoint.ElbowL, SpritePoint.HandL);
            Leg(s, hips, SpritePoint.KneeR, SpritePoint.FootR);
            Leg(s, hips, SpritePoint.KneeL, SpritePoint.FootL);
            Piece(s.Weapon(0f), s.Weapon(1f), 0.045f, 0.2f);
            // the scabbard sticks out behind him in the moves that need it; he stands and walks without one, and that piece is his hips once more
            if (!s.Clip.loop && s.Point(SpritePoint.Scabbard, out var mouth, out _)) Piece(mouth, mouth + new Vector2(-0.62f * way, -0.16f) * k, 0.05f, 0.24f);
            else Piece(hips, hips, 0.05f, 0.24f);
            return true;
        }

        int _pieces;
        float _size;

        void Piece(Vector2 a, Vector2 b, float thick, float loosens)
        {
            _bone[_pieces] = new Vector4(a.x, a.y, b.x, b.y);
            _girth[_pieces++] = new Vector4(thick * _size, loosens * _size);
        }

        void Arm(SpriteBridge s, Vector2 chest, SpritePoint elbow, SpritePoint hand)
        {
            Joints(s, chest, elbow, hand, out var a, out var b);
            Piece(chest, a, 0.12f, 0.2f);
            Piece(a, b, 0.1f, 0.18f);
        }

        void Leg(SpriteBridge s, Vector2 hips, SpritePoint knee, SpritePoint foot)
        {
            Joints(s, hips, knee, foot, out var a, out var b);
            Piece(hips, a, 0.15f, 0.26f);
            Piece(a, b, 0.11f, 0.2f);
        }

        static void Joints(SpriteBridge s, Vector2 root, SpritePoint middle, SpritePoint end, out Vector2 a, out Vector2 b)
        {
            if (!s.Point(middle, out a, out _)) a = root;
            if (!s.Point(end, out b, out _)) b = a;
        }

        /// <summary>
        /// Where in his standing clip he is after <paramref name="seconds"/> of standing, in exposures: <see cref="SpriteBridge.IdleAt"/>. It names the drawing he has just passed, and
        /// <see cref="Between"/> how far he is on the way to the next. The clip was played there and back in 2.7 seconds, as fast as it goes, and the whole of him ran backwards every time it
        /// turned round. He drifts through it now, over some four seconds and never by the same way: two slow swings that never fall in step, each at the pace of the wind, and he comes to
        /// rest softly wherever he turns. It starts at the clip's first drawing, as before.
        /// </summary>
        public float Idle(SpriteClip clip, float seconds)
        {
            if (!clip.loop) { _between = -1f; return Mathf.Min(seconds * clip.fps, clip.frameCount - .01f); }
            if (!ReferenceEquals(clip, _asked)) Take(clip);
            if (seconds < _idleClock) (_idleClock, _swingA, _swingB) = (0f, 0f, 0f);
            float dt = seconds - _idleClock;
            _idleClock = seconds;
            const float turn = Mathf.PI * 2f;
            _swingA = Mathf.Repeat(_swingA + dt * turn / 9.4f * (0.25f + 1.4f * Wind.Noise(953, seconds * 0.19f) + 0.2f * _pull), turn);
            _swingB = Mathf.Repeat(_swingB + dt * turn / 4.1f * (0.25f + 1.4f * Wind.Noise(967, seconds * 0.27f) + 0.2f * _pull), turn);
            Drift = 0.5f - 0.35f * Mathf.Cos(_swingA) - 0.15f * Mathf.Cos(_swingB);

            while (_image > 0 && Drift < _due[_image]) _image--;
            while (_image < _due.Length - 2 && Drift >= _due[_image + 1]) _image++;
            _between = _due.Length < 2 ? 0f : Mathf.InverseLerp(_due[_image], _due[_image + 1], Drift);
            return (_slot[_image] + 0.5f) * clip.frameCount / clip.drawings.Length;
        }

        /// <summary>How far through the drawings of his standing clip he is, 0 the first to 1 the last.</summary>
        public float Drift { get; private set; }
        /// <summary>How far he is from the drawing on show to the next, 0 to 1.</summary>
        public float Between => Mathf.Max(0f, _between);

        /// <summary>The drawings of a clip in the order they lie on its sheet, which is the order they were drawn in, a place in it that shows each, and when each is due.</summary>
        void Take(SpriteClip clip)
        {
            (_asked, _image, _between) = (clip, 0, 0f);
            int last = 0;
            foreach (int image in clip.drawings) last = Mathf.Max(last, image);
            _slot = new int[last + 1];
            for (int i = clip.drawings.Length - 1; i >= 0; i--) _slot[clip.drawings[i]] = i;
            _flow = RaikonIdleFlow.Of(clip.id, last + 1);
            _due = _flow?.times;
            if (_due != null) return;
            _due = new float[last + 1];
            for (int i = 0; i <= last; i++) _due[i] = i / Mathf.Max(1f, last);
        }

        /// <summary>The drawing he is on the way to and the map of the way, for the shader. Nothing in any other clip.</summary>
        void Morph(SpriteBridge s)
        {
            _next = default;
            if (_flow == null || _between <= 0f || !ReferenceEquals(s.Clip, _asked) || _image + 1 >= _due.Length) return;
            var to = _asked.sprites[_image + 1];
            if (to == null || to.texture != s.Body.sprite.texture || s.Clip.At(s.Exposure) != _image) return;
            (_next, _nextUv) = IdleBreath.Cell(to, s.Body.transform);
            Vector3 at = s.Body.transform.position, size = s.Body.transform.lossyScale;
            float unit = 1f / to.pixelsPerUnit, wide = _asked.cellWidth * unit * size.x, high = _asked.cellHeight * unit * size.y;
            _flowCell = new Vector4(at.x - _asked.pivotNormalized[0] * wide, at.y - _asked.pivotNormalized[1] * high, 1f / wide, 1f / high);
            _flowTile = _flow.Tile(_image);
            _flowBy = new Vector4(wide * _flow.furthest, high * _flow.furthest, _between, _flow.Rim);
        }

        void OnDisable()
        {
            Live = false;
            var s = _f != null ? _f.Sprites : null;
            if (s == null) return;
            if (s.IdleAt == _idle) s.IdleAt = null;
            if (s.Body != null && _mat != null && s.Body.sharedMaterial == _mat) s.Body.sharedMaterial = MeshKit.Alpha;
        }

        void OnDestroy()
        {
            if (_mat != null) MeshKit.DestroySafe(_mat);
        }
    }
}
