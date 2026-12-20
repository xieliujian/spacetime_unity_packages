using System;
using ST.Core;
using ST.Core.Launch;
using ST.Core.Logging;
using ST.Core.ResourceHotUpdate;
using UnityEngine;

namespace ST.Business.Login
{
    /// <summary>登录模块配置与区服加载部分，负责读取 UI Bundle 区服配置和本地持久化状态。</summary>
    public partial class LoginModule
    {
        /// <summary>读取账号、区服与协议等本地状态。</summary>
        void LoadPersistentState()
        {
            m_GameTitle = LoginDefine.DEFAULT_GAME_TITLE;
            m_LegalText = LoginDefine.DEFAULT_LEGAL_TEXT;
            m_NoticeTitle = LoginDefine.DEFAULT_NOTICE_TITLE;
            m_NoticeContent = LoginDefine.DEFAULT_NOTICE_CONTENT;
            m_ProtocolTitle = LoginDefine.DEFAULT_PROTOCOL_TITLE;
            m_ProtocolContent = LoginDefine.DEFAULT_PROTOCOL_CONTENT;
            m_PrivacyTitle = LoginDefine.DEFAULT_PRIVACY_TITLE;
            m_PrivacyContent = LoginDefine.DEFAULT_PRIVACY_CONTENT;
            m_ProtocolUrl = string.Empty;
            m_PrivacyUrl = string.Empty;
            m_IsbnText = string.Empty;
            m_IsNeedInputAccount = true;
            m_ShowAdultButton = false;

            m_VersionText = BuildRuntimeVersionText();

            string savedAccount = PlayerPrefs.GetString(LoginDefine.ACCOUNT_KEY, string.Empty);
            bool isSavedAccountEmpty = string.IsNullOrEmpty(savedAccount);
            if (isSavedAccountEmpty)
            {
                savedAccount = LoginDefine.DEFAULT_ACCOUNT;
            }

            m_Account = savedAccount;

            int savedAgreement = PlayerPrefs.GetInt(LoginDefine.AGREEMENT_KEY, 0);
            m_IsAgreeProtocol = (savedAgreement == 1);
            m_SelectedServerId = PlayerPrefs.GetInt(LoginDefine.SERVER_ID_KEY, 0);
        }

        /// <summary>组合客户端版本与当前已生效的资源版本，供登录界面左下角展示。</summary>
        /// <returns>例如 v0.0.53  r2-1；目标版本未知时只显示当前资源版本。</returns>
        internal static string BuildRuntimeVersionText()
        {
            string version = Application.version;
            bool isVersionEmpty = string.IsNullOrEmpty(version);
            string versionText = "v0.0.0";
            if (!isVersionEmpty)
            {
                versionText = string.Format("v{0}", version);
            }

            string result = AppendResourceVersion(versionText);
            return result;
        }

        /// <summary>在调用方提供的客户端版本号后追加目标与当前资源版本。</summary>
        /// <param name="clientVersionText">登录模块维护的客户端版本文本。</param>
        /// <returns>统一格式的完整版本文本。</returns>
        internal static string AppendResourceVersion(string clientVersionText)
        {
            string versionText = clientVersionText;
            if (versionText == null)
            {
                versionText = "v0.0.0";
            }

            int activeVersion = 0;
            int targetVersion = 0;
            LaunchModule launchModule = LaunchModule.S;
            bool hasLaunchModule = launchModule != null;
            bool isHotUpdateEnabled = hasLaunchModule && launchModule.isResourceHotUpdateEnabled;
            if (isHotUpdateEnabled)
            {
                ResourceHotUpdateSnapshot snapshot = launchModule.resourceUpdateSnapshot;
                activeVersion = snapshot.activeVersion;
                targetVersion = snapshot.targetVersion;
            }

            bool hasResourceVersion = activeVersion > 0;
            bool hasTargetVersion = targetVersion > 0;
            bool hasVersionRange = hasTargetVersion && hasResourceVersion;
            if (hasVersionRange)
            {
                versionText = string.Format("{0}  r{1}-{2}", versionText, targetVersion, activeVersion);
            }
            else if (hasResourceVersion)
            {
                versionText = string.Format("{0}  r{1}", versionText, activeVersion);
            }

            return versionText;
        }

        /// <summary>通过资源模块读取区服配置；文件缺失或解析失败时使用内置默认区服。</summary>
        void LoadServerConfig()
        {
            ResourceModule resourceModule = m_ResourceModule;
            bool hasResourceModule = resourceModule != null;
            object configObject = null;
            if (hasResourceModule)
            {
                configObject = resourceModule.LoadResourceSync(LoginDefine.SERVER_CONFIG_PATH,
                    LoginDefine.SERVER_CONFIG_FILENAME, ".json", ResourceType.TextAsset);
            }

            TextAsset configAsset = configObject as TextAsset;
            bool hasConfigAsset = configAsset != null;
            if (!hasConfigAsset)
            {
                STLogger.LogWarningF("[Login] 区服配置缺失：{0}{1}.json", LoginDefine.SERVER_CONFIG_PATH,
                    LoginDefine.SERVER_CONFIG_FILENAME);
                SetDefaultServers();
                return;
            }

            LoginServerConfig config = null;
            try
            {
                string content = configAsset.text;
                config = JsonUtility.FromJson<LoginServerConfig>(content);
            }
            catch (Exception exception)
            {
                STLogger.LogErrorF("[Login] 区服配置解析失败：{0}", exception);
            }

            bool hasConfig = config != null;
            bool hasServers = hasConfig && config.servers != null && config.servers.Length > 0;
            if (!hasServers)
            {
                SetDefaultServers();
                return;
            }

            m_Servers.Clear();
            for (int i = 0; i < config.servers.Length; ++i)
            {
                LoginServerInfo server = config.servers[i];
                bool isServerNull = server == null;
                if (isServerNull)
                {
                    continue;
                }

                bool isNameEmpty = string.IsNullOrEmpty(server.name);
                if (isNameEmpty)
                {
                    server.name = string.Format("区服{0}", server.id);
                }

                m_Servers.Add(server);
            }

            bool isListEmpty = m_Servers.Count == 0;
            if (isListEmpty)
            {
                SetDefaultServers();
            }
        }

        /// <summary>写入一个可用的默认区服，保证登录界面始终有可选区服。</summary>
        void SetDefaultServers()
        {
            m_Servers.Clear();

            LoginServerInfo server = new LoginServerInfo();
            server.id = 1;
            server.name = "主干测试1服";
            server.ip = "127.0.0.1";
            server.port = 7000;
            server.loadState = (int)LoginServerLoadState.Smooth;
            server.isNew = true;
            m_Servers.Add(server);
        }

        /// <summary>确保当前区服存在于列表中。</summary>
        void EnsureSelectedServer()
        {
            bool isListEmpty = m_Servers.Count == 0;
            if (isListEmpty)
            {
                m_SelectedServerId = 0;
                return;
            }

            LoginServerInfo selected = FindServer(m_SelectedServerId);
            bool hasSelected = selected != null;
            if (hasSelected)
            {
                return;
            }

            LoginServerInfo firstServer = m_Servers[0];
            m_SelectedServerId = firstServer.id;
            PlayerPrefs.SetInt(LoginDefine.SERVER_ID_KEY, m_SelectedServerId);
            PlayerPrefs.Save();
        }
    }
}
