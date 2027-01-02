using Humans;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;

namespace JobFind
{
    public partial struct JobFindingSystem : ISystem
    {
        [BurstCompile]
        bool FindConstructionJob(
            in RefRW<PathfindComponent> pathfind,
            in DynamicBuffer<PositionNodeBuffer> nodes,
            in RefRW<HumanJobData> job,
            in Entity humanEntity)
        {
            if (_offers.constructionJobs.Count == 0)
                return false;

            NativeList<Entity> possibleTargets = _offers.constructionJobs;

            Entity construction = Pathing.Pathfind.PathToBuildings(
                _world,
                pathfind,
                nodes,
                _entryPoints,
                ref possibleTargets,
                out int globalPos,
                out int buildingIndex,
                false,
                false);

            if (construction.Equals(Entity.Null))
                return false;

            job.ValueRW.targetPosition = Recalculation.LocalIndexFromGlobalIndex(
                globalPos,
                _levels.AsNativeArray(),
                _world.largestGridSize,
                out job.ValueRW.targetLevel);

            job.ValueRW.currentInterest = construction;
            job.ValueRW.jobType = JobType.Construct;

            _offers.assignedJobs.Add(job.ValueRO.currentInterest, new() { human = humanEntity, type = JobType.Construct });

            _offers.constructionJobs.RemoveAt(buildingIndex);

            return true;
        }
    }
}
