using System;
using System.Globalization;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace SolarExplorer.Editor
{
    public static class SolarTestFlight
    {
        public const string Identifier = "com.viperiastudios.solarexplorer";
        private const string IconPath = "Assets/SolarExplorer/SolarExplorerIcon.png";

        // Unity Build Automation calls this method before exporting the Xcode project.
        public static void PreExport()
        {
            var raw = Environment.GetEnvironmentVariable("UCB_BUILD_NUMBER");
            if (!int.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out var number) || number < 1)
                throw new BuildFailedException("UCB_BUILD_NUMBER must be a positive integer.");
            Prepare(number);
        }

        public static void Prepare(int number)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.iOS)
                throw new BuildFailedException("Choose the iOS build profile before exporting.");
            if (PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.iOS) != Identifier)
                throw new BuildFailedException("Unexpected Solar Explorer iOS identifier.");
            if (number < 1) throw new BuildFailedException("Invalid iOS build number.");

            ProjectChecks.Validate();
            AssignIcons();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ProjectChecks.ScenePath, true) };
            PlayerSettings.iOS.buildNumber = number.ToString(CultureInfo.InvariantCulture);
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            EditorUserBuildSettings.development = false;
            EditorUserBuildSettings.allowDebugging = false;
            EditorUserBuildSettings.connectProfiler = false;
            EditorUserBuildSettings.buildWithDeepProfilingSupport = false;
            AssetDatabase.SaveAssets();
            Debug.Log($"SOLAR_IOS_READY {Identifier} {PlayerSettings.bundleVersion} ({number})");
        }

        private static void AssignIcons()
        {
            var importer = AssetImporter.GetAtPath(IconPath) as TextureImporter;
            if (importer == null) throw new BuildFailedException("Missing Solar Explorer app icon.");
            if (importer.mipmapEnabled || importer.alphaSource != TextureImporterAlphaSource.None ||
                importer.textureCompression != TextureImporterCompression.Uncompressed ||
                importer.npotScale != TextureImporterNPOTScale.None || importer.maxTextureSize < 1024)
            {
                importer.mipmapEnabled = false;
                importer.alphaSource = TextureImporterAlphaSource.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }
            var image = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (image == null || image.width != image.height || image.width < 1024)
                throw new BuildFailedException("Use a square icon at least 1024 pixels wide.");

            int slots = 0;
            bool storeIcon = false;
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.iOS))
            {
                var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.iOS, kind);
                foreach (var icon in icons)
                {
                    icon.SetTexture(image);
                    storeIcon |= icon.width == 1024 && icon.height == 1024;
                    slots++;
                }
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.iOS, kind, icons);
            }
            if (!storeIcon) throw new BuildFailedException("No 1024px App Store icon slot.");
            Debug.Log($"SOLAR_IOS_ICONS {slots} iOS slots including the App Store icon.");
        }
    }
}
