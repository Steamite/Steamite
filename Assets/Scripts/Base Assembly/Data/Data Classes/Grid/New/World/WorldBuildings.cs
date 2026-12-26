using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New;
using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New.World.Buildings;
using Assets.Scripts.Base_Assembly.Game.Grid.GridTiles.New.Modes;
using Assets.Scripts.Systems.Buildings;
using JobFind;
using System;
using System.Collections.Generic;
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
                if (i >= buildingsToLoad.Count)
                {
                    if (firstRemovedSpace == int.MaxValue)
                        firstRemovedSpace = lastIndex;
                    buildings[lastIndex] = BuildingRenderData.Null;
                    lastIndex++;
                }
                else
                {
                    var b = buildingsToLoad[i];
                    uint location = b.data.encodedLocalPosition;

                    byte d = 127;
                    if (b.constructing)
                        d = BuildingRecalculation.CalculateContructionProgress(0, 1);

                    location = BuildingRecalculation.AddConstructionProgress(location, d);
                    b.data.encodedLocalPosition = location;


                    int index = AddBuildingToArray(b.data);
                    CreateEntity(index, b.inventory, b.entryPoints, buildingPrefabs.GetWrapper(b.data.meshIndex), b.constructing);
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
            if (firstRemovedSpace <= lastIndex)
            {
                index = firstRemovedSpace;

                buildings[index] = data;
                FindNextRemoved(index);
            }
            else
            {
                index = lastIndex;
                if (lastIndex == buildings.Length)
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

        void CreateEntity(int index, ICollection<InputResources> resource, IEnumerable<int> entrypoints, BuildingWrapper wrapper, bool constructing = true)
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

                var inventory = manager.AddBuffer<InputResources>(ent);

                foreach (var item in resource)
                {
                    inventory.Add(item);
                    if (item.stored != item.cost)
                    {
                        needsResources = true;
                    }
                    sum += item.cost;
                }

                
                if (needsResources)
                {
                    state |= BuildingState.WaitingForResources;
                    jobOfferManager.AddSupplyJob(ent);
                }
                else
                {
                    jobOfferManager.AddConstructionJob(ent);
                }

                manager.AddComponent<Construction>(ent);
                manager.AddComponentData<ProgressComponent>(ent, new()
                {
                    currentProgress = 0,
                    targetProgress = sum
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
                        resourceType = res.resourceType,
                        amountReal = res.stored,
                        amountAvailable = res.cost
                    });

                    jobOfferManager.AddStorage(res.resourceType, ent);
                }



                if ((wrapper.components & BuildingComponenents.Fulltime) == BuildingComponenents.Fulltime)
                {
                    var recipeData = SceneRefs.RecipeData;
                    var recipes = recipeData.GetWrapper(wrapper.recipe);

                    manager.AddComponentData<ProgressComponent>(ent, new() {targetProgress = recipes.timeInTicks });
                    
                    var inputBuffer = manager.AddBuffer<InputResources>(ent);
                    var cost = recipes.resourceCost.ConvertToInputComponent();
                    foreach (var item in cost)
                    {
                        inputBuffer.Add(item);
                    }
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
                buffer.Add(new() { position = item });
            }

            if ((wrapper.components & BuildingComponenents.Assign) == BuildingComponenents.Assign)
                manager.AddComponentData<AssignLimit>(ent, new() { limit = wrapper.assignLimit });

            if ((wrapper.components & BuildingComponenents.Home) == BuildingComponenents.Home)
                manager.AddComponentData<HomeComponent>(ent, new() { });

            if ((wrapper.components & BuildingComponenents.Fulltime) == BuildingComponenents.Fulltime)
                manager.AddComponentData<ProductionBuilding>(ent, new() { keepResources = true });
        }

        /// <summary>
        /// Removes the data from render array, and updates renderIndexes.
        /// </summary>
        /// <param name="index"></param>
        void RemoveBuildingFromArray(int index)
        {
            if (index < firstRemovedSpace)
                firstRemovedSpace = index;
            int count = buildingRenderer.RemoveBuilding(buildings[index].renderIndex, out int batchIndex);
            batchIndex = batchIndex - 1;

            int startIndex = buildings[index].renderIndex;
            int max = startIndex + count;

            var span = buildings.AsSpan();
            for (int i = 0; i < buildings.Length; i++)
            {
                if (span[i].renderIndex >= startIndex && span[i].renderIndex < max)
                {
                    if (span[i].meshIndex == batchIndex)
                        span[i].indexInBatch--;
                    span[i].renderIndex--;
                }
            }
            buildings[index] = BuildingRenderData.Null;

            // destroy Entity
            var buildEntity = buildingEntities[index];
            jobOfferManager.RemoveBuilding(buildEntity);

            //manager.DestroyEntity(buildingEntities[index]);
            buildingEntities[index] = Entity.Null;
        }
        #endregion

        public void RemoveBuilding(int index)
        {
            // GET FROM COMPONENT
            BuildingRenderData building = buildings[index];
            RemoveBuildingFromArray(index);
            BuildingWrapper wrapper = buildingPrefabs.GetWrapper(building.meshIndex);
            BuildingChanges.UnMarkTiles(
                wrapper.blueprint,
                building.encodedLocalPosition,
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


            NativeList<int> entryPoints = new NativeList<int>(10, Allocator.Temp);
            BuildingChanges.MarkTiles(
                blueprint.blueprint,
                buildingData.encodedLocalPosition,
                arrayIndex,
                ref worldComponent,
                in levelArray,
                ref overlays,
                ref entryPoints);

            List<int> pts = new();
            foreach (var item in entryPoints)
            {
                pts.Add(item);
            }

            CreateEntity(arrayIndex, blueprint.cost.ConvertToInputComponent(), pts, blueprint);
            entryPoints.Dispose();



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

            if (buildings.IsCreated)
                buildings.Dispose();

            if (buildingEntities.IsCreated)
                buildingEntities.Dispose();
        }

        public int2 GetBatchIndex(int listIndex)
            => new(buildings[listIndex].meshIndex + 1, buildings[listIndex].indexInBatch);

    }
}
