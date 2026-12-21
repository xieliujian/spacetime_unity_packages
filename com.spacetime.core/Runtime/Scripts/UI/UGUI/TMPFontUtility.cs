using ST.Core.Logging;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace ST.Core.UI
{
    /// <summary>
    /// 启动与业务界面共用的运行时 TMP 字体缓存，按源 TTF 创建动态 SDF 字体。
    /// </summary>
    public static class TMPFontUtility
    {
        /// <summary>当前配置的源字体。</summary>
        static Font s_Font;

        /// <summary>由源字体创建的运行时动态 TMP 字体。</summary>
        static TMP_FontAsset s_TmpFont;

        /// <summary>设置运行时界面字体，由界面预制体序列化引用传入。</summary>
        /// <param name="font">界面使用的源字体。</param>
        public static void SetFont(Font font)
        {
            bool hasFont = font != null;
            if (!hasFont)
            {
                return;
            }

            bool isChanged = !ReferenceEquals(s_Font, font);
            s_Font = font;
            if (isChanged)
            {
                s_TmpFont = null;
            }
        }

        /// <summary>获取运行时生成的 TMP 字体，首次使用时创建动态 SDF 图集。</summary>
        /// <returns>可用于 TMP 文本的动态字体资产。</returns>
        public static TMP_FontAsset GetTmpFont()
        {
            TMP_FontAsset result = s_TmpFont;
            bool hasCachedFont = result != null;
            if (!hasCachedFont)
            {
                Font font = GetFont();
                bool isFontNull = font == null;
                if (isFontNull)
                {
                    result = GetDefaultTmpFont("运行时界面源字体为空");
                }
                else
                {
                    TMP_FontAsset created = TMP_FontAsset.CreateFontAsset(font, 90, 9,
                        GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
                    bool isCreatedNull = created == null;
                    if (isCreatedNull)
                    {
                        result = GetDefaultTmpFont("TMP_FontAsset.CreateFontAsset 返回空");
                    }
                    else
                    {
                        created.name = "fzhjtTmpRuntime";
                        s_TmpFont = created;
                        result = s_TmpFont;
                    }
                }
            }

            return result;
        }

        /// <summary>读取运行时界面字体，尚未配置时回退到 Unity 内置字体。</summary>
        /// <returns>当前运行时界面字体。</returns>
        public static Font GetFont()
        {
            Font result = s_Font;
            bool hasFont = result != null;
            if (!hasFont)
            {
                result = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                bool isFontNull = result == null;
                if (isFontNull)
                {
                    STLogger.LogError("运行时界面字体未配置，且内置字体加载失败。");
                }

                s_Font = result;
            }

            return result;
        }

        /// <summary>动态字体创建失败时回退到 TMP 默认字体。</summary>
        /// <param name="reason">失败原因，用于日志定位。</param>
        /// <returns>TMP 默认字体；未配置时返回 null。</returns>
        static TMP_FontAsset GetDefaultTmpFont(string reason)
        {
            TMP_FontAsset defaultFont = TMP_Settings.defaultFontAsset;
            TMP_FontAsset result = defaultFont;
            bool isDefaultNull = defaultFont == null;
            if (isDefaultNull)
            {
                STLogger.LogErrorF("运行时 TMP 字体不可用：{0}，且未找到 TMP 默认字体。", reason);
            }
            else
            {
                STLogger.LogWarningF("运行时 TMP 字体不可用：{0}，改用 TMP 默认字体。", reason);
                s_TmpFont = defaultFont;
            }

            return result;
        }
    }
}
