using UnityEngine;
using UnityEngine.UI;

namespace BBL
{
    /// <summary>暂停弹窗：半透明遮罩 + 切角面板，与主菜单同一套视觉语言。</summary>
    public class PauseMenu : MonoBehaviour
    {
        Canvas _canvas;
        GameObject _panel;
        Text _title;

        public static PauseMenu Create()
        {
            Canvas c = UIFactory.MakeCanvas("PauseCanvas", 90);
            PauseMenu m = c.gameObject.AddComponent<PauseMenu>();
            m._canvas = c;
            m.Build();
            return m;
        }

        void Build()
        {
            RectTransform root = _canvas.GetComponent<RectTransform>();

            // 全屏遮罩
            Image dim = UIFactory.FullScreen(root, "dim", new Color(0f, 0f, 0f, 0.62f));
            dim.raycastTarget = true;

            // 中央面板
            RectTransform p = UIFactory.Rect(root, "panel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                             Vector2.zero, new Vector2(460f, 420f));
            Image bg = p.gameObject.AddComponent<Image>();
            bg.sprite = UITex.CutCorner(0.08f);
            bg.type = Image.Type.Sliced;
            bg.color = UITheme.PanelSolid;
            Outline ol = p.gameObject.AddComponent<Outline>();
            ol.effectColor = UITheme.StrokeHi;
            ol.effectDistance = new Vector2(1f, -1f);

            UIFactory.Box(p, "acc", UITheme.Accent, new Vector2(0f, 1f), new Vector2(24f, -26f), new Vector2(3f, 34f));
            _title = UIFactory.Label(p, "title", "已暂停", 34, UITheme.Text, new Vector2(0.5f, 1f),
                                     new Vector2(0f, -48f), new Vector2(400f, 48f), TextAnchor.MiddleCenter);
            UIFactory.Box(p, "line", UITheme.Divider, new Vector2(0.5f, 1f), new Vector2(0f, -92f),
                          new Vector2(400f, 1f));

            UIFactory.Btn(p, "继续游戏", new Vector2(0.5f, 0.5f), new Vector2(0f, 40f),
                          new Vector2(300f, 52f), OnResume, UITheme.AccentDim);
            UIFactory.Btn(p, "返回主菜单", new Vector2(0.5f, 0.5f), new Vector2(0f, -30f),
                          new Vector2(300f, 52f), OnLeave, UITheme.PanelHi);
            UIFactory.Btn(p, "退出游戏", new Vector2(0.5f, 0.5f), new Vector2(0f, -100f),
                          new Vector2(300f, 52f), OnQuit, UITheme.PanelHi);

            _panel = p.gameObject;
            _canvas.gameObject.SetActive(false);
        }

        void OnResume() { Hide(); }
        void OnLeave() { Hide(); if (GameRoot.I != null) GameRoot.I.LeaveToMenu(); }
        void OnQuit() { if (GameRoot.I != null) GameRoot.I.QuitGame(); }

        public bool IsOpen { get { return _canvas != null && _canvas.gameObject.activeSelf; } }

        public void Show()
        {
            if (_canvas != null) _canvas.gameObject.SetActive(true);
        }

        public void Hide()
        {
            if (_canvas != null) _canvas.gameObject.SetActive(false);
        }
    }
}
