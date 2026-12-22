using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Draw the tachi arms in the fighter's local plane. The shared skeleton can fold the two
    /// wrists together when a goal is unreachable. Only the six painted pieces move here,
    /// so the blade, hit points and hurt circles still follow the original combat pose.
    /// </summary>
    internal sealed class RaikonArms : IRigidPose
    {
        readonly FighterRig _rig;
        readonly Arm _near = new(), _far = new();
        bool _carrying, _behindFace, _posed;
        int _bladeBehindHead;

        public RaikonArms(FighterRig rig) => _rig = rig;

        public void Bound(PartDef part, MeshRenderer renderer)
        {
            var d = _rig.def;
            var mesh = renderer.transform;
            switch (part.name)
            {
                case "Head": _bladeBehindHead = part.order - 1; break;
                case "ArmN_Upper": _near.upper = new Segment(mesh, d.BindLocal(B.ArmNL)); break;
                case "ArmN_Fore": _near.fore = new Segment(mesh, d.BindLocal(B.HandN)); break;
                case "HandN": _near.glove = new Segment(mesh, d.fistLocal); break;
                case "ArmF_Upper": _far.upper = new Segment(mesh, d.BindLocal(B.ArmFL)); break;
                case "ArmF_Fore": _far.fore = new Segment(mesh, d.BindLocal(B.HandF)); break;
                case "HandF": _far.glove = new Segment(mesh, d.BindLocal(B.Sword)); break;
            }
        }

        public int Order(PartDef part)
        {
            if (part.bone != B.Sword) return part.order;
            // On the backswing the steel passes behind the hat. Keep the guard and fists visible.
            if (_behindFace && part.name == "Tachi_Blade")
                return _bladeBehindHead - (_rig.swordFront ? _rig.def.swordFrontSlots * 4 : 0);
            return _carrying ? part.order - 8 : part.order;
        }

        Vector2 Position(B bone) => _rig.transform.InverseTransformPoint(_rig.Bone(bone).position);

        public bool PoseApplied()
        {
            var p = _rig.current;
            bool active = _rig.SwordVisible && p.gripSpacing == Pose.HeavySpacing && !p.dual;
            bool wasCarrying = _carrying, wasBehind = _behindFace;
            _carrying = _behindFace = false;
            if (active)
            {
                Transform root = _rig.transform;
                Vector2 shoulder = Position(B.ArmNU);
                Vector2 lead = Position(B.Sword);
                Vector2 axis = root.InverseTransformVector(_rig.Bone(B.Sword).TransformVector(_rig.def.bladeBaseLocal));
                axis.Normalize();
                Vector2 fist = root.InverseTransformPoint(_rig.Bone(B.HandN).TransformPoint(_rig.def.fistLocal));
                Vector2 rear = p.grip ? Support(shoulder, lead, axis, fist) : FreeHand(lead, fist, axis);
                _carrying = !p.grip || Vector2.Dot(lead - rear, axis) < Spacing * .9f;
                Vector2 face = Position(B.Head) + (Vector2)root.InverseTransformVector(
                    _rig.Bone(B.Head).TransformVector(new Vector2(0f, .13f))) - lead;
                float along = Vector2.Dot(face, axis);
                _behindFace = along > .08f && (face - axis * along).sqrMagnitude < .22f * .22f;
                // A reversed grip swaps which elbow has room in front of the body.
                float reverse = KMath.Smooth01((rear.x - lead.x) / .19f);
                _far.Draw(root, Position(B.ArmFU), lead, rear, reverse, false);
                _near.Draw(root, shoulder, rear, lead, reverse, true);
            }
            else if (_posed)
            {
                _near.Reset();
                _far.Reset();
            }
            _posed = active;
            return wasCarrying != _carrying || wasBehind != _behindFace;
        }

        const float Spacing = -Pose.HeavySpacing;

        static Vector2 Support(Vector2 shoulder, Vector2 lead, Vector2 axis, Vector2 fist)
        {
            // A reachable grip may slide toward the cap, never forward past the guard hand.
            float span = Mathf.Clamp(Vector2.Dot(lead - fist, axis), Spacing, -Pose.HeavyPommel);
            Vector2 grip = lead - axis * span;
            float reach = Vector2.Distance(grip, shoulder);
            if (reach <= .54f) return grip;

            // At full extension on a reversed pommel strike, release around the outside
            // of the lead fist into a guard instead of pinning both gloves to one point.
            float release = KMath.Smooth01((reach - .54f) / .18f);
            return lead + KMath.Rot(-axis, 112f * release) * Spacing;
        }

        static Vector2 FreeHand(Vector2 lead, Vector2 fist, Vector2 axis)
        {
            Vector2 delta = fist - lead;
            // Bias the crossing down, fading out as the hand reaches the pommel side.
            // At the last frame the blended goal has the standard (short) grip span,
            // but its direction is already correct for the tachi.
            if (delta.sqrMagnitude < Spacing * Spacing)
            {
                float cross = KMath.Smooth01((Spacing - delta.magnitude) / .2f)
                    * KMath.Smooth01((delta.x - Pose.GripSpacing) / .13f)
                    * KMath.Smooth01((.09f - delta.y) / .09f);
                delta.y -= .16f * cross;
                delta = (delta.sqrMagnitude > 1e-6f ? delta.normalized : Vector2.down) * Spacing;
            }
            // Check the final projected fist. During a kick the blade can be vertical or
            // forward-facing, and enforcing wrist spacing alone can put the fist on the edge.
            float along = Vector2.Dot(delta, axis);
            if (along > 0f)
            {
                Vector2 normal = Vector2.Perpendicular(axis);
                float across = Vector2.Dot(delta, normal);
                float clear = .155f * KMath.Smooth01(along / .14f);
                // A palm chambered at the belt stays below the swept-back blade.
                bool low = across > .045f || (delta.x < -.18f && along > Spacing);
                if (Mathf.Abs(across) < clear)
                    delta += normal * ((low ? clear : -clear) - across);
            }
            return lead + delta;
        }

        sealed class Arm
        {
            public Segment upper, fore, glove;

            public void Draw(Transform root, Vector2 shoulder, Vector2 fist, Vector2 other, float reverse, bool near)
            {
                // Project a bent arm into the side view. The two elbows fan out on
                // opposite sides, then straighten as the punch reaches full extension.
                Vector2 v = fist - shoulder;
                float length = upper.length + fore.length + glove.length;
                float side = (near ? -1f : 1f) * (1f - 2f * reverse);
                Vector2 pole = new Vector2(side * .76f, -1f).normalized;
                Vector2 axis = v.normalized;
                pole -= axis * (Vector2.Dot(pole, axis) * KMath.Smooth01(v.magnitude / .33f));
                float bend = .5f * Mathf.Sqrt(Mathf.Max(0f, length * length - v.sqrMagnitude));
                Vector2 elbow = shoulder + .5f * v + pole * bend;
                Vector2 back = elbow - fist;
                // Keep the bracer outside the opposite glove, especially in the low draw.
                Vector2 toward = (other - fist).normalized;
                // Use a continuous pole as the sword passes vertical. Picking the closer
                // side each frame can flip a bent elbow across the grip in one tick.
                Vector2 outside = Vector2.Perpendicular(toward);
                float vertical = KMath.Smooth01((Mathf.Abs(toward.y) - .5f) / .45f);
                float weight = KMath.Smooth01(Vector2.Dot(back, toward) / .19f)
                    * (near ? Mathf.Max(reverse, vertical) : KMath.Smooth01(-toward.y / .7f));
                back += outside * (weight * Mathf.Max(0f, .17f - Vector2.Dot(back, outside)));
                back = Vector2.ClampMagnitude(back, (fore.length + glove.length) * 1.22f);
                // At full extension the sleeve cannot take the entire clearance adjustment.
                // Straighten toward the shoulder and share the reach across both segments.
                float stretch = (v + back).magnitude / upper.length;
                back = Vector2.Lerp(back, -v * ((fore.length + glove.length) / length),
                    KMath.Smooth01((stretch - 1.55f) / .95f));
                Vector2 direction = back.sqrMagnitude > 1e-6f ? back.normalized : Vector2.down;
                elbow = fist + direction * Mathf.Max(.185f, back.magnitude);
                Vector2 wrist = fist + direction * glove.length;
                upper.Place(root, shoulder, elbow);
                fore.Place(root, elbow, wrist);
                glove.Place(root, wrist, fist);
            }

            public void Reset() { upper.Reset(); fore.Reset(); glove.Reset(); }
        }

        // Align a mount's X axis with the bind segment so only its length changes.
        // The glove has a fixed wrist-to-knuckle length, even during a release.
        sealed class Segment
        {
            readonly Transform _mount;
            readonly Quaternion _bind;
            public readonly float length;

            public Segment(Transform mesh, Vector2 bind)
            {
                length = bind.magnitude;
                _bind = Quaternion.Euler(0, 0, KMath.Ang(bind));
                _mount = new GameObject(mesh.name + "_Axis").transform;
                _mount.SetParent(mesh.parent, false);
                mesh.SetParent(_mount, false);
                mesh.localRotation = Quaternion.Inverse(_bind);
                Reset();
            }

            public void Reset()
            {
                _mount.SetLocalPositionAndRotation(Vector3.zero, _bind);
                _mount.localScale = Vector3.one;
            }

            public void Place(Transform root, Vector2 start, Vector2 end)
            {
                Transform bone = _mount.parent;
                Vector2 v = bone.InverseTransformVector(root.TransformVector(end - start));
                _mount.SetLocalPositionAndRotation(bone.InverseTransformPoint(root.TransformPoint(start)),
                    Quaternion.Euler(0, 0, KMath.Ang(v)));
                _mount.localScale = new Vector3(v.magnitude / length, 1f, 1f);
            }
        }
    }
}
