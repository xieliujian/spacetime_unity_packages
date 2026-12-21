using UnityEngine;

namespace ST.Core.UI
{
    /// <summary>挂载在图集 Atlas Prefab 根节点上的数据引用组件。</summary>
    public class SpritesDataHolder : MonoBehaviour
    {
        /// <summary>当前 Atlas Prefab 对应的图集清单。</summary>
        [SerializeField]
        SpritesData m_SpritesData;

        /// <summary>当前 Atlas Prefab 对应的图集清单。</summary>
        public SpritesData spritesData
        {
            get { return m_SpritesData; }
            set { m_SpritesData = value; }
        }
    }
}
