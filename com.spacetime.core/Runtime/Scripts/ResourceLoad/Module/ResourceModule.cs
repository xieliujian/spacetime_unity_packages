using ST.Core.Logging;

namespace ST.Core
{
    /// <summary>
    /// 资源模块：编辑器下可选 AssetDatabase 直读或走 AssetBundle，真机始终走 Bundle。
    /// 须在 <see cref="SetConfig"/> 之后再调用 <see cref="DoInit"/>。
    /// 成员定义见 ResourceModule_Define.cs，加载流程见 ResourceModule_Load.cs。
    /// </summary>
    public partial class ResourceModule : ILogicModule
    {
        /// <summary>构造时注册全局实例并清空装饰器列表。</summary>
        public ResourceModule()
        {
            s_Instance = this;
            m_Decorators.Clear();
        }

        /// <summary>全局资源加载器实例，与最后一次构造的实例对应。</summary>
        public static ResourceModule instance
        {
            get
            {
                return s_Instance;
            }
        }

        /// <summary>
        /// 注入资源配置并创建 <see cref="FilePathHelper"/>，须在 <see cref="DoInit"/> 前调用。
        /// </summary>
        /// <param name="config">非空的资源配置实现。</param>
        public void SetConfig(IResourceConfig config)
        {
            m_Config = config;
            m_FilePathHelper = new FilePathHelper(config);
        }

        /// <summary>注册资产装饰器，相同实例不重复添加。</summary>
        /// <param name="decorator">待注册的资产装饰器。</param>
        public void InstallDecorator(IAssetDecorator decorator)
        {
            bool isDecoratorInstalled = m_Decorators.Contains(decorator);
            if (isDecoratorInstalled)
            {
                return;
            }

            m_Decorators.Add(decorator);
        }

        /// <summary>
        /// 创建编辑器与 Bundle 加载器、初始化清单并安装 <see cref="LuaAssetDecorator"/>。
        /// <para>
        /// 编辑器模式下仅当 <see cref="useAssetBundle"/> 为 <c>true</c> 时才初始化 AssetBundle 加载器，
        /// 避免在未打包时因找不到 <c>assetbundledb.txt</c> 而产生错误日志。
        /// </para>
        /// </summary>
        public override void DoInit()
        {
            double initStartMs = UnityEngine.Time.realtimeSinceStartupAsDouble * 1000d;
            m_HasInitError = false;
            m_InitError = string.Empty;
            bool shouldDefer = m_DeferInitializationOnNextInit;
            if (shouldDefer)
            {
                m_DeferInitializationOnNextInit = false;
                m_IsInitialized = false;
                m_IsAwaitingExternalResourceBootstrap = true;
                STLogger.LogInfoF(
                    "[Resource] 包内无资源基线，等待外部资源下载完成后初始化 AssetBundle 加载器，Unity运行={0:F0}ms",
                    UnityEngine.Time.realtimeSinceStartupAsDouble * 1000d);
                return;
            }

            m_IsAwaitingExternalResourceBootstrap = false;
            m_EditorResLoad = new EditorResourceLoad(m_Config);
            m_AssetBundleLoad = new AssetBundleLoad(m_FilePathHelper, m_Config);

#if UNITY_EDITOR
            bool isBundleMode = useAssetBundle;
            string modeName = isBundleMode ? "AssetBundle" : "AssetDatabase";
            STLogger.LogInfoF("[Resource] 编辑器加载模式：{0}", modeName);
            if (isBundleMode)
            {
                InitializeAssetBundleLoad();
            }
#else
            InitializeAssetBundleLoad();
#endif

            InstallDecorator(m_LuaAssetDecorator);
            m_IsInitialized = true;
            double initElapsedMs = UnityEngine.Time.realtimeSinceStartupAsDouble * 1000d - initStartMs;
            STLogger.LogInfoF(
                "[Resource] 资源模块初始化完成 Initialized={0}，HasError={1}，Error={2}，耗时={3:F0}ms，Unity运行={4:F0}ms",
                m_IsInitialized,
                m_HasInitError,
                m_InitError,
                initElapsedMs,
                UnityEngine.Time.realtimeSinceStartupAsDouble * 1000d);
        }

        /// <summary>
        /// 标记下一次 <see cref="DoInit"/> 只登记等待外部资源，不读取包内 AssetBundle 数据库。
        /// 仅用于微信 Pkg 等包内没有资源基线的构建，必须在首次 <see cref="DoInit"/> 前调用。
        /// </summary>
        public void DeferInitializationUntilExternalResourceBootstrap()
        {
            bool hasInitialized = m_IsInitialized;
            if (hasInitialized)
            {
                STLogger.LogWarning("[Resource] 资源模块已初始化，忽略延迟初始化标记");
                return;
            }

            m_DeferInitializationOnNextInit = true;
        }

        /// <summary>卸载所有已加载的 AssetBundle，释放资源以支持重新 <see cref="DoInit"/>。</summary>
        public override void DoClose()
        {
            bool hasAssetBundleLoad = m_AssetBundleLoad != null;
            if (hasAssetBundleLoad)
            {
                m_AssetBundleLoad.DoClose(false);
            }

            m_AssetBundleLoad = null;
            m_EditorResLoad = null;
            m_IsInitialized = false;
            m_IsAwaitingExternalResourceBootstrap = false;
            m_DeferInitializationOnNextInit = false;
        }

        /// <summary>初始化 AssetBundle 依赖数据库并把失败信息保存到资源模块。</summary>
        void InitializeAssetBundleLoad()
        {
            bool initialized = m_AssetBundleLoad.DoInit();
            if (initialized)
            {
                return;
            }

            m_HasInitError = true;
            m_InitError = m_AssetBundleLoad.initError;
        }
    }
}
