using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kage
{
    /// <summary>A joint of a piece's own, between two of his: it stands where one of them stands and is turned part of the way from one to another.</summary>
    public struct GearJoint
    {
        public string name;
        public int at, a, b;
        public float t;
    }

    /// <summary>A part of a head piece that swings: a strand, a crest. Root and tip are (y, z) in millimetres in the head's own frame.</summary>
    public struct GearLock
    {
        public Vector2 root, tip;
        /// <summary>Per 1/30 s, as the tables are written. <see cref="most"/> is the furthest it may swing, radians.</summary>
        public float stiffness, drag, most, sweep, gust;
    }

    /// <summary>
    /// One armour or one head piece as Tools/armor_art/gear/gearkit.py wrote it (Resources/Kage/Gear/Armor and Head): a mesh bound to the joints of
    /// <see cref="GearBone"/> and to its own, the locks that swing and the cloths that hang. Read once and kept, so a second Kage in the same armour
    /// costs nothing.
    /// </summary>
    public sealed class GearModel
    {
        public const string ArmorFolder = "Kage/Gear/Armor/", HeadFolder = "Kage/Gear/Head/";

        public string Id { get; private set; }
        /// <summary>"armor" or "head".</summary>
        public string Kind { get; private set; }
        /// <summary>The colour of its rim light, sRGB.</summary>
        public Color32 Rim { get; private set; }
        /// <summary>What it does to the clothes he is drawn in, for an armour that is a whole outfit. Null for one that lies over them, and for a head piece.</summary>
        public GearDress Dress { get; private set; }
        /// <summary>Its own joints, numbered from 18 on.</summary>
        public GearJoint[] Joints { get; private set; }
        /// <summary>Where the 18 joints and its own stand in the bind pose, millimetres from the hips. All of them are upright there.</summary>
        public Vector3[] Bind { get; private set; }
        public GearLock[] Locks { get; private set; }
        public GearClothData[] Cloths { get; private set; }
        /// <summary>
        /// Everything but the cloths, in bind space. Submesh 0 is the fill and submesh 1 what gets a contour. POSITION, NORMAL, COLOR (sRGB), TEXCOORD0 the
        /// ink offset, 1 the flags (unlit, rim, glow), 2 the joints as bytes over 255, 3 their weights, 4 the locks, 5 their weights. Null for a piece of
        /// nothing but cloth.
        /// </summary>
        public Mesh Mesh { get; private set; }
        /// <summary>For each joint the box round everything it holds, contour included; an empty one for a joint that holds nothing.</summary>
        internal (Vector3 middle, Vector3 half, bool any)[] Boxes { get; private set; }
        /// <summary>For each joint, whether something of the piece hangs on it.</summary>
        public bool[] Holds => Array.ConvertAll(Boxes, b => b.any);

        // ------------------------------------------------------------------------------------------------ the pieces there are
        static readonly Dictionary<string, GearModel> Read = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => Forget();

        /// <summary>Drops every piece that was read, so the next one asked for comes from its file again.</summary>
        public static void Forget()
        {
            foreach (var model in Read.Values) if (model?.Mesh != null) MeshKit.DestroySafe(model.Mesh);
            Read.Clear();
        }

        /// <summary>The armour with this id; null for one that is not drawn on the sprite Kage: the trophies of the acts to come.</summary>
        public static GearModel Armor(string id) => Get(ArmorFolder, id, warnIfMissing: Rules.JsTables.Armor(id)?.Tier != "trophy");

        /// <summary>The hairstyle or helmet with this id, or null.</summary>
        public static GearModel Head(string id) => Get(HeadFolder, id);

        static GearModel Get(string folder, string id, bool warnIfMissing = true)
        {
            if (string.IsNullOrEmpty(id)) return null;
            string path = folder + id;
            if (Read.TryGetValue(path, out var model)) return model;
            var file = Resources.Load<TextAsset>(path);
            if (file == null)
            {
                if (warnIfMissing) Debug.LogWarning($"No gear file Resources/{path}.bytes: the sprite Kage goes without it.");
            }
            else
            {
                try { model = new GearModel(file.bytes, id); }
                catch (Exception e) { Debug.LogWarning($"The gear file Resources/{path}.bytes can't be read, and the sprite Kage goes without it: {e.Message}", file); }
                Resources.UnloadAsset(file);
            }
            return Read[path] = model;
        }

        // ------------------------------------------------------------------------------------------------ the file
        [StructLayout(LayoutKind.Sequential)]
        struct Vertex
        {
            public Vector3 place, normal;
            public Color32 colour;
            public Vector3 hull;
            public Color32 flags, bone, weight, locks, lockWeight;
        }

        static readonly VertexAttributeDescriptor[] Layout =
        {
            new(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new(VertexAttribute.Normal, VertexAttributeFormat.Float32, 3),
            new(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 3),
            new(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm8, 4), new(VertexAttribute.TexCoord2, VertexAttributeFormat.UNorm8, 4),
            new(VertexAttribute.TexCoord3, VertexAttributeFormat.UNorm8, 4), new(VertexAttribute.TexCoord4, VertexAttributeFormat.UNorm8, 4),
            new(VertexAttribute.TexCoord5, VertexAttributeFormat.UNorm8, 4),
        };

        /// <summary>Walks through the bytes of a gear file (CONTRACT.md, section 4).</summary>
        sealed class Bytes
        {
            readonly byte[] _file;
            int _at;
            public Bytes(byte[] file) => _file = file;
            public int Left => _file.Length - _at;
            public byte Byte() => _file[_at++];
            public int Int() { int v = BitConverter.ToInt32(_file, _at); _at += 4; return v; }
            public float Float() { float v = BitConverter.ToSingle(_file, _at); _at += 4; return v; }
            public Vector2 Two() => new(Float(), Float());
            public Vector3 Three() => new(Float(), Float(), Float());
            public Color32 Four() => new(Byte(), Byte(), Byte(), Byte());
            public string Text() { int n = Byte(); string s = Encoding.UTF8.GetString(_file, _at, n); _at += n; return s; }

            /// <summary>A number of things of at least so many bytes each, which the file must still hold.</summary>
            public int Count(string what, int size, int most = int.MaxValue)
            {
                int n = Int();
                if (n < 0 || n > most) throw new FormatException($"it has {n} {what}");
                if ((long)n * size > Left) throw new FormatException($"it ends in the middle of its {what}");
                return n;
            }

            public int[] Indices(int vertices)
            {
                var found = new int[Count("corners", 4)];
                if (found.Length % 3 != 0) throw new FormatException($"it has {found.Length} corners, which make no triangles");
                Buffer.BlockCopy(_file, _at, found, 0, found.Length * 4);
                _at += found.Length * 4;
                foreach (int i in found) if (i < 0 || i >= vertices) throw new FormatException($"a triangle names vertex {i} of {vertices}");
                return found;
            }
        }

        GearModel(byte[] file, string id)
        {
            var from = new Bytes(file);
            if (file.Length < 8 || Encoding.ASCII.GetString(file, 0, 4) != "KGER") throw new FormatException("it is no gear file");
            from.Int();
            int version = from.Int();
            if (version is not (1 or 2)) throw new FormatException($"it has version {version}, and this game reads 1 and 2");
            Id = from.Text();
            if (Id != id) Debug.LogWarning($"The gear file of {id} calls itself {Id}.");
            Id = id;
            Kind = from.Text();
            var rim = from.Four();
            Rim = new Color32(rim.r, rim.g, rim.b, 255);
            if (version >= 2) Dress = Outfit(from);

            Joints = new GearJoint[from.Count("joints", 9, GearSpace.MostBones - GearSpace.Bones)];
            for (int i = 0; i < Joints.Length; i++)
            {
                var joint = new GearJoint { name = from.Text(), at = from.Byte(), a = from.Byte(), b = from.Byte() };
                from.Byte();
                joint.t = from.Float();
                if (joint.at >= GearSpace.Bones || joint.a >= GearSpace.Bones || joint.b >= GearSpace.Bones) throw new FormatException($"its joint {joint.name} hangs on none of his");
                Joints[i] = joint;
            }
            Bind = new Vector3[GearSpace.Bones + Joints.Length];
            for (int i = 0; i < Bind.Length; i++) Bind[i] = from.Three();
            Locks = new GearLock[from.Count("locks", 36, GearSpace.MostLocks)];
            for (int i = 0; i < Locks.Length; i++)
                Locks[i] = new GearLock
                {
                    root = from.Two(), tip = from.Two(), stiffness = from.Float(), drag = from.Float(), most = from.Float(), sweep = from.Float(), gust = from.Float(),
                };

            var vertices = new List<Vertex>(from.Count("vertices", 60));
            for (int i = 0, n = vertices.Capacity; i < n; i++)
                vertices.Add(new Vertex
                {
                    place = from.Three(), normal = from.Three(), hull = from.Three(), colour = from.Four(), flags = from.Four(), bone = from.Four(), weight = from.Four(),
                    locks = from.Four(), lockWeight = from.Four(),
                });
            var fill = from.Indices(vertices.Count);
            Boxes = Measure(vertices);
            if (fill.Length > 0) Mesh = Build(vertices, fill);

            Cloths = new GearClothData[from.Count("cloths", 45, 64)];
            for (int i = 0; i < Cloths.Length; i++) Cloths[i] = Cloth(from);
            if (from.Left > 0) Debug.LogWarning($"The gear file of {id} is {from.Left} bytes longer than it should be.");
        }

        // Version 2: a byte of flags (1 the old dress comes off, 2 the scarf has colours, 4 the boots have one), three of nothing, and the five colours.
        static GearDress Outfit(Bytes from)
        {
            int flags = from.Byte();
            for (int i = 0; i < 3; i++) from.Byte();
            var colours = new Color32[5];
            for (int i = 0; i < colours.Length; i++)
            {
                var c = from.Four();
                colours[i] = new Color32(c.r, c.g, c.b, 255);
            }
            if ((flags & 1) == 0) return null;
            return new GearDress
            {
                Scarf = (flags & 2) != 0 ? new[] { colours[0], colours[1], colours[2], colours[3] } : null, Boots = (flags & 4) != 0 ? colours[4] : null,
            };
        }

        GearClothData Cloth(Bytes from)
        {
            var cloth = new GearClothData { name = from.Text(), root = from.Byte() };
            if (cloth.root >= Bind.Length) throw new FormatException($"its cloth {cloth.name} hangs on joint {cloth.root} of {Bind.Length}");
            int flags = from.Byte();
            (cloth.floor, cloth.legs) = ((flags & 1) != 0, (flags & 2) != 0);
            from.Byte();
            from.Byte();
            cloth.stiffness = from.Float(); cloth.drag = from.Float(); cloth.gravity = from.Float(); cloth.wind = from.Float();
            cloth.lift = from.Float(); cloth.wave = from.Float(); cloth.waveHz = from.Float(); cloth.leash = from.Float();
            cloth.chains = new Vector3[from.Count("lines", 28, 255)][];
            for (int c = 0; c < cloth.chains.Length; c++)
            {
                cloth.chains[c] = new Vector3[from.Count("points", 12)];
                if (cloth.chains[c].Length < 2) throw new FormatException($"a line of {cloth.name} has {cloth.chains[c].Length} points");
                for (int k = 0; k < cloth.chains[c].Length; k++) cloth.chains[c][k] = from.Three();
            }
            int n = from.Count("vertices", 48);
            if (cloth.chains.Length == 0 && n > 0) throw new FormatException($"its cloth {cloth.name} hangs on no line");
            (cloth.place, cloth.hull, cloth.colour, cloth.flags) = (new Vector3[n], new Vector3[n], new Color32[n], new Color32[n]);
            (cloth.chainA, cloth.chainB, cloth.sA, cloth.sB, cloth.wB) = (new byte[n], new byte[n], new float[n], new float[n], new float[n]);
            for (int i = 0; i < n; i++)
            {
                cloth.place[i] = from.Three(); cloth.hull[i] = from.Three(); cloth.colour[i] = from.Four(); cloth.flags[i] = from.Four();
                cloth.chainA[i] = from.Byte(); cloth.chainB[i] = from.Byte();
                from.Byte();
                from.Byte();
                cloth.sA[i] = from.Float(); cloth.sB[i] = from.Float(); cloth.wB[i] = from.Float();
                if (cloth.chainA[i] >= cloth.chains.Length || cloth.chainB[i] >= cloth.chains.Length) throw new FormatException($"a vertex of {cloth.name} hangs on a line that is not there");
            }
            cloth.indices = from.Indices(n);
            return cloth;
        }

        // Which triangles get a contour. Their front faces are left out by the normal and not by the winding, because the winding a shader sees depends on
        // what else is being rendered. The kit lays a second face of the other winding on a flat shape, on the same corners: it gets corners of its own here.
        Mesh Build(List<Vertex> vertices, int[] fill)
        {
            var ink = new List<int>(fill.Length);
            var turned = new Dictionary<int, int>();
            int Turned(int i)
            {
                if (turned.TryGetValue(i, out int j)) return j;
                var v = vertices[i];
                v.normal = -v.normal;
                vertices.Add(v);
                return turned[i] = vertices.Count - 1;
            }
            int before = vertices.Count;
            for (int t = 0; t < fill.Length; t += 3)
            {
                int a = fill[t], b = fill[t + 1], c = fill[t + 2];
                Vertex va = vertices[a], vb = vertices[b], vc = vertices[c];
                if (va.hull == Vector3.zero && vb.hull == Vector3.zero && vc.hull == Vector3.zero) continue;
                bool back = Vector3.Dot(Vector3.Cross(vb.place - va.place, vc.place - va.place), va.normal + vb.normal + vc.normal) < 0f;
                ink.Add(back ? Turned(a) : a); ink.Add(back ? Turned(b) : b); ink.Add(back ? Turned(c) : c);
            }

            var mesh = new Mesh { name = "Gear " + Id, hideFlags = HideFlags.HideAndDontSave };
            const MeshUpdateFlags quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;
            mesh.SetVertexBufferParams(vertices.Count, Layout);
            mesh.SetVertexBufferData(vertices, 0, 0, vertices.Count, 0, quiet);
            mesh.SetIndexBufferParams(fill.Length + ink.Count, IndexFormat.UInt32);
            mesh.SetIndexBufferData(fill, 0, 0, fill.Length, quiet);
            if (ink.Count > 0) mesh.SetIndexBufferData(ink, 0, fill.Length, ink.Count, quiet);
            mesh.subMeshCount = 2;
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, fill.Length) { vertexCount = before }, quiet);
            mesh.SetSubMesh(1, new SubMeshDescriptor(fill.Length, ink.Count) { vertexCount = vertices.Count }, quiet);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 400f);
            mesh.UploadMeshData(true);
            return mesh;
        }

        (Vector3, Vector3, bool)[] Measure(List<Vertex> vertices)
        {
            var low = new Vector3[Bind.Length];
            var high = new Vector3[Bind.Length];
            var any = new bool[Bind.Length];
            foreach (var v in vertices)
                for (int k = 0; k < 4; k++)
                {
                    if (v.weight[k] == 0) continue;
                    int bone = v.bone[k];
                    if (bone >= Bind.Length) throw new FormatException($"a vertex hangs on joint {bone} of {Bind.Length}");
                    Vector3 inked = v.place + v.hull, a = Vector3.Min(v.place, inked) - Bind[bone], b = Vector3.Max(v.place, inked) - Bind[bone];
                    low[bone] = any[bone] ? Vector3.Min(low[bone], a) : a;
                    high[bone] = any[bone] ? Vector3.Max(high[bone], b) : b;
                    any[bone] = true;
                }
            var boxes = new (Vector3, Vector3, bool)[Bind.Length];
            for (int i = 0; i < boxes.Length; i++) boxes[i] = ((low[i] + high[i]) / 2f, (high[i] - low[i]) / 2f, any[i]);
            return boxes;
        }

        // ------------------------------------------------------------------------------------------------ on a drawing
        /// <summary>Fills in the piece's own joints behind the 18 of the drawing. Both arrays are <see cref="GearSpace.MostBones"/> long.</summary>
        public void Pose(Vector3[] place, Quaternion[] turn)
        {
            for (int i = 0; i < Joints.Length; i++)
            {
                var joint = Joints[i];
                place[GearSpace.Bones + i] = place[joint.at];
                turn[GearSpace.Bones + i] = Quaternion.Slerp(turn[joint.a], turn[joint.b], joint.t);
            }
        }
    }
}
