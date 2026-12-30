using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The colours of Akari's drawing by her phase. Her sheets are drawn once, in the paints of phase I, and the shader turns them into the crimson of II and the blood red of III, so
    /// one clip serves both later phases and a shift can turn her colour while it plays. The tables are fitted to the approved drawing of each phase (Tools/kage_combat/akari_paint.py).
    /// </summary>
    public static class AkariPaint
    {
        const int Size = 24, Bytes = Size * Size * Size * 4;
        /// <summary>The shifts, and the frames of theirs between which her colour turns (docs/act2-sprite-moves/akari.md).</summary>
        const string ToOrbit = AkariFight.ShiftOrbitId, ToHannya = AkariFight.ShiftHannyaId;
        const float OrbitFrom = 40f, OrbitTo = 64f, HannyaFrom = 52f, HannyaTo = 80f;

        internal static readonly int LevelId = Shader.PropertyToID("_Paint");
        static Material _material;
        static bool _tried;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => (_material, _tried) = (null, false);

        /// <summary>What draws her; null without the shader or its tables, and then she keeps the paints of phase I.</summary>
        public static Material Material
        {
            get
            {
                if (_material != null || _tried) return _material;
                _tried = true;
                var shader = Resources.Load<Shader>("Kage/Repaint");
                var tables = Resources.Load<TextAsset>("Kage/AkariPaint");
                if (shader == null || !shader.isSupported || tables == null || tables.dataSize != 2 * Bytes || !SystemInfo.supports3DTextures) return null;
                var data = tables.bytes;
                _material = new Material(shader) { name = "Akari's paints", hideFlags = HideFlags.HideAndDontSave, renderQueue = 3000 };
                _material.SetTexture("_PaintTwo", Table(data, 0));
                _material.SetTexture("_PaintThree", Table(data, Bytes));
                Resources.UnloadAsset(tables);
                return _material;
            }
        }

        static Texture3D Table(byte[] data, int from)
        {
            var table = new Texture3D(Size, Size, Size, TextureFormat.RGBA32, false, true)
            {
                name = "Akari's paints", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave,
            };
            var cells = new byte[Bytes];
            System.Array.Copy(data, from, cells, 0, Bytes);
            table.SetPixelData(cells, 0);
            table.Apply(false, true);
            return table;
        }

        /// <summary>0 in phase I, 1 in II, 2 in III, and on the way from one to the next while a shift turns her. Her effects change their palette by it as well.</summary>
        public static float Level(Fighter f)
        {
            // a phase opens before its shift begins, and until then she still stands there in the paint she wore
            int phase = f.Phases != null ? Mathf.Clamp(f.Phases.Worn, 0, 2) : 0;
            if (!f.IsAttacking || f.move == null) return phase;
            float at = Mathf.Max(f.MoveTime, f.moveFrame);
            return f.move.id switch
            {
                ToOrbit => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(OrbitFrom, OrbitTo, at)),
                // out of II, or straight out of I when one blow took her past both
                ToHannya => Mathf.SmoothStep(f.Phases != null ? Mathf.Clamp(f.Phases.WornBefore, 0, 1) : 1f, 2f, Mathf.InverseLerp(HannyaFrom, HannyaTo, at)),
                _ => phase,
            };
        }
    }
}
