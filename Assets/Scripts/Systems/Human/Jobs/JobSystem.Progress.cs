using Humans;
using Unity.Burst;
using Unity.Entities;

namespace Assets.Scripts.Systems.Human.Jobs
{
    public partial struct JobSystem : ISystem
    {
        [BurstCompile]
        private bool ConstructionProgress(HumanJobData jobData, RefRW<RemainingTime> time)
        {
            var constructionEntity = jobData.currentInterest;
            var construction = _progressLookup.GetRefRW(constructionEntity);
            construction.ValueRW.currentProgress += time.ValueRO.remainingTime;
            construction.ValueRW.hasChanged = true;

            if (construction.ValueRO.currentProgress >= construction.ValueRO.targetProgress)
            {
                time.ValueRW.remainingTime = construction.ValueRO.currentProgress - construction.ValueRO.targetProgress;
                return true;
            }

            time.ValueRW.remainingTime = 0;
            return false;
        }

        [BurstCompile]
        private void FulltimeProgress(HumanJobData jobData, RefRW<RemainingTime> time)
        {
            var target = jobData.currentInterest;
            var progress = _frameProgressLookup.GetRefRW(target);
            progress.ValueRW.change += time.ValueRO.remainingTime;
            time.ValueRW.remainingTime = 0;

            // if(building.ValueRO.state == Buildings.BuildingState.None)
            // {
                
            // } 
            // progress.ValueRW.currentProgress += time.ValueRO.remainingTime;
            // progress.ValueRW.hasChanged = true;

            // if (progress.ValueRO.currentProgress >= progress.ValueRO.targetProgress)
            // {
            //     time.ValueRW.remainingTime = progress.ValueRO.currentProgress - progress.ValueRO.targetProgress;
            //     return true;
            // }

            // time.ValueRW.remainingTime = 0;
            // return false;
        }
    }
}
