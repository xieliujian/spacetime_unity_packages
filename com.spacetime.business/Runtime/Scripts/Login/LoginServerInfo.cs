namespace ST.Business.Login
{
    /// <summary>登录界面使用的区服数据，由项目侧配表适配器从登录区服表转换。</summary>
    public class LoginServerInfo
    {
        public int id; // 区服唯一 ID
        public string name; // 区服显示名
        public string ip; // 连接地址
        public int port; // 连接端口
        public int loadState; // 负载状态，对应 LoginServerLoadState
        public bool isNew; // 是否为新服
    }
}
