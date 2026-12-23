using System.Collections.Generic;
using ST.Core.Launch;
using ST.Core.ResourceHotUpdate;
using UnityEngine;

namespace ST.Business.Login
{
    /// <summary>登录模块区服数据部分，负责接收配表适配器数据、维护区服列表与本地持久化状态。</summary>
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

            m_VersionText = BuildClientVersionText();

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

        /// <summary>读取只包含客户端版本的版本文本，资源版本在最终展示时统一追加。</summary>
        /// <returns>例如 v0.0.55。</returns>
        static string BuildClientVersionText()
        {
            string version = Application.version;
            bool isVersionEmpty = string.IsNullOrEmpty(version);
            string versionText = "v0.0.0";
            if (!isVersionEmpty)
            {
                versionText = string.Format("v{0}", version);
            }

            return versionText;
        }

        /// <summary>在调用方提供的客户端版本号后追加当前与目标资源版本。</summary>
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
                versionText = string.Format("{0}  r{1}-{2}", versionText, activeVersion, targetVersion);
            }
            else if (hasResourceVersion)
            {
                versionText = string.Format("{0}  r{1}", versionText, activeVersion);
            }

            return versionText;
        }

        /// <summary>用配表适配器提供的数据替换区服列表，并修正当前选中区服。</summary>
        /// <param name="servers">配表转换得到的区服数据。</param>
        public void ReplaceServers(List<LoginServerInfo> servers)
        {
            m_Servers.Clear();
            bool hasServers = servers != null;
            if (hasServers)
            {
                for (int i = 0; i < servers.Count; ++i)
                {
                    LoginServerInfo source = servers[i];
                    bool isSourceNull = source == null;
                    if (isSourceNull)
                    {
                        continue;
                    }

                    LoginServerInfo server = CopyServer(source);
                    bool isNameEmpty = string.IsNullOrEmpty(server.name);
                    if (isNameEmpty)
                    {
                        server.name = string.Format("区服{0}", server.id);
                    }

                    m_Servers.Add(server);
                }
            }

            bool isListEmpty = m_Servers.Count == 0;
            if (isListEmpty)
            {
                SetDefaultServers();
            }

            EnsureSelectedServer();
            m_ServerChangedEvent.Invoke();
        }

        /// <summary>复制一条区服数据，避免登录模块持有配表适配器的临时对象。</summary>
        /// <param name="source">配表适配器生成的源数据。</param>
        /// <returns>可以保存到登录模块中的区服数据副本。</returns>
        static LoginServerInfo CopyServer(LoginServerInfo source)
        {
            LoginServerInfo server = new LoginServerInfo();
            server.id = source.id;
            server.name = source.name;
            server.ip = source.ip;
            server.port = source.port;
            server.loadState = source.loadState;
            server.isNew = source.isNew;
            return server;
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
