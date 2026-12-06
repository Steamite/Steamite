using Assets.Scripts.Systems.Buildings;
using Assets.Scripts.Systems.Human.JobFind;
using Humans;
using JobFind;
using Mono.Cecil.Cil;
using Unity.Collections;
using Unity.Entities;

namespace Assets.Scripts.Systems.Human.Jobs
{
    public partial struct JobSystem : ISystem
    {
        bool Supply(
            BufferLookup<ConstructionInventory> storageLookup,
            ref HumanInventory inventory,
            Entity destinationInterest,
            RefRW<RemainingTime> time, 
            out bool finished)
        {
            byte invType = inventory.type;

            var storageComponent = storageLookup[destinationInterest];
            finished = true;

            for (int i = 0; i < storageComponent.Length; i++)
            {
                var storage = storageComponent[i];
                if (storage.resourceType == invType)
                {
                    storage.stored += inventory.ordered;
                    storageComponent[i] = storage;
                }

                if (storage.stored != storage.cost)
                    finished = false;
            }

            inventory.stored -= inventory.ordered;
            inventory.ordered = 0;

            return true;
        }

        bool Supply(
            BufferLookup<StorageComponent> storageLookup,
            ref HumanInventory inventory,
            Entity destinationInterest,
            RefRW<RemainingTime> time,
            //ref NativeParallelMultiHashMap<byte, Entity> storageMap,
            ref NativeParallelMultiHashMap<byte, Entity> supplyMap,
            out bool finished)
        {
            byte invType = inventory.type;

            var storageComponent = storageLookup[destinationInterest];
            finished = true;

            for (int i = 0; i < storageComponent.Length; i++)
            {
                var storage = storageComponent[i];
                if (storage.resourceType == invType)
                {
                    if (storage.amountAvailable == 0)
                        supplyMap.Add(invType, destinationInterest);
                    storage.amountReal += inventory.ordered;
                    storage.amountAvailable += inventory.ordered;

                    storageComponent[i] = storage;
                    break;
                }
            }

            inventory.stored -= inventory.ordered;
            inventory.ordered = 0;

            return true;
        }
    }
}
