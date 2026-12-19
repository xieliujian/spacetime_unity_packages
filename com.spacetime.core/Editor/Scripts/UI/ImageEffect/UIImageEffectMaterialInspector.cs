#if UNITY_EDITOR

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace ST.Core.Editor.UI
{
    /// <summary>UIImageEffect 材质面板，负责通用配置、高级渲染配置与折叠状态。</summary>
    [CanEditMultipleObjects]
    public partial class UIImageEffectMaterialInspector : ShaderGUI
    {
        /// <summary>当前正在编辑的材质。</summary>
        Material m_TargetMat;

        /// <summary>当前源混合模式。</summary>
        BlendMode m_SrcMode;

        /// <summary>当前目标混合模式。</summary>
        BlendMode m_DstMode;

        /// <summary>当前深度测试模式。</summary>
        CompareFunction m_ZTestMode = CompareFunction.LessEqual;

        /// <summary>当前剔除模式。</summary>
        CullMode m_CullMode;

        /// <summary>普通属性区域样式。</summary>
        GUIStyle m_PropertiesStyle;

        /// <summary>大标题样式。</summary>
        GUIStyle m_BigLabelStyle;

        /// <summary>说明文字样式。</summary>
        GUIStyle m_SmallLabelStyle;

        /// <summary>折叠按钮样式。</summary>
        GUIStyle m_ToggleButtonStyle;

        /// <summary>大标题字号。</summary>
        const int BIG_FONT_SIZE = 16;

        /// <summary>说明文字字号。</summary>
        const int SMALL_FONT_SIZE = 11;

        /// <summary>打开面板时材质已有的关键字。</summary>
        string[] m_OldKeywords;

        /// <summary>面板中第 N 个效果的显示序号。</summary>
        int m_EffectCount = 1;

        /// <summary>用于重置属性值的材质副本。</summary>
        Material m_OriginalMaterialCopy;

        /// <summary>Unity 当前材质编辑器。</summary>
        MaterialEditor m_MaterialEditor;

        /// <summary>当前 Shader 的全部属性。</summary>
        MaterialProperty[] m_MaterialProperties;

        /// <summary>三个折叠区的位掩码。</summary>
        readonly uint[] m_MaterialDrawers = new uint[] { 1, 2, 4 };

        /// <summary>三个折叠区当前是否展开。</summary>
        bool[] m_EnabledDrawers;

        /// <summary>高级配置折叠区掩码。</summary>
        const uint ADVANCED_CONFIG_DRAWER = 0;

        /// <summary>颜色效果折叠区掩码。</summary>
        const uint COLOR_FX_SHAPE_DRAWER = 1;

        /// <summary>UV 效果折叠区掩码。</summary>
        const uint UV_FX_SHAPE_DRAWER = 2;

        /// <summary>绘制材质面板，按固定顺序展示通用属性、颜色效果和 UV 效果。</summary>
        public override void OnGUI(MaterialEditor materialEditor, MaterialProperty[] properties)
        {
            m_MaterialEditor = materialEditor;
            m_MaterialProperties = properties;
            m_TargetMat = materialEditor.target as Material;
            m_EffectCount = 1;
            m_OldKeywords = m_TargetMat.shaderKeywords;
            m_PropertiesStyle = new GUIStyle(EditorStyles.helpBox);
            m_PropertiesStyle.margin = new RectOffset(0, 0, 0, 0);
            m_BigLabelStyle = new GUIStyle(EditorStyles.boldLabel);
            m_BigLabelStyle.fontSize = BIG_FONT_SIZE;
            m_SmallLabelStyle = new GUIStyle(EditorStyles.boldLabel);
            m_SmallLabelStyle.fontSize = SMALL_FONT_SIZE;
            m_ToggleButtonStyle = new GUIStyle(GUI.skin.button)
            {
                alignment = TextAnchor.MiddleCenter,
                richText = true,
            };

            m_EnabledDrawers = new bool[m_MaterialDrawers.Length];
            uint iniDrawers = (uint)ShaderGUI.FindProperty("_EditorDrawers", m_MaterialProperties).floatValue;
            for (int i = 0; i < m_MaterialDrawers.Length; i++)
            {
                m_EnabledDrawers[i] = (m_MaterialDrawers[i] & iniDrawers) > 0;
            }

            GUILayout.Label("General Properties", m_BigLabelStyle);
            DrawProperty(0);
            DrawProperty(1);
            DrawProperty(2);

            GUIContent advancedConfigLabel =
                new GUIContent("<size=12>Show Advanced Configuration</size>");
            bool showAdvancedConfig = GUILayout.Toggle(
                m_EnabledDrawers[ADVANCED_CONFIG_DRAWER],
                advancedConfigLabel,
                m_ToggleButtonStyle);
            m_EnabledDrawers[ADVANCED_CONFIG_DRAWER] = showAdvancedConfig;

            if (m_EnabledDrawers[ADVANCED_CONFIG_DRAWER])
            {
                DrawAdvancedConfiguration(materialEditor);
            }

            EditorGUILayout.Separator();
            DrawLine(Color.grey, 1, 3);
            GUILayout.Label("Color Effects", m_BigLabelStyle);

            GUIContent colorEffectsLabel = new GUIContent("Show Color Effects");
            bool showColorEffects = GUILayout.Toggle(
                m_EnabledDrawers[COLOR_FX_SHAPE_DRAWER],
                colorEffectsLabel,
                m_ToggleButtonStyle);
            m_EnabledDrawers[COLOR_FX_SHAPE_DRAWER] = showColorEffects;

            if (m_EnabledDrawers[COLOR_FX_SHAPE_DRAWER])
            {
                DrawColorEffects();
            }

            DrawLine(Color.grey, 1, 3);
            GUILayout.Label("UV Effects", m_BigLabelStyle);

            GUIContent uvEffectsLabel = new GUIContent("Show Alpha Effects");
            bool showUvEffects = GUILayout.Toggle(
                m_EnabledDrawers[UV_FX_SHAPE_DRAWER],
                uvEffectsLabel,
                m_ToggleButtonStyle);
            m_EnabledDrawers[UV_FX_SHAPE_DRAWER] = showUvEffects;

            if (m_EnabledDrawers[UV_FX_SHAPE_DRAWER])
            {
                DrawUvEffects();
            }

            SetAndSaveEnabledDrawers(iniDrawers);
        }

        /// <summary>绘制混合、剔除、深度、雾、Billboard 与材质渲染配置。</summary>
        /// <param name="materialEditor">当前材质编辑器。</param>
        void DrawAdvancedConfiguration(MaterialEditor materialEditor)
        {
            EditorGUILayout.BeginVertical(m_PropertiesStyle);
            Blending();
            DrawLine(Color.grey, 1, 3);
            Culling();
            DrawLine(Color.grey, 1, 3);
            ZTest();
            DrawLine(Color.grey, 1, 3);
            ZWrite();
            DrawLine(Color.grey, 1, 3);
            Billboard("Billboard active", "BILBOARD_ON");
            DrawLine(Color.grey, 1, 3);
            SpriteAtlas("Sprite inside an atlas?", "ATLAS_ON");
            DrawLine(Color.grey, 1, 3);
            materialEditor.EnableInstancingField();
            DrawLine(Color.grey, 1, 3);
            materialEditor.RenderQueueField();
            EditorGUILayout.EndVertical();
        }

        /// <summary>绘制 28 项颜色、轮廓、模糊和透明度效果入口。</summary>
        void DrawColorEffects()
        {
            Glow("Glow", "GLOW_ON");
            GenericEffect("Fade", "FADE_ON", 7, 13);
            Outline("Outline", "OUTBASE_ON");
            GenericEffect(
                "Alpha Outline",
                "ALPHAOUTLINE_ON",
                26,
                30,
                true,
                "A more performant but less flexible outline");
            InnerOutline("Inner Outline", "INNEROUTLINE_ON", 66, 69);
            Gradient("Gradient & Radial Gradient", "GRADIENT_ON");
            GenericEffect(
                "Color Swap",
                "COLORSWAP_ON",
                36,
                42,
                true,
                "You will need a mask texture (see Documentation)",
                new int[] { 154 });
            GenericEffect("Hue Shift", "HSV_ON", 43, 45);
            ColorChange("Change 1 Color", "CHANGECOLOR_ON");
            ColorRamp("Color Ramp", "COLORRAMP_ON");
            GenericEffect("Hit Effect", "HITEFFECT_ON", 46, 48);
            GenericEffect("Negative", "NEGATIVE_ON", 49, 49);
            GenericEffect("Pixelate", "PIXELATE_ON", 50, 50, true, "Looks bad with distorition effects");
            GreyScale("GreyScale", "GREYSCALE_ON");
            Posterize("Posterize", "POSTERIZE_ON");
            Blur("Blur", "BLUR_ON");
            GenericEffect("Motion Blur", "MOTIONBLUR_ON", 62, 63);
            GenericEffect(
                "Ghost",
                "GHOST_ON",
                64,
                65,
                true,
                "This effect will not affect the outline",
                new int[] { 157 });
            GenericEffect("Hologram", "HOLOGRAM_ON", 73, 77, true, null, new int[] { 140, 158 });
            GenericEffect("Chromatic Aberration", "CHROMABERR_ON", 78, 79);
            GenericEffect("Glitch", "GLITCH_ON", 80, 80, true, null, new int[] { 139 });
            GenericEffect("Flicker", "FLICKER_ON", 81, 83);
            GenericEffect("Shadow", "SHADOW_ON", 84, 87);
            GenericEffect("Shine", "SHINE_ON", 133, 138);
            GenericEffect("Contrast & Brightness", "CONTRAST_ON", 152, 153);
            Overlay("Overlay Texture", "OVERLAY_ON");
            GenericEffect("Alpha Cutoff", "ALPHACUTOFF_ON", 70, 70);
            GenericEffect("Alpha Round", "ALPHAROUND_ON", 144, 144);
        }

        /// <summary>绘制 18 项 UV、变形和抖动效果入口。</summary>
        void DrawUvEffects()
        {
            GenericEffect("Hand Drawn", "DOODLE_ON", 88, 89);
            Grass("Grass Movement / Wind", "WIND_ON");
            GenericEffect("Wave", "WAVEUV_ON", 94, 98);
            GenericEffect("Round Wave", "ROUNDWAVEUV_ON", 127, 128);
            GenericEffect(
                "Rect Size (Enable wireframe to see result)",
                "RECTSIZE_ON",
                99,
                99,
                true,
                "Only on single sprites spritesheets NOT supported");
            GenericEffect("Offset", "OFFSETUV_ON", 100, 101);
            GenericEffect("Clipping / Fill Amount", "CLIPPING_ON", 102, 105);
            GenericEffect("Radial Clipping / Radial Fill", "RADIALCLIPPING_ON", 164, 166);
            GenericEffect("Texture Scroll", "TEXTURESCROLL_ON", 106, 107, true, "Set Texture Wrap Mode to Repeat");
            GenericEffect("Zoom", "ZOOMUV_ON", 108, 108);
            GenericEffect("Distortion", "DISTORT_ON", 109, 112);
            GenericEffect("Warp Distortion", "WARP_ON", 167, 169);
            GenericEffect("Twist", "TWISTUV_ON", 113, 116);
            GenericEffect(
                "Rotate",
                "ROTATEUV_ON",
                117,
                117,
                true,
                "_Tip_ Use Clipping effect to avoid possible undesired parts");
            GenericEffect("Polar Coordinates (Tile texture for good results)", "POLARUV_ON", -1, -1);
            GenericEffect("Fish Eye", "FISHEYE_ON", 118, 118);
            GenericEffect("Pinch", "PINCH_ON", 119, 119);
            GenericEffect("Shake", "SHAKEUV_ON", 120, 122);
        }

        /// <summary>判断面板打开时材质是否已启用指定关键字。</summary>
        /// <param name="keyword">待检查的 Shader 关键字。</param>
        /// <returns>关键字存在时返回 true。</returns>
        bool HasOldKeyword(string keyword)
        {
            int keywordIndex = System.Array.IndexOf(m_OldKeywords, keyword);
            bool hasKeyword = keywordIndex >= 0;
            return hasKeyword;
        }

        /// <summary>把三个折叠区的展开状态写回材质属性。</summary>
        void SetAndSaveEnabledDrawers(uint iniDrawers)
        {
            uint currDrawers = 0;
            for (int i = 0; i < m_EnabledDrawers.Length; i++)
            {
                if (m_EnabledDrawers[i])
                {
                    currDrawers |= m_MaterialDrawers[i];
                }
            }

            if (iniDrawers != currDrawers)
            {
                ShaderGUI.FindProperty("_EditorDrawers", m_MaterialProperties).floatValue = currDrawers;
            }
        }

        /// <summary>绘制混合模式和 Alpha 预乘设置。</summary>
        void Blending()
        {
            MaterialProperty sourceProperty =
                ShaderGUI.FindProperty("_MySrcMode", m_MaterialProperties);
            MaterialProperty destinationProperty =
                ShaderGUI.FindProperty("_MyDstMode", m_MaterialProperties);
            bool isBlendMissing = sourceProperty.floatValue == 0 && destinationProperty.floatValue == 0;

            if (isBlendMissing)
            {
                sourceProperty.floatValue = 5;
                destinationProperty.floatValue = 10;
            }

            GUILayout.Label("Look for 'ShaderLab: Blending' if you don't know what this is",
                m_SmallLabelStyle);
            bool shouldResetBlending = GUILayout.Button("Back To Default Blending");
            if (shouldResetBlending)
            {
                sourceProperty.floatValue = 5;
                destinationProperty.floatValue = 10;
                m_TargetMat.DisableKeyword("PREMULTIPLYALPHA_ON");
            }

            m_SrcMode = (BlendMode)sourceProperty.floatValue;
            m_DstMode = (BlendMode)destinationProperty.floatValue;
            m_SrcMode = (BlendMode)EditorGUILayout.EnumPopup("SrcMode", m_SrcMode);
            m_DstMode = (BlendMode)EditorGUILayout.EnumPopup("DstMode", m_DstMode);
            sourceProperty.floatValue = (float)m_SrcMode;
            destinationProperty.floatValue = (float)m_DstMode;

            bool isPremultiplied = HasOldKeyword("PREMULTIPLYALPHA_ON");
            bool shouldPremultiply = EditorGUILayout.Toggle("Premultiply Alpha?", isPremultiplied);
            if (isPremultiplied != shouldPremultiply)
            {
                Save();
            }

            if (shouldPremultiply)
            {
                m_TargetMat.EnableKeyword("PREMULTIPLYALPHA_ON");
            }
            else
            {
                m_TargetMat.DisableKeyword("PREMULTIPLYALPHA_ON");
            }
        }

        /// <summary>绘制 Billboard 开关及双轴控制。</summary>
        void Billboard(string inspector, string keyword)
        {
            bool toggle = HasOldKeyword(keyword);
            bool ini = toggle;

            GUIContent effectNameLabel = new GUIContent();
            effectNameLabel.tooltip = keyword + " (C#)";
            effectNameLabel.text = inspector;
            toggle = GUILayout.Toggle(toggle, effectNameLabel);

            if (ini != toggle)
            {
                Save();
            }
            if (toggle)
            {
                m_TargetMat.EnableKeyword(keyword);
                GUILayout.Label("Don't use this feature on UI elements!", m_SmallLabelStyle);
                DrawProperty(129, true);
                MaterialProperty billboardY = m_MaterialProperties[129];
                if (billboardY.floatValue == 1)
                {
                    m_TargetMat.EnableKeyword("BILBOARDY_ON");
                }
                else
                {
                    m_TargetMat.DisableKeyword("BILBOARDY_ON");
                }
            }
            else
            {
                m_TargetMat.DisableKeyword(keyword);
            }
        }

        /// <summary>绘制深度写入开关。</summary>
        void ZWrite()
        {
            MaterialProperty zWrite = ShaderGUI.FindProperty("_ZWrite", m_MaterialProperties);
            bool toggle = zWrite.floatValue > 0.9f;
            EditorGUILayout.BeginHorizontal();
            {
                float tempValue = zWrite.floatValue;
                toggle = GUILayout.Toggle(toggle, new GUIContent("Enable Z Write"));
                if (toggle)
                {
                    zWrite.floatValue = 1.0f;
                }
                else
                {
                    zWrite.floatValue = 0.0f;
                }
                bool shouldSave = tempValue != zWrite.floatValue && !Application.isPlaying;

                if (shouldSave)
                {
                    Save();
                }
            }
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>绘制深度测试模式。</summary>
        void ZTest()
        {
            MaterialProperty zTestM = ShaderGUI.FindProperty("_ZTestMode", m_MaterialProperties);
            float tempValue = zTestM.floatValue;
            m_ZTestMode = (CompareFunction)zTestM.floatValue;
            m_ZTestMode = (CompareFunction)EditorGUILayout.EnumPopup("Z TestMode", m_ZTestMode);
            zTestM.floatValue = (float)m_ZTestMode;
            bool shouldSave = tempValue != zTestM.floatValue && !Application.isPlaying;

            if (shouldSave)
            {
                Save();
            }
        }

        /// <summary>绘制几何剔除模式。</summary>
        void Culling()
        {
            MaterialProperty cullO = ShaderGUI.FindProperty("_CullingOption", m_MaterialProperties);
            float tempValue = cullO.floatValue;
            m_CullMode = (CullMode)cullO.floatValue;
            m_CullMode = (CullMode)EditorGUILayout.EnumPopup("Culling Mode", m_CullMode);
            cullO.floatValue = (float)m_CullMode;
            bool shouldSave = tempValue != cullO.floatValue && !Application.isPlaying;

            if (shouldSave)
            {
                Save();
            }
        }

        /// <summary>绘制图集 UV 开关和组件使用提示。</summary>
        void SpriteAtlas(string inspector, string keyword)
        {
            bool toggle = HasOldKeyword(keyword);
            bool ini = toggle;
            toggle = GUILayout.Toggle(toggle, inspector);
            if (ini != toggle)
            {
                Save();
            }
            if (toggle)
            {
                m_TargetMat.EnableKeyword(keyword);
                EditorGUILayout.BeginVertical(m_PropertiesStyle);
                {
                    GUILayout.Label("Make sure SpriteAtlasUV component is added \n " +
                                    "*Check documentation if unsure what this does or how it works", m_SmallLabelStyle);
                }
                EditorGUILayout.EndVertical();
            }
            else
            {
                m_TargetMat.DisableKeyword(keyword);
            }
        }
    }
}

#endif
