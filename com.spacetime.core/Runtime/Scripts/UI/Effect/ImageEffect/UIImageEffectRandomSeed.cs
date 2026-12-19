using ST.Core.Logging;
using UnityEngine;
using UnityEngine.UI;

namespace ST.Core.UI
{
    /// <summary>
    /// 为 ImageEffect Shader 写入随机种子，使相同材质的不同节点获得独立随机动画相位。
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("SpaceTime/UI/Image Effect Random Seed")]
    public sealed class UIImageEffectRandomSeed : MonoBehaviour
    {
        // 缓存 Shader 随机种子属性 ID，避免初始化时重复计算。
        static readonly int s_RandomSeedPropertyId = Shader.PropertyToID("_RandomSeed");

        // 缓存的 Renderer 引用，通过属性块传递每节点随机种子。
        Renderer m_Renderer;

        // 缓存的 UGUI Image 引用，通过独立材质传递随机种子。
        Image m_Image;

        // 缓存的 ImageEffect 组件引用，用于在动态材质重建后恢复种子。
        UIImageEffect m_UiEffect;

        // 复用的属性块，避免 Renderer 分支重复分配临时对象。
        MaterialPropertyBlock m_PropertyBlock;

        // 节点生成并持久保存的随机相位。
        float m_RandomSeed;

        // 标记随机相位是否已经生成，供组件重新启用时复用。
        bool m_HasRandomSeed;

        /// <summary>把已生成的随机相位重新写入当前渲染目标。</summary>
        public void RefreshRandomSeed()
        {
            bool hasRandomSeed = m_HasRandomSeed;
            if (!hasRandomSeed)
            {
                return;
            }

            ApplyCurrentRandomSeed();
        }

        /// <summary>在启动阶段解析并缓存同节点上的渲染组件。</summary>
        void Awake()
        {
            m_Renderer = GetComponent<Renderer>();
            m_UiEffect = GetComponent<UIImageEffect>();
            bool isRendererMissing = m_Renderer == null;
            if (isRendererMissing)
            {
                m_Image = GetComponent<Image>();
            }
        }

        /// <summary>首次启用等待 Start 生成种子，重新启用时复用原种子。</summary>
        void OnEnable()
        {
            RefreshRandomSeed();
        }

        /// <summary>为 Renderer 属性块或 UGUI Image 独立材质写入随机种子。</summary>
        void Start()
        {
            bool isRendererAvailable = m_Renderer != null;
            if (isRendererAvailable)
            {
                m_RandomSeed = Random.Range(0f, 100f);
                m_HasRandomSeed = true;
                ApplyCurrentRandomSeed();
                return;
            }

            bool hasImageEffect = m_UiEffect != null;
            bool isImageAvailable = m_Image != null;
            bool hasImageTarget = hasImageEffect || isImageAvailable;
            if (hasImageTarget)
            {
                m_RandomSeed = Random.Range(0f, 1000f);
                m_HasRandomSeed = true;
                ApplyCurrentRandomSeed();
                return;
            }

            STLogger.LogErrorF("UIImageEffectRandomSeed 节点 {0} 缺少 Renderer 或 UGUI Image。", gameObject.name);
        }

        /// <summary>按当前缓存目标把节点随机相位写入 Renderer、ImageEffect 或 Image 材质。</summary>
        void ApplyCurrentRandomSeed()
        {
            bool isRendererAvailable = m_Renderer != null;
            if (isRendererAvailable)
            {
                ApplyRendererRandomSeed();
                return;
            }

            bool hasImageEffect = m_UiEffect != null;
            if (hasImageEffect)
            {
                m_UiEffect.SetRandomSeed(m_RandomSeed);
                return;
            }

            bool isImageAvailable = m_Image != null;
            if (isImageAvailable)
            {
                ApplyImageRandomSeed();
            }
        }

        /// <summary>通过材质属性块为 Renderer 写入 0 到 100 的随机种子。</summary>
        void ApplyRendererRandomSeed()
        {
            bool isPropertyBlockMissing = m_PropertyBlock == null;
            if (isPropertyBlockMissing)
            {
                m_PropertyBlock = new MaterialPropertyBlock();
            }

            // 保留节点上其他组件的属性块内容，只追加 ImageEffect 随机种子。
            m_Renderer.GetPropertyBlock(m_PropertyBlock);
            m_PropertyBlock.SetFloat(s_RandomSeedPropertyId, m_RandomSeed);
            m_Renderer.SetPropertyBlock(m_PropertyBlock);
        }

        /// <summary>为 UGUI Image 最终渲染材质写入 0 到 1000 的随机种子。</summary>
        void ApplyImageRandomSeed()
        {
            Material imageMaterial = m_Image.materialForRendering;
            bool isMaterialMissing = imageMaterial == null;
            if (isMaterialMissing)
            {
                STLogger.LogErrorF(
                    "UIImageEffectRandomSeed 节点 {0} 的 UGUI Image 渲染材质为空。",
                    gameObject.name
                );
                return;
            }

            bool isDefaultMaterial = imageMaterial == Graphic.defaultGraphicMaterial;
            if (isDefaultMaterial)
            {
                STLogger.LogErrorF(
                    "UIImageEffectRandomSeed 节点 {0} 的 UGUI Image 需要启用 ImageEffect 或独立材质。",
                    gameObject.name
                );
                return;
            }

            imageMaterial.SetFloat(s_RandomSeedPropertyId, m_RandomSeed);
        }
    }
}
