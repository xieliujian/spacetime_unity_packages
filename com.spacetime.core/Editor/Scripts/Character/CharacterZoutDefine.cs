namespace ST.Core
{
    /// <summary>
    /// 角色 zout 导出的常量定义：源目录、输出目录、文件名、节点名、日志模板与阈值集中在此，
    /// 供 CharacterZoutExporter 的各个 partial 文件共用。
    /// </summary>
    public static class CharacterZoutDefine
    {
        // 目录
        public const string CHARACTER_ROOT = BuildDefine.CHARACTER_ROOT; // 角色资源根目录
        public const string ZOUT_ROOT = BuildDefine.CHARACTER_ZOUT_ROOT; // zout 程序资源根目录
        public const string FBX_DIR_SUFFIX = "_fbx"; // 角色分部件 FBX 子目录后缀
        public const string MAT_DIR_NAME = "mat"; // 角色材质子目录名
        public const string ANIMATION_DIR_NAME = "animation"; // 角色动画源子目录名
        public const string ANIMATION_COM_DIR_NAME = "com"; // 通用动作 FBX 子目录名
        public const string LOOK_PREFAB_DIR_NAME = "prefabs"; // 造型 prefab 子目录名
        public const string ZOUT_MESH_DIR_SUFFIX = "_mesh"; // zout 网格输出目录后缀
        public const string ZOUT_BONE_DIR_SUFFIX = "_bone"; // zout 骨架输出目录后缀
        public const string ZOUT_PREFAB_DIR_SUFFIX = "_prefab"; // zout 组合 prefab 输出目录后缀
        public const string ZOUT_DATA_DIR_NAME = "data"; // zout 依赖数据输出目录名
        public const string ZOUT_ANIMATION_DIR_NAME = "animation"; // zout 动画与控制器输出目录名

        // 角色名与配件目录（f401 赛博头饰、f419 僵尸男头饰、f420 僵尸女头饰）
        public const string CHARACTER_C001 = "c001"; // 主角色目录名
        public static readonly string[] ACCESSORY_CHARACTERS = // 需要导出 zout 网格的头饰目录
        {
            "f401", "f419", "f420",
        };

        // 输出文件名
        public const string FILE_CHARACTER_BASE_PREFAB = "characterbase.prefab"; // 角色骨架根 prefab
        public const string FILE_SMR_ROOT_PREFAB = "smrroot.prefab"; // 蒙皮渲染器挂载根 prefab
        public const string FILE_BONE_TEMPLATE_PREFAB = "bonetemplate.prefab"; // 全量骨骼模板 prefab
        public const string FILE_BONE_NAMES_ASSET = "bonenames.asset"; // 部件骨骼名清单资产
        public const string FILE_CONTROLLER = "com_controller.controller"; // 通用动作控制器
        public const string DEPEND_FILE_SUFFIX = "_depend.json"; // 依赖数据文件名后缀

        // 节点与状态命名
        public const string NAME_CHARACTER_BASE = "characterbase"; // 骨架根节点名
        public const string NAME_SMR_ROOT = "smrroot"; // 蒙皮渲染器挂载根节点名
        public const string NAME_BONE_TEMPLATE = "bonetemplate"; // 骨骼模板根节点名
        public const string CONTROLLER_LAYER_BASE = "Base"; // 控制器基础层名
        public const string CONTROLLER_ENTRY_CLIP_KEY = "_com_idle01"; // 默认状态优先匹配的片段名关键字

        // 部件名特例
        public const string PART_BASE = "base"; // 基础骨架部件，不参与骨骼模板合并
        public const string PART_EXP = "exp"; // 表情部件，不参与骨骼模板合并

        // 扩展名（小写）
        public const string EXT_FBX = ".fbx"; // FBX 扩展名
        public const string EXT_PREFAB = ".prefab"; // prefab 扩展名
        public const string EXT_MESH = ".mesh"; // 网格资产扩展名
        public const string EXT_ANIM = ".anim"; // 旧版独立动画片段扩展名（导出时清理）
        public const string EXT_JSON = ".json"; // 依赖数据扩展名

        // 依赖数据
        public const string LIST_SPLIT_CHAR = "|"; // 依赖数据中网格与材质清单的分隔符
        public const string ANIMATION_PREVIEW_CLIP_PREFIX = "__preview__"; // FBX 导入器附带的预览片段名前缀

        // 包围盒阈值
        public const float BOUNDS_EXTENT_LIMIT = 1000f; // 超过该半径的包围盒视为异常
        public const float BOUNDS_EXTENT_FALLBACK = 5f; // 异常包围盒的回退半径

        // 日志与异常模板
        public const string LOG_EXPORT_DONE = "[CharacterZoutExporter] 导出完成：{0}"; // 总导出完成
        public const string LOG_EXPORT_FAILED = "[CharacterZoutExporter] 导出失败："; // 总导出失败
        public const string LOG_CHARACTER_SUMMARY = "[CharacterZoutExporter] {0}: parts={1}, animations={2}"; // 角色导出摘要
        public const string LOG_ACCESSORY_SUMMARY = "[CharacterZoutExporter] {0}: accessory meshes={1}"; // 配件导出摘要
        public const string LOG_CONTROLLER_SUMMARY = "[CharacterZoutExporter] {0}: states={1}"; // 控制器导出摘要
        public const string LOG_ANIMATION_CLEANUP = "[CharacterZoutExporter] 已清理旧版独立动画资产：{0}"; // 旧版 anim 清理摘要
        public const string LOG_PREFAB_SUMMARY = "[CharacterZoutExporter] {0}: prefab assets done"; // 组合资源导出摘要
        public const string LOG_LOOK_RELINK_SUMMARY = "[CharacterZoutExporter] {0}: looks={1}, relinked={2}"; // 造型重绑摘要
        public const string LOG_ANIMATION_CLIP_MISSING = "[CharacterZoutExporter] 动画 FBX 无 AnimationClip："; // 动画缺片段
        public const string LOG_LOOK_DIR_MISSING = "[CharacterZoutExporter] 找不到造型 prefab 目录："; // 缺造型目录
        public const string ERR_FBX_DIR_MISSING = "找不到角色 FBX 目录："; // 缺 FBX 目录
        public const string ERR_MODEL_MISSING = "无法加载 FBX 模型："; // 缺 FBX 模型
        public const string ERR_PREFAB_SAVE_FAILED = "prefab 保存失败："; // prefab 保存失败
        public const string ERR_ANIM_CLIP_MISSING = "找不到动画片段资产："; // 缺动画片段
        public const string ERR_LOOK_PREFAB_MISSING = "无法加载造型 prefab："; // 缺造型 prefab
        public const string ERR_MESH_NOT_FOUND = "找不到 zout 网格："; // 缺 zout 网格
        public const string ERR_MODULE_UNRESOLVED = "无法从资源路径识别角色模块："; // 无法识别模块名
    }
}
