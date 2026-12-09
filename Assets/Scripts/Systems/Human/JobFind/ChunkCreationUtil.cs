using Assets.Scripts.Systems.Buildings;
using JobFind;
using System;
using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

namespace Assets.Scripts.Systems.Human.JobFind
{
    [BurstCompile]
    public static class ChunkCreationUtil
    {
        public static Entity CreateChunk(
            ref EntityCommandBuffer ecb, 
            JobOffersComponent jobOffers, 
            ref ChunkPrefab chunkPrefab, 
            byte type, 
            byte amount, 
            WorldComponent world, 
            int globalPos)
        {
            NativeArray<StorageComponent> storage = new(1, Allocator.TempJob);
            storage[0] = new() { resourceType = type,  amountReal = amount, amountAvailable = amount};

            Entity chunk = CreateDumpChunk(ref ecb, jobOffers, Entity.Null, ref chunkPrefab, storage, globalPos, world);
            
            storage.Dispose();

            return chunk;
        }

        public static Entity CreateDumpChunk(
            ref EntityCommandBuffer ecb,
            JobOffersComponent jobOffers,
            Entity prevBuilding,
            ref ChunkPrefab chunkPrefab,
            NativeArray<StorageComponent> storageOld,
            int globalPos,
            WorldComponent world)
        {
            bool hasResources = false;
            foreach (var item in storageOld)
            {
                if (item.amountReal > 0)
                {
                    hasResources = true;
                    break;
                }
            }

            if (!hasResources)
                return Entity.Null;

            float id = chunkPrefab.lastId++;
            
            ecb.SetComponent(chunkPrefab.prefab,    new EntitySelectionId() { Value = id });
            ecb.SetComponent(chunkPrefab.top,       new EntitySelectionId() { Value = id });
            ecb.SetComponent(chunkPrefab.bottom,    new EntitySelectionId() { Value = id });

            Entity chunk = ecb.Instantiate(chunkPrefab.prefab);
            int3 pos = Recalculation.GlobalPosFromGlobalIndex(globalPos, world.LargestLevelDimensionScaled, world.largestGridSize);


            
            pos.y = 0;
            ecb.SetComponent(chunk, new LocalTransform() { Position = pos, Scale = 1 });
            /*ecb.SetComponent(chunk,
                new LocalToWorld() 
                { 
                    Value = Matrix4x4.TRS(pos + new float3(0.5f, 0, 0.5f), 
                    Quaternion.identity, 
                    Vector3.one) 
                });*/

            var storage = ecb.SetBuffer<StorageComponent>(chunk);
            foreach (var item in storageOld)
            {
                storage.Add(item);
                if (item.amountAvailable > 0)
                {
                    jobOffers.SourceEntities.Add(item.resourceType, chunk);
                    
                    
                    if(!prevBuilding.Equals(Entity.Null))
                        jobOffers.SourceEntities.Remove(item.resourceType, prevBuilding);
                }
            }

            var entryPoints = ecb.SetBuffer<EntryPoints>(chunk);
            entryPoints.Add(new() { position = globalPos });
            jobOffers.cleanpJobs.Add(chunk);

            jobOffers.chunksByPos.Add(globalPos, chunk);
            return chunk;
        }

        public static void CreateDumpChunk(
            ref EntityCommandBuffer ecb,
            JobOffersComponent jobOffers,
            Entity prevBuilding,
            ref ChunkPrefab chunkPrefab,
            DynamicBuffer<ConstructionInventory> storageOld,
            int globalPos,
            WorldComponent world)
        {
            NativeArray<StorageComponent> storages = new(storageOld.Length, Allocator.TempJob);
            for (int i = 0; i < storageOld.Length; i++)
            {
                storages[i] = (new()
                {
                    resourceType = storageOld[i].resourceType,
                    amountReal = storageOld[i].stored,
                    amountAvailable = storageOld[i].stored,
                });
            }

            CreateDumpChunk(ref ecb, jobOffers, prevBuilding, ref chunkPrefab, storages, globalPos, world);
            storages.Dispose();
        }


        public static void DestroyChunk(
            ref EntityCommandBuffer ecb, 
            Entity currentInterest, 
            int globalPos, 
            JobOffersComponent jobOffers)
        {
            jobOffers.chunksByPos.Remove(globalPos);
            
            // chunk destroyed
            ecb.DestroyEntity(currentInterest);
        }
        public static void DestroyChunkIfEmpty(
            ref EntityCommandBuffer ecb,
            Entity currentInterest,
            int globalPos,
            JobOffersComponent jobOffers,
            DynamicBuffer<StorageComponent> storage)
        {
            foreach (var item in storage)
            {
                if (item.amountReal > 0)
                    return;
            }
            DestroyChunk(ref ecb, currentInterest, globalPos, jobOffers);
        }
    }
}
