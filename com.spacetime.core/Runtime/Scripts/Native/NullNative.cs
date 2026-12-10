namespace ST.Core.Native
{
    /// <summary>编辑器和不支持原生桥接平台的空实现。</summary>
    public sealed class NullNative : NativeBridgeBase
    {
        /// <summary>平台名称。</summary>
        public override string platformName
        {
            get
            {
                string result = "Null";
                return result;
            }
        }
    }
}
