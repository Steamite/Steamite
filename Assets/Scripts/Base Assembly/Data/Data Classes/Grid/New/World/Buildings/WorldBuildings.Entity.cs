using System.Collections.Generic;
using Assets.Scripts.Systems.Buildings;
using JobFind;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
namespace Buildings
{
    public partial class WorldBuildings : MonoBehaviour
    {
        void CreateEntity(
            int index, 
            ICollection<DoubleBaseResource> resource, 
            IEnumerable<int> entrypoints, 
            BuildingWrapper wrapper,
            bool constructing = true)
        {
            EntityCommandBuffer ecb = new EntityCommandBuffer(Allocator.Temp);

            var entity = ecb.CreateEntity();

            AddSpecialComponents(ref resource, wrapper, ref ecb, entity, constructing);
            BuildingState state;
            if (constructing)
            {
                state = AddConstructionComponents(resource, ref ecb, entity);

                if ((wrapper.components & BuildingComponenents.Fulltime) == BuildingComponenents.Fulltime)
                {
                    var recipeData = SceneRefs.RecipeData;
                    var recipe = recipeData.GetWrapper(wrapper.recipe);

                    var inputBuffer = ecb.AddBuffer<TempProdInputBuffer>(entity);
                    var cost = recipe.resourceCost.ConvertToBasicComponent();
                    foreach (var item in cost)
                    {
                        inputBuffer.Add(new(item));
                    }
                    ecb.AddComponent<TempProdTime>(entity, new()
                    {
                        targetTime = recipe.timeToFinish
                    });
                }
            }
            else
            {
                state = AddNormalComponents(resource, wrapper, ref ecb, entity);
            }

            AddCommonComponents(index, entrypoints, ref ecb, entity, state);

            ecb.Playback(World.DefaultGameObjectInjectionWorld.EntityManager);
            buildingEntities[index] = entity;
        }

        private void AddSpecialComponents(ref ICollection<DoubleBaseResource> resources, BuildingWrapper wrapper, ref EntityCommandBuffer ecb, Entity ent, bool constructing)
        {
            if ((wrapper.components & BuildingComponenents.Assign) == BuildingComponenents.Assign)
            {
                ecb.AddComponent<AssignLimit>(ent, new() 
                { 
                    limit = wrapper.assignLimit 
                });

                if ((wrapper.components & BuildingComponenents.Home) == BuildingComponenents.Home)
                {
                    ecb.AddComponent<HomeComponent>(ent, new()
                    {
                        
                    });
                }
            }

            

            if ((wrapper.components & BuildingComponenents.Fulltime) == BuildingComponenents.Fulltime)
            {
                bool isResearch = (wrapper.components & BuildingComponenents.Research) == BuildingComponenents.Research;
                

                ecb.AddComponent<ProductionBuildingTag>(ent);

                if (!isResearch)
                {
                    var recipeData = SceneRefs.RecipeData;
                    var recipes = recipeData.GetWrapper(wrapper.recipe);
                    var yieldAm = recipes.resourceYield.ConvertToBasicComponent();
                    if(!constructing)
                        resources.Clear();

                    var prodBuffer = ecb.AddBuffer<ProductionYieldBuffer>(ent);
                    foreach (var item in yieldAm)
                    {
                        prodBuffer.Add(new(item));
                        if(!constructing)
                            resources.Add(new()
                            {
                                type = item.type 
                            });
                    }
                }
                else
                {
                    
                }
            }
        }

        private BuildingState AddNormalComponents(
            ICollection<DoubleBaseResource> resource, 
            BuildingWrapper wrapper, 
            ref EntityCommandBuffer ecb,
            Entity ent)
        {
            BuildingState state = BuildingState.None;
            var storage = ecb.AddBuffer<StorageBuffer>(ent);
            foreach (var item in resource)
            {
                storage.Add(new(item));

                jobOfferManager.AddStorage(item.Type, item.ammount, ent);
            }

            if ((wrapper.components & BuildingComponenents.Fulltime) == BuildingComponenents.Fulltime)
            {
                var recipeData = SceneRefs.RecipeData;
                var recipes = recipeData.GetWrapper(wrapper.recipe);

                ecb.AddComponent<FrameProgressComponent>(ent);
                ecb.AddComponent<ProgressComponent>(ent, new()
                {
                    targetProgress = recipes.timeToFinish
                });

                var inputBuffer = ecb.AddBuffer<InputResourceBuffer>(ent);
                var cost = recipes.resourceCost.ConvertToDoubleComponent();
                foreach (var item in cost)
                {
                    inputBuffer.Add(new(item));
                }
                
                state = BuildingState.WaitingForResources;
                JobOfferManager.instance.AddSupplyJob(ent);
            }

            return state;
        }

        private BuildingState AddConstructionComponents(ICollection<DoubleBaseResource> resource, ref EntityCommandBuffer ecb, Entity ent)
        {
            BuildingState state = BuildingState.Constructing;
            int sum = 0;
            bool needsResources = false;

            var inventory = ecb.AddBuffer<InputResourceBuffer>(ent);

            foreach (var item in resource)
            {
                InputResourceBuffer res = new(item);
                inventory.Add(res);
                if (res.stored != res.cost)
                {
                    needsResources = true;
                }
                sum += res.cost;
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

            ecb.AddComponent<ConstructionTag>(ent);
            ecb.AddComponent<ProgressComponent>(ent, new()
            {
                currentProgress = 0,
                targetProgress = sum
            });

            return state;
        }

        private void AddCommonComponents(int index, IEnumerable<int> entrypoints, ref  EntityCommandBuffer ecb, Entity ent, BuildingState state)
        {
            ecb.AddComponent<BuildingComponent>(ent, new()
            {
                listIndex = index,
                state = state
            });

            var entryPoints = ecb.AddBuffer<EntryPointBuffer>(ent);
            foreach (var item in entrypoints)
            {
                entryPoints.Add(new() { position = item });
            }
        }
    }
}