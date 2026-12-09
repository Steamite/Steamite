using Assets.Scripts.Systems.Buildings;
using Humans;
using JobFind;
using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace Assets.Scripts.Systems.Human.JobFind
{
    [UpdateInGroup(typeof(HumanUpdateGroup)), UpdateBefore(typeof(JobCheckAvailabilitySystem))]
    public partial struct JobCancelSystem : ISystem
    {
        static BufferLookup<ConstructionInventory> s_constructions;
        static BufferLookup<StorageComponent> s_storages;
        static BufferLookup<EntryPoints> s_entryPoints;

        static ComponentLookup<HumanInventory> s_inventories;

        static JobOffersComponent s_offers;
        static JobCancelComponent s_cancels;
        static WorldComponent s_world;
        static DynamicBuffer<LevelComponent> s_levelArray;
        static RefRW<ChunkPrefab> chunkPrefab;


        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<JobOffersComponent>();
            state.RequireForUpdate<JobCancelComponent>();
            state.RequireForUpdate<ChunkPrefab>();
        }

        public void OnUpdate(ref SystemState state)
        {
            chunkPrefab = SystemAPI.GetSingletonRW<ChunkPrefab>();

            s_offers = SystemAPI.GetSingleton<JobOffersComponent>();
            s_cancels = SystemAPI.GetSingleton<JobCancelComponent>();
            s_world = SystemAPI.GetSingleton<WorldComponent>();
            s_levelArray = SystemAPI.GetSingletonBuffer<LevelComponent>();

            var humanJobs = SystemAPI.GetComponentLookup<HumanJobData>();
            var remainingTime = SystemAPI.GetComponentLookup<RemainingTime>();
            var pathfind = SystemAPI.GetComponentLookup<PathfindComponent>();
            var positionNodes = SystemAPI.GetBufferLookup<PositionNode>();

            s_constructions = SystemAPI.GetBufferLookup<ConstructionInventory>();
            s_storages = SystemAPI.GetBufferLookup<StorageComponent>();
            s_inventories = SystemAPI.GetComponentLookup<HumanInventory>();
            s_entryPoints = SystemAPI.GetBufferLookup<EntryPoints>();

            var ecbSingleton = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>();
            var ecb = ecbSingleton.CreateCommandBuffer(state.WorldUnmanaged);

            foreach (var item in s_cancels.finishHuman)
            {
                FreeHuman(ref ecb, humanJobs, remainingTime, pathfind, positionNodes, item);
            }
            foreach (var item in s_cancels.cancelHuman)
            {
                Interrupt(ref ecb, humanJobs, remainingTime, pathfind, positionNodes, item);
            }

            CancelDigs(ref ecb, humanJobs, remainingTime, pathfind, positionNodes);
            CancelConstruction(ref ecb, humanJobs, remainingTime, pathfind, positionNodes);

            DestroyBuilding(ref ecb, humanJobs, remainingTime, pathfind, s_inventories, positionNodes);

            if (!ecb.IsEmpty)
            {
                ecb.Playback(state.EntityManager);
            }
            ecb.ShouldPlayback = false;

            s_cancels.finishHuman.Clear();
            s_cancels.cancelHuman.Clear();
        }

        /// <summary>
        /// Human completed the job normally, if clear is false the human already has a new job that doesn't need cleaning.
        /// Also removes the job from assignemts.
        /// </summary>
        /// <param name="humans"></param>
        /// <param name="times"></param>
        /// <param name="pathfind"></param>
        /// <param name="positionNodes"></param>
        /// <param name="finishHuman"></param>
        /// <param name="offers"></param>
        static void FreeHuman(
            ref EntityCommandBuffer ecb,
            ComponentLookup<HumanJobData> humans,
            ComponentLookup<RemainingTime> times,
            ComponentLookup<PathfindComponent> pathfind,
            BufferLookup<PositionNode> positionNodes,
            FinishHuman finishHuman)
        {
            Entity humanEntity = finishHuman.human;

            var data = humans[humanEntity];

            if (finishHuman.clear)
                Clear(ref ecb, pathfind, positionNodes, humans, times, humanEntity);

            var jobType = data.jobType;
            if (jobType == JobType.Free)
            {
                Debug.LogError("Why - I'm already free!?");
            }
            else if (jobType == JobType.Dig)
            {
                s_offers.assignedDigJobs.Remove(data.targetPosition);
            }
            else if (jobType == JobType.Fulltime)
            {
                throw new NotImplementedException();
            }
            else if (jobType == JobType.Construct || jobType.HasFlag(JobType.Supply))
            {
                RemoveAssignedJob(humanEntity, s_offers.assignedJobs, data.currentInterest);
            }
            else if (jobType.HasFlag(JobType.Pickup))
            {
                RemoveAssignedJob(humanEntity, s_offers.assignedJobs, data.currentInterest);
                if (finishHuman.clear == false)
                {
                    var rw = humans.GetRefRW(humanEntity);
                    rw.ValueRW.jobType = JobType.Supply | (rw.ValueRO.jobType & ~JobType.Pickup);
                    rw.ValueRW.currentInterest = rw.ValueRO.destinationInterest;
                    rw.ValueRW.destinationInterest = Entity.Null;
                }
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="job"></param>
        /// <param name="pathfind"></param>
        /// <param name="nodes"></param>
        /// <param name="inventory"></param>
        /// <returns>True if a suitable storage is found.</returns>
        static bool ResourceClear(ref EntityCommandBuffer ecb, RefRW<HumanJobData> job, RefRW<PathfindComponent> pathfind, DynamicBuffer<PositionNode> nodes, RefRW<HumanInventory> inventory, Entity human)
        {
            ResourceOrderUtil.UnOrderResource(
                s_constructions,
                s_storages,
                s_offers.SourceEntities,
                job.ValueRO,
                inventory.ValueRO);

            inventory.ValueRW.ordered = 0;
            if (inventory.ValueRO.stored > 0)
            {
                if (FindStorage(job, pathfind, nodes, inventory, human))
                {
                    return true;
                }
                else
                {
                    int3 roundPos = (int3)math.round(pathfind.ValueRO.position);
                    int globalPos = Recalculation.GlobalIndexFromGlobalPos(
                        roundPos,
                        s_world.largestGridSize,
                        s_world.LargestLevelDimensionScaled);
                    ChunkCreationUtil.CreateChunk(
                        ref ecb,
                        s_offers,
                        ref chunkPrefab.ValueRW,
                        inventory.ValueRO.type,
                        inventory.ValueRO.stored,
                        s_world,
                        globalPos);
                    inventory.ValueRW.stored = 0;
                }
            }
            return false;
        }

        static bool FindStorage(RefRW<HumanJobData> job, RefRW<PathfindComponent> pathfind, DynamicBuffer<PositionNode> nodes, RefRW<HumanInventory> inventory, Entity human)
        {
            var storageMap = s_offers.StorageEntities;

            NativeList<Entity> storages = new(20, Allocator.TempJob);
            foreach (var item in storageMap.GetValuesForKey(inventory.ValueRO.type))
                storages.Add(item);

            Entity storage = Pathing.Pathfind.PathToBuildings(s_world, pathfind, nodes, s_entryPoints, ref storages, out int globalPos, out _);
            if (storage.Equals(Entity.Null))
            {
                return false;
            }

            job.ValueRW.targetPosition = Recalculation.LocalIndexFromGlobalIndex(
                globalPos,
                s_levelArray.AsNativeArray(),
                s_world.largestGridSize,
                out job.ValueRW.targetLevel);

            job.ValueRW.currentInterest = storage;
            job.ValueRW.jobType = JobType.Supply;

            inventory.ValueRW.ordered = inventory.ValueRO.stored;

            s_offers.assignedJobs.Add(storage, new() { human = human, type = JobType.Supply });

            return true;
        }

        /// <summary>
        /// Clears the human to the default free state.
        /// Unregisters ordered resources, and if the human is carrying any, it instead tries to store them somewhere.
        /// </summary>
        /// <param name="pathfind"></param>
        /// <param name="positionNodes"></param>
        /// <param name="humans"></param>
        /// <param name="times"></param>
        /// <param name="humanEntity"></param>
        static void Clear(
            ref EntityCommandBuffer ecb,
            ComponentLookup<PathfindComponent> pathfind,
            BufferLookup<PositionNode> positionNodes,
            ComponentLookup<HumanJobData> humans,
            ComponentLookup<RemainingTime> times,
            Entity humanEntity)
        {
            RefRW<HumanJobData> humanData = humans.GetRefRW(humanEntity);


            var path = pathfind.GetRefRW(humanEntity);
            var nodes = positionNodes[humanEntity];
            var invent = s_inventories.GetRefRW(humanEntity);
            if (invent.ValueRO.ordered > 0 || invent.ValueRO.stored > 0)
            {
                if (ResourceClear(ref ecb, humanData, path, nodes, invent, humanEntity))
                {
                    return;
                }
            }

            times.SetComponentEnabled(humanEntity, false);
            humans.SetComponentEnabled(humanEntity, false);

            humanData.ValueRW.Clear();


            if (path.ValueRO.currentWaypoint > -1)
            {
                var node = nodes[path.ValueRO.currentWaypoint];
                nodes.Clear();

                nodes.Add(node);
                path.ValueRW.currentWaypoint = 0;
            }
            else
                nodes.Clear();
        }

        static void RemoveAssignedJob(Entity humanEntity, NativeParallelMultiHashMap<Entity, HumanAssignment> assignedJobs, Entity targetEntity)
        {
            assignedJobs.TryGetFirstValue(targetEntity, out var assignment, out var it);
            do
            {
                if (assignment.human == humanEntity)
                {
                    assignedJobs.Remove(it);
                    break;
                }
            } while (assignedJobs.TryGetNextValue(out assignment, ref it));
        }

        #region Interrupt
        static void Interrupt(
            ref EntityCommandBuffer ecb,
            ComponentLookup<HumanJobData> humans,
            ComponentLookup<RemainingTime> times,
            ComponentLookup<PathfindComponent> pathfind,
            BufferLookup<PositionNode> positionNodes,
            Entity humanEntity)
        {
            var data = humans[humanEntity];
            Clear(ref ecb, pathfind, positionNodes, humans, times, humanEntity);

            if (data.jobType == JobType.Free)
                Debug.LogError("Why - I'm already free!?");
            else if (data.jobType == JobType.Dig)
            {
                s_offers.assignedDigJobs.Remove(data.targetPosition);
                s_offers.impossibleToDig.Add(data.targetPosition);
            }
            else if (data.jobType == JobType.Construct)
            {
                MoveJob(humanEntity, data.currentInterest, JobType.Construct, ref s_offers.constructionJobs);
            }
            else if (data.jobType.HasFlag(JobType.Supply))
            {
                if (data.jobType.HasFlag(JobType.Construct))
                {
                    if (!s_offers.impossibleSupplyJobs.Contains(data.destinationInterest) && !s_offers.supplyJobs.Contains(data.destinationInterest))
                        MoveJob(humanEntity, data.destinationInterest, JobType.Supply, ref s_offers.impossibleSupplyJobs);
                }
            }
        }
        static void MoveJob(Entity humanEntity, Entity targetEntity, JobType type, ref NativeList<Entity> jobArrs)
        {
            s_offers.assignedJobs.TryGetFirstValue(targetEntity, out var assignment, out var it);
            do
            {
                if (assignment.human == humanEntity && assignment.type == type)
                {
                    s_offers.assignedJobs.Remove(it);
                    jobArrs.Add(targetEntity);
                    break;
                }
            } while (s_offers.assignedJobs.TryGetNextValue(out assignment, ref it));
        }
        #endregion 
    }
}
