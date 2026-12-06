using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BBL.EditorTools
{
    /// <summary>
    /// 命令行 / CI 构建入口。GameCI 的 buildMethod 直接指向这里：
    /// BBL.EditorTools.CIBuild.PerformBuild
    /// </summary>
    public static class CIBuild
    {
        public static void PerformBuild()
        {
            Debug.Log("[BBL] CI 构建开始，目标 Android");

            if (!File.Exists(BLSetup.ScenePath))
            {
                Debug.Log("[BBL] 场景不存在，先生成：" + BLSetup.ScenePath);
                BLSetup.SetupProject();
            }

            bool inBuildSettings = false;
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            for (int i = 0; i < scenes.Length; i++)
                if (scenes[i].path == BLSetup.ScenePath) inBuildSettings = true;

            if (!inBuildSettings)
            {
                EditorBuildSettings.scenes = new EditorBuildSettingsScene[]
                {
                    new EditorBuildSettingsScene(BLSetup.ScenePath, true)
                };
            }

            BLSetup.ConfigureAndroid();

            if (!Directory.Exists("build")) Directory.CreateDirectory("build");
            string apkPath = "build/BattleBitLite.apk";

            BuildPlayerOptions opt = new BuildPlayerOptions();
            opt.scenes = new string[] { BLSetup.ScenePath };
            opt.locationPathName = apkPath;
            opt.target = BuildTarget.Android;
            opt.options = BuildOptions.None;

            BuildReport rep = null;
            try
            {
                rep = BuildPipeline.BuildPlayer(opt);
            }
            catch (System.Exception e)
            {
                Debug.LogError("[BBL] 构建抛异常: " + e.Message + "\n" + e.StackTrace);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }

            if (rep == null || rep.summary.result != BuildResult.Succeeded)
            {
                string r = rep == null ? "null" : rep.summary.result.ToString();
                Debug.LogError("[BBL] CI 构建失败: " + r);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }

            Debug.Log("[BBL] CI 构建成功 → " + apkPath);
        }

        /// <summary>只做工程初始化（用于诊断）。</summary>
        public static void InitOnly()
        {
            BLSetup.SetupProject();
            Debug.Log("[BBL] 初始化完成");
        }
    }
}
