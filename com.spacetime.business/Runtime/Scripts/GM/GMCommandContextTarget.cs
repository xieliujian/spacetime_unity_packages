using ST.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ST.Business.GM
{
    /// <summary>
    /// GM 命令列表项的右键事件与收藏星标显示组件。
    /// </summary>
    [DisallowMultipleComponent]
    public class GMCommandContextTarget : MonoBehaviour, IPointerClickHandler
    {
        /// <summary>收藏星标节点，命中收藏命令时显示。</summary>
        [SerializeField] GameObject m_FavoriteStar;

        /// <summary>右键点击回调，参数为命令文本与点击事件数据。</summary>
        Run<string, PointerEventData> m_OnRightClick;

        /// <summary>当前列表项绑定的命令文本。</summary>
        public string command { get; private set; }

        /// <summary>
        /// 绑定命令文本与右键点击回调。
        /// </summary>
        /// <param name="command">命令文本。</param>
        /// <param name="onRightClick">右键点击回调。</param>
        public void Bind(string command, Run<string, PointerEventData> onRightClick)
        {
            this.command = command;
            m_OnRightClick = onRightClick;
        }

        /// <summary>设置收藏星标是否显示。</summary>
        /// <param name="isFavorite">是否为已收藏状态。</param>
        public void SetFavorite(bool isFavorite)
        {
            bool hasStar = m_FavoriteStar != null;
            if (hasStar)
            {
                m_FavoriteStar.SetActive(isFavorite);
            }
        }

        /// <summary>处理右键点击，触发收藏切换回调。</summary>
        /// <param name="eventData">指针事件数据。</param>
        public void OnPointerClick(PointerEventData eventData)
        {
            bool isRightButton = eventData.button == PointerEventData.InputButton.Right;
            if (isRightButton)
            {
                ERunner.Run(m_OnRightClick, command, eventData);
            }
        }
    }
}