using Grid.New;
using System;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using static UnityEditor.PlayerSettings;

public class DigAdmin : GridTilesModeNew
{
    [SerializeField] Color RemoveColor;
    [SerializeField] Color toBeDugColor;
    [SerializeField] Color toBeDugColorRoad;

    bool drag = false;


    public override void MouseTrack(float highHeight, Ray _ray)
    {
        int2 lastPos = controller.hoverWorldPosition;

        base.MouseTrack(highHeight, _ray);

        if (drag == true && !lastPos.Equals(controller.hoverWorldPosition))
        {
            DownObject();
        }
    }

    protected override bool CheckObstructions(int2 tileGridPosition, int tileLocalIndex, LevelGridTile tile, float3 nextPos, ref NativeList<int3> visitedChunks)
    {
        TileType tileType = tile.TType;

        if (tileType == TileType.Wall)
            controller.SetGridHoverColor(tileGridPosition, toBeDugColor, tileType, tileLocalIndex, 0.0001f);
        else
            return false;

        return true;
    }

    protected override void FallbackColor(LevelGridTile tile, int index, int2 pos)
    {
        TileType type = tile.TType;
        if (type == TileType.Road || type == TileType.Empty)
            controller.SetGridHoverColor(pos, toBeDugColor, type, index, -0.0001f);

        else
            controller.ClearHoverMaterial();
    }



    public override void DownObject()
    {
        var tile = controller.world.GetActiveTile(
            controller.hoverWorldPosition.x,
            controller.hoverWorldPosition.y,
            out int index);
        HandleSelectionTypes(tile, index, controller.hoverWorldPosition);

        drag = true;
    }

    public override void UpObject()
    {
        drag = false;
    }

    void HandleSelectionTypes(LevelGridTile tile, int gridIndex, int2 worldPos)
    {
        TileType type = tile.TType;
        switch (type)
        {
            case TileType.Wall:
                controller.DamageClickedRock(type, gridIndex);
                break;
            case TileType.Road:
            case TileType.Empty:
                controller.DamageClickedRock(type, gridIndex);
                break;
        }
    }
}
