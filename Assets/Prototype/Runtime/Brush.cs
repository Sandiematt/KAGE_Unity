using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace InkDuel
{
    internal sealed class Brush
    {
        readonly List<Vector3> points = new(65536);
        readonly List<Vector4> coords = new(65536);
        readonly List<Color32> colors = new(65536);
        readonly List<int> indices = new(98304);
        readonly Font font;
        public readonly Mesh Mesh;
        public readonly Material Paint;
        public float Flash;
        public Vector2 Origin;
        public Vector2 Right = Vector2.right, Up = Vector2.up;
        public static readonly Color Ink = new Color32(15, 15, 20, 255);
        const int TypeSize = 64;
        const string Glyphs = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789  /+-.";

        public Brush(Material source)
        {
            Mesh = new Mesh { name = "Duel drawing", hideFlags = HideFlags.HideAndDontSave };
            Mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            Mesh.MarkDynamic();
            Paint = new Material(source) { hideFlags = HideFlags.HideAndDontSave };
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        public void Begin()
        {
            Space(Vector2.zero);
            points.Clear();
            coords.Clear();
            colors.Clear();
            indices.Clear();
            font.RequestCharactersInTexture(Glyphs, TypeSize, FontStyle.Bold);
            Paint.SetTexture("_Font", font.material.mainTexture);
        }

        public void Finish()
        {
            Mesh.Clear();
            Mesh.SetVertices(points);
            Mesh.SetColors(colors);
            Mesh.SetUVs(0, coords);
            Mesh.SetTriangles(indices, 0);
        }

        public static Vector2 Rot(Vector2 v, float angle)
        {
            float c = Cos(angle * Deg2Rad), s = Sin(angle * Deg2Rad);
            return new Vector2(c * v.x - s * v.y, s * v.x + c * v.y);
        }

        public static Vector2 Dir(float a) => Rot(Vector2.right, a);
        public static Color Alpha(Color c, float a) { c.a = Clamp01(a); return c; }

        public void Space(Vector2 at, float scale = 1, float face = 1, float roll = 0)
        {
            Origin = at;
            Vector2 flip = new(face * scale, scale);
            Right = Dir(roll) * flip;
            Up = Dir(roll + 90) * flip;
            Flash = 0;
        }

        void Vertex(Vector2 p, Vector2 uv, int page, Color color)
        {
            points.Add((Origin + Right * p.x + Up * p.y) * .01f);
            coords.Add(new Vector4(uv.x, uv.y, page, Flash));
            colors.Add(color);
        }

        void Quad()
        {
            int i = points.Count;
            indices.Add(i); indices.Add(i+1); indices.Add(i+2);
            indices.Add(i+2); indices.Add(i+3); indices.Add(i);
        }

        public void Shape(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tint)
        {
            Quad();
            Vertex(a, default, 0, tint);
            Vertex(b, default, 0, tint);
            Vertex(c, default, 0, tint);
            Vertex(d, default, 0, tint);
        }

        public void Line(Vector2 a, Vector2 b, float width, Color tint, float end = 1)
        {
            Vector2 normal = Vector2.Perpendicular(b-a).normalized * (width * .5f);
            Shape(a-normal, b-normal*end, b+normal*end, a+normal, tint);
        }

        public void Mist(Vector2 p, float w, float h, Color tint)
        {
            Quad();
            Vector2 u = new(w*.5f, 0), v = new(0, h*.5f);
            Vertex(p-u-v, new Vector2(-1,-1), 1, tint);
            Vertex(p+u-v, new Vector2(1,-1), 1, tint);
            Vertex(p+u+v, new Vector2(1,1), 1, tint);
            Vertex(p-u+v, new Vector2(-1,1), 1, tint);
        }


        public static Color C(uint hex, float alpha = 1) =>
            new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,(byte)(Clamp01(alpha)*255));
        public static Vector2 V(float x, float y) => new(x,y);
        public static float Angle(Vector2 v) => Atan2(v.y,v.x)*Rad2Deg;

        public void Tri(Vector2 a, Vector2 d, Vector2 e, Color tint)
        {
            int i = points.Count;
            indices.Add(i); indices.Add(i+1); indices.Add(i+2);
            Vertex(a,default,0,tint);
            Vertex(d,default,0,tint);
            Vertex(e,default,0,tint);
        }

        public void Gradient(Vector2 a, Vector2 d, Vector2 e, Vector2 f, Color start, Color end)
        {
            Quad();
            Vertex(a,default,0,start);
            Vertex(d,default,0,start);
            Vertex(e,default,0,end);
            Vertex(f,default,0,end);
        }

        public void Oval(Vector2 center, float rx, float ry, Color color, int count=11, float tilt=0)
        {
            Vector2 axis = Dir(tilt);
            Vector2 up = Vector2.Perpendicular(axis)*ry;
            axis *= rx;
            int first = points.Count;
            for(int i=0;i<count;i++)
            {
                float t=i*(2*PI/count);
                Vertex(center + axis*Cos(t)+up*Sin(t),default,0,color);
                if (i<2) continue;
                indices.Add(first); indices.Add(first+i-1); indices.Add(first+i);
            }
        }

        public static Vector2 Cubic(Vector2 a,Vector2 b,Vector2 c,Vector2 d,float t)
        {
            float u=1-t;
            return a*(u*u*u)+b*(3*u*u*t)+c*(3*u*t*t)+d*(t*t*t);
        }

        // A loaded brush leaves a different width and angle at each end.
        public void Stroke(Vector2 a,Vector2 b,Vector2 c,Vector2 d,
            float start,float belly,float end,Color color,int steps=8)
        {
            if(color.a <= .002f) return;
            Vector2 p=a, side=Vector2.Perpendicular(b-a).normalized*(start*.5f);
            for (int i=1; i<=steps; ++i)
            {
                float t=i/(float)steps, u=1-t;
                Vector2 q=Cubic(a,b,c,d,t);
                Vector2 tangent = (b-a)*(u*u)+(c-b)*(2*u*t)+(d-c)*(t*t);
                float w=Lerp(start,end,t)+4*t*u*(belly-.5f*(start+end));
                Vector2 next=Vector2.Perpendicular(tangent).normalized*(Max(.01f,w)*.5f);
                Shape(p-side,p+side,q+next,q-next,color);
                side=next; p=q;
            }
        }

        public void Label(string str, Vector2 center, float size, Color tint, float spacing = 1, float slant = 0)
        {
            float k = size / TypeSize, length = 0;
            foreach (char c in str)
                if (font.GetCharacterInfo(c, out CharacterInfo ch, TypeSize, FontStyle.Bold))
                    length += ch.advance * k + spacing;
            float x = center.x - (length-spacing)*.5f;
            float y = center.y - size*.36f;
            foreach (char c in str)
            {
                if (!font.GetCharacterInfo(c, out CharacterInfo ch, TypeSize, FontStyle.Bold)) continue;
                float l = x + ch.minX*k, r = x + ch.maxX*k, b = y + ch.minY*k, t = y + ch.maxY*k;
                Quad();
                Vertex(new Vector2(l,b), ch.uvBottomLeft, 2, tint);
                Vertex(new Vector2(r,b), ch.uvBottomRight, 2, tint);
                Vertex(new Vector2(r+slant,t), ch.uvTopRight, 2, tint);
                Vertex(new Vector2(l+slant,t), ch.uvTopLeft, 2, tint);
                x += ch.advance * k + spacing;
            }
        }
    }
}
