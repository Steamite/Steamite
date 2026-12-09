using Assets.Scripts.Base_Assembly.Game.Grid.GridTiles.New.Modes.Calculations;
using Grid.New;
using JobFind;
using System;
using System.Net.NetworkInformation;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public abstract partial class GridTilesModeNew : MonoBehaviour
{
    [SerializeField] protected Color hoverColor = new(1, 1, 1);
    float3 topPoint;
    float3 currentFloat;
    float3 origin;
    float3 directionNormalized;

    [SerializeField] protected float chunkRadius = 0.4f;
    float ChunkRadiusSqr => chunkRadius * chunkRadius;

    float3 offsetVal = new(0.5f, 0.3f, 0.5f);

    private void OnDrawGizmos()
    {
        Color c = Color.red;
        c.a = 0.5f;
        Gizmos.color = c;
        //Gizmos.DrawCube(new(0, low.distance, 0), new(1000, 0.1f, 1000));
        Gizmos.DrawLine(origin, topPoint);

        c = Color.blue;
        c.a = 0.5f;
        Gizmos.color = c;

        //Gizmos.DrawCube(new(0, low.distance, 0), new(1000, 0.1f, 1000));
        Gizmos.DrawLine(topPoint, currentFloat);

        //Gizmos.DrawWireSphere(offsetVal, chunkRadius);
    }

    public virtual void MouseTrack(float highHeight, float lowHeight, Ray ray)
    {
        int2 tileGridPosition = new();

        origin = ray.origin;

        directionNormalized = ray.direction.normalized;

        float mod = (origin.y - lowHeight) / directionNormalized.y;
        topPoint = origin - directionNormalized * mod;
        currentFloat = topPoint;

        tileGridPosition.x = Mathf.FloorToInt(currentFloat.x);
        tileGridPosition.y = Mathf.FloorToInt(currentFloat.z);

        int2 step = new(
            directionNormalized.x < 0 ? -1 : 1,
            directionNormalized.z < 0 ? -1 : 1);
        float2 modDir = new(
            directionNormalized.x < 0 ? 0 : 1,
            directionNormalized.z < 0 ? 0 : 1);

        LevelGridTile tile;
        int tileLocalIndex;

        int2 prevTileGridPosition;
        do
        {
            tile = controller.world.GetActiveTile(tileGridPosition.x, tileGridPosition.y, out tileLocalIndex);

            if (CheckTopObstruction(tileGridPosition, tileLocalIndex, tile))
                return;

            if (CheckMidObstruction(tileGridPosition, tileLocalIndex, tile))
                return;

            prevTileGridPosition = tileGridPosition;
            tileGridPosition = MovePosition(tileGridPosition, modDir, ref currentFloat, directionNormalized, step);
        } while (currentFloat.y > highHeight);

        // mark road
        // NewMethod(tile, index, prevPos);
        FallbackColor(tile, tileLocalIndex, prevTileGridPosition);
    }
    int2 MovePosition(int2 currentTilePos, float2 modDir, ref float3 currentFloat, float3 dir, int2 moveVector)
    {
        // distance to the next whole number
        float2 diff = new(
            currentTilePos.x + modDir.x - currentFloat.x,
            currentTilePos.y + modDir.y - currentFloat.z);

        // minimum magnitude needed to reach next tile
        float2 min = new(
           diff.x / dir.x,
           diff.y / dir.z);

        if (min.x < min.y)
        {
            currentFloat.x = currentTilePos.x + modDir.x;
            currentFloat.y += min.x * dir.y;
            currentFloat.z += min.x * dir.z;

            currentTilePos.x += moveVector.x;
        }
        else
        {
            currentFloat.x += min.y * dir.x;
            currentFloat.y += min.y * dir.y;
            currentFloat.z = currentTilePos.y + modDir.y;

            currentTilePos.y += moveVector.y;
        }
        return currentTilePos;
    }

    protected virtual void FallbackColor(LevelGridTile tile, int index, int2 prevPos)
    {
        controller.SetGridHoverColor(prevPos, hoverColor, (TileType)tile.Type, index, -0.001f);
    }

    protected virtual bool CheckTopObstruction(int2 pos, int index, LevelGridTile tile)
    {
        TileType tileType = (TileType)tile.Type;
        if (tileType < TileType.Road)
        {
            controller.SetGridHoverColor(pos, hoverColor, tileType, index, 0.0001f);
            return true;
        }
        else if (tileType >= TileType.Building)
        {
            controller.SetBuildingHighligh(pos, true, tile.Amount, hoverColor);//, tileType, tile.Amount, 0.0001f);
            return true;
        }
        return false;
    }

    protected virtual bool CheckMidObstruction(int2 pos, int index, LevelGridTile tile)
    {
        TileType tType = (TileType)tile.Type;
        if (tType == TileType.Road || tType == TileType.Empty)
        {
            if(ChunkDetector.ChunkIntersect(origin, directionNormalized, new float3(pos.x, 0, pos.y) + offsetVal, ChunkRadiusSqr))
            {
                if (CheckChunk(pos, tile))
                    return true;
            }
        }
        return false;
    }



    protected bool CheckChunk(int2 pos, LevelGridTile tile, bool hover = true)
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

            if (JobOfferManager.instance.GetChunkAtPosition(globalPos, out float index, out Entity entity))
            {
                controller.SetChunkHighlight((int)index, hover, pos);
                if (!hover)
                    InfoWindowAdapter.Window.Open(entity, InfoMode.Chunk);
                return true;
            }
        }

        return false;
    }
}
