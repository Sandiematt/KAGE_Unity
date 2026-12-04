using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>Art-space FK and two-bone IK. The twenty gameplay transforms are inputs only.</summary>
    internal sealed class AkariMotion : IPaintedPose
    {
        sealed class MountPoint
        {
            public Transform node;
            public Vector2 bind, position;
            public float turn;

            public Vector2 Carry(Vector2 point) => position + KMath.Rot(point - bind, turn);
            public void Set(Vector2 at, float degrees)
            {
                position = at;
                turn = degrees;
                node.SetLocalPositionAndRotation(at, Quaternion.Euler(0, 0, degrees));
            }
        }

        readonly FighterRig rig;
        readonly Fighter fighter;
        readonly Func<Vector2, Vector2> map;
        readonly Dictionary<B, MountPoint> mounts = new();
        readonly Dictionary<string, MountPoint> blossoms = new();
        readonly AkariScythe clips = new();
        readonly MountPoint hips, chest, head, staff;
        readonly Vector2 shoulder, elbow, grip, staffSocket;
        readonly float armUnit;
        float flowerTime, lunge;
        public Vector2 ThighTurns { get; private set; }

        // Name, centre in the SVG, degrees per second, initial angle, scale of the source bloom.
        static readonly (string name, int x, int y, float speed, float start, float scale)[] Flowers = {
            ("bow",488,357,-60,0,1), ("staff_end",867,895,52,0,1),
            ("blade_top",463,215,-40,23,.625f), ("blade_low",481,286,46,-31,.625f),
            ("blade_big",426,260,28,0,1)
        };

        Vector2 Art(int x, int y) => map(new Vector2(x,y));
        Vector2 Joint(B b) => rig.transform.InverseTransformPoint(rig.Bone(b).position);

        public AkariMotion(FighterRig rig, Func<Vector2, Vector2> map)
        {
            this.rig = rig;
            this.map = map;
            fighter = rig.GetComponentInParent<Fighter>();
            shoulder = Art(688,612); elbow = Art(603,690); grip = Art(642,572); staffSocket = Art(484,365);
            armUnit = ((elbow - shoulder).magnitude + (grip - elbow).magnitude) / 70f;
            hips = Bone(B.Hips,711,880); chest = Bone(B.Chest,735,770); head = Bone(B.Head,785,556);
            Bone(B.LegNU,648,880); Bone(B.LegNL,612,1060);
            Bone(B.LegFU,775,880); Bone(B.LegFL,820,1100);
            Bone(B.ArmNU,688,612); Bone(B.ArmNL,603,690); Bone(B.HandN,642,572);
            // The same painted contours are used on both sides. Offset the far shoulder only in the pose.
            Bone(B.ArmFU,688,612); Bone(B.ArmFL,603,690); Bone(B.HandF,642,572);
            staff = Bone(B.Sword,642,572);
            foreach (var f in Flowers)
            {
                var bloom = Point(f.name, Art(f.x,f.y));
                blossoms.Add(f.name, bloom);
                bloom.node.localScale = new Vector3(f.scale, f.scale, 1f);
            }
        }

        MountPoint Bone(B bone, int x, int y) => mounts[bone] = Point(bone.ToString(), Art(x,y));
        MountPoint Point(string name, Vector2 bind)
        {
            var node = new GameObject("Paint_" + name).transform;
            node.SetParent(rig.transform, false);
            var mount = new MountPoint { node = node, bind = bind };
            mount.Set(bind, 0);
            return mount;
        }

        public Transform Mount(PartDef part, out Vector2 paintedPivot)
        {
            if (blossoms.TryGetValue(part.name, out var flower))
            {
                paintedPivot = part.name is "blade_low" or "blade_top" ? Art(426,260) : flower.bind;
                return flower.node;
            }
            var mount = mounts[part.bone];
            paintedPivot = mount.bind;
            return mount.node;
        }

        public void Tick(float dt)
        {
            var key = clips.Tick(fighter, dt);
            float want = clips.Attacking ? .32f * Mathf.Cos(key.x * Mathf.Deg2Rad - .8f) : 0f;
            lunge = Mathf.Lerp(lunge, want * Mathf.Rad2Deg, 1f - Mathf.Exp(-40f * dt));
            // Footfalls, breathing, jump tuck and landing compression already reach the shared pose.
            var pose = rig.current;
            float roll = pose.a[(int)B.Hips];
            var displacement = Joint(B.Hips) - rig.def.pivot[(int)B.Hips];
            hips.Set(hips.bind + displacement, roll - lunge * .25f);
            chest.Set(hips.Carry(chest.bind), roll + pose.a[(int)B.Chest] - lunge);
            head.Set(chest.Carry(head.bind), chest.turn + .8f * (pose.a[(int)B.Neck] + pose.a[(int)B.Head]) + .5f*lunge);

            float near = Leg(B.LegNU,B.LegNL,B.FootN,Art(560,1262),.24f);
            float far = Leg(B.LegFU,B.LegFL,B.FootF,Art(858,1262),-.26f);
            ThighTurns = new Vector2(near,far) * Mathf.Deg2Rad;

            float angle = key.x - 90f + roll;
            Vector2 axis = KMath.Dir(angle);
            float turn = angle - KMath.Ang(staffSocket - grip);
            Vector2 sh = chest.Carry(shoulder);
            Vector2 centre = sh + KMath.Rot(new Vector2(key.y,-key.z) * armUnit, roll);
            // The front fist is the scythe origin. Solve the far arm to a second point on that same shaft.
            Vector2 hand = Arm(B.ArmNU,B.ArmNL,B.HandN,sh,centre + axis * (13f * armUnit),turn);
            staff.Set(hand, turn);
            Arm(B.ArmFU,B.ArmFL,B.HandF,chest.Carry(Art(702,616)),hand - axis * (35f * armUnit),turn);

            flowerTime += dt * (1f + Mathf.Min(4f, clips.AngularSpeed * .002f) + (clips.Attacking ? .8f : 0f));
            foreach (var f in Flowers)
            {
                var flower = blossoms[f.name];
                flower.Set(staff.Carry(flower.bind), staff.turn + f.start + Mathf.Repeat(f.speed * flowerTime,360f));
            }
        }

        float Leg(B upper, B lower, B foot, Vector2 paintedAnkle, float neutralX)
        {
            var thigh = mounts[upper]; var shin = mounts[lower];
            Vector2 h = hips.Carry(thigh.bind);
            Vector2 goal = paintedAnkle + Joint(foot) - new Vector2(neutralX,.13f);
            Solve(h,goal,(shin.bind-thigh.bind).magnitude,(paintedAnkle-shin.bind).magnitude,
                false,out var knee,out var ankle);
            thigh.Set(h,KMath.Ang(knee-h) - KMath.Ang(shin.bind-thigh.bind));
            shin.Set(knee,KMath.Ang(ankle-knee) - KMath.Ang(paintedAnkle-shin.bind));
            return Mathf.DeltaAngle(hips.turn,thigh.turn);
        }

        Vector2 Arm(B upper, B lower, B fist, Vector2 sh, Vector2 target, float turn)
        {
            Solve(sh,target,(elbow-shoulder).magnitude,(grip-elbow).magnitude,true,out var el,out var ha);
            mounts[upper].Set(sh,KMath.Ang(el-sh) - KMath.Ang(elbow-shoulder));
            mounts[lower].Set(el,KMath.Ang(ha-el) - KMath.Ang(grip-elbow));
            mounts[fist].Set(ha,turn);
            return ha;
        }

        // Fixed lengths even for an out-of-reach goal. Elbows hang down, knees bend forward.
        static void Solve(Vector2 start, Vector2 goal, float a, float b, bool arm, out Vector2 joint, out Vector2 end)
        {
            Vector2 delta = goal - start;
            Vector2 u = delta.sqrMagnitude > 1e-10f ? delta.normalized : Vector2.down;
            float d = Mathf.Clamp(delta.magnitude, Mathf.Abs(a-b)+.0001f, a+b-.0001f);
            end = start + d*u;
            float along = (a*a + d*d - b*b) / (2f*d);
            Vector2 n = new(-u.y,u.x);
            if (arm ? n.y > 0f : n.x < 0f) n = -n;
            joint = start + along*u + Mathf.Sqrt(Mathf.Max(0f,a*a-along*along))*n;
        }
    }
}
