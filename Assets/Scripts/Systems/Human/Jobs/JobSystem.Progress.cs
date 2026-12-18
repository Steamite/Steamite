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
        private bool Progress(HumanJobData jobData, RefRW<RemainingTime> time)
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
    }
}
