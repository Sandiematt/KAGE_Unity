using System.Collections.Generic;
using UnityEngine;

namespace Kage.CombatLab
{
    // Only the effects use geometry. Both fighters are SpriteRenderers.
    public sealed class InkImpact : MonoBehaviour
    {
        public Material ink, radiance;
        public Texture2D crescent, bristles;
        public Camera view;
        public SpriteRenderer target;
        public float FreezeRemaining { get; private set; }
        public bool StrokeVisible => age < life;
        /// <summary>The current stroke is pinned to the blade tip instead of the body.</summary>
        public bool Pinned => shape == Thrust;

        const int Slash = 0, Thrust = 1, Ring = 2, Kick = 3, Flat = 5;
        // Seconds each stroke stays on screen, and how long before it starts to erode.
        static readonly float[] Lives = { .255f, .33f, .255f, .3f };
        static readonly float[] Holds = { .053f, .15f, .053f, .085f };
        const float Wipe = .05f, PierceLife = .3f;
        // Blade tip along the thrust streak, matched in Stroke.hlsl.
        const float TipAt = .375f;

        MaterialPropertyBlock stroke;
        MaterialPropertyBlock flash;
        MaterialPropertyBlock pierce;
        readonly List<Vector3> vertices = new(256);
        readonly List<Color> colors = new(256);
        readonly List<int> indices = new(384);
        MeshRenderer rim, core, spray, sparks, pierceRim, pierceCore;
        Mesh ribbon, drops, fire, ring;
        Vector3 cameraHome, contact;
        Vector2 normal;
        float age = 1, life = .255f, impactAge = 1, pierceAge = 1;
        int shape;
        int hitFrame = -10;
        bool heavy;

        MeshRenderer Layer(string label, Mesh mesh, Material material, int order)
        {
            var go = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var layer = go.GetComponent<MeshRenderer>();
            layer.sharedMaterial = material;
            layer.sortingOrder = order;
            layer.enabled = false;
            return layer;
        }

        void Awake()
        {
            stroke = new MaterialPropertyBlock();
            flash = new MaterialPropertyBlock();
            pierce = new MaterialPropertyBlock();
            cameraHome = view.transform.position;
            ribbon = new Mesh { name = "Blade path" };
            drops = new Mesh { name = "Ink droplets" };
            fire = new Mesh { name = "Impact streaks" };
            rim = Layer("Ink edge", ribbon, ink, 10);
            core = Layer("Bloom core", ribbon, radiance, 11);
            spray = Layer("Splatter", drops, ink, 12);
            sparks = Layer("Cross flare", fire, radiance, 13);
            var burst = new MaterialPropertyBlock();
            burst.SetFloat("_Shape", Flat);
            spray.SetPropertyBlock(burst);
            sparks.SetPropertyBlock(burst);
            ring = PierceRing();
            pierceRim = Layer("Pierce ink", ring, ink, 14);
            pierceCore = Layer("Pierce core", ring, radiance, 15);
            foreach (var block in new[] { stroke, pierce })
            {
                block.SetTexture("_Crescent", crescent);
                block.SetTexture("_Bristles", bristles);
            }
            pierce.SetFloat("_Shape", Ring);
            pierce.SetFloat("_Heavy", 1);
            pierce.SetFloat("_Hold", .2f);
            pierce.SetFloat("_Life", Wipe + PierceLife);
        }

        void OnDestroy()
        {
            Destroy(ribbon);
            Destroy(drops);
            Destroy(fire);
            Destroy(ring);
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
                if (i < Steps) Quad(faces, i);
            }
            return new Mesh { name = "Pierce ring", vertices = points, uv = coords, triangles = faces };
        }

        static void Quad(int[] faces, int i)
        {
            int a = i * 2, b = i * 6;
            faces[b] = a;
            faces[b+1] = faces[b+4] = a+1;
            faces[b+2] = faces[b+3] = a+2;
            faces[b+5] = a+3;
        }

        const int Steps = 72;
        readonly Vector3[] path = new Vector3[(Steps + 1) * 2];
        readonly Vector2[] uv = new Vector2[(Steps + 1) * 2];
        readonly int[] triangles = new int[Steps * 6];

        /// <summary>Start a stroke. The mesh is built around its anchor so Follow can carry it.</summary>
        public void Strike(string type, bool strong, Vector2 body, Vector2 hilt, Vector2 tip, Vector2 point,
            Vector2 pivot, Vector2 windup, float facing, float sweep)
        {
            shape = type switch { "slash" => Slash, "thrust" => Thrust, "kick" => Kick, _ => Ring };
            heavy = strong && shape != Kick;
            life = Lives[shape];
            Vector2 anchor = shape == Thrust ? tip : body;
            Vector2 blade = tip - hilt;
            float length = blade.magnitude;
            Vector2 axis = blade.normalized;
            Vector2 up = Vector2.Perpendicular(axis) * facing;
            // A kick unwinds from the chambered knee to the foot around the hip.
            Vector2 leg = point - pivot, knee = windup - pivot;
            float reach = leg.magnitude;
            float turn = Mathf.Sign(knee.x * leg.y - knee.y * leg.x);
            float tuck = Mathf.Clamp(knee.magnitude / reach, .38f, .6f);
            float head = Mathf.Atan2(leg.y, leg.x) + turn * .2f;
            normal = shape == Ring ? Vector2.right * facing : shape == Kick ? leg.normalized : axis;
            for (int i = 0; i <= Steps; i++)
            {
                float u = (float)i / Steps;
                // 2.5 radians at blade radius gives a centerline length of 2.5 blades.
                float angle = shape == Ring ? 2 * Mathf.PI * u : (u - .5f) * (strong ? 2.5f : -2.5f);
                Vector2 radial = axis * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                float swing = head - turn * (1 - u) * sweep * Mathf.Deg2Rad;
                Vector2 spoke = new(Mathf.Cos(swing), Mathf.Sin(swing));
                float extend = Mathf.Lerp(tuck, 1, Mathf.SmoothStep(0, 1, u * 1.15f));
                for (int j = 0; j < 2; j++)
                {
                    float across = j - .5f;
                    int k = 2 * i + j;
                    uv[k] = new Vector2(u, j);
                    Vector2 at = shape switch {
                        Thrust => tip + length * (axis * (1.45f * (u - TipAt)) + up * (.46f * across)),
                        Ring => point + radial * length * (.49f + across * .24f),
                        Kick => pivot + spoke * (reach * extend + across * .74f),
                        _ => hilt + radial * length * (1 + across * (strong ? .55f : .41f))
                    };
                    if (shape == Kick) at.y = Mathf.Max(at.y, .04f);
                    path[k] = at - anchor;
                }
                if (i < Steps) Quad(triangles, i);
            }
            ribbon.vertices = path;
            ribbon.uv = uv;
            ribbon.triangles = triangles;
            ribbon.RecalculateBounds();
            stroke.SetFloat("_Shape", shape);
            stroke.SetFloat("_Heavy", heavy ? 1 : 0);
            stroke.SetFloat("_Hold", Holds[shape]);
            stroke.SetFloat("_Life", life);
            age = 0;
            Follow(anchor, 0);
            Paint();
        }

        /// <summary>Carry the live stroke with its anchor, turned in degrees from the strike pose.</summary>
        public void Follow(Vector2 anchor, float degrees)
        {
            var turn = Quaternion.Euler(0, 0, degrees);
            rim.transform.SetPositionAndRotation(anchor, turn);
            core.transform.SetPositionAndRotation(anchor, turn);
        }

        /// <summary>
        /// Test the painted part of the live stroke against a collider. Returns the overlap nearest to a point.
        /// </summary>
        public bool Touches(Collider2D other, Vector2 near, bool whole, out Vector2 at)
        {
            at = default;
            if (!StrokeVisible) return false;
            float drawn = whole ? 1 : age / Wipe, best = float.MaxValue;
            for (int i = 0; i <= Steps && i <= drawn * Steps; i++)
            {
                Vector2 a = core.transform.TransformPoint(path[2*i]), b = core.transform.TransformPoint(path[2*i+1]);
                float half = .5f * Thickness((float)i / Steps);
                for (int j = -1; j <= 1; j++)
                {
                    Vector2 p = Vector2.Lerp(a, b, .5f + j * half);
                    float distance = (p - near).sqrMagnitude;
                    if (distance >= best || !other.OverlapPoint(p)) continue;
                    best = distance;
                    at = p;
                }
            }
            return best < float.MaxValue;
        }

        // Painted fraction of the ribbon's width, following the masks in Stroke.hlsl.
        float Thickness(float u) => .9f * shape switch {
            Thrust => u < TipAt ? u / TipAt : (1 - u) / (1 - TipAt),
            Ring => 1,
            Kick => Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(u, 1.7f)), .65f),
            _ => Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Min(u, .9999f)), .65f)
        };

        public void Hit(Vector2 position)
        {
            contact = position;
            impactAge = 0;
            hitFrame = Time.frameCount;
            FreezeRemaining = .060f;
            if (shape == Thrust)
            {
                pierceAge = 0;
                var turn = Quaternion.FromToRotation(Vector3.right, normal);
                pierceRim.transform.SetPositionAndRotation(position, turn);
                pierceCore.transform.SetPositionAndRotation(position, turn);
                Pierce();
            }
            Impact();
        }

        public void Advance(float dt)
        {
            FreezeRemaining = Mathf.Max(0, FreezeRemaining - dt);
            if (age < life)
            {
                age += dt;
                Paint();
            }
            if (pierceAge < PierceLife)
            {
                pierceAge += dt;
                Pierce();
            }
            if (impactAge < .4f || Time.frameCount - hitFrame <= 3)
            {
                impactAge += dt;
                Impact();
            }
        }

        void Paint()
        {
            rim.enabled = core.enabled = StrokeVisible;
            stroke.SetFloat("_Age", age);
            rim.SetPropertyBlock(stroke);
            core.SetPropertyBlock(stroke);
        }

        void Pierce()
        {
            pierceRim.enabled = pierceCore.enabled = pierceAge < PierceLife;
            pierce.SetFloat("_Age", Wipe + pierceAge); // The ring lands complete.
            pierceRim.SetPropertyBlock(pierce);
            pierceCore.SetPropertyBlock(pierce);
            float size = .3f + .52f * (1 - Mathf.Exp(-16 * pierceAge));
            pierceRim.transform.localScale = pierceCore.transform.localScale = new Vector3(size, size, 1);
        }

        void Impact()
        {
            flash.SetFloat("_Flash", Time.frameCount - hitFrame < 3 ? 1 : 0);
            target.SetPropertyBlock(flash);
            float t = Mathf.Clamp01(impactAge / .4f);
            float kick = Mathf.Cos(impactAge * 52) * Mathf.Exp(-impactAge * 23);
            view.transform.position = cameraHome + (Vector3)normal * (t >= 1 ? 0 : kick * .14f);
            sparks.enabled = spray.enabled = t < 1;
            if (t >= 1) return;
            for (int layer = 0; layer < 2; layer++)
            {
                bool hot = layer == 1;
                vertices.Clear();
                colors.Clear();
                indices.Clear();
                for (int i = 0; i < 34; i++)
                {
                    float seed = Mathf.Repeat(Mathf.Sin(i * 23.311f + 1 + layer) * 138.136f, 1);
                    float angle = i * 2.4f + layer + seed * .8f;
                    Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    float life = Mathf.Max(0, 1 - t / (.48f + .52f * seed));
                    if (life == 0) continue;
                    Vector2 p = (Vector2)contact + (dir + normal * .55f) *
                        ((.43f + seed * (hot ? 2.1f : 1.42f)) * (1 - Mathf.Exp(-5*t))) + Vector2.down * t*t;
                    Color c = hot ? new Color(4, 1.3f + seed*2, heavy ? .2f : 2.7f) * life
                                  : new Color(.004f, .003f, .008f, 1);
                    Shard(p, dir, life * (hot ? .26f : .111f) * (.31f + seed), life * (hot ? .017f : .041f), c);
                }
                if (hot && impactAge < .115f)
                {
                    float life = 1 - impactAge/.115f;
                    var white = new Color(5,4,3);
                    Shard(contact, normal, life * 1.52f, .057f * life, white);
                    Shard(contact, Vector2.Perpendicular(normal), life * .89f, .036f * life, white);
                }
                var mesh = hot ? fire : drops;
                mesh.Clear();
                mesh.SetVertices(vertices);
                mesh.SetColors(colors);
                mesh.SetTriangles(indices, 0);
            }
        }

        void Shard(Vector2 center, Vector2 direction, float length, float width, Color color)
        {
            Vector2 cross = Vector2.Perpendicular(direction) * width;
            int i = vertices.Count;
            vertices.Add(center - direction * length);
            vertices.Add(center + cross);
            vertices.Add(center + direction * length);
            vertices.Add(center - cross);
            for (int j = 0; j < 4; j++) colors.Add(color);
            indices.Add(i); indices.Add(i+1); indices.Add(i+2);
            indices.Add(i); indices.Add(i+2); indices.Add(i+3);
        }
    }
}
