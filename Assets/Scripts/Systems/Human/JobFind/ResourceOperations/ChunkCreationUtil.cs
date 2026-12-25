using Assets.Scripts.Systems.Buildings;
using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace JobFind.Chunks
{
    [BurstCompile]
    public static class ChunkCreationUtil
    {
        public static Entity CreateChunk(
            ref EntityCommandBuffer ecb,
            in JobOffersComponent jobOffers,
            ref ChunkPrefab chunkPrefab,
            byte type,
            byte amount,
            in WorldComponent world,
            int globalPos)
        {
            NativeArray<StorageComponent> storage = new(1, Allocator.TempJob);
            storage[0] = new() { resourceType = type, amountReal = amount, amountAvailable = amount };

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

            ecb.SetComponent(chunkPrefab.prefab, new EntitySelectionId() { Value = id });
            ecb.SetComponent(chunkPrefab.top, new EntitySelectionId() { Value = id });
            ecb.SetComponent(chunkPrefab.bottom, new EntitySelectionId() { Value = id });

            Entity chunk = ecb.Instantiate(chunkPrefab.prefab);
            int3 pos = Recalculation.GlobalPosFromGlobalIndex(globalPos, world.LargestLevelDimensionScaled, world.largestGridSize);

            ecb.SetComponent(chunk, new LocalTransform() { Position = new(pos.x, 0, pos.z), Scale = 1 });
            ecb.SetComponent(chunk, new ChunkLevel() { levelIndex = (byte)pos.y });
            /*ecb.SetComponent(chunk,
                new LocalToWorld() 
                { 
                    Value = Matrix4x4.TRS(pos + new float3(0.5f, 0, 0.5f), 
                    Quaternion.identity, 
                    Vector3.one) 
                });*/

            var storage = ecb.SetBuffer<StorageComponent>(chunk);
            bool cleanUp = false;
            foreach (var item in storageOld)
            {
                storage.Add(item);
                if (item.amountAvailable > 0)
                {
                    cleanUp = true;
                    jobOffers.SourceEntities.Add(item.resourceType, chunk);


                    if (!prevBuilding.Equals(Entity.Null))
                        jobOffers.SourceEntities.Remove(item.resourceType, prevBuilding);
                }
            }

            var entryPoints = ecb.SetBuffer<EntryPoints>(chunk);
            entryPoints.Add(new() { position = globalPos });
            if(cleanUp)
                jobOffers.cleanupJobs.Add(chunk);

            jobOffers.chunksByPos.Add(globalPos, chunk);
            return chunk;
        }

        public static void CreateDumpChunk(
            ref EntityCommandBuffer ecb,
            JobOffersComponent jobOffers,
            Entity prevBuilding,
            ref ChunkPrefab chunkPrefab,
            DynamicBuffer<InputResources> storageOld,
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
