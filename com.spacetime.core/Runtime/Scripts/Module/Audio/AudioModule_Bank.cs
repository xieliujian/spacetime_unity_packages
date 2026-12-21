using System;
using System.IO;
using ST.Core.Logging;
using UnityEngine;

namespace ST.Core
{
    /// <summary>音频模块的银行路径解析、加载、监听器创建与后端释放部分。</summary>
    public sealed partial class AudioModule
    {
        /// <summary>从 BuildRes 的 audio 目录加载 UI 音效银行，银行缺失时只记录警告。</summary>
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

        /// <summary>判断是否加载字符串银行，Android 的包内路径不能用 File.Exists 判断。</summary>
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

        /// <summary>让底层后端释放全部缓存的 UI 事件实例。</summary>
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
