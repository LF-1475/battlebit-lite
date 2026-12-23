using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BBL
{
    /// <summary>
    /// 主菜单：单人战役 / 创建局域网房间 / 加入房间 / 设置。
    /// 全部代码构建，不依赖预制体与美术资源。
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        Canvas _canvas;
        RectTransform _root;
        RectTransform _joinPanel;
        RectTransform _settingsPanel;
        RectTransform _loadoutPanel;
        readonly System.Collections.Generic.List<Button> _wpnBtns = new System.Collections.Generic.List<Button>();
        readonly System.Collections.Generic.List<byte> _wpnIds = new System.Collections.Generic.List<byte>();
        InputField _ipField;
        Text _status;
        Text _sensText;
        Text _qualityText;
        Text _fpsText;
        Text _invertText;
        Text _gyroText;
        Text _scanResult;
        InputField _serverField;
        Button _updateBtn;
        Text _updateLabel;
        Text _localIpText;
        readonly List<string> _ips = new List<string>();

        public static MainMenuUI Create()
        {
            Canvas c = UIFactory.MakeCanvas("MenuCanvas", 100);
            MainMenuUI m = c.gameObject.AddComponent<MainMenuUI>();
            m._canvas = c;
            m.Build();
            return m;
        }

        void Build()
        {
            const float CX = 0f;
            _root = UIFactory.GradientBg(_canvas.GetComponent<RectTransform>(), "Bg",
                                         new Color(0.11f, 0.13f, 0.17f, 1f),
                                         new Color(0.035f, 0.04f, 0.055f, 1f)).rectTransform;

            // 背景装饰条
            UIFactory.Box(_root, "stripeA", new Color(1f, 0.55f, 0.22f, 0.9f), new Vector2(0f, 0f),
                          new Vector2(0f, 40f), new Vector2(2000f, 4f));
            UIFactory.Box(_root, "stripeB", new Color(0.3f, 0.55f, 0.75f, 0.9f), new Vector2(1f, 1f),
                          new Vector2(0f, -40f), new Vector2(2000f, 4f));

            UIFactory.Label(_root, "title", "BATTLEBIT  LITE", 62, new Color(0.96f, 0.96f, 0.98f),
                            new Vector2(0f, 1f), new Vector2(0f, -110f), new Vector2(1000f, 80f), TextAnchor.MiddleCenter);
            UIFactory.Label(_root, "sub", "低多边形战术 FPS · 单机战役 / 局域网 1v1", 22,
                            new Color(0.65f, 0.7f, 0.78f), new Vector2(0f, 1f), new Vector2(0f, -158f),
                            new Vector2(1000f, 34f), TextAnchor.MiddleCenter);

            float y = 30f;
            const float step = 74f;
            Vector2 size = new Vector2(320f, 58f);

            Button ub = UIFactory.Btn(_root, "发现新版本", new Vector2(1f, 1f), new Vector2(-170f, -40f),
                                     new Vector2(310f, 48f), () => { if (Updater.I != null) Updater.I.OpenDownload(); },
                                     new Color(0.2f, 0.45f, 0.28f, 0.97f));
            _updateBtn = ub;
            _updateLabel = ub.GetComponentInChildren<Text>();
            _updateBtn.gameObject.SetActive(false);

            UIFactory.Btn(_root, "单人战役", new Vector2(0.5f, 0.5f), new Vector2(CX - 330f, y), size, OnSolo);
            y -= step;
            UIFactory.Btn(_root, "装备 / 选枪", new Vector2(0.5f, 0.5f), new Vector2(CX + 330f, 30f), size, OnLoadoutOpen);
            UIFactory.Btn(_root, "创建局域网房间", new Vector2(0.5f, 0.5f), new Vector2(CX - 330f, y), size, OnHost);
            y -= step;
            UIFactory.Btn(_root, "加入房间", new Vector2(0.5f, 0.5f), new Vector2(CX - 330f, y), size, OnJoinOpen);
            y -= step;
            UIFactory.Btn(_root, "设置", new Vector2(0.5f, 0.5f), new Vector2(CX - 330f, y), size, OnSettingsOpen);
            y -= step;
            UIFactory.Btn(_root, "退出", new Vector2(0.5f, 0.5f), new Vector2(CX - 330f, y), size, OnQuit);

            // 右侧信息栏
            RectTransform info = UIFactory.Rect(_root, "info", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                                new Vector2(300f, 0f), new Vector2(420f, 420f));
            Image ibg = info.gameObject.AddComponent<Image>();
            ibg.color = new Color(0.11f, 0.13f, 0.16f, 0.9f);
            ibg.raycastTarget = false;

            UIFactory.Label(info, "ih", "本机信息", 24, new Color(1f, 0.72f, 0.4f),
                            new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(380f, 34f), TextAnchor.MiddleLeft);

            _localIpText = UIFactory.Label(info, "ip", "", 20, new Color(0.85f, 0.9f, 0.95f),
                                           new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(380f, 120f),
                                           TextAnchor.UpperLeft);
            UIFactory.Label(info, "tips",
                            "· 单人：4v4 团队死斗\n· 联机：一房两人单挑\n· 手机与 PC 可同房对战\n· 武器：8 把（步枪 / 狙 / 冲锋 / 霰弹 / 机枪 / 手枪）",
                            17, new Color(0.62f, 0.67f, 0.73f), new Vector2(0.5f, 0f), new Vector2(0f, 78f),
                            new Vector2(380f, 150f), TextAnchor.UpperLeft);

            _status = UIFactory.Label(_root, "status", "", 20, new Color(1f, 0.55f, 0.35f),
                                      new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(1100f, 40f),
                                      TextAnchor.MiddleCenter);

            // ---- 加入房间面板 ----
            _joinPanel = Panel("加入房间", 680f, 460f, "输入主机 IP，或点「搜索局域网」自动发现");

            _ipField = UIFactory.TextField(_joinPanel, "192.168.1.100", new Vector2(0.5f, 0.5f),
                                           new Vector2(0f, -10f), new Vector2(420f, 54f));
            _ipField.text = "192.168.1.100";

            UIFactory.Btn(_joinPanel, "搜索局域网", new Vector2(0.5f, 0.5f), new Vector2(-130f, -70f),
                          new Vector2(200f, 48f), OnScanLan);
            UIFactory.Btn(_joinPanel, "刷新房间列表", new Vector2(0.5f, 0.5f), new Vector2(130f, -70f),
                          new Vector2(200f, 48f), OnRefreshRooms);

            _scanResult = UIFactory.Label(_joinPanel, "scan", "", 17, new Color(0.75f, 0.9f, 1f),
                                          new Vector2(0.5f, 0.5f), new Vector2(0f, -120f), new Vector2(560f, 60f),
                                          TextAnchor.MiddleCenter);

            UIFactory.Btn(_joinPanel, "连接", new Vector2(0.5f, 0.5f), new Vector2(-110f, -180f),
                          new Vector2(170f, 52f), OnJoinConfirm);
            UIFactory.Btn(_joinPanel, "取消", new Vector2(0.5f, 0.5f), new Vector2(110f, -180f),
                          new Vector2(170f, 52f), () => _joinPanel.gameObject.SetActive(false));

            // ---- 设置面板 ----
            _settingsPanel = Panel("设置", 660f, 640f, "手感与画质");

            _sensText = UIFactory.Label(_settingsPanel, "sens", "", 22, Color.white,
                                        new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(540f, 40f),
                                        TextAnchor.MiddleCenter);
            UIFactory.Btn(_settingsPanel, "-", new Vector2(0.5f, 0.5f), new Vector2(-240f, 60f),
                          new Vector2(56f, 48f), () => ChangeSens(-0.2f));
            UIFactory.Btn(_settingsPanel, "+", new Vector2(0.5f, 0.5f), new Vector2(240f, 60f),
                          new Vector2(56f, 48f), () => ChangeSens(0.2f));

            _qualityText = UIFactory.Label(_settingsPanel, "quality", "", 22, Color.white,
                                           new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(540f, 40f),
                                           TextAnchor.MiddleCenter);
            UIFactory.Btn(_settingsPanel, "切换画质", new Vector2(0.5f, 0.5f), new Vector2(0f, -54f),
                          new Vector2(220f, 48f), CycleQuality);

            _fpsText = UIFactory.Label(_settingsPanel, "fps", "", 22, Color.white,
                                       new Vector2(0.5f, 0.5f), new Vector2(0f, -120f), new Vector2(540f, 40f),
                                       TextAnchor.MiddleCenter);
            UIFactory.Btn(_settingsPanel, "切换帧率", new Vector2(0.5f, 0.5f), new Vector2(0f, -172f),
                          new Vector2(220f, 48f), CycleFps);

            _invertText = UIFactory.Label(_settingsPanel, "invert", "", 22, Color.white,
                                          new Vector2(0.5f, 0.5f), new Vector2(0f, -186f), new Vector2(540f, 40f),
                                          TextAnchor.MiddleCenter);
            UIFactory.Btn(_settingsPanel, "切换视角方向", new Vector2(0.5f, 0.5f), new Vector2(-120f, -238f),
                          new Vector2(200f, 48f), ToggleInvertLook);
            UIFactory.Btn(_settingsPanel, "重置键位", new Vector2(0.5f, 0.5f), new Vector2(120f, -238f),
                          new Vector2(160f, 48f), ResetButtons);

            _gyroText = UIFactory.Label(_settingsPanel, "gyro", "", 22, Color.white,
                                        new Vector2(0.5f, 0.5f), new Vector2(0f, -288f), new Vector2(540f, 40f),
                                        TextAnchor.MiddleCenter);
            UIFactory.Btn(_settingsPanel, "陀螺仪开关", new Vector2(0.5f, 0.5f), new Vector2(-120f, -336f),
                          new Vector2(180f, 46f), ToggleGyro);
            UIFactory.Btn(_settingsPanel, "陀螺仪+", new Vector2(0.5f, 0.5f), new Vector2(90f, -336f),
                          new Vector2(110f, 46f), () => ChangeGyro(0.25f));
            UIFactory.Label(_settingsPanel, "srvlbl", "公网中继服务器（留空 = 纯局域网直连）", 19,
                            new Color(0.75f, 0.85f, 0.95f), new Vector2(0.5f, 0.5f), new Vector2(0f, -392f),
                            new Vector2(560f, 30f), TextAnchor.MiddleCenter);
            _serverField = UIFactory.TextField(_settingsPanel, "例如 107.151.245.78",
                                               new Vector2(0.5f, 0.5f), new Vector2(0f, -436f),
                                               new Vector2(420f, 50f));
            _serverField.text = GameConfig.ServerIP;

            UIFactory.Btn(_settingsPanel, "完成", new Vector2(0.5f, 0.5f), new Vector2(0f, -520f),
                          new Vector2(170f, 52f), SaveSettingsAndClose);

            BuildLoadoutPanel();

            _joinPanel.gameObject.SetActive(false);
            _settingsPanel.gameObject.SetActive(false);
            _loadoutPanel.gameObject.SetActive(false);

            RefreshTexts();
        }

        RectTransform Panel(string title, float w, float h, string subtitle)
        {
            RectTransform p = UIFactory.Rect(_root, "panel_" + title, new Vector2(0.5f, 0.5f),
                                             new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, h));
            Image bg = p.gameObject.AddComponent<Image>();
            bg.color = new Color(0.09f, 0.11f, 0.14f, 0.985f);

            UIFactory.Label(p, "ph", title, 34, new Color(1f, 0.72f, 0.4f), new Vector2(0.5f, 1f),
                            new Vector2(0f, -44f), new Vector2(w - 40f, 46f), TextAnchor.MiddleCenter);
            UIFactory.Label(p, "ps", subtitle, 18, new Color(0.6f, 0.65f, 0.72f), new Vector2(0.5f, 1f),
                            new Vector2(0f, -86f), new Vector2(w - 40f, 32f), TextAnchor.MiddleCenter);
            return p;
        }

        // ------------------------------------------------------------------
        void OnSolo()
        {
            if (GameRoot.I == null) return;
            GameRoot.I.StartSolo();
        }

        void OnHost()
        {
            if (GameRoot.I == null) return;
            GameRoot.I.RoomName = GameConfig.PlayerName + " 的房间";
            GameRoot.I.StartHost();
        }

        void OnJoinOpen()
        {
            _joinPanel.gameObject.SetActive(true);
        }

        void OnRefreshRooms()
        {
            if (GameRoot.I == null) return;
            GameRoot.I.QueryRooms();
            if (_scanResult != null) _scanResult.text = "正在查询…";
        }

        void OnScanLan()
        {
            if (GameRoot.I == null) return;
            GameRoot.I.StartScan();
            _scanResult.text = "搜索中…";
        }

        void OnJoinConfirm()
        {
            if (GameRoot.I == null) return;
            string ip = _ipField.text != null ? _ipField.text.Trim() : "";
            if (ip.Length < 3)
            {
                SetStatus("请输入主机 IP");
                return;
            }
            _joinPanel.gameObject.SetActive(false);
            GameRoot.I.StartClient(ip);
        }

        void BuildLoadoutPanel()
        {
            _loadoutPanel = Panel("装备", 780f, 580f, "点一把枪装备为主武器（右下角「切枪」可在主/副武器间切换）");

            byte[] ids = { WeaponCatalog.IdAR, WeaponCatalog.IdSCAR, WeaponCatalog.IdMP7,
                           WeaponCatalog.IdSVD, WeaponCatalog.IdAWM, WeaponCatalog.IdM249,
                           WeaponCatalog.IdShotgun };

            for (int i = 0; i < ids.Length; i++)
            {
                byte id = ids[i];
                WeaponDef d = WeaponCatalog.Get(id);
                int col = i % 3;
                int row = i / 3;
                float px = -250f + col * 250f;
                float py = 70f - row * 96f;

                string label = d.Name + "\n" + d.Damage + " 伤害 · " + d.Rpm + " RPM · " + d.Magazine + " 发";
                Button b = UIFactory.Btn(_loadoutPanel, label, new Vector2(0.5f, 0.5f),
                                         new Vector2(px, py), new Vector2(232f, 84f),
                                         () => SelectPrimary(id));
                _wpnBtns.Add(b);
                _wpnIds.Add(id);
            }

            UIFactory.Btn(_loadoutPanel, "关闭", new Vector2(0.5f, 0.5f), new Vector2(0f, -200f),
                          new Vector2(170f, 52f), () =>
                          {
                              GameConfig.Save();
                              _loadoutPanel.gameObject.SetActive(false);
                              RefreshLoadoutButtons();
                          });

            RefreshLoadoutButtons();
        }

        void SelectPrimary(byte id)
        {
            GameConfig.SelectedPrimary = id;
            GameConfig.Save();
            RefreshLoadoutButtons();
            SetStatus("已装备：" + WeaponCatalog.Get(id).Name);
        }

        void RefreshLoadoutButtons()
        {
            for (int i = 0; i < _wpnBtns.Count; i++)
            {
                if (_wpnBtns[i] == null) continue;
                Image img = _wpnBtns[i].targetGraphic as Image;
                if (img == null) continue;
                bool sel = _wpnIds[i] == GameConfig.SelectedPrimary;
                img.color = sel ? new Color(0.24f, 0.42f, 0.62f, 0.98f)
                                : new Color(0.14f, 0.17f, 0.21f, 0.97f);
            }
        }

        void OnLoadoutOpen()
        {
            RefreshLoadoutButtons();
            _loadoutPanel.gameObject.SetActive(true);
        }

        void OnSettingsOpen()
        {
            RefreshTexts();
            _settingsPanel.gameObject.SetActive(true);
        }

        void OnQuit()
        {
            if (GameRoot.I != null) GameRoot.I.QuitGame();
        }

        void ChangeSens(float delta)
        {
            GameConfig.Sensitivity = Mathf.Clamp(GameConfig.Sensitivity + delta, 0.4f, 8f);
            GameConfig.Save();
            RefreshTexts();
        }

        void CycleQuality()
        {
            GameConfig.QualityTier = (GameConfig.QualityTier + 1) % 3;
            GameConfig.Save();
            if (GameRoot.I != null) GameRoot.I.ApplyQuality();
            RefreshTexts();
        }

        void ToggleInvertLook()
        {
            GameConfig.InvertLookX = !GameConfig.InvertLookX;
            GameConfig.Save();
            RefreshTexts();
            SetStatus(GameConfig.InvertLookX ? "已切换：滑动方向反转" : "已切换：滑动方向常规");
        }

        void SaveSettingsAndClose()
        {
            if (_serverField != null) GameConfig.ServerIP = _serverField.text != null ? _serverField.text.Trim() : "";
            GameConfig.Save();
            _settingsPanel.gameObject.SetActive(false);
            SetStatus(string.IsNullOrEmpty(GameConfig.ServerIP)
                ? "局域网直连模式"
                : "公网中继已设置：" + GameConfig.ServerIP);
        }

        void ToggleGyro()
        {
            GameConfig.GyroAim = !GameConfig.GyroAim;
            GameConfig.Save();
            RefreshTexts();
        }

        void ChangeGyro(float delta)
        {
            GameConfig.GyroSens = Mathf.Clamp(GameConfig.GyroSens + delta, 0.25f, 3f);
            GameConfig.Save();
            RefreshTexts();
        }

        void ResetButtons()
        {
            if (GameRoot.I != null && GameRoot.I.Controls != null) GameRoot.I.Controls.ResetLayout();
            SetStatus("按键位置已重置（重新进对局生效）");
        }

        void CycleFps()
        {
            int[] opts = { 30, 60, 90, 120 };
            int idx = 0;
            for (int i = 0; i < opts.Length; i++) if (opts[i] == GameConfig.TargetFps) idx = i;
            idx = (idx + 1) % opts.Length;
            GameConfig.TargetFps = opts[idx];
            GameConfig.Save();
            if (GameRoot.I != null) GameRoot.I.ApplyQuality();
            RefreshTexts();
        }

        void RefreshTexts()
        {
            if (_sensText != null)
                _sensText.text = "鼠标 / 触屏灵敏度： " + GameConfig.Sensitivity.ToString("0.0");
            if (_qualityText != null)
            {
                string q = GameConfig.QualityTier == 0 ? "低" : (GameConfig.QualityTier == 1 ? "中" : "高");
                _qualityText.text = "画质： " + q;
            }
            if (_fpsText != null)
                _fpsText.text = "目标帧率： " + GameConfig.TargetFps;
            if (_invertText != null)
                _invertText.text = "视角左右： " + (GameConfig.InvertLookX ? "反转" : "常规");
            if (_scanResult != null && GameRoot.I != null)
            {
                if (GameRoot.I.FoundRooms.Count > 0)
                {
                    string txt = "";
                    for (int i = 0; i < GameRoot.I.FoundRooms.Count && i < 4; i++) txt += GameRoot.I.FoundRooms[i] + "\n";
                    _scanResult.text = txt;
                    if (_ipField != null && !string.IsNullOrEmpty(GameRoot.I.FoundIps[0]))
                        _ipField.text = GameRoot.I.FoundIps[0];
                }
                else if (!GameRoot.I.Scanning && (_scanResult.text == "搜索中…" || _scanResult.text == "正在查询…"))
                    _scanResult.text = "没搜到房间：确认主机已创建房间、两台在同一 Wi-Fi 或中继已配置";
            }

            if (_gyroText != null)
                _gyroText.text = "陀螺仪： " + (GameConfig.GyroAim ? "开" : "关") +
                                 "  灵敏度 " + GameConfig.GyroSens.ToString("0.00");

            if (_localIpText != null)
            {
                if (_ips.Count == 0)
                {
                    _ips.Clear();
                    _ips.AddRange(NetSocket.LocalIPv4());
                }
                string s = "";
                for (int i = 0; i < _ips.Count; i++)
                    s += "IPv4：" + _ips[i] + " : " + GameConfig.DefaultPort + "\n";

                var v6 = NetSocket.LocalIPv6();
                for (int i = 0; i < v6.Count && i < 2; i++)
                    s += "IPv6：" + v6[i] + " : " + GameConfig.DefaultPort + "\n";

                _localIpText.text = s;
                _localIpText.fontSize = 15;
            }
        }

        void SetStatus(string s)
        {
            if (_status != null) _status.text = s;
        }

        void Update()
        {
            if (GameRoot.I == null) return;

            if (_updateBtn != null && Updater.I != null)
            {
                bool show = Updater.I.UpdateAvailable;
                if (_updateBtn.gameObject.activeSelf != show) _updateBtn.gameObject.SetActive(show);
                if (show && _updateLabel != null)
                    _updateLabel.text = "发现新版本 " + Updater.I.LatestVersion + "  ·  点击更新";
            }

            if (_status != null)
            {
                string s = GameRoot.I.LastError;
                if (!string.IsNullOrEmpty(s)) _status.text = s;
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_loadoutPanel != null && _loadoutPanel.gameObject.activeSelf)
                {
                    GameConfig.Save();
                    _loadoutPanel.gameObject.SetActive(false);
                }
                else if (_joinPanel.gameObject.activeSelf) _joinPanel.gameObject.SetActive(false);
                else if (_settingsPanel.gameObject.activeSelf)
                {
                    if (_serverField != null) GameConfig.ServerIP = _serverField.text != null ? _serverField.text.Trim() : "";
                    _settingsPanel.gameObject.SetActive(false);
                    GameConfig.Save();
                }
            }
        }

        public void Show()
        {
            if (_canvas != null) _canvas.gameObject.SetActive(true);
            RefreshTexts();
        }

        public void Hide()
        {
            if (_joinPanel != null) _joinPanel.gameObject.SetActive(false);
            if (_settingsPanel != null) _settingsPanel.gameObject.SetActive(false);
            if (_loadoutPanel != null) _loadoutPanel.gameObject.SetActive(false);
            if (_canvas != null) _canvas.gameObject.SetActive(false);
        }
    }
}
