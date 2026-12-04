using UnityEngine;

namespace Kage
{
    /// <summary>64-akari-rig's drawing clips. Keys are time, staff angle from down, and shoulder offset.</summary>
    internal sealed class AkariScythe
    {
        readonly struct Key
        {
            public readonly float time;
            public readonly Vector3 pose;
            public readonly Vector4 curve;
            public Key(float t, float angle, float x, float y, Vector4 curve = default)
            {
                time = t; pose = new Vector3(angle,x,y); this.curve = curve;
            }
        }

        static readonly Vector4 Linear = new(0,0,1,1), Coil = new(.3f,1.45f,.5f,1),
            Release = new(.7f,0,1,.6f), Brake = new(.1f,.7f,.3f,1), Recoil = new(.3f,0,.3f,1);
        static readonly Key[] Idle = { new(0,142,13,5), new(1.2f,149,14,3), new(2.4f,142,13,5) };
        static readonly Key[] Ready = { new(0,170,10,-2), new(.2f,280,-4,-14,Coil), new(.5f,276,-3,-13) };
        static readonly Key[] Raise = { new(0,170,10,-2), new(.16f,228,2,-20,new Vector4(.3f,1.4f,.5f,1)) };
        static readonly Key[] Low = { new(0,140,13,5), new(.3f,38,10,16) };
        static readonly Key[] Sweep = { new(0,280,-4,-14), new(.02f,178,14,-12,Release), new(.045f,88,28,0,Linear),
            new(.085f,28,24,12,Linear), new(.13f,-12,18,17,Brake), new(.36f,22,16,13,Recoil) };
        static readonly Key[] Rising = { new(0,22,16,13), new(.025f,52,26,8,Release), new(.06f,142,22,-8,Linear),
            new(.1f,226,8,-18,Linear), new(.15f,252,4,-21,Brake), new(.34f,232,6,-17,Recoil) };
        static readonly Key[] Chop = { new(0,228,2,-20), new(.025f,190,12,-16,Release), new(.05f,108,26,-4,Linear),
            new(.085f,38,24,12,Linear), new(.12f,2,18,19,Brake), new(.32f,26,16,15,Recoil) };
        static readonly Key[] Thrust = { new(0,140,2,-2), new(.04f,92,36,-3,new Vector4(.2f,.9f,.3f,1)), new(.22f,100,24,0) };
        static readonly Key[] Hurt = { new(0,150,8,2), new(.16f,168,2,8) };
        static readonly Key[] Block = { new(0,150,13,2), new(.12f,172,18,-6) };
        static readonly Key[] Drag = { new(0,150,10,2), new(.14f,300,-6,8) };

        Key[] clip = Idle;
        Vector3 pose = Idle[0].pose, from = Idle[0].pose;
        float time, clipTime, fade = 1f;
        public bool Dragging => clip == Drag;
        public bool Attacking { get; private set; }
        public float AngularSpeed { get; private set; }

        public Vector3 Tick(Fighter f, float dt, float horizontalSpeed)
        {
            time += dt;
            float t = time % 2.4f;
            Key[] next = Idle;
            Attacking = f != null && f.IsAttacking && f.move.hits.Count > 0;
            bool swing = false;
            if (f != null && (f.state is FState.Hitstun or FState.Launched or FState.Thrown || f.IsGuarding || f.state == FState.Blockstun))
            {
                next = f.state is FState.Hitstun or FState.Launched or FState.Thrown ? Hurt : Block;
                Attacking = false;
            }
            else if (Attacking)
            {
                var hit = f.move.hits[0];
                foreach (var h in f.move.hits) if (h.from <= f.moveFrame + 2 && h.from > hit.from) hit = h;
                t = (f.moveFrame - hit.from) / 60f + .045f;
                swing = t >= 0f;
                // a blow with no strike vector of its own (the katana set's) is drawn by the cut it is: Rising Moon rises, Kage Cleave
                // chops, Poised Fang thrusts, the rest sweep
                var vector = hit.strikeVector != StrikeVector.Auto ? hit.strikeVector : f.move.id switch
                {
                    "risingMoon" => StrikeVector.Upward,
                    "cleave" => StrikeVector.HighOverhead,
                    "tameCut" => StrikeVector.Thrust,
                    _ => StrikeVector.Mid
                };
                next = vector switch
                {
                    StrikeVector.Thrust => swing ? Thrust : Low,
                    StrikeVector.HighOverhead => swing ? Chop : Raise,
                    StrikeVector.Upward => swing ? Rising : Low,
                    _ => swing ? Sweep : Ready
                };
                if (!swing) t = f.moveFrame / 60f;
            }
            else if (f != null)
            {
                if (f.state == FState.Dash || Mathf.Abs(horizontalSpeed) > (float)Rules.JsUnits.PxToMetres(700) ||
                    (f.IsAttacking && f.move.hits.Count == 0 && f.move.noPushFrom >= 0)) next = Drag;
            }

            if (next != clip) { from = pose; fade = 0f; clipTime = 0f; clip = next; }
            if (next == Drag || next == Hurt || next == Block) t = clipTime;
            clipTime += dt;
            fade = Mathf.Min(1f,fade + dt / (swing ? .035f : next == Idle ? .26f : .10f));
            Vector3 target = Sample(next,t);
            if (!swing) target.x = from.x + Mathf.DeltaAngle(from.x,target.x);
            float previous = pose.x;
            pose = Vector3.LerpUnclamped(from,target,fade*fade*(3f-2f*fade));
            AngularSpeed = Mathf.Abs(Mathf.DeltaAngle(previous,pose.x)) / Mathf.Max(.0001f,dt);
            return pose;
        }

        static Vector3 Sample(Key[] keys, float t)
        {
            int i = 1;
            for (; i < keys.Length-1 && t > keys[i].time; i++) { }
            var a = keys[i-1]; var b = keys[i];
            float x = Mathf.InverseLerp(a.time,b.time,t);
            var c = b.curve == default ? new Vector4(.42f,0,.58f,1) : b.curve;
            float u = x;
            for (int step = 0; step < 6; step++)
            {
                float v = 1f-u;
                float dx = 3f*v*v*c.x + 6f*v*u*(c.z-c.x) + 3f*u*u*(1f-c.z);
                if (dx < .00001f) break;
                u = Mathf.Clamp01(u-(Bezier(c.x,c.z,u)-x)/dx);
            }
            return Vector3.LerpUnclamped(a.pose,b.pose,Bezier(c.y,c.w,u));
        }

        static float Bezier(float a, float b, float u)
        {
            float v = 1f-u;
            return 3f*v*v*u*a + 3f*v*u*u*b + u*u*u;
        }
    }
}
