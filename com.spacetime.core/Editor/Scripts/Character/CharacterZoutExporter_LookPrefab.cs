using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ST.Core
{
    /// <summary>
    /// 角色 zout 导出器（partial）：把造型 prefab 的 SkinnedMeshRenderer.sharedMesh
    /// 从美术 FBX 子资产切换到同部件名的 zout .mesh 资产。
    /// </summary>
    public static partial class CharacterZoutExporter
    {
        /// <summary>重新绑定指定角色造型 prefab 目录下全部 prefab 的网格引用。</summary>
        /// <param name="characterName">角色目录名。</param>
        static void RelinkLookPrefabs(string characterName)
        {
            string lookDir = CharacterZoutDefine.CHARACTER_ROOT + "/" + characterName
                + "/" + CharacterZoutDefine.LOOK_PREFAB_DIR_NAME;
            bool isDirExists = AssetDatabase.IsValidFolder(lookDir);
            if (!isDirExists)
            {
                Debug.LogWarning(CharacterZoutDefine.LOG_LOOK_DIR_MISSING + lookDir);
                return;
            }

            List<string> prefabPaths = CollectPrefabFiles(lookDir);
            int relinkedRendererCount = 0;
            for (int i = 0; i < prefabPaths.Count; ++i)
            {
                string prefabPath = prefabPaths[i];
                int relinkedCount = RelinkLookPrefab(prefabPath);
                relinkedRendererCount += relinkedCount;
            }

            int prefabCount = prefabPaths.Count;
            string message = string.Format(
                CharacterZoutDefine.LOG_LOOK_RELINK_SUMMARY,
                characterName,
                prefabCount,
                relinkedRendererCount);
            Debug.Log(message);
        }

        /// <summary>重新绑定单个造型 prefab 内的全部 SkinnedMeshRenderer 网格引用。</summary>
        /// <param name="prefabPath">造型 prefab 的资源路径。</param>
        /// <returns>本次发生替换的渲染器数量。</returns>
        static int RelinkLookPrefab(string prefabPath)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            bool isRootNull = root == null;
            if (isRootNull)
            {
                throw new Exception(CharacterZoutDefine.ERR_LOOK_PREFAB_MISSING + prefabPath);
            }

            List<SkinnedMeshRenderer> renderers = new List<SkinnedMeshRenderer>();
            root.GetComponentsInChildren(true, renderers);
            int relinkedCount = 0;
            for (int i = 0; i < renderers.Count; ++i)
            {
                SkinnedMeshRenderer renderer = renderers[i];
                bool isChanged = RelinkRendererMesh(renderer);
                if (isChanged)
                {
                    relinkedCount++;
                }
            }

            ClearAnimatorAssetReferences(root);
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);

            return relinkedCount;
        }

        /// <summary>清空造型 prefab 上 Animator 的控制器与 Avatar 引用，避免继续依赖源 FBX 子资产。</summary>
        /// <param name="root">造型 prefab 的根节点。</param>
        static void ClearAnimatorAssetReferences(GameObject root)
        {
            List<Animator> animators = new List<Animator>();
            root.GetComponentsInChildren(true, animators);
            for (int i = 0; i < animators.Count; ++i)
            {
                Animator animator = animators[i];
                animator.runtimeAnimatorController = null;
                animator.avatar = null;
            }
        }

        /// <summary>
        /// 把单个渲染器的网格换成 zout 网格：按当前网格所在 FBX 的目录识别角色模块
        /// （c001 或头饰配件 f401 / f419 / f420），再按渲染器节点名找到对应的 .mesh。
        /// </summary>
        /// <param name="renderer">造型 prefab 里的蒙皮渲染器。</param>
        /// <returns>发生替换时返回 true；已经是 zout 网格或没有网格时返回 false。</returns>
        static bool RelinkRendererMesh(SkinnedMeshRenderer renderer)
        {
            Mesh currentMesh = renderer.sharedMesh;
            bool isMeshNull = currentMesh == null;
            if (isMeshNull)
            {
                return false;
            }

            string currentPath = AssetDatabase.GetAssetPath(currentMesh);
            bool isAlreadyZout = currentPath.StartsWith(CharacterZoutDefine.ZOUT_ROOT, StringComparison.Ordinal);
            if (isAlreadyZout)
            {
                return false;
            }

            string moduleName = GetCharacterModuleFromAssetPath(currentPath);
            bool isModuleResolved = !string.IsNullOrEmpty(moduleName);
            if (!isModuleResolved)
            {
                throw new Exception(CharacterZoutDefine.ERR_MODULE_UNRESOLVED + currentPath);
            }

            string meshName = renderer.gameObject.name;
            string zoutMeshPath = CharacterZoutDefine.ZOUT_ROOT + "/" + moduleName + "/" + moduleName
                + CharacterZoutDefine.ZOUT_MESH_DIR_SUFFIX + "/" + meshName + CharacterZoutDefine.EXT_MESH;
            Mesh zoutMesh = AssetDatabase.LoadAssetAtPath<Mesh>(zoutMeshPath);
            bool isZoutMeshNull = zoutMesh == null;
            if (isZoutMeshNull)
            {
                throw new Exception(CharacterZoutDefine.ERR_MESH_NOT_FOUND + zoutMeshPath);
            }

            renderer.sharedMesh = zoutMesh;
            return true;
        }

        /// <summary>从 Assets/character/&lt;模块&gt;/... 之类的资源路径中取出角色模块目录名。</summary>
        /// <param name="assetPath">资源路径。</param>
        /// <returns>模块目录名；路径不在角色根目录或缺少模块段时返回空串。</returns>
        static string GetCharacterModuleFromAssetPath(string assetPath)
        {
            string rootPrefix = CharacterZoutDefine.CHARACTER_ROOT + "/";
            bool isUnderRoot = assetPath.StartsWith(rootPrefix, StringComparison.Ordinal);
            if (!isUnderRoot)
            {
                return string.Empty;
            }

            string relativePath = assetPath.Substring(rootPrefix.Length);
            int slashIndex = relativePath.IndexOf("/", StringComparison.Ordinal);
            bool hasSlash = slashIndex > 0;
            if (!hasSlash)
            {
                return string.Empty;
            }

            string moduleName = relativePath.Substring(0, slashIndex);
            return moduleName;
        }
    }
}
