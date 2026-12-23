using Grid.New;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

public class UpgradeNew : GridTilesModeNew
{
    protected override bool CheckObstructions(int2 tilefloat3ition, int tileLocalIndex, LevelGridTile tile, float3 nextPos, ref NativeList<int3> visitedChunks)
    {
        throw new System.NotImplementedException();
    }

    public override void DownObject()
    {        
        throw new System.NotImplementedException();
    }
}
