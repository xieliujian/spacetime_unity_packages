using System;

namespace ST.Business.Login
{
    /// <summary>区服配置数据，字段与 UI Bundle 中的 login_servers.json 保持一致。</summary>
    [Serializable]
    public class LoginServerInfo
    {
        public int id; // 区服唯一 ID
        public string name; // 区服显示名
        public string ip; // 连接地址
        public int port; // 连接端口
        public int loadState; // 负载状态，对应 LoginServerLoadState
        public bool isNew; // 是否为新服
    }

    /// <summary>区服配置根对象，供 JsonUtility 反序列化使用。</summary>
    [Serializable]
    public class LoginServerConfig
    {
        public LoginServerInfo[] servers; // 区服列表
    }
}