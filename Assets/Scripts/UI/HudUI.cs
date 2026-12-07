using UnityEngine;
using UnityEngine.UI;

namespace BBL
{
    /// <summary>HUD：准星、血量、弹药、比分、击杀提示、死亡与结算。</summary>
    public class HudUI : MonoBehaviour
    {
        Canvas _canvas;
        RectTransform _root;

        Text _ammo;
        Text _reserve;
        Text _weaponName;
        Text _hp;
        Text _score;
        Text _timer;
        Text _banner;
        Text _eventText;
        Text _fpsText;
        Text _waitText;
        Text _deathText;

        Image _hpFill;
        Image _hitMarker;
        Image _crossT, _crossB, _crossL, _crossR;
        RectTransform _deathOverlay;
        RectTransform _resultPanel;
        Text _resultTitle;
        Text _resultBody;

        float _eventUntil;
        float _hitUntil;
        float _hitPunch;

        public static HudUI Create()
        {
            Canvas c = UIFactory.MakeCanvas("HudCanvas", 40);
            HudUI h = c.gameObject.AddComponent<HudUI>();
            h._canvas = c;
            h.Build();
            return h;
        }

        // ------------------------------------------------------------------
        void Build()
        {
            _root = _canvas.GetComponent<RectTransform>();

            // 准星
            Color cw = new Color(0.95f, 0.97f, 1f, 0.85f);
            _crossT = UIFactory.Box(_root, "cT", cw, new Vector2(0.5f, 0.5f), new Vector2(0f, 14f), new Vector2(2f, 10f));
            _crossB = UIFactory.Box(_root, "cB", cw, new Vector2(0.5f, 0.5f), new Vector2(0f, -14f), new Vector2(2f, 10f));
            _crossL = UIFactory.Box(_root, "cL", cw, new Vector2(0.5f, 0.5f), new Vector2(-14f, 0f), new Vector2(10f, 2f));
            _crossR = UIFactory.Box(_root, "cR", cw, new Vector2(0.5f, 0.5f), new Vector2(14f, 0f), new Vector2(10f, 2f));
            UIFactory.Box(_root, "dot", new Color(1f, 1f, 1f, 0.9f), new Vector2(0.5f, 0.5f), Vector2.zero,
                          new Vector2(2f, 2f));

            _hitMarker = UIFactory.Box(_root, "hit", new Color(1f, 0.35f, 0.25f, 0f), new Vector2(0.5f, 0.5f),
                                       Vector2.zero, new Vector2(44f, 44f));
            _hitMarker.sprite = UITex.Ring();
            _hitMarker.type = Image.Type.Simple;

            // 左下血量
            RectTransform hpPanel = UIFactory.Rect(_root, "hpPanel", new Vector2(0f, 0f), new Vector2(0f, 0f),
                                                   new Vector2(24f, 24f), new Vector2(300f, 90f));
            Image hpBgImg = UIFactory.Box(hpPanel, "hpBarBg", new Color(0.12f, 0.14f, 0.17f, 0.92f),
                          new Vector2(0f, 0f), new Vector2(8f, 34f), new Vector2(260f, 22f));
            hpBgImg.sprite = UITex.Rounded(0.5f);
            hpBgImg.type = Image.Type.Sliced;

            _hpFill = UIFactory.Box(hpPanel, "hpFill", new Color(0.36f, 0.85f, 0.48f, 1f),
                                    new Vector2(0f, 0f), new Vector2(8f, 34f), new Vector2(260f, 22f));
            _hpFill.sprite = UITex.Rounded(0.5f);
            _hpFill.type = Image.Type.Sliced;
            _hpFill.rectTransform.pivot = new Vector2(0f, 0.5f);

            _hp = UIFactory.Label(hpPanel, "hpTxt", "100", 30, Color.white, new Vector2(0f, 0f),
                                  new Vector2(24f, 70f), new Vector2(120f, 36f), TextAnchor.MiddleLeft);

            // 右下弹药
            RectTransform ammoPanel = UIFactory.Rect(_root, "ammoPanel", new Vector2(1f, 0f), new Vector2(1f, 0f),
                                                     new Vector2(-24f, 24f), new Vector2(320f, 110f));
            Image ammoBg = ammoPanel.gameObject.AddComponent<Image>();
            ammoBg.sprite = UITex.Rounded(0.25f);
            ammoBg.type = Image.Type.Sliced;
            ammoBg.color = new Color(0f, 0f, 0f, 0.28f);
            ammoBg.raycastTarget = false;
            _ammo = UIFactory.Label(ammoPanel, "mag", "30", 54, Color.white, new Vector2(1f, 0f),
                                    new Vector2(-96f, 40f), new Vector2(160f, 70f), TextAnchor.MiddleRight);
            _reserve = UIFactory.Label(ammoPanel, "res", "/ 150", 26, new Color(0.7f, 0.75f, 0.8f),
                                       new Vector2(1f, 0f), new Vector2(-16f, 40f), new Vector2(120f, 40f),
                                       TextAnchor.MiddleRight);
            _weaponName = UIFactory.Label(ammoPanel, "wn", "K4", 20, new Color(0.85f, 0.7f, 0.45f),
                                          new Vector2(1f, 0f), new Vector2(-16f, 88f), new Vector2(220f, 30f),
                                          TextAnchor.MiddleRight);

            // 左上比分
            _score = UIFactory.Label(_root, "score", "", 26, Color.white, new Vector2(0f, 1f),
                                     new Vector2(24f, -30f), new Vector2(520f, 36f), TextAnchor.MiddleLeft);
            _timer = UIFactory.Label(_root, "timer", "", 26, new Color(1f, 0.85f, 0.5f), new Vector2(0f, 1f),
                                     new Vector2(24f, -66f), new Vector2(320f, 32f), TextAnchor.MiddleLeft);

            // 顶部提示
            _banner = UIFactory.Label(_root, "banner", "", 28, new Color(1f, 0.9f, 0.6f), new Vector2(0.5f, 1f),
                                      new Vector2(0f, -96f), new Vector2(1000f, 44f), TextAnchor.MiddleCenter);
            _waitText = UIFactory.Label(_root, "wait", "", 20, new Color(0.65f, 0.85f, 1f), new Vector2(0.5f, 1f),
                                        new Vector2(0f, -136f), new Vector2(1100f, 60f), TextAnchor.MiddleCenter);

            // 右侧事件
            _eventText = UIFactory.Label(_root, "event", "", 24, new Color(1f, 0.5f, 0.35f), new Vector2(1f, 0.5f),
                                         new Vector2(-260f, 120f), new Vector2(500f, 40f), TextAnchor.MiddleRight);

            _fpsText = UIFactory.Label(_root, "fps", "", 16, new Color(0.5f, 0.85f, 0.55f), new Vector2(1f, 1f),
                                       new Vector2(-24f, -22f), new Vector2(180f, 24f), TextAnchor.MiddleRight);

            UIFactory.Btn(_root, "菜单", new Vector2(1f, 1f), new Vector2(-70f, -52f), new Vector2(110f, 40f),
                          () => { if (GameRoot.I != null) GameRoot.I.LeaveToMenu(); });

            UIFactory.Btn(_root, "键位", new Vector2(1f, 1f), new Vector2(-196f, -52f), new Vector2(110f, 40f),
                          ToggleButtonLayout);

            // 死亡遮罩
            _deathOverlay = UIFactory.FullScreen(_root, "death", new Color(0.4f, 0.02f, 0.02f, 0.32f)).rectTransform;
            _deathText = UIFactory.Label(_deathOverlay, "dt", "", 40, new Color(1f, 0.9f, 0.85f),
                                         new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(900f, 120f),
                                         TextAnchor.MiddleCenter);
            _deathOverlay.gameObject.SetActive(false);

            // 结算
            _resultPanel = UIFactory.Rect(_root, "result", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                          Vector2.zero, new Vector2(660f, 400f));
            Image rbg = _resultPanel.gameObject.AddComponent<Image>();
            rbg.color = new Color(0.07f, 0.08f, 0.1f, 0.98f);
            rbg.raycastTarget = false;

            _resultTitle = UIFactory.Label(_resultPanel, "rt", "", 52, Color.white, new Vector2(0.5f, 1f),
                                           new Vector2(0f, -70f), new Vector2(600f, 70f), TextAnchor.MiddleCenter);
            _resultBody = UIFactory.Label(_resultPanel, "rb", "", 24, new Color(0.8f, 0.85f, 0.9f),
                                          new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(600f, 140f),
                                          TextAnchor.MiddleCenter);
            UIFactory.Btn(_resultPanel, "返回菜单", new Vector2(0.5f, 0f), new Vector2(0f, 60f),
                          new Vector2(220f, 54f), () => { if (GameRoot.I != null) GameRoot.I.LeaveToMenu(); });
            _resultPanel.gameObject.SetActive(false);

            if (GameRoot.I != null)
            {
                GameRoot.I.OnMatchEnded += ShowResult;
                GameRoot.I.OnBanner += OnBanner;
            }
        }

        void ToggleButtonLayout()
        {
            if (GameRoot.I == null || GameRoot.I.Controls == null) return;
            bool on = !GameRoot.I.Controls.EditMode;
            GameRoot.I.Controls.SetEditMode(on);
            if (on) FlashEvent("拖动按钮调整位置，再点「键位」保存");
            else FlashEvent("按键布局已保存");
        }

        void OnDestroy()
        {
            if (GameRoot.I != null)
            {
                GameRoot.I.OnMatchEnded -= ShowResult;
                GameRoot.I.OnBanner -= OnBanner;
            }
        }

        void OnBanner(string text, float sec)
        {
            if (_banner != null) _banner.text = text;
            _eventUntil = Time.time + sec;
        }

        // ------------------------------------------------------------------
        public void SetVisible(bool v)
        {
            if (_canvas != null) _canvas.gameObject.SetActive(v);
            if (v && _resultPanel != null) _resultPanel.gameObject.SetActive(false);
            if (v && _deathOverlay != null) _deathOverlay.gameObject.SetActive(false);
        }

        public void ShowHitMarker(bool head)
        {
            _hitUntil = Time.time + 0.12f;
            _hitPunch = 1f;
            if (_hitMarker != null)
                _hitMarker.color = head ? new Color(1f, 0.25f, 0.2f, 1f) : new Color(1f, 0.9f, 0.85f, 1f);
        }

        public void FlashEvent(string msg)
        {
            if (_eventText != null) _eventText.text = msg;
            _eventUntil = Time.time + 2.2f;
        }

        void ShowResult()
        {
            if (GameRoot.I == null || _resultPanel == null) return;
            _resultPanel.gameObject.SetActive(true);
            _resultTitle.text = GameRoot.I.Victory ? "胜  利" : "失  败";
            _resultTitle.color = GameRoot.I.Victory ? new Color(0.5f, 1f, 0.6f) : new Color(1f, 0.45f, 0.4f);
            _resultBody.text = "击杀 " + GameRoot.I.LocalKills + "   阵亡 " + GameRoot.I.LocalDeaths +
                               "\n比分 " + GameRoot.I.TeamKills[GameRoot.I.MyTeam] + " : " +
                               GameRoot.I.TeamKills[1 - GameRoot.I.MyTeam];
        }

        // ------------------------------------------------------------------
        void Update()
        {
            if (GameRoot.I == null) return;
            PlayerActor me = GameRoot.I.LocalPlayer;

            if (_banner != null && GameRoot.I.Banner.Length > 0) _banner.text = GameRoot.I.Banner;
            else if (_banner != null && Time.time > _eventUntil) _banner.text = "";

            if (_eventText != null && Time.time > _eventUntil && GameRoot.I.Banner.Length == 0)
                _eventText.text = "";

            if (_waitText != null)
            {
                if (GameRoot.I.WaitingForOpponent)
                {
                    string ips = "";
                    var list = NetSocket.LocalIPv4();
                    for (int i = 0; i < list.Count; i++)
                        ips += list[i] + (i < list.Count - 1 ? " / " : "");
                    _waitText.text = "等待对手连接 → " + ips + "  端口 " + GameRoot.I.Port;
                }
                else _waitText.text = "";
            }

            if (me == null) return;

            if (_hp != null)
            {
                _hp.text = me.Health.Hp.ToString();
                _hp.color = me.Health.Hp > 50 ? Color.white : new Color(1f, 0.5f, 0.45f);
            }

            if (_hpFill != null)
            {
                float f = Mathf.Clamp01(me.Health01);
                RectTransform rt = _hpFill.rectTransform;
                rt.sizeDelta = new Vector2(260f * f, 22f);
                _hpFill.color = Color.Lerp(new Color(0.9f, 0.25f, 0.2f), new Color(0.36f, 0.85f, 0.48f), f);
            }

            if (me.Weapon != null)
            {
                if (_ammo != null) _ammo.text = me.Weapon.AmmoInMag.ToString();
                if (_reserve != null) _reserve.text = "/ " + me.Weapon.ReserveAmmo;
                if (_weaponName != null)
                {
                    if (me.Weapon.IsReloading) _weaponName.text = "换弹中…";
                    else _weaponName.text = me.Weapon.Def.ShortName + (me.Weapon.ActiveSlot == 0 ? " [1]" : " [2]");
                }
            }

            if (_score != null)
            {
                int my = GameRoot.I.MyTeam;
                _score.text = "我方 " + GameRoot.I.TeamKills[my] + "  /  " + GameRoot.I.KillsToWin +
                              "      敌方 " + GameRoot.I.TeamKills[1 - my];
            }

            if (_timer != null)
            {
                float t = Mathf.Max(0f, GameRoot.I.MatchLeft);
                _timer.text = Mathf.FloorToInt(t / 60f).ToString("00") + ":" + Mathf.FloorToInt(t % 60f).ToString("00");
            }

            if (_fpsText != null)
            {
                _fpsText.text = Mathf.RoundToInt(GameRoot.I.Fps) + " FPS";
            }

            // 准星散布
            float spread = me.Weapon != null ? me.Weapon.CurrentSpread() : 2f;
            float gap = 10f + spread * 7f;
            if (_crossT != null)
            {
                _crossT.rectTransform.anchoredPosition = new Vector2(0f, gap);
                _crossB.rectTransform.anchoredPosition = new Vector2(0f, -gap);
                _crossL.rectTransform.anchoredPosition = new Vector2(-gap, 0f);
                _crossR.rectTransform.anchoredPosition = new Vector2(gap, 0f);
            }

            // 命中标记
            if (_hitMarker != null)
            {
                float a = Mathf.Clamp01((_hitUntil - Time.time) / 0.12f);
                Color c = _hitMarker.color;
                c.a = a;
                _hitMarker.color = c;
                _hitPunch = Mathf.MoveTowards(_hitPunch, 0f, Time.deltaTime * 8f);
                _hitMarker.rectTransform.localScale = Vector3.one * (1f + _hitPunch * 0.35f);
            }

            // 死亡遮罩与倒计时
            bool dead = !me.IsAlive;
            if (_deathOverlay != null)
            {
                if (_deathOverlay.gameObject.activeSelf != dead)
                    _deathOverlay.gameObject.SetActive(dead);
                if (dead && _deathText != null)
                    _deathText.text = GameRoot.I.IsServerSide
                        ? "你已阵亡 · " + Mathf.CeilToInt(GameConfig.RespawnDelay) + " 秒后重生"
                        : "你已阵亡 · 等待重生";
            }

            // 结算面板关闭
            if (_resultPanel != null && _resultPanel.gameObject.activeSelf && !GameRoot.I.MatchOver)
                _resultPanel.gameObject.SetActive(false);
        }
    }
}
