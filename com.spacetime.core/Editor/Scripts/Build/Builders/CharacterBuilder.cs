namespace ST.Core
{
    using UnityEditor;

    /// <summary>
    /// 角色构建器：构建前按目录约定给角色工程资源设置 Bundle 名，再收集 character/ 下的 AssetBundle。
    /// </summary>
    public partial class CharacterBuilder : ResourceBuilderBase
    {
        /// <summary>接受的前缀。</summary>
        static readonly string[] s_Prefixes =
        {
            BuildDefine.PREFIX_CHARACTER,
        };

        /// <summary>构造角色构建器。</summary>
        public CharacterBuilder()
            : base("CharacterBuilder", EResourceBuildScope.Character, s_Prefixes)
        {
        }

        /// <summary>
        /// 构建前按目录约定给角色工程的 FBX、材质、贴图、动画与 prefab 设置 Bundle 名。
        /// Bundle 规则：character/&lt;模块&gt;/model|mat|texture|animation|prefab，模块为 Assets/character 下的一级目录。
        /// </summary>
        /// <param name="context">本次打包上下文。</param>
        public override void Prepare(ResourceBuildContext context)
        {
            bool isContextNull = context == null;
            if (isContextNull)
            {
                return;
            }

            bool isRootMissing = !AssetDatabase.IsValidFolder(BuildDefine.CHARACTER_ROOT);
            if (isRootMissing)
            {
                context.AddWarning(string.Format("角色构建器跳过命名：缺少目录 {0}。", BuildDefine.CHARACTER_ROOT));
                return;
            }

            int assignedCount = AssignBundleNames();
            string message = string.Format("角色准备：按目录命名资源 {0} 个。", assignedCount);
            context.LogInfo(message);
        }

        /// <summary>扫描角色根目录下的全部资源并按模块目录与扩展名分配 Bundle 名。</summary>
        /// <returns>实际发生 Bundle 名变更的资源数量。</returns>
        static int AssignBundleNames()
        {
            string[] guids = AssetDatabase.FindAssets(string.Empty, new[] { BuildDefine.CHARACTER_ROOT });
            int changedCount = 0;
            for (int i = 0; i < guids.Length; ++i)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                bool isPathMissing = string.IsNullOrEmpty(assetPath);
                if (isPathMissing)
                {
                    continue;
                }

                bool isFolder = AssetDatabase.IsValidFolder(assetPath);
                if (isFolder)
                {
                    continue;
                }

                string bundleName;
                bool isAssigned = TryResolveBundleName(assetPath, out bundleName);
                if (!isAssigned)
                {
                    continue;
                }

                bool isChanged = SetAssetBundleName(assetPath, bundleName);
                if (isChanged)
                {
                    ++changedCount;
                }
            }

            return changedCount;
        }
    }
}
