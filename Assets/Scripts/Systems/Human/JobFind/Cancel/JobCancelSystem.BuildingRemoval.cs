using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New.World.Humans;
using Assets.Scripts.Systems.Buildings;
using Humans;
using System;
using System.Collections.Generic;
using System.Text;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Assets.Scripts.Systems.Human.JobFind
{
    public partial struct JobCancelSystem : ISystem
    {
        private void DestroyBuilding(
            ComponentLookup<HumanJobData> humanJobs, 
            ComponentLookup<RemainingTime> remainingTime, 
            ComponentLookup<PathfindComponent> pathfind,
            ComponentLookup<HumanInventory> inventory,
            BufferLookup<PositionNode> positionNodes)
        {
            foreach (var item in s_cancels.removedBuildigs)
            {
                s_ecb.DestroyEntity(item);

                if (s_storages.TryGetBuffer(item, out var storage))
                {
                    int globalPos = s_entryPoints[item][0].position;
                    NativeArray<int> posArray = new NativeArray<int>(1, Allocator.TempJob);
                    posArray[0] = globalPos;
                    var chunk = ChunkCreationUtil.CreateDumpChunk(
                        s_ecb, 
                        s_offers, 
                        item, 
                        chunkPrefab.entity, 
                        storage.AsNativeArray(), 
                        globalPos, 
                        s_world);


                    /// TODO need to add it the construction back to the job list, if the constrction data is not full.
                    foreach (var ev in s_offers.assignedJobs.GetValuesForKey(item))
                    {
                        if (ev.type.HasFlag(JobType.Pickup))
                        {
                            if (FindSource(
                                humanJobs.GetRefRW(ev.human),
                                pathfind.GetRefRW(ev.human),
                                positionNodes[ev.human],
                                inventory.GetRefRW(ev.human),
                                posArray,
                                chunk,
                                ev.human))
                            {
                                Debug.LogError("I don't want to handle this...");
                                // INTERRUPT()?
                            }
                        }
                        else if(ev.type.HasFlag(JobType.Supply))
                        {
                            Clear(pathfind, positionNodes, humanJobs, remainingTime, ev.human);
                        }
                    }

                    posArray.Dispose();
                }
                else if (s_constructions.TryGetBuffer(item, out var constructionInventory))
                {
                    int globalPos = s_entryPoints[item][0].position;
                    ChunkCreationUtil.CreateDumpChunk(
                        s_ecb,
                        s_offers, 
                        item, 
                        chunkPrefab.entity, 
                        constructionInventory, 
                        globalPos, 
                        s_world);
                }

                s_offers.assignedJobs.Remove(item);
            }
            s_cancels.removedBuildigs.Clear();
        }

        static bool FindSource(
            RefRW<HumanJobData> job, 
            RefRW<PathfindComponent> pathfind, 
            DynamicBuffer<PositionNode> nodes, 
            RefRW<HumanInventory> inventory, 
            NativeArray<int> des,
            Entity chunk,
            Entity human)
        {
            if (chunk.Equals(Entity.Null))
                Debug.LogError("Chunk doesn't exist");

            int i = Pathing.Pathfind.FindPath(ref pathfind.ValueRW, nodes, des, s_world);
            if (i == -1)
            {
                /// TODO
                // find another storage, not implemented now
                Debug.Log("DAMN, what now ?! Kernel Panic :D");
                return true;
            }

            job.ValueRW.buildingInterest = chunk;
            job.ValueRW.targetPosition = des[0];
            job.ValueRW.targetLevel = des[0] / s_world.largestGridSize;
            return false;
        }
    }
}
