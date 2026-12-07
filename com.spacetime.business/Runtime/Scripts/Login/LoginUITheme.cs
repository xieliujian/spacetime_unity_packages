using UnityEngine;

namespace ST.Business.Login
{
    /// <summary>登录界面配色与常用尺寸，保证代码创建的控件风格统一。</summary>
    public static class LoginUITheme
    {
        // 配色
        public static readonly Color OVERLAY_COLOR = new Color(0f, 0f, 0f, 0.55f); // 全屏遮罩
        public static readonly Color PANEL_COLOR = new Color(0.08f, 0.11f, 0.16f, 0.92f); // 弹窗底色
        public static readonly Color FIELD_COLOR = new Color(0f, 0f, 0f, 0.32f); // 输入框与区服按钮底色
        public static readonly Color BUTTON_COLOR = new Color(1f, 0.76f, 0.26f, 1f); // 开始游戏按钮底色
        public static readonly Color BUTTON_PRESSED_COLOR = new Color(0.88f, 0.58f, 0.16f, 1f); // 按钮按下颜色
        public static readonly Color SECONDARY_BUTTON_COLOR = new Color(0.22f, 0.28f, 0.38f, 0.95f); // 次级按钮底色
        public static readonly Color TEXT_PRIMARY = new Color(1f, 1f, 1f, 1f); // 主文本颜色
        public static readonly Color TEXT_SECONDARY = new Color(0.96f, 0.96f, 0.96f, 1f); // 次要文本颜色
        public static readonly Color TEXT_MUTED = new Color(0.90f, 0.90f, 0.90f, 1f); // 弱化文本颜色
        public static readonly Color LINK_COLOR = new Color(1f, 0.94f, 0.65f, 1f); // 协议链接颜色
        public static readonly Color CHECK_COLOR = new Color(1f, 1f, 1f, 1f); // 勾选颜色
        public static readonly Color STATUS_SMOOTH = new Color(0.35f, 0.95f, 0.45f, 1f); // 流畅状态颜色
        public static readonly Color STATUS_BUSY = new Color(1f, 0.78f, 0.24f, 1f); // 繁忙状态颜色
        public static readonly Color STATUS_MAINTENANCE = new Color(0.55f, 0.58f, 0.62f, 1f); // 维护状态颜色
        public static readonly Color TOAST_COLOR = new Color(0f, 0f, 0f, 0.78f); // 浮动提示底色
        public static readonly Color SHADOW_COLOR = new Color(0f, 0f, 0f, 0.75f); // 文本阴影颜色
        public static readonly Color TEXT_OUTLINE = new Color(0.12f, 0.08f, 0.05f, 0.96f); // 亮背景文本描边
        public static readonly Color START_TEXT_COLOR = new Color(1f, 0.95f, 0.68f, 1f); // 开始游戏文字
        public static readonly Color START_OUTLINE_COLOR = new Color(0.48f, 0.21f, 0.03f, 1f); // 开始游戏描边
        public static readonly Color MODAL_BG_COLOR = new Color(1f, 0.94f, 0.81f, 0.98f); // 弹窗米色底
        public static readonly Color MODAL_ROW_COLOR = new Color(1f, 0.99f, 0.93f, 1f); // 弹窗行底色
        public static readonly Color MODAL_ROW_SELECTED_COLOR = new Color(1f, 0.82f, 0.28f, 1f); // 选中行底色
        public static readonly Color MODAL_TEXT_COLOR = new Color(0.36f, 0.18f, 0.06f, 1f); // 弹窗文字颜色
        public static readonly Color MODAL_OUTLINE_COLOR = new Color(0.78f, 0.55f, 0.30f, 0.9f); // 弹窗描边颜色

        // 字号
        public const int TITLE_FONT_SIZE = 64; // 游戏标题字号
        public const int SUBTITLE_FONT_SIZE = 20; // 标题副字号
        public const int NORMAL_FONT_SIZE = 30; // 常规文本字号
        public const int BUTTON_FONT_SIZE = 64; // 主按钮字号
        public const int SMALL_FONT_SIZE = 24; // 小号文本字号
        public const int LEGAL_FONT_SIZE = 21; // 底部提示字号
        public const int MODAL_TITLE_FONT_SIZE = 32; // 弹窗标题字号
        public const int MODAL_CONTENT_FONT_SIZE = 22; // 弹窗内容字号
        public const int TOAST_FONT_SIZE = 22; // 浮动提示字号
        public const int FUNCTION_ICON_FONT_SIZE = 26; // 右上角功能按钮字号
        public const int FUNCTION_LABEL_FONT_SIZE = 22; // 右上角功能标签字号
    }
}