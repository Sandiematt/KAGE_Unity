using UnityEngine;
using static UnityEngine.Mathf;
using static InkDuel.Brush;

namespace InkDuel
{
    internal sealed partial class Stage
    {
        static readonly Color White = Color.white, Snow = new Color(.87f,.93f,.975f);
        static readonly Color Vermilion = new Color(.87f,.07f,.08f), Gold = new Color(1,.78f,.32f);
        readonly Brush b;
        readonly Figure kage, kozaru;
        readonly string[] counters = new string[100];
        float cx, height = 590;
        Duel d;

        public Stage(Brush brush)
        {
            b = brush;
            kage = new Figure(b,false);
            kozaru = new Figure(b,true);
            for (int i=0; i<counters.Length; i++) counters[i] = i.ToString();
        }

        public void Render(Duel duel, Camera camera, float dt, bool hints)
        {
            d = duel;
            Fighter a = d.Hero, o = d.Oni;
            float gap = Abs(a.X-o.X);
            float aspect = Max(.5f,camera.aspect);
            float high = Max(a.Y, o.Move == Move.Vault && o.Frame >= 81 && o.Frame < 172 ? 260 : o.Y);
            float target = Max(578+Min(161, high*.54f), (gap+398)/aspect, 964/aspect);
            float follow = 1-Exp(-dt*9);
            // Keep both silhouettes inside the shot even if they dash apart faster
            // than the camera can catch up. Leave headroom for the larger weapon.
            float bossMargin = o.Move == Move.Rush ? 281 : 189;
            height = Max((gap+bossMargin+138)/aspect,Lerp(height,target,follow));
            float width = aspect*height;
            float left = Min(a.X-119,o.X-bossMargin);
            float right = Max(a.X+119,o.X+bossMargin);
            cx = Clamp(Lerp(cx,(a.X+o.X)*.5f,follow),right-width*.5f,left+width*.5f);
            float center = cx + d.Shake*Sin(d.Clock*3.4f);
            float bottom = -height*.067f + d.Shake*Cos(d.Clock*2.7f);
            camera.orthographicSize = height*.005f;
            camera.transform.position = new Vector3(center*.01f, (bottom+height*.5f)*.01f,-10);
            b.Begin();
            b.Space(Vector2.zero);
            Grove(center,width);
            Snowfall(center,bottom,width,height,false);
            Shadow(o);
            Shadow(a);
            Telegraph();
            Spirit();
            kozaru.Draw(o,d.Clock);
            Descent(o);
            Slash(o,false);
            if (a.Move == Move.Roll || a.Move == Move.Stride && Abs(a.Speed)>8)
                Spray(a.X-a.Face*39,a.Face,a.Move==Move.Roll ? 1 : .45f);
            Slash(a,true);
            kage.Draw(a,d.Clock);
            Slash(a,false);
            Hits();
            Coins();
            b.Mist(V(center,-19),width*3,190,Alpha(Snow,.26f));
            for(int i=0;i<22;i++)
            {
                float x=center+Repeat(i*125.51f-center*1.36f,width+134)-width*.5f-67;
                float tall=R(i+120)*R(i+21)*115;
                b.Stroke(V(x,bottom-4),V(x,bottom+12),V(x+14,bottom+tall),V(x+34,bottom+tall+5),4,1.7f,0,C(0x343647,.61f));
            }
            Snowfall(center,bottom,width,height,true);
            b.Space(new Vector2(center,bottom+height), height/600);
            Hud(width*600/height,hints);
            b.Finish();
        }

        void Snowfall(float center, float y, float w, float h, bool front)
        {
            for (int i=0; i<(front ? 49 : 145); ++i)
            {
                float z = front ? 1.5f : .68f;
                float wind = Sin(i*6.13f+d.Clock*.03f);
                float x = Repeat(i*312.73f+d.Clock*z*1.29f+wind*17-center*z,w+40)-w*.5f-20;
                float v = Repeat(i*91.14f-d.Clock*(1.23f+Repeat(i*.749f,1))*z,h+35)-18;
                float radius = (2.3f+Repeat(i*23.43f,4.8f))*z;
                Vector2 p = new(center+x,y+v);
                b.Mist(p,radius,radius*1.27f,Alpha(White,front ? .64f : .88f));
                if (!front) b.Line(p,p+new Vector2(-1.5f,3),1.8f,Alpha(White,.7f),.1f);
            }
        }

        void Spray(float x, float direction, float strength)
        {
            b.Mist(new Vector2(x-48*direction,15),183,77,Alpha(White,.64f*strength));
            for (int i=0; i<18; i++)
            {
                float t = Repeat(i*.276f+d.Clock*.087f,1);
                Vector2 pos = new(x-direction*t*(62+i*6), t*(1-t)*(40+9*i));
                b.Line(pos,pos+new Vector2(-direction*24,t*10),5,Alpha(White,(1-t)*strength),0);
            }
        }

        void Shadow(Fighter f)
        {
            if (f.Gone) return;
            float fade = 1/(1+f.Y*.007f), size = f.Boss ? 335 : 144;
            b.Mist(new Vector2(f.X,2),size,24,Alpha(Ink,fade*.42f));
            b.Line(V(f.X-size*.42f,1),V(f.X+size*.45f,2),4,Alpha(Ink,.32f*fade),.23f);
        }

        void Swash(Vector2 p,float w,float h,float fade=1)
        {
            for(int j=-10;j<=10;j++)
            {
                float y=j*h*.046f;
                Vector2 l=p+V(-w*(.37f+R(j)*.16f),y-3),r=p+V(w*(.38f+R(j+20)*.18f),y+4);
                b.Stroke(l,l+V(.14f*w,4),r-V(.26f*w,1),r,1,h*.25f,0,C(0x09090e,fade*.73f),6);
                b.Line(r,r-V(63,3),1,C(0x050407,.61f));
            }
        }

        void Meter(Fighter f, float edge, float length)
        {
            int dir = f.Boss ? -1 : 1;
            float start = edge + dir*89;
            Vector2 p = new(edge + dir*152,-63);
            Swash(p,323*dir,45);
            Vector2 x = new(start,-45);
            Vector2 a = new(dir*length,0);
            Vector2 m = new(-dir*9,-13);
            b.Shape(x,x+a,x+a+m,x+m,Ink);
            x += new Vector2(0,-2);
            m = new Vector2(-dir*7,-9);
            a.x -= dir*5;
            Vector2 trail = a*(f.DelayedLife/f.MaxLife);
            Vector2 hp = a*((float)f.Life/f.MaxLife);
            b.Shape(x,x+trail,x+trail+m,x+m,Gold);
            b.Shape(x,x+hp,x+hp+m,x+m,Vermilion);
            b.Line(x,x+hp,1.35f,new Color(1,.45f,.28f));
            b.Label(f.Boss ? "KOZARU" : "KAGE",new Vector2(edge+dir*178,-69),16,White,1.7f);
            Vector2 head=V(edge+dir*81,-52);
            for(int i=0;i<4;i++)
            {
                float radius=53-i*2;
                b.Shape(head+V(0,radius),head+V(radius,0),head-V(0,radius),head-V(radius,0),
                    i==0?Ink:i==1?Gold:i==2?C(0x7d5230):C(0x27232d));
            }
            Vector2 origin=b.Origin, to=b.Origin+b.Right*head.x+b.Up*head.y;
            float unit=b.Up.y;
            (f.Boss?kozaru:kage).Portrait(to,unit);
            b.Space(origin,unit);
        }

        void Hud(float w, bool hints)
        {
            Meter(d.Hero,-w*.5f,Min(263,w*.33f-81));
            Meter(d.Oni,w*.5f,Min(469,w*.47f-81));
            if (d.Combo>=2 && !d.Over)
            {
                Vector2 pos = new(-w*.5f+88,-138);
                float size=52+Max(0,7-d.ComboAge)*1.8f;
                string n = counters[Min(d.Combo,99)];
                b.Label(n,pos+new Vector2(1,-2),size,Gold,-3,11);
                b.Label(n,pos,size,Ink,-3,11);
                var tag = pos+new Vector2(d.Combo<10 ? 44 : 61,-13);
                b.Label("HITS",tag+Vector2.down,15,Ink);
                b.Label("HITS",tag,14,White);
            }
            if (d.Over && d.EndAge>16)
            {
                float fade = Clamp01((d.EndAge-16)/10);
                Swash(V(0,-237),496,100,fade);
                b.Label(d.Hero.Life>0 ? "VICTORY" : "DEFEAT",new Vector2(0,-226),38,Alpha(White,fade),4,4);
                b.Label("R  /  REMATCH",new Vector2(0,-261),14,Alpha(Gold,fade),2);
            }
            else if (!d.Over && (!d.Started || hints))
            {
                Swash(V(0,-579),815,38,.85f);
                b.Label("A D   MOVE     CTRL   WALK     W   JUMP      J   CUT      K   GUARD      SPACE   DODGE",new Vector2(0,-579),13,White,.65f);
            }
        }
    }
}
