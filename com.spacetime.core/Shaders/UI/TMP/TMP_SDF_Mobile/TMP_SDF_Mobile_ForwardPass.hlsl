#ifndef TMP_SDF_MOBILE_FORWARD_PASS_INCLUDED
#define TMP_SDF_MOBILE_FORWARD_PASS_INCLUDED

// 顶点着色器：把字符四边形投影到屏幕，并算好片元阶段使用的阈值参数。
pixel_t VertShader(vertex_t input)
{
	pixel_t output;

	UNITY_INITIALIZE_OUTPUT(pixel_t, output);
	UNITY_SETUP_INSTANCE_ID(input);
	UNITY_TRANSFER_INSTANCE_ID(input, output);
	UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

	// TMP 把每字符缩放打包在 TEXCOORD1.y，粗体时取负值，这里用符号位判定粗体。
	float bold = step(input.texcoord1.y, 0);

	// 顶点偏移用于 padding 对齐，变换到裁剪空间后得到屏幕位置。
	float4 vert = input.vertex;
	vert.x += _VertexOffsetX;
	vert.y += _VertexOffsetY;
	float4 vPosition = UnityObjectToClipPos(vert);

	// pixelSize 表示一个裁剪空间单位对应的屏幕像素大小。
	float2 pixelSize = vPosition.w;
	pixelSize /= float2(_ScaleX, _ScaleY) * abs(mul((float2x2)UNITY_MATRIX_P, _ScreenParams.xy));

	// 距离场单位与像素的换算系数，再乘字号缩放、图集渐变尺度与锐度。
	float scale = rsqrt(dot(pixelSize, pixelSize));
	scale *= abs(input.texcoord1.y) * _GradientScale * (_Sharpness + 1);
	// 透视投影下按面片法线与视线夹角插值，避免斜视时文字过粗或过细；正交投影跳过。
	if(UNITY_MATRIX_P[3][3] == 0) scale = lerp(abs(scale) * (1 - _PerspectiveFilter), scale, abs(dot(UnityObjectToWorldNormal(input.normal.xyz), normalize(WorldSpaceViewDir(vert)))));

	// 粗体权重与字面膨胀合并成距离域偏移，_ScaleRatioA 负责不同图集配置下的归一化。
	float weight = lerp(_WeightNormal, _WeightBold, bold) / 4.0;
	weight = (weight + _FaceDilate) * _ScaleRatioA * 0.5;

	// Underlay 使用独立的一份 scale，避免受描边软度影响。
	float layerScale = scale;

	// 描边软度通过压缩 scale 扩大过渡带，视觉上边缘更柔。
	scale /= 1 + (_OutlineSoftness * _ScaleRatioA * scale);
	// bias 是字形边缘的基准阈值，outline 是描边在距离域的半宽。
	float bias = (0.5 - weight) * scale - 0.5;
	float outline = _OutlineWidth * _ScaleRatioA * 0.5 * scale;

	// Underlay 开启时整体透明度交给顶点 alpha，最后统一乘回。
	float opacity = input.color.a;
	#if (UNDERLAY_ON | UNDERLAY_INNER)
	opacity = 1.0;
	#endif

	// 颜色按预乘 alpha 存储，与 Pass 的 Blend One OneMinusSrcAlpha 对应。
	fixed4 faceColor = fixed4(input.color.rgb, opacity) * _FaceColor;
	faceColor.rgb *= faceColor.a;

	// 描边宽度趋近 0 时颜色向字面色过渡，避免出现硬切。
	fixed4 outlineColor = _OutlineColor;
	outlineColor.a *= opacity;
	outlineColor.rgb *= outlineColor.a;
	outlineColor = lerp(faceColor, outlineColor, sqrt(min(1.0, (outline * 2))));

	#if (UNDERLAY_ON | UNDERLAY_INNER)
	// Underlay 同样按软度压缩 scale，按膨胀量偏移阈值。
	layerScale /= 1 + ((_UnderlaySoftness * _ScaleRatioC) * layerScale);
	float layerBias = (.5 - weight) * layerScale - .5 - ((_UnderlayDilate * _ScaleRatioC) * .5 * layerScale);

	// 偏移量按图集尺寸归一化，换算成 UV 偏移。
	float x = -(_UnderlayOffsetX * _ScaleRatioC) * _GradientScale / _TextureWidth;
	float y = -(_UnderlayOffsetY * _ScaleRatioC) * _GradientScale / _TextureHeight;
	float2 layerOffset = float2(x, y);
	#endif

	// Generate UV for the Masking Texture
	// 生成 UI Mask 使用的裁剪 UV，后续结合 _ClipRect 计算软边。
	float4 clampedRect = clamp(_ClipRect, -2e10, 2e10);
	float2 maskUV = (vert.xy - clampedRect.xy) / (clampedRect.zw - clampedRect.xy);

	// Populate structure for pixel shader
	// 输出片元阶段需要的参数，param 依次为 scale、描边外边界、描边内边界、字形边缘阈值。
	output.vertex = vPosition;
	output.faceColor = faceColor;
	output.outlineColor = outlineColor;
	output.texcoord0 = float4(input.texcoord0.x, input.texcoord0.y, maskUV.x, maskUV.y);
	output.param = half4(scale, bias - outline, bias + outline, bias);
	// mask.xy 是顶点到裁剪矩形中心的距离，zw 是软边系数。
	output.mask = half4(vert.xy * 2 - clampedRect.xy - clampedRect.zw, 0.25 / (0.25 * half2(_MaskSoftnessX, _MaskSoftnessY) + pixelSize.xy));
	#if (UNDERLAY_ON || UNDERLAY_INNER)
	// Underlay 使用偏移后的 UV 重新采样，并单独传递缩放与阈值。
	output.texcoord1 = float4(input.texcoord0 + layerOffset, input.color.a, 0);
	output.underlayParam = half2(layerScale, layerBias);
	#endif

	return output;
}


// PIXEL SHADER
// 片元着色器：逐像素采样距离场，换算覆盖率并叠加描边与 Underlay。
fixed4 PixShader(pixel_t input) : SV_Target
{
	UNITY_SETUP_INSTANCE_ID(input);

	// 采样距离值并换算到像素域，减去字形阈值得到字面覆盖率。
	half d = tex2D(_MainTex, input.texcoord0.xy).a * input.param.x;
	half4 c = input.faceColor * saturate(d - input.param.w);

	#ifdef OUTLINE_ON
	// 描边：内边界以内过渡到字面色，外边界以外完全透明。
	c = lerp(input.outlineColor, input.faceColor, saturate(d - input.param.z));
	c *= saturate(d - input.param.y);
	#endif

	#if UNDERLAY_ON
	// 外扩 Underlay：按偏移 UV 采样，叠在字面之后，不覆盖字形本体。
	d = tex2D(_MainTex, input.texcoord1.xy).a * input.underlayParam.x;
	c += float4(_UnderlayColor.rgb * _UnderlayColor.a, _UnderlayColor.a) * saturate(d - input.underlayParam.y) * (1 - c.a);
	#endif

	#if UNDERLAY_INNER
	// 内描边 Underlay：只在字形内部靠边区域补色。
	half sd = saturate(d - input.param.z);
	d = tex2D(_MainTex, input.texcoord1.xy).a * input.underlayParam.x;
	c += float4(_UnderlayColor.rgb * _UnderlayColor.a, _UnderlayColor.a) * (1 - saturate(d - input.underlayParam.y)) * sd * (1 - c.a);
	#endif

	// Alternative implementation to UnityGet2DClipping with support for softness.
	// UI 矩形裁剪，使用软边系数替代 UnityGet2DClipping。
	#if UNITY_UI_CLIP_RECT
	half2 m = saturate((_ClipRect.zw - _ClipRect.xy - abs(input.mask.xy)) * input.mask.zw);
	c *= m.x * m.y;
	#endif

	#if (UNDERLAY_ON | UNDERLAY_INNER)
	// 统一乘回顶点 alpha，实现整体淡出。
	c *= input.texcoord1.z;
	#endif

	#if UNITY_UI_ALPHACLIP
	// 覆盖率过低直接丢弃像素。
	clip(c.a - 0.001);
	#endif

	return c;
}

#endif