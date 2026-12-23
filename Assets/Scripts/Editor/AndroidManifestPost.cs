#if UNITY_EDITOR
using System.IO;
using UnityEditor.Android;
using UnityEngine;

namespace BBL.EditorTools
{
    /// <summary>
    /// Gradle 生成后向 AndroidManifest 注入 usesCleartextTraffic。
    /// 不能直接放 Assets/Plugins/Android/AndroidManifest.xml——那会覆盖 Unity 默认的启动 Activity。
    /// </summary>
    public class AndroidManifestPost : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder { get { return 100; } }

        public void OnPostGenerateGradleAndroidProject(string basePath)
        {
            string path = Path.Combine(basePath, "src/main/AndroidManifest.xml");
            if (!File.Exists(path))
            {
                Debug.LogWarning("[BBL] 未找到 AndroidManifest.xml: " + path);
                return;
            }

            string xml = File.ReadAllText(path);
            if (xml.Contains("usesCleartextTraffic"))
            {
                Debug.Log("[BBL] AndroidManifest 已包含 usesCleartextTraffic");
                return;
            }

            xml = xml.Replace("<application", "<application android:usesCleartextTraffic=\"true\"");
            File.WriteAllText(path, xml);
            Debug.Log("[BBL] 已注入 usesCleartextTraffic（保留 UnityPlayerActivity）");
        }
    }
}
#endif
