using UnityEngine;

namespace Kage
{
    /// <summary>
    /// A pose a story scene holds a fighter in (SAN-142): a beaten sub-boss or boss on one knee for its after-scene, so it can talk. Over every
    /// state's own pose while it lasts (the fighter stays knocked out: nobody targets it, its AI doesn't act). The kneel brings a knocked-out
    /// body back from its ragdoll and stands it a step from Kage, facing him, then blends from the way it lay into the kneel (at once when the
    /// scene is skipped). A new round clears it.
    /// </summary>
    public partial class Fighter
    {
        /// <summary>Seconds a story pose takes to blend in: a beaten fighter pushing itself up onto one knee.</summary>
        public const float StoryBlendSeconds = 0.7f;

        /// <summary>How far from Kage a kneeling foe is placed (metres): close enough that he stands over it.</summary>
        public const float KneelDistance = 1.4f;

        Pose _storyPose, _storyFrom;
        readonly Pose _storyTmp = new Pose();
        float _storyT;

        /// <summary>Seconds since the story pose began, its full <see cref="StoryBlendSeconds"/> at once when it was taken instantly. The state's own clock runs from the knock-out.</summary>
        internal float StorySeconds => _storyT;

        /// <summary>The story pose the fighter is held in, or null.</summary>
        public Pose StoryPose => _storyPose;

        /// <summary>
        /// True while a story scene has turned the fighter (an enter or turn cue): it keeps that facing instead of turning to its target on its
        /// own, so Kuroe can stand with her back to Kage at her board (<see cref="FacingLocked"/>). The stager lets it go when the scene ends.
        /// </summary>
        public bool StoryFacing { get; set; }

        /// <summary>True while a story scene holds the fighter on one knee.</summary>
        public bool Kneeling { get; private set; }

        /// <summary>
        /// Puts the fighter on one knee (<see cref="StoryPoses.Kneel"/>) a step from <paramref name="kage"/>, facing him: out of its knock-out
        /// ragdoll if it lies in one, blending up over <see cref="StoryBlendSeconds"/> or at once when <paramref name="instant"/>.
        /// </summary>
        public void StoryKneel(Fighter kage, bool instant)
        {
            if (rig == null || def == null) return;
            InitPoses();
            ReleaseImpale();        // off the spear of Kage's finisher, which goes with it (Fighter.Finisher.cs)
            float x = transform.position.x;
            var hips = FallBody(B.Hips);
            if (hips != null) x = hips.position.x;
            if (_ragdoll != null)
            {
                _ragdoll.Capture(_display);
                _ragdoll.Restore();
                _ragdoll = null;
            }
            if (kage != null)
            {
                float side = Mathf.Abs(x - kage.Pos.x) < 0.05f ? -kage.facing : Mathf.Sign(x - kage.Pos.x);
                // Raikon kneels a little further off (SAN-152): the point of his sword rests on the deck 1.1 m ahead of him
                x = kage.Pos.x + side * (KneelDistance + (CharacterId == Raikon.Id ? 0.6f : 0f));
            }
            if (ctx != null) x = Mathf.Clamp(x, ctx.Bounds.Left + 0.4f, ctx.Bounds.Right - 0.4f);
            float y = 0.02f;
            if (ctx?.Floors != null && kage != null)
            {
                // on the floor Kage stands on, whichever it is (Fighter.Floors.cs)
                _ledge = kage._ledge;
                x = Mathf.Clamp(x, StandMin + 0.4f, StandMax - 0.4f);
                y += Floor;
                rig.groundY = Floor;
            }
            float oldX = transform.position.x;
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.simulated = false;
                rb.position = new Vector2(x, y);
            }
            transform.position = new Vector3(x, y, 0f);
            // the pose it lay in, moved with the body to where it kneels
            _display.hip.x += (oldX - x) * facing;
            _display.MarkDirty();
            if (kage != null) SetFacing(kage.Pos.x >= x ? 1f : -1f, true);
            _storyFrom = _display.Clone();
            _storyPose = StoryPoses.Kneel(this);
            _storyT = instant ? StoryBlendSeconds : 0f;
            Kneeling = true;
            if (instant) StoryPoseOutput(0f);
        }

        /// <summary>
        /// Puts the fighter back on its mark at <paramref name="x"/>, facing <paramref name="face"/>, out of any story pose, without starting a
        /// new round (a before-scene staged it elsewhere; the fight starts from the marks).
        /// </summary>
        public void BackToMark(float x, float face)
        {
            ClearStoryPose();
            StoryFacing = false;
            if (rb != null)
            {
                rb.simulated = true;
                rb.linearVelocity = Vector2.zero;
                rb.position = new Vector2(x, rb.position.y);
            }
            transform.position = new Vector3(x, transform.position.y, transform.position.z);
            SetFacing(face, true);
        }

        /// <summary>Lets the fighter go from its story pose: its own state poses it again.</summary>
        public void ClearStoryPose()
        {
            _storyPose = null;
            _storyFrom = null;
            Kneeling = false;
        }

        /// <summary>
        /// Poses the rig in the story pose (blending in from where it was); true when a story pose holds the fighter. Every drawn frame of every state
        /// comes by here first, so a fighter whose vanishing move was cut short is shown again here.
        /// </summary>
        bool StoryPoseOutput(float dt)
        {
            if (rig == null) return false;
            Reappear();
            if (_storyPose == null) return false;
            _storyT = Mathf.Min(StoryBlendSeconds, _storyT + Mathf.Max(0f, dt));
            float u = KMath.Apply(Ease.InOutQuad, StoryBlendSeconds <= 0f ? 1f : _storyT / StoryBlendSeconds);
            _storyTmp.CopyFrom(_storyPose);
            Pose.Blend(def, _storyFrom ?? _storyPose, _storyTmp, u, _display);
            ApplyGrip(_display);
            rig.Apply(_display);
            if (BareRig) rig.SecondaryHeadless(dt);
            else rig.Secondary(dt, Vector2.zero);
            return true;
        }
    }
}
