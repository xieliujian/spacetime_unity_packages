using UnityEngine;

namespace TMPro
{
    #region LR Add
    public class TMP_Config
    {
        static bool s_IsOpenRulePool; // 是否开启规则对象池
        static bool s_IsOpenAllRangeAnalyse; // 是否开启实际全量范围分析
        
        static int[] s_RulePoolRange; // 对象池数量范围列表
        static int[] s_RulePoolRangeLimit; // 对象池对应范围限制数量列表

        public static void SetConfig(bool isOpenRulePool, bool isOpenAllRangeAnalyse, int[] rulePoolRange, int[] rulePoolRangeLimit)
        {
            s_IsOpenRulePool = isOpenRulePool;
            s_IsOpenAllRangeAnalyse = isOpenAllRangeAnalyse;
            s_RulePoolRange = rulePoolRange;
            s_RulePoolRangeLimit = rulePoolRangeLimit;

            // 关闭对象池模式，清空对象池
            if (!s_IsOpenRulePool)
            {
                ClearPool();
            }
        }

        public static bool IsOpenRulePool()
        {
            return s_IsOpenRulePool;
        }

        /// <summary>
        /// 清空对象池
        /// </summary>
        public static void ClearPool()
        {
            TMP_RuleArrayObjectPool<TMP_CharacterInfo> arrayPool = TMP_RuleArrayPool<TMP_CharacterInfo>.GetArrayPool();
            arrayPool.ClearPool();
        }

        public static bool IsOpenAllRangeAnalyse()
        {
            return s_IsOpenAllRangeAnalyse;
        }
        
        /// <summary>
        /// 获得规则分配大小
        /// </summary>
        /// <param name="size"></param>
        /// <returns></returns>
        public static int GetRuleNewSize(int size, bool isBlockAllocated)
        {
            int newSize = size;
            
            // 没有设置，直接返回原size
            if (s_RulePoolRange == null || s_RulePoolRangeLimit == null)
            {
                return newSize;
            }

            // 配置有异常，直接返回原size
            if (s_RulePoolRange.Length != s_RulePoolRangeLimit.Length)
            {
                //Debugger.LogError("TMP_pool config error, RulePoolRange length is not equal RulePoolRangeLimit length");
                return newSize;
            }

            // 获得对应区段
            int index = -1;
            for (int i = 0; i < s_RulePoolRange.Length; i++)
            {
                if (size <= s_RulePoolRange[i])
                {
                    index = i;
                    newSize = s_RulePoolRange[index];
                    break;
                }
            }

            // 如果超出配置区段，按照之前默认size方式处理:
            // 1.大块分配状态，1024以内取大于等于需要数量的2的幂，以外加256
            // 2.非大块分配状态, 返回需要的数量
            if (index < 0)
            {
                if (isBlockAllocated)
                {
                    newSize = size > 1024 ? size + 256 : Mathf.NextPowerOfTwo(size);
                }
            }

            return newSize;
        }

        public static int GetIndex(int size)
        {
            int index = -1; // 默认-1代表不存在
            
            if (s_RulePoolRange == null || s_RulePoolRangeLimit == null)
            {
                return index;
            }
            
            if (s_RulePoolRange.Length != s_RulePoolRangeLimit.Length)
            {
                return index;
            }
            
            for (int i = 0; i < s_RulePoolRange.Length; i++)
            {
                if (size == s_RulePoolRange[i])
                {
                    index = i;
                    break;
                }
            }

            return index;
        }

        public static bool IsInRange(int size)
        {
            return GetIndex(size) >= 0;
        }

        public static int GetRangeLimit(int size)
        {
            int result = 0;
            
            int index = GetIndex(size);
            if ((index >= 0) && (index < s_RulePoolRangeLimit.Length))
            {
                result = s_RulePoolRangeLimit[index];
            }

            return result;
        }
    }
    #endregion
}