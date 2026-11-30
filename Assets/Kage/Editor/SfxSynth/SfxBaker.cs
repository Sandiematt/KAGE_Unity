using System.IO;
using UnityEditor;
using UnityEngine;

namespace KageEditor.SfxSynth
{
    /// <summary>
    /// <c>Kage ▸ Audio ▸ Bake Combat Sounds</c>: renders the combat bank (CombatBank.cs: the arena game's sounds, with the ElevenLabs takes in
    /// Tools/sfx/combat/takes layered on the campaign's own moves) into Resources/Audio/SFX, replacing the clips in the folders it owns and the
    /// menus' click, then reimports them. The HUD, the other UI clips, the voices and the stage ambience are left alone.
    /// The combat clips are removed from the game for now (2026-11-30: the fight sounds only through its HUD while they are redesigned), so
    /// running this brings every combat sound back; SfxBankTests.TheFightIsSilentButTheHud then fails until that is the plan.
    /// </summary>
    public static class SfxBaker
    {
        const string Root = "Assets/Kage/Resources/Audio/SFX";
        const string Takes = "Tools/sfx/combat/takes";

        [MenuItem("Kage/Audio/Bake Combat Sounds")]
        public static void Bake()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Leave Play mode before baking the combat sounds.");
                return;
            }
            CombatBake.Run(Path.GetFullPath(Root), Path.GetFullPath(Takes), Debug.Log);
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
        }
    }
}
