using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>Retargets gameplay joints to the painted side profile, solves the boot contacts,
    /// and seats each articulated fan in its hand throughout the cut.</summary>
    internal sealed class AkariMotion : IPaintedPose, IAkariFanPainting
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
            public void Shift(Vector2 by) => Set(position + by, turn);
        }

        /// <summary>One fan: its mounts and the springs that carry it.</summary>
        sealed class Fan
        {
            public readonly bool near;
            public Transform root, hang, pivot;
            public readonly Transform[] pleats = new Transform[AkariFans.Pleats];
            public readonly Transform[] guards = new Transform[2];
            public Vector2 hand, handVel;       // the fist (its grip) as sprung (rig space)
            public float angle, angleVel;       // the fan's centre line (rig degrees, 0 forward, 90 up)
            public float open = .8f, openVel;   // 0 folded shut .. 1 spread to OpenSpread
            public float roll = 1f, rollVel;    // the wrist's turn: 1 the fan's face to the camera, 0 edge on
            public float dodge, dodgeVel;       // degrees her wrist turns the leaf off her face
            public float drawn, spread;         // this frame's drawn angle (after the wrist and the floor) and degrees between the guards
            public Vector2 goal;                // this frame's targets
            public float angleGoal, openGoal, rollGoal;
            public int floorSide;               // which way a fan meeting the floor turns level, kept while it touches
            public Vector2 gripAt;              // where the fist closes this frame (rig space)
            public bool primed;
            public Fan(bool near) { this.near = near; }
        }

        /// <summary>The wrist's solve: the forearm's and the fist's turns and where the wrist is.</summary>
        struct ArmPose
        {
            public float fore, fist;
            public Vector2 wrist;
        }

        /// <summary>A stance of the fans between blows: the fist from the painted shoulder (arm reaches), the fan's angle, its spread and the wrist's turn.</summary>
        readonly AkariStances stances = new();
        bool rearTurnedOut = true;

        /// <summary>The closest the two fists come (bind units): a hand that would meet the other is moved back and up behind it.</summary>
        const float MinGap = .14f;
        /// <summary>How far the leaves keep from the floor, and how shut a fan folds against it.</summary>
        const float Clear = .012f, FoldSpread = .38f * AkariFans.OpenSpread;
        /// <summary>The soft end of the wrist's reach (degrees).</summary>
        const float Knee = 15f;
        // the far hand's pieces in front of her body (orders): its forearm, fan and fist just over the torso, the near arm moved up past them
        const int FarFrontFore = 92, FarFrontFan = 93, FarFrontFist = FarFrontFan + AkariFans.Pieces, NearShift = 32;

        readonly FighterRig rig;
        readonly Fighter fighter;
        readonly Func<Vector2, Vector2> map;
        readonly Transform paint;
        readonly Dictionary<B, MountPoint> mounts = new();
        readonly Fan[] fans = { new(false), new(true) };
        readonly MountPoint hips, chest, head;
        readonly MountPoint[] body;
        readonly Vector2 shoulder, farShoulderBind, elbow, wrist, grip, handOff, fanPivot, face;
        readonly float upperLen, foreLen, upperBind, foreBind, reach, fanAxis, faceRadius;
        float wristLo, wristHi;
        const int ToeDown = -48, HeelDown = 38;
        readonly float[][] ankleHeight = new float[2][];
        readonly List<(MountPoint mount, Vector2[] points)> hull = new();
        readonly float[] neutralAbs = new float[(int)B.COUNT];
        float stance, time, pace, calm, follow, twist, twistVel, lunge, lungeVel, rag;
        bool farFront;
        int parries;
        FState lastState;
        public Vector2 ThighTurns { get; private set; }


        // Her idle lean in the game, taken out so the painting's own upright stance reads as her neutral
        // (art.js AK_ART_LEAN0; the JS idle spine is upright, the shared Unity stance leans the hips and chest forward).
        static readonly Pose Neutral = PoseLib.Stance();
        static float Lean(Pose p, B b) => p.a[(int)b] - Neutral.a[(int)b];

        Vector2 Art(float x, float y) => map(new Vector2(x, y));
        Vector2 Local(Vector2 world) => rig.transform.InverseTransformPoint(world);
        Vector2 Joint(B b) => Local(rig.Bone(b).position);

        public AkariMotion(FighterRig rig, SvgRigData cut)
        {
            this.rig = rig;
            map = SvgRig.Map(rig.def, cut, new[] { "trunk" }, Akari.Id);
            fighter = rig.GetComponentInParent<Fighter>();
            paint = new GameObject("Paint").transform;
            paint.SetParent(rig.transform, false);
            // the painted joints: the shoulder under the pauldron's rim (so a raised arm turns beneath it), the elbow, the wrist where the
            // cuff meets the hand (the fist turns there) and the grip; the far arm is the same painting from a shoulder further back
            shoulder = Art(714, 598); farShoulderBind = Art(744, 604); elbow = Art(603, 690); wrist = Art(617, 599); grip = Art(642, 572);
            upperLen = (elbow - shoulder).magnitude;
            foreLen = (wrist - elbow).magnitude;
            handOff = grip - wrist;
            upperBind = KMath.Ang(elbow - shoulder);
            foreBind = KMath.Ang(wrist - elbow);
            reach = upperLen + foreLen + handOff.magnitude;
            // the painted fist closes on a handle running down to the scythe's socket: the fan's sticks lie along it, the pivot just under the fist
            fanAxis = KMath.Ang(Art(492, 365) - grip);
            fanPivot = Art(653.5f, 594f);
            face = Art(712, 482);
            faceRadius = (Art(46, 0) - Art(0, 0)).magnitude;
            hips = Bone(B.Hips, 711, 880); chest = Bone(B.Chest, 735, 770); head = Bone(B.Head, 785, 556);
            // The two cuts reuse the same thigh and shin artwork. Read their joint positions
            // through each segment's own map, just as SvgRig.Build does for its outlines.
            void LegBind(B thigh, B shin, B shoe)
            {
                var upper = cut.parts.Find(p => p.bone == thigh);
                var lower = cut.parts.Find(p => p.bone == shin);
                var thighMap = SvgRig.Map(rig.def, cut, upper.map, upper.name);
                var shinMap = SvgRig.Map(rig.def, cut, lower.map, lower.name);
                Bone(thigh, thighMap(new Vector2(648, 880)));
                Bone(shin, shinMap(new Vector2(613, 1034)));
                Bone(shoe, shinMap(new Vector2(584, 1198)));
            }
            LegBind(B.LegNU, B.LegNL, B.FootN);
            LegBind(B.LegFU, B.LegFL, B.FootF);
            ankleHeight[0] = MeasureSole("boot_front", mounts[B.FootN].bind);
            ankleHeight[1] = MeasureSole("boot_back", mounts[B.FootF].bind);
            Bone(B.ArmNU, 714, 598); Bone(B.ArmNL, 603, 690); Bone(B.HandN, 617, 599);
            // The same painted contours are used on both sides. Offset the far shoulder only in the pose.
            Bone(B.ArmFU, 714, 598); Bone(B.ArmFL, 603, 690); Bone(B.HandF, 617, 599);
            body = new[] { hips, chest, head, mounts[B.LegNU], mounts[B.LegNL], mounts[B.FootN], mounts[B.LegFU], mounts[B.LegFL], mounts[B.FootF] };
            WristLimits();
            foreach (var part in rig.def.parts) Hull(part);
            for (int i = 1; i < (int)B.COUNT; i++) neutralAbs[i] = neutralAbs[(int)rig.def.parent[i]] + Neutral.a[i];
            foreach (var fan in fans) BuildFan(fan);
            // both arms and both fans in their hands before the first frame: never at the paint root, never both on one arm
            Step(0f, Vector2.zero, Neutral, true);
        }

        void BuildFan(Fan fan)
        {
            string side = fan.near ? AkariFans.Near : AkariFans.Far;
            Transform Node(string name, Transform parent)
            {
                var t = new GameObject("Paint_" + side + "_" + name).transform;
                t.SetParent(parent, false);
                return t;
            }
            fan.root = Node("root", paint);
            fan.hang = Node("hang", paint);
            fan.pivot = Node("pivot", fan.root);
            for (int i = 0; i < fan.pleats.Length; i++) fan.pleats[i] = Node("pleat" + i, fan.root);
            for (int i = 0; i < 2; i++) fan.guards[i] = Node("guard" + i, fan.root);
        }

        /// <summary>
        /// How far the fist turns off the forearm's line at the wrist: from the painted grip, as far as the grip, the pivot and the knot stay
        /// clear of the forearm and no further than a wrist bends (degrees, rig space).
        /// </summary>
        void WristLimits()
        {
            Vector2 knot = fanPivot + KMath.Rot(AkariFans.Knot, fanAxis);
            Vector2 back = (elbow - wrist).normalized;
            bool Folds(float rel)
            {
                foreach (var (p, r) in new[] { (grip, .012f), (knot, .02f), (fanPivot, .012f) })
                {
                    Vector2 v = KMath.Rot(p - wrist, rel);
                    float along = Vector2.Dot(v, back), across = Mathf.Abs(v.x * back.y - v.y * back.x);
                    if (along > 0f && along < foreLen && across < .026f + r) return true;
                }
                return false;
            }
            int hi = 0, lo = 0;
            while (hi < 180 && !Folds(hi + 1)) hi++;
            while (lo > -180 && !Folds(lo - 1)) lo--;
            wristHi = Mathf.Min(hi - 4f, 55f);
            wristLo = Mathf.Max(lo + 4f, -120f);
        }

        /// <summary>The fist's turn off the forearm, held within the wrist's reach and eased into its ends.</summary>
        float WristBend(float rel)
        {
            // unwrap about the middle of the arc a wrist can't reach, so a turn past it goes to the nearer end
            float mid = (wristHi + wristLo + 360f) * .5f;
            rel = Mathf.Repeat(rel - mid, 360f) + mid - 360f;
            float lo = wristLo + Knee, hi = wristHi - Knee;
            if (rel > hi) return hi + Knee * Tanh((rel - hi) / Knee);
            if (rel < lo) return lo - Knee * Tanh((lo - rel) / Knee);
            return rel;
        }

        static float Tanh(float x) { float e = Mathf.Exp(-2f * Mathf.Abs(x)); return Mathf.Sign(x) * (1f - e) / (1f + e); }

        float ClampWrist(float fore, float fist) => fore + Mathf.Clamp(Mathf.DeltaAngle(fore, fist), wristLo, wristHi);

        // A few extreme points of each rigid painted piece of the body, to keep a fallen painting above the floor.
        void Hull(PartDef part)
        {
            if (part.soft != SoftKind.None || part.polys == null || AkariFans.Parse(part.name, out _, out _, out _)) return;
            if (!mounts.TryGetValue(part.bone, out var mount) || Array.IndexOf(body, mount) < 0) return;
            var extreme = new Vector2[8];
            var best = new float[8];
            for (int i = 0; i < 8; i++) best[i] = float.MinValue;
            foreach (var (points, _) in part.polys)
                foreach (var p in points)
                    for (int i = 0; i < 8; i++)
                    {
                        float d = Vector2.Dot(p, KMath.Dir(45f * i));
                        if (d > best[i]) { best[i] = d; extreme[i] = p; }
                    }
            hull.Add((mount, extreme));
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

        MountPoint Bone(B bone, int x, int y) => Bone(bone, Art(x, y));

        MountPoint Bone(B bone, Vector2 bind)
        {
            var node = new GameObject("Paint_" + bone).transform;
            node.SetParent(paint, false);
            var mount = new MountPoint { node = node, bind = bind };
            mount.Set(mount.bind, 0);
            return mounts[bone] = mount;
        }

        public Transform Mount(PartDef part, out Vector2 paintedPivot)
        {
            if (AkariFans.Parse(part.name, out bool near, out var piece, out int index))
            {
                var fan = fans[near ? 1 : 0];
                paintedPivot = Vector2.zero;   // fan pieces are drawn in fan space: the pivot (or a hanging's knot) at the origin
                return piece switch
                {
                    AkariFans.Piece.Hanging => fan.hang,
                    AkariFans.Piece.Guard => fan.guards[Mathf.Clamp(index, 0, 1)],
                    AkariFans.Piece.Pleat => fan.pleats[Mathf.Clamp(index, 0, AkariFans.Pleats - 1)],
                    _ => fan.pivot,
                };
            }
            var mount = mounts[part.bone];
            paintedPivot = mount.bind;
            return mount.node;
        }

        /// <summary>The far forearm, fist and fan pass in front of the torso during a forward backhand cut.</summary>
        public int Order(PartDef part)
        {
            if (!farFront) return part.order;
            if (AkariFans.Parse(part.name, out bool near, out _, out _))
                return near ? part.order + NearShift : FarFrontFan + part.order - AkariPartSet.FarFanSlot * 4;
            return part.name switch
            {
                "fore_far" => FarFrontFore,
                "fist_far" => FarFrontFist,
                "arm_up" or "pauldron" or "fore" or "fist" => part.order + NearShift,
                _ => part.order,
            };
        }

        /// <summary>Unturns the painting for the rig's cloth, hangings and rims (true), and turns it back (false).</summary>

        public bool Tick(float dt, Vector2 velocity) => dt > 0f && Step(dt, velocity, rig.current, false);

        bool Step(float dt, Vector2 velocity, Pose pose, bool prime)
        {
            var f = fighter;
            time += dt;
            FState state = f != null ? f.state : FState.Idle;
            bool fallen = f != null && f.FallBody(B.Hips) != null;
            rag = prime ? (fallen ? 1f : 0f) : Mathf.MoveTowards(rag, fallen ? 1f : 0f, dt * 7f);
            // a portrait or a story actor takes the applied pose's own hands, unless they share one hilt (the shared stance's grip)
            bool blow = f == null ? !pose.grip
                : f.IsAttacking || rag > 0f || state is FState.Ultimate or FState.Thrown or FState.Launched or FState.Down or FState.KO;
            // the stance gives way to the blow at once, and comes back over a quarter second as the blow recovers
            follow = prime ? 0f : Mathf.MoveTowards(follow, blow ? 1f : 0f, dt * (blow ? 30f : 4.5f));
            bool rest = state is FState.Idle or FState.Intro or FState.Victory && (f == null || !f.IsGuarding);
            calm = Mathf.Lerp(calm, rest ? 1f - follow : 0f, 1f - Mathf.Exp(-3f * dt));

            var hold = stances.Select(f, state, velocity);
            stance = prime ? hold.width : Mathf.MoveTowards(stance, hold.width, dt * 5f);

            // ---------------------------------------------------------------- body
            float targetPace = state == FState.Run ? Mathf.Clamp01(Mathf.Abs(velocity.x) / 4.6f) : 0f;
            pace = Mathf.Lerp(pace, targetPace, 1f - Mathf.Exp(-12f * dt));
            float breath = Mathf.Sin(time * 1.7f) * (1f - pace);
            float lean = Lean(pose, B.Hips) - 2f * pace;
            // the dancer's weight shift at rest: her hips drift out over the front foot and back
            float shift = Mathf.Sin(time * 1.05f) * calm;
            // her weight into the cut: drawn back in the wind-up, thrown forward through the blow, overshooting and given back in the recovery
            Spring(ref lunge, ref lungeVel, LungeGoal(f), 6f, .55f, dt);
            var displacement = Joint(B.Hips) - rig.def.pivot[(int)B.Hips];
            // Offset the shared crouched guard to the painting's straight-legged neutral.
            // The twice-per-cycle compression already in the gameplay gait drives the bob.
            displacement.y += .030f + .0033f * breath + pace * .45f * (pose.hip.y + .12f);
            if (state is FState.Idle or FState.Attack or FState.Blockstun or FState.Crouch)
                displacement.y -= .14f * (1f - stance);
            displacement.x += .016f * shift + .023f * stance;
            hips.Set(hips.bind + displacement, lean + 1.4f * shift - .3f * lunge);
            var nearFoot = FootGoal(B.FootN, Limb.LegN, .24f, pose);
            var farFoot = FootGoal(B.FootF, Limb.LegF, -.26f, pose);
            float drop = rag > 0f ? 0f : Mathf.Max(ContactDrop(B.LegNU, B.LegNL, B.FootN, nearFoot),
                ContactDrop(B.LegFU, B.LegFL, B.FootF, farFoot));
            if (drop > 0f) hips.Set(hips.position - Vector2.up * drop, hips.turn);
            chest.Set(hips.Carry(chest.bind), lean + Lean(pose, B.Chest) - 4f * stance - 5.7f * pace + .69f * breath + twist - 2f * shift - lunge);
            head.Set(chest.Carry(head.bind), chest.turn + .8f * (Lean(pose, B.Neck) + Lean(pose, B.Head)) - .5f * twist + .5f * lunge
                + 1.6f * shift + 2.2f * calm * Mathf.Sin(time * .63f));
            Leg(B.LegNU, B.LegNL, B.FootN, nearFoot);
            Leg(B.LegFU, B.LegFL, B.FootF, farFoot);
            float floor = Floor();
            if (rag > 0f) Fallen(rag, floor);
            ThighTurns = new Vector2(Mathf.DeltaAngle(hips.turn, mounts[B.LegNU].turn), Mathf.DeltaAngle(hips.turn, mounts[B.LegFU].turn)) * Mathf.Deg2Rad;

            // ---------------------------------------------------------------- the fans
            bool parried = f != null && f.ParriesMade > parries;
            if (f != null) parries = f.ParriesMade;
            bool struck = state != lastState && state is FState.Blockstun or FState.Hitstun;
            lastState = state;
            foreach (var fan in fans) Goals(fan, fan.near ? hold.near : hold.far, f, velocity);
            // the two fists never meet: the far one gives way back and up, behind the near one, its fan tipped up
            Vector2 gap = fans[0].goal - fans[1].goal;
            if (gap.magnitude < MinGap)
            {
                float short_ = 1f - gap.magnitude / MinGap;
                fans[0].goal = fans[1].goal + (gap + new Vector2(-.04f, .06f)).normalized * MinGap;
                fans[0].angleGoal += 18f * short_;
            }

            Vector2 faceAt = head.Carry(face);
            float torque = 0f;
            foreach (var fan in fans)
            {
                if (!fan.primed)
                {
                    fan.primed = true;
                    fan.hand = fan.goal; fan.angle = fan.angleGoal; fan.open = fan.openGoal; fan.roll = fan.rollGoal;
                }
                if (struck)
                {
                    // a blow taken on the fans (or the body) knocks both wrists back; they swing through and recover
                    fan.handVel += new Vector2(-1.6f, .5f);
                    fan.angleVel += fan.near ? 520f : -380f;
                }
                if (parried)
                {
                    // a parry: both fans snap fully open and flick, the near one through a half turn
                    fan.openVel += 9f;
                    fan.angleVel += fan.near ? 900f : -600f;
                    fan.rollVel -= 6f;
                }

                float stiff = Mathf.Lerp(5.5f, 15f, follow);
                Spring(ref fan.hand, ref fan.handVel, fan.goal, stiff, .58f, dt);
                fan.angle = SpringAngle(fan.angle, ref fan.angleVel, fan.angleGoal, Mathf.Lerp(4.2f, 12f, follow), .44f, dt);
                Spring(ref fan.open, ref fan.openVel, fan.openGoal, 7.5f, .52f, dt);
                fan.open = Mathf.Clamp(fan.open, 0f, 1.07f);
                Spring(ref fan.roll, ref fan.rollVel, fan.rollGoal, 6.5f, .6f, dt);
                fan.roll = Mathf.Clamp(fan.roll, -1f, 1f);
                torque += fan.angleVel;
                Draw(fan, floor, faceAt, dt, prime);
            }
            // the fans' torque turns the chest (never the hips: the skirt and coat seams hang from them) and the chest gives it back
            Spring(ref twist, ref twistVel, Mathf.Clamp(.0028f * torque, -5f, 5f), 5f, .5f, dt);

            bool farCut = f != null && f.IsAttacking && AkariStances.Trailing(f, false);
            bool past = fans[0].gripAt.x > chest.position.x + (farFront ? -.02f : .03f);
            bool front = farCut && past;
            if (front == farFront) return false;
            farFront = front;
            return true;
        }

        /// <summary>This frame's stance and blow targets of one fan.</summary>
        void Goals(Fan fan, AkariFanHold h, Fighter f, Vector2 velocity)
        {
            Vector2 sh = Shoulder(fan);
            int side = fan.near ? 1 : 0;
            // the stance: swayed by breath and gait, with the wrist held steady
            float sway = Mathf.Sin(time * 1.3f + side * 1.6f);
            Vector2 stanceHand = sh + KMath.Rot(h.at * reach, .6f * chest.turn) + new Vector2(0f, .012f * sway * (1f - pace));
            float stanceAngle = h.angle + 5f * sway * calm + 7f * Mathf.Sin(time * 8.2f + side * Mathf.PI) * Mathf.Clamp01(Mathf.Abs(velocity.x) / 2f) * (1f - pace);
            float stanceOpen = h.open + .05f * Mathf.Sin(time * 2.3f + side) * calm;
            float stanceRoll = h.roll;

            // the blow: the gameplay hand, measured from its shoulder in arm reaches, and its blade's line
            fan.goal = stanceHand;
            fan.angleGoal = stanceAngle; fan.openGoal = stanceOpen; fan.rollGoal = stanceRoll;
            if (follow > 0f)
            {
                B shoulderBone = fan.near ? B.ArmNU : B.ArmFU;
                Vector2 fistLocal = fan.near ? rig.def.fistLocal : rig.def.BindLocal(B.Sword);
                Vector2 hiddenFist = Local(rig.World(fan.near ? B.HandN : B.HandF, fistLocal));
                float hiddenReach = fan.near
                    ? rig.def.Len(B.ArmNU, B.ArmNL) + rig.def.Len(B.ArmNL, B.HandN) + fistLocal.magnitude
                    : rig.def.Len(B.ArmFU, B.ArmFL) + rig.def.Len(B.ArmFL, B.HandF) + fistLocal.magnitude;
                Vector2 blowHand = sh + (hiddenFist - Joint(shoulderBone)) * (reach / Mathf.Max(.01f, hiddenReach));
                float blowAngle = BladeAngle(fan.near);
                float blowOpen = AkariStances.BlowOpen(f, fan.near, out float blowRoll);
                fan.goal = Vector2.Lerp(stanceHand, blowHand, follow);
                fan.angleGoal = stanceAngle + Mathf.DeltaAngle(stanceAngle, blowAngle) * follow;
                fan.openGoal = Mathf.Lerp(stanceOpen, blowOpen, follow);
                fan.rollGoal = Mathf.Lerp(stanceRoll, blowRoll, follow);
            }
        }

        Vector2 Shoulder(Fan fan) => chest.Carry(fan.near ? shoulder : farShoulderBind);

        /// <summary>
        /// Solves the arm to the fist and draws its fan: the leaf turned off her face, then kept off the floor (folded first, smoothly with
        /// how far it would sink, then turned level at the wrist toward the side it already leans, and last the fist lifted).
        /// </summary>
        void Draw(Fan fan, float floor, Vector2 faceAt, float dt, bool prime)
        {
            var (upper, lower, fistBone) = fan.near ? (B.ArmNU, B.ArmNL, B.HandN) : (B.ArmFU, B.ArmFL, B.HandF);
            var fist = mounts[fistBone];
            Vector2 sh = Shoulder(fan);
            float open = Mathf.Lerp(AkariFans.ShutSpread, AkariFans.OpenSpread, fan.open);
            float lift = 0f;
            for (int pass = 0; pass < 2; pass++)
            {
                var arm = Arm(upper, lower, fistBone, sh, fan.hand + Vector2.up * lift, fan.angle + fan.dodge - fanAxis);
                fan.drawn = arm.fist + fanAxis;
                fan.spread = open;
                Vector2 pivotAt = fist.Carry(fanPivot);
                if (pass == 0)
                {
                    float clear = FaceTurn(faceAt, pivotAt, fan.drawn - fan.dodge, open);
                    if (prime) fan.dodge = clear;
                    else fan.dodge = SpringAngle(fan.dodge, ref fan.dodgeVel, clear, 7f, .7f, dt);
                }
                float depth = floor + Clear - Lowest(pivotAt, fan.drawn, open, fan.roll);
                if (depth <= 0f)
                {
                    if (depth < -.01f) fan.floorSide = 0;
                    break;
                }
                fan.spread = Mathf.Lerp(open, Mathf.Min(open, FoldSpread), Mathf.SmoothStep(0f, 1f, depth / .06f));
                if (Lowest(pivotAt, fan.drawn, fan.spread, fan.roll) < floor + Clear)
                {
                    if (fan.floorSide == 0) fan.floorSide = Mathf.Cos(fan.drawn * Mathf.Deg2Rad) >= 0f ? 1 : -1;
                    float level = fan.floorSide > 0 ? 12f : 168f;
                    float lo = arm.fist, hi = ClampWrist(arm.fore, arm.fist + Mathf.DeltaAngle(fan.drawn, level));
                    for (int i = 0; i < 10; i++)
                    {
                        float mid = (lo + hi) * .5f;
                        fist.Set(arm.wrist, mid);
                        if (Lowest(fist.Carry(fanPivot), mid + fanAxis, fan.spread, fan.roll) < floor + Clear) lo = mid;
                        else hi = mid;
                    }
                    fist.Set(arm.wrist, hi);
                    fan.drawn = hi + fanAxis;
                }
                // still on the floor at the end of the wrist's turn: the fist rises (never off a fallen body's arm)
                float rest = floor + Clear - Lowest(fist.Carry(fanPivot), fan.drawn, fan.spread, fan.roll);
                if (rest <= 0f || rag > .5f) break;
                lift += rest + .002f;
            }
            Place(fan, fist.Carry(fanPivot));
            fan.gripAt = fist.Carry(grip);
        }

        /// <summary>
        /// The arm to a grip at <paramref name="target"/> with the fist turned <paramref name="desired"/> degrees: the elbow hangs, the wrist
        /// goes where the turned hand puts the grip on the target, and the fist turns at the wrist within its reach (three passes settle it).
        /// </summary>
        ArmPose Arm(B upper, B lower, B fist, Vector2 sh, Vector2 target, float desired)
        {
            float fistTurn = desired;
            Vector2 el = default, wr = default;
            float foreTurn = 0f;
            for (int i = 0; i < 3; i++)
            {
                Solve(sh, target - KMath.Rot(handOff, fistTurn), upperLen, foreLen, true, out el, out wr);
                foreTurn = KMath.Ang(wr - el) - foreBind;
                fistTurn = foreTurn + WristBend(Mathf.DeltaAngle(foreTurn, desired));
            }
            mounts[upper].Set(sh, KMath.Ang(el - sh) - upperBind);
            mounts[lower].Set(el, foreTurn);
            mounts[fist].Set(wr, fistTurn);
            return new ArmPose { fore = foreTurn, fist = fistTurn, wrist = wr };
        }

        /// <summary>The degrees that turn a leaf off her face (the nearer way round), 0 when it already clears.</summary>
        float FaceTurn(Vector2 faceAt, Vector2 pivotAt, float drawn, float spread)
        {
            Vector2 rel = faceAt - pivotAt;
            float d = rel.magnitude;
            if (d < .06f || d > AkariFans.Radius * 1.12f + faceRadius) return 0f;
            float half = spread * .5f + Mathf.Asin(Mathf.Clamp01(faceRadius / d)) * Mathf.Rad2Deg;
            float off = Mathf.DeltaAngle(drawn, KMath.Ang(rel));
            if (Mathf.Abs(off) >= half) return 0f;
            return off > 0f ? off - half : off + half;
        }

        /// <summary>Lays the fan's pieces out: the pleats spread evenly between the guards, each narrowed as the fan folds; the wrist's turn foreshortens the lot.</summary>
        void Place(Fan fan, Vector2 pivotAt)
        {
            float roll = Mathf.Abs(fan.roll) < .12f ? (fan.roll < 0f ? -.12f : .12f) : fan.roll;
            fan.root.SetLocalPositionAndRotation(pivotAt, Quaternion.Euler(0f, 0f, fan.drawn));
            fan.root.localScale = new Vector3(1f, roll, 1f);
            float half = fan.spread * .5f, width = fan.spread / AkariFans.Pleats;
            float narrow = Mathf.Clamp(width / AkariFans.PleatWidth, .2f, 1.08f);
            for (int i = 0; i < fan.pleats.Length; i++)
            {
                fan.pleats[i].localRotation = Quaternion.Euler(0f, 0f, -half + (i + .5f) * width);
                fan.pleats[i].localScale = new Vector3(1f, narrow, 1f);
            }
            fan.guards[0].localRotation = Quaternion.Euler(0f, 0f, -half);
            fan.guards[1].localRotation = Quaternion.Euler(0f, 0f, half);
            // the hangings from the knot at the pommel, just past the fist: they hang down and take only a little of the wrist's turn
            Vector2 knot = pivotAt + KMath.Rot(AkariFans.Knot, fan.drawn);
            fan.hang.SetLocalPositionAndRotation(knot, Quaternion.Euler(0f, 0f, .12f * Mathf.DeltaAngle(-90f, fan.drawn)));
        }

        /// <summary>The lowest point of a fan's leaf and horns (rig space) with its pivot at <paramref name="at"/>.</summary>
        static float Lowest(Vector2 at, float angle, float spread, float roll)
        {
            float low = at.y;
            for (int i = 0; i <= 4; i++)
            {
                float a = (i / 4f - .5f) * spread;
                // the guards' horns curve out past the leaf at either side; the thorns stand just past its edge
                float r = AkariFans.Radius * (i == 0 || i == 4 ? 1.25f : 1.12f);
                Vector2 p = new(r * Mathf.Cos(a * Mathf.Deg2Rad), roll * r * Mathf.Sin(a * Mathf.Deg2Rad));
                low = Mathf.Min(low, at.y + KMath.Rot(p, angle).y);
            }
            return low;
        }

        /// <summary>The floor in rig space; a standalone painting without a floor near its feet has none.</summary>
        float Floor()
        {
            float y = Local(new Vector2(rig.transform.position.x, rig.groundY)).y;
            return fighter != null || Mathf.Abs(y) < .35f ? y : -1e4f;
        }

        /// <summary>The gameplay blade's line in rig degrees: the far blade on the sword bone, the near one straight out of the near fist.</summary>
        float BladeAngle(bool near)
        {
            Vector2 a, b;
            if (near)
            {
                a = Local(rig.World(B.HandN, rig.def.fistLocal));
                b = Local(rig.World(B.HandN, rig.def.fistLocal + Vector2.right * .3f));
            }
            else
            {
                a = Local(rig.World(B.Sword, rig.def.bladeBaseLocal));
                b = Local(rig.World(B.Sword, rig.def.bladeTipLocal));
            }
            return KMath.Ang(b - a);
        }

        static float LungeGoal(Fighter f)
        {
            if (f == null || !f.IsAttacking || f.move.hits.Count == 0) return 0f;
            int frame = f.moveFrame, first = int.MaxValue, last = int.MinValue;
            float peak = 0f;
            foreach (var w in f.move.hits)
            {
                first = Mathf.Min(first, w.from);
                float lean = w.heavy || w.knockdown ? 14f : 10f;
                if (frame >= w.from - 2 && frame <= w.to + 3) return lean;
                if (w.to + 3 < frame && w.to + 3 > last) { last = w.to + 3; peak = lean; }
            }
            if (frame < first - 2 || last == int.MinValue) return -3f;
            float t = (frame - last) / Mathf.Max(6f, f.move.total - last);
            return peak * (1f - KMath.Apply(Ease.InOutCubic, Mathf.Clamp01(t)));
        }

        // ---------------------------------------------------------------- what the look reads
        /// <summary>A fan's centre line in world space: the inner end of its leaf and its glowing edge. False before the first pose.</summary>
        public bool FanLine(bool near, out Vector2 inner, out Vector2 outer)
        {
            var fan = fans[near ? 1 : 0];
            inner = fan.root.TransformPoint(new Vector3(AkariFans.LeafInner, 0f));
            outer = fan.root.TransformPoint(new Vector3(AkariFans.Radius * 1.04f, 0f));
            return fan.primed;
        }

        /// <summary>How far a fan is spread, 0 (shut) .. 1 (open).</summary>
        public float FanOpen(bool near) => fans[near ? 1 : 0].open;

        /// <summary>A fan's turning speed, degrees per second (its spring's).</summary>
        public float FanSpeed(bool near) => Mathf.Abs(fans[near ? 1 : 0].angleVel);

        // ---------------------------------------------------------------- springs
        static void Spring(ref float x, ref float v, float target, float hz, float zeta, float dt)
        {
            float w = 2f * Mathf.PI * hz;
            int n = Mathf.Max(1, Mathf.CeilToInt(dt * 240f));
            float h = dt / n;
            for (int i = 0; i < n; i++)
            {
                v += (w * w * (target - x) - 2f * zeta * w * v) * h;
                x += v * h;
            }
        }

        static void Spring(ref Vector2 x, ref Vector2 v, Vector2 target, float hz, float zeta, float dt)
        {
            Spring(ref x.x, ref v.x, target.x, hz, zeta, dt);
            Spring(ref x.y, ref v.y, target.y, hz, zeta, dt);
        }

        static float SpringAngle(float x, ref float v, float target, float hz, float zeta, float dt)
        {
            target = x + Mathf.DeltaAngle(x, target);
            Spring(ref x, ref v, target, hz, zeta, dt);
            return Mathf.Repeat(x + 180f, 360f) - 180f;
        }

        // ---------------------------------------------------------------- legs
        (Vector2 goal, float roll, bool plant) FootGoal(B foot, Limb limb, float neutralX, Pose pose)
        {
            var shoe = mounts[foot];
            Vector2 paintedAnkle = shoe.bind;
            // Read the gait's pre-IK ankle goal. Kage's shorter shins may have already
            // clamped the joint short of this stride. Use Akari's segment lengths to reach it.
            Vector2 target = pose.ik[(int)limb] ? pose.target[(int)limb] : Joint(foot);
            Vector2 shift = target - new Vector2(neutralX, .13f);
            shift.x *= 1.12f + .30f * pace;
            shift.y *= 1.28f;
            int side = limb == Limb.LegN ? 0 : 1;
            float roll = pose.hasFootAbs[side] ? Mathf.DeltaAngle(0f, pose.footAbs[side]) : 0f;
            if (side == 1)
            {
                if (rag > 0f) rearTurnedOut = false;
                else if (fighter == null || fighter.state is FState.Intro or FState.Idle or FState.Crouch or FState.Blockstun)
                    rearTurnedOut = true;
                else if (shift.y > .02f || !fighter.Grounded) rearTurnedOut = false;
            }
            bool outward = side == 1 && rearTurnedOut;
            shoe.node.localScale = new Vector3(outward ? -1f : 1f, 1f, 1f);
            // Sample the sole in its painted orientation before reflecting the boot about the ankle.
            float soleAngle = Mathf.Clamp(outward ? -roll : roll, ToeDown, HeelDown);
            roll = outward ? -soleAngle : soleAngle;
            float index = soleAngle - ToeDown;
            int lo = Mathf.FloorToInt(index);
            float support = Mathf.Lerp(ankleHeight[side][lo], ankleHeight[side][Mathf.Min(lo + 1, HeelDown - ToeDown)], index - lo);
            // A blended air-to-land pose can still contain the old aerial ankle height.
            // On ground contact the painted shoe already carries its own toe/heel roll.
            bool landing = fighter != null && fighter.state == FState.Land;
            float ground;
            if (fighter != null) ground = landing || fighter.Grounded ? Local(new Vector2(rig.transform.position.x, rig.groundY)).y : 0f;
            else
            {
                // a portrait or a story actor stands on its own floor when it has one at its feet
                float floor = Floor();
                ground = floor > -1e3f ? floor : 0f;
            }
            float lift = landing ? 0f : Mathf.Max(0f, shift.y);
            bool near = limb == Limb.LegN;
            Vector2 hip = mounts[near ? B.LegNU : B.LegFU].bind;
            Vector2 knee = mounts[near ? B.LegNL : B.LegFL].bind;
            float x = AkariPartSet.StanceAnkleX(hip, knee, paintedAnkle, near, stance, fighter == null ? .56f : 0f);
            Vector2 goal = new(x + shift.x, ground + support + lift);
            return (goal, roll, lift <= .001f);
        }

        float ContactDrop(B upper, B lower, B foot, (Vector2 goal, float roll, bool plant) plan)
        {
            if (!plan.plant) return 0f;
            // On the first landing tick the shared pose can still have raised hips.
            // Lower the whole painting just enough for both finite length legs to reach.
            float legLength = Vector2.Distance(mounts[upper].bind, mounts[lower].bind)
                + Vector2.Distance(mounts[lower].bind, mounts[foot].bind);
            return AkariPartSet.PlantDrop(hips.Carry(mounts[upper].bind), plan.goal, legLength, stance);
        }

        void Leg(B upper, B lower, B foot, (Vector2 goal, float roll, bool plant) plan)
        {
            var thigh = mounts[upper]; var shin = mounts[lower]; var shoe = mounts[foot];
            Vector2 paintedAnkle = shoe.bind;
            Vector2 h = hips.Carry(thigh.bind);
            Vector2 goal = plan.goal;
            if (plan.plant)
            {
                // Slide the ankle horizontally within reach instead of lifting a planted sole.
                float legReach = (shin.bind - thigh.bind).magnitude + (paintedAnkle - shin.bind).magnitude - .00015f;
                float dy = h.y - goal.y;
                float span = Mathf.Sqrt(Mathf.Max(0f, legReach * legReach - dy * dy));
                goal.x = Mathf.Clamp(goal.x, h.x - span, h.x + span);
            }
            Solve(h, goal, (shin.bind - thigh.bind).magnitude, (paintedAnkle - shin.bind).magnitude,
                false, out var knee, out var ankle);
            thigh.Set(h, KMath.Ang(knee - h) - KMath.Ang(shin.bind - thigh.bind));
            shin.Set(knee, KMath.Ang(ankle - knee) - KMath.Ang(paintedAnkle - shin.bind));
            shoe.Set(ankle, plan.roll);
        }

        // ---------------------------------------------------------------- falls
        /// <summary>
        /// A ragdoll's painting (weight <paramref name="w"/>): the hips where the hips body is, the trunk at the bodies' own turns (her neutral
        /// lean taken out, as standing), each leg along its thigh and shin bodies; then the whole painted body lifted clear of the floor.
        /// </summary>
        void Fallen(float w, float floor)
        {
            float Turned(B b)
            {
                Vector3 up = rig.transform.InverseTransformVector(rig.Bone(b).TransformVector(Vector3.up));
                return Mathf.Atan2(-up.x, up.y) * Mathf.Rad2Deg;
            }
            void Toward(MountPoint m, Vector2 at, float turn) => m.Set(at, m.turn + Mathf.DeltaAngle(m.turn, turn) * w);
            float hipsTurn = Turned(B.Hips) - neutralAbs[(int)B.Hips];
            float chestTurn = Turned(B.Chest) - neutralAbs[(int)B.Chest];
            float headTurn = Turned(B.Head) - neutralAbs[(int)B.Head];
            Vector2 hipsAt = hips.bind + Joint(B.Hips) - rig.def.pivot[(int)B.Hips];
            Toward(hips, Vector2.Lerp(hips.position, hipsAt, w), hipsTurn);
            Toward(chest, hips.Carry(chest.bind), chestTurn);
            Toward(head, chest.Carry(head.bind), chest.turn + Mathf.DeltaAngle(chestTurn, headTurn));
            void Along(B upper, B lower, B foot)
            {
                var thigh = mounts[upper]; var shin = mounts[lower]; var shoe = mounts[foot];
                Toward(thigh, hips.Carry(thigh.bind), KMath.Ang(Joint(lower) - Joint(upper)) - KMath.Ang(shin.bind - thigh.bind));
                Toward(shin, thigh.Carry(shin.bind), KMath.Ang(Joint(foot) - Joint(lower)) - KMath.Ang(shoe.bind - shin.bind));
                Toward(shoe, shin.Carry(shoe.bind), shin.turn);
            }
            Along(B.LegNU, B.LegNL, B.FootN);
            Along(B.LegFU, B.LegFL, B.FootF);
            float low = float.MaxValue;
            foreach (var (mount, points) in hull)
                foreach (var p in points) low = Mathf.Min(low, mount.Carry(p).y);
            float lift = floor + .008f - low;
            if (lift > 0f)
                foreach (var m in body) m.Shift(Vector2.up * lift);
        }

        // ---------------------------------------------------------------- solver
        // Fixed lengths even for an out-of-reach goal. Elbows hang down, knees bend forward.
        static void Solve(Vector2 start, Vector2 goal, float a, float b, bool arm, out Vector2 joint, out Vector2 end)
        {
            Vector2 delta = goal - start;
            Vector2 u = delta.sqrMagnitude > 1e-10f ? delta.normalized : Vector2.down;
            float d = Mathf.Clamp(delta.magnitude, Mathf.Abs(a - b) + .0001f, a + b - .0001f);
            end = start + d * u;
            float along = (a * a + d * d - b * b) / (2f * d);
            Vector2 n = new(-u.y, u.x);
            if (arm ? n.y > 0f : n.x < 0f) n = -n;
            joint = start + along * u + Mathf.Sqrt(Mathf.Max(0f, a * a - along * along)) * n;
        }
    }
}
