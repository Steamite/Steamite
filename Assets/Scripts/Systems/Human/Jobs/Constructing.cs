using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New.Paths;
using Assets.Scripts.Systems.Buildings;
using Assets.Scripts.Systems.Human.JobFind;
using Grid.New;
using Humans;
using JobFind;
using NUnit;
using Pathing;
using Rendering;
using System;
using System.Collections.Generic;
using System.Text;
using Unity.Entities;

namespace Assets.Scripts.Systems.Human.Jobs
{
    public partial struct JobSystem : ISystem
    {
        private static bool DoConstruct(
            ref JobCancelComponent jobCancel, 
            ref ComponentLookup<ConstructionProgressComponent> constructionLookup, 
            ref ComponentLookup<BuildingComponent> buildingLookup, 
            ref EntityCommandBuffer ecb, 

            HumanJobData jobData, 
            RefRW<RemainingTime> time)
        {
            var constructionEntity = jobData.buildingInterest;
            var construction = constructionLookup.GetRefRW(constructionEntity);
            construction.ValueRW.currentProgress += time.ValueRO.remainingTime;


            if (construction.ValueRO.currentProgress >= construction.ValueRO.maxProgress)
            {
                time.ValueRW.remainingTime = construction.ValueRO.currentProgress - construction.ValueRO.maxProgress;

                ecb.RemoveComponent<ConstructionInventory>(constructionEntity);
                ecb.RemoveComponent<ConstructionProgressComponent>(constructionEntity);
                ecb.AddBuffer<StorageComponent>(constructionEntity);
                buildingLookup.GetRefRW(constructionEntity).ValueRW.state = BuildingState.None;
                return true;
            }

            time.ValueRW.remainingTime = 0;
            return false;
        }
    }
}
