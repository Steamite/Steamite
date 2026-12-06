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
using static UnityEngine.EventSystems.EventTrigger;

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


            foreach ((var jobData, var pathing, var inventory, var time, var nodes, var humanEntity) in SystemAPI.Query<
                RefRW<HumanJobData>,
                RefRW<PathfindComponent>,
                RefRW<HumanInventory>,
                RefRW<RemainingTime>, 
                DynamicBuffer<PositionNode>>().WithEntityAccess())
            {
                var jobType = jobData.ValueRO.jobType;
                if (jobType == JobType.Free)
                    continue;
                if (pathing.ValueRO.currentWaypoint != -1)
                    continue;



                if (jobType == JobType.Dig)
                {
                    if(DoDig(ref worldComponent, levels, overlayBuffers, ref change.ValueRW, jobCancel, ref jobData.ValueRW, ref time.ValueRW))
                    {
                        /// cancel the position and get freed in the <see cref="JobCancelSystem.OnUpdate(ref SystemState)"/>
                        jobCancel.finishHuman.Add(FinishHuman.Finish(humanEntity));
                    }
                }
                else if (jobType == JobType.Construct)
                {
                    if (DoConstruct(ref jobCancel, ref constructionLookup, ref buildingLookup, ref ecb, jobData.ValueRO, time))
                    {
                        jobCancel.finishHuman.Add(FinishHuman.Finish(humanEntity));
                    }
                }
                else if (jobType.HasFlag(JobType.Pickup))
                {
                    if(Pickup(storageLookup, ref inventory.ValueRW, jobData.ValueRO.buildingInterest, time))
                    {
                        HandleAfterPickup(worldComponent, ref levels, ref jobCancel, ref entryPointLookup, jobData, pathing, nodes, humanEntity);
                    }
                }
                else if(jobType.HasFlag(JobType.Supply))
                {
                    var ent = jobData.ValueRO.buildingInterest;
                    if (jobType.HasFlag(JobType.Construct))
                    {
                        if (Supply(supplyLookup, ref inventory.ValueRW, ent, time, out bool finished))
                        {
                            if (finished)
                            {
                                //ecb.RemoveComponent<ConstructionInventory>(ent);
                                ecb.AddComponent<ConstructionProgressComponent>(ent);
                                buildingLookup.GetRefRW(ent).ValueRW.state = BuildingState.Constructing;

                                jobOffers.ValueRO.constructionJobs.Add(ent);
                            }
                            jobCancel.finishHuman.Add(FinishHuman.Finish(humanEntity));
                        }
                    }
                    else
                    {
                        if (Supply(storageLookup, ref inventory.ValueRW, ent, time, ref jobOffers.ValueRW.SourceEntities, out bool finished))
                        {
                            if (finished)
                            {
                                jobCancel.finishHuman.Add(FinishHuman.Finish(humanEntity));
                            }
                        }
                    }
                }
            }
        }
    }
}
