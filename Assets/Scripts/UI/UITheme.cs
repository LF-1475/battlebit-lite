using UnityEngine;

namespace BBL
{
    /// <summary>
    /// 现代军事战术风格 UI 主题（参考三角洲行动的视觉语言，不复制素材）。
    /// 暗色低饱和 + 炭黑/暗军绿 + 少量荧光绿与橙红。
    /// </summary>
    public static class UITheme
    {
        // ---------------- 颜色 ----------------
        public static readonly Color Bg          = new Color(0.043f, 0.055f, 0.049f, 1f);      // #0B0E0C 背景
        public static readonly Color BgDeep      = new Color(0.027f, 0.035f, 0.031f, 1f);      // #070908 更深
        public static readonly Color Panel       = new Color(0.070f, 0.090f, 0.078f, 0.90f);   // 磨砂面板
        public static readonly Color PanelSolid  = new Color(0.070f, 0.090f, 0.078f, 0.97f);
        public static readonly Color PanelHi     = new Color(0.105f, 0.135f, 0.115f, 0.94f);   // 高亮面板
        public static readonly Color Stroke      = new Color(0.165f, 0.225f, 0.190f, 1f);      // 细描边
        public static readonly Color StrokeHi    = new Color(0.360f, 0.520f, 0.420f, 1f);
        public static readonly Color Divider     = new Color(0.200f, 0.260f, 0.220f, 0.55f);

        public static readonly Color Text        = new Color(0.900f, 0.930f, 0.900f, 1f);      // 主文字
        public static readonly Color TextDim     = new Color(0.470f, 0.520f, 0.490f, 1f);      // 次文字
        public static readonly Color TextMute    = new Color(0.300f, 0.345f, 0.320f, 1f);      // 弱文字

        public static readonly Color Accent      = new Color(0.610f, 1.000f, 0.360f, 1f);      // 荧光绿
        public static readonly Color AccentDim   = new Color(0.260f, 0.430f, 0.220f, 1f);
        public static readonly Color Danger      = new Color(1.000f, 0.340f, 0.200f, 1f);      // 橙红
        public static readonly Color DangerDim   = new Color(0.400f, 0.150f, 0.100f, 1f);
        public static readonly Color Warn        = new Color(1.000f, 0.720f, 0.300f, 1f);      // 琥珀
        public static readonly Color Cyan        = new Color(0.420f, 0.840f, 0.880f, 1f);      // 队友/信息
        public static readonly Color Black       = new Color(0f, 0f, 0f, 1f);

        // ---------------- 字号（1280x720 参考） ----------------
        public const int FsDisplay = 72;
        public const int FsTitle   = 44;
        public const int FsH1      = 32;
        public const int FsH2      = 24;
        public const int FsBody    = 20;
        public const int FsSmall   = 17;
        public const int FsTiny    = 14;
        public const int FsNumBig  = 56;
        public const int FsNumMid  = 34;

        // ---------------- 尺寸 ----------------
        public const float Cut = 0.16f;          // 切角比例（相对短边）
        public const float BtnW = 300f;
        public const float BtnH = 54f;
        public const float BtnGap = 62f;

        public static Color A(Color c, float a) { c.a = a; return c; }
    }
}
