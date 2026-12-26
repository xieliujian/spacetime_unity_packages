using System;
using ST.Core.Logging;
using UnityEngine;

namespace ST.Core
{
    /// <summary>音频模块的银行路径解析、加载、监听器创建与后端释放部分。</summary>
    public sealed partial class AudioModule
    {
        /// <summary>外部资源就绪后重新加载 UI 银行。</summary>
        /// <remarks>
        /// 微信 Pkg 没有包内银行，首次启动必须在 Update 下载完成后调用；移动端发生资源更新时也通过
        /// 本方法释放旧银行并切换到新版本。加载在后台进行，期间播放请求会被忽略，不阻塞启动界面。
        /// </remarks>
        public void ReloadUIBanks()
        {
            m_IsBankLoadDeferred = false;
            m_BankLoadGeneration++;
            m_IsBankLoaded = false;
            STLogger.LogInfoF("[Audio] 资源已重载，开始重新加载 UI 银行，当前批次={0}。", m_BankLoadGeneration);
            ReleaseUIInstances();
            LoadUIBanks();
        }

        /// <summary>外部资源阶段暂不加载 Bank，等待资源更新完成后显式重载。</summary>
        public void DeferBankLoadUntilExternalResourceBootstrap()
        {
            m_IsBankLoadDeferred = true;
        }

        /// <summary>依次请求主银行与字符串银行，全部成功后启用音效播放。</summary>
        void LoadUIBanks()
        {
            IAudioBackend backend = m_Backend;
            bool hasBackend = backend != null;
            if (!hasBackend)
            {
                STLogger.LogWarning("[Audio] 未注入底层音频后端，跳过 UI 银行加载。");
                return;
            }

            m_IsBankLoaded = false;
            int generation = ++m_BankLoadGeneration;
            STLogger.LogInfoF(
                "[Audio] 开始加载 UI 银行批次={0}：{1} -> {2}",
                generation,
                GetBankResourcePath(AudioDefine.k_UIBank),
                GetBankResourcePath(AudioDefine.k_UIStringsBank));
            RequestBankLoad(GetBankResourcePath(AudioDefine.k_UIBank), true, generation, OnUIBankLoaded);
        }

        /// <summary>把银行文件名拼成稳定的逻辑资源路径。</summary>
        static string GetBankResourcePath(string bankName)
        {
            return AudioDefine.k_BankDir + "/" + bankName;
        }

        /// <summary>银行加载回调所属批次仍有效时检查结果，并继续加载字符串银行。</summary>
        void OnUIBankLoaded(int generation, bool succeeded)
        {
            bool isCurrent = generation == m_BankLoadGeneration;
            if (!isCurrent)
            {
                return;
            }

            if (!succeeded)
            {
                FailBankLoad(generation, GetBankResourcePath(AudioDefine.k_UIBank));
                return;
            }

            RequestBankLoad(
                GetBankResourcePath(AudioDefine.k_UIStringsBank),
                false,
                generation,
                OnUIStringsBankLoaded);
        }

        /// <summary>字符串银行成功后启用音效，失败时保持关闭并记录逻辑路径。</summary>
        void OnUIStringsBankLoaded(int generation, bool succeeded)
        {
            bool isCurrent = generation == m_BankLoadGeneration;
            if (!isCurrent)
            {
                return;
            }

            if (!succeeded)
            {
                FailBankLoad(generation, GetBankResourcePath(AudioDefine.k_UIStringsBank));
                return;
            }

            m_IsBankLoaded = true;
            STLogger.LogInfoF(
                "[Audio] UI 银行加载完成，音效已启用：批次={0}，{1}，{2}",
                generation,
                GetBankResourcePath(AudioDefine.k_UIBank),
                GetBankResourcePath(AudioDefine.k_UIStringsBank));
        }

        /// <summary>向后端发起一笔可取消的银行加载，并捕获同步异常。</summary>
        void RequestBankLoad(
            string resourcePath,
            bool loadSamples,
            int generation,
            Action<int, bool> onCompleted)
        {
            try
            {
                STLogger.LogInfoF(
                    "[Audio] 请求加载 Bank：{0}，loadSamples={1}，批次={2}",
                    resourcePath,
                    loadSamples,
                    generation);
                m_Backend.LoadBank(
                    resourcePath,
                    loadSamples,
                    succeeded => onCompleted(generation, succeeded));
            }
            catch (Exception exception)
            {
                if (generation == m_BankLoadGeneration)
                {
                    STLogger.LogException(exception);
                    FailBankLoad(generation, resourcePath);
                }
            }
        }

        /// <summary>标记当前批次加载失败，避免旧回调影响后续重载。</summary>
        void FailBankLoad(int generation, string resourcePath)
        {
            bool isCurrent = generation == m_BankLoadGeneration;
            if (!isCurrent)
            {
                return;
            }

            m_IsBankLoaded = false;
            STLogger.LogWarningF(
                "[Audio] UI 银行加载失败，音效保持关闭：{0}，批次={1}",
                resourcePath,
                generation);
        }

        /// <summary>让底层后端取消待处理加载，并释放全部缓存的 UI 实例与银行。</summary>
        void ReleaseUIInstances()
        {
            IAudioBackend backend = m_Backend;
            bool hasBackend = backend != null;
            if (!hasBackend)
            {
                return;
            }

            try
            {
                backend.Release();
            }
            catch (Exception exception)
            {
                STLogger.LogException(exception);
            }
        }

        /// <summary>让底层后端创建监听器，并由模块统一管理其生命周期。</summary>
        void CreateListener()
        {
            bool hasListener = m_ListenerObject != null;
            if (hasListener)
            {
                return;
            }

            IAudioBackend backend = m_Backend;
            bool hasBackend = backend != null;
            if (!hasBackend)
            {
                return;
            }

            GameObject listener = backend.CreateListener();
            bool hasCreated = listener != null;
            m_ListenerObject = listener;
            if (hasCreated)
            {
                UnityEngine.Object.DontDestroyOnLoad(listener);
            }
        }
    }
}
