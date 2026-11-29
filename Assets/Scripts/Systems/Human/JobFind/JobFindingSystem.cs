using Humans;
using Pathing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Permissions;
using System.Text;
using Unity.Burst;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine.LightTransport;

namespace Assets.Scripts.Systems.Human.JobFind
{
/*
    [BurstCompile]
    public partial struct FindJob : IJob
    {
        public EntityQuery query;

        public void Execute()
        {
            //query;
        }
        public void Execute(ref PathfindComponent path, ref DynamicBuffer<PositionNode> nodes, ref HumanJobData job, HumanIsFree _)
        {
            if (job.jobType != JobType.Free)
                return;

            if (offers.digJobs.Count == 0)
                break;

            return;
            int i = Pathing.Pathfind.FindPath(ref pathfind.ValueRW, nodes, offers.digJobs.AsArray(), world);
            if (i == -1)
                return;

            nodes.RemoveAt(nodes.Length - 1);
            int levelNumber = offers.digJobs[i] / world.largestGridSize;
            int onLevel = offers.digJobs[i] % world.largestGridSize;

            int2 levelPosition = new int2(
                onLevel % world.LargestLevelDimensionScaled,
                onLevel / world.LargestLevelDimensionScaled) - levels[levelNumber].levelOffsetScaled;

            job.ValueRW.targetLevel = levelNumber;
            job.ValueRW.targetPosition = levelPosition.x + (levelPosition.y * levels[levelNumber].levelDimensionsScaled);
            job.ValueRW.jobType = JobType.Dig;
            offers.digJobs.RemoveAt(i);
        }
    }
*/

    [UpdateInGroup(typeof(HumanUpdateGroup)), UpdateAfter(typeof(JobCheckAvailabilitySystem))]
    [BurstCompile]
    public partial struct JobFindingSystem : ISystem
    {

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<JobOffersComponent>();
            state.RequireForUpdate<WorldComponent>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var offers = SystemAPI.GetSingleton<JobOffersComponent>();
            var world = SystemAPI.GetSingleton<WorldComponent>();
            var levels = SystemAPI.GetSingletonBuffer<LevelComponent>();


            if (offers.digJobs.Count == 0 && offers.buildingJobs.Count == 0)
                return;

            foreach ((var pathfind, var nodes, var job, var hasJob, var remainingTime,  var time, var humanEntity) in SystemAPI.Query<
                    RefRW<PathfindComponent>,
                    DynamicBuffer<PositionNode>,
                    RefRW<HumanJobData>,
                    EnabledRefRW<HumanJobData>,
                    RefRW<RemainingTime>,
                    EnabledRefRW<RemainingTime>>()
                    .WithDisabled<HumanJobData>()
                    .WithPresent<RemainingTime>()
                    .WithEntityAccess())
            {
                if (offers.digJobs.Count == 0)
                    break;

                bool found = false;
                found |= FindDigJobs(offers, world, levels, pathfind, nodes, job, remainingTime, time, humanEntity);
                /*if(found == false)
                {
                    // check others
                }*/


                if (found)
                    hasJob.ValueRW = true;
            }
        }

        private static bool FindDigJobs(JobOffersComponent offers, WorldComponent world, DynamicBuffer<LevelComponent> levels, RefRW<PathfindComponent> pathfind, DynamicBuffer<PositionNode> nodes, RefRW<HumanJobData> job, RefRW<RemainingTime> remainingTime, EnabledRefRW<RemainingTime> time, Entity humanEntity)
        {
            if (offers.digJobs.Count == 0)
                return false;

            int i = Pathing.Pathfind.FindPath(ref pathfind.ValueRW, ref remainingTime.ValueRW, time, nodes, offers.digJobs.AsArray(), world, offers.digRegions);
            if (i == -1)
                return false;

            if (nodes.Length > 0)
                nodes.RemoveAt(nodes.Length - 1);

            if (nodes.Length == 0)
                pathfind.ValueRW.currentWaypoint = -1;

            int levelNumber = offers.digJobs[i] / world.largestGridSize;
            int onLevel = offers.digJobs[i] % world.largestGridSize;

            int2 levelPosition = new int2(
                onLevel % world.LargestLevelDimensionScaled,
                onLevel / world.LargestLevelDimensionScaled) - levels[levelNumber].offsetsScaled;

            job.ValueRW.targetLevel = levelNumber;
            job.ValueRW.targetPosition = levelPosition.x + (levelPosition.y * levels[levelNumber].dimensionsScaled);
            job.ValueRW.jobType = JobType.Dig;

            offers.assignedJobs.Add(new() { assignHuman = humanEntity, position = offers.digJobs[i] });
            offers.digJobs.RemoveAt(i);
            offers.digRegions.RemoveAt(i);
            return true;
        }
    }
}
