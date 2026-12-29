using System;
using System.Collections.Generic;
using Kage.Rules;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Stages a story scene's cues on the fighters of a stage (SAN-135): the stage world's stager, and the headless tests'. A speaker is
    /// the fighter cast for it (<see cref="Cast"/>; Kage is always cast), or else the fighter whose character id is the speaker's id. A speaker
    /// who never fights (the Survivor, SAN-136) is a <see cref="StoryActor"/> cast with <see cref="CastActor"/>: an enter cue walks him there
    /// (the scene waits for the walk), sit and stand play his poses, a turn turns him; skipping places him at once in his final pose.
    /// <list type="bullet">
    /// <item><b>Enter</b>: the speaker stands at x (facing the cue's face when given). <b>Turn</b>: the speaker faces left or right.
    /// <b>Leave</b>: the speaker is taken off the stage.</item>
    /// <item><b>Frame</b>: the camera frames the speakers (an empty list gives the camera back to play, as the scene's end does).</item>
    /// <item><b>Prop</b>: the prop's state is kept in <see cref="PropStates"/> and handed to the prop's handler (<see cref="OnProp"/>).</item>
    /// <item><b>Sit</b>, <b>Kneel</b>, <b>Stand</b>: kept in <see cref="Poses"/> and handed to the pose handler (<see cref="OnPose"/>); the
    /// characters' sit and kneel poses come with the Survivor and sub-boss after-scene tickets.</item>
    /// </list>
    /// Every cue is instant for now (a walk in places the speaker), so the scene never waits on staging; a cue that animates later returns its
    /// time from <see cref="Apply"/> and finishes at once when the scene is skipped.
    /// </summary>
    public sealed class FightStager : IStoryStager
    {
        readonly FightContext _ctx;
        readonly CameraRig _cam;
        readonly Dictionary<string, Fighter> _cast = new();
        readonly Dictionary<string, StoryActor> _actors = new();
        bool _framing;
        readonly HashSet<Fighter> _turned = new();

        /// <summary>The state each prop was last given ("gate" → "open").</summary>
        public readonly Dictionary<string, string> PropStates = new();
        /// <summary>The pose each speaker was last given (sit, kneel, stand).</summary>
        public readonly Dictionary<string, StagingCueKind> Poses = new();
        /// <summary>The speakers the camera frames now; empty while the camera follows play.</summary>
        public readonly List<string> Framed = new();

        /// <summary>Called with a prop id and its new state (the stage's gates, the Survivor's fire).</summary>
        public Action<string, string, bool> OnProp;
        /// <summary>Called with a speaker's fighter and the pose it takes (sit, kneel, stand), and whether it must be instant.</summary>
        public Action<Fighter, StagingCueKind, bool> OnPose;

        public FightStager(FightContext ctx, Fighter kage, CameraRig cam = null)
        {
            _ctx = ctx;
            _cam = cam;
            if (kage != null) _cast[StoryScript.Kage] = kage;
        }

        /// <summary>Casts <paramref name="f"/> as <paramref name="speakerId"/>.</summary>
        public void Cast(string speakerId, Fighter f) { if (f != null) _cast[speakerId] = f; }

        /// <summary>
        /// Casts, as each speaker of <paramref name="script"/> whose portrait is a rig of another character than its own id, whichever fighter of
        /// that character stands in the stage (the Hollow speaker is the tutorial Hollow on the road). Resolved when a cue needs the fighter.
        /// </summary>
        public void CastCharacters(StoryScript script)
        {
            if (script == null) return;
            foreach (var sp in script.speakers)
                if (sp != null && sp.portrait != null && sp.portrait.kind == PortraitKind.Rig && !string.IsNullOrEmpty(sp.portrait.character) && sp.portrait.character != sp.id)
                    _castCharacter[sp.id] = sp.portrait.character;
        }

        readonly Dictionary<string, string> _castCharacter = new();

        /// <summary>Casts the non-fighting <paramref name="actor"/> as <paramref name="speakerId"/>.</summary>
        public void CastActor(string speakerId, StoryActor actor) { if (actor != null) _actors[speakerId] = actor; }

        /// <summary>The actor that plays <paramref name="speakerId"/>, or null.</summary>
        public StoryActor ActorFor(string speakerId) =>
            !string.IsNullOrEmpty(speakerId) && _actors.TryGetValue(speakerId, out var a) && a != null ? a : null;

        /// <summary>The fighter that plays <paramref name="speakerId"/> in this stage, or null when the speaker isn't there.</summary>
        public Fighter Resolve(string speakerId)
        {
            if (string.IsNullOrEmpty(speakerId)) return null;
            if (_cast.TryGetValue(speakerId, out var f) && f != null) return f;
            string character = _castCharacter.TryGetValue(speakerId, out var c) ? c : speakerId;
            foreach (var g in _ctx.Fighters) if (g != null && g.CharacterId == character) return g;
            return null;
        }

        public float Apply(StoryStep cue, bool instant)
        {
            if (cue == null) return 0f;
            var actor = cue.cue == StagingCueKind.Frame || cue.cue == StagingCueKind.Prop ? null : ActorFor(cue.who);
            if (actor != null) return ApplyActor(actor, cue, instant);
            switch (cue.cue)
            {
                case StagingCueKind.Enter:
                {
                    var f = Resolve(cue.who);
                    if (f == null) break;
                    if (!f.gameObject.activeSelf) f.gameObject.SetActive(true);
                    float x = (float)(cue.x ?? f.Pos.x);
                    if (f.rb != null)
                    {
                        f.rb.position = new Vector2(x, f.rb.position.y);
                        f.rb.linearVelocity = Vector2.zero;
                    }
                    f.transform.position = new Vector3(x, f.transform.position.y, f.transform.position.z);
                    if (cue.face != 0) Turn(f, cue.face);
                    break;
                }
                case StagingCueKind.Turn:
                {
                    var f = Resolve(cue.who);
                    if (f != null && cue.face != 0) Turn(f, cue.face);
                    break;
                }
                case StagingCueKind.Leave:
                {
                    var f = Resolve(cue.who);
                    if (f != null && f.gameObject.activeSelf) f.gameObject.SetActive(false);
                    break;
                }
                case StagingCueKind.Sit:
                case StagingCueKind.Kneel:
                case StagingCueKind.Stand:
                {
                    if (string.IsNullOrEmpty(cue.who)) break;
                    Poses[cue.who] = cue.cue;
                    var f = Resolve(cue.who);
                    if (f != null) OnPose?.Invoke(f, cue.cue, instant);
                    break;
                }
                case StagingCueKind.Frame:
                    Frame(cue.speakers);
                    break;
                case StagingCueKind.Prop:
                    if (string.IsNullOrEmpty(cue.prop)) break;
                    PropStates[cue.prop] = cue.state;
                    OnProp?.Invoke(cue.prop, cue.state, instant);
                    break;
            }
            return 0f;
        }

        /// <summary>A cue on a speaker who never fights; returns the seconds the scene waits (a walk, a pose's blend).</summary>
        float ApplyActor(StoryActor a, StoryStep cue, bool instant)
        {
            switch (cue.cue)
            {
                case StagingCueKind.Enter:
                {
                    if (!a.gameObject.activeSelf) a.gameObject.SetActive(true);
                    float x = (float)(cue.x ?? a.X);
                    float face = cue.face != 0 ? cue.face : a.Facing;
                    if (instant) { a.Place(x, face, ActorPose.Stand); return 0f; }
                    float seconds = Mathf.Abs(x - a.X) / StoryActor.WalkSpeed;
                    a.WalkTo(x);
                    if (cue.face != 0) _pendingFace[a] = cue.face;
                    return seconds;
                }
                case StagingCueKind.Turn:
                    if (cue.face == 0) return 0f;
                    if (instant) { a.Place(a.X, cue.face, a.State); return 0f; }
                    a.Face(cue.face);
                    return StoryActor.TurnSeconds;
                case StagingCueKind.Leave:
                    if (a.gameObject.activeSelf) a.gameObject.SetActive(false);
                    return 0f;
                case StagingCueKind.Sit:
                case StagingCueKind.Stand:
                {
                    var pose = cue.cue == StagingCueKind.Sit ? ActorPose.Sit : ActorPose.Stand;
                    Poses[cue.who] = cue.cue;
                    if (instant) { a.Place(a.X, a.Facing, pose); return 0f; }
                    a.Play(pose);
                    return StoryActor.RiseSeconds * 2f;
                }
                default:
                    Poses[cue.who] = cue.cue;       // a kneel: the actors have no kneeling pose yet
                    return 0f;
            }
        }

        readonly Dictionary<StoryActor, int> _pendingFace = new();

        /// <summary>Turns an actor that walked in to the face its enter cue asked for, once the walk is done (call each frame).</summary>
        public void Tick(float dt)
        {
            if (_pendingFace.Count == 0) return;
            List<StoryActor> done = null;
            foreach (var kv in _pendingFace)
                if (kv.Key == null || !kv.Key.Busy) (done ??= new List<StoryActor>()).Add(kv.Key);
            if (done == null) return;
            foreach (var a in done)
            {
                if (a != null) a.Face(_pendingFace[a]);
                _pendingFace.Remove(a);
            }
        }

        /// <summary>Frames the speakers who stand in the stage; none gives the camera back to play.</summary>
        void Frame(string[] speakers)
        {
            Framed.Clear();
            float minX = float.MaxValue, maxX = float.MinValue, top = 0f;
            if (speakers != null)
                foreach (var id in speakers)
                {
                    var f = Resolve(id);
                    var a = f == null ? ActorFor(id) : null;
                    if (f == null && a == null) continue;
                    Framed.Add(id);
                    float x = f != null ? f.Pos.x : a.X;
                    float scale = f != null ? (f.Character != null ? f.Character.bodyScale : 1f) : (a.Def != null ? a.Def.bodyScale : 1f);
                    minX = Mathf.Min(minX, x);
                    maxX = Mathf.Max(maxX, x);
                    top = Mathf.Max(top, scale);
                }
            if (_cam == null) return;
            if (Framed.Count == 0) { Release(); return; }
            float half = FrameHalfHeight(maxX - minX, top);
            _cam.useOverride = true;
            (_cam.overrideCenter, _cam.overrideSize) = CameraRig.Back(new Vector2((minX + maxX) * 0.5f, FrameCentreY(half)), half);
            _framing = true;
        }

        /// <summary>The framed half height for speakers <paramref name=spread/> metres apart, the biggest at <paramref name=bodyScale/>.</summary>
        public static float FrameHalfHeight(float spread, float bodyScale) =>
            Mathf.Clamp(spread * 0.5f + 1.2f, 1.7f, 3.2f) * Mathf.Max(1f, bodyScale * 0.9f);

        /// <summary>The framed centre's height: the speakers' feet about 28% up the screen, just above the dialogue box along the bottom.</summary>
        public static float FrameCentreY(float half) => half * 0.44f;

        void Release()
        {
            Framed.Clear();
            if (_cam != null && _framing) _cam.useOverride = false;
            _framing = false;
        }

        /// <summary>A fighter the scene turns keeps that facing until the scene is over (SAN-142: Kuroe's back to Kage at her board).</summary>
        void Turn(Fighter f, int face)
        {
            f.SetFacing(face, true);
            f.StoryFacing = true;
            _turned.Add(f);
        }

        public void SceneOver()
        {
            Release();
            foreach (var f in _turned) if (f != null) f.StoryFacing = false;
            _turned.Clear();
        }
    }
}
