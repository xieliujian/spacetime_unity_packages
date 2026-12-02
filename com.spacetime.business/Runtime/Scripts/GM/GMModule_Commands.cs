using System;
using System.Globalization;
using System.IO;
using ST.Core.Table;
using ST.Core.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ST.Business.GM
{
    /// <summary>
    /// GM 模块的内置通用命令部分，只包含与具体业务无关的调试能力。
    /// </summary>
    public partial class GMModule
    {
        /// <summary>注册内置通用命令。</summary>
        void RegisterBuiltinCommands()
        {
            RegisterCommand("help", OnCommandHelp, "帮助", "列出全部 GM 命令，可用 help <关键字> 过滤。");
            RegisterCommand("clear", OnCommandClear, "清空输出", "清空 GM 输出区。");
            RegisterCommand("echo", OnCommandEcho, "回显", "回显参数：echo <文本>。");
            RegisterCommand("info", OnCommandInfo, "环境信息", "显示版本、设备和屏幕信息。");
            RegisterCommand("fps", OnCommandFps, "帧率", "显示当前帧率。");
            RegisterCommand("timescale", OnCommandTimeScale, "时间缩放", "设置时间缩放：timescale <倍率>。");
            RegisterCommand("quality", OnCommandQuality, "画质等级", "设置画质等级：quality <索引>。");
            RegisterCommand("resolution", OnCommandResolution, "分辨率", "设置分辨率：resolution <宽> <高> [全屏]。");
            RegisterCommand("vsync", OnCommandVSync, "垂直同步", "设置垂直同步：vsync <0|1>。");
            RegisterCommand("targetfps", OnCommandTargetFps, "目标帧率", "设置目标帧率：targetfps <帧率>。");
            RegisterCommand("reloadscene", OnCommandReloadScene, "重载场景", "重新加载当前场景。");
            RegisterCommand("openpanel", OnCommandOpenPanel, "打开面板", "打开面板：openpanel <uiID>。");
            RegisterCommand("closepanel", OnCommandClosePanel, "关闭面板", "关闭面板：closepanel <uiID>。");
            RegisterCommand("reloadtable", OnCommandReloadTable, "重载表", "重载数据表：reloadtable <表名>。");
            RegisterCommand("pref", OnCommandPref, "PlayerPrefs", "读写配置：pref <get|set|delete|clear> ...");
            RegisterCommand("screenshot", OnCommandScreenshot, "截图", "保存截图到 persistentDataPath。");
            RegisterCommand("quit", OnCommandQuit, "退出", "退出应用。");
            RegisterCommand("gm", OnCommandGM, "打开 GM", "打开或关闭 GM 面板。");
        }

        /// <summary>列出命令及说明。</summary>
        /// <param name="args">命令参数，args[1] 可选为过滤关键字。</param>
        void OnCommandHelp(string[] args)
        {
            string keyword = string.Empty;
            bool hasKeywordArg = args.Length > 1;
            if (hasKeywordArg)
            {
                keyword = args[1];
            }

            m_CommandBuilder.Clear();
            m_CommandBuilder.AppendFormat("共 {0} 条已注册命令：\n", m_CommandOrder.Count);

            int matchCount = 0;
            for (int i = 0; i < m_CommandOrder.Count; i++)
            {
                string command = m_CommandOrder[i];
                GMCommandInfo info = m_CommandMap[command];
                bool isMatched = keyword.Length == 0
                    || command.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0
                    || info.description.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0;
                if (!isMatched)
                {
                    continue;
                }

                m_CommandBuilder.AppendFormat("  {0,-20} {1}\n", command, info.description);
                matchCount++;
            }

            bool hasMatch = matchCount > 0;
            if (!hasMatch)
            {
                m_CommandBuilder.Append("没有匹配的命令。\n");
            }

            m_CommandBuilder.Append("配表预设命令可在 GM 面板的菜单中查看。");
            AddOutput(m_CommandBuilder.ToString());
        }

        /// <summary>清空输出区。</summary>
        /// <param name="args">命令参数。</param>
        void OnCommandClear(string[] args)
        {
            ClearOutput();
        }

        /// <summary>回显参数内容。</summary>
        /// <param name="args">命令参数。</param>
        void OnCommandEcho(string[] args)
        {
            bool hasContent = args.Length > 1;
            if (!hasContent)
            {
                AddOutput("用法：echo <文本>");
                return;
            }

            m_CommandBuilder.Clear();
            for (int i = 1; i < args.Length; i++)
            {
                bool isNotFirst = i > 1;
                if (isNotFirst)
                {
                    m_CommandBuilder.Append(' ');
                }

                m_CommandBuilder.Append(args[i]);
            }

            AddOutput(m_CommandBuilder.ToString());
        }

        /// <summary>输出运行环境信息。</summary>
        /// <param name="args">命令参数。</param>
        void OnCommandInfo(string[] args)
        {
            string info = string.Format(
                "Unity {0}\n平台：{1}\n设备：{2}\n系统：{3}\n处理器：{4} 核\n内存：{5} MB\n显卡：{6}\n屏幕：{7} x {8}",
                Application.unityVersion,
                Application.platform,
                SystemInfo.deviceModel,
                SystemInfo.operatingSystem,
                SystemInfo.processorCount,
                SystemInfo.systemMemorySize,
                SystemInfo.graphicsDeviceName,
                Screen.width,
                Screen.height);
            AddOutput(info);
        }

        /// <summary>输出当前帧率。</summary>
        /// <param name="args">命令参数。</param>
        void OnCommandFps(string[] args)
        {
            string text = string.Format("FPS：{0:F1}", m_Fps);
            AddOutput(text);
        }

        /// <summary>设置时间缩放。</summary>
        /// <param name="args">命令参数。</param>
        void OnCommandTimeScale(string[] args)
        {
            bool hasValue = args.Length > 1;
            if (!hasValue)
            {
                AddOutput("用法：timescale <倍率>");
                return;
            }

            float value;
            bool isParsed = TryParseFloat(args[1], out value);
            if (!isParsed)
            {
                AddOutput("timescale 参数不是有效数字。");
                return;
            }

            float safeValue = Mathf.Clamp(value, 0f, 100f);
            Time.timeScale = safeValue;
            AddOutput(string.Format("timeScale = {0}", safeValue));
        }

        /// <summary>设置画质等级。</summary>
        /// <param name="args">命令参数。</param>
        void OnCommandQuality(string[] args)
        {
            bool hasValue = args.Length > 1;
            if (!hasValue)
            {
                AddOutput("用法：quality <索引>");
                return;
            }

            int value;
            bool isParsed = TryParseInt(args[1], out value);
            if (!isParsed)
            {
                AddOutput("quality 参数不是有效整数。");
                return;
            }

            int maxIndex = QualitySettings.names.Length - 1;
            bool isOutOfRange = value < 0 || value > maxIndex;
            if (isOutOfRange)
            {
                AddOutput(string.Format("画质索引范围是 0 到 {0}。", maxIndex));
                return;
            }

            QualitySettings.SetQualityLevel(value);
            AddOutput(string.Format("quality = {0}", value));
        }

        /// <summary>设置分辨率。</summary>
        /// <param name="args">命令参数。</param>
        void OnCommandResolution(string[] args)
        {
            bool hasSize = args.Length > 2;
            if (!hasSize)
            {
                AddOutput("用法：resolution <宽> <高> [全屏 0|1]");
                return;
            }

            int width;
            int height;
            bool isWidthParsed = TryParseInt(args[1], out width);
            bool isHeightParsed = TryParseInt(args[2], out height);
            bool isSizeValid = isWidthParsed && isHeightParsed && width > 0 && height > 0;
            if (!isSizeValid)
            {
                AddOutput("分辨率参数无效。");
                return;
            }

            bool fullscreen = Screen.fullScreen;
            bool hasFullscreenArg = args.Length > 3;
            if (hasFullscreenArg)
            {
                int fullscreenValue;
                bool isFullscreenParsed = TryParseInt(args[3], out fullscreenValue);
                bool isFullscreenValid = isFullscreenParsed && (fullscreenValue == 0 || fullscreenValue == 1);
                if (!isFullscreenValid)
                {
                    AddOutput("全屏参数只能是 0 或 1。");
                    return;
                }

                fullscreen = fullscreenValue == 1;
            }

            Screen.SetResolution(width, height, fullscreen);
            AddOutput(string.Format("resolution = {0} x {1}，全屏：{2}", width, height, fullscreen));
        }

        /// <summary>设置垂直同步。</summary>
        /// <param name="args">命令参数。</param>
        void OnCommandVSync(string[] args)
        {
            bool hasValue = args.Length > 1;
            if (!hasValue)
            {
                AddOutput("用法：vsync <0|1>");
                return;
            }

            int value;
            bool isParsed = TryParseInt(args[1], out value);
            bool isValueValid = isParsed && (value == 0 || value == 1);
            if (!isValueValid)
            {
                AddOutput("vsync 参数只能是 0 或 1。");
                return;
            }

            QualitySettings.vSyncCount = value;
            AddOutput(string.Format("vSyncCount = {0}", value));
        }

        /// <summary>设置目标帧率。</summary>
        /// <param name="args">命令参数。</param>
        void OnCommandTargetFps(string[] args)
        {
            bool hasValue = args.Length > 1;
            if (!hasValue)
            {
                AddOutput("用法：targetfps <帧率>");
                return;
            }

            int value;
            bool isParsed = TryParseInt(args[1], out value);
            if (!isParsed)
            {
                AddOutput("targetfps 参数不是有效整数。");
                return;
            }

            int safeValue = Mathf.Clamp(value, -1, 1000);
            Application.targetFrameRate = safeValue;
            AddOutput(string.Format("targetFrameRate = {0}", safeValue));
        }

        /// <summary>重新加载当前场景。</summary>
        /// <param name="args">命令参数。</param>
        void OnCommandReloadScene(string[] args)
        {
            Scene activeScene = SceneManager.GetActiveScene();
            int buildIndex = activeScene.buildIndex;
            bool isBuildIndexValid = buildIndex >= 0;
            if (isBuildIndexValid)
            {
                SceneManager.LoadScene(buildIndex);
            }
            else
            {
                string sceneName = activeScene.name;
                bool hasSceneName = !string.IsNullOrEmpty(sceneName);
                if (!hasSceneName)
                {
                    AddOutput("当前场景没有有效名称或构建索引。");
                    return;
                }

                SceneManager.LoadScene(sceneName);
            }

            AddOutput(string.Format("已重载场景：{0}", activeScene.name));
        }

        /// <summary>打开指定面板。</summary>
        /// <param name="args">命令参数，args[1] 为 uiID。</param>
        void OnCommandOpenPanel(string[] args)
        {
            UIModule uiModule = UIModule.S;
            bool hasUIModule = uiModule != null;
            if (!hasUIModule)
            {
                AddOutput("UIModule 尚未创建。");
                return;
            }

            int uiID = 0;
            bool hasValue = args.Length > 1;
            bool isParsed = hasValue && TryParseInt(args[1], out uiID);
            if (!isParsed)
            {
                AddOutput("用法：openpanel <uiID>");
                return;
            }

            int panelID = uiModule.OpenPanel(uiID);
            bool isOpened = panelID >= 0;
            AddOutput(isOpened
                ? string.Format("已打开面板：{0}", uiID)
                : string.Format("打开面板失败：{0}", uiID));
        }

        /// <summary>关闭指定面板。</summary>
        /// <param name="args">命令参数，args[1] 为 uiID。</param>
        void OnCommandClosePanel(string[] args)
        {
            UIModule uiModule = UIModule.S;
            bool hasUIModule = uiModule != null;
            if (!hasUIModule)
            {
                AddOutput("UIModule 尚未创建。");
                return;
            }

            int uiID = 0;
            bool hasValue = args.Length > 1;
            bool isParsed = hasValue && TryParseInt(args[1], out uiID);
            if (!isParsed)
            {
                AddOutput("用法：closepanel <uiID>");
                return;
            }

            uiModule.ClosePanel(uiID);
            AddOutput(string.Format("已关闭面板：{0}", uiID));
        }

        /// <summary>重新加载指定数据表。</summary>
        /// <param name="args">命令参数，args[1] 为表名。</param>
        void OnCommandReloadTable(string[] args)
        {
            TableModule tableModule = TableModule.S;
            bool hasTableModule = tableModule != null;
            if (!hasTableModule)
            {
                AddOutput("TableModule 尚未创建。");
                return;
            }

            bool hasTableName = args.Length > 1;
            if (!hasTableName)
            {
                AddOutput("用法：reloadtable <表名>");
                return;
            }

            string tableName = args[1];
            bool isReloadStarted = tableModule.ReloadTable(tableName);
            AddOutput(isReloadStarted
                ? string.Format("已开始重载表：{0}", tableName)
                : string.Format("重载表失败，未登记：{0}", tableName));
        }

        /// <summary>读写 PlayerPrefs。</summary>
        /// <param name="args">命令参数。</param>
        void OnCommandPref(string[] args)
        {
            bool hasAction = args.Length > 1;
            if (!hasAction)
            {
                AddOutput("用法：pref <get|set|delete|clear> [key] [value]");
                return;
            }

            string action = args[1];
            bool isGet = string.Equals(action, "get", StringComparison.OrdinalIgnoreCase);
            if (isGet)
            {
                bool hasKey = args.Length > 2;
                if (!hasKey)
                {
                    AddOutput("用法：pref get <key>");
                    return;
                }

                string key = args[2];
                bool hasKeyValue = PlayerPrefs.HasKey(key);
                string value = hasKeyValue ? PlayerPrefs.GetString(key) : "<不存在>";
                AddOutput(string.Format("{0} = {1}", key, value));
                return;
            }

            bool isSet = string.Equals(action, "set", StringComparison.OrdinalIgnoreCase);
            if (isSet)
            {
                bool hasKeyValue = args.Length > 3;
                if (!hasKeyValue)
                {
                    AddOutput("用法：pref set <key> <value>");
                    return;
                }

                PlayerPrefs.SetString(args[2], args[3]);
                PlayerPrefs.Save();
                AddOutput(string.Format("已写入 {0}", args[2]));
                return;
            }

            bool isDelete = string.Equals(action, "delete", StringComparison.OrdinalIgnoreCase);
            if (isDelete)
            {
                bool hasKey = args.Length > 2;
                if (!hasKey)
                {
                    AddOutput("用法：pref delete <key>");
                    return;
                }

                PlayerPrefs.DeleteKey(args[2]);
                PlayerPrefs.Save();
                AddOutput(string.Format("已删除 {0}", args[2]));
                return;
            }

            bool isClear = string.Equals(action, "clear", StringComparison.OrdinalIgnoreCase);
            if (isClear)
            {
                PlayerPrefs.DeleteAll();
                PlayerPrefs.Save();
                AddOutput("PlayerPrefs 已清空。");
                return;
            }

            AddOutput("未知 pref 操作，可用 get、set、delete、clear。");
        }

        /// <summary>保存当前画面截图。</summary>
        /// <param name="args">命令参数。</param>
        void OnCommandScreenshot(string[] args)
        {
            string fileName = string.Format("GM_Screenshot_{0:yyyyMMdd_HHmmss}.png", DateTime.Now);
            string path = Path.Combine(Application.persistentDataPath, fileName);
            ScreenCapture.CaptureScreenshot(path);
            AddOutput(string.Format("截图已保存：{0}", path));
        }

        /// <summary>退出应用。</summary>
        /// <param name="args">命令参数。</param>
        void OnCommandQuit(string[] args)
        {
            AddOutput("退出应用。");
            Application.Quit();
        }

        /// <summary>打开或关闭 GM 面板。</summary>
        /// <param name="args">命令参数。</param>
        void OnCommandGM(string[] args)
        {
            ToggleGMBox();
        }

        /// <summary>按不变文化解析整数。</summary>
        /// <param name="text">待解析文本。</param>
        /// <param name="value">解析结果。</param>
        /// <returns>解析成功时返回 true。</returns>
        bool TryParseInt(string text, out int value)
        {
            bool isParsed = int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
            return isParsed;
        }

        /// <summary>按不变文化解析浮点数。</summary>
        /// <param name="text">待解析文本。</param>
        /// <param name="value">解析结果。</param>
        /// <returns>解析成功时返回 true。</returns>
        bool TryParseFloat(string text, out float value)
        {
            bool isParsed = float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
            return isParsed;
        }
    }
}