using Assets.Scripts.Systems.Buildings;
using Humans;
using JobFind;
using Pathing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Permissions;
using System.Text;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEditor;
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

    /// <summary>
    /// Only the header of the system.
    /// All specific jobs have their own file.
    /// </summary>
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



            if (AreThereJobs(offers))
                return;

            var world = SystemAPI.GetSingleton<WorldComponent>();
            var levels = SystemAPI.GetSingletonBuffer<LevelComponent>();

            var entryPoints = SystemAPI.GetBufferLookup<EntryPoints>();

            BufferLookup<StorageComponent> storageLookups = default;
            BufferLookup<ConstructionInventory> constructionLookups = default;
            if(offers.supplyJobs.Count > 0)
            {
                storageLookups = SystemAPI.GetBufferLookup<StorageComponent>();
                constructionLookups = SystemAPI.GetBufferLookup<ConstructionInventory>();
            }

            foreach ((var pathfind, var nodes, var job, var inventory, var hasJob, var time, var humanEntity) in SystemAPI.Query<
                    RefRW<PathfindComponent>,
                    DynamicBuffer<PositionNode>,
                    RefRW<HumanJobData>,
                    RefRW<HumanInventory>,
                    EnabledRefRW<HumanJobData>,
                    EnabledRefRW<RemainingTime>>()
                    .WithDisabled<HumanJobData>()
                    .WithPresent<RemainingTime>()
                    .WithEntityAccess())
            {
                if (AreThereJobs(offers))
                    break;

                bool found = 
                    FindDigJobs(offers, world, levels, pathfind, nodes, job, humanEntity) || 
                    
                    FindConstructionJob(offers, world, levels, pathfind, nodes, job, entryPoints, humanEntity) ||
                    
                    FindSupplyJob(offers, world, levels, pathfind, nodes, job, entryPoints, constructionLookups, storageLookups, inventory, humanEntity);

                if (found)
                {
                    hasJob.ValueRW = true;
                    time.ValueRW = true;
                }
            }
        }
        bool AreThereJobs(JobOffersComponent offers)
            => offers.digJobs.Count == 0 && offers.constructionJobs.Count == 0 && offers.supplyJobs.Count == 0;
    }
}
