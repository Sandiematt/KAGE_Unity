using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The joints of every drawing of a sprite set, from the file that lies beside its manifest ("kage_combat_pose.bytes"). See
    /// <see cref="GearSpace"/> for the space they are in. A clip borrowed from another set is in that set's file.
    /// </summary>
    public sealed class SpritePose
    {
        const int Numbers = 7;                          // x, y, z in 1/100 mm, then the quaternion times 32767
        readonly Dictionary<string, (int from, int images)> _clips = new();
        readonly short[] _data;

        internal SpritePose(byte[] file)
        {
            int at = 0;
            int Int() { int v = BitConverter.ToInt32(file, at); at += 4; return v; }
            if (file.Length < 16 || Encoding.ASCII.GetString(file, 0, 4) != "KPOS") throw new FormatException("it is no pose file");
            at = 4;
            int version = Int(), bones = Int(), clips = Int();
            if (version != 1) throw new FormatException($"it has version {version}, and this game reads 1");
            if (bones != GearSpace.Bones) throw new FormatException($"it has {bones} joints, not {GearSpace.Bones}");
            _data = new short[(file.Length - at) / 2];
            int filled = 0;
            for (int c = 0; c < clips; c++)
            {
                int letters = file[at++];
                string id = Encoding.ASCII.GetString(file, at, letters);
                at += letters;
                int images = Int(), shorts = images * bones * Numbers;
                if (images < 0 || at + shorts * 2 > file.Length) throw new FormatException($"it ends in the middle of {id}");
                Buffer.BlockCopy(file, at, _data, filled * 2, shorts * 2);
                at += shorts * 2;
                _clips[id] = (filled, images);
                filled += shorts;
            }
            Array.Resize(ref _data, filled);
        }

        /// <summary>Null, with one warning in the log, when it can't be read; null without one when there is no file.</summary>
        public static SpritePose Read(TextAsset file)
        {
            if (file == null) return null;
            try { return new SpritePose(file.bytes); }
            catch (Exception e)
            {
                Debug.LogWarning($"Kage's joints in {file.name} can't be read, so he wears no gear on its clips: {e.Message}", file);
                return null;
            }
        }

#if UNITY_EDITOR
        // Copy one clip losslessly without retaining the full pose asset in the preview.
        public byte[] Extract(string clip)
        {
            var (from, images) = _clips[clip];
            using var stream = new System.IO.MemoryStream();
            using var writer = new System.IO.BinaryWriter(stream);
            writer.Write(Encoding.ASCII.GetBytes("KPOS"));
            writer.Write(1);
            writer.Write(GearSpace.Bones);
            writer.Write(1);
            writer.Write(checked((byte)clip.Length));
            writer.Write(Encoding.ASCII.GetBytes(clip));
            writer.Write(images);
            for (int i = 0; i < images * GearSpace.Bones * Numbers; i++) writer.Write(_data[from + i]);
            return stream.ToArray();
        }
#endif

        public bool Has(string clip) => _clips.ContainsKey(clip);

        /// <summary>The drawings of a clip it has joints for.</summary>
        public int Images(string clip) => _clips.TryGetValue(clip, out var found) ? found.images : 0;

        /// <summary>Writes the 18 joints of a drawing into the front of two arrays. False when the file has none for it.</summary>
        public bool At(string clip, int image, Vector3[] place, Quaternion[] turn)
        {
            if (!_clips.TryGetValue(clip, out var found) || image < 0 || image >= found.images) return false;
            int at = found.from + image * GearSpace.Bones * Numbers;
            for (int b = 0; b < GearSpace.Bones; b++, at += Numbers)
            {
                place[b] = new Vector3(_data[at] * .01f, _data[at + 1] * .01f, _data[at + 2] * .01f);
                turn[b] = Unit(_data[at + 3], _data[at + 4], _data[at + 5], _data[at + 6]);
            }
            return true;
        }

        static Quaternion Unit(float x, float y, float z, float w)
        {
            float size = Mathf.Sqrt(x * x + y * y + z * z + w * w);
            return size < 1f ? Quaternion.identity : new Quaternion(x / size, y / size, z / size, w / size);
        }
    }
}
