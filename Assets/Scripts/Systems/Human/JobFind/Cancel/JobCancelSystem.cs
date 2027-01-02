using Assets.Scripts.Systems.Buildings;
using Humans;
using JobFind.Chunks;
using Pathing;
using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace JobFind.Cancels
{
    [UpdateInGroup(typeof(HumanUpdateGroup)), UpdateBefore(typeof(JobCheckAvailabilitySystem))]
    [BurstCompile]
    public partial struct JobCancelSystem : ISystem
    {
        BufferLookup<InputResourceBuffer> _constructionLookups;
        BufferLookup<StorageBuffer> _storageLookups;
        BufferLookup<EntryPointBuffer> _entryPointLookups;
        BufferLookup<PositionNodeBuffer> _positionNodes;

        ComponentLookup<HumanInventory> _humanInventories;
        ComponentLookup<HumanJobData> _humanJobs;
        ComponentLookup<RemainingTime> _remainingTime;
        ComponentLookup<PathfindComponent> _pathfind;
        ComponentLookup<HumanReferences> _humanRefs;



        JobOffersComponent _offers;
        JobCancelComponent _cancels;
        WorldComponent _world;
        DynamicBuffer<LevelComponent> _levelArray;
        RefRW<ChunkPrefab> chunkPrefab;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<JobOffersComponent>();
            state.RequireForUpdate<JobCancelComponent>();
            state.RequireForUpdate<ChunkPrefab>();


            _constructionLookups = SystemAPI.GetBufferLookup<InputResourceBuffer>();
            _storageLookups = SystemAPI.GetBufferLookup<StorageBuffer>();
            _entryPointLookups = SystemAPI.GetBufferLookup<EntryPointBuffer>();
            _positionNodes = SystemAPI.GetBufferLookup<PositionNodeBuffer>();

            _humanInventories = SystemAPI.GetComponentLookup<HumanInventory>();
            _humanJobs = SystemAPI.GetComponentLookup<HumanJobData>();
            _remainingTime = SystemAPI.GetComponentLookup<RemainingTime>();
            _pathfind = SystemAPI.GetComponentLookup<PathfindComponent>();
            _humanRefs = SystemAPI.GetComponentLookup<HumanReferences>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            _constructionLookups.Update(ref state);
            _storageLookups.Update(ref state);
            _entryPointLookups.Update(ref state);

            _humanInventories.Update(ref state);

            chunkPrefab = SystemAPI.GetSingletonRW<ChunkPrefab>();

            _offers = SystemAPI.GetSingleton<JobOffersComponent>();
            _cancels = SystemAPI.GetSingleton<JobCancelComponent>();
            _world = SystemAPI.GetSingleton<WorldComponent>();
            _levelArray = SystemAPI.GetSingletonBuffer<LevelComponent>();

            _humanJobs.Update(ref state);
            _remainingTime.Update(ref state);
            _pathfind.Update(ref state);
            _positionNodes.Update(ref state);
            _humanRefs.Update(ref state);

            var ecbSingleton = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>();
            var ecb = ecbSingleton.CreateCommandBuffer(state.WorldUnmanaged);

            foreach (var item in _cancels.finishHuman)
            {
                FinishHuman(ref ecb, item);
            }
            foreach (var item in _cancels.cancelHuman)
            {
                Interrupt(ref ecb, item);
            }

            foreach (var item in _cancels.workplaceAssignChanges)
            {
                Interrupt(ref ecb, item.humanEntity, true);
                if (item.add)
                {
                    Entity workplace = _humanRefs[item.humanEntity].workplace;
                    NativeList<Entity> entities = new(1, Allocator.TempJob)
                    {
                        workplace
                    };

                    Pathfind.PathToBuildings(
                        _world,
                        _pathfind.GetRefRW(item.humanEntity),
                        _positionNodes[item.humanEntity],
                        _entryPointLookups,
                        ref entities,
                        out int pos,
                        out int target);

                    var job = _humanJobs.GetRefRW(item.humanEntity);
                    job.ValueRW.jobType = JobType.Fulltime;
                    job.ValueRW.currentInterest = workplace;
                    job.ValueRW.targetPosition = pos;


                    var _j = _humanJobs.GetEnabledRefRW<HumanJobData>(item.humanEntity);
                    _j.ValueRW = true;
                    var time = _remainingTime.GetEnabledRefRW<RemainingTime>(item.humanEntity);
                    time.ValueRW = true;
                }
                else
                {
                    
                }
            }

            CancelDigs(ref ecb);
            CancelConstruction(ref ecb);

            DestroyBuilding(ref ecb);

            if (!ecb.IsEmpty)
            {
                ecb.Playback(state.EntityManager);
            }
            ecb.ShouldPlayback = false;

            _cancels.Clear();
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
        [BurstCompile]
        void FinishHuman(
            ref EntityCommandBuffer ecb,
            in FinishHuman finishHuman)
        {
            Entity humanEntity = finishHuman.human;

            var data = _humanJobs[humanEntity];

            if (finishHuman.clear)
                Clear(ref ecb, humanEntity);

            var jobType = data.jobType;
            if (jobType == JobType.Free)
            {
                Debug.LogError("Why - I'm already free!?");
            }
            else if (jobType == JobType.Dig)
            {
                _offers.assignedDigJobs.Remove(data.targetPosition);
            }
            else if (jobType == JobType.Fulltime)
            {
                throw new NotImplementedException();
            }
            else if (jobType == JobType.Construct || (jobType & JobType.Supply) == JobType.Supply)
            {
                RemoveAssignedJob(humanEntity, _offers.assignedJobs, data.currentInterest);
            }
            else if ((jobType & JobType.Pickup) == JobType.Pickup)
            {
                RemoveAssignedJob(humanEntity, _offers.assignedJobs, data.currentInterest);
                if (finishHuman.clear == false)
                {
                    var rw = _humanJobs.GetRefRW(humanEntity);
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
        [BurstCompile]
        bool ResourceClear(
            ref EntityCommandBuffer ecb,
            in RefRW<HumanJobData> job,
            in RefRW<PathfindComponent> pathfind,
            in DynamicBuffer<PositionNodeBuffer> nodes,
            in RefRW<HumanInventory> inventory,
            in Entity human)
        {
            ResourceOrderUtil.UnOrderResource(
                ref _constructionLookups,
                _storageLookups,
                _offers.SourceEntities,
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
                        _world.largestGridSize,
                        _world.LargestLevelDimensionScaled);
                    ChunkCreationUtil.CreateChunk(
                        ref ecb,
                        _offers,
                        ref chunkPrefab.ValueRW,
                        inventory.ValueRO.type,
                        inventory.ValueRO.stored,
                        _world,
                        globalPos);
                    inventory.ValueRW.stored = 0;
                }
            }
            return false;
        }

        [BurstCompile]
        bool FindStorage(
            in RefRW<HumanJobData> job,
            in RefRW<PathfindComponent> pathfind,
            in DynamicBuffer<PositionNodeBuffer> nodes,
            in RefRW<HumanInventory> inventory,
            in Entity human)
        {
            var storageMap = _offers.StorageEntities;

            NativeList<Entity> storages = new(20, Allocator.TempJob);
            foreach (var item in storageMap.GetValuesForKey(inventory.ValueRO.type))
                storages.Add(item);

            Entity storage = Pathing.Pathfind.PathToBuildings(_world, pathfind, nodes, _entryPointLookups, ref storages, out int globalPos, out _);
            if (storage.Equals(Entity.Null))
            {
                return false;
            }

            job.ValueRW.targetPosition = Recalculation.LocalIndexFromGlobalIndex(
                globalPos,
                _levelArray.AsNativeArray(),
                _world.largestGridSize,
                out job.ValueRW.targetLevel);

            job.ValueRW.currentInterest = storage;
            job.ValueRW.jobType = JobType.Supply;

            inventory.ValueRW.ordered = inventory.ValueRO.stored;

            _offers.assignedJobs.Add(storage, new() { human = human, type = JobType.Supply });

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
        [BurstCompile]
        void Clear(
            ref EntityCommandBuffer ecb,
            Entity humanEntity)
        {
            RefRW<HumanJobData> humanData = _humanJobs.GetRefRW(humanEntity);


            var path = _pathfind.GetRefRW(humanEntity);
            var nodes = _positionNodes[humanEntity];
            var invent = _humanInventories.GetRefRW(humanEntity);
            if (invent.ValueRO.ordered > 0 || invent.ValueRO.stored > 0)
            {
                if (ResourceClear(ref ecb, humanData, path, nodes, invent, humanEntity))
                {
                    return;
                }
            }

            _remainingTime.SetComponentEnabled(humanEntity, false);
            _humanJobs.SetComponentEnabled(humanEntity, false);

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

        [BurstCompile]
        void RemoveAssignedJob(Entity humanEntity, NativeParallelMultiHashMap<Entity, HumanAssignment> assignedJobs, Entity targetEntity)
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
        [BurstCompile]
        void Interrupt(ref EntityCommandBuffer ecb, Entity humanEntity, bool freeIsOkay = false)
        {
            var data = _humanJobs[humanEntity];
            Clear(ref ecb, humanEntity);

            if (data.jobType == JobType.Free)
            {
                if (!freeIsOkay)
                    Debug.LogError("Why - I'm already free!?");
            }
            else if (data.jobType == JobType.Dig)
            {
                _offers.assignedDigJobs.Remove(data.targetPosition);
                _offers.impossibleToDig.Add(data.targetPosition);
            }
            else if (data.jobType == JobType.Construct)
            {
                MoveJob(humanEntity, data.currentInterest, JobType.Construct, ref _offers.constructionJobs);
            }
            else if ((data.jobType & JobType.Supply) == JobType.Supply)
            {
                if ((data.jobType & JobType.Construct) == JobType.Construct)
                {
                    if (!_offers.impossibleSupplyJobs.Contains(data.destinationInterest) && !_offers.supplyJobs.Contains(data.destinationInterest))
                        MoveJob(humanEntity, data.destinationInterest, JobType.Supply, ref _offers.impossibleSupplyJobs);
                }
            }
        }
        [BurstCompile]
        void MoveJob(Entity humanEntity, Entity targetEntity, JobType type, ref NativeList<Entity> jobArrs)
        {
            _offers.assignedJobs.TryGetFirstValue(targetEntity, out var assignment, out var it);
            do
            {
                if (assignment.human == humanEntity && assignment.type == type)
                {
                    _offers.assignedJobs.Remove(it);
                    jobArrs.Add(targetEntity);
                    break;
                }
            } while (_offers.assignedJobs.TryGetNextValue(out assignment, ref it));
        }
        #endregion 
    }
}
