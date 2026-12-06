using Assets.Scripts.Systems.Buildings;
using Humans;
using JobFind;
using Mono.Cecil.Cil;
using System;
using System.Collections.Generic;
using System.Text;
using Unity.Collections;
using Unity.Entities;
using UnityEditor.SceneManagement;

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
    public static void OrderResources(
        DynamicBuffer<ConstructionInventory> destination, 
        DynamicBuffer<StorageComponent> storage, 
        Entity sourceEntity,
        byte type, 
        byte amount,
        NativeParallelMultiHashMap<byte, Entity> sourceEntities)
    {
        ConstructionOrder(destination, type, amount);
        StorageOrder(storage, sourceEntity, type, amount, sourceEntities);
    }

    /// <summary>
    /// Clears ordered resources of the worker
    /// </summary>
    /// <param name="destination"></param>
    /// <param name="storage"></param>
    /// <param name="inventory"></param>
    /// <returns></returns>
    public static bool UnOrderResource(
        BufferLookup<ConstructionInventory> constructions, 
        BufferLookup<StorageComponent> storages, 
        NativeParallelMultiHashMap<byte, Entity> sourceEntities,
        HumanJobData jobData, 
        HumanInventory inventory)
    {
        byte type = inventory.type;
        byte amount = inventory.stored;
        byte ordered = inventory.ordered;

        if(jobData.jobType.HasFlag(JobType.Pickup))
        {
            if (storages.TryGetBuffer(jobData.buildingInterest, out var source))
                StorageOrder(source, jobData.buildingInterest, type, ordered, sourceEntities, false);

            if (constructions.TryGetBuffer(jobData.destinationInterest, out var dest))
                ConstructionOrder(dest, type, (byte)(amount + ordered), false);
        }
        else
        {
            if (constructions.TryGetBuffer(jobData.buildingInterest, out var dest))
                ConstructionOrder(dest, type, (byte)(amount + ordered), false);
        }
        return false;
    }

    public static bool UnOrderResourceOnCancel(
        DynamicBuffer<ConstructionInventory> construction,
        HumanInventory inventory)
    {
        byte type = inventory.type;
        byte amount = inventory.stored;
        byte ordered = inventory.ordered;

        ConstructionOrder(construction, type, (byte)(amount + ordered), false);
        
        return false;
    }

    private static int StorageOrder(
        DynamicBuffer<StorageComponent> source, 
        Entity sourceEntity, 
        byte type, 
        byte ordered, 
        NativeParallelMultiHashMap<byte, Entity> sourceEntities, 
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
                    if(d.amountAvailable == 0 && ordered > 0)
                        sourceEntities.Add(type, sourceEntity);
                    d.amountAvailable += ordered;
                }

                source[i] = d;
                

                return d.amountAvailable;
            }
        }
        return -1;
    }

    static int ConstructionOrder(DynamicBuffer<ConstructionInventory> construction, byte type, byte amount, bool add = true)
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
