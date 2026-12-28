namespace ST.Core
{
    /// <summary>
    /// 基础角色组装使用的资源与协议常量：统一 avatar 串分隔符、zout 资产名、
    /// 运行时 Bundle 路径与编辑器资源目录格式，避免组装器和业务侧各自写死。
    /// </summary>
    public static class CharacterAssetDefine
    {
        // avatar 串格式
        public const char AVATAR_SEGMENT_SEPARATOR = '|'; // 角色名、部件名与材质列表之间的分隔符
        public const char AVATAR_MATERIAL_SEPARATOR = ','; // 单个部件下多个材质名之间的分隔符
        public const char NAME_SEPARATOR = '_'; // 材质名中模块、部件与后缀之间的分隔符

        // 资产名
        public const string PREFAB_CHARACTER_BASE = "characterbase"; // 基础骨架 prefab 资源名
        public const string PREFAB_SMR_ROOT = "smrroot"; // 蒙皮渲染器挂载模板 prefab 资源名
        public const string ASSET_BONE_NAMES = "bonenames"; // 部件骨骼名清单资产名
        public const string CONTROLLER_COMMON = "com_controller"; // 通用动作控制器资源名
        public const string BONE_PREFAB_EXP = "exp"; // 眼、嘴、眉毛共用的骨架 prefab 名
        public const string STATE_IDLE = "com_idle01"; // 通用待机动作状态名
        public const string TYPE_KEY_BONE_NAMES = "PartBoneNamesHolder"; // 无对象名骨骼清单资产的 Bundle 类型键
        public const string BIND_NODE_HEAD = "Dummy_Head001"; // 外部挂件默认头部挂点节点名

        // 资源后缀
        public const string SUFFIX_PREFAB = ".prefab"; // prefab 资源后缀
        public const string SUFFIX_ASSET = ".asset"; // ScriptableObject 资源后缀
        public const string SUFFIX_CONTROLLER = ".controller"; // 动画控制器资源后缀
        public const string SUFFIX_MESH = ".mesh"; // 网格资源后缀
        public const string SUFFIX_MATERIAL = ".mat"; // 材质资源后缀

        // 运行时 Bundle 路径格式
        public const string BUNDLE_PREFAB_FORMAT = "character/{0}/prefab"; // 组合 prefab 与骨骼名清单所在 Bundle
        public const string BUNDLE_MESH_FORMAT = "character/{0}/mesh"; // zout 网格所在 Bundle
        public const string BUNDLE_MATERIAL_FORMAT = "character/{0}/mat"; // 材质所在 Bundle
        public const string BUNDLE_BONE_FORMAT = "character/{0}/bone"; // 部件骨架 prefab 所在 Bundle
        public const string BUNDLE_ANIMATION_FORMAT = "character/{0}/animation"; // 动画控制器与片段所在 Bundle

        // 编辑器资源目录格式
        public const string EDITOR_PREFAB_FOLDER_FORMAT = "character/zout/{0}/{0}_prefab/"; // 编辑器组合 prefab 目录
        public const string EDITOR_MESH_FOLDER_FORMAT = "character/zout/{0}/{0}_mesh/"; // 编辑器 zout 网格目录
        public const string EDITOR_MATERIAL_FOLDER_FORMAT = "character/{0}/mat/"; // 编辑器材质目录
        public const string EDITOR_BONE_FOLDER_FORMAT = "character/zout/{0}/{0}_bone/"; // 编辑器部件骨架目录
        public const string EDITOR_ANIMATION_FOLDER_FORMAT = "character/zout/{0}/animation/"; // 编辑器动画目录

        // 缓存键与日志模板
        public const string ASSET_CACHE_KEY_FORMAT = "{0}{1}{2}"; // 资源缓存键：编辑器目录 + 资产名 + 后缀
        public const string LOG_ASSEMBLE_FAILED = "[CharacterAssembler] 角色组装失败：{0}"; // 组装失败总日志
        public const string LOG_PART_SKIPPED = "[CharacterAssembler] 跳过部件 {0}：{1}"; // 单个部件跳过日志
        public const string LOG_ASSEMBLE_DONE = "[CharacterAssembler] 完成：module={0}, parts={1}, renderers={2}"; // 完成摘要
        public const string LOG_BUNDLE_LOAD_FAILED = "[CharacterAssembler] 角色资源 Bundle 加载失败：{0}"; // Bundle 加载失败日志
        public const string LOG_ASSET_LOAD_FAILED = "[CharacterAssembler] 角色资源加载失败：{0}"; // 单个资源加载失败日志
        public const string LOG_EXTERNAL_PARSE_FAILED = "[AvatarStringParser] 外部挂件 avatar 串解析失败：{0}"; // 挂件串解析失败日志
        public const string LOG_EXTERNAL_TEMPLATE_MISSING = "[CharacterAssembler] 外部挂件模板缺失：{0}"; // 挂件模板缺失日志
        public const string LOG_EXTERNAL_EMPTY = "[CharacterAssembler] 外部挂件未绑定任何部件：{0}"; // 挂件空绑定日志
        public const string LOG_EXTERNAL_BIND_MISSING = "[CharacterAssembler] 主角色缺少挂件挂点：{0}"; // 挂件挂点缺失日志
        public const string LOG_BONE_SOURCE_MISSING = "[CharacterAssembler] 部件骨架缺失：module={0}, mesh={1}"; // 部件骨架缺失日志
    }
}
