using UnityEngine;

namespace Kage
{
    /// <summary>Putting a fighter out of the fight for good (a stretch removes its fallen foes, SAN-89).</summary>
    public partial class Fighter
    {
        /// <summary>
        /// Takes the fighter out of play: a physical fall or knock-out ragdoll is put back on the rig (its container would otherwise
        /// be left behind), it leaves every target list, and the object is switched off, so no hit test finds it. The caller removes it from
        /// <c>ctx.Fighters</c> and destroys it.
        /// <para>The target lists are only made anew at the start of the next step (<see cref="PickTarget"/>). The HUD's prompts read them on drawn frames
        /// before that, when the object is already destroyed, so it is taken out of them here.</para>
        /// </summary>
        public void Dismiss()
        {
            if (_ragdoll != null) { _ragdoll.Restore(); _ragdoll = null; }
            if (ctx != null) foreach (var other in ctx.Fighters) if (other != null) other.Targets.Remove(this);
            gameObject.SetActive(false);
        }
    }
}
