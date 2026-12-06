using ST.Core.Logging;
using UnityEngine;

namespace ST.Business.GM
{
    /// <summary>移动端常驻 GM 入口，自绘按钮并手动判定点击区域，不依赖预制体与字体资源。</summary>
    public class GMDebugEntry : MonoBehaviour
    {
        /// <summary>按钮宽度，按参考高度换算后的逻辑像素。</summary>
        const float BUTTON_WIDTH = 120f;

        /// <summary>按钮高度。</summary>
        const float BUTTON_HEIGHT = 72f;

        /// <summary>按钮与屏幕边缘的间距。</summary>
        const float BUTTON_MARGIN = 24f;

        /// <summary>UI 缩放参考高度，保证不同分辨率下按钮大小一致。</summary>
        const float REFERENCE_HEIGHT = 1080f;

        /// <summary>绘制按钮外观，输入由 Update 手动判定。</summary>
        void OnGUI()
        {
            float scale = Screen.height / REFERENCE_HEIGHT;
            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity,
                new Vector3(scale, scale, 1f));

            GUI.Box(GetLogicalRect(), "GM");

            GUI.matrix = previousMatrix;
        }

        /// <summary>检测按钮区域的点击，命中后切换 GM 面板。</summary>
        void Update()
        {
            GMModule module = GMModule.S;
            bool isModuleNull = module == null;
            if (isModuleNull)
            {
                return;
            }

            bool isPressed = Input.GetMouseButtonDown(0);
            if (!isPressed)
            {
                return;
            }

            float scale = Screen.height / REFERENCE_HEIGHT;
            Vector2 screenPosition = Input.mousePosition;
            Vector2 logicalPosition = new Vector2(
                screenPosition.x / scale,
                (Screen.height - screenPosition.y) / scale);
            bool isInside = GetLogicalRect().Contains(logicalPosition);
            if (!isInside)
            {
                return;
            }

            STLogger.LogInfoF("[GM] 常驻入口点击，面板状态 {0}", module.isPanelOpen);
            module.ToggleGMBox();
        }

        /// <summary>按钮在参考高度下的逻辑矩形。</summary>
        /// <returns>按钮矩形。</returns>
        Rect GetLogicalRect()
        {
            Rect buttonRect = new Rect(BUTTON_MARGIN, BUTTON_MARGIN, BUTTON_WIDTH, BUTTON_HEIGHT);
            return buttonRect;
        }
    }
}

