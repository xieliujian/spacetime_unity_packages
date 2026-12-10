using UnityEngine;

namespace ST.Core.Native
{
    /// <summary>原生层返回的安全区四边内缩，单位为像素。</summary>
    public readonly struct NativeScreenInsets
    {
        /// <summary>左侧内缩像素。</summary>
        public float left { get; }

        /// <summary>右侧内缩像素。</summary>
        public float right { get; }

        /// <summary>顶部内缩像素。</summary>
        public float top { get; }

        /// <summary>底部内缩像素。</summary>
        public float bottom { get; }

        /// <summary>四边是否存在非零内缩。</summary>
        public bool hasInset { get; }

        /// <summary>左右两侧中较大的内缩值。</summary>
        public float horizontal
        {
            get
            {
                float result = Mathf.Max(left, right);
                return result;
            }
        }

        /// <summary>上下两侧中较大的内缩值。</summary>
        public float vertical
        {
            get
            {
                float result = Mathf.Max(top, bottom);
                return result;
            }
        }

        /// <summary>
        /// 构造安全区内缩，顺序为左、上、右、下，负值会被截断为 0。
        /// </summary>
        /// <param name="left">左侧像素。</param>
        /// <param name="top">顶部像素。</param>
        /// <param name="right">右侧像素。</param>
        /// <param name="bottom">底部像素。</param>
        public NativeScreenInsets(float left, float top, float right, float bottom)
        {
            this.left = Mathf.Max(0f, left);
            this.top = Mathf.Max(0f, top);
            this.right = Mathf.Max(0f, right);
            this.bottom = Mathf.Max(0f, bottom);

            bool hasHorizontal = this.left > 0f || this.right > 0f;
            bool hasVertical = this.top > 0f || this.bottom > 0f;
            hasInset = hasHorizontal || hasVertical;
        }
    }
}
