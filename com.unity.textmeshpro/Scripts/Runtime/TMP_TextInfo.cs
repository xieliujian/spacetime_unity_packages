using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;


namespace TMPro
{
    /// <summary>
    /// Class which contains information about every element contained within the text object.
    /// </summary>
    [Serializable]
    public class TMP_TextInfo
    {
        internal static Vector2 k_InfinityVectorPositive = new Vector2(32767, 32767);
        internal static Vector2 k_InfinityVectorNegative = new Vector2(-32767, -32767);

        #region LR Modified
        // 初始字符容量。大多数 UI 文本不超过 2 个字，先给小容量，布局时再按段位扩容。
        private const int MIN_CHARACTER_INFO_CAPACITY = 2;
        // 收缩阈值：容量大于 16 且超过实际字符数两倍才缩，避免文本长度小幅波动导致反复扩缩。
        private const int CHARACTER_INFO_SHRINK_MIN_CAPACITY = 16;
        private const int CHARACTER_INFO_SHRINK_RATIO = 2;
        #endregion

        public TMP_Text textComponent;

        public int characterCount;
        public int spriteCount;
        public int spaceCount;
        public int wordCount;
        public int linkCount;
        public int lineCount;
        public int pageCount;

        public int materialCount;

        public TMP_CharacterInfo[] characterInfo;
        public TMP_WordInfo[] wordInfo;
        public TMP_LinkInfo[] linkInfo;
        public TMP_LineInfo[] lineInfo;
        public TMP_PageInfo[] pageInfo;
        public TMP_MeshInfo[] meshInfo;

        private TMP_MeshInfo[] m_CachedMeshInfo;

        // Default Constructor
        public TMP_TextInfo()
        {
            #region LR Modified
            if (TMP_Config.IsOpenRulePool())
            {
                TMP_RuleArrayPool<TMP_CharacterInfo>.Release(characterInfo);
                characterInfo = TMP_RuleArrayPool<TMP_CharacterInfo>.Get(MIN_CHARACTER_INFO_CAPACITY);
                
                wordInfo = new TMP_WordInfo[16];
                linkInfo = new TMP_LinkInfo[0];
                lineInfo = new TMP_LineInfo[2];
                pageInfo = new TMP_PageInfo[4];

                meshInfo = new TMP_MeshInfo[1];
            }
            else
            {
                characterInfo = new TMP_CharacterInfo[MIN_CHARACTER_INFO_CAPACITY];
                wordInfo = new TMP_WordInfo[16];
                linkInfo = new TMP_LinkInfo[0];
                lineInfo = new TMP_LineInfo[2];
                pageInfo = new TMP_PageInfo[4];

                meshInfo = new TMP_MeshInfo[1];
            }
            #endregion
        }

        internal TMP_TextInfo(int characterCount)
        {
            #region LR Modified
            if (TMP_Config.IsOpenRulePool())
            {
                TMP_RuleArrayPool<TMP_CharacterInfo>.Release(characterInfo);
                characterInfo = TMP_RuleArrayPool<TMP_CharacterInfo>.Get(characterCount);

                wordInfo = new TMP_WordInfo[16];
                linkInfo = new TMP_LinkInfo[0];
                lineInfo = new TMP_LineInfo[2];
                pageInfo = new TMP_PageInfo[4];

                meshInfo = new TMP_MeshInfo[1];
            }
            else
            {
                characterInfo = new TMP_CharacterInfo[characterCount];
                wordInfo = new TMP_WordInfo[16];
                linkInfo = new TMP_LinkInfo[0];
                lineInfo = new TMP_LineInfo[2];
                pageInfo = new TMP_PageInfo[4];

                meshInfo = new TMP_MeshInfo[1];
            }
            #endregion
        }

        public TMP_TextInfo(TMP_Text textComponent)
        {
            #region LR Modified
            if (TMP_Config.IsOpenRulePool())
            {
                this.textComponent = textComponent;
                
                TMP_RuleArrayPool<TMP_CharacterInfo>.Release(characterInfo);
                characterInfo = TMP_RuleArrayPool<TMP_CharacterInfo>.Get(MIN_CHARACTER_INFO_CAPACITY);

                wordInfo = new TMP_WordInfo[4];
                linkInfo = new TMP_LinkInfo[0];

                lineInfo = new TMP_LineInfo[2];
                pageInfo = new TMP_PageInfo[4];

                meshInfo = new TMP_MeshInfo[1];
                meshInfo[0].mesh = textComponent.mesh;
                materialCount = 1;
            }
            else
            {
                this.textComponent = textComponent;

                characterInfo = new TMP_CharacterInfo[MIN_CHARACTER_INFO_CAPACITY];

                wordInfo = new TMP_WordInfo[4];
                linkInfo = new TMP_LinkInfo[0];

                lineInfo = new TMP_LineInfo[2];
                pageInfo = new TMP_PageInfo[4];

                meshInfo = new TMP_MeshInfo[1];
                meshInfo[0].mesh = textComponent.mesh;
                materialCount = 1;
            }
            #endregion
        }


        /// <summary>
        /// Function to clear the counters of the text object.
        /// </summary>
        public void Clear()
        {
            characterCount = 0;
            spaceCount = 0;
            wordCount = 0;
            linkCount = 0;
            lineCount = 0;
            pageCount = 0;
            spriteCount = 0;

            for (int i = 0; i < this.meshInfo.Length; i++)
            {
                this.meshInfo[i].vertexCount = 0;
            }
        }


        /// <summary>
        ///
        /// </summary>
        internal void ClearAllData()
        {
            characterCount = 0;
            spaceCount = 0;
            wordCount = 0;
            linkCount = 0;
            lineCount = 0;
            pageCount = 0;
            spriteCount = 0;

            this.characterInfo = new TMP_CharacterInfo[4];
            this.wordInfo = new TMP_WordInfo[1];
            this.lineInfo = new TMP_LineInfo[1];
            this.pageInfo = new TMP_PageInfo[1];
            this.linkInfo = new TMP_LinkInfo[0];

            materialCount = 0;

            this.meshInfo = new TMP_MeshInfo[1];
        }


        /// <summary>
        /// Function to clear the content of the MeshInfo array while preserving the Triangles, Normals and Tangents.
        /// </summary>
        public void ClearMeshInfo(bool updateMesh)
        {
            for (int i = 0; i < this.meshInfo.Length; i++)
                this.meshInfo[i].Clear(updateMesh);
        }


        /// <summary>
        /// Function to clear the content of all the MeshInfo arrays while preserving their Triangles, Normals and Tangents.
        /// </summary>
        public void ClearAllMeshInfo()
        {
            for (int i = 0; i < this.meshInfo.Length; i++)
                this.meshInfo[i].Clear(true);
        }


        /// <summary>
        ///
        /// </summary>
        public void ResetVertexLayout(bool isVolumetric)
        {
            for (int i = 0; i < this.meshInfo.Length; i++)
                this.meshInfo[i].ResizeMeshInfo(0, isVolumetric);
        }


        /// <summary>
        /// Function used to mark unused vertices as degenerate.
        /// </summary>
        /// <param name="materials"></param>
        public void ClearUnusedVertices(MaterialReference[] materials)
        {
            for (int i = 0; i < meshInfo.Length; i++)
            {
                int start = 0; // materials[i].referenceCount * 4;
                meshInfo[i].ClearUnusedVertices(start);
            }
        }


        /// <summary>
        /// Function to clear and initialize the lineInfo array.
        /// </summary>
        public void ClearLineInfo()
        {
            if (this.lineInfo == null)
                this.lineInfo = new TMP_LineInfo[2];

            int length = this.lineInfo.Length;

            for (int i = 0; i < length; i++)
            {
                this.lineInfo[i].characterCount = 0;
                this.lineInfo[i].spaceCount = 0;
                this.lineInfo[i].wordCount = 0;
                this.lineInfo[i].controlCharacterCount = 0;
                this.lineInfo[i].width = 0;

                this.lineInfo[i].ascender = k_InfinityVectorNegative.x;
                this.lineInfo[i].descender = k_InfinityVectorPositive.x;

                this.lineInfo[i].marginLeft = 0;
                this.lineInfo[i].marginRight = 0;

                this.lineInfo[i].lineExtents.min = k_InfinityVectorPositive;
                this.lineInfo[i].lineExtents.max = k_InfinityVectorNegative;

                this.lineInfo[i].maxAdvance = 0;
                //this.lineInfo[i].maxScale = 0;
            }
        }

        internal void ClearPageInfo()
        {
            if (this.pageInfo == null)
                this.pageInfo = new TMP_PageInfo[2];

            int length = this.pageInfo.Length;

            for (int i = 0; i < length; i++)
            {
                this.pageInfo[i].firstCharacterIndex = 0;
                this.pageInfo[i].lastCharacterIndex = 0;
                this.pageInfo[i].ascender = -32767;
                this.pageInfo[i].baseLine = 0;
                this.pageInfo[i].descender = 32767;
            }
        }


        /// <summary>
        /// Function to copy the MeshInfo Arrays and their primary vertex data content.
        /// </summary>
        /// <returns>A copy of the MeshInfo[]</returns>
        public TMP_MeshInfo[] CopyMeshInfoVertexData()
        {
            if (m_CachedMeshInfo == null || m_CachedMeshInfo.Length != meshInfo.Length)
            {
                m_CachedMeshInfo = new TMP_MeshInfo[meshInfo.Length];

                // Initialize all the vertex data arrays
                for (int i = 0; i < m_CachedMeshInfo.Length; i++)
                {
                    int length = meshInfo[i].vertices.Length;

                    m_CachedMeshInfo[i].vertices = new Vector3[length];
                    m_CachedMeshInfo[i].uvs0 = new Vector2[length];
                    m_CachedMeshInfo[i].uvs2 = new Vector2[length];
                    m_CachedMeshInfo[i].colors32 = new Color32[length];

                    //m_CachedMeshInfo[i].normals = new Vector3[length];
                    //m_CachedMeshInfo[i].tangents = new Vector4[length];
                    //m_CachedMeshInfo[i].triangles = new int[meshInfo[i].triangles.Length];
                }
            }

            for (int i = 0; i < m_CachedMeshInfo.Length; i++)
            {
                int length = meshInfo[i].vertices.Length;

                if (m_CachedMeshInfo[i].vertices.Length != length)
                {
                    m_CachedMeshInfo[i].vertices = new Vector3[length];
                    m_CachedMeshInfo[i].uvs0 = new Vector2[length];
                    m_CachedMeshInfo[i].uvs2 = new Vector2[length];
                    m_CachedMeshInfo[i].colors32 = new Color32[length];

                    //m_CachedMeshInfo[i].normals = new Vector3[length];
                    //m_CachedMeshInfo[i].tangents = new Vector4[length];
                    //m_CachedMeshInfo[i].triangles = new int[meshInfo[i].triangles.Length];
                }


                // Only copy the primary vertex data
                Array.Copy(meshInfo[i].vertices, m_CachedMeshInfo[i].vertices, length);
                Array.Copy(meshInfo[i].uvs0, m_CachedMeshInfo[i].uvs0, length);
                Array.Copy(meshInfo[i].uvs2, m_CachedMeshInfo[i].uvs2, length);
                Array.Copy(meshInfo[i].colors32, m_CachedMeshInfo[i].colors32, length);

                //Array.Copy(meshInfo[i].normals, m_CachedMeshInfo[i].normals, length);
                //Array.Copy(meshInfo[i].tangents, m_CachedMeshInfo[i].tangents, length);
                //Array.Copy(meshInfo[i].triangles, m_CachedMeshInfo[i].triangles, meshInfo[i].triangles.Length);
            }

            return m_CachedMeshInfo;
        }



        /// <summary>
        /// Function to resize any of the structure contained in the TMP_TextInfo class.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="array"></param>
        /// <param name="size"></param>
        public static void Resize<T> (ref T[] array, int size)
        {
            // Allocated to the next power of two
            int newSize = size > 1024 ? size + 256 : Mathf.NextPowerOfTwo(size);

            Array.Resize(ref array, newSize);
        }


        /// <summary>
        /// Function to resize any of the structure contained in the TMP_TextInfo class.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="array"></param>
        /// <param name="size"></param>
        /// <param name="isFixedSize"></param>
        public static void Resize<T>(ref T[] array, int size, bool isBlockAllocated)
        {
            if (isBlockAllocated) size = size > 1024 ? size + 256 : Mathf.NextPowerOfTwo(size);

            if (size == array.Length) return;

            //Debug.Log("Resizing TextInfo from [" + array.Length + "] to [" + size + "]");

            Array.Resize(ref array, size);
        }
        
        #region LR Add
        /// <summary>
        /// 按照对象池规则重新设置大小
        /// </summary>
        public static void RuleResize<T> (ref T[] array, int sourceSize, bool isBlockAllocated)
        {
            int ruleSize = TMP_Config.GetRuleNewSize(sourceSize, isBlockAllocated);

            if (ruleSize == array.Length)
            {
                return;
            }
            
            T[] newArray = TMP_RuleArrayPool<T>.Get(ruleSize, sourceSize);
            Array.Copy(array, 0, newArray, 0, array.Length > ruleSize ? ruleSize : array.Length);
            TMP_RuleArrayPool<T>.Release(array);
            array = newArray;
        }
        #endregion

        #region LR Modified
        /// <summary>
        /// 文本变短或清空时收缩 characterInfo 容量。
        /// 空文本缩到最小容量；非空文本只有在容量超过实际字符数两倍且大于 16 时才收缩。
        /// </summary>
        /// <param name="characterInfo">当前字符信息数组。</param>
        /// <param name="characterCount">本次布局实际使用的字符数。</param>
        internal static void ShrinkCharacterInfo(ref TMP_CharacterInfo[] characterInfo, int characterCount)
        {
            if (characterInfo == null)
            {
                return;
            }

            if (characterCount <= 0)
            {
                if (characterInfo.Length > MIN_CHARACTER_INFO_CAPACITY)
                {
                    ResizeCharacterInfo(ref characterInfo, MIN_CHARACTER_INFO_CAPACITY);
                }

                return;
            }

            if (characterInfo.Length <= CHARACTER_INFO_SHRINK_MIN_CAPACITY ||
                characterInfo.Length <= characterCount * CHARACTER_INFO_SHRINK_RATIO)
            {
                return;
            }

            ResizeCharacterInfo(ref characterInfo, characterCount);
        }

        /// <summary>
        /// 按当前是否开启规则池选择数组收缩方式。
        /// </summary>
        /// <param name="characterInfo">当前字符信息数组。</param>
        /// <param name="neededCount">至少需要保留的字符数。</param>
        static void ResizeCharacterInfo(ref TMP_CharacterInfo[] characterInfo, int neededCount)
        {
            if (TMP_Config.IsOpenRulePool())
            {
                RuleResize(ref characterInfo, neededCount, true);
                return;
            }

            Resize(ref characterInfo, Mathf.Max(MIN_CHARACTER_INFO_CAPACITY, Mathf.NextPowerOfTwo(neededCount)), true);
        }
        #endregion

        #region LR Add
        public void Release()
        {
            if (TMP_Config.IsOpenRulePool())
            {
                TMP_RuleArrayPool<TMP_CharacterInfo>.Release(characterInfo);
            }
        }
        #endregion
    }
}
