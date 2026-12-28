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
    }
}
