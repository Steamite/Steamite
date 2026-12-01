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



            if (offers.digJobs.Count == 0 && offers.constructionJobs.Count == 0)
                return;

            var world = SystemAPI.GetSingleton<WorldComponent>();
            var levels = SystemAPI.GetSingletonBuffer<LevelComponent>();

            var entryPoints = SystemAPI.GetBufferLookup<EntryPoints>();

            BufferLookup<StorageComponent> storageLookups;
            if(offers.supplyJobs.Count > 0)
            {
                storageLookups = SystemAPI.GetBufferLookup<StorageComponent>();

            }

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
                if (offers.digJobs.Count == 0 && offers.constructionJobs.Count == 0)
                    break;

                bool found = false;
                found |= FindDigJobs(offers, world, levels, pathfind, nodes, job, remainingTime, time, humanEntity);
                if (found == false)
                    found |= FindConstructionJob(offers, world, levels, pathfind, nodes, job, remainingTime, time, entryPoints, humanEntity);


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

            offers.assignedDigJobs.Add(new() { assignHuman = humanEntity, position = offers.digJobs[i] });
            offers.digJobs.RemoveAt(i);
            offers.digRegions.RemoveAt(i);
            return true;
        }

        private static bool FindConstructionJob(JobOffersComponent offers, WorldComponent world, DynamicBuffer<LevelComponent> levels, RefRW<PathfindComponent> pathfind, DynamicBuffer<PositionNode> nodes, RefRW<HumanJobData> job, RefRW<RemainingTime> remainingTime, EnabledRefRW<RemainingTime> time, BufferLookup<EntryPoints> bufferLookup, Entity humanEntity)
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

            int entryPointIndex = Pathing.Pathfind.FindPath(ref pathfind.ValueRW, ref remainingTime.ValueRW, time, nodes, entryPoints.AsArray(), world);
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

            // filter path
            if (nodes.Length == 0)
                pathfind.ValueRW.currentWaypoint = -1;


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

        private static bool FindSupplyJob(JobOffersComponent offers, WorldComponent world, DynamicBuffer<LevelComponent> levels, RefRW<PathfindComponent> pathfind, DynamicBuffer<PositionNode> nodes, RefRW<HumanJobData> job, RefRW<RemainingTime> remainingTime, EnabledRefRW<RemainingTime> time, BufferLookup<EntryPoints> bufferLookup, BufferLookup<ConstructionInventory> constructionLookup, BufferLookup<StorageComponent> storageLookups, Entity humanEntity)
        {
            if (offers.supplyJobs.Count == 0)
                return false;

            // create positions, maybe cache them, like rocks?
            NativeList<Entity> supplyJobs = offers.supplyJobs;

            NativeList<int> entryPoints = new(offers.supplyJobs.Count * 3, Allocator.TempJob);
            NativeArray<int> indexes = new(offers.supplyJobs.Count, Allocator.TempJob);

            int start = 0;

            for (int x = 0; x < supplyJobs.Count; x ++)// var construction in offers.constructionJobs)
            {
                var construction = supplyJobs[x];
                indexes[x] = start;

                /*var inventory = constructionLookup[construction];
                bool hasSources = false;
                foreach (ConstructionInventory invent in inventory)
                {
                    byte resType = invent.type;
                    int done = invent.ordered + invent.stored;
                    
                    if(done < invent.cost)
                    {
                        if(offers.storagePlaces.TryGetFirstValue(resType, out Entity store, out var iterator))
                        {
                            hasSources = true;
                            while (offers.storagePlaces.TryGetNextValue(out store, ref iterator))
                            {

                            }
                        }
                    }
                }


                foreach (var point in bufferLookup[construction])
                {
                    entryPoints.Add(point.position);
                    start++;
                }*/
            }
            

            int entryPointIndex = Pathing.Pathfind.FindPath(ref pathfind.ValueRW, ref remainingTime.ValueRW, time, nodes, entryPoints.AsArray(), world);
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

            // filter path
            if (nodes.Length == 0)
                pathfind.ValueRW.currentWaypoint = -1;


            int levelNumber = entryPoints[entryPointIndex] / world.largestGridSize;
            int onLevel = entryPoints[entryPointIndex] % world.largestGridSize;

            int2 levelPosition = new int2(
                onLevel % world.LargestLevelDimensionScaled,
                onLevel / world.LargestLevelDimensionScaled) - levels[levelNumber].offsetsScaled;

            job.ValueRW.targetLevel = levelNumber;
            job.ValueRW.targetPosition = levelPosition.x + (levelPosition.y * levels[levelNumber].dimensionsScaled);
            job.ValueRW.buildingInterest = offers.constructionJobs[buildingIndex];
            job.ValueRW.jobType = JobType.Supply;

            offers.assignedConstructionJobs.Add(new() { assignHuman = humanEntity, building = offers.constructionJobs[buildingIndex] });
            offers.constructionJobs.RemoveAt(buildingIndex);
            
            entryPoints.Dispose();
            return true;
        }
    }
}
