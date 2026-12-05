using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Animation;
using UnityEditor.U2D.PSD;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.U2D;
using UnityEngine.U2D.Animation;

namespace KageEditor
{
    /// <summary>
    /// Builds Akari's side-profile rig from <c>Assets/Kage/Art/Akari/Akari.psb</c> (written by <c>Tools/akari_psb/pack_psb.py</c>):
    /// <list type="number">
    /// <item>sets the PSD importer up as a character rig (mosaic, multiple sprites, 400 pixels per unit, bilinear, no mipmaps, no
    /// compression) with its document pivot on the ground point between her feet;</item>
    /// <item>writes the skeleton (the gameplay joints, the pauldron helper and a bone per link of every cloth chain), a grid mesh per layer
    /// cut to its painted alpha, and smooth vertex weights per the layer's skin rule (<c>Tools/akari_psb/layers.json</c>);</item>
    /// <item>saves <see cref="PrefabPath"/>: the importer's SpriteSkin prefab with a SortingGroup, a SpriteLibrary whose hand categories
    /// (Grip, Open) a SpriteResolver on each hand swaps, and the two fan sockets;</item>
    /// <item>writes <see cref="MetaPath"/>, what the game's painting (<c>AkariPsbRig</c>) reads beside the prefab: the joints, chains,
    /// grips and face in rig units, each layer's draw order, and the hull and sole points a fallen or planted painting stands on.</item>
    /// </list>
    /// Batch: <c>Unity -batchmode -projectPath . -executeMethod KageEditor.AkariPsbRigBuilder.BuildBatch -quit</c>.
    /// </summary>
    public static class AkariPsbRigBuilder
    {
        public const string PsbPath = "Assets/Kage/Art/Akari/Akari.psb";
        public const string Folder = "Assets/Kage/Resources/Art/PsbRig";
        public const string PrefabPath = Folder + "/AkariPsbRig.prefab";
        public const string LibraryPath = Folder + "/AkariPsbRigLibrary.asset";
        public const string MetaPath = Folder + "/AkariPsbRigMeta.json";
        const string Generated = "Tools/akari_psb/rig.generated.json";
        /// <summary>Grid cell of the layer meshes, in pixels: fine enough for a cloth link to bend smoothly.</summary>
        const int Cell = 8;
        const byte AlphaCut = 6;

        // ------------------------------------------------------------------------------------------------ the generated layout
#pragma warning disable 0649
        [Serializable] class Gen { public int[] canvas; public float ppu; public float[] ground; public float[] face; public float faceRadius; public GenLayer[] layers; public GenBone[] bones; public GenChain[] chains; public GenGrip[] grips; public GenSocket[] sockets; public GenSwap[] swaps; public GenSkin[] skin; }
        [Serializable] class GenLayer { public string name; public int order; public int[] box; }
        [Serializable] class GenBone { public string name, parent; public float[] head, tail; }
        [Serializable] class GenChain { public string name, parent; public float[] points; }
        [Serializable] class GenGrip { public string bone; public float[] grip, fanPivot, fanTip; }
        [Serializable] class GenSocket { public string name, after, bone; }
        [Serializable] class GenSwap { public string category; public string[] labels, layers; }
        [Serializable] class GenSkin { public string layer; public string[] bones, chains; public string blendBone; public float blendBelow, blendFull, blendMax; public bool capelet; public string collar, helper, arm; public float[] top; public float hem, chest, helperShare, armShare; }
#pragma warning restore 0649

        sealed class RigBone
        {
            public string name;
            public int parent = -1;
            public Vector2 head, tail;     // canvas pixels (mirrored canvas: x right, y down)
            public float World => Ang(C(tail) - C(head));
        }

        static int W, H;
        static Vector2 C(Vector2 canvas) => new(canvas.x, H - canvas.y);      // canvas pixels -> document pixels (y up)
        static float Ang(Vector2 v) => Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
        static Vector2 Rot(Vector2 v, float deg)
        {
            float r = deg * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }
        static Vector2 V(float[] a, int i = 0) => new(a[i], a[i + 1]);
        static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        [MenuItem("KAGE/Akari/Build PSB Rig")]
        public static void Build()
        {
            var gen = JsonUtility.FromJson<Gen>(File.ReadAllText(Generated));
            W = gen.canvas[0];
            H = gen.canvas[1];
            var ground = V(gen.ground);

            // ---------------------------------------------------------------- 1. the importer
            AssetDatabase.ImportAsset(PsbPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(PsbPath) as PSDImporter;
            if (importer == null) throw new InvalidOperationException(PsbPath + " is not imported by the PSD importer");
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.useMosaicMode = true;
            importer.useCharacterMode = true;
            // A lengthened layer needs a new sprite rect before its mesh and weights are baked.
            var settings = new SerializedObject(importer);
            settings.FindProperty("m_ResliceFromLayer").boolValue = true;
            settings.ApplyModifiedPropertiesWithoutUndo();
            importer.spritePixelsPerUnit = gen.ppu;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SetImporterPlatformSettings(new TextureImporterPlatformSettings
            {
                name = "DefaultTexturePlatform", maxTextureSize = 4096, textureCompression = TextureImporterCompression.Uncompressed,
                format = TextureImporterFormat.Automatic,
            });
            importer.SaveAndReimport();
            // a reimport replaces the importer object: edit the live one, or the rig below is lost with the stale copy
            importer = (PSDImporter)AssetImporter.GetAtPath(PsbPath);

            // ---------------------------------------------------------------- 2. the skeleton
            var bones = new List<RigBone>();
            var index = new Dictionary<string, int>();
            foreach (var b in gen.bones)
            {
                index[b.name] = bones.Count;
                bones.Add(new RigBone { name = b.name, parent = string.IsNullOrEmpty(b.parent) ? -1 : index[b.parent], head = V(b.head), tail = V(b.tail) });
            }
            var chainPts = new Dictionary<string, Vector2[]>();
            var chainLinks = new Dictionary<string, int[]>();
            var chainParent = new Dictionary<string, int>();
            foreach (var c in gen.chains)
            {
                var pts = new Vector2[c.points.Length / 2];
                for (int i = 0; i < pts.Length; i++) pts[i] = V(c.points, 2 * i);
                chainPts[c.name] = pts;
                chainParent[c.name] = index[c.parent];
                var links = new int[pts.Length - 1];
                for (int j = 0; j < links.Length; j++)
                {
                    links[j] = bones.Count;
                    index[c.name + "_" + j] = bones.Count;
                    bones.Add(new RigBone { name = c.name + "_" + j, parent = j == 0 ? index[c.parent] : links[j - 1], head = pts[j], tail = pts[j + 1] });
                }
                chainLinks[c.name] = links;
            }

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var dp = factory.GetSpriteEditorDataProviderFromObject(importer);
            dp.InitSpriteEditorDataProvider();
            var characterProvider = dp.GetDataProvider<ICharacterDataProvider>();
            var boneProvider = dp.GetDataProvider<ISpriteBoneDataProvider>();
            var meshProvider = dp.GetDataProvider<ISpriteMeshDataProvider>();
            var textureProvider = dp.GetDataProvider<ITextureDataProvider>();
            var character = characterProvider.GetCharacterData();
            var rects = dp.GetSpriteRects();
            var texture = textureProvider.GetReadableTexture2D();
            var pixels = texture.GetPixels32();

            character.bones = bones.Select((b, i) => CharacterBone(bones, i)).ToArray();
            character.pivot = new Vector2(ground.x / W, (H - ground.y) / H);

            var skinOf = gen.skin.ToDictionary(s => s.layer);
            var layerMeta = new List<MetaLayer>();
            int skinned = 0;
            for (int p = 0; p < character.parts.Length; p++)
            {
                var part = character.parts[p];
                var rect = rects.First(r => r.spriteID.ToString() == part.spriteId);
                string layer = rect.name;
                if (!skinOf.TryGetValue(layer, out var rule)) throw new InvalidOperationException("no skin rule for layer " + layer);
                Vector2 origin = part.spritePosition.position;     // document pixels of the sprite rect's bottom-left

                // ---- the mesh: a grid over the painted alpha
                var (verts, tris) = GridMesh(pixels, texture.width, rect.rect);
                // ---- the weights, per the layer's rule, in canvas pixels
                var weights = new List<Dictionary<int, float>>(verts.Count);
                foreach (var v in verts)
                {
                    var canvas = new Vector2(origin.x + v.x, H - (origin.y + v.y));
                    weights.Add(Weigh(rule, canvas, index, chainPts, chainLinks, chainParent));
                }
                var used = weights.SelectMany(w => w.Keys).Distinct().OrderBy(i => i).ToArray();
                part.bones = used;
                character.parts[p] = part;
                var local = new Dictionary<int, int>();
                for (int i = 0; i < used.Length; i++) local[used[i]] = i;
                var meta = new Vertex2DMetaData[verts.Count];
                for (int i = 0; i < verts.Count; i++) meta[i] = new Vertex2DMetaData { position = verts[i], boneWeight = Pack(weights[i], local) };
                meshProvider.SetVertices(rect.spriteID, meta);
                meshProvider.SetIndices(rect.spriteID, tris.ToArray());
                meshProvider.SetEdges(rect.spriteID, Outline(tris));
                boneProvider.SetBones(rect.spriteID, SpriteBones(bones, used, origin));
                if (used.Length > 1) skinned++;

                layerMeta.Add(new MetaLayer
                {
                    name = layer,
                    order = gen.layers.First(l => l.name == layer).order,
                    hull = Units(Hull(pixels, texture.width, rect.rect, origin), ground, gen.ppu),
                    sole = layer.StartsWith("Boot_") ? Units(Sole(pixels, texture.width, rect.rect, origin), ground, gen.ppu) : new Vector2[0],
                });
            }
            characterProvider.SetCharacterData(character);
            dp.Apply();
            EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();
            var saved = ((ISpriteEditorDataProvider)AssetImporter.GetAtPath(PsbPath)).GetDataProvider<ICharacterDataProvider>().GetCharacterData();
            if (saved.bones == null || saved.bones.Length != bones.Count)
                throw new InvalidOperationException($"the importer kept {saved.bones?.Length ?? 0} of {bones.Count} bones");
            Debug.Log($"[AkariPsbRig] {bones.Count} bones, {character.parts.Length} layers ({skinned} on more than one bone)");

            // ---------------------------------------------------------------- 3. the prefab
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            var library = BuildLibrary(gen);
            BuildPrefab(gen, library, ground);

            // ---------------------------------------------------------------- 4. what the game's painting reads
            var metaOut = new Meta
            {
                ppu = gen.ppu,
                face = Unit(V(gen.face), ground, gen.ppu),
                faceRadius = gen.faceRadius / gen.ppu,
                bones = bones.Where(b => !b.name.Contains("_")).Select(b => new MetaBone
                {
                    name = b.name, parent = b.parent < 0 ? "" : bones[b.parent].name,
                    head = Unit(b.head, ground, gen.ppu), tail = Unit(b.tail, ground, gen.ppu),
                }).ToArray(),
                chains = gen.chains.Select(c => new MetaChain
                {
                    name = c.name, parent = c.parent,
                    points = Units(chainPts[c.name].ToList(), ground, gen.ppu),
                }).ToArray(),
                grips = gen.grips.Select(g => new MetaGrip
                {
                    bone = g.bone, grip = Unit(V(g.grip), ground, gen.ppu), fanPivot = Unit(V(g.fanPivot), ground, gen.ppu), fanTip = Unit(V(g.fanTip), ground, gen.ppu),
                }).ToArray(),
                swaps = gen.swaps.Select(s => new MetaSwap { category = s.category, labels = s.labels, layers = s.layers }).ToArray(),
                sockets = gen.sockets.Select(s => new MetaSocket { name = s.name, after = s.after, bone = s.bone }).ToArray(),
                layers = layerMeta.OrderBy(l => l.order).ToArray(),
            };
            File.WriteAllText(MetaPath, JsonUtility.ToJson(metaOut, true));
            AssetDatabase.ImportAsset(MetaPath, ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.SaveAssets();
            Kage.AkariPsbRig.ClearCache();
            Verify(ground, gen.ppu, bones);
        }

        /// <summary>Batch entry: builds and quits (exit code 1 on a failure).</summary>
        public static void BuildBatch()
        {
            int code = 0;
            try { Build(); }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        // ------------------------------------------------------------------------------------------------ bones
        /// <summary>A character bone: a root in document pixels, a child in its parent's frame (pixels, degrees).</summary>
        static SpriteBone CharacterBone(List<RigBone> bones, int i)
        {
            var b = bones[i];
            Vector2 head = C(b.head);
            float world = b.World;
            Vector2 position = head;
            float rotation = world;
            if (b.parent >= 0)
            {
                var p = bones[b.parent];
                position = Rot(head - C(p.head), -p.World);
                rotation = world - p.World;
            }
            return new SpriteBone
            {
                name = b.name, guid = Guid(b.name), parentId = b.parent, length = (C(b.tail) - head).magnitude,
                position = position, rotation = Quaternion.Euler(0f, 0f, rotation), color = new Color32(255, 160, 60, 255),
            };
        }

        /// <summary>
        /// A sprite's own bones: the subset its mesh is weighted to, in character order; a bone whose parent isn't in the subset is a root at
        /// its place in the sprite rect (pixels from its bottom-left), a child is in its nearest weighted ancestor's frame.
        /// </summary>
        static List<SpriteBone> SpriteBones(List<RigBone> bones, int[] used, Vector2 origin)
        {
            var list = new List<SpriteBone>();
            for (int i = 0; i < used.Length; i++)
            {
                var b = bones[used[i]];
                int parent = -1;
                for (int a = b.parent; a >= 0 && parent < 0; a = bones[a].parent)
                    parent = Array.IndexOf(used, a);
                Vector2 head = C(b.head);
                Vector2 position = head - origin;
                float rotation = b.World;
                if (parent >= 0)
                {
                    var p = bones[used[parent]];
                    position = Rot(head - C(p.head), -p.World);
                    rotation = b.World - p.World;
                }
                list.Add(new SpriteBone
                {
                    name = b.name, guid = Guid(b.name), parentId = parent, length = (C(b.tail) - head).magnitude,
                    position = position, rotation = Quaternion.Euler(0f, 0f, rotation), color = new Color32(255, 160, 60, 255),
                });
            }
            return list;
        }

        static string Guid(string name) => new GUID(Hash128.Compute("akari.psb." + name).ToString()).ToString();

        // ------------------------------------------------------------------------------------------------ meshes
        /// <summary>
        /// A grid of <see cref="Cell"/>-pixel quads over every cell that holds paint (with a one-pixel margin), vertices in the sprite rect's
        /// pixels (bottom-left origin), clamped to the rect.
        /// </summary>
        static (List<Vector2> verts, List<int> tris) GridMesh(Color32[] px, int texW, Rect rect)
        {
            int x0 = (int)rect.x, y0 = (int)rect.y, w = (int)rect.width, h = (int)rect.height;
            int nx = Mathf.CeilToInt(w / (float)Cell), ny = Mathf.CeilToInt(h / (float)Cell);
            var filled = new bool[nx, ny];
            for (int cy = 0; cy < ny; cy++)
                for (int cx = 0; cx < nx; cx++)
                {
                    bool any = false;
                    for (int y = Mathf.Max(0, cy * Cell - 1); y < Mathf.Min(h, (cy + 1) * Cell + 1) && !any; y++)
                        for (int x = Mathf.Max(0, cx * Cell - 1); x < Mathf.Min(w, (cx + 1) * Cell + 1); x++)
                            if (px[(y0 + y) * texW + x0 + x].a > AlphaCut) { any = true; break; }
                    filled[cx, cy] = any;
                }
            var verts = new List<Vector2>();
            var tris = new List<int>();
            var at = new Dictionary<int, int>();
            int Vert(int gx, int gy)
            {
                int key = gy * (nx + 1) + gx;
                if (at.TryGetValue(key, out int i)) return i;
                verts.Add(new Vector2(Mathf.Min(gx * Cell, w), Mathf.Min(gy * Cell, h)));
                return at[key] = verts.Count - 1;
            }
            for (int cy = 0; cy < ny; cy++)
                for (int cx = 0; cx < nx; cx++)
                {
                    if (!filled[cx, cy]) continue;
                    int a = Vert(cx, cy), b = Vert(cx + 1, cy), c = Vert(cx + 1, cy + 1), d = Vert(cx, cy + 1);
                    tris.AddRange(new[] { a, c, b, a, d, c });
                }
            return (verts, tris);
        }

        /// <summary>The mesh's boundary edges (edges used by one triangle), for the skinning editor's outline.</summary>
        static Vector2Int[] Outline(List<int> tris)
        {
            var count = new Dictionary<(int, int), int>();
            for (int t = 0; t < tris.Count; t += 3)
                for (int e = 0; e < 3; e++)
                {
                    int a = tris[t + e], b = tris[t + (e + 1) % 3];
                    var key = a < b ? (a, b) : (b, a);
                    count[key] = count.TryGetValue(key, out int n) ? n + 1 : 1;
                }
            return count.Where(kv => kv.Value == 1).Select(kv => new Vector2Int(kv.Key.Item1, kv.Key.Item2)).ToArray();
        }

        /// <summary>The eight extreme painted pixels of a layer (canvas pixels): what a fallen painting is lifted clear of the floor by.</summary>
        static List<Vector2> Hull(Color32[] px, int texW, Rect rect, Vector2 origin)
        {
            var best = new float[8];
            var point = new Vector2[8];
            for (int i = 0; i < 8; i++) best[i] = float.MinValue;
            foreach (var q in Painted(px, texW, rect, origin, 1))
                for (int i = 0; i < 8; i++)
                {
                    float a = 45f * i * Mathf.Deg2Rad;
                    float d = q.x * Mathf.Cos(a) - q.y * Mathf.Sin(a);   // canvas y is down: the directions turn counter-clockwise on screen
                    if (d > best[i]) { best[i] = d; point[i] = q; }
                }
            return point.ToList();
        }

        /// <summary>The lowest painted pixel of each column (canvas pixels), every two pixels: the sole a planted boot rolls on.</summary>
        static List<Vector2> Sole(Color32[] px, int texW, Rect rect, Vector2 origin)
        {
            var list = new List<Vector2>();
            int x0 = (int)rect.x, y0 = (int)rect.y, w = (int)rect.width, h = (int)rect.height;
            for (int x = 0; x < w; x += 2)
                for (int y = 0; y < h; y++)
                    if (px[(y0 + y) * texW + x0 + x].a > 128)
                    {
                        list.Add(new Vector2(origin.x + x + .5f, H - (origin.y + y)));
                        break;
                    }
            return list;
        }

        static IEnumerable<Vector2> Painted(Color32[] px, int texW, Rect rect, Vector2 origin, int step)
        {
            int x0 = (int)rect.x, y0 = (int)rect.y, w = (int)rect.width, h = (int)rect.height;
            for (int y = 0; y < h; y += step)
                for (int x = 0; x < w; x += step)
                    if (px[(y0 + y) * texW + x0 + x].a > 128)
                        yield return new Vector2(origin.x + x + .5f, H - (origin.y + y + .5f));
        }

        // ------------------------------------------------------------------------------------------------ weights
        /// <summary>One vertex's bone weights (character bone index -> weight) by its layer's rule, at <paramref name="q"/> (canvas pixels).</summary>
        static Dictionary<int, float> Weigh(GenSkin rule, Vector2 q, Dictionary<string, int> index,
            Dictionary<string, Vector2[]> chainPts, Dictionary<string, int[]> chainLinks, Dictionary<string, int> chainParent)
        {
            var w = new Dictionary<int, float>();
            void Add(int b, float x) { if (x > 1e-5f) w[b] = (w.TryGetValue(b, out float o) ? o : 0f) + x; }

            if (rule.capelet)
            {
                // the collar is the chest's; toward the hem the rim shares the pauldron helper's half lift and the upper arm's
                float t = Smooth((q.y - rule.top[1]) / (rule.hem - rule.top[1]));
                Add(index[rule.collar], 1f - t * (1f - rule.chest));
                Add(index[rule.helper], t * rule.helperShare);
                Add(index[rule.arm], t * rule.armShare);
            }
            else if (rule.chains != null && rule.chains.Length > 0)
            {
                // every seam of the piece pulls on the vertex (inverse square of its distance), each seam's two nearest links blended at the
                // joint, and the first link and a quarter ease from the parent bone so the piece never tears where it is sewn on
                var share = new float[rule.chains.Length];
                var near = new (int link, float along)[rule.chains.Length];
                float sum = 0f;
                for (int k = 0; k < rule.chains.Length; k++)
                {
                    Closest(chainPts[rule.chains[k]], q, out int link, out float along, out float d);
                    near[k] = (link, along);
                    share[k] = 1f / (64f + d * d);
                    sum += share[k];
                }
                for (int k = 0; k < rule.chains.Length; k++)
                {
                    string chain = rule.chains[k];
                    var links = chainLinks[chain];
                    var (link, along) = near[k];
                    float s = share[k] / sum;
                    float free = Smooth((link + along) / 1.25f);
                    Add(chainParent[chain], s * (1f - free));
                    float own = 1f, other = 0f;
                    int next = link;
                    if (along < .5f && link > 0) { own = .5f + along; other = .5f - along; next = link - 1; }
                    else if (along >= .5f && link < links.Length - 1) { own = 1.5f - along; other = along - .5f; next = link + 1; }
                    Add(links[link], s * free * own);
                    if (other > 0f) Add(links[next], s * free * other);
                }
            }
            else
            {
                int bone = index[rule.bones[0]];
                if (!string.IsNullOrEmpty(rule.blendBone))
                {
                    float t = Smooth((q.y - rule.blendBelow) / (rule.blendFull - rule.blendBelow)) * rule.blendMax;
                    Add(bone, 1f - t);
                    Add(index[rule.blendBone], t);
                }
                else Add(bone, 1f);
            }
            // at most four bones, renormalised
            var top = w.OrderByDescending(kv => kv.Value).Take(4).ToList();
            float total = top.Sum(kv => kv.Value);
            return top.ToDictionary(kv => kv.Key, kv => kv.Value / total);
        }

        static void Closest(Vector2[] pts, Vector2 q, out int seg, out float t, out float dist)
        {
            seg = 0; t = 0f; dist = float.MaxValue;
            for (int i = 0; i < pts.Length - 1; i++)
            {
                Vector2 a = pts[i], ab = pts[i + 1] - a;
                float u = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(1e-9f, ab.sqrMagnitude));
                float d = (a + ab * u - q).magnitude;
                if (d < dist) { dist = d; seg = i; t = u; }
            }
        }

        static BoneWeight Pack(Dictionary<int, float> w, Dictionary<int, int> local)
        {
            var list = w.OrderByDescending(kv => kv.Value).ToList();
            var bw = new BoneWeight();
            for (int i = 0; i < list.Count; i++)
            {
                int b = local[list[i].Key];
                float x = list[i].Value;
                switch (i)
                {
                    case 0: bw.boneIndex0 = b; bw.weight0 = x; break;
                    case 1: bw.boneIndex1 = b; bw.weight1 = x; break;
                    case 2: bw.boneIndex2 = b; bw.weight2 = x; break;
                    default: bw.boneIndex3 = b; bw.weight3 = x; break;
                }
            }
            return bw;
        }

        // ------------------------------------------------------------------------------------------------ prefab
        static SpriteLibraryAsset BuildLibrary(Gen gen)
        {
            var sprites = AssetDatabase.LoadAllAssetsAtPath(PsbPath).OfType<Sprite>().ToDictionary(s => s.name);
            var library = ScriptableObject.CreateInstance<SpriteLibraryAsset>();
            foreach (var swap in gen.swaps)
                for (int i = 0; i < swap.labels.Length; i++)
                    library.AddCategoryLabel(sprites[swap.layers[i]], swap.category, swap.labels[i]);
            AssetDatabase.DeleteAsset(LibraryPath);
            AssetDatabase.CreateAsset(library, LibraryPath);
            return library;
        }

        static void BuildPrefab(Gen gen, SpriteLibraryAsset library, Vector2 ground)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(PsbPath);
            if (source == null) throw new InvalidOperationException(PsbPath + " made no prefab (character mode needs mosaic and multiple sprites)");
            var root = UnityEngine.Object.Instantiate(source);
            root.name = "AkariPsbRig";
            try
            {
                // the importer's unique names turn the Head bone into Head_1 beside the Head layer: give the bones their own names back
                var skeletonNames = new HashSet<string>(gen.bones.Select(b => b.name));
                foreach (var t in Skeleton(root.transform).Values)
                    if (t.name.EndsWith("_1") && skeletonNames.Contains(t.name.Substring(0, t.name.Length - 2))) t.name = t.name.Substring(0, t.name.Length - 2);
                if (root.GetComponent<SortingGroup>() == null) root.AddComponent<SortingGroup>();
                var lib = root.GetComponent<SpriteLibrary>() ?? root.AddComponent<SpriteLibrary>();
                lib.spriteLibraryAsset = library;

                // draw order: the layers in the document's order, two orders apart so the sockets sit between them
                var renderers = root.GetComponentsInChildren<SpriteRenderer>(true).ToDictionary(r => r.gameObject.name);
                foreach (var l in gen.layers)
                    if (renderers.TryGetValue(l.name, out var r)) r.sortingOrder = 2 * l.order;

                // the hands: one renderer per hand, its sprite chosen by a resolver from the library (Grip or Open)
                foreach (var swap in gen.swaps)
                {
                    var keep = renderers[swap.layers[0]];
                    keep.gameObject.name = swap.category;
                    var resolver = keep.gameObject.AddComponent<SpriteResolver>();
                    resolver.SetCategoryAndLabel(swap.category, swap.labels[0]);
                    resolver.ResolveSpriteToSpriteRenderer();
                    for (int i = 1; i < swap.layers.Length; i++) UnityEngine.Object.DestroyImmediate(renderers[swap.layers[i]].gameObject);
                }

                // the fan sockets: on the hand bones at the fan's pivot, the fan's line along their x axis
                var bonesByName = Skeleton(root.transform);
                foreach (var s in gen.sockets)
                {
                    var grip = gen.grips.First(g => g.bone == s.bone);
                    var socket = new GameObject(s.name).transform;
                    socket.SetParent(bonesByName[s.bone], false);
                    Vector2 pivot = Unit(V(grip.fanPivot), ground, gen.ppu), tip = Unit(V(grip.fanTip), ground, gen.ppu);
                    socket.SetPositionAndRotation(root.transform.TransformPoint(pivot), Quaternion.Euler(0f, 0f, Ang(tip - pivot)));
                    int after = gen.layers.First(l => l.name == s.after).order;
                    var marker = socket.gameObject.AddComponent<SpriteRenderer>();   // an empty renderer that only marks the fan's place in the order
                    marker.sortingOrder = 2 * after + 1;
                }
                Directory.CreateDirectory(Folder);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool ok);
                if (!ok) throw new InvalidOperationException("could not save " + PrefabPath);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        // ------------------------------------------------------------------------------------------------ metadata for the game
#pragma warning disable 0649
        [Serializable] public class Meta { public float ppu; public Vector2 face; public float faceRadius; public MetaBone[] bones; public MetaChain[] chains; public MetaGrip[] grips; public MetaSwap[] swaps; public MetaSocket[] sockets; public MetaLayer[] layers; }
        [Serializable] public class MetaBone { public string name, parent; public Vector2 head, tail; }
        [Serializable] public class MetaChain { public string name, parent; public Vector2[] points; }
        [Serializable] public class MetaGrip { public string bone; public Vector2 grip, fanPivot, fanTip; }
        [Serializable] public class MetaSwap { public string category; public string[] labels, layers; }
        [Serializable] public class MetaSocket { public string name, after, bone; }
        [Serializable] public class MetaLayer { public string name; public int order; public Vector2[] hull, sole; }
#pragma warning restore 0649

        /// <summary>The bones by name: the hierarchy under the prefab's Root bone (a layer may share a bone's name, as Head does).</summary>
        static Dictionary<string, Transform> Skeleton(Transform root)
        {
            var top = root.Cast<Transform>().First(t => t.name == "Root" && t.GetComponent<SpriteRenderer>() == null);
            return top.GetComponentsInChildren<Transform>(true).ToDictionary(t => t.name);
        }

        static Vector2 Unit(Vector2 canvas, Vector2 ground, float ppu) => new((canvas.x - ground.x) / ppu, (ground.y - canvas.y) / ppu);
        static Vector2[] Units(List<Vector2> canvas, Vector2 ground, float ppu) => canvas.Select(c => Unit(c, ground, ppu)).ToArray();

        /// <summary>The imported prefab's bones must sit where the layout put them (document pivot on the ground point).</summary>
        static void Verify(Vector2 ground, float ppu, List<RigBone> bones)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var skeleton = Skeleton(prefab.transform);
            float worst = 0f;
            foreach (var b in bones)
            {
                if (!skeleton.TryGetValue(b.name, out var t)) throw new InvalidOperationException("prefab has no bone " + b.name);
                Vector2 expect = Unit(b.head, ground, ppu);
                Vector2 got = prefab.transform.InverseTransformPoint(t.position);
                worst = Mathf.Max(worst, (expect - got).magnitude);
            }
            int skins = prefab.GetComponentsInChildren<SpriteSkin>(true).Length;
            int resolvers = prefab.GetComponentsInChildren<SpriteResolver>(true).Length;
            Debug.Log($"[AkariPsbRig] prefab: {skins} SpriteSkins, {resolvers} SpriteResolvers, worst bone offset {worst:0.0000} units");
            if (worst > .002f) throw new InvalidOperationException($"prefab bones are off the layout by {worst} units");
        }
    }
}
