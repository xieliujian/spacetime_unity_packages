using System;
using System.Collections.Generic;
using System.Text;
using ST.Core;
using ST.Core.Logging;
using ST.Core.UI;
using UnityEngine;

namespace ST.Business.GM
{
    /// <summary>
    /// GM 调试模块，负责命令注册、执行、输出、历史、收藏与 GM 面板的打开关闭。
    /// <para>
    /// 模块需要在游戏启动器的业务模块列表中创建并注册。面板通过 <see cref="S"/> 访问本模块。
    /// 配表预设命令由工程通过 <see cref="SetCommandPresets"/> 推送。
    /// </para>
    /// </summary>
    public partial class GMModule : ILogicModule
    {
        /// <summary>命令参数分隔符。</summary>
        static readonly char[] s_SpaceSeparators = new char[] { ' ' };

        /// <summary>未知命令提示格式。</summary>
        const string UNKNOWN_COMMAND_TIP = "未知命令：{0}，输入 help 查看全部命令。";

        /// <summary>创建模块并登记为全局实例。</summary>
        public GMModule()
        {
            s_Instance = this;
        }

        /// <summary>
        /// 注册一条 GM 命令。重复注册同名命令时覆盖旧回调。
        /// </summary>
        /// <param name="command">命令名，不含参数。</param>
        /// <param name="handler">命令执行回调，参数为按空格拆分后的完整参数。</param>
        /// <param name="buttonName">面板显示名，为空时使用命令名。</param>
        /// <param name="description">命令说明。</param>
        /// <param name="showInGUI">是否在命令列表中显示。</param>
        public void RegisterCommand(string command, Run<string[]> handler,
            string buttonName = "", string description = "", bool showInGUI = true)
        {
            bool isCommandEmpty = string.IsNullOrEmpty(command);
            if (isCommandEmpty)
            {
                STLogger.LogWarning("GMModule.RegisterCommand 收到空命令名，已忽略。");
                return;
            }

            bool hasHandler = handler != null;
            if (!hasHandler)
            {
                STLogger.LogWarningF("GMModule.RegisterCommand 没有处理回调：{0}", command);
                return;
            }

            string commandKey = command.Trim();
            bool isKeyEmpty = commandKey.Length == 0;
            if (isKeyEmpty)
            {
                return;
            }

            GMCommandInfo info = new GMCommandInfo();
            info.command = commandKey;
            info.buttonName = buttonName;
            info.description = description;
            info.menuID = GMDefine.MENU_CLIENT;
            info.isPreset = false;
            info.handler = handler;

            bool isReplaced = m_CommandMap.ContainsKey(commandKey);
            if (isReplaced)
            {
                STLogger.LogWarningF("GM 命令重复注册，已覆盖：{0}", commandKey);
            }
            else
            {
                m_CommandOrder.Add(commandKey);
            }

            m_CommandMap[commandKey] = info;
            m_CommandsChangedEvent.Invoke();
        }

        /// <summary>
        /// 注销一条 GM 命令。
        /// </summary>
        /// <param name="command">命令名。</param>
        public void UnregisterCommand(string command)
        {
            bool isCommandEmpty = string.IsNullOrEmpty(command);
            if (isCommandEmpty)
            {
                return;
            }

            bool isRemoved = m_CommandMap.Remove(command);
            if (!isRemoved)
            {
                return;
            }

            m_CommandOrder.Remove(command);
            m_CommandsChangedEvent.Invoke();
        }

        /// <summary>
        /// 执行一条 GM 命令。未注册的命令交给兜底处理，没有兜底时输出错误提示。
        /// </summary>
        /// <param name="commandLine">完整命令文本。</param>
        /// <returns>命令被处理时返回 true。</returns>
        public bool ExecuteCommand(string commandLine)
        {
            string normalized = NormalizeCommand(commandLine);
            bool isEmpty = normalized.Length == 0;
            if (isEmpty)
            {
                return false;
            }

            bool isExecuted = false;
            string[] parts = normalized.Split(s_SpaceSeparators, StringSplitOptions.RemoveEmptyEntries);
            bool hasParts = parts.Length > 0;
            if (!hasParts)
            {
                return isExecuted;
            }

            AddOutput(string.Format("> {0}", normalized));
            AddHistory(normalized);

            string commandKey = parts[0];
            GMCommandInfo info;
            bool isRegistered = m_CommandMap.TryGetValue(commandKey, out info);
            if (isRegistered)
            {
                bool hasHandler = info.handler != null;
                if (hasHandler)
                {
                    try
                    {
                        info.handler(parts);
                    }
                    catch (Exception exception)
                    {
                        STLogger.LogErrorF("GM 命令执行异常：{0}，{1}", commandKey, exception);
                        AddOutput(string.Format("[异常] {0}", exception.Message));
                    }
                }

                isExecuted = true;
                return isExecuted;
            }

            Run<string[]> fallbackHandler = m_UnhandledCommandHandler;
            bool hasFallback = fallbackHandler != null;
            if (hasFallback)
            {
                try
                {
                    fallbackHandler(parts);
                }
                catch (Exception exception)
                {
                    STLogger.LogErrorF("GM 兜底命令执行异常：{0}，{1}", commandKey, exception);
                    AddOutput(string.Format("[异常] {0}", exception.Message));
                }

                isExecuted = true;
                return isExecuted;
            }

            AddOutput(string.Format(UNKNOWN_COMMAND_TIP, commandKey));
            return isExecuted;
        }

        /// <summary>
        /// 向输出区追加文本，支持多行内容。
        /// </summary>
        /// <param name="message">要追加的文本。</param>
        public void AddOutput(string message)
        {
            bool isMessageEmpty = string.IsNullOrEmpty(message);
            if (isMessageEmpty)
            {
                return;
            }

            string[] lines = message.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].TrimEnd('\r');
                m_OutputLines.Add(line);
                m_OutputCharCount += line.Length + 1;
            }

            TrimOutput();
            RebuildOutputText();
            m_OutputChangedEvent.Invoke();
        }

        /// <summary>清空输出区。</summary>
        public void ClearOutput()
        {
            m_OutputLines.Clear();
            m_OutputBuilder.Clear();
            m_OutputText = string.Empty;
            m_OutputCharCount = 0;
            m_OutputChangedEvent.Invoke();
        }

        /// <summary>打开 GM 面板。</summary>
        public void OpenGMBox()
        {
            UIModule uiModule = UIModule.S;
            bool hasUIModule = uiModule != null;
            if (!hasUIModule)
            {
                STLogger.LogError("GMModule.OpenGMBox 失败：UIModule 尚未创建。");
                return;
            }

            bool isOpened = m_IsPanelOpen;
            if (isOpened)
            {
                return;
            }

            RegisterPanelUIData();
            int panelID = uiModule.OpenTopPanel(m_PanelUIID);
            bool isOpenSucceeded = panelID >= 0;
            if (!isOpenSucceeded)
            {
                STLogger.LogErrorF("GMModule.OpenGMBox 失败：uiID={0}，请检查 GMBoxPanel 的加载路径 {1}{2}。",
                    m_PanelUIID, m_PanelPath, m_PanelFilename);
            }
        }

        /// <summary>关闭 GM 面板。</summary>
        public void CloseGMBox()
        {
            UIModule uiModule = UIModule.S;
            bool hasUIModule = uiModule != null;
            if (!hasUIModule)
            {
                return;
            }

            uiModule.ClosePanel(m_PanelUIID);
        }

        /// <summary>切换 GM 面板的打开状态。</summary>
        public void ToggleGMBox()
        {
            bool isOpened = m_IsPanelOpen;
            if (isOpened)
            {
                CloseGMBox();
            }
            else
            {
                OpenGMBox();
            }
        }

        /// <summary>
        /// 配置 GM 面板的 UIData 路径与 ID，并立即重新注册。
        /// </summary>
        /// <param name="path">Prefab 所在目录，末尾斜杠会自动补全。</param>
        /// <param name="filename">Prefab 文件名，不含扩展名。</param>
        /// <param name="uiID">面板 UIData 整型 ID。</param>
        public void ConfigurePanel(string path, string filename, int uiID = GMDefine.PANEL_UI_ID)
        {
            bool hasPath = !string.IsNullOrEmpty(path);
            if (hasPath)
            {
                m_PanelPath = path;
            }

            bool hasFilename = !string.IsNullOrEmpty(filename);
            if (hasFilename)
            {
                m_PanelFilename = filename;
            }

            m_PanelUIID = uiID;
            RegisterPanelUIData();
        }

        /// <summary>通知模块面板已经打开，并输出面板显示状态。</summary>
        public void NotifyPanelOpened()
        {
            m_IsPanelOpen = true;
            STLogger.LogInfo("[GM] 面板已打开");

            UIModule uiModule = UIModule.S;
            bool hasUIModule = uiModule != null;
            if (!hasUIModule)
            {
                return;
            }

            GMBoxPanel panel = uiModule.FindPanel<GMBoxPanel>();
            LogPanelState(panel);
        }

        /// <summary>通知模块面板已经关闭。</summary>
        public void NotifyPanelClosed()
        {
            m_IsPanelOpen = false;
            STLogger.LogInfo("[GM] 面板已关闭");
        }

        /// <summary>输出面板实例的尺寸、缩放与 Canvas 状态，便于定位显示问题。</summary>
        /// <param name="panel">当前打开的 GM 面板实例，未找到时为 <c>null</c>。</param>
        void LogPanelState(GMBoxPanel panel)
        {
            bool hasPanel = panel != null;
            if (!hasPanel)
            {
                STLogger.LogWarning("[GM] 未找到 GMBoxPanel 实例");
                return;
            }

            RectTransform rect = panel.GetComponent<RectTransform>();
            bool hasRect = rect != null;
            string sizeText = "no-rect";
            string scaleText = "no-rect";
            string positionText = "no-rect";
            if (hasRect)
            {
                sizeText = rect.rect.size.ToString();
                scaleText = rect.lossyScale.ToString();
                positionText = rect.position.ToString();
            }

            STLogger.LogInfoF("[GM] 面板状态 active={0} layer={1} size={2} scale={3} pos={4}",
                panel.gameObject.activeInHierarchy,
                panel.gameObject.layer,
                sizeText,
                scaleText,
                positionText);

            Canvas canvas = panel.GetComponent<Canvas>();
            bool hasCanvas = canvas != null;
            bool isCanvasEnabled = hasCanvas && canvas.enabled;
            int sortingOrder = -1;
            bool isOverrideSorting = false;
            string renderModeText = "null";
            string canvasCameraName = "null";
            if (hasCanvas)
            {
                sortingOrder = canvas.sortingOrder;
                isOverrideSorting = canvas.overrideSorting;
                renderModeText = canvas.renderMode.ToString();

                Camera canvasCamera = canvas.worldCamera;
                bool hasCanvasCamera = canvasCamera != null;
                if (hasCanvasCamera)
                {
                    canvasCameraName = canvasCamera.name;
                }
            }

            STLogger.LogInfoF("[GM] 面板 Canvas={0} order={1} override={2} camera={3} mode={4}",
                isCanvasEnabled,
                sortingOrder,
                isOverrideSorting,
                canvasCameraName,
                renderModeText);

            Camera mainCamera = Camera.main;
            bool hasMainCamera = mainCamera != null;
            string mainCameraName = "null";
            if (hasMainCamera)
            {
                mainCameraName = mainCamera.name;
            }

            STLogger.LogInfoF("[GM] 相机 main={0} 面板相机={1}", mainCameraName, canvasCameraName);
        }

        /// <summary>把面板 UIData 注册到 UI 配置表。</summary>
        void RegisterPanelUIData()
        {
            string path = m_PanelPath;
            bool isPathEmpty = string.IsNullOrEmpty(path);
            if (isPathEmpty)
            {
                path = GMDefine.PANEL_PATH;
            }

            bool hasTrailingSlash = path.EndsWith("/", StringComparison.Ordinal);
            if (!hasTrailingSlash)
            {
                path = path + "/";
            }

            string filename = m_PanelFilename;
            bool isFilenameEmpty = string.IsNullOrEmpty(filename);
            if (isFilenameEmpty)
            {
                filename = GMDefine.PANEL_FILENAME;
            }

            UIData data = new UIData();
            data.uiID = m_PanelUIID;
            data.name = filename;
            data.path = path;
            data.filename = filename;
            data.suffix = GMDefine.PANEL_SUFFIX;
            data.type = typeof(GMBoxPanel);
            data.sortLayer = PanelSortLayer.Top;
            data.cacheCount = 1;
            data.isSingleton = true;
            UIDataTable.Register(data);
        }

        /// <summary>把命令加入历史并持久化。</summary>
        /// <param name="command">完整命令文本。</param>
        void AddHistory(string command)
        {
            bool isCommandEmpty = string.IsNullOrEmpty(command);
            if (isCommandEmpty)
            {
                return;
            }

            m_History.Remove(command);
            m_History.Add(command);

            bool isOverLimit = m_History.Count > GMDefine.HISTORY_LIMIT;
            if (isOverLimit)
            {
                int removeCount = m_History.Count - GMDefine.HISTORY_LIMIT;
                m_History.RemoveRange(0, removeCount);
            }

            SaveHistory();
            m_HistoryChangedEvent.Invoke();
        }

        /// <summary>从 PlayerPrefs 读取命令历史。</summary>
        void LoadHistory()
        {
            string saved = PlayerPrefs.GetString(GMDefine.PREF_HISTORY, string.Empty);
            m_History.Clear();

            bool isSavedEmpty = string.IsNullOrEmpty(saved);
            if (isSavedEmpty)
            {
                return;
            }

            string[] lines = saved.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].TrimEnd('\r');
                bool isLineEmpty = string.IsNullOrWhiteSpace(line);
                if (!isLineEmpty)
                {
                    m_History.Add(line);
                }
            }

            bool isOverLimit = m_History.Count > GMDefine.HISTORY_LIMIT;
            if (isOverLimit)
            {
                int removeCount = m_History.Count - GMDefine.HISTORY_LIMIT;
                m_History.RemoveRange(0, removeCount);
            }
        }

        /// <summary>把命令历史写入 PlayerPrefs。</summary>
        void SaveHistory()
        {
            string saved = string.Join("\n", m_History);
            PlayerPrefs.SetString(GMDefine.PREF_HISTORY, saved);
        }

        /// <summary>从 PlayerPrefs 读取收藏命令。</summary>
        void LoadFavorites()
        {
            string saved = PlayerPrefs.GetString(GMDefine.PREF_FAVORITES, string.Empty);
            m_Favorites.Clear();

            bool isSavedEmpty = string.IsNullOrEmpty(saved);
            if (isSavedEmpty)
            {
                return;
            }

            string[] lines = saved.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].TrimEnd('\r');
                string normalized = NormalizeCommand(line);
                bool isLineEmpty = normalized.Length == 0;
                if (!isLineEmpty)
                {
                    m_Favorites.Add(normalized);
                }
            }
        }

        /// <summary>把收藏命令写入 PlayerPrefs。</summary>
        void SaveFavorites()
        {
            string saved = string.Join("\n", m_Favorites);
            PlayerPrefs.SetString(GMDefine.PREF_FAVORITES, saved);
        }

        /// <summary>规范化命令文本，统一半角空格并去掉首尾空白。</summary>
        /// <param name="commandLine">原始命令文本。</param>
        /// <returns>规范化后的命令文本，输入为 null 时返回空字符串。</returns>
        string NormalizeCommand(string commandLine)
        {
            string normalized = commandLine;
            bool isNull = normalized == null;
            if (isNull)
            {
                return string.Empty;
            }

            normalized = normalized.Replace('\u00A0', ' ');
            normalized = normalized.Trim();
            return normalized;
        }

        /// <summary>按第一个参数查找命令注册信息。</summary>
        /// <param name="commandLine">完整命令文本。</param>
        /// <param name="info">找到的命令信息。</param>
        /// <returns>找到时返回 true。</returns>
        bool TryGetCommandInfo(string commandLine, out GMCommandInfo info)
        {
            info = null;

            string normalized = NormalizeCommand(commandLine);
            bool isEmpty = normalized.Length == 0;
            if (isEmpty)
            {
                return false;
            }

            string[] parts = normalized.Split(s_SpaceSeparators, StringSplitOptions.RemoveEmptyEntries);
            bool hasParts = parts.Length > 0;
            if (!hasParts)
            {
                return false;
            }

            bool isFound = m_CommandMap.TryGetValue(parts[0], out info);
            return isFound;
        }

        /// <summary>按输出上限裁剪输出行。</summary>
        void TrimOutput()
        {
            while (m_OutputLines.Count > GMDefine.OUTPUT_MAX_LINES)
            {
                m_OutputCharCount -= m_OutputLines[0].Length + 1;
                m_OutputLines.RemoveAt(0);
            }

            while (m_OutputCharCount > GMDefine.OUTPUT_MAX_CHARS && m_OutputLines.Count > 1)
            {
                m_OutputCharCount -= m_OutputLines[0].Length + 1;
                m_OutputLines.RemoveAt(0);
            }
        }

        /// <summary>根据输出行重新生成缓存文本。</summary>
        void RebuildOutputText()
        {
            m_OutputBuilder.Clear();
            for (int i = 0; i < m_OutputLines.Count; i++)
            {
                m_OutputBuilder.Append(m_OutputLines[i]);
                m_OutputBuilder.Append('\n');
            }

            m_OutputText = m_OutputBuilder.ToString();
        }

        /// <summary>累计帧数并每半秒刷新一次帧率。</summary>
        void UpdateFps()
        {
            float deltaTime = Time.unscaledDeltaTime;
            bool isDeltaTimeZero = deltaTime <= 0f;
            if (isDeltaTimeZero)
            {
                return;
            }

            m_FpsFrameCount++;
            m_FpsTimer += deltaTime;

            bool isTimeToUpdate = m_FpsTimer >= 0.5f;
            if (!isTimeToUpdate)
            {
                return;
            }

            float fps = m_FpsFrameCount / m_FpsTimer;
            m_Fps = fps;
            m_FpsTimer = 0f;
            m_FpsFrameCount = 0;
        }
    }
}
