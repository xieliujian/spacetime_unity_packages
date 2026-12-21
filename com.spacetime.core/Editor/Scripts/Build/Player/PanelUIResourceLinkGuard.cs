using System;
using System.IO;
using ST.Core.Logging;
using UnityEditor;
using UnityEngine;

namespace ST.Core
{
    /// <summary>玩家包构建期间临时移出 project 工程中的 PanelUI 外链，避免源预制体被 Resources 自动打入播放器。</summary>
    sealed class PanelUIResourceLinkGuard
    {
        /// <summary>PanelUI 在 project 工程 Resources 下的相对目录。</summary>
        const string PANEL_UI_RESOURCE_PATH = "Resources/PanelUI"; // 面板源资源外链位置

        /// <summary>构建期间保存外链的工程根目录旁路名称。</summary>
        const string BACKUP_DIRECTORY_NAME = "PanelUIResourceLink.backup"; // 不位于 Assets 下，避免被资源扫描

        /// <summary>PanelUI 外链或资源目录的原始路径。</summary>
        readonly string m_SourcePath; // Unity 导入时可见的源路径

        /// <summary>构建期间保存原始目录或外链的临时路径。</summary>
        readonly string m_BackupPath; // 播放器构建期间不参与扫描的保存位置

        /// <summary>当前是否已经移出 PanelUI，保证恢复操作只执行一次。</summary>
        bool m_IsMoved; // 是否持有待恢复目录

        /// <summary>创建播放器构建资源保护状态。</summary>
        /// <param name="sourcePath">PanelUI 原始路径。</param>
        /// <param name="backupPath">构建期间保存路径。</param>
        /// <param name="isMoved">创建时是否已经完成移出。</param>
        PanelUIResourceLinkGuard(string sourcePath, string backupPath, bool isMoved)
        {
            m_SourcePath = sourcePath;
            m_BackupPath = backupPath;
            m_IsMoved = isMoved;
        }

        /// <summary>在调用 BuildPlayer 前移出 PanelUI。</summary>
        /// <returns>用于构建结束后恢复目录的保护对象。</returns>
        internal static PanelUIResourceLinkGuard MoveOut()
        {
            DirectoryInfo projectDirectory = Directory.GetParent(Application.dataPath);
            bool isProjectDirectoryNull = projectDirectory == null;
            if (isProjectDirectoryNull)
            {
                throw new InvalidOperationException("无法定位 Unity 工程根目录。");
            }

            string projectRoot = projectDirectory.FullName;
            string sourcePath = Path.Combine(Application.dataPath, PANEL_UI_RESOURCE_PATH);
            string backupPath = Path.Combine(projectRoot, BACKUP_DIRECTORY_NAME);
            bool isSourceMissing = !Directory.Exists(sourcePath);
            if (isSourceMissing)
            {
                return new PanelUIResourceLinkGuard(sourcePath, backupPath, false);
            }

            bool isBackupExists = Directory.Exists(backupPath);
            if (isBackupExists)
            {
                string message = string.Format("PanelUI 构建备份目录已存在：{0}", backupPath);
                throw new InvalidOperationException(message);
            }

            Directory.Move(sourcePath, backupPath);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            STLogger.LogInfoF("[PlayerBuilder] 构建期间已移出 PanelUI：{0} -> {1}", sourcePath, backupPath);
            PanelUIResourceLinkGuard guard = new PanelUIResourceLinkGuard(sourcePath, backupPath, true);
            return guard;
        }

        /// <summary>构建结束后把 PanelUI 恢复到 project 的 Resources 目录。</summary>
        internal void Restore()
        {
            bool isMoved = m_IsMoved;
            if (!isMoved)
            {
                return;
            }

            bool hasBackup = Directory.Exists(m_BackupPath);
            bool hasSource = Directory.Exists(m_SourcePath);
            bool canRestore = hasBackup && !hasSource;
            if (!canRestore)
            {
                STLogger.LogErrorF(
                    "[PlayerBuilder] 无法恢复 PanelUI：Source={0}，Backup={1}",
                    hasSource, hasBackup);
                return;
            }

            Directory.Move(m_BackupPath, m_SourcePath);
            m_IsMoved = false;
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            STLogger.LogInfoF("[PlayerBuilder] 已恢复 PanelUI：{0}", m_SourcePath);
        }
    }
}
