using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BBL
{
    /// <summary>
    /// 纯代码 uGUI 工厂：不依赖任何预制体，尺寸按 1280x720 参考分辨率。
    /// </summary>
    public static class UIFactory
    {
        public static Canvas MakeCanvas(string name, int order)
        {
            GameObject go = new GameObject(name);
            Canvas c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;

            CanvasScaler cs = go.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1280f, 720f);
            cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            cs.matchWidthOrHeight = 1f;   // 以高度为基准：超宽屏下 720 布局不会被上下裁掉

            go.AddComponent<GraphicRaycaster>();
            EnsureEventSystem();
            return c;
        }

        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pivot,
                                         Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static void Fill(RectTransform rt, float pad)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, pad);
            rt.offsetMax = new Vector2(-pad, -pad);
        }

        public static Image Box(RectTransform parent, string name, Color color, Vector2 anchor,
                                Vector2 pos, Vector2 size)
        {
            RectTransform rt = Rect(parent, name, anchor, new Vector2(0.5f, 0.5f), pos, size);
            Image img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Image FullScreen(RectTransform parent, string name, Color color)
        {
            RectTransform rt = Rect(parent, name, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>带竖向渐变的整屏背景。</summary>
        public static Image GradientBg(RectTransform parent, string name, Color top, Color bottom)
        {
            Image img = FullScreen(parent, name, Color.white);
            img.sprite = UITex.VGradient(top, bottom);
            img.type = Image.Type.Simple;
            return img;
        }

        public static Text Label(RectTransform parent, string name, string text, int size, Color color,
                                 Vector2 anchor, Vector2 pos, Vector2 boxSize, TextAnchor align)
        {
            RectTransform rt = Rect(parent, name, anchor, new Vector2(0.5f, 0.5f), pos, boxSize);
            Text t = rt.gameObject.AddComponent<Text>();
            t.font = Lib.UIFont;
            t.fontStyle = FontStyle.Bold;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.supportRichText = true;
            Shadow sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.5f);
            sh.effectDistance = new Vector2(1f, -1f);
            return t;
        }

        public static Button Btn(RectTransform parent, string label, Vector2 anchor, Vector2 pos,
                                    Vector2 size, System.Action onClick)
        {
            return Btn(parent, label, anchor, pos, size, onClick, new Color(0.14f, 0.17f, 0.21f, 0.97f));
        }

        public static Button Btn(RectTransform parent, string label, Vector2 anchor, Vector2 pos,
                                    Vector2 size, System.Action onClick, Color tint)
        {
            RectTransform rt = Rect(parent, "btn_" + label, anchor, new Vector2(0.5f, 0.5f), pos, size);

            Image bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = UITex.CutCorner(UITheme.Cut);
            bg.type = Image.Type.Sliced;
            bg.color = tint;

            Outline ol = rt.gameObject.AddComponent<Outline>();
            ol.effectColor = UITheme.Stroke;
            ol.effectDistance = new Vector2(1f, -1f);

            // 左侧标识条
            Image bar = UIFactory.Box(rt, "bar", UITheme.Accent, new Vector2(0f, 0.5f), new Vector2(3f, 0f),
                                      new Vector2(3f, 0f));
            bar.rectTransform.anchorMin = new Vector2(0f, 0f);
            bar.rectTransform.anchorMax = new Vector2(0f, 1f);
            bar.rectTransform.sizeDelta = new Vector2(3f, -14f);
            bar.rectTransform.anchoredPosition = new Vector2(3f, 0f);

            Button b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = bg;
            ColorBlock cb = b.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.9f, 0.97f, 1.05f);
            cb.pressedColor = new Color(0.7f, 0.85f, 1f);
            cb.selectedColor = Color.white;
            cb.fadeDuration = 0.06f;
            b.colors = cb;

            Text t = Label(rt, "label", label, UITheme.FsH2, UITheme.Text, new Vector2(0.5f, 0.5f), Vector2.zero,
                           Vector2.zero, TextAnchor.MiddleCenter);
            t.fontStyle = FontStyle.Bold;
            Fill(t.rectTransform, 4f);
            Shadow sh = t.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.55f);
            sh.effectDistance = new Vector2(1f, -1f);

            if (onClick != null) b.onClick.AddListener(() => onClick());
            return b;
        }

        public static InputField TextField(RectTransform parent, string placeholder, Vector2 anchor,
                                       Vector2 pos, Vector2 size)
        {
            RectTransform rt = Rect(parent, "input", anchor, new Vector2(0.5f, 0.5f), pos, size);
            Image bg = rt.gameObject.AddComponent<Image>();
            bg.color = new Color(0.1f, 0.12f, 0.15f, 0.98f);

            InputField f = rt.gameObject.AddComponent<InputField>();

            Text txt = Label(rt, "text", "", 22, Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero,
                             TextAnchor.MiddleLeft);
            Fill(txt.rectTransform, 10f);
            txt.raycastTarget = true;

            Text ph = Label(rt, "placeholder", placeholder, 22, new Color(1f, 1f, 1f, 0.35f),
                            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, TextAnchor.MiddleLeft);
            Fill(ph.rectTransform, 10f);

            f.textComponent = txt;
            f.placeholder = ph;
            f.targetGraphic = bg;
            f.lineType = InputField.LineType.SingleLine;
            f.characterLimit = 32;
            return f;
        }

        public static Text Set(Text t, string text) { if (t != null) t.text = text; return t; }
    }
}
