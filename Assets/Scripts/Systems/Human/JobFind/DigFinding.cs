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

            int i = Pathing.Pathfind.FindPath(ref pathfind.ValueRW, nodes, offers.digJobs.AsArray(), world, true, offers.digRegions);
            if (i == -1)
                return false;

            int levelNumber = offers.digJobs[i] / world.largestGridSize;
            int onLevel = offers.digJobs[i] % world.largestGridSize;

            int2 levelPosition = new int2(
                onLevel % world.LargestLevelDimensionScaled,
                onLevel / world.LargestLevelDimensionScaled) - levels[levelNumber].offsetsScaled;

            job.ValueRW.targetLevel = levelNumber;
            job.ValueRW.targetPosition = levelPosition.x + (levelPosition.y * levels[levelNumber].dimensionsScaled);
            job.ValueRW.jobType = JobType.Dig;

            offers.assignedDigJobs.Add(new() { assignHuman = humanEntity, position = offers.digJobs[i] });
            offers.digJobs.RemoveAt(i);
            offers.digRegions.RemoveAt(i);
            return true;
        }

    }
}
