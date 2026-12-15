using Humans;
using JobFind.Chunks;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace JobFind.Cancels
{
    public partial struct JobCancelSystem : ISystem
    {
        [BurstCompile]
        void DestroyBuilding(ref EntityCommandBuffer ecb)
        {
            foreach (var item in s_cancels.removedBuildigs)
            {
                ecb.DestroyEntity(item);

                if (_storageLookups.TryGetBuffer(item, out var storage))
                {
                    int globalPos = _entryPointLookups[item][0].position;
                    NativeArray<int> posArray = new NativeArray<int>(1, Allocator.TempJob);
                    posArray[0] = globalPos;
                    var chunk = ChunkCreationUtil.CreateDumpChunk(
                        ref ecb,
                        s_offers,
                        item,
                        ref chunkPrefab.ValueRW,
                        storage.AsNativeArray(),
                        globalPos,
                        s_world);


                    /// TODO need to add it the construction back to the job list, if the constrction data is not full.
                    foreach (var assignment in s_offers.assignedJobs.GetValuesForKey(item))
                    {
                        if ((assignment.type & JobType.Pickup) == JobType.Pickup)
                        {
                            if (RelinkChunk(
                                _humanJobs.GetRefRW(assignment.human),
                                _pathfind.GetRefRW(assignment.human),
                                _positionNodes[assignment.human],
                                _humanInventories.GetRefRW(assignment.human),
                                posArray,
                                chunk,
                                assignment.human))
                            {
                                s_offers.assignedJobs.Add(chunk, assignment);
                            }
                            else
                            {
                                Interrupt(ref ecb, assignment.human);
                            }
                        }
                        else if ((assignment.type & JobType.Supply) == JobType.Supply)
                        {
                            Clear(ref ecb, assignment.human);
                        }
                    }

                    posArray.Dispose();
                }
                else if (_constructionLookups.TryGetBuffer(item, out var constructionInventory))
                {
                    int globalPos = _entryPointLookups[item][0].position;
                    ChunkCreationUtil.CreateDumpChunk(
                        ref ecb,
                        s_offers,
                        item,
                        ref chunkPrefab.ValueRW,
                        constructionInventory,
                        globalPos,
                        s_world);
                }

                s_offers.assignedJobs.Remove(item);
            }
            s_cancels.removedBuildigs.Clear();
        }

        [BurstCompile]
        bool RelinkChunk(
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
                return false;
            }

            job.ValueRW.currentInterest = chunk;
            job.ValueRW.targetPosition = des[0];
            job.ValueRW.targetLevel = des[0] / s_world.largestGridSize;
            return true;
        }
    }
}
