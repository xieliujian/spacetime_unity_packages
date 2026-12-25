using System.IO;
using ST.Core.Launch;
using ST.Core.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using ST.Core.Logging;

namespace ST.Core
{
    /// <summary>
    /// 闪屏预制体生成工具，用于在工程里重建 Resources 下的 SplashPanel 预制体。
    /// <para>
    /// 预制体结构固定为 Canvas 根节点加背景、前景两张 RawImage，
    /// 贴图文件名与停留时长写进序列化字段，由运行时的 SplashPanel 读取。
    /// </para>
    /// </summary>
    public static class SplashPanelPrefabBuilder
    {
        /// <summary>预制体输出路径，相对工程根目录。</summary>
        const string PREFAB_PATH = "Assets/Resources/Internal/Splash/SplashPanel.prefab";

        /// <summary>闪屏源图目录，相对工程根目录。</summary>
        const string SPLASH_SOURCE_DIR = "Assets/UI/Internal/Splash";

        /// <summary>每张贴图的停留时长，索引与贴图一一对应。</summary>
        static readonly float[] s_LogoTimes = new float[] { 3.5f, 2.5f };

        /// <summary>菜单入口，重建预制体会覆盖已有文件。</summary>
        [MenuItem("ST/工具/重建闪屏预制体")]
        static void BuildFromMenu()
        {
            Create();
        }

        /// <summary>生成闪屏预制体，供菜单与批处理模式调用。</summary>
        public static void Create()
        {
            EnsureDirectory();

            GameObject tempRoot = new GameObject("SplashPanelTempRoot");
            Canvas tempCanvas = tempRoot.AddComponent<Canvas>();
            tempCanvas.renderMode = RenderMode.ScreenSpaceOverlay;

            GameObject root = new GameObject("SplashPanel");
            root.transform.SetParent(tempRoot.transform, false);
            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = SplashDefine.k_SortingOrder;

            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.localScale = Vector3.one;
            rootRect.anchorMin = new Vector2(0.5f, 0.5f);
            rootRect.anchorMax = new Vector2(0.5f, 0.5f);
            rootRect.pivot = new Vector2(0.5f, 0.5f);
            rootRect.sizeDelta = new Vector2(1920f, 1080f);
            rootRect.anchoredPosition = Vector2.zero;

            int uiLayer = LayerMask.NameToLayer("UI");
            ApplyLayer(root, uiLayer);

            RawImage background = CreateStretchImage(root.transform, "Background", uiLayer);
            background.color = new Color(1f, 1f, 1f, 1f);
            UIBreakSafeArea backgroundSafeArea = background.gameObject.AddComponent<UIBreakSafeArea>();
            backgroundSafeArea.Refresh();

            RawImage logo = CreateCenteredImage(root.transform, "Logo", uiLayer);
            logo.color = new Color(1f, 1f, 1f, 0f);

            SplashPanel panel = root.AddComponent<SplashPanel>();
            SerializedObject serializedPanel = new SerializedObject(panel);
            serializedPanel.FindProperty("m_RawImageBg").objectReferenceValue = background;
            serializedPanel.FindProperty("m_RawImageLogo").objectReferenceValue = logo;
            WriteStringArray(serializedPanel.FindProperty("m_LogoPaths"), SplashDefine.s_TextureFiles);
            WriteTextureArray(serializedPanel.FindProperty("m_LogoAssets"), SplashDefine.s_TextureFiles);
            WriteFloatArray(serializedPanel.FindProperty("m_LogoTimes"), s_LogoTimes);
            serializedPanel.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH);
            Object.DestroyImmediate(tempRoot);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            STLogger.LogInfo("[Splash] 闪屏预制体已生成：" + PREFAB_PATH);
        }

        /// <summary>确保预制体所在目录存在。</summary>
        static void EnsureDirectory()
        {
            string directory = Path.GetDirectoryName(PREFAB_PATH);
            bool isDirectoryNull = string.IsNullOrEmpty(directory);
            if (isDirectoryNull)
            {
                return;
            }

            bool isDirectoryExists = Directory.Exists(directory);
            if (isDirectoryExists)
            {
                return;
            }

            Directory.CreateDirectory(directory);
            AssetDatabase.Refresh();
        }

        /// <summary>创建铺满父节点的 RawImage 子节点，用于背景。</summary>
        static RawImage CreateStretchImage(Transform parent, string name, int uiLayer)
        {
            RawImage image = CreateRawImage(parent, name, uiLayer);
            RectTransform rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return image;
        }

        /// <summary>创建居中显示的 RawImage 子节点，运行时按贴图实际尺寸铺开。</summary>
        static RawImage CreateCenteredImage(Transform parent, string name, int uiLayer)
        {
            RawImage image = CreateRawImage(parent, name, uiLayer);
            RectTransform rect = image.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(1130f, 150f);
            return image;
        }

        /// <summary>创建挂好 RectTransform 与 RawImage 的基础节点。</summary>
        static RawImage CreateRawImage(Transform parent, string name, int uiLayer)
        {
            GameObject imageObject = new GameObject(name);
            ApplyLayer(imageObject, uiLayer);

            RectTransform rect = imageObject.AddComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.localScale = Vector3.one;

            RawImage image = imageObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            return image;
        }

        /// <summary>把 GameObject 设到 UI 层，找不到该层时保持原值。</summary>
        static void ApplyLayer(GameObject target, int uiLayer)
        {
            bool hasUiLayer = uiLayer >= 0;
            if (hasUiLayer)
            {
                target.layer = uiLayer;
            }
        }

        /// <summary>把字符串数组写进序列化属性。</summary>
        static void WriteStringArray(SerializedProperty property, string[] values)
        {
            bool isPropertyNull = property == null;
            if (isPropertyNull)
            {
                return;
            }

            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; ++i)
            {
                property.GetArrayElementAtIndex(i).stringValue = values[i];
            }
        }

        /// <summary>把浮点数组写进序列化属性。</summary>
        static void WriteFloatArray(SerializedProperty property, float[] values)
        {
            bool isPropertyNull = property == null;
            if (isPropertyNull)
            {
                return;
            }

            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; ++i)
            {
                property.GetArrayElementAtIndex(i).floatValue = values[i];
            }
        }

        /// <summary>把源图目录中的贴图引用写入序列化属性，供 WebGL 从 Resources 直接加载。</summary>
        static void WriteTextureArray(SerializedProperty property, string[] fileNames)
        {
            bool isPropertyNull = property == null;
            if (isPropertyNull)
            {
                return;
            }

            property.arraySize = fileNames.Length;
            for (int i = 0; i < fileNames.Length; ++i)
            {
                string assetPath = SPLASH_SOURCE_DIR + "/" + fileNames[i];
                Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
                bool isTextureNull = texture == null;
                if (isTextureNull)
                {
                    STLogger.LogWarningF("[Splash] 闪屏源图缺失：{0}", assetPath);
                }

                property.GetArrayElementAtIndex(i).objectReferenceValue = texture;
            }
        }
    }
}
