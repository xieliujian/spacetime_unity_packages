using System.Collections.Generic;

namespace ST.Business.GM
{
    /// <summary>
    /// GM 模块的配表预设与菜单部分，负责预设命令、菜单、收藏和历史查询。
    /// </summary>
    public partial class GMModule
    {
        /// <summary>
        /// 设置配表预设命令。传入列表会被复制并按菜单 ID、排序值重新排列。
        /// </summary>
        /// <param name="presets">工程转换后的预设命令列表，可为 null。</param>
        public void SetCommandPresets(List<GMCommandPreset> presets)
        {
            m_Presets.Clear();

            bool hasPresets = presets != null;
            if (hasPresets)
            {
                for (int i = 0; i < presets.Count; i++)
                {
                    GMCommandPreset source = presets[i];
                    bool isSourceNull = source == null;
                    if (isSourceNull)
                    {
                        continue;
                    }

                    string command = NormalizeCommand(source.command);
                    bool isCommandEmpty = command.Length == 0;
                    if (isCommandEmpty)
                    {
                        continue;
                    }

                    GMCommandPreset preset = new GMCommandPreset();
                    preset.menuID = source.menuID;
                    preset.menuName = NormalizeText(source.menuName);
                    preset.buttonName = NormalizeText(source.buttonName);
                    preset.command = command;
                    preset.description = NormalizeText(source.description);
                    preset.sort = source.sort;
                    m_Presets.Add(preset);
                }
            }

            m_Presets.Sort(ComparePreset);
            m_PresetsChangedEvent.Invoke();
            m_CommandsChangedEvent.Invoke();
        }

        /// <summary>
        /// 获取 GM 面板左侧菜单列表。包含全部、收藏、客户端命令和配表菜单。
        /// </summary>
        /// <param name="result">接收菜单数据的列表，会被清空后填充。</param>
        public void GetMenuList(List<GMMenuInfo> result)
        {
            bool isResultNull = result == null;
            if (isResultNull)
            {
                return;
            }

            result.Clear();

            int allCommandCount = m_CommandOrder.Count + m_Presets.Count;
            AddMenu(result, GMDefine.MENU_ALL, "全部命令", allCommandCount, false);
            AddMenu(result, GMDefine.MENU_FAVORITES, "收藏", m_Favorites.Count, true);
            AddMenu(result, GMDefine.MENU_CLIENT, "客户端命令", m_CommandOrder.Count, false);

            int lastMenuID = int.MinValue;
            int currentMenuCount = 0;
            string currentMenuName = string.Empty;

            for (int i = 0; i < m_Presets.Count; i++)
            {
                GMCommandPreset preset = m_Presets[i];
                bool isOtherMenu = preset.menuID <= 0;
                if (isOtherMenu)
                {
                    continue;
                }

                bool isNewMenu = preset.menuID != lastMenuID;
                if (isNewMenu)
                {
                    bool hasPreviousMenu = currentMenuCount > 0;
                    if (hasPreviousMenu)
                    {
                        AddMenu(result, lastMenuID, currentMenuName, currentMenuCount, false);
                    }

                    lastMenuID = preset.menuID;
                    currentMenuName = preset.menuName;
                    currentMenuCount = 0;
                }

                currentMenuCount++;
            }

            bool hasLastMenu = currentMenuCount > 0;
            if (hasLastMenu)
            {
                AddMenu(result, lastMenuID, currentMenuName, currentMenuCount, false);
            }

            int otherCount = GetOtherMenuCommandCount();
            bool hasOtherCommand = otherCount > 0;
            if (hasOtherCommand)
            {
                AddMenu(result, GMDefine.MENU_OTHER, "其他", otherCount, false);
            }
        }

        /// <summary>
        /// 获取指定菜单下的命令列表。
        /// </summary>
        /// <param name="menuID">菜单 ID。</param>
        /// <param name="result">接收命令数据的列表，会被清空后填充。</param>
        public void GetMenuCommands(int menuID, List<GMCommandInfo> result)
        {
            bool isResultNull = result == null;
            if (isResultNull)
            {
                return;
            }

            result.Clear();

            bool isAllMenu = menuID == GMDefine.MENU_ALL;
            if (isAllMenu)
            {
                AddRegisteredCommands(result);

                for (int i = 0; i < m_Presets.Count; i++)
                {
                    GMCommandInfo info = CreatePresetCommandInfo(m_Presets[i]);
                    result.Add(info);
                }

                return;
            }

            bool isFavoritesMenu = menuID == GMDefine.MENU_FAVORITES;
            if (isFavoritesMenu)
            {
                AddFavoriteCommands(result);
                return;
            }

            bool isClientMenu = menuID == GMDefine.MENU_CLIENT;
            if (isClientMenu)
            {
                AddRegisteredCommands(result);
                return;
            }

            bool isOtherMenu = menuID == GMDefine.MENU_OTHER;
            for (int i = 0; i < m_Presets.Count; i++)
            {
                GMCommandPreset preset = m_Presets[i];
                bool isOtherPreset = preset.menuID <= 0;

                bool isMatched = isOtherMenu ? isOtherPreset : preset.menuID == menuID;
                if (!isMatched)
                {
                    continue;
                }

                GMCommandInfo info = CreatePresetCommandInfo(preset);
                result.Add(info);
            }
        }

        /// <summary>
        /// 获取命令的显示名。优先匹配完整预设命令，其次匹配已注册命令首段。
        /// </summary>
        /// <param name="commandLine">命令文本。</param>
        /// <returns>显示名，找不到时返回命令首段或原文本。</returns>
        public string GetCommandDisplayName(string commandLine)
        {
            string normalized = NormalizeCommand(commandLine);
            bool isEmpty = normalized.Length == 0;
            if (isEmpty)
            {
                return string.Empty;
            }

            GMCommandPreset preset;
            bool isPresetFound = TryGetPreset(normalized, out preset);
            if (isPresetFound)
            {
                bool hasButtonName = !string.IsNullOrEmpty(preset.buttonName);
                if (hasButtonName)
                {
                    return preset.buttonName;
                }
            }

            GMCommandInfo info;
            bool isCommandFound = TryGetCommandInfo(normalized, out info);
            if (isCommandFound)
            {
                bool hasButtonName = !string.IsNullOrEmpty(info.buttonName);
                if (hasButtonName)
                {
                    return info.buttonName;
                }

                return info.command;
            }

            string[] parts = normalized.Split(s_SpaceSeparators, System.StringSplitOptions.RemoveEmptyEntries);
            bool hasParts = parts.Length > 0;
            if (hasParts)
            {
                return parts[0];
            }

            return normalized;
        }

        /// <summary>
        /// 获取命令说明。优先匹配完整预设命令，其次匹配已注册命令首段。
        /// </summary>
        /// <param name="commandLine">命令文本。</param>
        /// <returns>命令说明，找不到时返回空字符串。</returns>
        public string GetCommandDescription(string commandLine)
        {
            string normalized = NormalizeCommand(commandLine);
            bool isEmpty = normalized.Length == 0;
            if (isEmpty)
            {
                return string.Empty;
            }

            GMCommandPreset preset;
            bool isPresetFound = TryGetPreset(normalized, out preset);
            if (isPresetFound)
            {
                return preset.description;
            }

            GMCommandInfo info;
            bool isCommandFound = TryGetCommandInfo(normalized, out info);
            if (isCommandFound)
            {
                return info.description;
            }

            return string.Empty;
        }

        /// <summary>判断命令文本首段是否已注册。</summary>
        /// <param name="commandLine">命令文本。</param>
        /// <returns>首段命令已注册时返回 true。</returns>
        public bool HasRegisteredCommand(string commandLine)
        {
            GMCommandInfo info;
            bool isCommandFound = TryGetCommandInfo(commandLine, out info);
            return isCommandFound;
        }

        /// <summary>判断完整命令文本是否已收藏。</summary>
        /// <param name="commandLine">命令文本。</param>
        /// <returns>已收藏时返回 true。</returns>
        public bool IsFavorite(string commandLine)
        {
            string normalized = NormalizeCommand(commandLine);
            bool isEmpty = normalized.Length == 0;
            if (isEmpty)
            {
                return false;
            }

            bool isFavorite = m_Favorites.Contains(normalized);
            return isFavorite;
        }

        /// <summary>切换完整命令文本的收藏状态。</summary>
        /// <param name="commandLine">命令文本。</param>
        public void ToggleFavorite(string commandLine)
        {
            string normalized = NormalizeCommand(commandLine);
            bool isEmpty = normalized.Length == 0;
            if (isEmpty)
            {
                return;
            }

            bool isFavorite = m_Favorites.Contains(normalized);
            if (isFavorite)
            {
                m_Favorites.Remove(normalized);
            }
            else
            {
                m_Favorites.Insert(0, normalized);
            }

            SaveFavorites();
            m_FavoritesChangedEvent.Invoke();
        }

        /// <summary>获取历史记录条目，索引 0 表示最早的一条。</summary>
        /// <param name="index">历史索引。</param>
        /// <returns>对应命令，索引越界时返回空字符串。</returns>
        public string GetHistoryItem(int index)
        {
            bool isIndexInvalid = index < 0 || index >= m_History.Count;
            if (isIndexInvalid)
            {
                return string.Empty;
            }

            string command = m_History[index];
            return command;
        }

        /// <summary>获取收藏条目，索引 0 表示最新收藏。</summary>
        /// <param name="index">收藏索引。</param>
        /// <returns>对应命令，索引越界时返回空字符串。</returns>
        public string GetFavoriteItem(int index)
        {
            bool isIndexInvalid = index < 0 || index >= m_Favorites.Count;
            if (isIndexInvalid)
            {
                return string.Empty;
            }

            string command = m_Favorites[index];
            return command;
        }

        /// <summary>清空命令历史并持久化。</summary>
        public void ClearHistory()
        {
            m_History.Clear();
            SaveHistory();
            m_HistoryChangedEvent.Invoke();
        }

        /// <summary>把已注册命令加入结果列表。</summary>
        /// <param name="result">接收命令的列表。</param>
        void AddRegisteredCommands(List<GMCommandInfo> result)
        {
            for (int i = 0; i < m_CommandOrder.Count; i++)
            {
                string command = m_CommandOrder[i];
                GMCommandInfo info = m_CommandMap[command];
                result.Add(info);
            }
        }

        /// <summary>把收藏命令转换为命令信息加入结果列表。</summary>
        /// <param name="result">接收命令的列表。</param>
        void AddFavoriteCommands(List<GMCommandInfo> result)
        {
            for (int i = 0; i < m_Favorites.Count; i++)
            {
                string command = m_Favorites[i];
                GMCommandInfo info = new GMCommandInfo();
                info.command = command;
                info.buttonName = GetCommandDisplayName(command);
                info.description = GetCommandDescription(command);
                info.menuID = GMDefine.MENU_FAVORITES;
                info.isPreset = true;
                info.handler = null;
                result.Add(info);
            }
        }

        /// <summary>把预设命令转换为命令信息。</summary>
        /// <param name="preset">预设命令数据。</param>
        /// <returns>可供面板显示的的命令信息。</returns>
        GMCommandInfo CreatePresetCommandInfo(GMCommandPreset preset)
        {
            GMCommandInfo info = new GMCommandInfo();
            info.command = preset.command;
            info.buttonName = preset.buttonName;
            info.description = preset.description;
            info.menuID = preset.menuID;
            info.isPreset = true;
            info.handler = null;
            return info;
        }

        /// <summary>添加一条菜单信息。</summary>
        /// <param name="result">接收菜单的列表。</param>
        /// <param name="menuID">菜单 ID。</param>
        /// <param name="menuName">菜单显示名。</param>
        /// <param name="commandCount">菜单内命令数量。</param>
        /// <param name="isFavorites">是否为收藏菜单。</param>
        void AddMenu(List<GMMenuInfo> result, int menuID, string menuName, int commandCount, bool isFavorites)
        {
            GMMenuInfo menu = new GMMenuInfo();
            menu.menuID = menuID;
            menu.menuName = menuName;
            menu.commandCount = commandCount;
            menu.isFavorites = isFavorites;
            result.Add(menu);
        }

        /// <summary>统计未分组预设命令数量。</summary>
        /// <returns>菜单 ID 小于等于 0 的预设数量。</returns>
        int GetOtherMenuCommandCount()
        {
            int count = 0;
            for (int i = 0; i < m_Presets.Count; i++)
            {
                bool isOtherPreset = m_Presets[i].menuID <= 0;
                if (isOtherPreset)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>按完整命令文本查找预设。</summary>
        /// <param name="command">规范化后的命令文本。</param>
        /// <param name="preset">找到的预设。</param>
        /// <returns>找到时返回 true。</returns>
        bool TryGetPreset(string command, out GMCommandPreset preset)
        {
            for (int i = 0; i < m_Presets.Count; i++)
            {
                GMCommandPreset item = m_Presets[i];
                bool isMatched = string.Equals(item.command, command, System.StringComparison.OrdinalIgnoreCase);
                if (isMatched)
                {
                    preset = item;
                    return true;
                }
            }

            preset = null;
            return false;
        }

        /// <summary>把可空文本规范为空字符串。</summary>
        /// <param name="text">原始文本。</param>
        /// <returns>非 null 的文本。</returns>
        string NormalizeText(string text)
        {
            string result = text;
            bool isNull = result == null;
            if (isNull)
            {
                result = string.Empty;
            }

            return result;
        }

        /// <summary>预设排序比较函数，先按菜单 ID，再按排序值。</summary>
        /// <param name="left">左侧预设。</param>
        /// <param name="right">右侧预设。</param>
        /// <returns>比较结果。</returns>
        static int ComparePreset(GMCommandPreset left, GMCommandPreset right)
        {
            int result = left.menuID.CompareTo(right.menuID);
            bool isSameMenu = result == 0;
            if (isSameMenu)
            {
                result = left.sort.CompareTo(right.sort);
            }

            return result;
        }
    }
}