using Humans;
using Unity.Burst;
using Unity.Entities;

namespace JobFind
{
    public partial struct JobFindingSystem : ISystem
    {
        [BurstCompile]
        bool FindDigJobs(
            in RefRW<PathfindComponent> pathfind,
            in DynamicBuffer<PositionNodeBuffer> nodes,
            in RefRW<HumanJobData> job,
            in Entity humanEntity)
        {
            if (_offers.digJobs.Count == 0)
                return false;

            int foundIndex = Pathing.Pathfind.FindPath(ref pathfind.ValueRW, nodes, _offers.digJobs.AsArray(), _world, true, _offers.digRegions, false);
            if (foundIndex == -1)
                return false;

            int globalPos = _offers.digJobs[foundIndex];
            job.ValueRW.targetPosition = Recalculation.LocalIndexFromGlobalIndex(
                        globalPos,
                        _levels.AsNativeArray(),
                        _world.largestGridSize,
                        out job.ValueRW.targetLevel);

            job.ValueRW.jobType = JobType.Dig;

            _offers.assignedDigJobs.Add(globalPos, humanEntity);
            _offers.digJobs.RemoveAt(foundIndex);
            _offers.digRegions.RemoveAt(foundIndex);
            return true;
        }

    }
}
