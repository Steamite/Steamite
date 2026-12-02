using Humans;
using System;
using System.Collections.Generic;
using System.Text;
using Unity.Entities;
using Unity.Mathematics;

namespace Assets.Scripts.Systems.Human.JobFind
{
    public partial struct JobFindingSystem : ISystem
    {
        static bool FindDigJobs(JobOffersComponent offers, WorldComponent world, DynamicBuffer<LevelComponent> levels, RefRW<PathfindComponent> pathfind, DynamicBuffer<PositionNode> nodes, RefRW<HumanJobData> job, Entity humanEntity)
        {
            if (offers.digJobs.Count == 0)
                return false;

            int foundIndex = Pathing.Pathfind.FindPath(ref pathfind.ValueRW, nodes, offers.digJobs.AsArray(), world, true, offers.digRegions);
            if (foundIndex == -1)
                return false;

            job.ValueRW.targetPosition = Recalculation.LocalIndexFromGlobalIndex(
                        offers.digJobs[foundIndex],
                        levels.AsNativeArray(),
                        world.largestGridSize,
                        out job.ValueRW.targetLevel);

            job.ValueRW.jobType = JobType.Dig;

            offers.assignedDigJobs.Add(new() { assignHuman = humanEntity, position = offers.digJobs[foundIndex] });
            offers.digJobs.RemoveAt(foundIndex);
            offers.digRegions.RemoveAt(foundIndex);
            return true;
        }

    }
}
