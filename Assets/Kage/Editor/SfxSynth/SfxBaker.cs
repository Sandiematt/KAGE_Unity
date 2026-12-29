using System.IO;
using UnityEditor;
using UnityEngine;

namespace KageEditor.SfxSynth
{
    /// <summary>
    /// The legacy bake renders the combat bank (CombatBank.cs: the arena game's sounds, with the ElevenLabs takes in
    /// Tools/sfx/combat/takes layered on the campaign's own moves) into Resources/Audio/SFX, replacing the clips in the folders it owns and the
    /// menus' click, then reimports them. The HUD, the other UI clips, the voices and the stage ambience are left alone.
    /// Rebuild the shipped procedural bank with Tools/sfx/combat/generate_all.py.
    /// </summary>
    public static class SfxBaker
    {
        const string Root = "Assets/Kage/Resources/Audio/SFX", MenuRoot = Kage.CoreContent.Root + "Audio/SFX";
        const string Takes = "Tools/sfx/combat/takes";

        [MenuItem("Kage/Audio/Legacy/Bake Arena Combat Sounds")]
        public static void Bake()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Leave Play mode before baking the combat sounds.");
                return;
            }
            CombatBake.Run(Path.GetFullPath(Root), Path.GetFullPath(Takes), Debug.Log, Path.GetFullPath(MenuRoot));
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
        }
    }
}
