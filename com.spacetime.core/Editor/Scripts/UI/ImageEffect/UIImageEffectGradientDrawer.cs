#if UNITY_EDITOR

using System;
using ST.Core.Logging;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ST.Core.Editor.UI
{
    /// <summary>UIImageEffect 可编辑渐变纹理绘制器，把渐变序列化到材质子资源中。</summary>
    public class UIImageEffectGradientDrawer : MaterialPropertyDrawer
    {
        /// <summary>生成的渐变纹理宽度。</summary>
        int m_Resolution;

        /// <summary>当前材质关联的渐变纹理子资源。</summary>
        Texture2D m_TextureAsset;

        /// <summary>创建默认宽度为 64 的渐变绘制器。</summary>
        public UIImageEffectGradientDrawer()
        {
            m_Resolution = 64;
        }

        /// <summary>按 Shader 属性参数创建指定宽度的渐变绘制器。</summary>
        /// <param name="resolution">渐变纹理宽度。</param>
        public UIImageEffectGradientDrawer(float resolution)
        {
            m_Resolution = (int)resolution;
        }

        /// <summary>判断材质属性是否适合绘制为渐变纹理。</summary>
        /// <param name="property">待检查的材质属性。</param>
        /// <returns>属性类型为 Texture 时返回 true。</returns>
        static bool IsPropertyTypeSuitable(MaterialProperty property)
        {
            bool isTextureProperty = property.type == MaterialProperty.PropType.Texture;
            return isTextureProperty;
        }

        /// <summary>返回当前版本生成的渐变子资源名称前缀。</summary>
        /// <param name="property">渐变材质属性。</param>
        /// <returns>当前版本的子资源名称前缀。</returns>
        static string GetTextureName(MaterialProperty property)
        {
            string textureName = $"z{property.name}Tex";
            return textureName;
        }

        /// <summary>返回旧版本渐变子资源名称前缀，用于兼容已有材质。</summary>
        /// <param name="property">渐变材质属性。</param>
        /// <returns>旧版本子资源名称前缀。</returns>
        static string GetOldTextureName(MaterialProperty property)
        {
            string textureName = $"{property.name}Tex";
            return textureName;
        }

        /// <summary>在材质面板中绘制渐变，并把更新结果写入材质子资源。</summary>
        /// <param name="position">绘制区域。</param>
        /// <param name="property">当前材质属性。</param>
        /// <param name="label">属性显示标签。</param>
        /// <param name="editor">当前材质编辑器。</param>
        public override void OnGUI(Rect position, MaterialProperty property, GUIContent label,
            MaterialEditor editor)
        {
            bool isPropertySuitable = IsPropertyTypeSuitable(property);
            if (!isPropertySuitable)
            {
                string helpText = $"[UIImageEffectGradient] 只能用于贴图属性：{property.name}";
                EditorGUI.HelpBox(position, helpText, MessageType.Error);
                return;
            }

            bool hasFirstTarget = property.targets.Length > 0;
            Object firstTarget = null;
            if (hasFirstTarget)
            {
                firstTarget = property.targets[0];
            }

            bool isMaterialAsset = firstTarget != null && AssetDatabase.Contains(firstTarget);

            if (!isMaterialAsset)
            {
                EditorGUI.HelpBox(position,
                    "请先把材质保存到 Assets 目录，或改用普通 Color Ramp 贴图", MessageType.Error);
                return;
            }

            string textureName = GetTextureName(property);
            string oldTextureName = GetOldTextureName(property);
            Gradient currentGradient = null;
            bool isSingleTarget = property.targets.Length == 1;
            if (isSingleTarget)
            {
                Material targetMaterial = (Material)property.targets[0];
                string assetPath = AssetDatabase.GetAssetPath(targetMaterial);
                m_TextureAsset = GetTexture(assetPath, textureName, oldTextureName);
                bool hasTextureAsset = m_TextureAsset != null;
                if (hasTextureAsset)
                {
                    currentGradient = DecodeGradient(property, m_TextureAsset.name);
                }

                bool isGradientMissing = currentGradient == null;
                if (isGradientMissing)
                {
                    currentGradient = new Gradient();
                }

                EditorGUI.showMixedValue = false;
            }
            else
            {
                EditorGUI.showMixedValue = true;
            }

            using (EditorGUI.ChangeCheckScope changeScope = new EditorGUI.ChangeCheckScope())
            {
                currentGradient = EditorGUILayout.GradientField(label, currentGradient,
                    GUILayout.Height(15));
                bool isGradientChanged = changeScope.changed;
                if (isGradientChanged)
                {
                    BakeChangedGradient(property, currentGradient, textureName, oldTextureName);
                }
            }

            EditorGUI.showMixedValue = false;
        }

        /// <summary>把渐变变化同步到所有选中的材质及其渐变子资源。</summary>
        /// <param name="property">当前渐变属性。</param>
        /// <param name="gradient">修改后的渐变。</param>
        /// <param name="textureName">新版本子资源名称前缀。</param>
        /// <param name="oldTextureName">旧版本子资源名称前缀。</param>
        void BakeChangedGradient(MaterialProperty property, Gradient gradient,
            string textureName, string oldTextureName)
        {
            string encodedGradient = EncodeGradient(gradient);
            string fullAssetName = textureName + encodedGradient;
            for (int i = 0; i < property.targets.Length; ++i)
            {
                Object target = property.targets[i];
                bool isTargetAsset = AssetDatabase.Contains(target);
                if (!isTargetAsset)
                {
                    continue;
                }

                string assetPath = AssetDatabase.GetAssetPath(target);
                Texture2D textureAsset = GetTexture(assetPath, textureName, oldTextureName);
                Undo.RecordObject(textureAsset, "Change Material Gradient");
                textureAsset.name = fullAssetName;
                BakeGradient(gradient, textureAsset);
                EditorUtility.SetDirty(textureAsset);

                Material material = (Material)target;
                material.SetTexture(property.name, textureAsset);
            }
        }

        /// <summary>获取或创建指定材质内保存的渐变纹理，并校正分辨率。</summary>
        /// <param name="assetPath">材质资源路径。</param>
        /// <param name="textureName">新版本子资源名称前缀。</param>
        /// <param name="possibleOldName">旧版本子资源名称前缀。</param>
        /// <returns>可用的渐变纹理子资源。</returns>
        Texture2D GetTexture(string assetPath, string textureName, string possibleOldName)
        {
            m_TextureAsset = GetTextureAsset(assetPath, textureName);
            bool isCurrentTextureMissing = m_TextureAsset == null;
            if (isCurrentTextureMissing)
            {
                m_TextureAsset = GetTextureAsset(assetPath, possibleOldName);
                bool hasOldTexture = m_TextureAsset != null;
                if (hasOldTexture)
                {
                    m_TextureAsset.name = m_TextureAsset.name.Replace(possibleOldName, textureName);
                    EditorUtility.SetDirty(m_TextureAsset);
                }
            }

            bool isTextureStillMissing = m_TextureAsset == null;
            if (isTextureStillMissing)
            {
                CreateTexture(assetPath, textureName);
            }

            bool isResolutionMismatch = m_TextureAsset.width != m_Resolution;
            if (isResolutionMismatch)
            {
                ResizeTexture(m_TextureAsset, m_Resolution, 1);
                EditorUtility.SetDirty(m_TextureAsset);
                AssetDatabase.SaveAssets();
            }

            return m_TextureAsset;
        }

        /// <summary>调整渐变纹理分辨率，Unity 2022 直接调用 Reinitialize。</summary>
        /// <param name="texture">待调整的纹理。</param>
        /// <param name="width">目标宽度。</param>
        /// <param name="height">目标高度。</param>
        static void ResizeTexture(Texture2D texture, int width, int height)
        {
            texture.Reinitialize(width, height);
        }

        /// <summary>在材质资源中创建一张一像素高的渐变纹理子资源。</summary>
        /// <param name="assetPath">材质资源路径。</param>
        /// <param name="textureName">子资源初始名称。</param>
        void CreateTexture(string assetPath, string textureName)
        {
            m_TextureAsset = new Texture2D(m_Resolution, 1, TextureFormat.RGBA32, false);
            m_TextureAsset.wrapMode = TextureWrapMode.Clamp;
            m_TextureAsset.filterMode = FilterMode.Bilinear;
            m_TextureAsset.name = textureName;
            AssetDatabase.AddObjectToAsset(m_TextureAsset, assetPath);
            AssetDatabase.Refresh();
        }

        /// <summary>把渐变序列化为 JSON 字符串。</summary>
        /// <param name="gradient">待序列化渐变。</param>
        /// <returns>可附加到子资源名称的 JSON 字符串。</returns>
        static string EncodeGradient(Gradient gradient)
        {
            string encodedGradient = null;
            bool isGradientNull = gradient == null;
            if (!isGradientNull)
            {
                GradientRepresentation representation = new GradientRepresentation(gradient);
                encodedGradient = JsonUtility.ToJson(representation);
            }

            return encodedGradient;
        }

        /// <summary>从旧子资源名称尾部解析渐变 JSON。</summary>
        /// <param name="property">当前渐变属性。</param>
        /// <param name="resourceName">子资源完整名称。</param>
        /// <returns>解析成功的渐变，格式不兼容时返回 null。</returns>
        static Gradient DecodeGradient(MaterialProperty property, string resourceName)
        {
            string textureName = GetTextureName(property);
            string json = resourceName.Substring(textureName.Length);
            Gradient decodedGradient = null;
            try
            {
                GradientRepresentation representation =
                    JsonUtility.FromJson<GradientRepresentation>(json);
                decodedGradient = representation.ToGradient();
            }
            catch (Exception exception)
            {
                STLogger.LogWarningF(
                    "[UIImageEffectGradient] 渐变资源 {0} 解析失败：{1}",
                    resourceName,
                    exception.Message);
            }

            return decodedGradient;
        }

        /// <summary>在材质子资源中按名称前缀查找渐变纹理。</summary>
        /// <param name="assetPath">材质资源路径。</param>
        /// <param name="textureNamePrefix">子资源名称前缀。</param>
        /// <returns>匹配的渐变纹理，不存在时返回 null。</returns>
        static Texture2D GetTextureAsset(string assetPath, string textureNamePrefix)
        {
            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            Texture2D matchedTexture = null;
            for (int i = 0; i < subAssets.Length; ++i)
            {
                Object asset = subAssets[i];
                bool hasAsset = asset != null;
                if (!hasAsset)
                {
                    // 跳过资源加载产生的空占位，避免读取子资源名称时抛出异常。
                    continue;
                }

                bool isNameMatch = asset.name.StartsWith(textureNamePrefix, StringComparison.Ordinal);
                Texture2D textureAsset = asset as Texture2D;
                bool isTextureMatch = isNameMatch && textureAsset != null;

                if (isTextureMatch)
                {
                    matchedTexture = textureAsset;
                    break;
                }
            }

            return matchedTexture;
        }

        /// <summary>把渐变采样结果写入一像素高纹理。</summary>
        /// <param name="gradient">待烘焙渐变。</param>
        /// <param name="texture">目标纹理。</param>
        static void BakeGradient(Gradient gradient, Texture2D texture)
        {
            bool isGradientNull = gradient == null;
            if (isGradientNull)
            {
                return;
            }

            int textureWidth = texture.width;
            int textureHeight = texture.height;
            for (int x = 0; x < textureWidth; x++)
            {
                float ratio = textureWidth > 1 ? (float)x / (textureWidth - 1) : 0.0f;
                Color color = gradient.Evaluate(ratio);
                for (int y = 0; y < textureHeight; y++)
                {
                    texture.SetPixel(x, y, color);
                }
            }

            texture.Apply();
        }

        /// <summary>移除选中材质资源中保存的全部渐变纹理子资源。</summary>
        //[MenuItem("Assets/UIImageEffect Gradients/Remove All Gradient Textures")]
        static void RemoveAllSubassets()
        {
            Object[] selectedAssets = Selection.GetFiltered<Object>(SelectionMode.Assets);
            for (int i = 0; i < selectedAssets.Length; ++i)
            {
                string assetPath = AssetDatabase.GetAssetPath(selectedAssets[i]);
                AssetDatabase.ImportAsset(assetPath);
                Object[] subAssets = AssetDatabase.LoadAllAssetRepresentationsAtPath(assetPath);
                for (int j = 0; j < subAssets.Length; ++j)
                {
                    Object.DestroyImmediate(subAssets[j], true);
                }

                AssetDatabase.ImportAsset(assetPath);
            }
        }

        /// <summary>渐变 JSON 兼容结构，字段名必须保持稳定以兼容旧子资源名称。</summary>
        class GradientRepresentation
        {
            /// <summary>渐变插值模式。</summary>
            public GradientMode mode;

            /// <summary>颜色关键帧列表。</summary>
            public ColorKey[] colorKeys;

            /// <summary>透明度关键帧列表。</summary>
            public AlphaKey[] alphaKeys;

            /// <summary>创建空表示，供 Unity JSON 反序列化使用。</summary>
            public GradientRepresentation()
            {
            }

            /// <summary>从 Unity 渐变创建可序列化副本。</summary>
            /// <param name="source">源渐变。</param>
            public GradientRepresentation(Gradient source)
            {
                FromGradient(source);
            }

            /// <summary>把 Unity 渐变字段复制到可序列化结构。</summary>
            /// <param name="source">源渐变。</param>
            void FromGradient(Gradient source)
            {
                mode = source.mode;
                GradientColorKey[] sourceColorKeys = source.colorKeys;
                colorKeys = new ColorKey[sourceColorKeys.Length];
                for (int i = 0; i < sourceColorKeys.Length; ++i)
                {
                    colorKeys[i] = new ColorKey(sourceColorKeys[i]);
                }

                GradientAlphaKey[] sourceAlphaKeys = source.alphaKeys;
                alphaKeys = new AlphaKey[sourceAlphaKeys.Length];
                for (int i = 0; i < sourceAlphaKeys.Length; ++i)
                {
                    alphaKeys[i] = new AlphaKey(sourceAlphaKeys[i]);
                }
            }

            /// <summary>把可序列化关键帧写入 Unity 渐变。</summary>
            /// <param name="gradient">目标渐变。</param>
            void ToGradient(Gradient gradient)
            {
                gradient.mode = mode;
                GradientColorKey[] targetColorKeys = new GradientColorKey[colorKeys.Length];
                for (int i = 0; i < colorKeys.Length; ++i)
                {
                    targetColorKeys[i] = colorKeys[i].ToGradientKey();
                }

                gradient.colorKeys = targetColorKeys;
                GradientAlphaKey[] targetAlphaKeys = new GradientAlphaKey[alphaKeys.Length];
                for (int i = 0; i < alphaKeys.Length; ++i)
                {
                    targetAlphaKeys[i] = alphaKeys[i].ToGradientKey();
                }

                gradient.alphaKeys = targetAlphaKeys;
            }

            /// <summary>创建并返回重建后的 Unity 渐变。</summary>
            /// <returns>包含全部关键帧的渐变。</returns>
            public Gradient ToGradient()
            {
                Gradient gradient = new Gradient();
                ToGradient(gradient);
                return gradient;
            }

            /// <summary>颜色关键帧的可序列化表示。</summary>
            [Serializable]
            public struct ColorKey
            {
                /// <summary>关键帧颜色。</summary>
                public Color color;

                /// <summary>关键帧时间。</summary>
                public float time;

                /// <summary>从 Unity 颜色关键帧创建副本。</summary>
                /// <param name="source">源关键帧。</param>
                public ColorKey(GradientColorKey source)
                {
                    color = default;
                    time = default;
                    FromGradientKey(source);
                }

                /// <summary>复制 Unity 颜色关键帧。</summary>
                /// <param name="source">源关键帧。</param>
                public void FromGradientKey(GradientColorKey source)
                {
                    color = source.color;
                    time = source.time;
                }

                /// <summary>转换回 Unity 颜色关键帧。</summary>
                /// <returns>重建后的颜色关键帧。</returns>
                public GradientColorKey ToGradientKey()
                {
                    GradientColorKey key;
                    key.color = color;
                    key.time = time;
                    return key;
                }
            }

            /// <summary>透明度关键帧的可序列化表示。</summary>
            [Serializable]
            public struct AlphaKey
            {
                /// <summary>关键帧透明度。</summary>
                public float alpha;

                /// <summary>关键帧时间。</summary>
                public float time;

                /// <summary>从 Unity 透明度关键帧创建副本。</summary>
                /// <param name="source">源关键帧。</param>
                public AlphaKey(GradientAlphaKey source)
                {
                    alpha = default;
                    time = default;
                    FromGradientKey(source);
                }

                /// <summary>复制 Unity 透明度关键帧。</summary>
                /// <param name="source">源关键帧。</param>
                public void FromGradientKey(GradientAlphaKey source)
                {
                    alpha = source.alpha;
                    time = source.time;
                }

                /// <summary>转换回 Unity 透明度关键帧。</summary>
                /// <returns>重建后的透明度关键帧。</returns>
                public GradientAlphaKey ToGradientKey()
                {
                    GradientAlphaKey key;
                    key.alpha = alpha;
                    key.time = time;
                    return key;
                }
            }
        }
    }
}

#endif
