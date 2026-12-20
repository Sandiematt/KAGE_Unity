using UnityEngine;
using static UnityEngine.Mathf;
using static InkDuel.Brush;

namespace InkDuel
{
    internal sealed partial class Stage
    {
        static float R(int i)
        {
            uint x=(uint)i*317009u+6431;
            x=(x^(x>>16))*0x7feb352d;
            x=(x^(x>>15))*0x846ca68b;
            return (x^(x>>16))*(1f/4294967296f);
        }

        void Sentinel(int index)
        {
            int k=index*97;
            float s=R(k+25)*.55f+.51f;
            float x=index*164+38+57*R(k+42)-cx*.39f;
            float y=35+R(k+16)*33;
            Color ink=C(0x43526a,.15f+R(k)*.16f), light=C(0xdbf0f6,.67f);
            int dir=R(k+3)>.5f?1:-1;
            Vector2 P(float u,float v)=>V(x+dir*s*u,y+s*v);
            void Stroke(float ax,float ay,float bx,float by,float size,float end)
            {
                b.Line(P(ax,ay),P(bx,by),size*s,ink,end);
                b.Line(P(ax,ay),P(bx,by),Max(1,size-3)*s,light,end);
            }
            float lean=R(k+14)*22-5;
            for(int i=-1;i<=1;i+=2)
            {
                Stroke(0,27,i*23,19,24,.68f);
                Stroke(i*21,20,i*35,2,10,.62f);
                Stroke(i*30,1,i*41,2,6,.2f);
            }
            Stroke(0,26,lean,63,24,1.56f);
            Stroke(-13,29,14,32,8,1);
            b.Line(P(lean-11,65),P(11,35),2*s,ink,.38f);
            b.Line(P(lean+14,65),P(-7,36),2*s,ink,.41f);
            b.Line(P(4,28),P(-9,10),6*s,ink,.2f);
            float hand=R(k+5)*30+32;
            Stroke(lean-13,56,-26,45,18,.78f);
            Stroke(-26,45,-36,55,10,.61f);
            Stroke(lean+12,56,33,47,19,.71f);
            Stroke(31,46,42,hand,10,.59f);
            b.Stroke(P(39,hand-9),P(49,hand+23),P(61,hand+44),P(60,hand+59),3,2,0,ink);
            b.Oval(P(lean,72),11*s,13*s,ink);
            b.Oval(P(lean+1,72),9.5f*s,11*s,light);
            b.Tri(P(lean-19,74),P(lean,88),P(lean+19,74),ink);
            b.Line(P(lean-4,70),P(lean+11,72),3*s,ink);
        }

        void Grove(float center,float width)
        {
            float unit=height/596;
            float half=width*.53f/unit+10;
            b.Space(V(center,0),unit);
            b.Gradient(V(-half,-110),V(half,-110),V(half,630),V(-half,630),C(0xc7e3f7),C(0xbddefa));
            b.Mist(V(143,327),1600,1200,C(0xeafaff,.7f));
            for(int i=-15;i<15;i++)
            {
                int seed=i*43;
                float x=i*105+83*R(seed)-cx*.105f;
                if(Abs(x)>half+200) continue;
                float lean=136*(R(seed+9)-.5f);
                float top=297+R(seed+15)*316;
                Color tint=C(0x65718c,.12f+R(seed+1)*.23f);
                Vector2 p=V(x+lean,top);
                b.Stroke(V(x,85),V(x-lean*.35f,210),V(x+lean,top-101),p,28,11,17,tint);
                for(int j=0;j<5;j++)
                {
                    int k=seed+j*7;
                    Vector2 q=p+V(250*R(k)-116,103*R(k+3)-24);
                    b.Stroke(p-V(0,14),p,p+V(18,26),q,11,6,1,tint,4);
                    b.Mist(q,164,128,C(0x46577b,.17f));
                    for(int n=0;n<12;n++)
                    {
                        Vector2 z=q+V(115*R(n*173+k)-55,71*R(k+n)-34);
                        float size=12+47*R(k+31*n);
                        b.Mist(z,size,size*1.2f,C(0x304469,.21f));
                    }
                }
            }
            b.Mist(V(0,143),half*5,650,C(0xeaf8ff,.55f));
            Trunk(-491-cx*.19f,56,159,13,.36f,409);
            Trunk(-27-cx*.26f,65,-22,35,.44f,390);
            Trunk(622-cx*.29f,73,35,21,.46f,487);
            Trunk(-899-cx*.51f,142,-122,43,1,294);
            Trunk(-311-cx*.49f,124,152,18,1,202);
            Trunk(505-cx*.53f,79,-109,91,.92f,273);
            Trunk(968-cx*.52f,119,-90,25,1,251);
            b.Gradient(V(-half,-65),V(half,-65),V(half,322),V(-half,322),C(0xe8faff),C(0xe2f6ff,0));
            b.Mist(V(18,65),half*5,429,C(0xe3f7ff,.78f));
            for(int i=-7;i<=7;i++) Sentinel(i);
            b.Mist(V(110,42),half*4,312,C(0xe7f7ff,.38f));
            for(int j=0;j<520;j++)
            {
                float x=Repeat(j*67.129f-cx*.94f,half*2)-half;
                float y=R(j)*36-15;
                b.Line(V(x,y),V(x+19*R(j+70)-5,y+26*R(3*j)),2.5f,C(0x3b5581,.085f),0);
            }
            b.Gradient(V(-half,-70),V(half,-70),V(half,24),V(-half,24),C(0xc4d5ed),C(0xf3ffff,.14f));
            b.Space(Vector2.zero);
        }

        static Vector2 Bark(float x,float radius,float slant,float t,float side,int k)
        {
            float dx=(t-.15f)*slant+17*Sin(t*6+k)+7*Sin(t*11+k+side);
            float w=1+.06f*Sin(t*14+k)-t*.21f+Pow(1-Clamp01(t),6)*.6f;
            return V(x+dx+radius*w*side,53+t*586);
        }

        void Trunk(float x,float radius,float slant,int seed,float alpha,float ropeHeight)
        {
            Vector2 At(float t,float s)=>Bark(x,radius,slant,t,s,seed);
            Color Tint(float t) => Color.Lerp(C(0xc6dbe8,alpha*.21f),C(0x172545,alpha),Pow(t,.89f));
            for(int j=0;j<17;j++)
            {
                float a=j/17f,z=(j+1)/17f;
                b.Gradient(At(a,-1),At(a,1),At(z,1),At(z,-1),Tint(a),Tint(z));
            }
            int count=alpha<.6f?32:102;
            for(int j=0;j<count;j++)
            {
                int k=seed+j*21;
                float side=2*R(k)-1,st=R(k+1)*1.08f-.08f;
                float length=Min(.07f+R(k+2)*.46f,1.12f-st);
                float drift=(R(k+3)-.5f)*.21f;
                float width=1+Pow(R(k+4),2.7f)*23;
                float strength=(.1f+.67f*st)*alpha;
                Color bark=j%3==0?C(0x101938,strength):C(0xb4c8df,strength*.64f);
                Vector2 a=At(st,side), p=At(st+.35f*length,side-drift), q=At(st+.68f*length,side+drift), z=At(st+length,side+drift);
                b.Stroke(a,p,q,z,.2f,width,.1f,bark,7);
                if(count<40 || j%2==0) continue;
                b.Stroke(a,p,q,z,.5f,2,.05f,C(0x030f20,strength*1.28f),8);
                Vector2 v=V(2,1);
                b.Stroke(a+v,p+v,q+v,z+v,0,1.2f,0,C(0xefffff,strength*.87f),8);
                b.Stroke(a,p-V(0,13),q,z+V(drift*162,-18),0,1.7f,0,C(0x152239,strength),6);
            }
            if(count<40) return;
            for(int j=0;j<7;j++)
            {
                float t=.11f+j*.136f;
                int dir=j%2==0?1:-1;
                Vector2 a=At(t,dir*.97f), top=a+V(dir*(15+31*R(seed+j)),45+R(seed+2*j)*75);
                b.Stroke(a,a+V(dir*30,57),top-V(-dir*9,23),top,5,3,1,C(0x222c49,.66f*t+.1f));
                for(int n=-1;n<=1;n++)
                {
                    Vector2 bud=top+V(n*16,12-R(seed+n+j*49)*23);
                    b.Line(top-V(0,23),bud,2.5f,C(0x243049,.61f*t+.08f),.28f);
                    for(int h=0;h<3;h++)
                    {
                        Vector2 p=bud+V(h*4-5,6*Sin(h*2+j));
                        b.Oval(p,3.8f,4.9f,C(0x861735,.64f*t+.17f),6,h*43);
                        b.Mist(p+V(0,3),8,6,C(0xffffff,.83f));
                    }
                }
            }
            Vector2 Rope(float u)=>V(At((ropeHeight-53)/586,(u*2-1)*1.04f).x,ropeHeight+Sin(PI*u)*22+u*slant*.15f);
            for(int j=0;j<38;j++)
            {
                Vector2 p=Rope(j/38f),q=Rope((j+1)/38f);
                b.Line(p,q,12,C(0x4a5364,.8f));
                b.Line(p+V(-1,3),q+V(1,4),8,C(0xd6ebfa));
                b.Line(p+V(-1,1),q+V(1,-5),2,C(0x222b3f,.54f));
                b.Line(p+V(-2,7),q+V(2,7),R(j+seed)*6,C(0xfaffff));
                if(j%6!=1) continue;
                Vector2 tip=p-V(6,27+7*R(j+seed));
                b.Line(p,tip,2,C(0x242b3a));
                b.Line(p-V(2,10),tip,4,C(0x4c5266),3.8f);
                b.Line(p-V(3,11),tip+V(0,3),3,C(0xe0f6ff),3);
            }
        }
    }
}
