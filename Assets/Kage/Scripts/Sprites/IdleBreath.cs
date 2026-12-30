using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The breath of a sprite fighter who stands still (the owner, 2026-12-29: "Kage's breathing in the idle state currently feels very shaky"). His Idle was drawn as eight exposures at
    /// twelve a second, so a whole breath took two thirds of a second and his hips bobbed with it, and since the sheets were thinned its drawings stood unevenly long. He stands in one
    /// drawing now, and the breath is a bend of the finished picture (Resources/Kage/Breath.hlsl), worked out at the screen's own rate: chest, shoulders, head, weapon and gear rise and sink
    /// by some two pixels of his sheet in about three and a half seconds, his feet stand, and his scarf runs in the wind.
    /// <para>It goes by the fighter's own time, so a hit-stop holds it. It grows from nothing as he comes to stand and is gone a tenth of a second after he stops, so no change of clip jumps.
    /// Nothing of the fight reads the picture: points of the drawing, hits and hurt circles are where they were.</para>
    /// </summary>
    public sealed class IdleBreath
    {
        /// <summary>Seconds of one breath at rest, and straight after a fight.</summary>
        public const float Calm = 3.6f, Spent = 2.3f;
        const float Settles = .7f, Leaves = .1f;            // seconds the breath takes to come up as he comes to stand, and to be gone
        const float Tires = 2.5f, Rests = 6f;               // seconds of fighting that put him out of breath, and of standing that give it back
        const float In = .42f, Out = .5f;                   // parts of a breath: in, out, and what is left he waits
        const float HeadLate = .05f;                        // of a breath the head comes after the chest
        const float Lift = .025f, HeadLift = .028f, Swell = .012f, Sway = .011f, Scarf = .046f, Ripple = .019f;      // units of a sheet, 75 pixels each
        const float ChestUp = .6f, ChestAhead = .02f;       // where his chest is over his hips, for a drawing that does not say

        static readonly int AtId = Shader.PropertyToID("_BreathAt"), ById = Shader.PropertyToID("_BreathBy"), BodyId = Shader.PropertyToID("_BreathBody"), WaveId = Shader.PropertyToID("_BreathWave"),
            BladeId = Shader.PropertyToID("_BreathBlade"), OffId = Shader.PropertyToID("_BreathOff"), CellId = Shader.PropertyToID("_Cell"), CellUvId = Shader.PropertyToID("_CellUv");
        static readonly Vector4 Nowhere = new(0f, 99f, 0f, 99f);

        static Material _material;
        static bool _tried;
        /// <summary>Draws a bare sprite with the breath in it, for everybody who breathes; null headless or without the shader.</summary>
        internal static Material Material
        {
            get
            {
                if (_material != null || _tried) return _material;
                _tried = true;
                var shader = Resources.Load<Shader>("Kage/Breath");
                if (shader != null && shader.isSupported) _material = new Material(shader) { name = "Breath", hideFlags = HideFlags.HideAndDontSave, renderQueue = 3000 };
                return _material;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => (_material, _tried) = (null, false);

        readonly float _much;               // of all this, 1 for Kage
        readonly bool _scarf;
        float _phase, _on, _spent, _clock, _waveA, _waveB;
        Vector4 _at, _by, _body, _blade = Nowhere, _off = Nowhere;

        public IdleBreath(float much, bool scarf) => (_much, _scarf) = (much, scarf);

        /// <summary>How much of the breath shows, 0 to 1, how far on this breath is, 0 to 1, and how far he is out of breath, 0 to 1.</summary>
        public float On => _on;
        /// <summary>The same as it is drawn, eased at both ends.</summary>
        public float Shown => Mathf.SmoothStep(0f, 1f, _on);
        public float Phase => _phase;
        public float Exertion => _spent;

        /// <summary>How full his chest is at a point of a breath, 0 empty to 1: in, a little slower out, and a rest. Smooth all round.</summary>
        public static float Full(float phase)
        {
            phase = Mathf.Repeat(phase, 1f);
            if (phase < In) return .5f - .5f * Mathf.Cos(Mathf.PI * phase / In);
            return phase < In + Out ? .5f + .5f * Mathf.Cos(Mathf.PI * (phase - In) / Out) : 0f;
        }

        /// <summary>Goes on by <paramref name="dt"/> seconds of his own time.</summary>
        public void Step(float dt, bool stands, bool works)
        {
            _spent = Mathf.MoveTowards(_spent, works ? 1f : 0f, dt / (works ? Tires : Rests));
            if (_on <= 0f && !stands) return;
            if (_on <= 0f) _phase = 0f;                     // he comes to stand with his chest empty, as he is drawn, and breathes in
            _on = Mathf.MoveTowards(_on, stands ? 1f : 0f, dt / (stands ? Settles : Leaves));
            _clock = Mathf.Repeat(_clock + dt, 3600f);
            // no breath is quite as long as the last
            float whole = Mathf.Lerp(Calm, Spent, _spent) * (.92f + .16f * Wind.Noise(431, _clock * .19f));
            _phase = Mathf.Repeat(_phase + dt / whole, 1f);
            const float turn = Mathf.PI * 2f;
            _waveA = Mathf.Repeat(_waveA + dt * (2.1f + 1.5f * Wind.Noise(433, _clock * .31f)), turn);
            _waveB = Mathf.Repeat(_waveB + dt * (3.2f + 2.3f * Wind.Noise(439, _clock * .37f)), turn);
            float deep = _much * Mathf.Lerp(1f, 1.2f, _spent) * (.94f + .12f * Wind.Noise(443, _clock * .23f));
            float chest = Full(_phase) * deep;
            _by = new Vector4(Lift * chest, HeadLift * Full(_phase - HeadLate) * deep, Swell * chest, Sway * _much * (2f * Wind.Noise(449, _clock * .27f) - 1f));
        }

        /// <summary>Where he is in the picture on show: his chest, his hips and his weapons, from the manifest.</summary>
        public void Place(SpriteClip clip, SpriteExposure image, Vector2 feet, float facing, float scale)
        {
            Vector2 Units(Vector2 uv) => new((uv.x - clip.pivotNormalized[0]) * clip.cellWidth / clip.sprites[0].pixelsPerUnit, (uv.y - clip.pivotNormalized[1]) * clip.cellHeight / clip.sprites[0].pixelsPerUnit);
            var hips = image.pivot is { Length: 2 } p ? Units(new Vector2(p[0], p[1])) : new Vector2(0f, 1.4f);
            var chest = image.Point(SpritePoint.Chest, out var uv, out _) ? Units(uv) : hips + new Vector2(ChestAhead, ChestUp);
            _at = new Vector4(feet.x + facing * chest.x * scale, feet.y + chest.y * scale, facing / scale, Shown);
            float gust = _scarf ? .75f + .5f * Wind.Noise(457, _clock * .29f) : 0f;
            _body = new Vector4(hips.y - chest.y, -chest.y, Scarf * gust, Ripple * gust);
            Vector4 Along(float[] hilt, float[] tip)
            {
                if (hilt is not { Length: 2 } || tip is not { Length: 2 }) return Nowhere;
                Vector2 a = Units(new Vector2(hilt[0], hilt[1])) - chest, b = Units(new Vector2(tip[0], tip[1])) - chest;
                return new Vector4(a.x, a.y, b.x, b.y);
            }
            (_blade, _off) = (Along(image.Blade_Hilt, image.Blade_Tip), Along(image.Off_Hilt, image.Off_Tip));
        }

        /// <summary>The way a place in the world is carried now, metres: the sum the shader does, without the scarf.</summary>
        public Vector2 Carries(Vector2 world)
        {
            if (_on <= 0f) return default;
            Vector2 p = new((world.x - _at.x) * _at.z, (world.y - _at.y) * Mathf.Abs(_at.z));
            float up = Rise(_body.x, .1f, p.y), y = up * Mathf.Lerp(_by.x, _by.y, Rise(.12f, .42f, p.y));
            float x = _by.z * Rise(_body.x, -.05f, p.y) * (1f - Rise(.02f, .4f, p.y)) * p.x / (Mathf.Abs(p.x) + .3f) + _by.w * Rise(_body.y + .3f, .4f, p.y);
            return new Vector2(x / _at.z, y / Mathf.Abs(_at.z)) * _at.w;
            static float Rise(float from, float to, float v) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, v));
        }

        /// <summary>Hands the shader this frame's breath. A picture that lies turned in a fall has none.</summary>
        internal void Give(MaterialPropertyBlock block, bool upright)
        {
            block.SetVector(AtId, upright && _on > 0f ? _at : Vector4.zero);
            if (!upright || _on <= 0f) return;
            block.SetVector(ById, _by);
            block.SetVector(BodyId, _body);
            block.SetVector(WaveId, new Vector4(_waveA, _waveB, 0f, 0f));
            block.SetVector(BladeId, _blade);
            block.SetVector(OffId, _off);
        }

        /// <summary>The same for a material of his own (<see cref="RaikonCloth"/>).</summary>
        internal void Give(Material material)
        {
            material.SetVector(AtId, _on > 0f ? _at : Vector4.zero);
            material.SetVector(ById, _by);
            material.SetVector(BodyId, _body);
            material.SetVector(WaveId, new Vector4(_waveA, _waveB, 0f, 0f));
            material.SetVector(BladeId, _blade);
            material.SetVector(OffId, _off);
        }

        /// <summary>The cell of the sprite on show in the world, from the corner of its uv minimum to that of its maximum, and the same corners on the sheet.</summary>
        internal static (Vector4 cell, Vector4 uv) Cell(Sprite sprite, Transform body)
        {
            var texture = sprite.texture;
            Rect rect = sprite.rect;
            Vector2 pivot = sprite.pivot;
            float unit = 1f / sprite.pixelsPerUnit;
            Vector3 at = body.position, size = body.lossyScale;
            return (new Vector4(at.x - pivot.x * unit * size.x, at.y - pivot.y * unit * size.y, at.x + (rect.width - pivot.x) * unit * size.x, at.y + (rect.height - pivot.y) * unit * size.y),
                new Vector4(rect.xMin / texture.width, rect.yMin / texture.height, rect.xMax / texture.width, rect.yMax / texture.height));
        }

        /// <summary>The cell for a bare sprite drawn with <see cref="Material"/>.</summary>
        internal void GiveCell(MaterialPropertyBlock block, SpriteRenderer body)
        {
            if (_on <= 0f || body.sprite == null || body.sprite.texture == null) return;
            var (cell, uv) = Cell(body.sprite, body.transform);
            block.SetVector(CellId, cell);
            block.SetVector(CellUvId, uv);
        }
    }
}
