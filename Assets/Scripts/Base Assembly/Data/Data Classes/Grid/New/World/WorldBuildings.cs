using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New;
using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New.Paths;
using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New.World.Buildings;
using Assets.Scripts.Base_Assembly.Game.Grid.GridTiles.New.Modes;
using Assets.Scripts.Systems.Buildings;
using JobFind;
using Mono.Cecil;
using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace Buildings
{

    public struct InitialRenderData
    {
        public BuildingGroupData[] buildingGroups;
        public NativeArray<BuildingRenderData> buildings;
    }

    [Serializable]
    public class WorldBuildings : MonoBehaviour
    {
        /// <summary>
        /// Used for bridging selection (tiles point to this array), rendering, and storing position.
        /// </summary>
        [NonSerialized] public NativeArray<BuildingRenderData> buildings;
        [NonSerialized] public NativeArray<Entity> buildingEntities;

        [SerializeField] JobOfferManager jobOfferManager;
        [SerializeField] BuildingData buildingPrefabs;
        int lastIndex = 0;
        int firstRemovedSpace = int.MaxValue;

        [NonSerialized] public BuildingRenderManager buildingRenderer;
        LevelRenderer levelRenderer;


        public void LoadState(
            List<BuildingSaveData> buildingsToLoad, 
            WorldComponent worldComponent, 
            NativeArray<LevelComponent> levelArray, 
            NativeArray<OverlayComponent> overlays,
            LevelRenderer levelRenderer)
        {
            this.worldComponent = worldComponent;
            this.levelArray = levelArray;
            this.overlays = overlays;
            this.levelRenderer = levelRenderer;

            int size = math.max(50, buildingsToLoad.Count * 2);
            buildings = new NativeArray<BuildingRenderData>(size, Allocator.Persistent);
            buildingEntities = new NativeArray<Entity>(size, Allocator.Persistent);

            for (int i = 0; i < buildings.Length; i++)
            {
                if(i >= buildingsToLoad.Count)
                {
                    if (firstRemovedSpace == int.MaxValue)
                        firstRemovedSpace = lastIndex;
                    buildings[lastIndex] = BuildingRenderData.Null;
                    lastIndex++;
                }
                else
                {
                    int index = AddBuildingToArray(buildingsToLoad[i].data);
                    CreateEntity(index, buildingsToLoad[i].inventory, buildingsToLoad[i].entryPoints, buildingsToLoad[i].constructing);
                }

            }
        }

        WorldComponent worldComponent;
        NativeArray<LevelComponent> levelArray;
        NativeArray<OverlayComponent> overlays;
        

        public InitialRenderData GetInitialRenderData()
        {
            List<BuildingWrapper> wrappers = buildingPrefabs.FlatWrappers;
            BuildingGroupData[] buildingGroups = new BuildingGroupData[wrappers.Count];

            for (int i = 0; i < buildingGroups.Length; i++)
            {
                buildingGroups[i].mesh = wrappers[i].blueprint.mesh;
                buildingGroups[i].count = 0;
                buildingGroups[i].material = wrappers[i].blueprint.material;
            }

            for (int i = 0; i < lastIndex; i++)
            {
                if (!buildings[i].IsValid)
                    continue;

                buildingGroups[buildings[i].meshIndex].count++;
            }

            return new InitialRenderData()
            {
                buildingGroups = buildingGroups,
                buildings = buildings
            };
        }

        #region Array management
        /// <summary>
        /// Doesn't do any registers, only adds the data to the right index in the <see cref="buildings"/>.
        /// Nothing else is afffected.
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        int AddBuildingToArray(BuildingRenderData data)
        {
            int index;
            if(firstRemovedSpace <= lastIndex)
            {
                index = firstRemovedSpace;

                buildings[index] = data;
                FindNextRemoved(index);
            }
            else
            {
                index = lastIndex;
                if(lastIndex == buildings.Length)
                {
                    NativeArray<BuildingRenderData> posTemp = new NativeArray<BuildingRenderData>(buildings.Length * 2, Allocator.Persistent);
                    posTemp.CopyFrom(buildings);
                    buildings.Dispose();
                    buildings = posTemp;

                    NativeArray<Entity> entitiesTemp = new NativeArray<Entity>(buildingEntities.Length * 2, Allocator.Persistent);

                    entitiesTemp.CopyFrom(buildingEntities);
                    buildingEntities.Dispose();
                    buildingEntities = entitiesTemp;
                }

                buildings[index] = data;
                lastIndex++;
            }

            return index;
        }

        void CreateEntity(int index, ICollection<ConstructionInventory> resource, IEnumerable<int> entrypoints, bool constructing = true)
        {
            var manager = World.DefaultGameObjectInjectionWorld.EntityManager;

            var ent = manager.CreateEntity();
            buildingEntities[index] = ent;

            BuildingState state;

            if (constructing)
            {
                state = BuildingState.Constructing;
                int sum = 0;
                bool needsResources = false;
                foreach (var item in resource)
                {
                    if (item.stored != item.cost)
                    {
                        needsResources = true;
                    }
                    sum += item.cost;
                }
                if (needsResources)
                {
                    state |= BuildingState.WaitingForResources;
                    var inventory = manager.AddBuffer<ConstructionInventory>(ent);
                    foreach (var res in resource)
                    {
                        inventory.Add(res);
                    }
                    //manager.AddSupply(ent);
                }
                else
                {
                    jobOfferManager.AddConstructionJob(ent);
                }

                manager.AddComponentData<ConstructionProgressComponent>(ent, new()
                {
                    currentProgress = 0,
                    maxProgress = sum
                });

            }
            else
            {
                state = BuildingState.None;
                var storage = manager.AddBuffer<StorageComponent>(ent);
                foreach (var res in resource)
                {
                    storage.Add(new() 
                    { 
                        resType = res.type, 
                        amountReal = res.stored, 
                        amountAvailable = res.cost
                    });
                }
            }



            manager.AddComponentData<BuildingComponent>(ent, new()
            {
                listIndex = index,
                state = state
            });

            var buffer = manager.AddBuffer<EntryPoints>(ent);

            foreach (var item in entrypoints)
            {
                buffer.Add(new() { position = item});
            }
        }

        /// <summary>
        /// Removes the data from render array, and updates renderIndexes.
        /// </summary>
        /// <param name="index"></param>
        void RemoveBuildingFromArray(int index)
        {
            if (index < firstRemovedSpace)
                firstRemovedSpace = index;
            int count = buildingRenderer.RemoveBuilding(buildings[index].renderIndex);

            int startIndex = buildings[index].renderIndex;
            int max = startIndex + count;

            var span = buildings.AsSpan();
            for (int i = 0; i < buildings.Length; i++)
            {
                if (span[i].renderIndex >= startIndex && span[i].renderIndex < max)
                    span[i].renderIndex--;
            }
            buildings[index] = BuildingRenderData.Null;

            // destroy Entity
            var manager = World.DefaultGameObjectInjectionWorld.EntityManager;
            if (manager.HasComponent<ConstructionProgressComponent>(buildingEntities[index]))
            {
                jobOfferManager.CancelConstructionJob(buildingEntities[index]);
            }
            manager.DestroyEntity(buildingEntities[index]);
            buildingEntities[index] = Entity.Null;
        }
        #endregion

        public void RemoveBuilding(int index)
        {
            // GET FROM COMPONENT
            BuildingRenderData building = buildings[index];
            RemoveBuildingFromArray(index);
            BuildingWrapper wrapper = buildingPrefabs.GetBuilding(building.meshIndex);
            BuildingChanges.UnMarkTiles(
                wrapper.blueprint, 
                building, 
                ref worldComponent, 
                in levelArray,
                ref overlays);
            
            levelRenderer.UpdateOverlayTexture();
        }

        void FindNextRemoved(int startIndex)
        {
            for (int i = startIndex; i < lastIndex; i++)
            {
                if (!buildings[i].IsValid)
                {
                    firstRemovedSpace = i;
                    return;
                }
            }
            firstRemovedSpace = int.MaxValue;
        }

        public void PlaceBuilding(BuildingWrapper blueprint, BuildingRenderData buildingData)
        {
            int arrayIndex = AddBuildingToArray(buildingData);
            

            NativeList<int> points = new NativeList<int>(10, Allocator.Temp);
            BuildingChanges.MarkTiles(
                blueprint.blueprint, 
                buildingData, 
                arrayIndex, 
                ref worldComponent,
                in levelArray,
                ref overlays,
                ref points);

            List<int> pts = new();
            foreach (var item in points)
            {
                pts.Add(item);
            }

            // TODO
            // change to false in real, true is only for testing new constructions
            CreateEntity(arrayIndex, blueprint.FillCost(true), pts);
            points.Dispose();



            levelRenderer.UpdateOverlayTexture();
        }

        public void UpdateRenderIndexes(int startIndex, short increase)
        {
            for (int i = 0; i < lastIndex; i++)
            {
                if (buildings[i].renderIndex >= startIndex)
                {
                    var b = buildings[i];
                    b.renderIndex += increase;
                    buildings[i] = b;
                }
            }
        }

        private void OnDestroy()
        {
            buildingRenderer.Dispose();
            
            if(buildings.IsCreated) 
                buildings.Dispose();

            if (buildingEntities.IsCreated)
                buildingEntities.Dispose();
        }
    }
}
