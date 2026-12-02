using UnityEngine;
using UnityEngine.UI;

namespace ST.Business.GM
{
    /// <summary>
    /// 只参与射线检测、不绘制网格的透明图形，用于面板空白区域的点击拦截。
    /// </summary>
    [ExecuteInEditMode]
    [RequireComponent(typeof(CanvasRenderer))]
    public class RaycastArea : MaskableGraphic
    {
        /// <summary>禁用旧版网格生成，保持透明区域不产生绘制。</summary>
        protected override void Awake()
        {
            useLegacyMeshGeneration = false;
        }

        /// <summary>清空网格，保留射线检测能力。</summary>
        /// <param name="toFill">待填充的顶点数据。</param>
        protected override void OnPopulateMesh(VertexHelper toFill)
        {
            toFill.Clear();
        }
    }
}