using UnityEngine;

namespace Kage.CombatLab
{
    /// <summary>
    /// Kage's ink: a painted stroke for each strike, and the flares, sparks, splatter and dust of its impacts. The Prototype's
    /// CombatArena drives it, and so does the game through <see cref="KageInk"/>, which gives it no camera or target of its own.
    /// </summary>
    public sealed class InkImpact : MonoBehaviour
    {
        public Material ink, radiance;
        public Texture2D crescent, bristles;
        public Camera view;
        public SpriteRenderer target;
        /// <summary>Unscaled seconds left of the 60 ms hitstop.</summary>
        public float FreezeRemaining { get; private set; }
        public bool StrokeVisible => inkFx != null && live.Visible;
        /// <summary>The live stroke is pinned to the blade tip instead of the body.</summary>
        public bool Pinned => live != null && live.kind == StrokeKind.Thrust;

        /// <summary>Strokes that may be on screen at once: one more takes the oldest one's place. Set it before the first call.</summary>
        [System.NonSerialized] public int strokes = 1;
        /// <summary>What the draw orders of the layers over and behind the fighters start from. Set them before the first call.</summary>
        [System.NonSerialized] public int front, behind;

        // Strokes, sparks and dust are built at the first size. The layers scale them about the world
        // origin, on the deck line, so public calls take and return world units.
        float Size = SpriteClips.KageSize;

        // Shader shapes past the stroke kinds, matched in Stroke.hlsl.
        const float Ring = 7, Flat = 8, Puff = 9;
        // Per stroke kind: seconds on screen, and how long before it starts to erode.
        static readonly float[] Lives = { .27f, .33f, .3f, .34f, .29f, .31f, .46f };
        static readonly float[] Holds = { .09f, .15f, .1f, .13f, .095f, .11f, .19f };
        const float Wipe = .05f, PierceLife = .3f, FlashFrames = 3, PunchLife = .4f, Deck = .04f;
        // The drawn length of his katana, which every stroke was painted for.
        const float Katana = 1.09f;
        const int Steps = 72, MoteCount = 160, Embers = 22, Strands = 16;
        static readonly int FlowId = Shader.PropertyToID("_Flow");
        static readonly int AgeId = Shader.PropertyToID("_Age");
        enum Mote : byte { None, Spark, Splat, Dust, Speck, Streak }
        // How a slash travels: overhead down, down in front of the face, level across, or rising.
        enum Cut : byte { Fall, Short, Level, Rise }

        struct Particle
        {
            public Mote type;
            public Vector2 at, velocity;
            public float age, life, size, gravity, drag;
            public Color color;
            /// <summary>Thrown by an impact, so it plays through a hitstop.</summary>
            public bool burst;
        }

        /// <summary>One painted stroke. The layers behind the body are for the far half of a spin.</summary>
        sealed class Stroke
        {
            public readonly Sweep sweep = new();
            public WeaponLook look;
            public bool Split => kind == StrokeKind.Spin && look == null;

            public void Place(Vector2 at, Quaternion turn)
            {
                rim.transform.SetPositionAndRotation(at, turn);
                core.transform.SetPositionAndRotation(at, turn);
                backRim.transform.SetPositionAndRotation(at, turn);
                backCore.transform.SetPositionAndRotation(at, turn);
            }

            public readonly Vector3[] path = new Vector3[(Steps + 1) * 2];
            public readonly MaterialPropertyBlock block = new();
            public MeshRenderer rim, core, backRim, backCore;
            public Mesh ribbon, rear;
            public StrokeKind kind;
            public StrokePalette palette;
            public Vector2 heading = Vector2.right;
            public float age = 1, life = .27f, flow;
            public bool Visible => age < life;

            public void Paint()
            {
                rim.enabled = core.enabled = Visible;
                backRim.enabled = backCore.enabled = Visible && Split;
                block.SetFloat(AgeId, age);
                block.SetFloat(FlowId, flow);
                rim.SetPropertyBlock(block);
                core.SetPropertyBlock(block);
                backRim.SetPropertyBlock(block);
                backCore.SetPropertyBlock(block);
            }
        }

        // A camera can miss drawings at high move rates. Keep the whole sweep through those drawings,
        // ending at the one actually on screen. Points already painted stay in world space.
        sealed class Sweep
        {
            struct Sample
            {
                public Vector2 tip, root;
                public float distance;
            }

            readonly Sample[] _points = new Sample[24];
            int _count, _slot;
            Vector2 _feet;
            bool _off;

            public void Begin(SpriteClip clip, int strike, bool off, Vector2 feet)
            {
                _off = off;
                _slot = clip.Slot(Mathf.Max(0, strike - 1)) - 1;
                _count = 0;
                _feet = feet;
            }

            public void Trace(SpriteClip clip, float exposure, Vector2 feet, float facing, float scale, float size, Stroke stroke)
            {
                int end = clip.Slot(exposure), first = _slot;
                Vector2 Anchor(float[] uv, Vector2 at) => SpriteFighterView.Anchor(clip, uv, at, facing, scale);
                for (int slot = Mathf.Min(first + 1, end); slot <= end; slot++)
                {
                    var image = clip.images[clip.drawings[slot]];
                    Vector2 at = slot == end ? feet : Vector2.Lerp(_feet, feet, (slot - first) / (float)(end - first));
                    var point = new Sample {
                        root = Anchor(clip.Unarmed ? image.pivot : _off ? image.Off_Hilt : image.Blade_Hilt, at),
                        tip = Anchor(clip.Unarmed ? image.contact : _off ? image.Off_Tip : image.Blade_Tip, at)
                    };
                    if (_count > 0)
                    {
                        var last = _points[_count - 1];
                        float step = Vector2.Distance(point.tip, last.tip);
                        point.distance = last.distance + step;
                        if (step < .004f) { point.distance = last.distance; _points[_count - 1] = point; continue; }
                    }
                    if (_count == _points.Length)
                    {
                        _count--;
                        System.Array.Copy(_points, 1, _points, 0, _count);
                    }
                    _points[_count++] = point;
                }
                _slot = end;
                _feet = feet;
                var head = _points[_count - 1];
                Vector2 tip = head.tip;
                Vector2 axis = (tip - head.root).normalized;
                float length = head.distance - _points[0].distance;
                float reveal = Mathf.Lerp(.32f, 1f, Mathf.Clamp01(stroke.age / Wipe));
                float into = 1 - Mathf.Exp(-Mathf.Max(0f, stroke.flow - Wipe) / Holds[(int)stroke.kind]);
                // Draw from the chamber into the blow, then pull the thin tail forward as he follows through.
                float tail = head.distance - Mathf.Min(length, 4.2f * size) * reveal * (1f - .36f * into);
                int n = 1;
                bool thrust = stroke.kind == StrokeKind.Thrust;
                bool palm = stroke.kind is StrokeKind.Palm or StrokeKind.Burst;
                for (int i = 0; i <= Steps; i++)
                {
                    float u = (float)i / Steps;
                    Vector2 inside, outside;
                    if (palm)
                    {
                        Vector2 push = new Vector2(facing, Mathf.Clamp(axis.y, -.65f, .65f)).normalized;
                        Vector2 centre = tip + push * (size * u * (stroke.kind == StrokeKind.Burst ? 1.8f : 1.05f));
                        Vector2 width = Vector2.Perpendicular(push) * (size * (.06f + .54f * u));
                        inside = centre - width;
                        outside = centre + width;
                    }
                    else
                    {
                        float d = Mathf.Lerp(tail, head.distance, u);
                        while (n < _count - 1 && _points[n].distance < d) n++;
                        var a = _points[n - 1];
                        var b = _points[Mathf.Min(n, _count - 1)];
                        float t = Mathf.InverseLerp(a.distance, b.distance, d);
                        Vector2 dir = (b.tip - a.tip).normalized;
                        // Round the turn through the samples. Clamp the tangents to this interval so
                        // a sudden change of speed can't throw the point beyond the next drawing.
                        float span = b.distance - a.distance;
                        Vector2 incoming = (b.tip - _points[Mathf.Max(0, n - 2)].tip).normalized * span;
                        Vector2 outgoing = (_points[Mathf.Min(_count - 1, n + 1)].tip - a.tip).normalized * span;
                        Vector2 p = Vector2.Lerp(a.tip, b.tip, t * t * (3 - 2 * t))
                            + t * (1 - t) * ((1 - t) * incoming - t * outgoing);
                        if (thrust)
                        {
                            // A long thrust reads along the shaft too, even on a held point.
                            Vector2 centre = Vector2.Lerp(tip, head.root, (1f - u) * reveal) + (p - tip) * (1f - u) * .45f;
                            Vector2 side = Vector2.Perpendicular(axis) * (.21f * size);
                            inside = centre - side;
                            outside = centre + side;
                        }
                        else
                        {
                            Vector2 inward = Vector2.Lerp(a.root, b.root, t) - p;
                            // A near-axial cut would turn the ribbon edge-on.
                            Vector2 normal = Vector2.Perpendicular(dir);
                            float side = Vector2.Dot(normal, inward.normalized);
                            float width = Mathf.Min(inward.magnitude, size * (stroke.kind == StrokeKind.Kick ? .45f : .60f));
                            outside = p;
                            inside = p + (inward.normalized + normal * Mathf.Clamp(side * 2f, -.46f, .46f)).normalized * width;
                        }
                    }
                    stroke.path[i * 2] = (inside - tip) / size;
                    stroke.path[i * 2 + 1] = (outside - tip) / size;
                }
                stroke.ribbon.vertices = stroke.path;
                stroke.ribbon.RecalculateBounds();
                stroke.Place(tip, Quaternion.identity);
            }
        }

        /// <summary>A fixed pool of quads rebuilt each frame.</summary>
        sealed class Batch
        {
            const int Cap = 256;
            readonly Vector3[] points = new Vector3[Cap * 4];
            readonly Vector2[] coords = new Vector2[Cap * 4];
            readonly Color[] tints = new Color[Cap * 4];
            readonly int[] faces = new int[Cap * 6];
            public readonly Mesh mesh;
            public MeshRenderer renderer;
            int count, shown;

            public Batch(string label)
            {
                mesh = new Mesh { name = label };
                for (int i = 0; i < Cap; i++)
                {
                    int a = i * 4, b = i * 6;
                    faces[b] = faces[b+3] = a;
                    faces[b+1] = a+1;
                    faces[b+2] = faces[b+4] = a+2;
                    faces[b+5] = a+3;
                    coords[a+1] = new Vector2(0, 1);
                    coords[a+2] = new Vector2(1, 1);
                    coords[a+3] = new Vector2(1, 0);
                }
            }

            public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
            {
                if (count == Cap) return;
                int i = count++ * 4;
                points[i] = a; points[i+1] = b; points[i+2] = c; points[i+3] = d;
                tints[i] = tints[i+1] = tints[i+2] = tints[i+3] = color;
            }

            public void Shard(Vector2 center, Vector2 direction, float length, float width, Color color)
            {
                Vector2 cross = Vector2.Perpendicular(direction) * width;
                Quad(center - direction * length, center + cross, center + direction * length, center - cross, color);
            }

            public void Upload()
            {
                if (count > 0 || shown > 0)
                {
                    mesh.Clear();
                    if (count > 0)
                    {
                        mesh.SetVertices(points, 0, count * 4);
                        mesh.SetUVs(0, coords, 0, count * 4);
                        mesh.SetColors(tints, 0, count * 4);
                        mesh.SetTriangles(faces, 0, count * 6, 0);
                    }
                    renderer.enabled = count > 0;
                }
                shown = count;
                count = 0;
            }
        }

        MaterialPropertyBlock flash, pierce;
        MeshRenderer pierceRim, pierceCore;
        Mesh ring;
        Stroke[] painted;
        Stroke live;
        Batch inkFx, puffs, glowFx, auraInk, auraGlow;
        readonly Vector2[] uv = new Vector2[(Steps + 1) * 2];
        readonly int[] triangles = new int[Steps * 6], frontHalf = new int[Steps * 3], backHalf = new int[Steps * 3];
        readonly Particle[] motes = new Particle[MoteCount];
        int nextMote, nextStroke;

        Vector2 contact, punch, guardAt, aura;
        // Serialized, so a recompile in Play mode can't lose where the camera rests.
        [SerializeField, HideInInspector] Vector3 cameraHome;
        [SerializeField, HideInInspector] bool homed;
        float impactAge = 1, pierceAge = 1, punchAge = 1, guardAge = 1, guardSide = 1;
        float charge, held, clock;
        int hitFrame = -10;
        bool parried;
        uint seed = 2463534242;

        float Rand(float from = 0, float to = 1)
        {
            seed ^= seed << 13;
            seed ^= seed >> 17;
            seed ^= seed << 5;
            return from + (to - from) * (seed & 0xffffff) / 16777216f;
        }

        static float Hash(float n) => Mathf.Repeat(Mathf.Sin(n * 23.311f + 1) * 138.136f, 1);

        // A layer left from before a recompile is taken over, never doubled.
        MeshRenderer Layer(string label, Mesh mesh, Material material, int order, float shape = -1)
        {
            var old = transform.Find(label);
            var go = old ? old.gameObject : new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            go.transform.localScale = new Vector3(Size, Size, 1);
            var filter = go.GetComponent<MeshFilter>();
            if (filter.sharedMesh && filter.sharedMesh != mesh) Free(filter.sharedMesh);
            filter.sharedMesh = mesh;
            var layer = go.GetComponent<MeshRenderer>();
            layer.sharedMaterial = material;
            layer.sortingOrder = (order < 10 ? behind : front) + order;
            layer.enabled = false;
            if (shape >= 0)
            {
                var block = new MaterialPropertyBlock();
                block.SetFloat("_Shape", shape);
                block.SetTexture("_Bristles", bristles);
                layer.SetPropertyBlock(block);
            }
            return layer;
        }

        Batch Pool(string label, Material material, int order, float shape)
        {
            var batch = new Batch(label);
            batch.renderer = Layer(label, batch.mesh, material, order, shape);
            return batch;
        }

        static void Free(Mesh mesh)
        {
            if (!mesh) return;
            if (Application.isPlaying) Destroy(mesh);
            else DestroyImmediate(mesh);
        }

        void Awake()
        {
            if (view) (cameraHome, homed) = (view.transform.position, true);
            Ensure();
        }

        // Builds the pools and layers once. A recompile in Play mode drops them and does not run Awake again, so every
        // public call that draws asks first.
        void Ensure()
        {
            if (inkFx != null) return;
            flash = new MaterialPropertyBlock();
            pierce = new MaterialPropertyBlock();
            if (!homed && view) (cameraHome, homed) = (view.transform.position, true);
            for (int i = 0; i <= Steps; i++)
            {
                float u = (float)i / Steps;
                uv[2*i] = new Vector2(u, 0);
                uv[2*i+1] = new Vector2(u, 1);
                if (i == Steps) continue;
                int a = i * 2, b = i * 6;
                triangles[b] = a;
                triangles[b+1] = triangles[b+4] = a+1;
                triangles[b+2] = triangles[b+3] = a+2;
                triangles[b+5] = a+3;
            }
            System.Array.Copy(triangles, 0, backHalf, 0, backHalf.Length);
            System.Array.Copy(triangles, backHalf.Length, frontHalf, 0, frontHalf.Length);
            // Kage sorts at 3 and the post at 2, so order 1 passes behind both.
            painted = new Stroke[strokes];
            for (int i = 0; i < strokes; i++)
            {
                string label = i == 0 ? "" : " " + (i + 1);
                var s = painted[i] = new Stroke { ribbon = new Mesh { name = "Stroke" }, rear = new Mesh { name = "Stroke behind the body" } };
                s.backRim = Layer("Ink edge behind" + label, s.rear, ink, 0);
                s.backCore = Layer("Bloom core behind" + label, s.rear, radiance, 1);
                s.rim = Layer("Ink edge" + label, s.ribbon, ink, 10);
                s.core = Layer("Bloom core" + label, s.ribbon, radiance, 11);
                s.block.SetTexture("_Bristles", bristles);
            }
            live = painted[0];
            auraInk = Pool("Aura ink", ink, 0, Flat);
            auraGlow = Pool("Aura core", radiance, 1, Flat);
            puffs = Pool("Deck dust", ink, 12, Puff);
            inkFx = Pool("Splatter", ink, 12, Flat);
            glowFx = Pool("Sparks and flare", radiance, 13, Flat);
            ring = PierceRing();
            pierceRim = Layer("Pierce ink", ring, ink, 14);
            pierceCore = Layer("Pierce core", ring, radiance, 15);
            pierce.SetTexture("_Bristles", bristles);
            pierce.SetFloat("_Shape", Ring);
            pierce.SetFloat("_Hold", .2f);
            pierce.SetFloat("_Life", Wipe + PierceLife);
            Clear();
        }

        /// <summary>Takes everything off the screen and lets the hitstop go.</summary>
        public void Clear()
        {
            if (inkFx == null) return;
            FreezeRemaining = charge = held = 0;
            impactAge = pierceAge = punchAge = guardAge = 1;
            hitFrame = -10;
            System.Array.Clear(motes, 0, motes.Length);
            foreach (var s in painted)
            {
                s.age = 1;
                foreach (var layer in new[] { s.rim, s.core, s.backRim, s.backCore })
                    if (layer) layer.enabled = false;
            }
            foreach (var layer in new[] { pierceRim, pierceCore, inkFx.renderer,
                         puffs.renderer, glowFx.renderer, auraInk.renderer, auraGlow.renderer })
                if (layer) layer.enabled = false;
            if (view) view.transform.position = cameraHome;
            Unflash();
        }

        /// <summary>
        /// Draws everything at this world size of a unit of the first version (<see cref="SpriteClips.KageSize"/> in the Prototype).
        /// A new size takes what is on screen away.
        /// </summary>
        public void Fit(float size)
        {
            if (Mathf.Abs(size - Size) < .001f) return;
            Size = size;
            if (inkFx == null) return;
            Clear();
            foreach (Transform layer in transform) layer.localScale = new Vector3(size, size, 1);
        }

        // Switched off, nothing may hang on the screen or hold the fight.
        void OnDisable()
        {
            Clear();
        }

        void Unflash()
        {
            if (!target) return;
            flash.SetFloat("_Flash", 0);
            target.SetPropertyBlock(flash);
        }

        void OnDestroy()
        {
            if (view && homed) view.transform.position = cameraHome;
            if (flash != null) Unflash();
            Free();
        }

        /// <summary>Lets the meshes go. Only needed where Unity doesn't call OnDestroy, in edit mode.</summary>
        public void Free()
        {
            if (painted == null) return;
            foreach (var s in painted) { Free(s.ribbon); Free(s.rear); }
            foreach (var mesh in new[] { ring, inkFx.mesh, puffs.mesh, glowFx.mesh, auraInk.mesh, auraGlow.mesh }) Free(mesh);
        }

        // Unit ring seen nearly edge-on: thin along X, tall along Y.
        static Mesh PierceRing()
        {
            var points = new Vector3[(Steps + 1) * 2];
            var coords = new Vector2[points.Length];
            var faces = new int[Steps * 6];
            for (int i = 0; i <= Steps; i++)
            {
                float u = (float)i / Steps, angle = 2 * Mathf.PI * u;
                for (int j = 0; j < 2; j++)
                {
                    float radius = .82f + .3f * j;
                    points[2*i+j] = new Vector3(Mathf.Cos(angle) * radius * .36f, Mathf.Sin(angle) * radius);
                    coords[2*i+j] = new Vector2(u, j);
                }
                if (i == Steps) continue;
                int a = i * 2, b = i * 6;
                faces[b] = a;
                faces[b+1] = faces[b+4] = a+1;
                faces[b+2] = faces[b+3] = a+2;
                faces[b+5] = a+3;
            }
            return new Mesh { name = "Pierce ring", vertices = points, uv = coords, triangles = faces };
        }

        static Vector2 Spoke(float radians) => new(Mathf.Cos(radians), Mathf.Sin(radians));
        static float Angle(Vector2 v) => Mathf.Atan2(v.y, v.x);

        /// <summary>
        /// World edges of a stroke: column i holds v=0 then v=1. Returns the direction it strikes.
        /// </summary>
        static Vector2 Shape(in StrokeSpec s, Vector3[] edges)
        {
            float f = s.facing < 0 ? -1 : 1;
            bool heavy = s.palette == StrokePalette.Crimson;
            Vector2 blade = s.tip - s.hilt, forward = new(f, 0);
            float length = blade.magnitude;
            Vector2 axis = length > .05f ? blade / length : forward;
            if (length < .2f) length = 1;
            // A longer weapon paints a longer stroke, not a thicker one.
            float heft = Mathf.Min(length, Katana);
            Vector2 center = s.pivot, heading = forward, apex = default, side = default;
            float reach = 1, width = 0, end = 0, turn = 1, span = 0, tuck = 1, a = 0, b = 0, dip = 0;
            Cut cut = Cut.Fall;
            if (s.kind is StrokeKind.Slash or StrokeKind.Kick)
            {
                // Force goes the way the weapon came, mostly forward.
                Vector2 way = s.contact - s.windup;
                heading = new Vector2(f, Mathf.Clamp(way.y / Mathf.Max(Mathf.Abs(way.x), .5f), -1.2f, 1.2f) * .7f).normalized;
            }
            if (s.kind == StrokeKind.Slash)
            {
                float rise = s.tip.y - s.windup.y;
                cut = rise > .6f ? Cut.Rise : rise > -.6f ? Cut.Level : (s.tip - center).magnitude < 1.6f ? Cut.Short : Cut.Fall;
            }
            switch (s.kind)
            {
                case StrokeKind.Slash when cut is Cut.Level or Cut.Rise:
                {
                    // From the wind-up behind, under and across the body, up into the tip.
                    float back = f * Mathf.Min(s.windup.x * f, center.x * f - .8f);
                    a = (back + s.tip.x) * .5f;
                    b = Mathf.Abs(s.tip.x - back) * .5f;
                    end = s.tip.y;
                    bool level = cut == Cut.Level;
                    tuck = level ? Mathf.Clamp(s.windup.y, end - .15f, end + .45f) : Mathf.Max(.25f, Mathf.Min(s.windup.y, end - 1.2f));
                    dip = level ? (tuck - end) * .5f + .78f : Mathf.Max(.1f, Mathf.Lerp(tuck, end, .25f) - Mathf.Max(.3f, tuck - .45f));
                    width = Mathf.Min(level ? .7f : .86f, .9f * length) * (heavy ? 1.1f : 1);
                    break;
                }
                case StrokeKind.Slash when cut == Cut.Short:
                    // A short blade cuts down in front of the face, never over it.
                    a = center.x + f * .4f;
                    b = Mathf.Max(.4f, (s.tip.x - a) * f);
                    end = s.tip.y;
                    dip = Mathf.Max(1.5f, 2.55f - end);
                    width = heavy ? .85f : .75f;
                    break;
                case StrokeKind.Slash:
                {
                    // The blade sweeps the band between hilt and tip around the hips.
                    Vector2 arm = s.tip - center, before = s.windup - center;
                    reach = arm.magnitude + .05f;
                    width = Mathf.Clamp(reach - (s.hilt - center).magnitude, .6f * length, 1.05f * length) * (heft / length) * (heavy ? 1.15f : 1);
                    end = Angle(arm);
                    float swept = Mathf.DeltaAngle(Angle(before) * Mathf.Rad2Deg, end * Mathf.Rad2Deg);
                    turn = Mathf.Abs(swept) < 8 ? -f : Mathf.Sign(swept);
                    span = (Mathf.Clamp(Mathf.Abs(swept), 120, 185) + 10) * Mathf.Deg2Rad;
                    break;
                }
                case StrokeKind.Kick:
                {
                    // A kick unwinds from the chambered knee to the foot around the hip.
                    Vector2 leg = s.contact - center, knee = s.windup - center;
                    reach = leg.magnitude + .14f;
                    float cross = knee.x * leg.y - knee.y * leg.x;
                    turn = Mathf.Abs(cross) < .05f ? f : Mathf.Sign(cross);
                    end = Angle(leg);
                    span = Mathf.Clamp(s.sweep, 140, 180) * Mathf.Deg2Rad;
                    tuck = Mathf.Clamp(knee.magnitude / reach, .62f, .9f);
                    break;
                }
                case StrokeKind.Low:
                    // From behind the heels to the blade tip. a is the middle, b half the run.
                    reach = Mathf.Max(1, Mathf.Abs(s.tip.x - s.body.x));
                    a = s.body.x + f * reach * .15f;
                    b = reach * .85f + .06f;
                    end = Mathf.Clamp(s.tip.y, .3f, 1.1f);
                    dip = end + .14f;
                    width = heavy ? .66f : .56f;
                    break;
                case StrokeKind.Spin:
                    center = new Vector2(s.body.x, Mathf.Max(s.tip.y, .6f));
                    reach = Mathf.Max(.8f, Mathf.Abs(s.tip.x - s.body.x));
                    width = Mathf.Min(.62f, reach * .34f) * (heavy ? 1.1f : 1);
                    break;
                case StrokeKind.Thrust:
                    a = -length - .9f * heft;
                    b = .14f * heft;
                    width = (heavy ? .44f : .38f) * heft;
                    heading = axis;
                    side = Vector2.Perpendicular(axis) * f;
                    apex = s.tip;
                    break;
                default:
                {
                    bool burst = s.kind == StrokeKind.Burst;
                    Vector2 push = s.contact - s.windup;
                    if (push.x * f > .2f)
                        heading = new Vector2(f, Mathf.Clamp(push.y / Mathf.Abs(push.x), -.25f, .25f)).normalized;
                    side = Vector2.Perpendicular(heading) * f;
                    apex = s.contact - heading * .2f;
                    b = (burst ? 1.9f : 1.15f) + .2f;
                    reach = burst ? .9f : .58f;
                    break;
                }
            }
            for (int i = 0; i <= Steps; i++)
            {
                float u = (float)i / Steps;
                Vector2 inner, outer;
                switch (s.kind)
                {
                    case StrokeKind.Slash when cut is Cut.Level or Cut.Rise:
                    {
                        // The tip sits at u = .94, the leading end.
                        float along = u / .94f, swell = Mathf.Max(0, Mathf.Sin(Mathf.PI * along)), cos = Mathf.Cos(Mathf.PI * along);
                        outer = new Vector2(a - f * b * cos, Mathf.Lerp(tuck, end, cut == Cut.Rise ? along * along : along)
                            - dip * Mathf.Sin(Mathf.PI * along));
                        inner = outer + new Vector2(f * width * .55f * cos, width * (.35f + .65f * swell));
                        break;
                    }
                    case StrokeKind.Slash when cut == Cut.Short:
                    {
                        float along = u / .94f * Mathf.PI / 2, sin = Mathf.Sin(along), cos = Mathf.Cos(along);
                        outer = new Vector2(a + f * b * sin, end + dip * cos);
                        inner = new Vector2(a + f * (b - Mathf.Min(width, b * .85f)) * sin, end + (dip - width) * cos);
                        break;
                    }
                    case StrokeKind.Slash:
                    {
                        Vector2 spoke = Spoke(end + turn * (10 * Mathf.Deg2Rad - span * (1 - u)));
                        outer = center + spoke * reach;
                        inner = center + spoke * (reach - width);
                        break;
                    }
                    case StrokeKind.Kick:
                    {
                        Vector2 spoke = Spoke(end + turn * (.2f - span * (1 - u)));
                        float extend = reach * Mathf.Lerp(tuck, 1, Mathf.SmoothStep(0, 1, u * 1.25f));
                        outer = center + spoke * extend;
                        inner = center + spoke * (extend * .36f);
                        break;
                    }
                    case StrokeKind.Low:
                        // Starts high behind, dips to the deck, then lifts into the blade.
                        outer = new Vector2(a - f * b * Mathf.Cos(Mathf.PI * u),
                            Mathf.Lerp(end + .4f, end, u) - dip * Mathf.Sin(Mathf.PI * u));
                        inner = outer + Vector2.up * width;
                        break;
                    case StrokeKind.Spin:
                    {
                        // Seen in perspective: starts and ends at the blade side, behind first.
                        float angle = 2 * Mathf.PI * (u + .05f);
                        if (f < 0) angle = Mathf.PI - angle;
                        float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle), tall = reach * .32f;
                        float thick = tall * Mathf.Lerp(.34f, .84f, .5f - .5f * sin);
                        outer = center + new Vector2(cos * reach, sin * tall);
                        inner = center + new Vector2(cos * (reach - width), sin * (tall - thick));
                        break;
                    }
                    case StrokeKind.Thrust:
                    {
                        Vector2 spine = apex + heading * Mathf.Lerp(a, b, u);
                        outer = spine + side * width;
                        inner = spine - side * width;
                        break;
                    }
                    default:
                    {
                        Vector2 spine = apex + heading * (b * u);
                        Vector2 half = side * Mathf.Lerp(.05f, reach, Mathf.Pow(u, .9f));
                        outer = spine + half;
                        inner = spine - half;
                        break;
                    }
                }
                inner.y = Mathf.Max(inner.y, Deck);
                outer.y = Mathf.Max(outer.y, Deck);
                edges[2*i] = inner;
                edges[2*i+1] = outer;
            }
            return heading;
        }

        /// <summary>Is (u, v) of the ribbon inside the paint? Mirrors Stroke.hlsl without its ragged edge.</summary>
        static bool Painted(StrokeKind kind, float u, float v)
        {
            float across = v * 2 - 1;
            if (kind == StrokeKind.Thrust)
            {
                float q = u < .7f ? Mathf.Pow(u / .7f, .7f) : Mathf.Clamp01((1 - u) / .3f);
                return Mathf.Abs(across) < .92f * q;
            }
            if (kind == StrokeKind.Palm || kind == StrokeKind.Burst)
            {
                // Three crescent fronts, and rays between them near the axis.
                float bent = u + .3f * across * across, side = Mathf.Abs(across);
                for (int k = 0; k < 3; k++)
                {
                    float nose = .44f + .27f * k, thick = (.1f + .035f * k) * Mathf.Sqrt(Mathf.Max(0, 1 - side * side / .92f));
                    if (bent < nose && bent > nose - thick) return true;
                }
                return side < .3f * (1 - u) + .04f && u < .9f;
            }
            float p;
            if (kind == StrokeKind.Spin) p = Mathf.SmoothStep(0, 1, u / .34f) * (1 - Mathf.SmoothStep(0, 1, (u - .93f) / .07f));
            else
            {
                float lean = kind == StrokeKind.Kick ? 1.3f : kind == StrokeKind.Low ? 1.55f : 1.5f;
                float wave = Mathf.Max(0, Mathf.Sin(Mathf.PI * Mathf.Pow(u, lean)));
                p = Mathf.Pow(wave, kind == StrokeKind.Low ? .55f : .65f);
            }
            float depth = (.97f - v) / Mathf.Max(.001f, .94f * p);
            return p > .02f && depth >= 0 && depth <= 1;
        }

        /// <summary>Start a stroke. It becomes the live one, and with <see cref="strokes"/> at 1 it replaces it.</summary>
        public void Strike(in StrokeSpec world) => StartStroke(world, null);

        static void Colour(MaterialPropertyBlock block, WeaponLook look)
        {
            block.SetVector("_WeaponBody", look == null ? Color.clear : MeshKit.L(look.col));
            if (look == null) return;
            block.SetVector("_WeaponHot", MeshKit.L(look.hot));
            block.SetVector("_WeaponDeep", MeshKit.L(look.deep));
        }

        internal void BeginSweep(in StrokeSpec spec, WeaponLook look, SpriteClip clip, int strike, float exposure, float scale, bool off)
        {
            StartStroke(spec, look);
            live.sweep.Begin(clip, strike, off, spec.body);
            live.sweep.Trace(clip, exposure, spec.body, spec.facing, scale, Size, live);
            if (live.kind == StrokeKind.Low) Skim(live.core.transform.position / Size, spec.facing);
        }

        internal void Trace(SpriteClip clip, float exposure, Vector2 feet, float facing, float scale, bool both)
        {
            for (int i = 1; i <= (both ? 2 : 1); i++)
            {
                var stroke = painted[(nextStroke + painted.Length - i) % painted.Length];
                stroke.sweep.Trace(clip, exposure, feet, facing, scale, Size, stroke);
                // A held dive can outlast the ordinary fade. Keep paint at the point until it comes away.
                stroke.age = Mathf.Min(stroke.age, Holds[(int)stroke.kind]);
                stroke.Paint();
            }
        }

        void StartStroke(in StrokeSpec world, WeaponLook look)
        {
            Ensure();
            StrokeSpec spec = world;
            spec.body /= Size;
            spec.hilt /= Size;
            spec.tip /= Size;
            spec.contact /= Size;
            spec.pivot /= Size;
            spec.windup /= Size;
            live = painted[nextStroke];
            nextStroke = (nextStroke + 1) % painted.Length;
            live.kind = spec.kind;
            live.palette = spec.palette;
            live.look = look;
            Colour(live.block, look);
            live.heading = look == null ? Shape(spec, live.path) :
                (Pinned ? spec.tip - spec.hilt : spec.contact - spec.windup).normalized;
            Vector2 anchor = Pinned ? spec.tip : spec.body;
            if (look == null)
                for (int i = 0; i < live.path.Length; i++) live.path[i] -= (Vector3)anchor;
            bool spin = live.Split;
            Build(live.ribbon, spin ? frontHalf : triangles);
            if (spin) Build(live.rear, backHalf);
            live.life = Lives[(int)live.kind];
            live.block.SetFloat("_Shape", (int)live.kind);
            live.block.SetFloat("_Palette", (int)live.palette);
            live.block.SetFloat("_Hold", Holds[(int)live.kind]);
            live.block.SetFloat("_Life", live.life);
            live.age = live.flow = 0;
            Follow(anchor * Size, 0);
            live.Paint();
            if (look == null && live.kind == StrokeKind.Low) Skim(anchor, spec.facing);
            if (Pinned) Wisps(spec.tip);
        }

        /// <summary>Paint the whole of the live stroke at once, for a blow whose hitstop holds it on screen.</summary>
        public void Complete()
        {
            if (!StrokeVisible || live.age >= Wipe) return;
            live.age = Wipe;
            live.Paint();
        }

        void Build(Mesh mesh, int[] faces)
        {
            mesh.Clear();
            mesh.vertices = live.path;
            mesh.uv = uv;
            mesh.triangles = faces;
        }

        // Dust and sparks trail the low arc as it wipes in.
        void Skim(Vector2 anchor, float facing)
        {
            for (int i = 0; i < 12; i++)
            {
                float u = .12f + .84f * i / 11;
                Vector2 low = (Vector2)live.path[2 * Mathf.RoundToInt(u * Steps) + 1] + anchor;
                Vector2 feet = new(low.x, 0);
                if (i % 2 == 0) Cloud(feet, facing, .5f, -u * Wipe);
                Vector2 velocity = new(-facing * Rand(.6f, 3), Rand(.6f, 2.8f));
                Spawn(Mote.Spark, low, velocity, Rand(.14f, .3f), Rand(.012f, .02f), 11, 2, Hot, -u * Wipe);
            }
        }

        // Ink that hangs on the thrust line after the spear has gone.
        void Wisps(Vector2 tip)
        {
            Vector2 side = Vector2.Perpendicular(live.heading);
            for (int i = 0; i < 9; i++)
            {
                Vector2 at = tip - live.heading * Rand(.2f, 1.7f) + side * Rand(-.22f, .22f);
                Spawn(Mote.Splat, at, live.heading * Rand(.2f, 1) + Vector2.up * Rand(-.1f, .5f),
                    Rand(.26f, .44f), Rand(.018f, .034f), -.6f, 3, new Color(.004f, .002f, .006f, .9f), -.08f);
            }
        }

        /// <summary>Carry the live stroke: anchor is the blade tip when Pinned, else the body.</summary>
        public void Follow(Vector2 anchor, float degrees)
        {
            Ensure();
            live.Place(anchor, Quaternion.Euler(0, 0, degrees));
        }

        /// <summary>Does any painted part of the live stroke overlap the collider? at is the overlap nearest to near.</summary>
        public bool Touches(Collider2D other, Vector2 near, bool whole, out Vector2 at)
        {
            Ensure();
            at = default;
            if (!StrokeVisible) return false;
            float drawn = whole ? 1 : live.age / Wipe, best = float.MaxValue;
            for (int i = 0; i <= Steps && i <= drawn * Steps; i++)
            {
                Vector2 a = live.core.transform.TransformPoint(live.path[2*i]), b = live.core.transform.TransformPoint(live.path[2*i+1]);
                float u = (float)i / Steps;
                for (int j = 0; j < 12; j++)
                {
                    float v = .03f + .94f * j / 11;
                    if (!Painted(live.kind, u, v)) continue;
                    Vector2 p = Vector2.Lerp(a, b, v);
                    float distance = (p - near).sqrMagnitude;
                    if (distance >= best || !other.OverlapPoint(p)) continue;
                    best = distance;
                    at = p;
                }
            }
            return best < float.MaxValue;
        }

        Color Hot => live.look == null ? Tint(live.palette) : MeshKit.L(live.look.hot) * 2f;

        static Color Tint(StrokePalette p) => p switch {
            StrokePalette.Cyan => new Color(.5f, 2.2f, 3.2f),
            StrokePalette.Crimson => new Color(3.2f, 1.05f, .12f),
            _ => new Color(2.6f, .1f, .2f)
        };

        /// <summary>Contact: 60 ms freeze, white flash on target, cross flare, sparks, camera punch.</summary>
        public void Hit(Vector2 position)
        {
            Ensure();
            Vector2 landed = position;
            contact = position /= Size;
            impactAge = 0;
            hitFrame = Time.frameCount;
            FreezeRemaining = .060f;
            Punch(live.heading * .14f);
            Color hot = Hot, dark = new(.004f, .003f, .008f, 1);
            for (int i = 0; i < 18; i++)
            {
                Vector2 spray = (Spoke(Rand(0, 6.283f)) + live.heading * .8f).normalized;
                Spawn(Mote.Spark, position, spray * Rand(3.5f, 11), Rand(.14f, .34f), Rand(.014f, .026f), 9, 6, hot, burst: true);
            }
            for (int i = 0; i < 16; i++)
            {
                Vector2 spray = (Spoke(Rand(0, 6.283f)) + live.heading * .9f).normalized;
                Spawn(Mote.Splat, position, spray * Rand(1.5f, 7), Rand(.2f, .4f), Rand(.022f, .055f), 8, 5, dark, burst: true);
            }
            if (Pinned)
            {
                pierceAge = 0;
                var turn = Quaternion.FromToRotation(Vector3.right, live.heading);
                pierceRim.transform.SetPositionAndRotation(landed, turn);
                pierceCore.transform.SetPositionAndRotation(landed, turn);
                pierce.SetFloat("_Palette", (int)live.palette);
                Colour(pierce, live.look);
                Pierce();
            }
            Flash();
        }

        /// <summary>Metal-on-metal block. perfect is a parry: bigger flare plus a 60 ms freeze. Else it freezes for stop.</summary>
        public void Guard(Vector2 position, float facing, bool perfect, float stop = 0)
        {
            Ensure();
            guardAt = position /= Size;
            guardSide = facing;
            guardAge = 0;
            parried = perfect;
            float aim = Angle(new Vector2(facing, .35f));
            Color metal = perfect ? new Color(3.4f, 2.1f, .35f) : new Color(2.8f, 2.3f, 1.4f);
            for (int i = 0; i < (perfect ? 24 : 13); i++)
                Spawn(Mote.Spark, position, Spoke(aim + Rand(-1.25f, 1.25f)) * Rand(3, perfect ? 10 : 7.5f),
                    Rand(.16f, .34f), Rand(.01f, .018f), 15, 4, metal, burst: true);
            if (!perfect)
            {
                FreezeRemaining = Mathf.Max(FreezeRemaining, stop);
                return;
            }
            FreezeRemaining = .060f;
            Punch(new Vector2(-facing * .08f, 0));
        }

        /// <summary>Deck dust. strength 0 to 1. Call per exposure for rolls and slides, once for landings.</summary>
        public void Dust(Vector2 feet, float facing, float strength)
        {
            Ensure();
            strength = Mathf.Clamp01(strength);
            feet /= Size;
            int count = 1 + Mathf.RoundToInt(3 * strength);
            for (int i = 0; i < count; i++) Cloud(feet, facing, strength, 0);
            for (int i = 0; i < 3; i++)
                Spawn(Mote.Streak, feet + new Vector2(Rand(-.4f, .2f), Rand(.03f, .16f)),
                    new Vector2(-facing * Rand(1.5f, 3.5f) * (.5f + strength), 0), Rand(.18f, .3f), Rand(.008f, .014f),
                    0, 7, new Color(.62f, .42f, .25f, .7f));
            for (int i = 0; i < 2 + Mathf.RoundToInt(3 * strength); i++)
                Spawn(Mote.Speck, feet + new Vector2(Rand(-.3f, .3f), .05f),
                    new Vector2(-facing * Rand(.3f, 2), Rand(.7f, 2)), Rand(.18f, .3f), Rand(.01f, .018f),
                    12, 1, new Color(.2f, .11f, .06f, .85f));
        }

        void Cloud(Vector2 feet, float facing, float strength, float delay)
        {
            Vector2 at = feet + new Vector2(Rand(-.3f, .3f) - facing * .14f, Rand(.05f, .11f));
            Vector2 velocity = new(-facing * Rand(.4f, 1.8f) * (.6f + strength), Rand(.02f, .25f));
            // The red channel also seeds the ragged edge.
            Color beige = new(Rand(.54f, .62f), .37f, .21f, Rand(.5f, .68f));
            Spawn(Mote.Dust, at, velocity, Rand(.24f, .34f), Rand(.18f, .3f) * (.7f + .5f * strength), 0, 4, beige, delay);
        }

        /// <summary>Rising ink and crimson-gold aura while on. Call every tick with the feet position.</summary>
        public void Charge(Vector2 feet, bool on)
        {
            Ensure();
            aura = feet / Size;
            held = on ? .1f : 0;
        }

        void Spawn(Mote type, Vector2 at, Vector2 velocity, float time, float size, float gravity, float drag,
            Color color, float delay = 0, bool burst = false)
        {
            motes[nextMote] = new Particle { type = type, at = at, velocity = velocity, life = time, size = size,
                gravity = gravity, drag = drag, color = color, age = delay, burst = burst };
            nextMote = (nextMote + 1) % MoteCount;
        }

        void Punch(Vector2 push)
        {
            punch = push;
            punchAge = 0;
        }

        /// <summary>Advance everything by unscaled seconds. The controller calls it once per frame.</summary>
        public void Advance(float dt) => Advance(dt, dt);

        /// <summary>
        /// Advance the strokes and what they shed by <paramref name="dt"/>, and the impacts by <paramref name="real"/>, so a game that
        /// stops its own clock on a hit holds the stroke while the impact plays.
        /// </summary>
        public void Advance(float dt, float real)
        {
            Ensure();
            FreezeRemaining = Mathf.Max(0, FreezeRemaining - real);
            clock += dt;
            if (dt > 0)
                foreach (var s in painted)
                    if (s.Visible)
                    {
                        s.age += dt;
                        if (s.look != null) s.flow += dt;
                        s.Paint();
                    }
            if (pierceAge < PierceLife)
            {
                pierceAge += real;
                Pierce();
            }
            if (punchAge < PunchLife)
            {
                punchAge += real;
                float swing = punchAge < PunchLife ? Mathf.Cos(punchAge * 52) * Mathf.Exp(-punchAge * 23) : 0;
                if (view) view.transform.position = cameraHome + (Vector3)punch * swing;
            }
            if (Time.frameCount - hitFrame <= FlashFrames) Flash();
            Particles(dt, real);
            Flares(real);
            Aura(dt);
            inkFx.Upload();
            puffs.Upload();
            glowFx.Upload();
            auraInk.Upload();
            auraGlow.Upload();
        }

        void Pierce()
        {
            pierceRim.enabled = pierceCore.enabled = pierceAge < PierceLife;
            pierce.SetFloat(AgeId, Wipe + pierceAge); // The ring lands complete.
            pierceRim.SetPropertyBlock(pierce);
            pierceCore.SetPropertyBlock(pierce);
            float size = Size * (.3f + .52f * (1 - Mathf.Exp(-16 * pierceAge)));
            pierceRim.transform.localScale = pierceCore.transform.localScale = new Vector3(size, size, 1);
        }

        /// <summary>Whose sprite the hit flash whitens. null when the target flashes itself.</summary>
        public void Aim(SpriteRenderer sprite)
        {
            Ensure();
            Unflash();
            target = sprite;
        }

        void Flash()
        {
            if (!target) return;
            flash.SetFloat("_Flash", Time.frameCount - hitFrame < FlashFrames ? 1 : 0);
            target.SetPropertyBlock(flash);
        }

        void Particles(float world, float real)
        {
            for (int i = 0; i < MoteCount; i++)
            {
                ref Particle m = ref motes[i];
                if (m.type == Mote.None) continue;
                float dt = m.burst ? real : world;
                m.age += dt;
                if (m.age >= m.life) { m.type = Mote.None; continue; }
                if (m.age < 0) continue;
                m.velocity *= Mathf.Exp(-m.drag * dt);
                m.velocity.y -= m.gravity * dt;
                m.at += m.velocity * dt;
                m.at.y = Mathf.Max(m.at.y, Deck * .5f);
                float t = m.age / m.life, left = 1 - t;
                Color c = m.color;
                if (m.type == Mote.Dust)
                {
                    float r = m.size * (1 + .9f * t), high = r * .4f;
                    c.a *= left;
                    Vector2 p = m.at;
                    puffs.Quad(p + new Vector2(-r, -high), p + new Vector2(-r, high),
                        p + new Vector2(r, high), p + new Vector2(r, -high), c);
                    continue;
                }
                float speed = m.velocity.magnitude;
                Vector2 along = speed > .01f ? m.velocity / speed : Vector2.right;
                if (m.type == Mote.Streak)
                {
                    c.a *= left;
                    inkFx.Shard(m.at, along, .06f + speed * .09f, m.size, c);
                    continue;
                }
                float length = m.size * 1.5f + speed * (m.type == Mote.Spark ? .032f : .016f);
                if (m.type == Mote.Spark)
                {
                    // An ink rim keeps sparks readable on the pale sky.
                    inkFx.Shard(m.at, along, length * 1.12f, m.size * 1.7f * left, new Color(.004f, .002f, .006f, left * .8f));
                    glowFx.Shard(m.at, along, length, m.size * left, c * left);
                }
                else inkFx.Shard(m.at, along, length * left, m.size * left, c);
            }
        }

        // Thin rays: painted tips keep their colour on the pale sky, a hot light fills the middle.
        // The long ray leans forward along the blow and the short one sits off square.
        void Flare(Vector2 at, Vector2 axis, float length, float width, Color tips, Color light)
        {
            Vector2 side = Spoke(Angle(axis) + 1.35f), lead = at + axis * (length * .22f);
            inkFx.Shard(lead, axis, length, width, tips);
            inkFx.Shard(at, side, length * .42f, width * .7f, tips);
            glowFx.Shard(lead, axis, length * .66f, width * .75f, light);
            glowFx.Shard(at, side, length * .26f, width * .55f, light);
        }

        static Color Edge(StrokePalette p, float alpha) => p switch {
            StrokePalette.Cyan => new Color(.01f, .42f, 1.1f, alpha),
            StrokePalette.Crimson => new Color(1.5f, .16f, .01f, alpha),
            _ => new Color(.9f, .004f, .05f, alpha)
        };

        void Flares(float dt)
        {
            const float HitLife = .09f, GuardLife = .12f;
            if (impactAge < HitLife)
            {
                float left = 1 - impactAge / HitLife;
                Flare(contact, live.heading, .8f * (.3f + .7f * left), .045f * left, Edge(live.palette, 1),
                    Color.Lerp(Hot, new Color(3, 3, 3), .7f));
                impactAge += dt;
            }
            if (guardAge < GuardLife)
            {
                float left = 1 - guardAge / GuardLife;
                Vector2 slant = new Vector2(guardSide, 1).normalized;
                Color tips = parried ? new Color(1.6f, .6f, .01f, 1) : new Color(.3f, .24f, .17f, 1);
                Color light = parried ? new Color(4, 2.6f, .5f) : new Color(2.6f, 2.3f, 1.7f);
                Flare(guardAt, slant, (parried ? .75f : .42f) * (.5f + .5f * left), (parried ? .055f : .032f) * left, tips, light);
                if (parried) Flare(guardAt, Vector2.right, .95f * (1.2f - .4f * left), .025f * left, tips, light);
                guardAge += dt;
            }
        }

        // A tapering, wavering tongue of paint from the foot of it upward.
        void Tongue(Batch batch, Vector2 foot, float height, float width, float phase, Color color)
        {
            Vector2 last = foot;
            float thick = 0;
            for (int i = 1; i <= 6; i++)
            {
                float s = i / 6f;
                Vector2 next = foot + new Vector2(.11f * s * Mathf.Sin(s * 7 - clock * 13 + phase), height * s);
                float wide = width * Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Min(s, .999f), .6f));
                batch.Quad(last - Vector2.right * thick, next - Vector2.right * wide,
                    next + Vector2.right * wide, last + Vector2.right * thick, color);
                last = next;
                thick = wide;
            }
        }

        void Aura(float dt)
        {
            float lit = Mathf.Min(dt, held);
            held -= lit;
            charge = Mathf.MoveTowards(charge, 1, lit / .15f);
            charge = Mathf.MoveTowards(charge, 0, (dt - lit) / .18f);
            if (charge <= 0) return;
            for (int i = 0; i < Strands; i++)
            {
                float t = Mathf.Repeat(clock * (1.25f + .6f * Hash(i)) + i * .618f, 1), spread = (i + .5f) / Strands - .5f;
                Vector2 foot = aura + new Vector2(spread * 2.1f * (1 - .3f * t), .03f + 1.5f * t);
                float height = (.8f + .8f * Hash(i + 7)) * (1 - .45f * t), width = .15f * charge * (1 - t * .8f);
                Tongue(auraInk, foot, height, width, i * 2.1f, new Color(.004f, .002f, .006f, .92f * charge));
                Color flame = i % 3 == 0 ? new Color(1.9f, .7f, .05f) : new Color(1.35f, .015f, .03f);
                Tongue(auraGlow, foot, height * .8f, width * .42f, i * 2.1f, flame * (charge * (1 - t * .7f)));
            }
            for (int i = 0; i < Embers; i++)
            {
                float t = Mathf.Repeat(clock * (.8f + .9f * Hash(i + 31)) + Hash(i + 3), 1);
                Vector2 at = aura + new Vector2((Hash(i + 11) - .5f) * 1.7f * (1 - .4f * t) + .08f * Mathf.Sin(clock * 9 + i),
                    .05f + 2.7f * t);
                float size = .028f * charge * (1 - t);
                Color ember = i % 2 == 0 ? new Color(3.2f, 1.3f, .1f) : new Color(2.6f, .08f, .08f);
                inkFx.Shard(at, Vector2.up, size * 3.8f, size * 1.7f, new Color(.004f, .002f, .006f, charge * (1 - t)));
                glowFx.Shard(at, Vector2.up, size * 3.2f, size, ember * charge);
            }
        }
    }
}
