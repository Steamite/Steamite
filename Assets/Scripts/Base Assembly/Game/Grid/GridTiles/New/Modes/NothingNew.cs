using Grid.New;
using JobFind;
using ModesNew;
using System;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Rendering;
using UnityEngine;
using static UnityEditor.PlayerSettings;

[Serializable]
[MaterialProperty("_MySelectionId")]
public struct EntitySelectionId : IComponentData
{
    public float Value;
}


public class NothingNew : GridTilesModeNew
{
    [Header("Colors")]
    [SerializeField] Color selectionColor;
    [SerializeField] JobOfferManager manager;
    IMousePosSetter posSetter;

    private void Awake()
    {
        posSetter = GetComponent<IMousePosSetter>();
    }

    public override void InitMode(MouseController _mouseController)
    {
        base.InitMode(_mouseController);
        SceneRefs.World.AttachChange((_, _) =>
        {
            InfoWindowAdapter.Window.Close();
            controller.DeselectObjects();
        });
    }

    public override void DownObject()
    {
        var tile = controller.world.GetActiveTile(
            controller.hoverWorldPosition.x,
            controller.hoverWorldPosition.y,
            out int index);
        HandleSelectionTypes(tile, index, controller.hoverWorldPosition);
    }

    public void RefreshDownedTile()
    {
        var tile = controller.world.currentLevel.renderGrid[controller.clickedIndex];
        HandleSelectionTypes(tile, controller.clickedIndex, controller.clickedWorldPosition);
    }

    protected override bool CheckMidObstruction(int2 pos, int localIndex, LevelGridTile tile)
    {
        if (CheckChunk(pos, tile))
            return true;

        return base.CheckMidObstruction(pos, localIndex, tile);
    }

    private bool CheckChunk(int2 pos, LevelGridTile tile, bool hover = true)
    {
        TileType tileType = (TileType)tile.Type;
        if (tileType == TileType.Road || tileType == TileType.Empty)
        {
            int globalPos = Recalculation.GlobalIndexFromGlobalPos(
                new(pos.x,
                    controller.world.CurrentLevelIndex,
                    pos.y),
                controller.world.GridSizeScaled,
                controller.world.LargestLevelDimensionScaled);

            if (manager.GetChunkAtPosition(globalPos, out float index, out Entity entity))
            {
                controller.SetChunkHighlight((int)index, hover, pos);
                if (!hover)
                    InfoWindowAdapter.Window.Open(entity, InfoMode.Chunk);
                return true;
            }
        }

        return false;
    }

    protected override void FallbackColor(LevelGridTile tile, int index, int2 prevPos)
    {
        if (!CheckChunk(prevPos, tile))
            base.FallbackColor(tile, index, prevPos);
    }


    void HandleSelectionTypes(LevelGridTile tile, int localIndex, int2 worldPos)
    {
        switch ((TileType)tile.Type)
        {
            case TileType.Wall:
                InfoWindowAdapter.Window.Open(localIndex, InfoMode.Rock);

                controller.SetGridSelectColor(worldPos, selectionColor, 0.0001f);

                controller.clickedWorldPosition = worldPos;
                //controller.clickedType = tile.Type;
                controller.clickedIndex = localIndex;
                Debug.Log(tile);
                break;
            case TileType.Road:
            case TileType.Empty:
                //InfoWindowAdapter.Window.Open(tile, InfoMode.None);
                if(CheckChunk(worldPos, tile, false))
                {
                    controller.clickedIndex = localIndex;
                }
                else
                {
                    controller.SetGridSelectColor(worldPos, selectionColor, -0.0001f);
                    InfoWindowAdapter.Window.Close();
                    //controller.clickedType = tile.Type;
                    controller.clickedIndex = localIndex;
                    posSetter.SetPos(worldPos);
                }
                controller.clickedWorldPosition = worldPos;

                break;
            case TileType.Building:
            case TileType.Elevator:
            case TileType.PassableBuilding:
                InfoWindowAdapter.Window.Open(localIndex, InfoMode.Building);
                controller.SetBuildingHighligh(worldPos, false, tile.Amount, selectionColor);
                //posSetter.SetBuilding(tile.Amount);
                break;
        }
    }
}
