using UnityEngine;
using static UnityEngine.Mathf;
using static InkDuel.Brush;

namespace InkDuel
{
    internal sealed partial class Stage
    {
        // The brush is loaded along the last few centimetres of the blade.
        // Each strip uses actual sample positions, even while the body travels.
        static Vector2 Hermite(Vector2 p,Vector2 q,Vector2 v,Vector2 w,float u)
        {
            return Vector2.Lerp(p,q,u*u*(3-2*u)) + (v*(1-u)-w*u)*(u*(1-u));
        }

        void Slash(Fighter f,bool behind)
        {
            var rig=f.Rig;
            for(int i=1;i<rig.History.Length-1;i++)
            {
                Sweep a=rig.Trace(i),z=rig.Trace(i-1);
                if(a.Move==Move.Ready || z.Move!=a.Move) continue;
                bool spin=a.Move==Move.AirSpin;
                if(behind!=(spin && a.Depth>.0f)) continue;
                bool warm=a.Move==Move.RisingCut || spin;
                float life=spin?5.8f:f.Boss?3.1f:3.95f;
                float age=d.Clock-z.Time;
                if(age>=life) continue;
                // Hermite tangents at the fixed samples round the fast change
                // of direction at the apex without inventing a different path.
                Sweep prev=rig.Trace(i+1),next=rig.Trace(Max(0,i-2));
                bool first=prev.Move!=a.Move, last=next.Move!=a.Move || i==1;
                Vector2 v=first?z.Tip-a.Tip:(z.Tip-prev.Tip)*.5f;
                Vector2 w=last?z.Tip-a.Tip:(next.Tip-a.Tip)*.5f;
                float size=f.Boss?30:warm?31:23;
                float widthA=first?0:Clamp01(v.magnitude/21);
                float widthB=last && i>1 ? 0:Clamp01(w.magnitude/21);
                Vector2 p=a.Tip, side=(a.Tip-a.Hand).normalized*(size*widthA*SmoothStep(1,0,(age+.25f)/life));
                int count=Clamp(CeilToInt((a.Tip-z.Tip).magnitude/6),2,10);
                for(int j=1;j<=count;j++)
                {
                    float u=j/(float)count;
                    float fade=SmoothStep(1,0,(age+.25f*(1-u))/life);
                    float charge=Lerp(widthA,widthB,u)*fade;
                    Vector2 q=Hermite(a.Tip,z.Tip,v,w,u);
                    Vector2 normal=(q-Vector2.Lerp(a.Hand,z.Hand,u)).normalized;
                    Vector2 end=normal*(charge*size);
                    float dry=Sin((a.Time+u*.25f)*6);
                    void Band(float outer,float inner,Color col)
                    {
                        b.Shape(p+side*outer,p+side*inner,q+end*inner,q+end*outer,col);
                    }
                    Color edge=warm?C(0xbb1324,fade):C(0x0a161e,fade);
                    Band(.24f,-1.47f,warm?C(0xf6391b,.33f*fade):C(0x70ffdd,.27f*fade));
                    Band(.13f,-.91f,edge);
                    Band(-.06f,-1.04f,warm?C(0xff671e,fade):C(0x8fffe7,fade));
                    Band(-.14f,-.87f,warm?C(0xfff6b9,fade):C(0xfaffff,fade));
                    Band(.27f,.19f,edge);
                    if(dry>-.6f) Band(.47f,.435f,edge);
                    if(dry<.24f) Band(-1.15f,-1.21f,edge);
                    p=q; side=end;
                }
            }
        }

        void Telegraph()
        {
            Fighter o=d.Oni;
            float t=o.Frame;
            if(o.Move==Move.Vault && t>=120 && t<172)
            {
                float pulse=.65f+.18f*Sin(d.Clock*.72f);
                b.Mist(V(d.Mark,36),514,226,Alpha(Vermilion,.15f+pulse*.22f));
                b.Mist(V(d.Mark,3),458,29,Alpha(Vermilion,pulse));
                Vector2 p=V(d.Mark+204,5);
                for(int j=1;j<=60;j++)
                {
                    Vector2 q=V(d.Mark,5)+Dir(6*j)*V(202+4*R(j),13);
                    b.Line(p,q,3+R(j)*4,C(0xb91325,pulse));
                    p=q;
                    float u=Repeat(t*.05f+j*.29f,1);
                    b.Line(q+V(0,u*24),q+V(3,u*96),3,C(0xff4037,(1-u)*.52f),0);
                }
            }
            if(o.Move==Move.Rush && t>=8 && t<18)
            {
                Vector2 eye=o.Rig.Head;
                float pulse=Sin(PI*(t-8)/10);
                b.Mist(eye,221*pulse,37*pulse,Gold);
                b.Line(eye-V(64,0)*pulse,eye+V(64,1)*pulse,3*pulse,White);
            }
        }

        void Spirit()
        {
            Fighter o=d.Oni;
            float t=o.Frame;
            if(o.Move==Move.Rush && t>=16 && t<34)
            {
                float fade=Clamp01((34-t)/6);
                Spray(o.X,o.Face,fade);
                for(int i=0;i<25;i++)
                {
                    Vector2 p=o.Rig.Chest+V(69*R(i+6)*o.Face,R(i+5)*175-95);
                    float len=Min(t-16,10)*(18+26*R(i+18))*o.Face;
                    b.Stroke(p,p-V(.25f*len,34),p-V(.47f*len,-11),p-V(len,0),
                        2,2+8*R(i),0,C(i%2==1?0xbafa77u:0x384430u,fade*.72f));
                }
            }
            if(o.Move!=Move.Vault) return;
            if(t>37 && t<99)
            {
                float strength=Min(1,(99-t)/9);
                float top=Min(323,o.Y+42)*strength;
                b.Mist(V(o.X,top*.43f),259,top*1.7f,C(0xff7720,.38f));
                for(int j=0;j<3;j++)
                {
                    Vector2 prev=default,side=default;
                    for(int n=0;n<=57;n++)
                    {
                        float u=n/57f;
                        float phase=8*u-j*2.0944f-t*.258f;
                        float w=Sin(phase)*(1-u*.59f);
                        Vector2 p=V(o.X+92*w+Sin(phase*2+u)*13,top*(u+.031f*Cos(phase)));
                        float size=(20+6*Cos(phase))*Pow(Sin(PI*Clamp(u,.001f,.999f)),.47f);
                        Vector2 offset=Vector2.Perpendicular(p-prev).normalized*size;
                        if(n>0)
                        {
                            void Ribbon(float scale, Color c)
                            {
                                b.Shape(prev-side*scale,prev+side*scale,p+offset*scale,p-offset*scale,c);
                            }
                            Ribbon(1.2f,C(0xf43608,.33f));
                            Ribbon(1,C(0xf7530c));
                            Ribbon(.88f,C(0xffca13));
                            Ribbon(.69f,C(0xd4ff82));
                            Ribbon(.42f,C(0xeaffcd));
                            if(n%7==0)
                                b.Stroke(p,p+V(-36,18),p+V(17,32),p+V(12,49),size,8,0,C(0xe6ff9b));
                        }
                        prev=p; side=offset;
                    }
                }
            }
        }

        // The rotating hand, shoulder and knees set the center and radius of
        // the turning brush. Shorter streaks cross in front during the dive.
        void Descent(Fighter o)
        {
            if(o.Move!=Move.Vault || o.Gone) return;
            float t=o.Frame;
            if(t>=81 && t<171.75f)
            {
                var r=o.Rig;
                float curl=SmoothStep(0,1,(t-81)/5)*SmoothStep(0,1,(172-t)/2);
                Vector2 center=(r.Hip+r.Chest)*.5f;
                for(int j=0;j<12;j++)
                {
                    float radius=(j<6?125:76)+R(j+25)*25;
                    float start=r.Key.Roll*(j%2==0?1:1.26f)+j*137;
                    Vector2 prev=center+Dir(start)*radius,side=default,edge=prev;
                    for(int k=1;k<=26;k++)
                    {
                        float u=k/26f;
                        float size=(j%3==0?29:j%3==1?23:9)*Sin(PI*u)*curl;
                        Vector2 p=center+Dir(start+u*210)*(radius*(1-u*.61f)+Sin(16*u)*3);
                        Vector2 radial=Dir(start+u*210);
                        Vector2 offset=radial*(size*.5f);
                        b.Shape(prev-side,prev+side,p+offset,p-offset,
                            C(j%3==0?0x140f14u:j%3==1?0x8e1f20u:0xf2efc9u,curl*.81f));
                        if(j%3==0)
                        {
                            Vector2 rim=p+radial*14;
                            b.Shape(edge,edge+side*.3f,rim+offset*.3f,rim,C(0xadffcf,curl));
                            edge=rim;
                        }
                        prev=p; side=offset;
                    }
                }
                return;
            }
            if(t<172 || t>=193) return;
            float age=t-172;
            Vector2 root=V(o.X,0);
            float rise=SmoothStep(0,1,(age+.8f)/2);
            float fade=SmoothStep(1,0,(age-6)/9);
            b.Mist(root+V(0,74),760,534,C(0xff7d1b,.58f*fade));
            b.Mist(root,768,99,Alpha(White,fade));
            // Broken flame tongues start as a single mass. Their bases burn
            // away first. Each tip forks at a different rate.
            for(int layer=0;layer<3;layer++)
            {
                float w=layer==0?1.16f:layer==1?1.06f:.84f;
                Color c=layer==0?C(0xb62611,fade):layer==1?C(0xffbd00,fade):C(0xebffda,fade);
                for(int j=-5;j<=5;j++)
                {
                    float x=33*j;
                    float tip=(350-Abs(x)*1.03f+112*R(j+35))*rise;
                    float wave=Sin(age*.57f+j);
                    float side=j<0?-1:1;
                    float erosion=SmoothStep(0,1,(age-1.9f-2*R(j))/8.5f);
                    Vector2 a=root+V(x*.93f,3+erosion*tip*.75f);
                    Vector2 p=root+V(x*1.25f+wave*32,Lerp(tip*.35f,tip*.9f,erosion));
                    Vector2 q=root+V(x+side*54,tip*.73f+wave*37);
                    Vector2 end=root+V(x*.89f+19*wave,tip-layer*6+age*3);
                    float body=w*(1-erosion)*(1-erosion);
                    b.Stroke(a,p,q,end,body*80,body*57+1,0,c,11);
                    b.Stroke(a,p+V(side*63,12),q-V(side*21,83),end+V(36,16),body*36,body*21,0,c,9);
                }
                b.Mist(root+V(0,20),540,144,Alpha(c,Clamp01((6-age)*.5f)));
                for(int j=0;j<23;j++)
                {
                    float u=Clamp01((age-3-R(j+80)*4)/9);
                    float size=(11+R(j+3)*18)*Sin(PI*u)*w;
                    Vector2 a=root+V((R(j*27)-.5f)*505,56+189*R(j)+u*156);
                    b.Stroke(a,a+V(27,35),a+V(-17,57),a+V(18,94),size*.5f,size*1.5f,0,c);
                }
            }
            for(int i=0;i<58;i++)
            {
                float u0=age/21f;
                Vector2 spark=root+V((R(i)-.5f)*(640+u0*152),u0*(226+480*R(i+20)-321*u0));
                b.Line(spark,spark+V(12*Sin(i),34-51*u0),6,C(0xff9821,1-u0),0);
            }
        }

        void Coins()
        {
            // Brief rotating, square-holed gold tokens thrown out by a clean hit.
            for (int j=0; j<d.Coins.Length; j++)
            {
                Vector3 seed = d.Coins[j];
                float age = d.Clock-seed.z;
                if (seed.z <= 0 || age >= 42) continue;
                float flight = Min(28,age);
                float x = seed.x + flight * (j%2==0 ? -1 : 1) * (5+j*.76f);
                float y = Max(17, seed.y+flight*(8-.49f*flight));
                float fade = Clamp01((42-age)/8);
                float rx = 2.4f+6*Abs(Cos(age*.4f));
                b.Space(new Vector2(x,y));
                b.Mist(Vector2.zero,48,45,Alpha(Gold,.34f*fade));
                Vector2 radius = new(rx,11);
                Vector2 v = Vector2.up*11;
                for (int i=1; i<=16; i++)
                {
                    Vector2 u = Dir(90+i*22.5f)*radius;
                    b.Shape(Vector2.zero,v,u,Vector2.zero,Alpha(new Color(1,.93f,.35f),fade));
                    b.Line(v,u,1.5f,Alpha(Ink,fade));
                    v = u;
                }
                b.Line(Vector2.down*2,Vector2.up*2,rx*.48f,Alpha(Ink,fade));
                if (age>28)
                {
                    float size = Sin((age-28)/14*PI)*73;
                    b.Mist(Vector2.zero,size,size,Alpha(Gold,fade));
                    b.Mist(Vector2.zero,size,6,Alpha(White,fade));
                    b.Mist(Vector2.zero,6,size,Alpha(White,fade));
                }
            }
            b.Space(Vector2.zero);
        }

        void Hits()
        {
            float t = d.SparkAge;
            if (t>=12) return;
            b.Space(d.Contact,d.SparkSize,d.SparkFace);
            float fade = Clamp01(1-t/7);
            Color glow=d.Perfect?C(0x8bfff8):Gold;
            if(!d.Defended)
            {
                for(int j=0;j<11;j++)
                {
                    Vector2 v=Dir(j*13-38);
                    Vector2 p=v*(22+R(j)*48+t*8)-V(0,t*t*.7f);
                    b.Stroke(p,p+v*13,p+v*17+V(6,-8),p+v*28,12*R(13+j),7,0,C(0xb61431,1-t/12));
                }
            }
            b.Mist(Vector2.zero,288,117,Alpha(glow,.72f*fade));
            for(int i=0;i<9;i++)
            {
                Vector2 a=Dir(i*40+8);
                float size=fade*(i%3==0?121:63);
                b.Line(Vector2.zero,a*size,16*fade,Alpha(glow,fade),0);
                b.Line(Vector2.zero,a*size*.83f,8*fade,Alpha(White,fade),0);
            }
            b.Mist(Vector2.zero,116,116,Alpha(White,fade));
            for (int i=0; i<13; ++i)
            {
                Vector2 v = Dir(37*i+11);
                float speed = 7 + i%4*3;
                Vector2 q = v*(22+t*speed) - Vector2.up*(t*t*.57f);
                b.Line(q,q+v*26,3,Alpha(Gold,1-t/12),0);
            }
            b.Space(Vector2.zero);
        }

    }
}
