using ST.Core.Logging;
using ST.Core.UI;

namespace ST.Business.Login
{
    /// <summary>登录模块界面流程部分，通过 UIModule 从 UI Bundle 打开背景与登录表单。</summary>
    public partial class LoginModule
    {
        /// <summary>打开登录背景与登录表单；重复调用会直接复用现有界面。</summary>
        public void OpenLogin()
        {
            bool isOpen = this.isOpen;
            if (isOpen)
            {
                return;
            }

            bool hasUIModule = m_UIModule != null;
            if (!hasUIModule)
            {
                STLogger.LogError("[Login] 打开登录界面失败：UIModule 尚未创建。");
                return;
            }

            STLogger.LogInfo("[Login] 开始打开登录界面");
            // 配表加载后已校正过选择，这里再兜底一次，支持直接从编辑器预览或异常恢复。
            EnsureSelectedServer();
            RegisterPanelUIData();
            STLogger.LogInfo("[Login] 登录面板配置注册完成，开始加载背景与表单 Prefab");
            m_UIModule.OpenBottomPanel(LoginDefine.SHELL_UI_ID);
            STLogger.LogInfo("[Login] 已发起登录背景 Prefab 加载");
            m_UIModule.OpenPanel(LoginDefine.LOGIN_UI_ID);
            STLogger.LogInfo("[Login] 已发起登录表单 Prefab 加载");
        }

        /// <summary>通过 UIModule 关闭背景与登录表单。</summary>
        public void CloseLogin()
        {
            bool hasUIModule = m_UIModule != null;
            if (!hasUIModule)
            {
                return;
            }

            m_UIModule.ClosePanel(LoginDefine.LOGIN_UI_ID);
            m_UIModule.ClosePanel(LoginDefine.SHELL_UI_ID);
        }

        /// <summary>打开区服选择弹窗。</summary>
        public void OpenServerSelect()
        {
            LoginFormalPanel loginPanel = FindLoginPanel();
            bool hasPanel = loginPanel != null;
            if (!hasPanel)
            {
                return;
            }

            loginPanel.ShowServerSelect();
        }

        /// <summary>注册登录背景与登录表单的 UIData，资源路径与 GM 面板保持一致。</summary>
        void RegisterPanelUIData()
        {
            string panelPath = LoginDefine.PANEL_PATH;

            UIData shellData = new UIData();
            shellData.uiID = LoginDefine.SHELL_UI_ID;
            shellData.name = LoginDefine.SHELL_PANEL_FILENAME;
            shellData.path = panelPath;
            shellData.filename = LoginDefine.SHELL_PANEL_FILENAME;
            shellData.suffix = ".prefab";
            shellData.type = typeof(ShellPanel);
            shellData.sortLayer = PanelSortLayer.Bottom;
            shellData.cacheCount = 1;
            shellData.isSingleton = true;
            UIDataTable.Register(shellData);

            UIData loginData = new UIData();
            loginData.uiID = LoginDefine.LOGIN_UI_ID;
            loginData.name = LoginDefine.LOGIN_PANEL_FILENAME;
            loginData.path = panelPath;
            loginData.filename = LoginDefine.LOGIN_PANEL_FILENAME;
            loginData.suffix = ".prefab";
            loginData.type = typeof(LoginFormalPanel);
            loginData.sortLayer = PanelSortLayer.Auto;
            loginData.cacheCount = 1;
            loginData.isSingleton = true;
            UIDataTable.Register(loginData);
        }
    }
}
