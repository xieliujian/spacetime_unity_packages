using System;
using UnityEngine;

namespace ST.Core
{
    /// <summary>音频模块使用的底层播放后端，用于隔离具体音频 SDK 与 Core 的编译依赖。</summary>
    public interface IAudioBackend
    {
        /// <summary>异步加载指定逻辑音频银行，成功或失败时只回调一次。</summary>
        /// <param name="resourcePath">相对资源根目录的逻辑路径，例如 audio/UI_01.bank。</param>
        /// <param name="loadSamples">是否同时加载采样数据。</param>
        /// <param name="onCompleted">加载完成回调；后端允许在方法返回前同步回调本地平台结果。</param>
        void LoadBank(string resourcePath, bool loadSamples, Action<bool> onCompleted);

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

        /// <summary>取消未完成的银行加载，并释放后端缓存的全部音频实例、银行与引用。</summary>
        void Release();
    }
}
