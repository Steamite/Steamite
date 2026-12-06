using Assets.Scripts.Systems.Buildings;
using Humans;
using JobFind;
using System;
using System.Collections.Generic;
using System.Text;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace Assets.Scripts.Systems.Human.JobFind
{
    public partial struct JobFindingSystem : ISystem
    {
        private static bool FindSupplyJob(
            JobOffersComponent offers, 
            WorldComponent world, 
            DynamicBuffer<LevelComponent> levels, 
            RefRW<PathfindComponent> pathfind, 
            DynamicBuffer<PositionNode> nodes, 

            RefRW<HumanJobData> job,

            BufferLookup<EntryPoints> entrypointLookup, 
            BufferLookup<ConstructionInventory> constructionLookup, 
            BufferLookup<StorageComponent> storageLookups,

            RefRW<HumanInventory> inventory,

            Entity humanEntity)
        {
            if (offers.supplyJobs.Count == 0)
                return false;

            var roundPosition = (int3)math.round(pathfind.ValueRO.position);

            int jobIndex = -1;

            // Test availability
            Entity destinationEntity;
            do
            {
                jobIndex++;
                if (jobIndex == offers.supplyJobs.Count)
                    return false;

                destinationEntity = offers.supplyJobs[jobIndex];
                
            } while (world.regions[entrypointLookup[destinationEntity][0].position] != world.regions[Recalculation.GlobalIndexFromGlobalPos(roundPosition, world.largestGridSize, world.LargestLevelDimensionScaled)]);

            /// possible to change order, eg. if I add priority :)
            /// right now it's ordered by time of addition (FIFO)
            var destination = constructionLookup[destinationEntity];




            /*if (!FindClosestStorage(offers.SourceEntities, destination, roundPosition, entrypointLookup, world, out var storageEntity))
            {
                Debug.LogError("no storage, implement better search!");
            }*/

            NativeList<Entity> entities = StoragesWithResource(destination, offers.SourceEntities);

            Entity storageEntity = Pathing.Pathfind.PathToBuildings(world, pathfind, nodes, entrypointLookup, ref entities, out int pos, out _);
            
            if (storageEntity.Equals(Entity.Null))
                return false;


            job.ValueRW.targetPosition = Recalculation.LocalIndexFromGlobalIndex(
                pos,
                levels.AsNativeArray(),
                world.largestGridSize,
                out job.ValueRW.targetLevel);

            job.ValueRW.buildingInterest = storageEntity;
            job.ValueRW.destinationInterest = destinationEntity;
            job.ValueRW.jobType = JobType.Pickup | JobType.Construct;

            var storage = storageLookups[storageEntity];

            // TODO: more material types ?
            (byte type, byte amount) = GetBestResources(destination, storage);
            ResourceOrderUtil.OrderResources(destination, storage, storageEntity, type, amount, offers.SourceEntities);

            offers.assignedJobs.Add(storageEntity, new() { human = humanEntity, type = JobType.Pickup });
            offers.assignedJobs.Add(destinationEntity, new() { human = humanEntity, type = JobType.Supply });

            inventory.ValueRW.type = type;
            inventory.ValueRW.ordered = amount;

            bool finished = true;
            foreach (var item in destination)
            {
                if(item.cost > (item.stored + item.ordered))
                {
                    finished = false;
                    break;
                }
            }
            if(finished)
                offers.supplyJobs.RemoveAt(jobIndex);
            return true;
        }

        static (byte type, byte amount) GetBestResources(DynamicBuffer<ConstructionInventory> destination, DynamicBuffer<StorageComponent> storage)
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
                            return (destAmount.resourceType, (byte)missing);
                        }
                        else if (available > bestAm)
                        {
                            bestType = destAmount.resourceType;
                            bestAm = (byte)available;
                        }
                    }
                }
            }
            return (bestType, bestAm);
        }
        


        /// <summary>
        /// Returns closest storage, that has any needed resources.
        /// </summary>
        /// <param name="offers"></param>
        /// <param name="inventory"></param>
        /// <param name="points"></param>
        /// <param name="world"></param>
        /// <returns></returns>
        public static bool FindClosestStorage(
            NativeParallelMultiHashMap<byte, Entity> sourceEntities, 
            DynamicBuffer<ConstructionInventory> inventory, 
            int3 pos, 
            BufferLookup<EntryPoints> points, 
            WorldComponent world, 
            out Entity bestStorage)
        {
            bestStorage = default;
            int bestDistance = int.MaxValue;
            bool found = false;


            foreach (ConstructionInventory invent in inventory)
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

        public static NativeList<Entity> StoragesWithResource(
            DynamicBuffer<ConstructionInventory> construction, 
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
                    if(!entities.Contains(item))
                        entities.Add(item);
                }
            }
            return entities;
        }

        public static void CompareDistance(
            ref BufferLookup<EntryPoints> points, 
            WorldComponent world, 
            int3 pos, 
            ref Entity bestStorage, 
            ref int bestDistance, 
            Entity store)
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
