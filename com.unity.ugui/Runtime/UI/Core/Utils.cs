#region ST Modify UI 顶点颜色处理

using UnityEngine;

namespace UnityEngine.UI
{
    public static class Utils
    {
        static bool s_IsInitPowArray = false;
        static float[] s_PowArray = new float[byte.MaxValue + 1];
        static bool s_IsLinearSpace = false;

        public static Color ConvertToVertexColor(Color color)
        {
            InitPowArray();

            if (!s_IsLinearSpace)
            {
                return color;
            }

            Color32 c = color;
            return new Color(s_PowArray[c.r], s_PowArray[c.g], s_PowArray[c.b], color.a);
        }

        static void InitPowArray()
        {
            if (s_IsInitPowArray)
            {
                return;
            }

            s_IsInitPowArray = true;
            s_IsLinearSpace = QualitySettings.activeColorSpace == ColorSpace.Linear;

            for (int i = 0; i < s_PowArray.Length; ++i)
            {
                s_PowArray[i] = Mathf.Pow((float)i / (float)byte.MaxValue, 0.45f);
            }
        }
    }
}

#endregion
