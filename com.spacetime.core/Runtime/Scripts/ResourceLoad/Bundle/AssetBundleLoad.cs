using System;
using System.Collections.Generic;
using System.IO;
using ST.Core.Logging;
using UnityEngine;

namespace ST.Core
{
    /// <summary>
    /// 运行时 AssetBundle 加载中枢：从 StreamingAssets 侧清单构建 <see cref="Bundle"/> 字典，
    /// 并提供按路径的同步/异步加载入口。
    /// </summary>
    public class AssetBundleLoad
    {
        /// <summary>按 Bundle 名称索引的全局字典（key 与数据库中名称一致）。</summary>
        Dictionary<string, Bundle> m_BundleDict =
            new Dictionary<string, Bundle>(ResourceDefine.BUNDLE_DICT_CAPACITY);
        /// <summary>AB 文本数据库管理器，替代 AssetBundleManifest。</summary>
        AssetBundleDBMgr m_DBMgr = new AssetBundleDBMgr();
        /// <summary>路径拼接工具，解析 StreamingAssets 根目录与 Bundle 完整路径。</summary>
        FilePathHelper m_FilePathHelper;
        /// <summary>资源配置，提供 <see cref="IResourceConfig.bundleSuffix"/> 等参数。</summary>
        IResourceConfig m_Config;

        /// <summary>最近一次依赖数据库初始化的失败说明；成功时为空字符串。</summary>
        string m_InitError = string.Empty;

        /// <summary>最近一次依赖数据库初始化的失败说明。</summary>
        public string initError
        {
            get { return m_InitError; }
        }

        /// <summary>创建加载中枢，注入路径与配置依赖。</summary>
        /// <param name="filePathHelper">清单与 Bundle 文件路径解析。</param>
        /// <param name="config">后缀名、应用名等配置。</param>
        public AssetBundleLoad(FilePathHelper filePathHelper, IResourceConfig config)
        {
            m_FilePathHelper = filePathHelper;
            m_Config = config;
        }

        /// <summary>扫描并加载主清单，填充所有 <see cref="Bundle"/>。</summary>
        /// <returns>依赖数据库成功解析且包含 Bundle 记录时返回 true。</returns>
        public bool DoInit()
        {
            m_InitError = string.Empty;
            bool initialized = InitAllBundle();
            return initialized;
        }

        /// <summary>按清单中的 Bundle 名称（含变体后缀路径）查找封装对象。</summary>
        public Bundle GetBundle(string name)
        {
            Bundle bundle = null;
            m_BundleDict.TryGetValue(name, out bundle);
            return bundle;
        }

        /// <summary>同步加载包内全部资产。</summary>
        /// <param name="respath">逻辑资源路径（不含 <see cref="IResourceConfig.bundleSuffix"/>，内部会拼接）。</param>
        public object[] LoadAllSync(string respath)
        {
            string fullPath = (respath + m_Config.bundleSuffix).ToLowerInvariant();
            Bundle bundle = GetBundle(fullPath);

            if (bundle == null)
            {
                return null;
            }

            return bundle.LoadAllSync();
        }

        /// <summary>同步按名称与类型加载包内单个资产。</summary>
        /// <param name="respath">逻辑路径（不含后缀）。</param>
        /// <param name="filename">包内资源名。</param>
        /// <param name="type">目标类型。</param>
        public object LoadSync(string respath, string filename, Type type)
        {
            string fullPath = (respath + m_Config.bundleSuffix).ToLowerInvariant();
            Bundle bundle = GetBundle(fullPath);

            if (bundle == null)
            {
                return null;
            }

            return bundle.LoadSync(filename, type);
        }

        /// <summary>异步加载指定包内资源。</summary>
        public void LoadAsync(string realpath, string filename, Type type, ResourceLoadComplete callback)
        {
            string fullPath = (realpath + m_Config.bundleSuffix).ToLowerInvariant();
            Bundle bundle = GetBundle(fullPath);

            if (bundle == null)
            {
                STLogger.LogErrorF("[AssetBundleLoad] 异步加载失败，Bundle 不存在：{0}，资源：{1}", fullPath, filename);
                return;
            }

            bundle.LoadAsync(filename, type, callback);
        }

        /// <summary>
        /// 异步加载场景（<paramref name="suffix"/> 参与路径拼接规则由上层 <see cref="ResourceModule"/> 决定）。
        /// </summary>
        public void LoadSceneAsync(string realpath, string filename, string suffix,
            ResourceLoadProgress progress = null, ResourceLoadComplete complete = null)
        {
            string fullPath = (realpath + m_Config.bundleSuffix).ToLowerInvariant();
            Bundle bundle = GetBundle(fullPath);

            if (bundle == null)
            {
                return;
            }

            bundle.LoadSceneAsync(filename, progress, complete);
        }

        /// <summary>卸载所有已加载的 AssetBundle 并清空字典，使其可重新 <see cref="DoInit"/>。</summary>
        /// <param name="unloadAllLoadedObjects">是否同时卸载从 Bundle 中实例化的所有对象。</param>
        public void DoClose(bool unloadAllLoadedObjects = false)
        {
            foreach (var kv in m_BundleDict)
            {
                kv.Value.Unload(unloadAllLoadedObjects);
            }

            m_BundleDict.Clear();
        }

        /// <summary>解析 AB 文本数据库，遍历所有 Bundle 名称并构建 <see cref="m_BundleDict"/>。</summary>
        bool InitAllBundle()
        {
            string appPrefix = m_FilePathHelper.GetResourceRelativePath(string.Empty);
            List<string> dbPaths = new List<string>(ResourceDefine.DATABASE_FILE_COUNT);
            AddDatabaseIfExists(dbPaths, appPrefix + m_Config.assetBundleDBFile);
            AddDatabaseIfExists(dbPaths, appPrefix + ResourceDefine.DB_SCENE);
            AddDatabaseIfExists(dbPaths, appPrefix + ResourceDefine.DB_UI);
            AddDatabaseIfExists(dbPaths, appPrefix + ResourceDefine.DB_OTHER);
            AddDatabaseIfExists(dbPaths, appPrefix + ResourceDefine.DB_CHARACTER);
            AddDatabaseIfExists(dbPaths, appPrefix + ResourceDefine.DB_PARTICLE);

            bool hasDatabase = dbPaths.Count > 0;
            if (!hasDatabase)
            {
                string missingFile = appPrefix + m_Config.assetBundleDBFile;
                m_InitError = "AssetBundle 数据库不存在或不可读：" + missingFile;
                STLogger.LogErrorF("AssetBundle 数据库不存在或不可读：{0}", missingFile);
                return false;
            }

            bool databaseInitialized = m_DBMgr.Init(dbPaths.ToArray());
            if (!databaseInitialized)
            {
                m_InitError = "AssetBundle 数据库解析失败";
                return false;
            }

            List<string> allBundleNames = m_DBMgr.GetAllAssetBundleNames();
            bool hasBundleNames = allBundleNames != null && allBundleNames.Count > 0;
            if (!hasBundleNames)
            {
                m_InitError = "AssetBundle 数据库不包含任何 Bundle 记录";
                STLogger.LogError(m_InitError);
                return false;
            }

            foreach (string bundleName in allBundleNames)
            {
                if (bundleName == null)
                {
                    continue;
                }

                Bundle bundle = new Bundle(bundleName, m_FilePathHelper);
                bundle.load = this;

                if (!m_BundleDict.ContainsKey(bundleName))
                {
                    m_BundleDict.Add(bundleName, bundle);
                }
            }

            // 所有 Bundle 创建完毕后，再初始化依赖关系
            foreach (string bundleName in allBundleNames)
            {
                if (bundleName == null)
                {
                    continue;
                }

                Bundle bundle = GetBundle(bundleName);
                if (bundle == null)
                {
                    continue;
                }

                string[] depends = m_DBMgr.GetAssetBundleDepends(bundleName);
                bundle.InitDependencies(depends);
            }

            return true;
        }

        /// <summary>数据库文件存在时经 FileMgr 解析为外存或包内完整路径并加入解析列表。</summary>
        /// <param name="dbPaths">数据库路径列表。</param>
        /// <param name="relativePath">候选数据库逻辑相对路径。</param>
        static void AddDatabaseIfExists(List<string> dbPaths, string relativePath)
        {
            bool isExists = FileMgr.IsFileExists(relativePath);
            if (!isExists)
            {
                return;
            }

            string fullPath = FileMgr.GetResPathInPersistentOrStream(relativePath);
            dbPaths.Add(fullPath);
        }
    }
}
