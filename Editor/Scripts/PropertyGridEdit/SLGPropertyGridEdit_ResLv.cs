using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ST.Core.Logging;

namespace ST.SLG
{
    /// <summary>
    /// SLG 属性网格编辑器：资源等级属性层、场景与区域数据填充（分部类）。
    /// </summary>
    public partial class SLGPropertyGridEdit
    {
        static void CreateResLvPropertyLayer(GameObject rootGo, int layerIndex)
        {
            SLGEditUtils.CreateSLGLayer(rootGo, SLGEditDefine.s_SLGEditLayerResLvProperty_NodeName, layerIndex);
        }

        static void FillSceneResLvPropertyInfo(SLGSceneDB sceneDB, GameObject obj, Vector2Int propPos)
        {
            var propertyDB = sceneDB.GetOrCreatePropertyGridDB(propPos);
            if (propertyDB == null)
                return;

            var objName = obj.name;
            if (!objName.Contains(SLGEditDefine.s_SLGResLvProperty_PrefabPrefix))
                return;

            objName = objName.Replace(SLGEditDefine.s_SLGResLvProperty_PrefabPrefix, "");

            try
            {
                var val = int.Parse(objName);
                propertyDB.resLvType = (byte)val;
            }
            catch
            {
                STLogger.LogErrorF("[SceneStreamerSLG][FillSceneResLvPropertyInfo] [propPos]({0}) [objName]({1})",
                    propPos, obj.name);
            }
        }

        static void FillAreaResLvStateLayer(SLGSceneDB sceneDB, SLGAreaSetDB areaSetDB, SLGAreaPropertyInfoLayerDB layer)
        {
            var areaDBList = areaSetDB.areaDBList;
            if (areaDBList == null)
                return;

            var propertyTexSeqWidth = layer.propertyTexSeqWidth;
            var propertyTexSeqHeight = layer.propertyTexSeqHeight;

            foreach (var areaDB in areaDBList)
            {
                if (areaDB == null)
                    continue;

                var gridSet = areaDB.gridSet;
                if (gridSet == null)
                    continue;

                var startPos = gridSet.startPos;
                var endPos = gridSet.endPos;

                SLGAreaPropertyInfoBlockDB block = new SLGAreaPropertyInfoBlockDB();
                layer.blockList.Add(block);

                for (int y = startPos.y; y < endPos.y; y++)
                {
                    for (int x = startPos.x; x < endPos.x; x++)
                    {
                        var logicPos = new Vector2Int(x, y);
                        SLGPropertyGridDB propGridDB = sceneDB.FindPropertyGridDB(logicPos);

                        Matrix4x4 matrix = SLGUtils.s_UnVisMatrix;
                        Vector4 uvScaleOffset = SLGUtils.s_DefaultUVScaleOffset;

                        if (propGridDB.resLvType > 0 && propGridDB.resLvType <= propertyTexSeqWidth * propertyTexSeqHeight)
                        {
                            var grid = gridSet.FindAreaGridDB(logicPos);
                            if (grid != null)
                            {
                                matrix = grid.matrix;

                                var seqFrameIndex = propGridDB.resLvType - 1;
                                uvScaleOffset = SLGUtils.CalcUVScaleOffset(seqFrameIndex, 
                                    propertyTexSeqWidth, propertyTexSeqHeight);
                            }
                        }

                        block.matrixList.Add(matrix);
                        block.uvScaleOffsetList.Add(uvScaleOffset);
                    }
                }
            }
        }
    }
}
