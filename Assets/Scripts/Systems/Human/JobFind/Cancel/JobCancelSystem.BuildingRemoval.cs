using Humans;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace Assets.Scripts.Systems.Human.JobFind
{
    public partial struct JobCancelSystem : ISystem
    {
        private void DestroyBuilding(
            ref EntityCommandBuffer ecb,
            ComponentLookup<HumanJobData> humanJobs,
            ComponentLookup<RemainingTime> remainingTime,
            ComponentLookup<PathfindComponent> pathfind,
            ComponentLookup<HumanInventory> inventory,
            BufferLookup<PositionNode> positionNodes)
        {
            foreach (var item in s_cancels.removedBuildigs)
            {
                ecb.DestroyEntity(item);

                if (s_storages.TryGetBuffer(item, out var storage))
                {
                    int globalPos = s_entryPoints[item][0].position;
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
                        if (assignment.type.HasFlag(JobType.Pickup))
                        {
                            if (RelinkChunk(
                                humanJobs.GetRefRW(assignment.human),
                                pathfind.GetRefRW(assignment.human),
                                positionNodes[assignment.human],
                                inventory.GetRefRW(assignment.human),
                                posArray,
                                chunk,
                                assignment.human))
                            {
                                s_offers.assignedJobs.Add(chunk, assignment);
                            }
                            else
                            {
                                Interrupt(ref ecb, humanJobs, remainingTime, pathfind, positionNodes, assignment.human);
                            }
                        }
                        else if (assignment.type.HasFlag(JobType.Supply))
                        {
                            Clear(ref ecb, pathfind, positionNodes, humanJobs, remainingTime, assignment.human);
                        }
                    }

                    posArray.Dispose();
                }
                else if (s_constructions.TryGetBuffer(item, out var constructionInventory))
                {
                    int globalPos = s_entryPoints[item][0].position;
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

        static bool RelinkChunk(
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
