using UnityEngine;

namespace ST.Core
{
    /// <summary>音频模块使用的底层播放后端，用于隔离具体音频 SDK 与 Core 的编译依赖。</summary>
    public interface IAudioBackend
    {
        /// <summary>加载指定音频银行。</summary>
        /// <param name="bankPath">银行文件路径。</param>
        /// <param name="loadSamples">是否同时加载采样数据。</param>
        /// <returns>银行加载成功时返回 true。</returns>
        bool LoadBank(string bankPath, bool loadSamples);

        /// <summary>播放或复用指定 UI 音效实例。</summary>
        /// <param name="audioID">音效编号，用于区分复用实例。</param>
        /// <param name="eventPath">底层事件路径。</param>
        /// <param name="volume">最终播放音量。</param>
        /// <returns>事件有效并成功触发时返回 true。</returns>
        bool PlayUISound(AudioID audioID, string eventPath, float volume);

        /// <summary>按事件路径播放一次非复用音效。</summary>
        /// <param name="eventPath">底层事件路径。</param>
        /// <param name="volume">最终播放音量。</param>
        /// <returns>事件有效并成功触发时返回 true。</returns>
        bool PlayEffectSound(string eventPath, float volume);

        /// <summary>创建底层音频监听对象所需的 GameObject。</summary>
        /// <returns>已挂载底层监听组件的根节点；失败时返回 null。</returns>
        GameObject CreateListener();

        /// <summary>释放后端缓存的全部音频实例与引用。</summary>
        void Release();
    }
}
