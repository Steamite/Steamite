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

            int supplyIndex = 0;

            // Test availability
            Entity destinationEntity;
            do
            {
                if (supplyIndex == offers.supplyJobs.Count)
                    return false;

                destinationEntity = offers.supplyJobs[supplyIndex];
                supplyIndex++;
            } while (world.regions[entrypointLookup[destinationEntity][0].position] != world.regions[Recalculation.GlobalIndexFromGlobalPos(roundPosition, world.largestGridSize, world.LargestLevelDimensionScaled)]);

            /// possible to change order, eg. if I add priority :)
            /// right now it's ordered by time of addition (FIFO)
            var destination = constructionLookup[destinationEntity];


            if (!FindBestStorage(ref offers, destination, roundPosition, entrypointLookup, world, out var storageEntity))
            {
                Debug.LogError("no storage, implement better search!");
            }


            var entrance = entrypointLookup[storageEntity];

            NativeArray<int> entryPoints = new(entrance.Length, Allocator.TempJob);
            for (int pointI = 0; pointI < entrance.Length; pointI++)
            {
                entryPoints[pointI] = entrance[pointI].position;
            }

            int entryPointIndex = Pathing.Pathfind.FindPath(ref pathfind.ValueRW, nodes, entryPoints, world);
            if (entryPointIndex == -1)
            {
                entryPoints.Dispose();
                return false;
            }


            job.ValueRW.targetPosition = Recalculation.LocalIndexFromGlobalIndex(
                entryPoints[entryPointIndex],
                levels.AsNativeArray(),
                world.largestGridSize,
                out job.ValueRW.targetLevel);

            job.ValueRW.buildingInterest = storageEntity;
            job.ValueRW.destinationInterest = destinationEntity;
            job.ValueRW.jobType = JobType.Pickup;

            var storage = storageLookups[storageEntity];

            // TODO: more material types ?
            (byte type, byte amount) = GetBestMaterial(destination, storage);
            if (OrderMaterials(destination, storage, type, amount))
                offers.SourceEntities.Remove(type, storageEntity);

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
                offers.supplyJobs.RemoveAt(0);

            entryPoints.Dispose();
            return true;
        }

        static (byte type, byte amount) GetBestMaterial(DynamicBuffer<ConstructionInventory> destination, DynamicBuffer<StorageComponent> storage)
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
                    if (storeAmount.resType == destAmount.type)
                    {
                        int available = storeAmount.amountAvailable;
                        if (available >= missing)
                        {
                            return (destAmount.type, (byte)missing);
                        }
                        else if (available > bestAm)
                        {
                            bestType = destAmount.type;
                            bestAm = (byte)available;
                        }
                    }
                }
            }
            return (bestType, bestAm);
        }
        /// <summary>
        /// Adds order to the destination, and storage.
        /// </summary>
        /// <param name="destination"></param>
        /// <param name="storage"></param>
        /// <param name="type"></param>
        /// <param name="amount"></param>
        /// <returns>Returns true if the storage no longer has any available resource of this type</returns>
        static bool OrderMaterials(DynamicBuffer<ConstructionInventory> destination, DynamicBuffer<StorageComponent> storage, byte type, byte amount)
        {
            for (int i = 0; i < destination.Length; i++)
            {
                if (destination[i].type == type)
                {
                    var d = destination[i];
                    d.ordered += amount;
                    destination[i] = d;
                    break;
                }
            }

            for (int i = 0; i < storage.Length; i++)
            {
                if (storage[i].resType == type)
                {
                    var s = storage[i];
                    s.amountAvailable -= amount;
                    storage[i] = s;
                    if(s.amountAvailable == 0)
                    {
                        return true;
                    }
                    break;
                }
            }
            return false;
        }

        /// <summary>
        /// Returns closest storage, that has any needed resources.
        /// </summary>
        /// <param name="offers"></param>
        /// <param name="hasSources"></param>
        /// <param name="inventory"></param>
        /// <param name="pathfind"></param>
        /// <param name="points"></param>
        /// <param name="world"></param>
        /// <returns></returns>
        private static bool FindBestStorage(ref JobOffersComponent offers, DynamicBuffer<ConstructionInventory> inventory, int3 pos, BufferLookup<EntryPoints> points, WorldComponent world, out Entity bestStorage)
        {
            bestStorage = default;
            int bestDistance = int.MaxValue;
            bool hasSources = false;


            foreach (ConstructionInventory invent in inventory)
            {
                byte resType = invent.type;
                int done = invent.ordered + invent.stored;


                if (done < invent.cost)
                {
                    if (offers.SourceEntities.TryGetFirstValue(resType, out Entity store, out var iterator))
                    {
                        hasSources = true;
                        do
                        {
                            CompareDistance(ref points, world, pos, ref bestStorage, ref bestDistance, store);

                        } while (offers.SourceEntities.TryGetNextValue(out store, ref iterator));
                    }
                }
            }

            return hasSources;
        }

        private static void CompareDistance(ref BufferLookup<EntryPoints> points, WorldComponent world, int3 pos, ref Entity bestStorage, ref int bestDistance, Entity store)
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
