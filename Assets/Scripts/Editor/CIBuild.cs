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
            ApplySigning();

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

        /// <summary>用仓库根目录的 user.keystore + signing.txt 配置固定签名。</summary>
        static void ApplySigning()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string ks = Path.Combine(root, "user.keystore");
            string cfg = Path.Combine(root, "signing.txt");

            if (!File.Exists(ks) || !File.Exists(cfg))
            {
                Debug.LogWarning("[BBL] 缺 user.keystore 或 signing.txt，将使用默认 debug 签名（每次不同，无法覆盖安装）");
                return;
            }

            string[] lines = File.ReadAllLines(cfg);
            if (lines.Length < 3)
            {
                Debug.LogWarning("[BBL] signing.txt 行数不足，跳过固定签名");
                return;
            }

            string pass = lines[0].Trim();
            string alias = lines[1].Trim();
            string aliasPass = lines[2].Trim();

            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = ks;
            PlayerSettings.Android.keystorePass = pass;
            PlayerSettings.Android.keyaliasName = alias;
            PlayerSettings.Android.keyaliasPass = string.IsNullOrEmpty(aliasPass) ? pass : aliasPass;

            // GameCI 容器不透传 GITHUB_RUN_NUMBER，改从工作区 version.txt 读
            int code = 0;
            string vf = Path.Combine(root, "version.txt");
            if (File.Exists(vf)) int.TryParse(File.ReadAllText(vf).Trim(), out code);
            if (code <= 0)
            {
                string run = System.Environment.GetEnvironmentVariable("GITHUB_RUN_NUMBER");
                int.TryParse(run, out code);
            }
            if (code > 0)
            {
                PlayerSettings.Android.bundleVersionCode = code;
                PlayerSettings.bundleVersion = "1.0." + code;
            }

            Debug.Log("[BBL] 固定签名已启用 alias=" + alias + " keystore=" + ks +
                      " versionCode=" + PlayerSettings.Android.bundleVersionCode);
        }

        /// <summary>只做工程初始化（用于诊断）。</summary>
        public static void InitOnly()
        {
            BLSetup.SetupProject();
            Debug.Log("[BBL] 初始化完成");
        }
    }
}
