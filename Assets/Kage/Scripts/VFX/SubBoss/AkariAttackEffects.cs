using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The pictures and models of Akari's that her code draws with: the engraving of her rings and her flames, painted by Tools/kage_combat/akari_aura_atlas.py, and the modelled pieces of her cut-out
    /// (AkariPsbMotion). KageEditor.AkariEffectBuilder and AkariMeshBuilder fill it.
    /// </summary>
    public sealed class AkariAttackEffects : ScriptableObject
    {
        /// <summary>What <see cref="AkariRingMesh"/> and <see cref="AkariAura"/> draw with.</summary>
        public Texture2D ringRelief, flames;

        public Mesh openFan, closedFan, hannyaMask, haloCrown;
        public Material nearFan, farFan, nearClosed, farClosed, maskInk;

        static AkariAttackEffects _library;
        internal static AkariAttackEffects Library { get { Load(); return _library; } }

        /// <summary>Loads them (the splash's preload does, so her first attack doesn't wait for them).</summary>
        public static void Load()
        {
            if (_library == null) _library = Resources.Load<AkariAttackEffects>("AkariAttackEffects");
        }
    }
}
