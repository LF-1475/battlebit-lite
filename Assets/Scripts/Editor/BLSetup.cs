#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace BBL.EditorTools
{
    /// <summary>
    /// 一键工程配置：建场景、配构建设置、配 Android 参数、配 shader 白名单。
    /// 菜单位置：菜单栏 BattleBitLite。
    /// </summary>
    public static class BLSetup
    {
        public const string ScenePath = "Assets/Scenes/Main.unity";
        public const string OutDir = "Build";

        [MenuItem("BattleBitLite/① 初始化项目（场景 + PlayerSettings）", false, 1)]
        public static void SetupProject()
        {
            if (!Directory.Exists("Assets/Scenes")) Directory.CreateDirectory("Assets/Scenes");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject root = new GameObject("GameRoot");
            root.AddComponent<GameRoot>();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();

            EditorBuildSettings.scenes = new EditorBuildSettingsScene[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };

            PlayerSettings.companyName = "BBL Studio";
            PlayerSettings.productName = "BattleBit Lite";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.runInBackground = true;

            EnsureShaders();

            Debug.Log("[BBL] 初始化完成：场景 " + ScenePath + "，已加入 Build Settings。");
        }

        [MenuItem("BattleBitLite/② 配置 Android（IL2CPP / ARM64 / 横屏）", false, 2)]
        public static void ConfigureAndroid()
        {
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.bbl.battlebitlite");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel22;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetApiCompatibilityLevel(BuildTargetGroup.Android, ApiCompatibilityLevel.NET_4_6);

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            PlayerSettings.Android.forceInternetPermission = true;
            PlayerSettings.Android.forceSDCardPermission = false;

            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new GraphicsDeviceType[]
            {
                GraphicsDeviceType.OpenGLES3,
                GraphicsDeviceType.OpenGLES2
            });

            PlayerSettings.graphicsJobs = false;
            PlayerSettings.MTRendering = true;

            Debug.Log("[BBL] Android 参数已配置：IL2CPP + ARMv7/ARM64 + OpenGLES3 + 横屏。");
        }

        [MenuItem("BattleBitLite/③ 构建 Android APK", false, 3)]
        public static void BuildAndroid()
        {
            ConfigureAndroid();
            Directory.CreateDirectory(OutDir + "/Android");

            BuildPlayerOptions opt = new BuildPlayerOptions();
            opt.scenes = new string[] { ScenePath };
            opt.locationPathName = OutDir + "/Android/BattleBitLite.apk";
            opt.target = BuildTarget.Android;
            opt.options = BuildOptions.None;

            BuildReport rep = BuildPipeline.BuildPlayer(opt);
            Debug.Log("[BBL] Android 构建结果: " + rep.summary.result + " → " + opt.locationPathName);
        }

        [MenuItem("BattleBitLite/④ 构建 Windows 64 位", false, 4)]
        public static void BuildWindows()
        {
            Directory.CreateDirectory(OutDir + "/Windows");

            BuildPlayerOptions opt = new BuildPlayerOptions();
            opt.scenes = new string[] { ScenePath };
            opt.locationPathName = OutDir + "/Windows/BattleBitLite.exe";
            opt.target = BuildTarget.StandaloneWindows64;
            opt.options = BuildOptions.None;

            BuildReport rep = BuildPipeline.BuildPlayer(opt);
            Debug.Log("[BBL] Windows 构建结果: " + rep.summary.result + " → " + opt.locationPathName);
        }

        [MenuItem("BattleBitLite/⑤ 检查工程配置", false, 5)]
        public static void CheckProject()
        {
            string report = "";
            report += "场景存在: " + File.Exists(ScenePath) + "\n";
            report += "包名: " + PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android) + "\n";
            report += "后端: " + PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android) + "\n";
            report += "架构: " + PlayerSettings.Android.targetArchitectures + "\n";
            report += "最小 API: " + PlayerSettings.Android.minSdkVersion + "\n";
            report += "Standard Shader: " + (Shader.Find("Standard") != null) + "\n";
            report += "Unlit/Color: " + (Shader.Find("Unlit/Color") != null) + "\n";
            report += "Sprites/Default: " + (Shader.Find("Sprites/Default") != null) + "\n";
            Debug.Log("[BBL] 配置检查：\n" + report);
        }

        // ------------------------------------------------------------------
        static void EnsureShaders()
        {
            string[] wanted =
            {
                "Standard", "Unlit/Color", "Sprites/Default",
                "Legacy Shaders/Diffuse", "Mobile/Diffuse"
            };

            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (assets == null || assets.Length == 0)
            {
                Debug.LogWarning("[BBL] 读不到 GraphicsSettings.asset，跳过 shader 白名单。");
                return;
            }

            SerializedObject so = new SerializedObject(assets[0]);
            SerializedProperty arr = so.FindProperty("m_AlwaysIncludedShaders");
            if (arr == null) return;

            List<string> have = new List<string>();
            for (int i = 0; i < arr.arraySize; i++)
            {
                Object o = arr.GetArrayElementAtIndex(i).objectReferenceValue;
                if (o != null) have.Add(o.name);
            }

            bool changed = false;
            for (int i = 0; i < wanted.Length; i++)
            {
                if (have.Contains(wanted[i])) continue;
                Shader sh = Shader.Find(wanted[i]);
                if (sh == null) continue;
                arr.InsertArrayElementAtIndex(arr.arraySize);
                arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = sh;
                changed = true;
            }

            if (changed)
            {
                so.ApplyModifiedProperties();
                AssetDatabase.SaveAssets();
                Debug.Log("[BBL] 已把用到的 shader 加入 Always Included Shaders（防止打包后材质变粉）。");
            }
        }
    }
}
#endif
