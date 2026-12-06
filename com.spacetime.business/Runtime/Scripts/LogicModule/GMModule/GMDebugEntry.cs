using UnityEngine;

namespace ST.Business.GM
{
    /// <summary>移动端常驻 GM 入口，用 IMGUI 画一个角落按钮，不依赖预制体与字体资源。</summary>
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

        /// <summary>绘制 GM 按钮，点击后切换面板。</summary>
        void OnGUI()
        {
            GMModule module = GMModule.S;
            bool isModuleNull = module == null;
            if (isModuleNull)
            {
                return;
            }

            float scale = Screen.height / REFERENCE_HEIGHT;
            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity,
                new Vector3(scale, scale, 1f));

            Rect buttonRect = new Rect(BUTTON_MARGIN, BUTTON_MARGIN, BUTTON_WIDTH, BUTTON_HEIGHT);
            bool isClicked = GUI.Button(buttonRect, "GM");

            GUI.matrix = previousMatrix;

            if (isClicked)
            {
                module.ToggleGMBox();
            }
        }
    }
}

