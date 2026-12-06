using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New.World.Humans;
using Humans;
using System;
using System.Collections.Generic;
using System.Text;
using Unity.Collections;
using Unity.Entities;

namespace Assets.Scripts.Systems.Human.JobFind
{
    public partial struct JobCancelSystem : ISystem
    {
        private void CancelPickups(
            ComponentLookup<HumanJobData> humanJobs, 
            ComponentLookup<RemainingTime> remainingTime, 
            ComponentLookup<PathfindComponent> pathfind, 
            ComponentLookup<HumanInventory> inventory,
            BufferLookup<PositionNode> positionNodes)
        {
            foreach (var item in s_cancels.removedBuildigs)
            {
                foreach(var ev in s_offers.assignedJobs.GetValuesForKey(item))
                {
                    if(ev.type.HasFlag(JobType.Pickup))
                    {
                        FindSource(humanJobs.GetRefRW(ev.human), pathfind.GetRefRW(ev.human), positionNodes[ev.human], inventory.GetRefRW(ev.human), ev.human);
                    }
                }
                s_offers.assignedJobs.Remove(item);
            }
            s_cancels.digsToCancel.Clear();
        }

        static bool FindSource(
            RefRW<HumanJobData> job, 
            RefRW<PathfindComponent> pathfind, 
            DynamicBuffer<PositionNode> nodes, 
            RefRW<HumanInventory> inventory, 
            Entity human)
        {

            var storageMap = s_offers.;

            NativeList<Entity> storages = new(20, Allocator.TempJob);
            foreach (var item in storageMap.GetValuesForKey(inventory.ValueRO.type))
                storages.Add(item);

            int storageIndex = Pathing.Pathfind.PathToBuildings(s_world, pathfind, nodes, s_entryPoints, ref storages, out int globalPos);
            if (storageIndex == -1)
            {
                storages.Dispose();
                return false;
            }

            Entity storage = storages[storageIndex];
            storages.Dispose();

            job.ValueRW.targetPosition = Recalculation.LocalIndexFromGlobalIndex(
                globalPos,
                s_levelArray.AsNativeArray(),
                s_world.largestGridSize,
                out job.ValueRW.targetLevel);

            job.ValueRW.buildingInterest = storage;
            job.ValueRW.jobType = JobType.Supply;

            inventory.ValueRW.ordered = inventory.ValueRO.stored;
            return true;
        }
    }
}
