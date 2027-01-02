using Assets.Scripts.Systems.Buildings;
using Humans;
using JobFind;
using System;
using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;

[BurstCompile]
public static class ResourceOrderUtil
{
    /// <summary>
    /// Adds order to the destination, and storage.
    /// </summary>
    /// <param name="destination"></param>
    /// <param name="storage"></param>
    /// <param name="type"></param>
    /// <param name="amount"></param>
    /// <returns>Returns true if the storage no longer has any available resource of this type</returns>
    [BurstCompile]
    public static void OrderResources(
        ref DynamicBuffer<InputResourceBuffer> destination,
        ref DynamicBuffer<StorageBuffer> storage,
        in Entity sourceEntity,
        byte type,
        byte amount,
        in NativeParallelMultiHashMap<byte, Entity> sourceEntities)
    {
        ConstructionOrder(ref destination, type, amount);
        StorageOrder(ref storage, sourceEntity, type, amount, sourceEntities);
    }

    /// <summary>
    /// Clears ordered resources of the worker
    /// </summary>
    /// <param name="destination"></param>
    /// <param name="storage"></param>
    /// <param name="inventory"></param>
    /// <returns></returns>
    [BurstCompile]
    public static bool UnOrderResource(
        ref BufferLookup<InputResourceBuffer> constructions,
        in BufferLookup<StorageBuffer> storages,
        in NativeParallelMultiHashMap<byte, Entity> sourceEntities,
        in HumanJobData jobData,
        in HumanInventory inventory)
    {
        byte type = inventory.type;
        byte amount = inventory.stored;
        byte ordered = inventory.ordered;

        if ((jobData.jobType & JobType.Pickup) == JobType.Pickup)
        {
            if (storages.TryGetBuffer(jobData.currentInterest, out var source))
                StorageOrder(ref source, jobData.currentInterest, type, ordered, sourceEntities, false);

            if (constructions.TryGetBuffer(jobData.destinationInterest, out var dest))
                ConstructionOrder(ref dest, type, (byte)(amount + ordered), false);
        }
        else
        {
            if (constructions.TryGetBuffer(jobData.currentInterest, out var dest))
                ConstructionOrder(ref dest, type, ordered, false);
        }
        return false;
    }
    /*
        public static bool UnOrderResourceOnCancel(
            DynamicBuffer<ConstructionInventory> construction,
            HumanInventory inventory)
        {
            byte type = inventory.type;
            byte amount = inventory.stored;
            byte ordered = inventory.ordered;

            ConstructionOrder(construction, type, (byte)(amount + ordered), false);

            return false;
        }*/

    [BurstCompile]
    private static int StorageOrder(
        ref DynamicBuffer<StorageBuffer> source,
        in Entity sourceEntity,
        byte type,
        byte ordered,
        in NativeParallelMultiHashMap<byte, Entity> sourceEntities,
        bool add = true)
    {
        for (int i = 0; i < source.Length; i++)
        {
            if (source[i].resourceType == type)
            {
                var d = source[i];

                if (add)
                {
                    d.amountAvailable -= ordered;
                    if (d.amountAvailable == 0)
                    {
                        sourceEntities.Remove(type, sourceEntity);
                    }
                }
                else
                {
                    if (d.amountAvailable == 0 && ordered > 0)
                        sourceEntities.Add(type, sourceEntity);
                    d.amountAvailable += ordered;
                }

                source[i] = d;


                return d.amountAvailable;
            }
        }
        return -1;
    }

    [BurstCompile]
    static int ConstructionOrder(
        ref DynamicBuffer<InputResourceBuffer> construction,
        byte type,
        byte amount,
        bool add = true)
    {
        for (int i = 0; i < construction.Length; i++)
        {
            if (construction[i].resourceType == type)
            {
                var d = construction[i];

                if (add)
                    d.ordered += amount;
                else
                    d.ordered -= amount;

                construction[i] = d;

                return d.ordered;
            }
        }
        return -1;
    }

    internal static void OrderStorage()
    {
        throw new NotImplementedException();
    }
}
