using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Stands on a stage whose sky is light (Act III's pale yellow). There a struck fighter who turns white, as he does everywhere else, melts into the sky for
    /// the length of the hit-stop: under a bright sky he turns the red of Kage's scarf instead (<see cref="FighterRig.Flash"/>), and the white of the contact stands
    /// out against him.
    /// </summary>
    [ExecuteAlways]
    public sealed class BrightSky : MonoBehaviour
    {
        static int _standing;

        public static bool On => _standing > 0;

        /// <summary>What a white flash becomes.</summary>
        static readonly Color Struck = KMath.Hex("#B8141E");

        /// <summary>The colour a fighter flashes in: a pale one is taken for red under a bright sky, and one that means something by its colour stays.</summary>
        public static Color Flash(Color c) => On && Mathf.Min(c.r, Mathf.Min(c.g, c.b)) > .8f ? Struck : c;

        void OnEnable() => _standing++;
        void OnDisable() => _standing--;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => _standing = 0;
    }
}
