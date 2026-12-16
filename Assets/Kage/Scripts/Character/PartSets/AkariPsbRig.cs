using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.U2D;
using UnityEngine.U2D.Animation;

namespace Kage
{
    /// <summary>
    /// Akari's side-profile PSB rig as the game reads it: the PSD importer's SpriteSkin prefab of <c>Art/Akari/Akari.psb</c>
    /// (<see cref="PrefabResource"/>, built by <c>KageEditor.AkariPsbRigBuilder</c>) and the builder's metadata beside it
    /// (<see cref="MetaResource"/>). Everything is in rig units: bind space, x forward (she faces right), y up, metres from the ground
    /// point between her feet; the layout's pixels-per-unit sets the painting's height.
    /// <list type="bullet">
    /// <item>Each layer is one textured mesh: the imported sprite mesh carried into rig units through its own bind poses, with the sprite's
    /// bone weights (at most four per vertex) on the rig's bones (<see cref="Bones"/>: the joints, then each cloth chain's links).</item>
    /// <item>A hand is one layer with a skin per label (Grip, Open), the sprites the prefab's SpriteLibrary holds for its category.</item>
    /// <item>Draw orders follow the document, with a block of <see cref="AkariFans.Pieces"/> orders at each fan socket.</item>
    /// </list>
    /// </summary>
    public sealed class AkariPsbRig
    {
        public const string PrefabResource = "Art/PsbRig/AkariPsbRig", MetaResource = "Art/PsbRig/AkariPsbRigMeta";

#pragma warning disable 0649
        [Serializable] class Meta { public float ppu; public Vector2 face; public float faceRadius; public MetaBone[] bones; public MetaChain[] chains; public MetaGrip[] grips; public MetaSwap[] swaps; public MetaSocket[] sockets; public MetaLayer[] layers; }
        [Serializable] class MetaBone { public string name, parent; public Vector2 head, tail; }
        [Serializable] class MetaChain { public string name, parent; public Vector2[] points; }
        [Serializable] class MetaGrip { public string bone; public Vector2 grip, fanPivot, fanTip; }
        [Serializable] class MetaSwap { public string category; public string[] labels, layers; }
        [Serializable] class MetaSocket { public string name, after, bone; }
        [Serializable] class MetaLayer { public string name; public int order; public Vector2[] hull, sole; }
#pragma warning restore 0649

        /// <summary>One painted mesh in rig units and its weights on <see cref="Bones"/> (four slots per vertex).</summary>
        public sealed class Skin
        {
            public string sprite;
            public Vector3[] bind;
            public Vector2[] uv;
            public int[] triangles;
            public int[] bone;
            public float[] weight;
            /// <summary>The bone every vertex is wholly on, or -1 (the mesh is skinned).</summary>
            public int rigid = -1;
            /// <summary>The bone carrying the most weight.</summary>
            public int dominant;

            Mesh _cachedMesh;

            /// <summary>A cached immutable mesh of this skin in rig units, white vertex colours (the texture is the paint).</summary>
            public Mesh Mesh(string name)
            {
                if (_cachedMesh != null) return _cachedMesh;
                var m = new Mesh { name = name };
                m.SetVertices(bind);
                m.SetUVs(0, uv);
                var white = new Color[bind.Length];
                for (int i = 0; i < white.Length; i++) white[i] = Color.white;
                m.SetColors(white);
                m.SetTriangles(triangles, 0);
                m.RecalculateBounds();
                _cachedMesh = m;
                return m;
            }
        }

        public sealed class Layer
        {
            public string name;
            public int order;
            /// <summary>The gameplay bone the layer belongs to (where a rig without the painting would draw it).</summary>
            public B bone;
            public Skin skin;
            /// <summary>A hand's swap category (its skins by label in <see cref="labels"/>), or null.</summary>
            public string category;
            public Dictionary<string, Skin> labels;
            /// <summary>The layer's eight extreme painted points, and a boot's sole (the lowest painted pixel of each column).</summary>
            public Vector2[] hull, sole;
        }

        /// <summary>A joint of the rig: where it turns, its end, and its parent joint.</summary>
        public readonly struct Joint
        {
            public readonly Vector2 head, tail;
            public readonly string parent;
            public Joint(Vector2 head, Vector2 tail, string parent) { this.head = head; this.tail = tail; this.parent = parent; }
        }

        /// <summary>A hand's grip (where the fist closes), its fan's pivot and a point along the fan's sticks.</summary>
        public readonly struct Grip
        {
            public readonly Vector2 grip, fanPivot, fanTip;
            public Grip(Vector2 grip, Vector2 fanPivot, Vector2 fanTip) { this.grip = grip; this.fanPivot = fanPivot; this.fanTip = fanTip; }
        }

        /// <summary>The bind of a bone and where it is now (paint space): <see cref="Apply"/> carries a bind point with it.</summary>
        public struct SkinBone
        {
            public Vector2 bind, at;
            public float cos, sin, width;

            public void Set(Vector2 bindHead, Vector2 now, float turnDegrees, float width = 1f)
            {
                this.width = width;
                bind = bindHead;
                at = now;
                float r = turnDegrees * Mathf.Deg2Rad;
                cos = Mathf.Cos(r);
                sin = Mathf.Sin(r);
            }

            public Vector2 Apply(Vector2 p)
            {
                float x = (p.x - bind.x) * width, y = p.y - bind.y;
                return new Vector2(at.x + cos * x - sin * y, at.y + sin * x + cos * y);
            }
        }

        public readonly List<string> Bones = new();
        public readonly Dictionary<string, int> BoneIndex = new();
        public readonly Dictionary<string, Joint> Joints = new();
        /// <summary>Each cloth chain: its parent joint and its points (root first); link j is the bone "Name_j".</summary>
        public readonly Dictionary<string, (string parent, Vector2[] points)> Chains = new();
        public readonly Dictionary<string, Grip> Grips = new();
        public readonly List<Layer> Layers = new();
        public Texture Texture { get; private set; }
        public Vector2 Face { get; private set; }
        internal float PixelsPerUnit { get; }
        public float FaceRadius { get; private set; }
        /// <summary>The first paint order of each fan's block (the far fan behind her far fist, the near fan behind her near fist).</summary>
        public int FarFanOrder { get; private set; } = -1;
        public int NearFanOrder { get; private set; } = -1;

        static AkariPsbRig _loaded;

        /// <summary>The rig, read once from its resources.</summary>
        public static AkariPsbRig Load() => _loaded ??= new AkariPsbRig();
        /// <summary>Drops the cached rig so the next <see cref="Load"/> reads freshly rebuilt assets.</summary>
        public static void ClearCache() => _loaded = null;

        public Layer Find(string name)
        {
            foreach (var l in Layers) if (l.name == name) return l;
            return null;
        }

        AkariPsbRig()
        {
            var metaAsset = Resources.Load<TextAsset>(MetaResource);
            var prefab = Resources.Load<GameObject>(PrefabResource);
            if (metaAsset == null || prefab == null)
                throw new InvalidOperationException("Akari's PSB rig is missing (Resources/" + PrefabResource + "): run KAGE/Akari/Build PSB Rig");
            var meta = JsonUtility.FromJson<Meta>(metaAsset.text);
            Face = meta.face;
            PixelsPerUnit = meta.ppu;
            FaceRadius = meta.faceRadius;

            foreach (var b in meta.bones)
            {
                Joints[b.name] = new Joint(b.head, b.tail, b.parent);
                AddBone(b.name);
            }
            foreach (var c in meta.chains)
            {
                Chains[c.name] = (c.parent, c.points);
                for (int j = 0; j < c.points.Length - 1; j++) AddBone(c.name + "_" + j);
            }
            foreach (var g in meta.grips) Grips[g.bone] = new Grip(g.grip, g.fanPivot, g.fanTip);

            var skeleton = Skeleton(prefab.transform);
            var toRig = prefab.transform.worldToLocalMatrix;
            var libraryHolder = prefab.GetComponent<SpriteLibrary>();
            var library = libraryHolder != null ? libraryHolder.spriteLibraryAsset : null;
            var renderers = new Dictionary<string, SpriteRenderer>();
            foreach (Transform child in prefab.transform)
            {
                var sr = child.GetComponent<SpriteRenderer>();
                if (sr != null && sr.sprite != null) renderers[child.name] = sr;
            }

            // Leave room behind the ponytail and between sprite layers for MemoryBlade.svg (memory.json).
            int order = 4;
            var layers = new List<MetaLayer>(meta.layers);
            layers.Sort((a, b) => a.order.CompareTo(b.order));
            foreach (var ml in layers)
            {
                MetaSwap swap = null;
                foreach (var s in meta.swaps)
                    if (Array.IndexOf(s.layers, ml.name) >= 0) swap = s;
                if (swap == null || swap.layers[0] == ml.name)
                {
                    string name = swap != null ? swap.category : ml.name;
                    if (name == "Head") order += 2; // the two horn silhouettes sit under the fringe
                    if (!renderers.TryGetValue(name, out var sr)) throw new InvalidOperationException("Akari's PSB prefab has no layer " + name);
                    var layer = new Layer { name = name, order = order, hull = ml.hull, sole = ml.sole, category = swap?.category };
                    order += 2;
                    layer.skin = Read(sr.sprite, skeleton, toRig);
                    if (swap != null)
                    {
                        layer.labels = new Dictionary<string, Skin>();
                        for (int i = 0; i < swap.labels.Length; i++)
                        {
                            var sprite = library != null ? library.GetSprite(swap.category, swap.labels[i]) : null;
                            if (sprite == null) throw new InvalidOperationException($"Akari's sprite library has no {swap.category}/{swap.labels[i]}");
                            layer.labels[swap.labels[i]] = sprite == sr.sprite ? layer.skin : Read(sprite, skeleton, toRig);
                        }
                    }
                    layer.bone = GameplayBone(layer.skin.dominant);
                    if (Texture == null) Texture = sr.sprite.texture;
                    Layers.Add(layer);
                }
                foreach (var socket in meta.sockets)
                {
                    if (socket.after != ml.name) continue;
                    if (socket.bone == "HandF") FarFanOrder = order;
                    else NearFanOrder = order;
                    order += AkariFans.Pieces;
                }
            }
            if (FarFanOrder < 0 || NearFanOrder < 0) throw new InvalidOperationException("Akari's PSB rig has no fan sockets");
            AkariArt.FitProfile(this);
        }

        void AddBone(string name)
        {
            BoneIndex[name] = Bones.Count;
            Bones.Add(name);
        }

        /// <summary>The bones by name: the hierarchy under the prefab's Root bone (a layer may share a bone's name, as Head does).</summary>
        static Dictionary<string, Transform> Skeleton(Transform root)
        {
            foreach (Transform t in root)
            {
                if (t.name != "Root" || t.GetComponent<SpriteRenderer>() != null) continue;
                var map = new Dictionary<string, Transform>();
                foreach (var b in t.GetComponentsInChildren<Transform>(true)) map[b.name] = b;
                return map;
            }
            throw new InvalidOperationException("Akari's PSB prefab has no Root bone");
        }

        /// <summary>
        /// A sprite's mesh in rig units: sprite space to its first bone's space (the sprite's bind pose), to rig space through that bone's
        /// bind in the prefab. The same for every sprite on the bone whatever its own rect and pivot, so a swapped hand lands in place.
        /// </summary>
        Skin Read(Sprite sprite, Dictionary<string, Transform> skeleton, Matrix4x4 toRig)
        {
            var spriteBones = sprite.GetBones();
            if (spriteBones.Length == 0) throw new InvalidOperationException("Akari's sprite " + sprite.name + " has no bones");
            if (!skeleton.TryGetValue(spriteBones[0].name, out var first)) throw new InvalidOperationException("no bone " + spriteBones[0].name);
            var toBind = toRig * first.localToWorldMatrix * sprite.GetBindPoses()[0];

            var map = new int[spriteBones.Length];
            for (int i = 0; i < map.Length; i++)
                map[i] = BoneIndex.TryGetValue(spriteBones[i].name, out int id) ? id : throw new InvalidOperationException("unknown bone " + spriteBones[i].name);

            var verts = sprite.vertices;
            var tris = sprite.triangles;
            var uv = sprite.uv;
            // the weights' native slice lives only until the sprite's next data call: copied out at once, after the others
            var weights = sprite.GetVertexAttribute<BoneWeight>(VertexAttribute.BlendWeight).ToArray();
            var skin = new Skin
            {
                sprite = sprite.name,
                bind = new Vector3[verts.Length],
                uv = uv,
                triangles = new int[tris.Length],
                bone = new int[verts.Length * 4],
                weight = new float[verts.Length * 4],
            };
            for (int i = 0; i < tris.Length; i++) skin.triangles[i] = tris[i];
            var total = new float[Bones.Count];
            bool rigid = true;
            int only = -1;
            for (int v = 0; v < verts.Length; v++)
            {
                Vector3 p = toBind.MultiplyPoint3x4(verts[v]);
                skin.bind[v] = new Vector3(p.x, p.y, 0f);
                var w = weights.Length > v ? weights[v] : new BoneWeight { weight0 = 1f };
                Slot(skin, v, 0, map, w.boneIndex0, w.weight0, total);
                Slot(skin, v, 1, map, w.boneIndex1, w.weight1, total);
                Slot(skin, v, 2, map, w.boneIndex2, w.weight2, total);
                Slot(skin, v, 3, map, w.boneIndex3, w.weight3, total);
                int b0 = skin.bone[v * 4];
                if (skin.weight[v * 4] < .999f || (only >= 0 && b0 != only)) rigid = false;
                only = b0;
            }
            int best = 0;
            for (int b = 1; b < total.Length; b++) if (total[b] > total[best]) best = b;
            skin.dominant = best;
            skin.rigid = rigid ? only : -1;
            return skin;
        }

        static void Slot(Skin skin, int v, int k, int[] map, int index, float weight, float[] total)
        {
            bool on = weight > 0f && index >= 0 && index < map.Length;
            skin.bone[v * 4 + k] = on ? map[index] : -1;
            skin.weight[v * 4 + k] = on ? weight : 0f;
            if (on) total[map[index]] += weight;
        }

        /// <summary>The gameplay bone of a rig bone: a joint is its own (the pauldron helper the chest's), a cloth link its chain's parent's.</summary>
        B GameplayBone(int bone)
        {
            string name = Bones[bone];
            int cut = name.LastIndexOf('_');
            if (cut > 0 && Chains.TryGetValue(name.Substring(0, cut), out var chain)) name = chain.parent;
            if (name == "Pauldron") name = "Chest";
            if (name == "Root") name = "Hips";
            return Enum.TryParse(name, out B b) ? b : B.Chest;
        }
    }
}
