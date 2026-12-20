using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New;
using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New.World.Buildings;
using Assets.Scripts.Systems.Buildings;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

public partial class MapGenNew : MonoBehaviour
{
    BuildsAndChunksSaveNew CreateBuildings(int chunkSize, ref WorldComponent worldComponent, NativeArray<LevelComponent> levelArray, ref NativeArray<OverlayComponent> overlays)
    {
        List<BuildingWrapper> wrappers = buildingData.FlatWrappers;

        int _width = levelDimensions.sizes[0] * chunkSize;
        int centerPos = (_width / 2) - 1;

        int2 constructionPos = new(centerPos, centerPos);

        List<InputResources> empty = new();
        List<InputResources> storageInventory = wrappers[2].FillCost(true).ToList();
        for (int i = 0; i < storageInventory.Count; i++)
        {
            var inv = storageInventory[i];
            inv.stored *= 2;

            storageInventory[i] = inv;
        }


        List<BuildingSaveData> buildings = new List<BuildingSaveData>();
        buildings.Add(TestBuilding(constructionPos, 0, storageInventory, 2));
        constructionPos.y += 5;
        constructionPos.x -= 5;
        buildings.Add(TestBuilding(constructionPos, 0, empty, 3));

        constructionPos.x += 10;
        buildings.Add(TestConstruction(constructionPos, 0, 3, wrappers, true));

        constructionPos.y -= 20;
        buildings.Add(TestConstruction(constructionPos, 0, 3, wrappers, true, 2));
        

        constructionPos.x += 10;
        buildings.Add(TestConstruction(constructionPos, 0, 2, wrappers, false, 2));

        constructionPos.x += 10;
        buildings.Add(TestBuilding(constructionPos, 0, storageInventory, 2));


        _width = levelDimensions.sizes[1] * chunkSize;
        centerPos = (_width / 2) - 1;

        constructionPos.x = centerPos;
        constructionPos.y = centerPos;

        buildings.Add(TestBuilding(constructionPos, 1, storageInventory, 2));

        BuildsAndChunksSaveNew buildsAndChunksSaveNew = new()
        {
            buildings = buildings,
            chunks = new ChunkSave[0]
        };

        for (int i = 0; i < buildings.Count; i++)
        {
            var b = buildings[i];
            NativeList<int> points = new NativeList<int>(10, Allocator.TempJob);
            BuildingChanges.MarkTiles(
                wrappers[b.data.meshIndex].blueprint,
                b.data.encodedLocalPosition,
                i,
                ref worldComponent,
                in levelArray,
                ref overlays,
                ref points,
                false);

            b.entryPoints = new();
            foreach (var item in points)
            {
                b.entryPoints.Add(item);
            }

            buildings[i] = b;

            points.Dispose();
        }

        return buildsAndChunksSaveNew;
    }

    BuildingSaveData TestBuilding(int2 _centerPos, int level, List<InputResources> inventory, short meshIndex, bool isInConstruction = false, int rot = 0)
    {
        return new BuildingSaveData(
            new BuildingRenderData()
            {
                encodedLocalPosition = Recalculation.BuildingPosFromPos(_centerPos, level, rot),
                meshIndex = meshIndex,
            },
            inventory,
            isInConstruction);
    }

    BuildingSaveData TestConstruction(int2 position, int level, short meshIndex, List<BuildingWrapper> wrappers, bool fill, int rot = 0)
    {
        return new BuildingSaveData(
            new BuildingRenderData()
            {
                encodedLocalPosition = Recalculation.BuildingPosFromPos(position, level, rot),
                meshIndex = meshIndex,
            },
            // test without searching for resources
            wrappers[meshIndex].FillCost(fill).ToList(),
            true);
    }
}
