#if UNITY_EDITOR

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ST.Core.Editor.UI
{
    /// <summary>UIImageEffect 材质面板效果区，负责绘制 46 项效果及其子模式。</summary>
    public partial class UIImageEffectMaterialInspector : ShaderGUI
    {
        /// <summary>绘制外描边及其精度、贴图、扰动和仅描边子模式。</summary>
        void Outline(string inspector, string keyword)
        {
            bool toggle = HasOldKeyword(keyword);
            bool ini = toggle;

            GUIContent effectNameLabel = new GUIContent();
            effectNameLabel.tooltip = keyword + " (C#)";
            effectNameLabel.text = m_EffectCount + ".Outline";
            toggle = EditorGUILayout.BeginToggleGroup(effectNameLabel, toggle);

            m_EffectCount++;
            if (ini != toggle)
            {
                Save();
            }
            if (toggle)
            {
                m_TargetMat.EnableKeyword("OUTBASE_ON");
                EditorGUILayout.BeginVertical(m_PropertiesStyle);
                {
                    DrawProperty(14);
                    DrawProperty(15);
                    DrawProperty(16);
                    DrawEffectSubKeywordToggle("Outline High Resolution?", "OUTBASE8DIR_ON");

                    DrawLine(Color.grey, 1, 3);
                    bool outlinePixelPerf = DrawEffectSubKeywordToggle(
                        "Outline is Pixel Perfect?",
                        "OUTBASEPIXELPERF_ON");
                    if (outlinePixelPerf)
                    {
                        DrawProperty(18);
                    }
                    else
                    {
                        DrawProperty(17);
                    }

                    DrawLine(Color.grey, 1, 3);
                    bool outlineTexture = DrawEffectSubKeywordToggle("Outline uses texture?", "OUTTEX_ON");
                    if (outlineTexture)
                    {
                        DrawProperty(19);
                        DrawProperty(20);
                        DrawProperty(21);
                    }

                    DrawLine(Color.grey, 1, 3);
                    bool outlineDistort = DrawEffectSubKeywordToggle("Outline uses distortion?", "OUTDIST_ON");
                    if (outlineDistort)
                    {
                        DrawProperty(22);
                        DrawProperty(23);
                        DrawProperty(24);
                        DrawProperty(25);
                    }

                    DrawLine(Color.grey, 1, 3);
                    DrawEffectSubKeywordToggle("Only render outline?", "ONLYOUTLINE_ON");
                }
                EditorGUILayout.EndVertical();
            }
            else
            {
                m_TargetMat.DisableKeyword("OUTBASE_ON");
            }

            EditorGUILayout.EndToggleGroup();
        }

        /// <summary>按属性下标范围绘制通用效果的开关和参数。</summary>
        void GenericEffect(
            string inspector,
            string keyword,
            int first,
            int last,
            bool effectCounter = true,
            string preMessage = null,
            int[] extraProperties = null,
            bool boldToggleLetters = true)
        {
            bool toggle = HasOldKeyword(keyword);
            bool ini = toggle;

            GUIContent effectNameLabel = new GUIContent();
            effectNameLabel.tooltip = keyword + " (C#)";
            if (effectCounter)
            {
                effectNameLabel.text = m_EffectCount + "." + inspector;
                m_EffectCount++;
            }
            else
            {
                effectNameLabel.text = inspector;
            }
            if (boldToggleLetters)
            {
                toggle = EditorGUILayout.BeginToggleGroup(effectNameLabel, toggle);
            }
            else
            {
                toggle = GUILayout.Toggle(toggle, effectNameLabel);
            }

            if (ini != toggle)
            {
                Save();
            }
            if (toggle)
            {
                m_TargetMat.EnableKeyword(keyword);
                if (first > 0)
                {
                    EditorGUILayout.BeginVertical(m_PropertiesStyle);
                    {
                        if (preMessage != null)
                        {
                            GUILayout.Label(preMessage, m_SmallLabelStyle);
                        }
                        for (int i = first; i <= last; i++)
                        {
                            DrawProperty(i);
                        }
                        if (extraProperties != null)
                        {
                            foreach (int i in extraProperties)
                            {
                                DrawProperty(i);
                            }
                        }
                    }
                    EditorGUILayout.EndVertical();
                }
            }
            else
            {
                m_TargetMat.DisableKeyword(keyword);
            }

            if (boldToggleLetters)
            {
                EditorGUILayout.EndToggleGroup();
            }
        }

        /// <summary>绘制发光参数和可选发光贴图。</summary>
        void Glow(string inspector, string keyword)
        {
            bool toggle = HasOldKeyword(keyword);
            bool ini = toggle;

            GUIContent effectNameLabel = new GUIContent();
            effectNameLabel.tooltip = keyword + " (C#)";
            effectNameLabel.text = m_EffectCount + "." + inspector;
            toggle = EditorGUILayout.BeginToggleGroup(effectNameLabel, toggle);

            m_EffectCount++;
            if (ini != toggle)
            {
                Save();
            }
            if (toggle)
            {
                m_TargetMat.EnableKeyword("GLOW_ON");
                EditorGUILayout.BeginVertical(m_PropertiesStyle);
                {
                    bool useGlowTex = DrawEffectSubKeywordToggle("Use Glow Texture?", "GLOWTEX_ON");
                    if (useGlowTex)
                    {
                        DrawProperty(6);
                    }

                    DrawProperty(3);
                    DrawProperty(4);
                    DrawProperty(5, true);
                }
                EditorGUILayout.EndVertical();
            }
            else
            {
                m_TargetMat.DisableKeyword("GLOW_ON");
            }

            EditorGUILayout.EndToggleGroup();
        }

        /// <summary>绘制色带、可编辑渐变及是否作用于描边的设置。</summary>
        void ColorRamp(string inspector, string keyword)
        {
            bool toggle = HasOldKeyword(keyword);
            bool ini = toggle;

            GUIContent effectNameLabel = new GUIContent();
            effectNameLabel.tooltip = keyword + " (C#)";
            effectNameLabel.text = m_EffectCount + "." + inspector;
            toggle = EditorGUILayout.BeginToggleGroup(effectNameLabel, toggle);

            m_EffectCount++;
            if (ini != toggle)
            {
                Save();
            }
            if (toggle)
            {
                m_TargetMat.EnableKeyword("COLORRAMP_ON");
                EditorGUILayout.BeginVertical(m_PropertiesStyle);
                {
                    bool useEditableGradient = false;
                    bool isMaterialAsset = AssetDatabase.Contains(m_TargetMat);

                    if (isMaterialAsset)
                    {
                        useEditableGradient = HasOldKeyword("GRADIENTCOLORRAMP_ON");
                        bool gradientTex = useEditableGradient;
                        gradientTex = GUILayout.Toggle(gradientTex, new GUIContent("Use Editable Gradient?"));
                        if (useEditableGradient != gradientTex)
                        {
                            Save();
                            if (gradientTex)
                            {
                                useEditableGradient = true;
                                m_TargetMat.EnableKeyword("GRADIENTCOLORRAMP_ON");
                            }
                            else
                            {
                                m_TargetMat.DisableKeyword("GRADIENTCOLORRAMP_ON");
                            }
                        }

                        if (useEditableGradient)
                        {
                            MaterialProperty gradientProperty = m_MaterialProperties[159];
                            m_MaterialEditor.ShaderProperty(
                                gradientProperty,
                                gradientProperty.displayName);
                        }
                    }
                    else
                    {
                        GUILayout.Label("*Save to folder to allow for dynamic Gradient property", m_SmallLabelStyle);
                    }

                    if (!useEditableGradient)
                    {
                        DrawProperty(51);
                    }

                    DrawProperty(52);
                    DrawProperty(53, true);
                    MaterialProperty colorRampOut = m_MaterialProperties[53];
                    if (colorRampOut.floatValue == 1)
                    {
                        m_TargetMat.EnableKeyword("COLORRAMPOUTLINE_ON");
                    }
                    else
                    {
                        m_TargetMat.DisableKeyword("COLORRAMPOUTLINE_ON");
                    }
                    DrawProperty(155);
                }
                EditorGUILayout.EndVertical();
            }
            else
            {
                m_TargetMat.DisableKeyword("COLORRAMP_ON");
            }

            EditorGUILayout.EndToggleGroup();
        }

        /// <summary>绘制最多三组指定颜色替换。</summary>
        void ColorChange(string inspector, string keyword)
        {
            bool toggle = HasOldKeyword(keyword);
            bool ini = toggle;

            GUIContent effectNameLabel = new GUIContent();
            effectNameLabel.tooltip = keyword + " (C#)";
            effectNameLabel.text = m_EffectCount + "." + inspector;
            toggle = EditorGUILayout.BeginToggleGroup(effectNameLabel, toggle);

            m_EffectCount++;
            if (ini != toggle)
            {
                Save();
            }
            if (toggle)
            {
                m_TargetMat.EnableKeyword("CHANGECOLOR_ON");
                EditorGUILayout.BeginVertical(m_PropertiesStyle);
                {
                    for (int i = 123; i < 127; i++)
                    {
                        DrawProperty(i);
                    }

                    DrawLine(Color.grey, 1, 3);
                    ini = HasOldKeyword("CHANGECOLOR2_ON");
                    bool toggle2 = ini;
                    toggle2 = EditorGUILayout.Toggle("Use Color 2", ini);
                    if (ini != toggle2)
                    {
                        Save();
                    }
                    if (toggle2)
                    {
                        m_TargetMat.EnableKeyword("CHANGECOLOR2_ON");
                        for (int i = 146; i < 149; i++)
                        {
                            DrawProperty(i);
                        }
                    }
                    else
                    {
                        m_TargetMat.DisableKeyword("CHANGECOLOR2_ON");
                    }

                    DrawLine(Color.grey, 1, 3);
                    ini = HasOldKeyword("CHANGECOLOR3_ON");
                    toggle2 = ini;
                    toggle2 = EditorGUILayout.Toggle("Use Color 3", toggle2);
                    if (ini != toggle2)
                    {
                        Save();
                    }
                    if (toggle2)
                    {
                        m_TargetMat.EnableKeyword("CHANGECOLOR3_ON");
                        for (int i = 149; i < 152; i++)
                        {
                            DrawProperty(i);
                        }
                    }
                    else
                    {
                        m_TargetMat.DisableKeyword("CHANGECOLOR3_ON");
                    }
                }
                EditorGUILayout.EndVertical();
            }
            else
            {
                m_TargetMat.DisableKeyword("CHANGECOLOR_ON");
            }

            EditorGUILayout.EndToggleGroup();
        }

        /// <summary>绘制灰度、亮度补偿、着色颜色和是否作用于描边的设置。</summary>
        void GreyScale(string inspector, string keyword)
        {
            bool toggle = HasOldKeyword(keyword);
            bool ini = toggle;

            GUIContent effectNameLabel = new GUIContent();
            effectNameLabel.tooltip = keyword + " (C#)";
            effectNameLabel.text = m_EffectCount + "." + inspector;
            toggle = EditorGUILayout.BeginToggleGroup(effectNameLabel, toggle);

            m_EffectCount++;
            if (ini != toggle)
            {
                Save();
            }
            if (toggle)
            {
                m_TargetMat.EnableKeyword("GREYSCALE_ON");
                EditorGUILayout.BeginVertical(m_PropertiesStyle);
                {
                    DrawProperty(54);
                    DrawProperty(56);
                    DrawProperty(55, true);
                    MaterialProperty greyScaleOut = m_MaterialProperties[55];
                    if (greyScaleOut.floatValue == 1)
                    {
                        m_TargetMat.EnableKeyword("GREYSCALEOUTLINE_ON");
                    }
                    else
                    {
                        m_TargetMat.DisableKeyword("GREYSCALEOUTLINE_ON");
                    }
                    DrawProperty(156);
                }
                EditorGUILayout.EndVertical();
            }
            else
            {
                m_TargetMat.DisableKeyword("GREYSCALE_ON");
            }

            EditorGUILayout.EndToggleGroup();
        }

        /// <summary>绘制色调分离及是否作用于描边的设置。</summary>
        void Posterize(string inspector, string keyword)
        {
            bool toggle = HasOldKeyword(keyword);
            bool ini = toggle;

            GUIContent effectNameLabel = new GUIContent();
            effectNameLabel.tooltip = keyword + " (C#)";
            effectNameLabel.text = m_EffectCount + "." + inspector;
            toggle = EditorGUILayout.BeginToggleGroup(effectNameLabel, toggle);

            m_EffectCount++;
            if (ini != toggle)
            {
                Save();
            }
            if (toggle)
            {
                m_TargetMat.EnableKeyword("POSTERIZE_ON");
                EditorGUILayout.BeginVertical(m_PropertiesStyle);
                {
                    DrawProperty(57);
                    DrawProperty(58);
                    DrawProperty(59, true);
                    MaterialProperty posterizeOut = m_MaterialProperties[59];
                    if (posterizeOut.floatValue == 1)
                    {
                        m_TargetMat.EnableKeyword("POSTERIZEOUTLINE_ON");
                    }
                    else
                    {
                        m_TargetMat.DisableKeyword("POSTERIZEOUTLINE_ON");
                    }
                }
                EditorGUILayout.EndVertical();
            }
            else
            {
                m_TargetMat.DisableKeyword("POSTERIZE_ON");
            }

            EditorGUILayout.EndToggleGroup();
        }

        /// <summary>绘制普通模糊和高清模糊设置。</summary>
        void Blur(string inspector, string keyword)
        {
            bool toggle = HasOldKeyword(keyword);
            bool ini = toggle;

            GUIContent effectNameLabel = new GUIContent();
            effectNameLabel.tooltip = keyword + " (C#)";
            effectNameLabel.text = m_EffectCount + "." + inspector;
            toggle = EditorGUILayout.BeginToggleGroup(effectNameLabel, toggle);

            m_EffectCount++;
            if (ini != toggle)
            {
                Save();
            }
            if (toggle)
            {
                m_TargetMat.EnableKeyword("BLUR_ON");
                EditorGUILayout.BeginVertical(m_PropertiesStyle);
                {
                    GUILayout.Label("This effect will not affect the outline", m_SmallLabelStyle);
                    DrawProperty(60);
                    DrawProperty(61, true);
                    MaterialProperty blurIsHd = m_MaterialProperties[61];
                    if (blurIsHd.floatValue == 1)
                    {
                        m_TargetMat.EnableKeyword("BLURISHD_ON");
                    }
                    else
                    {
                        m_TargetMat.DisableKeyword("BLURISHD_ON");
                    }
                }
                EditorGUILayout.EndVertical();
            }
            else
            {
                m_TargetMat.DisableKeyword("BLUR_ON");
            }

            EditorGUILayout.EndToggleGroup();
        }

        /// <summary>绘制风吹摆动及手动动画设置。</summary>
        void Grass(string inspector, string keyword)
        {
            bool toggle = HasOldKeyword(keyword);
            bool ini = toggle;

            GUIContent effectNameLabel = new GUIContent();
            effectNameLabel.tooltip = keyword + " (C#)";
            effectNameLabel.text = m_EffectCount + "." + inspector;
            toggle = EditorGUILayout.BeginToggleGroup(effectNameLabel, toggle);

            m_EffectCount++;
            if (ini != toggle)
            {
                Save();
            }
            if (toggle)
            {
                m_TargetMat.EnableKeyword("WIND_ON");
                EditorGUILayout.BeginVertical(m_PropertiesStyle);
                {
                    DrawProperty(90);
                    DrawProperty(91);
                    DrawProperty(145);
                    DrawProperty(92);
                    DrawProperty(93, true);
                    MaterialProperty grassManual = m_MaterialProperties[92];
                    if (grassManual.floatValue == 1)
                    {
                        m_TargetMat.EnableKeyword("MANUALWIND_ON");
                    }
                    else
                    {
                        m_TargetMat.DisableKeyword("MANUALWIND_ON");
                    }
                }
                EditorGUILayout.EndVertical();
            }
            else
            {
                m_TargetMat.DisableKeyword("WIND_ON");
            }

            EditorGUILayout.EndToggleGroup();
        }

        /// <summary>绘制内描边和仅内描边模式。</summary>
        void InnerOutline(string inspector, string keyword, int first, int last)
        {
            bool toggle = HasOldKeyword(keyword);
            bool ini = toggle;

            GUIContent effectNameLabel = new GUIContent();
            effectNameLabel.tooltip = keyword + " (C#)";
            effectNameLabel.text = m_EffectCount + "." + inspector;
            toggle = EditorGUILayout.BeginToggleGroup(effectNameLabel, toggle);

            m_EffectCount++;
            if (ini != toggle)
            {
                Save();
            }
            if (toggle)
            {
                m_TargetMat.EnableKeyword(keyword);
                if (first > 0)
                {
                    EditorGUILayout.BeginVertical(m_PropertiesStyle);
                    {
                        for (int i = first; i <= last; i++)
                        {
                            DrawProperty(i);
                        }

                        EditorGUILayout.Separator();
                        DrawProperty(72, true);
                        MaterialProperty onlyInOutline = m_MaterialProperties[72];
                        if (onlyInOutline.floatValue == 1)
                        {
                            m_TargetMat.EnableKeyword("ONLYINNEROUTLINE_ON");
                        }
                        else
                        {
                            m_TargetMat.DisableKeyword("ONLYINNEROUTLINE_ON");
                        }
                    }
                    EditorGUILayout.EndVertical();
                }
            }
            else
            {
                m_TargetMat.DisableKeyword(keyword);
            }

            EditorGUILayout.EndToggleGroup();
        }

        /// <summary>绘制线性、双色和径向渐变设置。</summary>
        void Gradient(string inspector, string keyword)
        {
            bool toggle = HasOldKeyword(keyword);
            bool ini = toggle;

            GUIContent effectNameLabel = new GUIContent();
            effectNameLabel.tooltip = keyword + " (C#)";
            effectNameLabel.text = m_EffectCount + "." + inspector;
            toggle = EditorGUILayout.BeginToggleGroup(effectNameLabel, toggle);

            m_EffectCount++;
            if (ini != toggle)
            {
                Save();
            }
            if (toggle)
            {
                m_TargetMat.EnableKeyword(keyword);

                EditorGUILayout.BeginVertical(m_PropertiesStyle);
                {
                    DrawProperty(143, true);
                    MaterialProperty gradIsRadial = m_MaterialProperties[143];
                    if (gradIsRadial.floatValue == 1)
                    {
                        m_TargetMat.EnableKeyword("RADIALGRADIENT_ON");
                        DrawProperty(31);
                        DrawProperty(32);
                        DrawProperty(34);
                        DrawProperty(141);
                    }
                    else
                    {
                        m_TargetMat.DisableKeyword("RADIALGRADIENT_ON");
                        bool simpleGradient = HasOldKeyword("GRADIENT2COL_ON");
                        bool simpleGradToggle = EditorGUILayout.Toggle("2 Color Gradient?", simpleGradient);
                        bool shouldDisableSimpleGradient = simpleGradient && !simpleGradToggle;
                        bool shouldEnableSimpleGradient = !simpleGradient && simpleGradToggle;

                        if (shouldDisableSimpleGradient)
                        {
                            m_TargetMat.DisableKeyword("GRADIENT2COL_ON");
                        }
                        else if (shouldEnableSimpleGradient)
                        {
                            m_TargetMat.EnableKeyword("GRADIENT2COL_ON");
                        }
                        DrawProperty(31);
                        DrawProperty(32);
                        if (!simpleGradToggle)
                        {
                            DrawProperty(33);
                        }
                        DrawProperty(34);
                        if (!simpleGradToggle)
                        {
                            DrawProperty(35);
                        }
                        if (!simpleGradToggle)
                        {
                            DrawProperty(141);
                        }
                        DrawProperty(142);
                    }
                }
                EditorGUILayout.EndVertical();
            }
            else
            {
                m_TargetMat.DisableKeyword(keyword);
            }

            EditorGUILayout.EndToggleGroup();
        }

        /// <summary>绘制叠加贴图及其加色、乘色模式。</summary>
        void Overlay(string inspector, string keyword)
        {
            bool toggle = HasOldKeyword(keyword);
            bool ini = toggle;

            GUIContent effectNameLabel = new GUIContent();
            effectNameLabel.tooltip = keyword + " (C#)";
            effectNameLabel.text = m_EffectCount + "." + inspector;
            toggle = EditorGUILayout.BeginToggleGroup(effectNameLabel, toggle);

            m_EffectCount++;
            if (ini != toggle)
            {
                Save();
            }
            if (toggle)
            {
                m_TargetMat.EnableKeyword(keyword);
                EditorGUILayout.BeginVertical(m_PropertiesStyle);
                {
                    bool multModeOn = HasOldKeyword("OVERLAYMULT_ON");
                    bool isMultMode = multModeOn;
                    isMultMode = GUILayout.Toggle(isMultMode, new GUIContent("Is overlay multiplicative?"));
                    if (multModeOn != isMultMode)
                    {
                        Save();
                        if (isMultMode)
                        {
                            multModeOn = true;
                            m_TargetMat.EnableKeyword("OVERLAYMULT_ON");
                        }
                        else
                        {
                            m_TargetMat.DisableKeyword("OVERLAYMULT_ON");
                        }
                    }

                    if (multModeOn)
                    {
                        GUILayout.Label("Overlay is set to multiplicative mode", m_SmallLabelStyle);
                    }
                    else
                    {
                        GUILayout.Label("Overlay is set to additive mode", m_SmallLabelStyle);
                    }

                    for (int i = 160; i <= 163; i++)
                    {
                        DrawProperty(i);
                    }
                    for (int i = 170; i <= 171; i++)
                    {
                        DrawProperty(i);
                    }
                }
                EditorGUILayout.EndVertical();
            }
            else
            {
                m_TargetMat.DisableKeyword(keyword);
            }

            EditorGUILayout.EndToggleGroup();
        }

        /// <summary>按固定属性下标绘制单个属性，并提供重置按钮。</summary>
        void DrawProperty(int index, bool noReset = false)
        {
            MaterialProperty targetProperty = m_MaterialProperties[index];

            EditorGUILayout.BeginHorizontal();
            {
                GUIContent propertyLabel = new GUIContent();
                propertyLabel.text = targetProperty.displayName;
                propertyLabel.tooltip = targetProperty.name + " (C#)";

                m_MaterialEditor.ShaderProperty(targetProperty, propertyLabel);

                if (!noReset)
                {
                    GUIContent resetButtonLabel = new GUIContent();
                    resetButtonLabel.text = "R";
                    resetButtonLabel.tooltip = "Resets to default value";
                    bool shouldResetProperty = GUILayout.Button(
                        resetButtonLabel,
                        GUILayout.Width(20));
                    if (shouldResetProperty)
                    {
                        ResetProperty(targetProperty);
                    }
                }
            }
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>从初始材质副本恢复单个属性的默认值。</summary>
        void ResetProperty(MaterialProperty targetProperty)
        {
            if (m_OriginalMaterialCopy == null)
            {
                m_OriginalMaterialCopy = new Material(m_TargetMat.shader);
            }

            MaterialProperty.PropType propertyType = targetProperty.type;
            bool isFloatOrRangeProperty =
                propertyType == MaterialProperty.PropType.Float ||
                propertyType == MaterialProperty.PropType.Range;

            if (isFloatOrRangeProperty)
            {
                targetProperty.floatValue = m_OriginalMaterialCopy.GetFloat(targetProperty.name);
            }
            else if (propertyType == MaterialProperty.PropType.Vector)
            {
                targetProperty.vectorValue = m_OriginalMaterialCopy.GetVector(targetProperty.name);
            }
            else if (propertyType == MaterialProperty.PropType.Color)
            {
                targetProperty.colorValue = m_OriginalMaterialCopy.GetColor(targetProperty.name);
            }
            else if (propertyType == MaterialProperty.PropType.Texture)
            {
                targetProperty.textureValue = m_OriginalMaterialCopy.GetTexture(targetProperty.name);
            }
            else if (propertyType == MaterialProperty.PropType.Int)
            {
                targetProperty.intValue = m_OriginalMaterialCopy.GetInt(targetProperty.name);
            }
        }

        /// <summary>绘制效果子关键字开关并同步材质关键字。</summary>
        bool DrawEffectSubKeywordToggle(string inspector, string keyword)
        {
            GUIContent propertyLabel = new GUIContent();
            propertyLabel.text = inspector;
            propertyLabel.tooltip = keyword + " (C#)";

            bool ini = HasOldKeyword(keyword);
            bool toggle = ini;
            toggle = GUILayout.Toggle(toggle, propertyLabel);
            if (ini != toggle)
            {
                if (toggle)
                {
                    m_TargetMat.EnableKeyword(keyword);
                }
                else
                {
                    m_TargetMat.DisableKeyword(keyword);
                }
            }

            return toggle;
        }

        /// <summary>标记当前材质与场景为已修改。</summary>
        void Save()
        {
            if (!Application.isPlaying)
            {
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            }
            EditorUtility.SetDirty(m_TargetMat);
        }

        /// <summary>绘制面板分组分隔线。</summary>
        void DrawLine(Color color, int thickness = 2, int padding = 10)
        {
            Rect r = EditorGUILayout.GetControlRect(GUILayout.Height(padding + thickness));
            r.height = thickness;
            r.y += (padding / 2);
            r.x -= 2;
            r.width += 6;
            EditorGUI.DrawRect(r, color);
        }
    }
}

#endif
