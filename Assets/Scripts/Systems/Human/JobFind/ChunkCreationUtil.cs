using Assets.Scripts.Systems.Buildings;
using JobFind;
using System;
using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

namespace Assets.Scripts.Systems.Human.JobFind
{
    [BurstCompile]
    public static class ChunkCreationUtil
    {
        public static Entity CreateChunk(ref EntityCommandBuffer ecb, JobOffersComponent jobOffers, Entity chunkPrefab, byte type, byte amount, float3 position, int globalPos)
        {
            Entity chunk = ecb.Instantiate(chunkPrefab);
            ecb.SetComponent(chunk,
                new LocalToWorld() { Value = Matrix4x4.TRS(position + new float3(0.5f, 0, 0.5f), Quaternion.identity, Vector3.one) });

            var storage = ecb.SetBuffer<StorageComponent>(chunk);
            storage.Add(new() { resourceType = type, amountReal = amount, amountAvailable = amount });

            var entryPoints = ecb.SetBuffer<EntryPoints>(chunk);
            entryPoints.Add(new() { position = globalPos });

            jobOffers.SourceEntities.Add(type, chunk);
            jobOffers.cleanpJobs.Add(chunk);

            return chunk;
        }

        public static Entity CreateDumpChunk(
            EntityCommandBuffer ecb,
            JobOffersComponent jobOffers,
            Entity prevBuilding,
            Entity chunkPrefab,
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

            Entity chunk = ecb.Instantiate(chunkPrefab);


            int3 pos = Recalculation.GlobalPosFromGlobalIndex(globalPos, world.LargestLevelDimensionScaled, world.largestGridSize);

            ecb.SetComponent(chunk,
                new LocalToWorld() { Value = Matrix4x4.TRS(pos + new float3(0.5f, 0, 0.5f), Quaternion.identity, Vector3.one) });

            var storage = ecb.SetBuffer<StorageComponent>(chunk);
            foreach (var item in storageOld)
            {
                storage.Add(item);
                if (item.amountAvailable > 0)
                {
                    jobOffers.SourceEntities.Add(item.resourceType, chunk);
                    jobOffers.SourceEntities.Remove(item.resourceType, prevBuilding);
                }
            }

            var entryPoints = ecb.SetBuffer<EntryPoints>(chunk);
            entryPoints.Add(new() { position = globalPos });
            jobOffers.cleanpJobs.Add(chunk);
            return chunk;
        }

        public static void CreateDumpChunk(
            EntityCommandBuffer ecb,
            JobOffersComponent jobOffers,
            Entity prevBuilding,
            Entity chunkPrefab,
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

            CreateDumpChunk(ecb, jobOffers, prevBuilding, chunkPrefab, storages, globalPos, world);
            storages.Dispose();
        }

        public static void DestroyChunk(EntityCommandBuffer ecb, Entity currentInterest)
        {
            // chunk destroyed
            ecb.DestroyEntity(currentInterest);
        }
    }
}
