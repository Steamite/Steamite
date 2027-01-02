using Assets.Scripts.Systems.Buildings;
using Humans;
using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace JobFind
{
    public partial struct JobFindingSystem : ISystem
    {
        [BurstCompile]
        bool FindSupplyJob(
            in RefRW<PathfindComponent> pathfind,
            in DynamicBuffer<PositionNodeBuffer> nodes,

            in RefRW<HumanJobData> job,

            in RefRW<HumanInventory> inventory,

            in Entity humanEntity)
        {
            if (_offers.supplyJobs.Count == 0)
                return false;

            var roundPosition = (int3)math.round(pathfind.ValueRO.position);

            int jobIndex = -1;

            // Test availability
            Entity destinationEntity;
            do
            {
                jobIndex++;
                if (jobIndex == _offers.supplyJobs.Count)
                    return false;

                destinationEntity = _offers.supplyJobs[jobIndex];

            } while (_world.regions[_entryPoints[destinationEntity][0].position] != _world.regions[Recalculation.GlobalIndexFromGlobalPos(
                roundPosition,
                _world.largestGridSize,
                _world.LargestLevelDimensionScaled)]);

            /// possible to change order, eg. if I add priority :)
            /// right now it's ordered by time of addition (FIFO)
            var destination = _supplyLookups[destinationEntity];

            NativeList<Entity> entities = StoragesWithResource(destination, _offers.SourceEntities);

            Entity storageEntity = Pathing.Pathfind.PathToBuildings(
                _world, 
                pathfind, 
                nodes, 
                _entryPoints, 
                ref entities, 
                out int pos, 
                out _, 
                clearWaypointOnFail: false);

            if (storageEntity.Equals(Entity.Null))
                return false;


            job.ValueRW.targetPosition = Recalculation.LocalIndexFromGlobalIndex(
                pos,
                _levels.AsNativeArray(),
                _world.largestGridSize,
                out job.ValueRW.targetLevel);

            job.ValueRW.currentInterest = storageEntity;
            job.ValueRW.destinationInterest = destinationEntity;

            
            job.ValueRW.jobType = JobType.Pickup;
            if (_constructionLookups.HasComponent(destinationEntity))
            {
                job.ValueRW.jobType |= JobType.Construct;
            }
            else if (_productionLookups.HasComponent(destinationEntity))
            {
                job.ValueRW.jobType |= JobType.Fulltime;
            }

            var storage = _storageLookups[storageEntity];

            // TODO: more material types ?
            GetBestResources(destination, storage, out FindData found);
            if(found.amount == 0)
            {
                Debug.LogError("Found resource with ammount 0!");
                Debug.DebugBreak();
            }
            ResourceOrderUtil.OrderResources(ref destination, ref storage, storageEntity, found.type, found.amount, _offers.SourceEntities);

            _offers.assignedJobs.Add(storageEntity, new() { human = humanEntity, type = JobType.Pickup });
            _offers.assignedJobs.Add(destinationEntity, new() { human = humanEntity, type = JobType.Supply });

            inventory.ValueRW.type = found.type;
            inventory.ValueRW.ordered = found.amount;

            bool finished = true;
            foreach (var item in destination)
            {
                if (item.cost > (item.stored + item.ordered))
                {
                    finished = false;
                    break;
                }
            }

            if (finished)
                _offers.supplyJobs.RemoveAt(jobIndex);
            return true;
        }

        struct FindData
        {
            public byte type;
            public byte amount;

            public FindData(byte type, byte amount)
            {
                this.type = type;
                this.amount = amount;
            }
        }
        [BurstCompile]
        static void GetBestResources(
            in DynamicBuffer<InputResourceBuffer> destination,
            in DynamicBuffer<StorageBuffer> storage,
            out FindData data)
        {
            byte bestType = default;
            byte bestAm = 0;

            foreach (var destAmount in destination)
            {
                int missing = destAmount.cost - (destAmount.ordered + destAmount.stored);
                if (missing == 0)
                    continue;
                foreach (var storeAmount in storage)
                {
                    if (storeAmount.resourceType == destAmount.resourceType)
                    {
                        int available = storeAmount.amountAvailable;
                        if (available >= missing)
                        {
                            data = new FindData(destAmount.resourceType, (byte)missing);
                            return;
                        }
                        else if (available > bestAm)
                        {
                            bestType = destAmount.resourceType;
                            bestAm = (byte)available;
                        }
                    }
                }
            }
            data = new(bestType, bestAm);
        }


        [BurstCompile]
        /// <summary>
        /// Returns closest storage, that has any needed resources.
        /// </summary>
        /// <param name="offers"></param>
        /// <param name="inventory"></param>
        /// <param name="points"></param>
        /// <param name="world"></param>
        /// <returns></returns>
        public bool FindClosestStorage(
            in NativeParallelMultiHashMap<byte, Entity> sourceEntities,
            in DynamicBuffer<InputResourceBuffer> inventory,
            in int3 pos,
            ref BufferLookup<EntryPointBuffer> points,
            in WorldComponent world,
            out Entity bestStorage)
        {
            bestStorage = default;
            int bestDistance = int.MaxValue;
            bool found = false;


            foreach (InputResourceBuffer invent in inventory)
            {
                byte resType = invent.resourceType;
                int done = invent.ordered + invent.stored;

                if (done == invent.cost)
                    continue;

                if (sourceEntities.TryGetFirstValue(resType, out Entity store, out var iterator))
                {
                    found = true;
                    do
                    {
                        CompareDistance(ref points, world, pos, ref bestStorage, ref bestDistance, store);

                    } while (sourceEntities.TryGetNextValue(out store, ref iterator));
                }

            }

            return found;
        }

        public NativeList<Entity> StoragesWithResource(
            DynamicBuffer<InputResourceBuffer> construction,
            NativeParallelMultiHashMap<byte, Entity> sourceEntities)
        {
            NativeList<Entity> entities = new(10, Allocator.TempJob);
            foreach (var invent in construction)
            {
                byte resType = invent.resourceType;
                int done = invent.ordered + invent.stored;

                if (done == invent.cost)
                    continue;

                foreach (var item in sourceEntities.GetValuesForKey(resType))
                {
                    if (!entities.Contains(item))
                        entities.Add(item);
                }
            }
            return entities;
        }

        [BurstCompile]
        public void CompareDistance(
            ref BufferLookup<EntryPointBuffer> points,
            in WorldComponent world,
            in int3 pos,
            ref Entity bestStorage,
            ref int bestDistance,
            in Entity store)
        {
            int3 storagePos = Recalculation.GlobalPosFromGlobalIndex(
                points[store][0].position,
                world.LargestLevelDimensionScaled,
                world.largestGridSize);
            int3 dist = math.abs(pos - storagePos);
            int distSum = dist.x + dist.z + dist.y * 2;
            if (distSum < bestDistance)
            {
                bestDistance = distSum;
                bestStorage = store;
            }
        }
    }
}
