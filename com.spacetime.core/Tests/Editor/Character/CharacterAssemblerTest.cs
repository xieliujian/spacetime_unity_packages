using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace ST.Core.Tests
{
    /// <summary>在模板工程的 BuildRes 角色 Bundle 上验证基础角色组装的端到端结果。</summary>
    public sealed class CharacterAssemblerTest
    {
        /// <summary>默认剑士男 avatar 串，用于组装 8 个基础部件并播放待机动作。</summary>
        const string DEFAULT_AVATAR_12001 =
            "c001|bodyp|c001_bodyp00003_t1|bodys|c001_bodys00003_t1|head|c001_head00001_t1"
            + "|eye|c001_eye0008_t1|mouth|c001_mouth0005_t1|eyebrow|c001_eyebrow0004_t1"
            + "|hair|c001_hair10011_t1|ear|c001_ear00001_t1";

        /// <summary>赛博朋克男主体 avatar 串，外部挂件由 f401 的 bodyp00046 提供。</summary>
        const string CYBER_MALE_MAIN_AVATAR =
            "c001|bodyp|c001_bodyp11005_t1|bodys|c001_bodys11005_t1|head|c001_head00001_t1"
            + "|eye|c001_eye0008_t1|mouth|c001_mouth0005_t1|eyebrow|c001_eyebrow0004_t1"
            + "|hair|c001_hair30004_t1|ear|c001_ear00001_t1";

        /// <summary>跳跳僵尸男主体 avatar 串，外部挂件由 f419 的 bodyp00001 提供。</summary>
        const string ZOMBIE_MALE_MAIN_AVATAR =
            "c001|bodyp|c001_bodyp11006_t1|bodys|c001_bodys11006_t1|head|c001_head00001_t1"
            + "|eye|c001_eye0008_t1|mouth|c001_mouth0005_t1|eyebrow|c001_eyebrow0004_t1"
            + "|hair|c001_hair10011_t1|ear|c001_ear00001_t1";

        /// <summary>跳跳僵尸女主体 avatar 串，外部挂件由 f420 的 bodyp00001 提供。</summary>
        const string ZOMBIE_FEMALE_MAIN_AVATAR =
            "c001|bodyp|c001_bodyp21006_t1|bodys|c001_bodys21006_t1|head|c001_head00001_t1"
            + "|eye|c001_eye0013_t1|mouth|c001_mouth0003_t1|eyebrow|c001_eyebrow0002_t1"
            + "|hair|c001_hair20017_t1|ear|c001_ear00001_t1";

        /// <summary>使用角色 AssetBundle 按默认 avatar 串组装角色并检查渲染器、骨骼、材质与 Animator。</summary>
        [NUnit.Framework.Test]
        public void AssembleDefaultAvatarBuildsRenderersAndAnimator()
        {
            string buildResDir = Path.Combine(Application.dataPath, "../BuildRes");
            string characterDbPath = Path.Combine(buildResDir, "assetbundledb_character.txt");
            bool hasCharacterBundle = File.Exists(characterDbPath);
            if (!hasCharacterBundle)
            {
                Assert.Ignore("缺少 BuildRes/assetbundledb_character.txt，跳过角色组装集成测试。");
            }

            bool previousUseAssetBundle = ResourceModule.useAssetBundle;
            ResourceModule.useAssetBundle = true;
            ResourceModule resourceModule = new ResourceModule();
            resourceModule.SetConfig(new FakeResourceConfig(string.Empty, "assetbundledb.txt"));
            resourceModule.DoInit();
            CharacterAssembler assembler = new CharacterAssembler(resourceModule);
            CharacterView view = null;
            try
            {
                bool isInitialized = resourceModule.isInitialized;
                Assert.IsTrue(isInitialized, "ResourceModule 未初始化");

                CharacterAssemblyRequest request = new CharacterAssemblyRequest();
                request.avatarString = DEFAULT_AVATAR_12001;
                view = assembler.Assemble(request);
                Assert.IsNotNull(view, "默认 avatar 串未能组装出角色视图");

                int rendererCount = view.rendererCount;
                Assert.AreEqual(8, rendererCount);

                SkinnedMeshRenderer bodyRenderer = view.GetRenderer("bodyp00003");
                Assert.IsNotNull(bodyRenderer);
                Assert.IsNotNull(bodyRenderer.sharedMesh);
                int boneCount = bodyRenderer.bones.Length;
                Assert.Greater(boneCount, 0);
                Material bodyMaterial = bodyRenderer.sharedMaterial;
                Assert.IsNotNull(bodyMaterial);

                Animator animator = view.animator;
                Assert.IsNotNull(animator);
                Assert.IsNotNull(animator.runtimeAnimatorController);
                Assert.IsNotNull(animator.avatar);

                bool isIdlePlayed = view.PlayState(CharacterAssetDefine.STATE_IDLE);
                Assert.IsTrue(isIdlePlayed);
            }
            finally
            {
                if (view != null)
                {
                    view.Destroy();
                }

                assembler.ClearCache();
                resourceModule.DoClose();
                ResourceModule.useAssetBundle = previousUseAssetBundle;
            }
        }

        /// <summary>验证 f401、f419、f420 三个外部挂件模块都能把网格与骨骼绑定到主角色上。</summary>
        [NUnit.Framework.Test]
        public void AssembleExternalAccessoriesAttachesF401F419F420Renderers()
        {
            string buildResDir = Path.Combine(Application.dataPath, "../BuildRes");
            string characterDbPath = Path.Combine(buildResDir, "assetbundledb_character.txt");
            bool hasCharacterBundle = File.Exists(characterDbPath);
            if (!hasCharacterBundle)
            {
                Assert.Ignore("缺少 BuildRes/assetbundledb_character.txt，跳过外部挂件组装测试。");
            }

            bool previousUseAssetBundle = ResourceModule.useAssetBundle;
            ResourceModule.useAssetBundle = true;
            ResourceModule resourceModule = new ResourceModule();
            resourceModule.SetConfig(new FakeResourceConfig(string.Empty, "assetbundledb.txt"));
            resourceModule.DoInit();
            CharacterAssembler assembler = new CharacterAssembler(resourceModule);
            try
            {
                CheckExternalAccessory(
                    assembler,
                    CYBER_MALE_MAIN_AVATAR,
                    "f401|bodyp|f401_bodyp00046_t1",
                    "bodyp00046",
                    "f401_bodyp00046_t1",
                    1);
                CheckExternalAccessory(
                    assembler,
                    ZOMBIE_MALE_MAIN_AVATAR,
                    "f419|bodyp|f419_bodyp00001_t1",
                    "bodyp00001",
                    "f419_bodyp00001_t1",
                    5);
                CheckExternalAccessory(
                    assembler,
                    ZOMBIE_FEMALE_MAIN_AVATAR,
                    "f420|bodyp|f420_bodyp00001_t1",
                    "bodyp00001",
                    "f420_bodyp00001_t1",
                    5);
            }
            finally
            {
                assembler.ClearCache();
                resourceModule.DoClose();
                ResourceModule.useAssetBundle = previousUseAssetBundle;
            }
        }

        /// <summary>组装一个带单个外部挂件的造型并检查挂件渲染器、骨骼数与材质名。</summary>
        /// <param name="assembler">已注入资源模块的组装器。</param>
        /// <param name="mainAvatar">主角色 avatar 串。</param>
        /// <param name="externalAvatar">外部挂件 avatar 串。</param>
        /// <param name="accessoryMeshName">外部挂件的网格名。</param>
        /// <param name="expectedMaterialName">外部挂件首个子网格的材质名。</param>
        /// <param name="expectedBoneCount">外部挂件网格的绑定骨骼数量。</param>
        static void CheckExternalAccessory(
            CharacterAssembler assembler,
            string mainAvatar,
            string externalAvatar,
            string accessoryMeshName,
            string expectedMaterialName,
            int expectedBoneCount)
        {
            CharacterAssemblyRequest request = new CharacterAssemblyRequest();
            request.avatarString = mainAvatar;
            CharacterExternalAvatar external = new CharacterExternalAvatar();
            external.avatarString = externalAvatar;
            request.externalAvatars.Add(external);
            CharacterView view = assembler.Assemble(request);
            try
            {
                Assert.IsNotNull(view, "外部挂件组装失败：" + externalAvatar);
                int rendererCount = view.rendererCount;
                Assert.AreEqual(9, rendererCount);

                SkinnedMeshRenderer accessoryRenderer = view.GetRenderer(accessoryMeshName);
                Assert.IsNotNull(accessoryRenderer, "缺少外部挂件渲染器：" + accessoryMeshName);
                Assert.IsNotNull(accessoryRenderer.sharedMesh);
                int boneCount = accessoryRenderer.bones.Length;
                Assert.AreEqual(expectedBoneCount, boneCount);
                Material accessoryMaterial = accessoryRenderer.sharedMaterial;
                Assert.IsNotNull(accessoryMaterial);
                Assert.AreEqual(expectedMaterialName, accessoryMaterial.name);

                Transform mountRoot = accessoryRenderer.transform.parent;
                Transform externalRoot = mountRoot.parent;
                Transform bindBone = externalRoot.parent;
                Assert.AreEqual(CharacterAssetDefine.BIND_NODE_HEAD, bindBone.name);
                Bounds accessoryBounds = accessoryRenderer.bounds;
                float accessoryCenterY = accessoryBounds.center.y;
                Assert.Greater(accessoryCenterY, 1.0f, "外部挂件没有挂到头部挂点高度");
            }
            finally
            {
                if (view != null)
                {
                    view.Destroy();
                }
            }
        }
    }
}
