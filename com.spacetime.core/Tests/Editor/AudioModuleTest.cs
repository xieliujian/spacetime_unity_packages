using System;
using System.Collections.Generic;
using NUnit.Framework;
using ST.Core.Launch;
using ST.Core.ResourceHotUpdate;
using UnityEngine;

namespace ST.Core.Tests
{
    /// <summary>验证音频模块异步加载、失败阻断、重载与关闭取消行为。</summary>
    public sealed class AudioModuleTest
    {
        /// <summary>创建音频模块并在测试结束后关闭，避免全局事件订阅残留。</summary>
        AudioModule CreateModule(FakeAudioBackend backend)
        {
            AudioModule module = new AudioModule(backend, true);
            module.DoInit();
            return module;
        }

        /// <summary>主银行和字符串银行依次加载成功后才允许播放。</summary>
        [Test]
        public void BanksBecomeUsableOnlyAfterBothLoadsSucceed()
        {
            FakeAudioBackend backend = new FakeAudioBackend();
            AudioModule module = CreateModule(backend);
            try
            {
                Assert.AreEqual(1, backend.requests.Count);
                Assert.AreEqual("audio/UI_01.bank", backend.requests[0].resourcePath);
                Assert.IsTrue(backend.requests[0].loadSamples);

                backend.requests[0].Complete(true);
                Assert.AreEqual(2, backend.requests.Count);
                Assert.AreEqual("audio/UI_01.strings.bank", backend.requests[1].resourcePath);
                Assert.IsFalse(backend.requests[1].loadSamples);

                module.PlayUI(AudioID.CommonOperate);
                Assert.AreEqual(0, backend.playCount);

                backend.requests[1].Complete(true);
                module.PlayUI(AudioID.CommonOperate);
                Assert.AreEqual(1, backend.playCount);
            }
            finally
            {
                module.DoClose();
            }
        }

        /// <summary>字符串银行失败时保持关闭，并忽略此前待处理回调造成的重复加载。</summary>
        [Test]
        public void FailedStringsBankKeepsPlaybackDisabled()
        {
            FakeAudioBackend backend = new FakeAudioBackend();
            AudioModule module = CreateModule(backend);
            try
            {
                backend.requests[0].Complete(true);
                backend.requests[1].Complete(false);

                module.PlayUI(AudioID.CommonOperate);

                Assert.AreEqual(0, backend.playCount);
                Assert.AreEqual(2, backend.requests.Count);
            }
            finally
            {
                module.DoClose();
            }
        }

        /// <summary>外部资源尚未就绪时跳过首加载，显式重载后只接受新一批回调。</summary>
        [Test]
        public void DeferredReloadIgnoresLateCallbacksFromPreviousBatch()
        {
            FakeAudioBackend backend = new FakeAudioBackend();
            AudioModule module = new AudioModule(backend, true);
            module.DeferBankLoadUntilExternalResourceBootstrap();
            module.DoInit();
            try
            {
                Assert.AreEqual(0, backend.requests.Count);

                module.ReloadUIBanks();
                Assert.AreEqual(1, backend.requests.Count);
                Assert.AreEqual(1, backend.releaseCount);
                FakeBankRequest firstBatch = backend.requests[0];

                module.ReloadUIBanks();
                Assert.AreEqual(2, backend.requests.Count);
                firstBatch.Complete(true);
                Assert.AreEqual(2, backend.requests.Count);
                module.PlayUI(AudioID.CommonOperate);
                Assert.AreEqual(0, backend.playCount);

                backend.requests[1].Complete(true);
                Assert.AreEqual(3, backend.requests.Count);
                backend.requests[2].Complete(true);
                module.PlayUI(AudioID.CommonOperate);
                Assert.AreEqual(1, backend.playCount);
            }
            finally
            {
                module.DoClose();
            }
        }

        /// <summary>关闭后端后到达的加载成功回调不能重新启用播放。</summary>
        [Test]
        public void CloseRejectsPendingBankCallback()
        {
            FakeAudioBackend backend = new FakeAudioBackend();
            AudioModule module = CreateModule(backend);
            FakeBankRequest request = backend.requests[0];

            module.DoClose();
            request.Complete(true);
            module.PlayUI(AudioID.CommonOperate);

            Assert.GreaterOrEqual(backend.releaseCount, 1);
            Assert.AreEqual(0, backend.playCount);
            Assert.AreEqual(1, backend.requests.Count);
        }

        /// <summary>微信无包内基线启动由 GameWorld 延迟音频加载，等待外部资源阶段显式重载。</summary>
        [Test]
        public void GameWorldDefersAudioForExternalOnlyProvider()
        {
            FakeAudioBackend backend = new FakeAudioBackend();
            AudioModule audioModule = new AudioModule(backend, true);
            LaunchModule launchModule = new LaunchModule();
            launchModule.SetResourceHotUpdateRuntimeProvider(
                new FakeResourceHotUpdateRuntimeProvider(false, null, false));
            List<ILogicModule> modules = new List<ILogicModule>(2);
            modules.Add(audioModule);
            modules.Add(launchModule);
            GameWorld gameWorld = new GameWorld();

            try
            {
                gameWorld.DoInit(modules);

                Assert.IsTrue(launchModule.requiresExternalResourceBootstrap);
                Assert.AreEqual(0, backend.requests.Count);

                audioModule.ReloadUIBanks();

                Assert.AreEqual(1, backend.requests.Count);
                Assert.AreEqual("audio/UI_01.bank", backend.requests[0].resourcePath);
            }
            finally
            {
                gameWorld.DoClose();
            }
        }

        /// <summary>非 WebGL 默认构造继续走原同步路径加载，不进入微信异步状态机。</summary>
        [Test]
        public void LocalPlatformKeepsSynchronousBankLoading()
        {
            FakeAudioBackend backend = new FakeAudioBackend();
            AudioModule module = new AudioModule(backend);
            module.DoInit();
            try
            {
                Assert.AreEqual(0, backend.requests.Count);
                Assert.AreEqual(2, backend.syncPaths.Count);
                StringAssert.EndsWith("/audio/UI_01.bank", backend.syncPaths[0].Replace('\\', '/'));
                Assert.IsTrue(backend.syncPaths[1].EndsWith("UI_01.strings.bank"));

                module.PlayUI(AudioID.CommonOperate);

                Assert.AreEqual(1, backend.playCount);
            }
            finally
            {
                module.DoClose();
            }
        }

        /// <summary>异步测试后端记录每次请求，并由测试精确控制回调完成时机。</summary>
        sealed class FakeAudioBackend : IAudioBackend
        {
            /// <summary>按调用顺序保存的银行加载请求。</summary>
            public readonly List<FakeBankRequest> requests = new List<FakeBankRequest>();

            /// <summary>成功播放 UI 音效的次数。</summary>
            public int playCount;

            /// <summary>按调用顺序保存的本地同步加载路径。</summary>
            public readonly List<string> syncPaths = new List<string>();

            /// <summary>释放后端状态的次数。</summary>
            public int releaseCount;

            /// <summary>记录请求但不立即完成。</summary>
            public bool LoadBank(string bankPath, bool loadSamples)
            {
                syncPaths.Add(bankPath);
                return true;
            }

            /// <summary>记录微信异步加载请求但不立即完成。</summary>
            public void LoadBankAsync(string resourcePath, bool loadSamples, Action<bool> onCompleted)
            {
                requests.Add(new FakeBankRequest(resourcePath, loadSamples, onCompleted));
            }

            /// <summary>记录 UI 播放调用。</summary>
            public bool PlayUISound(AudioID audioID, string eventPath, float volume)
            {
                playCount++;
                return true;
            }

            /// <summary>测试不触发一次性非 UI 音效。</summary>
            public bool PlayEffectSound(string eventPath, float volume)
            {
                return true;
            }

            /// <summary>EditMode 不创建真实监听对象，避免调用仅播放模式可用的 DontDestroyOnLoad。</summary>
            public GameObject CreateListener()
            {
                return null;
            }

            /// <summary>记录后端释放次数。</summary>
            public void Release()
            {
                releaseCount++;
            }
        }

        /// <summary>一次可控完成的银行加载请求。</summary>
        sealed class FakeBankRequest
        {
            /// <summary>完成状态，防止同一请求重复回调。</summary>
            bool m_IsCompleted;

            /// <summary>加载完成回调。</summary>
            readonly Action<bool> m_OnCompleted;

            /// <summary>创建测试请求。</summary>
            public FakeBankRequest(string resourcePath, bool loadSamples, Action<bool> onCompleted)
            {
                this.resourcePath = resourcePath;
                this.loadSamples = loadSamples;
                m_OnCompleted = onCompleted;
            }

            /// <summary>传给后端的逻辑资源路径。</summary>
            public string resourcePath { get; private set; }

            /// <summary>传给后端的采样加载开关。</summary>
            public bool loadSamples { get; private set; }

            /// <summary>按给定结果完成一次请求。</summary>
            public void Complete(bool succeeded)
            {
                if (m_IsCompleted)
                {
                    return;
                }

                m_IsCompleted = true;
                m_OnCompleted(succeeded);
            }
        }
    }
}
