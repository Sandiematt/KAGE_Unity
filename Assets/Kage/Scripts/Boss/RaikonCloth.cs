using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The wind in Raikon's cloak, coat and plume (the owner, 2026-12-29: "raikon wind physics feels like a loop, make it flowyyy"). His sheets can't be drawn again, and standing he plays 2.7
    /// seconds of drawings forwards and then the same ones backwards, so his cloth came back to the same place twice in every breath. Two things break that up, both by the stage's own wind
    /// (<see cref="StageWind"/>):
    /// <list type="bullet">
    /// <item><b>The bend</b> (Kage/RaikonCloth): waves run out from his chest through whatever lies away from his body, and a gust lifts and leans it. Their clocks are turned by the wind, so
    /// they never fall in step with the drawings or with each other. His limbs, face, armour, blade and scabbard stand exactly where they are drawn: the points of his manifest say where they
    /// are, and the bend dies out before them. Nothing of the fight reads the picture, so no blow and no hurt circle moves.</item>
    /// <item><b>The breath</b> (<see cref="Idle"/>): how fast the standing drawings go by follows the gusts, and they turn round somewhere else each time.</item>
    /// </list>
    /// Smaller in a blow, so the drawn stroke reads as it was drawn. It does nothing headless, without the shader, or while his picture lies turned in a fall.
    /// </summary>
    [DefaultExecutionOrder(240)]        // after his picture is up, before RaikonAura draws round it
    public sealed class RaikonCloth : MonoBehaviour
    {
        public const string ShaderPath = "Kage/RaikonCloth";
        const int Bones = 13;           // as in the shader

        static readonly int CellId = Shader.PropertyToID("_Cell"), CellUvId = Shader.PropertyToID("_CellUv"), BoneId = Shader.PropertyToID("_Bone"), GirthId = Shader.PropertyToID("_Girth"),
            MiddleId = Shader.PropertyToID("_Middle"), GustId = Shader.PropertyToID("_Gust"), WaveId = Shader.PropertyToID("_Wave"), ClothId = Shader.PropertyToID("_Cloth");

        Fighter _f;
        Material _mat;
        bool _tried;
        readonly Vector4[] _bone = new Vector4[Bones], _girth = new Vector4[Bones];
        Vector4 _cell, _cellUv, _middle, _gust, _wave;
        Vector2 _clocksA;
        float _clockB, _pull = 0.4f, _calm = 1f, _lastX;
        bool _hasLast;
        System.Func<SpriteClip, float, float> _idle;
        float _idleClock, _breath;
        SpriteClip _asked;
        bool _backAndForth;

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
            }
            s.IdleAt = _idle ??= Idle;
            if (_mat == null) return;
            if (s.Body.sharedMaterial != _mat) s.Body.sharedMaterial = _mat;

            Move(dt);
            Live = s.Body.sprite != null && s.Body.transform.rotation == Quaternion.identity && Place(s);
            if (Live) ApplyTo(_mat);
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
            _wave = new Vector4(_clocksA.x, _clocksA.y, _clockB, 0.07f * (_pull - 0.4f) * _calm);
            _gust = new Vector4(1f, (0.012f + 0.075f * (_pull - 0.35f)) * _calm, (0.014f + 0.042f * _pull) * _calm, 0f);
        }

        /// <summary>His cell on the sheet and in the world, and the pieces of him that stand still, from the drawing on show. False when it does not say where he is.</summary>
        bool Place(SpriteBridge s)
        {
            if (!s.Point(SpritePoint.Eyes, out var eyes, out _) || !s.Point(SpritePoint.Chest, out var chest, out _) || !s.Point(SpritePoint.Hips, out var hips, out _)) return false;
            var sprite = s.Body.sprite;
            var texture = sprite.texture;
            Rect rect = sprite.rect;
            Vector2 pivot = sprite.pivot;
            float unit = 1f / sprite.pixelsPerUnit;
            Vector3 at = s.Body.transform.position, size = s.Body.transform.lossyScale;
            _cell = new Vector4(at.x - pivot.x * unit * size.x, at.y - pivot.y * unit * size.y, at.x + (rect.width - pivot.x) * unit * size.x, at.y + (rect.height - pivot.y) * unit * size.y);
            _cellUv = new Vector4(rect.xMin / texture.width, rect.yMin / texture.height, rect.xMax / texture.width, rect.yMax / texture.height);
            _middle = chest;
            _gust.w = at.y;

            // Numbers are metres on him as he fights, 0.617 metres to a unit of his sheet.
            float k = Mathf.Abs(size.y) / 0.617f, way = Mathf.Sign(size.x);
            (_pieces, _size) = (0, k);
            Vector2 hat = eyes + new Vector2(-0.06f * way, 0.13f) * k, brim = new Vector2(0.25f * k, 0f);
            Piece(hips, chest, 0.15f, 0.3f);
            Piece(chest, eyes, 0.13f, 0.26f);
            Piece(hat - brim, hat + brim, 0.1f, 0.2f);
            Arm(s, chest, SpritePoint.ElbowR, SpritePoint.HandR);
            Arm(s, chest, SpritePoint.ElbowL, SpritePoint.HandL);
            Leg(s, hips, SpritePoint.KneeR, SpritePoint.FootR);
            Leg(s, hips, SpritePoint.KneeL, SpritePoint.FootL);
            Piece(s.Weapon(0f), s.Weapon(1f), 0.045f, 0.2f);
            // the scabbard sticks out behind him; without a point for it, his hips once more
            if (s.Point(SpritePoint.Scabbard, out var mouth, out _)) Piece(mouth, mouth + new Vector2(-0.62f * way, -0.16f) * k, 0.05f, 0.24f);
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
            Piece(chest, a, 0.08f, 0.2f);
            Piece(a, b, 0.07f, 0.18f);
        }

        void Leg(SpriteBridge s, Vector2 hips, SpritePoint knee, SpritePoint foot)
        {
            Joints(s, hips, knee, foot, out var a, out var b);
            Piece(hips, a, 0.1f, 0.26f);
            Piece(a, b, 0.08f, 0.2f);
        }

        static void Joints(SpriteBridge s, Vector2 root, SpritePoint middle, SpritePoint end, out Vector2 a, out Vector2 b)
        {
            if (!s.Point(middle, out a, out _)) a = root;
            if (!s.Point(end, out b, out _)) b = a;
        }

        /// <summary>
        /// Where in his standing clip he is after <paramref name="seconds"/> of standing, in exposures: <see cref="SpriteBridge.IdleAt"/>. The clip is a breath there and back. Its pace follows the wind and
        /// a slow noise, and it turns round a little earlier or later each time, so no two breaths are alike. It starts at the clip's first drawing, as before.
        /// </summary>
        public float Idle(SpriteClip clip, float seconds)
        {
            if (!clip.loop) return Mathf.Min(seconds * clip.fps, clip.frameCount - .01f);
            if (!ReferenceEquals(clip, _asked)) (_asked, _backAndForth) = (clip, BackAndForth(clip));
            if (seconds < _idleClock) (_idleClock, _breath) = (0f, 0f);
            float dt = seconds - _idleClock;
            _idleClock = seconds;
            float pace = 0.62f + 0.7f * Wind.Noise(911, seconds * 0.43f) + 0.18f * _pull;
            if (!_backAndForth)
            {
                _breath = Mathf.Repeat(_breath + dt * clip.fps * pace, clip.frameCount);
                return _breath;
            }
            float half = clip.frameCount * 0.5f;
            _breath += dt * clip.fps / half * Mathf.PI * pace;
            const float soft = 0.95f;           // there and back in a straight line, its corners rounded
            float there = 0.5f - Mathf.Asin(soft * Mathf.Cos(_breath)) / (2f * Mathf.Asin(soft));
            float settled = Mathf.Min(1f, seconds / 3f);
            float from = 0.34f * Wind.Noise(917, seconds * 0.29f) * settled, to = 1f - 0.34f * Wind.Noise(919, seconds * 0.23f) * settled;
            return half * Mathf.Lerp(from, to, there);
        }

        /// <summary>Whether a clip plays its drawings there and then back again.</summary>
        public static bool BackAndForth(SpriteClip clip)
        {
            var d = clip.drawings;
            for (int i = 1; i < d.Length; i++) if (d[i] != d[d.Length - i]) return false;
            return d.Length > 2;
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
