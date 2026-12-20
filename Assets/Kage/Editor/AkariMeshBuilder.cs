using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Kage;

namespace KageEditor
{
    // The binary STL exports are in Tripo's X-depth, Z-up space.
    // Bake the sockets, UVs and shared materials once, keeping raw sources out of Resources.
    public static class AkariMeshBuilder
    {
        const string Root = "Assets/Kage/Art/Tripo/Akari/";
        const string Fan = Root + "Weapon/Akari_Fan_Open", Wheel = Root + "Vfx/Akari_Vfx_Hellwheel";

        const string Closed = Root + "Weapon/Akari_Fan_Closed";
        const string Mask = Root + "MaskHalo/Akari_HannyaMask", Halo = Root + "MaskHalo/Akari_HaloCrown";

        const string Fx = Root + "Vfx/Akari_Vfx_";
        const string Tornado = Fx + "TornadoFunnel", Petal = Fx + "PetalShard";

        [MenuItem("Kage/Akari/Rebuild Tripo meshes")]
        public static void Build()
        {
            var lib = Resources.Load<AkariAttackEffects>("AkariAttackEffects");
            lib.openFan = Read(Fan);
            lib.closedFan = Read(Closed);
            lib.hannyaMask = Read(Mask);
            lib.haloCrown = Read(Halo);
            lib.maskInk = Lacquer(Mask + ".mat", AssetDatabase.LoadAssetAtPath<Texture2D>(Mask + ".png"), false);
            lib.wheel = Read(Wheel);
            lib.oniFangs = Read(Fx + "OniFangs");
            lib.bloodSunEye = Read(Fx + "BloodSun");
            lib.lotusBloom = Read(Fx + "LotusBloom");
            lib.tornadoFunnel = Read(Tornado);
            lib.slashArc = Read(Fx + "SlashArc");
            lib.spikePillar = Read(Fx + "SpikePillar");
            lib.fanDart = Read(Fx + "FanDart");
            lib.petalShard = Read(Petal);
            var ink = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Weapon/CrimsonBlossom.png");
            lib.nearFan = Lacquer(Fan + ".mat", ink, false);
            lib.farFan = Lacquer(Fan + "_Far.mat", ink, true);
            var tessen = AssetDatabase.LoadAssetAtPath<Texture2D>(Closed + ".png");
            lib.nearClosed = Lacquer(Closed + ".mat", tessen, false);
            lib.farClosed = Lacquer(Closed + "_Far.mat", tessen, true);
            var wheel = new Material(Resources.Load<Shader>("Kage/KageAkariVfxMesh3D"));
            wheel.SetTexture("_NoiseTex", AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/Kage/Art/Akari/AttackFx/resources/T_NoiseTile02.png"));
            wheel.SetTextureScale("_NoiseTex", new Vector2(2, 2));
            wheel.SetVector("_ScrollSpeed", new Vector4(.31f, -.17f, 0, 0));
            lib.wheelInk = Save(wheel, Wheel + ".mat");
            // Preserve each emitted petal's authored colour. The mesh supplies its light bands.
            var petal = new Material(lib.wheelInk);
            petal.SetColor("_PhaseDark", new Color(.55f, .35f, .5f));
            petal.SetColor("_PhaseBase", new Color(.95f, .9f, .96f));
            petal.SetColor("_PhaseHigh", Color.white);
            lib.petalInk = Save(petal, Petal + ".mat");
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssetIfDirty(lib);
        }

        static Material Lacquer(string path, Texture2D ink, bool far)
        {
            var mat = new Material(Resources.Load<Shader>("Kage/KageAkariToon3D"));
            mat.mainTexture = ink;
            mat.SetFloat("_Dusk", far ? 1 : 0);
            return Save(mat, path);
        }

        static T Save<T>(T data, string path) where T : Object
        {
            data.name = Path.GetFileNameWithoutExtension(path);
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!existing)
            {
                AssetDatabase.CreateAsset(data, path);
                return data;
            }
            EditorUtility.CopySerialized(data, existing);
            Object.DestroyImmediate(data);
            AssetDatabase.SaveAssetIfDirty(existing);
            return existing;
        }

        static Mesh Read(string path)
        {
            using var file = new BinaryReader(File.OpenRead(path + ".stl"));
            file.BaseStream.Position = 80;
            int count = file.ReadInt32();
            bool fan = path == Fan || path == Closed;
            bool hero = fan || path == Mask;
            int min = hero ? 2000 : path == Petal ? 1 : 500;
            int max = hero ? 5000 : path == Petal ? 199 : 3500;
            if (count < min || count > max || file.BaseStream.Length != 84 + count * 50)
                throw new InvalidDataException(path);
            var welded = new Dictionary<Vector3, int>();
            var verts = new List<Vector3>();
            var uv = new List<Vector2>();
            var colors = new List<Color32>();
            var indices = new int[count * 3];
            for (int i = 0; i < count; i++)
            {
                file.BaseStream.Position += 12;
                for (int j = 0; j < 3; j++)
                {
                    Vector3 p = new(file.ReadSingle(), file.ReadSingle(), file.ReadSingle());
                    if (!welded.TryGetValue(p, out int index))
                    {
                        index = verts.Count;
                        welded.Add(p, index);
                        if (path == Closed)
                        {
                            // The ring sits 36 mm behind the jewel, shared with the tassel knot.
                            verts.Add(new Vector3((p.z - .072f) * .553f, p.y * .84f, .04f + p.x * .36f));
                            uv.Add(new Vector2(.5f + 2.65f * p.y, .009f + .982f * p.z));
                            colors.Add(new Color32(93, 26, 47, 255));
                        }
                        else if (fan)
                        {
                            // Hinge at Z=.032. X in bind space runs down the central rib.
                            verts.Add(new Vector3((p.z - .032f) * .83f, p.y * .98f, .04f + p.x * .55f));
                            uv.Add(new Vector2(.5f + .973f * p.y, .06f + 1.405f * p.z));
                            // Unlit snapshots use this flat ink instead of the hero's lacquer.
                            colors.Add(new Color32(93, 26, 47, 255));
                        }
                        else if (path == Mask)
                        {
                            // The nose projects toward +X in this export. Keep the cheek outline in register.
                            verts.Add(new Vector3(p.y, p.z - .5f, -p.x));
                            uv.Add(new Vector2(.5f + p.y * .965f, .012f + .965f * p.z));
                            colors.Add(Color.white);
                        }
                        else if (path == Halo)
                        {
                            // Recenter on the empty circlet. Compress the tall metalwork above it.
                            Vector2 d = new(p.y, p.z - .33f);
                            float r = d.magnitude;
                            Vector2 v = d.normalized * (.92f + .88f * (r - .28f));
                            verts.Add(new Vector3(v.x, v.y, p.x * .55f));
                            uv.Add(new Vector2(p.y + .5f, p.z));
                            colors.Add(Color.white);
                        }
                        else if (path == Wheel)
                        {
                            Vector2 d = new(p.y, p.z - .5f);
                            float r = d.magnitude;
                            float tooth = Mathf.Repeat(Mathf.Atan2(d.y, d.x) * 12 / (2 * Mathf.PI), 1);
                            float spike = Mathf.Pow(1 - Mathf.Abs(2 * tooth - 1), 3) * Mathf.InverseLerp(.438f, .485f, r);
                            // Thin the inner rings, sweep the twelve points out from the outer bevel.
                            Vector2 v = d.normalized * (.16f + 1.4f * r + .14f * spike);
                            verts.Add(new Vector3(v.x, v.y, p.x * 1.3f));
                            uv.Add(d + Vector2.one * .5f);
                            colors.Add(Color.white);
                        }
                        else
                        {
                            verts.Add(EffectVertex(path, p, out var tex));
                            uv.Add(tex);
                            colors.Add(Color.white);
                        }
                    }
                    indices[i * 3 + (hero ? 2 - j : j)] = index;
                }
                file.ReadUInt16();
            }
            if (path == Tornado) SplitWrap(verts, uv, colors, indices);
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uv);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            return Save(mesh, path + ".asset");
        }
        // Unit dimensions allow the visual to follow the authored hazard size. The
        // column and funnel grow from the floor, the other models spin about their centres.
        static Vector3 EffectVertex(string path, Vector3 p, out Vector2 uv)
        {
            uv = new Vector2(.5f + p.y, p.z);
            switch (path)
            {
                case Fx + "OniFangs": return new Vector3(p.y, p.z - .445f, p.x);
                case Fx + "BloodSun": return new Vector3(p.y, p.z - .249f, p.x);
                case Fx + "LotusBloom": return new Vector3(p.y, p.z - .487f, p.x);
                case Fx + "SpikePillar": return new Vector3(1.64f * p.y, p.z, p.x);
                case Fx + "FanDart": return new Vector3(p.x, p.z - .5f, -p.y);
                case Tornado:
                    uv = new Vector2(.5f + Mathf.Atan2(p.x, p.y) / (2 * Mathf.PI), p.z);
                    return new Vector3(1.42f * p.y, p.z, 1.42f * p.x);
                case Petal:
                    uv = new Vector2(.5f + p.x, .5f + p.y);
                    return new Vector3(p.x * .8f, p.y, (p.z - .238f) * .6f);
                case Fx + "SlashArc": return new Vector3(p.y, p.z - .5f, p.x);
                default: throw new InvalidDataException(path);
            }
        }

        // Give faces crossing the cylindrical seam a copy of their low-U vertices
        // on the adjacent tile. A scrolling band must never run back across a triangle.
        static void SplitWrap(List<Vector3> verts, List<Vector2> uv, List<Color32> colors, int[] indices)
        {
            var copies = new Dictionary<int, int>();
            for (int i = 0; i < indices.Length; i += 3)
            {
                float a = uv[indices[i]].x, b = uv[indices[i + 1]].x, c = uv[indices[i + 2]].x;
                if (Mathf.Max(a, b, c) - Mathf.Min(a, b, c) <= .5f) continue;
                for (int j = i; j < i + 3; j++)
                {
                    int index = indices[j];
                    if (uv[index].x >= .5f) continue;
                    if (!copies.TryGetValue(index, out int clone))
                    {
                        clone = verts.Count;
                        copies.Add(index, clone);
                        verts.Add(verts[index]);
                        uv.Add(uv[index] + Vector2.right);
                        colors.Add(colors[index]);
                    }
                    indices[j] = clone;
                }
            }
        }
    }
}
