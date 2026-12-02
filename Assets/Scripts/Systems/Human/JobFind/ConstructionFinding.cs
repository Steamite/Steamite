using Humans;
using System;
using System.Collections.Generic;
using System.Text;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace Assets.Scripts.Systems.Human.JobFind
{
    public partial struct JobFindingSystem : ISystem
    {
        static bool FindConstructionJob(JobOffersComponent offers, WorldComponent world, DynamicBuffer<LevelComponent> levels, RefRW<PathfindComponent> pathfind, DynamicBuffer<PositionNode> nodes, RefRW<HumanJobData> job, BufferLookup<EntryPoints> bufferLookup, Entity humanEntity)
        {
            if (offers.constructionJobs.Count == 0)
                return false;


            // create positions, maybe cache them?
            NativeList<int> entryPoints = new(offers.constructionJobs.Count * 3, Allocator.TempJob);
            NativeArray<int> indexes = new(offers.constructionJobs.Count, Allocator.TempJob);
            int start = 0;
            for (int x = 0; x < offers.constructionJobs.Count; x++)// var construction in offers.constructionJobs)
            {
                var construction = offers.constructionJobs[x];
                indexes[x] = start;

                foreach (var point in bufferLookup[construction])
                {
                    entryPoints.Add(point.position);
                    start++;
                }
            }

            int entryPointIndex = Pathing.Pathfind.FindPath(ref pathfind.ValueRW, nodes, entryPoints.AsArray(), world);
            if (entryPointIndex == -1)
            {
                indexes.Dispose();
                entryPoints.Dispose();
                return false;
            }

            // get the building index
            int buildingIndex = indexes.Length - 1;
            for (int j = 1; j < indexes.Length; j++)
            {
                if (indexes[j] <= entryPointIndex)
                {
                    buildingIndex = j - 1;
                    break;
                }
            }
            indexes.Dispose();
/*
            // filter path
            if (nodes.Length == 0)
                pathfind.ValueRW.currentWaypoint = -1;*/


            int levelNumber = entryPoints[entryPointIndex] / world.largestGridSize;
            int onLevel = entryPoints[entryPointIndex] % world.largestGridSize;

            int2 levelPosition = new int2(
                onLevel % world.LargestLevelDimensionScaled,
                onLevel / world.LargestLevelDimensionScaled) - levels[levelNumber].offsetsScaled;

            job.ValueRW.targetLevel = levelNumber;
            job.ValueRW.targetPosition = levelPosition.x + (levelPosition.y * levels[levelNumber].dimensionsScaled);
            job.ValueRW.buildingInterest = offers.constructionJobs[buildingIndex];
            job.ValueRW.jobType = JobType.Construct;

            offers.assignedConstructionJobs.Add(new() { assignHuman = humanEntity, building = offers.constructionJobs[buildingIndex] });
            offers.constructionJobs.RemoveAt(buildingIndex);

            entryPoints.Dispose();
            return true;
        }

    }
}
