using System.IO;
using UnityEngine;

namespace ST.Core
{
    /// <summary>按路径异步加载 AssetBundle，APK 内的 jar 路径改为读字节后从内存流加载。</summary>
    public class AsyncBundleRequest : AsyncTask
    {
        /// <summary>所属逻辑包，用于判断依赖是否加载完毕。</summary>
        Bundle m_Bundle;
        /// <summary>Bundle 在清单中的相对路径，传给 <see cref="FilePathHelper.GetBundleFullPath"/>。</summary>
        string m_Path;
        /// <summary>磁盘路径拼接工具。</summary>
        FilePathHelper m_FilePathHelper;
        /// <summary>Unity 异步文件加载请求句柄，磁盘路径时使用。</summary>
        AssetBundleCreateRequest m_CreateRequest;
        /// <summary>APK 内路径同步加载得到的包，jar 路径时使用。</summary>
        AssetBundle m_SyncAssetBundle;
        /// <summary>APK 内包对应的字节流，加载期间必须保持打开。</summary>
        MemoryStream m_SyncStream;
        /// <summary>是否通过托管字节流加载 APK 包内或微信热更外存 Bundle。</summary>
        bool m_UsesManagedLoad;

        /// <inheritdoc />
        public override float progress
        {
            get
            {
                bool hasSyncBundle = m_SyncAssetBundle != null;
                if (hasSyncBundle)
                {
                    return 1f;
                }

                bool hasRequest = m_CreateRequest != null;
                if (!hasRequest)
                {
                    return 0f;
                }

                float requestProgress = m_CreateRequest.progress;
                return requestProgress;
            }
        }

        /// <summary>加载完成后的 <see cref="AssetBundle"/>，未完成时可能为 <c>null</c>。</summary>
        public AssetBundle assetBundle
        {
            get
            {
                bool hasSyncBundle = m_SyncAssetBundle != null;
                if (hasSyncBundle)
                {
                    return m_SyncAssetBundle;
                }

                bool hasRequest = m_CreateRequest != null;
                if (!hasRequest)
                {
                    return null;
                }

                AssetBundle requestBundle = m_CreateRequest.assetBundle;
                return requestBundle;
            }
        }

        /// <param name="bundle">所属逻辑包，用于依赖是否已加载判断。</param>
        /// <param name="path">Bundle 相对路径（不含 StreamingAssets 根）。</param>
        /// <param name="filePathHelper">路径拼接工具。</param>
        /// <param name="callback">完成时回传 <see cref="assetBundle"/>。</param>
        public AsyncBundleRequest(Bundle bundle, string path, FilePathHelper filePathHelper,
            ResourceLoadComplete callback)
        {
            m_Bundle = bundle;
            m_Path = path;
            m_FilePathHelper = filePathHelper;
            m_CompleteEvent = callback;
        }

        /// <inheritdoc />
        protected override void OnEnd()
        {
            m_CompleteEvent?.Invoke(assetBundle);
        }

        /// <inheritdoc />
        protected override void OnStart()
        {
            string fullpath = m_FilePathHelper.GetBundleFullPath(m_Path);
            m_UsesManagedLoad = ResourceFileReader.requiresMemoryLoad(fullpath);
            if (!m_UsesManagedLoad)
            {
                m_CreateRequest = AssetBundle.LoadFromFileAsync(fullpath);
                return;
            }

            byte[] content = ResourceFileReader.ReadAllBytes(fullpath);
            bool isContentMissing = content == null;
            if (isContentMissing)
            {
                return;
            }

            MemoryStream stream = new MemoryStream(content, false);
            m_SyncAssetBundle = AssetBundle.LoadFromStream(stream);
            bool isBundleLoaded = m_SyncAssetBundle != null;
            if (isBundleLoaded)
            {
                m_SyncStream = stream;
                return;
            }

            stream.Dispose();
        }

        /// <inheritdoc />
        protected override ETaskState OnUpdate()
        {
            bool isDependLoaded = m_Bundle != null && m_Bundle.dependIsLoaded;
            if (!isDependLoaded)
            {
                return ETaskState.Running;
            }

            if (m_UsesManagedLoad)
            {
                // 读取失败也结束任务，调用方拿到 null 后按缺包处理
                return ETaskState.Completed;
            }

            bool isRequestDone = m_CreateRequest != null && m_CreateRequest.isDone;
            return isRequestDone ? ETaskState.Completed : ETaskState.Running;
        }
    }
}

