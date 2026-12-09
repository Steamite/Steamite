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

    /*public void RefreshDownedTile()
    {
        var tile = controller.world.currentLevel.renderGrid[controller.clickedIndex];
        HandleSelectionTypes(tile, controller.clickedIndex, controller.clickedWorldPosition);
    }

    protected override void FallbackColor(LevelGridTile tile, int index, int2 prevPos)
    {
        //if (!CheckChunk(prevPos, tile))
        base.FallbackColor(tile, index, prevPos);
    }*/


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
