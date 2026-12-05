using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New;
using Assets.Scripts.Base_Assembly.Game.Grid.GridTiles.New;
using Grid.New;
using JobFind;
using System;
using System.Collections.Generic;
using System.Text;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

public class DigReal : GridTilesModeNew
{
    [SerializeField] Color RemoveColor;
    [SerializeField] Color toBeDugColor;
    [SerializeField] Color toBeDugColorRoad;

    [SerializeField] LevelRenderer renderer;

    [SerializeField] JobOfferManager jobLinker;

    bool drag = false;


    public override void MouseTrack(float distance, float lowHeight, Plane low, Ray _ray)
    {
        int2 lastPos = controller.hoverWorldPosition;

        base.MouseTrack(distance, lowHeight, low, _ray);

        if (drag == true && !lastPos.Equals(controller.hoverWorldPosition))
        {
            CalculateTiles();
        }
    }

    protected override bool CheckTopObstruction(int2 pos, int index, LevelGridTile tile)
    {
        TileType tileType = tile.TType;

        if (tileType == TileType.Wall)
        {
            var world = SceneRefs.World;
            int worldIndex = world.GetWorldIndex(pos);

            if (drag)
            {
                controller.SetGridHoverColor(pos, removing ? RemoveColor : toBeDugColor, tileType, index, 0.0001f);
            }
            else
            {
                if (SceneRefs.World.currentOverlay.markedTilesGrid.GetBits(worldIndex) == 1)
                    controller.SetGridHoverColor(pos, RemoveColor, tileType, index, 0.0001f);
                else
                    controller.SetGridHoverColor(pos, toBeDugColor, tileType, index, 0.0001f);
            }

        }
        else
            return false;

        return true;
    }

    protected override bool CheckMidObstruction(int2 pos, int index, LevelGridTile tileType)
    {
        return false;
    }

    protected override void FallbackColor(LevelGridTile tile, int index, int2 worldPosition)
    {
        controller.ClearHoverMaterial();
        controller.hoverWorldPosition = worldPosition;
    }


    public override void DownObject()
    {
        if (drag == false)
            InitDrag();

        CalculateTiles();
    }

    int2 startDragWorldPos;
    int2 lastDragWorldPos;
    bool removing;
    void InitDrag()
    {
        drag = true;
        startDragWorldPos = controller.hoverWorldPosition;
        lastDragWorldPos = startDragWorldPos;
        Debug.Log("startDrag");
        var world = SceneRefs.World;
        int worldIndex = world.GetWorldIndex(startDragWorldPos);
        removing = world.currentOverlay.markedTilesGrid.GetBits(worldIndex) == 1;
        if(removing)
            Debug.Log("removing");
    }

    public override void UpObject()
    {
        drag = false;

        int2 minPos = math.min(startDragWorldPos, lastDragWorldPos);
        int2 maxPos = math.max(startDragWorldPos, lastDragWorldPos);


        int2 position;
        int worldIndex;

        GridWorld world = SceneRefs.World;
        var level = world.currentLevel;
        var overlay = world.currentOverlay;
        int levelNumber = world.CurrentLevelIndex;
        ulong targetBit = (ulong)(removing ? 1 : 0);
        for (int y = minPos.y; y <= maxPos.y; y++)
        {
            position.y = y;
            position.x = minPos.x;

            worldIndex = world.GetWorldIndex(position);
            int globalIndex = worldIndex + (levelNumber * world.GridSizeScaled);
            for (int x = minPos.x; x <= maxPos.x; x++)
            {
                if (world.GetActiveTile(x, y).TType == TileType.Wall)
                {
                    if (overlay.markedTilesGrid.GetBits(worldIndex) == targetBit)
                    {
                        jobLinker.MarkTile(globalIndex);
                        overlay.markedTilesGrid.Set(worldIndex, !removing);
                    }
                    overlay.overlayGrid[worldIndex] = overlay.overlayGrid[worldIndex].R((byte)(removing ? 0 : 255));
                }
                else
                {
                    overlay.overlayGrid[worldIndex] = overlay.overlayGrid[worldIndex].R(0);
                }
                globalIndex++;
                worldIndex++;
            }
        }
        jobLinker.ApplyMark(!removing);

        renderer.UpdateOverlayTexture();
        controller.RefreshHover();
    }

    void CalculateTiles()
    {
        int2 newPosition = controller.hoverWorldPosition;

        int2 minPos = math.min(startDragWorldPos, newPosition);
        int2 maxPos = math.max(startDragWorldPos, newPosition);

        int2 totMin = math.min(minPos, lastDragWorldPos);
        int2 totMax = math.max(maxPos, lastDragWorldPos);

        int2 position;
        int worldIndex;

        for (int y = totMin.y; y <= totMax.y; y++)
        {
            position.y = y;
            position.x = totMin.x;
            worldIndex = SceneRefs.World.GetWorldIndex(position);
            var overlay = SceneRefs.World.currentOverlay;

            NativeArray<OverlayData> overlayGrid = overlay.overlayGrid;

            bool clear = y < minPos.y || y > maxPos.y;
            for (int x = totMin.x; x <= totMax.x; x++)
            {
                bool isUnSet = overlay.markedTilesGrid.GetBits(worldIndex) == 0;
                if (clear || x < minPos.x || x > maxPos.x)
                {
                    if (isUnSet)
                    {
                        overlayGrid[worldIndex] = overlayGrid[worldIndex].R(0);// = 0;
                    }
                    else if (removing)
                    {
                        overlayGrid[worldIndex] = overlayGrid[worldIndex].R(255);
                    }
                }
                else
                {
                    if (isUnSet)
                        overlayGrid[worldIndex] = overlayGrid[worldIndex].R((byte)(removing ? 90 : 200));
                    else if(removing)
                    {
                        overlayGrid[worldIndex] = overlayGrid[worldIndex].R(115);
                    }
                }
                worldIndex++;
            }
        }

        renderer.UpdateOverlayTexture();
        lastDragWorldPos = newPosition;
    }
}
