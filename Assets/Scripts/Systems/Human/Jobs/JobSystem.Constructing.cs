using Assets.Scripts.Systems.Buildings;
using Humans;
using JobFind;
using Unity.Burst;
using Unity.Entities;

namespace Assets.Scripts.Systems.Human.Jobs
{
    public partial struct JobSystem : ISystem
    {
        [BurstCompile]
        private bool Construct(
            ref EntityCommandBuffer ecb,

            HumanJobData jobData,
            RefRW<RemainingTime> time)
        {
            var constructionEntity = jobData.currentInterest;
            var construction = _constructionLookup.GetRefRW(constructionEntity);
            construction.ValueRW.currentProgress += time.ValueRO.remainingTime;
            construction.ValueRW.hasChanged = true;

            if (construction.ValueRO.currentProgress >= construction.ValueRO.maxProgress)
            {
                time.ValueRW.remainingTime = construction.ValueRO.currentProgress - construction.ValueRO.maxProgress;

                ecb.RemoveComponent<InputResources>(constructionEntity);
                ecb.RemoveComponent<ConstructionProgressComponent>(constructionEntity);
                ecb.AddBuffer<StorageComponent>(constructionEntity);
                _buildingLookup.GetRefRW(constructionEntity).ValueRW.state = BuildingState.None;
                return true;
            }

            time.ValueRW.remainingTime = 0;
            return false;
        }
    }
}
