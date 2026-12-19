using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SolarExplorer.Editor
{
    public static class MobileBuilds
    {
        [MenuItem("Solar Explorer/Build/Android Test APK")]
        public static void Android()
        {
            if(EditorUserBuildSettings.buildAppBundle || EditorUserBuildSettings.exportAsGoogleAndroidProject)
                throw new InvalidOperationException("Turn off App Bundle and Export Project for a local APK.");
            Build(BuildTarget.Android,"Builds/Android/SolarExplorer.apk");
        }

        [MenuItem("Solar Explorer/Build/Export iOS Xcode Project")]
        public static void IOS()
        {
            int.TryParse(PlayerSettings.iOS.buildNumber, out var build);
            SolarTestFlight.Prepare(Math.Max(1,build));
            Build(BuildTarget.iOS,"Builds/iOS");
        }

        private static void Build(BuildTarget platform,string output)
        {
            if(EditorUserBuildSettings.activeBuildTarget!=platform)
                throw new InvalidOperationException("Switch to "+platform+" in File > Build Profiles first.");
            if(platform!=BuildTarget.iOS) ProjectChecks.Validate();
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes=new[]{ProjectChecks.ScenePath}, locationPathName=output, target=platform,
                options=BuildOptions.None
            });
            if(report.summary.result!=BuildResult.Succeeded)
                throw new InvalidOperationException(platform+" build "+report.summary.result);
            Debug.Log("MOBILE_BUILD_PASSED "+platform+" "+Path.GetFullPath(output));
        }
    }
}
