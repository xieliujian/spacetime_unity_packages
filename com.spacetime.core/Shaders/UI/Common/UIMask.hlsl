#ifndef UI_MASK_INCLUDED
#define UI_MASK_INCLUDED

// 把裁剪矩形限制在有效范围内，避免远距离顶点产生精度问题。
float4 GetUIClipRect()
{
    float4 clampedRect = clamp(_ClipRect, -2e10, 2e10);
    return clampedRect;
}

// 把顶点位置换算到裁剪矩形内的 UV。
float2 GetUIMaskUV(float2 position, float4 clampedRect)
{
    float2 maskUV = (position - clampedRect.xy) / (clampedRect.zw - clampedRect.xy);
    return maskUV;
}

// 计算裁剪空间下单个像素对应的尺寸，供软边遮罩换算。
float2 GetUIPixelSize(float4 positionCS, float2 scale)
{
    float2 pixelSize = positionCS.w;
    float2 screenScale = abs(mul((float2x2)UNITY_MATRIX_P, _ScreenParams.xy));
    pixelSize /= scale * screenScale;
    return pixelSize;
}

// 组装矩形遮罩参数，xy 为裁剪偏移，zw 为软边系数。
half4 GetUIMaskParams(float2 position, float4 clampedRect, float2 pixelSize, float2 softness)
{
    half4 maskParams = half4(position * 2 - clampedRect.xy - clampedRect.zw, 0.25 / (0.25 * softness + pixelSize));
    return maskParams;
}

#endif

