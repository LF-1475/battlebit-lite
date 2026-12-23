using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace BBL
{
    /// <summary>
    /// 游戏内更新检查：启动时向自己的服务器拉 version.json，
    /// 发现新版本就在主菜单提示，一键打开下载。
    /// </summary>
    public class Updater : MonoBehaviour
    {
        public static Updater I;

        [System.Serializable]
        class VersionInfo
        {
            public string version;
            public string apk;
            public string notes;
        }

        public bool UpdateAvailable { get; private set; }
        public string LatestVersion { get; private set; }
        public string LatestUrl { get; private set; }
        public string Notes { get; private set; }
        public bool Checking { get; private set; }
        public bool ServerOnline { get; private set; }
        public string LastError { get; private set; }

        void Awake() { I = this; }

        public void Check()
        {
            if (Checking) return;
            if (string.IsNullOrEmpty(GameConfig.ServerIP))
            {
                ServerOnline = false;
                LastError = "未配置服务器";
                return;
            }
            StartCoroutine(CheckRoutine());
        }

        IEnumerator CheckRoutine()
        {
            Checking = true;
            LastError = "";
            string url = "http://" + GameConfig.ServerIP.Trim() + ":8080/version.json";

            using (UnityWebRequest req = UnityWebRequest.Get(url))
            {
                req.timeout = 6;
                yield return req.SendWebRequest();

                if (req.isNetworkError || req.isHttpError)
                {
                    ServerOnline = false;
                    LastError = "检查更新失败";
                    Checking = false;
                    yield break;
                }

                ServerOnline = true;

                VersionInfo info = null;
                try { info = JsonUtility.FromJson<VersionInfo>(req.downloadHandler.text); }
                catch (System.Exception) { }

                if (info == null || string.IsNullOrEmpty(info.version))
                {
                    LastError = "版本信息无效";
                    Checking = false;
                    yield break;
                }

                LatestVersion = info.version;
                LatestUrl = info.apk;
                Notes = info.notes;
                UpdateAvailable = info.version != Application.version;
            }

            Checking = false;
        }

        public void OpenDownload()
        {
            if (!string.IsNullOrEmpty(LatestUrl))
                Application.OpenURL(LatestUrl);
        }
    }
}
