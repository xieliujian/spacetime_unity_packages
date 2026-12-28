using System;
using System.Collections.Generic;
using ST.Core.Logging;
using UnityEngine;

namespace ST.Core
{
    /// <summary>角色组装器的资源加载部分：按模块路径读取 zout 资产，并区分编辑器 AssetDatabase 与 Bundle 两种模式。</summary>
    public sealed partial class CharacterAssembler
    {
        /// <summary>加载角色组合 prefab 资源（characterbase 或 smrroot）。</summary>
        /// <param name="moduleName">角色模块名，例如 c001。</param>
        /// <param name="assetName">prefab 资源名。</param>
        /// <returns>加载到的 prefab；缺失时返回 null。</returns>
        GameObject LoadPrefabAsset(string moduleName, string assetName)
        {
            object asset = LoadAsset(
                CharacterAssetDefine.BUNDLE_PREFAB_FORMAT,
                CharacterAssetDefine.EDITOR_PREFAB_FOLDER_FORMAT,
                moduleName,
                assetName,
                CharacterAssetDefine.SUFFIX_PREFAB,
                ResourceType.GameObject);
            GameObject prefab = asset as GameObject;
            return prefab;
        }

        /// <summary>加载部件骨架 prefab 资源（bodyp00003、hair10011、exp 等）。</summary>
        /// <param name="moduleName">角色模块名。</param>
        /// <param name="assetName">骨架 prefab 资源名。</param>
        /// <param name="logFailure">资源缺失时是否输出警告日志，候选骨架探测时传 false。</param>
        /// <returns>加载到的骨架 prefab；缺失时返回 null。</returns>
        GameObject LoadBonePrefabAsset(string moduleName, string assetName, bool logFailure = true)
        {
            object asset = LoadAsset(
                CharacterAssetDefine.BUNDLE_BONE_FORMAT,
                CharacterAssetDefine.EDITOR_BONE_FOLDER_FORMAT,
                moduleName,
                assetName,
                CharacterAssetDefine.SUFFIX_PREFAB,
                ResourceType.GameObject,
                logFailure);
            GameObject prefab = asset as GameObject;
            return prefab;
        }

        /// <summary>加载部件骨骼名清单资产 bonenames.asset。</summary>
        /// <param name="moduleName">角色模块名。</param>
        /// <returns>骨骼名清单；缺失时返回 null。</returns>
        PartBoneNamesHolder LoadBoneNamesAsset(string moduleName)
        {
            PartBoneNamesHolder holder = null;
#if UNITY_EDITOR
            bool useEditorAssetDatabase = !ResourceModule.useAssetBundle;
            if (useEditorAssetDatabase)
            {
                object editorAsset = LoadAsset(
                    CharacterAssetDefine.BUNDLE_PREFAB_FORMAT,
                    CharacterAssetDefine.EDITOR_PREFAB_FOLDER_FORMAT,
                    moduleName,
                    CharacterAssetDefine.ASSET_BONE_NAMES,
                    CharacterAssetDefine.SUFFIX_ASSET,
                    ResourceType.Default);
                holder = editorAsset as PartBoneNamesHolder;
                return holder;
            }
#endif
            // Bundle 内 ScriptableObject 可能没有对象名，此时按资产名取不到，退回按类型名键查找。
            string bundleName = string.Format(CharacterAssetDefine.BUNDLE_PREFAB_FORMAT, moduleName);
            Dictionary<string, object> bundleAssets = GetOrLoadBundleAssets(bundleName);
            object asset;
            bool hasNamedAsset = bundleAssets.TryGetValue(CharacterAssetDefine.ASSET_BONE_NAMES, out asset);
            bool hasTypeAsset = false;
            if (!hasNamedAsset)
            {
                hasTypeAsset = bundleAssets.TryGetValue(CharacterAssetDefine.TYPE_KEY_BONE_NAMES, out asset);
            }

            bool hasBundleAsset = hasNamedAsset || hasTypeAsset;
            if (hasBundleAsset)
            {
                holder = asset as PartBoneNamesHolder;
            }

            bool isHolderNull = holder == null;
            if (isHolderNull)
            {
                LogAssetLoadFailed(
                    bundleName, CharacterAssetDefine.ASSET_BONE_NAMES, CharacterAssetDefine.SUFFIX_ASSET);
            }

            return holder;
        }

        /// <summary>加载 zout 网格资产。</summary>
        /// <param name="moduleName">角色模块名。</param>
        /// <param name="meshName">网格资源名，例如 bodyp00003。</param>
        /// <returns>加载到的网格；缺失时返回 null。</returns>
        Mesh LoadMeshAsset(string moduleName, string meshName)
        {
            object asset = LoadAsset(
                CharacterAssetDefine.BUNDLE_MESH_FORMAT,
                CharacterAssetDefine.EDITOR_MESH_FOLDER_FORMAT,
                moduleName,
                meshName,
                CharacterAssetDefine.SUFFIX_MESH,
                ResourceType.Default);
            Mesh mesh = asset as Mesh;
            return mesh;
        }

        /// <summary>加载角色材质资产。</summary>
        /// <param name="moduleName">角色模块名。</param>
        /// <param name="materialName">材质资源名，例如 c001_bodyp00003_t1。</param>
        /// <returns>加载到的材质；缺失时返回 null。</returns>
        Material LoadMaterialAsset(string moduleName, string materialName)
        {
            object asset = LoadAsset(
                CharacterAssetDefine.BUNDLE_MATERIAL_FORMAT,
                CharacterAssetDefine.EDITOR_MATERIAL_FOLDER_FORMAT,
                moduleName,
                materialName,
                CharacterAssetDefine.SUFFIX_MATERIAL,
                ResourceType.Default);
            Material material = asset as Material;
            return material;
        }

        /// <summary>加载角色通用动作控制器 com_controller。</summary>
        /// <param name="moduleName">角色模块名。</param>
        /// <returns>加载到的动画控制器；缺失时返回 null。</returns>
        RuntimeAnimatorController LoadControllerAsset(string moduleName)
        {
            object asset = LoadAsset(
                CharacterAssetDefine.BUNDLE_ANIMATION_FORMAT,
                CharacterAssetDefine.EDITOR_ANIMATION_FOLDER_FORMAT,
                moduleName,
                CharacterAssetDefine.CONTROLLER_COMMON,
                CharacterAssetDefine.SUFFIX_CONTROLLER,
                ResourceType.Default);
            RuntimeAnimatorController controller = asset as RuntimeAnimatorController;
            return controller;
        }

        /// <summary>
        /// 按资源种类加载单个角色资产：编辑器 AssetDatabase 模式按资产路径直读；
        /// Bundle 模式首次读取整个 Bundle 并建立「资产名到对象」索引后按名取用。
        /// </summary>
        /// <param name="bundleFormat">运行时 Bundle 路径格式。</param>
        /// <param name="editorFolderFormat">编辑器资源目录格式。</param>
        /// <param name="moduleName">角色模块名。</param>
        /// <param name="assetName">资产名（不含后缀）。</param>
        /// <param name="suffix">资源后缀。</param>
        /// <param name="resourceType">资源模块的逻辑资源类型。</param>
        /// <param name="logFailure">资源缺失时是否输出警告日志。</param>
        /// <returns>加载到的资产；失败时返回 null。</returns>
        object LoadAsset(
            string bundleFormat,
            string editorFolderFormat,
            string moduleName,
            string assetName,
            string suffix,
            ResourceType resourceType,
            bool logFailure = true)
        {
            bool isNameInvalid = string.IsNullOrEmpty(moduleName) || string.IsNullOrEmpty(assetName);
            if (isNameInvalid)
            {
                return null;
            }

            string editorFolder = string.Format(editorFolderFormat, moduleName);
            string cacheKey = string.Format(
                CharacterAssetDefine.ASSET_CACHE_KEY_FORMAT, editorFolder, assetName, suffix);
            object cachedAsset;
            bool hasCachedAsset = m_AssetCache.TryGetValue(cacheKey, out cachedAsset);
            if (hasCachedAsset)
            {
                return cachedAsset;
            }

#if UNITY_EDITOR
            bool useEditorAssetDatabase = !ResourceModule.useAssetBundle;
            if (useEditorAssetDatabase)
            {
                object editorAsset = m_ResourceModule.LoadResourceSync(
                    editorFolder, assetName, suffix, resourceType);
                bool hasEditorAsset = editorAsset != null;
                if (hasEditorAsset)
                {
                    m_AssetCache[cacheKey] = editorAsset;
                }
                else
                {
                    bool shouldLogEditorMiss = logFailure;
                    if (shouldLogEditorMiss)
                    {
                        LogAssetLoadFailed(editorFolder, assetName, suffix);
                    }
                }

                return editorAsset;
            }
#endif

            string bundleName = string.Format(bundleFormat, moduleName);
            Dictionary<string, object> bundleAssets = GetOrLoadBundleAssets(bundleName);
            object bundleAsset;
            bool hasBundleAsset = bundleAssets.TryGetValue(assetName, out bundleAsset);
            if (hasBundleAsset)
            {
                m_AssetCache[cacheKey] = bundleAsset;
            }
            else
            {
                bundleAsset = null;
                bool shouldLogBundleMiss = logFailure;
                if (shouldLogBundleMiss)
                {
                    LogAssetLoadFailed(bundleName, assetName, suffix);
                }
            }

            return bundleAsset;
        }

        /// <summary>获取指定 Bundle 的资产索引；首次访问时加载 Bundle 内全部资产。</summary>
        /// <param name="bundleName">运行时 Bundle 名，例如 character/c001/mesh。</param>
        /// <returns>资产名到资产对象的索引字典，加载失败时返回空字典。</returns>
        Dictionary<string, object> GetOrLoadBundleAssets(string bundleName)
        {
            Dictionary<string, object> bundleAssets;
            bool hasCache = m_BundleAssetCache.TryGetValue(bundleName, out bundleAssets);
            if (hasCache)
            {
                return bundleAssets;
            }

            bundleAssets = new Dictionary<string, object>(64, StringComparer.Ordinal);
            m_BundleAssetCache[bundleName] = bundleAssets;
            object[] assets = m_ResourceModule.LoadAllResourceSync(bundleName, string.Empty, string.Empty);
            bool isAssetsNull = assets == null;
            if (isAssetsNull)
            {
                STLogger.LogErrorF(CharacterAssetDefine.LOG_BUNDLE_LOAD_FAILED, bundleName);
                return bundleAssets;
            }

            for (int i = 0; i < assets.Length; ++i)
            {
                UnityEngine.Object asset = assets[i] as UnityEngine.Object;
                bool isAssetNull = asset == null;
                if (isAssetNull)
                {
                    continue;
                }

                string assetName = asset.name;
                bool isNameEmpty = string.IsNullOrEmpty(assetName);
                if (isNameEmpty)
                {
                    // 无对象名的资产（例如 ScriptableObject）使用类型名作为索引键，供特定加载入口按类型查找。
                    assetName = asset.GetType().Name;
                }

                // 同名资产保留最先出现的对象，避免子资源覆盖 Bundle 主资产。
                bool hasSameName = bundleAssets.ContainsKey(assetName);
                if (!hasSameName)
                {
                    bundleAssets.Add(assetName, asset);
                }
            }

            return bundleAssets;
        }

        /// <summary>输出单个角色资产加载失败的路径日志。</summary>
        /// <param name="folderOrBundle">资源目录或 Bundle 名。</param>
        /// <param name="assetName">资产名。</param>
        /// <param name="suffix">资源后缀。</param>
        static void LogAssetLoadFailed(string folderOrBundle, string assetName, string suffix)
        {
            string assetPath = string.Format("{0}{1}{2}", folderOrBundle, assetName, suffix);
            STLogger.LogWarningF(CharacterAssetDefine.LOG_ASSET_LOAD_FAILED, assetPath);
        }
    }
}
