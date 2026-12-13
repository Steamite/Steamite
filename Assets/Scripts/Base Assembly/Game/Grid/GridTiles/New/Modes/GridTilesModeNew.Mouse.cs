using Assets.Scripts.Base_Assembly.Game.Grid.GridTiles.New.Modes.Calculations;
using Grid.New;
using JobFind;
using System;
using System.Net.NetworkInformation;
using System.Text.RegularExpressions;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using static UnityEditor.PlayerSettings;
using static UnityEditor.Progress;

public abstract partial class GridTilesModeNew : MonoBehaviour
{
    [SerializeField] protected Color hoverColor = new(1, 1, 1);
    float3 topPoint;
    float3 origin;
    float3 directionNormalized;

    float3 spinePosition;

    float2 h_normalized;
    float3 h_moved;

    [SerializeField] protected float chunkRadius = 0.4f;
    float ChunkRadiusSqr => chunkRadius * chunkRadius;

    float3 chunkOffset = new(0.5f, 0.3f, 0.5f);
    
    [SerializeField] float humanHeight = 0.5f;
    [SerializeField] protected float humanRadius = 0.4f;
    float FullHeight => humanHeight + humanRadius * 2;

    float HumanRadiusSqr => humanRadius * humanRadius;
    float3 humanPos;


    private void OnDrawGizmos()
    {
        Color c = Color.red;
        c.a = 0.5f;
        Gizmos.color = c;
        //Gizmos.DrawCube(new(0, low.distance, 0), new(1000, 0.1f, 1000));
        Gizmos.DrawLine(origin, topPoint);
        
        Gizmos.color = Color.azure;
        Gizmos.DrawRay(topPoint, directionNormalized * 2);

        c = Color.blue;
        c.a = 0.5f;
        Gizmos.color = c;

        //Gizmos.DrawCube(new(0, low.distance, 0), new(1000, 0.1f, 1000));
        /*Gizmos.DrawLine(topPoint, currentFloat);
        Gizmos.DrawLine(currentFloat, humanPos);
        
*/

        float3 top = humanPos + new float3(0, humanHeight, 0);

        Gizmos.DrawLine(humanPos, top);
        Gizmos.DrawLine(humanPos + new float3(0, 0, humanRadius), humanPos - new float3(0, 0, humanRadius));
        Gizmos.DrawLine(humanPos + new float3(humanRadius, 0, 0), humanPos - new float3(humanRadius, 0, 0));

        Gizmos.color = Color.red;
        Gizmos.DrawLine(top + new float3(0, 0, humanRadius), top - new float3(0, 0, humanRadius));
        Gizmos.DrawLine(top + new float3(humanRadius, 0, 0), top - new float3(humanRadius, 0, 0));



        Gizmos.color = Color.orange;
        Gizmos.DrawLine(origin, origin + h_moved);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(spinePosition, 0.08f);

        // Draw the calculated closest point on the ray (Cyan)
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(origin + h_moved, 0.08f);

        // Draw the connecting line between them (Green = hit, Magenta = miss)
        Gizmos.color = math.distancesq(origin + h_moved, spinePosition) <= humanRadius * humanRadius
            ? Color.green
            : Color.magenta;
        Gizmos.DrawLine(origin + h_moved, spinePosition);
    }

    public virtual void MouseTrack(float highHeight, Ray ray)
    {
        int2 tileGridPosition = new();

        origin = ray.origin;

        directionNormalized = ray.direction.normalized;

        float mod = (origin.y - highHeight) / directionNormalized.y;
        topPoint = origin - directionNormalized * mod;
        float3 currentFloat = topPoint;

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

        NativeList<int3> visitedChunks = new(18, Allocator.Temp);


        bool found = false;
        int2 prevTileGridPosition;
        do
        {
            tile = controller.world.GetActiveTile(tileGridPosition.x, tileGridPosition.y, out tileLocalIndex);

            prevTileGridPosition = tileGridPosition;
            tileGridPosition = MovePosition(
                tileGridPosition, 
                modDir, 
                currentFloat, 
                directionNormalized, 
                step, 
                out float3 nextPos);


            // Chained if(s) based on the nextPos.y
            if (CheckObstructions(
                prevTileGridPosition, 
                tileLocalIndex, 
                tile, 
                nextPos, 
                ref visitedChunks))
            {
                found = true;
                break;
            }
            currentFloat = nextPos;

        } while (currentFloat.y > 0);
        
        visitedChunks.Dispose();

        if(!found)
            FallbackColor(tile, tileLocalIndex, prevTileGridPosition);
    }

    protected abstract bool CheckObstructions(
        int2 tileGridPosition,
        int tileLocalIndex,
        LevelGridTile tile,
        float3 nextPos,
        ref NativeList<int3> visitedChunks);
    
    int2 MovePosition(int2 currentTilePos, float2 modDir, float3 currentFloat, float3 dir, int2 moveVector, out float3 nextPos)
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
        nextPos = currentFloat;
        return currentTilePos;
    }



    protected virtual void FallbackColor(LevelGridTile tile, int index, int2 prevPos)
    {
        controller.SetGridHoverColor(prevPos, hoverColor, (TileType)tile.Type, index, -0.001f);
    }

    
    
    protected bool TestRock(TileType type) => type < (TileType)2;

    protected bool TestBuilding(float yPos, TileType type) => 
        yPos <= 1 && 
        type >= TileType.Building;

    protected bool TestHuman(float yPos, TileType type, int2 tileGridPosition, ref NativeList<int3> visitedChunks, out float humanId, out Entity human)
    {
        humanId = -1;
        human = Entity.Null;

        if (yPos > FullHeight || !(type == TileType.Road || type == TileType.Empty || type >= TileType.PassableBuilding))
            return false;

        var surroundingHumans = JobOfferManager.instance.GetHumansAround(tileGridPosition, SceneRefs.World.CurrentLevelIndex, ref visitedChunks);
        if (surroundingHumans.Count > 0)
        {
            h_normalized = new Vector2(directionNormalized.x, directionNormalized.z).normalized;

            bool foundHuman = false;
            float minMagnitude = float.MaxValue;
            float min_h_magnitude = 0;

            int minId = int.MaxValue;

            foreach (var item in surroundingHumans)
            {
                float3 pos = new(item.realPos.x, humanRadius, item.realPos.z);
                if (CollisionDetector.Capsule(
                    origin,
                    directionNormalized,
                    pos,
                    humanHeight,
                    humanRadius,
                    HumanRadiusSqr,

                    out float magnitude,
                    out float yDist))
                {
                    if (magnitude <= minMagnitude)
                    {
                        if (Mathf.Approximately(magnitude, minMagnitude))
                        {
                            if (item.humanEntity.Index >= minId)
                                continue;
                        }

                        minId = item.humanEntity.Index;
                        human = item.humanEntity;

                        humanPos = pos;
                        minMagnitude = magnitude;
                        
                        spinePosition = humanPos + new float3(0, yDist, 0);

                        foundHuman = true;
                    }
                }
            }

            surroundingHumans.Dispose();

            if (foundHuman)
            {
                h_moved = new(h_normalized.x * min_h_magnitude, 0, h_normalized.y * min_h_magnitude);

                humanId = World.DefaultGameObjectInjectionWorld.EntityManager.GetComponentData<EntitySelectionId>(human).Value;
                return true;
            }
        }
        else
            surroundingHumans.Dispose();

        return false;
    }

    protected bool TestChunk(float yPos, TileType type, int2 tileGridPosition, out float id, out Entity entity)
    {
        id = -1;
        entity = Entity.Null;
        if (yPos > chunkRadius || !(type == TileType.Road || type == TileType.Empty))
            return false;

        float3 tileCenter = new float3(tileGridPosition.x, 0, tileGridPosition.y) + chunkOffset;
        if (!CollisionDetector.ChunkIntersect(origin, directionNormalized, tileCenter, ChunkRadiusSqr))
            return false;
        
        int globalPos = Recalculation.GlobalIndexFromGlobalPos(
            new(tileGridPosition.x,
                controller.world.CurrentLevelIndex,
                tileGridPosition.y),
            controller.world.GridSizeScaled,
            controller.world.LargestLevelDimensionScaled);

        return JobOfferManager.instance.GetChunkAtPosition(globalPos, out id, out entity);
    }
}
