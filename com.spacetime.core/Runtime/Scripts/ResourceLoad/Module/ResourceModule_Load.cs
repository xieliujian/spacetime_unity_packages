using System;

namespace ST.Core
{
    /// <summary>资源模块加载流程部分，负责选择加载器并执行装饰器链。</summary>
    public partial class ResourceModule
    {
        /// <summary>同步加载路径下全部子资源。</summary>
        /// <param name="path">目录或逻辑路径前缀。</param>
        /// <param name="filename">不含扩展名的资源名。</param>
        /// <param name="suffix">扩展名或后缀。</param>
        /// <returns>加载到的全部子资源，失败时可能为 <c>null</c>。</returns>
        public object[] LoadAllResourceSync(string path, string filename, string suffix)
        {
            bool isReady = m_IsInitialized;
            if (!isReady)
            {
                return null;
            }

            #region LR Modify xlj 支持按完整 AssetBundle 路径加载资源
            string realPath = path + filename;
            // 【新】同时支持目录加文件名与完整 Bundle 路径两种形式。
            string bundlePath = ResolveAssetBundlePath(path, realPath);
            object[] assets = null;

#if UNITY_EDITOR
            if (!useAssetBundle)
            {
                assets = m_EditorResLoad.LoadAllSync(realPath, suffix);
            }
            else
            {
                // 【旧】assets = m_AssetBundleLoad.LoadAllSync(realPath);
                // 【新】
                assets = m_AssetBundleLoad.LoadAllSync(bundlePath);
            }
#else
            // 【旧】assets = m_AssetBundleLoad.LoadAllSync(realPath);
            // 【新】
            assets = m_AssetBundleLoad.LoadAllSync(bundlePath);
#endif

            return assets;
            #endregion
        }

        /// <summary>同步加载单个资源。</summary>
        /// <param name="path">目录或逻辑路径前缀。</param>
        /// <param name="filename">不含扩展名的资源名。</param>
        /// <param name="suffix">扩展名或后缀。</param>
        /// <param name="restype">逻辑类型，影响装饰器与类型映射。</param>
        /// <returns>加载结果，失败时可能为 <c>null</c>。</returns>
        public object LoadResourceSync(string path, string filename, string suffix,
            ResourceType restype = ResourceType.Default)
        {
            bool isReady = m_IsInitialized;
            if (!isReady)
            {
                return null;
            }

            #region LR Modify xlj 支持按完整 AssetBundle 路径加载资源
            string realPath = path + filename;
            // 【新】同时支持目录加文件名与完整 Bundle 路径两种形式。
            string bundlePath = ResolveAssetBundlePath(path, realPath);
            Type type = Type2Native(restype);
            Type originType = type;
            BeforeLoad(ref realPath, ref type);

            object obj = null;

#if UNITY_EDITOR
            if (!useAssetBundle)
            {
                obj = m_EditorResLoad.LoadSync(realPath, suffix, type);
            }
            else
            {
                // 【旧】obj = m_AssetBundleLoad.LoadSync(realPath, filename, type);
                // 【新】
                obj = m_AssetBundleLoad.LoadSync(bundlePath, filename, type);
            }
#else
            // 【旧】obj = m_AssetBundleLoad.LoadSync(realPath, filename, type);
            // 【新】
            obj = m_AssetBundleLoad.LoadSync(bundlePath, filename, type);
#endif

            object decoratedObj = AfterLoad(realPath, originType, obj);
            return decoratedObj;
            #endregion
        }

        /// <summary>异步加载单个资源。</summary>
        /// <param name="path">目录或逻辑路径前缀。</param>
        /// <param name="filename">不含扩展名的资源名。</param>
        /// <param name="suffix">扩展名或后缀。</param>
        /// <param name="callback">完成回调，参数可能经装饰器处理。</param>
        /// <param name="restype">逻辑类型，影响装饰器与类型映射。</param>
        public void LoadResourceAsync(string path, string filename, string suffix,
            ResourceLoadComplete callback, ResourceType restype = ResourceType.Default)
        {
            bool isReady = m_IsInitialized;
            if (!isReady)
            {
                return;
            }

            #region LR Modify xlj 支持按完整 AssetBundle 路径加载资源
            string realPath = path + filename;
            // 【新】同时支持目录加文件名与完整 Bundle 路径两种形式。
            string bundlePath = ResolveAssetBundlePath(path, realPath);
            Type type = Type2Native(restype);
            Type originType = type;
            BeforeLoad(ref realPath, ref type);

#if UNITY_EDITOR
            if (!useAssetBundle)
            {
                m_EditorResLoad.LoadAsync(realPath, suffix, type, (obj) =>
                {
                    ResourceAsyncCallback(realPath, originType, obj, callback);
                });
            }
            else
            {
                // 【旧】m_AssetBundleLoad.LoadAsync(realPath, filename, type, (obj) =>
                // 【新】
                m_AssetBundleLoad.LoadAsync(bundlePath, filename, type, (obj) =>
                {
                    ResourceAsyncCallback(realPath, originType, obj, callback);
                });
            }
#else
            // 【旧】m_AssetBundleLoad.LoadAsync(realPath, filename, type, (obj) =>
            // 【新】
            m_AssetBundleLoad.LoadAsync(bundlePath, filename, type, (obj) =>
            {
                ResourceAsyncCallback(realPath, originType, obj, callback);
            });
#endif
            #endregion
        }

        /// <summary>异步加载场景。</summary>
        /// <param name="path">目录或逻辑路径前缀。</param>
        /// <param name="filename">不含扩展名的场景名。</param>
        /// <param name="suffix">场景扩展名。</param>
        /// <param name="progress">可选的进度回调。</param>
        /// <param name="complete">完成回调，参数常为场景相关对象。</param>
        public void LoadSceneAsync(string path, string filename, string suffix,
            ResourceLoadProgress progress = null, ResourceLoadComplete complete = null)
        {
            bool isReady = m_IsInitialized;
            if (!isReady)
            {
                return;
            }

            string realPath = path + filename;

#if UNITY_EDITOR
            if (!useAssetBundle)
            {
                m_EditorResLoad.LoadSceneAsync(realPath, suffix, progress, complete);
            }
            else
            {
                m_AssetBundleLoad.LoadSceneAsync(realPath, filename, suffix, progress, complete);
            }
#else
            m_AssetBundleLoad.LoadSceneAsync(realPath, filename, suffix, progress, complete);
#endif
        }

        /// <summary>异步完成后按装饰器链处理结果再回调业务。</summary>
        void ResourceAsyncCallback(string assetName, Type type, object obj, ResourceLoadComplete callback)
        {
            object decoratedObj = AfterLoad(assetName, type, obj);
            bool hasCallback = callback != null;
            if (hasCallback)
            {
                callback(decoratedObj);
            }
        }

        /// <summary>逆序调用装饰器的 <see cref="IAssetDecorator.BeforeLoad"/>。</summary>
        void BeforeLoad(ref string assetName, ref Type type)
        {
            for (int i = m_Decorators.Count - 1; i >= 0; --i)
            {
                m_Decorators[i].BeforeLoad(ref assetName, ref type);
            }
        }

        /// <summary>正序调用装饰器的 <see cref="IAssetDecorator.AfterLoad"/> 并返回最终对象。</summary>
        object AfterLoad(string assetName, Type type, object asset)
        {
            for (int i = 0; i < m_Decorators.Count; ++i)
            {
                m_Decorators[i].AfterLoad(assetName, type, ref asset);
            }

            return asset;
        }

        /// <summary>将 <see cref="ResourceType"/> 映射为加载与装饰使用的 CLR 类型。</summary>
        static Type Type2Native(ResourceType type)
        {
            Type nativeType = typeof(object);
            switch (type)
            {
                case ResourceType.String:
                    nativeType = typeof(string);
                    break;
                case ResourceType.Bytes:
                    nativeType = typeof(byte[]);
                    break;
                case ResourceType.TextAsset:
                    nativeType = typeof(UnityEngine.TextAsset);
                    break;
                case ResourceType.Shader:
                    nativeType = typeof(UnityEngine.Shader);
                    break;
                case ResourceType.GameObject:
                    nativeType = typeof(UnityEngine.GameObject);
                    break;
            }

            return nativeType;
        }

        #region LR Modify xlj 支持按完整 AssetBundle 路径加载资源
        /// <summary>解析 AssetBundle 查询键，路径已指向 Bundle 文件时不再拼接资源名。</summary>
        /// <param name="path">调用方传入的目录前缀或完整 Bundle 路径。</param>
        /// <param name="realPath">传统逻辑下由目录前缀与资源名拼接出的路径。</param>
        /// <returns>用于查询 AssetBundle 字典的路径键。</returns>
        static string ResolveAssetBundlePath(string path, string realPath)
        {
            string bundlePath = realPath;
            bool hasPath = !string.IsNullOrEmpty(path);
            bool isBundlePath = hasPath
                && path.EndsWith(".assetbundle", StringComparison.OrdinalIgnoreCase);
            if (isBundlePath)
            {
                bundlePath = path;
            }

            return bundlePath;
        }
        #endregion
    }
}
