using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New.Paths;
using Assets.Scripts.Systems.Buildings;
using Assets.Scripts.Systems.Human.JobFind;
using Grid.New;
using Humans;
using JobFind;
using Pathing;
using Rendering;
using System;
using System.Collections.Generic;
using System.Text;
using Unity.Entities;

namespace Assets.Scripts.Systems.Human.Jobs
{
    [UpdateInGroup(typeof(HumanUpdateGroup)), UpdateAfter(typeof(DigSystem))]
    public partial struct ConstructSystem : ISystem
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

            var jobCancel = SystemAPI.GetSingleton<JobCancelComponent>();

            var constructionLookup = SystemAPI.GetComponentLookup<ConstructionProgressComponent>();
            var buildingLookup = SystemAPI.GetComponentLookup<BuildingComponent>();
            
            var ecbSingleton = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>();            
            var ecb = ecbSingleton.CreateCommandBuffer(state.WorldUnmanaged);

            foreach ((var jobData, var pathing, var time) in SystemAPI.Query<
                RefRW<HumanJobData>, 
                RefRO<PathfindComponent>,
                RefRW<RemainingTime>>())
            {
                if (jobData.ValueRO.jobType == JobType.Free)
                    continue;
                if (pathing.ValueRO.currentWaypoint != -1)
                    continue;

                if (jobData.ValueRO.jobType == JobType.Construct)
                {
                    var constructionEntity = jobData.ValueRO.buildingInterest;
                    var construction = constructionLookup.GetRefRW(constructionEntity);
                    construction.ValueRW.currentProgress += time.ValueRO.remainingTime;
                    

                    if(construction.ValueRO.currentProgress >= construction.ValueRO.maxProgress)
                    {
                        time.ValueRW.remainingTime = construction.ValueRO.currentProgress - construction.ValueRO.maxProgress;
                                                
                        ecb.RemoveComponent<ConstructionProgressComponent>(constructionEntity);
                        ecb.AddBuffer<StorageComponent>(constructionEntity);
                        buildingLookup.GetRefRW(constructionEntity).ValueRW.state = BuildingState.None;

                        jobCancel.constructionsToCancel.Add(jobData.ValueRO.buildingInterest);
                    }
                    else
                    {
                        time.ValueRW.remainingTime = 0;
                    }
                }
            }
        }
    }
}
