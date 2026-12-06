using JobFind;
using System;
using System.Collections.Generic;
using System.Text;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

namespace Assets.Scripts.Systems.Human.JobFind
{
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
            DynamicBuffer<StorageComponent> storageOld,
            int globalPos,
            WorldComponent world)
        {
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
    }
}
