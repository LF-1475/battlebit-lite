using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BBL
{
    /// <summary>
    /// 主菜单：现代军事战术风格（暗色低饱和 / 切角面板 / 细描边 / 荧光绿强调）。
    /// 功能与原版一致：单人、装备、建房、加入、设置、退出、更新提示。
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        Canvas _canvas;
        RectTransform _root;
        RectTransform _joinPanel;
        RectTransform _settingsPanel;
        RectTransform _loadoutPanel;
        InputField _ipField;
        InputField _serverField;
        Text _status;
        Text _sensText;
        Text _qualityText;
        Text _fpsText;
        Text _invertText;
        Text _gyroText;
        Text _localIpText;
        Text _serverState;
        Button _updateBtn;
        Text _updateLabel;
        Text _scanResult;
        Text _verText;
        readonly List<Button> _wpnBtns = new List<Button>();
        readonly List<byte> _wpnIds = new List<byte>();
        readonly List<string> _ips = new List<string>();

        public static MainMenuUI Create()
        {
            Canvas c = UIFactory.MakeCanvas("MenuCanvas", 100);
            MainMenuUI m = c.gameObject.AddComponent<MainMenuUI>();
            m._canvas = c;
            m.Build();
            return m;
        }

        // ==================================================================
        void Build()
        {
            const float CX = 0f;
            _root = UIFactory.GradientBg(_canvas.GetComponent<RectTransform>(), "Bg", UITheme.Bg, UITheme.BgDeep).rectTransform;

            // 顶部栏
            UIFactory.FullScreen(_root, "topbar", new Color(0.03f, 0.04f, 0.035f, 0.85f));
            RectTransform top = UIFactory.Rect(_root, "top", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                                               new Vector2(0f, 0f), new Vector2(1280f, 64f));
            top.gameObject.AddComponent<Image>().color = new Color(0.03f, 0.04f, 0.035f, 0.9f);
            UIFactory.Box(top, "topLine", UITheme.Accent, new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(1280f, 2f));

            UIFactory.Label(top, "logo", "BATTLEBIT", 30, UITheme.Text, new Vector2(0f, 0.5f), new Vector2(20f, 0f),
                            new Vector2(260f, 40f), TextAnchor.MiddleLeft);
            UIFactory.Label(top, "logo2", "LITE", 18, UITheme.Accent, new Vector2(0f, 0.5f), new Vector2(168f, 4f),
                            new Vector2(80f, 24f), TextAnchor.MiddleLeft);

            _updateBtn = UIFactory.Btn(top, "发现新版本", new Vector2(1f, 0.5f), new Vector2(-190f, 0f),
                                       new Vector2(300f, 40f), () => { if (Updater.I != null) Updater.I.OpenDownload(); },
                                       UITheme.AccentDim);
            _updateLabel = _updateBtn.GetComponentInChildren<Text>();
            _updateBtn.gameObject.SetActive(false);

            // 左侧菜单
            float y = 190f;
            const float step = 66f;
            Vector2 size = new Vector2(300f, 54f);
            UIFactory.Btn(_root, "单人战役", new Vector2(0.5f, 0.5f), new Vector2(CX - 420f, y), size, OnSolo, UITheme.PanelHi);
            y -= step;
            UIFactory.Btn(_root, "装备 / 选枪", new Vector2(0.5f, 0.5f), new Vector2(CX - 420f, y), size, OnLoadoutOpen, UITheme.PanelHi);
            y -= step;
            UIFactory.Btn(_root, "创建房间", new Vector2(0.5f, 0.5f), new Vector2(CX - 420f, y), size, OnHost, UITheme.PanelHi);
            y -= step;
            UIFactory.Btn(_root, "加入房间", new Vector2(0.5f, 0.5f), new Vector2(CX - 420f, y), size, OnJoinOpen, UITheme.PanelHi);
            y -= step;
            UIFactory.Btn(_root, "设置", new Vector2(0.5f, 0.5f), new Vector2(CX - 420f, y), size, OnSettingsOpen, UITheme.PanelHi);
            y -= step;
            UIFactory.Btn(_root, "退出", new Vector2(0.5f, 0.5f), new Vector2(CX - 420f, y), size, OnQuit, UITheme.PanelHi);

            // 右侧信息面板
            RectTransform info = UIFactory.Rect(_root, "info", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                                                new Vector2(-24f, 0f), new Vector2(360f, 470f));
            Image ibg = info.gameObject.AddComponent<Image>();
            ibg.sprite = UITex.CutCorner(0.08f);
            ibg.type = Image.Type.Sliced;
            ibg.color = UITheme.Panel;
            Outline iol = info.gameObject.AddComponent<Outline>();
            iol.effectColor = UITheme.Stroke;
            iol.effectDistance = new Vector2(1f, -1f);

            UIFactory.Box(info, "accent", UITheme.Accent, new Vector2(0f, 1f), new Vector2(16f, -18f), new Vector2(3f, 26f));
            UIFactory.Label(info, "ih", "服务器", 22, UITheme.Text, new Vector2(0f, 1f), new Vector2(28f, -18f),
                            new Vector2(200f, 30f), TextAnchor.UpperLeft);

            _serverState = UIFactory.Label(info, "srv", "", 16, UITheme.TextDim, new Vector2(0f, 1f),
                                           new Vector2(24f, -52f), new Vector2(312f, 48f), TextAnchor.UpperLeft);
            UIFactory.Box(info, "div", UITheme.Divider, new Vector2(0.5f, 1f), new Vector2(0f, -108f),
                          new Vector2(312f, 1f)).rectTransform.anchorMin = new Vector2(0f, 1f);

            _localIpText = UIFactory.Label(info, "ip", "", 13, UITheme.TextDim, new Vector2(0f, 1f),
                                           new Vector2(24f, -118f), new Vector2(312f, 170f), TextAnchor.UpperLeft);
            _localIpText.lineSpacing = 1.15f;

            UIFactory.Label(info, "tips",
                            "单机 4v4 团队死斗\n联机 1v1 单挑\n中继服务器可在设置中填写",
                            14, UITheme.TextMute, new Vector2(0f, 0f), new Vector2(24f, 16f),
                            new Vector2(312f, 84f), TextAnchor.LowerLeft);

            _status = UIFactory.Label(_root, "status", "", 17, UITheme.Accent,
                                      new Vector2(0.5f, 0f), new Vector2(0f, 46f), new Vector2(1100f, 30f),
                                      TextAnchor.MiddleCenter);

            _verText = UIFactory.Label(_root, "ver", "BUILD " + Application.version, 13, UITheme.TextMute,
                            new Vector2(1f, 0f), new Vector2(-16f, 14f), new Vector2(200f, 20f), TextAnchor.LowerRight);

            // ---------------- 子面板 ----------------
            _joinPanel = Panel("加入房间", 700f, 540f, "已自动填入服务器地址，点「一键连接」即可加入");

            _ipField = UIFactory.TextField(_joinPanel, "192.168.1.100", new Vector2(0.5f, 0.5f),
                                           new Vector2(0f, 50f), new Vector2(460f, 52f));
            _ipField.text = string.IsNullOrEmpty(GameConfig.ServerIP) ? "192.168.1.100" : GameConfig.ServerIP;

            UIFactory.Btn(_joinPanel, "一键连接", new Vector2(0.5f, 0.5f), new Vector2(0f, -20f),
                          new Vector2(320f, 52f), OnJoinConfirm, UITheme.AccentDim);

            UIFactory.Btn(_joinPanel, "搜索局域网", new Vector2(0.5f, 0.5f), new Vector2(-140f, -80f),
                          new Vector2(210f, 44f), OnScanLan, UITheme.PanelHi);
            UIFactory.Btn(_joinPanel, "刷新房间列表", new Vector2(0.5f, 0.5f), new Vector2(140f, -80f),
                          new Vector2(210f, 44f), OnRefreshRooms, UITheme.PanelHi);

            _scanResult = UIFactory.Label(_joinPanel, "scan", "", 16, UITheme.Cyan,
                                          new Vector2(0.5f, 0.5f), new Vector2(0f, -140f), new Vector2(600f, 66f),
                                          TextAnchor.MiddleCenter);

            UIFactory.Btn(_joinPanel, "取消", new Vector2(0.5f, 0.5f), new Vector2(0f, -205f),
                          new Vector2(190f, 46f), () => _joinPanel.gameObject.SetActive(false), UITheme.PanelHi);

            // ---------------- 设置（可滑动） ----------------
            _settingsPanel = Panel("设置", 760f, 660f, "上滑查看更多 · 手感、画质与联机服务器");

            BuildSettingsScroll();

            BuildLoadoutPanel();

            _joinPanel.gameObject.SetActive(false);
            _settingsPanel.gameObject.SetActive(false);
            _loadoutPanel.gameObject.SetActive(false);

            RefreshTexts();
        }

        // ==================================================================
        void BuildSettingsScroll()
        {
            // 视口：面板中间区域，带遮罩
            RectTransform viewport = UIFactory.Rect(_settingsPanel, "viewport", new Vector2(0.5f, 0.5f),
                                                    new Vector2(0.5f, 0.5f), new Vector2(0f, -58f),
                                                    new Vector2(700f, 500f));
            Image vpImg = viewport.gameObject.AddComponent<Image>();
            vpImg.color = new Color(0f, 0f, 0f, 0.001f);
            vpImg.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();

            // 内容：比视口高，才能滑动（460 + 底部余量）
            RectTransform content = UIFactory.Rect(viewport, "content", new Vector2(0.5f, 1f),
                                                   new Vector2(0.5f, 1f), new Vector2(0f, 0f),
                                                   new Vector2(700f, 640f));

            ScrollRect sr = _settingsPanel.gameObject.AddComponent<ScrollRect>();
            sr.viewport = viewport;
            sr.content = content;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.elasticity = 0.12f;
            sr.inertia = true;
            sr.decelerationRate = 0.12f;
            sr.scrollSensitivity = 40f;

            float y = 20f;

            // 灵敏度
            _sensText = RowLabel(content, "灵敏度", y);
            UIFactory.Btn(content, "-", new Vector2(0.5f, 1f), new Vector2(140f, -y - 8f),
                          new Vector2(56f, 40f), () => ChangeSens(-0.2f), UITheme.PanelHi);
            UIFactory.Btn(content, "+", new Vector2(0.5f, 1f), new Vector2(250f, -y - 8f),
                          new Vector2(56f, 40f), () => ChangeSens(0.2f), UITheme.PanelHi);
            y += 64f;

            // 画质
            _qualityText = RowLabel(content, "画质", y);
            UIFactory.Btn(content, "切换画质", new Vector2(0.5f, 1f), new Vector2(210f, -y - 8f),
                          new Vector2(170f, 40f), CycleQuality, UITheme.PanelHi);
            y += 64f;

            // 帧率
            _fpsText = RowLabel(content, "帧率", y);
            UIFactory.Btn(content, "切换帧率", new Vector2(0.5f, 1f), new Vector2(210f, -y - 8f),
                          new Vector2(170f, 40f), CycleFps, UITheme.PanelHi);
            y += 64f;

            // 视角
            _invertText = RowLabel(content, "视角左右", y);
            UIFactory.Btn(content, "切换方向", new Vector2(0.5f, 1f), new Vector2(130f, -y - 8f),
                          new Vector2(150f, 40f), ToggleInvertLook, UITheme.PanelHi);
            UIFactory.Btn(content, "重置键位", new Vector2(0.5f, 1f), new Vector2(265f, -y - 8f),
                          new Vector2(130f, 40f), ResetButtons, UITheme.PanelHi);
            y += 64f;

            // 陀螺仪
            _gyroText = RowLabel(content, "陀螺仪", y);
            UIFactory.Btn(content, "开关", new Vector2(0.5f, 1f), new Vector2(130f, -y - 8f),
                          new Vector2(110f, 40f), ToggleGyro, UITheme.PanelHi);
            UIFactory.Btn(content, "灵敏度+", new Vector2(0.5f, 1f), new Vector2(265f, -y - 8f),
                          new Vector2(150f, 40f), () => ChangeGyro(0.25f), UITheme.PanelHi);
            y += 78f;

            UIFactory.Label(content, "srvlbl", "公网中继服务器（留空 = 局域网直连）", 17, UITheme.TextDim,
                            new Vector2(0.5f, 1f), new Vector2(0f, -y - 8f), new Vector2(600f, 26f),
                            TextAnchor.MiddleCenter);
            y += 44f;
            _serverField = UIFactory.TextField(content, "例如 107.151.245.78", new Vector2(0.5f, 1f),
                                               new Vector2(0f, -y - 26f), new Vector2(480f, 50f));
            _serverField.text = GameConfig.ServerIP;
            y += 80f;

            UIFactory.Btn(content, "保存并关闭", new Vector2(0.5f, 1f), new Vector2(0f, -y - 24f),
                          new Vector2(220f, 48f), SaveSettingsAndClose, UITheme.AccentDim);

            // 让内容底部留白
            content.sizeDelta = new Vector2(700f, 640f);
        }

        Text RowLabel(RectTransform parent, string name, float y)
        {
            return UIFactory.Label(parent, "row_" + name, name, 19, UITheme.Text,
                                   new Vector2(0.5f, 1f), new Vector2(-140f, -y - 8f),
                                   new Vector2(280f, 34f), TextAnchor.MiddleLeft);
        }

        // ==================================================================
        RectTransform Panel(string title, float w, float h, string subtitle)
        {
            RectTransform p = UIFactory.Rect(_root, "panel_" + title, new Vector2(0.5f, 0.5f),
                                             new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, h));
            Image bg = p.gameObject.AddComponent<Image>();
            bg.sprite = UITex.CutCorner(0.06f);
            bg.type = Image.Type.Sliced;
            bg.color = UITheme.PanelSolid;
            Outline ol = p.gameObject.AddComponent<Outline>();
            ol.effectColor = UITheme.StrokeHi;
            ol.effectDistance = new Vector2(1f, -1f);

            UIFactory.Box(p, "acc", UITheme.Accent, new Vector2(0f, 1f), new Vector2(22f, -22f), new Vector2(3f, 30f));
            UIFactory.Label(p, "ph", title, 30, UITheme.Text, new Vector2(0.5f, 1f),
                            new Vector2(0f, -40f), new Vector2(w - 40f, 44f), TextAnchor.MiddleCenter);
            UIFactory.Label(p, "ps", subtitle, 16, UITheme.TextDim, new Vector2(0.5f, 1f),
                            new Vector2(0f, -78f), new Vector2(w - 40f, 26f), TextAnchor.MiddleCenter);
            UIFactory.Box(p, "line", UITheme.Divider, new Vector2(0.5f, 1f), new Vector2(0f, -98f),
                          new Vector2(w - 44f, 1f));
            return p;
        }

        // ==================================================================
        void OnSolo() { if (GameRoot.I != null) GameRoot.I.StartSolo(); }

        void OnHost()
        {
            if (GameRoot.I == null) return;
            GameRoot.I.RoomName = GameConfig.PlayerName + " 的房间";
            GameRoot.I.StartHost();
        }

        void OnJoinOpen()
        {
            if (_ipField != null)
                _ipField.text = string.IsNullOrEmpty(GameConfig.ServerIP) ? "192.168.1.100" : GameConfig.ServerIP;
            _joinPanel.gameObject.SetActive(true);
            if (!string.IsNullOrEmpty(GameConfig.ServerIP) && GameRoot.I != null)
                GameRoot.I.QueryRooms();
        }

        void OnJoinConfirm()
        {
            if (GameRoot.I == null) return;
            string ip = _ipField.text != null ? _ipField.text.Trim() : "";
            if (ip.Length < 3) { SetStatus("请输入主机 IP"); return; }
            _joinPanel.gameObject.SetActive(false);
            GameRoot.I.StartClient(ip);
        }

        void OnScanLan()
        {
            if (GameRoot.I == null) return;
            GameRoot.I.StartScan();
            _scanResult.text = "搜索中…";
        }

        void OnRefreshRooms()
        {
            if (GameRoot.I == null) return;
            GameRoot.I.QueryRooms();
            if (_scanResult != null) _scanResult.text = "正在查询…";
        }

        void OnSettingsOpen() { RefreshTexts(); _settingsPanel.gameObject.SetActive(true); }
        void OnQuit() { if (GameRoot.I != null) GameRoot.I.QuitGame(); }

        void SaveSettingsAndClose()
        {
            if (_serverField != null) GameConfig.ServerIP = _serverField.text != null ? _serverField.text.Trim() : "";
            GameConfig.Save();
            if (_ipField != null) _ipField.text = string.IsNullOrEmpty(GameConfig.ServerIP) ? "192.168.1.100" : GameConfig.ServerIP;
            _settingsPanel.gameObject.SetActive(false);
            SetStatus(string.IsNullOrEmpty(GameConfig.ServerIP) ? "局域网直连模式" : "公网中继：" + GameConfig.ServerIP);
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

        void ToggleInvertLook()
        {
            GameConfig.InvertLookX = !GameConfig.InvertLookX;
            GameConfig.Save();
            RefreshTexts();
            SetStatus(GameConfig.InvertLookX ? "视角：反转" : "视角：常规");
        }

        void ResetButtons()
        {
            if (GameRoot.I != null && GameRoot.I.Controls != null) GameRoot.I.Controls.ResetLayout();
            SetStatus("按键位置已重置");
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

        // ---------------- 装备 ----------------
        void BuildLoadoutPanel()
        {
            _loadoutPanel = Panel("装备", 820f, 600f, "点一把枪装备为主武器（对局中「切枪」在主/副武器间切换）");

            byte[] ids = { WeaponCatalog.IdAR, WeaponCatalog.IdSCAR, WeaponCatalog.IdMP7,
                           WeaponCatalog.IdSVD, WeaponCatalog.IdAWM, WeaponCatalog.IdM249,
                           WeaponCatalog.IdShotgun };

            for (int i = 0; i < ids.Length; i++)
            {
                byte id = ids[i];
                WeaponDef d = WeaponCatalog.Get(id);
                int col = i % 3;
                int row = i / 3;
                float px = -255f + col * 255f;
                float py = 80f - row * 100f;

                string label = d.Name + "\n" + d.Damage + " 伤害 · " + d.Rpm + " RPM · " + d.Magazine + " 发";
                Button b = UIFactory.Btn(_loadoutPanel, label, new Vector2(0.5f, 0.5f),
                                         new Vector2(px, py), new Vector2(236f, 86f),
                                         () => SelectPrimary(id), UITheme.PanelHi);
                _wpnBtns.Add(b);
                _wpnIds.Add(id);
            }

            UIFactory.Btn(_loadoutPanel, "关闭", new Vector2(0.5f, 0.5f), new Vector2(0f, -210f),
                          new Vector2(180f, 48f), () =>
                          {
                              GameConfig.Save();
                              _loadoutPanel.gameObject.SetActive(false);
                              RefreshLoadoutButtons();
                          }, UITheme.PanelHi);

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
                img.color = sel ? UITheme.AccentDim : UITheme.PanelHi;
            }
        }

        void OnLoadoutOpen() { RefreshLoadoutButtons(); _loadoutPanel.gameObject.SetActive(true); }

        // ==================================================================
        void RefreshTexts()
        {
            if (_sensText != null) _sensText.text = "灵敏度  " + GameConfig.Sensitivity.ToString("0.0");
            if (_qualityText != null)
            {
                string q = GameConfig.QualityTier == 0 ? "低" : (GameConfig.QualityTier == 1 ? "中" : "高");
                _qualityText.text = "画质  " + q;
            }
            if (_fpsText != null) _fpsText.text = "目标帧率  " + GameConfig.TargetFps;
            if (_invertText != null)
                _invertText.text = "视角左右  " + (GameConfig.InvertLookX ? "反转" : "常规");
            if (_gyroText != null)
                _gyroText.text = "陀螺仪  " + (GameConfig.GyroAim ? "开" : "关") + "   灵敏度 " + GameConfig.GyroSens.ToString("0.00");

            if (_serverState != null)
            {
                string st = string.IsNullOrEmpty(GameConfig.ServerIP) ? "未配置（局域网直连）" : "中继  " + GameConfig.ServerIP;
                if (Updater.I != null && !string.IsNullOrEmpty(GameConfig.ServerIP))
                {
                    if (Updater.I.Checking) st += "  · 连接中";
                    else if (Updater.I.ServerOnline) st += "  · 在线";
                    else if (!string.IsNullOrEmpty(Updater.I.LastError)) st += "  · 离线";
                }
                _serverState.text = st;
            }
            if (_verText != null) _verText.text = "BUILD " + Application.version;

            if (_localIpText != null)
            {
                if (_ips.Count == 0)
                {
                    _ips.Clear();
                    _ips.AddRange(NetSocket.LocalIPv4());
                }
                string s = "";
                for (int i = 0; i < _ips.Count; i++)
                    s += "LAN  " + _ips[i] + " : " + GameConfig.DefaultPort + "\n";
                var v6 = NetSocket.LocalIPv6();
                for (int i = 0; i < v6.Count && i < 1; i++)
                    s += "IPv6  " + v6[i] + " : " + GameConfig.DefaultPort + "\n";
                s += "服务器  " + (string.IsNullOrEmpty(GameConfig.ServerIP) ? "未设置" : GameConfig.ServerIP + " : " + GameConfig.DefaultPort);
                _localIpText.text = s;
            }

            if (_scanResult != null && GameRoot.I != null)
            {
                if (GameRoot.I.FoundRooms.Count > 0)
                {
                    string txt = "";
                    for (int i = 0; i < GameRoot.I.FoundRooms.Count && i < 3; i++) txt += GameRoot.I.FoundRooms[i] + "\n";
                    _scanResult.text = txt;
                    if (_ipField != null && !string.IsNullOrEmpty(GameRoot.I.FoundIps[0]))
                        _ipField.text = GameRoot.I.FoundIps[0];
                }
                else if (!GameRoot.I.Scanning && (_scanResult.text == "搜索中…" || _scanResult.text == "正在查询…"))
                    _scanResult.text = "未找到房间";
            }
        }

        void SetStatus(string s) { if (_status != null) _status.text = s; }

        float _uiRefresh;

        void Update()
        {
            if (GameRoot.I == null) return;

            _uiRefresh -= Time.deltaTime;
            if (_uiRefresh <= 0f)
            {
                _uiRefresh = 1f;
                RefreshTexts();
            }

            if (_updateBtn != null && Updater.I != null)
            {
                bool show = Updater.I.UpdateAvailable;
                if (_updateBtn.gameObject.activeSelf != show) _updateBtn.gameObject.SetActive(show);
                if (show && _updateLabel != null)
                    _updateLabel.text = "发现新版本 " + Updater.I.LatestVersion + "  ·  点击更新";
            }

            if (_status != null && !string.IsNullOrEmpty(GameRoot.I.LastError)) _status.text = GameRoot.I.LastError;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_loadoutPanel != null && _loadoutPanel.gameObject.activeSelf)
                {
                    GameConfig.Save();
                    _loadoutPanel.gameObject.SetActive(false);
                }
                else if (_joinPanel != null && _joinPanel.gameObject.activeSelf) _joinPanel.gameObject.SetActive(false);
                else if (_settingsPanel != null && _settingsPanel.gameObject.activeSelf)
                {
                    if (_serverField != null) GameConfig.ServerIP = _serverField.text != null ? _serverField.text.Trim() : "";
                    _settingsPanel.gameObject.SetActive(false);
                    GameConfig.Save();
                }
            }
        }

        public void Show()
        {
            // 主菜单必须独占屏幕：强制关掉对局 HUD、触控层与暂停层
            if (GameRoot.I != null)
            {
                if (GameRoot.I.Hud != null) GameRoot.I.Hud.SetVisible(false);
                if (GameRoot.I.Controls != null) GameRoot.I.Controls.SetActive(false);
                if (GameRoot.I.Pause != null) GameRoot.I.Pause.Hide();
            }
            if (_canvas != null) _canvas.gameObject.SetActive(true);
            RefreshTexts();
            if (Updater.I != null) Updater.I.Check();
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
