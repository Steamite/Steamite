using Grid.New;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
public class DeconstructNew : GridTilesModeNew
{
    protected override bool CheckObstructions(int2 tileGridPosition, int tileLocalIndex, LevelGridTile tile, float3 nextPos, ref NativeList<int3> visitedChunks)
    {
        TileType tileType = (TileType)tile.Type;
        if (tileType >= TileType.Building)
        {
            controller.SetBuildingHighligh(tileGridPosition, true, tile.Amount, hoverColor);
            return true;
        }
        return false;
    }


    public override void MouseTrack(float highHeight, Ray _ray)
    {
        int2 lastPos = controller.hoverWorldPosition;

        base.MouseTrack(highHeight, _ray);
        if (!lastPos.Equals(controller.hoverWorldPosition))
        {
        }
    }

    protected override void FallbackColor(LevelGridTile tile, int index, int2 prevPos)
    {
        controller.hoverWorldPosition = prevPos;
        controller.ClearHoverMaterial(ModesNew.MaterialType.Buildings);
    }

    public override void DownObject()
    {
        if (controller.hoverTileType < TileType.Building)
            return;
        SceneRefs.World.WorldBuildings.RemoveBuilding(controller.hoverLocalIndex);
        controller.RefreshHover();
    }
}
