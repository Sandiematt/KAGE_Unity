using UnityEngine;
using static UnityEngine.Mathf;
using static InkDuel.Brush;

namespace InkDuel
{
    // Right-facing keys in recording pixels. Hip and soles are relative to the
    // floor. Hand offsets use the shoulder girdle. Lean and twist are independent.
    internal struct Pose
    {
        public Vector2 Hip, Rear, Lead, Grip, Free;
        public float Lean, Blade, Roll, Turn, Head, Bind, Spin, Fold;
        public Pose(float x,float y,float lean,float rear,float lead,
            float hx,float hy,float fx,float fy,float blade,float turn=1,float bind=0)
        {
            Hip=V(x,y); Rear=V(rear,0); Lead=V(lead,0);
            Grip=V(hx,hy); Free=V(fx,fy);
            Lean=lean; Blade=blade; Turn=turn; Bind=bind;
            Roll=Head=Spin=Fold=0;
        }
        public static Pose Mix(Pose a,Pose b,float u)
        {
            float t=SmoothStep(0,1,u);
            return new Pose
            {
                Hip=Vector2.Lerp(a.Hip,b.Hip,t), Rear=Vector2.Lerp(a.Rear,b.Rear,t),
                Lead=Vector2.Lerp(a.Lead,b.Lead,t), Grip=Vector2.Lerp(a.Grip,b.Grip,t),
                Free=Vector2.Lerp(a.Free,b.Free,t), Lean=Lerp(a.Lean,b.Lean,t),
                Blade=Lerp(a.Blade,b.Blade,t), Turn=Lerp(a.Turn,b.Turn,t),
                Roll=Lerp(a.Roll,b.Roll,t), Head=Lerp(a.Head,b.Head,t),
                Bind=Lerp(a.Bind,b.Bind,t), Spin=Lerp(a.Spin,b.Spin,t), Fold=Lerp(a.Fold,b.Fold,t)
            };
        }
    }

    internal static class Poses
    {
        static Pose Collapse(Pose start,float t,bool boss)
        {
            float s=boss ? 1.82f : 1;
            Pose knee=new(-6*s,43*s,32,-52*s,35*s,27*s,-51*s,22*s,-53*s,-16) { Head=-27 };
            Pose fall=new(-16*s,28*s,79,-89*s,-52*s,49*s,-18*s,25*s,-24*s,-3) { Head=-30 };
            return t<9 ? Pose.Mix(start,knee,t/9) : Pose.Mix(knee,fall,(t-10)/10);
        }

        // The ankle stays fixed during contact. At toe-off the heel travels back
        // before the knee swings through. Use distance, not time, to advance it.
        internal static Vector2 Foot(float phase, float cycle,float lift,float stance)
        {
            float u=Repeat(phase+.5f*stance,1);
            float reach=cycle*stance*.5f;
            if (u<stance) return V(reach-cycle*u,0);
            float t=(u-stance)/(1-stance);
            return Cubic(V(-reach,0),V(-reach*1.46f,lift*1.8f),V(reach*.9f,lift*.78f),V(reach,0),t);
        }

        public static Pose Hero(Fighter f,float time)
        {
            float t=f.Frame, breath=Sin(time*.135f);
            Pose idle=new(-3,81+1.4f*breath,8+breath,-24,25,30,-33+breath,40,-5,-37+breath*2,.78f);
            Pose p=idle;
            switch (f.Move)
            {
                case Move.Stride:
                    float run=f.Run, u=f.Gait, swing=Sin(u*PI*2);
                    float bounce=Sin(4*PI*u-PI*.5f);
                    Pose walk=new(0,80+2*bounce,12,-28,28,-13+15*swing,-44,33-15*swing,-20,-39-12*swing);
                    Pose sprint=new(-6,68+5*bounce,43,0,0,-46-14*swing,-19+16*swing,46+15*swing,-5-23*swing,188-15*swing,.7f+.31f*swing);
                    sprint.Head=13;
                    walk.Blade+=360;
                    p=Pose.Mix(walk,sprint,run);
                    p.Rear=Foot(u,f.Cycle,Lerp(18,57,run),f.Stance);
                    p.Lead=Foot(u+.5f,f.Cycle,Lerp(18,57,run),f.Stance);
                    break;
                case Move.Jump:
                    Pose up=new(0,77,17,-39,20,-24,26,41,-14,165,.48f) { Rear=V(-35,11),Lead=V(18,46), Head=9 };
                    Pose apex=new(1,74,23,-37,13,-44,9,49,-3,187,.72f) { Rear=V(-38,38),Lead=V(16,27) };
                    Pose drop=new(0,68,32,-49,25,-47,-10,47,14,205,.93f) { Rear=V(-44,31),Lead=V(30,3) };
                    p=f.Lift>0 ? Pose.Mix(up,apex,(22-f.Lift)/22) : Pose.Mix(apex,drop,-f.Lift/20);
                    break;
                case Move.Guard:
                    float recoil=Sin(f.Flinch*PI/8);
                    p=new(-8-recoil*7,66-6*recoil,13-18*recoil,-37,35,32,-14,24,-26,67+recoil*12,.45f,1);
                    break;
                case Move.Roll:
                    Pose push=new(11,48,56,-51,36,-43,-5,31,-27,179,.5f);
                    Pose dive=new(2,72,70,-35,19,-27,-13,21,-26,176,-.56f)
                        { Rear=V(-46,30),Lead=V(19,57),Head=-21,Roll=-37,Fold=.45f };
                    Pose ball=new(0,77,31,-18,12,12,-42,22,-31,138,-1)
                        { Rear=V(-15,53),Lead=V(20,66),Roll=-164,Head=-28,Fold=1 };
                    Pose kick=new(4,70,24,-37,35,-22,-32,20,-36,165,.33f)
                        { Rear=V(-36,44),Lead=V(29,20),Roll=-301,Head=-16,Fold=.7f };
                    Pose outStep=new(12,51,44,-52,41,-40,-21,42,-11,183) { Roll=-360 };
                    p=t<3 ? Pose.Mix(push,dive,t/3) : t<7 ? Pose.Mix(dive,ball,(t-3)/4) :
                        t<10.5f ? Pose.Mix(ball,kick,(t-7)/3.5f) : t<13 ? Pose.Mix(kick,outStep,(t-10.5f)/2.5f) :
                        Pose.Mix(outStep,new Pose(-2,73,15,-34,32,-22,-40,35,-15,212,.81f),(t-13)/3);
                    if(t>=13) p.Roll=-360;
                    break;
                case Move.Cut:
                    Pose draw=new(-14,69,-14,-36,30,-38,29,33,-21,156,.87f) { Lead=V(29,14) };
                    Pose overhead=new(-4,78,1,-43,39,-2,51,27,-21,102,.3f) { Lead=V(38,9) };
                    Pose contact=new(10,66,24,-54,47,55,7,-23,-1,3,-.63f);
                    Pose reach=new(15,56,36,-59,46,41,-27,-45,14,-32,-.91f) { Head=12 };
                    Pose pull=new(5,66,19,-43,36,27,-38,5,-26,-36,.18f);
                    p=t<2.1f ? draw : t<3.25f ? Pose.Mix(draw,overhead,(t-2.1f)/1.15f) :
                        t<4.5f ? Pose.Mix(overhead,contact,(t-3.25f)/1.25f) :
                        t<7 ? Pose.Mix(contact,reach,(t-4.5f)/2.5f) :
                        t<10 ? Pose.Mix(reach,pull,(t-7)/3) : Pose.Mix(pull,idle,(t-10)/4);
                    break;
                case Move.ReturnCut:
                    Pose low=new(-5,54,29,-44,43,-7,-41,39,1,-55,-.72f);
                    Pose across=new(9,66,21,-51,42,52,-5,4,-39,4,-.42f);
                    Pose snap=new(11,78,-5,-54,39,19,48,9,-34,85,.8f);
                    Pose open=new(4,74,-19,-47,38,-33,37,36,-25,156,1.04f) { Head=-9 };
                    p=t<2.6f ? low : t<4 ? Pose.Mix(low,across,(t-2.6f)/1.4f) :
                        t<5.6f ? Pose.Mix(across,snap,(t-4)/1.6f) :
                        t<10 ? Pose.Mix(snap,open,(t-5.6f)/4.4f) : Pose.Mix(open,idle,(t-10)/6);
                    break;
                case Move.RisingCut:
                    Pose wind=new(-18,55,22,-42,43,-31,-29,-21,-34,-171,.71f,1);
                    Pose load=new(-21,50,32,-44,47,9,-37,3,-31,-67,.07f,1);
                    Pose rise=new(8,65,17,-54,43,46,-14,33,-17,-9,-.39f,1);
                    Pose finish=new(8,83,-9,-38,35,25,45,17,39,70,.51f,1);
                    Pose stretch=new(0,75,-19,-41,36,-11,50,-8,35,111,.86f,1);
                    p=t<4.5f ? wind : t<6.5f ? Pose.Mix(wind,load,(t-4.5f)/2) :
                        t<7.5f ? Pose.Mix(load,rise,t-6.5f) : t<9 ? Pose.Mix(rise,finish,(t-7.5f)/1.5f) :
                        t<15 ? Pose.Mix(finish,stretch,(t-10)/5) : Pose.Mix(stretch,idle,(t-15)/7);
                    break;
                case Move.AirSpin:
                    float phase=PI*(.92f-2*SmoothStep(0,1,(t-1)/12));
                    float c=Cos(phase),s=Sin(phase);
                    p=new(0,75,16,0,0,51*c,10*s,-49*c,-11*s,0,-c)
                    {
                        Lead=V(21*c,38-10*s),Rear=V(-27*c,29+14*s),Spin=phase,Head=6
                    };
                    break;
                case Move.Recoil:
                    Pose hit=new(-14,69,-42,-37,32,-39,-13,52,9,-58,.45f)
                        { Head=24,Lead=V(33,18) };
                    Pose catchStep=new(-8,54,20,-43,30,22,-42,18,-34,-14,.61f);
                    p=t<8 ? Pose.Mix(hit,catchStep,(t-2)/6) : Pose.Mix(catchStep,idle,(t-8)/6);
                    break;
                case Move.Down: return Collapse(idle,t,false);
            }
            if (!f.Airborne)
            {
                float compress=Sin(f.Landing*PI/5);
                p.Hip.y-=compress*15;
                p.Lean+=compress*12;
            }
            return p;
        }

        public static Pose Boss(Fighter f,float time)
        {
            float t=f.Frame, s=Sin(time*.105f);
            Pose idle=new(5*s,110+4*s,5+2*s,-105,103,-132,62+4*s,85,34-7*s,-24+2*s,.9f);
            Pose p=idle;
            switch (f.Move)
            {
                case Move.Stride:
                    float u=f.Gait;
                    p.Hip+=V(7*Sin(2*PI*u),8-7*Cos(4*PI*u));
                    p.Lean=14+3*Sin(2*PI*u);
                    p.Lead=Foot(u+.5f,f.Cycle,38,f.Stance)+V(68,0);
                    p.Rear=Foot(u,f.Cycle,34,f.Stance)-V(68,0);
                    p.Grip.y+=10*Sin(u*PI*2);
                    p.Free+=V(9,-23-12*Cos(u*PI*2));
                    break;
                case Move.Rush:
                    Pose wind=new(-30,80,-16,-116,99,-116,29,44,53,-8);
                    Pose launch=new(16,86,41,-127,92,-143,64,134,21,-3,-.36f);
                    Pose drive=new(5,76,66,-121,78,-148,-13,136,-24,2,-.9f) { Rear=V(-124,55),Head=23 };
                    Pose brake=new(32,75,49,-108,120,-86,102,102,-92,-26,.21f);
                    p=t<14 ? Pose.Mix(idle,wind,t/10) : t<18 ? Pose.Mix(wind,launch,(t-14)/4) :
                        t<27 ? Pose.Mix(launch,drive,(t-18)/2) : t<34 ? Pose.Mix(drive,brake,(t-27)/7) :
                        Pose.Mix(brake,idle,(t-38)/10);
                    break;
                case Move.Hammer:
                    Pose lift=new(-23,123,-12,-111,93,-101,90,27,76,13,.97f,.7f);
                    Pose high=new(-22,133,-26,-112,95,-70,109,42,97,27,.69f,1) { Lead=V(94,23) };
                    Pose pivot=new(-4,117,3,-119,110,1,127,96,77,9,.29f,1);
                    Pose smash=new(14,95,40,-123,112,66,3,105,-58,-32,-.64f,1);
                    Pose land=new(21,79,53,-114,122,43,-27,111,-87,-44,-.84f,1);
                    Pose drag=new(7,92,30,-101,114,3,-68,73,-60,-19,.33f,.7f);
                    p=t<10 ? Pose.Mix(idle,lift,t/10) : t<19 ? Pose.Mix(lift,high,(t-10)/7) :
                        t<21 ? Pose.Mix(high,pivot,(t-19)/2) : t<22.5f ? Pose.Mix(pivot,smash,(t-21)/1.5f) :
                        t<28 ? Pose.Mix(smash,land,(t-22.5f)/2.5f) :
                        t<37 ? Pose.Mix(land,drag,(t-28)/9) : Pose.Mix(drag,idle,(t-37)/9);
                    break;
                case Move.Vault:
                    p=Vault(t,idle);
                    break;
                case Move.Recoil:
                    Pose stagger=new(-22,93,-24,-118,94,-126,-21,104,67,16,.43f) { Head=19 };
                    p=Pose.Mix(stagger,idle,(t-6)/12);
                    break;
                case Move.Down: return Collapse(idle,t,true);
            }
            p.Lean-=10*Sin(PI*f.Flinch/10);
            p.Head+=1.45f*f.Flinch;
            return p;
        }

        static Pose Vault(float t,Pose idle)
        {
            Pose crouch=new(21,86,32,-103,106,-120,58,94,-98,-27);
            Pose brace=new(-8,111,12,-106,112,-104,123,2,57,-51,.89f,1);
            Pose haul=new(6,127,24,-107,112,-8,129,39,55,-68,.43f,1);
            Pose plant=new(15,93,72,-89,94,125,73,117,-58,-87,-.45f,1)
                { Rear=V(-85,76),Head=27 };
            if(t<3) return crouch;
            if(t<25) return Pose.Mix(crouch,brace,(t-3)/8);
            if(t<29.5f) return Pose.Mix(brace,haul,(t-25)/4.5f);
            if(t<38) return Pose.Mix(haul,plant,(t-29.5f)/2.3f);
            Pose tuck=new(0,60,10,0,0,-51,-94,65,-94,0,1)
                { Lead=V(-14,18),Rear=V(16,21),Fold=1,Roll=-360 };
            if(t<60)
            {
                Pose inverted=new(0,106,14,0,0,37,83,86,17,0,-.66f)
                    { Lead=V(67,58),Rear=V(-76,21),Roll=-171,Head=-14 };
                Pose fold=new(0,87,26,0,0,-69,-2,64,-47,0,.52f)
                    { Lead=V(41,60),Rear=V(-38,43),Roll=-294,Fold=.54f };
                if(t<45)
                {
                    Pose swing=Pose.Mix(plant,inverted,(t-38)/7);
                    swing.Bind=1-SmoothStep(0,1,(t-40)/4);
                    return swing;
                }
                return t<51 ? Pose.Mix(inverted,fold,(t-45)/6) : Pose.Mix(fold,tuck,(t-51)/9);
            }
            if(t<172)
            {
                float curl=SmoothStep(0,1,(t-80)/7);
                tuck.Lean+=42*curl;
                tuck.Head=-13-31*curl;
                tuck.Grip=Vector2.Lerp(tuck.Grip,V(-65,-78),curl);
                tuck.Free=Vector2.Lerp(tuck.Free,V(69,-78),curl);
                tuck.Roll=-360-45*Max(0,t-84);
                // Re-entry completes eleven revolutions on frame 172. Unfold
                // the knees only after the silhouette comes around upright.
                if(t>169)
                {
                    Pose land=new(30,72,53,-119,121,-96,98,94,-88,-18,.38f);
                    float roll=tuck.Roll;
                    tuck=Pose.Mix(tuck,land,(t-169)/3);
                    tuck.Roll=roll;
                }
                return tuck;
            }
            Pose impact=new(30,72,53,-119,121,-96,98,94,-88,-18,.38f);
            return Pose.Mix(impact,idle,(t-183)/18);
        }
    }
}
