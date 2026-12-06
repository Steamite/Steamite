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
        public static Entity CreateChunk(ref EntityCommandBuffer ecb, JobOffersComponent jobOffers, Entity chunkPref, byte type, byte amount, float3 position, int globalPos)
        {
            Entity chunk = ecb.Instantiate(chunkPref);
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
    }
}
