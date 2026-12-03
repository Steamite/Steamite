using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New.Paths;
using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New.World.Buildings;
using Grid.New;
using System;
using System.Collections.Generic;
using System.Text;
using Unity.Collections;
using Unity.Mathematics;

public static class BuildingChanges
{
    readonly static int[] cosTable = { 1, 0, -1, 0 };
    readonly static int[] sinTable = { 0, 1, 0, -1 };

    public static void MarkTiles(
        BuildingGrid blueprint, 
        uint encodedLocalPosition,
        int arrayIndex,
        ref WorldComponent worldComponent,
        in NativeArray<LevelComponent> levelArray,
        ref NativeArray<OverlayComponent> overlays,
        ref NativeList<int> entryPoints,
        bool runtime = true)
    {
        int2 worldPos = Recalculation.WorldPosFromBuildingPos(
            encodedLocalPosition,
            out int levelIndex,
            out int rot) + levelArray[levelIndex].offsetsScaled;

        int2 size = blueprint.size;
        int2 worldTemp;
        int tileIndex = 0;

        LevelComponent level = levelArray[levelIndex];
        OverlayComponent overlay = overlays[levelIndex];

        for (int i = -1; i < size.y - 1; i++)
        {
            for (int j = 0; j < size.x; j++)
            {
                int2 rotPos = new(
                    j * cosTable[rot] - i * sinTable[rot],
                    j * sinTable[rot] + i * cosTable[rot]);

                worldTemp = worldPos + rotPos;
                int locaIndex = Recalculation.LocalIndexFromWorldPos(worldTemp, level.offsetsScaled, level.dimensionsScaled);

                LevelGridTile tile = default;
                switch (blueprint.itemArray[tileIndex])
                {
                    case GridItemType.Road:
                        tile = LevelGridTile.Building(arrayIndex);
                        break;
                    case GridItemType.PassableRoad:
                        tile = LevelGridTile.PassableRoad(arrayIndex);
                        break;
                    case GridItemType.Elevator:
                        tile = LevelGridTile.Elevator(arrayIndex);
                        break;
                    case GridItemType.Entrance:
                        tileIndex++;
                        int worldIndex = OverlayChanges.SetEntrance(worldTemp, true, ref level, ref overlay, worldComponent.LargestLevelDimensionScaled);
                        entryPoints.Add(worldIndex + (levelIndex * worldComponent.largestGridSize));
                        continue;
                }

                if(runtime)
                    WorldChanges.SetTileRuntime(
                        locaIndex,
                        levelIndex,
                        in tile,
                        ref worldComponent,
                        in levelArray);
                else
                    WorldChanges.SetTileCreate(
                        locaIndex,
                        levelIndex,
                        in tile,
                        ref worldComponent,
                        in levelArray);



                tileIndex++;
            }
        }
    }

    public static void UnMarkTiles(
        BuildingGrid blueprint, 
        in uint encodedLocalPosition, 
        ref WorldComponent worldComponent, 
        in NativeArray<LevelComponent> levelArray,
        ref NativeArray<OverlayComponent> overlays)
    {
        int2 worldPos = Recalculation.WorldPosFromBuildingPos(
            encodedLocalPosition, 
            out int levelIndex, 
            out int rot) + levelArray[levelIndex].offsetsScaled;
        
        int2 size = blueprint.size;
        int2 worldTemp;
        int tileIndex = 0;

        LevelComponent level = levelArray[levelIndex];
        OverlayComponent overlay = overlays[levelIndex];

        for (int i = -1; i < size.y - 1; i++)
        {
            for (int j = 0; j < size.x; j++)
            {
                int2 rotPos = new(
                    j * cosTable[rot] - i * sinTable[rot],
                    j * sinTable[rot] + i * cosTable[rot]);

                worldTemp = worldPos + rotPos;

                int local = Recalculation.LocalIndexFromWorldPos(worldTemp, level.offsetsScaled, level.dimensionsScaled);

                switch (blueprint.itemArray[tileIndex])
                {
                    case GridItemType.Road:
                    case GridItemType.PassableRoad:
                    case GridItemType.Elevator:
                        WorldChanges.SetTileRuntime(local, levelIndex, LevelGridTile.Road, ref worldComponent, in levelArray);
                        break;
                    case GridItemType.Entrance:
                        OverlayChanges.SetEntrance(worldTemp, false, ref level, ref overlay, worldComponent.LargestLevelDimensionScaled);
                        break;
                }
                tileIndex++;
            }
        }
    }

    public static bool TestPlacement(
        BuildingGrid blueprint,
        uint encodedLocalPosition,
        LevelComponent levelComponent)
    {
        int2 worldPos = Recalculation.WorldPosFromBuildingPos(
            encodedLocalPosition, 
            out int _, 
            out int rot) 
            + levelComponent.offsetsScaled;

        int2 size = blueprint.size;
        int2 worldTemp;
        int tileIndex = 0;

        int entryPointCount = 0;

        for (int i = -1; i < size.y-1; i++)
        {
            for (int j = 0; j < size.x; j++)
            {
                int2 rotPos = new(
                    j * cosTable[rot] - i * sinTable[rot],
                    j * sinTable[rot] + i * cosTable[rot]);

                worldTemp = worldPos + rotPos;
                int locaIndex = Recalculation.LocalIndexFromWorldPos(worldTemp, levelComponent.offsetsScaled, levelComponent.dimensionsScaled);

                LevelGridTile tile = levelComponent.renderGrid[locaIndex];
                switch (blueprint.itemArray[tileIndex])
                {
                    case GridItemType.Entrance:
                        if (tile.TType == TileType.Road || tile.TType == TileType.Empty)
                            entryPointCount++;
                        break;
                    default:
                        if (tile.TType != TileType.Road && tile.TType != TileType.Empty)
                            return false;
                        break;
                }
                tileIndex++;
            }
        }
        return entryPointCount > 0;
            
    }
}
