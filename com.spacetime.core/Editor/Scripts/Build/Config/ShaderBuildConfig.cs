using System;

namespace ST.Core
{
    /// <summary>单个 Shader Bundle 分组规则。</summary>
    public sealed class ShaderBundleGroup
    {
        /// <summary>分组名，用于日志。</summary>
        readonly string m_Name;

        /// <summary>相对 Shader 根目录的子目录名。</summary>
        readonly string m_Directory;

        /// <summary>目标 AssetBundle 名。</summary>
        readonly string m_BundleName;

        /// <summary>创建一个 Shader 分组。</summary>
        /// <param name="name">分组名，非空。</param>
        /// <param name="directory">相对 Shader 根目录的子目录名。</param>
        /// <param name="bundleName">目标 Bundle 名，必须以 depend/shader_ 开头。</param>
        public ShaderBundleGroup(string name, string directory, string bundleName)
        {
            bool isNameMissing = string.IsNullOrEmpty(name);
            if (isNameMissing)
            {
                throw new ArgumentException("分组名不能为空。", "name");
            }

            bool isDirectoryMissing = string.IsNullOrEmpty(directory);
            bool isDirectoryAbsolute = directory != null && directory.StartsWith("/", StringComparison.Ordinal);
            if (isDirectoryMissing || isDirectoryAbsolute)
            {
                throw new ArgumentException("分组目录必须是相对路径。", "directory");
            }

            bool isBundleValid = !string.IsNullOrEmpty(bundleName)
                && bundleName.StartsWith(BuildDefine.PREFIX_SHADER_DEPEND, StringComparison.Ordinal);
            if (!isBundleValid)
            {
                throw new ArgumentException("Bundle 名必须以 depend/shader_ 开头。", "bundleName");
            }

            m_Name = name;
            m_Directory = directory;
            m_BundleName = bundleName;
        }

        /// <summary>分组名。</summary>
        public string name
        {
            get { return m_Name; }
        }

        /// <summary>相对 Shader 根目录的子目录名。</summary>
        public string directory
        {
            get { return m_Directory; }
        }

        /// <summary>目标 AssetBundle 名。</summary>
        public string bundleName
        {
            get { return m_BundleName; }
        }
    }

    /// <summary>
    /// Shader 打包分组配置，对应 spacetime core 的四个 Shader 目录。
    /// </summary>
    public static class ShaderBuildConfig
    {
        /// <summary>spacetime core 的 Shader 根目录。</summary>
        public const string CORE_SHADER_ROOT = "Packages/com.spacetime.core/Shaders";

        #region LR Modify xlj ShaderContainer归属project
        /// <summary>【新】project 工程默认的 ShaderContainer 输出根目录。</summary>
        public const string DEFAULT_SHADER_CONTAINER_OUTPUT_ROOT = "Assets/Shaders";
        #endregion

        /// <summary>默认分组：character、particle、scene、ui。</summary>
        static readonly ShaderBundleGroup[] s_Groups = new ShaderBundleGroup[]
        {
            new ShaderBundleGroup("character", "Character", "depend/shader_character.assetbundle"),
            new ShaderBundleGroup("particle", "Particle", "depend/shader_particle.assetbundle"),
            new ShaderBundleGroup("scene", "Scene", "depend/shader_scene.assetbundle"),
            new ShaderBundleGroup("ui", "UI", "depend/shader_ui.assetbundle"),
        };

        /// <summary>全部 Shader 分组。</summary>
        public static ShaderBundleGroup[] groups
        {
            get { return s_Groups; }
        }

        /// <summary>返回分组对应目录的完整 AssetDatabase 路径。</summary>
        /// <param name="group">Shader 分组。</param>
        /// <returns>形如 Packages/com.spacetime.core/Shaders/UI 的路径。</returns>
        public static string GetGroupDirectory(ShaderBundleGroup group)
        {
            string directory = CORE_SHADER_ROOT + "/" + group.directory;
            return directory;
        }

        #region LR Modify xlj ShaderContainer归属project
        /// <summary>返回分组在 project 工程中的 ShaderContainer 输出目录。</summary>
        /// <param name="outputRoot">ShaderContainer 输出根目录，必须是 Assets 下的路径。</param>
        /// <param name="group">Shader 分组。</param>
        /// <returns>形如 Assets/Shaders/UI 的容器输出目录。</returns>
        public static string GetContainerDirectory(string outputRoot, ShaderBundleGroup group)
        {
            string activeRoot = outputRoot;
            bool isRootMissing = string.IsNullOrEmpty(activeRoot);
            if (isRootMissing)
            {
                activeRoot = DEFAULT_SHADER_CONTAINER_OUTPUT_ROOT;
            }

            string normalizedRoot = activeRoot.Replace('\\', '/').TrimEnd('/');
            bool isAssetsRoot = string.Equals(normalizedRoot, "Assets", StringComparison.Ordinal);
            bool isAssetsChild = normalizedRoot.StartsWith("Assets/", StringComparison.Ordinal);
            string[] rootParts = normalizedRoot.Split('/');
            bool hasInvalidPart = false;
            for (int i = 0; i < rootParts.Length; i++)
            {
                string rootPart = rootParts[i];
                bool isEmptyPart = string.IsNullOrEmpty(rootPart);
                bool isParentPart = string.Equals(rootPart, ".", StringComparison.Ordinal)
                    || string.Equals(rootPart, "..", StringComparison.Ordinal);
                bool isInvalidPart = isEmptyPart || isParentPart;
                if (isInvalidPart)
                {
                    hasInvalidPart = true;
                    break;
                }
            }

            bool isAssetsPath = isAssetsRoot || isAssetsChild;
            bool isRootValid = isAssetsPath && !hasInvalidPart;
            if (!isRootValid)
            {
                throw new ArgumentException("ShaderContainer 输出根目录必须位于 Assets 下。", "outputRoot");
            }

            string directory = normalizedRoot + "/" + group.directory;
            return directory;
        }
        #endregion
    }
}

