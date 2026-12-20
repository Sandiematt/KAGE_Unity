using UnityEngine;
using static UnityEngine.Mathf;
using static InkDuel.Brush;

namespace InkDuel
{
    // All pieces use the same bones for the underdrawing and the wash.
    // Bone space runs from zero to the nominal length, along the local Y axis.
    internal sealed partial class Figure
    {
        readonly Brush b;
        readonly bool boss;
        Skeleton r;
        Fighter f;
        float flash, time;
        const uint Black=0x111218, Charcoal=0x24252c, Ash=0x40404a, Light=0x646370,
            Red=0xb62528, Wine=0x661922, Ember=0xf25042, Gold=0xe3b471, Bone=0xffefc9,
            Skin=0xedb17e, Iron=0x353039, Oni=0xab2834, Deep=0x621928, Muscle=0xd84542;

        public Figure(Brush brush,bool oni) { b=brush; boss=oni; }

        void Space(Vector2 point,float angle=0)
        {
            b.Space(point,1,f.Face,angle);
            b.Flash=flash;
        }

        void Limb(Vector2 a,Vector2 end,float length)
        {
            Space(a);
            b.Up=(end-a)/length;
            b.Right=Vector2.Perpendicular(b.Up).normalized*f.Face;
        }

        void Q(uint col,float x,float y,float a,float h,float c,float d,float e,float g)
            => b.Shape(V(x,y),V(a,h),V(c,d),V(e,g),C(col));
        void T(uint col,float x,float y,float a,float h,float c,float d)
            => b.Tri(V(x,y),V(a,h),V(c,d),C(col));
        void L(uint col,float w,float x,float y,float a,float h,float end=0)
            => b.Line(V(x,y),V(a,h),w,C(col),end);
        void O(uint col,float x,float y,float w,float h,float angle=0)
            => b.Oval(V(x,y),w,h,C(col),14,angle);
        void S(uint col,float width,float mid,float x,float y,float a,float h,float c,float d,float e,float g,float tip=0)
            => b.Stroke(V(x,y),V(a,h),V(c,d),V(e,g),width,mid,tip,C(col));

        public void Draw(Fighter fighter,float clock)
        {
            f=fighter; r=f.Rig; time=clock;
            if(f.Gone) return;
            flash=SmoothStep(0,.82f,f.Flash/4);
            bool behind=r.Key.Turn>0 && r.Key.Bind<.5f;
            bool pole=!boss || f.Move!=Move.Vault || f.Frame<41 || f.Frame>=172;
            b.Space(Vector2.zero);
            b.Flash=flash;
            Fabric(r.Mane,boss?45:23,Black,Charcoal,Ash);
            Fabric(r.Lock,boss?26:15,Black,Charcoal,boss?Wine:Red);
            if(!boss)
            {
                Fabric(r.Tail,10,Wine,Red,Ember);
                Fabric(r.Scarf,17,Wine,Red,Ember);
            }
            Fabric(r.Coat,boss?37:32,Black,Charcoal,boss?Gold:Red);
            if(behind && pole) Weapon();
            Arm(behind);
            Leg(false);
            Leg(true);
            b.Space(Vector2.zero);
            b.Flash=flash;
            Fabric(r.Panel,boss?18:23,Black,boss?Wine:Ash,boss?Gold:Red);
            Space(r.Hip,r.BodyAngle);
            float turn=r.Key.Turn;
            // Narrow the ribcage in projection as the farther shoulder comes
            // around, while the pelvis counter-rotates under it.
            b.Right*=Lerp(.78f,1,Abs(turn));
            if(boss) OniBody(turn);
            else Tunic(turn);
            Space(r.Hip,r.SeatAngle);
            Belt(turn);
            Space(r.Head,r.HeadAngle);
            b.Right*=Lerp(.85f,1,Abs(turn));
            if(boss) Mask(); else Kage();
            if(!behind && pole) Weapon();
            Arm(!behind);
            if(boss && f.Move!=Move.Down)
            {
                Space(r.Hip,r.BodyAngle);
                b.Right*=Lerp(.78f,1,Abs(turn));
                Seal();
            }
            b.Space(Vector2.zero);
        }

        void Fabric(Streamer ribbon,float size,uint edge,uint wash,uint trim)
        {
            var p=ribbon.Points;
            Vector2 prev=Vector2.Perpendicular(p[1]-p[0]).normalized*(size*.45f);
            for(int i=1;i<p.Length;i++)
            {
                float t=i/(float)(p.Length-1);
                Vector2 a=p[i-1], d=p[i];
                Vector2 n=Vector2.Perpendicular(p[Min(i+1,p.Length-1)]-a).normalized;
                float width=size*(.43f+.156f*Sin(PI*t)-.42f*Pow(t,7));
                if(ribbon==r.Panel || ribbon==r.Coat) width=size*(.29f+.42f*t);
                Vector2 next=n*width;
                b.Shape(a-prev,d-next,d+next,a+prev,C(edge));
                b.Shape(a-prev*.72f,d-next*.72f,d+next*.85f,a+prev*.85f,C(wash));
                b.Shape(a+prev*.53f,d+next*.53f,d+next*.81f,a+prev*.81f,C(trim));
                if(i>2) b.Line(a-prev*.6f,d-next*.86f,1.1f,C(edge),.34f);
                if(i==6 && ribbon==r.Panel && !boss)
                {
                    // Red spiral sewn into the outer lapel, in the panel's own frame.
                    Vector2 u=n*5.2f, v=Vector2.Perpendicular(u);
                    Vector2 last=d+u;
                    for(int j=1;j<=17;j++)
                    {
                        float angle=j*.59f;
                        Vector2 q=d+(u*Cos(angle)+v*Sin(angle))*(1-j*.05f);
                        b.Line(last,q,1.52f,C(Red),.86f);
                        last=q;
                    }
                    b.Line(d+v*.93f,d+u*.37f+v*1.7f,2,C(Red),.37f);
                }
                if(i==8 && (ribbon==r.Panel || ribbon==r.Coat))
                    b.Line(d-next*.81f,d+next*.89f,3.7f,C(trim));
                if(i==9)
                {
                    b.Tri(a-prev,d+next*.27f,d+(d-a)*.77f-next*.58f,C(edge));
                    b.Tri(a+prev*.84f,d+next,d+(d-a)*.55f+next,C(trim));
                }
                prev=next;
            }
        }

        void Leg(bool front)
        {
            Vector2 root=front?r.LeadHip:r.RearHip, knee=front?r.LeadKnee:r.RearKnee;
            Vector2 ankle=front?r.LeadAnkle:r.RearAnkle;
            Space(front?r.Lead:r.Rear,front?r.LeadAngle:r.RearAngle);
            float scale=boss?1.99f:1;
            b.Right*=scale; b.Up*=scale;
            if(!front) b.Right*=boss?-.87f:f.Move==Move.Stride || f.Move==Move.Jump ? .96f:-.57f;
            Q(Black,-7,1,-6,13,4,15,11,1);
            S(Black,9,10,1,6,7,3,16,8,19,1,3);
            L(Black,3,-6,1,19,1,.93f);
            Q(Ash,-5,5,0,12,5,7,13,4);
            S(boss?Iron:Red,1,2,4,3,10,7,16,6,18,2,1);
            L(Black,2,8,6,12,1,.6f);
            L(boss?Gold:Light,1,-4,9,4,6);
            Limb(knee,ankle,40);
            b.Right*=boss?2.08f:1;
            Q(Black,-9,-4,10,-3,5,41,-6,41);
            Q(front?Ash:Charcoal,-6,3,7,2,3,34,-4,37);
            for(int i=0;i<4;i++)
            {
                float y=6+i*8;
                L(Black,4,-9+i,y+2,10-i,y-2,.8f);
                L(boss?Iron:front?Red:Light,1.6f,-7+i,y+2,8-i,y-2,.72f);
                L(boss?Ash:front?Wine:Ash,2.1f,6-i,y,-6+i,y+9,.8f);
                if(boss) T(Black,-6,y-3,-15+i*2,y-10,-5,y+5);
            }
            Limb(root,knee,44);
            b.Right*=boss?1.94f:1;
            uint pants=boss?(front?0xdad9c1u:0xb2b6acu):(front?0x484650u:0x33353du);
            uint shadow=boss?0x888a80u:Charcoal;
            Q(Black,-12,-7,14,-6,19,28,-18,34);
            Q(Black,-18,30,19,27,11,48,-9,48);
            O(Black,0,41,14,9);
            Q(pants,-10,-5,12,-4,16,28,-16,33);
            Q(pants,-16,32,16,25,9,45,-8,46);
            T(shadow,-16,33,-8,46,8,14);
            T(shadow,-14,22,-9,3,-6,33);
            S(shadow,1,4,12,6,4,23,16,27,5,45);
            S(Black,.3f,1.6f,-9,42,-3,36,-1,38,5,25);
            L(Black,1.7f,-13,35,1,41);
            L(boss?Bone:Light,2,14,26,8,12);
            Q(shadow,-10,38,4,45,11,40,5,47);
            L(Black,2,15,32,6,33);
            T(Black,-12,43,-4,48,-15,49);
        }

        void Arm(bool main)
        {
            Vector2 a=main?r.Shoulder:r.OffShoulder, elbow=main?r.Elbow:r.OffElbow, hand=main?r.Grip:r.Free;
            Limb(a,elbow,32);
            if(boss)
            {
                O(Black,0,1,29,12);
                Q(Black,-25,2,23,0,14,34,-15,35);
                O(Black,4,18,22,13);
                O(Deep,1,5,26,12);
                Q(Deep,-22,3,21,2,12,32,-13,33);
                O(Oni,3,16,21,13,6);
                S(Muscle,7,14,14,8,22,17,16,23,4,28);
                S(Deep,1,4,-14,24,-1,22,-4,18,9,13);
                L(0xf76a50,2,19,15,17,21);
                T(Deep,-9,31,-17,24,2,30);
                // Segmented, gold-rimmed shoulder guard.
                Q(Black,-33,-8,-9,-18,33,-7,33,10);
                Q(Black,-34,-9,32,1,37,12,-32,13);
                Q(Iron,-29,-7,-8,-15,29,-5,31,4);
                Q(Charcoal,-31,-5,28,2,34,10,-30,10);
                L(Gold,2,-30,10,34,10,.82f);
                S(Ash,4,2,-29,-7,-8,-21,-2,-9,29,-5);
                for(int i=-2;i<=2;i++)
                {
                    L(Black,2,i*11,8,i*11-2,-3,.6f);
                    O(Gold,i*11+3,7,1.8f,.85f);
                }
            }
            else
            {
                O(Black,0,2,13,11);
                O(Charcoal,0,2,11,10);
                Q(Black,-12,0,12,0,16,28,-16,25);
                Q(Ash,-10,-1,10,-1,13,25,-14,23);
                T(Charcoal,-13,22,-4,3,0,24);
                T(Black,-10,5,-4,21,-7,0);
                T(Charcoal,3,5,14,22,3,17);
                S(Light,2,2,-7,-5,0,-10,7,-4,10,9);
                Q(Black,-16,19,15,22,15,29,-16,26);
                Q(Red,-15,20,14,23,14,26,-14,23);
                L(Ember,1,2,22,14,23);
                Q(Black,-9,24,10,25,7,35,-8,34);
                Q(Skin,-6,27,8,28,5,35,-6,34);
            }
            Limb(elbow,hand,29);
            if(boss)
            {
                O(Black,0,2,16,7);
                Q(Black,-18,2,16,0,12,30,-11,31);
                Q(Charcoal,-12,2,12,1,8,28,-4,26);
                for(int i=0;i<3;i++)
                {
                    int y=7*i;
                    T(Black,-11,y+10,-33+i*4,y-8,6,y+3);
                    L(Ash,2,-24+i*4,y-3,-9,y+6);
                    T(Black,10,y+11,20-i,y-2,4,y+4);
                }
                L(Iron,5,10,3,6,27);
            }
            else
            {
                O(Black,0,0,7,5);
                Q(Black,-7,0,7,0,4,29,-5,29);
                Q(Ash,-4,1,5,1,3,24,-4,24);
                for(int i=0;i<4;i++)
                {
                    int y=i*6;
                    L(Black,4,-7+i*.47f,y,8-i*.5f,y+2,.84f);
                    L(i%3==0?Red:Light,1.5f,-6,y,6,y+2,.7f);
                }
                L(Black,2,4,5,-5,16);
            }
            bool closed=(main && (!boss || f.Move!=Move.Vault || f.Frame<41 || f.Frame>=172)) || r.Key.Bind>.4f;
            if(closed)
            {
                Space(hand);
                b.Right=r.Axis.normalized;
                b.Up=Vector2.Perpendicular(b.Right)*f.Face;
            }
            else
            {
                b.Origin=hand; b.Up.Normalize();
            }
            if(boss) { b.Right*=2.5f; b.Up*=2.6f; }
            O(Black,0,0,7,6.6f);
            Q(Charcoal,-5,1,-4,-4,4,-4,6,2);
            for(int i=0;i<4;i++)
            {
                float x=-4+i*2.8f;
                if(closed) L(boss?Ash:Skin,2.2f,x,4,x+.5f,1,.82f);
                else S(Black,3,2.4f,x,3,x*1.55f,6,x*1.7f,10,x*1.4f-2,10-i*.63f);
            }
            L(boss?Iron:Skin,3,-5,-1,-2,2,.85f);
        }

        void Weapon()
        {
            b.Space(Vector2.zero);
            b.Flash=flash;
            Vector2 n=Vector2.Perpendicular(r.Axis).normalized*f.Face;
            if(!boss)
            {
                Vector2 a=r.Grip, h=a+r.Axis*11, d=r.Tip;
                Vector2 middle=Vector2.Lerp(h,d,.56f)-n*3.4f;
                b.Stroke(h,h+r.Axis*14-n*2,middle,d,6.5f,5.3f,.75f,Ink);
                b.Stroke(h+n*1.45f,h+r.Axis*14-n*.1f,middle+n*1.3f,d,2.3f,2.15f,0,C(0xf2fbff));
                b.Stroke(h-n*2,h+r.Axis*14-n*4,middle-n*2,d,1.1f,1.1f,0,C(Ember));
                b.Line(r.Pommel,h,6,Ink);
                for(int i=-3;i<=1;i++)
                {
                    Vector2 p=a+r.Axis*(i*6);
                    b.Line(p-n*2,p+n*2+r.Axis*3,2,C(Gold));
                }
                b.Line(h-n*8,h+n*8,5.6f,Ink);
                b.Line(h-n*7,h+n*7,3.4f,C(Gold));
                b.Line(h+n*6,h,1.3f,C(Bone),.6f);
                return;
            }
            Vector2 tail=r.Pommel, tip=r.Tip;
            if(f.Move==Move.Vault)
            {
                float visible=f.Frame<41 ? Clamp01((41-f.Frame)/2) : Clamp01((f.Frame-172)/5);
                if(f.Frame>=172) tip=Vector2.Lerp(r.Grip,tip,visible);
                tail=Vector2.Lerp(r.Grip,tail,visible);
                if(visible<.08f) return;
            }
            b.Line(tail,tip,10,Ink);
            b.Line(tail+n*2,tip+n*2,3,C(0x48414a));
            for(int i=-1;i<=1;i+=2)
            {
                b.Origin=i<0?tail:tip;
                b.Right=r.Axis*(-i); b.Up=n;
                Q(Black,12,-10,69,-6,69,7,11,9);
                Q(Wine,14,-7,61,-4,61,4,14,7);
                L(Red,4,19,4,60,2,.5f);
                for(int j=0;j<3;j++)
                {
                    int x=j*6+48;
                    L(Gold,1.7f,x,-6,x+2,6,.7f);
                }
                if(i<0)
                {
                    Q(Black,-7,-17,21,-13,21,14,-7,17);
                    Q(Iron,-3,12,18,11,19,2,-4,3);
                    L(Gold,3,17,-13,17,13);
                    T(Black,3,-10,-16,0,4,12);
                }
                else
                {
                    T(Black,-14,0,28,-11,28,11);
                    T(Ash,-10,0,26,1,25,8);
                    for(int j=-1;j<=1;j+=2)
                    {
                        S(Black,12,8,34,4*j,22,19*j,12,20*j,-3,20*j);
                        L(Gold,2,29,11*j,8,18*j);
                    }
                }
            }
        }
    }
}
