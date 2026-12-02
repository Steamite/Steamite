using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New.Humans;
using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New.Paths;
using Assets.Scripts.Systems.Buildings;
using Assets.Scripts.Systems.Human.JobFind;
using Grid.New;
using Humans;
using JobFind;
using Pathing;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.LightTransport;

namespace Assets.Scripts.Systems.Human.Jobs
{
    [UpdateInGroup(typeof(HumanUpdateGroup)), UpdateAfter(typeof(MovementSystem))]
    public partial struct JobSystem : ISystem
    {
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<HumanJobData>();
            state.RequireForUpdate<WorldComponent>();

            state.RequireForUpdate<JobCancelComponent>();
        }

        public void OnUpdate(ref SystemState state)
        {
            if (GameTime.DeltaTime == 0)
                return;

            var worldComponent = SystemAPI.GetSingleton<WorldComponent>();
            var levels = SystemAPI.GetSingletonBuffer<LevelComponent>();
            var overlayBuffers = SystemAPI.GetSingletonBuffer<OverlayComponent>();

            var jobOffers = SystemAPI.GetSingletonRW<JobOffersComponent>();
            var change = SystemAPI.GetSingletonRW<OverlayChangeComponent>();

            var jobCancel = SystemAPI.GetSingleton<JobCancelComponent>();


            var constructionLookup = SystemAPI.GetComponentLookup<ConstructionProgressComponent>();
            var buildingLookup = SystemAPI.GetComponentLookup<BuildingComponent>();

            var entryPointLookup = SystemAPI.GetBufferLookup<EntryPoints>();
            var storageLookup = SystemAPI.GetBufferLookup<StorageComponent>();
            var supplyLookup = SystemAPI.GetBufferLookup<ConstructionInventory>();

            var ecbSingleton = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>();
            var ecb = ecbSingleton.CreateCommandBuffer(state.WorldUnmanaged);


            foreach ((var jobData, var pathing, var inventory, var time, var nodes) in SystemAPI.Query<
                RefRW<HumanJobData>,
                RefRW<PathfindComponent>,
                RefRW<HumanInventory>,
                RefRW<RemainingTime>, 
                DynamicBuffer<PositionNode>>())
            {
                if (jobData.ValueRO.jobType == JobType.Free)
                    continue;
                if (pathing.ValueRO.currentWaypoint != -1)
                    continue;

                if (jobData.ValueRO.jobType == JobType.Dig)
                {
                    DoDig(ref worldComponent, levels, overlayBuffers, ref change.ValueRW, jobCancel, ref jobData.ValueRW, ref time.ValueRW);
                }
                else if (jobData.ValueRO.jobType == JobType.Construct)
                {
                    Constructing(ref jobCancel, ref constructionLookup, ref buildingLookup, ref ecb, jobData.ValueRO, time);
                }
                else if (jobData.ValueRO.jobType == JobType.Pickup)
                {
                    Pickup(storageLookup, ref inventory.ValueRW, jobData.ValueRO.buildingInterest, time);
                    

                    var epBuffer = entryPointLookup[jobData.ValueRO.destinationInterest];
                    NativeArray<int> entryPoints = new(epBuffer.Length, Allocator.TempJob);
                    for (int i = 0; i < epBuffer.Length; i++)
                    {
                        entryPoints[i] = epBuffer[i].position;
                    }

                    int found = Pathing.Pathfind.FindPath(ref pathing.ValueRW, nodes, entryPoints, worldComponent);
                    if(found == -1)
                    {
                        entryPoints.Dispose();
                        Debug.LogError("Problem!");
                        Debug.LogError("Problem!");
                        Debug.LogError("Problem!");
                        Debug.LogError("Problem!");
                        Debug.LogError("Problem!");
                        Debug.LogError("Problem!");
                        return;
                    }


                    jobData.ValueRW.targetPosition = Recalculation.LocalIndexFromGlobalIndex(
                        entryPoints[found], 
                        levels.AsNativeArray(), 
                        worldComponent.largestGridSize, 
                        out jobData.ValueRW.targetLevel);
                    jobData.ValueRW.jobType = JobType.Supply;
                    entryPoints.Dispose();
                }
                else if(jobData.ValueRO.jobType == JobType.Supply)
                {
                    var ent = jobData.ValueRO.destinationInterest;
                    if (Store(supplyLookup, ref inventory.ValueRW, ent, time))
                    {
                        ecb.RemoveComponent<ConstructionInventory>(ent);
                        ecb.AddComponent<ConstructionProgressComponent>(ent);
                        buildingLookup.GetRefRW(ent).ValueRW.state = BuildingState.Constructing;
                        jobCancel.supplyCancel.Add(ent);
                        jobOffers.ValueRO.constructionJobs.Add(ent);
                    }

                    jobData.ValueRW.Clear();
                }
            }
        }
    }
}
