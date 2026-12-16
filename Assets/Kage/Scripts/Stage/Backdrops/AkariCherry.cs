using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Kage.KMath;

namespace Kage
{
    // Shared rest pose. Wind bends the wood and turns each flower about its
    // own centre in the vertex shader, without rebuilding the canopy each frame.
    sealed class AkariCherry
    {
        static Mesh _tree;
        static Material _material;

        public static MeshRenderer Plant(Transform layer, int order)
        {
            if (_tree == null) _tree = new AkariCherry().Grow();
            if (_material == null) _material = new Material(Resources.Load<Shader>("Kage/AkariCherry"));
            var tree = MeshKit.MakeRenderer("AkariCherry", layer, _tree, _material, order);
            tree.transform.localPosition = new Vector3(0,0,3);
            return tree;
        }

        readonly System.Random _random = new(217);
        float R() => (float)_random.NextDouble();
        readonly List<Vector3> _vertices = new();
        readonly List<Vector2> _uv = new();
        readonly List<Vector3> _pivots = new();
        readonly List<Color> _colors = new();
        readonly List<int> _indices = new();
        static readonly Color Shadow = Hex("#43132a"), Wood = Hex("#762941"), Rim = Hex("#ec7989");
        static readonly Color Deep = Hex("#922048"), Rose = Hex("#dc3e71"),
            Pink = Hex("#ff90ae"), Pearl = Hex("#ffe1df");

        Mesh Grow()
        {
            // Centreline knots in metres, with the radius as the fourth component.
            Limb(new(0,.06f,0,.56f), new(.14f,.39f,0,.34f), new(.05f,.84f,-.08f,.265f),
                new(-.15f,1.27f,0,.23f), new(-.04f,1.65f,.06f,.19f), new(.35f,2.04f,.13f,.13f),
                new(.43f,2.38f,.07f,.092f), new(.29f,2.8f,0,.06f), new(.52f,3.33f,0,.01f));
            for (int i=0;i<10;i++)
            {
                float a = i*2.4f, x = Cos(a), z = Sin(a);
                Limb(new(.08f,.63f,0,.165f), new(.09f+x*.32f,.31f,z*.3f,.15f),
                    new(x*.61f,.18f,z*.68f,.08f), new(x*(1.1f+R()*.4f),.1f,z,.012f));
            }

            // Long low western arm, and the higher fork behind it.
            Limb(new(-.12f,1.21f,0,.19f), new(-.48f,1.65f,-.12f,.14f), new(-.98f,1.95f,-.23f,.102f),
                new(-1.76f,2.12f,-.31f,.068f), new(-2.21f,2.39f,-.34f,.039f),
                new(-2.71f,2.37f,-.4f,.024f), new(-3.42f,2.65f,-.39f,.003f));
            Limb(new(-.88f,1.9f,-.2f,.08f), new(-1.24f,2.42f,-.28f,.051f),
                new(-1.36f,2.8f,-.23f,.038f), new(-1.84f,3.12f,-.21f,.007f));
            Limb(new(-.07f,1.53f,.05f,.15f), new(-.35f,2.09f,.25f,.108f),
                new(-.76f,2.48f,.33f,.068f), new(-.87f,2.91f,.39f,.041f), new(-.59f,3.41f,.4f,.009f));
            Limb(new(-1.66f,2.11f,-.3f,.036f),new(-2.24f,2.03f,-.2f,.024f),
                new(-2.79f,2.14f,-.12f,.014f),new(-3.09f,1.96f,-.05f,.002f));

            // A second leader twists across the trunk and opens toward the moon.
            Limb(new(.06f,.65f,-.14f,.155f),new(.27f,1.14f,-.24f,.117f),new(.7f,1.59f,-.25f,.087f),
                new(1.32f,1.91f,-.28f,.06f),new(1.92f,2.02f,-.15f,.046f),
                new(2.46f,2.33f,-.03f,.028f),new(3.16f,2.19f,.02f,.004f));
            Limb(new(.25f,1.97f,.11f,.115f),new(.9f,2.14f,.26f,.095f),
                new(1.37f,2.53f,.36f,.054f),new(1.87f,2.75f,.33f,.038f),new(2.17f,3.12f,.28f,.004f));
            Limb(new(.37f,2.57f,.06f,.064f),new(.99f,2.81f,-.13f,.044f),
                new(1.23f,3.22f,-.23f,.013f));
            Limb(new(1.37f,1.93f,-.27f,.042f),new(1.54f,2.26f,-.46f,.024f),new(1.36f,2.61f,-.56f,.004f));
            Limb(new(-.31f,2.03f,.23f,.065f),new(-.08f,2.55f,-.16f,.045f),new(-.37f,3.06f,-.41f,.012f));

            // Stagger the masses in depth and leave windows of sky between the forks.
            Spray(-3.24f,2.56f,-.4f,.57f);
            Spray(-2.89f,2.16f,-.14f,.34f);
            Spray(-2.42f,2.55f,-.22f,.65f);
            Spray(-2.08f,2.95f,.28f,.63f);
            Spray(-1.67f,2.27f,-.44f,.33f);
            Spray(-1.56f,2.93f,-.38f,.66f);
            Spray(-1.06f,3.29f,.29f,.71f);
            Spray(-.76f,2.68f,.37f,.46f);
            Spray(-.28f,3.46f,.09f,.74f);
            Spray(-.19f,2.98f,-.56f,.58f);
            Spray(.58f,3.39f,.39f,.66f);
            Spray(.89f,2.99f,-.3f,.53f);
            Spray(1.45f,3.18f,.2f,.58f);
            Spray(1.97f,2.92f,.34f,.54f);
            Spray(1.47f,2.53f,-.57f,.45f);
            Spray(2.24f,2.35f,-.04f,.51f);
            Spray(2.92f,2.17f,.05f,.43f);
            Spray(.9f,2.29f,.23f,.28f);
            Spray(-.5f,1.81f,-.21f,.18f);
            Spray(1.99f,2.05f,-.25f,.2f);

            // Smaller secondary forks interrupt the outline of the main crown.
            Sprig(new(-3.17f,2.56f,-.39f),-3.76f,2.09f,-.53f);
            Sprig(new(-2.71f,2.37f,-.4f),-2.29f,1.88f,-.55f);
            Sprig(new(-1.76f,2.12f,-.31f),-1.26f,2.26f,-.54f);
            Sprig(new(-1.36f,2.8f,-.23f),-.84f,2.34f,-.72f);
            Sprig(new(-.35f,2.09f,.25f),-.49f,1.81f,-.22f);
            Sprig(new(.29f,2.8f,0),.06f,2.31f,-.68f);
            Sprig(new(1.37f,2.53f,.36f),1.07f,2.04f,-.65f);
            Sprig(new(1.92f,2.02f,-.15f),2.47f,1.78f,-.33f);
            Sprig(new(2.46f,2.33f,-.03f),3.49f,1.94f,-.29f);

            var mesh = new Mesh { name = "Moonlit cherry" };
            if (_vertices.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(_vertices);
            mesh.SetColors(_colors);
            mesh.SetUVs(0,_uv);
            mesh.SetUVs(1,_pivots);
            mesh.SetTriangles(_indices,0);
            var bounds = mesh.bounds;
            bounds.Expand(new Vector3(.36f,.22f,0));
            mesh.bounds = bounds;
            return mesh;
        }

        void Vertex(Vector3 v, Vector2 uv, Color color, Vector3 pivot)
        {
            // Foreshorten the upper crown to fit the close duel framing.
            v.y -= Max(0,v.y-2.48f)*.29f;
            pivot.y -= Max(0,pivot.y-2.48f)*.29f;
            _vertices.Add(v);
            _pivots.Add(pivot);
            _uv.Add(uv);
            _colors.Add(MeshKit.L(color));
        }

        void Quad(int a, int b, int c, int d)
        {
            _indices.Add(a); _indices.Add(b); _indices.Add(c);
            _indices.Add(c); _indices.Add(d); _indices.Add(a);
        }

        // Sweep ridged rings along a Catmull-Rom spine. Transport the cross-section
        // along bends so the highlights and grain wind around each branch.
        void Limb(params Vector4[] knots)
        {
            int sides = knots[0].w > .2f ? 48 : knots[0].w > .04f ? 18 : 6;
            int steps = sides == 6 ? 1 : 5;
            Vector3 across = Vector3.back;
            float phase = R()*6;
            for (int i=0;i<knots.Length-1;i++)
            {
                Vector4 a = knots[Max(i-1,0)], b = knots[i], c = knots[i+1], d = knots[Min(i+2,knots.Length-1)];
                Vector4 u = c-a, v = 2*a-5*b+4*c-d, w = 3*(b-c)+d-a;
                for (int j=i==0 ? 0 : 1;j<=steps;j++)
                {
                    float t = j/(float)steps;
                    Vector4 p = b + .5f*t*(u+t*(v+t*w));
                    Vector3 tangent = ((Vector3)(u+t*(2*v+3*t*w))).normalized;
                    Vector3 axis = Vector3.Cross(tangent,across).normalized;
                    across = Vector3.Cross(axis,tangent);
                    int start = _vertices.Count;
                    for (int k=0;k<sides;k++)
                    {
                        float angle = 2*PI*k/sides + .23f*(i+t) + phase;
                        Vector3 n = Cos(angle)*across + Sin(angle)*axis;
                        float ridge = Sin(k*2.67f+phase) + .6f*Sin(k*4.7f+t+i);
                        float light = .5f+.36f*n.x+.34f*n.y+.14f*ridge;
                        Color color = Color.Lerp(Shadow,Wood,light);
                        color = Color.Lerp(color,Rim,Clamp01((light-.78f)*2.9f));
                        Vertex((Vector3)p + n*(p.w*(1+.072f*ridge)),new(2,2),color,p);
                        if (i==0 && j==0) continue;
                        int m = start+k, next = start+(k+1)%sides;
                        Quad(m-sides,next-sides,next,m);
                    }
                }
            }
        }

        void Sprig(Vector3 start, float endX, float endY, float z)
        {
            float y = start.y, dx = endX-start.x, dy = endY-y;
            var fork = new Vector4(start.x+.61f*dx, y+.48f*dy, z+.09f, .012f);
            Limb(new(start.x,y,start.z,.021f), new(start.x+.31f*dx,y+.12f*dy,start.z,.016f),
                fork, new(endX-.06f*dx,endY+.12f,z,.008f),
                new(endX,endY,z,.002f));
            Limb(fork, new(endX+.16f*dx,y+.43f*dy,z,.007f),
                new(endX+.33f*dx,y+.62f*dy,z,.002f));
            Spray(endX,endY,z,.086f);
            Spray(endX+.29f*dx,y+.61f*dy,z,.12f);
        }

        void Spray(float x, float y, float z, float size)
        {
            Vector3 centre = new(x,y,z);
            int count = CeilToInt(9 + 25*size);
            for (int i=0;i<count;i++)
            {
                float angle = i*2.4f, d = Sqrt((i+.5f)/count);
                float lift = Sin(angle)*d;
                Vector3 at = centre + new Vector3(Cos(angle)*d,.56f*lift+.12f*Sin(i*3.71f),.8f*(R()-.5f))*size;
                float radius = (.17f+.25f*R())*size;
                if (d>.65f)
                {
                    var bend = Vector3.Lerp(centre, at, .57f) + Vector3.up*(size*(R()-.6f)*.39f);
                    Limb(new(x,y,z,.014f),new(bend.x,bend.y,bend.z,.008f),new(at.x,at.y,at.z,.002f));
                }
                int flowers = CeilToInt(9+radius*radius*1040);
                for (int j=0;j<flowers;j++)
                {
                    float a = j*2.4f, r = Sqrt(R()), h = Sin(a)*r;
                    Vector3 pos = at + new Vector3(Cos(a)*r,.82f*h,-Sqrt(1-r*r)*.8f*R())*radius;
                    float light = .49f+.38f*lift+.22f*h+.29f*(R()-.5f)+.11f*Cos(angle)-.27f*z;
                    Color col = light < .5f ? Color.Lerp(Deep,Rose,light*2) :
                        light < .82f ? Color.Lerp(Rose,Pink,(light-.5f)/.32f) : Color.Lerp(Pink,Pearl,(light-.82f)*4);
                    float s = Min(.059f,radius*.72f)*(.44f+.85f*R());
                    Vector3 right = new Vector3(Cos(a),Sin(a),0)*s;
                    Vector3 up = new Vector3(-Sin(a),Cos(a),0)*s*(.59f+.41f*R()) + Vector3.forward*(s*(R()-.5f));
                    int k = _vertices.Count;
                    Vertex(pos-right-up,new(-1,-1),col,pos);
                    Vertex(pos+right-up,new(1,-1),col,pos);
                    Vertex(pos+right+up,new(1,1),col,pos);
                    Vertex(pos-right+up,new(-1,1),col,pos);
                    Quad(k,k+1,k+2,k+3);
                }
            }
        }
    }
}
