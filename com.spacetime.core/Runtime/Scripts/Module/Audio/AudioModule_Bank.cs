using System;
using System.IO;
using ST.Core.Logging;
using UnityEngine;

namespace ST.Core
{
    /// <summary>音频模块的银行路径解析、加载、监听器创建与后端释放部分。</summary>
    public sealed partial class AudioModule
    {
        /// <summary>微信 WebGL 外部资源就绪后重新加载 UI 银行。</summary>
        /// <remarks>Android、iOS 等平台保持原启动时序，本方法直接返回，不改变原有同步加载行为。</remarks>
        public void ReloadUIBanks()
        {
            bool isAsyncPlatform = m_UseAsyncBankLoading;
            if (!isAsyncPlatform)
            {
                return;
            }

            m_IsBankLoadDeferred = false;
            m_BankLoadGeneration++;
            m_IsBankLoaded = false;
            STLogger.LogInfoF("[Audio] 资源已重载，开始重新加载 UI 银行，当前批次={0}。", m_BankLoadGeneration);
            ReleaseUIInstances();
            LoadUIBanksAsync();
        }

        /// <summary>微信 WebGL 外部资源阶段暂不加载 Bank，本地平台调用不改变原行为。</summary>
        public void DeferBankLoadUntilExternalResourceBootstrap()
        {
            bool isAsyncPlatform = m_UseAsyncBankLoading;
            if (isAsyncPlatform)
            {
                m_IsBankLoadDeferred = true;
            }
        }

        /// <summary>Android、iOS、Editor 与 Windows 原有的同步银行加载链路。</summary>
        void LoadUIBanks()
        {
            IAudioBackend backend = m_Backend;
            bool hasBackend = backend != null;
            if (!hasBackend)
            {
                STLogger.LogWarning("[Audio] 未注入底层音频后端，跳过 UI 银行加载。");
                return;
            }

            string bankRoot = FilePath.streamingAssetsPath;
            string bankDir = Path.Combine(bankRoot, AudioDefine.k_BankDir);
            string uiBankPath = Path.Combine(bankDir, AudioDefine.k_UIBank);
            string stringsBankPath = Path.Combine(bankDir, AudioDefine.k_UIStringsBank);

#if UNITY_ANDROID && !UNITY_EDITOR
            // 与参考工程一致：首包银行在 APK 内，用 android_asset 地址交给底层播放器。
            string androidBankDir = FileDefine.k_AndroidAssetUriPrefix + AudioDefine.k_BankDir;
            uiBankPath = androidBankDir + "/" + AudioDefine.k_UIBank;
            stringsBankPath = androidBankDir + "/" + AudioDefine.k_UIStringsBank;
#else
            bool isUIBankExists = File.Exists(uiBankPath);
            if (!isUIBankExists)
            {
                STLogger.LogWarningF("[Audio] UI 银行不存在：{0}", uiBankPath);
                return;
            }
#endif

            try
            {
                bool uiBankLoaded = backend.LoadBank(uiBankPath, true);
                bool isStringsBankExists = ShouldLoadStringsBank(stringsBankPath);
                bool canUseBank = uiBankLoaded;
                if (canUseBank && isStringsBankExists)
                {
                    canUseBank = backend.LoadBank(stringsBankPath, true);
                }

                m_IsBankLoaded = canUseBank;
                if (canUseBank)
                {
                    STLogger.LogInfoF("[Audio] UI 银行已加载：{0}", uiBankPath);
                }
                else
                {
                    STLogger.LogWarningF("[Audio] UI 银行加载失败：{0}", uiBankPath);
                }
            }
            catch (Exception exception)
            {
                m_IsBankLoaded = false;
                STLogger.LogException(exception);
            }
        }

        /// <summary>判断本地平台是否加载字符串银行，保持原有 Android 特判。</summary>
        /// <param name="stringsBankPath">字符串银行路径。</param>
        /// <returns>需要加载时返回 true。</returns>
        static bool ShouldLoadStringsBank(string stringsBankPath)
        {
            bool result = false;
#if UNITY_ANDROID && !UNITY_EDITOR
            result = true;
#else
            result = File.Exists(stringsBankPath);
#endif
            return result;
        }

        /// <summary>仅在微信 WebGL 链路中依次异步请求主银行与字符串银行。</summary>
        void LoadUIBanksAsync()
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

        /// <summary>把银行文件名拼成微信资源仓库中的逻辑路径。</summary>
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

        /// <summary>向后端发起一笔可取消的异步银行加载，并捕获同步异常。</summary>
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
                m_Backend.LoadBankAsync(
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

        /// <summary>让底层后端释放缓存的 UI 实例；WebGL 后端同时取消待处理加载并卸载银行。</summary>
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
