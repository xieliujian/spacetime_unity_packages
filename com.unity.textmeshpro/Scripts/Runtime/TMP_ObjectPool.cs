#region SP 对象池调试统计所需的命名空间
// SP 修改：分段对象池的统计与日志使用 Exception 与 StringBuilder。
using System;
using System.Text;
#endregion
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;


namespace TMPro
{

    internal class TMP_ObjectPool<T> where T : new()
    {
        private readonly Stack<T> m_Stack = new Stack<T>();
        private readonly UnityAction<T> m_ActionOnGet;
        private readonly UnityAction<T> m_ActionOnRelease;

        public int countAll { get; private set; }
        public int countActive { get { return countAll - countInactive; } }
        public int countInactive { get { return m_Stack.Count; } }

        public TMP_ObjectPool(UnityAction<T> actionOnGet, UnityAction<T> actionOnRelease)
        {
            m_ActionOnGet = actionOnGet;
            m_ActionOnRelease = actionOnRelease;
        }

        public T Get()
        {
            T element;
            if (m_Stack.Count == 0)
            {
                element = new T();
                countAll++;
            }
            else
            {
                element = m_Stack.Pop();
            }
            if (m_ActionOnGet != null)
                m_ActionOnGet(element);
            return element;
        }

        public void Release(T element)
        {
            if (m_Stack.Count > 0 && ReferenceEquals(m_Stack.Peek(), element))
                Debug.LogError("Internal error. Trying to destroy object that is already released to pool.");
            if (m_ActionOnRelease != null)
                m_ActionOnRelease(element);
            m_Stack.Push(element);
        }
    }
    
    #region LR Add
    /// <summary>
    /// 数组长度定制规则处理管理数组对象的对象池
    /// 说明：
    /// 1.对象池的段位(数组长度)和每个段位(数组长度)的上限有配置，参考ConstType.TextMeshProConfig配置
    /// 2.对象池数据结构Dictionary<int, Stack<T[]>>, 以每个数组配置的长度为key, Value为Stack负责管理指定的配置长度数组的列表
    /// 3.不在配置的段位范围内不会进行对象池维护处理, 可正常申请创建对象，释放也不会进入对象池缓存
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public class TMP_RuleArrayObjectPool<T>
    {
        #region LR Modified
        // 数组长度不超过 128 的段位最多缓存 64 个，129-256 段位 4 个，257 及以上段位 1 个。
        // 这样既保留长文本缓冲的复用，又避免配表误配成 999 导致池无界。
        private const int SMALL_ARRAY_MAX_LENGTH = 128;
        private const int MEDIUM_ARRAY_MAX_LENGTH = 256;
        private const int MAX_POOLED_SMALL_ARRAYS = 64;
        private const int MAX_POOLED_MEDIUM_ARRAYS = 4;
        private const int MAX_POOLED_LARGE_ARRAYS = 1;
        #endregion

        private readonly Dictionary<int, Stack<T[]>> m_StackDic = new Dictionary<int, Stack<T[]>>();
        private readonly UnityAction<T[]> m_ActionOnGet;
        private readonly UnityAction<T[]> m_ActionOnRelease;

        Dictionary<int, int> m_AllGetNum = new Dictionary<int, int>();// 所有申请次数
        Dictionary<int, int> m_AllPoolGetNum = new Dictionary<int, int>();// 所有对象池处理申请次数
        Dictionary<int, int> m_AllPoolGetHitNum = new Dictionary<int, int>(); // 所有对象池处理申请命中(池中有对象可使用)次数
        
        Dictionary<int, int> m_AllReleaseNum = new Dictionary<int, int>();// 所有release次数
        Dictionary<int, int> m_AllPoolReleaseNum = new Dictionary<int, int>();// 所有对象池处理release次数
        Dictionary<int, int> m_AllPoolReleaseHitNum = new Dictionary<int, int>(); // 所有对象池处理release命中(在限制数量内可放回)次数
        
        Dictionary<int, int> m_AllRealGetNum = new Dictionary<int, int>();// 所有实际申请次数(统计用于实际游戏跑测分段设置参考)
        
        StringBuilder m_StrBuilder = new StringBuilder();
        
        public int countAll { get; private set; }
        public int countActive { get { return countAll - countInactive; } }
        public int countInactive
        {
            get
            {
                int count = 0;
                foreach (var stack in m_StackDic.Values)
                {
                    count += stack.Count;
                }
                return count;
            }
        }

        /// <summary>
        /// 获得对象池信息(测试使用)
        /// </summary>
        /// <returns></returns>
        public string getPoolLogInfo()
        {
            m_StrBuilder.Clear();

            if (!TMP_Config.IsOpenRulePool())
            {
                m_StrBuilder.Append("TextMeshPro未使用对象池\n");
                return m_StrBuilder.ToString();
            }

            m_StrBuilder.Append("===TextMeshPro对象池信息===\n");
            
            // 当前对象池状态(分段 可使用数量/可使用数量上限)
            List<KeyValuePair<int, Stack<T[]>>> stackList = new List<KeyValuePair<int, Stack<T[]>>>();
            GetSortKeyValueListHandle(m_StackDic, stackList);
            AddCurPoolStateInfo("\n当前对象池状态信息====", stackList);
            
            List<KeyValuePair<int, int>> allGetNumList = new List<KeyValuePair<int, int>>();
            GetSortKeyValueListHandle(m_AllGetNum, allGetNumList);
            AddDebugInfo("\n所有申请次数====", allGetNumList);
            
            List<KeyValuePair<int, int>> allPoolGetNumList = new List<KeyValuePair<int, int>>();
            GetSortKeyValueListHandle(m_AllPoolGetNum, allPoolGetNumList);
            AddDebugInfo("所有对象池处理申请次数====", allPoolGetNumList);
            
            List<KeyValuePair<int, int>> allPoolGetHitNumList = new List<KeyValuePair<int, int>>();
            GetSortKeyValueListHandle(m_AllPoolGetHitNum, allPoolGetHitNumList);
            AddDebugInfo("所有对象池处理申请命中(池中有对象可使用)次数====", allPoolGetHitNumList);

            AddHitDebugInfo("总结:所有对象池处理申请命中率====", allPoolGetNumList, allPoolGetHitNumList);

            List<KeyValuePair<int, int>> allReleaseNumList = new List<KeyValuePair<int, int>>();
            GetSortKeyValueListHandle(m_AllReleaseNum, allReleaseNumList);
            AddDebugInfo("\n所有release次数====", allReleaseNumList);
            
            List<KeyValuePair<int, int>> allPoolReleaseNumList = new List<KeyValuePair<int, int>>();
            GetSortKeyValueListHandle(m_AllPoolReleaseNum, allPoolReleaseNumList);
            AddDebugInfo("所有对象池处理release次数====", allPoolReleaseNumList);
            
            List<KeyValuePair<int, int>> allPoolReleaseHitNumList = new List<KeyValuePair<int, int>>();
            GetSortKeyValueListHandle(m_AllPoolReleaseHitNum, allPoolReleaseHitNumList);
            AddDebugInfo("所有对象池处理release命中(在限制数量内可放回)次数====", allPoolReleaseHitNumList);
            
            AddHitDebugInfo("总结:所有对象池处理release成功率====", allPoolReleaseNumList, allPoolReleaseHitNumList);

            if (TMP_Config.IsOpenAllRangeAnalyse())
            {
                List<KeyValuePair<int, int>> allRealGetNumList = new List<KeyValuePair<int, int>>();
                GetSortKeyValueListHandle(m_AllRealGetNum, allRealGetNumList);
                AddDebugInfo("\n\n所有实际申请次数====", allRealGetNumList);
            }
            
            return m_StrBuilder.ToString();
        }

        public TMP_RuleArrayObjectPool(UnityAction<T[]> actionOnGet, UnityAction<T[]> actionOnRelease)
        {
            m_ActionOnGet = actionOnGet;
            m_ActionOnRelease = actionOnRelease;
        }

        public T[] Get(int ruleCount, int sourceCount)
        {
            T[] element;

            if (TMP_Config.IsOpenAllRangeAnalyse())
            {
                if (m_AllRealGetNum.ContainsKey(sourceCount) == false)
                {
                    m_AllRealGetNum[sourceCount] = 1;
                }
                else
                {
                    m_AllRealGetNum[sourceCount] += 1;
                }
            }

            if (m_AllGetNum.ContainsKey(ruleCount) == false)
            {
                m_AllGetNum[ruleCount] = 1;
            }
            else
            {
                m_AllGetNum[ruleCount] += 1;
            }
          
            // 在对象池配置范围内进行对象池处理
            if (TMP_Config.IsInRange(ruleCount))
            {
                if (m_AllPoolGetNum.ContainsKey(ruleCount) == false)
                {
                    m_AllPoolGetNum[ruleCount] = 1;
                }
                else
                {
                    m_AllPoolGetNum[ruleCount] += 1;
                }
                
                if (m_StackDic.TryGetValue(ruleCount, out Stack<T[]> stack) == false)
                {
                    stack = new Stack<T[]>();
                    m_StackDic[ruleCount] = stack;
                }

                if (stack.Count == 0)
                {
                    element = new T[ruleCount];
                    countAll++;
                    // Debugger.LogWarningF("barry===============TMP_pool rule create object, type:{0}, index:{1}, allNum:{2}", typeof(T), ruleCount, countAll);
                }
                else
                {
                    element = stack.Pop();// 堆栈中删除并返回顶部的元素
                    if (m_AllPoolGetHitNum.ContainsKey(ruleCount) == false)
                    {
                        m_AllPoolGetHitNum[ruleCount] = 1;
                    }
                    else
                    {
                        m_AllPoolGetHitNum[ruleCount] += 1;
                    }
                }

                if (m_ActionOnGet != null)
                {
                    try
                    {
                        m_ActionOnGet(element);
                    }
                    catch (Exception)
                    {

                    }
                }
            } // 超出配置超大值，就不要进行对象池处理了
            else
            {
                element = new T[ruleCount];
            }

            return element;
        }

        #region LR Modified
        /// <summary>
        /// 将数组归还到对应段位的缓存。
        /// 每个段位在配表上限之外还会叠加硬上限，防止配表给出过大的缓存数量。
        /// </summary>
        /// <param name="count">数组长度，同时作为段位 key。</param>
        /// <param name="element">要归还的数组；为空时直接返回。</param>
        public void Release(int count, T[] element)
        {
            if (element == null)
            {
                return;
            }

            if (m_AllReleaseNum.ContainsKey(count) == false)
            {
                m_AllReleaseNum[count] = 1;
            }
            else
            {
                m_AllReleaseNum[count] += 1;
            }
            
            if (!TMP_Config.IsInRange(count))
            {
                return;
            }
            
            if (m_AllPoolReleaseNum.ContainsKey(count) == false)
            {
                m_AllPoolReleaseNum[count] = 1;
            }
            else
            {
                m_AllPoolReleaseNum[count] += 1;
            }
                
            if (m_StackDic.TryGetValue(count, out Stack<T[]> stack) == false)
            {
                stack = new Stack<T[]>();
                m_StackDic[count] = stack;
            }

            int limitNum = TMP_Config.GetRangeLimit(count);
            int hardLimit = MAX_POOLED_SMALL_ARRAYS;
            if (count > SMALL_ARRAY_MAX_LENGTH)
            {
                hardLimit = count <= MEDIUM_ARRAY_MAX_LENGTH ? MAX_POOLED_MEDIUM_ARRAYS : MAX_POOLED_LARGE_ARRAYS;
            }

            if (limitNum > hardLimit)
            {
                limitNum = hardLimit;
            }
                
            // 在对应数量段位的限制数量还有空余再放回
            if (stack.Count < limitNum)
            {
                if (m_AllPoolReleaseHitNum.ContainsKey(count) == false)
                {
                    m_AllPoolReleaseHitNum[count] = 1;
                }
                else
                {
                    m_AllPoolReleaseHitNum[count] += 1;
                }
                
                if (stack.Count > 0 && ReferenceEquals(stack.Peek(), element)) // Peek()返回栈顶的元素值，而不会对栈进行修改 
                {
                    //Debugger.LogWarningF("TMP_pool release error. Trying to destroy object that is already released to pool. count = {0}", count.ToString());
                }

                stack.Push(element);
                
                if (m_ActionOnRelease != null)
                {
                    try
                    {
                        m_ActionOnRelease(element);
                    }
                    catch (Exception)
                    {
                        
                    }
                }
            }
        }
        #endregion

        public void ClearPool()
        {
            foreach (var stack in m_StackDic.Values)
            {
                stack.Clear();
            }

            m_StackDic.Clear();
        }
        
        string FormatSizeShow(long size)
        {
            if (size < 1024)
            {
                return string.Format("{0}B", size);
            }
            if (size < 1024 * 1024)
            {
                return string.Format("{0:f2}KB", size >> 10);
            }
            if (size < 1024 * 1024 * 1024)
            {
                return string.Format("{0:f2}MB", size >> 20);
            }
            
            return string.Format("{0:f2}GB", size >> 30);
        }
        
        void GetSortKeyValueListHandle(Dictionary<int, Stack<T[]>> numInfoDic, List<KeyValuePair<int, Stack<T[]>>> keyValueList)
        {
            if (keyValueList == null)
            {
                return;
            }
            
            keyValueList.Clear();
            
            foreach (KeyValuePair<int, Stack<T[]>> infoItem in numInfoDic)
            {
                keyValueList.Add(infoItem);
            }
            
            keyValueList.Sort(OnKeyValueSort);
        }

        void GetSortKeyValueListHandle(Dictionary<int, int> numInfoDic, List<KeyValuePair<int, int>> keyValueList)
        {
            if (keyValueList == null)
            {
                return;
            }
            
            keyValueList.Clear();
            
            foreach (KeyValuePair<int, int> infoItem in numInfoDic)
            {
                keyValueList.Add(infoItem);
            }
            
            keyValueList.Sort(OnKeyValueSort);
        }

        void AddCurPoolStateInfo(string title, List<KeyValuePair<int, Stack<T[]>>> keyValueList)
        {
            m_StrBuilder.Append(string.Format("{0}\n", title));
           
            for (int i = 0; i < keyValueList.Count; i++)
            {
                //显示：分段  [可使用数量/可使用数量上限]  [可使用堆大小/可使用堆上限]
                int limitNum = TMP_Config.GetRangeLimit(keyValueList[i].Key);
                
                long useHeapSize = keyValueList[i].Key * keyValueList[i].Value.Count * 344;
                long allHeapSize = keyValueList[i].Key * limitNum * 344;

                string useHeapSizeStr = FormatSizeShow(useHeapSize);
                string allHeapSizeStr = FormatSizeShow(allHeapSize);
                
                m_StrBuilder.Append(string.Format("分段:{0} [可使用数量/可使用数量上限]:{1}/{2} [可使用堆大小/可使用堆上限]:{3}/{4}\n", keyValueList[i].Key, keyValueList[i].Value.Count, limitNum, useHeapSizeStr, allHeapSizeStr));
            }

            m_StrBuilder.Append("========\n");
        }
        
        void AddDebugInfo(string title, List<KeyValuePair<int, int>> keyValueList)
        {
            m_StrBuilder.Append(string.Format("{0}\n", title));
           
            for (int i = 0; i < keyValueList.Count; i++)
            {
                m_StrBuilder.Append(string.Format("分段:{0} 申请数量:{1}\n", keyValueList[i].Key, keyValueList[i].Value));
            }

            m_StrBuilder.Append("========\n");
        }

        void AddHitDebugInfo(string title, List<KeyValuePair<int, int>> allKeyValueList, List<KeyValuePair<int, int>> hitKeyValueList)
        {
            m_StrBuilder.Append(string.Format("{0}\n", title));
           
            for (int i = 0; i < allKeyValueList.Count; i++)
            {
                int hitVal = GetValByKey(allKeyValueList[i].Key, hitKeyValueList);
                if (hitVal >= 0 && allKeyValueList[i].Value > 0)
                {
                    float rate = hitVal / (float) allKeyValueList[i].Value;
                    m_StrBuilder.Append(string.Format("分段:{0} 命中率:{1:F2}\n", allKeyValueList[i].Key, rate));
                }
            }

            m_StrBuilder.Append("========\n");
        }

        int GetValByKey(int key, List<KeyValuePair<int, int>> targetKeyValueList)
        {
            int result = -1;

            for (int i = 0; i < targetKeyValueList.Count; i++)
            {
                if (targetKeyValueList[i].Key == key)
                {
                    result = targetKeyValueList[i].Value;
                    break;
                }
            }
            
            return result;
        }
        
        int OnKeyValueSort(KeyValuePair<int, int> left, KeyValuePair<int, int> right)
        {
            return left.Key - right.Key;
        }
        
        int OnKeyValueSort(KeyValuePair<int, Stack<T[]>> left, KeyValuePair<int, Stack<T[]>> right)
        {
            return left.Key - right.Key;
        }
    }
    #endregion
}