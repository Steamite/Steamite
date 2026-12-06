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

            NativeList<Entity> possibleTargets = offers.constructionJobs;
            
            Entity construction = Pathing.Pathfind.PathToBuildings(
                world, 
                pathfind, 
                nodes, 
                bufferLookup,
                ref possibleTargets, 
                out int globalPos, 
                out int buildingIndex,
                false);

            if (construction.Equals(Entity.Null))
                return false;

            job.ValueRW.targetPosition = Recalculation.LocalIndexFromGlobalIndex(
                globalPos,
                levels.AsNativeArray(),
                world.largestGridSize,
                out job.ValueRW.targetLevel);

            job.ValueRW.buildingInterest = construction;
            job.ValueRW.jobType = JobType.Construct;

            offers.assignedJobs.Add(job.ValueRO.buildingInterest, new() { human = humanEntity, type = JobType.Construct });

            offers.constructionJobs.RemoveAt(buildingIndex);

            return true;
        }
    }
}
