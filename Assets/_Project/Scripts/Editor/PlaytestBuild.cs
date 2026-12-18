using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Chain.Editor
{
    public static class PlaytestBuild
    {
        [MenuItem("CHAIN/Build M4 Windows")]
        public static void Windows()
        {
            string folder = Path.GetFullPath("Builds/CHAIN-M4");
            Directory.CreateDirectory(folder);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { "Assets/_Project/Scenes/Movement.unity" },
                locationPathName = Path.Combine(folder,"CHAIN.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.StrictMode
            });
            if (report.summary.result!=BuildResult.Succeeded)
                throw new System.Exception("M4 Windows build failed: "+report.summary.result);
            File.Copy("docs/TESTER.txt",Path.Combine(folder,"START-HERE.txt"),true);
            Debug.Log("M4 Windows build ready");
        }
    }
}
