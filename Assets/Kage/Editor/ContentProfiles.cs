using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Android;
using UnityEditor.AddressableAssets.Build.DataBuilders;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;

namespace KageEditor
{
    /// <summary>
    /// The Addressables settings of the project and its three profiles (ADR-0017). The groups are the same on every platform. What differs is where the groups
    /// that don't ship with the game's core are read from:
    /// <list type="bullet">
    /// <item><b>Desktop</b>: beside the game.</item>
    /// <item><b>Android</b>: beside the game too, until the Play Asset Delivery builder makes each group an on-demand asset pack of the app bundle.</item>
    /// <item><b>WebGL</b>: ServerData/WebGL, to be put on the CDN at the address in the profile's CdnUrl.</item>
    /// </list>
    /// </summary>
    public static class ContentProfiles
    {
        public const string Desktop = "Desktop", Android = "Android", WebGL = "WebGL";
        public const string Cdn = "CdnUrl", NoCdn = "<set the CDN address>";
        const string Pad = "Assets/PlayAssetDelivery/";

        static string Name(BuildTarget target) => target == BuildTarget.Android ? Android : target == BuildTarget.WebGL ? WebGL : Desktop;

        /// <summary>The settings, made if there are none, with everything this class decides set as it should be.</summary>
        public static AddressableAssetSettings Settings()
        {
            bool isNew = AddressableAssetSettingsDefaultObject.Settings == null;
            var settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
            if (isNew)
            {
                string made = settings.profileSettings.GetProfileId("Default");
                if (!string.IsNullOrEmpty(made)) settings.profileSettings.RenameProfile(made, Desktop);
            }
            var profiles = settings.profileSettings;
            string desktop = Profile(profiles, Desktop, null);
            if (!profiles.GetVariableNames().Contains(Cdn)) profiles.CreateValue(Cdn, NoCdn);
            string local = AddressableAssetSettings.kLocalBuildPathValue, read = AddressableAssetSettings.kLocalLoadPathValue;
            foreach (string name in new[] { Desktop, Android })
            {
                string id = Profile(profiles, name, desktop);
                Set(profiles, id, AddressableAssetSettings.kLocalBuildPath, local);
                Set(profiles, id, AddressableAssetSettings.kLocalLoadPath, read);
                Set(profiles, id, AddressableAssetSettings.kRemoteBuildPath, local);
                Set(profiles, id, AddressableAssetSettings.kRemoteLoadPath, read);
            }
            string web = Profile(profiles, WebGL, desktop);
            Set(profiles, web, AddressableAssetSettings.kLocalBuildPath, local);
            Set(profiles, web, AddressableAssetSettings.kLocalLoadPath, read);
            Set(profiles, web, AddressableAssetSettings.kRemoteBuildPath, AddressableAssetSettings.kRemoteBuildPathValue);
            Set(profiles, web, AddressableAssetSettings.kRemoteLoadPath, $"[{Cdn}]/[BuildTarget]");
            if (string.IsNullOrEmpty(settings.activeProfileId) || !profiles.GetAllProfileNames().Contains(profiles.GetProfileName(settings.activeProfileId))) settings.activeProfileId = desktop;

            // The player and its content are put out together, so the catalog ships with the player and the game asks no server at the start whether there is a newer one.
            if (settings.BuildRemoteCatalog) settings.BuildRemoteCatalog = false;
            if (!settings.DisableCatalogUpdateOnStartup) settings.DisableCatalogUpdateOnStartup = true;
            if (settings.MaxConcurrentWebRequests != 6) settings.MaxConcurrentWebRequests = 6;
            if (settings.BuildAddressablesWithPlayerBuild != AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer)
                settings.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer;

            // Play Asset Delivery, as Window/Asset Management/Addressables/Init Play Asset Delivery sets it up, without its dialog. Other platforms pass over it.
            if (!settings.InitializationObjects.Any(o => o is PlayAssetDeliveryInitializationSettings))
                settings.AddInitializationObject(Asset<PlayAssetDeliveryInitializationSettings>("InitObjects"));
            if (!settings.DataBuilders.Any(b => b is BuildScriptPlayAssetDelivery))
                settings.AddDataBuilder(Asset<BuildScriptPlayAssetDelivery>("DataBuilders"));
            return settings;
        }

        /// <summary>
        /// Makes the profile and the builder of a platform the active ones. For WebGL the CDN's address must be known: in the profile, as -cdnUrl on the command
        /// line, or in KAGE_CDN_URL.
        /// </summary>
        public static void Select(BuildTarget target)
        {
            var settings = Settings();
            string id = settings.profileSettings.GetProfileId(Name(target));
            settings.activeProfileId = id;
            int builder = settings.DataBuilders.FindIndex(b => target == BuildTarget.Android ? b is BuildScriptPlayAssetDelivery : b != null && b.GetType() == typeof(BuildScriptPackedMode));
            if (builder < 0) throw new InvalidOperationException($"The Addressables settings have no builder for {target}.");
            settings.ActivePlayerDataBuilderIndex = builder;
            if (target != BuildTarget.WebGL) return;

            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-cdnUrl");
            string url = at >= 0 && at + 1 < args.Length ? args[at + 1] : Environment.GetEnvironmentVariable("KAGE_CDN_URL");
            if (!string.IsNullOrEmpty(url)) Set(settings.profileSettings, id, Cdn, url.TrimEnd('/'));
            url = settings.profileSettings.GetValueByName(id, Cdn);
            if (!Uri.TryCreate(url, UriKind.Absolute, out var address) || (address.Scheme != Uri.UriSchemeHttps && address.Scheme != Uri.UriSchemeHttp))
                throw new InvalidOperationException($"No CDN to load the stages and weapons from: {Cdn} of the {WebGL} profile is \"{url}\". Set it in Window/Asset Management/Addressables/Profiles, or pass -cdnUrl https://...");
        }

        static string Profile(AddressableAssetProfileSettings profiles, string name, string copyFrom)
        {
            string id = profiles.GetProfileId(name);
            return string.IsNullOrEmpty(id) ? profiles.AddProfile(name, copyFrom) : id;
        }

        static void Set(AddressableAssetProfileSettings profiles, string id, string variable, string value)
        {
            if (profiles.GetValueByName(id, variable) != value) profiles.SetValue(id, variable, value);
        }

        static T Asset<T>(string folder) where T : ScriptableObject
        {
            string path = $"{Pad}{folder}/{typeof(T).Name}.asset";
            if (AssetDatabase.LoadAssetAtPath<T>(path) is { } made && made) return made;
            Directory.CreateDirectory(Pad + folder);
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<T>(), path);
            return AssetDatabase.LoadAssetAtPath<T>(path);
        }
    }
}
