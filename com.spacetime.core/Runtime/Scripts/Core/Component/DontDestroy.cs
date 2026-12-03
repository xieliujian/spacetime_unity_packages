using System.Collections.Generic;
using UnityEngine;

namespace ST.Core
{
    /// <summary>
    /// 场景切换时保留挂载对象，并记录全部常驻对象供业务查询。
    /// </summary>
    public class DontDestroy : MonoBehaviour
    {
        /// <summary>当前运行期间的全部常驻对象。</summary>
        static readonly List<GameObject> s_AllDontDestroyObjs = new List<GameObject>();

        /// <summary>当前全部常驻场景对象，返回副本。</summary>
        public static GameObject[] allDontDestroyObjs
        {
            get
            {
                return s_AllDontDestroyObjs.ToArray();
            }
        }

        /// <summary>登记到常驻列表并调用 DontDestroyOnLoad。</summary>
        void Awake()
        {
            bool isContains = s_AllDontDestroyObjs.Contains(gameObject);
            if (!isContains)
            {
                s_AllDontDestroyObjs.Add(gameObject);
            }

            DontDestroyOnLoad(gameObject);
        }

        /// <summary>对象销毁时从常驻列表移除。</summary>
        void OnDestroy()
        {
            s_AllDontDestroyObjs.Remove(gameObject);
        }
    }
}