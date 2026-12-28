using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ST.Core
{
    /// <summary>
    /// 角色工程 zout 导出器：把角色美术资源（分部件 FBX、动画 FBX）转换为程序资源
    /// （mesh、bone 骨架 prefab、anim clip、AnimatorController、characterbase/smrroot/bonetemplate/bonenames
    /// 与依赖 json），输出到 Assets/character/zout/&lt;角色&gt;/，并把造型 prefab 的网格引用切换到 zout 网格。
    /// 只提供批处理入口（-executeMethod ST.Core.CharacterZoutExporter.Export），不注册 Unity 顶部菜单。
    /// </summary>
    public static partial class CharacterZoutExporter
    {
        /// <summary>批处理入口：导出主角色与头饰配件的 zout 程序资源，再重新绑定造型 prefab 的网格引用。</summary>
        public static void Export()
        {
            try
            {
                ExportCharacter(CharacterZoutDefine.CHARACTER_C001);
                for (int i = 0; i < CharacterZoutDefine.ACCESSORY_CHARACTERS.Length; ++i)
                {
                    string accessoryName = CharacterZoutDefine.ACCESSORY_CHARACTERS[i];
                    ExportAccessory(accessoryName);
                }

                RelinkLookPrefabs(CharacterZoutDefine.CHARACTER_C001);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log(string.Format(CharacterZoutDefine.LOG_EXPORT_DONE, CharacterZoutDefine.CHARACTER_C001));
            }
            catch (Exception exception)
            {
                Debug.LogError(CharacterZoutDefine.LOG_EXPORT_FAILED + exception);
                bool isBatch = Application.isBatchMode;
                if (isBatch)
                {
                    EditorApplication.Exit(1);
                }
            }
        }

        /// <summary>导出指定主角色的全部 zout 程序资源：mesh、bone、anim、controller、组合 prefab 与依赖数据。</summary>
        /// <param name="characterName">角色目录名，例如 c001。</param>
        public static void ExportCharacter(string characterName)
        {
            string characterDir = CharacterZoutDefine.CHARACTER_ROOT + "/" + characterName;
            string fbxDir = characterDir + "/" + characterName + CharacterZoutDefine.FBX_DIR_SUFFIX;
            string animDir = characterDir + "/" + CharacterZoutDefine.ANIMATION_DIR_NAME
                + "/" + CharacterZoutDefine.ANIMATION_COM_DIR_NAME;
            string matDir = characterDir + "/" + CharacterZoutDefine.MAT_DIR_NAME;
            string zoutCharacterDir = CharacterZoutDefine.ZOUT_ROOT + "/" + characterName;
            string meshDir = zoutCharacterDir + "/" + characterName + CharacterZoutDefine.ZOUT_MESH_DIR_SUFFIX;
            string boneDir = zoutCharacterDir + "/" + characterName + CharacterZoutDefine.ZOUT_BONE_DIR_SUFFIX;
            string prefabDir = zoutCharacterDir + "/" + characterName + CharacterZoutDefine.ZOUT_PREFAB_DIR_SUFFIX;
            string animOutputDir = zoutCharacterDir + "/" + CharacterZoutDefine.ZOUT_ANIMATION_DIR_NAME;
            string dataDir = zoutCharacterDir + "/" + CharacterZoutDefine.ZOUT_DATA_DIR_NAME;

            bool isFbxDirExists = AssetDatabase.IsValidFolder(fbxDir);
            if (!isFbxDirExists)
            {
                throw new Exception(CharacterZoutDefine.ERR_FBX_DIR_MISSING + fbxDir);
            }

            EnsureFolder(meshDir);
            EnsureFolder(boneDir);
            EnsureFolder(prefabDir);
            EnsureFolder(animOutputDir);
            EnsureFolder(dataDir);

            List<string> partFbxPaths = CollectFbxFiles(fbxDir);
            List<string> partNames = new List<string>();
            List<string> meshSummary = new List<string>();
            List<string> materialSummary = new List<string>();
            HashSet<string> exportedMeshNames = new HashSet<string>();
            for (int i = 0; i < partFbxPaths.Count; ++i)
            {
                string fbxPath = partFbxPaths[i];
                string partName = Path.GetFileNameWithoutExtension(fbxPath);
                partNames.Add(partName);
                ExportPart(
                    partName,
                    fbxPath,
                    matDir,
                    meshDir,
                    boneDir,
                    exportedMeshNames,
                    meshSummary,
                    materialSummary);
            }

            List<string> animationNames = CollectAnimationClipNames(animDir);
            string dataPath = dataDir + "/" + characterName + CharacterZoutDefine.DEPEND_FILE_SUFFIX;
            WriteDependData(dataPath, characterName, partNames, meshSummary, materialSummary, animationNames);
            AssetDatabase.ImportAsset(dataPath);

            ExportCharacterPrefabs(partFbxPaths, boneDir, prefabDir, characterName);
            ExportAnimatorController(animDir, animOutputDir, animationNames);
            int removedAnimationAssetCount = RemoveGeneratedAnimationClipAssets(animOutputDir);
            bool hasRemovedAnimationAssets = removedAnimationAssetCount > 0;
            if (hasRemovedAnimationAssets)
            {
                string cleanupMessage = string.Format(
                    CharacterZoutDefine.LOG_ANIMATION_CLEANUP,
                    removedAnimationAssetCount);
                Debug.Log(cleanupMessage);
            }

            int partCount = partNames.Count;
            int animationCount = animationNames.Count;
            string message = string.Format(
                CharacterZoutDefine.LOG_CHARACTER_SUMMARY,
                characterName,
                partCount,
                animationCount);
            Debug.Log(message);
        }

        /// <summary>
        /// 导出头饰配件角色的 zout 网格、骨架、挂载 prefab 与骨骼名清单；
        /// 配件目录直接存放 FBX，没有独立动画与通用控制器。
        /// </summary>
        /// <param name="characterName">配件目录名，例如 f401。</param>
        public static void ExportAccessory(string characterName)
        {
            string characterDir = CharacterZoutDefine.CHARACTER_ROOT + "/" + characterName;
            string matDir = characterDir + "/" + CharacterZoutDefine.MAT_DIR_NAME;
            string zoutCharacterDir = CharacterZoutDefine.ZOUT_ROOT + "/" + characterName;
            string meshDir = zoutCharacterDir + "/" + characterName + CharacterZoutDefine.ZOUT_MESH_DIR_SUFFIX;
            string boneDir = zoutCharacterDir + "/" + characterName + CharacterZoutDefine.ZOUT_BONE_DIR_SUFFIX;
            string prefabDir = zoutCharacterDir + "/" + characterName + CharacterZoutDefine.ZOUT_PREFAB_DIR_SUFFIX;
            string dataDir = zoutCharacterDir + "/" + CharacterZoutDefine.ZOUT_DATA_DIR_NAME;

            bool isDirExists = AssetDatabase.IsValidFolder(characterDir);
            if (!isDirExists)
            {
                throw new Exception(CharacterZoutDefine.ERR_FBX_DIR_MISSING + characterDir);
            }

            EnsureFolder(meshDir);
            EnsureFolder(boneDir);
            EnsureFolder(prefabDir);
            EnsureFolder(dataDir);

            List<string> partFbxPaths = CollectFbxFiles(characterDir);
            List<string> partNames = new List<string>();
            List<string> meshSummary = new List<string>();
            List<string> materialSummary = new List<string>();
            HashSet<string> exportedMeshNames = new HashSet<string>();
            for (int i = 0; i < partFbxPaths.Count; ++i)
            {
                string fbxPath = partFbxPaths[i];
                string partName = Path.GetFileNameWithoutExtension(fbxPath);
                partNames.Add(partName);
                ExportPart(
                    partName,
                    fbxPath,
                    matDir,
                    meshDir,
                    boneDir,
                    exportedMeshNames,
                    meshSummary,
                    materialSummary);
            }

            // 挂件与主角色共用 smrroot/bonenames 运行时装配契约，导出同样的挂载模板与骨骼名清单。
            ExportSmrRootPrefab(partFbxPaths, prefabDir);

            List<string> emptyAnimations = new List<string>();
            string dataPath = dataDir + "/" + characterName + CharacterZoutDefine.DEPEND_FILE_SUFFIX;
            WriteDependData(dataPath, characterName, partNames, meshSummary, materialSummary, emptyAnimations);
            AssetDatabase.ImportAsset(dataPath);

            int meshCount = exportedMeshNames.Count;
            string message = string.Format(CharacterZoutDefine.LOG_ACCESSORY_SUMMARY, characterName, meshCount);
            Debug.Log(message);
        }
    }
}
