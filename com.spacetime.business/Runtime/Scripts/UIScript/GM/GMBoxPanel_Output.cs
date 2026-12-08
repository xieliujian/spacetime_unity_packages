using System.Collections.Generic;
using ST.Core.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ST.Business.GM
{
    /// <summary>
    /// GM 面板输出部分，负责命令输入、输出文本与命令历史。
    /// </summary>
    public partial class GMBoxPanel
    {
        /// <summary>刷新历史列表项。</summary>
        /// <param name="root">列表项根节点。</param>
        /// <param name="index">列表项索引，0 表示最新记录。</param>
        void OnHistoryCellUpdate(Transform root, int index)
        {
            bool hasModule = m_Module != null;
            if (!hasModule)
            {
                return;
            }

            int historyIndex = m_Module.historyCount - 1 - index;
            string command = m_Module.GetHistoryItem(historyIndex);
            TMP_Text label = FindCellText(root);
            if (label != null)
            {
                string displayName = m_Module.GetCommandDisplayName(command);
                label.text = string.IsNullOrEmpty(displayName) ? command : displayName;
            }

            SetSelectVisible(root, false);

            GMCommandContextTarget target = root.GetComponent<GMCommandContextTarget>();
            if (target != null)
            {
                target.Bind(command, m_CommandRightClickAction);
                target.SetFavorite(m_Module.IsFavorite(command));
            }

            Button button = FindCellButton(root);
            if (button != null)
            {
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => SelectHistoryCommand(command));
            }
        }

        /// <summary>选中历史命令。</summary>
        /// <param name="command">历史命令文本。</param>
        void SelectHistoryCommand(string command)
        {
            m_SelectedDescription = m_Module == null ? string.Empty : m_Module.GetCommandDescription(command);
            SetInputText(command);
            RefreshInfoText();
            CloseHistory();
        }

        /// <summary>发送按钮点击，执行输入框中的命令。</summary>
        void OnClickSend()
        {
            ExecuteCurrentInput();
        }

        /// <summary>输入框提交，执行当前命令。</summary>
        /// <param name="text">输入文本。</param>
        void OnInputSubmitted(string text)
        {
            ExecuteCurrentInput();
        }

        /// <summary>执行输入框中的命令。</summary>
        void ExecuteCurrentInput()
        {
            bool hasModule = m_Module != null;
            bool hasInput = m_Input != null;
            if (!hasModule || !hasInput)
            {
                return;
            }

            string inputText = m_Input.text;
            string normalized = inputText;
            bool isNull = normalized == null;
            if (isNull)
            {
                normalized = string.Empty;
            }

            normalized = normalized.Replace('\u00A0', ' ');
            normalized = normalized.Trim();
            bool isEmpty = normalized.Length == 0;
            if (isEmpty)
            {
                m_Module.AddOutput("[提示] 请输入 GM 命令。");
                return;
            }

            m_Module.ExecuteCommand(normalized);
            m_HistoryCursor = m_Module.historyCount;

            bool isSendAndClose = m_SendAndCloseToggle != null && m_SendAndCloseToggle.isOn;
            if (isSendAndClose)
            {
                CloseSelfPanel();
            }
        }

        /// <summary>设置输入框文本并移动光标到末尾。</summary>
        /// <param name="command">命令文本。</param>
        void SetInputText(string command)
        {
            bool hasInput = m_Input != null;
            if (!hasInput)
            {
                return;
            }

            m_Input.text = command;
            m_Input.ActivateInputField();
            m_Input.MoveTextEnd(false);
        }

        /// <summary>刷新说明与输出文本。</summary>
        void RefreshOutput()
        {
            RefreshInfoText();
        }

        /// <summary>组合命令说明与模块输出并写入文本组件。</summary>
        void RefreshInfoText()
        {
            bool hasInfoText = m_InfoText != null;
            if (!hasInfoText)
            {
                return;
            }

            string output = m_Module == null ? string.Empty : m_Module.outputText;
            bool hasDescription = m_SelectedDescription.Length > 0;
            if (hasDescription)
            {
                m_InfoText.text = string.Format("【{0}】\n{1}", m_SelectedDescription, output);
                return;
            }

            bool hasOutput = output.Length > 0;
            m_InfoText.text = hasOutput ? output : string.Empty;
        }

        /// <summary>打开历史记录遮罩并刷新列表。</summary>
        void OpenHistory()
        {
            bool hasOverlay = m_HistoryDismissButton != null;
            if (hasOverlay)
            {
                m_HistoryDismissButton.gameObject.SetActive(true);
            }

            RefreshHistory();
        }

        /// <summary>关闭历史记录遮罩。</summary>
        void CloseHistory()
        {
            bool hasOverlay = m_HistoryDismissButton != null;
            if (hasOverlay)
            {
                m_HistoryDismissButton.gameObject.SetActive(false);
            }
        }

        /// <summary>刷新历史记录列表。</summary>
        void RefreshHistory()
        {
            bool hasModule = m_Module != null;
            bool hasList = m_HistoryList != null;
            if (!hasModule || !hasList)
            {
                return;
            }

            m_HistoryList.onCellUpdate = OnHistoryCellUpdate;
            m_HistoryList.Refresh(m_Module.historyCount, false);
            m_HistoryList.selectIndex = -1;
        }

        /// <summary>按方向浏览历史命令。</summary>
        /// <param name="direction">-1 更早，1 更新。</param>
        void NavigateHistory(int direction)
        {
            bool hasModule = m_Module != null;
            bool hasInput = m_Input != null;
            if (!hasModule || !hasInput)
            {
                return;
            }

            int count = m_Module.historyCount;
            bool isEmpty = count == 0;
            if (isEmpty)
            {
                return;
            }

            int nextCursor = m_HistoryCursor + direction;
            m_HistoryCursor = Mathf.Clamp(nextCursor, 0, count);

            bool isAtEnd = m_HistoryCursor >= count;
            if (isAtEnd)
            {
                m_Input.text = string.Empty;
                return;
            }

            string command = m_Module.GetHistoryItem(m_HistoryCursor);
            m_Input.text = command;
            m_Input.MoveTextEnd(false);
        }
    }
}
