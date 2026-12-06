using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BBL
{
    /// <summary>按住式按钮：不用 uGUI Button，直接吃 Pointer 事件，方便读持续状态。</summary>
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public bool Held;
        public bool DownEdge;

        public void OnPointerDown(PointerEventData e) { Held = true; DownEdge = true; }
        public void OnPointerUp(PointerEventData e) { Held = false; }
        void OnDisable() { Held = false; DownEdge = false; }

        public bool ConsumeDown()
        {
            bool b = DownEdge;
            DownEdge = false;
            return b;
        }
    }

    /// <summary>
    /// 手机触屏操作层：左下虚拟摇杆 + 右侧滑屏视角 + 右下动作按钮。
    /// 同时支持 PC 鼠标拖拽摇杆，方便在编辑器里调试。
    /// </summary>
    public class MobileControls : MonoBehaviour
    {
        Canvas _canvas;
        RectTransform _joyArea;
        RectTransform _joyHandle;
        HoldButton _fire, _jump, _crouch, _reload, _switch, _ads;

        Vector2 _move;
        Vector2 _look;
        int _joyFinger = -1;
        int _lookFinger = -1;

        public bool Active;

        public Vector2 MoveAxis { get { return _move; } }
        public bool FireHeld { get { return _fire != null && _fire.Held; } }
        public bool JumpHeld { get { return _jump != null && _jump.Held; } }
        public bool CrouchHeld { get { return _crouch != null && _crouch.Held; } }
        public bool AdsHeld { get { return _ads != null && _ads.Held; } }
        public bool SprintHeld { get { return _move.magnitude > 0.92f; } }

        public bool ConsumeReload() { return _reload != null && _reload.ConsumeDown(); }
        public bool ConsumeSwitch() { return _switch != null && _switch.ConsumeDown(); }

        public Vector2 ConsumeLook()
        {
            Vector2 v = _look;
            _look = Vector2.zero;
            return v;
        }

        // ------------------------------------------------------------------
        public static MobileControls Create()
        {
            Canvas c = UIFactory.MakeCanvas("TouchCanvas", 60);
            MobileControls m = c.gameObject.AddComponent<MobileControls>();
            m._canvas = c;
            m.Build();
            return m;
        }

        void Build()
        {
            RectTransform root = _canvas.GetComponent<RectTransform>();
            Color btnColor = new Color(1f, 1f, 1f, 0.14f);
            Color fireColor = new Color(1f, 0.32f, 0.22f, 0.3f);

            // 摇杆
            _joyArea = UIFactory.Rect(root, "joy", new Vector2(0f, 0f), new Vector2(0.5f, 0.5f),
                                      new Vector2(160f, 160f), new Vector2(230f, 230f));
            Image joyBg = _joyArea.gameObject.AddComponent<Image>();
            joyBg.color = new Color(1f, 1f, 1f, 0.07f);
            joyBg.raycastTarget = true;

            RectTransform handle = UIFactory.Rect(_joyArea, "knob", new Vector2(0.5f, 0.5f),
                                                  new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(84f, 84f));
            Image hi = handle.gameObject.AddComponent<Image>();
            hi.color = new Color(1f, 1f, 1f, 0.22f);
            hi.raycastTarget = false;
            _joyHandle = handle;

            UIFactory.Label(_joyArea, "hint", "移动", 16, new Color(1f, 1f, 1f, 0.25f),
                            new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(120f, 20f), TextAnchor.MiddleCenter);

            // 动作按钮
            _fire = MakeButton(root, "fire", "开火", new Vector2(1f, 0f), new Vector2(-150f, 140f),
                               new Vector2(140f, 140f), fireColor, 30);
            _ads = MakeButton(root, "ads", "瞄准", new Vector2(1f, 0f), new Vector2(-150f, 292f),
                              new Vector2(120f, 74f), btnColor, 22);
            _jump = MakeButton(root, "jump", "跳", new Vector2(1f, 0f), new Vector2(-300f, 110f),
                               new Vector2(88f, 88f), btnColor, 24);
            _crouch = MakeButton(root, "crouch", "蹲", new Vector2(1f, 0f), new Vector2(-300f, 212f),
                                 new Vector2(88f, 88f), btnColor, 24);
            _reload = MakeButton(root, "reload", "换弹", new Vector2(1f, 0f), new Vector2(-292f, 318f),
                                 new Vector2(100f, 66f), btnColor, 20);
            _switch = MakeButton(root, "switch", "切枪", new Vector2(1f, 0f), new Vector2(-404f, 316f),
                                 new Vector2(100f, 66f), btnColor, 20);
        }

        HoldButton MakeButton(RectTransform parent, string name, string label, Vector2 anchor,
                              Vector2 pos, Vector2 size, Color color, int fontSize)
        {
            RectTransform rt = UIFactory.Rect(parent, name, anchor, new Vector2(0.5f, 0.5f), pos, size);
            Image img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = true;

            HoldButton hb = rt.gameObject.AddComponent<HoldButton>();

            Text t = UIFactory.Label(rt, "l", label, fontSize, new Color(1f, 1f, 1f, 0.85f),
                                     new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter);
            UIFactory.Fill(t.rectTransform, 2f);
            return hb;
        }

        public void SetActive(bool v)
        {
            Active = v;
            if (_canvas != null) _canvas.gameObject.SetActive(v);
            if (!v)
            {
                _move = Vector2.zero;
                _look = Vector2.zero;
                _joyFinger = -1;
                _lookFinger = -1;
            }
        }

        // ------------------------------------------------------------------
        void Update()
        {
            if (!Active) return;
            float dt = Time.deltaTime;

            if (Input.touchSupported && Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    Touch t = Input.GetTouch(i);
                    Vector2 p = t.position;

                    if (t.phase == TouchPhase.Began)
                    {
                        if (_joyFinger < 0 && RectTransformUtility.RectangleContainsScreenPoint(_joyArea, p, null))
                        {
                            _joyFinger = t.fingerId;
                            ApplyJoystick(p);
                        }
                        else if (_lookFinger < 0 && !IsOverUI(t.fingerId))
                        {
                            _lookFinger = t.fingerId;
                        }
                        continue;
                    }

                    if (t.fingerId == _joyFinger)
                    {
                        ApplyJoystick(p);
                    }
                    else if (t.fingerId == _lookFinger)
                    {
                        _look += t.deltaPosition;
                    }

                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                    {
                        if (t.fingerId == _joyFinger)
                        {
                            _joyFinger = -1;
                            _move = Vector2.zero;
                            if (_joyHandle != null) _joyHandle.anchoredPosition = Vector2.zero;
                        }
                        if (t.fingerId == _lookFinger) _lookFinger = -1;
                    }
                }
            }
            else if (Application.isEditor || Application.platform == RuntimePlatform.WindowsPlayer)
            {
                // PC 调试：鼠标按住摇杆区域拖动
                if (Input.GetMouseButton(0) &&
                    RectTransformUtility.RectangleContainsScreenPoint(_joyArea, Input.mousePosition, null))
                {
                    ApplyJoystick(Input.mousePosition);
                }
                else if (Input.GetMouseButtonUp(0))
                {
                    _move = Vector2.zero;
                    if (_joyHandle != null) _joyHandle.anchoredPosition = Vector2.zero;
                }
            }

            // 摇杆视觉反馈
            if (_joyHandle != null && _joyFinger < 0)
                _joyHandle.anchoredPosition = Vector2.Lerp(_joyHandle.anchoredPosition, Vector2.zero, dt * 12f);
        }

        void ApplyJoystick(Vector2 screenPos)
        {
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_joyArea, screenPos, null, out local)) return;

            float r = _joyArea.rect.width * 0.5f;
            Vector2 norm = Vector2.ClampMagnitude(local / r, 1f);
            _move = norm;
            if (_joyHandle != null) _joyHandle.anchoredPosition = norm * (r - 46f);
        }

        bool IsOverUI(int fingerId)
        {
            if (EventSystem.current == null) return false;
            return EventSystem.current.IsPointerOverGameObject(fingerId);
        }
    }
}
