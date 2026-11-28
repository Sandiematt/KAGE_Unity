using UnityEngine;

namespace Kage
{
    /// <summary>
    /// A piece of a stage that story staging can change (SAN-148): a prop cue ("gate" → "open") reaches every prop with that id in the stage
    /// (<c>StageWorld</c> forwards the stager's prop cues). <paramref name="instant"/> is a skipped scene's end state: no animation.
    /// </summary>
    public abstract class StageProp : MonoBehaviour
    {
        /// <summary>The prop id the story script names ("gate").</summary>
        public abstract string Id { get; }

        /// <summary>The state it is in now ("closed", "open").</summary>
        public abstract string State { get; }

        public abstract void SetState(string state, bool instant);
    }
}
