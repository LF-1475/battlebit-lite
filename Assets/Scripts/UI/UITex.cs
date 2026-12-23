using System.Collections.Generic;
using UnityEngine;

namespace BBL
{
    /// <summary>
    /// 运行时生成 UI 贴图（圆角矩形、圆、渐变、细线），
    /// 让界面摆脱纯色方块感，同时不引入任何图片资源。
    /// </summary>
    public static class UITex
    {
        static readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>();

        static Sprite Cached(string key, System.Func<Sprite> make)
        {
            Sprite s;
            if (_cache.TryGetValue(key, out s) && s != null) return s;
            s = make();
            _cache[key] = s;
            return s;
        }

        /// <summary>圆角矩形，九宫格拉伸，用于按钮与面板。</summary>
        public static Sprite Rounded(float radius01)
        {
            string k = "r" + Mathf.RoundToInt(radius01 * 100f);
            return Cached(k, () =>
            {
                int S = 64;
                Texture2D t = new Texture2D(S, S, TextureFormat.RGBA32, false);
                t.wrapMode = TextureWrapMode.Clamp;
                t.filterMode = FilterMode.Bilinear;
                float r = Mathf.Clamp(radius01, 0.02f, 0.5f) * S;
                Color32[] px = new Color32[S * S];
                for (int y = 0; y < S; y++)
                {
                    for (int x = 0; x < S; x++)
                    {
                        float dx = Mathf.Max(0f, Mathf.Max(r - x, x - (S - 1 - r)));
                        float dy = Mathf.Max(0f, Mathf.Max(r - y, y - (S - 1 - r)));
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01(r - d + 0.6f);
                        px[y * S + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                    }
                }
                t.SetPixels32(px);
                t.Apply();
                Sprite s = Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0,
                                         SpriteMeshType.FullRect, new Vector4(r, r, r, r));
                s.name = k;
                return s;
            });
        }

        /// <summary>抗锯齿实心圆，用于摇杆与圆形按钮。</summary>
        public static Sprite Circle()
        {
            return Cached("circle", () =>
            {
                int S = 128;
                Texture2D t = new Texture2D(S, S, TextureFormat.RGBA32, false);
                t.wrapMode = TextureWrapMode.Clamp;
                t.filterMode = FilterMode.Bilinear;
                Color32[] px = new Color32[S * S];
                float c = (S - 1) * 0.5f;
                float rad = S * 0.5f - 1f;
                for (int y = 0; y < S; y++)
                {
                    for (int x = 0; x < S; x++)
                    {
                        float dx = x - c, dy = y - c;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01(rad - d + 0.8f);
                        px[y * S + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                    }
                }
                t.SetPixels32(px);
                t.Apply();
                Sprite s = Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
                s.name = "circle";
                return s;
            });
        }

        /// <summary>圆环（摇杆外圈、准星点缀）。</summary>
        public static Sprite Ring()
        {
            return Cached("ring", () =>
            {
                int S = 128;
                Texture2D t = new Texture2D(S, S, TextureFormat.RGBA32, false);
                t.wrapMode = TextureWrapMode.Clamp;
                t.filterMode = FilterMode.Bilinear;
                Color32[] px = new Color32[S * S];
                float c = (S - 1) * 0.5f;
                float outer = S * 0.5f - 1f;
                float inner = outer - 5f;
                for (int y = 0; y < S; y++)
                {
                    for (int x = 0; x < S; x++)
                    {
                        float dx = x - c, dy = y - c;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01(outer - d + 0.8f) * Mathf.Clamp01(d - inner + 0.8f);
                        px[y * S + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                    }
                }
                t.SetPixels32(px);
                t.Apply();
                Sprite s = Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
                s.name = "ring";
                return s;
            });
        }

        /// <summary>竖向渐变，用于背景与卡片叠层。</summary>
        public static Sprite VGradient(Color top, Color bottom)
        {
            string k = "g" + ColorKey(top) + ColorKey(bottom);
            return Cached(k, () =>
            {
                int H = 128;
                Texture2D t = new Texture2D(4, H, TextureFormat.RGBA32, false);
                t.wrapMode = TextureWrapMode.Clamp;
                t.filterMode = FilterMode.Bilinear;
                Color32[] px = new Color32[4 * H];
                for (int y = 0; y < H; y++)
                {
                    Color c = Color.Lerp(bottom, top, (float)y / (H - 1));
                    Color32 c32 = c;
                    for (int x = 0; x < 4; x++) px[y * 4 + x] = c32;
                }
                t.SetPixels32(px);
                t.Apply();
                Sprite s = Sprite.Create(t, new Rect(0, 0, 4, H), new Vector2(0.5f, 0.5f), 100f);
                s.name = "vgrad";
                return s;
            });
        }

        /// <summary>狙击镜遮罩：中心圆形透明，外围不透明黑。16:9 比例，全屏拉伸后仍是圆。</summary>
        public static Sprite ScopeMask()
        {
            return Cached("scopemask", () =>
            {
                int W = 1024, H = 576;
                Texture2D t = new Texture2D(W, H, TextureFormat.RGBA32, false);
                t.wrapMode = TextureWrapMode.Clamp;
                t.filterMode = FilterMode.Bilinear;
                Color32[] px = new Color32[W * H];
                float cx = W * 0.5f, cy = H * 0.5f;
                float r = H * 0.31f;
                float soft = 6f;
                for (int y = 0; y < H; y++)
                {
                    for (int x = 0; x < W; x++)
                    {
                        float dx = x - cx, dy = y - cy;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        // 圆外纯黑；圆内靠近边缘有一圈镜筒暗角
                        float a;
                        if (d > r) a = Mathf.Lerp(0.72f, 1f, Mathf.Clamp01((d - r) / soft));
                        else
                        {
                            float edge = Mathf.Clamp01((r - d) / (r * 0.22f));
                            a = Mathf.Lerp(0.62f, 0f, edge);   // 镜筒内壁阴影
                        }
                        px[y * W + x] = new Color32(0, 0, 0, (byte)(Mathf.Clamp01(a) * 255f));
                    }
                }
                t.SetPixels32(px);
                t.Apply();
                Sprite sp = Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f);
                sp.name = "scopemask";
                return sp;
            });
        }

        /// <summary>中心透明圆（全屏遮罩用，不带黑边）。</summary>
        public static Sprite CircleAlpha()
        {
            return Cached("circlealpha", () =>
            {
                int S = 256;
                Texture2D t = new Texture2D(S, S, TextureFormat.RGBA32, false);
                t.wrapMode = TextureWrapMode.Clamp;
                t.filterMode = FilterMode.Bilinear;
                Color32[] px = new Color32[S * S];
                float c = (S - 1) * 0.5f;
                float r = S * 0.48f;
                for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = x - c, dy = y - c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((r - d) / 2f);
                    px[y * S + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
                t.SetPixels32(px);
                t.Apply();
                Sprite sp = Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
                sp.name = "circlealpha";
                return sp;
            });
        }

        /// <summary>切角矩形（斜切几何），九宫格拉伸。用于按钮与面板。</summary>
        public static Sprite CutCorner(float cut01)
        {
            string k = "cut" + Mathf.RoundToInt(cut01 * 100f);
            return Cached(k, () =>
            {
                int S = 64;
                Texture2D t = new Texture2D(S, S, TextureFormat.RGBA32, false);
                t.wrapMode = TextureWrapMode.Clamp;
                t.filterMode = FilterMode.Bilinear;
                float c = Mathf.Clamp(cut01, 0.02f, 0.45f) * S;
                Color32[] px = new Color32[S * S];
                for (int y = 0; y < S; y++)
                {
                    for (int x = 0; x < S; x++)
                    {
                        float fx = x + 0.5f, fy = y + 0.5f;
                        float dx = Mathf.Min(fx, S - fx);
                        float dy = Mathf.Min(fy, S - fy);
                        float a = 1f;
                        if (dx < c && dy < c)
                        {
                            float d = (dx + dy - c) * 0.70710678f;
                            a = Mathf.Clamp01(d + 0.5f);
                        }
                        px[y * S + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                    }
                }
                t.SetPixels32(px);
                t.Apply();
                Sprite sp = Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0,
                                          SpriteMeshType.FullRect, new Vector4(c, c, c, c));
                sp.name = k;
                return sp;
            });
        }

        /// <summary>45° 斜纹底纹（面板装饰，低透明度）。</summary>
        public static Sprite Stripe()
        {
            return Cached("stripe", () =>
            {
                int S = 32;
                Texture2D t = new Texture2D(S, S, TextureFormat.RGBA32, false);
                t.wrapMode = TextureWrapMode.Repeat;
                t.filterMode = FilterMode.Bilinear;
                Color32[] px = new Color32[S * S];
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        int v = (x + y) % 8;
                        byte a = (byte)(v < 2 ? 255 : 0);
                        px[y * S + x] = new Color32(255, 255, 255, a);
                    }
                t.SetPixels32(px);
                t.Apply();
                Sprite sp = Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
                sp.name = "stripe";
                return sp;
            });
        }

        static int ColorKey(Color c)
        {
            return (Mathf.RoundToInt(c.r * 255f) << 24) | (Mathf.RoundToInt(c.g * 255f) << 16) |
                   (Mathf.RoundToInt(c.b * 255f) << 8) | Mathf.RoundToInt(c.a * 255f);
        }

        public static void SetSprite(UnityEngine.UI.Image img, Sprite s, bool sliced)
        {
            if (img == null) return;
            img.sprite = s;
            img.type = sliced ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
        }
    }
}
