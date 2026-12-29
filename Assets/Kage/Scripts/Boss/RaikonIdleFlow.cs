using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// How the picture moves from each of Raikon's standing drawings to the next: a small map for each pair, measured on his sheets by Tools/kage_combat/idle_flow.py and read from
    /// Resources/Kage/RaikonIdle.bytes. With it RaikonCloth.shader shows him in between two drawings, so he moves at the screen's own rate however slowly they go by.
    /// </summary>
    public sealed class RaikonIdleFlow
    {
        const string Path = "Kage/RaikonIdle";
        static Dictionary<string, RaikonIdleFlow> _all;

        /// <summary>When each drawing is due, 0 the first to 1 the last.</summary>
        public float[] times;
        /// <summary>The furthest a map can say, in cells.</summary>
        internal float furthest;
        internal Texture2D map;
        int _side, _across, _down;

        /// <summary>Where the map from drawing <paramref name="k"/> to the next lies: its corner and its size, 0 to 1.</summary>
        internal Vector4 Tile(int k) => new(k % _across / (float)_across, k / _across / (float)_down, 1f / _across, 1f / _down);
        /// <summary>Half a texel of one map, 0 to 1 over it: no place is read from the map beside it.</summary>
        internal float Rim => .5f / _side;

        /// <summary>The maps of a clip with so many drawings. Null when there are none, or when its sheet was packed again since they were measured.</summary>
        public static RaikonIdleFlow Of(string clip, int images)
        {
            if (clip == null) return null;
            _all ??= Read();
            if (!_all.TryGetValue(clip, out var flow)) return null;
            if (flow.times.Length == images) return flow;
            Debug.LogWarning($"Resources/{Path}.bytes is of {flow.times.Length} drawings of {clip}, its sheet has {images}: run Tools/kage_combat/idle_flow.py");
            _all.Remove(clip);
            return null;
        }

        static Dictionary<string, RaikonIdleFlow> Read()
        {
            var found = new Dictionary<string, RaikonIdleFlow>();
            var file = Resources.Load<TextAsset>(Path);
            if (file == null) return found;
            byte[] data = file.bytes;
            Resources.UnloadAsset(file);
            if (Encoding.ASCII.GetString(data, 0, 4) != "KFLW" || BitConverter.ToInt32(data, 4) != 1) throw new FormatException(Path + " is another kind of file");
            int at = 12;
            for (int left = BitConverter.ToInt32(data, 8); left > 0; left--)
            {
                int name = data[at];
                string id = Encoding.ASCII.GetString(data, at + 1, name);
                at += 1 + name;
                int Next() { int v = BitConverter.ToInt32(data, at); at += 4; return v; }
                var flow = new RaikonIdleFlow { times = new float[Next()], _side = Next(), _across = Next(), _down = Next(), furthest = BitConverter.ToSingle(data, at) };
                at += 4;
                Buffer.BlockCopy(data, at, flow.times, 0, flow.times.Length * 4);
                at += flow.times.Length * 4;
                int wide = flow._across * flow._side, high = flow._down * flow._side;
                flow.map = new Texture2D(wide, high, TextureFormat.RG16, false, true)
                {
                    name = "Raikon " + id, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave,
                };
                flow.map.SetPixelData(data, 0, at);
                flow.map.Apply(false, true);
                at += wide * high * 2;
                found[id] = flow;
            }
            return found;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => _all = null;
    }
}
