using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>What Akari's fight and her fans' VFX read off her painted fans, whichever painting draws her.</summary>
    public interface IAkariFanPainting
    {
        /// <summary>A fan's centre line in world space: the inner end of its leaf and its glowing edge. False before the first pose.</summary>
        bool FanLine(bool near, out Vector2 inner, out Vector2 outer);
        /// <summary>How far a fan is spread, 0 (shut) .. 1 (open).</summary>
        float FanOpen(bool near);
        /// <summary>A fan's turning speed, degrees per second.</summary>
        float FanSpeed(bool near);
    }

    /// <summary>Poses the layered painting in a three-quarter guard, solves the boot contacts,
    /// and seats each articulated fan in its hand throughout the cut.</summary>
    public sealed class AkariPsbMotion : IPaintedPose, IAkariFanPainting
    {
        sealed class MountPoint
        {
            public Transform node;
            public Vector2 bind, position;
            public float turn, width = 1f;
            public int id;

            public Vector2 Carry(Vector2 point) => position + KMath.Rot(new Vector2((point.x - bind.x) * width, point.y - bind.y), turn);
            public void Set(Vector2 at, float degrees)
            {
                position = at;
                turn = degrees;
                node.SetLocalPositionAndRotation(at, Quaternion.Euler(0, 0, degrees));
            }
            public void Shift(Vector2 by) => Set(position + by, turn);
        }

        /// <summary>One arm's painting: its joints (bind), lengths, the fist's grip and the fan's pivot and line in the fist.</summary>
        sealed class Arm
        {
            public bool near;
            public MountPoint upper, lower, fist;
            public Vector2 shoulder, elbow, wrist, grip, handOff, fanPivot;
            public float upperLen, foreLen, upperBind, foreBind, reach, fanAxis, turnLo, turnHi;
            public Mesh hand;
            public AkariPsbRig.Layer handLayer;
            public string label;
        }

        sealed class Fan
        {
            public readonly bool near;
            public Arm arm;
            public Transform root, hang, pivot;
            public AkariFans.Leaf leaf;
            public readonly Transform[] pleats = new Transform[AkariFans.Pleats];
            public readonly Transform[] guards = new Transform[2];
            public Vector2 hand, handVel;
            public float angle, angleVel;
            public float open = .8f, openVel;
            public float roll = 1f, rollVel;
            public float dodge, dodgeVel;
            public float drawn, spread;
            public Vector2 goal;
            public float angleGoal, openGoal, rollGoal;
            public int floorSide;
            public bool primed;
            public Fan(bool near) { this.near = near; }
        }

        struct ArmPose
        {
            public float fore, fist;
            public Vector2 wrist;
        }

        readonly AkariStances stances = new();


        sealed class SkinTarget
        {
            public AkariPsbRig.Skin skin;
            public Mesh mesh;
            public Vector3[] buffer;
        }

        const float MinGap = .14f;
        /// <summary>The layers whose painted outline holds her above the floor when she lies (cloth folds onto it instead).</summary>
        static readonly string[] Anatomy = { "Torso_Full", "Head", "Leg_Near_Upper", "Leg_Near_Lower", "Boot_Near", "Leg_Far_Upper", "Leg_Far_Lower", "Boot_Far" };
        const float Clear = .012f, FoldSpread = .38f * AkariFans.OpenSpread;
        /// <summary>The height of a fallen fist's grip over the floor (half a fist).</summary>
        const float FallenFist = .05f;
        const float Knee = 15f;
        /// <summary>
        /// How far the fan's centre line may lie off the forearm's line (degrees, counter-clockwise positive) as it turns in the fist:
        /// a folded fan never lies back along her arm. The same reach the bent wrist used to give, now taken by the grip alone.
        /// </summary>
        const float FanLineLo = -55f, FanLineHi = 113f;
        /// <summary>The share of the near arm's raise the pauldron helper takes, and its turn's limits (degrees off the chest).</summary>
        public const float PauldronShare = .18f, PauldronLow = -14f, PauldronHigh = 22f;
        const int ToeDown = -48, HeelDown = 38;
        /// <summary>The springs' drag is authored against the web art's pixel velocity (its rig was fitted at 0.82 reference px per art px).</summary>
        public const float DragScale = .275f * KageModel.RefScale / .82f;
        public const string Grip = "Grip", Open = "Open";

        readonly FighterRig rig;
        readonly Fighter fighter;
        readonly AkariPsbRig psb;
        readonly Transform paint;
        readonly Dictionary<string, MountPoint> mounts = new();
        readonly Dictionary<B, MountPoint> byBone = new();
        readonly Dictionary<int, MountPoint> byId = new();
        readonly Fan[] fans = { new(false), new(true) };
        readonly Arm[] arms = new Arm[2];
        readonly MountPoint hips, chest, head, pauldron;
        readonly MountPoint[] body;
        readonly Vector2 face;
        readonly float faceRadius;
        readonly float[][] ankleHeight = new float[2][];
        /// <summary>A painted vertex of her anatomy and its weights on the body's joints (<see cref="Hull"/>).</summary>
        struct FloorPoint
        {
            public Vector2 point;
            public MountPoint[] on;
            public float[] weight;
            /// <summary>A point of her painted skull: it rests on the floor by turning at the neck, never holds her trunk up.</summary>
            public bool head;

            public float Height() => Position().y;

            public Vector2 Position()
            {
                Vector2 at = Vector2.zero;
                for (int k = 0; k < on.Length; k++) at += weight[k] * on[k].Carry(point);
                return at;
            }
        }
        readonly List<FloorPoint> hull = new();
        readonly float[] neutralAbs = new float[(int)B.COUNT];
        readonly AkariPsbRig.SkinBone[] skinBones;
        readonly List<SkinTarget> skinned = new();
        readonly List<PsbSoftBoneChain> chains = new();
        readonly List<(GameObject part, int first, int last)> outfit = new();
        int outfitPhase;
        Vector2[] pivotOutline;
        readonly Vector2[][] guardOutline = new Vector2[2][];
        readonly Vector2[][] pleatOutline = new Vector2[AkariFans.Pleats][];
        float stance, time, pace, calm, follow, twist, twistVel, lunge, lungeVel, rag;
        float skinFloor = -1e4f;
        int parries;
        FState lastState;
        public Vector2 ThighTurns { get; private set; }
        /// <summary>The cloth pieces (for the review and the tests).</summary>
        public IReadOnlyList<PsbSoftBoneChain> Chains => chains;
        /// <summary>The label each hand shows (far, near): <see cref="Grip"/> or <see cref="Open"/>.</summary>
        public string HandLabel(bool near) => arms[near ? 1 : 0].label;
        /// <summary>The pauldron helper's turn off the chest (degrees).</summary>
        public float PauldronLift => Mathf.DeltaAngle(chest.turn, pauldron.turn);
        /// <summary>The near upper arm's turn off the chest (degrees): its raise.</summary>
        public float NearArmRaise => Mathf.DeltaAngle(chest.turn, arms[1].upper.turn);
        /// <summary>The painting's node of a PSB joint (paint space: a bind point p on it is at <c>TransformPoint(p - joint head)</c>).</summary>
        public Transform PaintNode(string joint) => mounts[joint].node;
        /// <summary>The painted rig root in fighter space.</summary>
        public Transform PaintRoot => paint;

        static readonly Pose Neutral = PoseLib.Stance();
        static float Lean(Pose p, B b) => p.a[(int)b] - Neutral.a[(int)b];

        Vector2 Local(Vector2 world) => rig.transform.InverseTransformPoint(world);
        Vector2 Joint(B b) => Local(rig.Bone(b).position);

        public AkariPsbMotion(FighterRig rig, AkariPsbRig psb)
        {
            this.rig = rig;
            this.psb = psb;
            fighter = rig.GetComponentInParent<Fighter>();
            outfitPhase = AkariFight.PhaseOf(fighter);
            paint = new GameObject("Paint").transform;
            paint.SetParent(rig.transform, false);
            skinBones = new AkariPsbRig.SkinBone[psb.Bones.Count];
            for (int i = 0; i < skinBones.Length; i++) skinBones[i].Set(Vector2.zero, Vector2.zero, 0f);
            foreach (var kv in psb.Joints)
            {
                var node = new GameObject("Paint_" + kv.Key).transform;
                node.SetParent(paint, false);
                var m = new MountPoint { node = node, bind = kv.Value.head, id = psb.BoneIndex[kv.Key] };
                m.Set(m.bind, 0f);
                mounts[kv.Key] = m;
                byId[m.id] = m;
                if (kv.Key != "Root" && Enum.TryParse(kv.Key, out B b)) byBone[b] = m;
            }
            hips = mounts["Hips"]; chest = mounts["Chest"]; head = mounts["Head"]; pauldron = mounts["Pauldron"];
            arms[0] = ArmFor(false);
            arms[1] = ArmFor(true);
            face = psb.Face;
            faceRadius = psb.FaceRadius;
            ankleHeight[0] = MeasureSole("Boot_Near", byBone[B.FootN].bind);
            ankleHeight[1] = MeasureSole("Boot_Far", byBone[B.FootF].bind);
            body = new[] { hips, chest, head, byBone[B.LegNU], byBone[B.LegNL], byBone[B.FootN], byBone[B.LegFU], byBone[B.LegFL], byBone[B.FootF] };
            foreach (var layer in psb.Layers) Hull(layer);
            for (int i = 1; i < (int)B.COUNT; i++) neutralAbs[i] = neutralAbs[(int)rig.def.parent[i]] + Neutral.a[i];
            PieceOutlines();
            foreach (var fan in fans)
            {
                fan.arm = arms[fan.near ? 1 : 0];
                BuildFan(fan);
            }
            // both arms and both fans in their hands before the first frame, then the cloth hung on the posed joints
            Step(0f, Vector2.zero, Neutral, true);
            BuildChains();
            Pose();
        }

        Arm ArmFor(bool near)
        {
            string u = near ? "ArmNU" : "ArmFU", l = near ? "ArmNL" : "ArmFL", h = near ? "HandN" : "HandF";
            var g = psb.Grips[h];
            var a = new Arm
            {
                near = near, upper = mounts[u], lower = mounts[l], fist = mounts[h], label = Grip,
                shoulder = psb.Joints[u].head, elbow = psb.Joints[l].head, wrist = psb.Joints[h].head, grip = g.grip, fanPivot = g.fanPivot,
            };
            a.upperLen = (a.elbow - a.shoulder).magnitude;
            a.foreLen = (a.wrist - a.elbow).magnitude;
            a.handOff = a.grip - a.wrist;
            a.upperBind = KMath.Ang(a.elbow - a.shoulder);
            a.foreBind = KMath.Ang(a.wrist - a.elbow);
            a.reach = a.upperLen + a.foreLen + a.handOff.magnitude;
            a.fanAxis = KMath.Ang(g.fanTip - g.grip);
            TurnLimits(a);
            return a;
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

        /// <summary>Her cloth: each piece's seams on the joint it is sewn to, with the springs of her painting (<see cref="AkariPartSet.Springs"/>).</summary>
        void BuildChains()
        {
            void Piece(string name, string[] seams)
            {
                var springs = AkariPartSet.Springs(name);
                var parent = mounts[psb.Chains[seams[0]].parent];
                var points = new List<Vector2[]>();
                var bones = new List<int[]>();
                foreach (var s in seams)
                {
                    var pts = psb.Chains[s].points;
                    points.Add(pts);
                    var ids = new int[pts.Length - 1];
                    for (int j = 0; j < ids.Length; j++) ids[j] = psb.BoneIndex[s + "_" + j];
                    bones.Add(ids);
                }
                chains.Add(new PsbSoftBoneChain(name, parent.node, parent.bind, points, bones, springs, DragScale));
            }
            Piece("hair", new[] { "HairA", "HairB" });
            Piece("coat", new[] { "CoatA", "CoatB" });
            Piece("dress", new[] { "SkirtA", "SkirtB", "SkirtC" });
            Piece("scarf", new[] { "Scarf" });
        }

        /// <summary>How far the fan turns in the fist off its painted line, its centre line held between <see cref="FanLineLo"/> and
        /// <see cref="FanLineHi"/> off the forearm.</summary>
        static void TurnLimits(Arm a)
        {
            float painted = Mathf.DeltaAngle(a.foreBind, a.fanAxis);
            a.turnLo = FanLineLo - painted;
            a.turnHi = FanLineHi - painted;
        }

        /// <summary>The fan's turn in the fist (off its painted line), held within the grip's reach and eased into its ends.</summary>
        static float FanTurn(Arm a, float rel)
        {
            float mid = (a.turnHi + a.turnLo + 360f) * .5f;
            rel = Mathf.Repeat(rel - mid, 360f) + mid - 360f;
            float lo = a.turnLo + Knee, hi = a.turnHi - Knee;
            if (rel > hi) return hi + Knee * Tanh((rel - hi) / Knee);
            if (rel < lo) return lo - Knee * Tanh((lo - rel) / Knee);
            return rel;
        }

        static float Tanh(float x) { float e = Mathf.Exp(-2f * Mathf.Abs(x)); return Mathf.Sign(x) * (1f - e) / (1f + e); }

        /// <summary>The fan's drawn angle in a fist turned <paramref name="fist"/>, as near <paramref name="want"/> as the grip turns it.</summary>
        static float InFist(Arm a, float fist, float want)
        {
            float line = fist + a.fanAxis;
            return line + FanTurn(a, Mathf.DeltaAngle(line, want));
        }

        /// <summary>The fan's drawn angle in a fist turned <paramref name="fist"/>, turned toward <paramref name="want"/> no further than the grip's reach.</summary>
        static float ClampInFist(Arm a, float fist, float want)
        {
            float line = fist + a.fanAxis;
            return line + Mathf.Clamp(Mathf.DeltaAngle(line, want), a.turnLo, a.turnHi);
        }

        // What a fallen painting is lifted clear of the floor by: every vertex of a body layer, carried by its own weights on the body's
        // joints as the skin carries it (a torso bent at the waist puts its shoulders where the chest takes them, not where the hips would).
        void Hull(AkariPsbRig.Layer layer)
        {
            // the anatomy only: a fall lifts her clear of the floor by her trunk, head and legs; the skirt, coat and hair
            // fold onto the floor (their skinned vertices are held at it, the cloth chains by their own clearance)
            if (Array.IndexOf(Anatomy, layer.name) < 0) return;
            var s = layer.skin;
            var on = new List<MountPoint>(4);
            var weights = new List<float>(4);
            // The Head layer paints the hair mass at the back of her head too, reaching a third of a metre behind her face: lying on her back it
            // points into the street and propped her whole body up. Only the skull holds her; the hair, skinned like her cloth, is held flat at
            // the floor (Skin). The skull: within SkullReach of the head bone's length round that bone's middle.
            bool isHead = layer.name == "Head";
            Vector2 skull = default;
            float skullR = 0f;
            if (isHead && psb.Joints.TryGetValue("Head", out var headJoint))
            {
                skull = (headJoint.head + headJoint.tail) * .5f;
                skullR = (headJoint.tail - headJoint.head).magnitude * SkullReach;
            }
            for (int v = 0; v < s.bind.Length; v++)
            {
                if (isHead && skullR > 0f && ((Vector2)s.bind[v] - skull).sqrMagnitude > skullR * skullR) continue;
                on.Clear(); weights.Clear();
                float total = 0f;
                for (int k = 0; k < 4; k++)
                {
                    float w = s.weight[v * 4 + k];
                    if (w <= 0f || !byId.TryGetValue(s.bone[v * 4 + k], out var m) || Array.IndexOf(body, m) < 0) continue;
                    on.Add(m); weights.Add(w); total += w;
                }
                if (total <= 0f)
                {
                    int only = s.rigid >= 0 ? s.rigid : s.dominant;
                    if (!byId.TryGetValue(only, out var m) || Array.IndexOf(body, m) < 0) continue;
                    on.Add(m); weights.Add(1f); total = 1f;
                }
                for (int k = 0; k < weights.Count; k++) weights[k] /= total;
                hull.Add(new FloorPoint { point = s.bind[v], on = on.ToArray(), weight = weights.ToArray(), head = isHead });
            }
        }

        /// <summary>How far round the head bone's middle her skull reaches, as a share of the bone's length (the hair behind it reaches further).</summary>
        const float SkullReach = .52f;

        // Support height for a rolling boot, from its painted sole and outline: the planted sole touches the floor, the ankle stays on the greave.
        float[] MeasureSole(string layerName, Vector2 ankle)
        {
            var boot = psb.Find(layerName);
            var points = new List<Vector2>(boot.sole);
            points.AddRange(boot.hull);
            var heights = new float[HeelDown - ToeDown + 1];
            for (int degrees = ToeDown; degrees <= HeelDown; degrees++)
            {
                Vector2 axis = KMath.Dir(90f - degrees);
                float low = float.MaxValue;
                foreach (var point in points) low = Mathf.Min(low, Vector2.Dot(point - ankle, axis));
                heights[degrees - ToeDown] = -low;
            }
            return heights;
        }

        // ---------------------------------------------------------------- the rig's side
        public Transform Mount(PartDef part, out Vector2 paintedPivot)
        {
            if (AkariFans.Parse(part.name, out bool near, out var piece, out int index))
            {
                var fan = fans[near ? 1 : 0];
                paintedPivot = Vector2.zero;
                return piece switch
                {
                    AkariFans.Piece.Hanging => fan.hang,
                    AkariFans.Piece.Guard => fan.guards[Mathf.Clamp(index, 0, 1)],
                    AkariFans.Piece.Pleat => fan.pleats[Mathf.Clamp(index, 0, AkariFans.Pleats - 1)],
                    _ => fan.pivot,
                };
            }
            var layer = psb.Find(part.name);
            if (layer == null)
            {
                // SvgRig maps to the painting's bind space. Follow its joints, including the solved arm.
                var joint = byBone[part.bone];
                paintedPivot = joint.bind;
                return joint.node;
            }
            if (layer.skin.rigid >= 0 && byId.TryGetValue(layer.skin.rigid, out var mount))
            {
                paintedPivot = mount.bind;   // a rigid layer rides its joint's node: its mesh is drawn about the joint's bind point
                return mount.node;
            }
            paintedPivot = Vector2.zero;     // a skinned layer is drawn in paint space and skinned there each tick
            return paint;
        }

        public void Bound(PartDef part, MeshRenderer renderer)
        {
            if (AkariFans.Parse(part.name, out bool near, out var piece, out int index))
            {
                var lib = AkariAttackEffects.Library;
                if (!lib || !lib.openFan || !lib.nearFan || !lib.farFan) return;
                var fan = fans[near ? 1 : 0];
                // Keep the painted outlines for the floor solver and both guard sockets for the tells.
                if (piece is AkariFans.Piece.Pleat or AkariFans.Piece.Guard)
                    renderer.gameObject.SetActive(false);
                else if (piece == AkariFans.Piece.Pivot && index == 0)
                {
                    fan.leaf = new AkariFans.Leaf(renderer, lib, near);
                    fan.leaf.Fold(fan.spread);
                }
                return;
            }
            var layer = psb.Find(part.name);
            if (layer == null)
            {
                if (part.name is AkariArt.Expression or AkariArt.Bust) return;
                // Requiem keeps the complete third outfit. Local activity is independent of combat visibility.
                var (first, last) = part.name switch
                {
                    AkariPartSet.BudCrown => (0, 0),
                    "CrimsonSash" => (1, 1),
                    "LongLock" or "WaveBrocade" or "PetalSilk" => (2, 3),
                    _ => (1, 3),
                };
                outfit.Add((renderer.gameObject, first, last));
                renderer.gameObject.SetActive(outfitPhase >= first && outfitPhase <= last);
                return;
            }
            var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
            mesh.MarkDynamic();
            if (layer.category != null)
            {
                var arm = arms[layer.bone == B.HandN ? 1 : 0];
                arm.hand = mesh;
                arm.handLayer = layer;
                arm.label = Grip;
                foreach (var kv in layer.labels) if (kv.Value == layer.skin) arm.label = kv.Key;
            }
            if (layer.skin.rigid >= 0 && byId.ContainsKey(layer.skin.rigid)) return;
            var target = new SkinTarget { skin = layer.skin, mesh = mesh, buffer = new Vector3[layer.skin.bind.Length] };
            skinned.Add(target);
            Skin(target);
        }

        internal void DressForPhase(int phase)
        {
            if (phase == outfitPhase) return;
            outfitPhase = phase;
            foreach (var (part, first, last) in outfit)
                part.SetActive(phase >= first && phase <= last);
        }

        // The rear arm can reach past the torso while remaining on its far side.
        public int Order(PartDef part) => part.order;


        public bool Tick(float dt, Vector2 velocity)
        {
            if (dt > 0f) Step(dt, velocity, rig.current, false);
            return false; // layer order is fixed
        }

        public void Soft(float dt, float facing, Vector2 bodyVelocity, Wind wind, float groundY)
        {
            SkinFloor(groundY);
            foreach (var c in chains)
                c.Tick(dt, facing, bodyVelocity, ThighTurns, wind, groundY, c.name == "hair" ? -.24f * (1f - rag) : 0f);
            Pose();
            foreach (var t in skinned) Skin(t);
        }

        public void Impulse(Vector2 world, float tipBias)
        {
            foreach (var c in chains) c.AddImpulse(world, tipBias);
        }

        public void ResetSoft()
        {
            SkinFloor(rig.groundY);
            foreach (var c in chains) c.Reset();
            Pose();
            foreach (var t in skinned) Skin(t);
        }

        public int SoftParts => chains.Count;

        // ---------------------------------------------------------------- skinning
        /// <summary>Every bone's bind and where it is now (paint space): the joints from their nodes, the cloth links from their chains.</summary>
        void Pose()
        {
            foreach (var m in mounts.Values) skinBones[m.id].Set(m.bind, m.position, m.turn, m.width);
            // the capelet's rim (the only skin on the near upper arm, which rides its node rigid) follows the arm's raise up to a soft
            // limit; past it the arm rises out from under the rim instead of crushing the cloth into the shoulder
            var upper = arms[1].upper;
            float raise = Mathf.DeltaAngle(chest.turn, upper.turn);
            skinBones[upper.id].Set(upper.bind, upper.position, chest.turn + SoftLimit(raise, CapeletArmLow, CapeletArmHigh));
            foreach (var c in chains) c.Write(paint, skinBones);
        }

        /// <summary>The capelet rim's share of the near arm's raise: whole between these turns (degrees off the chest), easing past them.</summary>
        public const float CapeletArmLow = -50f, CapeletArmHigh = 70f;

        static float SoftLimit(float x, float lo, float hi)
        {
            const float knee = 20f;
            if (x > hi - knee) return hi - knee + knee * Tanh((x - hi + knee) / knee);
            if (x < lo + knee) return lo + knee - knee * Tanh((lo + knee - x) / knee);
            return x;
        }

        /// <summary>
        /// The floor in paint space for the skinned layers: cloth whose chain lies on the floor still has paint past its seams (a hem below
        /// its chain's line), which lies flat on the floor with it instead of dipping under. None for a painting with no fighter off its floor.
        /// </summary>
        void SkinFloor(float groundY)
        {
            float y = paint.InverseTransformPoint(new Vector3(rig.transform.position.x, groundY, 0f)).y;
            skinFloor = fighter != null || Mathf.Abs(y) < .35f ? y : -1e4f;
        }

        /// <summary>Linear blend skinning of one layer's bind mesh on the posed bones (at most four per vertex), into its renderer's mesh.</summary>
        void Skin(SkinTarget t)
        {
            var s = t.skin;
            var buffer = t.buffer;
            for (int v = 0; v < buffer.Length; v++)
            {
                Vector2 b = s.bind[v];
                Vector2 sum = Vector2.zero;
                float total = 0f;
                for (int k = 0; k < 4; k++)
                {
                    int id = s.bone[v * 4 + k];
                    if (id < 0) continue;
                    float w = s.weight[v * 4 + k];
                    sum += skinBones[id].Apply(b) * w;
                    total += w;
                }
                Vector2 at = total > 1e-5f ? sum / total : b;
                if (at.y < skinFloor) at.y = skinFloor;
                buffer[v] = at;
            }
            t.mesh.SetVertices(buffer);
            t.mesh.RecalculateBounds();
        }

        /// <summary>Shows a hand's painting for <paramref name="label"/> (its sprite from the rig's SpriteLibrary), drawn about the fist's joint.</summary>
        void Swap(Arm arm, string label)
        {
            if (arm.hand == null || arm.label == label || !arm.handLayer.labels.TryGetValue(label, out var s)) return;
            arm.label = label;
            var verts = new Vector3[s.bind.Length];
            var white = new Color[verts.Length];
            for (int i = 0; i < verts.Length; i++)
            {
                verts[i] = s.bind[i] - (Vector3)arm.fist.bind;
                white[i] = Color.white;
            }
            var m = arm.hand;
            m.Clear();
            m.SetVertices(verts);
            m.SetUVs(0, s.uv);
            m.SetColors(white);
            m.SetTriangles(s.triangles, 0);
            m.RecalculateBounds();
        }

        // ---------------------------------------------------------------- the pose
        void Step(float dt, Vector2 velocity, Pose pose, bool prime)
        {
            var f = fighter;
            time += dt;
            FState state = f != null ? f.state : FState.Idle;
            bool fallen = f != null && f.FallBody(B.Hips) != null;
            rag = prime ? (fallen ? 1f : 0f) : Mathf.MoveTowards(rag, fallen ? 1f : 0f, dt * 7f);
            bool blow = f == null ? !pose.grip
                : f.IsAttacking || rag > 0f || state is FState.Ultimate or FState.Thrown or FState.Launched or FState.Down or FState.KO;
            follow = prime ? 0f : Mathf.MoveTowards(follow, blow ? 1f : 0f, dt * (blow ? 30f : 4.5f));
            bool guarding = f != null && (f.IsGuarding || state == FState.Blockstun);
            bool rest = state is FState.Idle or FState.Intro or FState.Victory && !guarding;
            calm = Mathf.Lerp(calm, rest ? 1f - follow : 0f, 1f - Mathf.Exp(-3f * dt));

            var hold = stances.Select(f, state, velocity);
            stance = prime ? hold.width : Mathf.MoveTowards(stance, hold.width, dt * 5f);

            // ---------------------------------------------------------------- body
            float targetPace = state == FState.Run ? Mathf.Clamp01(Mathf.Abs(velocity.x) / 4.6f) : 0f;
            pace = Mathf.Lerp(pace, targetPace, 1f - Mathf.Exp(-12f * dt));
            float breath = Mathf.Sin(time * 1.7f) * (1f - pace);
            float lean = Lean(pose, B.Hips) - 2f * pace;
            float shift = Mathf.Sin(time * 1.05f) * calm;
            Spring(ref lunge, ref lungeVel, LungeGoal(f), 6f, .55f, dt);
            var displacement = Joint(B.Hips) - rig.def.pivot[(int)B.Hips];
            // the shared crouched guard offset to the painting's straight-legged neutral; the gait's own compression drives the bob
            displacement.y += .030f + .0033f * breath + pace * .45f * (pose.hip.y + .12f);
            if (state is FState.Idle or FState.Attack or FState.Blockstun or FState.Crouch)
                displacement.y -= .06f * (1f - stance);
            displacement.x += .016f * shift + .012f * stance;
            hips.Set(hips.bind + displacement, lean + 1.4f * shift - .3f * lunge);
            var nearFoot = FootGoal(B.FootN, Limb.LegN, .24f, pose);
            var farFoot = FootGoal(B.FootF, Limb.LegF, -.26f, pose);
            float drop = rag > 0f ? 0f : Mathf.Max(ContactDrop(B.LegNU, B.LegNL, B.FootN, nearFoot), ContactDrop(B.LegFU, B.LegFL, B.FootF, farFoot));
            if (drop > 0f) hips.Set(hips.position - Vector2.up * drop, hips.turn);
            // Keep torso proportions intact; stand tall and serene in the closed-blade stance, leaning subtly into combat guard.
            chest.width = 1f;
            chest.node.localScale = Vector3.one;
            chest.Set(hips.Carry(chest.bind), lean + Lean(pose, B.Chest) - 4.5f * stance - 5.7f * pace + .69f * breath + twist - 2f * shift - lunge);
            head.Set(chest.Carry(head.bind), chest.turn + 3.5f * stance + .8f * (Lean(pose, B.Neck) + Lean(pose, B.Head)) - .5f * twist + .5f * lunge
                + 1.6f * shift + 2.2f * calm * Mathf.Sin(time * .63f));
            Leg(B.LegNU, B.LegNL, B.FootN, nearFoot);
            Leg(B.LegFU, B.LegFL, B.FootF, farFoot);
            float floor = Floor();
            if (rag > 0f) Fallen(rag, floor);
            ThighTurns = new Vector2(Mathf.DeltaAngle(hips.turn, byBone[B.LegNU].turn), Mathf.DeltaAngle(hips.turn, byBone[B.LegFU].turn)) * Mathf.Deg2Rad;

            // ---------------------------------------------------------------- the fans
            bool parried = f != null && f.ParriesMade > parries;
            if (f != null) parries = f.ParriesMade;
            bool struck = state != lastState && state is FState.Blockstun or FState.Hitstun;
            bool combatStart = !prime && f != null && lastState == FState.Intro && state != FState.Intro;
            lastState = state;
            foreach (var fan in fans) Goals(fan, fan.near ? hold.near : hold.far, f, velocity);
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
                    fan.handVel += new Vector2(-1.6f, .5f);
                    fan.angleVel += fan.near ? 520f : -380f;
                }
                if (combatStart)
                {
                    fan.openVel += 9f;
                    fan.angleVel += fan.near ? 420f : -360f;
                }
                if (parried)
                {
                    fan.openVel += 9f;
                    fan.angleVel += fan.near ? 900f : -600f;
                    fan.rollVel -= 6f;
                }
                float stiff = Mathf.Lerp(5.5f, 15f, follow);
                Spring(ref fan.hand, ref fan.handVel, fan.goal, stiff, .58f, dt);
                // a fallen fist rests on the floor, never under it (her painted arm reaches further than the bodies' arm it follows)
                if (rag > .5f && fan.hand.y < floor + FallenFist)
                {
                    fan.hand.y = floor + FallenFist;
                    if (fan.handVel.y < 0f) fan.handVel.y = 0f;
                }
                fan.angle = SpringAngle(fan.angle, ref fan.angleVel, fan.angleGoal, Mathf.Lerp(4.2f, 12f, follow), .44f, dt);
                Spring(ref fan.open, ref fan.openVel, fan.openGoal, 7.5f, .52f, dt);
                fan.open = Mathf.Clamp(fan.open, 0f, 1.07f);
                Spring(ref fan.roll, ref fan.rollVel, fan.rollGoal, 6.5f, .6f, dt);
                fan.roll = Mathf.Clamp(fan.roll, -1f, 1f);
                torque += fan.angleVel;
                Draw(fan, floor, faceAt, dt, prime);
            }
            Spring(ref twist, ref twistVel, Mathf.Clamp(.0028f * torque, -5f, 5f), 5f, .5f, dt);

            // ---------------------------------------------------------------- capelet helper and hands
            float raise = Mathf.DeltaAngle(chest.turn, arms[1].upper.turn);
            pauldron.Set(Shoulder(fans[1]) + KMath.Rot(pauldron.bind - arms[1].shoulder, chest.turn),
                chest.turn + Mathf.Clamp(PauldronShare * raise, PauldronLow, PauldronHigh));
            foreach (var arm in arms)
            {
                // Both hands hold her war fans in every stance and blow, so keep both fists closed in Grip.
                Swap(arm, Grip);
            }
        }

        void Goals(Fan fan, AkariFanHold h, Fighter f, Vector2 velocity)
        {
            var arm = fan.arm;
            // The lead fan waits above the backhand's path between its own cuts.
            if (fan.near && f != null && f.IsAttacking) h = AkariStances.RaisedLead;
            Vector2 sh = Shoulder(fan);
            int side = fan.near ? 1 : 0;
            bool closed = f == null || f.state is FState.Intro or FState.Victory;
            float sway = Mathf.Sin(time * 1.3f + side * 1.6f);
            Vector2 stanceHand = sh + KMath.Rot(h.at * arm.reach, .6f * chest.turn) + new Vector2(0f, .012f * sway * (1f - pace));
            float stanceAngle = h.angle + (closed ? 1.8f : 5f) * sway * calm + 7f * Mathf.Sin(time * 8.2f + side * Mathf.PI) * Mathf.Clamp01(Mathf.Abs(velocity.x) / 2f) * (1f - pace);
            float stanceOpen = h.open + (closed ? 0f : .05f * Mathf.Sin(time * 2.3f + side) * calm);
            float stanceRoll = h.roll;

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
                Vector2 blowHand = sh + (hiddenFist - Joint(shoulderBone)) * (arm.reach / Mathf.Max(.01f, hiddenReach));
                float blowAngle = BladeAngle(fan.near);
                float blowOpen = AkariStances.BlowOpen(f, fan.near, out float blowRoll);
                float cut = follow * AkariStances.CutWeight(f, fan.near);
                fan.goal = Vector2.Lerp(stanceHand, blowHand, cut);
                fan.angleGoal = stanceAngle + Mathf.DeltaAngle(stanceAngle, blowAngle) * cut;
                fan.openGoal = Mathf.Lerp(stanceOpen, blowOpen, follow);
                fan.rollGoal = Mathf.Lerp(stanceRoll, blowRoll, follow);
            }
        }

        Vector2 Shoulder(Fan fan)
        {
            // Keep both shoulders seated naturally inside the torso silhouette: near arm under the capelet, far arm behind the chest.
            Vector2 offset = fan.near ? new Vector2(.006f, -.004f) : new Vector2(.012f, .004f);
            return chest.Carry(fan.arm.shoulder + offset * (1f - rag) * (1f - pace));
        }

        void Draw(Fan fan, float floor, Vector2 faceAt, float dt, bool prime)
        {
            var arm = fan.arm;
            var fist = arm.fist;
            Vector2 sh = Shoulder(fan);
            float open = Mathf.Lerp(AkariFans.ShutSpread, AkariFans.OpenSpread, fan.open);
            // Her wrist stays straight: the fist rides the forearm's line and the fan turns in her grip, about its rivet inside the fist.
            // A fan that would cut the floor first lifts its fist clear, from where the arm got the grip to (a goal out of reach would not
            // lift it at all), so a cut keeps its open fan; a fist that cannot rise (a hand at the end of its reach) folds the fan and turns
            // it level in the grip. A fallen fist's loose fingers instead let the folded fan slip round its rivet until it lies along the
            // floor. Either then rises by what the folded fan still lacks.
            const int lifts = 2;
            Vector2 target = fan.hand;
            bool limp = rag > .5f;
            for (int pass = 0; pass < lifts + 2; pass++)
            {
                var pose = StraightArm(arm, sh, target);
                fan.drawn = limp ? pose.fist + arm.fanAxis : InFist(arm, pose.fist, fan.angle + fan.dodge);
                fan.spread = open;
                Vector2 pivotAt = fist.Carry(arm.fanPivot);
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
                if (pass < lifts && !limp)
                {
                    target = fist.Carry(arm.grip) + Vector2.up * (depth + .002f);
                    continue;
                }
                fan.spread = Mathf.Lerp(open, Mathf.Min(open, FoldSpread), Mathf.SmoothStep(0f, 1f, depth / .06f));
                if (Lowest(pivotAt, fan.drawn, fan.spread, fan.roll) < floor + Clear)
                {
                    if (fan.floorSide == 0) fan.floorSide = Mathf.Cos(fan.drawn * Mathf.Deg2Rad) >= 0f ? 1 : -1;
                    float level = fan.floorSide > 0 ? 12f : 168f;
                    if (limp)
                    {
                        // A low trailing wrist can leave even the folded guard below the floor at 12 degrees.
                        if (Lowest(pivotAt, level, fan.spread, fan.roll) < floor + Clear) level = 90f;
                        float from = fan.drawn, to = from + Mathf.DeltaAngle(from, level), lo = 0f, hi = 1f;
                        for (int i = 0; i < 10; i++)
                        {
                            float mid = (lo + hi) * .5f;
                            if (Lowest(pivotAt, Mathf.Lerp(from, to, mid), fan.spread, fan.roll) < floor + Clear) lo = mid;
                            else hi = mid;
                        }
                        fan.drawn = Mathf.Lerp(from, to, hi);
                    }
                    else
                    {
                        // the fist holds still; the fan turns in the grip toward level, about the rivet it already has
                        float line = pose.fist + arm.fanAxis;
                        float lo = line + Mathf.DeltaAngle(line, fan.drawn), hi = ClampInFist(arm, pose.fist, level);
                        for (int i = 0; i < 10; i++)
                        {
                            float mid = (lo + hi) * .5f;
                            if (Lowest(pivotAt, mid, fan.spread, fan.roll) < floor + Clear) lo = mid;
                            else hi = mid;
                        }
                        fan.drawn = hi;
                    }
                }
                float rest = floor + Clear - Lowest(fist.Carry(arm.fanPivot), fan.drawn, fan.spread, fan.roll);
                if (rest <= 0f) break;
                target = fist.Carry(arm.grip) + Vector2.up * (rest + .002f);
            }
            Place(fan, fist.Carry(arm.fanPivot));
        }

        /// <summary>
        /// The arm to a grip at <paramref name="target"/> with the wrist held straight: forearm and fist are one rigid link to the grip and the
        /// elbow hangs. The floor correction can then place the actual grip exactly in a single solve.
        /// </summary>
        static ArmPose StraightArm(Arm arm, Vector2 shoulder, Vector2 target)
        {
            Vector2 foreToGrip = arm.grip - arm.elbow;
            Solve(shoulder, target, arm.upperLen, foreToGrip.magnitude, true, out var elbow, out var grip);
            float fore = KMath.Ang(grip - elbow) - KMath.Ang(foreToGrip);
            arm.upper.Set(shoulder, KMath.Ang(elbow - shoulder) - arm.upperBind);
            arm.lower.Set(elbow, fore);
            Vector2 wrist = arm.lower.Carry(arm.wrist);
            arm.fist.Set(wrist, fore);
            return new ArmPose { fore = fore, fist = fore, wrist = wrist };
        }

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

        void Place(Fan fan, Vector2 pivotAt)
        {
            float roll = Mathf.Abs(fan.roll) < .12f ? (fan.roll < 0f ? -.12f : .12f) : fan.roll;
            fan.root.SetLocalPositionAndRotation(pivotAt, Quaternion.Euler(0f, 0f, fan.drawn));
            fan.root.localScale = new Vector3(1f, roll, 1f);
            fan.leaf?.Fold(fan.spread);
            float half = fan.spread * .5f, width = fan.spread / AkariFans.Pleats;
            float narrow = Mathf.Clamp(width / AkariFans.PleatWidth, .2f, 1.08f);
            for (int i = 0; i < fan.pleats.Length; i++)
            {
                fan.pleats[i].localRotation = Quaternion.Euler(0f, 0f, -half + (i + .5f) * width);
                fan.pleats[i].localScale = new Vector3(1f, narrow, 1f);
            }
            fan.guards[0].localRotation = Quaternion.Euler(0f, 0f, -half);
            fan.guards[1].localRotation = Quaternion.Euler(0f, 0f, half);
            Vector2 knot = pivotAt + KMath.Rot(AkariFans.Knot, fan.drawn);
            fan.hang.SetLocalPositionAndRotation(knot, Quaternion.Euler(0f, 0f, .12f * Mathf.DeltaAngle(-90f, fan.drawn)));
        }

        /// <summary>
        /// The lowest painted point of a fan pivoted at <paramref name="at"/>: every guard and pleat outline (<see cref="PieceOutlines"/>),
        /// turned and spread as <see cref="Place"/> draws them, the curved horns and thorns included.
        /// </summary>
        float Lowest(Vector2 at, float angle, float spread, float roll)
        {
            roll = Mathf.Abs(roll) < .12f ? (roll < 0f ? -.12f : .12f) : roll;
            float half = spread * .5f, width = spread / AkariFans.Pleats;
            float narrow = Mathf.Clamp(width / AkariFans.PleatWidth, .2f, 1.08f);
            float low = Low(pivotOutline, 0f, 1f, roll, angle, at.y, at.y);
            low = Low(guardOutline[0], -half, 1f, roll, angle, at.y, low);
            low = Low(guardOutline[1], half, 1f, roll, angle, at.y, low);
            for (int i = 0; i < AkariFans.Pleats; i++) low = Low(pleatOutline[i], -half + (i + .5f) * width, narrow, roll, angle, at.y, low);
            return low;
        }

        static float Low(Vector2[] outline, float turn, float across, float roll, float angle, float y, float low)
        {
            if (outline == null) return low;
            foreach (var p in outline)
            {
                Vector2 q = KMath.Rot(new Vector2(p.x, p.y * across), turn);
                q.y *= roll;
                low = Mathf.Min(low, y + KMath.Rot(q, angle).y);
            }
            return low;
        }

        /// <summary>Each fan piece's convex outline in its own space, from the rig's fan parts (both fans share their shapes).</summary>
        void PieceOutlines()
        {
            Vector2[] Of(string piece)
            {
                var points = new List<Vector2>();
                foreach (var part in rig.def.parts)
                    if (part.polys != null && (part.name == piece || part.name == piece + "_glow"))
                        foreach (var (pts, _) in part.polys) points.AddRange(pts);
                return points.Count > 0 ? ConvexHull(points) : null;
            }
            string side = AkariFans.Near + "_";
            pivotOutline = Of(side + "pivot");
            guardOutline[0] = Of(side + "guard0");
            guardOutline[1] = Of(side + "guard1");
            for (int i = 0; i < AkariFans.Pleats; i++) pleatOutline[i] = Of(side + "pleat" + i);
        }

        /// <summary>Convex hull (monotone chain).</summary>
        static Vector2[] ConvexHull(List<Vector2> points)
        {
            points.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            var hull = new List<Vector2>();
            static float Turn(Vector2 o, Vector2 a, Vector2 b) => (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);
            for (int pass = 0; pass < 2; pass++)
            {
                int start = hull.Count;
                for (int k = 0; k < points.Count; k++)
                {
                    var p = points[pass == 0 ? k : points.Count - 1 - k];
                    while (hull.Count >= start + 2 && Turn(hull[hull.Count - 2], hull[hull.Count - 1], p) <= 0f) hull.RemoveAt(hull.Count - 1);
                    hull.Add(p);
                }
                hull.RemoveAt(hull.Count - 1);
            }
            return hull.ToArray();
        }

        float Floor()
        {
            float y = Local(new Vector2(rig.transform.position.x, rig.groundY)).y;
            return fighter != null || Mathf.Abs(y) < .35f ? y : -1e4f;
        }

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
        public bool FanLine(bool near, out Vector2 inner, out Vector2 outer)
        {
            var fan = fans[near ? 1 : 0];
            inner = fan.root.TransformPoint(new Vector3(AkariFans.LeafInner, 0f));
            outer = fan.root.TransformPoint(new Vector3(AkariFans.Radius * 1.04f, 0f));
            return fan.primed;
        }

        public float FanOpen(bool near) => fans[near ? 1 : 0].open;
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
            var shoe = byBone[foot];
            Vector2 paintedAnkle = shoe.bind;
            Vector2 target = pose.ik[(int)limb] ? pose.target[(int)limb] : Joint(foot);
            Vector2 shift = target - new Vector2(neutralX, .13f);
            shift.x *= 1.12f + .30f * pace;
            shift.y *= 1.28f;
            int side = limb == Limb.LegN ? 0 : 1;
            float roll = pose.hasFootAbs[side] ? Mathf.DeltaAngle(0f, pose.footAbs[side]) : 0f;
            shoe.node.localScale = Vector3.one;
            float soleAngle = Mathf.Clamp(roll, ToeDown, HeelDown);
            roll = soleAngle;
            float index = soleAngle - ToeDown;
            int lo = Mathf.FloorToInt(index);
            float support = Mathf.Lerp(ankleHeight[side][lo], ankleHeight[side][Mathf.Min(lo + 1, HeelDown - ToeDown)], index - lo);
            bool landing = fighter != null && fighter.state == FState.Land;
            float ground;
            if (fighter != null) ground = landing || fighter.Grounded ? Local(new Vector2(rig.transform.position.x, rig.groundY)).y : 0f;
            else
            {
                float floor = Floor();
                ground = floor > -1e3f ? floor : 0f;
            }
            float lift = landing ? 0f : Mathf.Max(0f, shift.y);
            bool near = limb == Limb.LegN;
            Vector2 hip = byBone[near ? B.LegNU : B.LegFU].bind;
            Vector2 knee = byBone[near ? B.LegNL : B.LegFL].bind;
            float x = AkariPartSet.StanceAnkleX(hip, knee, paintedAnkle, near, stance, fighter == null ? .66f : 0f);
            Vector2 goal = new(x + shift.x, ground + support + lift);
            return (goal, roll, lift <= .001f);
        }

        float ContactDrop(B upper, B lower, B foot, (Vector2 goal, float roll, bool plant) plan)
        {
            if (!plan.plant) return 0f;
            float legLength = Vector2.Distance(byBone[upper].bind, byBone[lower].bind) + Vector2.Distance(byBone[lower].bind, byBone[foot].bind);
            return AkariPartSet.PlantDrop(hips.Carry(byBone[upper].bind), plan.goal, legLength, stance);
        }

        void Leg(B upper, B lower, B foot, (Vector2 goal, float roll, bool plant) plan)
        {
            var thigh = byBone[upper]; var shin = byBone[lower]; var shoe = byBone[foot];
            Vector2 paintedAnkle = shoe.bind;
            Vector2 h = hips.Carry(thigh.bind);
            Vector2 goal = plan.goal;
            if (plan.plant)
            {
                float legReach = (shin.bind - thigh.bind).magnitude + (paintedAnkle - shin.bind).magnitude - .00015f;
                float dy = h.y - goal.y;
                float span = Mathf.Sqrt(Mathf.Max(0f, legReach * legReach - dy * dy));
                goal.x = Mathf.Clamp(goal.x, h.x - span, h.x + span);
            }
            Solve(h, goal, (shin.bind - thigh.bind).magnitude, (paintedAnkle - shin.bind).magnitude, false, out var knee, out var ankle);
            thigh.Set(h, KMath.Ang(knee - h) - KMath.Ang(shin.bind - thigh.bind));
            shin.Set(knee, KMath.Ang(ankle - knee) - KMath.Ang(paintedAnkle - shin.bind));
            shoe.Set(ankle, plan.roll);
        }

        // ---------------------------------------------------------------- falls
        void Fallen(float w, float floor)
        {
            float Turned(B b)
            {
                Vector3 up = rig.transform.InverseTransformVector(rig.Bone(b).TransformVector(Vector3.up));
                return Mathf.Atan2(-up.x, up.y) * Mathf.Rad2Deg;
            }
            void Toward(MountPoint m, Vector2 at, float turn) => m.Set(at, m.turn + Mathf.DeltaAngle(m.turn, turn) * w);
            // how settled her fall is: 1 when her bodies have nearly stopped, 0 while they fly
            var fallen = fighter != null ? fighter.FallBody(B.Hips) : null;
            float still = fallen != null ? 1f - Mathf.Clamp01((fallen.linearVelocity.magnitude - .5f) / 1.5f) : 1f;
            float flight = FlightStraight * (1f - still);
            float hipsTurn = Turned(B.Hips) - neutralAbs[(int)B.Hips];
            float chestTurn = Turned(B.Chest) - neutralAbs[(int)B.Chest];
            float headTurn = Turned(B.Head) - neutralAbs[(int)B.Head];
            // the painted hip joint sits off the gameplay hips' pivot by their binds' difference, turned with the fallen hips
            Vector2 hipsAt = Joint(B.Hips) + KMath.Rot(hips.bind - rig.def.pivot[(int)B.Hips], hipsTurn);
            Toward(hips, Vector2.Lerp(hips.position, hipsAt, w), hipsTurn);
            Toward(chest, hips.Carry(chest.bind), chestTurn);
            Toward(head, chest.Carry(head.bind), chest.turn + Mathf.DeltaAngle(chestTurn, headTurn));
            void Along(B upper, B lower, B foot)
            {
                var thigh = byBone[upper]; var shin = byBone[lower]; var shoe = byBone[foot];
                // Retarget to the fallen ankle. Copying the two ragdoll angles sends a longer
                // shin through the floor and lifts the entire torso away from its bodies.
                Vector2 h = hips.Carry(thigh.bind);
                Vector2 target = Joint(foot);
                // In flight her legs keep nearer the line of her body: fitted wholly to the flailing ragdoll's ankles they kicked out ahead of
                // a trunk still upright, a jackknife rather than a body falling. As she comes to rest they lie where the ragdoll's do.
                if (flight > 0f) target = Vector2.Lerp(target, hips.Carry(shoe.bind), flight);
                float shoeTurn = Turned(foot) - neutralAbs[(int)foot];
                var boot = psb.Find(foot == B.FootN ? "Boot_Near" : "Boot_Far");
                foreach (Vector2 point in boot.hull)
                    target.y = Mathf.Max(target.y, floor - KMath.Rot(point - shoe.bind, shoeTurn).y);
                Vector2 upperBind = shin.bind - thigh.bind, lowerBind = shoe.bind - shin.bind;
                Solve(h, target, upperBind.magnitude, lowerBind.magnitude, false, out var knee, out var ankle);
                Vector2 axis = (ankle - h).normalized;
                Vector2 other = h + 2f * Vector2.Dot(knee - h, axis) * axis - (knee - h);
                Vector2 pole = Joint(lower);
                bool kneeClear = knee.y >= floor + .045f, otherClear = other.y >= floor + .045f;
                if (kneeClear != otherClear ? otherClear : (other - pole).sqrMagnitude < (knee - pole).sqrMagnitude)
                    knee = other;
                Toward(thigh, h, KMath.Ang(knee - h) - KMath.Ang(upperBind));
                Toward(shin, thigh.Carry(shin.bind), KMath.Ang(ankle - knee) - KMath.Ang(lowerBind));
                Toward(shoe, shin.Carry(shoe.bind), shoeTurn);
            }
            Along(B.LegNU, B.LegNL, B.FootN);
            Along(B.LegFU, B.LegFL, B.FootF);
            // the mesh runs up to a cell past the paint, so its outline on the floor leaves the paint just clear of it; her trunk and legs hold
            // her up, and her head rests on the floor by turning at the neck (HeadRest)
            float lift = floor + .002f - Lowest(false);
            if (lift > 0f) Lift(lift);
            // come to rest flat: only once she is on the floor (her outline within a hand of it) and her bodies have nearly stopped; a
            // knock-out keeps the sprawl its free ragdoll fell into (a seated fold, a heap), so only her head finds its rest there
            float rest = w * still * Mathf.Clamp01(1f + lift / LieContact);
            if (fighter == null || fighter.state != FState.KO) Settle(floor, rest);
            HeadRest(floor, rest);
            float under = floor + .002f - Lowest(true);
            if (under > 0f) Lift(under);
        }

        /// <summary>How far toward their standing line (relative to her hips) her legs are drawn while she flies (0 the ragdoll's, 1 straight).</summary>
        const float FlightStraight = .6f;

        /// <summary>The lowest point of her painted anatomy (with or without her head).</summary>
        float Lowest(bool withHead)
        {
            float low = float.MaxValue;
            foreach (var p in hull)
                if (withHead || !p.head) low = Mathf.Min(low, p.Height());
            return low;
        }

        void Lift(float by)
        {
            foreach (var m in body) m.Shift(Vector2.up * by);
        }

        /// <summary>The most her head turns at the neck to lie on the floor (degrees), and the step its search takes.</summary>
        const float HeadRestMax = 50f, HeadRestStep = 5f;

        /// <summary>
        /// Lying, her painted skull can reach past her back line and hold her shoulders off the street; instead it turns at the neck,
        /// the smallest turn either way that brings it clear of the floor (up to <see cref="HeadRestMax"/>, scaled by <paramref name="w"/>), else
        /// the turn that clears it most. Whatever is still under the floor after it lifts the whole body.
        /// </summary>
        void HeadRest(float floor, float w)
        {
            if (w <= .001f) return;
            float low = float.MaxValue;
            foreach (var p in hull) if (p.head) low = Mathf.Min(low, p.Height());
            if (low >= floor + .002f) return;
            Vector2 neck = head.position;
            float best = 0f, bestLow = low;
            bool clear = false;
            for (int i = 1; i * HeadRestStep <= HeadRestMax + .01f && !clear; i++)
                for (int s = -1; s <= 1 && !clear; s += 2)
                {
                    float turn = s * i * HeadRestStep * w;
                    float l = float.MaxValue;
                    foreach (var p in hull)
                        if (p.head) l = Mathf.Min(l, neck.y + KMath.Rot(p.Position() - neck, turn).y);
                    if (l > bestLow + 1e-4f) { bestLow = l; best = turn; }
                    clear = l >= floor + .002f;
                }
            if (best != 0f) head.Set(neck, head.turn + best);
        }

        /// <summary>How near the floor her outline must come (local m) before she starts to settle onto it.</summary>
        const float LieContact = .08f;
        /// <summary>How far from the first support the second must lie (local m): her head's own round outline is not a second support.</summary>
        const float SettleSpan = .35f;
        /// <summary>The most she is tipped to come to rest (degrees).</summary>
        const float SettleMax = 40f;

        /// <summary>
        /// Lying, her trunk and legs rest on two points of their outline, not one. Lifted clear of the floor by a single lowest point (it was her
        /// painted head, which reaches past the ragdoll's), she lay on a slope: one end on the street, her back and legs in the air. This finds the
        /// tip about that point, toward her hips, that brings a second point at least <see cref="SettleSpan"/> away down to the floor (by no more
        /// than <see cref="SettleMax"/>), as a dropped body comes to rest; it turns her by it about her hips (so they stay over where her bodies
        /// fell) and sets her outline back on the floor. <paramref name="w"/> scales the tip (0 none, 1 full); it keeps nothing between frames.
        /// </summary>
        void Settle(float floor, float w)
        {
            if (w <= .001f || hull.Count < 2) return;
            // the supports are her trunk and legs; her head finds its own rest after (HeadRest)
            Vector2 pivot = default;
            float low = float.MaxValue;
            foreach (var p in hull)
            {
                if (p.head) continue;
                Vector2 at = p.Position();
                if (at.y < low) { low = at.y; pivot = at; }
            }
            float side = hips.position.x - pivot.x;
            if (Mathf.Abs(side) < SettleSpan * .5f) return;      // she sits or kneels over her support: nothing to tip
            side = Mathf.Sign(side);
            float tip = SettleMax;
            foreach (var p in hull)
            {
                if (p.head) continue;
                Vector2 d = p.Position() - pivot;
                if (d.x * side < SettleSpan) continue;
                tip = Mathf.Min(tip, Mathf.Atan2(Mathf.Max(0f, d.y), d.x * side) * Mathf.Rad2Deg);
            }
            float turn = -side * tip * w;
            if (Mathf.Abs(turn) < .01f) return;
            // the same lie turned about her hips, then set down (or lifted) onto the floor: her hips stay over where her bodies fell
            Vector2 about = hips.position;
            foreach (var m in body) m.Set(about + KMath.Rot(m.position - about, turn), m.turn + turn);
            Lift(floor + .002f - Lowest(false));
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
