using Assets.Scripts.Systems.Human.JobFind;
using Humans;
using JobFind;
using Unity.Collections;
using Unity.Entities;
using UnityEditorInternal;
using UnityEngine;

namespace Assets.Scripts.Systems.Human.Jobs
{
    public partial struct JobSystem : ISystem
    {
        bool Pickup(
            BufferLookup<StorageComponent> storageLookup,
            ref HumanInventory inventory,

            Entity buildingInterest,
            RefRW<RemainingTime> time)
        {
            // TODO: use time to make the transfer take time

            byte invType = inventory.type;

            var storageComponent = storageLookup[buildingInterest];
            for (int i = 0; i < storageComponent.Length; i++)
            {
                if (storageComponent[i].resourceType == invType)
                {
                    var s = storageComponent[i];
                    s.amountReal -= inventory.ordered;
                    
                    storageComponent[i] = s;
                    break;
                }
            }

            inventory.stored += inventory.ordered;
            return true;
        }

        private static void HandleAfterPickup(
            WorldComponent worldComponent, 
            ref DynamicBuffer<LevelComponent> levels, 
            ref JobCancelComponent jobCancel, 
            ref BufferLookup<EntryPoints> entryPointLookup, 
            RefRW<HumanJobData> jobData, 
            RefRW<PathfindComponent> pathing, 
            DynamicBuffer<PositionNode> nodes, 
            Entity humanEntity)
        {
            var epBuffer = entryPointLookup[jobData.ValueRO.destinationInterest];
            NativeArray<int> entryPoints = new(epBuffer.Length, Allocator.TempJob);
            for (int i = 0; i < epBuffer.Length; i++)
            {
                entryPoints[i] = epBuffer[i].position;
            }

            // find path
            int found = Pathing.Pathfind.FindPath(ref pathing.ValueRW, nodes, entryPoints, worldComponent);
            if (found == -1)
            {
                jobCancel.cancelHuman.Add(humanEntity);
                entryPoints.Dispose();
                // TODO: think about this next week :(
                jobData.ValueRW.buildingInterest = jobData.ValueRO.destinationInterest;
                jobData.ValueRW.jobType = JobType.Supply | (jobData.ValueRO.jobType & ~JobType.Pickup); 
                //Debug.LogError("Problem!");
                return;
            }
            
            
            jobData.ValueRW.targetPosition = Recalculation.LocalIndexFromGlobalIndex(
                entryPoints[found],
                levels.AsNativeArray(),
                worldComponent.largestGridSize,
                out jobData.ValueRW.targetLevel);
            entryPoints.Dispose();
            jobCancel.finishHuman.Add(FinishHuman.OnlyRemoveJob(humanEntity));
        }
    }
}
