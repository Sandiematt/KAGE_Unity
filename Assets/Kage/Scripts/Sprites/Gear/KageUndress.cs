using Kage.CombatLab;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kage
{
    /// <summary>What an armour that is a whole outfit does to the clothes on his drawings (Gear.undress in Tools/armor_art/gear/gearkit.py).</summary>
    public sealed class GearDress
    {
        /// <summary>The colours his scarf takes, sRGB: light, middle, shade and deep. Null when it stays crimson.</summary>
        public Color32[] Scarf { get; internal set; }
        /// <summary>The colour his boots take, sRGB. Null when they stay black.</summary>
        public Color32? Boots { get; internal set; }
    }

    /// <summary>
    /// Takes Kage's old dress off a drawing, for an armour that is a whole outfit. The owner's order of 2026-12-29: an armour replaces the gi, the hakama and the
    /// red obi and is not laid on top of them. His drawings can't be made again, so <see cref="KageDresser"/> leaves those pixels out. A pixel goes when it has
    /// a colour of the old dress and lies where the old dress was drawn, and not where a glove, a boot, his head, his weapon or the scabbard is.
    /// <para>This class says where those things are in a drawing, from its joints. KageBody.shader asks it of every pixel. Tools/armor_art/gear/undress.py is the
    /// twin of both, sum for sum: change the three together.</para>
    /// </summary>
    public sealed class KageUndress
    {
        public const int Cloths = 14, Keeps = 8;
        const float Cuff = 0.52f;               // of the way from the ankle to the knee: the band of the hakama
        const float Grip = 24.5f;               // mm from the guard to the end of the longest dark grip
        static readonly Vector3 Mouth = new(-7.6f, -2.6f, 1.4f), Axis = new(0f, 0.83f, -0.55f);     // the scabbard, as KageCostume.saya() lays it

        static readonly int Dress = Shader.PropertyToID("_Dress"), ScarfColours = Shader.PropertyToID("_Scarf"), BootColour = Shader.PropertyToID("_Boots"),
            ClothRows = Shader.PropertyToID("_Cloth"), KeepRows = Shader.PropertyToID("_Keep"), HipAt = Shader.PropertyToID("_Hip"),
            NeckAt = Shader.PropertyToID("_Neck"), SayaAt = Shader.PropertyToID("_Saya"), FootAt = Shader.PropertyToID("_Foot");

        /// <summary>Two rows for each volume: from (y, z) to (y, z), then its radius and its nearest and farthest x. mm of the cell.</summary>
        public readonly Vector4[] Cloth = new Vector4[Cloths * 2], Keep = new Vector4[Keeps * 2];
        /// <summary>Hips: y, z and the way ahead of them. Neck: y, z, and how near the obi and its tails were drawn. Scabbard: its mouth y, z and its way.</summary>
        public Vector4 Hip { get; private set; }
        public Vector4 Neck { get; private set; }
        public Vector4 Saya { get; private set; }
        /// <summary>How near the lacquer of the scabbard is at its mouth, and the depth of his neck.</summary>
        public float Lacquer { get; private set; }
        public float Throat { get; private set; }
        readonly Vector4[] _scarf = new Vector4[4];
        int _row;

        static Vector2 Flat(Vector3 v) => new(v.y, v.z);

        static Vector2 Way(Vector2 v, Vector2 other)
        {
            float n = v.magnitude;
            return n > 1e-3f ? v / n : other;
        }

        void Row(Vector4[] rows, int row, Vector2 a, Vector2 b, float radius, float near, float far)
        {
            rows[row * 2] = new Vector4(a.x, a.y, b.x, b.y);
            rows[row * 2 + 1] = new Vector4(radius, near, far, 0f);
        }

        /// <summary>Finds the volumes of a drawing from its 18 joints, from whether a hand lies hidden behind something, and from the line of his blade.</summary>
        public void Find(Vector3[] p, Quaternion[] turn, SpriteDrawing drawing)
        {
            Vector3 hip = p[(int)GearBone.Hips], neck = p[(int)GearBone.Neck], head = p[(int)GearBone.Head], chest = p[(int)GearBone.Spine2];
            Quaternion hips = turn[(int)GearBone.Hips], skull = turn[(int)GearBone.Head];
            Vector2 up = Way(Flat(hips * Vector3.forward), Vector2.up), ahead = Way(Flat(hips * Vector3.down), Vector2.left);
            float sheetR = p[(int)GearBone.UpLegR].x - 4f, sheetL = p[(int)GearBone.UpLegL].x - 4f;       // how near each trouser leg was drawn
            float near = Mathf.Min(sheetR, sheetL), far = Mathf.Max(sheetR, sheetL);

            _row = 4;
            for (int side = 0; side < 2; side++)
            {
                Vector3 thigh = p[(int)GearBone.UpLegR + 3 * side], leg = p[(int)GearBone.LegR + 3 * side], foot = p[(int)GearBone.FootR + 3 * side];
                Vector3 cuff = foot + (leg - foot) * Cuff;
                float shin = leg.x - 2.3f;
                Row(Cloth, side, Flat(cuff), Flat(foot), 4.6f, shin - 1.7f, shin + 1.5f);
                Row(Cloth, 2 + side, Flat(cuff), Flat(cuff), 6.2f, Mathf.Min(near, shin) - 4.4f, Mathf.Max(far, shin) + 1.5f);
                Row(Cloth, _row++, Flat(thigh), Flat(leg), 14f, near - 1.1f, far + 1.2f);
                Row(Cloth, _row++, Flat(leg), Flat(cuff), 10.5f, Mathf.Min(near, shin) - 1.3f, Mathf.Max(far, shin) + 1.2f);
            }
            for (int side = 0; side < 2; side++)
            {
                Vector3 a = p[(int)GearBone.ArmR + 3 * side], e = p[(int)GearBone.ForeArmR + 3 * side], w = p[(int)GearBone.HandR + 3 * side];
                Row(Cloth, _row++, Flat(a), Flat(e + (w - e) * 0.1f), 5.9f, Mathf.Min(a.x, e.x) - 5.2f, Mathf.Max(a.x, e.x) + 5f);
                Row(Cloth, _row++, Flat(e), Flat(w), 3.6f, Mathf.Min(e.x, w.x) - 3.4f, Mathf.Max(e.x, w.x) + 3f);
            }
            Row(Cloth, _row++, Flat(hip) - up * 2.5f, Flat(neck) + Flat(chest - neck) * 0.1f, 9.4f,
                Mathf.Min(hip.x, chest.x, neck.x) - 6.6f, Mathf.Max(hip.x, chest.x, neck.x) + 7f);
            Vector2 knees = Flat(p[(int)GearBone.LegR] + p[(int)GearBone.LegL]) * 0.5f;
            Row(Cloth, _row, Flat(hip), Flat(hip) + (knees - Flat(hip)) * 0.7f, 12f, near - 1.1f, far + 1.2f);         // the seat, and the cloth between the thighs

            for (int side = 0; side < 2; side++)
            {
                // the boot, from the heel to the toes
                int foot = (int)GearBone.FootR + 3 * side;
                Vector3 heel = p[foot] + turn[foot] * new Vector3(0f, 1.2f, -1.6f), toe = p[foot] + turn[foot] * new Vector3(0f, -7.6f, -3.2f);
                Row(Keep, side, Flat(heel), Flat(toe), 4.1f, Mathf.Min(heel.x, toe.x) - 5.5f, Mathf.Max(heel.x, toe.x) + 5.5f);

                // the glove
                Vector3 w = p[(int)GearBone.HandR + 3 * side], e = p[(int)GearBone.ForeArmR + 3 * side];
                Vector2 d = Way(Flat(w - e), Vector2.down), middle = Flat(w) + d * 1.6f;
                bool behind = drawing?.hands is { Length: >= 6 } hands && hands[2 + 3 * side] > 0.5f;
                // one that lies at the depth of a trouser leg it crosses is behind that leg: nothing of it is seen there
                for (int k = 0; k < 2; k++)
                {
                    float sheet = k == 0 ? sheetR : sheetL;
                    Vector2 a = Flat(p[(int)GearBone.UpLegR + 3 * k]), b = Flat(p[(int)GearBone.LegR + 3 * k]), c = Flat(p[(int)GearBone.FootR + 3 * k]);
                    behind |= w.x - 3.9f < sheet && sheet < w.x - 1.35f && Mathf.Min(Apart(middle, a, b), Apart(middle, b, c)) < 8.5f;
                }
                if (behind) Nothing(2 + side);
                else Row(Keep, 2 + side, Flat(w) + d * 0.6f, Flat(w) + d * 2.6f, 5.6f, w.x - 3.5f, w.x - 1.75f);
            }
            Row(Keep, 4, Flat(head + skull * new Vector3(0f, -1.2f, 1.5f)), Flat(head + skull * new Vector3(0f, 1.2f, -0.5f)), 10.5f, head.x - 8.2f, head.x - 5.2f);
            Row(Keep, 5, Flat(neck + head) * 0.5f, Flat(head), 3.6f, Mathf.Min(neck.x, head.x) - 6.2f, Mathf.Max(neck.x, head.x) + 4.4f);
            Nothing(6);
            Nothing(7);
            if (drawing?.Blade_Hilt is { Length: >= 2 } h && drawing.Blade_Tip is { Length: >= 2 } t)
            {
                Vector2 hilt = Cell(h), tip = Cell(t);
                float hand = p[(int)GearBone.HandR].x;
                if ((tip - hilt).magnitude > 1f)
                {
                    Row(Keep, 6, hilt, hilt - (tip - hilt).normalized * Grip, 2.5f, hand - 1.6f, hand + 0.75f);
                    Row(Keep, 7, hilt, tip, 2.6f, hand - 2.4f, hand + 0.75f);
                }
            }

            Vector3 axis = hips * Axis;
            axis.x = 0f;
            float n = axis.magnitude;
            if (n < 0.6f) axis += (Axis - axis) * (1f - n / 0.6f);
            axis /= Mathf.Max(1e-3f, axis.magnitude);
            Vector3 mouth = hips * new Vector3(0f, Mouth.y, Mouth.z);
            Hip = new Vector4(hip.y, hip.z, ahead.x, ahead.y);
            Neck = new Vector4(neck.y, neck.z, Mathf.Min(hip.x - 5.8f, near - 0.5f), Mathf.Min(hip.x - 6.1f, near - 0.8f));
            Saya = new Vector4(hip.y + mouth.y, hip.z + mouth.z, axis.y, axis.z);
            Lacquer = hip.x + Mouth.x;
            Throat = neck.x;
        }

        void Nothing(int row) => Row(Keep, row, Vector2.zero, Vector2.zero, 0f, 1f, 0f);

        static Vector2 Cell(float[] uv) => new((0.5f - uv[0]) * GearSpace.CellMm, (uv[1] - 0.15f) * GearSpace.CellMm);

        static float Apart(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 d = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(1e-6f, d.sqrMagnitude));
            return (p - a - d * t).magnitude;
        }

        /// <summary>Hands the shader what it needs for a drawing. foot: where the foot pivot is on the sheet, pixels. mm: millimetres in a pixel of it.</summary>
        internal void Give(MaterialPropertyBlock block, GearDress dress, Vector2 foot, float mm)
        {
            block.SetVector(Dress, new Vector4(1f, dress.Scarf != null ? 1f : 0f, dress.Boots != null ? 1f : 0f, Lacquer));
            for (int i = 0; i < 4; i++) _scarf[i] = dress.Scarf != null ? Bytes(dress.Scarf[i]) : Vector4.zero;
            block.SetVectorArray(ScarfColours, _scarf);
            block.SetVector(BootColour, dress.Boots is { } boots ? Bytes(boots) : Vector4.zero);
            block.SetVectorArray(ClothRows, Cloth);
            block.SetVectorArray(KeepRows, Keep);
            block.SetVector(HipAt, Hip);
            block.SetVector(NeckAt, Neck);
            block.SetVector(SayaAt, Saya);
            block.SetVector(FootAt, new Vector4(foot.x, foot.y, mm, Throat));
        }

        /// <summary>For an armour that lies over his own clothes: every property the shader reads has a value.</summary>
        internal static void Leave(MaterialPropertyBlock block) => block.SetVector(Dress, Vector4.zero);

        static Vector4 Bytes(Color32 c) => new(c.r, c.g, c.b, 0f);
    }
}
