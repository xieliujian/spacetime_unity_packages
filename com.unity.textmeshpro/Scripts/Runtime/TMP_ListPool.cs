using System.Collections.Generic;


namespace TMPro
{
    internal static class TMP_ListPool<T>
    {      
        // Object pool to avoid allocations.
        private static readonly TMP_ObjectPool<List<T>> s_ListPool = new TMP_ObjectPool<List<T>>(null, l => l.Clear());

        public static List<T> Get()
        {
            return s_ListPool.Get();
        }

        public static void Release(List<T> toRelease)
        {
            s_ListPool.Release(toRelease);
        }
    }
    
    #region LR Add
    public static class TMP_RuleArrayPool<T>
    {
        static readonly TMP_RuleArrayObjectPool<T> s_ArrayPool = new TMP_RuleArrayObjectPool<T>(null, arr => System.Array.Clear(arr, 0, arr.Length));
        
        /// <summary>
        /// 从对象池获得对象(规则大小内部计算)
        /// </summary>
        public static T[] Get(int sourceCount, bool isBlockAllocated = false)
        {
            int ruleCount = TMP_Config.GetRuleNewSize(sourceCount, isBlockAllocated);
            return s_ArrayPool.Get(ruleCount, sourceCount);
        }
        
        /// <summary>
        /// 从对象池获得对象(规则大小外部传进来)
        /// </summary>
        public static T[] Get(int ruleCount, int sourceCount)
        {
            return s_ArrayPool.Get(ruleCount, sourceCount);
        }

        public static void Release(T[] toRelease)
        {
            if (toRelease == null)
            {
                return;
            }
            s_ArrayPool.Release(toRelease.Length, toRelease);
        }

        public static TMP_RuleArrayObjectPool<T> GetArrayPool()
        {
            return s_ArrayPool;
        }
    }
    #endregion
}