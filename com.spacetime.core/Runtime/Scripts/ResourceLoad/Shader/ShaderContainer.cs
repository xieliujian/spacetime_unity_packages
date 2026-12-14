using UnityEngine;

namespace ST.Core
{
    /// <summary>按大类保存 Shader 与 ComputeShader 引用，供运行时按名称查找。</summary>
    public class ShaderContainer : MonoBehaviour
    {
        [SerializeField]
        Shader[] m_Shaders; // 本大类 Shader 列表

        [SerializeField]
        ComputeShader[] m_ComputeShaders; // 本大类 ComputeShader 列表

        /// <summary>本大类 Shader 列表。</summary>
        public Shader[] shaders
        {
            get { return m_Shaders; }
            set { m_Shaders = value; }
        }

        /// <summary>本大类 ComputeShader 列表。</summary>
        public ComputeShader[] computeShaders
        {
            get { return m_ComputeShaders; }
            set { m_ComputeShaders = value; }
        }

        /// <summary>按 Shader 名查找本大类 Shader。</summary>
        /// <param name="shaderName">Shader 名。</param>
        /// <returns>命中的 Shader；不存在时为 null。</returns>
        public Shader FindShader(string shaderName)
        {
            bool isNameEmpty = string.IsNullOrEmpty(shaderName);
            if (isNameEmpty)
            {
                return null;
            }

            Shader[] currentShaders = m_Shaders;
            bool hasShaders = currentShaders != null;
            if (!hasShaders)
            {
                return null;
            }

            for (int i = 0; i < currentShaders.Length; i++)
            {
                Shader shader = currentShaders[i];
                bool isShaderNull = shader == null;
                if (isShaderNull)
                {
                    continue;
                }

                bool isNameMatch = shader.name == shaderName;
                if (isNameMatch)
                {
                    return shader;
                }
            }

            return null;
        }

        /// <summary>按名称查找本大类 ComputeShader。</summary>
        /// <param name="shaderName">ComputeShader 名。</param>
        /// <returns>命中的 ComputeShader；不存在时为 null。</returns>
        public ComputeShader FindComputeShader(string shaderName)
        {
            bool isNameEmpty = string.IsNullOrEmpty(shaderName);
            if (isNameEmpty)
            {
                return null;
            }

            ComputeShader[] currentShaders = m_ComputeShaders;
            bool hasShaders = currentShaders != null;
            if (!hasShaders)
            {
                return null;
            }

            for (int i = 0; i < currentShaders.Length; i++)
            {
                ComputeShader shader = currentShaders[i];
                bool isShaderNull = shader == null;
                if (isShaderNull)
                {
                    continue;
                }

                bool isNameMatch = shader.name == shaderName;
                if (isNameMatch)
                {
                    return shader;
                }
            }

            return null;
        }
    }
}
