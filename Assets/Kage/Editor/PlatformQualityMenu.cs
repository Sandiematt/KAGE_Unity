using Kage;
using UnityEditor;

namespace KageEditor
{
    /// <summary>Plays the game in the Editor with the mobile/WebGL limits (<see cref="PlatformQuality"/>). Lasts until the Editor closes.</summary>
    [InitializeOnLoad]
    static class PlatformQualityMenu
    {
        const string Path = "KAGE/Performance/Preview Mobile and WebGL Limits", Key = "Kage.PreviewMobileLimits";

        static PlatformQualityMenu() => Apply();

        static void Apply() => PlatformQuality.Override = SessionState.GetBool(Key, false) ? true : (bool?)null;

        [MenuItem(Path)]
        static void Toggle()
        {
            SessionState.SetBool(Key, !SessionState.GetBool(Key, false));
            Apply();
        }

        [MenuItem(Path, true)]
        static bool Ticked()
        {
            Menu.SetChecked(Path, SessionState.GetBool(Key, false));
            return !EditorApplication.isPlaying;
        }
    }
}
