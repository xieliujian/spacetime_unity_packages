#ifndef UI_GRAY_INCLUDED
#define UI_GRAY_INCLUDED

// 顶点色接近黑色时输出灰度，用于 UI 灰度显示。
fixed3 GetGrayColor(half3 texColor, float3 inColor, float4 finalColor)
{
    half grayVal = Luminance(texColor) * finalColor.a;
    float inColorVal = inColor.r + inColor.g + inColor.b;
    return lerp(finalColor, half3(grayVal, grayVal, grayVal), inColorVal == 0 ? 1 : 0);
}

#endif

