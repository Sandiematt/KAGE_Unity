using UnityEngine;
using static UnityEngine.Mathf;
using static InkDuel.Brush;

namespace InkDuel
{
    // Each chain is integrated on the same clock as the joint solver. Pull towards
    // the local rest tangent, then constrain length from the sewn end to the tip.
    internal sealed class Streamer
    {
        public readonly Vector2[] Points = new Vector2[10];
        readonly Vector2[] velocity = new Vector2[10];

        public void Pull(Vector2 start,Vector2 rest,float length,float phase,float drag,bool reset)
        {
            Points[0]=start;
            Vector2 normal=Vector2.Perpendicular(rest);
            float step=length/(Points.Length-1);
            for(int i=1;i<Points.Length;i++)
            {
                Vector2 old=Points[i];
                float u=i/(float)(Points.Length-1);
                float wave=Sin(phase-u*6.5f)+.36f*Sin(1.47f*phase-u*9);
                Vector2 goal=Points[i-1]+step*(rest+normal*(wave*(.18f+.32f*u)));
                Vector2 next=reset ? goal : old+velocity[i]*drag+(goal-old)*(.24f-u*.115f);
                Points[i]=Points[i-1]+(next-Points[i-1]).normalized*step;
                velocity[i]=reset ? Vector2.zero : Vector2.ClampMagnitude(Points[i]-old,7);
            }
        }
    }

    internal struct Sweep
    {
        public Vector2 Hand, Tip;
        public float Time, Depth;
        public Move Move;
    }

    internal sealed class Skeleton
    {
        public Vector2 Hip, Chest, Neck, Head, Shoulder, OffShoulder, Elbow, OffElbow;
        public Vector2 Grip, Free, Axis, Tip, Pommel, RearHip, LeadHip, RearKnee, LeadKnee;
        public Vector2 Rear, Lead, RearAnkle, LeadAnkle;
        public float BodyAngle, HeadAngle, SeatAngle, RearAngle, LeadAngle;
        public Pose Key;
        public readonly Streamer Mane=new(), Lock=new(), Scarf=new(), Tail=new(), Coat=new(), Panel=new();
        public readonly Sweep[] History=new Sweep[26];
        public int Cursor;
        public Sweep Trace(int age) => History[(Cursor+History.Length-age)%History.Length];
        Pose source;
        Move state;
        bool init;
        float lastX, blend, elapsed;
        Vector2 flip, plant;
        int face;

        Vector2 Local(Vector2 v) => Hip+Rot(v,Key.Roll)*flip;

        // Analytic two-link solve. Pole controls projected depth. A small bend
        // through the screen prevents the knee or elbow snapping at full reach.
        static Vector2 Bend(Vector2 a, Vector2 b, float upper,float lower,float pole)
        {
            Vector2 d=b-a;
            float len=Max(.01f,d.magnitude);
            float along=Clamp((len*len+upper*upper-lower*lower)/(2*len),.18f*len,.84f*len);
            float altitude=Sqrt(Max(0,upper*upper-along*along));
            return a+(d*along+Vector2.Perpendicular(d)*(altitude*pole))/len;
        }

        public void Solve(Fighter f,float time)
        {
            bool boss=f.Boss, changed=state!=f.Move, turn=face!=f.Face;
            float t=f.Frame, dx=f.X-lastX;
            bool reset=!init || Abs(dx)>70 || turn;
            lastX=f.X;
            face=f.Face;
            flip=V(face,1);
            if(f.Move==Move.Stride)
            {
                if(changed) f.Gait=boss?.15f:.17f;
                f.Run=MoveTowards(f.Run,InverseLerp(5,12,Abs(f.Speed)),.095f);
                f.Gait=Repeat(f.Gait+face*dx/f.Cycle,1);
            }
            else f.Run=MoveTowards(f.Run,0,.09f);
            Pose target=boss ? Poses.Boss(f,time) : Poses.Hero(f,time);
            if(changed || turn)
            {
                source=Key;
                if(turn)
                {
                    // The old supporting sole becomes the other foot in a pivot.
                    (source.Rear,source.Lead)=(source.Lead*V(-1,1),source.Rear*V(-1,1));
                    source.Hip.x=-source.Hip.x;
                    source.Grip.x=-source.Grip.x;
                    source.Free.x=-source.Free.x;
                    source.Blade=180-source.Blade;
                    source.Roll=-source.Roll;
                    source.Lean=-source.Lean;
                    source.Turn=-source.Turn;
                }
                source.Roll=target.Roll+DeltaAngle(target.Roll,source.Roll);
                source.Blade=target.Blade+DeltaAngle(target.Blade,source.Blade);
                blend=f.Move switch
                {
                    Move.Guard or Move.Recoil => 1.5f,
                    Move.Cut or Move.ReturnCut or Move.Roll => 2.25f,
                    Move.RisingCut => 3.75f,
                    Move.Ready or Move.Stride => boss ? 6 : 3.6f,
                    _ => 3
                };
                // There is no outgoing pose on the first solve. Leave the
                // transition finished so the next tick stays in the idle pose.
                elapsed=!init ? blend : changed ? t : 0;
                state=f.Move;
            }
            elapsed+=Duel.Step;
            Key=init && elapsed<blend ? Pose.Mix(source,target,elapsed/blend) : target;
            init=true;
            Hip=V(f.X,f.Y)+Key.Hip*flip;
            if(state==Move.Vault && t>=80 && t<172)
            {
                float curl=SmoothStep(0,1,(t-80)/7)*SmoothStep(0,1,(172-t)/3);
                // Turn around the center of mass, not around the pelvis.
                Hip+=curl*(V(0,31)-Dir(90+Key.Roll-Key.Lean)*flip*41);
            }
            BodyAngle=Key.Roll-Key.Lean;
            HeadAngle=BodyAngle+Key.Head+.42f*Key.Lean;
            SeatAngle=Key.Roll-.17f*Key.Lean;
            Vector2 up=Dir(90+BodyAngle)*flip, side=Dir(BodyAngle)*flip;
            Chest=Hip+up*(boss?83:39);
            Neck=Chest+up*(boss?20:10);
            Head=Neck+Dir(90+HeadAngle)*flip*(boss?23:13)+side*(boss?11:3);
            Vector2 spread=side*(Key.Turn*(boss?43:12))+up*((Key.Turn-1)*(boss?5:2));
            Shoulder=Chest-spread;
            OffShoulder=Chest+spread;
            Vector2 hipWidth=Dir(SeatAngle)*flip*(boss?29:8)*(.68f+.32f*Key.Turn);
            RearHip=Hip-hipWidth;
            LeadHip=Hip+hipWidth;
            Legs(f,dx,reset||changed);
            Arms(f);
            float wind=time*.243f;
            Vector2 back=-side;
            Mane.Pull(Head+up*8,(back-up*.34f).normalized,boss?84:56,wind,.74f,reset);
            Lock.Pull(Head,(back-up*.81f).normalized,boss?68:48,wind+.86f,.79f,reset);
            Scarf.Pull(Neck, (back-up*.65f).normalized,boss?74:92,wind+2,.73f,reset);
            Tail.Pull(Neck,(back-up*.057f).normalized,boss?59:78,wind+1,.71f,reset);
            Vector2 down=Dir(SeatAngle-90)*flip;
            Coat.Pull(Hip-hipWidth,(down-side*(.67f+f.Run*.99f)).normalized,boss?69:73,wind+3,.69f,reset);
            Panel.Pull(Hip+hipWidth*.4f,(down-side*(.19f+f.Run*.7f)).normalized,boss?53:62,wind+5,.62f,reset);

            Cursor=(Cursor+1)%History.Length;
            History[Cursor]=new Sweep { Hand=Grip,Tip=Tip,Time=time,
                Depth=Sin(Key.Spin),Move=Painting(f)?state:Move.Ready };
        }

        static bool Painting(Fighter f) => f.Move switch
        {
            Move.Cut => f.Frame>=2.75f && f.Frame<7.25f,
            Move.ReturnCut => f.Frame>=2.75f && f.Frame<7.5f,
            Move.RisingCut => f.Frame>=6 && f.Frame<10,
            Move.AirSpin => f.Frame>=2.75f && f.Frame<12,
            Move.Hammer => f.Frame>=19 && f.Frame<25,
            _ => false
        };

        void Legs(Fighter f,float dx,bool reset)
        {
            bool boss=f.Boss;
            float t=f.Frame;
            Vector2 rear=Local(Key.Rear-Key.Hip), lead=Local(Key.Lead-Key.Hip);
            // On the ground, keep the weight-bearing foot in world space.
            // During a lunge the front sole lands first and the back foot follows.
            if(!reset && !f.Airborne && Key.Fold==0 && Abs(Key.Roll%360)<.1f)
            {
                if(state==Move.Stride && elapsed>=blend)
                {
                    if(Key.Rear.y==0 && Rear.y<1 && Abs(rear.x-Rear.x)<12) rear.x=Rear.x;
                    if(Key.Lead.y==0 && Lead.y<1 && Abs(lead.x-Lead.x)<12) lead.x=Lead.x;
                }
                if(state==Move.Cut || state==Move.ReturnCut || state==Move.RisingCut || state==Move.Hammer)
                {
                    float push=state==Move.Hammer?19:state==Move.RisingCut?6:3;
                    float u=t-push;
                    if(u<1 && Abs(Rear.x-rear.x)<40) rear.x=Rear.x;
                    if(u>=1 && u<5.5f) rear.y+=Sin((u-1)*PI/4.5f)*(boss?16:10);
                    if(u>=1.5f && u<5 && Abs(Lead.x-lead.x)<39) lead.x=Lead.x;
                }
                if(state==Move.Ready && Abs(dx)>.1f) rear.x=MoveTowards(Rear.x,rear.x,1.5f);
                if(state==Move.Roll && t>=13 && Abs(Lead.x-lead.x)<27)
                {
                    lead.x=Lead.x;
                    rear.y=Sin((t-13)*PI/3)*9;
                }
            }
            Rear=rear; Lead=lead;
            float ankle=boss?12:7;
            RearAngle=Key.Roll-56*Clamp01(Key.Rear.y/36);
            LeadAngle=Key.Roll-41*Clamp01(Key.Lead.y/50);
            RearAnkle=Rear+Dir(90+RearAngle)*flip*ankle;
            LeadAnkle=Lead+Dir(90+LeadAngle)*flip*ankle;
            float fold=Key.Fold;
            float backPole=boss?-.72f:Lerp(.34f,.94f,f.Run);
            RearKnee=Bend(RearHip,RearAnkle,boss?84:44,boss?73:40,face*backPole);
            LeadKnee=Bend(LeadHip,LeadAnkle,boss?84:44,boss?73:40,face*.92f);
            if(boss && fold>0)
            {
                RearKnee=Vector2.Lerp(RearKnee,Local(V(-87,-26)),fold);
                LeadKnee=Vector2.Lerp(LeadKnee,Local(V(87,-26)),fold);
            }
        }

        void Arms(Fighter f)
        {
            bool boss=f.Boss;
            float t=f.Frame;
            float upper=boss?78:29, lower=boss?75:28;
            Vector2 offset=Rot(Key.Grip,Key.Roll)*flip;
            Grip=Shoulder+Vector2.ClampMagnitude(Chest+offset-Shoulder,upper+lower-1);
            Axis=Dir(Key.Blade+Key.Roll)*flip;
            if(state==Move.AirSpin)
            {
                float weight=SmoothStep(0,1,t/3);
                Axis=Vector2.Lerp(Axis,V(face*Cos(Key.Spin),.34f*Sin(Key.Spin)),weight);
            }
            float reach=boss?225:96;
            // Intersect both arm reach discs before locking the palms to one shaft.
            float spacing=boss?94:-12;
            if(Key.Bind>0)
            {
                Vector2 center=OffShoulder-Axis*spacing;
                Vector2 adjusted=center+Vector2.ClampMagnitude(Grip-center,upper+lower-2);
                Grip=Vector2.Lerp(Grip,adjusted,Key.Bind);
            }
            if(state==Move.Vault && t>=31 && t<41)
            {
                if(t<31.25f) plant=V(Grip.x+57*face,0);
                Vector2 aim=plant-Grip;
                Axis=aim.normalized;
                reach=aim.magnitude;
            }
            // Slide the shaft through the hands as the spearhead touches snow.
            if(boss && Axis.y<0) reach=Min(reach,Max(0,Grip.y/-Axis.y));
            if(!boss && Axis.y<0 && Grip.y+Axis.y*reach<1)
            {
                float y=Clamp((1-Grip.y)/reach,-1,0);
                // When the sword passes through vertical near the ground, the
                // wrist turns it in depth. Preserve projected X through zero.
                float x=Sign(Axis.x)*Sqrt(1-y*y);
                if(!f.Cutting || (state==Move.RisingCut && t<6.75f))
                    x=Lerp(Axis.x,x,SmoothStep(0,1,Abs(Axis.x)));
                Axis=V(x,y);
            }
            Tip=Grip+Axis*reach;
            Pommel=Grip-Axis*(boss?334-reach:23);
            Free=OffShoulder+Vector2.ClampMagnitude(Chest+Rot(Key.Free,Key.Roll)*flip-OffShoulder,upper+lower-1);
            if(boss) spacing=Min(spacing,reach*.8f);
            Free=Vector2.Lerp(Free,Grip+Axis*spacing,Key.Bind);
            float elbow=boss?.82f:-.86f;
            if(boss && state==Move.Hammer) elbow=Lerp(.82f,-.7f,SmoothStep(0,1,(t-18)/4));
            // Both elbows flare outward in the seated pose.
            if(boss) elbow=Lerp(elbow,-1,Key.Fold);
            Elbow=Bend(Shoulder,Grip,upper,lower,face*elbow);
            OffElbow=Bend(OffShoulder,Free,upper,lower,-face*Lerp(.86f,-1,boss?Key.Fold:0));
        }

        // Sample both the outer edge and the interior of the 1/120 s swept
        // blade against overlapping circles along the opponent's spine.
        public bool Touches(Skeleton other,float radius,out Vector2 point)
        {
            Sweep previous=Trace(1);
            float best=float.MaxValue;
            point=Vector2.zero;
            for(int i=0;i<=2;i++)
            {
                Vector2 a=Vector2.Lerp(previous.Hand,Grip,i*.5f);
                Vector2 axis=Vector2.Lerp(previous.Tip,Tip,i*.5f)-a;
                for(int j=0;j<(other.state==Move.Guard?9:4);j++)
                {
                    Vector2 target=j<4 ? Vector2.Lerp(other.Hip,other.Head,j/3f) :
                        Vector2.Lerp(other.Grip,other.Tip,(j-4)*.25f);
                    float u=Clamp01(Vector2.Dot(target-a,axis)/Max(.01f,axis.sqrMagnitude));
                    Vector2 hit=a+axis*u;
                    float d=(hit-target).sqrMagnitude;
                    if(d>=best) continue;
                    point=hit;
                    best=d;
                }
            }
            return best<=radius*radius;
        }
    }
}
