using System.Collections.Generic;

namespace ST.Core
{
    /// <summary>资源模块成员定义部分，集中存放全局实例、配置与加载器依赖。</summary>
    public partial class ResourceModule
    {
        /// <summary>当前实例的全局引用，由构造函数赋值。</summary>
        static ResourceModule s_Instance;

        /// <summary>已注册的资产装饰器列表，相同实例只保留一份。</summary>
        readonly List<IAssetDecorator> m_Decorators =
            new List<IAssetDecorator>(ResourceDefine.DECORATOR_LIST_CAPACITY);

        /// <summary>核心自带的 Lua 资源装饰器，重初始化时复用同一实例避免重复转换。</summary>
        readonly LuaAssetDecorator m_LuaAssetDecorator = new LuaAssetDecorator();

        /// <summary>业务侧实现的资源配置。</summary>
        IResourceConfig m_Config;

        /// <summary>基于 <see cref="m_Config"/> 构造的路径帮助类。</summary>
        FilePathHelper m_FilePathHelper;

        /// <summary>编辑器模式下的 AssetDatabase 加载器。</summary>
        EditorResourceLoad m_EditorResLoad;

        /// <summary>AssetBundle 模式加载器。</summary>
        AssetBundleLoad m_AssetBundleLoad;

        /// <summary>最近一次资源模块初始化是否失败。</summary>
        bool m_HasInitError;

        /// <summary>最近一次资源模块初始化失败说明；成功时为空字符串。</summary>
        string m_InitError = string.Empty;

        /// <summary>资源加载器是否已经完成一次实际初始化。</summary>
        bool m_IsInitialized;

        /// <summary>是否正在等待外部资源基线就绪后再执行首次初始化。</summary>
        bool m_IsAwaitingExternalResourceBootstrap;

        /// <summary>下一次 <see cref="DoInit"/> 是否跳过实际初始化，等待外部资源就绪。</summary>
        bool m_DeferInitializationOnNextInit;

        /// <summary>最近一次资源模块初始化是否失败。</summary>
        public bool hasInitError
        {
            get { return m_HasInitError; }
        }

        /// <summary>最近一次资源模块初始化失败说明。</summary>
        public string initError
        {
            get { return m_InitError; }
        }

        /// <summary>资源加载器是否已经完成一次实际初始化。</summary>
        public bool isInitialized
        {
            get { return m_IsInitialized; }
        }

        /// <summary>是否正在等待 Update 下载外部资源基线后再初始化资源加载器。</summary>
        public bool isAwaitingExternalResourceBootstrap
        {
            get { return m_IsAwaitingExternalResourceBootstrap; }
        }

        /// <summary>
        /// 为 <c>true</c> 时编辑器也使用 AssetBundle 路径加载，用于本地验证包体。
        /// 定义 <c>UI_ASSETBUNDLE</c> 宏后默认开启，未定义时走 AssetDatabase 本地加载。
        /// </summary>
#if UI_ASSETBUNDLE
        public static bool useAssetBundle = true;
#else
        public static bool useAssetBundle = false;
#endif
    }
}
