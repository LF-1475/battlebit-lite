using UnityEngine;

namespace BBL
{
    /// <summary>
    /// 全局配置。所有需要运行时调整的参数集中在这里，避免散落魔数。
    /// </summary>
    public static class GameConfig
    {
        public const string GameVersion = "0.1.0";
        public const byte Protocol = 1;

        // ---------- 网络 ----------
        public const int DefaultPort = 27015;
        public const int MaxDuelPlayers = 2;     // 局域网单挑：1v1
        public const int SnapshotHz = 20;        // 主机快照频率
        public const int InputHz = 30;           // 客户端上行输入频率
        public const float NetTimeout = 8f;      // 心跳超时
        public const float NetRetryInterval = 0.25f;
        public const int NetMaxRetries = 8;
        public const int MaxPacketSize = 1200;   // 不分片，单包上限

        // ---------- 对局 ----------
        public const int BotAllies = 3;          // 单机队友机器人
        public const int BotEnemies = 4;         // 单机敌方机器人
        public const int KillsToWinSolo = 25;
        public const int KillsToWinDuel = 10;
        public const float MatchSeconds = 480f;
        public const float RespawnDelay = 3f;
        public const float SpawnProtection = 1.5f;

        // ---------- 手感 ----------
        public static float Sensitivity = 2.2f;      // 度 / 鼠标单位
        public static float AdsSensitivityScale = 0.6f;
        public static bool InvertY = false;
        /// <summary>水平视角反转（触屏滑动方向与视角转向相反时打开）。</summary>
        public static bool InvertLookX = true;
        public static bool ShowCrosshair = true;
        /// <summary>陀螺仪辅助转动视角。</summary>
        public static bool GyroAim = true;
        public static float GyroSens = 1.0f;
        /// <summary>默认的公网中继服务器。</summary>
        public const string DefaultServerIP = "107.151.245.78";
        /// <summary>公网中继服务器地址（留空=纯局域网直连）。</summary>
        public static string ServerIP = DefaultServerIP;

        /// <summary>玩家在装备界面选的主/副武器 Id。</summary>
        public static byte SelectedPrimary = 1;
        public static byte SelectedSecondary = 7;
        public static float BotDifficulty = 0.55f;   // 0..1

        // ---------- 画质 ----------
        public static int QualityTier = 2;      // 0 低 / 1 中 / 2 高
        public static float RenderScale = 1f;
        public static int TargetFps = 60;
        public static bool ShowFps = false;

        // ---------- 玩家名 ----------
        public const int MaxNameLength = 14;
        static string _name;

        public static string PlayerName
        {
            get
            {
                if (string.IsNullOrEmpty(_name)) _name = PlayerPrefs.GetString("bbl.name", "Operator");
                return _name;
            }
            set
            {
                string v = string.IsNullOrEmpty(value) ? "Operator" : value.Trim();
                if (v.Length > MaxNameLength) v = v.Substring(0, MaxNameLength);
                _name = v;
                PlayerPrefs.SetString("bbl.name", _name);
            }
        }

        public static bool IsMobilePlatform { get { return Application.isMobilePlatform; } }

        public static void Load()
        {
            QualityTier = PlayerPrefs.GetInt("bbl.quality", 2);
            RenderScale = PlayerPrefs.GetFloat("bbl.scale", 1f);
            TargetFps = PlayerPrefs.GetInt("bbl.fps", 60);
            Sensitivity = PlayerPrefs.GetFloat("bbl.sens", 2.2f);
            BotDifficulty = PlayerPrefs.GetFloat("bbl.botdiff", 0.55f);
            InvertLookX = PlayerPrefs.GetInt("bbl.invertx", 1) == 1;
            InvertY = PlayerPrefs.GetInt("bbl.inverty", 0) == 1;
            ServerIP = PlayerPrefs.GetString("bbl.server", DefaultServerIP);
            // 老版本把空地址存过盘：迁移一次，自动填上默认服务器
            if (PlayerPrefs.GetInt("bbl.server_migrated", 0) == 0)
            {
                if (string.IsNullOrEmpty(ServerIP)) ServerIP = DefaultServerIP;
                PlayerPrefs.SetInt("bbl.server_migrated", 1);
                PlayerPrefs.SetString("bbl.server", ServerIP);
            }
            GyroAim = PlayerPrefs.GetInt("bbl.gyro", 1) == 1;
            GyroSens = PlayerPrefs.GetFloat("bbl.gyrosens", 1f);
            SelectedPrimary = (byte)PlayerPrefs.GetInt("bbl.primary", 1);
            SelectedSecondary = (byte)PlayerPrefs.GetInt("bbl.secondary", 7);
        }

        public static void Save()
        {
            PlayerPrefs.SetInt("bbl.quality", QualityTier);
            PlayerPrefs.SetFloat("bbl.scale", RenderScale);
            PlayerPrefs.SetInt("bbl.fps", TargetFps);
            PlayerPrefs.SetFloat("bbl.sens", Sensitivity);
            PlayerPrefs.SetFloat("bbl.botdiff", BotDifficulty);
            PlayerPrefs.SetInt("bbl.invertx", InvertLookX ? 1 : 0);
            PlayerPrefs.SetInt("bbl.inverty", InvertY ? 1 : 0);
            PlayerPrefs.SetString("bbl.server", ServerIP ?? "");
            PlayerPrefs.SetInt("bbl.gyro", GyroAim ? 1 : 0);
            PlayerPrefs.SetFloat("bbl.gyrosens", GyroSens);
            PlayerPrefs.SetInt("bbl.primary", SelectedPrimary);
            PlayerPrefs.SetInt("bbl.secondary", SelectedSecondary);
            PlayerPrefs.Save();
        }
    }
}
