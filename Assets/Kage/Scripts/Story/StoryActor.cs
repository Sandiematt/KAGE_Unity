using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// A speaker who stands in a stage but never fights (SAN-136): the Survivor. A drawn rig on the shared skeleton driven by poses, with no
    /// <see cref="Fighter"/>, no hurt circles and no collider, so it is never in a fight's fighters, never anyone's target, never hit, and no
    /// encounter counts it. Story staging moves it: <see cref="Play"/> a pose (sitting to standing goes through <see cref="ActorPose.Rise"/>),
    /// <see cref="WalkTo"/> a point, <see cref="Face"/> a way. <see cref="Tick"/> advances it (Update calls it with the frame's time; tests and
    /// edit-mode renders call it directly).
    /// </summary>
    public sealed class StoryActor : MonoBehaviour
    {
        /// <summary>The actor's draw order: behind the foes (<see cref="FightBuilder.FoeSortOrder"/>), so a fight in front of him reads.</summary>
        public const int SortOrder = 800;

        /// <summary>Seconds a held pose takes to blend into the next; a turn takes <see cref="TurnSeconds"/>.</summary>
        public const float BlendSeconds = 0.35f, RiseSeconds = 0.5f, TurnSeconds = 0.22f;

        /// <summary>His walking pace, metres per second (an old man's).</summary>
        public const float WalkSpeed = 0.85f;

        public CharacterDef Def { get; private set; }
        public FighterRig Rig { get; private set; }
        RigDef _rigDef;

        /// <summary>The pose the actor holds, or is blending or walking into.</summary>
        public ActorPose State { get; private set; } = ActorPose.Stand;
        /// <summary>+1 facing right, -1 left (the way it ends up once a turn is done).</summary>
        public float Facing { get; private set; } = 1f;
        public float X => transform.position.x;
        /// <summary>True while a blend, a walk or a turn is still under way.</summary>
        public bool Busy => _segments.Count > 0 || _walking || _turnLeft > 0f;
        /// <summary>The pose applied last.</summary>
        public Pose Current => _current;

        readonly Queue<(Pose to, ActorPose state, float seconds)> _segments = new();
        readonly Pose _current = new(), _from = new();
        float _segT;
        bool _walking;
        float _walkTarget, _walkSpeed, _phase;
        float _turnLeft;
        Vector2 _velocity;

        /// <summary>
        /// Builds the actor for a non-fighting character (<see cref="CharacterFlags.NonFighter"/>) under <paramref name="parent"/>, standing on the
        /// ground at <paramref name="x"/>, <paramref name="groundY"/> and facing <paramref name="facing"/>, in <paramref name="pose"/>.
        /// </summary>
        public static StoryActor Spawn(Transform parent, CharacterDef def, float x, float groundY, float facing, ActorPose pose = ActorPose.Stand)
        {
            if ((def.flags & CharacterFlags.NonFighter) == 0)
                throw new System.ArgumentException($"character {def.id} is a fighter: spawn it with FightBuilder, not as a StoryActor");
            var partSet = CharacterCatalog.PartSet(def.partSet) ?? throw new System.ArgumentException($"character {def.id}: no part set '{def.partSet}'");
            var go = new GameObject(def.displayName);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, groundY, 0f);
            var a = go.AddComponent<StoryActor>();
            a.Def = def;
            a._rigDef = partSet.Build(def);
            a._rigDef.hurt.Clear();                       // nothing to strike
            a.Rig = go.AddComponent<FighterRig>();
            a.Rig.Build(a._rigDef, SortOrder);
            a.Rig.groundY = groundY;
            a.Facing = facing >= 0f ? 1f : -1f;
            a.Rig.facing = a.Facing;
            a.State = pose;
            a._current.CopyFrom(a.PoseFor(pose));
            a.Rig.Apply(a._current);
            a.Rig.ResetSoft();
            a.Rig.Secondary(1f / 60f, Vector2.zero);
            return a;
        }

        /// <summary>
        /// Blends into <paramref name="pose"/>. Between sitting and standing (or kicking) the actor goes through <see cref="ActorPose.Rise"/>, so
        /// he gets up the way an old man does. A walk under way stops first.
        /// </summary>
        public void Play(ActorPose pose)
        {
            if (pose == ActorPose.Walk) return;           // a walk needs a destination: WalkTo
            _walking = false;
            ActorPose from = _segments.Count > 0 ? LastQueued() : State;
            bool sitting = from == ActorPose.Sit, toSit = pose == ActorPose.Sit;
            if (sitting != toSit && from != ActorPose.Rise && pose != ActorPose.Rise)
                Enqueue(ActorPose.Rise, RiseSeconds);
            Enqueue(pose, sitting || toSit ? RiseSeconds : BlendSeconds);
        }

        /// <summary>Walks to <paramref name="x"/> at <paramref name="speed"/> m/s (facing that way first), then stands.</summary>
        public void WalkTo(float x, float speed = WalkSpeed)
        {
            if (State == ActorPose.Sit || LastQueued() == ActorPose.Sit) Play(ActorPose.Stand);
            _walkTarget = x;
            _walkSpeed = Mathf.Max(0.05f, speed);
            float dir = Mathf.Sign(x - X);
            if (dir != 0f && dir != Facing) Face(dir);
            _walking = Mathf.Abs(x - X) > 0.001f;
        }

        /// <summary>Turns to face <paramref name="dir"/> (+1 right, -1 left): a short turn, the body flipping half way.</summary>
        public void Face(float dir)
        {
            float f = dir >= 0f ? 1f : -1f;
            if (f == Facing && _turnLeft <= 0f) return;
            Facing = f;
            _turnLeft = TurnSeconds;
        }

        /// <summary>Places the actor, holding its pose (staging that skips to an end state).</summary>
        public void Place(float x, float facing, ActorPose pose)
        {
            _segments.Clear();
            _walking = false;
            _turnLeft = 0f;
            transform.position = new Vector3(x, transform.position.y, transform.position.z);
            Facing = facing >= 0f ? 1f : -1f;
            Rig.facing = Facing;
            State = pose;
            _current.CopyFrom(PoseFor(pose));
            Rig.Apply(_current);
        }

        void Update() => Tick(Time.deltaTime);

        /// <summary>Advances the turn, the walk or the blend by <paramref name="dt"/> seconds and applies the pose to the rig.</summary>
        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            Vector3 before = transform.position;

            if (_turnLeft > 0f)
            {
                _turnLeft -= dt;
                if (_turnLeft <= TurnSeconds * 0.5f) Rig.facing = Facing;      // the body flips half way through the turn
                if (_turnLeft <= 0f) Rig.facing = Facing;
            }

            if (_segments.Count > 0)
            {
                var (to, state, seconds) = _segments.Peek();
                if (_segT == 0f) _from.CopyFrom(_current);
                _segT += dt;
                float t = Mathf.Clamp01(_segT / seconds);
                Pose.Blend(_rigDef, _from, to, KMath.Smooth01(t), _current);
                if (t >= 1f)
                {
                    _segments.Dequeue();
                    _segT = 0f;
                    State = state;
                }
            }
            else if (_walking && _turnLeft <= 0f)
            {
                float step = _walkSpeed * dt, left = _walkTarget - X;
                if (Mathf.Abs(left) <= step)
                {
                    transform.position = new Vector3(_walkTarget, before.y, before.z);
                    _walking = false;
                    Enqueue(ActorPose.Stand, BlendSeconds * 0.6f);
                }
                else
                {
                    transform.position = before + new Vector3(Mathf.Sign(left) * step, 0f, 0f);
                    _phase += SurvivorPoses.CyclesFor(step);
                    _current.CopyFrom(SurvivorPoses.Walk(_phase, new Pose()));      // a fresh pose: a resolved one would keep its old angles
                    State = ActorPose.Walk;
                }
            }

            _velocity = (transform.position - before) / dt;
            Rig.Apply(_current);
            Rig.Secondary(dt, _velocity);
        }

        void Enqueue(ActorPose pose, float seconds)
        {
            _segments.Enqueue((PoseFor(pose), pose, seconds));
        }

        Pose PoseFor(ActorPose pose) => PreludePoses.For(Def?.id, pose) ?? SurvivorPoses.For(pose);

        ActorPose LastQueued()
        {
            ActorPose last = State;
            foreach (var s in _segments) last = s.state;
            return last;
        }
    }
}
