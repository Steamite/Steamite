using Grid.New;
using JobFind;
using ModesNew;
using System;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Rendering;
using UnityEngine;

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
    /*
        Entity hoverEntity;
        int hoverId;*/

    InfoMode lastHoverObject;
    float entityId;
    Entity hoverEntity;

    protected override bool CheckObstructions(int2 tileGridPosition, int tileLocalIndex, LevelGridTile tile, float3 nextPos, ref NativeList<int3> visitedChunks)
    {
        entityId = -1;
        TileType type = tile.TType;

        if (TestRock(type))
        {
            lastHoverObject = InfoMode.Rock;
            controller.SetGridHoverColor(tileGridPosition, hoverColor, type, tileLocalIndex, 0.001f);
            return true;
        }

        if (TestHuman(nextPos.y, type, tileGridPosition, ref visitedChunks, out float humanId, out Entity human))
        {
            entityId = humanId;
            hoverEntity = human;

            lastHoverObject = InfoMode.Human;
            controller.SetHumanHighlight(humanId, true, tileGridPosition);
            return true;
        }

        if (TestBuilding(nextPos.y, type))
        {
            entityId = tile.Amount;
            lastHoverObject = InfoMode.Building;
            controller.SetBuildingHighligh(tileGridPosition, true, tile.Amount);
            return true;
        }
        
        if(TestChunk(nextPos.y, type, tileGridPosition, out float chunkId, out Entity chunk))
        {
            entityId = chunkId;
            hoverEntity = chunk;

            lastHoverObject = InfoMode.Chunk;
            controller.SetChunkHighlight(chunkId, true, tileGridPosition);
            return true;
        }

        return false;
    }

    protected override void FallbackColor(LevelGridTile tile, int index, int2 prevPos)
    {
        lastHoverObject = InfoMode.None;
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
                if (lastHoverObject == InfoMode.Chunk)
                {
                    controller.clickedIndex = (int)entityId;
                    controller.SetChunkHighlight(entityId, false, worldPos);
                    InfoWindowAdapter.Window.Open(hoverEntity, InfoMode.Chunk);
                }
                else if (lastHoverObject == InfoMode.Human)
                {
                    controller.clickedIndex = (int)entityId;
                    controller.SetHumanHighlight(entityId, false, worldPos);
                    InfoWindowAdapter.Window.Open(hoverEntity, InfoMode.Human);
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
