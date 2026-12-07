using ST.Core;
using ST.Core.Logging;
using UnityEngine;
using UnityEngine.UI;

namespace ST.Business.GM
{
    /// <summary>常驻 GM 入口，使用 UGUI 按钮让 PC 鼠标与移动端触摸共用同一套点击链路。</summary>
    public class GMDebugEntry : MonoBehaviour
    {
        /// <summary>按钮宽度，按设计分辨率换算。</summary>
        const float BUTTON_WIDTH = 120f;

        /// <summary>按钮高度，按设计分辨率换算。</summary>
        const float BUTTON_HEIGHT = 72f;

        /// <summary>按钮与屏幕边缘的间距。</summary>
        const float BUTTON_MARGIN = 24f;

#if UI_ASSETBUNDLE
        /// <summary>ShellDebugInfo 所在 UI Bundle 目录。</summary>
        const string SHELL_DEBUG_INFO_PATH = "ui/prefab/";

        /// <summary>UI Bundle 内的预制体后缀。</summary>
        const string SHELL_DEBUG_INFO_SUFFIX = "";
#else
        /// <summary>ShellDebugInfo 所在编辑器 UI 目录。</summary>
        const string SHELL_DEBUG_INFO_PATH = "UI/prefab/";

        /// <summary>编辑器内的预制体后缀。</summary>
        const string SHELL_DEBUG_INFO_SUFFIX = ".prefab";
#endif

        /// <summary>ShellDebugInfo 预制体文件名。</summary>
        const string SHELL_DEBUG_INFO_FILENAME = "ShellDebugInfo";

        /// <summary>UI Bundle 不可用时的 Resources 回退路径。</summary>
        const string SHELL_DEBUG_INFO_RESOURCE_PATH = "Internal/LaunchShell/ShellDebugInfo";

        /// <summary>按钮背景颜色。</summary>
        static readonly Color s_ButtonColor = new Color(0.42f, 0.44f, 0.46f, 0.96f);

        /// <summary>常驻入口按钮。</summary>
        Button m_Button;

        /// <summary>常驻入口画布根节点。</summary>
        RectTransform m_CanvasRoot;

        /// <summary>优先加载 ShellDebugInfo 面板，缺失时回退到内置 GM 按钮。</summary>
        void Awake()
        {
            GameObject panelPrefab = LoadPanelPrefab();
            bool hasPanelPrefab = panelPrefab != null;
            if (hasPanelPrefab)
            {
                Instantiate(panelPrefab, transform, false);
                return;
            }

            CreateCanvas();
            CreateButton();
        }

        /// <summary>优先从 UI Bundle 加载调试面板，失败时回退到 Resources。</summary>
        /// <returns>可实例化的面板预制体，找不到时返回 null。</returns>
        GameObject LoadPanelPrefab()
        {
            ResourceModule resourceModule = ResourceModule.instance;
            bool hasResourceModule = resourceModule != null;
            if (hasResourceModule)
            {
                object loaded = resourceModule.LoadResourceSync(SHELL_DEBUG_INFO_PATH, SHELL_DEBUG_INFO_FILENAME,
                    SHELL_DEBUG_INFO_SUFFIX, ResourceType.GameObject);
                GameObject panelPrefab = loaded as GameObject;
                bool hasPanelPrefab = panelPrefab != null;
                if (hasPanelPrefab)
                {
                    return panelPrefab;
                }
            }

            GameObject fallbackPrefab = Resources.Load<GameObject>(SHELL_DEBUG_INFO_RESOURCE_PATH);
            return fallbackPrefab;
        }

        /// <summary>销毁时移除按钮监听。</summary>
        void OnDestroy()
        {
            bool hasButton = m_Button != null;
            if (hasButton)
            {
                m_Button.onClick.RemoveListener(OnClickButton);
            }
        }

        /// <summary>创建独立覆盖画布，保证入口始终显示在游戏界面之上。</summary>
        void CreateCanvas()
        {
            GameObject canvasObject = new GameObject("GMDebugCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            m_CanvasRoot = canvasObject.GetComponent<RectTransform>();
            m_CanvasRoot.SetParent(transform, false);

            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;

            CanvasScaler canvasScaler = canvasObject.GetComponent<CanvasScaler>();
            canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasScaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            canvasScaler.matchWidthOrHeight = 1f;
        }

        /// <summary>创建左上角 GM 按钮与文字。</summary>
        void CreateButton()
        {
            GameObject buttonObject = new GameObject("GMButton", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Image), typeof(Button));
            RectTransform buttonTransform = buttonObject.GetComponent<RectTransform>();
            buttonTransform.SetParent(m_CanvasRoot, false);
            buttonTransform.anchorMin = new Vector2(0f, 1f);
            buttonTransform.anchorMax = new Vector2(0f, 1f);
            buttonTransform.pivot = new Vector2(0f, 1f);
            buttonTransform.anchoredPosition = new Vector2(BUTTON_MARGIN, -BUTTON_MARGIN);
            buttonTransform.sizeDelta = new Vector2(BUTTON_WIDTH, BUTTON_HEIGHT);

            Image buttonImage = buttonObject.GetComponent<Image>();
            buttonImage.color = s_ButtonColor;

            m_Button = buttonObject.GetComponent<Button>();
            m_Button.targetGraphic = buttonImage;
            m_Button.onClick.AddListener(OnClickButton);

            CreateLabel(buttonTransform);
        }

        /// <summary>创建按钮文字，文字不参与点击判定。</summary>
        /// <param name="parent">按钮根节点。</param>
        void CreateLabel(RectTransform parent)
        {
            GameObject labelObject = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Text));
            RectTransform labelTransform = labelObject.GetComponent<RectTransform>();
            labelTransform.SetParent(parent, false);
            labelTransform.anchorMin = Vector2.zero;
            labelTransform.anchorMax = Vector2.one;
            labelTransform.offsetMin = Vector2.zero;
            labelTransform.offsetMax = Vector2.zero;

            Text label = labelObject.GetComponent<Text>();
            label.text = "GM";
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 28;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            label.raycastTarget = false;
        }

        /// <summary>点击按钮时打开 GM 面板。</summary>
        void OnClickButton()
        {
            GMModule module = GMModule.S;
            bool isModuleNull = module == null;
            if (isModuleNull)
            {
                STLogger.LogWarning("[GM] 常驻入口点击失败：GMModule 尚未创建。");
                return;
            }

            STLogger.LogInfoF("[GM] 常驻入口点击，面板状态 {0}", module.isPanelOpen);
            module.OpenGMBox();
        }
    }
}
