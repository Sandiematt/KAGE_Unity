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
        const int ToeDown = -48, HeelDown = 38;
        readonly float[][] ankleHeight = new float[2][];
        readonly float[] bladeDepth = new float[360];
        float flowerTime, lunge, time, pace;
        bool coiled;
        readonly int headOrder, firstWeaponOrder, fistOrder;
        public Vector2 ThighTurns { get; private set; }

        // Name, centre in the SVG, degrees per second, initial angle, scale of the source bloom.
        static readonly (string name, int x, int y, float speed, float start, float scale)[] Flowers = {
            ("bow",488,357,-60,0,1), ("staff_end",867,895,52,0,1),
            ("blade_top",463,215,-40,23,.625f), ("blade_low",481,286,46,-31,.625f),
            ("blade_big",426,260,28,0,1)
        };

        // Her idle lean in the game, taken out so the painting's own upright stance reads as her neutral
        // (art.js AK_ART_LEAN0; the JS idle spine is upright, the shared Unity stance leans the hips and chest forward).
        static readonly Pose Neutral = PoseLib.Stance();
        static float Lean(Pose p, B b) => p.a[(int)b] - Neutral.a[(int)b];

        Vector2 Art(int x, int y) => map(new Vector2(x,y));
        Vector2 Joint(B b) => rig.transform.InverseTransformPoint(rig.Bone(b).position);

        public AkariMotion(FighterRig rig, Func<Vector2, Vector2> map)
        {
            this.rig = rig;
            this.map = map;
            headOrder = rig.def.parts.Find(p => p.name == "head").order;
            firstWeaponOrder = rig.def.parts.Find(p => p.name == "blade").order;
            fistOrder = rig.def.parts.Find(p => p.name == "fist").order;
            fighter = rig.GetComponentInParent<Fighter>();
            shoulder = Art(688,612); elbow = Art(603,690); grip = Art(642,572); staffSocket = Art(484,365);
            armUnit = ((elbow - shoulder).magnitude + (grip - elbow).magnitude) / 70f;
            hips = Bone(B.Hips,711,880); chest = Bone(B.Chest,735,770); head = Bone(B.Head,785,556);
            Bone(B.LegNU,648,880); Bone(B.LegNL,613,1034); Bone(B.FootN,584,1198);
            Bone(B.LegFU,775,880); Bone(B.LegFL,789,1062); Bone(B.FootF,848,1198);
            ankleHeight[0] = MeasureSole("boot_front", mounts[B.FootN].bind);
            ankleHeight[1] = MeasureSole("boot_back", mounts[B.FootF].bind);
            Bone(B.ArmNU,688,612); Bone(B.ArmNL,603,690); Bone(B.HandN,642,572);
            // The same painted contours are used on both sides. Offset the far shoulder only in the pose.
            Bone(B.ArmFU,688,612); Bone(B.ArmFL,603,690); Bone(B.HandF,642,572);
            staff = Bone(B.Sword,642,572);
            var edge = rig.def.parts.Find(p => p.name == "blade").rimPts;
            for (int degree = 0; degree < bladeDepth.Length; degree++)
            {
                Vector2 down = KMath.Dir(-90f - degree + KMath.Ang(staffSocket - grip));
                foreach (var point in edge)
                    bladeDepth[degree] = Mathf.Max(bladeDepth[degree], Vector2.Dot(point - grip, down));
            }
            foreach (var f in Flowers)
            {
                var bloom = Point(f.name, Art(f.x,f.y));
                blossoms.Add(f.name, bloom);
                bloom.node.localScale = new Vector3(f.scale, f.scale, 1f);
            }
        }

        // Support height for a rolling shoe, sampled from its actual painted toe and heel.
        // The planted sole touches the floor while the ankle stays joined to the greave.
        float[] MeasureSole(string name, Vector2 ankle)
        {
            var boot = rig.def.parts.Find(p => p.name == name);
            var heights = new float[HeelDown - ToeDown + 1];
            for (int degrees = ToeDown; degrees <= HeelDown; degrees++)
            {
                Vector2 axis = KMath.Dir(90f - degrees);
                float low = float.MaxValue;
                foreach (var (points, _) in boot.polys)
                    foreach (var point in points) low = Mathf.Min(low, Vector2.Dot(point - ankle, axis));
                heights[degrees - ToeDown] = -low;
            }
            return heights;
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

        // The coiled shaft passes behind the head, forearm and shoulder plate. Rotate
        // those contiguous paint slots as a group, keeping the shaft above the skirt.
        public int Order(PartDef part)
        {
            int order = part.order;
            if (!coiled || order < headOrder || order > fistOrder) return order;
            return order >= firstWeaponOrder ? headOrder + order - firstWeaponOrder :
                order + fistOrder - firstWeaponOrder + 4;
        }

        public bool Tick(float dt, Vector2 velocity)
        {
            var key = clips.Tick(fighter, dt, velocity.x);
            float want = clips.Attacking ? .32f * Mathf.Cos(key.x * Mathf.Deg2Rad - .8f) : 0f;
            lunge = Mathf.Lerp(lunge, want * Mathf.Rad2Deg, 1f - Mathf.Exp(-40f * dt));
            // Footfalls, breathing, jump tuck and landing compression already reach the shared pose.
            var pose = rig.current;
            time += dt;
            float targetPace = fighter != null && fighter.state == FState.Run ? Mathf.Clamp01(Mathf.Abs(velocity.x) / 4.6f) : 0f;
            pace = Mathf.Lerp(pace, targetPace, 1f - Mathf.Exp(-12f * dt));
            float breath = Mathf.Sin(time * 1.7f) * (1f - pace);
            float roll = Lean(pose, B.Hips) - 2f * pace;
            var displacement = Joint(B.Hips) - rig.def.pivot[(int)B.Hips];
            // Offset the shared crouched guard to the painting's straight-legged neutral.
            // The twice-per-cycle compression already in the gameplay gait drives the bob.
            displacement.y += .030f + .0033f * breath + pace * .45f * (pose.hip.y + .12f);
            hips.Set(hips.bind + displacement, roll - lunge * .25f);
            var nearFoot = FootGoal(B.FootN, Limb.LegN, .24f);
            var farFoot = FootGoal(B.FootF, Limb.LegF, -.26f);
            float drop = Mathf.Max(ContactDrop(B.LegNU,B.LegNL,B.FootN,nearFoot),
                ContactDrop(B.LegFU,B.LegFL,B.FootF,farFoot));
            if (drop > 0f) hips.Set(hips.position - Vector2.up * drop, hips.turn);
            chest.Set(hips.Carry(chest.bind), roll + Lean(pose, B.Chest) - lunge - 5.7f * pace + .69f * breath);
            head.Set(chest.Carry(head.bind), chest.turn + .8f * (Lean(pose, B.Neck) + Lean(pose, B.Head)) + .5f*lunge);

            float near = Leg(B.LegNU,B.LegNL,B.FootN,nearFoot);
            float far = Leg(B.LegFU,B.LegFL,B.FootF,farFoot);
            ThighTurns = new Vector2(near,far) * Mathf.Deg2Rad;

            Vector2 sh = chest.Carry(shoulder);
            Vector2 farShoulder = chest.Carry(Art(702,616));
            float angle = key.x - 90f + (clips.Dragging ? 0f : roll);
            Vector2 centre = sh + KMath.Rot(new Vector2(key.y,-key.z) * armUnit, clips.Dragging ? 0f : roll);
            if (clips.Dragging)
            {
                // The long painted blade and its grip are offset from the JS weapon axis.
                // Lower the two-hand pivot as it trails behind the running shoulder.
                centre.y -= .20f * Mathf.Clamp01((key.x - 180f) / 90f);
            }
            Vector2 axis = KMath.Dir(angle);
            Vector2 goal = GripGoal(sh, farShoulder, centre, axis);
            // The web floor is a background. Flatten a low cut about the reachable grip
            // until the painted cutting edge clears the arena, before solving either elbow.
            float floor = rig.transform.InverseTransformPoint(new Vector2(rig.transform.position.x, rig.groundY)).y;
            if (EdgeY(goal, angle) < floor)
            {
                float safe = angle + Mathf.DeltaAngle(angle, clips.Dragging ? 155f : 32f);
                float low = angle;
                for (int i = 0; i < 10; i++)
                {
                    float mid = (low + safe) * .5f;
                    Vector2 candidate = GripGoal(sh, farShoulder, centre, KMath.Dir(mid));
                    if (EdgeY(candidate, mid) < floor) low = mid;
                    else safe = mid;
                }
                angle = safe;
                axis = KMath.Dir(angle);
                goal = GripGoal(sh, farShoulder, centre, axis);
            }
            float turn = angle - KMath.Ang(staffSocket - grip);
            Vector2 hand = Arm(B.ArmNU,B.ArmNL,B.HandN,sh,goal,turn);
            staff.Set(hand, turn);
            Arm(B.ArmFU,B.ArmFL,B.HandF,farShoulder,hand - axis * (35f * armUnit),turn);

            flowerTime += dt * (1f + Mathf.Min(4f, clips.AngularSpeed * .002f) + (clips.Attacking ? .8f : 0f));
            foreach (var f in Flowers)
            {
                var flower = blossoms[f.name];
                flower.Set(staff.Carry(flower.bind), staff.turn + f.start + Mathf.Repeat(f.speed * flowerTime,360f));
            }
            bool behind = (clips.Attacking || clips.Dragging) && Vector2.Dot(axis,KMath.Dir(roll)) < -.12f;
            bool changed = behind != coiled;
            coiled = behind;
            return changed;
        }

        float EdgeY(Vector2 hand, float angle)
        {
            int i = Mathf.FloorToInt(Mathf.Repeat(angle,360f));
            // The neighbouring degree supports enclose the outline and its narrow rim.
            return hand.y - Mathf.Max(bladeDepth[i], bladeDepth[(i+1)%360]) - .008f;
        }

        Vector2 GripGoal(Vector2 sh, Vector2 farShoulder, Vector2 centre, Vector2 axis)
        {
            Vector2 spacing = axis * (35f * armUnit);
            float upperLength = (elbow - shoulder).magnitude, lowerLength = (grip - elbow).magnitude;
            float reach = upperLength + lowerLength - .001f;
            float minimum = Mathf.Abs(upperLength - lowerLength) + .001f;
            Vector2 goal = centre + axis * (13f * armUnit);
            // In near-hand coordinates the two arm reach discs are centred on sh and
            // farShoulder + spacing. Pick a point in their intersection before solving either arm.
            goal = sh + Vector2.ClampMagnitude(goal - sh, reach);
            Vector2 farCentre = farShoulder + spacing;
            goal = farCentre + Vector2.ClampMagnitude(goal - farCentre, reach);
            // A fully folded arm still has a minimum reach (the forearm is longer).
            // These small inner discs lie wholly inside the other arm's outer reach.
            goal = OutsideElbowFold(goal, sh, minimum, axis);
            goal = OutsideElbowFold(goal, farCentre, minimum, -axis);
            return goal;
        }

        (Vector2 goal, float roll, bool plant) FootGoal(B foot, Limb limb, float neutralX)
        {
            var shoe = mounts[foot];
            Vector2 paintedAnkle = shoe.bind;
            // Read the gait's pre-IK ankle goal. Kage's shorter shins may have already
            // clamped the joint short of this stride. Use Akari's segment lengths to reach it.
            var pose = rig.current;
            Vector2 target = pose.ik[(int)limb] ? pose.target[(int)limb] : Joint(foot);
            Vector2 shift = target - new Vector2(neutralX,.13f);
            shift.x *= 1.12f + .30f * pace;
            shift.y *= 1.28f;
            int side = limb == Limb.LegN ? 0 : 1;
            float roll = pose.hasFootAbs[side] ? Mathf.DeltaAngle(0f, pose.footAbs[side]) : 0f;
            roll = Mathf.Clamp(roll, ToeDown, HeelDown);
            float index = roll - ToeDown;
            int lo = Mathf.FloorToInt(index);
            float support = Mathf.Lerp(ankleHeight[side][lo], ankleHeight[side][Mathf.Min(lo + 1, HeelDown - ToeDown)], index - lo);
            // A blended air-to-land pose can still contain the old aerial ankle height.
            // On ground contact the painted shoe already carries its own toe/heel roll.
            bool landing = fighter != null && fighter.state == FState.Land;
            float ground = fighter != null && (landing || fighter.Grounded)
                ? rig.transform.InverseTransformPoint(new Vector2(rig.transform.position.x, rig.groundY)).y : 0f;
            float lift = landing ? 0f : Mathf.Max(0f, shift.y);
            Vector2 goal = new(paintedAnkle.x + shift.x, ground + support + lift);
            return (goal, roll, lift <= .001f);
        }

        float ContactDrop(B upper, B lower, B foot, (Vector2 goal, float roll, bool plant) plan)
        {
            if (!plan.plant) return 0f;
            // On the first landing tick the shared pose can still have raised hips.
            // Lower the whole painting just enough for both finite length legs to reach.
            float legLength = Vector2.Distance(mounts[upper].bind, mounts[lower].bind)
                + Vector2.Distance(mounts[lower].bind, mounts[foot].bind);
            return hips.Carry(mounts[upper].bind).y - plan.goal.y - legLength + .0002f;
        }

        float Leg(B upper, B lower, B foot, (Vector2 goal, float roll, bool plant) plan)
        {
            var thigh = mounts[upper]; var shin = mounts[lower]; var shoe = mounts[foot];
            Vector2 paintedAnkle = shoe.bind;
            Vector2 h = hips.Carry(thigh.bind);
            Vector2 goal = plan.goal;
            if (plan.plant)
            {
                // Slide the ankle horizontally within reach instead of lifting a planted sole.
                float reach = (shin.bind-thigh.bind).magnitude + (paintedAnkle-shin.bind).magnitude - .00015f;
                float dy = h.y - goal.y;
                float span = Mathf.Sqrt(Mathf.Max(0f, reach * reach - dy * dy));
                goal.x = Mathf.Clamp(goal.x, h.x - span, h.x + span);
            }
            Solve(h,goal,(shin.bind-thigh.bind).magnitude,(paintedAnkle-shin.bind).magnitude,
                false,out var knee,out var ankle);
            thigh.Set(h,KMath.Ang(knee-h) - KMath.Ang(shin.bind-thigh.bind));
            shin.Set(knee,KMath.Ang(ankle-knee) - KMath.Ang(paintedAnkle-shin.bind));
            shoe.Set(ankle, plan.roll);
            return Mathf.DeltaAngle(hips.turn,thigh.turn);
        }

        static Vector2 OutsideElbowFold(Vector2 goal, Vector2 centre, float radius, Vector2 fallback)
        {
            Vector2 offset = goal - centre;
            if (offset.sqrMagnitude >= radius * radius) return goal;
            return centre + radius * (offset.sqrMagnitude < 1e-9f ? fallback : offset.normalized);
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
